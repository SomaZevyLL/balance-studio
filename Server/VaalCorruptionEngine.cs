using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record VaalPoolCandidate(
    ModCatalog.Mod Mod,
    int Weight,
    IReadOnlyList<UniqueStatRange>? CustomRanges,
    bool Injected);

public sealed class VaalCorruptionEngine : IDisposable
{
    const int JewelDomain = 10;
    const int AbyssJewelDomain = 13;
    const string SacrificialGarb = "Metadata/Items/Armours/BodyArmours/BodyStrDexInt1";
    const string CrimsonJewel = "Metadata/Items/Jewels/JewelStr";
    const string ViridianJewel = "Metadata/Items/Jewels/JewelDex";
    const string CobaltJewel = "Metadata/Items/Jewels/JewelInt";

    static readonly ItemInfluence[] ClassicInfluences =
    [
        ItemInfluence.Shaper, ItemInfluence.Elder, ItemInfluence.Crusader,
        ItemInfluence.Redeemer, ItemInfluence.Hunter, ItemInfluence.Warlord,
    ];

    static readonly HashSet<string> ExcludedCorruptedUniqueJewels = new(StringComparer.OrdinalIgnoreCase)
    {
        "Forbidden Flame", "Forbidden Flesh", "Split Personality", "The Adorned",
        "Ancient Waystones", "Blood Sacrifice", "Combustibles",
        "Brittle Barrier", "Corrupted Energy", "Mutated Growth", "Vaal Sentencing",
        "Hungry Abyss", "Sacrificial Harvest", "Weight of Sin",
    };

    readonly BalanceStudioState _state;
    readonly ModCatalogBridge _bridge;
    readonly Action<string> _log;
    readonly ConditionalWeakTable<Item, object> _processedDrops = new();
    static readonly object Marker = new();

    public VaalCorruptionEngine(BalanceStudioState state, ModCatalogBridge bridge, Action<string> log)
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
        _subs.Add(GameEvents.CurrencyUse.Add(ownerId, OnCurrencyUse));
        _subs.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
    }

    Task OnCurrencyUse(CurrencyUseContext ctx)
    {
        var cfg = _state.Current.Crafting.Vaal;
        if (!cfg.Enabled) return Task.CompletedTask;

        var items = Game.ItemsFor(ctx.Player);
        if (items.ByHash(ctx.Currency.TypeHash) is not { } curType)
            return Task.CompletedTask;

        if (curType.Id is CurrencyEffects.VaalOrb or VaalCorruption.AltarCorrupt)
        {
            HandleVaalOrb(ctx, items, cfg);
            return Task.CompletedTask;
        }

        if (curType.Id == VaalCorruption.TempleCorrupt)
        {
            HandleDoubleCorrupt(ctx, items, cfg);
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }

    Item OnGroundItemPreparing(Player player, Item item)
    {
        var cfg = _state.Current.Crafting.Vaal;
        if (!cfg.Enabled || !cfg.ApplyToCorruptedDrops || !item.Corrupted || item.Mirrored || item.Vestigial)
            return item;
        if (_processedDrops.TryGetValue(item, out _))
            return item;
        _processedDrops.AddOrUpdate(item, Marker);

        var items = Game.ItemsFor(player);
        if (items.ByHash(item.TypeHash) is not { Supported: true, CanBeCorrupted: true } type)
            return item;
        if (item.Components.Contains("SkillGem") || item.Components.Contains("Flask") || item.Components.Contains("Tincture")
            || CurrencyEffects.IsMap(item, type))
            return item;
        if (!(type.Class is "Jewel" or "AbyssJewel" or "FishingRod" || type.CanBeMirrored))
            return item;

        // Only reroll corrupted implicits on items that already dropped with a corrupted implicit (GenType == 5)
        var corruptedIndices = new List<int>();
        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section == ModSection.Implicit && items.Mods.ByHash(m.Hash)?.GenerationType == ItemRolls.CorruptedImplicit)
                corruptedIndices.Add(i);
        }
        if (corruptedIndices.Count == 0) return item;

        var rolls = Game.RollsFor(player);
        var pool = BuildCombinedPool(rolls, type, Math.Max(1, (int)item.ItemLevel), item, cfg);
        if (pool.Count == 0) return item;

        var rng = Game.AreaRng(player);
        var mods = item.Mods.ToList();
        var usedHashes = new HashSet<ushort>();
        var usedFamilies = new HashSet<int>();

        foreach (int idx in corruptedIndices)
        {
            var picked = PickFromPool(pool, usedHashes, usedFamilies, rng);
            if (picked is null) continue;
            mods[idx] = ModCatalogBridge.CreateSafeItemMod(picked.Mod, ModSection.Implicit, rng, picked.CustomRanges);
            usedHashes.Add(picked.Mod.Hash);
            foreach (int fam in picked.Mod.Families) usedFamilies.Add(fam);
        }

        var updated = item with { Mods = mods };
        _processedDrops.AddOrUpdate(updated, Marker);
        return updated;
    }

    void HandleVaalOrb(CurrencyUseContext ctx, ItemCatalog items, VaalCorruptionConfig cfg)
    {
        var target = ctx.Target;
        if (target.Corrupted || target.Mirrored || target.Vestigial) return;
        if (items.ByHash(target.TypeHash) is not { Supported: true } type) return;

        if (target.Components.Contains("SkillGem"))
        {
            var gemRes = CorruptGemCustom(items, type, target, cfg.Gems, ctx.Random);
            if (gemRes is not null) ctx.Result = gemRes;
            return;
        }

        if (!target.Components.Contains("Mods") || !type.Components.Contains("Mods") || type.Unmodifiable || !target.Identified)
            return;

        // Let vanilla handle flasks, tinctures, maps
        if (target.Components.Contains("Tincture") || type.Class == "Tincture"
            || target.Components.Contains("Flask") || CurrencyEffects.IsMap(target, type))
            return;

        var rolls = Game.RollsFor(ctx.Player);
        var uniques = Game.UniquesFor(ctx.Player);

        if (type.Class is "Jewel" or "AbyssJewel")
        {
            if (!type.CanBeCorrupted) return;
            ctx.Result = CorruptJewelCustom(items, rolls, uniques, type, target, cfg, ctx.Random);
            return;
        }

        if ((type.CanBeMirrored || type.Class == "FishingRod") && type.CanBeCorrupted)
        {
            ctx.Result = CorruptEquipmentCustom(items, rolls, type, target, cfg, ctx.Random);
        }
    }

    void HandleDoubleCorrupt(CurrencyUseContext ctx, ItemCatalog items, VaalCorruptionConfig cfg)
    {
        var target = ctx.Target;
        if (target.Corrupted || target.Mirrored || target.Vestigial || !target.Identified
            || target.Sockets.Any(s => s.Gem is not null)
            || target.Components.Contains("SkillGem") || target.Components.Contains("Flask") || target.Components.Contains("Tincture")
            || !target.Components.Contains("Mods")
            || items.ByHash(target.TypeHash) is not { Supported: true } type || !type.Components.Contains("Mods")
            || type.Unmodifiable || !type.CanBeCorrupted || CurrencyEffects.IsMap(target, type)
            || !(type.Class is "Jewel" or "AbyssJewel" or "FishingRod" || type.CanBeMirrored))
            return;

        var rolls = Game.RollsFor(ctx.Player);
        var uniques = Game.UniquesFor(ctx.Player);
        var w = cfg.DoubleCorrupt;
        int outcome = PickWeightedIndex([w.TwoImplicits, w.AllWhiteSockets, w.InfluencedRare, w.Destroy], ctx.Random);

        switch (outcome)
        {
            case 0:
                if (target.Rarity == ItemRarity.Normal && type.Id == SacrificialGarb && uniques.Create("Shadowstitch", ctx.Random) is { } garb)
                {
                    ctx.Result = garb with
                    {
                        ItemLevel = target.ItemLevel,
                        Quality = target.Quality,
                        Sockets = target.Sockets,
                        Links = target.Links,
                        Corrupted = true,
                        Identified = true,
                        SkinTransferSource = target.SkinTransferSource,
                    };
                    return;
                }
                ctx.Result = ApplyTwoCorruptedImplicits(items, rolls, type, target, cfg, ctx.Random);
                return;

            case 1:
                ctx.Result = TurnAllSocketsWhite(target);
                return;

            case 2:
                ctx.Result = BrickToInfluencedRare(items, rolls, type, target, ctx.Random);
                return;

            default:
                ctx.Result = VaalCorruption.Destroyed;
                return;
        }
    }

    internal static Item? CorruptGemCustom(ItemCatalog catalog, ItemCatalog.BaseType type, Item item, VaalGemWeights w, Random rng)
    {
        if (catalog.Gem(type) is not { MaxLevel: > 0, Variants.Count: > 0 } gem) return null;
        var corrupted = item with { Corrupted = true };
        int level = gem.Level(item.GemExperience);

        if (w.HasAnyGuarantee)
        {
            if (w.GuaranteeLevelPlusOne)
            {
                int next = Math.Max(1, Math.Min(gem.MaxLevel + 1, level + 1));
                if (next != level)
                {
                    corrupted = corrupted with
                    {
                        GemExperience = next > gem.MaxLevel ? -1 : gem.ExperienceFor(next),
                    };
                    level = next;
                }
            }
            if (w.GuaranteeQuality23)
                corrupted = corrupted with { Quality = Math.Max(corrupted.Quality, (byte)23) };
            if (w.GuaranteeVaalGem)
                corrupted = TryConvertToVaalGem(catalog, gem, corrupted, level);
            return corrupted;
        }

        int outcome = PickWeightedIndex([w.NoChange, w.LevelChange, w.QualityChange, w.VaalGem], rng);
        switch (outcome)
        {
            case 1:
            {
                bool up = rng.NextDouble() * 100.0 < w.LevelUpChancePct;
                int next = Math.Max(1, Math.Min(gem.MaxLevel + 1, level + (up ? 1 : -1)));
                return next == level
                    ? corrupted
                    : corrupted with { GemExperience = next > gem.MaxLevel ? -1 : gem.ExperienceFor(next) };
            }
            case 2:
            {
                bool up = rng.NextDouble() * 100.0 < w.QualityUpChancePct;
                int delta = rng.Next(1, 11) * (up ? 1 : -1);
                return corrupted with { Quality = (byte)Math.Clamp(item.Quality + delta, 0, 23) };
            }
            case 3:
                return TryConvertToVaalGem(catalog, gem, corrupted, level);
            default:
                return corrupted;
        }
    }

    static Item TryConvertToVaalGem(ItemCatalog catalog, ItemCatalog.GemType gem, Item corrupted, int level)
    {
        if (!gem.IsVaal
            && gem.VaalBaseRow is int row && catalog.Row(row) is { Supported: true } vaalType
            && catalog.Gem(vaalType) is { MaxLevel: > 0 } vaalGem
            && vaalGem.Variants.FirstOrDefault(v => v.Creatable && v.Effect2 == gem.Variant(corrupted.GemVariant).Effect) is { } variant)
        {
            int vaalExp = vaalGem.Level(corrupted.GemExperience) == level
                ? corrupted.GemExperience
                : level > vaalGem.MaxLevel
                    ? -1
                    : vaalGem.ExperienceFor(level);
            return corrupted with
            {
                TypeHash = vaalType.Hash,
                Components = vaalType.Components,
                VisualIdentity = vaalType.VisualIdentity,
                GemVariant = variant.Index,
                GemExperience = vaalExp,
            };
        }
        return corrupted;
    }

    Item CorruptEquipmentCustom(ItemCatalog catalog, ItemRolls rolls, ItemCatalog.BaseType type, Item item, VaalCorruptionConfig cfg, Random rng)
    {
        var w = cfg.Equipment;
        int outcome = PickWeightedIndex([w.NoChange, w.WhiteSockets, w.Implicit, w.BrickRare], rng);
        return outcome switch
        {
            1 => TurnSomeSocketsWhite(item, rng),
            2 => ApplySingleCorruptedImplicit(catalog, rolls, type, item, cfg, rng),
            3 => BrickEquipmentToSixModRare(catalog, rolls, type, item, rng),
            _ => item with { Corrupted = true },
        };
    }

    Item CorruptJewelCustom(ItemCatalog catalog, ItemRolls rolls, UniqueCatalog uniques, ItemCatalog.BaseType type, Item item, VaalCorruptionConfig cfg, Random rng)
    {
        var w = cfg.Jewels;
        int outcome = PickWeightedIndex([w.NoChange, w.Implicit, w.BrickRare, w.VaalUnique], rng);
        switch (outcome)
        {
            case 1:
            {
                var pool = BuildCombinedPool(rolls, type, Math.Max(1, (int)item.ItemLevel), item, cfg);
                var picked = PickFromPool(pool, null, null, rng);
                if (picked is null) return item with { Corrupted = true };
                var rolled = ModCatalogBridge.CreateSafeItemMod(picked.Mod, ModSection.Implicit, rng, picked.CustomRanges);
                return ReplaceImplicits(item, rolled) with { Corrupted = true };
            }
            case 2:
            {
                var baseItem = PrepareForRareBrick(type, item);
                if (type.Cluster is { } cluster && !baseItem.Mods.Any(m => m.Section == ModSection.Enchant))
                    baseItem = baseItem with { Mods = [.. cluster.Roll(rng), .. baseItem.Mods] };
                if (rolls.Pool(type, baseItem).Count == 0) return item with { Corrupted = true };
                return rolls.Roll(baseItem, ItemRarity.Rare, rng, respectMetamods: true) with { Corrupted = true, Identified = true };
            }
            case 3:
                return TransformToCorruptedUniqueJewel(uniques, type, item, rng);
            default:
                return item with { Corrupted = true };
        }
    }

    static Item TurnSomeSocketsWhite(Item item, Random rng)
    {
        var eligible = new List<int>();
        for (int i = 0; i < item.Sockets.Count; i++)
            if (item.Sockets[i].Colour is not (SocketColour.White or SocketColour.Abyss))
                eligible.Add(i);

        if (eligible.Count == 0) return item with { Corrupted = true };

        // 1 white socket guaranteed, plus 10% chance for a 2nd, plus 10% of that for a 3rd (classic PoE)
        int count = 1;
        if (eligible.Count >= 2 && rng.Next(10) == 0)
        {
            count = 2;
            if (eligible.Count >= 3 && rng.Next(10) == 0)
                count = 3;
        }

        var sockets = item.Sockets.ToArray();
        for (int n = 0; n < count && eligible.Count > 0; n++)
        {
            int pick = rng.Next(eligible.Count);
            int idx = eligible[pick];
            eligible.RemoveAt(pick);
            sockets[idx] = sockets[idx] with { Colour = SocketColour.White };
        }
        return item with { Sockets = sockets, Corrupted = true };
    }

    static Item TurnAllSocketsWhite(Item item)
    {
        if (item.Sockets.Count == 0) return item with { Corrupted = true };
        var sockets = item.Sockets.ToArray();
        for (int i = 0; i < sockets.Length; i++)
            if (sockets[i].Colour != SocketColour.Abyss)
                sockets[i] = sockets[i] with { Colour = SocketColour.White };
        return item with { Sockets = sockets, Corrupted = true };
    }

    Item ApplySingleCorruptedImplicit(ItemCatalog catalog, ItemRolls rolls, ItemCatalog.BaseType type, Item item, VaalCorruptionConfig cfg, Random rng)
    {
        var pool = BuildCombinedPool(rolls, type, Math.Max(1, (int)item.ItemLevel), item, cfg);
        var picked = PickFromPool(pool, null, null, rng);
        if (picked is null) return item with { Corrupted = true };

        var chosen = ModCatalogBridge.CreateSafeItemMod(picked.Mod, ModSection.Implicit, rng, picked.CustomRanges);
        if (rolls.HasEldritchImplicit(item) || item.Mods.Count(m => m.Section == ModSection.Implicit) > 1)
        {
            var implicitIndices = new List<int>();
            for (int i = 0; i < item.Mods.Count; i++)
                if (item.Mods[i].Section == ModSection.Implicit)
                    implicitIndices.Add(i);

            var mods = item.Mods.ToList();
            if (implicitIndices.Count > 0)
                mods[implicitIndices[rng.Next(implicitIndices.Count)]] = chosen;
            else
                mods.Insert(0, chosen);
            return ReconcileImplicitSockets(catalog, type, item with { Mods = mods, Corrupted = true }) ?? item with { Corrupted = true };
        }
        return ReconcileImplicitSockets(catalog, type, ReplaceImplicits(item, chosen) with { Corrupted = true }) ?? item with { Corrupted = true };
    }

    Item ApplyTwoCorruptedImplicits(ItemCatalog catalog, ItemRolls rolls, ItemCatalog.BaseType type, Item item, VaalCorruptionConfig cfg, Random rng)
    {
        var pool = BuildCombinedPool(rolls, type, Math.Max(1, (int)item.ItemLevel), item, cfg);
        var chosen = new List<ItemMod>(2);
        var usedHashes = new HashSet<ushort>();
        var usedFamilies = new HashSet<int>();

        while (chosen.Count < 2)
        {
            var picked = PickFromPool(pool, usedHashes, usedFamilies, rng);
            if (picked is null) break;
            chosen.Add(ModCatalogBridge.CreateSafeItemMod(picked.Mod, ModSection.Implicit, rng, picked.CustomRanges));
            usedHashes.Add(picked.Mod.Hash);
            foreach (int fam in picked.Mod.Families) usedFamilies.Add(fam);
        }

        if (chosen.Count == 0) return item with { Corrupted = true };

        var implicits = Enumerable.Range(0, item.Mods.Count).Where(i => item.Mods[i].Section == ModSection.Implicit).ToList();
        if (implicits.Count > chosen.Count)
        {
            var mods = item.Mods.ToList();
            foreach (var mod in chosen)
            {
                int at = rng.Next(implicits.Count);
                mods[implicits[at]] = mod;
                implicits.RemoveAt(at);
            }
            return ReconcileImplicitSockets(catalog, type, item with { Mods = mods, Corrupted = true }) ?? item with { Corrupted = true };
        }

        var kept = item.Mods.Where(m => m.Section != ModSection.Implicit).ToList();
        kept.InsertRange(kept.FindLastIndex(m => m.Section == ModSection.Enchant) + 1, chosen);
        return ReconcileImplicitSockets(catalog, type, item with { Mods = kept, Corrupted = true }) ?? item with { Corrupted = true };
    }

    static Item BrickEquipmentToSixModRare(ItemCatalog catalog, ItemRolls rolls, ItemCatalog.BaseType type, Item item, Random rng)
    {
        var baseItem = PrepareForRareBrick(type, item);
        if (rolls.Pool(type, baseItem).Count == 0) return item with { Corrupted = true };
        var bricked = rolls.Roll(baseItem, ItemRarity.Rare, rng, respectMetamods: true);
        var max = rolls.RareMaxAffixes(bricked);
        int targetAffixes = max.Prefix + max.Suffix;
        while (bricked.Mods.Count(m => m.Section == ModSection.Explicit) < targetAffixes
            && rolls.AddAffix(bricked, max, rng, respectMetamods: true) is { } added)
            bricked = added;
        return RerollSockets(catalog, type, bricked, rng, maxLinkChance: true) with { Corrupted = true, Identified = true };
    }

    internal static Item BrickToInfluencedRare(ItemCatalog catalog, ItemRolls rolls, ItemCatalog.BaseType type, Item item, Random rng)
    {
        var baseItem = PrepareForRareBrick(type, item);
        if (type.Cluster is { } cluster && !baseItem.Mods.Any(m => m.Section == ModSection.Enchant))
            baseItem = baseItem with { Mods = [.. cluster.Roll(rng), .. baseItem.Mods] };
        if (!baseItem.Synthesised && baseItem.Influences == ItemInfluence.None && baseItem.FracturedCount == 0 && !rolls.HasEldritchImplicit(baseItem))
        {
            var open = ClassicInfluences.Where(i => rolls.TagsWith(type, i).Count > type.Tags.Count).ToArray();
            if (open.Length > 0) baseItem = baseItem with { Influences = open[rng.Next(open.Length)] };
        }
        if (rolls.Pool(type, baseItem).Count == 0) return item with { Corrupted = true };
        var rare = rolls.Roll(baseItem, ItemRarity.Rare, rng, respectMetamods: true);
        return RerollSockets(catalog, type, rare, rng, maxLinkChance: false) with { Identified = true, Corrupted = true };
    }

    static Item TransformToCorruptedUniqueJewel(UniqueCatalog uniques, ItemCatalog.BaseType type, Item item, Random rng)
    {
        if (type.Id is not (CrimsonJewel or ViridianJewel or CobaltJewel))
            return item with { Corrupted = true };
        var eligible = uniques.All
            .Where(d => d.Corrupted && !d.Mirrored && !d.EncounterOnly
                && d.BaseTypeId.Equals(type.Id, StringComparison.OrdinalIgnoreCase)
                && !d.Name.StartsWith("Replica ", StringComparison.Ordinal)
                && !ExcludedCorruptedUniqueJewels.Contains(d.Name))
            .ToList();
        if (eligible.Count == 0) return item with { Corrupted = true };
        var chosen = eligible[rng.Next(eligible.Count)];
        return uniques.Create(chosen, rng) is { } created
            ? created with { ItemLevel = item.ItemLevel, Corrupted = true, Identified = true }
            : item with { Corrupted = true };
    }

    /// <summary>
    /// Combines the native CorruptedImplicitPool with PoolOverrides and cross-domain InjectedMods
    /// without mutating injected mods' original Domain or Hash.
    /// </summary>
    public List<VaalPoolCandidate> BuildCombinedPool(
        ItemRolls rolls,
        ItemCatalog.BaseType type,
        int itemLevel,
        Item? item,
        VaalCorruptionConfig cfg)
    {
        int? domain = type.Class switch
        {
            "AbyssJewel" => AbyssJewelDomain,
            "Jewel" => JewelDomain,
            _ => null,
        };

        var ovMap = new Dictionary<string, PoolModOverride>(StringComparer.OrdinalIgnoreCase);
        foreach (var ov in cfg.PoolOverrides)
            if (!string.IsNullOrWhiteSpace(ov.ModId))
                ovMap[ov.ModId] = ov;

        var result = new List<VaalPoolCandidate>();
        var seenNativeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1) Native corrupted implicit pool
        var nativePool = rolls.CorruptedImplicitPool(type, itemLevel, domain, item);
        foreach (var (mod, nativeWeight) in nativePool)
        {
            seenNativeIds.Add(mod.Id);
            int w = nativeWeight;
            IReadOnlyList<UniqueStatRange>? customRanges = null;
            if (ovMap.TryGetValue(mod.Id, out var ov))
            {
                if (ov.Weight is int ow) w = ow;
                if (ov.Ranges is { Count: > 0 }) customRanges = ov.Ranges;
            }
            if (w <= 0) continue;
            result.Add(new VaalPoolCandidate(mod, w, customRanges, Injected: false));
        }

        // Also check if an override resurrected a native mod whose overlay weight was 0 or modified
        foreach (var (modId, ov) in ovMap)
        {
            if (seenNativeIds.Contains(modId) || ov.Weight is not > 0) continue;
            var stock = _bridge.StockById(modId);
            if (stock is null || stock.GenerationType != ItemRolls.CorruptedImplicit) continue;
            int expectedDomain = domain ?? type.ModDomain;
            if (stock.Domain != expectedDomain) continue;
            if (stock.Level > itemLevel || itemLevel > stock.MaxLevel) continue;
            if (stock.WeightFor(type.Tags) <= 0) continue;
            result.Add(new VaalPoolCandidate(stock, ov.Weight.Value, ov.Ranges is { Count: > 0 } ? ov.Ranges : null, Injected: false));
        }

        // 2) Cross-domain injected mods (e.g. Affliction Charms Domain=35, Synthesis, etc.)
        foreach (var rule in cfg.InjectedMods)
        {
            if (!rule.Enabled || rule.Weight <= 0 || itemLevel < rule.MinItemLevel) continue;
            if (!ModCatalogBridge.MatchesAnyCategory(type, rule.TargetCategories)) continue;
            var stock = _bridge.StockById(rule.ModId);
            if (stock is null) continue;
            result.Add(new VaalPoolCandidate(
                stock,
                rule.Weight,
                rule.Ranges is { Count: > 0 } ? rule.Ranges : null,
                Injected: true));
        }

        return result;
    }

    public static VaalPoolCandidate? PickFromPool(
        IReadOnlyList<VaalPoolCandidate> pool,
        HashSet<ushort>? usedHashes,
        HashSet<int>? usedFamilies,
        Random rng)
    {
        long total = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i];
            if (c.Weight <= 0) continue;
            if (usedHashes is not null && usedHashes.Contains(c.Mod.Hash)) continue;
            if (usedFamilies is not null && c.Mod.Families.Any(usedFamilies.Contains)) continue;
            total += c.Weight;
        }
        if (total <= 0) return null;

        long pick = rng.NextInt64(total);
        VaalPoolCandidate? last = null;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i];
            if (c.Weight <= 0) continue;
            if (usedHashes is not null && usedHashes.Contains(c.Mod.Hash)) continue;
            if (usedFamilies is not null && c.Mod.Families.Any(usedFamilies.Contains)) continue;
            last = c;
            if (pick < c.Weight) return c;
            pick -= c.Weight;
        }
        return last;
    }

    public static int PickWeightedIndex(ReadOnlySpan<double> weights, Random rng)
    {
        double total = 0;
        for (int i = 0; i < weights.Length; i++)
            if (weights[i] > 0 && double.IsFinite(weights[i]))
                total += weights[i];
        if (total <= 0) return 0;

        double roll = rng.NextDouble() * total;
        int lastPositive = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            double w = weights[i] > 0 && double.IsFinite(weights[i]) ? weights[i] : 0;
            if (w <= 0) continue;
            lastPositive = i;
            if (roll < w) return i;
            roll -= w;
        }
        return lastPositive;
    }

    static Item PrepareForRareBrick(ItemCatalog.BaseType type, Item item)
    {
        var mods = item.Rarity == ItemRarity.Unique
            ? item.Mods.Where(m => m.Section != ModSection.Hidden).ToArray()
            : item.Mods;
        return item with { VisualIdentity = type.VisualIdentity, Mods = mods, Foulborn = false };
    }

    static Item ReplaceImplicits(Item item, ItemMod implicitMod)
    {
        var kept = item.Mods.Where(m => m.Section != ModSection.Implicit).ToList();
        int insertAt = kept.FindLastIndex(m => m.Section == ModSection.Enchant) + 1;
        kept.Insert(insertAt, implicitMod);
        return item with { Mods = kept };
    }

    // Preserve surviving links and reject any change that would discard a socketed item.
    internal static Item? ReconcileImplicitSockets(ItemCatalog catalog, ItemCatalog.BaseType type, Item item)
    {
        if (item.Sockets.Count == 0) return item;
        var local = ItemModStats.Local(item, catalog.Mods);
        int eyes = Math.Clamp(local.GetValueOrDefault(Stat.LocalHasXAbyssSockets), 0, SocketLayout.MaximumSockets);
        int ordinary = type.HasOneSocket || type.Id == AbyssJewels.StygianVise
            ? Math.Clamp(local.GetValueOrDefault(Stat.LocalHasXSockets), 0, SocketLayout.MaximumSockets)
            : SocketLayout.MaximumSockets;
        if (local.ContainsKey(Stat.LocalCannotHaveNonAbyssalSockets)) ordinary = 0;
        if (local.ContainsKey(Stat.LocalHasNoSockets)) ordinary = eyes = 0;

        var sockets = new List<ItemSocket>(item.Sockets.Count);
        var links = new List<byte>();
        int cursor = 0;
        IReadOnlyList<byte> groups = item.Links is { Count: > 0 } existing ? existing : [(byte)item.Sockets.Count];
        foreach (byte size in groups)
        {
            int end = Math.Min(cursor + size, item.Sockets.Count);
            int kept = 0;
            while (cursor < end)
            {
                var socket = item.Sockets[cursor++];
                bool keep = socket.Colour == SocketColour.Abyss ? eyes-- > 0 : ordinary-- > 0;
                if (keep) { sockets.Add(socket); kept++; }
                else if (socket.Gem is not null) return null;
            }
            if (kept > 0) links.Add((byte)kept);
        }
        if (cursor != item.Sockets.Count) return null;
        if (sockets.Count == item.Sockets.Count) return item;
        return item with { Sockets = sockets, Links = sockets.Count == 0 || item.Links is not { Count: > 0 } ? null : links };
    }

    internal static Item RerollSockets(ItemCatalog catalog, ItemCatalog.BaseType type, Item bricked, Random rng, bool maxLinkChance)
    {
        if (bricked.Sockets.Any(s => s.Gem is not null)) return bricked;
        var local = ItemModStats.Local(bricked, catalog.Mods);
        if (!type.Components.Contains("Sockets") || local.ContainsKey(Stat.LocalHasNoSockets))
            return bricked with { Sockets = [], Links = null };
        if (type.Id == AbyssJewels.StygianVise) return AbyssJewels.StygianSockets(bricked, local);

        int capacity = Math.Clamp(CurrencyEffects.SocketCapacity(bricked, type), 0, SocketLayout.MaximumSockets);
        int eyes = Math.Clamp(local.GetValueOrDefault(Stat.LocalHasXAbyssSockets), 0, capacity);
        int fixedCount = Math.Clamp(local.GetValueOrDefault(Stat.LocalHasXSockets), 0, SocketLayout.MaximumSockets);
        int max = Math.Min(CurrencyEffects.MaximumSockets(bricked, type), SocketLayout.MaximumSockets);
        bool linked = local.GetValueOrDefault(Stat.LocalAllSocketsLinked) != 0;
        int normal;
        IReadOnlyList<ItemSocket>? dropped = null;
        IReadOnlyList<byte>? groups = null;
        if (local.ContainsKey(Stat.LocalCannotHaveNonAbyssalSockets)) normal = 0;
        else if (local.ContainsKey(Stat.LocalSixLinkedRandomSockets))
        {
            normal = Math.Max(0, Math.Min(6, capacity) - eyes);
            linked = true;
        }
        else if (fixedCount > 0 || type.HasOneSocket || capacity < 2)
            normal = Math.Min(fixedCount, SocketLayout.MaximumSockets - eyes);
        else if (maxLinkChance && max >= 2 && rng.Next(36) == 0)
        {
            normal = Math.Max(0, max - eyes);
            linked = true;
        }
        else
        {
            (dropped, groups) = catalog.DropSockets(type, bricked.ItemLevel, rng);
            normal = Math.Max(0, Math.Min(dropped.Count, max) - eyes);
            if (normal != dropped.Count) groups = null;
        }

        if (normal + eyes == 0) return bricked with { Sockets = [], Links = null };
        var requirements = catalog.Requirements(type);
        bool noWhite = local.ContainsKey(Stat.LocalSocketsCannotBeWhite);
        bool white = !noWhite && local.ContainsKey(Stat.LocalAllSocketsAreWhite);
        var sockets = new ItemSocket[normal + eyes];
        for (int i = 0; i < normal; i++)
        {
            var colour = white ? SocketColour.White : dropped is not null ? dropped[i].Colour
                : SocketColours.Roll(requirements, bricked.ItemLevel, bricked.Quality, rng, noWhite: noWhite);
            if ((noWhite && colour == SocketColour.White) || CurrencyEffects.ColourBanned(bricked, catalog.Mods, colour))
                colour = CurrencyEffects.AllowedColour(bricked, catalog.Mods, requirements, rng);
            sockets[i] = new(colour);
        }
        var links = new List<byte>();
        if (normal > 0)
        {
            if (linked) links.Add((byte)normal);
            else links.AddRange(groups ?? ItemCatalog.RollSocketLinks(normal, rng));
        }
        for (int i = normal; i < sockets.Length; i++)
        {
            sockets[i] = new(SocketColour.Abyss);
            links.Add(1);
        }
        return bricked with { Sockets = sockets, Links = links };
    }
}
