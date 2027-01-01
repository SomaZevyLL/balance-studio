using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record DropSocketsConfig
{
    public bool Enabled { get; init; }
    public string Mode { get; init; } = "raise";
    public int MinSockets { get; init; } = 4;
    public int MaxSockets { get; init; } = 6;
    public int MinItemLevel { get; init; } = 1;
    public string LinkMode { get; init; } = "range";
    public int MinLinks { get; init; } = 4;
    public int MaxLinks { get; init; } = 6;
    public bool Normal { get; init; } = true;
    public bool Magic { get; init; } = true;
    public bool Rare { get; init; } = true;
    public bool Unique { get; init; }
    public bool AllWhite { get; init; }
    public bool ApplyToChests { get; init; } = true;
    public bool ApplyToLeagueDrops { get; init; } = true;

    internal static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    static readonly HashSet<string> Fields = new(StringComparer.Ordinal)
    {
        "enabled", "mode", "minSockets", "maxSockets", "minItemLevel", "linkMode", "minLinks", "maxLinks",
        "normal", "magic", "rare", "unique", "allWhite", "applyToChests", "applyToLeagueDrops",
    };

    internal bool Active => Enabled && (Normal || Magic || Rare || Unique);

    internal static bool TryRead(JsonElement raw, out DropSocketsConfig config)
    {
        config = new();
        if (raw.ValueKind != JsonValueKind.Object || !V14JsonStrict.CheckAllowedKeys(raw, Fields, out _)) return false;
        try
        {
            if (raw.Deserialize<DropSocketsConfig>(Json) is not { } v
                || v.Mode is not ("raise" or "replace" or "cap" or "links_only")
                || v.LinkMode is not ("retail" or "range" or "full" or "none")
                || v.MinItemLevel is < 1 or > 100
                || v.MinSockets is < 1 or > 6 || v.MaxSockets is < 1 or > 6
                || v.MinLinks is < 1 or > 6 || v.MaxLinks is < 1 or > 6
                || v.Mode != "cap" && (v.MinSockets > v.MaxSockets || v.MinLinks > v.MaxLinks)) return false;
            config = v.Mode == "cap" ? v with
            {
                MinSockets = Math.Min(v.MinSockets, v.MaxSockets),
                MinLinks = Math.Min(v.MinLinks, v.MaxLinks),
            } : v;
            return true;
        }
        catch (JsonException) { return false; }
    }

    internal string Describe(bool ru)
    {
        string range = Mode switch
        {
            "links_only" => ru ? "только связи" : "links only",
            "cap" => ru ? $"до {MaxSockets} гнёзд" : $"up to {MaxSockets} sockets",
            "replace" => ru ? $"заново {MinSockets}–{MaxSockets} гнёзд" : $"reroll {MinSockets}–{MaxSockets} sockets",
            _ => ru ? $"повышать до {MinSockets}–{MaxSockets} гнёзд" : $"raise to {MinSockets}–{MaxSockets} sockets",
        };
        string links = LinkMode switch
        {
            "range" => ru ? $"связи {MinLinks}–{MaxLinks}" : $"links {MinLinks}–{MaxLinks}",
            "full" => ru ? "принудительная полная связь" : "forced fully linked",
            "none" => ru ? "принудительно без связей" : "forced unlinked",
            _ => ru ? "обычные связи" : "standard links",
        };
        return (ru ? "дроп" : "drops") + $" · ilvl {MinItemLevel}+ · {range} · {links}"
            + (AllWhite && Mode != "links_only" ? (ru ? " · белые" : " · white") : "");
    }
}

public sealed record SocketsRowSpec(
    string Key,
    string LabelRu,
    string LabelEn,
    string Group,
    string? ItemClass,
    int BaseValue,
    int Min,
    int Max,
    bool Writable);

/// <summary>
/// V14-20 Sockets and affixes configuration (F-profile section <c>"sockets"</c>).
/// Owns strictly the 25 server-wide <c>system_settings</c> rows (4 rare affix limits + 21 <c>socket_max_*</c> class caps,
/// with <c>socket_max_belt</c> locked at 0) and the separate <c>colorPercent</c> (50..150, default 100) driving the
/// <c>socket_non_white_chance</c> §F <c>C1</c> formula without ever writing it into <c>system_settings</c>.
/// </summary>
public sealed record SocketsConfig(
    bool Enabled,
    ImmutableDictionary<string, int> Values,
    int ColorPercent)
{
    public DropSocketsConfig DropSockets { get; init; } = new();
    public const string SectionSlug = "sockets";
    public const string SheetRoute = "crafting/sockets";
    public const string ColorFormulaId = "socket_non_white_chance";
    public const int DefaultColorPercent = 100;
    public const int MinColorPercent = 50;
    public const int MaxColorPercent = 150;

    public static readonly IReadOnlyList<FormulaRowSpec> FormulaRows =
    [
        new(ColorFormulaId, "Цветные гнёзда", "Coloured sockets", FormulaMode.C1, "%"),
    ];

    public static readonly FormulaRowSpec ColorFormulaSpec = FormulaRows[0];

    public static readonly IReadOnlyList<SocketsRowSpec> Rows =
    [
        // 4 rare affix limits (0..6)
        new("rare_max_prefixes", "Префиксы", "Prefixes", "affixes", null, 3, 0, 6, Writable: true),
        new("rare_max_suffixes", "Суффиксы", "Suffixes", "affixes", null, 3, 0, 6, Writable: true),
        new("rare_jewel_max_prefixes", "Префиксы самоцвета", "Jewel prefixes", "affixes", null, 2, 0, 6, Writable: true),
        new("rare_jewel_max_suffixes", "Суффиксы самоцвета", "Jewel suffixes", "affixes", null, 2, 0, 6, Writable: true),

        // 15 weapons
        new("socket_max_wand", "Жезл", "Wand", "weapons", "Wand", 3, 0, 3, Writable: true),
        new("socket_max_one_hand_sword", "Одноручный меч", "One hand sword", "weapons", "One Hand Sword", 3, 0, 3, Writable: true),
        new("socket_max_thrusting_one_hand_sword", "Шпага", "Thrusting sword", "weapons", "Thrusting One Hand Sword", 3, 0, 3, Writable: true),
        new("socket_max_one_hand_axe", "Одноручный топор", "One hand axe", "weapons", "One Hand Axe", 3, 0, 3, Writable: true),
        new("socket_max_one_hand_mace", "Одноручная булава", "One hand mace", "weapons", "One Hand Mace", 3, 0, 3, Writable: true),
        new("socket_max_sceptre", "Скипетр", "Sceptre", "weapons", "Sceptre", 3, 0, 3, Writable: true),
        new("socket_max_dagger", "Кинжал", "Dagger", "weapons", "Dagger", 3, 0, 3, Writable: true),
        new("socket_max_rune_dagger", "Рунный кинжал", "Rune dagger", "weapons", "Rune Dagger", 3, 0, 3, Writable: true),
        new("socket_max_claw", "Коготь", "Claw", "weapons", "Claw", 3, 0, 3, Writable: true),
        new("socket_max_two_hand_sword", "Двуручный меч", "Two hand sword", "weapons", "Two Hand Sword", 6, 0, 6, Writable: true),
        new("socket_max_two_hand_axe", "Двуручный топор", "Two hand axe", "weapons", "Two Hand Axe", 6, 0, 6, Writable: true),
        new("socket_max_two_hand_mace", "Двуручная булава", "Two hand mace", "weapons", "Two Hand Mace", 6, 0, 6, Writable: true),
        new("socket_max_bow", "Лук", "Bow", "weapons", "Bow", 6, 0, 6, Writable: true),
        new("socket_max_staff", "Посох", "Staff", "weapons", "Staff", 6, 0, 6, Writable: true),
        new("socket_max_warstaff", "Боевой посох", "Warstaff", "weapons", "Warstaff", 6, 0, 6, Writable: true),

        // 5 armour classes
        new("socket_max_body_armour", "Нагрудный доспех", "Body armour", "armour", "Body Armour", 6, 0, 6, Writable: true),
        new("socket_max_helmet", "Шлем", "Helmet", "armour", "Helmet", 4, 0, 4, Writable: true),
        new("socket_max_gloves", "Перчатки", "Gloves", "armour", "Gloves", 4, 0, 4, Writable: true),
        new("socket_max_boots", "Обувь", "Boots", "armour", "Boots", 4, 0, 4, Writable: true),
        new("socket_max_shield", "Щит", "Shield", "armour", "Shield", 3, 0, 3, Writable: true),

        // 1 other class (Belt locked at 0)
        new("socket_max_belt", "Пояс", "Belt", "other", "Belt", 0, 0, 0, Writable: false),
    ];

    public static readonly IReadOnlyDictionary<string, SocketsRowSpec> ByKey =
        Rows.ToDictionary(r => r.Key, StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values", "colorPercent", "dropSockets" };

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: SheetRoute,
        TitleRu: "Гнёзда и свойства",
        TitleEn: "Sockets and affixes",
        Rows: FormulaRows);

    public static readonly SocketsConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal),
        ColorPercent: DefaultColorPercent);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveFormula => Enabled && ColorPercent != DefaultColorPercent;
    public bool HasActiveSystem => Enabled && Values.Count > 0;
    public bool HasActiveDrops => Enabled && DropSockets.Active;
    public bool HasActiveEffect => HasActiveFormula || HasActiveSystem || HasActiveDrops;

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);

            w.WritePropertyName("values");
            w.WriteStartObject();
            foreach (string key in Values.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!ByKey.TryGetValue(key, out var spec) || !spec.Writable) continue;
                int iv = Math.Clamp(Values[key], spec.Min, spec.Max);
                if (iv == spec.BaseValue) continue;
                w.WriteNumber(key, iv);
            }
            w.WriteEndObject();

            w.WriteNumber("colorPercent", Math.Clamp(ColorPercent, MinColorPercent, MaxColorPercent));
            if (DropSockets != new DropSocketsConfig())
            {
                w.WritePropertyName("dropSockets");
                JsonSerializer.Serialize(w, DropSockets, DropSocketsConfig.Json);
            }
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public IReadOnlyDictionary<string, double> BuildSystemOverrides()
    {
        if (!HasActiveSystem)
            return ImmutableDictionary<string, double>.Empty;
        var map = new Dictionary<string, double>(Values.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, val) in Values)
        {
            if (!ByKey.TryGetValue(key, out var spec) || !spec.Writable) continue;
            int clamped = Math.Clamp(val, spec.Min, spec.Max);
            if (clamped != spec.BaseValue)
                map[key] = clamped;
        }
        return map;
    }

    public IReadOnlyDictionary<string, JsonElement> BuildFormulaValues()
    {
        if (!HasActiveFormula)
            return ImmutableDictionary<string, JsonElement>.Empty;
        return new Dictionary<string, JsonElement>(StringComparer.Ordinal)
        {
            [ColorFormulaId] = MakeIntElement(Math.Clamp(ColorPercent, MinColorPercent, MaxColorPercent)),
        };
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid sockets and affixes configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static SocketsConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out SocketsConfig config,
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
                errorMessage = "Sockets configuration must be a JSON object.";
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
        int colorPercent = DefaultColorPercent;
        var drops = new DropSocketsConfig();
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

                case "dropSockets":
                    if (!DropSocketsConfig.TryRead(prop.Value, out drops) && strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = "Invalid dropSockets mode, rarity or range (sockets/links 1–6, item level 1–100).";
                        return false;
                    }
                    break;
                case "colorPercent":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        colorPercent = DefaultColorPercent;
                        break;
                    }
                    if (prop.Value.ValueKind != JsonValueKind.Number)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'colorPercent' must be an integer between 50 and 150.";
                            return false;
                        }
                        break;
                    }
                    if (V14JsonStrict.TryGetStrictInt32(prop.Value, out int parsedColor))
                    {
                        if (parsedColor < MinColorPercent || parsedColor > MaxColorPercent)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"'colorPercent' must be an integer between {MinColorPercent} and {MaxColorPercent}.";
                                return false;
                            }
                            parsedColor = Math.Clamp(parsedColor, MinColorPercent, MaxColorPercent);
                        }
                        colorPercent = parsedColor;
                    }
                    else if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"'colorPercent' must be an integer between {MinColorPercent} and {MaxColorPercent}.";
                        return false;
                    }
                    else if (V14JsonStrict.TryGetStrictDouble(prop.Value, out double approxColor))
                    {
                        colorPercent = Math.Clamp((int)Math.Round(approxColor, MidpointRounding.AwayFromZero), MinColorPercent, MaxColorPercent);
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

                        if (string.Equals(vp.Name, ColorFormulaId, StringComparison.Ordinal))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = "Coloured socket chance cannot be written into system settings; use 'colorPercent'.";
                                return false;
                            }
                            continue;
                        }

                        if (!ByKey.TryGetValue(vp.Name, out var spec))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Key '{vp.Name}' is not accepted by sockets and affixes settings.";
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
                                errorMessage = $"Setting '{vp.Name}' must be an integer.";
                                return false;
                            }
                            continue;
                        }

                        int normalizedInt;
                        if (V14JsonStrict.TryGetStrictInt32(vp.Value, out int iv))
                        {
                            if (iv < spec.Min || iv > spec.Max || (!spec.Writable && iv != spec.BaseValue))
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = spec.Writable
                                        ? $"Setting '{vp.Name}' must be an integer between {spec.Min} and {spec.Max}."
                                        : $"Setting '{vp.Name}' is locked at {spec.BaseValue}.";
                                    return false;
                                }
                                iv = Math.Clamp(iv, spec.Min, spec.Max);
                            }
                            normalizedInt = iv;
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
                            normalizedInt = Math.Clamp((int)Math.Round(approx, MidpointRounding.AwayFromZero), spec.Min, spec.Max);
                        }
                        else
                        {
                            continue;
                        }

                        if (spec.Writable && normalizedInt != spec.BaseValue)
                            valuesBuilder[spec.Key] = normalizedInt;
                    }
                    break;
            }
        }

        config = new SocketsConfig(enabled, valuesBuilder.ToImmutable(), colorPercent) { DropSockets = drops };
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(3);
        var en = new List<string>(3);

        if (HasActiveFormula)
        {
            ru.Add($"цветные гнёзда {ColorPercent}%");
            en.Add($"coloured sockets {ColorPercent}%");
        }

        if (HasActiveDrops)
        {
            ru.Add(DropSockets.Describe(true));
            en.Add(DropSockets.Describe(false));
        }

        int affixCount = 0;
        SocketsRowSpec? singleAffix = null;
        int singleAffixVal = 0;
        int socketCount = 0;
        SocketsRowSpec? singleSocket = null;
        int singleSocketVal = 0;

        foreach (var spec in Rows)
        {
            if (!Values.TryGetValue(spec.Key, out int v)) continue;
            if (spec.Group == "affixes")
            {
                affixCount++;
                singleAffix = spec;
                singleAffixVal = v;
            }
            else
            {
                socketCount++;
                singleSocket = spec;
                singleSocketVal = v;
            }
        }

        if (affixCount == 1 && singleAffix is not null)
        {
            ru.Add($"{singleAffix.LabelRu.ToLowerInvariant()} {singleAffixVal}");
            en.Add($"{singleAffix.LabelEn.ToLowerInvariant()} {singleAffixVal}");
        }
        else if (affixCount > 1)
        {
            ru.Add($"свойства редких ×{affixCount}");
            en.Add($"rare affixes ×{affixCount}");
        }

        if (socketCount == 1 && singleSocket is not null)
        {
            ru.Add($"{singleSocket.LabelRu.ToLowerInvariant()} до {singleSocketVal}");
            en.Add($"{singleSocket.LabelEn.ToLowerInvariant()} up to {singleSocketVal}");
        }
        else if (socketCount > 1)
        {
            ru.Add($"гнёзда классов ×{socketCount}");
            en.Add($"class sockets ×{socketCount}");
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
                TitleRu: "Гнёзда и свойства",
                TitleEn: "Sockets and affixes",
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
