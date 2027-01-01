using System.Text;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record FatedUniqueCatalogEntry(
    string Id,
    string Name,
    string BaseUniqueName,
    string BaseTypeId,
    string BaseTypeName,
    int RequiredLevel,
    double DefaultWeight,
    int DefaultGoldPrice,
    UniqueCatalog.Definition Definition);

public sealed record CadiroRegularUniqueEntry(
    string Key,
    string Name,
    string BaseTypeId,
    string BaseTypeName,
    string Tier,
    double BaseWeight,
    UniqueCatalog.Definition Definition);

public sealed record CadiroCurrencyOfferEntry(
    string Id,
    string BaseTypeId,
    string Name,
    int StackSize,
    double DefaultWeight,
    int DefaultGoldPrice);

/// <summary>
/// Read-only catalog for Cadiro Perandus offers and retired Fated Uniques,
/// validated at load time against the live ItemCatalog, UniqueCatalog, and client.db/world.db tables.
/// </summary>
public sealed class CadiroFatedCatalogBridge
{
    public const string CadiroNpcId = "Metadata/NPC/League/Perandus/Cadiro";

    /// <summary>
    /// Dynamically resolves the current live <see cref="UniqueCatalog.Definition"/> (including active
    /// Unique Balance overrides and revision rollbacks) instead of relying on a startup-cached snapshot.
    /// </summary>
    public static UniqueCatalog.Definition ResolveLiveDefinition(
        UniqueCatalog uniqueCatalog,
        string name,
        string baseTypeId,
        UniqueCatalog.Definition fallback)
    {
        return uniqueCatalog.Find(name, baseTypeId)
            ?? uniqueCatalog.Find(name)
            ?? fallback;
    }

    static readonly string[] CandidateGuardIds =
    [
        "Metadata/Monsters/Perandus/PerandusGuardMapBoss1IvoryTempleStandalone",
        "Metadata/Monsters/Perandus/PerandusGuardMapBoss2IvoryTempleStandalone",
        "Metadata/Monsters/Perandus/PerandusGuardMapBoss3IvoryTempleStandalone",
        "Metadata/Monsters/Perandus/PerandusGuardMapBoss5IvoryTempleStandalone_",
        "Metadata/Monsters/Perandus/PerandusGuardMapBoss6IvoryTempleStandalone",
        "Metadata/Monsters/Perandus/PerandusGuardMapBoss7IvoryTempleStandalone",
    ];

    static readonly string[] CandidateGoldChestIds =
    [
        "Metadata/Chests/VaultTreasurePile",
        "Metadata/Chests/BootyChest",
    ];

    // Classic retired Fated Uniques (encounter_only=1 in world.db, excluded from boss drop pools).
    // Every entry is validated at startup by materializing a real Item via UniqueCatalog.Create.
    static readonly (string Name, string BaseUniqueName, int DefaultGoldPrice)[] ClassicFatedSpecs =
    [
        ("Amplification Rod", "Reverberation Rod", 9_000),
        ("Asenath's Chant", "Asenath's Mark", 38_000),
        ("Cameria's Avarice", "Cameria's Maul", 16_000),
        ("Chaber Cairn", "Chober Chaber", 14_000),
        ("Corona Solaris", "Eclipse Solaris", 15_000),
        ("Cragfall", "Craghead", 6_500),
        ("Crystal Vault", "Icetomb", 14_000),
        ("Death's Opus", "Death's Harp", 28_000),
        ("Deidbellow", "Deidbell", 10_000),
        ("Doedre's Malevolence", "Doedre's Tenure", 15_000),
        ("Doomfletch's Prism", "Doomfletch", 26_000),
        ("Dreadbeak", "Redbeak", 12_000),
        ("Dreadsurge", "Dreadarc", 14_000),
        ("Duskblight", "Dusktoe", 9_500),
        ("Ezomyte Hold", "Ezomyte Peak", 7_500),
        ("Fox's Fortune", "Foxshade", 24_000),
        ("Frostferno", "Heatshiver", 34_000),
        ("Geofri's Devotion", "Geofri's Baptism", 18_000),
        ("Geofri's Legacy", "Geofri's Crest", 20_000),
        ("Greedtrap", "Wondertrap", 12_000),
        ("Hrimburn", "Hrimsorrow", 13_000),
        ("Hrimnor's Dirge", "Hrimnor's Hymn", 11_000),
        ("Hyrri's Demise", "Hyrri's Bite", 32_000),
        ("Kaltensoul", "Kaltenhalt", 9_500),
        ("Kaom's Way", "Kaom's Sign", 42_000),
        ("Karui Charge", "Karui Ward", 14_000),
        ("Malachai's Awakening", "Malachai's Simula", 22_000),
        ("Martyr's Crown", "Crown of Thorns", 14_000),
        ("Mirebough", "Fencoil", 8_500),
        ("Ngamahu Tiki", "Araku Tiki", 10_000),
        ("Panquetzaliztli", "Quecholli", 13_000),
        ("Queen's Escape", "Queen's Decree", 18_000),
        ("Realm Ender", "Realmshaper", 16_000),
        ("Sanguine Gambol", "Goredrill", 11_000),
        ("Shavronne's Gambit", "Shavronne's Pace", 11_000),
        ("Silverbough", "Silverbranch", 12_000),
        ("Sunspite", "Sundance", 9_000),
        ("The Cauteriser", "Limbsplit", 14_000),
        ("The Dancing Duo", "The Dancing Dervish", 30_000),
        ("The Effigon", "The Ignomon", 24_000),
        ("The Gryphon", "The Screaming Eagle", 10_000),
        ("The Nomad", "The Magnate", 18_000),
        ("The Oak", "Springleaf", 13_000),
        ("The Signal Fire", "Blackgleam", 22_000),
        ("The Stormwall", "The Stormheart", 17_000),
        ("The Tactician", "The Magnate", 18_000),
        ("The Tempest", "Storm Cloud", 28_000),
        ("Thirst for Horrors", "Chalice of Horrors", 8_500),
        ("Timetwist", "Timeclasp", 26_000),
        ("Voidheart", "Blackheart", 22_000),
        ("Wall of Brambles", "Bramblejack", 12_000),
        ("Whakatutuki o Matua", "Matua Tupuna", 14_000),
        ("Wildwrap", "Briskwrap", 16_000),
        ("Windshriek", "Windscream", 24_000),
    ];

    static readonly (string Id, string BaseTypeId, int StackSize, double Weight, int GoldPrice)[] CurrencySpecs =
    [
        ("chaos_10", "Metadata/Items/Currency/CurrencyRerollRare", 10, 26.0, 12_000),
        ("chaos_5", "Metadata/Items/Currency/CurrencyRerollRare", 5, 22.0, 6_500),
        ("divine_1", "Metadata/Items/Currency/CurrencyModValues", 1, 2.5, 165_000),
        ("exalted_1", "Metadata/Items/Currency/CurrencyAddModToRare", 1, 7.0, 24_000),
        ("vaal_10", "Metadata/Items/Currency/CurrencyCorrupt", 10, 14.0, 9_500),
        ("regal_10", "Metadata/Items/Currency/CurrencyUpgradeMagicToRare", 10, 14.0, 8_500),
        ("scouring_15", "Metadata/Items/Currency/CurrencyConvertToNormal", 15, 15.0, 7_500),
        ("regret_10", "Metadata/Items/Currency/CurrencyPassiveRefund", 10, 14.0, 9_000),
        ("fusing_20", "Metadata/Items/Currency/CurrencyRerollSocketLinks", 20, 18.0, 8_000),
        ("chromatic_25", "Metadata/Items/Currency/CurrencyRerollSocketColours", 25, 16.0, 6_000),
        ("jeweller_25", "Metadata/Items/Currency/CurrencyRerollSocketNumbers", 25, 16.0, 5_500),
        ("alchemy_15", "Metadata/Items/Currency/CurrencyUpgradeToRare", 15, 16.0, 6_500),
        ("gcp_5", "Metadata/Items/Currency/CurrencyGemQuality", 5, 10.0, 14_000),
        ("chisel_10", "Metadata/Items/Currency/CurrencyMapQuality", 10, 12.0, 10_000),
        ("annul_1", "Metadata/Items/Currency/CurrencyRemoveMod", 1, 5.0, 22_000),
        ("ancient_1", "Metadata/Items/Currency/CurrencyRerollUnique", 1, 4.5, 28_000),
        ("stacked_deck_5", "Metadata/Items/DivinationCards/DivinationCardDeck", 5, 11.0, 14_500),
    ];

    readonly List<FatedUniqueCatalogEntry> _fated = [];
    readonly Dictionary<string, FatedUniqueCatalogEntry> _fatedById = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, FatedUniqueCatalogEntry> _fatedByName = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, List<CadiroRegularUniqueEntry>> _regularByTier = new(StringComparer.OrdinalIgnoreCase);
    readonly List<CadiroCurrencyOfferEntry> _currencies = [];
    readonly List<string> _guardMonsterIds = [];
    readonly List<string> _goldChestIds = [];
    readonly bool _cadiroNpcAvailable;
    readonly bool _goldCurrencyAvailable;
    readonly uint _goldTypeHash;

    public CadiroFatedCatalogBridge(
        LootCatalogBridge? lootCatalog = null,
        ItemCatalog? items = null,
        UniqueCatalog? uniques = null)
    {
        var itemCatalog = items ?? Program.Items;
        var uniqueCatalog = uniques ?? (itemCatalog is not null ? new UniqueCatalog(itemCatalog) : null);

        foreach (string tier in CadiroFatedConfig.ValidTiers)
            _regularByTier[tier] = [];

        if (itemCatalog is not null && itemCatalog.ById(ItemDrops.GoldId) is { Supported: true } goldType)
        {
            _goldCurrencyAvailable = true;
            _goldTypeHash = goldType.Hash;
        }

        _cadiroNpcAvailable = TryVerifyNpcExists(CadiroNpcId);
        LoadFatedUniques(itemCatalog, uniqueCatalog);
        LoadRegularUniques(lootCatalog, itemCatalog, uniqueCatalog);
        LoadCurrencies(itemCatalog);
        LoadPerandusEntities();
    }

    public IReadOnlyList<FatedUniqueCatalogEntry> FatedUniques => _fated;
    public IReadOnlyList<CadiroCurrencyOfferEntry> CurrencyOffers => _currencies;
    public IReadOnlyList<string> GuardMonsterIds => _guardMonsterIds;
    public IReadOnlyList<string> GoldChestIds => _goldChestIds;
    public bool CadiroNpcAvailable => _cadiroNpcAvailable;
    public bool GoldCurrencyAvailable => _goldCurrencyAvailable;
    public uint GoldTypeHash => _goldTypeHash;

    public IReadOnlyList<CadiroRegularUniqueEntry> RegularUniquesForTier(string tier) =>
        _regularByTier.TryGetValue(tier, out var list) ? list : [];

    public Dictionary<string, int> RegularTierCounts()
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string tier in CadiroFatedConfig.ValidTiers)
            counts[tier] = _regularByTier[tier].Count;
        return counts;
    }

    public FatedUniqueCatalogEntry? FindFated(string? idOrName)
    {
        if (string.IsNullOrWhiteSpace(idOrName)) return null;
        string trimmed = idOrName.Trim();
        if (_fatedById.TryGetValue(trimmed, out var byId)) return byId;
        if (_fatedByName.TryGetValue(trimmed, out var byName)) return byName;
        string key = UniqueCatalog.NameKey(trimmed);
        if (_fatedByName.TryGetValue(key, out var byKey)) return byKey;
        return null;
    }

    public FatedUniqueCatalogEntry? SearchFated(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;
        if (FindFated(query) is { } exact) return exact;
        string q = query.Trim();
        return _fated.FirstOrDefault(e =>
            e.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
            || e.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
            || e.BaseUniqueName.Contains(q, StringComparison.OrdinalIgnoreCase));
    }

    public FatedItemRule? TryGetOverride(CadiroFatedConfig cfg, FatedUniqueCatalogEntry entry)
    {
        if (cfg.FatedItemOverrides is null || cfg.FatedItemOverrides.Count == 0)
            return null;
        if (cfg.FatedItemOverrides.TryGetValue(entry.Id, out var byId))
            return byId;
        if (cfg.FatedItemOverrides.TryGetValue(entry.Name, out var byName))
            return byName;
        return null;
    }

    public double EffectiveFatedWeight(CadiroFatedConfig cfg, FatedUniqueCatalogEntry entry)
    {
        var rule = TryGetOverride(cfg, entry);
        double w = rule is not null ? rule.Weight : entry.DefaultWeight;
        return double.IsFinite(w) ? Math.Clamp(w, FatedItemRule.MinWeight, FatedItemRule.MaxWeight) : entry.DefaultWeight;
    }

    public int EffectiveFatedBasePrice(CadiroFatedConfig cfg, FatedUniqueCatalogEntry entry)
    {
        var rule = TryGetOverride(cfg, entry);
        int p = rule?.GoldPrice ?? entry.DefaultGoldPrice;
        return Math.Clamp(p, FatedItemRule.MinGoldPrice, FatedItemRule.MaxGoldPrice);
    }

    // Initial category draw. Later draws reject keys already sold in this stock.
    internal CadiroFatedConfig.OfferWeights OfferPool(CadiroFatedConfig cfg) =>
        !cfg.CadiroEnabled || cfg.MapSpawnChancePct <= 0 ? default :
        CadiroFatedConfig.Weights(cfg, cfg.FatedUniquesEnabled && HasAnyActiveFated(cfg),
            HasAnyActiveRegularTier(cfg), _currencies.Count > 0);

    public bool HasAnyActiveFated(CadiroFatedConfig cfg)
    {
        for (int i = 0; i < _fated.Count; i++)
        {
            if (EffectiveFatedWeight(cfg, _fated[i]) > 0.0)
                return true;
        }
        return false;
    }

    public bool HasAnyActiveRegularTier(CadiroFatedConfig cfg)
    {
        foreach (string tier in CadiroFatedConfig.ValidTiers)
        {
            if (_regularByTier[tier].Count > 0 && cfg.GetTierWeight(tier) > 0.0)
                return true;
        }
        return false;
    }

    public static string MakeFatedId(string name)
    {
        var sb = new StringBuilder(name.Length);
        bool prevDash = false;
        foreach (char ch in name.Trim())
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(char.ToLowerInvariant(ch));
                prevDash = false;
            }
            else if (ch is ' ' or '-' or '_' && !prevDash && sb.Length > 0)
            {
                sb.Append('-');
                prevDash = true;
            }
        }
        while (sb.Length > 0 && sb[^1] == '-') sb.Length--;
        return sb.ToString();
    }

    void LoadFatedUniques(ItemCatalog? itemCatalog, UniqueCatalog? uniqueCatalog)
    {
        if (itemCatalog is null || uniqueCatalog is null) return;
        var testRng = new Random(0x50455241);

        foreach (var (name, baseUnique, defaultPrice) in ClassicFatedSpecs)
        {
            var def = uniqueCatalog.Find(name);
            if (def is null) continue;
            if (itemCatalog.ById(def.BaseTypeId) is not { Supported: true } baseType) continue;

            // Validate real materialization and non-empty modifiers.
            Item? sample = null;
            try { sample = uniqueCatalog.Create(def, testRng); }
            catch { continue; }
            if (sample is null || sample.Rarity != ItemRarity.Unique) continue;
            if (sample.Mods.Count == 0) continue;

            string id = MakeFatedId(def.Name);
            if (string.IsNullOrEmpty(id) || _fatedById.ContainsKey(id)) continue;

            int reqLevel = Math.Max(1, baseType.DropLevel);
            var entry = new FatedUniqueCatalogEntry(
                Id: id,
                Name: def.Name,
                BaseUniqueName: baseUnique,
                BaseTypeId: def.BaseTypeId,
                BaseTypeName: string.IsNullOrWhiteSpace(baseType.Name) ? def.BaseTypeId : baseType.Name,
                RequiredLevel: reqLevel,
                DefaultWeight: FatedItemRule.DefaultWeight,
                DefaultGoldPrice: defaultPrice,
                Definition: def);

            _fated.Add(entry);
            _fatedById[entry.Id] = entry;
            _fatedByName[entry.Name] = entry;
            _fatedByName[UniqueCatalog.NameKey(entry.Name)] = entry;
        }
    }

    void LoadRegularUniques(LootCatalogBridge? lootCatalog, ItemCatalog? itemCatalog, UniqueCatalog? uniqueCatalog)
    {
        if (itemCatalog is null || uniqueCatalog is null) return;

        if (lootCatalog is not null && lootCatalog.Uniques.Count > 0)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var u in lootCatalog.Uniques)
            {
                if (u.EncounterOnly || u.BaseWeight <= 0) continue;
                if (_fatedByName.ContainsKey(u.Name) || _fatedByName.ContainsKey(UniqueCatalog.NameKey(u.Name))) continue;
                if (!seen.Add(u.Key)) continue;

                var def = uniqueCatalog.Find(u.Name, u.BaseTypeId) ?? uniqueCatalog.Find(u.Name);
                if (def is null || def.EncounterOnly) continue;
                if (itemCatalog.ById(def.BaseTypeId) is not { Supported: true } baseType) continue;

                string rawTier = LootCatalogBridge.TierOf(u.BaseWeight) ?? "T5";
                string tier = rawTier == "T6" ? "T5" : rawTier;
                if (!_regularByTier.TryGetValue(tier, out var bucket))
                    bucket = _regularByTier["T5"];

                bucket.Add(new CadiroRegularUniqueEntry(
                    Key: u.Key,
                    Name: def.Name,
                    BaseTypeId: def.BaseTypeId,
                    BaseTypeName: string.IsNullOrWhiteSpace(baseType.Name) ? u.BaseName : baseType.Name,
                    Tier: tier,
                    BaseWeight: u.BaseWeight,
                    Definition: def));
            }
            return;
        }

        // Fallback when LootCatalogBridge is not passed (e.g. isolated unit tests).
        var drops = new ItemDrops(itemCatalog);
        foreach (var def in uniqueCatalog.All)
        {
            if (def.EncounterOnly) continue;
            if (_fatedByName.ContainsKey(def.Name) || _fatedByName.ContainsKey(UniqueCatalog.NameKey(def.Name))) continue;
            if (itemCatalog.ById(def.BaseTypeId) is not { Supported: true } baseType) continue;

            double weight = drops.UniqueWeight(def.Name);
            if (weight <= 0) continue;
            string rawTier = LootCatalogBridge.TierOf(weight) ?? "T5";
            string tier = rawTier == "T6" ? "T5" : rawTier;
            if (!_regularByTier.TryGetValue(tier, out var bucket))
                bucket = _regularByTier["T5"];

            bucket.Add(new CadiroRegularUniqueEntry(
                Key: UniqueCatalogBridge.MakeKey(def.Name, def.BaseTypeId),
                Name: def.Name,
                BaseTypeId: def.BaseTypeId,
                BaseTypeName: string.IsNullOrWhiteSpace(baseType.Name) ? def.BaseTypeId : baseType.Name,
                Tier: tier,
                BaseWeight: weight,
                Definition: def));
        }
    }

    void LoadCurrencies(ItemCatalog? itemCatalog)
    {
        if (itemCatalog is null) return;
        foreach (var (id, baseTypeId, stackSize, weight, goldPrice) in CurrencySpecs)
        {
            if (itemCatalog.ById(baseTypeId) is not { Supported: true } baseType) continue;
            int clampedStack = Math.Clamp(stackSize, 1, Math.Max(1, (int)baseType.MaxStack));
            _currencies.Add(new CadiroCurrencyOfferEntry(
                Id: id,
                BaseTypeId: baseType.Id,
                Name: string.IsNullOrWhiteSpace(baseType.Name) ? id : baseType.Name,
                StackSize: clampedStack,
                DefaultWeight: weight,
                DefaultGoldPrice: goldPrice));
        }
    }

    void LoadPerandusEntities()
    {
        try
        {
            if (ClientTables.Has("MonsterVarieties"))
            {
                var available = new HashSet<string>(StringComparer.Ordinal);
                foreach (var row in ClientTables.Table("MonsterVarieties"))
                {
                    if (row.Text("Id") is { Length: > 0 } id)
                        available.Add(id);
                }
                foreach (string candidate in CandidateGuardIds)
                {
                    if (available.Contains(candidate))
                        _guardMonsterIds.Add(candidate);
                }
            }
        }
        catch { }

        try
        {
            foreach (string candidate in CandidateGoldChestIds)
            {
                if (QuestObjectTypes.Find(candidate) is { } info && QuestObject.CanSerialize(info.Components))
                    _goldChestIds.Add(candidate);
            }
        }
        catch { }
    }

    static bool TryVerifyNpcExists(string npcId)
    {
        try
        {
            if (!ClientTables.Has("NPCs")) return false;
            foreach (var row in ClientTables.Table("NPCs"))
            {
                if (string.Equals(row.Text("Id"), npcId, StringComparison.Ordinal))
                    return true;
            }
        }
        catch { }
        return false;
    }
}
