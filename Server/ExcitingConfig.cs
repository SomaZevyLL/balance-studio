using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record WellRolledConfig
{
    public bool Enabled { get; init; } = false;
    public int MinItemLevel { get; init; } = 68;
    public bool ApplyEquipment { get; init; } = true;
    public bool ApplyJewels { get; init; } = true;
    public bool ApplyFlasks { get; init; } = false;
    public bool ApplyMagic { get; init; } = false;
    public bool ApplyRare { get; init; } = true;
    /// <summary>Number of rolls to compare and pick the highest tier-score (1 = off, 2..10).</summary>
    public int RerollCount { get; init; } = 1;
    /// <summary>Drop the bottom X% of tiers per mod family (0 = off, 1..85).</summary>
    public int CutBottomTiersPct { get; init; } = 0;

    [JsonIgnore]
    public bool IsActive => Enabled && (RerollCount > 1 || CutBottomTiersPct > 0) && (ApplyEquipment || ApplyJewels || ApplyFlasks) && (ApplyMagic || ApplyRare);

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && MinItemLevel == 68
        && ApplyEquipment
        && ApplyJewels
        && !ApplyFlasks
        && !ApplyMagic
        && ApplyRare
        && RerollCount == 1
        && CutBottomTiersPct == 0;
}

public sealed record SpecialModRule
{
    public bool Enabled { get; init; } = false;
    /// <summary>1 in N chance (e.g. 50 = 2%).</summary>
    public int ChanceOneIn { get; init; } = 100;
    public int MinItemLevel { get; init; } = 68;
    public bool AllowMagic { get; init; } = false;
    public bool AllowRare { get; init; } = true;
    /// <summary>Used by Fractured rule: 1 or 2 fractured affixes (within 3+3).</summary>
    public int Count { get; init; } = 1;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled && ChanceOneIn == 100 && MinItemLevel == 68 && !AllowMagic && AllowRare && Count == 1;
}

public sealed record SpecialModsConfig
{
    public SpecialModRule Fractured { get; init; } = new() { ChanceOneIn = 50, MinItemLevel = 60, AllowMagic = true, AllowRare = true, Count = 1 };
    public SpecialModRule Alva { get; init; } = new() { ChanceOneIn = 120, MinItemLevel = 68 };
    public SpecialModRule Veiled { get; init; } = new() { ChanceOneIn = 100, MinItemLevel = 68 };
    public SpecialModRule Delve { get; init; } = new() { ChanceOneIn = 120, MinItemLevel = 68 };

    [JsonIgnore]
    public bool AnyEnabled => Fractured.Enabled || Alva.Enabled || Veiled.Enabled || Delve.Enabled;

    [JsonIgnore]
    public bool IsDefault => !AnyEnabled;
}

public sealed record UniqueImplicitsConfig
{
    public bool Enabled { get; init; } = false;
    public int ChanceOne { get; init; } = 500;
    public int ChanceTwo { get; init; } = 25000;
    public int ChanceThree { get; init; } = 250000;
    /// <summary>"wild" | "thematic" | "sanity"</summary>
    public string Mode { get; init; } = "thematic";
    public bool RarityWeights { get; init; } = true;
    public bool AllowMagic { get; init; } = true;
    public bool AllowRare { get; init; } = true;
    public bool AllowUnique { get; init; } = true;
    public List<string> Blacklist { get; init; } = [.. DefaultBlacklist];

    public static readonly string[] DefaultBlacklist =
    [
        "class:UtilityFlask",
        "class:LifeFlask",
        "class:ManaFlask",
        "class:HybridFlask",
        "stat:local_unique_jewel_",
        "stat:unique_jewel_grants_notable_hash",
        "ForbiddenFlame",
        "ForbiddenFlesh",
    ];
}

public sealed record EmpoweredModConfig
{
    public bool Enabled { get; init; } = false;
    public int ChanceOneIn { get; init; } = 300;
    public int MinPct { get; init; } = 15;
    public int MaxPct { get; init; } = 75;
    public bool AllowMagic { get; init; } = true;
    public bool AllowRare { get; init; } = true;
    public bool AllowUnique { get; init; } = true;
}

public sealed record ExtraFracturedExperimentalConfig
{
    /// <summary>Strictly OFF by default: breaks vanilla 3+3 affix cap (7th mod on rare, 5th on jewel, 3rd on magic, +1 on unique).</summary>
    public bool Enabled { get; init; } = false;
    public int ChanceOneIn { get; init; } = 1000;
    public bool AllowMagic { get; init; } = true;
    public bool AllowRare { get; init; } = true;
    public bool AllowUnique { get; init; } = true;
    public bool InfluencedMods { get; init; } = true;
}

public sealed record ExcitingPresentationConfig
{
    public bool MarkSynthesised { get; init; } = true;
    public bool AnnounceChat { get; init; } = true;
}

public sealed record ExcitingScalingConfig
{
    public Dictionary<string, double> MonsterMultipliers { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Bonus chance multiplier per rare monster affix (e.g. 0.15 = +15% per affix).</summary>
    public double RareAffixBonusPct { get; init; } = 0.0;
    public double ChestMultiplier { get; init; } = 1.0;
    public double StrongboxMultiplier { get; init; } = 1.5;
    public double LeagueDropMultiplier { get; init; } = 1.25;
    /// <summary>Bonus Well-Rolled reroll power multiplier on bosses/strongboxes/league drops.</summary>
    public bool ScaleWellRolledWithDifficulty { get; init; } = true;

    [JsonIgnore]
    public bool IsDefault =>
        (MonsterMultipliers is null || MonsterMultipliers.Count == 0)
        && Math.Abs(RareAffixBonusPct) < 1e-6
        && Math.Abs(ChestMultiplier - 1.0) < 1e-6
        && Math.Abs(StrongboxMultiplier - 1.5) < 1e-6
        && Math.Abs(LeagueDropMultiplier - 1.25) < 1e-6
        && ScaleWellRolledWithDifficulty;
}

public sealed record AffixTierWindowConfig
{
    public const int MinAllowedItemLevel = 1;
    public const int MaxAllowedItemLevel = 100;
    public const int MinAllowedTier = 1;
    public const int MaxAllowedTier = 15;

    public bool Enabled { get; init; } = false;
    public int MinItemLevel { get; init; } = 80;
    public int MinTier { get; init; } = 1;
    public int MaxTier { get; init; } = 3;
    public bool ApplyToDrops { get; init; } = true;
    public bool ApplyToCrafting { get; init; } = true;
    public bool ApplyToGamble { get; init; } = true;

    [JsonIgnore]
    public bool IsActive => Enabled && (ApplyToDrops || ApplyToCrafting || ApplyToGamble);

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && MinItemLevel == 80
        && MinTier == 1
        && MaxTier == 3
        && ApplyToDrops
        && ApplyToCrafting
        && ApplyToGamble;

    public static AffixTierWindowConfig Normalize(AffixTierWindowConfig? cfg)
    {
        cfg ??= new AffixTierWindowConfig();
        int minTier = Math.Clamp(cfg.MinTier, MinAllowedTier, MaxAllowedTier);
        int maxTier = Math.Clamp(cfg.MaxTier, minTier, MaxAllowedTier);
        return new AffixTierWindowConfig
        {
            Enabled = cfg.Enabled,
            MinItemLevel = Math.Clamp(cfg.MinItemLevel, MinAllowedItemLevel, MaxAllowedItemLevel),
            MinTier = minTier,
            MaxTier = maxTier,
            ApplyToDrops = cfg.ApplyToDrops,
            ApplyToCrafting = cfg.ApplyToCrafting,
            ApplyToGamble = cfg.ApplyToGamble,
        };
    }
}

public sealed record PerfectRollsConfig
{
    public bool Enabled { get; init; }
    public int MinItemLevel { get; init; } = 1;
    public bool ApplyToCurrencyCrafting { get; init; } = true;
    public bool ApplyToGroundDrops { get; init; } = true;
    public bool ApplyToCraftingBench { get; init; } = true;
    public bool ApplyToGamble { get; init; } = true;
    public bool PerfectExplicitMods { get; init; } = true;
    public bool PerfectImplicitMods { get; init; } = true;
    public bool PerfectUniqueRolls { get; init; }
    public bool MaxBaseDefencePercentile { get; init; }

    [JsonIgnore]
    public bool IsActive => Enabled && (ApplyToCraftingBench && PerfectExplicitMods
        || (ApplyToCurrencyCrafting || ApplyToGroundDrops || ApplyToGamble)
        && (PerfectExplicitMods || PerfectImplicitMods || PerfectUniqueRolls || MaxBaseDefencePercentile));

    public static PerfectRollsConfig Normalize(PerfectRollsConfig? cfg) =>
        cfg is null ? new() : cfg with { MinItemLevel = Math.Clamp(cfg.MinItemLevel, 1, 100) };
}

public sealed record ExcitingBalanceConfig
{
    public WellRolledConfig WellRolled { get; init; } = new();
    public AffixTierWindowConfig AffixTierWindow { get; init; } = new();
    public PerfectRollsConfig PerfectRolls { get; init; } = new();
    public SpecialModsConfig SpecialMods { get; init; } = new();
    public UniqueImplicitsConfig Implicits { get; init; } = new();
    public EmpoweredModConfig Empowered { get; init; } = new();
    public ExtraFracturedExperimentalConfig ExtraFractured { get; init; } = new();
    public ExcitingPresentationConfig Presentation { get; init; } = new();
    public ExcitingScalingConfig Scaling { get; init; } = new();

    [JsonIgnore]
    public bool AnyActive => HasItemEffects || AffixTierWindow.IsActive || PerfectRolls.IsActive;

    [JsonIgnore]
    internal bool HasItemEffects =>
        WellRolled.IsActive
        || SpecialMods.AnyEnabled
        || Implicits.Enabled
        || Empowered.Enabled
        || ExtraFractured.Enabled;

    [JsonIgnore]
    public bool IsEmpty => !AnyActive && Scaling.IsDefault;
}
