using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-15 Simulacrum waves runtime engine:
/// - Applies the 10 writable <c>simulacrum_*</c> SystemSettings through <see cref="SystemSettingsCoordinator"/>
///   under dedicated layer <c>"v14-waves"</c>, never touching <c>"gamba_valdo"</c> or <c>"leagues"</c>;
/// - Optionally appends at most one verified currency stack in <see cref="GameEvents.RewardPool"/> strictly for
///   <c>simulacrum_wave</c> rolls meeting the configured wave floor;
/// - Zero-allocation disabled hot path (no RewardPool subscription while off, volatile early-out on direct calls);
/// - Idempotent <see cref="Dispose"/> releasing every hook and clearing only <c>"v14-waves"</c>.
/// </summary>
public sealed class WavesEngine : IDisposable
{
    public const string SettingsLayerId = "v14-waves";
    public const string SimulacrumPoolId = "simulacrum_wave";

    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    readonly Func<string, ItemCatalog.BaseType?>? _baseLookup;
    readonly Func<string, bool>? _isRetired;
    readonly object _gate = new();

    WavesBonusConfig? _activeBonus;
    IDisposable? _rewardPoolSub;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    long _activationGen;
    int _disposed;

    public WavesEngine(
        SystemSettingsCoordinator settingsCoordinator,
        Action<string> log,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null)
    {
        _settingsCoordinator = settingsCoordinator;
        _log = log;
        _baseLookup = baseLookup;
        _isRetired = isRetired;
    }

    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public bool IsRewardPoolSubscribed { get { lock (_gate) return _rewardPoolSub is not null; } }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(WavesEngine));
        var reg = v14Engine.Register(CreateDescriptor());
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachWaves(this);
        return reg;
    }

    public V14SectionDescriptor CreateDescriptor() => new()
    {
        Slug = WavesConfig.SectionSlug,
        ParentTab = "leagues",
        PresetScope = "leagues",
        TargetKey = "v1415",
        TitleRu = "Симулякр (волны)",
        TitleEn = "Simulacrum waves",
        Kind = V14SheetKind.F,
        IsPrivate = false,
        PublishRules = true,
        CompatibilitySubsystem = "v14Waves",
        DefaultConfig = static () => WavesConfig.DefaultJsonElement,
        Validate = (raw, strict) => WavesConfig.Validate(raw, strict, _baseLookup, _isRetired),
        IsActive = el => WavesConfig.TryParse(el, strict: false, out var c, out _, out _, out _, _baseLookup, _isRetired) && c.HasActiveEffect,
        BuildMeta = snap => BuildMeta(snap),
        BuildMetaForContext = (ctx, snap) => WebEditorServer.BuildWavesMetaFromContext(ctx, snap, this),
        DescribeChange = el => WavesConfig.TryParse(el, strict: false, out var c, out _, out _, out _, _baseLookup, _isRetired) ? c.DescribeChange() : null,
        BuildRules = el => WavesConfig.TryParse(el, strict: false, out var c, out _, out _, out _, _baseLookup, _isRetired) ? c.BuildPublicRules() : [],
        PrepareActivation = PrepareActivation,
        CommitActivation = CommitActivation,
    };

    object PrepareActivation(JsonElement config, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(WavesEngine));
        if (!WavesConfig.TryParse(config, strict: true, out var parsed, out _, out _, out string? err, _baseLookup, _isRetired))
            throw new ArgumentException(err ?? "Invalid Simulacrum waves configuration.");

        if (parsed.HasActiveSettings)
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

    IDisposable CommitActivation(object? prepared, string ownerId)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(WavesEngine));
        var cfg = prepared as WavesConfig ?? WavesConfig.Default;

        lock (_gate)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(WavesEngine));

            if (cfg.HasActiveSettings)
                _settingsCoordinator.SetLayer(SettingsLayerId, overrides: cfg.Values);
            else
                _settingsCoordinator.ClearLayer(SettingsLayerId);

            if (cfg.HasActiveBonus)
            {
                Volatile.Write(ref _activeBonus, cfg.Bonus);
                _rewardPoolSub ??= GameEvents.RewardPool.Add(ownerId, OnRewardPool);
            }
            else
            {
                Volatile.Write(ref _activeBonus, null);
                var oldSub = _rewardPoolSub;
                _rewardPoolSub = null;
                oldSub?.Dispose();
            }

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
            Volatile.Write(ref _activeBonus, null);
            var oldSub = _rewardPoolSub;
            _rewardPoolSub = null;
            oldSub?.Dispose();
            if (!IsDisposed)
                _settingsCoordinator.ClearLayer(SettingsLayerId);
        }
    }

    void OnRewardPool(RewardPoolRoll roll) => TryApplyRewardPool(roll);

    /// <summary>
    /// Hot-path reward pool handler. Allocates zero bytes when disabled or for unrelated pools.
    /// Appends at most one verified stack to <paramref name="roll"/>; leaves the list intact on any error.
    /// </summary>
    public bool TryApplyRewardPool(RewardPoolRoll? roll)
    {
        var bonus = Volatile.Read(ref _activeBonus);
        if (bonus is null || roll is null)
            return false;

        if (!string.Equals(roll.PoolId, SimulacrumPoolId, StringComparison.Ordinal))
            return false;

        if (!roll.Details.TryGetValue("wave", out string? waveText)
            || !int.TryParse(waveText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int wave)
            || wave < WavesConfig.MinWave
            || wave > WavesConfig.MaxWave
            || wave < bonus.FromWave)
        {
            return false;
        }

        int level = Math.Clamp(74 + wave, 75, 84);
        if (roll.Details.TryGetValue("level", out string? levelText))
        {
            if (!int.TryParse(levelText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedLevel)
                || parsedLevel < 1 || parsedLevel > 100)
            {
                return false;
            }
            level = parsedLevel;
        }

        if (roll.Details.TryGetValue("bosses", out string? bossesText))
        {
            if (!int.TryParse(bossesText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int bosses)
                || bosses < 0)
            {
                return false;
            }
        }

        try
        {
            if (!RewardPolicy.TryCreateStack(bonus.ItemKey, bonus.Count, (byte)level, out var stack, out _, _baseLookup, _isRetired)
                || stack is null)
            {
                return false;
            }
            roll.Rewards.Add(stack);
            return true;
        }
        catch (Exception ex)
        {
            _log($"[v14-waves] bonus reward skipped due to error: {ex.Message}");
            return false;
        }
    }

    public object BuildMeta(BalanceSnapshot snap)
    {
        var sysValues = SystemSettings.Default.Values;
        var rows = new object[WavesConfig.Rows.Count];
        for (int i = 0; i < WavesConfig.Rows.Count; i++)
        {
            var r = WavesConfig.Rows[i];
            double effective = sysValues.TryGetValue(r.Key, out double liveVal) && double.IsFinite(liveVal)
                ? liveVal
                : r.BaseValue;
            rows[i] = new
            {
                Key = r.Key,
                Base = r.BaseValue,
                Effective = effective,
                Min = r.Writable ? (double?)r.Min : null,
                Max = r.Writable ? (double?)r.Max : null,
                Writable = r.Writable,
                Type = r.Writable ? (r.IsInteger ? "i" : "n") : "R",
                Group = r.Group,
                LabelRu = r.LabelRu,
                LabelEn = r.LabelEn,
            };
        }

        var (bonusItems, maxStack) = RewardPolicy.BuildMeta(_baseLookup, _isRetired);

        return new
        {
            Global = true,
            MaxWave = WavesConfig.MaxWave,
            Rows = rows,
            BonusItems = bonusItems,
            MaxStack = maxStack,
            ValdoRoute = "leagues/valdo",
            GambaRoute = "gamba",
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
            Volatile.Write(ref _activeBonus, null);
            var sub = _rewardPoolSub;
            _rewardPoolSub = null;
            try { sub?.Dispose(); }
            catch (Exception ex) { _log($"[v14-waves] reward pool dispose warning: {ex.Message}"); }

            regToDispose = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;
        }

        try { _settingsCoordinator.ClearLayer(SettingsLayerId); }
        catch (Exception ex) { _log($"[v14-waves] coordinator cleanup warning: {ex.Message}"); }

        v14ToDetach?.DetachWaves(this);
        try { regToDispose?.Dispose(); } catch { }
    }

    sealed class ActivationHandle(WavesEngine owner, long generation) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            owner.DeactivateIfGeneration(generation);
        }
    }
}
