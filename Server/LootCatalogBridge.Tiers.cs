namespace BalanceStudio;

public sealed partial class LootCatalogBridge
{
    internal sealed record DropTier(string Id, double Weight);
    // T0–T5 match unique_drop_levels joined to unique_weight_overrides.
    // T6 is the upper endpoint of the normal unique_weights distribution.
    internal static readonly DropTier[] DropTiers =
    [
        new("T0", .00028), new("T1", .0049), new("T2", .0109), new("T3", .0605),
        new("T4", .315), new("T5", .42), new("T6", 1)
    ];

    internal static string? TierOf(double weight) =>
        TierIndex(weight) is int i ? DropTiers[i].Id : null;

    internal static int? TierIndex(double weight)
    {
        if (weight <= 0) return null;
        // Nearest reference on a multiplicative scale.
        for (int i = 1; i < DropTiers.Length; i++)
            if (weight * weight < DropTiers[i-1].Weight * DropTiers[i].Weight) return i-1;
        return DropTiers.Length-1;
    }

    internal static bool TryTierFactor(double stock, string tier, out double? factor)
    {
        factor = null;
        if (tier == "orig") return true;
        if (tier == "off") { factor = 0; return true; }
        if (stock <= 0 || Array.Find(DropTiers, t => t.Id == tier) is not { } target) return false;
        factor = BalanceStudioState.LootFactor(target.Weight / stock);
        return true;
    }

    internal object DropDetail(LootUniqueEntry u, LootBalanceConfig cfg)
    {
        double factor = cfg.UniqueWeights.GetValueOrDefault(u.Key)?.GlobalFactor ?? 1;
        double boost = TierMult("unique", u.BaseWeight, cfg.TierBoosts);
        double effective = u.BaseWeight * factor * boost;
        return new
        {
            u.BaseWeight, BaseTier = TierOf(u.BaseWeight), GlobalFactor = factor, TierMult = boost,
            EffectiveWeight = effective, Tier = TierOf(effective), Tiers = DropTiers,
            Cards = TargetCards(u.Key).Select(c => new { c.Id, c.Name }).ToArray()
        };
    }

    readonly Dictionary<string, List<LootItemEntry>> _targetCards = new(StringComparer.OrdinalIgnoreCase);
    internal IReadOnlyList<LootItemEntry> TargetCards(string key) =>
        _targetCards.TryGetValue(key, out var cards) ? cards : [];

    void LoadTargetCards()
    {
        // The script host has no compile-time reference to GameServer.Storage.
        var store = typeof(GameData).GetProperty("Store")?.GetValue(null);
        var load = store?.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)]);
        if (load is null) return;
        try
        {
            if (load.Invoke(store, ["divination_reward_members", "card_id, member_kind, member_id, base_type"])
                is not IEnumerable<IReadOnlyDictionary<string, object?>> members ||
                load.Invoke(store, ["divination_card_rewards", "card_id"])
                is not IEnumerable<IReadOnlyDictionary<string, object?>> rewards) return;
            var pools = members.ToLookup(row => (string)row["card_id"]!);
            var named = _uniques.ToLookup(u => UniqueCatalog.NameKey(u.Name), StringComparer.OrdinalIgnoreCase);
            foreach (var row in rewards)
            {
                if (row["reward_kind"] is not "unique" || Convert.ToInt32(row["enabled"]) == 0
                    || row["card_id"] is not string id || ItemById(id) is not { Category: "card" } card
                    || row["card_name"] is "The Mayor" or "The Void" or "The Gambler" or "Jack in the Box"
                        or "The Wretched" or "The Valkyrie") continue;

                LootUniqueEntry? target;
                // Explicit members take precedence over the display label (e.g. Rebirth).
                if (pools.Contains(id))
                {
                    if (pools[id].Take(2).ToArray() is not [var only] || only["member_kind"] is not "unique"
                        || only["member_id"] is not string name || only["base_type"] is not string basis
                        || Convert.ToInt32(only["weight"]) <= 0) continue;
                    target = UniqueByKey(UniqueCatalogBridge.MakeKey(name, basis));
                }
                else
                {
                    if (row["reward_name"] is not string name
                        || named[UniqueCatalog.NameKey(name)].Take(2).ToArray() is not [var one]) continue;
                    target = one;
                }
                if (target is null) continue;
                if (!_targetCards.TryGetValue(target.Key, out var list)) _targetCards[target.Key] = list = [];
                list.Add(card);
            }
        }
        catch (System.Reflection.TargetInvocationException)
        {
            // Older stores without both tables cannot prove a single reward.
            _targetCards.Clear();
        }
    }
}
