using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using GameServer.Core.Protocol.Instance;
using Inv = PlayerInventories;

namespace BalanceStudio;

public sealed record SymbioticConfig
{
    public bool Enabled { get; init; }
    public double BossChancePct { get; init; }
    public double StrongboxChancePct { get; init; }
    [JsonIgnore] public bool IsActive => Enabled && (BossChancePct > 0 || StrongboxChancePct > 0);

    public static SymbioticConfig Normalize(SymbioticConfig? value)
    {
        static double Chance(double n) => double.IsFinite(n) ? Math.Clamp(n, 0, 100) : 0;
        return value is null ? new() : value with
        {
            BossChancePct = Chance(value.BossChancePct), StrongboxChancePct = Chance(value.StrongboxChancePct)
        };
    }
}

internal sealed class SymbioticPairs : IDisposable
{
    internal static readonly string RegistryPath = Path.Combine("data", "mods", "balance-studio-symbiotic-pairs.json");
    readonly BalanceStudioState _state;
    readonly LootBalanceHooks _loot;
    readonly Action<string> _log;
    readonly IDisposable[] _hooks;
    readonly object _gate = new();
    readonly ConditionalWeakTable<Player, Bonus> _active = new();
    volatile SymbioticRegistry? _registry;
    bool _disposed;

    internal SymbioticPairs(BalanceStudioState state, string owner, Action<string> log, LootBalanceHooks loot)
    {
        _state = state;
        _loot = loot;
        _log = log;
        _hooks = [
            GameEvents.Drops.Add(owner, OnDrops),
            GameEvents.ChestDrops.Add(owner, OnChest),
            GameEvents.InventoryChanged.Add(owner, Changed),
            GameEvents.PlayerEntered.Add(owner, Enter),
            GameEvents.PlayerStatSources.Add(owner, Stats)
        ];
        state.ExcitingChanged += Configure;
        Configure();
    }

    internal static bool Tagged(Item item) => item.ContentData?.ContainsKey(SymbioticRegistry.ItemKey) == true;

    void Configure()
    {
        lock (_gate)
        {
            if (_disposed || _state.Current.Exciting.Symbiotic.IsActive == (_registry != null)) return;
            if (_registry == null)
            {
                try { _registry = new(RegistryPath, _log); }
                catch (Exception ex)
                {
                    _log($"[balance-studio] Symbiotic registry unavailable, pairs disabled ({ex.GetType().Name})");
                    return;
                }
            }
            else _registry = null;
            _active.Clear();
        }
        PlayerRuleRefresh.Online(Refresh, _log);
    }

    Task Refresh(Player player)
    {
        if (_registry is { } registry) Rebuild(player, registry);
        return PlayerRuleRefresh.Stats(player);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _state.ExcitingChanged -= Configure;
            foreach (var hook in _hooks) hook.Dispose();
            if (_registry == null) return;
            _registry = null;
            _active.Clear();
        }
        PlayerRuleRefresh.Online(static player => PlayerRuleRefresh.Stats(player), _log);
    }

    // A transform also runs in previews. Only AddPlacing sees the final, committed
    // batch after native equipment-to-gold, corruption, identification and stacking.
    void OnDrops(DropRoll roll)
    {
        if (_registry == null || _state.Current.Exciting.Symbiotic.BossChancePct <= 0 || roll.Cancel
            || roll.Monster.Rarity != MonsterRarity.Unique || !LootBalanceHooks.Classify(roll, out _).IsBoss) return;
        Attach(roll);
    }

    void Attach(DropRoll roll)
    {
        SymbioticRegistry.Pair? staged = null;
        bool attempted = false;
        roll.AddTransform((list, rng) =>
        {
            if (attempted || roll.Cancel || roll.Quantity <= 0) return;
            attempted = true;
            staged = Stage(roll.Player, roll.Monster.Level, list, rng, roll);
        });
        roll.AddPlacing(list =>
        {
            if (staged is not { } pair) return;
            staged = null;
            Commit(pair, list, roll);
        });
    }

    void OnChest(Player player, string kind, string id, List<ItemDrops.Drop> list)
    {
        if (_registry == null || _state.Current.Exciting.Symbiotic.StrongboxChancePct <= 0
            || ItemDropPipeline.Chest(kind, id) != OriginalDrop.Strongbox
            || _state.Current.Loot.Chests.StrongboxMultiplier <= 0) return;
        int level = Game.MapRunOf(player) is { Area.Level: > 0 } run ? run.Area.Level : ServerLevels.AreaLevel(player.Layout.Id);
        if (level <= 0 && list.Count > 0) level = list.Max(d => (int)d.Item.ItemLevel);
        if (Stage(player, level, list, Game.AreaRng(player), null) is { } pair) Commit(pair, list, null);
    }

    static readonly string[] Partners = ["Amulet", "Belt", "Shield", "Wand"];

    SymbioticRegistry.Pair? Stage(Player player, int level, List<ItemDrops.Drop> list, Random rng, DropRoll? roll)
    {
        var snap = _state.Current;
        var config = snap.Exciting.Symbiotic;
        double chance = roll == null ? config.StrongboxChancePct : config.BossChancePct;
        int budget = roll == null ? LootBalanceHooks.MaxChestExtras : snap.Loot.Global.MaxRandomDropsPerKill;
        if (_registry == null || !config.IsActive || chance <= 0 || list.Count > budget - 2 || level < 1
            || string.IsNullOrWhiteSpace(player.Character.Account) || string.IsNullOrWhiteSpace(player.Character.League)
            || ExcitingBalanceConfig.External || list.Any(d => Tagged(d.Item)) || rng.NextDouble() * 100 >= chance) return null;

        // Strongboxes can animate a weapon after ChestDrops. Never offer a weapon
        // when one half could turn into a monster instead of being placed.
        bool weapon = roll != null && !(Game.MapModsOf(player)?.Get(Stat.MapWeaponsDropAnimated) > 0);
        string partner = Partners[rng.Next(weapon ? Partners.Length : Partners.Length - 1)];
        var cats = ExcitingCatalogs.For(player);
        var pairId = Guid.NewGuid();
        ItemDrops.Drop? Make(string cls, char half)
        {
            var pool = cats.Items.All.Where(t => t.Class == cls && t.DropLevel <= level && t.CanBeFractured
                && !t.Unmodifiable && !t.Tags.Contains("atlas_base_type") && ItemDrops.Droppable(t)
                && !_loot.IsItemBlocked(snap.Loot, t.Id)
                && (roll == null || roll.Weights.Item(t.Id) > 0 && roll.AllowsBossReward(t.Id)))
                .OrderByDescending(t => t.DropLevel).Take(8).ToArray();
            if (pool.Length == 0) return null;
            var type = pool[rng.Next(pool.Length)];
            var (sockets, links) = cats.Items.DropSockets(type, level, rng);
            var basic = ItemCatalog.Create(type, sockets, links, random: rng) with { ItemLevel = (byte)Math.Min(level, 100) };
            var rare = cats.Rolls.Roll(basic, ItemRarity.Rare, rng);
            int count = rare.Mods.Count(m => m.Section == ModSection.Explicit);
            if (rare.Rarity != ItemRarity.Rare || count < 1) return null;
            var data = rare.ContentData == null ? new Dictionary<string, string>() : new(rare.ContentData);
            data.Add(SymbioticRegistry.ItemKey, Guid.NewGuid().ToString("N"));
            string shortId = pairId.ToString("N")[..8];
            return new(rare with
            {
                Identified = true, FracturedCount = (byte)Math.Min(3, count), ContentData = data,
                Note = InGameText.L($"Пара {shortId}-{half} · Вместе +30 к максимуму здоровья",
                    $"Pair {shortId}-{half} · Together +30 to maximum Life")
            }, type);
        }
        if (Make("Ring", 'A') is not { } a || Make(partner, 'B') is not { } b) return null;
        var pair = new SymbioticRegistry.Pair(pairId, player.Character.Account, player.Character.League,
            SymbioticRegistry.Effect, SymbioticRegistry.Describe(a), SymbioticRegistry.Describe(b));
        list.EnsureCapacity(list.Count + 2);
        list.Add(a);
        list.Add(b);
        return pair;
    }

    void Commit(SymbioticRegistry.Pair pair, List<ItemDrops.Drop> list, DropRoll? roll)
    {
        bool committed = false;
        bool Belongs(ItemDrops.Drop d)
        {
            var id = SymbioticRegistry.Id(d.Item);
            return id == pair.A.ItemId || id == pair.B.ItemId;
        }
        try
        {
            lock (_gate)
            {
                if (_registry is not { } registry || !_state.Current.Exciting.Symbiotic.IsActive
                    || roll?.Cancel == true || ExcitingBalanceConfig.External) return;
                var halves = list.Where(Belongs).ToArray();
                if (halves.Length != 2) return;
                if (SymbioticRegistry.Id(halves[0].Item) != pair.A.ItemId) Array.Reverse(halves);
                if (SymbioticRegistry.Describe(halves[0]) != pair.A || SymbioticRegistry.Describe(halves[1]) != pair.B) return;
                foreach (var drop in halves)
                {
                    if (drop.Item is not { Rarity: ItemRarity.Rare, Split: false, Mirrored: false }
                        || _loot.IsItemBlocked(_state.Current.Loot, drop.Type.Id)) return;
                    ItemDropPipeline.Protect(drop.Item);
                }
                registry.Issue(pair);
                committed = true;
            }
        }
        catch (Exception ex) { _log($"[balance-studio] Symbiotic pair skipped ({ex.GetType().Name})"); }
        finally { if (!committed) list.RemoveAll(Belongs); }
    }

    internal readonly record struct Match(uint A, uint B);
    sealed record Bonus(SymbioticRegistry Registry, string Account, string League, Inv Items, Match? Set0, Match? Set1);

    static bool Fits(string itemClass, byte row, bool ring3) => itemClass switch
    {
        "Ring" => row is Inv.Ring1 or Inv.Ring2 || row == Inv.Ring3 && ring3,
        "Amulet" => row == Inv.Amulet,
        "Belt" => row == Inv.Belt,
        "Wand" => row is Inv.Weapon1 or Inv.Offhand1,
        "Shield" => row == Inv.Offhand1,
        _ => false
    };

    internal static Match? Worn(SymbioticRegistry registry, string account, string league,
        IReadOnlyList<(byte Row, InventoryItem Item)> equipment, bool ring3)
    {
        var seen = new Dictionary<Guid, (bool IsA, uint Id)>();
        var ids = new HashSet<Guid>();
        Match? match = null;
        foreach (var (row, entry) in equipment)
        {
            if (!Tagged(entry.Item)) continue;
            if (!ids.Add(SymbioticRegistry.Id(entry.Item))) return null;
            if (registry.Lookup(account, league, entry.Item) is not { } link
                || !Fits(link.Half.ItemClass, row, ring3)) continue;
            if (seen.TryAdd(link.Pair.PairId, (link.IsA, entry.Id))) continue;
            var other = seen[link.Pair.PairId];
            if (other.IsA == link.IsA || other.Id == entry.Id) return null;
            match ??= link.IsA ? new(entry.Id, other.Id) : new(other.Id, entry.Id);
        }
        return match;
    }

    // Weapon swap exchanges row contents without InventoryChanged on this core.
    // Precompute both sets at the notification, select just one on a stat read.
    void Rebuild(Player player, SymbioticRegistry registry)
    {
        _active.Remove(player);
        string? account = player.Character.Account, league = player.Character.League;
        if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(league) || ExcitingBalanceConfig.External) return;
        var inv = Game.ItemsOf(player);
        var current = inv.EquipmentSnapshot();
        if (!current.Any(e => e.Row is Inv.Ring1 or Inv.Ring2 or Inv.Ring3 && Tagged(e.Item.Item))) return;
        var other = current.Where(e => e.Row is not (Inv.Weapon1 or Inv.Offhand1)).ToList();
        // The inactive set must not hide a second occurrence of the active weapon's identity.
        foreach (var row in new[] { Inv.Weapon2, Inv.Offhand2 })
            foreach (var item in inv.Items(row))
            {
                if (Tagged(item.Item) && current.Any(e => SymbioticRegistry.Id(e.Item.Item) == SymbioticRegistry.Id(item.Item))) return;
                other.Add((row == Inv.Weapon2 ? Inv.Weapon1 : Inv.Offhand1, item));
            }
        Match? Resolve(IReadOnlyList<(byte Row, InventoryItem Item)> set) => Worn(registry, account, league, set,
            set.Any(e => e.Row == Inv.Ring3) && Game.Ring3Enabled(player, set));
        var a = Resolve(current);
        var b = Resolve(other);
        if (a == null && b == null) return;
        if (inv.WeaponSet == 1) (a, b) = (b, a);
        _active.AddOrUpdate(player, new(registry, account, league, inv, a, b));
    }

    Task Enter(Player player) => Changed(player, 0);

    Task Changed(Player player, byte row)
    {
        if (_registry is not { } registry) return Task.CompletedTask;
        _active.TryGetValue(player, out var prior);
        Rebuild(player, registry);
        _active.TryGetValue(player, out var current);
        if (prior == current) return Task.CompletedTask;
        if (player.Connection.PlayerSent && !player.Closed && !player.LeavingArea) return PlayerRuleRefresh.Stats(player);
        Game.InvalidatePlayerStatSources(player);
        return Task.CompletedTask;
    }

    internal Dictionary<uint, int> Stats(Player player, Dictionary<uint, int> sources)
    {
        if (_registry is not { } registry || !_active.TryGetValue(player, out var cache)
            || cache.Registry != registry || !_state.Current.Exciting.Symbiotic.IsActive
            || cache.Account != player.Character.Account || cache.League != player.Character.League
            || (cache.Items.WeaponSet == 0 ? cache.Set0 : cache.Set1) is not { } bonus
            || ExcitingBalanceConfig.External) return sources;
        if (string.IsNullOrEmpty(player.Character.Name)
            || Game.InactiveItems.TryGetValue(player.Character.Name, out var inactive)
            && (inactive.Contains(bonus.A) || inactive.Contains(bonus.B))) return sources;
        // CharacterStatSources passes a fresh mutable map to subscribers. Do not
        // clone the whole stat graph on each read for one additive source.
        sources[Stat.BaseMaximumLife] = ActorScale.Saturate((long)sources.GetValueOrDefault(Stat.BaseMaximumLife) + 30);
        return sources;
    }
}
