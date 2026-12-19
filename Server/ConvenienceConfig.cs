using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record ConvenienceConfig
{
    /// <summary>Suppress stolen Headhunter / Inspired Learning Shroud Walker teleport &amp; smoke cloud.</summary>
    public bool SuppressShroudWalker { get; init; } = false;

    /// <summary>Automatically open ordinary campaign doors, grates, and smashables within ~30 cells.</summary>
    public bool AutoOpenCampaignDoors { get; init; } = false;

    [JsonIgnore]
    public bool AnyActive => SuppressShroudWalker || AutoOpenCampaignDoors;

    [JsonIgnore]
    public int ActiveCount => (SuppressShroudWalker ? 1 : 0) + (AutoOpenCampaignDoors ? 1 : 0);

    [JsonIgnore]
    public bool IsDefault => !AnyActive;

    public static ConvenienceConfig Normalize(ConvenienceConfig? cfg) => new()
    {
        SuppressShroudWalker = cfg?.SuppressShroudWalker ?? false,
        AutoOpenCampaignDoors = cfg?.AutoOpenCampaignDoors ?? false,
    };

    public ConvenienceConfig Normalized() => Normalize(this);
}
