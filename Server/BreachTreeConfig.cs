using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record BreachRewardTuning
{
    public bool Enabled { get; init; }
    public int RareMinAffixes { get; init; }
    public int RareMaxAffixTier { get; init; }
    public int ExtraDivineRerolls { get; init; }
    public double RareToUniqueUpgradeChancePct { get; init; }
    public double FoulbornChanceOverridePct { get; init; } = -1;

    [JsonIgnore]
    public bool HasAnyEffect =>
        RareMinAffixes > 0
        || RareMaxAffixTier > 0
        || ExtraDivineRerolls > 0
        || RareToUniqueUpgradeChancePct > 0
        || FoulbornChanceOverridePct >= 0;

    [JsonIgnore]
    public bool IsActive => Enabled && HasAnyEffect;

    internal BreachRewardTuning Normalize() => this with
    {
        RareMinAffixes = RareMinAffixes <= 0 ? 0 : Math.Clamp(RareMinAffixes, 4, 6),
        RareMaxAffixTier = Math.Clamp(RareMaxAffixTier, 0, 10),
        ExtraDivineRerolls = Math.Clamp(ExtraDivineRerolls, 0, 10),
        RareToUniqueUpgradeChancePct = double.IsFinite(RareToUniqueUpgradeChancePct)
            ? Math.Clamp(RareToUniqueUpgradeChancePct, 0, 100) : 0,
        FoulbornChanceOverridePct = double.IsFinite(FoulbornChanceOverridePct) && FoulbornChanceOverridePct >= 0
            ? Math.Min(FoulbornChanceOverridePct, 100) : -1
    };
}

public sealed record BreachTreeConfig
{
    public Dictionary<int, int> BranchPointCaps { get; init; } = [];
    public double GlobalNodePowerMultiplier { get; init; } = 1;
    public Dictionary<int, PassiveNodeOverride> NodeOverrides { get; init; } = [];
    public BreachRewardTuning RewardTuning { get; init; } = new();

    [JsonIgnore] public int Count => (BranchPointCaps?.Count ?? 0) + (NodeOverrides?.Count ?? 0)
        + (GlobalNodePowerMultiplier == 1 ? 0 : 1) + (RewardTuning?.IsActive == true ? 1 : 0);
    [JsonIgnore] public bool IsEmpty => Count == 0;

    internal static readonly int[] VanillaCaps = [16, 7, 13, 3];
    internal static bool Boolean(uint key) => key is
        Stat.BrequelEquipmentFruitWeaponAndArmourRandomQuality or Stat.BrequelEquipmentFruitRemoveLowestLevelModifier
        or Stat.BrequelEquipmentFruitJewelEnabled or Stat.BrequelCurrencyFruitCanCreateMutatedCurrency
        or Stat.BrequelCurrencyFruitCanCreateGraftCurrency or Stat.BrequelCurrencyFruitBasicCurrencyConvertedToShards
        or Stat.BrequelUniqueFruitNonMutatedItemsAreCorrupted or Stat.BrequelUniqueFruitWeaponAndArmourRandomQuality
        or Stat.BrequelMiscFruitOtherFruitsEnabled;

    internal static bool Lockout(int value) => value <= -100;
    internal static int Scale(uint key, int value, double multiplier) =>
        Boolean(key) || Lockout(value) ? value :
        (int)Math.Clamp(Math.Round(value * multiplier, MidpointRounding.AwayFromZero), int.MinValue, int.MaxValue);

    internal BreachTreeConfig Normalize(Dictionary<int, PassiveNodeOverride> nodes)
    {
        var caps = new Dictionary<int, int>();
        foreach (var (index, value) in BranchPointCaps ?? [])
        {
            if ((uint)index >= VanillaCaps.Length) continue;
            int limit = PassiveTreesCatalogBridge.Shared.Breach.Branches[index].NodeCount;
            int cap = Math.Clamp(value, 0, Math.Min(50, limit));
            if (cap != VanillaCaps[index]) caps[index] = cap;
        }
        return new()
        {
            BranchPointCaps = caps, NodeOverrides = nodes,
            GlobalNodePowerMultiplier = double.IsFinite(GlobalNodePowerMultiplier)
                ? Math.Clamp(GlobalNodePowerMultiplier, .1, 10) : 1,
            RewardTuning = (RewardTuning ?? new()).Normalize()
        };
    }
}
