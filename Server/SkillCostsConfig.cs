using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record SkillBonusSpec(
    string Key,
    uint StatId,
    string LabelRu,
    string LabelEn,
    bool PerEnemy = false);

/// <summary>
/// V14-11 Skills and summons configuration (F-profile section <c>"skills"</c>, parent tab <c>"gems"</c>).
/// Owns strictly the 13 Vaal/mana/reservation/summon/cooldown/area/projectile/chain/aura <c>fx_quantities</c> rows
/// plus the 6 summon-family bonus additions (<c>GameEvents.Stats</c>).
/// </summary>
public sealed record SkillCostsConfig(
    bool Enabled,
    ImmutableDictionary<string, int> Values,
    ImmutableDictionary<string, int> Bonus)
{
    public const string SectionSlug = "skills";
    public const string SheetRoute = "gems/skills";
    public const string VaalCostId = "vaal_soul_cost_required";
    public const string VaalCapacityId = "vaal_soul_capacity";
    public const int MinBonus = 0;
    public const int MaxBonus = 3;

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        // Vaal souls (3)
        new("vaal_soul_cost_required", "Цена в душах", "Soul cost", FormulaMode.Cost, "%", PreserveDecimal: false),
        new("vaal_soul_capacity", "Вместимость душ", "Soul capacity", FormulaMode.Capacity, "%"),
        new("wave13_vaal_souls_per_sec", "Душ в секунду", "Souls per second", FormulaMode.P, "%"),
        // Mana & reservation (2)
        new("mana_cost_final_multiplied", "Итоговая стоимость", "Final mana cost", FormulaMode.Cost, "%", PreserveDecimal: true),
        new("reservation_required_total", "Зарезервировано", "Reserved total", FormulaMode.I1, "%"),
        // Summon ceilings (2) — L mode: meta.base = null, "Не больше / At most"
        new("golem_limit", "Големы", "Golems", FormulaMode.L, ""),
        new("totem_shared_limit", "Тотемы", "Totems", FormulaMode.L, ""),
        // Cooldown, area, projectiles, chains (4)
        new("cooldown_recovery_rate", "Скорость восстановления умений", "Cooldown recovery rate", FormulaMode.P, "%"),
        new("skill_area_radius_percent", "Радиус области", "Area radius", FormulaMode.Radius, "%"),
        new("projectile_speed_scaled", "Скорость снаряда", "Projectile speed", FormulaMode.P, "%"),
        new("skill_chain_count_final", "Дополнительные цепочки", "Additional chains", FormulaMode.Plus, ""),
        // Damage auras — outgoing damage only (2)
        new("righteous_fire_burn_dps", "RF · только исходящий урон", "RF · outgoing damage only", FormulaMode.P, "%"),
        new("death_aura_scaled_dps", "Клятва смерти · только исходящий урон", "Death’s Oath · outgoing damage only", FormulaMode.P, "%"),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> GroupById = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["vaal_soul_cost_required"] = "vaal",
        ["vaal_soul_capacity"] = "vaal",
        ["wave13_vaal_souls_per_sec"] = "vaal",
        ["mana_cost_final_multiplied"] = "reservation",
        ["reservation_required_total"] = "reservation",
        ["golem_limit"] = "limits",
        ["totem_shared_limit"] = "limits",
        ["cooldown_recovery_rate"] = "mechanics",
        ["skill_area_radius_percent"] = "mechanics",
        ["projectile_speed_scaled"] = "mechanics",
        ["skill_chain_count_final"] = "mechanics",
        ["righteous_fire_burn_dps"] = "auras",
        ["death_aura_scaled_dps"] = "auras",
    };

    /// <summary>Exact 6 summon-family bonus stats via GameEvents.Stats (never touches BaseTotalNumberOfSigilsAllowed).</summary>
    public static readonly IReadOnlyList<SkillBonusSpec> BonusSpecs =
    [
        new("zombies", Stat.BaseNumberOfZombiesAllowed, "Зомби", "Zombies"),
        new("skeletons", Stat.BaseNumberOfSkeletonsAllowed, "Скелеты", "Skeletons"),
        new("spectres", Stat.BaseNumberOfSpectresAllowed, "Призраки", "Spectres"),
        new("traps", Stat.NumberOfAdditionalTrapsAllowed, "Ловушки", "Traps"),
        new("mines", Stat.NumberOfAdditionalRemoteMinesAllowed, "Мины", "Mines"),
        new("brands", Stat.ActiveSkillBrandsAllowedOnEnemyPlus, "Клейма", "Brands", PerEnemy: true),
    ];

    public static readonly IReadOnlyDictionary<string, SkillBonusSpec> BonusByKey =
        BonusSpecs.ToDictionary(b => b.Key, StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values", "bonus" };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: SheetRoute,
        TitleRu: "Навыки и призыв",
        TitleEn: "Skills and summons",
        Rows: Rows,
        Presets: Presets);

    public static readonly SkillCostsConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal),
        Bonus: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal));

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveFormulas => Enabled && Values.Count > 0;
    public bool HasActiveBonuses => Enabled && Bonus.Count > 0;
    public bool HasActiveEffect => Enabled && (Values.Count > 0 || Bonus.Count > 0);

    static IReadOnlyList<FormulaPresetSpec> BuildPresets()
    {
        static JsonElement IntEl(int v)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            return doc.RootElement.Clone();
        }

        // "Savings" sets final mana cost to 90% only.
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "savings",
                TitleRu: "Экономия",
                TitleEn: "Savings",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["mana_cost_final_multiplied"] = IntEl(90),
                }),
        ];
    }

    public static (int Required, int Capacity) EvaluateVaalSouls(int baseCost, int storedUses, int costPct, int capacityPct)
    {
        int required;
        if (baseCost <= 0)
        {
            required = 0;
        }
        else if (costPct == 100)
        {
            required = baseCost;
        }
        else
        {
            decimal scaled = decimal.Round((decimal)baseCost * costPct / 100m, 0, MidpointRounding.AwayFromZero);
            required = (int)Math.Clamp(scaled, 1m, int.MaxValue);
        }

        if (required <= 0 || storedUses <= 0)
            return (required, 0);

        long codeLong = Math.Clamp((long)required * storedUses, 0L, int.MaxValue);
        int code = (int)codeLong;
        int capacity;
        if (capacityPct == 100)
        {
            capacity = code;
        }
        else
        {
            decimal scaledCap = decimal.Round((decimal)code * capacityPct / 100m, 0, MidpointRounding.AwayFromZero);
            int i1 = (int)Math.Clamp(scaledCap, 1m, int.MaxValue);
            capacity = Math.Max(required, i1);
        }

        return (required, capacity);
    }

    public static bool ValidateVaalSoulPair(int baseCost, int storedUses, int required, int capacity, out string? error)
    {
        error = null;
        if (baseCost <= 0)
        {
            if (required != 0 || capacity != 0)
            {
                error = "Zero base Vaal soul cost must not create souls or capacity.";
                return false;
            }
            return true;
        }

        if (required < 1)
        {
            error = "Paid Vaal skill soul cost must remain at least 1.";
            return false;
        }

        if (storedUses <= 0)
        {
            if (capacity != 0)
            {
                error = "Zero stored uses must keep Vaal soul capacity at 0.";
                return false;
            }
            return true;
        }

        if (capacity < required)
        {
            error = $"Vaal soul capacity ({capacity}) cannot be lower than required souls ({required}).";
            return false;
        }

        return true;
    }

    public (uint StatId, int Delta)[] BuildBonusStatsArray()
    {
        if (!HasActiveBonuses)
            return [];

        var list = new List<(uint StatId, int Delta)>(Bonus.Count);
        foreach (var spec in BonusSpecs)
        {
            if (Bonus.TryGetValue(spec.Key, out int delta) && delta > 0)
                list.Add((spec.StatId, Math.Clamp(delta, 1, MaxBonus)));
        }
        return list.Count == 0 ? [] : [.. list];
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
                w.WriteNumber(id, Values[id]);
            }
            w.WriteEndObject();

            w.WritePropertyName("bonus");
            w.WriteStartObject();
            foreach (string key in Bonus.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (!BonusByKey.ContainsKey(key)) continue;
                int val = Math.Clamp(Bonus[key], MinBonus, MaxBonus);
                if (val <= 0) continue;
                w.WriteNumber(key, val);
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
        var map = new Dictionary<string, JsonElement>(Values.Count, StringComparer.Ordinal);
        foreach (var (id, v) in Values)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            map[id] = doc.RootElement.Clone();
        }
        return map;
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid skills configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static SkillCostsConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out SkillCostsConfig config,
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
                errorMessage = "Skills config must be a JSON object.";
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
        var valuesBuilder = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);
        var bonusBuilder = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);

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
                                errorMessage = $"Unknown skill formula id '{vp.Name}'.";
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

                        int normalizedInt;
                        if (V14JsonStrict.TryGetStrictInt32(vp.Value, out int parsedInt))
                        {
                            normalizedInt = parsedInt;
                        }
                        else if (!strict && V14JsonStrict.TryGetStrictDouble(vp.Value, out double approx))
                        {
                            normalizedInt = (int)Math.Round(approx, MidpointRounding.AwayFromZero);
                        }
                        else
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Value for '{vp.Name}' must be an integer.";
                                return false;
                            }
                            continue;
                        }

                        if (spec.Mode == FormulaMode.L)
                        {
                            normalizedInt = Math.Clamp(normalizedInt, 1, 20);
                        }
                        else if (spec.Mode == FormulaMode.Plus)
                        {
                            normalizedInt = Math.Clamp(normalizedInt, 0, 3);
                            if (normalizedInt == 0) continue;
                        }
                        else
                        {
                            var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
                            normalizedInt = Math.Clamp(normalizedInt, min, max);
                            if (normalizedInt == 100) continue;
                        }

                        valuesBuilder[spec.Id] = normalizedInt;
                    }
                    break;

                case "bonus":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'bonus' must be a JSON object.";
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
                            errorMessage = "'bonus' must be a JSON object.";
                            return false;
                        }
                        break;
                    }

                    foreach (var bp in prop.Value.EnumerateObject())
                    {
                        if (!BonusByKey.ContainsKey(bp.Name))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Unknown summon bonus key '{bp.Name}'.";
                                return false;
                            }
                            continue;
                        }

                        if (bp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            continue;

                        if (bp.Value.ValueKind == JsonValueKind.String)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "invalid";
                                errorMessage = $"Bonus for '{bp.Name}' must be an integer between {MinBonus} and {MaxBonus}.";
                                return false;
                            }
                            continue;
                        }

                        if (bp.Value.ValueKind != JsonValueKind.Number)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "invalid";
                                errorMessage = $"Bonus for '{bp.Name}' must be an integer between {MinBonus} and {MaxBonus}.";
                                return false;
                            }
                            continue;
                        }

                        int parsedBonus;
                        if (V14JsonStrict.TryGetStrictInt32(bp.Value, out int bi))
                        {
                            if (bi < MinBonus || bi > MaxBonus)
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Bonus for '{bp.Name}' must be an integer between {MinBonus} and {MaxBonus}.";
                                    return false;
                                }
                                bi = Math.Clamp(bi, MinBonus, MaxBonus);
                            }
                            parsedBonus = bi;
                        }
                        else if (!strict && V14JsonStrict.TryGetStrictDouble(bp.Value, out double approxB))
                        {
                            parsedBonus = Math.Clamp((int)Math.Round(approxB, MidpointRounding.AwayFromZero), MinBonus, MaxBonus);
                        }
                        else
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Bonus for '{bp.Name}' must be an integer between {MinBonus} and {MaxBonus}.";
                                return false;
                            }
                            continue;
                        }

                        if (parsedBonus > 0)
                            bonusBuilder[bp.Name] = parsedBonus;
                    }
                    break;
            }
        }

        // Verify Vaal soul sequential invariant (required -> capacity) on control probes before accepting.
        int vaalCostPct = valuesBuilder.TryGetValue(VaalCostId, out int vc) ? vc : 100;
        int vaalCapPct = valuesBuilder.TryGetValue(VaalCapacityId, out int vcap) ? vcap : 100;
        foreach (var (baseCost, storedUses) in new[] { (0, 2), (1, 1), (20, 0), (20, 1), (20, 2), (20, 3) })
        {
            var (req, cap) = EvaluateVaalSouls(baseCost, storedUses, vaalCostPct, vaalCapPct);
            if (!ValidateVaalSoulPair(baseCost, storedUses, req, cap, out string? vaalErr))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = vaalErr ?? "Invalid Vaal soul cost/capacity pair.";
                    return false;
                }
                valuesBuilder.Remove(VaalCostId);
                valuesBuilder.Remove(VaalCapacityId);
                break;
            }
        }

        config = new SkillCostsConfig(enabled, valuesBuilder.ToImmutable(), bonusBuilder.ToImmutable());
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);
        int totalChanges = Values.Count + Bonus.Count;

        foreach (var spec in Rows)
        {
            if (!Values.TryGetValue(spec.Id, out int val)) continue;
            if (ru.Count >= 2) break;

            if (spec.Mode == FormulaMode.L)
            {
                ru.Add($"{spec.LabelRu} ≤{val}");
                en.Add($"{spec.LabelEn} <={val}");
            }
            else if (spec.Mode == FormulaMode.Plus)
            {
                ru.Add($"{spec.LabelRu} +{val}");
                en.Add($"{spec.LabelEn} +{val}");
            }
            else
            {
                ru.Add($"{spec.LabelRu} {val}%");
                en.Add($"{spec.LabelEn} {val}%");
            }
        }

        foreach (var spec in BonusSpecs)
        {
            if (ru.Count >= 2) break;
            if (!Bonus.TryGetValue(spec.Key, out int delta) || delta <= 0) continue;
            ru.Add($"{spec.LabelRu} +{delta}");
            en.Add($"{spec.LabelEn} +{delta}");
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
                TitleRu: "Навыки и призыв",
                TitleEn: "Skills and summons",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
