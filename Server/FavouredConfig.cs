using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record FavouredAreaRule(string Id, int Percent);

/// <summary>
/// V14-37 Favoured Areas configuration (F-profile section <c>"favoured"</c>).
/// Stores up to 12 unique verified regular Atlas map areas with key-drop chance multipliers (100..200%).
/// </summary>
public sealed record FavouredConfig(
    bool Enabled,
    ImmutableArray<FavouredAreaRule> Areas)
{
    public const string SectionSlug = "favoured";
    public const int MaxAreas = 12;
    public const int MaxIdLength = 128;
    public const int MinPercent = 100;
    public const int MaxPercent = 200;

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "areas" };
    static readonly HashSet<string> AreaKeys = new(StringComparer.Ordinal) { "id", "percent" };

    public static readonly FavouredConfig Default = new(
        Enabled: false,
        Areas: ImmutableArray<FavouredAreaRule>.Empty);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect =>
        Enabled && Areas.Any(static a => a.Percent > MinPercent);

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            w.WritePropertyName("areas");
            w.WriteStartArray();
            foreach (var area in Areas.OrderBy(static a => a.Id, StringComparer.Ordinal))
            {
                w.WriteStartObject();
                w.WriteString("id", area.Id);
                w.WriteNumber("percent", Math.Clamp(area.Percent, MinPercent, MaxPercent));
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? err))
            return V14ValidationResult.Fail(status, code ?? "invalid", err ?? "Invalid Favoured Areas configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static FavouredConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out FavouredConfig config,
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
                errorMessage = "Favoured areas config must be a JSON object.";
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
        var list = new List<FavouredAreaRule>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedEn))
                        enabled = parsedEn;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "areas":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'areas' must be an array.";
                            return false;
                        }
                        break;
                    }
                    if (prop.Value.ValueKind != JsonValueKind.Array)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'areas' must be an array.";
                            return false;
                        }
                        break;
                    }

                    foreach (var el in prop.Value.EnumerateArray())
                    {
                        if (el.ValueKind != JsonValueKind.Object)
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "Each favoured area entry must be a JSON object.";
                                return false;
                            }
                            continue;
                        }
                        if (strict && !V14JsonStrict.CheckAllowedKeys(el, AreaKeys, out string? unknownAreaKey))
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = $"Unexpected area property '{unknownAreaKey}'.";
                            return false;
                        }

                        if (!el.TryGetProperty("id", out var idEl) || !V14JsonStrict.TryGetStrictString(idEl, out string rawId))
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "Each favoured area must have a string 'id'.";
                                return false;
                            }
                            continue;
                        }
                        string id = rawId.Trim();
                        if (id.Length is 0 or > MaxIdLength)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Area 'id' length must be between 1 and {MaxIdLength}.";
                                return false;
                            }
                            continue;
                        }
                        if (!seen.Add(id))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = "Duplicate favoured area entries are not allowed.";
                                return false;
                            }
                            continue;
                        }

                        int percent = MinPercent;
                        if (el.TryGetProperty("percent", out var pctEl))
                        {
                            if (V14JsonStrict.TryGetStrictInt32(pctEl, out int parsedPct))
                            {
                                if (parsedPct is < MinPercent or > MaxPercent)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 422;
                                        errorCode = "range";
                                        errorMessage = $"Area percent must be between {MinPercent} and {MaxPercent}.";
                                        return false;
                                    }
                                    parsedPct = Math.Clamp(parsedPct, MinPercent, MaxPercent);
                                }
                                percent = parsedPct;
                            }
                            else if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Area percent must be an integer between {MinPercent} and {MaxPercent}.";
                                return false;
                            }
                            else if (V14JsonStrict.TryGetStrictDouble(pctEl, out double approx))
                            {
                                percent = Math.Clamp((int)Math.Round(approx, MidpointRounding.AwayFromZero), MinPercent, MaxPercent);
                            }
                        }
                        else if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "Each favoured area must have an integer 'percent'.";
                            return false;
                        }

                        if (list.Count >= MaxAreas)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"At most {MaxAreas} favoured areas are allowed.";
                                return false;
                            }
                            break;
                        }
                        list.Add(new FavouredAreaRule(id, percent));
                    }
                    break;
            }
        }

        list.Sort(static (a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
        config = new FavouredConfig(enabled, list.Count == 0 ? ImmutableArray<FavouredAreaRule>.Empty : [.. list]);
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange(Func<string, string?>? nameResolver = null)
    {
        if (!HasActiveEffect) return null;
        var active = Areas.Where(static a => a.Percent > MinPercent).ToList();
        if (active.Count == 0) return null;

        var ruParts = new List<string>(3);
        var enParts = new List<string>(3);
        for (int i = 0; i < active.Count && i < 2; i++)
        {
            var a = active[i];
            string rawName = nameResolver?.Invoke(a.Id) ?? FormatFallbackAreaLabel(a.Id);
            string safeEn = V14JsonStrict.HasCyrillic(rawName) ? "Area" : rawName;
            string pct = a.Percent.ToString(CultureInfo.InvariantCulture) + "%";
            ruParts.Add($"{rawName} {pct}");
            enParts.Add($"{safeEn} {pct}");
        }
        string extraRu = active.Count > 2 ? $" (+{active.Count - 2})" : "";
        string extraEn = active.Count > 2 ? $" (+{active.Count - 2})" : "";
        string ru = $"Больше ключей в области: {string.Join(", ", ruParts)}{extraRu}";
        string en = $"More keys in area: {string.Join(", ", enParts)}{extraEn}";
        return (ru, en);
    }

    public IReadOnlyList<V14PublicRule> BuildPublicRules(Func<string, string?>? nameResolver = null)
    {
        if (!HasActiveEffect) return [];
        var described = DescribeChange(nameResolver);
        if (described is null) return [];
        return
        [
            new V14PublicRule(
                Slug: SectionSlug,
                TitleRu: "Избранные области",
                TitleEn: "Favoured areas",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }

    static string FormatFallbackAreaLabel(string areaId)
    {
        if (string.IsNullOrWhiteSpace(areaId)) return "Area";
        string trimmed = areaId.Trim();
        if (trimmed.StartsWith("MapWorlds", StringComparison.Ordinal)) trimmed = trimmed[9..];
        else if (trimmed.StartsWith("MapAtlas", StringComparison.Ordinal)) trimmed = trimmed[8..];
        return trimmed.Length > 0 ? trimmed : "Area";
    }
}
