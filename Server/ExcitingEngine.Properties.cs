using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class ExcitingEngine
{
    static bool Hit(double chance, double multiplier, Random rng) =>
        chance > 0 && double.IsFinite(chance) && multiplier > 0 && double.IsFinite(multiplier)
        && rng.NextDouble() * 100 < Math.Min(100, chance * multiplier);

    // GemType.Level recognises exactly -1. Other negative values survive a save but decode as level zero.
    static Item EmpowerGem(ItemCatalog items, ItemCatalog.BaseType type, Item item, EmpoweredGemsConfig cfg,
        double mult, Random rng, List<string> effects)
    {
        if (!type.Supported || item.StackSize != 1 || item.GemExperience < -1
            || items.Gem(type) is not { MaxLevel: > 0, Variants.Count: > 0 } gem
            || (uint)item.GemVariant >= gem.Variants.Count || !gem.Variant(item.GemVariant).Creatable) return item;
        bool level = cfg.MaxOverLevel > 0 && item.GemExperience >= 0 && gem.Level(-1) == gem.MaxLevel + 1;
        int cap = Math.Clamp(cfg.MaxQuality, 20, 30);
        bool quality = cap > Math.Max(20, (int)item.Quality);
        if ((!level && !quality) || !Hit(cfg.ChancePct, mult, rng)) return item;
        if (level && (!quality || rng.Next(2) == 0))
        {
            effects.Add($"Empowered Gem L{gem.MaxLevel + 1}");
            return item with { GemExperience = -1 };
        }
        byte rolled = (byte)rng.Next(Math.Max(21, item.Quality + 1), cap + 1);
        effects.Add($"Empowered Gem Q{rolled}%");
        return item with { Quality = rolled };
    }

    // AscendancyCatalog already joins PassiveSkills, Ascendancy and the actual normal graph.
    // Intersect it with this league's tree and exclude both halves of every multiple-choice gate.
    readonly ConditionalWeakTable<PassiveTree, ushort[]> _ascendantNodes = new();
    internal static ushort[] AscendantNodes(PassiveTree tree) =>
        Game.Ascendancies.Definitions.Where(d => d.Identity.Family == AscendancyFamily.Normal)
            .SelectMany(d => d.Nodes.Values)
            .Where(n => !n.IsStart && !n.IsChoice && !n.IsChoiceOption && n.Id != 0
                && tree.Find(n.Id) is { IsAscendancy: true, IsNotable: true, IsKeystone: false, IsMastery: false,
                    IsJewelSocket: false, IsProxy: false, IsExpansion: false, IsStart: false, PointsGranted: 0,
                    Stats.Count: > 0, Name.Length: > 0 } node && node.Id == n.PassiveId
                && !node.Name.Contains("[DNT]", StringComparison.OrdinalIgnoreCase)
                && !node.Name.Contains("[UNUSED]", StringComparison.OrdinalIgnoreCase))
            .Select(n => n.Id).Distinct().Order().ToArray();

    static readonly uint[] GrantStats = [Stat.ModGrantedPassiveHash, Stat.ModGrantedPassiveHash2,
        Stat.ModGrantedPassiveHash3, Stat.ModGrantedPassiveHash4, Stat.ModGrantedPassiveHash5];

    internal static IEnumerable<ModCatalog.Mod> GrantedPassives(ModCatalog mods)
    {
        for (int i = 0; i < GrantStats.Length; i++)
            if (mods.ById(ItemAnoints.GrantedPassiveModIds[i]) is { Row: >= 0, Stats.Count: 1 } mod
                && mod.Stats[0].Id == GrantStats[i] && mods.ByHash(mod.Hash)?.Id == mod.Id)
                yield return mod;
    }

    bool TryAscendant(ExcitingCatalogs catalogs, ItemCatalog.BaseType type, ref Item item,
        AscendantJewelsConfig cfg, double mult, Random rng, List<string> effects)
    {
        // Ordinary bases only. Never reuse a unique/radius jewel or alter a socket limit from item rules.
        if (item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare)
            || type.Id is not ("Metadata/Items/Jewels/JewelStr" or "Metadata/Items/Jewels/JewelDex" or "Metadata/Items/Jewels/JewelInt")
            || !type.Supported || catalogs.Passives is not { } tree || Game.Ascendancies is null
            || !Hit(cfg.ChancePct, mult, rng) || !ItemCapacity.Fits(catalogs.Items, catalogs.Rolls, item)) return false;
        var mods = catalogs.Items.Mods;
        foreach (var existing in item.Mods)
        {
            if (mods.ByHash(existing.Hash) is not { } def || def.Stats.Any(s => ItemAnoints.IsGrantedPassiveStat(s.Id)
                || s.Id is Stat.UniqueJewelGrantsNotableHashPart1 or Stat.UniqueJewelGrantsNotableHashPart2)) return false;
        }
        var nodes = _ascendantNodes.GetValue(tree, AscendantNodes);
        var grants = GrantedPassives(mods).ToArray();
        int limit = Math.Min(Math.Clamp(cfg.MaxNodes, 1, 3), Math.Min(nodes.Length, grants.Length));
        if (limit == 0) return false;
        int count = rng.Next(1, limit + 1);
        var choices = nodes.ToArray();
        var lines = item.Mods.ToList();
        int at = lines.FindLastIndex(m => m.Section == ModSection.Implicit) + 1;
        for (int i = 0; i < count; i++)
        {
            int j = rng.Next(i, choices.Length);
            (choices[i], choices[j]) = (choices[j], choices[i]);
            lines.Insert(at++, new ItemMod(ModSection.Implicit, grants[i].Hash, [choices[i]]));
        }
        item = item with { Mods = lines, RequiredLevel = null };
        effects.Add("Ascendant Jewel · " + string.Join(", ", choices.Take(count).Select(id => tree.Find(id)!.Name)));
        return true;
    }

    internal static int JackpotSize(JackpotConfig cfg, double mult, Random rng) =>
        !cfg.Enabled ? 0 : Hit(cfg.FourPct, mult, rng) ? 4 : Hit(cfg.ThreePct, mult, rng) ? 3 :
        Hit(cfg.TwoPct, mult, rng) ? 2 : 0;

    enum Property { Alva, Syndicate, Delve, Fractured, Implicit, Empowered }

    bool TryJackpot(ExcitingCatalogs catalogs, ItemCatalog.BaseType type, ref Item item, ExcitingBalanceConfig cfg,
        double mult, Random rng, List<string> effects)
    {
        int want = JackpotSize(cfg.Jackpot, mult, rng);
        if (want == 0) return false;
        var current = item;
        var options = new List<Property>(6);
        void AddPool(Property kind, SpecialModRule rule)
        {
            if (rule.Enabled && current.ItemLevel >= rule.MinItemLevel
                && AllowsRarity(current.Rarity, rule.AllowMagic, rule.AllowRare, false)) options.Add(kind);
        }
        AddPool(Property.Alva, cfg.SpecialMods.Alva);
        AddPool(Property.Syndicate, cfg.SpecialMods.Veiled);
        AddPool(Property.Delve, cfg.SpecialMods.Delve);
        AddPool(Property.Fractured, cfg.SpecialMods.Fractured);
        var imp = cfg.Implicits;
        if (imp.Enabled && AllowsRarity(item.Rarity, imp.AllowMagic, imp.AllowRare, imp.AllowUnique))
            options.Add(Property.Implicit);
        var emp = cfg.Empowered;
        if (emp.Enabled && AllowsRarity(item.Rarity, emp.AllowMagic, emp.AllowRare, emp.AllowUnique))
            options.Add(Property.Empowered);
        if (options.Count < want) return false;

        // Each kind gets at most one try. Keep changed lines until the whole trial has succeeded.
        // Empower last: a later prefix/suffix replacement must not discard the empowered stat.
        var order = options.ToArray();
        rng.Shuffle(order);
        var labels = new List<string>(want);
        var locked = new HashSet<ushort>();
        int index = Array.IndexOf(order, Property.Empowered);
        bool empower = index >= 0 && index < want;
        foreach (var kind in order)
        {
            if (labels.Count == want - (empower ? 1 : 0)) break;
            if (kind == Property.Empowered) continue;
            Item candidate;
            string label;
            if (kind == Property.Implicit)
            {
                if (!TryApplyUniqueImplicits(catalogs, current, type, 1, imp, rng, out candidate, out label, jackpot: true)) continue;
            }
            else if (kind == Property.Fractured)
            {
                if (!TryApplyVanillaFracture(current, 1, rng, out candidate, out _)) continue;
                label = "Fractured";
            }
            else
            {
                string pool = kind switch { Property.Alva => "alva", Property.Syndicate => "veiled", _ => "delve" };
                if (!TryApplySpecialPoolMod(catalogs, current, type, pool, rng, out candidate, out _, jackpot: true)) continue;
                label = kind.ToString();
            }
            if (candidate.Rarity != ItemRarity.Unique && !ItemCapacity.Fits(catalogs.Items, catalogs.Rolls, candidate)
                || locked.Any(hash => !candidate.Mods.Any(m => m.Hash == hash))) continue;
            if (kind != Property.Fractured)
            {
                var added = candidate.Mods.FirstOrDefault(m => !current.Mods.Any(old => old.Hash == m.Hash));
                if (added is null) continue;
                locked.Add(added.Hash);
            }
            labels.Add(label);
            current = candidate;
        }
        if (labels.Count == want - 1 && options.Contains(Property.Empowered)
            && TryApplyEmpowered(catalogs, current, emp, rng, out var stronger, out var bonus))
        {
            labels.Add(bonus);
            current = stronger;
        }
        if (labels.Count != want) return false;
        item = current;
        effects.Add($"Jackpot ×{want}");
        effects.AddRange(labels);
        return true;
    }
}
