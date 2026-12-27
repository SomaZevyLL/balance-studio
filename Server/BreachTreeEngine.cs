using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.Loader;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using Points = System.Func<int, int, int, (int Earned, int Cap)>;
using Stats = System.Collections.Generic.IReadOnlyList<(uint Key, int Value)>;

namespace BalanceStudio;

internal sealed class BreachTreeEngine : IDisposable
{
    sealed record Settings(BreachTreeConfig Config, Dictionary<int, Stats> Replacements);
    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly AffixTierWindowEngine _tiers;
    readonly IDisposable _ground;
    readonly object _gate = new();
    volatile Settings _live = new(new(), []);
    volatile bool _disposed;
    Action? _detach;
    Func<Player, string, Task>? _sync;
    delegate Item? FoulbornCopy(Player player, Item item, int count, Random rng, bool mirage);
    volatile FoulbornCopy? _mutate;

    internal BreachTreeEngine(BalanceStudioState state, string owner, AffixTierWindowEngine tiers, Action<string> log)
    {
        _state = state;
        _log = log;
        _tiers = tiers;
        _ground = GameEvents.GroundItemPreparing.Add(owner, Prepare);
        state.TreesChanged += Apply;
        Program.ServerModules.Reloaded += Reloaded;
        Apply();
        Connect();
    }

    void Apply()
    {
        lock (_gate)
        {
            if (_disposed) return;
            var config = _state.Current.EffectiveBreachTree;
            bool refresh = !config.IsEmpty || !_live.Config.IsEmpty;
            _live = new(config, config.NodeOverrides.ToDictionary(p => p.Key,
                p => (Stats)PassiveTreesCatalogBridge.Shared.Resolve(p.Value)));
            if (refresh) RequestSync();
        }
    }

    void Reloaded(IReadOnlyList<string> ids)
    {
        if (ids.Any(id => string.Equals(id, "Breach", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith("/Breach", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith(".Breach", StringComparison.OrdinalIgnoreCase)))
        {
            Connect();
        }
    }

    internal static Type? FindGenesisTreeApi()
    {
        // Unloading contexts can remain in AppDomain.GetAssemblies until the next GC.
        var candidates = new List<Type>();
        foreach (var alc in AssemblyLoadContext.All)
        {
            foreach (var asm in alc.Assemblies)
            {
                Type? t;
                try { t = asm.GetType("GameServer.Modules.Breach.BreachGenesisTree"); }
                catch { continue; }
                if (t is null) continue;
                if (t.GetProperty("PointsHook") is null || t.GetProperty("NodeStatsHook") is null) continue;
                candidates.Add(t);
            }
        }
        if (candidates.Count == 0) return null;

        // 1) Prefer the actively initialized module type (BreachModule.Load sets MarkFoulbornItem).
        foreach (var t in candidates)
        {
            try
            {
                if (t.GetProperty("MarkFoulbornItem")?.GetValue(null) is not null)
                    return t;
            }
            catch { }
        }

        // 2) Fallback: pick a loaded type whose game data is already populated (FindNode / SubTreeCaps present).
        for (int i = candidates.Count - 1; i >= 0; i--)
        {
            var t = candidates[i];
            try
            {
                if (t.GetMethod("FindNode") is { } find && find.Invoke(null, [(ushort)54739]) is not null)
                    return t;
            }
            catch { }
        }

        // 3) Final fallback: most recently loaded compatible BreachGenesisTree type.
        return candidates[^1];
    }

    internal bool Connect()
    {
        var api = FindGenesisTreeApi();
        Bind(api);
        lock (_gate) return _detach is not null;
    }

    internal void Bind(Type? api)
    {
        lock (_gate)
        {
            if (_disposed) return;
            Detach();
            if (api == null) return;
            try
            {
                var points = api.GetProperty("PointsHook")!;
                var nodes = api.GetProperty("NodeStatsHook")!;
                var previous = (Points?)points.GetValue(null);
                var oldNodes = (Delegate?)nodes.GetValue(null);
                bool attached = true;
                Points hook = (branch, earned, cap) =>
                {
                    var prior = previous?.Invoke(branch, earned, cap) ?? (earned, cap);
                    return _disposed || !Volatile.Read(ref attached) ? prior : Adjust(branch, prior.Item1, prior.Item2);
                };

                // Compile a typed adapter once for the module's collectible TreeNode type.
                var node = Expression.Parameter(nodes.PropertyType.GenericTypeArguments[0]);
                Expression priorStats = oldNodes == null ? Expression.Constant(null, typeof(Stats))
                    : Expression.Invoke(Expression.Constant(oldNodes), node);
                Func<int, Stats, Stats?, Stats?> resolve = (id, stats, prior) =>
                    _disposed || !Volatile.Read(ref attached) ? prior : Resolve(id, stats, prior);
                var body = Expression.Invoke(Expression.Constant(resolve),
                    Expression.Convert(Expression.Property(node, "GraphId"), typeof(int)),
                    Expression.Property(node, "Stats"), priorStats);
                var adapter = Expression.Lambda(nodes.PropertyType, body, node).Compile();
                _sync = api.GetMethod("SyncStateAsync")?.CreateDelegate<Func<Player, string, Task>>();
                _mutate = api.GetMethod("FoulbornCopy", BindingFlags.Static | BindingFlags.NonPublic)?.CreateDelegate<FoulbornCopy>();
                _detach = () =>
                {
                    Volatile.Write(ref attached, false);
                    if (ReferenceEquals(points.GetValue(null), hook)) points.SetValue(null, previous);
                    if (ReferenceEquals(nodes.GetValue(null), adapter)) nodes.SetValue(null, oldNodes);
                };
                points.SetValue(null, hook);
                nodes.SetValue(null, adapter);
                if (!_live.Config.IsEmpty) RequestSync();
            }
            catch (Exception ex)
            {
                Detach();
                _log($"[breach-tree] Hook binding failed ({ex.GetType().Name})");
            }
        }
    }

    internal (int Earned, int Cap) Adjust(int branch, int earned, int cap)
    {
        if (!_live.Config.BranchPointCaps.TryGetValue(branch, out int limit)) return (earned, cap);
        // Award the added capacity while retaining quest progress. Core protects already spent points.
        return ((int)Math.Clamp((long)earned + Math.Max(0L, (long)limit - cap), 0, limit), limit);
    }

    internal Stats? Resolve(int id, Stats vanilla, Stats? prior = null)
    {
        var live = _live;
        if (live.Replacements.TryGetValue(id, out var edit)) return edit;
        double power = live.Config.GlobalNodePowerMultiplier;
        if (power == 1) return prior;
        var source = prior ?? vanilla;
        var scaled = new (uint, int)[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            var (key, value) = source[i];
            scaled[i] = (key, BreachTreeConfig.Scale(key, value, power));
        }
        return scaled;
    }

    void RequestSync()
    {
        if (_sync is not { } sync) return;
        _ = Task.Run(async () =>
        {
            foreach (var player in Program.InGame.Keys)
            {
                if (_disposed || sync != _sync) return;
                try
                {
                    var frames = player.Frames;
                    if (player.Closed || player.LeavingArea || !frames.Running) continue;
                    await frames.Run(() => !_disposed && sync == _sync && !player.Closed && !player.LeavingArea &&
                        player.Connection.PlayerSent && ReferenceEquals(frames, player.Frames) && frames.Area is { Owned: true }
                            ? sync(player, "balance-studio") : Task.CompletedTask).ConfigureAwait(false);
                }
                catch (Exception ex) { _log($"[breach-tree] Sync failed ({ex.GetType().Name})"); }
            }
        });
    }

    internal Item Prepare(Player player, Item item)
    {
        var tuning = _live.Config.RewardTuning;
        if (_disposed || !tuning.IsActive || player?.ModuleWindow != "breach-tree") return item;
        if (item.Rarity is not (ItemRarity.Rare or ItemRarity.Unique) || item.Mirrored || item.Vestigial) return item;
        var catalog = Game.ItemsFor(player);
        if (catalog.ByHash(item.TypeHash) is not { Supported: true } type ||
            !AffixTierWindowEngine.IsEligibleBase(type, item)) return item;
        var rng = Game.AreaRng(player);
        var rolls = Game.RollsFor(player);
        if (item.Rarity == ItemRarity.Rare)
        {
            if (item.Corrupted || type.Unmodifiable) return item;
            if (tuning.RareToUniqueUpgradeChancePct > 0 && rng.NextDouble() * 100 < tuning.RareToUniqueUpgradeChancePct &&
                Game.DropsFor(player).TryUnique(type, item.ItemLevel, item.ItemLevel, rng) is { } unique &&
                unique.TypeHash == item.TypeHash)
                item = unique with { Identified = item.Identified };
            else
            {
                for (int i = item.Mods.Count(m => m.Section == ModSection.Explicit); i < tuning.RareMinAffixes; i++)
                {
                    if (rolls.Exalted(item, rng) is not { } next) break;
                    item = next;
                }
                if (tuning.RareMaxAffixTier > 0 || tuning.ExtraDivineRerolls > 0 || tuning.RareMinAffixes > 0)
                    item = _tiers.ApplyTreeDrop(catalog, rolls, item, tuning, rng);
                return item;
            }
        }

        if (tuning.FoulbornChanceOverridePct >= 0)
        {
            bool wanted = rng.NextDouble() * 100 < tuning.FoulbornChanceOverridePct;
            if (wanted && !item.Foulborn)
                item = _mutate?.Invoke(player, item, 1, rng, false) ?? item;
            else if (!wanted && item.Foulborn && Game.UniquesFor(player).NameOf(item) is { } name)
                item = RestoreOriginals(item, name, catalog.Mods, rng);
        }
        return tuning.ExtraDivineRerolls == 0 || item.Corrupted ? item :
            Lucky(item, catalog.Mods, rolls, tuning.ExtraDivineRerolls, rng, Game.UniquesFor(player).RollsOf(item));
    }

    internal static Item RestoreOriginals(Item item, string name, ModCatalog mods, Random rng)
    {
        if (!GameDataCatalog.FoulbornMods.TryGetValue(UniqueCatalog.NameKey(name), out var pairs)) return item;
        var result = item.Mods.ToArray();
        bool restored = false;
        for (int i = 0; i < result.Length; i++)
        {
            if (result[i].Section != ModSection.Explicit || mods.ByHash(result[i].Hash) is not { } mod) continue;
            var original = pairs.Where(p => p.Foulborn == mod.Id).Select(p => p.Original).FirstOrDefault();
            if (original == null) continue;
            if (mods.ById(original) is not { } row) return item;
            result[i] = row.Roll(ModSection.Explicit, rng);
            restored = true;
        }
        return restored ? item with { Mods = result, Foulborn = false, RequiredLevel = null } : item;
    }

    internal static Item Lucky(Item item, ModCatalog mods, ItemRolls rolls, int count, Random rng, UniqueCatalog.StatRoll? own = null)
    {
        double Score(Item value)
        {
            double sum = 0;
            foreach (var entry in value.Mods)
            {
                if (entry.Section != ModSection.Explicit || mods.ByHash(entry.Hash) is not { } row) continue;
                for (int i = 0; i < Math.Min(entry.Values.Count, row.Stats.Count); i++)
                {
                    var (min, max) = row.RangeAt(i);
                    if (max > min) sum += ((double)entry.Values[i] - min) / ((double)max - min);
                }
            }
            return sum;
        }
        var best = item;
        double score = Score(item);
        for (int i = 0; i < count && rolls.Reforge(item, rng, own) is { } next; i++)
        {
            double candidate = Score(next);
            if (candidate > score) { score = candidate; best = next; }
        }
        return best;
    }

    void Detach()
    {
        _detach?.Invoke();
        _detach = null;
        _sync = null;
        _mutate = null;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _state.TreesChanged -= Apply;
            Program.ServerModules.Reloaded -= Reloaded;
            _ground.Dispose();
            Detach();
        }
    }
}
