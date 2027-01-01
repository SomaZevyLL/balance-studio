using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace BalanceStudio;

public enum FormulaMode
{
    P,
    T,
    T1,
    T3600,
    Tick,
    Delay,
    Charge,
    Cost,
    Capacity,
    Plus,
    PlusL,
    Cap,
    Fort,
    Chill,
    Slow,
    Radius,
    Alert,
    Lock,
    Depth,
    I,
    I1,
    I5,
    C1,
    C30,
    C40,
    C60,
    C75,
    C90,
    C100,
    C255,
    C3600,
    C10000,
    D,
    D4,
    B,
    L,
    W,
    R,
}

public sealed record FormulaRowSpec(
    string Id,
    string LabelRu,
    string LabelEn,
    FormulaMode Mode,
    string Unit = "",
    bool PreserveDecimal = false,
    int MinPositive = 1,
    bool PreserveNegativeSign = false,
    int DefaultDepthStart = 100,
    string? RouteOverride = null);

public sealed record FormulaPresetSpec(
    string Id,
    string TitleRu,
    string TitleEn,
    IReadOnlyDictionary<string, JsonElement> Values);

public sealed record FormulaSheetSpec(
    string Slug,
    string Route,
    string TitleRu,
    string TitleEn,
    IReadOnlyList<FormulaRowSpec> Rows,
    IReadOnlyList<FormulaPresetSpec>? Presets = null);

public readonly record struct QuantityEffectiveSnapshot(
    int Version,
    bool Active,
    string? Text,
    bool Consistent);

public sealed record FormulaCatalogCounts(
    int All,
    int Editable,
    int Calc,
    int Diagnostic);

public sealed record FormulaCatalogRowDto(
    int Index,
    string Group,
    string Label,
    bool Editable,
    string Source,
    bool Active,
    string Text,
    int Version,
    bool Conflict,
    string? SheetRoute,
    string? SheetLabel,
    string Id = "",
    string Role = "diagnostic",
    string Tier = "hidden",
    string Domain = "",
    string Note = "",
    string Expression = "",
    string Takes = "",
    string Unit = "",
    string Origin = "",
    string? CanonicalRoute = null,
    string? FieldAnchor = null);

public sealed record FormulaCatalogPage(
    bool Available,
    int Page,
    int Total,
    int TotalCatalog,
    int QuantitiesVersion,
    IReadOnlyList<FormulaCatalogRowDto> Rows,
    FormulaCatalogCounts? Counts = null);

public sealed record FormulaCatalogDetailResult(
    bool Available,
    bool Found,
    int QuantitiesVersion,
    FormulaCatalogRowDto? Row);

public sealed record FormulaApplyResult(
    bool Ok,
    int Status,
    string? Code,
    string? Error,
    int PublishedCount,
    int QuantitiesVersion,
    IReadOnlyList<string> Conflicts);

/// <summary>
/// Safe §F formula template engine: builds expressions strictly from validated typed numeric/structured parameters,
/// enforces fixed parameter names and order per formula ID, and pre-verifies syntax + decimal/double compilation + bounds.
/// Raw expression text from clients is never accepted or evaluated.
/// </summary>
public static class FormulaTemplateEngine
{
    static readonly string[] CodeOnlyNames = ["code"];
    static readonly string[] CapNames = ["code", "bonus"];
    static readonly string[] CapacityNames = ["code", "required", "stored_uses"];
    static readonly string[] ChillNames = ["code", "freeze", "chill", "reversed", "stat_reduction", "floor_val", "ceiling_val"];
    static readonly string[] SlowNames = ["code", "frozen", "slow_pct", "received_factor", "cap_90", "floor"];
    static readonly string[] LockNames = ["code", "remaining", "dt"];
    static readonly string[] AlertNames = ["code", "current", "delta"];
    static readonly string[] DepthNames = ["code", "depth", "qty_per_depth"];

    static readonly HashSet<string> CapAllowedIds = new(StringComparer.Ordinal)
    {
        "maximum_resistance",
        "maximum_block_chance",
        "maximum_spell_block_chance",
    };

    static readonly HashSet<string> PlusLKeys = new(StringComparer.Ordinal) { "extra", "limit" };
    static readonly HashSet<string> CapKeys = new(StringComparer.Ordinal) { "shift", "scale", "limit" };
    static readonly HashSet<string> DepthKeys = new(StringComparer.Ordinal) { "start", "scale" };

    public static bool TryGetFixedNames(string id, FormulaMode mode, out IReadOnlyList<string> names, out string? error)
    {
        names = CodeOnlyNames;
        error = null;

        if (string.IsNullOrWhiteSpace(id))
        {
            error = "Formula identifier is missing.";
            return false;
        }

        switch (mode)
        {
            case FormulaMode.Cap:
                if (!CapAllowedIds.Contains(id))
                {
                    error = $"Cap template is not allowed for '{id}'.";
                    return false;
                }
                names = CapNames;
                return true;

            case FormulaMode.Capacity:
                if (!string.Equals(id, "vaal_soul_capacity", StringComparison.Ordinal))
                {
                    error = $"Capacity template is not allowed for '{id}'.";
                    return false;
                }
                names = CapacityNames;
                return true;

            case FormulaMode.Chill:
                if (!string.Equals(id, "player_ailment_action_factor", StringComparison.Ordinal))
                {
                    error = $"Chill template is not allowed for '{id}'.";
                    return false;
                }
                names = ChillNames;
                return true;

            case FormulaMode.Slow:
                if (!string.Equals(id, "monster_action_speed_factor", StringComparison.Ordinal))
                {
                    error = $"Slow template is not allowed for '{id}'.";
                    return false;
                }
                names = SlowNames;
                return true;

            case FormulaMode.Lock:
                if (!string.Equals(id, "wave18_heist_lockdown_tick_live", StringComparison.Ordinal))
                {
                    error = $"Lock template is not allowed for '{id}'.";
                    return false;
                }
                names = LockNames;
                return true;

            case FormulaMode.Alert:
                if (!string.Equals(id, "wave18_heist_alert_clamp_live", StringComparison.Ordinal))
                {
                    error = $"Alert template is not allowed for '{id}'.";
                    return false;
                }
                names = AlertNames;
                return true;

            case FormulaMode.Depth:
                if (!string.Equals(id, "delve_reward_depth_quantity_pct", StringComparison.Ordinal))
                {
                    error = $"Depth template is not allowed for '{id}'.";
                    return false;
                }
                names = DepthNames;
                return true;

            default:
                names = CodeOnlyNames;
                return true;
        }
    }

    public static bool ValidateNames(string id, FormulaMode mode, IReadOnlyList<string>? candidateNames, out string? error)
    {
        if (!TryGetFixedNames(id, mode, out var expected, out error))
            return false;

        if (candidateNames is null || candidateNames.Count != expected.Count)
        {
            error = $"Formula '{id}' requires exact parameter signature [{string.Join(", ", expected)}].";
            return false;
        }

        for (int i = 0; i < expected.Count; i++)
        {
            if (!string.Equals(candidateNames[i], expected[i], StringComparison.Ordinal))
            {
                error = $"Formula '{id}' parameter mismatch at position {i}: expected '{expected[i]}', got '{candidateNames[i]}'.";
                return false;
            }
        }

        return true;
    }

    /// <summary>Parses a <c>takes</c> column string such as <c>"code; remaining, dt"</c> or
    /// <c>"code; bonus (+#% to max block)"</c> into ordered identifier names.</summary>
    public static IReadOnlyList<string> ParseTakes(string? takes)
    {
        if (string.IsNullOrWhiteSpace(takes))
            return [];

        // Strip parenthesized explanatory comments while tracking nested parentheses.
        var stripped = new StringBuilder(takes.Length);
        int parenDepth = 0;
        foreach (char ch in takes)
        {
            if (ch == '(') { parenDepth++; continue; }
            if (ch == ')') { if (parenDepth > 0) parenDepth--; continue; }
            if (parenDepth == 0) stripped.Append(ch);
        }

        var result = new List<string>();
        foreach (string rawPart in stripped.ToString().Split([';', ','], StringSplitOptions.RemoveEmptyEntries))
        {
            string trimmed = rawPart.Trim();
            if (trimmed.Length == 0) continue;
            int end = 0;
            while (end < trimmed.Length && (char.IsAsciiLetterOrDigit(trimmed[end]) || trimmed[end] is '_' or '.'))
                end++;
            if (end > 0 && (char.IsAsciiLetter(trimmed[0]) || trimmed[0] == '_'))
                result.Add(trimmed[..end]);
        }
        return result;
    }

    public static bool ValidateTakesAgainstFixedNames(string id, FormulaMode mode, string? takes, out string? error)
    {
        if (!TryGetFixedNames(id, mode, out var expected, out error))
            return false;

        var parsed = ParseTakes(takes);
        if (parsed.Count < expected.Count)
        {
            error = $"Signature mismatch for '{id}': expected at least {expected.Count} parameter(s), got {parsed.Count}.";
            return false;
        }

        for (int i = 0; i < expected.Count; i++)
        {
            if (!string.Equals(parsed[i], expected[i], StringComparison.Ordinal))
            {
                error = $"Signature mismatch for '{id}' at index {i}: expected '{expected[i]}', got '{parsed[i]}'.";
                return false;
            }
        }

        return true;
    }

    public static bool TryBuildExpression(
        FormulaRowSpec spec,
        JsonElement rawValue,
        bool strict,
        out string? expression,
        out bool isNeutral,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        expression = null;
        isNeutral = false;
        errorStatus = 422;
        errorCode = null;
        errorMessage = null;

        if (string.Equals(spec.Id, CurrencyExchangeEngine.GoldFeeQuantityId, StringComparison.Ordinal))
        {
            errorStatus = 409;
            errorCode = "conflict";
            errorMessage = "Currency exchange gold fee formula is reserved for the Currency Exchange engine.";
            return false;
        }

        if (spec.Mode == FormulaMode.R)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = "Read-only formula cannot be modified.";
            return false;
        }

        if (rawValue.ValueKind == JsonValueKind.String)
        {
            errorStatus = 422;
            errorCode = "invalid";
            errorMessage = "Raw formula expressions are not accepted from clients.";
            return false;
        }

        if (rawValue.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            isNeutral = true;
            return true;
        }

        static string Fmt(int v) => v.ToString(CultureInfo.InvariantCulture);

        switch (spec.Mode)
        {
            case FormulaMode.PlusL:
                return TryBuildPlusL(rawValue, strict, out expression, out isNeutral, out errorStatus, out errorCode, out errorMessage);

            case FormulaMode.Cap:
                return TryBuildCap(rawValue, strict, out expression, out isNeutral, out errorStatus, out errorCode, out errorMessage);

            case FormulaMode.Depth:
                return TryBuildDepth(spec, rawValue, strict, out expression, out isNeutral, out errorStatus, out errorCode, out errorMessage);

            case FormulaMode.L:
            {
                if (!TryReadStrictBoundedInt(rawValue, 1, 20, strict, out int lim, out errorStatus, out errorCode, out errorMessage))
                    return false;
                expression = $"min(code, {Fmt(lim)})";
                return true;
            }

            case FormulaMode.Plus:
            {
                if (!TryReadStrictBoundedInt(rawValue, 0, 3, strict, out int extra, out errorStatus, out errorCode, out errorMessage))
                    return false;
                if (extra == 0) { isNeutral = true; return true; }
                expression = $"code <= 0 ? code : code + {Fmt(extra)}";
                return true;
            }

            default:
            {
                var (min, max) = GetPercentBounds(spec.Mode);
                if (!TryReadStrictBoundedInt(rawValue, min, max, strict, out int p, out errorStatus, out errorCode, out errorMessage))
                    return false;
                if (p == 100)
                {
                    isNeutral = true;
                    return true;
                }
                expression = BuildScalarExpression(spec, p);
                return true;
            }
        }
    }

    static bool TryBuildPlusL(
        JsonElement raw,
        bool strict,
        out string? expression,
        out bool isNeutral,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        expression = null;
        isNeutral = false;
        errorStatus = 400;
        errorCode = null;
        errorMessage = null;

        if (raw.ValueKind != JsonValueKind.Object)
        {
            errorStatus = 422;
            errorCode = "invalid";
            errorMessage = "PlusL value must be an object with 'extra' and optional 'limit'.";
            return false;
        }
        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, PlusLKeys, out string? unknown))
        {
            errorStatus = 422;
            errorCode = "invalid";
            errorMessage = $"Unexpected property '{unknown}' in PlusL value.";
            return false;
        }

        int extra = 0;
        int? limit = null;
        if (raw.TryGetProperty("extra", out var extraEl) && extraEl.ValueKind != JsonValueKind.Null)
        {
            if (extraEl.ValueKind == JsonValueKind.String)
            {
                errorStatus = 422; errorCode = "invalid"; errorMessage = "Raw text is not allowed for 'extra'.";
                return false;
            }
            if (!TryReadStrictBoundedInt(extraEl, 0, 3, strict, out extra, out errorStatus, out errorCode, out errorMessage))
                return false;
        }
        if (raw.TryGetProperty("limit", out var limEl) && limEl.ValueKind != JsonValueKind.Null)
        {
            if (limEl.ValueKind == JsonValueKind.String)
            {
                errorStatus = 422; errorCode = "invalid"; errorMessage = "Raw text is not allowed for 'limit'.";
                return false;
            }
            if (!TryReadStrictBoundedInt(limEl, 1, 20, strict, out int parsedLim, out errorStatus, out errorCode, out errorMessage))
                return false;
            limit = parsedLim;
        }

        if (extra == 0 && limit is null)
        {
            isNeutral = true;
            return true;
        }

        string extraPart = extra > 0 ? $"(code <= 0 ? code : code + {extra.ToString(CultureInfo.InvariantCulture)})" : "code";
        expression = limit is int lim
            ? $"min({lim.ToString(CultureInfo.InvariantCulture)}, {extraPart})"
            : $"code <= 0 ? code : code + {extra.ToString(CultureInfo.InvariantCulture)}";
        return true;
    }

    static bool TryBuildCap(
        JsonElement raw,
        bool strict,
        out string? expression,
        out bool isNeutral,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        expression = null;
        isNeutral = false;
        errorStatus = 400;
        errorCode = null;
        errorMessage = null;

        if (raw.ValueKind != JsonValueKind.Object)
        {
            errorStatus = 422;
            errorCode = "invalid";
            errorMessage = "Cap value must be an object with 'shift', 'scale', and optional 'limit'.";
            return false;
        }
        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, CapKeys, out string? unknown))
        {
            errorStatus = 422;
            errorCode = "invalid";
            errorMessage = $"Unexpected property '{unknown}' in Cap value.";
            return false;
        }

        int shift = 0;
        int scale = 100;
        int? limit = null;
        if (raw.TryGetProperty("shift", out var shiftEl) && shiftEl.ValueKind != JsonValueKind.Null)
        {
            if (shiftEl.ValueKind == JsonValueKind.String)
            {
                errorStatus = 422; errorCode = "invalid"; errorMessage = "Raw text is not allowed for 'shift'.";
                return false;
            }
            if (!TryReadStrictBoundedInt(shiftEl, -15, 15, strict, out shift, out errorStatus, out errorCode, out errorMessage))
                return false;
        }
        if (raw.TryGetProperty("scale", out var scaleEl) && scaleEl.ValueKind != JsonValueKind.Null)
        {
            if (scaleEl.ValueKind == JsonValueKind.String)
            {
                errorStatus = 422; errorCode = "invalid"; errorMessage = "Raw text is not allowed for 'scale'.";
                return false;
            }
            if (!TryReadStrictBoundedInt(scaleEl, 50, 150, strict, out scale, out errorStatus, out errorCode, out errorMessage))
                return false;
        }
        if (raw.TryGetProperty("limit", out var limEl) && limEl.ValueKind != JsonValueKind.Null)
        {
            if (limEl.ValueKind == JsonValueKind.String)
            {
                errorStatus = 422; errorCode = "invalid"; errorMessage = "Raw text is not allowed for 'limit'.";
                return false;
            }
            if (!TryReadStrictBoundedInt(limEl, 1, 90, strict, out int parsedLim, out errorStatus, out errorCode, out errorMessage))
                return false;
            limit = parsedLim;
        }

        if (shift == 0 && scale == 100 && limit is null)
        {
            isNeutral = true;
            return true;
        }

        int baseWithShift = 75 + shift;
        string core = $"min(90, {baseWithShift.ToString(CultureInfo.InvariantCulture)} + round(bonus * {scale.ToString(CultureInfo.InvariantCulture)} / 100))";
        expression = limit is int lim
            ? $"min({lim.ToString(CultureInfo.InvariantCulture)}, {core})"
            : core;
        return true;
    }

    static bool TryBuildDepth(
        FormulaRowSpec spec,
        JsonElement raw,
        bool strict,
        out string? expression,
        out bool isNeutral,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        expression = null;
        isNeutral = false;
        errorStatus = 400;
        errorCode = null;
        errorMessage = null;

        if (raw.ValueKind != JsonValueKind.Object)
        {
            errorStatus = 422;
            errorCode = "invalid";
            errorMessage = "Depth value must be an object with 'start' and 'scale'.";
            return false;
        }
        if (strict && !V14JsonStrict.CheckAllowedKeys(raw, DepthKeys, out string? unknown))
        {
            errorStatus = 422;
            errorCode = "invalid";
            errorMessage = $"Unexpected property '{unknown}' in Depth value.";
            return false;
        }

        int start = Math.Clamp(spec.DefaultDepthStart, 2, 10000);
        int scale = 100;
        if (raw.TryGetProperty("start", out var startEl) && startEl.ValueKind != JsonValueKind.Null)
        {
            if (startEl.ValueKind == JsonValueKind.String)
            {
                errorStatus = 422; errorCode = "invalid"; errorMessage = "Raw text is not allowed for 'start'.";
                return false;
            }
            if (!TryReadStrictBoundedInt(startEl, 2, 10000, strict, out start, out errorStatus, out errorCode, out errorMessage))
                return false;
        }
        if (raw.TryGetProperty("scale", out var scaleEl) && scaleEl.ValueKind != JsonValueKind.Null)
        {
            if (scaleEl.ValueKind == JsonValueKind.String)
            {
                errorStatus = 422; errorCode = "invalid"; errorMessage = "Raw text is not allowed for 'scale'.";
                return false;
            }
            if (!TryReadStrictBoundedInt(scaleEl, 50, 150, strict, out scale, out errorStatus, out errorCode, out errorMessage))
                return false;
        }

        if (scale == 100)
        {
            isNeutral = true;
            return true;
        }

        string s = start.ToString(CultureInfo.InvariantCulture);
        string sMinus1 = (start - 1).ToString(CultureInfo.InvariantCulture);
        string sc = scale.ToString(CultureInfo.InvariantCulture);
        expression = $"depth <= {s} ? code : clamp(({sMinus1} + (depth - {s}) * {sc} / 100) * qty_per_depth, 0, 100000)";
        return true;
    }

    static bool TryReadStrictBoundedInt(
        JsonElement el,
        int min,
        int max,
        bool strict,
        out int value,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        value = 0;
        errorStatus = 422;
        errorCode = null;
        errorMessage = null;

        if (el.ValueKind != JsonValueKind.Number)
        {
            errorStatus = 422;
            errorCode = "invalid";
            errorMessage = $"Expected an integer between {min} and {max}.";
            return false;
        }

        if (!V14JsonStrict.TryGetStrictInt32(el, out int parsed))
        {
            if (strict)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = $"Value must be an integer between {min} and {max}.";
                return false;
            }
            if (!V14JsonStrict.TryGetStrictDouble(el, out double d))
            {
                errorStatus = 422;
                errorCode = "invalid";
                errorMessage = $"Value must be a finite integer between {min} and {max}.";
                return false;
            }
            parsed = (int)Math.Round(d, MidpointRounding.AwayFromZero);
        }

        if (parsed < min || parsed > max)
        {
            if (strict)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = $"Value {parsed} is out of allowed range [{min}..{max}].";
                return false;
            }
            parsed = Math.Clamp(parsed, min, max);
        }

        value = parsed;
        return true;
    }

    public static (int Min, int Max) GetPercentBounds(FormulaMode mode) => mode switch
    {
        FormulaMode.T or FormulaMode.T1 or FormulaMode.T3600 or FormulaMode.Tick or FormulaMode.Lock => (25, 300),
        FormulaMode.Delay => (10, 300),
        FormulaMode.Charge => (25, 400),
        FormulaMode.Cost => (10, 200),
        FormulaMode.Chill or FormulaMode.Slow or FormulaMode.D => (50, 100),
        _ => (50, 150),
    };

    static string BuildScalarExpression(FormulaRowSpec spec, int p)
    {
        string ps = p.ToString(CultureInfo.InvariantCulture);
        return spec.Mode switch
        {
            FormulaMode.P => $"code * {ps} / 100",
            FormulaMode.T => $"code * {ps} / 100",
            FormulaMode.T1 => $"code <= 0 ? 0 : max({Math.Max(1, spec.MinPositive).ToString(CultureInfo.InvariantCulture)}, round(code * {ps} / 100))",
            FormulaMode.T3600 => $"code <= 0 ? 0 : min(3600, code * {ps} / 100)",
            FormulaMode.Tick => $"code <= 0 ? 0 : min(60, ceil(round(code / 0.033) * {ps} / 100) * 0.033)",
            FormulaMode.Delay => $"code <= 0 ? 0 : code * {ps} / 100",
            FormulaMode.Charge => $"code <= 0 ? 0 : max(1, round(code * {ps} / 100))",
            FormulaMode.Cost => spec.PreserveDecimal
                ? $"code <= 0 ? 0 : code * {ps} / 100"
                : $"code <= 0 ? 0 : max(1, round(code * {ps} / 100))",
            FormulaMode.Capacity => $"code <= 0 ? 0 : ((required > 0 && stored_uses > 0) ? max(required, max(1, round(code * {ps} / 100))) : max(1, round(code * {ps} / 100)))",
            FormulaMode.Fort => $"clamp(1 - (1 - code) * {ps} / 100, 0, 1)",
            FormulaMode.Chill => $"(reversed != 0 || freeze > 0 || code <= 0 || chill <= 0) ? code : min(ceiling_val, max(floor_val, 1 - (chill * {ps} / 100 + stat_reduction) / 100))",
            FormulaMode.Slow => $"(frozen != 0 || code <= 0 || slow_pct <= 0) ? code : max(floor, cap_90 != 0 ? min(0.9, (1 - slow_pct * {ps} / 10000) * received_factor) : (1 - slow_pct * {ps} / 10000) * received_factor)",
            FormulaMode.Radius => $"max(-100, round((100 + code) * {ps} / 100) - 100)",
            FormulaMode.Alert => $"delta <= 0 ? code : clamp(current + delta * {ps} / 100, 0, 1)",
            FormulaMode.Lock => $"(remaining > 0 && dt > 0) ? max(0, remaining - dt * 100 / {ps}) : code",
            FormulaMode.I => $"code <= 0 ? 0 : max(0, round(code * {ps} / 100))",
            FormulaMode.I1 => $"code <= 0 ? 0 : max(1, round(code * {ps} / 100))",
            FormulaMode.I5 => $"code <= 0 ? 0 : max(5, round(code * {ps} / 100))",
            FormulaMode.C1 => $"clamp(code * {ps} / 100, 0, 1)",
            FormulaMode.C30 => $"clamp(code * {ps} / 100, 1, 30)",
            FormulaMode.C40 => $"clamp(code * {ps} / 100, 0, 40)",
            FormulaMode.C60 => $"clamp(code * {ps} / 100, 1, 60)",
            FormulaMode.C75 => $"clamp(code * {ps} / 100, 0, 75)",
            FormulaMode.C90 => (spec.PreserveNegativeSign || string.Equals(spec.Id, "charge_physical_reduction_capped", StringComparison.Ordinal))
                ? $"min(90, code * {ps} / 100)"
                : $"clamp(code * {ps} / 100, 0, 90)",
            FormulaMode.C100 => spec.PreserveNegativeSign
                ? $"clamp(code * {ps} / 100, -100, 100)"
                : $"clamp(code * {ps} / 100, 0, 100)",
            FormulaMode.C255 => $"clamp(floor(code * {ps} / 100), 1, 255)",
            FormulaMode.C3600 => $"clamp(code * {ps} / 100, 1, 3600)",
            FormulaMode.C10000 => $"clamp(code * {ps} / 100, 0, 10000)",
            FormulaMode.D => $"floor(max(0, code) * {ps} / 100)",
            FormulaMode.D4 => $"clamp(code * {ps} / 100, 0.1, 4)",
            FormulaMode.B => $"1 + (code - 1) * {ps} / 100",
            FormulaMode.W => $"max(10, round(code * {ps} / 1000) * 10)",
            _ => throw new ArgumentOutOfRangeException(nameof(spec), $"Unsupported formula mode '{spec.Mode}'."),
        };
    }

    public static bool ValidateAndCompile(
        string id,
        FormulaMode mode,
        string expression,
        IReadOnlyList<string> names,
        out Formula? decimalFormula,
        out Formula? doubleFormula,
        out string? error,
        bool preserveNegativeSign = false)
    {
        decimalFormula = null;
        doubleFormula = null;
        error = null;

        if (!ValidateNames(id, mode, names, out error))
            return false;

        if (string.IsNullOrWhiteSpace(expression) || string.Equals(expression.Trim(), "code", StringComparison.Ordinal))
        {
            error = $"Expression for '{id}' must not be empty or neutral 'code'.";
            return false;
        }

        try
        {
            Formula.ValidateSyntax(expression, id);
            decimalFormula = Formula.Compile(expression, names, inDoubles: false);
            doubleFormula = Formula.Compile(expression, names, inDoubles: true);
        }
        catch (FormatException ex)
        {
            error = ex.Message;
            decimalFormula = null;
            doubleFormula = null;
            return false;
        }
        catch (Exception ex)
        {
            error = $"Failed to compile formula '{id}': {ex.Message}";
            decimalFormula = null;
            doubleFormula = null;
            return false;
        }

        if (!VerifyCompiledFormula(mode, decimalFormula, doubleFormula, preserveNegativeSign, out error))
        {
            decimalFormula = null;
            doubleFormula = null;
            return false;
        }

        return true;
    }

    static bool VerifyCompiledFormula(FormulaMode mode, Formula decFormula, Formula dblFormula, bool preserveNegativeSign, out string? error)
    {
        error = null;
        var probes = BuildVerificationProbes(mode, preserveNegativeSign);
        bool observedChange = false;

        foreach (double[] probe in probes)
        {
            double dblResult;
            decimal decResult;
            try
            {
                dblResult = dblFormula.RunDouble(probe);
                var decArgs = new decimal[probe.Length];
                for (int i = 0; i < probe.Length; i++)
                    decArgs[i] = Convert.ToDecimal(probe[i], CultureInfo.InvariantCulture);
                decResult = decFormula.Run(decArgs);
            }
            catch (OverflowException)
            {
                error = $"Formula overflowed during verification in mode {mode}.";
                return false;
            }
            catch (Exception ex)
            {
                error = $"Formula evaluation failed in mode {mode}: {ex.Message}";
                return false;
            }

            if (!double.IsFinite(dblResult))
            {
                error = $"Formula produced non-finite value ({dblResult}) in mode {mode}.";
                return false;
            }

            if (!CheckModeResultBounds(mode, dblResult, preserveNegativeSign) || !CheckModeResultBounds(mode, (double)decResult, preserveNegativeSign))
            {
                error = $"Formula result {dblResult} violated bounds for mode {mode}.";
                return false;
            }

            if (Math.Abs(dblResult - probe[0]) > 1e-9 || Math.Abs((double)decResult - probe[0]) > 1e-9)
                observedChange = true;
        }

        if (!observedChange)
        {
            error = $"Formula in mode {mode} produced no measurable change on any control input.";
            return false;
        }

        return true;
    }

    static bool CheckModeResultBounds(FormulaMode mode, double value, bool preserveNegativeSign) => mode switch
    {
        FormulaMode.Fort or FormulaMode.Alert or FormulaMode.C1 => value is >= 0d and <= 1d,
        FormulaMode.Tick => value is >= 0d and <= 60d,
        FormulaMode.T3600 => value is >= 0d and <= 3600d,
        FormulaMode.C30 => value is >= 1d and <= 30d,
        FormulaMode.C40 => value is >= 0d and <= 40d,
        FormulaMode.C60 => value is >= 1d and <= 60d,
        FormulaMode.C75 => value is >= 0d and <= 75d,
        FormulaMode.C90 => preserveNegativeSign ? value <= 90d : value is >= 0d and <= 90d,
        FormulaMode.C100 => preserveNegativeSign ? value is >= -100d and <= 100d : value is >= 0d and <= 100d,
        FormulaMode.C255 => value is >= 1d and <= 255d,
        FormulaMode.C3600 => value is >= 1d and <= 3600d,
        FormulaMode.C10000 => value is >= 0d and <= 10000d,
        FormulaMode.D4 => value is >= 0.1d and <= 4d,
        FormulaMode.Depth => value is >= 0d and <= 100000d,
        FormulaMode.Radius => value >= -100d,
        FormulaMode.W => value >= 10d,
        _ => double.IsFinite(value),
    };

    static double[][] BuildVerificationProbes(FormulaMode mode, bool preserveNegativeSign) => mode switch
    {
        FormulaMode.Cap =>
        [
            [75d, 0d],
            [79d, 4d],
            [90d, 20d],
            [95d, 20d],
            [70d, -5d],
        ],
        FormulaMode.Capacity =>
        [
            [0d, 0d, 0d],
            [20d, 10d, 2d],
            [40d, 10d, 4d],
            [100d, 20d, 5d],
        ],
        FormulaMode.Chill =>
        [
            [0.8d, 0d, 20d, 0d, 0d, 0.7d, 1.0d],
            [0.7d, 1d, 20d, 0d, 0d, 0.7d, 1.0d],
            [1.1d, 0d, 20d, 1d, 0d, 0.7d, 1.3d],
            [0.9d, 0d, 10d, 0d, 5d, 0.7d, 1.0d],
        ],
        FormulaMode.Slow =>
        [
            [0.7d, 0d, 30d, 1.0d, 1d, 0.0d],
            [0.0d, 1d, 30d, 1.0d, 1d, 0.0d],
            [0.8d, 0d, 20d, 1.0d, 0d, 0.5d],
            [0.9d, 0d, 5d, 1.0d, 1d, 0.0d],
        ],
        FormulaMode.Lock =>
        [
            [19.0d, 20.0d, 1.0d],
            [0.0d, 0.0d, 1.0d],
            [10.0d, 10.0d, 0.0d],
        ],
        FormulaMode.Alert =>
        [
            [0.3d, 0.2d, 0.1d],
            [0.5d, 0.5d, 0.0d],
            [0.95d, 0.9d, 0.2d],
        ],
        FormulaMode.Depth =>
        [
            [100d, 50d, 1d],
            [200d, 200d, 1d],
            [1500d, 1500d, 2d],
            [10500d, 10500d, 2d],
        ],
        FormulaMode.Fort => [[0.0d], [0.8d], [1.0d]],
        FormulaMode.C1 => [[0.0d], [0.4d], [1.0d]],
        FormulaMode.D4 => [[0.5d], [1.0d], [3.5d]],
        FormulaMode.B => [[1.0d], [1.5d], [2.5d]],
        FormulaMode.Tick => [[0.0d], [0.033d], [0.33d], [50.0d]],
        FormulaMode.L or FormulaMode.PlusL => [[0d], [3d], [12d], [25d]],
        FormulaMode.Plus => [[0d], [-1d], [1d], [4d]],
        FormulaMode.W => [[10d], [50d], [200d], [1000d]],
        FormulaMode.C90 when preserveNegativeSign => [[-20d], [0d], [40d], [89d]],
        FormulaMode.C90 => [[0d], [40d], [89d]],
        FormulaMode.Radius => [[-100d], [-50d], [0d], [50d], [100d]],
        FormulaMode.C100 when preserveNegativeSign => [[-90d], [0d], [10d], [40d], [100d], [1000d]],
        _ => [[0d], [10d], [40d], [100d], [1000d]],
    };

    public static object BuildMetaRow(FormulaRowSpec spec)
    {
        if (spec.Mode == FormulaMode.R)
        {
            return new
            {
                Id = spec.Id,
                Mode = "R",
            };
        }

        if (spec.Mode == FormulaMode.L)
        {
            return new
            {
                Id = spec.Id,
                Mode = "L",
                Unit = spec.Unit,
                Base = (int?)null,
                Min = 1,
                Max = 20,
                Step = 1,
            };
        }

        if (spec.Mode == FormulaMode.Plus)
        {
            return new
            {
                Id = spec.Id,
                Mode = "Plus",
                Unit = spec.Unit,
                Base = 0,
                Min = 0,
                Max = 3,
                Step = 1,
            };
        }

        if (spec.Mode == FormulaMode.PlusL)
        {
            return new
            {
                Id = spec.Id,
                Mode = "PlusL",
                Unit = spec.Unit,
                Fields = new object[]
                {
                    new { Key = "extra", Base = 0, Min = 0, Max = 3, Step = 1 },
                    new { Key = "limit", Base = (int?)null, Min = 1, Max = 20, Step = 1 },
                },
            };
        }

        if (spec.Mode == FormulaMode.Cap)
        {
            return new
            {
                Id = spec.Id,
                Mode = "Cap",
                Unit = spec.Unit,
                Fields = new object[]
                {
                    new { Key = "shift", Base = 0, Min = -15, Max = 15, Step = 1 },
                    new { Key = "scale", Base = 100, Min = 50, Max = 150, Step = 1 },
                    new { Key = "limit", Base = (int?)null, Min = 1, Max = 90, Step = 1 },
                },
            };
        }

        if (spec.Mode == FormulaMode.Depth)
        {
            return new
            {
                Id = spec.Id,
                Mode = "Depth",
                Unit = spec.Unit,
                Fields = new object[]
                {
                    new { Key = "start", Base = Math.Clamp(spec.DefaultDepthStart, 2, 10000), Min = 2, Max = 10000, Step = 1 },
                    new { Key = "scale", Base = 100, Min = 50, Max = 150, Step = 1 },
                },
            };
        }

        var (min, max) = GetPercentBounds(spec.Mode);
        return new
        {
            Id = spec.Id,
            Mode = spec.Mode.ToString(),
            Unit = string.IsNullOrEmpty(spec.Unit) ? "%" : spec.Unit,
            Base = 100,
            Min = min,
            Max = max,
            Step = 1,
        };
    }
}

/// <summary>
/// V14-05 Formula Library (read-only catalog of all <c>fx_quantities</c> rows on admin :7075)
/// and shared atomic scoped overlay engine for §F formula sheets.
/// </summary>
public sealed class FormulaLabEngine : IDisposable
{
    public const string SectionSlug = "formulas";
    public const int PageSize = 12;

    sealed record CatalogMetaRow(
        int Index,
        string Id,
        string Group,
        string DomainRu,
        string DomainEn,
        string DefaultLabelRu,
        string DefaultLabelEn,
        string Unit,
        string Takes,
        string Origin,
        string Note,
        string Expression,
        IReadOnlyList<string> ParsedTakes,
        string SearchCorpus);

    readonly record struct CuratedFormulaMeta(string Role, string Tier, string LabelRu, string LabelEn, string? CanonicalRoute = null, string? FieldAnchor = null);

    // Read-only classification of non-editable fx_quantities (33 Calc, 8 Pilot, 24 Reserve; rest = 386 Hidden).
    // Package 6 is intentionally deferred: Pilot & Reserve stay strictly read-only in Diagnostics.
    static readonly IReadOnlyDictionary<string, CuratedFormulaMeta> CuratedCatalogMeta =
        new Dictionary<string, CuratedFormulaMeta>(StringComparer.Ordinal)
        {
            // 33 Calculator / Reference formulas (Role = "calc", Tier = "calc")
            ["accuracy_rating_final"] = new("calc", "calc", "Итоговая меткость", "Final accuracy rating"),
            ["attack_speed_combined_pct"] = new("calc", "calc", "Суммарная скорость атаки", "Combined attack speed"),
            ["betrayal_rank_after_release"] = new("calc", "calc", "Освобождение члена Синдиката", "Betrayal rank after release", "#leagues/betrayal/calculations", null),
            ["character_spell_dodge_chance"] = new("calc", "calc", "Уворот от чар", "Spell dodge chance"),
            ["chill_shock_effect"] = new("calc", "calc", "Охлаждение и шок от удара по монстру", "Chill and shock effect on monster hit"),
            ["crit_effective_chance"] = new("calc", "calc", "Фактический шанс крита", "Effective critical strike chance"),
            ["drop_effective_player_iiq"] = new("calc", "calc", "Эффективное количество предметов", "Effective player item quantity"),
            ["drop_effective_player_iir"] = new("calc", "calc", "Эффективная редкость предметов", "Effective player item rarity"),
            ["effective_block_chance"] = new("calc", "calc", "Фактический блок", "Effective block chance"),
            ["effective_gem_level"] = new("calc", "calc", "Итоговый уровень гема", "Effective gem level"),
            ["effective_resistance"] = new("calc", "calc", "Итоговое сопротивление", "Effective resistance"),
            ["effective_suppression_chance"] = new("calc", "calc", "Фактическое подавление", "Effective spell suppression"),
            ["evasion_chance_clamped"] = new("calc", "calc", "Уклонение в панели персонажа", "Character sheet evasion chance", "#combat/guard", "v1406EvasionInspector"),
            ["experience_effective_monster_level"] = new("calc", "calc", "Эффективный уровень монстра", "Effective monster level for experience"),
            ["experience_level_penalty"] = new("calc", "calc", "Штраф опыта за разницу уровней", "Experience level penalty"),
            ["hit_chance"] = new("calc", "calc", "Шанс попадания", "Hit chance"),
            ["item_attribute_requirement_scaled"] = new("calc", "calc", "Требования предмета к характеристикам", "Scaled item attribute requirement"),
            ["item_mod_level_requirement"] = new("calc", "calc", "Требование уровня свойства", "Item modifier level requirement"),
            ["low_life_threshold_pct"] = new("calc", "calc", "Порог малого запаса здоровья", "Low life threshold"),
            ["map_area_effective_iiq"] = new("calc", "calc", "Количество предметов на карте", "Effective map item quantity"),
            ["map_area_effective_iir"] = new("calc", "calc", "Редкость предметов на карте", "Effective map item rarity"),
            ["map_kill_experience_scaled"] = new("calc", "calc", "Опыт за убийство на карте", "Scaled map kill experience"),
            ["maximum_life"] = new("calc", "calc", "Максимум здоровья", "Maximum life"),
            ["maximum_mana"] = new("calc", "calc", "Максимум маны", "Maximum mana"),
            ["maximum_ward"] = new("calc", "calc", "Максимум оберега", "Maximum ward"),
            ["monster_armour_pdr_pct"] = new("calc", "calc", "Физическая защита монстра от брони", "Monster physical reduction from armour"),
            ["progression_monster_experience"] = new("calc", "calc", "Итоговый опыт за монстра", "Final monster kill experience"),
            ["progression_party_xp_share"] = new("calc", "calc", "Доля опыта члена группы", "Party member experience share", "#combat/party", "v1422CardXp"),
            ["progression_passive_points"] = new("calc", "calc", "Очки пассивных навыков", "Passive skill points"),
            ["settlers_shipment_risk_pct"] = new("calc", "calc", "Риск морской доставки", "Settlers shipment risk"),
            ["skill_multistrike_count"] = new("calc", "calc", "Число ударов Double Strike", "Double Strike hit count"),
            ["stun_chance"] = new("calc", "calc", "Шанс оглушения", "Stun chance"),
            ["wave18_delve_rail_finale_waves"] = new("calc", "calc", "Расписание финальных волн Спуска", "Delve finale wave schedule", "#leagues/delve/calculations", null),

            // 8 Pilot candidates (deferred — strictly read-only in Diagnostics)
            ["bleed_moving_multiplier"] = new("diagnostic", "pilot", "Множитель кровотечения при движении", "Moving bleed damage multiplier"),
            ["drop_gold_base_for_level"] = new("diagnostic", "pilot", "Базовое золото по уровню зоны", "Base gold drop by area level"),
            ["harvest_crop_bargain_amount"] = new("diagnostic", "pilot", "Размер сделки урожая Жатвы", "Harvest crop bargain amount"),
            ["harvest_seed_colour_weight"] = new("diagnostic", "pilot", "Вес цвета семян Жатвы", "Harvest seed colour weight"),
            ["monster_experience_from_rarity"] = new("diagnostic", "pilot", "Бонус опыта от редкости монстра", "Monster experience bonus from rarity"),
            ["settlers_shipping_travel_sec"] = new("diagnostic", "pilot", "Время морской доставки Поселенцев", "Settlers shipping travel time"),
            ["sulphite_infusion_boss_grant"] = new("diagnostic", "pilot", "Выдача сульфита с босса карты", "Sulphite grant from map boss"),
            ["wave13_scarab_drop_weight"] = new("diagnostic", "pilot", "Вес выпадения скарабеев", "Scarab drop weight"),

            // 24 Reserve candidates (deferred — strictly read-only in Diagnostics)
            ["atlas_map_mod_effect_pct"] = new("diagnostic", "reserve", "Эффект свойств карт от Атласа", "Atlas map modifier effect"),
            ["atlas_notable_pack_size_pct"] = new("diagnostic", "reserve", "Размер пачек от значимых узлов Атласа", "Atlas notable pack size"),
            ["blind_less_pct"] = new("diagnostic", "reserve", "Штраф точности и уклонения от Ослепления", "Blind accuracy and evasion penalty"),
            ["blood_phylactery_max"] = new("diagnostic", "reserve", "Максимум филактерии крови", "Blood phylactery maximum"),
            ["corpse_mastery_life_recovery"] = new("diagnostic", "reserve", "Восстановление здоровья от мастерства трупов", "Corpse mastery life recovery"),
            ["crit_unarmed_multiplier"] = new("diagnostic", "reserve", "Множитель крита без оружия", "Unarmed critical multiplier"),
            ["culling_strike_life_threshold"] = new("diagnostic", "reserve", "Порог добивания по здоровью", "Culling strike life threshold"),
            ["cwdt_trigger_threshold"] = new("diagnostic", "reserve", "Порог срабатывания CWDT", "Cast when Damage Taken threshold"),
            ["drop_gold_rarity_scale"] = new("diagnostic", "reserve", "Влияние редкости на выпадение золота", "Gold drop rarity scaling"),
            ["drop_penalty_multiplier"] = new("diagnostic", "reserve", "Штраф добычи за разницу уровней", "Level difference drop penalty"),
            ["flask_ground_consecrated_radius"] = new("diagnostic", "reserve", "Радиус освящённой земли флакона", "Flask consecrated ground radius"),
            ["harvest_plot_pair_count"] = new("diagnostic", "reserve", "Число пар грядок Жатвы", "Harvest plot pair count"),
            ["knockback_distance_cells"] = new("diagnostic", "reserve", "Дальность отбрасывания в клетках", "Knockback distance in cells"),
            ["map_drop_chance_iiq_scale"] = new("diagnostic", "reserve", "Масштаб шанса карт от количества предметов", "Map drop chance scaling from IIQ"),
            ["map_scarab_quantity_factor"] = new("diagnostic", "reserve", "Множитель количества от скарабеев", "Map scarab quantity factor"),
            ["monster_rupture_duration"] = new("diagnostic", "reserve", "Длительность разрыва на монстрах", "Monster rupture duration"),
            ["monster_stun_duration_seconds"] = new("diagnostic", "reserve", "Длительность оглушения монстров", "Monster stun duration"),
            ["rampage_damage_pct"] = new("diagnostic", "reserve", "Бонус урона от Буйства", "Rampage damage bonus"),
            ["rampage_movement_pct"] = new("diagnostic", "reserve", "Бонус скорости от Буйства", "Rampage movement bonus"),
            ["taunt_duration_seconds"] = new("diagnostic", "reserve", "Длительность провокации", "Taunt duration"),
            ["trap_trigger_radius"] = new("diagnostic", "reserve", "Радиус срабатывания ловушек", "Trap trigger radius"),
            ["wave13_ultimatum_round_radius"] = new("diagnostic", "reserve", "Радиус арены раунда Ультиматума", "Ultimatum round arena radius"),
            ["wave13_ultimatum_ruin_damage"] = new("diagnostic", "reserve", "Урон разрушения в Ультиматуме", "Ultimatum ruin damage"),
        };

    // Exact DOM input/control anchors for editable formulas so "Open field" jumps and pulses directly.
    static readonly IReadOnlyDictionary<string, string> EditableFieldAnchors =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // V14-06 Guard (#combat/guard)
            ["armour_damage_reduction"] = "v1406_f_r_armour",
            ["maximum_resistance"] = "v1406_r_maxRes_shift",
            ["maximum_block_chance"] = "v1406_r_maxBlock_shift",
            ["maximum_spell_block_chance"] = "v1406_r_maxSpellBlock_shift",
            ["character_suppression_chance_capped"] = "v1406_f_r_suppChance",
            ["character_suppression_effect"] = "v1406_f_r_suppEffect",
            ["critical_damage"] = "v1406_f_r_critDmg",
            ["crit_damage_factor"] = "v1406_f_r_critFactor",
            ["critical_strike_chance"] = "v1406_f_r_critChance",
            ["fortification_duration_seconds"] = "v1406_f_r_fortDur",
            ["fortification_maximum"] = "v1406_f_r_fortMax",
            ["fortification_hit_damage_factor"] = "v1406_f_r_fortHit",
            ["elusive_avoid_pct"] = "v1406_f_r_elusiveAvoid",
            ["elusive_movement_pct"] = "v1406_f_r_elusiveMove",
            ["player_stun_duration_seconds"] = "v1406_f_r_stunDur",
            ["player_block_recovery_seconds"] = "v1406_f_r_blockRec",
            ["monster_life_regen_per_second"] = "v1406_f_r_monRegen",
            // V14-07 Ailments (#combat/ailments)
            ["ignite_base_duration_seconds"] = "v1407_f_r_ignite",
            ["bleed_base_duration_seconds"] = "v1407_f_r_bleed",
            ["poison_base_seconds"] = "v1407_f_r_poison",
            ["chill_duration_seconds"] = "v1407_f_r_chill",
            ["freeze_duration_seconds"] = "v1407_f_r_freeze",
            ["shock_duration_seconds"] = "v1407_f_r_shock",
            ["alternate_ailment_duration_seconds"] = "v1407_f_r_altDur",
            ["alternate_ailment_effect"] = "v1407_f_r_altEff",
            ["curse_magnitude_factor"] = "v1407_f_r_curseEff",
            ["wave15_curse_limit"] = "v1407_f_r_curseCap",
            ["impale_duration_scaled"] = "v1407_f_r_impaleDur",
            ["impale_hits_total"] = "v1407_f_r_impaleHits",
            ["impale_stored_damage"] = "v1407_f_r_impaleDmg",
            ["withered_stack_chaos_taken_pct"] = "v1407_f_r_withered",
            ["corrupted_blood_on_hit_dps"] = "v1407_f_r_cbDps",
            ["player_ailment_action_factor"] = "v1407_f_r_chillSlow",
            ["ailment_chill_cap"] = "v1407_f_r_chillCap",
            ["ailment_shock_cap"] = "v1407_f_r_shockCap",
            ["monster_action_speed_factor"] = "v1407_f_r_monSlow",
            // V14-08 Recovery (#combat/recovery)
            ["ward_restoration_delay_seconds"] = "v1408_f_r_wardDelay",
            ["energy_shield_recharge_delay_seconds"] = "v1408_f_r_esDelay",
            ["energy_shield_recharge_per_minute"] = "v1408_f_r_esRecharge",
            ["leech_max_per_instance"] = "v1408_f_r_leechInst",
            ["leech_max_per_second"] = "v1408_f_r_leechSec",
            ["recoup_rate_per_second"] = "v1408_f_r_recoupRate",
            ["mana_recoup_total"] = "v1408_f_r_manaRecoup",
            ["petrified_blood_deferred_loss"] = "v1408_f_r_pbDeferred",
            // V14-09 Charges (#combat/charges)
            ["charge_duration_ms"] = "v1409_f_r_duration",
            ["charge_maximum_standard"] = "v1409_pl_extra",
            ["charge_physical_reduction_capped"] = "v1409_f_r_physRed",
            ["charge_elemental_reduction_capped"] = "v1409_f_r_eleRed",
            ["rage_loss_delay_seconds"] = "v1409_f_r_rageDelay",
            ["rage_loss_per_second"] = "v1409_f_r_rageLoss",
            ["rage_maximum"] = "v1409_f_r_rageMax",
            // V14-10 Flasks (#combat/flasks)
            ["flask_max_charges"] = "v1410_f_r_maxCharges",
            ["flask_charges_per_use"] = "v1410_f_r_chargesPerUse",
            ["flask_charge_gain_multiplier"] = "v1410_f_r_chargeGain",
            ["flask_kill_charges"] = "v1410_f_r_killCharges",
            ["flask_effect_multiplier"] = "v1410_f_r_flaskEffect",
            ["flask_recovery_amount"] = "v1410_f_r_recoveryAmt",
            ["utility_flask_duration_seconds"] = "v1410_f_r_utilityDur",
            ["tincture_burn_per_second"] = "v1410_f_r_tincBurn",
            ["tincture_cooldown_seconds"] = "v1410_f_r_tincCd",
            ["tincture_effect_multiplier"] = "v1410_f_r_tincEffect",
            ["tincture_debuff_interval"] = "v1410_f_r_tincInterval",
            // V14-11 Skills (#combat/skills)
            ["vaal_soul_cost_required"] = "v1411_f_r_vaalCost",
            ["vaal_soul_capacity"] = "v1411_f_r_vaalCap",
            ["wave13_vaal_souls_per_sec"] = "v1411_f_r_vaalRate",
            ["mana_cost_final_multiplied"] = "v1411_f_r_manaCost",
            ["reservation_required_total"] = "v1411_f_r_reserved",
            ["golem_limit"] = "v1411_f_r_golems",
            ["totem_shared_limit"] = "v1411_f_r_totems",
            ["cooldown_recovery_rate"] = "v1411_f_r_cooldown",
            ["skill_area_radius_percent"] = "v1411_f_r_radius",
            ["projectile_speed_scaled"] = "v1411_f_r_projSpeed",
            ["skill_chain_count_final"] = "v1411_f_r_chains",
            ["righteous_fire_burn_dps"] = "v1411_f_r_rf",
            ["death_aura_scaled_dps"] = "v1411_f_r_deathAura",
            // V14-22 Party (#combat/party)
            ["party_monster_life_+%"] = "v1422_f_r_monsterLife",
            ["party_item_quantity_factor"] = "v1422_f_r_itemQty",
            // V14-20 Sockets (#crafting/sockets)
            ["socket_non_white_chance"] = "v1420_color",
            // Faustus (#economy/faustus)
            ["currency_exchange_gold_fee"] = "faustusGoldFee",
            // V14-39 Mercenaries (#leagues/mercenary/trarthus)
            ["mercenary_wager_gold_cost"] = "v1439WagerVal",
            ["mercenary_wager_refund_gold"] = "v1439RefundVal",
            // V14-17 Sanctum (#leagues/sanctum/formulas)
            ["wave18_sanctum_flat_loss"] = "v1417_f_r_flatLoss",
            ["wave18_sanctum_hit_resolve_loss"] = "v1417_f_r_hitLoss",
            ["wave18_sanctum_trap_loss"] = "v1417_f_r_trapLoss",
            ["wave18_sanctum_restore_amount"] = "v1417_f_r_restore",
            ["wave18_sanctum_rooms_visible"] = "v1417_f_r_rooms",
            ["wave18_sanctum_scaled_merchant"] = "v1417_f_r_merchant",
            ["wave18_sanctum_aegis_absorb"] = "v1417_f_r_aegisAbsorb",
            ["wave16_sanctum_inspiration_absorb"] = "v1417_f_r_inspAbsorb",
            ["wave18_sanctum_armour_mit_pct"] = "v1417_f_r_armourMit",
            ["wave18_sanctum_es_aegis"] = "v1417_f_r_esAegis",
            ["wave18_sanctum_evasion_avoid_pct"] = "v1417_f_r_evasion",
            ["sanctum_defy_death_resolve"] = "v1417_f_r_defyDeath",
            ["wave18_sanctum_scaled_aureus"] = "v1417_f_r_aureus",
            // V14-18 Encounters (#leagues/<league>/calculations)
            ["heist_reveal_marker_cost"] = "v1418_f_r_heistReveal",
            ["heist_modifier_scaled_value"] = "v1418_f_r_heistMod",
            ["wave18_heist_alert_clamp_live"] = "v1418_f_r_heistAlert",
            ["wave18_heist_lockdown_tick_live"] = "v1418_f_r_heistLock",
            ["ritual_altar_radius_cells"] = "v1418_f_r_ritualRadius",
            ["wave18_ritual_defer_cost_live"] = "v1418_f_r_ritualDeferCost",
            ["wave18_ritual_defer_discount"] = "v1418_f_r_ritualDeferDisc",
            ["wave18_ritual_max_rerolls"] = "v1418_f_r_ritualRerolls",
            ["wave18_ritual_reroll_cost_live"] = "v1418_f_r_ritualRerollCost",
            ["wave18_ritual_tribute_of"] = "v1418_f_r_ritualTribute",
            ["wave18_expedition_blast_radius_live"] = "v1418_f_r_expBlast",
            ["wave18_expedition_fuse_scale"] = "v1418_f_r_expFuse",
            ["wave18_expedition_place_range_live"] = "v1418_f_r_expRange",
            ["wave18_blight_tower_cost_live"] = "v1418_f_r_blightCost",
            ["wave18_blight_tower_more_mult"] = "v1418_f_r_blightDmg",
            ["blight_empower_aura_bonus"] = "v1418_f_r_blightAura",
            ["wave18_harvest_lifeforce_roll"] = "v1418_f_r_harvLife",
            ["harvest_blossom_drop_chance"] = "v1418_f_r_harvBlossom",
            ["harvest_grove_xp_scaled"] = "v1418_f_r_harvXp",
            ["harvest_tier_seed_chance"] = "v1418_f_r_harvTier",
            ["wave18_delve_pack_mult_live"] = "v1418_f_r_delvePack",
            ["delve_darkness_dps"] = "v1418_f_r_delveDark",
            ["delve_flare_duration_sec"] = "v1418_f_r_delveFlare",
            ["delve_light_radius"] = "v1418_f_r_delveLight",
            ["delve_dynamite_damage_pct"] = "v1418_f_r_delveDyn",
            ["delve_reward_depth_quantity_pct"] = "v1418DepthScale",
            ["wave18_abyss_spawn_chance_live"] = "v1418_f_r_abyssChance",
            ["abyss_encounter_base_count"] = "v1418_f_r_abyssCount",
            ["wave18_delirium_splinter_gain_live"] = "v1418_f_r_delirSplint",
            ["delirium_fog_depth_pct"] = "v1418_f_r_delirFog",
            ["delirium_monster_depth_pct"] = "v1418_f_r_delirMon",
            ["wave18_ultimatum_altar_life_live"] = "v1418_f_r_ultLife",
            ["wave18_ultimatum_conquer_radius"] = "v1418_f_r_ultRadius",
            ["wave18_ultimatum_survival_live"] = "v1418_f_r_ultSurv",
            ["ultimatum_exterminate_monster_count"] = "v1418_f_r_ultExt",
            ["beyond_boss_spawn_chance_pct"] = "v1418_f_r_beyBoss",
            ["beyond_merge_radius"] = "v1418_f_r_beyMerge",
            ["beyond_portal_chance_pct"] = "v1418_f_r_beyPortal",
            ["torment_spirit_taper_less_pct"] = "v1418_f_r_tormTaper",
            ["torment_spirit_touch_damage_taken_pct"] = "v1418_f_r_tormTouch",
            ["wave18_incursion_kill_sec_live"] = "v1418_f_r_incKill",
            ["legion_domain_timer_sec"] = "v1418_f_r_legDomain",
            ["settlers_shipment_dust_multiplier"] = "v1418_f_r_setDust",
        };

    sealed record CatalogMetaCache(
        int Revision,
        ImmutableArray<CatalogMetaRow> Rows,
        ImmutableDictionary<string, CatalogMetaRow> ById);

    sealed record EffectiveStateCache(
        int DataRevision,
        int QuantitiesVersion,
        string LeagueKey,
        ImmutableDictionary<string, (bool Active, string Text, string Source, bool Conflict)> States);

    readonly string _ownerId;
    internal LeagueRuntime? VerificationLeague { get; }
    readonly Action<string> _log;
    readonly Func<string?>? _activeCurrencyExchangeFormula;
    readonly Func<IReadOnlyList<IReadOnlyDictionary<string, object?>>?> _rowProvider;
    readonly Func<int> _revisionProvider;
    readonly Func<string, IReadOnlyDictionary<string, string>, IDisposable> _setScoped;
    readonly object _gate = new();

    readonly Dictionary<string, FormulaSheetSpec> _sheets = new(StringComparer.Ordinal);
    readonly Dictionary<string, (string SheetSlug, FormulaRowSpec Row)> _rowOwnership = new(StringComparer.Ordinal);
    readonly Dictionary<string, Dictionary<string, string>> _sheetOverrides = new(StringComparer.Ordinal);
    readonly Dictionary<string, string> _published = new(StringComparer.Ordinal);
    readonly Dictionary<string, (bool Active, string? Text)> _baselines = new(StringComparer.Ordinal);
    readonly HashSet<string> _conflicts = new(StringComparer.Ordinal);

    CatalogMetaCache? _metaCache;
    EffectiveStateCache? _effectiveCache;
    IDisposable? _scopedHandle;
    IDisposable? _v14Registration;
    V14Engine? _attachedV14;
    int _publishedVersion = -1;
    int _disposed;
    ImmutableArray<string> _lastDisposeConflicts = ImmutableArray<string>.Empty;

    public FormulaLabEngine(
        string ownerId,
        Action<string> log,
        Func<string?>? activeCurrencyExchangeFormula = null,
        Func<IReadOnlyList<IReadOnlyDictionary<string, object?>>?>? rowProvider = null,
        Func<int>? revisionProvider = null,
        Func<string, IReadOnlyDictionary<string, string>, IDisposable>? setScopedOverride = null,
        LeagueRuntime? verificationLeague = null)
    {
        _ownerId = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio" : ownerId.Trim();
        _log = log;
        _activeCurrencyExchangeFormula = activeCurrencyExchangeFormula;
        _rowProvider = rowProvider ?? LoadRowsFromGameData;
        _revisionProvider = revisionProvider ?? (() => GameData.Current.Revision);
        VerificationLeague = verificationLeague;
        _setScoped = setScopedOverride ?? ((owner, merged) => Quantities.SetScoped(owner, merged, ownHandle: false));
    }

    public string OwnerId => _ownerId;
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;
    public IReadOnlyList<string> LastDisposeConflicts => _lastDisposeConflicts;

    public int ActiveOverrideCount
    {
        get { lock (_gate) return _published.Count; }
    }

    public bool HasActiveScopedHandle
    {
        get { lock (_gate) return _scopedHandle is not null; }
    }

    public IReadOnlyList<string> CurrentConflicts
    {
        get
        {
            lock (_gate)
            {
                if (_conflicts.Count == 0) return [];
                return [.. _conflicts.OrderBy(x => x, StringComparer.Ordinal)];
            }
        }
    }

    static IReadOnlyList<IReadOnlyDictionary<string, object?>>? LoadRowsFromGameData()
    {
        // The mod script host exposes GameData, but does not reference GameServer.Storage directly.
        var store = typeof(GameData).GetProperty("Store")?.GetValue(null);
        if (store is null) return null;
        try
        {
            var loadRows = store.GetType().GetMethod("LoadRows", [typeof(string), typeof(string)]);
            if (loadRows?.Invoke(store, ["fx_quantities", "id"]) is IReadOnlyList<IReadOnlyDictionary<string, object?>> list)
                return list;
            if (loadRows?.Invoke(store, ["fx_quantities", "id"]) is IEnumerable<IReadOnlyDictionary<string, object?>> seq)
                return [.. seq];
            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Reads <see cref="Quantities.Active"/> and <see cref="Quantities.Text"/> between two reads of
    /// <see cref="Quantities.Version"/>, retrying if a concurrent layer mutates the table mid-read.</summary>
    public static QuantityEffectiveSnapshot ReadEffectiveSnapshot(
        string id,
        LeagueRuntime? league = null,
        Action? betweenVersionReadsHook = null,
        int maxAttempts = 8)
    {
        int attempts = Math.Clamp(maxAttempts, 1, 32);
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            int v1 = Quantities.Version;
            bool active = Quantities.Active(id, league);
            string? text = Quantities.Text(id, league);
            betweenVersionReadsHook?.Invoke();
            int v2 = Quantities.Version;
            if (v1 == v2)
                return new QuantityEffectiveSnapshot(v1, active, text, Consistent: true);
        }

        int finalVer = Quantities.Version;
        return new QuantityEffectiveSnapshot(finalVer, Quantities.Active(id, league), Quantities.Text(id, league), Consistent: false);
    }

    public IDisposable Register(V14Engine v14Engine)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(FormulaLabEngine));

        var desc = new V14SectionDescriptor
        {
            Slug = SectionSlug,
            ParentTab = "difficulty",
            TargetKey = "v1405",
            TitleRu = "Каталог и движок формул",
            TitleEn = "Formula library",
            Kind = V14SheetKind.R,
            IsPrivate = true,
            PublishRules = false,
            HandleReadAsync = (ctx, snap) => Task.FromResult(WebEditorServer.HandleFormulaLabRead(ctx, snap, this)),
        };

        var reg = v14Engine.Register(desc);
        lock (_gate)
        {
            _v14Registration = reg;
            _attachedV14 = v14Engine;
        }
        v14Engine.AttachFormulaLab(this);
        return reg;
    }

    public int GetCatalogCount()
    {
        lock (_gate)
        {
            var meta = EnsureMetaCacheLocked();
            return meta?.Rows.Length ?? 0;
        }
    }

    public bool ContainsFormulaId(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        lock (_gate)
        {
            var meta = EnsureMetaCacheLocked();
            return meta is not null && meta.ById.ContainsKey(id);
        }
    }

    public IDisposable RegisterSheet(FormulaSheetSpec sheet)
    {
        if (IsDisposed) throw new ObjectDisposedException(nameof(FormulaLabEngine));
        ArgumentNullException.ThrowIfNull(sheet);
        if (!V14Config.IsValidSlug(sheet.Slug))
            throw new ArgumentException($"Invalid formula sheet slug '{sheet.Slug}'.", nameof(sheet));
        if (sheet.Rows is null || sheet.Rows.Count == 0)
            throw new ArgumentException($"Formula sheet '{sheet.Slug}' must declare at least one row.", nameof(sheet));

        lock (_gate)
        {
            if (_sheets.ContainsKey(sheet.Slug))
                throw new InvalidOperationException($"Formula sheet '{sheet.Slug}' is already registered.");

            var meta = EnsureMetaCacheLocked()
                ?? throw new InvalidOperationException("Formula catalog is unavailable.");

            var localSeen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in sheet.Rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id))
                    throw new ArgumentException($"Formula sheet '{sheet.Slug}' contains an empty formula id.");
                if (string.Equals(row.Id, CurrencyExchangeEngine.GoldFeeQuantityId, StringComparison.Ordinal))
                    throw new InvalidOperationException($"Formula '{row.Id}' is reserved exclusively for CurrencyExchangeEngine.");
                if (!localSeen.Add(row.Id))
                    throw new InvalidOperationException($"Duplicate formula id '{row.Id}' in sheet '{sheet.Slug}'.");
                if (_rowOwnership.TryGetValue(row.Id, out var existing))
                    throw new InvalidOperationException($"Formula '{row.Id}' is already owned by sheet '{existing.SheetSlug}'.");
                if (!meta.ById.TryGetValue(row.Id, out var dbRow))
                    throw new ArgumentException($"Unknown formula id '{row.Id}' is not present in fx_quantities.");
                if (row.Mode != FormulaMode.R && !FormulaTemplateEngine.ValidateTakesAgainstFixedNames(row.Id, row.Mode, dbRow.Takes, out string? sigErr))
                    throw new ArgumentException(sigErr ?? $"Parameter signature mismatch for '{row.Id}'.");
            }

            _sheets[sheet.Slug] = sheet;
            foreach (var row in sheet.Rows)
                _rowOwnership[row.Id] = (sheet.Slug, row);
            _effectiveCache = null;
        }

        return new SheetRegistration(this, sheet.Slug);
    }

    void UnregisterSheet(string slug)
    {
        if (IsDisposed) return;
        lock (_gate)
        {
            if (!_sheets.Remove(slug, out var sheet))
                return;
            foreach (var row in sheet.Rows)
            {
                if (_rowOwnership.TryGetValue(row.Id, out var own) && own.SheetSlug == slug)
                    _rowOwnership.Remove(row.Id);
            }
            if (_sheetOverrides.Remove(slug))
                PublishMergedLocked(verifyLeague: null, betweenVersionReadsHook: null, allowRemoveOnConflict: true, out _);
            _effectiveCache = null;
        }
    }

    public FormulaApplyResult ApplySheetValues(
        string sheetSlug,
        IReadOnlyDictionary<string, JsonElement> rawValues,
        LeagueRuntime? verifyLeague = null,
        Action? betweenVersionReadsHook = null)
    {
        if (IsDisposed)
            return new(false, 503, "unavailable", "Formula engine is disposed.", 0, Quantities.Version, []);

        lock (_gate)
        {
            if (IsDisposed)
                return new(false, 503, "unavailable", "Formula engine is disposed.", 0, Quantities.Version, []);

            if (!_sheets.TryGetValue(sheetSlug, out var sheet))
                return new(false, 404, "missing", $"Formula sheet '{sheetSlug}' is not registered.", _published.Count, Quantities.Version, CurrentConflictsUnlocked());

            var meta = EnsureMetaCacheLocked();
            if (meta is null)
                return new(false, 503, "unavailable", "Formula catalog is unavailable.", _published.Count, Quantities.Version, CurrentConflictsUnlocked());

            var rowById = new Dictionary<string, FormulaRowSpec>(sheet.Rows.Count, StringComparer.Ordinal);
            foreach (var r in sheet.Rows) rowById[r.Id] = r;

            var candidateSheetExprs = new Dictionary<string, string>(StringComparer.Ordinal);

            // 1. Validate every row strictly BEFORE modifying any live handle or stored sheet map.
            foreach (var (id, rawVal) in rawValues)
            {
                if (string.Equals(id, CurrencyExchangeEngine.GoldFeeQuantityId, StringComparison.Ordinal))
                {
                    return new(false, 409, "conflict",
                        "Currency exchange gold fee formula is reserved for CurrencyExchangeEngine.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                }
                if (!meta.ById.TryGetValue(id, out var dbRow))
                {
                    return new(false, 422, "range",
                        $"Unknown formula id '{id}'.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                }
                if (!rowById.TryGetValue(id, out var rowSpec))
                {
                    if (_rowOwnership.TryGetValue(id, out var other))
                    {
                        return new(false, 409, "conflict",
                            $"Formula '{id}' is owned by another sheet ('{other.SheetSlug}').",
                            _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                    }
                    return new(false, 422, "range",
                        $"Formula '{id}' is not editable in sheet '{sheetSlug}'.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                }

                // Re-check DB signature on every write (catches GameData.Current.Revision drift!).
                if (rowSpec.Mode != FormulaMode.R
                    && !FormulaTemplateEngine.ValidateTakesAgainstFixedNames(id, rowSpec.Mode, dbRow.Takes, out string? sigErr))
                {
                    return new(false, 422, "range",
                        sigErr ?? $"Parameter signature mismatch for '{id}'.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                }

                if (!FormulaTemplateEngine.TryBuildExpression(rowSpec, rawVal, strict: true,
                    out string? expr, out bool isNeutral, out int errStatus, out string? errCode, out string? errMsg))
                {
                    return new(false, errStatus, errCode ?? "range",
                        errMsg ?? $"Invalid parameter for '{id}'.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                }

                if (isNeutral || expr is null)
                    continue;

                if (!FormulaTemplateEngine.TryGetFixedNames(id, rowSpec.Mode, out var fixedNames, out string? namesErr))
                {
                    return new(false, 422, "range",
                        namesErr ?? $"Invalid parameter names for '{id}'.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                }

                if (!FormulaTemplateEngine.ValidateAndCompile(id, rowSpec.Mode, expr, fixedNames, out _, out _, out string? compErr, rowSpec.PreserveNegativeSign))
                {
                    return new(false, 422, "range",
                        compErr ?? $"Formula compilation failed for '{id}'.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                }

                candidateSheetExprs[id] = expr;
            }

            // Backup previous sheet map so failure leaves state untouched.
            Dictionary<string, string>? prevSheet = _sheetOverrides.TryGetValue(sheetSlug, out var oldMap)
                ? new Dictionary<string, string>(oldMap, StringComparer.Ordinal)
                : null;

            if (candidateSheetExprs.Count == 0)
                _sheetOverrides.Remove(sheetSlug);
            else
                _sheetOverrides[sheetSlug] = candidateSheetExprs;

            bool ok = PublishMergedLocked(
                verifyLeague,
                betweenVersionReadsHook,
                allowRemoveOnConflict: candidateSheetExprs.Count == 0,
                out var result);

            if (!ok)
            {
                if (prevSheet is null) _sheetOverrides.Remove(sheetSlug);
                else _sheetOverrides[sheetSlug] = prevSheet;
                return result;
            }

            return result;
        }
    }

    public FormulaApplyResult ClearSheet(
        string sheetSlug,
        LeagueRuntime? verifyLeague = null,
        Action? betweenVersionReadsHook = null)
    {
        if (IsDisposed)
            return new(false, 503, "unavailable", "Formula engine is disposed.", 0, Quantities.Version, []);

        lock (_gate)
        {
            if (IsDisposed)
                return new(false, 503, "unavailable", "Formula engine is disposed.", 0, Quantities.Version, []);

            if (!_sheetOverrides.Remove(sheetSlug))
                return new(true, 200, null, null, _published.Count, Quantities.Version, CurrentConflictsUnlocked());

            PublishMergedLocked(verifyLeague, betweenVersionReadsHook, allowRemoveOnConflict: true, out var result);
            return result;
        }
    }

    /// <summary>Re-verifies active published formulas when <see cref="GameData.Current"/> revision changes.</summary>
    public bool RevalidateForCurrentRevision(LeagueRuntime? verifyLeague = null)
    {
        lock (_gate)
        {
            if (IsDisposed) return false;
            var meta = EnsureMetaCacheLocked();
            if (meta is null) return false;
            foreach (var (id, _) in _published)
            {
                if (!meta.ById.TryGetValue(id, out var dbRow))
                    return false;
                if (_rowOwnership.TryGetValue(id, out var own)
                    && !FormulaTemplateEngine.ValidateTakesAgainstFixedNames(id, own.Row.Mode, dbRow.Takes, out _))
                {
                    return false;
                }
            }
            _effectiveCache = null;
            return true;
        }
    }

    // Both STR keys consume the native bonus independently (character sheet and attack damage).
    // Replace the contribution once at each site and preserve special conversions such as Iron Fortress.
    internal static Dictionary<string, string> AttributeSheet(AttributeRates rates)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        static string Factor(double n) => n.ToString("0.########", CultureInfo.InvariantCulture);
        if (rates.Life != 1)
            map["char_strength_life_grant"] = $"suppressed == 1 ? 0 : floor(strength * {Factor(rates.Life)} / 2)";
        if (rates.Damage != 1)
        {
            string Damage(string input, string disabled) =>
                $"{disabled} == 1 ? 0 : code == floor(max(0, {input}) / 5) ? floor(max(0, {input}) * {Factor(rates.Damage)} / 5) : code";
            map["melee_physical_damage_+%_from_strength"] = Damage("attribute", "none");
            map["strength_damage_bonus"] = Damage("strength", "disabled");
        }
        if (rates.Accuracy != 1)
            map["accuracy_rating_base"] = $"no_dexterity_bonuses == 1 ? code : code - dexterity * (dexterity_triple == 1 ? 3 : 2) + floor(dexterity * (dexterity_triple == 1 ? 3 : 2) * {Factor(rates.Accuracy)})";
        if (rates.Evasion != 1)
            map["evasion_rating_+%_from_dexterity"] = $"none == 1 ? 0 : floor(code * {Factor(rates.Evasion)})";
        if (rates.Mana != 1)
            map["char_intelligence_mana_grant"] = $"suppressed == 1 ? 0 : floor(intel * {Factor(rates.Mana)} / 2)";
        if (rates.Shield != 1)
            map["energy_shield_+%_from_intelligence"] = $"none == 1 ? 0 : floor(max(0, attribute) * {Factor(rates.Shield)} / 10)";
        return map;
    }

    internal bool SetAttributes(AttributeRates rates)
    {
        const string key = "inherent-attributes";
        var sheet = AttributeSheet(rates);
        lock (_gate)
        {
            if (_disposed != 0) return sheet.Count == 0;
            var original = _sheetOverrides.GetValueOrDefault(key);
            if (sheet.Count == 0 && original == null) return true;
            if (sheet.Count > 0) _sheetOverrides[key] = sheet;
            else _sheetOverrides.Remove(key);
            if (PublishMergedLocked(null, null, sheet.Count == 0, out _)) return true;
            if (original != null) _sheetOverrides[key] = original;
            else _sheetOverrides.Remove(key);
            return false;
        }
    }

    bool PublishMergedLocked(
        LeagueRuntime? verifyLeague,
        Action? betweenVersionReadsHook,
        bool allowRemoveOnConflict,
        out FormulaApplyResult result)
    {
        // HTTP has no ambient league. The global Quantities table excludes listed mods.
        verifyLeague ??= VerificationLeague;
        // Build unified merged dictionary across all active sheets, refusing duplicate IDs.
        var merged = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (slug, map) in _sheetOverrides)
        {
            foreach (var (id, expr) in map)
            {
                if (string.Equals(id, CurrencyExchangeEngine.GoldFeeQuantityId, StringComparison.Ordinal))
                {
                    result = new(false, 409, "conflict",
                        "Currency exchange gold fee formula is reserved for CurrencyExchangeEngine.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                    return false;
                }
                if (string.IsNullOrWhiteSpace(expr) || string.Equals(expr, "code", StringComparison.Ordinal))
                {
                    result = new(false, 422, "range",
                        $"Neutral 'code' expression is forbidden for '{id}'.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                    return false;
                }
                if (!merged.TryAdd(id, expr))
                {
                    result = new(false, 409, "conflict",
                        $"Duplicate formula id '{id}' across sheets (conflict in '{slug}').",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                    return false;
                }
            }
        }

        // Collect all affected IDs (previously published + newly desired).
        var affected = new HashSet<string>(_published.Keys, StringComparer.Ordinal);
        affected.UnionWith(merged.Keys);

        // Pre-swap consistent snapshot checks & baseline capture before first takeover.
        var newBaselines = new Dictionary<string, (bool Active, string? Text)>(StringComparer.Ordinal);
        foreach (string id in affected)
        {
            var snap = ReadEffectiveSnapshot(id, verifyLeague, betweenVersionReadsHook);
            if (!snap.Consistent)
            {
                result = new(false, 409, "conflict",
                    $"Formula state changed concurrently while reading '{id}'.",
                    _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                return false;
            }

            bool wasPublished = _published.TryGetValue(id, out string? prevExpr);
            bool wantPublished = merged.ContainsKey(id);

            if (!wasPublished && wantPublished)
            {
                // First capture: refuse if a foreign active override already exists (even if text matches!).
                if (snap.Active)
                {
                    _conflicts.Add(id);
                    _effectiveCache = null;
                    result = new(false, 409, "conflict",
                        $"Formula '{id}' already has an active external override.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                    return false;
                }
                newBaselines[id] = (snap.Active, snap.Text);
            }
            else if (wasPublished && wantPublished)
            {
                // Updating an already-owned formula: confirm our publication wasn't shadowed externally.
                if (AppliesToCheckLeague(verifyLeague)
                    && (!snap.Active || !string.Equals(snap.Text, prevExpr, StringComparison.Ordinal)))
                {
                    _conflicts.Add(id);
                    _effectiveCache = null;
                    result = new(false, 409, "conflict",
                        $"Formula '{id}' was modified externally; refusing to overwrite neighboring layer.",
                        _published.Count, Quantities.Version, CurrentConflictsUnlocked());
                    return false;
                }
            }
            else if (wasPublished && !wantPublished && !allowRemoveOnConflict)
            {
                if (AppliesToCheckLeague(verifyLeague)
                    && (!snap.Active || !string.Equals(snap.Text, prevExpr, StringComparison.Ordinal)))
                {
                    _conflicts.Add(id);
                }
            }
        }

        var oldHandle = _scopedHandle;
        var prevPublished = new Dictionary<string, string>(_published, StringComparer.Ordinal);

        // Case 1: Empty merged set -> only release existing handle, never register an empty overlay.
        if (merged.Count == 0)
        {
            _scopedHandle = null;
            oldHandle?.Dispose();
            _published.Clear();
            _publishedVersion = Quantities.Version;

            // Compare every affected ID against original baseline after full release.
            foreach (string id in affected)
            {
                var after = ReadEffectiveSnapshot(id, verifyLeague, betweenVersionReadsHook);
                if (_baselines.TryGetValue(id, out var orig))
                {
                    if (!after.Consistent || after.Active != orig.Active || !string.Equals(after.Text, orig.Text, StringComparison.Ordinal))
                        _conflicts.Add(id);
                    else
                        _conflicts.Remove(id);
                    _baselines.Remove(id);
                }
            }

            _effectiveCache = null;
            result = new(true, 200, null, null, 0, _publishedVersion, CurrentConflictsUnlocked());
            return true;
        }

        // Case 2: Install NEW handle first; if installation throws, OLD handle stays alive!
        IDisposable newHandle;
        try
        {
            newHandle = _setScoped(_ownerId, merged);
        }
        catch (Exception ex)
        {
            _log($"[v14-formulas] failed to publish scoped overrides: {ex.Message}");
            result = new(false, 500, "io", "Failed to publish formula overrides.", _published.Count, Quantities.Version, CurrentConflictsUnlocked());
            return false;
        }

        // Release previous handle only AFTER new handle succeeded.
        _scopedHandle = newHandle;
        try
        {
            oldHandle?.Dispose();
        }
        catch (Exception ex)
        {
            _log($"[v14-formulas] previous handle dispose warning: {ex.Message}");
        }

        // Verify expected effective (Active, Text) pairs after swap.
        bool appliesToTarget = AppliesToCheckLeague(verifyLeague);
        bool postVerifyOk = true;
        string? failedId = null;

        if (appliesToTarget)
        {
            foreach (var (id, expectedExpr) in merged)
            {
                var after = ReadEffectiveSnapshot(id, verifyLeague, betweenVersionReadsHook);
                if (!after.Consistent || !after.Active || !string.Equals(after.Text, expectedExpr, StringComparison.Ordinal))
                {
                    postVerifyOk = false;
                    failedId = id;
                    break;
                }
            }
        }

        if (!postVerifyOk)
        {
            // Compensate: dispose the new handle and restore previous published set (if any).
            _scopedHandle = null;
            try { newHandle.Dispose(); } catch { }
            if (prevPublished.Count > 0)
            {
                try { _scopedHandle = _setScoped(_ownerId, prevPublished); }
                catch (Exception rbEx) { _log($"[v14-formulas] rollback restore failed: {rbEx.Message}"); }
            }
            if (failedId is not null) _conflicts.Add(failedId);
            _effectiveCache = null;
            result = new(false, 409, "conflict",
                $"External layer shadowed '{failedId ?? "formula"}' during update; rolled back to previous set.",
                _published.Count, Quantities.Version, CurrentConflictsUnlocked());
            return false;
        }

        // Commit baselines & check removed IDs against baselines.
        foreach (var (id, basePair) in newBaselines)
            _baselines[id] = basePair;

        foreach (string removedId in prevPublished.Keys)
        {
            if (merged.ContainsKey(removedId)) continue;
            var after = ReadEffectiveSnapshot(removedId, verifyLeague, betweenVersionReadsHook);
            if (_baselines.TryGetValue(removedId, out var orig))
            {
                if (!after.Consistent || after.Active != orig.Active || !string.Equals(after.Text, orig.Text, StringComparison.Ordinal))
                    _conflicts.Add(removedId);
                else
                    _conflicts.Remove(removedId);
                _baselines.Remove(removedId);
            }
        }

        foreach (string id in merged.Keys)
            _conflicts.Remove(id);

        _published.Clear();
        foreach (var (k, v) in merged) _published[k] = v;
        _publishedVersion = Quantities.Version;
        _effectiveCache = null;

        result = new(true, 200, null, null, _published.Count, _publishedVersion, CurrentConflictsUnlocked());
        return true;
    }

    bool AppliesToCheckLeague(LeagueRuntime? league)
    {
        if (league is null) return true;
        return league.Modules.Contains(_ownerId) || string.Equals(league.Id, _ownerId, StringComparison.OrdinalIgnoreCase);
    }

    public FormulaCatalogPage QueryCatalog(
        string query,
        int page,
        string group,
        bool editableOnly,
        bool ru,
        LeagueRuntime? league = null,
        Action? betweenVersionReadsHook = null,
        string role = "all")
    {
        lock (_gate)
        {
            if (IsDisposed)
                return new(false, 1, 0, 0, Quantities.Version, [], new FormulaCatalogCounts(0, 0, 0, 0));

            var meta = EnsureMetaCacheLocked();
            if (meta is null)
                return new(false, 1, 0, 0, Quantities.Version, [], new FormulaCatalogCounts(0, 0, 0, 0));

            var eff = EnsureEffectiveCacheLocked(meta, league, betweenVersionReadsHook);
            string normalizedGroup = string.IsNullOrWhiteSpace(group) ? "all" : group.Trim().ToLowerInvariant();
            string normalizedRole = string.IsNullOrWhiteSpace(role) ? "all" : role.Trim().ToLowerInvariant();
            string cleanQuery = (query ?? "").Trim();
            string[] queryTokens = cleanQuery.Length == 0
                ? []
                : cleanQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            int countAll = 0;
            int countEditable = 0;
            int countCalc = 0;
            int countDiagnostic = 0;

            var matched = new List<CatalogMetaRow>(meta.Rows.Length);
            foreach (var row in meta.Rows)
            {
                if (normalizedGroup != "all" && !string.Equals(row.Group, normalizedGroup, StringComparison.Ordinal))
                    continue;

                bool editable = IsRowEditableLocked(row.Id, out _, out string? sheetTitleRu, out string? sheetTitleEn, out string? customRu, out string? customEn);
                var (rowRole, _) = ResolveRoleAndTier(row.Id, editable);

                if (queryTokens.Length > 0 && !MatchesQuery(row, customRu, customEn, sheetTitleRu, sheetTitleEn, queryTokens))
                    continue;

                countAll++;
                if (rowRole == "editable") countEditable++;
                else if (rowRole == "calc") countCalc++;
                else countDiagnostic++;

                if (editableOnly && !editable)
                    continue;
                if (normalizedRole != "all" && !string.Equals(rowRole, normalizedRole, StringComparison.Ordinal))
                    continue;

                matched.Add(row);
            }

            int total = matched.Count;
            int totalPages = Math.Max(1, (total + PageSize - 1) / PageSize);
            int clampedPage = Math.Clamp(page, 1, totalPages);
            int skip = (clampedPage - 1) * PageSize;

            var pageRows = new List<FormulaCatalogRowDto>(Math.Min(PageSize, Math.Max(0, total - skip)));
            for (int i = skip; i < total && pageRows.Count < PageSize; i++)
            {
                pageRows.Add(BuildCatalogRowDtoLocked(matched[i], eff, ru));
            }

            return new FormulaCatalogPage(
                Available: true,
                Page: clampedPage,
                Total: total,
                TotalCatalog: meta.Rows.Length,
                QuantitiesVersion: eff.QuantitiesVersion,
                Rows: pageRows,
                Counts: new FormulaCatalogCounts(countAll, countEditable, countCalc, countDiagnostic));
        }
    }

    public FormulaCatalogDetailResult GetCatalogDetail(
        string id,
        bool ru,
        LeagueRuntime? league = null,
        Action? betweenVersionReadsHook = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            return new(true, false, Quantities.Version, null);

        lock (_gate)
        {
            if (IsDisposed)
                return new(false, false, Quantities.Version, null);

            var meta = EnsureMetaCacheLocked();
            if (meta is null)
                return new(false, false, Quantities.Version, null);

            if (!meta.ById.TryGetValue(id.Trim(), out var row))
                return new(true, false, Quantities.Version, null);

            var eff = EnsureEffectiveCacheLocked(meta, league, betweenVersionReadsHook);
            return new(true, true, eff.QuantitiesVersion, BuildCatalogRowDtoLocked(row, eff, ru));
        }
    }

    FormulaCatalogRowDto BuildCatalogRowDtoLocked(CatalogMetaRow row, EffectiveStateCache eff, bool ru)
    {
        bool editable = IsRowEditableLocked(row.Id, out string? sheetRoute, out string? sheetTitleRu, out string? sheetTitleEn, out string? customRu, out string? customEn);
        var (rowRole, rowTier) = ResolveRoleAndTier(row.Id, editable);
        bool hasCurated = CuratedCatalogMeta.TryGetValue(row.Id, out var curated);

        var state = eff.States.TryGetValue(row.Id, out var st)
            ? st
            : (Active: false, Text: "", Source: "code", Conflict: false);

        string rawRu = customRu ?? (hasCurated ? curated.LabelRu : row.DefaultLabelRu);
        string rawEn = customEn ?? (hasCurated ? curated.LabelEn : row.DefaultLabelEn);
        string label = ru ? rawRu : SanitizeEnLabel(rawEn, row.Index, row.DomainEn);
        string domain = ru ? row.DomainRu : row.DomainEn;
        string? sheetLabel = editable
            ? (ru ? sheetTitleRu : (sheetTitleEn is not null && !V14JsonStrict.HasCyrillic(sheetTitleEn) ? sheetTitleEn : sheetRoute))
            : null;

        string? canonicalRoute = editable
            ? ToCanonicalRoute(sheetRoute)
            : (hasCurated ? curated.CanonicalRoute : null);
        string? fieldAnchor = editable
            ? (EditableFieldAnchors.TryGetValue(row.Id, out string? anc) ? anc : null)
            : (hasCurated ? curated.FieldAnchor : null);

        string safeNote = (!ru && V14JsonStrict.HasCyrillic(row.Note)) ? "" : row.Note;
        string safeExpr = (!ru && V14JsonStrict.HasCyrillic(row.Expression)) ? "" : row.Expression;
        string safeTakes = (!ru && V14JsonStrict.HasCyrillic(row.Takes)) ? "" : row.Takes;
        string safeUnit = (!ru && V14JsonStrict.HasCyrillic(row.Unit)) ? "" : row.Unit;
        string safeOrigin = (!ru && V14JsonStrict.HasCyrillic(row.Origin)) ? "" : row.Origin;

        return new FormulaCatalogRowDto(
            Index: row.Index,
            Group: row.Group,
            Label: label,
            Editable: editable,
            Source: state.Source,
            Active: state.Active,
            Text: state.Text,
            Version: eff.QuantitiesVersion,
            Conflict: state.Conflict,
            SheetRoute: editable ? sheetRoute : null,
            SheetLabel: sheetLabel,
            Id: row.Id,
            Role: rowRole,
            Tier: rowTier,
            Domain: domain,
            Note: safeNote,
            Expression: safeExpr,
            Takes: safeTakes,
            Unit: safeUnit,
            Origin: safeOrigin,
            CanonicalRoute: canonicalRoute,
            FieldAnchor: fieldAnchor);
    }

    static (string Role, string Tier) ResolveRoleAndTier(string id, bool editable)
    {
        if (editable)
            return ("editable", "editable");
        if (CuratedCatalogMeta.TryGetValue(id, out var curated))
            return (curated.Role, curated.Tier);
        return ("diagnostic", "hidden");
    }

    static string? ToCanonicalRoute(string? sheetRoute)
    {
        if (string.IsNullOrWhiteSpace(sheetRoute)) return null;
        return sheetRoute switch
        {
            "difficulty/guard" => "#combat/guard",
            "difficulty/ailments" => "#combat/ailments",
            "difficulty/recovery" => "#combat/recovery",
            "difficulty/charges" => "#combat/charges",
            "difficulty/flasks" => "#combat/flasks",
            "gems/skills" => "#combat/skills",
            "difficulty/party" => "#combat/party",
            "difficulty/formulas" => "#combat/formulas",
            "crafting/sockets" => "#crafting/sockets",
            "gamba/faustus" => "#economy/faustus",
            _ when sheetRoute.StartsWith("leagues/", StringComparison.Ordinal) => "#" + sheetRoute,
            _ => "#" + sheetRoute,
        };
    }

    static string SanitizeEnLabel(string label, int index, string domainEn) =>
        !string.IsNullOrWhiteSpace(label) && !V14JsonStrict.HasCyrillic(label)
            ? label
            : $"Calculation #{index} · {domainEn}";

    bool IsRowEditableLocked(
        string id,
        out string? sheetRoute,
        out string? sheetTitleRu,
        out string? sheetTitleEn,
        out string? customLabelRu,
        out string? customLabelEn)
    {
        if (string.Equals(id, CurrencyExchangeEngine.GoldFeeQuantityId, StringComparison.Ordinal))
        {
            sheetRoute = "gamba/faustus";
            sheetTitleRu = "Биржа Фаустуса";
            sheetTitleEn = "Faustus Exchange";
            customLabelRu = "Биржа Фаустуса · комиссия в золоте";
            customLabelEn = "Faustus Exchange · gold fee";
            return true;
        }

        if (_rowOwnership.TryGetValue(id, out var own) && _sheets.TryGetValue(own.SheetSlug, out var sheet))
        {
            customLabelRu = own.Row.LabelRu;
            customLabelEn = own.Row.LabelEn;
            if (own.Row.Mode == FormulaMode.R)
            {
                sheetRoute = null;
                sheetTitleRu = null;
                sheetTitleEn = null;
                return false;
            }
            sheetRoute = string.IsNullOrWhiteSpace(own.Row.RouteOverride) ? sheet.Route : own.Row.RouteOverride;
            sheetTitleRu = sheet.TitleRu;
            sheetTitleEn = sheet.TitleEn;
            return true;
        }

        sheetRoute = null;
        sheetTitleRu = null;
        sheetTitleEn = null;
        customLabelRu = null;
        customLabelEn = null;
        return false;
    }

    static bool MatchesQuery(
        CatalogMetaRow row,
        string? customRu,
        string? customEn,
        string? sheetRu,
        string? sheetEn,
        string[] tokens)
    {
        foreach (string token in tokens)
        {
            bool hit = row.SearchCorpus.Contains(token, StringComparison.OrdinalIgnoreCase)
                || (customRu is not null && customRu.Contains(token, StringComparison.OrdinalIgnoreCase))
                || (customEn is not null && customEn.Contains(token, StringComparison.OrdinalIgnoreCase))
                || (sheetRu is not null && sheetRu.Contains(token, StringComparison.OrdinalIgnoreCase))
                || (sheetEn is not null && sheetEn.Contains(token, StringComparison.OrdinalIgnoreCase));
            if (!hit) return false;
        }
        return true;
    }

    CatalogMetaCache? EnsureMetaCacheLocked()
    {
        int rev = _revisionProvider();
        if (_metaCache is not null && _metaCache.Revision == rev)
            return _metaCache;

        var rawRows = _rowProvider();
        if (rawRows is null)
        {
            _metaCache = null;
            _effectiveCache = null;
            return null;
        }

        // Extract unique real rows sorted strictly by id (StringComparer.Ordinal).
        var dedup = new SortedDictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal);
        foreach (var raw in rawRows)
        {
            if (!raw.TryGetValue("id", out object? idObj) || idObj is not string rawId || string.IsNullOrWhiteSpace(rawId))
                continue;
            dedup[rawId] = raw;
        }

        var list = ImmutableArray.CreateBuilder<CatalogMetaRow>(dedup.Count);
        var byId = ImmutableDictionary.CreateBuilder<string, CatalogMetaRow>(StringComparer.Ordinal);
        int index = 0;

        foreach (var (id, raw) in dedup)
        {
            index++;
            string unit = raw.TryGetValue("unit", out object? uObj) && uObj is string us ? us : "";
            string takes = raw.TryGetValue("takes", out object? tObj) && tObj is string ts ? ts : "";
            string origin = raw.TryGetValue("origin", out object? oObj) && oObj is string os ? os : "";
            string note = raw.TryGetValue("note", out object? nObj) && nObj is string ns ? ns : "";
            string expression = raw.TryGetValue("expression", out object? eObj) && eObj is string es ? es : "";
            var parsedTakes = FormulaTemplateEngine.ParseTakes(takes);

            var (group, domainRu, domainEn, synonyms) = ClassifyFormula(id, origin);
            string defaultRu = $"Расчёт №{index} · {domainRu}";
            string defaultEn = $"Calculation #{index} · {domainEn}";
            string spacedId = id.Replace('_', ' ');
            string curatedText = CuratedCatalogMeta.TryGetValue(id, out var curated)
                ? $"{curated.LabelRu} {curated.LabelEn} {curated.Tier}"
                : "";
            string corpus = $"{index} #{index} {id} {spacedId} {curatedText} {defaultRu} {defaultEn} {domainRu} {domainEn} {synonyms} {origin} {note}";

            var entry = new CatalogMetaRow(
                Index: index,
                Id: id,
                Group: group,
                DomainRu: domainRu,
                DomainEn: domainEn,
                DefaultLabelRu: defaultRu,
                DefaultLabelEn: defaultEn,
                Unit: unit,
                Takes: takes,
                Origin: origin,
                Note: note,
                Expression: expression,
                ParsedTakes: parsedTakes,
                SearchCorpus: corpus);

            list.Add(entry);
            byId[id] = entry;
        }

        _metaCache = new CatalogMetaCache(rev, list.ToImmutable(), byId.ToImmutable());
        _effectiveCache = null;
        return _metaCache;
    }

    EffectiveStateCache EnsureEffectiveCacheLocked(
        CatalogMetaCache meta,
        LeagueRuntime? league,
        Action? betweenVersionReadsHook)
    {
        league ??= VerificationLeague;
        string leagueKey = league?.Id ?? "";
        int curVer = Quantities.Version;
        if (betweenVersionReadsHook is null
            && _effectiveCache is not null
            && _effectiveCache.DataRevision == meta.Revision
            && _effectiveCache.QuantitiesVersion == curVer
            && string.Equals(_effectiveCache.LeagueKey, leagueKey, StringComparison.Ordinal))
        {
            return _effectiveCache;
        }

        var tableMap = GameData.Current.FxQuantities;
        string? faustusExpr = _activeCurrencyExchangeFormula?.Invoke();
        bool appliesToLeague = AppliesToCheckLeague(league);
        var builder = ImmutableDictionary.CreateBuilder<string, (bool Active, string Text, string Source, bool Conflict)>(StringComparer.Ordinal);
        int observedVersion = curVer;

        foreach (var row in meta.Rows)
        {
            var snap = ReadEffectiveSnapshot(row.Id, league, betweenVersionReadsHook);
            observedVersion = snap.Version;
            string text = snap.Active ? (snap.Text ?? "") : "";

            string? ourExpr = null;
            bool studioOwnsHere = appliesToLeague && _published.TryGetValue(row.Id, out ourExpr);
            bool faustusOwnsHere = string.Equals(row.Id, CurrencyExchangeEngine.GoldFeeQuantityId, StringComparison.Ordinal)
                && !string.IsNullOrEmpty(faustusExpr);

            bool conflict = _conflicts.Contains(row.Id);
            string source;
            if (!snap.Active)
            {
                source = "code";
                if (studioOwnsHere) conflict = true;
            }
            else if (studioOwnsHere && string.Equals(text, ourExpr, StringComparison.Ordinal))
            {
                source = "studio";
            }
            else if (faustusOwnsHere && string.Equals(text, faustusExpr, StringComparison.Ordinal))
            {
                source = "studio";
            }
            else if (tableMap.TryGetValue(row.Id, out string? tableExpr) && string.Equals(text, tableExpr, StringComparison.Ordinal))
            {
                source = "table";
                if (studioOwnsHere) conflict = true;
            }
            else
            {
                source = "external";
                if (studioOwnsHere || faustusOwnsHere) conflict = true;
            }

            builder[row.Id] = (snap.Active, text, source, conflict);
        }

        var built = new EffectiveStateCache(meta.Revision, observedVersion, leagueKey, builder.ToImmutable());
        if (betweenVersionReadsHook is null)
            _effectiveCache = built;
        return built;
    }

    IReadOnlyList<string> CurrentConflictsUnlocked() =>
        _conflicts.Count == 0 ? [] : [.. _conflicts.OrderBy(x => x, StringComparer.Ordinal)];

    static (string Group, string DomainRu, string DomainEn, string Synonyms) ClassifyFormula(string id, string origin)
    {
        string token = ExtractPrimaryPrefix(id);
        return token switch
        {
            // League mechanics
            "abyss" => ("league", "Бездна", "Abyss", "бездна abyss шпиль разлом"),
            "atlas" or "map" or "scarab" => ("league", "Атлас и карты", "Atlas & maps", "атлас карты скарабеи atlas map scarab"),
            "betrayal" => ("league", "Предательство", "Betrayal", "предательство синдикат betrayal syndicate"),
            "beyond" => ("league", "Потусторонние", "Beyond", "потусторонние beyond портал босс"),
            "blight" => ("league", "Скверна", "Blight", "скверна блайт башни blight tower"),
            "delirium" => ("league", "Делирий", "Delirium", "делирий туман симулякр delirium simulacrum"),
            "delve" or "sulphite" => ("league", "Спуск", "Delve", "спуск шахта сульфит тьма факел delve sulphite darkness flare"),
            "essence" => ("league", "Сущности", "Essence", "сущности эссенции essence"),
            "expedition" => ("league", "Экспедиция", "Expedition", "экспедиция взрыв запал expedition blast fuse"),
            "harvest" => ("league", "Жатва", "Harvest", "жатва роща жизненная сила harvest lifeforce"),
            "heist" or "grand" => ("league", "Кража", "Heist", "кража тревога отсчёт витрина heist alert lockdown"),
            "incursion" => ("league", "Вмешательство", "Incursion", "вмешательство альва incursion alva"),
            "legion" => ("league", "Легион", "Legion", "легион домен монолит legion domain"),
            "mercenary" => ("league", "Наёмники", "Mercenaries", "наёмники наемники mercenary trarthus"),
            "ritual" => ("league", "Ритуал", "Ritual", "ритуал дань алтарь повтор ritual tribute altar"),
            "sanctum" => ("league", "Святилище", "Sanctum", "святилище решимость вдохновение эгида ауреусы sanctum resolve inspiration"),
            "settlers" => ("league", "Поселенцы", "Settlers", "поселенцы кингсмарч пыль порт settlers kingsmarch dust"),
            "torment" => ("league", "Мучения", "Torment", "мучения духи torment spirit"),
            "ultimatum" => ("league", "Ультиматум", "Ultimatum", "ультиматум выживание алтарь ultimatum survival"),
            "azmeri" => ("league", "Дикий лес", "Wildwood", "дикий лес огоньки wildwood azmeri wisps"),

            // Combat: Defences & mitigation
            "armour" => ("combat", "Броня", "Armour", "броня защита armour armor"),
            "evasion" or "evade" => ("combat", "Уклонение", "Evasion", "уклонение evade evasion"),
            "defence" or "maximum" or "resistance" or "overcap" or "additional" or "mitigated" or "suppressed"
                => ("combat", "Защита и сопротивления", "Defences & resistances", "защита сопротивления блок подавление defence resistance block suppression"),
            "fortification" or "fortify" => ("combat", "Укрепление", "Fortification", "укрепление fortify fortification"),
            "elusive" => ("combat", "Неуловимость", "Elusive", "неуловимость elusive"),
            "ward" => ("combat", "Оберег", "Ward", "оберег задержка ward"),
            "energy" or "es" => ("combat", "Энергетический щит", "Energy shield", "щит энергощит перезарядка energy shield es"),
            "petrified" or "dissolution" or "incoming" or "reflected" or "self" or "unlight"
                => ("combat", "Получаемый урон", "Incoming damage", "получаемый урон отражение окаменелая кровь petrified blood damage taken"),

            // Combat: Ailments, curses & debuffs
            "ailment" or "alternate" or "ignite" or "bleed" or "poison" or "chill" or "freeze" or "shock"
                => ("combat", "Состояния", "Ailments", "состояния поджог кровотечение отравление охлаждение заморозка шок ailment ignite bleed poison chill freeze shock"),
            "curse" => ("combat", "Проклятия", "Curses", "проклятия предел curse hex mark"),
            "impale" => ("combat", "Прокол", "Impale", "прокол impale"),
            "withered" or "corrupted" or "blind" or "taunt" or "stun" or "contagion" or "dot" or "alchemists" or "spider" or "timed" or "hallowing" or "farewell"
                => ("combat", "Ослабления и эффекты", "Debuffs & effects", "иссушение осквернённая кровь оглушение ослепление withered corrupted blood stun blind"),

            // Combat: Charges, flasks, recovery
            "charge" or "rage" => ("combat", "Заряды и ярость", "Charges & rage", "заряды выносливость ярость энергия charge endurance frenzy power rage"),
            "flask" or "tincture" or "utility" => ("combat", "Флаконы и настойки", "Flasks & tinctures", "флаконы фласки настойки тинктуры flask tincture"),
            "leech" or "life" or "lifetap" or "lose" or "low" or "mana" or "recoup" or "recovery"
                => ("combat", "Восстановление и ресурсы", "Recovery & resources", "восстановление похищение лич возврат здоровье мана leech recoup recovery life mana"),

            // Combat: Skills, summons, hits & damage
            "cooldown" or "cost" or "cwdt" or "aura" or "brand" or "golem" or "herald" or "link" or "mine" or "placed"
                or "reservation" or "skill" or "soul" or "support" or "totem" or "trap" or "vaal" or "active" or "corpse"
                => ("combat", "Умения и призыв", "Skills & summons", "умения навыки души ваал резервирование тотемы големы ловушки мины клейма skill vaal soul totem golem trap mine brand"),
            "accuracy" or "added" or "arcane" or "attack" or "bladefall" or "blood" or "cold" or "crit" or "critical"
                or "culling" or "damage" or "deadeye" or "death" or "enemy" or "hit" or "ice" or "knockback" or "melee"
                or "monster" or "nearby" or "packed" or "penetration" or "physical" or "phys" or "chaos" or "pride"
                or "projectile" or "quill" or "rampage" or "ranged" or "recent" or "recipient" or "righteous" or "ryslatha"
                or "secondary" or "slayer" or "spell" or "spirit" or "strike" or "target" or "volatility" or "warcry" or "effective"
                => ("combat", "Бой и урон", "Combat & damage", "бой урон крит точность атака чары монстры combat damage crit attack spell monster"),

            // Other: Economy, drops, progression, character
            "currency" => ("other", "Экономика и биржа", "Economy & exchange", "экономика биржа фаустус комиссия золото currency exchange faustus gold fee"),
            "drop" or "item" or "socket" => ("other", "Добыча и предметы", "Drops & items", "добыча дроп предметы гнёзда drop item socket"),
            "experience" or "progression" or "party" => ("other", "Прогрессия и группа", "Progression & party", "прогрессия опыт группа кооп progression experience party"),
            "player" => ClassifyPlayerFormula(id, origin),
            "actor" or "attribute" or "char" or "character" or "omniscience" or "panel" or "strength"
                => ("other", "Параметры персонажа", "Character stats", "персонаж характеристики панель атрибуты character stats attribute"),
            _ => ("other", "Общие расчёты", "General calculations", "общие расчёты правила general rules"),
        };
    }

    static (string Group, string DomainRu, string DomainEn, string Synonyms) ClassifyPlayerFormula(string id, string origin)
    {
        if (id.Contains("stun", StringComparison.Ordinal)
            || id.Contains("block", StringComparison.Ordinal)
            || id.Contains("ailment", StringComparison.Ordinal)
            || id.Contains("damage", StringComparison.Ordinal)
            || id.Contains("hit", StringComparison.Ordinal)
            || id.Contains("life", StringComparison.Ordinal)
            || id.Contains("mana", StringComparison.Ordinal)
            || id.Contains("leech", StringComparison.Ordinal)
            || id.Contains("flask", StringComparison.Ordinal)
            || origin.Contains("Combat", StringComparison.OrdinalIgnoreCase))
        {
            return ("combat", "Бой персонажа", "Player combat", "персонаж бой оглушение блок состояния player combat stun block ailment");
        }
        return ("other", "Параметры персонажа", "Character stats", "персонаж характеристики player character");
    }

    static string ExtractPrimaryPrefix(string id)
    {
        int first = id.IndexOf('_');
        if (first <= 0) return id;
        string p0 = id[..first];
        if (p0.StartsWith("wave", StringComparison.Ordinal) && p0.Length >= 5 && char.IsAsciiDigit(p0[4]))
        {
            int restStart = first + 1;
            int second = id.IndexOf('_', restStart);
            return second > restStart ? id[restStart..second] : id[restStart..];
        }
        return p0;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        IDisposable? regToDispose;
        V14Engine? v14ToDetach;
        lock (_gate)
        {
            regToDispose = _v14Registration;
            _v14Registration = null;
            v14ToDetach = _attachedV14;
            _attachedV14 = null;

            string[] affected = [.. _published.Keys];
            var oldHandle = _scopedHandle;
            _scopedHandle = null;
            try { oldHandle?.Dispose(); }
            catch (Exception ex) { _log($"[v14-formulas] handle dispose failed: {ex.Message}"); }

            var postConflicts = ImmutableArray.CreateBuilder<string>();
            foreach (string id in affected)
            {
                var after = ReadEffectiveSnapshot(id, VerificationLeague);
                if (_baselines.TryGetValue(id, out var orig))
                {
                    if (!after.Consistent || after.Active != orig.Active || !string.Equals(after.Text, orig.Text, StringComparison.Ordinal))
                        postConflicts.Add(id);
                }
            }
            _lastDisposeConflicts = postConflicts.Count == 0 ? ImmutableArray<string>.Empty : postConflicts.ToImmutable();

            _published.Clear();
            _sheetOverrides.Clear();
            _baselines.Clear();
            _conflicts.Clear();
            _sheets.Clear();
            _rowOwnership.Clear();
            _metaCache = null;
            _effectiveCache = null;
        }

        v14ToDetach?.DetachFormulaLab(this);
        try { regToDispose?.Dispose(); } catch { }
    }

    sealed class SheetRegistration(FormulaLabEngine owner, string slug) : IDisposable
    {
        int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.UnregisterSheet(slug);
        }
    }
}
