using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public enum AffixTierSource
{
    Drops,
    Crafting,
    Gamble,
}

/// <summary>
/// Enforces a configurable explicit affix tier window (e.g. T1–T3 at ilvl 80+) across
/// drops (<see cref="GameEvents.Drops"/>, <see cref="GameEvents.ChestDrops"/>, <see cref="GameEvents.GroundItemPreparing"/>),
/// currency crafting (<see cref="GameEvents.CurrencyCrafted"/>), and gold gambling (<see cref="GameEvents.Gambles"/>).
/// Preserves prefix/suffix sides and families, leaves uniques/flasks/quest/corrupted/fractured/crafted mods untouched,
/// and performs an immediate zero-allocation early exit when disabled.
/// </summary>
public sealed class AffixTierWindowEngine : IDisposable
{
    static readonly object SeenMarker = new();

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly List<IDisposable> _subscriptions = [];
    readonly ConditionalWeakTable<Item, object> _processed = new();
    int _disposed;

    public AffixTierWindowEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
    }

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _subscriptions.Add(GameEvents.Drops.Add(ownerId, OnDrops));
        _subscriptions.Add(GameEvents.ChestDrops.Add(ownerId, OnChestDrops));
        _subscriptions.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
        _subscriptions.Add(GameEvents.CurrencyCrafted.Add(ownerId, OnCurrencyCrafted));
        _subscriptions.Add(GameEvents.Gambles.Add(ownerId, OnGambles));
    }

    // 1) Monster kill drops (runs after LootBalanceHooks & ExcitingHooks transforms; disjoint from FullStackDropsEngine)
    internal void OnDrops(DropRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Exciting.AffixTierWindow;
        if (!cfg.Enabled || !cfg.ApplyToDrops) return;

        AttachTransform(roll);
    }

    void AttachTransform(DropRoll roll)
    {
        var player = roll.Player;
        roll.AddTransform(drops =>
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            var live = _state.Current.Exciting.AffixTierWindow;
            if (!live.Enabled || !live.ApplyToDrops) return;

            var rng = Game.AreaRng(player);
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                var updated = TryApplyDrop(player, d.Item, live, rng);
                if (!ReferenceEquals(updated, d.Item))
                    drops[i] = d with { Item = updated };
            }
        });
    }

    // 2) Chests, strongboxes, Vaal vessels
    void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Exciting.AffixTierWindow;
        if (!cfg.Enabled || !cfg.ApplyToDrops) return;

        var rng = Game.AreaRng(player);
        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            var updated = TryApplyDrop(player, d.Item, cfg, rng);
            if (!ReferenceEquals(updated, d.Item))
                drops[i] = d with { Item = updated };
        }
    }

    // 3) Remaining ground drops (league chests, Blight, Legion, Expedition, Delirium, Breach, etc.)
    Item OnGroundItemPreparing(Player player, Item item)
    {
        if (Volatile.Read(ref _disposed) != 0) return item;
        var cfg = _state.Current.Exciting.AffixTierWindow;
        if (!cfg.Enabled || !cfg.ApplyToDrops) return item;
        if (_processed.TryGetValue(item, out _)) return item;

        return TryApplyDrop(player, item, cfg, Game.AreaRng(player));
    }

    // Called by the preceding tree handler. Resolve both tier limits once, before lucky rolls.
    internal Item ApplyTreeDrop(ItemCatalog catalog, ItemRolls rolls, Item item, BreachRewardTuning tuning, Random rng)
    {
        var cfg = _state.Current.Exciting.AffixTierWindow;
        bool global = IsSourceEnabled(cfg, AffixTierSource.Drops) && item.ItemLevel >= cfg.MinItemLevel;
        if (tuning.RareMaxAffixTier > 0)
        {
            int max = global ? Math.Min(cfg.MaxTier, tuning.RareMaxAffixTier) : tuning.RareMaxAffixTier;
            cfg = new() { Enabled = true, MinItemLevel = 1, MinTier = global ? Math.Min(cfg.MinTier, max) : 1, MaxTier = max };
        }
        if (!_processed.TryGetValue(item, out _))
            item = ApplyToItem(catalog, rolls, item, cfg, AffixTierSource.Drops, rng);
        if (tuning.ExtraDivineRerolls > 0)
            item = BreachTreeEngine.Lucky(item, catalog.Mods, rolls, tuning.ExtraDivineRerolls, rng);
        _processed.AddOrUpdate(item, SeenMarker);
        return item;
    }

    internal void MarkProcessed(Item item) => _processed.AddOrUpdate(item, SeenMarker);

    Item TryApplyDrop(Player player, Item item, AffixTierWindowConfig cfg, Random rng)
    {
        if (_processed.TryGetValue(item, out _)) return item;
        _processed.AddOrUpdate(item, SeenMarker);

        var updated = ApplyToItem(Game.ItemsFor(player), Game.RollsFor(player), item, cfg, AffixTierSource.Drops, rng);
        if (!ReferenceEquals(updated, item))
            _processed.AddOrUpdate(updated, SeenMarker);
        return updated;
    }

    // 4) Currency crafting (pure and deterministic with ctx.Random so Hinekora's Lock previews agree)
    void OnCurrencyCrafted(CurrencyCraftedContext ctx)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Exciting.AffixTierWindow;
        if (!cfg.Enabled || !cfg.ApplyToCrafting || ctx.Result.Foreseeing
            || Game.ItemsFor(ctx.Player).ByHash(ctx.CurrencyTypeHash)?.Id == CurrencyEffects.HinekorasLock) return;

        var updated = ApplyToCraftedItem(
            Game.ItemsFor(ctx.Player),
            Game.RollsFor(ctx.Player),
            ctx.Before,
            ctx.Result,
            cfg,
            ctx.Random);
        if (!ReferenceEquals(updated, ctx.Result))
            ctx.Result = updated;
    }

    // 5) Gold gambling (Faustus and all NPC gamblers using GameEvents.Gambles; never alters offer.Gold)
    void OnGambles(GambleWindow window)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.Exciting.AffixTierWindow;
        if (!cfg.Enabled || !cfg.ApplyToGamble) return;

        var player = window.Player;
        var offers = window.Offers;
        for (int i = 0; i < offers.Count; i++)
        {
            var offer = offers[i];
            if (offer?.Roll is null) continue;
            var originalRoll = offer.Roll;
            offers[i] = offer with
            {
                Roll = rng =>
                {
                    var rolled = originalRoll(rng);
                    if (rolled is null || Volatile.Read(ref _disposed) != 0) return rolled;
                    var live = _state.Current.Exciting.AffixTierWindow;
                    if (!live.Enabled || !live.ApplyToGamble) return rolled;
                    return ApplyToItem(Game.ItemsFor(player), Game.RollsFor(player), rolled, live, AffixTierSource.Gamble, rng);
                },
            };
        }
    }

    internal static bool IsSourceEnabled(AffixTierWindowConfig? cfg, AffixTierSource source) =>
        cfg is { Enabled: true } && source switch
        {
            AffixTierSource.Drops => cfg.ApplyToDrops,
            AffixTierSource.Crafting => cfg.ApplyToCrafting,
            AffixTierSource.Gamble => cfg.ApplyToGamble,
            _ => false,
        };

    internal static bool IsEligibleBase(ItemCatalog.BaseType type, Item item)
    {
        if (type.Quest is not null || type.MaxStack > 1) return false;
        if (!type.Components.Contains("Mods")) return false;
        if (type.Components.Contains("Flask")
            || type.Components.Contains("Tincture")
            || type.Components.Contains("Map")
            || type.Components.Contains("MapKey")
            || type.Components.Contains("SkillGem"))
            return false;

        string cls = type.Class ?? "";
        if (cls is "QuestItem" or "LifeFlask" or "ManaFlask" or "HybridFlask" or "UtilityFlask"
            or "Tincture" or "Map" or "MapFragment" or "VaultKey" or "DivinationCard"
            or "StackableCurrency" or "DelveStackableSocketableCurrency")
            return false;

        if (cls is "Jewel" or "AbyssJewel"
            && (type.Id.Contains("PassiveTreeExpansion", StringComparison.OrdinalIgnoreCase)
                || type.Id.Contains("Timeless", StringComparison.OrdinalIgnoreCase)
                || ClusterJewels.ThemeOf(type, item) is not null))
            return false;

        return true;
    }

    /// <summary>
    /// Determines which explicit mod indices in <paramref name="result"/> were newly rolled by a currency craft.
    /// Returns an empty set to skip non-rolling/removal orbs (Wisdom, Divine, Blessed, Annul, Scour, sockets),
    /// a non-empty set for additive orbs (Augmentation, Regal, Exalted), or <c>null</c> for full rerolls
    /// (Chaos, Alchemy, Alteration, Transmutation, Essence, etc.) where every non-fractured explicit is eligible.
    /// </summary>
    internal static HashSet<int>? DetermineCraftedModIndices(Item before, Item result)
    {
        int beforeExpCount = 0;
        int resultExpCount = 0;
        for (int i = 0; i < before.Mods.Count; i++)
            if (before.Mods[i].Section == ModSection.Explicit) beforeExpCount++;
        for (int i = 0; i < result.Mods.Count; i++)
            if (result.Mods[i].Section == ModSection.Explicit) resultExpCount++;

        if (resultExpCount == 0) return [];
        if (beforeExpCount == 0) return null; // Normal -> Magic/Rare (every explicit is new)

        var beforeCounts = new Dictionary<ushort, int>(beforeExpCount);
        for (int i = 0; i < before.Mods.Count; i++)
        {
            var m = before.Mods[i];
            if (m.Section != ModSection.Explicit) continue;
            beforeCounts[m.Hash] = beforeCounts.GetValueOrDefault(m.Hash) + 1;
        }

        var resultCounts = new Dictionary<ushort, int>(resultExpCount);
        for (int i = 0; i < result.Mods.Count; i++)
        {
            var m = result.Mods[i];
            if (m.Section != ModSection.Explicit) continue;
            resultCounts[m.Hash] = resultCounts.GetValueOrDefault(m.Hash) + 1;
        }

        // Exact same explicit mod hashes (e.g. Wisdom Scroll, Divine Orb, Blessed Orb, sockets/links/colours, Vaal no-change).
        if (before.Rarity == result.Rarity && beforeExpCount == resultExpCount && beforeCounts.Count == resultCounts.Count)
        {
            bool identical = true;
            foreach (var (hash, count) in beforeCounts)
            {
                if (resultCounts.GetValueOrDefault(hash) != count)
                {
                    identical = false;
                    break;
                }
            }
            if (identical) return [];
        }

        // Pure removal (e.g. Orb of Annulment / Scouring): every remaining explicit hash already existed.
        bool allResultInBefore = true;
        foreach (var (hash, count) in resultCounts)
        {
            if (beforeCounts.GetValueOrDefault(hash) < count)
            {
                allResultInBefore = false;
                break;
            }
        }
        if (allResultInBefore) return [];

        // Additive craft (e.g. Augmentation, Regal, Exalted): all prior explicit hashes survived; window only newly added ones.
        bool allBeforeInResult = true;
        foreach (var (hash, count) in beforeCounts)
        {
            if (resultCounts.GetValueOrDefault(hash) < count)
            {
                allBeforeInResult = false;
                break;
            }
        }
        if (allBeforeInResult)
        {
            var remainingBefore = new Dictionary<ushort, int>(beforeCounts);
            var added = new HashSet<int>(resultExpCount - beforeExpCount + 1);
            for (int i = 0; i < result.Mods.Count; i++)
            {
                var m = result.Mods[i];
                if (m.Section != ModSection.Explicit) continue;
                int prev = remainingBefore.GetValueOrDefault(m.Hash);
                if (prev > 0) remainingBefore[m.Hash] = prev - 1;
                else added.Add(i);
            }
            return added;
        }

        // Full reroll (e.g. Chaos, Alchemy, Alteration, Essence, Awakener's Orb).
        return null;
    }

    internal static Item ApplyToCraftedItem(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item before,
        Item result,
        AffixTierWindowConfig? cfg,
        Random rng)
    {
        if (!IsSourceEnabled(cfg, AffixTierSource.Crafting)) return result;
        int minIlvl = Math.Clamp(cfg!.MinItemLevel, AffixTierWindowConfig.MinAllowedItemLevel, AffixTierWindowConfig.MaxAllowedItemLevel);
        if (result.ItemLevel < minIlvl || result.Rarity is not (ItemRarity.Magic or ItemRarity.Rare))
            return result;
        if (result.Corrupted || result.Mirrored || result.Vestigial)
            return result;

        var onlyIndices = DetermineCraftedModIndices(before, result);
        if (onlyIndices is { Count: 0 }) return result;

        return ApplyCore(catalog, rolls, result, cfg, rng, onlyIndices);
    }

    internal static Item ApplyToCraftedIndices(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        AffixTierWindowConfig? cfg,
        Random rng,
        HashSet<int> onlyModIndices)
    {
        if (!IsSourceEnabled(cfg, AffixTierSource.Crafting) || onlyModIndices.Count == 0)
            return item;
        int minIlvl = Math.Clamp(cfg!.MinItemLevel, AffixTierWindowConfig.MinAllowedItemLevel, AffixTierWindowConfig.MaxAllowedItemLevel);
        if (item.ItemLevel < minIlvl || item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare))
            return item;
        if (item.Corrupted || item.Mirrored || item.Vestigial)
            return item;

        return ApplyCore(catalog, rolls, item, cfg, rng, onlyModIndices);
    }

    internal static Item ApplyToItem(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        AffixTierWindowConfig? cfg,
        AffixTierSource source,
        Random rng)
    {
        if (!IsSourceEnabled(cfg, source)) return item;
        return ApplyCore(catalog, rolls, item, cfg!, rng, onlyModIndices: null);
    }

    internal static bool OutsideRollRange(ItemMod rolled, ModCatalog.Mod definition, UniqueCatalog.StatRoll? own = null)
    {
        if (rolled.Values.Count != definition.Stats.Count) return true;
        for (int i = 0; i < rolled.Values.Count; i++)
        {
            var (min, max) = own?.Invoke(definition, rolled.Section, i) ?? definition.RangeAt(i);
            if (rolled.Values[i] < Math.Min(min, max) || rolled.Values[i] > Math.Max(min, max)) return true;
        }
        return false;
    }

    static Item ApplyCore(
        ItemCatalog catalog,
        ItemRolls rolls,
        Item item,
        AffixTierWindowConfig cfg,
        Random rng,
        HashSet<int>? onlyModIndices)
    {
        int minIlvl = Math.Clamp(cfg.MinItemLevel, AffixTierWindowConfig.MinAllowedItemLevel, AffixTierWindowConfig.MaxAllowedItemLevel);
        int minTier = Math.Clamp(cfg.MinTier, AffixTierWindowConfig.MinAllowedTier, AffixTierWindowConfig.MaxAllowedTier);
        int maxTier = Math.Clamp(cfg.MaxTier, minTier, AffixTierWindowConfig.MaxAllowedTier);

        if (item.ItemLevel < minIlvl) return item;
        if (item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare)) return item;
        if (item.Corrupted || item.Mirrored || item.Vestigial) return item;
        if (catalog.ByHash(item.TypeHash) is not { Supported: true, Unmodifiable: false } type) return item;
        if (!IsEligibleBase(type, item)) return item;

        IReadOnlyList<(ModCatalog.Mod Mod, int Weight)>? available = null;
        ItemMod[]? updatedMods = null;
        int explicitSeen = 0;

        for (int i = 0; i < item.Mods.Count; i++)
        {
            var mod = item.Mods[i];
            if (mod.Section != ModSection.Explicit) continue;
            bool isFractured = explicitSeen++ < item.FracturedCount;
            if (isFractured) continue;
            if (onlyModIndices is not null && !onlyModIndices.Contains(i)) continue;

            if (catalog.Mods.ByHash(mod.Hash) is not { Families.Count: > 0 } current) continue;
            if (current.GenerationType is not (ItemRolls.Prefix or ItemRolls.Suffix)) continue;
            if (current.Domain != type.ModDomain || current.EssenceOnly) continue;
            if (OutsideRollRange(mod, current)) continue; // Empowered or custom roll

            available ??= rolls.Pool(type, item);
            if (available.Count == 0) return item;

            if (!TryPickWindowedReplacement(available, current, minTier, maxTier, rng, out var replacement))
                continue;

            updatedMods ??= item.Mods.ToArray();
            updatedMods[i] = replacement.Roll(ModSection.Explicit, rng);
        }

        if (updatedMods is null) return item;
        return StatBounds.SanitizeItemBounds(catalog, item with { Mods = updatedMods, RequiredLevel = null });
    }

    internal static List<(ModCatalog.Mod Mod, int Weight)> FamilyOf(
        IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> available,
        ModCatalog.Mod current)
    {
        var list = new List<(ModCatalog.Mod Mod, int Weight)>();
        for (int i = 0; i < available.Count; i++)
        {
            var entry = available[i];
            var m = entry.Mod;
            if (m.Domain == current.Domain
                && !m.EssenceOnly
                && m.GenerationType == current.GenerationType
                && m.ModType == current.ModType
                && m.Families.SequenceEqual(current.Families))
            {
                list.Add(entry);
            }
        }
        list.Sort((a, b) =>
        {
            int cmp = b.Mod.Level.CompareTo(a.Mod.Level);
            return cmp != 0 ? cmp : b.Mod.Row.CompareTo(a.Mod.Row);
        });
        return list;
    }

    /// <summary>
    /// Computes the 1-based eligible tier rank (T1 = highest Level available in the item's pool),
    /// or 0 if the modifier does not belong to the item's native roll pool.
    /// </summary>
    internal static int TierOfMod(IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> available, ModCatalog.Mod current)
    {
        var family = FamilyOf(available, current);
        if (family.Count == 0 || !family.Any(e => e.Mod.Hash == current.Hash))
            return 0;

        var levels = DistinctLevelsDescending(family);
        int idx = levels.IndexOf(current.Level);
        return idx >= 0 ? idx + 1 : 0;
    }

    static List<int> DistinctLevelsDescending(List<(ModCatalog.Mod Mod, int Weight)> sortedDescFamily)
    {
        var levels = new List<int>(sortedDescFamily.Count);
        for (int i = 0; i < sortedDescFamily.Count; i++)
        {
            int lvl = sortedDescFamily[i].Mod.Level;
            if (levels.Count == 0 || levels[^1] != lvl)
                levels.Add(lvl);
        }
        return levels;
    }

    static bool TryPickWindowedReplacement(
        IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> available,
        ModCatalog.Mod current,
        int minTier,
        int maxTier,
        Random rng,
        out ModCatalog.Mod replacement)
    {
        replacement = current;
        var family = FamilyOf(available, current);
        if (family.Count <= 1) return false;

        bool foundInPool = false;
        for (int i = 0; i < family.Count; i++)
        {
            if (family[i].Mod.Hash == current.Hash)
            {
                foundInPool = true;
                break;
            }
        }
        if (!foundInPool) return false;

        var levels = DistinctLevelsDescending(family);
        if (levels.Count <= 1) return false;

        int currentIdx = levels.IndexOf(current.Level);
        if (currentIdx < 0) return false;

        int minIdx = Math.Clamp(minTier - 1, 0, levels.Count - 1);
        int maxIdx = Math.Clamp(maxTier - 1, minIdx, levels.Count - 1);
        if (currentIdx >= minIdx && currentIdx <= maxIdx)
            return false; // Already inside [minTier..maxTier]

        int highestAllowedLevel = levels[minIdx];
        int lowestAllowedLevel = levels[maxIdx];

        var candidates = new List<(ModCatalog.Mod Mod, int Weight)>(family.Count);
        long totalWeight = 0;
        for (int i = 0; i < family.Count; i++)
        {
            var entry = family[i];
            if (entry.Mod.Level <= highestAllowedLevel && entry.Mod.Level >= lowestAllowedLevel)
            {
                candidates.Add(entry);
                if (entry.Weight > 0) totalWeight += entry.Weight;
            }
        }
        if (candidates.Count == 0) return false;

        if (totalWeight > 0)
        {
            long pick = rng.NextInt64(totalWeight);
            ModCatalog.Mod? last = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c.Weight <= 0) continue;
                last = c.Mod;
                if (pick < c.Weight)
                {
                    replacement = c.Mod;
                    return true;
                }
                pick -= c.Weight;
            }
            if (last is not null)
            {
                replacement = last;
                return true;
            }
        }

        replacement = candidates[rng.Next(candidates.Count)].Mod;
        return true;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        for (int i = 0; i < _subscriptions.Count; i++)
        {
            try { _subscriptions[i].Dispose(); }
            catch (Exception ex) { _log($"[affix-tier-window] failed to dispose subscription: {ex.Message}"); }
        }
        _subscriptions.Clear();
        _processed.Clear();
    }
}
