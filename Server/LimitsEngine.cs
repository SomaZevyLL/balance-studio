using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-21 Character limits and gold auto-pickup runtime engine:
/// - Applies the 6 writable SystemSettings keys through <see cref="SystemSettingsCoordinator"/>
///   under dedicated layer <c>"v14-limits"</c> without conflicting with <c>"leagues"</c>, <c>"campaign"</c>,
///   <c>"loot"</c>, <c>"gamba_valdo"</c>, or <c>"v14-waves"</c>;
/// - Never writes to or erases <see cref="LimitSettings"/> or per-item individual limits;
/// - Zero-allocation disabled hot path and idempotent <see cref="Dispose"/> releasing only <c>"v14-limits"</c>.
/// </summary>
public sealed class LimitsEngine : IDisposable
{
    public const string SettingsLayerId = "v14-limits";

    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    readonly Func<LimitSettings>? _limitsProvider;
    readonly object _gate = new();

    IDisposable? _v14Registration;
    IDisposable? _backpack;
    V14Engine? _attachedV14;
    long _activationGen;
    int _activeOverrideCount;
    int _disposed;

    public LimitsEngine(
        SystemSettingsCoordinator settingsCoordinator,
        Action<string> log,
        Func<LimitSettings>? limitsProvider = null)
    {
        _settingsCoordinator = settingsCoordinator;
        _log = log;
        _limitsProvider = limitsProvider;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Zero-allocation status check for hot-path callers.</summary>
    public bool HasActiveOverrides => Volatile.Read(ref _activeOverrideCount) > 0;

    LimitSettings ResolveLimitSettings()
    {
        if (_limitsProvider is not null)
            return _limitsProvider() ?? LimitSettings.Default;
        return Program.Items?.Limits ?? LimitSettings.Default;
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(LimitsEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachLimits(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = LimitsConfig.SectionSlug,
        ParentTab = "campaign",
        PresetScope = "campaign",
        TargetKey = "v1421",
        TitleRu = "Лимиты персонажа и золото",
        TitleEn = "Character limits and gold",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Limits",
        DefaultConfig = static () => LimitsConfig.DefaultJsonElement,
        Validate = static (raw, strict) => LimitsConfig.Validate(raw, strict),
        IsActive = static el => LimitsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildLimitsMetaFromContext(ctx, snap, this),
        DescribeChange = static el => LimitsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.DescribeChange() : null,
        BuildRules = static el => LimitsConfig.TryParse(el, strict: false, out var c, out _, out _, out _) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(LimitsEngine));
        if (!LimitsConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err))
            throw new ArgumentException(err ?? "Invalid character limits configuration.");

        if (parsed.HasActiveEffect)
        {
            var nextMap = new Dictionary<string, double>(SystemSettings.Default.Values, StringComparer.OrdinalIgnoreCase);
            foreach (var (k, v) in parsed.Values)
                nextMap[k] = v;

            foreach (var (k, v) in parsed.Values)
            {
                if (!SystemSettings.Validate(k, v, nextMap, out string? sysErr))
                    throw new ArgumentException(sysErr ?? $"System setting '{k}' failed validation.");
            }
        }

        return parsed;
    }

    internal static void GrantBackpack(StatSheet sheet) =>
        sheet.Add(Stat.PrimalistAscendancyExpandedMainInventory, 1);

    void SetBackpackLocked(bool enabled, string ownerId)
    {
        if (enabled == (_backpack is not null)) return;
        if (enabled) _backpack = GameEvents.Stats.Add(ownerId, GrantBackpack);
        else Interlocked.Exchange(ref _backpack, null)?.Dispose();
        // The core owns access to row 84. Never move, clone or discard its contents.
        PlayerRuleRefresh.Online(static player => PlayerRuleRefresh.Stats(player, backpack: true), _log);
    }

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(LimitsEngine));
        var cfg = prepared as LimitsConfig ?? LimitsConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(LimitsEngine));

            if (cfg.Enabled && cfg.Values.Count > 0)
            {
                _settingsCoordinator.SetLayer(SettingsLayerId, overrides: cfg.Values);
            }
            else
            {
                _settingsCoordinator.ClearLayer(SettingsLayerId);
            }
            SetBackpackLocked(cfg.Enabled && cfg.Backpack, ownerId);
            Volatile.Write(ref _activeOverrideCount, cfg.Enabled ? cfg.Values.Count + (cfg.Backpack ? 1 : 0) : 0);

            long gen = Interlocked.Increment(ref _activationGen);
            return new ActivationHandle(this, gen);
        }
    }

    void DeactivateIfGeneration(long gen)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _activationGen) != gen)
                return;
            SetBackpackLocked(false, "");
            Volatile.Write(ref _activeOverrideCount, 0);
            if (!IsDisposed)
                _settingsCoordinator.ClearLayer(SettingsLayerId);
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var sysValues = SystemSettings.Default.Values;
        var limitMap = ResolveLimitSettings().All;
        var rows = new object[LimitsConfig.Rows.Count];

        for (int i = 0; i < LimitsConfig.Rows.Count; i++)
        {
            var r = LimitsConfig.Rows[i];
            double sysEff = sysValues.TryGetValue(r.Key, out double liveVal) && double.IsFinite(liveVal)
                ? liveVal
                : r.BaseValue;

            bool hasOverride = false;
            int? overrideValue = null;
            int overrideCount = 0;
            double effective = sysEff;

            if (r.ExactLimitKey is not null && limitMap.TryGetValue(r.ExactLimitKey, out int exactOv))
            {
                hasOverride = true;
                overrideValue = Math.Max(0, exactOv);
                overrideCount = 1;
                effective = Math.Max(0, exactOv);
            }
            else if (r.PrefixLimitKey is not null)
            {
                foreach (var kv in limitMap)
                {
                    if (kv.Key.StartsWith(r.PrefixLimitKey, StringComparison.OrdinalIgnoreCase))
                        overrideCount++;
                }
                hasOverride = overrideCount > 0;
            }

            bool individualLimitMayApply = r.AlwaysHasIndividualLimitNote || hasOverride;

            rows[i] = new
            {
                Key = r.Key,
                Base = r.BaseValue,
                Effective = effective,
                SystemEffective = sysEff,
                Min = r.Min,
                Max = r.Max,
                Writable = true,
                Type = r.IsInteger ? "i" : "n",
                Group = r.Group,
                LabelRu = r.LabelRu,
                LabelEn = r.LabelEn,
                HasOverride = hasOverride,
                OverrideValue = overrideValue,
                OverrideCount = overrideCount,
                IndividualLimitMayApply = individualLimitMayApply,
            };
        }

        return new
        {
            Global = true,
            LimitOverridesCount = limitMap.Count,
            Rows = rows,
        };
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? regToDispose;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            Interlocked.Increment(ref _activationGen);
            SetBackpackLocked(false, "");
            Volatile.Write(ref _activeOverrideCount, 0);
            regToDispose = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        try { _settingsCoordinator.ClearLayer(SettingsLayerId); }
        catch (Exception ex) { _log($"[v14-limits] coordinator cleanup warning: {ex.Message}"); }

        v14ToDetach?.DetachLimits(this);
        try { regToDispose?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(LimitsEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
