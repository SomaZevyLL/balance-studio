using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed class AnywhereUniques : IDisposable
{
    readonly BalanceStudioState _state;
    readonly ItemRulesEngine _rules;
    readonly LootBalanceHooks _loot;
    readonly IDisposable _drops, _chests, _ground;
    int _disposed;

    internal AnywhereUniques(BalanceStudioState state, ItemRulesEngine rules, LootBalanceHooks loot, string owner)
    {
        (_state, _rules, _loot) = (state, rules, loot);
        _drops = GameEvents.Drops.Add(owner, OnDrops);
        _chests = GameEvents.ChestDrops.Add(owner, OnChest);
        _ground = GameEvents.GroundItemPreparing.Add(owner, OnGround);
    }

    bool Enabled => Volatile.Read(ref _disposed) == 0 && _rules.Active.Anywhere && !Program.ServerMods.IsLoaded("excitingitems");

    void OnDrops(DropRoll roll)
    {
        if (Enabled) Attach(roll);
    }

    void Attach(DropRoll roll)
    {
        var source = LootBalanceHooks.Classify(roll, out _);
        var context = roll.Context ?? DropContext.MonsterKill(source.Rarity, source.IsBoss, areaId: roll.Player.Layout.Id,
            leagueId: roll.Player.Character.League, hardMode: roll.Player.LeagueModule?.HardMode == true);
        roll.AddTransform(list =>
        {
            if (!roll.Cancel && Enabled) Prepare(roll.Player, list, OriginalDrop.Monster, context, roll.Monster.Level);
        });
    }

    void OnChest(Player player, string kind, string id, List<ItemDrops.Drop> list)
    {
        if (!Enabled) return;
        var source = ItemDropPipeline.Chest(kind, id);
        bool ruthless = player.LeagueModule?.HardMode == true;
        Prepare(player, list, source, source == OriginalDrop.Strongbox
            ? DropContext.Strongbox(player.Layout.Id, leagueId: player.Character.League, hardMode: ruthless)
            : DropContext.Container(player.Layout.Id, leagueId: player.Character.League, hardMode: ruthless), 0);
    }

    void Prepare(Player player, List<ItemDrops.Drop> list, OriginalDrop source, DropContext context, int level)
    {
        for (int i = 0; i < list.Count; ++i)
        {
            var drop = list[i];
            if (drop.Item.Rarity != ItemRarity.Unique) continue;
            var catalogs = ExcitingCatalogs.For(player);
            list[i] = Process(catalogs, drop, source, context, level, Game.AreaRng(player));
        }
    }

    internal Item OnGround(Player player, Item item)
    {
        if (item.Rarity != ItemRarity.Unique || !Enabled || _state.DropPipeline.Done(item, DropStage.Anywhere)) return item;
        var catalogs = ExcitingCatalogs.For(player);
        return catalogs.Items.ByHash(item.TypeHash) is { } type
            ? Process(catalogs, new(item, type), OriginalDrop.Ground, null, 0, Game.AreaRng(player),
                player.LeagueModule?.HardMode == true).Item : item;
    }

    // Cache only stock identities. Weights, league floors and bans must come from this player's current tables.
    sealed class Stock
    {
        internal readonly HashSet<(string Name, string Base)> Keys =
            GameDataCatalog.Uniques.Select(d => (UniqueCatalog.NameKey(d.Name), d.BaseTypeId)).ToHashSet();
    }
    static readonly ConditionalWeakTable<UniqueCatalog.Definition[], Stock> Stocks = new();

    static bool Equipment(ItemCatalog.BaseType type) => type.Supported && type.Quest == null && type.QuestContract == null
        && type.Class is not ("Map" or "MapKey" or "QuestItem" or "StackableCurrency" or "DivinationCard"
            or "UniqueFragment" or "HeistContract" or "HeistBlueprint" or "Microtransaction")
        && !ItemDrops.IsRetired(type.Id);

    internal static bool Unmarked(Item i) => i.Rarity == ItemRarity.Unique && !i.Identified && i.ItemLevel > 0
        && i.RelicStyle == null && string.IsNullOrEmpty(i.CustomName) && string.IsNullOrEmpty(i.Note)
        && !i.Foulborn && !i.Corrupted && !i.Mirrored && !i.Foreseeing && !i.Split && !i.MercenaryLocked
        && i.HeaderFlags == 0 && i.ContentData is not { Count: > 0 } && !ItemDropPipeline.Reserved(i);

    static bool Special(UniqueCatalog.Definition def, string tier) =>
        def.EncounterOnly || tier is not { Length: 2 } || tier[0] != 'T' || tier[1] is < '0' or > '5'
        || BossLootCatalogBridge.Current.Sources(def.Name) is { Count: > 0 };

    internal static int Tier(UniqueCatalog.Definition def, string tier, string[] exceptions)
    {
        if (!Special(def, tier)) return tier[1] - '0';
        if (!exceptions.Any(x => UniqueCatalog.NameKey(x) == UniqueCatalog.NameKey(def.Name))) return -1;
        return tier is ['T', >= '0' and <= '5'] ? tier[1] - '0' : 1;
    }

    internal ItemDrops.Drop Process(ExcitingCatalogs pool, ItemDrops.Drop input, OriginalDrop origin,
        DropContext? context, int level, Random rng, bool ruthless = false)
    {
        var cfg = _rules.Active;
        var item = input.Item;
        if (!cfg.Anywhere || item.Rarity != ItemRarity.Unique || !_state.DropPipeline.Get(item, origin).Enter(DropStage.Anywhere)
            || !Unmarked(item) || ItemDropPipeline.Protected(input) || !Equipment(input.Type)
            || _state.DropPipeline.Done(item, DropStage.Exciting) || item.MemoryStrands != 0
            || context is { Source: DropSourceMask.BossBonus }) return input;
        var stock = Stocks.GetValue(GameDataCatalog.Uniques, static _ => new Stock());
        if (pool.Uniques.DefinitionOf(item) is not { } original || original.BaseTypeId != input.Type.Id
            || original.CustomName != null || Special(original, pool.Drops.UniqueTierOf(original.Name))
            || !stock.Keys.Contains((UniqueCatalog.NameKey(original.Name), original.BaseTypeId))
            || item.Mods.Any(m => pool.Items.Mods.ByHash(m.Hash)?.Id.StartsWith("LocalExileEmporium", StringComparison.Ordinal) == true))
            return input;
        var loot = _state.Current.Loot;
        int floor = level > 0 ? Math.Min(level, (int)item.ItemLevel) : item.ItemLevel;
        if (!Positive(Weight(original)) || !pool.Drops.IsDropEligibleUnique(original, floor, context) || rng.NextDouble() * 100 >= cfg.Chance) return input;
        var candidates = new List<(UniqueCatalog.Definition Def, double Through)>();
        double total = 0;
        foreach (var d in pool.Uniques.All)
        {
            if (d.Corrupted || d.Mirrored || d.CustomName != null || d.NameWordHash != null
                || !stock.Keys.Contains((UniqueCatalog.NameKey(d.Name), d.BaseTypeId))) continue;
            int tier = Tier(d, pool.Drops.UniqueTierOf(d.Name), cfg.Exceptions);
            if (tier < 0 || cfg.Tiers[tier] <= 0 || tier == 0 && floor < 75) continue;
            double weight = Weight(d) * cfg.Tiers[tier];
            if (!Positive(weight) || pool.Items.Find(d.BaseTypeId) is not { } type
                || type.DropLevel > floor || !Equipment(type) || !pool.Drops.IsDropEligibleUnique(
                    d.EncounterOnly ? d with { EncounterOnly = false } : d, floor, context)) continue;
            total += weight;
            candidates.Add((d, total));
        }
        if (!Positive(total)) return input;
        double pick = rng.NextDouble() * total;
        foreach (var candidate in candidates)
        {
            if (candidate.Through <= pick) continue;
            if (pool.Uniques.Create(candidate.Def with { ItemLevel = item.ItemLevel }, rng) is not { } created
                || pool.Items.ByHash(created.TypeHash) is not { } type || type.Id != candidate.Def.BaseTypeId) return input;
            var next = UniqueCatalog.WithUniqueSockets(created, type, pool.Items, rng, naturalDropSockets: true) with { Identified = false };
            return input with { Item = _state.DropPipeline.Transfer(item, next), Type = type };
        }
        return input;

        double Weight(UniqueCatalog.Definition d) => _loot.AnywhereWeight(loot, pool, d, context, context?.HardMode ?? ruthless);
        static bool Positive(double value) => value > 0 && double.IsFinite(value);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _drops.Dispose();
        _chests.Dispose();
        _ground.Dispose();
    }
}
