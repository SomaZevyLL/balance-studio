using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-41 Economy flows configuration (private F-profile section <c>"flows"</c>).
/// Excluded from presets, guest PatchNotes, and <c>/api/portal/v14/rules</c>.
/// Revisions capture only settings (never runtime ring-buffer counters or account IDs).
/// </summary>
public sealed record EconomyConfig(
    bool Enabled,
    bool Publish,
    int Hours)
{
    public const string SectionSlug = "flows";
    public const int MinHours = 1;
    public const int MaxHours = 168;
    public const int DefaultHours = 24;

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal)
    {
        "enabled",
        "publish",
        "hours",
    };

    public static readonly EconomyConfig Default = new(
        Enabled: false,
        Publish: false,
        Hours: DefaultHours);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect => Enabled;

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            w.WriteBoolean("publish", Publish);
            w.WriteNumber("hours", Math.Clamp(Hours, MinHours, MaxHours));
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? err))
            return V14ValidationResult.Fail(status, code ?? "invalid", err ?? "Invalid economy flows configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static EconomyConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out EconomyConfig config,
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
                errorMessage = "Economy flows configuration must be a JSON object.";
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
        bool publish = false;
        int hours = DefaultHours;

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool pe))
                        enabled = pe;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "publish":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool pp))
                        publish = pp;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'publish' must be a boolean.";
                        return false;
                    }
                    break;

                case "hours":
                    if (V14JsonStrict.TryGetStrictInt32(prop.Value, out int ph))
                    {
                        if (ph is < MinHours or > MaxHours)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"'hours' must be an integer between {MinHours} and {MaxHours}.";
                                return false;
                            }
                            ph = Math.Clamp(ph, MinHours, MaxHours);
                        }
                        hours = ph;
                    }
                    else if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"'hours' must be an integer between {MinHours} and {MaxHours}.";
                        return false;
                    }
                    else if (V14JsonStrict.TryGetStrictDouble(prop.Value, out double approx))
                    {
                        hours = Math.Clamp((int)Math.Round(approx, MidpointRounding.AwayFromZero), MinHours, MaxHours);
                    }
                    break;
            }
        }

        config = new EconomyConfig(enabled, publish, hours);
        return true;
    }
}
