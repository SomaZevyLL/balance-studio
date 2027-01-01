using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record MonsterCategoryProfile
{
    public double HpPct { get; init; } = 100.0;
    public double DamagePct { get; init; } = 100.0;
    public int AttackCastSpeedPct { get; init; } = 0;
    public int MoveSpeedPct { get; init; } = 0;
    public int AllEleResPct { get; init; } = 0;
    public int ChaosResPct { get; init; } = 0;
    public int CritChancePct { get; init; } = 0;
    public int CritMultiPct { get; init; } = 0;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(HpPct - 100.0) < 1e-6
        && Math.Abs(DamagePct - 100.0) < 1e-6
        && AttackCastSpeedPct == 0
        && MoveSpeedPct == 0
        && AllEleResPct == 0
        && ChaosResPct == 0
        && CritChancePct == 0
        && CritMultiPct == 0;
}

public sealed record MonsterDensityConfig
{
    // Maps only (InstanceEvents.AreaStats when request.Map is not null)
    public int MapMagicExtraMods { get; init; } = 0;
    public int MapRareExtraMods { get; init; } = 0;
    public int MapPackSizePlusPct { get; init; } = 0;
    public int MapExtraNormalPacks { get; init; } = 0;
    public int MapExtraMagicPacks { get; init; } = 0;
    public int MapExtraRarePacks { get; init; } = 0;

    // Global / Acts (SystemSettingsCoordinator)
    public double PackDensityMultiplier { get; init; } = 1.0;
    public double PackSizeMultiplier { get; init; } = 1.0;
    public double? CampaignMagicPackChancePct { get; init; }
    public double? CampaignRarePackChancePct { get; init; }
    public double? MapMagicPackChancePct { get; init; }
    public double? MapRarePackChancePct { get; init; }

    [JsonIgnore]
    public bool IsDefault =>
        MapMagicExtraMods == 0
        && MapRareExtraMods == 0
        && MapPackSizePlusPct == 0
        && MapExtraNormalPacks == 0
        && MapExtraMagicPacks == 0
        && MapExtraRarePacks == 0
        && Math.Abs(PackDensityMultiplier - 1.0) < 1e-6
        && Math.Abs(PackSizeMultiplier - 1.0) < 1e-6
        && CampaignMagicPackChancePct is null
        && CampaignRarePackChancePct is null
        && MapMagicPackChancePct is null
        && MapRarePackChancePct is null;
}

/// <summary>
/// Player-side difficulty penalties (formerly under Private League; synced with C character sheet).
/// </summary>
public sealed record PlayerPenaltyConfig
{
    public int AllEleResPenaltyPct { get; init; } = 0;
    public int ChaosResPenaltyPct { get; init; } = 0;
    public int DamageTakenPlusPct { get; init; } = 0;
    public int RecoveryRateMinusPct { get; init; } = 0;

    [JsonIgnore]
    public bool IsDefault =>
        AllEleResPenaltyPct == 0
        && ChaosResPenaltyPct == 0
        && DamageTakenPlusPct == 0
        && RecoveryRateMinusPct == 0;
}

/// <summary>
/// Ordered area-level range rule (1..100). On overlapping ranges, the first active (non-default)
/// matching rule from top to bottom applies.
/// </summary>
public sealed record AreaLevelDifficultyRule
{
    public string Id { get; init; } = "";
    public string Label { get; init; } = "";
    public int MinLevel { get; init; } = 1;
    public int MaxLevel { get; init; } = 100;
    public double HpPct { get; init; } = 100.0;
    public double DamagePct { get; init; } = 100.0;
    public int SpeedPct { get; init; } = 0;
    public int AllEleResPct { get; init; } = 0;
    public int ChaosResPct { get; init; } = 0;
    public int CritChancePct { get; init; } = 0;
    public int CritMultiPct { get; init; } = 0;

    public bool Matches(int areaLevel) => areaLevel >= MinLevel && areaLevel <= MaxLevel;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(HpPct - 100.0) < 1e-6
        && Math.Abs(DamagePct - 100.0) < 1e-6
        && SpeedPct == 0
        && AllEleResPct == 0
        && ChaosResPct == 0
        && CritChancePct == 0
        && CritMultiPct == 0;
}

/// <summary>
/// Targeted override for a specific logical boss (including all phases of multi-phase encounters).
/// Mode "multiply" stacks with global + category; "replace_category" replaces the category profile
/// while keeping global, area-level, and league multipliers.
/// </summary>
public sealed record BossDifficultyOverride
{
    public const string ModeMultiply = "multiply";
    public const string ModeReplaceCategory = "replace_category";

    public string Mode { get; init; } = ModeMultiply;
    public double HpPct { get; init; } = 100.0;
    public double DamagePct { get; init; } = 100.0;
    public int AttackCastSpeedPct { get; init; } = 0;
    public int MoveSpeedPct { get; init; } = 0;
    public int AllEleResPct { get; init; } = 0;
    public int ChaosResPct { get; init; } = 0;
    public int CritChancePct { get; init; } = 0;
    public int CritMultiPct { get; init; } = 0;
    public int PhysAsExtraFirePct { get; init; } = 0;
    public int PhysAsExtraColdPct { get; init; } = 0;
    public int PhysAsExtraLightningPct { get; init; } = 0;
    public int PhysAsExtraChaosPct { get; init; } = 0;

    [JsonIgnore]
    public bool IsReplaceCategory =>
        string.Equals(Mode, ModeReplaceCategory, StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsDefault =>
        !IsReplaceCategory
        && Math.Abs(HpPct - 100.0) < 1e-6
        && Math.Abs(DamagePct - 100.0) < 1e-6
        && AttackCastSpeedPct == 0
        && MoveSpeedPct == 0
        && AllEleResPct == 0
        && ChaosResPct == 0
        && CritChancePct == 0
        && CritMultiPct == 0
        && PhysAsExtraFirePct == 0
        && PhysAsExtraColdPct == 0
        && PhysAsExtraLightningPct == 0
        && PhysAsExtraChaosPct == 0;
}

/// <summary>
/// Difficulty override for monsters belonging to a specific confirmed league mechanic.
/// </summary>
public sealed record LeagueMechanicDifficultyProfile
{
    public double HpPct { get; init; } = 100.0;
    public double DamagePct { get; init; } = 100.0;
    public int SpeedPct { get; init; } = 0;
    public int AllEleResPct { get; init; } = 0;
    public int ChaosResPct { get; init; } = 0;
    public int CritChancePct { get; init; } = 0;
    public int CritMultiPct { get; init; } = 0;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(HpPct - 100.0) < 1e-6
        && Math.Abs(DamagePct - 100.0) < 1e-6
        && SpeedPct == 0
        && AllEleResPct == 0
        && ChaosResPct == 0
        && CritChancePct == 0
        && CritMultiPct == 0;
}

/// <summary>
/// Legacy Private League config kept strictly for backwards-compatible deserialization and automatic
/// one-time migration into the unified MonsterDifficultyConfig without double-counting.
/// </summary>
public sealed record PrivateLeagueConfig
{
    public bool Enabled { get; init; } = false;
    public int MonsterHpPlusPct { get; init; } = 0;
    public int MonsterDamagePlusPct { get; init; } = 0;
    public int MonsterSpeedPlusPct { get; init; } = 0;
    public int PhysAsExtraFirePct { get; init; } = 0;
    public int PhysAsExtraColdPct { get; init; } = 0;
    public int PhysAsExtraLightningPct { get; init; } = 0;
    public int PhysAsExtraChaosPct { get; init; } = 0;
    public int MonsterCritChancePct { get; init; } = 0;
    public int MonsterCritMultiPct { get; init; } = 0;
    public int MapExtraProjectiles { get; init; } = 0;
    public int PlayerAllEleResPenaltyPct { get; init; } = 0;
    public int PlayerChaosResPenaltyPct { get; init; } = 0;
    public int PlayerDamageTakenPlusPct { get; init; } = 0;
    public int PlayerRecoveryRateMinusPct { get; init; } = 0;
    public bool ShowInMapOverlay { get; init; } = true;

    [JsonIgnore]
    public bool HasAnyEffect =>
        MonsterHpPlusPct != 0
        || MonsterDamagePlusPct != 0
        || MonsterSpeedPlusPct != 0
        || PhysAsExtraFirePct != 0
        || PhysAsExtraColdPct != 0
        || PhysAsExtraLightningPct != 0
        || PhysAsExtraChaosPct != 0
        || MonsterCritChancePct != 0
        || MonsterCritMultiPct != 0
        || MapExtraProjectiles != 0
        || PlayerAllEleResPenaltyPct != 0
        || PlayerChaosResPenaltyPct != 0
        || PlayerDamageTakenPlusPct != 0
        || PlayerRecoveryRateMinusPct != 0;

    [JsonIgnore]
    public bool AnyActive => Enabled && HasAnyEffect;
}

public sealed record MonsterDifficultyConfig
{
    public static readonly string[] CategoryKeys =
    [
        "normal",
        "magic",
        "rare",
        "map_boss",
        "pinnacle_boss",
        "uber_boss",
        "league_boss",
    ];

    public bool Enabled { get; init; } = false;

    // Unified global monster multipliers & combat modifiers
    public double GlobalHpMultiplier { get; init; } = 1.0;
    public bool LimitHp { get; init; }
    public int MaxMonsterHp { get; init; } = 1_500_000_000;
    // Zero leaves the ordinary attack/cast model uncapped.
    public double MaxDpsMultiplier { get; init; }
    public double GlobalDamageMultiplier { get; init; } = 1.0;
    public int GlobalSpeedPct { get; init; } = 0;
    public int GlobalCritChancePct { get; init; } = 0;
    public int GlobalCritMultiPct { get; init; } = 0;

    // Additional monster damage & projectiles (previously under Private League)
    public int PhysAsExtraFirePct { get; init; } = 0;
    public int PhysAsExtraColdPct { get; init; } = 0;
    public int PhysAsExtraLightningPct { get; init; } = 0;
    public int PhysAsExtraChaosPct { get; init; } = 0;
    public int MapExtraProjectiles { get; init; } = 0;

    // Player-side penalties + Tab map overlay toggle
    public PlayerPenaltyConfig PlayerPenalties { get; init; } = new();
    public bool ShowInMapOverlay { get; init; } = true;

    public Dictionary<string, MonsterCategoryProfile> Profiles { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public MonsterDensityConfig Density { get; init; } = new();

    // 3.1 Area level range rules (1..100, ordered)
    public List<AreaLevelDifficultyRule> AreaLevelRules { get; init; } = [];

    // 3.2 Targeted per-boss overrides (keyed by canonical BossKey or VarietyId)
    public Dictionary<string, BossDifficultyOverride> BossOverrides { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    // 3.3 Confirmed league mechanic overrides (keyed by DifficultyLeagueDetector key)
    public Dictionary<string, LeagueMechanicDifficultyProfile> LeagueMechanics { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    // Legacy Private League block — migrated into unified fields on load/save, then cleared to null
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PrivateLeagueConfig? PrivateLeague { get; init; }

    public MonsterCategoryProfile ProfileFor(string key) =>
        Profiles is not null && Profiles.TryGetValue(key, out var p) && p is not null ? p : new MonsterCategoryProfile();

    public AreaLevelDifficultyRule? AreaLevelRuleFor(int areaLevel)
    {
        if (AreaLevelRules is null || AreaLevelRules.Count == 0) return null;
        int lvl = Math.Clamp(areaLevel, 1, 100);
        for (int i = 0; i < AreaLevelRules.Count; i++)
        {
            var r = AreaLevelRules[i];
            if (r is not null && !r.IsDefault && r.Matches(lvl))
                return r;
        }
        return null;
    }

    [JsonIgnore]
    public bool HasNonDefaultProfiles =>
        Profiles is not null && Profiles.Values.Any(p => p is not null && !p.IsDefault);

    [JsonIgnore]
    public bool HasActiveAreaLevelRules =>
        AreaLevelRules is not null && AreaLevelRules.Any(r => r is not null && !r.IsDefault);

    [JsonIgnore]
    public bool HasActiveBossOverrides =>
        BossOverrides is not null && BossOverrides.Values.Any(b => b is not null && !b.IsDefault);

    [JsonIgnore]
    public bool HasActiveLeagueOverrides =>
        LeagueMechanics is not null && LeagueMechanics.Values.Any(l => l is not null && !l.IsDefault);

    [JsonIgnore]
    public bool HasExtraMonsterModifiers =>
        GlobalCritChancePct != 0
        || GlobalCritMultiPct != 0
        || PhysAsExtraFirePct != 0
        || PhysAsExtraColdPct != 0
        || PhysAsExtraLightningPct != 0
        || PhysAsExtraChaosPct != 0
        || MapExtraProjectiles != 0;

    [JsonIgnore]
    public bool HasAnyEffect =>
        Math.Abs(GlobalHpMultiplier - 1.0) > 1e-6
        || Math.Abs(GlobalDamageMultiplier - 1.0) > 1e-6
        || GlobalSpeedPct != 0
        || HasExtraMonsterModifiers
        || (PlayerPenalties is not null && !PlayerPenalties.IsDefault)
        || HasNonDefaultProfiles
        || (Density is not null && !Density.IsDefault)
        || HasActiveAreaLevelRules
        || HasActiveBossOverrides
        || HasActiveLeagueOverrides
        || (PrivateLeague?.AnyActive == true);

    [JsonIgnore]
    public bool AnyActive => Enabled && HasAnyEffect;
}

public sealed record CampaignProgressionConfig
{
    public bool Enabled { get; init; } = false;

    // Acts 1-10 rates
    public double ActsXpMultiplier { get; init; } = 1.0;
    public double ActsLootQuantityMultiplier { get; init; } = 1.0;
    public double ActsLootRarityMultiplier { get; init; } = 1.0;

    // Kitava resistance penalty compensation: "vanilla" | "half" | "none" | "custom"
    public string KitavaPenaltyMode { get; init; } = "vanilla";
    public int KitavaCustomCompensationPct { get; init; } = 0;

    // Death XP penalty overrides (null = vanilla)
    public double? DeathPenaltyActsPct { get; init; }
    public double? DeathPenaltyMapsPct { get; init; }

    // Campaign comfort (SystemSettingsCoordinator)
    public double CampaignChestDensityMultiplier { get; init; } = 1.0;
    public bool DisableCampaignDoors { get; init; } = false;
    public bool DisableDropLevelPenalty { get; init; } = false;
    public double? CampaignCardChancePct { get; init; }
    public double CampaignMapDropMultiplier { get; init; } = 1.0;

    // Convenience
    public bool AutoUnlockCampaignWaypoints { get; init; } = false;
    public bool QuestGemsAllClasses { get; init; }
    public int NewCharacterStartingLevel { get; init; } = 1;
    public int NewCharacterBonusRefundPoints { get; init; } = 0;

    // Bonus Character Passive Skill Points
    public int BonusPassivesPerQuest { get; init; } = 0;
    public int FlatBonusPassives { get; init; } = 0;
    public int FlatBonusRefundPoints { get; init; } = 0;

    // Bonus Atlas Skill Points
    public int FlatBonusAtlasPoints { get; init; } = 0;
    public int AtlasObjectiveBonusPct { get; init; } = 0;

    [JsonIgnore]
    public bool AnyActive =>
        Enabled && (
            Math.Abs(ActsXpMultiplier - 1.0) > 1e-6
            || Math.Abs(ActsLootQuantityMultiplier - 1.0) > 1e-6
            || Math.Abs(ActsLootRarityMultiplier - 1.0) > 1e-6
            || !string.Equals(KitavaPenaltyMode, "vanilla", StringComparison.OrdinalIgnoreCase)
            || DeathPenaltyActsPct is not null
            || DeathPenaltyMapsPct is not null
            || Math.Abs(CampaignChestDensityMultiplier - 1.0) > 1e-6
            || DisableCampaignDoors
            || DisableDropLevelPenalty
            || CampaignCardChancePct is not null
            || Math.Abs(CampaignMapDropMultiplier - 1.0) > 1e-6
            || AutoUnlockCampaignWaypoints
            || QuestGemsAllClasses
            || NewCharacterStartingLevel > 1
            || NewCharacterBonusRefundPoints > 0
            || BonusPassivesPerQuest > 0
            || FlatBonusPassives > 0
            || FlatBonusRefundPoints > 0
            || FlatBonusAtlasPoints > 0
            || AtlasObjectiveBonusPct > 0);
}

public sealed record ParagonConfig
{
    public bool Enabled { get; init; } = false;
    public int MaxLevel { get; init; } = 120;
    public long BaseXpFor101 { get; init; } = 50_000_000;
    public double XpGrowthFactor { get; init; } = 1.25;
    public int PassivePointsPerLevel { get; init; } = 1;
    public int FlatLifePerLevel { get; init; } = 0;
    public int AllAttributesPerLevel { get; init; } = 0;
    public int IiqPctPerLevel { get; init; } = 0;
    public bool AnnounceLevelUp { get; init; } = true;

    [JsonIgnore]
    public bool AnyActive => Enabled && MaxLevel > 100;

    public ulong XpRequiredForNextLevel(int currentParagonLevel)
    {
        // currentParagonLevel = 0 means going from 100 -> 101
        double raw = Math.Max(100_000.0, BaseXpFor101) * Math.Pow(Math.Clamp(XpGrowthFactor, 1.0, 3.0), Math.Max(0, currentParagonLevel));
        if (!double.IsFinite(raw) || raw >= ulong.MaxValue / 2.0) return ulong.MaxValue / 2;
        return (ulong)Math.Round(raw);
    }
}

public sealed record DifficultyCampaignConfig
{
    public MonsterDifficultyConfig Monsters { get; init; } = new();
    public CampaignProgressionConfig Campaign { get; init; } = new();
    public ParagonConfig Paragon { get; init; } = new();

    [JsonIgnore]
    public bool AnyActive => Monsters.AnyActive || Campaign.AnyActive || Paragon.AnyActive;
}
