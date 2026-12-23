using System.Globalization;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record IdolBaseInfo(
    string BaseId,
    string Name,
    int Width,
    int Height,
    int DropLevel,
    string SizeTag);

public sealed record IdolModStatInfo(
    int StatIndex,
    string StatId,
    int DefaultMin,
    int DefaultMax,
    bool IsBinary);

public sealed record IdolModEntry(
    string ModId,
    ushort Hash,
    string ModName,
    int GenerationType, // 1 = prefix, 2 = suffix, 3 = implicit
    int Level,
    string Side, // "prefix" | "suffix" | "implicit"
    IReadOnlyList<string> SizeTags, // ["1x1", "1x2/2x1", "1x3/3x1", "2x2"]
    string DefaultDescription,
    string SearchBlob,
    IReadOnlyList<IdolModStatInfo> Stats);

public sealed class IdolCatalogBridge
{
    public const int IdolModDomain = 37;

    static readonly (string Tag, string Label)[] SizeTagMap =
    [
        ("atlas_relic_small", "1x1"),
        ("atlas_relic_medium", "1x2/2x1"),
        ("atlas_relic_large", "1x3/3x1"),
        ("atlas_relic_very_large", "2x2"),
    ];

    readonly StatDescriptionFormatter _formatter;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly List<IdolBaseInfo> _bases = [];
    readonly List<IdolModEntry> _mods = [];
    readonly Dictionary<string, IdolModEntry> _byId = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<ushort, IdolModEntry> _byHash = [];
    readonly List<UniqueDescriptor> _uniqueIdols = [];

    public IdolCatalogBridge(StatDescriptionFormatter formatter, UniqueCatalogBridge uniqueCatalog)
    {
        _formatter = formatter;
        _uniqueCatalog = uniqueCatalog;
        BuildCatalog();
    }

    public IReadOnlyList<IdolBaseInfo> Bases => _bases;
    public IReadOnlyList<IdolModEntry> Mods => _mods;
    public IReadOnlyList<UniqueDescriptor> UniqueIdols => _uniqueIdols;

    public IdolModEntry? ById(string modId) => _byId.TryGetValue(modId, out var e) ? e : null;
    public IdolModEntry? ByHash(ushort hash) => _byHash.TryGetValue(hash, out var e) ? e : null;

    public static bool IsIdolBaseId(string? baseId) =>
        !string.IsNullOrEmpty(baseId)
        && baseId.Contains("AtlasRelic", StringComparison.OrdinalIgnoreCase)
        && !baseId.EndsWith("Gamble", StringComparison.OrdinalIgnoreCase);

    public static bool IsIdolItem(Item item)
    {
        var bt = Program.Items.ByHash(item.TypeHash);
        return bt is not null && (string.Equals(bt.Class, "AtlasRelic", StringComparison.OrdinalIgnoreCase) || IsIdolBaseId(bt.Id));
    }

    public static (int Width, int Height) DimensionsOf(Item item)
    {
        var bt = Program.Items.ByHash(item.TypeHash);
        if (bt is null) return (1, 1);
        return (Math.Max(1, (int)bt.Width), Math.Max(1, (int)bt.Height));
    }

    public static int ScaleStatValue(int baseValue, double scale)
    {
        if (baseValue == 0) return 0;
        int scaled = (int)Math.Round(baseValue * scale, MidpointRounding.AwayFromZero);
        if (baseValue > 0 && scale > 0 && scaled <= 0) scaled = 1;
        if (baseValue < 0 && scale > 0 && scaled >= 0) scaled = -1;
        return scaled;
    }

    public static (int Min, int Max) ComputeEffectiveRange(IdolModEntry entry, int statIndex, IdolBalanceConfig cfg)
    {
        if (statIndex < 0 || statIndex >= entry.Stats.Count) return (0, 0);
        var st = entry.Stats[statIndex];

        if (cfg.ModsById is not null
            && cfg.ModsById.TryGetValue(entry.ModId, out var ov)
            && ov.Ranges is { Count: > 0 })
        {
            foreach (var r in ov.Ranges)
            {
                if (r.Stat == statIndex)
                    return (Math.Min(r.Min, r.Max), Math.Max(r.Min, r.Max));
            }
        }

        if (Math.Abs(cfg.GlobalRollScalePct - 100.0) < 1e-6)
            return (st.DefaultMin, st.DefaultMax);

        if (st.IsBinary || (st.DefaultMin == 0 && st.DefaultMax == 0))
            return (st.DefaultMin, st.DefaultMax);

        double scale = cfg.GlobalRollScalePct / 100.0;
        int sMin = ScaleStatValue(st.DefaultMin, scale);
        int sMax = ScaleStatValue(st.DefaultMax, scale);
        return (Math.Min(sMin, sMax), Math.Max(sMin, sMax));
    }

    public string FormatEffectiveDescription(IdolModEntry entry, IdolBalanceConfig cfg)
    {
        var mod = Program.Items.Mods.ById(entry.ModId);
        if (mod is null) return entry.DefaultDescription;
        var ranges = new List<(int Min, int Max)>(entry.Stats.Count);
        for (int i = 0; i < entry.Stats.Count; i++)
            ranges.Add(ComputeEffectiveRange(entry, i, cfg));
        return _formatter.FormatMod(mod, ranges);
    }

    public static IReadOnlyList<string> FormatUniqueLines(UniqueDescriptor unique, bool ru)
    {
        var lines = new List<string>();
        void AppendModLine(UniqueModLine modLine)
        {
            if (modLine.Stats.Count == 0)
            {
                if (!string.IsNullOrWhiteSpace(modLine.Description))
                    lines.Add(modLine.Description.Trim());
                return;
            }

            foreach (var st in modLine.Stats)
            {
                if (string.Equals(st.StatId, "dummy_stat_display_nothing", StringComparison.Ordinal))
                    continue;
                string rendered = FormatUniqueStat(st.StatId, st.DefaultMin, st.DefaultMax, ru);
                if (!string.IsNullOrWhiteSpace(rendered))
                    lines.Add(rendered);
            }
        }

        foreach (var imp in unique.StockImplicits) AppendModLine(imp);
        foreach (var exp in unique.StockExplicits) AppendModLine(exp);

        if (lines.Count == 0 && !string.IsNullOrWhiteSpace(unique.BaseName))
            lines.Add(unique.BaseName);
        return lines;
    }

    public static string FormatStatLabel(string statId, bool ru)
    {
        if (string.IsNullOrWhiteSpace(statId)) return ru ? "Характеристика" : "Stat";
        if (UniqueIdolStatTemplates.TryGetValue(statId, out var t))
        {
            string raw = (ru ? t.Ru : t.En).Replace("{0}%", "").Replace("{0}", "").Trim(' ', ':', '-', '·');
            if (raw.Length >= 3) return raw;
        }
        return StatTextCatalog.Label(statId, ru);
    }

    static string FormatUniqueStat(string statId, int min, int max, bool ru)
    {
        int lo = Math.Min(min, max);
        int hi = Math.Max(min, max);
        if (UniqueIdolStatTemplates.TryGetValue(statId, out var tmpl))
        {
            string pattern = ru ? tmpl.Ru : tmpl.En;
            if (!pattern.Contains("{0}", StringComparison.Ordinal))
                return pattern;
            string numStr;
            if (tmpl.Abs)
            {
                int alo = Math.Min(Math.Abs(lo), Math.Abs(hi));
                int ahi = Math.Max(Math.Abs(lo), Math.Abs(hi));
                numStr = alo == ahi
                    ? alo.ToString(CultureInfo.InvariantCulture)
                    : $"({alo}–{ahi})";
            }
            else if (tmpl.Signed)
            {
                numStr = lo == hi
                    ? (lo > 0 ? "+" : "") + lo.ToString(CultureInfo.InvariantCulture)
                    : (lo >= 0 ? "+" : "") + $"({lo}–{hi})";
            }
            else
            {
                numStr = lo == hi
                    ? lo.ToString(CultureInfo.InvariantCulture)
                    : $"({lo}–{hi})";
            }
            return pattern.Replace("{0}", numStr, StringComparison.Ordinal);
        }

        string label = StatTextCatalog.Label(statId, ru);
        if (lo == 1 && hi == 1) return label;
        string r = lo == hi ? lo.ToString(CultureInfo.InvariantCulture) : $"({lo}–{hi})";
        return $"{label}: {r}";
    }

    readonly record struct UniqueStatTemplate(string Ru, string En, bool Abs = false, bool Signed = false);

    // Covers all 99 stats used across the 41 Legacy of Phrecia Unique Idols (Domain 37).
    static readonly Dictionary<string, UniqueStatTemplate> UniqueIdolStatTemplates = new(StringComparer.Ordinal)
    {
        ["atlas_keystone_arbitrary_tenets"] = new("Алтарные эффекты и награды случайным образом усиливаются или ослабляются", "Altar effects and rewards are randomly amplified or diminished"),
        ["atlas_keystone_corruption_roulette"] = new("Случайные осквернения и модификации свойств при выпадении предметов", "Corrupted map drops undergo random roulette modifications"),
        ["atlas_keystone_crop_rotation"] = new("Вращение урожая: грядки в Жатве начинают с 1-го тира, при сборе повышают тир других", "Crop Rotation: Harvest plots start at Tier 1 and upgrade other plots when harvested"),
        ["atlas_keystone_disfavoured_maps"] = new("Нелюбимые карты имеют пониженный шанс выпадения и заменяются другими", "Disfavoured maps have drastically lowered drop weight"),
        ["atlas_keystone_eldritch_gaze"] = new("Взгляд Древних: алтари дают более сильные плюсы и более опасные штрафы", "Eldritch Gaze: Altars grant stronger upsides with harsher downsides"),
        ["atlas_keystone_fortune_favours_the_brave_doubled"] = new("«Удача благоволит смелым» применяет 2 случайных модификатора машины карт", "Fortune Favours the Brave applies 2 random Map Device crafting options"),
        ["atlas_keystone_maven_spawns_extra_map_bosses_while_witnessing_chance_%"] = new("{0}% шанс призвать доп. боссов карты под наблюдением Мейвен", "{0}% chance for Maven to summon additional Map Bosses while witnessing"),
        ["atlas_keystone_speaker_of_the_dead"] = new("Глас Мёртвых: истязаемые духи могут вселяться в игрока вместо монстров", "Speaker of the Dead: Tormented Spirits can possess players instead of monsters"),
        ["atlas_keystone_timeless_conflict"] = new("Непрерывный конфликт: разломы Легиона остаются открытыми дольше", "Timeless Conflict: Legion encounters last significantly longer"),
        ["atlas_keystone_unending_nightmare"] = new("Бесконечный кошмар: туман Делириума на карте не рассеивается", "Unending Nightmare: Delirium fog in maps never dissipates"),
        ["atlas_keystone_unending_nightmare_hard_mode"] = new("Бесконечный кошмар (жёсткий режим): туман Делириума не рассеивается", "Unending Nightmare (Ruthless): Delirium fog in maps never dissipates"),
        ["atlas_keystone_wrath_of_the_cosmos"] = new("Гнев Космоса: алтари Пылающего Экзарха дают усиленные плюсы и доп. опасность", "Wrath of the Cosmos: Searing Exarch altars grant extra upsides and danger"),
        ["corruption_roulette_has_additional_mods"] = new("Рулетка осквернения добавляет дополнительные свойства", "Corruption Roulette adds additional modifiers"),
        ["favoured_map_drop_chance_+%_final_from_atlas_keystone"] = new("{0}% больше/меньше шанс выпадения избранных карт", "{0}% more/less chance for favoured maps to drop", Signed: true),
        ["map_affliction_additional_reward_on_map_complete"] = new("+{0} доп. награда Делириума за завершение карты", "+{0} additional Delirium reward on map completion"),
        ["map_affliction_reward_progress_on_kill_+%"] = new("{0}% к прогрессу наград Делириума за убийства", "{0}% increased Delirium reward progress on kill", Signed: true),
        ["map_betrayal_additional_upgrade"] = new("+{0} доп. ранг при казни членов Синдиката", "+{0} additional rank when executing Syndicate members"),
        ["map_betrayal_intelligence_+%"] = new("{0}% к получению разведданных Синдиката", "{0}% increased Syndicate intelligence gained", Signed: true),
        ["map_betrayal_leaders_drop_additional_veiled_rare_of_their_type"] = new("Лидеры Синдиката роняют доп. завуалированный редкий предмет своего типа", "Syndicate leaders drop an additional veiled rare item of their type"),
        ["map_beyond_bosses_cannot_spawn"] = new("Боссы Потустороннего (Beyond) не могут появляться", "Beyond Bosses cannot spawn"),
        ["map_beyond_portal_search_radius_+%_final"] = new("{0}% меньше радиус объединения порталов Потустороннего", "{0}% less Beyond portal merge radius", Abs: true),
        ["map_blight_monsters_damage_taken_from_player_sources_+%_final"] = new("Монстры Скверны получают на {0}% меньше урона от игрока", "Blight monsters take {0}% less damage from player sources", Abs: true),
        ["map_blight_tower_damage_+%_final_from_atlas_passive"] = new("Башни Скверны наносят на {0}% больше урона", "Blight towers deal {0}% more damage"),
        ["map_boss_chance_to_drop_vaal_item_instead_of_adjacent_map_%"] = new("{0}% шанс выпадения предмета Ваал вместо соседней карты с босса", "{0}% chance for map boss to drop a Vaal item instead of an adjacent map"),
        ["map_bosses_have_azmeri_dust_if_fewer_than_x_monsters_remain"] = new("Боссы карты получают пыль Азмери, если осталось меньше {0} монстров", "Map bosses gain Azmeri dust if fewer than {0} monsters remain"),
        ["map_disable_abyss_from_chance"] = new("Бездна (Abyss) не появляется в картах", "Abyss encounters cannot appear in maps"),
        ["map_disable_abyss_scarab_drops"] = new("Скарабеи Бездны не выпадают", "Abyss Scarabs cannot drop"),
        ["map_disable_blight_from_chance"] = new("Скверна (Blight) не появляется в картах", "Blight encounters cannot appear in maps"),
        ["map_disable_blight_scarab_drops"] = new("Скарабеи Скверны не выпадают", "Blight Scarabs cannot drop"),
        ["map_disable_breach_from_chance"] = new("Разлом (Breach) не появляется в картах", "Breach encounters cannot appear in maps"),
        ["map_disable_breach_scarab_drops"] = new("Скарабеи Разлома не выпадают", "Breach Scarabs cannot drop"),
        ["map_disable_delirium_from_chance"] = new("Делириум (Delirium) не появляется в картах", "Delirium mirrors cannot appear in maps"),
        ["map_disable_delirium_scarab_drops"] = new("Скарабеи Делириума не выпадают", "Delirium Scarabs cannot drop"),
        ["map_disable_expedition_from_chance"] = new("Экспедиция (Expedition) не появляется в картах", "Expedition encounters cannot appear in maps"),
        ["map_disable_expedition_scarab_drops"] = new("Скарабеи Экспедиции не выпадают", "Expedition Scarabs cannot drop"),
        ["map_disable_harvest_from_chance"] = new("Жатва (Harvest) не появляется в картах", "Harvest encounters cannot appear in maps"),
        ["map_disable_harvest_scarab_drops"] = new("Скарабеи Жатвы не выпадают", "Harvest Scarabs cannot drop"),
        ["map_disable_heist_coin_contract_blueprint_drops"] = new("Жестоны, контракты и чертежи Кражи не выпадают", "Heist coins, contracts, and blueprints cannot drop"),
        ["map_disable_heist_from_chance"] = new("Тайники Кражи (Heist) не появляются в картах", "Heist caches cannot appear in maps"),
        ["map_disable_legion_from_chance"] = new("Легион (Legion) не появляется в картах", "Legion encounters cannot appear in maps"),
        ["map_disable_legion_scarab_drops"] = new("Скарабеи Легиона не выпадают", "Legion Scarabs cannot drop"),
        ["map_disable_ritual_from_chance"] = new("Ритуал (Ritual) не появляется в картах", "Ritual altars cannot appear in maps"),
        ["map_disable_ritual_scarab_drops"] = new("Скарабеи Ритуала не выпадают", "Ritual Scarabs cannot drop"),
        ["map_disable_ultimatum_from_chance"] = new("Ультиматум (Ultimatum) не появляется в картах", "Ultimatum encounters cannot appear in maps"),
        ["map_disable_ultimatum_scarab_drops"] = new("Скарабеи Ультиматума не выпадают", "Ultimatum Scarabs cannot drop"),
        ["map_essence_X_mods_inherited_by_map_boss"] = new("Босс карты наследует {0} свойство сущности", "Map boss inherits {0} Essence modifier"),
        ["map_expedition_explosion_radius_+%"] = new("+{0}% к радиусу взрывов Экспедиции", "{0}% increased Expedition explosive radius"),
        ["map_expedition_maximum_placement_distance_+%"] = new("+{0}% к макс. дистанции размещения взрывчатки", "{0}% increased Expedition explosive placement range"),
        ["map_expedition_monster_spawn_additional_missing_life_%"] = new("Монстры Экспедиции появляются с недостающими {0}% здоровья", "Expedition monsters spawn with {0}% missing Life"),
        ["map_expedition_only_one_explosive"] = new("В Экспедиции доступна только одна большая взрывчатка", "Expedition encounters only allow one giant explosive"),
        ["map_harvest_monsters_grant_random_crops_instead"] = new("Монстры Жатвы дают случайный урожай жизненной силы", "Harvest monsters grant random crops of lifeforce instead"),
        ["map_item_drop_quantity_instead_applies_to_map_item_drop_rarity_at_3_times_value"] = new("Бонус количества предметов идёт в редкость предметов в 3-кратном размере", "Increased item quantity applies to item rarity at 3× value instead"),
        ["map_legion_army_additional_war_chest"] = new("+{0} доп. военный сундук в армиях Легиона", "+{0} additional War Hoard in Legion armies"),
        ["map_legion_chests_contains_an_additional_reward"] = new("Сундуки Легиона содержат доп. награду", "Legion chests contain an additional reward"),
        ["map_legion_duration_+%"] = new("{0}% к длительности стазиса Легиона", "{0}% increased Legion encounter duration", Signed: true),
        ["map_maps_drop_with_special_implicit_chance_permillage_per_different_favoured_map"] = new("Шанс особого имплисита на выпадающих картах за каждую разную избранную карту", "Chance for dropped maps to have a special implicit per different favoured map"),
        ["map_monster_damage_+%_final_from_deadly_atlas"] = new("Монстры наносят на {0}% больше урона", "Monsters deal {0}% more damage"),
        ["map_monster_damage_+%_final_from_vital_atlas"] = new("Монстры наносят на {0}% меньше урона", "Monsters deal {0}% less damage", Abs: true),
        ["map_monster_life_+%_final_from_deadly_atlas"] = new("У монстров на {0}% меньше здоровья", "Monsters have {0}% less Life", Abs: true),
        ["map_monster_life_+%_final_from_vital_atlas"] = new("У монстров на {0}% больше здоровья", "Monsters have {0}% more Life"),
        ["map_pack_size_+%"] = new("{0}% к размеру групп монстров в картах", "{0}% increased map pack size", Signed: true),
        ["map_portal_limit"] = new("Лимит порталов на карту: {0}", "Map portal limit: {0}"),
        ["map_possessed_monster_equipment_drops_converted_to_dust_%_chance"] = new("{0}% шанс превратить экипировку одержимых монстров в пыль", "{0}% chance for possessed monsters' equipment drops to convert to Dust"),
        ["map_primary_league_content_additional_chance_%"] = new("+{0}% к шансу появления других основных лиг-механик", "+{0}% additional chance for other primary league mechanics"),
        ["map_primordial_altar_extra_downside"] = new("Алтарные эффекты Древних добавляют доп. штраф", "Eldritch altars grant an additional downside"),
        ["map_primordial_altar_upside_effect_+%"] = new("+{0}% к эффекту положительных бонусов алтарей Древних", "{0}% increased effect of Eldritch altar upsides"),
        ["map_ritual_cannot_reroll_rewards"] = new("Нельзя перебрасывать награды Ритуала", "Ritual rewards cannot be rerolled"),
        ["map_ritual_tribute_+%_final_from_atlas_keystone"] = new("+{0}% больше/меньше дани Ритуала", "{0}% more/less Ritual Tribute gained", Signed: true),
        ["map_scarab_effect_+%_per_empty_device_slot"] = new("+{0}% к эффекту скарабеев за каждый пустой слот машины карт", "{0}% increased Scarab effect per empty Map Device slot"),
        ["map_searing_exarch_altar_downside_effect_+%"] = new("+{0}% к эффекту штрафов алтарей Пылающего Экзарха", "{0}% increased effect of Searing Exarch altar downsides"),
        ["map_searing_exarch_alter_extra_upside"] = new("Алтари Пылающего Экзарха дают дополнительный бонус", "Searing Exarch altars grant an additional upside"),
        ["map_sulphite_grants_random_ore_%_of_sulphite"] = new("Сульфит дополнительно даёт случайную руду ({0}% от количества)", "Sulphite grants random Ore equal to {0}% of its amount"),
        ["map_sulphite_grants_random_ore_instead"] = new("Сульфит даёт случайную руду вместо сульфита", "Sulphite grants random Ore instead"),
        ["map_ultimatum_always_ruin_monsters"] = new("В Ультиматуме появляются монстры Руин (Ruin)", "Ultimatum encounters spawn Ruin monsters"),
        ["map_ultimatum_encounter_radius_+%_per_round"] = new("{0}% к радиусу арены Ультиматума за каждый раунд", "{0}% increased Ultimatum encounter radius per round", Signed: true),
        ["map_ultimatum_lasts_13_rounds"] = new("Ультиматум длится до 13 раундов", "Ultimatum encounters last up to 13 rounds"),
        ["map_ultimatum_modifiers_are_chosen_for_you"] = new("Модификаторы Ультиматума выбираются автоматически", "Ultimatum modifiers are chosen for you"),
        ["map_ultimatum_modifiers_start_1_tier_higher"] = new("Модификаторы Ультиматума начинаются на 1 тир выше", "Ultimatum modifiers start 1 tier higher"),
        ["map_ultimatum_monster_damage_+%_final"] = new("Монстры Ультиматума наносят на {0}% больше урона", "Ultimatum monsters deal {0}% more damage"),
        ["map_ultimatum_reward_abyss_chance_+%"] = new("+{0}% к шансу наград Бездны в Ультиматуме", "{0}% increased chance for Abyss Ultimatum rewards"),
        ["map_ultimatum_reward_blight_chance_+%"] = new("+{0}% к шансу наград Скверны в Ультиматуме", "{0}% increased chance for Blight Ultimatum rewards"),
        ["map_ultimatum_reward_breach_chance_+%"] = new("+{0}% к шансу наград Разлома в Ультиматуме", "{0}% increased chance for Breach Ultimatum rewards"),
        ["map_ultimatum_reward_catalyst_chance_+%"] = new("+{0}% к шансу катализаторов в Ультиматуме", "{0}% increased chance for Catalyst Ultimatum rewards"),
        ["map_ultimatum_reward_corrupted_rares_chance_+%"] = new("+{0}% к шансу осквернённых редких предметов в Ультиматуме", "{0}% increased chance for Corrupted Rare Ultimatum rewards"),
        ["map_ultimatum_reward_currency_items_chance_+%"] = new("+{0}% к шансу валюты в Ультиматуме", "{0}% increased chance for Currency Ultimatum rewards"),
        ["map_ultimatum_reward_delirium_chance_+%"] = new("+{0}% к шансу наград Делириума в Ультиматуме", "{0}% increased chance for Delirium Ultimatum rewards"),
        ["map_ultimatum_reward_divination_cards_chance_+%"] = new("+{0}% к шансу гадальных карт в Ультиматуме", "{0}% increased chance for Divination Card Ultimatum rewards"),
        ["map_ultimatum_reward_essence_chance_+%"] = new("+{0}% к шансу сущностей в Ультиматуме", "{0}% increased chance for Essence Ultimatum rewards"),
        ["map_ultimatum_reward_fossils_chance_+%"] = new("+{0}% к шансу ископаемых в Ультиматуме", "{0}% increased chance for Fossil Ultimatum rewards"),
        ["map_ultimatum_reward_fragments_chance_+%"] = new("+{0}% к шансу фрагментов в Ультиматуме", "{0}% increased chance for Fragment Ultimatum rewards"),
        ["map_ultimatum_reward_gem_chance_+%"] = new("+{0}% к шансу камней в Ультиматуме", "{0}% increased chance for Gem Ultimatum rewards"),
        ["map_ultimatum_reward_heist_chance_+%"] = new("+{0}% к шансу наград Кражи в Ультиматуме", "{0}% increased chance for Heist Ultimatum rewards"),
        ["map_ultimatum_reward_inscribed_ultimatums_chance_+%"] = new("+{0}% к шансу начертанных Ультиматумов", "{0}% increased chance for Inscribed Ultimatum rewards"),
        ["map_ultimatum_reward_legion_chance_+%"] = new("+{0}% к шансу наград Легиона в Ультиматуме", "{0}% increased chance for Legion Ultimatum rewards"),
        ["map_ultimatum_reward_maps_chance_+%"] = new("+{0}% к шансу карт в Ультиматуме", "{0}% increased chance for Map Ultimatum rewards"),
        ["map_ultimatum_reward_unique_items_chance_+%"] = new("+{0}% к шансу уникальных предметов в Ультиматуме", "{0}% increased chance for Unique Item Ultimatum rewards"),
        ["map_ultimatum_trialmaster_cannot_spawn"] = new("Верховный Судья (Trialmaster) не может появляться", "The Trialmaster cannot spawn"),
        ["map_vaal_side_areas_are_normal_and_can_be_modified"] = new("Побочные области Ваал становятся обычными и могут модифицироваться", "Vaal side areas are Normal and can be modified"),
        ["non_favoured_maps_drop_as_basic_currency_instead"] = new("Неизбранные карты выпадают в виде базовой валюты", "Non-favoured maps drop as basic currency instead"),
    };

    public (string Label, Item? Item) CreateTestIdol(string query, Random rng, Func<Item, Random, Item> filterDisabled)
    {
        string q = (query ?? "").Trim();

        // 1. Check 41 unique idols first
        if (!string.IsNullOrEmpty(q))
        {
            var exactUnique = _uniqueIdols.FirstOrDefault(u => string.Equals(u.Name, q, StringComparison.OrdinalIgnoreCase));
            var matchUnique = exactUnique ?? _uniqueIdols.FirstOrDefault(u => u.Name.Contains(q, StringComparison.OrdinalIgnoreCase));
            if (matchUnique is not null)
            {
                var uItem = _uniqueCatalog.CreateUniqueItem(matchUnique, rng);
                return ($"{matchUnique.Name} (Unique Idol)", uItem);
            }
        }

        // 2. Match base idol by name or dimensions (e.g. "minor", "conqueror", "2x2", "1x3")
        IdolBaseInfo? chosenBase = null;
        if (!string.IsNullOrEmpty(q))
        {
            chosenBase = _bases.FirstOrDefault(b =>
                b.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || $"{b.Width}x{b.Height}".Equals(q, StringComparison.OrdinalIgnoreCase)
                || b.BaseId.Contains(q, StringComparison.OrdinalIgnoreCase));
        }
        chosenBase ??= _bases.FirstOrDefault();
        if (chosenBase is null) return ("Idol", null);

        var bt = Program.Items.ById(chosenBase.BaseId);
        if (bt is null) return (chosenBase.Name, null);

        var raw = ItemCatalog.Create(bt, random: rng) with { ItemLevel = 83, Rarity = ItemRarity.Rare, Identified = true };
        var rolled = IdolSystemService.RollIdolAffixes(raw, ItemRarity.Rare, rng) with { Identified = true };
        rolled = filterDisabled(rolled, rng);
        return ($"{chosenBase.Name} ({chosenBase.Width}x{chosenBase.Height}, Rare ilvl 83)", rolled);
    }

    public void AppendPatchNotes(List<string> lines, BalanceSnapshot snap, bool ru)
    {
        var cfg = snap.Idols;
        if (cfg.IsEmpty) return;

        lines.Add("");
        lines.Add(ru ? "=== ИДОЛЫ (Legacy of Phrecia) ===" : "=== IDOLS (Legacy of Phrecia) ===");

        if (cfg.MinDropAreaLevel != 68)
            lines.Add(ru
                ? $"• Мин. уровень локации для дропа: {cfg.MinDropAreaLevel}"
                : $"• Minimum drop area level: {cfg.MinDropAreaLevel}");
        if (cfg.DropOnlyInNightmareMaps)
            lines.Add(ru
                ? "• Источник дропа: только Nightmare-карты (T17)"
                : "• Drop source: Nightmare maps only (T17)");
        if (!cfg.EnableUniqueIdols)
            lines.Add(ru
                ? "• Уникальные Идолы: ОТКЛ (дроп, Фаустус и эффекты в панели 4×5 отключены)"
                : "• Unique Idols: OFF (drops, Faustus gambles, and 4×5 panel effects disabled)");

        var ms = cfg.MapScaling;
        if (ms.Enabled)
        {
            string modeLabel = ms.Mode switch
            {
                "mods" => ru ? $"по активным модам (уник = {ms.UniqueModWeight:0.##})" : $"by active mods (unique = {ms.UniqueModWeight:0.##})",
                "size" => ru ? $"по весам размеров (1x1={ms.Weight1x1:0.##}, 2кл={ms.Weight2Cell:0.##}, 3кл={ms.Weight3Cell:0.##}, 2x2={ms.Weight2x2:0.##}, уник +{ms.UniqueSizeBonus:0.##})"
                             : $"by size weights (1x1={ms.Weight1x1:0.##}, 2c={ms.Weight2Cell:0.##}, 3c={ms.Weight3Cell:0.##}, 2x2={ms.Weight2x2:0.##}, unique +{ms.UniqueSizeBonus:0.##})",
                "cells" => ru ? "по занятым клеткам" : "by occupied cells",
                _ => ru ? "по количеству идолов" : "by idol count",
            };
            lines.Add(ru
                ? $"• Усложнение карт от Идолов: ВКЛ (режим: {modeLabel}, порог: {ms.FreeThreshold:0.##}, степень: {ms.Exponent:0.##})"
                : $"• Idol Map Scaling: ON (mode: {modeLabel}, free threshold: {ms.FreeThreshold:0.##}, exponent: {ms.Exponent:0.##})");
            lines.Add(ru
                ? $"  База: ХП +{ms.BaseLifePct:0.##}%, Урон +{ms.BaseDamagePct:0.##}%, Скорость +{ms.BaseSpeedPct:0.##}%" + (ms.ExtraStat != "none" ? $", Доп({ms.ExtraStat}) +{ms.BaseExtraValue:0.##}" : "")
                : $"  Base: Life +{ms.BaseLifePct:0.##}%, Damage +{ms.BaseDamagePct:0.##}%, Speed +{ms.BaseSpeedPct:0.##}%" + (ms.ExtraStat != "none" ? $", Extra({ms.ExtraStat}) +{ms.BaseExtraValue:0.##}" : ""));
            lines.Add(ru
                ? $"  За единицу: ХП +{ms.PerUnitLifePct:0.##}%, Урон +{ms.PerUnitDamagePct:0.##}%, Скорость +{ms.PerUnitSpeedPct:0.##}%" + (ms.ExtraStat != "none" ? $", Доп({ms.ExtraStat}) +{ms.PerUnitExtraValue:0.##}" : "")
                : $"  Per unit: Life +{ms.PerUnitLifePct:0.##}%, Damage +{ms.PerUnitDamagePct:0.##}%, Speed +{ms.PerUnitSpeedPct:0.##}%" + (ms.ExtraStat != "none" ? $", Extra({ms.ExtraStat}) +{ms.PerUnitExtraValue:0.##}" : ""));
        }

        if (Math.Abs(cfg.GlobalRollScalePct - 100.0) >= 1e-6)
        {
            lines.Add(ru
                ? $"• Общий множитель роллов аффиксов Идолов: {cfg.GlobalRollScalePct:0.#}%"
                : $"• Global Idol affix roll scale: {cfg.GlobalRollScalePct:0.#}%");
        }

        if (cfg.ModsById.Count > 0)
        {
            int disabledCount = cfg.ModsById.Values.Count(v => v.Disabled);
            int rangeCount = cfg.ModsById.Values.Count(v => v.Ranges.Count > 0);
            lines.Add(ru
                ? $"• Изменено модов Идолов: {cfg.ModsById.Count} (отключено: {disabledCount}, с правкой диапазона: {rangeCount})"
                : $"• Modified Idol mods: {cfg.ModsById.Count} (disabled: {disabledCount}, custom ranges: {rangeCount})");

            foreach (var (modId, ov) in cfg.ModsById.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                var entry = ById(modId);
                string desc = entry is not null ? FormatEffectiveDescription(entry, cfg) : modId;
                if (ov.Disabled)
                    lines.Add(ru ? $"  - [ОТКЛЮЧЁН] {desc} ({modId})" : $"  - [DISABLED] {desc} ({modId})");
                else
                    lines.Add($"  - {desc} ({modId})");
            }
        }
    }

    void BuildCatalog()
    {
        // 1. Unique idols (41)
        foreach (var u in _uniqueCatalog.All)
        {
            if (IsIdolBaseId(u.BaseTypeId) || string.Equals(u.ItemClass, "AtlasRelic", StringComparison.OrdinalIgnoreCase))
                _uniqueIdols.Add(u);
        }
        _uniqueIdols.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

        var uniqueModIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in _uniqueIdols)
        {
            foreach (var m in u.StockExplicits) uniqueModIds.Add(m.ModId);
            foreach (var m in u.StockImplicits) uniqueModIds.Add(m.ModId);
        }

        // 2. Base idol types
        string[] baseIds =
        [
            "Metadata/Items/Relics/AtlasRelic1x1",
            "Metadata/Items/Relics/AtlasRelic1x2",
            "Metadata/Items/Relics/AtlasRelic2x1",
            "Metadata/Items/Relics/AtlasRelic1x3",
            "Metadata/Items/Relics/AtlasRelic3x1",
            "Metadata/Items/Relics/AtlasRelic2x2",
        ];
        foreach (string id in baseIds)
        {
            var bt = Program.Items.ById(id);
            if (bt is null) continue;
            string sizeTag = (bt.Width * bt.Height) switch
            {
                1 => "1x1",
                2 => "1x2/2x1",
                3 => "1x3/3x1",
                _ => "2x2",
            };
            _bases.Add(new IdolBaseInfo(bt.Id, bt.Name, bt.Width, bt.Height, bt.DropLevel, sizeTag));
        }

        // 3. Domain 37 Idol mods (prefixes, suffixes, base implicits)
        foreach (var mod in Program.Items.Mods.All)
        {
            if (mod.Domain != IdolModDomain) continue;
            if (mod.GenerationType is not (1 or 2 or 3)) continue;
            if (mod.GenerationType == 3 && (uniqueModIds.Contains(mod.Id)
                || mod.Id.StartsWith("UniqueMapRelic", StringComparison.OrdinalIgnoreCase)
                || mod.Id.StartsWith("UniqueRelic", StringComparison.OrdinalIgnoreCase)))
                continue;
            if (mod.Stats.Count == 0) continue;

            string side = mod.GenerationType switch
            {
                1 => "prefix",
                2 => "suffix",
                _ => "implicit",
            };

            var sizeTags = new List<string>();
            foreach (var (tag, label) in SizeTagMap)
            {
                if (mod.SpawnWeights.Any(sw => sw.Weight > 0 && string.Equals(sw.Tag, tag, StringComparison.OrdinalIgnoreCase)))
                    sizeTags.Add(label);
            }

            var stats = new List<IdolModStatInfo>(mod.Stats.Count);
            var rawRanges = new List<(int Min, int Max)>(mod.Stats.Count);
            for (int i = 0; i < mod.Stats.Count; i++)
            {
                var st = mod.Stats[i];
                int min = Math.Min(st.Min, st.Max);
                int max = Math.Max(st.Min, st.Max);
                bool isBinary = min == 1 && max == 1;
                string statName = !string.IsNullOrEmpty(st.Name) ? st.Name : $"stat_{st.Id}";
                stats.Add(new IdolModStatInfo(i, statName, min, max, isBinary));
                rawRanges.Add((min, max));
            }

            string desc = _formatter.FormatMod(mod, rawRanges);
            if (string.IsNullOrWhiteSpace(desc)) desc = !string.IsNullOrWhiteSpace(mod.Name) ? mod.Name : mod.Id;

            string blob = $"{desc} {mod.Name} {mod.Id} {side} {string.Join(' ', sizeTags)}".ToLowerInvariant();
            var entry = new IdolModEntry(mod.Id, mod.Hash, mod.Name, mod.GenerationType, mod.Level, side, sizeTags, desc, blob, stats);
            _mods.Add(entry);
            _byId[mod.Id] = entry;
            _byHash[mod.Hash] = entry;
        }

        _mods.Sort((a, b) =>
        {
            int c = a.GenerationType.CompareTo(b.GenerationType);
            if (c != 0) return c;
            c = string.Compare(a.DefaultDescription, b.DefaultDescription, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : string.Compare(a.ModId, b.ModId, StringComparison.OrdinalIgnoreCase);
        });
    }
}
