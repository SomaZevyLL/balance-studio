using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record CustomMapStatEntry
{
    public uint StatId { get; init; }
    public string StatKey { get; init; } = "";
    public int Value { get; init; }
    public string Comment { get; init; } = "";
}

public sealed record WombgiftTypeDescriptor(
    string Key,
    string BaseItemId,
    string NameRu,
    string NameEn,
    double VanillaWeight,
    int DropLevel);

public sealed record WombgiftTypeRule
{
    public double Weight { get; init; }
    public double Multiplier { get; init; } = 1.0;
}

public sealed record WombgiftDropConfig
{
    /// <summary>When false (default), respects each Wombgift's DropLevel (e.g. Mysterious Wombgift at area level 68+).</summary>
    public bool IgnoreDropLevel { get; init; } = false;
    public bool ReplaceAncient { get; init; }

    /// <summary>Per-type overrides keyed by short fruit id (EquipmentFruit, CurrencyFruit, UniqueItemFruit, MiscFruit).</summary>
    public Dictionary<string, WombgiftTypeRule> Types { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<WombgiftTypeDescriptor> Catalog { get; } =
    [
        new("EquipmentFruit", "Metadata/Items/Chayula/EquipmentFruit", "Provisioning Wombgift", "Provisioning Wombgift", 44.0, 1),
        new("CurrencyFruit", "Metadata/Items/Chayula/CurrencyFruit", "Lavish Wombgift", "Lavish Wombgift", 24.0, 13),
        new("UniqueItemFruit", "Metadata/Items/Chayula/UniqueItemFruit", "Ancient Wombgift", "Ancient Wombgift", 19.0, 21),
        new("MiscFruit", "Metadata/Items/Chayula/MiscFruit", "Mysterious Wombgift", "Mysterious Wombgift", 13.0, 68),
    ];

    public static IReadOnlyDictionary<string, WombgiftTypeDescriptor> ByKey { get; } =
        Catalog.ToDictionary(t => t.Key, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyDictionary<string, WombgiftTypeDescriptor> ByBaseId { get; } =
        Catalog.ToDictionary(t => t.BaseItemId, StringComparer.OrdinalIgnoreCase);

    public static WombgiftTypeDescriptor? FindDescriptor(string? idOrKey)
    {
        if (string.IsNullOrWhiteSpace(idOrKey)) return null;
        string trimmed = idOrKey.Trim();
        if (ByKey.TryGetValue(trimmed, out var byKey)) return byKey;
        if (ByBaseId.TryGetValue(trimmed, out var byBase)) return byBase;
        int slash = trimmed.LastIndexOf('/');
        if (slash >= 0 && slash + 1 < trimmed.Length && ByKey.TryGetValue(trimmed[(slash + 1)..], out var byShort))
            return byShort;
        return null;
    }

    public double GetWeight(string key)
    {
        if (!ByKey.TryGetValue(key, out var desc)) return 0;
        if (Types is not null && Types.TryGetValue(desc.Key, out var rule) && rule is not null && double.IsFinite(rule.Weight))
            return Math.Clamp(rule.Weight, 0, 1000);
        return desc.VanillaWeight;
    }

    public double GetMultiplier(string key)
    {
        if (!ByKey.TryGetValue(key, out var desc)) return 1.0;
        if (Types is not null && Types.TryGetValue(desc.Key, out var rule) && rule is not null && double.IsFinite(rule.Multiplier))
            return Math.Clamp(rule.Multiplier, 0, 10);
        return 1.0;
    }

    [JsonIgnore]
    public bool HasWeightOverrides
    {
        get
        {
            if (Types is null || Types.Count == 0) return false;
            foreach (var desc in Catalog)
            {
                if (Math.Abs(GetWeight(desc.Key) - desc.VanillaWeight) > 1e-6)
                    return true;
            }
            return false;
        }
    }

    [JsonIgnore]
    public bool HasMultiplierOverrides
    {
        get
        {
            if (Types is null || Types.Count == 0) return false;
            foreach (var desc in Catalog)
            {
                if (Math.Abs(GetMultiplier(desc.Key) - 1.0) > 1e-6)
                    return true;
            }
            return false;
        }
    }

    [JsonIgnore]
    public int ActiveChangeCount
    {
        get
        {
            int n = (IgnoreDropLevel ? 1 : 0) + (ReplaceAncient ? 1 : 0);
            if (Types is { Count: > 0 })
            {
                foreach (var desc in Catalog)
                {
                    if (Math.Abs(GetWeight(desc.Key) - desc.VanillaWeight) > 1e-6) n++;
                    if (Math.Abs(GetMultiplier(desc.Key) - 1.0) > 1e-6) n++;
                }
            }
            return n;
        }
    }

    [JsonIgnore]
    public bool IsDefault => !ReplaceAncient && !IgnoreDropLevel && !HasWeightOverrides && !HasMultiplierOverrides;

    public static WombgiftDropConfig Normalize(WombgiftDropConfig? raw)
    {
        if (raw is null) return new();
        var clean = new Dictionary<string, WombgiftTypeRule>(StringComparer.OrdinalIgnoreCase);
        if (raw.Types is not null)
        {
            foreach (var (rawKey, rule) in raw.Types)
            {
                if (rule is null || FindDescriptor(rawKey) is not { } desc) continue;
                double w = double.IsFinite(rule.Weight)
                    ? Math.Round(Math.Clamp(rule.Weight, 0, 1000), 3)
                    : desc.VanillaWeight;
                double m = double.IsFinite(rule.Multiplier)
                    ? Math.Round(Math.Clamp(rule.Multiplier, 0, 10), 3)
                    : 1.0;
                bool wChanged = Math.Abs(w - desc.VanillaWeight) > 1e-6;
                bool mChanged = Math.Abs(m - 1.0) > 1e-6;
                if (wChanged || mChanged)
                    clean[desc.Key] = new WombgiftTypeRule { Weight = w, Multiplier = m };
            }
        }
        return new WombgiftDropConfig
        {
            IgnoreDropLevel = raw.IgnoreDropLevel,
            ReplaceAncient = raw.ReplaceAncient,
            Types = clean,
        };
    }
}

public sealed record LeagueMechanicsConfig
{
    /// <summary>Master toggle. False by default = 100% no-op (vanilla).</summary>
    public bool Enabled { get; init; } = false;

    /// <summary>When true, also injects MapStat entries into non-Atlas maps via GameEvents.MapOpening (in addition to Atlas maps via GameHooks.MapAtlas).</summary>
    public bool ApplyToNonAtlasMaps { get; init; } = false;

    /// <summary>Map of catalog parameter Key -> numeric value (only non-default entries are stored).</summary>
    public Dictionary<string, double> Values { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Optional arbitrary extra map stats injected alongside catalog parameters.</summary>
    public List<CustomMapStatEntry> CustomMapStats { get; init; } = [];

    /// <summary>Per-type Wombgift weights, individual drop multipliers, and DropLevel toggle.</summary>
    public WombgiftDropConfig Wombgifts { get; init; } = new();

    [JsonIgnore]
    public bool HasAnyOverrides =>
        (Values is { Count: > 0 })
        || (CustomMapStats is { Count: > 0 })
        || (Wombgifts is { IsDefault: false });

    [JsonIgnore]
    public bool AnyActive => Enabled && HasAnyOverrides;

    public double GetValue(string key, double defaultValue) =>
        Values is not null && Values.TryGetValue(key, out double v) && double.IsFinite(v) ? v : defaultValue;
}
