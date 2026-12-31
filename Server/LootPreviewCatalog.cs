namespace BalanceStudio;

/// <summary>
/// Unique weights are catalog data, unlike the per-roll DropWeights. Build private catalogs only
/// when the request differs from the installed weights. Neither the live UniqueCatalog nor the
/// shared drop pools receive a registration. The request owns its local handles until disposal.
/// </summary>
internal sealed class LootPreviewCatalog : IDisposable
{
    string? _owner;

    internal static bool SameWeights(LootBalanceConfig saved, LootBalanceConfig preview) =>
        ReferenceEquals(saved, preview)
        || (saved.TierBoosts.RareUniques == preview.TierBoosts.RareUniques
            && saved.UniqueWeights.Count == preview.UniqueWeights.Count
            && saved.UniqueWeights.All(pair => preview.UniqueWeights.GetValueOrDefault(pair.Key) == pair.Value));

    internal ExcitingCatalogs? Build(LootBalanceHooks hooks, LootCatalogBridge catalog,
        LootBalanceConfig saved, LootBalanceConfig preview, AfflictionConfig live, AfflictionConfig draft, bool external)
    {
        var items = Program.Items;
        var rolls = Program.Rolls;
        var atlas = LootCatalogBridge.TryGameAtlas();
        var gameUniques = LootCatalogBridge.TryGameUniques() ?? new UniqueCatalog(items, implicitRolls: rolls);
        var gameDrops = LootCatalogBridge.TryGameDrops() ?? new ItemDrops(items, rolls, maps: atlas, uniques: gameUniques);
        bool replace = !external && live != draft;
        if (!replace && SameWeights(saved, preview)) return new ExcitingCatalogs(items, rolls, gameUniques, gameDrops);

        _owner = "balance-studio.preview." + Guid.NewGuid().ToString("N");
        if (replace && live.Filter != draft.Filter)
        {
            items = new ItemCatalog();
            rolls = new ItemRolls(items);
            if (draft.Filter)
                foreach (var mod in AfflictionEngine.InertCharmMods(items.Mods))
                    items.Mods.Register(_owner, AfflictionEngine.Retired(mod));
            else
                foreach (var mod in AfflictionEngine.OriginalMods) items.Mods.Register(_owner, mod);
        }
        var unique = new UniqueCatalog(items, implicitRolls: rolls);
        foreach (var def in gameUniques.All)
        {
            if (!external && def.Name == AfflictionEngine.TwwtName && def.BaseTypeId == AfflictionEngine.TwwtBase
                && (replace || draft.Enabled && draft.EnableTWWT)) continue;
            string key = UniqueCatalogBridge.MakeKey(def.Name, def.BaseTypeId);
            double stock = catalog.StockUniqueWeight(def.Name);
            var before = UniqueBalanceHooks.GlobalWeight(key, stock, saved);
            var after = UniqueBalanceHooks.GlobalWeight(key, stock, preview);
            if (before != after)
                unique.Register(_owner, def, dropWeight: after ?? stock);
        }

        if (!external && (draft.Enabled && draft.EnableTWWT || live.Enabled && live.EnableTWWT))
        {
            var stock = AfflictionEngine.Stock ?? new UniqueCatalog.Definition(AfflictionEngine.TwwtName,
                AfflictionEngine.TwwtBase, [], EncounterOnly: true);
            var current = gameUniques.All.FirstOrDefault(d => d.Name == stock.Name && d.BaseTypeId == stock.BaseTypeId);
            var edited = current is null ? stock : stock with { Mods = current.Mods, Implicits = current.Implicits, Ranges = current.Ranges };
            unique.Register(_owner, draft.Enabled && draft.EnableTWWT ? AfflictionEngine.Twwt(edited, draft) : edited, 0, 0);
        }

        var published = DropDataProvider.Default;
        var overlays = published.Overlays.Snapshot;
        var weights = hooks.BuildSourceWeights(preview);
        var provider = published;
        if (replace || weights.Count > 0 || overlays.Any(hooks.OwnsSourceWeights))
        {
            provider = new DropDataProvider();
            if (published.HasTable)
            {
                // The script host doesn't reference the Storage assembly. Replace loads the public
                // drop tables into this new provider using read-only queries on the existing store.
                var store = typeof(GameData).GetProperty("Store")?.GetValue(null);
                if (store is null) return null;
                typeof(DropDataProvider).GetMethod(nameof(DropDataProvider.Replace))!.Invoke(provider, [store]);
                if (!provider.HasTable) return null;
            }
            var others = overlays.Where(row => !hooks.OwnsSourceWeights(row)
                && !(replace && hooks.OwnsAffliction(row))).Select(row => row.Entry);
            provider.RegisterOverlays(_owner, others.Concat(weights));
        }

        var drops = new ItemDrops(items, rolls, maps: atlas, uniques: unique, dropData: provider);
        return new ExcitingCatalogs(items, rolls, unique, drops);
    }

    public void Dispose()
    {
        // Local Register and RegisterOverlays are tracked by the host as well. A fresh owner ID
        // belongs to no loaded mod, so it has the host's default ModuleRank.
        if (Interlocked.Exchange(ref _owner, null) is { } owner)
            GameEventOwners.Release(owner, GameEventOwners.ModuleRank);
    }
}
