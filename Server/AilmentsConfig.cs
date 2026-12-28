using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-07 Nine ailments and curses configuration (F-profile section <c>"ailments"</c>).
/// Owns strictly the 19 ailment/curse/impale/withered/corrupted-blood/slowdown <c>fx_quantities</c> rows
/// (excluding <c>impale_remaining_hits</c>) and the server-wide <c>monster_ailment_threshold_scaling</c> setting.
/// </summary>
public sealed record AilmentsConfig(
    bool Enabled,
    ImmutableDictionary<string, int> Values,
    double? MonsterAilmentThresholdScaling)
{
    public const string SectionSlug = "ailments";
    public const string SheetRoute = "difficulty/ailments";
    public const string MonsterThresholdKey = "monster_ailment_threshold_scaling";
    public const double DefaultMonsterThresholdScaling = 1.0;
    public const double MinMonsterThresholdScaling = 0.0;
    public const double MaxMonsterThresholdScaling = 100.0;

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        // Damage over time (3)
        new("ignite_base_duration_seconds", "Поджог", "Ignite", FormulaMode.T, "%"),
        new("bleed_base_duration_seconds", "Кровотечение", "Bleeding", FormulaMode.T, "%"),
        new("poison_base_seconds", "Отравление", "Poison", FormulaMode.T, "%"),
        // Elements (3)
        new("chill_duration_seconds", "Охлаждение", "Chill", FormulaMode.T, "%"),
        new("freeze_duration_seconds", "Заморозка", "Freeze", FormulaMode.T, "%"),
        new("shock_duration_seconds", "Шок", "Shock", FormulaMode.T, "%"),
        // Alternate ailments — shared by Scorch, Brittle, and Sap (2)
        new("alternate_ailment_duration_seconds", "Общая длительность", "Shared duration", FormulaMode.T, "%"),
        new("alternate_ailment_effect", "Общая сила", "Shared effect", FormulaMode.P, "%"),
        // Curses (2)
        new("curse_magnitude_factor", "Сила проклятий", "Curse effect", FormulaMode.P, "%"),
        new("wave15_curse_limit", "Предел проклятий", "Curse cap", FormulaMode.L, ""),
        // Impale, Withered, Corrupted Blood (5) — impale_remaining_hits intentionally excluded
        new("impale_duration_scaled", "Прокол · время", "Impale duration", FormulaMode.T, "%"),
        new("impale_hits_total", "Прокол · попадания", "Impale hits", FormulaMode.I1, "%"),
        new("impale_stored_damage", "Прокол · запас урона", "Impale stored damage", FormulaMode.P, "%"),
        new("withered_stack_chaos_taken_pct", "Иссушение · урон хаосом за заряд", "Withered chaos taken per stack", FormulaMode.P, "%"),
        new("corrupted_blood_on_hit_dps", "Осквернённая кровь · урон в секунду", "Corrupted Blood DPS", FormulaMode.P, "%"),
        // Caps & action speed slowdown (4)
        new("player_ailment_action_factor", "Замедление от охлаждения", "Chill slowdown", FormulaMode.Chill, "%"),
        new("ailment_chill_cap", "Предел охлаждения", "Chill cap", FormulaMode.C100, "%"),
        new("ailment_shock_cap", "Предел шока", "Shock cap", FormulaMode.C100, "%"),
        new("monster_action_speed_factor", "Замедление действий монстров", "Monster action slowdown", FormulaMode.Slow, "%"),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> GroupById = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["ignite_base_duration_seconds"] = "dot",
        ["bleed_base_duration_seconds"] = "dot",
        ["poison_base_seconds"] = "dot",
        ["chill_duration_seconds"] = "elements",
        ["freeze_duration_seconds"] = "elements",
        ["shock_duration_seconds"] = "elements",
        ["alternate_ailment_duration_seconds"] = "alternate",
        ["alternate_ailment_effect"] = "alternate",
        ["curse_magnitude_factor"] = "curses",
        ["wave15_curse_limit"] = "curses",
        ["impale_duration_scaled"] = "debuffs",
        ["impale_hits_total"] = "debuffs",
        ["impale_stored_damage"] = "debuffs",
        ["withered_stack_chaos_taken_pct"] = "debuffs",
        ["corrupted_blood_on_hit_dps"] = "debuffs",
        ["player_ailment_action_factor"] = "threshold_slow",
        ["ailment_chill_cap"] = "threshold_slow",
        ["ailment_shock_cap"] = "threshold_slow",
        ["monster_action_speed_factor"] = "threshold_slow",
    };

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values", "system" };
    static readonly HashSet<string> SystemKeys = new(StringComparer.Ordinal) { MonsterThresholdKey };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: SheetRoute,
        TitleRu: "Девять состояний и проклятия",
        TitleEn: "Nine ailments and curses",
        Rows: Rows,
        Presets: Presets);

    public static readonly AilmentsConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal),
        MonsterAilmentThresholdScaling: null);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveFormulas => Enabled && Values.Count > 0;
    public bool HasActiveSystem => Enabled && MonsterAilmentThresholdScaling.HasValue;
    public bool HasActiveEffect => Enabled && (Values.Count > 0 || MonsterAilmentThresholdScaling.HasValue);

    static IReadOnlyList<FormulaPresetSpec> BuildPresets()
    {
        static JsonElement IntEl(int v)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            return doc.RootElement.Clone();
        }

        // "Short ailments" sets the three damaging ailment durations to 90%.
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "short_ailments",
                TitleRu: "Короткие состояния",
                TitleEn: "Short ailments",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["ignite_base_duration_seconds"] = IntEl(90),
                    ["bleed_base_duration_seconds"] = IntEl(90),
                    ["poison_base_seconds"] = IntEl(90),
                }),
        ];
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
                if (!ById.ContainsKey(id)) continue;
                w.WriteNumber(id, Values[id]);
            }
            w.WriteEndObject();

            w.WritePropertyName("system");
            w.WriteStartObject();
            if (MonsterAilmentThresholdScaling is double scale && double.IsFinite(scale))
            {
                double rounded = Math.Round(Math.Clamp(scale, MinMonsterThresholdScaling, MaxMonsterThresholdScaling), 2, MidpointRounding.AwayFromZero);
                if (Math.Abs(rounded - DefaultMonsterThresholdScaling) > 1e-9)
                    w.WriteNumber(MonsterThresholdKey, rounded);
            }
            w.WriteEndObject();

            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public IReadOnlyDictionary<string, JsonElement> ToJsonElementValues()
    {
        if (Values.Count == 0)
            return ImmutableDictionary<string, JsonElement>.Empty;
        var map = new Dictionary<string, JsonElement>(Values.Count, StringComparer.Ordinal);
        foreach (var (id, v) in Values)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            map[id] = doc.RootElement.Clone();
        }
        return map;
    }

    public IReadOnlyDictionary<string, double> BuildSystemOverrides()
    {
        if (!HasActiveSystem || MonsterAilmentThresholdScaling is not double scale || !double.IsFinite(scale))
            return ImmutableDictionary<string, double>.Empty;
        double rounded = Math.Round(Math.Clamp(scale, MinMonsterThresholdScaling, MaxMonsterThresholdScaling), 2, MidpointRounding.AwayFromZero);
        return new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            [MonsterThresholdKey] = rounded,
        };
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid ailments configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static AilmentsConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out AilmentsConfig config,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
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
                errorMessage = "Ailments config must be a JSON object.";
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

        bool enabled = false;
        var valuesBuilder = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);
        double? monsterThreshold = null;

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
                                errorMessage = $"Unknown ailment formula id '{vp.Name}'.";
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

                        valuesBuilder[spec.Id] = normalizedInt;
                    }
                    break;

                case "system":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'system' must be a JSON object.";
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
                            errorMessage = "'system' must be a JSON object.";
                            return false;
                        }
                        break;
                    }

                    if (strict && !V14JsonStrict.CheckAllowedKeys(prop.Value, SystemKeys, out string? unknownSys))
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"System setting '{unknownSys}' is not accepted by ailments.";
                        return false;
                    }

                    foreach (var sp in prop.Value.EnumerateObject())
                    {
                        if (!string.Equals(sp.Name, MonsterThresholdKey, StringComparison.Ordinal))
                            continue;
                        if (sp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            continue;
                        if (sp.Value.ValueKind != JsonValueKind.Number)
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = $"System setting '{MonsterThresholdKey}' must be a finite number.";
                                return false;
                            }
                            continue;
                        }
                        if (!V14JsonStrict.TryGetStrictDouble(sp.Value, out double parsedScale))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"System setting '{MonsterThresholdKey}' must be a finite number between 0 and 100.";
                                return false;
                            }
                            continue;
                        }
                        if (parsedScale < MinMonsterThresholdScaling || parsedScale > MaxMonsterThresholdScaling)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"System setting '{MonsterThresholdKey}' must be between 0 and 100.";
                                return false;
                            }
                            parsedScale = Math.Clamp(parsedScale, MinMonsterThresholdScaling, MaxMonsterThresholdScaling);
                        }
                        if (strict && Math.Abs(parsedScale * 100.0 - Math.Round(parsedScale * 100.0)) > 1e-6)
                        {
                            errorStatus = 422;
                            errorCode = "range";
                            errorMessage = $"System setting '{MonsterThresholdKey}' must use step 0.01.";
                            return false;
                        }

                        double rounded = Math.Round(parsedScale, 2, MidpointRounding.AwayFromZero);
                        if (Math.Abs(rounded - DefaultMonsterThresholdScaling) > 1e-9)
                            monsterThreshold = rounded;
                    }
                    break;
            }
        }

        config = new AilmentsConfig(enabled, valuesBuilder.ToImmutable(), monsterThreshold);
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);
        int totalChanges = Values.Count + (MonsterAilmentThresholdScaling.HasValue ? 1 : 0);

        foreach (var spec in Rows)
        {
            if (!Values.TryGetValue(spec.Id, out int val)) continue;
            if (ru.Count >= 2) break;
            if (spec.Mode == FormulaMode.L)
            {
                ru.Add($"{spec.LabelRu} ≤ {val}");
                en.Add($"{spec.LabelEn} <= {val}");
            }
            else
            {
                ru.Add($"{spec.LabelRu} {val}%");
                en.Add($"{spec.LabelEn} {val}%");
            }
        }

        if (MonsterAilmentThresholdScaling is double scale && ru.Count < 2)
        {
            string s = scale.ToString("0.##", CultureInfo.InvariantCulture);
            ru.Add($"Порог монстров ×{s}");
            en.Add($"Monster threshold x{s}");
        }

        int shown = ru.Count;
        if (totalChanges > shown)
        {
            int rest = totalChanges - shown;
            ru.Add($"ещё +{rest}");
            en.Add($"+{rest} more");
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
                TitleRu: "Девять состояний и проклятия",
                TitleEn: "Nine ailments and curses",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
