using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BalanceStudio;

public enum ModuleFieldKind
{
    Choice,
    Number,
    Integer,
    Bool,
}

public sealed record ModuleFieldSpec(
    string Key,
    ModuleFieldKind Kind,
    string ExpectedSchemaType,
    bool RequireInteger,
    double? Min = null,
    double? Max = null,
    double? Step = null,
    string[]? Options = null,
    string Applies = "now",
    string Group = "main");

public sealed record ModuleAdapterSpec(
    string Id,
    string RelativeSchemaDir,
    string Applies,
    bool StrictFieldIsolation,
    IReadOnlyList<ModuleFieldSpec> Fields)
{
    public ImmutableDictionary<string, ModuleFieldSpec> FieldMap { get; } =
        Fields.ToImmutableDictionary(f => f.Key, StringComparer.Ordinal);
}

public sealed record ModuleDiffItem(string Key, object? Before, object? After);

public sealed record ModuleAuditRecord(
    long UnixMs,
    string Actor,
    string ModuleId,
    string[] Keys,
    string Action);

public sealed record ModuleSummaryDto(
    string Id,
    string Status,
    bool External,
    string Stamp,
    int OverridesCount,
    bool Writable,
    string Applies,
    long? LastWriteUnixMs,
    long? LastReloadUnixMs);

public sealed record ModuleSchemaFieldDto(
    string Key,
    string Type,
    bool RequireInteger,
    object? Default,
    double? Min,
    double? Max,
    double? Step,
    string[]? Options,
    string Applies,
    string Group);

public sealed record ModuleGetOutcome(
    bool Ok,
    int Status,
    string? Code,
    string? Error,
    object? Payload);

public sealed record ModulePreviewOutcome(
    bool Ok,
    int Status,
    string? Code,
    string? Error,
    string? Stamp,
    bool External,
    IReadOnlyList<ModuleDiffItem>? Diff,
    string? Token,
    bool Writable,
    string? FlatJson);

public sealed record ModuleApplyOutcome(
    bool Ok,
    int Status,
    string? Code,
    string? Error,
    string? StatusText,
    string? Stamp,
    string? BackupPath);

/// <summary>
/// Safe operational (Profile O) manager for core module user overrides under <c>data/modules/&lt;Id&gt;.json</c>.
/// Implements V14-12 (Game aiTimingMode + generic guarded override flow) and V14-13 (Settlers, Wildwood, Shrines).
/// Never writes defaults on startup, never modifies core schemas, never creates its own ModHost, and never discloses
/// adjacent private properties (such as Game.legacySourceCharacter).
/// </summary>
public sealed class ModulesEngine : IDisposable
{
    public const int MaxChangesPerRequest = 16;
    public const int TokenLifetimeSeconds = 60;
    const int MaxPendingTokens = 128;
    const int MaxAuditRecords = 64;

    static readonly JsonSerializerOptions WriteFileJsonOptions = new()
    {
        WriteIndented = true,
    };

    static readonly ImmutableArray<ModuleAdapterSpec> BuiltInAdapters =
    [
        new ModuleAdapterSpec(
            Id: "Game",
            RelativeSchemaDir: "Game",
            Applies: "nextArea",
            StrictFieldIsolation: true,
            Fields:
            [
                new ModuleFieldSpec(
                    Key: "aiTimingMode",
                    Kind: ModuleFieldKind.Choice,
                    ExpectedSchemaType: "choice",
                    RequireInteger: false,
                    Options: ["base", "budgeted"],
                    Applies: "nextArea",
                    Group: "ai"),
            ]),
        new ModuleAdapterSpec(
            Id: "Settlers",
            RelativeSchemaDir: Path.Combine("Content", "Settlers"),
            Applies: "now",
            StrictFieldIsolation: false,
            Fields:
            [
                new ModuleFieldSpec("goldBurnRateMultiplier", ModuleFieldKind.Number, "number", false, 0, 100, 0.1, null, "now", "town"),
                new ModuleFieldSpec("wageMultiplier", ModuleFieldKind.Number, "number", false, 0, 100, 0.1, null, "now", "town"),
                new ModuleFieldSpec("miningSpeedMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "town"),
                new ModuleFieldSpec("smeltingSpeedMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "town"),
                new ModuleFieldSpec("farmingSpeedMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "town"),
                new ModuleFieldSpec("cropYieldMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "town"),
                new ModuleFieldSpec("disenchantingSpeedMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "resources"),
                new ModuleFieldSpec("dustYieldMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "resources"),
                new ModuleFieldSpec("shippingSpeedMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "resources"),
                new ModuleFieldSpec("shippingRiskMultiplier", ModuleFieldKind.Number, "number", false, 0, 10, 0.1, null, "now", "resources"),
                new ModuleFieldSpec("shippingRewardMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "resources"),
                new ModuleFieldSpec("mappingSpeedMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "maps"),
                new ModuleFieldSpec("mappingDeathChanceMultiplier", ModuleFieldKind.Number, "number", false, 0, 10, 0.1, null, "now", "maps"),
                new ModuleFieldSpec("oreFoundMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 100, 0.1, null, "now", "maps"),
                new ModuleFieldSpec("bossAmbushChanceMultiplier", ModuleFieldKind.Number, "number", false, 0, 10, 0.1, null, "now", "maps"),
                new ModuleFieldSpec("offlineCatchupEnabled", ModuleFieldKind.Bool, "bool", false, null, null, null, null, "now", "maps"),
            ]),
        new ModuleAdapterSpec(
            Id: "Wildwood",
            RelativeSchemaDir: Path.Combine("Content", "Wildwood"),
            Applies: "now",
            StrictFieldIsolation: false,
            Fields:
            [
                new ModuleFieldSpec("spawnChancePct", ModuleFieldKind.Integer, "integer", true, 0, 100, 1, null, "now", "wildwood"),
                new ModuleFieldSpec("minAreaLevel", ModuleFieldKind.Integer, "integer", true, 1, 100, 1, null, "now", "wildwood"),
                new ModuleFieldSpec("wispYieldMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 10, 0.1, null, "now", "wildwood"),
                new ModuleFieldSpec("fuelMultiplier", ModuleFieldKind.Number, "number", false, 0.1, 10, 0.1, null, "now", "wildwood"),
            ]),
        new ModuleAdapterSpec(
            Id: "Shrines",
            RelativeSchemaDir: Path.Combine("World", "Shrines"),
            Applies: "restart",
            StrictFieldIsolation: false,
            Fields:
            [
                new ModuleFieldSpec("evolutionDeclinePerSuccessPermyriad", ModuleFieldKind.Number, "number", true, 1, 10000, 1, null, "restart", "evolution"),
            ]),
    ];

    static readonly ImmutableDictionary<string, ModuleAdapterSpec> AdaptersById =
        BuiltInAdapters.ToImmutableDictionary(a => a.Id, StringComparer.Ordinal);

    sealed class ModuleRuntimeState
    {
        public string? ObservedStamp;
        public string? WrittenStamp;
        public bool PendingReload;
        public bool ExternalDetected;
        public long? LastWriteUnixMs;
        public long? LastReloadUnixMs;
        public Dictionary<string, object?>? PreviousAllowedValues;
    }

    sealed record PendingPreviewToken(
        string Token,
        string ModuleId,
        string ExpectedStamp,
        string SessionKey,
        DateTimeOffset CreatedUtc,
        DateTimeOffset ExpiresUtc,
        ImmutableArray<ModuleDiffItem> Diff,
        ImmutableDictionary<string, JsonNode?> TargetOverrides);

    readonly string _rootDir;
    readonly Action<string> _log;
    readonly Func<DateTimeOffset> _utcNow;
    readonly ModHost? _moduleHost;
    readonly Func<string, bool>? _writableOverride;

    // Lock ordering invariant: _writeLock -> _statusLock (NEVER _statusLock -> _writeLock).
    // OnModulesReloaded ONLY acquires _statusLock and performs zero I/O so AB-BA deadlock with ModHost is impossible.
    readonly object _writeLock = new();
    readonly object _statusLock = new();

    readonly Dictionary<string, ModuleRuntimeState> _runtimeById = new(StringComparer.Ordinal);
    readonly Dictionary<string, PendingPreviewToken> _tokens = new(StringComparer.Ordinal);
    readonly List<ModuleAuditRecord> _auditLog = [];

    V14Engine? _attachedV14;
    IDisposable? _v14Registration;
    int _subscribedToHost;
    int _disposed;

    public ModulesEngine(
        Action<string> log,
        string? rootDir = null,
        ModHost? moduleHost = null,
        bool subscribeDefaultHost = true,
        Func<DateTimeOffset>? utcNow = null,
        Func<string, bool>? writableOverride = null)
    {
        _log = log ?? (_ => { });
        _rootDir = Path.GetFullPath(string.IsNullOrWhiteSpace(rootDir) ? Directory.GetCurrentDirectory() : rootDir);
        _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
        _writableOverride = writableOverride;
        _moduleHost = moduleHost ?? (subscribeDefaultHost ? Program.ServerModules : null);

        foreach (var adapter in BuiltInAdapters)
            _runtimeById[adapter.Id] = new ModuleRuntimeState();

        if (_moduleHost is not null)
        {
            _moduleHost.Reloaded += OnModulesReloaded;
            Interlocked.Exchange(ref _subscribedToHost, 1);
        }
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    public static IReadOnlyList<string> SupportedModuleIds => ["Game", "Settlers", "Wildwood", "Shrines"];

    public static bool TryGetAdapter(string? id, out ModuleAdapterSpec adapter)
    {
        if (!string.IsNullOrEmpty(id) && AdaptersById.TryGetValue(id, out var found))
        {
            adapter = found;
            return true;
        }
        adapter = default!;
        return false;
    }

    public void Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(ModulesEngine));
        ArgumentNullException.ThrowIfNull(v14Engine);

        var desc = new V14SectionDescriptor
        {
            Slug = "modules",
            ParentTab = "leagues",
            TargetKey = "v1412",
            TitleRu = "Переопределения модулей",
            TitleEn = "Module overrides",
            Kind = V14SheetKind.O,
            IsPrivate = true,
            PublishRules = false,
            HandleReadAsync = (ctx, _) => Task.FromResult(WebEditorServer.HandleModulesGetForDescriptor(ctx, this)),
        };

        var reg = v14Engine.Register(desc);
        lock (_statusLock)
        {
            if (IsDisposed)
            {
                reg.Dispose();
                throw new ObjectDisposedException(nameof(ModulesEngine));
            }
            _attachedV14 = v14Engine;
            _v14Registration = reg;
        }
        v14Engine.AttachModules(this);
    }

    public void NotifyModulesReloaded(IReadOnlyList<string>? reloadedIds)
    {
        if (reloadedIds is null || reloadedIds.Count == 0) return;
        OnModulesReloaded(reloadedIds);
    }

    void OnModulesReloaded(IReadOnlyList<string> reloadedIds)
    {
        if (IsDisposed || reloadedIds is null || reloadedIds.Count == 0) return;
        long nowMs = _utcNow().ToUnixTimeMilliseconds();
        lock (_statusLock)
        {
            if (IsDisposed) return;
            foreach (string rawId in reloadedIds)
            {
                if (string.IsNullOrEmpty(rawId)) continue;
                if (!_runtimeById.TryGetValue(rawId, out var st)) continue;
                if (st.PendingReload)
                    st.PendingReload = false;
                st.LastReloadUnixMs = nowMs;
            }
        }
    }

    public IReadOnlyList<ModuleAuditRecord> GetAuditSnapshot(string? moduleId = null)
    {
        lock (_statusLock)
        {
            if (string.IsNullOrEmpty(moduleId))
                return [.. _auditLog];
            return [.. _auditLog.Where(a => string.Equals(a.ModuleId, moduleId, StringComparison.Ordinal))];
        }
    }

    public ModuleGetOutcome GetAllSummaries()
    {
        if (IsDisposed)
            return new(false, 503, "unavailable", "Module overrides service is unavailable.", null);

        var summaries = new List<ModuleSummaryDto>(BuiltInAdapters.Length);
        lock (_writeLock)
        {
            if (IsDisposed)
                return new(false, 503, "unavailable", "Module overrides service is unavailable.", null);

            foreach (var adapter in BuiltInAdapters)
            {
                var read = ReadModuleSnapshotLocked(adapter);
                if (!read.Ok)
                {
                    summaries.Add(new ModuleSummaryDto(
                        Id: adapter.Id,
                        Status: "unreadable",
                        External: false,
                        Stamp: "unreadable",
                        OverridesCount: 0,
                        Writable: false,
                        Applies: adapter.Applies,
                        LastWriteUnixMs: null,
                        LastReloadUnixMs: null));
                    continue;
                }

                var (status, external, lastWrite, lastReload, _) = ObserveAndComputeStatusLocked(adapter.Id, read.Stamp);
                int overridesCount = CountNonNull(read.AllowedValues);
                summaries.Add(new ModuleSummaryDto(
                    Id: adapter.Id,
                    Status: status,
                    External: external,
                    Stamp: read.Stamp,
                    OverridesCount: overridesCount,
                    Writable: read.Writable,
                    Applies: adapter.Applies,
                    LastWriteUnixMs: lastWrite,
                    LastReloadUnixMs: lastReload));
            }
        }

        return new(true, 200, null, null, new
        {
            Ok = true,
            Modules = summaries,
        });
    }

    public ModuleGetOutcome GetModule(string? id)
    {
        if (IsDisposed)
            return new(false, 503, "unavailable", "Module overrides service is unavailable.", null);

        if (!TryGetAdapter(id, out var adapter))
            return new(false, 422, "invalid", "Unsupported module identifier.", null);

        lock (_writeLock)
        {
            if (IsDisposed)
                return new(false, 503, "unavailable", "Module overrides service is unavailable.", null);

            var read = ReadModuleSnapshotLocked(adapter);
            if (!read.Ok)
                return new(false, read.ErrorStatus, read.ErrorCode, read.ErrorMessage, null);

            var (status, external, lastWrite, lastReload, previousAllowed) = ObserveAndComputeStatusLocked(adapter.Id, read.Stamp);

            var schemaFields = new List<ModuleSchemaFieldDto>(adapter.Fields.Count);
            foreach (var f in adapter.Fields)
            {
                object? defVal = read.BaseValues.TryGetValue(f.Key, out var bv) ? bv : null;
                schemaFields.Add(new ModuleSchemaFieldDto(
                    Key: f.Key,
                    Type: f.Kind.ToString().ToLowerInvariant(),
                    RequireInteger: f.RequireInteger,
                    Default: defVal,
                    Min: f.Min,
                    Max: f.Max,
                    Step: f.Step,
                    Options: f.Options,
                    Applies: f.Applies,
                    Group: f.Group));
            }

            IReadOnlyList<ModuleAuditRecord> audit = GetAuditSnapshot(adapter.Id);

            return new(true, 200, null, null, new
            {
                Ok = true,
                Id = adapter.Id,
                Stamp = read.Stamp,
                Values = read.AllowedValues,
                Base = read.BaseValues,
                Effective = read.EffectiveValues,
                External = external,
                Status = status,
                Writable = read.Writable,
                Applies = adapter.Applies,
                LastWriteUnixMs = lastWrite,
                LastReloadUnixMs = lastReload,
                PreviousValues = previousAllowed,
                Schema = schemaFields,
                Audit = audit,
            });
        }
    }

    public ModulePreviewOutcome Preview(
        string? id,
        string? expectedStamp,
        JsonElement changesElement,
        string sessionKey)
    {
        if (IsDisposed)
            return new(false, 503, "unavailable", "Module overrides service is unavailable.", null, false, null, null, false, null);

        if (!TryGetAdapter(id, out var adapter))
            return new(false, 422, "invalid", "Unsupported module identifier.", null, false, null, null, false, null);

        if (string.IsNullOrWhiteSpace(expectedStamp))
            return new(false, 400, "invalid", "Missing or invalid 'stamp'.", null, false, null, null, false, null);

        if (changesElement.ValueKind != JsonValueKind.Object)
            return new(false, 422, "invalid", "Field 'changes' must be a JSON object.", null, false, null, null, false, null);

        var requestedChanges = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var prop in changesElement.EnumerateObject())
        {
            if (requestedChanges.Count >= MaxChangesPerRequest)
                return new(false, 422, "invalid", $"At most {MaxChangesPerRequest} settings may be changed in one operation.", null, false, null, null, false, null);
            requestedChanges[prop.Name] = prop.Value;
        }

        // Strict allowlist check BEFORE reading or touching disk (Game rejects any second key even with null).
        foreach (string key in requestedChanges.Keys)
        {
            if (!adapter.FieldMap.ContainsKey(key))
                return new(false, 422, "invalid", "Requested setting key is not editable for this module.", null, false, null, null, false, null);
        }

        lock (_writeLock)
        {
            if (IsDisposed)
                return new(false, 503, "unavailable", "Module overrides service is unavailable.", null, false, null, null, false, null);

            var read = ReadModuleSnapshotLocked(adapter);
            if (!read.Ok)
                return new(false, read.ErrorStatus, read.ErrorCode, read.ErrorMessage, null, false, null, null, false, null);

            var (_, external, _, _, _) = ObserveAndComputeStatusLocked(adapter.Id, read.Stamp);
            if (!string.Equals(read.Stamp, expectedStamp.Trim(), StringComparison.Ordinal))
            {
                MarkExternalConflictLocked(adapter.Id, read.Stamp);
                return new(false, 409, "conflict", "Module settings changed on disk. Reload and preview again.", read.Stamp, true, null, null, read.Writable, null);
            }

            // Validate every requested value against both ModSettings.Check and adapter strict type rules.
            var parsedOverrides = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
            foreach (var (key, rawVal) in requestedChanges)
            {
                var field = adapter.FieldMap[key];
                var decl = read.Schema!.Settings[key];

                if (rawVal.ValueKind == JsonValueKind.Null)
                {
                    parsedOverrides[key] = null;
                    continue;
                }

                if (!TryValidateAndNormalizeField(field, decl, rawVal, out var normalizedNode, out string? fieldErr))
                    return new(false, 422, "invalid", fieldErr ?? "Invalid setting value.", read.Stamp, external, null, null, read.Writable, null);

                parsedOverrides[key] = normalizedNode;
            }

            // Build candidate user object preserving all unknown/adjacent properties intact.
            var candidateUser = CloneJsonObject(read.UserObject!);
            var diff = new List<ModuleDiffItem>();
            var targetOverridesBuilder = ImmutableDictionary.CreateBuilder<string, JsonNode?>(StringComparer.Ordinal);

            foreach (var f in adapter.Fields)
            {
                if (!parsedOverrides.TryGetValue(f.Key, out var requestedNode))
                    continue;

                var decl = read.Schema!.Settings[f.Key];
                JsonNode? defaultNode = decl.Default;
                bool hadBefore = read.UserObject!.TryGetPropertyValue(f.Key, out var beforeNode) && beforeNode is not null;
                object? beforeClr = hadBefore ? ConvertNodeToClr(f, beforeNode) : null;

                // Selecting null OR selecting the original default removes only our override key.
                bool removeOverride = requestedNode is null || SameSettingNode(f, requestedNode, defaultNode);

                if (removeOverride)
                {
                    candidateUser.Remove(f.Key);
                    targetOverridesBuilder[f.Key] = null;
                    if (hadBefore)
                        diff.Add(new ModuleDiffItem(f.Key, beforeClr, null));
                }
                else
                {
                    candidateUser[f.Key] = requestedNode!.DeepClone();
                    targetOverridesBuilder[f.Key] = requestedNode.DeepClone();
                    object? afterClr = ConvertNodeToClr(f, requestedNode);
                    if (!hadBefore || !SameSettingNode(f, beforeNode, requestedNode))
                        diff.Add(new ModuleDiffItem(f.Key, beforeClr, afterClr));
                }
            }

            // Verify ModSettings.Merge on the full candidate produces zero errors on allowed keys.
            string candidateJson = candidateUser.ToJsonString(WriteFileJsonOptions);
            var mergeErrors = new List<string>();
            _ = ModSettings.Merge(read.Schema!, candidateJson, msg => mergeErrors.Add(msg));
            foreach (string warn in mergeErrors)
            {
                foreach (var f in adapter.Fields)
                {
                    if (warn.Contains($"setting {f.Key} ", StringComparison.Ordinal))
                        return new(false, 422, "invalid", "Candidate setting failed schema merge validation.", read.Stamp, external, null, null, read.Writable, null);
                }
            }

            // Build flat JSON preview strictly from allowed keys only (NEVER leaks adjacent fields such as Game.legacySourceCharacter).
            var flatPreviewObj = new JsonObject();
            foreach (var f in adapter.Fields)
            {
                if (candidateUser.TryGetPropertyValue(f.Key, out var node) && node is not null)
                    flatPreviewObj[f.Key] = node.DeepClone();
            }
            string flatJson = flatPreviewObj.ToJsonString(WriteFileJsonOptions);

            if (diff.Count == 0)
            {
                return new(true, 200, null, null, read.Stamp, external, diff, null, read.Writable, flatJson);
            }

            string? token = null;
            if (read.Writable)
            {
                var now = _utcNow();
                token = CreateOneTimeTokenLocked(
                    adapter.Id,
                    read.Stamp,
                    sessionKey,
                    now,
                    diff.ToImmutableArray(),
                    targetOverridesBuilder.ToImmutable());
            }

            return new(true, 200, null, null, read.Stamp, external, diff, token, read.Writable, flatJson);
        }
    }

    public ModuleApplyOutcome Apply(
        string? id,
        string? expectedStamp,
        string? token,
        string sessionKey,
        string actor)
    {
        if (IsDisposed)
            return new(false, 503, "unavailable", "Module overrides service is unavailable.", null, null, null);

        if (!TryGetAdapter(id, out var adapter))
            return new(false, 422, "invalid", "Unsupported module identifier.", null, null, null);

        if (string.IsNullOrWhiteSpace(expectedStamp))
            return new(false, 400, "invalid", "Missing or invalid 'stamp'.", null, null, null);

        if (string.IsNullOrWhiteSpace(token))
            return new(false, 400, "invalid", "Missing or invalid preview 'token'.", null, null, null);

        lock (_writeLock)
        {
            if (IsDisposed)
                return new(false, 503, "unavailable", "Module overrides service is unavailable.", null, null, null);

            var now = _utcNow();
            PendingPreviewToken? pending;
            lock (_statusLock)
            {
                PruneExpiredTokensLocked(now);
                if (!_tokens.TryGetValue(token, out pending))
                    return new(false, 409, "conflict", "Preview token is missing, expired, or already used.", null, null, null);

                // Validate binding before consuming? Always consume on match/expiry/mismatch so replay fails with 409.
                if (now > pending.ExpiresUtc
                    || !string.Equals(pending.ModuleId, adapter.Id, StringComparison.Ordinal)
                    || !string.Equals(pending.SessionKey, sessionKey, StringComparison.Ordinal)
                    || !string.Equals(pending.ExpectedStamp, expectedStamp.Trim(), StringComparison.Ordinal))
                {
                    if (now > pending.ExpiresUtc)
                        _tokens.Remove(token);
                    return new(false, 409, "conflict", "Preview token does not match current session, module, or stamp.", null, null, null);
                }

                // Consume one-time token immediately (cannot be replayed).
                _tokens.Remove(token);
            }

            if (pending.Diff.IsEmpty)
                return new(false, 422, "invalid", "No changes to apply.", null, null, null);

            // Re-read disk under _writeLock and re-verify symlink safety, schema, and exact stamp.
            var read = ReadModuleSnapshotLocked(adapter);
            if (!read.Ok)
                return new(false, read.ErrorStatus, read.ErrorCode, read.ErrorMessage, null, null, null);

            if (!string.Equals(read.Stamp, pending.ExpectedStamp, StringComparison.Ordinal))
            {
                MarkExternalConflictLocked(adapter.Id, read.Stamp);
                return new(false, 409, "conflict", "Module settings changed externally between preview and apply.", null, read.Stamp, null);
            }

            if (!read.Writable)
                return new(false, 503, "unreadable", "Target module settings file is read-only or not writable.", null, read.Stamp, null);

            // Re-apply validated overrides onto current UserObject preserving all adjacent/unknown properties.
            var candidateUser = CloneJsonObject(read.UserObject!);
            foreach (var (key, node) in pending.TargetOverrides)
            {
                if (!adapter.FieldMap.ContainsKey(key))
                    return new(false, 422, "invalid", "Invalid setting key in token.", null, read.Stamp, null);

                if (node is null)
                    candidateUser.Remove(key);
                else
                    candidateUser[key] = node.DeepClone();
            }

            string candidateJson = candidateUser.ToJsonString(WriteFileJsonOptions);
            byte[] candidateBytes = Encoding.UTF8.GetBytes(candidateJson);
            string expectedNewStamp = ComputeSha256Hex(candidateBytes);

            // Final merge verification before touching disk.
            var mergeErrors = new List<string>();
            _ = ModSettings.Merge(read.Schema!, candidateJson, msg => mergeErrors.Add(msg));
            foreach (string warn in mergeErrors)
            {
                foreach (var f in adapter.Fields)
                {
                    if (warn.Contains($"setting {f.Key} ", StringComparison.Ordinal))
                        return new(false, 422, "invalid", "Candidate setting failed schema merge validation.", null, read.Stamp, null);
                }
            }

            // Ensure target directory and backup directory are safe (no symlink/junction).
            string targetFile = GetUserSettingsPath(adapter);
            string targetDir = Path.GetDirectoryName(targetFile)!;
            string historyDir = Path.Combine(_rootDir, "data", "mods", "balance-studio-module-history", adapter.Id);
            if (!ValidatePathInsideRoot(_rootDir, targetFile, out string? pathErr)
                || !ValidatePathInsideRoot(_rootDir, historyDir, out pathErr))
            {
                return new(false, 503, "unreadable", pathErr ?? "Unsafe target path.", null, read.Stamp, null);
            }

            long bakTicks = now.UtcTicks;
            string backupPath = Path.Combine(historyDir, $"{bakTicks.ToString(CultureInfo.InvariantCulture)}.bak");
            string? tmpPath = null;
            try
            {
                Directory.CreateDirectory(historyDir);
                while (File.Exists(backupPath))
                {
                    bakTicks++;
                    backupPath = Path.Combine(historyDir, $"{bakTicks.ToString(CultureInfo.InvariantCulture)}.bak");
                }
                if (!ValidatePathInsideRoot(_rootDir, backupPath, out pathErr))
                    return new(false, 503, "unreadable", pathErr ?? "Unsafe backup path.", null, read.Stamp, null);

                // 1) Save exact copy of previous file outside watched data/modules/ folder.
                using (var bakFs = new FileStream(backupPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    if (read.RawBytes is { Length: > 0 })
                        bakFs.Write(read.RawBytes);
                    bakFs.Flush(flushToDisk: true);
                }
                TryRestrictFileMode(backupPath);

                // 2) Ensure target folder exists and write random temp file WITHOUT .json extension next to target.
                Directory.CreateDirectory(targetDir);
                if (!ValidatePathInsideRoot(_rootDir, targetFile, out pathErr))
                    return new(false, 503, "unreadable", pathErr ?? "Unsafe target path.", null, read.Stamp, null);

                string randHex = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
                tmpPath = Path.Combine(targetDir, $".{adapter.Id}.{randHex}.tmp");
                using (var tmpFs = new FileStream(tmpPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    tmpFs.Write(candidateBytes);
                    tmpFs.Flush(flushToDisk: true);
                }
                TryRestrictFileMode(tmpPath);

                // 3) Atomic replace.
                File.Move(tmpPath, targetFile, overwrite: true);
                tmpPath = null;
                TryRestrictFileMode(targetFile);

                // 4) Re-read and verify integrity + exact stamp.
                if (!ValidatePathInsideRoot(_rootDir, targetFile, out pathErr))
                    return new(false, 503, "unreadable", pathErr ?? "Unsafe target path after write.", null, read.Stamp, null);

                byte[] verifiedBytes = File.ReadAllBytes(targetFile);
                string verifiedStamp = ComputeSha256Hex(verifiedBytes);
                if (!string.Equals(verifiedStamp, expectedNewStamp, StringComparison.Ordinal))
                {
                    _log($"[v14-modules] verification stamp mismatch for {adapter.Id}");
                    return new(false, 500, "io", "Written module settings failed read-back verification.", null, verifiedStamp, backupPath);
                }

                // 5) Record pending reload state, previous allowed values (for manual diff rollback), and audit entry.
                var changedKeys = pending.Diff.Select(d => d.Key).ToArray();
                string safeActor = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
                long nowMs = now.ToUnixTimeMilliseconds();
                var prevAllowedCopy = new Dictionary<string, object?>(read.AllowedValues, StringComparer.Ordinal);

                lock (_statusLock)
                {
                    var st = _runtimeById[adapter.Id];
                    st.ObservedStamp = verifiedStamp;
                    st.WrittenStamp = verifiedStamp;
                    st.PendingReload = true;
                    st.ExternalDetected = false;
                    st.LastWriteUnixMs = nowMs;
                    st.PreviousAllowedValues = prevAllowedCopy;

                    _auditLog.Add(new ModuleAuditRecord(nowMs, safeActor, adapter.Id, changedKeys, "apply"));
                    if (_auditLog.Count > MaxAuditRecords)
                        _auditLog.RemoveRange(0, _auditLog.Count - MaxAuditRecords);
                }

                TryAppendAuditLine(nowMs, safeActor, adapter.Id, changedKeys);
                _log($"[v14-modules] applied {adapter.Id} override ({changedKeys.Length} key(s): {string.Join(", ", changedKeys)}) by {safeActor}; reload pending");

                return new(true, 202, null, null, "pending", verifiedStamp, backupPath);
            }
            catch (UnauthorizedAccessException)
            {
                TryDeleteQuietly(tmpPath);
                return new(false, 503, "unreadable", "Permission denied writing module settings file.", null, read.Stamp, null);
            }
            catch (IOException ex)
            {
                TryDeleteQuietly(tmpPath);
                _log($"[v14-modules] I/O failure applying {adapter.Id}: {ex.GetType().Name}");
                return new(false, 503, "unreadable", "Could not write module settings file.", null, read.Stamp, null);
            }
        }
    }

    sealed record ReadSnapshot(
        bool Ok,
        int ErrorStatus,
        string? ErrorCode,
        string? ErrorMessage,
        ModSettings.Schema? Schema,
        string Stamp,
        byte[]? RawBytes,
        JsonObject? UserObject,
        Dictionary<string, object?> AllowedValues,
        Dictionary<string, object?> BaseValues,
        Dictionary<string, object?> EffectiveValues,
        bool Writable);

    ReadSnapshot ReadModuleSnapshotLocked(ModuleAdapterSpec adapter)
    {
        string schemaDir = Path.Combine(_rootDir, "Modules", "Core", adapter.RelativeSchemaDir);
        string manifestPath = Path.Combine(schemaDir, ModHost.ModuleManifestFile);
        string settingsPath = Path.Combine(schemaDir, ModSettings.FileName);
        string userPath = GetUserSettingsPath(adapter);

        if (!ValidatePathInsideRoot(_rootDir, manifestPath, out string? pathErr)
            || !ValidatePathInsideRoot(_rootDir, settingsPath, out pathErr)
            || !ValidatePathInsideRoot(_rootDir, userPath, out pathErr))
        {
            return FailedRead(503, "unreadable", pathErr ?? "Unsafe path detected.");
        }

        if (!File.Exists(manifestPath) || !File.Exists(settingsPath))
            return FailedRead(503, "unreadable", "Module schema or manifest is missing.");

        // 1) Read and verify declared id from module.json.
        ModManifest manifest;
        try
        {
            string manifestJson = File.ReadAllText(manifestPath, Encoding.UTF8);
            string folderName = Path.GetFileName(schemaDir)!;
            manifest = ModHost.ReadManifest(folderName, manifestJson);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
        {
            return FailedRead(503, "unreadable", "Module manifest could not be read or verified.");
        }

        if (!string.Equals(manifest.Id, adapter.Id, StringComparison.Ordinal))
            return FailedRead(503, "unreadable", "Module manifest identifier does not match expected module.");

        // 2) Read and verify settings.json via ModSettings.Parse and compare against hardcoded type table.
        ModSettings.Schema schema;
        try
        {
            string schemaJson = File.ReadAllText(settingsPath, Encoding.UTF8);
            schema = ModSettings.Parse(schemaJson);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
        {
            return FailedRead(503, "unreadable", "Module settings schema could not be parsed.");
        }

        if (!VerifySchemaAgainstAdapter(adapter, schema, out string? schemaErr))
            return FailedRead(503, "unreadable", schemaErr ?? "Module schema mismatch.");

        // 3) Read existing user overrides file (if any) without mutating or creating anything.
        string stamp = "absent";
        byte[]? rawBytes = null;
        var userObj = new JsonObject();
        string? rawText = null;

        if (File.Exists(userPath))
        {
            try
            {
                rawBytes = File.ReadAllBytes(userPath);
                stamp = ComputeSha256Hex(rawBytes);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return FailedRead(503, "unreadable", "Module user settings file cannot be read.");
            }

            ReadOnlySpan<byte> parseSpan = StripUtf8Bom(rawBytes);
            if (!V14JsonStrict.TryParseStrictObject(parseSpan, out var userRoot, out _))
                return FailedRead(503, "unreadable", "Module user settings file contains invalid or ambiguous JSON.");

            userObj = JsonElementToJsonObject(userRoot);
            rawText = Encoding.UTF8.GetString(parseSpan);
        }

        // 4) Run ModSettings.Merge to obtain effective values and inspect merge diagnostics.
        var mergeWarnings = new List<string>();
        JsonObject merged = ModSettings.Merge(schema, rawText, msg => mergeWarnings.Add(msg));

        // Build filtered dictionaries strictly for adapter.Fields (never exposes adjacent properties).
        var baseValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        var allowedValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        var effectiveValues = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var f in adapter.Fields)
        {
            var decl = schema.Settings[f.Key];
            baseValues[f.Key] = ConvertNodeToClr(f, decl.Default);

            if (userObj.TryGetPropertyValue(f.Key, out var userVal) && userVal is not null)
                allowedValues[f.Key] = ConvertNodeToClr(f, userVal);
            else
                allowedValues[f.Key] = null;

            if (merged.TryGetPropertyValue(f.Key, out var effVal) && effVal is not null)
                effectiveValues[f.Key] = ConvertNodeToClr(f, effVal);
            else
                effectiveValues[f.Key] = baseValues[f.Key];
        }

        bool writable = CheckTargetWritable(userPath);
        return new ReadSnapshot(true, 200, null, null, schema, stamp, rawBytes, userObj, allowedValues, baseValues, effectiveValues, writable);
    }

    static ReadSnapshot FailedRead(int status, string code, string error) =>
        new(false, status, code, error, null, "unreadable", null, null, [], [], [], false);

    static bool VerifySchemaAgainstAdapter(ModuleAdapterSpec adapter, ModSettings.Schema schema, out string? error)
    {
        foreach (var f in adapter.Fields)
        {
            if (!schema.Settings.TryGetValue(f.Key, out var decl))
            {
                error = $"Expected setting '{f.Key}' is missing from module schema.";
                return false;
            }
            if (!string.Equals(decl.Type, f.ExpectedSchemaType, StringComparison.Ordinal))
            {
                error = $"Setting '{f.Key}' schema type '{decl.Type}' does not match expected '{f.ExpectedSchemaType}'.";
                return false;
            }
            if (f.Options is not null)
            {
                if (decl.Options is null || decl.Options.Length == 0)
                {
                    error = $"Setting '{f.Key}' schema is missing choice options.";
                    return false;
                }
                var schemaOpts = decl.Options
                    .Where(o => o.GetValueKind() == JsonValueKind.String)
                    .Select(o => o.GetValue<string>())
                    .ToHashSet(StringComparer.Ordinal);
                foreach (string expectedOpt in f.Options)
                {
                    if (!schemaOpts.Contains(expectedOpt))
                    {
                        error = $"Setting '{f.Key}' schema is missing expected option '{expectedOpt}'.";
                        return false;
                    }
                }
            }
        }
        error = null;
        return true;
    }

    static bool TryValidateAndNormalizeField(
        ModuleFieldSpec field,
        ModSettings.Declaration decl,
        JsonElement raw,
        out JsonNode? node,
        out string? error)
    {
        node = null;
        error = null;

        switch (field.Kind)
        {
            case ModuleFieldKind.Choice:
            {
                if (!V14JsonStrict.TryGetStrictString(raw, out string text))
                {
                    error = "Value must be one of the allowed options.";
                    return false;
                }
                if (field.Options is null || !field.Options.Contains(text, StringComparer.Ordinal))
                {
                    error = "Value is not one of the allowed options.";
                    return false;
                }
                node = JsonValue.Create(text);
                break;
            }
            case ModuleFieldKind.Bool:
            {
                if (!V14JsonStrict.TryGetStrictBool(raw, out bool b))
                {
                    error = "Value must be true or false.";
                    return false;
                }
                node = JsonValue.Create(b);
                break;
            }
            case ModuleFieldKind.Integer:
            case ModuleFieldKind.Number:
            {
                if (raw.ValueKind != JsonValueKind.Number)
                {
                    error = field.RequireInteger ? "Value must be a whole number." : "Value must be a finite number.";
                    return false;
                }
                if (field.RequireInteger)
                {
                    if (!V14JsonStrict.TryGetStrictInt32(raw, out int iv))
                    {
                        error = "Value must be a whole number within the allowed range.";
                        return false;
                    }
                    if ((field.Min is { } min && iv < min) || (field.Max is { } max && iv > max))
                    {
                        error = "Value is outside the allowed range.";
                        return false;
                    }
                    node = JsonValue.Create(iv);
                }
                else
                {
                    if (!V14JsonStrict.TryGetStrictDouble(raw, out double dv))
                    {
                        error = "Value must be a finite number.";
                        return false;
                    }
                    if ((field.Min is { } min && dv < min) || (field.Max is { } max && dv > max))
                    {
                        error = "Value is outside the allowed range.";
                        return false;
                    }
                    if (field.Step is { } step && step > 0)
                    {
                        double steps = (dv - (field.Min ?? 0)) / step;
                        if (Math.Abs(steps - Math.Round(steps)) > 1e-6)
                        {
                            error = "Value does not match the allowed step.";
                            return false;
                        }
                    }
                    double clean = Math.Round(dv, 4, MidpointRounding.AwayFromZero);
                    node = Math.Abs(clean - Math.Truncate(clean)) < 1e-9 && clean is >= int.MinValue and <= int.MaxValue
                        ? JsonValue.Create((int)Math.Truncate(clean))
                        : JsonValue.Create(clean);
                }
                break;
            }
            default:
                error = "Unsupported field type.";
                return false;
        }

        string? modSettingsErr = ModSettings.Check(decl, node);
        if (modSettingsErr is not null)
        {
            node = null;
            error = "Value failed module setting validation.";
            return false;
        }
        return true;
    }

    (string Status, bool External, long? LastWriteUnixMs, long? LastReloadUnixMs, Dictionary<string, object?>? PreviousAllowed)
        ObserveAndComputeStatusLocked(string moduleId, string currentStamp)
    {
        lock (_statusLock)
        {
            var st = _runtimeById[moduleId];
            if (st.WrittenStamp is not null)
            {
                if (!string.Equals(st.WrittenStamp, currentStamp, StringComparison.Ordinal))
                {
                    st.PendingReload = false;
                    st.ExternalDetected = true;
                    st.ObservedStamp = currentStamp;
                }
                else
                {
                    st.ExternalDetected = false;
                    st.ObservedStamp = currentStamp;
                }
            }
            else if (st.ObservedStamp is null)
            {
                st.ObservedStamp = currentStamp;
                st.ExternalDetected = false;
            }
            else if (!string.Equals(st.ObservedStamp, currentStamp, StringComparison.Ordinal))
            {
                st.ObservedStamp = currentStamp;
                st.ExternalDetected = true;
            }

            string status = st.ExternalDetected
                ? "external"
                : st.PendingReload
                    ? "pending"
                    : "ready";

            var prevCopy = st.PreviousAllowedValues is not null
                ? new Dictionary<string, object?>(st.PreviousAllowedValues, StringComparer.Ordinal)
                : null;
            return (status, st.ExternalDetected, st.LastWriteUnixMs, st.LastReloadUnixMs, prevCopy);
        }
    }

    void MarkExternalConflictLocked(string moduleId, string currentStamp)
    {
        lock (_statusLock)
        {
            var st = _runtimeById[moduleId];
            st.ObservedStamp = currentStamp;
            st.ExternalDetected = true;
            if (st.WrittenStamp is not null && !string.Equals(st.WrittenStamp, currentStamp, StringComparison.Ordinal))
                st.PendingReload = false;
        }
    }

    string CreateOneTimeTokenLocked(
        string moduleId,
        string expectedStamp,
        string sessionKey,
        DateTimeOffset now,
        ImmutableArray<ModuleDiffItem> diff,
        ImmutableDictionary<string, JsonNode?> targetOverrides)
    {
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var entry = new PendingPreviewToken(
            Token: token,
            ModuleId: moduleId,
            ExpectedStamp: expectedStamp,
            SessionKey: sessionKey,
            CreatedUtc: now,
            ExpiresUtc: now.AddSeconds(TokenLifetimeSeconds),
            Diff: diff,
            TargetOverrides: targetOverrides);

        lock (_statusLock)
        {
            PruneExpiredTokensLocked(now);
            if (_tokens.Count >= MaxPendingTokens)
            {
                string? oldest = _tokens.Values.OrderBy(t => t.CreatedUtc).FirstOrDefault()?.Token;
                if (oldest is not null) _tokens.Remove(oldest);
            }
            _tokens[token] = entry;
        }
        return token;
    }

    void PruneExpiredTokensLocked(DateTimeOffset now)
    {
        List<string>? expired = null;
        foreach (var (k, v) in _tokens)
        {
            if (now > v.ExpiresUtc)
            {
                expired ??= [];
                expired.Add(k);
            }
        }
        if (expired is null) return;
        foreach (string k in expired) _tokens.Remove(k);
    }

    string GetUserSettingsPath(ModuleAdapterSpec adapter) =>
        Path.Combine(_rootDir, "data", "modules", adapter.Id + ".json");

    bool CheckTargetWritable(string targetFile)
    {
        if (_writableOverride is not null)
        {
            try { return _writableOverride(targetFile); }
            catch { return false; }
        }
        try
        {
            if (File.Exists(targetFile))
            {
                var attrs = File.GetAttributes(targetFile);
                if ((attrs & FileAttributes.ReadOnly) != 0)
                    return false;
            }
            string? dir = Path.GetDirectoryName(targetFile);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                var dirAttrs = File.GetAttributes(dir);
                if ((dirAttrs & FileAttributes.ReparsePoint) != 0)
                    return false;
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    static bool ValidatePathInsideRoot(string rootDir, string candidatePath, out string? error)
    {
        error = null;
        string fullRoot = Path.GetFullPath(rootDir);
        string fullCandidate = Path.GetFullPath(candidatePath);
        string rel = Path.GetRelativePath(fullRoot, fullCandidate);
        if (Path.IsPathRooted(rel) || rel == ".." || rel.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            error = "Path escapes allowed root directory.";
            return false;
        }

        // Check every path segment below rootDir for symlinks or directory junctions.
        string[] parts = rel.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        string current = fullRoot;
        for (int i = 0; i < parts.Length; i++)
        {
            current = Path.Combine(current, parts[i]);
            if (!File.Exists(current) && !Directory.Exists(current))
                break;

            try
            {
                var attrs = File.GetAttributes(current);
                if ((attrs & FileAttributes.ReparsePoint) != 0)
                {
                    error = "Refusing symlink or junction in module path.";
                    return false;
                }
                if (Directory.Exists(current))
                {
                    if (new DirectoryInfo(current).LinkTarget is not null)
                    {
                        error = "Refusing symlink or junction in module path.";
                        return false;
                    }
                }
                else if (File.Exists(current))
                {
                    if (new FileInfo(current).LinkTarget is not null)
                    {
                        error = "Refusing symlink or junction in module path.";
                        return false;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                error = "Could not inspect module path attributes.";
                return false;
            }
        }

        return true;
    }

    static ReadOnlySpan<byte> StripUtf8Bom(ReadOnlySpan<byte> raw) =>
        raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF
            ? raw[3..]
            : raw;

    static string ComputeSha256Hex(ReadOnlySpan<byte> bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    static JsonObject JsonElementToJsonObject(JsonElement el)
    {
        var parsed = JsonNode.Parse(el.GetRawText());
        return parsed as JsonObject ?? new JsonObject();
    }

    static JsonObject CloneJsonObject(JsonObject src) =>
        src.DeepClone() as JsonObject ?? new JsonObject();

    static object? ConvertNodeToClr(ModuleFieldSpec field, JsonNode? node)
    {
        if (node is null) return null;
        var kind = node.GetValueKind();
        return field.Kind switch
        {
            ModuleFieldKind.Bool => kind is JsonValueKind.True or JsonValueKind.False ? node.GetValue<bool>() : null,
            ModuleFieldKind.Choice => kind == JsonValueKind.String ? node.GetValue<string>() : null,
            ModuleFieldKind.Integer or ModuleFieldKind.Number when kind == JsonValueKind.Number => ParseNumberClr(field, node),
            _ => null,
        };
    }

    static object? ParseNumberClr(ModuleFieldSpec field, JsonNode node)
    {
        if (!double.TryParse(node.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) || !double.IsFinite(d))
            return null;
        if (field.RequireInteger && Math.Abs(d - Math.Truncate(d)) < 1e-9 && d is >= int.MinValue and <= int.MaxValue)
            return (int)Math.Truncate(d);
        double clean = Math.Round(d, 4, MidpointRounding.AwayFromZero);
        if (Math.Abs(clean - Math.Truncate(clean)) < 1e-9 && clean is >= int.MinValue and <= int.MaxValue)
            return (int)Math.Truncate(clean);
        return clean;
    }

    static bool SameSettingNode(ModuleFieldSpec field, JsonNode? a, JsonNode? b)
    {
        if (a is null && b is null) return true;
        if (a is null || b is null) return false;
        if (field.Kind is ModuleFieldKind.Number or ModuleFieldKind.Integer)
        {
            if (a.GetValueKind() != JsonValueKind.Number || b.GetValueKind() != JsonValueKind.Number)
                return false;
            return double.TryParse(a.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double da)
                && double.TryParse(b.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double db)
                && Math.Abs(da - db) <= 1e-9;
        }
        return JsonNode.DeepEquals(a, b);
    }

    static int CountNonNull(Dictionary<string, object?> map)
    {
        int n = 0;
        foreach (var v in map.Values)
            if (v is not null) n++;
        return n;
    }

    static void TryRestrictFileMode(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        try
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        catch { }
    }

    static void TryDeleteQuietly(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch { }
    }

    void TryAppendAuditLine(long unixMs, string actor, string moduleId, string[] keys)
    {
        try
        {
            string dir = Path.Combine(_rootDir, "data", "mods", "balance-studio-module-history");
            string logPath = Path.Combine(dir, "audit.jsonl");
            if (!ValidatePathInsideRoot(_rootDir, logPath, out _)) return;
            Directory.CreateDirectory(dir);
            string line = JsonSerializer.Serialize(new
            {
                unixMs,
                actor,
                moduleId,
                keys,
                action = "apply",
            }) + Environment.NewLine;
            File.AppendAllText(logPath, line, Encoding.UTF8);
            TryRestrictFileMode(logPath);
        }
        catch { }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        if (Interlocked.Exchange(ref _subscribedToHost, 0) != 0 && _moduleHost is not null)
        {
            try { _moduleHost.Reloaded -= OnModulesReloaded; }
            catch { }
        }

        // Wait for any in-flight atomic apply to finish cleanly before releasing registrations.
        lock (_writeLock)
        {
            V14Engine? v14;
            IDisposable? reg;
            lock (_statusLock)
            {
                _tokens.Clear();
                foreach (var st in _runtimeById.Values)
                    st.PendingReload = false;
                v14 = _attachedV14;
                reg = _v14Registration;
                _attachedV14 = null;
                _v14Registration = null;
            }
            v14?.DetachModules(this);
            try { reg?.Dispose(); }
            catch { }
        }
    }
}
