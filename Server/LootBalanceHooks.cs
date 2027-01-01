using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed partial class LootBalanceHooks : IDisposable
{
    static readonly string[] LeagueVarietyMarkers =
    [
        "LeagueBreach", "LeagueLegion", "LeagueHarvest", "LeagueDelirium",
        "LeagueBlight", "LeagueExpedition", "LeagueAbyss", "LeagueBeyond",
        "LeagueHarbinger", "LeagueRitual", "LeagueUltimatum", "LeagueSettlers",
        "LeagueSanctum", "LeagueDeepwater", "LeagueIncursion", "LeagueBestiary",
        "LeagueSyndicate", "LeagueBetrayal", "LeagueHeist", "LeagueAffliction", "FaridunLeague",
    ];

    internal BossLootEngine BossLoot { get; }
    readonly BalanceStudioState _state;
    readonly LootCatalogBridge _catalog;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly Action<string> _log;
    readonly SystemSettingsCoordinator? _settingsCoordinator;
    readonly object _overlayLock = new();
    readonly List<IDisposable> _subs = [];
    IDisposable? _dropPoolOverlayHandle;
    Func<ItemDrops.TieredPick, double, double>? _tierPicksDelegate;
    bool _registered;
    int _disposed;
    string _ownerId = "";

    public LootBalanceHooks(
        BalanceStudioState state,
        LootCatalogBridge catalog,
        UniqueCatalogBridge uniqueCatalog,
        Action<string> log,
        SystemSettingsCoordinator? settingsCoordinator = null)
    {
        _state = state;
        BossLoot = new(state, log, this);
        _catalog = catalog;
        _uniqueCatalog = uniqueCatalog;
        _log = log;
        _settingsCoordinator = settingsCoordinator;
        _state.LootChanged += OnLootStateChanged;
    }

    internal bool IsRegistered => _registered;

    public void Register(string ownerId)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        _ownerId = ownerId;
        _registered = true;
        _subs.Add(GameEvents.Drops.Add(ownerId, OnDrops));
        RegisterLimits(ownerId);
        _subs.Add(GameEvents.ChestDrops.Add(ownerId, OnChestDrops));
        _subs.Add(GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing));
        _subs.Add(GameEvents.GroundItemClaiming.Add(ownerId, OnGroundItemClaiming));
        _subs.Add(GameHooks.AreaQuantityRarity.Add(ownerId, OnAreaQuantityRarity));
        SyncAllHooks();
    }

    void OnLootStateChanged()
    {
        if (Volatile.Read(ref _disposed) != 0 || !_registered) return;
        SyncAllHooks();
    }

    public void SyncAllHooks()
    {
        SyncSystemSettings();
        SyncTierPicksHook();
        SyncSourceOverlays();
    }

    public void SyncSystemSettings()
    {
        if (_settingsCoordinator is null || Volatile.Read(ref _disposed) != 0) return;
        var cat = _state.Current.Loot.Categories;
        var mults = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        if (Math.Abs(cat.Currency - 1.0) > 1e-6) mults["drop_multiplier_currency"] = cat.Currency;
        if (Math.Abs(cat.Gems - 1.0) > 1e-6) mults["drop_multiplier_gems"] = cat.Gems;
        if (Math.Abs(cat.Flasks - 1.0) > 1e-6) mults["drop_multiplier_flasks"] = cat.Flasks;
        if (Math.Abs(cat.Equipment - 1.0) > 1e-6) mults["drop_multiplier_equipment"] = cat.Equipment;
        if (mults.Count == 0)
            _settingsCoordinator.ClearLayer("loot");
        else
            _settingsCoordinator.SetLayer("loot", overrides: null, multipliers: mults);
    }

    public void SyncTierPicksHook()
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        var tp = _state.Current.Loot.TierPicks;
        if (tp is null || tp.IsDefault)
        {
            if (_tierPicksDelegate is not null && ReferenceEquals(ItemDrops.TierPicksHook, _tierPicksDelegate))
                ItemDrops.TierPicksHook = null;
            _tierPicksDelegate = null;
            return;
        }
        _tierPicksDelegate ??= ComputeTierPicks;
        ItemDrops.TierPicksHook = _tierPicksDelegate;
    }

    internal double ComputeTierPicks(ItemDrops.TieredPick pick, double rarityFactor)
    {
        var tp = _state.Current.Loot.TierPicks;
        return ComputeTierPicksFor(tp, pick, rarityFactor);
    }

    internal static double ComputeTierPicksFor(IirTierPicksConfig? tp, ItemDrops.TieredPick pick, double rarityFactor)
    {
        if (tp is null || tp.IsDefault || !double.IsFinite(rarityFactor)) return 1.0;
        double strength = pick switch
        {
            ItemDrops.TieredPick.Currency => tp.CurrencyStrength,
            ItemDrops.TieredPick.Card => tp.CardStrength,
            ItemDrops.TieredPick.Unique => tp.UniqueStrength,
            _ => 0.0,
        };
        if (strength <= 1e-6) return 1.0;
        double bonusIir = Math.Max(0.0, rarityFactor - 1.0);
        return Math.Clamp(1.0 + bonusIir * strength, 1.0, 100.0);
    }

    (int Iiq, int Iir) OnAreaQuantityRarity(Player player, (int Iiq, int Iir) area)
    {
        var g = _state.Current.Loot.Global;
        if (g.AreaIiqBonusPct == 0 && g.AreaIirBonusPct == 0) return area;
        return (area.Iiq + g.AreaIiqBonusPct, area.Iir + g.AreaIirBonusPct);
    }

    /// <summary>
    /// Registers DropPoolOverlays entries for source-separated unique weights (MonsterKill with rarity filter,
    /// Strongbox, Container/Gwennen) without touching UniqueCatalog.Definition.
    /// </summary>
    public void SyncSourceOverlays()
    {
        lock (_overlayLock)
        {
            _dropPoolOverlayHandle?.Dispose();
            _dropPoolOverlayHandle = null;

            if (string.IsNullOrEmpty(_ownerId)) return;
            var cfg = _state.Current.Loot;
            if (cfg is null || cfg.IsEmpty) return;

            var entries = BuildSourceWeights(cfg);
            if (entries.Count > 0)
            {
                try
                {
                    _dropPoolOverlayHandle = DropPoolOverlays.RegisterRange(_ownerId, entries);
                }
                catch (Exception ex)
                {
                    _log($"failed to register DropPoolOverlays for uniques: {ex.Message}");
                }
            }
        }
    }

    internal bool OwnsAffliction(DropPoolOverlays.RegisteredEntry row) =>
        row.Owner == _ownerId && row.Entry.Category == DropPoolCategory.General
        && (row.Entry.ItemId == AfflictionEngine.TwwtName || AfflictionEngine.CharmBases.Contains(row.Entry.ItemId));

    internal bool OwnsSourceWeights(DropPoolOverlays.RegisteredEntry row) =>
        row.Owner == _ownerId && row.Entry.Category == DropPoolCategory.Unique;

    internal List<DropPoolEntry> BuildSourceWeights(LootBalanceConfig cfg)
    {
        var entries = new List<DropPoolEntry>();

        foreach (var (key, u) in cfg.UniqueWeights)
        {
            if (u.GlobalFactor == 0 || _uniqueCatalog.ByKey(key) is not { } desc || desc.StockDefinition.EncounterOnly) continue;
            AddSourceWeights(_catalog.StockUniqueWeight(desc.Name), false);
            AddSourceWeights(_catalog.StockRuthlessUniqueWeight(desc.Name), true);

            void AddSourceWeights(double baseW, bool hardMode)
            {
                if (baseW <= 0) return;
                double tier = LootCatalogBridge.TierMult("unique", baseW, cfg.TierBoosts);
                Add(u.MonsterKillFactor, DropSourceMask.MonsterKill, ParseMonsterFilter(u.MonsterRarity));
                Add(u.StrongboxFactor, DropSourceMask.Strongbox);
                Add(u.ContainerFactor, DropSourceMask.Container);

                void Add(double? factor, DropSourceMask source, DropMonsterFilter filter = DropMonsterFilter.Any)
                {
                    if (factor is null || tier <= 0) return;
                    entries.Add(new DropPoolEntry(DropPoolCategory.Unique, desc.Name, baseW * LootCatalogBridge.PoolFactor(tier, factor.Value))
                    {
                        Sources = source,
                        Monsters = filter,
                        HardModeOnly = hardMode,
                    });
                }
            }
        }
        return entries;
    }

    static DropMonsterFilter ParseMonsterFilter(string? rarity) => (rarity ?? "any").Trim().ToLowerInvariant() switch
    {
        "rare_up" => DropMonsterFilter.Rare | DropMonsterFilter.Unique | DropMonsterFilter.Boss,
        "unique_boss" => DropMonsterFilter.Unique | DropMonsterFilter.Boss,
        "boss" => DropMonsterFilter.Boss,
        _ => DropMonsterFilter.Any,
    };

    sealed record TierCache(TierBoostConfig Key, KeyValuePair<string, double>[] Mults);
    TierCache? _tierCache;

    /// <summary>itemId -> tier multiplier (only items with a non-1 multiplier). Rebuilt only when the TierBoosts config instance changes.</summary>
    KeyValuePair<string, double>[] GetTierMults(TierBoostConfig tb)
    {
        var cache = Volatile.Read(ref _tierCache);
        if (cache is not null && ReferenceEquals(cache.Key, tb)) return cache.Mults;

        var built = new TierCache(tb, BuildTierMults(tb));
        Volatile.Write(ref _tierCache, built);
        return built.Mults;
    }

    KeyValuePair<string, double>[] BuildTierMults(TierBoostConfig tb)
    {
        var list = new List<KeyValuePair<string, double>>();
        foreach (var item in _catalog.Items)
        {
            if (item.BaseWeight <= 0) continue;
            double mult = LootCatalogBridge.TierMult(item.Category, item.BaseWeight, tb);
            if (Math.Abs(mult - 1.0) > 1e-6)
                list.Add(new(item.Id, mult));
        }
        return list.ToArray();
    }

    internal readonly record struct Source(
        MonsterRarity Rarity, string? Boss = null, bool Exile = false, bool Essence = false,
        bool Tormented = false, bool League = false, int Affixes = 0, bool IsBoss = false)
    {
        // Profiles stack. A rare possessed essence monster receives all three multipliers.
        public string? Profile(int index) => index switch
        {
            0 => Rarity switch
            {
                MonsterRarity.Magic => "magic", MonsterRarity.Rare => "rare",
                MonsterRarity.Unique => "unique", _ => "normal",
            },
            1 => Boss,
            2 when Exile => "rogue_exile",
            3 when Essence => "essence",
            4 when Tormented => "tormented",
            5 when League => "league",
            _ => null,
        };

        public double Exciting(ExcitingScalingConfig sc)
        {
            double mult = Rarity == MonsterRarity.Rare ? 1 + Affixes * (sc.RareAffixBonusPct / 100.0) : 1;
            for (int i = 0; i < 6; i++)
                if (Profile(i) is { } key && sc.MonsterMultipliers.TryGetValue(key, out var factor))
                    mult *= factor;
            return mult;
        }
    }

    internal readonly record struct Rates(double Quantity, double Rarity, double Gold, double Maps, double SourceQuantity = 1);

    internal void OnDrops(DropRoll drops)
    {
        var cfg = _state.Current.Loot;
        if (_disposed != 0 || cfg.IsEmpty) return;
        ApplyDrops(drops, cfg);
    }

    void ApplyDrops(DropRoll drops, LootBalanceConfig cfg)
    {
        var source = Classify(drops, out var monster);
        double danger = DangerMultiplier(cfg.RareAffixScaling, monster);
        var rates = Apply(cfg, source, drops.Weights, danger);
        if (cfg.Global.Quantity == 0 && !cfg.Global.GoldUsesGlobalQuantity)
            drops.Gold *= rates.SourceQuantity * drops.Quantity;
        drops.Quantity *= rates.Quantity;
        drops.Rarity *= rates.Rarity;
        drops.Gold *= rates.Gold;
        drops.MapRelated *= rates.Maps;

        // Boss tables bypass the ordinary picker. Apply independent multipliers, flask sub-pool rates, and explicit exclusions.
        var ind = EffectiveIndependent(cfg);
        bool hasPostInd = ind.HasNonCurrencyPostRollScaling;
        bool hasBlocks = Blocks(cfg).Any;
        bool hasFlaskSub = cfg.Categories.HasFlaskSubFilter;
        if (hasPostInd || hasBlocks || hasFlaskSub)
        {
            var ctx = drops.Context ?? DropContext.MonsterKill(source.Rarity, source.IsBoss);
            string areaId = drops.Player.Layout.Id;
            int areaLevel = Math.Clamp(
                drops.Monster.Level > 0 ? drops.Monster.Level : (Game.MapRunOf(drops.Player)?.Area.Level ?? ServerLevels.AreaLevel(areaId)),
                1, 100);
            int itemLevel = Math.Clamp(areaLevel + ItemDrops.ItemLevelBonus(source.Rarity), 1, 100);
            bool inMap = ServerLevels.IsMapArea(areaId) || areaLevel >= 68;
            double effRarity = drops.Rarity;
            var baseChances = ItemDrops.RarityChances(source.Rarity);
            drops.AddTransform(list =>
            {
                var rng = Game.AreaRng(drops.Player);
                var catalogs = ExcitingCatalogs.For(drops.Player);
                if (hasPostInd)
                    ApplyIndependentMultipliers(list, ind, catalogs.Drops, catalogs.Uniques,
                        areaLevel, itemLevel, inMap, increasedRarity: 0, rarityMultiplier: effRarity,
                        baseChances: baseChances, ctx: ctx, weights: drops.Weights, rng: rng,
                        applyCurrency: false, applyCardsAndScarabs: false, maxEntries: cfg.Global.MaxRandomDropsPerKill);
                if (hasFlaskSub) FilterFlaskSubPools(list, cfg.Categories, rng);
                if (hasBlocks) FilterBlocked(list, cfg, ctx, catalogs, rng);
            });
        }
    }

    internal static IndependentLootMultipliers EffectiveIndependent(LootBalanceConfig cfg)
    {
        var ind = cfg.IndependentMultipliers ?? new IndependentLootMultipliers();
        var g = cfg.Global ?? new GlobalLootMultipliers();
        var c = cfg.Categories ?? new CategoryLootWeights();
        double cur = Math.Abs(ind.Currency - 1.0) > 1e-6 ? ind.Currency : g.CurrencyMore;
        double cards = Math.Abs(ind.DivinationCards - 1.0) > 1e-6 ? ind.DivinationCards : c.Cards;
        double scarabs = Math.Abs(ind.Scarabs - 1.0) > 1e-6 ? ind.Scarabs : c.Scarabs;
        if (Math.Abs(cur - ind.Currency) < 1e-6
            && Math.Abs(cards - ind.DivinationCards) < 1e-6
            && Math.Abs(scarabs - ind.Scarabs) < 1e-6)
            return ind;
        return ind with { Currency = cur, DivinationCards = cards, Scarabs = scarabs };
    }

    internal Rates Apply(LootBalanceConfig cfg, Source source, DropWeights w, double danger = 1, bool preview = false)
    {
        var g = cfg.Global;
        double quantity = 1, rarity = g.Rarity, gold = g.Gold, maps = g.Maps;
        var cat = cfg.Categories;
        var ind = EffectiveIndependent(cfg);
        bool syncedToSystemSettings = _settingsCoordinator is not null && _registered;
        if (!syncedToSystemSettings)
        {
            w.Currency *= cat.Currency;
            w.Gems *= cat.Gems;
            w.Flasks *= cat.Flasks;
            w.Equipment *= cat.Equipment;
        }
        else if (preview)
        {
            // SystemSettings.Default already applies the saved category multipliers in RollOne; adjust by ratio for draft previews.
            var savedCat = _state.Current.Loot.Categories;
            static double Ratio(double desired, double active) => active > 1e-9 ? desired / active : desired;
            w.Currency *= Ratio(cat.Currency, savedCat.Currency);
            w.Gems *= Ratio(cat.Gems, savedCat.Gems);
            w.Flasks *= Ratio(cat.Flasks, savedCat.Flasks);
            w.Equipment *= Ratio(cat.Equipment, savedCat.Equipment);
        }
        w.Cards *= ind.DivinationCards;
        w.Scarabs *= ind.Scarabs;
        w.CurrencyMore *= ind.Currency;
        if (cfg.MonsterProfiles.Count > 0)
        {
            for (int i = 0; i < 6; i++)
            {
                if (source.Profile(i) is not { } key || !cfg.MonsterProfiles.TryGetValue(key, out var p)) continue;
                quantity *= p.Quantity;
                rarity *= p.Rarity;
                gold *= p.Gold;
                maps *= p.Maps;
                w.Cards *= p.Cards;
                w.Scarabs *= p.Scarabs;
            }
        }

        var aff = cfg.RareAffixScaling;
        if (aff.Enabled && source.Rarity == MonsterRarity.Rare)
        {
            int n = Math.Max(0, source.Affixes - aff.MinAffixes);
            quantity *= 1 + n * aff.IiqPerAffix;
            rarity *= 1 + n * aff.IirPerAffix;
            gold *= 1 + n * aff.GoldPerAffix;
            w.Cards *= 1 + n * aff.CardsPerAffix;
            w.Scarabs *= 1 + n * aff.ScarabsPerAffix;
        }
        var tb = cfg.TierBoosts;
        if (tb.RareCurrency.IsActive || tb.RareCards.IsActive || tb.RareScarabs.IsActive)
        {
            foreach (var (id, mult) in preview ? BuildTierMults(tb) : GetTierMults(tb))
                if (mult > 0) w.Items[id] = w.Item(id) * mult;
        }
        bool blockedTier = HasBlockedItemTier(tb);
        foreach (var (id, factor) in cfg.ItemWeights)
            if (factor > 0 && (!blockedTier || !BlockedItem(cfg, id))) w.Items[id] = w.Item(id) * factor;
        return new(quantity * danger * g.Quantity, rarity * danger, gold, maps, quantity * danger);
    }

    static bool HasBlockedItemTier(TierBoostConfig tb) =>
        tb.RareCurrency.Multiplier == 0 || tb.RareCards.Multiplier == 0 || tb.RareScarabs.Multiplier == 0;

    // Published configs are immutable. Avoid scanning the unique catalog on positive-only edits.
    sealed record DropBlocks(bool Items, bool Global, bool Sources)
    {
        public bool Any => Items || Global || Sources;
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<LootBalanceConfig, DropBlocks> BlockCache = new();
    static DropBlocks Blocks(LootBalanceConfig cfg) => BlockCache.GetValue(cfg, static c => new(
        HasBlockedItemTier(c.TierBoosts) || c.ItemWeights.ContainsValue(0),
        c.TierBoosts.RareUniques.Multiplier == 0 || c.UniqueWeights.Values.Any(w => w.GlobalFactor == 0),
        c.UniqueWeights.Values.Any(w => w.MonsterKillFactor == 0 || w.StrongboxFactor == 0 || w.ContainerFactor == 0)));

    internal bool IsItemBlocked(LootBalanceConfig cfg, string id) => BlockedItem(cfg, id);

    // Explicit zeroes veto natural, forced and guaranteed drops, including copies.
    internal bool AllowsBossRow(BossRow row)
    {
        var cfg = _state.Current.Loot;
        if (row.ItemKind != "unique") return !BlockedItem(cfg, row.ItemId);
        var def = _catalog.Uniques.FirstOrDefault(x => x.Name == row.ItemId);
        if (def == null) return true;
        return !BlockedItem(cfg, def.BaseTypeId) && !BlockedUnique(cfg, def.Name, def.BaseTypeId,
            DropContext.MonsterKill(MonsterRarity.Unique, true));
    }

    // UniqueWeight(name) adds matching source overlays without testing their source. Resolve a
    // Studio source override against its own league's stock table, never the sum for all sources.
    internal double AnywhereWeight(LootBalanceConfig cfg, ExcitingCatalogs pool, UniqueCatalog.Definition def,
        DropContext? context, bool hardMode)
    {
        double effective = pool.Drops.UniqueWeight(def.Name);
        if (effective <= 0 || !double.IsFinite(effective) || pool.Uniques.OverlayWeight(def.Name, hardMode) is <= 0
            || BlockedItem(cfg, def.BaseTypeId)) return 0;
        string key = UniqueCatalogBridge.MakeKey(def.Name, def.BaseTypeId);
        var rule = cfg.UniqueWeights.GetValueOrDefault(key);
        if (rule == null || rule.MonsterKillFactor == null && rule.StrongboxFactor == null && rule.ContainerFactor == null)
            return BlockedUnique(cfg, def.Name, def.BaseTypeId, context, hardMode) ? 0 : effective;
        if (rule.GlobalFactor == 0) return 0;
        double stock = hardMode ? _catalog.StockRuthlessUniqueWeight(def.Name) : _catalog.StockUniqueWeight(def.Name);
        double? factor = context is not { } ctx ? null : SourceFactor(rule, ctx);
        return stock * LootCatalogBridge.TierMult("unique", stock, cfg.TierBoosts) * (factor ?? rule.GlobalFactor ?? 1);
    }

    internal bool BlockedUnique(LootBalanceConfig cfg, string name, string baseId, DropContext? ctx, bool hardMode = false)
    {
        var weights = cfg.UniqueWeights.GetValueOrDefault(UniqueCatalogBridge.MakeKey(name, baseId));
        return weights?.GlobalFactor == 0 || (weights != null && ctx is { } source && Blocked(weights, source))
            || LootCatalogBridge.TierMult("unique", hardMode ? _catalog.StockRuthlessUniqueWeight(name)
                : _catalog.StockUniqueWeight(name), cfg.TierBoosts) == 0;
    }

    bool BlockedItem(LootBalanceConfig cfg, string id) =>
        cfg.ItemWeights.TryGetValue(id, out double factor) && factor == 0 ||
        HasBlockedItemTier(cfg.TierBoosts) && _catalog.ItemById(id) is { } entry
            && LootCatalogBridge.TierMult(entry.Category, entry.BaseWeight, cfg.TierBoosts) == 0;

    // InstanceGround skips preparation and claiming for player drops and re-drops.
    bool OnGroundItemClaiming(Player player, WorldItemObject ground)
    {
        var cfg = _state.Current.Loot;
        return !ground.PlayerDropped && Blocks(cfg).Items
            && Game.ItemsFor(player).ByHash(ground.Item.TypeHash) is { } type && BlockedItem(cfg, type.Id);
    }

    internal Item OnGroundItemPreparing(Player player, Item item)
    {
        var cfg = _state.Current.Loot;
        return item.Rarity == ItemRarity.Unique && Blocks(cfg).Global
            ? PrepareUnique(item, cfg, null, ExcitingCatalogs.For(player), Game.AreaRng(player)) : item;
    }

    Item PrepareUnique(Item item, LootBalanceConfig cfg, DropContext? ctx, ExcitingCatalogs catalogs, Random rng)
    {
        if (catalogs.Uniques.DefinitionOf(item) is not { } def) return item;
        if (!BlockedUnique(cfg, def.Name, def.BaseTypeId, ctx)) return item;
        // Use the actual dropped base, including the tier of map keys. Start from fresh implicits.
        if (catalogs.Items.ByHash(item.TypeHash) is not { } type) return item;
        var (sockets, links) = catalogs.Items.DropSockets(type, item.ItemLevel, rng);
        var fresh = ItemCatalog.Create(type, sockets, links, random: rng) with { ItemLevel = item.ItemLevel };
        return catalogs.Rolls.Roll(fresh, ItemRarity.Rare, rng) with { Identified = false };
    }

    internal void FilterBlocked(List<ItemDrops.Drop> list, LootBalanceConfig cfg, DropContext ctx, ExcitingCatalogs catalogs, Random rng)
    {
        var blocks = Blocks(cfg);
        if (!blocks.Any) return;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var d = list[i];
            if (blocks.Items && BlockedItem(cfg, d.Type.Id))
            {
                list.RemoveAt(i);
                continue;
            }
            if (d.Item.Rarity != ItemRarity.Unique || !(blocks.Global || blocks.Sources)) continue;
            var prepared = PrepareUnique(d.Item, cfg, ctx, catalogs, rng);
            if (!ReferenceEquals(prepared, d.Item)) list[i] = d with { Item = prepared };
        }
    }

    internal static bool Blocked(UniqueSourceWeights weights, DropContext ctx) => SourceFactor(weights, ctx) == 0;
    static double? SourceFactor(UniqueSourceWeights weights, DropContext ctx) => ctx.Source switch
    {
        DropSourceMask.Strongbox => weights.StrongboxFactor,
        DropSourceMask.Container => weights.ContainerFactor,
        DropSourceMask.MonsterKill when (weights.MonsterRarity switch
        {
            "boss" => ctx.IsBoss,
            "unique_boss" => ctx.IsBoss || ctx.MonsterRarity == MonsterRarity.Unique,
            "rare_up" => ctx.IsBoss || ctx.MonsterRarity is MonsterRarity.Rare or MonsterRarity.Unique,
            _ => true,
        }) => weights.MonsterKillFactor,
        _ => null,
    };

    static readonly string[] PinnacleBossMarkers =
    [
        "MavenBrainBoss", "AtlasBosses/TheShaper", "AtlasBosses/TheElder", "AtlasExiles/Orion",
        "AtlasBosses/CleansingBoss", "AtlasBosses/TangleBoss", "AtlasBosses/CleansingMiniBoss", "AtlasBosses/TangleMiniBoss",
        "Atziri/Atziri", "LeagueSynthesis/SynthesisBoss", "LeagueHarvest/HarvestBoss", "Azmeri/KingInTheMists",
        "AtlasExiles/AtlasExile5", "AtlasInvaders/ConsumeMonsters/ConsumeBoss", "AtlasInvaders/CleansingMonsters/CleansingBoss",
        "AtlasInvaders/DoomMonsters/DoomBoss_", "AtlasInvaders/BlackStarMonsters/BlackStarBoss",
        "AtlasBosses/Incarnation", "LeagueDelve/DelveBoss", "LeagueUltimatum/UltimatumBoss", "LeagueSanctum/Lycia",
        "LeagueBetrayal/Catarina", "LeagueExpedition/ExpeditionBoss", "LeagueBreach/BreachBoss",
    ];

    // Explicit spawn identities outrank the host arena. The same guardian
    // varieties can also occur outside the recreated copy.
    internal static string? MirageBoss(string id, InstanceState? instance)
    {
        if (id == MirageRestoredEngine.WildBossId) return "league_boss";
        if (Array.IndexOf(MirageRestoredEngine.StandalonePinnacleBossIds, id) >= 0) return "pinnacle_boss";
        if (Array.IndexOf(MirageRestoredEngine.StandaloneAtlasBossIds, id) >= 0
            && (MirageRestoredEngine.IsRecreatedMirageStats(instance?.KeptAreaStats)
                || instance?.ContentState.ContainsKey(MirageRestoredEngine.RealmKey) == true)) return "map_boss";
        return null;
    }

    static bool IsPinnacleBoss(string varietyId, string areaId)
    {
        if (areaId is "MavenBoss" or "MavenHub" or "MapAtziri2" or "MapAtziri1"
            or "MapWorldsShapersRealm" or "MapWorldsElderArena" or "MapWorldsElderArenaUber"
            or "AtlasExilesBoss5" or "MapWorldsCleansingBoss" or "MapWorldsTangleBoss"
            or "MapWorldsSynthesisVenarius")
            return true;
        for (int i = 0; i < PinnacleBossMarkers.Length; i++)
            if (varietyId.Contains(PinnacleBossMarkers[i], StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    internal static Source Classify(DropRoll roll, out SpawnedMonster? m)
    {
        m = null;
        if (roll.Monster.ObjectId != 0 && roll.Player.Area?.Monsters is { } table)
            table.TryGetValue(roll.Monster.ObjectId, out m);
        string variety = m?.Variety?.Id ?? roll.Monster.VarietyId ?? "";
        string? boss = null;
        bool isBoss = false;
        if (roll.Monster.Rarity == MonsterRarity.Unique && variety.Length > 0)
        {
            string area = roll.Player.Layout.Id;
            var role = MirageBoss(variety, roll.Player.Instance);
            if (role is "league_boss") isBoss = true;
            else if (role == "map_boss") boss = role;
            else if (role == "pinnacle_boss" || IsPinnacleBoss(variety, roll.Context?.IsBoss == true ? area : ""))
                boss = Math.Max(roll.Monster.Level, m?.Level ?? 0) >= 85 || area == "MapAtziri2" && role is null ? "uber_boss" : "pinnacle_boss";
            else if (AtlasKeystoneMechanics.IsMapBoss(roll.Player, roll.Monster))
                boss = "map_boss";
            isBoss |= boss is not null || m?.Variety?.BossHealthBar == true || roll.Context?.IsBoss == true;
        }
        return new(roll.Monster.Rarity, boss, variety.Contains("/Exiles/", StringComparison.OrdinalIgnoreCase),
            HasModPrefix(m, "MonsterEssence") || HasAppliedSource(m, "essence"),
            HasModPrefix(m, "MonsterTorment") || HasModPrefix(m, "Tormented") || HasAppliedSource(m, "torment"),
            IsLeagueMonster(variety), m?.Mods.AffixCount ?? 0, isBoss);
    }

    static double DangerMultiplier(RareAffixScalingConfig aff, SpawnedMonster? m)
    {
        if (m is null) return 1;
        if (aff.DangerousMods is { Count: > 0 } && m.Mods.Mods.Count > 0)
        {
            var modCatalog = Program.Items?.Mods;
            if (modCatalog is null) return 1;

            double bonus = 1.0;
            foreach (var mod in m.Mods.Mods)
            {
                if (modCatalog.ByHash(mod.Hash) is not { } info) continue;
                bonus *= MatchDanger(aff, info.Id, info.Name);
            }

            return bonus;
        }
        return 1;
    }

    internal static double MatchDanger(RareAffixScalingConfig aff, string id, string name)
    {
        foreach (var (pattern, mult) in aff.DangerousMods)
            if (!string.IsNullOrWhiteSpace(pattern) && mult != 1
                && (id.Contains(pattern, StringComparison.OrdinalIgnoreCase)
                    || name.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
                return mult;
        return 1;
    }

    internal static string ClassifyChest(string? kind, string? id)
    {
        string k = kind?.Trim() ?? "";
        string p = id?.Trim() ?? "";

        if (k.Equals("strongbox", StringComparison.OrdinalIgnoreCase)
            || k.Equals("corrupted strongbox", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/StrongBoxes/", StringComparison.OrdinalIgnoreCase))
            return "strongbox";

        if (k.Equals("vaal_vessel", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/SideArea/", StringComparison.OrdinalIgnoreCase))
            return "vaal_vessel";

        if (k.Equals("heist_cache", StringComparison.OrdinalIgnoreCase)
            || p.Contains("SmugglersCoinCache", StringComparison.OrdinalIgnoreCase)
            || p.Contains("HeistSmugglers", StringComparison.OrdinalIgnoreCase))
            return "smugglers_cache";

        if (k.Equals("heist_chest", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/LeagueHeist/", StringComparison.OrdinalIgnoreCase))
            return "heist_chest";

        if (k.Equals("league_chest", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/Faridun/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/Blight", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/LeaguesExpedition/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/LeagueExpedition/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/BetrayalChests/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/IncursionChest", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/Labyrinth/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/DelveChests/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/LegionChests/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/AbyssChests/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/PirateChests/", StringComparison.OrdinalIgnoreCase)
            || p.StartsWith("Metadata/Chests/League", StringComparison.OrdinalIgnoreCase))
            return "league_chest";

        return "chest";
    }

    internal static double ChestMultiplier(ChestLootConfig cfg, string kind, string? id = null) => ClassifyChest(kind, id) switch
    {
        "strongbox" => cfg.StrongboxMultiplier,
        "vaal_vessel" => cfg.VaalVesselMultiplier,
        "smugglers_cache" => cfg.SmugglersCacheMultiplier,
        "heist_chest" => cfg.HeistChestMultiplier,
        "league_chest" => cfg.LeagueChestMultiplier,
        _ => cfg.ChestMultiplier,
    };

    internal static bool IsRecoveryFlaskClass(string cls) =>
        cls is "LifeFlask" or "ManaFlask" or "HybridFlask";

    internal static bool IsUtilityFlaskClass(string cls) =>
        cls is "UtilityFlask" or "UtilityFlaskCritical";

    internal static bool IsTinctureClass(string cls) =>
        cls == "Tincture";

    internal static bool IsAnyFlaskOrTinctureClass(string cls) =>
        IsRecoveryFlaskClass(cls) || IsUtilityFlaskClass(cls) || IsTinctureClass(cls);

    internal static bool IsGemClass(string cls) =>
        cls is "Active Skill Gem" or "Support Skill Gem" or "ActiveSkillGem" or "SupportSkillGem";

    internal static bool IsEquipmentClass(string cls) =>
        ItemDrops.EquipmentClasses.Contains(cls) || cls is "Jewel" or "AbyssJewel";

    internal const int MaxExtraIndependentPerCategory = 48;
    internal const int MaxExtraIndependentUniques = 24;

    static bool IsScalableUnique(ItemDrops.Drop drop, UniqueCatalog? uniques)
    {
        if (drop.Item.Rarity != ItemRarity.Unique) return false;
        if (drop.Type.Class is "Map" or "MapKey" or "QuestItem") return false;
        if (uniques?.DefinitionOf(drop.Item) is { EncounterOnly: true }) return false;
        return true;
    }

    static int RollIndependentExtras(double mult, Random rng)
    {
        double extra = mult - 1.0;
        if (extra <= 1e-9) return 0;
        int whole = (int)Math.Floor(extra);
        double frac = extra - whole;
        return whole + (frac > 1e-9 && rng.NextDouble() < frac ? 1 : 0);
    }

    /// <summary>
    /// Applies independent category multipliers (&lt;1.0 thins only that category; &gt;1.0 adds independent rolls of only that category)
    /// without altering the drop counts of any other category.
    /// </summary>
    internal static void ApplyIndependentMultipliers(
        List<ItemDrops.Drop> list,
        IndependentLootMultipliers ind,
        ItemDrops drops,
        UniqueCatalog? uniques,
        int areaLevel,
        int itemLevel,
        bool inMap,
        int increasedRarity,
        double rarityMultiplier,
        ItemDrops.Chances baseChances,
        DropContext ctx,
        DropWeights? weights,
        Random rng,
        bool applyCurrency,
        bool applyCardsAndScarabs, int maxEntries = int.MaxValue)
    {
        if (list.Count == 0 || ind.IsDefault) return;
        bool scaleCur = applyCurrency && Math.Abs(ind.Currency - 1.0) > 1e-6;
        bool scaleUniq = Math.Abs(ind.Uniques - 1.0) > 1e-6;
        bool scaleGem = Math.Abs(ind.Gems - 1.0) > 1e-6;
        bool scaleFlk = Math.Abs(ind.Flasks - 1.0) > 1e-6;
        bool scaleEq = Math.Abs(ind.Equipment - 1.0) > 1e-6;
        bool scaleCard = applyCardsAndScarabs && Math.Abs(ind.DivinationCards - 1.0) > 1e-6;
        bool scaleScb = applyCardsAndScarabs && Math.Abs(ind.Scarabs - 1.0) > 1e-6;
        if (!scaleCur && !scaleUniq && !scaleGem && !scaleFlk && !scaleEq && !scaleCard && !scaleScb) return;

        int extraCur = 0, extraUniq = 0, extraGem = 0, extraFlk = 0, extraEq = 0, extraCard = 0, extraScb = 0;

        for (int i = list.Count - 1; i >= 0; i--)
        {
            var d = list[i];
            string cls = d.Type.Class;
            if (cls == "QuestItem" || ItemDropPipeline.Protected(d)) continue;

            if (d.Item.Rarity == ItemRarity.Unique)
            {
                if (scaleUniq && IsScalableUnique(d, uniques))
                {
                    if (ind.Uniques < 1.0)
                    {
                        if (ind.Uniques <= 0 || rng.NextDouble() >= ind.Uniques) list.RemoveAt(i);
                    }
                    else
                    {
                        extraUniq = Math.Min(MaxExtraIndependentUniques, extraUniq + RollIndependentExtras(ind.Uniques, rng));
                    }
                }
                continue;
            }

            if (cls == "StackableCurrency")
            {
                if (scaleCur)
                {
                    if (ind.Currency < 1.0)
                    {
                        if (ind.Currency <= 0 || rng.NextDouble() >= ind.Currency) list.RemoveAt(i);
                    }
                    else
                    {
                        extraCur = Math.Min(MaxExtraIndependentPerCategory, extraCur + RollIndependentExtras(ind.Currency, rng));
                    }
                }
                continue;
            }

            if (cls == "DivinationCard")
            {
                if (scaleCard)
                {
                    if (ind.DivinationCards < 1.0)
                    {
                        if (ind.DivinationCards <= 0 || rng.NextDouble() >= ind.DivinationCards) list.RemoveAt(i);
                    }
                    else
                    {
                        extraCard = Math.Min(MaxExtraIndependentPerCategory, extraCard + RollIndependentExtras(ind.DivinationCards, rng));
                    }
                }
                continue;
            }

            if (cls == "MapFragment" && d.Type.Id.Contains("/Scarabs/", StringComparison.Ordinal))
            {
                if (scaleScb)
                {
                    if (ind.Scarabs < 1.0)
                    {
                        if (ind.Scarabs <= 0 || rng.NextDouble() >= ind.Scarabs) list.RemoveAt(i);
                    }
                    else
                    {
                        extraScb = Math.Min(MaxExtraIndependentPerCategory, extraScb + RollIndependentExtras(ind.Scarabs, rng));
                    }
                }
                continue;
            }

            if (IsGemClass(cls))
            {
                if (scaleGem)
                {
                    if (ind.Gems < 1.0)
                    {
                        if (ind.Gems <= 0 || rng.NextDouble() >= ind.Gems) list.RemoveAt(i);
                    }
                    else
                    {
                        extraGem = Math.Min(MaxExtraIndependentPerCategory, extraGem + RollIndependentExtras(ind.Gems, rng));
                    }
                }
                continue;
            }

            if (IsAnyFlaskOrTinctureClass(cls))
            {
                if (scaleFlk)
                {
                    if (ind.Flasks < 1.0)
                    {
                        if (ind.Flasks <= 0 || rng.NextDouble() >= ind.Flasks) list.RemoveAt(i);
                    }
                    else
                    {
                        extraFlk = Math.Min(MaxExtraIndependentPerCategory, extraFlk + RollIndependentExtras(ind.Flasks, rng));
                    }
                }
                continue;
            }

            if (IsEquipmentClass(cls))
            {
                if (scaleEq)
                {
                    if (ind.Equipment < 1.0)
                    {
                        if (ind.Equipment <= 0 || rng.NextDouble() >= ind.Equipment) list.RemoveAt(i);
                    }
                    else
                    {
                        extraEq = Math.Min(MaxExtraIndependentPerCategory, extraEq + RollIndependentExtras(ind.Equipment, rng));
                    }
                }
            }
        }

        int left = Math.Max(0, maxEntries - list.Count);
        static void Reserve(ref int available, ref int requested)
        {
            requested = Math.Min(available, requested);
            available -= requested;
        }
        Reserve(ref left, ref extraUniq);
        Reserve(ref left, ref extraCur);
        Reserve(ref left, ref extraGem);
        Reserve(ref left, ref extraFlk);
        Reserve(ref left, ref extraEq);
        Reserve(ref left, ref extraCard);
        Reserve(ref left, ref extraScb);
        int clampedLevel = Math.Clamp(areaLevel, 1, 100);
        int clampedIlvl = Math.Clamp(itemLevel, 1, 100);

        for (int k = 0; k < extraCur; k++)
            if (drops.CurrencyDrop(clampedLevel, rng, weights, ctx) is { } extra)
                list.Add(extra);

        for (int k = 0; k < extraUniq; k++)
            if (drops.UniqueDrop(clampedLevel, rng, acceptsBase: null, itemLevel: clampedIlvl, inMap: inMap, context: ctx) is { } extra)
                list.Add(extra);

        for (int k = 0; k < extraGem; k++)
            if (drops.GemDrop(clampedLevel, rng, supportsOnly: false, context: ctx) is { } extra)
                list.Add(extra);

        if (extraFlk > 0)
        {
            var nonUniqueChances = baseChances with { Unique = 0 };
            var flkCtx = clampedIlvl != clampedLevel
                ? ctx with { AdjustItemLevel = (_, _) => clampedIlvl }
                : ctx;
            var rolled = drops.Container(clampedLevel, extraFlk, increasedRarity, rng,
                accepts: static t => IsAnyFlaskOrTinctureClass(t.Class),
                context: flkCtx, out int regular, rarityMultiplier: rarityMultiplier,
                uniqueMultiplier: 1.0, baseChances: nonUniqueChances);
            for (int k = 0; k < regular; k++) list.Add(rolled[k]);
        }

        if (extraEq > 0)
        {
            var nonUniqueChances = baseChances with { Unique = 0 };
            var eqCtx = clampedIlvl != clampedLevel
                ? ctx with { AdjustItemLevel = (_, _) => clampedIlvl }
                : ctx;
            var rolled = drops.Container(clampedLevel, extraEq, increasedRarity, rng,
                accepts: static t => IsEquipmentClass(t.Class),
                context: eqCtx, out int regular, rarityMultiplier: rarityMultiplier,
                uniqueMultiplier: 1.0, baseChances: nonUniqueChances);
            for (int k = 0; k < regular; k++) list.Add(rolled[k]);
        }

        for (int k = 0; k < extraCard; k++)
            if (drops.Card(rng, clampedLevel, ctx.AreaId, inMap ? 1 : 0, weights, ctx) is { } extra)
                list.Add(extra);

        for (int k = 0; k < extraScb; k++)
            if (drops.Scarab(rng, clampedLevel, null, weights, ctx) is { } extra)
                list.Add(extra with { Item = extra.Item with { ItemLevel = (byte)clampedLevel } });
    }

    DropWeights? BuildItemWeightsOnly(LootBalanceConfig cfg)
    {
        var tb = cfg.TierBoosts;
        bool hasTier = tb.RareCurrency.IsActive || tb.RareCards.IsActive || tb.RareScarabs.IsActive;
        if (!hasTier && cfg.ItemWeights.Count == 0) return null;
        var w = new DropWeights();
        if (hasTier)
        {
            foreach (var (id, mult) in GetTierMults(tb))
                if (mult > 0) w.Items[id] = w.Item(id) * mult;
        }
        bool blockedTier = HasBlockedItemTier(tb);
        foreach (var (id, factor) in cfg.ItemWeights)
            if (factor > 0 && (!blockedTier || !BlockedItem(cfg, id))) w.Items[id] = w.Item(id) * factor;
        return w;
    }

    internal static void FilterFlaskSubPools(List<ItemDrops.Drop> list, CategoryLootWeights cat, Random rng)
    {
        if (list.Count == 0) return;
        bool blockAllFlasks = cat.Flasks <= 0;
        if (!blockAllFlasks && !cat.HasFlaskSubFilter) return;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            string cls = list[i].Type.Class;
            if (!IsAnyFlaskOrTinctureClass(cls)) continue;
            if (blockAllFlasks)
            {
                list.RemoveAt(i);
                continue;
            }
            double keep = IsRecoveryFlaskClass(cls) ? cat.RecoveryFlasks
                : IsUtilityFlaskClass(cls) ? cat.UtilityFlasks
                : cat.Tinctures;
            if (keep <= 0 || (keep < 1.0 - 1e-6 && rng.NextDouble() >= keep))
                list.RemoveAt(i);
        }
    }

    readonly System.Runtime.CompilerServices.ConditionalWeakTable<List<ItemDrops.Drop>, object> _blightBatches = new();

    internal void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (drops.Count == 0) return;
        var snapshot = _state.Current;
        var cfg = snapshot.Loot;
        var campaign = snapshot.Difficulty.Campaign;
        double acts = campaign.Enabled && campaign.ActsLootQuantityMultiplier != 1 && CampaignProgressionEngine.IsCampaignArea(player)
            ? campaign.ActsLootQuantityMultiplier : 1;
        double chest = ChestMultiplier(cfg.Chests, kind, id);
        var targeted = snapshot.EffectiveTargeted;
        bool blight = BlightDrops.Resolve(targeted, kind, id, ref chest);
        // The core dispatches one finished list after lucky, Giga and repeat rolls.
        if (blight && !_blightBatches.TryAdd(drops, targeted)) return;
        bool rotting = blight && targeted.RottingActive && chest > 0 && acts > 0
            && !TargetedDropsConfig.External && !BlightDrops.ProtectExisting(player, drops);
        var rng = Game.AreaRng(player);
        ExcitingCatalogs? catalogs = null;
        if (chest != 1 || acts != 1)
        {
            bool needsReroll = false;
            if (chest * acts > 1.0)
            {
                for (int i = 0; i < drops.Count; i++)
                {
                    if (NeedsIndependentChestReroll(drops[i]))
                    {
                        needsReroll = true;
                        break;
                    }
                }
            }
            if (needsReroll)
                catalogs = TryResolveChestCatalogs(player);
            ScaleChest(drops, chest, acts, rng, catalogs);
        }
        var ctx = kind is "strongbox" or "corrupted strongbox" ? DropContext.Strongbox() : DropContext.Container();
        var ind = EffectiveIndependent(cfg);
        if (!ind.IsDefault)
        {
            var resolvedCatalogs = catalogs ?? ExcitingCatalogs.For(player);
            catalogs = resolvedCatalogs;
            string areaId = player.Layout.Id;
            int areaLevel = Math.Clamp(Game.MapRunOf(player)?.Area.Level ?? ServerLevels.AreaLevel(areaId), 1, 100);
            bool inMap = ServerLevels.IsMapArea(areaId) || areaLevel >= 68;
            ApplyIndependentMultipliers(drops, ind, resolvedCatalogs.Drops, resolvedCatalogs.Uniques,
                areaLevel, areaLevel, inMap, increasedRarity: 0, rarityMultiplier: 1.0,
                baseChances: ItemDrops.RarityChances(MonsterRarity.Rare), ctx: ctx,
                weights: BuildItemWeightsOnly(cfg), rng: rng,
                applyCurrency: true, applyCardsAndScarabs: true);
        }
        if (rotting)
            BlightDrops.Roll(this, cfg, player, drops, ctx, targeted.RottingChancePct, rng);
        // Apply flask category zero (covers Chemist's Strongboxes) and flask sub-pool keep rates to chests/containers too.
        if (cfg.Categories.Flasks <= 0 || cfg.Categories.HasFlaskSubFilter)
            FilterFlaskSubPools(drops, cfg.Categories, rng);
        // Disabled slots must consume the same share of the extra-copy budget.
        if (Blocks(cfg).Any)
            FilterBlocked(drops, cfg, ctx, catalogs ?? ExcitingCatalogs.For(player), rng);
    }

    static ExcitingCatalogs? TryResolveChestCatalogs(Player player)
    {
        try { return ExcitingCatalogs.For(player); }
        catch (TypeInitializationException) { return null; }
        catch (NullReferenceException) { return null; }
    }

    static bool NeedsIndependentChestReroll(ItemDrops.Drop drop)
    {
        var type = drop.Type;
        var item = drop.Item;
        return type.MaxStack <= 1
            && !type.Unmodifiable
            && type.Quest is null
            && type.QuestContract is null
            && type.Components.Contains("Mods")
            && !type.Components.Contains("SkillGem")
            && !CurrencyEffects.IsMap(item, type);
    }

    internal const int MaxChestExtras = 64;

    internal static void ScaleChest(List<ItemDrops.Drop> drops, double chest, double acts, Random rng) =>
        ScaleChest(drops, chest, acts, rng, catalogs: null);

    internal static void ScaleChest(
        List<ItemDrops.Drop> drops,
        double chest,
        double acts,
        Random rng,
        ExcitingCatalogs? catalogs)
    {
        double mult = Math.Min(20, chest * acts);
        if (mult == 1 || drops.Count == 0) return;
        if (mult <= 0)
        {
            drops.RemoveAll(static d => !ItemDropPipeline.Protected(d));
            return;
        }

        if (mult < 1.0)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
                if (!ItemDropPipeline.Protected(drops[i]) && rng.NextDouble() > mult) drops.RemoveAt(i);
            return;
        }

        // Allocate complete rounds before partial rounds so large chests keep their variety.
        int count = drops.Count;
        int budget = MaxChestExtras;
        double extra = mult - 1;
        for (int round = 0; round < extra && budget > 0; round++)
        {
            double chance = extra - round;
            int offset = count > budget ? rng.Next(count) : 0;
            for (int i = 0; i < count && budget > 0; i++)
            {
                if (chance < 1 && rng.NextDouble() >= chance) continue;
                var d = drops[(offset + i) % count];
                if (ItemDropPipeline.Protected(d)) continue;
                drops.Add(DuplicateChestDrop(d, catalogs, rng));
                budget--;
            }
        }
    }

    /// <summary>
    /// Separates safe duplication for stackables/currency/gems/maps/quest items from independent generation
    /// for modifiable equipment and uniques so chest multipliers do not produce twin items with identical rolls/sockets.
    /// </summary>
    internal static ItemDrops.Drop DuplicateChestDrop(ItemDrops.Drop drop, ExcitingCatalogs? catalogs, Random rng)
    {
        var type = drop.Type;
        var item = drop.Item;

        if (catalogs is not { } resolved || !NeedsIndependentChestReroll(drop))
            return drop with { Item = item with { } };

        try
        {
            byte ilvl = Math.Max((byte)1, item.ItemLevel);
            if (item.Rarity == ItemRarity.Unique)
            {
                if (resolved.Uniques.DefinitionOf(item) is { } def
                    && resolved.Uniques.Create(def with { ItemLevel = ilvl }, rng) is { } freshUnique)
                {
                    freshUnique = freshUnique with
                    {
                        ItemLevel = ilvl,
                        Identified = item.Identified,
                        Corrupted = item.Corrupted || freshUnique.Corrupted,
                    };
                    return drop with { Item = freshUnique };
                }
                return drop with { Item = item with { } };
            }

            var (sockets, links) = resolved.Items.DropSockets(type, ilvl, rng);
            var fresh = ItemCatalog.Create(type, sockets, links, random: rng) with
            {
                ItemLevel = ilvl,
                Quality = item.Quality,
            };
            if (item.Rarity is ItemRarity.Magic or ItemRarity.Rare)
                fresh = resolved.Rolls.Roll(fresh, item.Rarity, rng) with { Identified = item.Identified };
            else
                fresh = fresh with { Identified = item.Identified };
            if (item.Corrupted)
                fresh = fresh with { Corrupted = true };
            return drop with { Item = fresh };
        }
        catch
        {
            return drop with { Item = item with { } };
        }
    }

    static bool HasModPrefix(SpawnedMonster? m, string prefix)
    {
        if (m is null || m.Mods.Mods.Count == 0) return false;
        var modCatalog = Program.Items?.Mods;
        if (modCatalog is null) return false;
        for (int i = 0; i < m.Mods.Mods.Count; i++)
        {
            if (modCatalog.ByHash(m.Mods.Mods[i].Hash) is { } info
                && info.Id.Contains(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    static bool HasAppliedSource(SpawnedMonster? m, string keyword)
    {
        if (m is null || m.Mods.AppliedSources.Count == 0) return false;
        for (int i = 0; i < m.Mods.AppliedSources.Count; i++)
            if (m.Mods.AppliedSources[i].Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    static bool IsLeagueMonster(string varietyId)
    {
        if (string.IsNullOrEmpty(varietyId)) return false;
        for (int i = 0; i < LeagueVarietyMarkers.Length; i++)
            if (varietyId.Contains(LeagueVarietyMarkers[i], StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    public string BuildChatSummary()
    {
        var cfg = _state.Current.Loot;
        if (cfg is null || cfg.IsEmpty)
            return "[balance-studio] Loot & Weights: vanilla (no active overrides).";

        var parts = new List<string>();
        if (!cfg.Global.IsDefault)
        {
            var gParts = new List<string>
            {
                $"IIQ×{cfg.Global.Quantity:0.##}",
                $"IIR×{cfg.Global.Rarity:0.##}",
                $"Gold×{cfg.Global.Gold:0.##}",
                $"Maps×{cfg.Global.Maps:0.##}",
            };
            if (cfg.Global.AreaIiqBonusPct != 0) gParts.Add($"AreaIIQ{cfg.Global.AreaIiqBonusPct:+#;-#;0}%");
            if (cfg.Global.AreaIirBonusPct != 0) gParts.Add($"AreaIIR{cfg.Global.AreaIirBonusPct:+#;-#;0}%");
            parts.Add($"Global({string.Join(", ", gParts)})");
        }
        var ind = EffectiveIndependent(cfg);
        if (!ind.IsDefault)
        {
            var iParts = new List<string>();
            if (Math.Abs(ind.Currency - 1.0) > 1e-6) iParts.Add($"Cur×{ind.Currency:0.##}");
            if (Math.Abs(ind.Uniques - 1.0) > 1e-6) iParts.Add($"Uniq×{ind.Uniques:0.##}");
            if (Math.Abs(ind.Gems - 1.0) > 1e-6) iParts.Add($"Gem×{ind.Gems:0.##}");
            if (Math.Abs(ind.Flasks - 1.0) > 1e-6) iParts.Add($"Flk×{ind.Flasks:0.##}");
            if (Math.Abs(ind.Equipment - 1.0) > 1e-6) iParts.Add($"Eq×{ind.Equipment:0.##}");
            if (Math.Abs(ind.DivinationCards - 1.0) > 1e-6) iParts.Add($"Card×{ind.DivinationCards:0.##}");
            if (Math.Abs(ind.Scarabs - 1.0) > 1e-6) iParts.Add($"Scb×{ind.Scarabs:0.##}");
            if (iParts.Count > 0) parts.Add($"Indep({string.Join(", ", iParts)})");
        }
        if (!cfg.Categories.IsDefault)
        {
            var cParts = new List<string>();
            if (Math.Abs(cfg.Categories.Currency - 1.0) > 1e-6
                || Math.Abs(cfg.Categories.Gems - 1.0) > 1e-6
                || Math.Abs(cfg.Categories.Flasks - 1.0) > 1e-6
                || Math.Abs(cfg.Categories.Equipment - 1.0) > 1e-6)
            {
                cParts.Add($"Cur×{cfg.Categories.Currency:0.##}");
                cParts.Add($"Gem×{cfg.Categories.Gems:0.##}");
                cParts.Add($"Flk×{cfg.Categories.Flasks:0.##}");
                cParts.Add($"Eq×{cfg.Categories.Equipment:0.##}");
            }
            if (cfg.Categories.HasFlaskSubFilter)
                cParts.Add($"Sub(Rec×{cfg.Categories.RecoveryFlasks:0.##},Util×{cfg.Categories.UtilityFlasks:0.##},Tinc×{cfg.Categories.Tinctures:0.##})");
            if (cParts.Count > 0) parts.Add($"Pool({string.Join(", ", cParts)})");
        }
        if (cfg.TierPicks is { IsDefault: false } tp)
            parts.Add($"TierPicks(Cur={tp.CurrencyStrength:0.##},Card={tp.CardStrength:0.##},Uniq={tp.UniqueStrength:0.##})");
        if (cfg.MonsterProfiles.Count > 0)
            parts.Add($"MonsterProfiles={cfg.MonsterProfiles.Count}");
        if (cfg.RareAffixScaling.Enabled)
            parts.Add($"AffixScaling({cfg.RareAffixScaling.MinAffixes}+, +{cfg.RareAffixScaling.IiqPerAffix * 100:0.#}%IIQ/aff)");
        if (!cfg.Chests.IsDefault)
        {
            var chParts = new List<string>(6);
            if (Math.Abs(cfg.Chests.ChestMultiplier - 1.0) > 1e-6) chParts.Add($"Chest×{cfg.Chests.ChestMultiplier:0.##}");
            if (Math.Abs(cfg.Chests.StrongboxMultiplier - 1.0) > 1e-6) chParts.Add($"Box×{cfg.Chests.StrongboxMultiplier:0.##}");
            if (Math.Abs(cfg.Chests.VaalVesselMultiplier - 1.0) > 1e-6) chParts.Add($"Vaal×{cfg.Chests.VaalVesselMultiplier:0.##}");
            if (Math.Abs(cfg.Chests.SmugglersCacheMultiplier - 1.0) > 1e-6) chParts.Add($"Smuggler×{cfg.Chests.SmugglersCacheMultiplier:0.##}");
            if (Math.Abs(cfg.Chests.HeistChestMultiplier - 1.0) > 1e-6) chParts.Add($"Heist×{cfg.Chests.HeistChestMultiplier:0.##}");
            if (Math.Abs(cfg.Chests.LeagueChestMultiplier - 1.0) > 1e-6) chParts.Add($"League×{cfg.Chests.LeagueChestMultiplier:0.##}");
            if (chParts.Count > 0) parts.Add($"Chests({string.Join(", ", chParts)})");
        }
        if (!cfg.TierBoosts.IsDefault)
            parts.Add("TierBoosts=ON");
        if (cfg.ItemWeights.Count > 0)
            parts.Add($"Items={cfg.ItemWeights.Count}");
        if (cfg.UniqueWeights.Count > 0)
            parts.Add($"Uniques={cfg.UniqueWeights.Count}");
        if (cfg.SmartIdentify is { Enabled: true } si)
            parts.Add($"SmartIdentify=ON(+{si.MinUpgradePct}%, lvl {si.MinAreaLevel}+)");

        return "[balance-studio] Loot & Weights: " + string.Join("; ", parts);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _state.LootChanged -= OnLootStateChanged;
        _registered = false;
        foreach (var sub in _subs)
        {
            try { sub.Dispose(); } catch { }
        }
        _subs.Clear();
        if (_tierPicksDelegate is not null && ReferenceEquals(ItemDrops.TierPicksHook, _tierPicksDelegate))
            ItemDrops.TierPicksHook = null;
        _tierPicksDelegate = null;
        _settingsCoordinator?.ClearLayer("loot");
        BossLoot.Dispose();
        lock (_overlayLock)
        {
            _dropPoolOverlayHandle?.Dispose();
            _dropPoolOverlayHandle = null;
        }
    }
}
