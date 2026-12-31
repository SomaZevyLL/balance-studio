using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace BalanceStudio;

/// <summary>
/// Unified Monster & Boss difficulty engine:
/// - Global multipliers + extra elemental/chaos damage + map extra projectiles
/// - 7 monster & boss category profiles
/// - Area-level range rules (1..100, using exact SpawnedMonster.Level = real AreaLevel)
/// - Targeted per-boss overrides (all phases of multi-phase bosses + Normal vs Uber separation)
/// - Confirmed league-mechanic overrides (verified against LocalExile e7fd7541c)
/// - Pack density & extra modifiers + player penalties + Tab map overlay
/// </summary>
public sealed class MonsterDifficultyEngine : IDisposable
{
    public const string TempStatsKey = "bs_difficulty";
    const string SystemName = "bs-monster-balance";

    static readonly string[] LeagueBossMarkers =
    [
        "Metadata/Monsters/League",
        "Metadata/Monsters/Breach/",
        "Metadata/Monsters/BreachBoss",
        "Metadata/Monsters/LegionLeague/",
        "Metadata/Monsters/AbyssTwoLeague/",
        "Metadata/Monsters/ReligiousTemplar/AbyssLichBoss",
        "Metadata/Monsters/FaridunLeague/",
        "Metadata/Monsters/Labyrinth/",
        "LeagueBreach", "LeagueLegion", "LeagueHarvest", "LeagueDelirium",
        "LeagueBlight", "LeagueExpedition", "LeagueAbyss", "LeagueBeyond",
        "LeagueHarbinger", "LeagueRitual", "LeagueUltimatum", "LeagueSettlers",
        "LeagueKalguur", "LeagueSanctum", "LeagueDeepwater", "LeagueIncursion",
        "LeagueBestiary", "LeagueSyndicate", "LeagueBetrayal", "LeagueHeist",
        "LeagueAffliction", "LeagueSynthesis", "LeagueDelve", "Azmeri/VoodooKingBoss",
    ];

    static readonly string[] PinnacleFallbackMarkers =
    [
        "MavenBrainBoss", "MavenBoss/TheMaven",
        "AtlasBosses/TheShaper", "AtlasBosses/TheElder",
        "AtlasExiles/AtlasExile5",
        "AtlasInvaders/CleansingMonsters/CleansingBoss",
        "AtlasInvaders/ConsumeMonsters/ConsumeBoss",
        "AtlasInvaders/DoomMonsters/DoomBoss",
        "AtlasInvaders/BlackStarMonsters/BlackStarBoss",
        "AtlasMemory/AngerBoss", "AtlasMemory/BenevolenceBoss", "AtlasMemory/IgnoranceBoss",
        "LeagueSynthesis/SynthesisVenariusBoss",
        "Atziri/Atziri",
    ];

    static readonly HashSet<string> PinnacleBossAreas = new(StringComparer.OrdinalIgnoreCase)
    {
        "MapWorldsShapersRealm",
        "MapAtlasShapersRealm",
        "MapWorldsElderArena",
        "MapWorldsElderArenaUber",
        "AtlasExilesBoss5",
        "MavenBoss",
        "MapWorldsPrimordialBoss3",
        "MapWorldsPrimordialBoss4",
        "Synthesis_MapBoss",
        "MapWorldsMemoryBoss1",
        "MapWorldsMemoryBoss2",
        "MapWorldsMemoryBoss3",
    };

    internal readonly record struct ResolvedMonsterStats(
        double HpFactor,
        int DamagePlusPct,
        int AttackCastSpeedPct,
        int MoveSpeedPct,
        int AllEleResPct,
        int ChaosResPct,
        int CritChancePct,
        int CritMultiPct,
        int PhysAsExtraFirePct,
        int PhysAsExtraColdPct,
        int PhysAsExtraLightningPct,
        int PhysAsExtraChaosPct);

    sealed class AreaScanState
    {
        public int LastMonstersVersion = -1;
        public MonsterDifficultyConfig? LastConfig;
        public InstanceState? Instance;
        public bool Applied;
        public HashSet<string>? AreaBossVarieties;
        public bool IsUberArea;
        public DifficultyLeagueDetector.AreaLeagueCache LeagueCache = null!;
        public double LastDynamicLeagueCheckTime = -1;
        public bool HasLifeScaledMonsters;
    }

    internal sealed class MonsterAppliedState
    {
        public MonsterDifficultyConfig? Config;
        public ulong LeagueMask;
        public byte LastLevel;
        public double AppliedHpFactor = 1.0;
        public uint OriginalMax, AppliedMaxLife, LastMax, LastLife;
        public bool HasAppliedLife;
        public double HealthFraction;
        public int MovementPct;
        public bool HasTempStats;
    }

    readonly BalanceStudioState _state;
    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    readonly ConditionalWeakTable<GameArea, AreaScanState> _areaStates = new();
    readonly ConditionalWeakTable<SpawnedMonster, MonsterAppliedState> _monsterStates = new();
    readonly object _bossLookupLock = new();
    Dictionary<string, HashSet<string>>? _worldAreaBosses;
    Dictionary<ushort, int>? _worldAreaLevels;
    int _disposed;

    readonly Action<GameArea, uint, SpawnedMonster> _syncShield;

    public MonsterDifficultyEngine(BalanceStudioState state, SystemSettingsCoordinator settingsCoordinator, Action<string> log)
        : this(state, settingsCoordinator, log, SyncShield) { }

    internal MonsterDifficultyEngine(BalanceStudioState state, SystemSettingsCoordinator settingsCoordinator,
        Action<string> log, Action<GameArea, uint, SpawnedMonster> syncShield)
    {
        _syncShield = syncShield;
        _state = state;
        _settingsCoordinator = settingsCoordinator;
        _log = log;
    }

    internal bool IsRegistered { get; private set; }

    readonly List<IDisposable> _subs = [];

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        IsRegistered = true;
        _state.DifficultyChanged += SyncAll;
        _subs.Add(GameEvents.AreaStarted.Add(ownerId, OnAreaStarted));
        // AreaStarted is not replayed on mod reload. AreaTick rebinds its factory
        // for players that are already in a running instance.
        _subs.Add(GameEvents.AreaTick.Add(ownerId, player =>
        {
            if (player.Frames.Area is { } area && !_areaStates.TryGetValue(area, out _))
                area.Defer(a =>
                {
                    if (ReferenceEquals(player.Frames.Area, a) && !player.Closed) OnAreaStarted(a, player);
                });
            return null;
        }));
        _subs.Add(InstanceEvents.AreaStats.Add(ownerId, OnAreaStats));
        _subs.Add(InstanceEvents.AreaDisplayStats.Add(ownerId, OnAreaDisplayStats));
        _subs.Add(GameEvents.PlayerStatSources.Add(ownerId, new HookGuard("difficulty.PlayerStatSources", _log).Stats(OnPlayerStatSources)));
        SyncAll();
    }

    public void SyncAll()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Difficulty.Monsters;
        if (!cfg.Enabled)
        {
            _settingsCoordinator.ClearLayer("difficulty");
            return;
        }

        var d = cfg.Density;
        var overrides = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var multipliers = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        if (Math.Abs(d.PackDensityMultiplier - 1.0) > 1e-6)
            multipliers["monster_pack_density_multiplier"] = d.PackDensityMultiplier;
        if (Math.Abs(d.PackSizeMultiplier - 1.0) > 1e-6)
            multipliers["monster_pack_size_multiplier"] = d.PackSizeMultiplier;
        if (d.CampaignMagicPackChancePct is double cm)
            overrides["campaign_pack_magic_chance_pct"] = cm;
        if (d.CampaignRarePackChancePct is double cr)
            overrides["campaign_pack_rare_chance_pct"] = cr;
        if (d.MapMagicPackChancePct is double mm)
            overrides["map_pack_magic_chance_pct"] = mm;
        if (d.MapRarePackChancePct is double mr)
            overrides["map_pack_rare_chance_pct"] = mr;

        if (overrides.Count == 0 && multipliers.Count == 0)
            _settingsCoordinator.ClearLayer("difficulty");
        else
            _settingsCoordinator.SetLayer("difficulty", overrides, multipliers);
    }

    void OnAreaStarted(GameArea area, Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return;

        string areaId = player.Layout?.Id ?? "";
        ushort areaHash = player.Layout?.Hash ?? 0;
        Attach(area, player.Instance, GetAreaBossVarieties(areaId), IsUberAreaOrMap(player, areaId), areaId, areaHash, player.Layout);
    }

    internal void Attach(GameArea area, InstanceState? instance, HashSet<string>? bosses, bool uber,
        string areaId = "", ushort areaHash = 0, AreaLayout? layout = null)
    {
        lock (_areaStates)
        {
            if (Volatile.Read(ref _disposed) != 0 || _areaStates.TryGetValue(area, out _)) return;
            var scan = new AreaScanState
            {
                Instance = instance,
                AreaBossVarieties = bosses,
                IsUberArea = uber,
                LeagueCache = new DifficultyLeagueDetector.AreaLeagueCache(areaId, areaHash, instance, layout),
            };
            _areaStates.Add(area, scan);
            var guard = new HookGuard("difficulty.AreaPhase.Stats", _log);
            area.Systems.Add(SystemName, AreaPhase.Stats, guard.Wrap<GameArea>(a => TickAreaMonsters(a, scan)), order: 15, source: this);
        }
    }

    static void AggregateLeagueFactor(ref double maxBuff, ref double minNerf, double factor)
    {
        if (factor > maxBuff) maxBuff = factor;
        if (factor < minNerf) minNerf = factor;
    }

    static int PickStrongestByAbs(int current, int candidate)
    {
        int absCand = Math.Abs(candidate);
        int absCurr = Math.Abs(current);
        if (absCand > absCurr) return candidate;
        if (absCand == absCurr && candidate > current) return candidate;
        return current;
    }

    internal static ResolvedMonsterStats ComputeEffectiveStats(
        MonsterDifficultyConfig cfg,
        string category,
        int areaLevel,
        BossDifficultyOverride? bossOv,
        ulong leagueMask)
    {
        bool replaceCat = bossOv is { IsReplaceCategory: true };
        var profile = replaceCat ? new MonsterCategoryProfile() : cfg.ProfileFor(category);
        var lvlRule = cfg.AreaLevelRuleFor(areaLevel);

        double leagueHpMaxBuff = 1.0, leagueHpMinNerf = 1.0;
        double leagueDmgMaxBuff = 1.0, leagueDmgMinNerf = 1.0;
        int leagueSpd = 0, leagueEleRes = 0, leagueChaosRes = 0, leagueCritC = 0, leagueCritM = 0;
        if (leagueMask != 0 && cfg.LeagueMechanics is { Count: > 0 } leagues)
        {
            var metas = DifficultyLeagueDetector.Mechanics;
            for (int i = 0; i < metas.Length; i++)
            {
                if ((leagueMask & (1UL << metas[i].BitIndex)) == 0) continue;
                if (!leagues.TryGetValue(metas[i].Key, out var lp) || lp is null || lp.IsDefault) continue;
                AggregateLeagueFactor(ref leagueHpMaxBuff, ref leagueHpMinNerf, lp.HpPct / 100.0);
                AggregateLeagueFactor(ref leagueDmgMaxBuff, ref leagueDmgMinNerf, lp.DamagePct / 100.0);
                leagueSpd = PickStrongestByAbs(leagueSpd, lp.SpeedPct);
                leagueEleRes = PickStrongestByAbs(leagueEleRes, lp.AllEleResPct);
                leagueChaosRes = PickStrongestByAbs(leagueChaosRes, lp.ChaosResPct);
                leagueCritC = PickStrongestByAbs(leagueCritC, lp.CritChancePct);
                leagueCritM = PickStrongestByAbs(leagueCritM, lp.CritMultiPct);
            }
        }
        double leagueHp = leagueHpMaxBuff * leagueHpMinNerf;
        double leagueDmg = leagueDmgMaxBuff * leagueDmgMinNerf;

        double bossHp = bossOv is not null ? bossOv.HpPct / 100.0 : 1.0;
        double bossDmg = bossOv is not null ? bossOv.DamagePct / 100.0 : 1.0;

        // Unified multiplicative HP & Damage: Global * (Category or replaced by Boss) * AreaLevel * agg(Leagues) * Boss
        double targetHpFactor = cfg.GlobalHpMultiplier
            * (profile.HpPct / 100.0)
            * (lvlRule is not null ? lvlRule.HpPct / 100.0 : 1.0)
            * leagueHp
            * bossHp;
        targetHpFactor = Math.Clamp(double.IsFinite(targetHpFactor) ? targetHpFactor : 1.0, 0.1, 50.0);

        double dmgFactor = cfg.GlobalDamageMultiplier
            * (profile.DamagePct / 100.0)
            * (lvlRule is not null ? lvlRule.DamagePct / 100.0 : 1.0)
            * leagueDmg
            * bossDmg;
        dmgFactor = Math.Clamp(double.IsFinite(dmgFactor) ? dmgFactor : 1.0, 0.1, 50.0);
        int damagePlusPct = (int)Math.Round((dmgFactor - 1.0) * 100.0);

        int atkCastSpeedPct = Math.Clamp(
            cfg.GlobalSpeedPct + profile.AttackCastSpeedPct + (lvlRule?.SpeedPct ?? 0) + leagueSpd + (bossOv?.AttackCastSpeedPct ?? 0),
            -80, 300);
        int moveSpeedPct = Math.Clamp(
            cfg.GlobalSpeedPct + profile.MoveSpeedPct + (lvlRule?.SpeedPct ?? 0) + leagueSpd + (bossOv?.MoveSpeedPct ?? 0),
            -80, 300);
        int allEleResPct = Math.Clamp(
            profile.AllEleResPct + (lvlRule?.AllEleResPct ?? 0) + leagueEleRes + (bossOv?.AllEleResPct ?? 0),
            -150, 90);
        int chaosResPct = Math.Clamp(
            profile.ChaosResPct + (lvlRule?.ChaosResPct ?? 0) + leagueChaosRes + (bossOv?.ChaosResPct ?? 0),
            -150, 90);
        int critChancePct = Math.Clamp(
            cfg.GlobalCritChancePct + profile.CritChancePct + (lvlRule?.CritChancePct ?? 0) + leagueCritC + (bossOv?.CritChancePct ?? 0),
            0, 1000);
        int critMultiPct = Math.Clamp(
            cfg.GlobalCritMultiPct + profile.CritMultiPct + (lvlRule?.CritMultiPct ?? 0) + leagueCritM + (bossOv?.CritMultiPct ?? 0),
            0, 500);

        int extraFire = Math.Clamp(cfg.PhysAsExtraFirePct + (bossOv?.PhysAsExtraFirePct ?? 0), 0, 250);
        int extraCold = Math.Clamp(cfg.PhysAsExtraColdPct + (bossOv?.PhysAsExtraColdPct ?? 0), 0, 250);
        int extraLight = Math.Clamp(cfg.PhysAsExtraLightningPct + (bossOv?.PhysAsExtraLightningPct ?? 0), 0, 250);
        int extraChaos = Math.Clamp(cfg.PhysAsExtraChaosPct + (bossOv?.PhysAsExtraChaosPct ?? 0), 0, 200);

        return new ResolvedMonsterStats(
            targetHpFactor, damagePlusPct, atkCastSpeedPct, moveSpeedPct,
            allEleResPct, chaosResPct, critChancePct, critMultiPct,
            extraFire, extraCold, extraLight, extraChaos);
    }

    void TickAreaMonsters(GameArea area, AreaScanState scan)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Difficulty.Monsters;
        int monstersVer = area.MonstersVersion;
        bool active = cfg.AnyActive;
        var instance = scan.Instance;

        ulong activeLeagueMask = active ? DifficultyLeagueDetector.ActiveMaskOf(cfg) : 0;
        bool csChanged = activeLeagueMask != 0 && scan.LeagueCache.RefreshContentState(instance, activeLeagueMask);
        bool dynamicDue = activeLeagueMask != 0
            && DifficultyLeagueDetector.NeedsDynamicCheck(activeLeagueMask)
            && (scan.LastDynamicLeagueCheckTime < 0 || area.Time - scan.LastDynamicLeagueCheckTime >= 0.25 || area.Time < scan.LastDynamicLeagueCheckTime);

        if (scan.LastMonstersVersion == monstersVer && ReferenceEquals(scan.LastConfig, cfg) && !csChanged && !dynamicDue)
        {
            if (active && scan.HasLifeScaledMonsters)
                ReapplyDriftedMaxLife(area, instance);
            return;
        }

        scan.LastMonstersVersion = monstersVer;
        scan.LastConfig = cfg;
        if (dynamicDue) scan.LastDynamicLeagueCheckTime = area.Time;
        if (!active && !scan.Applied) return;
        scan.Applied = active;
        bool anyLifeScaled = false;

        foreach (var (id, m) in area.Monsters)
        {
            if (m.Dead || m.Life == 0 || !m.OriginallyHostile || m.AlliedMinion || m.AlliedFighter || m.IsAlliedCompanion)
                continue;

            if (!active)
            {
                RevertMonster(area, instance, id, m);
                continue;
            }

            ulong leagueMask = activeLeagueMask != 0
                ? DifficultyLeagueDetector.EvaluateMask(area, instance, scan.LeagueCache, id, m, activeLeagueMask)
                : 0;

            var applied = _monsterStates.GetValue(m, static _ => new MonsterAppliedState());
            bool lifeDrifted = applied.HasAppliedLife && m.MaxLife != applied.AppliedMaxLife;
            if (ReferenceEquals(applied.Config, cfg) && applied.LeagueMask == leagueMask && applied.LastLevel == m.Level && !lifeDrifted)
            {
                if (Math.Abs(applied.AppliedHpFactor - 1.0) > 1e-6) anyLifeScaled = true;
                continue;
            }

            bool isUber = IsUberMonster(m, scan);
            string category = ClassifyMonster(m, scan, isUber);
            var bossOv = ResolveBossOverride(cfg, m, isUber);
            int areaLevel = Math.Clamp((int)m.Level, 1, 100);
            var resolved = ComputeEffectiveStats(cfg, category, areaLevel, bossOv, leagueMask);

            int beforeMovePct = m.Effects.MovementPct;
            var tempStats = new Dictionary<uint, int>();
            if (resolved.DamagePlusPct != 0) tempStats[Stat.DamagePlusPct] = resolved.DamagePlusPct;
            if (resolved.AttackCastSpeedPct != 0) tempStats[Stat.AttackAndCastSpeedPlusPct] = resolved.AttackCastSpeedPct;
            // MonsterModEffects.MovementPct reads BaseMovementVelocityPlusPct.
            // The game combines it with slow, freeze and other temporary modifiers.
            if (resolved.MoveSpeedPct != 0) tempStats[Stat.BaseMovementVelocityPlusPct] = resolved.MoveSpeedPct;
            if (resolved.AllEleResPct != 0) tempStats[Stat.BaseResistAllElementsPct] = resolved.AllEleResPct;
            if (resolved.ChaosResPct != 0) tempStats[Stat.BaseChaosDamageResistancePct] = resolved.ChaosResPct;
            if (resolved.CritChancePct != 0) tempStats[Stat.CriticalStrikeChancePlusPct] = resolved.CritChancePct;
            if (resolved.CritMultiPct != 0) tempStats[Stat.BaseCriticalStrikeMultiplierPlus] = resolved.CritMultiPct;
            if (resolved.PhysAsExtraFirePct != 0) tempStats[Stat.PhysicalDamagePctToAddAsFire] = resolved.PhysAsExtraFirePct;
            if (resolved.PhysAsExtraColdPct != 0) tempStats[Stat.PhysicalDamagePctToAddAsCold] = resolved.PhysAsExtraColdPct;
            if (resolved.PhysAsExtraLightningPct != 0) tempStats[Stat.PhysicalDamagePctToAddAsLightning] = resolved.PhysAsExtraLightningPct;
            if (resolved.PhysAsExtraChaosPct != 0) tempStats[Stat.PhysicalDamagePctToAddAsChaos] = resolved.PhysAsExtraChaosPct;

            if (tempStats.Count > 0)
            {
                m.SetTemporaryStats(TempStatsKey, tempStats);
                applied.HasTempStats = true;
            }
            else if (applied.HasTempStats)
            {
                m.RemoveTemporaryStats(TempStatsKey);
                applied.HasTempStats = false;
            }

            SyncMonster(area, instance, id, m, applied, resolved.HpFactor, resolved.MoveSpeedPct, beforeMovePct);
            if (Math.Abs(applied.AppliedHpFactor - 1.0) > 1e-6) anyLifeScaled = true;
            applied.Config = cfg;
            applied.LeagueMask = leagueMask;
            applied.LastLevel = m.Level;
        }
        scan.HasLifeScaledMonsters = active && anyLifeScaled;
    }

    void ReapplyDriftedMaxLife(GameArea area, InstanceState? instance)
    {
        foreach (var (id, m) in area.Monsters)
        {
            if (m.Dead || m.Life == 0) continue;
            if (!_monsterStates.TryGetValue(m, out var applied) || !applied.HasAppliedLife) continue;
            if (m.MaxLife == applied.AppliedMaxLife) continue;
            if (Math.Abs(applied.AppliedHpFactor - 1.0) <= 1e-6)
            {
                applied.OriginalMax = applied.AppliedMaxLife = applied.LastMax = Math.Max(1u, m.MaxLife);
                applied.LastLife = m.Life;
                continue;
            }
            ScaleLife(m, applied, applied.AppliedHpFactor);
            area.Life.Set(id, AreaLife.LifePool, m.Life);
            area.Stats.Set(id, Stat.MaximumLife, (int)Math.Min(int.MaxValue, m.MaxLife));
            _syncShield(area, id, m);
            SyncMonsterOriginLocked(instance, id, m);
        }
    }

    static BossDifficultyOverride? ResolveBossOverride(MonsterDifficultyConfig cfg, SpawnedMonster m, bool isUber)
    {
        if (cfg.BossOverrides is null || cfg.BossOverrides.Count == 0) return null;
        string vid = m.Variety?.Id ?? "";
        if (vid.Length == 0) return null;

        if (DifficultyBossCatalog.Shared.Resolve(vid, isUber) is { } entry
            && cfg.BossOverrides.TryGetValue(entry.Key, out var byCanonical)
            && byCanonical is not null && !byCanonical.IsDefault)
        {
            return byCanonical;
        }

        if (cfg.BossOverrides.TryGetValue("mv:" + vid, out var byMv) && byMv is not null && !byMv.IsDefault)
            return byMv;

        if (cfg.BossOverrides.TryGetValue(vid, out var byRaw) && byRaw is not null && !byRaw.IsDefault)
            return byRaw;

        return null;
    }

    void RevertMonster(GameArea area, InstanceState? instance, uint id, SpawnedMonster m)
    {
        if (!_monsterStates.TryGetValue(m, out var applied)) return;
        int beforeMovePct = m.Effects.MovementPct;
        if (applied.HasTempStats) m.RemoveTemporaryStats(TempStatsKey);
        if (!m.Dead && m.Life > 0) SyncMonster(area, instance, id, m, applied, 1, 0, beforeMovePct);
        _monsterStates.Remove(m);
    }

    internal static void ScaleLife(SpawnedMonster m, MonsterAppliedState applied, double factor)
    {
        // Track the exact MaxLife we wrote (AppliedMaxLife). If core (e.g. UnionOfSouls) overwrote MaxLife
        // externally with a new unscaled maximum, treat m.MaxLife directly as the fresh unscaled base
        // rather than dividing by AppliedHpFactor (which would push HP below vanilla).
        uint before = Math.Max(1, m.MaxLife);
        if (!applied.HasAppliedLife || before != applied.AppliedMaxLife)
            applied.OriginalMax = before;
        if (!applied.HasAppliedLife || before != applied.AppliedMaxLife || m.Life != applied.LastLife)
            applied.HealthFraction = (double)m.Life / before;
        uint max = factor == 1 ? applied.OriginalMax
            : (uint)Math.Clamp(Math.Round(applied.OriginalMax * factor), 1, int.MaxValue);
        applied.AppliedHpFactor = factor;
        applied.AppliedMaxLife = applied.LastMax = m.MaxLife = max;
        applied.LastLife = m.Life = (uint)Math.Clamp(Math.Round(applied.HealthFraction * max), 1, max);
        applied.HasAppliedLife = true;
    }

    static void SyncShield(GameArea area, uint id, SpawnedMonster m)
    {
        long baseLife = m.Variety is { } variety
            ? Game.Monsters.BaseLife(variety, m.Level) ?? (long)m.MaxLife : m.MaxLife;
        uint maxEs = Game.ComputeMonsterMaxEnergyShield(m.Variety, m.Level, baseLife, m.MaxLife, m.Effects);
        Game.SyncMonsterMaxEnergyShieldLocked(area, id, m, maxEs);
    }

    void SyncMonster(GameArea area, InstanceState? instance, uint id, SpawnedMonster m,
        MonsterAppliedState applied, double hpFactor, int movementPct, int beforeMovePct)
    {
        bool hp = Math.Abs(hpFactor - applied.AppliedHpFactor) > 1e-6
            || (applied.HasAppliedLife && m.MaxLife != applied.AppliedMaxLife);
        bool speed = movementPct != applied.MovementPct;
        if (hp)
        {
            ScaleLife(m, applied, hpFactor);
            area.Life.Set(id, AreaLife.LifePool, m.Life);
            area.Stats.Set(id, Stat.MaximumLife, (int)Math.Min(int.MaxValue, m.MaxLife));
            _syncShield(area, id, m);
        }
        if (speed)
        {
            applied.MovementPct = movementPct;
            m.AfterStatsRebuild((rebuiltBefore, after) =>
            {
                if (m.Dead || m.Life == 0 || !ReferenceEquals(area.Monsters.GetValueOrDefault(id), m)) return;
                int prevPct = m.StatsByFrame ? rebuiltBefore.MovementPct : beforeMovePct;
                if (after.MovementPct != prevPct && m.Walk is not null && m.Walk.Speed > 0 && double.IsFinite(m.Walk.Speed))
                {
                    double nextSpeed = m.Walk.Speed
                        * Math.Max(1.0, 100.0 + after.MovementPct)
                        / Math.Max(1.0, 100.0 + prevPct);
                    if (nextSpeed > 0 && double.IsFinite(nextSpeed))
                        m.Walk.SetSpeed(nextSpeed, area.Time);
                }
                area.Stats.Set(id, Stat.MovementVelocityPlusPct, after.MovementPct);
                SyncMonsterOriginLocked(instance, id, m);
            });
        }
        else if (hp) SyncMonsterOriginLocked(instance, id, m);
    }

    static void SyncMonsterOriginLocked(InstanceState? instance, uint id, SpawnedMonster m)
    {
        if (instance is null) return;
        if (!instance.World.MonsterOrigins.TryGetValue(id, out var origin)) return;

        var updates = new List<(uint Key, int Value)>(3)
        {
            (Stat.MaximumLife, (int)Math.Min(int.MaxValue, m.MaxLife)),
            (Stat.MovementVelocityPlusPct, m.Effects.MovementPct),
        };
        var keys = new HashSet<uint> { Stat.MaximumLife, Stat.MovementVelocityPlusPct };
        var (_, maxEs) = Game.MonsterEnergyShieldOf(m);
        if (maxEs > 0 || (origin.Object.Stats?.Any(s => s.Key == Stat.MaximumEnergyShield) == true))
        {
            updates.Add((Stat.MaximumEnergyShield, (int)Math.Min(int.MaxValue, maxEs)));
            keys.Add(Stat.MaximumEnergyShield);
        }

        instance.World.MonsterOrigins[id] = origin with
        {
            Object = origin.Object with
            {
                Stats = [.. (origin.Object.Stats ?? []).Where(s => !keys.Contains(s.Key)), .. updates],
            },
        };
    }

    static bool IsPinnacleVariety(SpawnedMonster m, string varietyId) =>
        BossMods.Has(m.Variety, BossMods.PinnacleAtlasBoss)
        || MatchesAny(varietyId, PinnacleFallbackMarkers);

    static bool IsUberMonster(SpawnedMonster m, AreaScanState scan)
    {
        string vid = m.Variety?.Id ?? "";
        if (vid.EndsWith("UBER", StringComparison.OrdinalIgnoreCase)
            || vid.Contains("UBERGAUNTLET", StringComparison.OrdinalIgnoreCase)
            || vid.Contains("GAUNTLETUBER", StringComparison.OrdinalIgnoreCase)
            || vid.Equals("Metadata/Monsters/Atziri/Atziri2", StringComparison.OrdinalIgnoreCase)
            || vid.Equals("Metadata/Monsters/Atziri/AtziriMirror2", StringComparison.OrdinalIgnoreCase))
            return true;
        if (scan.IsUberArea) return true;
        return IsPinnacleVariety(m, vid) && m.Level >= 85;
    }

    static string ClassifyMonster(SpawnedMonster m, AreaScanState scan, bool isUber)
    {
        string varietyId = m.Variety?.Id ?? "";

        // 6) Uber Boss & 5) Pinnacle Boss
        if (IsPinnacleVariety(m, varietyId))
            return isUber ? "uber_boss" : "pinnacle_boss";

        // 7) League Boss (Unique with league boss variety markers, excluding T17 *MapBoss)
        if (m.Rarity == MonsterRarity.Unique
            && !varietyId.EndsWith("MapBoss", StringComparison.OrdinalIgnoreCase)
            && !varietyId.EndsWith("Map", StringComparison.OrdinalIgnoreCase)
            && MatchesAny(varietyId, LeagueBossMarkers))
            return "league_boss";

        // 4) Map Boss / Act Boss / Guardian & League Boss fallback via verified Boss Catalog
        if (m.Rarity == MonsterRarity.Unique)
        {
            var catEntry = DifficultyBossCatalog.Shared.Resolve(varietyId, isUber);
            if (catEntry is not null)
            {
                if (catEntry.Category == "pinnacle")
                    return (isUber || catEntry.IsUber) ? "uber_boss" : "pinnacle_boss";
                if (catEntry.Category == "league")
                    return "league_boss";
                return "map_boss";
            }

            bool isAreaBoss = m.BossBarShown || m.Variety?.BossHealthBar == true
                || (m.ObjectId != 0 && scan.Instance?.HasState($"destructivePlay.boss.{m.ObjectId}") == true)
                || (scan.AreaBossVarieties is not null && scan.AreaBossVarieties.Contains(varietyId))
                || BossMods.IsActBoss(m.Variety)
                || BossMods.IsQuestBoss(m.Variety)
                || BossKits.IsAtlasGuardianOrConqueror(m.Variety);

            if (isAreaBoss)
                return "map_boss";
            return "rare";
        }

        // 3) Rare, 2) Magic, 1) Normal
        return m.Rarity switch
        {
            MonsterRarity.Rare => "rare",
            MonsterRarity.Magic => "magic",
            _ => "normal",
        };
    }

    static bool MatchesAny(string text, string[] markers)
    {
        if (string.IsNullOrEmpty(text)) return false;
        for (int i = 0; i < markers.Length; i++)
            if (text.Contains(markers[i], StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    /// <summary>
    /// Exact Uber Pinnacle encounter check:
    /// - MapAtziri2 (Lv 80) and *_Uber Incarnation arenas
    /// - Uber Fragment ItemRow (4179..4185, 5354..5356)
    /// - UberBossKeyImplicit stat (MapMonsterDamageTakenPlusPctFinalFromAtlasKeystone &lt; 0)
    /// - Known Pinnacle boss arena opened at Area.Level &gt;= 85 (never regular L85+ maps like T17 +1 level)
    /// Note: MapWorldsElderArenaUber at Lv 84 without UberBossKeyImplicit is Normal Uber Elder, NOT Uber Uber Elder.
    /// </summary>
    static bool IsUberAreaOrMap(Player player, string areaId) =>
        IsUberAreaOrMap(areaId, Game.MapRunOf(player), player.Instance?.KeptAreaStats);

    internal static bool IsUberAreaOrMap(string areaId, MapDevice.Run? mapRun, IReadOnlyDictionary<uint, int>? keptAreaStats)
    {
        if (areaId.Equals("MapAtziri2", StringComparison.OrdinalIgnoreCase)
            || areaId.EndsWith("_Uber", StringComparison.OrdinalIgnoreCase))
            return true;

        if (mapRun is not null)
        {
            if (mapRun.ItemRow is (>= 4179 and <= 4185) or (>= 5354 and <= 5356)) return true;
            if (mapRun.Mods.Get(Stat.MapMonsterDamageTakenPlusPctFinalFromAtlasKeystone) < 0) return true;
            if (mapRun.Area.Level >= 85 && PinnacleBossAreas.Contains(areaId)) return true;
        }

        if (keptAreaStats is { Count: > 0 }
            && keptAreaStats.GetValueOrDefault(Stat.MapMonsterDamageTakenPlusPctFinalFromAtlasKeystone) < 0)
            return true;

        return false;
    }

    int GetAreaLevelByHash(ushort areaHash)
    {
        if (areaHash == 0) return 0;
        var map = EnsureWorldAreaLevels();
        return map.TryGetValue(areaHash, out int lvl) ? lvl : 0;
    }

    Dictionary<ushort, int> EnsureWorldAreaLevels()
    {
        if (_worldAreaLevels is { } cached) return cached;
        lock (_bossLookupLock)
        {
            if (_worldAreaLevels is not null) return _worldAreaLevels;
            var result = new Dictionary<ushort, int>();
            try
            {
                if (ClientTables.Has("WorldAreas"))
                {
                    foreach (var row in ClientTables.Table("WorldAreas"))
                    {
                        int h = row.Int("HASH16");
                        int lvl = row.Int("AreaLevel");
                        if (h is > 0 and <= ushort.MaxValue && lvl > 0)
                            result[(ushort)h] = Math.Clamp(lvl, 1, 100);
                    }
                }
            }
            catch (Exception ex)
            {
                _log($"[difficulty] WorldAreas level lookup skipped: {ex.Message}");
            }
            _worldAreaLevels = result;
            return result;
        }
    }

    HashSet<string>? GetAreaBossVarieties(string areaId)
    {
        if (string.IsNullOrEmpty(areaId)) return null;
        var map = EnsureWorldAreaBosses();
        return map.TryGetValue(areaId, out var set) ? set : null;
    }

    Dictionary<string, HashSet<string>> EnsureWorldAreaBosses()
    {
        if (_worldAreaBosses is { } cached) return cached;
        lock (_bossLookupLock)
        {
            if (_worldAreaBosses is not null) return _worldAreaBosses;
            var result = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (ClientTables.Has("WorldAreas") && ClientTables.Has("MonsterVarieties"))
                {
                    var varieties = ClientTables.Table("MonsterVarieties");
                    int vCount = varieties.Count;
                    var vIds = new string[vCount];
                    for (int i = 0; i < vCount; i++)
                        vIds[i] = varieties[i].TextOrNull("Id") ?? "";

                    foreach (var row in ClientTables.Table("WorldAreas"))
                    {
                        string areaId = row.TextOrNull("Id") ?? "";
                        if (areaId.Length == 0) continue;
                        var bossKeys = row.Ints("Bosses_MonsterVarietiesKeys");
                        if (bossKeys.Length == 0) continue;
                        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (int k in bossKeys)
                        {
                            if ((uint)k < (uint)vCount && vIds[k].Length > 0)
                                set.Add(vIds[k]);
                        }
                        if (set.Count > 0)
                            result[areaId] = set;
                    }
                }
            }
            catch (Exception ex)
            {
                _log($"[difficulty] WorldAreas boss lookup skipped: {ex.Message}");
            }
            _worldAreaBosses = result;
            return result;
        }
    }

    /// <summary>
    /// Map-only AreaStats: extra magic/rare monster modifiers, map pack size, extra packs,
    /// and extra monster projectiles (maps only).
    /// NEVER duplicates monster HP/damage/speed/extra-ele here (those use SetTemporaryStats).
    /// </summary>
    internal IReadOnlyDictionary<uint, int>? OnAreaStats(AreaStatsRequest request)
    {
        if (Volatile.Read(ref _disposed) != 0) return null;
        if (request.Map is null) return null;

        var cfg = _state.Current.Difficulty.Monsters;
        if (!cfg.Enabled) return null;

        var d = cfg.Density;
        Dictionary<uint, int>? stats = null;
        void Add(uint id, int val)
        {
            if (val == 0) return;
            stats ??= new Dictionary<uint, int>();
            stats[id] = stats.GetValueOrDefault(id) + val;
        }

        Add(Stat.MapMagicMonsterNumAdditionalModifiers, d.MapMagicExtraMods);
        Add(Stat.MapRareMonsterNumAdditionalModifiers, d.MapRareExtraMods);
        Add(Stat.MapPackSizePlusPct, d.MapPackSizePlusPct);
        Add(Stat.MapContainsXAdditionalNormalPacks, d.MapExtraNormalPacks);
        Add(Stat.MapContainsXAdditionalMagicPacks, d.MapExtraMagicPacks);
        Add(Stat.MapContainsXAdditionalRarePacks, d.MapExtraRarePacks);

        if (cfg.MapExtraProjectiles > 0)
            Add(Stat.MapMonstersAdditionalNumberOfProjecitles, cfg.MapExtraProjectiles);

        return stats;
    }

    /// <summary>
    /// Display-only Tab map overlay stats for active unified difficulty rules (strictly visual, no combat math).
    /// </summary>
    internal IReadOnlyDictionary<uint, int>? OnAreaDisplayStats(AreaStatsRequest request)
    {
        if (Volatile.Read(ref _disposed) != 0) return null;
        var cfg = _state.Current.Difficulty.Monsters;
        if (!cfg.AnyActive || !cfg.ShowInMapOverlay) return null;

        var display = new Dictionary<uint, int>();
        int areaLevel = request.Map is { } mapRun
            ? Math.Clamp(mapRun.Area.Level, 1, 100)
            : GetAreaLevelByHash(request.Area);
        var lvlRule = areaLevel > 0 ? cfg.AreaLevelRuleFor(areaLevel) : null;

        double effHpFactor = Math.Clamp(cfg.GlobalHpMultiplier * (lvlRule is not null ? lvlRule.HpPct / 100.0 : 1.0), 0.1, 50.0);
        double effDmgFactor = Math.Clamp(cfg.GlobalDamageMultiplier * (lvlRule is not null ? lvlRule.DamagePct / 100.0 : 1.0), 0.1, 50.0);
        int hpPct = (int)Math.Round((effHpFactor - 1.0) * 100.0);
        int dmgPct = (int)Math.Round((effDmgFactor - 1.0) * 100.0);
        int speedPct = Math.Clamp(cfg.GlobalSpeedPct + (lvlRule?.SpeedPct ?? 0), -80, 300);
        int critChancePct = Math.Clamp(cfg.GlobalCritChancePct + (lvlRule?.CritChancePct ?? 0), 0, 1000);
        int critMultiPct = Math.Clamp(cfg.GlobalCritMultiPct + (lvlRule?.CritMultiPct ?? 0), 0, 500);

        if (hpPct != 0)
            display[Stat.MapMonstersLifePlusPct] = hpPct;
        if (dmgPct != 0)
            display[Stat.MapMonstersDamagePlusPct] = dmgPct;
        if (speedPct != 0)
            display[Stat.MapMonsterAttackCastAndMovementSpeedPlusPct] = speedPct;
        if (critChancePct > 0)
            display[Stat.MapMonstersCriticalStrikeChancePlusPct] = critChancePct;
        if (critMultiPct > 0)
            display[Stat.MapMonstersCriticalStrikeMultiplierPlus] = critMultiPct;
        if (cfg.PhysAsExtraFirePct > 0)
            display[Stat.MapMonstersPctPhysicalDamageToAddAsFire] = cfg.PhysAsExtraFirePct;
        if (cfg.PhysAsExtraColdPct > 0)
            display[Stat.MapMonstersPctPhysicalDamageToAddAsCold] = cfg.PhysAsExtraColdPct;
        if (cfg.PhysAsExtraLightningPct > 0)
            display[Stat.MapMonstersPctPhysicalDamageToAddAsLightning] = cfg.PhysAsExtraLightningPct;
        if (cfg.PhysAsExtraChaosPct > 0)
            display[Stat.MapMonstersPctPhysicalDamageToAddAsChaos] = cfg.PhysAsExtraChaosPct;
        if (request.Map is not null && cfg.MapExtraProjectiles > 0)
            display[Stat.MapMonstersAdditionalNumberOfProjecitles] = cfg.MapExtraProjectiles;
        if (cfg.PlayerPenalties.RecoveryRateMinusPct > 0)
            display[Stat.MapPlayerLifeAndEsRecoverySpeedPlusPctFinal] = -cfg.PlayerPenalties.RecoveryRateMinusPct;
        if (cfg.PlayerPenalties.AllEleResPenaltyPct > 0
            && cfg.PlayerPenalties.AllEleResPenaltyPct == cfg.PlayerPenalties.ChaosResPenaltyPct)
            display[Stat.MapPlayersResistAllPct] = -cfg.PlayerPenalties.AllEleResPenaltyPct;

        return display.Count > 0 ? display : null;
    }

    /// <summary>
    /// Unified player difficulty penalties (synced with C character sheet via PlayerStatSources).
    /// </summary>
    internal Dictionary<uint, int> OnPlayerStatSources(Player player, Dictionary<uint, int> sources)
    {
        if (Volatile.Read(ref _disposed) != 0) return sources;
        var cfg = _state.Current.Difficulty.Monsters;
        if (!cfg.Enabled) return sources;
        var pp = cfg.PlayerPenalties;
        if (pp is null || pp.IsDefault) return sources;

        if (pp.AllEleResPenaltyPct > 0)
            sources[Stat.BaseResistAllElementsPct] = sources.GetValueOrDefault(Stat.BaseResistAllElementsPct) - pp.AllEleResPenaltyPct;
        if (pp.ChaosResPenaltyPct > 0)
            sources[Stat.BaseChaosDamageResistancePct] = sources.GetValueOrDefault(Stat.BaseChaosDamageResistancePct) - pp.ChaosResPenaltyPct;
        if (pp.DamageTakenPlusPct > 0)
            sources[Stat.BaseDamageTakenPlusPct] = sources.GetValueOrDefault(Stat.BaseDamageTakenPlusPct) + pp.DamageTakenPlusPct;
        if (pp.RecoveryRateMinusPct > 0)
            sources[Stat.LifeRecoveryRatePlusPct] = sources.GetValueOrDefault(Stat.LifeRecoveryRatePlusPct) - pp.RecoveryRateMinusPct;

        return sources;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        IsRegistered = false;
        _state.DifficultyChanged -= SyncAll;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
        lock (_areaStates)
        {
            foreach (var (area, scan) in _areaStates)
                area.Defer(a =>
                {
                    a.Drop(this);
                    if (!scan.Applied) return;
                    foreach (var (id, monster) in a.Monsters)
                        RevertMonster(a, scan.Instance, id, monster);
                });
            _areaStates.Clear();
        }
        _settingsCoordinator.ClearLayer("difficulty");
    }
}
