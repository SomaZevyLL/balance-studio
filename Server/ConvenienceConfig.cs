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

    public bool SuppressIcePrison { get; init; }
    public bool SuppressTemporalBubble { get; init; }
    public bool SuppressEchoist { get; init; }
    public bool SuppressManaSiphoner { get; init; }
    public bool SuppressMagmaBarrier { get; init; }
    public bool SuppressTrickster { get; init; }

    public bool CharacterSizeEnabled { get; init; }
    public bool FixedVisualScale { get; init; }
    public int MaxVisualScalePct { get; init; } = 100;
    public bool FullMapReveal { get; init; }
    public double GroundItemViewMultiplier { get; init; } = 1;
    public bool RareMonsterRadar { get; init; }
    public bool UniqueMonsterRadar { get; init; }
    public double GoldPickupMultiplier { get; init; } = 1;

    public bool AutoOpenCampaignDoors { get; init; } = false;
    public bool AutoOpenMapDoors { get; init; }
    public bool AutoOpenChests { get; init; }
    public bool AutoOpenBreakables { get; init; }
    public int AutoOpenRadius { get; init; } = 30;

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
    public bool AnyHhFilter => SuppressShroudWalker || SuppressIcePrison || SuppressTemporalBubble
        || SuppressEchoist || SuppressManaSiphoner || SuppressMagmaBarrier || SuppressTrickster;
    [JsonIgnore]
    public bool AnyAutoOpen => AutoOpenCampaignDoors || AutoOpenMapDoors || AutoOpenChests || AutoOpenBreakables;
    [JsonIgnore]
    public bool AnyRadar => RareMonsterRadar || UniqueMonsterRadar;
    [JsonIgnore]
    public bool AnyActive => ActiveCount != 0;

    [JsonIgnore]
    public int ActiveCount =>
        (SuppressShroudWalker ? 1 : 0)
        + (SuppressIcePrison ? 1 : 0)
        + (SuppressTemporalBubble ? 1 : 0)
        + (SuppressEchoist ? 1 : 0)
        + (SuppressManaSiphoner ? 1 : 0)
        + (SuppressMagmaBarrier ? 1 : 0)
        + (SuppressTrickster ? 1 : 0)
        + (CharacterSizeEnabled ? 1 : 0)
        + (FullMapReveal ? 1 : 0)
        + (GroundItemViewMultiplier > 1 ? 1 : 0)
        + (RareMonsterRadar ? 1 : 0)
        + (UniqueMonsterRadar ? 1 : 0)
        + (GoldPickupMultiplier > 1 ? 1 : 0)
        + (AutoOpenCampaignDoors ? 1 : 0)
        + (AutoOpenMapDoors ? 1 : 0)
        + (AutoOpenChests ? 1 : 0)
        + (AutoOpenBreakables ? 1 : 0)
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

    static double Multiplier(double value, double max) => double.IsFinite(value) ? Math.Clamp(value, 1, max) : 1;

    public static ConvenienceConfig Normalize(ConvenienceConfig? cfg) => (cfg ?? new ConvenienceConfig()) with
    {
        MaxVisualScalePct = Math.Clamp(cfg?.MaxVisualScalePct ?? 100, 100, 150),
        GroundItemViewMultiplier = Multiplier(cfg?.GroundItemViewMultiplier ?? 1, 4),
        GoldPickupMultiplier = Multiplier(cfg?.GoldPickupMultiplier ?? 1, 10),
        AutoOpenRadius = Math.Clamp(cfg?.AutoOpenRadius ?? 30, 10, 80),
        AutoLevelDelaySeconds = Math.Clamp(cfg?.AutoLevelDelaySeconds ?? 0, MinAutoLevelDelaySeconds, MaxAutoLevelDelaySeconds),
        AutoLevelDefaultCaps = NormalizeCaps(cfg?.AutoLevelDefaultCaps),
    };

    public ConvenienceConfig Normalized() => Normalize(this);
}
