using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public readonly record struct ChargePlusLValue(int Extra = 0, int? Limit = null)
{
    public bool IsNeutral => Extra == 0 && Limit is null;

    public JsonElement ToJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteNumber("extra", Extra);
            if (Limit is int lim)
                w.WriteNumber("limit", lim);
            else
                w.WriteNull("limit");
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }
}

public sealed record ChargePerGroupSpec(
    string Stat,
    int RowCount,
    double BaseScale,
    string LabelRu,
    string LabelEn);

public sealed record ChargePerRowSnapshot(
    string Stat,
    int Ord,
    string Target,
    double Scale,
    string Per);

/// <summary>
/// V14-09 Charges configuration (F-profile section <c>"charges"</c>).
/// Owns strictly the 7 charge/rage <c>fx_quantities</c> rows and the 8 per-charge <c>fx_modifiers</c> groups (12 rows).
/// </summary>
public sealed record ChargesConfig(
    bool Enabled,
    ImmutableDictionary<string, JsonElement> Values,
    ImmutableDictionary<string, int> Scales)
{
    public const string SectionSlug = "charges";
    public const string SheetRoute = "difficulty/charges";
    public const int MinScalePct = 50;
    public const int MaxScalePct = 150;

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        // Duration & standard cap (2)
        new("charge_duration_ms", "Время действия", "Duration", FormulaMode.Charge, "%"),
        new("charge_maximum_standard", "Обычный предел", "Standard cap", FormulaMode.PlusL, ""),
        // Endurance charge reductions (2)
        new("charge_physical_reduction_capped", "Снижение физического урона", "Physical reduction", FormulaMode.C90, "%", PreserveNegativeSign: true),
        new("charge_elemental_reduction_capped", "Снижение стихийного урона", "Elemental reduction", FormulaMode.C90, "%", PreserveNegativeSign: false),
        // Rage (3)
        new("rage_loss_delay_seconds", "Ярость · задержка потери", "Rage loss delay", FormulaMode.Delay, "%"),
        new("rage_loss_per_second", "Ярость · потеря в секунду", "Rage loss per second", FormulaMode.P, "%"),
        new("rage_maximum", "Ярость · максимум", "Maximum Rage", FormulaMode.I1, "%"),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> GroupById = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["charge_duration_ms"] = "duration",
        ["charge_maximum_standard"] = "duration",
        ["charge_physical_reduction_capped"] = "endurance",
        ["charge_elemental_reduction_capped"] = "endurance",
        ["rage_loss_delay_seconds"] = "rage",
        ["rage_loss_per_second"] = "rage",
        ["rage_maximum"] = "rage",
    };

    /// <summary>Exact 8 per-charge <c>fx_modifiers</c> groups (12 rows total) owned by V14-09.</summary>
    public static readonly IReadOnlyList<ChargePerGroupSpec> ScaleGroups =
    [
        new("bleed_damage_+%_per_endurance_charge", 1, 1d, "Кровотечение", "Bleeding"),
        new("cold_damage_over_time_multiplier_+_per_power_charge", 1, 1d, "Постепенный урон холодом", "Cold damage over time"),
        new("elemental_damage_taken_+%_per_endurance_charge", 3, 1d, "Получаемый стихийный урон", "Elemental damage taken"),
        new("evasion_rating_+%_per_endurance_charge", 1, 1d, "Уклонение", "Evasion"),
        new("life_mana_es_recovery_rate_+%_per_endurance_charge", 3, 1d, "Скорость восстановления", "Recovery rate"),
        new("mana_cost_-%_per_endurance_charge", 1, -1d, "Затраты маны", "Mana cost"),
        new("penetrate_elemental_resistance_per_frenzy_charge_%", 1, 1d, "Пробивание", "Penetration"),
        new("physical_damage_reduction_rating_+%_per_frenzy_charge", 1, 1d, "Броня", "Armour"),
    ];

    public static readonly IReadOnlyDictionary<string, ChargePerGroupSpec> ScaleGroupByStat =
        ScaleGroups.ToDictionary(g => g.Stat, StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values", "scales" };
    static readonly HashSet<string> PlusLKeys = new(StringComparer.Ordinal) { "extra", "limit" };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: SheetRoute,
        TitleRu: "Заряды",
        TitleEn: "Charges",
        Rows: Rows,
        Presets: Presets);

    public static readonly ChargesConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, JsonElement>.Empty.WithComparers(StringComparer.Ordinal),
        Scales: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal));

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveFormulas => Enabled && Values.Count > 0;
    public bool HasActiveScales => Enabled && Scales.Count > 0;
    public bool HasActiveEffect => Enabled && (Values.Count > 0 || Scales.Count > 0);

    static IReadOnlyList<FormulaPresetSpec> BuildPresets()
    {
        static JsonElement IntEl(int v)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            return doc.RootElement.Clone();
        }

        // "Longer" sets charge_duration_ms = 110 only.
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "longer",
                TitleRu: "Дольше",
                TitleEn: "Longer",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["charge_duration_ms"] = IntEl(110),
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
                w.WritePropertyName(id);
                Values[id].WriteTo(w);
            }
            w.WriteEndObject();

            w.WritePropertyName("scales");
            w.WriteStartObject();
            foreach (string stat in Scales.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!ScaleGroupByStat.ContainsKey(stat)) continue;
                int pct = Math.Clamp(Scales[stat], MinScalePct, MaxScalePct);
                if (pct == 100) continue;
                w.WriteNumber(stat, pct);
            }
            w.WriteEndObject();

            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid charges configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static ChargesConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out ChargesConfig config,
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
                errorMessage = "Charges config must be a JSON object.";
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
        var valuesBuilder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
        var scalesBuilder = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);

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
                                errorMessage = $"Unknown charge formula id '{vp.Name}'.";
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

                        if (spec.Mode == FormulaMode.PlusL)
                        {
                            if (!TryNormalizePlusL(vp.Value, strict, out var plusL, out int plStatus, out string? plCode, out string? plErr))
                            {
                                if (strict)
                                {
                                    errorStatus = plStatus;
                                    errorCode = plCode ?? "range";
                                    errorMessage = plErr ?? $"Invalid PlusL value for '{vp.Name}'.";
                                    return false;
                                }
                                continue;
                            }
                            if (!plusL.IsNeutral)
                                valuesBuilder[spec.Id] = plusL.ToJsonElement();
                        }
                        else
                        {
                            var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
                            if (!TryReadIntRange(vp.Value, min, max, strict, out int normalizedInt))
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Value for '{vp.Name}' must be an integer between {min} and {max}.";
                                    return false;
                                }
                                continue;
                            }
                            if (normalizedInt != 100)
                                valuesBuilder[spec.Id] = MakeIntElement(normalizedInt);
                        }
                    }
                    break;

                case "scales":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'scales' must be a JSON object.";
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
                            errorMessage = "'scales' must be a JSON object.";
                            return false;
                        }
                        break;
                    }

                    foreach (var sp in prop.Value.EnumerateObject())
                    {
                        if (!ScaleGroupByStat.ContainsKey(sp.Name))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Unknown per-charge scale group '{sp.Name}'.";
                                return false;
                            }
                            continue;
                        }

                        if (sp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            continue;

                        if (sp.Value.ValueKind == JsonValueKind.String)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "invalid";
                                errorMessage = $"Scale for '{sp.Name}' must be an integer between {MinScalePct} and {MaxScalePct}.";
                                return false;
                            }
                            continue;
                        }

                        if (!TryReadIntRange(sp.Value, MinScalePct, MaxScalePct, strict, out int pct))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Scale for '{sp.Name}' must be an integer between {MinScalePct} and {MaxScalePct}.";
                                return false;
                            }
                            continue;
                        }

                        if (pct != 100)
                            scalesBuilder[sp.Name] = pct;
                    }
                    break;
            }
        }

        config = new ChargesConfig(enabled, valuesBuilder.ToImmutable(), scalesBuilder.ToImmutable());
        return true;
    }

    public static bool TryNormalizePlusL(
        JsonElement raw,
        bool strict,
        out ChargePlusLValue value,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        value = default;
        errorStatus = 422;
        errorCode = null;
        errorMessage = null;

        if (raw.ValueKind != JsonValueKind.Object)
        {
            errorCode = "invalid";
            errorMessage = "Standard charge cap value must be a JSON object.";
            return false;
        }
        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, PlusLKeys, out string? unknown))
        {
            errorCode = "invalid";
            errorMessage = $"Unexpected property '{unknown}' in standard charge cap value.";
            return false;
        }

        int extra = 0;
        int? limit = null;

        if (raw.TryGetProperty("extra", out var extraEl) && extraEl.ValueKind != JsonValueKind.Null)
        {
            if (!TryReadIntRange(extraEl, 0, 3, strict, out extra))
            {
                errorCode = "range";
                errorMessage = "Extra charges must be an integer between 0 and 3.";
                return false;
            }
        }
        if (raw.TryGetProperty("limit", out var limEl) && limEl.ValueKind != JsonValueKind.Null)
        {
            if (!TryReadIntRange(limEl, 1, 20, strict, out int parsedLim))
            {
                errorCode = "range";
                errorMessage = "Charge cap limit must be an integer between 1 and 20 or null.";
                return false;
            }
            limit = parsedLim;
        }

        value = new ChargePlusLValue(extra, limit);
        return true;
    }

    static bool TryReadIntRange(JsonElement el, int min, int max, bool strict, out int value)
    {
        value = 0;
        if (el.ValueKind != JsonValueKind.Number)
            return false;
        if (V14JsonStrict.TryGetStrictInt32(el, out int parsed))
        {
            if (parsed < min || parsed > max)
            {
                if (strict) return false;
                parsed = Math.Clamp(parsed, min, max);
            }
            value = parsed;
            return true;
        }
        if (strict) return false;
        if (!V14JsonStrict.TryGetStrictDouble(el, out double approx))
            return false;
        value = Math.Clamp((int)Math.Round(approx, MidpointRounding.AwayFromZero), min, max);
        return true;
    }

    static JsonElement MakeIntElement(int v)
    {
        using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
        return doc.RootElement.Clone();
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);
        int totalChanges = Values.Count + Scales.Count;

        foreach (var spec in Rows)
        {
            if (!Values.TryGetValue(spec.Id, out var raw)) continue;
            if (ru.Count >= 2) break;

            if (spec.Mode == FormulaMode.PlusL && TryNormalizePlusL(raw, strict: false, out var pl, out _, out _, out _))
            {
                var pRu = new List<string>(2);
                var pEn = new List<string>(2);
                if (pl.Extra > 0)
                {
                    string s = $"+{pl.Extra}";
                    pRu.Add(s);
                    pEn.Add(s);
                }
                if (pl.Limit is int lim)
                {
                    pRu.Add($"≤{lim}");
                    pEn.Add($"<={lim}");
                }
                if (pRu.Count > 0)
                {
                    ru.Add($"{spec.LabelRu} {string.Join("/", pRu)}");
                    en.Add($"{spec.LabelEn} {string.Join("/", pEn)}");
                }
            }
            else if (V14JsonStrict.TryGetStrictInt32(raw, out int iv))
            {
                ru.Add($"{spec.LabelRu} {iv}%");
                en.Add($"{spec.LabelEn} {iv}%");
            }
        }

        foreach (var grp in ScaleGroups)
        {
            if (ru.Count >= 2) break;
            if (!Scales.TryGetValue(grp.Stat, out int pct)) continue;
            ru.Add($"{grp.LabelRu} {pct}%");
            en.Add($"{grp.LabelEn} {pct}%");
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
                TitleRu: "Заряды",
                TitleEn: "Charges",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
