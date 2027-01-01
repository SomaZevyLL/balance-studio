using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

/// <summary>
/// Server-side loot anti-clutter engine:
/// 1) Merges small currency and scrolls via a deterministic per-area/per-owner/per-item accumulator (unpaid remainder ends with the area),
///    skipping items actually increased by Full Stack Drops and never touching high-value currency.
/// 2) Optionally removes ground drops hidden by the built-in server policy before a WorldItem spawns,
///    protected by strict safety guards.
/// Removal and the diagnostic dry run are mutually exclusive. All features default to off.
/// </summary>
public sealed class LootAntiClutterEngine : IDisposable
{
    sealed record MergeDecision(Item Result, bool Suppress);
    sealed class Preparation
    {
        public volatile MergeDecision? Decision;
    }

    // Verified against BaseItemTypes in client.db.
    internal static readonly FrozenSet<string> ScrollIds = new[]
    {
        "Metadata/Items/Currency/CurrencyIdentification", // Scroll of Wisdom
        "Metadata/Items/Currency/CurrencyPortal",         // Portal Scroll
    }.ToFrozenSet(StringComparer.Ordinal);

    // Common small orbs, quality currency, and low-value shards verified against BaseItemTypes in client.db.
    // Strictly excludes high-value currency (Chaos, Regal, Vaal, Blessed, Chisel, GCP, Unmaking, Ancient,
    // Exalted, Divine, Annul, Fracturing, Sacred, Hinekora's Lock, Mirror, Veiled Chaos/Exalted, etc.)
    // and high-value shards (Chaos, Regal, Exalted, Annulment, Ancient, Fracturing, Mirror).
    internal static readonly FrozenSet<string> BasicCurrencyIds = new[]
    {
        "Metadata/Items/Currency/CurrencyUpgradeToMagic",                // Orb of Transmutation
        "Metadata/Items/Currency/CurrencyAddModToMagic",                 // Orb of Augmentation
        "Metadata/Items/Currency/CurrencyRerollMagic",                   // Orb of Alteration
        "Metadata/Items/Currency/CurrencyArmourQuality",                 // Armourer's Scrap
        "Metadata/Items/Currency/CurrencyWeaponQuality",                 // Blacksmith's Whetstone
        "Metadata/Items/Currency/CurrencyFlaskQuality",                  // Glassblower's Bauble
        "Metadata/Items/Currency/CurrencyRerollSocketNumbers",           // Jeweller's Orb
        "Metadata/Items/Currency/CurrencyRerollSocketColours",           // Chromatic Orb
        "Metadata/Items/Currency/CurrencyUpgradeRandomly",               // Orb of Chance
        "Metadata/Items/Currency/CurrencyUpgradeToRareAndSetSockets",    // Orb of Binding
        "Metadata/Items/Currency/CurrencyStrongboxQuality",              // Engineer's Orb
        "Metadata/Items/Currency/CurrencyUpgradeToRare",                 // Orb of Alchemy
        "Metadata/Items/Currency/CurrencyRerollSocketLinks",             // Orb of Fusing
        "Metadata/Items/Currency/CurrencyConvertToNormal",               // Orb of Scouring
        "Metadata/Items/Currency/CurrencyPassiveRefund",                 // Orb of Regret
        "Metadata/Items/Currency/CurrencyUpgradeToMagicShard",           // Transmutation Shard
        "Metadata/Items/Currency/CurrencyRerollMagicShard",              // Alteration Shard
        "Metadata/Items/Currency/CurrencyUpgradeToRareShard",            // Alchemy Shard
        "Metadata/Items/Currency/CurrencyUpgradeToRareAndSetSocketsShard", // Binding Shard
        "Metadata/Items/Currency/CurrencyStrongboxQualityShard",         // Engineer's Shard
        "Metadata/Items/Currency/CurrencyRerollMapTypeShard",            // Horizon Shard
    }.ToFrozenSet(StringComparer.Ordinal);

    // High-value T0/chase currency unconditionally protected from deletion even at S6.
    internal static readonly FrozenSet<string> ProtectedCurrencyNames = new[]
    {
        "Mirror of Kalandra",
        "Hinekora's Lock",
        "Mirror Shard",
        "Fracturing Orb",
        "Divine Orb",
        "Sacred Orb",
        "Reflecting Mist",
        "Tainted Divine Teardrop",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    internal static readonly FrozenSet<string> ProtectedMapIds = new[]
    {
        "Metadata/Items/Maps/MapKeyReliquary",
        "Metadata/Items/Maps/MapKeyNightmareBoss",
        "Metadata/Items/Maps/MapKeyShaperGuardian",
        "Metadata/Items/Maps/MapKeyVaalTemple",
    }.ToFrozenSet(StringComparer.Ordinal);

    internal static readonly FrozenSet<string> ProtectedMapNames = new[]
    {
        "Valdo Map",
        "Nightmare Map",
        "Shaper Guardian Map",
        "Vaal Temple Map",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    internal sealed class AreaMergeState
    {
        readonly object _gate = new();
        readonly Dictionary<uint, long> _pending = new();

        /// <summary>
        /// Accumulates incoming units for an item base hash and emits a merged stack once the buffer reaches mergeFactor.
        /// Guarantees EV = 1.0 (zero units created or lost while buffered) and clamps each emitted stack to maxStack.
        /// </summary>
        internal (bool Suppress, ushort EmitStack) Apply(uint typeHash, ushort incoming, int mergeFactor, ushort maxStack)
        {
            int factor = Math.Clamp(mergeFactor, LootAntiClutterConfig.MinMergeFactor, LootAntiClutterConfig.MaxMergeFactor);
            int cap = Math.Max(1, (int)maxStack);
            int units = incoming == 0 ? 1 : incoming;

            lock (_gate)
            {
                _pending.TryGetValue(typeHash, out long buffered);
                // Pass through already-large stacks that fit in MaxStack when nothing is buffered.
                if (buffered == 0 && units >= factor && units <= cap)
                    return (false, (ushort)units);

                long total = buffered + units;
                if (total < factor)
                {
                    _pending[typeHash] = total;
                    return (true, 0);
                }

                long emit = Math.Min(total, cap);
                long remainder = total - emit;
                if (remainder > 0) _pending[typeHash] = remainder;
                else _pending.Remove(typeHash);
                return (false, (ushort)emit);
            }
        }

        internal long PendingOf(uint typeHash)
        {
            lock (_gate) return _pending.GetValueOrDefault(typeHash);
        }
    }

    sealed record CachedEvaluator(
        BalanceSnapshot Snapshot,
        bool External,
        object Data,
        int Strictness,
        bool UseBalance,
        LootFilterConfig? CustomFilter,
        LootFilterEngine Engine);

    readonly BalanceStudioState _state;
    readonly LootBalanceHooks _lootHooks;
    readonly LootCatalogBridge _lootCatalog;
    readonly GemCatalogBridge _gemCatalog;
    readonly CosmeticsDropsEngine _cosmeticsDrops;
    readonly Action<string> _log;
    readonly Func<LootFilterConfig?>? _filterConfigProvider;

    readonly List<IDisposable> _subscriptions = [];
    readonly ConditionalWeakTable<object, ConditionalWeakTable<object, AreaMergeState>> _areaStates = new();
    readonly ConditionalWeakTable<Item, Preparation> _prepared = new();
    // Sources may prepare an entire batch before calling Ground.Add. Remember the
    // latest disabled batch without allocating a receipt or retaining the items.
    const int PassWindow = GlobalLootMultipliers.MaxRandomBudget;
    readonly WeakReference<Item>[] _passes = MakePassWindow();
    int _passCursor, _passDirty;
    static WeakReference<Item>[] MakePassWindow()
    {
        var slots = new WeakReference<Item>[PassWindow];
        for (int i = 0; i < slots.Length; ++i) slots[i] = new(null!);
        return slots;
    }

    void AdoptPasses()
    {
        lock (_passes)
        {
            if (Interlocked.CompareExchange(ref _passDirty, 2, 1) != 1) return;
            foreach (var slot in _passes)
                if (slot.TryGetTarget(out var item) && !_prepared.TryGetValue(item, out _))
                    _prepared.TryAdd(item, new Preparation { Decision = new(item, false) });
            Interlocked.CompareExchange(ref _passDirty, 0, 2);
        }
    }
    readonly object _evalGate = new();
    CachedEvaluator? _cachedEvaluator;
    Dictionary<string, int>? _mapTierCache;
    ItemCatalog? _mapTierCatalog;
    readonly object _viewLock = new();
    Func<Player, int, int>? _groundViewDelegate, _prev;
    bool _registered;
    int _disposed;

    internal LootAntiClutterEngine(
        BalanceStudioState state,
        LootBalanceHooks lootHooks,
        LootCatalogBridge lootCatalog,
        GemCatalogBridge gemCatalog,
        CosmeticsDropsEngine cosmeticsDrops,
        Action<string> log,
        Func<LootFilterConfig?>? filterConfigProvider = null)
    {
        _state = state;
        _lootHooks = lootHooks;
        _lootCatalog = lootCatalog;
        _gemCatalog = gemCatalog;
        _cosmeticsDrops = cosmeticsDrops;
        _log = log;
        _filterConfigProvider = filterConfigProvider;
        _state.LootChanged += OnLootChanged;
    }

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _registered = true;
        _subscriptions.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
        _subscriptions.Add(GameEvents.GroundItemClaiming.Add(ownerId, OnGroundItemClaiming));
        SyncGroundViewHook();
    }

    void OnLootChanged()
    {
        if (Volatile.Read(ref _disposed) != 0 || !_registered) return;
        SyncGroundViewHook();
    }

    void ReleaseGroundView()
    {
        if (_groundViewDelegate is not null && ReferenceEquals(Game.GroundItemViewCellsHook, _groundViewDelegate))
            Game.GroundItemViewCellsHook = _prev;
        _groundViewDelegate = _prev = null;
    }

    public void SyncGroundViewHook()
    {
        lock (_viewLock)
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            if ((_state.Current.Loot.AntiClutter?.GroundItemViewCells ?? 0) <= 0)
            {
                ReleaseGroundView();
                return;
            }
            if (_groundViewDelegate is not null) return; // respect any later publisher
            _prev = Game.GroundItemViewCellsHook;
            var previous = _prev;
            _groundViewDelegate = (player, fallback) =>
            {
                int cur = _state.Current.Loot.AntiClutter?.GroundItemViewCells ?? 0;
                return cur > 0 && _disposed == 0 ? cur : previous?.Invoke(player, fallback) ?? fallback;
            };
            Game.GroundItemViewCellsHook = _groundViewDelegate;
        }
    }

    internal static bool IsEligibleForMerge(ItemCatalog.BaseType type, LootAntiClutterConfig cfg)
    {
        if (!cfg.MergeSmallCurrency || type.MaxStack <= 1 || type.Quest is not null) return false;
        if (FullStackDropsEngine.IsGold(type) || FullStackDropsEngine.IsExcludedBase(type)) return false;

        string id = type.Id ?? "";
        if (cfg.MergeScrolls && ScrollIds.Contains(id)) return true;
        if (cfg.MergeBasicCurrency && BasicCurrencyIds.Contains(id)) return true;
        return false;
    }

    /// <summary>
    /// Hard safety guards that unconditionally prevent deletion even at strictness S6.
    /// Note: uniques disabled via loot weights are already converted to Rare before GroundItemClaiming runs.
    /// </summary>
    internal static bool IsProtectedFromDeletion(
        Item item,
        ItemCatalog.BaseType type,
        bool playerDropped,
        ItemCatalog? catalog = null)
    {
        if (playerDropped) return true;
        if (type.Quest is not null || type.QuestContract is not null) return true;
        if (FullStackDropsEngine.IsGold(type)) return true;

        string cls = type.Class ?? "";
        string id = type.Id ?? "";
        string name = type.Name ?? "";

        if (cls.Equals("BrequelFruit", StringComparison.OrdinalIgnoreCase)
            || id.Equals(DeepwaterSulphurEngine.SulphurBaseId, StringComparison.OrdinalIgnoreCase)) return true;
        if (ProtectedCurrencyNames.Contains(name)) return true;
        if (ProtectedMapIds.Contains(id) || ProtectedMapNames.Contains(name)) return true;

        if (cls.Equals("QuestItem", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("LabyrinthItem", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("LabyrinthMapItem", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("LabyrinthTrinket", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("VaultKey", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("HeistObjective", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("CursedDucat", StringComparison.OrdinalIgnoreCase)
            || cls.Equals("CocoonedItem", StringComparison.OrdinalIgnoreCase)
            || id.Contains("/QuestItems/", StringComparison.OrdinalIgnoreCase)
            || id.Contains("/Labyrinth/", StringComparison.OrdinalIgnoreCase)
            || id.Contains("ReliquaryKey", StringComparison.OrdinalIgnoreCase)
            || id.Contains("VaultKey", StringComparison.OrdinalIgnoreCase)
            || id.Contains("OfferingToTheGoddess", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (cls.Equals("HeistContract", StringComparison.OrdinalIgnoreCase)
            && id.Contains("Quest", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (item.Rarity == ItemRarity.Unique || ItemDropPipeline.Guaranteed(item)) return true;
        if (type.Id == AbyssJewels.StygianVise || id.EndsWith("/BeltAbyss", StringComparison.Ordinal)
            || ItemCatalog.ResonatorSockets(type) > 0) return true;
        for (int i = 0; i < item.Sockets.Count; ++i)
            if (item.Sockets[i].Colour is SocketColour.Abyss or SocketColour.Delve || item.Sockets[i].Gem is not null) return true;
        if (item.Mirrored || item.FracturedCount > 0 || item.Synthesised) return true;
        if (item.MemoryStrands > 0 || item.Foulborn) return true;

        if (item.Links is { Count: > 0 } links)
        {
            for (int i = 0; i < links.Count; i++)
                if (links[i] >= 6) return true;
        }

        if (cls is "Active Skill Gem" or "Support Skill Gem"
            || id.Contains("/Gems/", StringComparison.OrdinalIgnoreCase))
        {
            if (item.Quality > 0
                || item.GemExperience > 0
                || item.GemVariant > 0
                || item.Corrupted
                || name.StartsWith("Awakened ", StringComparison.OrdinalIgnoreCase)
                || GemSources.IsRareDropOnlyGem(type)
                || (catalog is not null && catalog.GemLevel(item) >= 18))
            {
                return true;
            }
        }

        return false;
    }

    static string BuildLargestSocketGroup(Item item, out int maxLinks)
    {
        maxLinks = 0;
        if (item.Sockets.Count == 0) return "";
        static char Code(SocketColour c) => c switch
        {
            SocketColour.Red => 'R',
            SocketColour.Green => 'G',
            SocketColour.Blue => 'B',
            SocketColour.White => 'W',
            SocketColour.Abyss => 'A',
            SocketColour.Delve => 'D',
            _ => 'W',
        };
        if (item.Links is not { Count: > 0 } links)
        {
            maxLinks = 1;
            return Code(item.Sockets[0].Colour).ToString();
        }
        int bestStart = 0, bestLen = 0, offset = 0;
        for (int i = 0; i < links.Count; i++)
        {
            int len = links[i];
            if (len > bestLen) { bestLen = len; bestStart = offset; }
            offset += len;
        }
        maxLinks = bestLen;
        int take = Math.Min(bestLen, item.Sockets.Count - bestStart);
        if (take <= 0) return "";
        Span<char> buf = stackalloc char[take];
        for (int i = 0; i < take; i++)
            buf[i] = Code(item.Sockets[bestStart + i].Colour);
        return new string(buf);
    }

    static (bool Blighted, bool UberBlighted) ReadBlightFlags(Item item, ItemCatalog.BaseType type, ItemCatalog? catalog)
    {
        if (catalog is null || item.Mods.Count == 0 || type.Class is not ("Map" or "MapKey"))
            return (false, false);
        bool blighted = false, uber = false;
        for (int i = 0; i < item.Mods.Count; i++)
        {
            if (catalog.Mods.ByHash(item.Mods[i].Hash) is not { } mod) continue;
            for (int j = 0; j < mod.Stats.Count; j++)
            {
                uint sid = mod.Stats[j].Id;
                if (sid == Stat.IsUberBlightedMap) uber = true;
                else if (sid == Stat.IsBlightedMap) blighted = true;
            }
        }
        return (blighted, uber);
    }

    internal static FilterDrop BuildFilterDrop(
        Item item,
        ItemCatalog.BaseType type,
        int areaLevel,
        int mapTier = 0,
        ItemCatalog? catalog = null)
    {
        string className = type.ClassRow >= 0
            ? ClientTables.TableOrNull("ItemClasses")?.Row(type.ClassRow)?.Get("Name") as string
                ?? LootFilterCatalog.ResolveClassName(type.Class)
            : LootFilterCatalog.ResolveClassName(type.Class);

        string socketGroup = BuildLargestSocketGroup(item, out int maxLinks);
        bool isGem = type.Class is "Active Skill Gem" or "Support Skill Gem"
            || (type.Id?.Contains("/Gems/", StringComparison.OrdinalIgnoreCase) == true);
        int gemLevel = isGem && catalog is not null ? catalog.GemLevel(item) : 0;
        bool transfigured = isGem && item.GemVariant > 0 && catalog?.Gem(type) is { IsVaal: false };
        var (blighted, uberBlighted) = ReadBlightFlags(item, type, catalog);
        bool replica = type.Name.StartsWith("Replica ", StringComparison.OrdinalIgnoreCase);

        return new FilterDrop(
            type.Name,
            className,
            item.Rarity.ToString(),
            item.ItemLevel,
            areaLevel,
            type.DropLevel,
            item.Sockets.Count,
            maxLinks,
            item.Quality,
            item.Corrupted,
            item.FracturedCount > 0,
            item.Synthesised,
            Math.Max(1, (int)item.StackSize),
            mapTier,
            GemLevel: gemLevel,
            Mirrored: item.Mirrored,
            HasInfluence: item.Influences != ItemInfluence.None,
            MemoryStrands: item.MemoryStrands,
            Foulborn: item.Foulborn,
            Replica: replica,
            BlightedMap: blighted,
            UberBlightedMap: uberBlighted,
            TransfiguredGem: transfigured,
            SocketGroup: socketGroup,
            Width: Math.Max(1, (int)type.Width),
            Height: Math.Max(1, (int)type.Height));
    }

    internal static LootFilterEngine BuildFilterEngine(
        LootAntiClutterConfig cfg,
        IEnumerable<FilterRow> rows,
        LootFilterConfig? customFilter = null,
        IReadOnlySet<string>? validBaseTypes = null)
    {
        var filterCfg = (customFilter ?? new LootFilterConfig()) with
        {
            Strictness = Math.Clamp(cfg.FilterStrictness, LootAntiClutterConfig.MinStrictness, LootAntiClutterConfig.MaxStrictness),
            Balance = cfg.UseBalanceFilterWeights,
        };
        var prepared = LootFilterCatalog.Prepare(rows as List<FilterRow> ?? rows.ToList(), filterCfg);
        return new LootFilterEngine(filterCfg, prepared, patch: null, validBaseTypes: validBaseTypes);
    }

    internal static bool ShouldDeleteByFilter(
        LootFilterEngine engine,
        Item item,
        ItemCatalog.BaseType type,
        int areaLevel,
        bool playerDropped,
        LootAntiClutterConfig cfg,
        ItemCatalog? catalog = null,
        int mapTier = 0)
    {
        if (!cfg.DeleteFilterHidden) return false;
        if (areaLevel < cfg.DeleteMinAreaLevel) return false;
        if (IsProtectedFromDeletion(item, type, playerDropped, catalog)) return false;

        var drop = BuildFilterDrop(item, type, areaLevel, mapTier, catalog);
        return !engine.EvaluateShow(drop);
    }

    internal static int ResolveMapTierFromId(string? id)
    {
        if (string.IsNullOrEmpty(id)) return 0;
        const string prefix = "Metadata/Items/Maps/MapKeyTier";
        if (id.StartsWith(prefix, StringComparison.Ordinal)
            && int.TryParse(id.AsSpan(prefix.Length), out int tier)
            && tier is >= 1 and <= 16)
        {
            return tier;
        }
        return ProtectedMapIds.Contains(id) ? 16 : 0;
    }

    int LookupMapTier(ItemCatalog.BaseType type, ItemCatalog? catalog)
    {
        if (type.Class is not ("Map" or "MapKey")) return 0;
        int direct = ResolveMapTierFromId(type.Id);
        if (direct > 0) return direct;
        if (catalog is null) return 0;

        var cache = Volatile.Read(ref _mapTierCache);
        if (cache is null || !ReferenceEquals(_mapTierCatalog, catalog))
        {
            var next = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var m in catalog.MapStock)
                next[m.Type.Id] = m.Tier;
            _mapTierCatalog = catalog;
            Volatile.Write(ref _mapTierCache, next);
            cache = next;
        }
        return cache.GetValueOrDefault(type.Id);
    }

    static int AreaLevelOf(Player player) =>
        Game.MapRunOf(player) is { Area.Level: > 0 } run
            ? run.Area.Level
            : ServerLevels.AreaLevel(player.Layout.Id);

    LootFilterEngine GetEvaluator(BalanceSnapshot snap, LootAntiClutterConfig cfg)
    {
        bool external = AfflictionEngine.External;
        var data = DropDataProvider.Default.Current;
        var customFilter = _filterConfigProvider?.Invoke();
        int strictness = Math.Clamp(cfg.FilterStrictness, LootAntiClutterConfig.MinStrictness, LootAntiClutterConfig.MaxStrictness);
        bool useBalance = cfg.UseBalanceFilterWeights;

        var cached = Volatile.Read(ref _cachedEvaluator);
        if (cached is not null
            && ReferenceEquals(cached.Snapshot.Loot, snap.Loot)
            && ReferenceEquals(cached.Snapshot.Awakened, snap.Awakened)
            && ReferenceEquals(cached.Snapshot.Affliction, snap.Affliction)
            && ReferenceEquals(cached.Snapshot.LabEnchantOrb, snap.LabEnchantOrb)
            && ReferenceEquals(cached.Snapshot.Cosmetics.Drops, snap.Cosmetics.Drops)
            && cached.External == external
            && ReferenceEquals(cached.Data, data)
            && cached.Strictness == strictness
            && cached.UseBalance == useBalance
            && ReferenceEquals(cached.CustomFilter, customFilter))
        {
            return cached.Engine;
        }

        lock (_evalGate)
        {
            cached = _cachedEvaluator;
            if (cached is not null
                && ReferenceEquals(cached.Snapshot.Loot, snap.Loot)
                && ReferenceEquals(cached.Snapshot.Awakened, snap.Awakened)
                && ReferenceEquals(cached.Snapshot.Affliction, snap.Affliction)
                && ReferenceEquals(cached.Snapshot.LabEnchantOrb, snap.LabEnchantOrb)
                && ReferenceEquals(cached.Snapshot.Cosmetics.Drops, snap.Cosmetics.Drops)
                && cached.External == external
                && ReferenceEquals(cached.Data, data)
                && cached.Strictness == strictness
                && cached.UseBalance == useBalance
                && ReferenceEquals(cached.CustomFilter, customFilter))
            {
                return cached.Engine;
            }

            var rows = LootFilterCatalog.Build(snap, _lootCatalog, _gemCatalog, _cosmeticsDrops);
            var engine = BuildFilterEngine(cfg, rows, customFilter);
            _cachedEvaluator = new CachedEvaluator(snap, external, data, strictness, useBalance, customFilter, engine);
            return engine;
        }
    }

    internal Item OnGroundItemPreparing(Player player, Item item)
    {
        if (_disposed != 0) return item;
        if (_state.Current.Loot.AntiClutter is not { MergeSmallCurrency: true })
        {
            if (_prepared.TryGetValue(item, out var prior) && prior.Decision is { } done) return done.Result;
            _passes[Interlocked.Increment(ref _passCursor) & (PassWindow - 1)].SetTarget(item);
            Volatile.Write(ref _passDirty, 1);
            return item;
        }
        if (Volatile.Read(ref _passDirty) != 0) AdoptPasses();
        var entry = _prepared.GetValue(item, static _ => new());
        lock (entry)
        {
            if (entry.Decision is { } done) return done.Result;
            var decision = DecideMerge(player, item);
            if (!ReferenceEquals(decision.Result, item))
                _prepared.Add(decision.Result, new Preparation { Decision = decision });
            entry.Decision = decision;
            return decision.Result;
        }
    }

    MergeDecision DecideMerge(Player player, Item item)
    {
        var snap = _state.Current;
        var cfg = snap.Loot.AntiClutter;
        if (cfg is null || !cfg.MergeSmallCurrency) return new(item, false);

        var catalog = Game.ItemsFor(player);
        var type = catalog.ByHash(item.TypeHash);
        if (type is null) return new(item, false);

        int areaLevel = AreaLevelOf(player);
        if (areaLevel < cfg.MinAreaLevel) return new(item, false);
        if (!IsEligibleForMerge(type, cfg)) return new(item, false);
        if (_state.DropPipeline.Done(item, DropStage.IncreasedStack)) return new(item, false);
        if (_lootHooks.IsItemBlocked(snap.Loot, type.Id)) return new(item, false);

        // Do not buffer items that DeleteFilterHidden will immediately discard.
        if (cfg.DeleteFilterHidden && areaLevel >= cfg.DeleteMinAreaLevel)
        {
            try
            {
                var evaluator = GetEvaluator(snap, cfg);
                if (ShouldDeleteByFilter(evaluator, item, type, areaLevel, playerDropped: false, cfg, catalog, LookupMapTier(type, catalog)))
                    return new(item, false);
            }
            catch (Exception ex)
            {
                _log($"[anti-clutter] filter evaluation failed: {ex.Message}");
            }
        }

        var owners = _areaStates.GetValue((object?)player.Area ?? player, static _ => new());
        var buffer = owners.GetValue(player, static _ => new());
        ushort incoming = item.StackSize == 0 ? (ushort)1 : item.StackSize;
        var (suppress, emit) = buffer.Apply(item.TypeHash, incoming, cfg.MergeFactor, type.MaxStack);
        var result = suppress || emit == incoming ? item : _state.DropPipeline.Transfer(item, item with { StackSize = emit });
        return new(result, suppress);
    }

    internal bool OnGroundItemClaiming(Player player, WorldItemObject ground)
    {
        if (ground.PlayerDropped) return false;
        if (_prepared.TryGetValue(ground.Item, out var entry) && entry.Decision is { Suppress: true })
            return true;

        var snap = _state.Current;
        var cfg = snap.Loot.AntiClutter;
        if (cfg is null || cfg.IsEmpty) return false;
        if (!cfg.DeleteFilterHidden && !cfg.DryRun) return false;

        var catalog = Game.ItemsFor(player);
        var type = catalog.ByHash(ground.Item.TypeHash);
        if (type is null) return false;

        int areaLevel = AreaLevelOf(player);
        if (cfg.DryRun)
        {
            string action = "keep", rule = "", reason = "protected";
            try
            {
                if (areaLevel < cfg.DeleteMinAreaLevel) reason = "area";
                else if (!IsProtectedFromDeletion(ground.Item, type, ground.PlayerDropped, catalog))
                {
                    var decision = GetEvaluator(snap, cfg).Explain(BuildFilterDrop(ground.Item, type, areaLevel, LookupMapTier(type, catalog), catalog));
                    action = decision.Show ? "show" : "hide";
                    rule = decision.Rule;
                    reason = decision.Reason;
                }
            }
            catch (Exception ex)
            {
                reason = "error";
                _log($"[anti-clutter] dry run failed: {ex.Message}");
            }
            _state.RecordFilter(new(DateTime.UtcNow, type.Name, areaLevel, cfg.FilterStrictness, cfg.UseBalanceFilterWeights,
                action, rule, reason));
            return false;
        }
        if (areaLevel < cfg.DeleteMinAreaLevel) return false;
        if (IsProtectedFromDeletion(ground.Item, type, ground.PlayerDropped, catalog)) return false;

        try
        {
            var evaluator = GetEvaluator(snap, cfg);
            return ShouldDeleteByFilter(evaluator, ground.Item, type, areaLevel, ground.PlayerDropped, cfg, catalog, LookupMapTier(type, catalog));
        }
        catch (Exception ex)
        {
            _log($"[anti-clutter] filter delete check failed: {ex.Message}");
            return false;
        }
    }

    internal bool WillDeleteItem(Player player, BalanceSnapshot snap, Item item, ItemCatalog.BaseType type, int areaLevel, ItemCatalog catalog)
    {
        if (Volatile.Read(ref _disposed) != 0) return false;
        var cfg = snap.Loot.AntiClutter;
        if (cfg is null || !cfg.DeleteFilterHidden) return false;
        if (areaLevel < cfg.DeleteMinAreaLevel) return false;
        if (IsProtectedFromDeletion(item, type, playerDropped: false, catalog)) return false;

        try
        {
            var evaluator = GetEvaluator(snap, cfg);
            return ShouldDeleteByFilter(evaluator, item, type, areaLevel, playerDropped: false, cfg, catalog, LookupMapTier(type, catalog));
        }
        catch (Exception ex)
        {
            _log($"[anti-clutter] filter delete check failed: {ex.Message}");
            return false;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _state.LootChanged -= OnLootChanged;
        _registered = false;
        lock (_viewLock) ReleaseGroundView();
        foreach (var sub in _subscriptions)
        {
            try { sub.Dispose(); }
            catch { }
        }
        _subscriptions.Clear();
        lock (_evalGate) _cachedEvaluator = null;
    }
}
