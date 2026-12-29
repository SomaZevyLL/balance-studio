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

    public const string DefaultChatLanguage = "ru";

    public bool Enabled { get; init; } = false;
    public bool ShowOnPortal { get; init; } = true;
    public string PortalDetail { get; init; } = "combat";
    public bool MaskAccountNames { get; init; } = true;
    public bool MaskCharacterNames { get; init; } = false;
    public double WindowSeconds { get; init; } = DefaultWindowSeconds;
    public int MaxHistoryEntries { get; init; } = DefaultHistoryEntries;
    public bool ChatEnabled { get; init; } = false;
    public string ChatLanguage { get; init; } = DefaultChatLanguage;

    [JsonIgnore]
    public bool AnyActive => Enabled;

    [JsonIgnore]
    public bool ChatSummaryActive => Enabled && ChatEnabled;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && ShowOnPortal
        && PortalDetail == "combat"
        && MaskAccountNames
        && !MaskCharacterNames
        && Math.Abs(WindowSeconds - DefaultWindowSeconds) < 1e-6
        && MaxHistoryEntries == DefaultHistoryEntries
        && !ChatEnabled
        && string.Equals(ChatLanguage, DefaultChatLanguage, StringComparison.Ordinal);

    public static bool IsValidChatLanguage(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return true;
        string trimmed = raw.Trim();
        return string.Equals(trimmed, "ru", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "en", StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizeChatLanguage(string? raw) =>
        string.Equals(raw?.Trim(), "en", StringComparison.OrdinalIgnoreCase) ? "en" : DefaultChatLanguage;

    public static DeathRecapConfig Normalize(DeathRecapConfig? cfg)
    {
        if (cfg is null)
            return new DeathRecapConfig();

        double win = double.IsFinite(cfg.WindowSeconds)
            ? Math.Clamp(Math.Round(cfg.WindowSeconds, 1), MinWindowSeconds, MaxWindowSeconds)
            : DefaultWindowSeconds;

        int maxEntries = Math.Clamp(cfg.MaxHistoryEntries, MinHistoryEntries, MaxHistoryEntriesLimit);
        string chatLang = NormalizeChatLanguage(cfg.ChatLanguage);

        return cfg with
        {
            WindowSeconds = win,
            MaxHistoryEntries = maxEntries,
            ChatLanguage = chatLang,
            PortalDetail = cfg.PortalDetail?.Trim().ToLowerInvariant() switch
            {
                "full" => "full",
                "summary" => "summary",
                _ => "combat",
            },
        };
    }
}
