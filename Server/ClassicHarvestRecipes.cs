using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class ClassicHarvestEngine
{
    // One immutable input per craft, including the metacraft snapshot. A failed candidate never changes the item.
    sealed class HarvestRoll(ItemCatalog catalog, ItemRolls rolls, Item original, ClassicHarvestRecipe recipe,
        ClassicHarvestConfig cfg, Random rng, AffixTierWindowConfig? tierWindow, PerfectRollsConfig? perfect)
    {
        readonly MetacraftRules? _rules = cfg.RespectMetamods || recipe.Kind >= ClassicHarvestKind.RemoveNon
            ? new(original, catalog.Mods) : null;
        readonly HashSet<int> _fractured = [.. original.FracturedIndexes()];
        internal string Refusal { get; private set; } = "no_eligible_reroll";

        bool Match(ModCatalog.Mod mod) => recipe.Tag is null || Matches(mod, recipe.Tag, cfg.LiteralElemental);

        bool Protected(int index, ModCatalog.Mod mod)
        {
            if (_fractured.Contains(index) || _rules?.Protected(index) == true || _rules?.Allows(mod) == false)
                return true;
            if (recipe.Kind < ClassicHarvestKind.RemoveNon) return false;
            foreach (var stat in mod.Stats)
                if (stat.Id is Stat.ItemGenerationCannotChangePrefixes or Stat.ItemGenerationCannotChangeSuffixes
                    or Stat.ItemGenerationCannotRollAttackAffixes or Stat.ItemGenerationCannotRollCasterAffixes
                    or Stat.ItemGenerationCanHaveMultipleCraftedMods) return true;
            return false;
        }

        internal Item? Run() => recipe.Kind switch
        {
            ClassicHarvestKind.Augment or ClassicHarvestKind.AugmentLucky => Augment(),
            ClassicHarvestKind.Remove or ClassicHarvestKind.RemoveAdd or ClassicHarvestKind.RemoveNon => Replace(),
            ClassicHarvestKind.KeepPrefixes => KeepSide(ItemRolls.Suffix),
            ClassicHarvestKind.KeepSuffixes => KeepSide(ItemRolls.Prefix),
            ClassicHarvestKind.Randomise or ClassicHarvestKind.LuckyAll or ClassicHarvestKind.LuckyPrefixes
                or ClassicHarvestKind.LuckySuffixes => Values(),
            ClassicHarvestKind.Reforge or ClassicHarvestKind.ReforgeMore or ClassicHarvestKind.ReforgeBest => Reforge(),
            ClassicHarvestKind.Fracture or ClassicHarvestKind.FracturePrefix or ClassicHarvestKind.FractureSuffix => Fracture(),
            ClassicHarvestKind.UpgradeMagic or ClassicHarvestKind.UpgradeMagicHigh => Upgrade(),
            _ => null,
        };

        List<(ModCatalog.Mod Mod, int Weight)> Pool(Item item, bool tagged = false, int side = 0, bool high = false)
        {
            var pool = rolls.AffixesToAdd(item, ItemCapacity.Of(rolls, item), respectMetamods: false)
                .Where(p => p.Weight > 0 && (side == 0 || p.Mod.GenerationType == side)
                    && (!tagged || Match(p.Mod)) && _rules?.Allows(p.Mod) != false).ToList();
            if (!high) return pool;
            var top = pool.GroupBy(p => p.Mod.ModType).ToDictionary(g => g.Key, g => g.Max(p => p.Mod.Level));
            pool.RemoveAll(p => p.Mod.Level < top[p.Mod.ModType]);
            return pool;
        }

        // Restrict tier and value corrections to the new line. Older lines, even an identical fractured tier,
        // must survive the whole transaction unchanged. A high-tier upgrade already chose its highest tier.
        Item? Add(Item item, IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> pool, bool tagged = false)
        {
            if (pool.Count == 0) return null;
            var (next, index) = AddExplicitWithIndex(catalog.Mods, item, PickWeighted(pool, rng), rng);
            if (recipe.Kind != ClassicHarvestKind.UpgradeMagicHigh)
            {
                var windowed = AffixTierWindowEngine.ApplyToCraftedIndices(catalog, rolls, next, tierWindow, rng, [index]);
                if (!ReferenceEquals(next, windowed) && catalog.Mods.ByHash(windowed.Mods[index].Hash) is { } replacement
                    && (!tagged || Match(replacement)) && _rules?.Allows(replacement) != false)
                {
                    var mods = next.Mods.ToArray();
                    mods[index] = windowed.Mods[index];
                    next = next with { Mods = mods };
                }
            }
            var line = next.Mods[index];
            if (catalog.Mods.ByHash(line.Hash) is not { } mod) return null;
            var final = recipe.Kind == ClassicHarvestKind.AugmentLucky
                ? BetterValues(mod, line, mod.Roll(line.Section, rng)) : line;
            final = Perfect(final, mod);
            if (!ReferenceEquals(final, line))
            {
                var mods = next.Mods.ToArray();
                mods[index] = final;
                next = next with { Mods = mods };
            }
            return ItemCapacity.Fits(catalog, rolls, next) ? next : null;
        }

        ItemMod Perfect(ItemMod line, ModCatalog.Mod mod)
        {
            if (perfect is not { Enabled: true, ApplyToCraftingBench: true } ||
                !PerfectRollsEngine.CanEdit(original, perfect.MinItemLevel) ||
                !(line.Section == ModSection.Explicit ? perfect.PerfectExplicitMods : perfect.PerfectImplicitMods))
                return line;
            return PerfectRollsEngine.Improve(line, mod, null);
        }

        Item? Augment()
        {
            Refusal = "no_eligible_add";
            return Add(original, Pool(original, tagged: true), tagged: true);
        }

        Item? Replace()
        {
            bool removeOnly = recipe.Kind == ClassicHarvestKind.Remove;
            Refusal = removeOnly ? "no_eligible_remove" : "no_eligible_remove_add";
            var choices = new List<(Item Item, List<(ModCatalog.Mod Mod, int Weight)> Pool)>();
            for (int i = 0; i < original.Mods.Count; i++)
            {
                var line = original.Mods[i];
                if (line.Section != ModSection.Explicit || catalog.Mods.ByHash(line.Hash) is not { } mod
                    || Protected(i, mod) || Match(mod) == (recipe.Kind == ClassicHarvestKind.RemoveNon)) continue;
                var without = original with { Mods = original.Mods.Where((_, pos) => pos != i).ToArray() };
                if (!ItemCapacity.Fits(catalog, rolls, without)) continue;
                if (removeOnly) choices.Add((without, []));
                else if (Pool(without, tagged: true) is { Count: > 0 } pool) choices.Add((without, pool));
            }
            if (choices.Count == 0) return null;
            var chosen = choices[rng.Next(choices.Count)];
            return removeOnly ? chosen.Item : Add(chosen.Item, chosen.Pool, tagged: true);
        }

        Item Kept(int rerollSide = 0) => original with
        {
            Mods = original.Mods.Where((line, index) => line.Section != ModSection.Explicit
                || catalog.Mods.ByHash(line.Hash) is not { } mod || Protected(index, mod)
                || rerollSide != 0 && mod.GenerationType != rerollSide).ToArray(),
        };

        Item? KeepSide(int side)
        {
            var item = Kept(side);
            var max = ItemCapacity.Of(rolls, item);
            int cap = side == ItemRolls.Prefix ? max.Prefix : max.Suffix;
            int kept = item.Mods.Count(m => m.Section == ModSection.Explicit && catalog.Mods.ByHash(m.Hash)?.GenerationType == side);
            int desired = cap <= 1 ? cap : Math.Min(cap, rng.Next(12) switch { < 8 => 1, < 11 => 2, _ => 3 });
            int count = Math.Min(cap, Math.Max(desired, kept + 1)) - kept;
            for (int n = 0; n < count; n++)
            {
                if (Add(item, Pool(item, side: side)) is not { } next) break;
                item = next;
            }
            return item.Mods.SequenceEqual(original.Mods) ? null : item;
        }

        Item? Values()
        {
            var mods = original.Mods.ToArray();
            bool any = false;
            for (int i = 0; i < mods.Length; i++)
            {
                var line = mods[i];
                if (line.Section != ModSection.Explicit
                    && !(line.Section == ModSection.Implicit && recipe.Kind == ClassicHarvestKind.LuckyAll)) continue;
                if (catalog.Mods.ByHash(line.Hash) is not { } mod || Protected(i, mod) || !Match(mod)
                    || recipe.Kind == ClassicHarvestKind.LuckyPrefixes && mod.GenerationType != ItemRolls.Prefix
                    || recipe.Kind == ClassicHarvestKind.LuckySuffixes && mod.GenerationType != ItemRolls.Suffix
                    || AffixTierWindowEngine.OutsideRollRange(line, mod)) continue;
                var rolled = mod.Roll(line.Section, rng);
                if (recipe.Kind != ClassicHarvestKind.Randomise)
                    rolled = BetterValues(mod, rolled, mod.Roll(line.Section, rng));
                var numbers = line.Values.ToArray();
                bool variable = false;
                for (int j = 0; j < numbers.Length; j++)
                {
                    var (min, max) = mod.RangeAt(j);
                    if (min == max || !CanReroll(mod, j)) continue;
                    numbers[j] = rolled.Values[j];
                    variable = true;
                }
                if (!variable) continue;
                mods[i] = Perfect(line with { Values = numbers }, mod);
                any = true;
            }
            return any ? original with { Mods = mods } : null;
        }

        Item? Reforge()
        {
            var basis = Kept();
            int kept = basis.Mods.Count(m => m.Section == ModSection.Explicit);
            return BestReforge(catalog, recipe, cfg.LiteralElemental, RollCandidate);

            Item? RollCandidate()
            {
                int count = Math.Max(1, rolls.RareAffixCount(basis, rng) - kept);
                var current = basis with { NameWords = rolls.RareName(basis, rng) };
                for (int j = 0; j < count; j++)
                {
                    bool guarantee = j == 0 && recipe.Tag != null;
                    if (Add(current, Pool(current, tagged: guarantee), tagged: guarantee) is not { } next) break;
                    current = next;
                }
                return current.Mods.Count == basis.Mods.Count ? null : current;
            }
        }

        Item? Fracture()
        {
            Refusal = "fracture_threshold";
            int side = recipe.Kind switch
            {
                ClassicHarvestKind.FracturePrefix => ItemRolls.Prefix,
                ClassicHarvestKind.FractureSuffix => ItemRolls.Suffix,
                _ => 0,
            };
            var candidates = new List<int>();
            int count = 0;
            var lines = original.Mods.ToList();
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Section != ModSection.Explicit || catalog.Mods.ByHash(lines[i].Hash) is not { } mod
                    || side != 0 && mod.GenerationType != side) continue;
                count++;
                if (!Protected(i, mod)) candidates.Add(i);
            }
            if (count < (side == 0 ? 5 : 3) || candidates.Count == 0) return null;
            int pos = candidates[rng.Next(candidates.Count)];
            int first = lines.FindIndex(line => line.Section == ModSection.Explicit);
            var fractured = lines[pos];
            lines.RemoveAt(pos);
            lines.Insert(first, fractured);
            return original with { Mods = lines, FracturedCount = 1 };
        }

        Item? Upgrade()
        {
            Refusal = "capacity";
            var item = original with { Rarity = ItemRarity.Rare };
            var cap = ItemCapacity.Of(rolls, item);
            var used = ItemCapacity.Used(catalog, item);
            if (!ItemCapacity.Fits(catalog, rolls, item)
                || cap.Prefix - used.Prefix + cap.Suffix - used.Suffix < recipe.Count) return null;
            for (int i = 0; i < recipe.Count; i++)
            {
                var pool = Pool(item, high: recipe.Kind == ClassicHarvestKind.UpgradeMagicHigh);
                if (Add(item, pool) is not { } next) return null;
                item = next;
            }
            return item with { NameWords = rolls.RareName(item, rng) };
        }
    }

    static bool CanReroll(ModCatalog.Mod mod, int index)
    {
        if (StatBounds.IsProtectedStat(mod, index)) return false;
        var name = mod.Stats[index].Name;
        return !name.StartsWith("local_display_", StringComparison.Ordinal)
            && !(name.StartsWith("local_has_", StringComparison.Ordinal) && name.Contains("socket", StringComparison.Ordinal));
    }

    internal static ItemMod BetterValues(ModCatalog.Mod mod, ItemMod first, ItemMod second)
    {
        var values = first.Values.ToArray();
        for (int i = 0; i < values.Length; i++)
        {
            if (!CanReroll(mod, i)) continue;
            int candidate = second.Values[i];
            bool lower = ExcitingEngine.LessIsBetter(mod.Stats[i].Name);
            if (lower ? candidate < values[i] : candidate > values[i]) values[i] = candidate;
        }
        return first with { Values = values };
    }

    internal static Item? BestReforge(ItemCatalog catalog, ClassicHarvestRecipe recipe, bool literal, Func<Item?> next)
    {
        int attempts = recipe.Kind switch
        {
            ClassicHarvestKind.ReforgeBest => 10,
            ClassicHarvestKind.ReforgeMore => 3,
            _ => 1,
        };
        Item? best = null;
        double bestScore = double.NegativeInfinity;
        for (int i = 0; i < attempts; i++)
        {
            if (next() is not { } candidate) continue;
            double score = ReforgeScore(catalog, candidate, recipe.Tag, literal);
            if (score <= bestScore) continue;
            best = candidate;
            bestScore = score;
        }
        return best;
    }

    internal static double ReforgeScore(ItemCatalog catalog, Item item, string? tag, bool literal)
    {
        int total = 0, count = 0;
        foreach (var line in item.Mods)
        {
            if (line.Section != ModSection.Explicit || catalog.Mods.ByHash(line.Hash) is not { } mod) continue;
            count++;
            total += tag is null ? mod.Level : Matches(mod, tag, literal) ? 1 : 0;
        }
        return tag != null || count == 0 ? total : (double)total / count;
    }
}
