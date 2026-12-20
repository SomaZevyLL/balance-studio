using System.Collections;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BalanceStudio;

internal sealed record BossRow(string ItemId, string ItemKind, string Name, double Weight,
    [property: JsonIgnore] object? Native = null)
{
    public string RowKey { get; init; } = ItemId;
    public double Value(BossTableRule rule, bool weighted) =>
        Math.Clamp(rule.ItemWeightOverrides.GetValueOrDefault(RowKey, Weight), 0, weighted ? 1e9 : 1);
}

internal sealed record BossPool(string Group, bool Weighted, BossRow[] Rows)
{
    public string Type => Weighted ? "weighted" : "independent";
    public IEnumerable<(BossRow Row, double Before, double After)> Chances(BossTableRule rule)
    {
        double stock = Weighted ? Rows.Sum(x => x.Weight) : 1;
        double total = Weighted ? Rows.Sum(x => x.Value(rule, true)) : 1;
        double left = 1, remaining = 1;
        foreach (var row in Rows)
        {
            double a = stock > 0 ? Math.Min(left, row.Weight / stock) : 0;
            double b = total > 0 ? Math.Min(remaining, row.Value(rule, Weighted) / total) : 0;
            yield return (row, a * 100, b * 100);
            if (Group == "optional_fragment") { left -= a; remaining -= b; }
        }
    }
}

internal sealed record BossEntry(string BossKey, string DisplayName, string? AreaId, BossPool[] Normal, BossPool[] Uber)
{
    public bool SupportsUber => Uber.Length != 0;
    public string ShortId => BossKey[(BossKey.LastIndexOf('/') + 1)..];
    public BossPool[] Pools(bool uber) => uber ? Uber : Normal;
}

internal sealed record BossSource(string BossKey, string BossName, bool IsUber);

internal sealed class BossLootCatalogBridge
{
    // Storage isn't a script reference. Read the published SQLite rows once per snapshot.
    static readonly ConditionalWeakTable<DropDataProvider.Snapshot, BossLootCatalogBridge> Cache = new();
    internal static BossLootCatalogBridge Current => Cache.GetValue(DropDataProvider.Default.Current, static s => new(s));
    internal readonly Dictionary<string, BossEntry> Bosses = new();
    readonly Dictionary<string, List<BossSource>> _sources = new(StringComparer.OrdinalIgnoreCase);
    internal List<BossSource>? Sources(string name) => _sources.GetValueOrDefault(name);

    sealed record Header(string BossId, string BossName, string? AreaId, bool Enabled);
    sealed record PoolRow(string BossId, string PoolGroup, string ItemId, string ItemKind, double WeightOrChance, bool UberOnly, bool Enabled);
    sealed record ItemRow(string BossId, string ItemId, string ItemKind, double? Chance, double? OverrideChance, string? Notes);

    BossLootCatalogBridge(DropDataProvider.Snapshot snapshot)
    {
        IEnumerable<object> Values(string property) =>
            ((IDictionary)snapshot.GetType().GetProperty(property)!.GetValue(snapshot)!).Values.Cast<object>();
        static T Read<T>(object row) => JsonSerializer.SerializeToElement(row).Deserialize<T>()!;
        var native = Values("BossPoolsOrEmpty").Cast<IEnumerable>().SelectMany(x => x.Cast<object>())
            .Select(x => (Data: Read<PoolRow>(x), Native: x)).Where(x => x.Data.Enabled).ToLookup(x => x.Data.BossId);
        var items = Values("BossItems").Select(Read<ItemRow>).ToLookup(x => x.BossId);
        var stock = UniqueWeightProvider.Default;
        var fallback = stock.HasTable ? null : new ItemDrops(Program.Items);
        var uniques = new UniqueCatalog(Program.Items, implicitRolls: Program.Rolls);
        foreach (var h in Values("Bosses").Select(Read<Header>).Where(h => h.Enabled))
        {
            string id = h.BossId;
            var rows = native[id].ToArray();
            bool king = id.EndsWith("/VoodooKingBoss", StringComparison.Ordinal);
            bool incarnation = id.EndsWith("/AngerBoss", StringComparison.Ordinal) || id.EndsWith("/BenevolenceBoss", StringComparison.Ordinal)
                || id.EndsWith("/AngerBossUBER", StringComparison.Ordinal) || id.EndsWith("/BenevolenceBossUBER", StringComparison.Ordinal);
            bool hasUber = rows.Any(x => x.Data.UberOnly) || id.EndsWith("UBER", StringComparison.Ordinal);
            BossPool[] Build(bool uber)
            {
                List<(string Group, BossRow Row)> list = [];
                void Add(string group, string item, string kind, double value, object? raw = null)
                {
                    string name = kind == "unique" ? item : Program.Items.Find(item)?.Name ?? item.Split('/')[^1];
                    list.Add((group, new(item, kind, name, value, raw)));
                }
                if (king)
                {
                    string[] keys = ["the_untouched_soul", "pragmatism", "the_light_of_meaning", "the_burden_of_shadows"];
                    int i = 0;
                    foreach (var (name, weight) in ItemDrops.KingInMistsUniques)
                        Add("king_unique", name, "unique", LootConstants.Get("king_in_mists.unique_weight." + keys[i++], weight));
                    keys = ["hextoad", "hexpass", "endless_darkness"];
                    i = 0;
                    foreach (var (item, chance) in ItemDrops.KingInMistsExtras)
                        Add("king_extra", item, i == 2 ? "card" : "gem", LootConstants.Get("king_in_mists.extra_chance." + keys[i++], chance));
                }
                else
                {
                    string Primary(string suffix) => uber && rows.Any(x => x.Data.PoolGroup == "uber_" + suffix && x.Data.WeightOrChance > 0)
                        ? "uber_" + suffix : "guaranteed_" + suffix;
                    string primary = Primary("unique"), fragments = Primary("fragment");
                    foreach (var (r, raw) in rows)
                    {
                        if (r.UberOnly && !uber || r.WeightOrChance <= 0) continue;
                        if (r.PoolGroup == "vaal_aspect")
                        {
                            if (uber || !id.EndsWith("/Atziri2", StringComparison.Ordinal))
                                Add(r.PoolGroup, r.ItemId, r.ItemKind, r.WeightOrChance);
                            continue;
                        }
                        if (uber && r.PoolGroup == "independent" && ForbiddenJewels.Is(r.ItemId)) continue;
                        if (r.PoolGroup != primary && r.PoolGroup != fragments && r.PoolGroup is not
                            ("independent" or "uber_independent" or "optional_fragment" or "area_quantity" or "guaranteed_currency")) continue;
                        Add(r.PoolGroup, r.ItemId, r.ItemKind, r.WeightOrChance, raw);
                    }
                    var others = items[id].Where(x => !rows.Any(r => r.Data.ItemId == x.ItemId)).ToArray();
                    var fractional = others.Where(x => x.ItemKind == "other" && (x.OverrideChance ?? x.Chance) is > 0 and < 1).ToArray();
                    bool exclusive = fractional.Length >= 2 && fractional.Sum(x => x.OverrideChance ?? x.Chance) is >= 0.95 and <= 1.05;
                    foreach (var x in others)
                    {
                        double? p = x.OverrideChance ?? x.Chance;
                        if (x.ItemKind != "unique")
                        {
                            if (p is > 0 and <= 1) Add(exclusive && fractional.Contains(x) ? "item_fragment" : "item_extra", x.ItemId, x.ItemKind, p.Value);
                        }
                        else if (p is > 0 && (incarnation || uniques.Find(x.ItemId)?.EncounterOnly == true))
                            Add(incarnation && x.Notes?.StartsWith("guaranteed unique", StringComparison.Ordinal) == true
                                ? "incarnation_unique" : "encounter", x.ItemId, x.ItemKind, p.Value);
                        else if (p == null && !list.Any(y => y.Group == primary) && uniques.Find(x.ItemId)?.Name == x.ItemId)
                            Add("item_unique", x.ItemId, x.ItemKind, Math.Max(0.05, fallback?.UniqueWeight(x.ItemId) ?? stock.Weight(x.ItemId, false)));
                    }
                }
                var duplicates = list.GroupBy(x => x.Row.ItemId).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
                return list.GroupBy(x => x.Group).Select(g => new BossPool(g.Key,
                    g.Key.EndsWith("_unique", StringComparison.Ordinal) || g.Key is "guaranteed_fragment" or "uber_fragment" or "item_fragment",
                    g.Select(x => duplicates.Contains(x.Row.ItemId)
                        ? x.Row with { RowKey = g.Key + "|" + x.Row.ItemId } : x.Row).ToArray())).OrderByDescending(x => x.Weighted).ToArray();
            }
            var entry = new BossEntry(id, h.BossName, h.AreaId, Build(false), hasUber ? Build(true) : []);
            Bosses.Add(id, entry);
            foreach (bool uber in new[] { false, true })
                foreach (string name in entry.Pools(uber).SelectMany(x => x.Rows).Where(x => x.ItemKind == "unique").Select(x => x.ItemId).Distinct())
                {
                    if (!_sources.TryGetValue(name, out var sources)) _sources[name] = sources = [];
                    sources.Add(new(id, h.BossName, uber));
                }
        }
    }
}
