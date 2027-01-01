using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class RecombinatorPreview
{
    // Estimated Sentinel-era distribution. Each row is a pool of 0..6 affixes on ONE side,
    // columns are the initial desired count 0..3, before family and base restrictions.
    static readonly int[][] Counts318 =
    [
        [100, 0, 0, 0], [41, 59, 0, 0], [0, 67, 33, 0], [0, 40, 50, 10],
        [0, 10, 60, 30], [0, 0, 43, 57], [0, 0, 30, 70]
    ];

    internal static int[] CountChances(int count) => [.. Counts318[Math.Clamp(count, 0, 6)]];
    internal static int RecombinedLevel(int a, int b) => (int)Math.Clamp(((long)a + b) / 2, 1, 100);
    internal sealed record Affix318(int Index, int Side, ushort Hash, int[] Families);
    internal sealed record Distribution318(double[] Prefixes, double[] Suffixes, double[] Inclusion, bool FamilyConflict);

    static bool Conflict(Affix318 a, Affix318 b) => a.Hash == b.Hash || a.Families.Any(b.Families.Contains);

    internal static string? Refusal(Item a, Item b, string typeA, string typeB, bool ru)
    {
        if (!Classes318.Contains(typeA, StringComparer.Ordinal) || typeA != typeB)
            return ru ? "Для 3.18 выберите базы одного класса." : "3.18 requires bases of the same item class.";
        foreach (var item in new[] { a, b })
        {
            if (item.Rarity is not (ItemRarity.Normal or ItemRarity.Magic or ItemRarity.Rare) || !item.Components.Contains("Mods"))
                return ru ? "Нужна неуникальная база с модификаторами." : "Choose a non-unique base that supports modifiers.";
            if (!item.Identified || item.Corrupted || item.Mirrored || item.Foreseeing || item.MercenaryLocked
                || item.Stolen || item.Reservation != null || (item.HeaderFlags & Item.TradeLockedHeaderFlag) != 0)
                return ru ? "Предмет не опознан, повреждён, отражён или заблокирован." : "An item is unidentified, corrupted, mirrored or locked.";
            if (item.Sockets.Any(s => s.Gem != null))
                return ru ? "Сначала удалите камни." : "Remove socketed gems first.";
        }
        return null;
    }

    // Enumerate the small, bounded draw without rolling or making an output item. Both orders
    // are equally likely. A second copy increases the first draw's weight but cannot stack.
    internal static Distribution318 CombineItems(Affix318[] pool, int maxPrefix, int maxSuffix)
    {
        int prefixes = pool.Count(x => x.Side == 1), suffixes = pool.Length - prefixes;
        if (prefixes > 6 || suffixes > 6 || pool.Any(x => x.Side is not (1 or 2))) throw new ArgumentOutOfRangeException(nameof(pool));
        int[] blocked = new int[pool.Length];
        bool conflict = false;
        for (int i = 0; i < pool.Length; ++i)
            for (int j = 0; j < pool.Length; ++j)
                if (Conflict(pool[i], pool[j]))
                {
                    blocked[i] |= 1 << j;
                    conflict |= i != j;
                }

        var distribution = new Distribution318(new double[4], new double[4], new double[pool.Length], conflict);
        void Fill(int side, int need, int next, int excluded, int selected, int p, int s, double weight)
        {
            int open = 0;
            if (need > 0)
                for (int i = 0; i < pool.Length; ++i)
                    if (pool[i].Side == side && (excluded & (1 << i)) == 0) ++open;
            if (open > 0)
            {
                for (int i = 0; i < pool.Length; ++i)
                {
                    if (pool[i].Side != side || (excluded & (1 << i)) != 0) continue;
                    Fill(side, need - 1, next, excluded | blocked[i], selected | (1 << i),
                        p + (side == 1 ? 1 : 0), s + (side == 2 ? 1 : 0), weight / open);
                }
            }
            else if (next > 0) Fill(3 - side, next, 0, excluded, selected, p, s, weight);
            else
            {
                distribution.Prefixes[p] += weight;
                distribution.Suffixes[s] += weight;
                for (int i = 0; i < pool.Length; ++i)
                    if ((selected & (1 << i)) != 0) distribution.Inclusion[i] += weight;
            }
        }

        for (int p = 0; p <= 3; ++p)
            for (int s = 0; s <= 3; ++s)
            {
                double weight = Counts318[prefixes][p] * Counts318[suffixes][s] / 200d;
                if (weight == 0) continue;
                int wantP = Math.Min(maxPrefix, p), wantS = Math.Min(maxSuffix, s);
                Fill(1, wantP, wantS, 0, 0, 0, 0, weight);
                Fill(2, wantS, wantP, 0, 0, 0, 0, weight);
            }
        return distribution;
    }

    static int[] TierLevels(CachedState state, ItemCatalog.BaseType type, ModCatalog.Mod def)
    {
        if (def.Families.Count == 0) return [def.Level];
        return state.ItemCatalog!.Mods.All.Where(m => m.Domain == def.Domain && m.GenerationType == def.GenerationType
                && m.Families.SequenceEqual(def.Families) && m.Stats.Select(x => x.Id).SequenceEqual(def.Stats.Select(x => x.Id))
                && m.Level is >= 1 and <= 100 && m.WeightFor(type.Tags) > 0)
            .Select(m => m.Level).Append(def.Level).Distinct().OrderDescending().ToArray();
    }

    internal (int Status, object Payload) Compare318(string? pairRaw, string? revRaw, bool ru)
    {
        static (int, object) Error(int status, string code, string error) => (status, new { Ok = false, Code = code, Error = error });
        if (GetOrBuildCache(historical: true) is not { Available: true, ItemCatalog: not null } state)
            return Error(503, "unavailable", UnavailableText(ru));
        if (revRaw != null && (!int.TryParse(revRaw, out int rev) || rev != state.Revision))
            return Error(409, "conflict", ru ? "Обновите каталог." : "Refresh the catalog.");
        if (string.IsNullOrWhiteSpace(pairRaw) || pairRaw.Length > MaxParamLength)
            return Error(422, "range", ru ? "Нужна пара предметов." : "An item pair is required.");
        if (!TryParsePair(pairRaw, state, ru, out var a, out var typeA, out var modsA,
            out var b, out var typeB, out var modsB, out var parseError)) return Error(422, "range", parseError);
        if (Refusal(a, b, typeA.Class, typeB.Class, ru) is { } reason) return Error(422, "refusal", reason);

        Affix318 Affix(int i) => new(i, state.Mods[i].Def.GenerationType, state.Mods[i].Def.Hash, state.Mods[i].Families);
        var pool = modsA.Concat(modsB).Select(Affix).ToArray();
        foreach (var item in new[] { modsA, modsB })
        {
            if (item.Count(i => state.Mods[i].Def.GenerationType == 1) > 3 || item.Count(i => state.Mods[i].Def.GenerationType == 2) > 3)
                return Error(422, "limit", ru ? "Максимум 3 префикса и 3 суффикса на предмет." : "At most 3 prefixes and 3 suffixes per item.");
            foreach (int i in item)
            {
                if (state.Mods[i].Def.Id.Contains("Veiled", StringComparison.OrdinalIgnoreCase))
                    return Error(422, "veiled", ru ? "Завуалированные свойства недоступны." : "Veiled modifiers are unavailable.");
                if (item.Any(j => i != j && Conflict(Affix(i), Affix(j))))
                    return Error(422, "family", ru ? "На одном предмете повторяется семейство свойств." : "An input has conflicting modifier families.");
            }
        }
        var basis = state.Bases.First(x => x.BaseType == typeA);
        var dist = CombineItems(pool, basis.MaxPrefix, basis.MaxSuffix);
        int level = RecombinedLevel(a.ItemLevel, b.ItemLevel);
        var affixes = pool.Select((mod, i) =>
        {
            var entry = state.Mods[mod.Index];
            var levels = TierLevels(state, i < modsA.Length ? typeA : typeB, entry.Def);
            int tier = Array.IndexOf(levels, entry.Def.Level) + 1;
            return new
            {
                Item = i < modsA.Length ? 1 : 2, Label = ru ? entry.LabelRu : entry.LabelEn,
                Tier = tier, CanUpgrade = tier > 1 && levels[tier - 2] <= level, CanDowngrade = tier < levels.Length,
                Chance = Math.Round(dist.Inclusion[i], 4)
            };
        }).ToArray();
        int prefixes = pool.Count(x => x.Side == 1);
        return (200, new
        {
            Ok = true, Mode = "3.18", Revision = state.Revision, Level = level,
            Base0 = typeA.Name, Base1 = typeB.Name, PrefixPool = prefixes, SuffixPool = pool.Length - prefixes,
            dist.FamilyConflict, dist.Prefixes, dist.Suffixes, Affixes = affixes
        });
    }
}
