using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed class BalanceStudioMod : IMod, IDisposable
{
    WebEditorServer? _server;
    AccessHooks? _accessHooks;
    UniqueBalanceHooks? _uniqueHooks;
    AwakenedDropHooks? _awakenedDrops;
    IdolBalanceHooks? _idolHooks;
    IdolSystemService? _idolSystem;
    LootBalanceHooks? _lootHooks;
    FullStackDropsEngine? _fullStackDrops;
    LootAntiClutterEngine? _antiClutter;
    SmartIdentifyEngine? _smartIdentify;
    ExcitingHooks? _excitingHooks;
    AffixTierWindowEngine? _affixTierWindow;
    PerfectRollsEngine? _perfectRolls;
    GambaHooks? _gambaHooks;
    CosmeticsDropsEngine? _cosmeticsDrops;
    PetAutoLootEngine? _petAutoLoot;
    ModCatalogBridge? _modBridge;
    CraftingPoolsEngine? _craftingEngine;
    ClassicHarvestEngine? _classicHarvest;
    VaalCorruptionEngine? _vaalEngine;
    SynthesisEngine? _synthEngine;
    SystemSettingsCoordinator? _settingsCoordinator;
    LeagueMechanicsEngine? _leaguesEngine;
    WombgiftDropEngine? _wombgiftEngine;
    DeepwaterSulphurEngine? _deepwaterSulphurEngine;
    MonsterDifficultyEngine? _monsterDifficultyEngine;
    CampaignProgressionEngine? _campaignEngine;
    PlayerTelemetryService? _telemetryService;
    ChallengesEngine? _challengesEngine;
    LadderService? _ladderService;
    SkipCampaignService? _skipCampaign;
    AutoLevelGemsEngine? _autoLevelGems;
    Act4SoftlockFixEngine? _act4SoftlockFix;
    NaturalMapTierDropsEngine? _naturalMapTierDrops;
    ConvenienceService? _convenience;
    ThirdRingSlotEngine? _ring3;
    PlayerVisualRules? _visualRules;
    ChatHubService? _chatHub;
    DropFeedService? _dropFeed;
    DeathRecapService? _deathRecap;
    ModerationService? _moderation;
    CurrencyExchangeEngine? _currencyExchange;
    LabEnchantOrbEngine? _labEnchantOrb;
    CadiroFatedEngine? _cadiroFated;
    MirageRestoredEngine? _mirageRestored;
    V14Engine? _v14Engine;
    ProgressionEngine? _progressionEngine;
    FormulaLabEngine? _formulaLab;
    ModulesEngine? _modulesEngine;
    BackupEngine? _backupEngine;
    ScheduleEngine? _scheduleEngine;
    WavesEngine? _wavesEngine;
    SanctumEngine? _sanctumEngine;
    EncountersEngine? _encountersEngine;
    TempestEngine? _tempestEngine;
    LimitsEngine? _limitsEngine;
    DefenceEngine? _defenceEngine;
    AilmentsEngine? _ailmentsEngine;
    RecoveryEngine? _recoveryEngine;
    ChargesEngine? _chargesEngine;
    FlasksEngine? _flasksEngine;
    SkillCostsEngine? _skillCostsEngine;
    SocketsEngine? _socketsEngine;
    PartyEngine? _partyEngine;
    TattoosEngine? _tattoosEngine;
    VariantsEngine? _variantsEngine;
    SeedsEngine? _seedsEngine;
    CurrencyEngine? _currencyEngine;
    MapOrbsEngine? _mapOrbsEngine;
    RecipesEngine? _recipesEngine;
    RecombinatorPreview? _recombinatorPreview;
    FavouredEngine? _favouredEngine;
    KiracEngine? _kiracEngine;
    ShrineMixEngine? _shrineMixEngine;
    MercenaryEngine? _mercenaryEngine;
    EconomyEngine? _economyEngine;
    CardsEngine? _cardsEngine;

    public void Load(IModContext mod)
    {
        string id = mod.Manifest.Id;
        if (Program.Stats is null || (Program.Stats.Names.Count == 0 && GameServer.Core.ClientTables.Has("Stats")))
            Program.Stats = new();
        var choices = mod.Settings<ModChoices>();
        var catalog = new GemCatalogBridge();
        var formatter = StatDescriptionFormatter.Load();
        var uniqueCatalog = new UniqueCatalogBridge(formatter);
        var idolCatalog = new IdolCatalogBridge(formatter, uniqueCatalog);
        var lootCatalog = new LootCatalogBridge(uniqueCatalog);
        var gambaCatalog = new GambaCatalogBridge(lootCatalog);
        var currencyExchangeCatalog = new CurrencyExchangeCatalogBridge();
        var labEnchantCatalog = new LabEnchantCatalogBridge(formatter);
        var cadiroFatedCatalog = new CadiroFatedCatalogBridge(lootCatalog);
        var uniquePreset = UniqueBalancePresets.Load(mod.Folder, uniqueCatalog, mod.Log);
        var state = new BalanceStudioState(mod.Log, uniquePreset);

        mod.Lifetime.Own(new PassiveTreesEngine(state, mod.Log, id));

        _uniqueHooks = new UniqueBalanceHooks(state, uniqueCatalog, lootCatalog, mod.Log);
        mod.Lifetime.Own(_uniqueHooks);
        _uniqueHooks.Register(id);

        var relics = new AfflictionEngine(state, id, _uniqueHooks);
        mod.Lifetime.Own(relics);
        relics.Register();

        var gemHooks = new GemBalanceHooks(state, catalog);
        mod.Lifetime.Own(gemHooks);
        gemHooks.Register(id);

        _awakenedDrops = new AwakenedDropHooks(state, catalog, mod.Log);
        mod.Lifetime.Own(_awakenedDrops);
        _awakenedDrops.Register(id);

        _idolHooks = new IdolBalanceHooks(state, idolCatalog, mod.Log);
        mod.Lifetime.Own(_idolHooks);
        _idolHooks.Register(id);

        _idolSystem = new IdolSystemService(state, idolCatalog, uniqueCatalog, _idolHooks, mod.Log);
        mod.Lifetime.Own(_idolSystem);
        _idolSystem.Register(id);
        ItemRolls.UseJewelAffixCaps(mod.Lifetime, "AtlasRelic");

        _settingsCoordinator = new SystemSettingsCoordinator(mod.Log);
        mod.Lifetime.Own(_settingsCoordinator);

        _v14Engine = new V14Engine(state, id, mod.Log);
        mod.Lifetime.Own(_v14Engine);
        _v14Engine.Start();
        _v14Engine.Inspect = new InspectEngine();
        mod.Lifetime.Own(_v14Engine.Inspect);
        _v14Engine.Trade = new TradeEngine();
        mod.Lifetime.Own(_v14Engine.Trade);
        _v14Engine.Rates = new RatesEngine();
        mod.Lifetime.Own(_v14Engine.Rates);
        _v14Engine.Deposit = new DepositEngine(id);
        mod.Lifetime.Own(_v14Engine.Deposit);
        _v14Engine.Deposit.StartAffinities(new StashAffinityStore(log: mod.Log), state);

        _lootHooks = new LootBalanceHooks(state, lootCatalog, uniqueCatalog, mod.Log, _settingsCoordinator);
        mod.Lifetime.Own(_lootHooks);

        _fullStackDrops = new FullStackDropsEngine(state, mod.Log);
        mod.Lifetime.Own(_fullStackDrops);
        _fullStackDrops.Register(id);

        _excitingHooks = new ExcitingHooks(state, mod.Log);
        mod.Lifetime.Own(_excitingHooks);

        // Register GambaHooks BEFORE ExcitingHooks so Voidborn Reliquary foil replacements run first and are marked processed.
        _gambaHooks = new GambaHooks(state, gambaCatalog, _excitingHooks, mod.Log, _settingsCoordinator);
        mod.Lifetime.Own(_gambaHooks);
        _gambaHooks.Register(id);
        // Check the final foil replacement before further ground processing.
        mod.Lifetime.Own(_lootHooks.BossLoot);
        _lootHooks.BossLoot.Register(id);
        _lootHooks.Register(id);

        _cosmeticsDrops = new CosmeticsDropsEngine(state, mod.Folder, mod.Log);
        mod.Lifetime.Own(_cosmeticsDrops);
        _cosmeticsDrops.Register(id);

        _antiClutter = new LootAntiClutterEngine(state, _lootHooks, lootCatalog, catalog, _cosmeticsDrops, mod.Log);
        mod.Lifetime.Own(_antiClutter);
        _antiClutter.Register(id);

        _petAutoLoot = new PetAutoLootEngine(state, _cosmeticsDrops, mod.Lifetime, mod.Log, _v14Engine.Deposit);
        mod.Lifetime.Own(_petAutoLoot);
        _petAutoLoot.Register(id);

        _modBridge = new ModCatalogBridge(formatter, mod.Log);
        mod.Lifetime.Own(_modBridge);
        mod.Lifetime.Own(ModRangeCoordinator.Watch(mod.Log));

        _craftingEngine = new CraftingPoolsEngine(state, _modBridge, mod.Log);
        mod.Lifetime.Own(_craftingEngine);
        _craftingEngine.Register(id);

        _classicHarvest = new ClassicHarvestEngine(state, mod.Log);
        mod.Lifetime.Own(_classicHarvest);
        _classicHarvest.Register(id);

        _vaalEngine = new VaalCorruptionEngine(state, _modBridge, mod.Log);
        mod.Lifetime.Own(_vaalEngine);
        _vaalEngine.Register(id);

        _synthEngine = new SynthesisEngine(state, _modBridge, mod.Log);
        mod.Lifetime.Own(_synthEngine);

        _leaguesEngine = new LeagueMechanicsEngine(state, _settingsCoordinator, mod.Log);
        mod.Lifetime.Own(_leaguesEngine);
        _leaguesEngine.Register(id);

        // Register strictly BEFORE DropFeedService so DropFeed sees final surviving & extra Wombgifts
        // and scaled Dead Man's Sulphur hauls without interfering with GroundItemClaiming order.
        _wombgiftEngine = new WombgiftDropEngine(state, mod.Log);
        mod.Lifetime.Own(_wombgiftEngine);
        _wombgiftEngine.Register(id);

        _deepwaterSulphurEngine = new DeepwaterSulphurEngine(state, mod.Log);
        mod.Lifetime.Own(_deepwaterSulphurEngine);
        _deepwaterSulphurEngine.Register(id);

        _monsterDifficultyEngine = new MonsterDifficultyEngine(state, _settingsCoordinator, mod.Log);
        mod.Lifetime.Own(_monsterDifficultyEngine);
        _monsterDifficultyEngine.Register(id);

        _campaignEngine = new CampaignProgressionEngine(state, _settingsCoordinator, mod.Log);
        mod.Lifetime.Own(_campaignEngine);
        _campaignEngine.Register(id);

        var coordinator = _settingsCoordinator;
        state.TreeCheck = (current, next, difficulty) => TreeLockoutGuard.Check(current, next, coordinator, difficulty);
        state.TreeEngine = new TreeMultipliersEngine(state, id, coordinator, mod.Log, state.CheckTreeLifecycle);
        mod.Lifetime.Own(state.TreeEngine);

        _progressionEngine = new ProgressionEngine(state, _settingsCoordinator, _campaignEngine, mod.Log);
        mod.Lifetime.Own(_progressionEngine);
        _progressionEngine.Register(_v14Engine);

        var leagues = GameServer.Core.Accounts.LeagueCatalog.Startup;
        var listedLeague = mod.Manifest.Listed
            ? leagues.Loaded.FirstOrDefault(l => ServerLeagues.ModulesOf(l).Contains(id)) : null;
        var verificationLeague = listedLeague is null ? null : ServerLeagues.Resolve(null, listedLeague.Name, leagues);
        _formulaLab = new FormulaLabEngine(id, mod.Log, () => _currencyExchange?.ActiveGoldFeeFormula,
            verificationLeague: verificationLeague);
        mod.Lifetime.Own(_formulaLab);
        _formulaLab.Register(_v14Engine);
        var itemRules = new ItemRulesEngine(state, id, _formulaLab, uniqueCatalog.Catalog, mod.Log);
        mod.Lifetime.Own(itemRules);

        _defenceEngine = new DefenceEngine(_formulaLab, _settingsCoordinator, mod.Log);
        mod.Lifetime.Own(_defenceEngine);
        _defenceEngine.Register(_v14Engine);

        _ailmentsEngine = new AilmentsEngine(_formulaLab, _settingsCoordinator, mod.Log);
        mod.Lifetime.Own(_ailmentsEngine);
        _ailmentsEngine.Register(_v14Engine);

        _recoveryEngine = new RecoveryEngine(_formulaLab, mod.Log);
        mod.Lifetime.Own(_recoveryEngine);
        _recoveryEngine.Register(_v14Engine);

        _chargesEngine = new ChargesEngine(_formulaLab, mod.Log);
        mod.Lifetime.Own(_chargesEngine);
        _chargesEngine.Register(_v14Engine);

        _flasksEngine = new FlasksEngine(_formulaLab, mod.Log);
        mod.Lifetime.Own(_flasksEngine);
        _flasksEngine.Register(_v14Engine);

        _skillCostsEngine = new SkillCostsEngine(_formulaLab, mod.Log);
        mod.Lifetime.Own(_skillCostsEngine);
        _skillCostsEngine.Register(_v14Engine);

        _socketsEngine = new SocketsEngine(_formulaLab, _settingsCoordinator, mod.Log);
        mod.Lifetime.Own(_socketsEngine);
        _socketsEngine.Register(_v14Engine);

        _partyEngine = new PartyEngine(_formulaLab, mod.Log);
        mod.Lifetime.Own(_partyEngine);
        _partyEngine.Register(_v14Engine);

        _tattoosEngine = new TattoosEngine(mod.Log);
        mod.Lifetime.Own(_tattoosEngine);
        _tattoosEngine.Register(_v14Engine);

        _variantsEngine = new VariantsEngine(formatter, mod.Log);
        mod.Lifetime.Own(_variantsEngine);
        _variantsEngine.Register(_v14Engine);

        _seedsEngine = new SeedsEngine(formatter, mod.Log);
        mod.Lifetime.Own(_seedsEngine);
        _seedsEngine.Register(_v14Engine);

        _currencyEngine = new CurrencyEngine(mod.Log);
        mod.Lifetime.Own(_currencyEngine);
        _currencyEngine.Register(_v14Engine);

        _mapOrbsEngine = new MapOrbsEngine(mod.Log);
        mod.Lifetime.Own(_mapOrbsEngine);
        _mapOrbsEngine.Register(_v14Engine);

        _recipesEngine = new RecipesEngine(mod.Log);
        mod.Lifetime.Own(_recipesEngine);
        _recipesEngine.Register(_v14Engine);

        _recombinatorPreview = new RecombinatorPreview(formatter, mod.Log);
        mod.Lifetime.Own(_recombinatorPreview);
        _recombinatorPreview.Register(_v14Engine);

        _favouredEngine = new FavouredEngine(mod.Log);
        mod.Lifetime.Own(_favouredEngine);
        _favouredEngine.Register(_v14Engine);

        _kiracEngine = new KiracEngine(mod.Log);
        mod.Lifetime.Own(_kiracEngine);
        _kiracEngine.Register(_v14Engine);

        _shrineMixEngine = new ShrineMixEngine(state, mod.Log);
        mod.Lifetime.Own(_shrineMixEngine);
        _shrineMixEngine.Register(_v14Engine, _leaguesEngine);

        _mercenaryEngine = new MercenaryEngine(_formulaLab, mod.Log);
        mod.Lifetime.Own(_mercenaryEngine);
        _mercenaryEngine.Register(_v14Engine);

        _economyEngine = new EconomyEngine(
            mod.Log,
            isAccountPubliclyVisible: acc => _server?.IsAccountPubliclyVisible(acc) ?? false,
            stockWeightLookup: id => lootCatalog.ItemById(id)?.BaseWeight ?? 0);
        mod.Lifetime.Own(_economyEngine);
        _economyEngine.Register(_v14Engine);

        _cardsEngine = new CardsEngine(mod.Log);
        mod.Lifetime.Own(_cardsEngine);
        _cardsEngine.Register(_v14Engine);

        // Symmetric cross-cycle validation between V14-35 (vendor recipes) and V14-42 (divination cards).
        _recipesEngine.ExternalEdgesProvider = () => _cardsEngine?.GetActiveRecipeEdges() ?? [];
        _cardsEngine.ExternalRecipeEdgesProvider = () => _recipesEngine?.GetActiveDirectedEdges() ?? [];

        _wavesEngine = new WavesEngine(_settingsCoordinator, mod.Log);
        mod.Lifetime.Own(_wavesEngine);
        _wavesEngine.Register(_v14Engine);

        _sanctumEngine = new SanctumEngine(_formulaLab, mod.Log);
        mod.Lifetime.Own(_sanctumEngine);
        _sanctumEngine.Register(_v14Engine);

        _encountersEngine = new EncountersEngine(_formulaLab, mod.Log);
        mod.Lifetime.Own(_encountersEngine);
        _encountersEngine.Register(_v14Engine);
        mod.Lifetime.Own(new ShippingDrops(state, _lootHooks, id));

        _tempestEngine = new TempestEngine(state, mod.Log);
        mod.Lifetime.Own(_tempestEngine);
        _tempestEngine.Register(_v14Engine, _leaguesEngine);

        _limitsEngine = new LimitsEngine(_settingsCoordinator, mod.Log);
        mod.Lifetime.Own(_limitsEngine);
        _limitsEngine.Register(_v14Engine);

        _modulesEngine = new ModulesEngine(mod.Log);
        mod.Lifetime.Own(_modulesEngine);
        _modulesEngine.Register(_v14Engine);

        _backupEngine = new BackupEngine(mod.Log, webRoot: Path.Combine(mod.Folder, "Web"), lifetimeToken: mod.Lifetime.Stopping);
        mod.Lifetime.Own(_backupEngine);
        _backupEngine.Register(_v14Engine);

        _scheduleEngine = new ScheduleEngine(_backupEngine, mod.Log, ownerId: id);
        mod.Lifetime.Own(_scheduleEngine);
        _scheduleEngine.Register(_v14Engine);
        _scheduleEngine.Start(mod.Lifetime.Stopping);
        // Apply smart rolls once per final chest copy, after both quantity handlers.
        _synthEngine.Register(id);
        mod.Lifetime.Own(new AnywhereUniques(state, itemRules, _lootHooks, id));
        _excitingHooks.Register(id);

        _affixTierWindow = new AffixTierWindowEngine(state, mod.Log);
        mod.Lifetime.Own(_affixTierWindow);
        mod.Lifetime.Own(new BreachTreeEngine(state, id, _affixTierWindow, mod.Log));
        _affixTierWindow.Register(id);
        _perfectRolls = new PerfectRollsEngine(state, _socketsEngine, mod.Log);
        mod.Lifetime.Own(_perfectRolls);
        _perfectRolls.Register(id);

        // Register AFTER loot, exciting, and affix-tier-window hooks so final rolled mods are evaluated untouched.
        _smartIdentify = new SmartIdentifyEngine(state, _lootHooks, _antiClutter, mod.Log);
        mod.Lifetime.Own(_smartIdentify);
        _smartIdentify.Register(id);
        // Issue the two identified rares after all ordinary rerolls.
        mod.Lifetime.Own(new SymbioticPairs(state, id, mod.Log, _lootHooks));

        _telemetryService = new PlayerTelemetryService(_campaignEngine, mod.Log, lootCatalog);
        _petAutoLoot.PickedUp = _telemetryService.PetPickup;
        mod.Lifetime.Own(_telemetryService);
        _telemetryService.Register(id);

        _challengesEngine = new ChallengesEngine(state, _telemetryService, _cosmeticsDrops, uniqueCatalog, mod.Log);
        mod.Lifetime.Own(_challengesEngine);
        _challengesEngine.Register(id);

        var buildSnapshots = new BuildSnapshotService(formatter, mod.Log);
        _ladderService = new LadderService(state, _campaignEngine, _telemetryService, _challengesEngine, buildSnapshots, mod.Log);
        mod.Lifetime.Own(_ladderService);
        _ladderService.Register(id);

        var presets = new PresetManager(state, _uniqueHooks, _idolHooks, _lootHooks, _craftingEngine, _leaguesEngine, _monsterDifficultyEngine, _campaignEngine, mod.Log);

        var access = new AccessControl(mod.Log);
        mod.Lifetime.Own(new SandboxWithdraw(state, access, id));
        mod.Lifetime.Own(InGameText.BindProvider(() => access.Current.InGameLanguage));
        var stashAdmin = new StashAdminService(access, mod.Log) { Deposit = _v14Engine.Deposit };
        var consoleService = new ConsoleCommandService(access, mod.Log);
        _skipCampaign = new SkipCampaignService(state, uniqueCatalog, _campaignEngine, mod.Log);
        mod.Lifetime.Own(_skipCampaign);
        _skipCampaign.Register(id);
        _autoLevelGems = new AutoLevelGemsEngine(state, mod.Log, gemCatalog: catalog);
        mod.Lifetime.Own(_autoLevelGems);
        _autoLevelGems.Register(id);
        _act4SoftlockFix = new Act4SoftlockFixEngine(state, mod.Log);
        mod.Lifetime.Own(_act4SoftlockFix);
        _act4SoftlockFix.Register(id);
        _naturalMapTierDrops = new NaturalMapTierDropsEngine(state, mod.Log);
        mod.Lifetime.Own(_naturalMapTierDrops);
        _naturalMapTierDrops.Register(id);
        mod.Lifetime.Own(new AutoFlaskEngine(state, id, mod.Log));
        mod.Lifetime.Own(new EquipmentRequirementsEngine(state, id, mod.Log));
        mod.Lifetime.Own(new SentinelEngine(state, id));
        var outfits = new CosmeticOutfitsService(state, id);
        mod.Lifetime.Own(outfits);
        var spectres = new SpectreLibraryService(state, id, mod.Log, formatter);
        mod.Lifetime.Own(spectres);
        mod.Lifetime.Own(new NamesmithEngine(state, id, mod.Folder, mod.Log));
        mod.Lifetime.Own(new StashCommandsEngine(state, id, _v14Engine.Deposit, access, mod.Log));
        mod.Lifetime.Own(new UniqueTrackerEngine(state, id, mod.Log));
        mod.Lifetime.Own(new GroundToolsEngine(state, id, mod.Log));
        mod.Lifetime.Own(new BonusDropsEngine(state, id, mod.Log, _v14Engine.Rates, _lootHooks));
        mod.Lifetime.Own(new PolishService(state, id, mod.Log, _lootHooks));
        _convenience = new ConvenienceService(state, mod.Log, _autoLevelGems);
        mod.Lifetime.Own(_convenience);
        _convenience.Register(id, access);
        _ring3 = new ThirdRingSlotEngine(state, mod.Log);
        mod.Lifetime.Own(_ring3);
        _ring3.Register(id);
        _visualRules = new PlayerVisualRules(state, mod.Log);
        mod.Lifetime.Own(_visualRules);
        _visualRules.Register(id);
        _chatHub = new ChatHubService(state, mod.Log);
        mod.Lifetime.Own(_chatHub);
        _chatHub.Register(id);
        _accessHooks = new AccessHooks(access, mod.Log);
        mod.Lifetime.Own(_accessHooks);
        _accessHooks.Register(id);

        // Subscribe to GameEvents.GroundItemClaiming strictly LAST (after loot, anti-clutter, affix-tier-window,
        // smart-identify, and telemetry hooks) so DropFeed observes final surviving drops without mutating items.
        _dropFeed = new DropFeedService(state, lootCatalog, uniqueCatalog, catalog, _chatHub, mod.Log, formatter: formatter);
        mod.Lifetime.Own(_dropFeed);
        _dropFeed.Register(id);
        _cosmeticsDrops.CosmeticDropped = ev =>
            _dropFeed?.RecordCosmeticDrop(
                ev.Player,
                ev.Name,
                ev.Kind,
                tier: ev.Tier,
                source: ev.Source,
                sourceDetail: ev.Detail,
                isMysteryBox: ev.IsMysteryBox,
                extraTags: ev.ExtraTags);

        _deathRecap = new DeathRecapService(state, mod.Log);
        mod.Lifetime.Own(_deathRecap);
        _deathRecap.Register(id);

        var moderationStore = new ModerationStore(mod.Log);
        _lootHooks.BossLoot.Moderation = moderationStore;
        // Apply chest quantity moderation after the single chest roll.
        _labEnchantOrb = new LabEnchantOrbEngine(state, labEnchantCatalog, mod.Log) { Moderation = moderationStore };
        mod.Lifetime.Own(_labEnchantOrb);
        _labEnchantOrb.Register(id);

        _moderation = new ModerationService(moderationStore, access, _chatHub, _dropFeed, _deathRecap, _ladderService, mod.Log);
        mod.Lifetime.Own(_moderation);
        _moderation.Register(id);

        _currencyExchange = new CurrencyExchangeEngine(state, currencyExchangeCatalog, mod.Log)
        { MarketAvailable = _v14Engine.Rates.HasMarket };
        mod.Lifetime.Own(_currencyExchange);
        _currencyExchange.Register(id);

        _cadiroFated = new CadiroFatedEngine(state, cadiroFatedCatalog, mod.Log);
        mod.Lifetime.Own(_cadiroFated);
        _cadiroFated.Register(id);

        _mirageRestored = new MirageRestoredEngine(state, mod.Log);
        mod.Lifetime.Own(_mirageRestored);
        _mirageRestored.Register(id);
        _deathRecap.Mirage = _mirageRestored;
        _deathRecap.Difficulty = _monsterDifficultyEngine;
        // Last Balance Studio DropRoll observer, after campaign, moderation and encounter additions.
        _lootHooks.RegisterLimits(id);

        _campaignEngine.RegisterFastCommands(id, access);
        RegisterCommands(mod, access, stashAdmin, _skipCampaign, catalog, uniqueCatalog, idolCatalog, _idolHooks, _idolSystem, _lootHooks, _excitingHooks, _gambaHooks, _cosmeticsDrops, _petAutoLoot, _synthEngine, _campaignEngine, _challengesEngine, state, labEnchantCatalog, _cadiroFated, _mirageRestored, choices);

        var builder = new ItemBuilder(uniqueCatalog, mod.Log);
        mod.Lifetime.Own(GameEvents.Command(id, "bs_claim", "/bs_claim — claim a queued item from Item Builder", async (player, _) =>
        {
            var result = await builder.Claim(player);
            await Program.PlayerOf(player).Tell(result switch
            {
                "delivered" => InGameText.L("Предмет получен.", "Item received."),
                "queued" => InGameText.L("Освободите место в инвентаре и повторите /bs_claim.", "Free inventory space and retry /bs_claim."),
                _ => InGameText.L("Очередь пуста.", "Queue empty."),
            });
        }));

        if (choices.WebEditorEnabled)
        {
            _server = new WebEditorServer(choices.Port, mod.Folder, state, access, stashAdmin, _skipCampaign, _convenience, _chatHub, _dropFeed, _deathRecap, catalog, uniqueCatalog, _uniqueHooks, idolCatalog, _idolHooks, _idolSystem, lootCatalog, _lootHooks, gambaCatalog, _cosmeticsDrops, _petAutoLoot, _modBridge, _craftingEngine, _vaalEngine, _synthEngine, _leaguesEngine, _monsterDifficultyEngine, _campaignEngine, _telemetryService, _challengesEngine, _ladderService, consoleService, presets, mod.Log, _moderation, currencyExchangeCatalog, _currencyExchange, labEnchantCatalog, _labEnchantOrb, cadiroFatedCatalog, _cadiroFated, _v14Engine, _mirageRestored)
            { Spectres = spectres };
            mod.Lifetime.Own(_server);
            _server.Builder = builder;
            _server.Outfits = outfits;
            _server.Start(mod.Lifetime.Stopping);
        }

        string webStatus = WebEditorServer.FormatWebStatus(
            choices.WebEditorEnabled,
            choices.Port,
            _server?.IsListening == true,
            _server?.UsingTcpFallback == true);
        mod.Log($"ready ({catalog.All.Count} gems, {catalog.Awakened.Count} awakened, {uniqueCatalog.All.Count} uniques, {idolCatalog.Mods.Count} idol mods, {lootCatalog.Items.Count} loot items, {gambaCatalog.VoidbornUniques.Count} voidborn, {_cosmeticsDrops.Cosmetics.Count} cosmetics, awakenedDrops={state.Current.AwakenedDropsEnabled}, firewall={(access.Current.CommandFirewallEnabled ? access.Current.FirewallMode : "off")}, web={webStatus})");
    }

    static async Task<bool> RequireAdminAsync(AccessControl access, Player player, string cmdName, bool strictAdminOnly = false)
    {
        if (access.CanRunBalanceStudioCommand(player, cmdName, strictAdminOnly))
            return true;
        await Program.PlayerOf(player).Tell(InGameText.L(
            $"[balance-studio] Команда /{cmdName} доступна только администраторам.",
            $"[balance-studio] Command /{cmdName} is restricted to server admins."));
        return false;
    }

    static void RegisterCommands(IModContext mod, AccessControl access, StashAdminService stashAdmin, SkipCampaignService skipCampaign, GemCatalogBridge catalog, UniqueCatalogBridge uniqueCatalog, IdolCatalogBridge idolCatalog, IdolBalanceHooks idolHooks, IdolSystemService idolSystem, LootBalanceHooks lootHooks, ExcitingHooks excitingHooks, GambaHooks gambaHooks, CosmeticsDropsEngine cosmeticsDrops, PetAutoLootEngine petAutoLoot, SynthesisEngine synthEngine, CampaignProgressionEngine campaignEngine, ChallengesEngine challengesEngine, BalanceStudioState state, LabEnchantCatalogBridge labEnchantCatalog, CadiroFatedEngine cadiroFated, MirageRestoredEngine mirageRestored, ModChoices choices)
    {
        string ownerId = mod.Manifest.Id;
        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_gem", "/bs_gem <part of name> [level] [quality] — drop any gem (including Awakened)", async (player, args) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_gem")) return;
            if (args.Length == 0)
            {
                await Program.PlayerOf(player).Tell("Usage: /bs_gem <part of name> [level] [quality]");
                return;
            }

            int level = 1;
            int quality = 0;
            int nameEnd = args.Length;

            if (nameEnd >= 3 && int.TryParse(args[nameEnd - 1], out int parsedQuality) && int.TryParse(args[nameEnd - 2], out int parsedLevel))
            {
                level = parsedLevel;
                quality = parsedQuality;
                nameEnd -= 2;
            }
            else if (nameEnd >= 2 && int.TryParse(args[nameEnd - 1], out int singleLevel))
            {
                level = singleLevel;
                nameEnd -= 1;
            }

            string query = string.Join(' ', args.Take(nameEnd)).Trim();
            var matches = catalog.Search(query);
            if (matches.Count == 0)
            {
                await Program.PlayerOf(player).Tell($"[balance-studio] No gem matching \"{query}\".");
                return;
            }

            var chosen = matches[0];
            var item = catalog.CreateGemItem(chosen, level, quality);
            var pos = player.Layout.Near(Program.PlayerOf(player).Position);
            var ground = new WorldItemObject(pos.X, pos.Y, item);
            uint objId;
            using (DropFeedService.Suppress())
                objId = player.Instance.Ground.Add(ground, player);
            await Game.SendGroundItem(player, objId, ground, $"/bs_gem {chosen.Name}", justDropped: true);

            string extra = matches.Count > 1 ? $" (+{matches.Count - 1} other matches)" : "";
            await Program.PlayerOf(player).Tell($"[balance-studio] Dropped {chosen.Name} (lvl {Math.Clamp(level, 1, chosen.MaxLevel)}, qual {Math.Clamp(quality, 0, 23)}%){extra}");
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_unique", "/bs_unique <part of name> — drop a freshly rolled unique item with active Balance Studio edits", async (player, args) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_unique")) return;
            if (args.Length == 0)
            {
                await Program.PlayerOf(player).Tell("Usage: /bs_unique <part of name>");
                return;
            }

            string query = string.Join(' ', args).Trim();
            var (exact, matches) = uniqueCatalog.SearchUniques(query);
            if (matches.Count == 0)
            {
                await Program.PlayerOf(player).Tell($"[balance-studio] No unique matching \"{query}\".");
                return;
            }

            if (exact is null && matches.Count > 1)
            {
                var top5 = matches.Take(5).Select(u => $"{u.Name} ({u.BaseName})");
                string more = matches.Count > 5 ? $" (+{matches.Count - 5} more)" : "";
                await Program.PlayerOf(player).Tell($"[balance-studio] Multiple uniques match \"{query}\": {string.Join(", ", top5)}{more}");
                return;
            }

            var chosen = exact ?? matches[0];
            var item = uniqueCatalog.CreateUniqueItem(chosen, Game.AreaRng(player));
            if (item is null)
            {
                await Program.PlayerOf(player).Tell($"[balance-studio] Could not create unique \"{chosen.Name}\".");
                return;
            }

            var pos = player.Layout.Near(Program.PlayerOf(player).Position);
            var ground = new WorldItemObject(pos.X, pos.Y, item);
            uint objId;
            using (DropFeedService.Suppress())
                objId = player.Instance.Ground.Add(ground, player);
            await Game.SendGroundItem(player, objId, ground, $"/bs_unique {chosen.Name}", justDropped: true);
            await Program.PlayerOf(player).Tell($"[balance-studio] Dropped {chosen.Name} ({chosen.BaseName})");
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_idol", "/bs_idol <part of name or size: minor/kamasan/noble/totemic/burial/conqueror/2x2 or unique name> — drop a test Idol with active Balance Studio settings", async (player, args) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_idol")) return;
            string query = string.Join(' ', args).Trim();
            var (label, item) = idolCatalog.CreateTestIdol(query, Game.AreaRng(player), idolHooks.FilterDisabledMods);
            if (item is null)
            {
                await Program.PlayerOf(player).Tell($"[balance-studio] Could not create Idol matching \"{query}\".");
                return;
            }

            var pos = player.Layout.Near(Program.PlayerOf(player).Position);
            var ground = new WorldItemObject(pos.X, pos.Y, item);
            uint objId;
            using (DropFeedService.Suppress())
                objId = player.Instance.Ground.Add(ground, player);
            await Game.SendGroundItem(player, objId, ground, $"/bs_idol {label}", justDropped: true);
            string uniqWarn = item.Rarity == ItemRarity.Unique && !state.Current.Idols.EnableUniqueIdols
                ? " (Note: Unique Idols are currently disabled — effects and map load will not apply)"
                : "";
            await Program.PlayerOf(player).Tell($"[balance-studio] Dropped {label}{uniqWarn}");
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "idols", "/idols [status | rescue] — inspect active Idols in your 4x5 Atlas side panel (row 62), or rescue items left in legacy row 89", async (player, args) =>
        {
            await idolSystem.HandleCommandAsync(player, args);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_idol_rescale", "/bs_idol_rescale — rescale non-unique Idols in your 4x5 Atlas side panel (row 62) to active Balance Studio settings", async (player, _) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_idol_rescale")) return;
            var (updated, skippedUniques, replacedDisabled) = await idolHooks.RescaleBoardIdolsAsync(player);
            string uniqNote = skippedUniques > 0 ? $" (skipped {skippedUniques} unique idol(s) — use Unique overlays / Divine)" : "";
            string disNote = replacedDisabled > 0 ? $", replaced disabled mods on {replacedDisabled} idol(s)" : "";
            await Program.PlayerOf(player).Tell($"[balance-studio] Rescaled {updated} idol(s){disNote}{uniqNote}.");
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_loot_info", "/bs_loot_info — show active Balance Studio loot & weight overrides", async (player, _) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_loot_info")) return;
            await Program.PlayerOf(player).Tell(lootHooks.BuildChatSummary());
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_exciting",
            "/bs_exciting | /bs_exciting next [wellrolled|fractured|alva|veiled|delve|implicit [1-3]|empowered|extra|all]",
            async (player, args) =>
            {
                if (!await RequireAdminAsync(access, player, "bs_exciting")) return;
                var mp = Program.PlayerOf(player);
                if (args.Length > 0 && args[0].Equals("next", StringComparison.OrdinalIgnoreCase))
                {
                    string what = args.Length > 1 ? args[1].ToLowerInvariant() : "all";
                    int count = args.Length > 2 && int.TryParse(args[2], out int n) ? Math.Clamp(n, 1, 3) : 1;
                    var forced = what switch
                    {
                        "wellrolled" or "wr" => new ForcedExciting(player, WellRolled: true),
                        "fractured" or "frac" => new ForcedExciting(player, Fractured: true),
                        "alva" or "incursion" => new ForcedExciting(player, Alva: true),
                        "veiled" or "syndicate" => new ForcedExciting(player, Veiled: true),
                        "delve" => new ForcedExciting(player, Delve: true),
                        "implicit" or "implicits" => new ForcedExciting(player, Implicits: count),
                        "empowered" or "boost" => new ForcedExciting(player, Empowered: true),
                        "extra" => new ForcedExciting(player, Extra: true),
                        _ => new ForcedExciting(player, WellRolled: true, Implicits: count, Empowered: true, Extra: true),
                    };
                    excitingHooks.SetForced(forced);
                    await mp.Tell($"[balance-studio] Next eligible drop will receive: {what}" + (what is "implicit" or "implicits" or "all" ? $" ({count})" : "") + ".");
                    return;
                }
                await mp.Tell(excitingHooks.BuildChatSummary());
            }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_gamba_info", "/bs_gamba_info — show active Balance Studio Gamba rules (Chance, Ancient, Voidborn, Stacked Deck, Valdo's Puzzle Box)", async (player, _) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_gamba_info")) return;
            await Program.PlayerOf(player).Tell(gambaHooks.BuildChatSummary());
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_url", "/bs_url — show Balance Studio web editor URL", async (player, _) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_url")) return;
            string msg = choices.WebEditorEnabled
                ? $"[balance-studio] Web editor: http://localhost:{choices.Port}/ (portal: /portal)"
                : "[balance-studio] Web editor is disabled in settings.";
            await Program.PlayerOf(player).Tell(msg);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_lab_orb", "/bs_lab_orb [count 1-9] — drop Labyrinth Enchant Orb(s) for testing", async (player, args) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_lab_orb")) return;
            var orbType = Game.ItemsFor(player).Find(LabEnchantCatalogBridge.OrbBaseTypeId) ?? labEnchantCatalog.OrbBaseType;
            if (orbType is not { Supported: true })
            {
                await Program.PlayerOf(player).Tell("[balance-studio] CurrencyLabyrinthEnchant base type not found in ItemCatalog.");
                return;
            }
            int maxStack = Math.Max(1, (int)orbType.MaxStack);
            int count = args.Length > 0 && int.TryParse(args[0], out int n) ? Math.Clamp(n, 1, maxStack) : 1;
            var item = ItemCatalog.Create(orbType) with { StackSize = (ushort)count };
            var pos = player.Layout.Near(Program.PlayerOf(player).Position);
            var ground = new WorldItemObject(pos.X, pos.Y, item);
            uint objId;
            using (DropFeedService.Suppress())
                objId = player.Instance.Ground.Add(ground, player);
            await Game.SendGroundItem(player, objId, ground, $"/bs_lab_orb x{count}", justDropped: true);
            string statusNote = state.Current.EffectiveLabEnchantOrb.Enabled
                ? ""
                : InGameText.L(
                    " (Внимание: Сфера Лабиринта сейчас выключена в админке)",
                    " (Note: Lab Enchant Orb is currently disabled in admin UI)");
            await Program.PlayerOf(player).Tell($"[balance-studio] Dropped {count}x {orbType.Name} (CurrencyLabyrinthEnchant). Right-click -> Left-click on Helmet/Gloves/Boots/Belt in inventory/stash.{statusNote}");
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_cadiro", "/bs_cadiro — spawn Cadiro Perandus nearby with rolled Gold offers", async (player, _) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_cadiro")) return;
            await cadiroFated.SpawnCadiroAtPlayerAsync(player);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_fated", "/bs_fated [name] — drop a Fated Unique (random or matching name) for testing", async (player, args) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_fated")) return;
            string? query = args.Length > 0 ? string.Join(" ", args) : null;
            await cadiroFated.SpawnFatedUniqueAtPlayerAsync(player, query);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_mirage", "/bs_mirage [status | 1..5 | wish <n> | enter | leave | spawn] — Mirage (Faridun) wishes, portal entry & return", async (player, args) =>
        {
            bool isAdmin = access.IsAdmin(player);
            await mirageRestored.HandleCommandAsync(player, args, isAdmin);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_admins", "/bs_admins — show command firewall status and admin account list (admins only)", async (player, _) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_admins", strictAdminOnly: true)) return;
            var cfg = access.Current;
            string status = !cfg.CommandFirewallEnabled
                ? "OFF"
                : cfg.EmptyAdminsSafetyActive
                    ? $"ON ({cfg.FirewallMode}, SAFETY PAUSED — no admins configured)"
                    : $"ON ({cfg.FirewallMode})";
            string admins = cfg.AdminAccounts.Count == 0 ? "(none)" : string.Join(", ", cfg.AdminAccounts);
            string you = player.Character?.Account ?? "(unknown)";
            await Program.PlayerOf(player).Tell($"[balance-studio] Command firewall: {status}\nAdmins: {admins}\nYour account: {you} ({(access.IsAdmin(player) ? "admin" : "player")})");
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_give_tab", "/bs_give_tab <account> <type> [count] [league] — grant stash tab(s) to an account (strictly admins only)", async (player, args) =>
        {
            var who = Program.PlayerOf(player);
            if (!access.IsAdmin(player))
            {
                access.RecordLog(player, "/bs_give_tab", "blocked", "admin_only");
                await who.Tell(InGameText.L(
                    "[balance-studio] Команда /bs_give_tab доступна только администраторам.",
                    "[balance-studio] Command /bs_give_tab is strictly restricted to admins."));
                return;
            }

            if (args.Length < 2)
            {
                string types = string.Join(", ", stashAdmin.TabTypes.Select(t => t.Code));
                await who.Tell(InGameText.L(
                    $"/bs_give_tab <аккаунт> <тип> [количество 1..{StashAdminService.MaxGrantCount}] [лига]\nТипы: {types}",
                    $"/bs_give_tab <account> <type> [count 1..{StashAdminService.MaxGrantCount}] [league]\nTypes: {types}"));
                return;
            }

            string targetAccount = args[0].Trim();
            string typeArg = args[1].Trim();
            int count = 1;
            string? league = null;

            if (args.Length >= 3)
            {
                if (int.TryParse(args[2], out int parsedCount))
                {
                    count = parsedCount;
                    if (args.Length >= 4)
                        league = string.Join(' ', args.Skip(3)).Trim();
                }
                else
                {
                    league = string.Join(' ', args.Skip(2)).Trim();
                }
            }

            string actorAcc = player.Character?.Account ?? Program.CharacterName(player);
            string actorChar = Program.CharacterName(player);
            var res = await stashAdmin.GrantAsync(new StashGrantRequest
            {
                Account = targetAccount,
                Type = typeArg,
                Count = count,
                League = league,
            }, actorAcc, $"chat:{actorChar}");

            if (!res.Ok)
            {
                await who.Tell(InGameText.L(
                    $"[balance-studio] Не удалось выдать вкладку ({res.Code}).",
                    $"[balance-studio] Failed to grant a tab ({res.Code})."));
                return;
            }
            string deliveryNote = res.DeliveryStatus switch
            {
                "online_synced" => InGameText.L("список обновлён", "synced live"),
                "online_other_league" => InGameText.L("игрок в другой лиге", "online in another league"),
                "saved_pending_refresh" => InGameText.L("обновление при смене зоны", "refresh on next area change"),
                _ => InGameText.L("сохранено для офлайн-игрока", "saved for offline player"),
            };
            await who.Tell(InGameText.L(
                $"[balance-studio] Аккаунт {targetAccount} получил {count}× «{res.TypeLabelRu}» ({res.League}, {deliveryNote}).",
                $"[balance-studio] Granted {count}× {res.TypeLabelEn} to {targetAccount} ({res.League}, {deliveryNote})."));
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_cosmetics", "/bs_cosmetics — show active Cosmetics & Pets module status (admins only)", async (player, _) =>
        {
            if (!await RequireAdminAsync(access, player, "bs_cosmetics")) return;
            await Program.PlayerOf(player).Tell(petAutoLoot.BuildAdminSummary());
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "cosmetics",
            "/cosmetics [summary | where <name> | sources | source <id> | missing [source] | owned [filter]] (admins: give|unlock|lock|reset)",
            async (player, args) =>
            {
                var who = Program.PlayerOf(player);
                string what = args.Length > 0 ? args[0].ToLowerInvariant() : "summary";
                string rest = string.Join(' ', args.Skip(1)).Trim();
                var d = cosmeticsDrops.Cfg;
                string account = CosmeticsDropsEngine.AccountOf(player);
                var save = cosmeticsDrops.SaveOf(player);

                switch (what)
                {
                    case "" or "summary":
                    {
                        var st = cosmeticsDrops.GetAccountStats(account);
                        int boxesOwned = cosmeticsDrops.CountOwnedBoxes(account);
                        string mode = d.Enabled ? $"{d.Mode}/{d.TierSystem?.RollMode ?? "tiered"}" : "off, all cosmetics available by default";
                        await who.Tell($"Cosmetic Drops ({mode}) — progress: {st.OwnedCosmetics}/{st.TotalCosmetics} cosmetics, {st.OwnedHideouts}/{st.TotalHideouts} hideouts, {st.OwnedPets}/{st.TotalPets} pets, {boxesOwned} mystery boxes. /cosmetics where <name> | sources | missing | owned");
                        return;
                    }
                    case "where":
                    {
                        var hits = cosmeticsDrops.Cosmetics.Where(c => c.Name.Contains(rest, StringComparison.OrdinalIgnoreCase)).Take(8).ToList();
                        var hh = cosmeticsDrops.Hideouts.Where(h => h.Name.Contains(rest, StringComparison.OrdinalIgnoreCase)).Take(4).ToList();
                        if (rest.Length == 0 || hits.Count + hh.Count == 0) { await who.Tell("No cosmetic or hideout by that name."); return; }
                        foreach (var c in hits)
                        {
                            bool owned;
                            lock (save) owned = save.Cosmetics.Contains(c.Hash);
                            var resTier = cosmeticsDrops.ResolveCosmeticTier(c, d);
                            string src = cosmeticsDrops.IsMysteryBox(c)
                                ? "mystery box"
                                : !d.Enabled || cosmeticsDrops.Free(c, d)
                                    ? "always owned"
                                    : cosmeticsDrops.SourceById(cosmeticsDrops.SourceOf(c, d))?.Label ?? "random/box";
                            string tierPart = resTier.Tier is int rt
                                ? InGameText.L($" [T{rt} · цена {c.Value}]", $" [T{rt} · price {c.Value}]")
                                : " [excluded]";
                            await who.Tell($"{c.Name} ({c.Kind}){tierPart}: {src}{(owned ? ", owned" : "")}");
                        }
                        var coreHideoutRows = cosmeticsDrops.ReadCoreUnlockedHideoutRows(account);
                        foreach (var h in hh)
                        {
                            bool owned;
                            lock (save) owned = cosmeticsDrops.IsHideoutOwnedLocked(account, h, save, d, coreHideoutRows);
                            bool free = cosmeticsDrops.IsHideoutFree(h, d);
                            var resTier = cosmeticsDrops.ResolveHideoutTier(h, d);
                            string tierPart = resTier.Tier is int rt ? $" [T{rt}]" : " [excluded]";
                            string src = !d.Enabled && cosmeticsDrops.IsMtxHideoutRow(h.Row) || free
                                ? "always owned"
                                : cosmeticsDrops.Locked(h, d)
                                    ? cosmeticsDrops.SourceById(cosmeticsDrops.ResolveSource(h.Source, d))?.Label ?? "random/box"
                                    : "in-game discovery";
                            await who.Tell($"{h.Name} (Hideout){tierPart}: {src}{(owned ? ", owned" : "")}");
                        }
                        return;
                    }
                    case "sources":
                    {
                        var counts = cosmeticsDrops.Cosmetics.Where(c => cosmeticsDrops.Droppable(c, d))
                            .GroupBy(c => cosmeticsDrops.SourceOf(c, d) ?? "")
                            .ToDictionary(g => g.Key, g => g.Count());
                        await who.Tell("Sources (id count): " + string.Join(", ", cosmeticsDrops.Sources.Where(s => counts.ContainsKey(s.Id)).Select(s => $"{s.Id} {counts[s.Id]}")));
                        return;
                    }
                    case "source" or "missing":
                    {
                        string srcId = rest.Length > 0 ? rest.ToLowerInvariant() : (what == "missing" ? cosmeticsDrops.TilesetHere(player) ?? "" : "");
                        var list = cosmeticsDrops.Cosmetics.Where(c => cosmeticsDrops.Droppable(c, d) && (srcId.Length == 0 || string.Equals(cosmeticsDrops.SourceOf(c, d), srcId, StringComparison.OrdinalIgnoreCase))).ToList();
                        List<CosmeticEntry> missing;
                        lock (save) missing = [.. list.Where(c => !save.Cosmetics.Contains(c.Hash))];
                        string label = srcId.Length > 0 ? (cosmeticsDrops.SourceById(srcId)?.Label ?? srcId) : "Everywhere";
                        await who.Tell($"{label}: {list.Count - missing.Count}/{list.Count} owned. Missing: "
                            + string.Join(", ", missing.Take(15).Select(c => c.Name))
                            + (missing.Count > 15 ? $" (+{missing.Count - 15} more)" : ""));
                        return;
                    }
                    case "owned":
                    {
                        List<string> names;
                        lock (save) names = [.. cosmeticsDrops.Cosmetics.Where(c => save.Cosmetics.Contains(c.Hash) && (rest.Length == 0 || c.Name.Contains(rest, StringComparison.OrdinalIgnoreCase))).Select(c =>
                        {
                            var resTier = cosmeticsDrops.ResolveCosmeticTier(c, d);
                            string tBadge = resTier.Tier is int rt ? $" [T{rt}]" : "";
                            return cosmeticsDrops.IsMysteryBox(c)
                                ? $"{c.Name}{tBadge} x{Math.Max(1, save.Counts.GetValueOrDefault(c.Hash, 1))}"
                                : $"{c.Name}{tBadge}";
                        })];
                        await who.Tell($"{names.Count} owned{(rest.Length > 0 ? $" matching \"{rest}\"" : "")}: "
                            + string.Join(", ", names.Take(25)) + (names.Count > 25 ? " ..." : ""));
                        return;
                    }
                }

                // Admin-only subcommands
                if (what is "give" or "unlock" or "lock" or "reset")
                {
                    if (!access.IsAdmin(player))
                    {
                        await who.Tell(InGameText.L(
                            $"[balance-studio] /cosmetics {what} доступна только администраторам.",
                            $"[balance-studio] /cosmetics {what} is restricted to admins."));
                        return;
                    }
                    if (what == "reset")
                    {
                        string targetAcc = rest.Length > 0 ? rest : account;
                        cosmeticsDrops.AdminResetAccount(targetAcc);
                        if (string.Equals(targetAcc, account, StringComparison.OrdinalIgnoreCase))
                        {
                            player.Character.WornCosmetics = null;
                            await Game.SendWornCosmetics(player, "cosmetics reset");
                        }
                        await who.Tell($"[balance-studio] Cosmetics progress reset for account '{targetAcc}'.");
                        return;
                    }
                    if (what is "give" or "unlock" && rest.Equals("all", StringComparison.OrdinalIgnoreCase))
                    {
                        cosmeticsDrops.AdminGrantAll(account);
                        foreach (var h in cosmeticsDrops.Hideouts)
                            if (HideoutCatalog.Hideouts.FirstOrDefault(x => x.Row == h.Row) is { } ch && !HideoutCatalog.IsMtx(h.Row))
                                Game.UnlockAccountHideout(player, ch.AreaId);
                        await who.Tell("[balance-studio] All cosmetics & hideouts unlocked for your account. Change area or relog to refresh panels.");
                        return;
                    }
                    if (what == "lock" && rest.Equals("all", StringComparison.OrdinalIgnoreCase))
                    {
                        cosmeticsDrops.AdminResetAccount(account);
                        player.Character.WornCosmetics = null;
                        await Game.SendWornCosmetics(player, "cosmetics locked");
                        await who.Tell("[balance-studio] All cosmetics & hideouts locked again.");
                        return;
                    }
                    int code = cosmeticsDrops.FindByName(rest);
                    if (code == 0)
                    {
                        await who.Tell("No cosmetic or hideout by that name (/cosmetics where <name>).");
                        return;
                    }
                    if (what == "lock")
                    {
                        if (code >= CosmeticsDropsEngine.HideoutCode)
                            cosmeticsDrops.AdminRevokeHideout(account, code - CosmeticsDropsEngine.HideoutCode);
                        else
                            cosmeticsDrops.AdminRevokeCosmetic(account, cosmeticsDrops.Cosmetics[code - 1].Hash);
                        player.Character.WornCosmetics = null;
                        await Game.SendWornCosmetics(player, "cosmetic locked");
                        await who.Tell($"Locked: {cosmeticsDrops.NameOfCode(code)}.");
                        return;
                    }
                    await cosmeticsDrops.UnlockCodeAsync(player, code, "admin command");
                    return;
                }

                await who.Tell("/cosmetics [summary | where <name> | sources | source <id> | missing [source] | owned [filter]]");
            }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "pet",
            "/pet [status | nearby | list [T0-T6] | deposit [on|off] | on | off | toggle <category> | scrolls on|off | instant on|off|auto | range <N> | help]",
            async (player, args) =>
            {
                var who = Program.PlayerOf(player);
                var cfg = petAutoLoot.Cfg;
                var dropsCfg = cosmeticsDrops.Cfg;
                string action = args.Length > 0 ? args[0].ToLowerInvariant() : "status";
                if (action == "nearby")
                {
                    await who.Tell(petAutoLoot.NearbyText(player, InGameText.IsRu));
                    return;
                }
                var prefs = petAutoLoot.PrefsOf(player);

                List<(string Name, int Value, int Tier, string? SourceLabel, bool Equipped)> GatherOwnedPets(EffectivePetProfile prof)
                {
                    var wornHashes = prof.WornPets.Select(w => w.Hash).ToHashSet();
                    var save = cosmeticsDrops.SaveOf(player);
                    var list = new List<(string Name, int Value, int Tier, string? SourceLabel, bool Equipped)>();
                    lock (save)
                    {
                        foreach (var c in cosmeticsDrops.Cosmetics)
                        {
                            if (!CosmeticsDropsEngine.IsPet(c) || (!dropsCfg.AllowExpiredPets && CosmeticsDropsEngine.IsExpiredPet(c))) continue;
                            bool owned = !dropsCfg.Enabled || cosmeticsDrops.Free(c, dropsCfg) || save.Cosmetics.Contains(c.Hash);
                            if (!owned) continue;
                            string? src = cosmeticsDrops.SourceOf(c, dropsCfg);
                            string? srcLabel = cosmeticsDrops.SourceById(src)?.Label;
                            int tier = petAutoLoot.ResolvePetOwnTier(c, dropsCfg, cfg);
                            list.Add((c.Name, c.Value, tier, srcLabel, wornHashes.Contains(c.Hash)));
                        }
                    }
                    return list;
                }

                if (action == "help")
                {
                    await who.Tell("/pet status — equipped pet tier, auto-deposit status & active categories\n"
                        + InGameText.L(InGameText.IsRu, "/pet nearby — видимая добыча и правила подбора\n",
                            "/pet nearby — visible drops and pickup rules\n")
                        + "/pet list [T0-T6] — list your unlocked pets with [T0]..[T6] tiers\n"
                        + "/pet deposit [on|off] — inspect or toggle personal-stash auto-deposit for your account\n"
                        + "/pet on | off — pause or resume your pet auto-loot\n"
                        + "/pet toggle <category> — toggle category (gold, basic_currency, splinters, essences, divination_cards, scarabs, fragments, special_currency, maps, uniques, rare_jewels)\n"
                        + "/pet scrolls on|off — toggle Scroll of Wisdom & Portal Scroll pickup\n"
                        + "/pet instant on|off|auto — override the tier default if the server allows it\n"
                        + "/pet range <5-120> — cap pickup radius within your tier");
                    return;
                }

                if (action == "deposit")
                {
                    await who.Tell(petAutoLoot.HandleDepositCommand(player, args));
                    return;
                }

                if (action == "status")
                {
                    var prof = petAutoLoot.GetProfile(player);
                    var owned = GatherOwnedPets(prof);
                    await who.Tell(PetAutoLootEngine.BuildPetStatusText(prof, cfg, owned, player.Character.Ssf));
                    return;
                }

                if (action == "list")
                {
                    int? filterTier = null;
                    if (args.Length >= 2)
                    {
                        if (!CosmeticTierUtil.TryParseTier(args[1], out int parsedTier))
                        {
                            await who.Tell("Usage: /pet list [T0 | T1 | T2 | T3 | T4 | T5 | T6]");
                            return;
                        }
                        filterTier = parsedTier;
                    }
                    var prof = petAutoLoot.GetProfile(player);
                    var owned = GatherOwnedPets(prof);
                    await who.Tell(PetAutoLootEngine.BuildPetListText(owned, filterTier, !dropsCfg.Enabled));
                    return;
                }

                if (action is "on" or "off")
                {
                    lock (prefs) prefs.Enabled = action == "on";
                    petAutoLoot.SavePrefs(player, prefs);
                    await who.Tell($"Pet Auto-Loot is now {(action == "on" ? "ON" : "PAUSED")} for your account.");
                    return;
                }

                if (action == "scrolls" && args.Length >= 2 && args[1].ToLowerInvariant() is "on" or "off")
                {
                    bool pick = args[1].Equals("on", StringComparison.OrdinalIgnoreCase);
                    lock (prefs) prefs.PickupScrolls = pick;
                    petAutoLoot.SavePrefs(player, prefs);
                    await who.Tell($"Pet scroll pickup (Wisdom & Portal): {(pick ? "ON" : "OFF")}.");
                    return;
                }

                if (action == "instant" && args.Length == 2 && args[1].ToLowerInvariant() is "on" or "off" or "auto")
                {
                    string mode = args[1].ToLowerInvariant();
                    if (mode != "auto" && (!cfg.AllowPlayerInstantToggle || cfg.PickupMode == "instant"))
                    {
                        await who.Tell(InGameText.L(
                            "Режим подбора задан сервером.",
                            "Pickup mode is controlled by the server."));
                        return;
                    }
                    lock (prefs) prefs.PreferInstant = mode == "auto" ? null : mode == "on";
                    petAutoLoot.SavePrefs(player, prefs);
                    await who.Tell(InGameText.L(
                        $"Мгновенный подбор — {mode}.",
                        $"Instant pickup — {mode}."));
                    return;
                }

                if (action == "range" && args.Length >= 2 && int.TryParse(args[1], out int rng) && rng is >= 5 and <= 120)
                {
                    lock (prefs) prefs.MaxRange = rng;
                    petAutoLoot.SavePrefs(player, prefs);
                    var prof = petAutoLoot.GetProfile(player);
                    await who.Tell($"Pet pickup range cap set to {rng} (effective: {prof.EffectiveRange}).");
                    return;
                }

                if (action == "toggle" && args.Length >= 2)
                {
                    string cat = args[1].Trim().ToLowerInvariant();
                    if (!PetAutoLootEngine.CategoryKeys.Contains(cat, StringComparer.OrdinalIgnoreCase))
                    {
                        await who.Tell("Unknown category. Valid: " + string.Join(", ", PetAutoLootEngine.CategoryKeys));
                        return;
                    }
                    bool nowDisabled;
                    lock (prefs)
                    {
                        if (prefs.DisabledCategories.Contains(cat)) { prefs.DisabledCategories.Remove(cat); nowDisabled = false; }
                        else { prefs.DisabledCategories.Add(cat); nowDisabled = true; }
                    }
                    petAutoLoot.SavePrefs(player, prefs);
                    await who.Tell($"Pet category '{cat}': {(nowDisabled ? "OFF (ignored)" : "ON (within your tier)")}.");
                    return;
                }

                await who.Tell("Usage: /pet [status | nearby | list [T0-T6] | deposit [on|off] | on | off | toggle <category> | scrolls on|off | instant on|off|auto | range <N> | help]");
            }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "synth_reroll", "/synth_reroll — reroll Synthesis implicits on the Synthesised item held on your cursor (costs configured currency)", async (player, _) =>
        {
            string msg = await synthEngine.RerollCursorSynthesisedAsync(player);
            await Program.PlayerOf(player).Tell(msg);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "paragon", "/paragon — show your Paragon super-level (101–120), XP progress, and active bonuses", async (player, _) =>
        {
            string msg = campaignEngine.BuildParagonChatMessage(player);
            await Program.PlayerOf(player).Tell(msg);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "challenges", "/challenges — show your active Challenges progress, points, and pending rewards", async (player, _) =>
        {
            string msg = challengesEngine.BuildChallengesChatSummary(player);
            await Program.PlayerOf(player).Tell(msg);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "claim", "/claim — safely claim all pending Challenge & Milestone rewards into your inventory / account", async (player, _) =>
        {
            string msg = await challengesEngine.ClaimRewardsAsync(player);
            await Program.PlayerOf(player).Tell(msg);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "skipcampaign", "/skipcampaign [apply|ascend <class>|status] — skip Acts 1–10 with the current server settings, travel to Karui Shores and choose Ascendancy", async (player, args) =>
        {
            await skipCampaign.HandleCommandAsync(player, args);
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_respec", "/bs_respec — grant missing passive skill refund points for the current character", async (player, _) =>
        {
            if (!access.CanRunRespecCommand(player, out string reason))
            {
                await Program.PlayerOf(player).Tell(reason == "respec_disabled"
                    ? InGameText.L(
                        "[balance-studio] Команда /bs_respec отключена в настройках сервера.",
                        "[balance-studio] Command /bs_respec is disabled in server settings.")
                    : InGameText.L(
                        "[balance-studio] Команда /bs_respec доступна только администраторам.",
                        "[balance-studio] Command /bs_respec is restricted to server admins."));
                return;
            }
            if (Game.HardcoreProgressBlocked(player))
            {
                await Program.PlayerOf(player).Tell(InGameText.L(
                    "[balance-studio] Персонаж в Хардкоре мёртв — изменение дерева пассивок заблокировано.",
                    "[balance-studio] Hardcore character progress is locked after death."));
                return;
            }

            var tree = Game.PassivesFor(player);
            int ordinaryCost = 0;
            foreach (ushort id in player.Character.Passives)
                ordinaryCost += Math.Max(1, tree.Find(id)?.RespecMultiplier ?? 1);

            int clusterCost = 0;
            foreach (ushort id in player.Character.ClusterPassives)
                clusterCost += Math.Max(1, tree.Find(id)?.RespecMultiplier ?? 1);

            int descendancyCost = 0;
            foreach (ushort id in player.Character.DescendancyNodes)
                descendancyCost += Math.Max(1, tree.Find(id)?.RespecMultiplier ?? 1);

            int ascCost = 0;
            var mainAsc = player.Character.MainAscendancy;
            if (mainAsc.Allocated.Count > 0)
            {
                try
                {
                    byte baseClass = (byte)Game.SkillsFor(player).ClassFor(player.Character.ClassRow).IntegerId;
                    var def = Game.AscendancyRules.Validate(baseClass, mainAsc);
                    if (def is not null)
                    {
                        foreach (ushort id in mainAsc.Allocated)
                            ascCost += def.Nodes.TryGetValue(id, out var nd) ? nd.RefundCost : AscendancyRules.RefundPointsPerAscendancyPoint;
                    }
                    else
                    {
                        ascCost = mainAsc.Allocated.Count * AscendancyRules.RefundPointsPerAscendancyPoint;
                    }
                }
                catch
                {
                    ascCost = mainAsc.Allocated.Count * AscendancyRules.RefundPointsPerAscendancyPoint;
                }
            }

            int totalNeeded = Math.Clamp(ordinaryCost + clusterCost + descendancyCost + ascCost, 0, ushort.MaxValue);
            ushort before = player.Character.RefundPoints;
            if (totalNeeded == 0)
            {
                await Program.PlayerOf(player).Tell(InGameText.L(
                    $"[balance-studio] /bs_respec: на дереве персонажа нет вложенных пассивок (очков сброса: {before}).",
                    $"[balance-studio] /bs_respec: no allocated passives (refund points: {before})."));
                return;
            }
            if (before >= totalNeeded)
            {
                await Program.PlayerOf(player).Tell(InGameText.L(
                    $"[balance-studio] /bs_respec: очков сброса уже достаточно ({before} из {totalNeeded}).",
                    $"[balance-studio] /bs_respec: you already have enough refund points ({before}/{totalNeeded})."));
                return;
            }

            ushort after = await Program.WorldOf(Program.PlayerOf(player)).SetRefundPointsAsync((ushort)totalNeeded);
            int added = Math.Max(0, after - before);
            await Program.PlayerOf(player).Tell(InGameText.L(
                $"[balance-studio] /bs_respec: начислено +{added} очк. сброса (итого {after} / нужно {totalNeeded} для полного сброса дерева).",
                $"[balance-studio] /bs_respec: granted +{added} refund points (total {after}/{totalNeeded})."));
        }));

        mod.Lifetime.Own(GameEvents.Command(ownerId, "bs_respec_atlas", "/bs_respec_atlas — grant missing Atlas passive respec points for the active Atlas tree", async (player, _) =>
        {
            if (!access.CanRunRespecCommand(player, out string reason))
            {
                await Program.PlayerOf(player).Tell(reason == "respec_disabled"
                    ? InGameText.L(
                        "[balance-studio] Команда /bs_respec_atlas отключена в настройках сервера.",
                        "[balance-studio] Command /bs_respec_atlas is disabled in server settings.")
                    : InGameText.L(
                        "[balance-studio] Команда /bs_respec_atlas доступна только администраторам.",
                        "[balance-studio] Command /bs_respec_atlas is restricted to server admins."));
                return;
            }
            if (Game.HardcoreProgressBlocked(player))
            {
                await Program.PlayerOf(player).Tell(InGameText.L(
                    "[balance-studio] Персонаж в Хардкоре мёртв — изменение дерева Атласа заблокировано.",
                    "[balance-studio] Hardcore progress is locked after death."));
                return;
            }

            int preset = Game.AtlasActivePreset(player);
            if (preset < 0 || preset >= player.Character.AtlasPassives.Length)
            {
                await Program.PlayerOf(player).Tell(InGameText.L(
                    "[balance-studio] /bs_respec_atlas: дерево Атласа ещё не открыто.",
                    "[balance-studio] /bs_respec_atlas: Atlas tree is not initialized yet."));
                return;
            }

            int allocated = player.Character.AtlasPassives[preset].Count;
            ushort before = Game.AtlasRespecPoints(player);
            if (allocated == 0)
            {
                await Program.PlayerOf(player).Tell(InGameText.L(
                    $"[balance-studio] /bs_respec_atlas: на активном дереве Атласа (#{preset + 1}) нет вложенных пассивок (очков сброса Атласа: {before}).",
                    $"[balance-studio] /bs_respec_atlas: no allocated Atlas passives on preset #{preset + 1} (respec points: {before})."));
                return;
            }
            if (before >= allocated)
            {
                await Program.PlayerOf(player).Tell(InGameText.L(
                    $"[balance-studio] /bs_respec_atlas: очков сброса Атласа уже достаточно ({before} из {allocated}, дерево #{preset + 1}).",
                    $"[balance-studio] /bs_respec_atlas: already enough Atlas respec points ({before}/{allocated}, preset #{preset + 1})."));
                return;
            }

            ushort target = (ushort)Math.Clamp(allocated, 0, ushort.MaxValue);
            Game.SetAtlasRespecPoints(player, target);
            await Game.SendAtlasSlots(player, "bs_respec_atlas");
            int added = Math.Max(0, target - before);
            await Program.PlayerOf(player).Tell(InGameText.L(
                $"[balance-studio] /bs_respec_atlas: начислено +{added} очк. сброса Атласа для дерева #{preset + 1} (итого {target} / нужно {allocated}).",
                $"[balance-studio] /bs_respec_atlas: granted +{added} Atlas respec points for preset #{preset + 1} (total {target}/{allocated})."));
        }));
    }

    public void Dispose()
    {
        _server?.Dispose();
        _server = null;
        _cadiroFated?.Dispose();
        _cadiroFated = null;
        _mirageRestored?.Dispose();
        _mirageRestored = null;
        _labEnchantOrb?.Dispose();
        _labEnchantOrb = null;
        _currencyExchange?.Dispose();
        _currencyExchange = null;
        _moderation?.Dispose();
        _moderation = null;
        _deathRecap?.Dispose();
        _deathRecap = null;
        _dropFeed?.Dispose();
        _dropFeed = null;
        _accessHooks?.Dispose();
        _accessHooks = null;
        _chatHub?.Dispose();
        _chatHub = null;
        _visualRules?.Dispose();
        _visualRules = null;
        _ring3?.Dispose();
        _ring3 = null;
        _convenience?.Dispose();
        _convenience = null;
        _naturalMapTierDrops?.Dispose();
        _naturalMapTierDrops = null;
        _act4SoftlockFix?.Dispose();
        _act4SoftlockFix = null;
        _autoLevelGems?.Dispose();
        _autoLevelGems = null;
        _skipCampaign?.Dispose();
        _skipCampaign = null;
        _ladderService?.Dispose();
        _ladderService = null;
        _challengesEngine?.Dispose();
        _challengesEngine = null;
        _telemetryService?.Dispose();
        _telemetryService = null;
        _campaignEngine?.Dispose();
        _campaignEngine = null;
        _monsterDifficultyEngine?.Dispose();
        _monsterDifficultyEngine = null;
        _deepwaterSulphurEngine?.Dispose();
        _deepwaterSulphurEngine = null;
        _wombgiftEngine?.Dispose();
        _wombgiftEngine = null;
        _leaguesEngine?.Dispose();
        _leaguesEngine = null;
        _scheduleEngine?.Dispose();
        _scheduleEngine = null;
        _backupEngine?.Dispose();
        _backupEngine = null;
        _modulesEngine?.Dispose();
        _modulesEngine = null;
        _limitsEngine?.Dispose();
        _limitsEngine = null;
        _tempestEngine?.Dispose();
        _tempestEngine = null;
        _encountersEngine?.Dispose();
        _encountersEngine = null;
        _sanctumEngine?.Dispose();
        _sanctumEngine = null;
        _wavesEngine?.Dispose();
        _wavesEngine = null;
        _partyEngine?.Dispose();
        _partyEngine = null;
        _socketsEngine?.Dispose();
        _socketsEngine = null;
        _skillCostsEngine?.Dispose();
        _skillCostsEngine = null;
        _flasksEngine?.Dispose();
        _flasksEngine = null;
        _chargesEngine?.Dispose();
        _chargesEngine = null;
        _recoveryEngine?.Dispose();
        _recoveryEngine = null;
        _ailmentsEngine?.Dispose();
        _ailmentsEngine = null;
        _defenceEngine?.Dispose();
        _defenceEngine = null;
        _formulaLab?.Dispose();
        _formulaLab = null;
        _progressionEngine?.Dispose();
        _progressionEngine = null;
        _cardsEngine?.Dispose();
        _cardsEngine = null;
        _economyEngine?.Dispose();
        _economyEngine = null;
        _mercenaryEngine?.Dispose();
        _mercenaryEngine = null;
        _shrineMixEngine?.Dispose();
        _shrineMixEngine = null;
        _kiracEngine?.Dispose();
        _kiracEngine = null;
        _favouredEngine?.Dispose();
        _favouredEngine = null;
        _recombinatorPreview?.Dispose();
        _recombinatorPreview = null;
        _recipesEngine?.Dispose();
        _recipesEngine = null;
        _mapOrbsEngine?.Dispose();
        _mapOrbsEngine = null;
        _currencyEngine?.Dispose();
        _currencyEngine = null;
        _seedsEngine?.Dispose();
        _seedsEngine = null;
        _variantsEngine?.Dispose();
        _variantsEngine = null;
        _tattoosEngine?.Dispose();
        _tattoosEngine = null;
        _v14Engine?.Dispose();
        _v14Engine = null;
        _settingsCoordinator?.Dispose();
        _settingsCoordinator = null;
        _synthEngine?.Dispose();
        _synthEngine = null;
        _vaalEngine?.Dispose();
        _vaalEngine = null;
        _classicHarvest?.Dispose();
        _classicHarvest = null;
        _craftingEngine?.Dispose();
        _craftingEngine = null;
        _modBridge?.Dispose();
        _modBridge = null;
        _gambaHooks?.Dispose();
        _gambaHooks = null;
        _smartIdentify?.Dispose();
        _smartIdentify = null;
        _antiClutter?.Dispose();
        _antiClutter = null;
        _petAutoLoot?.Dispose();
        _petAutoLoot = null;
        _cosmeticsDrops?.Dispose();
        _cosmeticsDrops = null;
        _perfectRolls?.Dispose();
        _perfectRolls = null;
        _affixTierWindow?.Dispose();
        _affixTierWindow = null;
        _excitingHooks?.Dispose();
        _excitingHooks = null;
        _fullStackDrops?.Dispose();
        _fullStackDrops = null;
        _lootHooks?.Dispose();
        _lootHooks = null;
        _idolSystem?.Dispose();
        _idolSystem = null;
        _idolHooks?.Dispose();
        _idolHooks = null;
        _awakenedDrops?.Dispose();
        _awakenedDrops = null;
        _uniqueHooks?.Dispose();
        _uniqueHooks = null;
    }
}
