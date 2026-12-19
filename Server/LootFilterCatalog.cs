using System.Collections;
using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using GameServer.Core;
namespace BalanceStudio;

internal static class LootFilterCatalog
{
    static readonly ConditionalWeakTable<ClientTable, FrozenSet<string>> ValidBasesCache = new();

    internal static bool IsUsableBaseName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name != "..." && !name.Any(char.IsControl);

    // Cached per in-memory BaseItemTypes table; returns null while client.db is not yet loaded.
    internal static IReadOnlySet<string>? ValidBaseTypes()
    {
        if (ClientTables.TableOrNull("BaseItemTypes") is not { } table) return null;
        return ValidBasesCache.GetValue(table, static t =>
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < t.Count; i++)
            {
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

    static int CurrencyTier(string basis, int fallback) => basis switch {
        "Mirror of Kalandra"=>0, "Divine Orb" or "Exalted Orb"=>1, "Chaos Orb"=>2,
        "Chromatic Orb"=>4, "Orb of Transmutation"=>5, "Orb of Augmentation"=>6,
        "Orb of Alchemy"=>7, "Orb of Alteration"=>8, "Portal Scroll"=>9, "Scroll of Wisdom"=>10,
        _=>fallback };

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
            : group == "currency" ? CurrencyTier(basis, Rank(stock)) : Rank(stock);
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

    internal static List<FilterRow> Prepare(List<FilterRow> source,LootFilterConfig cfg)
    {
        // Only a weighted base switches from legacy style slots to the card's T0–T6 scale.
        // Include every sibling so the winner is chosen on one scale, including in patches.
        var affected = cfg.Balance
            ? source.Where(r => r.Unique && r.StockWeight.HasValue && r.Changed).Select(r => r.Base).ToHashSet()
            : null;
        var rows=new List<FilterRow>();
        foreach(var r in source)
        {
            string group=r.Group switch {
                "unique" or "mtx" or "affliction" or "awakened" => r.Group,
                _ when r.Base=="Gold" => "gold",
                _ when r.Base.Contains("Contract:") || r.Base.Contains("Logbook") => "map",
                _ when r.Base.Contains("Scarab") || r.Base.Contains("Splinter") => "scarab",
                _ when r.Base.Contains("Jewel") || r.Base.Contains("Flask") || r.Base.Contains("Tincture") => "jewel",
                _ when r.ItemClass is "CocoonedItem" or "CursedDucat" or "DeepwaterChart" or "Incubator" or "Leaguestone" or "MetamorphosisDNA" => "league",
                _ when r.ItemClass.StartsWith("Heist") || r.ItemClass=="ItemisedSanctum" => "map",
                _ => r.Group };
            int tier = group == "currency" ? CurrencyTier(r.Base, r.BaseTier) : r.BaseTier;
            var row = r with { Group = group, Auto = r.Changed ? r.Auto : tier, StockTier = tier };
            if (r.StockWeight is double stock)
            {
                if (!cfg.Balance)
                    row = row with { Auto = tier, Weight = stock, Changed = false, Priority = group == "affliction" ? group : "" };
                if (r.Unique && affected?.Contains(r.Base) != true)
                    row = row with { Auto = group == "affliction" ? 0 : Rank(stock) };
            }
            rows.Add(row);
        }
        if (!rows.Any(r=>r.Group=="gold")) rows.Add(new("gold","Gold","Gold","gold",null,4));
        foreach(var r in rows.Where(x=>x.Group=="base" && ItemDrops.EquipmentClasses.Contains(x.ItemClass)).ToArray())
        {
            if (r.ItemClass is "Body Armour" or "Bow" or "Staff" or "Warstaff" or "Two Hand Sword" or "Two Hand Mace" or "Two Hand Axe")
                rows.Add(r with {Group="vendor",Id="vendor:"+r.Id,Auto=3,StockTier=3});
            if (r.Level<68) rows.Add(r with {Group="campaign",Id="campaign:"+r.Id,Auto=4,StockTier=4});
            if (r.Base is "Heavy Belt" or "Leather Belt" or "Glorious Plate")
                rows.Add(r with {Group="chance",Id="chance:"+r.Id,Auto=3,StockTier=3});
        }
        if (cfg.ExtraBases.Sum(p=>p.Value.Length)>1000) throw new InvalidDataException();
        foreach(var (group,bases) in cfg.ExtraBases)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(group,@"\A[a-z]{1,24}\z")) throw new InvalidDataException();
            foreach(var name in bases)
            {
                if (group == "unique" && rows.Any(r => r.Unique && r.Base == name)) continue;
                rows.Add(new("extra:"+group+":"+name,name,name,group,null,4,Unique:group=="unique"));
            }
        }
        return rows;
    }

    static Dictionary<string,double> Published()
    {
        var result = new Dictionary<string,double>();
        var data = DropDataProvider.Default.Current;
        foreach (string key in new[]{"ItemWeights","RewardPoolsOrEmpty"})
        {
            if (data.GetType().GetProperty(key)?.GetValue(data) is not IDictionary rows) continue;
            foreach (var value in rows.Values)
            {
                IEnumerable entries = value is IEnumerable list ? list : new[]{value};
                foreach (var row in entries)
                {
                    if (row == null) continue;
                    object? Field(string field) => row.GetType().GetProperty(field)?.GetValue(row);
                    if (Field("Enabled") is true && (Field("ItemId") ?? Field("EntryId")) is string id &&
                        Field("Weight") is double weight && weight > 0) result.TryAdd(id,weight);
                }
            }
        }
        return result;
    }

    // Same level bands as ItemDrops.PickLevelWeighted for a T16 map (area 83).
    internal static double BaseWeight(int level,int cap) => (Math.Min(cap,83)-level) switch
    {
        <=8 => 1, <=16 => .55, <=24 => .20, <=35 => .05, _ => .01
    };

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ItemCatalog,IReadOnlySet<int>> GemPools = new();

    internal static List<FilterRow> Build(BalanceSnapshot s, LootCatalogBridge loot, GemCatalogBridge gems, CosmeticsDropsEngine mtx)
    {
        List<FilterRow> rows = [];
        var pools = Published();
        foreach (var i in loot.Items)
        {
            var group = i.Name.Contains("Essence of ") || i.Name.EndsWith(" Fossil") || i.Name.EndsWith(" Oil") ? "craft" :
                i.Id.Contains("Fragment") ? "fragment" : i.Category;
            rows.Add(Weighted(i.Id,i.Name,i.Name,i.Category,i.BaseWeight > 0 ? i.BaseWeight : pools.GetValueOrDefault(i.Id),s.Loot) with {Group=group,Level=i.DropLevel});
        }
        bool aff = s.Affliction.Active(AfflictionEngine.External);
        foreach (var u in loot.Uniques)
        {
            if (u.Name == AfflictionEngine.TwwtName && aff && s.Affliction.EnableTWWT) continue;
            rows.Add(Weighted(u.Key,u.Name,u.BaseName,"unique",u.BaseWeight,s.Loot));
        }
        if (aff && s.Affliction.EnableTWWT && Program.Items?.Find(AfflictionEngine.TwwtBase) is {} jewel)
        {
            string key = UniqueCatalogBridge.MakeKey(AfflictionEngine.TwwtName, AfflictionEngine.TwwtBase);
            var special = Weighted(key, AfflictionEngine.TwwtName, jewel.Name, "unique", s.Affliction.TwwtDropChance, s.Loot);
            rows.Add(special with { Id = "twwt", Group = "affliction", Priority = "affliction" });
        }
        var gemPool = Program.Items is {} source ? GemPools.GetValue(source,items=>GemSources.DropPool(items)) : null;
        foreach (var set in gems.All.GroupBy(g=>g.BaseItemId))
        {
            var g = set.First();
            var a = s.Awakened.ForGem(g.Name);
            bool awake = g.IsAwakened && s.AwakenedDropsEnabled && a.Enabled && a.Weight > 0;
            string name = g.BaseType.Name;
            bool inPool = g.BaseType.DropLevel>=1 && gemPool?.Contains(g.BaseType.Row)==true;
            if (name=="..." || !inPool && !g.IsAwakened && !g.IsExceptional) continue;
            bool rare = g.IsExceptional || GemSources.IsRareDropOnlyGem(g.BaseType);
            var row = new FilterRow(set.Key,name,name,g.IsAwakened ? "awakened" : "gem",awake ? a.Weight : inPool ? 1d : null,
                g.IsAwakened || rare ? 1 : 4,Priority:awake ? "awakened" : "");
            rows.Add(row);
            if (!g.IsAwakened) rows.Add(row with {Id="q:"+row.Id,Group="quality",Quality=1,Auto=Math.Min(2,row.Auto)});
        }
        if (Program.Items is {} items)
        {
            var caps = items.All.Where(b=>b.DropLevel<=83 && ItemDrops.EquipmentClasses.Contains(b.Class) && ItemDrops.Droppable(b))
                .GroupBy(b=>b.Class).ToDictionary(g=>g.Key,g=>g.Max(b=>b.DropLevel));
            var seen = rows.Select(r=>r.Id).ToHashSet();
            foreach (var b in items.All)
            {
                if (!b.Supported || string.IsNullOrWhiteSpace(b.Name) || !seen.Add(b.Id)) continue;
                if (b.Class == AfflictionEngine.CharmClass)
                {
                    if (aff && s.Affliction.EnableCharms) rows.Add(new(b.Id,b.Name,b.Name,"affliction",s.Affliction.CharmDropRate,1,true,false,"affliction"));
                    continue;
                }
                string? group = b.Name.Contains("Cluster Jewel") ? "cluster" : b.Class switch {
                    "Map" or "MapKey" => "map", "MapFragment" or "MiscMapItem" => "fragment",
                    _ when b.Id.Contains("/Fragments/") => "fragment",
                    _ when pools.ContainsKey(b.Id) => "craft",
                    _ when b.Components.Contains("Mods") && !b.Id.Contains("/Gems/") => "base", _ => null };
                if (group == null) continue;
                bool equipment = group=="base" && ItemDrops.EquipmentClasses.Contains(b.Class);
                if (equipment && !ItemDrops.Droppable(b)) continue;
                double? w = pools.TryGetValue(b.Id,out double weight) ? weight : equipment && b.DropLevel<=83 &&
                    caps.TryGetValue(b.Class,out int cap) ? BaseWeight(b.DropLevel,cap) : null;
                rows.Add(new(b.Id,b.Name,b.Name,group,w,equipment ? w==1 ? 3 : 4 : w.HasValue ? Rank(w.Value) :
                    group == "base" ? b.DropLevel >= 70 ? 3 : 4 : 2,ItemClass:b.Class,Level:b.DropLevel));
            }
        }
        if (s.Cosmetics.Drops.Enabled)
            foreach (var c in mtx.Cosmetics.Where(x=>mtx.Droppable(x,s.Cosmetics.Drops)))
                rows.Add(new("mtx:"+c.Hash,c.Name,c.Name,"mtx",c.Weight,1,true,false,"mtx"));
        var valid = ValidBaseTypes();
        return rows.Where(r => r.Group == "mtx" ? IsUsableBaseName(r.Base) : IsValidBaseType(r.Base, valid)).ToList();
    }
}
