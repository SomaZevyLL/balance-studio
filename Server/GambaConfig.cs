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

public sealed record GambaBalanceConfig
{
    // General settings and individual weights have separate save actions.
    // Only a dry run may supply a partial patch on top of the saved rows.
    internal GambaBalanceConfig WithForm(GambaBalanceConfig form, bool preview = false)
    {
        Dictionary<string, double> Merge(Dictionary<string, double> saved, Dictionary<string, double>? patch)
        {
            if (!preview || patch is not { Count: > 0 }) return saved;
            var copy = new Dictionary<string, double>(saved, saved.Comparer);
            foreach (var (key, value) in patch) copy[key] = value;
            return copy;
        }

        return new()
        {
            PriceByCharacterLevel = form.PriceByCharacterLevel,
            Chance = (form.Chance ?? Chance) with { UniqueWeights = Merge(Chance.UniqueWeights, form.Chance?.UniqueWeights) },
            Ancient = (form.Ancient ?? Ancient) with { UniqueWeights = Merge(Ancient.UniqueWeights, form.Ancient?.UniqueWeights) },
            Voidborn = (form.Voidborn ?? Voidborn) with { UniqueWeights = Merge(Voidborn.UniqueWeights, form.Voidborn?.UniqueWeights) },
            StackedDeck = (form.StackedDeck ?? StackedDeck) with { CardWeights = Merge(StackedDeck.CardWeights, form.StackedDeck?.CardWeights) },
        };
    }

    /// <summary>When true, prices core NPC gamble offers by the current character's level instead of the league-wide floor.</summary>
    public bool PriceByCharacterLevel { get; init; } = false;

    public ChanceGambaConfig Chance { get; init; } = new();
    public AncientGambaConfig Ancient { get; init; } = new();
    public VoidbornGambaConfig Voidborn { get; init; } = new();
    public StackedDeckGambaConfig StackedDeck { get; init; } = new();

    [JsonIgnore]
    public bool IsEmpty =>
        !PriceByCharacterLevel
        && (Chance is null || Chance.IsDefault)
        && (Ancient is null || Ancient.IsDefault)
        && (Voidborn is null || Voidborn.IsDefault)
        && (StackedDeck is null || StackedDeck.IsDefault);

    [JsonIgnore]
    public bool AnyActive =>
        PriceByCharacterLevel
        || (Chance is not null && !Chance.IsDefault)
        || (Ancient is not null && !Ancient.IsDefault)
        || (Voidborn is not null && Voidborn.IsActive)
        || (StackedDeck is not null && StackedDeck.IsActive);
}
