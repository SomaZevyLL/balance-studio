using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>Bounds for numeric edits only. Identity values and stock items are never rewritten.</summary>
internal static class StatBounds
{
    internal static bool IsProtectedStat(ModCatalog.Mod mod, int index)
    {
        if ((uint)index >= (uint)mod.Stats.Count) return true;
        if (ItemAnoints.IsGrantedPassiveStat(mod.Stats[index].Id)) return true;
        string name = mod.Stats[index].Name;
        return name.Contains("_index", StringComparison.Ordinal)
            || name.StartsWith("local_unique_jewel_alternate_tree_", StringComparison.Ordinal)
            || name.Contains("notable_hash", StringComparison.Ordinal)
            || name.EndsWith("_seed", StringComparison.Ordinal)
            || name == "local_jewel_variable_ring_radius_value"
            || index == 0 && (mod.Id.StartsWith("LocalExileTwistFx", StringComparison.Ordinal)
                || mod.Id.StartsWith("LocalExileCustom", StringComparison.Ordinal)
                || mod.Id.StartsWith("LocalExileEmporium", StringComparison.Ordinal));
    }

    static int Floor(string name) => name switch
    {
        "local_charges_used_+%" or "charges_used_+%" => -80,
        "local_attack_speed_+%" or "local_critical_strike_chance_+%" or "flask_duration_+%"
            or "local_flask_duration_+%" or "local_flask_duration_+%_final" or "local_flask_recovery_speed_+%"
            or "local_flask_amount_to_recover_+%" or "local_flask_life_to_recover_+%" or "local_flask_mana_to_recover_+%"
            or "local_max_charges_+%" or "local_charges_added_+%" => -90,
        "local_physical_damage_+%" => -99,
        "local_attribute_requirements_+%" or "local_strength_requirement_+%" or "local_dexterity_requirement_+%"
            or "local_intelligence_requirement_+%" => -100,
        _ when name.EndsWith("charges_used_+%", StringComparison.Ordinal) => -80,
        _ when name.EndsWith("_cost_+%", StringComparison.Ordinal) || name.EndsWith("_reservation_+%", StringComparison.Ordinal) => -95,
        _ when name.StartsWith("local_minimum_added_", StringComparison.Ordinal)
            || name.StartsWith("local_maximum_added_", StringComparison.Ordinal) => 0,
        _ => -1_000_000,
    };

    internal static int Clamp(string name, int value) => name switch
    {
        "flasks_%_chance_to_not_consume_charges" => Math.Clamp(value, 0, 80),
        "local_flask_recovery_amount_%_to_recover_instantly" => Math.Clamp(value, 0, 100),
        "base_mana_cost_-%" or "skill_cooldown_-%" => Math.Clamp(value, -1_000_000, 95),
        _ => Math.Clamp(value, Floor(name), 1_000_000)
    };

    internal static (int Min, int Max) Range(ModCatalog.Mod mod, int i, int a, int b)
    {
        if (IsProtectedStat(mod, i)) return mod.RangeAt(i);
        string name = mod.Stats[i].Name;
        int floor = DefenceMask(mod.Stats[i].Id) switch { 0 => int.MinValue, < 16 => 0, _ => -100 };
        return (Math.Max(floor, Clamp(name, Math.Min(a, b))), Math.Max(floor, Clamp(name, Math.Max(a, b))));
    }

    // Low bits select flat armour, evasion, ES and ward. High bits select their percentage multipliers.
    static int DefenceMask(uint id) => id switch
    {
        Stat.LocalBasePhysicalDamageReductionRating => 1,
        Stat.LocalBaseEvasionRating => 2,
        Stat.LocalEnergyShield => 4,
        Stat.LocalEvasionRatingAndEnergyShield => 6,
        Stat.LocalWard => 8,
        Stat.LocalPhysicalDamageReductionRatingPlusPct => 16,
        Stat.LocalEvasionRatingPlusPct => 32,
        Stat.LocalEnergyShieldPlusPct => 64,
        Stat.LocalWardPlusPct => 128,
        Stat.LocalArmourAndEvasionPlusPct => 48,
        Stat.LocalArmourAndEnergyShieldPlusPct => 80,
        Stat.LocalEvasionAndEnergyShieldPlusPct => 96,
        Stat.LocalArmourAndEvasionAndEnergyShieldPlusPct => 112,
        _ => 0,
    };

    internal static Item SanitizeItemBounds(ItemCatalog catalog, Item item)
    {
        if (item.Mods.Count == 0 || catalog.ByHash(item.TypeHash) is not { } type) return item;
        var defence = catalog.Defences(type);
        var charges = catalog.FlaskChargesOf(type);
        Span<long> room = stackalloc long[8] { defence?.ArmourMin ?? 0, defence?.EvasionMin ?? 0,
            defence?.EnergyShieldMin ?? 0, defence?.WardMin ?? 0, 100, 100, 100, 100 };
        Dictionary<uint, long>? sums = null;
        ItemMod[]? output = null;
        // Count positive contributions first. Then debit every affected pool, including hybrid defences.
        for (int pass = 0; pass < 2; pass++)
        for (int m = 0; m < item.Mods.Count; m++)
        {
            var line = output?[m] ?? item.Mods[m];
            if (catalog.Mods.ByHash(line.Hash) is not { } def) continue;
            int[]? changed = null;
            for (int i = 0; i < line.Values.Count; i++)
            {
                int raw = line.Values[i];
                if ((raw < 0 ? 1 : 0) != pass || IsProtectedStat(def, i)) continue;
                var stat = def.Stats[i];
                int value = Clamp(stat.Name, raw);
                int mask = DefenceMask(stat.Id);
                for (int bit = 0; mask != 0 && bit < 8; bit++)
                    if ((mask & (1 << bit)) != 0) value = (int)Math.Max(value, -room[bit]);
                for (int bit = 0; mask != 0 && bit < 8; bit++)
                    if ((mask & (1 << bit)) != 0) room[bit] += value;

                int floor = Floor(stat.Name);
                if (charges is not null)
                {
                    if (stat.Id == Stat.LocalChargesUsedPlusPct && charges.ChargesPerUse > 0)
                        floor = Math.Max(floor, (int)Math.Ceiling(100d / charges.ChargesPerUse) - 100);
                    if (stat.Id == Stat.LocalExtraMaxCharges) floor = 1 - Math.Max(1, charges.MaxCharges);
                }
                if (floor > -1_000_000)
                {
                    sums ??= new();
                    long previous = sums.GetValueOrDefault(stat.Id);
                    value = (int)Math.Max(value, floor - previous);
                    sums[stat.Id] = previous + value;
                }
                if (value != raw) (changed ??= line.Values.ToArray())[i] = value;
            }
            if (changed is not null)
                (output ??= item.Mods.ToArray())[m] = line with { Values = changed };
        }
        return output is null ? item : item with { Mods = output };
    }
}
