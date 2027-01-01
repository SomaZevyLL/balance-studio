using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record SkipCampaignRewardEntry
{
    /// <summary>Item, currency, or unique name / Metadata ID (e.g. "Chaos Orb", "Divine Orb", "Tabula Rasa", or Metadata/Items/...).</summary>
    public string Target { get; init; } = "";

    /// <summary>Quantity to grant (1..100000 for stackable currency/items; clamped 1..20 for non-stackable uniques/gear).</summary>
    public int Amount { get; init; } = 1;

    /// <summary>"auto" | "currency" | "unique" | "item"</summary>
    public string Kind { get; init; } = "auto";
}

public sealed record SkipCampaignConfig
{
    public bool Enabled { get; init; } = false;
    public bool RequireLeagueCompletion { get; init; }
    public int CompletionMinLevel { get; init; } = 65;
    public int TargetLevel { get; init; } = 68;
    public bool PerCharacterRewards { get; init; }
    public long StartingGold { get; init; } = 1_000_000;
    public ushort RefundPoints { get; init; } = 20;
    /// <summary>Ascendancy points to grant via Labyrinth tiers: 0, 2, 4, 6, or 8.</summary>
    public int AscendancyPoints { get; init; } = 6;
    /// <summary>"eramir" (Kill All, +1 passive) | "alira" | "kraityn" | "oak" | "none"</summary>
    public string DefaultBandit { get; init; } = "eramir";
    public List<SkipCampaignRewardEntry> ExtraRewards { get; init; } = [];

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && !RequireLeagueCompletion && CompletionMinLevel == 65
        && TargetLevel == 68
        && !PerCharacterRewards && StartingGold == 1_000_000
        && RefundPoints == 20
        && AscendancyPoints == 6
        && string.Equals(DefaultBandit, "eramir", StringComparison.OrdinalIgnoreCase)
        && (ExtraRewards is null || ExtraRewards.Count == 0);

    public static string NormalizeBandit(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "eramir";
        return value.Trim().ToLowerInvariant() switch
        {
            "eramir" or "kill" or "killall" or "kill_all" or "all" => "eramir",
            "alira" => "alira",
            "kraityn" => "kraityn",
            "oak" => "oak",
            "none" or "open" or "skip" => "none",
            _ => "eramir",
        };
    }

    public static int NormalizeAscendancyPoints(int points)
    {
        if (points <= 0) return 0;
        if (points <= 2) return 2;
        if (points <= 4) return 4;
        if (points <= 6) return 6;
        return 8;
    }

    public static string NormalizeRewardKind(string? kind)
    {
        if (string.IsNullOrWhiteSpace(kind)) return "auto";
        return kind.Trim().ToLowerInvariant() switch
        {
            "currency" => "currency",
            "unique" => "unique",
            "item" => "item",
            _ => "auto",
        };
    }
}
