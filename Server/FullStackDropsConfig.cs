using System.Globalization;
using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record FullStackParsedOverride(
    double ChancePct,
    string Mode,
    int FixedCount = 1,
    int MinCount = 1,
    int MaxCount = 1)
{
    [JsonIgnore]
    public bool Disabled => ChancePct <= 0;
}

public sealed record FullStackGroupRule
{
    public double ChancePct { get; init; } = 0.0;
    public string Mode { get; init; } = FullStackDropsConfig.ModeFull;
    public int FixedCount { get; init; } = 1;
    public int MinCount { get; init; } = 1;
    public int MaxCount { get; init; } = 1;

    [JsonIgnore]
    public bool IsActive =>
        string.Equals(Mode, FullStackDropsConfig.ModeRandom, StringComparison.OrdinalIgnoreCase)
            ? true
            : ChancePct > 0.0;

    [JsonIgnore]
    public bool IsDefault =>
        !IsActive
        && Math.Abs(ChancePct) < 1e-6
        && string.Equals(Mode ?? FullStackDropsConfig.ModeFull, FullStackDropsConfig.ModeFull, StringComparison.OrdinalIgnoreCase)
        && FixedCount == 1
        && MinCount == 1
        && MaxCount == 1;
}

public sealed record FullStackDropsConfig
{
    public const int MaxGoldStack = 50_000;
    public const int MaxItemStack = ushort.MaxValue;
    public const int MaxAzuriteAmount = 1_000_000;

    public const string ModeFull = "full";
    public const string ModeFixed = "fixed";
    public const string ModeRandom = "random";

    public const string GroupCurrency = "currency";
    public const string GroupDivCards = "divCards";
    public const string GroupFragments = "fragments";
    public const string GroupMapFragments = "mapFragments";
    public const string GroupGold = "gold";
    public const string GroupAzurite = "azurite";

    public static readonly string[] GroupKeys =
    [
        GroupCurrency,
        GroupDivCards,
        GroupFragments,
        GroupMapFragments,
        GroupGold,
        GroupAzurite,
    ];

    public bool Enabled { get; init; } = false;
    public FullStackGroupRule Currency { get; init; } = new();
    public FullStackGroupRule DivCards { get; init; } = new();
    public FullStackGroupRule Fragments { get; init; } = new();
    public FullStackGroupRule MapFragments { get; init; } = new();
    public FullStackGroupRule Gold { get; init; } = new();
    public FullStackGroupRule Azurite { get; init; } = new();
    public Dictionary<string, string> Overrides { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool HasAnyActiveRules =>
        Currency?.IsActive == true
        || DivCards?.IsActive == true
        || Fragments?.IsActive == true
        || MapFragments?.IsActive == true
        || Gold?.IsActive == true
        || Azurite?.IsActive == true
        || (Overrides is { Count: > 0 });

    [JsonIgnore]
    public bool IsEmpty => !Enabled || !HasAnyActiveRules;

    [JsonIgnore]
    public int ActiveGroupCount =>
        !Enabled ? 0
        : (Currency?.IsActive == true ? 1 : 0)
            + (DivCards?.IsActive == true ? 1 : 0)
            + (Fragments?.IsActive == true ? 1 : 0)
            + (MapFragments?.IsActive == true ? 1 : 0)
            + (Gold?.IsActive == true ? 1 : 0)
            + (Azurite?.IsActive == true ? 1 : 0);

    [JsonIgnore]
    public int ActiveRuleCount => !Enabled ? 0 : ActiveGroupCount + (Overrides?.Count ?? 0);

    public FullStackGroupRule? RuleForGroup(string? groupKey) => groupKey switch
    {
        GroupCurrency => Currency,
        GroupDivCards => DivCards,
        GroupFragments => Fragments,
        GroupMapFragments => MapFragments,
        GroupGold => Gold,
        GroupAzurite => Azurite,
        _ => null,
    };

    public static string NormalizeMode(string? mode) => (mode ?? ModeFull).Trim().ToLowerInvariant() switch
    {
        ModeFixed => ModeFixed,
        ModeRandom => ModeRandom,
        _ => ModeFull,
    };

    public static int MaxLimitForGroup(string groupKey) => groupKey switch
    {
        GroupAzurite => MaxAzuriteAmount,
        GroupGold => MaxGoldStack,
        _ => MaxItemStack,
    };

    public static FullStackGroupRule NormalizeRule(FullStackGroupRule? rule, string groupKey)
    {
        if (rule is null) return new FullStackGroupRule();
        int maxLimit = MaxLimitForGroup(groupKey);
        string mode = NormalizeMode(rule.Mode);
        double chance = double.IsFinite(rule.ChancePct)
            ? Math.Round(Math.Clamp(rule.ChancePct, 0.0, 100.0), 2)
            : 0.0;
        if (mode == ModeRandom)
            chance = 100.0;
        int fixedCount = Math.Clamp(rule.FixedCount, 1, maxLimit);
        int minCount = Math.Clamp(rule.MinCount, 1, maxLimit);
        int maxCount = Math.Clamp(rule.MaxCount, 1, maxLimit);
        if (minCount > maxCount) (minCount, maxCount) = (maxCount, minCount);
        return new FullStackGroupRule
        {
            ChancePct = chance,
            Mode = mode,
            FixedCount = fixedCount,
            MinCount = minCount,
            MaxCount = maxCount,
        };
    }

    public static string FormatOverride(FullStackParsedOverride ov)
    {
        string c = Math.Round(ov.ChancePct, 2).ToString("0.##", CultureInfo.InvariantCulture);
        if (ov.Disabled) return "0";
        return ov.Mode switch
        {
            ModeFixed => $"{c} fixed {ov.FixedCount}",
            ModeRandom => $"{c} random {ov.MinCount}-{ov.MaxCount}",
            _ => $"{c} full",
        };
    }

    /// <summary>
    /// Parses a per-item override rule of the form:
    /// <c>chance [full|fixed N|random A-B]</c> (e.g. <c>50</c>, <c>100 full</c>, <c>100 fixed 10</c>, <c>30 random 5-15</c>, <c>0</c>).
    /// </summary>
    public static bool TryParseOverride(string? raw, out FullStackParsedOverride parsed, int maxLimit = MaxItemStack)
    {
        parsed = new FullStackParsedOverride(0, ModeFull);
        if (string.IsNullOrWhiteSpace(raw)) return false;

        string text = raw.Trim().Replace('–', '-').Replace('—', '-');
        string[] tokens = text.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0) return false;

        string chanceTok = tokens[0].TrimEnd('%').Replace(',', '.');
        if (!double.TryParse(chanceTok, NumberStyles.Float, CultureInfo.InvariantCulture, out double chance)
            || !double.IsFinite(chance)
            || chance < 0.0 || chance > 100.0)
        {
            return false;
        }
        chance = Math.Round(chance, 2);

        if (tokens.Length == 1)
        {
            parsed = new FullStackParsedOverride(chance, ModeFull);
            return true;
        }

        string modeTok = tokens[1].ToLowerInvariant();
        if (modeTok == ModeFull)
        {
            if (tokens.Length != 2) return false;
            parsed = new FullStackParsedOverride(chance, ModeFull);
            return true;
        }

        if (modeTok == ModeFixed)
        {
            if (tokens.Length != 3) return false;
            if (!int.TryParse(tokens[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) || n <= 0)
                return false;
            parsed = new FullStackParsedOverride(chance, ModeFixed, FixedCount: Math.Clamp(n, 1, maxLimit));
            return true;
        }

        if (modeTok == ModeRandom)
        {
            string rangeText = string.Concat(tokens.Skip(2));
            if (string.IsNullOrEmpty(rangeText)) return false;
            string[] bounds = rangeText.Split('-', StringSplitOptions.RemoveEmptyEntries);
            if (bounds.Length != 2) return false;
            if (!int.TryParse(bounds[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int a)
                || !int.TryParse(bounds[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int b)
                || a <= 0 || b <= 0)
                return false;
            a = Math.Clamp(a, 1, maxLimit);
            b = Math.Clamp(b, 1, maxLimit);
            if (a > b) (a, b) = (b, a);
            parsed = new FullStackParsedOverride(chance, ModeRandom, MinCount: a, MaxCount: b);
            return true;
        }

        return false;
    }

    public static FullStackDropsConfig Normalize(FullStackDropsConfig? cfg)
    {
        if (cfg is null) return new FullStackDropsConfig();

        var cleanOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (cfg.Overrides is not null)
        {
            foreach (var (rawKey, rawVal) in cfg.Overrides)
            {
                if (string.IsNullOrWhiteSpace(rawKey) || string.IsNullOrWhiteSpace(rawVal)) continue;
                string key = rawKey.Trim();
                int limit = string.Equals(key, "Gold", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, ItemDrops.GoldId, StringComparison.OrdinalIgnoreCase)
                    ? MaxGoldStack
                    : MaxItemStack;
                if (!TryParseOverride(rawVal, out var parsed, limit)) continue;
                cleanOverrides[key] = FormatOverride(parsed);
            }
        }

        return new FullStackDropsConfig
        {
            Enabled = cfg.Enabled,
            Currency = NormalizeRule(cfg.Currency, GroupCurrency),
            DivCards = NormalizeRule(cfg.DivCards, GroupDivCards),
            Fragments = NormalizeRule(cfg.Fragments, GroupFragments),
            MapFragments = NormalizeRule(cfg.MapFragments, GroupMapFragments),
            Gold = NormalizeRule(cfg.Gold, GroupGold),
            Azurite = NormalizeRule(cfg.Azurite, GroupAzurite),
            Overrides = cleanOverrides,
        };
    }
}
