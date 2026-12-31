using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record ForcedExciting(
    Player For,
    bool WellRolled = false,
    bool Fractured = false,
    bool Alva = false,
    bool Veiled = false,
    bool Delve = false,
    int Implicits = 0,
    bool Empowered = false,
    bool Extra = false);

public readonly record struct ExcitingCatalogs(ItemCatalog Items, ItemRolls Rolls, UniqueCatalog Uniques, ItemDrops Drops)
{
    public static ExcitingCatalogs For(Player player) => new(Game.ItemsFor(player), Game.RollsFor(player),
        Game.UniquesFor(player), Game.DropsFor(player));
}

public sealed class ExcitingEngine
{
    static readonly string[] SlotWords =
    [
        "local_", "socketed", "ring", "amulet", "belt", "quiver", "shield", "off_hand", "main_hand", "weapon", "boots",
        "gloves", "helmet", "body_armour", "flask", "jewel", "wand", "bow", "staff", "sword", "axe", "mace", "claw",
        "dagger", "sceptre", "one_hand", "two_hand", "dual_wield", "wielding", "while_holding", "unarmed", "this_item",
        "item_", "radius", "passive",
    ];

    static readonly string[] AlvaArchitectNames =
    [
        "Tacati", "Matatl", "Topotante", "Guatelitzi", "Puhuarte", "Xopec", "Citaqualotl",
    ];

    static readonly HashSet<string> JewelClasses = new(StringComparer.OrdinalIgnoreCase) { "Jewel", "AbyssJewel" };
    static readonly HashSet<string> NotGear = new(StringComparer.OrdinalIgnoreCase)
    {
        "Jewel", "AbyssJewel", "AnimalCharm", "AtlasRelic", "Map", "MapKey", "MapFragment",
        "Relic", "SanctumRelic", "Tincture", "HeistContract", "HeistBlueprint", "BrequelFruit",
    };

    static bool IsEquipment(ItemCatalog.BaseType type) =>
        !NotGear.Contains(type.Class) && (ItemDrops.EquipmentClasses.Contains(type.Class) || type.Class == "FishingRod");

    [Flags] enum Theme { None = 0, Offence = 1, Defence = 2, Speed = 4, Ailment = 8, Scaling = 16, Utility = 32 }

    static readonly (Theme Theme, Regex Words)[] Themes =
    [
        (Theme.Speed, new(@"movement_velocity|movement_speed|onslaught|phasing|flask_effect|action_speed", RegexOptions.CultureInvariant)),
        (Theme.Ailment, new(@"ailment|ignite|chill|freez|shock|poison|bleed|stun|curse|elusive|blind|maim|hinder|avoid_|immun|_on_self", RegexOptions.CultureInvariant)),
        (Theme.Scaling, new(@"_per_|per_\d|for_each|_charge|charges|aura|reservation|gem_level|_gems_|socketed|minion|totem|brand", RegexOptions.CultureInvariant)),
        (Theme.Defence, new(@"life|energy_shield|armour|evasion|resist|block|suppress|damage_taken|damage_reduction|regenerat|recoup|fortif|dodge|recover|leech_from", RegexOptions.CultureInvariant)),
        (Theme.Offence, new(@"damage|attack_speed|cast_speed|critical|penetrat|accuracy|projectile|area_of_effect|chain|pierce|impale|skill_effect_duration|added_", RegexOptions.CultureInvariant)),
    ];

    static readonly Regex LowerIsBetter = new(
        @"damage_taken_(from_hits_|over_time_|from_crit_)?\+|_cost_\+|charges_used_\+|requirements?_\+"
        + @"|^(local_)?self_.*(duration|effect)_\+%|(curse|chill|shocked)_effect(iveness)?_on_self_\+%|ailment_on_self_duration_\+%"
        + @"|against_self|^self_.*damage_on_.*skill_use|life_taken_per_minute|reservation_efficiency_-2%_per_1|^-%_of_your",
        RegexOptions.CultureInvariant);

    static readonly Regex OnEnemies = new(@"enem(y|ies).*damage_taken|ailment_types|chilling_areas", RegexOptions.CultureInvariant);

    sealed class UniqueModSource(ModCatalog.Mod mod, bool bound, Dictionary<int, (int Min, int Max)> ranges, string unique, Theme theme)
    {
        public ModCatalog.Mod Mod => mod;
        public bool Bound => bound;
        public Dictionary<int, (int Min, int Max)> Ranges => ranges;
        public string Unique => unique;
        public Theme Theme => theme;
        public HashSet<string> Classes { get; } = new(StringComparer.OrdinalIgnoreCase);
        public bool Jewel => Classes.Overlaps(JewelClasses);
        public bool Gear => Classes.Any(c => !NotGear.Contains(c));
        public double Weight;
    }

    sealed class SpecialModPools(
        List<ModCatalog.Mod> alva,
        List<ModCatalog.Mod> veiled,
        List<ModCatalog.Mod> delve)
    {
        public List<ModCatalog.Mod> Alva => alva;
        public List<ModCatalog.Mod> Veiled => veiled;
        public List<ModCatalog.Mod> Delve => delve;
    }

    readonly ConditionalWeakTable<ItemCatalog, List<UniqueModSource>> _uniqueModPools = new();
    readonly ConditionalWeakTable<ItemCatalog, SpecialModPools> _specialPools = new();
    readonly ConditionalWeakTable<ItemCatalog, List<ItemCatalog.BaseType>> _slots = new();
    readonly ConditionalWeakTable<ItemCatalog, Dictionary<(UniqueModSource, string), bool>> _placeable = new();

    public void ClearCaches()
    {
        _uniqueModPools.Clear();
        _specialPools.Clear();
        _slots.Clear();
        _placeable.Clear();
    }

    public (Item Item, List<string> Effects, bool IsExciting) ProcessItem(
        ExcitingCatalogs catalogs,
        Item item,
        ExcitingBalanceConfig cfg,
        double chanceMultiplier,
        Random rng,
        ForcedExciting? forced)
    {
        var effects = new List<string>();
        if (item.Mirrored || item.Corrupted) return (item, effects, false);
        var catalog = catalogs.Items;
        if (catalog.ByHash(item.TypeHash) is not { } type) return (item, effects, false);
        if (!type.Components.Contains("Mods") || type.Components.Contains("Map") || type.Components.Contains("MapKey"))
            return (item, effects, false);

        // Protect Cluster Jewels, Timeless Jewels, Forbidden Flame / Forbidden Flesh
        if (IsProtectedJewel(type, item, catalogs))
            return (item, effects, false);

        var now = item;
        bool excitingHit = false, boundsChecked = false;
        double mult = double.IsFinite(chanceMultiplier) ? Math.Max(0, chanceMultiplier) : 0;

        // 1) Well-Rolled (strictly within 3+3 / 2+2 / 1+1)
        if ((forced?.WellRolled == true || cfg.WellRolled.IsActive)
            && IsWellRolledTarget(type, now, cfg.WellRolled, forced?.WellRolled == true))
        {
            var rolled = ApplyWellRolled(catalogs, now, type, cfg.WellRolled, cfg.Scaling.ScaleWellRolledWithDifficulty ? mult : 1.0, rng, forced?.WellRolled == true);
            if (!ReferenceEquals(rolled, now))
            {
                now = rolled;
                effects.Add("Well-Rolled");
            }
        }

        // 2) Special Mods (strictly within 3+3 / 2+2 / 1+1)
        if (IsGearOrJewel(type) && now.Rarity is ItemRarity.Magic or ItemRarity.Rare)
        {
            var sm = cfg.SpecialMods;
            if ((forced?.Alva == true || RollChance(sm.Alva, now, mult, rng))
                && TryApplySpecialPoolMod(catalogs, now, type, "alva", rng, out var withAlva, out var alvaDesc))
            {
                now = withAlva;
                effects.Add($"Alva ({alvaDesc})");
            }

            if ((forced?.Veiled == true || RollChance(sm.Veiled, now, mult, rng))
                && TryApplySpecialPoolMod(catalogs, now, type, "veiled", rng, out var withVeiled, out var veiledDesc))
            {
                now = withVeiled;
                effects.Add($"Syndicate ({veiledDesc})");
            }

            if ((forced?.Delve == true || RollChance(sm.Delve, now, mult, rng))
                && TryApplySpecialPoolMod(catalogs, now, type, "delve", rng, out var withDelve, out var delveDesc))
            {
                now = withDelve;
                effects.Add($"Delve ({delveDesc})");
            }

            if ((forced?.Fractured == true || RollChance(sm.Fractured, now, mult, rng))
                && TryApplyVanillaFracture(now, Math.Clamp(sm.Fractured.Count, 1, 2), rng, out var withFrac, out int fracCount))
            {
                now = withFrac;
                effects.Add(fracCount == 1 ? "Fractured" : $"Fractured ×{fracCount}");
            }
        }

        // 3) Exciting Items (Unique Implicits, Empowered, Experimental Extra Fractured)
        if (IsGearOrJewel(type) && now.Rarity is ItemRarity.Magic or ItemRarity.Rare or ItemRarity.Unique)
        {
            bool doExtra = forced?.Extra == true
                || (cfg.ExtraFractured.Enabled && AllowsRarity(now.Rarity, cfg.ExtraFractured.AllowMagic, cfg.ExtraFractured.AllowRare, cfg.ExtraFractured.AllowUnique)
                    && RollOneIn(cfg.ExtraFractured.ChanceOneIn, mult, rng));

            int doImplicits = forced is { Implicits: > 0 }
                ? forced.Implicits
                : (cfg.Implicits.Enabled && AllowsRarity(now.Rarity, cfg.Implicits.AllowMagic, cfg.Implicits.AllowRare, cfg.Implicits.AllowUnique)
                    ? RollImplicitsCount(cfg.Implicits, mult, rng)
                    : 0);

            bool doEmpowered = forced?.Empowered == true
                || (cfg.Empowered.Enabled && AllowsRarity(now.Rarity, cfg.Empowered.AllowMagic, cfg.Empowered.AllowRare, cfg.Empowered.AllowUnique)
                    && RollOneIn(cfg.Empowered.ChanceOneIn, mult, rng));

            if (doExtra && TryApplyExtraFractured(catalogs, now, cfg.ExtraFractured, cfg.Implicits.Blacklist, rng, out var withExtra, out var extraLabel))
            {
                now = withExtra;
                effects.Add(extraLabel);
                excitingHit = true;
            }

            if (doImplicits > 0 && TryApplyUniqueImplicits(catalogs, now, type, doImplicits, cfg.Implicits, rng, out var withImp, out var impLabel))
            {
                now = withImp;
                effects.Add(impLabel);
                excitingHit = true;
            }

            if (doEmpowered && TryApplyEmpowered(catalogs, now, cfg.Empowered, rng, out var withEmp, out var empLabel))
            {
                now = withEmp;
                boundsChecked = true;
                effects.Add(empLabel);
                excitingHit = true;
            }

            if (excitingHit && cfg.Presentation.MarkSynthesised)
                now = now with { Synthesised = true };
        }

        if (!boundsChecked && !ReferenceEquals(now, item))
            now = StatBounds.SanitizeItemBounds(catalog, now);
        return (now, effects, excitingHit);
    }

    // ---- Helpers & guards ----

    static bool IsProtectedJewel(ItemCatalog.BaseType type, Item item, ExcitingCatalogs catalogs)
    {
        if (JewelClasses.Contains(type.Class))
        {
            if (type.Id.Contains("PassiveTreeExpansion", StringComparison.OrdinalIgnoreCase)
                || type.Id.Contains("Timeless", StringComparison.OrdinalIgnoreCase))
                return true;
            if (item.Rarity == ItemRarity.Unique
                && catalogs.Uniques.DefinitionOf(item) is { } uDef
                && (uDef.Name.Contains("Forbidden Flame", StringComparison.OrdinalIgnoreCase)
                    || uDef.Name.Contains("Forbidden Flesh", StringComparison.OrdinalIgnoreCase)))
                return true;
        }
        return false;
    }

    static bool IsGearOrJewel(ItemCatalog.BaseType type) =>
        !type.Components.Contains("Flask")
        && (JewelClasses.Contains(type.Class) || IsEquipment(type));

    static bool AllowsRarity(ItemRarity r, bool magic, bool rare, bool unique) => r switch
    {
        ItemRarity.Magic => magic,
        ItemRarity.Rare => rare,
        ItemRarity.Unique => unique,
        _ => false,
    };

    static bool RollOneIn(int oneInN, double mult, Random rng)
    {
        if (oneInN <= 0 || mult <= 0) return false;
        double prob = Math.Min(1.0, mult / oneInN);
        return rng.NextDouble() < prob;
    }

    static bool RollChance(SpecialModRule rule, Item item, double mult, Random rng)
    {
        if (!rule.Enabled) return false;
        if (item.ItemLevel < rule.MinItemLevel) return false;
        if (!AllowsRarity(item.Rarity, rule.AllowMagic, rule.AllowRare, unique: false)) return false;
        return RollOneIn(rule.ChanceOneIn, mult, rng);
    }

    static int RollImplicitsCount(UniqueImplicitsConfig cfg, double mult, Random rng) =>
        RollOneIn(cfg.ChanceThree, mult, rng) ? 3
        : RollOneIn(cfg.ChanceTwo, mult, rng) ? 2
        : RollOneIn(cfg.ChanceOne, mult, rng) ? 1 : 0;

    // ---- 1) Well-Rolled (strictly within 3+3 / 2+2 / 1+1) ----

    static bool IsWellRolledTarget(ItemCatalog.BaseType type, Item item, WellRolledConfig cfg, bool forced)
    {
        if (item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare)) return false;
        if (!IsGearOrJewel(type) && !type.Components.Contains("Flask")) return false;
        if (forced) return true;
        if (item.ItemLevel < cfg.MinItemLevel) return false;
        if (!AllowsRarity(item.Rarity, cfg.ApplyMagic, cfg.ApplyRare, unique: false)) return false;

        bool isFlask = type.Components.Contains("Flask");
        bool isJewel = JewelClasses.Contains(type.Class);
        bool isEquip = !isFlask && !isJewel && IsEquipment(type);
        return (isFlask && cfg.ApplyFlasks) || (isJewel && cfg.ApplyJewels) || (isEquip && cfg.ApplyEquipment);
    }

    // Check the unrestricted pool before AffixesToAdd filters out already occupied families.
    static bool CanReplace(ModCatalog.Mod? mod, ItemCatalog.BaseType type,
        IReadOnlyList<(ModCatalog.Mod Mod, int Weight)> pool)
    {
        if (mod is null || mod.Domain != type.ModDomain || mod.EssenceOnly
            || mod.GenerationType is not (ItemRolls.Prefix or ItemRolls.Suffix)
            || mod.Id.Contains("EnhancedMod", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Incursion", StringComparison.OrdinalIgnoreCase)
            || mod.Id.Contains("Delve", StringComparison.OrdinalIgnoreCase)
            || mod.Name.Contains("Subterranean", StringComparison.OrdinalIgnoreCase)
            || mod.Name.Contains("Underground", StringComparison.OrdinalIgnoreCase)
            || AlvaArchitectNames.Any(a => mod.Name.Contains(a, StringComparison.OrdinalIgnoreCase))) return false;
        foreach (var entry in pool)
            if (entry.Mod.Hash == mod.Hash && entry.Weight > 0) return true;
        return false;
    }

    static Item ApplyWellRolled(ExcitingCatalogs catalogs, Item item, ItemCatalog.BaseType type, WellRolledConfig cfg, double diffMult, Random rng, bool forced)
    {
        if (!forced && diffMult < 1 && (diffMult <= 0 || rng.NextDouble() >= diffMult)) return item;
        var rolls = catalogs.Rolls;
        var catalog = catalogs.Items;

        int baseRerolls = forced ? Math.Max(4, cfg.RerollCount) : cfg.RerollCount;
        int effRerolls = diffMult > 1.01
            ? Math.Clamp((int)Math.Round(baseRerolls * Math.Min(2.5, 1.0 + (diffMult - 1.0) * 0.5)), 1, 10)
            : Math.Clamp(baseRerolls, 1, 10);
        int cutPct = forced ? Math.Max(40, cfg.CutBottomTiersPct) : Math.Clamp(cfg.CutBottomTiersPct, 0, 85);

        if (effRerolls <= 1 && cutPct <= 0) return item;

        // Keep special and fractured explicits in place while filling the remaining slots.
        var ordinary = rolls.Pool(type, item);
        var fractured = item.FracturedIndexes();
        int reserved = 0;
        var kept = new List<ItemMod>(item.Mods.Count);
        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section == ModSection.Explicit)
            {
                if (!fractured.Contains(i) && CanReplace(catalog.Mods.ByHash(m.Hash), type, ordinary)) continue;
                reserved++;
            }
            kept.Add(m);
        }
        var cleanBase = item with { Mods = kept, RequiredLevel = null };
        (int Prefix, int Suffix) maxAffixes = item.Rarity == ItemRarity.Rare ? rolls.RareMaxAffixes(item) : (1, 1);

        // Precompute family tier levels for scoring & tier-cutting
        var allCandidates = rolls.AffixesToAdd(cleanBase, maxAffixes).Where(p => p.Weight > 0).ToList();
        if (allCandidates.Count == 0) return item;

        var familyMaxLevel = new Dictionary<int, int>();
        var familyLevels = new Dictionary<int, List<int>>();
        foreach (var (mod, _) in allCandidates)
        {
            int fam = mod.Families.Count > 0 ? mod.Families[0] : mod.Row;
            if (!familyLevels.TryGetValue(fam, out var lvls))
                familyLevels[fam] = lvls = [];
            if (!lvls.Contains(mod.Level)) lvls.Add(mod.Level);
            if (!familyMaxLevel.TryGetValue(fam, out int curMax) || mod.Level > curMax)
                familyMaxLevel[fam] = mod.Level;
        }

        // Compute minimum allowed level per family when CutBottomTiersPct > 0
        var familyMinAllowed = new Dictionary<int, int>();
        if (cutPct > 0)
        {
            foreach (var (fam, lvls) in familyLevels)
            {
                if (lvls.Count < 2) continue;
                lvls.Sort();
                int drop = (int)Math.Floor(lvls.Count * (cutPct / 100.0));
                drop = Math.Clamp(drop, 0, lvls.Count - 1); // safe fallback: always keep at least top tier
                familyMinAllowed[fam] = lvls[drop];
            }
        }

        Item RollCandidate()
        {
            if (cutPct <= 0 && reserved == 0)
                return rolls.Roll(cleanBase, item.Rarity, rng);

            int targetCount = item.Rarity == ItemRarity.Rare
                ? Math.Clamp(rolls.RareAffixCount(item, rng), 3, maxAffixes.Prefix + maxAffixes.Suffix)
                : (rng.Next(2) == 0 ? 1 : 2);

            var cur = cleanBase;
            for (int step = reserved; step < targetCount; step++)
            {
                var open = rolls.AffixesToAdd(cur, maxAffixes).Where(p => p.Weight > 0).ToList();
                if (open.Count == 0) break;

                var filtered = open.Where(p =>
                {
                    int fam = p.Mod.Families.Count > 0 ? p.Mod.Families[0] : p.Mod.Row;
                    return !familyMinAllowed.TryGetValue(fam, out int minLvl) || p.Mod.Level >= minLvl;
                }).ToList();

                var pool = filtered.Count > 0 ? filtered : open;
                int totalW = pool.Sum(p => p.Weight);
                if (totalW <= 0) break;
                int pick = rng.Next(totalW);
                ModCatalog.Mod chosen = pool[^1].Mod;
                foreach (var p in pool)
                {
                    if ((pick -= p.Weight) < 0) { chosen = p.Mod; break; }
                }
                cur = cur with { Mods = [.. cur.Mods, chosen.Roll(ModSection.Explicit, rng)] };
            }
            return cur;
        }

        double Score(Item candidate)
        {
            double sum = 0;
            int cnt = 0;
            foreach (var m in candidate.Mods)
            {
                if (m.Section != ModSection.Explicit) continue;
                if (catalog.Mods.ByHash(m.Hash) is not { } def) continue;
                int fam = def.Families.Count > 0 ? def.Families[0] : def.Row;
                int maxL = familyMaxLevel.TryGetValue(fam, out int ml) && ml > 0 ? ml : Math.Max(1, def.Level);
                sum += (double)def.Level / maxL;
                cnt++;
            }
            return cnt == 0 ? 0 : (sum / cnt) + cnt * 0.03;
        }

        Item best = RollCandidate();
        double bestScore = Score(best);
        for (int i = 1; i < effRerolls; i++)
        {
            var next = RollCandidate();
            double sc = Score(next);
            if (sc > bestScore)
            {
                best = next;
                bestScore = sc;
            }
        }

        return best with { Identified = item.Identified };
    }

    // ---- 2) Special Mods (strictly within 3+3) ----

    static bool TryApplyVanillaFracture(Item item, int count, Random rng, out Item result, out int fractured)
    {
        result = item;
        fractured = 0;
        if (item.FracturedCount > 0 || item.Synthesised || item.Influences != ItemInfluence.None) return false;
        var explicitIdxs = new List<int>();
        for (int i = 0; i < item.Mods.Count; i++)
            if (item.Mods[i].Section == ModSection.Explicit) explicitIdxs.Add(i);
        if (explicitIdxs.Count == 0) return false;

        int want = Math.Min(count, explicitIdxs.Count);
        var chosen = new HashSet<int>();
        while (chosen.Count < want && explicitIdxs.Count > 0)
        {
            int pick = rng.Next(explicitIdxs.Count);
            chosen.Add(explicitIdxs[pick]);
            explicitIdxs.RemoveAt(pick);
        }

        var ordered = new List<ItemMod>(item.Mods.Count);
        for (int i = 0; i < item.Mods.Count; i++)
            if (item.Mods[i].Section != ModSection.Explicit) ordered.Add(item.Mods[i]);
        for (int i = 0; i < item.Mods.Count; i++)
            if (chosen.Contains(i)) ordered.Add(item.Mods[i]);
        for (int i = 0; i < item.Mods.Count; i++)
            if (item.Mods[i].Section == ModSection.Explicit && !chosen.Contains(i)) ordered.Add(item.Mods[i]);

        fractured = chosen.Count;
        result = item with { Mods = ordered, FracturedCount = (byte)fractured };
        return true;
    }

    SpecialModPools GetSpecialPools(ItemCatalog catalog) => _specialPools.GetValue(catalog, c =>
    {
        var alva = new List<ModCatalog.Mod>();
        var veiled = new List<ModCatalog.Mod>();
        var delve = new List<ModCatalog.Mod>();

        foreach (var m in c.Mods.All)
        {
            if (m.Stats.Count == 0 || m.GenerationType is not (1 or 2)) continue;

            if (m.Domain == 28) // Unveiled Syndicate mods (same domain as Betrayal Unveiling.cs)
            {
                veiled.Add(m);
                continue;
            }

            if (m.Domain == 16 || (m.Domain == 1 && (m.Id.Contains("Delve", StringComparison.OrdinalIgnoreCase)
                || m.Id.Contains("Subterranean", StringComparison.OrdinalIgnoreCase)
                || m.Name.Contains("Subterranean", StringComparison.OrdinalIgnoreCase)
                || m.Name.Contains("Underground", StringComparison.OrdinalIgnoreCase))))
            {
                delve.Add(m);
                continue;
            }

            if (m.Domain == 1 && (m.Id.Contains("Incursion", StringComparison.OrdinalIgnoreCase)
                || AlvaArchitectNames.Any(a => m.Name.Contains(a, StringComparison.OrdinalIgnoreCase))))
            {
                alva.Add(m);
            }
        }
        return new SpecialModPools(alva, veiled, delve);
    });

    static bool MatchesBaseTags(ModCatalog.Mod mod, IReadOnlySet<string> baseTags, bool strictWeight)
    {
        if (mod.WeightFor(baseTags) > 0) return true;
        if (strictWeight) return false;
        // Temple/Delve mods sometimes gate default=0 and list positive weights on slot tags
        foreach (var (tag, w) in mod.SpawnWeights)
        {
            if (w > 0 && tag != "default" && baseTags.Contains(tag))
                return true;
        }
        return false;
    }

    bool TryApplySpecialPoolMod(ExcitingCatalogs catalogs, Item item, ItemCatalog.BaseType type, string kind, Random rng, out Item result, out string modLabel)
    {
        result = item;
        modLabel = "";
        var catalog = catalogs.Items;
        var rolls = catalogs.Rolls;
        var pools = GetSpecialPools(catalog);
        var sourceList = kind switch
        {
            "alva" => pools.Alva,
            "veiled" => pools.Veiled,
            _ => pools.Delve,
        };
        if (sourceList.Count == 0) return false;

        int ilvl = item.ItemLevel > 0 ? item.ItemLevel : 1;
        var baseTags = new HashSet<string>(type.Tags, StringComparer.OrdinalIgnoreCase);
        bool strictWeight = kind == "veiled";

        (int Prefix, int Suffix) max = item.Rarity == ItemRarity.Rare ? rolls.RareMaxAffixes(item) : (1, 1);
        int prefixCount = 0, suffixCount = 0;
        var replaceablePrefix = new List<int>();
        var replaceableSuffix = new List<int>();
        var usedFamilies = new HashSet<int>();

        var ordinary = rolls.Pool(type, item);
        var fractured = item.FracturedIndexes();
        for (int i = 0; i < item.Mods.Count; i++)
        {
            var m = item.Mods[i];
            if (m.Section != ModSection.Explicit) continue;
            var def = catalog.Mods.ByHash(m.Hash);
            if (def is null) return false;
            foreach (int f in def.Families) usedFamilies.Add(f);
            bool replace = !fractured.Contains(i) && CanReplace(def, type, ordinary);
            if (def.GenerationType == ItemRolls.Prefix) { prefixCount++; if (replace) replaceablePrefix.Add(i); }
            else if (def.GenerationType == ItemRolls.Suffix) { suffixCount++; if (replace) replaceableSuffix.Add(i); }
        }

        bool canPrefix = prefixCount < max.Prefix || replaceablePrefix.Count > 0;
        bool canSuffix = suffixCount < max.Suffix || replaceableSuffix.Count > 0;
        if (!canPrefix && !canSuffix) return false;

        var eligible = new List<ModCatalog.Mod>();
        foreach (var m in sourceList)
        {
            if (m.Level > ilvl) continue;
            if (m.GenerationType == ItemRolls.Prefix && !canPrefix) continue;
            if (m.GenerationType == ItemRolls.Suffix && !canSuffix) continue;
            if (m.Families.Any(usedFamilies.Contains)) continue;
            if (!MatchesBaseTags(m, baseTags, strictWeight)) continue;
            eligible.Add(m);
        }

        if (eligible.Count == 0) return false;

        var chosen = eligible[rng.Next(eligible.Count)];
        var rolled = chosen.Roll(ModSection.Explicit, rng);
        var mods = item.Mods.ToList();

        if (chosen.GenerationType == ItemRolls.Prefix)
        {
            if (prefixCount < max.Prefix) mods.Add(rolled);
            else mods[replaceablePrefix[rng.Next(replaceablePrefix.Count)]] = rolled;
        }
        else
        {
            if (suffixCount < max.Suffix) mods.Add(rolled);
            else mods[replaceableSuffix[rng.Next(replaceableSuffix.Count)]] = rolled;
        }

        modLabel = string.IsNullOrWhiteSpace(chosen.Name) ? chosen.Id : chosen.Name;
        result = item with { Mods = mods, RequiredLevel = null };
        return true;
    }

    // ---- 3) Exciting Items (ported safely from ExcitingItems.cs) ----

    static Theme ThemeOf(ModCatalog.Mod mod)
    {
        string words = string.Join(' ', mod.Stats.Select(s => s.Name)).ToLowerInvariant();
        var theme = Theme.None;
        foreach (var (t, regex) in Themes) if (regex.IsMatch(words)) theme |= t;
        if (theme.HasFlag(Theme.Offence) && Regex.IsMatch(words, "damage_taken|damage_reduction") && !Regex.IsMatch(words, @"damage_\+%|added_|_damage_%"))
            theme &= ~Theme.Offence;
        return theme == Theme.None ? Theme.Utility : theme;
    }

    static Theme Wants(ItemCatalog.BaseType type) => type.Class switch
    {
        "Gloves" or "Quiver" => Theme.Offence,
        "Body Armour" or "Shield" => Theme.Defence,
        "Boots" => Theme.Speed | Theme.Ailment,
        "Helmet" => Theme.Defence | Theme.Scaling,
        "Amulet" or "Ring" or "Belt" => Theme.Utility,
        _ => type.Tags.Contains("weapon") ? Theme.Offence : Theme.Utility,
    };

    static bool IsBlacklisted(ModCatalog.Mod mod, IReadOnlyList<string> blacklist) =>
        blacklist.Any(entry => entry.StartsWith("stat:", StringComparison.OrdinalIgnoreCase)
            ? mod.Stats.Any(s => s.Name.Contains(entry[5..], StringComparison.OrdinalIgnoreCase))
            : !entry.StartsWith("class:", StringComparison.OrdinalIgnoreCase) && mod.Id.Contains(entry, StringComparison.OrdinalIgnoreCase));

    static bool IsBlacklistedClasses(IEnumerable<string> classes, IReadOnlyList<string> blacklist)
    {
        var listed = blacklist.Where(e => e.StartsWith("class:", StringComparison.OrdinalIgnoreCase))
            .Select(e => e[6..].Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return listed.Count > 0 && classes.All(listed.Contains);
    }

    List<UniqueModSource> GetUniqueModPool(ItemCatalog catalog, UniqueCatalog uniques, ItemDrops drops) => _uniqueModPools.GetValue(catalog, _ =>
    {
        var byId = new Dictionary<string, UniqueModSource>(StringComparer.Ordinal);
        foreach (var unique in uniques.All)
        {
            string? baseClass = catalog.Find(unique.BaseTypeId)?.Class;
            var ids = unique.Mods.Concat(unique.Variants?.SelectMany(v => v.Mods) ?? []);
            foreach (string modId in ids.Distinct())
            {
                if (catalog.Mods.ById(modId) is not { Stats.Count: > 0 } mod) continue;
                if (!byId.TryGetValue(modId, out var source))
                {
                    string words = (mod.Id + " " + string.Join(' ', mod.Stats.Select(s => s.Name))).ToLowerInvariant();
                    bool bound = mod.Stats.Any(s => s.Local) || SlotWords.Any(words.Contains);
                    var ranges = (unique.Ranges ?? []).Where(r => r.Mod == modId && !r.Implicit)
                        .GroupBy(r => r.Stat).ToDictionary(g => g.Key, g => (g.First().Min, g.First().Max));
                    byId[modId] = source = new(mod, bound, ranges, unique.Name, ThemeOf(mod));
                }
                if (baseClass is not null) source.Classes.Add(baseClass);
                source.Weight = Math.Max(source.Weight, drops.UniqueWeight(unique.Name));
            }
        }
        var pool = byId.Values.Where(s => s.Classes.Count > 0).ToList();
        double rarest = pool.Where(s => s.Weight > 0).Select(s => s.Weight).DefaultIfEmpty(1).Min();
        foreach (var s in pool) if (s.Weight <= 0) s.Weight = rarest;
        return pool;
    });

    List<ItemCatalog.BaseType> Slots(ItemCatalog catalog) => _slots.GetValue(catalog, c =>
    {
        var slots = new List<ItemCatalog.BaseType>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int row = 0; c.Row(row) is { } t; row++)
            if (IsGearOrJewel(t) && (JewelClasses.Contains(t.Class) || (ItemDrops.EquipmentClasses.Contains(t.Class) && ItemDrops.Droppable(t))) && seen.Add(t.Class))
                slots.Add(t);
        return slots;
    });

    static bool Rule(UniqueModSource source, ItemCatalog.BaseType type, string mode)
    {
        bool jewel = JewelClasses.Contains(type.Class);
        if (jewel ? !source.Jewel : !source.Gear) return false;
        if (source.Classes.Contains(type.Class)) return true;
        if (source.Bound) return false;
        return mode switch
        {
            "sanity" => false,
            "thematic" => jewel || (source.Theme & Wants(type)) != 0,
            _ => true,
        };
    }

    bool Placeable(ItemCatalog catalog, UniqueModSource source, string mode)
    {
        var known = _placeable.GetValue(catalog, _ => new());
        lock (known)
        {
            if (!known.TryGetValue((source, mode), out bool placeable))
                known[(source, mode)] = placeable = Slots(catalog).Any(t => Rule(source, t, mode));
            return placeable;
        }
    }

    bool Fits(ItemCatalog catalog, UniqueModSource source, ItemCatalog.BaseType type, string mode)
    {
        if (Rule(source, type, mode)) return true;
        if (Placeable(catalog, source, mode)) return false;
        if (mode != "wild" && Rule(source, type, "wild")) return true;
        return !Placeable(catalog, source, "wild") && JewelClasses.Contains(type.Class) == source.Jewel;
    }

    bool TryApplyUniqueImplicits(ExcitingCatalogs catalogs, Item item, ItemCatalog.BaseType type, int count, UniqueImplicitsConfig cfg, Random rng, out Item result, out string label)
    {
        result = item;
        label = "";
        var catalog = catalogs.Items;
        var have = item.Mods.Select(m => m.Hash).ToHashSet();
        string mode = (cfg.Mode ?? "thematic").ToLowerInvariant();
        var blacklist = cfg.Blacklist ?? [];

        var pool = GetUniqueModPool(catalog, catalogs.Uniques, catalogs.Drops)
            .Where(s => !have.Contains(s.Mod.Hash)
                && !IsBlacklisted(s.Mod, blacklist)
                && !IsBlacklistedClasses(s.Classes, blacklist)
                && Fits(catalog, s, type, mode))
            .ToList();

        var mods = item.Mods.ToList();
        var families = new HashSet<int>(item.Mods.SelectMany(m => catalog.Mods.ByHash(m.Hash)?.Families ?? []));
        int added = 0;

        while (added < count && pool.Count > 0)
        {
            int idx = rng.Next(pool.Count);
            if (cfg.RarityWeights)
            {
                double at = rng.NextDouble() * pool.Sum(s => s.Weight);
                for (int i = 0; i < pool.Count; i++)
                    if ((at -= pool[i].Weight) < 0) { idx = i; break; }
            }
            var source = pool[idx];
            pool.RemoveAt(idx);
            if (source.Mod.Families.Any(families.Contains)) continue;
            foreach (int f in source.Mod.Families) families.Add(f);

            var rolled = source.Mod.Roll(ModSection.Implicit, rng, stat => source.Ranges.TryGetValue(stat, out var range) ? range : null);
            int atIdx = mods.FindLastIndex(m => m.Section == ModSection.Implicit) + 1;
            if (atIdx == 0) atIdx = mods.FindIndex(m => m.Section == ModSection.Explicit) is int first and >= 0 ? first : mods.Count;
            mods.Insert(atIdx, rolled);
            added++;
        }

        if (added == 0) return false;
        label = added == 1 ? "Unique Implicit" : $"{added} Unique Implicits";
        result = item with { Mods = mods };
        return true;
    }

    static readonly Regex Countable = new(
        @"gem_level_\+|(?:number_of_|num_(?:of_)?)additional_|^additional_\w+_allowed$|^base_(?:total_)?number_of_\w+_allowed$"
        + @"|number_of_targets_to_pierce$|^number_of_chains$|^max_(?:endurance|power|frenzy)_charges"
        + @"|^maximum_frenzy_power_endurance_charges$|^maximum_\w+_charges_\+|^additional_number_of_",
        RegexOptions.CultureInvariant);

    internal static bool CanEmpowerStat(string name, int value, int min, int max, bool grantsSkill) =>
        !(grantsSkill && name.StartsWith("local_display_", StringComparison.Ordinal))
        && (min != max || value is not (-1 or 1) || value == 1 && Countable.IsMatch(name))
        && (value == 0 || (value > 0) != LessIsBetter(name));

    internal static bool LessIsBetter(string stat) => LowerIsBetter.IsMatch(stat) && !OnEnemies.IsMatch(stat);

    static bool TryApplyEmpowered(ExcitingCatalogs catalogs, Item item, EmpoweredModConfig cfg, Random rng, out Item result, out string label)
    {
        result = item;
        label = "";
        var mods = catalogs.Items.Mods;
        var own = catalogs.Uniques.RollsOf(item);

        bool Eligible(ItemMod rolled)
        {
            if (rolled.Section is not (ModSection.Explicit or ModSection.Implicit)
                || mods.ByHash(rolled.Hash) is not { } mod || rolled.Values.Count != mod.Stats.Count) return false;
            bool hasValue = false;
            for (int i = 0; i < rolled.Values.Count; i++)
            {
                if (StatBounds.IsProtectedStat(mod, i)) return false;
                var (min, max) = own?.Invoke(mod, rolled.Section, i) ?? mod.RangeAt(i);
                if (!CanEmpowerStat(mod.Stats[i].Name, rolled.Values[i], min, max,
                    mod.GrantedEffectLevels.Count > 0 || mod.RuthlessGrantedEffectLevels.Count > 0)) return false;
                hasValue |= rolled.Values[i] != 0;
            }
            return hasValue;
        }

        var candidates = item.Mods.Select((m, i) => (m, i)).Where(p => Eligible(p.m)).ToList();

        if (candidates.Count == 0) return false;
        var (chosen, index) = candidates[rng.Next(candidates.Count)];
        int low = Math.Max(1, cfg.MinPct);
        int high = Math.Max(low, cfg.MaxPct);
        int percent = rng.Next(low, high + 1);
        var values = chosen.Values.Select(v => v == 0 ? 0
            : (int)Math.Clamp(Math.Round(v * (1 + percent / 100.0), MidpointRounding.AwayFromZero) is var x && x == v ? v + Math.Sign(v) : x, int.MinValue, int.MaxValue)).ToList();

        var changed = item.Mods.ToList();
        changed[index] = chosen with { Values = values };
        label = $"Empowered +{percent}%";
        result = StatBounds.SanitizeItemBounds(catalogs.Items, item with { Mods = changed });
        if (result.Mods[index].Values.SequenceEqual(chosen.Values)) { result = item; return false; }
        return true;
    }

    static bool TryApplyExtraFractured(ExcitingCatalogs catalogs, Item item, ExtraFracturedExperimentalConfig cfg, IReadOnlyList<string> blacklist, Random rng, out Item result, out string label)
    {
        result = item;
        label = "";
        if (item.FracturedCount > 0) return false;
        var catalog = catalogs.Items;
        var rolls = catalogs.Rolls;
        const int Prefix = ItemRolls.Prefix, Suffix = ItemRolls.Suffix;
        int SideOf(ItemMod m) => catalog.Mods.ByHash(m.Hash)?.GenerationType ?? 0;
        int OnSide(Item it, int side) => it.Mods.Count(m => m.Section == ModSection.Explicit && SideOf(m) == side);

        var influences = Enum.GetValues<ItemInfluence>().Where(i => i != ItemInfluence.None && !item.Influences.HasFlag(i)).ToList();
        var influence = cfg.InfluencedMods && influences.Count > 0 ? influences[rng.Next(influences.Count)] : ItemInfluence.None;

        Item? AddOne(Item it, (int Prefix, int Suffix) max, int? side)
        {
            var probe = influence == ItemInfluence.None ? it : it with { Influences = it.Influences | influence };
            var open = rolls.AffixesToAdd(probe, max).Where(p => p.Weight > 0 && !IsBlacklisted(p.Mod, blacklist) && (side is null || p.Mod.GenerationType == side)).ToList();
            if (open.Count == 0) return null;
            int at = rng.Next(open.Sum(p => p.Weight));
            var mod = open.First(p => (at -= p.Weight) < 0).Mod;
            return it with { Mods = [.. it.Mods, mod.Roll(ModSection.Explicit, rng)] };
        }

        var now = item;
        if (now.Rarity is ItemRarity.Rare or ItemRarity.Magic)
        {
            var most = now.Rarity == ItemRarity.Rare ? rolls.RareMaxAffixes(now) : (1, 1);
            while (AddOne(now, most, null) is { } filled) now = filled;
        }

        int first = rng.Next(2) == 0 ? Prefix : Suffix;
        Item? Beyond(int side) => AddOne(now, (OnSide(now, Prefix) + (side == Prefix ? 1 : 0), OnSide(now, Suffix) + (side == Suffix ? 1 : 0)), side);
        if ((Beyond(first) ?? Beyond(first == Prefix ? Suffix : Prefix)) is not { } extra) return false;

        var added = extra.Mods[^1];
        int chosenSide = SideOf(added);
        bool Fractured(ItemMod m) => m.Section == ModSection.Explicit && (item.Rarity == ItemRarity.Unique ? ReferenceEquals(m, added) : SideOf(m) == chosenSide);
        var ordered = extra.Mods.Where(m => m.Section != ModSection.Explicit)
            .Concat(extra.Mods.Where(Fractured))
            .Concat(extra.Mods.Where(m => m.Section == ModSection.Explicit && !Fractured(m)))
            .ToList();

        label = $"Extra Fractured {(chosenSide == Prefix ? "Prefix" : "Suffix")}";
        result = extra with { Mods = ordered, FracturedCount = (byte)ordered.Count(Fractured), RequiredLevel = null };
        return true;
    }
}
