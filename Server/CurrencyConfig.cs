using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-32 Currency usage rules configuration (F-profile section <c>"currency"</c>).
/// Allows denying specific currency groups and enabling six-link protection through the
/// gateway <c>GameEvents.CurrencyRefusal</c> hook (shared by preview and real use).
/// </summary>
public sealed record CurrencyConfig(
    bool Enabled,
    ImmutableArray<string> Deny,
    bool ProtectSixLink,
    bool EnableSkillCoinReroll = false)
{
    public const string SectionSlug = "currency";

    public const string GroupEldritch = "eldritch";
    public const string GroupConflict = "conflict";
    public const string GroupDominance = "dominance";
    public const string GroupFracture = "fracture";
    public const string GroupMist = "mist";
    public const string GroupTainted = "tainted";
    public const string GroupVolatile = "volatile";
    public const string GroupVaalFlask = "vaalFlask";
    public const string GroupVaalMap = "vaalMap";

    public const string EternalOrbId = "Metadata/Items/Currency/CurrencyImprintOrb";

    public sealed record GroupDescriptor(
        string Key,
        string Category,
        string LabelRu,
        string LabelEn,
        string DescRu,
        string DescEn,
        ImmutableArray<string> MemberIds);

    public static readonly ImmutableArray<GroupDescriptor> Groups =
    [
        new(
            GroupEldritch,
            "main",
            "Влияние",
            "Eldritch",
            "Четыре иххора, четыре угля и три сферы Элдрича",
            "Four Ichors, four Embers and three Eldritch orbs",
            [
                CurrencyEffects.LesserEldritchIchor,
                CurrencyEffects.GreaterEldritchIchor,
                CurrencyEffects.GrandEldritchIchor,
                CurrencyEffects.ExceptionalEldritchIchor,
                CurrencyEffects.LesserEldritchEmber,
                CurrencyEffects.GreaterEldritchEmber,
                CurrencyEffects.GrandEldritchEmber,
                CurrencyEffects.ExceptionalEldritchEmber,
                CurrencyEffects.EldritchChaosOrb,
                CurrencyEffects.EldritchExaltedOrb,
                CurrencyEffects.EldritchAnnulmentOrb,
            ]),
        new(
            GroupConflict,
            "main",
            "Конфликт",
            "Conflict",
            "Сфера конфликта для собственных свойств Элдрича",
            "Orb of Conflict for Eldritch implicits",
            [CurrencyEffects.OrbOfConflict]),
        new(
            GroupDominance,
            "main",
            "Господство",
            "Dominance",
            "Сфера господства для свойств влияния",
            "Orb of Dominance for influenced modifiers",
            [CurrencyEffects.OrbOfDominance]),
        new(
            GroupFracture,
            "main",
            "Раскол",
            "Fracture",
            "Сфера раскола для закрепления случайного свойства",
            "Fracturing Orb to fracture a random modifier",
            [CurrencyEffects.FracturingOrb]),
        new(
            GroupMist,
            "main",
            "Отражающий туман",
            "Reflecting Mist",
            "Создаёт две отражённые копии без перехвата успеха",
            "Creates two reflected copies without intercepting success",
            [CurrencyEffects.ReflectingMist]),
        new(
            GroupTainted,
            "second",
            "Искажённая валюта",
            "Tainted currency",
            "Валюта для осквернённых предметов",
            "Currency for corrupted items",
            [
                CurrencyEffects.TaintedChaosOrb,
                CurrencyEffects.TaintedExaltedOrb,
                CurrencyEffects.TaintedChromaticOrb,
                CurrencyEffects.TaintedOrbOfFusing,
                CurrencyEffects.TaintedJewellersOrb,
                CurrencyEffects.TaintedArmourersScrap,
                CurrencyEffects.TaintedBlacksmithsWhetstone,
                CurrencyEffects.TaintedCatalyst,
                CurrencyEffects.TaintedMythicOrb,
                CurrencyEffects.TaintedDivineTeardrop,
            ]),
        new(
            GroupVolatile,
            "more",
            "Нестабильная сфера",
            "Volatile Vaal Orb",
            "Нестабильная сфера Ваал для уникальной экипировки",
            "Volatile Vaal Orb for unique equipment",
            [VaalCorruption.VolatileOrb]),
        new(
            GroupVaalFlask,
            "more",
            "Флаконы",
            "Flasks",
            "Применение обычной Сферы Ваал к флаконам",
            "Regular Vaal Orb applied to flasks",
            [CurrencyEffects.VaalOrb]),
        new(
            GroupVaalMap,
            "more",
            "Карты",
            "Maps",
            "Применение обычной Сферы Ваал к картам",
            "Regular Vaal Orb applied to maps",
            [CurrencyEffects.VaalOrb]),
    ];

    public static readonly ImmutableDictionary<string, GroupDescriptor> GroupByKey =
        Groups.ToImmutableDictionary(g => g.Key, StringComparer.Ordinal);

    public static readonly ImmutableArray<string> SixLinkProtectedIds =
    [
        CurrencyEffects.OrbOfFusing,
        CurrencyEffects.JewellersOrb,
        CurrencyEffects.TaintedOrbOfFusing,
        CurrencyEffects.TaintedJewellersOrb,
        CurrencyEffects.OrbOfBinding,
        CurrencyEffects.VaalOrb,
        VaalCorruption.AltarCorrupt,
        VaalCorruption.TempleCorrupt,
        VaalCorruption.DjinnOrb,
        VaalCorruption.VolatileOrb,
    ];

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal)
    {
        "enabled",
        "deny",
        "protectSixLink",
        "enableSkillCoinReroll",
    };

    static readonly ImmutableArray<string> CanonicalGroupOrder =
        [.. Groups.Select(g => g.Key)];

    public static readonly CurrencyConfig Default = new(
        Enabled: false,
        Deny: ImmutableArray<string>.Empty,
        ProtectSixLink: false);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasRefusals => Enabled && (Deny.Length > 0 || ProtectSixLink);
    public bool HasActiveEffect => HasRefusals || Enabled && EnableSkillCoinReroll;

    // The canonical section has four fixed keys. No JSON reparsing, delegate or allocation on CurrencyUse.
    internal static bool SkillCoinsEnabled(BalanceSnapshot snapshot) =>
        snapshot.EffectiveV14.Sections.TryGetValue(SectionSlug, out var section)
        && section.ValueKind == JsonValueKind.Object
        && section.TryGetProperty("enabled"u8, out var enabled) && enabled.ValueKind == JsonValueKind.True
        && section.TryGetProperty("enableSkillCoinReroll"u8, out var coins) && coins.ValueKind == JsonValueKind.True;

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);

            w.WritePropertyName("deny");
            w.WriteStartArray();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string g in Deny)
                seen.Add(g);
            foreach (string key in CanonicalGroupOrder)
            {
                if (seen.Contains(key))
                    w.WriteStringValue(key);
            }
            w.WriteEndArray();

            w.WriteBoolean("protectSixLink", ProtectSixLink);
            if (EnableSkillCoinReroll) w.WriteBoolean("enableSkillCoinReroll", true);
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static CurrencyConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static V14ValidationResult ValidateStatic(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid currency permissions configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out CurrencyConfig config,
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
                errorMessage = "Currency permissions configuration must be a JSON object.";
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
        bool protectSixLink = false;
        bool skillCoins = false;
        var seenDeny = new HashSet<string>(StringComparer.Ordinal);

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedEnabled))
                    {
                        enabled = parsedEnabled;
                    }
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "enableSkillCoinReroll":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedCoins))
                        skillCoins = parsedCoins;
                    else if (strict)
                    {
                        errorCode = "invalid";
                        errorMessage = "'enableSkillCoinReroll' must be a boolean.";
                        return false;
                    }
                    break;

                case "protectSixLink":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedSix))
                    {
                        protectSixLink = parsedSix;
                    }
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'protectSixLink' must be a boolean.";
                        return false;
                    }
                    break;

                case "deny":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'deny' must be an array of currency group keys.";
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
                            errorMessage = "'deny' must be an array of currency group keys.";
                            return false;
                        }
                        break;
                    }
                    foreach (var el in prop.Value.EnumerateArray())
                    {
                        if (!V14JsonStrict.TryGetStrictString(el, out string groupKey))
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "Each entry in 'deny' must be a string.";
                                return false;
                            }
                            continue;
                        }
                        if (!GroupByKey.ContainsKey(groupKey))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Unknown currency group '{groupKey}'.";
                                return false;
                            }
                            continue;
                        }
                        if (!seenDeny.Add(groupKey) && strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = $"Duplicate currency group '{groupKey}' in 'deny'.";
                            return false;
                        }
                    }
                    break;
            }
        }

        var orderedDeny = ImmutableArray.CreateBuilder<string>(seenDeny.Count);
        foreach (string key in CanonicalGroupOrder)
        {
            if (seenDeny.Contains(key))
                orderedDeny.Add(key);
        }

        config = new CurrencyConfig(enabled, orderedDeny.ToImmutable(), protectSixLink, skillCoins);
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ruParts = new List<string>(2);
        var enParts = new List<string>(2);
        if (Deny.Length > 0)
        {
            var ruNames = Deny.Select(k => GroupByKey[k].LabelRu);
            var enNames = Deny.Select(k => GroupByKey[k].LabelEn);
            ruParts.Add($"запрещено: {string.Join(", ", ruNames)}");
            enParts.Add($"blocked: {string.Join(", ", enNames)}");
        }
        if (EnableSkillCoinReroll)
        {
            ruParts.Add("Skill Coins · одна монета за совместимую поддержку, состояние порчи сохраняется");
            enParts.Add("Skill Coins · one coin per compatible support, corruption stays unchanged");
        }
        if (ProtectSixLink)
        {
            ruParts.Add("защита 6-линка");
            enParts.Add("six-link protection");
        }
        string ru = string.Format(CultureInfo.InvariantCulture, "{0}", string.Join(" · ", ruParts));
        string en = string.Format(CultureInfo.InvariantCulture, "{0}", string.Join(" · ", enParts));
        return (ru, en);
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
                TitleRu: "Правила применения валют",
                TitleEn: "Currency permissions",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
