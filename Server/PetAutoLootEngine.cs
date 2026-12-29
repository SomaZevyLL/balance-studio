using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using GameServer.Modules.CosmeticsAndPets;

namespace BalanceStudio;

public sealed record WornPetInfo(
    byte Slot,
    uint Hash,
    string Name,
    int Value,
    string? Source,
    string? SourceLabel,
    int OwnTier = CosmeticTierUtil.MaxTier);

public sealed record EffectivePetProfile(
    long StateVersion,
    int? OwnTier,
    int? EffectiveTier,
    PetLootProfile EffectiveProfile,
    IReadOnlyList<WornPetInfo> WornPets,
    int MaxPetValue,
    int OwnedPetsCount,
    int EffectiveRange,
    double EffectiveSpeed,
    bool InstantPickup,
    bool IgnoreScrolls,
    bool PlayerEnabled,
    HashSet<string> DisabledCategories,
    HashSet<string> ThematicSources,
    string TierReasonKind = "none",
    int TierMinOwnedPets = 0)
{
    public bool HasPet => OwnTier.HasValue;
    public PetLootProfile TierConfig => EffectiveProfile;
}

/// <summary>
/// Module B: Smart Pet Auto-Loot Engine with unified CosmeticRarityTier (T0..T6) synergy.
/// Separates equipped pet OwnTier (0..6, null if no pet — ready for future P3.2 auto-deposit)
/// from EffectiveProfile (auto-loot profile after optional collection bonus).
/// Never encodes "no pet" as 0 (0 always means T0).
/// </summary>
public sealed class PetAutoLootEngine : IDisposable
{
    public static readonly string[] CategoryKeys =
    [
        "gold", "basic_currency", "splinters", "essences", "divination_cards",
        "scarabs", "fragments", "special_currency", "maps", "uniques", "rare_jewels",
    ];

    static readonly HashSet<string> BasicCurrencyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Scroll of Wisdom", "Portal Scroll",
        "Orb of Transmutation", "Orb of Augmentation", "Orb of Alteration", "Orb of Alchemy",
        "Orb of Chance", "Orb of Scouring", "Orb of Regret", "Orb of Fusing", "Orb of Binding",
        "Chromatic Orb", "Jeweller's Orb", "Armourer's Scrap", "Blacksmith's Whetstone",
        "Glassblower's Bauble", "Gemcutter's Prism", "Cartographer's Chisel",
        "Blessed Orb", "Chaos Orb", "Regal Orb", "Vaal Orb", "Exalted Orb", "Divine Orb",
        "Orb of Annulment", "Mirror of Kalandra", "Ancient Orb", "Harbinger's Orb",
        "Engineer's Orb", "Orb of Horizons", "Orb of Unmaking", "Instilling Orb", "Enkindling Orb",
        "Sacred Orb", "Veiled Orb", "Hinekora's Lock", "Reflecting Mist", "Fracturing Orb",
        "Awakener's Orb", "Maven's Orb", "Orb of Dominance", "Orb of Conflict",
        "Lesser Eldritch Ember", "Greater Eldritch Ember", "Grand Eldritch Ember", "Exceptional Eldritch Ember",
        "Lesser Eldritch Ichor", "Greater Eldritch Ichor", "Grand Eldritch Ichor", "Exceptional Eldritch Ichor",
        "Eldritch Chaos Orb", "Eldritch Exalted Orb", "Eldritch Orb of Annulment",
        "Stacked Deck", "Silver Coin",
    };

    static readonly JsonSerializerOptions PrefsJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    sealed record PetTask(uint ItemId, double Started, double Multiplier, SpawnedPet Pet);

    sealed class RunState
    {
        public readonly SemaphoreSlim Gate = new(1, 1);
        public readonly ConcurrentDictionary<uint, PetTask> PetTasks = new(concurrencyLevel: 1, capacity: 2);
        public readonly Dictionary<uint, double> RetryAfter = [];
        public readonly Dictionary<uint, GroundCandidate> Nearby = [];
        public readonly List<GroundCandidate> Instant = [];
        public readonly List<uint> LivePets = [];
        public readonly HashSet<uint> Claimed = [];
        public readonly List<KeyValuePair<uint, PetTask>> Previous = new(2);
        public EffectivePetProfile? ScannedProfile;
        public int InstantIndex;
        public double Seconds, NextScan;
        public EffectivePetProfile? CachedProfile;
        public long CachedPrefsVersion;
    }

    sealed record GroundCandidate(uint Id, WorldItemObject Item, ItemCatalog.BaseType Type, string Category, bool IsThematic);

    readonly BalanceStudioState _state;
    readonly CosmeticsDropsEngine _drops;
    readonly IModuleLifetime _lifetime;
    readonly Action<string> _log;
    readonly string _prefsFolder;
    readonly ConcurrentDictionary<string, AccountPetPrefs> _prefs = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string, WeakReference<Player>> _onlineByAccount = new(StringComparer.OrdinalIgnoreCase);
    readonly ConditionalWeakTable<Player, RunState> _states = new();
    long _prefsVersion = 1;

    public PetAutoLootEngine(BalanceStudioState state, CosmeticsDropsEngine drops, IModuleLifetime lifetime, Action<string> log)
    {
        _state = state;
        _drops = drops;
        _lifetime = lifetime;
        _log = log;
        _prefsFolder = Path.GetFullPath(Path.Combine("data", "mods", "balance-studio-cosmetics", "pet-prefs"));
        Directory.CreateDirectory(_prefsFolder);
        _drops.AccountCollectionChanged += OnAccountCollectionChanged;
    }

    public PetAutoLootConfig Cfg => _state.Current.Cosmetics.Pets;

    public void Register(string ownerId)
    {
        GameEvents.PlayerEntered.Add(ownerId, player =>
        {
            TrackOnlinePlayer(player);
            return Task.CompletedTask;
        });
        GameEvents.PlayerLeaving.Add(ownerId, (player, _) =>
        {
            var account = CosmeticsDropsEngine.AccountOf(player);
            if (_onlineByAccount.TryGetValue(account, out var wr) &&
                (!wr.TryGetTarget(out var current) || ReferenceEquals(current, player)))
                _onlineByAccount.TryRemove(new(account, wr));
            return Task.CompletedTask;
        });
        foreach (var player in Program.InGame.Keys) TrackOnlinePlayer(player);
        GameEvents.AreaTick.Add(ownerId, GameEvents.Always(TickAsync));
        GameEvents.CosmeticChanged.Add(ownerId, OnCosmeticChangedAsync);
        GameEvents.MovementSpeed.Add(ownerId, OnMovementSpeed);
    }

    public void Dispose()
    {
        _drops.AccountCollectionChanged -= OnAccountCollectionChanged;
    }

    void OnAccountCollectionChanged(string account)
    {
        Interlocked.Increment(ref _prefsVersion);
    }

    Task OnCosmeticChangedAsync(CosmeticChange change)
    {
        if (_states.TryGetValue(change.Player, out var st))
            st.CachedProfile = null;
        return Task.CompletedTask;
    }

    void TrackOnlinePlayer(Player player)
    {
        if (player.Closed) return;
        string acc = CosmeticsDropsEngine.AccountOf(player);
        if (!string.IsNullOrWhiteSpace(acc))
            _onlineByAccount[acc] = new WeakReference<Player>(player);
    }

    public Player? TryGetOnlinePlayer(string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return null;
        string key = account.Trim();
        if (_onlineByAccount.TryGetValue(key, out var wr))
        {
            if (wr.TryGetTarget(out var p) && !p.Closed) return p;
            _onlineByAccount.TryRemove(new(key, wr));
        }
        return null;
    }

    // ---- Player Preferences -------------------------------------------------------------------

    string PrefsFile(string account) => Path.Combine(_prefsFolder, CosmeticsDropsEngine.SanitizeAccount(account) + ".json");

    public AccountPetPrefs PrefsOfAccount(string account)
    {
        string key = string.IsNullOrWhiteSpace(account) ? "_unknown" : account.Trim();
        return _prefs.GetOrAdd(key, acc =>
        {
            string file = PrefsFile(acc);
            try
            {
                if (File.Exists(file) && JsonSerializer.Deserialize<AccountPetPrefs>(File.ReadAllText(file), PrefsJsonOptions) is { } loaded)
                {
                    loaded.DisabledCategories = new HashSet<string>(loaded.DisabledCategories ?? [], StringComparer.OrdinalIgnoreCase);
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                _log($"[pets] failed to load prefs for '{acc}': {ex.Message}");
            }
            return new AccountPetPrefs();
        });
    }

    public AccountPetPrefs PrefsOf(Player player) => PrefsOfAccount(CosmeticsDropsEngine.AccountOf(player));

    public void SavePrefs(Player player, AccountPetPrefs prefs)
    {
        string account = CosmeticsDropsEngine.AccountOf(player);
        lock (prefs) BalanceJsonFile.Write(PrefsFile(account), prefs, PrefsJsonOptions, _log);
        if (_states.TryGetValue(player, out var st)) st.CachedProfile = null;
        Interlocked.Increment(ref _prefsVersion);
    }

    public EffectivePetProfile GetProfile(Player player)
    {
        var st = _states.GetValue(player, _ => new RunState());
        long sv = _state.Version;
        long pv = Volatile.Read(ref _prefsVersion);
        var cached = st.CachedProfile;
        if (cached is not null && cached.StateVersion == sv && st.CachedPrefsVersion == pv)
            return cached;

        var computed = ComputeProfile(player, sv);
        st.CachedProfile = computed;
        st.CachedPrefsVersion = pv;
        return computed;
    }

    static IReadOnlyList<PetLootProfile> SafeProfiles(PetAutoLootConfig cfg) =>
        cfg.Profiles is { Count: CosmeticTierUtil.TierCount } ? cfg.Profiles : PetAutoLootConfig.DefaultProfiles();

    public static (int? EffectiveTier, PetLootProfile Profile, string ReasonKind, int MinOwnedPets) ResolveEffectiveProfile(
        int? ownTier,
        int ownedPets,
        PetAutoLootConfig cfg)
    {
        if (ownTier is not int petTier)
            return (null, cfg.NoPet ?? PetAutoLootConfig.DefaultNoPet(), "none", 0);

        int clampedOwn = Math.Clamp(petTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        if (string.Equals(cfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase))
            return (clampedOwn, cfg.FreeMode ?? PetAutoLootConfig.DefaultFreeMode(), "free", 0);

        var profiles = SafeProfiles(cfg);
        int effectiveTier = clampedOwn;
        string reasonKind = "own_tier";
        int minOwned = 0;

        if (cfg.CollectionBonusEnabled && ownedPets > 0)
        {
            int? collectionBest = null;
            for (int t = CosmeticTierUtil.MinTier; t <= CosmeticTierUtil.MaxTier; t++)
            {
                if (profiles[t].MinOwnedPets > 0 && ownedPets >= profiles[t].MinOwnedPets)
                {
                    collectionBest = t;
                    break; // 0 is highest tier, so first match is the best
                }
            }
            if (collectionBest is int cb)
            {
                if (cb < clampedOwn)
                {
                    effectiveTier = cb;
                    reasonKind = "collection";
                    minOwned = profiles[cb].MinOwnedPets;
                }
                else if (cb == clampedOwn)
                {
                    reasonKind = "both";
                    minOwned = profiles[cb].MinOwnedPets;
                }
            }
        }

        return (effectiveTier, profiles[effectiveTier], reasonKind, minOwned);
    }

    EffectivePetProfile ComputeProfile(Player player, long stateVersion)
    {
        var cfg = Cfg;
        var dropsCfg = _state.Current.Cosmetics.Drops;
        string account = CosmeticsDropsEngine.AccountOf(player);
        var prefs = PrefsOfAccount(account);

        var wornPets = new List<WornPetInfo>(2);
        try
        {
            foreach (var w in Game.WornCosmetics(player))
            {
                if (w.Slot is not (18 or 19)) continue;
                if (w.MtxTypeHash == 0) continue;
                if (_drops.ByHash.TryGetValue(w.MtxTypeHash, out var c))
                {
                    string? src = _drops.SourceOf(c, dropsCfg);
                    string? srcLabel = _drops.SourceById(src)?.Label;
                    int ownTier = _drops.ResolveCosmeticTier(c, dropsCfg).Tier ?? CosmeticTierUtil.MaxTier;
                    wornPets.Add(new WornPetInfo(w.Slot, w.MtxTypeHash, c.Name, c.Value, src, srcLabel, ownTier));
                }
                else
                {
                    int fallbackTier = _drops.ResolvePriceTierValue(100, dropsCfg);
                    wornPets.Add(new WornPetInfo(w.Slot, w.MtxTypeHash, $"Pet #{w.MtxTypeHash:x}", 100, null, null, fallbackTier));
                }
            }
        }
        catch { }

        int maxPetValue = wornPets.Count > 0 ? wornPets.Max(p => p.Value) : 0;
        int? bestWornOwnTier = wornPets.Count > 0 ? wornPets.Min(p => p.OwnTier) : null;
        int ownedPets = dropsCfg.Enabled ? _drops.CountOwnedPets(account) : 0;

        var (effectiveTier, effectiveProfile, tierReasonKind, tierMinOwnedPets) =
            ResolveEffectiveProfile(bestWornOwnTier, ownedPets, cfg);

        int range = effectiveProfile.Range;
        if (prefs.MaxRange is int cap && cap >= 5)
            range = Math.Min(range, cap);
        range = Math.Clamp(range, 5, 120);

        bool instant = UsesInstantPickup(cfg, effectiveProfile, prefs.PreferInstant);
        bool ignoreScrolls = prefs.PickupScrolls.HasValue ? !prefs.PickupScrolls.Value : cfg.IgnoreScrollsByDefault;

        HashSet<string> disabled;
        bool playerEnabled;
        lock (prefs)
        {
            disabled = new HashSet<string>(prefs.DisabledCategories, StringComparer.OrdinalIgnoreCase);
            playerEnabled = prefs.Enabled;
        }

        var thematicSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var wp in wornPets)
            if (!string.IsNullOrWhiteSpace(wp.Source))
                thematicSources.Add(wp.Source!);

        return new EffectivePetProfile(
            stateVersion,
            bestWornOwnTier,
            effectiveTier,
            effectiveProfile,
            wornPets,
            maxPetValue,
            ownedPets,
            range,
            effectiveProfile.SpeedMultiplier,
            instant,
            ignoreScrolls,
            playerEnabled,
            disabled,
            thematicSources,
            tierReasonKind,
            tierMinOwnedPets);
    }

    public int ResolvePetOwnTier(CosmeticEntry pet, CosmeticDropsConfig? dropsCfg = null) =>
        _drops.ResolveCosmeticTier(pet, dropsCfg ?? _state.Current.Cosmetics.Drops).Tier ?? CosmeticTierUtil.MaxTier;

    /// <summary>Computes the unified T0..T6 tier for a shop Value using the configured CosmeticTierSystemConfig.</summary>
    public static int ComputeTierForPrice(int petValue, CosmeticTierSystemConfig? tierSystem = null)
    {
        var tiers = tierSystem?.Tiers is { Count: CosmeticTierUtil.TierCount }
            ? tierSystem.Tiers
            : CosmeticTierSystemConfig.DefaultTiers();
        if (petValue <= 0)
            return Math.Clamp(tierSystem?.PricelessFallbackTier ?? 4, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        for (int i = 0; i < CosmeticTierUtil.TierCount; i++)
            if (petValue >= tiers[i].MinValue) return i;
        return CosmeticTierUtil.MaxTier;
    }

    public static string PetTierName(int? tier, bool russian = true) =>
        CosmeticTierUtil.TierDisplayName(tier, russian);

    public static string FormatTierCategories(PetLootProfile t, bool russian = true)
    {
        var list = new List<string>(11);
        if (t.Gold) list.Add(russian ? "золото" : "gold");
        if (t.BasicCurrency) list.Add(russian ? "валюта" : "basic currency");
        if (t.Splinters) list.Add(russian ? "осколки" : "splinters");
        if (t.Essences) list.Add(russian ? "эссенции" : "essences");
        if (t.DivinationCards) list.Add(russian ? "гад. карты" : "div cards");
        if (t.Scarabs) list.Add(russian ? "скарабы" : "scarabs");
        if (t.Fragments) list.Add(russian ? "фрагменты" : "fragments");
        if (t.SpecialCurrency) list.Add(russian ? "фоссилы/масла/кат." : "special currency");
        if (t.Maps) list.Add(russian ? "карты" : "maps");
        if (t.Uniques) list.Add(russian ? "уники" : "uniques");
        if (t.RareJewels) list.Add(russian ? "редк. самоцветы" : "rare jewels");
        return list.Count == 0 ? (russian ? "нет" : "none") : string.Join(", ", list);
    }

    public int[] ComputeCatalogPetTierCounts(CosmeticDropsConfig? dropsCfg = null)
    {
        var d = dropsCfg ?? _state.Current.Cosmetics.Drops;
        var counts = new int[CosmeticTierUtil.TierCount];
        foreach (var c in _drops.Pets)
        {
            if (CosmeticsDropsEngine.IsExpiredPet(c) && !d.AllowExpiredPets) continue;
            var res = _drops.ResolveCosmeticTier(c, d);
            if (!res.Excluded && res.Tier is int t and >= CosmeticTierUtil.MinTier and <= CosmeticTierUtil.MaxTier)
                counts[t]++;
        }
        return counts;
    }

    /// <summary>Returns detailed tier summary for an account (live worn pets if online, else best owned pet + collection bonus).</summary>
    public (int? OwnTier, int? EffectiveTier, bool IsOnline, PetLootProfile EffectiveProfile, IReadOnlyList<string> WornPetNames, List<string> UnlockedCategories)
        GetAccountTierSummary(string account, AccountCosmeticSave? snapshot = null)
    {
        var cfg = Cfg;
        if (snapshot == null && TryGetOnlinePlayer(account) is { } livePlayer)
        {
            var prof = GetProfile(livePlayer);
            return (
                prof.OwnTier,
                prof.EffectiveTier,
                true,
                prof.EffectiveProfile,
                [.. prof.WornPets.Select(w => w.Name)],
                ListEnabledCategories(prof.EffectiveProfile));
        }

        var (ownTier, effectiveTier, profile) = EstimateTiersForAccount(account, snapshot);
        return (
            ownTier,
            effectiveTier,
            snapshot != null && TryGetOnlinePlayer(account) != null,
            profile,
            [],
            ListEnabledCategories(profile));
    }

    public static List<string> ListEnabledCategories(PetLootProfile t)
    {
        var list = new List<string>(11);
        if (t.Gold) list.Add("gold");
        if (t.BasicCurrency) list.Add("basic_currency");
        if (t.Splinters) list.Add("splinters");
        if (t.Essences) list.Add("essences");
        if (t.DivinationCards) list.Add("divination_cards");
        if (t.Scarabs) list.Add("scarabs");
        if (t.Fragments) list.Add("fragments");
        if (t.SpecialCurrency) list.Add("special_currency");
        if (t.Maps) list.Add("maps");
        if (t.Uniques) list.Add("uniques");
        if (t.RareJewels) list.Add("rare_jewels");
        return list;
    }

    /// <summary>Computes account's theoretical ownTier &amp; effectiveTier based solely on owned pets (null = no pet).</summary>
    public (int? OwnTier, int? EffectiveTier, PetLootProfile Profile) EstimateTiersForAccount(string account, AccountCosmeticSave? snapshot = null)
    {
        var cfg = Cfg;
        var noPet = cfg.NoPet ?? PetAutoLootConfig.DefaultNoPet();
        if (!cfg.Enabled) return (null, null, noPet);
        var dropsCfg = _state.Current.Cosmetics.Drops;
        if (!dropsCfg.Enabled) return (null, null, noPet);

        int ownedPets = _drops.CountOwnedPets(account, snapshot);
        if (ownedPets == 0) return (null, null, noPet);

        int? bestOwnedTier = null;
        var save = snapshot ?? _drops.SaveOfAccount(account);
        lock (save)
        {
            foreach (var c in _drops.Pets)
            {
                if (!save.Cosmetics.Contains(c.Hash)) continue;
                var res = _drops.ResolveCosmeticTier(c, dropsCfg);
                if (res.Excluded || res.Tier is not int t) continue;
                if (bestOwnedTier is null || t < bestOwnedTier.Value)
                    bestOwnedTier = t;
            }
        }

        if (bestOwnedTier is null) return (null, null, noPet);
        var (effTier, effProfile, _, _) = ResolveEffectiveProfile(bestOwnedTier, ownedPets, cfg);
        return (bestOwnedTier, effTier, effProfile);
    }

    // ---- Movement Speed Hook ------------------------------------------------------------------

    internal static bool UsesInstantPickup(PetAutoLootConfig cfg, PetLootProfile tier, bool? preference) =>
        string.Equals(cfg.PickupMode, "instant", StringComparison.OrdinalIgnoreCase)
        || (cfg.AllowPlayerInstantToggle ? preference ?? tier.AllowInstant : tier.AllowInstant);

    double OnMovementSpeed(Player player, uint entityId, double speed)
    {
        if (!Cfg.Enabled || !_lifetime.IsActive || !_states.TryGetValue(player, out var state)
            || !state.PetTasks.TryGetValue(entityId, out var task)) return speed;
        lock (player.Pets)
        {
            if (!player.Pets.TryGetValue(entityId, out var pet) || !ReferenceEquals(pet, task.Pet)
                || pet.Target is not null) return speed;
            return LootSpeed(speed, task.Multiplier, Game.AreaTime(player) - task.Started);
        }
    }

    internal static double LootSpeed(double speed, double multiplier, double elapsed)
    {
        double factor = Math.Clamp(multiplier, 0.25, 15);
        double target = factor <= 1 ? speed * factor
            : Math.Min(speed * Math.Sqrt(factor), Math.Max(speed, 2.5 * 37));
        double t = Math.Clamp(elapsed / 0.18, 0, 1);
        return speed + (target - speed) * t * t * (3 - 2 * t);
    }

    internal static bool CanDispatch(uint id, HashSet<uint> claimed, Dictionary<uint, double> retryAfter) =>
        !claimed.Contains(id) && !retryAfter.ContainsKey(id);

    internal enum OrderState { Walking, Reached, Interrupted }

    internal static OrderState InspectOrder(SpawnedPet pet, double now, double started, int x, int y)
    {
        if (pet.Target is not null) return OrderState.Interrupted;
        var pos = pet.Walk.Position(now);
        if (Distance(pos.X, pos.Y, x, y) <= 2.5) return OrderState.Reached;
        return now >= pet.Walk.ArrivesAt || now - started >= 10 ? OrderState.Interrupted : OrderState.Walking;
    }

    internal static bool NeedsReturn(SpawnedPet pet, double now, (int X, int Y) owner)
    {
        if (pet.Target is not null) return false;
        var here = pet.Walk.Position(now);
        double gap = Distance(here.X, here.Y, owner.X, owner.Y);
        if (gap >= 72) return true;
        var end = pet.Walk.Destination;
        return pet.Walk.ArrivesAt > now && Distance(end.X, end.Y, owner.X, owner.Y) > gap + 12;
    }

    // ---- Thematic League Detection ------------------------------------------------------------

    bool IsAreaThematic(Player player, EffectivePetProfile profile)
    {
        if (profile.ThematicSources.Count == 0) return false;
        string areaId = Game.MapRunOf(player)?.Area.Id ?? player.Layout.Id;
        foreach (string srcId in profile.ThematicSources)
        {
            if (areaId.Contains(srcId, StringComparison.OrdinalIgnoreCase)) return true;
            if (_drops.SourceById(srcId) is { } src && src.Match.Any(m => areaId.Contains(m, StringComparison.OrdinalIgnoreCase)))
                return true;
        }
        return false;
    }

    internal static bool IsItemThematic(ItemCatalog.BaseType type, EffectivePetProfile profile)
    {
        if (profile.ThematicSources.Count == 0) return false;
        string id = type.Id;
        string name = type.Name;
        foreach (string src in profile.ThematicSources)
        {
            bool hit = src.ToLowerInvariant() switch
            {
                "breach" => id.Contains("Breach", StringComparison.OrdinalIgnoreCase) || name.Contains("Breach", StringComparison.OrdinalIgnoreCase) || name.Contains("Chayula", StringComparison.OrdinalIgnoreCase) || name.Contains("Uul-Netol", StringComparison.OrdinalIgnoreCase) || name.Contains("Tul", StringComparison.OrdinalIgnoreCase) || name.Contains("Xoph", StringComparison.OrdinalIgnoreCase) || name.Contains("Esh", StringComparison.OrdinalIgnoreCase),
                "delirium" => id.Contains("Delirium", StringComparison.OrdinalIgnoreCase) || name.Contains("Delirium", StringComparison.OrdinalIgnoreCase) || name.Contains("Simulacrum", StringComparison.OrdinalIgnoreCase),
                "legion" => id.Contains("Legion", StringComparison.OrdinalIgnoreCase) || name.Contains("Timeless", StringComparison.OrdinalIgnoreCase) || name.Contains("Incubator", StringComparison.OrdinalIgnoreCase),
                "blight" => id.Contains("Blight", StringComparison.OrdinalIgnoreCase) || name.Contains("Oil", StringComparison.OrdinalIgnoreCase) || name.Contains("Blighted", StringComparison.OrdinalIgnoreCase),
                "expedition" => id.Contains("Expedition", StringComparison.OrdinalIgnoreCase) || name.Contains("Logbook", StringComparison.OrdinalIgnoreCase) || name.Contains("Astragali", StringComparison.OrdinalIgnoreCase) || name.Contains("Burial Medallion", StringComparison.OrdinalIgnoreCase) || name.Contains("Exotic Coinage", StringComparison.OrdinalIgnoreCase) || name.Contains("Scrap Metal", StringComparison.OrdinalIgnoreCase),
                "harvest" => id.Contains("Harvest", StringComparison.OrdinalIgnoreCase) || name.Contains("Lifeforce", StringComparison.OrdinalIgnoreCase),
                "heist" => id.Contains("Heist", StringComparison.OrdinalIgnoreCase) || name.Contains("Rogue's Marker", StringComparison.OrdinalIgnoreCase) || name.Contains("Contract:", StringComparison.OrdinalIgnoreCase) || name.Contains("Blueprint:", StringComparison.OrdinalIgnoreCase),
                "abyss" => id.Contains("Abyss", StringComparison.OrdinalIgnoreCase) || type.Class.Contains("Abyss", StringComparison.OrdinalIgnoreCase),
                "delve" => id.Contains("Delve", StringComparison.OrdinalIgnoreCase) || name.Contains("Fossil", StringComparison.OrdinalIgnoreCase) || name.Contains("Resonator", StringComparison.OrdinalIgnoreCase),
                "ultimatum" => id.Contains("Ultimatum", StringComparison.OrdinalIgnoreCase) || name.Contains("Catalyst", StringComparison.OrdinalIgnoreCase) || name.Contains("Inscribed Ultimatum", StringComparison.OrdinalIgnoreCase),
                "ritual" => id.Contains("Ritual", StringComparison.OrdinalIgnoreCase) || name.Contains("Blood-filled Vessel", StringComparison.OrdinalIgnoreCase) || name.Contains("Omen", StringComparison.OrdinalIgnoreCase),
                "shaper" or "elder" or "maven" or "sirus" or "eater" or "exarch" or "guardians" => type.Class is "MapFragment" or "Map" or "MapKey",
                _ => false,
            };
            if (hit) return true;
        }
        return false;
    }

    // ---- Item Categorization ------------------------------------------------------------------

    static bool IsScroll(ItemCatalog.BaseType type) =>
        type.Id.Equals("Metadata/Items/Currency/CurrencyIdentification", StringComparison.OrdinalIgnoreCase)
        || type.Id.Equals("Metadata/Items/Currency/CurrencyPortal", StringComparison.OrdinalIgnoreCase)
        || type.Name.Equals("Scroll of Wisdom", StringComparison.OrdinalIgnoreCase)
        || type.Name.Equals("Portal Scroll", StringComparison.OrdinalIgnoreCase);

    static string? ClassifyItem(WorldItemObject ground, ItemCatalog.BaseType type, bool ignoreScrolls) =>
        ClassifyDrop(type, ground.Item.Rarity, Game.IsGold(ground), ground.PlayerDropped, ignoreScrolls);

    internal static string? ClassifyDrop(ItemCatalog.BaseType type, ItemRarity rarity, bool isGold, bool playerDropped, bool ignoreScrolls)
    {
        if (playerDropped || type.Quest is not null) return null;
        if (isGold) return "gold";
        if (ignoreScrolls && IsScroll(type)) return null;

        string cls = type.Class ?? "";
        string name = type.Name ?? "";
        string id = type.Id ?? "";

        if (cls.Equals("DivinationCard", StringComparison.OrdinalIgnoreCase))
            return "divination_cards";

        if (cls.Equals("Map", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("MapKey", StringComparison.OrdinalIgnoreCase))
            return "maps";

        if (name.Contains("Scarab", StringComparison.OrdinalIgnoreCase) || id.Contains("Scarab", StringComparison.OrdinalIgnoreCase))
            return "scarabs";

        if (cls.Equals("MapFragment", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("VaultKey", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("MiscMapItem", StringComparison.OrdinalIgnoreCase))
            return "fragments";

        if (cls.Equals("StackableCurrency", StringComparison.OrdinalIgnoreCase) || type.MaxStack > 1)
        {
            if (name.Contains("Splinter", StringComparison.OrdinalIgnoreCase) || name.Contains("Shard", StringComparison.OrdinalIgnoreCase) || id.Contains("Splinter", StringComparison.OrdinalIgnoreCase))
                return "splinters";
            if (name.Contains("Essence", StringComparison.OrdinalIgnoreCase) || name.Equals("Remnant of Corruption", StringComparison.OrdinalIgnoreCase) || id.Contains("Essence", StringComparison.OrdinalIgnoreCase))
                return "essences";
            if (BasicCurrencyNames.Contains(name))
                return "basic_currency";
            return "special_currency";
        }

        if (rarity == ItemRarity.Unique)
            return "uniques";

        if (rarity == ItemRarity.Rare && cls.Contains("Jewel", StringComparison.OrdinalIgnoreCase))
            return "rare_jewels";

        return null;
    }

    static bool IsCategoryAllowed(string category, EffectivePetProfile profile)
    {
        if (profile.DisabledCategories.Contains(category)) return false;
        var t = profile.EffectiveProfile;
        return category switch
        {
            "gold" => t.Gold,
            "basic_currency" => t.BasicCurrency,
            "splinters" => t.Splinters,
            "essences" => t.Essences,
            "divination_cards" => t.DivinationCards,
            "scarabs" => t.Scarabs,
            "fragments" => t.Fragments,
            "special_currency" => t.SpecialCurrency,
            "maps" => t.Maps,
            "uniques" => t.Uniques,
            "rare_jewels" => t.RareJewels,
            _ => false,
        };
    }

    // ---- Area Tick Loop -----------------------------------------------------------------------

    bool IsPlayerActive(Player player) =>
        _lifetime.IsActive
        && Game.CurrentGameRules
        && !player.Closed
        && !player.LeavingArea
        && !player.Paused
        && player.Connection.PlayerSent
        && player.PlayerLife > 0
        && !player.RageRetired
        && Program.ModulesFor(player).Contains("Game")
        && Program.ModulesFor(player).Contains("Cosmetics")
        && !Game.HardcoreProgressBlocked(player)
        && GameEvents.AllowsLoot(player);

    static bool IsVisibleAndAllowed(Player player, uint id)
    {
        var origin = player.Instance.Ground.Origin(id);
        if (!origin.Shared && !ReferenceEquals(origin.By, player)) return false;
        if (player.Instance.Ground.AllocatedToOther(id, player)) return false;
        return true;
    }

    void ScanNearby(Player player, EffectivePetProfile profile, PetAutoLootConfig cfg, RunState state)
    {
        var pos = player.Walk.Position(Game.AreaTime(player));
        var items = Game.ItemsFor(player);
        bool areaThematic = cfg.ThematicBonusEnabled && IsAreaThematic(player, profile);
        double bonusFactor = cfg.ThematicBonusEnabled ? 1.0 + cfg.ThematicRangeBonusPct / 100.0 : 1.0;
        int baseRange = profile.EffectiveRange;
        int maxSearchRange = Math.Clamp((int)Math.Ceiling(baseRange * bonusFactor), 5, 160);

        state.Nearby.Clear();
        state.Instant.Clear();
        state.InstantIndex = 0;
        foreach (var (id, ground) in player.Instance.Ground.Within(pos.X, pos.Y, maxSearchRange, _ => true))
        {
            if (!IsVisibleAndAllowed(player, id)) continue;
            if (items.ByHash(ground.Item.TypeHash) is not { } type) continue;
            string? cat = ClassifyItem(ground, type, profile.IgnoreScrolls);
            if (cat is null || !IsCategoryAllowed(cat, profile)) continue;

            bool thematic = areaThematic || (cfg.ThematicBonusEnabled && IsItemThematic(type, profile));
            int allowedRange = thematic ? maxSearchRange : baseRange;
            if (Distance(pos.X, pos.Y, ground.GridX, ground.GridY) > allowedRange) continue;

            var candidate = new GroundCandidate(id, ground, type, cat, thematic);
            if (profile.InstantPickup) state.Instant.Add(candidate);
            else state.Nearby[id] = candidate;
        }
        if (state.Instant.Count > 1)
            state.Instant.Sort((a, b) => Distance(pos.X, pos.Y, a.Item.GridX, a.Item.GridY)
                .CompareTo(Distance(pos.X, pos.Y, b.Item.GridX, b.Item.GridY)));
    }

    internal Task TickAsync(Player player, double seconds)
    {
        var cfg = Cfg;
        return cfg.Enabled ? TickEnabledAsync(player, seconds, cfg) : Task.CompletedTask;
    }

    Task<bool> WalkTo(Player player, uint id, (int X, int Y) destination) =>
        CosmeticsFeature.WalkPetTo(player, id, destination, () => Cfg.Enabled && IsPlayerActive(player));

    async Task TickEnabledAsync(Player player, double seconds, PetAutoLootConfig cfg)
    {
        var state = _states.GetValue(player, static _ => new RunState());
        if (!state.Gate.Wait(0)) return;
        try
        {
            var profile = GetProfile(player);
            if (!profile.PlayerEnabled || !profile.EffectiveProfile.AnyCategoryEnabled || !IsPlayerActive(player))
            {
                if (!state.PetTasks.IsEmpty) state.PetTasks.Clear();
                state.ScannedProfile = null;
                return;
            }

            state.Seconds += Math.Max(0, seconds);
            if (state.Seconds >= state.NextScan || !ReferenceEquals(profile, state.ScannedProfile))
            {
                foreach (var pair in state.RetryAfter)
                    if (pair.Value <= state.Seconds) state.RetryAfter.Remove(pair.Key);
                ScanNearby(player, profile, cfg, state);
                state.NextScan = state.Seconds + 0.13;
                state.ScannedProfile = profile;
            }

            if (profile.InstantPickup)
            {
                if (!state.PetTasks.IsEmpty) state.PetTasks.Clear();
                int picked = 0;
                while (picked < 4 && state.InstantIndex < state.Instant.Count)
                {
                    var drop = state.Instant[state.InstantIndex++];
                    if (state.RetryAfter.ContainsKey(drop.Id)) continue;
                    bool ok = await TryPickupItemAsync(player, drop);
                    if (ok) picked++;
                    else state.RetryAfter[drop.Id] = state.Seconds + 3.0;
                }
                return;
            }

            var nearbyById = state.Nearby;
            if (nearbyById.Count == 0 && state.PetTasks.IsEmpty) return;
            var livePets = state.LivePets;
            livePets.Clear();
            lock (player.Pets)
                foreach (var pair in player.Pets) livePets.Add(pair.Key);
            if (livePets.Count == 0)
            {
                if (!state.PetTasks.IsEmpty) state.PetTasks.Clear();
                return;
            }

            int maxConcurrentPets = cfg.ParallelDualPets ? Math.Min(2, livePets.Count) : 1;

            var claimedItems = state.Claimed;
            claimedItems.Clear();

            var previous = state.Previous;
            previous.Clear();
            foreach (var id in livePets)
                if (state.PetTasks.TryGetValue(id, out var task)) previous.Add(new(id, task));
            if (previous.Count != state.PetTasks.Count)
                foreach (var pair in state.PetTasks)
                    if (!livePets.Contains(pair.Key)) state.PetTasks.TryRemove(pair.Key, out _);
            foreach (var (petId, task) in previous)
            {
                double at = Game.AreaTime(player);
                var order = OrderState.Interrupted;
                if (nearbyById.TryGetValue(task.ItemId, out var drop))
                {
                    lock (player.Pets)
                        if (player.Pets.TryGetValue(petId, out var pet) && ReferenceEquals(task.Pet, pet))
                            order = InspectOrder(pet, at, task.Started, drop.Item.GridX, drop.Item.GridY);
                }

                if (order == OrderState.Walking)
                {
                    claimedItems.Add(task.ItemId);
                    continue;
                }

                state.PetTasks.TryRemove(petId, out _);
                if (order == OrderState.Reached && drop is not null)
                {
                    if (await TryPickupItemAsync(player, drop)) nearbyById.Remove(drop.Id);
                    else state.RetryAfter[drop.Id] = state.Seconds + 2.5;
                }
                else
                {
                    state.RetryAfter[task.ItemId] = state.Seconds + (drop is null ? 0.5 : 2);
                }
            }

            foreach (uint petId in livePets)
            {
                if (state.PetTasks.Count >= maxConcurrentPets) break;
                if (state.PetTasks.ContainsKey(petId)) continue;

                (int X, int Y) petPos;
                SpawnedPet? pet;
                lock (player.Pets)
                {
                    if (!player.Pets.TryGetValue(petId, out pet)) continue;
                    petPos = pet.Walk.Position(Game.AreaTime(player));
                }

                GroundCandidate? best = null;
                double bestDist = double.PositiveInfinity;
                foreach (var cand in nearbyById.Values)
                {
                    if (!CanDispatch(cand.Id, claimedItems, state.RetryAfter)) continue;
                    double dist = Distance(petPos.X, petPos.Y, cand.Item.GridX, cand.Item.GridY);
                    if (dist < bestDist) { bestDist = dist; best = cand; }
                }

                if (best is null) break;

                claimedItems.Add(best.Id);
                if (bestDist <= 2.5)
                {
                    if (await TryPickupItemAsync(player, best)) nearbyById.Remove(best.Id);
                    else state.RetryAfter[best.Id] = state.Seconds + 2.5;
                    continue;
                }

                double mult = profile.EffectiveSpeed;
                if (best.IsThematic) mult *= 1 + cfg.ThematicSpeedBonusPct / 100.0;
                state.PetTasks[petId] = new(best.Id, Game.AreaTime(player), mult, pet);
                bool sent = false;
                try
                {
                    sent = await WalkTo(player, petId, (best.Item.GridX, best.Item.GridY));
                }
                finally
                {
                    if (!sent)
                    {
                        state.PetTasks.TryRemove(petId, out _);
                        state.RetryAfter[best.Id] = state.Seconds + 2;
                    }
                }
            }

            foreach (var (id, task) in previous)
            {
                if (state.PetTasks.ContainsKey(id)) continue;
                double now = Game.AreaTime(player);
                var owner = player.Walk.Position(now);
                lock (player.Pets)
                {
                    if (!player.Pets.TryGetValue(id, out var pet) || !ReferenceEquals(task.Pet, pet)) continue;
                    if (!NeedsReturn(pet, now, owner)) continue;
                }
                await WalkTo(player, id, owner);
            }
        }
        finally
        {
            state.Gate.Release();
        }
    }

    // ---- Atomic Stackable & Non-Stackable Pickup ----------------------------------------------

    internal Action<Player, WorldItemObject, long>? PickedUp;

    async Task<bool> TryPickupItemAsync(Player player, GroundCandidate drop)
    {
        if (!IsPlayerActive(player) || !IsVisibleAndAllowed(player, drop.Id)) return false;
        if (!ReferenceEquals(player.Instance.Ground.Get(drop.Id), drop.Item)) return false;
        var pos = player.Walk.Position(Game.AreaTime(player));
        var profile = GetProfile(player);
        var range = drop.IsThematic
            ? Math.Clamp((int)Math.Ceiling(profile.EffectiveRange * (1 + Cfg.ThematicRangeBonusPct / 100.0)), 5, 160)
            : profile.EffectiveRange;
        if (!Cfg.Enabled || !profile.PlayerEnabled || !IsCategoryAllowed(drop.Category, profile)
            || Distance(pos.X, pos.Y, drop.Item.GridX, drop.Item.GridY) > range) return false;

        if (Game.IsGold(drop.Item) || drop.Type.MaxStack > 1)
        {
            var pickup = Game.TakeGroundStack(player, drop.Id, drop.Item);
            if (pickup is null) return false;
            PickedUp?.Invoke(player, drop.Item, PlayerTelemetryService.Taken(
                drop.Item.Item.StackSize, pickup.Rest?.Item.StackSize ?? 0));
            await Game.SendPickup(player, drop.Id, pickup);
            return true;
        }

        var items = Game.ItemsOf(player);
        if (Game.ShapeOf(drop.Item.Item) is not { } shape) return false;

        byte[] rows = Game.ExpandedInventoryGranted(player)
            ? [PlayerInventories.MainInventory, PlayerInventories.ExpandedInventory]
            : [PlayerInventories.MainInventory];

        byte targetRow = 0;
        (byte X, byte Y)? cell = null;
        foreach (byte r in rows)
        {
            cell = items.FreeCell(r, shape.Width, shape.Height, Game.ShapeOf);
            if (cell is not null) { targetRow = r; break; }
        }
        if (cell is null) return false;

        var c = cell.Value;
        InventoryItem? placed;
        try
        {
            placed = TakeAndSave(player, drop.Id, drop.Item,
                () => items.Put(targetRow, new InventoryItem(items.NewItemId(), c.X, c.Y, drop.Item.Item)));
        }
        catch (Exception ex)
        {
            _log($"[pets] non-stackable pickup failed for {drop.Type.Name}: {ex.Message}");
            return false;
        }
        if (placed is null) return false;

        try
        {
            var packet = InstanceItems.InventoryChange(PlayerInventories.InventoryId(targetRow), items.NextRevision(targetRow), [], [placed]);
            await Game.SendWorldRemoval(player, drop.Id, $"0x02bd pet pickup 0x{drop.Id:x}");
            await Program.Send(player, packet, $"0x00bf pet pickup {drop.Type.Name} at ({c.X},{c.Y})");
        }
        catch (Exception ex) { _log($"[pets] pickup notification failed: {ex.Message}"); }
        return true;
    }

    internal static InventoryItem? TakeAndSave(Player player, uint id, WorldItemObject item, Func<InventoryItem> save)
    {
        var ground = player.Instance.Ground;
        var origin = ground.Origin(id);
        if ((!origin.Shared && !ReferenceEquals(origin.By, player)) || ground.AllocatedToOther(id, player)) return null;
        var held = ground.AllocationOf(id);
        if (ground.Take(id, item) is null) return null;
        return Game.KeepOnGroundIfNotSaved(player, item, save, id, origin, held);
    }

    static double Distance(int x, int y, int toX, int toY)
    {
        double dx = (double)x - toX;
        double dy = (double)y - toY;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // ---- Chat Summary Helper ------------------------------------------------------------------

    public string BuildAdminSummary()
    {
        var d = _state.Current.Cosmetics.Drops;
        var p = Cfg;
        string roll = d.TierSystem?.RollMode ?? "tiered";
        return $"[balance-studio] Cosmetics Drops: {(d.Enabled ? $"ON ({d.Mode}/{roll}, boxes={(d.AllowMysteryBoxes ? "ON" : "OFF")}, FirstPetBoost={(d.FirstPetBoost.Enabled ? "ON" : "OFF")})" : "OFF")} | "
             + $"Pet Auto-Loot: {(p.Enabled ? $"ON ({p.ProgressionMode}, {p.PickupMode}, 2-slots={(p.ParallelDualPets ? "parallel" : "single")}, collectionBonus={(p.CollectionBonusEnabled ? "ON" : "OFF")}, thematic={(p.ThematicBonusEnabled ? $"+{p.ThematicRangeBonusPct}%R/+{p.ThematicSpeedBonusPct}%S" : "OFF")})" : "OFF")}";
    }

    public static string BuildPetUnlockChatSuffix(CosmeticEntry pet, int ownTier, PetAutoLootConfig petsCfg, int ownedPetsCount, string? sourceLabel)
    {
        bool ru = InGameText.IsRu;
        int clamped = Math.Clamp(ownTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        string tierName = PetTierName(clamped, russian: ru);
        var (_, profile, _, _) = ResolveEffectiveProfile(clamped, ownedPetsCount, petsCfg);
        string cats = FormatTierCategories(profile, russian: ru);
        string srcPart = string.IsNullOrWhiteSpace(sourceLabel) ? "" : $" · {sourceLabel}";
        string nextMilestone = "";
        if (!string.Equals(petsCfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase) && petsCfg.CollectionBonusEnabled)
        {
            var profiles = SafeProfiles(petsCfg);
            var nextBetter = profiles
                .Where(p => p.Tier is int pt && pt < clamped && p.MinOwnedPets > ownedPetsCount)
                .OrderByDescending(p => p.Tier)
                .FirstOrDefault();
            if (nextBetter?.Tier is int nt)
                nextMilestone = InGameText.L(ru,
                    $" (до T{nt} по коллекции: {ownedPetsCount}/{nextBetter.MinOwnedPets})",
                    $" (to T{nt} by collection: {ownedPetsCount}/{nextBetter.MinOwnedPets})");
        }
        return InGameText.L(ru,
            $"[T{clamped} · {tierName} · цена {pet.Value}{srcPart}] · Автосбор: {cats} · Петов: {ownedPetsCount}{nextMilestone}",
            $"[T{clamped} · {tierName} · price {pet.Value}{srcPart}] · Auto-loot: {cats} · Pets: {ownedPetsCount}{nextMilestone}");
    }

    public static string BuildPetStatusText(
        EffectivePetProfile prof,
        PetAutoLootConfig cfg,
        IReadOnlyList<(string Name, int Value, int Tier, string? SourceLabel, bool Equipped)>? ownedPets = null)
    {
        bool ru = InGameText.IsRu;
        string petsStr = prof.WornPets.Count == 0
            ? InGameText.L(ru, "нет (питомец не надет)", "none (no pet equipped)")
            : string.Join(", ", prof.WornPets.Select(p =>
                InGameText.L(ru,
                    $"[T{p.OwnTier}] {p.Name} (цена {p.Value}{(p.SourceLabel is not null ? $", {p.SourceLabel}" : "")})",
                    $"[T{p.OwnTier}] {p.Name} (price {p.Value}{(p.SourceLabel is not null ? $", {p.SourceLabel}" : "")})")));

        string ownTierLabel = prof.OwnTier is int ot
            ? InGameText.L(ru, $"T{ot} ({PetTierName(ot, true)})", $"T{ot} ({PetTierName(ot, false)})")
            : InGameText.L(ru, "Без питомца", "No pet");

        string effTierLabel = prof.EffectiveTier is int et
            ? InGameText.L(ru, $"T{et} ({PetTierName(et, true)})", $"T{et} ({PetTierName(et, false)})")
            : InGameText.L(ru, "Без питомца", "No pet");

        string reasonStr = prof.TierReasonKind switch
        {
            "none" => InGameText.L(ru, "питомец не надет", "no pet equipped"),
            "free" => InGameText.L(ru, "свободный режим (любой надетый пет)", "free mode (any equipped pet)"),
            "collection" => InGameText.L(ru, $"бонус коллекции ({prof.OwnedPetsCount}/{prof.TierMinOwnedPets} петов, свой тир {ownTierLabel})", $"collection bonus ({prof.OwnedPetsCount}/{prof.TierMinOwnedPets} pets, own tier {ownTierLabel})"),
            "both" => InGameText.L(ru, $"собственный тир пета и коллекция ({prof.OwnedPetsCount}/{prof.TierMinOwnedPets})", $"own pet tier and collection ({prof.OwnedPetsCount}/{prof.TierMinOwnedPets})"),
            _ => InGameText.L(ru, "собственный тир надетого пета", "equipped pet own tier"),
        };

        string nextHint = "";
        if (!string.Equals(cfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase)
            && cfg.CollectionBonusEnabled
            && prof.EffectiveTier is int curEff and > CosmeticTierUtil.MinTier)
        {
            var profiles = SafeProfiles(cfg);
            var next = profiles[curEff - 1];
            if (next.MinOwnedPets > prof.OwnedPetsCount)
                nextHint = InGameText.L(ru,
                    $" | До T{curEff - 1} по коллекции: ≥ {next.MinOwnedPets} петов (сейчас {prof.OwnedPetsCount})",
                    $" | To T{curEff - 1} by collection: ≥ {next.MinOwnedPets} pets (now {prof.OwnedPetsCount})");
        }

        var activeCats = new List<string>();
        var t = prof.EffectiveProfile;
        void CheckCat(string k, bool allowed)
        {
            if (!allowed) return;
            activeCats.Add(prof.DisabledCategories.Contains(k) ? $"{k}[off]" : k);
        }
        CheckCat("gold", t.Gold);
        CheckCat("basic_currency", t.BasicCurrency);
        CheckCat("splinters", t.Splinters);
        CheckCat("essences", t.Essences);
        CheckCat("divination_cards", t.DivinationCards);
        CheckCat("scarabs", t.Scarabs);
        CheckCat("fragments", t.Fragments);
        CheckCat("special_currency", t.SpecialCurrency);
        CheckCat("maps", t.Maps);
        CheckCat("uniques", t.Uniques);
        CheckCat("rare_jewels", t.RareJewels);

        string thematic = cfg.ThematicBonusEnabled && prof.ThematicSources.Count > 0
            ? $"+{cfg.ThematicRangeBonusPct}% range / +{cfg.ThematicSpeedBonusPct}% speed ({string.Join(", ", prof.ThematicSources)})"
            : "none";

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Pet Auto-Loot: server={(cfg.Enabled ? "ON" : "OFF")}, yours={(prof.PlayerEnabled ? "ON" : "PAUSED")}");
        sb.AppendLine(InGameText.L(ru, $"Надеты: {petsStr}", $"Equipped: {petsStr}"));
        sb.AppendLine(InGameText.L(ru, $"Свой тир пета: {ownTierLabel} | Автосбор: {effTierLabel} — {reasonStr}{nextHint}", $"Own pet tier: {ownTierLabel} | Auto-loot: {effTierLabel} — {reasonStr}{nextHint}"));
        sb.AppendLine($"Range: {prof.EffectiveRange} | Loot speed setting: x{prof.EffectiveSpeed:0.##} | Mode: {(prof.InstantPickup ? "instant" : "walk")} | Scrolls: {(prof.IgnoreScrolls ? "ignored" : "pickup")} | Thematic: {thematic}");
        sb.Append($"Categories: {(activeCats.Count == 0 ? "none" : string.Join(", ", activeCats))}");

        if (ownedPets is { Count: > 0 })
        {
            var top = ownedPets
                .OrderBy(x => x.Tier)
                .ThenByDescending(x => x.Value)
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Take(5)
                .Select(x => $"[T{x.Tier}] {x.Name} ({x.Value}{(x.Equipped ? InGameText.L(ru, ", надет", ", equipped") : "")})");
            sb.AppendLine();
            sb.Append(InGameText.L(ru,
                $"Лучшие петы ({ownedPets.Count} шт., /pet list [T0-T6]): {string.Join(", ", top)}",
                $"Top pets ({ownedPets.Count} total, /pet list [T0-T6]): {string.Join(", ", top)}"));
        }
        return sb.ToString();
    }

    public static string BuildPetListText(
        IReadOnlyList<(string Name, int Value, int Tier, string? SourceLabel, bool Equipped)> pets,
        int? filterTier,
        bool allUnlockedByDropsOff)
    {
        bool ru = InGameText.IsRu;
        var counts = new int[CosmeticTierUtil.TierCount];
        foreach (var p in pets)
            if (p.Tier is >= CosmeticTierUtil.MinTier and <= CosmeticTierUtil.MaxTier) counts[p.Tier]++;

        var filtered = pets
            .Where(p => filterTier is null || p.Tier == filterTier.Value)
            .OrderBy(p => p.Tier)
            .ThenByDescending(p => p.Value)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        string scope = allUnlockedByDropsOff
            ? InGameText.L(ru, "все доступны (дроп выкл.)", "all unlocked (drops off)")
            : InGameText.L(ru, $"открыто {pets.Count}", $"{pets.Count} unlocked");
        string summaryCounts = string.Join(" · ", Enumerable.Range(0, CosmeticTierUtil.TierCount).Select(i => $"[T{i}]: {counts[i]}"));
        string header = InGameText.L(ru, $"Питомцы ({scope}): {summaryCounts}", $"Pets ({scope}): {summaryCounts}");
        if (filtered.Count == 0)
            return header + "\n" + InGameText.L(ru,
                "Нет питомцев" + (filterTier is int ft ? $" в тире T{ft}." : "."),
                "No pets" + (filterTier is int ft2 ? $" in tier T{ft2}." : "."));

        const int maxLines = 15;
        var lines = filtered.Take(maxLines).Select(p =>
        {
            string src = string.IsNullOrWhiteSpace(p.SourceLabel) ? "" : $", {p.SourceLabel}";
            string eq = p.Equipped ? InGameText.L(ru, " [надет]", " [equipped]") : "";
            return InGameText.L(ru,
                $"  [T{p.Tier}] {p.Name} (цена {p.Value}{src}){eq}",
                $"  [T{p.Tier}] {p.Name} (price {p.Value}{src}){eq}");
        });
        string more = filtered.Count > maxLines
            ? InGameText.L(ru,
                $"\n  ... (+{filtered.Count - maxLines} ещё; используйте /pet list <T0-T6>)",
                $"\n  ... (+{filtered.Count - maxLines} more; use /pet list <T0-T6>)")
            : "";
        return header + "\n" + string.Join("\n", lines) + more;
    }
}
