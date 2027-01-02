using System.Diagnostics;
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
    bool AutoDepositOptIn = false)
{
    public bool HasPet => OwnTier.HasValue;
    public PetLootProfile TierConfig => EffectiveProfile;
}

public sealed record AutoDepositTelemetrySnapshot(
    long DepositedItems,
    long DepositedUnits,
    long FallbackInventory,
    long FallbackGround,
    Dictionary<string, long> ByCategory);

/// <summary>
/// Module B: Smart Pet Auto-Loot &amp; Transactional Auto-Deposit Engine.
/// Uses independent configurable pet price thresholds (T0..T6) with manual overrides,
/// strictly determined by the equipped pet's tier (no collection bonus), and supports
/// per-tier auto-deposit directly into the player's personal stash via PersonalStashRouter.
/// Never encodes "no pet" as 0 (0 always means T0).
/// </summary>
public sealed class PetAutoLootEngine : IDisposable
{
    public static readonly string[] CategoryKeys =
    [
        "gold", "basic_currency", "splinters", "essences", "divination_cards",
        "scarabs", "fragments", "special_currency", "maps", "uniques", "rare_jewels",
    ];

    public static readonly string[] AutoDepositCategoryKeys =
    [
        "currency", "essences", "divination_cards", "scarabs", "fragments", "maps", "uniques", "rares",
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

    internal sealed record PetTask(uint ItemId, double Started, double Multiplier, SpawnedPet Pet);

    internal sealed class RunState
    {
        public readonly SemaphoreSlim Gate = new(1, 1);
        public readonly ConcurrentDictionary<uint, PetTask> PetTasks = new(concurrencyLevel: 1, capacity: 2);
        public readonly Dictionary<uint, double> RetryAfter = [];
        public readonly Dictionary<uint, GroundCandidate> Nearby = [];
        public readonly List<GroundCandidate> Instant = [];
        public readonly List<uint> LivePets = [];
        public readonly HashSet<uint> Claimed = [];
        public readonly HashSet<uint> ReportedGroundFallbacks = [];
        public readonly List<KeyValuePair<uint, PetTask>> Previous = new(2);
        public EffectivePetProfile? ScannedProfile;
        public int InstantIndex;
        public double Seconds, NextScan;
        public EffectivePetProfile? CachedProfile;
        public long CachedPrefsVersion;
        public Dictionary<uint, double>? FirstSeen;
        public double NextSweep;
        public int PageIndex, Attempts, Successes;
        public long Started, RetryReadAt, LastReadLog;
        public EffectivePetProfile? ReadFailure;
        public IReadOnlyList<(uint Id, WorldItemObject Item)>? Page;
        readonly HashSet<(uint Base, ushort Flags, bool Stolen, string? Note, bool Stackable)> _full = [];
        // The core has no aggregate revision for the personal stash. Retry full destinations
        // at most once per second per compatible item, independently of the backpack.
        readonly Dictionary<(uint, ushort, bool, string?, bool), double> _stashRetry = [];
        public void PauseStash(Item item)
        {
            if (_stashRetry.Count >= 512) _stashRetry.Clear();
            _stashRetry[FitKey(item)] = Seconds + 1;
        }
        public bool StashPaused(Item item) =>
            _stashRetry.Count != 0 && _stashRetry.GetValueOrDefault(FitKey(item)) > Seconds;
        public void ResetStash() => _stashRetry.Clear();
        long _inventoryRevision = -1;
        bool _expanded;
        public void BeginBudget()
        {
            Started = Stopwatch.GetTimestamp();
            Attempts = Successes = 0;
        }
        public bool TimeRemaining => Stopwatch.GetElapsedTime(Started).TotalMilliseconds < 2;
        public bool BudgetAvailable => Attempts < 16 && Successes < 4 && TimeRemaining;
        public void InventoryChanged(long revision, bool expanded)
        {
            if (_inventoryRevision == revision && _expanded == expanded) return;
            (_inventoryRevision, _expanded) = (revision, expanded);
            _full.Clear();
        }
        static (uint, ushort, bool, string?, bool) FitKey(Item item) =>
            (item.TypeHash, item.HeaderFlags, item.Stolen, item.Note, PlayerInventories.CanStackTogether(item, item));
        public void Block(Item item) => _full.Add(FitKey(item));
        public bool Blocked(Item item) => _full.Count != 0 && _full.Contains(FitKey(item));
        object? _instance;

        internal void BindInstance(object instance)
        {
            if (ReferenceEquals(instance, _instance)) return;
            _instance = instance;
            ResetStash();
            _full.Clear();
            Page = null;
            PageIndex = InstantIndex = 0;
            FirstSeen = null;
            NextScan = NextSweep = 0;
            ScannedProfile = null;
            RetryAfter.Clear();
            ReportedGroundFallbacks.Clear();
            Nearby.Clear();
            Instant.Clear();
            PetTasks.Clear();
            Previous.Clear();
            Claimed.Clear();
            LivePets.Clear();
        }

        internal bool DelayElapsed(uint id, double delay)
        {
            if (delay <= 0) return true;
            FirstSeen ??= [];
            if (FirstSeen.TryGetValue(id, out double since)) return Seconds - since >= delay;
            FirstSeen[id] = Seconds;
            return false;
        }

        internal void Sweep(Player player, double delay)
        {
            if (delay <= 0) { FirstSeen = null; return; }
            if (FirstSeen is null || Seconds < NextSweep) return;
            NextSweep = Seconds + 5;
            foreach (var entry in FirstSeen)
                if (player.Instance.Ground.Get(entry.Key) is null) FirstSeen.Remove(entry.Key);
        }
    }

    internal sealed record GroundCandidate(uint Id, WorldItemObject Item, ItemCatalog.BaseType Type, string Category, bool IsThematic);

    internal enum AutoDepositOutcome
    {
        Skipped,
        Deposited,
        FallbackToInventory,
        LeftOnGround,
        NotClaimableOrFailed,
    }

    internal sealed class AutoDepositHooks
    {
        public Func<Player, uint, bool>? CanClaim { get; init; }
        public Func<Player, uint, bool>? IsPublished { get; init; }
        public Func<Player, AccountStash>? PersonalStash { get; init; }
        public Func<Item, PlayerInventories.Shape?>? ShapeOf { get; init; }
        public Action<AccountStash, int>? BeforeCommitInTx { get; init; }
        public Func<AccountStash, int, (byte X, byte Y)?>? ForcePlaceCell { get; init; }
        public Func<Player, uint, WorldItemObject, Task>? SendRest { get; init; }
        public Func<Player, uint, Task>? SendRemoval { get; init; }
        public Func<Player, AccountStash, int, IReadOnlyList<uint>, IReadOnlyList<InventoryItem>, Task>? SendTabChange { get; init; }
    }

    sealed record CommitDepositResult(
        int DestTab,
        IReadOnlyList<InventoryItem> Changed,
        IReadOnlyList<InventoryItem> Added,
        int Left,
        int Moved);

    readonly record struct PrefetchedTab(int ParentTab, int PrefetchedPhysTab, AccountStash.StackLimits? Limits);

    readonly BalanceStudioState _state;
    readonly CosmeticsDropsEngine _drops;
    readonly IModuleLifetime? _lifetime;
    readonly Action<string> _log;
    readonly string _prefsFolder;
    readonly ConcurrentDictionary<string, AccountPetPrefs> _prefs = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string, WeakReference<Player>> _onlineByAccount = new(StringComparer.OrdinalIgnoreCase);
    readonly ConditionalWeakTable<Player, RunState> _states = new();
    long _prefsVersion = 1;

    // Lock-free zero-allocation auto-deposit telemetry
    long _adDepositedItems;
    long _adDepositedUnits;
    long _adFallbackInventory;
    long _adFallbackGround;
    readonly long[] _adByCategory = new long[8];

    internal DepositEngine? DepositEngine { get; set; }

    public PetAutoLootEngine(
        BalanceStudioState state,
        CosmeticsDropsEngine drops,
        IModuleLifetime? lifetime,
        Action<string> log)
        : this(state, drops, lifetime, log, null)
    {
    }

    internal PetAutoLootEngine(
        BalanceStudioState state,
        CosmeticsDropsEngine drops,
        IModuleLifetime? lifetime,
        Action<string> log,
        DepositEngine? depositEngine)
    {
        _state = state;
        _drops = drops;
        _lifetime = lifetime;
        _log = log;
        DepositEngine = depositEngine;
        _prefsFolder = Path.GetFullPath(Path.Combine("data", "mods", "balance-studio-cosmetics", "pet-prefs"));
        Directory.CreateDirectory(_prefsFolder);
        _drops.AccountCollectionChanged += OnAccountCollectionChanged;
    }

    public PetAutoLootConfig Cfg => _state.Current.Cosmetics.Pets;

    readonly List<IDisposable> _subs = [];
    OptionalAreaTick? _tick;
    int _disposed;

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0 || _tick != null) return;
        _subs.Add(GameEvents.PlayerEntered.Add(ownerId, player =>
        {
            TrackOnlinePlayer(player);
            return Task.CompletedTask;
        }));
        _subs.Add(GameEvents.PlayerLeaving.Add(ownerId, (player, _) =>
        {
            _states.Remove(player);
            var account = CosmeticsDropsEngine.AccountOf(player);
            if (_onlineByAccount.TryGetValue(account, out var wr) &&
                (!wr.TryGetTarget(out var current) || ReferenceEquals(current, player)))
                _onlineByAccount.TryRemove(new(account, wr));
            return Task.CompletedTask;
        }));
        foreach (var player in Program.InGame.Keys) TrackOnlinePlayer(player);
        _tick = new(ownerId, () => Cfg.Enabled, GameEvents.Always(TickAsync));
        _state.CosmeticsChanged += _tick.Sync;
        _tick.Sync();
        _subs.Add(GameEvents.CosmeticChanged.Add(ownerId, OnCosmeticChangedAsync));
        _subs.Add(GameEvents.MovementSpeed.Add(ownerId, OnMovementSpeed));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        if (_tick != null)
        {
            _state.CosmeticsChanged -= _tick.Sync;
            _tick.Dispose();
        }
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
        _drops.AccountCollectionChanged -= OnAccountCollectionChanged;
        _states.Clear();
        _onlineByAccount.Clear();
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

    // ---- Auto-Deposit Telemetry ---------------------------------------------------------------

    static int AutoDepositCategoryIndex(string? key) => key switch
    {
        "currency" => 0,
        "essences" => 1,
        "divination_cards" => 2,
        "scarabs" => 3,
        "fragments" => 4,
        "maps" => 5,
        "uniques" => 6,
        "rares" => 7,
        _ => -1,
    };

    void RecordAutoDepositCommit(string lootCategory, int movedUnits)
    {
        Interlocked.Increment(ref _adDepositedItems);
        Interlocked.Add(ref _adDepositedUnits, Math.Max(1, movedUnits));
        int idx = AutoDepositCategoryIndex(MapLootCategoryToAutoDepositKey(lootCategory));
        if (idx >= 0) Interlocked.Increment(ref _adByCategory[idx]);
    }

    public AutoDepositTelemetrySnapshot GetAutoDepositTelemetry()
    {
        var byCat = new Dictionary<string, long>(AutoDepositCategoryKeys.Length, StringComparer.Ordinal);
        for (int i = 0; i < AutoDepositCategoryKeys.Length; i++)
            byCat[AutoDepositCategoryKeys[i]] = Interlocked.Read(ref _adByCategory[i]);
        return new AutoDepositTelemetrySnapshot(
            Interlocked.Read(ref _adDepositedItems),
            Interlocked.Read(ref _adDepositedUnits),
            Interlocked.Read(ref _adFallbackInventory),
            Interlocked.Read(ref _adFallbackGround),
            byCat);
    }

    internal void ResetAutoDepositTelemetry()
    {
        Interlocked.Exchange(ref _adDepositedItems, 0);
        Interlocked.Exchange(ref _adDepositedUnits, 0);
        Interlocked.Exchange(ref _adFallbackInventory, 0);
        Interlocked.Exchange(ref _adFallbackGround, 0);
        for (int i = 0; i < _adByCategory.Length; i++)
            Interlocked.Exchange(ref _adByCategory[i], 0);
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
        var st = StateFor(player);
        long sv = _state.Version;
        long pv = Volatile.Read(ref _prefsVersion);
        var cached = st.CachedProfile;
        if (cached is not null && cached.StateVersion == sv && st.CachedPrefsVersion == pv)
            return cached;

        if (st.ReadFailure is { } failure && Environment.TickCount64 < st.RetryReadAt) return failure;
        var computed = ComputeProfile(player, sv, st);
        if (computed.TierReasonKind == "read_error")
        {
            st.CachedProfile = null;
            st.ReadFailure = computed;
            st.RetryReadAt = Environment.TickCount64 + 250;
            return computed;
        }
        st.ReadFailure = null;
        st.CachedProfile = computed;
        st.CachedPrefsVersion = pv;
        return computed;
    }

    static IReadOnlyList<PetLootProfile> SafeProfiles(PetAutoLootConfig cfg) =>
        cfg.Profiles is { Count: CosmeticTierUtil.TierCount } ? cfg.Profiles : PetAutoLootConfig.DefaultProfiles();

    /// <summary>
    /// Resolves the active pet profile strictly from the equipped pet's own tier (T0..T6) or NoPet.
    /// Collection bonus has been removed completely — owned pet count never elevates the tier.
    /// </summary>
    public static (int? EffectiveTier, PetLootProfile Profile, string ReasonKind) ResolveEffectiveProfile(
        int? ownTier,
        PetAutoLootConfig cfg)
    {
        if (ownTier is not int petTier)
            return (null, cfg.NoPet ?? PetAutoLootConfig.DefaultNoPet(), "none");

        int clampedOwn = Math.Clamp(petTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        if (string.Equals(cfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase))
            return (clampedOwn, cfg.FreeMode ?? PetAutoLootConfig.DefaultFreeMode(), "free");

        var profiles = SafeProfiles(cfg);
        return (clampedOwn, profiles[clampedOwn], "own_tier");
    }

    EffectivePetProfile ComputeProfile(Player player, long stateVersion, RunState st)
    {
        var cfg = Cfg;
        var dropsCfg = _state.Current.Cosmetics.Drops;
        string account = CosmeticsDropsEngine.AccountOf(player);
        var prefs = PrefsOfAccount(account);

        var wornPets = new List<WornPetInfo>(2);
        bool failed = false;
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
                    int ownTier = _drops.ResolveCosmeticTier(c, dropsCfg, cfg).Tier ?? CosmeticTierUtil.MaxTier;
                    wornPets.Add(new WornPetInfo(w.Slot, w.MtxTypeHash, c.Name, c.Value, src, srcLabel, ownTier));
                }
                else
                {
                    int fallbackTier = CosmeticsDropsEngine.ResolvePetPriceTier(100, cfg);
                    wornPets.Add(new WornPetInfo(w.Slot, w.MtxTypeHash, $"Pet #{w.MtxTypeHash:x}", 100, null, null, fallbackTier));
                }
            }
        }
        catch (Exception e)
        {
            failed = true;
            wornPets.Clear();
            if (st.LastReadLog == 0 || Environment.TickCount64 - st.LastReadLog >= 15_000)
            {
                st.LastReadLog = Environment.TickCount64;
                _log($"[pets] WornCosmetics unavailable ({e.GetType().Name}), retrying");
            }
        }

        int maxPetValue = wornPets.Count > 0 ? wornPets.Max(p => p.Value) : 0;
        int? bestWornOwnTier = wornPets.Count > 0 ? wornPets.Min(p => p.OwnTier) : null;
        int ownedPets = dropsCfg.Enabled ? _drops.CountOwnedPets(account) : 0;

        var (effectiveTier, effectiveProfile, tierReasonKind) = ResolveEffectiveProfile(bestWornOwnTier, cfg);

        int range = effectiveProfile.Range;
        if (prefs.MaxRange is int cap && cap >= 5)
            range = Math.Min(range, cap);
        range = Math.Clamp(range, 5, 120);

        bool instant = bestWornOwnTier is null && cfg.NoPetAura is bool aura
            ? aura : UsesInstantPickup(cfg, effectiveProfile, prefs.PreferInstant);
        bool ignoreScrolls = prefs.PickupScrolls.HasValue ? !prefs.PickupScrolls.Value : cfg.IgnoreScrollsByDefault;

        HashSet<string> disabled;
        bool playerEnabled;
        bool adOptIn;
        lock (prefs)
        {
            disabled = new HashSet<string>(prefs.DisabledCategories, StringComparer.OrdinalIgnoreCase);
            playerEnabled = prefs.Enabled;
            adOptIn = prefs.AutoDepositOptIn;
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
            !failed && playerEnabled,
            disabled,
            thematicSources,
            failed ? "read_error" : tierReasonKind,
            adOptIn);
    }

    public int ResolvePetOwnTier(CosmeticEntry pet, CosmeticDropsConfig? dropsCfg = null, PetAutoLootConfig? petsCfg = null) =>
        _drops.ResolveCosmeticTier(pet, dropsCfg ?? _state.Current.Cosmetics.Drops, petsCfg ?? Cfg).Tier ?? CosmeticTierUtil.MaxTier;

    /// <summary>Computes the independent T0..T6 tier for a pet shop Value using PetAutoLootConfig.Profiles[i].MinPrice.</summary>
    public static int ComputeTierForPrice(int petValue, PetAutoLootConfig? petsCfg = null) =>
        CosmeticsDropsEngine.ResolvePetPriceTier(petValue, petsCfg);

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

    public static string FormatAutoDepositCategories(PetLootProfile profile, bool russian = true)
    {
        var cats = ListEffectiveAutoDepositCategories(profile);
        if (cats.Count == 0) return russian ? "нет" : "none";
        return string.Join(", ", cats.Select(c => c switch
        {
            "currency" => russian ? "валюта" : "currency",
            "essences" => russian ? "эссенции" : "essences",
            "divination_cards" => russian ? "гад. карты" : "div cards",
            "scarabs" => russian ? "скарабеи" : "scarabs",
            "fragments" => russian ? "фрагменты" : "fragments",
            "maps" => russian ? "карты" : "maps",
            "uniques" => russian ? "уники" : "uniques",
            "rares" => russian ? "редкие" : "rares",
            _ => c,
        }));
    }

    public int[] ComputeCatalogPetTierCounts(CosmeticDropsConfig? dropsCfg = null, PetAutoLootConfig? petsCfg = null)
    {
        var d = dropsCfg ?? _state.Current.Cosmetics.Drops;
        var p = petsCfg ?? Cfg;
        var counts = new int[CosmeticTierUtil.TierCount];
        foreach (var c in _drops.Pets)
        {
            if (CosmeticsDropsEngine.IsExpiredPet(c) && !d.AllowExpiredPets) continue;
            var res = _drops.ResolveCosmeticTier(c, d, p);
            if (!res.Excluded && res.Tier is int t and >= CosmeticTierUtil.MinTier and <= CosmeticTierUtil.MaxTier)
                counts[t]++;
        }
        return counts;
    }

    /// <summary>Returns detailed tier summary for an account (live worn pets if online, else best owned pet).</summary>
    public (int? OwnTier, int? EffectiveTier, bool IsOnline, PetLootProfile EffectiveProfile, IReadOnlyList<string> WornPetNames, List<string> UnlockedCategories)
        GetAccountTierSummary(string account, AccountCosmeticSave? snapshot = null)
    {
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

    /// <summary>
    /// Computes the effective auto-deposit categories for a profile: strictly the intersection
    /// of categories enabled in regular auto-loot and in this profile's AutoDeposit config.
    /// </summary>
    public static List<string> ListEffectiveAutoDepositCategories(PetLootProfile profile)
    {
        var ad = profile.EffectiveAutoDeposit;
        if (!ad.Enabled || !ad.AnyCategoryEnabled) return [];
        var list = new List<string>(8);
        if (ad.Currency && (profile.BasicCurrency || profile.Splinters || profile.SpecialCurrency))
            list.Add("currency");
        if (ad.Essences && profile.Essences)
            list.Add("essences");
        if (ad.DivinationCards && profile.DivinationCards)
            list.Add("divination_cards");
        if (ad.Scarabs && profile.Scarabs)
            list.Add("scarabs");
        if (ad.Fragments && profile.Fragments)
            list.Add("fragments");
        if (ad.Maps && profile.Maps)
            list.Add("maps");
        if (ad.Uniques && profile.Uniques)
            list.Add("uniques");
        if (ad.Rares && profile.RareJewels)
            list.Add("rares");
        return list;
    }

    /// <summary>Computes account's theoretical tier based solely on best owned pet (null = no pet).</summary>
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
                var res = _drops.ResolveCosmeticTier(c, dropsCfg, cfg);
                if (res.Excluded || res.Tier is not int t) continue;
                if (bestOwnedTier is null || t < bestOwnedTier.Value)
                    bestOwnedTier = t;
            }
        }

        if (bestOwnedTier is null) return (null, null, noPet);
        var (effTier, effProfile, _) = ResolveEffectiveProfile(bestOwnedTier, cfg);
        return (bestOwnedTier, effTier, effProfile);
    }

    // ---- Movement Speed Hook ------------------------------------------------------------------

    internal static bool UsesInstantPickup(PetAutoLootConfig cfg, PetLootProfile tier, bool? preference) =>
        string.Equals(cfg.PickupMode, "instant", StringComparison.OrdinalIgnoreCase)
        || (cfg.AllowPlayerInstantToggle ? preference ?? tier.AllowInstant : tier.AllowInstant);

    double OnMovementSpeed(Player player, uint entityId, double speed)
    {
        if (!Cfg.Enabled || (_lifetime is not null && !_lifetime.IsActive) || !_states.TryGetValue(player, out var state)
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

    // ---- Item Categorization & Auto-Deposit Intersection --------------------------------------

    static bool IsScroll(ItemCatalog.BaseType type) =>
        type.Id.Equals("Metadata/Items/Currency/CurrencyIdentification", StringComparison.OrdinalIgnoreCase)
        || type.Id.Equals("Metadata/Items/Currency/CurrencyPortal", StringComparison.OrdinalIgnoreCase)
        || type.Name.Equals("Scroll of Wisdom", StringComparison.OrdinalIgnoreCase)
        || type.Name.Equals("Portal Scroll", StringComparison.OrdinalIgnoreCase);

    static string? ClassifyItem(WorldItemObject ground, ItemCatalog.BaseType type, bool ignoreScrolls,
        PetMapFilterConfig? filter, ItemCatalog items) =>
        ClassifyPetDrop(type, ground.Item, Game.IsGold(ground), ground.PlayerDropped, ignoreScrolls, filter, items);

    internal static string? ClassifyPetDrop(ItemCatalog.BaseType type, Item item, bool isGold, bool playerDropped,
        bool ignoreScrolls, PetMapFilterConfig? filter, ItemCatalog items)
    {
        if (filter is not { Enabled: true })
            return ClassifyDrop(type, item.Rarity, isGold, playerDropped, ignoreScrolls);
        if (playerDropped || type.Quest is not null) return null;

        // Special content shares the profile's maps permission, with its own opt-ins and no tier or rarity test.
        if (type.Class == "HeistContract") return filter.HeistContracts ? "maps" : null;
        if (type.Class == "HeistBlueprint") return filter.HeistBlueprints ? "maps" : null;
        if (type.Class == "ExpeditionLogbook" || type.Id == "Metadata/Items/Expedition/ExpeditionLogbook")
            return filter.ExpeditionLogbooks ? "maps" : null;
        if (type.Id is "Metadata/Items/Deepwater/ChartSandy" or "Metadata/Items/Deepwater/ChartCoralForest"
            or "Metadata/Items/Deepwater/ChartCoralReef") return filter.DeepwaterCharts ? "maps" : null;

        string? category = ClassifyDrop(type, item.Rarity, isGold, false, ignoreScrolls);
        if (category != "maps") return category;
        bool rarityAllowed = item.Rarity switch
        {
            ItemRarity.Normal => filter.Normal,
            ItemRarity.Magic => filter.Magic,
            ItemRarity.Rare => filter.Rare,
            ItemRarity.Unique => filter.Unique,
            _ => false,
        };
        if (!rarityAllowed || item.Corrupted && !filter.Corrupted) return null;
        var rules = items.Stash;
        int tier = rules.MapTier(type.Hash) ?? Game.MapDevices?.AreaOf(type.Hash)?.Tier
            ?? LootAntiClutterEngine.ResolveMapTierFromId(type.Id);
        if (tier < filter.MinMapTier
            || !filter.Nightmare && type.Id == "Metadata/Items/Maps/MapKeyNightmareBoss"
            || !filter.Guardian && (type.Id == "Metadata/Items/Maps/MapKeyShaperGuardian" || rules.GuardianOf(item).Group > 0)
            || filter.SkipBlightedMaps && rules.IsBlightedMap(item)
            || filter.SkipDeliriousMaps && rules.IsDeliriousMap(item)) return null;
        return category;
    }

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
            || cls.Equals("Breachstone", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("NecropolisPack", StringComparison.OrdinalIgnoreCase)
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

    internal static bool IsCategoryAllowed(string category, EffectivePetProfile profile)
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

    internal static string? MapLootCategoryToAutoDepositKey(string lootCategory) => lootCategory switch
    {
        "basic_currency" or "splinters" or "special_currency" => "currency",
        "essences" => "essences",
        "divination_cards" => "divination_cards",
        "scarabs" => "scarabs",
        "fragments" => "fragments",
        "maps" => "maps",
        "uniques" => "uniques",
        "rare_jewels" => "rares",
        _ => null, // gold always goes through core AccountStash.AddGold
    };

    internal static bool IsAutoDepositCategoryAllowed(string lootCategory, PetAutoDepositProfile ad)
    {
        if (!ad.Enabled) return false;
        return MapLootCategoryToAutoDepositKey(lootCategory) switch
        {
            "currency" => ad.Currency,
            "essences" => ad.Essences,
            "divination_cards" => ad.DivinationCards,
            "scarabs" => ad.Scarabs,
            "fragments" => ad.Fragments,
            "maps" => ad.Maps,
            "uniques" => ad.Uniques,
            "rares" => ad.Rares,
            _ => false,
        };
    }

    /// <summary>
    /// Strict O(1) fast-path gate before any allocation or AccountStash lookup.
    /// </summary>
    internal static bool ShouldAttemptAutoDeposit(Player player, PetAutoLootConfig cfg, EffectivePetProfile profile, string lootCategory)
    {
        if (!cfg.AutoDepositEnabled) return false;
        if (!profile.HasPet) return false; // NoPet can NEVER auto-deposit
        var ad = profile.EffectiveProfile.EffectiveAutoDeposit;
        if (!ad.Enabled) return false;
        if (!IsCategoryAllowed(lootCategory, profile)) return false;
        if (!IsAutoDepositCategoryAllowed(lootCategory, ad)) return false;
        if (player.Character.Ssf && !cfg.AutoDepositAllowInSsf) return false;
        if (cfg.AutoDepositRequirePlayerOptIn && !profile.AutoDepositOptIn) return false;
        return true;
    }

    // ---- Area Tick Loop -----------------------------------------------------------------------

    bool IsPlayerActive(Player player) =>
        (_lifetime is null || _lifetime.IsActive)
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

    internal static int MinimumStack(PetAutoLootConfig cfg, ItemCatalog.BaseType type)
    {
        if (cfg.ItemRules is not { Count: > 0 } rules) return 1;
        if (rules.TryGetValue(type.Id, out int minimum) || rules.TryGetValue(type.Name, out minimum)) return minimum;
        return 1;
    }

    internal static bool MeetsRule(PetAutoLootConfig cfg, ItemCatalog.BaseType type, int stack)
    {
        int min = MinimumStack(cfg, type);
        return min > 0 && Math.Max(1, stack) >= min;
    }

    internal string NearbyText(Player player, bool ru)
    {
        var cfg = Cfg;
        if (!cfg.Enabled || !IsPlayerActive(player)) return ru ? "Автосбор недоступен." : "Auto-loot is unavailable.";
        var profile = GetProfile(player);
        var pos = player.Walk.Position(Game.AreaTime(player));
        var items = Game.ItemsFor(player);
        bool thematic = cfg.ThematicBonusEnabled && IsAreaThematic(player, profile);
        int radius = cfg.ThematicBonusEnabled
            ? Math.Clamp((int)Math.Ceiling(profile.EffectiveRange * (1 + cfg.ThematicRangeBonusPct / 100)), 5, 160)
            : profile.EffectiveRange;
        var nearby = new List<(double Distance, string Text)>(9);
        foreach (var (id, ground) in player.Instance.Ground.Within(pos.X, pos.Y, radius, _ => true))
        {
            if (ground.PlayerDropped || !IsVisibleAndAllowed(player, id) || !Game.IsGroundItemPublishedTo(player, id)
                || !Game.CanClaimGroundItem(player, id) || items.ByHash(ground.Item.TypeHash) is not { Quest: null } type) continue;
            double distance = Distance(pos.X, pos.Y, ground.GridX, ground.GridY);
            if (distance > radius || distance > profile.EffectiveRange
                && !thematic && !(cfg.ThematicBonusEnabled && IsItemThematic(type, profile))) continue;
            if (nearby.Count == 8 && distance >= nearby[^1].Distance) continue;
            string? category = ClassifyItem(ground, type, profile.IgnoreScrolls, cfg.MapFilter, items);
            if (category is null) continue;
            int stack = Math.Max(1, (int)ground.Item.StackSize);
            int min = MinimumStack(cfg, type);
            string status = !profile.PlayerEnabled || !IsCategoryAllowed(category, profile)
                || !profile.HasPet && !profile.InstantPickup ? (ru ? "выкл." : "off")
                : min <= 0 ? (ru ? "запрет" : "blocked")
                : stack < min ? (ru ? $"нужно {min}" : $"min {min}") : (ru ? "подбор" : "eligible");
            string text = $"{type.Name} ×{stack} · {status}";
            nearby.Add((distance, text));
            nearby.Sort(static (a, b) => a.Distance.CompareTo(b.Distance));
            if (nearby.Count > 8) nearby.RemoveAt(8);
        }
        if (nearby.Count == 0) return ru ? "Поблизости нет видимой добычи для автосбора." : "No visible auto-loot drops nearby.";
        return (ru ? $"Добыча рядом · задержка {cfg.PickupDelaySeconds:0.##} с" : $"Nearby drops · delay {cfg.PickupDelaySeconds:0.##} s")
            + "\n" + string.Join("\n", nearby.Select(x => x.Text));
    }

    void ScanNearby(Player player, EffectivePetProfile profile, PetAutoLootConfig cfg, RunState state)
    {
        var pos = player.Walk.Position(Game.AreaTime(player));
        var items = Game.ItemsFor(player);
        bool areaThematic = cfg.ThematicBonusEnabled && IsAreaThematic(player, profile);
        double bonusFactor = cfg.ThematicBonusEnabled ? 1.0 + cfg.ThematicRangeBonusPct / 100.0 : 1.0;
        int baseRange = profile.EffectiveRange;
        int maxSearchRange = Math.Clamp((int)Math.Ceiling(baseRange * bonusFactor), 5, 160);

        // Keep in-flight walking orders across pages, not a list of the entire area.
        if (state.PetTasks.IsEmpty) state.Nearby.Clear();
        else
        {
            state.Claimed.Clear();
            foreach (var order in state.PetTasks) state.Claimed.Add(order.Value.ItemId);
            foreach (var pair in state.Nearby)
                if (!state.Claimed.Contains(pair.Key)) state.Nearby.Remove(pair.Key);
        }
        state.Instant.Clear();
        state.InstantIndex = 0;
        state.Sweep(player, cfg.PickupDelaySeconds);
        state.Page ??= player.Instance.Ground.Within(pos.X, pos.Y, maxSearchRange, static _ => true);
        int stop = Math.Min(state.Page.Count, state.PageIndex + 256);
        while (state.PageIndex < stop && state.BudgetAvailable)
        {
            var (id, ground) = state.Page[state.PageIndex++];
            if (!ReferenceEquals(player.Instance.Ground.Get(id), ground)) continue;
            if (!IsVisibleAndAllowed(player, id)) continue;
            if (items.ByHash(ground.Item.TypeHash) is not { } type) continue;
            string? cat = ClassifyItem(ground, type, profile.IgnoreScrolls, cfg.MapFilter, items);
            if (cat is null || !IsCategoryAllowed(cat, profile) || !MeetsRule(cfg, type, ground.Item.StackSize)) continue;
            if (ShouldSkipFull(player, cfg, profile, state, ground, cat)) continue;

            bool thematic = areaThematic || (cfg.ThematicBonusEnabled && IsItemThematic(type, profile));
            int allowedRange = thematic ? maxSearchRange : baseRange;
            if (Distance(pos.X, pos.Y, ground.GridX, ground.GridY) > allowedRange) continue;
            if (cfg.PickupDelaySeconds > 0 && (!Game.IsGroundItemPublishedTo(player, id)
                || !state.DelayElapsed(id, cfg.PickupDelaySeconds))) continue;

            var candidate = new GroundCandidate(id, ground, type, cat, thematic);
            if (profile.InstantPickup) state.Instant.Add(candidate);
            else state.Nearby[id] = candidate;
        }
        if (state.PageIndex == state.Page.Count)
        {
            state.Page = null;
            state.PageIndex = 0;
        }
        if (state.Instant.Count > 1)
            state.Instant.Sort((a, b) => Distance(pos.X, pos.Y, a.Item.GridX, a.Item.GridY)
                .CompareTo(Distance(pos.X, pos.Y, b.Item.GridX, b.Item.GridY)));
    }

    internal RunState StateFor(Player player) => _states.GetValue(player, static _ => new RunState());

    internal Task TickAsync(Player player, double seconds)
    {
        var cfg = Cfg;
        return cfg.Enabled && Volatile.Read(ref _disposed) == 0 ? TickEnabledAsync(player, seconds, cfg) : Task.CompletedTask;
    }

    Task<bool> WalkTo(Player player, uint id, (int X, int Y) destination) =>
        CosmeticsFeature.WalkPetTo(player, id, destination, () => Cfg.Enabled && IsPlayerActive(player));

    async Task TickEnabledAsync(Player player, double seconds, PetAutoLootConfig cfg)
    {
        var state = StateFor(player);
        if (!state.Gate.Wait(0)) return;
        try
        {
            state.BeginBudget();
            var profile = GetProfile(player);
            state.BindInstance(player.Instance);
            if (!profile.PlayerEnabled || !profile.EffectiveProfile.AnyCategoryEnabled || !IsPlayerActive(player)
                || !profile.HasPet && !profile.InstantPickup)
            {
                if (!state.PetTasks.IsEmpty) state.PetTasks.Clear();
                state.ScannedProfile = null;
                state.FirstSeen = null;
                state.Page = null;
                state.Instant.Clear();
                state.Nearby.Clear();
                return;
            }

            state.Seconds += Math.Max(0, seconds);
            state.InventoryChanged(Game.ItemsOf(player).Changes, Game.ExpandedInventoryGranted(player));
            if (!state.BudgetAvailable) return;
            bool changed = !ReferenceEquals(profile, state.ScannedProfile);
            if (changed)
            {
                state.ResetStash();
                state.Page = null;
                state.PageIndex = 0;
                state.Instant.Clear();
                state.Nearby.Clear();
            }
            if (changed || state.InstantIndex >= state.Instant.Count
                && (state.Page is not null || state.Seconds >= state.NextScan))
            {
                foreach (var pair in state.RetryAfter)
                    if (pair.Value <= state.Seconds) state.RetryAfter.Remove(pair.Key);
                ScanNearby(player, profile, cfg, state);
                state.NextScan = state.Seconds + 0.13;
                state.ScannedProfile = profile;
            }

            if (!state.BudgetAvailable) return;
            if (profile.InstantPickup)
            {
                if (!state.PetTasks.IsEmpty) state.PetTasks.Clear();
                while (state.BudgetAvailable && state.InstantIndex < state.Instant.Count)
                {
                    var drop = state.Instant[state.InstantIndex++];
                    if (state.RetryAfter.ContainsKey(drop.Id)) continue;
                    if (ShouldSkipFull(player, cfg, profile, state, drop)) continue;
                    int prior = state.Attempts;
                    if (await TryPickupItemAsync(player, drop, state)) continue;
                    if (!state.TimeRemaining && prior == state.Attempts) { state.InstantIndex--; return; }
                    if (!state.Blocked(drop.Item.Item) && !state.StashPaused(drop.Item.Item))
                        state.RetryAfter[drop.Id] = state.Seconds + 3.0;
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
                if (!state.BudgetAvailable) return;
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
                    if (await TryPickupItemAsync(player, drop, state)) nearbyById.Remove(drop.Id);
                    else state.RetryAfter[drop.Id] = state.Seconds + 2.5;
                }
                else
                {
                    state.RetryAfter[task.ItemId] = state.Seconds + (drop is null ? 0.5 : 2);
                }
            }

            foreach (uint petId in livePets)
            {
                if (!state.BudgetAvailable) return;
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
                    if (!CanDispatch(cand.Id, claimedItems, state.RetryAfter)
                        || ShouldSkipFull(player, cfg, profile, state, cand)) continue;
                    double dist = Distance(petPos.X, petPos.Y, cand.Item.GridX, cand.Item.GridY);
                    if (dist < bestDist) { bestDist = dist; best = cand; }
                }

                if (best is null) break;

                claimedItems.Add(best.Id);
                if (bestDist <= 2.5)
                {
                    if (await TryPickupItemAsync(player, best, state)) nearbyById.Remove(best.Id);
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

    // ---- Transactional Anti-Dupe Auto-Deposit + Standard Pickup -------------------------------

    internal Action<Player, WorldItemObject, long>? PickedUp;

    AutoDepositOutcome HandleFullStashFallback(PetAutoLootConfig cfg, uint groundId, RunState? runState, Item item)
    {
        runState?.PauseStash(item);
        if (string.Equals(cfg.AutoDepositFallback, "ground", StringComparison.OrdinalIgnoreCase))
        {
            if (runState is null || runState.ReportedGroundFallbacks.Add(groundId))
                Interlocked.Increment(ref _adFallbackGround);
            return AutoDepositOutcome.LeftOnGround;
        }
        return AutoDepositOutcome.FallbackToInventory;
    }

    internal async Task<AutoDepositOutcome> TryAutoDepositGroundItemAsync(
        Player player,
        uint groundId,
        WorldItemObject expectedItem,
        ItemCatalog.BaseType type,
        string lootCategory,
        PetAutoLootConfig cfg,
        EffectivePetProfile profile,
        RunState? runState = null,
        AutoDepositHooks? hooks = null)
    {
        // 1. O(1) early exit — zero allocations, zero AccountStash lookups when off or ineligible
        if (Game.IsGold(expectedItem) || !ShouldAttemptAutoDeposit(player, cfg, profile, lootCategory)
            || !MeetsRule(cfg, type, expectedItem.Item.StackSize))
            return AutoDepositOutcome.Skipped;

        if (hooks is null && !IsPlayerActive(player))
            return AutoDepositOutcome.NotClaimableOrFailed;
        if (player.Closed || player.LeavingArea || player.PlayerLife <= 0 || Game.HardcoreProgressBlocked(player))
            return AutoDepositOutcome.NotClaimableOrFailed;

        var canClaim = hooks?.CanClaim ?? Game.CanClaimGroundItem;
        var isPublished = hooks?.IsPublished ?? Game.IsGroundItemPublishedTo;
        var personalStash = hooks?.PersonalStash ?? Game.PersonalStashOf;
        var shapeOf = hooks?.ShapeOf ?? Game.ShapeOf;

        // 2. Pre-claim ownership, publication, and personal-stash isolation checks
        if (!canClaim(player, groundId) || !isPublished(player, groundId))
            return AutoDepositOutcome.NotClaimableOrFailed;

        var expectedInstance = player.Instance;
        if (!ReferenceEquals(expectedInstance.Ground.Get(groundId), expectedItem))
            return AutoDepositOutcome.NotClaimableOrFailed;

        string expectedAccount = PersonalStashRouter.PlayerAccount(player);
        string expectedLeague = PersonalStashRouter.PlayerLeague(player);
        var stash = personalStash(player);
        if (hooks is null)
        {
            if (!PersonalStashRouter.ValidatePlayerPersonalStash(player, stash, cfg.AutoDepositAllowInSsf))
                return AutoDepositOutcome.FallbackToInventory;
        }
        else
        {
            if (!PersonalStashRouter.IsPersonalStash(stash) || (player.Character.Ssf && !cfg.AutoDepositAllowInSsf))
                return AutoDepositOutcome.FallbackToInventory;
        }

        if (shapeOf(expectedItem.Item) is not { } shape)
            return HandleFullStashFallback(cfg, groundId, runState, expectedItem.Item);

        bool isStackable = shape.MaxStack > 1 || expectedItem.Item.Components.Contains("Stack");

        // Pre-resolve candidate tabs & stack limits BEFORE taking the ground item or AccountStash lock
        var candidateParents = PersonalStashRouter.EnumerateCandidateTabs(
            player, stash, expectedItem.Item, shapeOf, DepositEngine, cfg.AutoDepositNormalTabFallback, Game.ItemsFor(player));
        if (candidateParents.Count == 0)
            return HandleFullStashFallback(cfg, groundId, runState, expectedItem.Item);

        var prefetched = new List<PrefetchedTab>(candidateParents.Count);
        foreach (int parentTab in candidateParents)
        {
            int physTab = PersonalStashRouter.ResolvePhysicalTab(stash, parentTab, expectedItem.Item, shapeOf);
            if (physTab < 0) continue;
            if (isStackable)
            {
                var limits = stash.ResolveStackLimits(physTab, expectedItem.Item, shapeOf);
                if (limits is null) continue;
                prefetched.Add(new PrefetchedTab(parentTab, physTab, limits));
            }
            else
            {
                if (hooks?.ForcePlaceCell is null && stash.CellFor(physTab, expectedItem.Item, shapeOf) is null)
                    continue;
                prefetched.Add(new PrefetchedTab(parentTab, physTab, null));
            }
        }
        if (prefetched.Count == 0)
            return HandleFullStashFallback(cfg, groundId, runState, expectedItem.Item);

        // 3. Atomic ground capture under InstanceGround lock (eliminates dual-pet & manual pickup races)
        var ground = expectedInstance.Ground;
        (object? By, bool Shared) origin = (null, true);
        GroundAllocation? held = null;
        var taken = ground.Take(groundId, expectedItem, () =>
        {
            if (hooks is null && !IsPlayerActive(player)) return false;
            if (player.Closed || player.LeavingArea || player.PlayerLife <= 0 || Game.HardcoreProgressBlocked(player)) return false;
            if (!ReferenceEquals(player.Instance, expectedInstance)) return false;
            if (!string.Equals(PersonalStashRouter.PlayerLeague(player), expectedLeague, StringComparison.Ordinal)) return false;
            if (!canClaim(player, groundId) || !isPublished(player, groundId)) return false;
            origin = ground.Origin(groundId);
            held = ground.AllocationOf(groundId);
            return true;
        });
        if (taken is null) return AutoDepositOutcome.NotClaimableOrFailed;

        // 4. Transactional SQLite save via Saves.Atomically (with strict anti-displacement guard)
        CommitDepositResult? committed;
        bool abortedByStateChange = false;
        try
        {
            committed = Saves.Atomically(() =>
            {
                if (player.Closed || player.LeavingArea || player.PlayerLife <= 0 || Game.HardcoreProgressBlocked(player)
                    || !ReferenceEquals(player.Instance, expectedInstance)
                    || !string.Equals(PersonalStashRouter.PlayerLeague(player), expectedLeague, StringComparison.Ordinal)
                    || !string.Equals(PersonalStashRouter.PlayerAccount(player), expectedAccount, StringComparison.Ordinal)
                    || (player.Character.Ssf && !cfg.AutoDepositAllowInSsf)
                    || !PersonalStashRouter.IsPersonalStash(stash)
                    || !ReferenceEquals(stash, personalStash(player)))
                {
                    abortedByStateChange = true;
                    return (CommitDepositResult?)null;
                }

                foreach (var cand in prefetched)
                {
                    int destTab = PersonalStashRouter.ResolvePhysicalTab(stash, cand.ParentTab, taken.Item, shapeOf);
                    if (destTab < 0) continue;

                    if (isStackable)
                    {
                        if (cand.Limits is not { } resolved
                            || destTab != cand.PrefetchedPhysTab
                            || resolved.TabType != stash.TabType(destTab))
                            continue;

                        var stacked = stash.AddStacked(destTab, taken.Item, shapeOf, out _, resolved);
                        if (stacked is null || stacked.Left >= taken.Item.StackSize) continue;

                        int moved = taken.Item.StackSize - stacked.Left;
                        hooks?.BeforeCommitInTx?.Invoke(stash, destTab);
                        return new CommitDepositResult(destTab, stacked.Changed, stacked.Added, stacked.Left, moved);
                    }
                    else
                    {
                        var cell = hooks?.ForcePlaceCell?.Invoke(stash, destTab)
                            ?? stash.CellFor(destTab, taken.Item, shapeOf);
                        if (cell is not { } spot) continue;

                        var placedRes = stash.Place(destTab, spot.X, spot.Y, new InventoryItem(0, spot.X, spot.Y, taken.Item), shapeOf, out _);
                        if (placedRes is null) continue;
                        if (placedRes.Value.Displaced is not null)
                            throw new InvalidOperationException($"Auto-deposit refused to displace an existing item in tab {destTab} at ({spot.X},{spot.Y})");

                        hooks?.BeforeCommitInTx?.Invoke(stash, destTab);
                        return new CommitDepositResult(destTab, [], [placedRes.Value.Placed], 0, Math.Max(1, (int)taken.Item.StackSize));
                    }
                }
                return null;
            });
        }
        catch (Exception ex)
        {
            // 5a. Rollback on transaction failure/exception: restore original ground object with exact allocation & 0 DropFeed duplicates
            using (DropFeedService.Suppress())
                ground.Restore(groundId, taken, origin.By, origin.Shared, held);
            _log($"[pets] auto-deposit save rolled back for {type.Name}: {ex.Message}");
            return AutoDepositOutcome.NotClaimableOrFailed;
        }

        if (committed is null)
        {
            // 5b. Stash full or player state changed mid-flight (no SQLite mutation): restore untouched original ground object
            using (DropFeedService.Suppress())
                ground.Restore(groundId, taken, origin.By, origin.Shared, held);
            if (abortedByStateChange) return AutoDepositOutcome.NotClaimableOrFailed;
            return HandleFullStashFallback(cfg, groundId, runState, expectedItem.Item);
        }

        // === POINT OF NO RETURN: SQLite transaction committed. NEVER call ground.Restore beyond this point! ===

        // 5c. Partial stack remainder (Stacking.Left > 0): restore ONLY remainder with original allocation & 0 DropFeed duplicates
        WorldItemObject? rest = null;
        uint restId = 0;
        if (committed.Left > 0)
        {
            rest = taken with { Item = taken.Item with { StackSize = (ushort)committed.Left } };
            using (DropFeedService.Suppress())
            {
                restId = ground.Add(rest, origin.By, shared: origin.Shared, justDropped: false);
                ground.Allocate(restId, held);
            }
        }

        // 7. Telemetry strictly once per committed item
        RecordAutoDepositCommit(lootCategory, committed.Moved);
        PickedUp?.Invoke(player, taken, committed.Moved);

        // 6. Client sync strictly AFTER commit — network errors NEVER trigger Ground.Restore (anti-dupe!)
        try
        {
            if (rest is not null && restId != 0)
            {
                if (hooks?.SendRest is not null)
                    await hooks.SendRest(player, restId, rest);
                else
                    await Game.SendGroundItem(player, restId, rest,
                        $"0x02bb pet auto-deposit remainder 0x{restId:x} from 0x{groundId:x}", justDropped: false);
            }

            if (hooks?.SendRemoval is not null)
                await hooks.SendRemoval(player, groundId);
            else
                await Game.SendWorldRemoval(player, groundId, $"0x02bd pet auto-deposit 0x{groundId:x}");

            uint[] gone = committed.Changed.Count == 0 ? [] : [.. committed.Changed.Select(i => i.Id)];
            IReadOnlyList<InventoryItem> now = committed.Changed.Count == 0
                ? committed.Added
                : [.. committed.Changed, .. committed.Added];

            if (hooks?.SendTabChange is not null)
                await hooks.SendTabChange(player, stash, committed.DestTab, gone, now);
            else
                await Game.SendTabChange(player, stash, committed.DestTab, gone, now,
                    $"0x00bf pet auto-deposit {type.Name} -> tab {committed.DestTab}");
        }
        catch (Exception ex)
        {
            _log($"[pets] auto-deposit client sync failed after commit for {type.Name}: {ex.Message}");
        }

        return AutoDepositOutcome.Deposited;
    }

    static bool ShouldSkipFull(Player player, PetAutoLootConfig cfg, EffectivePetProfile profile,
        RunState state, GroundCandidate drop) => ShouldSkipFull(player, cfg, profile, state, drop.Item, drop.Category);

    static bool ShouldSkipFull(Player player, PetAutoLootConfig cfg, EffectivePetProfile profile,
        RunState state, WorldItemObject ground, string category)
    {
        if (Game.IsGold(ground)) return false;
        bool full = state.Blocked(ground.Item);
        bool paused = state.StashPaused(ground.Item);
        if (!full && !paused) return false;
        if (!ShouldAttemptAutoDeposit(player, cfg, profile, category)) return full;
        return paused && (full || string.Equals(cfg.AutoDepositFallback, "ground", StringComparison.OrdinalIgnoreCase));
    }

    async Task<bool> TryPickupItemAsync(Player player, GroundCandidate drop, RunState runState)
    {
        if (!runState.BudgetAvailable) return false;
        if (!IsPlayerActive(player) || !IsVisibleAndAllowed(player, drop.Id)) return false;
        if (!ReferenceEquals(player.Instance.Ground.Get(drop.Id), drop.Item)) return false;
        var pos = player.Walk.Position(Game.AreaTime(player));
        var cfg = Cfg;
        var profile = GetProfile(player);
        var range = drop.IsThematic
            ? Math.Clamp((int)Math.Ceiling(profile.EffectiveRange * (1 + cfg.ThematicRangeBonusPct / 100.0)), 5, 160)
            : profile.EffectiveRange;
        if (!cfg.Enabled || !profile.PlayerEnabled || !profile.HasPet && !profile.InstantPickup
            || !IsCategoryAllowed(drop.Category, profile)
            // A queued walk may outlive a change to the map filter, including its master switch.
            || (cfg.MapFilter is { Enabled: true } || drop.Category == "maps" && drop.Type.Class is not ("Map" or "MapKey"))
                && ClassifyItem(drop.Item, drop.Type, profile.IgnoreScrolls, cfg.MapFilter, Game.ItemsFor(player)) != drop.Category
            || !MeetsRule(cfg, drop.Type, drop.Item.Item.StackSize)
            || cfg.PickupDelaySeconds > 0 && (!Game.IsGroundItemPublishedTo(player, drop.Id)
                || !runState.DelayElapsed(drop.Id, cfg.PickupDelaySeconds))
            || Distance(pos.X, pos.Y, drop.Item.GridX, drop.Item.GridY) > range) return false;

        // Try transactional auto-deposit first (O(1) instant skip when disabled / NoPet / Gold / ineligible)
        if (ShouldSkipFull(player, cfg, profile, runState, drop) || !runState.BudgetAvailable) return false;
        runState.Attempts++;
        bool wasAutoDepositFallback = false;
        if (cfg.AutoDepositEnabled && !Game.IsGold(drop.Item))
        {
            var adOutcome = await TryAutoDepositGroundItemAsync(player, drop.Id, drop.Item, drop.Type, drop.Category, cfg, profile, runState);
            switch (adOutcome)
            {
                case AutoDepositOutcome.Deposited:
                    runState.Successes++;
                    return true;
                case AutoDepositOutcome.LeftOnGround:
                case AutoDepositOutcome.NotClaimableOrFailed:
                    return false;
                case AutoDepositOutcome.FallbackToInventory:
                    wasAutoDepositFallback = true;
                    break;
            }
        }

        if (!runState.TimeRemaining || (!Game.IsGold(drop.Item) && runState.Blocked(drop.Item.Item))) return false;
        bool picked = await TryPickupToInventoryAsync(player, drop, runState);
        if (picked)
        {
            runState.Successes++;
            runState.InventoryChanged(Game.ItemsOf(player).Changes, Game.ExpandedInventoryGranted(player));
        }
        if (picked && wasAutoDepositFallback)
            Interlocked.Increment(ref _adFallbackInventory);
        return picked;
    }

    internal async Task<bool> TryPickupToInventoryAsync(Player player, GroundCandidate drop, RunState? state = null)
    {
        if (Game.IsGold(drop.Item) || drop.Type.MaxStack > 1)
        {
            var pickup = Game.TakeGroundStack(player, drop.Id, drop.Item, out bool inventoryFull);
            if (inventoryFull) state?.Block(drop.Item.Item);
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
        if (cell is null)
        {
            state?.Block(drop.Item.Item);
            return false;
        }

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
        (object? By, bool Shared) origin = (null, true);
        GroundAllocation? held = null;
        if (ground.Take(id, item, () =>
        {
            var o = ground.Origin(id);
            if ((!o.Shared && !ReferenceEquals(o.By, player)) || ground.AllocatedToOther(id, player)) return false;
            origin = o;
            held = ground.AllocationOf(id);
            return true;
        }) is null) return null;
        return Game.KeepOnGroundIfNotSaved(player, item, save, id, origin, held);
    }

    static double Distance(int x, int y, int toX, int toY)
    {
        double dx = (double)x - toX;
        double dy = (double)y - toY;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // ---- Chat Commands & Summaries ------------------------------------------------------------

    public string HandleDepositCommand(Player player, string[] args)
    {
        bool ru = InGameText.IsRu;
        var cfg = Cfg;
        var prefs = PrefsOf(player);
        string sub = args.Length >= 2 ? args[1].Trim().ToLowerInvariant() : "";

        if (sub is "on" or "off")
        {
            bool enable = sub == "on";
            lock (prefs) prefs.AutoDepositOptIn = enable;
            SavePrefs(player, prefs);
            var profAfter = GetProfile(player);
            string baseMsg = enable
                ? InGameText.L(ru, "Авто-депозит питомцем: ВКЛ для вашего аккаунта.", "Pet auto-deposit: ON for your account.")
                : InGameText.L(ru, "Авто-депозит питомцем: ВЫКЛ для вашего аккаунта.", "Pet auto-deposit: OFF for your account.");
            if (enable && !cfg.AutoDepositEnabled)
                baseMsg += " " + InGameText.L(ru, "(На сервере авто-депозит сейчас отключён.)", "(Server auto-deposit is currently OFF.)");
            else if (enable && (!profAfter.HasPet || !profAfter.EffectiveProfile.EffectiveAutoDeposit.Enabled))
                baseMsg += " " + InGameText.L(ru, "(Для текущего тира питомца авто-депозит недоступен.)", "(Auto-deposit is not enabled for your current pet tier.)");
            else if (enable && player.Character.Ssf && !cfg.AutoDepositAllowInSsf)
                baseMsg += " " + InGameText.L(ru, "(В лиге SSF авто-депозит отключён сервером.)", "(Auto-deposit is disabled in SSF by server rules.)");
            return baseMsg;
        }

        if (sub.Length == 0 || sub == "status")
        {
            var prof = GetProfile(player);
            return BuildPetDepositStatusText(prof, cfg, player.Character.Ssf);
        }

        return InGameText.L(ru,
            "Использование: /pet deposit [on | off]",
            "Usage: /pet deposit [on | off]");
    }

    public static string BuildPetDepositStatusText(EffectivePetProfile prof, PetAutoLootConfig cfg, bool isSsf)
    {
        bool ru = InGameText.IsRu;
        string tierLabel = prof.OwnTier is int ot
            ? InGameText.L(ru, $"T{ot} ({PetTierName(ot, true)})", $"T{ot} ({PetTierName(ot, false)})")
            : InGameText.L(ru, "Без питомца", "No pet");

        bool tierEnabled = prof.HasPet && prof.EffectiveProfile.EffectiveAutoDeposit.Enabled;
        bool ssfBlocked = isSsf && !cfg.AutoDepositAllowInSsf;
        bool optInReady = !cfg.AutoDepositRequirePlayerOptIn || prof.AutoDepositOptIn;
        bool effectiveActive = cfg.Enabled && cfg.AutoDepositEnabled && tierEnabled && !ssfBlocked && optInReady;

        string stateStr = effectiveActive
            ? InGameText.L(ru, "АКТИВЕН", "ACTIVE")
            : !cfg.Enabled || !cfg.AutoDepositEnabled
                ? InGameText.L(ru, "выкл. на сервере", "disabled on server")
                : !prof.HasPet
                    ? InGameText.L(ru, "недоступен без питомца", "unavailable without a pet")
                    : !tierEnabled
                        ? InGameText.L(ru, $"недоступен на тире T{prof.OwnTier}", $"not enabled on tier T{prof.OwnTier}")
                        : ssfBlocked
                            ? InGameText.L(ru, "отключён в SSF", "disabled in SSF")
                            : InGameText.L(ru, "выкл. игроком (/pet deposit on)", "opted out (/pet deposit on)");

        string catsStr = tierEnabled
            ? FormatAutoDepositCategories(prof.EffectiveProfile, ru)
            : InGameText.L(ru, "нет", "none");

        string fbStr = string.Equals(cfg.AutoDepositFallback, "ground", StringComparison.OrdinalIgnoreCase)
            ? InGameText.L(ru, "оставлять на земле", "leave on ground")
            : InGameText.L(ru, "в инвентарь (иначе на земле)", "inventory (else ground)");

        string playerFlag = cfg.AutoDepositRequirePlayerOptIn
            ? (prof.AutoDepositOptIn ? InGameText.L(ru, "ВКЛ", "ON") : InGameText.L(ru, "ВЫКЛ", "OFF"))
            : InGameText.L(ru, "авто (по правилам сервера)", "auto (server policy)");

        return InGameText.L(ru,
            $"Авто-депозит: {stateStr} | Тир пета: {tierLabel} | Ваш статус: {playerFlag}\nКатегории: {catsStr} | При полном сундуке: {fbStr}\nУправление: /pet deposit on | off",
            $"Auto-Deposit: {stateStr} | Pet tier: {tierLabel} | Your status: {playerFlag}\nCategories: {catsStr} | Full stash fallback: {fbStr}\nToggle: /pet deposit on | off");
    }

    public string BuildAdminSummary()
    {
        var d = _state.Current.Cosmetics.Drops;
        var p = Cfg;
        string roll = d.TierSystem?.RollMode ?? "tiered";
        return $"[balance-studio] Cosmetics Drops: {(d.Enabled ? $"ON ({d.Mode}/{roll}, boxes={(d.AllowMysteryBoxes ? "ON" : "OFF")}, FirstPetBoost={(d.FirstPetBoost.Enabled ? "ON" : "OFF")})" : "OFF")} | "
             + $"Pet Auto-Loot: {(p.Enabled ? $"ON ({p.ProgressionMode}, {p.PickupMode}, 2-slots={(p.ParallelDualPets ? "parallel" : "single")}, autoDeposit={(p.AutoDepositEnabled ? $"ON/{p.AutoDepositFallback}" : "OFF")}, thematic={(p.ThematicBonusEnabled ? $"+{p.ThematicRangeBonusPct}%R/+{p.ThematicSpeedBonusPct}%S" : "OFF")})" : "OFF")}";
    }

    public static string BuildPetUnlockChatSuffix(CosmeticEntry pet, int ownTier, PetAutoLootConfig petsCfg, int ownedPetsCount, string? sourceLabel)
    {
        bool ru = InGameText.IsRu;
        int clamped = Math.Clamp(ownTier, CosmeticTierUtil.MinTier, CosmeticTierUtil.MaxTier);
        string tierName = PetTierName(clamped, russian: ru);
        var (_, profile, _) = ResolveEffectiveProfile(clamped, petsCfg);
        string cats = FormatTierCategories(profile, russian: ru);
        string srcPart = string.IsNullOrWhiteSpace(sourceLabel) ? "" : $" · {sourceLabel}";
        string adPart = petsCfg.AutoDepositEnabled && profile.EffectiveAutoDeposit.Enabled
            ? InGameText.L(ru, " · Авто-депозит: доступен", " · Auto-deposit: available")
            : "";
        return InGameText.L(ru,
            $"[T{clamped} · {tierName} · цена {pet.Value}{srcPart}] · Автосбор: {cats}{adPart} · Петов: {ownedPetsCount}",
            $"[T{clamped} · {tierName} · price {pet.Value}{srcPart}] · Auto-loot: {cats}{adPart} · Pets: {ownedPetsCount}");
    }

    public static string BuildPetStatusText(
        EffectivePetProfile prof,
        PetAutoLootConfig cfg,
        IReadOnlyList<(string Name, int Value, int Tier, string? SourceLabel, bool Equipped)>? ownedPets = null,
        bool isSsf = false)
    {
        bool ru = InGameText.IsRu;
        string petsStr = prof.WornPets.Count == 0
            ? InGameText.L(ru, "нет (питомец не надет)", "none (no pet equipped)")
            : string.Join(", ", prof.WornPets.Select(p =>
                InGameText.L(ru,
                    $"[T{p.OwnTier}] {p.Name} (цена {p.Value}{(p.SourceLabel is not null ? $", {p.SourceLabel}" : "")})",
                    $"[T{p.OwnTier}] {p.Name} (price {p.Value}{(p.SourceLabel is not null ? $", {p.SourceLabel}" : "")})")));

        string tierLabel = prof.OwnTier is int ot
            ? InGameText.L(ru, $"T{ot} ({PetTierName(ot, true)})", $"T{ot} ({PetTierName(ot, false)})")
            : InGameText.L(ru, "Без питомца", "No pet");

        string reasonStr = prof.TierReasonKind switch
        {
            "read_error" => InGameText.L(ru, "не удалось прочесть экипировку, подбор на паузе", "equipment read failed, pickup paused"),
            "none" => InGameText.L(ru, "питомец не надет", "no pet equipped"),
            "free" => InGameText.L(ru, "свободный режим (любой надетый пет)", "free mode (any equipped pet)"),
            _ => InGameText.L(ru, "тир надетого питомца", "equipped pet tier"),
        };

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

        bool tierDepositOn = prof.HasPet && prof.EffectiveProfile.EffectiveAutoDeposit.Enabled;
        string adState = !cfg.AutoDepositEnabled
            ? InGameText.L(ru, "выкл. сервером", "OFF (server)")
            : !tierDepositOn
                ? InGameText.L(ru, "недоступен на этом тире", "unavailable on this tier")
                : isSsf && !cfg.AutoDepositAllowInSsf
                    ? InGameText.L(ru, "выкл. в SSF", "OFF (SSF)")
                    : cfg.AutoDepositRequirePlayerOptIn && !prof.AutoDepositOptIn
                        ? InGameText.L(ru, "выкл. (/pet deposit on)", "OFF (/pet deposit on)")
                        : InGameText.L(ru, $"ВКЛ ({FormatAutoDepositCategories(prof.EffectiveProfile, true)})", $"ON ({FormatAutoDepositCategories(prof.EffectiveProfile, false)})");

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Pet Auto-Loot: server={(cfg.Enabled ? "ON" : "OFF")}, yours={(prof.PlayerEnabled ? "ON" : "PAUSED")}");
        sb.AppendLine(InGameText.L(ru, $"Надеты: {petsStr}", $"Equipped: {petsStr}"));
        sb.AppendLine(InGameText.L(ru, $"Тир питомца: {tierLabel} — {reasonStr}", $"Pet tier: {tierLabel} — {reasonStr}"));
        sb.AppendLine(InGameText.L(ru, $"Авто-депозит: {adState} (/pet deposit)", $"Auto-Deposit: {adState} (/pet deposit)"));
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
