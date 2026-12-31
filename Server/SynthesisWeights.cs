namespace BalanceStudio;

// The native per-class list is authoritative, including an empty list. Only fall back
// to signature inference when the host cannot supply the table at all.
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

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, HashSet<string>> NativePools = new(StringComparer.Ordinal);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static HashSet<string> LoadNative(string itemClass) =>
        SynthesisImplicitClasses.For(itemClass).ToHashSet(StringComparer.Ordinal);

    internal static HashSet<string>? Native(ItemCatalog.BaseType type)
    {
        try { return NativePools.GetOrAdd(type.Class, LoadNative); }
        catch (Exception ex) when (ex is MissingMethodException or TypeLoadException or TypeInitializationException)
        {
            return null;
        }
    }

    public static Dictionary<string, List<(string Tag, int Weight)>> Build(
        ItemCatalog? items, List<ModCatalog.Mod> mods, Action<string> log)
    {
        var result = new Dictionary<string, List<(string, int)>>(StringComparer.Ordinal);
        if (items is null) return result;
        var ids = mods.Where(m => m.GenerationType == 3 && m.SpawnWeights.Count == 0 && m.Stats.Count > 0)
            .Select(m => m.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var category in ModCatalogBridge.TargetCategories)
        {
            if (category.Id == "all_equipment"
                || ModCatalogBridge.FindSampleBaseType(items, category.Id) is not { } type) continue;
            if (Native(type) is not { } pool) return Legacy(items, mods, log);
            foreach (var id in pool)
            {
                if (!ids.Contains(id)) continue;
                if (!result.TryGetValue(id, out var list)) result[id] = list = [];
                list.Add((category.Id, FallbackWeight));
            }
        }
        return result;
    }

    static Dictionary<string, List<(string Tag, int Weight)>> Legacy(
        ItemCatalog items, List<ModCatalog.Mod> mods, Action<string> log)
    {
        var result = new Dictionary<string, List<(string, int)>>(StringComparer.Ordinal);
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
        if (mod.Id.StartsWith("SynthesisImplicit", StringComparison.Ordinal) && Native(type) is { } native)
            return native.Contains(mod.Id) ? FallbackWeight : 0;
        foreach (var w in entry.SpawnWeights)
            if (ModCatalogBridge.MatchesCategory(type, w.Tag)) return w.Weight;
        return 0;
    }
}
