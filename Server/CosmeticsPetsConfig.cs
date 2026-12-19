using System.Text.Json.Serialization;

namespace BalanceStudio;

/// <summary>
/// Unified configuration for Tab 9: Cosmetics & Pets (Cosmetic Drops + Smart Pet Auto-Loot).
/// Stored atomically in data/mods/balance-studio-cosmetics.json.
/// Both modules are OFF by default (no-op until enabled by admin), with sensible defaults pre-populated.
/// </summary>
public sealed record CosmeticsPetsConfig
{
    public CosmeticDropsConfig Drops { get; init; } = new();
    public PetAutoLootConfig Pets { get; init; } = new();

    [JsonIgnore]
    public bool AnyActive => (Drops?.Enabled ?? false) || (Pets?.Enabled ?? false);
}

public sealed record CosmeticDropsConfig
{
    public bool Enabled { get; init; } = false;
    /// <summary>"hybrid" | "target" | "box"</summary>
    public string Mode { get; init; } = "hybrid";
    public bool ScaleWithIiq { get; init; } = true;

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

public sealed record PetAutoLootConfig
{
    public bool Enabled { get; init; } = false;
    /// <summary>"tiered" | "free"</summary>
    public string ProgressionMode { get; init; } = "tiered";
    /// <summary>"walk" | "instant"</summary>
    public string PickupMode { get; init; } = "walk";
    public bool AllowPlayerInstantToggle { get; init; } = false;
    public bool ParallelDualPets { get; init; } = true;
    public bool IgnoreScrollsByDefault { get; init; } = true;

    // Thematic league bonus when equipped pet belongs to a league/boss source in cosmetics.json
    public bool ThematicBonusEnabled { get; init; } = true;
    public double ThematicRangeBonusPct { get; init; } = 25.0;
    public double ThematicSpeedBonusPct { get; init; } = 35.0;

    // Free mode settings (used when ProgressionMode == "free" and at least 1 pet is equipped)
    public PetTierConfig FreeMode { get; init; } = new()
    {
        Tier = 1,
        MinPetValue = 0,
        MinOwnedPets = 0,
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
    };

    // Tiered progression (Tiers 0..4)
    public List<PetTierConfig> Tiers { get; init; } = DefaultTiers();

    public static List<PetTierConfig> DefaultTiers() =>
    [
        new PetTierConfig
        {
            Tier = 0,
            MinPetValue = 0,
            MinOwnedPets = 0,
            Range = 20,
            SpeedMultiplier = 1.0,
            AllowInstant = false,
            Gold = false,
            BasicCurrency = false,
            Splinters = false,
            Essences = false,
            DivinationCards = false,
            Scarabs = false,
            Fragments = false,
            SpecialCurrency = false,
            Maps = false,
            Uniques = false,
            RareJewels = false,
        },
        new PetTierConfig
        {
            Tier = 1,
            MinPetValue = 0,
            MinOwnedPets = 0,
            Range = 35,
            SpeedMultiplier = 1.5,
            AllowInstant = false,
            Gold = true,
            BasicCurrency = true,
            Splinters = false,
            Essences = false,
            DivinationCards = false,
            Scarabs = false,
            Fragments = false,
            SpecialCurrency = false,
            Maps = false,
            Uniques = false,
            RareJewels = false,
        },
        new PetTierConfig
        {
            Tier = 2,
            MinPetValue = 160,
            MinOwnedPets = 3,
            Range = 50,
            SpeedMultiplier = 2.2,
            AllowInstant = false,
            Gold = true,
            BasicCurrency = true,
            Splinters = true,
            Essences = true,
            DivinationCards = true,
            Scarabs = false,
            Fragments = false,
            SpecialCurrency = false,
            Maps = false,
            Uniques = false,
            RareJewels = false,
        },
        new PetTierConfig
        {
            Tier = 3,
            MinPetValue = 280,
            MinOwnedPets = 8,
            Range = 65,
            SpeedMultiplier = 3.0,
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
        },
        new PetTierConfig
        {
            Tier = 4,
            MinPetValue = 450,
            MinOwnedPets = 18,
            Range = 85,
            SpeedMultiplier = 4.5,
            AllowInstant = true,
            Gold = true,
            BasicCurrency = true,
            Splinters = true,
            Essences = true,
            DivinationCards = true,
            Scarabs = true,
            Fragments = true,
            SpecialCurrency = true,
            Maps = true,
            Uniques = true,
            RareJewels = false,
        },
    ];
}

public sealed record PetTierConfig
{
    public int Tier { get; init; }
    /// <summary>Minimum shop price (Value) of the best equipped pet to qualify for this tier.</summary>
    public int MinPetValue { get; init; }
    /// <summary>Alternative threshold: minimum total owned pets on the account to qualify for this tier.</summary>
    public int MinOwnedPets { get; init; }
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

    [JsonIgnore]
    public bool AnyCategoryEnabled =>
        Gold || BasicCurrency || Splinters || Essences || DivinationCards
        || Scarabs || Fragments || SpecialCurrency || Maps || Uniques || RareJewels;
}

/// <summary>Per-account unlocked cosmetics save (compatible with cosmeticdrops format).</summary>
public sealed class AccountCosmeticSave
{
    internal int? OwnedPetCount; // guarded by lock(save), never serialized
    public HashSet<uint> Cosmetics { get; set; } = [];
    public HashSet<int> Hideouts { get; set; } = [];
    public Dictionary<uint, int> Counts { get; set; } = [];
}

/// <summary>Per-account personal pet loot filter preferences (stored separately from cosmetic unlocks).</summary>
public sealed class AccountPetPrefs
{
    public bool Enabled { get; set; } = true;
    public bool? PickupScrolls { get; set; } = null; // null = follow server IgnoreScrollsByDefault
    public bool? PreferInstant { get; set; } = null; // null = follow server/tier default
    public int? MaxRange { get; set; } = null; // optional player cap within tier range
    /// <summary>Categories explicitly disabled by the player (e.g. "gold", "basic_currency", "maps", "uniques").</summary>
    public HashSet<string> DisabledCategories { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
