using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal sealed partial class ItemBuilder
{
    // ExtraSources, WithReflection and WithAbyssSockets are private in ff78341afe. Use the same
    // typed source pools as Catalog and let the public Build apply reflection and native sockets.
    internal static readonly string[] ExtraFamilies =
        ["essence", "beastcraft", "incursion", "veiled", "delve", "recombinator", "elevated", "synthesis"];
    sealed record Pool(string Base, ItemInfluence Influence, long Revision, (ModCatalog.Mod Mod, string Kind)[] Rows);
    Pool? _pool;

    Pool Sources(ItemCatalog.BaseType b, ItemInfluence influence)
    {
        var items = Program.Items;
        var existing = Volatile.Read(ref _pool);
        long revision = items.Mods.Revision + items.Revision + GameDataCatalog.Revision;
        if (existing != null && existing.Base == b.Id && existing.Influence == influence && existing.Revision == revision)
            return existing;
        var list = new List<(ModCatalog.Mod Mod, string Kind)>();
        foreach (var m in b.Implicits ?? []) list.Add((m, "implicit"));
        var affixes = Program.Rolls.Pool(b, 100, influence).Select(p => p.Mod).ToArray();
        foreach (var m in affixes) list.Add((m, m.GenerationType == 1 ? "prefix" : "suffix"));
        foreach (var recipe in Program.Bench.All.Where(r => r.Classes.Contains(b.ClassRow)))
        {
            if (recipe.Mod is { Domain: 9 } m) list.Add((m, "crafted"));
            if (recipe.Enchant is { } e) list.Add((e, "enchant"));
        }
        foreach (var m in items.Mods.All.Where(m => m.GenerationType is 5 or 10 or 21 or 22
            && m.Domain == b.ModDomain && m.WeightFor(b.Tags) > 0))
            list.Add((m, m.GenerationType == 5 ? "corruption" : "enchant"));
        if (affixes.Length > 0)
        {
            void Add(string source, IEnumerable<ModCatalog.Mod> rows)
            {
                foreach (var mod in rows) list.Add((mod, source));
            }
            Add("essence", EssenceClasses.For(items, b.Class));
            Add("veiled", SourcePools.VeiledFor(SourcePools.Veiled(items), b.Tags));
            Add("delve", SourcePools.VeiledFor(SourcePools.Delve(items), b.Tags));
            Add("beastcraft", SourcePools.BeastcraftFor(BestiaryCrafts.Mods(items), b.Class));
            Add("recombinator", SourcePools.RecombinatorFor(SourcePools.Recombinator(items), b.Tags));
            Add("synthesis", UniqueCatalog.SynthesisImplicitsFor(items.Mods, b.Class, int.MaxValue));
            var ids = affixes.Select(m => m.Id).ToHashSet(StringComparer.Ordinal);
            Add("elevated", SourcePools.ElevatedFrom(items).Where(kv => kv.Value.Overlaps(ids))
                .Select(kv => items.Mods.ById(kv.Key)).OfType<ModCatalog.Mod>());
            var temple = IncursionItems.ModsFor(b.Class).ToHashSet(StringComparer.Ordinal);
            Add("incursion", SourcePools.IncursionFor(items.Mods.All.Where(m =>
                temple.Contains(m.Id) || m.Id.Contains("EnhancedMod", StringComparison.Ordinal)).ToArray(), b, affixes));
        }
        var pool = new Pool(b.Id, influence, revision, list.Where(x => x.Mod.Id != ClassAffixOverlay.ModId
            && !x.Mod.Id.Contains("Royale", StringComparison.OrdinalIgnoreCase)
            && !x.Mod.Id.Contains("Necropolis", StringComparison.OrdinalIgnoreCase)
            && !x.Mod.Id.Contains("Crucible", StringComparison.OrdinalIgnoreCase)).DistinctBy(x => x.Mod.Id).ToArray());
        Volatile.Write(ref _pool, pool);
        return pool;
    }

    static string Section(string kind) => kind switch
    {
        "enchant" => "enchant",
        "corruption" or "implicit" or "synthesis" => "implicit",
        _ => "explicit"
    };

    Item Template(string key, string id, int seed, bool foulborn)
    {
        var item = Unique(key, id, seed);
        return foulborn ? MutatedUniqueCatalog.Mutate(item, uniques.ByKey(key)!.Name, 1, Program.Items.Mods, new Random(seed))
            ?? throw new InvalidDataException("foulborn_pair") : item;
    }

    (int Min, int Max) Range(Item? template, ModCatalog.Mod mod, int index, string section)
    {
        var range = template == null ? null : uniques.Catalog.RollsOf(template)?.Invoke(mod,
            section == "implicit" ? ModSection.Implicit : ModSection.Explicit, index);
        var (lo, hi) = range ?? mod.RangeAt(index);
        return (Math.Min(lo, hi), Math.Max(lo, hi));
    }

    // A preview is bounded, short lived and consumed once for delivery. Comparing the saved form
    // also catches a changed overlay, socket layout, seed, hidden modifier or reflected roll.
    sealed record PreviewReceipt(string Input, string Output, long Until);
    readonly Dictionary<Guid, PreviewReceipt> _previews = new();
    static string Fingerprint(Item item) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(CharacterSaves.ToSaved(item, Program.Items.Mods))));

    Guid Remember(Design design, Item built)
    {
        var id = Guid.NewGuid();
        lock (_previews)
        {
            if (_previews.Count >= 128) _previews.Remove(_previews.MinBy(row => row.Value.Until).Key);
            _previews[id] = new(System.Text.Json.JsonSerializer.Serialize(design), Fingerprint(built), Environment.TickCount64 + 600000);
        }
        return id;
    }

    internal string VerifyPreview(Guid id, Design design, bool consume)
    {
        lock (_previews)
        {
            if (!_previews.TryGetValue(id, out var receipt) || receipt.Until < Environment.TickCount64 ||
                receipt.Input != System.Text.Json.JsonSerializer.Serialize(design) || receipt.Output != Fingerprint(Build(design)))
                throw new InvalidDataException("preview_required");
            if (consume) _previews.Remove(id);
            return receipt.Output;
        }
    }
}
