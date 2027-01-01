using System.Diagnostics;
using GameServer.Core;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace BalanceStudio;

internal sealed record LootSimulationRequest
{
    public string Source { get; init; } = "rare";
    public string? Boss { get; init; }
    public string? AreaId { get; init; }
    public string? DangerMod { get; init; }
    public int AreaLevel { get; init; } = 83;
    public int MapTier { get; init; } = 16;
    public int CharacterLevel { get; init; } = 90;
    public int Affixes { get; init; } = 4;
    public int PlayerQuantity { get; init; }
    public int PlayerRarity { get; init; }
    public int AreaQuantity { get; init; }
    public int AreaRarity { get; init; }
    public int Rolls { get; init; } = 50;
    public int? Seed { get; init; }
    public AwakenedDropConfig? AwakenedDraft { get; init; }
    internal AwakenedDropConfig ResolveAwakened(AwakenedDropConfig saved) =>
        AwakenedDraft is null ? saved : BalanceStudioState.NormalizeAwakened(AwakenedDraft);

    public AfflictionConfig? AfflictionDraft { get; init; }
    public LootBalanceConfig? LootDraft { get; init; }
    public ExcitingBalanceConfig? ExcitingDraft { get; init; }
    public Dictionary<string, double>? ItemDrafts { get; init; }
    public Dictionary<string, UniqueSourceWeights>? UniqueDrafts { get; init; }

    internal AfflictionConfig ResolveAffliction(AfflictionConfig saved, bool external) =>
        external ? saved : AfflictionDraft ?? saved;

    static bool Factor(double? n) => n is null or (>= 0 and <= 1_000_000);
    internal static bool ValidUnique(UniqueSourceWeights? w) => w is not null
        && w.MonsterRarity is "any" or "rare_up" or "unique_boss" or "boss"
        && Factor(w.GlobalFactor) && Factor(w.MonsterKillFactor) && Factor(w.StrongboxFactor) && Factor(w.ContainerFactor);

    public bool Valid => (Array.IndexOf(LootBalanceConfig.ProfileKeys, Source) >= 0
            || Source is "chest" or "rich_chest" or "strongbox" or "vaal_vessel")
        && Boss is null or "" or "maven" or "shaper" or "elder" or "sirus" or "exarch" or "eater"
        && AreaId is not { Length: > 160 } && DangerMod is not { Length: > 160 }
        && AreaLevel is >= 1 and <= 100 && MapTier is >= 0 and <= 17
        && CharacterLevel is >= 1 and <= 120 && Affixes is >= 0 and <= 12
        && PlayerQuantity is >= 0 and <= 1000 && PlayerRarity is >= 0 and <= 5000
        && AreaQuantity is >= 0 and <= 1000 && AreaRarity is >= 0 and <= 5000
        && Rolls is >= 1 and <= 1000 && Seed is null or >= 0
        && AfflictionDraft is not { InRange: false }
        && UniqueDrafts is not { Count: > 2500 }
        && (UniqueDrafts is null || UniqueDrafts.Values.All(ValidUnique))
        && ItemDrafts is not { Count: > 2500 }
        && (ItemDrafts is null || ItemDrafts.All(kv => kv.Value is >= 0 and <= 1_000_000));
}

/// <summary>
/// Solo Standard drops from a snapshot. No Player, GameEvents, world placement, chat, progress or save hooks.
/// Unique-weight drafts use request-local catalogs. All rolls use the core picker.
/// </summary>
internal sealed class LootSimulation(LootBalanceHooks hooks, LootCatalogBridge catalog, GemCatalogBridge gems, IdolSystemService idols, SynthesisEngine synthesis)
{
    readonly ExcitingEngine _smart = new();
    const int MaxDrops = 20000;

    internal static LootBalanceHooks.Source Profile(string source, int affixes)
    {
        var rarity = source switch
        {
            "normal" => MonsterRarity.Normal,
            "magic" or "chest" => MonsterRarity.Magic,
            "unique" or "rogue_exile" or "map_boss" or "pinnacle_boss" or "uber_boss" => MonsterRarity.Unique,
            _ => MonsterRarity.Rare,
        };
        string? boss = source is "map_boss" or "pinnacle_boss" or "uber_boss" ? source : null;
        return new(rarity, boss, source == "rogue_exile", source == "essence", source == "tormented",
            source == "league", rarity == MonsterRarity.Rare ? affixes : 0, boss is not null);
    }

    static string? BossVariety(string? name) => name switch
    {
        "maven" => AwakenedDropHooks.MavenBrainVariety,
        "shaper" => "Metadata/Monsters/AtlasBosses/TheShaperBoss",
        "elder" => "Metadata/Monsters/AtlasBosses/TheElder/TheElder",
        "sirus" => "Metadata/Monsters/AtlasExiles/AtlasExile5",
        "exarch" => "Metadata/Monsters/AtlasInvaders/CleansingMonsters/CleansingBoss",
        "eater" => "Metadata/Monsters/AtlasInvaders/ConsumeMonsters/ConsumeBoss",
        _ => null,
    };

    LootBalanceConfig PreviewConfig(LootSimulationRequest req, LootBalanceConfig active)
    {
        if (req.LootDraft is null && req.ItemDrafts is not { Count: > 0 } && req.UniqueDrafts is not { Count: > 0 }) return active;
        var draft = req.LootDraft ?? active;
        var items = new Dictionary<string, double>(active.ItemWeights, StringComparer.Ordinal);
        if (req.ItemDrafts is not null)
            foreach (var (id, value) in req.ItemDrafts)
                if (catalog.ItemById(id) is not null) items[id] = value;
        var uniques = new Dictionary<string, UniqueSourceWeights>(active.UniqueWeights, StringComparer.OrdinalIgnoreCase);
        if (req.UniqueDrafts is not null)
            foreach (var (key, factors) in req.UniqueDrafts)
                if (catalog.UniqueByKey(key) is { } entry) uniques[entry.Key] = factors;
        return BalanceStudioState.NormalizeLoot(draft with { ItemWeights = items, UniqueWeights = uniques });
    }

    internal static bool WithinBudget(int rolls, MonsterRarity rarity, double quantity, int tier, DropWeights weights)
    {
        // Bound work before entering ItemDrops.Roll, including independent scarab and card loops.
        double baseChance = Math.Max(0, SystemSettings.Default.DropNormalChancePct / 100.0);
        double sides = tier == 0 ? 0 : ItemDrops.NoRarityDropShare(rarity) * (
            Math.Clamp(SystemSettings.Default.Get("drop_scarab_chance_pct"), 0, 100) * weights.Scarabs
            + Math.Clamp(SystemSettings.Default.Get("drop_card_chance_pct"), 0, 100) * weights.Cards) / 100.0;
        double work = rolls * quantity * ItemDrops.InnateQuantity(rarity) * (Math.Max(0.1, baseChance) + sides);
        return double.IsFinite(work) && work <= MaxDrops && quantity <= 500;
    }

    internal static object TooLarge() => new { Ok = false, Code = "simulation_limit" };

    static bool? ExternalCharmPlan()
    {
        var host = Program.ServerMods;
        try
        {
            var schema = ModSettings.Parse(File.ReadAllText(Path.Combine(host.Folder, "afflictionrelics", "settings.json")));
            string path = Path.Combine(host.SettingsFolder, "afflictionrelics.json");
            var values = ModSettings.Merge(schema, File.Exists(path) ? File.ReadAllText(path) : null, _ => { });
            return values["enableCharms"]?.GetValue<bool>() == true
                ? values["charmTwoModifiers"]?.GetValue<bool>() ?? true : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException)
        {
            return null; // Never substitute Studio settings when external settings are unavailable.
        }
    }

    internal static DropWeights PreviewWeights(LootBalanceHooks hooks, LootBalanceConfig cfg,
        LootBalanceHooks.Source source, out LootBalanceHooks.Rates rates, double danger = 1, bool preview = true)
    {
        var weights = new DropWeights();
        rates = hooks.Apply(cfg, source, weights, danger, preview);
        return weights;
    }

    public object Run(LootSimulationRequest req, BalanceSnapshot snapshot, long version,
        List<FilterDrop>? sample = null, bool readExternalSettings = true)
    {
        var sw = Stopwatch.StartNew();
        var cfg = PreviewConfig(req, snapshot.Loot);
        bool external = AfflictionEngine.External;
        var aw = req.ResolveAwakened(snapshot.Awakened);
        var relics = req.ResolveAffliction(snapshot.Affliction, external);
        // The external mod publishes the drop entries itself. The simulation does not run its
        // GameEvents transforms, so only read its magic affix plan, once per request.
        bool? charmPlan = external ? (readExternalSettings ? ExternalCharmPlan() : null)
            : relics.Enabled && relics.EnableCharms ? relics.CharmTwoModifiers : null;
        var smart = req.ExcitingDraft is null ? snapshot.Exciting : BalanceStudioState.NormalizeExciting(req.ExcitingDraft);
        var league = ServerLeagues.Resolve(null, LeagueCatalog.Standard, LeagueCatalog.Startup);
        var rules = league.Rules;
        var source = Profile(req.Source, req.Affixes);
        bool chest = req.Source is "chest" or "rich_chest" or "strongbox" or "vaal_vessel";
        bool strongbox = req.Source == "strongbox", vessel = req.Source == "vaal_vessel";
        bool pinnacle = source.Boss is "pinnacle_boss" or "uber_boss";
        bool uber = source.Boss == "uber_boss";
        string? bossId = pinnacle ? BossVariety(req.Boss) : null;
        string? area = string.IsNullOrWhiteSpace(req.AreaId) ? null : req.AreaId.Trim();
        int level = req.AreaLevel;
        int tier = req.MapTier;
        // Model a solo Atlas run. Only catalogue area IDs qualify as Nightmare.
        var run = tier > 0 && !pinnacle
            ? new MapDevice.Run("Preview", new MapDevice.MapArea(0, area ?? "", "", tier)
                { Level = level, IsMapArea = true }, MapMods.None) { Atlas = true }
            : null;
        bool idolEligible = !chest && idols.CanDropInContext(snapshot.Idols, run, level);
        int seed = req.Seed ?? Random.Shared.Next();
        var rng = new Random(seed);
        var ctx = strongbox ? DropContext.Strongbox(area, leagueId: league.Id)
            : chest ? DropContext.Container(area, leagueId: league.Id)
            : DropContext.MonsterKill(source.Rarity, source.IsBoss, bossId, area, leagueId: league.Id);

        double danger = !chest && !string.IsNullOrWhiteSpace(req.DangerMod)
            ? LootBalanceHooks.MatchDanger(cfg.RareAffixScaling, req.DangerMod.Trim(), "") : 1;
        var rates = new LootBalanceHooks.Rates(1, 1, 1, 1);
        var weights = chest ? new DropWeights() :
            PreviewWeights(hooks, cfg, source, out rates, danger, preview: !ReferenceEquals(cfg, snapshot.Loot));
        var campaign = snapshot.Difficulty.Campaign;
        bool acts = campaign.Enabled && tier == 0 && source.Boss is null
            && (area is null || CampaignProgressionEngine.IsActAreaId(area));
        double actsQuantity = acts ? campaign.ActsLootQuantityMultiplier : 1;
        double actsRarity = acts ? campaign.ActsLootRarityMultiplier : 1;
        var loot = LootModifiers.Neutral with
        {
            RawPlayerIiqPct = chest ? 0 : req.PlayerQuantity,
            RawPlayerIirPct = chest ? 0 : req.PlayerRarity,
            AreaIiqPct = req.AreaQuantity + cfg.Global.AreaIiqBonusPct,
            AreaIirPct = req.AreaRarity + cfg.Global.AreaIirBonusPct,
        };
        double qtyFactor = rates.Quantity * (chest ? 1 : actsQuantity);
        double quantity = rules.ItemDropMultiplier * qtyFactor * loot.MonsterQuantityWithPartyFactor;
        double goldQuantity = (cfg.Global.GoldUsesGlobalQuantity ? rates.Quantity : rates.SourceQuantity) * actsQuantity;
        var plan = chest ? default : LootBalanceHooks.Budget(source.Rarity, quantity, cfg.Global.MaxRandomDropsPerKill,
            weights, DropCategoryMultipliers.Neutral, tier > 0, penalty: ItemDrops.DropPenaltyMultiplier(req.CharacterLevel, level), boss: source.IsBoss);
        if (!chest && plan.Limited)
        {
            qtyFactor *= quantity > 0 ? plan.Quantity / quantity : 0;
            quantity = plan.Quantity;
        }
        double rarityFactor = rates.Rarity * (chest ? 1 : actsRarity);
        double rarity = rules.EquipmentRarityMultiplier * rarityFactor;
        double gold = rules.GoldMultiplier * SystemSettings.Default.GoldDropMultiplier * rates.Gold;
        int iir = chest ? loot.ContainerIncreasedRarityPct() : loot.MonsterIncreasedRarityPct;
        int goldIir = (int)Math.Clamp(Math.Round(((1 + loot.EffectivePlayerIirPct / 100) * loot.AreaRarityFactor
            * rarityFactor - 1) * 100), -100, int.MaxValue);
        double mapFactor = rates.Maps * (tier > 0 || chest ? loot.AreaQuantityFactor : 1);
        double smartFactor = chest ? ExcitingHooks.ChestMultiplier(smart.Scaling, req.Source) : source.Exciting(smart.Scaling);
        double chestFactor = chest ? LootBalanceHooks.ChestMultiplier(cfg.Chests, req.Source) : 1;

        if (!WithinBudget(req.Rolls, source.Rarity, quantity * Math.Max(1, chestFactor)
            * (chest ? Math.Max(1, actsQuantity) : 1) * (vessel ? 4 : 1), chest ? 0 : tier, weights)
            || strongbox && req.Rolls * quantity * 5 * Math.Max(1, chestFactor * actsQuantity) > MaxDrops)
            return TooLarge();

        using var preview = new LootPreviewCatalog();
        if (preview.Build(hooks, catalog, snapshot.Loot, cfg, snapshot.Affliction, relics, external) is not { } catalogs)
            return new { Ok = false, Code = "simulation_catalog" };
        var drops = catalogs.Drops;
        var ind = LootBalanceHooks.EffectiveIndependent(cfg);
        var synth = snapshot.Crafting.Synthesis;
        double synthChance = chest
            ? (strongbox ? synth.Sources.StrongboxPct : synth.Sources.ChestPct)
            : SynthesisEngine.MonsterChance(source.Rarity, source.Boss == "map_boss", bossId ?? "", area ?? "", synth.Sources);
        var summary = new Summary();
        var batch = new List<ItemDrops.Drop>();
        int simItemLevel = chest ? level : Math.Clamp(level + ItemDrops.ItemLevelBonus(source.Rarity), 1, 100);
        var simBaseChances = ItemDrops.RarityChances(chest ? MonsterRarity.Rare : source.Rarity);
        for (int n = 0; n < req.Rolls; n++)
        {
            if (sw.Elapsed.TotalSeconds > 10) return TooLarge();
            batch.Clear();
            if (chest) RollChest();
            else RollMonster();
            if (charmPlan is bool two)
                AfflictionEngine.MakeCharmsMagic(batch, catalogs.Rolls, rng, two);
            if (chest)
            {
                LootBalanceHooks.ScaleChest(batch, chestFactor, actsQuantity, rng);
            }
            if (!ind.IsDefault)
                LootBalanceHooks.ApplyIndependentMultipliers(batch, ind, drops, catalogs.Uniques,
                    level, simItemLevel, inMap: tier > 0 || level >= 68, increasedRarity: iir,
                    rarityMultiplier: rarity, baseChances: simBaseChances, ctx: ctx,
                    weights: chest ? null : weights, rng: rng,
                    applyCurrency: chest, applyCardsAndScarabs: chest, maxEntries: chest ? int.MaxValue : cfg.Global.MaxRandomDropsPerKill);
            if (!chest) LootBalanceHooks.LimitGold(batch, cfg.Global.MaxGoldPerKill);
            if (cfg.Categories.Flasks <= 0 || cfg.Categories.HasFlaskSubFilter)
                LootBalanceHooks.FilterFlaskSubPools(batch, cfg.Categories, rng);
            hooks.FilterBlocked(batch, cfg, ctx, catalogs, rng);
            if (summary.Stacks + batch.Count > MaxDrops) return TooLarge();
            if (batch.Count > 0) summary.Hits++;
            if (synth.Enabled && level >= synth.MinAreaLevel)
                for (int i = 0; i < batch.Count; i++)
                {
                    var drop = batch[i];
                    var updated = synthesis.RollDrop(catalogs.Items, catalogs.Rolls, drop.Item, synth, synthChance, rng);
                    if (!ReferenceEquals(updated, drop.Item)) batch[i] = drop with { Item = updated };
                }
            foreach (var d in batch)
            {
                var item = d.Item;
                string effects = item.Synthesised ? "Synthesis" : "";
                if (smart.HasItemEffects)
                {
                    var outcome = _smart.ProcessItem(catalogs, item, smart, smartFactor, rng, null);
                    item = outcome.Item;
                    if (outcome.Effects.Count > 0)
                        effects = (effects.Length == 0 ? "" : effects + " · ") + string.Join(" · ", outcome.Effects);
                }
                summary.Add(d.Type, item, effects, catalogs.Uniques);
                if (sample is {Count:<250})
                    sample.Add(new(d.Type.Name,GameServer.Core.ClientTables.TableOrNull("ItemClasses")?.Row(d.Type.ClassRow)?.Get("Name") as string ?? d.Type.Class,item.Rarity.ToString(),item.ItemLevel,level,d.Type.DropLevel,
                        item.Sockets.Count,item.Links is {Count:>0} links ? links.Max() : item.Sockets.Count>0 ? 1 : 0,item.Quality,item.Corrupted,
                        item.FracturedCount>0,item.Synthesised,Math.Max(1,(int)item.StackSize),d.Type.Class is "Map" or "MapKey" ? Program.Items?.MapStock.FirstOrDefault(m=>m.Type.Id==d.Type.Id)?.Tier ?? 0 : 0));
            }
        }
        return new
        {
            Ok = true, Version = version, Seed = seed, Rolls = req.Rolls, req.Source,
            AfflictionExternal = external,
            Draft = req.AwakenedDraft is not null || (!external && req.AfflictionDraft is not null) || req.LootDraft is not null || req.ExcitingDraft is not null || req.ItemDrafts?.Count > 0 || req.UniqueDrafts?.Count > 0,
            Effective = new
            {
                Quantity = quantity * chestFactor * (chest ? actsQuantity : 1), Rarity = rarity, Iir = iir,
                IdolEligible = idolEligible, Nightmare = idols.IsNightmareRun(run), Stage = "beforeGround",
                Smart = smartFactor, SmartEnabled = smart.HasItemEffects, Danger = danger, Maps = mapFactor,
                Cards = weights.Cards, Scarabs = weights.Scarabs, Gold = chest ? gold : gold * goldQuantity * loot.MonsterQuantityFactor,
                RollBudget = plan, cfg.Global.MaxGoldPerKill, cfg.Global.GoldUsesGlobalQuantity,
                IndependentMultipliers = ind,
                Penalty = strongbox ? 1 : ItemDrops.DropPenaltyMultiplier(req.CharacterLevel, level),
            },
            Summary = new { summary.Stacks, summary.Hits, summary.Currency, summary.Gold, summary.Uniques, summary.Enhanced,
                summary.Cards, summary.Scarabs, summary.Maps, summary.Gems, summary.Rares, summary.Idols, summary.Charms, summary.Twwt },
            Items = summary.Rows(),
        };

        void RollMonster()
        {
            if (bossId is not null)
                batch.AddRange(drops.BossDrops(bossId, level, rng, isUber: uber));
            batch.AddRange(drops.Roll(level, source.Rarity, rng, iir, quantity, rarity, tier, null, area,
                characterLevel: req.CharacterLevel, areaLevel: level, weights: weights, context: ctx));
            if (drops.Map(level, source.Rarity, tier, rng, chanceFactor: mapFactor) is { } map) batch.Add(map);
            if (drops.Gold(level, source.Rarity, rng, gold, goldIir, loot.MonsterQuantityFactor * goldQuantity) is { } coins)
                batch.Add(coins);
            if (!external && quantity > 0)
            {
                var (charm, jewel) = AfflictionEngine.Chances(relics, source.Rarity, source.Boss == "map_boss", level);
                if (charm > 0 && rng.NextDouble() < charm &&
                    AfflictionEngine.RollCharm(catalogs.Items, catalogs.Rolls, level, relics, rng) is { } rolled &&
                    catalogs.Items.ByHash(rolled.TypeHash) is { } charmType)
                    batch.Add(new(rolled, charmType));
                if (jewel > 0 && rng.NextDouble() < jewel &&
                    AfflictionEngine.RollJewel(catalogs.Uniques, level, rng) is { } gem &&
                    catalogs.Items.ByHash(gem.TypeHash) is { } gemType)
                    batch.Add(new(gem, gemType));
            }
            // The idol hook runs before monster IIQ/IIR and campaign bonuses. A tiered
            // map is the simulator's Atlas context, separate from pinnacle encounters.
            if (idolEligible)
            {
                int count = IdolSystemService.RollCount(snapshot.Idols, source.Rarity, 1, rng);
                int ilvl = IdolSystemService.DropLevel(level, source.Rarity);
                for (int i = 0; i < count; i++)
                    if (idols.RollDroppedIdol(ilvl, 1, snapshot.Idols, rng, areaLevel: level) is { } idol
                        && catalogs.Items.ByHash(idol.TypeHash) is { } type)
                        batch.Add(new(idol, type));
            }
            if (!aw.DropsEnabled) return;
            if (bossId == AwakenedDropHooks.MavenBrainVariety)
            {
                RollGem(false, uber ? aw.UberMavenChancePct : aw.NormalMavenChancePct);
                RollGem(true, uber ? aw.ExceptionalUberMavenChancePct : aw.ExceptionalAllowNormalMaven ? aw.ExceptionalNormalMavenChancePct : 0);
            }
            else if (source.Boss == "map_boss" && aw.RegularAtlasBossesEnabled)
                RollGem(false, aw.RegularAtlasBossChancePct);
        }

        void RollGem(bool exceptional, double chance)
        {
            if (AwakenedDropHooks.Pick(gems.Awakened, aw, exceptional, chance, rng) is not { } gem) return;
            var item = gems.CreateGemItem(gem, 1, 0);
            if (catalogs.Items.ByHash(item.TypeHash) is { } type) batch.Add(new(item, type));
        }

        void RollChest()
        {
            if (strongbox)
            {
                // General strongbox without affixes, five ordinary slots, with area IIQ and stochastic rounding.
                double scaled = quantity * 5;
                int count = Math.Max(1, (int)scaled + (rng.NextDouble() < scaled - Math.Floor(scaled) ? 1 : 0));
                batch.AddRange(drops.Container(level, count, iir, rng, null, ctx, out _, rarity));
                return;
            }
            int passes = vessel ? rng.Next(2, 5) : 1;
            for (int i = 0; i < passes; i++)
                batch.AddRange(drops.Roll(level, source.Rarity, rng, iir + (vessel ? 100 : 0), quantity, rarity,
                    0, null, area, characterLevel: req.CharacterLevel, areaLevel: level, context: ctx));
            if (vessel)
            {
                // Ordinary corrupted item pool only. Encounter-specific fragments and gems use player state.
                for (int i = 0; i < batch.Count; i++)
                    if (batch[i].Type.Components.Contains("Mods"))
                        batch[i] = batch[i] with { Item = batch[i].Item with { Corrupted = true } };
            }
            else if (level >= LootConstants.Get("campaign_chest.map_min_level", 58)
                && drops.Map(level, source.Rarity, 0, rng, chanceFactor: mapFactor) is { } map) batch.Add(map);
            if (req.Source == "chest" && rng.Next(100) >= LootConstants.Get("campaign_chest.standard.gold_chance_pct", 60)) return;
            double goldMult = vessel ? 1 : req.Source == "chest"
                ? LootConstants.Get("campaign_chest.standard.gold_multiplier", 0.6)
                : LootConstants.Get("campaign_chest.rich.gold_multiplier", 0.8);
            if (drops.Gold(level, source.Rarity, rng, gold * goldMult, iir, loot.AreaQuantityFactor) is { } coins)
                batch.Add(coins);
        }
    }

    sealed record RowKey(string Name, string BaseName, string Kind, string Rarity, int Level, string Effects, bool Corrupted);

    sealed class Summary
    {
        readonly Dictionary<RowKey, (int Count, long Units)> _rows = new();
        public int Stacks, Hits, Uniques, Rares, Enhanced, Cards, Scarabs, Maps, Gems, Idols, Charms, Twwt;
        public long Currency, Gold;

        public void Add(ItemCatalog.BaseType type, Item item, string effects, UniqueCatalog uniques)
        {
            string kind = type.Class switch
            {
                ItemDrops.GoldClass => "gold",
                AfflictionEngine.CharmClass => "charm",
                "AtlasRelic" => "idol",
                _ when IdolCatalogBridge.IsIdolBaseId(type.Id) => "idol",
                "DivinationCard" => "card",
                "Map" or "MapKey" => "map",
                "Active Skill Gem" or "Support Skill Gem" or "ActiveSkillGem" or "SupportSkillGem" => "gem",
                _ when type.Id.Contains("/Scarabs/", StringComparison.Ordinal) => "scarab",
                "StackableCurrency" or "Currency" => "currency",
                _ when type.Id.Contains("/Gems/", StringComparison.Ordinal) => "gem",
                _ when type.Class.EndsWith("Flask", StringComparison.Ordinal) => "flask",
                _ => "equipment",
            };
            var uniqueName = item.Rarity == ItemRarity.Unique ? uniques.NameOf(item) : null;
            string name = string.IsNullOrWhiteSpace(type.Name) ? type.Id : type.Name;
            int units = Math.Max(1, (int)item.StackSize);
            if (uniqueName == AfflictionEngine.TwwtName) { kind = "twwt"; Twwt++; }
            if (kind == "charm") Charms += units;
            Stacks++;
            if (item.Rarity == ItemRarity.Unique) Uniques++;
            if (item.Rarity == ItemRarity.Rare) Rares++;
            if (effects.Length > 0) Enhanced++;
            switch (kind)
            {
                case "currency": Currency += units; break;
                case "gold": Gold += units; break;
                case "card": Cards += units; break;
                case "scarab": Scarabs += units; break;
                case "map": Maps += units; break;
                case "gem": Gems += units; break;
                case "idol": Idols += units; break;
            }
            var key = new RowKey(uniqueName ?? name, uniqueName is null ? "" : name, kind, item.Rarity.ToString(),
                item.ItemLevel, effects, item.Corrupted);
            var prev = _rows.GetValueOrDefault(key);
            _rows[key] = (prev.Count + 1, prev.Units + units);
        }

        public object[] Rows() => _rows.OrderByDescending(kv => kv.Key.Rarity == "Unique")
            .ThenByDescending(kv => kv.Key.Effects.Length > 0).ThenByDescending(kv => kv.Value.Units)
            .ThenBy(kv => kv.Key.Name, StringComparer.Ordinal)
            .Select(kv => (object)new { kv.Key.Name, kv.Key.BaseName, kv.Key.Kind, kv.Key.Rarity,
                kv.Key.Level, kv.Key.Effects, kv.Key.Corrupted, kv.Value.Count, kv.Value.Units }).ToArray();
    }
}
