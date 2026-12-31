using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using GameServer.Core;

namespace BalanceStudio;

/// <summary>
/// V14-10 Flasks and tinctures configuration (F-profile section <c>"flasks"</c>).
/// Owns strictly the 11 flask/tincture <c>fx_quantities</c> rows and validates that scaled
/// charge cost never exceeds scaled flask capacity on any supported flask pair.
/// </summary>
public sealed record FlasksConfig(
    bool Enabled,
    ImmutableDictionary<string, int> Values)
{
    public const string SectionSlug = "flasks";
    public const string SheetRoute = "difficulty/flasks";
    public const string MaxChargesId = "flask_max_charges";
    public const string ChargesPerUseId = "flask_charges_per_use";

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        // Cost, capacity and gain (4)
        new("flask_max_charges", "Вместимость", "Capacity", FormulaMode.I1, "%"),
        new("flask_charges_per_use", "Зарядов за применение", "Charges per use", FormulaMode.Cost, "%", PreserveDecimal: false),
        new("flask_charge_gain_multiplier", "Получение зарядов", "Charge gain", FormulaMode.P, "%"),
        new("flask_kill_charges", "Заряды за убийство", "Charges on kill", FormulaMode.P, "%"),
        // Recovery & utility effect (3)
        new("flask_effect_multiplier", "Сила флакона", "Flask effect", FormulaMode.P, "%"),
        new("flask_recovery_amount", "Объём восстановления", "Recovery amount", FormulaMode.P, "%"),
        new("utility_flask_duration_seconds", "Длительность действия", "Utility duration", FormulaMode.T, "%"),
        // Tinctures (4)
        new("tincture_burn_per_second", "Сгорание за секунду", "Burn per second", FormulaMode.P, "%"),
        new("tincture_cooldown_seconds", "Перезарядка настойки", "Tincture cooldown", FormulaMode.Delay, "%"),
        new("tincture_effect_multiplier", "Сила настойки", "Tincture effect", FormulaMode.P, "%"),
        new("tincture_debuff_interval", "Интервал истощения", "Debuff interval", FormulaMode.Delay, "%"),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> GroupById = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["flask_max_charges"] = "cost",
        ["flask_charges_per_use"] = "cost",
        ["flask_charge_gain_multiplier"] = "cost",
        ["flask_kill_charges"] = "cost",
        ["flask_effect_multiplier"] = "recovery",
        ["flask_recovery_amount"] = "recovery",
        ["utility_flask_duration_seconds"] = "recovery",
        ["tincture_burn_per_second"] = "tinctures",
        ["tincture_cooldown_seconds"] = "tinctures",
        ["tincture_effect_multiplier"] = "tinctures",
        ["tincture_debuff_interval"] = "tinctures",
    };

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values" };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: SheetRoute,
        TitleRu: "Флаконы и настойки",
        TitleEn: "Flasks and tinctures",
        Rows: Rows,
        Presets: Presets);

    public static readonly FlasksConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal));

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect => Enabled && Values.Count > 0;

    static IReadOnlyList<FormulaPresetSpec> BuildPresets()
    {
        static JsonElement IntEl(int v)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            return doc.RootElement.Clone();
        }

        // "Reserve" raises capacity to 110% only.
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "reserve",
                TitleRu: "Запас",
                TitleEn: "Reserve",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["flask_max_charges"] = IntEl(110),
                }),
        ];
    }

    /// <summary>Reads all distinct positive (PerCharge, MaxCharges) pairs from client ComponentCharges.</summary>
    public static (IReadOnlyList<(int Cost, int Max)> Pairs, bool Complete) ReadDefaultSupportedPairs()
    {
        try
        {
            if (!ClientTables.Has("ComponentCharges"))
                return ([], false);

            var unique = new SortedSet<(int Cost, int Max)>();
            foreach (var row in ClientTables.Table("ComponentCharges"))
            {
                string id = row.Text("BaseItemTypesKey") ?? "";
                if (!id.Contains("Flask", StringComparison.OrdinalIgnoreCase))
                    continue;
                int max = row.Int("MaxCharges");
                int cost = row.Int("PerCharge");
                if (max > 0 && cost > 0)
                    unique.Add((cost, max));

                int max2 = row.Int("MaxCharges2");
                int cost2 = row.Int("PerCharge2");
                if (max2 > 0 && cost2 > 0)
                    unique.Add((cost2, max2));
            }

            return unique.Count > 0 ? ([.. unique], true) : ([], false);
        }
        catch
        {
            return ([], false);
        }
    }

    public static int ScaleCost(int baseCost, int costPct)
    {
        if (baseCost <= 0) return 0;
        if (costPct == 100) return baseCost;
        return Math.Max(1, (int)Math.Round(baseCost * (double)costPct / 100.0, MidpointRounding.AwayFromZero));
    }

    public static int ScaleCapacity(int baseMax, int maxPct)
    {
        if (baseMax <= 0) return 0;
        if (maxPct == 100) return baseMax;
        return Math.Max(1, (int)Math.Round(baseMax * (double)maxPct / 100.0, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Validates that after §F Cost and I1 rounding, <c>scaledCost &lt;= scaledMax</c> holds for every supported pair.
    /// Under incomplete coverage, forbids any worsening combination (cost increase or capacity decrease).
    /// </summary>
    public static bool ValidateChargePairs(
        int costPct,
        int maxPct,
        IReadOnlyList<(int Cost, int Max)>? pairs,
        bool coverageComplete,
        out string? error)
    {
        error = null;
        if (costPct == 100 && maxPct == 100)
            return true;

        if (!coverageComplete || pairs is null || pairs.Count == 0)
        {
            if (costPct > 100 || maxPct < 100)
            {
                error = "Cannot increase flask charge cost or lower flask capacity without complete flask catalog coverage.";
                return false;
            }
            return true;
        }

        foreach (var (baseCost, baseMax) in pairs)
        {
            if (baseCost <= 0 || baseMax <= 0) continue;
            int effCost = ScaleCost(baseCost, costPct);
            int effMax = ScaleCapacity(baseMax, maxPct);
            if (effCost > effMax)
            {
                error = $"Scaled flask charge cost ({effCost}) exceeds scaled capacity ({effMax}) for supported pair {baseCost}/{baseMax}.";
                return false;
            }
        }

        return true;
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

    public static V14ValidationResult Validate(JsonElement raw, bool strict) =>
        ValidateWithPairs(raw, strict, ReadDefaultSupportedPairs);

    public static V14ValidationResult ValidateWithPairs(
        JsonElement raw,
        bool strict,
        Func<(IReadOnlyList<(int Cost, int Max)> Pairs, bool Complete)> pairProvider)
    {
        if (!TryParse(raw, strict, pairProvider, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid flasks configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static FlasksConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, ReadDefaultSupportedPairs, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out FlasksConfig config,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage) =>
        TryParse(raw, strict, ReadDefaultSupportedPairs, out config, out errorStatus, out errorCode, out errorMessage);

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        Func<(IReadOnlyList<(int Cost, int Max)> Pairs, bool Complete)>? pairProvider,
        out FlasksConfig config,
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
                errorMessage = "Flasks config must be a JSON object.";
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
                                errorMessage = $"Unknown flask formula id '{vp.Name}'.";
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

                        var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
                        normalizedInt = Math.Clamp(normalizedInt, min, max);
                        if (normalizedInt == 100) continue;

                        valuesBuilder[spec.Id] = normalizedInt;
                    }
                    break;
            }
        }

        int costPct = valuesBuilder.TryGetValue(ChargesPerUseId, out int cVal) ? cVal : 100;
        int maxPct = valuesBuilder.TryGetValue(MaxChargesId, out int mVal) ? mVal : 100;
        var (pairs, complete) = (pairProvider ?? ReadDefaultSupportedPairs)();

        if (!ValidateChargePairs(costPct, maxPct, pairs, complete, out string? pairErr))
        {
            if (strict)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = pairErr ?? "Scaled flask charge cost exceeds scaled capacity.";
                return false;
            }
            // Non-strict disk fallback: drop offending charge-pair edits while keeping other valid edits intact.
            valuesBuilder.Remove(ChargesPerUseId);
            valuesBuilder.Remove(MaxChargesId);
        }

        config = new FlasksConfig(enabled, valuesBuilder.ToImmutable());
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);

        foreach (var spec in Rows)
        {
            if (!Values.TryGetValue(spec.Id, out int val)) continue;
            if (ru.Count >= 3) break;
            ru.Add($"{spec.LabelRu} {val}%");
            en.Add($"{spec.LabelEn} {val}%");
        }

        if (Values.Count > 3)
        {
            int rest = Values.Count - 3;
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
                TitleRu: "Флаконы и настойки",
                TitleEn: "Flasks and tinctures",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
