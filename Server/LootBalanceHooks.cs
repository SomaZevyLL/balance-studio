using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class LootBalanceHooks : IDisposable
{
    static readonly string[] LeagueVarietyMarkers =
    [
        "LeagueBreach", "LeagueLegion", "LeagueHarvest", "LeagueDelirium",
        "LeagueBlight", "LeagueExpedition", "LeagueAbyss", "LeagueBeyond",
        "LeagueHarbinger", "LeagueRitual", "LeagueUltimatum", "LeagueSettlers",
        "LeagueSanctum", "LeagueDeepwater", "LeagueIncursion", "LeagueBestiary",
        "LeagueSyndicate", "LeagueBetrayal", "LeagueHeist", "LeagueAffliction",
    ];

    internal BossLootEngine BossLoot { get; }
    readonly BalanceStudioState _state;
    readonly LootCatalogBridge _catalog;
    readonly UniqueCatalogBridge _uniqueCatalog;
    readonly Action<string> _log;
    readonly object _overlayLock = new();
    IDisposable? _dropPoolOverlayHandle;
    string _ownerId = "";

    public LootBalanceHooks(
        BalanceStudioState state,
        LootCatalogBridge catalog,
        UniqueCatalogBridge uniqueCatalog,
        Action<string> log)
    {
        _state = state;
        BossLoot = new(state, log, this);
        _catalog = catalog;
        _uniqueCatalog = uniqueCatalog;
        _log = log;
    }

    public void Register(string ownerId)
    {
        _ownerId = ownerId;
        GameEvents.Drops.Add(ownerId, OnDrops);
        GameEvents.ChestDrops.Add(ownerId, OnChestDrops);
        GameEvents.GroundItemPreparing.Add(ownerId, OnGroundItemPreparing);
        GameEvents.GroundItemClaiming.Add(ownerId, OnGroundItemClaiming);
        SyncSourceOverlays();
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

    internal readonly record struct Rates(double Quantity, double Rarity, double Gold, double Maps);

    void OnDrops(DropRoll drops)
    {
        var cfg = _state.Current.Loot;
        if (cfg.IsEmpty) return;
        var source = Classify(drops, out var monster);
        double danger = DangerMultiplier(cfg.RareAffixScaling, monster);
        var rates = Apply(cfg, source, drops.Weights, danger);
        drops.Quantity *= rates.Quantity;
        drops.Rarity *= rates.Rarity;
        drops.Gold *= rates.Gold;
        drops.MapRelated *= rates.Maps;

        // Boss tables bypass the ordinary picker. Apply explicit exclusions to the final drop list too.
        if (Blocks(cfg).Any)
        {
            var ctx = drops.Context ?? DropContext.MonsterKill(source.Rarity, source.IsBoss);
            drops.AddTransform(list => FilterBlocked(list, cfg, ctx, ExcitingCatalogs.For(drops.Player), Game.AreaRng(drops.Player)));
        }
    }

    internal Rates Apply(LootBalanceConfig cfg, Source source, DropWeights w, double danger = 1, bool preview = false)
    {
        var g = cfg.Global;
        double quantity = g.Quantity, rarity = g.Rarity, gold = g.Gold, maps = g.Maps;
        var cat = cfg.Categories;
        w.Currency *= cat.Currency;
        w.Gems *= cat.Gems;
        w.Flasks *= cat.Flasks;
        w.Equipment *= cat.Equipment;
        w.Cards *= cat.Cards;
        w.Scarabs *= cat.Scarabs;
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
        return new(quantity * danger, rarity * danger, gold, maps);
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

    bool BlockedUnique(LootBalanceConfig cfg, string name, string baseId, DropContext? ctx)
    {
        var weights = cfg.UniqueWeights.GetValueOrDefault(UniqueCatalogBridge.MakeKey(name, baseId));
        return weights?.GlobalFactor == 0 || (weights != null && ctx is { } source && Blocked(weights, source))
            || LootCatalogBridge.TierMult("unique", _catalog.StockUniqueWeight(name), cfg.TierBoosts) == 0;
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

    internal static bool Blocked(UniqueSourceWeights weights, DropContext ctx) => ctx.Source switch
    {
        DropSourceMask.Strongbox => weights.StrongboxFactor == 0,
        DropSourceMask.Container => weights.ContainerFactor == 0,
        DropSourceMask.MonsterKill => weights.MonsterKillFactor == 0 && (weights.MonsterRarity switch
        {
            "boss" => ctx.IsBoss,
            "unique_boss" => ctx.IsBoss || ctx.MonsterRarity == MonsterRarity.Unique,
            "rare_up" => ctx.IsBoss || ctx.MonsterRarity is MonsterRarity.Rare or MonsterRarity.Unique,
            _ => true,
        }),
        _ => false,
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
            if (IsPinnacleBoss(variety, area))
                boss = Math.Max(roll.Monster.Level, m?.Level ?? 0) >= 85 || area == "MapAtziri2" ? "uber_boss" : "pinnacle_boss";
            else if (AtlasKeystoneMechanics.IsMapBoss(roll.Player, roll.Monster))
                boss = "map_boss";
            isBoss = boss is not null || m?.Variety?.BossHealthBar == true;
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

    internal static double ChestMultiplier(ChestLootConfig cfg, string kind) => kind switch
    {
        "strongbox" or "corrupted strongbox" => cfg.StrongboxMultiplier,
        "vaal_vessel" => cfg.VaalVesselMultiplier,
        _ => cfg.ChestMultiplier,
    };

    void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (drops.Count == 0) return;
        var snapshot = _state.Current;
        var cfg = snapshot.Loot;
        var campaign = snapshot.Difficulty.Campaign;
        double acts = campaign.Enabled && campaign.ActsLootQuantityMultiplier != 1 && CampaignProgressionEngine.IsCampaignArea(player)
            ? campaign.ActsLootQuantityMultiplier : 1;
        double chest = ChestMultiplier(cfg.Chests, kind);
        if (chest != 1 || acts != 1) ScaleChest(drops, chest, acts, Game.AreaRng(player));
        // Disabled slots must consume the same share of the extra-copy budget.
        if (Blocks(cfg).Any)
            FilterBlocked(drops, cfg, kind is "strongbox" or "corrupted strongbox"
                ? DropContext.Strongbox() : DropContext.Container(), ExcitingCatalogs.For(player), Game.AreaRng(player));
    }

    internal const int MaxChestExtras = 64;

    internal static void ScaleChest(List<ItemDrops.Drop> drops, double chest, double acts, Random rng)
    {
        double mult = Math.Min(20, chest * acts);
        if (mult == 1 || drops.Count == 0) return;
        if (mult <= 0)
        {
            drops.Clear();
            return;
        }

        if (mult < 1.0)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
                if (rng.NextDouble() > mult) drops.RemoveAt(i);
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
                drops.Add(d with { Item = d.Item with { } });
                budget--;
            }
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
            parts.Add($"Global(IIQ×{cfg.Global.Quantity:0.##}, IIR×{cfg.Global.Rarity:0.##}, Gold×{cfg.Global.Gold:0.##}, Maps×{cfg.Global.Maps:0.##})");
        if (!cfg.Categories.IsDefault)
            parts.Add($"Cat(Cur×{cfg.Categories.Currency:0.##}, Gem×{cfg.Categories.Gems:0.##}, Flk×{cfg.Categories.Flasks:0.##}, Eq×{cfg.Categories.Equipment:0.##}, Card×{cfg.Categories.Cards:0.##}, Scb×{cfg.Categories.Scarabs:0.##})");
        if (cfg.MonsterProfiles.Count > 0)
            parts.Add($"MonsterProfiles={cfg.MonsterProfiles.Count}");
        if (cfg.RareAffixScaling.Enabled)
            parts.Add($"AffixScaling({cfg.RareAffixScaling.MinAffixes}+, +{cfg.RareAffixScaling.IiqPerAffix * 100:0.#}%IIQ/aff)");
        if (!cfg.Chests.IsDefault)
            parts.Add($"Chests(Box×{cfg.Chests.StrongboxMultiplier:0.##}, Chest×{cfg.Chests.ChestMultiplier:0.##})");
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
        BossLoot.Dispose();
        lock (_overlayLock)
        {
            _dropPoolOverlayHandle?.Dispose();
            _dropPoolOverlayHandle = null;
        }
    }
}
