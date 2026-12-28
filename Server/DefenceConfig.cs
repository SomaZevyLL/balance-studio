using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public readonly record struct GuardCapValue(int Shift = 0, int Scale = 100, int? Limit = null)
{
    public bool IsNeutral => Shift == 0 && Scale == 100 && Limit is null;

    public JsonElement ToJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteNumber("shift", Shift);
            w.WriteNumber("scale", Scale);
            if (Limit is int lim)
                w.WriteNumber("limit", lim);
            else
                w.WriteNull("limit");
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }
}

/// <summary>
/// V14-06 Defences and critical strikes configuration (F-profile section <c>"guard"</c>).
/// Owns strictly the 18 defence/crit/fortification/elusive/recovery/monster-regen <c>fx_quantities</c> rows
/// (17 editable §F templates + 1 read-only <c>R</c> row <c>evasion_chance_clamped</c>) and the server-wide
/// <c>monster_base_crit_chance_permyriad</c> system setting.
/// </summary>
public sealed record DefenceConfig(
    bool Enabled,
    ImmutableDictionary<string, JsonElement> Values,
    int? MonsterBaseCritChancePermyriad)
{
    public const string SectionSlug = "guard";
    public const string SheetRoute = "difficulty/guard";
    public const string MonsterBaseCritKey = "monster_base_crit_chance_permyriad";
    public const int DefaultMonsterBaseCritPermyriad = 500;
    public const int MinMonsterBaseCritPermyriad = 0;
    public const int MaxMonsterBaseCritPermyriad = 10_000;

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        // Primary defences (Armour, Evasion [R], 3 Caps, 2 Spell Suppression)
        new("armour_damage_reduction", "Броня", "Armour", FormulaMode.C90, "%"),
        new("evasion_chance_clamped", "Уклонение", "Evasion", FormulaMode.R, "%"),
        new("maximum_resistance", "Предел сопротивления", "Resistance cap", FormulaMode.Cap, "%"),
        new("maximum_block_chance", "Предел блока", "Block cap", FormulaMode.Cap, "%"),
        new("maximum_spell_block_chance", "Предел блока чар", "Spell block cap", FormulaMode.Cap, "%"),
        new("character_suppression_chance_capped", "Подавление чар", "Spell suppression", FormulaMode.C100, "%"),
        new("character_suppression_effect", "Сила подавления", "Suppression effect", FormulaMode.C100, "%"),
        // Critical strikes
        new("critical_damage", "Критический урон", "Critical damage", FormulaMode.P, "%"),
        new("crit_damage_factor", "Множитель критического удара", "Critical factor", FormulaMode.P, "%"),
        new("critical_strike_chance", "Шанс критического удара", "Critical chance", FormulaMode.C10000, "%"),
        // Fortification
        new("fortification_duration_seconds", "Укрепление · время", "Fortification duration", FormulaMode.T, "%"),
        new("fortification_maximum", "Укрепление · максимум", "Maximum Fortification", FormulaMode.I1, "%"),
        new("fortification_hit_damage_factor", "Снижение от ударов", "Hit mitigation", FormulaMode.Fort, "%"),
        // Elusive
        new("elusive_avoid_pct", "Неуловимость · избегание", "Elusive avoidance", FormulaMode.C100, "%"),
        new("elusive_movement_pct", "Неуловимость · скорость", "Elusive movement", FormulaMode.P, "%"),
        // Hit recovery (33 ms ticks, max 60 s)
        new("player_stun_duration_seconds", "Оглушение · с", "Stun duration · s", FormulaMode.Tick, "%"),
        new("player_block_recovery_seconds", "Восстановление после блока · с", "Block recovery · s", FormulaMode.Tick, "%"),
        // Monsters
        new("monster_life_regen_per_second", "Регенерация монстров", "Monster life regeneration", FormulaMode.P, "%"),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> GroupById = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["armour_damage_reduction"] = "primary",
        ["evasion_chance_clamped"] = "primary",
        ["maximum_resistance"] = "primary",
        ["maximum_block_chance"] = "primary",
        ["maximum_spell_block_chance"] = "primary",
        ["character_suppression_chance_capped"] = "primary",
        ["character_suppression_effect"] = "primary",
        ["critical_damage"] = "crits",
        ["crit_damage_factor"] = "crits",
        ["critical_strike_chance"] = "crits",
        ["fortification_duration_seconds"] = "fortification",
        ["fortification_maximum"] = "fortification",
        ["fortification_hit_damage_factor"] = "fortification",
        ["elusive_avoid_pct"] = "elusive",
        ["elusive_movement_pct"] = "elusive",
        ["player_stun_duration_seconds"] = "recovery",
        ["player_block_recovery_seconds"] = "recovery",
        ["monster_life_regen_per_second"] = "monsters",
    };

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values", "system" };
    static readonly HashSet<string> SystemKeys = new(StringComparer.Ordinal) { MonsterBaseCritKey };
    static readonly HashSet<string> CapKeys = new(StringComparer.Ordinal) { "shift", "scale", "limit" };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: SheetRoute,
        TitleRu: "Защита и криты",
        TitleEn: "Defences and critical strikes",
        Rows: Rows,
        Presets: Presets);

    public static readonly DefenceConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, JsonElement>.Empty.WithComparers(StringComparer.Ordinal),
        MonsterBaseCritChancePermyriad: null);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveFormulas => Enabled && Values.Count > 0;
    public bool HasActiveSystem => Enabled && MonsterBaseCritChancePermyriad.HasValue;
    public bool HasActiveEffect => Enabled && (Values.Count > 0 || MonsterBaseCritChancePermyriad.HasValue);

    static IReadOnlyList<FormulaPresetSpec> BuildPresets()
    {
        static JsonElement IntEl(int v)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            return doc.RootElement.Clone();
        }

        // "Gentle" adjusts only armour_damage_reduction = 110; never stacks both crit multipliers together.
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "gentle",
                TitleRu: "Бережный",
                TitleEn: "Gentle",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["armour_damage_reduction"] = IntEl(110),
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
                if (!ById.ContainsKey(id)) continue;
                w.WritePropertyName(id);
                Values[id].WriteTo(w);
            }
            w.WriteEndObject();

            w.WritePropertyName("system");
            w.WriteStartObject();
            if (MonsterBaseCritChancePermyriad is int crit && crit != DefaultMonsterBaseCritPermyriad)
            {
                w.WriteNumber(
                    MonsterBaseCritKey,
                    Math.Clamp(crit, MinMonsterBaseCritPermyriad, MaxMonsterBaseCritPermyriad));
            }
            w.WriteEndObject();

            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public IReadOnlyDictionary<string, double> BuildSystemOverrides()
    {
        if (!HasActiveSystem || MonsterBaseCritChancePermyriad is not int crit)
            return ImmutableDictionary<string, double>.Empty;
        return new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            [MonsterBaseCritKey] = Math.Clamp(crit, MinMonsterBaseCritPermyriad, MaxMonsterBaseCritPermyriad),
        };
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid defences configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static DefenceConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out DefenceConfig config,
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
                errorMessage = "Defences config must be a JSON object.";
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
        var valuesBuilder = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.Ordinal);
        int? monsterBaseCrit = null;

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
                                errorMessage = $"Unknown defence formula id '{vp.Name}'.";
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

                        if (spec.Mode == FormulaMode.Cap)
                        {
                            if (!TryNormalizeCap(vp.Value, strict, out var capVal, out int capStatus, out string? capCode, out string? capErr))
                            {
                                if (strict)
                                {
                                    errorStatus = capStatus;
                                    errorCode = capCode ?? "range";
                                    errorMessage = capErr ?? $"Invalid Cap value for '{vp.Name}'.";
                                    return false;
                                }
                                continue;
                            }
                            if (!capVal.IsNeutral)
                                valuesBuilder[spec.Id] = capVal.ToJsonElement();
                        }
                        else
                        {
                            if (!TryReadNormalizedScalar(spec, vp.Value, strict, out int normalizedInt, out int scStatus, out string? scCode, out string? scErr))
                            {
                                if (strict)
                                {
                                    errorStatus = scStatus;
                                    errorCode = scCode ?? "range";
                                    errorMessage = scErr ?? $"Invalid value for '{vp.Name}'.";
                                    return false;
                                }
                                continue;
                            }
                            if (normalizedInt != 100)
                                valuesBuilder[spec.Id] = MakeIntElement(normalizedInt);
                        }
                    }
                    break;

                case "system":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'system' must be a JSON object.";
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
                            errorMessage = "'system' must be a JSON object.";
                            return false;
                        }
                        break;
                    }

                    if (strict && !V14JsonStrict.CheckAllowedKeys(prop.Value, SystemKeys, out string? unknownSys))
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"System setting '{unknownSys}' is not accepted by defences.";
                        return false;
                    }

                    foreach (var sp in prop.Value.EnumerateObject())
                    {
                        if (!string.Equals(sp.Name, MonsterBaseCritKey, StringComparison.Ordinal))
                            continue;
                        if (sp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            continue;
                        if (sp.Value.ValueKind != JsonValueKind.Number)
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = $"System setting '{MonsterBaseCritKey}' must be an integer.";
                                return false;
                            }
                            continue;
                        }

                        int critVal;
                        if (V14JsonStrict.TryGetStrictInt32(sp.Value, out int parsedCrit))
                        {
                            if (parsedCrit < MinMonsterBaseCritPermyriad || parsedCrit > MaxMonsterBaseCritPermyriad)
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"System setting '{MonsterBaseCritKey}' must be an integer between {MinMonsterBaseCritPermyriad} and {MaxMonsterBaseCritPermyriad}.";
                                    return false;
                                }
                                parsedCrit = Math.Clamp(parsedCrit, MinMonsterBaseCritPermyriad, MaxMonsterBaseCritPermyriad);
                            }
                            critVal = parsedCrit;
                        }
                        else if (strict)
                        {
                            errorStatus = 422;
                            errorCode = "range";
                            errorMessage = $"System setting '{MonsterBaseCritKey}' must be an integer between {MinMonsterBaseCritPermyriad} and {MaxMonsterBaseCritPermyriad}.";
                            return false;
                        }
                        else if (V14JsonStrict.TryGetStrictDouble(sp.Value, out double approxCrit))
                        {
                            critVal = Math.Clamp((int)Math.Round(approxCrit, MidpointRounding.AwayFromZero), MinMonsterBaseCritPermyriad, MaxMonsterBaseCritPermyriad);
                        }
                        else
                        {
                            continue;
                        }

                        if (critVal != DefaultMonsterBaseCritPermyriad)
                            monsterBaseCrit = critVal;
                    }
                    break;
            }
        }

        config = new DefenceConfig(enabled, valuesBuilder.ToImmutable(), monsterBaseCrit);
        return true;
    }

    static bool TryNormalizeCap(
        JsonElement raw,
        bool strict,
        out GuardCapValue value,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        value = default;
        errorStatus = 422;
        errorCode = null;
        errorMessage = null;

        if (raw.ValueKind != JsonValueKind.Object)
        {
            errorCode = "invalid";
            errorMessage = "Cap value must be a JSON object.";
            return false;
        }
        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, CapKeys, out string? unknown))
        {
            errorCode = "invalid";
            errorMessage = $"Unexpected property '{unknown}' in Cap value.";
            return false;
        }

        int shift = 0;
        int scale = 100;
        int? limit = null;

        if (raw.TryGetProperty("shift", out var shiftEl) && shiftEl.ValueKind != JsonValueKind.Null)
        {
            if (!TryReadIntRange(shiftEl, -15, 15, strict, out shift))
            {
                errorCode = "range";
                errorMessage = "Cap shift must be an integer between -15 and 15.";
                return false;
            }
        }
        if (raw.TryGetProperty("scale", out var scaleEl) && scaleEl.ValueKind != JsonValueKind.Null)
        {
            if (!TryReadIntRange(scaleEl, 50, 150, strict, out scale))
            {
                errorCode = "range";
                errorMessage = "Cap scale must be an integer between 50 and 150.";
                return false;
            }
        }
        if (raw.TryGetProperty("limit", out var limEl) && limEl.ValueKind != JsonValueKind.Null)
        {
            if (!TryReadIntRange(limEl, 1, 90, strict, out int lim))
            {
                errorCode = "range";
                errorMessage = "Cap limit must be an integer between 1 and 90 or null.";
                return false;
            }
            limit = lim;
        }

        value = new GuardCapValue(shift, scale, limit);
        return true;
    }

    static bool TryReadNormalizedScalar(
        FormulaRowSpec spec,
        JsonElement raw,
        bool strict,
        out int value,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        value = 100;
        errorStatus = 422;
        errorCode = null;
        errorMessage = null;

        var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
        if (!TryReadIntRange(raw, min, max, strict, out value))
        {
            errorCode = "range";
            errorMessage = $"Value for '{spec.Id}' must be an integer between {min} and {max}.";
            return false;
        }
        return true;
    }

    static bool TryReadIntRange(JsonElement el, int min, int max, bool strict, out int value)
    {
        value = 0;
        if (el.ValueKind != JsonValueKind.Number)
            return false;
        if (V14JsonStrict.TryGetStrictInt32(el, out int parsed))
        {
            if (parsed < min || parsed > max)
            {
                if (strict) return false;
                parsed = Math.Clamp(parsed, min, max);
            }
            value = parsed;
            return true;
        }
        if (strict) return false;
        if (!V14JsonStrict.TryGetStrictDouble(el, out double approx))
            return false;
        value = Math.Clamp((int)Math.Round(approx, MidpointRounding.AwayFromZero), min, max);
        return true;
    }

    static JsonElement MakeIntElement(int v)
    {
        using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
        return doc.RootElement.Clone();
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);
        int totalChanges = Values.Count + (MonsterBaseCritChancePermyriad.HasValue ? 1 : 0);

        foreach (var spec in Rows)
        {
            if (!Values.TryGetValue(spec.Id, out var raw)) continue;
            if (ru.Count >= 2) break;

            if (spec.Mode == FormulaMode.Cap && TryNormalizeCap(raw, strict: false, out var cap, out _, out _, out _))
            {
                var partsRu = new List<string>(3);
                var partsEn = new List<string>(3);
                if (cap.Shift != 0)
                {
                    string s = cap.Shift > 0 ? $"+{cap.Shift}" : cap.Shift.ToString(CultureInfo.InvariantCulture);
                    partsRu.Add(s);
                    partsEn.Add(s);
                }
                if (cap.Scale != 100)
                {
                    string sc = $"{cap.Scale}%";
                    partsRu.Add(sc);
                    partsEn.Add(sc);
                }
                if (cap.Limit is int lim)
                {
                    partsRu.Add($"≤{lim}%");
                    partsEn.Add($"<={lim}%");
                }
                if (partsRu.Count > 0)
                {
                    ru.Add($"{spec.LabelRu} {string.Join("/", partsRu)}");
                    en.Add($"{spec.LabelEn} {string.Join("/", partsEn)}");
                }
            }
            else if (V14JsonStrict.TryGetStrictInt32(raw, out int iv))
            {
                ru.Add($"{spec.LabelRu} {iv}%");
                en.Add($"{spec.LabelEn} {iv}%");
            }
        }

        if (MonsterBaseCritChancePermyriad is int crit && ru.Count < 2)
        {
            string pct = (crit / 100.0).ToString("0.##", CultureInfo.InvariantCulture);
            ru.Add($"Крит монстров {pct}%");
            en.Add($"Monster crit {pct}%");
        }

        int shown = ru.Count;
        if (totalChanges > shown)
        {
            int rest = totalChanges - shown;
            ru.Add($"ещё +{rest}");
            en.Add($"+{rest} more");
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
                TitleRu: "Защита и криты",
                TitleEn: "Defences and critical strikes",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
