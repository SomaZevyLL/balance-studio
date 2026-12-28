using System.Runtime.CompilerServices;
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
    bool ShadowBanned = false);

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
    string? IconArt = null);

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
/// deduplicates per Item instance, suppresses admin test spawns, maintains a versioned ring buffer with
/// atomic persistence, and announces matching drops in-game via S→C 0x0017 with native item links.
/// </summary>
public sealed class DropFeedService : IDisposable
{
    public static readonly string DropFeedFilePath = Path.Combine("data", "mods", "balance-studio-drop-feed.json");

    public static readonly string[] ValidCategories =
    [
        "unique",
        "boss_unique",
        "currency",
        "card",
        "scarab",
        "six_link",
        "awakened_foil",
    ];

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

    sealed class CompiledRuleSet
    {
        public readonly DropFeedConfig Config;
        public readonly bool Enabled;
        public readonly HashSet<string> CurrencyAllowlist;
        public readonly HashSet<string> CardAllowlist;
        public readonly HashSet<string> ScarabAllowlist;

        public CompiledRuleSet(DropFeedConfig config)
        {
            Config = config;
            Enabled = config.Enabled;
            CurrencyAllowlist = new HashSet<string>(config.IncludeCurrencyAllowlist ?? [], StringComparer.OrdinalIgnoreCase);
            CardAllowlist = new HashSet<string>(config.IncludeCardAllowlist ?? [], StringComparer.OrdinalIgnoreCase);
            ScarabAllowlist = new HashSet<string>(config.IncludeScarabAllowlist ?? [], StringComparer.OrdinalIgnoreCase);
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
        string? IconArt);

    readonly BalanceStudioState _state;
    readonly LootCatalogBridge _lootCatalog;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly GemCatalogBridge _gemCatalog;
    readonly ChatHubService? _chatHub;
    readonly Action<string> _log;
    readonly string _historyFilePath;

    readonly Lock _gate = new();
    readonly Lock _saveLock = new();
    readonly Lock _areaLock = new();
    readonly LinkedList<DropFeedEntry> _entries = new();
    readonly ConditionalWeakTable<Item, object> _seenItems = new();
    readonly Timer _flushTimer;

    volatile CompiledRuleSet _rules;
    Dictionary<string, string>? _worldAreaNames;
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
        string? historyFilePath = null)
    {
        _state = state;
        _lootCatalog = lootCatalog;
        _uniqueCatalog = uniqueCatalog;
        _gemCatalog = gemCatalog;
        _chatHub = chatHub;
        _log = log;
        _historyFilePath = string.IsNullOrWhiteSpace(historyFilePath) ? DropFeedFilePath : historyFilePath;
        _rules = new CompiledRuleSet(state.Current.EffectiveDropFeed);
        _flushTimer = new Timer(_ => FlushIfDirty(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        LoadHistoryFromDisk();
        _state.DropFeedChanged += SyncFromState;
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
        if (!TryClassifyItem(item, rules, out var match))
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

        bool hideUnidName = item.Rarity == ItemRarity.Unique && !item.Identified && !rules.Config.RevealUnidentifiedUniqueName;
        string displayName = hideUnidName ? match.BaseType : match.ItemName;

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
            Tier: match.Tier,
            StackSize: Math.Max(1, (int)item.StackSize),
            Links: match.Links,
            Identified: item.Identified,
            Corrupted: item.Corrupted,
            Foil: match.Foil,
            ItemId: match.ItemId,
            IconArt: match.IconArt,
            ShadowBanned: shadowBanned);

        lock (_gate)
        {
            _entries.AddFirst(entry);
            int limit = rules.Config.MaxHistoryEntries;
            while (_entries.Count > limit)
                _entries.RemoveLast();
            Interlocked.Increment(ref _version);
            _dirty = true;
        }
        ScheduleFlush();

        if (rules.Config.AnnounceInChat)
        {
            var (text, _, link) = BuildChatLine(character, areaName, item, match.UniqueName, rules.Config.RevealUnidentifiedUniqueName);
            IReadOnlyList<ChatLineItem>? links = link is not null ? [link] : null;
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
        try { wire = item.Wire(); }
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
        TryClassifyItem(item, _rules, out result);

    bool TryClassifyItem(Item item, CompiledRuleSet rules, out DropClassification result)
    {
        result = default;
        var cfg = rules.Config;
        var itemsCatalog = Program.Items;
        var bt = itemsCatalog?.ByHash(item.TypeHash);
        string itemId = bt?.Id ?? $"hash:{item.TypeHash}";
        string baseName = bt?.Name ?? item.CustomName ?? itemId;
        int maxLinks = MaxLinksOf(item);
        bool isFoil = item.RelicStyle is not null;

        // 1. Uniques (Foil / Boss-only / Tiered / 6-Link fallback)
        if (item.Rarity == ItemRarity.Unique)
        {
            var def = TryResolveUniqueDefinition(item);
            string uniqueName = def?.Name ?? item.CustomName ?? baseName;
            string lookupKey = def is not null ? UniqueCatalogBridge.MakeKey(def.Name, def.BaseTypeId) : "";
            var lootEntry = lookupKey.Length > 0 ? _lootCatalog.UniqueByKey(lookupKey) : null;
            bool isBossUnique = def?.EncounterOnly == true || lootEntry?.EncounterOnly == true;

            double stockWeight = def is not null ? _lootCatalog.StockUniqueWeight(def.Name) : 0;
            if (stockWeight <= 0 && lootEntry is not null)
                stockWeight = lootEntry.BaseWeight;

            int? tierIdx = LootCatalogBridge.TierIndex(stockWeight);
            string tierLabel = TierLabelForStockWeight(stockWeight)
                ?? (isBossUnique ? "Boss" : "");

            string? art = IconCatalog.NormalizeArt(IconCatalog.ForUnique(uniqueName, bt?.Id, baseName))
                ?? IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity));

            if (isFoil && cfg.IncludeAwakenedAndFoil)
            {
                result = new DropClassification("awakened_foil", uniqueName, baseName, tierLabel.Length > 0 ? tierLabel : "Foil", maxLinks, true, itemId, uniqueName, art);
                return true;
            }
            if (isBossUnique && cfg.IncludeBossUniques)
            {
                result = new DropClassification("boss_unique", uniqueName, baseName, tierLabel.Length > 0 ? tierLabel : "Boss", maxLinks, isFoil, itemId, uniqueName, art);
                return true;
            }
            if (cfg.IncludeUniques && tierIdx is int idx && idx <= cfg.MaxUniqueTier)
            {
                result = new DropClassification("unique", uniqueName, baseName, $"T{idx}", maxLinks, isFoil, itemId, uniqueName, art);
                return true;
            }
            if (cfg.IncludeSixLinks && maxLinks >= 6)
            {
                result = new DropClassification("six_link", uniqueName, baseName, "6L", maxLinks, isFoil, itemId, uniqueName, art);
                return true;
            }
            return false;
        }

        // 2. Awakened Gems & non-unique Foil items
        if (cfg.IncludeAwakenedAndFoil)
        {
            if (isFoil)
            {
                string? art = IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity))
                    ?? IconCatalog.NormalizeArt(IconCatalog.ByBaseId(bt?.Id));
                result = new DropClassification("awakened_foil", baseName, baseName, "Foil", maxLinks, true, itemId, null, art);
                return true;
            }
            if (bt is not null && IsAwakenedGem(bt))
            {
                string? art = IconCatalog.NormalizeArt(IconCatalog.ForGem(bt.Name, bt.Id))
                    ?? IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity));
                result = new DropClassification("awakened_foil", bt.Name, bt.Name, "Awakened", maxLinks, false, itemId, null, art);
                return true;
            }
        }

        // 3. Currency / Divination Card / Scarab Allowlists
        if (bt is not null)
        {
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
            {
                string? art = IconCatalog.NormalizeArt(IconCatalog.ByBaseId(bt.Id))
                    ?? IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity));
                result = new DropClassification("currency", bt.Name, bt.Name, "", maxLinks, false, bt.Id, null, art);
                return true;
            }
            if (isCard && rules.CardAllowlist.Count > 0
                && (rules.CardAllowlist.Contains(bt.Id) || rules.CardAllowlist.Contains(bt.Name)))
            {
                string? art = IconCatalog.NormalizeArt(IconCatalog.ByBaseId(bt.Id))
                    ?? IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity));
                result = new DropClassification("card", bt.Name, bt.Name, "", maxLinks, false, bt.Id, null, art);
                return true;
            }
            if (isScarab && rules.ScarabAllowlist.Count > 0
                && (rules.ScarabAllowlist.Contains(bt.Id) || rules.ScarabAllowlist.Contains(bt.Name)))
            {
                string? art = IconCatalog.NormalizeArt(IconCatalog.ByBaseId(bt.Id))
                    ?? IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity));
                result = new DropClassification("scarab", bt.Name, bt.Name, "", maxLinks, false, bt.Id, null, art);
                return true;
            }
        }

        // 4. Six-Links (non-unique)
        if (cfg.IncludeSixLinks && maxLinks >= 6)
        {
            string? art = IconCatalog.NormalizeArt(IconCatalog.ByBaseId(bt?.Id))
                ?? IconCatalog.NormalizeArt(IconCatalog.ByHash(item.VisualIdentity));
            string itemName = !string.IsNullOrWhiteSpace(item.CustomName) ? item.CustomName : baseName;
            result = new DropClassification("six_link", itemName, baseName, "6L", maxLinks, false, itemId, null, art);
            return true;
        }

        return false;
    }

    UniqueCatalog.Definition? TryResolveUniqueDefinition(Item item)
    {
        try
        {
            var fromGame = Game.Uniques?.DefinitionOf(item);
            if (fromGame is not null) return fromGame;
        }
        catch { }

        // Fallback when Game.Uniques has not been initialized (e.g. lightweight unit context).
        var bt = Program.Items?.ByHash(item.TypeHash);
        if (bt is null) return null;
        if (!string.IsNullOrWhiteSpace(item.CustomName))
        {
            var byName = _uniqueCatalog.All.FirstOrDefault(u =>
                string.Equals(u.Name, item.CustomName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(u.BaseTypeId, bt.Id, StringComparison.OrdinalIgnoreCase));
            if (byName is not null) return byName.StockDefinition;
        }
        return null;
    }

    bool IsAwakenedGem(ItemCatalog.BaseType bt)
    {
        if (Program.Items?.Gem(bt) is { IsAwakened: true })
            return true;
        for (int i = 0; i < _gemCatalog.Awakened.Count; i++)
        {
            var g = _gemCatalog.Awakened[i];
            if (string.Equals(g.BaseItemId, bt.Id, StringComparison.OrdinalIgnoreCase)
                || string.Equals(g.Name, bt.Name, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    bool CheckShadowBanned(string? account)
    {
        if (string.IsNullOrWhiteSpace(account)) return false;
        var predicate = IsAccountShadowBanned;
        if (predicate is null) return false;
        try { return predicate(account.Trim()); }
        catch { return true; }
    }

    bool IsEntryShadowBanned(DropFeedEntry entry) =>
        entry.ShadowBanned || CheckShadowBanned(entry.Account);

    public DropFeedQueryResult<DropFeedEntry> QueryAdmin(
        long? sinceVersion = null,
        string? category = null,
        string? league = null,
        string? query = null)
    {
        long version = Interlocked.Read(ref _version);
        if (sinceVersion is long sv && sv == version)
            return new DropFeedQueryResult<DropFeedEntry>(version, false, [], GetStoredCount(), GetKnownLeagues(includeShadowBanned: true));

        List<DropFeedEntry> snapshot;
        lock (_gate)
            snapshot = [.. _entries];

        var leagues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var filtered = new List<DropFeedEntry>(snapshot.Count);
        string cat = (category ?? "").Trim();
        string lg = (league ?? "").Trim();
        string q = (query ?? "").Trim();

        for (int i = 0; i < snapshot.Count; i++)
        {
            var raw = snapshot[i];
            bool sb = IsEntryShadowBanned(raw);
            var entry = sb == raw.ShadowBanned ? raw : raw with { ShadowBanned = sb };
            if (!string.IsNullOrWhiteSpace(entry.League))
                leagues.Add(entry.League);
            if (!MatchesFilters(entry.Category, entry.League, entry.ItemName, entry.BaseType, entry.Character, entry.Account, entry.AreaName, cat, lg, q))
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
        string? query = null)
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

        for (int i = 0; i < snapshot.Count; i++)
        {
            var raw = snapshot[i];
            if (IsEntryShadowBanned(raw))
                continue;
            visibleTotal++;
            if (!string.IsNullOrWhiteSpace(raw.League))
                leagues.Add(raw.League);

            bool hideUnid = !raw.Identified && (raw.Category is "unique" or "boss_unique") && !cfg.RevealUnidentifiedUniqueName;
            string itemName = hideUnid ? raw.BaseType : raw.ItemName;

            if (!MatchesFilters(raw.Category, raw.League, itemName, raw.BaseType, raw.Character, "", raw.AreaName, cat, lg, q))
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
                Tier: raw.Tier,
                StackSize: raw.StackSize,
                Links: raw.Links,
                Identified: raw.Identified,
                Corrupted: raw.Corrupted,
                Foil: raw.Foil,
                ItemId: raw.ItemId,
                IconArt: raw.IconArt));
        }

        return new DropFeedQueryResult<PublicDropFeedEntry>(
            Version: version,
            Changed: true,
            Entries: filtered,
            TotalCount: visibleTotal,
            Leagues: [.. leagues.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)]);
    }

    static bool MatchesFilters(
        string entryCat,
        string entryLeague,
        string itemName,
        string baseType,
        string character,
        string account,
        string areaName,
        string filterCat,
        string filterLeague,
        string filterQuery)
    {
        if (filterCat.Length > 0 && !string.Equals(filterCat, "all", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(entryCat, filterCat, StringComparison.OrdinalIgnoreCase))
            return false;
        if (filterLeague.Length > 0 && !string.Equals(filterLeague, "all", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(entryLeague, filterLeague, StringComparison.OrdinalIgnoreCase))
            return false;
        if (filterQuery.Length > 0)
        {
            bool hit = itemName.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || baseType.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || character.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
                || areaName.Contains(filterQuery, StringComparison.OrdinalIgnoreCase)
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
                BalanceJsonFile.Write(_historyFilePath, new PersistedDropFeed(1, ver, copy), JsonOptions, _log);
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
                    _entries.AddLast(e);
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

    static int ResolveAreaLevel(Player player, Item item)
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
        return item.ItemLevel;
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
            _groundClaimSub?.Dispose();
            _groundClaimSub = null;
        }
        try { _flushTimer.Dispose(); } catch { }
        FlushIfDirty();
    }
}
