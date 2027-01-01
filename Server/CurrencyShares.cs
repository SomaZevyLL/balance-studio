using System.Collections;
using GameServer.Core.Accounts;

namespace BalanceStudio;

/// <summary>A group within one currency pick, before the separate TierPicks roll.</summary>
internal static class CurrencyShares
{
    internal sealed record Request(int Level, string League, string Mode, Target[] Shares);
    internal sealed record Target(string Id, double Share);
    internal sealed record Row(string Id, double Before, double After, double Factor);
    internal sealed record Group(double Weight, double Requested, Row[] Rows, string[] Inactive);

    internal static Group Calculate(IReadOnlyDictionary<string, double> weights, Target[] shares)
    {
        if (shares is not { Length: > 0 and <= 128 }) throw new InvalidDataException();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        List<Target> active = [];
        List<string> inactive = [];
        double total = 0, requested = 0;
        foreach (var entry in shares)
        {
            if (entry?.Id is not { Length: > 0 and <= 256 } || entry.Id.Any(c => c < '!' || c > '~')
                || !ids.Add(entry.Id) || !double.IsFinite(entry.Share) || entry.Share < 0)
                throw new InvalidDataException();
            if (!weights.TryGetValue(entry.Id, out var w) || w <= 0 || !double.IsFinite(w))
            {
                inactive.Add(entry.Id);
                continue;
            }
            active.Add(entry);
            total += w;
            requested += entry.Share;
        }
        if (!double.IsFinite(total) || !double.IsFinite(requested)) throw new InvalidDataException();
        List<Row> rows = [];
        foreach (var (id, share) in active)
        {
            double before = weights[id];
            double after = requested > 0 ? share / requested * total : before;
            double factor = after / before;
            if (!double.IsFinite(factor) || share > 0 && factor == 0) throw new InvalidDataException();
            rows.Add(new(id, before, after, factor));
        }
        return new(total, requested, [..rows], [..inactive]);
    }

    // The script host has no reference to Storage. Inspect only the published data
    // snapshot, the same boundary as LootCatalogBridge.CurrencyPool.
    internal static Dictionary<string, double> RuthlessScales(object data)
    {
        var scale = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (data.GetType().GetProperty("RewardPoolsOrEmpty")?.GetValue(data) is not IDictionary pools)
            throw new InvalidDataException();
        if (pools["ruthless_currency_weights"] is IEnumerable rows)
            foreach (object row in rows)
            {
                var type = row.GetType();
                if (type.GetProperty("Enabled")?.GetValue(row) is true
                    && type.GetProperty("Weight")?.GetValue(row) is double w && w >= 0
                    && type.GetProperty("EntryId")?.GetValue(row) is string id)
                    scale[id] = w;
            }
        return scale;
    }

    internal static object Preview(Request req, LootBalanceConfig cfg, LootBalanceHooks hooks)
    {
        var leagues = LeagueCatalog.Startup;
        if (req.Level is < 1 or > 100 || req.Mode is not ("normal" or "magic" or "rare" or "map_boss")
            || req.League is not { Length: > 0 and <= 128 }
            || leagues.FindLoaded(req.League) is not { Disabled: false, Ended: false } definition)
            throw new InvalidDataException();
        var league = ServerLeagues.Resolve(null, definition.Name, leagues);
        // Never initialise the game's lazy HardMode dataset from an editor request.
        var items = league.HardMode ? Game.HardModeItems : Program.Items;
        if (items is null) return new { Ok = false, Code = "shares_catalog" };
        var source = LootSimulation.Profile(req.Mode, 4);
        var context = DropContext.MonsterKill(source.Rarity, source.IsBoss, leagueId: league.Id, hardMode: league.HardMode);
        var factors = LootSimulation.PreviewWeights(hooks, cfg, source, out var rates);
        var data = DropDataProvider.Default.Current;
        var scales = league.HardMode ? RuthlessScales(data) : new Dictionary<string, double>();
        bool Supported(string id) => scales.GetValueOrDefault(id, 1) > 0 && items.Find(id) is { Supported: true } t && t.Id == id;
        var pool = LootCatalogBridge.CurrencyPool(
            data.GetType().GetProperty("CurrencyWeights")?.GetValue(data) as IDictionary, Supported);
        var weights = new Dictionary<string, double>(StringComparer.Ordinal);
        bool enabled = cfg.Categories.Currency > 0 && factors.Currency > 0 && factors.CurrencyMore > 0
            && rates.Quantity > 0 && league.Rules.ItemDropMultiplier > 0;
        void Add(string id, double weight, int floor)
        {
            if (!enabled || weight <= 0 || floor > req.Level || items.Find(id) is not { Supported: true } t
                || t.DropLevel > req.Level || hooks.IsItemBlocked(cfg, t.Id)) return;
            weights[t.Id] = weights.GetValueOrDefault(t.Id) + weight * factors.Item(t.Id);
        }
        foreach (var (id, entry) in pool)
            Add(id, entry.Weight * scales.GetValueOrDefault(id, 1), entry.Level);
        foreach (var row in DropDataProvider.Default.Overlays.Snapshot)
            if (row.Entry is { Category: DropPoolCategory.Currency } extra && extra.Matches(req.Level, context))
                Add(extra.ItemId, extra.Weight, 0);

        var group = Calculate(weights, req.Shares);
        return new
        {
            Ok = true, league.HardMode, group.Weight, group.Requested, group.Inactive,
            Rows = group.Rows.Select(r => new { r.Id, r.Before, r.After, r.Factor,
                Name = items.Find(r.Id)?.Name, IconArt = IconCatalog.NormalizeArt(IconCatalog.ByBaseId(r.Id)) }).ToArray(),
            TierPicks = cfg.TierPicks.CurrencyStrength
        };
    }
}
