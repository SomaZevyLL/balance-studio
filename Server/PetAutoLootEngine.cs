using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;
using GameServer.Modules.CosmeticsAndPets;

namespace BalanceStudio;

public sealed record WornPetInfo(byte Slot, uint Hash, string Name, int Value, string? Source, string? SourceLabel, int PersonalTier = 1);

public sealed record EffectivePetProfile(
    long StateVersion,
    int Tier,
    PetTierConfig TierConfig,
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
    int TierMinPetValue = 0,
    int TierMinOwnedPets = 0);

/// <summary>
/// Module B: Smart Pet Auto-Loot Engine with Cosmetic Drops synergy.
/// Supports dual-slot parallel collection, stackable & non-stackable items (Maps, Uniques, Rare Jewels),
/// tiered progression (0..4) or free mode, thematic league bonuses, and per-account player filters.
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
                    wornPets.Add(new WornPetInfo(w.Slot, w.MtxTypeHash, c.Name, c.Value, src, srcLabel, ComputePetTierForValue(c.Value, cfg)));
                }
                else
                {
                    wornPets.Add(new WornPetInfo(w.Slot, w.MtxTypeHash, $"Pet #{w.MtxTypeHash:x}", 100, null, null, ComputePetTierForValue(100, cfg)));
                }
            }
        }
        catch { }

        int maxPetValue = wornPets.Count > 0 ? wornPets.Max(p => p.Value) : 0;
        int ownedPets = dropsCfg.Enabled ? _drops.CountOwnedPets(account) : 0;

        PetTierConfig tierCfg;
        int tierIdx;
        string tierReasonKind;
        int tierMinPetValue = 0;
        int tierMinOwnedPets = 0;
        var tiers = cfg.Tiers is { Count: >= 5 } ? cfg.Tiers : PetAutoLootConfig.DefaultTiers();

        if (wornPets.Count == 0)
        {
            tierIdx = 0;
            tierCfg = tiers[0];
            tierReasonKind = "none";
        }
        else if (string.Equals(cfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase))
        {
            tierIdx = 1;
            tierCfg = cfg.FreeMode;
            tierReasonKind = "free";
        }
        else
        {
            tierIdx = 1;
            tierCfg = tiers[1];
            tierReasonKind = "base";
            for (int t = 2; t <= 4; t++)
            {
                var cand = tiers[t];
                bool byValue = cand.MinPetValue > 0 && maxPetValue >= cand.MinPetValue;
                bool byOwned = cand.MinOwnedPets > 0 && ownedPets >= cand.MinOwnedPets;
                bool freeUnlock = cand.MinPetValue == 0 && cand.MinOwnedPets == 0;
                if (byValue || byOwned || freeUnlock)
                {
                    tierIdx = t;
                    tierCfg = cand;
                    tierMinPetValue = cand.MinPetValue;
                    tierMinOwnedPets = cand.MinOwnedPets;
                    tierReasonKind = byValue && byOwned ? "both"
                        : byValue ? "value"
                        : byOwned ? "owned"
                        : "base";
                }
            }
        }

        int range = tierCfg.Range;
        if (prefs.MaxRange is int cap && cap >= 5)
            range = Math.Min(range, cap);
        range = Math.Clamp(range, 5, 120);

        bool instant = UsesInstantPickup(cfg, tierCfg, prefs.PreferInstant);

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
            tierIdx,
            tierCfg,
            wornPets,
            maxPetValue,
            ownedPets,
            range,
            tierCfg.SpeedMultiplier,
            instant,
            ignoreScrolls,
            playerEnabled,
            disabled,
            thematicSources,
            tierReasonKind,
            tierMinPetValue,
            tierMinOwnedPets);
    }

    /// <summary>Computes the inherent pet tier (1..4) from shop Value using the configured tier thresholds.</summary>
    public static int ComputePetTierForValue(int petValue, PetAutoLootConfig? cfg = null)
    {
        var tiers = cfg?.Tiers is { Count: >= 5 } ? cfg.Tiers : PetAutoLootConfig.DefaultTiers();
        int best = 1;
        for (int t = 2; t <= 4; t++)
        {
            var cand = tiers[t];
            if ((cand.MinPetValue > 0 && petValue >= cand.MinPetValue)
                || (cand.MinPetValue == 0 && cand.MinOwnedPets == 0))
                best = t;
        }
        return best;
    }

    public static string PetTierName(int tier, bool russian = true) => (tier, russian) switch
    {
        (1, true) => "Обычный",
        (2, true) => "Средний",
        (3, true) => "Редкий",
        (4, true) => "Убер",
        (1, false) => "Common",
        (2, false) => "Medium",
        (3, false) => "Rare",
        (4, false) => "Uber",
        (0, true) => "Нет пета",
        _ => "No pet",
    };

    public static string FormatTierCategories(PetTierConfig t, bool russian = true)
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

    public int[] ComputeCatalogPetTierCounts(PetAutoLootConfig? cfg = null)
    {
        var resolved = cfg ?? Cfg;
        var counts = new int[4];
        foreach (var c in _drops.Pets)
        {
            if (c.Name.Contains("Expired", StringComparison.OrdinalIgnoreCase)) continue;
            int tier = ComputePetTierForValue(c.Value, resolved);
            counts[Math.Clamp(tier, 1, 4) - 1]++;
        }
        return counts;
    }

    /// <summary>Computes the Auto-Loot tier (1..4) unlocked by equipping a pet with the given shop Value.</summary>
    public int TierUnlockedByPetValue(int petValue)
    {
        var cfg = Cfg;
        if (string.Equals(cfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase))
            return 1;
        return ComputePetTierForValue(petValue, cfg);
    }

    /// <summary>Returns detailed tier summary for an account (live worn pets if online, else best owned pet + owned count).</summary>
    public (int Tier, bool IsOnline, PetTierConfig TierConfig, IReadOnlyList<string> WornPetNames, List<string> UnlockedCategories) GetAccountTierSummary(string account, AccountCosmeticSave? snapshot = null)
    {
        var cfg = Cfg;
        var tiers = cfg.Tiers is { Count: >= 5 } ? cfg.Tiers : PetAutoLootConfig.DefaultTiers();
        if (snapshot == null && TryGetOnlinePlayer(account) is { } livePlayer)
        {
            var prof = GetProfile(livePlayer);
            return (
                prof.Tier,
                true,
                prof.TierConfig,
                [.. prof.WornPets.Select(w => w.Name)],
                ListEnabledCategories(prof.TierConfig));
        }

        int tierIdx = EstimateTierForAccount(account, snapshot);
        PetTierConfig tierCfg = string.Equals(cfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase) && tierIdx >= 1
            ? cfg.FreeMode
            : tiers[Math.Clamp(tierIdx, 0, tiers.Count - 1)];
        return (tierIdx, snapshot != null && TryGetOnlinePlayer(account) != null, tierCfg, [], ListEnabledCategories(tierCfg));
    }

    public static List<string> ListEnabledCategories(PetTierConfig t)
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

    /// <summary>Computes account's theoretical tier based solely on owned pets (for Admin UI / Portal summary).</summary>
    public int EstimateTierForAccount(string account, AccountCosmeticSave? snapshot = null)
    {
        var cfg = Cfg;
        if (!cfg.Enabled) return 0;
        var tiers = cfg.Tiers is { Count: >= 5 } ? cfg.Tiers : PetAutoLootConfig.DefaultTiers();
        // Offline estimates cannot use a saved collection while all MTX are available.
        if (!_state.Current.Cosmetics.Drops.Enabled) return 0;
        int ownedPets = _drops.CountOwnedPets(account, snapshot);
        if (ownedPets == 0) return 0;

        int maxOwnedValue = 0;
        var save = snapshot ?? _drops.SaveOfAccount(account);
        lock (save)
        {
            foreach (var c in _drops.Pets)
                if (save.Cosmetics.Contains(c.Hash) && c.Value > maxOwnedValue)
                    maxOwnedValue = c.Value;
        }

        if (string.Equals(cfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase))
            return 1;

        int best = 1;
        for (int t = 2; t <= 4; t++)
        {
            var cand = tiers[t];
            if ((cand.MinPetValue > 0 && maxOwnedValue >= cand.MinPetValue)
                || (cand.MinOwnedPets > 0 && ownedPets >= cand.MinOwnedPets)
                || (cand.MinPetValue == 0 && cand.MinOwnedPets == 0))
                best = t;
        }
        return best;
    }

    // ---- Movement Speed Hook ------------------------------------------------------------------

    internal static bool UsesInstantPickup(PetAutoLootConfig cfg, PetTierConfig tier, bool? preference) =>
        string.Equals(cfg.PickupMode, "instant", StringComparison.OrdinalIgnoreCase)
        || (cfg.AllowPlayerInstantToggle ? preference ?? tier.AllowInstant : tier.AllowInstant);

    double OnMovementSpeed(Player player, uint entityId, double speed)
    {
        // Cosmetics resolves this both inside WalkPetTo and every follow frame, under the pet lock.
        // Only the pet executing our finite order gets a boost. Native follow/gate orders set Target.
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
        // Compress tier and thematic bonuses. Limit only the boost, never slow a fast owner.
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
        // Leave room for the owner to run during Core's 250 ms follow grace period.
        if (gap >= 72) return true;
        // A cancelled loot walk still runs in Core. Redirect only if it carries the pet further away.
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
        var t = profile.TierConfig;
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
            if (!profile.PlayerEnabled || !profile.TierConfig.AnyCategoryEnabled || !IsPlayerActive(player))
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

            // Drain the last scan at the original four-item-per-frame limit.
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

            // Walk mode: dispatch up to 2 pets in parallel (or 1 if ParallelDualPets is off)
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

            // Hold a valid order until arrival. A short path, gate or native follow invalidates it.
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
                    // Avoid immediately reversing direction at the scan boundary or retrying a blocked path.
                    state.RetryAfter[task.ItemId] = state.Seconds + (drop is null ? 0.5 : 2);
                }
            }

            // 2. Assign idle pets to unclaimed nearby items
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

            // Core resumes follow after ArrivesAt + 250 ms. For distant pickups, start one finite
            // walk back before its 90-cell teleport fallback. Never recall a pet with a next target.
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

        // 1. Gold or stackable items -> Gateway's built-in TakeGroundStack + SendPickup
        if (Game.IsGold(drop.Item) || drop.Type.MaxStack > 1)
        {
            var pickup = Game.TakeGroundStack(player, drop.Id, drop.Item);
            if (pickup is null) return false;
            PickedUp?.Invoke(player, drop.Item, PlayerTelemetryService.Taken(
                drop.Item.Item.StackSize, pickup.Rest?.Item.StackSize ?? 0));
            await Game.SendPickup(player, drop.Id, pickup);
            return true;
        }

        // 2. Non-stackable items (Maps, Uniques, Rare Jewels) -> atomic InstanceGround.Take + PlayerInventories.Put + KeepOnGroundIfNotSaved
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
        if (cell is null) return false; // inventory full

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

        // Inventory is committed. A client notification failure cannot undo the pickup.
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
        return $"[balance-studio] Cosmetics Drops: {(d.Enabled ? $"ON ({d.Mode}, FirstPetBoost={(d.FirstPetBoost.Enabled ? "ON" : "OFF")})" : "OFF")} | "
             + $"Pet Auto-Loot: {(p.Enabled ? $"ON ({p.ProgressionMode}, {p.PickupMode}, 2-slots={(p.ParallelDualPets ? "parallel" : "single")}, thematic={(p.ThematicBonusEnabled ? $"+{p.ThematicRangeBonusPct}%R/+{p.ThematicSpeedBonusPct}%S" : "OFF")})" : "OFF")}";
    }

    public static string BuildPetUnlockChatSuffix(CosmeticEntry pet, PetAutoLootConfig petsCfg, int ownedPetsCount, string? sourceLabel)
    {
        bool ru = InGameText.IsRu;
        int tier = ComputePetTierForValue(pet.Value, petsCfg);
        string tierName = PetTierName(tier, russian: ru);
        var tiers = petsCfg.Tiers is { Count: >= 5 } ? petsCfg.Tiers : PetAutoLootConfig.DefaultTiers();
        bool isFree = string.Equals(petsCfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase);
        var tierCfg = isFree ? petsCfg.FreeMode : tiers[Math.Clamp(tier, 1, 4)];
        string cats = FormatTierCategories(tierCfg, russian: ru);
        string srcPart = string.IsNullOrWhiteSpace(sourceLabel) ? "" : $" · {sourceLabel}";
        string nextMilestone = "";
        if (!isFree)
        {
            var nextTier = tiers.Skip(2).FirstOrDefault(t => t.MinOwnedPets > ownedPetsCount);
            if (nextTier is not null)
                nextMilestone = InGameText.L(ru,
                    $" (до Тира {nextTier.Tier} по коллекции: {ownedPetsCount}/{nextTier.MinOwnedPets})",
                    $" (to Tier {nextTier.Tier} by collection: {ownedPetsCount}/{nextTier.MinOwnedPets})");
        }
        return InGameText.L(ru,
            $"[Тир {tier} · {tierName} · цена {pet.Value}{srcPart}] · Автосбор: {cats} · Петов: {ownedPetsCount}{nextMilestone}",
            $"[Tier {tier} · {tierName} · price {pet.Value}{srcPart}] · Auto-loot: {cats} · Pets: {ownedPetsCount}{nextMilestone}");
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
                    $"[T{p.PersonalTier}] {p.Name} (цена {p.Value}{(p.SourceLabel is not null ? $", {p.SourceLabel}" : "")})",
                    $"[T{p.PersonalTier}] {p.Name} (price {p.Value}{(p.SourceLabel is not null ? $", {p.SourceLabel}" : "")})")));

        string reasonStr = prof.TierReasonKind switch
        {
            "none" => InGameText.L(ru, "питомец не надет", "no pet equipped"),
            "free" => InGameText.L(ru, "свободный режим (любой надетый пет)", "free mode (any equipped pet)"),
            "value" => InGameText.L(ru, $"по цене пета ({prof.MaxPetValue} ≥ {prof.TierMinPetValue})", $"by pet value ({prof.MaxPetValue} ≥ {prof.TierMinPetValue})"),
            "owned" => InGameText.L(ru, $"по коллекции ({prof.OwnedPetsCount}/{prof.TierMinOwnedPets} петов)", $"by collection ({prof.OwnedPetsCount}/{prof.TierMinOwnedPets} pets)"),
            "both" => InGameText.L(ru, $"по цене пета ({prof.MaxPetValue} ≥ {prof.TierMinPetValue}) и коллекции ({prof.OwnedPetsCount}/{prof.TierMinOwnedPets})", $"by pet value ({prof.MaxPetValue} ≥ {prof.TierMinPetValue}) and collection ({prof.OwnedPetsCount}/{prof.TierMinOwnedPets})"),
            _ => InGameText.L(ru, "базовый тир за надетого пета", "base tier for equipped pet"),
        };

        string nextHint = "";
        if (!string.Equals(cfg.ProgressionMode, "free", StringComparison.OrdinalIgnoreCase) && prof.Tier is >= 1 and < 4)
        {
            var tiers = cfg.Tiers is { Count: >= 5 } ? cfg.Tiers : PetAutoLootConfig.DefaultTiers();
            var next = tiers[prof.Tier + 1];
            var reqs = new List<string>(2);
            if (next.MinPetValue > 0) reqs.Add(InGameText.L(ru, $"пет ценой ≥ {next.MinPetValue}", $"pet value ≥ {next.MinPetValue}"));
            if (next.MinOwnedPets > 0) reqs.Add(InGameText.L(ru, $"коллекция ≥ {next.MinOwnedPets} петов (сейчас {prof.OwnedPetsCount})", $"collection ≥ {next.MinOwnedPets} pets (now {prof.OwnedPetsCount})"));
            if (reqs.Count > 0)
                nextHint = InGameText.L(ru, $" | До Тира {next.Tier}: " + string.Join(" или ", reqs), $" | To Tier {next.Tier}: " + string.Join(" or ", reqs));
        }

        var activeCats = new List<string>();
        var t = prof.TierConfig;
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

        string tierTitle = prof.Tier == 0
            ? InGameText.L(ru, "Тир 0 (Нет пета)", "Tier 0 (No pet)")
            : InGameText.L(ru, $"Тир {prof.Tier} ({PetTierName(prof.Tier, true)})", $"Tier {prof.Tier} ({PetTierName(prof.Tier, false)})");
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Pet Auto-Loot: server={(cfg.Enabled ? "ON" : "OFF")}, yours={(prof.PlayerEnabled ? "ON" : "PAUSED")}");
        sb.AppendLine(InGameText.L(ru, $"Надеты: {petsStr}", $"Equipped: {petsStr}"));
        sb.AppendLine(InGameText.L(ru, $"Итог: {tierTitle} — {reasonStr}{nextHint}", $"Tier: {tierTitle} — {reasonStr}{nextHint}"));
        sb.AppendLine($"Range: {prof.EffectiveRange} | Loot speed setting: x{prof.EffectiveSpeed:0.##} | Mode: {(prof.InstantPickup ? "instant" : "walk")} | Scrolls: {(prof.IgnoreScrolls ? "ignored" : "pickup")} | Thematic: {thematic}");
        sb.Append($"Categories: {(activeCats.Count == 0 ? "none" : string.Join(", ", activeCats))}");

        if (ownedPets is { Count: > 0 })
        {
            var top = ownedPets
                .OrderByDescending(x => x.Tier)
                .ThenByDescending(x => x.Value)
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Take(5)
                .Select(x => $"[T{x.Tier}] {x.Name} ({x.Value}{(x.Equipped ? InGameText.L(ru, ", надет", ", equipped") : "")})");
            sb.AppendLine();
            sb.Append(InGameText.L(ru,
                $"Лучшие петы ({ownedPets.Count} шт., /pet list [1-4]): {string.Join(", ", top)}",
                $"Top pets ({ownedPets.Count} total, /pet list [1-4]): {string.Join(", ", top)}"));
        }
        return sb.ToString();
    }

    public static string BuildPetListText(
        IReadOnlyList<(string Name, int Value, int Tier, string? SourceLabel, bool Equipped)> pets,
        int? filterTier,
        bool allUnlockedByDropsOff)
    {
        bool ru = InGameText.IsRu;
        var counts = new int[5];
        foreach (var p in pets)
            if (p.Tier is >= 1 and <= 4) counts[p.Tier]++;

        var filtered = pets
            .Where(p => filterTier is null || p.Tier == filterTier.Value)
            .OrderByDescending(p => p.Tier)
            .ThenByDescending(p => p.Value)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        string scope = allUnlockedByDropsOff
            ? InGameText.L(ru, "все доступны (дроп выкл.)", "all unlocked (drops off)")
            : InGameText.L(ru, $"открыто {pets.Count}", $"{pets.Count} unlocked");
        string header = InGameText.L(ru,
            $"Питомцы ({scope}): [T4]: {counts[4]} · [T3]: {counts[3]} · [T2]: {counts[2]} · [T1]: {counts[1]}",
            $"Pets ({scope}): [T4]: {counts[4]} · [T3]: {counts[3]} · [T2]: {counts[2]} · [T1]: {counts[1]}");
        if (filtered.Count == 0)
            return header + "\n" + InGameText.L(ru,
                "Нет питомцев" + (filterTier is int ft ? $" в Тире {ft}." : "."),
                "No pets" + (filterTier is int ft2 ? $" in Tier {ft2}." : "."));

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
                $"\n  ... (+{filtered.Count - maxLines} ещё; используйте /pet list <1-4>)",
                $"\n  ... (+{filtered.Count - maxLines} more; use /pet list <1-4>)")
            : "";
        return header + "\n" + string.Join("\n", lines) + more;
    }
}
