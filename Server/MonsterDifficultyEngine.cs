using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace BalanceStudio;

/// <summary>
/// Module A: Monster & Boss difficulty scaling (7 categories), map/act pack density & extra mods,
/// and Private League / Gauntlet builder (monster temporary stats + player stat debuffs + map overlay).
/// </summary>
public sealed class MonsterDifficultyEngine : IDisposable
{
    public const string TempStatsKey = "bs_difficulty";
    const string SystemName = "bs-monster-balance";

    static readonly string[] LeagueBossMarkers =
    [
        "Metadata/Monsters/League",
        "LeagueBreach", "LeagueLegion", "LeagueHarvest", "LeagueDelirium",
        "LeagueBlight", "LeagueExpedition", "LeagueAbyss", "LeagueBeyond",
        "LeagueHarbinger", "LeagueRitual", "LeagueUltimatum", "LeagueSettlers",
        "LeagueSanctum", "LeagueDeepwater", "LeagueIncursion", "LeagueBestiary",
        "LeagueSyndicate", "LeagueBetrayal", "LeagueHeist", "LeagueAffliction",
        "LeagueSynthesis", "LeagueDelve", "Azmeri/KingInTheMists",
    ];

    static readonly string[] PinnacleFallbackMarkers =
    [
        "MavenBrainBoss", "AtlasBosses/TheShaper", "AtlasBosses/TheElder",
        "AtlasExiles/Orion", "AtlasBosses/CleansingBoss", "AtlasBosses/TangleBoss",
        "Atziri/Atziri", "AtlasBosses/Incarnation",
    ];

    sealed class AreaScanState
    {
        public int LastMonstersVersion = -1;
        public MonsterDifficultyConfig? LastConfig;
        public InstanceState? Instance;
        public bool Applied;
        public HashSet<string>? AreaBossVarieties;
        public bool IsUberArea;
    }

    internal sealed class MonsterAppliedState
    {
        public MonsterDifficultyConfig? Config;
        public double AppliedHpFactor = 1.0;
        public uint OriginalMax, LastMax, LastLife;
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

    public void Register(string ownerId)
    {
        GameEvents.AreaStarted.Add(ownerId, OnAreaStarted);
        // AreaStarted is not replayed on mod reload. AreaTick rebinds its factory
        // for players that are already in a running instance.
        GameEvents.AreaTick.Add(ownerId, player =>
        {
            if (player.Frames.Area is { } area && !_areaStates.TryGetValue(area, out _))
                area.Defer(a =>
                {
                    if (ReferenceEquals(player.Frames.Area, a) && !player.Closed) OnAreaStarted(a, player);
                });
            return null;
        });
        InstanceEvents.AreaStats.Add(ownerId, OnAreaStats);
        InstanceEvents.AreaDisplayStats.Add(ownerId, OnAreaDisplayStats);
        GameEvents.PlayerStatSources.Add(ownerId, new HookGuard("difficulty.PlayerStatSources", _log).Stats(OnPlayerStatSources));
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
        Attach(area, player.Instance, GetAreaBossVarieties(areaId), IsUberAreaOrMap(player, areaId));
    }

    internal void Attach(GameArea area, InstanceState? instance, HashSet<string>? bosses, bool uber)
    {
        lock (_areaStates)
        {
            if (Volatile.Read(ref _disposed) != 0 || _areaStates.TryGetValue(area, out _)) return;
            var scan = new AreaScanState { Instance = instance, AreaBossVarieties = bosses, IsUberArea = uber };
            _areaStates.Add(area, scan);
            var guard = new HookGuard("difficulty.AreaPhase.Stats", _log);
            area.Systems.Add(SystemName, AreaPhase.Stats, guard.Wrap<GameArea>(a => TickAreaMonsters(a, scan)), order: 15, source: this);
        }
    }

    void TickAreaMonsters(GameArea area, AreaScanState scan)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Difficulty.Monsters;
        int monstersVer = area.MonstersVersion;
        if (scan.LastMonstersVersion == monstersVer && ReferenceEquals(scan.LastConfig, cfg)) return;
        bool active = cfg.AnyActive;
        scan.LastMonstersVersion = monstersVer;
        scan.LastConfig = cfg;
        if (!active && !scan.Applied) return;
        scan.Applied = active;
        var instance = scan.Instance;

        foreach (var (id, m) in area.Monsters)
        {
            if (m.Dead || m.Life == 0 || !m.OriginallyHostile || m.AlliedMinion || m.AlliedFighter || m.IsAlliedCompanion)
                continue;

            if (!active)
            {
                RevertMonster(area, instance, id, m);
                continue;
            }
            var applied = _monsterStates.GetValue(m, static _ => new MonsterAppliedState());
            if (ReferenceEquals(applied.Config, cfg)) continue;

            string category = ClassifyMonster(m, scan);
            var profile = cfg.ProfileFor(category);
            var pl = cfg.PrivateLeague;
            bool plActive = pl.Enabled;

            // Total HP factor = global * category * privateLeague
            double targetHpFactor = cfg.GlobalHpMultiplier * (profile.HpPct / 100.0);
            if (plActive && pl.MonsterHpPlusPct != 0)
                targetHpFactor *= 1.0 + pl.MonsterHpPlusPct / 100.0;
            targetHpFactor = Math.Clamp(targetHpFactor, 0.1, 50.0);

            // Damage +% (multiplicative composition expressed as damage_+%)
            double dmgFactor = cfg.GlobalDamageMultiplier * (profile.DamagePct / 100.0);
            if (plActive && pl.MonsterDamagePlusPct != 0)
                dmgFactor *= 1.0 + pl.MonsterDamagePlusPct / 100.0;
            int damagePlusPct = (int)Math.Round((dmgFactor - 1.0) * 100.0);

            int atkCastSpeedPct = cfg.GlobalSpeedPct + profile.AttackCastSpeedPct + (plActive ? pl.MonsterSpeedPlusPct : 0);
            int moveSpeedPct = cfg.GlobalSpeedPct + profile.MoveSpeedPct + (plActive ? pl.MonsterSpeedPlusPct : 0);
            int allEleResPct = profile.AllEleResPct;
            int chaosResPct = profile.ChaosResPct;
            int critChancePct = profile.CritChancePct + (plActive ? pl.MonsterCritChancePct : 0);
            int critMultiPct = profile.CritMultiPct + (plActive ? pl.MonsterCritMultiPct : 0);

            int extraFire = plActive ? pl.PhysAsExtraFirePct : 0;
            int extraCold = plActive ? pl.PhysAsExtraColdPct : 0;
            int extraLight = plActive ? pl.PhysAsExtraLightningPct : 0;
            int extraChaos = plActive ? pl.PhysAsExtraChaosPct : 0;

            var tempStats = new Dictionary<uint, int>();
            if (damagePlusPct != 0) tempStats[Stat.DamagePlusPct] = damagePlusPct;
            if (atkCastSpeedPct != 0) tempStats[Stat.AttackAndCastSpeedPlusPct] = atkCastSpeedPct;
            // MonsterModEffects.MovementPct reads BaseMovementVelocityPlusPct.
            // The game combines it with slow, freeze and other temporary modifiers.
            moveSpeedPct = Math.Clamp(moveSpeedPct, -80, 300);
            if (moveSpeedPct != 0) tempStats[Stat.BaseMovementVelocityPlusPct] = moveSpeedPct;
            if (allEleResPct != 0) tempStats[Stat.BaseResistAllElementsPct] = allEleResPct;
            if (chaosResPct != 0) tempStats[Stat.BaseChaosDamageResistancePct] = chaosResPct;
            if (critChancePct != 0) tempStats[Stat.CriticalStrikeChancePlusPct] = critChancePct;
            if (critMultiPct != 0) tempStats[Stat.BaseCriticalStrikeMultiplierPlus] = critMultiPct;
            if (extraFire != 0) tempStats[Stat.PhysicalDamagePctToAddAsFire] = extraFire;
            if (extraCold != 0) tempStats[Stat.PhysicalDamagePctToAddAsCold] = extraCold;
            if (extraLight != 0) tempStats[Stat.PhysicalDamagePctToAddAsLightning] = extraLight;
            if (extraChaos != 0) tempStats[Stat.PhysicalDamagePctToAddAsChaos] = extraChaos;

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

            SyncMonster(area, instance, id, m, applied, targetHpFactor, moveSpeedPct);
            applied.Config = cfg;
        }
    }

    void RevertMonster(GameArea area, InstanceState? instance, uint id, SpawnedMonster m)
    {
        if (!_monsterStates.TryGetValue(m, out var applied)) return;
        if (applied.HasTempStats) m.RemoveTemporaryStats(TempStatsKey);
        if (!m.Dead && m.Life > 0) SyncMonster(area, instance, id, m, applied, 1, 0);
        _monsterStates.Remove(m);
    }

    internal static void ScaleLife(SpawnedMonster m, MonsterAppliedState applied, double factor)
    {
        // Scaling an already rounded or capped value back by 1/factor loses HP.
        // Track the unmodified maximum, and preserve the fraction until real damage.
        uint before = Math.Max(1, m.MaxLife);
        if (before != applied.LastMax)
            applied.OriginalMax = (uint)Math.Clamp(Math.Round(before / applied.AppliedHpFactor), 1, uint.MaxValue);
        if (before != applied.LastMax || m.Life != applied.LastLife)
            applied.HealthFraction = (double)m.Life / before;
        uint max = factor == 1 ? applied.OriginalMax
            : (uint)Math.Clamp(Math.Round(applied.OriginalMax * factor), 1, int.MaxValue);
        applied.AppliedHpFactor = factor;
        applied.LastMax = m.MaxLife = max;
        applied.LastLife = m.Life = (uint)Math.Clamp(Math.Round(applied.HealthFraction * max), 1, max);
    }

    static void SyncShield(GameArea area, uint id, SpawnedMonster m)
    {
        long baseLife = m.Variety is { } variety
            ? Game.Monsters.BaseLife(variety, m.Level) ?? (long)m.MaxLife : m.MaxLife;
        uint maxEs = Game.ComputeMonsterMaxEnergyShield(m.Variety, m.Level, baseLife, m.MaxLife, m.Effects);
        Game.SyncMonsterMaxEnergyShieldLocked(area, id, m, maxEs);
    }

    void SyncMonster(GameArea area, InstanceState? instance, uint id, SpawnedMonster m,
        MonsterAppliedState applied, double hpFactor, int movementPct)
    {
        bool hp = Math.Abs(hpFactor - applied.AppliedHpFactor) > 1e-6;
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
            m.AfterStatsRebuild((_, after) =>
            {
                if (m.Dead || m.Life == 0 || !ReferenceEquals(area.Monsters.GetValueOrDefault(id), m)) return;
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

        var updates = new List<(uint Key, int Value)>
        {
            (Stat.MaximumLife, (int)Math.Min(int.MaxValue, m.MaxLife)),
            (Stat.MovementVelocityPlusPct, m.Effects.MovementPct),
        };
        var keys = new HashSet<uint> { Stat.MaximumLife, Stat.MovementVelocityPlusPct };

        instance.World.MonsterOrigins[id] = origin with
        {
            Object = origin.Object with
            {
                Stats = [.. (origin.Object.Stats ?? []).Where(s => !keys.Contains(s.Key)), .. updates],
            },
        };
    }

    static string ClassifyMonster(SpawnedMonster m, AreaScanState scan)
    {
        string varietyId = m.Variety?.Id ?? "";

        // 6) Uber Boss & 5) Pinnacle Boss
        bool isPinnacle = BossMods.Has(m.Variety, BossMods.PinnacleAtlasBoss)
            || MatchesAny(varietyId, PinnacleFallbackMarkers);
        if (isPinnacle)
        {
            bool isUber = scan.IsUberArea
                || m.Level >= 85
                || varietyId.Contains("Uber", StringComparison.OrdinalIgnoreCase);
            return isUber ? "uber_boss" : "pinnacle_boss";
        }

        // 7) League Boss (Unique with Metadata/Monsters/League* or league markers)
        if (m.Rarity == MonsterRarity.Unique && MatchesAny(varietyId, LeagueBossMarkers))
            return "league_boss";

        // 4) Map Boss (Unique + MapRun/MapArea + BossBarShown / WorldAreas.Bosses / Act or Quest Boss)
        if (m.Rarity == MonsterRarity.Unique)
        {
            bool isAreaBoss = m.BossBarShown || m.Variety?.BossHealthBar == true
                || (m.ObjectId != 0 && scan.Instance?.HasState($"destructivePlay.boss.{m.ObjectId}") == true)
                || (scan.AreaBossVarieties is not null && scan.AreaBossVarieties.Contains(varietyId))
                || BossMods.IsActBoss(m.Variety)
                || BossMods.IsQuestBoss(m.Variety);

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

    static bool IsUberAreaOrMap(Player player, string areaId)
    {
        if (areaId is "MapAtziri2" or "MapWorldsElderArenaUber")
            return true;
        var mapRun = Game.MapRunOf(player);
        if (mapRun is not null && mapRun.Area.Level >= 85)
            return true;
        if (player.Instance?.KeptAreaStats is { Count: > 0 } kept)
        {
            foreach (var (statId, val) in kept)
            {
                if (val <= 0) continue;
                string name = Program.Stats.Name(statId);
                if (name.Contains("uber_boss", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("map_uber_", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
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
    /// and Private League extra monster projectiles (maps only).
    /// NEVER duplicates Private League monster HP/damage/speed/extra-ele here (those use SetTemporaryStats).
    /// </summary>
    IReadOnlyDictionary<uint, int>? OnAreaStats(AreaStatsRequest request)
    {
        if (Volatile.Read(ref _disposed) != 0) return null;
        if (request.Map is null) return null;

        var cfg = _state.Current.Difficulty.Monsters;
        if (!cfg.Enabled) return null;

        var d = cfg.Density;
        var pl = cfg.PrivateLeague;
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

        if (pl.Enabled && pl.MapExtraProjectiles > 0)
            Add(Stat.MapMonstersAdditionalNumberOfProjecitles, pl.MapExtraProjectiles);

        return stats;
    }

    /// <summary>
    /// Display-only Tab map overlay stats for active Private League rules (does not affect combat math).
    /// </summary>
    IReadOnlyDictionary<uint, int>? OnAreaDisplayStats(AreaStatsRequest request)
    {
        if (Volatile.Read(ref _disposed) != 0) return null;
        var cfg = _state.Current.Difficulty.Monsters;
        if (!cfg.Enabled) return null;
        var pl = cfg.PrivateLeague;
        if (!pl.AnyActive || !pl.ShowInMapOverlay) return null;

        var display = new Dictionary<uint, int>();
        if (pl.MonsterHpPlusPct > 0)
            display[Stat.MapMonstersLifePlusPct] = pl.MonsterHpPlusPct;
        if (pl.MonsterDamagePlusPct > 0)
            display[Stat.MapMonstersDamagePlusPct] = pl.MonsterDamagePlusPct;
        if (pl.MonsterSpeedPlusPct > 0)
            display[Stat.MapMonsterAttackCastAndMovementSpeedPlusPct] = pl.MonsterSpeedPlusPct;
        if (pl.MonsterCritChancePct > 0)
            display[Stat.MapMonstersCriticalStrikeChancePlusPct] = pl.MonsterCritChancePct;
        if (request.Map is not null && pl.MapExtraProjectiles > 0)
            display[Stat.MapMonstersAdditionalNumberOfProjecitles] = pl.MapExtraProjectiles;

        return display.Count > 0 ? display : null;
    }

    /// <summary>
    /// Private League player debuffs (synced with C character sheet via PlayerStatSources).
    /// </summary>
    Dictionary<uint, int> OnPlayerStatSources(Player player, Dictionary<uint, int> sources)
    {
        if (Volatile.Read(ref _disposed) != 0) return sources;
        var cfg = _state.Current.Difficulty.Monsters;
        if (!cfg.Enabled) return sources;
        var pl = cfg.PrivateLeague;
        if (!pl.Enabled) return sources;

        if (pl.PlayerAllEleResPenaltyPct > 0)
            sources[Stat.BaseResistAllElementsPct] = sources.GetValueOrDefault(Stat.BaseResistAllElementsPct) - pl.PlayerAllEleResPenaltyPct;
        if (pl.PlayerChaosResPenaltyPct > 0)
            sources[Stat.BaseChaosDamageResistancePct] = sources.GetValueOrDefault(Stat.BaseChaosDamageResistancePct) - pl.PlayerChaosResPenaltyPct;
        if (pl.PlayerDamageTakenPlusPct > 0)
            sources[Stat.BaseDamageTakenPlusPct] = sources.GetValueOrDefault(Stat.BaseDamageTakenPlusPct) + pl.PlayerDamageTakenPlusPct;
        if (pl.PlayerRecoveryRateMinusPct > 0)
            sources[Stat.LifeRecoveryRatePlusPct] = sources.GetValueOrDefault(Stat.LifeRecoveryRatePlusPct) - pl.PlayerRecoveryRateMinusPct;

        return sources;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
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
