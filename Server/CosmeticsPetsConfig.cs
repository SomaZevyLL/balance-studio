using System.Text.Json.Serialization;

namespace BalanceStudio;

/// <summary>
/// Unified cosmetic rarity scale across the entire catalog (cosmetics, pets, hideouts, mystery boxes).
/// T0 is the rarest / top tier; T6 is the base / most common tier (matching unique item tiers).
/// NEVER use 0 to represent "no pet" or "no filter" — use nullable CosmeticRarityTier? / int? (null = none).
/// </summary>
public enum CosmeticRarityTier
{
    T0 = 0,
    T1 = 1,
    T2 = 2,
    T3 = 3,
    T4 = 4,
    T5 = 5,
    T6 = 6,
}

public static class CosmeticTierUtil
{
    public const int TierCount = 7;
    public const int MinTier = 0;
    public const int MaxTier = 6;
    public const string ExcludeValue = "exclude";
    public const string AutoValue = "auto";

    public static readonly string[] PricelessGroupKeys =
    [
        "race",
        "challenge",
        "supporter_prestige",
        "kirac_vault",
        "core_supporter",
        "seasonal_event",
        "promo_misc",
        "consumable",
        "unknown",
    ];

    public static string Label(int tier) => $"T{Math.Clamp(tier, MinTier, MaxTier)}";

    public static string LabelOrNone(int? tier, bool russian = false) => tier is int t and >= MinTier and <= MaxTier
        ? $"T{t}"
        : (russian ? "Без питомца" : "No pet");

    public static string TierDisplayName(int? tier, bool russian = true) => (tier, russian) switch
    {
        (null, true) => "Без питомца",
        (null, false) => "No pet",
        (0, true) => "Мифический",
        (1, true) => "Убер",
        (2, true) => "Очень редкий",
        (3, true) => "Редкий",
        (4, true) => "Необычный",
        (5, true) => "Обычный",
        (6, true) => "Базовый",
        (0, false) => "Mythic",
        (1, false) => "Uber",
        (2, false) => "Very Rare",
        (3, false) => "Rare",
        (4, false) => "Uncommon",
        (5, false) => "Common",
        (6, false) => "Base",
        _ => russian ? "Базовый" : "Base",
    };

    public static bool TryParseTier(string? raw, out int tier)
    {
        tier = -1;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        string s = raw.Trim();
        if (s.Length == 2 && (s[0] == 'T' || s[0] == 't') && s[1] is >= '0' and <= '6')
        {
            tier = s[1] - '0';
            return true;
        }
        if (s.Length == 1 && s[0] is >= '0' and <= '6')
        {
            tier = s[0] - '0';
            return true;
        }
        return false;
    }

    public static bool TryParseOverrideValue(string? raw, out string normalized)
    {
        normalized = "";
        if (string.IsNullOrWhiteSpace(raw)) return false;
        string s = raw.Trim();
        if (string.Equals(s, ExcludeValue, StringComparison.OrdinalIgnoreCase))
        {
            normalized = ExcludeValue;
            return true;
        }
        if (TryParseTier(s, out int t))
        {
            normalized = Label(t);
            return true;
        }
        return false;
    }
}

/// <summary>
/// Unified configuration for Cosmetics & Pets (Cosmetic Drops, T0..T6 Tier System, Mystery Boxes, Smart Pet Auto-Loot).
/// Stored atomically in data/mods/balance-studio-cosmetics.json.
/// Both modules are OFF by default (no-op until enabled by admin), with sensible v2 defaults pre-populated.
/// </summary>
public sealed record CosmeticsPetsConfig : IJsonOnDeserializing
{
    public const int CurrentSchemaVersion = 2;

    int _schemaVersion = CurrentSchemaVersion;

    public int SchemaVersion
    {
        get => _schemaVersion;
        init => _schemaVersion = value;
    }

    public CosmeticDropsConfig Drops { get; init; } = new();
    public PetAutoLootConfig Pets { get; init; } = new();
    public CharacterModelConfig CharacterModel { get; init; } = new();

    void IJsonOnDeserializing.OnDeserializing()
    {
        // Legacy v1 JSON files omit "schemaVersion"; reset to 0 before property deserialization so
        // NormalizeCosmetics can reliably distinguish legacy v1 payloads from fresh C# defaults.
        _schemaVersion = 0;
    }

    [JsonIgnore]
    public bool AnyActive => (Drops?.Enabled ?? false) || (Pets?.Enabled ?? false) || (CharacterModel?.Enabled ?? false);
}

public sealed record CharacterModelConfig
{
    public bool Enabled { get; init; }
    // null = each character's normal class. Row zero is the Marauder.
    public int? DefaultModel { get; init; }
    public bool AllowPlayerCommand { get; init; } = true;
    public bool InstantReloadInHub { get; init; } = true;

    public static CharacterModelConfig Normalize(CharacterModelConfig? input) =>
        input is null ? new() : input with { DefaultModel = input.DefaultModel is >= 0 and <= 6 ? input.DefaultModel : null };
}

public sealed record CosmeticTierRule
{
    /// <summary>Tier index 0..6 (0 = T0 rarest/top, 6 = T6 base/common).</summary>
    public int Tier { get; init; }
    /// <summary>Minimum shop price (Value) for priced items to qualify for this tier.</summary>
    public int MinValue { get; init; }
    /// <summary>Relative stage-1 drop weight for this tier in RollMode = "tiered" (0 disables tier).</summary>
    public double Weight { get; init; }
}

public sealed record CosmeticTierSystemConfig
{
    /// <summary>"tiered" (two-stage T0..T6 default for fresh v2) | "legacy" (price exponent formula preserved on v1 migration).</summary>
    public string RollMode { get; init; } = "tiered";
    /// <summary>Optional intra-tier price modifier when RollMode == "tiered".</summary>
    public bool IntraTierPriceWeights { get; init; } = false;
    public double IntraTierPriceStrength { get; init; } = 0.25;

    /// <summary>7 configurable rarity tiers T0 (top) .. T6 (base).</summary>
    public List<CosmeticTierRule> Tiers { get; init; } = DefaultTiers();

    /// <summary>Fallback tier (0..6) for priceless (value==0) items with no recognized ShopTag.</summary>
    public int PricelessFallbackTier { get; init; } = 4;

    /// <summary>Configurable tier ("T0".."T6" or "exclude") per priceless ShopTag group.</summary>
    public Dictionary<string, string> PricelessTagTiers { get; init; } = DefaultPricelessTagTiers();

    /// <summary>Manual overrides per exact client.db ShopTag.Id ("T0".."T6" or "exclude").</summary>
    public Dictionary<string, string> ShopTagOverrides { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Manual overrides per catalog Kind / category, e.g. "Hideout", "Pet", "Portal" ("T0".."T6" or "exclude").</summary>
    public Dictionary<string, string> KindOverrides { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Manual overrides per catalog item ("c&lt;hash&gt;" or "h&lt;row&gt;" -> "T0".."T6" or "exclude").</summary>
    public Dictionary<string, string> ItemOverrides { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public static List<CosmeticTierRule> DefaultTiers() =>
    [
        new CosmeticTierRule { Tier = 0, MinValue = 1000, Weight = 1 },
        new CosmeticTierRule { Tier = 1, MinValue = 600,  Weight = 3 },
        new CosmeticTierRule { Tier = 2, MinValue = 400,  Weight = 10 },
        new CosmeticTierRule { Tier = 3, MinValue = 280,  Weight = 30 },
        new CosmeticTierRule { Tier = 4, MinValue = 160,  Weight = 100 },
        new CosmeticTierRule { Tier = 5, MinValue = 80,   Weight = 300 },
        new CosmeticTierRule { Tier = 6, MinValue = 1,    Weight = 1000 },
    ];

    public static Dictionary<string, string> DefaultPricelessTagTiers() => new(StringComparer.OrdinalIgnoreCase)
    {
        ["race"] = "T0",
        ["challenge"] = "T1",
        ["supporter_prestige"] = "T1",
        ["kirac_vault"] = "T1",
        ["core_supporter"] = "T2",
        ["seasonal_event"] = "T3",
        ["promo_misc"] = "T4",
        ["consumable"] = "T5",
        ["unknown"] = "T4",
    };
}

public sealed record MysteryBoxConfig
{
    /// <summary>Default rarity tier (0..6) assigned to real Mystery Boxes (overridable per-box via ItemOverrides).</summary>
    public int DefaultBoxTier { get; init; } = 2;

    // Separate Mystery Box drop chances (1 in N, 0 = off; active only when CosmeticDropsConfig.Enabled && AllowMysteryBoxes)
    public int UberBoss { get; init; } = 6;
    public int Pinnacle { get; init; } = 12;
    public int MapBoss { get; init; } = 40;
    public int Unique { get; init; } = 150;
    public int Rare { get; init; } = 1200;
    public int Magic { get; init; } = 8000;
    public int Normal { get; init; } = 30000;
    public int Strongbox { get; init; } = 25;

    // Reward pool when opening a Mystery Box
    /// <summary>Highest (rarest) reward tier allowed from Mystery Boxes (0 = T0 .. 6 = T6).</summary>
    public int RewardMinTier { get; init; } = 0;
    /// <summary>Lowest (most common) reward tier allowed from Mystery Boxes (0 = T0 .. 6 = T6, >= RewardMinTier).</summary>
    public int RewardMaxTier { get; init; } = 5;
    /// <summary>If true, uses RewardTierWeights instead of global TierSystem.Tiers weights when rolling box contents.</summary>
    public bool UseCustomTierWeights { get; init; } = false;
    public double[] RewardTierWeights { get; init; } = DefaultRewardTierWeights();
    public bool PreventDuplicates { get; init; } = true;
    public bool AllowPets { get; init; } = true;
    public bool AllowHideouts { get; init; } = true;

    public static double[] DefaultRewardTierWeights() => [2, 6, 18, 45, 120, 260, 400];
}

public sealed record CosmeticDropsConfig
{
    public bool Enabled { get; init; } = false;
    /// <summary>"hybrid" | "target" | "box"</summary>
    public string Mode { get; init; } = "hybrid";
    public bool ScaleWithIiq { get; init; } = true;

    // Unified T0..T6 tier system, ShopTag classification, and manual overrides
    public CosmeticTierSystemConfig TierSystem { get; init; } = new();

    // Mystery Boxes (active only when Enabled && AllowMysteryBoxes == true)
    public MysteryBoxConfig MysteryBoxes { get; init; } = new();

    // Target-farming chances (1 in N)
    public int TargetUberBoss { get; init; } = 2;
    public int TargetPinnacle { get; init; } = 4;
    public int TargetMapBoss { get; init; } = 50;
    public int TargetUnique { get; init; } = 120;
    public int TargetRare { get; init; } = 1500;
    public int TargetMagic { get; init; } = 8000;
    public int TargetNormal { get; init; } = 30000;
    public int TargetStrongbox { get; init; } = 25;
    public double LeagueMonsterMultiplier { get; init; } = 3.0;
    public bool TargetOnlyNew { get; init; } = true;
    public bool FallbackUnbuilt { get; init; } = true;
    public bool TilesetForOtherMaps { get; init; } = true;

    // Random ("box") drop chances (1 in N)
    public int BoxUberBoss { get; init; } = 8;
    public int BoxPinnacle { get; init; } = 12;
    public int BoxMapBoss { get; init; } = 20;
    public int BoxUnique { get; init; } = 60;
    public int BoxRare { get; init; } = 800;
    public int BoxMagic { get; init; } = 5000;
    public int BoxNormal { get; init; } = 20000;
    public int BoxStrongbox { get; init; } = 10;
    public bool BoxOnlyNew { get; init; } = true;
    public bool BoxIncludeHideouts { get; init; } = true;
    public bool PriceWeights { get; init; } = true;
    public double PriceStrength { get; init; } = 1.0;

    // First-Pet Boost (helps new players get their first pet quickly for auto-loot synergy)
    public FirstPetBoostConfig FirstPetBoost { get; init; } = new();

    // Ownership & Copies
    public bool LockBoughtHideouts { get; init; } = true;
    public bool LockFoundHideouts { get; init; } = true;
    public bool LockDecorations { get; init; } = true;
    public bool AllowMysteryBoxes { get; init; } = false;
    public bool AllowUpgradeScrolls { get; init; } = false;
    public bool AllowShopConsumables { get; init; } = false;
    public bool AllowFireworks { get; init; } = true;
    public bool AllowExpiredPets { get; init; } = false;
    public bool KeepShopGrants { get; init; } = false;
    public double ConsumableWeight { get; init; } = 0.10;
    public double PortraitWeight { get; init; } = 0.15;

    public int CopiesDefault { get; init; } = 1;
    public int CopiesPet { get; init; } = 2;
    public int CopiesWeaponEffect { get; init; } = 2;
    public int CopiesInvisible { get; init; } = 5;
    public int CopiesNonStackable { get; init; } = 1;
    public int DecorationsMin { get; init; } = 1;
    public int DecorationsMax { get; init; } = 5;

    public List<string> AlwaysOwned { get; init; } = [];
    public List<string> AlwaysOwnedKinds { get; init; } = ["Account"];

    // Notices
    public bool NoticeChat { get; init; } = true;
    public bool NoticeInGame { get; init; } = true;
}

public sealed record FirstPetBoostConfig
{
    public bool Enabled { get; init; } = true;
    public int TargetPetCount { get; init; } = 1;
    public int BossChanceOneIn { get; init; } = 15;
    public int RareChanceOneIn { get; init; } = 80;
    public int StrongboxChanceOneIn { get; init; } = 20;
}

public sealed record PetAutoDepositProfile
{
    public bool Enabled { get; init; }
    public bool Currency { get; init; }
    public bool Essences { get; init; }
    public bool DivinationCards { get; init; }
    public bool Scarabs { get; init; }
    public bool Fragments { get; init; }
    public bool Maps { get; init; }
    public bool Uniques { get; init; }
    public bool Rares { get; init; }

    [JsonIgnore]
    public bool AnyCategoryEnabled =>
        Currency || Essences || DivinationCards || Scarabs || Fragments || Maps || Uniques || Rares;

    public static PetAutoDepositProfile Disabled() => new();

    public static PetAutoDepositProfile DefaultForTier(int? tier) => new()
    {
        Enabled = tier == 0,
        Currency = true,
        Essences = true,
        DivinationCards = true,
        Scarabs = true,
        Fragments = true,
        Maps = true,
        Uniques = true,
        Rares = false,
    };

    public List<string> ListEnabledCategories()
    {
        var list = new List<string>(8);
        if (Currency) list.Add("currency");
        if (Essences) list.Add("essences");
        if (DivinationCards) list.Add("divination_cards");
        if (Scarabs) list.Add("scarabs");
        if (Fragments) list.Add("fragments");
        if (Maps) list.Add("maps");
        if (Uniques) list.Add("uniques");
        if (Rares) list.Add("rares");
        return list;
    }
}

public sealed record PetMapFilterConfig
{
    public bool Enabled { get; init; }
    public int MinMapTier { get; init; } = 1;
    public bool Normal { get; init; }
    public bool Magic { get; init; }
    public bool Rare { get; init; }
    public bool Unique { get; init; }
    public bool Corrupted { get; init; }
    public bool Guardian { get; init; }
    public bool Nightmare { get; init; }
    public bool SkipBlightedMaps { get; init; }
    public bool SkipDeliriousMaps { get; init; }
    public bool ExpeditionLogbooks { get; init; }
    public bool HeistContracts { get; init; }
    public bool HeistBlueprints { get; init; }
    public bool DeepwaterCharts { get; init; }

    internal static PetMapFilterConfig Normalize(PetMapFilterConfig? filter) =>
        filter is null ? new() : filter with { MinMapTier = Math.Clamp(filter.MinMapTier, 1, 16) };
}

public sealed record PetAutoLootConfig
{
    /// <summary>Independent starter price thresholds (Value) for active catalog pets across T0..T6.</summary>
    public static readonly int[] DefaultPetMinPrices = [550, 400, 280, 200, 150, 100, 1];

    public bool Enabled { get; init; } = false;
    /// <summary>"tiered" | "free"</summary>
    public string ProgressionMode { get; init; } = "tiered";
    /// <summary>"walk" | "instant"</summary>
    public string PickupMode { get; init; } = "walk";
    public bool AllowPlayerInstantToggle { get; init; } = false;
    public bool ParallelDualPets { get; init; } = true;
    public bool IgnoreScrollsByDefault { get; init; } = true;

    public double PickupDelaySeconds { get; init; }
    public PetMapFilterConfig MapFilter { get; init; } = new();
    public const int MaxItemRules = 256;
    public Dictionary<string, int> ItemRules { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    // Missing in older profiles: infer from the original NoPet and global pickup settings once.
    public bool? NoPetAura { get; init; }

    internal static bool ValidRule(string key, int value) => value is >= 0 and <= ushort.MaxValue
        && key.Length is > 0 and <= 256 && !string.IsNullOrWhiteSpace(key) && !key.Any(char.IsControl)
        && key is not ("__proto__" or "constructor" or "prototype");

    internal static Dictionary<string, int> NormalizeRules(Dictionary<string, int>? rules)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (rules is null) return result;
        foreach (var (key, value) in rules)
        {
            if (result.Count >= MaxItemRules) break;
            if (ValidRule(key, value)) result[key.Trim()] = value;
        }
        return result;
    }

    // Global Pet Auto-Deposit settings (safe defaults: OFF until admin enables)
    public bool AutoDepositEnabled { get; init; } = false;
    public bool AutoDepositAllowInSsf { get; init; } = false;
    public bool AutoDepositRequirePlayerOptIn { get; init; } = true;
    /// <summary>"inventory" (fallback to normal inventory pickup, else ground) | "ground" (leave directly on ground).</summary>
    public string AutoDepositFallback { get; init; } = "inventory";
    /// <summary>When enabled, falls back to the first eligible ordinary personal stash tab if no priority/affinity tab fits.</summary>
    public bool AutoDepositNormalTabFallback { get; init; } = true;

    // Thematic league bonus when equipped pet belongs to a league/boss source in cosmetics.json
    public bool ThematicBonusEnabled { get; init; } = true;
    public double ThematicRangeBonusPct { get; init; } = 25.0;
    public double ThematicSpeedBonusPct { get; init; } = 35.0;

    /// <summary>Explicit profile used when NO pet is equipped (never encoded as tier 0! Auto-deposit is always unavailable).</summary>
    public PetLootProfile NoPet { get; init; } = DefaultNoPet();

    /// <summary>Free mode settings (used when ProgressionMode == "free" and at least 1 pet is equipped).</summary>
    public PetLootProfile FreeMode { get; init; } = DefaultFreeMode();

    /// <summary>7 configurable pet profiles indexed by T0 (index 0, best) .. T6 (index 6, base), with independent pet price thresholds and per-tier auto-deposit settings.</summary>
    public List<PetLootProfile> Profiles { get; init; } = DefaultProfiles();

    /// <summary>Legacy v1 Tiers (0..4) read-only slot for automatic v1 -> v2 migration. Always null in normalized v2 configs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<PetTierConfig>? Tiers { get; init; }

    public static PetLootProfile DefaultNoPet() => new()
    {
        Tier = null,
        MinPrice = 0,
        Range = 20,
        SpeedMultiplier = 1.0,
        AllowInstant = false,
        AutoDeposit = PetAutoDepositProfile.Disabled(),
    };

    public static PetLootProfile DefaultFreeMode() => new()
    {
        Tier = null,
        MinPrice = 0,
        Range = 60,
        SpeedMultiplier = 2.5,
        AllowInstant = false,
        Gold = true,
        BasicCurrency = true,
        Splinters = true,
        Essences = true,
        DivinationCards = true,
        Scarabs = true,
        Fragments = true,
        SpecialCurrency = true,
        Maps = true,
        Uniques = false,
        RareJewels = false,
        AutoDeposit = PetAutoDepositProfile.DefaultForTier(null),
    };

    public static List<PetLootProfile> DefaultProfiles() =>
    [
        // T0 (Mythic / Top — starter default: >= 550, auto-deposit enabled)
        new PetLootProfile
        {
            Tier = 0, MinPrice = DefaultPetMinPrices[0], Range = 90, SpeedMultiplier = 4.5, AllowInstant = true,
            Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = true,
            Scarabs = true, Fragments = true, SpecialCurrency = true, Maps = true, Uniques = true, RareJewels = false,
            AutoDeposit = PetAutoDepositProfile.DefaultForTier(0),
        },
        // T1 (Uber — starter default: 400..549)
        new PetLootProfile
        {
            Tier = 1, MinPrice = DefaultPetMinPrices[1], Range = 78, SpeedMultiplier = 3.8, AllowInstant = false,
            Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = true,
            Scarabs = true, Fragments = true, SpecialCurrency = true, Maps = true, Uniques = false, RareJewels = false,
            AutoDeposit = PetAutoDepositProfile.DefaultForTier(1),
        },
        // T2 (Very Rare — starter default: 280..399)
        new PetLootProfile
        {
            Tier = 2, MinPrice = DefaultPetMinPrices[2], Range = 65, SpeedMultiplier = 3.0, AllowInstant = false,
            Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = true,
            Scarabs = true, Fragments = true, SpecialCurrency = true, Maps = true, Uniques = false, RareJewels = false,
            AutoDeposit = PetAutoDepositProfile.DefaultForTier(2),
        },
        // T3 (Rare — starter default: 200..279)
        new PetLootProfile
        {
            Tier = 3, MinPrice = DefaultPetMinPrices[3], Range = 58, SpeedMultiplier = 2.6, AllowInstant = false,
            Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = true,
            Scarabs = true, Fragments = true, SpecialCurrency = false, Maps = false, Uniques = false, RareJewels = false,
            AutoDeposit = PetAutoDepositProfile.DefaultForTier(3),
        },
        // T4 (Uncommon — starter default: 150..199)
        new PetLootProfile
        {
            Tier = 4, MinPrice = DefaultPetMinPrices[4], Range = 50, SpeedMultiplier = 2.2, AllowInstant = false,
            Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = true,
            Scarabs = false, Fragments = false, SpecialCurrency = false, Maps = false, Uniques = false, RareJewels = false,
            AutoDeposit = PetAutoDepositProfile.DefaultForTier(4),
        },
        // T5 (Common — starter default: 100..149)
        new PetLootProfile
        {
            Tier = 5, MinPrice = DefaultPetMinPrices[5], Range = 42, SpeedMultiplier = 1.85, AllowInstant = false,
            Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = false,
            Scarabs = false, Fragments = false, SpecialCurrency = false, Maps = false, Uniques = false, RareJewels = false,
            AutoDeposit = PetAutoDepositProfile.DefaultForTier(5),
        },
        // T6 (Base — starter default: 1..99)
        new PetLootProfile
        {
            Tier = 6, MinPrice = DefaultPetMinPrices[6], Range = 35, SpeedMultiplier = 1.5, AllowInstant = false,
            Gold = true, BasicCurrency = true, Splinters = false, Essences = false, DivinationCards = false,
            Scarabs = false, Fragments = false, SpecialCurrency = false, Maps = false, Uniques = false, RareJewels = false,
            AutoDeposit = PetAutoDepositProfile.DefaultForTier(6),
        },
    ];

    public static List<PetTierConfig> LegacyDefaultTiers() =>
    [
        new PetTierConfig { Tier = 0, MinPetValue = 0, MinOwnedPets = 0, Range = 20, SpeedMultiplier = 1.0 },
        new PetTierConfig { Tier = 1, MinPetValue = 0, MinOwnedPets = 0, Range = 35, SpeedMultiplier = 1.5, Gold = true, BasicCurrency = true },
        new PetTierConfig { Tier = 2, MinPetValue = 160, MinOwnedPets = 3, Range = 50, SpeedMultiplier = 2.2, Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = true },
        new PetTierConfig { Tier = 3, MinPetValue = 280, MinOwnedPets = 8, Range = 65, SpeedMultiplier = 3.0, Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = true, Scarabs = true, Fragments = true, SpecialCurrency = true, Maps = true },
        new PetTierConfig { Tier = 4, MinPetValue = 450, MinOwnedPets = 18, Range = 85, SpeedMultiplier = 4.5, AllowInstant = true, Gold = true, BasicCurrency = true, Splinters = true, Essences = true, DivinationCards = true, Scarabs = true, Fragments = true, SpecialCurrency = true, Maps = true, Uniques = true },
    ];
}

/// <summary>
/// Auto-loot and auto-deposit profile for a specific pet tier (T0..T6) or explicit NoPet / FreeMode (Tier == null).
/// </summary>
public sealed record PetLootProfile
{
    /// <summary>0..6 for T0..T6, or null for NoPet / FreeMode. Never uses 0 for NoPet.</summary>
    public int? Tier { get; init; }
    /// <summary>Independent minimum pet price (Value) for this tier (T0..T6). Sentinel -1 when omitted in older JSON.</summary>
    public int MinPrice { get; init; } = -1;
    public int Range { get; init; } = 35;
    public double SpeedMultiplier { get; init; } = 1.5;
    public bool AllowInstant { get; init; } = false;

    // Loot categories
    public bool Gold { get; init; }
    public bool BasicCurrency { get; init; }
    public bool Splinters { get; init; }
    public bool Essences { get; init; }
    public bool DivinationCards { get; init; }
    public bool Scarabs { get; init; }
    public bool Fragments { get; init; }
    /// <summary>Fossils, Oils, Catalysts, Delirium Orbs, Lifeforce, etc.</summary>
    public bool SpecialCurrency { get; init; }
    public bool Maps { get; init; }
    public bool Uniques { get; init; }
    public bool RareJewels { get; init; }

    /// <summary>Per-tier auto-deposit settings (null when omitted in older JSON, normalized to tier defaults).</summary>
    public PetAutoDepositProfile? AutoDeposit { get; init; }

    [JsonIgnore]
    public PetAutoDepositProfile EffectiveAutoDeposit => AutoDeposit ?? PetAutoDepositProfile.Disabled();

    [JsonIgnore]
    public bool AnyCategoryEnabled =>
        Gold || BasicCurrency || Splinters || Essences || DivinationCards
        || Scarabs || Fragments || SpecialCurrency || Maps || Uniques || RareJewels;
}

/// <summary>Legacy v1 pet tier record retained strictly for deserializing pre-v2 configs, presets, and revisions.</summary>
public sealed record PetTierConfig
{
    public int Tier { get; init; }
    public int MinPetValue { get; init; }
    public int MinOwnedPets { get; init; }
    public int Range { get; init; } = 35;
    public double SpeedMultiplier { get; init; } = 1.5;
    public bool AllowInstant { get; init; } = false;

    public bool Gold { get; init; }
    public bool BasicCurrency { get; init; }
    public bool Splinters { get; init; }
    public bool Essences { get; init; }
    public bool DivinationCards { get; init; }
    public bool Scarabs { get; init; }
    public bool Fragments { get; init; }
    public bool SpecialCurrency { get; init; }
    public bool Maps { get; init; }
    public bool Uniques { get; init; }
    public bool RareJewels { get; init; }
}

/// <summary>Per-account unlocked cosmetics save (compatible with cosmeticdrops format).</summary>
public sealed class AccountCosmeticSave
{
    internal int? OwnedPetCount; // guarded by lock(save), never serialized
    internal HashSet<uint>? ConsumedBoxRecordIds; // guarded by lock(save), never serialized
    public HashSet<uint> Cosmetics { get; set; } = [];
    public HashSet<int> Hideouts { get; set; } = [];
    public Dictionary<uint, int> Counts { get; set; } = [];
}

/// <summary>Per-account personal pet loot filter and auto-deposit preferences (stored separately from cosmetic unlocks).</summary>
public sealed class AccountPetPrefs
{
    public bool Enabled { get; set; } = true;
    public bool AutoDepositOptIn { get; set; } = false;
    public bool? PickupScrolls { get; set; } = null; // null = follow server IgnoreScrollsByDefault
    public bool? PreferInstant { get; set; } = null; // null = follow server/tier default
    public int? MaxRange { get; set; } = null; // optional player cap within tier range
    /// <summary>Categories explicitly disabled by the player (e.g. "gold", "basic_currency", "maps", "uniques").</summary>
    public HashSet<string> DisabledCategories { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
