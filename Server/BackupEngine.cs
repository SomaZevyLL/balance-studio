using System.Data.Common;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace BalanceStudio;

public sealed record BackupSourceInfo(bool IsOpen, string? CharactersPath, string? AuthPath);

public sealed record BackupFileResult(
    string Kind,
    string State,
    string Utc,
    long Bytes);

public sealed record BackupSummaryDto(
    string Id,
    string State,
    string Utc,
    long Bytes,
    BackupFileResult[] Files);

public sealed record BackupStatusDto(
    bool Ok,
    bool Ready,
    bool Busy,
    BackupSummaryDto? Last,
    string? Reason = null);

public sealed record BackupRunResult(
    bool Ok,
    bool Complete,
    bool Scheduled,
    string Id,
    string State,
    string Utc,
    long Bytes,
    BackupFileResult[] Files,
    string? Code = null,
    string? Error = null);

public sealed record BackupStartOutcome(
    bool Ok,
    int Status,
    string? Code,
    string? Error,
    string? Id,
    Task<BackupRunResult>? RunTask = null);

public sealed record BackupDiskScan(
    int SetsCount,
    BackupSummaryDto? LatestManifest,
    DateTimeOffset? LastCompleteUtc);

/// <summary>
/// Profile O operational database backup engine (V14-26).
/// Creates verified read-only SQLite backups of characters.db and auth.db via parameterized
/// <c>VACUUM INTO $dest</c> and <c>PRAGMA quick_check</c> outside the game thread, serialized
/// through a single <see cref="SemaphoreSlim"/> gate shared with <see cref="ScheduleEngine"/>.
/// Never copies live files directly, never serves backups over Web, and never auto-deletes old backups.
/// </summary>
public sealed class BackupEngine : IDisposable
{
    public const int BusyTimeoutMs = 5000;
    public const int ManifestSchema = 1;
    const string SqliteConnectionTypeName = "Microsoft.Data.Sqlite.SqliteConnection, Microsoft.Data.Sqlite";
    const string SqliteBuilderTypeName = "Microsoft.Data.Sqlite.SqliteConnectionStringBuilder, Microsoft.Data.Sqlite";
    static readonly Version MinVacuumIntoSqliteVersion = new(3, 27, 0);

    static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    static readonly JsonDocumentOptions ReadDocOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        MaxDepth = 16,
    };

    readonly string _rootDir;
    readonly string _backupRoot;
    readonly string? _webRoot;
    readonly Action<string> _log;
    readonly Func<BackupSourceInfo> _sourceProvider;
    readonly Func<DateTimeOffset> _utcNow;
    readonly Func<DateTimeOffset, string> _idGenerator;
    readonly Func<string, long>? _availableSpaceProvider;
    readonly Func<string, bool>? _isPublicDirectoryCheck;
    readonly Func<bool>? _sqliteProviderCheck;
    readonly Action<string, string, CancellationToken>? _beforeFileBackupHook;
    readonly Func<string, string, bool?>? _verifyCopyHook;
    readonly TimeSpan _disposeWaitTimeout;

    // Shared single-run gate used by both manual (V14-26) and scheduled (V14-27) backups.
    readonly SemaphoreSlim _gate = new(1, 1);
    readonly object _stateLock = new();
    readonly CancellationTokenSource _disposeCts = new();
    CancellationTokenRegistration _lifetimeReg;

    BackupSummaryDto? _lastSummary;
    DateTimeOffset? _lastCompleteUtc;
    Task<BackupRunResult>? _activeTask;
    int _busyFlag;
    V14Engine? _attachedV14;
    IDisposable? _v14Registration;
    int _disposed;

    public event Action<BackupRunResult>? BackupCompleted;

    public BackupEngine(
        Action<string> log,
        string? rootDir = null,
        string? webRoot = null,
        CancellationToken lifetimeToken = default,
        Func<BackupSourceInfo>? sourceProvider = null,
        Func<DateTimeOffset>? utcNow = null,
        Func<DateTimeOffset, string>? idGenerator = null,
        Func<string, long>? availableSpaceProvider = null,
        Func<string, bool>? isPublicDirectoryCheck = null,
        Func<bool>? sqliteProviderCheck = null,
        Action<string, string, CancellationToken>? beforeFileBackupHook = null,
        Func<string, string, bool?>? verifyCopyHook = null,
        TimeSpan? disposeWaitTimeout = null)
    {
        _log = log ?? (_ => { });
        _rootDir = Path.GetFullPath(string.IsNullOrWhiteSpace(rootDir) ? Directory.GetCurrentDirectory() : rootDir);
        _backupRoot = Path.Combine(_rootDir, "data", "backups", "balance-studio");
        _webRoot = string.IsNullOrWhiteSpace(webRoot) ? null : Path.GetFullPath(webRoot);
        _sourceProvider = sourceProvider ?? DefaultSourceProvider;
        _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
        _idGenerator = idGenerator ?? (now => $"{now.UtcDateTime:yyyyMMdd'T'HHmmss'Z'}-{Guid.NewGuid():N}");
        _availableSpaceProvider = availableSpaceProvider;
        _isPublicDirectoryCheck = isPublicDirectoryCheck;
        _sqliteProviderCheck = sqliteProviderCheck;
        _beforeFileBackupHook = beforeFileBackupHook;
        _verifyCopyHook = verifyCopyHook;
        _disposeWaitTimeout = disposeWaitTimeout ?? TimeSpan.FromSeconds(10);

        if (lifetimeToken.CanBeCanceled)
        {
            _lifetimeReg = lifetimeToken.Register(() =>
            {
                try { _disposeCts.Cancel(); }
                catch { }
            });
        }

        // Load existing backup metadata lazily/safely without creating directories or files.
        RefreshCachedSummaryFromDisk();
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsBusy => Volatile.Read(ref _busyFlag) != 0;
    internal string BackupRoot => _backupRoot;

    public void Register(V14Engine v14)
    {
        ArgumentNullException.ThrowIfNull(v14);
        if (IsDisposed) throw new ObjectDisposedException(nameof(BackupEngine));

        var desc = new V14SectionDescriptor
        {
            Slug = "backups",
            ParentTab = "access",
            TargetKey = "v1426",
            TitleRu = "Резервная копия",
            TitleEn = "Database backup",
            Kind = V14SheetKind.O,
            IsPrivate = true,
            PublishRules = false,
            HandleReadAsync = (_, _) => Task.FromResult<(int, object)>((200, GetStatus())),
        };

        IDisposable reg = v14.Register(desc);
        lock (_stateLock)
        {
            if (IsDisposed)
            {
                try { reg.Dispose(); } catch { }
                throw new ObjectDisposedException(nameof(BackupEngine));
            }
            _attachedV14 = v14;
            _v14Registration = reg;
        }
        v14.AttachBackup(this);
    }

    public BackupStatusDto GetStatus()
    {
        if (IsDisposed)
            return new BackupStatusDto(true, false, false, null, "unavailable");

        bool busy = IsBusy;
        var (ready, reason) = CheckReadiness(out _, out _, out _);
        BackupSummaryDto? last;
        lock (_stateLock)
            last = _lastSummary;

        if (last is null)
        {
            var scan = ScanDiskSets();
            if (scan.LatestManifest is not null)
            {
                lock (_stateLock)
                {
                    _lastSummary ??= scan.LatestManifest;
                    if (_lastCompleteUtc is null && scan.LastCompleteUtc is not null)
                        _lastCompleteUtc = scan.LastCompleteUtc;
                    last = _lastSummary;
                }
            }
        }

        return new BackupStatusDto(
            Ok: true,
            Ready: ready,
            Busy: busy,
            Last: last,
            Reason: ready ? null : reason);
    }

    public DateTimeOffset? GetLastCompleteUtc()
    {
        var scan = ScanDiskSets();
        lock (_stateLock)
        {
            if (scan.LastCompleteUtc is not null && (_lastCompleteUtc is null || scan.LastCompleteUtc > _lastCompleteUtc))
                _lastCompleteUtc = scan.LastCompleteUtc;
            if (scan.LatestManifest is not null && _lastSummary is null)
                _lastSummary = scan.LatestManifest;
            return _lastCompleteUtc;
        }
    }

    public BackupStartOutcome TryStartBackup(bool scheduled = false)
    {
        if (IsDisposed || _disposeCts.IsCancellationRequested)
            return new BackupStartOutcome(false, 503, "unavailable", "Backup service is stopping.", null);

        if (!_gate.Wait(0))
            return new BackupStartOutcome(false, 409, "busy", "A backup operation is already running.", null);

        bool handedOff = false;
        try
        {
            if (IsDisposed || _disposeCts.IsCancellationRequested)
                return new BackupStartOutcome(false, 503, "unavailable", "Backup service is stopping.", null);

            var (ready, _) = CheckReadiness(out string? failCode, out int failStatus, out var preflight);
            if (!ready)
            {
                string msg = failCode switch
                {
                    "closed" => "Save databases are not open or cannot be accessed.",
                    "provider" => "SQLite backup provider is unavailable.",
                    "space" => "Insufficient free disk space for database backup.",
                    "unsafe_dir" => "Backup destination directory failed security validation.",
                    _ => "Backup prerequisites are not met.",
                };
                return new BackupStartOutcome(false, failStatus, failCode ?? "unavailable", msg, null);
            }

            DateTimeOffset startedAt = _utcNow().ToUniversalTime();
            string id = _idGenerator(startedAt);
            if (!IsBackupSetDirectoryName(id))
                return new BackupStartOutcome(false, 500, "io", "Generated backup identifier is invalid.", null);

            string setDir = Path.Combine(_backupRoot, id);
            if (!ValidatePathSafety(_rootDir, setDir, out string? pathErr))
                return new BackupStartOutcome(false, 503, "unsafe_dir", pathErr ?? "Unsafe backup target path.", null);

            if (Directory.Exists(setDir) || File.Exists(setDir))
                return new BackupStartOutcome(false, 409, "conflict", "Backup destination name already exists.", null);

            Volatile.Write(ref _busyFlag, 1);

            var tcs = new TaskCompletionSource<BackupRunResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var worker = Task.Run(() =>
            {
                BackupRunResult result;
                try
                {
                    result = ExecuteBackupWorker(id, setDir, preflight!, scheduled);
                }
                catch (Exception ex)
                {
                    string nowUtc = FormatUtc(_utcNow());
                    _log($"[v14-backup] worker failed unexpectedly ({ex.GetType().Name})");
                    result = new BackupRunResult(
                        Ok: false,
                        Complete: false,
                        Scheduled: scheduled,
                        Id: id,
                        State: "failed",
                        Utc: nowUtc,
                        Bytes: 0,
                        Files: [],
                        Code: "io",
                        Error: "Database backup failed.");
                }
                finally
                {
                    Volatile.Write(ref _busyFlag, 0);
                    lock (_stateLock)
                    {
                        if (ReferenceEquals(_activeTask, tcs.Task))
                            _activeTask = null;
                    }
                    try { _gate.Release(); } catch { }
                }

                tcs.TrySetResult(result);
                try { BackupCompleted?.Invoke(result); }
                catch (Exception ex) { _log($"[v14-backup] completion callback error ({ex.GetType().Name})"); }
                return result;
            });
            _ = worker;

            lock (_stateLock)
                _activeTask = tcs.Task;

            handedOff = true;
            return new BackupStartOutcome(true, 202, null, null, id, tcs.Task);
        }
        finally
        {
            if (!handedOff)
            {
                Volatile.Write(ref _busyFlag, 0);
                try { _gate.Release(); } catch { }
            }
        }
    }

    public bool WaitForActiveBackup(TimeSpan timeout)
    {
        Task? pending;
        lock (_stateLock)
            pending = _activeTask;
        if (pending is null) return true;
        try { return pending.Wait(timeout); }
        catch { return true; }
    }

    public BackupDiskScan ScanDiskSets()
    {
        if (!CheckBackupRootSecurity(out _, out _))
            return new BackupDiskScan(0, null, null);
        if (!Directory.Exists(_backupRoot))
            return new BackupDiskScan(0, null, null);

        int count = 0;
        BackupSummaryDto? latest = null;
        DateTimeOffset? latestUtc = null;
        string? latestId = null;
        DateTimeOffset? lastComplete = null;

        try
        {
            foreach (string dir in Directory.EnumerateDirectories(_backupRoot))
            {
                string name = Path.GetFileName(dir);
                if (!IsBackupSetDirectoryName(name))
                    continue;
                if (!ValidatePathSafety(_backupRoot, dir, out _))
                    continue;

                count++;
                string manifestPath = Path.Combine(dir, "manifest.json");
                if (!File.Exists(manifestPath) || !ValidatePathSafety(dir, manifestPath, out _))
                    continue;

                if (!TryReadManifest(manifestPath, out var summary, out bool complete, out DateTimeOffset parsedUtc))
                    continue;

                if (latest is null
                    || parsedUtc > latestUtc
                    || (parsedUtc == latestUtc && StringComparer.Ordinal.Compare(summary.Id, latestId) > 0))
                {
                    latest = summary;
                    latestUtc = parsedUtc;
                    latestId = summary.Id;
                }

                if (complete && (lastComplete is null || parsedUtc > lastComplete.Value))
                    lastComplete = parsedUtc;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log($"[v14-backup] disk scan error ({ex.GetType().Name})");
        }

        return new BackupDiskScan(count, latest, lastComplete);
    }

    sealed record BackupPreflight(string CharactersFullPath, string AuthFullPath, long RequiredBytes);

    (bool Ready, string? Reason) CheckReadiness(out string? code, out int status, out BackupPreflight? preflight)
    {
        code = null;
        status = 200;
        preflight = null;

        if (!IsSqliteProviderAvailable())
        {
            code = "provider";
            status = 503;
            return (false, code);
        }

        if (!CheckBackupRootSecurity(out string? secCode, out _))
        {
            code = secCode ?? "unsafe_dir";
            status = 503;
            return (false, code);
        }

        BackupSourceInfo src;
        try
        {
            src = _sourceProvider();
        }
        catch
        {
            code = "closed";
            status = 503;
            return (false, code);
        }

        if (!src.IsOpen || string.IsNullOrWhiteSpace(src.CharactersPath) || string.IsNullOrWhiteSpace(src.AuthPath))
        {
            code = "closed";
            status = 503;
            return (false, code);
        }

        if (!ValidateSourceDatabaseFile(src.CharactersPath, out string charFull, out _)
            || !ValidateSourceDatabaseFile(src.AuthPath, out string authFull, out _))
        {
            code = "closed";
            status = 503;
            return (false, code);
        }

        StringComparison pathCmp = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (string.Equals(charFull, authFull, pathCmp))
        {
            code = "closed";
            status = 503;
            return (false, code);
        }

        long sumBytes;
        try
        {
            sumBytes = GetDbTotalBytes(charFull) + GetDbTotalBytes(authFull);
        }
        catch
        {
            code = "closed";
            status = 503;
            return (false, code);
        }

        long requiredBytes;
        try
        {
            requiredBytes = checked(sumBytes * 2L);
        }
        catch (OverflowException)
        {
            code = "space";
            status = 507;
            return (false, code);
        }

        long availableBytes = GetAvailableFreeSpace(_backupRoot);
        if (availableBytes < requiredBytes)
        {
            code = "space";
            status = 507;
            return (false, code);
        }

        preflight = new BackupPreflight(charFull, authFull, requiredBytes);
        return (true, null);
    }

    BackupRunResult ExecuteBackupWorker(string id, string setDir, BackupPreflight preflight, bool scheduled)
    {
        CancellationToken ct = _disposeCts.Token;
        EnsureRestrictedDirectory(_backupRoot);
        if (!CheckBackupRootSecurity(out _, out string? secErr))
            throw new IOException(secErr ?? "Backup root failed security check.");

        if (Directory.Exists(setDir) || File.Exists(setDir))
            throw new IOException("Backup set directory already exists.");

        EnsureRestrictedDirectory(setDir);

        var fileResults = new List<BackupFileResult>(2);
        bool allOk = true;
        int okCount = 0;

        var targets = new (string Kind, string SourcePath, string DestFileName)[]
        {
            ("characters", preflight.CharactersFullPath, "characters.db"),
            ("auth", preflight.AuthFullPath, "auth.db"),
        };

        foreach (var (kind, sourcePath, destFileName) in targets)
        {
            if (ct.IsCancellationRequested)
            {
                allOk = false;
                fileResults.Add(new BackupFileResult(kind, "cancelled", FormatUtc(_utcNow()), 0));
                continue;
            }

            string destPath = Path.Combine(setDir, destFileName);
            var single = BackupSingleDatabase(kind, sourcePath, setDir, destPath, ct);
            fileResults.Add(single);
            if (string.Equals(single.State, "ok", StringComparison.Ordinal))
                okCount++;
            else
                allOk = false;
        }

        bool complete = allOk && okCount == targets.Length;
        string state = complete
            ? "complete"
            : okCount > 0
                ? "partial"
                : ct.IsCancellationRequested
                    ? "cancelled"
                    : "failed";

        DateTimeOffset finishUtc = _utcNow().ToUniversalTime();
        string finishUtcText = FormatUtc(finishUtc);
        long totalBytes = 0;
        foreach (var f in fileResults)
            totalBytes += f.Bytes;

        var summary = new BackupSummaryDto(id, state, finishUtcText, totalBytes, [.. fileResults]);

        // Publish manifest LAST via atomic temp-file + move so incomplete runs never look complete.
        bool manifestWritten = TryWriteManifestAtomic(setDir, summary, complete);
        if (!manifestWritten && complete)
        {
            complete = false;
            state = "failed";
            summary = summary with { State = state };
        }

        lock (_stateLock)
        {
            _lastSummary = summary;
            if (complete)
                _lastCompleteUtc = finishUtc;
        }

        return new BackupRunResult(
            Ok: complete,
            Complete: complete,
            Scheduled: scheduled,
            Id: id,
            State: state,
            Utc: finishUtcText,
            Bytes: totalBytes,
            Files: summary.Files,
            Code: complete ? null : (state == "partial" ? "partial" : "failed"),
            Error: complete ? null : "Backup did not complete cleanly for all databases.");
    }

    BackupFileResult BackupSingleDatabase(
        string kind,
        string sourceFullPath,
        string setDir,
        string destFullPath,
        CancellationToken ct)
    {
        try
        {
            _beforeFileBackupHook?.Invoke(kind, destFullPath, ct);
            if (ct.IsCancellationRequested)
                return new BackupFileResult(kind, "cancelled", FormatUtc(_utcNow()), 0);

            if (!ValidateSourceDatabaseFile(sourceFullPath, out string verifiedSource, out _)
                || !ValidatePathSafety(setDir, destFullPath, out _))
            {
                return new BackupFileResult(kind, "failed", FormatUtc(_utcNow()), 0);
            }

            if (File.Exists(destFullPath))
                return new BackupFileResult(kind, "failed", FormatUtc(_utcNow()), 0);

            // Open separate read-only unpooled connection and run VACUUM INTO $dest (no transaction).
            using (var srcConn = OpenReadOnlySqliteConnection(verifiedSource))
            {
                ConfigureBusyTimeout(srcConn, BusyTimeoutMs);
                VerifySqliteVersionForVacuumInto(srcConn);

                using var vacCmd = srcConn.CreateCommand();
                vacCmd.CommandText = "VACUUM INTO $dest";
                vacCmd.CommandTimeout = 120;
                var p = vacCmd.CreateParameter();
                p.ParameterName = "$dest";
                p.Value = destFullPath;
                vacCmd.Parameters.Add(p);
                vacCmd.ExecuteNonQuery();
            }

            TryRestrictFileMode(destFullPath);

            if (!File.Exists(destFullPath) || !ValidatePathSafety(setDir, destFullPath, out _))
                return new BackupFileResult(kind, "failed", FormatUtc(_utcNow()), 0);

            long destBytes = new FileInfo(destFullPath).Length;

            // Open the newly created copy on a separate read-only unpooled connection and run PRAGMA quick_check.
            bool? overrideCheck = _verifyCopyHook?.Invoke(kind, destFullPath);
            bool quickOk = overrideCheck ?? VerifyBackupQuickCheck(destFullPath);
            string verifiedUtc = FormatUtc(_utcNow());

            return new BackupFileResult(
                Kind: kind,
                State: quickOk ? "ok" : "failed",
                Utc: verifiedUtc,
                Bytes: destBytes);
        }
        catch (OperationCanceledException)
        {
            return new BackupFileResult(kind, "cancelled", FormatUtc(_utcNow()), 0);
        }
        catch (Exception ex)
        {
            _log($"[v14-backup] {kind} backup failed ({ex.GetType().Name})");
            long bytes = 0;
            try
            {
                if (File.Exists(destFullPath))
                    bytes = new FileInfo(destFullPath).Length;
            }
            catch { }
            return new BackupFileResult(kind, "failed", FormatUtc(_utcNow()), bytes);
        }
    }

    static bool VerifyBackupQuickCheck(string backupFilePath)
    {
        using var conn = OpenReadOnlySqliteConnection(backupFilePath);
        ConfigureBusyTimeout(conn, BusyTimeoutMs);

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA quick_check;";
        cmd.CommandTimeout = 60;
        using var reader = cmd.ExecuteReader();
        int rowCount = 0;
        bool singleOk = false;
        while (reader.Read())
        {
            rowCount++;
            if (rowCount > 1)
                return false;
            string? val = reader.IsDBNull(0) ? null : reader.GetString(0);
            singleOk = string.Equals(val, "ok", StringComparison.OrdinalIgnoreCase);
        }
        return rowCount == 1 && singleOk;
    }

    static DbConnection OpenReadOnlySqliteConnection(string fullPath)
    {
        var connType = Type.GetType(SqliteConnectionTypeName)
            ?? throw new InvalidOperationException("SQLite provider unavailable.");

        string connStr = BuildReadOnlyConnectionString(fullPath);
        var conn = (DbConnection?)Activator.CreateInstance(connType, connStr)
            ?? throw new InvalidOperationException("Could not create SQLite connection.");
        try
        {
            conn.Open();
            return conn;
        }
        catch
        {
            conn.Dispose();
            throw;
        }
    }

    static string BuildReadOnlyConnectionString(string fullPath)
    {
        var builderType = Type.GetType(SqliteBuilderTypeName);
        if (builderType is not null && Activator.CreateInstance(builderType) is DbConnectionStringBuilder sb)
        {
            sb["Data Source"] = fullPath;
            sb["Mode"] = "ReadOnly";
            sb["Pooling"] = false;
            return sb.ConnectionString;
        }
        var generic = new DbConnectionStringBuilder
        {
            ["Data Source"] = fullPath,
            ["Mode"] = "ReadOnly",
            ["Pooling"] = false,
        };
        return generic.ConnectionString;
    }

    static void ConfigureBusyTimeout(DbConnection conn, int timeoutMs)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA busy_timeout = {timeoutMs};";
        cmd.ExecuteNonQuery();
    }

    static void VerifySqliteVersionForVacuumInto(DbConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT sqlite_version();";
        string? verText = cmd.ExecuteScalar()?.ToString();
        if (string.IsNullOrWhiteSpace(verText) || !Version.TryParse(verText.Trim(), out var ver) || ver < MinVacuumIntoSqliteVersion)
            throw new NotSupportedException("SQLite version does not support read-only VACUUM INTO.");
    }

    bool IsSqliteProviderAvailable()
    {
        if (_sqliteProviderCheck is not null)
        {
            try { return _sqliteProviderCheck(); }
            catch { return false; }
        }
        return Type.GetType(SqliteConnectionTypeName) is not null;
    }

    bool TryWriteManifestAtomic(string setDir, BackupSummaryDto summary, bool complete)
    {
        string manifestPath = Path.Combine(setDir, "manifest.json");
        string tmpPath = Path.Combine(setDir, "manifest.json.tmp." + Guid.NewGuid().ToString("N"));
        if (!ValidatePathSafety(setDir, manifestPath, out _) || !ValidatePathSafety(setDir, tmpPath, out _))
            return false;

        try
        {
            var diskObj = new
            {
                schema = ManifestSchema,
                id = summary.Id,
                complete,
                state = summary.State,
                utc = summary.Utc,
                bytes = summary.Bytes,
                files = summary.Files.Select(f => new
                {
                    kind = f.Kind,
                    file = f.Kind == "characters" ? "characters.db" : f.Kind == "auth" ? "auth.db" : f.Kind + ".db",
                    state = f.State,
                    utc = f.Utc,
                    bytes = f.Bytes,
                }).ToArray(),
            };
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(diskObj, ManifestJsonOptions);
            using (var fs = new FileStream(tmpPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                fs.Write(payload, 0, payload.Length);
                fs.Flush(flushToDisk: true);
            }
            TryRestrictFileMode(tmpPath);
            File.Move(tmpPath, manifestPath, overwrite: true);
            TryRestrictFileMode(manifestPath);
            return true;
        }
        catch (Exception ex)
        {
            _log($"[v14-backup] manifest publish failed ({ex.GetType().Name})");
            TryDeleteTempFileQuietly(tmpPath);
            return false;
        }
    }

    static bool TryReadManifest(
        string manifestPath,
        out BackupSummaryDto summary,
        out bool complete,
        out DateTimeOffset parsedUtc)
    {
        summary = default!;
        complete = false;
        parsedUtc = default;

        try
        {
            string raw = File.ReadAllText(manifestPath, Encoding.UTF8);
            using var doc = JsonDocument.Parse(raw, ReadDocOptions);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return false;
            if (!root.TryGetProperty("id", out var idEl) || idEl.ValueKind != JsonValueKind.String) return false;
            string id = idEl.GetString() ?? "";
            if (!IsBackupSetDirectoryName(id)) return false;

            if (!root.TryGetProperty("state", out var stEl) || stEl.ValueKind != JsonValueKind.String) return false;
            string state = stEl.GetString() ?? "failed";

            if (!root.TryGetProperty("utc", out var utcEl) || utcEl.ValueKind != JsonValueKind.String) return false;
            string utcText = utcEl.GetString() ?? "";
            if (!DateTimeOffset.TryParse(utcText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsedUtc))
                return false;

            long bytes = 0;
            if (root.TryGetProperty("bytes", out var bytesEl) && bytesEl.ValueKind == JsonValueKind.Number && bytesEl.TryGetInt64(out long parsedBytes) && parsedBytes >= 0)
                bytes = parsedBytes;

            complete = root.TryGetProperty("complete", out var compEl) && compEl.ValueKind == JsonValueKind.True;

            var files = new List<BackupFileResult>(2);
            if (root.TryGetProperty("files", out var filesEl) && filesEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in filesEl.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object) continue;
                    string kind = item.TryGetProperty("kind", out var kEl) && kEl.ValueKind == JsonValueKind.String ? (kEl.GetString() ?? "") : "";
                    if (kind is not ("characters" or "auth")) continue;
                    string fState = item.TryGetProperty("state", out var fsEl) && fsEl.ValueKind == JsonValueKind.String ? (fsEl.GetString() ?? "failed") : "failed";
                    string fUtc = item.TryGetProperty("utc", out var fuEl) && fuEl.ValueKind == JsonValueKind.String ? (fuEl.GetString() ?? utcText) : utcText;
                    long fBytes = item.TryGetProperty("bytes", out var fbEl) && fbEl.ValueKind == JsonValueKind.Number && fbEl.TryGetInt64(out long b) && b >= 0 ? b : 0;
                    files.Add(new BackupFileResult(kind, fState, fUtc, fBytes));
                }
            }

            summary = new BackupSummaryDto(id, state, FormatUtc(parsedUtc), bytes, [.. files]);
            return true;
        }
        catch
        {
            return false;
        }
    }

    void RefreshCachedSummaryFromDisk()
    {
        var scan = ScanDiskSets();
        lock (_stateLock)
        {
            _lastSummary = scan.LatestManifest;
            _lastCompleteUtc = scan.LastCompleteUtc;
        }
    }

    bool CheckBackupRootSecurity(out string? code, out string? error)
    {
        code = null;
        error = null;

        if (!ValidatePathSafety(_rootDir, _backupRoot, out string? pathErr))
        {
            code = "unsafe_dir";
            error = pathErr ?? "Unsafe backup directory path.";
            return false;
        }

        // Refuse UNC/network shares and public or Web-served directories.
        if (_backupRoot.StartsWith(@"\\", StringComparison.Ordinal) || _backupRoot.StartsWith("//", StringComparison.Ordinal))
        {
            code = "unsafe_dir";
            error = "Backup directory cannot reside on a network share.";
            return false;
        }

        if (_webRoot is not null && IsSameOrSubPath(_webRoot, _backupRoot))
        {
            code = "unsafe_dir";
            error = "Backup directory cannot reside inside Web root.";
            return false;
        }

        string defaultWeb = Path.Combine(_rootDir, "Web");
        if (IsSameOrSubPath(defaultWeb, _backupRoot))
        {
            code = "unsafe_dir";
            error = "Backup directory cannot reside inside Web root.";
            return false;
        }

        if (IsInsidePublicFolder(_backupRoot))
        {
            code = "unsafe_dir";
            error = "Backup directory cannot reside inside a public folder.";
            return false;
        }

        if (!OperatingSystem.IsWindows() && Directory.Exists(_backupRoot))
        {
            try
            {
                var mode = File.GetUnixFileMode(_backupRoot);
                const UnixFileMode publicBits =
                    UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
                    UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
                if ((mode & publicBits) != 0)
                {
                    code = "unsafe_dir";
                    error = "Backup directory permissions must be restricted to the service owner.";
                    return false;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                code = "unsafe_dir";
                error = "Could not inspect backup directory permissions.";
                return false;
            }
        }

        if (_isPublicDirectoryCheck is not null)
        {
            try
            {
                if (_isPublicDirectoryCheck(_backupRoot))
                {
                    code = "unsafe_dir";
                    error = "Backup directory is exposed publicly.";
                    return false;
                }
            }
            catch
            {
                code = "unsafe_dir";
                error = "Backup directory permission check failed.";
                return false;
            }
        }

        return true;
    }

    static bool IsInsidePublicFolder(string fullPath)
    {
        string?[] publicRoots =
        [
            Environment.GetEnvironmentVariable("PUBLIC"),
            TrySpecialFolder(Environment.SpecialFolder.CommonDocuments),
            TrySpecialFolder(Environment.SpecialFolder.CommonDesktopDirectory),
        ];

        foreach (string? rawRoot in publicRoots)
        {
            if (string.IsNullOrWhiteSpace(rawRoot)) continue;
            try
            {
                string pubFull = Path.GetFullPath(rawRoot);
                if (IsSameOrSubPath(pubFull, fullPath))
                    return true;
            }
            catch { }
        }
        return false;
    }

    static string? TrySpecialFolder(Environment.SpecialFolder folder)
    {
        try
        {
            string val = Environment.GetFolderPath(folder);
            return string.IsNullOrWhiteSpace(val) ? null : val;
        }
        catch
        {
            return null;
        }
    }

    static bool IsSameOrSubPath(string parentDir, string candidate)
    {
        string p = Path.GetFullPath(parentDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string c = Path.GetFullPath(candidate).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        StringComparison cmp = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (string.Equals(p, c, cmp)) return true;
        string rel = Path.GetRelativePath(p, c);
        return !Path.IsPathRooted(rel)
            && rel != ".."
            && !rel.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && !rel.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal);
    }

    static bool ValidateSourceDatabaseFile(string rawPath, out string fullPath, out string? error)
    {
        fullPath = "";
        error = null;
        if (string.IsNullOrWhiteSpace(rawPath) || rawPath.IndexOf('\0') >= 0)
        {
            error = "Invalid database path.";
            return false;
        }

        try
        {
            fullPath = Path.GetFullPath(rawPath);
        }
        catch
        {
            error = "Invalid database path.";
            return false;
        }

        if (!File.Exists(fullPath) || Directory.Exists(fullPath))
        {
            error = "Database file does not exist.";
            return false;
        }

        // Check the file and every ancestor directory segment for symlinks/junctions.
        if (!ValidateAncestorSegmentsNoReparse(fullPath, out error))
            return false;

        return true;
    }

    static bool ValidateAncestorSegmentsNoReparse(string fullPath, out string? error)
    {
        error = null;
        try
        {
            string? pathRoot = Path.GetPathRoot(fullPath);
            if (string.IsNullOrEmpty(pathRoot))
            {
                error = "Could not resolve path root.";
                return false;
            }
            string remainder = fullPath[pathRoot.Length..];
            string[] parts = remainder.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] is "." or ".." || parts[i].IndexOf('\0') >= 0)
                {
                    error = "Path traversal segment rejected.";
                    return false;
                }
                if (OperatingSystem.IsWindows() && parts[i].Contains(':', StringComparison.Ordinal))
                {
                    error = "Alternate data stream syntax rejected.";
                    return false;
                }
            }
            string current = pathRoot;
            for (int i = 0; i < parts.Length; i++)
            {
                current = Path.Combine(current, parts[i]);
                if (!File.Exists(current) && !Directory.Exists(current))
                    break;
                if (IsReparseOrLink(current))
                {
                    error = "Refusing symlink or junction in path.";
                    return false;
                }
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = "Could not inspect path attributes.";
            return false;
        }
    }

    internal static bool ValidatePathSafety(string rootDir, string candidatePath, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(rootDir) || string.IsNullOrWhiteSpace(candidatePath)
            || rootDir.IndexOf('\0') >= 0 || candidatePath.IndexOf('\0') >= 0)
        {
            error = "Invalid path.";
            return false;
        }

        string fullRoot;
        string fullCandidate;
        try
        {
            fullRoot = Path.GetFullPath(rootDir);
            fullCandidate = Path.GetFullPath(candidatePath);
        }
        catch
        {
            error = "Invalid path.";
            return false;
        }

        string rel = Path.GetRelativePath(fullRoot, fullCandidate);
        if (Path.IsPathRooted(rel)
            || rel == ".."
            || rel.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || rel.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
        {
            error = "Path escapes allowed root directory.";
            return false;
        }

        if (Directory.Exists(fullRoot) && IsReparseOrLink(fullRoot))
        {
            error = "Refusing symlink or junction root directory.";
            return false;
        }

        string[] parts = rel.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string seg = parts[i];
            if (seg == ".") continue;
            if (seg == ".." || seg.IndexOf('\0') >= 0)
            {
                error = "Path traversal segment rejected.";
                return false;
            }
            if (OperatingSystem.IsWindows() && seg.Contains(':', StringComparison.Ordinal))
            {
                error = "Alternate data stream syntax rejected.";
                return false;
            }
        }

        string current = fullRoot;
        for (int i = 0; i < parts.Length; i++)
        {
            string seg = parts[i];
            if (seg == ".") continue;

            current = Path.Combine(current, seg);
            if (!File.Exists(current) && !Directory.Exists(current))
                break;

            try
            {
                if (IsReparseOrLink(current))
                {
                    error = "Refusing symlink or junction in backup path.";
                    return false;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                error = "Could not inspect path attributes.";
                return false;
            }
        }

        return true;
    }

    static bool IsReparseOrLink(string path)
    {
        var attrs = File.GetAttributes(path);
        if ((attrs & FileAttributes.ReparsePoint) != 0)
            return true;
        if (Directory.Exists(path))
            return new DirectoryInfo(path).LinkTarget is not null;
        if (File.Exists(path))
            return new FileInfo(path).LinkTarget is not null;
        return false;
    }

    public static bool IsBackupSetDirectoryName(string? name)
    {
        // Strict format: yyyyMMddTHHmmssZ-<32 lowercase hex> (total length 49)
        if (string.IsNullOrEmpty(name) || name.Length != 49)
            return false;
        if (name[8] != 'T' || name[15] != 'Z' || name[16] != '-')
            return false;
        for (int i = 0; i < 8; i++)
            if (!char.IsAsciiDigit(name[i])) return false;
        for (int i = 9; i < 15; i++)
            if (!char.IsAsciiDigit(name[i])) return false;
        for (int i = 17; i < 49; i++)
        {
            char c = name[i];
            if (!(char.IsAsciiDigit(c) || c is >= 'a' and <= 'f'))
                return false;
        }
        return DateTime.TryParseExact(
            name.AsSpan(0, 16),
            "yyyyMMdd'T'HHmmss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out _);
    }

    long GetAvailableFreeSpace(string path)
    {
        if (_availableSpaceProvider is not null)
        {
            try { return _availableSpaceProvider(path); }
            catch { return 0; }
        }
        try
        {
            string? root = Path.GetPathRoot(Path.GetFullPath(path));
            if (string.IsNullOrEmpty(root)) return 0;
            return new DriveInfo(root).AvailableFreeSpace;
        }
        catch
        {
            return 0;
        }
    }

    static long GetDbTotalBytes(string dbFullPath)
    {
        long total = new FileInfo(dbFullPath).Length;
        string walPath = dbFullPath + "-wal";
        if (File.Exists(walPath))
            total += new FileInfo(walPath).Length;
        return total;
    }

    static BackupSourceInfo DefaultSourceProvider()
    {
        if (!Saves.IsOpen)
            return new BackupSourceInfo(false, null, null);
        // SaveDatabase lives in GameServer.Storage (loaded at runtime, not referenced by mod scripts at compile time).
        object? db = typeof(Saves).GetProperty("Db")?.GetValue(null);
        if (db is null)
            return new BackupSourceInfo(false, null, null);
        var dbType = db.GetType();
        string? charPath = dbType.GetProperty("Path")?.GetValue(db) as string;
        string? authPath = dbType.GetProperty("AuthPath")?.GetValue(db) as string;
        return new BackupSourceInfo(true, charPath, authPath);
    }

    static void EnsureRestrictedDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            if (OperatingSystem.IsWindows())
            {
                Directory.CreateDirectory(path);
            }
            else
            {
                Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }
        if (!OperatingSystem.IsWindows())
        {
            try
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
            catch { }
        }
    }

    internal static void TryRestrictFileMode(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        try
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        catch { }
    }

    static void TryDeleteTempFileQuietly(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch { }
    }

    internal static string FormatUtc(DateTimeOffset dto) =>
        dto.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        try { _lifetimeReg.Dispose(); } catch { }
        try { _disposeCts.Cancel(); } catch { }

        bool drained = WaitForActiveBackup(_disposeWaitTimeout);
        if (!drained)
            _log("[v14-backup] shutdown timed out waiting for active backup worker");

        V14Engine? v14;
        IDisposable? reg;
        lock (_stateLock)
        {
            v14 = _attachedV14;
            reg = _v14Registration;
            _attachedV14 = null;
            _v14Registration = null;
        }

        v14?.DetachBackup(this);
        try { reg?.Dispose(); } catch { }

        if (drained)
        {
            try { _disposeCts.Dispose(); } catch { }
            try { _gate.Dispose(); } catch { }
        }
    }
}
