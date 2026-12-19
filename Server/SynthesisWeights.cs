namespace BalanceStudio;

// 3.29 has no spawn weights on SynthesisImplicit rows. Never infer a global
// "default" tag. Use a server reward pool where it exists and match the exact
// stat signature of regular affixes on the remaining equipment categories.
internal static class SynthesisWeights
{
    internal const int FallbackWeight = 500;
    const string Winter = "Metadata/Items/DivinationCards/DivinationCardWintersEmbrace";

    static HashSet<string> RingPool(Action<string> log)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            // The script host exposes GameData, but does not reference GameServer.Storage.
            var store = typeof(GameData).GetProperty("Store")?.GetValue(null);
            if (store?.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)])
                ?.Invoke(store, ["divination_reward_implicit_mods", "card_id, mod_id"])
                is IEnumerable<IReadOnlyDictionary<string, object?>> rows)
                foreach (var row in rows)
                    if (row["card_id"] is Winter && row["mod_id"] is string id) result.Add(id);
        }
        catch (Exception ex) { log($"[crafting] Missing Synthesis ring list, using affixes: {ex.Message}"); }
        return result;
    }

    internal static string Signature(ModCatalog.Mod mod) =>
        string.Join(',', mod.Stats.Select(s => s.Id).Order());

    public static Dictionary<string, List<(string Tag, int Weight)>> Build(
        ItemCatalog? items, List<ModCatalog.Mod> mods, Action<string> log)
    {
        var result = new Dictionary<string, List<(string, int)>>(StringComparer.Ordinal);
        if (items is null) return result;
        var rings = RingPool(log);
        var affixes = mods.Where(m => m.GenerationType is ItemRolls.Prefix or ItemRolls.Suffix
            && !m.EssenceOnly && m.Stats.Count > 0 && m.SpawnWeights.Count > 0).ToLookup(m => m.Domain);
        var targets = mods.Where(m => m.GenerationType == 3 && m.Id.StartsWith("SynthesisImplicit", StringComparison.Ordinal)
            && m.SpawnWeights.Count == 0 && m.Stats.Count > 0).Select(m => (m.Id, Signature: Signature(m))).ToArray();
        foreach (var category in ModCatalogBridge.TargetCategories)
        {
            if (category.Id == "all_equipment"
                || ModCatalogBridge.FindSampleBaseType(items, category.Id) is not { } type) continue;
            var eligible = affixes[type.ModDomain].Where(m => m.WeightFor(type.Tags) > 0)
                .Select(Signature).ToHashSet(StringComparer.Ordinal);
            foreach (var mod in targets)
            {
                if (category.Id == "ring" && rings.Count > 0 ? !rings.Contains(mod.Id) : !eligible.Contains(mod.Signature)) continue;
                if (!result.TryGetValue(mod.Id, out var list)) result[mod.Id] = list = [];
                list.Add((category.Id, FallbackWeight));
            }
        }
        return result;
    }

    internal static int Weight(ModCatalog.Mod mod, CatalogModEntry entry, ItemCatalog.BaseType type)
    {
        if (mod.SpawnWeights.Count > 0) return mod.WeightFor(type.Tags);
        foreach (var w in entry.SpawnWeights)
            if (ModCatalogBridge.MatchesCategory(type, w.Tag)) return w.Weight;
        return 0;
    }
}
