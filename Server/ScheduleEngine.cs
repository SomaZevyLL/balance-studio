using System.Text;

namespace BalanceStudio;

public sealed record ScheduleStatusDto(
    bool Ok,
    ScheduleConfig Config,
    string? NextUtc,
    string State,
    long Version,
    int SetsCount);

public sealed record ScheduleUpdateOutcome(
    bool Ok,
    int Status,
    string? Code,
    string? Error,
    ScheduleStatusDto? Payload,
    long CurrentVersion);

public enum ScheduleTickAction
{
    None,
    Off,
    PausedLimit,
    Busy,
    NotDue,
    RanComplete,
    RanFailedRetryScheduled,
    StartFailedRetryScheduled,
}

/// <summary>
/// Profile O automated backup scheduler (V14-27).
/// Runs at most one <see cref="PeriodicTimer"/> (60s default) only while enabled,
/// shares <see cref="BackupEngine"/>'s single execution gate, pauses cleanly at <c>maxSets</c>
/// without deleting any files, schedules 30-minute retries on failure, computes all deadlines
/// in DST-independent UTC, and shuts down idempotently without deadlocks.
/// </summary>
public sealed class ScheduleEngine : IDisposable
{
    public static readonly TimeSpan DefaultTickInterval = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan FailureRetryDelay = TimeSpan.FromMinutes(30);

    readonly BackupEngine _backup;
    readonly string _rootDir;
    readonly string _configPath;
    readonly string _statePath;
    readonly string _ownerId;
    readonly Action<string> _log;
    readonly Func<DateTimeOffset> _utcNow;
    readonly TimeSpan _tickInterval;
    readonly TimeSpan _disposeWaitTimeout;
    readonly bool _subscribeSaveFlush;

    readonly object _lock = new();
    ScheduleConfig _config;
    ScheduleStateMarker _marker;
    long _version;
    CancellationToken _lifetimeToken;
    CancellationTokenSource? _timerCts;
    Task? _timerLoopTask;
    int _timerActiveFlag;
    int _started;
    int _disposed;
    long _lastSaveFlushUtcTicks;

    IDisposable? _flushSub;
    V14Engine? _attachedV14;
    IDisposable? _v14Registration;

    public ScheduleEngine(
        BackupEngine backup,
        Action<string> log,
        string? ownerId = null,
        string? rootDir = null,
        Func<DateTimeOffset>? utcNow = null,
        TimeSpan? tickInterval = null,
        TimeSpan? disposeWaitTimeout = null,
        bool subscribeSaveFlush = true)
    {
        _backup = backup ?? throw new ArgumentNullException(nameof(backup));
        _log = log ?? (_ => { });
        _ownerId = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio" : ownerId;
        _rootDir = Path.GetFullPath(string.IsNullOrWhiteSpace(rootDir) ? Directory.GetCurrentDirectory() : rootDir);
        _configPath = Path.Combine(_rootDir, "data", "mods", "balance-studio-v14-schedule.json");
        _statePath = Path.Combine(_rootDir, "data", "mods", "balance-studio-v14-schedule-state.json");
        _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
        _tickInterval = tickInterval is { } ti && ti > TimeSpan.Zero ? ti : DefaultTickInterval;
        _disposeWaitTimeout = disposeWaitTimeout ?? TimeSpan.FromSeconds(10);
        _subscribeSaveFlush = subscribeSaveFlush;

        // Read existing config & state safely without creating files on clean startup.
        _config = LoadConfigFromDisk();
        _marker = LoadStateFromDisk();

        // If config on disk says enabled=true but no state marker exists yet and no complete backup
        // exists on disk, anchor enabledUtc in memory to startup UTC rather than firing immediately.
        if (_config.Enabled && _marker.EnabledUtc is null && _backup.GetLastCompleteUtc() is null)
            _marker = _marker with { EnabledUtc = ScheduleConfig.FormatUtc(_utcNow()) };
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsTimerActive => Volatile.Read(ref _timerActiveFlag) != 0;
    public long LastSaveFlushUtcTicks => Volatile.Read(ref _lastSaveFlushUtcTicks);
    internal string ConfigPath => _configPath;
    internal string StatePath => _statePath;

    public void Register(V14Engine v14)
    {
        ArgumentNullException.ThrowIfNull(v14);
        if (IsDisposed) throw new ObjectDisposedException(nameof(ScheduleEngine));

        var desc = new V14SectionDescriptor
        {
            Slug = "schedule",
            ParentTab = "access",
            TargetKey = "v1427",
            TitleRu = "Расписание копий",
            TitleEn = "Backup schedule",
            Kind = V14SheetKind.O,
            IsPrivate = true,
            PublishRules = false,
            HandleReadAsync = (_, _) => Task.FromResult<(int, object)>((200, GetStatus())),
        };

        IDisposable reg = v14.Register(desc);
        lock (_lock)
        {
            if (IsDisposed)
            {
                try { reg.Dispose(); } catch { }
                throw new ObjectDisposedException(nameof(ScheduleEngine));
            }
            _attachedV14 = v14;
            _v14Registration = reg;
        }
        v14.AttachSchedule(this);
    }

    public void Start(CancellationToken lifetimeToken = default)
    {
        if (IsDisposed) return;
        if (Interlocked.Exchange(ref _started, 1) != 0) return;

        _lifetimeToken = lifetimeToken;
        _backup.BackupCompleted += OnBackupCompleted;

        if (_subscribeSaveFlush)
        {
            try
            {
                // Non-blocking lock-free signal observation only; backup completion comes strictly from verified V14-26 manifest.
                _flushSub = GameEvents.BeforeSaveFlush.Add(_ownerId, OnBeforeSaveFlush);
            }
            catch (Exception ex)
            {
                _log($"[v14-schedule] BeforeSaveFlush hook unavailable ({ex.GetType().Name})");
            }
        }

        lock (_lock)
        {
            if (!IsDisposed && _config.Enabled)
                StartTimerLocked();
        }
    }

    void OnBeforeSaveFlush()
    {
        // Strictly lock-free, allocation-free, non-blocking timestamp update on game/shutdown flush thread.
        Volatile.Write(ref _lastSaveFlushUtcTicks, _utcNow().UtcTicks);
    }

    void OnBackupCompleted(BackupRunResult result)
    {
        if (IsDisposed || !result.Complete) return;
        // Any verified complete backup (manual or scheduled) clears pending error retry state.
        lock (_lock)
        {
            if (IsDisposed || _marker.RetryUtc is null) return;
            var nextMarker = _marker with { RetryUtc = null };
            if (TryWriteStateFileAtomic(nextMarker))
                _marker = nextMarker;
        }
    }

    public ScheduleStatusDto GetStatus()
    {
        ScheduleConfig cfg;
        ScheduleStateMarker marker;
        long ver;
        lock (_lock)
        {
            cfg = _config;
            marker = _marker;
            ver = _version;
        }

        DateTimeOffset now = _utcNow().ToUniversalTime();
        var scan = _backup.ScanDiskSets();
        var (state, nextUtc) = ComputeStateAndNext(cfg, marker, now, scan, _backup.IsBusy);

        return new ScheduleStatusDto(
            Ok: true,
            Config: cfg,
            NextUtc: nextUtc,
            State: state,
            Version: ver,
            SetsCount: scan.SetsCount);
    }

    public ScheduleUpdateOutcome UpdateConfig(long expectedVersion, ScheduleConfig nextCfg)
    {
        if (IsDisposed)
            return new ScheduleUpdateOutcome(false, 503, "unavailable", "Backup schedule service is not running.", null, 0);

        Task? oldTimerTaskToAwait = null;
        CancellationTokenSource? oldTimerCtsToDispose = null;

        lock (_lock)
        {
            if (IsDisposed)
                return new ScheduleUpdateOutcome(false, 503, "unavailable", "Backup schedule service is not running.", null, _version);

            if (expectedVersion != _version)
            {
                return new ScheduleUpdateOutcome(
                    Ok: false,
                    Status: 409,
                    Code: "conflict",
                    Error: "Schedule version conflict. Reload and retry.",
                    Payload: null,
                    CurrentVersion: _version);
            }

            if (!BackupEngine.ValidatePathSafety(_rootDir, _configPath, out string? pathErr)
                || !BackupEngine.ValidatePathSafety(_rootDir, _statePath, out pathErr))
            {
                return new ScheduleUpdateOutcome(false, 500, "io", pathErr ?? "Unsafe schedule config path.", null, _version);
            }

            ScheduleConfig prevCfg = _config;
            ScheduleStateMarker prevMarker = _marker;
            ScheduleStateMarker nextMarker = prevMarker;
            bool writeMarker = false;

            DateTimeOffset now = _utcNow().ToUniversalTime();
            if (!prevCfg.Enabled && nextCfg.Enabled)
            {
                // First/fresh enable: next run is intervalHours from enable time.
                nextMarker = new ScheduleStateMarker(EnabledUtc: ScheduleConfig.FormatUtc(now), RetryUtc: null);
                writeMarker = true;
            }
            else if (prevCfg.Enabled && nextCfg.Enabled && nextMarker.EnabledUtc is null)
            {
                nextMarker = nextMarker with { EnabledUtc = ScheduleConfig.FormatUtc(now) };
                writeMarker = true;
            }
            else if (prevCfg.Enabled && !nextCfg.Enabled && nextMarker.RetryUtc is not null)
            {
                nextMarker = nextMarker with { RetryUtc = null };
                writeMarker = true;
            }

            if (!TryWriteConfigFileAtomic(nextCfg))
                return new ScheduleUpdateOutcome(false, 500, "io", "Could not save schedule configuration to disk.", null, _version);

            if (writeMarker && !TryWriteStateFileAtomic(nextMarker))
            {
                // Compensate config file on marker write failure.
                _ = TryWriteConfigFileAtomic(prevCfg);
                return new ScheduleUpdateOutcome(false, 500, "io", "Could not save schedule state to disk.", null, _version);
            }

            _config = nextCfg;
            _marker = nextMarker;
            _version++;

            if (nextCfg.Enabled)
            {
                if (Volatile.Read(ref _started) != 0 && _timerLoopTask is null)
                    StartTimerLocked();
            }
            else
            {
                (oldTimerCtsToDispose, oldTimerTaskToAwait) = DetachTimerLocked();
            }
        }

        // Stop old timer strictly outside _lock to avoid any deadlock.
        StopDetachedTimer(oldTimerCtsToDispose, oldTimerTaskToAwait, TimeSpan.FromSeconds(3));

        return new ScheduleUpdateOutcome(true, 200, null, null, GetStatus(), GetVersion());
    }

    long GetVersion()
    {
        lock (_lock) return _version;
    }

    public async Task<ScheduleTickAction> EvaluateOnceAsync(CancellationToken ct = default)
    {
        if (IsDisposed || ct.IsCancellationRequested)
            return ScheduleTickAction.None;

        ScheduleConfig cfg;
        ScheduleStateMarker marker;
        lock (_lock)
        {
            if (IsDisposed) return ScheduleTickAction.None;
            cfg = _config;
            marker = _marker;
        }

        if (!cfg.Enabled)
            return ScheduleTickAction.Off;

        var scan = _backup.ScanDiskSets();
        if (scan.SetsCount >= cfg.MaxSets)
            return ScheduleTickAction.PausedLimit;

        if (_backup.IsBusy)
            return ScheduleTickAction.Busy;

        DateTimeOffset now = _utcNow().ToUniversalTime();
        DateTimeOffset? nextDue = ComputeNextDueUtc(cfg, marker, now, scan.LastCompleteUtc);
        if (nextDue is null || now < nextDue.Value)
            return ScheduleTickAction.NotDue;

        var start = _backup.TryStartBackup(scheduled: true);
        if (!start.Ok)
        {
            if (start.Status == 409 && string.Equals(start.Code, "busy", StringComparison.Ordinal))
                return ScheduleTickAction.Busy;

            if (!IsDisposed && !ct.IsCancellationRequested)
                ScheduleRetryAfterFailure();
            return ScheduleTickAction.StartFailedRetryScheduled;
        }

        if (start.RunTask is null)
            return ScheduleTickAction.None;

        BackupRunResult result;
        try
        {
            result = await start.RunTask.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log($"[v14-schedule] scheduled backup await error ({ex.GetType().Name})");
            if (!IsDisposed && !ct.IsCancellationRequested)
                ScheduleRetryAfterFailure();
            return ScheduleTickAction.RanFailedRetryScheduled;
        }

        if (result.Complete)
        {
            ClearRetryAfterSuccess();
            return ScheduleTickAction.RanComplete;
        }

        if (!IsDisposed && !ct.IsCancellationRequested && !string.Equals(result.State, "cancelled", StringComparison.Ordinal))
            ScheduleRetryAfterFailure();
        return ScheduleTickAction.RanFailedRetryScheduled;
    }

    void ScheduleRetryAfterFailure()
    {
        lock (_lock)
        {
            if (IsDisposed || !_config.Enabled) return;
            string retryUtc = ScheduleConfig.FormatUtc(_utcNow().ToUniversalTime().Add(FailureRetryDelay));
            var nextMarker = _marker with { RetryUtc = retryUtc };
            _marker = nextMarker;
            _ = TryWriteStateFileAtomic(nextMarker);
        }
    }

    void ClearRetryAfterSuccess()
    {
        lock (_lock)
        {
            if (IsDisposed || _marker.RetryUtc is null) return;
            var nextMarker = _marker with { RetryUtc = null };
            _marker = nextMarker;
            _ = TryWriteStateFileAtomic(nextMarker);
        }
    }

    void StartTimerLocked()
    {
        if (IsDisposed || _timerLoopTask is not null) return;

        var cts = _lifetimeToken.CanBeCanceled
            ? CancellationTokenSource.CreateLinkedTokenSource(_lifetimeToken)
            : new CancellationTokenSource();
        _timerCts = cts;
        Volatile.Write(ref _timerActiveFlag, 1);

        var token = cts.Token;
        _timerLoopTask = Task.Run(async () =>
        {
            try
            {
                using var timer = new PeriodicTimer(_tickInterval);
                while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                {
                    if (IsDisposed || token.IsCancellationRequested) break;
                    try
                    {
                        await EvaluateOnceAsync(token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _log($"[v14-schedule] tick error ({ex.GetType().Name})");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Normal timer cancellation on disable or mod unload.
            }
            finally
            {
                lock (_lock)
                {
                    if (ReferenceEquals(_timerCts, cts))
                    {
                        _timerCts = null;
                        _timerLoopTask = null;
                        Volatile.Write(ref _timerActiveFlag, 0);
                    }
                }
            }
        });
    }

    (CancellationTokenSource? Cts, Task? LoopTask) DetachTimerLocked()
    {
        var cts = _timerCts;
        var loop = _timerLoopTask;
        _timerCts = null;
        _timerLoopTask = null;
        Volatile.Write(ref _timerActiveFlag, 0);
        return (cts, loop);
    }

    void StopDetachedTimer(CancellationTokenSource? cts, Task? loopTask, TimeSpan timeout)
    {
        if (cts is not null)
        {
            try { cts.Cancel(); } catch { }
        }
        bool drained = true;
        if (loopTask is not null)
        {
            try { drained = loopTask.Wait(timeout); }
            catch { drained = true; }
            if (!drained)
                _log("[v14-schedule] timed out waiting for schedule timer loop to stop");
        }
        if (drained && cts is not null)
        {
            try { cts.Dispose(); } catch { }
        }
    }

    static (string State, string? NextUtc) ComputeStateAndNext(
        ScheduleConfig cfg,
        ScheduleStateMarker marker,
        DateTimeOffset nowUtc,
        BackupDiskScan scan,
        bool isBusy)
    {
        if (!cfg.Enabled)
            return ("off", null);

        if (scan.SetsCount >= cfg.MaxSets)
            return ("paused_limit", null);

        DateTimeOffset? next = ComputeNextDueUtc(cfg, marker, nowUtc, scan.LastCompleteUtc);
        bool inRetry = ScheduleConfig.TryParseUtc(marker.RetryUtc, out var retryAt)
            && (!scan.LastCompleteUtc.HasValue || retryAt > scan.LastCompleteUtc.Value);

        string state = isBusy
            ? "running"
            : inRetry
                ? "retry"
                : "scheduled";

        return (state, next.HasValue ? ScheduleConfig.FormatUtc(next.Value) : null);
    }

    static DateTimeOffset? ComputeNextDueUtc(
        ScheduleConfig cfg,
        ScheduleStateMarker marker,
        DateTimeOffset nowUtc,
        DateTimeOffset? lastCompleteUtc)
    {
        if (!cfg.Enabled) return null;

        if (ScheduleConfig.TryParseUtc(marker.RetryUtc, out var retryAt)
            && (!lastCompleteUtc.HasValue || retryAt > lastCompleteUtc.Value))
        {
            return retryAt.ToUniversalTime();
        }

        DateTimeOffset? enabledAt = ScheduleConfig.TryParseUtc(marker.EnabledUtc, out var parsedEnabled)
            ? parsedEnabled.ToUniversalTime()
            : null;

        DateTimeOffset anchor;
        if (lastCompleteUtc.HasValue && enabledAt.HasValue)
            anchor = lastCompleteUtc.Value >= enabledAt.Value ? lastCompleteUtc.Value : enabledAt.Value;
        else if (lastCompleteUtc.HasValue)
            anchor = lastCompleteUtc.Value;
        else if (enabledAt.HasValue)
            anchor = enabledAt.Value;
        else
            anchor = nowUtc;

        return anchor.ToUniversalTime().Add(TimeSpan.FromHours(cfg.IntervalHours));
    }

    ScheduleConfig LoadConfigFromDisk()
    {
        try
        {
            if (!BackupEngine.ValidatePathSafety(_rootDir, _configPath, out _))
                return ScheduleConfig.Default;
            if (!File.Exists(_configPath))
                return ScheduleConfig.Default;
            string raw = File.ReadAllText(_configPath, Encoding.UTF8);
            return ScheduleConfig.ParseFromDisk(raw, _log);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log($"[v14-schedule] could not read schedule config ({ex.GetType().Name}); using defaults");
            return ScheduleConfig.Default;
        }
    }

    ScheduleStateMarker LoadStateFromDisk()
    {
        try
        {
            if (!BackupEngine.ValidatePathSafety(_rootDir, _statePath, out _))
                return ScheduleStateMarker.Empty;
            if (!File.Exists(_statePath))
                return ScheduleStateMarker.Empty;
            string raw = File.ReadAllText(_statePath, Encoding.UTF8);
            return ScheduleStateMarker.ParseFromDisk(raw, _log);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log($"[v14-schedule] could not read schedule state ({ex.GetType().Name}); ignoring");
            return ScheduleStateMarker.Empty;
        }
    }

    bool TryWriteConfigFileAtomic(ScheduleConfig cfg) =>
        TryWriteJsonAtomic(_configPath, ScheduleConfig.Serialize(cfg));

    bool TryWriteStateFileAtomic(ScheduleStateMarker marker) =>
        TryWriteJsonAtomic(_statePath, ScheduleStateMarker.Serialize(marker));

    bool TryWriteJsonAtomic(string targetPath, string jsonText)
    {
        if (!BackupEngine.ValidatePathSafety(_rootDir, targetPath, out _))
            return false;

        string? dir = Path.GetDirectoryName(targetPath);
        if (string.IsNullOrEmpty(dir))
            return false;
        if (!BackupEngine.ValidatePathSafety(_rootDir, dir, out _))
            return false;

        string tmpPath = targetPath + ".tmp." + Guid.NewGuid().ToString("N");
        try
        {
            Directory.CreateDirectory(dir);
            byte[] bytes = new UTF8Encoding(false).GetBytes(jsonText);
            using (var fs = new FileStream(tmpPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(flushToDisk: true);
            }
            BackupEngine.TryRestrictFileMode(tmpPath);
            File.Move(tmpPath, targetPath, overwrite: true);
            BackupEngine.TryRestrictFileMode(targetPath);
            return true;
        }
        catch (Exception ex)
        {
            _log($"[v14-schedule] atomic write failed ({ex.GetType().Name})");
            try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
            return false;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        _backup.BackupCompleted -= OnBackupCompleted;

        var flushSub = Interlocked.Exchange(ref _flushSub, null);
        try { flushSub?.Dispose(); } catch { }

        CancellationTokenSource? cts;
        Task? loopTask;
        V14Engine? v14;
        IDisposable? reg;
        lock (_lock)
        {
            (cts, loopTask) = DetachTimerLocked();
            v14 = _attachedV14;
            reg = _v14Registration;
            _attachedV14 = null;
            _v14Registration = null;
        }

        // Stop timer loop and wait for any running backup operation before releasing resources.
        StopDetachedTimer(cts, loopTask, _disposeWaitTimeout);
        _ = _backup.WaitForActiveBackup(_disposeWaitTimeout);

        v14?.DetachSchedule(this);
        try { reg?.Dispose(); } catch { }
    }
}
