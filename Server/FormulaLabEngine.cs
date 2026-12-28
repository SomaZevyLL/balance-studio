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
    string? SheetLabel);

public sealed record FormulaCatalogPage(
    bool Available,
    int Page,
    int Total,
    int TotalCatalog,
    int QuantitiesVersion,
    IReadOnlyList<FormulaCatalogRowDto> Rows);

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
        IReadOnlyList<string> ParsedTakes,
        string SearchCorpus);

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
        Func<string, IReadOnlyDictionary<string, string>, IDisposable>? setScopedOverride = null)
    {
        _ownerId = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio" : ownerId.Trim();
        _log = log;
        _activeCurrencyExchangeFormula = activeCurrencyExchangeFormula;
        _rowProvider = rowProvider ?? LoadRowsFromGameData;
        _revisionProvider = revisionProvider ?? (() => GameData.Current.Revision);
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

    bool PublishMergedLocked(
        LeagueRuntime? verifyLeague,
        Action? betweenVersionReadsHook,
        bool allowRemoveOnConflict,
        out FormulaApplyResult result)
    {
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
        Action? betweenVersionReadsHook = null)
    {
        lock (_gate)
        {
            if (IsDisposed)
                return new(false, 1, 0, 0, Quantities.Version, []);

            var meta = EnsureMetaCacheLocked();
            if (meta is null)
                return new(false, 1, 0, 0, Quantities.Version, []);

            var eff = EnsureEffectiveCacheLocked(meta, league, betweenVersionReadsHook);
            string normalizedGroup = string.IsNullOrWhiteSpace(group) ? "all" : group.Trim().ToLowerInvariant();
            string cleanQuery = (query ?? "").Trim();
            string[] queryTokens = cleanQuery.Length == 0
                ? []
                : cleanQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var matched = new List<CatalogMetaRow>(meta.Rows.Length);
            foreach (var row in meta.Rows)
            {
                if (normalizedGroup != "all" && !string.Equals(row.Group, normalizedGroup, StringComparison.Ordinal))
                    continue;

                bool editable = IsRowEditableLocked(row.Id, out string? sheetRoute, out string? sheetTitleRu, out string? sheetTitleEn, out string? customRu, out string? customEn);
                if (editableOnly && !editable)
                    continue;

                if (queryTokens.Length > 0 && !MatchesQuery(row, customRu, customEn, sheetTitleRu, sheetTitleEn, queryTokens))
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
                var row = matched[i];
                bool editable = IsRowEditableLocked(row.Id, out string? sheetRoute, out string? sheetTitleRu, out string? sheetTitleEn, out string? customRu, out string? customEn);
                var state = eff.States.TryGetValue(row.Id, out var st)
                    ? st
                    : (Active: false, Text: "", Source: "code", Conflict: false);

                string label = ru
                    ? (customRu ?? row.DefaultLabelRu)
                    : SanitizeEnLabel(customEn ?? row.DefaultLabelEn, row.Index, row.DomainEn);
                string? sheetLabel = editable
                    ? (ru ? sheetTitleRu : (sheetTitleEn is not null && !V14JsonStrict.HasCyrillic(sheetTitleEn) ? sheetTitleEn : sheetRoute))
                    : null;

                pageRows.Add(new FormulaCatalogRowDto(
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
                    SheetLabel: sheetLabel));
            }

            return new FormulaCatalogPage(
                Available: true,
                Page: clampedPage,
                Total: total,
                TotalCatalog: meta.Rows.Length,
                QuantitiesVersion: eff.QuantitiesVersion,
                Rows: pageRows);
        }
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
            var parsedTakes = FormulaTemplateEngine.ParseTakes(takes);

            var (group, domainRu, domainEn, synonyms) = ClassifyFormula(id, origin);
            string defaultRu = $"Расчёт №{index} · {domainRu}";
            string defaultEn = $"Calculation #{index} · {domainEn}";
            string spacedId = id.Replace('_', ' ');
            string corpus = $"{index} #{index} {id} {spacedId} {defaultRu} {defaultEn} {domainRu} {domainEn} {synonyms} {origin}";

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
                var after = ReadEffectiveSnapshot(id, league: null);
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
