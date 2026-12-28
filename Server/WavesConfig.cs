using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record WavesRowSpec(
    string Key,
    string LabelRu,
    string LabelEn,
    string Group,
    double BaseValue,
    double Min,
    double Max,
    bool IsInteger,
    bool Writable);

public sealed record WavesBonusConfig(
    bool Enabled = false,
    int FromWave = 1,
    string? ItemKey = null,
    int Count = 1)
{
    public static readonly WavesBonusConfig Default = new();

    public bool IsDefault =>
        !Enabled
        && FromWave == 1
        && string.IsNullOrEmpty(ItemKey)
        && Count == 1;
}

/// <summary>
/// V14-15 Simulacrum waves configuration (F-profile section <c>"waves"</c>).
/// Manages strictly the 10 writable <c>simulacrum_*</c> SystemSettings keys, exposes the 2 unused
/// read-only keys (<c>simulacrum_monsters_per_wave</c>, <c>simulacrum_wave_monsters</c>) in meta,
/// and configures an optional single-stack wave bonus via <see cref="RewardPolicy"/>.
/// Valdo keys (<c>valdo_*</c>) remain owned exclusively by the <c>"gamba_valdo"</c> layer and are rejected with 422.
/// </summary>
public sealed record WavesConfig(
    bool Enabled,
    ImmutableDictionary<string, double> Values,
    WavesBonusConfig Bonus)
{
    public const string SectionSlug = "waves";
    public const int MinWave = 1;
    public const int MaxWave = 15;

    public static readonly IReadOnlyList<WavesRowSpec> Rows =
    [
        // Primary wave settings (6)
        new("simulacrum_population_scale_pct", "Объём волны", "Wave scale", "wave", 100, 10, 300, IsInteger: true, Writable: true),
        new("simulacrum_pack_size", "Размер группы", "Pack size", "wave", 15, 10, 20, IsInteger: true, Writable: true),
        new("simulacrum_pack_interval_ms", "Интервал, мс", "Interval, ms", "wave", 750, 250, 5000, IsInteger: true, Writable: true),
        new("simulacrum_active_limit", "Активные враги", "Active enemies", "wave", 100, 20, 100, IsInteger: true, Writable: true),
        new("simulacrum_boss_chance_pct", "Шанс босса", "Boss chance", "wave", 25, 0, 100, IsInteger: false, Writable: true),
        new("simulacrum_unique_chance_pct", "Шанс уникальной награды", "Unique reward chance", "wave", 25, 0, 100, IsInteger: false, Writable: true),
        // Progress weights (4)
        new("simulacrum_progress_normal", "Обычные", "Normal", "progress", 1, 1, 100, IsInteger: true, Writable: true),
        new("simulacrum_progress_magic", "Магические", "Magic", "progress", 2, 1, 100, IsInteger: true, Writable: true),
        new("simulacrum_progress_rare", "Редкие", "Rare", "progress", 4, 1, 100, IsInteger: true, Writable: true),
        new("simulacrum_progress_unique", "Уникальные", "Unique", "progress", 25, 1, 100, IsInteger: true, Writable: true),
        // Unused read-only keys (2)
        new("simulacrum_monsters_per_wave", "Врагов за волну", "Enemies per wave", "unused", 12, 12, 12, IsInteger: true, Writable: false),
        new("simulacrum_wave_monsters", "Число врагов", "Enemy count", "unused", 80, 80, 80, IsInteger: true, Writable: false),
    ];

    public static readonly IReadOnlyDictionary<string, WavesRowSpec> ByKey =
        Rows.ToDictionary(r => r.Key, StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "values", "bonus" };
    static readonly HashSet<string> BonusKeys = new(StringComparer.Ordinal) { "enabled", "fromWave", "itemKey", "count" };

    public static readonly WavesConfig Default = new(
        Enabled: false,
        Values: ImmutableDictionary<string, double>.Empty.WithComparers(StringComparer.Ordinal),
        Bonus: WavesBonusConfig.Default);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect => Enabled && (Values.Count > 0 || Bonus.Enabled);

    public bool HasActiveSettings => Enabled && Values.Count > 0;

    public bool HasActiveBonus => Enabled && Bonus.Enabled && !string.IsNullOrEmpty(Bonus.ItemKey);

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
                double val = Values[key];
                if (!double.IsFinite(val)) continue;
                if (spec.IsInteger)
                    w.WriteNumber(key, (int)Math.Round(val, MidpointRounding.AwayFromZero));
                else
                    w.WriteNumber(key, Math.Round(val, 2, MidpointRounding.AwayFromZero));
            }
            w.WriteEndObject();
            w.WritePropertyName("bonus");
            w.WriteStartObject();
            w.WriteBoolean("enabled", Bonus.Enabled);
            w.WriteNumber("fromWave", Math.Clamp(Bonus.FromWave, MinWave, MaxWave));
            if (string.IsNullOrEmpty(Bonus.ItemKey))
                w.WriteNull("itemKey");
            else
                w.WriteString("itemKey", Bonus.ItemKey);
            w.WriteNumber("count", Math.Max(1, Bonus.Count));
            w.WriteEndObject();
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static V14ValidationResult Validate(
        JsonElement raw,
        bool strict,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error, baseLookup, isRetired))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid Simulacrum waves configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static WavesConfig ReadFromV14(
        V14Config? v14,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _, baseLookup, isRetired) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out WavesConfig config,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage,
        Func<string, ItemCatalog.BaseType?>? baseLookup = null,
        Func<string, bool>? isRetired = null)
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
                errorMessage = "Simulacrum waves config must be a JSON object.";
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
        var valuesBuilder = ImmutableDictionary.CreateBuilder<string, double>(StringComparer.Ordinal);
        bool bonusEnabled = false;
        int bonusFromWave = 1;
        string? bonusItemKey = null;
        int bonusCount = 1;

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
                        if (!ByKey.TryGetValue(vp.Name, out var spec))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Key '{vp.Name}' is not accepted by Simulacrum waves settings.";
                                return false;
                            }
                            continue;
                        }

                        if (!spec.Writable)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Key '{vp.Name}' is read-only and cannot be modified.";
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
                                errorMessage = $"Setting '{vp.Name}' must be a numeric value.";
                                return false;
                            }
                            continue;
                        }

                        double normalizedVal;
                        if (spec.IsInteger)
                        {
                            if (V14JsonStrict.TryGetStrictInt32(vp.Value, out int iv))
                            {
                                if (iv < spec.Min || iv > spec.Max)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 422;
                                        errorCode = "range";
                                        errorMessage = $"Setting '{vp.Name}' must be an integer between {spec.Min} and {spec.Max}.";
                                        return false;
                                    }
                                    iv = (int)Math.Clamp(iv, spec.Min, spec.Max);
                                }
                                normalizedVal = iv;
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
                                normalizedVal = Math.Clamp(Math.Round(approx, MidpointRounding.AwayFromZero), spec.Min, spec.Max);
                            }
                            else
                            {
                                continue;
                            }
                        }
                        else
                        {
                            if (!V14JsonStrict.TryGetStrictDouble(vp.Value, out double dv))
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Setting '{vp.Name}' must be a finite number between {spec.Min} and {spec.Max}.";
                                    return false;
                                }
                                continue;
                            }
                            if (dv < spec.Min || dv > spec.Max)
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Setting '{vp.Name}' must be between {spec.Min} and {spec.Max}.";
                                    return false;
                                }
                                dv = Math.Clamp(dv, spec.Min, spec.Max);
                            }
                            normalizedVal = Math.Round(dv, 2, MidpointRounding.AwayFromZero);
                        }

                        if (Math.Abs(normalizedVal - spec.BaseValue) > 1e-9)
                            valuesBuilder[spec.Key] = normalizedVal;
                    }
                    break;

                case "bonus":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                        break;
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
                    if (strict && !V14JsonStrict.CheckAllowedKeys(prop.Value, BonusKeys, out string? unknownBonus))
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = $"Unexpected property 'bonus.{unknownBonus}'.";
                        return false;
                    }

                    foreach (var bp in prop.Value.EnumerateObject())
                    {
                        switch (bp.Name)
                        {
                            case "enabled":
                                if (V14JsonStrict.TryGetStrictBool(bp.Value, out bool parsedBEn))
                                    bonusEnabled = parsedBEn;
                                else if (strict)
                                {
                                    errorStatus = 400;
                                    errorCode = "invalid";
                                    errorMessage = "'bonus.enabled' must be a boolean.";
                                    return false;
                                }
                                break;

                            case "fromWave":
                                if (bp.Value.ValueKind != JsonValueKind.Number)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 400;
                                        errorCode = "invalid";
                                        errorMessage = $"'bonus.fromWave' must be an integer between {MinWave} and {MaxWave}.";
                                        return false;
                                    }
                                    break;
                                }
                                if (V14JsonStrict.TryGetStrictInt32(bp.Value, out int parsedWave))
                                {
                                    if (parsedWave is < MinWave or > MaxWave)
                                    {
                                        if (strict)
                                        {
                                            errorStatus = 422;
                                            errorCode = "range";
                                            errorMessage = $"'bonus.fromWave' must be between {MinWave} and {MaxWave}.";
                                            return false;
                                        }
                                        parsedWave = Math.Clamp(parsedWave, MinWave, MaxWave);
                                    }
                                    bonusFromWave = parsedWave;
                                }
                                else if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"'bonus.fromWave' must be an integer between {MinWave} and {MaxWave}.";
                                    return false;
                                }
                                else if (V14JsonStrict.TryGetStrictDouble(bp.Value, out double approxWave))
                                {
                                    bonusFromWave = Math.Clamp((int)Math.Round(approxWave, MidpointRounding.AwayFromZero), MinWave, MaxWave);
                                }
                                break;

                            case "itemKey":
                                if (bp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                                {
                                    bonusItemKey = null;
                                }
                                else if (V14JsonStrict.TryGetStrictString(bp.Value, out string parsedKey))
                                {
                                    string clean = parsedKey.Trim();
                                    bonusItemKey = clean.Length == 0 ? null : clean;
                                }
                                else if (strict)
                                {
                                    errorStatus = 400;
                                    errorCode = "invalid";
                                    errorMessage = "'bonus.itemKey' must be a string or null.";
                                    return false;
                                }
                                break;

                            case "count":
                                if (bp.Value.ValueKind != JsonValueKind.Number)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 400;
                                        errorCode = "invalid";
                                        errorMessage = "'bonus.count' must be a positive integer.";
                                        return false;
                                    }
                                    break;
                                }
                                if (V14JsonStrict.TryGetStrictInt32(bp.Value, out int parsedCount))
                                {
                                    if (parsedCount < 1)
                                    {
                                        if (strict)
                                        {
                                            errorStatus = 422;
                                            errorCode = "range";
                                            errorMessage = "'bonus.count' must be at least 1.";
                                            return false;
                                        }
                                        parsedCount = 1;
                                    }
                                    bonusCount = parsedCount;
                                }
                                else if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = "'bonus.count' must be a positive integer.";
                                    return false;
                                }
                                else if (V14JsonStrict.TryGetStrictDouble(bp.Value, out double approxCount))
                                {
                                    bonusCount = Math.Max(1, (int)Math.Round(approxCount, MidpointRounding.AwayFromZero));
                                }
                                break;
                        }
                    }
                    break;
            }
        }

        // Validate bonus reward item against RewardPolicy (allowed 7 currencies, catalog existence, !IsRetired, 1..MaxStack).
        if (bonusEnabled)
        {
            if (!RewardPolicy.TryResolve(bonusItemKey, bonusCount, out _, out _, out string? policyErr, baseLookup, isRetired))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = policyErr ?? "Invalid Simulacrum bonus reward.";
                    return false;
                }
                bonusEnabled = false;
                bonusItemKey = null;
                bonusCount = 1;
            }
        }
        else if (bonusItemKey is not null)
        {
            if (!RewardPolicy.TryResolve(bonusItemKey, bonusCount, out _, out int maxStack, out string? policyErr, baseLookup, isRetired))
            {
                if (strict)
                {
                    errorStatus = 422;
                    errorCode = "range";
                    errorMessage = policyErr ?? "Invalid Simulacrum bonus reward.";
                    return false;
                }
                bonusItemKey = null;
                bonusCount = 1;
            }
            else if (bonusCount > maxStack)
            {
                bonusCount = maxStack;
            }
        }
        else if (bonusCount > 1000)
        {
            if (strict)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = "'bonus.count' exceeds maximum stack limit.";
                return false;
            }
            bonusCount = 1;
        }

        config = new WavesConfig(
            Enabled: enabled,
            Values: valuesBuilder.ToImmutable(),
            Bonus: new WavesBonusConfig(bonusEnabled, bonusFromWave, bonusItemKey, bonusCount));
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(4);
        var en = new List<string>(4);

        if (Values.TryGetValue("simulacrum_population_scale_pct", out double pop))
        {
            string s = ((int)Math.Round(pop)).ToString(CultureInfo.InvariantCulture);
            ru.Add($"объём {s}%");
            en.Add($"scale {s}%");
        }
        if (Values.TryGetValue("simulacrum_pack_interval_ms", out double ms))
        {
            string s = ((int)Math.Round(ms)).ToString(CultureInfo.InvariantCulture);
            ru.Add($"интервал {s} мс");
            en.Add($"interval {s} ms");
        }
        if (Values.TryGetValue("simulacrum_boss_chance_pct", out double boss))
        {
            string s = boss.ToString("0.##", CultureInfo.InvariantCulture);
            ru.Add($"босс {s}%");
            en.Add($"boss {s}%");
        }
        int remainingSettings = Values.Count
            - (Values.ContainsKey("simulacrum_population_scale_pct") ? 1 : 0)
            - (Values.ContainsKey("simulacrum_pack_interval_ms") ? 1 : 0)
            - (Values.ContainsKey("simulacrum_boss_chance_pct") ? 1 : 0);
        if (remainingSettings > 0)
        {
            ru.Add($"параметров +{remainingSettings}");
            en.Add($"settings +{remainingSettings}");
        }
        if (HasActiveBonus && Bonus.ItemKey is not null)
        {
            string itemRu = RewardPolicy.ByItemKey.TryGetValue(Bonus.ItemKey, out var cur) ? cur.NameRu : "валюта";
            string itemEn = cur is not null ? cur.NameEn : "currency";
            ru.Add($"бонус с волны {Bonus.FromWave}: {Bonus.Count}× {itemRu}");
            en.Add($"bonus from wave {Bonus.FromWave}: {Bonus.Count}x {itemEn}");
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
                TitleRu: "Симулякр (волны)",
                TitleEn: "Simulacrum waves",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
