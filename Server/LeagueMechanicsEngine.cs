using System.Reflection;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed partial class LeagueMechanicsEngine : IDisposable
{
    readonly BalanceStudioState _state;
    readonly SystemSettingsCoordinator _settingsCoordinator;
    readonly Action<string> _log;
    readonly object _syncLock = new();

    // SettlersBossCallbacks reflection + delegate rollback
    Type? _settlersCallbacksType;
    PropertyInfo? _oreProp;
    PropertyInfo? _bossRewardProp;
    Func<double>? _origOreCallback;
    Func<double>? _origBossRewardCallback;
    Func<double>? _installedOreWrapper;
    Func<double>? _installedBossRewardWrapper;
    bool _settlersApplied;

    (double Tribute, double Wild, double Vivid, double Primal) _activePlayerBonuses;
    int _disposed;

    public LeagueMechanicsEngine(BalanceStudioState state, SystemSettingsCoordinator settingsCoordinator, Action<string> log)
    {
        _state = state;
        _settingsCoordinator = settingsCoordinator;
        _log = log;
    }

    public void Register(string ownerId)
    {
        GameHooks.AreaStatsComposed.Add(ownerId, OnAreaStats);
        GameEvents.Stats.Add(ownerId, OnPlayerStats);
        GameEvents.ShrineBuffGranted.Add(ownerId, OnShrineGranted);
        GameEvents.AreaTick.Add(ownerId, WatchSulphite);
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

    void OnAreaStats(AreaStatsRequest request, Dictionary<uint, int> stats)
        => ApplyArea(_state.Current.Leagues, request, stats, Game.MapDevices);

    internal static void ApplyArea(LeagueMechanicsConfig cfg, AreaStatsRequest request, Dictionary<uint, int> stats, MapDevice devices)
    {
        if (!cfg.AnyActive || request.Map is not { } map || (!map.Atlas && !cfg.ApplyToNonAtlasMaps)
            || !Eligible(map, request.Area, devices)) return;
        ApplyMapStats(cfg, stats, request);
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
            var abyss = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "abyss");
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

    void OnPlayerStats(StatSheet sheet)
    {
        if (_state.Current.Leagues.AnyActive && Eligible(sheet.Player)) ApplyPlayerStats(_state.Current.Leagues, sheet);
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

    internal static void ApplyMapStats(LeagueMechanicsConfig cfg, Dictionary<uint, int> target, AreaStatsRequest? request = null)
    {
        if (!cfg.AnyActive) return;
        // Resolve all chance/force modifiers first, regardless of JSON property order.
        List<(uint Id, int Delta)>? counts = null;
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
                // The Ritual module awards from state.TributePct. PlayerStats alone
                // displays the bonus, but never enters that calculation.
                bool tribute = desc.StatId == Stat.RitualTributePlusPct;
                if ((!tribute && desc.Mechanism != LeagueParamMechanism.MapStat) || desc.StatId == 0) continue;
                uint id = tribute ? Stat.MapRitualTributePlusPct : desc.StatId;
                if (LeagueStatCatalog.IsDefault(desc, val)) continue;
                int delta = desc.ControlType == "toggle"
                    ? (val >= 0.5 ? 1 : 0)
                    : (int)Math.Round(val, MidpointRounding.AwayFromZero);
                Queue(id, delta);
            }
        }

        if (cfg.CustomMapStats is { Count: > 0 })
        {
            foreach (var entry in cfg.CustomMapStats)
                if (entry.StatId != 0) Queue(entry.StatId, entry.Value);
        }
        if (counts is null) return;
        object? info = null;
        foreach (var (id, delta) in counts)
            if (request?.Map is { } map ? Guaranteed(map.Area, request.HardMode, target, id, ref info) : HasBase(target, id))
                Add(id, delta);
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
                ? (cfg.GetValue("ritual_tribute_player", 0), cfg.GetValue("wildwood_wild", 0),
                    cfg.GetValue("wildwood_vivid", 0), cfg.GetValue("wildwood_primal", 0))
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

    bool EnsureSettlersCallbacksResolved()
    {
        if (_settlersCallbacksType is not null)
            return _oreProp is not null || _bossRewardProp is not null;

        try
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies().Reverse())
            {
                var t = asm.GetType("GameServer.Modules.Settlers.Bosses.SettlersBossCallbacks", throwOnError: false);
                if (t is not null)
                {
                    _settlersCallbacksType = t;
                    _oreProp = t.GetProperty("GetOreFoundMultiplier", BindingFlags.Public | BindingFlags.Static);
                    _bossRewardProp = t.GetProperty("GetBossRewardMultiplier", BindingFlags.Public | BindingFlags.Static);
                    return _oreProp is not null || _bossRewardProp is not null;
                }
            }
        }
        catch (Exception ex)
        {
            _log($"[leagues] SettlersBossCallbacks lookup failed: {ex.Message}");
        }
        return false;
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
        lock (_syncLock)
        {
            _settingsCoordinator.ClearLayer("leagues");
            RestoreSettlersCallbacksLocked();
        }
    }
}
