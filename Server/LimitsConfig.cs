using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record LimitsRowSpec(
    string Key,
    string LabelRu,
    string LabelEn,
    string Group,
    double BaseValue,
    double Min,
    double Max,
    bool IsInteger,
    string? ExactLimitKey,
    string? PrefixLimitKey,
    bool AlwaysHasIndividualLimitNote);

/// <summary>
/// V14-21 Character limits and gold auto-pickup configuration (F-profile section <c>"limits"</c>).
/// Manages strictly the 6 writable SystemSettings keys (<c>gold_auto_loot_radius</c>,
/// <c>tattoo_total_limit</c>, <c>tattoo_group_limit</c>, <c>timeless_jewel_limit</c>,
/// <c>impossible_escape_limit</c>, <c>radius_jewel_default_limit</c>) without modifying <see cref="LimitSettings"/>.
/// </summary>
public sealed record LimitsConfig(
    bool Enabled,
    ImmutableDictionary<string, double> Values,
    bool Backpack = false)
{
    public const string SectionSlug = "limits";

    public static readonly IReadOnlyList<LimitsRowSpec> Rows =
    [
        new("gold_auto_loot_radius", "Радиус подбора", "Pickup radius", "gold", 20, 0, 100, IsInteger: false, ExactLimitKey: null, PrefixLimitKey: null, AlwaysHasIndividualLimitNote: false),
        new("tattoo_total_limit", "Всего татуировок", "Total tattoos", "tattoos", 50, 0, 1000, IsInteger: true, ExactLimitKey: "tattoo_total", PrefixLimitKey: null, AlwaysHasIndividualLimitNote: false),
        new("tattoo_group_limit", "Татуировки группы", "Tattoo group", "tattoos", 1, 0, 1000, IsInteger: true, ExactLimitKey: null, PrefixLimitKey: "tattoo:", AlwaysHasIndividualLimitNote: true),
        new("timeless_jewel_limit", "Вневременные самоцветы", "Timeless jewels", "jewels", 1, 0, 1000, IsInteger: true, ExactLimitKey: "timeless_jewel", PrefixLimitKey: null, AlwaysHasIndividualLimitNote: false),
        new("impossible_escape_limit", "Невозможный побег", "Impossible Escape", "jewels", 1, 0, 1000, IsInteger: true, ExactLimitKey: "impossible_escape", PrefixLimitKey: null, AlwaysHasIndividualLimitNote: false),
        new("radius_jewel_default_limit", "Самоцветы с радиусом", "Radius jewels", "jewels", 0, 0, 1000, IsInteger: true, ExactLimitKey: null, PrefixLimitKey: "radius:", AlwaysHasIndividualLimitNote: true),
    ];

    public static readonly IReadOnlyDictionary<string, LimitsRowSpec> ByKey =
        Rows.ToDictionary(r => r.Key, StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values", "backpack" };

    public static readonly LimitsConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, double>.Empty.WithComparers(StringComparer.Ordinal));

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect => Enabled && (Values.Count > 0 || Backpack);

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            if (Backpack) w.WriteBoolean("backpack", true);
            w.WritePropertyName("values");
            w.WriteStartObject();
            foreach (string key in Values.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!ByKey.TryGetValue(key, out var spec)) continue;
                double val = Values[key];
                if (!double.IsFinite(val)) continue;
                if (spec.IsInteger)
                    w.WriteNumber(key, (int)Math.Round(val, MidpointRounding.AwayFromZero));
                else
                    w.WriteNumber(key, Math.Round(val, 2, MidpointRounding.AwayFromZero));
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
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid character limits configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static LimitsConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out LimitsConfig config,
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
                errorMessage = "Character limits config must be a JSON object.";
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
        bool backpack = false;
        var valuesBuilder = ImmutableDictionary.CreateBuilder<string, double>(StringComparer.Ordinal);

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

                case "backpack":
                    if (!V14JsonStrict.TryGetStrictBool(prop.Value, out backpack) && strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'backpack' must be a boolean.";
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
                        if (!ByKey.TryGetValue(vp.Name, out var spec))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Key '{vp.Name}' is not accepted by character limits settings.";
                                return false;
                            }
                            continue;
                        }

                        if (vp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            continue;

                        if (vp.Value.ValueKind != JsonValueKind.Number)
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = $"Setting '{vp.Name}' must be a numeric value.";
                                return false;
                            }
                            continue;
                        }

                        double normalizedVal;
                        if (spec.IsInteger)
                        {
                            if (V14JsonStrict.TryGetStrictInt32(vp.Value, out int iv))
                            {
                                if (iv < spec.Min || iv > spec.Max)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 422;
                                        errorCode = "range";
                                        errorMessage = $"Setting '{vp.Name}' must be an integer between {spec.Min} and {spec.Max}.";
                                        return false;
                                    }
                                    iv = (int)Math.Clamp(iv, spec.Min, spec.Max);
                                }
                                normalizedVal = iv;
                            }
                            else if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Setting '{vp.Name}' must be an integer between {spec.Min} and {spec.Max}.";
                                return false;
                            }
                            else if (V14JsonStrict.TryGetStrictDouble(vp.Value, out double approx))
                            {
                                normalizedVal = Math.Clamp(Math.Round(approx, MidpointRounding.AwayFromZero), spec.Min, spec.Max);
                            }
                            else
                            {
                                continue;
                            }
                        }
                        else
                        {
                            if (!V14JsonStrict.TryGetStrictDouble(vp.Value, out double dv))
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Setting '{vp.Name}' must be a finite number between {spec.Min} and {spec.Max}.";
                                    return false;
                                }
                                continue;
                            }
                            if (dv < spec.Min || dv > spec.Max)
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Setting '{vp.Name}' must be between {spec.Min} and {spec.Max}.";
                                    return false;
                                }
                                dv = Math.Clamp(dv, spec.Min, spec.Max);
                            }
                            normalizedVal = Math.Round(dv, 2, MidpointRounding.AwayFromZero);
                        }

                        if (Math.Abs(normalizedVal - spec.BaseValue) > 1e-9)
                            valuesBuilder[spec.Key] = normalizedVal;
                    }
                    break;
            }
        }

        config = new LimitsConfig(Enabled: enabled, Values: valuesBuilder.ToImmutable(), Backpack: backpack);
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);

        if (Backpack)
        {
            ru.Add("рюкзак +20 ячеек");
            en.Add("backpack +20 slots");
        }
        if (Values.TryGetValue("gold_auto_loot_radius", out double radius))
        {
            if (radius <= 0)
            {
                ru.Add("золото выкл.");
                en.Add("gold off");
            }
            else
            {
                string s = radius.ToString("0.##", CultureInfo.InvariantCulture);
                ru.Add($"золото {s}");
                en.Add($"gold {s}");
            }
        }

        if (Values.TryGetValue("tattoo_total_limit", out double tot))
        {
            int iv = (int)Math.Round(tot, MidpointRounding.AwayFromZero);
            ru.Add(iv == 0 ? "тату без лимита" : $"тату {iv}");
            en.Add(iv == 0 ? "tattoos unlimited" : $"tattoos {iv}");
        }

        if (Values.TryGetValue("tattoo_group_limit", out double grp))
        {
            int iv = (int)Math.Round(grp, MidpointRounding.AwayFromZero);
            ru.Add(iv == 0 ? "группа без лимита" : $"группа тату {iv}");
            en.Add(iv == 0 ? "group unlimited" : $"tattoo group {iv}");
        }

        int jewelChanged = 0;
        string? singleJewelRu = null;
        string? singleJewelEn = null;

        if (Values.TryGetValue("timeless_jewel_limit", out double tl))
        {
            int iv = (int)Math.Round(tl, MidpointRounding.AwayFromZero);
            jewelChanged++;
            singleJewelRu = iv == 0 ? "вневрем. без лимита" : $"вневрем. {iv}";
            singleJewelEn = iv == 0 ? "timeless unlimited" : $"timeless {iv}";
        }
        if (Values.TryGetValue("impossible_escape_limit", out double ie))
        {
            int iv = (int)Math.Round(ie, MidpointRounding.AwayFromZero);
            jewelChanged++;
            singleJewelRu = iv == 0 ? "побег без лимита" : $"побег {iv}";
            singleJewelEn = iv == 0 ? "escape unlimited" : $"escape {iv}";
        }
        if (Values.TryGetValue("radius_jewel_default_limit", out double rj))
        {
            int iv = (int)Math.Round(rj, MidpointRounding.AwayFromZero);
            jewelChanged++;
            singleJewelRu = $"радиусные {iv}";
            singleJewelEn = $"radius jewels {iv}";
        }

        if (jewelChanged == 1 && singleJewelRu is not null && singleJewelEn is not null)
        {
            ru.Add(singleJewelRu);
            en.Add(singleJewelEn);
        }
        else if (jewelChanged > 1)
        {
            ru.Add($"самоцветы +{jewelChanged}");
            en.Add($"jewels +{jewelChanged}");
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
                TitleRu: "Лимиты персонажа и золото",
                TitleEn: "Character limits and gold",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
