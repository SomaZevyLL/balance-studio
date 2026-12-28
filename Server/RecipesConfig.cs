using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BalanceStudio;

public sealed record RecipeIngredientConfig(string Base, int Count);

public sealed record RecipeRuleConfig(
    string Id,
    ImmutableArray<RecipeIngredientConfig> Inputs,
    RecipeIngredientConfig Output);

/// <summary>
/// V14-35 Vendor recipes configuration (F-profile section <c>"recipes"</c>).
/// Strictly scoped to SSF characters (<c>ctx.Player.Character.Ssf</c>) and exact league IDs,
/// allowing only the 7 whitelisted currency bases (filtered by <c>!ItemDrops.IsRetired(id)</c>),
/// with direct/transitive cycle detection and duplicate-input conflict checks.
/// </summary>
public sealed record RecipesConfig(
    bool Enabled,
    ImmutableArray<string> Leagues,
    ImmutableArray<RecipeRuleConfig> Rules)
{
    public const string SectionSlug = "recipes";
    public const int MaxLeagues = 16;
    public const int MaxLeagueIdLength = 64;
    public const int MaxRules = 32;
    public const int MaxInputsPerRule = 4;
    public const int MinInputCount = 1;
    public const int MaxInputCount = 100;
    public const int MinOutputCount = 1;
    public const int MaxOutputCountFallback = 40;

    static readonly Regex RuleIdRx = new(@"^[a-z0-9-]{1,32}$", RegexOptions.Compiled);

    public static readonly ImmutableArray<string> AllowedCurrencyIds =
    [
        "Metadata/Items/Currency/CurrencyIdentification",
        "Metadata/Items/Currency/CurrencyUpgradeToMagic",
        "Metadata/Items/Currency/CurrencyRerollMagic",
        "Metadata/Items/Currency/CurrencyUpgradeRandomly",
        "Metadata/Items/Currency/CurrencyUpgradeToRare",
        "Metadata/Items/Currency/CurrencyRerollRare",
        "Metadata/Items/Currency/CurrencyModValues",
    ];

    public static readonly ImmutableHashSet<string> AllowedCurrencySet =
        AllowedCurrencyIds.ToImmutableHashSet(StringComparer.Ordinal);

    static readonly HashSet<string> RootKeys = new(StringComparer.Ordinal)
    {
        "enabled",
        "leagues",
        "rules",
    };

    static readonly HashSet<string> RuleKeys = new(StringComparer.Ordinal)
    {
        "id",
        "inputs",
        "output",
    };

    static readonly HashSet<string> IngredientKeys = new(StringComparer.Ordinal)
    {
        "base",
        "count",
    };

    public static readonly RecipesConfig Default = new(
        Enabled: false,
        Leagues: ImmutableArray<string>.Empty,
        Rules: ImmutableArray<RecipeRuleConfig>.Empty);

    public static readonly JsonElement DefaultJsonElement = Default.ToCanonicalJsonElement();

    public bool HasActiveEffect =>
        Enabled && Leagues.Length > 0 && Rules.Length > 0;

    public static bool IsValidRuleId(string? id) =>
        !string.IsNullOrEmpty(id) && RuleIdRx.IsMatch(id);

    public static bool IsAllowedBaseId(string? id) =>
        !string.IsNullOrEmpty(id) && AllowedCurrencySet.Contains(id);

    public static string InputSignatureOf(IReadOnlyList<RecipeIngredientConfig> inputs)
    {
        var sorted = new string[inputs.Count];
        for (int i = 0; i < inputs.Count; i++)
            sorted[i] = inputs[i].Base;
        Array.Sort(sorted, StringComparer.Ordinal);
        return string.Join('|', sorted);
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

            w.WritePropertyName("rules");
            w.WriteStartArray();
            foreach (var rule in Rules)
            {
                w.WriteStartObject();
                w.WriteString("id", rule.Id);
                w.WritePropertyName("inputs");
                w.WriteStartArray();
                foreach (var inp in rule.Inputs)
                {
                    w.WriteStartObject();
                    w.WriteString("base", inp.Base);
                    w.WriteNumber("count", inp.Count);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WritePropertyName("output");
                w.WriteStartObject();
                w.WriteString("base", rule.Output.Base);
                w.WriteNumber("count", rule.Output.Count);
                w.WriteEndObject();
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteEndObject();
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    public static RecipesConfig ReadFromV14(V14Config? v14)
    {
        if (v14 is null || !v14.Sections.TryGetValue(SectionSlug, out var stored))
            return Default;
        return TryParse(stored, strict: false, catalog: null, out var cfg, out _, out _, out _) ? cfg : Default;
    }

    public static bool TryParse(
        JsonElement raw,
        bool strict,
        ItemCatalog? catalog,
        out RecipesConfig config,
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
                errorMessage = "Vendor recipes configuration must be a JSON object.";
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
        var leagues = new List<string>();
        var seenLeagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rules = new List<RecipeRuleConfig>();
        var seenRuleIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var prop in raw.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "enabled":
                    if (V14JsonStrict.TryGetStrictBool(prop.Value, out bool pe))
                        enabled = pe;
                    else if (strict)
                    {
                        errorStatus = 400;
                        errorCode = "invalid";
                        errorMessage = "'enabled' must be a boolean.";
                        return false;
                    }
                    break;

                case "leagues":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'leagues' must be an array of league names.";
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
                            errorMessage = "'leagues' must be an array of league names.";
                            return false;
                        }
                        break;
                    }
                    foreach (var el in prop.Value.EnumerateArray())
                    {
                        if (!V14JsonStrict.TryGetStrictString(el, out string rawLeague))
                        {
                            if (strict)
                            {
                                errorStatus = 400;
                                errorCode = "invalid";
                                errorMessage = "Each league name must be a string.";
                                return false;
                            }
                            continue;
                        }
                        string lg = rawLeague.Trim();
                        if (lg.Length == 0 || lg.Length > MaxLeagueIdLength)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"League name must be 1 to {MaxLeagueIdLength} characters.";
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
                                errorMessage = $"Duplicate league '{lg}'.";
                                return false;
                            }
                            continue;
                        }
                        if (leagues.Count >= MaxLeagues)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"At most {MaxLeagues} leagues are allowed.";
                                return false;
                            }
                            break;
                        }
                        leagues.Add(lg);
                    }
                    break;

                case "rules":
                    if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                    {
                        if (strict)
                        {
                            errorStatus = 400;
                            errorCode = "invalid";
                            errorMessage = "'rules' must be an array.";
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
                            errorMessage = "'rules' must be an array.";
                            return false;
                        }
                        break;
                    }
                    foreach (var ruleEl in prop.Value.EnumerateArray())
                    {
                        if (rules.Count >= MaxRules)
                        {
                            if (strict)
                            {
                                errorStatus = 422;
                                errorCode = "range";
                                errorMessage = $"At most {MaxRules} vendor recipe rules are allowed.";
                                return false;
                            }
                            break;
                        }
                        if (!TryParseRule(ruleEl, strict, catalog, out var rule, out int rs, out string? rc, out string? rm))
                        {
                            if (strict)
                            {
                                errorStatus = rs;
                                errorCode = rc;
                                errorMessage = rm;
                                return false;
                            }
                            continue;
                        }
                        if (!seenRuleIds.Add(rule.Id))
                        {
                            if (strict)
                            {
                                errorStatus = 409;
                                errorCode = "conflict";
                                errorMessage = $"Duplicate recipe rule id '{rule.Id}'.";
                                return false;
                            }
                            continue;
                        }
                        rules.Add(rule);
                    }
                    break;
            }
        }

        if (strict && enabled && leagues.Count == 0)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = "Select at least one league when vendor recipes are enabled.";
            return false;
        }

        var graphErr = ValidateCombinedGraph(rules, extraEdges: null);
        if (graphErr is not null)
        {
            if (strict)
            {
                errorStatus = graphErr.Value.Status;
                errorCode = graphErr.Value.Code;
                errorMessage = graphErr.Value.Message;
                return false;
            }
            // On non-strict disk load, fall back safely to disabled empty rules rather than activating a cycle/conflict.
            rules.Clear();
            enabled = false;
        }

        leagues.Sort(StringComparer.Ordinal);
        config = new RecipesConfig(enabled, [.. leagues], [.. rules]);
        return true;
    }

    static bool TryParseRule(
        JsonElement el,
        bool strict,
        ItemCatalog? catalog,
        out RecipeRuleConfig rule,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        rule = default!;
        errorStatus = 400;
        errorCode = "invalid";
        errorMessage = "Invalid recipe rule.";

        if (el.ValueKind != JsonValueKind.Object)
            return false;

        if (strict && !V14JsonStrict.CheckAllowedKeys(el, RuleKeys, out string? unknown))
        {
            errorMessage = $"Unexpected property '{unknown}' in recipe rule.";
            return false;
        }

        if (!el.TryGetProperty("id", out var idEl) || !V14JsonStrict.TryGetStrictString(idEl, out string id))
        {
            errorMessage = "Recipe rule requires string 'id'.";
            return false;
        }
        if (!IsValidRuleId(id))
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = "Recipe rule 'id' must match [a-z0-9-]{1,32}.";
            return false;
        }

        if (!el.TryGetProperty("inputs", out var inputsEl) || inputsEl.ValueKind != JsonValueKind.Array)
        {
            errorMessage = $"Recipe rule '{id}' requires 'inputs' array.";
            return false;
        }

        var inputs = new List<RecipeIngredientConfig>();
        var seenBases = new HashSet<string>(StringComparer.Ordinal);
        foreach (var inpEl in inputsEl.EnumerateArray())
        {
            if (inputs.Count >= MaxInputsPerRule)
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = $"Recipe rule '{id}' may have at most {MaxInputsPerRule} inputs.";
                return false;
            }
            if (!TryParseIngredient(inpEl, strict, isOutput: false, catalog, out var ing, out errorStatus, out errorCode, out errorMessage))
                return false;
            if (!seenBases.Add(ing.Base))
            {
                errorStatus = 400;
                errorCode = "invalid";
                errorMessage = $"Recipe rule '{id}' has duplicate input base '{ing.Base}'.";
                return false;
            }
            inputs.Add(ing);
        }

        if (inputs.Count == 0)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"Recipe rule '{id}' must specify at least 1 input.";
            return false;
        }

        if (!el.TryGetProperty("output", out var outputEl) || outputEl.ValueKind != JsonValueKind.Object)
        {
            errorMessage = $"Recipe rule '{id}' requires 'output' object.";
            return false;
        }
        if (!TryParseIngredient(outputEl, strict, isOutput: true, catalog, out var output, out errorStatus, out errorCode, out errorMessage))
            return false;

        rule = new RecipeRuleConfig(id, [.. inputs], output);
        return true;
    }

    static bool TryParseIngredient(
        JsonElement el,
        bool strict,
        bool isOutput,
        ItemCatalog? catalog,
        out RecipeIngredientConfig ingredient,
        out int errorStatus,
        out string? errorCode,
        out string? errorMessage)
    {
        ingredient = default!;
        errorStatus = 400;
        errorCode = "invalid";
        errorMessage = isOutput ? "Invalid recipe output." : "Invalid recipe input.";

        if (el.ValueKind != JsonValueKind.Object)
            return false;

        if (strict && !V14JsonStrict.CheckAllowedKeys(el, IngredientKeys, out string? unknown))
        {
            errorMessage = $"Unexpected property '{unknown}' in recipe {(isOutput ? "output" : "input")}.";
            return false;
        }

        if (!el.TryGetProperty("base", out var baseEl) || !V14JsonStrict.TryGetStrictString(baseEl, out string baseId))
        {
            errorMessage = $"Recipe {(isOutput ? "output" : "input")} requires string 'base'.";
            return false;
        }

        if (!IsAllowedBaseId(baseId))
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"Currency base '{baseId}' is not in the allowed whitelist.";
            return false;
        }

        if (IsRetiredSafe(baseId))
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"Currency base '{baseId}' is retired and cannot be used.";
            return false;
        }

        int maxCount = isOutput ? MaxOutputCountFallback : MaxInputCount;
        if (catalog is not null)
        {
            var bt = catalog.ById(baseId);
            if (bt is not { Supported: true })
            {
                errorStatus = 422;
                errorCode = "range";
                errorMessage = $"Currency base '{baseId}' is missing or unsupported.";
                return false;
            }
            if (isOutput)
                maxCount = Math.Max(1, (int)bt.MaxStack);
        }

        if (!el.TryGetProperty("count", out var countEl) || !V14JsonStrict.TryGetStrictInt32(countEl, out int count))
        {
            errorMessage = $"Recipe {(isOutput ? "output" : "input")} requires integer 'count'.";
            return false;
        }

        if (count < 1 || count > maxCount)
        {
            errorStatus = 422;
            errorCode = "range";
            errorMessage = $"Recipe {(isOutput ? "output" : "input")} 'count' must be between 1 and {maxCount}.";
            return false;
        }

        ingredient = new RecipeIngredientConfig(baseId, count);
        return true;
    }

    /// <summary>
    /// Validates duplicate input priority conflicts, direct cycles, and transitive cycles
    /// over the rule graph (plus optional external edges for Wave 3 card-set rules V14-42).
    /// </summary>
    public static (int Status, string Code, string Message)? ValidateCombinedGraph(
        IReadOnlyList<RecipeRuleConfig> rules,
        IEnumerable<(string FromBase, string ToBase)>? extraEdges = null)
    {
        var seenSignatures = new Dictionary<string, string>(StringComparer.Ordinal);
        var adjacency = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var rule in rules)
        {
            string sig = InputSignatureOf(rule.Inputs);
            if (seenSignatures.TryGetValue(sig, out string? existingId))
                return (409, "conflict", $"Rules '{existingId}' and '{rule.Id}' share the same input bases (priority conflict).");
            seenSignatures[sig] = rule.Id;

            foreach (var inp in rule.Inputs)
            {
                if (string.Equals(inp.Base, rule.Output.Base, StringComparison.Ordinal))
                    return (422, "range", $"Rule '{rule.Id}' contains a direct cycle.");

                if (!adjacency.TryGetValue(inp.Base, out var targets))
                {
                    targets = [];
                    adjacency[inp.Base] = targets;
                }
                targets.Add(rule.Output.Base);
            }
        }

        if (extraEdges is not null)
        {
            foreach (var (from, to) in extraEdges)
            {
                if (string.Equals(from, to, StringComparison.Ordinal))
                    return (422, "range", "Combined recipe graph contains a direct cycle.");
                if (!adjacency.TryGetValue(from, out var targets))
                {
                    targets = [];
                    adjacency[from] = targets;
                }
                targets.Add(to);
            }
        }

        // Standard 3-color DFS cycle detection (0=unvisited, 1=visiting, 2=visited).
        var color = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string node in adjacency.Keys)
        {
            if (color.GetValueOrDefault(node) != 0) continue;
            if (HasCycleDfs(node, adjacency, color))
                return (422, "range", "Recipe graph contains a transitive cycle.");
        }

        return null;
    }

    static bool HasCycleDfs(
        string node,
        Dictionary<string, List<string>> adjacency,
        Dictionary<string, int> color)
    {
        color[node] = 1;
        if (adjacency.TryGetValue(node, out var nextList))
        {
            for (int i = 0; i < nextList.Count; i++)
            {
                string next = nextList[i];
                int state = color.GetValueOrDefault(next);
                if (state == 1) return true;
                if (state == 0 && HasCycleDfs(next, adjacency, color))
                    return true;
            }
        }
        color[node] = 2;
        return false;
    }

    static bool IsRetiredSafe(string id)
    {
        try { return ItemDrops.IsRetired(id); }
        catch { return false; }
    }

    public (string DetailRu, string DetailEn)? DescribeChange()
    {
        if (!HasActiveEffect) return null;
        string ru = string.Format(
            CultureInfo.InvariantCulture,
            "правил: {0} · лиг: {1} (только соло)",
            Rules.Length,
            Leagues.Length);
        string en = string.Format(
            CultureInfo.InvariantCulture,
            "{0} rule(s) · {1} league(s) (SSF only)",
            Rules.Length,
            Leagues.Length);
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
                TitleRu: "Рецепты торговцев",
                TitleEn: "Vendor recipes",
                ValueRu: described.Value.DetailRu,
                ValueEn: described.Value.DetailEn),
        ];
    }
}
