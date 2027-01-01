using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record FatedItemRule
{
    public const double DefaultWeight = 100.0;
    public const double MinWeight = 0.0;
    public const double MaxWeight = 10_000.0;
    public const int MinGoldPrice = 0;
    public const int MaxGoldPrice = 50_000_000;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double Weight { get; init; } = DefaultWeight;

    public int? GoldPrice { get; init; }

    public static FatedItemRule Normalize(FatedItemRule? rule)
    {
        if (rule is null) return new FatedItemRule();
        double weight = double.IsFinite(rule.Weight)
            ? Math.Round(Math.Clamp(rule.Weight, MinWeight, MaxWeight), 4)
            : DefaultWeight;
        int? price = rule.GoldPrice.HasValue
            ? Math.Clamp(rule.GoldPrice.Value, MinGoldPrice, MaxGoldPrice)
            : null;
        return new FatedItemRule
        {
            Weight = weight,
            GoldPrice = price,
        };
    }
}

public sealed record CadiroFatedConfig
{
    public const double MinChancePct = 0.0;
    public const double MaxChancePct = 100.0;
    public const int MinOffersPerSpawn = 1;
    public const int MaxOffersPerSpawn = 3;
    public const int MinGoldChests = 1;
    public const int MaxGoldChests = 4;
    public const double MinGoldChestDropMultiplier = 0.1;
    public const double MaxGoldChestDropMultiplier = 20.0;
    public const double MinPriceMultiplier = 0.05;
    public const double MaxPriceMultiplier = 20.0;
    public const double MinWeight = 0.0;
    public const double MaxWeight = 10_000.0;
    public const int MinGoldPrice = 0;
    public const int MaxGoldPrice = 50_000_000;

    public static readonly string[] ValidTiers = ["T0", "T1", "T2", "T3", "T4", "T5"];

    public static readonly IReadOnlyDictionary<string, double> DefaultTierWeights =
        new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["T0"] = 1.5,
            ["T1"] = 6.0,
            ["T2"] = 18.0,
            ["T3"] = 32.0,
            ["T4"] = 28.0,
            ["T5"] = 14.5,
        };

    public static readonly IReadOnlyDictionary<string, int> DefaultTierGoldPrices =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["T0"] = 250_000,
            ["T1"] = 85_000,
            ["T2"] = 30_000,
            ["T3"] = 12_000,
            ["T4"] = 5_000,
            ["T5"] = 2_500,
        };

    public static readonly CadiroFatedConfig Default = new();

    public static Dictionary<string, double> CreateDefaultTierWeights()
    {
        var map = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (string tier in ValidTiers)
            map[tier] = DefaultTierWeights[tier];
        return map;
    }

    public static Dictionary<string, int> CreateDefaultTierGoldPrices()
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string tier in ValidTiers)
            map[tier] = DefaultTierGoldPrices[tier];
        return map;
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool CadiroEnabled { get; init; } = false;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool AllowSecondCadiroInMirage { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double MapSpawnChancePct { get; init; } = 25.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int OffersPerSpawn { get; init; } = 1;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool SpawnGuards { get; init; } = true;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool PerandusGoldChestsEnabled { get; init; } = false;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int GoldChestsMin { get; init; } = 1;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int GoldChestsMax { get; init; } = 3;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double GoldChestDropMultiplier { get; init; } = 1.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double PriceMultiplier { get; init; } = 1.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double CategoryWeightFated { get; init; } = 35.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double CategoryWeightRegularUnique { get; init; } = 45.0;

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double CategoryWeightCurrency { get; init; } = 20.0;

    public Dictionary<string, double> TierWeights { get; init; } = CreateDefaultTierWeights();

    public Dictionary<string, int> TierGoldPrices { get; init; } = CreateDefaultTierGoldPrices();

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public bool FatedUniquesEnabled { get; init; } = false;

    public Dictionary<string, FatedItemRule> FatedItemOverrides { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>True only when Cadiro is enabled and can affect gameplay in maps.</summary>
    [JsonIgnore]
    public bool HasGameplayEffect => CadiroEnabled;

    /// <summary>True when either independent toggle is turned on.</summary>
    [JsonIgnore]
    public bool AnyToggleEnabled => CadiroEnabled || FatedUniquesEnabled;

    [JsonIgnore]
    public bool IsDefault =>
        !CadiroEnabled
        && !AllowSecondCadiroInMirage
        && !FatedUniquesEnabled
        && Math.Abs(MapSpawnChancePct - 25.0) < 1e-6
        && OffersPerSpawn == 1
        && SpawnGuards
        && !PerandusGoldChestsEnabled
        && GoldChestsMin == 1
        && GoldChestsMax == 3
        && Math.Abs(GoldChestDropMultiplier - 1.0) < 1e-6
        && Math.Abs(PriceMultiplier - 1.0) < 1e-6
        && Math.Abs(CategoryWeightFated - 35.0) < 1e-6
        && Math.Abs(CategoryWeightRegularUnique - 45.0) < 1e-6
        && Math.Abs(CategoryWeightCurrency - 20.0) < 1e-6
        && HasDefaultTierMaps()
        && (FatedItemOverrides is null || FatedItemOverrides.Count == 0);

    bool HasDefaultTierMaps()
    {
        if (TierWeights is not null)
        {
            foreach (string tier in ValidTiers)
            {
                double val = TierWeights.TryGetValue(tier, out double w) ? w : DefaultTierWeights[tier];
                if (Math.Abs(val - DefaultTierWeights[tier]) > 1e-6) return false;
            }
        }
        if (TierGoldPrices is not null)
        {
            foreach (string tier in ValidTiers)
            {
                int val = TierGoldPrices.TryGetValue(tier, out int p) ? p : DefaultTierGoldPrices[tier];
                if (val != DefaultTierGoldPrices[tier]) return false;
            }
        }
        return true;
    }

    public double GetTierWeight(string tier)
    {
        if (TierWeights is not null && TierWeights.TryGetValue(tier, out double w) && double.IsFinite(w))
            return Math.Clamp(w, MinWeight, MaxWeight);
        return DefaultTierWeights.TryGetValue(tier, out double def) ? def : 0.0;
    }

    public int GetTierGoldPrice(string tier)
    {
        if (TierGoldPrices is not null && TierGoldPrices.TryGetValue(tier, out int p))
            return Math.Clamp(p, MinGoldPrice, MaxGoldPrice);
        return DefaultTierGoldPrices.TryGetValue(tier, out int def) ? def : 2_500;
    }

    public static CadiroFatedConfig Normalize(CadiroFatedConfig? cfg)
    {
        if (cfg is null) return new CadiroFatedConfig();

        double spawnChance = double.IsFinite(cfg.MapSpawnChancePct)
            ? Math.Round(Math.Clamp(cfg.MapSpawnChancePct, MinChancePct, MaxChancePct), 4)
            : 25.0;
        int offers = Math.Clamp(cfg.OffersPerSpawn, MinOffersPerSpawn, MaxOffersPerSpawn);
        int chestsMin = Math.Clamp(cfg.GoldChestsMin, MinGoldChests, MaxGoldChests);
        int chestsMax = Math.Clamp(cfg.GoldChestsMax, MinGoldChests, MaxGoldChests);
        if (chestsMax < chestsMin)
            (chestsMin, chestsMax) = (chestsMax, chestsMin);

        double chestMult = double.IsFinite(cfg.GoldChestDropMultiplier)
            ? Math.Round(Math.Clamp(cfg.GoldChestDropMultiplier, MinGoldChestDropMultiplier, MaxGoldChestDropMultiplier), 4)
            : 1.0;
        double priceMult = double.IsFinite(cfg.PriceMultiplier)
            ? Math.Round(Math.Clamp(cfg.PriceMultiplier, MinPriceMultiplier, MaxPriceMultiplier), 4)
            : 1.0;

        double wFated = double.IsFinite(cfg.CategoryWeightFated)
            ? Math.Round(Math.Clamp(cfg.CategoryWeightFated, MinWeight, MaxWeight), 4)
            : 35.0;
        double wRegular = double.IsFinite(cfg.CategoryWeightRegularUnique)
            ? Math.Round(Math.Clamp(cfg.CategoryWeightRegularUnique, MinWeight, MaxWeight), 4)
            : 45.0;
        double wCurrency = double.IsFinite(cfg.CategoryWeightCurrency)
            ? Math.Round(Math.Clamp(cfg.CategoryWeightCurrency, MinWeight, MaxWeight), 4)
            : 20.0;

        var tierWeights = CreateDefaultTierWeights();
        if (cfg.TierWeights is not null)
        {
            foreach (var (rawKey, rawVal) in cfg.TierWeights)
            {
                if (string.IsNullOrWhiteSpace(rawKey)) continue;
                string key = rawKey.Trim().ToUpperInvariant();
                if (!tierWeights.ContainsKey(key)) continue;
                if (double.IsFinite(rawVal))
                    tierWeights[key] = Math.Round(Math.Clamp(rawVal, MinWeight, MaxWeight), 4);
            }
        }

        var tierPrices = CreateDefaultTierGoldPrices();
        if (cfg.TierGoldPrices is not null)
        {
            foreach (var (rawKey, rawVal) in cfg.TierGoldPrices)
            {
                if (string.IsNullOrWhiteSpace(rawKey)) continue;
                string key = rawKey.Trim().ToUpperInvariant();
                if (!tierPrices.ContainsKey(key)) continue;
                tierPrices[key] = Math.Clamp(rawVal, MinGoldPrice, MaxGoldPrice);
            }
        }

        var fatedOverrides = new Dictionary<string, FatedItemRule>(StringComparer.OrdinalIgnoreCase);
        if (cfg.FatedItemOverrides is not null)
        {
            foreach (var (rawKey, rawRule) in cfg.FatedItemOverrides)
            {
                if (string.IsNullOrWhiteSpace(rawKey) || rawRule is null) continue;
                string key = rawKey.Trim();
                var cleaned = FatedItemRule.Normalize(rawRule);
                if (Math.Abs(cleaned.Weight - FatedItemRule.DefaultWeight) < 1e-6 && cleaned.GoldPrice is null)
                    continue;
                fatedOverrides[key] = cleaned;
            }
        }

        return new CadiroFatedConfig
        {
            CadiroEnabled = cfg.CadiroEnabled,
            AllowSecondCadiroInMirage = cfg.AllowSecondCadiroInMirage,
            MapSpawnChancePct = spawnChance,
            OffersPerSpawn = offers,
            SpawnGuards = cfg.SpawnGuards,
            PerandusGoldChestsEnabled = cfg.PerandusGoldChestsEnabled,
            GoldChestsMin = chestsMin,
            GoldChestsMax = chestsMax,
            GoldChestDropMultiplier = chestMult,
            PriceMultiplier = priceMult,
            CategoryWeightFated = wFated,
            CategoryWeightRegularUnique = wRegular,
            CategoryWeightCurrency = wCurrency,
            TierWeights = tierWeights,
            TierGoldPrices = tierPrices,
            FatedUniquesEnabled = cfg.FatedUniquesEnabled,
            FatedItemOverrides = fatedOverrides,
        };
    }

    internal readonly record struct OfferWeights(double Fated, double Regular, double Currency)
    {
        internal (double FatedPct, double RegularUniquePct, double CurrencyPct) Percent()
        {
            double total = Fated + Regular + Currency;
            return total <= 0 ? default :
                (Math.Round(Fated / total * 100, 2), Math.Round(Regular / total * 100, 2),
                 Math.Round(Currency / total * 100, 2));
        }
    }

    public static (double FatedPct, double RegularUniquePct, double CurrencyPct) ComputeCategoryChances(
        CadiroFatedConfig cfg, bool hasActiveFated, bool hasActiveRegular, bool hasActiveCurrency) =>
        Weights(cfg, hasActiveFated, hasActiveRegular, hasActiveCurrency).Percent();

    internal static OfferWeights Weights(CadiroFatedConfig cfg, bool hasActiveFated, bool hasActiveRegular,
        bool hasActiveCurrency)
    {
        if (!cfg.CadiroEnabled || cfg.MapSpawnChancePct <= 0) return default;
        double wf = (cfg.FatedUniquesEnabled && hasActiveFated && double.IsFinite(cfg.CategoryWeightFated))
            ? Math.Max(0.0, cfg.CategoryWeightFated)
            : 0.0;
        double wr = (hasActiveRegular && double.IsFinite(cfg.CategoryWeightRegularUnique))
            ? Math.Max(0.0, cfg.CategoryWeightRegularUnique)
            : 0.0;
        double wc = (hasActiveCurrency && double.IsFinite(cfg.CategoryWeightCurrency))
            ? Math.Max(0.0, cfg.CategoryWeightCurrency)
            : 0.0;

        return new(wf, wr, wc);
    }

    public static Dictionary<string, double> ComputeTierChances(
        CadiroFatedConfig cfg,
        IReadOnlyDictionary<string, int>? poolCounts = null)
    {
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        double total = 0.0;
        foreach (string tier in ValidTiers)
        {
            int count = poolCounts is null ? 1 : poolCounts.GetValueOrDefault(tier, 0);
            double w = count > 0 ? cfg.GetTierWeight(tier) : 0.0;
            result[tier] = w;
            total += w;
        }
        foreach (string tier in ValidTiers)
            result[tier] = total > 0.0 ? Math.Round(result[tier] / total * 100.0, 2) : 0.0;
        return result;
    }

    public long ApplyPriceMultiplier(int baseGoldPrice)
    {
        double mult = double.IsFinite(PriceMultiplier) ? Math.Clamp(PriceMultiplier, MinPriceMultiplier, MaxPriceMultiplier) : 1.0;
        long raw = (long)Math.Round(Math.Max(0, baseGoldPrice) * mult, MidpointRounding.AwayFromZero);
        return Math.Clamp(raw, MinGoldPrice, MaxGoldPrice);
    }
}
