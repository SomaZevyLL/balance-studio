using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record ChatHubConfig
{
    public const int MinChannel = 1;
    public const int MaxChannel = 9999;

    public bool Enabled { get; init; } = false;
    public bool MergeLanguages { get; init; } = true;
    public bool AutoJoinGlobal { get; init; } = true;
    public int DefaultGlobalChannel { get; init; } = 1;
    public bool AutoJoinTrade { get; init; } = true;
    public int DefaultTradeChannel { get; init; } = 1;
    public bool AutoJoinOnSay { get; init; } = true;
    public bool AllowWhisperAcrossLanguages { get; init; } = true;
    public bool BroadcastJoinNotice { get; init; } = true;

    [JsonIgnore]
    public bool AnyActive => Enabled;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && MergeLanguages
        && AutoJoinGlobal
        && DefaultGlobalChannel == 1
        && AutoJoinTrade
        && DefaultTradeChannel == 1
        && AutoJoinOnSay
        && AllowWhisperAcrossLanguages
        && BroadcastJoinNotice;

    public static ChatHubConfig Normalize(ChatHubConfig? cfg)
    {
        if (cfg is null)
            return new ChatHubConfig();

        int global = cfg.DefaultGlobalChannel <= 0
            ? MinChannel
            : Math.Clamp(cfg.DefaultGlobalChannel, MinChannel, MaxChannel);
        int trade = cfg.DefaultTradeChannel <= 0
            ? MinChannel
            : Math.Clamp(cfg.DefaultTradeChannel, MinChannel, MaxChannel);

        return cfg with
        {
            DefaultGlobalChannel = global,
            DefaultTradeChannel = trade,
        };
    }
}
