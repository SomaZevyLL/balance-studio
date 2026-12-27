using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record GrantedSkillNotice(
    string SkillSummary,
    string WarningRu,
    string WarningEn);

public sealed record UniqueModLine(
    int Index,
    string ModId,
    string ModName,
    string Description,
    IReadOnlyList<UniqueStatInfo> Stats,
    GrantedSkillNotice? GrantedSkillWarning = null);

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
    IReadOnlyList<UniqueStatInfo> Stats,
    GrantedSkillNotice? GrantedSkillWarning = null);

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

    // Mirrors UniqueCatalog.LegacyBaseIds (UniqueCatalog.cs:882-886) so legacy saved keys
    // (e.g. Drillneck|Metadata/Items/Quivers/Quiver12 -> Drillneck|Metadata/Items/Quivers/QuiverNew5)
    // resolve cleanly without mutating live config files on startup.
    static readonly Dictionary<string, string[]> LegacyBaseIdsByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Eyes of the Greatwolf"] = ["Metadata/Items/Amulets/Talismans/Talisman4"],
        ["Drillneck"] = ["Metadata/Items/Quivers/Quiver12"],
    };

    readonly UniqueCatalog _uniques;
    readonly StatDescriptionFormatter _formatter;
    readonly List<UniqueDescriptor> _all = [];
    readonly Dictionary<string, UniqueDescriptor> _byKey = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, string> _aliasToCanonicalKey = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, List<string>> _aliasesByCanonicalKey = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, UniqueDescriptor?> _uniqueSingleByNameKey = new(StringComparer.OrdinalIgnoreCase);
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
    public ModSearchEntry? ModById(string modId) => _modById.GetValueOrDefault(modId);
    public int SearchableModCount => _searchableMods.Count;

    public string ResolveCanonicalKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return key;
        if (_byKey.ContainsKey(key)) return _byKey[key].Key;
        if (_aliasToCanonicalKey.TryGetValue(key, out string? mapped)) return mapped;
        if (TryResolveSingleNameLegacyBase(key) is { } desc) return desc.Key;
        return key;
    }

    public UniqueDescriptor? ByKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (_byKey.TryGetValue(key, out var direct)) return direct;
        if (_aliasToCanonicalKey.TryGetValue(key, out string? mapped) && _byKey.TryGetValue(mapped, out var aliased))
            return aliased;
        return TryResolveSingleNameLegacyBase(key);
    }

    public IReadOnlyList<string> LegacyAliasKeys(string canonicalKey) =>
        _aliasesByCanonicalKey.TryGetValue(ResolveCanonicalKey(canonicalKey), out var list) ? list : [];

    public bool TryGetOverride(
        IReadOnlyDictionary<string, UniqueOverride> map,
        string key,
        out UniqueOverride ov,
        out string matchedKey)
    {
        string canonical = ResolveCanonicalKey(key);
        if (map.TryGetValue(canonical, out ov!) && ov is { IsEmpty: false })
        {
            matchedKey = canonical;
            return true;
        }
        if (_aliasesByCanonicalKey.TryGetValue(canonical, out var aliases))
        {
            for (int i = 0; i < aliases.Count; i++)
            {
                if (map.TryGetValue(aliases[i], out ov!) && ov is { IsEmpty: false })
                {
                    matchedKey = aliases[i];
                    return true;
                }
            }
        }
        if (!string.Equals(key, canonical, StringComparison.OrdinalIgnoreCase)
            && map.TryGetValue(key, out ov!) && ov is { IsEmpty: false })
        {
            matchedKey = key;
            return true;
        }
        foreach (var (rawKey, candidate) in map)
        {
            if (candidate is not { IsEmpty: false }) continue;
            if (string.Equals(ResolveCanonicalKey(rawKey), canonical, StringComparison.OrdinalIgnoreCase))
            {
                ov = candidate;
                matchedKey = rawKey;
                return true;
            }
        }
        ov = null!;
        matchedKey = "";
        return false;
    }

    public Dictionary<string, UniqueOverride> ResolveOverrideMap(IReadOnlyDictionary<string, UniqueOverride> map)
    {
        var resolved = new Dictionary<string, UniqueOverride>(map.Count, StringComparer.OrdinalIgnoreCase);
        // First pass: direct canonical keys always take precedence over legacy aliases.
        foreach (var (rawKey, ov) in map)
        {
            if (ov is not { IsEmpty: false }) continue;
            if (_byKey.TryGetValue(rawKey, out var direct))
                resolved[direct.Key] = ov;
        }
        // Second pass: legacy alias keys fill any canonical target not already set directly.
        foreach (var (rawKey, ov) in map)
        {
            if (ov is not { IsEmpty: false }) continue;
            if (_byKey.ContainsKey(rawKey)) continue;
            string canonical = ResolveCanonicalKey(rawKey);
            resolved.TryAdd(canonical, ov);
        }
        return resolved;
    }

    UniqueDescriptor? TryResolveSingleNameLegacyBase(string key)
    {
        int sep = key.IndexOf('|');
        if (sep <= 0 || sep >= key.Length - 1) return null;
        string namePart = key[..sep];
        string oldBaseId = key[(sep + 1)..];
        string nameKey = UniqueCatalog.NameKey(namePart);
        if (!_uniqueSingleByNameKey.TryGetValue(nameKey, out var candidate) || candidate is null)
            return null;
        // Require matching ItemClass when the legacy base exists in client.db so unrelated bases never cross-match.
        if (Program.Items?.Find(oldBaseId) is { } oldBase
            && !string.Equals(oldBase.Class, candidate.ItemClass, StringComparison.OrdinalIgnoreCase))
            return null;
        return candidate;
    }

    public static GrantedSkillNotice? BuildGrantedSkillNotice(ModCatalog.Mod? mod)
    {
        if (mod is null || mod.GrantedEffectLevels.Count == 0 || Program.Skills is null)
            return null;

        var fixedActive = new List<string>();
        foreach (int geplRow in mod.GrantedEffectLevels)
        {
            if (Program.Skills.EffectsPerLevel(geplRow) is not { } gepl) continue;
            if (Program.Skills.IsSupportEffect(gepl.Effect)) continue;
            string skillName = Program.Skills.EffectId(gepl.Effect) ?? $"#{gepl.Effect}";
            fixedActive.Add($"{skillName} (lvl {gepl.Level})");
        }
        if (fixedActive.Count == 0) return null;

        string summary = string.Join(", ", fixedActive);
        return new GrantedSkillNotice(
            summary,
            $"Ограничение ядра: правка числа меняет только текст/значение стата — фактический уровень навыка ({summary}) жёстко задан в базовых таблицах игры.",
            $"Core limit: editing this number changes display/stat text only — the actual granted skill level ({summary}) is fixed in the game tables.");
    }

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

            string nameKey = UniqueCatalog.NameKey(def.Name);
            if (_uniqueSingleByNameKey.ContainsKey(nameKey))
                _uniqueSingleByNameKey[nameKey] = null; // Ambiguous: multiple base types share this unique name
            else
                _uniqueSingleByNameKey[nameKey] = desc;
        }

        // Register explicit legacy base aliases (never shadowing an active canonical key).
        foreach (var desc in _all)
        {
            if (!LegacyBaseIdsByName.TryGetValue(desc.Name, out var legacyBases)) continue;
            foreach (string legacyBase in legacyBases)
            {
                string aliasKey = MakeKey(desc.Name, legacyBase);
                if (_byKey.ContainsKey(aliasKey)) continue;
                if (_aliasToCanonicalKey.TryAdd(aliasKey, desc.Key))
                {
                    if (!_aliasesByCanonicalKey.TryGetValue(desc.Key, out var list))
                        _aliasesByCanonicalKey[desc.Key] = list = [];
                    list.Add(aliasKey);
                }
            }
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
        return new UniqueModLine(index, mod.Id, mod.Name, text, stats, BuildGrantedSkillNotice(mod));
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
                stats,
                BuildGrantedSkillNotice(mod));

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

        var resolvedUniques = ResolveOverrideMap(snap.UniquesByKey);
        foreach (var (key, ov) in resolvedUniques.OrderBy(kv => ByKey(kv.Key)?.Name ?? kv.Key))
        {
            var desc = ByKey(key);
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
