using GameServer.Core.Protocol.Instance;
using ClientTables = GameServer.Core.ClientTables;

namespace BalanceStudio;

// AreaTick factories are refreshed on subscription changes, including for players
// already in an area. Ignore any in-flight settings notification after unload.
internal sealed class OptionalAreaTick(string owner, Func<bool> enabled,
    Func<Player, Func<Player, double, Task>?> bind) : IDisposable
{
    readonly object _gate = new();
    IDisposable? _subscription;
    bool _disposed;

    internal void Sync()
    {
        lock (_gate)
        {
            if (_disposed) return;
            if (enabled()) _subscription ??= GameEvents.AreaTick.Add(owner, bind);
            else { _subscription?.Dispose(); _subscription = null; }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _subscription?.Dispose();
            _subscription = null;
        }
    }
}

public sealed partial class ConvenienceService
{
    readonly object _hookLock = new();
    string? _owner;
    IDisposable? _kill, _tick, _scale, _reveal, _radar, _spawned, _gold;
    GroundViewBinding? _groundView;

    // Bind only enabled rules. In particular, a neutral configuration has no area tick or stat subscriber.
    void BindHooks(string id, ConvenienceConfig cfg)
    {
        static void Switch(ref IDisposable? sub, bool enabled, Func<IDisposable> bind)
        {
            if (enabled) sub ??= bind();
            else { sub?.Dispose(); sub = null; }
        }

        Switch(ref _kill, cfg.AnyHhFilter, () => GameEvents.Kill.Add(id, OnKill));
        Switch(ref _tick, cfg.AnyAutoOpen, () => GameEvents.AreaTick.Add(id, GameEvents.Always(OnAreaTickAsync)));
        if (!cfg.AnyAutoOpen) _doorTicks = new();
        Switch(ref _scale, cfg.CharacterSizeEnabled, () => GameEvents.FinalStatsBuilding.Add(id, OnFinalStats));
        Switch(ref _reveal, cfg.FullMapReveal, () => InstanceEvents.AreaStats.Add(id, OnAreaStats));
        Switch(ref _radar, cfg.AnyRadar, () => GameEvents.MonsterSpawnStats.Add(id, OnSpawnStats));
        Switch(ref _spawned, cfg.AnyRadar, () => GameHooks.MonsterSpawned.Add(id, OnMonsterSpawned));
        Switch(ref _gold, cfg.GoldPickupMultiplier > 1, () => GameHooks.GoldAutoLootRadius.Add(id, OnGoldRadius));

        if (cfg.GroundItemViewMultiplier > 1)
            (_groundView ??= new GroundViewBinding()).Set(cfg.GroundItemViewMultiplier);
        else
        {
            _groundView?.Dispose();
            _groundView = null;
        }
    }

    // A later owner's chain may keep this delegate. Detached nodes hold no state or service references.
    internal sealed class GroundViewBinding : IDisposable
    {
        readonly Func<Player, int, int>? _previous = Game.GroundItemViewCellsHook;
        readonly Func<Player, int, int> _installed;
        double _multiplier = 1;
        int _detached;

        internal GroundViewBinding() => Game.GroundItemViewCellsHook = _installed = Resolve;

        internal void Set(double multiplier) => Volatile.Write(ref _multiplier, multiplier);

        int Resolve(Player player, int cells)
        {
            int prior = _previous?.Invoke(player, cells) ?? cells;
            if (Volatile.Read(ref _detached) != 0) return prior;
            return (int)Math.Clamp(Math.Round(prior * Volatile.Read(ref _multiplier)), 0, int.MaxValue);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _detached, 1) != 0) return;
            if (ReferenceEquals(Game.GroundItemViewCellsHook, _installed))
                Game.GroundItemViewCellsHook = _previous;
        }
    }

    double OnGoldRadius(Player _, double radius) => Volatile.Read(ref _disposed) != 0 ? radius
        : Math.Clamp(radius * _state.Current.EffectiveConvenience.GoldPickupMultiplier, 0, 1000);

    void OnFinalStats(Player _, Dictionary<uint, int> stats)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        ApplyVisualScale(_state.Current.EffectiveConvenience, stats);
    }

    // FinalPlayerStatsFrom already holds a network copy after ActorScale.Project.
    // Do not cap source stats, skill areas, aura radii or the PlayerSteps array.
    internal static void ApplyVisualScale(ConvenienceConfig cfg, Dictionary<uint, int> stats)
    {
        if (!cfg.CharacterSizeEnabled || !stats.TryGetValue(ActorScale.Final, out int delta)) return;
        stats[ActorScale.Final] = cfg.FixedVisualScale ? 0 : Math.Min(delta, cfg.MaxVisualScalePct - 100);
    }

    static readonly IReadOnlyDictionary<uint, int> Revealed = new Dictionary<uint, int> { [Stat.MapMinimapRevealed] = 1 };

    internal IReadOnlyDictionary<uint, int>? OnAreaStats(AreaStatsRequest request) =>
        Volatile.Read(ref _disposed) == 0 && _state.Current.EffectiveConvenience.FullMapReveal
            && !WaypointCatalog.Areas.IsTown(request.Area) && HideoutCatalog.ByArea(request.Area) is null
                ? Revealed : null;

    static class Radar
    {
        internal static readonly IReadOnlyDictionary<uint, int>? Rare = Icon("WardenTrackerRareMonster");
        internal static readonly IReadOnlyDictionary<uint, int>? Unique = Icon("WardenTrackerUniqueMonster");

        static IReadOnlyDictionary<uint, int>? Icon(string id)
        {
            // monster_minimap_icon takes a one-based row. Missing rows disable that category.
            foreach (var row in ClientTables.TableOrEmpty("MinimapIcons"))
                if (row.TextOrNull("Id") == id)
                    return new Dictionary<uint, int> { [Stat.MonsterMinimapIcon] = row.Index + 1 };
            return null;
        }
    }

    internal static IReadOnlyDictionary<uint, int>? RadarStats(ConvenienceConfig cfg, MonsterRarity rarity) => rarity switch
    {
        MonsterRarity.Rare when cfg.RareMonsterRadar => Radar.Rare,
        MonsterRarity.Unique when cfg.UniqueMonsterRadar => Radar.Unique,
        _ => null,
    };

    IReadOnlyDictionary<uint, int>? OnSpawnStats(Player _, string variety, MonsterRarity rarity) =>
        Volatile.Read(ref _disposed) != 0 ? null : RadarStats(_state.Current.EffectiveConvenience, rarity);

    internal static bool CanPublishIcon(IReadOnlyList<(uint Key, int Value)>? stats, int written, int effect, int icon)
    {
        if (written != 0 || effect != 0 && effect != icon) return false;
        if (stats is not null)
            foreach (var stat in stats)
                if (stat.Key == Stat.MonsterMinimapIcon) return false;
        return true;
    }

    void OnMonsterSpawned(Player player, uint id, SpawnedMonster monster)
    {
        if (Volatile.Read(ref _disposed) != 0 || !monster.Hostile || player.Instance is not { } instance
            || RadarStats(_state.Current.EffectiveConvenience, monster.Rarity) is null) return;
        QueueIcon(player.Area, instance, id, monster);
    }

    internal void QueueIcon(GameArea world, InstanceState instance, uint id, SpawnedMonster monster)
    {
        // ff78341afe filters spawn effects through MonsterModClientStats, which omits 2494.
        // The origin with the encounter's own extraStats is committed AFTER MonsterSpawned.
        // Resolve it once next frame instead of scanning the area every tick.
        world.Defer(area =>
        {
            if (Volatile.Read(ref _disposed) != 0 || monster.Dead || !monster.Hostile
                || RadarStats(_state.Current.EffectiveConvenience, monster.Rarity) is not { } icons
                || !instance.World.MonsterOrigins.TryGetValue(id, out var origin)
                || !(area.Monsters.TryGetValue(id, out var live) || area.DormantRoster.TryGetValue(id, out live))
                || !ReferenceEquals(live, monster)) return;

            const uint key = Stat.MonsterMinimapIcon;
            int icon = icons[key];
            if (!CanPublishIcon(origin.Object.Stats, area.Stats.WrittenValue(id, key), monster.Mods.Effects[key], icon)) return;
            var next = origin with { Object = origin.Object with { Stats = [.. origin.Object.Stats ?? [], (key, icon)] } };
            if (instance.World.MonsterOrigins.TryUpdate(id, next, origin)) area.Stats.Set(id, key, icon);
        });
    }
}
