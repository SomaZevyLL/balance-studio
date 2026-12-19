using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record UniqueModLine(
    int Index,
    string ModId,
    string ModName,
    string Description,
    IReadOnlyList<UniqueStatInfo> Stats);

public sealed record UniqueStatInfo(
    int StatIndex,
    string StatId,
    int DefaultMin,
    int DefaultMax);

public sealed record UniqueDescriptor(
    string Key,
    string Name,
    string BaseTypeId,
    string BaseName,
    string ItemClass,
    string Category,
    int DefaultRequiredLevel,
    int HiddenLevelOverride,
    UniqueCatalog.Definition StockDefinition,
    IReadOnlyList<UniqueModLine> StockImplicits,
    IReadOnlyList<UniqueModLine> StockExplicits);

public sealed record ModSearchEntry(
    string ModId,
    string ModName,
    string Category,
    int Domain,
    int GenerationType,
    int Level,
    string Description,
    string RangeText,
    string SearchBlob,
    IReadOnlyList<UniqueStatInfo> Stats);

public sealed class UniqueCatalogBridge
{
    // Mirrors the built-in LevelRequirementOverrideUnique__N entries in UniqueCatalog.HiddenMods
    // so we can compute accurate default required levels and exact deltas when overriding RequiredLevel.
    static readonly Dictionary<string, int> BuiltInHiddenLevelOverrides = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Araku Tiki|Metadata/Items/Amulets/Amulet2"] = 1,
        ["Blackheart|Metadata/Items/Rings/Ring1"] = 1,
        ["Cragfall|Metadata/Items/Quivers/Quiver6"] = 4,
        ["Craghead|Metadata/Items/Quivers/Quiver6"] = 4,
        ["Doedre's Damning|Metadata/Items/Rings/Ring3"] = 1,
        ["Kalandra's Touch|Metadata/Items/Rings/MirrorRing"] = 1,
        ["Kaom's Sign|Metadata/Items/Rings/Ring2"] = 1,
        ["Karui Ward|Metadata/Items/Amulets/Amulet4"] = 5,
        ["Malachai's Artifice|Metadata/Items/Rings/Ring15"] = 5,
        ["Perandus Signet|Metadata/Items/Rings/Ring3"] = 1,
        ["Replica Doedre's Damning|Metadata/Items/Rings/Ring3"] = 1,
        ["Replica Karui Ward|Metadata/Items/Amulets/Amulet4"] = 5,
        ["Replica Malachai's Artifice|Metadata/Items/Rings/Ring15"] = 5,
        ["Seven-League Step|Metadata/Items/Armours/Boots/BootsDex1"] = 1,
        ["Sidhebreath|Metadata/Items/Amulets/Amulet1"] = 1,
        ["Stone of Lazhwar|Metadata/Items/Amulets/Amulet5"] = 5,
        ["Sudden Dawn|Metadata/Items/Armours/Helmets/HelmetInt7"] = 3,
        ["Tabula Rasa|Metadata/Items/Armours/BodyArmours/BodyInt1"] = 1,
        ["Tear of Purity|Metadata/Items/Amulets/Amulet5"] = 5,
    };

    static readonly HashSet<int> PlayerItemDomains = [1, 2, 9, 10, 13, 21, 28, 35];

    static readonly HashSet<string> TechnicalHiddenModIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "LevelRequirementOverrideUnique__1",
        "LevelRequirementOverrideUnique__2",
        "LevelRequirementOverrideUnique__3",
        "LevelRequirementOverrideUnique__4",
        "LevelRequirementOverrideUnique__5",
        "LevelRequirementOverrideUnique__6__",
        "LevelRequirementOverrideUnique__7",
        "RemoveStatsFromTabulaRasa",
        "LocalNoWhiteSocketsUnique__1",
    };

    readonly UniqueCatalog _uniques;
    readonly StatDescriptionFormatter _formatter;
    readonly List<UniqueDescriptor> _all = [];
    readonly Dictionary<string, UniqueDescriptor> _byKey = new(StringComparer.OrdinalIgnoreCase);
    readonly List<ModSearchEntry> _searchableMods = [];
    readonly Dictionary<string, ModSearchEntry> _modById = new(StringComparer.OrdinalIgnoreCase);

    public UniqueCatalogBridge(StatDescriptionFormatter formatter)
    {
        _formatter = formatter;
        _uniques = new UniqueCatalog(Program.Items, implicitRolls: Program.Rolls);
        Build();
    }

    public UniqueCatalog Catalog => _uniques;
    public StatDescriptionFormatter Formatter => _formatter;
    public IReadOnlyList<UniqueDescriptor> All => _all;
    public UniqueDescriptor? ByKey(string key) => _byKey.GetValueOrDefault(key);
    public ModSearchEntry? ModById(string modId) => _modById.GetValueOrDefault(modId);
    public int SearchableModCount => _searchableMods.Count;

    public static string MakeKey(string name, string baseTypeId) =>
        $"{UniqueCatalog.NameKey(name)}|{baseTypeId}";

    void Build()
    {
        var items = Program.Items;
        if (items is null) return;
        var modCatalog = items.Mods;

        var usedByUniques = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stockDefs = GameDataCatalog.Uniques;
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var def in stockDefs)
        {
            if (items.Find(def.BaseTypeId) is not { Supported: true } baseType) continue;
            string key = MakeKey(def.Name, def.BaseTypeId);
            if (!seenKeys.Add(key)) continue;

            // Collect stock implicits (either definition.Implicits or baseType.Implicits)
            var stockImplicits = new List<UniqueModLine>();
            if (def.Implicits is { } defImps)
            {
                for (int i = 0; i < defImps.Length; i++)
                {
                    if (modCatalog.ById(defImps[i]) is not { } m) continue;
                    usedByUniques.Add(m.Id);
                    stockImplicits.Add(BuildModLine(i, m, def, isImplicit: true));
                }
            }
            else if (baseType.Implicits is { Count: > 0 } baseImps)
            {
                for (int i = 0; i < baseImps.Count; i++)
                {
                    var m = baseImps[i];
                    stockImplicits.Add(BuildModLine(i, m, def, isImplicit: true));
                }
            }

            // Collect stock explicit mods
            var stockExplicits = new List<UniqueModLine>();
            for (int i = 0; i < def.Mods.Length; i++)
            {
                if (modCatalog.ById(def.Mods[i]) is not { } m) continue;
                usedByUniques.Add(m.Id);
                stockExplicits.Add(BuildModLine(i, m, def, isImplicit: false));
            }

            int hiddenLvl = BuiltInHiddenLevelOverrides.GetValueOrDefault(key, 0);
            int defaultReqLvl = ComputeDefaultRequiredLevel(baseType, def, stockImplicits, stockExplicits, hiddenLvl, modCatalog);

            var desc = new UniqueDescriptor(
                key,
                def.Name,
                def.BaseTypeId,
                baseType.Name,
                baseType.Class,
                ClassifyItemClass(baseType.Class),
                defaultReqLvl,
                hiddenLvl,
                def,
                stockImplicits,
                stockExplicits);

            _all.Add(desc);
            _byKey[key] = desc;
        }

        _all.Sort((a, b) =>
        {
            int c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : string.Compare(a.BaseName, b.BaseName, StringComparison.OrdinalIgnoreCase);
        });

        BuildModSearchIndex(modCatalog, usedByUniques);
    }

    UniqueModLine BuildModLine(int index, ModCatalog.Mod mod, UniqueCatalog.Definition def, bool isImplicit)
    {
        var stats = new List<UniqueStatInfo>(mod.Stats.Count);
        var ranges = new List<(int Min, int Max)>(mod.Stats.Count);
        for (int s = 0; s < mod.Stats.Count; s++)
        {
            var (min, max) = ResolveStockRange(def, mod, isImplicit, s);
            string statName = mod.Stats[s].Name;
            if (string.IsNullOrEmpty(statName)) statName = $"#{mod.Stats[s].Id}";
            stats.Add(new UniqueStatInfo(s, statName, min, max));
            ranges.Add((min, max));
        }

        string text = _formatter.FormatMod(mod, ranges);
        return new UniqueModLine(index, mod.Id, mod.Name, text, stats);
    }

    static (int Min, int Max) ResolveStockRange(UniqueCatalog.Definition def, ModCatalog.Mod mod, bool isImplicit, int statIndex)
    {
        if (!mod.RangeOverridden(statIndex) && def.Ranges is { Length: > 0 })
        {
            foreach (var r in def.Ranges)
            {
                if (r.Mod == mod.Id && r.Stat == statIndex && r.Implicit == isImplicit)
                    return (Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max));
            }
        }
        return mod.RangeAt(statIndex);
    }

    static int ComputeDefaultRequiredLevel(
        ItemCatalog.BaseType baseType,
        UniqueCatalog.Definition def,
        List<UniqueModLine> implicits,
        List<UniqueModLine> explicits,
        int hiddenLevelOverride,
        ModCatalog modCatalog)
    {
        if (hiddenLevelOverride > 0) return hiddenLevelOverride;

        int required = Math.Max(1, baseType.DropLevel);
        int plus = 0;
        int? over = null;

        void Inspect(List<UniqueModLine> lines)
        {
            foreach (var line in lines)
            {
                if (modCatalog.ById(line.ModId) is not { } mod) continue;
                required = Math.Max(required, mod.Level * 4 / 5);
                for (int s = 0; s < mod.Stats.Count && s < line.Stats.Count; s++)
                {
                    if (!mod.Stats[s].Local) continue;
                    uint statId = mod.Stats[s].Id;
                    if (statId == Stat.LocalLevelRequirementOverride && line.Stats[s].DefaultMin != 0)
                        over = line.Stats[s].DefaultMin;
                    else if (statId == Stat.LocalLevelRequirementPlus)
                        plus += line.Stats[s].DefaultMin;
                }
            }
        }

        Inspect(implicits);
        Inspect(explicits);

        return over is int o ? Math.Max(1, o) : Math.Max(1, required + plus);
    }

    void BuildModSearchIndex(ModCatalog modCatalog, HashSet<string> usedByUniques)
    {
        foreach (var mod in modCatalog.All)
        {
            if (TechnicalHiddenModIds.Contains(mod.Id)) continue;
            bool isUsedByUnique = usedByUniques.Contains(mod.Id);
            if (!isUsedByUnique && !PlayerItemDomains.Contains(mod.Domain)) continue;
            if (mod.Stats.Count == 0 && string.IsNullOrWhiteSpace(mod.Name)) continue;

            var stats = new List<UniqueStatInfo>(mod.Stats.Count);
            var ranges = new List<(int Min, int Max)>(mod.Stats.Count);
            var rangeParts = new List<string>(mod.Stats.Count);
            for (int s = 0; s < mod.Stats.Count; s++)
            {
                var (min, max) = mod.RangeAt(s);
                string statName = mod.Stats[s].Name;
                if (string.IsNullOrEmpty(statName)) statName = $"#{mod.Stats[s].Id}";
                stats.Add(new UniqueStatInfo(s, statName, min, max));
                ranges.Add((min, max));
                rangeParts.Add(min == max ? $"{min}" : $"{min}–{max}");
            }

            string desc = _formatter.FormatMod(mod, ranges);
            if (string.IsNullOrWhiteSpace(desc)) continue;

            string cat = ClassifyMod(mod, isUsedByUnique);
            string rangeText = rangeParts.Count > 0 ? string.Join(", ", rangeParts) : "—";
            string blob = $"{desc} {mod.Name} {mod.Id}".ToLowerInvariant();

            var entry = new ModSearchEntry(
                mod.Id,
                mod.Name,
                cat,
                mod.Domain,
                mod.GenerationType,
                mod.Level,
                desc,
                rangeText,
                blob,
                stats);

            _searchableMods.Add(entry);
            _modById.TryAdd(mod.Id, entry);
        }
    }

    static string ClassifyMod(ModCatalog.Mod mod, bool isUsedByUnique)
    {
        if (isUsedByUnique || mod.Id.Contains("Unique", StringComparison.OrdinalIgnoreCase))
            return "unique";
        if (mod.Id.Contains("Synthesis", StringComparison.OrdinalIgnoreCase))
            return "synthesis";
        if (IsInfluenceMod(mod))
            return "influence";
        if (mod.Domain == 2)
            return "flask";
        if (mod.Domain is 10 or 13 or 21)
            return "jewel";
        if (mod.GenerationType is 3 or 5)
            return "implicit";
        return "normal";
    }

    static bool IsInfluenceMod(ModCatalog.Mod mod)
    {
        if (mod.Id.Contains("Influence", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Uber", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Shaper", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Elder", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Crusader", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Redeemer", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Hunter", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Warlord", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Eater", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Exarch", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Eldritch", StringComparison.OrdinalIgnoreCase))
            return true;

        foreach (var (tag, weight) in mod.SpawnWeights)
        {
            if (weight <= 0) continue;
            if (tag.EndsWith("_shaper", StringComparison.OrdinalIgnoreCase)
                || tag.EndsWith("_elder", StringComparison.OrdinalIgnoreCase)
                || tag.EndsWith("_crusader", StringComparison.OrdinalIgnoreCase)
                || tag.EndsWith("_eyrie", StringComparison.OrdinalIgnoreCase)
                || tag.EndsWith("_basilisk", StringComparison.OrdinalIgnoreCase)
                || tag.EndsWith("_adjudicator", StringComparison.OrdinalIgnoreCase)
                || tag.Contains("eldritch", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    static string ClassifyItemClass(string itemClass) => itemClass switch
    {
        "One Hand Sword" or "Thrusting One Hand Sword" or "Two Hand Sword"
            or "One Hand Axe" or "Two Hand Axe"
            or "One Hand Mace" or "Two Hand Mace" or "Sceptre"
            or "Dagger" or "Rune Dagger" or "Claw" or "Wand"
            or "Bow" or "Staff" or "Warstaff" or "FishingRod" => "weapon",
        "Helmet" or "Body Armour" or "Gloves" or "Boots" or "Shield" or "Quiver" => "armour",
        "Amulet" or "Ring" or "Belt" or "Trinket" => "jewellery",
        "LifeFlask" or "ManaFlask" or "HybridFlask"
            or "UtilityFlask" or "UtilityFlaskCritical" or "Tincture" => "flask",
        "Jewel" or "AbyssJewel" => "jewel",
        "Map" or "MapKey" => "map",
        _ => "other",
    };

    public List<ModSearchEntry> SearchMods(string query, string? category = null, int limit = 60)
    {
        string q = (query ?? "").Trim().ToLowerInvariant();
        string[] tokens = q.Length > 0 ? q.Split(' ', StringSplitOptions.RemoveEmptyEntries) : [];
        bool filterCat = !string.IsNullOrWhiteSpace(category) && !category.Equals("all", StringComparison.OrdinalIgnoreCase);

        var results = new List<(ModSearchEntry Entry, int Score)>(Math.Min(limit * 4, 256));
        foreach (var entry in _searchableMods)
        {
            if (filterCat && !entry.Category.Equals(category, StringComparison.OrdinalIgnoreCase)) continue;
            if (tokens.Length > 0)
            {
                bool allMatch = true;
                for (int i = 0; i < tokens.Length; i++)
                {
                    if (!entry.SearchBlob.Contains(tokens[i], StringComparison.Ordinal))
                    {
                        allMatch = false;
                        break;
                    }
                }
                if (!allMatch) continue;
            }

            int score = 0;
            if (q.Length > 0)
            {
                if (entry.ModId.Equals(q, StringComparison.OrdinalIgnoreCase)) score += 1000;
                else if (entry.Description.StartsWith(q, StringComparison.OrdinalIgnoreCase)) score += 300;
                else if (entry.Description.Contains(q, StringComparison.OrdinalIgnoreCase)) score += 150;
            }
            if (entry.Category == "unique") score += 20;
            results.Add((entry, score));
            if (tokens.Length == 0 && results.Count >= limit) break;
        }

        return results
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Entry.Level)
            .ThenBy(x => x.Entry.Description, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .Select(x => x.Entry)
            .ToList();
    }

    public (UniqueDescriptor? Exact, List<UniqueDescriptor> Matches) SearchUniques(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return (null, []);
        string q = query.Trim();

        // Exact match by Name or "Name (BaseName)" or "Name BaseName"
        foreach (var u in _all)
        {
            if (u.Name.Equals(q, StringComparison.OrdinalIgnoreCase)
                || UniqueCatalog.NameKey(u.Name).Equals(UniqueCatalog.NameKey(q), StringComparison.OrdinalIgnoreCase)
                || $"{u.Name} ({u.BaseName})".Equals(q, StringComparison.OrdinalIgnoreCase)
                || $"{u.Name} {u.BaseName}".Equals(q, StringComparison.OrdinalIgnoreCase))
            {
                return (u, [u]);
            }
        }

        var prefix = new List<UniqueDescriptor>();
        var contains = new List<UniqueDescriptor>();
        foreach (var u in _all)
        {
            if (u.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase))
                prefix.Add(u);
            else if (u.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || u.BaseName.Contains(q, StringComparison.OrdinalIgnoreCase))
                contains.Add(u);
        }

        prefix.AddRange(contains);
        return (prefix.Count == 1 ? prefix[0] : null, prefix);
    }

    public Item? CreateUniqueItem(UniqueDescriptor desc, Random? random = null)
    {
        var rng = random ?? Random.Shared;
        // Look up the current definition in UniqueCatalog.All so active overlays are applied!
        string targetKey = MakeKey(desc.Name, desc.BaseTypeId);
        var activeDef = _uniques.All.FirstOrDefault(d => MakeKey(d.Name, d.BaseTypeId).Equals(targetKey, StringComparison.OrdinalIgnoreCase))
            ?? desc.StockDefinition;
        return _uniques.Create(activeDef, rng);
    }

    public string FormatModWithRanges(string modId, IReadOnlyList<UniqueStatRange>? customRanges)
    {
        if (Program.Items.Mods.ById(modId) is not { } mod) return modId;
        var map = new Dictionary<int, (int Min, int Max)>();
        if (customRanges is not null)
            foreach (var r in customRanges)
                map[r.Stat] = (r.Min, r.Max);
        var list = new List<(int Min, int Max)>(mod.Stats.Count);
        for (int s = 0; s < mod.Stats.Count; s++)
            list.Add(map.TryGetValue(s, out var r) ? r : mod.RangeAt(s));
        return _formatter.FormatMod(mod, list);
    }

    public void AppendPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        if (snap.UniquesByKey.Count == 0) return;
        lines.Add("");
        lines.Add(ru ? "=== Уникальные предметы ===" : "=== Unique Items ===");

        foreach (var (key, ov) in snap.UniquesByKey.OrderBy(kv => _byKey.GetValueOrDefault(kv.Key)?.Name ?? kv.Key))
        {
            var desc = _byKey.GetValueOrDefault(key);
            string title = desc is not null ? $"{desc.Name} ({desc.BaseName})" : key;
            var parts = new List<string>();

            if (ov.RequiredLevel is int reqLvl)
                parts.Add(ru ? $"Ур. требования: {reqLvl}" : $"Req Lvl: {reqLvl}");

            if (ov.DisabledImplicits is { Count: > 0 } && desc is not null)
            {
                foreach (int idx in ov.DisabledImplicits)
                    if (idx >= 0 && idx < desc.StockImplicits.Count)
                        parts.Add(ru ? $"Убран имплицит: [{desc.StockImplicits[idx].Description}]" : $"Removed implicit: [{desc.StockImplicits[idx].Description}]");
            }

            if (ov.DisabledExplicits is { Count: > 0 } && desc is not null)
            {
                foreach (int idx in ov.DisabledExplicits)
                    if (idx >= 0 && idx < desc.StockExplicits.Count)
                        parts.Add(ru ? $"Убрано: [{desc.StockExplicits[idx].Description}]" : $"Removed: [{desc.StockExplicits[idx].Description}]");
            }

            if (ov.ImplicitRanges is { Count: > 0 } && desc is not null)
            {
                foreach (var g in ov.ImplicitRanges.GroupBy(r => r.ModIndex))
                {
                    if (g.Key < 0 || g.Key >= desc.StockImplicits.Count) continue;
                    var line = desc.StockImplicits[g.Key];
                    var custom = g.Select(r => new UniqueStatRange(r.Stat, r.Min, r.Max)).ToList();
                    string after = FormatModWithRanges(line.ModId, custom);
                    parts.Add(ru ? $"Имплицит: {line.Description} → {after}" : $"Implicit: {line.Description} → {after}");
                }
            }

            if (ov.ExplicitRanges is { Count: > 0 } && desc is not null)
            {
                foreach (var g in ov.ExplicitRanges.GroupBy(r => r.ModIndex))
                {
                    if (g.Key < 0 || g.Key >= desc.StockExplicits.Count) continue;
                    var line = desc.StockExplicits[g.Key];
                    var custom = g.Select(r => new UniqueStatRange(r.Stat, r.Min, r.Max)).ToList();
                    string after = FormatModWithRanges(line.ModId, custom);
                    parts.Add($"{line.Description} → {after}");
                }
            }

            if (ov.AddedImplicits is { Count: > 0 })
            {
                foreach (var added in ov.AddedImplicits)
                    parts.Add(ru ? $"+Имплицит: [{FormatModWithRanges(added.ModId, added.Ranges)}]" : $"+Implicit: [{FormatModWithRanges(added.ModId, added.Ranges)}]");
            }

            if (ov.AddedExplicits is { Count: > 0 })
            {
                foreach (var added in ov.AddedExplicits)
                    parts.Add($"+[{FormatModWithRanges(added.ModId, added.Ranges)}]");
            }

            if (parts.Count > 0)
                lines.Add($"• {title}: {string.Join("; ", parts)}");
        }
    }
}
