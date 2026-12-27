using System.Globalization;
using System.Text.RegularExpressions;
using GameServer.Core;

namespace BalanceStudio;

/// <summary>
/// Unified bilingual (RU / EN) human-readable stat formatter, polarity classifier,
/// and gem stat autocomplete catalog shared by the Gem Editor and Patch Notes.
/// </summary>
public static class StatTextCatalog
{
    public sealed record StatSearchHit(
        string Key,
        string LabelRu,
        string LabelEn,
        string DescriptionEn,
        bool IsGemStat,
        string UnitHint);

    internal readonly record struct BilingualLabel(
        string Ru,
        string En,
        bool Percent = false,
        int Divisor = 1,
        string UnitRu = "",
        string UnitEn = "",
        bool LowerIsBetter = false,
        bool Signed = true);

    static readonly Regex PlaceholderCleanRx = new(@"\{(\d*)(?::[^}]*)?\}", RegexOptions.Compiled);
    static readonly Regex MultiSpaceRx = new(@"\s{2,}", RegexOptions.Compiled);
    static readonly Regex CyrillicRx = new(@"[\u0400-\u052F]", RegexOptions.Compiled);

    static readonly Dictionary<string, BilingualLabel> Curated = new(StringComparer.Ordinal)
    {
        // Trigger / CWDT / CoC / Support specific
        ["cast_on_damage_taken_threshold"] = new("Порог полученного урона (CWDT)", "Damage taken threshold (CWDT)", false, 1, "", "", LowerIsBetter: true, Signed: false),
        ["cast_when_damage_taken_trigger_threshold_+%"] = new("Порог срабатывания CWDT", "CWDT trigger threshold", true, 1, "", "", LowerIsBetter: true),
        ["cast_on_damage_taken_damage_+%_final"] = new("Множитель урона срабатывающих умений (CWDT)", "Triggered skill damage (More/Less, CWDT)", true),
        ["local_support_gem_max_skill_level_requirement_to_support"] = new("Макс. требуемый уровень поддерживаемых умений (инфо)", "Max supported skill level requirement (info)", false, 1, "", "", LowerIsBetter: false, Signed: false),
        ["cast_linked_spells_on_attack_crit_%"] = new("Шанс срабатывания чар при крите атакой (CoC)", "Chance to trigger spells on attack crit (CoC)", true, 1, "", "", false, false),
        ["cast_spell_on_linked_attack_crit"] = new("Срабатывание связанных чар при крите атакой", "Trigger linked spells on attack crit", false, 1, "", "", false, false),
        ["support_cast_on_crit_spell_damage_+%_final"] = new("Множитель урона срабатывающих чар (CoC)", "Triggered spell damage (More/Less, CoC)", true),
        ["support_cast_while_channelling_triggered_skill_damage_+%_final"] = new("Множитель урона чар при поддержании (CwC)", "Triggered skill damage while channelling (CwC)", true),
        ["cast_on_stunned_%"] = new("Шанс срабатывания при оглушении", "Chance to trigger when stunned", true, 1, "", "", false, false),
        ["cast_on_death_%"] = new("Шанс срабатывания при смерти", "Chance to trigger on death", true, 1, "", "", false, false),
        ["cast_on_death_damage_+%_final_while_dead"] = new("Множитель урона при срабатывании после смерти", "More damage when triggered on death", true),
        ["trigger_on_ward_break_%_chance"] = new("Шанс срабатывания при разрушении барьера", "Chance to trigger on Ward break", true, 1, "", "", false, false),
        ["cast_on_ward_break_damage_+%_final"] = new("Множитель урона чар от разрушения барьера", "Triggered spell damage on Ward break (More/Less)", true),
        ["support_cast_on_melee_kill_spell_damage_+%_final"] = new("Множитель урона чар при убийстве в ближнем бою", "Triggered spell damage on melee kill (More/Less)", true),
        ["cast_linked_spells_on_melee_kill_%"] = new("Шанс срабатывания чар при убийстве в ближнем бою", "Chance to trigger spells on melee kill", true, 1, "", "", false, false),

        // Cooldowns, Cast Time, Costs & Reservation
        ["base_cooldown_speed_+%"] = new("Скорость перезарядки", "Cooldown recovery rate", true),
        ["virtual_cooldown_speed_+%"] = new("Скорость перезарядки (итог)", "Cooldown recovery rate (total)", true),
        ["base_cooldown_speed_+%_final"] = new("Множитель скорости перезарядки", "More cooldown recovery rate", true),
        ["base_spell_cooldown_speed_+%"] = new("Скорость перезарядки чар", "Spell cooldown recovery rate", true),
        ["movement_skills_cooldown_speed_+%"] = new("Скорость перезарядки умений передвижения", "Movement skill cooldown recovery rate", true),
        ["warcry_cooldown_speed_+%"] = new("Скорость перезарядки боевых кличей", "Warcry cooldown recovery rate", true),
        ["base_cooldown_count"] = new("Заряды перезарядки", "Cooldown uses", false, 1, "", "", false, false),
        ["base_added_cooldown_count"] = new("Доп. заряды перезарядки", "Additional cooldown uses", false),
        ["virtual_total_cooldown_count"] = new("Всего зарядов перезарядки", "Total cooldown uses", false, 1, "", "", false, false),
        ["skill_ignores_cooldown"] = new("Игнорирование перезарядки", "Skill ignores cooldown", false, 1, "", "", false, false),
        ["base_mana_cost"] = new("Базовые затраты маны", "Base mana cost", false, 1, "", "", LowerIsBetter: true, Signed: false),
        ["mana_cost"] = new("Затраты маны", "Mana cost", false, 1, "", "", LowerIsBetter: true, Signed: false),
        ["base_mana_cost_-%"] = new("Снижение затрат маны", "Reduced mana cost of skills", true, 1, "", "", LowerIsBetter: false),
        ["mana_cost_+%"] = new("Затраты маны умений", "Skill mana cost", true, 1, "", "", LowerIsBetter: true),
        ["base_cost_+%"] = new("Затраты умений", "Skill resource cost", true, 1, "", "", LowerIsBetter: true),
        ["cost_+%_final"] = new("Множитель затрат умений", "More/Less skill cost", true, 1, "", "", LowerIsBetter: true),
        ["mana_cost_+%_final"] = new("Множитель затрат маны", "More/Less mana cost", true, 1, "", "", LowerIsBetter: true),
        ["skill_mana_cost_+"] = new("Плоские затраты маны", "Total mana cost", false, 1, "", "", LowerIsBetter: true),
        ["base_life_cost"] = new("Базовые затраты здоровья", "Base life cost", false, 1, "", "", LowerIsBetter: true, Signed: false),
        ["life_cost"] = new("Затраты здоровья", "Life cost", false, 1, "", "", LowerIsBetter: true, Signed: false),
        ["base_es_cost"] = new("Базовые затраты энергощита", "Base energy shield cost", false, 1, "", "", LowerIsBetter: true, Signed: false),
        ["es_cost"] = new("Затраты энергощита", "Energy shield cost", false, 1, "", "", LowerIsBetter: true, Signed: false),
        ["base_rage_cost"] = new("Затраты свирепости", "Rage cost", false, 1, "", "", LowerIsBetter: true, Signed: false),
        ["no_mana_cost"] = new("Без затрат маны", "Skills cost no mana", false, 1, "", "", false, false),
        ["base_skill_cost_efficiency_+%"] = new("Эффективность затрат умений", "Skill cost efficiency", true),
        ["base_mana_reservation_efficiency_+%"] = new("Эффективность резервации маны", "Mana reservation efficiency", true),
        ["mana_reservation_efficiency_+%"] = new("Эффективность резервации маны", "Mana reservation efficiency", true),
        ["base_reservation_efficiency_+%"] = new("Эффективность резервации", "Reservation efficiency", true),
        ["reservation_efficiency_+%"] = new("Эффективность резервации", "Reservation efficiency", true),
        ["base_life_reservation_efficiency_+%"] = new("Эффективность резервации здоровья", "Life reservation efficiency", true),
        ["base_spell_cast_time_ms"] = new("Базовое время сотворения", "Base cast time", false, 1, " мс", " ms", LowerIsBetter: true, Signed: false),
        ["virtual_base_spell_cast_time_ms"] = new("Время сотворения (база)", "Virtual base cast time", false, 1, " мс", " ms", LowerIsBetter: true, Signed: false),
        ["base_spell_cast_time_ms_override"] = new("Переопределение времени каста", "Base cast time override", false, 1, " мс", " ms", LowerIsBetter: true, Signed: false),
        ["hundred_times_casts_per_second"] = new("Сотворений в секунду", "Casts per second", false, 100, "/с", "/s", false, false),
        ["base_skill_is_instant"] = new("Мгновенное умение", "Skill is instant", false, 1, "", "", false, false),
        ["skill_is_instant"] = new("Мгновенное применение", "Skill is instant", false, 1, "", "", false, false),

        // Gem scaling, Projectiles, AoE, Duration, Charges, Skills
        ["active_skill_damage_+%_final"] = new("Множитель урона умения", "More skill damage", true),
        ["attack_and_cast_speed_+%"] = new("Скорость атаки и сотворения чар", "Attack and cast speed", true),
        ["attack_speed_+%"] = new("Скорость атаки", "Attack speed", true),
        ["base_cast_speed_+%"] = new("Скорость сотворения чар", "Cast speed", true),
        ["active_skill_base_area_of_effect_radius"] = new("Базовый радиус области действия", "Base area of effect radius", false, 10, " м", " m"),
        ["active_skill_base_radius_+"] = new("Доп. базовый радиус области действия", "Additional base area of effect radius", false, 10, " м", " m"),
        ["base_skill_area_of_effect_+%"] = new("Область действия умений", "Area of effect", true),
        ["skill_area_of_effect_+%"] = new("Область действия", "Area of effect", true),
        ["base_skill_effect_duration"] = new("Базовая длительность эффекта", "Base skill duration", false, 1000, " с", " s", false, false),
        ["skill_effect_duration_+%"] = new("Длительность эффектов умений", "Skill effect duration", true),
        ["number_of_additional_projectiles"] = new("Дополнительные снаряды", "Additional projectiles", false),
        ["base_number_of_projectiles"] = new("Базовое число снарядов", "Base number of projectiles", false, 1, "", "", false, false),
        ["number_of_chains"] = new("Количество цепей", "Number of chains", false),
        ["projectiles_fork"] = new("Разделение снарядов", "Projectiles fork", false, 1, "", "", false, false),
        ["number_of_additional_forks_base"] = new("Доп. разделения снарядов", "Additional projectile forks", false),
        ["projectile_base_number_of_targets_to_pierce"] = new("Пронзание целей снарядами", "Additional targets pierced", false),
        ["always_pierce"] = new("Снаряды пронзают все цели", "Projectiles pierce all targets", false, 1, "", "", false, false),
        ["base_number_of_additional_arrows"] = new("Дополнительные стрелы", "Additional arrows", false),
        ["number_of_additional_arrows"] = new("Дополнительные стрелы", "Additional arrows", false),
        ["number_of_additional_traps_allowed"] = new("Макс. количество ловушек", "Additional traps allowed", false),
        ["number_of_additional_remote_mines_allowed"] = new("Макс. количество мин", "Additional mines allowed", false),
        ["number_of_additional_totems_allowed"] = new("Макс. количество тотемов", "Additional totems allowed", false),
        ["base_number_of_zombies_allowed"] = new("Макс. количество зомби", "Maximum raised zombies", false),
        ["base_number_of_skeletons_allowed"] = new("Макс. количество скелетов", "Maximum summoned skeletons", false),
        ["base_number_of_spectres_allowed"] = new("Макс. количество спектров", "Maximum raised spectres", false),
        ["base_number_of_golems_allowed"] = new("Макс. количество големов", "Maximum summoned golems", false),
        ["number_of_additional_curses_allowed"] = new("Дополнительные проклятия на враге", "Additional curses on enemies", false),
        ["supported_active_skill_gem_level_+"] = new("Уровень поддерживаемых камней умений", "Level of supported skill gems", false),
        ["supported_active_skill_gem_quality_%"] = new("Качество поддерживаемых камней умений", "Quality of supported skill gems", true),
        ["aura_effect_+%"] = new("Эффект аур", "Effect of auras", true),
        ["non_curse_aura_effect_+%"] = new("Эффект не-проклинающих аур", "Effect of non-curse auras", true),
        ["curse_effect_+%"] = new("Эффект проклятий", "Effect of curses", true),
        ["golem_buff_effect_+%"] = new("Эффект баффа голема", "Golem buff effect", true),
        ["local_gem_experience_gain_+%"] = new("Опыт, получаемый камнем", "Gem experience gain", true),
        ["base_spell_repeat_count"] = new("Доп. повторения чар", "Additional spell repeats", false),
        ["base_melee_attack_repeat_count"] = new("Доп. повторения атак ближнего боя", "Additional melee attack repeats", false),
        ["number_of_additional_strikes"] = new("Доп. цели удара", "Additional strike targets", false),

        // Crit, Damage, Penetration, Ailments, Support More Damage
        ["additional_base_critical_strike_chance"] = new("Базовый шанс критического удара", "Added base critical strike chance", true, 100),
        ["attack_additional_critical_strike_chance_permyriad"] = new("Базовый шанс крита атак", "Added base attack critical chance", true, 100),
        ["spell_additional_critical_strike_chance_permyriad"] = new("Базовый шанс крита чар", "Added base spell critical chance", true, 100),
        ["base_critical_strike_multiplier_+"] = new("Множитель критического удара", "Critical strike multiplier", true),
        ["critical_strike_multiplier_+"] = new("Множитель критического удара", "Critical strike multiplier", true),
        ["spell_critical_strike_multiplier_+"] = new("Множитель крита чар", "Spell critical strike multiplier", true),
        ["melee_critical_strike_multiplier_+"] = new("Множитель крита в ближнем бою", "Melee critical strike multiplier", true),
        ["damage_+%"] = new("Урон", "Damage", true),
        ["attack_damage_+%"] = new("Урон от атак", "Attack damage", true),
        ["area_damage_+%"] = new("Урон по области", "Area damage", true),
        ["damage_over_time_+%"] = new("Постепенный урон", "Damage over time", true),
        ["dot_multiplier_+"] = new("Множитель постепенного урона", "Damage over time multiplier", true),
        ["chaos_dot_multiplier_+"] = new("Множитель постепенного урона хаосом", "Chaos damage over time multiplier", true),
        ["cold_dot_multiplier_+"] = new("Множитель постепенного урона от холода", "Cold damage over time multiplier", true),
        ["physical_dot_multiplier_+"] = new("Множитель постепенного физ. урона", "Physical damage over time multiplier", true),
        ["base_reduce_enemy_fire_resistance_%"] = new("Пробивание сопротивления огню", "Fire penetration", true),
        ["base_reduce_enemy_cold_resistance_%"] = new("Пробивание сопротивления холоду", "Cold penetration", true),
        ["base_reduce_enemy_lightning_resistance_%"] = new("Пробивание сопротивления молнии", "Lightning penetration", true),
        ["base_reduce_enemy_chaos_resistance_%"] = new("Пробивание сопротивления хаосу", "Chaos penetration", true),
        ["reduce_enemy_elemental_resistance_%"] = new("Пробивание стихийных сопротивлений", "Elemental penetration", true),
        ["base_chance_to_ignite_%"] = new("Шанс поджога", "Chance to ignite", true),
        ["base_chance_to_freeze_%"] = new("Шанс заморозки", "Chance to freeze", true),
        ["base_chance_to_shock_%"] = new("Шанс шока", "Chance to shock", true),
        ["base_chance_to_poison_on_hit_%"] = new("Шанс отравления при ударе", "Chance to poison on hit", true),
        ["bleed_on_hit_with_attacks_%"] = new("Шанс кровотечения при ударе атакой", "Chance to bleed on attack hit", true),
        ["attacks_impale_on_hit_%_chance"] = new("Шанс прокола при ударе атакой", "Chance to impale on hit", true),
        ["impale_effect_+%"] = new("Эффект прокола", "Impale effect", true),
        ["shock_effect_+%"] = new("Эффект шока", "Shock effect", true),
        ["chill_effect_+%"] = new("Эффект охлаждения", "Chill effect", true),
        ["non_damaging_ailment_effect_+%"] = new("Эффект не наносящих урон состояний", "Effect of non-damaging ailments", true),

        // Common Support More/Less Damage Stats
        ["support_melee_physical_damage_+%_final"] = new("Множитель физ. урона ближнего боя (поддержка)", "More melee physical damage (support)", true),
        ["support_weapon_elemental_damage_+%_final"] = new("Множитель стихийного урона атак (поддержка)", "More elemental attack damage (support)", true),
        ["support_attack_skills_elemental_damage_+%_final"] = new("Множитель стихийного урона атак (поддержка)", "More elemental attack damage (support)", true),
        ["support_area_concentrate_area_damage_+%_final"] = new("Множитель урона по области (поддержка)", "More area damage (support)", true),
        ["support_multiple_projectile_damage_+%_final"] = new("Множитель урона снарядами (GMP)", "Projectile damage (More/Less, GMP)", true),
        ["support_lesser_multiple_projectile_damage_+%_final"] = new("Множитель урона снарядами (LMP)", "Projectile damage (More/Less, LMP)", true),
        ["support_chain_hit_damage_+%_final"] = new("Множитель урона ударов (Chain)", "Hit damage (More/Less, Chain)", true),
        ["support_echo_damage_+%_final"] = new("Множитель урона (Spell Echo)", "Spell damage (More/Less, Spell Echo)", true),
        ["support_multiple_attack_damage_+%_final"] = new("Множитель урона атак (Multistrike)", "Attack damage (More/Less, Multistrike)", true),
        ["support_controlled_destruction_spell_damage_+%_final"] = new("Множитель урона чар (Controlled Destruction)", "More spell damage (Controlled Destruction)", true),
        ["support_void_manipulation_chaos_damage_+%_final"] = new("Множитель урона хаосом (Void Manipulation)", "More chaos damage (Void Manipulation)", true),
        ["support_brutality_physical_damage_+%_final"] = new("Множитель физ. урона (Brutality)", "More physical damage (Brutality)", true),
        ["support_efficacy_spell_damage_+%_final"] = new("Множитель урона чар (Efficacy)", "More spell damage (Efficacy)", true),
        ["support_slower_projectiles_damage_+%_final"] = new("Множитель урона снарядами (Slower Projectiles)", "More projectile damage (Slower Projectiles)", true),
        ["support_pierce_projectile_damage_+%_final"] = new("Множитель урона снарядами (Pierce)", "More projectile damage (Pierce)", true),
        ["support_spell_cascade_damage_+%_final"] = new("Множитель урона (Spell Cascade)", "Damage (More/Less, Spell Cascade)", true),
        ["support_vicious_projectiles_physical_damage_+%_final"] = new("Множитель физ. урона снарядами", "More physical projectile damage (support)", true),
        ["support_vicious_projectiles_chaos_damage_+%_final"] = new("Множитель урона хаосом снарядами", "More chaos projectile damage (support)", true),
        ["support_gem_elemental_damage_+%_final"] = new("Множитель стихийного урона (поддержка)", "More elemental damage (support)", true),
        ["support_cruelty_hit_damage_+%_final"] = new("Множитель урона ударов (Cruelty)", "More hit damage (Cruelty)", true),
        ["support_pulverise_melee_area_damage_+%_final"] = new("Множитель урона ближнего боя по области", "More melee area damage (Pulverise)", true),
        ["support_fortify_melee_damage_+%_final"] = new("Множитель урона ближнего боя (Fortify)", "More melee damage (Fortify)", true),
        ["support_trap_and_mine_damage_+%_final"] = new("Множитель урона ловушек и мин", "More trap and mine damage (support)", true),
        ["support_minion_damage_+%_final"] = new("Множитель урона приспешников", "More minion damage (support)", true),
        ["support_spellslinger_damage_+%_final"] = new("Множитель урона (Spellslinger)", "More damage (Spellslinger)", true),

        // Passive Tree & Ascendancy core stats
        ["base_strength"] = new("Сила", "Strength", false),
        ["base_dexterity"] = new("Ловкость", "Dexterity", false),
        ["base_intelligence"] = new("Интеллект", "Intelligence", false),
        ["base_strength_and_dexterity"] = new("Сила и ловкость", "Strength and Dexterity", false),
        ["base_strength_and_intelligence"] = new("Сила и интеллект", "Strength and Intelligence", false),
        ["base_dexterity_and_intelligence"] = new("Ловкость и интеллект", "Dexterity and Intelligence", false),
        ["maximum_life_+%"] = new("Максимум здоровья", "Maximum life", true),
        ["maximum_mana_+%"] = new("Максимум маны", "Maximum mana", true),
        ["maximum_energy_shield_+%"] = new("Максимум энергетического щита", "Maximum energy shield", true),
        ["physical_damage_reduction_rating_+%"] = new("Броня", "Armour", true),
        ["evasion_rating_+%"] = new("Уклонение", "Evasion rating", true),
        ["armour_and_evasion_+%"] = new("Броня и уклонение", "Armour and evasion", true),
        ["armour_and_energy_shield_+%"] = new("Броня и энергетический щит", "Armour and energy shield", true),
        ["evasion_and_energy_shield_+%"] = new("Уклонение и энергетический щит", "Evasion and energy shield", true),
        ["base_spell_suppression_chance_%"] = new("Шанс подавления урона от чар", "Spell suppression chance", true),
        ["base_maximum_fire_damage_resistance_%"] = new("Макс. сопротивление огню", "Maximum fire resistance", true),
        ["base_maximum_cold_damage_resistance_%"] = new("Макс. сопротивление холоду", "Maximum cold resistance", true),
        ["base_maximum_lightning_damage_resistance_%"] = new("Макс. сопротивление молнии", "Maximum lightning resistance", true),
        ["base_maximum_chaos_damage_resistance_%"] = new("Макс. сопротивление хаосу", "Maximum chaos resistance", true),
        ["base_maximum_all_elemental_resistances_%"] = new("Макс. сопротивление всем стихиям", "Maximum all elemental resistances", true),
        ["additional_block_%"] = new("Шанс блокирования атак", "Attack block chance", true),
        ["additional_block_%_with_shields"] = new("Шанс блокирования со щитом", "Block chance with shields", true),
        ["additional_block_%_while_dual_wielding"] = new("Шанс блокирования парным оружием", "Block chance while dual wielding", true),
        ["base_maximum_block_%"] = new("Макс. шанс блокирования", "Maximum block chance", true),
        ["max_power_charges"] = new("Максимум зарядов энергии", "Maximum Power Charges", false),
        ["max_frenzy_charges"] = new("Максимум зарядов ярости", "Maximum Frenzy Charges", false),
        ["max_endurance_charges"] = new("Максимум зарядов выносливости", "Maximum Endurance Charges", false),
        ["base_life_leech_from_attack_damage_permyriad"] = new("Похищение здоровья от атак", "Attack damage leeched as life", true, 100),
        ["base_mana_leech_from_attack_damage_permyriad"] = new("Похищение маны от атак", "Attack damage leeched as mana", true, 100),
        ["base_life_leech_from_spell_damage_permyriad"] = new("Похищение здоровья от чар", "Spell damage leeched as life", true, 100),
        ["life_recoup_from_hits_%"] = new("Возмещение здоровья от ударов", "Damage taken recouped as life", true),
        ["mana_recoup_from_hits_%"] = new("Возмещение маны от ударов", "Damage taken recouped as mana", true),
        ["physical_damage_taken_as_fire_%"] = new("Физ. урон принимается как огонь", "Physical damage taken as fire", true),
        ["physical_damage_taken_as_cold_%"] = new("Физ. урон принимается как холод", "Physical damage taken as cold", true),
        ["physical_damage_taken_as_lightning_%"] = new("Физ. урон принимается как молния", "Physical damage taken as lightning", true),
        ["physical_damage_taken_as_chaos_%"] = new("Физ. урон принимается как хаос", "Physical damage taken as chaos", true),
        ["base_additional_physical_damage_reduction_%"] = new("Доп. снижение физ. урона", "Additional physical damage reduction", true),
        ["gladiator_more_damage_per_second_against_unique_enemies_+%_final"] = new("Нарастающий множитель урона против уников (в сек.)", "More damage per second against unique enemies", true),
        ["gladiator_more_damage_per_second_against_unique_enemies_max_+%_final"] = new("Макс. множитель урона против уников", "Maximum more damage against unique enemies", true),
        ["base_attack_speed_+%_per_frenzy_charge"] = new("Скорость атаки за заряд ярости", "Attack speed per Frenzy Charge", true),
        ["base_cast_speed_+%_per_frenzy_charge"] = new("Скорость чар за заряд ярости", "Cast speed per Frenzy Charge", true),
        ["damage_+%_per_power_charge"] = new("Урон за заряд энергии", "Damage per Power Charge", true),
        ["critical_strike_chance_+%_per_power_charge"] = new("Шанс крита за заряд энергии", "Critical strike chance per Power Charge", true),
    };

    static readonly Lazy<CatalogData> Data = new(LoadCatalog);

    sealed class CatalogData
    {
        public required Dictionary<string, StatDescriptions.Description> Descriptions { get; init; }
        public required Dictionary<string, string> CleanTemplates { get; init; }
        public required HashSet<string> GemStats { get; init; }
        public required List<StatSearchHit> SearchEntries { get; init; }
    }

    static CatalogData LoadCatalog()
    {
        var descriptions = new Dictionary<string, StatDescriptions.Description>(StringComparer.Ordinal);
        string[] tables =
        [
            "stat_descriptions",
            "passive_skill_stat_descriptions",
            "passive_skill_aura_stat_descriptions",
            "atlas_stat_descriptions",
            "skill_stat_descriptions",
            "gem_stat_descriptions",
            "active_skill_gem_stat_descriptions",
        ];

        foreach (string table in tables)
        {
            var rows = ClientTables.TableOrNull(table);
            if (rows is null || rows.Count == 0) continue;
            var parsed = StatDescriptions.Parse(rows
                .Select(r => r.TextOrNull("block"))
                .Where(b => !string.IsNullOrEmpty(b))
                .SelectMany(b => b!.Split('\n').Select(line => line.TrimEnd('\r'))));
            foreach (var d in parsed.All)
            {
                if (d.Stats.Count != 1) continue;
                string statId = d.Stats[0];
                if (!descriptions.ContainsKey(statId))
                    descriptions[statId] = d;
            }
            foreach (var d in parsed.All)
            {
                if (d.Stats.Count <= 1) continue;
                foreach (string statId in d.Stats)
                    if (!descriptions.ContainsKey(statId))
                        descriptions[statId] = d;
            }
        }

        var cleanTemplates = new Dictionary<string, string>(descriptions.Count, StringComparer.Ordinal);
        foreach (var (statId, d) in descriptions)
        {
            string? raw = d.Variants.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v.Text))?.Text;
            if (string.IsNullOrWhiteSpace(raw)) continue;
            cleanTemplates[statId] = CleanTemplateText(raw);
        }

        // Collect every stat actually used on skill/support gems and quality tables
        var gemStats = new HashSet<string>(StringComparer.Ordinal);
        var statNames = Program.Stats?.Names;
        void AddStatRow(int rowIdx)
        {
            if (statNames is null || rowIdx < 0 || rowIdx >= statNames.Count) return;
            string s = statNames[rowIdx];
            if (!string.IsNullOrEmpty(s)) gemStats.Add(s);
        }

        if (ClientTables.TableOrNull("GrantedEffectStatSets") is { } statSets)
        {
            foreach (var r in statSets)
            {
                foreach (int s in r.Ints("ImplicitStats")) AddStatRow(s);
                foreach (int s in r.Ints("ConstantStats")) AddStatRow(s);
            }
        }
        if (ClientTables.TableOrNull("GrantedEffectStatSetsPerLevel") is { } gesspl)
        {
            foreach (var r in gesspl)
            {
                foreach (int s in r.Ints("FloatStats")) AddStatRow(s);
                foreach (int s in r.Ints("AdditionalStats")) AddStatRow(s);
            }
        }
        if (ClientTables.TableOrNull("GrantedEffectQualityStats") is { } qualTable)
        {
            foreach (var r in qualTable)
                foreach (int s in r.Ints("StatsKeys")) AddStatRow(s);
        }
        foreach (string k in Curated.Keys) gemStats.Add(k);

        var searchEntries = new List<StatSearchHit>(4096);
        if (statNames is not null)
        {
            for (int i = 0; i < statNames.Count; i++)
            {
                string key = statNames[i];
                if (string.IsNullOrWhiteSpace(key)) continue;
                bool isGem = gemStats.Contains(key);
                bool hasDesc = cleanTemplates.ContainsKey(key);
                bool isCurated = Curated.ContainsKey(key) || UniqueBalancePresets.TryDescribeStat(key, out _);
                if (!isGem && !hasDesc && !isCurated) continue;
                if (!isCurated && IsJunkStatKey(key)) continue;

                string labelEn = BuildLabelCore(key, ru: false, cleanTemplates);
                string labelRu = BuildLabelCore(key, ru: true, cleanTemplates);
                string descEn = cleanTemplates.GetValueOrDefault(key, "");
                string unit = UnitHintFor(key);
                searchEntries.Add(new(key, labelRu, labelEn, descEn, isGem, unit));
            }
        }

        return new CatalogData
        {
            Descriptions = descriptions,
            CleanTemplates = cleanTemplates,
            GemStats = gemStats,
            SearchEntries = searchEntries,
        };
    }

    static bool IsJunkStatKey(string key) =>
        key.StartsWith("dummy_", StringComparison.Ordinal)
        || key.StartsWith("old_do_not_use", StringComparison.Ordinal)
        || key.StartsWith("monster_", StringComparison.Ordinal)
        || key.StartsWith("npc_", StringComparison.Ordinal)
        || key.StartsWith("debug_", StringComparison.Ordinal)
        || key.StartsWith("display_only_", StringComparison.Ordinal)
        || key.StartsWith("local_display_", StringComparison.Ordinal)
        || key.Contains("_dnt_", StringComparison.Ordinal)
        || key.EndsWith("_hidden", StringComparison.Ordinal);

    static string CleanTemplateText(string raw)
    {
        string text = raw.Replace("\\n", " / ").Replace('\n', ' ');
        text = PlaceholderCleanRx.Replace(text, "#");
        text = MultiSpaceRx.Replace(text, " ").Trim();
        return text;
    }

    static string UnitHintFor(string key)
    {
        if (TryGetCurated(key, out var c))
        {
            if (c.Percent) return "%";
            if (!string.IsNullOrEmpty(c.UnitEn)) return c.UnitEn.Trim();
            return "";
        }
        if (key.EndsWith("_+%_final", StringComparison.Ordinal)) return "% more";
        if (key.EndsWith("_+%", StringComparison.Ordinal) || key.EndsWith("_-%", StringComparison.Ordinal) || key.EndsWith("_%", StringComparison.Ordinal)) return "%";
        if (key.EndsWith("_ms", StringComparison.Ordinal)) return "ms";
        if (key.Contains("permyriad", StringComparison.Ordinal)) return "0.01%";
        return "";
    }

    internal static bool TryGetCurated(string statId, out BilingualLabel label)
    {
        if (Curated.TryGetValue(statId, out label))
            return true;
        if (UniqueBalancePresets.TryDescribeStat(statId, out var u))
        {
            label = new(u.Ru, u.En, u.Percent, u.Divisor, u.UnitRu, u.UnitEn, u.LowerIsBetter);
            return true;
        }
        label = default;
        return false;
    }

    /// <summary>Returns a human-readable label for a stat ID (never raw snake_case, 0 Cyrillic when ru=false).</summary>
    public static string Label(string statId, bool ru)
    {
        if (string.IsNullOrWhiteSpace(statId)) return ru ? "Характеристика" : "Stat";
        return BuildLabelCore(statId.Trim(), ru, Data.Value.CleanTemplates);
    }

    static string BuildLabelCore(string statId, bool ru, Dictionary<string, string> templates)
    {
        if (TryGetCurated(statId, out var curated))
        {
            string chosen = ru ? curated.Ru : curated.En;
            return ru ? chosen : StripCyrillic(chosen, statId);
        }

        if (ru && TryPatternRu(statId) is { Length: > 0 } ruPattern)
            return ruPattern;

        if (templates.TryGetValue(statId, out string? tmpl) && !string.IsNullOrWhiteSpace(tmpl))
        {
            string cleaned = tmpl.Replace("+#%", "").Replace("#%", "").Replace("+#", "").Replace("#", "").Trim();
            cleaned = MultiSpaceRx.Replace(cleaned, " ").Trim(' ', ':', '-', '·');
            if (cleaned.Length >= 3)
            {
                string titled = char.ToUpperInvariant(cleaned[0]) + cleaned[1..];
                return ru ? titled : StripCyrillic(titled, statId);
            }
        }

        string humanized = HumanizeKey(statId);
        return ru ? humanized : StripCyrillic(humanized, statId);
    }

    static string? TryPatternRu(string id)
    {
        if (id.StartsWith("spell_minimum_base_", StringComparison.Ordinal) && id.EndsWith("_damage", StringComparison.Ordinal))
            return "Мин. базовый урон чар (" + ElementRu(id["spell_minimum_base_".Length..^"_damage".Length]) + ")";
        if (id.StartsWith("spell_maximum_base_", StringComparison.Ordinal) && id.EndsWith("_damage", StringComparison.Ordinal))
            return "Макс. базовый урон чар (" + ElementRu(id["spell_maximum_base_".Length..^"_damage".Length]) + ")";
        if (id.StartsWith("minimum_base_", StringComparison.Ordinal) && id.EndsWith("_damage", StringComparison.Ordinal))
            return "Мин. базовый урон (" + ElementRu(id["minimum_base_".Length..^"_damage".Length]) + ")";
        if (id.StartsWith("maximum_base_", StringComparison.Ordinal) && id.EndsWith("_damage", StringComparison.Ordinal))
            return "Макс. базовый урон (" + ElementRu(id["maximum_base_".Length..^"_damage".Length]) + ")";
        if (id.StartsWith("support_", StringComparison.Ordinal) && id.EndsWith("_damage_+%_final", StringComparison.Ordinal))
        {
            string mid = HumanizeKey(id["support_".Length..^"_damage_+%_final".Length]);
            return $"Множитель урона поддержки ({mid})";
        }
        if (id.StartsWith("number_of_additional_", StringComparison.Ordinal))
        {
            string rest = HumanizeKey(id["number_of_additional_".Length..]);
            return $"Дополнительные: {rest}";
        }
        if (id.EndsWith("_cooldown_speed_+%", StringComparison.Ordinal))
        {
            string rest = HumanizeKey(id[..^"_cooldown_speed_+%".Length]);
            return $"Скорость перезарядки ({rest})";
        }
        if (id.EndsWith("_damage_resistance_%", StringComparison.Ordinal))
        {
            string rest = ElementRu(id[..^"_damage_resistance_%".Length]);
            return $"Сопротивление ({rest})";
        }
        if (id.EndsWith("_damage_+%", StringComparison.Ordinal) && !id.Contains("_taken_"))
        {
            string rest = HumanizeKey(id[..^"_damage_+%".Length]);
            return $"Урон ({rest})";
        }
        return null;
    }

    static string ElementRu(string slug) => slug switch
    {
        "physical" => "физ.",
        "fire" => "огонь",
        "cold" => "холод",
        "lightning" => "молния",
        "chaos" => "хаос",
        "elemental" => "стихии",
        _ => HumanizeKey(slug),
    };

    public static string HumanizeKey(string statId)
    {
        if (string.IsNullOrWhiteSpace(statId)) return "Stat";
        string s = statId.Trim();
        bool isMore = s.EndsWith("_+%_final", StringComparison.Ordinal);
        bool isPct = s.EndsWith("_+%", StringComparison.Ordinal) || s.EndsWith("_-%", StringComparison.Ordinal) || s.EndsWith("_%", StringComparison.Ordinal);
        if (isMore) s = s[..^9];
        else if (s.EndsWith("_+%", StringComparison.Ordinal) || s.EndsWith("_-%", StringComparison.Ordinal)) s = s[..^3];
        else if (s.EndsWith("_%", StringComparison.Ordinal)) s = s[..^2];
        else if (s.EndsWith("_+", StringComparison.Ordinal)) s = s[..^2];

        s = s.Replace("_+%_final", " (more)").Replace("_+%", " (%)").Replace("_-%", " (reduced %)").Replace("_%", " (%)");
        s = s.Replace('_', ' ');
        s = MultiSpaceRx.Replace(s, " ").Trim();
        if (s.Length == 0) return statId;
        s = char.ToUpperInvariant(s[0]) + s[1..];
        if (isMore && !s.Contains("more", StringComparison.OrdinalIgnoreCase)) s += " (More)";
        else if (isPct && !s.Contains('%')) s += " (%)";
        return s;
    }

    static string StripCyrillic(string text, string fallbackId) =>
        CyrillicRx.IsMatch(text) ? HumanizeKey(fallbackId) : text;

    /// <summary>Formats just the numeric value for a stat (e.g. "+15%", "250 ms", "+1.50%", "3").</summary>
    public static string FormatValue(string statId, int value, bool ru)
    {
        if (TryGetCurated(statId, out var c))
        {
            string body = FormatDivided(value, c.Divisor, c.Signed);
            string pct = c.Percent ? "%" : "";
            string unit = ru ? c.UnitRu : c.UnitEn;
            return body + pct + unit;
        }
        if (statId.EndsWith("_ms", StringComparison.Ordinal))
            return value.ToString(CultureInfo.InvariantCulture) + (ru ? " мс" : " ms");
        if (statId.Contains("permyriad", StringComparison.Ordinal))
            return FormatDivided(value, 100, signed: true) + "%";
        if (statId.EndsWith("_+%_final", StringComparison.Ordinal) || statId.EndsWith("_+%", StringComparison.Ordinal) || statId.EndsWith("_-%", StringComparison.Ordinal))
            return (value >= 0 ? "+" : "") + value.ToString(CultureInfo.InvariantCulture) + "%";
        if (statId.EndsWith("_%", StringComparison.Ordinal))
            return value.ToString(CultureInfo.InvariantCulture) + "%";
        if (statId.EndsWith("_+", StringComparison.Ordinal))
            return (value >= 0 ? "+" : "") + value.ToString(CultureInfo.InvariantCulture);
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Formats a fractional stat value (used for per-1% gem quality bonuses like "+0.5%" or "+0.05 m").</summary>
    public static string FormatDoubleValue(string statId, double value, bool ru)
    {
        if (!double.IsFinite(value)) value = 0;
        if (TryGetCurated(statId, out var c))
        {
            double scaled = c.Divisor > 1 ? value / c.Divisor : value;
            string sign = c.Signed && scaled > 0 ? "+" : "";
            string num = Math.Abs(scaled - Math.Round(scaled)) < 0.0005
                ? ((long)Math.Round(scaled)).ToString(CultureInfo.InvariantCulture)
                : scaled.ToString("0.###", CultureInfo.InvariantCulture);
            string pct = c.Percent ? "%" : "";
            string unit = ru ? c.UnitRu : c.UnitEn;
            return sign + num + pct + unit;
        }
        string fmt = Math.Abs(value - Math.Round(value)) < 0.0005
            ? ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture)
            : value.ToString("0.###", CultureInfo.InvariantCulture);
        if (statId.EndsWith("_ms", StringComparison.Ordinal))
            return fmt + (ru ? " мс" : " ms");
        if (statId.Contains("permyriad", StringComparison.Ordinal))
        {
            double d = value / 100.0;
            string s = d > 0 ? "+" : "";
            return s + (Math.Abs(d - Math.Round(d)) < 0.0005
                ? ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture)
                : d.ToString("0.###", CultureInfo.InvariantCulture)) + "%";
        }
        if (statId.EndsWith("_+%_final", StringComparison.Ordinal) || statId.EndsWith("_+%", StringComparison.Ordinal) || statId.EndsWith("_-%", StringComparison.Ordinal))
            return (value > 0 ? "+" : "") + fmt + "%";
        if (statId.EndsWith("_%", StringComparison.Ordinal))
            return fmt + "%";
        if (statId.EndsWith("_+", StringComparison.Ordinal))
            return (value > 0 ? "+" : "") + fmt;
        return fmt;
    }

    /// <summary>Returns formatting metadata for client-side live quality preview formatting.</summary>
    public static (bool Percent, int Divisor, string UnitRu, string UnitEn, bool Signed) ValueFormatMeta(string statId)
    {
        if (TryGetCurated(statId, out var c))
            return (c.Percent, c.Divisor, c.UnitRu, c.UnitEn, c.Signed);
        if (statId.EndsWith("_ms", StringComparison.Ordinal))
            return (false, 1, " мс", " ms", false);
        if (statId.Contains("permyriad", StringComparison.Ordinal))
            return (true, 100, "", "", true);
        if (statId.EndsWith("_+%_final", StringComparison.Ordinal) || statId.EndsWith("_+%", StringComparison.Ordinal) || statId.EndsWith("_-%", StringComparison.Ordinal))
            return (true, 1, "", "", true);
        if (statId.EndsWith("_%", StringComparison.Ordinal))
            return (true, 1, "", "", false);
        if (statId.EndsWith("_+", StringComparison.Ordinal))
            return (false, 1, "", "", true);
        return (false, 1, "", "", false);
    }

    /// <summary>Identifies system/internal gem stats whose removal can break skill execution or client UI.</summary>
    public static bool IsProtectedSystemStat(string statId)
    {
        if (string.IsNullOrWhiteSpace(statId)) return false;
        string s = statId.Trim();
        return s.StartsWith("virtual_", StringComparison.Ordinal)
            || s.StartsWith("display_", StringComparison.Ordinal)
            || s.StartsWith("skill_is_", StringComparison.Ordinal)
            || s.StartsWith("base_skill_is_", StringComparison.Ordinal)
            || s is "base_spell_cast_time_ms"
                or "base_spell_cast_time_ms_override"
                or "hundred_times_casts_per_second"
                or "casting_spell"
                or "base_aura"
                or "aura"
                or "is_aura"
                or "curse"
                or "is_curse"
                or "base_cooldown_count";
    }

    /// <summary>Formats a full readable stat line (e.g. "+15% к максимуму энергощита" / "+15% to maximum Energy Shield").</summary>
    public static string FormatStatLine(string statId, int value, bool ru)
    {
        if (TryGetCurated(statId, out _))
            return $"{Label(statId, ru)}: {FormatValue(statId, value, ru)}";

        if (!ru && Data.Value.Descriptions.TryGetValue(statId, out var desc) && desc.Stats.Count == 1)
        {
            var rendered = StatDescriptionFormatter.RenderDescription(desc, new() { [statId] = (value, value) });
            if (!string.IsNullOrWhiteSpace(rendered) && !rendered.Contains('_'))
                return StripCyrillic(rendered, statId);
        }

        return $"{Label(statId, ru)}: {FormatValue(statId, value, ru)}";
    }

    public static string? RenderDescriptionEn(string statId, int value)
    {
        if (Data.Value.Descriptions.TryGetValue(statId, out var desc) && desc.Stats.Count == 1)
        {
            var rendered = StatDescriptionFormatter.RenderDescription(desc, new() { [statId] = (value, value) });
            if (!string.IsNullOrWhiteSpace(rendered))
                return StripCyrillic(rendered, statId);
        }
        return null;
    }

    static string FormatDivided(int value, int divisor, bool signed)
    {
        string sign = signed && value > 0 ? "+" : "";
        if (divisor <= 1) return sign + value.ToString(CultureInfo.InvariantCulture);
        double d = (double)value / divisor;
        string num = Math.Abs(d - Math.Round(d)) < 0.005
            ? ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture)
            : d.ToString("0.##", CultureInfo.InvariantCulture);
        return sign + num;
    }

    /// <summary>Determines whether lower numeric values are better for this stat.</summary>
    public static bool IsLowerIsBetter(string statId)
    {
        if (string.IsNullOrWhiteSpace(statId)) return false;
        if (TryGetCurated(statId, out var c)) return c.LowerIsBetter;
        if (statId.Contains("_cost_-%", StringComparison.Ordinal)
            || statId.Contains("cost_efficiency", StringComparison.Ordinal)
            || statId.Contains("cost_reduction", StringComparison.Ordinal)
            || statId.Contains("reservation_efficiency", StringComparison.Ordinal))
            return false;
        if (statId.Contains("mana_cost", StringComparison.Ordinal)
            || statId.Contains("life_cost", StringComparison.Ordinal)
            || statId.Contains("es_cost", StringComparison.Ordinal)
            || statId.Contains("rage_cost", StringComparison.Ordinal)
            || statId.EndsWith("_cost_+%", StringComparison.Ordinal)
            || statId.EndsWith("_cast_time_ms", StringComparison.Ordinal)
            || statId.Contains("cooldown_ms", StringComparison.Ordinal)
            || statId.Contains("trigger_threshold", StringComparison.Ordinal)
            || statId.Contains("damage_taken_threshold", StringComparison.Ordinal)
            || statId.Contains("_delay_", StringComparison.Ordinal))
            return true;
        return UniqueBalancePresets.IsLowerIsBetter(statId);
    }

    /// <summary>Classifies a stat addition, removal, or value change into buff / nerf / new / neutral.</summary>
    public static string ClassifyStatDelta(string statId, int? before, int? after)
    {
        if (before == after) return "neutral";
        if (IsNeutralFlagStat(statId))
            return before is null ? "new" : "neutral";

        bool lowerIsBetter = IsLowerIsBetter(statId);

        if (before is null && after is int added)
        {
            if (added == 0) return "neutral";
            if (statId.StartsWith("cannot_", StringComparison.Ordinal) || statId.Contains("_cannot_", StringComparison.Ordinal))
                return "nerf";
            if (statId is "no_mana_cost" or "skill_is_instant" or "base_skill_is_instant" or "skill_ignores_cooldown" or "always_pierce" or "projectiles_fork")
                return "buff";
            return (added > 0) != lowerIsBetter ? "buff" : "nerf";
        }

        if (after is null && before is int removed)
        {
            if (removed == 0) return "neutral";
            if (statId.StartsWith("cannot_", StringComparison.Ordinal) || statId.Contains("_cannot_", StringComparison.Ordinal))
                return "buff";
            return (removed > 0) != lowerIsBetter ? "nerf" : "buff";
        }

        int b = before!.Value;
        int a = after!.Value;
        return (a > b) != lowerIsBetter ? "buff" : "nerf";
    }

    static bool IsNeutralFlagStat(string statId) =>
        statId is "casting_spell" or "skill_is_nova_skill" or "skill_is_brand_skill" or "skill_is_minion_skill"
            or "local_support_gem_max_skill_level_requirement_to_support";

    /// <summary>Formats a compact delta pill text (e.g. "+15%", "+2", "-50 ms").</summary>
    public static string FormatDelta(string statId, int before, int after, bool ru)
    {
        long diff = (long)after - before;
        if (diff == 0) return "";
        if (TryGetCurated(statId, out var c))
        {
            double d = c.Divisor > 1 ? (double)diff / c.Divisor : diff;
            string sign = d > 0 ? "+" : "";
            string num = Math.Abs(d - Math.Round(d)) < 0.005
                ? ((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture)
                : d.ToString("0.##", CultureInfo.InvariantCulture);
            return sign + num + (c.Percent ? "%" : "") + (ru ? c.UnitRu : c.UnitEn);
        }
        string s = diff > 0 ? "+" + diff.ToString(CultureInfo.InvariantCulture) : diff.ToString(CultureInfo.InvariantCulture);
        if (statId.EndsWith("_ms", StringComparison.Ordinal)) return s + (ru ? " мс" : " ms");
        if (statId.Contains('%')) return s + "%";
        return s;
    }

    /// <summary>Fast autocomplete search over gem-relevant and described stats in RU, EN, and raw keys.</summary>
    public static List<StatSearchHit> SearchGemStats(string? query, bool ru, int limit = 30)
    {
        int cap = Math.Clamp(limit, 1, 100);
        string q = (query ?? "").Trim();
        var entries = Data.Value.SearchEntries;

        if (q.Length == 0)
        {
            // Popular starter suggestions when the input is focused without typing yet
            string[] popular =
            [
                "number_of_additional_projectiles",
                "base_cooldown_speed_+%",
                "base_mana_cost_-%",
                "additional_base_critical_strike_chance",
                "base_critical_strike_multiplier_+",
                "base_skill_area_of_effect_+%",
                "number_of_chains",
                "skill_effect_duration_+%",
                "base_spell_repeat_count",
                "base_melee_attack_repeat_count",
                "base_added_cooldown_count",
                "cast_on_damage_taken_threshold",
                "cast_on_damage_taken_damage_+%_final",
                "support_cast_on_crit_spell_damage_+%_final",
                "base_mana_reservation_efficiency_+%",
            ];
            var byKey = entries.ToDictionary(e => e.Key, StringComparer.Ordinal);
            var starters = new List<StatSearchHit>(cap);
            foreach (string k in popular)
                if (byKey.TryGetValue(k, out var hit))
                    starters.Add(hit);
            return starters.Take(cap).ToList();
        }

        var tokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var scored = new List<(int Score, StatSearchHit Hit)>(64);

        foreach (var hit in entries)
        {
            int score = ScoreHit(hit, q, tokens, ru);
            if (score > 0)
                scored.Add((score, hit));
        }

        return scored
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Hit.Key.Length)
            .ThenBy(x => x.Hit.Key, StringComparer.Ordinal)
            .Take(cap)
            .Select(x => x.Hit)
            .ToList();
    }

    static int ScoreHit(StatSearchHit hit, string q, string[] tokens, bool ru)
    {
        if (hit.Key.Equals(q, StringComparison.OrdinalIgnoreCase)) return 1200;

        string primaryLabel = ru ? hit.LabelRu : hit.LabelEn;
        string secondaryLabel = ru ? hit.LabelEn : hit.LabelRu;

        if (primaryLabel.Equals(q, StringComparison.OrdinalIgnoreCase)
            || secondaryLabel.Equals(q, StringComparison.OrdinalIgnoreCase))
            return 1100;

        // Use the best single-field match score so auto-humanized keys that echo the raw key
        // do not outrank curated human-readable labels by double-counting the same prefix.
        int matchScore = 0;
        if (hit.Key.StartsWith(q, StringComparison.OrdinalIgnoreCase))
            matchScore = Math.Max(matchScore, 500);
        else if (hit.Key.Contains(q, StringComparison.OrdinalIgnoreCase))
            matchScore = Math.Max(matchScore, 320);

        if (primaryLabel.StartsWith(q, StringComparison.OrdinalIgnoreCase))
            matchScore = Math.Max(matchScore, 500);
        else if (primaryLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
            matchScore = Math.Max(matchScore, 320);

        if (secondaryLabel.StartsWith(q, StringComparison.OrdinalIgnoreCase))
            matchScore = Math.Max(matchScore, 440);
        else if (secondaryLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
            matchScore = Math.Max(matchScore, 260);

        if (hit.DescriptionEn.Length > 0 && hit.DescriptionEn.Contains(q, StringComparison.OrdinalIgnoreCase))
            matchScore = Math.Max(matchScore, 220);

        if (matchScore == 0 && tokens.Length > 1)
        {
            bool allMatch = true;
            foreach (string tok in tokens)
            {
                if (!hit.Key.Contains(tok, StringComparison.OrdinalIgnoreCase)
                    && !hit.LabelRu.Contains(tok, StringComparison.OrdinalIgnoreCase)
                    && !hit.LabelEn.Contains(tok, StringComparison.OrdinalIgnoreCase)
                    && !hit.DescriptionEn.Contains(tok, StringComparison.OrdinalIgnoreCase))
                {
                    allMatch = false;
                    break;
                }
            }
            if (allMatch) matchScore = 200;
        }

        if (matchScore == 0) return 0;
        int score = matchScore;
        if (hit.IsGemStat) score += 120;
        if (Curated.ContainsKey(hit.Key)) score += 220;
        return score;
    }

    /// <summary>Known core caveats for specific gem stats (shown in UI tooltip/notice).</summary>
    public static (string Ru, string En)? StatCaveat(string effectId, string statId)
    {
        if (statId == "local_support_gem_max_skill_level_requirement_to_support")
        {
            return (
                "Ограничение ядра: лимит уровня поддерживаемых умений CWDT проверяется напрямую через PlayerLevelReq (GemSupports.Resolve) без публичного хука; правка этого ключа на лимит уровня не влияет.",
                "Core limit: CWDT max supported skill level is checked directly via PlayerLevelReq (GemSupports.Resolve) with no public hook; editing this key does not change the level cap.");
        }
        if (statId is "base_spell_cast_time_ms" or "base_spell_cast_time_ms_override")
        {
            return (
                "Ограничение ядра: значение 0 мс не делает заклинание мгновенным (при <= 0 ядро откатывается к базовым таблицам игры и читает признак мгновенности из типов умения). Для ускорения каста используйте поле «Время каста (мс)» (от 50 мс) или «Скорость».",
                "Core limit: 0 ms cannot make a non-instant spell instant (core falls back to game tables on <= 0 and reads instant eligibility from skill types). Use Cast Time (ms) (min 50 ms) or Speed instead.");
        }
        if (statId is "base_skill_is_instant" or "skill_is_instant")
        {
            return (
                "Ограничение ядра: мгновенное применение умения проверяется ядром напрямую по базовым таблицам игры без публичного хука.",
                "Core limit: instant cast eligibility is checked by the core directly from game tables with no public hook.");
        }
        if (statId == "local_gem_experience_gain_+%")
        {
            return (
                "Ограничение ядра: бонус опыта от качества (local_gem_experience_gain_+%) читается ядром напрямую из базовых таблиц игры без публичного хука; изменение качества этого стата не меняет начисляемый опыт камня.",
                "Core limit: quality XP bonus (local_gem_experience_gain_+%) is read by the core directly from game tables with no public hook; editing this quality stat does not change actual gem XP gain.");
        }
        return null;
    }
}
