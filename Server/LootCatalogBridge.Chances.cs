namespace BalanceStudio;

/// <summary>Chance of one source-specific unique weight inside its own source pool.</summary>
public sealed record SourceChanceInfo(
    double Mult,
    double EffectiveWeight,
    double? EffectiveChancePct,
    double? EffectiveOneInN);

/// <summary>Per-item drop chance inside its own pool (base vs. with tiers + individual weights).</summary>
public sealed record ChanceInfo(
    int DropLevel,
    double BaseWeight,
    double TierMult,
    double IndividualMult,
    double EffectiveMult,
    bool InPool,
    double? BaseChancePct,
    double? EffectiveChancePct,
    double? BaseOneInN,
    double? EffectiveOneInN,
    Dictionary<string, SourceChanceInfo>? Sources);

public sealed record LootPoolSummary(int Count, double BasePoolTotal, double EffectivePoolTotal);

public sealed record LootChanceSummary(
    int AreaLevel,
    Dictionary<string, LootPoolSummary> Pools,
    int ModifiedItems,
    int ModifiedUniques);

public sealed record LootChanceResult(
    Dictionary<string, ChanceInfo> Items,
    Dictionary<string, ChanceInfo> Uniques,
    LootChanceSummary Summary);

public sealed partial class LootCatalogBridge
{
    // Recompute only on a published data or definition change. The game's own
    // eligibility check includes hidden level mods, server floors and special-only items.
    sealed record DropLevels(long Definitions, long Data, long Weights, Dictionary<string, int> Values);
    DropLevels? _levels;

    internal static UniqueCatalog? TryGameUniques()
    {
        if (Program.Skills is null) return null;
        try { return Game.Uniques; }
        catch (TypeInitializationException) { return null; }
    }

    internal static ItemDrops? TryGameDrops()
    {
        if (Program.Skills is null) return null;
        try { return Game.Drops; }
        catch (TypeInitializationException) { return null; }
    }

    internal static AtlasCatalog? TryGameAtlas()
    {
        if (Program.Skills is null) return null;
        try { return Game.MapDevices?.Atlas; }
        catch (TypeInitializationException) { return null; }
    }

    internal static double EffectiveUniquePoolWeightCapSafe() =>
        TryGameDrops()?.EffectiveUniquePoolWeightCap() ?? ItemDrops.DefaultUniquePoolWeightCap;

    Dictionary<string, int> UniqueDropLevels()
    {
        var active = TryGameUniques();
        var drops = TryGameDrops();
        bool liveCatalogs = active is not null && drops is not null;
        if (!liveCatalogs)
        {
            var items = Program.Items;
            var rolls = Program.Rolls;
            if (items is null || rolls is null)
                return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            active ??= new UniqueCatalog(items, implicitRolls: rolls);
            drops ??= new ItemDrops(items, rolls, maps: TryGameAtlas(), uniques: active);
        }
        long definitions = active!.Revision;
        long data = DropDataProvider.Default.Revision;
        long weights = UniqueWeightProvider.Default.Revision;
        if (liveCatalogs)
        {
            var cached = Volatile.Read(ref _levels);
            if (cached is not null && cached.Definitions == definitions && cached.Data == data && cached.Weights == weights)
                return cached.Values;
        }
        var values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var def in active.All)
        {
            if (!drops!.IsDropEligibleUnique(def, 100)) continue;
            int low = 1, high = 100;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (drops.IsDropEligibleUnique(def, middle)) high = middle;
                else low = middle + 1;
            }
            values[UniqueCatalogBridge.MakeKey(def.Name, def.BaseTypeId)] = low;
        }
        if (liveCatalogs)
            Volatile.Write(ref _levels, new DropLevels(definitions, data, weights, values));
        return values;
    }

    /// <summary>Tier-boost multiplier for an item category ("currency" | "card" | "scarab" | "unique") by base weight.</summary>
    public static double TierMult(string category, double baseWeight, TierBoostConfig? tb)
    {
        if (tb is null || baseWeight <= 0) return 1.0;
        var rule = category switch
        {
            "currency" => tb.RareCurrency,
            "card" => tb.RareCards,
            "scarab" => tb.RareScarabs,
            "unique" => tb.RareUniques,
            _ => null,
        };
        return rule is { IsActive: true } && baseWeight <= rule.MaxBaseWeight ? rule.Multiplier : 1.0;
    }

    // Zero suppresses delivery, not selection. Retain the slot including any positive tier boost.
    internal static double PoolFactor(double tier, double individual) =>
        tier == 0 ? 1 : tier * (individual == 0 ? 1 : individual);

    static double? OneInN(double weight, double total) => weight > 0 && total > 0 ? total / weight : null;
    static double? Pct(double weight, double total) => total > 0 ? Math.Max(0.0, weight) / total * 100.0 : null;

    /// <summary>
    /// Pool chances for the given area level. A pool = droppable entries of a category
    /// (BaseWeight &gt; 0, not encounter-only, DropLevel &lt;= areaLevel). Pure balance-studio computation.
    /// </summary>
    public LootChanceResult ComputeChances(LootBalanceConfig cfg, int areaLevel)
    {
        var tb = cfg.TierBoosts;
        var items = new Dictionary<string, ChanceInfo>(StringComparer.Ordinal);
        var uniques = new Dictionary<string, ChanceInfo>(StringComparer.OrdinalIgnoreCase);
        var pools = new Dictionary<string, LootPoolSummary>(StringComparer.Ordinal);

        // ---- currency / cards / scarabs ----
        foreach (var (cat, poolName) in new[] { ("currency", "currency"), ("card", "divination"), ("scarab", "scarabs") })
        {
            var pool = _items.Where(i => i.Category == cat && i.BaseWeight > 0 && i.DropLevel <= areaLevel).ToList();
            double baseTotal = 0, effTotal = 0;
            var effW = new double[pool.Count];
            var tiers = new double[pool.Count];
            var inds = new double[pool.Count];
            for (int n = 0; n < pool.Count; n++)
            {
                var it = pool[n];
                tiers[n] = TierMult(cat, it.BaseWeight, tb);
                inds[n] = cfg.ItemWeights.TryGetValue(it.Id, out double f) ? f : 1.0;
                effW[n] = Math.Max(0.0, it.BaseWeight * tiers[n] * inds[n]);
                baseTotal += it.BaseWeight;
                effTotal += it.BaseWeight * PoolFactor(tiers[n], inds[n]);
            }
            pools[poolName] = new LootPoolSummary(pool.Count, Math.Round(baseTotal, 6), Math.Round(effTotal, 6));

            var inPool = new HashSet<string>(pool.Select(p => p.Id), StringComparer.Ordinal);
            for (int n = 0; n < pool.Count; n++)
            {
                var it = pool[n];
                items[it.Id] = new ChanceInfo(it.DropLevel, it.BaseWeight, tiers[n], inds[n], tiers[n] * inds[n], true,
                    Pct(it.BaseWeight, baseTotal), Pct(effW[n], effTotal),
                    OneInN(it.BaseWeight, baseTotal), OneInN(effW[n], effTotal), null);
            }
            foreach (var it in _items.Where(i => i.Category == cat && !inPool.Contains(i.Id)))
            {
                double tier = TierMult(cat, it.BaseWeight, tb);
                double ind = cfg.ItemWeights.TryGetValue(it.Id, out double f) ? f : 1.0;
                items[it.Id] = new ChanceInfo(it.DropLevel, it.BaseWeight, tier, ind, tier * ind, false,
                    null, null, null, null, null);
            }
        }

        // ---- uniques ----
        var levels = UniqueDropLevels();
        var uPool = _uniques.Where(u => u.BaseWeight > 0 && levels.TryGetValue(u.Key, out var min) && min <= areaLevel).ToList();
        double uBaseTotal = 0, uEffTotal = 0;
        var srcTotals = new Dictionary<string, double> { ["mobs"] = 0, ["strongbox"] = 0, ["container"] = 0 };
        var uTier = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var uGlobalW = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var uSrcMult = new Dictionary<string, Dictionary<string, double>>(StringComparer.OrdinalIgnoreCase);

        static double? Overridden(double? v) => v is double d && Math.Abs(d - 1.0) > 1e-6 ? d : null;

        foreach (var u in uPool)
        {
            cfg.UniqueWeights.TryGetValue(u.Key, out var w);
            double tier = TierMult("unique", u.BaseWeight, tb);
            double gf = w?.GlobalFactor is double g && Math.Abs(g - 1.0) > 1e-6 ? g : 1.0;
            double gw = Math.Max(0.0, u.BaseWeight * tier * gf);
            uTier[u.Key] = tier;
            uGlobalW[u.Key] = gw;
            uBaseTotal += u.BaseWeight;
            double slot = u.BaseWeight * PoolFactor(tier, gf);
            uEffTotal += slot;

            var ov = new Dictionary<string, double>();
            if (gf != 0)
            {
                if (Overridden(w?.MonsterKillFactor) is double mf) ov["mobs"] = mf;
                if (Overridden(w?.StrongboxFactor) is double sf) ov["strongbox"] = sf;
                if (Overridden(w?.ContainerFactor) is double cf) ov["container"] = cf;
            }
            uSrcMult[u.Key] = ov;
            foreach (var src in srcTotals.Keys.ToList())
                srcTotals[src] += ov.TryGetValue(src, out double m) ? u.BaseWeight * PoolFactor(tier, m) : slot;
        }
        pools["uniques"] = new LootPoolSummary(uPool.Count, Math.Round(uBaseTotal, 6), Math.Round(uEffTotal, 6));

        var uInPool = new HashSet<string>(uPool.Select(u => u.Key), StringComparer.OrdinalIgnoreCase);
        foreach (var u in _uniques)
        {
            cfg.UniqueWeights.TryGetValue(u.Key, out var w);
            int lvl = levels.GetValueOrDefault(u.Key);
            double gf = w?.GlobalFactor is double g && Math.Abs(g - 1.0) > 1e-6 ? g : 1.0;
            if (!uInPool.Contains(u.Key))
            {
                double t0 = TierMult("unique", u.BaseWeight, tb);
                uniques[u.Key] = new ChanceInfo(lvl, u.BaseWeight, t0, gf, t0 * gf, false, null, null, null, null, null);
                continue;
            }

            double tier = uTier[u.Key];
            double gw = uGlobalW[u.Key];
            Dictionary<string, SourceChanceInfo>? sources = null;
            foreach (var (src, m) in uSrcMult[u.Key])
            {
                double sw = Math.Max(0.0, u.BaseWeight * tier * m);
                sources ??= new Dictionary<string, SourceChanceInfo>();
                sources[src] = new SourceChanceInfo(tier * m, sw, Pct(sw, srcTotals[src]), OneInN(sw, srcTotals[src]));
            }

            uniques[u.Key] = new ChanceInfo(lvl, u.BaseWeight, tier, gf, tier * gf, true,
                Pct(u.BaseWeight, uBaseTotal), Pct(gw, uEffTotal),
                OneInN(u.BaseWeight, uBaseTotal), OneInN(gw, uEffTotal), sources);
        }

        int modItems = cfg.ItemWeights.Count(kv => Math.Abs(kv.Value - 1.0) > 1e-6);
        int modUniques = cfg.UniqueWeights.Count(kv => !kv.Value.IsEmpty);
        return new LootChanceResult(items, uniques, new LootChanceSummary(areaLevel, pools, modItems, modUniques));
    }
}
