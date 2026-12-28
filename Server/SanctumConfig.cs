using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record SanctumAbsorptionPreview(
    int ResolveLoss,
    int AvailablePool,
    int Absorbed,
    int RemainingPool,
    int RemainingResolveLoss);

public sealed record SanctumWalletCheck(
    int BasePrice,
    int ScaledPrice,
    int WalletBalance,
    int WalletCapacity,
    int Deficit,
    string Status,
    bool CanAfford,
    bool ExceedsCapacity);

/// <summary>
/// V14-17 Forbidden Sanctum §F formula configuration (F-profile section <c>"sanctum"</c>).
/// Owns strictly the 13 Sanctum <c>fx_quantities</c> rows (11 <c>wave18_sanctum_*</c>,
/// <c>wave16_sanctum_inspiration_absorb</c>, <c>sanctum_defy_death_resolve</c>).
/// </summary>
public sealed record SanctumConfig(
    bool Enabled,
    ImmutableDictionary<string, int> Values)
{
    public const string SectionSlug = "sanctum";
    public const string HubRoute = "leagues/sanctum/formulas";
    public const int DefaultMinorBoonCost = 180;
    public const int DefaultMajorBoonCost = 360;
    public const int DefaultAureusCapacity = 10_000;
    public const int MinMerchantPrice = 5;

    public static readonly IReadOnlyList<FormulaRowSpec> Rows =
    [
        // Primary 6 (3 losses, restoration, visible rooms, merchant price)
        new("wave18_sanctum_flat_loss", "Прямая потеря", "Flat loss", FormulaMode.I, "%"),
        new("wave18_sanctum_hit_resolve_loss", "Потеря от удара", "Hit loss", FormulaMode.I1, "%"),
        new("wave18_sanctum_trap_loss", "Потеря от ловушки", "Trap loss", FormulaMode.I, "%"),
        new("wave18_sanctum_restore_amount", "Восстановление", "Restoration", FormulaMode.I, "%"),
        new("wave18_sanctum_rooms_visible", "Видимые комнаты", "Visible rooms", FormulaMode.L, ""),
        new("wave18_sanctum_scaled_merchant", "Цена", "Merchant price", FormulaMode.I5, "%"),
        // Defence & absorption (6)
        new("wave18_sanctum_aegis_absorb", "Поглощение эгидой", "Aegis absorption", FormulaMode.D, "%"),
        new("wave16_sanctum_inspiration_absorb", "Расход вдохновения", "Inspiration absorption", FormulaMode.D, "%"),
        new("wave18_sanctum_armour_mit_pct", "Защита брони", "Armour mitigation", FormulaMode.C75, "%"),
        new("wave18_sanctum_es_aegis", "Эгида от щита", "Shield aegis", FormulaMode.I1, "%"),
        new("wave18_sanctum_evasion_avoid_pct", "Шанс уклонения", "Evasion chance", FormulaMode.C40, "%"),
        new("sanctum_defy_death_resolve", "Спасение от смерти", "Death prevention", FormulaMode.I1, "%"),
        // Currency (1)
        new("wave18_sanctum_scaled_aureus", "Ауреусы", "Aureus", FormulaMode.I1, "%"),
    ];

    public static readonly IReadOnlyDictionary<string, FormulaRowSpec> ById =
        Rows.ToDictionary(r => r.Id, StringComparer.Ordinal);

    public static readonly IReadOnlyDictionary<string, string> GroupById = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["wave18_sanctum_flat_loss"] = "primary",
        ["wave18_sanctum_hit_resolve_loss"] = "primary",
        ["wave18_sanctum_trap_loss"] = "primary",
        ["wave18_sanctum_restore_amount"] = "primary",
        ["wave18_sanctum_rooms_visible"] = "primary",
        ["wave18_sanctum_scaled_merchant"] = "primary",
        ["wave18_sanctum_aegis_absorb"] = "defence",
        ["wave16_sanctum_inspiration_absorb"] = "defence",
        ["wave18_sanctum_armour_mit_pct"] = "defence",
        ["wave18_sanctum_es_aegis"] = "defence",
        ["wave18_sanctum_evasion_avoid_pct"] = "defence",
        ["sanctum_defy_death_resolve"] = "defence",
        ["wave18_sanctum_scaled_aureus"] = "currency",
    };

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values" };

    public static readonly IReadOnlyList<FormulaPresetSpec> Presets = BuildPresets();

    public static readonly FormulaSheetSpec SheetSpec = new(
        Slug: SectionSlug,
        Route: HubRoute,
        TitleRu: "Святилище",
        TitleEn: "Sanctum",
        Rows: Rows,
        Presets: Presets);

    public static readonly SanctumConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal));

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect => Enabled && Values.Count > 0;

    static IReadOnlyList<FormulaPresetSpec> BuildPresets()
    {
        static JsonElement IntEl(int v)
        {
            using var doc = JsonDocument.Parse(v.ToString(CultureInfo.InvariantCulture));
            return doc.RootElement.Clone();
        }

        // Preset "Gentle traps" modifies ONLY wave18_sanctum_trap_loss = 80 (never overlaps initial & final loss rows).
        return
        [
            new FormulaPresetSpec(
                Id: "default",
                TitleRu: "Исходный",
                TitleEn: "Default",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)),
            new FormulaPresetSpec(
                Id: "gentle_traps",
                TitleRu: "Мягкие ловушки",
                TitleEn: "Gentle traps",
                Values: new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["wave18_sanctum_trap_loss"] = IntEl(80),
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
                w.WriteNumber(id, Values[id]);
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
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid Sanctum configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static SanctumConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out SanctumConfig config,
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
                errorMessage = "Sanctum config must be a JSON object.";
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
                        if (!ById.TryGetValue(vp.Name, out var spec))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Unknown Sanctum formula id '{vp.Name}'.";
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
                        else
                        {
                            var (min, max) = FormulaTemplateEngine.GetPercentBounds(spec.Mode);
                            normalizedInt = Math.Clamp(normalizedInt, min, max);
                            if (normalizedInt == 100) continue;
                        }

                        valuesBuilder[spec.Id] = normalizedInt;
                    }
                    break;
            }
        }

        // Enforce bounded merchant price <= standard Aureus capacity on strict saves.
        if (strict && valuesBuilder.TryGetValue("wave18_sanctum_scaled_merchant", out int merchantPct))
        {
            if (!TryValidateBoundedPricePair(DefaultMajorBoonCost, merchantPct, DefaultAureusCapacity, out _, out string? capErr))
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = capErr ?? "Scaled merchant price exceeds Aureus wallet capacity.";
                return false;
            }
        }

        config = new SanctumConfig(enabled, valuesBuilder.ToImmutable());
        return true;
    }

    /// <summary>Evaluates available pool, incoming loss, and capped absorption together (never exceeds min(loss, pool)).</summary>
    public static SanctumAbsorptionPreview EvaluateAbsorption(int resolveLoss, int availablePool, int pct, bool isAegis = false)
    {
        int loss = Math.Max(0, resolveLoss);
        int pool = Math.Max(0, availablePool);
        int p = Math.Clamp(pct, 50, 100);

        if (loss == 0 || pool == 0)
            return new SanctumAbsorptionPreview(loss, pool, 0, pool, loss);

        int baseAbsorb = isAegis
            ? Math.Min(pool, (int)Math.Floor(loss * 0.5d))
            : Math.Min(pool, loss);
        int scaled = (int)Math.Floor(baseAbsorb * (p / 100.0d));
        int absorbed = Math.Clamp(scaled, 0, Math.Min(pool, loss));
        return new SanctumAbsorptionPreview(
            ResolveLoss: loss,
            AvailablePool: pool,
            Absorbed: absorbed,
            RemainingPool: pool - absorbed,
            RemainingResolveLoss: loss - absorbed);
    }

    /// <summary>Evaluates visible rooms with mode L (At most): non-negative and never grows above base.</summary>
    public static int EvaluateRoomsVisible(int baseRooms, int? limit)
    {
        int safeBase = Math.Max(0, baseRooms);
        if (limit is not int lim) return safeBase;
        return Math.Min(safeBase, Math.Clamp(lim, 1, 20));
    }

    /// <summary>Evaluates scaled merchant price (mode I5: minimum 5 Aureus for positive prices).</summary>
    public static int EvaluateMerchantPrice(int basePrice, int merchantPct)
    {
        if (basePrice <= 0) return 0;
        int code = Math.Max(MinMerchantPrice, basePrice);
        int p = Math.Clamp(merchantPct, 50, 150);
        return Math.Max(MinMerchantPrice, (int)Math.Round(code * (p / 100.0d), MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Compares scaled merchant cost against both wallet capacity and current wallet balance,
    /// cleanly distinguishing unaffordable prices (exceeds_capacity) from a temporarily empty/short wallet (insufficient_balance).
    /// Never increases Aureus automatically.
    /// </summary>
    public static SanctumWalletCheck EvaluateMerchantWallet(int basePrice, int merchantPct, int walletBalance, int walletCapacity)
    {
        int safeBalance = Math.Max(0, walletBalance);
        int safeCap = Math.Max(0, walletCapacity);
        int scaledPrice = EvaluateMerchantPrice(basePrice, merchantPct);
        bool exceedsCapacity = scaledPrice > safeCap;
        int deficit = Math.Max(0, scaledPrice - safeBalance);
        string status = exceedsCapacity
            ? "exceeds_capacity"
            : deficit > 0
                ? "insufficient_balance"
                : "ok";
        return new SanctumWalletCheck(
            BasePrice: Math.Max(0, basePrice),
            ScaledPrice: scaledPrice,
            WalletBalance: safeBalance,
            WalletCapacity: safeCap,
            Deficit: deficit,
            Status: status,
            CanAfford: !exceedsCapacity && deficit == 0,
            ExceedsCapacity: exceedsCapacity);
    }

    /// <summary>Validates a bounded (price, capacity) pair before persisting: rejects scaledPrice &gt; capacity.</summary>
    public static bool TryValidateBoundedPricePair(int basePrice, int merchantPct, int walletCapacity, out int scaledPrice, out string? error)
    {
        scaledPrice = EvaluateMerchantPrice(basePrice, merchantPct);
        if (walletCapacity < 0 || scaledPrice > walletCapacity)
        {
            error = $"Scaled merchant price ({scaledPrice}) exceeds wallet capacity ({Math.Max(0, walletCapacity)}).";
            return false;
        }
        error = null;
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);

        foreach (var spec in Rows)
        {
            if (!Values.TryGetValue(spec.Id, out int val)) continue;
            if (ru.Count >= 3) break;
            if (spec.Mode == FormulaMode.L)
            {
                ru.Add($"{spec.LabelRu} ≤ {val}");
                en.Add($"{spec.LabelEn} <= {val}");
            }
            else
            {
                ru.Add($"{spec.LabelRu} {val}%");
                en.Add($"{spec.LabelEn} {val}%");
            }
        }

        if (Values.Count > 3)
        {
            int rest = Values.Count - 3;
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
                TitleRu: "Святилище",
                TitleEn: "Sanctum",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
