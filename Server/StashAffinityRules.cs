using GameServer.Core.Protocol.Instance;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace BalanceStudio;

internal sealed class StashRouteBudget(int units = 48_000, int milliseconds = 100)
{
    readonly Stopwatch work = Stopwatch.StartNew();
    internal bool Exhausted => units < 0 || work.ElapsedMilliseconds >= milliseconds;
    internal bool Spend(int cost = 1) => (units -= cost) >= 0 && !Exhausted;
    internal void Pause() => work.Stop();
    internal void Resume() => work.Start();
}

internal sealed class StashAffinityRules(ItemCatalog items, ItemRolls rolls, Item item, ItemCatalog.BaseType type, StashRouteBudget budget)
{
    internal sealed record Condition(string Field, string Value, int? Min, int? Max, bool Not);
    internal sealed record Target(int Index, string Name, byte Type);
    internal sealed record Rule(string Id, string Name, int Priority, bool Enabled, Condition[] Conditions, Target[] Tabs);

    static bool ValidText(string? value, int limit) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= limit && !value.Any(char.IsControl);

    internal static StashAffinityStore.Book Validate(StashAffinityStore.Book book)
    {
        if (book.Schema != 1 || book.Rules is not { Length: <= 16 } || book.Keep is not { Length: <= 32 } ||
            book.Keep.Any(k => !ValidText(k, 180))) throw new StudioOperationError(422);
        HashSet<string> ids = new(StringComparer.Ordinal);
        foreach (var rule in book.Rules)
        {
            if (rule == null || !ValidText(rule.Id, 48) || !ids.Add(rule.Id) || !ValidText(rule.Name, 64)
                || rule.Priority is < -999 or > 999 || rule.Conditions is not { Length: >= 1 and <= 8 }
                || rule.Tabs is not { Length: >= 1 and <= 6 }
                || rule.Tabs.Any(t => t == null || t.Index is < 0 or >= ushort.MaxValue || !ValidText(t.Name, 128)))
                throw new StudioOperationError(422);
            foreach (var c in rule.Conditions)
                if (c == null || !ValidText(c.Field, 32) || c.Value == null || c.Value.Length > 180 ||
                    c.Value.Any(char.IsControl) || c.Min > c.Max)
                    throw new StudioOperationError(422);
        }
        return book with
        {
            Keep = book.Keep.Select(k => k.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            Rules = book.Rules.OrderBy(r => r.Priority).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.Id, StringComparer.Ordinal).ToArray()
        };
    }

    sealed class Vocabulary
    {
        internal readonly HashSet<string> Bases = new(StringComparer.OrdinalIgnoreCase);
        internal readonly HashSet<string> Classes = new(StringComparer.OrdinalIgnoreCase);
        internal Vocabulary(IReadOnlyList<ItemCatalog.BaseType> rows)
        {
            foreach (var t in rows)
            {
                Bases.Add(t.Id);
                Bases.Add(t.Name);
                Classes.Add(t.Class);
            }
        }
    }
    static readonly ConditionalWeakTable<IReadOnlyList<ItemCatalog.BaseType>, Vocabulary> known = new();
    static Vocabulary Names(ItemCatalog catalog) => known.GetValue(catalog.All, static rows => new(rows));
    static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    internal static bool BaseMatches(ItemCatalog.BaseType t, string value) => Same(t.Name, value) || Same(t.Id, value);

    internal string Check(Condition c)
    {
        if (!budget.Spend()) return "budget";
        string value = c.Value.Trim();
        if (!item.Identified && c.Field is "stat" or "tier") return "unidentified";
        bool? Range(long? n) => n is null || c.Min is null && c.Max is null ? null :
            (!c.Min.HasValue || n >= c.Min) && (!c.Max.HasValue || n <= c.Max);
        bool? met = c.Field switch
        {
            "baseType" when value.Length > 0 && Names(items).Bases.Contains(value) => BaseMatches(type, value),
            "itemClass" when value.Length > 0 && type.Class.Length > 0 && Names(items).Classes.Contains(value) => Same(type.Class, value),
            "rarity" when Enum.TryParse<ItemRarity>(value, true, out var rarity) && Same(rarity.ToString(), value)
                && Enum.IsDefined(rarity) && Enum.IsDefined(item.Rarity) => item.Rarity == rarity,
            "influence" when Enum.TryParse<ItemInfluence>(value, true, out var flag) && Same(flag.ToString(), value)
                && Enum.IsDefined(flag) => flag == ItemInfluence.None ? item.Influences == flag : (item.Influences & flag) != 0,
            "identified" => item.Identified,
            "corrupted" => item.Corrupted,
            "mirrored" => item.Mirrored,
            "itemLevel" => Range(item.ItemLevel),
            "quality" => Range(item.Quality),
            "stackSize" => Range(item.StackSize),
            "sockets" => Range(item.Sockets.Count),
            "links" => Range(item.Sockets.Count == 0 ? 0 : item.Links is { Count: > 0 } links ? links.Max() : 1),
            "mapTier" => Range(items.Stash.MapTier(item.TypeHash)),
            "stat" or "tier" when value.Length > 0 => Range(Stat(value, c.Field == "tier")),
            _ => null
        };
        if (budget.Exhausted) return "budget";
        return met == null ? "unknown" : met.Value != c.Not ? "match" : "miss";
    }

    IReadOnlyList<(ModCatalog.Mod Mod, int Weight)>? pool;
    IReadOnlySet<string>? plain;

    // Use the best visible explicit tier for a stat. Missing roll data,
    // unsupported domains or zero spawn weights are unknown, even under NOT.
    int? Tier(ModCatalog.Mod mod)
    {
        if (mod.GenerationType is not (ItemRolls.Prefix or ItemRolls.Suffix)) return null;
        if (mod.Name.Contains("Elevated ", StringComparison.Ordinal)) return 1;
        if (mod.Families.Count == 0 || mod.EssenceOnly) return null;
        pool ??= rolls.Pool(type, item with { ItemLevel = 100 });
        if (!budget.Spend(pool.Count)) return null;
        plain ??= rolls.TagsWith(type, ItemInfluence.None);
        bool influenced = mod.WeightFor(plain) <= 0;
        var levels = new HashSet<int>();
        bool present = false;
        foreach (var (other, weight) in pool)
        {
            if (weight <= 0) continue;
            if (other.Hash == mod.Hash) present = true;
            if (other.Level > mod.Level && other.Domain == mod.Domain && other.GenerationType == mod.GenerationType
                && other.ModType == mod.ModType && other.Families.SequenceEqual(mod.Families)
                && other.Stats.Select(s => s.Id).SequenceEqual(mod.Stats.Select(s => s.Id))
                && (other.WeightFor(plain) <= 0) == influenced)
                levels.Add(other.Level);
        }
        return present ? 1 + levels.Count : null;
    }

    long? Stat(string key, bool tier)
    {
        long? value = null;
        foreach (var roll in item.Mods)
        {
            if (!budget.Spend()) return null;
            if (roll.Section == ModSection.Hidden || tier && roll.Section != ModSection.Explicit) continue;
            if (items.Mods.ByHash(roll.Hash) is not { } mod) return null;
            for (int i = 0; i < mod.Stats.Count; i++)
            {
                if (!budget.Spend()) return null;
                var stat = mod.Stats[i];
                if (!Same(key, stat.Name) && key != stat.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)) continue;
                if (i >= roll.Values.Count) return null;
                if (!tier) value = (value ?? 0) + roll.Values[i];
                else if (Tier(mod) is int t) value = Math.Min(value ?? int.MaxValue, t);
                else return null;
            }
        }
        return value;
    }
}
