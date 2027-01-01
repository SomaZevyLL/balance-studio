using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record MonsterLootProfile
{
    public double Quantity { get; init; } = 1.0;
    public double Rarity { get; init; } = 1.0;
    public double Gold { get; init; } = 1.0;
    public double Maps { get; init; } = 1.0;
    public double Cards { get; init; } = 1.0;
    public double Scarabs { get; init; } = 1.0;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(Quantity - 1.0) < 1e-6
        && Math.Abs(Rarity - 1.0) < 1e-6
        && Math.Abs(Gold - 1.0) < 1e-6
        && Math.Abs(Maps - 1.0) < 1e-6
        && Math.Abs(Cards - 1.0) < 1e-6
        && Math.Abs(Scarabs - 1.0) < 1e-6;
}

public sealed record RareAffixScalingConfig
{
    public bool Enabled { get; init; } = false;
    public int MinAffixes { get; init; } = 0;
    public double IiqPerAffix { get; init; } = 0.0;
    public double IirPerAffix { get; init; } = 0.0;
    public double GoldPerAffix { get; init; } = 0.0;
    public double CardsPerAffix { get; init; } = 0.0;
    public double ScarabsPerAffix { get; init; } = 0.0;
    public Dictionary<string, double> DangerousMods { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && MinAffixes == 0
        && Math.Abs(IiqPerAffix) < 1e-6
        && Math.Abs(IirPerAffix) < 1e-6
        && Math.Abs(GoldPerAffix) < 1e-6
        && Math.Abs(CardsPerAffix) < 1e-6
        && Math.Abs(ScarabsPerAffix) < 1e-6
        && (DangerousMods is null || DangerousMods.Count == 0);
}

public sealed record ChestLootConfig
{
    public double ChestMultiplier { get; init; } = 1.0;
    public double StrongboxMultiplier { get; init; } = 1.0;
    public double VaalVesselMultiplier { get; init; } = 1.0;
    public double SmugglersCacheMultiplier { get; init; } = 1.0;
    public double HeistChestMultiplier { get; init; } = 1.0;
    public double LeagueChestMultiplier { get; init; } = 1.0;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(ChestMultiplier - 1.0) < 1e-6
        && Math.Abs(StrongboxMultiplier - 1.0) < 1e-6
        && Math.Abs(VaalVesselMultiplier - 1.0) < 1e-6
        && Math.Abs(SmugglersCacheMultiplier - 1.0) < 1e-6
        && Math.Abs(HeistChestMultiplier - 1.0) < 1e-6
        && Math.Abs(LeagueChestMultiplier - 1.0) < 1e-6;
}

public sealed record GlobalLootMultipliers
{
    public const int MaxFactor = 1000, MinRandomBudget = 32, MaxRandomBudget = 1024, MaxGoldBudget = 5_000_000;
    internal static object Limits => new
    {
        Factor = MaxFactor, RandomMin = MinRandomBudget, RandomMax = MaxRandomBudget,
        GoldMax = MaxGoldBudget, RandomDefault = DefaultRandomBudget, GoldDefault = DefaultGoldBudget
    };
    internal bool InRange => Quantity is >= 0 and <= MaxFactor && Rarity is >= 0 and <= MaxFactor
        && Maps is >= 0 and <= MaxFactor && Gold is >= 0 and <= MaxFactor && MaxGoldPerKill is >= 0 and <= MaxGoldBudget
        && MaxRandomDropsPerKill is >= MinRandomBudget and <= MaxRandomBudget
        && AreaIiqBonusPct is >= -90 and <= 500 && AreaIirBonusPct is >= -90 and <= 1000;
    public const int DefaultRandomBudget = 256, DefaultGoldBudget = 50_000;
    public bool GoldUsesGlobalQuantity { get; init; }
    public int MaxRandomDropsPerKill { get; init; } = DefaultRandomBudget;
    public int MaxGoldPerKill { get; init; } = DefaultGoldBudget;
    public double Quantity { get; init; } = 1.0;
    public double Rarity { get; init; } = 1.0;
    public double Gold { get; init; } = 1.0;
    public double Maps { get; init; } = 1.0;
    /// <summary>Independent multiplier on currency drop count via DropWeights.CurrencyMore (1.0 = vanilla).</summary>
    public double CurrencyMore { get; init; } = 1.0;
    /// <summary>Flat bonus to Area IIQ% via GameHooks.AreaQuantityRarity (0 = vanilla; applies to monsters, chests, strongboxes, gold &amp; maps).</summary>
    public int AreaIiqBonusPct { get; init; } = 0;
    /// <summary>Flat bonus to Area IIR% via GameHooks.AreaQuantityRarity (0 = vanilla; applies to monsters, chests &amp; strongboxes).</summary>
    public int AreaIirBonusPct { get; init; } = 0;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(Quantity - 1.0) < 1e-6
        && Math.Abs(Rarity - 1.0) < 1e-6
        && Math.Abs(Gold - 1.0) < 1e-6
        && Math.Abs(Maps - 1.0) < 1e-6
        && Math.Abs(CurrencyMore - 1.0) < 1e-6
        && !GoldUsesGlobalQuantity && MaxRandomDropsPerKill == DefaultRandomBudget && MaxGoldPerKill == DefaultGoldBudget
        && AreaIiqBonusPct == 0
        && AreaIirBonusPct == 0;
}

public sealed record CategoryLootWeights
{
    public double Currency { get; init; } = 1.0;
    public double Gems { get; init; } = 1.0;
    public double Flasks { get; init; } = 1.0;
    public double Equipment { get; init; } = 1.0;
    public double Cards { get; init; } = 1.0;
    public double Scarabs { get; init; } = 1.0;
    /// <summary>Post-roll keep rate for Recovery flasks (Life/Mana/Hybrid, 0..1; 1.0 = vanilla).</summary>
    public double RecoveryFlasks { get; init; } = 1.0;
    /// <summary>Post-roll keep rate for Utility flasks (0..1; 1.0 = vanilla).</summary>
    public double UtilityFlasks { get; init; } = 1.0;
    /// <summary>Post-roll keep rate for Tinctures (0..1; 1.0 = vanilla).</summary>
    public double Tinctures { get; init; } = 1.0;

    [JsonIgnore]
    public bool HasFlaskSubFilter =>
        RecoveryFlasks < 1.0 - 1e-6
        || UtilityFlasks < 1.0 - 1e-6
        || Tinctures < 1.0 - 1e-6;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(Currency - 1.0) < 1e-6
        && Math.Abs(Gems - 1.0) < 1e-6
        && Math.Abs(Flasks - 1.0) < 1e-6
        && Math.Abs(Equipment - 1.0) < 1e-6
        && Math.Abs(Cards - 1.0) < 1e-6
        && Math.Abs(Scarabs - 1.0) < 1e-6
        && !HasFlaskSubFilter;
}

/// <summary>Independent drop-count multipliers (0..10, 1.0 = vanilla) per category without shifting other categories.</summary>
public sealed record IndependentLootMultipliers
{
    public double Currency { get; init; } = 1.0;
    public double Uniques { get; init; } = 1.0;
    public double Gems { get; init; } = 1.0;
    public double Flasks { get; init; } = 1.0;
    public double Equipment { get; init; } = 1.0;
    public double DivinationCards { get; init; } = 1.0;
    public double Scarabs { get; init; } = 1.0;

    [JsonIgnore]
    public bool HasNonCurrencyPostRollScaling =>
        Math.Abs(Uniques - 1.0) > 1e-6
        || Math.Abs(Gems - 1.0) > 1e-6
        || Math.Abs(Flasks - 1.0) > 1e-6
        || Math.Abs(Equipment - 1.0) > 1e-6;

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(Currency - 1.0) < 1e-6
        && Math.Abs(Uniques - 1.0) < 1e-6
        && Math.Abs(Gems - 1.0) < 1e-6
        && Math.Abs(Flasks - 1.0) < 1e-6
        && Math.Abs(Equipment - 1.0) < 1e-6
        && Math.Abs(DivinationCards - 1.0) < 1e-6
        && Math.Abs(Scarabs - 1.0) < 1e-6;
}

/// <summary>Optional IIR-driven tier upgrades via ItemDrops.TierPicksHook (0 = vanilla disabled; picks = 1 + max(0, rarityFactor - 1) * strength).</summary>
public sealed record IirTierPicksConfig
{
    public double CurrencyStrength { get; init; } = 0.0;
    public double CardStrength { get; init; } = 0.0;
    public double UniqueStrength { get; init; } = 0.0;

    [JsonIgnore]
    public bool IsDefault =>
        CurrencyStrength <= 1e-6
        && CardStrength <= 1e-6
        && UniqueStrength <= 1e-6;
}

public sealed record TierBoostRule(double MaxBaseWeight, double Multiplier = 1.0)
{
    [JsonIgnore]
    public bool IsActive => Math.Abs(Multiplier - 1.0) > 1e-6 && MaxBaseWeight > 0;
}

public sealed record TierBoostConfig
{
    public TierBoostRule RareCurrency { get; init; } = new(5.0, 1.0);
    public TierBoostRule RareCards { get; init; } = new(100.0, 1.0);
    public TierBoostRule RareScarabs { get; init; } = new(100.0, 1.0);
    public TierBoostRule RareUniques { get; init; } = new(0.02, 1.0);

    [JsonIgnore]
    public bool IsDefault =>
        !RareCurrency.IsActive
        && !RareCards.IsActive
        && !RareScarabs.IsActive
        && !RareUniques.IsActive;
}

public sealed record UniqueSourceWeights
{
    /// <summary>Null inherits stock. Zero retains a weighted slot and converts the ground drop to a rare.</summary>
    public double? GlobalFactor { get; init; }
    /// <summary>Multiplier on stock drop weight for DropSourceMask.MonsterKill (null = inherit global/stock).</summary>
    public double? MonsterKillFactor { get; init; }
    /// <summary>Rarity filter for MonsterKill overlay: "any", "rare_up", "unique_boss", "boss".</summary>
    public string MonsterRarity { get; init; } = "any";
    /// <summary>Multiplier on stock drop weight for DropSourceMask.Strongbox (null = inherit global/stock).</summary>
    public double? StrongboxFactor { get; init; }
    /// <summary>Multiplier on stock drop weight for DropSourceMask.Container (chests & Gwennen; null = inherit global/stock).</summary>
    public double? ContainerFactor { get; init; }

    [JsonIgnore]
    public bool IsEmpty =>
        (GlobalFactor is null || Math.Abs(GlobalFactor.Value - 1.0) < 1e-6)
        && (MonsterKillFactor is null || Math.Abs(MonsterKillFactor.Value - 1.0) < 1e-6)
        && (StrongboxFactor is null || Math.Abs(StrongboxFactor.Value - 1.0) < 1e-6)
        && (ContainerFactor is null || Math.Abs(ContainerFactor.Value - 1.0) < 1e-6);
}

public sealed record LootBalanceConfig
{
    public static readonly string[] ProfileKeys =
    [
        "normal", "magic", "rare", "unique",
        "map_boss", "pinnacle_boss", "uber_boss",
        "rogue_exile", "essence", "tormented", "league",
    ];

    public GlobalLootMultipliers Global { get; init; } = new();
    public CategoryLootWeights Categories { get; init; } = new();
    public IndependentLootMultipliers IndependentMultipliers { get; init; } = new();
    public Dictionary<string, MonsterLootProfile> MonsterProfiles { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public RareAffixScalingConfig RareAffixScaling { get; init; } = new();
    public ChestLootConfig Chests { get; init; } = new();
    public TierBoostConfig TierBoosts { get; init; } = new();
    /// <summary>Optional IIR-driven tier picks via ItemDrops.TierPicksHook (all 0 = vanilla off).</summary>
    public IirTierPicksConfig TierPicks { get; init; } = new();
    /// <summary>Per-item weight multiplier for Currency, Divination Cards and Scarabs (BaseItemTypes.Id -> factor in [0, 1_000_000]).</summary>
    public Dictionary<string, double> ItemWeights { get; init; } = new(StringComparer.Ordinal);
    /// <summary>Per-unique weight multipliers by UniqueCatalogBridge.MakeKey(name, baseTypeId).</summary>
    public Dictionary<string, BossTableRule> BossTables { get; init; } = new();
    public Dictionary<string, UniqueSourceWeights> UniqueWeights { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Optional Full Stack Drops rules (all groups off by default).</summary>
    public FullStackDropsConfig FullStackDrops { get; init; } = new();
    /// <summary>Optional server-side loot anti-clutter rules (all off by default).</summary>
    public LootAntiClutterConfig AntiClutter { get; init; } = new();
    /// <summary>Optional server-side smart ground-item identification rules (off by default).</summary>
    public SmartIdentifyConfig SmartIdentify { get; init; } = new();

    [JsonIgnore]
    public bool IsEmpty =>
        (Global is null || Global.IsDefault)
        && (Categories is null || Categories.IsDefault)
        && (IndependentMultipliers is null || IndependentMultipliers.IsDefault)
        && (MonsterProfiles is null || MonsterProfiles.Count == 0)
        && (RareAffixScaling is null || RareAffixScaling.IsDefault)
        && (Chests is null || Chests.IsDefault)
        && (TierBoosts is null || TierBoosts.IsDefault)
        && (TierPicks is null || TierPicks.IsDefault)
        && (ItemWeights is null || ItemWeights.Count == 0)
        && (BossTables is null || BossTables.Count == 0)
        && (UniqueWeights is null || UniqueWeights.Count == 0)
        && (FullStackDrops is null || FullStackDrops.IsEmpty)
        && (AntiClutter is null || AntiClutter.IsEmpty)
        && (SmartIdentify is null || SmartIdentify.IsEmpty);
}
