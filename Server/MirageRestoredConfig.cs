using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record MirageRestoredConfig
{
    public const double DefaultBaseChancePct = 12.0;
    public const double MinChancePct = 0.0;
    public const double MaxChancePct = 100.0;

    public const int DefaultMinAreaLevel = 68;
    public const int MinAreaLevelLimit = 1;
    public const int MaxAreaLevelLimit = 100;

    public const int DefaultWishChoicesCount = 3;
    public const int MinWishChoicesCount = 1;
    public const int MaxWishChoicesCount = 5;

    public const int DefaultAstralChainCount = 2;
    public const int MinAstralChainCount = 1;
    public const int MaxAstralChainCount = 3;

    public const double DefaultRewardMultiplier = 1.0;
    public const double MinRewardMultiplier = 0.1;
    public const double MaxRewardMultiplier = 10.0;

    public const double DefaultBlackBaryaDropChancePct = 15.0;

    public const double DefaultDropMultiplier = 1.0;
    public const double MinDropMultiplier = 0.0;
    public const double MaxDropMultiplier = 10.0;

    public const int DefaultMinGemLevelForWishCoin = 1;
    public const int MinGemLevelLimit = 1;
    public const int MaxGemLevelLimit = 20;

    public const int DefaultZarokhAnomaliesCount = 8;
    public const int MinZarokhAnomaliesCount = 0;
    public const int MaxZarokhAnomaliesCount = 30;

    public const double DefaultZarokhCacheChancePct = 50.0;

    public const double DefaultAfarudUniqueDropMultiplier = 1.0;

    public const bool DefaultEnableExtendedWishes = true;
    public const double DefaultSigilWeightBonusPct = 50.0;
    public const double MinSigilWeightBonusPct = 0.0;
    public const double MaxSigilWeightBonusPct = 300.0;
    public const bool DefaultEnableSpecialEncounters = true;
    public const double DefaultRidanBossChancePct = 100.0;

    public static readonly MirageRestoredConfig Default = new();

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool Enabled { get; init; } = false;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double BaseChancePct { get; init; } = DefaultBaseChancePct;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int MinAreaLevel { get; init; } = DefaultMinAreaLevel;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool GuaranteeOnMaps { get; init; } = false;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int WishChoicesCount { get; init; } = DefaultWishChoicesCount;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool EnableFaridunDaemon { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int AstralChainCount { get; init; } = DefaultAstralChainCount;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double RewardMultiplier { get; init; } = DefaultRewardMultiplier;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool ApplyFaridunLeagueVariants { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double BlackBaryaDropChancePct { get; init; } = DefaultBlackBaryaDropChancePct;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double WishCoinsDropMultiplier { get; init; } = DefaultDropMultiplier;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double DjinnVaalOrbDropMultiplier { get; init; } = DefaultDropMultiplier;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double HarvestSeedDropMultiplier { get; init; } = DefaultDropMultiplier;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double AstrolabeDropMultiplier { get; init; } = DefaultDropMultiplier;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool EnableWishCoins { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int MinGemLevelForWishCoin { get; init; } = DefaultMinGemLevelForWishCoin;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int ZarokhAnomaliesCount { get; init; } = DefaultZarokhAnomaliesCount;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double ZarokhCacheChancePct { get; init; } = DefaultZarokhCacheChancePct;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double AfarudUniqueDropMultiplier { get; init; } = DefaultAfarudUniqueDropMultiplier;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool EnableExtendedWishes { get; init; } = DefaultEnableExtendedWishes;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double SigilWeightBonusPct { get; init; } = DefaultSigilWeightBonusPct;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool EnableSpecialEncounters { get; init; } = DefaultEnableSpecialEncounters;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool AllowEncounterOnlyJewels { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double RidanBossChancePct { get; init; } = DefaultRidanBossChancePct;

    [JsonIgnore]
    public bool HasGameplayEffect => Enabled;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && Math.Abs(BaseChancePct - DefaultBaseChancePct) < 1e-6
        && MinAreaLevel == DefaultMinAreaLevel
        && !GuaranteeOnMaps
        && WishChoicesCount == DefaultWishChoicesCount
        && EnableFaridunDaemon
        && AstralChainCount == DefaultAstralChainCount
        && Math.Abs(RewardMultiplier - DefaultRewardMultiplier) < 1e-6
        && ApplyFaridunLeagueVariants
        && Math.Abs(BlackBaryaDropChancePct - DefaultBlackBaryaDropChancePct) < 1e-6
        && Math.Abs(WishCoinsDropMultiplier - DefaultDropMultiplier) < 1e-6
        && Math.Abs(DjinnVaalOrbDropMultiplier - DefaultDropMultiplier) < 1e-6
        && Math.Abs(HarvestSeedDropMultiplier - DefaultDropMultiplier) < 1e-6
        && Math.Abs(AstrolabeDropMultiplier - DefaultDropMultiplier) < 1e-6
        && EnableWishCoins
        && MinGemLevelForWishCoin == DefaultMinGemLevelForWishCoin
        && ZarokhAnomaliesCount == DefaultZarokhAnomaliesCount
        && Math.Abs(ZarokhCacheChancePct - DefaultZarokhCacheChancePct) < 1e-6
        && Math.Abs(AfarudUniqueDropMultiplier - DefaultAfarudUniqueDropMultiplier) < 1e-6
        && EnableExtendedWishes == DefaultEnableExtendedWishes
        && Math.Abs(SigilWeightBonusPct - DefaultSigilWeightBonusPct) < 1e-6
        && !AllowEncounterOnlyJewels
        && EnableSpecialEncounters == DefaultEnableSpecialEncounters
        && Math.Abs(RidanBossChancePct - DefaultRidanBossChancePct) < 1e-6;

    static double CleanDouble(double value, double fallback, double min, double max) =>
        double.IsFinite(value)
            ? Math.Round(Math.Clamp(value, min, max), 4)
            : fallback;

    public static MirageRestoredConfig Normalize(MirageRestoredConfig? cfg)
    {
        if (cfg is null) return new MirageRestoredConfig();
        return new MirageRestoredConfig
        {
            Enabled = cfg.Enabled,
            BaseChancePct = CleanDouble(cfg.BaseChancePct, DefaultBaseChancePct, MinChancePct, MaxChancePct),
            MinAreaLevel = Math.Clamp(cfg.MinAreaLevel, MinAreaLevelLimit, MaxAreaLevelLimit),
            GuaranteeOnMaps = cfg.GuaranteeOnMaps,
            WishChoicesCount = Math.Clamp(cfg.WishChoicesCount, MinWishChoicesCount, MaxWishChoicesCount),
            EnableFaridunDaemon = cfg.EnableFaridunDaemon,
            AstralChainCount = Math.Clamp(cfg.AstralChainCount, MinAstralChainCount, MaxAstralChainCount),
            RewardMultiplier = CleanDouble(cfg.RewardMultiplier, DefaultRewardMultiplier, MinRewardMultiplier, MaxRewardMultiplier),
            ApplyFaridunLeagueVariants = cfg.ApplyFaridunLeagueVariants,
            BlackBaryaDropChancePct = CleanDouble(cfg.BlackBaryaDropChancePct, DefaultBlackBaryaDropChancePct, MinChancePct, MaxChancePct),
            WishCoinsDropMultiplier = CleanDouble(cfg.WishCoinsDropMultiplier, DefaultDropMultiplier, MinDropMultiplier, MaxDropMultiplier),
            DjinnVaalOrbDropMultiplier = CleanDouble(cfg.DjinnVaalOrbDropMultiplier, DefaultDropMultiplier, MinDropMultiplier, MaxDropMultiplier),
            HarvestSeedDropMultiplier = CleanDouble(cfg.HarvestSeedDropMultiplier, DefaultDropMultiplier, MinDropMultiplier, MaxDropMultiplier),
            AstrolabeDropMultiplier = CleanDouble(cfg.AstrolabeDropMultiplier, DefaultDropMultiplier, MinDropMultiplier, MaxDropMultiplier),
            EnableWishCoins = cfg.EnableWishCoins,
            MinGemLevelForWishCoin = Math.Clamp(cfg.MinGemLevelForWishCoin, MinGemLevelLimit, MaxGemLevelLimit),
            ZarokhAnomaliesCount = Math.Clamp(cfg.ZarokhAnomaliesCount, MinZarokhAnomaliesCount, MaxZarokhAnomaliesCount),
            ZarokhCacheChancePct = CleanDouble(cfg.ZarokhCacheChancePct, DefaultZarokhCacheChancePct, MinChancePct, MaxChancePct),
            AfarudUniqueDropMultiplier = CleanDouble(cfg.AfarudUniqueDropMultiplier, DefaultAfarudUniqueDropMultiplier, MinDropMultiplier, MaxDropMultiplier),
            EnableExtendedWishes = cfg.EnableExtendedWishes,
            SigilWeightBonusPct = CleanDouble(cfg.SigilWeightBonusPct, DefaultSigilWeightBonusPct, MinSigilWeightBonusPct, MaxSigilWeightBonusPct),
            EnableSpecialEncounters = cfg.EnableSpecialEncounters,
            AllowEncounterOnlyJewels = cfg.AllowEncounterOnlyJewels,
            RidanBossChancePct = CleanDouble(cfg.RidanBossChancePct, DefaultRidanBossChancePct, MinChancePct, MaxChancePct),
        };
    }
}
