using System.Globalization;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record IdolBaseInfo(
    string BaseId,
    string Name,
    int Width,
    int Height,
    int DropLevel,
    string SizeTag);

public sealed record IdolModStatInfo(
    int StatIndex,
    string StatId,
    int DefaultMin,
    int DefaultMax,
    bool IsBinary);

public sealed record IdolModEntry(
    string ModId,
    ushort Hash,
    string ModName,
    int GenerationType, // 1 = prefix, 2 = suffix, 3 = implicit
    int Level,
    string Side, // "prefix" | "suffix" | "implicit"
    IReadOnlyList<string> SizeTags, // ["1x1", "1x2/2x1", "1x3/3x1", "2x2"]
    string DefaultDescription,
    string SearchBlob,
    IReadOnlyList<IdolModStatInfo> Stats);

public sealed class IdolCatalogBridge
{
    public const int IdolModDomain = 37;

    static readonly (string Tag, string Label)[] SizeTagMap =
    [
        ("atlas_relic_small", "1x1"),
        ("atlas_relic_medium", "1x2/2x1"),
        ("atlas_relic_large", "1x3/3x1"),
        ("atlas_relic_very_large", "2x2"),
    ];

    readonly StatDescriptionFormatter _formatter;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly List<IdolBaseInfo> _bases = [];
    readonly List<IdolModEntry> _mods = [];
    readonly Dictionary<string, IdolModEntry> _byId = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<ushort, IdolModEntry> _byHash = [];
    readonly List<UniqueDescriptor> _uniqueIdols = [];

    public IdolCatalogBridge(StatDescriptionFormatter formatter, UniqueCatalogBridge uniqueCatalog)
    {
        _formatter = formatter;
        _uniqueCatalog = uniqueCatalog;
        BuildCatalog();
    }

    public IReadOnlyList<IdolBaseInfo> Bases => _bases;
    public IReadOnlyList<IdolModEntry> Mods => _mods;
    public IReadOnlyList<UniqueDescriptor> UniqueIdols => _uniqueIdols;

    public IdolModEntry? ById(string modId) => _byId.TryGetValue(modId, out var e) ? e : null;
    public IdolModEntry? ByHash(ushort hash) => _byHash.TryGetValue(hash, out var e) ? e : null;

    public static bool IsIdolBaseId(string? baseId) =>
        !string.IsNullOrEmpty(baseId)
        && baseId.Contains("AtlasRelic", StringComparison.OrdinalIgnoreCase)
        && !baseId.EndsWith("Gamble", StringComparison.OrdinalIgnoreCase);

    public static bool IsIdolItem(Item item)
    {
        var bt = Program.Items.ByHash(item.TypeHash);
        return bt is not null && (string.Equals(bt.Class, "AtlasRelic", StringComparison.OrdinalIgnoreCase) || IsIdolBaseId(bt.Id));
    }

    public static (int Width, int Height) DimensionsOf(Item item)
    {
        var bt = Program.Items.ByHash(item.TypeHash);
        if (bt is null) return (1, 1);
        return (Math.Max(1, (int)bt.Width), Math.Max(1, (int)bt.Height));
    }

    public static int ScaleStatValue(int baseValue, double scale)
    {
        if (baseValue == 0) return 0;
        int scaled = (int)Math.Round(baseValue * scale, MidpointRounding.AwayFromZero);
        if (baseValue > 0 && scale > 0 && scaled <= 0) scaled = 1;
        if (baseValue < 0 && scale > 0 && scaled >= 0) scaled = -1;
        return scaled;
    }

    public static (int Min, int Max) ComputeEffectiveRange(IdolModEntry entry, int statIndex, IdolBalanceConfig cfg)
    {
        if (statIndex < 0 || statIndex >= entry.Stats.Count) return (0, 0);
        var st = entry.Stats[statIndex];

        if (cfg.ModsById is not null
            && cfg.ModsById.TryGetValue(entry.ModId, out var ov)
            && ov.Ranges is { Count: > 0 })
        {
            foreach (var r in ov.Ranges)
            {
                if (r.Stat == statIndex)
                    return (Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max));
            }
        }

        if (Math.Abs(cfg.GlobalRollScalePct - 100.0) < 1e-6)
            return (st.DefaultMin, st.DefaultMax);

        if (st.IsBinary || (st.DefaultMin == 0 && st.DefaultMax == 0))
            return (st.DefaultMin, st.DefaultMax);

        double scale = cfg.GlobalRollScalePct / 100.0;
        int sMin = ScaleStatValue(st.DefaultMin, scale);
        int sMax = ScaleStatValue(st.DefaultMax, scale);
        return (Math.Min(sMin, sMax), Math.Max(sMin, sMax));
    }

    public string FormatEffectiveDescription(IdolModEntry entry, IdolBalanceConfig cfg)
    {
        var mod = Program.Items.Mods.ById(entry.ModId);
        if (mod is null) return entry.DefaultDescription;
        var ranges = new List<(int Min, int Max)>(entry.Stats.Count);
        for (int i = 0; i < entry.Stats.Count; i++)
            ranges.Add(ComputeEffectiveRange(entry, i, cfg));
        return _formatter.FormatMod(mod, ranges);
    }

    public (string Label, Item? Item) CreateTestIdol(string query, Random rng, Func<Item, Random, Item> filterDisabled)
    {
        string q = (query ?? "").Trim();

        // 1. Check 41 unique idols first
        if (!string.IsNullOrEmpty(q))
        {
            var exactUnique = _uniqueIdols.FirstOrDefault(u => string.Equals(u.Name, q, StringComparison.OrdinalIgnoreCase));
            var matchUnique = exactUnique ?? _uniqueIdols.FirstOrDefault(u => u.Name.Contains(q, StringComparison.OrdinalIgnoreCase));
            if (matchUnique is not null)
            {
                var uItem = _uniqueCatalog.CreateUniqueItem(matchUnique, rng);
                return ($"{matchUnique.Name} (Unique Idol)", uItem);
            }
        }

        // 2. Match base idol by name or dimensions (e.g. "minor", "conqueror", "2x2", "1x3")
        IdolBaseInfo? chosenBase = null;
        if (!string.IsNullOrEmpty(q))
        {
            chosenBase = _bases.FirstOrDefault(b =>
                b.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || $"{b.Width}x{b.Height}".Equals(q, StringComparison.OrdinalIgnoreCase)
                || b.BaseId.Contains(q, StringComparison.OrdinalIgnoreCase));
        }
        chosenBase ??= _bases.FirstOrDefault();
        if (chosenBase is null) return ("Idol", null);

        var bt = Program.Items.ById(chosenBase.BaseId);
        if (bt is null) return (chosenBase.Name, null);

        var raw = ItemCatalog.Create(bt, random: rng) with { ItemLevel = 83, Rarity = ItemRarity.Rare, Identified = true };
        var rolled = Program.Rolls.Roll(raw, ItemRarity.Rare, rng) with { Identified = true };
        rolled = filterDisabled(rolled, rng);
        return ($"{chosenBase.Name} ({chosenBase.Width}x{chosenBase.Height}, Rare ilvl 83)", rolled);
    }

    public void AppendPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Idols;
        if (cfg.IsEmpty) return;

        lines.Add("");
        lines.Add(ru ? "=== ИДОЛЫ (Legacy of Phrecia) ===" : "=== IDOLS (Legacy of Phrecia) ===");

        var ms = cfg.MapScaling;
        if (ms.Enabled)
        {
            string modeLabel = ms.Mode switch
            {
                "mods" => ru ? $"по активным модам (уник = {ms.UniqueModWeight:0.##})" : $"by active mods (unique = {ms.UniqueModWeight:0.##})",
                "size" => ru ? $"по весам размеров (1x1={ms.Weight1x1:0.##}, 2кл={ms.Weight2Cell:0.##}, 3кл={ms.Weight3Cell:0.##}, 2x2={ms.Weight2x2:0.##}, уник +{ms.UniqueSizeBonus:0.##})"
                             : $"by size weights (1x1={ms.Weight1x1:0.##}, 2c={ms.Weight2Cell:0.##}, 3c={ms.Weight3Cell:0.##}, 2x2={ms.Weight2x2:0.##}, unique +{ms.UniqueSizeBonus:0.##})",
                "cells" => ru ? "по занятым клеткам" : "by occupied cells",
                _ => ru ? "по количеству идолов" : "by idol count",
            };
            lines.Add(ru
                ? $"• Усложнение карт от Идолов: ВКЛ (режим: {modeLabel}, порог: {ms.FreeThreshold:0.##}, степень: {ms.Exponent:0.##})"
                : $"• Idol Map Scaling: ON (mode: {modeLabel}, free threshold: {ms.FreeThreshold:0.##}, exponent: {ms.Exponent:0.##})");
            lines.Add(ru
                ? $"  База: ХП +{ms.BaseLifePct:0.##}%, Урон +{ms.BaseDamagePct:0.##}%, Скорость +{ms.BaseSpeedPct:0.##}%" + (ms.ExtraStat != "none" ? $", Доп({ms.ExtraStat}) +{ms.BaseExtraValue:0.##}" : "")
                : $"  Base: Life +{ms.BaseLifePct:0.##}%, Damage +{ms.BaseDamagePct:0.##}%, Speed +{ms.BaseSpeedPct:0.##}%" + (ms.ExtraStat != "none" ? $", Extra({ms.ExtraStat}) +{ms.BaseExtraValue:0.##}" : ""));
            lines.Add(ru
                ? $"  За единицу: ХП +{ms.PerUnitLifePct:0.##}%, Урон +{ms.PerUnitDamagePct:0.##}%, Скорость +{ms.PerUnitSpeedPct:0.##}%" + (ms.ExtraStat != "none" ? $", Доп({ms.ExtraStat}) +{ms.PerUnitExtraValue:0.##}" : "")
                : $"  Per unit: Life +{ms.PerUnitLifePct:0.##}%, Damage +{ms.PerUnitDamagePct:0.##}%, Speed +{ms.PerUnitSpeedPct:0.##}%" + (ms.ExtraStat != "none" ? $", Extra({ms.ExtraStat}) +{ms.PerUnitExtraValue:0.##}" : ""));
        }

        if (Math.Abs(cfg.GlobalRollScalePct - 100.0) >= 1e-6)
        {
            lines.Add(ru
                ? $"• Общий множитель роллов аффиксов Идолов: {cfg.GlobalRollScalePct:0.#}%"
                : $"• Global Idol affix roll scale: {cfg.GlobalRollScalePct:0.#}%");
        }

        if (cfg.ModsById.Count > 0)
        {
            int disabledCount = cfg.ModsById.Values.Count(v => v.Disabled);
            int rangeCount = cfg.ModsById.Values.Count(v => v.Ranges.Count > 0);
            lines.Add(ru
                ? $"• Изменено модов Идолов: {cfg.ModsById.Count} (отключено: {disabledCount}, с правкой диапазона: {rangeCount})"
                : $"• Modified Idol mods: {cfg.ModsById.Count} (disabled: {disabledCount}, custom ranges: {rangeCount})");

            foreach (var (modId, ov) in cfg.ModsById.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                var entry = ById(modId);
                string desc = entry is not null ? FormatEffectiveDescription(entry, cfg) : modId;
                if (ov.Disabled)
                    lines.Add(ru ? $"  - [ОТКЛЮЧЁН] {desc} ({modId})" : $"  - [DISABLED] {desc} ({modId})");
                else
                    lines.Add($"  - {desc} ({modId})");
            }
        }
    }

    void BuildCatalog()
    {
        // 1. Unique idols (41)
        foreach (var u in _uniqueCatalog.All)
        {
            if (IsIdolBaseId(u.BaseTypeId) || string.Equals(u.ItemClass, "AtlasRelic", StringComparison.OrdinalIgnoreCase))
                _uniqueIdols.Add(u);
        }
        _uniqueIdols.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

        var uniqueModIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in _uniqueIdols)
        {
            foreach (var m in u.StockExplicits) uniqueModIds.Add(m.ModId);
            foreach (var m in u.StockImplicits) uniqueModIds.Add(m.ModId);
        }

        // 2. Base idol types
        string[] baseIds =
        [
            "Metadata/Items/Relics/AtlasRelic1x1",
            "Metadata/Items/Relics/AtlasRelic1x2",
            "Metadata/Items/Relics/AtlasRelic2x1",
            "Metadata/Items/Relics/AtlasRelic1x3",
            "Metadata/Items/Relics/AtlasRelic3x1",
            "Metadata/Items/Relics/AtlasRelic2x2",
        ];
        foreach (string id in baseIds)
        {
            var bt = Program.Items.ById(id);
            if (bt is null) continue;
            string sizeTag = (bt.Width * bt.Height) switch
            {
                1 => "1x1",
                2 => "1x2/2x1",
                3 => "1x3/3x1",
                _ => "2x2",
            };
            _bases.Add(new IdolBaseInfo(bt.Id, bt.Name, bt.Width, bt.Height, bt.DropLevel, sizeTag));
        }

        // 3. Domain 37 Idol mods (prefixes, suffixes, base implicits)
        foreach (var mod in Program.Items.Mods.All)
        {
            if (mod.Domain != IdolModDomain) continue;
            if (mod.GenerationType is not (1 or 2 or 3)) continue;
            if (mod.GenerationType == 3 && (uniqueModIds.Contains(mod.Id)
                || mod.Id.StartsWith("UniqueMapRelic", StringComparison.OrdinalIgnoreCase)
                || mod.Id.StartsWith("UniqueRelic", StringComparison.OrdinalIgnoreCase)))
                continue;
            if (mod.Stats.Count == 0) continue;

            string side = mod.GenerationType switch
            {
                1 => "prefix",
                2 => "suffix",
                _ => "implicit",
            };

            var sizeTags = new List<string>();
            foreach (var (tag, label) in SizeTagMap)
            {
                if (mod.SpawnWeights.Any(sw => sw.Weight > 0 && string.Equals(sw.Tag, tag, StringComparison.OrdinalIgnoreCase)))
                    sizeTags.Add(label);
            }

            var stats = new List<IdolModStatInfo>(mod.Stats.Count);
            var rawRanges = new List<(int Min, int Max)>(mod.Stats.Count);
            for (int i = 0; i < mod.Stats.Count; i++)
            {
                var st = mod.Stats[i];
                int min = Math.Min(st.Min, st.Max);
                int max = Math.Max(st.Min, st.Max);
                bool isBinary = min == 1 && max == 1;
                string statName = !string.IsNullOrEmpty(st.Name) ? st.Name : $"stat_{st.Id}";
                stats.Add(new IdolModStatInfo(i, statName, min, max, isBinary));
                rawRanges.Add((min, max));
            }

            string desc = _formatter.FormatMod(mod, rawRanges);
            if (string.IsNullOrWhiteSpace(desc)) desc = !string.IsNullOrWhiteSpace(mod.Name) ? mod.Name : mod.Id;

            string blob = $"{desc} {mod.Name} {mod.Id} {side} {string.Join(' ', sizeTags)}".ToLowerInvariant();
            var entry = new IdolModEntry(mod.Id, mod.Hash, mod.Name, mod.GenerationType, mod.Level, side, sizeTags, desc, blob, stats);
            _mods.Add(entry);
            _byId[mod.Id] = entry;
            _byHash[mod.Hash] = entry;
        }

        _mods.Sort((a, b) =>
        {
            int c = a.GenerationType.CompareTo(b.GenerationType);
            if (c != 0) return c;
            c = string.Compare(a.DefaultDescription, b.DefaultDescription, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : string.Compare(a.ModId, b.ModId, StringComparison.OrdinalIgnoreCase);
        });
    }
}
