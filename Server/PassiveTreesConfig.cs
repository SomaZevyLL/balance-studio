using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record PassiveStatEntry([property: JsonRequired] string StatId, [property: JsonRequired] int Value);

public sealed record PassiveNodeOverride
{
    public List<PassiveStatEntry> Stats { get; init; } = [];
    public bool Zeroed { get; init; }
}

public sealed record PassiveTreesConfig
{
    public const int MinStatValue = -1_000_000;
    public const int MaxStatValue = 1_000_000;
    public const int MinMultiplierStatValue = -100_000;
    public const int MaxMultiplierStatValue = 100_000;

    public static bool IsMultiplicativeStat(string? statId)
    {
        if (string.IsNullOrEmpty(statId)) return false;
        return statId.Contains("_per_", StringComparison.OrdinalIgnoreCase)
            || statId.EndsWith("_%", StringComparison.Ordinal)
            || statId.EndsWith("_+%", StringComparison.Ordinal)
            || statId.EndsWith("_-%", StringComparison.Ordinal)
            || statId.EndsWith("_pct", StringComparison.OrdinalIgnoreCase);
    }

    public static (int Min, int Max) StatValueBounds(string? statId) =>
        IsMultiplicativeStat(statId)
            ? (MinMultiplierStatValue, MaxMultiplierStatValue)
            : (MinStatValue, MaxStatValue);

    public static bool IsSafeStatValue(string? statId, int value)
    {
        var (min, max) = StatValueBounds(statId);
        return value >= min && value <= max;
    }

    public static int ClampStatValue(string? statId, int value)
    {
        var (min, max) = StatValueBounds(statId);
        return Math.Clamp(value, min, max);
    }

    public Dictionary<int, PassiveNodeOverride> CharacterNodes { get; init; } = [];
    public Dictionary<uint, PassiveNodeOverride> MasteryEffects { get; init; } = [];
    public Dictionary<int, PassiveNodeOverride> AtlasNodes { get; init; } = [];

    public BreachTreeConfig Breach { get; init; } = new();

    [JsonIgnore] public int Count => (Breach?.Count ?? 0) + (CharacterNodes?.Count ?? 0) + (MasteryEffects?.Count ?? 0) + (AtlasNodes?.Count ?? 0);
    [JsonIgnore] public bool IsEmpty => Count == 0;

    internal static PassiveTreesConfig Normalize(PassiveTreesConfig? source, bool strict)
    {
        if (source is null) return new();
        var breach = source.Breach ?? new();

        Dictionary<T, PassiveNodeOverride> Clean<T>(Dictionary<T, PassiveNodeOverride>? entries, Func<T, bool> exists)
            where T : notnull
        {
            var result = new Dictionary<T, PassiveNodeOverride>();
            if (entries is null) return result;
            foreach (var (id, edit) in entries)
            {
                if (edit is null) continue;
                var stats = edit.Stats ?? [];
                if (!edit.Zeroed && stats.Count == 0) continue;
                if (!exists(id) || (strict || !edit.Zeroed) && !stats.All(PassiveTreesCatalogBridge.Shared.ValidStat))
                {
                    if (strict) throw new ArgumentException("Неизвестный узел, эффект или характеристика / Unknown node, effect or stat");
                    continue; // Ignore the entire replacement, never apply a partial vector.
                }
                if (strict)
                {
                    var bad = stats.FirstOrDefault(s => !IsSafeStatValue(s.StatId, s.Value));
                    if (bad is not null)
                    {
                        var (min, max) = StatValueBounds(bad.StatId);
                        throw new ArgumentException(
                            $"Значение характеристики {bad.StatId} должно быть от {min} до {max} / Stat value for {bad.StatId} must be between {min} and {max}");
                    }
                    result.Add(id, edit.Zeroed ? new() { Zeroed = true } : new() { Stats = [.. stats] });
                }
                else
                {
                    var clamped = edit.Zeroed
                        ? []
                        : stats.Select(s => IsSafeStatValue(s.StatId, s.Value)
                            ? s
                            : s with { Value = ClampStatValue(s.StatId, s.Value) }).ToList();
                    result.Add(id, edit.Zeroed ? new() { Zeroed = true } : new() { Stats = clamped });
                }
            }
            return result;
        }

        return new()
        {
            Breach = breach.Normalize(Clean(breach.NodeOverrides, id => PassiveTreesCatalogBridge.Shared.Breach.ById.ContainsKey(id))),
            CharacterNodes = Clean(source.CharacterNodes, id => PassiveTreesCatalogBridge.Shared.Character.ById.ContainsKey(id)),
            MasteryEffects = Clean(source.MasteryEffects, hash => PassiveTreesCatalogBridge.Shared.Character.ByHash.ContainsKey(hash)),
            AtlasNodes = Clean(source.AtlasNodes, id => PassiveTreesCatalogBridge.Shared.Atlas.ById.ContainsKey(id)),
        };
    }
}
