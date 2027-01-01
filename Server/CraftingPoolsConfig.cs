using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record VaalEquipmentWeights
{
    public double NoChange { get; init; } = 25.0;
    public double WhiteSockets { get; init; } = 25.0;
    public double Implicit { get; init; } = 25.0;
    public double BrickRare { get; init; } = 25.0;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(NoChange - 25.0) < 1e-6
        && Math.Abs(WhiteSockets - 25.0) < 1e-6
        && Math.Abs(Implicit - 25.0) < 1e-6
        && Math.Abs(BrickRare - 25.0) < 1e-6;
}

public sealed record VaalJewelWeights
{
    public double NoChange { get; init; } = 25.0;
    public double Implicit { get; init; } = 25.0;
    public double BrickRare { get; init; } = 25.0;
    public double VaalUnique { get; init; } = 25.0;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(NoChange - 25.0) < 1e-6
        && Math.Abs(Implicit - 25.0) < 1e-6
        && Math.Abs(BrickRare - 25.0) < 1e-6
        && Math.Abs(VaalUnique - 25.0) < 1e-6;
}

public sealed record VaalGemWeights
{
    public double NoChange { get; init; } = 25.0;
    public double LevelChange { get; init; } = 25.0;
    public double QualityChange { get; init; } = 25.0;
    public double VaalGem { get; init; } = 25.0;
    public double LevelUpChancePct { get; init; } = 50.0;
    public double QualityUpChancePct { get; init; } = 50.0;
    public bool GuaranteeLevelPlusOne { get; init; } = false;
    public bool GuaranteeQuality23 { get; init; } = false;
    public bool GuaranteeVaalGem { get; init; } = false;

    [JsonIgnore]
    public bool HasAnyGuarantee =>
        GuaranteeLevelPlusOne || GuaranteeQuality23 || GuaranteeVaalGem;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(NoChange - 25.0) < 1e-6
        && Math.Abs(LevelChange - 25.0) < 1e-6
        && Math.Abs(QualityChange - 25.0) < 1e-6
        && Math.Abs(VaalGem - 25.0) < 1e-6
        && Math.Abs(LevelUpChancePct - 50.0) < 1e-6
        && Math.Abs(QualityUpChancePct - 50.0) < 1e-6
        && !GuaranteeLevelPlusOne
        && !GuaranteeQuality23
        && !GuaranteeVaalGem;
}

public sealed record DoubleCorruptWeights
{
    public double TwoImplicits { get; init; } = 25.0;
    public double AllWhiteSockets { get; init; } = 25.0;
    public double InfluencedRare { get; init; } = 25.0;
    public double Destroy { get; init; } = 25.0;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(TwoImplicits - 25.0) < 1e-6
        && Math.Abs(AllWhiteSockets - 25.0) < 1e-6
        && Math.Abs(InfluencedRare - 25.0) < 1e-6
        && Math.Abs(Destroy - 25.0) < 1e-6;
}

public sealed record PoolModOverride
{
    public string ModId { get; init; } = "";
    public int? Weight { get; init; }
    public List<UniqueStatRange> Ranges { get; init; } = [];

    [JsonIgnore]
    public bool IsEmpty => Weight is null && (Ranges is null || Ranges.Count == 0);
}

public sealed record InjectedModRule
{
    public string ModId { get; init; } = "";
    public List<string> TargetCategories { get; init; } = [];
    public int Weight { get; init; } = 500;
    public int MinItemLevel { get; init; } = 1;
    public List<UniqueStatRange> Ranges { get; init; } = [];
    public bool Enabled { get; init; } = true;
}

public sealed record VaalCorruptionConfig
{
    public bool Enabled { get; init; } = false;
    public bool ApplyToCorruptedDrops { get; init; } = false;
    public VaalEquipmentWeights Equipment { get; init; } = new();
    public VaalJewelWeights Jewels { get; init; } = new();
    public VaalGemWeights Gems { get; init; } = new();
    public DoubleCorruptWeights DoubleCorrupt { get; init; } = new();
    public List<PoolModOverride> PoolOverrides { get; init; } = [];
    public List<InjectedModRule> InjectedMods { get; init; } = [];

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && !ApplyToCorruptedDrops
        && (Equipment is null || Equipment.IsDefault)
        && (Jewels is null || Jewels.IsDefault)
        && (Gems is null || Gems.IsDefault)
        && (DoubleCorrupt is null || DoubleCorrupt.IsDefault)
        && (PoolOverrides is null || PoolOverrides.Count == 0)
        && (InjectedMods is null || InjectedMods.Count == 0);
}

public sealed record SynthesisSourceChances
{
    public double NormalMobPct { get; init; } = 0.05;
    public double MagicMobPct { get; init; } = 0.15;
    public double RareMobPct { get; init; } = 0.6;
    public double UniqueMobPct { get; init; } = 2.0;
    public double MapBossPct { get; init; } = 5.0;
    public double SynthesisBossPct { get; init; } = 100.0;
    public double ChestPct { get; init; } = 0.25;
    public double StrongboxPct { get; init; } = 1.5;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(NormalMobPct - 0.05) < 1e-6
        && Math.Abs(MagicMobPct - 0.15) < 1e-6
        && Math.Abs(RareMobPct - 0.6) < 1e-6
        && Math.Abs(UniqueMobPct - 2.0) < 1e-6
        && Math.Abs(MapBossPct - 5.0) < 1e-6
        && Math.Abs(SynthesisBossPct - 100.0) < 1e-6
        && Math.Abs(ChestPct - 0.25) < 1e-6
        && Math.Abs(StrongboxPct - 1.5) < 1e-6;
}

public sealed record SynthesisConfig
{
    public bool Enabled { get; init; } = false;
    public int MinAreaLevel { get; init; } = 68;
    public SynthesisSourceChances Sources { get; init; } = new();
    public bool AllowOnUniques { get; init; } = false;
    public double UniqueChancePct { get; init; } = 1.0;
    public double Weight1Implicit { get; init; } = 70.0;
    public double Weight2Implicits { get; init; } = 25.0;
    public double Weight3Implicits { get; init; } = 5.0;
    public bool KeepRegularAffixes { get; init; } = true;
    public bool AllowSynthRerollCommand { get; init; } = false;
    public string RerollCurrencyId { get; init; } = "Metadata/Items/Currency/CurrencyRerollRare";
    public int RerollCurrencyCost { get; init; } = 5;
    public List<PoolModOverride> PoolOverrides { get; init; } = [];
    public List<InjectedModRule> InjectedMods { get; init; } = [];

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && MinAreaLevel == 68
        && (Sources is null || Sources.IsDefault)
        && !AllowOnUniques
        && Math.Abs(UniqueChancePct - 1.0) < 1e-6
        && Math.Abs(Weight1Implicit - 70.0) < 1e-6
        && Math.Abs(Weight2Implicits - 25.0) < 1e-6
        && Math.Abs(Weight3Implicits - 5.0) < 1e-6
        && KeepRegularAffixes
        && !AllowSynthRerollCommand
        && string.Equals(RerollCurrencyId, "Metadata/Items/Currency/CurrencyRerollRare", StringComparison.OrdinalIgnoreCase)
        && RerollCurrencyCost == 5
        && (PoolOverrides is null || PoolOverrides.Count == 0)
        && (InjectedMods is null || InjectedMods.Count == 0);
}

public sealed record CraftTagWeight(string Tag, int Weight);

public sealed record CraftPoolRule
{
    public string ModId { get; init; } = "";
    public bool RemoveFromPool { get; init; } = false;
    public double WeightMultiplier { get; init; } = 1.0;
    public List<CraftTagWeight> ExtraTagWeights { get; init; } = [];
    public int? LevelOverride { get; init; }
    public int? DomainOverride { get; init; }
    public List<UniqueStatRange> Ranges { get; init; } = [];

    [JsonIgnore]
    public bool IsEmpty =>
        !RemoveFromPool
        && Math.Abs(WeightMultiplier - 1.0) < 1e-6
        && (ExtraTagWeights is null || ExtraTagWeights.Count == 0)
        && LevelOverride is null
        && DomainOverride is null
        && (Ranges is null || Ranges.Count == 0);
}

public sealed record CraftPoolsConfig
{
    public bool Enabled { get; init; } = false;
    public double InfluenceWeightMultiplier { get; init; } = 1.0;
    public double DelveWeightMultiplier { get; init; } = 1.0;
    public double HighTierWeightMultiplier { get; init; } = 1.0;
    public int HighTierMinLevel { get; init; } = 72;
    public List<CraftPoolRule> Rules { get; init; } = [];

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && Math.Abs(InfluenceWeightMultiplier - 1.0) < 1e-6
        && Math.Abs(DelveWeightMultiplier - 1.0) < 1e-6
        && Math.Abs(HighTierWeightMultiplier - 1.0) < 1e-6
        && HighTierMinLevel == 72
        && (Rules is null || Rules.Count == 0);
}

public sealed record BenchConfig
{
    public bool Enabled { get; init; } = false;
    public bool UnlockAllRecipes { get; init; } = false;
    public double RollMultiplier { get; init; } = 1.0;
    public List<PoolModOverride> ModOverrides { get; init; } = [];

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && !UnlockAllRecipes
        && Math.Abs(RollMultiplier - 1.0) < 1e-6
        && (ModOverrides is null || ModOverrides.Count == 0);
}

public sealed record ClassicHarvestPrices
{
    public const int Maximum = 1000000;
    internal static readonly ClassicHarvestPrices Default = new();
    public int RemoveNon { get; init; } = 15000;
    public int Randomise { get; init; } = 5000;
    public int LuckyPrefixes { get; init; } = 10000;
    public int LuckySuffixes { get; init; } = 10000;
    public int LuckyAll { get; init; } = 20000;
    public int AugmentLucky { get; init; } = 30000;
    public int Reforge { get; init; } = 500;
    public int ReforgeMore { get; init; } = 2000;
    public int ReforgeBest { get; init; } = 5000;
    public int Fracture { get; init; } = 10000;
    public int UpgradeMagic { get; init; } = 2000;
    public int UpgradeMagicHigh { get; init; } = 10000;

    // An omitted or non-positive price must never turn a recipe into a free craft.
    internal static ClassicHarvestPrices Normalize(ClassicHarvestPrices? prices)
    {
        var defaults = Default;
        if (prices is null || prices == defaults) return defaults;
        static int Price(int value, int fallback) => value <= 0 ? fallback : Math.Min(value, Maximum);
        return new()
        {
            RemoveNon = Price(prices.RemoveNon, defaults.RemoveNon),
            Randomise = Price(prices.Randomise, defaults.Randomise),
            LuckyPrefixes = Price(prices.LuckyPrefixes, defaults.LuckyPrefixes),
            LuckySuffixes = Price(prices.LuckySuffixes, defaults.LuckySuffixes),
            LuckyAll = Price(prices.LuckyAll, defaults.LuckyAll),
            AugmentLucky = Price(prices.AugmentLucky, defaults.AugmentLucky),
            Reforge = Price(prices.Reforge, defaults.Reforge),
            ReforgeMore = Price(prices.ReforgeMore, defaults.ReforgeMore),
            ReforgeBest = Price(prices.ReforgeBest, defaults.ReforgeBest),
            Fracture = Price(prices.Fracture, defaults.Fracture),
            UpgradeMagic = Price(prices.UpgradeMagic, defaults.UpgradeMagic),
            UpgradeMagicHigh = Price(prices.UpgradeMagicHigh, defaults.UpgradeMagicHigh),
        };
    }
}

public sealed record ClassicHarvestConfig
{
    public bool Enabled { get; init; } = false;
    public bool EnableAugment { get; init; } = true;
    public bool EnableRemove { get; init; } = true;
    public bool EnableRemoveAdd { get; init; } = true;
    public bool EnableKeepPrefixesSuffixes { get; init; } = true;
    public bool EnableRemoveNon { get; init; }
    public bool EnableRandomise { get; init; }
    public bool EnableLucky { get; init; }
    public bool EnableAugmentLucky { get; init; }
    public bool EnableReforge { get; init; }
    public bool EnableFracture { get; init; }
    public bool EnableUpgradeMagic { get; init; }
    public bool LiteralElemental { get; init; }
    public ClassicHarvestPrices Prices { get; init; } = ClassicHarvestPrices.Default;

    [JsonIgnore]
    public bool HasClassicRecipes => ExtraFamilyCount > 0;

    [JsonIgnore]
    public int ExtraFamilyCount => (EnableRemoveNon ? 1 : 0) + (EnableRandomise ? 1 : 0) + (EnableLucky ? 1 : 0)
        + (EnableAugmentLucky ? 1 : 0) + (EnableReforge ? 1 : 0) + (EnableFracture ? 1 : 0) + (EnableUpgradeMagic ? 1 : 0);

    internal IEnumerable<(string Command, int Amount)> RecipePrices()
    {
        if (EnableRemoveNon) yield return ("removenon", Prices.RemoveNon);
        if (EnableRandomise) yield return ("randomise", Prices.Randomise);
        if (EnableLucky)
        {
            yield return ("lucky prefixes", Prices.LuckyPrefixes);
            yield return ("lucky suffixes", Prices.LuckySuffixes);
            yield return ("lucky all", Prices.LuckyAll);
        }
        if (EnableAugmentLucky) yield return ("augment lucky", Prices.AugmentLucky);
        if (EnableReforge)
        {
            yield return ("reforge", Prices.Reforge);
            yield return ("reforge more", Prices.ReforgeMore);
            yield return ("reforge best", Prices.ReforgeBest);
        }
        if (EnableFracture) yield return ("fracture", Prices.Fracture);
        if (EnableUpgradeMagic)
        {
            yield return ("upgrade magic", Prices.UpgradeMagic);
            yield return ("upgrade magic high", Prices.UpgradeMagicHigh);
        }
    }

    public bool AllowInfluencedItems { get; init; } = false;
    public double CostMultiplier { get; init; } = 1.0;
    public bool RespectMetamods { get; init; } = true;

    [JsonIgnore]
    public bool HasAnyFamilyEnabled =>
        EnableAugment || EnableRemove || EnableRemoveAdd || EnableKeepPrefixesSuffixes || HasClassicRecipes;

    [JsonIgnore]
    public bool IsActive => Enabled && HasAnyFamilyEnabled;

    [JsonIgnore]
    public bool IsEmpty =>
        !Enabled
        && EnableAugment
        && EnableRemove
        && EnableRemoveAdd
        && EnableKeepPrefixesSuffixes
        && !HasClassicRecipes && !LiteralElemental && Prices == ClassicHarvestPrices.Default
        && !AllowInfluencedItems
        && Math.Abs(CostMultiplier - 1.0) < 1e-6
        && RespectMetamods;

    [JsonIgnore]
    public bool IsDefault => IsEmpty;
}

public sealed record CraftingPoolsConfig
{
    public VaalCorruptionConfig Vaal { get; init; } = new();
    public SynthesisConfig Synthesis { get; init; } = new();
    public CraftPoolsConfig Pools { get; init; } = new();
    public BenchConfig Bench { get; init; } = new();
    public ClassicHarvestConfig ClassicHarvest { get; init; } = new();

    [JsonIgnore]
    public bool AnyActive =>
        (Vaal?.Enabled ?? false)
        || (Synthesis?.Enabled ?? false)
        || (Pools?.Enabled ?? false)
        || (Bench?.Enabled ?? false)
        || (ClassicHarvest?.Enabled ?? false);

    [JsonIgnore]
    public bool IsDefault =>
        (Vaal is null || Vaal.IsDefault)
        && (Synthesis is null || Synthesis.IsDefault)
        && (Pools is null || Pools.IsDefault)
        && (Bench is null || Bench.IsDefault)
        && (ClassicHarvest is null || ClassicHarvest.IsDefault);
}
