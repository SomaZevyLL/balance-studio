using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class GemBalanceHooks : IDisposable
{
    [ThreadStatic]
    static bool _suppressHooks;

    readonly object _gate = new();
    IDisposable? _gemHook;
    IDisposable? _skillHook;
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
            }
            else
            {
                _skillHook ??= GameHooks.SkillStats.Add(_owner, OnSkillStats);
                _gemHook = GameEvents.GemLevelStats.Add(_owner, (id, level, stats) =>
                {
                    if (_suppressHooks || !ReferenceEquals(entries, _state.Current.GemsByEffectId)
                        || !entries.TryGetValue(id, out var ov) || ov.IsEmpty) return;
                    ApplyToEffectStats(_catalog.ByEffectId(id), level, ov, stats);
                });
            }
            old?.Dispose();
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _state.GemsChanged -= Sync;
            _owner = null;
            _gemHook?.Dispose();
            _skillHook?.Dispose();
            _gemHook = _skillHook = null;
        }
    }

    void OnSkillStats(Player player, ushort skillId, int effectRow, int level, int quality, Item gem, Item host, Dictionary<uint, int> own)
    {
        if (_suppressHooks) return;
        var snap = _state.Current;
        if (!snap.HasAnyGemOverrides) return;
        if (Program.Skills.EffectId(effectRow) is not { } effectId) return;
        if (!snap.GemsByEffectId.TryGetValue(effectId, out var ov) || ov.IsEmpty) return;

        if (ov.BonusQuality != 0 && _catalog.ByEffectId(effectId) is { IsSupport: false })
            ApplyActiveQuality(effectRow, level, quality, ov, own);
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

        // 7) Exact native stat overrides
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
