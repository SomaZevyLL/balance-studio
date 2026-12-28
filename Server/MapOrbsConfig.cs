using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-33 Map orbs configuration (F-profile section <c>"maporbs"</c>).
/// Supports Harbinger's Orb (<c>CurrencyUpgradeMapTier</c>) on clean generic map keys T1..T15 (capped by <c>maxTier</c>)
/// and Orb of Horizons (<c>CurrencyRerollMapType</c>) on clean legacy named maps only (blocked on generic keys).
/// </summary>
public sealed record MapOrbsConfig(
    bool Enabled,
    bool Upgrade,
    bool HorizonLegacy,
    int MaxTier)
{
    public const string SectionSlug = "maporbs";
    public const int MinMaxTier = 2;
    public const int MaxMaxTier = 16;
    public const int DefaultMaxTier = 16;

    public const string UpgradeMapTierId = "Metadata/Items/Currency/CurrencyUpgradeMapTier";
    public const string RerollMapTypeId = "Metadata/Items/Currency/CurrencyRerollMapType";
    public const string GenericMapKeyPrefix = "Metadata/Items/Maps/MapKeyTier";

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal)
    {
        "enabled",
        "upgrade",
        "horizonLegacy",
        "maxTier",
    };

    public static readonly MapOrbsConfig Default = new(
        Enabled: false,
        Upgrade: false,
        HorizonLegacy: false,
        MaxTier: DefaultMaxTier);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect => Enabled && (Upgrade || HorizonLegacy);

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            w.WriteBoolean("upgrade", Upgrade);
            w.WriteBoolean("horizonLegacy", HorizonLegacy);
            w.WriteNumber("maxTier", Math.Clamp(MaxTier, MinMaxTier, MaxMaxTier));
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static MapOrbsConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static V14ValidationResult ValidateStatic(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid map orbs configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out MapOrbsConfig config,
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
                errorMessage = "Map orbs configuration must be a JSON object.";
                return false;
            }
            return true;
        }

        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, RootKeys, out string? unknown))
        {
            errorStatus = 400;
            errorCode = "invalid";
            errorMessage = $"Unexpected property '{unknown}'.";
            return false;
        }

        bool enabled = false;
        bool upgrade = false;
        bool horizonLegacy = false;
        int maxTier = DefaultMaxTier;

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

                case "upgrade":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool pu))
                        upgrade = pu;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'upgrade' must be a boolean.";
                        return false;
                    }
                    break;

                case "horizonLegacy":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool ph))
                        horizonLegacy = ph;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'horizonLegacy' must be a boolean.";
                        return false;
                    }
                    break;

                case "maxTier":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = $"'maxTier' must be an integer between {MinMaxTier} and {MaxMaxTier}.";
                            return false;
                        }
                        maxTier = DefaultMaxTier;
                        break;
                    }
                    if (!V14JsonStrict.TryGetStrictInt32(prop.Value, out int parsedMax))
                    {
                        if (strict)
                        {
                            errorStatus = prop.Value.ValueKind == JsonValueKind.Number ? 422 : 400;
                            errorCode = prop.Value.ValueKind == JsonValueKind.Number ? "range" : "invalid";
                            errorMessage = $"'maxTier' must be an integer between {MinMaxTier} and {MaxMaxTier}.";
                            return false;
                        }
                        if (V14JsonStrict.TryGetStrictDouble(prop.Value, out double d))
                            maxTier = Math.Clamp((int)Math.Round(d, MidpointRounding.AwayFromZero), MinMaxTier, MaxMaxTier);
                        break;
                    }
                    if (parsedMax < MinMaxTier || parsedMax > MaxMaxTier)
                    {
                        if (strict)
                        {
                            errorStatus = 422;
                            errorCode = "range";
                            errorMessage = $"'maxTier' must be between {MinMaxTier} and {MaxMaxTier}.";
                            return false;
                        }
                        maxTier = Math.Clamp(parsedMax, MinMaxTier, MaxMaxTier);
                        break;
                    }
                    maxTier = parsedMax;
                    break;
            }
        }

        config = new MapOrbsConfig(enabled, upgrade, horizonLegacy, maxTier);
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ruParts = new List<string>(2);
        var enParts = new List<string>(2);
        if (Upgrade)
        {
            ruParts.Add(string.Format(CultureInfo.InvariantCulture, "повышение ключей до T{0}", MaxTier));
            enParts.Add(string.Format(CultureInfo.InvariantCulture, "upgrade map keys up to T{0}", MaxTier));
        }
        if (HorizonLegacy)
        {
            ruParts.Add("смена старых именных карт");
            enParts.Add("reroll legacy named maps");
        }
        return (string.Join(" · ", ruParts), string.Join(" · ", enParts));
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
                TitleRu: "Сферы карт",
                TitleEn: "Map orbs",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
