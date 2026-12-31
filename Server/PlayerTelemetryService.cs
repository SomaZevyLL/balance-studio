using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace BalanceStudio;

public sealed class AccountTelemetryRecord
{
    public string Account { get; set; } = "";
    public string LastCharacter { get; set; } = "";
    public string LastLeague { get; set; } = "";
    public string LastSeenUtc { get; set; } = "";
    internal DateTimeOffset? SeenAt;

    public long TotalKills { get; set; }
    public long RareKills { get; set; }
    public long MapBossKills { get; set; }
    public long PinnacleKills { get; set; }
    public long UberKills { get; set; }
    public long LeagueBossKills { get; set; }
    public long Deaths { get; set; }

    public long MapsCompleted { get; set; }
    public int MaxMapTierCompleted { get; set; }
    public Dictionary<int, long> MapsCompletedByTier { get; set; } = [];

    public long CurrenciesUsed { get; set; }
    public long CorruptedItems { get; set; }
    public Dictionary<string, long> CurrenciesUsedById { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public long UniqueDrops { get; set; }
    public int MaxLevel { get; set; }
    public int MaxParagonLevel { get; set; }
    public int MaxDelveDepth { get; set; }
    public long PlaytimeSeconds { get; set; }

    public Dictionary<string, long> BossKillsByKey { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed record AccountTelemetrySnapshot(
    string Account,
    string LastCharacter,
    string LastLeague,
    string LastSeenUtc,
    long TotalKills,
    long RareKills,
    long MapBossKills,
    long PinnacleKills,
    long UberKills,
    long LeagueBossKills,
    long Deaths,
    long MapsCompleted,
    int MaxMapTierCompleted,
    IReadOnlyDictionary<int, long> MapsCompletedByTier,
    long CurrenciesUsed,
    long CorruptedItems,
    IReadOnlyDictionary<string, long> CurrenciesUsedById,
    long UniqueDrops,
    int MaxLevel,
    int MaxParagonLevel,
    int MaxDelveDepth,
    long PlaytimeSeconds,
    IReadOnlyDictionary<string, long> BossKillsByKey)
{
    // Challenges take a snapshot on every kill but never read the date. Format only when
    // requested by the API or serializer, preserving the original text of untouched records.
    internal DateTimeOffset? SeenAt { get; init; }
    private readonly string _lastSeenUtc = LastSeenUtc;
    public string LastSeenUtc
    {
        get => SeenAt?.ToString("O") ?? _lastSeenUtc;
        init => _lastSeenUtc = value;
    }
}

/// <summary>
/// Lightweight account telemetry service for Challenges (Step 1) and future Ladder (Step 2).
/// Tracks combat, maps, crafting, drops, levels, Paragon, Delve depth, and playtime without double-counting.
/// Persists atomically to data/mods/balance-studio-telemetry.json.
/// </summary>
public sealed partial class PlayerTelemetryService : IDisposable
{
    public static readonly string TelemetryFilePath = Path.Combine("data", "mods", "balance-studio-telemetry.json");

    static readonly string[] LeagueBossMarkers =
    [
        "Metadata/Monsters/League",
        "LeagueBreach", "LeagueLegion", "LeagueHarvest", "LeagueDelirium",
        "LeagueBlight", "LeagueExpedition", "LeagueAbyss", "LeagueBeyond",
        "LeagueHarbinger", "LeagueRitual", "LeagueUltimatum", "LeagueSettlers",
        "LeagueSanctum", "LeagueDeepwater", "LeagueIncursion", "LeagueBestiary",
        "LeagueSyndicate", "LeagueBetrayal", "LeagueHeist", "LeagueAffliction",
        "LeagueSynthesis", "LeagueDelve", "Azmeri/KingInTheMists",
    ];

    static readonly string[] PinnacleFallbackMarkers =
    [
        "MavenBrainBoss", "MavenBoss", "AtlasBosses/TheShaper", "AtlasBosses/TheElder",
        "AtlasExiles/Orion", "AtlasExiles/AtlasExile5", "AtlasBosses/CleansingBoss", "AtlasBosses/TangleBoss",
        "ConsumeBoss", "CleansingFireBoss", "Atziri/Atziri", "AtlasBosses/Incarnation",
    ];

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    sealed class SessionTrack
    {
        public string Account = "";
        public string Name = "";
        public DateTimeOffset SessionStartUtc;
        public DateTimeOffset LastFlushUtc;
        public long BaselinePlayedSeconds;
    }

    readonly CampaignProgressionEngine _campaignEngine;
    readonly Action<string> _log;
    readonly object _dataLock = new();
    readonly Dictionary<string, AccountTelemetryRecord> _records = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, SessionTrack> _activeSessions = new(StringComparer.OrdinalIgnoreCase);
    readonly object _bossLookupLock = new();
    readonly ConditionalWeakTable<Item, object> _countedUniqueDrops = new();
    static readonly object UniqueDropMarker = new();
    Dictionary<string, HashSet<string>>? _worldAreaBosses;
    Dictionary<string, string>? _worldAreaNames;
    Timer? _flushTimer;
    volatile bool _dirty;
    bool _telemetryLoadFailed;
    int _disposed;

    public event Action<Player, string>? TelemetryChanged;
    public event Action<Player, string, string, string>? BossKilled;

    public PlayerTelemetryService(CampaignProgressionEngine campaignEngine, Action<string> log, LootCatalogBridge? loot = null)
    {
        _campaignEngine = campaignEngine;
        _log = log;
        _pickupGuard = new HookGuard("stats.ConfirmPickup", log);
        _loot = loot;
        LoadFromDisk();
        LoadStats();
    }

    readonly List<IDisposable> _subs = [];

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var pickupGuard = new HookGuard("stats.GroundItemUse", _log);
        _subs.Add(GameEvents.GroundItemUse.Add(ownerId, (player, id, ground, _, _) =>
        {
            try { ObservePickup(player, id, ground); }
            catch (Exception ex) { pickupGuard.Report(ex); }
            return Task.FromResult(false);
        }));
        _subs.Add(GameEvents.InventoryChanged.Add(ownerId, (player, _) => ConfirmPickup(player)));
        _subs.Add(GameEvents.AreaTick.Add(ownerId, GameEvents.Always((player, _) => ConfirmPickup(player))));
        _subs.Add(GameEvents.Command(ownerId, "bs_stats", "/bs_stats [character] — your character statistics", async (player, args) =>
        {
            var who = Program.PlayerOf(player);
            var s = Snapshot(AccountOf(player), args.FirstOrDefault() ?? who.Character);
            await who.Tell(s is null
                ? InGameText.L("Нет данных.", "No statistics.")
                : InGameText.L(
                    $"{s.Name} · {s.Seconds / 3600}ч {s.Seconds / 60 % 60}м · Входы {s.Sessions} · Убийства {s.Kills} · Смерти {s.Deaths} · Серия {s.Streak}/{s.BestStreak} · Карты {s.Maps.Values.Sum()}",
                    $"{s.Name} · {s.Seconds / 3600}h {s.Seconds / 60 % 60}m · Sessions {s.Sessions} · Kills {s.Kills} · Deaths {s.Deaths} · Streak {s.Streak}/{s.BestStreak} · Maps {s.Maps.Values.Sum()}"));
        }));
        _subs.Add(GameEvents.Kill.Add(ownerId, new HookGuard("telemetry.Kill", _log).Wrap<KillContext>(OnKill)));
        _subs.Add(GameEvents.PlayerDeath.Add(ownerId, OnPlayerDeath));
        _subs.Add(GameEvents.LevelUp.Add(ownerId, OnLevelUp));
        _subs.Add(GameEvents.MapCompleted.Add(ownerId, OnMapCompleted));
        _subs.Add(GameEvents.CurrencyCrafted.Add(ownerId, OnCurrencyCrafted));
        _subs.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
        _subs.Add(GameEvents.PlayerEntered.Add(ownerId, OnPlayerEntered));
        _subs.Add(GameEvents.CharacterAtRest.Add(ownerId, OnCharacterAtRest));

        _flushTimer = new Timer(_ => FlushIfDirty(), null, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60));
    }

    public static string AccountOf(Player player) =>
        !string.IsNullOrWhiteSpace(player.Character?.Account)
            ? player.Character!.Account!.Trim()
            : Program.PlayerOf(player).Character;

    public AccountTelemetrySnapshot? GetSnapshot(string account)
    {
        if (string.IsNullOrWhiteSpace(account)) return null;
        string key = account.Trim();
        FlushAllActiveSessions(key);
        lock (_dataLock)
        {
            return _records.TryGetValue(key, out var rec) ? ToSnapshot(rec) : null;
        }
    }

    public IReadOnlyList<AccountTelemetrySnapshot> GetAllSnapshots()
    {
        FlushAllActiveSessions();
        lock (_dataLock)
        {
            return [.. _records.Values.Select(ToSnapshot).OrderBy(x => x.Account, StringComparer.OrdinalIgnoreCase)];
        }
    }

    public IReadOnlyList<string> ListAccounts()
    {
        lock (_dataLock)
            return [.. _records.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)];
    }

    AccountTelemetryRecord GetOrCreateLocked(string account, Player? player = null)
    {
        if (!_records.TryGetValue(account, out var rec))
        {
            rec = new AccountTelemetryRecord { Account = account };
            _records[account] = rec;
        }
        if (player is not null)
        {
            string ch = Program.PlayerOf(player).Character;
            if (!string.IsNullOrWhiteSpace(ch)) rec.LastCharacter = ch;
            string lg = player.Character?.League ?? "";
            if (!string.IsNullOrWhiteSpace(lg)) rec.LastLeague = lg;
            rec.SeenAt = DateTimeOffset.UtcNow;
        }
        return rec;
    }

    static AccountTelemetrySnapshot ToSnapshot(AccountTelemetryRecord r) => new(
        r.Account,
        r.LastCharacter,
        r.LastLeague,
        r.LastSeenUtc,
        r.TotalKills,
        r.RareKills,
        r.MapBossKills,
        r.PinnacleKills,
        r.UberKills,
        r.LeagueBossKills,
        r.Deaths,
        r.MapsCompleted,
        r.MaxMapTierCompleted,
        new Dictionary<int, long>(r.MapsCompletedByTier),
        r.CurrenciesUsed,
        r.CorruptedItems,
        new Dictionary<string, long>(r.CurrenciesUsedById, StringComparer.OrdinalIgnoreCase),
        r.UniqueDrops,
        r.MaxLevel,
        r.MaxParagonLevel,
        r.MaxDelveDepth,
        r.PlaytimeSeconds,
        new Dictionary<string, long>(r.BossKillsByKey, StringComparer.OrdinalIgnoreCase)) { SeenAt = r.SeenAt };

    // ---- Event Handlers -----------------------------------------------------------------------

    void OnKill(KillContext ctx)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var player = ctx.Player;
        if (!player.EarnsProgress) return;
        var m = ctx.Monster;
        if (!m.Hostile || m.NoRewards || m.AlliedMinion || m.AlliedFighter || m.IsAlliedCompanion)
            return;

        string account = AccountOf(player);
        string category = ClassifyKill(player, m, ctx.VarietyId);
        string varietyId = ctx.VarietyId ?? m.Variety?.Id ?? "";
        string monsterName = m.Variety?.Name ?? "";

        lock (_dataLock)
        {
            var rec = GetOrCreateLocked(account, player);
            rec.TotalKills++;
            StatsLocked(account, rec.LastCharacter).Kill(category == "normal" && m.Rarity == MonsterRarity.Magic ? "magic" : category);
            switch (category)
            {
                case "rare":
                    rec.RareKills++;
                    break;
                case "map_boss":
                    rec.MapBossKills++;
                    break;
                case "pinnacle":
                    rec.PinnacleKills++;
                    break;
                case "uber":
                    rec.UberKills++;
                    rec.PinnacleKills++;
                    break;
                case "league_boss":
                    rec.LeagueBossKills++;
                    break;
            }

            if (m.Rarity == MonsterRarity.Unique)
            {
                string bossKey = $"{varietyId}|{monsterName}".Trim('|');
                if (bossKey.Length > 0)
                    rec.BossKillsByKey[bossKey] = rec.BossKillsByKey.GetValueOrDefault(bossKey) + 1;
            }
            _dirty = true;
        }

        if (m.Rarity == MonsterRarity.Unique)
            BossKilled?.Invoke(player, account, varietyId, monsterName);
        TelemetryChanged?.Invoke(player, account);
    }

    Task OnPlayerDeath(PlayerDiedContext ctx)
    {
        if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
        if (!ctx.Player.EarnsProgress) return Task.CompletedTask;

        string account = AccountOf(ctx.Player);
        string deathArea = ResolveDeathAreaName(ctx.Player);
        string deathKind = NormalizeDeathKindKey(ctx.DeathKind.ToString());
        lock (_dataLock)
        {
            var rec = GetOrCreateLocked(account, ctx.Player);
            rec.Deaths++;
            StatsLocked(account, rec.LastCharacter).Die(deathArea, deathKind);
            _dirty = true;
        }
        TelemetryChanged?.Invoke(ctx.Player, account);
        return Task.CompletedTask;
    }

    Task OnLevelUp(Player player, int prevLevel, int newLevel)
    {
        if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
        if (!player.EarnsProgress) return Task.CompletedTask;

        string account = AccountOf(player);
        lock (_dataLock)
        {
            var rec = GetOrCreateLocked(account, player);
            if (newLevel > rec.MaxLevel)
            {
                rec.MaxLevel = newLevel;
                _dirty = true;
            }
        }
        TelemetryChanged?.Invoke(player, account);
        return Task.CompletedTask;
    }

    Task OnMapCompleted(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
        if (!player.EarnsProgress) return Task.CompletedTask;

        var mapRun = Game.MapRunOf(player);
        int tier = 0;
        if (mapRun is not null)
        {
            tier = mapRun.Area.Tier > 0
                ? mapRun.Area.Tier
                : (mapRun.Area.Level >= 68 ? Math.Clamp(mapRun.Area.Level - 67, 1, 17) : 1);
        }
        else
        {
            int areaLvl = ServerLevels.AreaLevel(player.Layout?.Id ?? "");
            tier = areaLvl >= 68 ? Math.Clamp(areaLvl - 67, 1, 17) : 1;
        }

        string account = AccountOf(player);
        string areaLabel = mapRun?.Area.Name is { Length: > 0 } an && IsValidAreaKey(an)
            ? an
            : ResolveDeathAreaName(player);
        lock (_dataLock)
        {
            var rec = GetOrCreateLocked(account, player);
            rec.MapsCompleted++;
            var charStats = StatsLocked(account, rec.LastCharacter);
            StudioCharacterStats.Add(charStats.Maps, IsValidAreaKey(areaLabel) ? areaLabel : "—");
            if (tier > charStats.MaxMapTier)
                charStats.MaxMapTier = tier;
            if (tier > rec.MaxMapTierCompleted)
                rec.MaxMapTierCompleted = tier;
            if (tier > 0)
                rec.MapsCompletedByTier[tier] = rec.MapsCompletedByTier.GetValueOrDefault(tier) + 1;
            _dirty = true;
        }
        TelemetryChanged?.Invoke(player, account);
        return Task.CompletedTask;
    }

    void OnCurrencyCrafted(CurrencyCraftedContext ctx)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        if (ctx.Preview) return; // Mandatory: Hinekora's Lock preview must have zero side effects
        if (!ctx.Player.EarnsProgress) return;

        string account = AccountOf(ctx.Player);
        var baseType = Program.Items?.ByHash(ctx.CurrencyTypeHash);
        string currId = baseType?.Id ?? "";
        string currName = baseType?.Name ?? "";
        bool becameCorrupted = !ctx.Before.Corrupted && ctx.Result.Corrupted;
        bool isVaalOrb = currId.Equals("Metadata/Items/Currency/CurrencyCorrupt", StringComparison.OrdinalIgnoreCase)
            || currName.Equals("Vaal Orb", StringComparison.OrdinalIgnoreCase);

        lock (_dataLock)
        {
            var rec = GetOrCreateLocked(account, ctx.Player);
            rec.CurrenciesUsed++;
            StudioCharacterStats.Add(StatsLocked(account, rec.LastCharacter).Crafts, currName.Length > 0 ? currName : ctx.CurrencyTypeHash.ToString());
            if (becameCorrupted || isVaalOrb)
                rec.CorruptedItems++;
            if (!string.IsNullOrEmpty(currId))
                rec.CurrenciesUsedById[currId] = rec.CurrenciesUsedById.GetValueOrDefault(currId) + 1;
            _dirty = true;
        }
        TelemetryChanged?.Invoke(ctx.Player, account);
    }

    internal bool TryMarkUniqueDropCounted(Item item)
    {
        if (_countedUniqueDrops.TryGetValue(item, out _)) return false;
        _countedUniqueDrops.AddOrUpdate(item, UniqueDropMarker);
        return true;
    }

    Item OnGroundItemPreparing(Player player, Item item)
    {
        if (Volatile.Read(ref _disposed) != 0) return item;
        if (DropFeedService.IsSuppressed || !player.EarnsProgress) return item;
        if (item.Rarity != ItemRarity.Unique) return item;
        if (!TryMarkUniqueDropCounted(item)) return item;
        string name = Game.Uniques?.DefinitionOf(item)?.Name ?? "";

        string account = AccountOf(player);
        lock (_dataLock)
        {
            var rec = GetOrCreateLocked(account, player);
            rec.UniqueDrops++;
            StatsLocked(account, rec.LastCharacter).Drop(name, name.Length > 0 ? _loot?.StockUniqueWeight(name) ?? 0 : 0);
            _dirty = true;
        }
        TelemetryChanged?.Invoke(player, account);
        return item;
    }

    Task OnPlayerEntered(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
        if (!player.EarnsProgress) return Task.CompletedTask;

        string account = AccountOf(player);
        string charName = Program.PlayerOf(player).Character;
        Session(account, charName, DateTimeOffset.UtcNow, true);

        string areaId = player.Layout?.Id ?? "";
        bool inDelve = areaId.Contains("Delve", StringComparison.OrdinalIgnoreCase);
        SyncPlayerSnapshotMetrics(player, account, readDelve: inDelve);
        TelemetryChanged?.Invoke(player, account);
        return Task.CompletedTask;
    }

    Task OnCharacterAtRest(Player player)
    {
        if (Volatile.Read(ref _disposed) != 0) return Task.CompletedTask;
        if (!player.EarnsProgress) return Task.CompletedTask;

        string account = AccountOf(player);
        string charName = Program.PlayerOf(player).Character;
        _pending.Remove(player);
        Session(account, charName, DateTimeOffset.UtcNow, false);

        SyncPlayerSnapshotMetrics(player, account, readDelve: true);
        TelemetryChanged?.Invoke(player, account);
        FlushIfDirty();
        return Task.CompletedTask;
    }

    void SyncPlayerSnapshotMetrics(Player player, string account, bool readDelve)
    {
        int level = 0;
        int paragonDisplay = 0;
        int delveDepth = 0;
        try
        {
            level = Program.PlayerOf(player).Level;
            var pg = _campaignEngine.LoadParagon(player);
            if (pg.Level > 0)
                paragonDisplay = 100 + pg.Level;
        }
        catch { }

        if (readDelve)
            delveDepth = TryReadDelveDepth(player);

        lock (_dataLock)
        {
            var rec = GetOrCreateLocked(account, player);
            if (level > rec.MaxLevel) { rec.MaxLevel = level; _dirty = true; }
            if (paragonDisplay > rec.MaxParagonLevel) { rec.MaxParagonLevel = paragonDisplay; _dirty = true; }
            if (delveDepth > rec.MaxDelveDepth) { rec.MaxDelveDepth = delveDepth; _dirty = true; }
            if (delveDepth > 0 && !string.IsNullOrWhiteSpace(rec.LastCharacter))
            {
                var charStats = StatsLocked(account, rec.LastCharacter);
                if (delveDepth > charStats.MaxDelveDepth) charStats.MaxDelveDepth = delveDepth;
            }
        }
    }

    static int TryReadDelveDepth(Player player)
    {
        try
        {
            string? raw = Program.WorldOf(Program.PlayerOf(player)).AccountData.Get("delve.mine.v1");
            if (string.IsNullOrWhiteSpace(raw)) return 0;
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            int maxDepth = 0;

            if (root.TryGetProperty("NikoDepth", out var nd) && nd.TryGetInt32(out int nikoD))
                maxDepth = Math.Max(maxDepth, nikoD);
            if (root.TryGetProperty("Current", out var cur) && cur.ValueKind == JsonValueKind.Object)
            {
                if (cur.TryGetProperty("Y", out var cy) && cy.TryGetInt32(out int y))
                    maxDepth = Math.Max(maxDepth, y + 1);
            }
            if (root.TryGetProperty("Opened", out var opened) && opened.ValueKind == JsonValueKind.Array)
            {
                foreach (var pt in opened.EnumerateArray())
                {
                    if (pt.ValueKind == JsonValueKind.Object && pt.TryGetProperty("Y", out var py) && py.TryGetInt32(out int y))
                        maxDepth = Math.Max(maxDepth, y + 1);
                }
            }
            return maxDepth;
        }
        catch
        {
            return 0;
        }
    }

    // ---- Monster Classification (mirrors MonsterDifficultyEngine) -----------------------------

    string ClassifyKill(Player player, SpawnedMonster m, string? varietyId)
    {
        string vid = !string.IsNullOrEmpty(varietyId) ? varietyId : (m.Variety?.Id ?? "");

        bool isPinnacle = BossMods.Has(m.Variety, BossMods.PinnacleAtlasBoss)
            || MatchesAny(vid, PinnacleFallbackMarkers);
        if (isPinnacle)
        {
            bool isUber = IsUberAreaOrMap(player, player.Layout?.Id ?? "")
                || m.Level >= 85
                || vid.Contains("Uber", StringComparison.OrdinalIgnoreCase);
            return isUber ? "uber" : "pinnacle";
        }

        if (m.Rarity == MonsterRarity.Unique && MatchesAny(vid, LeagueBossMarkers))
            return "league_boss";

        if (m.Rarity == MonsterRarity.Unique)
        {
            string areaId = player.Layout?.Id ?? "";
            var areaBosses = GetAreaBossVarieties(areaId);
            bool isAreaBoss = m.BossBarShown
                || (areaBosses is not null && areaBosses.Contains(vid))
                || BossMods.IsActBoss(m.Variety)
                || BossMods.IsQuestBoss(m.Variety);
            if (isAreaBoss || AtlasKeystoneMechanics.IsMapBoss(player, m))
                return "map_boss";
            return "unique";
        }

        return m.Rarity == MonsterRarity.Rare ? "rare" : "normal";
    }

    static bool MatchesAny(string text, string[] markers)
    {
        if (string.IsNullOrEmpty(text)) return false;
        for (int i = 0; i < markers.Length; i++)
            if (text.Contains(markers[i], StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    static bool IsUberAreaOrMap(Player player, string areaId)
    {
        if (areaId is "MapAtziri2" or "MapWorldsElderArenaUber")
            return true;
        var mapRun = Game.MapRunOf(player);
        if (mapRun is not null && mapRun.Area.Level >= 85)
            return true;
        if (player.Instance?.KeptAreaStats is { Count: > 0 } kept)
        {
            foreach (var (statId, val) in kept)
            {
                if (val <= 0) continue;
                string name = Program.Stats.Name(statId);
                if (name.Contains("uber_boss", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("map_uber_", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    string ResolveDeathAreaName(Player player)
    {
        string? mapName = Game.MapRunOf(player)?.Area.Name;
        if (IsValidAreaKey(mapName)) return mapName!.Trim();
        string? layoutId = player.Layout?.Id;
        return IsValidAreaKey(layoutId) ? ResolveWorldAreaName(layoutId!.Trim()) : "";
    }

    internal string ResolveWorldAreaName(string areaIdOrName)
    {
        if (!IsValidAreaKey(areaIdOrName)) return "";
        string key = areaIdOrName.Trim();
        var map = EnsureWorldAreaNames();
        return map.TryGetValue(key, out var friendly) && IsValidAreaKey(friendly) ? friendly : key;
    }

    Dictionary<string, string> EnsureWorldAreaNames()
    {
        if (_worldAreaNames is { } cached) return cached;
        lock (_bossLookupLock)
        {
            if (_worldAreaNames is not null) return _worldAreaNames;
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (ClientTables.Has("WorldAreas"))
                {
                    foreach (var row in ClientTables.Table("WorldAreas"))
                    {
                        string id = row.TextOrNull("Id") ?? "";
                        string name = row.TextOrNull("Name") ?? "";
                        if (id.Length > 0 && IsValidAreaKey(name))
                            result.TryAdd(id, name);
                    }
                }
            }
            catch { }
            _worldAreaNames = result;
            return result;
        }
    }

    HashSet<string>? GetAreaBossVarieties(string areaId)
    {
        if (string.IsNullOrEmpty(areaId)) return null;
        var map = EnsureWorldAreaBosses();
        return map.TryGetValue(areaId, out var set) ? set : null;
    }

    Dictionary<string, HashSet<string>> EnsureWorldAreaBosses()
    {
        if (_worldAreaBosses is { } cached) return cached;
        lock (_bossLookupLock)
        {
            if (_worldAreaBosses is not null) return _worldAreaBosses;
            var result = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (ClientTables.Has("WorldAreas") && ClientTables.Has("MonsterVarieties"))
                {
                    var varieties = ClientTables.Table("MonsterVarieties");
                    int vCount = varieties.Count;
                    var vIds = new string[vCount];
                    for (int i = 0; i < vCount; i++)
                        vIds[i] = varieties[i].TextOrNull("Id") ?? "";

                    foreach (var row in ClientTables.Table("WorldAreas"))
                    {
                        string areaId = row.TextOrNull("Id") ?? "";
                        if (areaId.Length == 0) continue;
                        var bossKeys = row.Ints("Bosses_MonsterVarietiesKeys");
                        if (bossKeys.Length == 0) continue;
                        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (int k in bossKeys)
                            if ((uint)k < (uint)vCount && vIds[k].Length > 0)
                                set.Add(vIds[k]);
                        if (set.Count > 0)
                            result[areaId] = set;
                    }
                }
            }
            catch { }
            _worldAreaBosses = result;
            return result;
        }
    }

    // ---- Playtime Flush & Persistence ---------------------------------------------------------

    void FlushAllActiveSessions(string? account = null)
    {
        lock (_dataLock)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var session in _activeSessions.Values)
                if (account is null || session.Account.Equals(account, StringComparison.OrdinalIgnoreCase))
                    AdvanceLocked(session, now);
        }
    }

    public void FlushIfDirty()
    {
        lock (_saveLock)
        {
            FlushAllActiveSessions();
            if (_dirty && !_telemetryLoadFailed) SaveToDisk();
            SaveStats();
        }
    }

    void LoadFromDisk()
    {
        if (!File.Exists(TelemetryFilePath)) return;
        try
        {
            var loaded = JsonSerializer.Deserialize<Dictionary<string, AccountTelemetryRecord>>(
                File.ReadAllText(TelemetryFilePath), JsonOptions);
            if (loaded is null) throw new InvalidDataException("Missing telemetry");
            lock (_dataLock)
            {
                foreach (var (k, v) in loaded)
                {
                    if (string.IsNullOrWhiteSpace(k) || v is null) throw new InvalidDataException("Invalid telemetry");
                    v.Account = string.IsNullOrWhiteSpace(v.Account) ? k.Trim() : v.Account.Trim();
                    v.MapsCompletedByTier ??= [];
                    v.CurrenciesUsedById ??= new(StringComparer.OrdinalIgnoreCase);
                    v.BossKillsByKey ??= new(StringComparer.OrdinalIgnoreCase);
                    _records[v.Account] = v;
                }
            }
        }
        catch (Exception ex)
        {
            _records.Clear();
            _telemetryLoadFailed = true;
            _log($"[telemetry] failed to load {TelemetryFilePath}: {ex.Message}");
        }
    }

    void SaveToDisk()
    {
        try
        {
            Dictionary<string, AccountTelemetrySnapshot> snapshot;
            lock (_dataLock)
            {
                snapshot = _records.ToDictionary(pair => pair.Key, pair => ToSnapshot(pair.Value));
                _dirty = false;
            }
            string json = JsonSerializer.Serialize(snapshot, JsonOptions);
            var dir = Path.GetDirectoryName(TelemetryFilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = TelemetryFilePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, TelemetryFilePath, overwrite: true);
        }
        catch (Exception ex)
        {
            _dirty = true;
            _log($"[telemetry] failed to save {TelemetryFilePath}: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        foreach (var sub in _subs) { try { sub.Dispose(); } catch { } }
        _subs.Clear();
        try { _flushTimer?.Dispose(); } catch { }
        _flushTimer = null;
        lock (_dataLock)
            foreach (var session in _activeSessions.Values.ToArray())
                Session(session.Account, session.Name, DateTimeOffset.UtcNow, false);
        FlushIfDirty();
    }
}
