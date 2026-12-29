using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using GameServer.Core;

namespace BalanceStudio;

public sealed record EncounterLeagueSpec(
    string Id,
    string NameRu,
    string NameEn);

public sealed record EncounterPortSpec(
    string Id,
    string NameRu,
    string NameEn,
    bool IsKarui);

public sealed record EncountersQuotaConfig(
    bool Enabled = false,
    string? Port = null,
    string? ItemKey = null,
    int Count = 1)
{
    public static readonly EncountersQuotaConfig Default = new();

    public bool IsDefault =>
        !Enabled
        && string.IsNullOrEmpty(Port)
        && string.IsNullOrEmpty(ItemKey)
        && Count == 1;
}

public sealed record EncountersCurioConfig(
    bool Enabled = false,
    string Mode = EncountersCurioConfig.ModeMinimum,
    string? ItemKey = null,
    int Count = 1)
{
    public const string ModeMinimum = "minimum";
    public const string ModeReplace = "replace";

    public static readonly EncountersCurioConfig Default = new();

    public bool IsDefault =>
        !Enabled
        && string.Equals(Mode, ModeMinimum, StringComparison.Ordinal)
        && string.IsNullOrEmpty(ItemKey)
        && Count == 1;
}

public sealed record EncountersBudgetCheck(
    int BaseCost,
    int ScaledCost,
    int Balance,
    int Capacity,
    int Deficit,
    string Status,
    bool CanAfford,
    bool ExceedsCapacity);

/// <summary>
/// V14-18 League Calculations &amp; Rewards configuration (F-profile section <c>"encounters"</c>).
/// Owns strictly the 45 league encounter <c>fx_quantities</c> rows across 15 League Hub cards
/// (43 editable §F templates + 2 read-only <c>R</c> rows), plus optional Settlers port quota bonus
/// (<see cref="EncountersQuotaConfig"/>) and Grand Heist curio showcase rules (<see cref="EncountersCurioConfig"/>).
/// Never overlaps with Sanctum (13 rows) or <c>currency_exchange_gold_fee</c>.
/// </summary>
public sealed record EncountersConfig(
    bool Enabled,
    ImmutableDictionary<string, JsonElement> Values,
    EncountersQuotaConfig Quota,
    EncountersCurioConfig Curio)
{
    public const string SectionSlug = "encounters";
    public const string DefaultHubRoute = "leagues/heist/calculations";
    public const string SettlersShippingPoolId = "settlers_shipping_special_uniques";
    public const int MinDepthStart = 2;
    public const int MaxDepthStart = 10000;
    public const int DefaultDepthStart = 100;
    public const int LegionMinTimerSec = 30;

    /// <summary>Exact 15 League Hub cards in the V14-18 canonical order.</summary>
    public static readonly IReadOnlyList<EncounterLeagueSpec> Leagues =
    [
        new("heist", "Кража", "Heist"),
        new("ritual", "Ритуал", "Ritual"),
        new("expedition", "Экспедиция", "Expedition"),
        new("blight", "Скверна", "Blight"),
        new("harvest", "Жатва", "Harvest"),
        new("delve", "Спуск", "Delve"),
        new("abyss", "Бездна", "Abyss"),
        new("delirium", "Делирий", "Delirium"),
        new("ultimatum", "Ультиматум", "Ultimatum"),
        new("betrayal", "Предательство", "Betrayal"),
        new("beyond", "Потусторонние", "Beyond"),
        new("torment", "Мучения", "Torment"),
        new("incursion", "Вмешательство", "Incursion"),
        new("legion", "Легион", "Legion"),
        new("settlers", "Поселенцы", "Settlers"),
    ];

    public static readonly IReadOnlyDictionary<string, EncounterLeagueSpec> LeagueById =
        Leagues.ToDictionary(l => l.Id, StringComparer.Ordinal);

    /// <summary>Exact 45 encounter formulas owned by V14-18 (43 editable + 2 read-only R).</summary>
    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        // 1. Heist (4)
        new("heist_reveal_marker_cost", "Раскрытие", "Reveal cost", FormulaMode.I1, "%", RouteOverride: "leagues/heist/calculations"),
        new("heist_modifier_scaled_value", "Сила свойств", "Modifier effect", FormulaMode.P, "%", RouteOverride: "leagues/heist/calculations"),
        new("wave18_heist_alert_clamp_live", "Прирост тревоги", "Alert gain", FormulaMode.Alert, "%", RouteOverride: "leagues/heist/calculations"),
        new("wave18_heist_lockdown_tick_live", "Длительность отсчёта", "Lockdown duration", FormulaMode.Lock, "%", RouteOverride: "leagues/heist/calculations"),

        // 2. Ritual (6)
        new("ritual_altar_radius_cells", "Радиус алтаря", "Altar radius", FormulaMode.I1, "%", RouteOverride: "leagues/ritual/calculations"),
        new("wave18_ritual_defer_cost_live", "Цена отсрочки", "Deferral cost", FormulaMode.I, "%", RouteOverride: "leagues/ritual/calculations"),
        new("wave18_ritual_defer_discount", "Скидка", "Discount", FormulaMode.I1, "%", RouteOverride: "leagues/ritual/calculations"),
        new("wave18_ritual_max_rerolls", "Число повторов", "Rerolls", FormulaMode.L, "", RouteOverride: "leagues/ritual/calculations"),
        new("wave18_ritual_reroll_cost_live", "Цена повтора", "Reroll cost", FormulaMode.I, "%", RouteOverride: "leagues/ritual/calculations"),
        new("wave18_ritual_tribute_of", "Дань", "Tribute", FormulaMode.I, "%", RouteOverride: "leagues/ritual/calculations"),

        // 3. Expedition (3)
        new("wave18_expedition_blast_radius_live", "Радиус взрыва", "Blast radius", FormulaMode.C255, "%", RouteOverride: "leagues/expedition/calculations"),
        new("wave18_expedition_fuse_scale", "Запал", "Fuse", FormulaMode.D4, "%", RouteOverride: "leagues/expedition/calculations"),
        new("wave18_expedition_place_range_live", "Дальность установки", "Placement range", FormulaMode.P, "%", RouteOverride: "leagues/expedition/calculations"),

        // 4. Blight (3)
        new("wave18_blight_tower_cost_live", "Цена башни", "Tower cost", FormulaMode.I, "%", RouteOverride: "leagues/blight/calculations"),
        new("wave18_blight_tower_more_mult", "Урон башни", "Tower damage", FormulaMode.P, "%", RouteOverride: "leagues/blight/calculations"),
        new("blight_empower_aura_bonus", "Усиление ауры", "Aura bonus", FormulaMode.P, "%", RouteOverride: "leagues/blight/calculations"),

        // 5. Harvest (4)
        new("wave18_harvest_lifeforce_roll", "Жизненная сила", "Lifeforce", FormulaMode.I, "%", RouteOverride: "leagues/harvest/calculations"),
        new("harvest_blossom_drop_chance", "Цветение", "Blossom chance", FormulaMode.C1, "%", RouteOverride: "leagues/harvest/calculations"),
        new("harvest_grove_xp_scaled", "Опыт рощи", "Grove experience", FormulaMode.I, "%", RouteOverride: "leagues/harvest/calculations"),
        new("harvest_tier_seed_chance", "Семена высокого уровня", "Seed tier chance", FormulaMode.C1, "%", RouteOverride: "leagues/harvest/calculations"),

        // 6. Delve (6 + delve_reward_depth_quantity_pct = 7; 1 read-only R)
        new("wave18_delve_pack_mult_live", "Размер группы", "Pack size", FormulaMode.P, "%", RouteOverride: "leagues/delve/calculations"),
        new("wave18_delve_rail_finale_waves", "Волны финала", "Final waves", FormulaMode.R, "", RouteOverride: "leagues/delve/calculations"),
        new("delve_darkness_dps", "Урон тьмы", "Darkness damage", FormulaMode.P, "%", RouteOverride: "leagues/delve/calculations"),
        new("delve_flare_duration_sec", "Длительность факела", "Flare duration", FormulaMode.T, "%", RouteOverride: "leagues/delve/calculations"),
        new("delve_light_radius", "Радиус света", "Light radius", FormulaMode.P, "%", RouteOverride: "leagues/delve/calculations"),
        new("delve_dynamite_damage_pct", "Динамит", "Dynamite", FormulaMode.P, "%", RouteOverride: "leagues/delve/calculations"),

        // 7. Abyss (2)
        new("wave18_abyss_spawn_chance_live", "Шанс бездны", "Abyss chance", FormulaMode.C10000, "%", RouteOverride: "leagues/abyss/calculations"),
        new("abyss_encounter_base_count", "Число разломов", "Abyss count", FormulaMode.I, "%", RouteOverride: "leagues/abyss/calculations"),

        // 8. Delirium (3)
        new("wave18_delirium_splinter_gain_live", "Осколки", "Splinters", FormulaMode.I1, "%", RouteOverride: "leagues/delirium/calculations"),
        new("delirium_fog_depth_pct", "Глубина тумана", "Fog depth", FormulaMode.C100, "%", RouteOverride: "leagues/delirium/calculations"),
        new("delirium_monster_depth_pct", "Глубина монстров", "Monster depth", FormulaMode.C100, "%", RouteOverride: "leagues/delirium/calculations"),

        // 9. Ultimatum (4)
        new("wave18_ultimatum_altar_life_live", "Здоровье алтаря", "Altar life", FormulaMode.I1, "%", RouteOverride: "leagues/ultimatum/calculations"),
        new("wave18_ultimatum_conquer_radius", "Радиус захвата", "Capture radius", FormulaMode.C60, "%", RouteOverride: "leagues/ultimatum/calculations"),
        new("wave18_ultimatum_survival_live", "Выживание", "Survival time", FormulaMode.T3600, "%", RouteOverride: "leagues/ultimatum/calculations"),
        new("ultimatum_exterminate_monster_count", "Целей", "Targets", FormulaMode.I1, "%", RouteOverride: "leagues/ultimatum/calculations"),

        // 10. Betrayal (1; read-only R)
        new("betrayal_rank_after_release", "Ранг после освобождения", "Rank after release", FormulaMode.R, "", RouteOverride: "leagues/betrayal/calculations"),

        // 11. Beyond (3)
        new("beyond_boss_spawn_chance_pct", "Шанс босса", "Boss chance", FormulaMode.C100, "%", RouteOverride: "leagues/beyond/calculations"),
        new("beyond_merge_radius", "Радиус слияния", "Merge radius", FormulaMode.P, "%", RouteOverride: "leagues/beyond/calculations"),
        new("beyond_portal_chance_pct", "Шанс портала", "Portal chance", FormulaMode.C100, "%", RouteOverride: "leagues/beyond/calculations"),

        // 12. Torment (2; taper preserves negative sign)
        new("torment_spirit_taper_less_pct", "Ослабление духа", "Spirit taper", FormulaMode.C100, "%", PreserveNegativeSign: true, RouteOverride: "leagues/torment/calculations"),
        new("torment_spirit_touch_damage_taken_pct", "Урон от касания", "Touch damage", FormulaMode.P, "%", RouteOverride: "leagues/torment/calculations"),

        // 13. Incursion (1)
        new("wave18_incursion_kill_sec_live", "Вмешательство · секунды за убийство", "Incursion seconds per kill", FormulaMode.T, "%", RouteOverride: "leagues/incursion/calculations"),

        // 14. Legion (1; minimum 30 s)
        new("legion_domain_timer_sec", "Домен Легиона · минимум 30 с", "Legion Domain · minimum 30 s", FormulaMode.T1, "%", MinPositive: LegionMinTimerSec, RouteOverride: "leagues/legion/calculations"),

        // 6 (cont.). Delve depth breakpoint & slope (1)
        new("delve_reward_depth_quantity_pct", "Спуск · порог и наклон", "Delve breakpoint and slope", FormulaMode.Depth, "%", DefaultDepthStart: DefaultDepthStart, RouteOverride: "leagues/delve/calculations"),

        // 15. Settlers dust bonus (1)
        new("settlers_shipment_dust_multiplier", "Поселенцы · добавка от пыли", "Settlers dust bonus", FormulaMode.B, "%", RouteOverride: "leagues/settlers/calculations"),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> LeagueByRowId = BuildLeagueByRowId();

    public static readonly IReadOnlyDictionary<string, string> GroupByRowId = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["heist_reveal_marker_cost"] = "costs",
        ["heist_modifier_scaled_value"] = "rewards",
        ["wave18_heist_alert_clamp_live"] = "timers",
        ["wave18_heist_lockdown_tick_live"] = "timers",
        ["ritual_altar_radius_cells"] = "timers",
        ["wave18_ritual_defer_cost_live"] = "costs",
        ["wave18_ritual_defer_discount"] = "costs",
        ["wave18_ritual_max_rerolls"] = "costs",
        ["wave18_ritual_reroll_cost_live"] = "costs",
        ["wave18_ritual_tribute_of"] = "rewards",
        ["wave18_expedition_blast_radius_live"] = "timers",
        ["wave18_expedition_fuse_scale"] = "timers",
        ["wave18_expedition_place_range_live"] = "timers",
        ["wave18_blight_tower_cost_live"] = "costs",
        ["wave18_blight_tower_more_mult"] = "rewards",
        ["blight_empower_aura_bonus"] = "rewards",
        ["wave18_harvest_lifeforce_roll"] = "rewards",
        ["harvest_blossom_drop_chance"] = "rewards",
        ["harvest_grove_xp_scaled"] = "rewards",
        ["harvest_tier_seed_chance"] = "rewards",
        ["wave18_delve_pack_mult_live"] = "rewards",
        ["wave18_delve_rail_finale_waves"] = "readonly",
        ["delve_darkness_dps"] = "timers",
        ["delve_flare_duration_sec"] = "timers",
        ["delve_light_radius"] = "timers",
        ["delve_dynamite_damage_pct"] = "rewards",
        ["delve_reward_depth_quantity_pct"] = "rewards",
        ["wave18_abyss_spawn_chance_live"] = "rewards",
        ["abyss_encounter_base_count"] = "rewards",
        ["wave18_delirium_splinter_gain_live"] = "rewards",
        ["delirium_fog_depth_pct"] = "timers",
        ["delirium_monster_depth_pct"] = "timers",
        ["wave18_ultimatum_altar_life_live"] = "timers",
        ["wave18_ultimatum_conquer_radius"] = "timers",
        ["wave18_ultimatum_survival_live"] = "timers",
        ["ultimatum_exterminate_monster_count"] = "timers",
        ["betrayal_rank_after_release"] = "readonly",
        ["beyond_boss_spawn_chance_pct"] = "rewards",
        ["beyond_merge_radius"] = "timers",
        ["beyond_portal_chance_pct"] = "rewards",
        ["torment_spirit_taper_less_pct"] = "timers",
        ["torment_spirit_touch_damage_taken_pct"] = "rewards",
        ["wave18_incursion_kill_sec_live"] = "timers",
        ["legion_domain_timer_sec"] = "timers",
        ["settlers_shipment_dust_multiplier"] = "rewards",
    };

    /// <summary>Retail Kingsmarch shipping destination ports (VillageShippingPorts rows 1..6; row 0 Kingsmarch is home port).</summary>
    public static readonly IReadOnlyList<EncounterPortSpec> DefaultPorts =
    [
        new("RibenFell", "Рибен-Фелл", "Riben Fell", IsKarui: false),
        new("NgakanuIsland", "Нгакану", "Ngakanu", IsKarui: true),
        new("Pondium", "Пондиум", "Pondium", IsKarui: false),
        new("TeOnui", "Те-Онуи", "Te Onui", IsKarui: true),
        new("Kalguuran", "Калгуур", "Kalguur", IsKarui: false),
        new("MotiAro", "Моти-Аро", "Moti Aro", IsKarui: true),
    ];

    public static readonly IReadOnlyDictionary<string, EncounterPortSpec> DefaultPortById =
        DefaultPorts.ToDictionary(p => p.Id, StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values", "quota", "curio" };
    static readonly HashSet<string> QuotaKeys = new(StringComparer.Ordinal) { "enabled", "port", "itemKey", "count" };
    static readonly HashSet<string> CurioKeys = new(StringComparer.Ordinal) { "enabled", "mode", "itemKey", "count" };
    static readonly HashSet<string> DepthKeys = new(StringComparer.Ordinal) { "start", "scale" };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: DefaultHubRoute,
        TitleRu: "Расчёты лиг",
        TitleEn: "League calculations",
        Rows: Rows,
        Presets: Presets);

    public static readonly EncountersConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, JsonElement>.Empty.WithComparers(StringComparer.Ordinal),
        Quota: EncountersQuotaConfig.Default,
        Curio: EncountersCurioConfig.Default);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveFormulas => Enabled && Values.Count > 0;

    public bool HasActiveQuota =>
        Enabled
        && Quota.Enabled
        && !string.IsNullOrEmpty(Quota.Port)
        && !string.IsNullOrEmpty(Quota.ItemKey);

    public bool HasActiveCurio =>
        Enabled
        && Curio.Enabled
        && (string.Equals(Curio.Mode, EncountersCurioConfig.ModeMinimum, StringComparison.Ordinal)
            || !string.IsNullOrEmpty(Curio.ItemKey));

    public bool HasActiveEffect => HasActiveFormulas || HasActiveQuota || HasActiveCurio;

    public bool Equals(EncountersConfig? other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is null
            || Enabled != other.Enabled
            || Values.Count != other.Values.Count
            || !Equals(Quota, other.Quota)
            || !Equals(Curio, other.Curio))
        {
            return false;
        }
        foreach (var (k, v) in Values)
        {
            if (!other.Values.TryGetValue(k, out var ov) || !JsonElement.DeepEquals(v, ov))
                return false;
        }
        return true;
    }

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(Enabled);
        hc.Add(Values.Count);
        foreach (string key in Values.Keys.OrderBy(k => k, StringComparer.Ordinal))
            hc.Add(key, StringComparer.Ordinal);
        hc.Add(Quota);
        hc.Add(Curio);
        return hc.ToHashCode();
    }

    static IReadOnlyDictionary<string, string> BuildLeagueByRowId()
    {
        var map = new Dictionary<string, string>(Rows.Count, StringComparer.Ordinal);
        foreach (var r in Rows)
        {
            string trimmed = r.Id.StartsWith("wave18_", StringComparison.Ordinal)
                ? r.Id["wave18_".Length..]
                : r.Id;
            int sep = trimmed.IndexOf('_');
            string prefix = sep > 0 ? trimmed[..sep] : trimmed;
            if (!LeagueById.ContainsKey(prefix))
                throw new InvalidOperationException($"Encounter row '{r.Id}' does not map to a known V14-18 league.");
            map[r.Id] = prefix;
        }
        return map;
    }

    static IReadOnlyList<FormulaPresetSpec> BuildPresets()
    {
        static JsonElement IntEl(int v)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            return doc.RootElement.Clone();
        }

        // Preset "Lower costs": Blight tower cost = 90%, Ritual reroll cost = 90%.
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "lower_costs",
                TitleRu: "Дешевле",
                TitleEn: "Lower costs",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["wave18_blight_tower_cost_live"] = IntEl(90),
                    ["wave18_ritual_reroll_cost_live"] = IntEl(90),
                }),
        ];
    }

    public static IReadOnlyList<EncounterPortSpec> ResolvePorts()
    {
        try
        {
            var table = ClientTables.TableOrNull("VillageShippingPorts");
            if (table is null || table.Count == 0)
                return DefaultPorts;

            var list = new List<EncounterPortSpec>(DefaultPorts.Count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in table)
            {
                string id = (row.TextOrNull("Id") ?? "").Trim();
                if (id.Length == 0 || string.Equals(id, "Kingsmarch", StringComparison.Ordinal))
                    continue;
                if (!seen.Add(id)) continue;

                if (DefaultPortById.TryGetValue(id, out var def))
                {
                    string nameEn = (row.TextOrNull("Name") ?? "").Trim();
                    list.Add(def with { NameEn = nameEn.Length > 0 && !V14JsonStrict.HasCyrillic(nameEn) ? nameEn : def.NameEn });
                }
                else
                {
                    string nameEn = (row.TextOrNull("Name") ?? "").Trim();
                    if (nameEn.Length == 0 || V14JsonStrict.HasCyrillic(nameEn)) nameEn = id;
                    list.Add(new EncounterPortSpec(id, nameEn, nameEn, IsKarui: false));
                }
            }
            return list.Count > 0 ? list : DefaultPorts;
        }
        catch
        {
            return DefaultPorts;
        }
    }

    public static bool IsKnownPort(string? portId, IReadOnlyList<EncounterPortSpec>? ports = null)
    {
        if (string.IsNullOrWhiteSpace(portId)) return false;
        string clean = portId.Trim();
        var list = ports ?? ResolvePorts();
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, clean, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);

            w.WritePropertyName("values");
            w.WriteStartObject();
            foreach (string id in Values.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!ById.TryGetValue(id, out var spec) || spec.Mode == FormulaMode.R) continue;
                w.WritePropertyName(id);
                Values[id].WriteTo(w);
            }
            w.WriteEndObject();

            w.WritePropertyName("quota");
            w.WriteStartObject();
            w.WriteBoolean("enabled", Quota.Enabled);
            if (string.IsNullOrEmpty(Quota.Port)) w.WriteNull("port");
            else w.WriteString("port", Quota.Port);
            if (string.IsNullOrEmpty(Quota.ItemKey)) w.WriteNull("itemKey");
            else w.WriteString("itemKey", Quota.ItemKey);
            w.WriteNumber("count", Math.Max(1, Quota.Count));
            w.WriteEndObject();

            w.WritePropertyName("curio");
            w.WriteStartObject();
            w.WriteBoolean("enabled", Curio.Enabled);
            w.WriteString("mode", string.Equals(Curio.Mode, EncountersCurioConfig.ModeReplace, StringComparison.Ordinal)
                ? EncountersCurioConfig.ModeReplace
                : EncountersCurioConfig.ModeMinimum);
            if (string.IsNullOrEmpty(Curio.ItemKey)) w.WriteNull("itemKey");
            else w.WriteString("itemKey", Curio.ItemKey);
            w.WriteNumber("count", Math.Max(1, Curio.Count));
            w.WriteEndObject();

            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public IReadOnlyDictionary<string, JsonElement> ToJsonElementValues() =>
        Values.Count == 0 ? ImmutableDictionary<string, JsonElement>.Empty : Values;

    public static V14ValidationResult Validate(
        JsonElement raw,
        bool strict,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null,
        IReadOnlyList<EncounterPortSpec>? ports = null)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error, baseLookup, isRetired, ports))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid league calculations configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static EncountersConfig ReadFromV14(
        V14Config? v14,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null,
        IReadOnlyList<EncounterPortSpec>? ports = null)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _, baseLookup, isRetired, ports) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out EncountersConfig config,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null,
        IReadOnlyList<EncounterPortSpec>? ports = null)
    {
        config = Default;
        errorStatus = 400;
        errorCode = null;
        errorMessage = null;

        if (raw.ValueKind != JsonValueKind.Object)
        {
            if (strict)
            {
                errorStatus = 400;
                errorCode = "invalid";
                errorMessage = "League calculations config must be a JSON object.";
                return false;
            }
            return true;
        }

        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, RootKeys, out string? unknownRoot))
        {
            errorStatus = 400;
            errorCode = "invalid";
            errorMessage = $"Unexpected property '{unknownRoot}'.";
            return false;
        }

        var resolvedPorts = ports ?? ResolvePorts();
        bool enabled = false;
        var valuesBuilder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);

        bool quotaEnabled = false;
        string? quotaPort = null;
        string? quotaItemKey = null;
        int quotaCount = 1;

        bool curioEnabled = false;
        string curioMode = EncountersCurioConfig.ModeMinimum;
        string? curioItemKey = null;
        int curioCount = 1;

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedEn))
                    {
                        enabled = parsedEn;
                    }
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "values":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'values' must be a JSON object.";
                            return false;
                        }
                        break;
                    }
                    if (prop.Value.ValueKind != JsonValueKind.Object)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'values' must be a JSON object.";
                            return false;
                        }
                        break;
                    }

                    foreach (var vp in prop.Value.EnumerateObject())
                    {
                        if (string.Equals(vp.Name, CurrencyExchangeEngine.GoldFeeQuantityId, StringComparison.Ordinal))
                        {
                            if (strict)
                            {
                                errorStatus = 409;
                                errorCode = "conflict";
                                errorMessage = "Currency exchange gold fee formula is reserved for the Currency Exchange engine.";
                                return false;
                            }
                            continue;
                        }

                        if (!ById.TryGetValue(vp.Name, out var spec))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Unknown league calculation id '{vp.Name}'.";
                                return false;
                            }
                            continue;
                        }

                        if (spec.Mode == FormulaMode.R)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Formula '{vp.Name}' is read-only and cannot be modified.";
                                return false;
                            }
                            continue;
                        }

                        if (vp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            continue;

                        if (!FormulaTemplateEngine.TryBuildExpression(
                            spec,
                            vp.Value,
                            strict,
                            out _,
                            out bool isNeutral,
                            out int exprStatus,
                            out string? exprCode,
                            out string? exprErr))
                        {
                            if (strict)
                            {
                                errorStatus = exprStatus;
                                errorCode = exprCode ?? "range";
                                errorMessage = exprErr ?? $"Invalid value for '{vp.Name}'.";
                                return false;
                            }
                            continue;
                        }

                        if (isNeutral)
                            continue;

                        if (spec.Mode == FormulaMode.Depth)
                        {
                            if (!TryNormalizeDepthValue(vp.Value, strict, out int start, out int scale, out errorStatus, out errorCode, out errorMessage))
                            {
                                if (strict) return false;
                                continue;
                            }
                            if (scale == 100) continue;
                            valuesBuilder[spec.Id] = MakeDepthElement(start, scale);
                        }
                        else
                        {
                            int normalizedInt;
                            if (V14JsonStrict.TryGetStrictInt32(vp.Value, out int parsedInt))
                            {
                                normalizedInt = parsedInt;
                            }
                            else if (!strict && V14JsonStrict.TryGetStrictDouble(vp.Value, out double approx))
                            {
                                normalizedInt = (int)Math.Round(approx, MidpointRounding.AwayFromZero);
                            }
                            else
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Value for '{vp.Name}' must be an integer.";
                                    return false;
                                }
                                continue;
                            }

                            if (spec.Mode == FormulaMode.L)
                            {
                                normalizedInt = Math.Clamp(normalizedInt, 1, 20);
                            }
                            else
                            {
                                var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
                                normalizedInt = Math.Clamp(normalizedInt, min, max);
                                if (normalizedInt == 100) continue;
                            }

                            valuesBuilder[spec.Id] = MakeIntElement(normalizedInt);
                        }
                    }
                    break;

                case "quota":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                        break;
                    if (prop.Value.ValueKind != JsonValueKind.Object)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'quota' must be a JSON object.";
                            return false;
                        }
                        break;
                    }
                    if (strict && !V14JsonStrict.CheckAllowedKeys(prop.Value, QuotaKeys, out string? unknownQuota))
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = $"Unexpected property 'quota.{unknownQuota}'.";
                        return false;
                    }

                    foreach (var qp in prop.Value.EnumerateObject())
                    {
                        switch (qp.Name)
                        {
                            case "enabled":
                                if (V14JsonStrict.TryGetStrictBool(qp.Value, out bool qEn))
                                    quotaEnabled = qEn;
                                else if (strict)
                                {
                                    errorStatus = 400; errorCode = "invalid"; errorMessage = "'quota.enabled' must be a boolean.";
                                    return false;
                                }
                                break;

                            case "port":
                                if (qp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                                {
                                    quotaPort = null;
                                }
                                else if (V14JsonStrict.TryGetStrictString(qp.Value, out string qPort))
                                {
                                    string clean = qPort.Trim();
                                    quotaPort = clean.Length == 0 ? null : clean;
                                }
                                else if (strict)
                                {
                                    errorStatus = 400; errorCode = "invalid"; errorMessage = "'quota.port' must be a string or null.";
                                    return false;
                                }
                                break;

                            case "itemKey":
                                if (qp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                                {
                                    quotaItemKey = null;
                                }
                                else if (V14JsonStrict.TryGetStrictString(qp.Value, out string qItem))
                                {
                                    string clean = qItem.Trim();
                                    quotaItemKey = clean.Length == 0 ? null : clean;
                                }
                                else if (strict)
                                {
                                    errorStatus = 400; errorCode = "invalid"; errorMessage = "'quota.itemKey' must be a string or null.";
                                    return false;
                                }
                                break;

                            case "count":
                                if (qp.Value.ValueKind != JsonValueKind.Number)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 400; errorCode = "invalid"; errorMessage = "'quota.count' must be a positive integer.";
                                        return false;
                                    }
                                    break;
                                }
                                if (V14JsonStrict.TryGetStrictInt32(qp.Value, out int parsedQCount))
                                {
                                    if (parsedQCount < 1)
                                    {
                                        if (strict)
                                        {
                                            errorStatus = 422; errorCode = "range"; errorMessage = "'quota.count' must be at least 1.";
                                            return false;
                                        }
                                        parsedQCount = 1;
                                    }
                                    quotaCount = parsedQCount;
                                }
                                else if (strict)
                                {
                                    errorStatus = 422; errorCode = "range"; errorMessage = "'quota.count' must be a positive integer.";
                                    return false;
                                }
                                else if (V14JsonStrict.TryGetStrictDouble(qp.Value, out double approxQCount))
                                {
                                    quotaCount = Math.Max(1, (int)Math.Round(approxQCount, MidpointRounding.AwayFromZero));
                                }
                                break;
                        }
                    }
                    break;

                case "curio":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                        break;
                    if (prop.Value.ValueKind != JsonValueKind.Object)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'curio' must be a JSON object.";
                            return false;
                        }
                        break;
                    }
                    if (strict && !V14JsonStrict.CheckAllowedKeys(prop.Value, CurioKeys, out string? unknownCurio))
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = $"Unexpected property 'curio.{unknownCurio}'.";
                        return false;
                    }

                    foreach (var cp in prop.Value.EnumerateObject())
                    {
                        switch (cp.Name)
                        {
                            case "enabled":
                                if (V14JsonStrict.TryGetStrictBool(cp.Value, out bool cEn))
                                    curioEnabled = cEn;
                                else if (strict)
                                {
                                    errorStatus = 400; errorCode = "invalid"; errorMessage = "'curio.enabled' must be a boolean.";
                                    return false;
                                }
                                break;

                            case "mode":
                                if (V14JsonStrict.TryGetStrictString(cp.Value, out string cMode))
                                {
                                    string clean = cMode.Trim();
                                    if (string.Equals(clean, EncountersCurioConfig.ModeMinimum, StringComparison.Ordinal)
                                        || string.Equals(clean, EncountersCurioConfig.ModeReplace, StringComparison.Ordinal))
                                    {
                                        curioMode = clean;
                                    }
                                    else if (strict)
                                    {
                                        errorStatus = 422; errorCode = "range"; errorMessage = "'curio.mode' must be 'minimum' or 'replace'.";
                                        return false;
                                    }
                                }
                                else if (strict)
                                {
                                    errorStatus = 400; errorCode = "invalid"; errorMessage = "'curio.mode' must be a string.";
                                    return false;
                                }
                                break;

                            case "itemKey":
                                if (cp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                                {
                                    curioItemKey = null;
                                }
                                else if (V14JsonStrict.TryGetStrictString(cp.Value, out string cItem))
                                {
                                    string clean = cItem.Trim();
                                    curioItemKey = clean.Length == 0 ? null : clean;
                                }
                                else if (strict)
                                {
                                    errorStatus = 400; errorCode = "invalid"; errorMessage = "'curio.itemKey' must be a string or null.";
                                    return false;
                                }
                                break;

                            case "count":
                                if (cp.Value.ValueKind != JsonValueKind.Number)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 400; errorCode = "invalid"; errorMessage = "'curio.count' must be a positive integer.";
                                        return false;
                                    }
                                    break;
                                }
                                if (V14JsonStrict.TryGetStrictInt32(cp.Value, out int parsedCCount))
                                {
                                    if (parsedCCount < 1)
                                    {
                                        if (strict)
                                        {
                                            errorStatus = 422; errorCode = "range"; errorMessage = "'curio.count' must be at least 1.";
                                            return false;
                                        }
                                        parsedCCount = 1;
                                    }
                                    curioCount = parsedCCount;
                                }
                                else if (strict)
                                {
                                    errorStatus = 422; errorCode = "range"; errorMessage = "'curio.count' must be a positive integer.";
                                    return false;
                                }
                                else if (V14JsonStrict.TryGetStrictDouble(cp.Value, out double approxCCount))
                                {
                                    curioCount = Math.Max(1, (int)Math.Round(approxCCount, MidpointRounding.AwayFromZero));
                                }
                                break;
                        }
                    }
                    break;
            }
        }

        // Validate Settlers Port Quota bonus (port + RewardPolicy allowlist / !IsRetired / 1..MaxStack).
        if (quotaPort is not null && !IsKnownPort(quotaPort, resolvedPorts))
        {
            if (strict)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = $"Unknown shipping port '{quotaPort}'.";
                return false;
            }
            quotaPort = null;
            quotaEnabled = false;
        }

        if (quotaEnabled)
        {
            if (string.IsNullOrEmpty(quotaPort))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = "Shipping port must be selected when port quota bonus is enabled.";
                    return false;
                }
                quotaEnabled = false;
            }
            else if (!RewardPolicy.TryResolve(quotaItemKey, quotaCount, out _, out _, out string? qPolicyErr, baseLookup, isRetired))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = qPolicyErr ?? "Invalid port quota bonus reward.";
                    return false;
                }
                quotaEnabled = false;
                quotaItemKey = null;
                quotaCount = 1;
            }
        }
        else if (quotaItemKey is not null)
        {
            if (!RewardPolicy.TryResolve(quotaItemKey, quotaCount, out _, out int qMaxStack, out string? qPolicyErr, baseLookup, isRetired))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = qPolicyErr ?? "Invalid port quota bonus reward.";
                    return false;
                }
                quotaItemKey = null;
                quotaCount = 1;
            }
            else if (quotaCount > qMaxStack)
            {
                quotaCount = qMaxStack;
            }
        }
        else if (quotaCount > 1000)
        {
            if (strict)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = "'quota.count' exceeds maximum stack limit.";
                return false;
            }
            quotaCount = 1;
        }

        // Validate Grand Heist Curio rule (mode, RewardPolicy allowlist / !IsRetired / stack bounds).
        int maxAnyCurioStack = RewardPolicy.MaxAllowedStack(baseLookup, isRetired);
        if (curioEnabled)
        {
            if (string.Equals(curioMode, EncountersCurioConfig.ModeReplace, StringComparison.Ordinal))
            {
                if (!RewardPolicy.TryResolve(curioItemKey, curioCount, out _, out _, out string? cPolicyErr, baseLookup, isRetired))
                {
                    if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = cPolicyErr ?? "Invalid Grand Heist curio replacement item.";
                        return false;
                    }
                    curioEnabled = false;
                    curioItemKey = null;
                    curioCount = 1;
                }
            }
            else if (curioItemKey is not null)
            {
                if (!RewardPolicy.TryResolve(curioItemKey, curioCount, out _, out _, out string? cPolicyErr, baseLookup, isRetired))
                {
                    if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = cPolicyErr ?? "Invalid Grand Heist curio minimum stack.";
                        return false;
                    }
                    curioEnabled = false;
                    curioItemKey = null;
                    curioCount = 1;
                }
            }
            else if (curioCount > maxAnyCurioStack)
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"'curio.count' must be between 1 and {maxAnyCurioStack}.";
                    return false;
                }
                curioCount = Math.Clamp(curioCount, 1, maxAnyCurioStack);
            }
        }
        else if (curioItemKey is not null)
        {
            if (!RewardPolicy.TryResolve(curioItemKey, curioCount, out _, out int cMaxStack, out string? cPolicyErr, baseLookup, isRetired))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = cPolicyErr ?? "Invalid Grand Heist curio item.";
                    return false;
                }
                curioItemKey = null;
                curioCount = 1;
            }
            else if (curioCount > cMaxStack)
            {
                curioCount = cMaxStack;
            }
        }
        else if (curioCount > maxAnyCurioStack)
        {
            if (strict)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = $"'curio.count' exceeds maximum stack limit ({maxAnyCurioStack}).";
                return false;
            }
            curioCount = Math.Clamp(curioCount, 1, maxAnyCurioStack);
        }

        config = new EncountersConfig(
            Enabled: enabled,
            Values: valuesBuilder.ToImmutable(),
            Quota: new EncountersQuotaConfig(quotaEnabled, quotaPort, quotaItemKey, quotaCount),
            Curio: new EncountersCurioConfig(curioEnabled, curioMode, curioItemKey, curioCount));
        return true;
    }

    static bool TryNormalizeDepthValue(
        JsonElement raw,
        bool strict,
        out int start,
        out int scale,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        start = DefaultDepthStart;
        scale = 100;
        errorStatus = 422;
        errorCode = "range";
        errorMessage = null;

        if (raw.ValueKind != JsonValueKind.Object)
        {
            errorMessage = "Depth value must be an object with 'start' and 'scale'.";
            return false;
        }
        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, DepthKeys, out string? unknown))
        {
            errorMessage = $"Unexpected property '{unknown}' in Depth value.";
            return false;
        }

        if (raw.TryGetProperty("start", out var startEl) && startEl.ValueKind != JsonValueKind.Null)
        {
            if (V14JsonStrict.TryGetStrictInt32(startEl, out int s))
            {
                if (s is < MinDepthStart or > MaxDepthStart)
                {
                    if (strict)
                    {
                        errorMessage = $"Depth 'start' must be an integer between {MinDepthStart} and {MaxDepthStart}.";
                        return false;
                    }
                    s = Math.Clamp(s, MinDepthStart, MaxDepthStart);
                }
                start = s;
            }
            else if (!strict && V14JsonStrict.TryGetStrictDouble(startEl, out double ds))
            {
                start = Math.Clamp((int)Math.Round(ds, MidpointRounding.AwayFromZero), MinDepthStart, MaxDepthStart);
            }
            else
            {
                errorMessage = $"Depth 'start' must be an integer between {MinDepthStart} and {MaxDepthStart}.";
                return false;
            }
        }

        if (raw.TryGetProperty("scale", out var scaleEl) && scaleEl.ValueKind != JsonValueKind.Null)
        {
            if (V14JsonStrict.TryGetStrictInt32(scaleEl, out int sc))
            {
                if (sc is < 50 or > 150)
                {
                    if (strict)
                    {
                        errorMessage = "Depth 'scale' must be an integer between 50 and 150.";
                        return false;
                    }
                    sc = Math.Clamp(sc, 50, 150);
                }
                scale = sc;
            }
            else if (!strict && V14JsonStrict.TryGetStrictDouble(scaleEl, out double dsc))
            {
                scale = Math.Clamp((int)Math.Round(dsc, MidpointRounding.AwayFromZero), 50, 150);
            }
            else
            {
                errorMessage = "Depth 'scale' must be an integer between 50 and 150.";
                return false;
            }
        }

        return true;
    }

    static JsonElement MakeIntElement(int value)
    {
        using var doc = JsonDocument.Parse(value.ToString(CultureInfo.InvariantCulture));
        return doc.RootElement.Clone();
    }

    static JsonElement MakeDepthElement(int start, int scale)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteNumber("start", start);
            w.WriteNumber("scale", scale);
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    /// <summary>Evaluates Delve reward depth quantity% with breakpoint continuity at <paramref name="start"/>.</summary>
    public static double EvaluateDepthQuantity(int depth, double qtyPerDepth, int start, int scale)
    {
        int safeStart = Math.Clamp(start, MinDepthStart, MaxDepthStart);
        int safeScale = Math.Clamp(scale, 50, 150);
        double safeQty = Math.Max(0d, double.IsFinite(qtyPerDepth) ? qtyPerDepth : 0d);
        double code = Math.Min(100000d, Math.Max(1, depth - 1) * safeQty);
        if (depth <= safeStart || safeScale == 100) return code;
        return Math.Clamp(((safeStart - 1) + (depth - safeStart) * (safeScale / 100.0d)) * safeQty, 0d, 100000d);
    }

    /// <summary>Evaluates Settlers shipment dust multiplier (mode B: scales only bonus above 1.0).</summary>
    public static double EvaluateDustMultiplier(double baseMult, int pct)
    {
        double safeBase = double.IsFinite(baseMult) ? Math.Max(0d, baseMult) : 1d;
        int p = Math.Clamp(pct, 50, 150);
        return 1d + (safeBase - 1d) * (p / 100.0d);
    }

    /// <summary>Evaluates Heist alert clamp (mode Alert: scales strictly positive delta, never accumulated alert).</summary>
    public static double EvaluateHeistAlert(double current, double delta, int pct)
    {
        double code = Math.Clamp(current + delta, 0d, 1d);
        if (delta <= 0d) return code;
        int p = Math.Clamp(pct, 50, 150);
        return Math.Clamp(current + delta * (p / 100.0d), 0d, 1d);
    }

    /// <summary>Evaluates one Heist lockdown countdown tick (mode Lock: scales dt once, never multiplies remaining).</summary>
    public static double EvaluateHeistLockdownStep(double remaining, double dt, int pct)
    {
        double code = Math.Max(0d, remaining - dt);
        if (remaining <= 0d || dt <= 0d) return code;
        int p = Math.Clamp(pct, 25, 300);
        return Math.Max(0d, remaining - dt * (100.0d / p));
    }

    /// <summary>Evaluates Legion Domain timer in seconds (mode T1 with 30 s floor for positive inputs).</summary>
    public static int EvaluateLegionDomainTimer(double baseSec, int pct)
    {
        if (!double.IsFinite(baseSec) || baseSec <= 0d) return 0;
        int p = Math.Clamp(pct, 25, 300);
        return Math.Max(LegionMinTimerSec, (int)Math.Round(baseSec * (p / 100.0d), MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Evaluates a bounded cost vs. capacity and current balance, distinguishing unaffordable cost
    /// (<c>exceeds_capacity</c>) from a temporarily short balance (<c>insufficient_balance</c>).
    /// </summary>
    public static EncountersBudgetCheck EvaluateBudgetCheck(int baseCost, int costPct, int balance, int capacity, int minCost = 0)
    {
        int safeBase = Math.Max(0, baseCost);
        int safeBal = Math.Max(0, balance);
        int safeCap = Math.Max(0, capacity);
        int p = Math.Clamp(costPct, 50, 150);
        int scaled = safeBase == 0
            ? 0
            : Math.Max(Math.Max(0, minCost), (int)Math.Round(safeBase * (p / 100.0d), MidpointRounding.AwayFromZero));
        bool exceedsCap = scaled > safeCap;
        int deficit = Math.Max(0, scaled - safeBal);
        string status = exceedsCap ? "exceeds_capacity" : deficit > 0 ? "insufficient_balance" : "ok";
        return new EncountersBudgetCheck(safeBase, scaled, safeBal, safeCap, deficit, status, !exceedsCap && deficit == 0, exceedsCap);
    }

    /// <summary>Validates a linked (cost, capacity) pair before persisting: rejects scaledCost &gt; capacity.</summary>
    public static bool TryValidateBoundedCostPair(int baseCost, int costPct, int capacity, int minCost, out int scaledCost, out string? error)
    {
        var check = EvaluateBudgetCheck(baseCost, costPct, capacity, capacity, minCost);
        scaledCost = check.ScaledCost;
        if (capacity < 0 || check.ExceedsCapacity)
        {
            error = $"Scaled cost ({scaledCost}) exceeds available capacity ({Math.Max(0, capacity)}).";
            return false;
        }
        error = null;
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);

        if (Values.Count > 0)
        {
            var touchedLeagues = new List<string>(4);
            foreach (var lg in Leagues)
            {
                bool hit = false;
                foreach (string id in Values.Keys)
                {
                    if (LeagueByRowId.TryGetValue(id, out string? rowLg) && rowLg == lg.Id)
                    {
                        hit = true;
                        break;
                    }
                }
                if (hit) touchedLeagues.Add(lg.Id);
            }

            if (Values.Count == 1)
            {
                string onlyId = Values.Keys.First();
                var spec = ById[onlyId];
                var val = Values[onlyId];
                if (spec.Mode == FormulaMode.Depth)
                {
                    int st = val.TryGetProperty("start", out var se) && se.TryGetInt32(out int sv) ? sv : DefaultDepthStart;
                    int sc = val.TryGetProperty("scale", out var sce) && sce.TryGetInt32(out int scv) ? scv : 100;
                    ru.Add($"Спуск >{st}: {sc}%");
                    en.Add($"Delve >{st}: {sc}%");
                }
                else if (spec.Mode == FormulaMode.L && val.TryGetInt32(out int lim))
                {
                    ru.Add($"{spec.LabelRu} ≤ {lim}");
                    en.Add($"{spec.LabelEn} <= {lim}");
                }
                else if (val.TryGetInt32(out int pct))
                {
                    ru.Add($"{spec.LabelRu} {pct}%");
                    en.Add($"{spec.LabelEn} {pct}%");
                }
            }
            else
            {
                ru.Add($"расчётов: {Values.Count} (лиг: {touchedLeagues.Count})");
                en.Add($"rules: {Values.Count} (leagues: {touchedLeagues.Count})");
            }
        }

        if (HasActiveQuota && Quota.Port is not null && Quota.ItemKey is not null)
        {
            string portRu = DefaultPortById.TryGetValue(Quota.Port, out var ps) ? ps.NameRu : Quota.Port;
            string portEn = ps is not null ? ps.NameEn : Quota.Port;
            string itemRu = RewardPolicy.ByItemKey.TryGetValue(Quota.ItemKey, out var cur) ? cur.NameRu : "валюта";
            string itemEn = cur is not null ? cur.NameEn : "currency";
            ru.Add($"квота {portRu}: {Quota.Count}× {itemRu}");
            en.Add($"quota {portEn}: {Quota.Count}x {itemEn}");
        }

        if (HasActiveCurio)
        {
            if (string.Equals(Curio.Mode, EncountersCurioConfig.ModeReplace, StringComparison.Ordinal) && Curio.ItemKey is not null)
            {
                string itemRu = RewardPolicy.ByItemKey.TryGetValue(Curio.ItemKey, out var cur) ? cur.NameRu : "валюта";
                string itemEn = cur is not null ? cur.NameEn : "currency";
                ru.Add($"витрина: {Curio.Count}× {itemRu}");
                en.Add($"curio: {Curio.Count}x {itemEn}");
            }
            else
            {
                ru.Add($"витрина: мин. {Curio.Count}");
                en.Add($"curio: min {Curio.Count}");
            }
        }

        return ru.Count > 0 ? (string.Join(" · ", ru), string.Join(" · ", en)) : null;
    }

    public IReadOnlyList<V14PublicRule> BuildPublicRules()
    {
        if (!HasActiveEffect) return [];
        var described = DescribeChange();
        if (described is null) return [];
        return
        [
            new V14PublicRule(
                Slug: SectionSlug,
                TitleRu: "Расчёты лиг",
                TitleEn: "League calculations",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
