using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-39 Mercenaries of Trarthus configuration (F-profile section <c>"mercenaries"</c>).
/// Strictly neutral when disabled: <c>chance=null</c>, <c>permanent=false</c>, empty <c>uniqueRows</c>, empty <c>values</c>.
/// Formula overrides support only <c>mercenary_wager_gold_cost</c> (W: 50..150, neutral 100) and
/// <c>mercenary_wager_refund_gold</c> (D: 50..100, neutral 100).
/// </summary>
public sealed record MercenaryConfig(
    bool Enabled,
    int? Chance,
    bool Permanent,
    ImmutableArray<byte> UniqueRows,
    ImmutableDictionary<string, int> Values,
    bool RemoveNobleBloodPenalty = false,
    bool ExileDuel = false,
    int ExileDuration = 10,
    int? CampaignLevelGate = null)
{
    public const string SectionSlug = "mercenaries";
    public const string WagerCostFormulaId = "mercenary_wager_gold_cost";
    public const string WagerRefundFormulaId = "mercenary_wager_refund_gold";
    public const int MinChance = 0;
    public const int MaxChance = 100;
    public const int VanillaLevelGate = 10;
    public const int NoLevelGate = 100;
    public const int MaxExileDuration = 30;
    public const int MaxUniqueRows = 12;
    public const int MinWagerPct = 50;
    public const int MaxWagerPct = 150;
    public const int MinRefundPct = 50;
    public const int MaxRefundPct = 100;
    public const int NeutralPct = 100;

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal)
    {
        "enabled",
        "chance",
        "campaignLevelGate",
        "permanent",
        "removeNobleBloodPenalty",
        "exileDuel",
        "exileDuration",
        "uniqueRows",
        "values",
    };

    static readonly HashSet<string> AllowedValueKeys = new(StringComparer.Ordinal)
    {
        WagerCostFormulaId,
        WagerRefundFormulaId,
    };

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        new(
            Id: WagerCostFormulaId,
            LabelRu: "Ставка",
            LabelEn: "Wager",
            Mode: FormulaMode.W,
            Unit: "%",
            RouteOverride: "leagues/mercenary/trarthus"),
        new(
            Id: WagerRefundFormulaId,
            LabelRu: "Возврат",
            LabelEn: "Refund",
            Mode: FormulaMode.D,
            Unit: "%",
            RouteOverride: "leagues/mercenary/trarthus"),
    ];

    public static readonly ImmutableDictionary<string, FormulaRowSpec> ById =
        Rows.ToImmutableDictionary(static r => r.Id, StringComparer.Ordinal);

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: "leagues/mercenary/trarthus",
        TitleRu: "Наёмники Трартуса",
        TitleEn: "Mercenaries of Trarthus",
        Rows: Rows);

    public static readonly MercenaryConfig Default = new(
        Enabled: false,
        Chance: null,
        Permanent: false,
        UniqueRows: ImmutableArray<byte>.Empty,
        Values: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal));

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect =>
        Enabled && (ExileDuel || Chance is not null || CampaignLevelGate is not (null or VanillaLevelGate)
            || Permanent || RemoveNobleBloodPenalty || UniqueRows.Length > 0 || Values.Count > 0);

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            if (Chance is int ch)
                w.WriteNumber("chance", Math.Clamp(ch, MinChance, MaxChance));
            else
                w.WriteNull("chance");
            if (CampaignLevelGate is int gate)
                w.WriteNumber("campaignLevelGate", Math.Clamp(gate, 0, NoLevelGate));
            w.WriteBoolean("permanent", Permanent);
            if (RemoveNobleBloodPenalty) w.WriteBoolean("removeNobleBloodPenalty", true);
            if (ExileDuel) w.WriteBoolean("exileDuel", true);
            if (ExileDuration != 10) w.WriteNumber("exileDuration", Math.Clamp(ExileDuration, 1, MaxExileDuration));

            w.WritePropertyName("uniqueRows");
            w.WriteStartArray();
            foreach (byte row in UniqueRows.OrderBy(static r => r))
                w.WriteNumberValue(row);
            w.WriteEndArray();

            w.WritePropertyName("values");
            w.WriteStartObject();
            foreach (string key in Values.Keys.OrderBy(static k => k, StringComparer.Ordinal))
            {
                int v = Values[key];
                if (v != NeutralPct)
                    w.WriteNumber(key, v);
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
        var dict = new Dictionary<string, JsonElement>(Values.Count, StringComparer.Ordinal);
        foreach (var (k, v) in Values)
        {
            if (v == NeutralPct) continue;
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            dict[k] = doc.RootElement.Clone();
        }
        return dict;
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? err))
            return V14ValidationResult.Fail(status, code ?? "invalid", err ?? "Invalid Mercenaries configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static MercenaryConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out MercenaryConfig config,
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
                errorMessage = "Mercenaries configuration must be a JSON object.";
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
        int? chance = null;
        int? campaignLevelGate = null;
        bool permanent = false;
        bool removeNobleBloodPenalty = false;
        bool exileDuel = false;
        int exileDuration = 10;
        var rows = new List<byte>();
        var seenRows = new HashSet<byte>();
        var values = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);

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

                case "chance":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        chance = null;
                    }
                    else if (V14JsonStrict.TryGetStrictInt32(prop.Value, out int parsedChance))
                    {
                        if (parsedChance is < MinChance or > MaxChance)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Encounter chance must be an integer between {MinChance} and {MaxChance}.";
                                return false;
                            }
                            parsedChance = Math.Clamp(parsedChance, MinChance, MaxChance);
                        }
                        chance = parsedChance;
                    }
                    else if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"Encounter chance must be null or an integer between {MinChance} and {MaxChance}.";
                        return false;
                    }
                    else if (V14JsonStrict.TryGetStrictDouble(prop.Value, out double approxCh))
                    {
                        chance = Math.Clamp((int)Math.Round(approxCh, MidpointRounding.AwayFromZero), MinChance, MaxChance);
                    }
                    break;

                case "campaignLevelGate":
                    if (prop.Value.ValueKind == JsonValueKind.Null) campaignLevelGate = null;
                    else if (V14JsonStrict.TryGetStrictInt32(prop.Value, out int gate)
                        && (!strict || gate is >= 0 and <= NoLevelGate))
                        campaignLevelGate = Math.Clamp(gate, 0, NoLevelGate);
                    else if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"Campaign level gate must be null or an integer between 0 and {NoLevelGate}.";
                        return false;
                    }
                    break;

                case "permanent":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool perm))
                        permanent = perm;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'permanent' must be a boolean.";
                        return false;
                    }
                    break;

                case "removeNobleBloodPenalty":
                    if (!V14JsonStrict.TryGetStrictBool(prop.Value, out removeNobleBloodPenalty) && strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'removeNobleBloodPenalty' must be a boolean.";
                        return false;
                    }
                    break;

                case "exileDuel":
                    if (!V14JsonStrict.TryGetStrictBool(prop.Value, out exileDuel) && strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'exileDuel' must be a boolean.";
                        return false;
                    }
                    break;
                case "exileDuration":
                    if (V14JsonStrict.TryGetStrictInt32(prop.Value, out int duration) && duration is >= 1 and <= MaxExileDuration)
                        exileDuration = duration;
                    else if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"Exile duration must be an integer between 1 and {MaxExileDuration}.";
                        return false;
                    }
                    break;
                case "uniqueRows":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'uniqueRows' must be an array.";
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
                            errorMessage = "'uniqueRows' must be an array.";
                            return false;
                        }
                        break;
                    }
                    foreach (var el in prop.Value.EnumerateArray())
                    {
                        if (!V14JsonStrict.TryGetStrictInt32(el, out int rawRow))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = "Each equipment row must be an integer between 0 and 255.";
                                return false;
                            }
                            continue;
                        }
                        if (rawRow is < byte.MinValue or > byte.MaxValue)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = "Each equipment row must be between 0 and 255.";
                                return false;
                            }
                            continue;
                        }
                        byte b = (byte)rawRow;
                        if (!seenRows.Add(b))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = "Duplicate equipment rows are not allowed.";
                                return false;
                            }
                            continue;
                        }
                        if (rows.Count >= MaxUniqueRows)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"At most {MaxUniqueRows} equipment rows are allowed.";
                                return false;
                            }
                            break;
                        }
                        rows.Add(b);
                    }
                    break;

                case "values":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'values' must be an object.";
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
                            errorMessage = "'values' must be an object.";
                            return false;
                        }
                        break;
                    }
                    if (strict && !V14JsonStrict.CheckAllowedKeys(prop.Value, AllowedValueKeys, out string? unknownVal))
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"Unknown mercenary formula '{unknownVal}'.";
                        return false;
                    }
                    foreach (var vp in prop.Value.EnumerateObject())
                    {
                        if (!AllowedValueKeys.Contains(vp.Name))
                            continue;
                        int min = vp.Name == WagerCostFormulaId ? MinWagerPct : MinRefundPct;
                        int max = vp.Name == WagerCostFormulaId ? MaxWagerPct : MaxRefundPct;
                        if (vp.Value.ValueKind == JsonValueKind.Null)
                            continue;
                        if (vp.Value.ValueKind == JsonValueKind.String)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "invalid";
                                errorMessage = "Raw formula expressions are not allowed.";
                                return false;
                            }
                            continue;
                        }
                        if (!V14JsonStrict.TryGetStrictInt32(vp.Value, out int pct))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Value for '{vp.Name}' must be an integer between {min} and {max}.";
                                return false;
                            }
                            if (!V14JsonStrict.TryGetStrictDouble(vp.Value, out double approxVal))
                                continue;
                            pct = Math.Clamp((int)Math.Round(approxVal, MidpointRounding.AwayFromZero), min, max);
                        }
                        if (pct < min || pct > max)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Value for '{vp.Name}' must be between {min} and {max}.";
                                return false;
                            }
                            pct = Math.Clamp(pct, min, max);
                        }
                        if (pct != NeutralPct)
                            values[vp.Name] = pct;
                    }
                    break;
            }
        }

        rows.Sort();
        config = new MercenaryConfig(
            Enabled: enabled,
            Chance: chance,
            CampaignLevelGate: campaignLevelGate,
            Permanent: permanent,
            RemoveNobleBloodPenalty: removeNobleBloodPenalty,
            ExileDuel: exileDuel,
            ExileDuration: exileDuration,
            UniqueRows: rows.Count == 0 ? ImmutableArray<byte>.Empty : [.. rows],
            Values: values.Count == 0 ? ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal) : values.ToImmutable());
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);
        if (Chance is int ch)
        {
            ru.Add($"шанс встречи: {ch}%");
            en.Add($"encounter chance: {ch}%");
        }
        if (RemoveNobleBloodPenalty)
        {
            ru.Add("без штрафа Noble Blood");
            en.Add("Noble Blood penalty removed");
        }
        if (Permanent)
        {
            ru.Add("постоянный спутник");
            en.Add("permanent companion");
        }
        if (UniqueRows.Length > 0)
        {
            ru.Add($"уникальных слотов: {UniqueRows.Length}");
            en.Add($"unique slots: {UniqueRows.Length}");
        }
        if (Values.TryGetValue(WagerCostFormulaId, out int w))
        {
            ru.Add($"ставка: {w}%");
            en.Add($"wager: {w}%");
        }
        if (Values.TryGetValue(WagerRefundFormulaId, out int d))
        {
            ru.Add($"возврат: {d}%");
            en.Add($"refund: {d}%");
        }
        if (ru.Count == 0) return null;
        return (string.Join(" · ", ru), string.Join(" · ", en));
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
                TitleRu: "Наёмники Трартуса",
                TitleEn: "Mercenaries of Trarthus",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
