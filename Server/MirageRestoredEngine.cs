using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public sealed record MirageWishDefinition(
    string Id,
    string Family,
    string NameEn,
    string NameRu,
    string EffectEn,
    string EffectRu,
    IReadOnlyDictionary<uint, int> ExtraStats,
    string BonusCacheKind,
    string? GuaranteedItemId = null);

public sealed record MirageUniqueConversionPair(
    string AfarudName,
    string MarakethName,
    string BaseTypeId);

public sealed record MirageWishCoinApplyResult(
    bool Ok,
    Item? Result,
    string? CoinKind,
    string? Detail,
    string? RefusalReason,
    ushort? ErrorCode);

/// <summary>
/// Full server-side restoration of the Mirage (Faridun) map encounter, Varashta wishes,
/// recreated Mirage map copies via PendingTransfer.CopyOf, Astral Chains / caches,
/// The Black Barya (Saresh boss key) drops, and the 5 CurrencyWish* coins.
/// Zero core edits; strict O(1) zero-allocation fast path when Enabled == false.
/// </summary>
public sealed class MirageRestoredEngine : IDisposable
{
    public const ushort MirageLoadingScreen = 1; // LoadingScreenOverrides[0] = Mirage ("Mirage of {0}")
    public const byte DefaultFaridunRulesetRow = 168; // Rulesets.dat row 168 (0xa8) = FaridunRules (ClientFaridun)
    public const int NativeWishChoiceCount = 3; // FaridunChoicesWindow always allocates exactly 3 card widgets
    public const byte FaridunRulesSubIdShowWishes = 0x01; // S->C 0x02c9 ruleset 168: u8 1, u8 count(3), 3 * u16 LE FaridunWishes row
    public const byte FaridunRulesSubIdClearWishes = 0x02;
    public const byte FaridunRulesActionChooseWish = 0x00; // C->S 0x02ca ruleset 168: u8 0, u8 wishIndex (0..2)
    const ushort ItemErrorTargetNotIdentified = 0x04BC;
    const int ObjectInteractReach = 6;
    public const int EncounterEntityMinSpacing = 18;
    public const int EncounterEntityMaxSpacing = 30;
    const long RepeatClickDebounceMs = 2500;
    const long PortalTransferCooldownMs = 1500;
    const long ReminderCooldownMs = 2500;
    public const long MapDeviceSareshHintCooldownMs = 12_000;
    public const string SareshCommandName = "saresh";
    public const string BaryaCommandAlias = "barya";
    public const string BlackBaryaName = "The Black Barya";
    public const string BlackBaryaOpenableLabel = "Open: The Black Barya";
    static readonly string[] BlackBaryaActivationArgs = [BlackBaryaName];

    // Confirmed object / NPC / monster / item paths from client.db and game-files.zip
    public const string VarashtaNpcId = "Metadata/NPC/League/Faridun/Kubera/Varashta";
    public const string InitiatorObjectId = "Metadata/MiscellaneousObjects/Faridun/FaridunInitiatorTEMP";
    public const string DjinnPortalObjectId = "Metadata/MiscellaneousObjects/Faridun/DjinnPortal";
    public const string AstralChainObjectId = "Metadata/MiscellaneousObjects/Faridun/FaridunAstralChain";
    public const string AstralChainAnchorObjectId = "Metadata/MiscellaneousObjects/Faridun/FaridunAstralChainAnchor";
    public const string FountainObjectId = "Metadata/MiscellaneousObjects/Faridun/FaridunFountain";
    public const string ZarokhSpawnerObjectId = "Metadata/MiscellaneousObjects/Faridun/ZarokhSpawner";

    // Concrete Chests.dat rows (NEVER abstract .ot base templates like FaridunChestSmall / FaridunRewardCache,
    // which are absent from the client's GameObjectTypeRegister and throw "Unknown object type serialized by server").
    public const string RewardCacheChestId = "Metadata/Chests/Faridun/WishCacheCurrency";
    public const string SmallChestId = "Metadata/Chests/Faridun/MinorCacheSilverCurrency";
    public const string SmallChestBronzeId = "Metadata/Chests/Faridun/MinorCacheBronzeCurrency";
    public const string SmallChestGoldId = "Metadata/Chests/Faridun/MinorCacheGoldCurrency";
    public const string WishCacheScarabsId = "Metadata/Chests/Faridun/WishCacheScarabs";
    public const string WishCacheStackedDecksId = "Metadata/Chests/Faridun/WishCacheStackedDecks";
    public const string WishCacheMapsId = "Metadata/Chests/Faridun/WishCacheMaps";
    public const string WishCacheUniqueJewelId = "Metadata/Chests/Faridun/WishCacheUniqueJewel";
    public const string WishCacheRedCoinId = "Metadata/Chests/Faridun/WishCacheRedCoin";
    public const string WishCacheBlueCoinId = "Metadata/Chests/Faridun/WishCacheBlueCoin";
    public const string WishCacheGreenCoinId = "Metadata/Chests/Faridun/WishCacheGreenCoin";
    public const string DjinnJewelCacheGoldId = "Metadata/Chests/Faridun/DjinnJewelCacheGold";
    const string FallbackStandardChestId = "Metadata/Chests/Chest1v1";

    public static readonly string[] AllMirageMiscObjectIds =
    [
        InitiatorObjectId,
        DjinnPortalObjectId,
        AstralChainObjectId,
        AstralChainAnchorObjectId,
        FountainObjectId,
        ZarokhSpawnerObjectId,
    ];

    public static readonly string[] AllMirageChestIds =
    [
        SmallChestId,
        SmallChestBronzeId,
        SmallChestGoldId,
        RewardCacheChestId,
        WishCacheScarabsId,
        WishCacheStackedDecksId,
        WishCacheMapsId,
        WishCacheUniqueJewelId,
        WishCacheRedCoinId,
        WishCacheBlueCoinId,
        WishCacheGreenCoinId,
        DjinnJewelCacheGoldId,
    ];

    public const string BlackBaryaId = "Metadata/Items/MapFragments/CurrencyFaridunBossKey";
    public const string CoinRestoreId = "Metadata/Items/Currency/CurrencyWishConvertUnique";
    public const string CoinDesecrateId = "Metadata/Items/Currency/CurrencyWishConvertUniqueCorrupt";
    public const string CoinKnowledgeBlueId = "Metadata/Items/Currency/CurrencyWishSupportGemBlue";
    public const string CoinPowerRedId = "Metadata/Items/Currency/CurrencyWishSupportGemRed";
    public const string CoinSkillGreenId = "Metadata/Items/Currency/CurrencyWishSupportGemGreen";
    public const string DjinnVaalOrbId = "Metadata/Items/Currency/CurrencyMoreCorrupt";
    public const string HarvestSeedFaridunId = "Metadata/Items/Currency/HarvestSeedFaridun";
    public const string EssenceDesolationId = "Metadata/Items/Currency/CurrencyEssenceFaridun1";
    public const string SareshBossAreaId = "FaridunLeagueBoss";

    public static readonly string[] AstrolabeIds =
    [
        "Metadata/Items/Currency/AstrolabeGeneric",
        "Metadata/Items/Currency/AstrolabeHarvest",
        "Metadata/Items/Currency/AstrolabeAbyss",
        "Metadata/Items/Currency/AstrolabeBreach",
        "Metadata/Items/Currency/AstrolabeRitual",
        "Metadata/Items/Currency/AstrolabeBlight",
        "Metadata/Items/Currency/AstrolabeUltimatum",
        "Metadata/Items/Currency/AstrolabeDelirium",
        "Metadata/Items/Currency/AstrolabeLegion",
        "Metadata/Items/Currency/AstrolabeExpedition",
        "Metadata/Items/Currency/AstrolabeSettlers",
    ];

    static readonly (string Id, double Weight)[] WishCoinPool =
    [
        (CoinRestoreId, 12.0),
        (CoinDesecrateId, 10.0),
        (CoinKnowledgeBlueId, 15.0),
        (CoinSkillGreenId, 15.0),
        (CoinPowerRedId, 15.0),
    ];

    static readonly string[] GuardMonsterIds =
    [
        "Metadata/Monsters/FaridunLeague/FaridunSwarm/FaridunSwarm",
        "Metadata/Monsters/FaridunLeague/FaridunBeetle/FaridunBeetle",
        "Metadata/Monsters/FaridunLeague/FaridunZombie/FaridunZombie",
        "Metadata/Monsters/FaridunLeague/FaridunFleshHulk/FaridunFleshHulk_",
        "Metadata/Monsters/FaridunLeague/FaridunWarlock/FaridunWarlock_",
    ];

    const string InitiatorWardenId = "Metadata/Monsters/FaridunLeague/FaridunWarlock/FaridunWarlockTortureDevice___";
    const string ChainWardenId = "Metadata/Monsters/FaridunLeague/FaridunWarlock/FaridunWarlockAstralChain";
    const string WildBossId = "Metadata/Monsters/FaridunLeague/FaridunWildBoss/FaridunWildBoss";

    public static readonly string[] AllMirageMonsterIds =
    [
        .. GuardMonsterIds,
        InitiatorWardenId,
        ChainWardenId,
        WildBossId,
    ];

    // Canonical Afarud <-> Maraketh unique pairs directly from Varashta's NPCTalk#3872-3881 and world.db
    public static readonly IReadOnlyList<MirageUniqueConversionPair> UniqueConversionPairs =
    [
        new("Saresh's Darkness", "Solerai's Radiance", "Metadata/Items/Belts/Belt2"),
        new("The Bane of Hope", "The Flame of Hope", "Metadata/Items/Weapons/TwoHandWeapons/Bows/BowM3"),
        new("Fleshrender", "Skysunder", "Metadata/Items/Weapons/TwoHandWeapons/TwoHandSwords/TwoHandSwordM3"),
        new("The Desecrated Chalice", "The Sacred Chalice", "Metadata/Items/Weapons/TwoHandWeapons/TwoHandMaces/TwoHandMaceM3"),
        new("Khatal's Weeping", "Khatal's Geyser", "Metadata/Items/Amulets/Amulet5"),
    ];

    static readonly Dictionary<string, string> AfarudToMaraketh =
        UniqueConversionPairs.ToDictionary(p => p.AfarudName, p => p.MarakethName, StringComparer.OrdinalIgnoreCase);

    static readonly Dictionary<string, string> MarakethToAfarud =
        UniqueConversionPairs.ToDictionary(p => p.MarakethName, p => p.AfarudName, StringComparer.OrdinalIgnoreCase);

    // Curated pool backed by client.db FaridunWishes / FaridunWishFamilies and real core stats
    public static readonly IReadOnlyList<MirageWishDefinition> WishCatalog =
    [
        new(
            "MapModWishMoreCurrency", "FaridunFullMap",
            "Wish for Wealth", "Желание Богатства",
            "+60% more Currency drops in Mirage & Currency cache",
            "+60% больше валюты в Мираже и тайник валюты",
            new Dictionary<uint, int> { [Stat.MapCurrencyDropChancePlusPctFinalFromFaridunWish] = 60 },
            "currency"),
        new(
            "MapModWishMoreScarabs", "FaridunFullMap",
            "Wish for Scarabs", "Желание Скарабеев",
            "+60% more Scarab drops in Mirage & Scarab cache",
            "+60% больше скарабеев в Мираже и тайник скарабеев",
            new Dictionary<uint, int> { [Stat.MapScarabDropChancePlusPctFinalFromFaridunWish] = 60 },
            "scarab"),
        new(
            "MapModWishMoreDivCards", "FaridunFullMap",
            "Wish for Foreknowledge", "Желание Пророчества",
            "+60% more Divination Cards in Mirage & Card cache",
            "+60% больше гадальных карт в Мираже и тайник карт",
            new Dictionary<uint, int> { [Stat.MapDivinationCardDropChancePlusPctFinalFromFaridunWish] = 60 },
            "card"),
        new(
            "MapModWishMoreRarity", "FaridunFullMap",
            "Wish for Treasures", "Желание Сокровищ",
            "+100% Item Rarity & +20% Item Quantity in Mirage",
            "+100% редкости и +20% количества предметов в Мираже",
            new Dictionary<uint, int> { [Stat.MapItemDropRarityPlusPct] = 100, [Stat.MapItemDropQuantityPlusPct] = 20 },
            "unique"),
        new(
            "MapModWishPackSize", "FaridunFullMap",
            "Wish for Hordes", "Желание Орд",
            "+20% Monster Pack Size & +15% Item Quantity in Mirage",
            "+20% размера групп монстров и +15% количества предметов",
            new Dictionary<uint, int> { [Stat.MapPackSizePlusPct] = 20, [Stat.MapItemDropQuantityPlusPct] = 15 },
            "currency"),
        new(
            "MapModWishGoldFind", "FaridunFullMap",
            "Wish for Gold", "Желание Золота",
            "+120% Gold found & bonus Fountain of Wealth",
            "+120% золота и дополнительный Фонтан Богатства",
            new Dictionary<uint, int> { [Stat.MapGoldFoundPlusPct] = 120 },
            "gold"),
        new(
            "MapModWishUniqueStrongbox", "FaridunFullMap",
            "Wish for Troves", "Желание Кладов",
            "+2 Strongboxes with Faridun guard packs in Mirage",
            "+2 ларца с группами Фаридун внутри Миража",
            new Dictionary<uint, int> { [Stat.MapNumExtraStrongboxes] = 2, [Stat.MapStrongboxesContainXFaridunPacks] = 2 },
            "currency"),
        new(
            "MapModWishExperienceGain", "FaridunFullMap",
            "Wish for Knowledge", "Желание Знаний",
            "+40% Experience gain & +15% Item Quantity in Mirage",
            "+40% опыта и +15% количества предметов в Мираже",
            new Dictionary<uint, int> { [Stat.MapExperienceGainPlusPct] = 40, [Stat.MapItemDropQuantityPlusPct] = 15 },
            "currency"),
        new(
            "MapModWishZarokhPacks", "FaridunFullMap",
            "Wish for Meddling", "Желание Зароха",
            "Afarud Shrines (100%), Tormented Deserters (100%) & Zarokh anomaly",
            "Алтари Афаруд (100%), Духи-дезертиры (100%) и аномалия Зароха",
            new Dictionary<uint, int> { [Stat.MapShrinesPctChanceToBeFaridun] = 100, [Stat.MapFaridunTormentedSpiritPctChanceToBeDeserter] = 100 },
            "mixed"),
        new(
            "CacheWishRedCoin", "JewelCache",
            "Wish for Flame", "Желание Пламени",
            "+25% more Currency & guaranteed Coin of Power on Mirage clear",
            "+25% больше валюты и гарантированная Coin of Power за зачистку",
            new Dictionary<uint, int> { [Stat.MapCurrencyDropChancePlusPctFinalFromFaridunWish] = 25 },
            "coin", CoinPowerRedId),
        new(
            "CacheWishBlueCoin", "JewelCache",
            "Wish for Tides", "Желание Приливов",
            "+25% more Currency & guaranteed Coin of Knowledge on Mirage clear",
            "+25% больше валюты и гарантированная Coin of Knowledge за зачистку",
            new Dictionary<uint, int> { [Stat.MapCurrencyDropChancePlusPctFinalFromFaridunWish] = 25 },
            "coin", CoinKnowledgeBlueId),
        new(
            "CacheWishGreenCoin", "JewelCache",
            "Wish for Sands", "Желание Песков",
            "+25% more Currency & guaranteed Coin of Skill on Mirage clear",
            "+25% больше валюты и гарантированная Coin of Skill за зачистку",
            new Dictionary<uint, int> { [Stat.MapCurrencyDropChancePlusPctFinalFromFaridunWish] = 25 },
            "coin", CoinSkillGreenId),
        new(
            "CacheWishCurrency", "JewelCache",
            "Wish for Fortune", "Желание Удачи",
            "+40% more Currency & bonus Djinn-Touched Vaal Orb roll",
            "+40% больше валюты и бонусный шанс на Djinn-Touched Vaal Orb",
            new Dictionary<uint, int> { [Stat.MapCurrencyDropChancePlusPctFinalFromFaridunWish] = 40 },
            "vaal", DjinnVaalOrbId),
        new(
            "MapModWishMoreMapDrops", "FaridunFullMap",
            "Wish for Horizons", "Желание Горизонтов",
            "+25% Item Quantity & bonus Astrolabe reward cache",
            "+25% количества предметов и бонусный тайник с Астролябией",
            new Dictionary<uint, int> { [Stat.MapItemDropQuantityPlusPct] = 25 },
            "astrolabe"),
        new(
            "CacheWishUniqueJewel", "JewelCache",
            "Wish for Eminence", "Желание Величия",
            "+80% Item Rarity & Jewel / Unique reward cache",
            "+80% редкости предметов и тайник самоцветов / уников",
            new Dictionary<uint, int> { [Stat.MapItemDropRarityPlusPct] = 80 },
            "unique"),
    ];

    // Live PR #2440 Faridun league variant target stats applied inside recreated Mirage copies (without double-counting)
    static readonly (uint StatId, int TargetValue)[] MirageLeagueVariantStats =
    [
        (Stat.MapShrinesPctChanceToBeFaridun, 100),
        (Stat.MapStrongboxesContainXFaridunPacks, 2),
        (Stat.MapFaridunTormentedSpiritPctChanceToBeDeserter, 100),
        (Stat.MapBeyondFaridunRecreateEnabled, 1),
        (Stat.MapHarvestPctChanceForFaridunSeed, 50),
        (Stat.MapRitualFaridunPctChanceFaridunReward, 50),
        (Stat.MapLegionFaridunReplaceMarakethFaction, 1),
        (Stat.MapRogueExilePctChanceToBeFaridun, 100),
        (Stat.MapExpeditionPctChanceLogbooksDropWithFaridunImplicit, 50),
        (Stat.MapBlightFaridunAdditionalSpecialLane, 1),
        (Stat.MapBreachFaridunEmpoweredMonsters, 1),
        (Stat.MapBreachFaridunSpecialModifiersEnabled, 1),
        (Stat.MapAbyssFaridunSurpriseEnabled, 1),
        (Stat.MapAbyssFaridunSpirePctChanceToDropSpecialAbyssBelt, 50),
        (Stat.MapDeliriumFaridunAdditionalMonsterSpawners, 2),
        (Stat.MapUltimatumFaridunSpecialModifiersEnabled, 1),
        (Stat.MapUltimatumFaridunPctChanceCatalystRewardsConvertedToNewType, 50),
        (Stat.MapFaridunVillageEncounterChancePct, 50),
    ];

    // Always-visible Varashta dialogue option indices (client.db NPCTalk rows 3866..3870) mapped to Wish #1..#5
    static readonly int[] VarashtaDialogueOptionIndices = [2, 3, 4, 5, 6];
    static readonly string[] VarashtaDialogueOptionNames =
    [
        "Breaking the Chain",
        "The Broken Chain",
        "The Afarud",
        "Zarokh",
        "Prison of Time",
    ];

    static readonly string[] ExcludedAreaTokens =
    [
        "town",
        "hideout",
        "labyrinth",
        "lab_",
        "shaper",
        "elder",
        "sirus",
        "maven",
        "exarch",
        "eater",
        "cleansingfire",
        "tangle",
        "cortex",
        "synthesis",
        "atziri",
        "izaro",
        "sanctum",
        "delve",
        "heist",
        "simulacrum",
        "affliction",
        "betrayal",
        "classictreasury",
        "mapatlasencounter_perandus",
        "faridunleagueboss",
        "pinnacle",
        "uber",
        "bossarena",
        "crucible",
        "menagerie",
        "epilogue",
        "aspiration",
        "tutorial",
        "deepwater",
    ];

    static readonly Task<bool> FalseTask = Task.FromResult(false);
    static readonly Task<bool> TrueTask = Task.FromResult(true);
    static readonly Lazy<byte> FaridunRulesetRowCache = new(LoadFaridunRulesetRow);
    static readonly Lazy<IReadOnlyDictionary<string, ushort>> FaridunWishRowsCache = new(LoadFaridunWishRows);
    static readonly uint ZarokhRandomNumberVar = QuestObject.VariableHash("RandomNumber");
    static readonly uint ZarokhRandomHeightOffsetVar = QuestObject.VariableHash("RandomHeightOffset");

    public sealed record MirageChestSpec(
        string ChestId,
        string Name,
        string? InheritsFrom,
        string? Model,
        QuestObjectTypes.Info Info,
        StateMachineData? InitialStateMachine,
        int StateMachineIndex);

    sealed record ClientRegisterCache(
        object Key,
        HashSet<string> MiscObjectPaths,
        Dictionary<string, (string Name, string? InheritsFrom, string? Model)> ChestRows,
        ConcurrentDictionary<string, MirageChestSpec?> ResolvedChests);

    static volatile ClientRegisterCache? _registerCache;

    sealed class ClickDebounceState
    {
        public uint LastObjectId;
        public long LastObjectTick;
        public long LastPortalTick;
        public long LastReminderTick;
        public long LastMapDeviceHintTick;
        public bool HasMapDeviceHintTick;
    }

    public sealed class SourceEncounterState
    {
        public readonly object Gate = new();
        public bool Initialized;
        public bool Spawned;
        public string AreaId = "";
        public string? SkipReason;
        public byte AreaLevel;
        public ushort SourceAreaHash;
        public ulong SourceInstanceNumber;
        public int InitiatorX;
        public int InitiatorY;
        public int PortalX;
        public int PortalY;
        public int VarashtaX;
        public int VarashtaY;
        public uint InitiatorObjectId;
        public uint PortalObjectId;
        public bool InitiatorActivated;
        public bool VarashtaSpawned;
        public bool PortalSpawned;
        public bool PortalOpen;
        public List<MirageWishDefinition> OfferedWishes = [];
        public List<MirageWishDefinition> NativeChoices = [];
        public MirageWishDefinition? SelectedWish;
        internal sealed record NpcRef(uint Id);
        internal readonly ConditionalWeakTable<Player, NpcRef> VarashtaByPlayer = new();
    }

    internal sealed class MirageChainNode
    {
        public int Index;
        public uint ChainObjectId;
        public uint AnchorObjectId;
        public int X;
        public int Y;
        public bool Broken;
        public uint WardenMonsterId;
    }

    internal sealed class MirageCacheNode
    {
        public uint ObjectId;
        public string ChestType = RewardCacheChestId;
        public int X;
        public int Y;
        public bool Opened;
        public bool IsFinalCache;
    }

    public sealed class MirageRunState
    {
        public readonly object Gate = new();
        public bool Populated;
        public ushort ReturnAreaHash;
        public ulong ReturnInstanceNumber;
        public int ReturnX;
        public int ReturnY;
        public byte AreaLevel;
        public MirageWishDefinition? Wish;
        public uint ReturnPortalObjectId;
        public int ReturnPortalX;
        public int ReturnPortalY;
        public uint FountainObjectId;
        public int FountainX;
        public int FountainY;
        public bool FountainUsed;
        public uint ZarokhObjectId;
        public int ZarokhX;
        public int ZarokhY;
        public bool ZarokhActivated;
        internal readonly Dictionary<uint, MirageChainNode> ChainsById = [];
        internal readonly Dictionary<uint, MirageCacheNode> CachesById = [];
        public int TotalChains;
        public int BrokenChains;
        public bool CompletionRewarded;
        public bool BossKeyRolledOnBoss;
    }

    public sealed record PendingMirageHandoff(
        string CharacterKey,
        ushort SourceAreaHash,
        ulong SourceInstanceNumber,
        int ReturnX,
        int ReturnY,
        byte AreaLevel,
        MirageWishDefinition Wish,
        long CreatedTick);

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly ConditionalWeakTable<InstanceState, SourceEncounterState> _sourceEncounters = new();
    readonly ConditionalWeakTable<InstanceState, MirageRunState> _mirageRuns = new();
    readonly ConditionalWeakTable<Player, StrongBox<bool>> _faridunRulesAttached = new();
    readonly ConditionalWeakTable<Player, ClickDebounceState> _clickDebounce = new();
    readonly ConcurrentDictionary<string, PendingMirageHandoff> _pendingHandoffs = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<ulong, MirageRunState> _mirageRunsByInstanceNumber = new();
    readonly ConcurrentDictionary<uint, byte> _seenMirageBossKills = new();
    readonly Lazy<IReadOnlyDictionary<int, int>> _lifeScalingByLevel = new(LoadLifeScalingPerLevel);
    readonly Lazy<HashSet<uint>> _wishCoinHashes;

    internal Func<Player, byte[], string?, Task>? PacketSink { get; set; }
    internal Func<Player, string, Task>? TellSink { get; set; }
    internal Func<long>? ClockMs { get; set; }

    uint _blackBaryaHash;
    IDisposable? _areaRulesetSub;
    IDisposable? _rulesetActionSub;
    IDisposable? _commandsBuildingSub;
    IDisposable? _mapDeviceOpenedSub;
    IDisposable? _areaPopulatedSub;
    IDisposable? _playerEnteredSub;
    IDisposable? _playerLeavingSub;
    IDisposable? _playerDiedSub;
    IDisposable? _npcTalkSub;
    IDisposable? _npcOptionSub;
    IDisposable? _objectUseSub;
    IDisposable? _transferResolvedSub;
    IDisposable? _transferFailedSub;
    IDisposable? _mapClosedSub;
    IDisposable? _monsterSpawnStatsSub;
    IDisposable? _monsterKilledSub;
    IDisposable? _dropsSub;
    IDisposable? _chestDropsSub;
    IDisposable? _currencyUseSub;
    IDisposable? _mirroredCurrencyUseSub;
    int _disposed;

    public MirageRestoredEngine(BalanceStudioState state, Action<string> log)
    {
        _state = state;
        _log = log;
        _wishCoinHashes = new Lazy<HashSet<uint>>(BuildWishCoinHashes);
    }

    public bool IsRegistered =>
        _areaPopulatedSub is not null
        && _areaRulesetSub is not null
        && _rulesetActionSub is not null
        && _commandsBuildingSub is not null
        && _mapDeviceOpenedSub is not null
        && _disposed == 0;

    public void Register(string ownerId)
    {
        if (_disposed != 0) return;
        string id = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio-mirage" : ownerId;
        _areaRulesetSub ??= GameEvents.AreaRuleset.Add(id, OnAreaRuleset);
        _rulesetActionSub ??= GameEvents.RulesetAction(ResolveFaridunRulesetRow()).Add(id, OnFaridunRulesetAction);
        _commandsBuildingSub ??= GameEvents.CommandsBuilding.Add(id, OnCommandsBuilding);
        _mapDeviceOpenedSub ??= GameEvents.MapDeviceOpened.Add(id, OnMapDeviceOpened);
        _areaPopulatedSub ??= GameEvents.AreaPopulated.Add(id, OnAreaPopulated);
        _playerEnteredSub ??= GameEvents.PlayerEntered.Add(id, OnPlayerEntered);
        _playerLeavingSub ??= GameEvents.PlayerLeaving.Add(id, OnPlayerLeaving);
        _playerDiedSub ??= GameEvents.PlayerDied.Add(id, OnPlayerDied);
        _npcTalkSub ??= GameEvents.NpcTalk.Add(id, OnNpcTalk);
        _npcOptionSub ??= GameEvents.NpcOption.Add(id, OnNpcOption);
        _objectUseSub ??= GameEvents.ObjectUse.Add(id, OnObjectUse);
        _transferResolvedSub ??= GameEvents.TransferResolved.Add(id, OnTransferResolved);
        _transferFailedSub ??= GameEvents.TransferFailed.Add(id, OnTransferFailed);
        _mapClosedSub ??= GameEvents.MapClosed.Add(id, OnMapClosed);
        _monsterSpawnStatsSub ??= GameEvents.MonsterSpawnStats.Add(id, OnMonsterSpawnStats);
        _monsterKilledSub ??= GameEvents.MonsterKilled.Add(id, OnMonsterKilled);
        _dropsSub ??= GameEvents.Drops.Add(id, OnDrops);
        _chestDropsSub ??= GameEvents.ChestDrops.Add(id, OnChestDrops);
        _currencyUseSub ??= GameEvents.CurrencyUse.Add(id, OnCurrencyUse);
        _mirroredCurrencyUseSub ??= GameEvents.MirroredCurrencyUse.Add(id, OnMirroredCurrencyUse);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _areaRulesetSub?.Dispose(); _areaRulesetSub = null;
        _rulesetActionSub?.Dispose(); _rulesetActionSub = null;
        _commandsBuildingSub?.Dispose(); _commandsBuildingSub = null;
        _mapDeviceOpenedSub?.Dispose(); _mapDeviceOpenedSub = null;
        _areaPopulatedSub?.Dispose(); _areaPopulatedSub = null;
        _playerEnteredSub?.Dispose(); _playerEnteredSub = null;
        _playerLeavingSub?.Dispose(); _playerLeavingSub = null;
        _playerDiedSub?.Dispose(); _playerDiedSub = null;
        _npcTalkSub?.Dispose(); _npcTalkSub = null;
        _npcOptionSub?.Dispose(); _npcOptionSub = null;
        _objectUseSub?.Dispose(); _objectUseSub = null;
        _transferResolvedSub?.Dispose(); _transferResolvedSub = null;
        _transferFailedSub?.Dispose(); _transferFailedSub = null;
        _mapClosedSub?.Dispose(); _mapClosedSub = null;
        _monsterSpawnStatsSub?.Dispose(); _monsterSpawnStatsSub = null;
        _monsterKilledSub?.Dispose(); _monsterKilledSub = null;
        _dropsSub?.Dispose(); _dropsSub = null;
        _chestDropsSub?.Dispose(); _chestDropsSub = null;
        _currencyUseSub?.Dispose(); _currencyUseSub = null;
        _mirroredCurrencyUseSub?.Dispose(); _mirroredCurrencyUseSub = null;
        _pendingHandoffs.Clear();
        _mirageRunsByInstanceNumber.Clear();
        _seenMirageBossKills.Clear();
    }

    // ---- Static / Pure Eligibility & Calculation Helpers (covered by StudioChecks) ----

    public static string? EvaluateSourceSkipReason(string? areaId, bool isMapAreaFlag, bool isCampaignCombat, int areaLevel, int minAreaLevel)
    {
        if (isCampaignCombat) return "campaign_area";
        if (!isMapAreaFlag || string.IsNullOrWhiteSpace(areaId)) return "not_map_area";
        string id = areaId.Trim();
        if (!id.StartsWith("Map", StringComparison.OrdinalIgnoreCase)) return "not_map_area";
        for (int i = 0; i < ExcludedAreaTokens.Length; i++)
        {
            if (id.Contains(ExcludedAreaTokens[i], StringComparison.OrdinalIgnoreCase))
                return "excluded_area";
        }
        int minLvl = Math.Clamp(minAreaLevel, MirageRestoredConfig.MinAreaLevelLimit, MirageRestoredConfig.MaxAreaLevelLimit);
        if (areaLevel < minLvl) return $"area_level_too_low({areaLevel}<{minLvl})";
        return null;
    }

    public static bool IsEligibleSourceMapAreaId(string? areaId, bool isMapAreaFlag, int areaLevel, int minAreaLevel) =>
        EvaluateSourceSkipReason(areaId, isMapAreaFlag, isCampaignCombat: false, areaLevel, minAreaLevel) is null;

    internal bool TryGetSourceState(InstanceState instance, out SourceEncounterState? state) =>
        _sourceEncounters.TryGetValue(instance, out state);

    internal bool TryGetMirageRun(InstanceState instance, out MirageRunState? run) =>
        _mirageRuns.TryGetValue(instance, out run);

    public static byte ResolveFaridunRulesetRow() => FaridunRulesetRowCache.Value;

    public static bool TryGetFaridunWishRow(string wishId, out ushort row) =>
        FaridunWishRowsCache.Value.TryGetValue(wishId, out row);

    public bool HasFaridunRulesAttached(Player player) =>
        _faridunRulesAttached.TryGetValue(player, out var box) && box.Value;

    /// <summary>
    /// Native <c>FaridunChoicesWindow</c> allocates exactly 3 card widgets and indexes them without bounds checking;
    /// always normalize the wire list to exactly 3 distinct wishes present in <c>FaridunWishes.dat</c>.
    /// </summary>
    public static List<MirageWishDefinition> NormalizeNativeWishChoices(IReadOnlyList<MirageWishDefinition> offered)
    {
        var result = new List<MirageWishDefinition>(NativeWishChoiceCount);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        bool hasTable = FaridunWishRowsCache.Value.Count > 0;

        void TryAdd(MirageWishDefinition wish)
        {
            if (result.Count >= NativeWishChoiceCount) return;
            if (!seen.Add(wish.Id)) return;
            if (hasTable && !FaridunWishRowsCache.Value.ContainsKey(wish.Id)) return;
            result.Add(wish);
        }

        for (int i = 0; i < offered.Count && result.Count < NativeWishChoiceCount; i++)
            TryAdd(offered[i]);
        for (int i = 0; i < WishCatalog.Count && result.Count < NativeWishChoiceCount; i++)
            TryAdd(WishCatalog[i]);
        return result;
    }

    /// <summary>
    /// Builds the native <c>S-&gt;C 0x02c9</c> ruleset 168 (<c>FaridunRules</c>) sub-id 1 payload:
    /// <c>u8 0x01, u8 0x03, 3 x u16 LE</c> 0-based <c>FaridunWishes</c> row indices.
    /// Client <c>FaridunChoicesWindow::OnWishesReceived</c> opens the 3-card Wish screen automatically.
    /// </summary>
    public static byte[]? TryBuildFaridunChoicesPacket(
        IReadOnlyList<MirageWishDefinition> offered,
        out List<MirageWishDefinition> displayed)
    {
        displayed = NormalizeNativeWishChoices(offered);
        if (displayed.Count != NativeWishChoiceCount) return null;

        Span<byte> payload = stackalloc byte[2 + NativeWishChoiceCount * 2];
        payload[0] = FaridunRulesSubIdShowWishes;
        payload[1] = NativeWishChoiceCount;
        for (int i = 0; i < NativeWishChoiceCount; i++)
        {
            if (!TryGetFaridunWishRow(displayed[i].Id, out ushort row))
                return null;
            int offset = 2 + i * 2;
            payload[offset] = (byte)(row & 0xFF);
            payload[offset + 1] = (byte)(row >> 8);
        }
        return InstanceRulesets.Data(ResolveFaridunRulesetRow(), payload);
    }

    public static bool IsRecreatedMirageStats(IReadOnlyDictionary<uint, int>? areaStats) =>
        areaStats is not null && areaStats.TryGetValue(Stat.MapIsDjinnRecreatedArea, out int v) && v > 0;

    public bool IsRecreatedMirage(Player player)
    {
        if (player.Instance is { } inst)
        {
            if (IsRecreatedMirageStats(inst.KeptAreaStats)) return true;
            if (_mirageRuns.TryGetValue(inst, out _)) return true;
            if (player.InstanceNumber != 0 && _mirageRunsByInstanceNumber.ContainsKey(player.InstanceNumber)) return true;
        }
        return Game.MapModsOf(player)?.Get(Stat.MapIsDjinnRecreatedArea) > 0;
    }

    public static bool ShouldSpawnForSeed(MirageRestoredConfig cfg, int seed)
    {
        if (!cfg.Enabled) return false;
        if (cfg.GuaranteeOnMaps || cfg.BaseChancePct >= 100.0) return true;
        if (cfg.BaseChancePct <= 0.0) return false;
        var rng = new Random(unchecked(seed ^ 0x4D495241));
        return rng.NextDouble() * 100.0 < cfg.BaseChancePct;
    }

    public static List<MirageWishDefinition> RollWishes(int count, Random rng)
    {
        int target = Math.Clamp(count, MirageRestoredConfig.MinWishChoicesCount, Math.Min(MirageRestoredConfig.MaxWishChoicesCount, WishCatalog.Count));
        var pool = new List<MirageWishDefinition>(WishCatalog);
        var chosen = new List<MirageWishDefinition>(target);
        for (int i = 0; i < target && pool.Count > 0; i++)
        {
            int idx = rng.Next(pool.Count);
            chosen.Add(pool[idx]);
            pool.RemoveAt(idx);
        }
        return chosen;
    }

    public static Dictionary<uint, int> BuildMirageExtraStats(
        MirageRestoredConfig cfg,
        MirageWishDefinition wish,
        IReadOnlyDictionary<uint, int>? existingSourceStats)
    {
        var extra = new Dictionary<uint, int>
        {
            [Stat.MapIsDjinnRecreatedArea] = 1,
        };

        void SetDeltaToAtLeast(uint statId, int target)
        {
            int already = existingSourceStats?.GetValueOrDefault(statId) ?? 0;
            int inExtra = extra.GetValueOrDefault(statId);
            int missing = target - (already + inExtra);
            if (missing > 0)
                extra[statId] = inExtra + missing;
        }

        if (cfg.EnableFaridunDaemon)
            SetDeltaToAtLeast(Stat.MapEnableFaridunDaemon, 1);

        if (cfg.ApplyFaridunLeagueVariants)
        {
            for (int i = 0; i < MirageLeagueVariantStats.Length; i++)
            {
                var (statId, target) = MirageLeagueVariantStats[i];
                SetDeltaToAtLeast(statId, target);
            }
        }

        foreach (var (statId, delta) in wish.ExtraStats)
        {
            if (delta == 0) continue;
            if (statId is Stat.MapShrinesPctChanceToBeFaridun or Stat.MapFaridunTormentedSpiritPctChanceToBeDeserter)
                SetDeltaToAtLeast(statId, delta);
            else
                extra[statId] = extra.GetValueOrDefault(statId) + delta;
        }

        return extra;
    }

    public static PendingTransfer BuildMirageEnterTransfer(
        ushort sourceAreaHash,
        InstanceState sourceInstance,
        uint sourceSeed,
        MirageRestoredConfig cfg,
        MirageWishDefinition wish,
        Action<ControlResponse>? onDone = null)
    {
        var extra = BuildMirageExtraStats(cfg, wish, sourceInstance.KeptAreaStats);
        return new PendingTransfer(sourceAreaHash, Instance: 0, New: true, AtSpawn: true)
        {
            HoldsPrevious = true,
            LoadingScreen = MirageLoadingScreen,
            CopyOf = new InstanceCopy(sourceInstance, sourceSeed) { ExtraStats = extra },
            // Leave Map null so Travel.cs inherits copy.Source.Map without double-counting ExtraStats.
            Map = null,
            Done = onDone,
        };
    }

    public static PendingTransfer BuildMirageReturnTransfer(MirageRunState run) =>
        new(run.ReturnAreaHash, run.ReturnInstanceNumber, New: false, AtSpawn: false, ArriveAt: (run.ReturnX, run.ReturnY));

    public static bool TryValidateBlackBaryaMapKey(ItemCatalog items, MapDevice devices, out ItemCatalog.BaseType? keyType, out MapDevice.Opening? opening)
    {
        keyType = items.ById(BlackBaryaId);
        opening = null;
        if (keyType is not { Supported: true }) return false;
        if (!devices.OpensWithoutMap([keyType.Row])) return false;
        var slot = new MapDevice.Slot(keyType.Hash, keyType.Class, keyType.Name, keyType.Row, [], 0)
        {
            BaseId = keyType.Id,
            Components = keyType.Components,
            SourceItem = ItemCatalog.Create(keyType),
        };
        opening = devices.Check([slot], out _);
        return opening is not null && string.Equals(opening.Area.Id, SareshBossAreaId, StringComparison.Ordinal);
    }

    public static bool TryGetEssenceOfDesolationStatus(ItemCatalog items, out ItemCatalog.BaseType? baseType, out bool retiredInWorldDb)
    {
        baseType = items.ById(EssenceDesolationId);
        retiredInWorldDb = ItemDrops.IsRetired(EssenceDesolationId);
        return baseType is { Supported: true };
    }

    // ---- Zero-Allocation Hot-Path Hooks ----

    /// <summary>
    /// Attaches <c>FaridunRules</c> (<c>Rulesets.dat</c> row 168 / 0xa8) in <c>S-&gt;C 0x001d</c> BEFORE <c>0x0021 EnterArea</c>
    /// so <c>FaridunChoicesWindow::OnInstanceChanged</c> binds <c>ClientFaridun*</c> cleanly on entry and re-entry.
    /// </summary>
    internal (byte Row, byte? PreloadGroup)? OnAreaRuleset(Player player)
    {
        if (_disposed != 0) return null;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return null;
        if (IsRecreatedMirage(player)) return null;

        string areaId = player.Layout.Id ?? "";
        bool isMap = ServerLevels.IsMapArea(areaId) || (Game.MapDevices?.IsMapArea(player.Layout.Hash) ?? false);
        bool isCampaign = Game.IsCampaignCombatArea(areaId);
        if (EvaluateSourceSkipReason(areaId, isMap, isCampaign, areaLevel: 100, minAreaLevel: 1) is not null)
            return null;

        _faridunRulesAttached.AddOrUpdate(player, new StrongBox<bool>(true));
        return (ResolveFaridunRulesetRow(), null);
    }

    internal Task<bool> OnFaridunRulesetAction(Player player, ReadOnlyMemory<byte> payload)
    {
        if (_disposed != 0) return FalseTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return FalseTask;
        if (payload.Length < 2 || payload.Span[0] != FaridunRulesActionChooseWish) return FalseTask;
        if (player.Instance is not { } instance || !_sourceEncounters.TryGetValue(instance, out var st))
            return FalseTask;

        int wishIdx = payload.Span[1];
        return HandleSelectNativeWishAsync(player, st, wishIdx);
    }

    internal ChatCommands OnCommandsBuilding(ChatCommands commands, Player? player)
    {
        if (_disposed != 0) return commands;
        commands.TryAdd(
            SareshCommandName,
            "/saresh (open Saresh boss portals using The Black Barya in your Map Device or inventory)",
            _ => player is null ? Task.CompletedTask : HandleSareshCommandAsync(player, commands));
        commands.TryAdd(
            BaryaCommandAlias,
            "/barya (alias for /saresh — open Saresh boss portals using The Black Barya)",
            _ => player is null ? Task.CompletedTask : HandleSareshCommandAsync(player, commands));
        return commands;
    }

    /// <summary>
    /// Strict O(1) zero-allocation early exit when Restored Mirage is disabled.
    /// When enabled and the player has <c>The Black Barya</c> in the Map Device or MainInventory,
    /// emits one debounced <c>InstanceChat.ChatLine</c> hint pointing to <c>/saresh</c>.
    /// </summary>
    internal Task OnMapDeviceOpened(Player player)
    {
        if (_disposed != 0) return Task.CompletedTask;
        if (!_state.Current.EffectiveMirageRestored.Enabled) return Task.CompletedTask;
        return HandleMapDeviceOpenedAsync(player);
    }

    internal Task OnAreaPopulated(AreaPopulated area)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return Task.CompletedTask;
        return HandleAreaPopulatedAsync(area, cfg);
    }

    internal Task OnPlayerEntered(Player player)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return Task.CompletedTask;
        return HandlePlayerEnteredAsync(player, cfg);
    }

    internal Task OnPlayerLeaving(Player player, string why)
    {
        if (_disposed != 0) return Task.CompletedTask;
        _faridunRulesAttached.Remove(player);
        _clickDebounce.Remove(player);
        if (player.Instance is { } inst && _sourceEncounters.TryGetValue(inst, out var st))
        {
            lock (st.Gate)
                st.VarashtaByPlayer.Remove(player);
        }
        return Task.CompletedTask;
    }

    internal Task OnPlayerDied(Player player, uint killerId)
    {
        if (_disposed != 0) return Task.CompletedTask;
        // Clear pending handoff if player died before transfer completed; keep active Mirage return portal intact.
        string charKey = CharacterKeyOf(player);
        if (!string.IsNullOrEmpty(charKey))
            _pendingHandoffs.TryRemove(charKey, out _);
        return Task.CompletedTask;
    }

    internal Task OnTransferResolved(Player player, PendingTransfer transfer, ControlResponse response)
    {
        if (_disposed != 0) return Task.CompletedTask;
        string charKey = CharacterKeyOf(player);
        if (string.IsNullOrEmpty(charKey)) return Task.CompletedTask;
        if (transfer.CopyOf is null || transfer.LoadingScreen != MirageLoadingScreen) return Task.CompletedTask;

        if (!_pendingHandoffs.TryRemove(charKey, out var handoff))
            return Task.CompletedTask;

        if (response.Ok && response.Instance != 0)
        {
            var run = new MirageRunState
            {
                ReturnAreaHash = handoff.SourceAreaHash,
                ReturnInstanceNumber = handoff.SourceInstanceNumber,
                ReturnX = handoff.ReturnX,
                ReturnY = handoff.ReturnY,
                AreaLevel = handoff.AreaLevel,
                Wish = handoff.Wish,
            };
            _mirageRunsByInstanceNumber[response.Instance] = run;
        }
        return Task.CompletedTask;
    }

    internal Task OnTransferFailed(Player player)
    {
        if (_disposed != 0) return Task.CompletedTask;
        string charKey = CharacterKeyOf(player);
        if (!string.IsNullOrEmpty(charKey))
            _pendingHandoffs.TryRemove(charKey, out _);
        return Task.CompletedTask;
    }

    internal Task OnMapClosed(Player player, MapDevice.OpenMap map)
    {
        if (_disposed != 0) return Task.CompletedTask;
        if (map.Instance != 0)
        {
            _mirageRunsByInstanceNumber.TryRemove(map.Instance, out _);
            foreach (var kv in _mirageRunsByInstanceNumber)
            {
                if (kv.Value.ReturnInstanceNumber == map.Instance)
                    _mirageRunsByInstanceNumber.TryRemove(kv.Key, out _);
            }
        }
        return Task.CompletedTask;
    }

    internal Task<bool> OnNpcTalk(Player player, uint npcId, SpawnedNpc npc)
    {
        if (_disposed != 0) return FalseTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return FalseTask;
        if (!string.Equals(npc.Npc.Id, VarashtaNpcId, StringComparison.Ordinal)) return FalseTask;
        if (player.Instance is not { } instance || !_sourceEncounters.TryGetValue(instance, out var st))
            return FalseTask;

        bool isOurs;
        lock (st.Gate)
            isOurs = st.VarashtaByPlayer.TryGetValue(player, out var expected) && expected.Id == npcId;
        if (!isOurs) return FalseTask;

        return HandleVarashtaTalkAsync(player, st);
    }

    internal Task<bool> OnNpcOption(NpcOption option)
    {
        if (_disposed != 0) return FalseTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return FalseTask;
        var player = option.Player;
        if (player.Instance is not { } instance || !_sourceEncounters.TryGetValue(instance, out var st))
            return FalseTask;
        if (!option.Npc.Contains("Varashta", StringComparison.OrdinalIgnoreCase))
            return FalseTask;

        int? wishIdx = ResolveWishIndexFromNpcOption(option, st);
        if (wishIdx is null) return FalseTask;
        return HandleSelectWishAsync(player, st, wishIdx.Value, closeNpcDialogue: true);
    }

    internal Task<bool> OnObjectUse(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (_disposed != 0) return FalseTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return FalseTask;
        if (player.Instance is not { } instance || use.TargetId == 0) return FalseTask;

        if (_sourceEncounters.TryGetValue(instance, out var src))
        {
            uint initId, portalId;
            lock (src.Gate)
            {
                initId = src.InitiatorObjectId;
                portalId = src.PortalObjectId;
            }
            if (use.TargetId == initId)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleSourceInitiatorUseAsync(player, src, requestedAt);
            }
            if (use.TargetId == portalId)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleSourcePortalUseAsync(player, src, cfg, requestedAt);
            }
        }

        if (_mirageRuns.TryGetValue(instance, out var run))
        {
            uint retId, fountainId, zarokhId;
            MirageChainNode? chain;
            MirageCacheNode? cache;
            lock (run.Gate)
            {
                retId = run.ReturnPortalObjectId;
                fountainId = run.FountainObjectId;
                zarokhId = run.ZarokhObjectId;
                run.ChainsById.TryGetValue(use.TargetId, out chain);
                run.CachesById.TryGetValue(use.TargetId, out cache);
            }
            if (use.TargetId == retId)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleReturnPortalUseAsync(player, run, requestedAt);
            }
            if (chain is not null)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleAstralChainUseAsync(player, run, chain, cfg, requestedAt);
            }
            if (cache is not null)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleMirageCacheUseAsync(player, run, cache, cfg, use, requestedAt);
            }
            if (use.TargetId == fountainId)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleFountainUseAsync(player, run, cfg, use, requestedAt);
            }
            if (use.TargetId == zarokhId)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleZarokhSpawnerUseAsync(player, run, use, requestedAt);
            }
        }

        return FalseTask;
    }

    internal IReadOnlyDictionary<uint, int>? OnMonsterSpawnStats(Player player, string variety, MonsterRarity rarity)
    {
        if (_disposed != 0) return null;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return null;
        if (!variety.StartsWith("Metadata/Monsters/FaridunLeague/", StringComparison.Ordinal)) return null;
        if (!IsRecreatedMirage(player)) return null;
        int lvl = Math.Clamp(ResolveAreaLevel(player), 1, 100);
        if (!_lifeScalingByLevel.Value.TryGetValue(lvl, out int moreLife) || moreLife <= 0) return null;
        return new Dictionary<uint, int> { [MonsterModCatalog.EncounterLifeStat] = moreLife };
    }

    internal Task OnMonsterKilled(MonsterKill kill)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return Task.CompletedTask;
        if (kill.Player.Instance is not { } instance || !_mirageRuns.TryGetValue(instance, out var run))
            return Task.CompletedTask;
        if (kill.Monster.ObjectId == 0) return Task.CompletedTask;

        MirageChainNode? matched = null;
        lock (run.Gate)
        {
            foreach (var c in run.ChainsById.Values)
            {
                if (!c.Broken && c.WardenMonsterId == kill.Monster.ObjectId)
                {
                    matched = c;
                    break;
                }
            }
        }
        return matched is null ? Task.CompletedTask : BreakAstralChainAsync(kill.Player, run, matched, cfg);
    }

    internal void OnDrops(DropRoll roll)
    {
        if (_disposed != 0) return;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return;
        if (!IsRecreatedMirage(roll.Player)) return;
        HandleMirageMonsterDrops(roll, cfg);
    }

    internal void OnChestDrops(Player player, string kind, string id, List<ItemDrops.Drop> drops)
    {
        if (_disposed != 0) return;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return;
        if (!IsRecreatedMirage(player)) return;
        if (!id.Contains("Faridun", StringComparison.OrdinalIgnoreCase)) return;

        var items = Game.ItemsFor(player);
        var rng = Game.AreaRng(player);
        byte ilvl = (byte)Math.Clamp(ResolveAreaLevel(player), 1, 100);
        RollMirageBonusCurrencyDrops(items, cfg, ilvl, rng, drops, isBossOrCache: true);
    }

    internal Task OnCurrencyUse(CurrencyUseContext ctx)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled || !cfg.EnableWishCoins) return Task.CompletedTask;
        if (!_wishCoinHashes.Value.Contains(ctx.Currency.TypeHash)) return Task.CompletedTask;
        return HandleWishCoinUseAsync(ctx, cfg);
    }

    internal Task OnMirroredCurrencyUse(CurrencyUseContext ctx)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled || !cfg.EnableWishCoins) return Task.CompletedTask;
        if (!_wishCoinHashes.Value.Contains(ctx.Currency.TypeHash)) return Task.CompletedTask;

        ctx.Refusal = "mirrored";
        ctx.ErrorCode = InstanceItems.ItemErrorItemMirrored;
        if (!ctx.Preview)
            return TellAsync(ctx.Player, InGameText.L(
                "Нельзя применять монету желаний к отражённому предмету.",
                "Cannot use a Wish Coin on a mirrored item."));
        return Task.CompletedTask;
    }

    // ---- Source Map & Recreated Mirage Population ----

    async Task HandleAreaPopulatedAsync(AreaPopulated area, MirageRestoredConfig cfg)
    {
        var player = area.Player;
        if (player.Closed || player.LeavingArea || player.Instance is not { } instance) return;

        // Branch 1: Inside an already-recreated Mirage copy -> populate return portal, Astral Chains, Fountain, Zarokh!
        if (IsRecreatedMirage(player))
        {
            await PopulateMirageCopyAsync(area, instance, cfg).ConfigureAwait(false);
            return;
        }

        // Branch 2: Eligible ordinary Atlas map -> roll and spawn Mirage initiator + Varashta + DjinnPortal!
        string areaId = player.Layout.Id ?? "";
        int areaLevel = ResolveAreaLevel(player, area.Level);
        bool isMap = ServerLevels.IsMapArea(areaId) || (Game.MapDevices?.IsMapArea(player.Layout.Hash) ?? false);
        bool isCampaign = Game.IsCampaignCombatArea(areaId);
        bool looksLikeMap = isMap || areaId.StartsWith("Map", StringComparison.OrdinalIgnoreCase);

        var st = _sourceEncounters.GetOrCreateValue(instance);
        lock (st.Gate)
        {
            if (st.Initialized) return;
            st.Initialized = true;
            st.AreaId = areaId;
            st.AreaLevel = (byte)Math.Clamp(areaLevel, 1, 100);
        }

        string? skipReason = EvaluateSourceSkipReason(areaId, isMap, isCampaign, areaLevel, cfg.MinAreaLevel);
        if (skipReason is not null)
        {
            RecordSourceSkip(st, areaId, areaLevel, skipReason, logToConsole: looksLikeMap);
            return;
        }

        if (!ShouldSpawnForSeed(cfg, area.Seed))
        {
            RecordSourceSkip(st, areaId, areaLevel, $"chance_roll_missed({cfg.BaseChancePct:0.#}%)", logToConsole: true);
            return;
        }

        var rng = new Random(unchecked(area.Seed ^ 0x4D495241));
        var arrival = ResolveArrivalCell(player.Layout);
        var reach = ComputeReachable(player.Layout, arrival);
        var spot = PickMainMapSpot(player.Layout, area, area.Taken, rng, preferNearSpawn: true, reach: reach);
        if (spot is null)
        {
            RecordSourceSkip(st, areaId, areaLevel, "no_reachable_main_map_cell", logToConsole: true);
            return;
        }

        var (cx, cy) = spot.Value;
        await PlaceSourceEncounterAtAsync(player, instance, st, cfg, cx, cy, (byte)Math.Clamp(areaLevel, 1, 100), rng, announce: false, reach: reach)
            .ConfigureAwait(false);
    }

    void RecordSourceSkip(SourceEncounterState st, string areaId, int areaLevel, string reason, bool logToConsole)
    {
        lock (st.Gate)
        {
            st.Spawned = false;
            st.SkipReason = reason;
        }
        if (logToConsole)
            _log($"[mirage] {areaId} (lv{areaLevel}): skipped: {reason}");
    }

    async Task PlaceSourceEncounterAtAsync(
        Player player,
        InstanceState instance,
        SourceEncounterState st,
        MirageRestoredConfig cfg,
        int cx,
        int cy,
        byte areaLevel,
        Random rng,
        bool announce,
        bool[]? reach = null)
    {
        var wishes = RollWishes(cfg.WishChoicesCount, rng);
        var nativeChoices = NormalizeNativeWishChoices(wishes);
        var varashtaPos = FindSpacedMainMapCell(
            player.Layout, cx, cy,
            EncounterEntityMinSpacing, EncounterEntityMaxSpacing,
            [(cx, cy)], EncounterEntityMinSpacing, reach, rng.Next(360));
        var portalPos = FindSpacedMainMapCell(
            player.Layout, varashtaPos.X, varashtaPos.Y,
            EncounterEntityMinSpacing, EncounterEntityMaxSpacing,
            [(cx, cy), varashtaPos], EncounterEntityMinSpacing, reach, rng.Next(360));

        uint initId = player.TakeObjectId();

        lock (st.Gate)
        {
            st.Initialized = true;
            st.Spawned = true;
            st.AreaId = player.Layout.Id ?? "";
            st.SkipReason = null;
            st.AreaLevel = areaLevel;
            st.SourceAreaHash = player.Layout.Hash;
            st.SourceInstanceNumber = player.InstanceNumber;
            st.InitiatorX = cx;
            st.InitiatorY = cy;
            st.PortalX = portalPos.X;
            st.PortalY = portalPos.Y;
            st.VarashtaX = varashtaPos.X;
            st.VarashtaY = varashtaPos.Y;
            st.InitiatorObjectId = initId;
            st.PortalObjectId = 0;
            st.OfferedWishes = wishes;
            st.NativeChoices = nativeChoices;
            st.SelectedWish = null;
            st.InitiatorActivated = false;
            st.VarashtaSpawned = false;
            st.PortalSpawned = false;
            st.PortalOpen = false;
            st.VarashtaByPlayer.Clear();
        }

        int dist = (int)Math.Round(double.Hypot(cx - player.Layout.SpawnX, cy - player.Layout.SpawnY));
        _log($"[mirage] {player.Layout.Id} (lv{areaLevel}): spawned at ({cx},{cy}) [planned varashta=({varashtaPos.X},{varashtaPos.Y}), portal=({portalPos.X},{portalPos.Y}), dist={dist}, wishes={wishes.Count}{(announce ? ", manual" : "")}]");

        // Phase A: spawn ONLY Free the Djinn (FaridunInitiatorTEMP) + spaced guard ring.
        // Varashta emerges after freeing the Djinn; DjinnPortal spawns after choosing a Wish.
        await SpawnMirageWorldObjectAsync(
            player, initId, InitiatorObjectId, cx, cy,
            new StateMachineData([0, 0, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"])
                .Set("chain1", 1).Set("chain2", 1).Set("chain3", 1),
            interactionFlags: 1, "Mirage initiator").ConfigureAwait(false);

        await SpawnGuardPackAsync(player, cx, cy, areaLevel, InitiatorWardenId, packSize: 4, rng, reach, minRadius: 12, maxRadius: 20, avoidPoint: varashtaPos)
            .ConfigureAwait(false);

        if (announce)
        {
            await TellAsync(player, InGameText.L(
                "Энкаунтер Миража создан рядом с вами. Нажмите на «Free the Djinn», чтобы освободить Джинна и призвать Варашту.",
                "Mirage encounter spawned nearby. Click Free the Djinn to release the Djinn and summon Varashta."))
                .ConfigureAwait(false);
        }
    }

    async Task EnsureVarashtaSpawnedForPlayerAsync(Player player, SourceEncounterState st)
    {
        if (player.Closed || player.LeavingArea) return;
        int vx, vy;
        bool portalOpen;
        lock (st.Gate)
        {
            if (!st.Spawned || !st.InitiatorActivated || st.VarashtaByPlayer.TryGetValue(player, out _)) return;
            vx = st.VarashtaX;
            vy = st.VarashtaY;
            portalOpen = st.PortalOpen;
        }

        if (Game.Npcs?.Find(VarashtaNpcId) is not { Supported: true } baseNpc) return;
        var emergedNpc = baseNpc with { StateMachine = new StateMachineData([3], 0, ["emerge"]) };
        uint npcId = await Game.SpawnNpc(player, emergedNpc, vx, vy, 0f).ConfigureAwait(false);
        lock (st.Gate)
        {
            st.VarashtaByPlayer.AddOrUpdate(player, new(npcId));
            st.VarashtaSpawned = true;
        }

        // Transition emerge -> 2 so client runs on_state_emerge_2 (ShowMinimapIcon + EnableTargetable).
        // If a wish was already chosen before this player entered/re-entered, also enter channeling pose (emerge -> 5).
        await SendVarashtaEmergeStateAsync(player, baseNpc, npcId, 2, "0x02bc Varashta emerge=2").ConfigureAwait(false);
        if (portalOpen)
            await SendVarashtaEmergeStateAsync(player, baseNpc, npcId, 5, "0x02bc Varashta emerge=5").ConfigureAwait(false);
    }

    static async Task SendVarashtaEmergeStateAsync(Player player, NpcCatalog.Npc baseNpc, uint npcId, int emergeValue, string logLabel)
    {
        if (player.Closed || player.LeavingArea || npcId == 0) return;
        int smIdx = baseNpc.Components?.ToList().IndexOf("StateMachine") ?? -1;
        if (smIdx < 0) return;

        // Scope ViewOf to this player so the private NPC's StateMachineUpdate never leaks into shared Area.Objects.
        var previousView = Program.ViewOf.Value;
        Program.ViewOf.Value = player;
        try
        {
            await Game.SendWorldRecord(
                player, npcId,
                InstanceEntities.StateMachineUpdate(npcId, (byte)smIdx, new StateMachineData([0], 0, ["emerge"]).Set("emerge", emergeValue)),
                logLabel).ConfigureAwait(false);
        }
        finally
        {
            Program.ViewOf.Value = previousView;
        }
    }

    async Task HandlePlayerEnteredAsync(Player player, MirageRestoredConfig cfg)
    {
        if (player.Closed || player.LeavingArea || player.Instance is not { } instance) return;

        if (_sourceEncounters.TryGetValue(instance, out var st))
            await EnsureVarashtaSpawnedForPlayerAsync(player, st).ConfigureAwait(false);

        if (IsRecreatedMirage(player))
        {
            var run = BindOrCreateMirageRun(player, instance);
            if (run.Wish is { } w)
            {
                await TellAsync(player, InGameText.L(
                    $"Вы в Мираже ({w.NameRu}: {w.EffectRu}). Разрушьте Астральные цепи ({run.BrokenChains}/{Math.Max(1, run.TotalChains)}) и откройте тайники. Для выхода нажмите на Портал Джинна у входа.",
                    $"Entered Mirage ({w.NameEn}: {w.EffectEn}). Break the Astral Chains ({run.BrokenChains}/{Math.Max(1, run.TotalChains)}) and loot caches. Click the entry Djinn Portal to return."))
                    .ConfigureAwait(false);
            }
        }
    }

    MirageRunState BindOrCreateMirageRun(Player player, InstanceState instance)
    {
        if (_mirageRuns.TryGetValue(instance, out var existing))
            return existing;

        MirageRunState? bound = null;
        if (player.InstanceNumber != 0 && _mirageRunsByInstanceNumber.TryGetValue(player.InstanceNumber, out var fromTransfer))
            bound = fromTransfer;

        if (bound is null)
        {
            bound = new MirageRunState
            {
                AreaLevel = (byte)Math.Clamp(ResolveAreaLevel(player), 1, 100),
            };
        }

        _mirageRuns.AddOrUpdate(instance, bound);
        return bound;
    }

    async Task PopulateMirageCopyAsync(AreaPopulated area, InstanceState instance, MirageRestoredConfig cfg)
    {
        var player = area.Player;
        var run = BindOrCreateMirageRun(player, instance);

        lock (run.Gate)
        {
            if (run.Populated) return;
            run.Populated = true;
            if (run.AreaLevel == 0)
                run.AreaLevel = (byte)Math.Clamp(ResolveAreaLevel(player, area.Level), 1, 100);
        }

        var rng = new Random(unchecked(area.Seed ^ 0x444A494E));
        byte level = run.AreaLevel;
        var arrival = ResolveArrivalCell(player.Layout);
        var reach = ComputeReachable(player.Layout, arrival);
        var placedSpots = new List<(int X, int Y)>(area.Taken.Count + 8);
        placedSpots.AddRange(area.Taken);

        // 1. Place Return DjinnPortal cleanly spaced near arrival (always ready=1 so player can leave in 1 click)
        var returnPos = FindSpacedMainMapCell(player.Layout, arrival.X, arrival.Y, minDist: 6, maxDist: 14, avoid: [arrival], minAvoidDist: 6, reach: reach, angleSeed: rng.Next(360));
        uint returnPortalId = player.TakeObjectId();
        lock (run.Gate)
        {
            run.ReturnPortalObjectId = returnPortalId;
            run.ReturnPortalX = returnPos.X;
            run.ReturnPortalY = returnPos.Y;
        }
        await SpawnMirageWorldObjectAsync(
            player, returnPortalId, DjinnPortalObjectId, returnPos.X, returnPos.Y,
            new StateMachineData([0], 0, ["ready"]).Set("ready", 1),
            interactionFlags: 1, "Mirage return DjinnPortal (ready)").ConfigureAwait(false);

        // 2. Place Astral Chains + Anchors + Wardens
        int chainCount = Math.Clamp(cfg.AstralChainCount, MirageRestoredConfig.MinAstralChainCount, MirageRestoredConfig.MaxAstralChainCount);
        int placedChains = 0;

        for (int i = 0; i < chainCount; i++)
        {
            var chainSpot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
            if (chainSpot is null) break;
            var (cx, cy) = chainSpot.Value;
            placedSpots.Add((cx, cy));
            var anchorPos = FindNearbyWalkable(player.Layout, cx, cy, 4, -2, reach);

            uint chainId = player.TakeObjectId();
            uint anchorId = player.TakeObjectId();
            uint wardenId = 0;

            string wardenType = i == chainCount - 1 ? WildBossId : ChainWardenId;
            var wardenRarity = i == chainCount - 1 ? MonsterRarity.Unique : MonsterRarity.Rare;
            wardenId = await TrySpawnSingleMonsterAsync(player, wardenType, level, wardenRarity, cx + 2, cy + 2, reach).ConfigureAwait(false);
            await SpawnGuardPackAsync(player, cx, cy, level, null, packSize: 3, rng, reach).ConfigureAwait(false);

            placedChains++;
            var node = new MirageChainNode
            {
                Index = placedChains,
                ChainObjectId = chainId,
                AnchorObjectId = anchorId,
                X = cx,
                Y = cy,
                WardenMonsterId = wardenId,
            };
            lock (run.Gate) run.ChainsById[chainId] = node;

            await SpawnMirageWorldObjectAsync(
                player, chainId, AstralChainObjectId, cx, cy,
                new StateMachineData([0, 0, 0, 0], 0, ["broken", "chain_1", "chain_2", "chain_3"])
                    .Set("chain_1", 1).Set("chain_2", 1).Set("chain_3", 1),
                interactionFlags: 1, $"Mirage AstralChain #{placedChains}").ConfigureAwait(false);

            await SpawnMirageWorldObjectAsync(
                player, anchorId, AstralChainAnchorObjectId, anchorPos.X, anchorPos.Y,
                new StateMachineData([0, 0], 0, ["connect_chain", "anomaly_broken"])
                    .Set("connect_chain", 1).Set("anomaly_broken", 1),
                interactionFlags: 0, $"Mirage AstralChainAnchor #{placedChains}").ConfigureAwait(false);
        }
        lock (run.Gate) run.TotalChains = placedChains;

        // 3. Place Fountain of Wealth (always 1 inside Mirage, boosted by Wish for Gold)
        var fountainSpot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
        if (fountainSpot is var (fx, fy))
        {
            placedSpots.Add((fx, fy));
            uint fountainId = player.TakeObjectId();
            lock (run.Gate)
            {
                run.FountainObjectId = fountainId;
                run.FountainX = fx;
                run.FountainY = fy;
            }
            await SpawnMirageWorldObjectAsync(
                player, fountainId, FountainObjectId, fx, fy,
                new StateMachineData([0], 0, ["activated"]),
                interactionFlags: 1, "Mirage Fountain of Wealth").ConfigureAwait(false);
        }

        // 4. Place Zarokh Anomaly Spawner
        var zarokhSpot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
        if (zarokhSpot is var (zx, zy))
        {
            placedSpots.Add((zx, zy));
            uint zarokhId = player.TakeObjectId();
            lock (run.Gate)
            {
                run.ZarokhObjectId = zarokhId;
                run.ZarokhX = zx;
                run.ZarokhY = zy;
            }
            await SpawnMirageWorldObjectAsync(
                player, zarokhId, ZarokhSpawnerObjectId, zx, zy,
                new StateMachineData([0], 0, ["activated"]).Set("activated", 1),
                interactionFlags: 1, "Mirage ZarokhSpawner",
                intVariables: new Dictionary<uint, int> { [ZarokhRandomNumberVar] = rng.Next(8) },
                floatVariables: new Dictionary<uint, float> { [ZarokhRandomHeightOffsetVar] = 0f }).ConfigureAwait(false);
        }

        _log($"[mirage] {player.Layout.Id} (lv{level}): recreated Mirage populated (chains={placedChains}, return=({returnPos.X},{returnPos.Y}))");
    }

    // ---- Varashta Native Wish UI (FaridunChoicesWindow), Selection, and Portal Entry ----

    async Task<bool> HandleVarashtaTalkAsync(Player player, SourceEncounterState st)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return false;

        bool portalOpen;
        MirageWishDefinition? selected;
        List<MirageWishDefinition> offered;
        List<MirageWishDefinition> nativeChoices;
        lock (st.Gate)
        {
            portalOpen = st.PortalOpen;
            selected = st.SelectedWish;
            offered = [.. st.OfferedWishes];
            nativeChoices = st.NativeChoices.Count == NativeWishChoiceCount
                ? [.. st.NativeChoices]
                : NormalizeNativeWishChoices(st.OfferedWishes);
        }

        if (portalOpen && selected is not null)
        {
            if (TryConsumeReminderCooldown(player))
            {
                await TellAsync(player, InGameText.L(
                    $"Желание уже выбрано ({selected.NameRu}). Нажмите на Портал Джинна рядом, чтобы войти в Мираж.",
                    $"Wish already selected ({selected.NameEn}). Click the Djinn Portal nearby to enter the Mirage."))
                    .ConfigureAwait(false);
            }
            return true;
        }

        // Preferred path (all regular Atlas maps): open native 3-card FaridunChoicesWindow via S->C 0x02c9 ruleset 168 sub-id 1.
        if (HasFaridunRulesAttached(player)
            && TryBuildFaridunChoicesPacket(nativeChoices, out var displayed) is { } packet)
        {
            lock (st.Gate) st.NativeChoices = displayed;
            string wishIds = string.Join(", ", displayed.Select(w => w.Id));
            await SendPacketAsync(
                player, packet,
                $"0x02c9 FaridunRules show {displayed.Count} wishes ({wishIds})").ConfigureAwait(false);
            return true;
        }

        // Fallback (only when Mirage was enabled mid-map after 0x001d and spawned manually via /bs_mirage spawn):
        // allow native 0x0084 dialogue to open and provide one concise non-duplicated option hint without command spam.
        if (TryConsumeReminderCooldown(player))
            await SendFallbackDialogueHintAsync(player, offered).ConfigureAwait(false);
        return false;
    }

    static int? ResolveWishIndexFromNpcOption(NpcOption option, SourceEncounterState st)
    {
        int count;
        lock (st.Gate) count = st.OfferedWishes.Count;
        if (count == 0) return null;

        // "Make A Wish" (0) or "Introduction" (1): pick wish 0 if fallback 0x0084 dialogue was used.
        if (option.Index is 0 or 1 || string.Equals(option.Option, "Make A Wish", StringComparison.OrdinalIgnoreCase))
            return 0;

        for (int i = 0; i < count && i < VarashtaDialogueOptionIndices.Length; i++)
        {
            if (option.Index == VarashtaDialogueOptionIndices[i]
                || string.Equals(option.Option, VarashtaDialogueOptionNames[i], StringComparison.OrdinalIgnoreCase))
                return i;
        }

        // Also support synthetic option strings like "wish:1".."wish:5"
        if (option.Option.StartsWith("wish:", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(option.Option.AsSpan(5), out int parsed) && parsed >= 1 && parsed <= count)
            return parsed - 1;

        return null;
    }

    internal Task<bool> HandleSelectNativeWishAsync(Player player, SourceEncounterState st, int nativeWishIndex)
    {
        MirageWishDefinition? chosen;
        lock (st.Gate)
        {
            if (!st.Spawned) return FalseTask;
            var list = st.NativeChoices.Count > 0 ? st.NativeChoices : st.OfferedWishes;
            if (nativeWishIndex < 0 || nativeWishIndex >= list.Count)
                return FalseTask;
            chosen = list[nativeWishIndex];
        }
        return SelectWishCoreAsync(player, st, chosen, closeNpcDialogue: false, allowReselect: false);
    }

    public Task<bool> HandleSelectWishAsync(Player player, SourceEncounterState st, int wishZeroBasedIndex, bool closeNpcDialogue)
    {
        MirageWishDefinition? chosen;
        lock (st.Gate)
        {
            if (wishZeroBasedIndex < 0 || wishZeroBasedIndex >= st.OfferedWishes.Count)
                return FalseTask;
            chosen = st.OfferedWishes[wishZeroBasedIndex];
        }
        return SelectWishCoreAsync(player, st, chosen, closeNpcDialogue, allowReselect: !closeNpcDialogue);
    }

    async Task<bool> SelectWishCoreAsync(
        Player player,
        SourceEncounterState st,
        MirageWishDefinition chosen,
        bool closeNpcDialogue,
        bool allowReselect)
    {
        uint portalId, initId;
        int px, py;
        bool needSpawnPortal;
        bool needActivateInitiator;
        string areaId;
        lock (st.Gate)
        {
            if (!allowReselect && st.PortalOpen && st.SelectedWish is not null)
                return true;

            needActivateInitiator = !st.InitiatorActivated && st.InitiatorObjectId != 0;
            needSpawnPortal = !st.PortalSpawned || st.PortalObjectId == 0;
            if (st.PortalObjectId == 0)
                st.PortalObjectId = player.TakeObjectId();

            st.SelectedWish = chosen;
            st.PortalOpen = true;
            st.InitiatorActivated = true;
            st.PortalSpawned = true;

            portalId = st.PortalObjectId;
            initId = st.InitiatorObjectId;
            px = st.PortalX;
            py = st.PortalY;
            areaId = st.AreaId;
        }

        if (closeNpcDialogue && Program.GameLogicOrNull is not null)
        {
            try { await Program.WorldOf(player).NpcClose("0x0084 close Varashta wish dialogue").ConfigureAwait(false); }
            catch { /* ignore on disconnected test players */ }
        }

        if (needActivateInitiator)
        {
            await EnsureVarashtaSpawnedForInstanceAsync(player, st).ConfigureAwait(false);
            await UpdateMirageObjectStateAsync(
                player, initId, InitiatorObjectId,
                new StateMachineData([0, 0, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"])
                    .Set("activated", 3).Set("warlock", 4).Set("chain1", 0).Set("chain2", 0).Set("chain3", 0),
                "Mirage Initiator freed (activated=3, warlock=4)").ConfigureAwait(false);
        }

        await PlayVarashtaPortalPoseAsync(player, st).ConfigureAwait(false);

        if (portalId != 0)
        {
            if (needSpawnPortal)
            {
                await SpawnMirageWorldObjectAsync(
                    player, portalId, DjinnPortalObjectId, px, py,
                    new StateMachineData([0], 0, ["ready"]).Set("ready", 1),
                    interactionFlags: 1, "Mirage DjinnPortal (open)").ConfigureAwait(false);
            }
            else
            {
                await UpdateMirageObjectStateAsync(
                    player, portalId, DjinnPortalObjectId,
                    new StateMachineData([0], 0, ["ready"]).Set("ready", 1),
                    "Mirage DjinnPortal ready=1").ConfigureAwait(false);
            }
        }

        _log($"[mirage] {(string.IsNullOrEmpty(areaId) ? player.Layout.Id : areaId)}: wish selected ({chosen.Id}), DjinnPortal open at ({px},{py})");

        await TellAsync(player, InGameText.L(
            $"Выбрано желание: {chosen.NameRu} ({chosen.EffectRu}). Нажмите на Портал Джинна рядом, чтобы войти в Мираж.",
            $"Wish selected: {chosen.NameEn} ({chosen.EffectEn}). Click the Djinn Portal nearby to enter the Mirage."))
            .ConfigureAwait(false);
        return true;
    }

    async Task EnsureVarashtaSpawnedForInstanceAsync(Player player, SourceEncounterState st)
    {
        await EnsureVarashtaSpawnedForPlayerAsync(player, st).ConfigureAwait(false);
        if (player.Instance is { } instance)
        {
            foreach (var peer in instance.InGamePlayers())
            {
                if (peer != player)
                    await EnsureVarashtaSpawnedForPlayerAsync(peer, st).ConfigureAwait(false);
            }
        }
    }

    async Task PlayVarashtaPortalPoseAsync(Player player, SourceEncounterState st)
    {
        if (Game.Npcs?.Find(VarashtaNpcId) is not { Supported: true } baseNpc) return;
        var targets = new List<(Player Target, uint NpcId)>();
        lock (st.Gate)
        {
            if (st.VarashtaByPlayer.TryGetValue(player, out var selfRef) && selfRef.Id != 0)
                targets.Add((player, selfRef.Id));
            if (player.Instance is { } inst)
            {
                foreach (var peer in inst.InGamePlayers())
                {
                    if (peer != player && st.VarashtaByPlayer.TryGetValue(peer, out var peerRef) && peerRef.Id != 0)
                        targets.Add((peer, peerRef.Id));
                }
            }
        }
        for (int i = 0; i < targets.Count; i++)
            await SendVarashtaEmergeStateAsync(targets[i].Target, baseNpc, targets[i].NpcId, 5, "0x02bc Varashta emerge=5").ConfigureAwait(false);
    }

    async Task<bool> HandleSourceInitiatorUseAsync(Player player, SourceEncounterState st, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int ix, iy, vx, vy;
        uint initId;
        string areaId;
        lock (st.Gate)
        {
            if (st.InitiatorActivated) return true;
            ix = st.InitiatorX;
            iy = st.InitiatorY;
            vx = st.VarashtaX;
            vy = st.VarashtaY;
            initId = st.InitiatorObjectId;
            areaId = st.AreaId;
        }

        if (!Game.TryBeginObjectWalk(player, requestedAt, ix, iy, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        lock (st.Gate)
        {
            if (st.InitiatorActivated) return true;
            st.InitiatorActivated = true;
        }

        // Phase B: spawn Varashta at clean spaced cell FIRST (sets globals.varashtaNPC on client),
        // then transition initiator to activated=3, warlock=4 (frees Djinn, plays voice line, removes collision & hitbox).
        await EnsureVarashtaSpawnedForInstanceAsync(player, st).ConfigureAwait(false);

        if (initId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, initId, InitiatorObjectId,
                new StateMachineData([0, 0, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"])
                    .Set("activated", 3).Set("warlock", 4).Set("chain1", 0).Set("chain2", 0).Set("chain3", 0),
                "Mirage Initiator freed (activated=3, warlock=4)").ConfigureAwait(false);
        }

        _log($"[mirage] {(string.IsNullOrEmpty(areaId) ? player.Layout.Id : areaId)}: initiator activated at ({ix},{iy}), Varashta emerged at ({vx},{vy})");

        await TellAsync(player, InGameText.L(
            "Джинн освобождён! Поговорите с Вараштой рядом, чтобы выбрать желание.",
            "The Djinn is freed! Speak with Varashta nearby to choose a Wish."))
            .ConfigureAwait(false);
        return true;
    }

    async Task<bool> HandleSourcePortalUseAsync(Player player, SourceEncounterState st, MirageRestoredConfig cfg, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0) return true;
        int px, py;
        lock (st.Gate) (px, py) = (st.PortalX, st.PortalY);

        if (!Game.TryBeginObjectWalk(player, requestedAt, px, py, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0)
            return true;

        if (!TryConsumePortalCooldown(player)) return true;
        await TryEnterMirageAsync(player, st, cfg).ConfigureAwait(false);
        return true;
    }

    async Task TryEnterMirageAsync(Player player, SourceEncounterState st, MirageRestoredConfig cfg)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0) return;
        if (IsRecreatedMirage(player))
        {
            await TellAsync(player, InGameText.L(
                "Вы уже находитесь в воссозданном Мираже — рекурсивный вход запрещён.",
                "You are already inside a recreated Mirage — recursive entry is disabled."))
                .ConfigureAwait(false);
            return;
        }

        MirageWishDefinition? wish;
        int px, py;
        byte areaLevel;
        List<MirageWishDefinition> nativeChoices;
        lock (st.Gate)
        {
            wish = st.SelectedWish;
            px = st.PortalX;
            py = st.PortalY;
            areaLevel = st.AreaLevel;
            nativeChoices = st.NativeChoices.Count == NativeWishChoiceCount
                ? [.. st.NativeChoices]
                : NormalizeNativeWishChoices(st.OfferedWishes);
        }

        if (wish is null)
        {
            if (HasFaridunRulesAttached(player)
                && TryBuildFaridunChoicesPacket(nativeChoices, out var displayed) is { } packet)
            {
                lock (st.Gate) st.NativeChoices = displayed;
                await SendPacketAsync(player, packet, "0x02c9 FaridunRules show wishes (from portal)").ConfigureAwait(false);
                return;
            }
            if (TryConsumeReminderCooldown(player))
            {
                await TellAsync(player, InGameText.L(
                    "Сначала поговорите с Вараштой и выберите желание.",
                    "Speak with Varashta first to choose a Wish."))
                    .ConfigureAwait(false);
            }
            return;
        }

        if (player.Instance is not { } sourceInstance || sourceInstance.KeptAreaStats is null || player.Seed == 0)
        {
            await TellAsync(player, InGameText.L(
                "Не удалось скопировать текущую карту для Миража (нет данных зоны).",
                "Could not copy the current map for Mirage (area stats unavailable)."))
                .ConfigureAwait(false);
            return;
        }

        string charKey = CharacterKeyOf(player);
        var handoff = new PendingMirageHandoff(
            charKey,
            player.Layout.Hash,
            player.InstanceNumber,
            px,
            py,
            areaLevel,
            wish,
            Environment.TickCount64);
        if (!string.IsNullOrEmpty(charKey))
            _pendingHandoffs[charKey] = handoff;

        var transfer = BuildMirageEnterTransfer(
            player.Layout.Hash,
            sourceInstance,
            player.Seed,
            cfg,
            wish,
            onDone: r =>
            {
                if (!r.Ok && !string.IsNullOrEmpty(charKey))
                    _pendingHandoffs.TryRemove(charKey, out _);
            });

        await TellAsync(player, InGameText.L(
            $"Вход в Мираж ({wish.NameRu})...",
            $"Entering Mirage ({wish.NameEn})..."))
            .ConfigureAwait(false);

        await Game.ChangeArea(player, transfer, $"balance-studio: enter Mirage ({wish.Id})").ConfigureAwait(false);
    }

    // ---- Inside Mirage Interactions: Return Portal, Astral Chains, Caches, Fountain, Zarokh ----

    async Task<bool> HandleReturnPortalUseAsync(Player player, MirageRunState run, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0) return true;
        int rx, ry;
        lock (run.Gate) (rx, ry) = (run.ReturnPortalX, run.ReturnPortalY);

        if (!Game.TryBeginObjectWalk(player, requestedAt, rx, ry, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0)
            return true;

        if (!TryConsumePortalCooldown(player)) return true;
        await ReturnFromMirageAsync(player, run).ConfigureAwait(false);
        return true;
    }

    public async Task ReturnFromMirageAsync(Player player, MirageRunState? run)
    {
        if (player.Closed || player.LeavingArea) return;
        if (run is null || run.ReturnAreaHash == 0 || run.ReturnInstanceNumber == 0)
        {
            // Anti-softlock fallback: return to personal hideout or town if source map info is missing
            if (Game.MapRunOf(player)?.ReturnTo is { Area: not 0 } origin)
            {
                var fallback = new PendingTransfer(origin.Area, origin.Instance, New: false, AtSpawn: false, ArriveAt: (origin.X, origin.Y));
                await Game.ChangeArea(player, fallback, "balance-studio: mirage return fallback").ConfigureAwait(false);
                return;
            }
            await TellAsync(player, InGameText.L(
                "Исходная карта недоступна — воспользуйтесь порталом в убежище/город.",
                "Source map instance is no longer available — use a portal to hideout/town."))
                .ConfigureAwait(false);
            return;
        }

        var ret = BuildMirageReturnTransfer(run);
        await TellAsync(player, InGameText.L(
            "Возвращение из Миража на исходную карту...",
            "Returning from Mirage to the source map..."))
            .ConfigureAwait(false);
        await Game.ChangeArea(player, ret, "balance-studio: return from Mirage").ConfigureAwait(false);
    }

    async Task<bool> HandleAstralChainUseAsync(Player player, MirageRunState run, MirageChainNode chain, MirageRestoredConfig cfg, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        if (!Game.TryBeginObjectWalk(player, requestedAt, chain.X, chain.Y, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        await BreakAstralChainAsync(player, run, chain, cfg).ConfigureAwait(false);
        return true;
    }

    async Task BreakAstralChainAsync(Player player, MirageRunState run, MirageChainNode chain, MirageRestoredConfig cfg)
    {
        int broken, total;
        bool allComplete = false;
        MirageWishDefinition? wish;
        lock (run.Gate)
        {
            if (chain.Broken) return;
            chain.Broken = true;
            run.BrokenChains++;
            broken = run.BrokenChains;
            total = Math.Max(1, run.TotalChains);
            wish = run.Wish;
            if (broken >= total && !run.CompletionRewarded)
            {
                run.CompletionRewarded = true;
                allComplete = true;
            }
        }

        await UpdateMirageObjectStateAsync(
            player, chain.ChainObjectId, AstralChainObjectId,
            new StateMachineData([0, 0, 0, 0], 0, ["broken", "chain_1", "chain_2", "chain_3"])
                .Set("broken", 1).Set("chain_1", 0).Set("chain_2", 0).Set("chain_3", 0),
            "Mirage AstralChain broken=1").ConfigureAwait(false);

        if (chain.AnchorObjectId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, chain.AnchorObjectId, AstralChainAnchorObjectId,
                new StateMachineData([0, 0], 0, ["connect_chain", "anomaly_broken"])
                    .Set("connect_chain", 0).Set("anomaly_broken", 2),
                "Mirage AstralChainAnchor broken").ConfigureAwait(false);
        }

        // Spawn a concrete Chests.dat Mirage Reward Cache right beside the broken chain.
        var cachePos = FindNearbyWalkable(player.Layout, chain.X, chain.Y, 2, 2);
        string preferredChestId = SelectMirageCacheChestId(wish, isFinalCache: allComplete);
        if (ResolveMirageChestWithFallback(preferredChestId) is { } spec)
        {
            uint cacheId = player.TakeObjectId();
            var cache = new MirageCacheNode
            {
                ObjectId = cacheId,
                ChestType = spec.ChestId,
                X = cachePos.X,
                Y = cachePos.Y,
                IsFinalCache = allComplete,
            };
            lock (run.Gate) run.CachesById[cacheId] = cache;

            await SpawnMirageCacheAsync(
                player, cacheId, spec, cachePos.X, cachePos.Y,
                $"Mirage reward cache ({spec.ChestId})").ConfigureAwait(false);
        }

        await TellAsync(player, allComplete
            ? InGameText.L(
                $"Все Астральные цепи разрушены ({broken}/{total})! Появился главный Тайник Миража.",
                $"All Astral Chains broken ({broken}/{total})! The final Mirage Reward Cache has appeared.")
            : InGameText.L(
                $"Астральная цепь разрушена ({broken}/{total})! Появился тайник Миража.",
                $"Astral Chain broken ({broken}/{total})! A Mirage cache has appeared."))
            .ConfigureAwait(false);
    }

    async Task<bool> HandleMirageCacheUseAsync(Player player, MirageRunState run, MirageCacheNode cache, MirageRestoredConfig cfg, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        bool alreadyOpened;
        lock (run.Gate) alreadyOpened = cache.Opened;
        if (alreadyOpened)
        {
            int current = player.ActionCount;
            await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null,
                still: () => Game.PlayerActionCurrent(player, current)).ConfigureAwait(false);
            return true;
        }

        if (!Game.TryBeginObjectWalk(player, requestedAt, cache.X, cache.Y, ObjectInteractReach, out var walk))
            return true;
        var (action, now, here, _, arrive) = walk;
        if (!use.Started)
        {
            await Game.SendWorldRecord(
                player, player.Id,
                InstanceProtocol.ActionStarted(player.Id, here.X, here.Y, cache.X, cache.Y, use.SkillId, use.Sequence, use.Flags, targetObjectId: cache.ObjectId),
                null,
                still: () => Game.PlayerActionCurrent(player, action)).ConfigureAwait(false);
        }
        try
        {
            if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
            if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
                return true;

            MirageWishDefinition? wish;
            byte areaLevel;
            lock (run.Gate)
            {
                if (cache.Opened) return true;
                cache.Opened = true;
                wish = run.Wish;
                areaLevel = run.AreaLevel > 0 ? run.AreaLevel : (byte)Math.Clamp(ResolveAreaLevel(player), 1, 100);
            }

            // Open the existing chest in place via S->C 0x01bd (native open clip, SoundEvents, ChestEffects,
            // nameplate hide, and AreaObjectRecords replay). Never re-send 0x02bb with the same entity ID.
            await ChestAnimations.Open(player, cache.ObjectId, openerId: player.Id).ConfigureAwait(false);
            if (ResolveMirageChest(cache.ChestType) is { StateMachineIndex: >= 0, InitialStateMachine: { } initSm } spec
                && initSm.IndexOf("chest_opened") >= 0)
            {
                await Game.SendWorldRecord(
                    player, cache.ObjectId,
                    InstanceEntities.StateMachineUpdate(cache.ObjectId, (byte)spec.StateMachineIndex, initSm.Set("chest_opened", 1)),
                    $"0x02bc Mirage cache chest_opened=1 0x{cache.ObjectId:x}").ConfigureAwait(false);
            }

            if (!GameEvents.AllowsLoot(player) || player.Instance is not { } instance) return true;

            var items = Game.ItemsFor(player);
            var rng = Game.AreaRng(player);
            var drops = BuildMirageCacheDrops(player, items, cfg, wish, areaLevel, cache.IsFinalCache, rng);

            // Route through native GameEvents.RunChestDrops so all Balance Studio / module chest hooks compose cleanly
            GameEvents.RunChestDrops(player, "chest", cache.ChestType, drops);

            var placed = new List<(uint Id, WorldItemObject Ground, string Label)>(drops.Count);
            for (int i = 0; i < drops.Count; i++)
            {
                var spot = FindNearbyWalkable(player.Layout, cache.X, cache.Y, rng.Next(-4, 5), rng.Next(-4, 5));
                var prepared = GameEvents.PrepareGroundItem(player, drops[i].Item);
                var ground = new WorldItemObject(spot.X, spot.Y, prepared);
                if (GameEvents.ClaimGroundItem(player, ground)) continue;
                uint dropId = instance.Ground.Add(ground, player, shared: true);
                if (dropId != 0)
                    placed.Add((dropId, ground, $"Mirage cache ({drops[i].Type.Name})"));
            }

            if (placed.Count > 0)
            {
                await ChestAnimations.DropAfterOpen(player, ChestAnimations.ChestDropDelaySeconds, async viewer =>
                {
                    for (int i = 0; i < placed.Count; i++)
                        await Game.SendGroundItem(viewer, placed[i].Id, placed[i].Ground, placed[i].Label, justDropped: true)
                            .ConfigureAwait(false);
                }).ConfigureAwait(false);
            }
        }
        finally
        {
            await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null,
                still: () => Game.PlayerActionCurrent(player, action)).ConfigureAwait(false);
        }

        return true;
    }

    async Task<bool> HandleFountainUseAsync(Player player, MirageRunState run, MirageRestoredConfig cfg, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int fx, fy;
        byte areaLevel;
        bool goldWish;
        lock (run.Gate)
        {
            if (run.FountainUsed) return true;
            fx = run.FountainX;
            fy = run.FountainY;
            areaLevel = run.AreaLevel > 0 ? run.AreaLevel : (byte)Math.Clamp(ResolveAreaLevel(player), 1, 100);
            goldWish = string.Equals(run.Wish?.BonusCacheKind, "gold", StringComparison.Ordinal);
        }

        if (!Game.TryBeginObjectWalk(player, requestedAt, fx, fy, ObjectInteractReach, out var walk))
            return true;
        var (action, now, here, _, arrive) = walk;
        if (!use.Started)
        {
            await Game.SendWorldRecord(
                player, player.Id,
                InstanceProtocol.ActionStarted(player.Id, here.X, here.Y, fx, fy, use.SkillId, use.Sequence, use.Flags, targetObjectId: run.FountainObjectId),
                null,
                still: () => Game.PlayerActionCurrent(player, action)).ConfigureAwait(false);
        }
        try
        {
            if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
            if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
                return true;

            lock (run.Gate)
            {
                if (run.FountainUsed) return true;
                run.FountainUsed = true;
            }

            await UpdateMirageObjectStateAsync(
                player, run.FountainObjectId, FountainObjectId,
                new StateMachineData([0], 0, ["activated"]).Set("activated", 1),
                "Mirage Fountain shattered").ConfigureAwait(false);

            if (!GameEvents.AllowsLoot(player) || player.Instance is not { } instance) return true;
            var items = Game.ItemsFor(player);
            var rng = Game.AreaRng(player);

            if (items.ById(ItemDrops.GoldId) is { Supported: true } goldType)
            {
                int piles = goldWish ? 7 : 4;
                double mult = cfg.RewardMultiplier * (goldWish ? 2.0 : 1.0);
                for (int i = 0; i < piles; i++)
                {
                    ushort amt = (ushort)Math.Clamp((int)Math.Round(rng.Next(areaLevel * 18, areaLevel * 36 + 1) * mult), 1, Math.Max(1, (int)goldType.MaxStack));
                    var gold = ItemCatalog.Create(goldType) with { StackSize = amt };
                    var spot = FindNearbyWalkable(player.Layout, fx, fy, rng.Next(-4, 5), rng.Next(-4, 5));
                    var ground = new WorldItemObject(spot.X, spot.Y, gold);
                    uint id = instance.Ground.Add(ground, player, shared: true);
                    if (id != 0)
                        await Game.SendGroundItem(player, id, ground, $"Fountain of Wealth ({amt} gold)", justDropped: true)
                            .ConfigureAwait(false);
                }
            }
        }
        finally
        {
            await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null,
                still: () => Game.PlayerActionCurrent(player, action)).ConfigureAwait(false);
        }
        return true;
    }

    async Task<bool> HandleZarokhSpawnerUseAsync(Player player, MirageRunState run, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int zx, zy;
        byte areaLevel;
        lock (run.Gate)
        {
            if (run.ZarokhActivated) return true;
            zx = run.ZarokhX;
            zy = run.ZarokhY;
            areaLevel = run.AreaLevel > 0 ? run.AreaLevel : (byte)Math.Clamp(ResolveAreaLevel(player), 1, 100);
        }

        if (!Game.TryBeginObjectWalk(player, requestedAt, zx, zy, ObjectInteractReach, out var walk))
            return true;
        var (action, now, here, _, arrive) = walk;
        if (!use.Started)
        {
            await Game.SendWorldRecord(
                player, player.Id,
                InstanceProtocol.ActionStarted(player.Id, here.X, here.Y, zx, zy, use.SkillId, use.Sequence, use.Flags, targetObjectId: run.ZarokhObjectId),
                null,
                still: () => Game.PlayerActionCurrent(player, action)).ConfigureAwait(false);
        }
        try
        {
            if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
            if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
                return true;

            lock (run.Gate)
            {
                if (run.ZarokhActivated) return true;
                run.ZarokhActivated = true;
            }

            await UpdateMirageObjectStateAsync(
                player, run.ZarokhObjectId, ZarokhSpawnerObjectId,
                new StateMachineData([0], 0, ["activated"]).Set("activated", 2),
                "Mirage ZarokhSpawner activated=2").ConfigureAwait(false);

            await SpawnGuardPackAsync(player, zx, zy, areaLevel, ChainWardenId, packSize: 5, Game.AreaRng(player)).ConfigureAwait(false);
        }
        finally
        {
            await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null,
                still: () => Game.PlayerActionCurrent(player, action)).ConfigureAwait(false);
        }
        return true;
    }

    // ---- Mirage Drops (Monsters + Caches + The Black Barya) ----

    void HandleMirageMonsterDrops(DropRoll roll, MirageRestoredConfig cfg)
    {
        var player = roll.Player;
        var items = Game.ItemsFor(player);
        var rng = Game.AreaRng(player);
        byte ilvl = (byte)Math.Clamp(roll.Monster.Level > 0 ? roll.Monster.Level : ResolveAreaLevel(player), 1, 100);

        bool isFaridunBoss = string.Equals(roll.Monster.VarietyId, WildBossId, StringComparison.OrdinalIgnoreCase);
        bool isUnique = roll.Monster.Rarity == MonsterRarity.Unique;
        bool isRare = roll.Monster.Rarity == MonsterRarity.Rare;
        if (!isUnique && !isRare) return;

        roll.AddPlacing(drops =>
        {
            if (_disposed != 0 || roll.Cancel || roll.Quantity <= 0) return;

            // Roll Mirage currency drops on Rare/Unique monsters inside Mirage
            RollMirageBonusCurrencyDrops(items, cfg, ilvl, rng, drops, isBossOrCache: isUnique);

            // Roll The Black Barya (Saresh boss key) on Mirage Unique Boss / WildBoss (deduped per kill)
            if (isUnique && cfg.BlackBaryaDropChancePct > 0.0
                && items.ById(BlackBaryaId) is { Supported: true } keyType)
            {
                bool eligibleForBossKey = isFaridunBoss || roll.Context?.IsBoss == true;
                if (!eligibleForBossKey) return;
                if (roll.Monster.ObjectId != 0 && !_seenMirageBossKills.TryAdd(roll.Monster.ObjectId, 1))
                    return;

                if (player.Instance is { } inst && _mirageRuns.TryGetValue(inst, out var run))
                {
                    lock (run.Gate)
                    {
                        if (run.BossKeyRolledOnBoss) return;
                        run.BossKeyRolledOnBoss = true;
                    }
                }

                double chance = Math.Clamp(cfg.BlackBaryaDropChancePct / 100.0, 0.0, 1.0);
                if (chance >= 1.0 || rng.NextDouble() < chance)
                    drops.Add(new ItemDrops.Drop(ItemCatalog.Create(keyType) with { ItemLevel = ilvl }, keyType));
            }
        });
    }

    public List<ItemDrops.Drop> BuildMirageCacheDrops(
        Player? player,
        ItemCatalog items,
        MirageRestoredConfig cfg,
        MirageWishDefinition? wish,
        byte areaLevel,
        bool isFinalCache,
        Random rng)
    {
        var drops = new List<ItemDrops.Drop>();
        int rolls = Math.Clamp((int)Math.Round((isFinalCache ? 3 : 2) * cfg.RewardMultiplier), 1, 16);

        // 1. Wish-specific reward guarantee on final cache
        if (isFinalCache && wish is not null)
        {
            if (!string.IsNullOrEmpty(wish.GuaranteedItemId)
                && items.ById(wish.GuaranteedItemId) is { Supported: true } guaranteedType)
            {
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(guaranteedType) with { ItemLevel = areaLevel }, guaranteedType));
            }
            else if (string.Equals(wish.BonusCacheKind, "astrolabe", StringComparison.Ordinal))
            {
                if (PickRandomAstrolabe(items, rng) is { } astro)
                    drops.Add(new ItemDrops.Drop(ItemCatalog.Create(astro) with { ItemLevel = areaLevel }, astro));
            }
            else if (string.Equals(wish.BonusCacheKind, "gold", StringComparison.Ordinal)
                && items.ById(ItemDrops.GoldId) is { Supported: true } goldType)
            {
                ushort amount = (ushort)Math.Clamp((int)Math.Round(areaLevel * 40 * cfg.RewardMultiplier), 1, Math.Max(1, (int)goldType.MaxStack));
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(goldType) with { StackSize = amount }, goldType));
            }
        }

        // 2. Roll active Mirage currencies (5 Wish Coins, Djinn-Touched Vaal Orb, Crystallised Rancour, Astrolabes)
        for (int i = 0; i < rolls; i++)
            RollMirageBonusCurrencyDrops(items, cfg, areaLevel, rng, drops, isBossOrCache: true);

        // 3. Roll The Black Barya (Saresh boss key) from Mirage caches (full chance on final cache, 35% of base on side caches)
        if (cfg.BlackBaryaDropChancePct > 0.0 && items.ById(BlackBaryaId) is { Supported: true } keyType)
        {
            double mult = isFinalCache ? 1.0 : 0.35;
            double chance = Math.Clamp(cfg.BlackBaryaDropChancePct * mult / 100.0, 0.0, 1.0);
            if (chance >= 1.0 || rng.NextDouble() < chance)
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(keyType) with { ItemLevel = areaLevel }, keyType));
        }

        // 4. Fallback standard currency if cache would otherwise be empty
        if (drops.Count == 0 && player is not null)
        {
            if (Game.DropsFor(player).CurrencyDrop(areaLevel, rng, excludeScrolls: true) is { } cur)
                drops.Add(cur);
        }
        return drops;
    }

    public static void RollMirageBonusCurrencyDrops(
        ItemCatalog items,
        MirageRestoredConfig cfg,
        byte ilvl,
        Random rng,
        List<ItemDrops.Drop> drops,
        bool isBossOrCache)
    {
        double baseScale = isBossOrCache ? 1.0 : 0.15;

        // 5 CurrencyWish* coins
        double coinChance = Math.Clamp(0.28 * baseScale * cfg.WishCoinsDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
        if (coinChance > 0.0 && rng.NextDouble() < coinChance)
        {
            if (PickWeightedWishCoin(items, rng) is { } coinType)
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(coinType) with { ItemLevel = ilvl }, coinType));
        }

        // Djinn-Touched Vaal Orb (CurrencyMoreCorrupt)
        double vaalChance = Math.Clamp(0.14 * baseScale * cfg.DjinnVaalOrbDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
        if (vaalChance > 0.0 && rng.NextDouble() < vaalChance
            && items.ById(DjinnVaalOrbId) is { Supported: true } vaalType)
        {
            drops.Add(new ItemDrops.Drop(ItemCatalog.Create(vaalType) with { ItemLevel = ilvl }, vaalType));
        }

        // Crystallised Rancour (HarvestSeedFaridun)
        double seedChance = Math.Clamp(0.16 * baseScale * cfg.HarvestSeedDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
        if (seedChance > 0.0 && rng.NextDouble() < seedChance
            && items.ById(HarvestSeedFaridunId) is { Supported: true } seedType)
        {
            drops.Add(new ItemDrops.Drop(ItemCatalog.Create(seedType) with { ItemLevel = ilvl }, seedType));
        }

        // Astrolabes (mirage_astrolabes, 11 types)
        double astroChance = Math.Clamp(0.12 * baseScale * cfg.AstrolabeDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
        if (astroChance > 0.0 && rng.NextDouble() < astroChance
            && PickRandomAstrolabe(items, rng) is { } astroType)
        {
            drops.Add(new ItemDrops.Drop(ItemCatalog.Create(astroType) with { ItemLevel = ilvl }, astroType));
        }
    }

    static ItemCatalog.BaseType? PickWeightedWishCoin(ItemCatalog items, Random rng)
    {
        double total = 0.0;
        for (int i = 0; i < WishCoinPool.Length; i++) total += WishCoinPool[i].Weight;
        double roll = rng.NextDouble() * total;
        for (int i = 0; i < WishCoinPool.Length; i++)
        {
            roll -= WishCoinPool[i].Weight;
            if (roll <= 0.0 || i == WishCoinPool.Length - 1)
                return items.ById(WishCoinPool[i].Id) is { Supported: true } bt ? bt : null;
        }
        return null;
    }

    static ItemCatalog.BaseType? PickRandomAstrolabe(ItemCatalog items, Random rng)
    {
        int start = rng.Next(AstrolabeIds.Length);
        for (int offset = 0; offset < AstrolabeIds.Length; offset++)
        {
            string id = AstrolabeIds[(start + offset) % AstrolabeIds.Length];
            if (items.ById(id) is { Supported: true } bt) return bt;
        }
        return null;
    }

    // ---- 5 CurrencyWish* Coins Handler (Atomic via Gateway CurrencyUse, Zero Loss / Zero Dupe) ----

    async Task HandleWishCoinUseAsync(CurrencyUseContext ctx, MirageRestoredConfig cfg)
    {
        var items = Game.ItemsFor(ctx.Player);
        var uniques = Game.UniquesFor(ctx.Player);
        var rolls = Game.RollsFor(ctx.Player);
        var supports = Game.Supports;

        var applied = TryApplyWishCoin(items, uniques, rolls, supports, ctx.Currency, ctx.Target, cfg, ctx.Random);
        if (!applied.Ok || applied.Result is null)
        {
            ctx.Refusal = applied.RefusalReason ?? "invalid_target";
            ctx.ErrorCode = applied.ErrorCode ?? LabEnchantOrbEngine.ItemErrorWrongBaseType;
            if (!ctx.Preview)
                await NotifyWishCoinRefusalAsync(ctx.Player, applied.RefusalReason ?? "invalid_target", cfg).ConfigureAwait(false);
            return;
        }

        ctx.Result = applied.Result;
        if (!ctx.Preview && !string.IsNullOrEmpty(applied.Detail))
        {
            await TellAsync(ctx.Player, applied.Detail).ConfigureAwait(false);
        }
    }

    public static MirageWishCoinApplyResult TryApplyWishCoin(
        ItemCatalog catalog,
        UniqueCatalog uniques,
        ItemRolls? rolls,
        GemSupports? supports,
        Item currency,
        Item target,
        MirageRestoredConfig cfg,
        Random rng)
    {
        if (catalog.ByHash(currency.TypeHash) is not { Supported: true } coinType)
            return new(false, null, null, null, "unknown_coin", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (target.Mirrored)
            return new(false, null, coinType.Id, null, "mirrored", InstanceItems.ItemErrorItemMirrored);

        if (target.Corrupted)
            return new(false, null, coinType.Id, null, "corrupted", InstanceItems.ItemErrorTargetCorrupted);

        if (target.StackSize > 1)
            return new(false, null, coinType.Id, null, "wrong_base_type", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        return coinType.Id switch
        {
            CoinKnowledgeBlueId => ApplySupportGemCoin(catalog, supports, target, requiredColour: 3, coinType.Id, cfg, rng),
            CoinPowerRedId => ApplySupportGemCoin(catalog, supports, target, requiredColour: 1, coinType.Id, cfg, rng),
            CoinSkillGreenId => ApplySupportGemCoin(catalog, supports, target, requiredColour: 2, coinType.Id, cfg, rng),
            CoinRestoreId => ApplyUniqueConversionCoin(catalog, uniques, rolls, target, desecrate: false, coinType.Id, rng),
            CoinDesecrateId => ApplyUniqueConversionCoin(catalog, uniques, rolls, target, desecrate: true, coinType.Id, rng),
            _ => new(false, null, coinType.Id, null, "unknown_coin", LabEnchantOrbEngine.ItemErrorWrongBaseType),
        };
    }

    static MirageWishCoinApplyResult ApplySupportGemCoin(
        ItemCatalog catalog,
        GemSupports? supports,
        Item target,
        int requiredColour,
        string coinId,
        MirageRestoredConfig cfg,
        Random rng)
    {
        if (catalog.ByHash(target.TypeHash) is not { Supported: true } targetType
            || catalog.Gem(targetType) is not { IsSupport: false } gem)
            return new(false, null, coinId, null, "not_active_skill_gem", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (gem.IsVaal || gem.IsAwakened)
            return new(false, null, coinId, null, "cannot_imbue_vaal_or_awakened", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (target.SupportGemIndex > 0)
            return new(false, null, coinId, null, "already_imbued", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        int gemLevel = Math.Max(1, gem.Level(target.GemExperience));
        if (gemLevel < cfg.MinGemLevelForWishCoin)
            return new(false, null, coinId, null, "gem_level_too_low", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        var variant = gem.Variant(target.GemVariant);
        var activeEffect = supports?.Of(variant.Effect);
        if (activeEffect is { CannotBeSupported: true })
            return new(false, null, coinId, null, "cannot_be_supported", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        HashSet<int>? activeTypes = activeEffect is not null ? activeEffect.Types.ToHashSet() : null;
        int[] activeMinionTypes = activeEffect?.MinionTypes ?? [];

        var imbuedMap = GemSources.ImbuedSupports(catalog);
        var candidates = new List<(string Name, int Index)>();
        var fallbackByColour = new List<(string Name, int Index)>();

        foreach (var (supportBaseId, index) in imbuedMap)
        {
            if (index <= 0 || index > ushort.MaxValue) continue;
            if (catalog.ById(supportBaseId) is not { Supported: true } supType) continue;
            if (catalog.Gem(supType) is not { IsSupport: true } supGem) continue;
            if (supGem.Colour != requiredColour || supGem.IsAwakened) continue;
            if (supType.Id.Contains("Royale", StringComparison.OrdinalIgnoreCase)) continue;

            if (supports is not null)
            {
                var effects = supports.RandomSupportEffects(index);
                if (effects.Count == 0) continue;

                // Mirror AddImbuedSupport rule: never imbue hybrid supports that grant an active skill.
                bool allPureSupports = true;
                bool compatible = false;
                for (int i = 0; i < effects.Count; i++)
                {
                    var eff = supports.Of(effects[i]);
                    if (eff is not { Support: true })
                    {
                        allPureSupports = false;
                        break;
                    }
                    if (activeTypes is not null && GemSupports.Compatible(eff, activeTypes, activeMinionTypes, weapon: null))
                        compatible = true;
                }
                if (!allPureSupports) continue;

                if (activeTypes is null || compatible)
                    candidates.Add((supType.Name, index));
            }
            else
            {
                fallbackByColour.Add((supType.Name, index));
            }
        }

        var pool = candidates.Count > 0 ? candidates : (supports is null ? fallbackByColour : candidates);
        if (pool.Count == 0)
            return new(false, null, coinId, null, "no_compatible_support", LabEnchantOrbEngine.ItemErrorFailedToGenerateMod);

        var chosen = pool[rng.Next(pool.Count)];
        var updated = target with
        {
            Corrupted = true,
            SupportGemIndex = (ushort)chosen.Index,
        };
        string detail = InGameText.L(
            $"Камень {targetType.Name} осквернён и наделён поддержкой ур. 1: {chosen.Name}.",
            $"{targetType.Name} corrupted and imbued with Level 1 {chosen.Name}.");
        return new(true, updated, coinId, detail, null, null);
    }

    static MirageWishCoinApplyResult ApplyUniqueConversionCoin(
        ItemCatalog catalog,
        UniqueCatalog uniques,
        ItemRolls? rolls,
        Item target,
        bool desecrate,
        string coinId,
        Random rng)
    {
        if (target.Rarity != ItemRarity.Unique)
            return new(false, null, coinId, null, "not_unique", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (!target.Identified)
            return new(false, null, coinId, null, "unidentified", ItemErrorTargetNotIdentified);

        string? currentName = uniques.NameOf(target);
        if (string.IsNullOrWhiteSpace(currentName))
            return new(false, null, coinId, null, "wrong_unique_pair", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        var map = desecrate ? MarakethToAfarud : AfarudToMaraketh;
        if (!map.TryGetValue(currentName, out string? targetUniqueName))
            return new(false, null, coinId, null, "wrong_unique_pair", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (uniques.Find(targetUniqueName) is not { } targetDef)
            return new(false, null, coinId, null, "target_unique_missing", LabEnchantOrbEngine.ItemErrorFailedToGenerateMod);

        var created = uniques.Create(targetDef with { ItemLevel = target.ItemLevel }, rng);
        if (created is null)
            return new(false, null, coinId, null, "target_unique_create_failed", LabEnchantOrbEngine.ItemErrorFailedToGenerateMod);

        // Preserve sockets, links, quality, and item level cleanly across same-base pairs
        var result = created with
        {
            ItemLevel = target.ItemLevel,
            Quality = target.Quality,
            Sockets = target.Sockets,
            Links = target.Links,
            Identified = true,
            Corrupted = desecrate,
        };

        if (desecrate && rolls is not null && catalog.ByHash(result.TypeHash) is { Supported: true } baseType)
        {
            if (rolls.RollCorruptedImplicit(baseType, result.ItemLevel, rng, null, result) is { } corruptImplicit)
            {
                var nextMods = new List<ItemMod>(result.Mods.Count + 1);
                for (int i = 0; i < result.Mods.Count; i++)
                {
                    if (result.Mods[i].Section == ModSection.Implicit) continue;
                    nextMods.Add(result.Mods[i]);
                }
                nextMods.Insert(0, corruptImplicit);
                result = result with { Mods = nextMods, Corrupted = true };
            }
        }

        string detail = desecrate
            ? InGameText.L(
                $"{currentName} искажён в {targetUniqueName} (осквернён, добавлено собственное свойство).",
                $"{currentName} desecrated into {targetUniqueName} (Corrupted with implicit).")
            : InGameText.L(
                $"{currentName} восстановлен в форму Маракетов: {targetUniqueName}.",
                $"{currentName} restored to Maraketh form: {targetUniqueName}.");
        return new(true, result, coinId, detail, null, null);
    }

    Task NotifyWishCoinRefusalAsync(Player player, string reason, MirageRestoredConfig cfg)
    {
        bool ru = InGameText.IsRu;
        string msg = reason switch
        {
            "corrupted" => InGameText.L(ru, "Монета желаний не применяется к уже осквернённым предметам.", "Wish Coin cannot be used on corrupted items."),
            "mirrored" => InGameText.L(ru, "Монета желаний не применяется к отражённым предметам.", "Wish Coin cannot be used on mirrored items."),
            "not_active_skill_gem" => InGameText.L(ru, "Эту монету можно применить только к активному камню умения.", "This coin applies only to an active Skill Gem."),
            "cannot_imbue_vaal_or_awakened" => InGameText.L(ru, "Нельзя наделить поддержкой камень Ваал или Пробуждённый камень.", "Cannot imbue a Vaal or Awakened gem."),
            "already_imbued" => InGameText.L(ru, "Этот камень уже наделён встроенной поддержкой.", "This gem already has an imbued support."),
            "gem_level_too_low" => InGameText.L(ru, $"Требуется камень умения не ниже {cfg.MinGemLevelForWishCoin} уровня.", $"Requires a Skill Gem of at least level {cfg.MinGemLevelForWishCoin}."),
            "no_compatible_support" => InGameText.L(ru, "Для этого камня нет совместимой поддержки данного цвета.", "No compatible support gem of this colour found for this skill."),
            "wrong_unique_pair" => InGameText.L(ru, "Предмет не относится к парам уников Афаруд ↔ Маракетов (Saresh/Solerai, Bane/Flame of Hope, Fleshrender/Skysunder, Chalice, Khatal).", "Item is not one of the Afarud <-> Maraketh unique pairs."),
            "unidentified" => InGameText.L(ru, "Сначала опознайте уникальный предмет.", "Identify the unique item first."),
            _ => InGameText.L(ru, "Нельзя применить монету желаний к этому предмету.", "Cannot apply Wish Coin to this target."),
        };
        return TellAsync(player, msg);
    }

    // ---- Chat Command Handler (/bs_mirage) ----

    public async Task HandleCommandAsync(Player player, string[] args, bool isAdmin)
    {
        var cfg = _state.Current.EffectiveMirageRestored;
        string sub = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "status";

        if (sub is "leave" or "return" or "exit")
        {
            if (player.Instance is { } inst && _mirageRuns.TryGetValue(inst, out var run))
            {
                await ReturnFromMirageAsync(player, run).ConfigureAwait(false);
                return;
            }
            if (IsRecreatedMirage(player))
            {
                await ReturnFromMirageAsync(player, null).ConfigureAwait(false);
                return;
            }
            await TellAsync(player, InGameText.L(
                "Вы не находитесь внутри Миража.",
                "You are not currently inside a Mirage.")).ConfigureAwait(false);
            return;
        }

        if (!cfg.Enabled)
        {
            await TellAsync(player, InGameText.L(
                "Модуль «Восстановленный Мираж (Faridun)» выключен в настройках Balance Studio (Контент → Мираж).",
                "Restored Mirage (Faridun) is disabled in Balance Studio (Content -> Mirage).")).ConfigureAwait(false);
            return;
        }

        if (sub == "spawn")
        {
            if (!isAdmin)
            {
                await TellAsync(player, InGameText.L("Команда /bs_mirage spawn доступна только администраторам.", "/bs_mirage spawn is restricted to admins.")).ConfigureAwait(false);
                return;
            }
            if (player.Instance is not { } inst || IsRecreatedMirage(player))
            {
                await TellAsync(player, InGameText.L("Нельзя заспавнить Мираж внутри уже воссозданного Миража.", "Cannot spawn Mirage inside an already-recreated Mirage.")).ConfigureAwait(false);
                return;
            }
            var st = _sourceEncounters.GetOrCreateValue(inst);
            var here = Program.PlayerOf(player).Position;
            bool[]? localReach = player.Layout.InFeatureArea(here.X, here.Y) ? null : ComputeReachable(player.Layout, here);
            var pos = FindNearbyWalkable(player.Layout, here.X, here.Y, 4, 0, localReach);
            byte lvl = (byte)Math.Clamp(ResolveAreaLevel(player), 68, 100);
            await PlaceSourceEncounterAtAsync(player, inst, st, cfg, pos.X, pos.Y, lvl, Random.Shared, announce: true, reach: localReach).ConfigureAwait(false);
            return;
        }

        if (sub == "enter")
        {
            if (player.Instance is { } inst && _sourceEncounters.TryGetValue(inst, out var st) && st.Spawned)
            {
                await TryEnterMirageAsync(player, st, cfg).ConfigureAwait(false);
                return;
            }
            await TellAsync(player, InGameText.L("На этой карте нет активного портала Миража.", "No active Mirage portal on this map.")).ConfigureAwait(false);
            return;
        }

        if (sub == "wish" && args.Length >= 2 && int.TryParse(args[1], out int wishNum)
            || int.TryParse(sub, out wishNum))
        {
            if (player.Instance is { } inst && _sourceEncounters.TryGetValue(inst, out var st) && st.Spawned)
            {
                if (!await HandleSelectWishAsync(player, st, wishNum - 1, closeNpcDialogue: false).ConfigureAwait(false))
                {
                    await TellAsync(player, InGameText.L(
                        $"Укажите номер желания от 1 до {st.OfferedWishes.Count}.",
                        $"Choose a wish number from 1 to {st.OfferedWishes.Count}.")).ConfigureAwait(false);
                }
                return;
            }
            await TellAsync(player, InGameText.L("На этой карте нет активной Варашты.", "No active Varashta encounter on this map.")).ConfigureAwait(false);
            return;
        }

        // Default: status
        bool ru = InGameText.IsRu;
        (int X, int Y)? playerPos = Program.GameLogicOrNull is not null ? Program.PlayerOf(player).Position : null;
        if (player.Instance is { } curInst && _mirageRuns.TryGetValue(curInst, out var activeRun))
        {
            await TellAsync(player, FormatMirageRunStatus(activeRun, playerPos, ru)).ConfigureAwait(false);
            return;
        }

        if (player.Instance is { } srcInst && _sourceEncounters.TryGetValue(srcInst, out var srcSt))
        {
            await TellAsync(player, FormatSourceStatus(srcSt, cfg, playerPos, ru)).ConfigureAwait(false);
            return;
        }

        await TellAsync(player, FormatUnrolledStatus(player.Layout.Id ?? "", cfg, ru)).ConfigureAwait(false);
    }

    // ---- Saresh Boss Key (/saresh, /barya) & Map Device Auto-Hint ----

    public static string BuildSareshDisabledReply(bool ru) =>
        InGameText.L(ru,
            "Модуль «Восстановленный Мираж (Faridun)» отключён в настройках Balance Studio (Контент → Мираж).",
            "Restored Mirage (Faridun) is disabled in Balance Studio (Content -> Mirage).");

    public static string BuildMapDeviceSareshHint(bool ru) =>
        InGameText.L(ru,
            "Из-за скрытой ноды Атласа в клиенте 3.29 порталы к Saresh (The Black Barya) открываются командой /saresh (ключ берётся из Машины картоходца или инвентаря).",
            "Due to the hidden Atlas node in client 3.29, open Saresh (The Black Barya) portals with /saresh (uses a key from the Map Device or inventory).");

    public async Task HandleSareshCommandAsync(Player player, ChatCommands? commands = null)
    {
        if (_disposed != 0 || player is null || player.Closed || player.LeavingArea) return;

        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled)
        {
            await ReplySareshAsync(player, commands, BuildSareshDisabledReply(InGameText.IsRu)).ConfigureAwait(false);
            return;
        }

        if (player.PlayerLife == 0)
        {
            await ReplySareshAsync(player, commands, InGameText.L(
                "Нельзя открыть порталы к Saresh (The Black Barya), пока персонаж мёртв — ключ не потрачен.",
                "Cannot open Saresh (The Black Barya) portals while dead — your key was not consumed.")).ConfigureAwait(false);
            return;
        }

        bool handled;
        try
        {
            handled = await GameEvents.RequestMapDeviceActivation(player, BlackBaryaActivationArgs).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log($"[mirage] /saresh activation failed: {ex.Message}");
            handled = false;
        }

        if (!handled)
        {
            await ReplySareshAsync(player, commands, InGameText.L(
                "Не удалось активировать Машину картоходца для The Black Barya — проверьте, что вы рядом с Машиной картоходца; ключ не потрачен.",
                "Could not activate the Map Device for The Black Barya — make sure you are at a Map Device; your key was not consumed.")).ConfigureAwait(false);
        }
    }

    async Task HandleMapDeviceOpenedAsync(Player player)
    {
        if (player is null || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return;
        if (!HasBlackBaryaForMapDevice(player))
            return;
        if (!TryConsumeMapDeviceHintCooldown(player))
            return;

        await SendChatLineAsync(player, BuildMapDeviceSareshHint(InGameText.IsRu)).ConfigureAwait(false);
    }

    internal bool HasBlackBaryaForMapDevice(Player player)
    {
        string? label = GameEvents.ResolveMapDeviceOpenableLabel(player);
        if (!string.IsNullOrEmpty(label)
            && (string.Equals(label, BlackBaryaOpenableLabel, StringComparison.OrdinalIgnoreCase)
                || label.Contains(BlackBaryaName, StringComparison.OrdinalIgnoreCase)))
            return true;

        return HasBlackBaryaInPlayerInventories(player);
    }

    bool HasBlackBaryaInPlayerInventories(Player player)
    {
        if (player.Character is null) return false;
        uint baryaHash = ResolveBlackBaryaHash();
        if (baryaHash == 0) return false;

        PlayerInventories items;
        try
        {
            items = Game.ItemsOf(player);
        }
        catch
        {
            return false;
        }
        return ContainsTypeHash(items.Items(PlayerInventories.MapDevice), baryaHash)
            || ContainsTypeHash(items.Items(PlayerInventories.MainInventory), baryaHash);
    }

    uint ResolveBlackBaryaHash()
    {
        uint cached = Volatile.Read(ref _blackBaryaHash);
        if (cached != 0) return cached;
        if (Program.Items?.ById(BlackBaryaId) is { Supported: true } bt && bt.Hash != 0)
        {
            Volatile.Write(ref _blackBaryaHash, bt.Hash);
            return bt.Hash;
        }
        return 0;
    }

    static bool ContainsTypeHash(IReadOnlyList<InventoryItem> list, uint typeHash)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Item.TypeHash == typeHash)
                return true;
        }
        return false;
    }

    bool TryConsumeMapDeviceHintCooldown(Player player)
    {
        long now = ClockMs?.Invoke() ?? Environment.TickCount64;
        var st = _clickDebounce.GetOrCreateValue(player);
        lock (st)
        {
            long elapsed = now - st.LastMapDeviceHintTick;
            if (st.HasMapDeviceHintTick && elapsed >= 0 && elapsed < MapDeviceSareshHintCooldownMs)
                return false;
            st.HasMapDeviceHintTick = true;
            st.LastMapDeviceHintTick = now;
            return true;
        }
    }

    async Task ReplySareshAsync(Player player, ChatCommands? commands, string text)
    {
        string formatted = "[Mirage] " + text;
        if (TellSink is { } sink)
            await sink(player, formatted).ConfigureAwait(false);
        if (commands is not null)
            await commands.Reply(formatted).ConfigureAwait(false);
        else
            await SendPacketAsync(player, InstanceChat.ChatLine(formatted), $"0x0017 chat line \"{formatted}\"").ConfigureAwait(false);
    }

    async Task SendChatLineAsync(Player player, string text)
    {
        string formatted = "[Mirage] " + text;
        if (TellSink is { } sink)
            await sink(player, formatted).ConfigureAwait(false);
        await SendPacketAsync(player, InstanceChat.ChatLine(formatted), $"0x0017 chat line \"{formatted}\"").ConfigureAwait(false);
    }

    internal static string FormatMirageRunStatus(MirageRunState activeRun, (int X, int Y)? playerPos, bool ru)
    {
        string wName;
        int broken, total, rx, ry;
        lock (activeRun.Gate)
        {
            wName = ru ? activeRun.Wish?.NameRu ?? "—" : activeRun.Wish?.NameEn ?? "—";
            broken = activeRun.BrokenChains;
            total = Math.Max(1, activeRun.TotalChains);
            rx = activeRun.ReturnPortalX;
            ry = activeRun.ReturnPortalY;
        }
        string retLoc = FormatTargetLocation(playerPos, rx, ry, ru);
        return InGameText.L(ru,
            $"Мираж активен · Желание: {wName} · Цепи: {broken}/{total} · Портал возврата: {retLoc} · Выход: /bs_mirage leave",
            $"Inside Mirage · Wish: {wName} · Chains: {broken}/{total} · Return portal: {retLoc} · Exit: /bs_mirage leave");
    }

    internal static string FormatSourceStatus(SourceEncounterState st, MirageRestoredConfig cfg, (int X, int Y)? playerPos, bool ru)
    {
        bool spawned;
        string areaId;
        string? skipReason;
        byte lvl;
        int ix, iy, vx, vy, px, py;
        MirageWishDefinition? selected;
        lock (st.Gate)
        {
            spawned = st.Spawned;
            areaId = st.AreaId;
            skipReason = st.SkipReason;
            lvl = st.AreaLevel;
            ix = st.InitiatorX;
            iy = st.InitiatorY;
            vx = st.VarashtaX;
            vy = st.VarashtaY;
            px = st.PortalX;
            py = st.PortalY;
            selected = st.SelectedWish;
        }

        if (spawned)
        {
            string loc = FormatTargetLocation(playerPos, ix, iy, ru);
            string wishTxt = selected is null
                ? InGameText.L(ru, "не выбрано", "not selected")
                : (ru ? selected.NameRu : selected.NameEn);
            return InGameText.L(ru,
                $"Мираж заспавнен в {areaId} (ур. {lvl}): {loc} · Варашта ({vx}, {vy}) · Портал ({px}, {py}) · Желание: {wishTxt}.",
                $"Mirage spawned in {areaId} (lv {lvl}): {loc} · Varashta ({vx}, {vy}) · Portal ({px}, {py}) · Wish: {wishTxt}.");
        }

        string reasonDesc = DescribeSkipReason(skipReason, cfg, ru);
        string codeTag = string.IsNullOrEmpty(skipReason) ? "" : $" [{skipReason}]";
        return InGameText.L(ru,
            $"Мираж пропущен в {areaId} (ур. {lvl}): {reasonDesc}{codeTag}. (Шанс {(cfg.GuaranteeOnMaps ? 100 : cfg.BaseChancePct):0.#}%, мин. ур. {cfg.MinAreaLevel}).",
            $"Mirage skipped in {areaId} (lv {lvl}): {reasonDesc}{codeTag}. (Chance {(cfg.GuaranteeOnMaps ? 100 : cfg.BaseChancePct):0.#}%, min lvl {cfg.MinAreaLevel}).");
    }

    internal static string FormatUnrolledStatus(string areaId, MirageRestoredConfig cfg, bool ru)
    {
        string zone = string.IsNullOrWhiteSpace(areaId) ? InGameText.L(ru, "текущей зоне", "current area") : areaId;
        return InGameText.L(ru,
            $"Восстановленный Мираж включён (шанс {(cfg.GuaranteeOnMaps ? 100 : cfg.BaseChancePct):0.#}%, мин. ур. {cfg.MinAreaLevel}, желаний: {cfg.WishChoicesCount}), но для {zone} не запускался (зона открыта до включения или не является картой). Откройте новую карту или используйте /bs_mirage spawn.",
            $"Restored Mirage is enabled (chance {(cfg.GuaranteeOnMaps ? 100 : cfg.BaseChancePct):0.#}%, min lvl {cfg.MinAreaLevel}, wishes: {cfg.WishChoicesCount}), but did not roll for {zone} (opened before enabling or non-map area). Open a new map or use /bs_mirage spawn.");
    }

    static string DescribeSkipReason(string? reason, MirageRestoredConfig cfg, bool ru)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return InGameText.L(ru, "неизвестная причина", "unknown reason");
        if (reason == "campaign_area")
            return InGameText.L(ru, "зона кампании (Мираж появляется только на картах Атласа)", "campaign area (Mirage spawns on Atlas maps only)");
        if (reason == "not_map_area")
            return InGameText.L(ru, "зона не является картой Атласа", "not an Atlas map area");
        if (reason == "excluded_area")
            return InGameText.L(ru, "исключённая зона (город / убежище / босс-арена / спецконтент)", "excluded area (town / hideout / boss arena / special zone)");
        if (reason.StartsWith("area_level_too_low", StringComparison.Ordinal))
            return InGameText.L(ru, $"уровень зоны ниже минимального ({cfg.MinAreaLevel})", $"area level below minimum ({cfg.MinAreaLevel})");
        if (reason.StartsWith("chance_roll_missed", StringComparison.Ordinal))
            return InGameText.L(ru, $"не выпал шанс спавна ({cfg.BaseChancePct:0.#}%)", $"spawn chance roll missed ({cfg.BaseChancePct:0.#}%)");
        if (reason == "no_reachable_main_map_cell")
            return InGameText.L(ru, "не найдена проходимая точка на основной карте", "no reachable main-map cell found");
        return reason;
    }

    static string FormatTargetLocation((int X, int Y)? playerPos, int tx, int ty, bool ru)
    {
        if (playerPos is not var (px, py)) return $"({tx}, {ty})";
        int dx = tx - px;
        int dy = ty - py;
        int dist = (int)Math.Round(double.Hypot(dx, dy));
        if (dist <= 3) return InGameText.L(ru, $"({tx}, {ty}) (рядом)", $"({tx}, {ty}) (nearby)");
        string dir = CompassDirection(dx, dy, ru);
        return InGameText.L(ru, $"({tx}, {ty}) (~{dist} кл. {dir})", $"({tx}, {ty}) (~{dist} cells {dir})");
    }

    static string CompassDirection(int dx, int dy, bool ru)
    {
        double angle = Math.Atan2(dy, dx) * (180.0 / Math.PI);
        if (angle < 0) angle += 360.0;
        int sector = (int)Math.Floor((angle + 22.5) / 45.0) & 7;
        return ru
            ? sector switch { 0 => "В", 1 => "СВ", 2 => "С", 3 => "СЗ", 4 => "З", 5 => "ЮЗ", 6 => "Ю", _ => "ЮВ" }
            : sector switch { 0 => "E", 1 => "NE", 2 => "N", 3 => "NW", 4 => "W", 5 => "SW", 6 => "S", _ => "SE" };
    }

    // ---- Low-level Spawn / Packet / Utility Helpers ----

    bool IsRepeatedObjectClick(Player player, uint targetId, bool initialPress)
    {
        long now = Environment.TickCount64;
        var st = _clickDebounce.GetOrCreateValue(player);
        lock (st)
        {
            if (!initialPress && st.LastObjectId == targetId && now - st.LastObjectTick < RepeatClickDebounceMs)
                return true;
            st.LastObjectId = targetId;
            st.LastObjectTick = now;
            return false;
        }
    }

    bool TryConsumePortalCooldown(Player player)
    {
        long now = Environment.TickCount64;
        var st = _clickDebounce.GetOrCreateValue(player);
        lock (st)
        {
            if (now - st.LastPortalTick < PortalTransferCooldownMs)
                return false;
            st.LastPortalTick = now;
            return true;
        }
    }

    bool TryConsumeReminderCooldown(Player player)
    {
        long now = Environment.TickCount64;
        var st = _clickDebounce.GetOrCreateValue(player);
        lock (st)
        {
            if (now - st.LastReminderTick < ReminderCooldownMs)
                return false;
            st.LastReminderTick = now;
            return true;
        }
    }

    async Task SendFallbackDialogueHintAsync(Player player, IReadOnlyList<MirageWishDefinition> list)
    {
        if (list.Count == 0) return;
        bool ru = InGameText.IsRu;
        var parts = new List<string>(Math.Min(list.Count, VarashtaDialogueOptionNames.Length));
        for (int i = 0; i < list.Count && i < VarashtaDialogueOptionNames.Length; i++)
        {
            var w = list[i];
            parts.Add(ru
                ? $"«{VarashtaDialogueOptionNames[i]}» → {w.NameRu}"
                : $"\"{VarashtaDialogueOptionNames[i]}\" -> {w.NameEn}");
        }
        string msg = ru
            ? "Выберите желание в диалоге Варашты: " + string.Join("; ", parts) + "."
            : "Pick a Wish in Varashta's dialogue: " + string.Join("; ", parts) + ".";
        await TellAsync(player, msg).ConfigureAwait(false);
    }

    async Task SendPacketAsync(Player player, byte[] bytes, string? log)
    {
        if (PacketSink is { } sink)
            await sink(player, bytes, log).ConfigureAwait(false);
        await Program.Send(player, bytes, log).ConfigureAwait(false);
    }

    static ClientRegisterCache GetRegisterCache()
    {
        object key = ClientTables.CacheKey;
        var current = _registerCache;
        if (current is not null && ReferenceEquals(current.Key, key))
            return current;

        var miscPaths = new HashSet<string>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("MiscObjects") is { } miscTable)
        {
            foreach (var row in miscTable)
            {
                if (row.TextOrNull("EffectVirtualPath") is { Length: > 0 } path)
                    miscPaths.Add(path);
            }
        }

        var chestRows = new Dictionary<string, (string Name, string? InheritsFrom, string? Model)>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("Chests") is { } chestTable)
        {
            foreach (var row in chestTable)
            {
                if (row.TextOrNull("Id") is not { Length: > 0 } id) continue;
                string name = row.TextOrNull("Name") ?? id.Split('/')[^1];
                string? inheritsFrom = row.TextOrNull("InheritsFrom");
                string? model = row.Texts("AOFiles").FirstOrDefault(s => !string.IsNullOrEmpty(s));
                chestRows[id] = (name, inheritsFrom, model);
            }
        }

        var built = new ClientRegisterCache(key, miscPaths, chestRows, new ConcurrentDictionary<string, MirageChestSpec?>(StringComparer.Ordinal));
        _registerCache = built;
        return built;
    }

    public static bool IsClientRegisteredMiscObject(string objectType) =>
        !string.IsNullOrEmpty(objectType) && GetRegisterCache().MiscObjectPaths.Contains(objectType);

    public static MirageChestSpec? ResolveMirageChest(string chestId)
    {
        if (string.IsNullOrEmpty(chestId)) return null;
        var cache = GetRegisterCache();
        return cache.ResolvedChests.GetOrAdd(chestId, id =>
        {
            if (!cache.ChestRows.TryGetValue(id, out var row)) return null;
            var info = QuestObjectTypes.Find(id)
                ?? (!string.IsNullOrEmpty(row.InheritsFrom) ? QuestObjectTypes.Find(row.InheritsFrom) : null);
            if (info is null || !info.Components.Contains("Chest")) return null;

            int smIdx = info.Components.ToList().IndexOf("StateMachine");
            StateMachineData? sm = null;
            if (smIdx >= 0)
            {
                var shared = ObjectTypes.SharedStates();
                ClientRow? otRow = null;
                foreach (var (otType, r) in ObjectTypes.All())
                {
                    if (string.Equals(otType, id, StringComparison.Ordinal))
                    {
                        otRow = r;
                        break;
                    }
                    if (otRow is null && !string.IsNullOrEmpty(row.InheritsFrom)
                        && string.Equals(otType, row.InheritsFrom, StringComparison.Ordinal))
                    {
                        otRow = r;
                    }
                }
                if (otRow is null) return null;
                sm = ObjectTypes.StateMachine(otRow.Value, shared);
                if (sm is null) return null;
            }

            if (!QuestObject.CanSerialize(info.Components, haveStateMachine: smIdx >= 0 && sm is not null))
                return null;

            string? model = info.OwnModel && !string.IsNullOrEmpty(info.AnimatedModel)
                ? null
                : (info.AnimatedModel ?? row.Model);
            if (info.Components.Contains("Animated") && !info.OwnModel && string.IsNullOrEmpty(model))
                return null;

            return new MirageChestSpec(id, row.Name, row.InheritsFrom, model, info, sm, smIdx);
        });
    }

    public static bool IsClientRegisteredChest(string chestId) =>
        ResolveMirageChest(chestId) is not null;

    public static string SelectMirageCacheChestId(MirageWishDefinition? wish, bool isFinalCache)
    {
        if (!isFinalCache)
            return SmallChestId;
        if (wish is not null)
        {
            if (string.Equals(wish.GuaranteedItemId, CoinPowerRedId, StringComparison.Ordinal)) return WishCacheRedCoinId;
            if (string.Equals(wish.GuaranteedItemId, CoinKnowledgeBlueId, StringComparison.Ordinal)) return WishCacheBlueCoinId;
            if (string.Equals(wish.GuaranteedItemId, CoinSkillGreenId, StringComparison.Ordinal)) return WishCacheGreenCoinId;
            return wish.BonusCacheKind switch
            {
                "scarab" => WishCacheScarabsId,
                "card" => WishCacheStackedDecksId,
                "astrolabe" => WishCacheMapsId,
                "unique" => WishCacheUniqueJewelId,
                "gold" => DjinnJewelCacheGoldId,
                _ => RewardCacheChestId,
            };
        }
        return RewardCacheChestId;
    }

    public static MirageChestSpec? ResolveMirageChestWithFallback(string preferredChestId) =>
        ResolveMirageChest(preferredChestId)
        ?? ResolveMirageChest(RewardCacheChestId)
        ?? ResolveMirageChest(DjinnJewelCacheGoldId)
        ?? ResolveMirageChest(FallbackStandardChestId);

    public static QuestObject BuildMirageCacheObject(MirageChestSpec spec, int x, int y, bool opened = false)
    {
        StateMachineData? sm = spec.InitialStateMachine;
        if (opened && sm is not null && sm.IndexOf("chest_opened") >= 0)
            sm = sm.Set("chest_opened", 1);
        return new QuestObject(x, y, spec.Info.Components, Model: spec.Model, Opened: opened)
        {
            InteractionFlags = (byte)(opened ? 0 : 1),
            StateMachine = sm,
            Rarity = 0, // Normal rarity so ChestEffects Normal_Closed/Normal_Open FX play cleanly
        };
    }

    async Task SpawnMirageCacheAsync(
        Player player,
        uint objId,
        MirageChestSpec spec,
        int x,
        int y,
        string logLabel)
    {
        var obj = BuildMirageCacheObject(spec, x, y, opened: false);
        uint hash = InstanceEntities.ObjectTypeHash(spec.ChestId);
        await Game.SendWorldCreate(
            player,
            objId,
            () => InstanceEntities.CreateObject(objId, hash, obj.Blob()),
            $"0x02bb {logLabel} 0x{objId:x} at ({x}, {y})",
            wake: true).ConfigureAwait(false);

        if (spec.Info.Blocking)
        {
            player.SetObjectBlocker(
                objId, x, y, Math.Max(1, spec.Info.Size), spec.Info.ActorOrChest,
                collisionRadius: null, blocks: null, phased: true);
        }
    }

    async Task SpawnMirageWorldObjectAsync(
        Player player,
        uint objId,
        string objectType,
        int x,
        int y,
        StateMachineData? stateMachine,
        byte interactionFlags,
        string logLabel,
        bool opened = false,
        bool wake = true,
        IReadOnlyDictionary<uint, int>? intVariables = null,
        IReadOnlyDictionary<uint, float>? floatVariables = null)
    {
        if (!IsClientRegisteredMiscObject(objectType))
        {
            _log($"[mirage] refused unregistered misc object type {objectType} (0x{InstanceEntities.ObjectTypeHash(objectType):x8})");
            return;
        }
        if (QuestObjectTypes.Find(objectType) is not { } info) return;
        bool needsSm = info.Components.Contains("StateMachine");
        if (!QuestObject.CanSerialize(info.Components, haveStateMachine: needsSm && stateMachine is not null))
            return;

        var obj = new QuestObject(x, y, info.Components, Opened: opened)
        {
            Model = info.OwnModel ? null : info.AnimatedModel,
            InteractionFlags = interactionFlags,
            StateMachine = needsSm ? stateMachine : null,
            IntVariables = intVariables ?? new Dictionary<uint, int>(),
            FloatVariables = floatVariables ?? new Dictionary<uint, float>(),
        };
        await Game.SendWorldCreate(
            player,
            objId,
            () => InstanceEntities.CreateObject(objId, InstanceEntities.ObjectTypeHash(objectType), obj.Blob()),
            $"0x02bb {logLabel} 0x{objId:x} at ({x}, {y})",
            wake: wake).ConfigureAwait(false);
    }

    async Task UpdateMirageObjectStateAsync(
        Player player,
        uint objId,
        string objectType,
        StateMachineData stateMachine,
        string logLabel)
    {
        if (QuestObjectTypes.Find(objectType) is not { } info) return;
        int smIdx = info.Components.ToList().IndexOf("StateMachine");
        if (smIdx < 0) return;
        await Game.SendWorldRecord(
            player,
            objId,
            InstanceEntities.StateMachineUpdate(objId, (byte)smIdx, stateMachine),
            $"0x02bc {logLabel} 0x{objId:x}").ConfigureAwait(false);
    }

    async Task SpawnGuardPackAsync(
        Player player,
        int cx,
        int cy,
        byte level,
        string? leaderVarietyId,
        int packSize,
        Random rng,
        bool[]? reach = null,
        int minRadius = 6,
        int maxRadius = 12,
        (int X, int Y)? avoidPoint = null)
    {
        var avoid = new List<(int X, int Y)>(2) { (cx, cy) };
        if (avoidPoint is { } ap) avoid.Add(ap);

        if (!string.IsNullOrEmpty(leaderVarietyId))
        {
            var leaderPos = FindSpacedMainMapCell(player.Layout, cx, cy, minRadius, maxRadius, avoid, minAvoidDist: Math.Min(minRadius, 10), reach, rng.Next(360));
            await TrySpawnSingleMonsterAsync(player, leaderVarietyId, level, MonsterRarity.Rare, leaderPos.X, leaderPos.Y, reach).ConfigureAwait(false);
        }

        int baseAngle = rng.Next(360);
        for (int i = 0; i < packSize; i++)
        {
            string vid = GuardMonsterIds[rng.Next(GuardMonsterIds.Length)];
            int sectorAngle = (baseAngle + i * (360 / Math.Max(1, packSize)) + rng.Next(-20, 21) + 360) % 360;
            var guardPos = FindSpacedMainMapCell(player.Layout, cx, cy, minRadius, maxRadius, avoid, minAvoidDist: Math.Min(minRadius, 8), reach, sectorAngle);
            await TrySpawnSingleMonsterAsync(player, vid, level, i == 0 ? MonsterRarity.Magic : MonsterRarity.Normal, guardPos.X, guardPos.Y, reach)
                .ConfigureAwait(false);
        }
    }

    async Task<uint> TrySpawnSingleMonsterAsync(Player player, string varietyId, byte level, MonsterRarity rarity, int targetX, int targetY, bool[]? reach = null)
    {
        if (Game.Monsters?.Find(varietyId) is not { } variety) return 0;
        var at = FindNearbyWalkable(player.Layout, targetX, targetY, 0, 0, reach);
        if (!IsMainMapCell(player.Layout, reach, at.X, at.Y, 0)) return 0;
        try
        {
            return await Game.SpawnMonster(player, variety, level, rarity, at.X, at.Y).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log($"[mirage] failed to spawn {varietyId}: {ex.Message}");
            return 0;
        }
    }

    internal static (int X, int Y) ResolveArrivalCell(AreaLayout layout)
    {
        int sx = layout.SpawnX, sy = layout.SpawnY;
        if ((uint)sx < (uint)layout.GridW && (uint)sy < (uint)layout.GridH
            && layout.WalkableFor(sx, sy, 0) && !layout.InFeatureArea(sx, sy))
            return (sx, sy);
        var near = layout.Near((sx, sy));
        if ((uint)near.X < (uint)layout.GridW && (uint)near.Y < (uint)layout.GridH && layout.WalkableFor(near.X, near.Y, 0))
            return near;
        return (sx, sy);
    }

    internal static bool[]? ComputeReachable(AreaLayout layout, (int X, int Y) arrival)
    {
        if (layout.GridW <= 0 || layout.GridH <= 0) return null;
        // Pass layout.Walkable directly when available so AreaPopulation reuses its cached AreaWalkAnalysis (O(1)).
        Func<int, int, bool> walkable = layout.Walkable ?? ((x, y) => layout.WalkableFor(x, y, 0));
        return AreaPopulation.Reachable(layout.GridW, layout.GridH, walkable, arrival);
    }

    internal static bool IsMainMapCell(AreaLayout layout, bool[]? reach, int x, int y, int clearance)
    {
        if (layout.GridW <= 0 || layout.GridH <= 0) return false;
        if ((uint)x >= (uint)layout.GridW || (uint)y >= (uint)layout.GridH) return false;
        if (layout.InFeatureArea(x, y)) return false;
        if (reach is not null && !reach[y * layout.GridW + x]) return false;
        return layout.WalkableFor(x, y, clearance);
    }

    /// <summary>
    /// Finds a reachable main-map cell spaced cleanly in <c>[minDist..maxDist]</c> around <c>(anchorX, anchorY)</c>
    /// while staying at least <c>minAvoidDist</c> away from every point in <paramref name="avoid"/>.
    /// Relaxes distance gracefully on tight corridors while never crossing walls or entering <c>FeatureAreas</c>.
    /// </summary>
    internal static (int X, int Y) FindSpacedMainMapCell(
        AreaLayout layout,
        int anchorX,
        int anchorY,
        int minDist,
        int maxDist,
        IReadOnlyList<(int X, int Y)> avoid,
        int minAvoidDist,
        bool[]? reach = null,
        int angleSeed = 0)
    {
        int ideal = (minDist + maxDist) / 2;

        bool FarEnoughFromAvoid(int x, int y, int minReq)
        {
            long minSq = (long)minReq * minReq;
            for (int i = 0; i < avoid.Count; i++)
            {
                long dx = x - avoid[i].X;
                long dy = y - avoid[i].Y;
                if (dx * dx + dy * dy < minSq) return false;
            }
            return true;
        }

        (int X, int Y)? SearchBand(int rMin, int rMax, int avoidReq, int clearance)
        {
            int centerR = Math.Clamp(ideal, rMin, rMax);
            int span = Math.Max(centerR - rMin, rMax - centerR);
            const int angleSteps = 24;
            for (int delta = 0; delta <= span; delta++)
            {
                for (int sign = 0; sign < 2; sign++)
                {
                    if (delta == 0 && sign == 1) continue;
                    int r = sign == 0 ? centerR + delta : centerR - delta;
                    if (r < rMin || r > rMax) continue;
                    for (int k = 0; k < angleSteps; k++)
                    {
                        double rad = (angleSeed + k * (360.0 / angleSteps)) * (Math.PI / 180.0);
                        int x = anchorX + (int)Math.Round(Math.Cos(rad) * r);
                        int y = anchorY + (int)Math.Round(Math.Sin(rad) * r);
                        if (!IsMainMapCell(layout, reach, x, y, clearance)) continue;
                        if (!FarEnoughFromAvoid(x, y, avoidReq)) continue;
                        return (x, y);
                    }
                }
            }
            return null;
        }

        // Pass 1: exact requested band with comfortable clearance, then clearance 0
        if (SearchBand(minDist, maxDist, minAvoidDist, clearance: 1) is { } p1) return p1;
        if (SearchBand(minDist, maxDist, minAvoidDist, clearance: 0) is { } p2) return p2;

        // Pass 2: graceful relaxation for tight corridor layouts (still strictly reachable main map)
        int relax1 = Math.Max(8, minAvoidDist - 6);
        if (SearchBand(Math.Max(8, minDist - 6), maxDist + 8, relax1, clearance: 0) is { } p3) return p3;

        int relax2 = Math.Max(4, minAvoidDist / 2);
        if (SearchBand(Math.Max(4, minDist / 2), maxDist + 14, relax2, clearance: 0) is { } p4) return p4;

        // Final fallback: nearby walkable cell offset from anchor
        double fallbackRad = angleSeed * (Math.PI / 180.0);
        int fdx = (int)Math.Round(Math.Cos(fallbackRad) * Math.Max(4, minDist / 3));
        int fdy = (int)Math.Round(Math.Sin(fallbackRad) * Math.Max(4, minDist / 3));
        return FindNearbyWalkable(layout, anchorX, anchorY, fdx == 0 ? 5 : fdx, fdy, reach);
    }

    internal static (int X, int Y) FindNearbyWalkable(AreaLayout layout, int cx, int cy, int dx, int dy, bool[]? reach = null)
    {
        int tx = cx + dx, ty = cy + dy;
        if (IsMainMapCell(layout, reach, tx, ty, 1)) return (tx, ty);
        if (IsMainMapCell(layout, reach, tx, ty, 0)) return (tx, ty);

        // Bounded spiral around target cell (never jumps across walls into disconnected rooms or FeatureAreas).
        for (int clearance = 1; clearance >= 0; clearance--)
        {
            for (int r = 1; r <= 8; r++)
            {
                for (int oy = -r; oy <= r; oy++)
                {
                    for (int ox = -r; ox <= r; ox++)
                    {
                        if (Math.Abs(ox) != r && Math.Abs(oy) != r) continue;
                        int x = tx + ox, y = ty + oy;
                        long dAnchorSq = (long)(x - cx) * (x - cx) + (long)(y - cy) * (y - cy);
                        if (dAnchorSq > 16L * 16L) continue;
                        if (IsMainMapCell(layout, reach, x, y, clearance))
                            return (x, y);
                    }
                }
            }
        }

        // Secondary bounded spiral around anchor (cx, cy).
        for (int r = 1; r <= 8; r++)
        {
            for (int oy = -r; oy <= r; oy++)
            {
                for (int ox = -r; ox <= r; ox++)
                {
                    if (Math.Abs(ox) != r && Math.Abs(oy) != r) continue;
                    int x = cx + ox, y = cy + oy;
                    if (IsMainMapCell(layout, reach, x, y, 0))
                        return (x, y);
                }
            }
        }

        return (cx, cy);
    }

    internal static (int X, int Y)? PickMainMapSpot(
        AreaLayout layout,
        AreaPopulated? area,
        IReadOnlyList<(int X, int Y)>? taken,
        Random rng,
        bool preferNearSpawn,
        bool[]? reach = null)
    {
        int w = layout.GridW;
        int h = layout.GridH;
        if (w <= 0 || h <= 0) return null;

        var arrival = ResolveArrivalCell(layout);
        reach ??= ComputeReachable(layout, arrival);

        bool IsValidSpot((int X, int Y) p, int clearance) =>
            IsMainMapCell(layout, reach, p.X, p.Y, clearance);

        // Honour the core's Game_ENCOUNTERS_AT_ARRIVAL=1 testing override cleanly.
        if (area is not null && layout.Walkable is not null
            && Environment.GetEnvironmentVariable("Game_ENCOUNTERS_AT_ARRIVAL") == "1"
            && AreaPopulation.EncounterSpot(area, taken ?? [], rng, spacing: 14) is { } arrivalSpot
            && IsValidSpot(arrivalSpot, 0))
        {
            return arrivalSpot;
        }

        // For non-source placements (Astral Chains / Fountain / Zarokh inside recreated Mirage),
        // prefer the core's canonical EncounterSpot first for natural map-wide distribution.
        if (!preferNearSpawn && area is not null && layout.Walkable is not null
            && AreaPopulation.EncounterSpot(area, taken ?? [], rng, spacing: 24) is { } coreWideSpot
            && IsValidSpot(coreWideSpot, 1))
        {
            return coreWideSpot;
        }

        const int takenSpacing = 12;
        Dictionary<(int, int), List<(int X, int Y)>>? takenBuckets = null;
        if (taken is { Count: > 0 })
        {
            takenBuckets = new Dictionary<(int, int), List<(int X, int Y)>>();
            for (int i = 0; i < taken.Count; i++)
            {
                var cell = taken[i];
                var key = (cell.X / takenSpacing, cell.Y / takenSpacing);
                if (!takenBuckets.TryGetValue(key, out var bucket)) takenBuckets[key] = bucket = [];
                bucket.Add(cell);
            }
        }

        bool NearTaken(int x, int y)
        {
            if (takenBuckets is null) return false;
            int bx = x / takenSpacing, by = y / takenSpacing;
            for (int oy = -1; oy <= 1; oy++)
            {
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (!takenBuckets.TryGetValue((bx + ox, by + oy), out var bucket)) continue;
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        long dx = x - bucket[i].X, dy = y - bucket[i].Y;
                        if (dx * dx + dy * dy < (long)takenSpacing * takenSpacing) return true;
                    }
                }
            }
            return false;
        }

        var transitions = layout.AreaTransitions;
        bool NearTransition(int x, int y, int minDist)
        {
            long minSq = (long)minDist * minDist;
            for (int i = 0; i < transitions.Length; i++)
            {
                var tr = transitions[i].Transition;
                long dx = x - tr.GridX, dy = y - tr.GridY;
                if (dx * dx + dy * dy < minSq) return true;
            }
            return false;
        }

        const int step = 6;
        const long minSpawnSq = 28L * 28L;
        const long nearBandMinSq = 35L * 35L;
        const long nearBandMaxSq = 240L * 240L;

        var nearBand = new List<(int X, int Y)>();
        var mainPool = new List<(int X, int Y)>();

        for (int y = 3; y < h - 3; y += step)
        {
            int row = y * w;
            for (int x = 3; x < w - 3; x += step)
            {
                if (reach is not null && !reach[row + x]) continue;
                if (layout.InFeatureArea(x, y)) continue;
                if (!layout.WalkableFor(x, y, 2)) continue;

                long dx = x - arrival.X, dy = y - arrival.Y;
                long distSq = dx * dx + dy * dy;
                if (distSq < minSpawnSq) continue;
                if (NearTransition(x, y, 22)) continue;
                if (NearTaken(x, y)) continue;

                mainPool.Add((x, y));
                if (distSq >= nearBandMinSq && distSq <= nearBandMaxSq)
                    nearBand.Add((x, y));
            }
        }

        if (preferNearSpawn && nearBand.Count > 0)
            return nearBand[rng.Next(nearBand.Count)];
        if (mainPool.Count > 0)
            return mainPool[rng.Next(mainPool.Count)];

        // Canonical core fallback when strict clearance/spacing filters find no cells on tight layouts.
        if (area is not null && layout.Walkable is not null
            && AreaPopulation.EncounterSpot(area, taken ?? [], rng, spacing: 12) is { } fallbackCoreSpot
            && IsValidSpot(fallbackCoreSpot, 0))
        {
            return fallbackCoreSpot;
        }

        // Relaxed main-map scan (clearance 0, ignore taken, still strictly reachable & outside FeatureAreas).
        var relaxed = new List<(int X, int Y)>();
        for (int y = 2; y < h - 2; y += step)
        {
            int row = y * w;
            for (int x = 2; x < w - 2; x += step)
            {
                if (reach is not null && !reach[row + x]) continue;
                if (layout.InFeatureArea(x, y)) continue;
                if (!layout.WalkableFor(x, y, 0)) continue;
                long dx = x - arrival.X, dy = y - arrival.Y;
                if (dx * dx + dy * dy < 14L * 14L) continue;
                relaxed.Add((x, y));
            }
        }
        if (relaxed.Count > 0)
            return relaxed[rng.Next(relaxed.Count)];

        // Last-resort bounded spiral near arrival (still strictly reachable & outside FeatureAreas).
        for (int r = 4; r <= 48; r += 2)
        {
            for (int oy = -r; oy <= r; oy += 2)
            {
                for (int ox = -r; ox <= r; ox += 2)
                {
                    if (Math.Abs(ox) != r && Math.Abs(oy) != r) continue;
                    int x = arrival.X + ox, y = arrival.Y + oy;
                    if (IsMainMapCell(layout, reach, x, y, 0))
                        return (x, y);
                }
            }
        }

        return null;
    }

    static int ResolveAreaLevel(Player player, int hintedLevel = 0)
    {
        if (hintedLevel > 0) return hintedLevel;
        if (Game.MapRunOf(player) is { Area.Level: > 0 } run) return run.Area.Level;
        if (player.Seed != 0 && !string.IsNullOrEmpty(player.Layout.Id))
        {
            int played = ServerLevels.PlayedLevel(player.Layout.Id, player.Seed);
            if (played > 0) return played;
        }
        int fromLayout = ServerLevels.AreaLevel(player.Layout.Id);
        return fromLayout > 0 ? fromLayout : 68;
    }

    static byte LoadFaridunRulesetRow()
    {
        if (ClientTables.TableOrNull("Rulesets") is { } rulesets)
        {
            foreach (var row in rulesets)
            {
                if (string.Equals(row.TextOrNull("Id"), "FaridunRules", StringComparison.Ordinal)
                    && row.Index >= 0 && row.Index <= byte.MaxValue)
                    return (byte)row.Index;
            }
        }
        return DefaultFaridunRulesetRow;
    }

    static IReadOnlyDictionary<string, ushort> LoadFaridunWishRows()
    {
        var map = new Dictionary<string, ushort>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("FaridunWishes") is not { } table) return map;
        foreach (var row in table)
        {
            if (row.Index < 0 || row.Index > ushort.MaxValue) continue;
            string? id = row.TextOrNull("Id");
            if (!string.IsNullOrEmpty(id))
                map[id] = (ushort)row.Index;
        }
        return map;
    }

    static string CharacterKeyOf(Player player) =>
        player.Character?.Id is Guid id
            ? id.ToString("N")
            : (player.Character?.Name ?? "");

    static HashSet<uint> BuildWishCoinHashes()
    {
        var set = new HashSet<uint>();
        var items = Program.Items;
        if (items is null) return set;
        foreach (string id in new[] { CoinRestoreId, CoinDesecrateId, CoinKnowledgeBlueId, CoinPowerRedId, CoinSkillGreenId })
        {
            if (items.ById(id) is { Supported: true } bt)
                set.Add(bt.Hash);
        }
        return set;
    }

    static IReadOnlyDictionary<int, int> LoadLifeScalingPerLevel()
    {
        var map = new Dictionary<int, int>();
        if (!ClientTables.Has("FaridunLifeScalingPerLevel")) return map;
        foreach (var row in ClientTables.Table("FaridunLifeScalingPerLevel"))
        {
            int lvl = row.Index + 1;
            int val = row.IntOrNull("MoreLife") ?? 0;
            if (val > 0) map[lvl] = val;
        }
        return map;
    }

    async Task TellAsync(Player player, string text)
    {
        string formatted = "[Mirage] " + text;
        if (TellSink is { } sink)
            await sink(player, formatted).ConfigureAwait(false);
        if (Program.GameLogicOrNull is not null)
            await Program.PlayerOf(player).Tell(formatted).ConfigureAwait(false);
    }
}
