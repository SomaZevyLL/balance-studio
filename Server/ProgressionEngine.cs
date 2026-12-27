using System.Globalization;
using System.Text.Json;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed record ProgressionSyncConfig(
    bool Enabled = false,
    int XpRefundPct = 0,
    int? DropPenaltyLevelOffset = null,
    double? DropPenaltyPerLevelPct = null,
    int? DropPenaltyCharacterLevelCap = null)
{
    public const string SectionSlug = "progression";
    public const int DefaultDropLevelOffset = 2;
    public const double DefaultDropPerLevelPct = 2.5;
    public const int DefaultDropCharacterLevelCap = 68;

    public static readonly ProgressionSyncConfig Default = new();
    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasDropOverrides =>
        DropPenaltyLevelOffset.HasValue
        || DropPenaltyPerLevelPct.HasValue
        || DropPenaltyCharacterLevelCap.HasValue;

    public bool HasActiveEffect => Enabled && (XpRefundPct > 0 || HasDropOverrides);

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            w.WriteNumber("xpRefundPct", Math.Clamp(XpRefundPct, 0, 100));
            w.WritePropertyName("drop");
            w.WriteStartObject();
            if (DropPenaltyLevelOffset is int off)
                w.WriteNumber("drop_penalty_level_offset", Math.Clamp(off, 0, 100));
            if (DropPenaltyPerLevelPct is double perLvl && double.IsFinite(perLvl))
                w.WriteNumber("drop_penalty_per_level_pct", Math.Round(Math.Clamp(perLvl, 0.0, 100.0), 1, MidpointRounding.AwayFromZero));
            if (DropPenaltyCharacterLevelCap is int cap)
                w.WriteNumber("drop_penalty_character_level_cap", Math.Clamp(cap, 1, 100));
            w.WriteEndObject();
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid progression configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static ProgressionSyncConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out ProgressionSyncConfig config,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        config = Default;
        errorStatus = 400;
        errorCode = null;
        errorMessage = null;

        if (raw.ValueKind != JsonValueKind.Object)
        {
            if (strict)
            {
                errorStatus = 400;
                errorCode = "invalid";
                errorMessage = "Progression config must be a JSON object.";
                return false;
            }
            return true;
        }

        bool enabled = false;
        int xpRefundPct = 0;
        int? dropOffset = null;
        double? dropPerLvl = null;
        int? dropCap = null;

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedEnabled))
                    {
                        enabled = parsedEnabled;
                    }
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "xpRefundPct":
                    if (prop.Value.ValueKind != JsonValueKind.Number)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'xpRefundPct' must be an integer between 0 and 100.";
                            return false;
                        }
                        break;
                    }
                    if (V14JsonStrict.TryGetStrictInt32(prop.Value, out int parsedRefund))
                    {
                        if (parsedRefund is < 0 or > 100)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = "'xpRefundPct' must be between 0 and 100.";
                                return false;
                            }
                            xpRefundPct = Math.Clamp(parsedRefund, 0, 100);
                        }
                        else
                        {
                            xpRefundPct = parsedRefund;
                        }
                    }
                    else if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = "'xpRefundPct' must be an integer between 0 and 100.";
                        return false;
                    }
                    else if (V14JsonStrict.TryGetStrictDouble(prop.Value, out double approxRefund))
                    {
                        xpRefundPct = Math.Clamp((int)Math.Round(approxRefund, MidpointRounding.AwayFromZero), 0, 100);
                    }
                    break;

                case "drop":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'drop' must be a JSON object.";
                            return false;
                        }
                        break;
                    }
                    if (prop.Value.ValueKind != JsonValueKind.Object)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'drop' must be a JSON object.";
                            return false;
                        }
                        break;
                    }
                    foreach (var dp in prop.Value.EnumerateObject())
                    {
                        switch (dp.Name)
                        {
                            case "drop_penalty_level_offset":
                                if (dp.Value.ValueKind == JsonValueKind.Null)
                                {
                                    dropOffset = null;
                                    break;
                                }
                                if (dp.Value.ValueKind != JsonValueKind.Number)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 400;
                                        errorCode = "invalid";
                                        errorMessage = "'drop_penalty_level_offset' must be an integer between 0 and 100.";
                                        return false;
                                    }
                                    break;
                                }
                                if (V14JsonStrict.TryGetStrictInt32(dp.Value, out int parsedOff))
                                {
                                    if (parsedOff is < 0 or > 100)
                                    {
                                        if (strict)
                                        {
                                            errorStatus = 422;
                                            errorCode = "range";
                                            errorMessage = "'drop_penalty_level_offset' must be between 0 and 100.";
                                            return false;
                                        }
                                        dropOffset = Math.Clamp(parsedOff, 0, 100);
                                    }
                                    else
                                    {
                                        dropOffset = parsedOff;
                                    }
                                }
                                else if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = "'drop_penalty_level_offset' must be an integer between 0 and 100.";
                                    return false;
                                }
                                else if (V14JsonStrict.TryGetStrictDouble(dp.Value, out double approxOff))
                                {
                                    dropOffset = Math.Clamp((int)Math.Round(approxOff, MidpointRounding.AwayFromZero), 0, 100);
                                }
                                break;

                            case "drop_penalty_per_level_pct":
                                if (dp.Value.ValueKind == JsonValueKind.Null)
                                {
                                    dropPerLvl = null;
                                    break;
                                }
                                if (dp.Value.ValueKind != JsonValueKind.Number)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 400;
                                        errorCode = "invalid";
                                        errorMessage = "'drop_penalty_per_level_pct' must be a number between 0 and 100 (step 0.1).";
                                        return false;
                                    }
                                    break;
                                }
                                if (!V14JsonStrict.TryGetStrictDouble(dp.Value, out double parsedPer))
                                {
                                    if (strict)
                                    {
                                        errorStatus = 422;
                                        errorCode = "range";
                                        errorMessage = "'drop_penalty_per_level_pct' must be a finite number between 0 and 100.";
                                        return false;
                                    }
                                    break;
                                }
                                if (parsedPer < 0.0 || parsedPer > 100.0
                                    || Math.Abs(parsedPer * 10.0 - Math.Round(parsedPer * 10.0)) > 1e-6)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 422;
                                        errorCode = "range";
                                        errorMessage = "'drop_penalty_per_level_pct' must be between 0 and 100 in steps of 0.1.";
                                        return false;
                                    }
                                    dropPerLvl = Math.Round(Math.Clamp(parsedPer, 0.0, 100.0), 1, MidpointRounding.AwayFromZero);
                                }
                                else
                                {
                                    dropPerLvl = Math.Round(parsedPer, 1, MidpointRounding.AwayFromZero);
                                }
                                break;

                            case "drop_penalty_character_level_cap":
                                if (dp.Value.ValueKind == JsonValueKind.Null)
                                {
                                    dropCap = null;
                                    break;
                                }
                                if (dp.Value.ValueKind != JsonValueKind.Number)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 400;
                                        errorCode = "invalid";
                                        errorMessage = "'drop_penalty_character_level_cap' must be an integer between 1 and 100.";
                                        return false;
                                    }
                                    break;
                                }
                                if (V14JsonStrict.TryGetStrictInt32(dp.Value, out int parsedCap))
                                {
                                    if (parsedCap is < 1 or > 100)
                                    {
                                        if (strict)
                                        {
                                            errorStatus = 422;
                                            errorCode = "range";
                                            errorMessage = "'drop_penalty_character_level_cap' must be between 1 and 100.";
                                            return false;
                                        }
                                        dropCap = Math.Clamp(parsedCap, 1, 100);
                                    }
                                    else
                                    {
                                        dropCap = parsedCap;
                                    }
                                }
                                else if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = "'drop_penalty_character_level_cap' must be an integer between 1 and 100.";
                                    return false;
                                }
                                else if (V14JsonStrict.TryGetStrictDouble(dp.Value, out double approxCap))
                                {
                                    dropCap = Math.Clamp((int)Math.Round(approxCap, MidpointRounding.AwayFromZero), 1, 100);
                                }
                                break;

                            default:
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Unsupported drop penalty setting '{dp.Name}'.";
                                    return false;
                                }
                                break;
                        }
                    }
                    break;

                default:
                    if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"Field '{prop.Name}' is read-only or not accepted in progression settings.";
                        return false;
                    }
                    break;
            }
        }

        config = new ProgressionSyncConfig(enabled, xpRefundPct, dropOffset, dropPerLvl, dropCap);
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);
        if (XpRefundPct > 0)
        {
            ru.Add($"Возврат потери XP {XpRefundPct}% (весь сервер)");
            en.Add($"XP penalty recovery {XpRefundPct}% (server-wide)");
        }
        if (DropPenaltyLevelOffset is int off)
        {
            ru.Add($"Сдвиг штрафа добычи {off}");
            en.Add($"Drop penalty offset {off}");
        }
        if (DropPenaltyPerLevelPct is double per)
        {
            string fmt = per.ToString("0.#", CultureInfo.InvariantCulture);
            ru.Add($"Потеря добычи за уровень {fmt}%");
            en.Add($"Drop loss per level {fmt}%");
        }
        if (DropPenaltyCharacterLevelCap is int cap)
        {
            ru.Add($"Предел уровня для добычи {cap}");
            en.Add($"Drop penalty level cap {cap}");
        }
        return ru.Count > 0 ? (string.Join(" · ", ru), string.Join(" · ", en)) : null;
    }
}

public sealed record OnlineLeagueSnapshot(
    string PlayerId,
    string CharacterName,
    string LeagueName,
    bool HardMode,
    LeagueRules Rules);

/// <summary>
/// V14-04 Progression Synchronization engine:
/// - Server-wide <see cref="Progression.LevelDifferencePenaltyHook"/> with safe single-instance ownership and 409 conflict checks;
/// - Drop penalty curve synchronization merged into the single <c>campaign</c> layer of <see cref="SystemSettingsCoordinator"/>;
/// - Read-only diagnostics for Progression.* vs SystemSettings and online player league rules / gem XP multiplier.
/// </summary>
public sealed class ProgressionEngine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly CampaignProgressionEngine? _campaignEngine;
    readonly Action<string> _log;
    readonly Func<IReadOnlyList<OnlineLeagueSnapshot>> _onlinePlayersProvider;

    readonly object _hookLock = new();
    readonly Func<int, double, double, double> _penaltyHook;
    int _xpRefundPct;
    bool _hookOwned;
    long _activationGen;

    readonly object _diagCacheLock = new();
    string? _cachedPlayerId;
    string? _cachedLeagueName;
    LeagueRules? _cachedRules;
    object? _cachedLeaguePayload;

    readonly List<IDisposable> _ownedHandles = [];
    int _disposed;

    public ProgressionEngine(
        BalanceStudioState state,
        SystemSettingsCoordinator settingsCoordinator,
        CampaignProgressionEngine? campaignEngine,
        Action<string> log,
        Func<IReadOnlyList<OnlineLeagueSnapshot>>? onlinePlayersProvider = null)
    {
        _state = state;
        _settingsCoordinator = settingsCoordinator;
        _campaignEngine = campaignEngine;
        _log = log;
        _onlinePlayersProvider = onlinePlayersProvider ?? ReadLiveOnlinePlayers;
        _penaltyHook = OnLevelDifferencePenalty;
    }

    internal Func<int, double, double, double> PenaltyHookDelegate => _penaltyHook;

    public static double ApplyXpPenaltyRefund(double penalty, int xpRefundPct)
    {
        if (!double.IsFinite(penalty)) return penalty;
        int pct = Math.Clamp(xpRefundPct, 0, 100);
        if (pct <= 0 || penalty >= 1.0) return penalty;
        return penalty + (1.0 - penalty) * (pct / 100.0);
    }

    double OnLevelDifferencePenalty(int playerLevel, double effectiveMonsterLevel, double penalty) =>
        ApplyXpPenaltyRefund(penalty, Volatile.Read(ref _xpRefundPct));

    public string GetHookStatus()
    {
        lock (_hookLock)
        {
            var current = Progression.LevelDifferencePenaltyHook;
            if (current is null)
            {
                _hookOwned = false;
                return "free";
            }
            if (ReferenceEquals(current, _penaltyHook))
            {
                _hookOwned = true;
                return "ours";
            }
            _hookOwned = false;
            return "foreign";
        }
    }

    public bool IsHookOwned
    {
        get
        {
            lock (_hookLock)
            {
                if (!ReferenceEquals(Progression.LevelDifferencePenaltyHook, _penaltyHook))
                    _hookOwned = false;
                return _hookOwned;
            }
        }
    }

    public void InvalidateDiagnosticCache()
    {
        lock (_diagCacheLock)
        {
            _cachedPlayerId = null;
            _cachedLeagueName = null;
            _cachedRules = null;
            _cachedLeaguePayload = null;
        }
    }

    public void Register(V14Engine v14Engine, bool subscribePlayerEvents = true)
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(ProgressionEngine));

        if (subscribePlayerEvents)
        {
            string ownerId = v14Engine.OwnerId;
            _ownedHandles.Add(GameEvents.PlayerEntered.Add(ownerId, _ =>
            {
                InvalidateDiagnosticCache();
                return Task.CompletedTask;
            }));
            _ownedHandles.Add(GameEvents.PlayerLeaving.Add(ownerId, (_, _) =>
            {
                InvalidateDiagnosticCache();
                return Task.CompletedTask;
            }));
            _ownedHandles.Add(GameEvents.CharacterAtRest.Add(ownerId, _ =>
            {
                InvalidateDiagnosticCache();
                return Task.CompletedTask;
            }));
        }

        _ownedHandles.Add(v14Engine.Register(CreateDescriptor()));
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = ProgressionSyncConfig.SectionSlug,
        ParentTab = "campaign",
        PresetScope = "campaign",
        TargetKey = "v1404",
        TitleRu = "Синхронизация прогрессии",
        TitleEn = "Progression sync",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = false,
        CompatibilitySubsystem = "v14Progression",
        DefaultConfig = static () => ProgressionSyncConfig.DefaultJsonElement,
        Validate = ProgressionSyncConfig.Validate,
        IsActive = static el => ProgressionSyncConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap, null),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildProgressionMetaFromContext(ctx, snap, this),
        DescribeChange = static el => ProgressionSyncConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(ProgressionEngine));

        if (!ProgressionSyncConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid progression configuration.");

        if (parsed.Enabled && parsed.XpRefundPct > 0)
        {
            lock (_hookLock)
            {
                var current = Progression.LevelDifferencePenaltyHook;
                if (current is not null && !ReferenceEquals(current, _penaltyHook))
                {
                    _hookOwned = false;
                    throw new InvalidOperationException("Another mod already owns the server-wide XP level-penalty hook.");
                }
            }
        }
        return parsed;
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(ProgressionEngine));

        var cfg = prepared as ProgressionSyncConfig ?? ProgressionSyncConfig.Default;

        int prevRefundPct;
        bool installedByThisCall = false;
        bool hadHookBefore;

        lock (_hookLock)
        {
            prevRefundPct = Volatile.Read(ref _xpRefundPct);
            var current = Progression.LevelDifferencePenaltyHook;
            hadHookBefore = ReferenceEquals(current, _penaltyHook);

            if (cfg.Enabled && cfg.XpRefundPct > 0)
            {
                if (current is not null && !hadHookBefore)
                {
                    _hookOwned = false;
                    throw new InvalidOperationException("Another mod already owns the server-wide XP level-penalty hook.");
                }

                Volatile.Write(ref _xpRefundPct, cfg.XpRefundPct);
                if (current is null)
                {
                    Progression.LevelDifferencePenaltyHook = _penaltyHook;
                    if (!ReferenceEquals(Progression.LevelDifferencePenaltyHook, _penaltyHook))
                    {
                        _hookOwned = false;
                        Volatile.Write(ref _xpRefundPct, 0);
                        throw new InvalidOperationException("Concurrent writer claimed the XP level-penalty hook slot.");
                    }
                    installedByThisCall = true;
                }
                _hookOwned = true;
            }
            else
            {
                Volatile.Write(ref _xpRefundPct, 0);
                if (hadHookBefore && ReferenceEquals(Progression.LevelDifferencePenaltyHook, _penaltyHook))
                    Progression.LevelDifferencePenaltyHook = null;
                _hookOwned = false;
            }
        }

        try
        {
            SyncCampaignLayer(cfg);
        }
        catch
        {
            // Compensate only our own hook mutation on campaign-layer failure.
            lock (_hookLock)
            {
                Volatile.Write(ref _xpRefundPct, prevRefundPct);
                if (installedByThisCall && ReferenceEquals(Progression.LevelDifferencePenaltyHook, _penaltyHook))
                {
                    Progression.LevelDifferencePenaltyHook = null;
                    _hookOwned = false;
                }
                else if (hadHookBefore && prevRefundPct > 0 && Progression.LevelDifferencePenaltyHook is null)
                {
                    Progression.LevelDifferencePenaltyHook = _penaltyHook;
                    _hookOwned = ReferenceEquals(Progression.LevelDifferencePenaltyHook, _penaltyHook);
                }
            }
            throw;
        }

        long gen = Interlocked.Increment(ref _activationGen);
        return new ActivationHandle(this, gen);
    }

    void SyncCampaignLayer(ProgressionSyncConfig? explicitProgression = null, bool omitProgression = false)
    {
        if (_campaignEngine is not null && explicitProgression is null && !omitProgression)
        {
            _campaignEngine.SyncAll();
            return;
        }
        CampaignProgressionEngine.SyncCampaignSystemSettings(
            _state.Current,
            _settingsCoordinator,
            progressionOverride: explicitProgression,
            omitProgression: omitProgression);
    }

    void DeactivateIfGeneration(long gen)
    {
        if (Volatile.Read(ref _activationGen) != gen)
            return;
        ReleaseOwnedHook();
        if (Volatile.Read(ref _disposed) == 0)
            SyncCampaignLayer(omitProgression: true);
    }

    void ReleaseOwnedHook()
    {
        lock (_hookLock)
        {
            Volatile.Write(ref _xpRefundPct, 0);
            if (ReferenceEquals(Progression.LevelDifferencePenaltyHook, _penaltyHook))
                Progression.LevelDifferencePenaltyHook = null;
            _hookOwned = false;
        }
    }

    public object BuildMeta(BalanceSnapshot snap, string? requestedPlayer)
    {
        var rows = _settingsCoordinator.GetProgressionDiagnostics();
        string hook = GetHookStatus();
        var (leagueRules, gemXp, onlineList, selectedPlayer) = ResolveLeagueRulesDiagnostic(requestedPlayer);

        var camp = snap.Difficulty.Campaign;
        var sys = SystemSettings.Default;
        bool suppressedByCampaign = (camp.Enabled && camp.DisableDropLevelPenalty) || !sys.DropPenaltyEnabled;
        bool formulaOverrideActive = false;
        try
        {
            formulaOverrideActive = Quantities.HasOverrides && Quantities.Active("drop_penalty_multiplier", null);
        }
        catch { }

        double exampleMult = ItemDrops.DropPenaltyMultiplier(80, 60);
        double examplePct = Math.Round(exampleMult * 100.0, 2, MidpointRounding.AwayFromZero);

        return new
        {
            Rows = rows.Select(r => new
            {
                r.Key,
                r.Base,
                r.Actual,
                r.Owned,
                r.Mismatch,
                Conflict = r.ExternalConflict,
            }).ToArray(),
            Hook = hook,
            LeagueRules = leagueRules,
            GemXp = gemXp,
            Global = true,
            DropCurve = new
            {
                Enabled = sys.DropPenaltyEnabled,
                SuppressedByCampaign = suppressedByCampaign,
                BaseOffset = ProgressionSyncConfig.DefaultDropLevelOffset,
                BasePerLevelPct = ProgressionSyncConfig.DefaultDropPerLevelPct,
                BaseCap = ProgressionSyncConfig.DefaultDropCharacterLevelCap,
                EffectiveOffset = sys.DropPenaltyLevelOffset,
                EffectivePerLevelPct = sys.DropPenaltyPerLevelPct,
                EffectiveCap = sys.DropPenaltyCharacterLevelCap,
                ExamplePlayerLevel = 80,
                ExampleAreaLevel = 60,
                ExampleMultiplierPct = examplePct,
                FormulaOverrideActive = formulaOverrideActive,
            },
            OnlinePlayers = onlineList,
            SelectedPlayer = selectedPlayer,
        };
    }

    (object LeagueRules, double? GemXp, object[] OnlinePlayers, string? SelectedPlayer) ResolveLeagueRulesDiagnostic(string? requestedPlayer)
    {
        IReadOnlyList<OnlineLeagueSnapshot> online;
        try
        {
            online = _onlinePlayersProvider() ?? [];
        }
        catch
        {
            online = [];
        }

        var ordered = online
            .Where(p => p is not null && !string.IsNullOrWhiteSpace(p.CharacterName))
            .OrderBy(p => p.CharacterName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.PlayerId, StringComparer.Ordinal)
            .ToArray();

        var onlineSummaries = ordered
            .Select(p => (object)new { Id = p.PlayerId, Name = p.CharacterName, League = p.LeagueName })
            .ToArray();

        OnlineLeagueSnapshot? target = null;
        if (!string.IsNullOrWhiteSpace(requestedPlayer))
        {
            string wanted = requestedPlayer.Trim();
            target = ordered.FirstOrDefault(p =>
                string.Equals(p.CharacterName, wanted, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.PlayerId, wanted, StringComparison.OrdinalIgnoreCase));
        }
        else if (ordered.Length > 0)
        {
            target = ordered[0];
        }

        if (target is null)
        {
            InvalidateDiagnosticCache();
            return (new { Available = false }, null, onlineSummaries, null);
        }

        var rules = target.Rules ?? LeagueRules.Standard;
        double gemXp = rules.GemExperienceMultiplier ?? 1.0;

        lock (_diagCacheLock)
        {
            if (_cachedLeaguePayload is not null
                && string.Equals(_cachedPlayerId, target.PlayerId, StringComparison.Ordinal)
                && string.Equals(_cachedLeagueName, target.LeagueName, StringComparison.Ordinal)
                && Equals(_cachedRules, rules))
            {
                return (_cachedLeaguePayload, gemXp, onlineSummaries, target.CharacterName);
            }

            var payload = new
            {
                Available = true,
                League = target.LeagueName,
                HardMode = target.HardMode,
                GemXpMultiplier = gemXp,
                ItemDropMultiplier = rules.ItemDropMultiplier,
                GoldMultiplier = rules.GoldMultiplier,
                EquipmentRarityMultiplier = rules.EquipmentRarityMultiplier,
                ExperiencePenaltyStartLevel = rules.ExperiencePenaltyStartLevel,
                ExperienceMultiplierPerLevel = rules.ExperienceMultiplierPerLevel,
                CraftingBench = rules.CraftingBench,
                TownRefillsFlasks = rules.TownRefillsFlasks,
                PersistsVitals = rules.PersistsVitals,
                HardcoreDeathToVoid = rules.HardcoreDeathToVoid,
            };

            _cachedPlayerId = target.PlayerId;
            _cachedLeagueName = target.LeagueName;
            _cachedRules = rules;
            _cachedLeaguePayload = payload;
            return (payload, gemXp, onlineSummaries, target.CharacterName);
        }
    }

    static IReadOnlyList<OnlineLeagueSnapshot> ReadLiveOnlinePlayers()
    {
        var players = StashAdminService.GetOnlinePlayers();
        if (players.Count == 0) return [];
        var list = new List<OnlineLeagueSnapshot>(players.Count);
        foreach (var player in players)
        {
            if (player.Closed || player.LeavingArea) continue;
            try
            {
                var league = Program.LeagueFor(player);
                string charName = Program.CharacterName(player);
                if (string.IsNullOrWhiteSpace(charName)) continue;
                string pid = player.Character.Id?.ToString("N") ?? player.Id.ToString(CultureInfo.InvariantCulture);
                list.Add(new OnlineLeagueSnapshot(pid, charName, league.Name, league.HardMode, league.Rules));
            }
            catch { }
        }
        return list;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        foreach (var handle in _ownedHandles)
        {
            try { handle.Dispose(); }
            catch (Exception ex) { _log($"[progression] handle dispose failed: {ex.Message}"); }
        }
        _ownedHandles.Clear();

        ReleaseOwnedHook();
        InvalidateDiagnosticCache();
        try
        {
            SyncCampaignLayer(omitProgression: true);
        }
        catch (Exception ex)
        {
            _log($"[progression] campaign layer cleanup on dispose failed: {ex.Message}");
        }
    }

    sealed class ActivationHandle(ProgressionEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
