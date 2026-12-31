using System.Reflection;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed partial class LeagueMechanicsEngine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    readonly object _syncLock = new();

    // SettlersBossCallbacks reflection + delegate rollback (hot-reload aware)
    Type? _settlersCallbacksType;
    PropertyInfo? _oreProp;
    PropertyInfo? _bossRewardProp;
    Func<double>? _origOreCallback;
    Func<double>? _origBossRewardCallback;
    Func<double>? _installedOreWrapper;
    Func<double>? _installedBossRewardWrapper;
    bool _settlersApplied;

    (double Wild, double Vivid, double Primal) _activePlayerBonuses;
    TempestEngine? _tempestEngine;
    ShrineMixEngine? _shrineMixEngine;
    int _disposed;

    public LeagueMechanicsEngine(BalanceStudioState state, SystemSettingsCoordinator settingsCoordinator, Action<string> log)
    {
        _state = state;
        _settingsCoordinator = settingsCoordinator;
        _log = log;
    }

    internal bool IsRegistered { get; private set; }

    internal void AttachTempest(TempestEngine tempest) => Volatile.Write(ref _tempestEngine, tempest);

    internal void DetachTempest(TempestEngine tempest) => Interlocked.CompareExchange(ref _tempestEngine, null, tempest);

    internal void AttachShrineMix(ShrineMixEngine shrineMix) => Volatile.Write(ref _shrineMixEngine, shrineMix);

    internal void DetachShrineMix(ShrineMixEngine shrineMix) => Interlocked.CompareExchange(ref _shrineMixEngine, null, shrineMix);

    TempestConfig? CurrentActiveTempest() => Volatile.Read(ref _tempestEngine)?.ActiveConfig;

    readonly List<IDisposable> _subs = [];

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        IsRegistered = true;
        _subs.Add(GameHooks.MapAtlas.Add(ownerId, OnMapAtlas));
        _subs.Add(GameHooks.AreaStatsComposed.Add(ownerId, OnAreaStats));
        _subs.Add(InstanceEvents.AreaDisplayStats.Add(ownerId, OnAreaDisplayStats));
        _subs.Add(GameEvents.Stats.Add(ownerId, OnPlayerStats));
        _subs.Add(GameEvents.ShrineBuffGranted.Add(ownerId, OnShrineGranted));
        _subs.Add(GameEvents.AreaTick.Add(ownerId, WatchSulphite));
        _state.LeaguesChanged += SyncAll;
        Program.ServerModules.Reloaded += OnModulesReloaded;
        SyncAll();
    }

    internal static bool Eligible(MapDevice.Run? map, ushort area, MapDevice devices)
    {
        // MapDevice.Check creates generic Atlas key layouts with Level only. Read the WorldAreas flag by ID.
        if (map is null || area != map.Area.Hash16 || !ServerLevels.IsMapArea(map.Area.Id) || map.Area.IsUniqueMapArea
            || devices.Atlas?.ByHash16(area) is { RequiresSpecificItem: true }
            || !devices.IsRandomLeagueMapArea(area)) return false;
        string id = map.Area.Id;
        if (id.StartsWith("MapWorlds", StringComparison.Ordinal)) id = id[9..];
        else if (id.StartsWith("MapAtlas", StringComparison.Ordinal)) id = id[8..];
        else return false;
        return id is not ("Minotaur" or "Chimera" or "Phoenix" or "Hydra")
            && map.Mods.Get(Stat.MapElderBossVariation) == 0 && map.Mods.Get(Stat.MapContainsCitadel) == 0
            && map.Mods.Get(Stat.MapContainsTheElderslayers) == 0 && map.Mods.Get(Stat.MapBossReplacedWithAtziri) == 0;
    }

    static bool Eligible(Player player) =>
        Eligible(Game.MapRunOf(player), player.Layout.Hash, Game.MapDevices);

    internal static bool IsDeepwaterArea(AreaStatsRequest request)
    {
        if (request.Map is { } map && request.Area == map.Area.Hash16
            && map.Area.Id is "DeepwaterEncounter" or "DeepwaterEncounterVoyage")
            return true;
        return AreaTransitionCatalog.IdOf(request.Area) is "DeepwaterEncounter" or "DeepwaterEncounterVoyage";
    }

    internal static bool IsDeepwaterStat(uint id) => id is
        Stat.MapDeepwaterPlayersGainAdrenalineForXMsOnFinalLanternPlacement
        or Stat.MapDeepwaterUpgradeEnableScatterObjects
        or Stat.MapCursedDucatEnabled;

    /// <summary>
    /// Stats that MUST enter the composed Atlas dictionary before ComposeMapAreaStats / ComposeMapDisplayStats
    /// and before module-rank AreaStatsComposed subscribers (e.g. BetrayalModule.PlanTerrain):
    /// - MapModEffectPlusPctForNonUniqueMaps (read by AtlasStats.ModEffect)
    /// - MapItemDropQuantityPlusPct / Rarity / PackSize (folded by Meticulous Appraiser and shown in Tab overlay)
    /// - MapMasterMissionJunPctChance + global league chances (read by BetrayalModule.PlanTerrain before ModRank)
    /// - AtlasKeystoneExtremeArchaeology (folded into +200% radius / +100% placement range by MapAreaStats)
    /// </summary>
    internal static bool IsEarlyAtlasStat(uint id) => id is
        Stat.MapModEffectPlusPctForNonUniqueMaps
        or Stat.MapItemDropQuantityPlusPct
        or Stat.MapItemDropRarityPlusPct
        or Stat.MapPackSizePlusPct
        or Stat.MapMasterMissionJunPctChance
        or Stat.MapLeagueContentAdditionalChancePct
        or Stat.MapLeagueBaseChancePlusPctFinal
        or Stat.MapPrimaryLeagueContentAdditionalChancePct
        or Stat.AtlasKeystoneExtremeArchaeology;

    void OnMapAtlas(string? league, MapDevice.Run map, IReadOnlyList<AtlasPassives.Node> nodes, Dictionary<uint, int> atlas)
        => ApplyEarlyAtlas(_state.Current.Leagues, map, atlas, Game.MapDevices, CurrentActiveTempest());

    internal static void ApplyEarlyAtlas(LeagueMechanicsConfig cfg, MapDevice.Run map, Dictionary<uint, int> atlas, MapDevice devices)
        => ApplyEarlyAtlas(cfg, map, atlas, devices, tempest: null);

    internal static void ApplyEarlyAtlas(
        LeagueMechanicsConfig cfg,
        MapDevice.Run map,
        Dictionary<uint, int> atlas,
        MapDevice devices,
        TempestConfig? tempest)
    {
        bool tempestActive = tempest is { HasActiveEffect: true };
        if ((!cfg.AnyActive && !tempestActive) || !map.Atlas || !Eligible(map, map.Area.Hash16, devices)) return;
        if (cfg.AnyActive)
            ApplyEarlyAtlasStats(cfg, atlas);
        if (tempestActive)
            TempestEngine.ApplyConfigToStats(tempest, atlas, cfg);
    }

    internal static void ApplyEarlyAtlasStats(LeagueMechanicsConfig cfg, Dictionary<uint, int> target)
    {
        if (!cfg.AnyActive) return;
        void Add(uint id, int delta)
        {
            if (delta != 0)
                target[id] = (int)Math.Clamp((long)target.GetValueOrDefault(id) + delta, int.MinValue, int.MaxValue);
        }
        if (cfg.Values is { Count: > 0 })
        {
            foreach (var (key, val) in cfg.Values)
            {
                if (!LeagueStatCatalog.ByKey.TryGetValue(key, out var desc)) continue;
                if (desc.Mechanism != LeagueParamMechanism.MapStat || desc.StatId == 0) continue;
                if (!IsEarlyAtlasStat(desc.StatId) || LeagueStatCatalog.IsDefault(desc, val)) continue;
                int delta = desc.ControlType == "toggle"
                    ? (val >= 0.5 ? 1 : 0)
                    : (int)Math.Round(val, MidpointRounding.AwayFromZero);
                Add(desc.StatId, delta);
            }
        }
        if (cfg.CustomMapStats is { Count: > 0 })
        {
            foreach (var entry in cfg.CustomMapStats)
                if (entry.StatId != 0 && IsEarlyAtlasStat(entry.StatId))
                    Add(entry.StatId, entry.Value);
        }
    }

    void OnAreaStats(AreaStatsRequest request, Dictionary<uint, int> stats)
        => ApplyArea(_state.Current.Leagues, request, stats, Game.MapDevices, CurrentActiveTempest());

    internal static void ApplyArea(LeagueMechanicsConfig cfg, AreaStatsRequest request, Dictionary<uint, int> stats, MapDevice devices)
        => ApplyArea(cfg, request, stats, devices, tempest: null);

    internal static void ApplyArea(
        LeagueMechanicsConfig cfg,
        AreaStatsRequest request,
        Dictionary<uint, int> stats,
        MapDevice devices,
        TempestConfig? tempest)
    {
        bool tempestActive = tempest is { HasActiveEffect: true };
        if (!cfg.AnyActive && !tempestActive) return;
        if (IsDeepwaterArea(request))
        {
            if (cfg.AnyActive)
                ApplyDeepwaterStats(cfg, stats);
            return;
        }
        if (request.Map is not { } map || (!map.Atlas && !cfg.ApplyToNonAtlasMaps)
            || !Eligible(map, request.Area, devices)) return;
        if (cfg.AnyActive)
            ApplyMapStats(cfg, stats, request, skipEarlyAtlas: map.Atlas);
        if (tempestActive && !map.Atlas)
            TempestEngine.ApplyConfigToStats(tempest, stats, cfg);
    }

    internal static void ApplyDeepwaterStats(LeagueMechanicsConfig cfg, Dictionary<uint, int> target)
    {
        if (!cfg.AnyActive) return;
        double seconds = cfg.GetValue("dw_final_lantern_adrenaline", 0);
        if (seconds > 0)
        {
            int ms = (int)Math.Clamp(Math.Round(seconds * 1000.0, MidpointRounding.AwayFromZero), 1000, 60_000);
            target[Stat.MapDeepwaterPlayersGainAdrenalineForXMsOnFinalLanternPlacement] = ms;
        }
        bool scatterOverride = cfg.GetValue("dw_force_scatter_objects", 0) >= 0.5
            || (LeagueStatCatalog.ByKey.TryGetValue("dw_scatter_extra_min", out var scMin)
                && !LeagueStatCatalog.IsDefault(scMin, cfg.GetValue("dw_scatter_extra_min", scMin.DefaultValue)))
            || (LeagueStatCatalog.ByKey.TryGetValue("dw_scatter_extra_max", out var scMax)
                && !LeagueStatCatalog.IsDefault(scMax, cfg.GetValue("dw_scatter_extra_max", scMax.DefaultValue)));
        if (scatterOverride)
            target[Stat.MapDeepwaterUpgradeEnableScatterObjects] = 1;
        if (cfg.GetValue("dw_enable_cursed_ducats", 0) >= 0.5)
            target[Stat.MapCursedDucatEnabled] = 1;
        if (cfg.CustomMapStats is { Count: > 0 })
        {
            foreach (var entry in cfg.CustomMapStats)
            {
                if (entry.StatId != 0 && IsDeepwaterStat(entry.StatId) && entry.Value != 0)
                    target[entry.StatId] = (int)Math.Clamp((long)target.GetValueOrDefault(entry.StatId) + entry.Value, int.MinValue, int.MaxValue);
            }
        }
    }

    IReadOnlyDictionary<uint, int>? OnAreaDisplayStats(AreaStatsRequest request)
        => BuildDisplayStats(_state.Current.Leagues, request, Game.MapDevices);

    internal static IReadOnlyDictionary<uint, int>? BuildDisplayStats(
        LeagueMechanicsConfig cfg, AreaStatsRequest request, MapDevice devices)
    {
        if (!cfg.AnyActive || request.Map is not { } map
            || (!map.Atlas && !cfg.ApplyToNonAtlasMaps)
            || !Eligible(map, request.Area, devices)) return null;

        var display = new Dictionary<uint, int>();
        void Add(uint id, int delta)
        {
            if (delta != 0)
                display[id] = (int)Math.Clamp((long)display.GetValueOrDefault(id) + delta, int.MinValue, int.MaxValue);
        }

        // On Atlas maps, Game.MapAreaDisplayStats already invokes GameHooks.MapAtlas, so
        // atlas_mod_effect, atlas_iiq, atlas_iir, and atlas_pack_size are already present and
        // folded (incl. Meticulous Appraiser). Add display-visible stats that MapAreaDisplayStats
        // does not copy from atlas, plus IIQ/IIR/PackSize on non-Atlas maps.
        bool Include(uint id) =>
            id is Stat.MapSpawnTwoBosses or Stat.MapBeyondRules
            || (!map.Atlas && id is Stat.MapItemDropQuantityPlusPct
                or Stat.MapItemDropRarityPlusPct or Stat.MapPackSizePlusPct);

        if (cfg.Values is { Count: > 0 })
        {
            foreach (var (key, val) in cfg.Values)
            {
                if (!LeagueStatCatalog.ByKey.TryGetValue(key, out var desc)) continue;
                if (desc.Mechanism != LeagueParamMechanism.MapStat || desc.StatId == 0) continue;
                if (!Include(desc.StatId) || LeagueStatCatalog.IsDefault(desc, val)) continue;
                int delta = desc.ControlType == "toggle"
                    ? (val >= 0.5 ? 1 : 0)
                    : (int)Math.Round(val, MidpointRounding.AwayFromZero);
                Add(desc.StatId, delta);
            }
        }
        if (cfg.CustomMapStats is { Count: > 0 })
        {
            foreach (var entry in cfg.CustomMapStats)
                if (entry.StatId != 0 && Include(entry.StatId)) Add(entry.StatId, entry.Value);
        }
        return display.Count > 0 ? display : null;
    }

    // These are encounter counts, unlike rewards or monsters inside an existing encounter.
    // The final playable seed is not known at AreaStatsComposed. Never guess a later roll.
    internal static bool IsCount(uint id) => id is Stat.MapNumExtraStrongboxes or Stat.MapNumExtraShrines
        or Stat.MapSpawnExtraExiles or Stat.MapSpawnExtraTormentSpirits or Stat.MapExtraMonoliths
        or Stat.MapContainsAdditionalUnstableBreaches or Stat.MapNumExtraHarbingers
        or Stat.MapNumExtraAbysses or Stat.MapContainsXAdditionalVillageOres;

    static bool HasBase(Dictionary<uint, int> stats, uint id)
    {
        bool Has(uint key) => stats.GetValueOrDefault(key) > 0;
        if (Has(id)) return true;
        return id switch
        {
            Stat.MapNumExtraStrongboxes => Has(Stat.MapLeaguestoneOverrideBaseNumStrongboxes),
            Stat.MapNumExtraShrines => Has(Stat.MapLeaguestoneOverrideBaseNumShrines)
                || Has(Stat.MapNumExtraResonatingShrines) || Has(Stat.MapNumExtraGloomShrines)
                || Has(Stat.MapNumExtraApparitionShrines) || Has(Stat.MapNumExtraEvolvingShrines),
            Stat.MapSpawnExtraExiles => Has(Stat.MapHiddenSpawnExtraExiles) || Has(Stat.MapLeaguestoneAdditionalRogueExiles)
                || stats.GetValueOrDefault(Stat.MapAdditionalRogueExileChancePct) >= 100
                || stats.GetValueOrDefault(Stat.MapSpawnExilePerAreaPct) >= 100,
            Stat.MapSpawnExtraTormentSpirits => Has(Stat.MapHiddenSpawnExtraTormentSpirits)
                || Has(Stat.MapLeaguestoneOverrideBaseNumTormentedSpirits),
            Stat.MapExtraMonoliths => Has(Stat.MapLeaguestoneAdditionalMonoliths)
                || Has(Stat.MapLeaguestoneOverrideBaseNumMonoliths),
            Stat.MapNumExtraAbysses => Has(Stat.MapContainsAbyssDepths),
            _ => false
        };
    }

    // The script host does not reference GameServer.Data. Use the generator's own
    // CoreLeagues references, exclusions and rounding without consuming any RNG.
    internal static class Terrain
    {
        internal static readonly Type Info = Type.GetType("GameServer.Data.Terrain.Generation.AreaInfo, GameServer.Data", true)!;
        internal static readonly Type Features = Info.Assembly.GetType("GameServer.Data.Terrain.Generation.ExtraTerrainFeatures", true)!;
        static readonly Type Pack = Info.Assembly.GetType("GameServer.Data.Ggpk.GamePack", true)!;
        static readonly MethodInfo Structure = Features.GetMethod("LeagueStruct")!;
        static readonly PropertyInfo Base = Structure.ReturnType.GetProperty("Base")!;
        static readonly PropertyInfo First = Structure.ReturnType.GetProperty("C0")!;
        static readonly PropertyInfo Bonus = Structure.ReturnType.GetProperty("C2")!;

        internal static object Load(MapDevice.MapArea area, bool hard, IReadOnlyDictionary<uint, int> stats)
        {
            var read = Pack.GetMethod("TryRead")!.CreateDelegate<Func<string, byte[]?>>(Pack.GetProperty("Default")!.GetValue(null));
            var info = Info.GetMethod("Load")!.Invoke(null, [read, area.Id, area.Level])!;
            Info.GetProperty("HardMode")!.SetValue(info, hard);
            Info.GetProperty("Stats")!.SetValue(info, stats.ToDictionary(p => (int)p.Key, p => p.Value));
            return info;
        }

        internal static bool Guaranteed(object info, int row)
        {
            var roll = Structure.Invoke(null, [info, row])!;
            return (int)Base.GetValue(roll)! > 0 || (int)First.GetValue(roll)! >= 100 || (int)Bonus.GetValue(roll)! >= 100;
        }
    }

    // A 99 on a percentile draw succeeds only for a guaranteed encounter.
    sealed class LastPercentile : Random
    {
        public override int Next(int maxValue) => Math.Max(0, maxValue - 1);
    }

    static bool Guaranteed(MapDevice.MapArea area, bool hard, Dictionary<uint, int> stats, uint id, ref object? info)
    {
        int S(uint key) => stats.GetValueOrDefault(key);
        if (id == Stat.MapSpawnExtraExiles)
            return S(Stat.MapNoExiles) == 0 && (HasBase(stats, id) || S(Stat.MapLeaguestoneOverrideBaseNumRogueExiles) > 0
                || S(Stat.MapContainsXAdditionalExceptionalRogueExiles) > 0 || S(Stat.MapContainsXRogueGiants) > 0
                || S(Stat.MapSpawnManyExilesChancePct) >= 100 && S(Stat.MapSpawnManyExilesNum) > 0
                || S(Stat.MapDisableRogueExilesFromChance) == 0 && LeagueChances.Current.Count(area.Id, LeagueChances.Anarchy,
                    new LastPercentile(), hard, S(Stat.MapLeagueBaseChancePlusPctFinal),
                    S(Stat.MapLeagueContentAdditionalChancePct) + S(Stat.MapRogueExileChancePct)) > 0);
        if (id == Stat.MapNumExtraAbysses)
        {
            if (HasBase(stats, id) || S(Stat.MapSpawnAbysses) > 0) return true;
            // Pick the newest loaded assembly on hot-reload instead of an unloading ALC.
            var abyss = AppDomain.CurrentDomain.GetAssemblies().LastOrDefault(a => a.GetName().Name == "abyss");
            return abyss?.GetType("GameServer.Modules.Abyss.AbyssEncounter")?.GetMethod("Rolled")?
                .Invoke(null, [stats, area.Id, new LastPercentile(), null, hard]) is true;
        }
        if (id == Stat.MapContainsAdditionalUnstableBreaches && (S(Stat.MapContainsBreachHive) > 0
            || S(Stat.MapOnlyUnstableBreaches) == 0 && (S(Stat.MapOnlyBreachHives) > 0 || S(Stat.MapFirstBrequelEncounter) > 0))) return false;
        if (HasBase(stats, id)) return true;
        if (id == Stat.MapNumExtraHarbingers && (S(Stat.MapSpawnHarbingers) > 0 || S(Stat.MapContainsXAdditionalUberHarbingers) > 0)) return true;
        if (id == Stat.MapContainsXAdditionalVillageOres && (S(Stat.MapSpawnSettlersOre) > 0
            || S(Stat.MapReliquaryMustCompleteSettlersOre) > 0 || S(Stat.ProspectingAstrolabeEnabledMap) > 0)) return true;
        int row = id switch
        {
            Stat.MapNumExtraStrongboxes => LeagueChances.Ambush,
            Stat.MapNumExtraShrines => LeagueChances.Shrine,
            Stat.MapSpawnExtraTormentSpirits => LeagueChances.Torment,
            Stat.MapExtraMonoliths => LeagueChances.Essence,
            Stat.MapContainsAdditionalUnstableBreaches => LeagueChances.Breach,
            Stat.MapNumExtraHarbingers => LeagueChances.Harbinger,
            Stat.MapContainsXAdditionalVillageOres => LeagueChances.Settlers,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        info ??= Terrain.Load(area, hard, stats);
        return Terrain.Guaranteed(info, row);
    }

    internal static bool EligibleForPlayerStats(LeagueMechanicsConfig cfg, MapDevice.Run? map, ushort area, MapDevice devices) =>
        cfg.AnyActive && map is not null && (map.Atlas || cfg.ApplyToNonAtlasMaps) && Eligible(map, area, devices);

    void OnPlayerStats(StatSheet sheet)
    {
        var cfg = _state.Current.Leagues;
        if (EligibleForPlayerStats(cfg, Game.MapRunOf(sheet.Player), sheet.Player.Layout.Hash, Game.MapDevices))
            ApplyPlayerStats(cfg, sheet);
    }

    internal static void ApplyPlayerStats(LeagueMechanicsConfig cfg, StatSheet sheet)
    {
        if (!cfg.AnyActive || cfg.Values.Count == 0) return;

        foreach (var (key, val) in cfg.Values)
        {
            if (!LeagueStatCatalog.ByKey.TryGetValue(key, out var desc)) continue;
            if (desc.Mechanism != LeagueParamMechanism.PlayerStat || desc.StatId == 0) continue;
            if (LeagueStatCatalog.IsDefault(desc, val)) continue;
            int delta = (int)Math.Round(val, MidpointRounding.AwayFromZero);
            if (delta != 0)
                sheet.Add(desc.StatId, delta);
        }
    }

    internal static void ApplyMapStats(LeagueMechanicsConfig cfg, Dictionary<uint, int> target,
        AreaStatsRequest? request = null, bool skipEarlyAtlas = false)
    {
        if (!cfg.AnyActive) return;
        // Resolve all chance/force modifiers first, regardless of JSON property order.
        List<(uint Id, int Delta)>? counts = null;
        bool hadExtremeBefore = target.GetValueOrDefault(Stat.AtlasKeystoneExtremeArchaeology) > 0;
        void Add(uint id, int delta) =>
            target[id] = (int)Math.Clamp((long)target.GetValueOrDefault(id) + delta, int.MinValue, int.MaxValue);
        void Queue(uint id, int delta)
        {
            if (delta == 0) return;
            if (IsCount(id)) (counts ??= []).Add((id, delta));
            else Add(id, delta);
        }
        if (cfg.Values is { Count: > 0 })
        {
            foreach (var (key, val) in cfg.Values)
            {
                if (!LeagueStatCatalog.ByKey.TryGetValue(key, out var desc)) continue;
                if (desc.Mechanism != LeagueParamMechanism.MapStat || desc.StatId == 0) continue;
                if (IsDeepwaterStat(desc.StatId)) continue;
                if (skipEarlyAtlas && IsEarlyAtlasStat(desc.StatId)) continue;
                if (LeagueStatCatalog.IsDefault(desc, val)) continue;
                int delta = desc.ControlType == "toggle"
                    ? (val >= 0.5 ? 1 : 0)
                    : (int)Math.Round(val, MidpointRounding.AwayFromZero);
                Queue(desc.StatId, delta);
            }
        }

        if (cfg.CustomMapStats is { Count: > 0 })
        {
            foreach (var entry in cfg.CustomMapStats)
            {
                if (entry.StatId == 0 || IsDeepwaterStat(entry.StatId)) continue;
                if (skipEarlyAtlas && IsEarlyAtlasStat(entry.StatId)) continue;
                Queue(entry.StatId, entry.Value);
            }
        }

        // On non-Atlas maps (or direct unit calls without MapAreaStats), AtlasKeystoneExtremeArchaeology
        // was not folded by MapAreaStats.cs:410-414. Mirror its exact +200% radius / +100% placement range
        // so both the client preview and ExpeditionEncounter.MakePlan (which unfolds -200 / -100) agree.
        if (!skipEarlyAtlas && !hadExtremeBefore && target.GetValueOrDefault(Stat.AtlasKeystoneExtremeArchaeology) > 0)
        {
            Add(Stat.MapExpeditionExplosionRadiusPlusPct, 200);
            Add(Stat.MapExpeditionMaximumPlacementDistancePlusPct, 100);
        }

        if (counts is null) return;
        object? info = null;
        foreach (var (id, delta) in counts)
            if (request?.Map is { } map ? Guaranteed(map.Area, request.HardMode, target, id, ref info) : HasBase(target, id))
                Add(id, delta);
    }

    void OnModulesReloaded(IReadOnlyList<string> ids)
    {
        if (!ids.Any(id => id.StartsWith("settlers", StringComparison.OrdinalIgnoreCase))) return;
        lock (_syncLock)
        {
            if (_disposed == 0) SyncSettlersCallbacksLocked(_state.Current.Leagues);
        }
    }

    public void SyncAll()
    {
        lock (_syncLock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            var cfg = _state.Current.Leagues;
            SyncSystemSettingsLocked(cfg);
            SyncSettlersCallbacksLocked(cfg);
            var bonuses = cfg.Enabled
                ? (cfg.GetValue("wildwood_wild", 0), cfg.GetValue("wildwood_vivid", 0), cfg.GetValue("wildwood_primal", 0))
                : default;
            if (bonuses != _activePlayerBonuses)
            {
                _activePlayerBonuses = bonuses;
                foreach (var player in Program.InGame.Keys)
                {
                    if (player.Closed || player.Character is null || !GameEvents.Stats.For(player).Contains(OnPlayerStats)) continue;
                    Game.InvalidatePlayerStatSources(player);
                    Game.MarkPlayerStats(player, PlayerStatStep.Subscribers);
                }
            }
        }
    }

    void SyncSystemSettingsLocked(LeagueMechanicsConfig cfg)
    {
        if (!cfg.Enabled || cfg.Values is null || cfg.Values.Count == 0)
        {
            _settingsCoordinator.ClearLayer("leagues");
            return;
        }

        var overrides = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var multipliers = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        foreach (var (key, val) in cfg.Values)
        {
            if (!LeagueStatCatalog.ByKey.TryGetValue(key, out var desc)) continue;
            if (desc.Mechanism != LeagueParamMechanism.SystemSetting || string.IsNullOrEmpty(desc.SettingKey)) continue;
            if (LeagueStatCatalog.IsDefault(desc, val)) continue;

            if (desc.SettingKey.EndsWith("_multiplier", StringComparison.OrdinalIgnoreCase)
                && Math.Abs(desc.DefaultValue - 1.0) < 1e-6)
            {
                multipliers[desc.SettingKey] = val;
            }
            else
            {
                overrides[desc.SettingKey] = val;
            }
        }

        if (overrides.Count == 0 && multipliers.Count == 0)
            _settingsCoordinator.ClearLayer("leagues");
        else
            _settingsCoordinator.SetLayer("leagues", overrides, multipliers);
    }

    static Type? FindLatestSettlersCallbacksType()
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies().Reverse())
        {
            var t = asm.GetType("GameServer.Modules.Settlers.Bosses.SettlersBossCallbacks", throwOnError: false);
            if (t is not null) return t;
        }
        return null;
    }

    bool EnsureSettlersCallbacksResolved()
    {
        try
        {
            // Re-resolve against the latest loaded assembly so hot-reloading the settlers module
            // cleanly rebinds instead of keeping a stale Type from an unloaded AssemblyLoadContext.
            var latest = FindLatestSettlersCallbacksType();
            if (latest is null) return false;
            if (!ReferenceEquals(latest, _settlersCallbacksType))
            {
                RestoreSettlersCallbacksLocked();
                _settlersCallbacksType = latest;
                _oreProp = latest.GetProperty("GetOreFoundMultiplier", BindingFlags.Public | BindingFlags.Static);
                _bossRewardProp = latest.GetProperty("GetBossRewardMultiplier", BindingFlags.Public | BindingFlags.Static);
                _origOreCallback = null;
                _origBossRewardCallback = null;
                _installedOreWrapper = null;
                _installedBossRewardWrapper = null;
                _settlersApplied = false;
            }
            return _oreProp is not null || _bossRewardProp is not null;
        }
        catch (Exception ex)
        {
            _log($"[leagues] SettlersBossCallbacks lookup failed: {ex.Message}");
            return false;
        }
    }

    void SyncSettlersCallbacksLocked(LeagueMechanicsConfig cfg)
    {
        double oreMult = cfg.Enabled ? cfg.GetValue("settlers_cb_ore_mult", 1.0) : 1.0;
        double bossMult = cfg.Enabled ? cfg.GetValue("settlers_cb_boss_mult", 1.0) : 1.0;
        bool wantOre = Math.Abs(oreMult - 1.0) > 1e-6;
        bool wantBoss = Math.Abs(bossMult - 1.0) > 1e-6;

        if (!wantOre && !wantBoss)
        {
            if (_settlersApplied)
                RestoreSettlersCallbacksLocked();
            return;
        }

        if (!EnsureSettlersCallbacksResolved()) return;

        try
        {
            if (_oreProp is not null)
            {
                var cur = _oreProp.GetValue(null) as Func<double>;
                if (!ReferenceEquals(cur, _installedOreWrapper))
                    _origOreCallback = cur;

                if (wantOre)
                {
                    var prev = _origOreCallback;
                    double mult = oreMult;
                    _installedOreWrapper = () =>
                    {
                        double baseVal = 1.0;
                        try { if (prev is not null) baseVal = prev(); }
                        catch { baseVal = 1.0; }
                        return (double.IsFinite(baseVal) && baseVal > 0 ? baseVal : 1.0) * mult;
                    };
                    _oreProp.SetValue(null, _installedOreWrapper);
                }
                else if (ReferenceEquals(cur, _installedOreWrapper))
                {
                    _oreProp.SetValue(null, _origOreCallback);
                    _installedOreWrapper = null;
                }
            }

            if (_bossRewardProp is not null)
            {
                var cur = _bossRewardProp.GetValue(null) as Func<double>;
                if (!ReferenceEquals(cur, _installedBossRewardWrapper))
                    _origBossRewardCallback = cur;

                if (wantBoss)
                {
                    var prev = _origBossRewardCallback;
                    double mult = bossMult;
                    _installedBossRewardWrapper = () =>
                    {
                        double baseVal = 1.0;
                        try { if (prev is not null) baseVal = prev(); }
                        catch { baseVal = 1.0; }
                        return (double.IsFinite(baseVal) && baseVal > 0 ? baseVal : 1.0) * mult;
                    };
                    _bossRewardProp.SetValue(null, _installedBossRewardWrapper);
                }
                else if (ReferenceEquals(cur, _installedBossRewardWrapper))
                {
                    _bossRewardProp.SetValue(null, _origBossRewardCallback);
                    _installedBossRewardWrapper = null;
                }
            }

            _settlersApplied = _installedOreWrapper is not null || _installedBossRewardWrapper is not null;
        }
        catch (Exception ex)
        {
            _log($"[leagues] failed to apply SettlersBossCallbacks: {ex.Message}");
        }
    }

    void RestoreSettlersCallbacksLocked()
    {
        if (!_settlersApplied) return;
        try
        {
            if (_oreProp is not null && _installedOreWrapper is not null)
            {
                var cur = _oreProp.GetValue(null) as Func<double>;
                if (ReferenceEquals(cur, _installedOreWrapper))
                    _oreProp.SetValue(null, _origOreCallback);
            }
            if (_bossRewardProp is not null && _installedBossRewardWrapper is not null)
            {
                var cur = _bossRewardProp.GetValue(null) as Func<double>;
                if (ReferenceEquals(cur, _installedBossRewardWrapper))
                    _bossRewardProp.SetValue(null, _origBossRewardCallback);
            }
        }
        catch (Exception ex)
        {
            _log($"[leagues] failed to restore SettlersBossCallbacks: {ex.Message}");
        }
        finally
        {
            _installedOreWrapper = null;
            _installedBossRewardWrapper = null;
            _settlersApplied = false;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        IsRegistered = false;
        Volatile.Write(ref _tempestEngine, null);
        Volatile.Write(ref _shrineMixEngine, null);
        Program.ServerModules.Reloaded -= OnModulesReloaded;
        _state.LeaguesChanged -= SyncAll;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
        lock (_syncLock)
        {
            _settingsCoordinator.ClearLayer("leagues");
            RestoreSettlersCallbacksLocked();
        }
    }
}
