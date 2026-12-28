using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record CardRuleConfig(
    string CardId,
    string AreaId,
    int MinTier,
    int ChanceBps,
    string? RewardBase,
    int Count);

/// <summary>
/// V14-42 Divination cards configuration (F-profile section <c>"cards"</c>).
/// Defines additive area drop rules (exact areaId, minTier, chanceBps 0..100 = 0..1%)
/// and optional separate full-stack bonus vendor exchange rules restricted to the 7 V14-35 currency bases.
/// </summary>
public sealed record CardsConfig(
    bool Enabled,
    ImmutableArray<CardRuleConfig> Rules)
{
    public const string SectionSlug = "cards";
    public const int MaxRules = 32;
    public const int MaxCardIdLength = 180;
    public const int MaxAreaIdLength = 128;
    public const int MinTierBound = 1;
    public const int MaxTierBound = 16;
    public const int MinChanceBps = 0;
    public const int MaxChanceBps = 100;
    public const int MinCount = 1;

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "rules" };
    static readonly HashSet<string> RuleKeys = new(StringComparer.Ordinal)
    {
        "cardId",
        "areaId",
        "minTier",
        "chanceBps",
        "rewardBase",
        "count",
    };

    public static readonly CardsConfig Default = new(
        Enabled: false,
        Rules: ImmutableArray<CardRuleConfig>.Empty);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect =>
        Enabled && Rules.Any(static r => r.ChanceBps > 0 || r.RewardBase is not null);

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            w.WritePropertyName("rules");
            w.WriteStartArray();
            foreach (var r in Rules
                .OrderBy(static x => x.CardId, StringComparer.Ordinal)
                .ThenBy(static x => x.AreaId, StringComparer.Ordinal))
            {
                w.WriteStartObject();
                w.WriteString("cardId", r.CardId);
                w.WriteString("areaId", r.AreaId);
                w.WriteNumber("minTier", Math.Clamp(r.MinTier, MinTierBound, MaxTierBound));
                w.WriteNumber("chanceBps", Math.Clamp(r.ChanceBps, MinChanceBps, MaxChanceBps));
                if (r.RewardBase is not null)
                    w.WriteString("rewardBase", r.RewardBase);
                else
                    w.WriteNull("rewardBase");
                w.WriteNumber("count", Math.Max(MinCount, r.Count));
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
        if (!TryParse(raw, strict, catalog: null, out var cfg, out int status, out string? code, out string? err))
            return V14ValidationResult.Fail(status, code ?? "invalid", err ?? "Invalid divination cards configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static CardsConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, catalog: null, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        ItemCatalog? catalog,
        out CardsConfig config,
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
                errorMessage = "Divination cards configuration must be a JSON object.";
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
        var rules = new List<CardRuleConfig>();
        var seenPairs = new HashSet<(string CardId, string AreaId)>();
        var exchangeByCard = new Dictionary<string, (string RewardBase, int Count)>(StringComparer.Ordinal);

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

                case "rules":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'rules' must be an array.";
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
                            errorMessage = "'rules' must be an array.";
                            return false;
                        }
                        break;
                    }

                    foreach (var el in prop.Value.EnumerateArray())
                    {
                        if (rules.Count >= MaxRules)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"At most {MaxRules} divination card rules are allowed.";
                                return false;
                            }
                            break;
                        }

                        if (!TryParseRule(el, strict, catalog, out var rule, out int rs, out string? rc, out string? rm))
                        {
                            if (strict)
                            {
                                errorStatus = rs;
                                errorCode = rc;
                                errorMessage = rm;
                                return false;
                            }
                            continue;
                        }

                        if (!seenPairs.Add((rule.CardId, rule.AreaId)))
                        {
                            if (strict)
                            {
                                errorStatus = 409;
                                errorCode = "conflict";
                                errorMessage = "Duplicate (cardId, areaId) rule pair is not allowed.";
                                return false;
                            }
                            continue;
                        }

                        if (rule.RewardBase is not null)
                        {
                            if (exchangeByCard.TryGetValue(rule.CardId, out var prevEx))
                            {
                                if (!string.Equals(prevEx.RewardBase, rule.RewardBase, StringComparison.Ordinal)
                                    || prevEx.Count != rule.Count)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 409;
                                        errorCode = "conflict";
                                        errorMessage = "A card may define only one bonus exchange recipe across areas.";
                                        return false;
                                    }
                                    continue;
                                }
                            }
                            else
                            {
                                exchangeByCard[rule.CardId] = (rule.RewardBase, rule.Count);
                            }
                        }

                        rules.Add(rule);
                    }
                    break;
            }
        }

        rules.Sort(static (a, b) =>
        {
            int c = StringComparer.Ordinal.Compare(a.CardId, b.CardId);
            return c != 0 ? c : StringComparer.Ordinal.Compare(a.AreaId, b.AreaId);
        });
        config = new CardsConfig(enabled, rules.Count == 0 ? ImmutableArray<CardRuleConfig>.Empty : [.. rules]);
        return true;
    }

    static bool TryParseRule(
        JsonElement el,
        bool strict,
        ItemCatalog? catalog,
        out CardRuleConfig rule,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        rule = default!;
        errorStatus = 400;
        errorCode = "invalid";
        errorMessage = "Invalid divination card rule.";

        if (el.ValueKind != JsonValueKind.Object)
            return false;

        if (strict && !V14JsonStrict.CheckAllowedKeys(el, RuleKeys, out string? unknown))
        {
            errorMessage = $"Unexpected property '{unknown}' in card rule.";
            return false;
        }

        if (!el.TryGetProperty("cardId", out var cidEl) || !V14JsonStrict.TryGetStrictString(cidEl, out string rawCardId))
        {
            errorMessage = "Card rule requires string 'cardId'.";
            return false;
        }
        string cardId = rawCardId.Trim();
        if (cardId.Length is 0 or > MaxCardIdLength)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"Card 'cardId' length must be between 1 and {MaxCardIdLength}.";
            return false;
        }
        if (strict && IsRetiredSafe(cardId))
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = "Retired divination cards cannot be used.";
            return false;
        }

        if (!el.TryGetProperty("areaId", out var aidEl) || !V14JsonStrict.TryGetStrictString(aidEl, out string rawAreaId))
        {
            errorMessage = "Card rule requires string 'areaId'.";
            return false;
        }
        string areaId = rawAreaId.Trim();
        if (areaId.Length is 0 or > MaxAreaIdLength)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"Card 'areaId' length must be between 1 and {MaxAreaIdLength}.";
            return false;
        }

        int minTier = MinTierBound;
        if (el.TryGetProperty("minTier", out var tierEl))
        {
            if (!V14JsonStrict.TryGetStrictInt32(tierEl, out int parsedTier))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Card 'minTier' must be an integer between {MinTierBound} and {MaxTierBound}.";
                    return false;
                }
            }
            else if (parsedTier is < MinTierBound or > MaxTierBound)
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Card 'minTier' must be between {MinTierBound} and {MaxTierBound}.";
                    return false;
                }
                minTier = Math.Clamp(parsedTier, MinTierBound, MaxTierBound);
            }
            else
            {
                minTier = parsedTier;
            }
        }
        else if (strict)
        {
            errorMessage = "Card rule requires integer 'minTier'.";
            return false;
        }

        int chanceBps = 0;
        if (el.TryGetProperty("chanceBps", out var bpsEl))
        {
            if (!V14JsonStrict.TryGetStrictInt32(bpsEl, out int parsedBps))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Card 'chanceBps' must be an integer between {MinChanceBps} and {MaxChanceBps}.";
                    return false;
                }
            }
            else if (parsedBps is < MinChanceBps or > MaxChanceBps)
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Card 'chanceBps' must be between {MinChanceBps} and {MaxChanceBps}.";
                    return false;
                }
                chanceBps = Math.Clamp(parsedBps, MinChanceBps, MaxChanceBps);
            }
            else
            {
                chanceBps = parsedBps;
            }
        }
        else if (strict)
        {
            errorMessage = "Card rule requires integer 'chanceBps'.";
            return false;
        }

        string? rewardBase = null;
        if (el.TryGetProperty("rewardBase", out var rbEl) && rbEl.ValueKind != JsonValueKind.Null)
        {
            if (!V14JsonStrict.TryGetStrictString(rbEl, out string rawReward))
            {
                errorMessage = "Card 'rewardBase' must be null or a string.";
                return false;
            }
            string cleanReward = rawReward.Trim();
            if (cleanReward.Length > 0)
            {
                if (!RecipesConfig.IsAllowedBaseId(cleanReward))
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Reward base '{cleanReward}' is not in the allowed currency whitelist.";
                    return false;
                }
                if (IsRetiredSafe(cleanReward))
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Reward base '{cleanReward}' is retired and cannot be used.";
                    return false;
                }
                if (catalog is not null && catalog.ById(cleanReward) is not { Supported: true })
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Reward base '{cleanReward}' is missing or unsupported.";
                    return false;
                }
                rewardBase = cleanReward;
            }
        }

        int maxStack = RecipesConfig.MaxOutputCountFallback;
        if (rewardBase is not null && catalog?.ById(rewardBase) is { Supported: true } rbt)
            maxStack = Math.Max(1, (int)rbt.MaxStack);

        int count = MinCount;
        if (el.TryGetProperty("count", out var cntEl))
        {
            if (!V14JsonStrict.TryGetStrictInt32(cntEl, out int parsedCount))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Card 'count' must be an integer between {MinCount} and {maxStack}.";
                    return false;
                }
            }
            else if (parsedCount < MinCount || parsedCount > maxStack)
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = $"Card 'count' must be between {MinCount} and {maxStack}.";
                    return false;
                }
                count = Math.Clamp(parsedCount, MinCount, maxStack);
            }
            else
            {
                count = parsedCount;
            }
        }
        else if (strict && rewardBase is not null)
        {
            errorMessage = "Card rule with 'rewardBase' requires integer 'count'.";
            return false;
        }

        rule = new CardRuleConfig(cardId, areaId, minTier, chanceBps, rewardBase, count);
        return true;
    }

    static bool IsRetiredSafe(string id)
    {
        try { return ItemDrops.IsRetired(id); }
        catch { return false; }
    }

    public (string DetailRu, string DetailEn)? DescribeChange(Func<string, string?>? cardNameResolver = null)
    {
        if (!HasActiveEffect) return null;
        int dropCount = Rules.Count(static r => r.ChanceBps > 0);
        int exCount = Rules.Where(static r => r.RewardBase is not null).Select(static r => r.CardId).Distinct(StringComparer.Ordinal).Count();
        var ruParts = new List<string>(2);
        var enParts = new List<string>(2);
        if (dropCount > 0)
        {
            ruParts.Add($"правил дропа: {dropCount}");
            enParts.Add($"drop rules: {dropCount}");
        }
        if (exCount > 0)
        {
            ruParts.Add($"доп. обменов: {exCount}");
            enParts.Add($"bonus exchanges: {exCount}");
        }
        if (ruParts.Count == 0) return null;
        _ = cardNameResolver;
        return (string.Join(" · ", ruParts), string.Join(" · ", enParts));
    }

    public IReadOnlyList<V14PublicRule> BuildPublicRules(Func<string, string?>? cardNameResolver = null)
    {
        if (!HasActiveEffect) return [];
        var described = DescribeChange(cardNameResolver);
        if (described is null) return [];
        return
        [
            new V14PublicRule(
                Slug: SectionSlug,
                TitleRu: "Карточки гадания",
                TitleEn: "Divination cards",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
