using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record DropFeedConfig
{
    public const int MinHistoryEntries = 50;
    public const int MaxHistoryEntriesLimit = 500;
    public const int DefaultHistoryEntries = 300;
    public const int MinUniqueTier = 0;
    public const int MaxUniqueTierLimit = 6;
    public const int DefaultMaxUniqueTier = 1;
    public const int MaxAllowlistItems = 250;
    public const int MaxAllowlistEntryLength = 160;

    public static readonly string[] DefaultCurrencyAllowlist =
    [
        "Mirror of Kalandra",
        "Hinekora's Lock",
        "Divine Orb",
        "Reflecting Mist",
        "Sacred Orb",
        "Fracturing Orb",
    ];

    public static readonly string[] DefaultCardAllowlist =
    [
        "The Apothecary",
        "House of Mirrors",
        "The Doctor",
        "Unrequited Love",
        "The Price of Devotion",
        "The Fiend",
        "Seven Years Bad Luck",
    ];

    public static readonly string[] DefaultScarabAllowlist = [];

    public bool Enabled { get; init; } = false;
    public bool AnnounceInChat { get; init; } = true;
    public bool ShowOnPortal { get; init; } = true;
    public int MaxHistoryEntries { get; init; } = DefaultHistoryEntries;
    public bool IncludeUniques { get; init; } = true;
    public int MaxUniqueTier { get; init; } = DefaultMaxUniqueTier;
    public bool IncludeBossUniques { get; init; } = true;
    public bool IncludeSixLinks { get; init; } = true;
    public bool IncludeAwakenedAndFoil { get; init; } = true;
    public List<string> IncludeCurrencyAllowlist { get; init; } = [.. DefaultCurrencyAllowlist];
    public List<string> IncludeCardAllowlist { get; init; } = [.. DefaultCardAllowlist];
    public List<string> IncludeScarabAllowlist { get; init; } = [.. DefaultScarabAllowlist];
    public bool RevealUnidentifiedUniqueName { get; init; } = true;

    [JsonIgnore]
    public bool AnyActive => Enabled;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && AnnounceInChat
        && ShowOnPortal
        && MaxHistoryEntries == DefaultHistoryEntries
        && IncludeUniques
        && MaxUniqueTier == DefaultMaxUniqueTier
        && IncludeBossUniques
        && IncludeSixLinks
        && IncludeAwakenedAndFoil
        && RevealUnidentifiedUniqueName
        && SequenceEqualsIgnoreCase(IncludeCurrencyAllowlist, DefaultCurrencyAllowlist)
        && SequenceEqualsIgnoreCase(IncludeCardAllowlist, DefaultCardAllowlist)
        && SequenceEqualsIgnoreCase(IncludeScarabAllowlist, DefaultScarabAllowlist);

    public static DropFeedConfig Normalize(DropFeedConfig? cfg)
    {
        if (cfg is null)
            return new DropFeedConfig();

        return cfg with
        {
            MaxHistoryEntries = Math.Clamp(cfg.MaxHistoryEntries, MinHistoryEntries, MaxHistoryEntriesLimit),
            MaxUniqueTier = Math.Clamp(cfg.MaxUniqueTier, MinUniqueTier, MaxUniqueTierLimit),
            IncludeCurrencyAllowlist = NormalizeAllowlist(cfg.IncludeCurrencyAllowlist, DefaultCurrencyAllowlist),
            IncludeCardAllowlist = NormalizeAllowlist(cfg.IncludeCardAllowlist, DefaultCardAllowlist),
            IncludeScarabAllowlist = NormalizeAllowlist(cfg.IncludeScarabAllowlist, DefaultScarabAllowlist),
        };
    }

    internal static List<string> NormalizeAllowlist(IReadOnlyList<string>? source, string[] fallbackWhenNull)
    {
        if (source is null)
            return [.. fallbackWhenNull];

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>(Math.Min(source.Count, MaxAllowlistItems));
        for (int i = 0; i < source.Count && result.Count < MaxAllowlistItems; i++)
        {
            string? raw = source[i];
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string trimmed = raw.Trim();
            if (trimmed.Length > MaxAllowlistEntryLength)
                trimmed = trimmed[..MaxAllowlistEntryLength].Trim();
            if (trimmed.Length == 0) continue;
            if (seen.Add(trimmed))
                result.Add(trimmed);
        }
        return result;
    }

    static bool SequenceEqualsIgnoreCase(IReadOnlyList<string>? actual, string[] expected)
    {
        if (actual is null) return expected.Length == 0;
        if (actual.Count != expected.Length) return false;
        for (int i = 0; i < expected.Length; i++)
        {
            if (!string.Equals(actual[i]?.Trim(), expected[i], StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }
}
