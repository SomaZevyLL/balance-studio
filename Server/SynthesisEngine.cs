using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record SynthesisPoolCandidate(
    ModCatalog.Mod Mod,
    int Weight,
    IReadOnlyList<UniqueStatRange>? CustomRanges,
    bool Injected);

public sealed class SynthesisEngine : IDisposable
{
    static readonly string[] SynthesisBossMarkers =
    [
        "LeagueSynthesis/SynthesisBoss",
        "SynthesisVenarius",
        "SynthesisBoss",
        "Venarius",
        "Cortex",
        "DistantMemory",
    ];

    readonly BalanceStudioState _state;
    readonly ModCatalogBridge _bridge;
    readonly Action<string> _log;
    readonly ConditionalWeakTable<ItemCatalog.BaseType, SynthesisPoolCandidate[]> _stockPools = new();

    public SynthesisEngine(BalanceStudioState state, ModCatalogBridge bridge, Action<string> log)
    {
        _state = state;
        _bridge = bridge;
        _log = log;
    }

    readonly List<IDisposable> _subs = [];
    int _disposed;

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _subs.Add(GameEvents.Drops.Add(ownerId, OnDrops));
        _subs.Add(GameEvents.ChestDrops.Add(ownerId, OnChestDrops));
        _subs.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
    }

    static int ResolveAreaLevel(Player player, int fallback = 0)
    {
        int mapLvl = Game.MapRunOf(player)?.Area.Level ?? 0;
        int layoutLvl = ServerLevels.AreaLevel(player.Layout.Id);
        return mapLvl > 0 ? mapLvl : layoutLvl > 0 ? layoutLvl : fallback;
    }

    internal void OnDrops(DropRoll roll)
    {
        var cfg = _state.Current.Crafting.Synthesis;
        if (!cfg.Enabled) return;

        AttachTransform(roll, cfg);
    }

    void AttachTransform(DropRoll roll, SynthesisConfig cfg)
    {
        int areaLevel = ResolveAreaLevel(roll.Player, roll.Monster.Level);
        SpawnedMonster? spawned = null;
        if (roll.Monster.ObjectId != 0 && roll.Player.Area?.Monsters is { } table)
            table.TryGetValue(roll.Monster.ObjectId, out spawned);

        double chancePct = ComputeMonsterChancePct(roll, spawned, cfg.Sources);

        var player = roll.Player;
        roll.AddTransform(drops =>
        {
            var rng = Game.AreaRng(player);
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                if (areaLevel < cfg.MinAreaLevel)
                {
                    _state.DropPipeline.Get(d.Item, OriginalDrop.Monster).Enter(DropStage.Synthesis);
                    continue;
                }
                var updated = TrySynthesiseDrop(player, d.Item, cfg, chancePct, rng, OriginalDrop.Monster);
                if (!ReferenceEquals(updated, d.Item))
                    drops[i] = d with { Item = updated };
            }
        });
    }

    void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        var cfg = _state.Current.Crafting.Synthesis;
        if (!cfg.Enabled) return;

        int areaLevel = ResolveAreaLevel(player);
        var source = ItemDropPipeline.Chest(kind, id);
        double chancePct = source == OriginalDrop.Strongbox
            ? cfg.Sources.StrongboxPct
            : cfg.Sources.ChestPct;

        var rng = Game.AreaRng(player);
        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            if (areaLevel < cfg.MinAreaLevel)
            {
                _state.DropPipeline.Get(d.Item, source).Enter(DropStage.Synthesis);
                continue;
            }
            var updated = TrySynthesiseDrop(player, d.Item, cfg, chancePct, rng, source);
            if (!ReferenceEquals(updated, d.Item))
                drops[i] = d with { Item = updated };
        }
    }

    Item OnGroundItemPreparing(Player player, Item item)
    {
        var cfg = _state.Current.Crafting.Synthesis;
        if (!cfg.Enabled) return item;

        if (_state.DropPipeline.Done(item, DropStage.Synthesis)) return item;
        int lvl = ResolveAreaLevel(player, item.ItemLevel);
        if (lvl < cfg.MinAreaLevel) return item;

        var origin = _state.DropPipeline.Get(item, OriginalDrop.Ground).Source;
        if (origin == OriginalDrop.Monster) return item;
        return TrySynthesiseDrop(player, item, cfg, origin == OriginalDrop.Strongbox
            ? cfg.Sources.StrongboxPct : cfg.Sources.ChestPct, Game.AreaRng(player), origin);
    }

    Item TrySynthesiseDrop(Player player, Item item, SynthesisConfig cfg, double sourceChancePct, Random rng, OriginalDrop source)
    {
        if (!_state.DropPipeline.Get(item, source).Enter(DropStage.Synthesis)) return item;

        var result = RollDrop(Game.ItemsFor(player), Game.RollsFor(player), item, cfg, sourceChancePct, rng);
        return _state.DropPipeline.Transfer(item, result);
    }


    // A pure roll shared by game events and the loot simulator. The latter has
    // neither a Player nor an inventory, and never touches the event bookkeeping.
    internal Item RollDrop(ItemCatalog items, ItemRolls rolls, Item item, SynthesisConfig cfg, double sourceChancePct, Random rng)
    {
        double chance = item.Rarity == ItemRarity.Unique ? cfg.UniqueChancePct : sourceChancePct;
        if (!cfg.Enabled || chance <= 0 || !IsSynthesisEligible(items, rolls, item, cfg, out var type)
            || rng.NextDouble() * 100 >= chance) return item;
        return ApplySynthesisImplicits(type, item, cfg, rng, catalog: items) ?? item;
    }

    public static bool IsSynthesisEligible(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        SynthesisConfig cfg,
        out ItemCatalog.BaseType type,
        bool allowAlreadySynthesised = false)
    {
        type = null!;
        if ((!allowAlreadySynthesised && item.Synthesised) || item.Corrupted || item.Mirrored || item.Vestigial
            || item.FracturedCount > 0
            || item.Influences != ItemInfluence.None
            || !item.Components.Contains("Mods")
            || item.Components.Contains("Flask")
            || item.Components.Contains("Tincture")
            || item.Components.Contains("SkillGem"))
            return false;

        if (item.Rarity == ItemRarity.Unique && !cfg.AllowOnUniques)
            return false;

        if (catalog.ByHash(item.TypeHash) is not { Supported: true, Unmodifiable: false } found
            || !found.Components.Contains("Mods")
            || CurrencyEffects.IsMap(item, found)
            || IdolCatalogBridge.IsIdolItem(item))
            return false;

        if (!(found.CanBeMirrored || found.Class is "Jewel" or "AbyssJewel" or "FishingRod"))
            return false;

        if (rolls.HasEldritchImplicit(item))
            return false;

        type = found;
        return true;
    }

    public Item? ApplySynthesisImplicits(ItemCatalog.BaseType type, Item item, SynthesisConfig cfg, Random rng, int? forceCount = null, ItemCatalog? catalog = null)
    {
        int ilvl = Math.Max(1, (int)item.ItemLevel);
        var pool = BuildSynthesisPool(type, ilvl, cfg);
        if (pool.Count == 0) return null;

        int desiredCount = forceCount ?? RollImplicitCount(cfg, rng);
        var chosen = PickSynthesisImplicits(pool, desiredCount, rng);
        if (chosen.Count == 0 || forceCount is int required && chosen.Count != required) return null;

        var implicits = new List<ItemMod>(chosen.Count);
        foreach (var c in chosen)
            implicits.Add(ModCatalogBridge.CreateSafeItemMod(c.Mod, ModSection.Implicit, rng, c.CustomRanges));

        var nonImplicits = item.Mods.Where(m => m.Section != ModSection.Implicit).ToList();
        if (forceCount is null && !cfg.KeepRegularAffixes && item.Rarity != ItemRarity.Unique)
        {
            nonImplicits.RemoveAll(m => m.Section == ModSection.Explicit);
            item = item with { Rarity = ItemRarity.Normal, NameWords = [] };
        }

        var result = item with { Synthesised = true, Mods = [.. implicits, .. nonImplicits] };
        return VaalCorruptionEngine.ReconcileImplicitSockets(catalog ?? Program.Items, type, result);
    }

    public int RollImplicitCount(SynthesisConfig cfg, Random rng)
    {
        int idx = VaalCorruptionEngine.PickWeightedIndex([cfg.Weight1Implicit, cfg.Weight2Implicits, cfg.Weight3Implicits], rng);
        return idx + 1;
    }

    public List<SynthesisPoolCandidate> BuildSynthesisPool(ItemCatalog.BaseType type, int itemLevel, SynthesisConfig cfg)
    {
        var ovMap = new Dictionary<string, PoolModOverride>(StringComparer.OrdinalIgnoreCase);
        foreach (var ov in cfg.PoolOverrides)
            if (!string.IsNullOrWhiteSpace(ov.ModId))
                ovMap[ov.ModId] = ov;

        var result = new List<SynthesisPoolCandidate>();

        // 1) All 1,349 native SynthesisImplicit* mods matching item tags & ilvl
        foreach (var native in _stockPools.GetValue(type, StockPool))
        {
            var stock = native.Mod;
            if (stock.Level > itemLevel || itemLevel > stock.MaxLevel) continue;
            if (!ovMap.TryGetValue(stock.Id, out var ov)) result.Add(native);
            else if (ov.Weight is not <= 0)
                result.Add(native with { Weight = ov.Weight ?? native.Weight, CustomRanges = ov.Ranges });
        }

        foreach (var rule in cfg.InjectedMods)
        {
            if (!rule.Enabled || rule.Weight <= 0 || itemLevel < rule.MinItemLevel) continue;
            if (!ModCatalogBridge.MatchesAnyCategory(type, rule.TargetCategories)) continue;
            var stock = _bridge.StockById(rule.ModId);
            if (stock is null) continue;
            result.Add(new SynthesisPoolCandidate(
                stock,
                rule.Weight,
                rule.Ranges is { Count: > 0 } ? rule.Ranges : null,
                Injected: true));
        }

        return result;
    }

    SynthesisPoolCandidate[] StockPool(ItemCatalog.BaseType type)
    {
        var result = new List<SynthesisPoolCandidate>();
        foreach (var entry in _bridge.SynthesisMods)
        {
            if (_bridge.StockById(entry.ModId) is not { } stock) continue;
            int weight = SynthesisWeights.Weight(stock, entry, type);
            if (weight > 0) result.Add(new(stock, weight, null, false));
        }
        return result.ToArray();
    }

    public static List<SynthesisPoolCandidate> PickSynthesisImplicits(
        IReadOnlyList<SynthesisPoolCandidate> pool,
        int count,
        Random rng)
    {
        var chosen = new List<SynthesisPoolCandidate>(count);
        var usedHashes = new HashSet<ushort>();
        var usedFamilies = new HashSet<int>();

        for (int n = 0; n < count; n++)
        {
            long total = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                var c = pool[i];
                if (c.Weight <= 0) continue;
                if (usedHashes.Contains(c.Mod.Hash)) continue;
                if (c.Mod.Families.Any(usedFamilies.Contains)) continue;
                total += c.Weight;
            }
            if (total <= 0) break;

            long pick = rng.NextInt64(total);
            SynthesisPoolCandidate? selected = null;
            for (int i = 0; i < pool.Count; i++)
            {
                var c = pool[i];
                if (c.Weight <= 0) continue;
                if (usedHashes.Contains(c.Mod.Hash)) continue;
                if (c.Mod.Families.Any(usedFamilies.Contains)) continue;
                selected = c;
                if (pick < c.Weight) break;
                pick -= c.Weight;
            }
            if (selected is null) break;
            chosen.Add(selected);
            usedHashes.Add(selected.Mod.Hash);
            foreach (int fam in selected.Mod.Families) usedFamilies.Add(fam);
        }

        return chosen;
    }

    internal static bool CanRerollSynthesised(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        SynthesisConfig cfg,
        out ItemCatalog.BaseType type)
    {
        type = null!;
        return item.Synthesised
            && IsSynthesisEligible(catalog, rolls, item, cfg, out type, allowAlreadySynthesised: true);
    }

    /// <summary>
    /// Clean /synth_reroll command: rerolls synthesis implicits on the Synthesised item currently held on cursor,
    /// spending configurable currency from the player's main backpack. Leaves Blessed Orb untouched.
    /// </summary>
    public async Task<string> RerollCursorSynthesisedAsync(Player player)
    {
        var cfg = _state.Current.Crafting.Synthesis;
        if (!cfg.Enabled || !cfg.AllowSynthRerollCommand)
            return "[balance-studio] /synth_reroll is disabled in Crafting & Pools settings.";

        var inv = Game.ItemsOf(player);
        var cursorItems = inv.Items(PlayerInventories.Cursor);
        if (cursorItems.Count == 0)
            return "[balance-studio] Hold a Synthesised item on your cursor first, then run /synth_reroll.";

        var held = cursorItems[0];
        var item = held.Item;
        if (!item.Synthesised)
            return "[balance-studio] The item on your cursor is not Synthesised.";
        if (item.Corrupted || item.Mirrored || item.Vestigial)
            return "[balance-studio] Corrupted or mirrored Synthesised items cannot be rerolled.";

        var catalog = Game.ItemsFor(player);
        var rolls = Game.RollsFor(player);
        if (!CanRerollSynthesised(catalog, rolls, item, cfg, out var type))
        {
            if (item.Rarity == ItemRarity.Unique && !cfg.AllowOnUniques)
                return "[balance-studio] Synthesis on Unique items is disabled in Crafting & Pools settings.";
            return "[balance-studio] This item is not eligible for Synthesis rerolling.";
        }

        var costBase = catalog.Find(cfg.RerollCurrencyId);
        if (costBase is null)
            return $"[balance-studio] Configured reroll currency '{cfg.RerollCurrencyId}' not found.";

        int needed = Math.Max(1, cfg.RerollCurrencyCost);
        int available = inv.Count(PlayerInventories.MainInventory, costBase.Hash);
        if (available < needed)
            return $"[balance-studio] Need {needed}× {costBase.Name} in your inventory (you have {available}).";

        var rng = Game.AreaRng(player);
        int currentImpCount = Math.Clamp(item.Mods.Count(m => m.Section == ModSection.Implicit), 1, 3);
        var rerolled = ApplySynthesisImplicits(type, item, cfg, rng, forceCount: currentImpCount, catalog: catalog);
        if (rerolled is null)
            return item.Sockets.Any(s => s.Gem is not null)
                ? "[balance-studio] No safe Synthesis reroll found. Remove socketed gems or jewels before retrying. No currency spent."
                : "[balance-studio] No eligible Synthesis implicits available for this base/ilvl.";

        // Spend currency from Main inventory
        var (updatedHeld, payment) = Saves.Atomically(() => TryReroll(inv, held, rerolled, costBase.Hash, needed));
        if (updatedHeld is null || payment is null)
            return "[balance-studio] Cursor or payment changed. No currency spent.";

        await Program.Send(player, InstanceItems.InventoryChange(
            PlayerInventories.InventoryId(PlayerInventories.MainInventory),
            inv.NextRevision(PlayerInventories.MainInventory),
            [.. payment.Removed, .. payment.Changed.Select(i => i.Id)],
            payment.Changed), "0x00bf /synth_reroll currency spend");

        await Program.Send(player, InstanceItems.InventoryChange(
            PlayerInventories.InventoryId(PlayerInventories.Cursor),
            inv.NextRevision(PlayerInventories.Cursor),
            [held.Id],
            [updatedHeld]), "0x00bf /synth_reroll cursor item");

        return $"[balance-studio] Rerolled {currentImpCount} Synthesis implicit(s) on {type.Name} (spent {needed}× {costBase.Name}).";
    }

    internal static (InventoryItem? Updated, PlayerInventories.Payment? Payment) TryReroll(
        PlayerInventories inv, InventoryItem held, Item rerolled, uint costHash, int cost)
    {
        // Pay verifies all stacks under the inventory lock and persists the cursor
        // change in the same save. A declined payment leaves the original cursor.
        if (cost < 1 || inv.Count(PlayerInventories.MainInventory, costHash) < cost) return default;
        var updated = inv.ChangeUnsaved(PlayerInventories.Cursor, held.Id,
            current => ReferenceEquals(current, held.Item) ? rerolled : current);
        if (updated is null || !ReferenceEquals(updated.Item, rerolled)) return default;
        var payment = inv.Pay(PlayerInventories.MainInventory, costHash, cost);
        if (payment is not null) return (updated, payment);
        inv.ChangeUnsaved(PlayerInventories.Cursor, held.Id, it => ReferenceEquals(it, rerolled) ? held.Item : it);
        return default;
    }

    static double ComputeMonsterChancePct(DropRoll roll, SpawnedMonster? m, SynthesisSourceChances src)
    {
        string varietyId = m?.Variety?.Id ?? roll.Monster.VarietyId ?? "";
        string areaId = roll.Player.Layout.Id;

        return MonsterChance(roll.Monster.Rarity,
            roll.Monster.Rarity == MonsterRarity.Unique && AtlasKeystoneMechanics.IsMapBoss(roll.Player, roll.Monster),
            varietyId, areaId, src);
    }

    internal static double MonsterChance(MonsterRarity rarity, bool mapBoss, string variety, string area, SynthesisSourceChances src) =>
        rarity switch
        {
            MonsterRarity.Unique when IsSynthesisBoss(variety, mapBoss ? area : "") => src.SynthesisBossPct,
            MonsterRarity.Unique => mapBoss ? src.MapBossPct : src.UniqueMobPct,
            MonsterRarity.Magic => src.MagicMobPct,
            MonsterRarity.Rare => src.RareMobPct,
            _ => src.NormalMobPct,
        };

    static bool IsSynthesisBoss(string varietyId, string areaId)
    {
        if (areaId.Contains("Synthesis", StringComparison.OrdinalIgnoreCase))
            return true;
        for (int i = 0; i < SynthesisBossMarkers.Length; i++)
            if (varietyId.Contains(SynthesisBossMarkers[i], StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}
