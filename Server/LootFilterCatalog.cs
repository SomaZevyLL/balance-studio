using System.Collections;
using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using GameServer.Core;
namespace BalanceStudio;

internal static class LootFilterCatalog
{
    static readonly ConditionalWeakTable<ClientTable, FrozenSet<string>> ValidBasesCache = new();
    static readonly ConditionalWeakTable<ClientTable, FrozenDictionary<string, string>> ClassMapCache = new();

    static readonly FrozenDictionary<string, string> FallbackClassMap = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Map"] = "Maps",
        ["MapKey"] = "Maps",
        ["Active Skill Gem"] = "Skill Gems",
        ["Support Skill Gem"] = "Support Gems",
        ["AtlasRelic"] = "Idols",
        ["BrequelFruit"] = "Wombgifts",
        ["NecropolisPack"] = "Embers of the Allflame",
        ["DeepwaterChart"] = "Chart",
        ["CocoonedItem"] = "Enshrouded Items",
        ["CursedDucat"] = "Cursed Ducat",
        ["AnimalCharm"] = "Charms",
        ["ExpeditionLogbook"] = "Expedition Logbooks",
        ["HeistContract"] = "Contracts",
        ["HeistBlueprint"] = "Blueprints",
        ["HeistObjective"] = "Heist Targets",
        ["ItemisedSanctum"] = "Sanctum Research",
        ["QuestItem"] = "Quest Items",
        ["LabyrinthItem"] = "Labyrinth Items",
        ["LabyrinthMapItem"] = "Labyrinth Map Items",
        ["LabyrinthTrinket"] = "Labyrinth Trinkets",
        ["VaultKey"] = "Vault Keys",
        ["DivinationCard"] = "Divination Cards",
        ["StackableCurrency"] = "Stackable Currency",
        ["Currency"] = "Currency",
        ["MapFragment"] = "Map Fragments",
        ["MiscMapItem"] = "Misc Map Items",
        ["Incubator"] = "Incubators",
        ["IncubatorStackable"] = "Incubators",
        ["Jewel"] = "Jewels",
        ["AbyssJewel"] = "Abyss Jewels",
        ["Tincture"] = "Tinctures",
        ["LifeFlask"] = "Life Flasks",
        ["ManaFlask"] = "Mana Flasks",
        ["HybridFlask"] = "Hybrid Flasks",
        ["UtilityFlask"] = "Utility Flasks",
        ["UtilityFlaskCritical"] = "Critical Utility Flasks",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    internal static IReadOnlyDictionary<string, string> ClassMap()
    {
        if (ClientTables.TableOrNull("ItemClasses") is not { } table) return FallbackClassMap;
        return ClassMapCache.GetValue(table, static t =>
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < t.Count; i++)
            {
                if (t[i].IntOrNull("ItemClassCategory") is null) continue;
                string? id = t[i].TextOrNull("Id");
                string? name = t[i].TextOrNull("Name");
                if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name))
                    map[id!] = name!;
            }
            return map.ToFrozenDictionary(StringComparer.Ordinal);
        });
    }

    internal static string ResolveClassName(string? classId)
    {
        if (string.IsNullOrWhiteSpace(classId)) return "";
        return ClassMap().TryGetValue(classId, out var name) ? name : classId;
    }

    internal static bool IsUsableBaseName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name != "..." && !name.Any(char.IsControl);

    // Cached per in-memory BaseItemTypes table; returns null while client.db is not yet loaded.
    internal static IReadOnlySet<string>? ValidBaseTypes()
    {
        if (ClientTables.TableOrNull("BaseItemTypes") is not { } table) return null;
        return ValidBasesCache.GetValue(table, static t =>
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var classes = ClientTables.TableOrNull("ItemClasses");
            for (int i = 0; i < t.Count; i++)
            {
                if (classes is not null && (t[i].IntOrNull("ItemClassesKey") is not int key
                    || classes.Row(key)?.IntOrNull("ItemClassCategory") is null)) continue;
                string? name = t[i].TextOrNull("Name");
                if (IsUsableBaseName(name)) names.Add(name!);
            }
            return names.ToFrozenSet(StringComparer.Ordinal);
        });
    }

    internal static bool IsValidBaseType(string? name, IReadOnlySet<string>? valid) =>
        IsUsableBaseName(name) && (valid is null || valid.Contains(name!));

    // A missing published weight (e.g. encounter-only) is not an explicit disable.
    static int Rank(double weight) =>
        weight switch { <= 0 => 3, <= .1 => 0, <= 1 => 1, <= 10 => 2, <= 100 => 3, _ => 4 };

    static int MapAutoTier(ItemCatalog.BaseType b)
    {
        if (b.Class == "MapKey")
        {
            if (b.Id is "Metadata/Items/Maps/MapKeyNightmareBoss"
                or "Metadata/Items/Maps/MapKeyReliquary"
                or "Metadata/Items/Maps/MapKeyShaperGuardian"
                or "Metadata/Items/Maps/MapKeyVaalTemple"
                or "Metadata/Items/Maps/MapKeyTier16")
                return 0;
            if (b.DropLevel >= 78) // Tier 11-15 red maps
                return 1;
            return 2;
        }
        return b.Class switch
        {
            "ExpeditionLogbook" or "HeistBlueprint" => 1,
            "HeistContract" or "ItemisedSanctum" => 2,
            _ => 2,
        };
    }

    static int LeagueAutoTier(ItemCatalog.BaseType b) => b.Class switch
    {
        "CursedDucat" => 0,
        "CocoonedItem" or "DeepwaterChart" => 1,
        "AtlasRelic" => b.DropLevel >= 75 ? 1 : 2,
        "BrequelFruit" => b.Id.Contains("Unique", StringComparison.OrdinalIgnoreCase)
            || b.Id.Contains("Misc", StringComparison.OrdinalIgnoreCase) ? 1 : 2,
        "NecropolisPack" => 2,
        _ => 2,
    };

    static bool IsLeague329Class(string itemClass) => itemClass is
        "AtlasRelic" or "BrequelFruit" or "NecropolisPack" or "DeepwaterChart"
        or "CocoonedItem" or "CursedDucat" or "Incubator" or "IncubatorStackable"
        or "Leaguestone" or "MetamorphosisDNA";

    // Client names, with local bands T0/T1/T2 for chase, premium and useful drops.
    // Keep encounter-only items independent of missing/zero world drop weights.
    static int SupplyTier(string id, string basis, int fallback)
    {
        if (id.StartsWith("Metadata/Items/MapFragments/CurrencyUberBossKey", StringComparison.Ordinal)) return 0;
        if (id.StartsWith("Metadata/Items/MapFragments/CurrencyUberElderFragment", StringComparison.Ordinal)) return 1;
        if (id.StartsWith("Metadata/Items/Currency/Astrolabe", StringComparison.Ordinal)) return 1;
        if (id.StartsWith("Metadata/Items/Currency/KalguuranRune", StringComparison.Ordinal))
            return basis is "Power Rune" or "Time Rune" ? 1 : 2;
        if (id.StartsWith("Metadata/Items/Currency/AncestralTattoo", StringComparison.Ordinal))
            return basis.StartsWith("Forbidden Tattoo", StringComparison.Ordinal) ? 0 : 2;
        if (basis.StartsWith("Runegraft of ", StringComparison.Ordinal))
            return basis is "Runegraft of Gemcraft" or "Runegraft of the Angler" or "Runegraft of the Fortress"
                or "Runegraft of the Soulwick" or "Runegraft of the Warp" or "Runegraft of Treachery" ? 0 : 2;
        return basis switch
        {
            "Foulborn Exalted Orb" or "Omen of Fortune" or "Omen of Connections"
                or "Allflame Ember of Kulemak" or "Allflame Ember of the Ethereal"
                or "Ambush Scarab of Containment" or "Domination Scarab of Terrors"
                or "Essence Scarab of Calcification" or "Horned Scarab of Bloodlines"
                or "Horned Scarab of Pandemonium" or "Horned Scarab of Preservation" => 0,
            "Foulborn Regal Orb" or "Omen of Amelioration" or "Omen of Trichromatism"
                or "Allflame Ember of the Gilded" or "Blight Scarab of Blooming"
                or "Cartography Scarab of Risk" or "Divination Scarab of Pilfering"
                or "Harvest Scarab of Cornucopia" or "Harvest Scarab of Doubling" => 1,
            "Omen of Brilliance" or "Omen of the Jeweller" or "Foulborn Orb of Augmentation" => 2,
            _ when basis.StartsWith("Horned Scarab", StringComparison.Ordinal) => 1,
            _ when basis.StartsWith("Allflame Ember of ", StringComparison.Ordinal) => 3,
            _ => fallback,
        };
    }

    static int CurrencyTier(string basis, int fallback) => basis switch
    {
        "Mirror of Kalandra" or "Hinekora's Lock" or "Mirror Shard" or "Fracturing Orb" => 0,
        "Divine Orb" or "Exalted Orb" or "Reflecting Mist" or "Tainted Divine Teardrop"
            or "Veiled Exalted Orb" or "Orb of Conflict" or "Tailoring Orb" or "Tempering Orb"
            or "Sacred Orb" or "Orb of Annulment" or "Orb of Dominance" or "Fracturing Shard"
            or "Awakener's Orb" or "Hunter's Exalted Orb" or "Redeemer's Exalted Orb"
            or "Crusader's Exalted Orb" or "Warlord's Exalted Orb" or "Shaper's Exalted Orb"
            or "Elder's Exalted Orb" => 1,
        "Chaos Orb" or "Veiled Chaos Orb" or "Eldritch Chaos Orb" or "Eldritch Exalted Orb"
            or "Eldritch Orb of Annulment" or "Ancient Orb" or "Vaal Orb" or "Orb of Unmaking"
            or "Orb of Remembrance" or "Orb of Unravelling" or "Orb of Intention" => 2,
        "Regal Orb" or "Orb of Scouring" or "Orb of Regret" or "Gemcutter's Prism"
            or "Cartographer's Chisel" or "Orb of Fusing" or "Blessed Orb"
            or "Enkindling Orb" or "Instilling Orb" => 3,
        "Orb of Alchemy" or "Orb of Binding" or "Orb of Horizons" or "Chromatic Orb"
            or "Jeweller's Orb" or "Orb of Chance" => 4,
        "Orb of Alteration" or "Glassblower's Bauble" => 5,
        "Armourer's Scrap" or "Blacksmith's Whetstone" or "Engineer's Orb" => 6,
        "Orb of Transmutation" => 7,
        "Orb of Augmentation" => 8,
        "Portal Scroll" or "Transmutation Shard" or "Alteration Shard" or "Alchemy Shard"
            or "Binding Shard" or "Engineer's Shard" or "Horizon Shard" => 9,
        "Scroll of Wisdom" or "Scroll Fragment" => 10,
        _ => fallback,
    };

    internal static FilterRow Weighted(string id, string name, string basis, string group, double stock,
        LootBalanceConfig cfg)
    {
        bool unique = group == "unique";
        if (!unique && group is not ("currency" or "card" or "scarab"))
            return new(id, name, basis, group, stock, Rank(stock));

        // A filter has no drop-source context. Match the global weight on the unique card.
        double factor = unique ? cfg.UniqueWeights.GetValueOrDefault(id)?.GlobalFactor ?? 1
            : cfg.ItemWeights.GetValueOrDefault(id, 1);
        double boost = LootCatalogBridge.TierMult(group, stock, cfg.TierBoosts);
        double value = stock * factor * boost;
        int original = unique ? LootCatalogBridge.TierIndex(stock) ?? Rank(stock)
            : SupplyTier(id, basis, group == "currency" ? CurrencyTier(basis, Rank(stock)) : Rank(stock));
        int tier = original;
        if (factor == 0 || boost == 0) tier = FilterRow.Off;
        else if (value > 0 && value != stock)
        {
            // Preserve curated currency/supply tiers. One decade in relative weight moves one band.
            if (unique)
            {
                tier = LootCatalogBridge.TierIndex(value) ?? original;
            }
            else
            {
                int delta = (int)Math.Round(Math.Log10(value / stock), MidpointRounding.AwayFromZero);
                int byRatio = Math.Clamp(original + delta, 0, Math.Max(original, 6));
                if (original == Rank(stock))
                {
                    int byWeight = Rank(value);
                    tier = value > stock
                        ? Math.Max(original, Math.Min(byRatio, byWeight))
                        : Math.Min(original, Math.Max(byRatio, byWeight));
                }
                else
                {
                    tier = byRatio;
                }
            }
        }
        bool changed = value != stock || tier != original;
        return new(id, name, basis, group, value, tier, changed, unique, changed ? group : "",
            StockTier: original, StockWeight: stock);
    }

    internal static List<FilterRow> Prepare(List<FilterRow> source, LootFilterConfig cfg)
    {
        // Only a weighted base switches from legacy style slots to the card's T0–T6 scale.
        // Include every sibling so the winner is chosen on one scale, including in patches.
        var affected = cfg.Balance
            ? source.Where(r => r.Unique && r.StockWeight.HasValue && r.Changed).Select(r => r.Base).ToHashSet()
            : null;
        var rows = new List<FilterRow>();
        foreach (var r in source)
        {
            string group = r.Group switch
            {
                "unique" or "mtx" or "affliction" or "awakened" => r.Group,
                _ when r.Base == "Gold" => "gold",
                _ when r.Base.Contains("Contract:") || r.Base.Contains("Logbook") => "map",
                _ when r.Group == "scarab" || r.Base.StartsWith("Allflame Ember of ", StringComparison.Ordinal) => "scarab",
                _ when r.Group == "base" && (r.Base.Contains("Jewel") || r.Base.Contains("Flask") || r.Base.Contains("Tincture")) => "jewel",
                _ when IsLeague329Class(r.ItemClass) => "league",
                _ when r.ItemClass.StartsWith("Heist", StringComparison.Ordinal)
                    || r.ItemClass is "ItemisedSanctum" or "ExpeditionLogbook" => "map",
                _ => r.Group,
            };
            int tier = group switch
            {
                "currency" => SupplyTier(r.Id, r.Base, CurrencyTier(r.Base, r.BaseTier)),
                "fragment" or "scarab" => SupplyTier(r.Id, r.Base, r.BaseTier),
                _ => r.BaseTier,
            };
            var row = r with { Group = group, Auto = r.Changed ? r.Auto : tier, StockTier = tier };
            if (!cfg.Balance && r.Id == LabEnchantCatalogBridge.OrbBaseTypeId)
                row = row with { Auto = tier, Changed = false, Priority = "" };
            if (r.StockWeight is double stock)
            {
                if (!cfg.Balance)
                    row = row with { Auto = tier, Weight = stock, Changed = false, Priority = group == "affliction" ? group : "" };
                if (r.Unique && affected?.Contains(r.Base) != true)
                    row = row with { Auto = group == "affliction" ? 0 : Rank(stock) };
            }
            rows.Add(row);
        }
        if (!rows.Any(r => r.Group == "gold")) rows.Add(new("gold", "Gold", "Gold", "gold", null, 4));
        foreach (var r in rows.Where(x => x.Group == "base" && ItemDrops.EquipmentClasses.Contains(x.ItemClass)).ToArray())
        {
            if (r.ItemClass is "Body Armour" or "Bow" or "Staff" or "Warstaff" or "Two Hand Sword" or "Two Hand Mace" or "Two Hand Axe")
                rows.Add(r with { Group = "vendor", Id = "vendor:" + r.Id, Auto = 3, StockTier = 3 });
            if (r.Level < 68) rows.Add(r with { Group = "campaign", Id = "campaign:" + r.Id, Auto = 4, StockTier = 4 });
            if (r.Base is "Heavy Belt" or "Leather Belt" or "Glorious Plate")
                rows.Add(r with { Group = "chance", Id = "chance:" + r.Id, Auto = 3, StockTier = 3 });
        }
        if (cfg.ExtraBases.Sum(p => p.Value.Length) > 1000) throw new InvalidDataException();
        foreach (var (group, bases) in cfg.ExtraBases)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(group, @"\A[a-z]{1,24}\z")) throw new InvalidDataException();
            foreach (var name in bases)
            {
                if (group == "unique" && rows.Any(r => r.Unique && r.Base == name)) continue;
                rows.Add(new("extra:" + group + ":" + name, name, name, group, null, 4, Unique: group == "unique"));
            }
        }
        return rows;
    }

    static Dictionary<string, double> Published()
    {
        var result = new Dictionary<string, double>();
        var data = DropDataProvider.Default.Current;
        foreach (string key in new[] { "ItemWeights", "RewardPoolsOrEmpty" })
        {
            if (data.GetType().GetProperty(key)?.GetValue(data) is not IDictionary rows) continue;
            foreach (var value in rows.Values)
            {
                IEnumerable entries = value is IEnumerable list ? list : new[] { value };
                foreach (var row in entries)
                {
                    if (row == null) continue;
                    object? Field(string field) => row.GetType().GetProperty(field)?.GetValue(row);
                    if (Field("Enabled") is true && (Field("ItemId") ?? Field("EntryId")) is string id &&
                        Field("Weight") is double weight && weight > 0) result.TryAdd(id, weight);
                }
            }
        }
        return result;
    }

    // Same level bands as ItemDrops.PickLevelWeighted for a T16 map (area 83).
    internal static double BaseWeight(int level, int cap) => (Math.Min(cap, 83) - level) switch
    {
        <= 8 => 1, <= 16 => .55, <= 24 => .20, <= 35 => .05, _ => .01
    };

    static readonly ConditionalWeakTable<ItemCatalog, IReadOnlySet<int>> GemPools = new();

    internal static List<FilterRow> Build(BalanceSnapshot s, LootCatalogBridge loot, GemCatalogBridge gems, CosmeticsDropsEngine mtx)
    {
        List<FilterRow> rows = [];
        var pools = Published();
        foreach (var i in loot.Items)
        {
            var group = i.Name.Contains("Essence of ") || i.Name.EndsWith(" Fossil") || i.Name.EndsWith(" Oil") ? "craft" :
                i.Id.Contains("/MapFragments/") ? "fragment" : i.Category;
            rows.Add(Weighted(i.Id, i.Name, i.Name, i.Category, i.BaseWeight > 0 ? i.BaseWeight : pools.GetValueOrDefault(i.Id), s.Loot) with { Group = group, Level = i.DropLevel });
        }
        bool aff = s.Affliction.Active(AfflictionEngine.External);
        if (s.EffectiveLabEnchantOrb.Enabled && Program.Items?.Find(LabEnchantCatalogBridge.OrbBaseTypeId) is { } orb)
        {
            rows.RemoveAll(r => r.Id == orb.Id);
            rows.Add(new(orb.Id, orb.Name, orb.Name, "currency", null, 1, true, Priority: "currency",
                StockTier: 3, ItemClass: orb.Class, Level: orb.DropLevel));
        }
        foreach (var u in loot.Uniques)
        {
            if (u.Name == AfflictionEngine.TwwtName && aff && s.Affliction.EnableTWWT) continue;
            rows.Add(Weighted(u.Key, u.Name, u.BaseName, "unique", u.BaseWeight, s.Loot));
        }
        if (aff && s.Affliction.EnableTWWT && Program.Items?.Find(AfflictionEngine.TwwtBase) is { } jewel)
        {
            string key = UniqueCatalogBridge.MakeKey(AfflictionEngine.TwwtName, AfflictionEngine.TwwtBase);
            var special = Weighted(key, AfflictionEngine.TwwtName, jewel.Name, "unique", s.Affliction.TwwtDropChance, s.Loot);
            rows.Add(special with { Id = "twwt", Group = "affliction", Priority = "affliction" });
        }
        var gemPool = Program.Items is { } source ? GemPools.GetValue(source, items => GemSources.DropPool(items)) : null;
        foreach (var set in gems.All.GroupBy(g => g.BaseItemId))
        {
            var g = set.First();
            var a = s.Awakened.ForGem(g.Name);
            bool awake = g.IsAwakened && s.AwakenedDropsEnabled && a.Enabled && a.Weight > 0;
            string name = g.BaseType.Name;
            bool inPool = g.BaseType.DropLevel >= 1 && gemPool?.Contains(g.BaseType.Row) == true;
            if (name == "..." || !inPool && !g.IsAwakened && !g.IsExceptional) continue;
            bool rare = g.IsExceptional || GemSources.IsRareDropOnlyGem(g.BaseType);
            var row = new FilterRow(set.Key, name, name, g.IsAwakened ? "awakened" : "gem", awake ? a.Weight : inPool ? 1d : null,
                g.IsAwakened || rare ? 1 : 4, Priority: awake ? "awakened" : "", ItemClass: g.BaseType.Class);
            rows.Add(row);
            if (!g.IsAwakened) rows.Add(row with { Id = "q:" + row.Id, Group = "quality", Quality = 1, Auto = Math.Min(2, row.Auto) });
        }
        if (Program.Items is { } items)
        {
            var caps = items.All.Where(b => b.DropLevel <= 83 && ItemDrops.EquipmentClasses.Contains(b.Class) && ItemDrops.Droppable(b))
                .GroupBy(b => b.Class).ToDictionary(g => g.Key, g => g.Max(b => b.DropLevel));
            var seen = rows.Select(r => r.Id).ToHashSet();
            foreach (var b in items.All)
            {
                if (string.IsNullOrWhiteSpace(b.Name) || !seen.Add(b.Id)) continue;
                // Client-valid league rewards may be absent from the server's supported world-drop pool.
                if (!b.Supported && b.Class is not ("MapFragment" or "StackableCurrency" or "AtlasRelic" or "NecropolisPack")) continue;
                if (b.Class == "StackableCurrency" && SupplyTier(b.Id, b.Name, -1) >= 0)
                {
                    rows.Add(Weighted(b.Id, b.Name, b.Name, "currency", 0, s.Loot) with { ItemClass = b.Class, Level = b.DropLevel });
                    continue;
                }
                if (!b.Supported && b.Class == "StackableCurrency") continue;
                if (b.Class == AfflictionEngine.CharmClass)
                {
                    if (aff && s.Affliction.EnableCharms) rows.Add(new(b.Id, b.Name, b.Name, "affliction", s.Affliction.CharmDropRate, 1, true, false, "affliction", ItemClass: b.Class, Level: b.DropLevel));
                    continue;
                }
                string? group = b.Name.Contains("Cluster Jewel") ? "cluster" : b.Class switch
                {
                    "Map" or "MapKey" => "map",
                    "AtlasRelic" or "BrequelFruit" or "NecropolisPack" or "DeepwaterChart"
                        or "CocoonedItem" or "CursedDucat" or "Incubator" or "IncubatorStackable" => "league",
                    "ExpeditionLogbook" or "HeistContract" or "HeistBlueprint" or "ItemisedSanctum" => "map",
                    "MapFragment" or "MiscMapItem" => "fragment",
                    _ when b.Id.Contains("/Fragments/") => "fragment",
                    _ when pools.ContainsKey(b.Id) => "craft",
                    _ when b.Components.Contains("Mods") && !b.Id.Contains("/Gems/") => "base",
                    _ => null,
                };
                if (group == null) continue;
                bool equipment = group == "base" && ItemDrops.EquipmentClasses.Contains(b.Class);
                if (equipment && !ItemDrops.Droppable(b)) continue;
                double? w = pools.TryGetValue(b.Id, out double weight) ? weight : equipment && b.DropLevel <= 83 &&
                    caps.TryGetValue(b.Class, out int cap) ? BaseWeight(b.DropLevel, cap) : null;
                int auto = equipment ? (w == 1 ? 3 : 4)
                    : b.Class == "AtlasRelic" ? 1
                    : w.HasValue ? Rank(w.Value)
                    : group == "base" ? (b.DropLevel >= 70 ? 3 : 4)
                    : group == "map" ? MapAutoTier(b)
                    : group == "league" ? LeagueAutoTier(b)
                    : 2;
                rows.Add(new(b.Id, b.Name, b.Name, group, w, auto, ItemClass: b.Class, Level: b.DropLevel));
            }
        }
        if (s.Cosmetics.Drops.Enabled)
            foreach (var c in mtx.Cosmetics.Where(x => mtx.Droppable(x, s.Cosmetics.Drops)))
                rows.Add(new("mtx:" + c.Hash, c.Name, c.Name, "mtx", c.Weight, 1, true, false, "mtx"));
        var valid = ValidBaseTypes();
        return rows.Where(r => r.Group == "mtx" ? IsUsableBaseName(r.Base) : IsValidBaseType(r.Base, valid)).ToList();
    }
}
