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
        GameHooks.MapAtlas.Add(ownerId, OnMapAtlas);
        GameEvents.MapOpening.Add(ownerId, OnMapOpening);
        GameEvents.Stats.Add(ownerId, OnPlayerStats);
        GameEvents.ShrineBuffGranted.Add(ownerId, OnShrineGranted);
        GameEvents.AreaTick.Add(ownerId, WatchSulphite);
        SyncAll();
    }

    void OnMapAtlas(string? league, MapDevice.Run map, IReadOnlyList<AtlasPassives.Node> nodes, Dictionary<uint, int> atlas)
    {
        var cfg = _state.Current.Leagues;
        if (!cfg.AnyActive) return;
        ApplyMapStats(cfg, atlas);
    }

    void OnMapOpening(MapOpening request)
    {
        if (request.Campaign || request.Opening is not { } opening || opening.Area.UsesAtlas) return;
        var cfg = _state.Current.Leagues;
        if (!cfg.AnyActive || !cfg.ApplyToNonAtlasMaps) return;

        var add = new Dictionary<uint, int>();
        ApplyMapStats(cfg, add);
        if (add.Count == 0) return;

        var merged = new Dictionary<uint, int>(add.Count);
        foreach (var (statId, delta) in add)
        {
            if (delta == 0) continue;
            int existing = opening.Mods.Fragments.GetValueOrDefault(statId);
            merged[statId] = (int)Math.Clamp((long)existing + delta, int.MinValue, int.MaxValue);
        }
        if (merged.Count > 0)
            request.Opening = opening with { Mods = opening.Mods.WithFragmentStats(merged) };
    }

    void OnPlayerStats(StatSheet sheet)
    {
        ApplyPlayerStats(_state.Current.Leagues, sheet);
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

    internal static void ApplyMapStats(LeagueMechanicsConfig cfg, Dictionary<uint, int> target)
    {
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
                if (delta == 0) continue;
                target[id] = (int)Math.Clamp((long)target.GetValueOrDefault(id) + delta, int.MinValue, int.MaxValue);
            }
        }

        if (cfg.CustomMapStats is { Count: > 0 })
        {
            foreach (var entry in cfg.CustomMapStats)
            {
                if (entry.StatId == 0 || entry.Value == 0) continue;
                target[entry.StatId] = (int)Math.Clamp((long)target.GetValueOrDefault(entry.StatId) + entry.Value, int.MinValue, int.MaxValue);
            }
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
