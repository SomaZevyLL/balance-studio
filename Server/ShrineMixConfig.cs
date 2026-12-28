using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace BalanceStudio;

public sealed record ShrineMixPair(string Source, string Bonus, int Seconds);

/// <summary>
/// V14-40 Shrine Combinations configuration (F-profile section <c>"shrines"</c>).
/// Pairs up to 8 unique standard shrine triggers with an additional standard shrine buff and duration (1..45s).
/// </summary>
public sealed record ShrineMixConfig(
    bool Enabled,
    ImmutableArray<ShrineMixPair> Pairs)
{
    public const string SectionSlug = "shrines";
    public const int MaxPairs = 8;
    public const int MinSeconds = 1;
    public const int MaxSeconds = 45;
    public const int MaxIdLength = 64;

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal) { "enabled", "pairs" };
    static readonly HashSet<string> PairKeys = new(StringComparer.Ordinal) { "source", "bonus", "seconds" };

    public static readonly ShrineMixConfig Default = new(
        Enabled: false,
        Pairs: ImmutableArray<ShrineMixPair>.Empty);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect => Enabled && Pairs.Length > 0;

    public static bool HasV13ShrineConflict(LeagueMechanicsConfig? leaguesCfg)
    {
        if (leaguesCfg is null || !leaguesCfg.Enabled) return false;
        if (leaguesCfg.GetValue("shrine_extra_effects", 0) > 0) return true;
        if (leaguesCfg.CustomMapStats is { Count: > 0 } list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].StatId == Stat.MapShrinesHaveXAdditionalEffects && list[i].Value > 0)
                    return true;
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
            w.WritePropertyName("pairs");
            w.WriteStartArray();
            foreach (var p in Pairs.OrderBy(static x => x.Source, StringComparer.Ordinal))
            {
                w.WriteStartObject();
                w.WriteString("source", p.Source);
                w.WriteString("bonus", p.Bonus);
                w.WriteNumber("seconds", Math.Clamp(p.Seconds, MinSeconds, MaxSeconds));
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
        if (!TryParse(raw, strict, out var cfg, out int status, out string? code, out string? err))
            return V14ValidationResult.Fail(status, code ?? "invalid", err ?? "Invalid shrine combinations configuration.");
        return V14ValidationResult.Success(cfg.ToCanonicalJsonElement(), cfg.HasActiveEffect);
    }

    public static ShrineMixConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        out ShrineMixConfig config,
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
                errorStatus = 400; errorCode = "invalid"; errorMessage = "Shrine combinations config must be a JSON object.";
                return false;
            }
            return true;
        }

        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, RootKeys, out string? unknownRoot))
        {
            errorStatus = 400; errorCode = "invalid"; errorMessage = $"Unexpected property '{unknownRoot}'.";
            return false;
        }

        bool enabled = false;
        var list = new List<ShrineMixPair>();
        var seenSources = new HashSet<string>(StringComparer.Ordinal);

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool parsedEn))
                        enabled = parsedEn;
                    else if (strict)
                    {
                        errorStatus = 400; errorCode = "invalid"; errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "pairs":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400; errorCode = "invalid"; errorMessage = "'pairs' must be an array.";
                            return false;
                        }
                        break;
                    }
                    if (prop.Value.ValueKind != JsonValueKind.Array)
                    {
                        if (strict)
                        {
                            errorStatus = 400; errorCode = "invalid"; errorMessage = "'pairs' must be an array.";
                            return false;
                        }
                        break;
                    }

                    foreach (var el in prop.Value.EnumerateArray())
                    {
                        if (el.ValueKind != JsonValueKind.Object)
                        {
                            if (strict)
                            {
                                errorStatus = 400; errorCode = "invalid"; errorMessage = "Each shrine pair must be a JSON object.";
                                return false;
                            }
                            continue;
                        }
                        if (strict && !V14JsonStrict.CheckAllowedKeys(el, PairKeys, out string? unknownPairKey))
                        {
                            errorStatus = 400; errorCode = "invalid"; errorMessage = $"Unexpected pair property '{unknownPairKey}'.";
                            return false;
                        }
                        if (!el.TryGetProperty("source", out var srcEl) || !V14JsonStrict.TryGetStrictString(srcEl, out string rawSrc)
                            || !el.TryGetProperty("bonus", out var bonEl) || !V14JsonStrict.TryGetStrictString(bonEl, out string rawBon))
                        {
                            if (strict)
                            {
                                errorStatus = 400; errorCode = "invalid"; errorMessage = "Each shrine pair requires string 'source' and 'bonus'.";
                                return false;
                            }
                            continue;
                        }
                        string src = rawSrc.Trim();
                        string bon = rawBon.Trim();
                        if (src.Length is 0 or > MaxIdLength || bon.Length is 0 or > MaxIdLength)
                        {
                            if (strict)
                            {
                                errorStatus = 422; errorCode = "range"; errorMessage = "Shrine effect identifier is out of bounds.";
                                return false;
                            }
                            continue;
                        }
                        if (string.Equals(src, bon, StringComparison.Ordinal))
                        {
                            if (strict)
                            {
                                errorStatus = 422; errorCode = "range"; errorMessage = "Main and extra shrine effects must be different.";
                                return false;
                            }
                            continue;
                        }
                        if (!seenSources.Add(src))
                        {
                            if (strict)
                            {
                                errorStatus = 422; errorCode = "range"; errorMessage = "Each main shrine effect can only be configured once.";
                                return false;
                            }
                            continue;
                        }

                        int seconds = 15;
                        if (el.TryGetProperty("seconds", out var secEl))
                        {
                            if (V14JsonStrict.TryGetStrictInt32(secEl, out int parsedSec))
                            {
                                if (parsedSec is < MinSeconds or > MaxSeconds)
                                {
                                    if (strict)
                                    {
                                        errorStatus = 422; errorCode = "range";
                                        errorMessage = $"Shrine duration must be between {MinSeconds} and {MaxSeconds} seconds.";
                                        return false;
                                    }
                                    parsedSec = Math.Clamp(parsedSec, MinSeconds, MaxSeconds);
                                }
                                seconds = parsedSec;
                            }
                            else if (strict)
                            {
                                errorStatus = 422; errorCode = "range";
                                errorMessage = $"Shrine duration must be an integer between {MinSeconds} and {MaxSeconds}.";
                                return false;
                            }
                            else if (V14JsonStrict.TryGetStrictDouble(secEl, out double approx))
                            {
                                seconds = Math.Clamp((int)Math.Round(approx, MidpointRounding.AwayFromZero), MinSeconds, MaxSeconds);
                            }
                        }
                        else if (strict)
                        {
                            errorStatus = 400; errorCode = "invalid"; errorMessage = "Each shrine pair requires integer 'seconds'.";
                            return false;
                        }

                        if (list.Count >= MaxPairs)
                        {
                            if (strict)
                            {
                                errorStatus = 422; errorCode = "range"; errorMessage = $"At most {MaxPairs} shrine combinations are allowed.";
                                return false;
                            }
                            break;
                        }
                        list.Add(new ShrineMixPair(src, bon, seconds));
                    }
                    break;
            }
        }

        list.Sort(static (a, b) => StringComparer.Ordinal.Compare(a.Source, b.Source));
        config = new ShrineMixConfig(enabled, list.Count == 0 ? ImmutableArray<ShrineMixPair>.Empty : [.. list]);
        return true;
    }

    public (string DetailRu, string DetailEn)? DescribeChange(Func<string, bool, string>? titleResolver = null)
    {
        if (!HasActiveEffect) return null;
        var ru = new List<string>(3);
        var en = new List<string>(3);
        for (int i = 0; i < Pairs.Length && i < 2; i++)
        {
            var p = Pairs[i];
            string srcRu = titleResolver?.Invoke(p.Source, true) ?? p.Source;
            string bonRu = titleResolver?.Invoke(p.Bonus, true) ?? p.Bonus;
            string srcEn = titleResolver?.Invoke(p.Source, false) ?? p.Source;
            string bonEn = titleResolver?.Invoke(p.Bonus, false) ?? p.Bonus;
            if (V14JsonStrict.HasCyrillic(srcEn)) srcEn = "Shrine";
            if (V14JsonStrict.HasCyrillic(bonEn)) bonEn = "Bonus";
            string sec = p.Seconds.ToString(CultureInfo.InvariantCulture);
            ru.Add($"{srcRu} + {bonRu} ({sec} с)");
            en.Add($"{srcEn} + {bonEn} ({sec}s)");
        }
        if (Pairs.Length > 2)
        {
            int rest = Pairs.Length - 2;
            ru.Add($"+{rest}");
            en.Add($"+{rest} more");
        }
        return (string.Join(" · ", ru), string.Join(" · ", en));
    }

    public IReadOnlyList<V14PublicRule> BuildPublicRules(Func<string, bool, string>? titleResolver = null)
    {
        if (!HasActiveEffect) return [];
        var described = DescribeChange(titleResolver);
        if (described is null) return [];
        return
        [
            new V14PublicRule(
                Slug: SectionSlug,
                TitleRu: "Сочетания святилищ",
                TitleEn: "Shrine combinations",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
