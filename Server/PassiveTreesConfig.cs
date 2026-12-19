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
    public Dictionary<int, PassiveNodeOverride> CharacterNodes { get; init; } = [];
    public Dictionary<uint, PassiveNodeOverride> MasteryEffects { get; init; } = [];
    public Dictionary<int, PassiveNodeOverride> AtlasNodes { get; init; } = [];

    [JsonIgnore] public int Count => (CharacterNodes?.Count ?? 0) + (MasteryEffects?.Count ?? 0) + (AtlasNodes?.Count ?? 0);
    [JsonIgnore] public bool IsEmpty => Count == 0;

    internal static PassiveTreesConfig Normalize(PassiveTreesConfig? source, bool strict)
    {
        if (source is null || source.IsEmpty) return new();
        var catalog = PassiveTreesCatalogBridge.Shared;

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
                if (!exists(id) || (strict || !edit.Zeroed) && !stats.All(catalog.ValidStat))
                {
                    if (strict) throw new ArgumentException("Неизвестный узел, эффект или характеристика / Unknown node, effect or stat");
                    continue; // Ignore the entire replacement, never apply a partial vector.
                }
                result.Add(id, edit.Zeroed ? new() { Zeroed = true } : new() { Stats = [.. stats] });
            }
            return result;
        }

        return new()
        {
            CharacterNodes = Clean(source.CharacterNodes, id => catalog.Character.ById.ContainsKey(id)),
            MasteryEffects = Clean(source.MasteryEffects, hash => catalog.Character.ByHash.ContainsKey(hash)),
            AtlasNodes = Clean(source.AtlasNodes, id => catalog.Atlas.ById.ContainsKey(id)),
        };
    }
}
