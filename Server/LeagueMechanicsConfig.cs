using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record CustomMapStatEntry
{
    public uint StatId { get; init; }
    public string StatKey { get; init; } = "";
    public int Value { get; init; }
    public string Comment { get; init; } = "";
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

    [JsonIgnore]
    public bool HasAnyOverrides =>
        (Values is { Count: > 0 }) || (CustomMapStats is { Count: > 0 });

    [JsonIgnore]
    public bool AnyActive => Enabled && HasAnyOverrides;

    public double GetValue(string key, double defaultValue) =>
        Values is not null && Values.TryGetValue(key, out double v) && double.IsFinite(v) ? v : defaultValue;
}
