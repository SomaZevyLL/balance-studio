using System.Text.Json.Serialization;

namespace BalanceStudio;

public sealed record ChanceGambaConfig
{
    /// <summary>Base probability (%) of turning a Normal base into a Unique (server baseline, range 0..100).</summary>
    public double BaseUniqueChancePct { get; init; } = ServerChancePct;
    public static double ServerChancePct => SystemSettings.Default.ChanceOrbBaseUniqueChancePct;

    public double Probability(double totalWeight, double cap) => Math.Clamp(BaseUniqueChancePct / 100.0
        * Math.Clamp(totalWeight / (cap > 0 ? cap : ItemDrops.DefaultUniquePoolWeightCap), 0, 1), 0, 1);

    /// <summary>When true, multiplies stock weights by active global unique weights and RareUniques tier boost from the Loot tab.</summary>
    public bool UseLootWeights { get; init; } = false;

    /// <summary>Quick multiplier for rare T0/T1 chanceable uniques (by stock drop weight threshold).</summary>
    public TierBoostRule RareUniques { get; init; } = new(0.02, 1.0);

    /// <summary>Per-unique weight multiplier for Orb of Chance (UniqueCatalog.NameKey(name) -> factor in [0, 1_000_000]; 0 = disabled).</summary>
    public Dictionary<string, double> UniqueWeights { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsDefault =>
        Math.Abs(BaseUniqueChancePct - ServerChancePct) < 1e-6
        && !UseLootWeights
        && (RareUniques is null || !RareUniques.IsActive)
        && (UniqueWeights is null || UniqueWeights.Count == 0);
}

public sealed record AncientGambaConfig
{
    /// <summary>When true, multiplies stock weights by active global unique weights and RareUniques tier boost from the Loot tab.</summary>
    public bool UseLootWeights { get; init; } = false;

    /// <summary>Quick multiplier for rare T0/T1 uniques in Ancient Orb pool.</summary>
    public TierBoostRule RareUniques { get; init; } = new(0.02, 1.0);

    /// <summary>Per-unique weight multiplier for Ancient Orb (UniqueCatalog.NameKey(name) -> factor in [0, 1_000_000]; 0 = excluded).</summary>
    public Dictionary<string, double> UniqueWeights { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsDefault =>
        !UseLootWeights
        && (RareUniques is null || !RareUniques.IsActive)
        && (UniqueWeights is null || UniqueWeights.Count == 0);
}

public sealed record VoidbornGambaConfig
{
    /// <summary>Master toggle for custom Voidborn Reliquary weights (off by default).</summary>
    public bool Enabled { get; init; } = false;

    /// <summary>Quick multiplier for rare foil uniques by total stock reliquary weight threshold.</summary>
    public TierBoostRule RareUniques { get; init; } = new(0.05, 1.0);

    /// <summary>Per-unique weight multiplier for Voidborn Reliquary (reward name -> factor in [0, 1_000_000]; 0 = excluded).</summary>
    public Dictionary<string, double> UniqueWeights { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && (RareUniques is null || !RareUniques.IsActive)
        && (UniqueWeights is null || UniqueWeights.Count == 0);

    [JsonIgnore]
    public bool IsActive =>
        Enabled
        && ((RareUniques is not null && RareUniques.IsActive)
            || (UniqueWeights is not null && UniqueWeights.Count > 0));
}

public sealed record StackedDeckGambaConfig
{
    /// <summary>Master toggle for custom Stacked Deck card weights (off by default).</summary>
    public bool Enabled { get; init; } = false;

    /// <summary>When true, multiplies stock card weights by active card weights and RareCards tier boost from the Loot tab.</summary>
    public bool UseLootWeights { get; init; } = false;

    /// <summary>Quick multiplier for rare divination cards (by stock weight threshold).</summary>
    public TierBoostRule RareCards { get; init; } = new(100.0, 1.0);

    /// <summary>Per-card weight multiplier for Stacked Deck (BaseItemTypes.Id -> factor in [0, 1_000_000]; 0 = excluded).</summary>
    public Dictionary<string, double> CardWeights { get; init; } = new(StringComparer.Ordinal);

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && !UseLootWeights
        && (RareCards is null || !RareCards.IsActive)
        && (CardWeights is null || CardWeights.Count == 0);

    [JsonIgnore]
    public bool IsActive =>
        Enabled
        && (UseLootWeights
            || (RareCards is not null && RareCards.IsActive)
            || (CardWeights is not null && CardWeights.Count > 0));
}

public sealed record ValdoGambaConfig
{
    public const int DefaultMapModsMin = 4;
    public const int DefaultMapModsMax = 7;
    public const double DefaultVoidMapChancePct = 25.0;
    public const double DefaultRareThreshold = 0.05;

    /// <summary>Master toggle for custom Valdo's Puzzle Box rules (off by default — pure vanilla when disabled).</summary>
    public bool Enabled { get; init; } = false;

    /// <summary>When true, multiplies stock Valdo outcome weights by global unique weights and RareUniques tier boost from the Loot tab (never bossTables).</summary>
    public bool UseLootWeights { get; init; } = false;

    /// <summary>Minimum number of Valdo map modifiers rolled (synced to valdo_map_mods_min).</summary>
    public int MapModsMin { get; init; } = DefaultMapModsMin;

    /// <summary>Maximum number of Valdo map modifiers rolled (synced to valdo_map_mods_max).</summary>
    public int MapModsMax { get; init; } = DefaultMapModsMax;

    /// <summary>Chance (%) for a Valdo map to include the Void modifier (synced to valdo_void_map_chance_pct).</summary>
    public double VoidMapChancePct { get; init; } = DefaultVoidMapChancePct;

    /// <summary>Optional foil style override (0 = keep stock outcome foil; 7..12 = force RelicItemEffectVariations row).</summary>
    public int FoilOverride { get; init; } = 0;

    /// <summary>Quick multiplier for rare T0/T1 Valdo rewards by total stock reward weight threshold.</summary>
    public TierBoostRule RareRewards { get; init; } = new(DefaultRareThreshold, 1.0);

    /// <summary>Per-reward weight multiplier (reward name or class variant like "Forbidden Flame (Witch)" -> factor in [0, 1_000_000]; 0 = banned).</summary>
    public Dictionary<string, double> RewardWeights { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Per-mod weight multiplier for valdo_map_mods (mod_id -> factor in [0, 1_000_000]; 0 = disabled).</summary>
    public Dictionary<string, double> MapModWeights { get; init; } = new(StringComparer.Ordinal);

    [JsonIgnore]
    public bool HasMapSettingOverrides =>
        MapModsMin != DefaultMapModsMin
        || MapModsMax != DefaultMapModsMax
        || Math.Abs(VoidMapChancePct - DefaultVoidMapChancePct) > 1e-6
        || FoilOverride != 0;

    [JsonIgnore]
    public bool IsDefault =>
        !Enabled
        && !UseLootWeights
        && !HasMapSettingOverrides
        && (RareRewards is null || !RareRewards.IsActive)
        && (RewardWeights is null || RewardWeights.Count == 0)
        && (MapModWeights is null || MapModWeights.Count == 0);

    [JsonIgnore]
    public bool IsActive =>
        Enabled
        && (UseLootWeights
            || HasMapSettingOverrides
            || (RareRewards is not null && RareRewards.IsActive)
            || (RewardWeights is not null && RewardWeights.Count > 0)
            || (MapModWeights is not null && MapModWeights.Count > 0));
}

public sealed record GambaBalanceConfig
{
    // General settings and individual weights have separate save actions.
    // Only a dry run may supply a partial patch on top of the saved rows.
    internal GambaBalanceConfig WithForm(GambaBalanceConfig form, bool preview = false)
    {
        Dictionary<string, double> Merge(Dictionary<string, double>? saved, Dictionary<string, double>? patch)
        {
            var baseMap = saved ?? new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            if (!preview || patch is not { Count: > 0 }) return baseMap;
            var copy = new Dictionary<string, double>(baseMap, baseMap.Comparer);
            foreach (var (key, value) in patch) copy[key] = value;
            return copy;
        }

        var curChance = Chance ?? new ChanceGambaConfig();
        var curAncient = Ancient ?? new AncientGambaConfig();
        var curVoidborn = Voidborn ?? new VoidbornGambaConfig();
        var curStacked = StackedDeck ?? new StackedDeckGambaConfig();
        var curValdo = Valdo ?? new ValdoGambaConfig();

        return new()
        {
            PriceByCharacterLevel = form.PriceByCharacterLevel,
            Chance = (form.Chance ?? curChance) with { UniqueWeights = Merge(curChance.UniqueWeights, form.Chance?.UniqueWeights) },
            Ancient = (form.Ancient ?? curAncient) with { UniqueWeights = Merge(curAncient.UniqueWeights, form.Ancient?.UniqueWeights) },
            Voidborn = (form.Voidborn ?? curVoidborn) with { UniqueWeights = Merge(curVoidborn.UniqueWeights, form.Voidborn?.UniqueWeights) },
            StackedDeck = (form.StackedDeck ?? curStacked) with { CardWeights = Merge(curStacked.CardWeights, form.StackedDeck?.CardWeights) },
            Valdo = (form.Valdo ?? curValdo) with
            {
                RewardWeights = Merge(curValdo.RewardWeights, form.Valdo?.RewardWeights),
                MapModWeights = Merge(curValdo.MapModWeights, form.Valdo?.MapModWeights),
            },
        };
    }

    /// <summary>When true, prices core NPC gamble offers by the current character's level instead of the league-wide floor.</summary>
    public bool PriceByCharacterLevel { get; init; } = false;

    public ChanceGambaConfig Chance { get; init; } = new();
    public AncientGambaConfig Ancient { get; init; } = new();
    public VoidbornGambaConfig Voidborn { get; init; } = new();
    public StackedDeckGambaConfig StackedDeck { get; init; } = new();
    public ValdoGambaConfig Valdo { get; init; } = new();

    [JsonIgnore]
    public bool IsEmpty =>
        !PriceByCharacterLevel
        && (Chance is null || Chance.IsDefault)
        && (Ancient is null || Ancient.IsDefault)
        && (Voidborn is null || Voidborn.IsDefault)
        && (StackedDeck is null || StackedDeck.IsDefault)
        && (Valdo is null || Valdo.IsDefault);

    [JsonIgnore]
    public bool AnyActive =>
        PriceByCharacterLevel
        || (Chance is not null && !Chance.IsDefault)
        || (Ancient is not null && !Ancient.IsDefault)
        || (Voidborn is not null && Voidborn.IsActive)
        || (StackedDeck is not null && StackedDeck.IsActive)
        || (Valdo is not null && Valdo.IsActive);
}
