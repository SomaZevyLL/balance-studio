using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record ConvenienceConfig
{
    /// <summary>Suppress stolen Headhunter / Inspired Learning Shroud Walker teleport &amp; smoke cloud.</summary>
    public bool SuppressShroudWalker { get; init; } = false;

    /// <summary>Automatically open ordinary campaign doors, grates, and smashables within ~30 cells.</summary>
    public bool AutoOpenCampaignDoors { get; init; } = false;

    /// <summary>Automatically level up ready, unlocked socketed skill gems whose requirements are met.</summary>
    public bool AutoLevelGems { get; init; } = false;

    [JsonIgnore]
    public bool AnyActive => SuppressShroudWalker || AutoOpenCampaignDoors || AutoLevelGems;

    [JsonIgnore]
    public int ActiveCount => (SuppressShroudWalker ? 1 : 0) + (AutoOpenCampaignDoors ? 1 : 0) + (AutoLevelGems ? 1 : 0);

    [JsonIgnore]
    public bool IsDefault => !AnyActive;

    public static ConvenienceConfig Normalize(ConvenienceConfig? cfg) => new()
    {
        SuppressShroudWalker = cfg?.SuppressShroudWalker ?? false,
        AutoOpenCampaignDoors = cfg?.AutoOpenCampaignDoors ?? false,
        AutoLevelGems = cfg?.AutoLevelGems ?? false,
    };

    public ConvenienceConfig Normalized() => Normalize(this);
}
