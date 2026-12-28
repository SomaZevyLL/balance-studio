using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-38 Map device rules configuration (F-profile section <c>"kirac"</c>).
/// Applies one free enhancement (shrines/boxes/pack) within a tier range, independent map-mod guards
/// (no regen / no ES recharge), and a Monster Onslaught speed delta across all areas with the stat.
/// </summary>
public sealed record KiracConfig(
    bool Enabled,
    string Effect,
    int Amount,
    int MinTier,
    int MaxTier,
    bool BlockNoRegen,
    bool BlockNoEsRecharge,
    int OnslaughtPct)
{
    public const string SectionSlug = "kirac";
    public const int MinTierBound = 1;
    public const int MaxTierBound = 16;
    public const int MaxCountAmount = 3;
    public const int MaxPackAmount = 20;
    public const int OnslaughtBase = 20;
    public const int MinOnslaught = 0;
    public const int MaxOnslaught = 40;

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal)
    {
        "enabled", "effect", "amount", "minTier", "maxTier",
        "blockNoRegen", "blockNoEsRecharge", "onslaughtPct"
    };

    static readonly HashSet<string> AllowedEffects = new(StringComparer.Ordinal)
    {
        "none", "shrines", "boxes", "pack"
    };

    public static readonly KiracConfig Default = new(
        Enabled: false,
        Effect: "none",
        Amount: 0,
        MinTier: MinTierBound,
        MaxTier: MaxTierBound,
        BlockNoRegen: false,
        BlockNoEsRecharge: false,
        OnslaughtPct: OnslaughtBase);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasBonusEffect => Enabled && Effect != "none" && Amount > 0;
    public bool HasOpeningHookEffect => Enabled && (HasBonusEffect || BlockNoRegen || BlockNoEsRecharge);
    public bool HasOnslaughtOverride => Enabled && OnslaughtPct != OnslaughtBase;
    public bool HasActiveEffect => HasOpeningHookEffect || HasOnslaughtOverride;

    public static int MaxAmountFor(string effect) => effect switch
    {
        "shrines" or "boxes" => MaxCountAmount,
        "pack" => MaxPackAmount,
        _ => 0,
    };

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            w.WriteString("effect", Effect);
            w.WriteNumber("amount", Amount);
            w.WriteNumber("minTier", MinTier);
            w.WriteNumber("maxTier", MaxTier);
            w.WriteBoolean("blockNoRegen", BlockNoRegen);
            w.WriteBoolean("blockNoEsRecharge", BlockNoEsRecharge);
            w.WriteNumber("onslaughtPct", OnslaughtPct);
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? err))
            return V14ValidationResult.Fail(status, code ?? "invalid", err ?? "Invalid map device rules configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static KiracConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out KiracConfig config,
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
                errorMessage = "Map device rules config must be a JSON object.";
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
        string effect = "none";
        int amount = 0;
        int minTier = MinTierBound;
        int maxTier = MaxTierBound;
        bool blockNoRegen = false;
        bool blockNoEsRecharge = false;
        int onslaughtPct = OnslaughtBase;

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedEn))
                        enabled = parsedEn;
                    else if (strict)
                    {
                        errorStatus = 400; errorCode = "invalid"; errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "effect":
                    if (V14JsonStrict.TryGetStrictString(prop.Value, out string parsedEff))
                    {
                        string norm = parsedEff.Trim().ToLowerInvariant();
                        if (!AllowedEffects.Contains(norm))
                        {
                            if (strict)
                            {
                                errorStatus = 422; errorCode = "range"; errorMessage = $"Unknown map device effect '{parsedEff}'.";
                                return false;
                            }
                            norm = "none";
                        }
                        effect = norm;
                    }
                    else if (strict)
                    {
                        errorStatus = 400; errorCode = "invalid"; errorMessage = "'effect' must be a string.";
                        return false;
                    }
                    break;

                case "amount":
                    if (TryParseInt(prop.Value, strict, "amount", out int parsedAmt, out errorStatus, out errorCode, out errorMessage))
                        amount = parsedAmt;
                    else
                        return false;
                    break;

                case "minTier":
                    if (TryParseInt(prop.Value, strict, "minTier", out int parsedMin, out errorStatus, out errorCode, out errorMessage))
                        minTier = parsedMin;
                    else
                        return false;
                    break;

                case "maxTier":
                    if (TryParseInt(prop.Value, strict, "maxTier", out int parsedMax, out errorStatus, out errorCode, out errorMessage))
                        maxTier = parsedMax;
                    else
                        return false;
                    break;

                case "blockNoRegen":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedNoRegen))
                        blockNoRegen = parsedNoRegen;
                    else if (strict)
                    {
                        errorStatus = 400; errorCode = "invalid"; errorMessage = "'blockNoRegen' must be a boolean.";
                        return false;
                    }
                    break;

                case "blockNoEsRecharge":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedNoEs))
                        blockNoEsRecharge = parsedNoEs;
                    else if (strict)
                    {
                        errorStatus = 400; errorCode = "invalid"; errorMessage = "'blockNoEsRecharge' must be a boolean.";
                        return false;
                    }
                    break;

                case "onslaughtPct":
                    if (TryParseInt(prop.Value, strict, "onslaughtPct", out int parsedOns, out errorStatus, out errorCode, out errorMessage))
                        onslaughtPct = parsedOns;
                    else
                        return false;
                    break;
            }
        }

        // Validate/normalize ranges
        if (minTier is < MinTierBound or > MaxTierBound)
        {
            if (strict)
            {
                errorStatus = 422; errorCode = "range";
                errorMessage = $"'minTier' must be between {MinTierBound} and {MaxTierBound}.";
                return false;
            }
            minTier = Math.Clamp(minTier, MinTierBound, MaxTierBound);
        }
        if (maxTier is < MinTierBound or > MaxTierBound)
        {
            if (strict)
            {
                errorStatus = 422; errorCode = "range";
                errorMessage = $"'maxTier' must be between {MinTierBound} and {MaxTierBound}.";
                return false;
            }
            maxTier = Math.Clamp(maxTier, MinTierBound, MaxTierBound);
        }
        if (minTier > maxTier)
        {
            if (strict)
            {
                errorStatus = 422; errorCode = "range";
                errorMessage = "'minTier' must be less than or equal to 'maxTier'.";
                return false;
            }
            (minTier, maxTier) = (maxTier, minTier);
        }

        int maxAmt = MaxAmountFor(effect);
        if (amount < 0 || amount > maxAmt)
        {
            if (strict)
            {
                errorStatus = 422; errorCode = "range";
                errorMessage = effect == "none"
                    ? "'amount' must be 0 when effect is 'none'."
                    : $"'amount' for '{effect}' must be between 0 and {maxAmt}.";
                return false;
            }
            amount = Math.Clamp(amount, 0, maxAmt);
        }

        if (onslaughtPct is < MinOnslaught or > MaxOnslaught)
        {
            if (strict)
            {
                errorStatus = 422; errorCode = "range";
                errorMessage = $"'onslaughtPct' must be between {MinOnslaught} and {MaxOnslaught}.";
                return false;
            }
            onslaughtPct = Math.Clamp(onslaughtPct, MinOnslaught, MaxOnslaught);
        }

        config = new KiracConfig(enabled, effect, amount, minTier, maxTier, blockNoRegen, blockNoEsRecharge, onslaughtPct);
        return true;
    }

    static bool TryParseInt(
        JsonElement el,
        bool strict,
        string name,
        out int value,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        value = 0;
        errorStatus = 400;
        errorCode = null;
        errorMessage = null;

        if (el.ValueKind == JsonValueKind.Number && V14JsonStrict.TryGetStrictInt32(el, out value))
            return true;

        if (strict)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"'{name}' must be an integer.";
            return false;
        }
        if (V14JsonStrict.TryGetStrictDouble(el, out double approx))
        {
            value = (int)Math.Round(approx, MidpointRounding.AwayFromZero);
            return true;
        }
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);
        if (HasBonusEffect)
        {
            string tier = $"T{MinTier}–T{MaxTier}";
            string amt = Amount.ToString(CultureInfo.InvariantCulture);
            switch (Effect)
            {
                case "shrines":
                    ru.Add($"Святилища +{amt} ({tier})");
                    en.Add($"Shrines +{amt} ({tier})");
                    break;
                case "boxes":
                    ru.Add($"Ларцы +{amt} ({tier})");
                    en.Add($"Strongboxes +{amt} ({tier})");
                    break;
                case "pack":
                    ru.Add($"Размер групп +{amt}% ({tier})");
                    en.Add($"Pack size +{amt}% ({tier})");
                    break;
            }
        }
        if (BlockNoRegen)
        {
            ru.Add("Запрет без регенерации");
            en.Add("Block no regeneration");
        }
        if (BlockNoEsRecharge)
        {
            ru.Add("Запрет без перезарядки щита");
            en.Add("Block no ES recharge");
        }
        if (HasOnslaughtOverride)
        {
            string pct = OnslaughtPct.ToString(CultureInfo.InvariantCulture) + "%";
            ru.Add($"Натиск {pct}");
            en.Add($"Onslaught {pct}");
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
                TitleRu: "Правила устройства карт",
                TitleEn: "Map device rules",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
