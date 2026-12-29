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
    public const int MinItemLevelThreshold = 0;
    public const int MaxItemLevelThreshold = 100;
    public const int DefaultFracturedMinItemLevel = 82;
    public const int DefaultRareJewelMinItemLevel = 84;
    public const int MaxAllowlistItems = 250;
    public const int MaxAllowlistEntryLength = 160;

    public static readonly string[] DefaultUniqueAllowlist =
    [
        "Mageblood",
        "Headhunter",
        "Original Sin",
        "Nimis",
        "Progenesis",
        "Ashes of the Stars",
        "Watcher's Eye",
        "Forbidden Flame",
        "Forbidden Flesh",
        "Glorious Vanity",
        "Lethal Pride",
        "Brutal Restraint",
        "Militant Faith",
        "Elegant Hubris",
        "Defiance of Destiny",
        "The Squire",
        "Kalandra's Touch",
    ];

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

    public static readonly string[] DefaultScarabAllowlist =
    [
        "Horned Scarab of Tradition",
        "Horned Scarab of Preservation",
        "Horned Scarab of Glittering",
        "Horned Scarab of Bloodlines",
        "Horned Scarab of Awakening",
        "Horned Scarab of Pandemonium",
        "Legion Scarab of Eternal Conflict",
        "Blight Scarab of Blooming",
        "Blight Scarab of Invigoration",
        "Harvest Scarab of Cornucopia",
        "Domination Scarab of Terrors",
        "Essence Scarab of Calcification",
        "Ultimatum Scarab of Catalysing",
        "Ambush Scarab of Containment",
        "Cartography Scarab of Risk",
        "Divination Scarab of Pilfering",
    ];

    public static readonly string[] DefaultChatExcludedCategories =
    [
        "six_link",
        "fractured",
        "synthesised",
        "rare_jewels_maps",
    ];

    // Master & publication channels
    public bool Enabled { get; init; } = false;
    public bool AnnounceInChat { get; init; } = true;
    public bool PublishToWebFeed { get; init; } = true;
    public bool ShowOnPortal { get; init; } = true;
    public List<string> ChatExcludedCategories { get; init; } = [.. DefaultChatExcludedCategories];
    public int MaxHistoryEntries { get; init; } = DefaultHistoryEntries;

    // Default-ON rare categories (when Enabled == true)
    public bool IncludeUniques { get; init; } = true;
    public int MaxUniqueTier { get; init; } = DefaultMaxUniqueTier;
    public bool IncludeUniqueAllowlistEnabled { get; init; } = true;
    public List<string> IncludeUniqueAllowlist { get; init; } = [.. DefaultUniqueAllowlist];
    public bool IncludeBossUniques { get; init; } = true;
    public bool IncludeUberUniques { get; init; } = true;
    public bool IncludeFoulbornAndVestigial { get; init; } = true;
    public bool IncludeReliquaryKeys { get; init; } = true;
    public bool IncludeUberFragments { get; init; } = true;
    public bool IncludeIdols { get; init; } = true;
    public bool IncludeLeagueSpecial { get; init; } = true;
    public bool IncludeAwakenedAndFoil { get; init; } = true;
    public bool IncludeHighLevelGems { get; init; } = true;
    public bool IncludeCosmetics { get; init; } = true;
    public List<string> IncludeCurrencyAllowlist { get; init; } = [.. DefaultCurrencyAllowlist];
    public List<string> IncludeCardAllowlist { get; init; } = [.. DefaultCardAllowlist];
    public List<string> IncludeScarabAllowlist { get; init; } = [.. DefaultScarabAllowlist];

    // Opt-in / Default-OFF noisy categories (admin toggles on explicitly)
    public bool IncludeSixLinks { get; init; } = false;
    public bool IncludeFractured { get; init; } = false;
    public int FracturedMinItemLevel { get; init; } = DefaultFracturedMinItemLevel;
    public bool IncludeSynthesised { get; init; } = false;
    public bool IncludeInfluencedDoubleCorrupt { get; init; } = false;
    public bool IncludeRareJewelsAndMaps { get; init; } = false;
    public int RareJewelMinItemLevel { get; init; } = DefaultRareJewelMinItemLevel;

    // Unidentified unique spoiler protection
    public bool RevealUnidentifiedUniqueName { get; init; } = true;

    [JsonIgnore]
    public bool AnyActive => Enabled;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && AnnounceInChat
        && PublishToWebFeed
        && ShowOnPortal
        && MaxHistoryEntries == DefaultHistoryEntries
        && IncludeUniques
        && MaxUniqueTier == DefaultMaxUniqueTier
        && IncludeUniqueAllowlistEnabled
        && IncludeBossUniques
        && IncludeUberUniques
        && IncludeFoulbornAndVestigial
        && IncludeReliquaryKeys
        && IncludeUberFragments
        && IncludeIdols
        && IncludeLeagueSpecial
        && IncludeAwakenedAndFoil
        && IncludeHighLevelGems
        && IncludeCosmetics
        && !IncludeSixLinks
        && !IncludeFractured
        && FracturedMinItemLevel == DefaultFracturedMinItemLevel
        && !IncludeSynthesised
        && !IncludeInfluencedDoubleCorrupt
        && !IncludeRareJewelsAndMaps
        && RareJewelMinItemLevel == DefaultRareJewelMinItemLevel
        && RevealUnidentifiedUniqueName
        && SequenceEqualsIgnoreCase(ChatExcludedCategories, DefaultChatExcludedCategories)
        && SequenceEqualsIgnoreCase(IncludeUniqueAllowlist, DefaultUniqueAllowlist)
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
            FracturedMinItemLevel = Math.Clamp(cfg.FracturedMinItemLevel, MinItemLevelThreshold, MaxItemLevelThreshold),
            RareJewelMinItemLevel = Math.Clamp(cfg.RareJewelMinItemLevel, MinItemLevelThreshold, MaxItemLevelThreshold),
            ChatExcludedCategories = NormalizeCategoryList(cfg.ChatExcludedCategories, DefaultChatExcludedCategories),
            IncludeUniqueAllowlist = NormalizeAllowlist(cfg.IncludeUniqueAllowlist, DefaultUniqueAllowlist),
            IncludeCurrencyAllowlist = NormalizeAllowlist(cfg.IncludeCurrencyAllowlist, DefaultCurrencyAllowlist),
            IncludeCardAllowlist = NormalizeAllowlist(cfg.IncludeCardAllowlist, DefaultCardAllowlist),
            IncludeScarabAllowlist = NormalizeAllowlist(cfg.IncludeScarabAllowlist, DefaultScarabAllowlist),
        };
    }

    internal static List<string> NormalizeCategoryList(IReadOnlyList<string>? source, string[] fallbackWhenNull)
    {
        if (source is null)
            return [.. fallbackWhenNull];

        var valid = DropFeedService.ValidCategorySet;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>(Math.Min(source.Count, valid.Count));
        for (int i = 0; i < source.Count; i++)
        {
            string? raw = source[i];
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string norm = raw.Trim().ToLowerInvariant();
            if (!valid.Contains(norm)) continue;
            if (seen.Add(norm))
                result.Add(norm);
        }
        return result;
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
