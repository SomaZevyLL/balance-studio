using System.Runtime.CompilerServices;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

internal enum SmartIdentifySlotKind : byte
{
    None = 0,
    BodyArmour = 1,
    Helmet = 2,
    Gloves = 3,
    Boots = 4,
    Belt = 5,
    Amulet = 6,
    Ring = 7,
    OneHandWeapon = 8,
    TwoHandWeapon = 9,
    Shield = 10,
    Quiver = 11,
}

internal readonly record struct EquippedSlotInfo(string ItemClass, bool IsUnique, double Score);

/// <summary>
/// Deterministic, read-only item evaluator and slot comparator for smart ground identification.
/// Never mutates items or triggers character stat rebuilds.
/// </summary>
internal static class SmartIdentifyEvaluator
{
    internal static bool IsOneHandClass(string itemClass) => itemClass is
        "Claw" or "Dagger" or "Rune Dagger" or "Wand"
        or "One Hand Sword" or "Thrusting One Hand Sword"
        or "One Hand Axe" or "One Hand Mace" or "Sceptre";

    internal static bool IsTwoHandClass(string itemClass) => itemClass is
        "Bow" or "Staff" or "Warstaff"
        or "Two Hand Sword" or "Two Hand Axe" or "Two Hand Mace";

    internal static SmartIdentifySlotKind ClassifyItemClass(string? itemClass) => itemClass switch
    {
        "Body Armour" => SmartIdentifySlotKind.BodyArmour,
        "Helmet" => SmartIdentifySlotKind.Helmet,
        "Gloves" => SmartIdentifySlotKind.Gloves,
        "Boots" => SmartIdentifySlotKind.Boots,
        "Belt" => SmartIdentifySlotKind.Belt,
        "Amulet" => SmartIdentifySlotKind.Amulet,
        "Ring" => SmartIdentifySlotKind.Ring,
        "Shield" => SmartIdentifySlotKind.Shield,
        "Quiver" => SmartIdentifySlotKind.Quiver,
        _ when itemClass is not null && IsOneHandClass(itemClass) => SmartIdentifySlotKind.OneHandWeapon,
        _ when itemClass is not null && IsTwoHandClass(itemClass) => SmartIdentifySlotKind.TwoHandWeapon,
        _ => SmartIdentifySlotKind.None,
    };

    /// <summary>
    /// Computes a deterministic weighted score from base defences/weapon DPS plus implicit, explicit,
    /// fractured, enchant and scourge modifiers without mutating the item.
    /// </summary>
    internal static double Evaluate(
        Item item,
        ItemCatalog.BaseType type,
        ItemCatalog? catalog,
        SkillCatalog? skills,
        SmartIdentifyWeights weights,
        List<(string Ru, string En, double Points)>? contributions = null)
    {
        double baseArmour = 0, baseEvasion = 0, baseEs = 0;
        if (catalog?.Defences(type) is { } def)
        {
            var (a, e, s) = def.AtRoll(Math.Min(item.DefenceBaseRoll, Item.SpecialDefenceBaseRoll));
            baseArmour = a;
            baseEvasion = e;
            baseEs = s;
        }

        double localFlatArmour = 0, localFlatEvasion = 0, localFlatEs = 0;
        double localArmourPct = 0, localEvasionPct = 0, localEsPct = 0;
        double globalFlatArmour = 0, globalFlatEvasion = 0, globalFlatEs = 0;
        double globalArmourPct = 0, globalEvasionPct = 0, globalEsPct = 0;

        double localPhysFlatMin = 0, localPhysFlatMax = 0, localPhysPct = 0;
        double localEleFlatMin = 0, localEleFlatMax = 0;
        double localAttackSpeedPct = 0;
        double localCritFlat = 0, localCritPct = 0, localCritMulti = 0;

        double flatLife = 0, lifePct = 0;
        double eleRes = 0, chaosRes = 0;
        double suppression = 0;
        double attributes = 0;
        double moveSpeed = 0;
        double attackFlatMin = 0, attackFlatMax = 0, attackDmgPct = 0;
        double spellDmgPct = 0, spellFlatMin = 0, spellFlatMax = 0;
        double globalSpeedPct = 0;
        double globalCritPct = 0, globalCritMulti = 0;
        double gemLevelUnits = 0;
        double rarityPct = 0;

        var mods = catalog?.Mods;
        if (mods is not null && item.Mods.Count > 0)
        {
            for (int i = 0; i < item.Mods.Count; i++)
            {
                var mod = item.Mods[i];
                if (mod.Section == ModSection.Hidden) continue;
                var row = mods.ByHash(mod.Hash);
                if (row is null) continue;

                int count = Math.Min(row.Stats.Count, mod.Values.Count);
                for (int s = 0; s < count; s++)
                {
                    uint id = row.Stats[s].Id;
                    int val = mod.Values[s];
                    switch (id)
                    {
                        // Life
                        case Stat.BaseMaximumLife:
                        case Stat.MaximumLife:
                            flatLife += val;
                            break;
                        case Stat.MaximumLifePlusPct:
                            lifePct += val;
                            break;

                        // Energy Shield (local & global)
                        case Stat.LocalEnergyShield:
                            localFlatEs += val;
                            break;
                        case Stat.LocalEnergyShieldPlusPct:
                            localEsPct += val;
                            break;
                        case Stat.BaseMaximumEnergyShield:
                        case Stat.MaximumEnergyShield:
                            globalFlatEs += val;
                            break;
                        case Stat.MaximumEnergyShieldPlusPct:
                            globalEsPct += val;
                            break;

                        // Armour & Evasion (local, hybrid & global)
                        case Stat.LocalBasePhysicalDamageReductionRating:
                            localFlatArmour += val;
                            break;
                        case Stat.LocalPhysicalDamageReductionRatingPlusPct:
                            localArmourPct += val;
                            break;
                        case Stat.LocalBaseEvasionRating:
                            localFlatEvasion += val;
                            break;
                        case Stat.LocalEvasionRatingPlusPct:
                            localEvasionPct += val;
                            break;
                        case Stat.LocalArmourAndEvasionPlusPct:
                            localArmourPct += val;
                            localEvasionPct += val;
                            break;
                        case Stat.LocalArmourAndEnergyShieldPlusPct:
                            localArmourPct += val;
                            localEsPct += val;
                            break;
                        case Stat.LocalEvasionAndEnergyShieldPlusPct:
                            localEvasionPct += val;
                            localEsPct += val;
                            break;
                        case Stat.LocalArmourAndEvasionAndEnergyShieldPlusPct:
                            localArmourPct += val;
                            localEvasionPct += val;
                            localEsPct += val;
                            break;
                        case Stat.PhysicalDamageReductionRating:
                            globalFlatArmour += val;
                            break;
                        case Stat.PhysicalDamageReductionRatingPlusPct:
                            globalArmourPct += val;
                            break;
                        case Stat.EvasionRating:
                            globalFlatEvasion += val;
                            break;
                        case Stat.EvasionRatingPlusPct:
                            globalEvasionPct += val;
                            break;

                        // Resistances
                        case Stat.BaseResistAllElementsPct:
                            eleRes += val * 3.0;
                            break;
                        case Stat.BaseFireDamageResistancePct:
                        case Stat.BaseColdDamageResistancePct:
                        case Stat.BaseLightningDamageResistancePct:
                            eleRes += val;
                            break;
                        case Stat.FireAndColdDamageResistancePct:
                        case Stat.FireAndLightningDamageResistancePct:
                        case Stat.ColdAndLightningDamageResistancePct:
                            eleRes += val * 2.0;
                            break;
                        case Stat.BaseChaosDamageResistancePct:
                            chaosRes += val;
                            break;
                        case Stat.FireAndChaosDamageResistancePct:
                        case Stat.ColdAndChaosDamageResistancePct:
                        case Stat.LightningAndChaosDamageResistancePct:
                            eleRes += val;
                            chaosRes += val;
                            break;

                        // Spell Suppression
                        case Stat.BaseSpellSuppressionChancePct:
                            suppression += val;
                            break;

                        // Attributes
                        case Stat.AdditionalStrength:
                        case Stat.AdditionalDexterity:
                        case Stat.AdditionalIntelligence:
                            attributes += val;
                            break;
                        case Stat.AdditionalStrengthAndDexterity:
                        case Stat.AdditionalStrengthAndIntelligence:
                        case Stat.AdditionalDexterityAndIntelligence:
                            attributes += val * 2.0;
                            break;
                        case Stat.AdditionalAllAttributes:
                            attributes += val * 3.0;
                            break;

                        // Movement speed
                        case Stat.BaseMovementVelocityPlusPct:
                            moveSpeed += val;
                            break;

                        // Local weapon damage
                        case Stat.LocalMinimumAddedPhysicalDamage:
                            localPhysFlatMin += val;
                            break;
                        case Stat.LocalMaximumAddedPhysicalDamage:
                            localPhysFlatMax += val;
                            break;
                        case Stat.LocalPhysicalDamagePlusPct:
                            localPhysPct += val;
                            break;
                        case Stat.LocalMinimumAddedFireDamage:
                        case Stat.LocalMinimumAddedColdDamage:
                        case Stat.LocalMinimumAddedLightningDamage:
                        case Stat.LocalMinimumAddedChaosDamage:
                            localEleFlatMin += val;
                            break;
                        case Stat.LocalMaximumAddedFireDamage:
                        case Stat.LocalMaximumAddedColdDamage:
                        case Stat.LocalMaximumAddedLightningDamage:
                        case Stat.LocalMaximumAddedChaosDamage:
                            localEleFlatMax += val;
                            break;

                        // Attack damage (non-local / jewellery / gloves / quiver)
                        case Stat.AttackMinimumAddedPhysicalDamage:
                        case Stat.AttackMinimumAddedFireDamage:
                        case Stat.AttackMinimumAddedColdDamage:
                        case Stat.AttackMinimumAddedLightningDamage:
                        case Stat.AttackMinimumAddedChaosDamage:
                        case Stat.GlobalMinimumAddedPhysicalDamage:
                        case Stat.GlobalMinimumAddedFireDamage:
                        case Stat.GlobalMinimumAddedColdDamage:
                        case Stat.GlobalMinimumAddedLightningDamage:
                        case Stat.GlobalMinimumAddedChaosDamage:
                        case Stat.AttackMinimumAddedPhysicalDamageWithBow:
                        case Stat.AttackMinimumAddedFireDamageWithBow:
                            attackFlatMin += val;
                            break;
                        case Stat.AttackMaximumAddedPhysicalDamage:
                        case Stat.AttackMaximumAddedFireDamage:
                        case Stat.AttackMaximumAddedColdDamage:
                        case Stat.AttackMaximumAddedLightningDamage:
                        case Stat.AttackMaximumAddedChaosDamage:
                        case Stat.GlobalMaximumAddedPhysicalDamage:
                        case Stat.GlobalMaximumAddedFireDamage:
                        case Stat.GlobalMaximumAddedColdDamage:
                        case Stat.GlobalMaximumAddedLightningDamage:
                        case Stat.GlobalMaximumAddedChaosDamage:
                        case Stat.AttackMaximumAddedPhysicalDamageWithBow:
                        case Stat.AttackMaximumAddedFireDamageWithBow:
                            attackFlatMax += val;
                            break;
                        case Stat.ElementalDamageWithAttackSkillsPlusPct:
                        case Stat.WeaponElementalDamagePlusPct:
                        case Stat.AttackDamagePlusPct:
                        case Stat.PhysicalDamagePlusPct:
                        case Stat.PhysicalAttackDamagePlusPct:
                            attackDmgPct += val;
                            break;

                        // Spell & elemental damage
                        case Stat.SpellDamagePlusPct:
                        case Stat.ElementalDamagePlusPct:
                        case Stat.FireDamagePlusPct:
                        case Stat.ColdDamagePlusPct:
                        case Stat.LightningDamagePlusPct:
                        case Stat.ChaosDamagePlusPct:
                            spellDmgPct += val;
                            break;
                        case Stat.SpellMinimumAddedPhysicalDamage:
                        case Stat.SpellMinimumAddedFireDamage:
                        case Stat.SpellMinimumAddedColdDamage:
                        case Stat.SpellMinimumAddedLightningDamage:
                        case Stat.SpellMinimumAddedChaosDamage:
                            spellFlatMin += val;
                            break;
                        case Stat.SpellMaximumAddedPhysicalDamage:
                        case Stat.SpellMaximumAddedFireDamage:
                        case Stat.SpellMaximumAddedColdDamage:
                        case Stat.SpellMaximumAddedLightningDamage:
                        case Stat.SpellMaximumAddedChaosDamage:
                            spellFlatMax += val;
                            break;

                        // Attack & cast speed
                        case Stat.LocalAttackSpeedPlusPct:
                            localAttackSpeedPct += val;
                            break;
                        case Stat.AttackSpeedPlusPct:
                        case Stat.BaseCastSpeedPlusPct:
                            globalSpeedPct += val;
                            break;
                        case Stat.AttackAndCastSpeedPlusPct:
                            globalSpeedPct += val * 1.5;
                            break;

                        // Critical strike
                        case Stat.LocalCriticalStrikeChance:
                            localCritFlat += val;
                            break;
                        case Stat.LocalCriticalStrikeChancePlusPct:
                            localCritPct += val;
                            break;
                        case Stat.LocalCriticalStrikeMultiplierPlus:
                            localCritMulti += val;
                            break;
                        case Stat.CriticalStrikeChancePlusPct:
                        case Stat.SpellCriticalStrikeChancePlusPct:
                            globalCritPct += val;
                            break;
                        case Stat.BaseCriticalStrikeMultiplierPlus:
                        case Stat.SpellCriticalStrikeMultiplierPlus:
                            globalCritMulti += val;
                            break;

                        // Gem levels
                        case Stat.AllSkillGemLevelPlus:
                            gemLevelUnits += val * 2.0;
                            break;
                        case Stat.SpellSkillGemLevelPlus:
                        case Stat.FireSpellSkillGemLevelPlus:
                        case Stat.ColdSpellSkillGemLevelPlus:
                        case Stat.LightningSpellSkillGemLevelPlus:
                        case Stat.ChaosSpellSkillGemLevelPlus:
                        case Stat.PhysicalSpellSkillGemLevelPlus:
                        case Stat.MinionSkillGemLevelPlus:
                            gemLevelUnits += val * 1.25;
                            break;
                        case Stat.LocalSocketedGemLevelPlus:
                        case Stat.LocalSocketedSpellGemLevelPlus:
                        case Stat.LocalSocketedMeleeGemLevelPlus:
                        case Stat.LocalSocketedBowGemLevelPlus:
                        case Stat.LocalSocketedMinionGemLevelPlus:
                        case Stat.LocalSocketedFireGemLevelPlus:
                        case Stat.LocalSocketedColdGemLevelPlus:
                        case Stat.LocalSocketedLightningGemLevelPlus:
                        case Stat.LocalSocketedChaosGemLevelPlus:
                        case Stat.LocalSocketedElementalGemLevelPlus:
                            gemLevelUnits += val * 0.6;
                            break;

                        // Item rarity
                        case Stat.BaseItemFoundRarityPlusPct:
                            rarityPct += val;
                            break;
                    }
                }
            }
        }

        double q = item.Quality;
        double itemArmour = (baseArmour + localFlatArmour) > 0
            ? Math.Max(0, (baseArmour + localFlatArmour) * (1.0 + (q + localArmourPct) / 100.0))
            : 0;
        double itemEvasion = (baseEvasion + localFlatEvasion) > 0
            ? Math.Max(0, (baseEvasion + localFlatEvasion) * (1.0 + (q + localEvasionPct) / 100.0))
            : 0;
        double itemEs = (baseEs + localFlatEs) > 0
            ? Math.Max(0, (baseEs + localFlatEs) * (1.0 + (q + localEsPct) / 100.0))
            : 0;

        double lifeUnits = flatLife / 20.0 + lifePct / 2.0;
        double esUnits = itemEs / 60.0 + globalFlatEs / 15.0 + globalEsPct / 4.0;
        double defUnits = (itemArmour + itemEvasion) / 250.0
            + (globalFlatArmour + globalFlatEvasion) / 80.0
            + (globalArmourPct + globalEvasionPct) / 8.0;
        double eleResUnits = eleRes / 12.0;
        double chaosResUnits = chaosRes / 8.0;
        double suppUnits = suppression / 4.0;
        double attrUnits = attributes / 15.0;
        double msUnits = moveSpeed / 6.0;

        double weaponUnits = 0;
        if (skills?.WeaponBase(type.Row) is { AttackMs: > 0 } wb)
        {
            double basePhysAvg = (wb.Min + wb.Max) * 0.5;
            double localPhysAvg = (localPhysFlatMin + localPhysFlatMax) * 0.5;
            double physAvg = Math.Max(0, (basePhysAvg + localPhysAvg) * (1.0 + (q + localPhysPct) / 100.0));
            double eleAvg = Math.Max(0, (localEleFlatMin + localEleFlatMax) * 0.5);
            double aps = Math.Max(0.1, (1000.0 / wb.AttackMs) * (1.0 + localAttackSpeedPct / 100.0));
            double totalDps = (physAvg + eleAvg) * aps;
            weaponUnits += totalDps / 60.0;
        }
        else if (localPhysFlatMin > 0 || localPhysFlatMax > 0 || localEleFlatMin > 0 || localEleFlatMax > 0 || localPhysPct > 0)
        {
            double localPhysAvg = (localPhysFlatMin + localPhysFlatMax) * 0.5;
            double eleAvg = (localEleFlatMin + localEleFlatMax) * 0.5;
            weaponUnits += (localPhysAvg * (1.0 + (q + localPhysPct) / 100.0) + eleAvg) / 15.0;
        }
        weaponUnits += (attackFlatMin + attackFlatMax) * 0.5 / 6.0 + attackDmgPct / 15.0;

        double spellUnits = spellDmgPct / 15.0 + (spellFlatMin + spellFlatMax) * 0.5 / 12.0;
        double speedUnits = globalSpeedPct / 4.0 + localAttackSpeedPct / 6.0;
        double critUnits = globalCritPct / 20.0 + localCritPct / 10.0 + localCritFlat / 100.0
            + (globalCritMulti + localCritMulti) / 8.0;
        double rarityUnits = rarityPct / 10.0;

        // Keep the command breakdown and the actual evaluator on one formula.
        double Part(double points, string ru, string en)
        {
            if (contributions is not null && double.IsFinite(points) && points != 0)
                contributions.Add((ru, en, points));
            return points;
        }

        double score =
            Part(lifeUnits * weights.Life, "Жизнь", "Life")
            + Part(esUnits * weights.EnergyShield, "Энергощит", "ES")
            + Part(defUnits * weights.Defences, "Защита", "Defences")
            + Part(eleResUnits * weights.ElementalRes, "Сопр. стихиям", "Elemental res")
            + Part(chaosResUnits * weights.ChaosRes, "Хаос", "Chaos res")
            + Part(suppUnits * weights.SpellSuppression, "Подавление", "Suppression")
            + Part(attrUnits * weights.Attributes, "Атрибуты", "Attributes")
            + Part(msUnits * weights.MovementSpeed, "Движение", "Movement")
            + Part(weaponUnits * weights.WeaponDps, "Оружие", "Weapon")
            + Part(spellUnits * weights.SpellDamage, "Чары", "Spells")
            + Part(speedUnits * weights.AttackCastSpeed, "Скорость", "Speed")
            + Part(critUnits * weights.Crit, "Крит", "Crit")
            + Part(gemLevelUnits * weights.GemLevels, "Камни", "Gems")
            + Part(rarityUnits * weights.Rarity, "Редкость", "Rarity");

        return double.IsFinite(score) && score > 0 ? score : 0.0;
    }

    /// <summary>
    /// Resolves whether a candidate drop is compatible with the player's equipped slots and returns
    /// the baseline score to beat (or <c>null</c> when the target slot is empty).
    /// Returns <c>false</c> when the item class is unsupported, incompatible (e.g. 2H weapon with a shield,
    /// quiver without a bow, mixed wand/melee dual-wield), or blocked by <c>CompareUniqueEquipped == false</c>.
    /// </summary>
    internal static bool TryResolveBaseline(
        string? dropClass,
        IReadOnlyDictionary<byte, EquippedSlotInfo> equipped,
        SmartIdentifyConfig cfg,
        out bool slotEmpty,
        out double baselineScore, bool? ring3Available = null)
    {
        slotEmpty = false;
        baselineScore = 0;

        var kind = ClassifyItemClass(dropClass);
        if (kind == SmartIdentifySlotKind.None) return false;

        switch (kind)
        {
            case SmartIdentifySlotKind.BodyArmour:
                return SingleSlot(PlayerInventories.BodyArmour, equipped, cfg, out slotEmpty, out baselineScore);
            case SmartIdentifySlotKind.Helmet:
                return SingleSlot(PlayerInventories.Helmet, equipped, cfg, out slotEmpty, out baselineScore);
            case SmartIdentifySlotKind.Gloves:
                return SingleSlot(PlayerInventories.Gloves, equipped, cfg, out slotEmpty, out baselineScore);
            case SmartIdentifySlotKind.Boots:
                return SingleSlot(PlayerInventories.Boots, equipped, cfg, out slotEmpty, out baselineScore);
            case SmartIdentifySlotKind.Belt:
                return SingleSlot(PlayerInventories.Belt, equipped, cfg, out slotEmpty, out baselineScore);
            case SmartIdentifySlotKind.Amulet:
                return SingleSlot(PlayerInventories.Amulet, equipped, cfg, out slotEmpty, out baselineScore);

            case SmartIdentifySlotKind.Ring:
            {
                bool has1 = equipped.TryGetValue(PlayerInventories.Ring1, out var r1);
                bool has2 = equipped.TryGetValue(PlayerInventories.Ring2, out var r2);
                bool has3 = equipped.TryGetValue(PlayerInventories.Ring3, out var r3);
                bool third = ring3Available ?? has3;
                if (!has1 || !has2 || (third && !has3))
                {
                    slotEmpty = true;
                    return cfg.IdentifyIfSlotEmpty;
                }

                bool found = false;
                double minScore = double.MaxValue;
                Consider(r1, cfg.CompareUniqueEquipped, ref found, ref minScore);
                Consider(r2, cfg.CompareUniqueEquipped, ref found, ref minScore);
                // A stranded item in a disabled slot must not lower the baseline.
                if (third && has3)
                    Consider(r3, cfg.CompareUniqueEquipped, ref found, ref minScore);

                if (!found) return false;
                baselineScore = minScore;
                return true;
            }

            case SmartIdentifySlotKind.Quiver:
            {
                bool hasMain = equipped.TryGetValue(PlayerInventories.Weapon1, out var main);
                if (!hasMain || !string.Equals(main.ItemClass, "Bow", StringComparison.Ordinal))
                    return false; // Quiver without a bow: incompatible.
                bool hasOff = equipped.TryGetValue(PlayerInventories.Offhand1, out var off);
                if (!hasOff)
                {
                    slotEmpty = true;
                    return cfg.IdentifyIfSlotEmpty;
                }
                if (!string.Equals(off.ItemClass, "Quiver", StringComparison.Ordinal))
                    return false;
                if (off.IsUnique && !cfg.CompareUniqueEquipped)
                    return false;
                baselineScore = off.Score;
                return true;
            }

            case SmartIdentifySlotKind.Shield:
            {
                bool hasMain = equipped.TryGetValue(PlayerInventories.Weapon1, out var main);
                if (hasMain && IsTwoHandClass(main.ItemClass))
                    return false; // Shield with a 2H weapon / bow: incompatible.
                bool hasOff = equipped.TryGetValue(PlayerInventories.Offhand1, out var off);
                if (!hasOff)
                {
                    slotEmpty = true;
                    return cfg.IdentifyIfSlotEmpty;
                }
                if (!string.Equals(off.ItemClass, "Shield", StringComparison.Ordinal))
                    return false;
                if (off.IsUnique && !cfg.CompareUniqueEquipped)
                    return false;
                baselineScore = off.Score;
                return true;
            }

            case SmartIdentifySlotKind.TwoHandWeapon:
            {
                bool hasOff = equipped.TryGetValue(PlayerInventories.Offhand1, out var off);
                if (hasOff)
                {
                    bool bowWithQuiver = string.Equals(dropClass, "Bow", StringComparison.Ordinal)
                        && string.Equals(off.ItemClass, "Quiver", StringComparison.Ordinal);
                    if (!bowWithQuiver)
                        return false; // 2H vs shield / dual-wield / mismatched quiver: incompatible.
                }

                bool hasMain = equipped.TryGetValue(PlayerInventories.Weapon1, out var main);
                if (!hasMain)
                {
                    slotEmpty = true;
                    return cfg.IdentifyIfSlotEmpty;
                }
                if (main.IsUnique && !cfg.CompareUniqueEquipped)
                    return false;
                baselineScore = main.Score;
                return true;
            }

            case SmartIdentifySlotKind.OneHandWeapon:
            {
                bool hasMain = equipped.TryGetValue(PlayerInventories.Weapon1, out var main);
                bool hasOff = equipped.TryGetValue(PlayerInventories.Offhand1, out var off);
                bool dropIsWand = string.Equals(dropClass, "Wand", StringComparison.Ordinal);

                if (hasMain && IsTwoHandClass(main.ItemClass))
                    return false; // 1H weapon while wielding 2H / bow: incompatible.

                bool offIsOneHand = hasOff && IsOneHandClass(off.ItemClass);
                bool mainIsOneHand = hasMain && IsOneHandClass(main.ItemClass);

                // Dual-wielding two 1H weapons: match wand/melee group and compare against the weakest.
                if (mainIsOneHand && offIsOneHand)
                {
                    bool mainIsWand = string.Equals(main.ItemClass, "Wand", StringComparison.Ordinal);
                    bool offIsWand = string.Equals(off.ItemClass, "Wand", StringComparison.Ordinal);
                    if (dropIsWand != mainIsWand || dropIsWand != offIsWand)
                        return false;

                    bool found = false;
                    double minScore = double.MaxValue;
                    Consider(main, cfg.CompareUniqueEquipped, ref found, ref minScore);
                    Consider(off, cfg.CompareUniqueEquipped, ref found, ref minScore);
                    if (!found) return false;
                    baselineScore = minScore;
                    return true;
                }

                if (!hasMain)
                {
                    if (hasOff && string.Equals(off.ItemClass, "Quiver", StringComparison.Ordinal))
                        return false;
                    if (offIsOneHand && dropIsWand != string.Equals(off.ItemClass, "Wand", StringComparison.Ordinal))
                        return false;
                    slotEmpty = true;
                    return cfg.IdentifyIfSlotEmpty;
                }

                if (main.IsUnique && !cfg.CompareUniqueEquipped)
                    return false;
                baselineScore = main.Score;
                return true;
            }

            default:
                return false;
        }
    }

    static bool SingleSlot(
        byte row,
        IReadOnlyDictionary<byte, EquippedSlotInfo> equipped,
        SmartIdentifyConfig cfg,
        out bool slotEmpty,
        out double baselineScore)
    {
        if (!equipped.TryGetValue(row, out var eq))
        {
            slotEmpty = true;
            baselineScore = 0;
            return cfg.IdentifyIfSlotEmpty;
        }
        slotEmpty = false;
        if (eq.IsUnique && !cfg.CompareUniqueEquipped)
        {
            baselineScore = 0;
            return false;
        }
        baselineScore = eq.Score;
        return true;
    }

    static void Consider(EquippedSlotInfo slot, bool compareUnique, ref bool found, ref double minScore)
    {
        if (slot.IsUnique && !compareUnique) return;
        if (!found || slot.Score < minScore)
        {
            minScore = slot.Score;
            found = true;
        }
    }

    internal static double Threshold(double baseline, SmartIdentifyConfig cfg) => baseline * (1.0 + cfg.MinUpgradePct / 100.0);

    internal static bool IsEligibleCandidate(Item item, ItemCatalog.BaseType type, int areaLevel, bool playerDropped, SmartIdentifyConfig? cfg)
    {
        if (cfg is null || !cfg.Enabled) return false;
        if (playerDropped || item.Identified || item.Corrupted || item.Mirrored) return false;
        if (item.Rarity == ItemRarity.Rare)
        {
            if (!cfg.IdentifyRare) return false;
        }
        else if (item.Rarity == ItemRarity.Magic)
        {
            if (!cfg.IdentifyMagic) return false;
        }
        else if (item.Rarity == ItemRarity.Unique)
        {
            if (!cfg.IdentifyUnique) return false;
        }
        else
        {
            return false;
        }

        if (areaLevel < cfg.MinAreaLevel) return false;
        if (type.MaxStack > 1 || type.Quest is not null || type.QuestContract is not null) return false;
        // Unique effects are not reliably represented by the equipment score.
        return item.Rarity == ItemRarity.Unique || ClassifyItemClass(type.Class) != SmartIdentifySlotKind.None;
    }

    internal static bool ShouldIdentify(
        Item item,
        ItemCatalog.BaseType type,
        int areaLevel,
        bool playerDropped,
        SmartIdentifyConfig? cfg,
        IReadOnlyDictionary<byte, EquippedSlotInfo> equipped,
        ItemCatalog? catalog,
        SkillCatalog? skills,
        double? precomputedDropScore = null, bool? ring3Available = null)
    {
        if (!IsEligibleCandidate(item, type, areaLevel, playerDropped, cfg))
            return false;

        if (item.Rarity == ItemRarity.Unique) return true;
        if (!TryResolveBaseline(type.Class, equipped, cfg!, out bool slotEmpty, out double baselineScore, ring3Available))
            return false;

        if (slotEmpty)
            return true;

        double dropScore = precomputedDropScore ?? Evaluate(item, type, catalog, skills, cfg!.Weights);
        return dropScore > Threshold(baselineScore, cfg!);
    }

    internal static Item TryIdentify(
        Item item,
        ItemCatalog.BaseType type,
        int areaLevel,
        bool playerDropped,
        SmartIdentifyConfig? cfg,
        IReadOnlyDictionary<byte, EquippedSlotInfo> equipped,
        ItemCatalog? catalog,
        SkillCatalog? skills,
        double? precomputedDropScore = null, bool? ring3Available = null) =>
        ShouldIdentify(item, type, areaLevel, playerDropped, cfg, equipped, catalog, skills, precomputedDropScore, ring3Available)
            ? item with { Identified = true }
            : item;
}

/// <summary>
/// Server-side smart ground identification engine.
/// Registers on <see cref="GameEvents.GroundItemPreparing"/> AFTER loot/exciting/tier-window hooks so
/// it evaluates final rolled modifiers without rerolling or mutating them.
/// Performs an immediate zero-allocation early exit when disabled.
/// </summary>
public sealed class SmartIdentifyEngine : IDisposable
{
    const long EquipmentCacheTtlMs = 2500;

    sealed class PlayerSlotCache
    {
        public readonly object Gate = new();
        public long Mutations = -1;
        public long TimestampMs;
        public bool Ring3Available;
        public long Version;
        public SmartIdentifyWeights Weights = new();
        public Dictionary<byte, EquippedSlotInfo> Slots = new();
    }

    readonly BalanceStudioState _state;
    readonly LootBalanceHooks? _lootHooks;
    readonly LootAntiClutterEngine? _antiClutter;
    readonly Action<string> _log;
    readonly List<IDisposable> _subscriptions = [];
    readonly ConditionalWeakTable<PlayerInventories, PlayerSlotCache> _slotCaches = new();
    int _disposed;

    internal SmartIdentifyEngine(
        BalanceStudioState state,
        LootBalanceHooks? lootHooks,
        LootAntiClutterEngine? antiClutter,
        Action<string> log)
    {
        _state = state;
        _lootHooks = lootHooks;
        _antiClutter = antiClutter;
        _log = log;
    }

    readonly object _gate = new();
    IDisposable? _score;
    string? _owner;

    public void Register(string ownerId)
    {
        lock (_gate)
        {
            if (_disposed != 0 || _owner is not null) return;
            _owner = ownerId;
            _subscriptions.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
            _state.LootChanged += SyncCommand;
            SyncCommand();
        }
    }

    void SyncCommand()
    {
        lock (_gate)
        {
            if (_disposed != 0 || _owner is null) return;
            bool enable = _state.Current.Loot.SmartIdentify is { Enabled: true, EnableScoreCommand: true };
            if (enable == (_score is not null)) return;
            if (enable) _score = GameEvents.Command(_owner, "bs_score", "/bs_score", ScoreCommand);
            else Interlocked.Exchange(ref _score, null)?.Dispose();
            PlayerRuleRefresh.Online(p => { Program.ForgetCommands(p); return Task.CompletedTask; }, _log);
        }
    }

    async Task ScoreCommand(Player p, string[] args)
    {
        if (Volatile.Read(ref _disposed) != 0 || p.Closed || p.LeavingArea || p.PendingTransfer is not null
            || _state.Current.Loot.SmartIdentify is not { Enabled: true, EnableScoreCommand: true } cfg) return;
        var cursor = Game.ItemsOf(p).Items(PlayerInventories.Cursor);
        var who = Program.PlayerOf(p);
        bool ru = InGameText.IsRu;
        if (cursor.Count != 1)
        {
            await who.Tell(InGameText.L(ru, "Возьмите предмет на курсор и введите /bs_score.", "Hold an item on the cursor and use /bs_score."));
            return;
        }
        var catalog = Game.ItemsFor(p);
        if (!TryGetEquippedScores(p, catalog, cfg.Weights, out var slots, out var third)) return;
        await who.Tell(ScoreText(cursor[0].Item, catalog, slots, cfg, ru, third));
    }

    internal static string ScoreText(Item item, ItemCatalog catalog, IReadOnlyDictionary<byte, EquippedSlotInfo> slots,
        SmartIdentifyConfig cfg, bool ru, bool? ring3Available = null)
    {
        string T(string r, string e) => InGameText.L(ru, r, e);
        if (!item.Identified && item.Rarity != ItemRarity.Normal)
            return T("Сначала опознайте предмет на курсоре.", "Identify the item on the cursor first.");
        if (catalog.ByHash(item.TypeHash) is not { } type
            || SmartIdentifyEvaluator.ClassifyItemClass(type.Class) == SmartIdentifySlotKind.None)
            return T("У этого предмета нет сравнимого слота.", "This item has no comparable equipment slot.");
        var parts = new List<(string Ru, string En, double Points)>(14);
        double value = SmartIdentifyEvaluator.Evaluate(item, type, catalog, Program.Skills, cfg.Weights, parts);
        string first = $"{T("Курсор", "Cursor")} · {type.Name} · {value:0.##}";
        bool accepted = SmartIdentifyEvaluator.TryResolveBaseline(type.Class, slots, cfg, out bool empty, out double baseline, ring3Available);
        bool blockedUnique = !accepted && !empty && !cfg.CompareUniqueEquipped
            && SmartIdentifyEvaluator.TryResolveBaseline(type.Class, slots, cfg with { CompareUniqueEquipped = true }, out empty, out baseline, ring3Available);
        string compare;
        if (empty) compare = accepted ? T("Слот пуст · подходит", "Empty slot · eligible")
            : T("Пустые слоты пропускаются", "Empty slots are skipped");
        else if (!accepted && !blockedUnique) compare = T("Несовместимо с экипировкой", "Incompatible equipment");
        else
        {
            double threshold = SmartIdentifyEvaluator.Threshold(baseline, cfg);
            string matched = blockedUnique ? T("уник защищён", "unique protected")
                : value > threshold ? T("выше порога", "above threshold") : T("ниже или равен", "at or below");
            compare = $"{T("Надето", "Equipped")} {baseline:0.##} · {T("порог", "threshold")} (+{cfg.MinUpgradePct}%) > {threshold:0.##} · {matched}";
        }
        var top = parts.OrderByDescending(x => Math.Abs(x.Points)).Take(3)
            .Select(x => $"{T(x.Ru, x.En)} {x.Points:+0.##;-0.##;0}");
        string detail = parts.Count == 0 ? T("Нет учитываемых свойств", "No weighted stats") : string.Join(" · ", top);
        return first + "\n" + compare + "\n" + detail;
    }

    static int AreaLevelOf(Player player) =>
        Game.MapRunOf(player) is { Area.Level: > 0 } run
            ? run.Area.Level
            : ServerLevels.AreaLevel(player.Layout.Id);

    bool TryGetEquippedScores(Player player, ItemCatalog catalog, SmartIdentifyWeights weights, out Dictionary<byte, EquippedSlotInfo> slots, out bool ring3Available)
    {
        slots = EmptySlots;
        ring3Available = false;
        string? charName = player.Character?.Name;
        if (string.IsNullOrEmpty(charName)) return false;

        var inv = PlayerInventories.Current(charName);
        if (inv is null) return false;

        var cache = _slotCaches.GetValue(inv, static _ => new PlayerSlotCache());
        long nowMs = Environment.TickCount64;
        long mutations = inv.Mutations;
        long version = _state.Version;

        lock (cache.Gate)
        {
            if (cache.Mutations == mutations && cache.Version == version
                && (nowMs - cache.TimestampMs) < EquipmentCacheTtlMs
                && cache.Weights == weights)
            {
                slots = cache.Slots;
                ring3Available = cache.Ring3Available;
                return true;
            }

            var next = new Dictionary<byte, EquippedSlotInfo>(11);
            var skills = Program.Skills;
            var equipped = inv.EquipmentSnapshot();
            for (int i = 0; i < equipped.Count; i++)
            {
                var (row, entry) = equipped[i];
                var item = entry.Item;
                var bt = catalog.ByHash(item.TypeHash);
                if (bt is null) continue;
                bool isUnique = item.Rarity == ItemRarity.Unique;
                double score = SmartIdentifyEvaluator.Evaluate(item, bt, catalog, skills, weights);
                next[row] = new EquippedSlotInfo(bt.Class ?? "", isUnique, score);
            }

            ring3Available = cache.Ring3Available = Game.Ring3Enabled(player, equipped);
            cache.Version = version;
            cache.Mutations = mutations;
            cache.TimestampMs = nowMs;
            cache.Weights = weights;
            cache.Slots = next;
            slots = next;
            return true;
        }
    }

    static readonly Dictionary<byte, EquippedSlotInfo> EmptySlots = [];

    internal Item OnGroundItemPreparing(Player player, Item item)
    {
        if (Volatile.Read(ref _disposed) != 0) return item;
        var snap = _state.Current;
        var cfg = snap.Loot.SmartIdentify;
        if (cfg is null || !cfg.Enabled) return item;
        if (item.Identified || item.Rarity is not (ItemRarity.Magic or ItemRarity.Rare or ItemRarity.Unique)) return item;
        if (item.Rarity == ItemRarity.Unique && !cfg.IdentifyUnique) return item;
        if (item.Rarity == ItemRarity.Rare && !cfg.IdentifyRare) return item;
        if (item.Rarity == ItemRarity.Magic && !cfg.IdentifyMagic) return item;

        var catalog = Game.ItemsFor(player);
        var type = catalog.ByHash(item.TypeHash);
        if (type is null) return item;

        int areaLevel = AreaLevelOf(player);
        if (!SmartIdentifyEvaluator.IsEligibleCandidate(item, type, areaLevel, playerDropped: false, cfg))
            return item;

        if (_lootHooks is not null && _lootHooks.IsItemBlocked(snap.Loot, type.Id))
            return item;

        if (_antiClutter is not null && _antiClutter.WillDeleteItem(player, snap, item, type, areaLevel, catalog))
            return item;
        if (item.Rarity == ItemRarity.Unique) return item with { Identified = true };

        try
        {
            double dropScore = SmartIdentifyEvaluator.Evaluate(item, type, catalog, Program.Skills, cfg.Weights);
            if (TryGetEquippedScores(player, catalog, cfg.Weights, out var ownerSlots, out var ownerThird)
                && SmartIdentifyEvaluator.ShouldIdentify(item, type, areaLevel, playerDropped: false, cfg, ownerSlots, catalog, Program.Skills, dropScore, ownerThird))
            {
                return item with { Identified = true };
            }

            // In multi-player instances, also check other active players in the same instance.
            if (player.Instance is { } instance)
            {
                foreach (var other in instance.InGamePlayers())
                {
                    if (ReferenceEquals(other, player)) continue;
                    var otherCatalog = Game.ItemsFor(other);
                    if (TryGetEquippedScores(other, otherCatalog, cfg.Weights, out var otherSlots, out var otherThird)
                        && SmartIdentifyEvaluator.ShouldIdentify(item, type, areaLevel, playerDropped: false, cfg, otherSlots, otherCatalog, Program.Skills, dropScore, otherThird))
                    {
                        return item with { Identified = true };
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _log($"[smart-identify] evaluation failed: {ex.Message}");
        }

        return item;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        lock (_gate)
        {
            _state.LootChanged -= SyncCommand;
            Interlocked.Exchange(ref _score, null)?.Dispose();
            _owner = null;
        }
        for (int i = 0; i < _subscriptions.Count; i++)
        {
            try { _subscriptions[i].Dispose(); }
            catch (Exception ex) { _log($"[smart-identify] failed to dispose subscription: {ex.Message}"); }
        }
        _subscriptions.Clear();
        _slotCaches.Clear();
    }
}
