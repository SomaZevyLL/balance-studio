using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record TempestRowSpec(
    string Key,
    uint StatId,
    string LabelRu,
    string LabelEn);

/// <summary>
/// V14-19 Map Tempests configuration (F-profile section <c>"tempest"</c>).
/// Supports either the Radiant storm (<see cref="Stat.MapTempestUberRadiatingWeight"/> +1) OR
/// relative weights (<c>0..1000</c>) across the 7 ExplodingStormBuffs temple storms.
/// Radiant is mutually exclusive with non-zero temple weights.
/// </summary>
public sealed record TempestConfig(
    bool Enabled,
    bool Radiant,
    ImmutableDictionary<string, int> Weights)
{
    public const string SectionSlug = "tempest";
    public const int MinWeight = 0;
    public const int MaxWeight = 1000;
    public const uint RadiantStatId = Stat.MapTempestUberRadiatingWeight;

    public static readonly IReadOnlyList<TempestRowSpec> Rows =
    [
        new("massive_storm", Stat.MapTempestMassiveStormWeight, "Гиганты", "Giants"),
        new("tiny_storm", Stat.MapTempestTinyStormWeight, "Миниатюры", "Miniatures"),
        new("crit_storm", Stat.MapTempestCritStormWeight, "Критические удары", "Critical strikes"),
        new("replenishing_storm", Stat.MapTempestReplenishingStormWeight, "Пополнение", "Replenishment"),
        new("status_immunity_storm", Stat.MapTempestStatusImmunityStormWeight, "Невосприимчивость", "Immunity"),
        new("corrupted_drops_storm", Stat.MapTempestCorruptedDropsWeight, "Осквернение", "Corruption"),
        new("uber_rarity_storm", Stat.MapTempestUberRarityStormWeight, "Редкость", "Rarity"),
    ];

    public static readonly IReadOnlyDictionary<string, TempestRowSpec> ByKey =
        Rows.ToDictionary(r => r.Key, StringComparer.Ordinal);

    public static readonly IReadOnlySet<uint> AllTempestStatIds =
        new HashSet<uint>(Rows.Select(r => r.StatId).Append(RadiantStatId));

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "radiant", "weights" };

    public static readonly TempestConfig Default = new(
        Enabled: false,
        Radiant: false,
        Weights: ImmutableDictionary<string, int>.Empty.WithComparers(StringComparer.Ordinal));

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect => Enabled && (Radiant || Weights.Count > 0);

    public bool TryFindCustomMapStatConflict(LeagueMechanicsConfig? leaguesCfg, out uint conflictingStatId)
    {
        conflictingStatId = 0;
        if (!HasActiveEffect || leaguesCfg is null || !leaguesCfg.Enabled || leaguesCfg.CustomMapStats is not { Count: > 0 })
            return false;

        foreach (var entry in leaguesCfg.CustomMapStats)
        {
            if (entry.StatId == 0 || entry.Value == 0) continue;
            if (Radiant)
            {
                if (entry.StatId == RadiantStatId)
                {
                    conflictingStatId = entry.StatId;
                    return true;
                }
            }
            else
            {
                foreach (var (key, w) in Weights)
                {
                    if (w > 0 && ByKey.TryGetValue(key, out var spec) && spec.StatId == entry.StatId)
                    {
                        conflictingStatId = entry.StatId;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);
            w.WriteBoolean("radiant", Radiant);
            w.WritePropertyName("weights");
            w.WriteStartObject();
            if (!Radiant)
            {
                foreach (string key in Weights.Keys.OrderBy(k => k, StringComparer.Ordinal))
                {
                    if (!ByKey.ContainsKey(key)) continue;
                    int val = Weights[key];
                    if (val > 0)
                        w.WriteNumber(key, Math.Clamp(val, 1, MaxWeight));
                }
            }
            w.WriteEndObject();
            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static V14ValidationResult Validate(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid Tempest configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static TempestConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out TempestConfig config,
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
                errorMessage = "Tempest config must be a JSON object.";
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
        bool radiant = false;
        var weightsBuilder = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.Ordinal);

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedEn))
                        enabled = parsedEn;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "radiant":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedRad))
                        radiant = parsedRad;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'radiant' must be a boolean.";
                        return false;
                    }
                    break;

                case "weights":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'weights' must be a JSON object.";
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
                            errorMessage = "'weights' must be a JSON object.";
                            return false;
                        }
                        break;
                    }

                    foreach (var wp in prop.Value.EnumerateObject())
                    {
                        if (!ByKey.ContainsKey(wp.Name))
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Unknown temple storm key '{wp.Name}'.";
                                return false;
                            }
                            continue;
                        }

                        if (wp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            continue;

                        if (wp.Value.ValueKind != JsonValueKind.Number)
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = $"Weight for '{wp.Name}' must be an integer between {MinWeight} and {MaxWeight}.";
                                return false;
                            }
                            continue;
                        }

                        int w;
                        if (V14JsonStrict.TryGetStrictInt32(wp.Value, out int parsedW))
                        {
                            if (parsedW is < MinWeight or > MaxWeight)
                            {
                                if (strict)
                                {
                                    errorStatus = 422;
                                    errorCode = "range";
                                    errorMessage = $"Weight for '{wp.Name}' must be between {MinWeight} and {MaxWeight}.";
                                    return false;
                                }
                                parsedW = Math.Clamp(parsedW, MinWeight, MaxWeight);
                            }
                            w = parsedW;
                        }
                        else if (strict)
                        {
                            errorStatus = 422;
                            errorCode = "range";
                            errorMessage = $"Weight for '{wp.Name}' must be an integer between {MinWeight} and {MaxWeight}.";
                            return false;
                        }
                        else if (V14JsonStrict.TryGetStrictDouble(wp.Value, out double approx))
                        {
                            w = Math.Clamp((int)Math.Round(approx, MidpointRounding.AwayFromZero), MinWeight, MaxWeight);
                        }
                        else
                        {
                            continue;
                        }

                        if (w > 0)
                            weightsBuilder[wp.Name] = w;
                    }
                    break;
            }
        }

        if (radiant && weightsBuilder.Count > 0)
        {
            if (strict)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = "Radiant storm cannot be combined with non-zero temple storm weights.";
                return false;
            }
            // Radiant takes precedence on tolerant disk loads.
            weightsBuilder.Clear();
        }

        config = new TempestConfig(enabled, radiant, weightsBuilder.ToImmutable());
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        if (Radiant)
            return ("Сияющая буря", "Radiant storm");

        var ru = new List<string>(4);
        var en = new List<string>(4);
        foreach (var spec in Rows)
        {
            if (!Weights.TryGetValue(spec.Key, out int w) || w <= 0) continue;
            if (ru.Count >= 3) break;
            string ws = w.ToString(CultureInfo.InvariantCulture);
            ru.Add($"{spec.LabelRu} ({ws})");
            en.Add($"{spec.LabelEn} ({ws})");
        }
        if (Weights.Count > 3)
        {
            int rest = Weights.Count - 3;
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
                TitleRu: "Бури",
                TitleEn: "Tempests",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
