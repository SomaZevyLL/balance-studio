using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace BalanceStudio;

/// <summary>Built-in positive explicit roll buffs and vanilla reset preset for unique items.</summary>
public static class UniqueBalancePresets
{
    public const string BuiltinId = "builtin_uniques_weak_buffs";
    public const string VanillaUniquesPresetId = "builtin_uniques_vanilla";
    public const string CatalogFile = "weak-unique-buffs.json";

    internal readonly record struct StatLabel(
        string Ru,
        string En,
        bool Percent,
        int Divisor = 1,
        string UnitRu = "",
        string UnitEn = "",
        bool LowerIsBetter = false);

    sealed record BuffRow(string Key, int ModIndex, string ModId, int StatIndex, string StatId,
        int BaseMin, int BaseMax, int Min, int Max);

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    // Min/max added damage is a pair of independently rolled positive stats, not a single range.
    static readonly Regex AddedDamage = new(
        @"^(local|attack|spell|spell_and_attack)_(minimum|maximum)_added_(physical|fire|cold|lightning|chaos)_damage(?:_with_bow)?$",
        RegexOptions.CultureInvariant);

    static readonly Regex LowerIsBetterFallback = new(
        @"damage_taken_(from_hits_|over_time_|from_crit_)?\+|_damage_taken_per_minute|_cost_\+|charges_used_\+|requirements?_\+"
        + @"|^lose_.*_when_|^(local_)?self_.*(duration|effect)_\+%|(curse|chill|shocked)_effect(iveness)?_on_self_\+%|ailment_on_self_duration_\+%"
        + @"|against_self|^self_.*damage_on_.*skill_use|life_taken_per_minute|reservation_efficiency_-2%_per_1|^-%_of_your",
        RegexOptions.CultureInvariant);

    static readonly Regex OnEnemiesFallback = new(
        @"enem(y|ies).*damage_taken|ailment_types|chilling_areas",
        RegexOptions.CultureInvariant);

    internal static bool IsLowerIsBetter(string statId)
    {
        if (string.IsNullOrWhiteSpace(statId))
            return false;
        if (TryDescribeStat(statId, out var label))
            return label.LowerIsBetter;
        if (OnEnemiesFallback.IsMatch(statId)
            || statId.Contains("_reduction_", StringComparison.Ordinal)
            || statId.Contains("_avoid_", StringComparison.Ordinal)
            || statId.Contains("damage_taken_as_", StringComparison.Ordinal)
            || statId.Contains("damage_taken_goes_to_", StringComparison.Ordinal)
            || statId.Contains("damage_taken_gained_as_", StringComparison.Ordinal)
            || statId.Contains("damage_taken_recouped_", StringComparison.Ordinal))
            return false;
        return LowerIsBetterFallback.IsMatch(statId);
    }

    internal static string StatChangeDirection(int origMin, int origMax, int curMin, int curMax, bool lowerIsBetter)
    {
        var (oLo, oHi) = (Math.Min(origMin, origMax), Math.Max(origMin, origMax));
        var (cLo, cHi) = (Math.Min(curMin, curMax), Math.Max(curMin, curMax));
        if (cLo == oLo && cHi == oHi)
            return "unchanged";
        bool onlyUp = cLo >= oLo && cHi >= oHi;
        bool onlyDown = cLo <= oLo && cHi <= oHi;
        if (!onlyUp && !onlyDown)
            return "neutral";
        return lowerIsBetter ? (onlyDown ? "buff" : "nerf") : (onlyUp ? "buff" : "nerf");
    }

    public static StoredPreset? Load(string modFolder, UniqueCatalogBridge catalog, Action<string> log)
    {
        string path = Path.Combine(modFolder, "Data", CatalogFile);
        BuffRow?[]? rows;
        try
        {
            if (!File.Exists(path))
            {
                log($"weak unique preset unavailable: missing Data/{CatalogFile}");
                return null;
            }
            rows = JsonSerializer.Deserialize<BuffRow?[]>(File.ReadAllText(path), JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            log($"weak unique preset unavailable: {ex.Message}");
            return null;
        }

        if (rows is null || rows.Length == 0)
            return null;

        var duplicateStockKeys = GameDataCatalog.Uniques
            .GroupBy(u => UniqueCatalogBridge.MakeKey(u.Name, u.BaseTypeId), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Skip(1).Any()).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var items = new Dictionary<string, UniqueOverride>(StringComparer.OrdinalIgnoreCase);
        int invalid = rows.Count(row => row is null || string.IsNullOrWhiteSpace(row.Key));
        foreach (var group in rows.OfType<BuffRow>().Where(row => !string.IsNullOrWhiteSpace(row.Key))
            .GroupBy(row => row.Key, StringComparer.OrdinalIgnoreCase))
        {
            var desc = catalog.ByKey(group.Key);
            if (desc is null || duplicateStockKeys.Contains(group.Key) ||
                !TryBuild(desc, [.. group], out var ranges))
            {
                invalid++;
                if (invalid <= 10)
                    log($"weak unique preset skipped {group.Key}: invalid, ambiguous, or changed stock data");
                continue;
            }
            items.Add(desc.Key, new UniqueOverride { ExplicitRanges = ranges });
        }

        if (invalid > 0)
            log($"weak unique preset ignored {invalid} invalid item groups or unkeyed rows");
        if (items.Count == 0)
            return null;

        int modCount = items.Values.Sum(x => x.ExplicitRanges.Select(r => r.ModIndex).Distinct().Count());
        return new StoredPreset
        {
            Id = BuiltinId,
            Scope = "uniques",
            Name = "Ребаланс слабых уников (только баффы)",
            NameEn = "Weak Uniques Rebalance (Buffs Only)",
            Description = $"Усиление {items.Count} слабых и устаревших уников ({modCount} свойств: урон, скорость, защита, флаконы, самоцветы и смягчение штрафов). Только баффы, 0 нерфов; существующие ручные правки сохраняются.",
            DescriptionEn = $"Buffs {items.Count} weak and outdated unique items ({modCount} modifiers: damage, speed, defence, flasks, jewels, and softened drawbacks). Buffs only, 0 nerfs; existing manual edits are preserved.",
            BuiltIn = true,
            Data = new PresetPayload { Uniques = items },
        };
    }

    public static StoredPreset BuildVanillaUniquePreset() => new()
    {
        Id = VanillaUniquesPresetId,
        Scope = "uniques",
        Name = "Базовый (Сброс уников)",
        NameEn = "Vanilla (Reset Uniques)",
        Description = "Сбрасывает все переопределения уникальных предметов к стандартным значениям PoE.",
        DescriptionEn = "Resets all unique item overrides back to vanilla PoE defaults.",
        BuiltIn = true,
        Data = new PresetPayload
        {
            Uniques = new Dictionary<string, UniqueOverride>(StringComparer.OrdinalIgnoreCase),
        },
    };

    static bool TryBuild(UniqueDescriptor desc, BuffRow[] rows, out List<UniqueModRangeOverride> ranges)
    {
        ranges = [];
        var stock = desc.StockDefinition;
        if (stock.Variants is { Length: > 0 } || stock.RollGroups is { Length: > 0 })
            return false;

        GameDataCatalog.FoulbornMods.TryGetValue(UniqueCatalog.NameKey(desc.Name), out var foulborn);
        var seen = new HashSet<(int Mod, int Stat)>();
        foreach (var row in rows)
        {
            if (!string.Equals(row.Key, desc.Key, StringComparison.Ordinal)
                || string.IsNullOrEmpty(row.ModId) || string.IsNullOrEmpty(row.StatId)
                || row.ModIndex < 0 || row.ModIndex >= stock.Mods.Length || row.StatIndex < 0
                || !string.Equals(stock.Mods[row.ModIndex], row.ModId, StringComparison.Ordinal)
                || stock.Mods.Count(x => string.Equals(x, row.ModId, StringComparison.OrdinalIgnoreCase)) != 1
                || !seen.Add((row.ModIndex, row.StatIndex))
                || foulborn?.Any(p => p.Original == row.ModId || p.Foulborn == row.ModId) == true
                || Program.Items.Mods.ById(row.ModId) is not { } mod
                || row.StatIndex >= mod.Stats.Count || mod.RangeOverridden(row.StatIndex)
                || !TryDescribeStat(row.StatId, out var label))
                return false;

            var line = desc.StockExplicits.FirstOrDefault(x => x.Index == row.ModIndex);
            var stat = line?.Stats.FirstOrDefault(x => x.StatIndex == row.StatIndex);
            if (line?.ModId != row.ModId || stat is null || stat.StatId != row.StatId
                || stat.DefaultMin != row.BaseMin || stat.DefaultMax != row.BaseMax
                || row.BaseMin > row.BaseMax || row.Min > row.Max || row.Max == int.MaxValue)
                return false;

            if (label.LowerIsBetter)
            {
                if (row.BaseMin <= 0 || row.Min < 0 || row.Min > row.BaseMin || row.Max > row.BaseMax
                    || (row.Min == row.BaseMin && row.Max == row.BaseMax))
                    return false;
            }
            else
            {
                // Positive buffs and softening negative penalties on beneficial stats (e.g. -50..-30 -> -20..-10)
                if (row.Min < row.BaseMin || row.Max < row.BaseMax
                    || (row.Min == row.BaseMin && row.Max == row.BaseMax))
                    return false;
                if (row.BaseMin >= 0 && row.BaseMin == 0 && row.Min == 0)
                    return false;
            }

            var damage = AddedDamage.Match(row.StatId);
            if (damage.Success)
            {
                if (row.BaseMin <= 0 || row.Min <= row.BaseMin || row.Max <= row.BaseMax)
                    return false;
                bool isMin = damage.Groups[2].Value == "minimum";
                string suffix = row.StatId.EndsWith("_with_bow", StringComparison.Ordinal) ? "_with_bow" : "";
                string peerId = $"{damage.Groups[1].Value}_{(isMin ? "maximum" : "minimum")}_added_{damage.Groups[3].Value}_damage{suffix}";
                var peer = rows.FirstOrDefault(x => x.ModIndex == row.ModIndex && x.StatId == peerId);
                if (peer is null)
                    return false;
                if (isMin && (row.BaseMax > peer.BaseMin || row.Max > peer.Min))
                    return false;
            }
            ranges.Add(new UniqueModRangeOverride(row.ModIndex, row.StatIndex, row.Min, row.Max));
        }
        return ranges.Count > 0;
    }

    internal static bool TryDescribeAddedDamagePair(string minStatId, out (string Ru, string En) label)
    {
        var added = AddedDamage.Match(minStatId);
        if (!added.Success || added.Groups[2].Value != "minimum")
        {
            label = default;
            return false;
        }
        bool bow = minStatId.EndsWith("_with_bow", StringComparison.Ordinal);
        var (scopeRu, scopeEn) = added.Groups[1].Value switch
        {
            "local" => (" оружия", " to weapon"),
            "attack" => (bow ? " к атакам луком" : " к атакам", bow ? " to bow attacks" : " to attacks"),
            "spell" => (" к чарам", " to spells"),
            _ => (" к чарам и атакам", " to spells and attacks"),
        };
        var (elementRu, elementEn) = added.Groups[3].Value switch
        {
            "physical" => ("физический урон", "physical damage"),
            "fire" => ("урон от огня", "fire damage"),
            "cold" => ("урон от холода", "cold damage"),
            "lightning" => ("урон от молнии", "lightning damage"),
            _ => ("урон хаосом", "chaos damage"),
        };
        label = ($"Добавленный {elementRu}{scopeRu}", $"Added {elementEn}{scopeEn}");
        return true;
    }

    internal static string FormatStatRange(int min, int max, StatLabel label, bool ru)
    {
        string Fmt(int v)
        {
            if (label.Divisor <= 1) return v.ToString(CultureInfo.InvariantCulture);
            double d = (double)v / label.Divisor;
            return Math.Abs(d - Math.Round(d)) < 0.05
                ? ((int)Math.Round(d)).ToString(CultureInfo.InvariantCulture)
                : d.ToString("0.#", CultureInfo.InvariantCulture);
        }
        string body = min == max ? Fmt(min) : $"({Fmt(min)}–{Fmt(max)})";
        string pct = label.Percent ? "%" : "";
        string unit = ru ? label.UnitRu : label.UnitEn;
        return body + pct + unit;
    }

    // Strict allowlist of safe numeric stats + bilingual labels for Patch Notes.
    internal static bool TryDescribeStat(string stat, out StatLabel text)
    {
        var added = AddedDamage.Match(stat);
        if (added.Success)
        {
            bool bow = stat.EndsWith("_with_bow", StringComparison.Ordinal);
            var (scopeRu, scopeEn) = added.Groups[1].Value switch
            {
                "local" => (" оружия", " to weapon"),
                "attack" => (bow ? " к атакам луком" : " к атакам", bow ? " to bow attacks" : " to attacks"),
                "spell" => (" к чарам", " to spells"),
                _ => (" к чарам и атакам", " to spells and attacks"),
            };
            var (elementRu, elementEn) = added.Groups[3].Value switch
            {
                "physical" => ("физический урон", "physical damage"),
                "fire" => ("урон от огня", "fire damage"),
                "cold" => ("урон от холода", "cold damage"),
                "lightning" => ("урон от молнии", "lightning damage"),
                _ => ("урон хаосом", "chaos damage"),
            };
            bool min = added.Groups[2].Value == "minimum";
            text = new($"{(min ? "Мин." : "Макс.")} добавленный {elementRu}{scopeRu}",
                $"{(min ? "Minimum" : "Maximum")} added {elementEn}{scopeEn}", false);
            return true;
        }

        text = stat switch
        {
            // Local weapon & armour stats
            "local_physical_damage_+%" => new("Физический урон оружия", "Weapon physical damage", true),
            "local_attack_speed_+%" => new("Скорость атаки оружием", "Weapon attack speed", true),
            "local_critical_strike_chance_+%" => new("Шанс критического удара оружием", "Weapon critical strike chance", true),
            "local_accuracy_rating" => new("Меткость оружия", "Weapon accuracy", false),
            "local_energy_shield" or "local_energy_shield_+%" => new("Энергетический щит предмета", "Item energy shield", stat.EndsWith('%')),
            "local_evasion_rating_+%" or "local_base_evasion_rating" => new("Уклонение предмета", "Item evasion", stat.EndsWith('%')),
            "local_physical_damage_reduction_rating_+%" or "local_base_physical_damage_reduction_rating" => new("Броня предмета", "Item armour", stat.EndsWith('%')),
            "local_armour_and_energy_shield_+%" => new("Броня и энергетический щит предмета", "Item armour and energy shield", true),
            "local_armour_and_evasion_+%" => new("Броня и уклонение предмета", "Item armour and evasion", true),
            "local_evasion_and_energy_shield_+%" => new("Уклонение и энергетический щит предмета", "Item evasion and energy shield", true),
            "local_additional_block_chance_%" => new("Дополнительный шанс блокирования", "Additional block chance", true),

            // Flask stats (higher is better)
            "local_flask_duration_+%" or "flask_duration_+%" => new("Длительность действия флакона", "Flask duration", true),
            "local_flask_life_to_recover_+%" or "flask_life_to_recover_+%" => new("Здоровье, восстанавливаемое флаконом", "Life recovered by flask", true),
            "local_flask_mana_to_recover_+%" => new("Мана, восстанавливаемая флаконом", "Mana recovered by flask", true),
            "local_flask_amount_to_recover_+%" => new("Объём восстановления флакона", "Flask recovery amount", true),
            "local_flask_recovery_speed_+%" => new("Скорость восстановления флакона", "Flask recovery speed", true),
            "local_charges_added_+%" => new("Максимум зарядов флакона", "Flask maximum charges", true),
            "local_unique_flask_charges_gained_+%" or "local_unique_flask_charges_gained_+%_during_flask_effect" or "charges_gained_+%" => new("Получение зарядов флаконов", "Flask charges gained", true),
            "local_unique_flask_item_rarity_+%_while_healing" => new("Редкость предметов во время действия флакона", "Item rarity during flask effect", true),
            "local_unique_flask_resist_all_elements_%_during_flask_effect" => new("Сопротивление стихиям во время флакона", "All elemental resistances during flask effect", true),
            "local_unique_lions_roar_melee_physical_damage_+%_final_during_flask_effect" => new("Множитель физ. урона ближнего боя (флакон)", "More melee physical damage (flask)", true),
            "local_unique_flask_block_%_while_healing" => new("Шанс блокирования во время флакона", "Block chance during flask effect", true),
            "local_unique_flask_spell_block_%_while_healing" => new("Шанс блокирования чар во время флакона", "Spell block chance during flask effect", true),
            "local_unique_flask_critical_poison_dot_multiplier_+_during_flask_effect" => new("Множитель урона от яда критом (флакон)", "Poison DoT multiplier from crits (flask)", true),
            "local_unique_flask_elemental_penetration_%_of_highest_uncapped_resistance_type" => new("Пробивание стихий (макс. сопротивление)", "Elemental penetration (highest uncapped res)", true),
            "local_unique_flask_instantly_recovers_%_maximum_life" => new("Мгновенное восстановление здоровья", "Instant maximum life recovery", true),

            // Flask & Jewel drawbacks (LowerIsBetter = true)
            "local_charges_used_+%" or "flask_charges_used_+%" => new("Расход зарядов флакона", "Flask charges used", true, LowerIsBetter: true),
            "local_chaos_damage_taken_per_minute_during_flask_effect" => new("Урон хаосом по себе во время флакона", "Chaos damage taken during flask effect", false, Divisor: 60, UnitRu: "/с", UnitEn: "/s", LowerIsBetter: true),
            "local_unique_flask_chaos_damage_%_of_maximum_life_to_deal_per_minute_while_healing" => new("Урон хаосом по себе (% от макс. ХП)", "Chaos damage taken (% of max life)", true, Divisor: 60, UnitRu: "/с", UnitEn: "/s", LowerIsBetter: true),
            "local_unique_flask_elemental_damage_taken_+%_of_lowest_uncapped_resistance_type" => new("Стихийный урон по себе (мин. сопротивление)", "Elemental damage taken (lowest uncapped res)", true, LowerIsBetter: true),
            "local_unique_jewel_notable_passives_in_radius_instead_grant_minion_damage_taken_+%" => new("Урон, получаемый приспешниками", "Minion damage taken", true, LowerIsBetter: true),

            // Core defences, life, mana, attributes, resists, speed
            "base_maximum_life" or "maximum_life_+%" => new("Максимум здоровья", "Maximum life", stat.EndsWith('%')),
            "base_maximum_mana" or "maximum_mana_+%" => new("Максимум маны", "Maximum mana", stat.EndsWith('%')),
            "base_maximum_energy_shield" or "maximum_energy_shield_+%" => new("Максимум энергетического щита", "Maximum energy shield", stat.EndsWith('%')),
            "base_physical_damage_reduction_rating" => new("Броня", "Armour", false),
            "base_evasion_rating" => new("Уклонение", "Evasion", false),
            "base_movement_velocity_+%" => new("Скорость передвижения", "Movement speed", true),
            "base_fire_damage_resistance_%" => new("Сопротивление огню", "Fire resistance", true),
            "base_cold_damage_resistance_%" => new("Сопротивление холоду", "Cold resistance", true),
            "base_lightning_damage_resistance_%" => new("Сопротивление молнии", "Lightning resistance", true),
            "base_chaos_damage_resistance_%" => new("Сопротивление хаосу", "Chaos resistance", true),
            "base_resist_all_elements_%" => new("Сопротивление всем стихиям", "All elemental resistances", true),
            "additional_strength" => new("Сила", "Strength", false),
            "additional_dexterity" => new("Ловкость", "Dexterity", false),
            "additional_intelligence" => new("Интеллект", "Intelligence", false),
            "additional_all_attributes" => new("Все характеристики", "All attributes", false),
            "base_life_regeneration_rate_per_minute" => new("Восстановление здоровья", "Life regeneration", false, Divisor: 60, UnitRu: "/с", UnitEn: "/s"),
            "base_mana_regeneration_rate_per_minute" => new("Восстановление маны", "Mana regeneration", false, Divisor: 60, UnitRu: "/с", UnitEn: "/s"),
            "life_regeneration_rate_per_minute_%" => new("Регенерация здоровья (%)", "Life regeneration (%)", true, Divisor: 60, UnitRu: "/с", UnitEn: "/s"),
            "mana_regeneration_rate_+%" => new("Скорость восстановления маны", "Mana regeneration rate", true),
            "energy_shield_recharge_rate_+%" => new("Скорость перезарядки ЭЩ", "Energy shield recharge rate", true),
            "base_spell_block_%" => new("Шанс блокирования чар", "Spell block chance", true),
            "accuracy_rating" => new("Меткость", "Accuracy", false),

            // Global offence, speed, crit, ailments, utility
            "base_cast_speed_+%" => new("Скорость сотворения чар", "Cast speed", true),
            "attack_speed_+%" => new("Скорость атаки", "Attack speed", true),
            "critical_strike_chance_+%" => new("Шанс критического удара", "Critical strike chance", true),
            "spell_critical_strike_chance_+%" => new("Шанс крита чарами", "Spell critical strike chance", true),
            "base_critical_strike_multiplier_+" => new("Множитель критического удара", "Critical strike multiplier", true),
            "spell_damage_+%" => new("Урон от чар", "Spell damage", true),
            "minion_damage_+%" => new("Урон приспешников", "Minion damage", true),
            "minion_maximum_life_+%" => new("Максимум здоровья приспешников", "Minion maximum life", true),
            "minion_block_%" => new("Шанс блокирования приспешников", "Minion block chance", true),
            "elemental_damage_+%" => new("Урон от стихий", "Elemental damage", true),
            "elemental_damage_with_attack_skills_+%" => new("Урон от стихий умениями атак", "Elemental damage with attack skills", true),
            "fire_damage_+%" => new("Урон от огня", "Fire damage", true),
            "cold_damage_+%" => new("Урон от холода", "Cold damage", true),
            "lightning_damage_+%" => new("Урон от молнии", "Lightning damage", true),
            "chaos_damage_+%" => new("Урон хаосом", "Chaos damage", true),
            "projectile_damage_+%" => new("Урон от снарядов", "Projectile damage", true),
            "melee_damage_+%" => new("Урон в ближнем бою", "Melee damage", true),
            "physical_damage_+%" => new("Физический урон", "Physical damage", true),
            "trap_damage_+%" => new("Урон ловушек", "Trap damage", true),
            "totem_damage_+%" => new("Урон тотемов", "Totem damage", true),
            "base_skill_area_of_effect_+%" => new("Область действия умений", "Skill area of effect", true),
            "base_projectile_speed_+%" => new("Скорость снарядов", "Projectile speed", true),
            "base_item_found_rarity_+%" => new("Редкость выпадающих предметов", "Item rarity found", true),

            // Jewel & archetype-specific stats
            "trap_%_chance_to_trigger_twice" => new("Шанс срабатывания ловушки дважды", "Trap chance to trigger twice", true),
            "damage_+%_per_active_curse_on_self" => new("Урон за каждое проклятие на себе", "Damage per curse on you", true),
            "damage_+%_per_equipped_magic_item" => new("Урон за каждый волшебный предмет", "Damage per equipped magic item", true),
            "golem_skill_cooldown_recovery_+%" => new("Скорость перезарядки умений големов", "Golem skill cooldown recovery", true),
            "golem_cooldown_recovery_+%" => new("Перезарядка големов", "Golem cooldown recovery", true),
            "golem_damage_+%_per_active_golem_type" => new("Урон големов за тип голема", "Golem damage per active golem type", true),
            "golem_damage_+%_if_summoned_in_past_8_seconds" => new("Урон големов при недавнем призыве", "Golem damage if summoned recently", true),
            "damage_+%_if_golem_summoned_in_past_8_seconds" => new("Урон игрока при недавнем призыве голема", "Damage if golem summoned recently", true),
            "chance_to_gain_vaal_soul_on_kill_%" => new("Шанс получить душу Ваал при убийстве", "Chance to gain Vaal soul on kill", true),
            "vaal_skill_critical_strike_chance_+%" => new("Шанс крита умений Ваал", "Vaal skill critical strike chance", true),
            "skeleton_duration_+%" => new("Длительность скелетов", "Skeleton duration", true),
            "attack_speed_+%_while_ignited" => new("Скорость атаки при поджоге", "Attack speed while ignited", true),
            "cast_speed_+%_while_ignited" => new("Скорость чар при поджоге", "Cast speed while ignited", true),
            "movement_velocity_+%_while_ignited" => new("Скорость бега при поджоге", "Movement speed while ignited", true),
            "local_unique_jewel_notable_passives_in_radius_instead_grant_minion_movement_speed_+%" => new("Скорость передвижения приспешников (в радиусе)", "Minion movement speed (in radius)", true),
            "minion_attack_speed_+%" => new("Скорость атаки приспешников", "Minion attack speed", true),
            "minion_cast_speed_+%" => new("Скорость чар приспешников", "Minion cast speed", true),
            "cold_penetration_%_vs_chilled_enemies" => new("Пробивание холода по охлаждённым", "Cold penetration vs chilled enemies", true),
            "fire_dot_multiplier_+" => new("Множитель постепенного урона от огня", "Fire damage over time multiplier", true),
            "faster_poison_%" => new("Яд наносит урон быстрее", "Poisons deal damage faster", true),
            "lose_x_mana_when_you_use_skill" => new("Потеря маны при использовании умения", "Mana lost when using a skill", false, LowerIsBetter: true),
            "fire_and_lightning_damage_resistance_%" => new("Сопротивление огню и молнии", "Fire and lightning resistances", true),
            "burning_damage_+%_per_non_shocked_enemy_shocked_recently_up_to_120%" => new("Урон от горения за шокированного врага", "Burning damage per recently shocked enemy", true),
            "unique_facebreaker_unarmed_melee_physical_damage_+%_final" => new("Множитель физ. урона безоружными атаками", "More unarmed melee physical damage", true),
            "local_unique_flask_elemental_damage_%_to_add_as_chaos_while_healing" => new("Стихийный урон как доп. урон хаосом (флакон)", "Elemental damage gained as extra chaos (flask)", true),
            "local_unique_flask_physical_damage_%_to_add_as_chaos_while_healing" => new("Физический урон как доп. урон хаосом (флакон)", "Physical damage gained as extra chaos (flask)", true),
            "mana_regeneration_rate_per_minute_%" => new("Регенерация маны (%)", "Mana regeneration (%)", true, Divisor: 60, UnitRu: "/с", UnitEn: "/s"),
            _ => default,
        };
        return !string.IsNullOrEmpty(text.Ru);
    }
}
