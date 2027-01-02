using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GameServer.Core;
using GameServer.Core.Chat;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record DropFeedEntry(
    string Id,
    string TimestampUtc,
    string Account,
    string Character,
    string League,
    string AreaName,
    int AreaLevel,
    string Category,
    string ItemName,
    string BaseType,
    string Tier,
    int StackSize,
    int Links,
    bool Identified,
    bool Corrupted,
    bool Foil,
    string ItemId,
    string? IconArt = null,
    bool ShadowBanned = false,
    IReadOnlyList<string>? Tags = null,
    string? Source = null,
    string? SourceDetail = null,
    string? Rarity = null,
    int ItemLevel = 0,
    string? Sockets = null,
    bool Foulborn = false,
    bool Vestigial = false,
    bool Fractured = false,
    bool Synthesised = false,
    int GemLevel = 0,
    int GemQuality = 0,
    IReadOnlyList<string>? Stats = null,
    string? BaseIconArt = null);

public sealed record PublicDropFeedEntry(
    string Id,
    string TimestampUtc,
    string Character,
    string League,
    string AreaName,
    int AreaLevel,
    string Category,
    string ItemName,
    string BaseType,
    string Tier,
    int StackSize,
    int Links,
    bool Identified,
    bool Corrupted,
    bool Foil,
    string ItemId,
    string? IconArt = null,
    IReadOnlyList<string>? Tags = null,
    string? Source = null,
    string? SourceDetail = null,
    string? Rarity = null,
    int ItemLevel = 0,
    string? Sockets = null,
    bool Foulborn = false,
    bool Vestigial = false,
    bool Fractured = false,
    bool Synthesised = false,
    int GemLevel = 0,
    int GemQuality = 0,
    IReadOnlyList<string>? Stats = null);

public sealed record DropFeedQueryResult<T>(
    long Version,
    bool Changed,
    IReadOnlyList<T> Entries,
    int TotalCount,
    IReadOnlyList<string> Leagues);

public sealed record DropFeedStats(
    int TotalEntries,
    long Version,
    Dictionary<string, int> ByCategory);

public struct DropFeedSuppressionScope : IDisposable
{
    bool _active;

    internal DropFeedSuppressionScope(bool active)
    {
        _active = active;
    }

    public void Dispose()
    {
        if (!_active) return;
        _active = false;
        DropFeedService.ExitSuppression();
    }
}

/// <summary>
/// Observes final ground drops (subscribed last on GameEvents.GroundItemClaiming, always returning false),
/// tracks lightweight item origins via ConditionalWeakTable (from Drops/AddPlacing, ChestDrops, RewardPool),
/// deduplicates per Item instance, suppresses admin test spawns, enforces centralized unidentified-unique
/// privacy masking across all categories, maintains a versioned ring buffer with atomic persistence, and
/// announces matching drops in-game via S→C 0x0017 with native item links.
/// </summary>
public sealed class DropFeedService : IDisposable
{
    public static readonly string DropFeedFilePath = Path.Combine("data", "mods", "balance-studio-drop-feed.json");

    public static readonly string[] ValidCategories =
    [
        "uber_unique",
        "boss_unique",
        "unique",
        "currency",
        "card",
        "scarab",
        "reliquary_key",
        "uber_fragment",
        "awakened_foil",
        "foulborn_vestigial",
        "idol",
        "league_special",
        "six_link",
        "fractured",
        "synthesised",
        "influenced_double_corrupt",
        "rare_jewels_maps",
        "mtx",
        "mystery_box",
    ];

    internal static readonly HashSet<string> ValidCategorySet = new(ValidCategories, StringComparer.OrdinalIgnoreCase);

    static readonly HashSet<string> JackpotNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Mirror of Kalandra",
        "Hinekora's Lock",
        "Mirror Shard",
        "The Apothecary",
        "House of Mirrors",
        "Mageblood",
        "Headhunter",
        "Original Sin",
        "Kalandra's Touch",
    };

    static readonly string[] LeagueChestMarkers =
    [
        "Blight", "Breach", "Legion", "Heist", "Delve", "Expedition",
        "Sanctum", "Betrayal", "Syndicate", "Incursion", "Ultimatum",
        "Abyss", "Deepwater", "Settlers", "Harvest", "Ritual", "Affliction",
    ];

    const string ValdoPuzzleBoxId = "Metadata/Items/Currency/CurrencyValdoPuzzleBox";
    const string ValdoMapKeyId = "Metadata/Items/Maps/MapKeyReliquary";
    const string NightmareMapKeyId = "Metadata/Items/Maps/MapKeyNightmareBoss";
    const string UberBossKeyPrefix = "Metadata/Items/MapFragments/CurrencyUberBossKey";
    const string FaridunBossKeyId = "Metadata/Items/MapFragments/CurrencyFaridunBossKey";
    const string TattooIdPrefix = "Metadata/Items/Currency/AncestralTattoo";
    const string OmenIdPrefix = "Metadata/Items/Currency/AncestralOmen";
    const string ConquerorIdolId = "Metadata/Items/Relics/AtlasRelic2x2";
    const string LargeIdol1x3Id = "Metadata/Items/Relics/AtlasRelic1x3";
    const string LargeIdol3x1Id = "Metadata/Items/Relics/AtlasRelic3x1";
    const int CorruptedImplicitGenerationType = 5;
    const long RecentOriginWindowMs = 450;

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    static readonly object SeenMarker = new();

    [ThreadStatic]
    static int _suppressionDepth;

    public static bool IsSuppressed => _suppressionDepth > 0;

    public static DropFeedSuppressionScope Suppress()
    {
        _suppressionDepth++;
        return new DropFeedSuppressionScope(active: true);
    }

    internal static void ExitSuppression()
    {
        if (_suppressionDepth > 0)
            _suppressionDepth--;
    }

    [Flags]
    enum MatchFlags : uint
    {
        None = 0,
        UniqueTier = 1u << 0,
        ChaseUnique = 1u << 1,
        BossUnique = 1u << 2,
        UberUnique = 1u << 3,
        Foil = 1u << 4,
        AwakenedGem = 1u << 5,
        HighGem = 1u << 6,
        Foulborn = 1u << 7,
        Vestigial = 1u << 8,
        ReliquaryKey = 1u << 9,
        UberFragment = 1u << 10,
        Idol = 1u << 11,
        LeagueSpecial = 1u << 12,
        Currency = 1u << 13,
        Card = 1u << 14,
        Scarab = 1u << 15,
        SixLink = 1u << 16,
        Fractured = 1u << 17,
        Synthesised = 1u << 18,
        DoubleCorrupt = 1u << 19,
        ExperimentalBase = 1u << 20,
        T17Map = 1u << 21,
        RareJewel = 1u << 22,
    }

    sealed class DropOrigin(string source, string? detail, long tickMs)
    {
        public readonly string Source = source;
        public readonly string? Detail = detail;
        public readonly long TickMs = tickMs;
    }

    sealed class CompiledRuleSet
    {
        public readonly DropFeedConfig Config;
        public readonly bool Enabled;
        public readonly HashSet<string> UniqueAllowlist;
        public readonly HashSet<string> CurrencyAllowlist;
        public readonly HashSet<string> CardAllowlist;
        public readonly HashSet<string> ScarabAllowlist;
        public readonly HashSet<string> ChatExcludedCategories;

        public CompiledRuleSet(DropFeedConfig config)
        {
            Config = config;
            Enabled = config.Enabled;

            UniqueAllowlist = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (config.IncludeUniqueAllowlist is { Count: > 0 } ulist)
            {
                for (int i = 0; i < ulist.Count; i++)
                {
                    string u = ulist[i];
                    if (string.IsNullOrWhiteSpace(u)) continue;
                    string trimmed = u.Trim();
                    UniqueAllowlist.Add(trimmed);
                    // Accept common shorthand "Squire" <-> "The Squire".
                    if (string.Equals(trimmed, "Squire", StringComparison.OrdinalIgnoreCase))
                        UniqueAllowlist.Add("The Squire");
                    else if (string.Equals(trimmed, "The Squire", StringComparison.OrdinalIgnoreCase))
                        UniqueAllowlist.Add("Squire");
                }
            }

            CurrencyAllowlist = new HashSet<string>(config.IncludeCurrencyAllowlist ?? [], StringComparer.OrdinalIgnoreCase);
            CardAllowlist = new HashSet<string>(config.IncludeCardAllowlist ?? [], StringComparer.OrdinalIgnoreCase);
            ScarabAllowlist = new HashSet<string>(config.IncludeScarabAllowlist ?? [], StringComparer.OrdinalIgnoreCase);
            ChatExcludedCategories = new HashSet<string>(config.ChatExcludedCategories ?? [], StringComparer.OrdinalIgnoreCase);
        }
    }

    sealed record PersistedDropFeed(int SchemaVersion, long Version, List<DropFeedEntry>? Entries);

    internal readonly record struct DropClassification(
        string Category,
        string ItemName,
        string BaseType,
        string Tier,
        int Links,
        bool Foil,
        string ItemId,
        string? UniqueName,
        string? IconArt,
        string? BaseIconArt,
        IReadOnlyList<string> Tags,
        string Rarity,
        int ItemLevel,
        string? Sockets,
        bool Foulborn,
        bool Vestigial,
        bool Fractured,
        bool Synthesised,
        int GemLevel,
        int GemQuality,
        IReadOnlyList<string>? Stats);

    readonly BalanceStudioState _state;
    readonly LootCatalogBridge _lootCatalog;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly GemCatalogBridge _gemCatalog;
    readonly ChatHubService? _chatHub;
    readonly StatDescriptionFormatter? _formatter;
    readonly Action<string> _log;
    readonly string _historyFilePath;

    // Pre-compiled static catalog indices (zero linear scans on hot path).
    readonly HashSet<string> _awakenedGemIds;
    readonly HashSet<string> _awakenedGemNames;
    readonly Dictionary<string, UniqueCatalog.Definition> _uniqueByCompositeKey;
    readonly Dictionary<string, UniqueCatalog.Definition> _uniqueByNameOnly;
    readonly HashSet<string> _bossUniqueNames;
    readonly HashSet<string> _uberOnlyUniqueNames;
    readonly HashSet<string> _t17MapBaseIds;

    readonly Lock _gate = new();
    readonly Lock _saveLock = new();
    readonly Lock _areaLock = new();
    readonly LinkedList<DropFeedEntry> _entries = new();
    readonly ConditionalWeakTable<Item, object> _seenItems = new();
    readonly ConditionalWeakTable<Item, DropOrigin> _itemOrigins = new();
    readonly ConditionalWeakTable<Player, DropOrigin> _recentPlayerOrigins = new();
    readonly Timer _flushTimer;

    volatile CompiledRuleSet _rules;
    Dictionary<string, string>? _worldAreaNames;
    IDisposable? _dropsSub;
    IDisposable? _chestDropsSub;
    IDisposable? _rewardPoolSub;
    IDisposable? _groundClaimSub;
    long _version = 1;
    long _sequence;
    volatile bool _dirty;
    bool _registered;
    int _disposed;

    /// <summary>
    /// Optional predicate indicating whether an account is currently shadow-banned.
    /// Shadow-banned drops remain visible to admins (tagged shadowBanned=true), are dynamically
    /// hidden from public/portal queries (including historical drops), and in-game chat announcements
    /// are routed strictly to the shadow-banned player.
    /// </summary>
    public Func<string, bool>? IsChatRestricted { get; set; }
    public Func<string, bool>? IsAccountShadowBanned { get; set; }

    internal Action<string, IReadOnlyList<ChatLineItem>?, Func<Player, bool>?>? ChatDispatchHook { get; set; }

    public DropFeedService(
        BalanceStudioState state,
        LootCatalogBridge lootCatalog,
        UniqueCatalogBridge uniqueCatalog,
        GemCatalogBridge gemCatalog,
        ChatHubService? chatHub,
        Action<string> log,
        string? historyFilePath = null,
        StatDescriptionFormatter? formatter = null)
    {
        _state = state;
        _lootCatalog = lootCatalog;
        _uniqueCatalog = uniqueCatalog;
        _gemCatalog = gemCatalog;
        _chatHub = chatHub;
        _formatter = formatter ?? uniqueCatalog.Formatter;
        _log = log;
        _historyFilePath = string.IsNullOrWhiteSpace(historyFilePath) ? DropFeedFilePath : historyFilePath;
        _rules = new CompiledRuleSet(state.Current.EffectiveDropFeed);

        (_awakenedGemIds, _awakenedGemNames) = BuildAwakenedGemSets(gemCatalog);
        (_uniqueByCompositeKey, _uniqueByNameOnly) = BuildUniqueLookupMaps(uniqueCatalog);
        (_bossUniqueNames, _uberOnlyUniqueNames) = BuildBossPoolUniqueSets(lootCatalog);
        _t17MapBaseIds = BuildT17MapBaseSet();

        _flushTimer = new Timer(_ => FlushIfDirty(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        LoadHistoryFromDisk();
        _state.DropFeedChanged += SyncFromState;
    }

    static (HashSet<string> Ids, HashSet<string> Names) BuildAwakenedGemSets(GemCatalogBridge gemCatalog)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < gemCatalog.Awakened.Count; i++)
        {
            var g = gemCatalog.Awakened[i];
            if (!string.IsNullOrWhiteSpace(g.BaseItemId)) ids.Add(g.BaseItemId);
            if (!string.IsNullOrWhiteSpace(g.Name)) names.Add(g.Name);
        }
        return (ids, names);
    }

    static (Dictionary<string, UniqueCatalog.Definition> ByComposite, Dictionary<string, UniqueCatalog.Definition> ByName)
        BuildUniqueLookupMaps(UniqueCatalogBridge uniqueCatalog)
    {
        var byComposite = new Dictionary<string, UniqueCatalog.Definition>(uniqueCatalog.All.Count, StringComparer.OrdinalIgnoreCase);
        var byName = new Dictionary<string, UniqueCatalog.Definition>(uniqueCatalog.All.Count, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < uniqueCatalog.All.Count; i++)
        {
            var u = uniqueCatalog.All[i];
            string ck = UniqueCatalogBridge.MakeKey(u.Name, u.BaseTypeId);
            byComposite.TryAdd(ck, u.StockDefinition);
            byName.TryAdd(u.Name, u.StockDefinition);
        }
        return (byComposite, byName);
    }

    static (HashSet<string> BossNames, HashSet<string> UberOnlyNames) BuildBossPoolUniqueSets(LootCatalogBridge lootCatalog)
    {
        var boss = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var uberOnly = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < lootCatalog.Uniques.Count; i++)
        {
            var u = lootCatalog.Uniques[i];
            if (u.EncounterOnly)
                boss.Add(u.Name);
        }

        try
        {
            var bridge = BossLootCatalogBridge.Current;
            var hasNormal = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hasUber = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in bridge.Bosses.Values)
            {
                for (int p = 0; p < b.Normal.Length; p++)
                {
                    var rows = b.Normal[p].Rows;
                    for (int r = 0; r < rows.Length; r++)
                    {
                        if (string.Equals(rows[r].ItemKind, "unique", StringComparison.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(rows[r].ItemId))
                        {
                            boss.Add(rows[r].ItemId);
                            hasNormal.Add(rows[r].ItemId);
                        }
                    }
                }
                for (int p = 0; p < b.Uber.Length; p++)
                {
                    var rows = b.Uber[p].Rows;
                    for (int r = 0; r < rows.Length; r++)
                    {
                        if (string.Equals(rows[r].ItemKind, "unique", StringComparison.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(rows[r].ItemId))
                        {
                            boss.Add(rows[r].ItemId);
                            hasUber.Add(rows[r].ItemId);
                        }
                    }
                }
            }
            foreach (string uName in hasUber)
            {
                if (!hasNormal.Contains(uName))
                    uberOnly.Add(uName);
            }
        }
        catch { }

        return (boss, uberOnly);
    }

    static HashSet<string> BuildT17MapBaseSet()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            NightmareMapKeyId,
            "Metadata/Items/Maps/MapWorldsSanctuary",
            "Metadata/Items/Maps/MapWorldsCitadel",
            "Metadata/Items/Maps/MapWorldsFortress",
            "Metadata/Items/Maps/MapWorldsAbomination",
            "Metadata/Items/Maps/MapWorldsZiggurat",
        };
        try
        {
            if (ClientTables.Has("Maps") && ClientTables.Has("BaseItemTypes"))
            {
                var maps = ClientTables.Table("Maps");
                var bases = ClientTables.Table("BaseItemTypes");
                foreach (var row in maps)
                {
                    int tier = row.IntOrNull("Tier") ?? 0;
                    if (tier < 17) continue;
                    int btIdx = row.IntOrNull("BaseItemTypesKey") ?? -1;
                    if (btIdx >= 0 && btIdx < bases.Count
                        && bases[btIdx].TextOrNull("Id") is { Length: > 0 } btId
                        && !btId.Contains("ShapersRealm", StringComparison.OrdinalIgnoreCase))
                    {
                        set.Add(btId);
                    }
                }
            }
        }
        catch { }
        return set;
    }

    public long Version => Interlocked.Read(ref _version);

    public string HistoryFilePath => _historyFilePath;

    public void Register(string ownerId)
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _disposed) != 0 || _registered) return;
            string id = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio-drop-feed" : ownerId;
            _registered = true;
            _dropsSub = GameEvents.Drops.Add(id, OnDrops);
            _chestDropsSub = GameEvents.ChestDrops.Add(id, OnChestDrops);
            _rewardPoolSub = GameEvents.RewardPool.Add(id, OnRewardPool);
            _groundClaimSub = GameEvents.GroundItemClaiming.Add(id, OnGroundItemClaiming);
        }
        SyncFromState();
    }

    public void SyncFromState()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var cfg = _state.Current.EffectiveDropFeed;
        bool trimmed = false;
        lock (_gate)
        {
            _rules = new CompiledRuleSet(cfg);
            Interlocked.Increment(ref _version);
            int limit = cfg.MaxHistoryEntries;
            while (_entries.Count > limit)
            {
                _entries.RemoveLast();
                trimmed = true;
            }
            if (trimmed)
            {
                _dirty = true;
            }
        }
        if (trimmed)
            ScheduleFlush();
    }

    public DropFeedConfig ApplyConfig(DropFeedConfig? config) => _state.SetDropFeedConfig(config);

    public void ResetConfig() => _state.ResetDropFeedConfig();

    public void BumpVersion() => Interlocked.Increment(ref _version);

    // ---- Lightweight Source Origin Tracking (ConditionalWeakTable, O(1) disabled exit) --------

    internal void TagItemOrigin(Item item, string source, string? detail = null, Player? player = null)
    {
        if (item is null || !_rules.Enabled || Volatile.Read(ref _disposed) != 0) return;
        var origin = new DropOrigin(NormalizeSource(source), TrimDetail(detail), Environment.TickCount64);
        _itemOrigins.AddOrUpdate(item, origin);
        if (player is not null)
            _recentPlayerOrigins.AddOrUpdate(player, origin);
    }

    void OnDrops(DropRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (!_rules.Enabled) return;
        if (_suppressionDepth > 0 || roll.Cancel) return;

        var (source, detail) = ClassifyDropRollOrigin(roll);
        roll.AddPlacing(drops =>
        {
            if (Volatile.Read(ref _disposed) != 0 || !_rules.Enabled || drops.Count == 0) return;
            var origin = new DropOrigin(source, detail, Environment.TickCount64);
            _recentPlayerOrigins.AddOrUpdate(roll.Player, origin);
            for (int i = 0; i < drops.Count; i++)
                _itemOrigins.AddOrUpdate(drops[i].Item, origin);
        });
    }

    void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (!_rules.Enabled) return;
        if (_suppressionDepth > 0 || drops.Count == 0) return;

        string source = ClassifyChestOrigin(kind, id);
        string? detail = TrimDetail(ShortChestName(id));
        var origin = new DropOrigin(source, detail, Environment.TickCount64);
        _recentPlayerOrigins.AddOrUpdate(player, origin);
        for (int i = 0; i < drops.Count; i++)
            _itemOrigins.AddOrUpdate(drops[i].Item, origin);
    }

    void OnRewardPool(RewardPoolRoll roll)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (!_rules.Enabled) return;
        if (_suppressionDepth > 0 || roll.Rewards.Count == 0) return;

        var origin = new DropOrigin("league", TrimDetail(roll.PoolId), Environment.TickCount64);
        _recentPlayerOrigins.AddOrUpdate(roll.Player, origin);
        for (int i = 0; i < roll.Rewards.Count; i++)
            _itemOrigins.AddOrUpdate(roll.Rewards[i], origin);
    }

    static (string Source, string? Detail) ClassifyDropRollOrigin(DropRoll roll)
    {
        if (roll.Context is { Source: DropSourceMask.Strongbox })
            return ("strongbox", null);

        string? monsterName = string.IsNullOrWhiteSpace(roll.Monster.Name) ? null : roll.Monster.Name.Trim();
        string variety = roll.Monster.VarietyId ?? "";

        if (roll.Monster.Rarity == MonsterRarity.Unique)
        {
            try
            {
                string normId = BossLootEngine.NormalizeBossId(variety);
                if (BossLootCatalogBridge.Current.Bosses.TryGetValue(normId, out var boss))
                {
                    var run = Game.MapRunOf(roll.Player);
                    string areaId = roll.Player.Layout?.Id ?? "";
                    int areaLvl = run is { Area.Level: > 0 } && run.Area.Id == areaId ? run.Area.Level : roll.Monster.Level;
                    bool isUber = BossLootEngine.IsUberBossKill(boss, run, areaId, areaLvl);
                    return (isUber ? "uber_boss" : "boss", boss.DisplayName);
                }
            }
            catch { }

            if (roll.Context is { Source: DropSourceMask.BossBonus } or { IsBoss: true })
                return ("boss", monsterName);
            try
            {
                if (AtlasKeystoneMechanics.IsMapBoss(roll.Player, roll.Monster))
                    return ("boss", monsterName);
            }
            catch { }
        }

        if (variety.Length > 0 && IsLeagueMonsterVariety(variety))
            return ("league", monsterName);

        return ("monster", monsterName);
    }

    static string ClassifyChestOrigin(string? kind, string? id)
    {
        if (!string.IsNullOrWhiteSpace(kind) && kind.Contains("strongbox", StringComparison.OrdinalIgnoreCase))
            return "strongbox";
        if (!string.IsNullOrWhiteSpace(id))
        {
            for (int i = 0; i < LeagueChestMarkers.Length; i++)
                if (id.Contains(LeagueChestMarkers[i], StringComparison.OrdinalIgnoreCase))
                    return "league";
        }
        return "strongbox";
    }

    static bool IsLeagueMonsterVariety(string variety)
    {
        for (int i = 0; i < LeagueChestMarkers.Length; i++)
            if (variety.Contains(LeagueChestMarkers[i], StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    static string? ShortChestName(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        int slash = id.LastIndexOf('/');
        return slash >= 0 && slash < id.Length - 1 ? id[(slash + 1)..] : id;
    }

    static string NormalizeSource(string? source) => (source ?? "").Trim().ToLowerInvariant() switch
    {
        "uber_boss" => "uber_boss",
        "boss" => "boss",
        "strongbox" => "strongbox",
        "league" => "league",
        "monster" => "monster",
        "box" => "box",
        _ => "unknown",
    };

    static string? TrimDetail(string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail)) return null;
        string t = detail.Trim();
        return t.Length > 80 ? t[..80] : t;
    }

    (string Source, string? Detail) ResolveOrigin(Player player, Item item)
    {
        if (_itemOrigins.TryGetValue(item, out var exact))
        {
            _itemOrigins.Remove(item);
            return (exact.Source, exact.Detail);
        }
        if (_recentPlayerOrigins.TryGetValue(player, out var recent)
            && unchecked(Environment.TickCount64 - recent.TickMs) <= RecentOriginWindowMs)
        {
            return (recent.Source, recent.Detail);
        }
        return ("unknown", null);
    }

    // ---- Ground Drop Observer (O(1) zero-alloc when disabled) ---------------------------------

    /// <summary>
    /// Hot-path observer on GameEvents.GroundItemClaiming. Always returns false.
    /// Zero allocations when Enabled == false.
    /// </summary>
    internal bool OnGroundItemClaiming(Player player, WorldItemObject ground)
    {
        if (Volatile.Read(ref _disposed) != 0) return false;
        var rules = _rules;
        if (!rules.Enabled) return false;
        if (_suppressionDepth > 0) return false;
        if (ground is null || ground.PlayerDropped) return false;
        if (ground.Item is not { } item) return false;
        if (player is null) return false;

        try
        {
            ObserveGroundDrop(player, item, rules);
        }
        catch (Exception ex)
        {
            _log($"[drop-feed] observe error: {ex.Message}");
        }
        return false;
    }

    void ObserveGroundDrop(Player player, Item item, CompiledRuleSet rules)
    {
        var (originSource, originDetail) = ResolveOrigin(player, item);
        if (!TryClassifyItem(item, rules, originSource, out var match))
            return;

        // Deduplicate strictly per Item reference so the same ground drop is recorded once.
        if (!_seenItems.TryAdd(item, SeenMarker))
            return;

        string account = ResolveAccount(player);
        string character = ResolveCharacter(player);
        string league = ResolveLeague(player);
        string areaName = ResolveAreaName(player);
        int areaLevel = ResolveAreaLevel(player, item);
        bool shadowBanned = CheckShadowBanned(account);

        var now = DateTimeOffset.UtcNow;
        long seq = Interlocked.Increment(ref _sequence);
        string id = $"df_{now.UtcTicks}_{seq}";

        bool isUnique = item.Rarity == ItemRarity.Unique;
        bool hideUnidName = isUnique && !item.Identified && !rules.Config.RevealUnidentifiedUniqueName;
        string displayName = hideUnidName ? match.BaseType : match.ItemName;
        string? storedIcon = hideUnidName ? match.BaseIconArt : match.IconArt;
        string storedTier = hideUnidName ? "" : match.Tier;
        IReadOnlyList<string> storedTags = hideUnidName ? FilterIdentifyingTags(match.Tags) : match.Tags;
        IReadOnlyList<string>? storedStats = item.Identified ? match.Stats : null;

        if (rules.Config.PublishToWebFeed)
        {
            var entry = new DropFeedEntry(
                Id: id,
                TimestampUtc: now.ToString("O"),
                Account: account,
                Character: character,
                League: league,
                AreaName: areaName,
                AreaLevel: areaLevel,
                Category: match.Category,
                ItemName: displayName,
                BaseType: match.BaseType,
                Tier: storedTier,
                StackSize: Math.Max(1, (int)item.StackSize),
                Links: match.Links,
                Identified: item.Identified,
                Corrupted: item.Corrupted,
                Foil: match.Foil,
                ItemId: match.ItemId,
                IconArt: storedIcon,
                ShadowBanned: shadowBanned,
                Tags: storedTags,
                Source: originSource,
                SourceDetail: originDetail,
                Rarity: match.Rarity,
                ItemLevel: match.ItemLevel,
                Sockets: match.Sockets,
                Foulborn: match.Foulborn,
                Vestigial: match.Vestigial,
                Fractured: match.Fractured,
                Synthesised: match.Synthesised,
                GemLevel: match.GemLevel,
                GemQuality: match.GemQuality,
                Stats: storedStats,
                BaseIconArt: match.BaseIconArt);

            AppendEntry(entry, rules.Config.MaxHistoryEntries);
        }

        if (ShouldAnnounceInChat(rules, match.Category))
        {
            var (text, _, link) = BuildChatLine(character, areaName, item, match.UniqueName, rules.Config.RevealUnidentifiedUniqueName);
            IReadOnlyList<ChatLineItem>? links = link is not null ? [link] : null;
            DispatchChatLine(player, account, shadowBanned, text, links);
        }
    }

    /// <summary>
    /// Public integration point for CosmeticsDropsEngine and future P3.1 (MTX tiers / Mystery Boxes).
    /// Zero allocations when DropFeed or IncludeCosmetics is disabled.
    /// </summary>
    public bool RecordCosmeticDrop(
        Player player,
        string itemName,
        string kind,
        string? tier = null,
        string? source = null,
        string? sourceDetail = null,
        string? iconArt = null,
        bool isMysteryBox = false,
        IReadOnlyList<string>? extraTags = null)
    {
        if (Volatile.Read(ref _disposed) != 0) return false;
        var rules = _rules;
        if (!rules.Enabled || !rules.Config.IncludeCosmetics) return false;
        if (_suppressionDepth > 0 || player is null || string.IsNullOrWhiteSpace(itemName)) return false;

        string category = isMysteryBox ? "mystery_box" : "mtx";
        string cleanName = itemName.Trim();
        string cleanKind = string.IsNullOrWhiteSpace(kind) ? (isMysteryBox ? "Mystery Box" : "Cosmetic") : kind.Trim();
        string normSource = NormalizeSource(source ?? (isMysteryBox ? "box" : "unknown"));
        string? cleanDetail = TrimDetail(sourceDetail);
        string cleanTier = (tier ?? "").Trim();

        var tags = new List<string>(6) { category };
        string kindSlug = SlugTag(cleanKind);
        if (kindSlug.Length > 0 && !tags.Contains(kindSlug))
            tags.Add(kindSlug);
        if (cleanTier.Length > 0)
            AddUniqueTag(tags, cleanTier.ToLowerInvariant());
        if (extraTags is not null)
        {
            for (int i = 0; i < extraTags.Count; i++)
                if (!string.IsNullOrWhiteSpace(extraTags[i]))
                    AddUniqueTag(tags, extraTags[i].Trim().ToLowerInvariant());
        }

        string account = ResolveAccount(player);
        string character = ResolveCharacter(player);
        string league = ResolveLeague(player);
        string areaName = ResolveAreaName(player);
        int areaLevel = ResolveAreaLevel(player, null);
        bool shadowBanned = CheckShadowBanned(account);

        var now = DateTimeOffset.UtcNow;
        long seq = Interlocked.Increment(ref _sequence);
        string id = $"df_{now.UtcTicks}_{seq}";

        if (rules.Config.PublishToWebFeed)
        {
            var entry = new DropFeedEntry(
                Id: id,
                TimestampUtc: now.ToString("O"),
                Account: account,
                Character: character,
                League: league,
                AreaName: areaName,
                AreaLevel: areaLevel,
                Category: category,
                ItemName: cleanName,
                BaseType: cleanKind,
                Tier: cleanTier,
                StackSize: 1,
                Links: 0,
                Identified: true,
                Corrupted: false,
                Foil: false,
                ItemId: $"mtx:{cleanName}",
                IconArt: IconCatalog.NormalizeArt(iconArt),
                ShadowBanned: shadowBanned,
                Tags: tags,
                Source: normSource,
                SourceDetail: cleanDetail,
                Rarity: isMysteryBox ? "MysteryBox" : "Cosmetic");

            AppendEntry(entry, rules.Config.MaxHistoryEntries);
        }

        if (ShouldAnnounceInChat(rules, category))
        {
            string safePlayer = ChatWire.Clean(character).Trim();
            if (safePlayer.Length == 0) safePlayer = "Exile";
            string safeName = ChatWire.Clean(cleanName).Trim();
            string safeArea = ChatWire.Clean(areaName).Trim();
            if (safeArea.Length == 0) safeArea = "Wraeclast";
            string label = isMysteryBox ? "Mystery Box" : cleanKind;
            string text = $"[DropFeed]: {safePlayer} unlocked [{label}] {safeName} in {safeArea}";
            DispatchChatLine(player, account, shadowBanned, text, null);
        }

        return true;
    }

    void AppendEntry(DropFeedEntry entry, int limit)
    {
        lock (_gate)
        {
            _entries.AddFirst(entry);
            while (_entries.Count > limit)
                _entries.RemoveLast();
            Interlocked.Increment(ref _version);
            _dirty = true;
        }
        ScheduleFlush();
    }

    static bool ShouldAnnounceInChat(CompiledRuleSet rules, string primaryCategory) =>
        rules.Config.AnnounceInChat && !rules.ChatExcludedCategories.Contains(primaryCategory);

    void DispatchChatLine(Player player, string account, bool shadowBanned, string text, IReadOnlyList<ChatLineItem>? links)
    {
        bool restrict;
        try { restrict = IsChatRestricted?.Invoke(account) ?? shadowBanned; }
        catch { restrict = true; }
        Func<Player, bool>? recipientFilter = restrict
            ? recipient => ReferenceEquals(recipient, player)
                || (!string.IsNullOrWhiteSpace(account)
                    && string.Equals(recipient.Character?.Account?.Trim(), account, StringComparison.OrdinalIgnoreCase))
            : null;

        if (ChatDispatchHook is { } hook)
            hook(text, links, recipientFilter);
        else
            _chatHub?.QueueSystemLine(text, links, recipientFilter);
    }

    internal static (string Text, uint MarkAt, ChatLineItem? Link) BuildChatLine(
        string character,
        string areaName,
        Item item,
        string? uniqueName,
        bool revealUnidentifiedUniqueName)
    {
        string safePlayer = ChatWire.Clean(character).Trim();
        if (safePlayer.Length == 0) safePlayer = "Exile";
        string safeArea = ChatWire.Clean(areaName).Trim();
        if (safeArea.Length == 0) safeArea = "Wraeclast";
        string safeUnique = ChatWire.Clean(uniqueName).Trim();

        bool unidUnique = item.Rarity == ItemRarity.Unique && !item.Identified;
        string prefix;
        string suffix;
        if (unidUnique && revealUnidentifiedUniqueName && safeUnique.Length > 0)
        {
            prefix = $"[DropFeed]: {safePlayer} found {safeUnique} (";
            suffix = $") in {safeArea}";
        }
        else if (item.StackSize > 1)
        {
            prefix = $"[DropFeed]: {safePlayer} found {item.StackSize}x ";
            suffix = $" in {safeArea}";
        }
        else
        {
            prefix = $"[DropFeed]: {safePlayer} found ";
            suffix = $" in {safeArea}";
        }

        // Compute markAt directly from prefix length so any '_' inside character/unique names never shifts the link offset.
        uint markAt = (uint)prefix.Length;
        string text = prefix + ChatWire.ItemMark + suffix;

        byte[]? wire = null;
        try
        {
            var linked = item.Rarity == ItemRarity.Rare && item.CustomName != null
                && (!item.Identified || !StudioPlainName.Valid(item.CustomName)) ? item with { CustomName = null } : item;
            wire = linked.Wire();
        }
        catch { }

        var link = wire is { Length: > 0 } ? new ChatLineItem(markAt, wire) : null;
        return (text, markAt, link);
    }

    internal static int MaxLinksOf(Item item)
    {
        if (item.Links is not { Count: > 0 } links)
            return 0;
        int max = 0;
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i] > max)
                max = links[i];
        }
        return max;
    }

    internal static string? TierLabelForStockWeight(double stockWeight) =>
        LootCatalogBridge.TierIndex(stockWeight) is int ti ? $"T{ti}" : null;

    internal bool TryClassifyItem(Item item, out DropClassification result) =>
        TryClassifyItem(item, _rules, "unknown", out result);

    internal bool TryClassifyItem(Item item, string? originSource, out DropClassification result) =>
        TryClassifyItem(item, _rules, originSource ?? "unknown", out result);

    bool TryClassifyItem(Item item, CompiledRuleSet rules, string originSource, out DropClassification result)
    {
        result = default;
        var cfg = rules.Config;
        var itemsCatalog = Program.Items;
        var bt = itemsCatalog?.ByHash(item.TypeHash);

        // Forbidden Tome (ItemisedSanctum) drops too frequently and is permanently excluded from DropFeed.
        if (IsExcludedBaseType(bt))
            return false;

        // Phase 1: Ultra-cheap flag evaluation (zero IconCatalog calls, zero list/string allocations on miss).
        bool isUnique = item.Rarity == ItemRarity.Unique;
        bool isFoil = item.RelicStyle is not null;
        bool isFoulborn = item.Foulborn;
        bool isVestigial = item.Vestigial;
        bool isFractured = item.FracturedCount > 0;
        bool isSynthesised = item.Synthesised;
        int maxLinks = item.Links is { Count: > 0 } ? MaxLinksOf(item) : 0;

        MatchFlags flags = MatchFlags.None;

        // Unique metadata (only resolved when item.Rarity == Unique)
        UniqueCatalog.Definition? uniqueDef = null;
        string? uniqueName = null;
        bool isBossPool = false;
        bool isUberPool = false;
        bool isChaseUnique = false;
        int? uniqueTierIdx = null;

        if (isUnique)
        {
            uniqueDef = TryResolveUniqueDefinition(item, bt);
            uniqueName = uniqueDef?.Name ?? item.CustomName ?? bt?.Name;

            if (!string.IsNullOrEmpty(uniqueName))
            {
                bool inUberOnly = _uberOnlyUniqueNames.Contains(uniqueName);
                bool inBossPool = uniqueDef?.EncounterOnly == true || _bossUniqueNames.Contains(uniqueName);
                isBossPool = inBossPool || inUberOnly;
                isUberPool = inUberOnly || (inBossPool && string.Equals(originSource, "uber_boss", StringComparison.Ordinal));

                if (isUberPool && cfg.IncludeUberUniques)
                    flags |= MatchFlags.UberUnique;
                else if (isBossPool && cfg.IncludeBossUniques)
                    flags |= MatchFlags.BossUnique;

                if (cfg.IncludeUniqueAllowlistEnabled && rules.UniqueAllowlist.Count > 0
                    && rules.UniqueAllowlist.Contains(uniqueName))
                {
                    isChaseUnique = true;
                    flags |= MatchFlags.ChaseUnique;
                }

                double stockWeight = _lootCatalog.StockUniqueWeight(uniqueName);
                if (stockWeight <= 0 && uniqueDef is not null)
                {
                    string lk = UniqueCatalogBridge.MakeKey(uniqueDef.Name, uniqueDef.BaseTypeId);
                    if (_lootCatalog.UniqueByKey(lk) is { BaseWeight: > 0 } le)
                        stockWeight = le.BaseWeight;
                }
                uniqueTierIdx = LootCatalogBridge.TierIndex(stockWeight);
                if (cfg.IncludeUniques && uniqueTierIdx is int ti && ti <= cfg.MaxUniqueTier)
                    flags |= MatchFlags.UniqueTier;
            }
        }

        // Foil & Gems
        int gemLevel = 0;
        int gemQuality = 0;
        bool isAwakenedGem = false;
        bool isVaalGem = false;
        bool isHighGem = false;

        if (isFoil && cfg.IncludeAwakenedAndFoil)
            flags |= MatchFlags.Foil;

        if (bt is not null)
        {
            var gemType = itemsCatalog?.Gem(bt);
            if (gemType is not null)
            {
                isAwakenedGem = gemType.IsAwakened || _awakenedGemIds.Contains(bt.Id) || _awakenedGemNames.Contains(bt.Name);
                if (isAwakenedGem && cfg.IncludeAwakenedAndFoil)
                    flags |= MatchFlags.AwakenedGem;

                if (cfg.IncludeHighLevelGems || flags != MatchFlags.None)
                {
                    gemLevel = gemType.Level(item.GemExperience);
                    gemQuality = item.Quality;
                    isVaalGem = gemType.IsVaal;
                    isHighGem = (gemLevel >= 21 && (gemQuality >= 20 || isVaalGem))
                        || (gemLevel >= 20 && gemQuality >= 23);
                    if (isHighGem && cfg.IncludeHighLevelGems)
                        flags |= MatchFlags.HighGem;
                }
            }

            // Idols (AtlasRelic)
            if (string.Equals(bt.Class, "AtlasRelic", StringComparison.OrdinalIgnoreCase))
            {
                if (cfg.IncludeIdols && IsNoteworthyIdol(item, bt))
                    flags |= MatchFlags.Idol;
            }

            // Reliquary Keys & Valdo's Puzzle Box (Forbidden Tome / ItemisedSanctum is excluded)
            if (cfg.IncludeReliquaryKeys && IsReliquaryKey(bt))
                flags |= MatchFlags.ReliquaryKey;

            // Uber Boss Fragments (CurrencyUberBossKey*) & rare Mirage Saresh key (The Black Barya)
            if (cfg.IncludeUberFragments
                && (bt.Id.StartsWith(UberBossKeyPrefix, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(bt.Id, FaridunBossKeyId, StringComparison.OrdinalIgnoreCase)))
                flags |= MatchFlags.UberFragment;

            // League special items (Tattoos, Omens, Allflame Embers)
            if (cfg.IncludeLeagueSpecial && IsLeagueSpecialItem(bt))
                flags |= MatchFlags.LeagueSpecial;

            // Currency / Divination Card / Scarab Allowlists
            var lootMeta = _lootCatalog.ItemById(bt.Id);
            string? lootCat = lootMeta?.Category;
            bool isScarab = string.Equals(lootCat, "scarab", StringComparison.Ordinal)
                || bt.Id.Contains("/Scarabs/", StringComparison.OrdinalIgnoreCase);
            bool isCard = !isScarab && (string.Equals(lootCat, "card", StringComparison.Ordinal)
                || string.Equals(bt.Class, "DivinationCard", StringComparison.OrdinalIgnoreCase));
            bool isCurrency = !isScarab && !isCard && (string.Equals(lootCat, "currency", StringComparison.Ordinal)
                || string.Equals(bt.Class, "StackableCurrency", StringComparison.OrdinalIgnoreCase));

            if (isCurrency && rules.CurrencyAllowlist.Count > 0
                && (rules.CurrencyAllowlist.Contains(bt.Id) || rules.CurrencyAllowlist.Contains(bt.Name)))
                flags |= MatchFlags.Currency;
            else if (isCard && rules.CardAllowlist.Count > 0
                && (rules.CardAllowlist.Contains(bt.Id) || rules.CardAllowlist.Contains(bt.Name)))
                flags |= MatchFlags.Card;
            else if (isScarab && rules.ScarabAllowlist.Count > 0
                && (rules.ScarabAllowlist.Contains(bt.Id) || rules.ScarabAllowlist.Contains(bt.Name)))
                flags |= MatchFlags.Scarab;

            // Optional Rare Jewels (Cluster / Abyss high ilvl) & T17 Maps
            if (cfg.IncludeRareJewelsAndMaps)
            {
                if (_t17MapBaseIds.Contains(bt.Id))
                    flags |= MatchFlags.T17Map;
                else if (item.ItemLevel >= cfg.RareJewelMinItemLevel
                    && (bt.Cluster is not null || string.Equals(bt.Class, "AbyssJewel", StringComparison.OrdinalIgnoreCase)))
                    flags |= MatchFlags.RareJewel;
            }
        }

        // Foulborn / Vestigial
        if (isFoulborn && cfg.IncludeFoulbornAndVestigial)
            flags |= MatchFlags.Foulborn;
        if (isVestigial && cfg.IncludeFoulbornAndVestigial)
            flags |= MatchFlags.Vestigial;

        // Opt-in categories (off by default)
        if (cfg.IncludeSixLinks && maxLinks >= 6)
            flags |= MatchFlags.SixLink;
        if (cfg.IncludeFractured && isFractured && item.ItemLevel >= cfg.FracturedMinItemLevel)
            flags |= MatchFlags.Fractured;
        if (cfg.IncludeSynthesised && isSynthesised)
            flags |= MatchFlags.Synthesised;

        bool isDoubleCorrupt = false;
        bool isExperimentalOrReplica = false;
        if (cfg.IncludeInfluencedDoubleCorrupt || flags != MatchFlags.None)
        {
            if (item.Corrupted && item.Mods is { Count: >= 2 })
                isDoubleCorrupt = CountCorruptedImplicits(item, itemsCatalog) >= 2;
            isExperimentalOrReplica = (bt is not null && bt.Tags.Contains("experimental_base"))
                || (isUnique && !string.IsNullOrEmpty(uniqueName) && uniqueName.StartsWith("Replica ", StringComparison.OrdinalIgnoreCase));

            if (cfg.IncludeInfluencedDoubleCorrupt)
            {
                if (isDoubleCorrupt) flags |= MatchFlags.DoubleCorrupt;
                if (isExperimentalOrReplica) flags |= MatchFlags.ExperimentalBase;
            }
        }

        if (flags == MatchFlags.None)
            return false;

        // Phase 2: Item matched! Now resolve names, primary category, multi-tags, IconCatalog, sockets & safe stats.
        string itemId = bt?.Id ?? $"hash:{item.TypeHash}";
        bool rare = item.Rarity == ItemRarity.Rare;
        string baseName = bt?.Name ?? (rare ? null : item.CustomName) ?? itemId;
        string displayItemName = isUnique
            ? (!string.IsNullOrWhiteSpace(uniqueName) ? uniqueName : baseName)
            : rare && !item.Identified ? baseName : StudioPlainName.Display(item.CustomName, rare) ?? baseName;
        string ruleName = rare ? baseName : displayItemName;

        string primaryCategory = ChoosePrimaryCategory(flags);
        string tierLabel = ResolveTierLabel(primaryCategory, flags, uniqueTierIdx, isUberPool, isBossPool, isFoil, isAwakenedGem, isHighGem, gemLevel, gemQuality, maxLinks, ruleName);
        var tags = BuildMultiTags(
            primaryCategory, flags, isUnique, uniqueTierIdx, isUberPool, isBossPool, isChaseUnique,
            isFoil, isAwakenedGem, isHighGem, isVaalGem, isFoulborn, isVestigial, isFractured,
            isSynthesised, isDoubleCorrupt, isExperimentalOrReplica, maxLinks, item.Corrupted, ruleName, bt);

        string? baseIconArt = ResolveBaseIconArt(bt?.Id, baseName);
        string? iconArt = ResolveItemIconArt(item, bt, isUnique, uniqueName, baseName, isAwakenedGem || gemLevel > 0, baseIconArt);
        string rarityStr = ResolveItemRarityLabel(item, bt, flags);
        string? socketsStr = FormatSockets(item);
        IReadOnlyList<string>? stats = item.Identified ? ExtractSafeItemStats(item, itemsCatalog) : null;

        result = new DropClassification(
            Category: primaryCategory,
            ItemName: displayItemName,
            BaseType: baseName,
            Tier: tierLabel,
            Links: maxLinks,
            Foil: isFoil,
            ItemId: itemId,
            UniqueName: isUnique ? uniqueName : null,
            IconArt: iconArt,
            BaseIconArt: baseIconArt,
            Tags: tags,
            Rarity: rarityStr,
            ItemLevel: item.ItemLevel,
            Sockets: socketsStr,
            Foulborn: isFoulborn,
            Vestigial: isVestigial,
            Fractured: isFractured,
            Synthesised: isSynthesised,
            GemLevel: gemLevel,
            GemQuality: gemQuality,
            Stats: stats);
        return true;
    }

    static bool IsNoteworthyIdol(Item item, ItemCatalog.BaseType bt)
    {
        if (item.Rarity == ItemRarity.Unique) return true;
        if (item.Rarity != ItemRarity.Rare) return false;
        if (string.Equals(bt.Id, ConquerorIdolId, StringComparison.OrdinalIgnoreCase)) return true;
        return item.ItemLevel >= 81
            && (string.Equals(bt.Id, LargeIdol1x3Id, StringComparison.OrdinalIgnoreCase)
                || string.Equals(bt.Id, LargeIdol3x1Id, StringComparison.OrdinalIgnoreCase));
    }

    static bool IsExcludedBaseType(ItemCatalog.BaseType? bt) =>
        bt is not null
        && (string.Equals(bt.Class, "ItemisedSanctum", StringComparison.OrdinalIgnoreCase)
            || string.Equals(bt.Name, "Forbidden Tome", StringComparison.OrdinalIgnoreCase));

    internal static bool IsExcludedEntry(DropFeedEntry? e) =>
        e is not null
        && (!IsRare(e) && string.Equals(e.ItemName, "Forbidden Tome", StringComparison.OrdinalIgnoreCase)
            || string.Equals(e.BaseType, "Forbidden Tome", StringComparison.OrdinalIgnoreCase)
            || (e.ItemId is not null
                && (e.ItemId.Contains("ItemisedSanctum", StringComparison.OrdinalIgnoreCase)
                    || e.ItemId.Contains("/Sanctum/SanctumKey", StringComparison.OrdinalIgnoreCase))));

    static bool IsReliquaryKey(ItemCatalog.BaseType bt) =>
        string.Equals(bt.Class, "VaultKey", StringComparison.OrdinalIgnoreCase)
        || string.Equals(bt.Id, ValdoPuzzleBoxId, StringComparison.OrdinalIgnoreCase)
        || string.Equals(bt.Id, ValdoMapKeyId, StringComparison.OrdinalIgnoreCase);

    static bool IsLeagueSpecialItem(ItemCatalog.BaseType bt) =>
        string.Equals(bt.Class, "NecropolisPack", StringComparison.OrdinalIgnoreCase)
        || bt.Id.StartsWith(TattooIdPrefix, StringComparison.OrdinalIgnoreCase)
        || bt.Id.StartsWith(OmenIdPrefix, StringComparison.OrdinalIgnoreCase)
        || bt.Tags.Contains("str_tattoo")
        || bt.Tags.Contains("dex_tattoo")
        || bt.Tags.Contains("int_tattoo");

    static int CountCorruptedImplicits(Item item, ItemCatalog? itemsCatalog)
    {
        if (itemsCatalog?.Mods is not { } modCatalog || item.Mods is not { Count: > 0 } mods)
            return 0;
        int count = 0;
        for (int i = 0; i < mods.Count; i++)
        {
            if (mods[i].Section != ModSection.Implicit) continue;
            var def = modCatalog.ByHash(mods[i].Hash);
            if (def is not null && def.GenerationType == CorruptedImplicitGenerationType)
                count++;
        }
        return count;
    }

    static string ChoosePrimaryCategory(MatchFlags f)
    {
        if ((f & MatchFlags.UberUnique) != 0) return "uber_unique";
        if ((f & MatchFlags.BossUnique) != 0) return "boss_unique";
        if ((f & MatchFlags.Idol) != 0) return "idol";
        if ((f & (MatchFlags.Foil | MatchFlags.AwakenedGem | MatchFlags.HighGem)) != 0) return "awakened_foil";
        if ((f & (MatchFlags.ChaseUnique | MatchFlags.UniqueTier)) != 0) return "unique";
        if ((f & MatchFlags.ReliquaryKey) != 0) return "reliquary_key";
        if ((f & MatchFlags.UberFragment) != 0) return "uber_fragment";
        if ((f & MatchFlags.Currency) != 0) return "currency";
        if ((f & MatchFlags.Card) != 0) return "card";
        if ((f & MatchFlags.Scarab) != 0) return "scarab";
        if ((f & (MatchFlags.Foulborn | MatchFlags.Vestigial)) != 0) return "foulborn_vestigial";
        if ((f & MatchFlags.LeagueSpecial) != 0) return "league_special";
        if ((f & (MatchFlags.DoubleCorrupt | MatchFlags.ExperimentalBase)) != 0) return "influenced_double_corrupt";
        if ((f & MatchFlags.SixLink) != 0) return "six_link";
        if ((f & MatchFlags.Fractured) != 0) return "fractured";
        if ((f & MatchFlags.Synthesised) != 0) return "synthesised";
        if ((f & (MatchFlags.T17Map | MatchFlags.RareJewel)) != 0) return "rare_jewels_maps";
        return "unique";
    }

    static string ResolveTierLabel(
        string primaryCategory,
        MatchFlags f,
        int? uniqueTierIdx,
        bool isUberPool,
        bool isBossPool,
        bool isFoil,
        bool isAwakenedGem,
        bool isHighGem,
        int gemLevel,
        int gemQuality,
        int maxLinks,
        string itemName)
    {
        if (string.Equals(itemName, "Mirror of Kalandra", StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemName, "Hinekora's Lock", StringComparison.OrdinalIgnoreCase))
            return "Mirror";
        if (uniqueTierIdx is int ti)
            return $"T{ti}";
        if (isUberPool) return "Uber";
        if (isBossPool) return "Boss";
        if (isAwakenedGem) return "Awakened";
        if (isHighGem) return $"{gemLevel}/{gemQuality}";
        if (isFoil) return "Foil";
        if (primaryCategory == "reliquary_key") return "Vault";
        if (primaryCategory == "uber_fragment") return "Uber";
        if ((f & MatchFlags.T17Map) != 0) return "T17";
        if (primaryCategory == "six_link" || maxLinks >= 6) return "6L";
        if ((f & MatchFlags.Foulborn) != 0) return "Foulborn";
        if ((f & MatchFlags.Vestigial) != 0) return "Vestigial";
        if ((f & MatchFlags.DoubleCorrupt) != 0) return "2×Corrupt";
        if ((f & MatchFlags.Synthesised) != 0) return "Synth";
        if ((f & MatchFlags.Fractured) != 0) return "Fractured";
        return "";
    }

    static List<string> BuildMultiTags(
        string primaryCategory,
        MatchFlags f,
        bool isUnique,
        int? uniqueTierIdx,
        bool isUberPool,
        bool isBossPool,
        bool isChaseUnique,
        bool isFoil,
        bool isAwakenedGem,
        bool isHighGem,
        bool isVaalGem,
        bool isFoulborn,
        bool isVestigial,
        bool isFractured,
        bool isSynthesised,
        bool isDoubleCorrupt,
        bool isExperimentalOrReplica,
        int maxLinks,
        bool corrupted,
        string itemName,
        ItemCatalog.BaseType? bt)
    {
        var tags = new List<string>(8);
        AddUniqueTag(tags, primaryCategory);

        if (JackpotNames.Contains(itemName))
            AddUniqueTag(tags, "jackpot");
        if (string.Equals(itemName, "Mirror of Kalandra", StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemName, "Hinekora's Lock", StringComparison.OrdinalIgnoreCase))
            AddUniqueTag(tags, "mirror");

        if (isUnique) AddUniqueTag(tags, "unique");
        if (uniqueTierIdx is int ti) AddUniqueTag(tags, $"t{ti}");
        if (isChaseUnique) AddUniqueTag(tags, "chase_unique");
        if (isUberPool) { AddUniqueTag(tags, "uber"); AddUniqueTag(tags, "uber_unique"); AddUniqueTag(tags, "boss"); }
        else if (isBossPool) { AddUniqueTag(tags, "boss"); AddUniqueTag(tags, "boss_unique"); }

        if (isFoil) AddUniqueTag(tags, "foil");
        if (isAwakenedGem) AddUniqueTag(tags, "awakened");
        if (isHighGem) AddUniqueTag(tags, isVaalGem ? "vaal_21" : "high_gem");
        if (isFoulborn) { AddUniqueTag(tags, "foulborn"); AddUniqueTag(tags, "foulborn_vestigial"); }
        if (isVestigial) { AddUniqueTag(tags, "vestigial"); AddUniqueTag(tags, "foulborn_vestigial"); }
        if (maxLinks >= 6) AddUniqueTag(tags, "six_link");
        if (isFractured) AddUniqueTag(tags, "fractured");
        if (isSynthesised) AddUniqueTag(tags, "synthesised");
        if (isDoubleCorrupt) { AddUniqueTag(tags, "double_corrupt"); AddUniqueTag(tags, "influenced_double_corrupt"); }
        if (isExperimentalOrReplica) AddUniqueTag(tags, "experimental");
        if ((f & MatchFlags.Idol) != 0 || string.Equals(bt?.Class, "AtlasRelic", StringComparison.OrdinalIgnoreCase))
            AddUniqueTag(tags, "idol");
        if ((f & MatchFlags.ReliquaryKey) != 0) AddUniqueTag(tags, "reliquary_key");
        if ((f & MatchFlags.UberFragment) != 0) { AddUniqueTag(tags, "uber_fragment"); AddUniqueTag(tags, "uber"); }
        if ((f & MatchFlags.LeagueSpecial) != 0) AddUniqueTag(tags, "league_special");
        if ((f & MatchFlags.T17Map) != 0) AddUniqueTag(tags, "t17_map");
        if ((f & MatchFlags.RareJewel) != 0) AddUniqueTag(tags, "rare_jewel");
        if (corrupted) AddUniqueTag(tags, "corrupted");

        return tags;
    }

    static void AddUniqueTag(List<string> tags, string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return;
        for (int i = 0; i < tags.Count; i++)
            if (string.Equals(tags[i], tag, StringComparison.OrdinalIgnoreCase))
                return;
        tags.Add(tag);
    }

    static string SlugTag(string text)
    {
        var sb = new StringBuilder(text.Length);
        bool prevDash = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = char.ToLowerInvariant(text[i]);
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
                prevDash = false;
            }
            else if (!prevDash && sb.Length > 0)
            {
                sb.Append('_');
                prevDash = true;
            }
        }
        return sb.ToString().Trim('_');
    }

    static string? ResolveBaseIconArt(string? baseTypeId, string? baseName, string? fallback = null)
    {
        if (!string.IsNullOrWhiteSpace(fallback) && IconCatalog.NormalizeArt(fallback) is { } fb)
            return fb;
        if (!string.IsNullOrWhiteSpace(baseTypeId) && IconCatalog.NormalizeArt(IconCatalog.ByBaseId(baseTypeId)) is { } byId)
            return byId;
        if (!string.IsNullOrWhiteSpace(baseName) && IconCatalog.NormalizeArt(IconCatalog.ByBaseName(baseName)) is { } byName)
            return byName;
        return null;
    }

    static string? ResolveItemIconArt(
        Item item,
        ItemCatalog.BaseType? bt,
        bool isUnique,
        string? uniqueName,
        string baseName,
        bool isGem,
        string? baseIconArt)
    {
        if (isUnique)
        {
            return IconCatalog.NormalizeArt(IconCatalog.ForUnique(uniqueName, bt?.Id, baseName))
                ?? IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity))
                ?? baseIconArt;
        }
        if (bt?.Class == "DivinationCard" && baseIconArt is not null) return baseIconArt;
        if (isGem && bt is not null)
        {
            return IconCatalog.NormalizeArt(IconCatalog.ForGem(bt.Name, bt.Id))
                ?? IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity))
                ?? baseIconArt;
        }
        return IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity))
            ?? baseIconArt;
    }

    static string ResolveItemRarityLabel(Item item, ItemCatalog.BaseType? bt, MatchFlags f)
    {
        if (item.Rarity == ItemRarity.Unique) return "Unique";
        if ((f & MatchFlags.Card) != 0 || string.Equals(bt?.Class, "DivinationCard", StringComparison.OrdinalIgnoreCase)) return "DivinationCard";
        if ((f & (MatchFlags.AwakenedGem | MatchFlags.HighGem)) != 0 || (bt is not null && Program.Items?.Gem(bt) is not null)) return "Gem";
        if ((f & (MatchFlags.Currency | MatchFlags.Scarab | MatchFlags.UberFragment | MatchFlags.ReliquaryKey | MatchFlags.LeagueSpecial)) != 0) return "Currency";
        return item.Rarity switch
        {
            ItemRarity.Rare => "Rare",
            ItemRarity.Magic => "Magic",
            _ => "Normal",
        };
    }

    internal static string? FormatSockets(Item item)
    {
        if (item.Sockets is not { Count: > 0 } sockets)
            return null;
        var sb = new StringBuilder(sockets.Count * 2);
        var links = item.Links;
        int idx = 0;
        if (links is { Count: > 0 })
        {
            for (int g = 0; g < links.Count && idx < sockets.Count; g++)
            {
                int groupLen = Math.Max(1, (int)links[g]);
                if (g > 0 && sb.Length > 0) sb.Append(' ');
                for (int k = 0; k < groupLen && idx < sockets.Count; k++, idx++)
                {
                    if (k > 0) sb.Append('-');
                    sb.Append(SocketChar(sockets[idx].Colour));
                }
            }
        }
        while (idx < sockets.Count)
        {
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(SocketChar(sockets[idx].Colour));
            idx++;
        }
        return sb.Length > 0 ? sb.ToString() : null;
    }

    static char SocketChar(SocketColour c) => c switch
    {
        SocketColour.Red => 'R',
        SocketColour.Green => 'G',
        SocketColour.Blue => 'B',
        SocketColour.White => 'W',
        SocketColour.Abyss => 'A',
        SocketColour.Delve => 'D',
        _ => 'W',
    };

    IReadOnlyList<string>? ExtractSafeItemStats(Item item, ItemCatalog? itemsCatalog)
    {
        if (!item.Identified || item.Mods is not { Count: > 0 } mods || itemsCatalog?.Mods is not { } modCatalog)
            return null;

        var lines = new List<string>(Math.Min(mods.Count, 10));
        // Implicits & Enchants first, then Explicits; never include ModSection.Hidden.
        for (int pass = 0; pass < 2 && lines.Count < 10; pass++)
        {
            for (int i = 0; i < mods.Count && lines.Count < 10; i++)
            {
                var m = mods[i];
                if (m.Section == ModSection.Hidden) continue;
                bool isImp = m.Section is ModSection.Implicit or ModSection.Enchant;
                if ((pass == 0) != isImp) continue;

                var def = modCatalog.ByHash(m.Hash);
                if (def is null) continue;
                string? formatted = FormatRolledMod(def, m.Values);
                if (string.IsNullOrWhiteSpace(formatted)) continue;
                string prefix = m.Section switch
                {
                    ModSection.Enchant => "[Enchant] ",
                    ModSection.Implicit => "[Implicit] ",
                    _ => "",
                };
                lines.Add(prefix + formatted);
            }
        }
        return lines.Count > 0 ? lines : null;
    }

    string? FormatRolledMod(ModCatalog.Mod mod, IReadOnlyList<int> values)
    {
        if (_formatter is null || mod.Stats.Count == 0) return null;
        try
        {
            var custom = new (int Min, int Max)[mod.Stats.Count];
            for (int i = 0; i < mod.Stats.Count; i++)
            {
                int v = i < values.Count ? values[i] : mod.RangeAt(i).Min;
                custom[i] = (v, v);
            }
            string text = _formatter.FormatMod(mod, custom);
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
        catch
        {
            return null;
        }
    }

    UniqueCatalog.Definition? TryResolveUniqueDefinition(Item item, ItemCatalog.BaseType? bt)
    {
        if (item.Rarity != ItemRarity.Unique) return null;
        try
        {
            var fromGame = Game.Uniques?.DefinitionOf(item);
            if (fromGame is not null) return fromGame;
        }
        catch { }

        try
        {
            var fromBridge = _uniqueCatalog.Catalog.DefinitionOf(item);
            if (fromBridge is not null) return fromBridge;
        }
        catch { }

        if (string.IsNullOrWhiteSpace(item.CustomName)) return null;
        if (bt is not null)
        {
            string ck = UniqueCatalogBridge.MakeKey(item.CustomName, bt.Id);
            if (_uniqueByCompositeKey.TryGetValue(ck, out var exact))
                return exact;
        }
        return _uniqueByNameOnly.TryGetValue(item.CustomName, out var byName) ? byName : null;
    }

    // ---- Centralized Privacy Masking (Unidentified Uniques + Shadow Ban) ----------------------

    internal static bool IsUniqueEntry(DropFeedEntry entry)
    {
        if (IsRare(entry)) return false;
        if (string.Equals(entry.Rarity, "Unique", StringComparison.OrdinalIgnoreCase))
            return true;
        if (entry.Category is "unique" or "boss_unique" or "uber_unique")
            return true;
        if (entry.Tags is not null)
        {
            for (int i = 0; i < entry.Tags.Count; i++)
                if (string.Equals(entry.Tags[i], "unique", StringComparison.OrdinalIgnoreCase))
                    return true;
        }
        // Legacy fallback for old schema v1 Foil / 6L unique entries lacking Rarity & Tags:
        if (!string.IsNullOrWhiteSpace(entry.BaseType)
            && !string.Equals(entry.ItemName, entry.BaseType, StringComparison.OrdinalIgnoreCase)
            && (entry.Foil || entry.Category is "awakened_foil" or "six_link")
            && !entry.ItemId.StartsWith("Metadata/Items/Gems/", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    static bool IsIdentifyingTag(string tag)
    {
        if (string.Equals(tag, "chase_unique", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tag, "jackpot", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tag, "mirror", StringComparison.OrdinalIgnoreCase))
            return true;
        if (tag.Length == 2 && (tag[0] == 't' || tag[0] == 'T') && tag[1] is >= '0' and <= '6')
            return true;
        return false;
    }

    static IReadOnlyList<string> FilterIdentifyingTags(IReadOnlyList<string>? tags)
    {
        if (tags is null || tags.Count == 0) return [];
        var filtered = new List<string>(tags.Count);
        for (int i = 0; i < tags.Count; i++)
            if (!IsIdentifyingTag(tags[i]))
                filtered.Add(tags[i]);
        return filtered;
    }

    static bool IsRare(DropFeedEntry entry) => string.Equals(entry.Rarity, "Rare", StringComparison.OrdinalIgnoreCase);

    static IReadOnlyList<string> EnsureTags(DropFeedEntry e)
    {
        if (e.Tags is { Count: > 0 } existing) return existing;
        var tags = new List<string>(6);
        AddUniqueTag(tags, e.Category);
        string ruleName = IsRare(e) ? e.BaseType : e.ItemName;
        if (JackpotNames.Contains(ruleName)) AddUniqueTag(tags, "jackpot");
        if (string.Equals(ruleName, "Mirror of Kalandra", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ruleName, "Hinekora's Lock", StringComparison.OrdinalIgnoreCase))
            AddUniqueTag(tags, "mirror");
        if (IsUniqueEntry(e)) AddUniqueTag(tags, "unique");
        if (!string.IsNullOrWhiteSpace(e.Tier))
        {
            string tl = e.Tier.Trim().ToLowerInvariant();
            if (tl is "t0" or "t1" or "t2" or "t3" or "t4" or "t5" or "t6" or "boss" or "uber" or "awakened" or "foil")
                AddUniqueTag(tags, tl);
        }
        if (e.Foil) AddUniqueTag(tags, "foil");
        if (e.Links >= 6) AddUniqueTag(tags, "six_link");
        if (e.Corrupted) AddUniqueTag(tags, "corrupted");
        if (e.Foulborn) AddUniqueTag(tags, "foulborn");
        if (e.Vestigial) AddUniqueTag(tags, "vestigial");
        if (e.Fractured) AddUniqueTag(tags, "fractured");
        if (e.Synthesised) AddUniqueTag(tags, "synthesised");
        return tags;
    }

    static string InferLegacyRarity(DropFeedEntry e)
    {
        if (!string.IsNullOrWhiteSpace(e.Rarity)) return e.Rarity;
        if (IsUniqueEntry(e)) return "Unique";
        return e.Category switch
        {
            "currency" or "scarab" or "reliquary_key" or "uber_fragment" or "league_special" => "Currency",
            "card" => "DivinationCard",
            "awakened_foil" => e.Foil ? "Unique" : "Gem",
            "mtx" => "Cosmetic",
            "mystery_box" => "MysteryBox",
            _ => "Rare",
        };
    }

    static DropFeedEntry NormalizeStoredEntry(DropFeedEntry raw)
    {
        var tags = EnsureTags(raw);
        string rarity = InferLegacyRarity(raw);
        if (raw.Identified && raw.Category == "card" && ResolveBaseIconArt(raw.ItemId, raw.BaseType) is { } face)
            raw = raw with { IconArt = face };
        string source = NormalizeSource(raw.Source);
        string? baseArt = raw.BaseIconArt;
        if (string.IsNullOrWhiteSpace(baseArt) && string.Equals(rarity, "Unique", StringComparison.OrdinalIgnoreCase))
            baseArt = ResolveBaseIconArt(raw.ItemId, raw.BaseType);
        IReadOnlyList<string>? stats = raw.Identified ? raw.Stats : null;
        return raw with
        {
            Tags = tags,
            Rarity = rarity,
            Source = source,
            BaseIconArt = baseArt,
            Stats = stats,
        };
    }

    static (string ItemName, string? IconArt, string Tier, IReadOnlyList<string> Tags, IReadOnlyList<string>? Stats)
        ApplyUnidentifiedPrivacy(DropFeedEntry entry, bool revealUnidentifiedUniqueName)
    {
        var tags = EnsureTags(entry);
        // Unidentified items NEVER expose rolled stats/mods in any mode.
        IReadOnlyList<string>? safeStats = entry.Identified ? entry.Stats : null;

        if (!entry.Identified && IsUniqueEntry(entry) && !revealUnidentifiedUniqueName)
        {
            string maskedName = !string.IsNullOrWhiteSpace(entry.BaseType) ? entry.BaseType : "Unidentified Unique";
            // Strictly substitute base icon (IconCatalog.ByBaseId / ByBaseName), never leaking the unique's iconArt.
            string? maskedIcon = ResolveBaseIconArt(entry.ItemId, entry.BaseType, entry.BaseIconArt);
            return (maskedName, maskedIcon, "", FilterIdentifyingTags(tags), null);
        }

        // Resolve older MTX rows after privacy masking, without changing stored feed history.
        var art = entry.IconArt;
        if (string.IsNullOrEmpty(art) && entry.Category is "mtx" or "mystery_box")
            art = IconCatalog.ForCosmetic(entry.ItemName);
        string display = IsRare(entry) && (!entry.Identified || !StudioPlainName.Valid(entry.ItemName))
            ? entry.BaseType : entry.ItemName;
        return (display, art, entry.Tier, tags, safeStats);
    }

    bool CheckShadowBanned(string? account)
    {
        if (string.IsNullOrWhiteSpace(account)) return false;
        if (_state.Current.EffectiveSandbox.PrivateAccount(account)) return true;
        var predicate = IsAccountShadowBanned;
        if (predicate is null) return false;
        try { return predicate(account.Trim()); }
        catch { return true; }
    }

    bool IsEntryShadowBanned(DropFeedEntry entry) =>
        entry.ShadowBanned || CheckShadowBanned(entry.Account);

    // ---- Queries (Admin & Portal) -------------------------------------------------------------

    public DropFeedQueryResult<DropFeedEntry> QueryAdmin(
        long? sinceVersion = null,
        string? category = null,
        string? league = null,
        string? query = null,
        string? source = null,
        string? tier = null,
        string? period = null)
    {
        long version = Interlocked.Read(ref _version);
        if (sinceVersion is long sv && sv == version)
            return new DropFeedQueryResult<DropFeedEntry>(version, false, [], GetStoredCount(), GetKnownLeagues(includeShadowBanned: true));

        DropFeedConfig cfg;
        List<DropFeedEntry> snapshot;
        lock (_gate)
        {
            version = Interlocked.Read(ref _version);
            cfg = _rules.Config;
            snapshot = [.. _entries];
        }

        var leagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var filtered = new List<DropFeedEntry>(snapshot.Count);
        string cat = (category ?? "").Trim();
        string lg = (league ?? "").Trim();
        string q = (query ?? "").Trim();
        string src = (source ?? "").Trim();
        string tr = (tier ?? "").Trim();
        DateTimeOffset? cutoff = ParsePeriodCutoff(period);

        for (int i = 0; i < snapshot.Count; i++)
        {
            var raw = snapshot[i];
            if (IsExcludedEntry(raw))
                continue;
            bool sb = IsEntryShadowBanned(raw);
            var (itemName, iconArt, tierVal, tags, stats) = ApplyUnidentifiedPrivacy(raw, cfg.RevealUnidentifiedUniqueName);
            string normSource = NormalizeSource(raw.Source);
            var entry = raw with
            {
                ShadowBanned = sb,
                ItemName = itemName,
                IconArt = iconArt,
                Tier = tierVal,
                Tags = tags,
                Stats = stats,
                Source = normSource,
                Rarity = InferLegacyRarity(raw),
            };

            if (!string.IsNullOrWhiteSpace(entry.League))
                leagues.Add(entry.League);
            if (!MatchesFilters(entry.Category, entry.Tags, entry.Tier, normSource, entry.TimestampUtc, entry.League,
                entry.ItemName, entry.BaseType, entry.Character, entry.Account, entry.AreaName, entry.SourceDetail,
                cat, lg, q, src, tr, cutoff))
                continue;
            filtered.Add(entry);
        }

        return new DropFeedQueryResult<DropFeedEntry>(
            Version: version,
            Changed: true,
            Entries: filtered,
            TotalCount: snapshot.Count,
            Leagues: [.. leagues.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)]);
    }

    public DropFeedQueryResult<PublicDropFeedEntry> QueryPortal(
        long? sinceVersion = null,
        string? category = null,
        string? league = null,
        string? query = null,
        string? source = null,
        string? tier = null,
        string? period = null)
    {
        long version = Interlocked.Read(ref _version);
        if (sinceVersion is long sv && sv == version)
            return new DropFeedQueryResult<PublicDropFeedEntry>(version, false, [], 0, []);

        DropFeedConfig cfg;
        List<DropFeedEntry> snapshot;
        lock (_gate)
        {
            version = Interlocked.Read(ref _version);
            cfg = _rules.Config;
            snapshot = [.. _entries];
        }

        var leagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var filtered = new List<PublicDropFeedEntry>(snapshot.Count);
        int visibleTotal = 0;
        string cat = (category ?? "").Trim();
        string lg = (league ?? "").Trim();
        string q = (query ?? "").Trim();
        string src = (source ?? "").Trim();
        string tr = (tier ?? "").Trim();
        DateTimeOffset? cutoff = ParsePeriodCutoff(period);

        for (int i = 0; i < snapshot.Count; i++)
        {
            var raw = snapshot[i];
            if (IsExcludedEntry(raw) || IsEntryShadowBanned(raw))
                continue;
            visibleTotal++;
            if (!string.IsNullOrWhiteSpace(raw.League))
                leagues.Add(raw.League);

            var (itemName, iconArt, tierVal, tags, stats) = ApplyUnidentifiedPrivacy(raw, cfg.RevealUnidentifiedUniqueName);
            string normSource = NormalizeSource(raw.Source);

            if (!MatchesFilters(raw.Category, tags, tierVal, normSource, raw.TimestampUtc, raw.League,
                itemName, raw.BaseType, raw.Character, "", raw.AreaName, raw.SourceDetail,
                cat, lg, q, src, tr, cutoff))
                continue;

            filtered.Add(new PublicDropFeedEntry(
                Id: raw.Id,
                TimestampUtc: raw.TimestampUtc,
                Character: raw.Character,
                League: raw.League,
                AreaName: raw.AreaName,
                AreaLevel: raw.AreaLevel,
                Category: raw.Category,
                ItemName: itemName,
                BaseType: raw.BaseType,
                Tier: tierVal,
                StackSize: raw.StackSize,
                Links: raw.Links,
                Identified: raw.Identified,
                Corrupted: raw.Corrupted,
                Foil: raw.Foil,
                ItemId: raw.ItemId,
                IconArt: iconArt,
                Tags: tags,
                Source: normSource,
                SourceDetail: raw.SourceDetail,
                Rarity: InferLegacyRarity(raw),
                ItemLevel: raw.ItemLevel,
                Sockets: raw.Sockets,
                Foulborn: raw.Foulborn,
                Vestigial: raw.Vestigial,
                Fractured: raw.Fractured,
                Synthesised: raw.Synthesised,
                GemLevel: raw.GemLevel,
                GemQuality: raw.GemQuality,
                Stats: stats));
        }

        return new DropFeedQueryResult<PublicDropFeedEntry>(
            Version: version,
            Changed: true,
            Entries: filtered,
            TotalCount: visibleTotal,
            Leagues: [.. leagues.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)]);
    }

    static DateTimeOffset? ParsePeriodCutoff(string? period)
    {
        if (string.IsNullOrWhiteSpace(period)) return null;
        return period.Trim().ToLowerInvariant() switch
        {
            "24h" or "1d" => DateTimeOffset.UtcNow.AddHours(-24),
            "7d" or "7days" => DateTimeOffset.UtcNow.AddDays(-7),
            _ => null,
        };
    }

    static bool MatchesFilters(
        string entryCat,
        IReadOnlyList<string>? entryTags,
        string entryTier,
        string entrySource,
        string timestampUtc,
        string entryLeague,
        string itemName,
        string baseType,
        string character,
        string account,
        string areaName,
        string? sourceDetail,
        string filterCat,
        string filterLeague,
        string filterQuery,
        string filterSource,
        string filterTier,
        DateTimeOffset? cutoff)
    {
        if (filterCat.Length > 0 && !string.Equals(filterCat, "all", StringComparison.OrdinalIgnoreCase))
        {
            bool catMatch = string.Equals(entryCat, filterCat, StringComparison.OrdinalIgnoreCase);
            if (!catMatch && entryTags is not null)
            {
                for (int i = 0; i < entryTags.Count; i++)
                {
                    if (string.Equals(entryTags[i], filterCat, StringComparison.OrdinalIgnoreCase))
                    {
                        catMatch = true;
                        break;
                    }
                }
            }
            if (!catMatch) return false;
        }
        if (filterSource.Length > 0 && !string.Equals(filterSource, "all", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(entrySource, filterSource, StringComparison.OrdinalIgnoreCase))
            return false;
        if (filterTier.Length > 0 && !string.Equals(filterTier, "all", StringComparison.OrdinalIgnoreCase))
        {
            bool tierMatch = string.Equals(entryTier, filterTier, StringComparison.OrdinalIgnoreCase);
            if (!tierMatch && entryTags is not null)
            {
                for (int i = 0; i < entryTags.Count; i++)
                {
                    if (string.Equals(entryTags[i], filterTier, StringComparison.OrdinalIgnoreCase))
                    {
                        tierMatch = true;
                        break;
                    }
                }
            }
            if (!tierMatch) return false;
        }
        if (cutoff is DateTimeOffset minTime)
        {
            if (DateTimeOffset.TryParse(timestampUtc, out var parsed) && parsed < minTime)
                return false;
        }
        if (filterLeague.Length > 0 && !string.Equals(filterLeague, "all", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(entryLeague, filterLeague, StringComparison.OrdinalIgnoreCase))
            return false;
        if (filterQuery.Length > 0)
        {
            bool hit = itemName.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || baseType.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || character.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || areaName.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrEmpty(sourceDetail) && sourceDetail.Contains(filterQuery, StringComparison.OrdinalIgnoreCase))
                || (account.Length > 0 && account.Contains(filterQuery, StringComparison.OrdinalIgnoreCase));
            if (!hit) return false;
        }
        return true;
    }

    int GetStoredCount()
    {
        lock (_gate) return _entries.Count;
    }

    IReadOnlyList<string> GetKnownLeagues(bool includeShadowBanned)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        lock (_gate)
        {
            foreach (var e in _entries)
            {
                if (!includeShadowBanned && IsEntryShadowBanned(e)) continue;
                if (!string.IsNullOrWhiteSpace(e.League)) set.Add(e.League);
            }
        }
        return [.. set.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)];
    }

    public DropFeedStats GetStats(bool publicOnly = false)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int total = 0;
        lock (_gate)
        {
            foreach (var e in _entries)
            {
                if (IsExcludedEntry(e)) continue;
                if (publicOnly && IsEntryShadowBanned(e)) continue;
                total++;
                counts[e.Category] = counts.GetValueOrDefault(e.Category) + 1;
            }
        }
        return new DropFeedStats(total, Interlocked.Read(ref _version), counts);
    }

    public long Clear()
    {
        long nextVersion;
        lock (_gate)
        {
            _entries.Clear();
            nextVersion = Interlocked.Increment(ref _version);
            _dirty = true;
        }
        FlushIfDirty();
        return nextVersion;
    }

    void ScheduleFlush()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        try { _flushTimer.Change(TimeSpan.FromMilliseconds(1200), Timeout.InfiniteTimeSpan); }
        catch (ObjectDisposedException) { }
    }

    bool _damaged;
    int _retries;
    internal bool Unsaved => _dirty || _damaged;

    public void FlushIfDirty()
    {
        lock (_saveLock)
        {
            if (!_dirty || _damaged) return;
            List<DropFeedEntry> copy;
            long ver;
            lock (_gate)
            {
                if (!_dirty) return;
                copy = [.. _entries];
                ver = Interlocked.Read(ref _version);
                _dirty = false;
            }
            try
            {
                BalanceJsonFile.Write(_historyFilePath, new PersistedDropFeed(2, ver, copy), JsonOptions, _log);
                _retries = 0;
            }
            catch (Exception ex)
            {
                _dirty = true;
                if (++_retries <= 3) ScheduleFlush();
                _log($"[drop-feed] failed to persist {_historyFilePath}: {ex.Message}");
            }
        }
    }

    void LoadHistoryFromDisk()
    {
        try
        {
            string json = File.ReadAllText(_historyFilePath);
            if (string.IsNullOrWhiteSpace(json)) throw new JsonException();
            var persisted = JsonSerializer.Deserialize<PersistedDropFeed>(json, JsonOptions);
            if (persisted?.Entries is not { } loaded) throw new JsonException();

            int limit = _state.Current.EffectiveDropFeed.MaxHistoryEntries;
            lock (_gate)
            {
                _entries.Clear();
                for (int i = 0; i < loaded.Count && _entries.Count < limit; i++)
                {
                    var e = loaded[i];
                    if (e is null || string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.ItemName))
                        continue;
                    if (IsExcludedEntry(e))
                        continue;
                    _entries.AddLast(NormalizeStoredEntry(e));
                }
                if (persisted.Version > _version)
                    Interlocked.Exchange(ref _version, persisted.Version);
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _damaged = true;
            _log($"[drop-feed] failed to load {_historyFilePath}: {ex.Message}");
        }
    }

    static string ResolveAccount(Player player)
    {
        string? acc = player.Character?.Account?.Trim();
        if (!string.IsNullOrEmpty(acc)) return acc;
        return ResolveCharacter(player);
    }

    static string ResolveCharacter(Player player)
    {
        try
        {
            string name = Program.CharacterName(player);
            if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
        }
        catch { }
        string? fallback = player.Character?.Name?.Trim();
        return !string.IsNullOrEmpty(fallback) ? fallback : "Exile";
    }

    static string ResolveLeague(Player player)
    {
        string? lg = player.Character?.League?.Trim();
        return !string.IsNullOrEmpty(lg) ? lg : "Standard";
    }

    string ResolveAreaName(Player player)
    {
        try
        {
            string? mapName = Game.MapRunOf(player)?.Area.Name;
            if (!string.IsNullOrWhiteSpace(mapName) && mapName != "0")
                return mapName.Trim();
        }
        catch { }

        string? layoutId = player.Layout?.Id?.Trim();
        if (string.IsNullOrWhiteSpace(layoutId) || layoutId == "0")
            return "Wraeclast";

        var map = EnsureWorldAreaNames();
        return map.TryGetValue(layoutId, out var friendly) && !string.IsNullOrWhiteSpace(friendly)
            ? friendly
            : layoutId;
    }

    static int ResolveAreaLevel(Player player, Item? item)
    {
        try
        {
            int mapLvl = Game.MapRunOf(player)?.Area.Level ?? 0;
            if (mapLvl > 0) return mapLvl;
        }
        catch { }
        string? layoutId = player.Layout?.Id;
        if (!string.IsNullOrWhiteSpace(layoutId))
        {
            int lvl = ServerLevels.AreaLevel(layoutId);
            if (lvl > 0) return lvl;
        }
        return item?.ItemLevel ?? 0;
    }

    Dictionary<string, string> EnsureWorldAreaNames()
    {
        if (_worldAreaNames is { } cached) return cached;
        lock (_areaLock)
        {
            if (_worldAreaNames is not null) return _worldAreaNames;
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (ClientTables.Has("WorldAreas"))
                {
                    foreach (var row in ClientTables.Table("WorldAreas"))
                    {
                        string id = row.TextOrNull("Id") ?? "";
                        string name = row.TextOrNull("Name") ?? "";
                        if (id.Length > 0 && name.Length > 0 && name != "0")
                            map.TryAdd(id, name);
                    }
                }
            }
            catch { }
            _worldAreaNames = map;
            return map;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _state.DropFeedChanged -= SyncFromState;
        lock (_gate)
        {
            _dropsSub?.Dispose();
            _dropsSub = null;
            _chestDropsSub?.Dispose();
            _chestDropsSub = null;
            _rewardPoolSub?.Dispose();
            _rewardPoolSub = null;
            _groundClaimSub?.Dispose();
            _groundClaimSub = null;
        }
        try { _flushTimer.Dispose(); } catch { }
        FlushIfDirty();
    }
}
