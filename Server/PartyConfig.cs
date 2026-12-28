using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-22 Party play configuration (F-profile section <c>"party"</c>).
/// Owns strictly the 3 party <c>fx_quantities</c> rows:
/// 2 editable §F templates (<c>party_monster_life_+%</c> in mode <c>I</c>,
/// <c>party_item_quantity_factor</c> in mode <c>B</c>) and 1 read-only <c>R</c> row
/// (<c>progression_party_xp_share</c>). Never alters rarity, unique party bonus, or solo scaling.
/// </summary>
public sealed record PartyConfig(
    bool Enabled,
    ImmutableDictionary<string, int> Values)
{
    public const string SectionSlug = "party";
    public const string SheetRoute = "difficulty/party";
    public const string MonsterLifeId = "party_monster_life_+%";
    public const string ItemQuantityId = "party_item_quantity_factor";
    public const string XpShareId = "progression_party_xp_share";

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        new(MonsterLifeId, "Здоровье врагов", "Monster life", FormulaMode.I, "%"),
        new(ItemQuantityId, "Количество добычи", "Item quantity", FormulaMode.B, "%"),
        new(XpShareId, "Доля опыта", "Experience share", FormulaMode.R, ""),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values" };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: SheetRoute,
        TitleRu: "Групповая игра",
        TitleEn: "Party play",
        Rows: Rows,
        Presets: Presets);

    public static readonly PartyConfig Default = new(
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

        // "Duo" sets party_monster_life_+% = 90 only.
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "duo",
                TitleRu: "Вдвоём",
                TitleEn: "Duo",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    [MonsterLifeId] = IntEl(90),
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
                if (!ById.TryGetValue(id, out var spec) || spec.Mode == FormulaMode.R) continue;
                var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
                int pct = Math.Clamp(Values[id], min, max);
                if (pct == 100) continue;
                w.WriteNumber(id, pct);
            }
            w.WriteEndObject();

            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public IReadOnlyDictionary<string, JsonElement> BuildFormulaValues()
    {
        if (!HasActiveEffect)
            return ImmutableDictionary<string, JsonElement>.Empty;
        var map = new Dictionary<string, JsonElement>(Values.Count, StringComparer.Ordinal);
        foreach (var (id, pct) in Values)
        {
            if (!ById.TryGetValue(id, out var spec) || spec.Mode == FormulaMode.R) continue;
            var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
            int clamped = Math.Clamp(pct, min, max);
            if (clamped != 100)
                map[id] = MakeIntElement(clamped);
        }
        return map;
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid party play configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static PartyConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out PartyConfig config,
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
                errorMessage = "Party play configuration must be a JSON object.";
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
                                errorMessage = $"Unknown party formula id '{vp.Name}'.";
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

                        var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
                        int normalizedInt;
                        if (V14JsonStrict.TryGetStrictInt32(vp.Value, out int iv))
                        {
                            if (iv < min || iv > max)
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Value for '{vp.Name}' must be an integer between {min} and {max}.";
                                    return false;
                                }
                                iv = Math.Clamp(iv, min, max);
                            }
                            normalizedInt = iv;
                        }
                        else if (strict)
                        {
                            errorStatus = 422;
                            errorCode = "range";
                            errorMessage = $"Value for '{vp.Name}' must be an integer between {min} and {max}.";
                            return false;
                        }
                        else if (V14JsonStrict.TryGetStrictDouble(vp.Value, out double approx))
                        {
                            normalizedInt = Math.Clamp((int)Math.Round(approx, MidpointRounding.AwayFromZero), min, max);
                        }
                        else
                        {
                            continue;
                        }

                        if (normalizedInt != 100)
                            valuesBuilder[spec.Id] = normalizedInt;
                    }
                    break;
            }
        }

        config = new PartyConfig(enabled, valuesBuilder.ToImmutable());
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(2);
        var en = new List<string>(2);

        if (Values.TryGetValue(MonsterLifeId, out int lifePct))
        {
            ru.Add($"здоровье врагов {lifePct}%");
            en.Add($"monster life {lifePct}%");
        }
        if (Values.TryGetValue(ItemQuantityId, out int qtyPct))
        {
            ru.Add($"количество добычи {qtyPct}%");
            en.Add($"item quantity {qtyPct}%");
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
                TitleRu: "Групповая игра",
                TitleEn: "Party play",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }

    static JsonElement MakeIntElement(int v)
    {
        using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
        return doc.RootElement.Clone();
    }
}
