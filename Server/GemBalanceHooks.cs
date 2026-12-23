using System.Reflection;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class GemBalanceHooks : IDisposable
{
    [ThreadStatic]
    static bool _suppressHooks;

    // Soft binding to SkillCatalog.CooldownHook (added in LocalExile #2549 / e7fd7541c)
    // so Balance Studio compiles cleanly against older builds while activating natively on e7fd7541c+.
    static readonly PropertyInfo? CooldownHookProperty =
        typeof(SkillCatalog).GetProperty("CooldownHook", BindingFlags.Public | BindingFlags.Static);

    public static bool IsCooldownHookAvailable =>
        CooldownHookProperty is { CanRead: true, CanWrite: true }
        && CooldownHookProperty.PropertyType == typeof(Func<string, int, int, int>);

    readonly object _gate = new();
    IDisposable? _gemHook;
    IDisposable? _skillHook;
    IDisposable? _supportsHook;
    Func<string, int, int, int>? _installedCooldownHook;
    Func<string, int, int, int>? _previousCooldownHook;
    string? _owner;

    static readonly HashSet<uint> NonScalableSupportStats =
    [
        Stat.SupportedActiveSkillGemLevelPlus,
        Stat.SupportedActiveSkillGemQualityPct,
        Stat.BaseManaCost,
        Stat.ManaCost,
        Stat.BaseManaCostPct,
        Stat.BaseLifeCost,
        Stat.LifeCost,
        Stat.BaseLifeCostPct,
        Stat.BaseEsCost,
        Stat.EsCost,
        Stat.BaseRageCost,
        Stat.TotalBaseRageCost,
        Stat.BaseSpellCastTimeMs,
        Stat.VirtualBaseSpellCastTimeMs,
        Stat.BaseSpellCastTimeMsOverride,
        Stat.HundredTimesCastsPerSecond,
        Stat.BaseCooldownCount,
        Stat.VirtualTotalCooldownCount,
        Stat.BaseSkillIsInstant,
        Stat.SkillIsInstant,
        Stat.CastingSpell,
        Stat.SkillIsNovaSkill,
        Stat.SkillIsBrandSkill,
    ];

    readonly BalanceStudioState _state;
    readonly GemCatalogBridge _catalog;

    public GemBalanceHooks(BalanceStudioState state, GemCatalogBridge catalog)
    {
        _state = state;
        _catalog = catalog;
    }

    public static T RunWithoutOverrides<T>(Func<T> action)
    {
        bool prev = _suppressHooks;
        _suppressHooks = true;
        try { return action(); }
        finally { _suppressHooks = prev; }
    }

    public void Register(string ownerId)
    {
        _owner = ownerId;
        _state.GemsChanged += Sync;
        Sync();
    }

    // ActiveSkills and PlayerStatsCache rebuild on the hook revision, even when the
    // character sheet itself did not change. A snapshot is applied at most once.
    void Sync()
    {
        lock (_gate)
        {
            if (_owner is null) return;
            var entries = _state.Current.GemsByEffectId;
            var old = _gemHook;
            if (entries.Count == 0)
            {
                _gemHook = null;
                _skillHook?.Dispose();
                _skillHook = null;
                _supportsHook?.Dispose();
                _supportsHook = null;
                DetachCooldownHookLocked();
            }
            else
            {
                _skillHook ??= GameHooks.SkillStats.Add(_owner, OnSkillStats);
                _supportsHook ??= GameHooks.Supports.Add(_owner, OnSupports);
                _gemHook = GameEvents.GemLevelStats.Add(_owner, (id, level, stats) =>
                {
                    if (_suppressHooks || !ReferenceEquals(entries, _state.Current.GemsByEffectId)) return;
                    if (!TryResolveOverride(entries, id, out var ov, out var primaryId) || ov.IsEmpty) return;
                    ApplyToEffectStats(_catalog.ByEffectId(primaryId), level, ov, stats);
                });

                bool hasCooldownOverride = entries.Values.Any(v => v.CooldownMs.HasValue);
                if (hasCooldownOverride)
                    SyncCooldownHookLocked(entries);
                else
                    DetachCooldownHookLocked();
            }
            old?.Dispose();
        }
    }

    void SyncCooldownHookLocked(IReadOnlyDictionary<string, GemOverride> entries)
    {
        if (!IsCooldownHookAvailable) return;
        var current = (Func<string, int, int, int>?)CooldownHookProperty!.GetValue(null);
        if (_installedCooldownHook is null || !ReferenceEquals(current, _installedCooldownHook))
            _previousCooldownHook = current;

        var prev = _previousCooldownHook;
        Func<string, int, int, int> next = (effectId, level, ms) =>
        {
            int baseMs = prev is not null ? prev(effectId, level, ms) : ms;
            if (_suppressHooks || !ReferenceEquals(entries, _state.Current.GemsByEffectId)) return baseMs;
            if (TryResolveOverride(entries, effectId, out var ov, out _) && ov.CooldownMs is int customMs)
                return Math.Clamp(customMs, 1, 60_000);
            return baseMs;
        };
        _installedCooldownHook = next;
        CooldownHookProperty.SetValue(null, next);
    }

    void DetachCooldownHookLocked()
    {
        if (!IsCooldownHookAvailable || _installedCooldownHook is null) return;
        var current = (Func<string, int, int, int>?)CooldownHookProperty!.GetValue(null);
        if (ReferenceEquals(current, _installedCooldownHook))
            CooldownHookProperty.SetValue(null, _previousCooldownHook);
        _installedCooldownHook = null;
        _previousCooldownHook = null;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _state.GemsChanged -= Sync;
            _owner = null;
            _gemHook?.Dispose();
            _skillHook?.Dispose();
            _supportsHook?.Dispose();
            _gemHook = _skillHook = _supportsHook = null;
            DetachCooldownHookLocked();
        }
    }

    bool TryResolveOverride(IReadOnlyDictionary<string, GemOverride> entries, string effectId,
        out GemOverride ov, out string primaryId)
    {
        if (entries.TryGetValue(effectId, out ov!))
        {
            primaryId = effectId;
            return true;
        }
        if (_catalog.PrimaryEffectIdForSecondary(effectId) is { } pri && entries.TryGetValue(pri, out ov!))
        {
            primaryId = pri;
            return true;
        }
        ov = null!;
        primaryId = effectId;
        return false;
    }

    IReadOnlyList<GemSupports.Applied> OnSupports(Player player, Item host, IReadOnlyList<GemSupports.Applied> supports)
    {
        if (_suppressHooks || supports.Count == 0) return supports;
        var snap = _state.Current;
        if (!snap.HasAnyGemOverrides) return supports;

        List<GemSupports.Applied>? updated = null;
        for (int i = 0; i < supports.Count; i++)
        {
            var applied = supports[i];
            if (!TryResolveOverride(snap.GemsByEffectId, applied.Effect.Id, out var ov, out _) || ov.IsEmpty)
            {
                updated?.Add(applied);
                continue;
            }

            bool changeCost = ov.CostMultiplierPct is int cm && cm != applied.CostMultiplier;
            bool changeQual = applied.Gem.Quality > 0 && Math.Abs(ov.QualityEffectPct) > 1e-6;
            if (!changeCost && !changeQual)
            {
                updated?.Add(applied);
                continue;
            }

            if (updated is null)
            {
                updated = new List<GemSupports.Applied>(supports.Count);
                for (int j = 0; j < i; j++) updated.Add(supports[j]);
            }

            var nextApplied = changeCost ? applied with { CostMultiplier = ov.CostMultiplierPct!.Value } : applied;
            if (changeQual)
            {
                var qStats = _catalog.DirectQualityStatsFor(applied.Effect.Row);
                if (qStats.Count > 0)
                {
                    var dict = new Dictionary<uint, int>(nextApplied.Stats.Count + qStats.Count);
                    foreach (var (k, v) in nextApplied.Stats)
                        dict[k] = dict.GetValueOrDefault(k) + v;
                    ApplyQualityScale(qStats, applied.Gem.Quality, ov.QualityEffectPct, dict, ov.StatOverrides);
                    nextApplied = nextApplied with { Stats = [.. dict.Select(kv => (kv.Key, kv.Value))] };
                }
            }
            updated.Add(nextApplied);
        }

        return updated ?? supports;
    }

    void OnSkillStats(Player player, ushort skillId, int effectRow, int level, int quality, Item gem, Item host, Dictionary<uint, int> own)
    {
        if (_suppressHooks) return;
        var snap = _state.Current;
        if (!snap.HasAnyGemOverrides) return;
        if (Program.Skills.EffectId(effectRow) is not { } effectId) return;
        if (!TryResolveOverride(snap.GemsByEffectId, effectId, out var ov, out var primaryId) || ov.IsEmpty) return;

        var desc = _catalog.ByEffectId(primaryId);
        if (ov.BonusQuality != 0 && desc is { IsSupport: false })
            ApplyActiveQuality(effectRow, level, quality, ov, own);

        if (quality > 0 && Math.Abs(ov.QualityEffectPct) > 1e-6 && desc is { IsSupport: false })
        {
            int effectiveQuality = Math.Clamp(quality + ov.BonusQuality, 0, 200);
            ApplyQualityScale(_catalog.DirectQualityStatsFor(effectRow), effectiveQuality, ov.QualityEffectPct, own, ov.StatOverrides);
        }
    }

    internal static void ApplyQualityScale(IReadOnlyList<GemQualityStat> qualityStats, int quality, double qualityEffectPct,
        Dictionary<uint, int> target, Dictionary<string, int>? exact = null)
    {
        if (quality <= 0 || qualityStats.Count == 0 || Math.Abs(qualityEffectPct) <= 1e-6) return;
        double factor = Math.Max(0.0, (100.0 + qualityEffectPct) / 100.0);
        HashSet<uint>? exactKeys = null;
        if (exact is { Count: > 0 })
        {
            exactKeys = [];
            foreach (string rawKey in exact.Keys)
                if (ResolveStatKey(rawKey) is uint key) exactKeys.Add(key);
        }

        foreach (var q in qualityStats)
        {
            if (exactKeys is not null && exactKeys.Contains(q.StatKey)) continue;
            long baseVal = (long)q.Permille * quality / 1000L;
            long scaledVal = (long)Math.Truncate(q.Permille * (double)quality * factor / 1000.0);
            long delta = scaledVal - baseVal;
            if (delta != 0) AddStat(target, q.StatKey, delta);
        }
    }

    internal static void ApplyActiveQuality(int effectRow, int level, int quality, GemOverride ov, Dictionary<uint, int> stats)
    {
        int target = Math.Clamp(quality + ov.BonusQuality, 0, 200);
        if (target == quality || ov.BonusQuality == 0) return;
        var original = RunWithoutOverrides(() => Program.Skills.EffectStats(effectRow, level, quality));
        var modified = RunWithoutOverrides(() => Program.Skills.EffectStats(effectRow, level, target));
        ApplyStatDelta(original, modified, stats, ov.StatOverrides);
    }

    public static void ApplyToEffectStats(GemDescriptor? desc, int level, GemOverride ov, Dictionary<uint, int> stats)
    {
        bool isSupport = desc?.IsSupport ?? false;
        bool isAura = desc is not null && desc.Tags.Contains("Aura");
        bool isCurse = stats.ContainsKey(OwnAuraRestriction.Curse);

        // 1) Bonus level for active gems: apply per-level stat delta from SkillCatalog
        if (ov.BonusLevel != 0)
        {
            if (isSupport)
            {
                AddStat(stats, Stat.SupportedActiveSkillGemLevelPlus, ov.BonusLevel);
            }
            else if (desc is not null)
            {
                int targetLevel = Math.Clamp(level + ov.BonusLevel, 1, 40);
                if (targetLevel != level)
                {
                    var baseList = RunWithoutOverrides(() => Program.Skills.EffectStats(desc.EffectRow, level, 0));
                    var boostedList = RunWithoutOverrides(() => Program.Skills.EffectStats(desc.EffectRow, targetLevel, 0));
                    ApplyStatDelta(baseList, boostedList, stats);
                }
            }
        }

        // 2) Bonus quality for support gems (active gem bonus quality is applied in GameHooks.SkillStats where actual quality is known)
        if (ov.BonusQuality != 0 && isSupport)
            AddStat(stats, Stat.SupportedActiveSkillGemQualityPct, ov.BonusQuality);

        // 3) Support / Aura / Curse effect strength (%)
        if (Math.Abs(ov.EffectStrengthPct) > 1e-6)
        {
            int pct = (int)Math.Round(ov.EffectStrengthPct);
            if (isAura)
                AddStat(stats, Stat.AuraEffectPlusPct, pct);
            if (isCurse)
                AddStat(stats, Stat.CurseEffectPlusPct, pct);
            if (isSupport)
            {
                double factor = (100.0 + ov.EffectStrengthPct) / 100.0;
                foreach (uint key in stats.Keys.ToArray())
                {
                    if (NonScalableSupportStats.Contains(key)) continue;
                    int val = stats[key];
                    if (val == 0 || val == 1) continue; // skip boolean flags
                    stats[key] = (int)Math.Clamp(Math.Round(val * factor), int.MinValue, int.MaxValue);
                }
            }
        }

        // 4) General damage (%) + Damage per level (%)
        double totalDmgPct = ov.DamagePct + ov.DamagePerLevelPct * Math.Max(0, level - 1);
        if (Math.Abs(totalDmgPct) > 1e-6)
        {
            int rounded = (int)Math.Round(totalDmgPct);
            if (rounded != 0)
                AddStat(stats, Stat.ActiveSkillDamagePlusPctFinal, rounded);
        }

        // 5) Attack / Cast speed (%)
        if (Math.Abs(ov.SpeedPct) > 1e-6)
        {
            int rounded = (int)Math.Round(ov.SpeedPct);
            if (rounded != 0)
                AddStat(stats, Stat.AttackAndCastSpeedPlusPct, rounded);
        }

        // 6) Flat radius (+N) & AoE (%)
        if (ov.FlatRadius != 0)
            AddStat(stats, Stat.ActiveSkillBaseAreaOfEffectRadius, ov.FlatRadius);
        if (Math.Abs(ov.AoePct) > 1e-6)
        {
            int rounded = (int)Math.Round(ov.AoePct);
            if (rounded != 0)
                AddStat(stats, Stat.BaseSkillAreaOfEffectPlusPct, rounded);
        }

        // 7) Mana cost change (%): scales base mana cost on active gems, or applies base_mana_cost_-% on supports/general skills
        if (Math.Abs(ov.ManaCostPct) > 1e-6)
        {
            int rounded = (int)Math.Round(ov.ManaCostPct);
            if (rounded != 0)
            {
                if (!isSupport && (stats.ContainsKey(Stat.BaseManaCost) || stats.ContainsKey(Stat.ManaCost)))
                {
                    double factor = Math.Max(0.0, (100.0 + ov.ManaCostPct) / 100.0);
                    if (stats.TryGetValue(Stat.BaseManaCost, out int bmc))
                        stats[Stat.BaseManaCost] = (int)Math.Clamp(Math.Floor(bmc * factor), 0, int.MaxValue);
                    if (stats.TryGetValue(Stat.ManaCost, out int mc))
                        stats[Stat.ManaCost] = (int)Math.Clamp(Math.Floor(mc * factor), 0, int.MaxValue);
                }
                else
                {
                    // Positive base_mana_cost_-% = reduced mana cost; negative = increased mana cost.
                    AddStat(stats, Stat.BaseManaCostMinusPct, -rounded);
                }
            }
        }

        // 8) Cooldown recovery rate (%)
        if (Math.Abs(ov.CooldownSpeedPct) > 1e-6)
        {
            int rounded = (int)Math.Round(ov.CooldownSpeedPct);
            if (rounded != 0)
                AddStat(stats, Stat.BaseCooldownSpeedPlusPct, rounded);
        }

        // 9) Base spell cast time override (ms)
        if (ov.CastTimeMs is int castMs and > 0)
        {
            stats[Stat.BaseSpellCastTimeMsOverride] = castMs;
            stats[Stat.BaseSpellCastTimeMs] = castMs;
            stats[Stat.VirtualBaseSpellCastTimeMs] = castMs;
            stats[Stat.HundredTimesCastsPerSecond] = (int)Math.Round(100_000.0 / castMs);
        }

        // 10) Added base critical strike chance (%) -> permyriad
        if (Math.Abs(ov.BaseCritBonusPct) > 1e-6)
        {
            int permyriad = (int)Math.Round(ov.BaseCritBonusPct * 100.0);
            if (permyriad != 0)
                AddStat(stats, Stat.AdditionalBaseCriticalStrikeChance, permyriad);
        }

        // 11) Exact native stat overrides (take priority over coarse sliders)
        if (ov.StatOverrides is { Count: > 0 })
        {
            int stockCooldownCount = stats.GetValueOrDefault(Stat.BaseCooldownCount);
            bool hasExplicitCooldownCount = false;
            bool hasExplicitIgnore = false;
            bool hasExplicitAddedUses = false;

            foreach (var (rawKey, val) in ov.StatOverrides)
            {
                if (ResolveStatKey(rawKey) is uint statKey)
                {
                    if (statKey == Stat.BaseCooldownCount) hasExplicitCooldownCount = true;
                    else if (statKey == Stat.SkillIgnoresCooldown) hasExplicitIgnore = true;
                    else if (statKey == Stat.BaseAddedCooldownCount) hasExplicitAddedUses = true;
                    stats[statKey] = val;
                }
            }

            if (hasExplicitCooldownCount && stockCooldownCount > 0)
            {
                int overriddenUses = stats.GetValueOrDefault(Stat.BaseCooldownCount);
                if (overriddenUses <= 0)
                {
                    if (!hasExplicitIgnore)
                    {
                        stats[Stat.SkillIgnoresCooldown] = 1;
                        stats[Stat.VirtualSkillIgnoresCooldown] = 1;
                    }
                    stats[Stat.VirtualTotalCooldownCount] = 0;
                }
                else if (overriddenUses != stockCooldownCount)
                {
                    if (!hasExplicitAddedUses)
                        AddStat(stats, Stat.BaseAddedCooldownCount, overriddenUses - stockCooldownCount);
                    stats[Stat.VirtualTotalCooldownCount] = overriddenUses;
                }
            }
        }
    }

    internal static void ApplyStatDelta(IReadOnlyList<(uint, int)> before, IReadOnlyList<(uint, int)> after,
        Dictionary<uint, int> target, Dictionary<string, int>? exact = null)
    {
        var delta = new Dictionary<uint, long>(before.Count + after.Count);
        foreach (var (k, v) in before) delta[k] = -(long)v;
        foreach (var (k, v) in after) delta[k] = delta.GetValueOrDefault(k) + v;
        if (exact is { Count: > 0 })
            foreach (var id in exact.Keys)
                if (ResolveStatKey(id) is uint key) delta.Remove(key);
        foreach (var (k, d) in delta)
            if (d != 0) AddStat(target, k, d);
    }

    static void AddStat(Dictionary<uint, int> stats, uint key, long delta) =>
        stats[key] = (int)Math.Clamp(stats.GetValueOrDefault(key) + delta, int.MinValue, int.MaxValue);

    public static uint? ResolveStatKey(string nameOrId)
    {
        if (string.IsNullOrWhiteSpace(nameOrId)) return null;
        string s = nameOrId.Trim();
        if (s.StartsWith('#') && uint.TryParse(s.AsSpan(1), out uint num)) return num;
        if (uint.TryParse(s, out uint rawNum)) return rawNum;
        return Program.Stats.Key(s);
    }
}
