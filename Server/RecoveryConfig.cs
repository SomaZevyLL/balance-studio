using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-08 Recovery configuration (F-profile section <c>"recovery"</c>).
/// Owns strictly the 8 ward/energy-shield/leech/recoup/petrified-blood <c>fx_quantities</c> rows.
/// </summary>
public sealed record RecoveryConfig(
    bool Enabled,
    ImmutableDictionary<string, int> Values)
{
    public const string SectionSlug = "recovery";
    public const string SheetRoute = "difficulty/recovery";

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        // Primary: Ward & Energy Shield delays and recharge rate (3)
        new("ward_restoration_delay_seconds", "Задержка оберега", "Ward delay", FormulaMode.Delay, "%"),
        new("energy_shield_recharge_delay_seconds", "Задержка щита", "Shield delay", FormulaMode.Delay, "%"),
        new("energy_shield_recharge_per_minute", "Перезарядка щита", "Shield recharge", FormulaMode.P, "%"),
        // Details: Leech, Recoup & Petrified Blood (5)
        new("leech_max_per_instance", "Предел за одно похищение", "Per instance limit", FormulaMode.P, "%"),
        new("leech_max_per_second", "Предел за секунду", "Per second limit", FormulaMode.P, "%"),
        new("recoup_rate_per_second", "Скорость возврата", "Recoup rate", FormulaMode.P, "%"),
        new("mana_recoup_total", "Возврат маны", "Mana recoup", FormulaMode.P, "%"),
        new("petrified_blood_deferred_loss", "Отложенная потеря", "Deferred loss", FormulaMode.P, "%"),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> GroupById = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["ward_restoration_delay_seconds"] = "primary",
        ["energy_shield_recharge_delay_seconds"] = "primary",
        ["energy_shield_recharge_per_minute"] = "primary",
        ["leech_max_per_instance"] = "leech_recoup",
        ["leech_max_per_second"] = "leech_recoup",
        ["recoup_rate_per_second"] = "leech_recoup",
        ["mana_recoup_total"] = "leech_recoup",
        ["petrified_blood_deferred_loss"] = "leech_recoup",
    };

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values" };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: SheetRoute,
        TitleRu: "Восстановление",
        TitleEn: "Recovery",
        Rows: Rows,
        Presets: Presets);

    public static readonly RecoveryConfig Default = new(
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

        // "Quick start" reduces both delays (ward & shield) to 90%.
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "quick_start",
                TitleRu: "Быстрый старт",
                TitleEn: "Quick start",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["ward_restoration_delay_seconds"] = IntEl(90),
                    ["energy_shield_recharge_delay_seconds"] = IntEl(90),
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

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid recovery configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static RecoveryConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out RecoveryConfig config,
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
                errorMessage = "Recovery config must be a JSON object.";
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
                                errorMessage = $"Unknown recovery formula id '{vp.Name}'.";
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

        config = new RecoveryConfig(enabled, valuesBuilder.ToImmutable());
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
                TitleRu: "Восстановление",
                TitleEn: "Recovery",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
