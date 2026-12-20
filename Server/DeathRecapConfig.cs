using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record DeathRecapConfig
{
    public const double MinWindowSeconds = 3.0;
    public const double MaxWindowSeconds = 30.0;
    public const double DefaultWindowSeconds = 8.0;

    public const int MinHistoryEntries = 50;
    public const int MaxHistoryEntriesLimit = 500;
    public const int DefaultHistoryEntries = 200;

    public bool Enabled { get; init; } = false;
    public bool ShowOnPortal { get; init; } = true;
    public bool MaskAccountNames { get; init; } = true;
    public bool MaskCharacterNames { get; init; } = false;
    public double WindowSeconds { get; init; } = DefaultWindowSeconds;
    public int MaxHistoryEntries { get; init; } = DefaultHistoryEntries;

    [JsonIgnore]
    public bool AnyActive => Enabled;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && ShowOnPortal
        && MaskAccountNames
        && !MaskCharacterNames
        && Math.Abs(WindowSeconds - DefaultWindowSeconds) < 1e-6
        && MaxHistoryEntries == DefaultHistoryEntries;

    public static DeathRecapConfig Normalize(DeathRecapConfig? cfg)
    {
        if (cfg is null)
            return new DeathRecapConfig();

        double win = double.IsFinite(cfg.WindowSeconds)
            ? Math.Clamp(Math.Round(cfg.WindowSeconds, 1), MinWindowSeconds, MaxWindowSeconds)
            : DefaultWindowSeconds;

        int maxEntries = Math.Clamp(cfg.MaxHistoryEntries, MinHistoryEntries, MaxHistoryEntriesLimit);

        return cfg with
        {
            WindowSeconds = win,
            MaxHistoryEntries = maxEntries,
        };
    }
}
