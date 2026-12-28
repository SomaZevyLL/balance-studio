using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

/// <summary>
/// V14-28 Restored tattoos configuration (F-profile section <c>"tattoos"</c>).
/// Controls declarative currency drop-pool overlays for DropDisabled (40) and Forbidden (7) tattoos,
/// strictly scoped to verified server leagues, ordinary Atlas map areas, MonsterKill drops, and MinAreaLevel.
/// </summary>
public sealed record TattoosConfig(
    bool Enabled,
    ImmutableArray<string> Leagues,
    ImmutableArray<string> AreaIds,
    int MinLevel,
    ImmutableDictionary<string, double> Weights)
{
    public const string SectionSlug = "tattoos";
    public const int MinLevelMin = 1;
    public const int MinLevelMax = 100;
    public const int DefaultMinLevel = 68;
    public const int MaxLeagues = 16;
    public const int MaxLeagueIdLength = 64;
    public const int MaxAreas = 512;
    public const int MaxAreaIdLength = 128;
    public const int MaxWeights = 47;
    public const double MinWeight = 0.0;
    public const double MaxWeight = 1.0;
    public const double WeightStep = 0.01;

    public const string ForbiddenIdPrefix = "Metadata/Items/Currency/AncestralTattooSpecialUnique7";

    public sealed record ForbiddenClassInfo(int Order, string Suffix, string LabelRu, string LabelEn)
    {
        public string ExpectedId => ForbiddenIdPrefix + Suffix;
    }

    public static readonly IReadOnlyList<ForbiddenClassInfo> ForbiddenClasses =
    [
        new(0, "Ranger", "Охотница", "Ranger"),
        new(1, "Duelist", "Дуэлянт", "Duelist"),
        new(2, "Marauder", "Дикарь", "Marauder"),
        new(3, "Templar", "Жрец", "Templar"),
        new(4, "Witch", "Ведьма", "Witch"),
        new(5, "Shadow", "Бандит", "Shadow"),
        new(6, "Scion", "Дворянка", "Scion"),
    ];

    public static readonly IReadOnlyDictionary<string, ForbiddenClassInfo> ForbiddenById =
        ForbiddenClasses.ToDictionary(c => c.ExpectedId, StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal)
    {
        "enabled",
        "leagues",
        "areaIds",
        "minLevel",
        "weights",
    };

    public static readonly TattoosConfig Default = new(
        Enabled: false,
        Leagues: ImmutableArray<string>.Empty,
        AreaIds: ImmutableArray<string>.Empty,
        MinLevel: DefaultMinLevel,
        Weights: ImmutableDictionary<string, double>.Empty.WithComparers(StringComparer.Ordinal));

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect =>
        Enabled
        && Leagues.Length > 0
        && AreaIds.Length > 0
        && Weights.Count > 0;

    public static bool IsVerifiedForbiddenId(string? id) =>
        !string.IsNullOrEmpty(id) && ForbiddenById.ContainsKey(id);

    public static bool TryGetForbiddenClass(string? id, out ForbiddenClassInfo info)
    {
        if (!string.IsNullOrEmpty(id) && ForbiddenById.TryGetValue(id, out var found))
        {
            info = found;
            return true;
        }
        info = default!;
        return false;
    }

    public JsonElement ToCanonicalJsonElement()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteBoolean("enabled", Enabled);

            w.WritePropertyName("leagues");
            w.WriteStartArray();
            foreach (string lg in Leagues.OrderBy(x => x, StringComparer.Ordinal))
                w.WriteStringValue(lg);
            w.WriteEndArray();

            w.WritePropertyName("areaIds");
            w.WriteStartArray();
            foreach (string area in AreaIds.OrderBy(x => x, StringComparer.Ordinal))
                w.WriteStringValue(area);
            w.WriteEndArray();

            w.WriteNumber("minLevel", Math.Clamp(MinLevel, MinLevelMin, MinLevelMax));

            w.WritePropertyName("weights");
            w.WriteStartObject();
            foreach (string id in Weights.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                double val = Weights[id];
                if (!double.IsFinite(val) || val <= 0.0) continue;
                double rounded = NormalizeWeight(val);
                if (rounded <= 0.0) continue;
                w.WriteNumber(id, rounded);
            }
            w.WriteEndObject();

            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static double NormalizeWeight(double value)
    {
        if (!double.IsFinite(value)) return 0.0;
        double clamped = Math.Clamp(value, MinWeight, MaxWeight);
        return Math.Round(clamped, 2, MidpointRounding.AwayFromZero);
    }

    public static bool IsValidWeightStep(double value)
    {
        if (!double.IsFinite(value)) return false;
        double scaled = value * 100.0;
        return Math.Abs(scaled - Math.Round(scaled)) <= 1e-6;
    }

    public static TattoosConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static V14ValidationResult ValidateStatic(JsonElement raw, bool strict)
    {
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? error))
            return V14ValidationResult.Fail(status, code ?? "invalid", error ?? "Invalid restored tattoos configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out TattoosConfig config,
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
                errorMessage = "Restored tattoos configuration must be a JSON object.";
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
        int minLevel = DefaultMinLevel;
        var leaguesList = new List<string>();
        var seenLeagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var areasList = new List<string>();
        var seenAreas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var weightsBuilder = ImmutableDictionary.CreateBuilder<string, double>(StringComparer.Ordinal);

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

                case "minLevel":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'minLevel' must be an integer between 1 and 100.";
                            return false;
                        }
                        minLevel = DefaultMinLevel;
                        break;
                    }
                    if (prop.Value.ValueKind != JsonValueKind.Number)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'minLevel' must be an integer between 1 and 100.";
                            return false;
                        }
                        break;
                    }
                    if (V14JsonStrict.TryGetStrictInt32(prop.Value, out int parsedLevel))
                    {
                        if (parsedLevel < MinLevelMin || parsedLevel > MinLevelMax)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"'minLevel' must be between {MinLevelMin} and {MinLevelMax}.";
                                return false;
                            }
                            parsedLevel = Math.Clamp(parsedLevel, MinLevelMin, MinLevelMax);
                        }
                        minLevel = parsedLevel;
                    }
                    else if (strict)
                    {
                        errorStatus = 422;
                        errorCode = "range";
                        errorMessage = $"'minLevel' must be an integer between {MinLevelMin} and {MinLevelMax}.";
                        return false;
                    }
                    else if (V14JsonStrict.TryGetStrictDouble(prop.Value, out double approxLevel))
                    {
                        minLevel = Math.Clamp((int)Math.Round(approxLevel, MidpointRounding.AwayFromZero), MinLevelMin, MinLevelMax);
                    }
                    break;

                case "leagues":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'leagues' must be an array of league identifiers.";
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
                            errorMessage = "'leagues' must be an array of league identifiers.";
                            return false;
                        }
                        break;
                    }
                    foreach (var item in prop.Value.EnumerateArray())
                    {
                        if (!V14JsonStrict.TryGetStrictString(item, out string rawLeague))
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "Each entry in 'leagues' must be a non-empty string.";
                                return false;
                            }
                            continue;
                        }
                        string lg = rawLeague.Trim();
                        if (lg.Length == 0)
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "League identifiers must not be empty.";
                                return false;
                            }
                            continue;
                        }
                        if (lg.Length > MaxLeagueIdLength)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"League identifier exceeds {MaxLeagueIdLength} characters.";
                                return false;
                            }
                            continue;
                        }
                        if (!seenLeagues.Add(lg))
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = $"Duplicate league identifier '{lg}'.";
                                return false;
                            }
                            continue;
                        }
                        if (leaguesList.Count >= MaxLeagues)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"At most {MaxLeagues} leagues may be selected.";
                                return false;
                            }
                            break;
                        }
                        leaguesList.Add(lg);
                    }
                    break;

                case "areaIds":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'areaIds' must be an array of Atlas map area identifiers.";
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
                            errorMessage = "'areaIds' must be an array of Atlas map area identifiers.";
                            return false;
                        }
                        break;
                    }
                    foreach (var item in prop.Value.EnumerateArray())
                    {
                        if (!V14JsonStrict.TryGetStrictString(item, out string rawArea))
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "Each entry in 'areaIds' must be a non-empty string.";
                                return false;
                            }
                            continue;
                        }
                        string area = rawArea.Trim();
                        if (area.Length == 0)
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "Area identifiers must not be empty.";
                                return false;
                            }
                            continue;
                        }
                        if (area.Length > MaxAreaIdLength)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Area identifier exceeds {MaxAreaIdLength} characters.";
                                return false;
                            }
                            continue;
                        }
                        if (!seenAreas.Add(area))
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = $"Duplicate area identifier '{area}'.";
                                return false;
                            }
                            continue;
                        }
                        if (areasList.Count >= MaxAreas)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"At most {MaxAreas} areas may be selected.";
                                return false;
                            }
                            break;
                        }
                        areasList.Add(area);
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

                    int seenWeightEntries = 0;
                    foreach (var wp in prop.Value.EnumerateObject())
                    {
                        seenWeightEntries++;
                        if (seenWeightEntries > MaxWeights)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"At most {MaxWeights} tattoo weight entries are allowed.";
                                return false;
                            }
                            break;
                        }

                        string id = wp.Name.Trim();
                        if (id.Length == 0)
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "Tattoo identifier must not be empty.";
                                return false;
                            }
                            continue;
                        }

                        if (wp.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                            continue;

                        if (!V14JsonStrict.TryGetStrictDouble(wp.Value, out double rawWeight))
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = $"Weight for '{id}' must be a finite number.";
                                return false;
                            }
                            continue;
                        }

                        if (rawWeight < MinWeight || rawWeight > MaxWeight)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"Weight for '{id}' must be between 0 and 1.";
                                return false;
                            }
                            rawWeight = Math.Clamp(rawWeight, MinWeight, MaxWeight);
                        }

                        if (strict && !IsValidWeightStep(rawWeight))
                        {
                            errorStatus = 422;
                            errorCode = "range";
                            errorMessage = $"Weight for '{id}' must use step 0.01.";
                            return false;
                        }

                        double normalized = NormalizeWeight(rawWeight);
                        if (normalized > 0.0)
                            weightsBuilder[id] = normalized;
                    }
                    break;
            }
        }

        if (strict && enabled)
        {
            if (leaguesList.Count == 0)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = "At least one active league must be selected when restored tattoos are enabled.";
                return false;
            }
            if (areasList.Count == 0)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = "At least one verified Atlas map area must be selected when restored tattoos are enabled.";
                return false;
            }
        }

        leaguesList.Sort(StringComparer.Ordinal);
        areasList.Sort(StringComparer.Ordinal);

        config = new TattoosConfig(
            Enabled: enabled,
            Leagues: [.. leaguesList],
            AreaIds: [.. areasList],
            MinLevel: minLevel,
            Weights: weightsBuilder.ToImmutable());
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        string ru = string.Format(
            CultureInfo.InvariantCulture,
            "татуировок: {0} · лиг: {1} · карт: {2} · от ур. {3}",
            Weights.Count,
            Leagues.Length,
            AreaIds.Length,
            MinLevel);
        string en = string.Format(
            CultureInfo.InvariantCulture,
            "{0} tattoo(s) · {1} league(s) · {2} map(s) · lvl {3}+",
            Weights.Count,
            Leagues.Length,
            AreaIds.Length,
            MinLevel);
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
                TitleRu: "Возвращённые татуировки",
                TitleEn: "Restored tattoos",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
