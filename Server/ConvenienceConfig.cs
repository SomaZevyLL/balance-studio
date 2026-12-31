using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record ConvenienceConfig
{
    public const int MinAutoLevelDelaySeconds = 0;
    public const int MaxAutoLevelDelaySeconds = 30;
    public const int MinGemCapLevel = 1;
    public const int MaxGemCapLevel = 30;
    public const int MaxDefaultCapEntries = 100;

    /// <summary>Suppress stolen Headhunter / Inspired Learning Shroud Walker teleport &amp; smoke cloud.</summary>
    public bool SuppressShroudWalker { get; init; } = false;

    /// <summary>Automatically open ordinary campaign doors, grates, and smashables within ~30 cells.</summary>
    public bool AutoOpenCampaignDoors { get; init; } = false;

    public bool UnlockThirdRingSlot { get; init; }
    public bool AutoRescueRing3OnDisable { get; init; } = true;
    public bool UniversalMapKillCounter { get; init; }
    public bool LargeMapKillCounter { get; init; }
    public bool AllowKillCounterCommand { get; init; } = true;

    /// <summary>Automatically level up ready, unlocked socketed skill gems whose requirements are met.</summary>
    public bool AutoLevelGems { get; init; } = false;

    /// <summary>When AutoLevelGems is enabled, prevent active gems linked to Cast when Damage Taken Support from leveling past CWDT's supported required level.</summary>
    public bool AutoLevelProtectCwdtLinks { get; init; } = true;

    /// <summary>Optional delay (seconds, 0–30) after a gem becomes ready before auto-leveling it, giving the player time to right-click lock manually.</summary>
    public int AutoLevelDelaySeconds { get; init; } = 0;

    /// <summary>Optional server-wide default gem level caps (Gem name -> max level 1..30). Personal /bs_gemcap overrides take priority.</summary>
    public Dictionary<string, int> AutoLevelDefaultCaps { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Act 4 softlock fix: make The Grand Arena (1_4_5_2) AreaTransitionToggleableReverse doors clickable.</summary>
    public bool FixAct4GrandArena { get; init; } = false;

    /// <summary>Act 4 softlock fix: live-respawn Oriath Portal in The Ascent (1_4_7) immediately after pulling the Resonator lever.</summary>
    public bool FixAct4AscentPortal { get; init; } = false;

    /// <summary>Restore natural PoE +1 (Magic/Rare) and +1/+2 (Unique/Map Boss) higher-tier map drops on Atlas maps T1–T15 when 0 Atlas tier nodes / 0 Voidstones are active.</summary>
    public bool FixNaturalMapTierDrops { get; init; } = false;

    [JsonIgnore]
    public bool AnyActive => UnlockThirdRingSlot || UniversalMapKillCounter || SuppressShroudWalker || AutoOpenCampaignDoors || AutoLevelGems || FixAct4GrandArena || FixAct4AscentPortal || FixNaturalMapTierDrops;

    [JsonIgnore]
    public int ActiveCount =>
        (SuppressShroudWalker ? 1 : 0)
        + (AutoOpenCampaignDoors ? 1 : 0)
        + (UnlockThirdRingSlot ? 1 : 0)
        + (UniversalMapKillCounter ? 1 : 0)
        + (AutoLevelGems ? 1 : 0)
        + (FixAct4GrandArena ? 1 : 0)
        + (FixAct4AscentPortal ? 1 : 0)
        + (FixNaturalMapTierDrops ? 1 : 0);

    [JsonIgnore]
    public bool IsDefault => !AnyActive;

    public static Dictionary<string, int> NormalizeCaps(IReadOnlyDictionary<string, int>? raw)
    {
        var clean = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (raw is null || raw.Count == 0) return clean;
        foreach (var (k, v) in raw)
        {
            if (clean.Count >= MaxDefaultCapEntries) break;
            if (string.IsNullOrWhiteSpace(k)) continue;
            string name = k.Trim();
            if (name.Length > 100) name = name[..100];
            if (v < MinGemCapLevel || v > MaxGemCapLevel) continue;
            clean[name] = v;
        }
        return clean;
    }

    public static ConvenienceConfig Normalize(ConvenienceConfig? cfg) => new()
    {
        SuppressShroudWalker = cfg?.SuppressShroudWalker ?? false,
        AutoOpenCampaignDoors = cfg?.AutoOpenCampaignDoors ?? false,
        UnlockThirdRingSlot = cfg?.UnlockThirdRingSlot ?? false,
        AutoRescueRing3OnDisable = cfg?.AutoRescueRing3OnDisable ?? true,
        UniversalMapKillCounter = cfg?.UniversalMapKillCounter ?? false,
        LargeMapKillCounter = cfg?.LargeMapKillCounter ?? false,
        AllowKillCounterCommand = cfg?.AllowKillCounterCommand ?? true,
        AutoLevelGems = cfg?.AutoLevelGems ?? false,
        AutoLevelProtectCwdtLinks = cfg?.AutoLevelProtectCwdtLinks ?? true,
        AutoLevelDelaySeconds = Math.Clamp(cfg?.AutoLevelDelaySeconds ?? 0, MinAutoLevelDelaySeconds, MaxAutoLevelDelaySeconds),
        AutoLevelDefaultCaps = NormalizeCaps(cfg?.AutoLevelDefaultCaps),
        FixAct4GrandArena = cfg?.FixAct4GrandArena ?? false,
        FixAct4AscentPortal = cfg?.FixAct4AscentPortal ?? false,
        FixNaturalMapTierDrops = cfg?.FixNaturalMapTierDrops ?? false,
    };

    public ConvenienceConfig Normalized() => Normalize(this);
}
