using System.Collections.Frozen;
using System.Text;
using GameServer.Core;

namespace BalanceStudio;

public enum LabEnchantSlot
{
    Helmet = 0,
    Gloves = 1,
    Boots = 2,
    Belt = 3,
}

public sealed record LabEnchantEntry(
    string ModId,
    ushort Hash,
    string Name,
    string Description,
    LabEnchantSlot Slot,
    string SlotKey,
    string Tier,
    int Level,
    int Weight,
    ModCatalog.Mod Mod,
    IReadOnlyList<string> SkillKeys,
    string? SkillDisplayName);

public sealed record LabEnchantSlotStats(
    string Slot,
    int Total,
    int Normal,
    int Cruel,
    int Merciless,
    int Eternal);

public sealed record LabEnchantCatalogStats(
    string BaseTypeId,
    string BaseTypeName,
    uint BaseTypeHash,
    int MaxStack,
    bool BaseTypeExists,
    int TotalEnchants,
    int SkillMatchedHelmetEnchants,
    IReadOnlyList<LabEnchantSlotStats> Slots,
    IReadOnlyList<object> SampleEnchants);

/// <summary>
/// Read-only bridge over client.db Mods (GenerationType == 10, Domain == 1), ActiveSkills, GrantedEffects,
/// WorldAreas, and ItemCatalog for the native CurrencyLabyrinthEnchant orb.
/// </summary>
public sealed class LabEnchantCatalogBridge
{
    public const string OrbBaseTypeId = "Metadata/Items/Currency/CurrencyLabyrinthEnchant";

    static readonly string[] TierOrder =
    [
        LabEnchantOrbConfig.TierNormal,
        LabEnchantOrbConfig.TierCruel,
        LabEnchantOrbConfig.TierMerciless,
        LabEnchantOrbConfig.TierEternal,
    ];

    static readonly Dictionary<string, string[]> SkillAliases = new(StringComparer.Ordinal)
    {
        ["summonedragingspirit"] = ["summonragingspirit"],
        ["firebeam"] = ["scorchingray"],
        ["doubleslash"] = ["lacerate"],
        ["arcticbreath"] = ["creepingfrost"],
        ["bloodreap"] = ["reap"],
        ["ancestortotem"] = ["ancestralwarchief", "ancestralprotector"],
        ["meleeancestortotem"] = ["ancestralprotector", "ancestralwarchief"],
        ["slamancestortotem"] = ["ancestralwarchief"],
        ["slashancestortotem"] = ["ancestralprotector"],
        ["lightningtendrils"] = ["lightningtendrils"],
        ["blight"] = ["blight"],
        ["contagion"] = ["contagion"],
        ["essencedrain"] = ["essencedrain"],
        ["spark"] = ["spark"],
        ["arc"] = ["arc"],
    };

    readonly StatDescriptionFormatter _formatter;
    readonly ItemCatalog _items;
    readonly List<LabEnchantEntry> _all = [];
    readonly Dictionary<LabEnchantSlot, List<LabEnchantEntry>> _bySlot = new();
    readonly Dictionary<(LabEnchantSlot Slot, string Tier), List<LabEnchantEntry>> _bySlotTier = new();
    readonly Dictionary<ushort, LabEnchantEntry> _byHash = new();
    readonly Dictionary<string, LabEnchantEntry> _byId = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<ushort> _allLabEnchantHashes = [];
    readonly FrozenDictionary<int, IReadOnlyList<string>> _activeSkillRowToKeys;
    readonly FrozenDictionary<int, IReadOnlyList<string>> _grantedEffectRowToKeys;
    readonly FrozenSet<string> _chamberAreaIds;

    public ItemCatalog.BaseType? OrbBaseType { get; }
    public uint OrbTypeHash => OrbBaseType?.Hash ?? 0;
    public bool OrbExists => OrbBaseType is { Supported: true };
    public IReadOnlyList<LabEnchantEntry> All => _all;
    public IReadOnlyCollection<string> ChamberAreaIds => _chamberAreaIds;
    public int SkillMatchedHelmetCount { get; }

    public LabEnchantCatalogBridge(StatDescriptionFormatter formatter, ItemCatalog? items = null)
    {
        _formatter = formatter;
        _items = items ?? (Program.Items is { All.Count: > 0 } ? Program.Items : new ItemCatalog());
        OrbBaseType = _items.Find(OrbBaseTypeId);

        foreach (LabEnchantSlot slot in Enum.GetValues<LabEnchantSlot>())
        {
            _bySlot[slot] = [];
            foreach (string tier in TierOrder)
                _bySlotTier[(slot, tier)] = [];
        }

        var (skillPrefixes, activeSkillMap, grantedEffectMap) = LoadSkillIndex();
        _activeSkillRowToKeys = activeSkillMap;
        _grantedEffectRowToKeys = grantedEffectMap;
        _chamberAreaIds = LoadChamberAreaIds();

        int matchedHelmet = 0;
        var mods = _items.Mods.All;
        for (int i = 0; i < mods.Count; i++)
        {
            var mod = mods[i];
            if (mod.GenerationType != 10 || mod.Domain != 1) continue;
            _allLabEnchantHashes.Add(mod.Hash);

            if (!TryResolveSlotAndWeight(mod, out var slot, out int weight)) continue;

            string tier = ClassifyTier(slot, mod.Level);
            string slotKey = SlotToKey(slot);
            string description = FormatDescription(mod);

            IReadOnlyList<string> skillKeys = [];
            string? skillDisplay = null;
            if (slot == LabEnchantSlot.Helmet)
            {
                (skillKeys, skillDisplay) = MatchHelmetSkill(mod, skillPrefixes);
                if (skillKeys.Count > 0) matchedHelmet++;
            }

            var entry = new LabEnchantEntry(
                ModId: mod.Id,
                Hash: mod.Hash,
                Name: CleanModName(mod.Name, mod.Id),
                Description: description,
                Slot: slot,
                SlotKey: slotKey,
                Tier: tier,
                Level: mod.Level,
                Weight: weight,
                Mod: mod,
                SkillKeys: skillKeys,
                SkillDisplayName: skillDisplay);

            _all.Add(entry);
            _bySlot[slot].Add(entry);
            _bySlotTier[(slot, tier)].Add(entry);
            _byHash.TryAdd(entry.Hash, entry);
            _byId.TryAdd(entry.ModId, entry);
        }

        SkillMatchedHelmetCount = matchedHelmet;
    }

    public bool IsLabyrinthEnchantHash(ushort hash) => _allLabEnchantHashes.Contains(hash);

    public LabEnchantEntry? ByHash(ushort hash) => _byHash.GetValueOrDefault(hash);

    public LabEnchantEntry? ById(string id) => _byId.GetValueOrDefault(id);

    public IReadOnlyList<LabEnchantEntry> GetPool(LabEnchantSlot slot, string? tier = null)
    {
        string norm = string.IsNullOrWhiteSpace(tier) ? LabEnchantOrbConfig.TierAll : LabEnchantOrbConfig.NormalizeTierMode(tier);
        if (norm == LabEnchantOrbConfig.TierAll)
            return _bySlot[slot];
        return _bySlotTier.TryGetValue((slot, norm), out var list) ? list : [];
    }

    /// <summary>
    /// Returns the rollable pool for a slot and configured tier mode.
    /// If the slot has no native mods at a lower tier (e.g. Belt only exists at Eternal L83, Helmet at Merciless/Eternal),
    /// falls back to the closest available tier for that slot so an enabled slot can always roll cleanly.
    /// </summary>
    public IReadOnlyList<LabEnchantEntry> GetRollPool(LabEnchantSlot slot, string tierMode)
    {
        string norm = LabEnchantOrbConfig.NormalizeTierMode(tierMode);
        if (norm == LabEnchantOrbConfig.TierAll)
            return _bySlot[slot];

        if (_bySlotTier.TryGetValue((slot, norm), out var exact) && exact.Count > 0)
            return exact;

        int targetIdx = Array.IndexOf(TierOrder, norm);
        if (targetIdx < 0) targetIdx = TierOrder.Length - 1;

        for (int i = targetIdx + 1; i < TierOrder.Length; i++)
        {
            if (_bySlotTier.TryGetValue((slot, TierOrder[i]), out var higher) && higher.Count > 0)
                return higher;
        }
        for (int i = targetIdx - 1; i >= 0; i--)
        {
            if (_bySlotTier.TryGetValue((slot, TierOrder[i]), out var lower) && lower.Count > 0)
                return lower;
        }
        return _bySlot[slot];
    }

    public (IReadOnlyList<LabEnchantEntry> Items, int Total) SearchPool(string? slotKey, string? tier, string? query, int page = 1, int pageSize = 50)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        string normTier = string.IsNullOrWhiteSpace(tier) ? LabEnchantOrbConfig.TierAll : LabEnchantOrbConfig.NormalizeTierMode(tier);
        string q = (query ?? "").Trim();

        IEnumerable<LabEnchantEntry> source;
        if (TryParseSlotKey(slotKey, out var slot))
            source = GetPool(slot, normTier);
        else
            source = normTier == LabEnchantOrbConfig.TierAll ? _all : _all.Where(e => e.Tier == normTier);

        if (q.Length > 0)
        {
            source = source.Where(e =>
                e.Description.Contains(q, StringComparison.OrdinalIgnoreCase)
                || e.ModId.Contains(q, StringComparison.OrdinalIgnoreCase)
                || e.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || (e.SkillDisplayName is not null && e.SkillDisplayName.Contains(q, StringComparison.OrdinalIgnoreCase)));
        }

        var filtered = source.ToList();
        int skip = (page - 1) * pageSize;
        var slice = skip >= filtered.Count ? [] : filtered.GetRange(skip, Math.Min(pageSize, filtered.Count - skip));
        return (slice, filtered.Count);
    }

    public LabEnchantCatalogStats BuildStats()
    {
        var slots = new List<LabEnchantSlotStats>(4);
        var samples = new List<object>(4);
        foreach (LabEnchantSlot slot in Enum.GetValues<LabEnchantSlot>())
        {
            string key = SlotToKey(slot);
            int n = _bySlotTier[(slot, LabEnchantOrbConfig.TierNormal)].Count;
            int c = _bySlotTier[(slot, LabEnchantOrbConfig.TierCruel)].Count;
            int m = _bySlotTier[(slot, LabEnchantOrbConfig.TierMerciless)].Count;
            int e = _bySlotTier[(slot, LabEnchantOrbConfig.TierEternal)].Count;
            slots.Add(new LabEnchantSlotStats(key, _bySlot[slot].Count, n, c, m, e));

            var sample = _bySlotTier[(slot, LabEnchantOrbConfig.TierEternal)].FirstOrDefault()
                ?? _bySlot[slot].FirstOrDefault();
            if (sample is not null)
            {
                samples.Add(new
                {
                    sample.SlotKey,
                    sample.Tier,
                    sample.ModId,
                    sample.Description,
                    sample.Weight,
                    sample.Level,
                });
            }
        }

        return new LabEnchantCatalogStats(
            BaseTypeId: OrbBaseTypeId,
            BaseTypeName: OrbBaseType?.Name ?? "Enchant",
            BaseTypeHash: OrbTypeHash,
            MaxStack: OrbBaseType?.MaxStack ?? 9,
            BaseTypeExists: OrbExists,
            TotalEnchants: _all.Count,
            SkillMatchedHelmetEnchants: SkillMatchedHelmetCount,
            Slots: slots,
            SampleEnchants: samples);
    }

    /// <summary>Extracts normalized skill keys for a socketed active gem item.</summary>
    public void CollectGemSkillKeys(ItemCatalog catalog, GameServer.Core.Protocol.Instance.Item gem, HashSet<string> target)
    {
        if (catalog.ByHash(gem.TypeHash) is not { } baseType) return;
        if (catalog.Gem(baseType) is not { } gemType || gemType.IsSupport) return;

        AddNormalizedSkillKey(baseType.Name, target);
        if (gemType.Variants.Count > 0)
        {
            var variant = gemType.Variant(gem.GemVariant);
            AddNormalizedSkillKey(variant.Name, target);
            if (variant.Effect >= 0 && _grantedEffectRowToKeys.TryGetValue(variant.Effect, out var effectKeys))
            {
                for (int i = 0; i < effectKeys.Count; i++) target.Add(effectKeys[i]);
            }
        }
        foreach (var variant in gemType.Variants)
        {
            if (variant.Effect >= 0 && _grantedEffectRowToKeys.TryGetValue(variant.Effect, out var effectKeys))
            {
                for (int i = 0; i < effectKeys.Count; i++) target.Add(effectKeys[i]);
            }
        }
    }

    public static bool TryResolveItemSlot(ItemCatalog.BaseType baseType, out LabEnchantSlot slot)
    {
        switch (baseType.Class)
        {
            case "Helmet":
                slot = LabEnchantSlot.Helmet;
                return true;
            case "Gloves":
                slot = LabEnchantSlot.Gloves;
                return true;
            case "Boots":
                slot = LabEnchantSlot.Boots;
                return true;
            case "Belt":
                slot = LabEnchantSlot.Belt;
                return true;
        }
        if (baseType.Tags.Contains("helmet")) { slot = LabEnchantSlot.Helmet; return true; }
        if (baseType.Tags.Contains("gloves")) { slot = LabEnchantSlot.Gloves; return true; }
        if (baseType.Tags.Contains("boots")) { slot = LabEnchantSlot.Boots; return true; }
        if (baseType.Tags.Contains("belt")) { slot = LabEnchantSlot.Belt; return true; }
        slot = default;
        return false;
    }

    public static string SlotToKey(LabEnchantSlot slot) => slot switch
    {
        LabEnchantSlot.Helmet => "helmet",
        LabEnchantSlot.Gloves => "gloves",
        LabEnchantSlot.Boots => "boots",
        LabEnchantSlot.Belt => "belt",
        _ => "helmet",
    };

    public static bool TryParseSlotKey(string? key, out LabEnchantSlot slot)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            slot = default;
            return false;
        }
        switch (key.Trim().ToLowerInvariant())
        {
            case "helmet": slot = LabEnchantSlot.Helmet; return true;
            case "gloves": slot = LabEnchantSlot.Gloves; return true;
            case "boots": slot = LabEnchantSlot.Boots; return true;
            case "belt": slot = LabEnchantSlot.Belt; return true;
            default: slot = default; return false;
        }
    }

    static bool TryResolveSlotAndWeight(ModCatalog.Mod mod, out LabEnchantSlot slot, out int weight)
    {
        for (int i = 0; i < mod.SpawnWeights.Count; i++)
        {
            var (tag, w) = mod.SpawnWeights[i];
            if (w <= 0) continue;
            switch (tag)
            {
                case "helmet": slot = LabEnchantSlot.Helmet; weight = w; return true;
                case "gloves": slot = LabEnchantSlot.Gloves; weight = w; return true;
                case "boots": slot = LabEnchantSlot.Boots; weight = w; return true;
                case "belt": slot = LabEnchantSlot.Belt; weight = w; return true;
            }
        }
        slot = default;
        weight = 0;
        return false;
    }

    static string ClassifyTier(LabEnchantSlot slot, int level) => slot switch
    {
        LabEnchantSlot.Belt => LabEnchantOrbConfig.TierEternal,
        LabEnchantSlot.Helmet => level >= 75 ? LabEnchantOrbConfig.TierEternal : LabEnchantOrbConfig.TierMerciless,
        LabEnchantSlot.Boots => level >= 75
            ? LabEnchantOrbConfig.TierEternal
            : level >= 66 ? LabEnchantOrbConfig.TierMerciless : LabEnchantOrbConfig.TierCruel,
        LabEnchantSlot.Gloves => level >= 75
            ? LabEnchantOrbConfig.TierEternal
            : level >= 66
                ? LabEnchantOrbConfig.TierMerciless
                : level >= 53 ? LabEnchantOrbConfig.TierCruel : LabEnchantOrbConfig.TierNormal,
        _ => LabEnchantOrbConfig.TierEternal,
    };

    string FormatDescription(ModCatalog.Mod mod)
    {
        string formatted = _formatter.FormatMod(mod);
        if (!string.IsNullOrWhiteSpace(formatted)
            && !formatted.EndsWith(": 0", StringComparison.Ordinal)
            && !formatted.StartsWith("Display ", StringComparison.OrdinalIgnoreCase))
            return formatted;

        string cleaned = CleanModName(mod.Name, mod.Id);
        if (mod.Stats.Count > 0 && mod.Stats[0].Name.StartsWith("display_", StringComparison.Ordinal))
        {
            string stat = mod.Stats[0].Name;
            string trigger = stat.Contains("_on_hit", StringComparison.Ordinal) ? "on Hit"
                : stat.Contains("_on_kill", StringComparison.Ordinal) ? "on Kill"
                : stat.Contains("_when_hit", StringComparison.Ordinal) ? "when Hit"
                : stat.Contains("_when_critically_hit", StringComparison.Ordinal) ? "when Critically Hit"
                : "";
            if (!string.IsNullOrEmpty(trigger) && !string.IsNullOrEmpty(cleaned))
                return $"Trigger {cleaned} {trigger}";
        }
        return !string.IsNullOrWhiteSpace(cleaned) ? cleaned : formatted;
    }

    static string CleanModName(string name, string fallbackId)
    {
        if (string.IsNullOrWhiteSpace(name)) return fallbackId;
        string trimmed = name.Trim();
        if (trimmed.StartsWith("Enchantment ", StringComparison.OrdinalIgnoreCase))
            trimmed = trimmed["Enchantment ".Length..].Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? fallbackId : trimmed;
    }

    sealed record SkillPrefix(string NormalizedKey, string DisplayName, string[] CanonicalKeys);

    static (List<SkillPrefix> Prefixes, FrozenDictionary<int, IReadOnlyList<string>> ActiveByRow, FrozenDictionary<int, IReadOnlyList<string>> GrantedByRow) LoadSkillIndex()
    {
        var activeKeysByRow = new Dictionary<int, HashSet<string>>();
        var activeDisplayByRow = new Dictionary<int, string>();
        var grantedKeysByRow = new Dictionary<int, IReadOnlyList<string>>();

        if (ClientTables.Has("ActiveSkills"))
        {
            var table = ClientTables.Table("ActiveSkills");
            for (int i = 0; i < table.Count; i++)
            {
                var row = table[i];
                string id = row.Text("Id") ?? "";
                string display = row.Text("DisplayedName") ?? "";
                if (display.StartsWith("[DNT", StringComparison.OrdinalIgnoreCase)) continue;
                var keys = new HashSet<string>(StringComparer.Ordinal);
                AddNormalizedSkillKey(id, keys);
                AddNormalizedSkillKey(display, keys);
                if (keys.Count == 0) continue;
                activeKeysByRow[i] = keys;
                activeDisplayByRow[i] = !string.IsNullOrWhiteSpace(display) ? display : id;
            }
        }

        if (ClientTables.Has("GrantedEffects"))
        {
            var table = ClientTables.Table("GrantedEffects");
            for (int i = 0; i < table.Count; i++)
            {
                var row = table[i];
                if (row.Bool("IsSupport")) continue;
                string geId = row.Text("Id") ?? "";
                int? activeRow = row.IntOrNull("ActiveSkill");
                var keys = new HashSet<string>(StringComparer.Ordinal);
                AddNormalizedSkillKey(geId, keys);
                if (activeRow is int ar && activeKeysByRow.TryGetValue(ar, out var aKeys))
                {
                    foreach (string k in aKeys) keys.Add(k);
                    if (!string.IsNullOrEmpty(geId)) AddNormalizedSkillKey(geId, aKeys);
                }
                if (keys.Count > 0)
                    grantedKeysByRow[i] = keys.ToArray();
            }
        }

        var prefixMap = new Dictionary<string, (string Display, HashSet<string> Canonical)>(StringComparer.Ordinal);
        foreach (var (rowIdx, keys) in activeKeysByRow)
        {
            string display = activeDisplayByRow.GetValueOrDefault(rowIdx, "");
            foreach (string k in keys)
            {
                if (k.Length < 3) continue;
                if (!prefixMap.TryGetValue(k, out var existing))
                    prefixMap[k] = (display, new HashSet<string>(keys, StringComparer.Ordinal));
                else
                {
                    foreach (string ck in keys) existing.Canonical.Add(ck);
                }
            }
        }

        foreach (var (alias, targets) in SkillAliases)
        {
            var combined = new HashSet<string>(StringComparer.Ordinal) { alias };
            string display = "";
            foreach (string target in targets)
            {
                combined.Add(target);
                if (prefixMap.TryGetValue(target, out var found))
                {
                    if (string.IsNullOrEmpty(display)) display = found.Display;
                    foreach (string ck in found.Canonical) combined.Add(ck);
                }
            }
            if (!prefixMap.TryGetValue(alias, out var existing))
                prefixMap[alias] = (display, combined);
            else
            {
                foreach (string ck in combined) existing.Canonical.Add(ck);
            }
        }

        var prefixes = prefixMap
            .Select(kv => new SkillPrefix(kv.Key, kv.Value.Display, kv.Value.Canonical.ToArray()))
            .OrderByDescending(p => p.NormalizedKey.Length)
            .ThenBy(p => p.NormalizedKey, StringComparer.Ordinal)
            .ToList();

        var activeFinal = activeKeysByRow.ToFrozenDictionary(kv => kv.Key, kv => (IReadOnlyList<string>)kv.Value.ToArray());
        var grantedFinal = grantedKeysByRow.ToFrozenDictionary();
        return (prefixes, activeFinal, grantedFinal);
    }

    static (IReadOnlyList<string> Keys, string? DisplayName) MatchHelmetSkill(ModCatalog.Mod mod, List<SkillPrefix> prefixes)
    {
        string rawMod = mod.Id.StartsWith("Enchantment", StringComparison.OrdinalIgnoreCase)
            ? mod.Id["Enchantment".Length..]
            : mod.Id;
        string normMod = NormalizeSkillToken(rawMod);
        string normStat = mod.Stats.Count > 0 ? NormalizeSkillToken(mod.Stats[0].Name) : "";

        for (int i = 0; i < prefixes.Count; i++)
        {
            var p = prefixes[i];
            if ((normMod.Length >= p.NormalizedKey.Length && normMod.StartsWith(p.NormalizedKey, StringComparison.Ordinal))
                || (normStat.Length >= p.NormalizedKey.Length && normStat.StartsWith(p.NormalizedKey, StringComparison.Ordinal)))
            {
                return (p.CanonicalKeys, string.IsNullOrWhiteSpace(p.DisplayName) ? null : p.DisplayName);
            }
        }
        return ([], null);
    }

    static void AddNormalizedSkillKey(string? raw, HashSet<string> target)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;
        string trimmed = raw.Trim();
        // Strip transfigured/vaal variants to also match base skill enchantments cleanly.
        int ofIdx = trimmed.IndexOf(" of ", StringComparison.OrdinalIgnoreCase);
        if (ofIdx > 2)
        {
            string basePart = NormalizeSkillToken(trimmed[..ofIdx]);
            if (basePart.Length >= 3) target.Add(basePart);
        }
        if (trimmed.StartsWith("Vaal ", StringComparison.OrdinalIgnoreCase))
        {
            string basePart = NormalizeSkillToken(trimmed[5..]);
            if (basePart.Length >= 3) target.Add(basePart);
        }
        if (trimmed.StartsWith("vaal_", StringComparison.OrdinalIgnoreCase))
        {
            string basePart = NormalizeSkillToken(trimmed[5..]);
            if (basePart.Length >= 3) target.Add(basePart);
        }
        string full = NormalizeSkillToken(trimmed);
        if (full.Length >= 3) target.Add(full);
    }

    internal static string NormalizeSkillToken(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        var sb = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            char ch = raw[i];
            if (char.IsAsciiLetterOrDigit(ch))
                sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString();
    }

    static FrozenSet<string> LoadChamberAreaIds()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (ClientTables.Has("WorldAreas"))
        {
            foreach (var row in ClientTables.Table("WorldAreas"))
            {
                string id = row.Text("Id") ?? "";
                if (id.Length > 0 && LabyrinthDay.IsChamber(id))
                    set.Add(id);
            }
        }
        return set.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    }
}
