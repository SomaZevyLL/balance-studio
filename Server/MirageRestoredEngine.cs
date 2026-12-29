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
    const ushort ItemErrorTargetNotIdentified = 0x04BC;
    const int ObjectInteractReach = 6;

    // Confirmed object / NPC / monster / item paths from client.db and game-files.zip
    public const string VarashtaNpcId = "Metadata/NPC/League/Faridun/Kubera/Varashta";
    public const string InitiatorObjectId = "Metadata/MiscellaneousObjects/Faridun/FaridunInitiatorTEMP";
    public const string DjinnPortalObjectId = "Metadata/MiscellaneousObjects/Faridun/DjinnPortal";
    public const string AstralChainObjectId = "Metadata/MiscellaneousObjects/Faridun/FaridunAstralChain";
    public const string AstralChainAnchorObjectId = "Metadata/MiscellaneousObjects/Faridun/FaridunAstralChainAnchor";
    public const string FountainObjectId = "Metadata/MiscellaneousObjects/Faridun/FaridunFountain";
    public const string ZarokhSpawnerObjectId = "Metadata/MiscellaneousObjects/Faridun/ZarokhSpawner";
    public const string RewardCacheChestId = "Metadata/Chests/FaridunChests/FaridunRewardCache";
    public const string SmallChestId = "Metadata/Chests/FaridunChests/FaridunChestSmall";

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

    public sealed class SourceEncounterState
    {
        public readonly object Gate = new();
        public bool Initialized;
        public bool Spawned;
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
        public bool PortalOpen;
        public List<MirageWishDefinition> OfferedWishes = [];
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
    readonly ConcurrentDictionary<string, PendingMirageHandoff> _pendingHandoffs = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<ulong, MirageRunState> _mirageRunsByInstanceNumber = new();
    readonly ConcurrentDictionary<uint, byte> _seenMirageBossKills = new();
    readonly Lazy<IReadOnlyDictionary<int, int>> _lifeScalingByLevel = new(LoadLifeScalingPerLevel);
    readonly Lazy<HashSet<uint>> _wishCoinHashes;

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

    public bool IsRegistered => _areaPopulatedSub is not null && _disposed == 0;

    public void Register(string ownerId)
    {
        if (_disposed != 0) return;
        string id = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio-mirage" : ownerId;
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

    public static bool IsEligibleSourceMapAreaId(string? areaId, bool isMapAreaFlag, int areaLevel, int minAreaLevel)
    {
        if (!isMapAreaFlag || string.IsNullOrWhiteSpace(areaId)) return false;
        if (areaLevel < Math.Clamp(minAreaLevel, MirageRestoredConfig.MinAreaLevelLimit, MirageRestoredConfig.MaxAreaLevelLimit))
            return false;
        string id = areaId.Trim();
        if (!id.StartsWith("Map", StringComparison.OrdinalIgnoreCase)) return false;
        for (int i = 0; i < ExcludedAreaTokens.Length; i++)
        {
            if (id.Contains(ExcludedAreaTokens[i], StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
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
        if (player.Instance is not { } instance) return FalseTask;

        if (_sourceEncounters.TryGetValue(instance, out var src))
        {
            uint initId, portalId;
            lock (src.Gate)
            {
                initId = src.InitiatorObjectId;
                portalId = src.PortalObjectId;
            }
            if (use.TargetId != 0 && use.TargetId == initId)
                return HandleSourceInitiatorUseAsync(player, src, requestedAt);
            if (use.TargetId != 0 && use.TargetId == portalId)
                return HandleSourcePortalUseAsync(player, src, cfg, requestedAt);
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
            if (use.TargetId != 0 && use.TargetId == retId)
                return HandleReturnPortalUseAsync(player, run, requestedAt);
            if (chain is not null)
                return HandleAstralChainUseAsync(player, run, chain, cfg, requestedAt);
            if (cache is not null)
                return HandleMirageCacheUseAsync(player, run, cache, cfg, requestedAt);
            if (use.TargetId != 0 && use.TargetId == fountainId)
                return HandleFountainUseAsync(player, run, cfg, requestedAt);
            if (use.TargetId != 0 && use.TargetId == zarokhId)
                return HandleZarokhSpawnerUseAsync(player, run, requestedAt);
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
        int areaLevel = ResolveAreaLevel(player, area.Level);
        bool isMap = ServerLevels.IsMapArea(player.Layout.Id) || Game.MapDevices.IsMapArea(player.Layout.Hash);
        if (Game.IsCampaignCombatArea(player.Layout.Id)) return;
        if (!IsEligibleSourceMapAreaId(player.Layout.Id, isMap, areaLevel, cfg.MinAreaLevel)) return;

        var st = _sourceEncounters.GetOrCreateValue(instance);
        lock (st.Gate)
        {
            if (st.Initialized) return;
            st.Initialized = true;
        }

        if (!ShouldSpawnForSeed(cfg, area.Seed)) return;

        var rng = new Random(unchecked(area.Seed ^ 0x4D495241));
        var (cx, cy) = PickOpenCell(player.Layout, area.Taken, rng);
        await PlaceSourceEncounterAtAsync(player, instance, st, cfg, cx, cy, (byte)Math.Clamp(areaLevel, 1, 100), rng, announce: false)
            .ConfigureAwait(false);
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
        bool announce)
    {
        var wishes = RollWishes(cfg.WishChoicesCount, rng);
        var portalPos = FindNearbyWalkable(player.Layout, cx, cy, 5, 3);
        var varashtaPos = FindNearbyWalkable(player.Layout, cx, cy, -4, 3);

        uint initId = player.TakeObjectId();
        uint portalId = player.TakeObjectId();

        lock (st.Gate)
        {
            st.Spawned = true;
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
            st.PortalObjectId = portalId;
            st.OfferedWishes = wishes;
            st.SelectedWish = null;
            st.InitiatorActivated = false;
            st.PortalOpen = false;
        }

        await SpawnMirageWorldObjectAsync(
            player, initId, InitiatorObjectId, cx, cy,
            new StateMachineData([0, 0, 1, 1, 1], 0, ["activated", "warlock", "chain1", "chain2", "chain3"]),
            interactionFlags: 1, "Mirage initiator").ConfigureAwait(false);

        await SpawnMirageWorldObjectAsync(
            player, portalId, DjinnPortalObjectId, portalPos.X, portalPos.Y,
            new StateMachineData([0], 0, ["ready"]),
            interactionFlags: 1, "Mirage DjinnPortal (closed)").ConfigureAwait(false);

        await EnsureVarashtaSpawnedForPlayerAsync(player, st).ConfigureAwait(false);
        foreach (var peer in instance.InGamePlayers())
        {
            if (peer != player)
                await EnsureVarashtaSpawnedForPlayerAsync(peer, st).ConfigureAwait(false);
        }

        await SpawnGuardPackAsync(player, cx, cy, areaLevel, InitiatorWardenId, packSize: 4, rng).ConfigureAwait(false);

        if (announce)
        {
            await TellAsync(player, InGameText.L(
                "Энкаунтер Миража создан рядом с вами. Поговорите с Вараштой (или используйте /bs_mirage), выберите желание и войдите в Портал Джинна.",
                "Mirage encounter spawned nearby. Speak with Varashta (or use /bs_mirage), choose a Wish, and enter the Djinn Portal."))
                .ConfigureAwait(false);
        }
    }

    async Task EnsureVarashtaSpawnedForPlayerAsync(Player player, SourceEncounterState st)
    {
        if (player.Closed || player.LeavingArea) return;
        int vx, vy;
        lock (st.Gate)
        {
            if (!st.Spawned || st.VarashtaByPlayer.TryGetValue(player, out _)) return;
            vx = st.VarashtaX;
            vy = st.VarashtaY;
        }

        if (Game.Npcs.Find(VarashtaNpcId) is not { Supported: true } baseNpc) return;
        var emergedNpc = baseNpc with { StateMachine = new StateMachineData([3], 0, ["emerge"]) };
        uint npcId = await Game.SpawnNpc(player, emergedNpc, vx, vy, 0f).ConfigureAwait(false);
        lock (st.Gate) st.VarashtaByPlayer.AddOrUpdate(player, new(npcId));

        // Transition emerge -> 2 so client runs on_state_emerge_2 (ShowMinimapIcon + EnableTargetable).
        int smIdx = baseNpc.Components?.ToList().IndexOf("StateMachine") ?? -1;
        if (smIdx >= 0)
        {
            await Game.SendWorldRecord(
                player, npcId,
                InstanceEntities.StateMachineUpdate(npcId, (byte)smIdx, new StateMachineData([2], 0, ["emerge"])),
                "0x02bc Varashta emerge=2").ConfigureAwait(false);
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
                    $"Вы в Мираже ({w.NameRu}: {w.EffectRu}). Разрушьте Астральные цепи ({run.BrokenChains}/{Math.Max(1, run.TotalChains)}) и откройте тайники. Выход: Портал Джинна у входа или /bs_mirage leave.",
                    $"Entered Mirage ({w.NameEn}: {w.EffectEn}). Break the Astral Chains ({run.BrokenChains}/{Math.Max(1, run.TotalChains)}) and loot caches. Exit via the entry Djinn Portal or /bs_mirage leave."))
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

        // 1. Place Return DjinnPortal near spawn (always ready=1 so player can leave at any time)
        var spawnCell = player.Layout.Near((player.Layout.SpawnX, player.Layout.SpawnY));
        var returnPos = FindNearbyWalkable(player.Layout, spawnCell.X, spawnCell.Y, 4, 2);
        uint returnPortalId = player.TakeObjectId();
        lock (run.Gate)
        {
            run.ReturnPortalObjectId = returnPortalId;
            run.ReturnPortalX = returnPos.X;
            run.ReturnPortalY = returnPos.Y;
        }
        await SpawnMirageWorldObjectAsync(
            player, returnPortalId, DjinnPortalObjectId, returnPos.X, returnPos.Y,
            new StateMachineData([1], 0, ["ready"]),
            interactionFlags: 1, "Mirage return DjinnPortal (ready)").ConfigureAwait(false);

        // 2. Place Astral Chains + Anchors + Wardens
        int chainCount = Math.Clamp(cfg.AstralChainCount, MirageRestoredConfig.MinAstralChainCount, MirageRestoredConfig.MaxAstralChainCount);
        lock (run.Gate) run.TotalChains = chainCount;

        for (int i = 0; i < chainCount; i++)
        {
            var (cx, cy) = PickOpenCell(player.Layout, area.Taken, rng);
            var anchorPos = FindNearbyWalkable(player.Layout, cx, cy, 4, -2);

            uint chainId = player.TakeObjectId();
            uint anchorId = player.TakeObjectId();
            uint wardenId = 0;

            string wardenType = i == chainCount - 1 ? WildBossId : ChainWardenId;
            var wardenRarity = i == chainCount - 1 ? MonsterRarity.Unique : MonsterRarity.Rare;
            wardenId = await TrySpawnSingleMonsterAsync(player, wardenType, level, wardenRarity, cx + 2, cy + 2).ConfigureAwait(false);
            await SpawnGuardPackAsync(player, cx, cy, level, null, packSize: 3, rng).ConfigureAwait(false);

            var node = new MirageChainNode
            {
                Index = i + 1,
                ChainObjectId = chainId,
                AnchorObjectId = anchorId,
                X = cx,
                Y = cy,
                WardenMonsterId = wardenId,
            };
            lock (run.Gate) run.ChainsById[chainId] = node;

            await SpawnMirageWorldObjectAsync(
                player, chainId, AstralChainObjectId, cx, cy,
                new StateMachineData([0, 1, 1, 1], 0, ["broken", "chain_1", "chain_2", "chain_3"]),
                interactionFlags: 1, $"Mirage AstralChain #{i + 1}").ConfigureAwait(false);

            await SpawnMirageWorldObjectAsync(
                player, anchorId, AstralChainAnchorObjectId, anchorPos.X, anchorPos.Y,
                new StateMachineData([1, 1], 0, ["connect_chain", "anomaly_broken"]),
                interactionFlags: 0, $"Mirage AstralChainAnchor #{i + 1}").ConfigureAwait(false);
        }

        // 3. Place Fountain of Wealth (always 1 inside Mirage, boosted by Wish for Gold)
        var (fx, fy) = PickOpenCell(player.Layout, area.Taken, rng);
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

        // 4. Place Zarokh Anomaly Spawner
        var (zx, zy) = PickOpenCell(player.Layout, area.Taken, rng);
        uint zarokhId = player.TakeObjectId();
        lock (run.Gate)
        {
            run.ZarokhObjectId = zarokhId;
            run.ZarokhX = zx;
            run.ZarokhY = zy;
        }
        await SpawnMirageWorldObjectAsync(
            player, zarokhId, ZarokhSpawnerObjectId, zx, zy,
            new StateMachineData([1], 0, ["activated"]),
            interactionFlags: 1, "Mirage ZarokhSpawner").ConfigureAwait(false);
    }

    // ---- Varashta Wish Dialogue, Selection, and Portal Entry ----

    async Task<bool> HandleVarashtaTalkAsync(Player player, SourceEncounterState st)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return false;
        await SendWishMenuToChatAsync(player, st).ConfigureAwait(false);
        // Return false so native S->C 0x84 dialogue opens with Varashta's options (which OnNpcOption handles cleanly).
        return false;
    }

    static int? ResolveWishIndexFromNpcOption(NpcOption option, SourceEncounterState st)
    {
        int count;
        lock (st.Gate) count = st.OfferedWishes.Count;
        if (count == 0) return null;

        // "Make A Wish" (0) or "Introduction" (1): intercept so unmapped FaridunChoicesWindow never logs/errors; pick wish 0.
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

    public async Task<bool> HandleSelectWishAsync(Player player, SourceEncounterState st, int wishZeroBasedIndex, bool closeNpcDialogue)
    {
        MirageWishDefinition? chosen;
        uint portalId, initId;
        int px, py, ix, iy;
        lock (st.Gate)
        {
            if (wishZeroBasedIndex < 0 || wishZeroBasedIndex >= st.OfferedWishes.Count)
                return false;
            chosen = st.OfferedWishes[wishZeroBasedIndex];
            st.SelectedWish = chosen;
            st.PortalOpen = true;
            st.InitiatorActivated = true;
            portalId = st.PortalObjectId;
            initId = st.InitiatorObjectId;
            px = st.PortalX;
            py = st.PortalY;
            ix = st.InitiatorX;
            iy = st.InitiatorY;
        }

        if (closeNpcDialogue && Program.GameLogicOrNull is not null)
        {
            try { await Program.WorldOf(player).NpcClose("0x0084 close Varashta wish dialogue").ConfigureAwait(false); }
            catch { /* ignore on disconnected test players */ }
        }

        if (portalId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, portalId, DjinnPortalObjectId, px, py,
                new StateMachineData([1], 0, ["ready"]),
                "Mirage DjinnPortal ready=1").ConfigureAwait(false);
        }

        if (initId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, initId, InitiatorObjectId, ix, iy,
                new StateMachineData([1, 1, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"]),
                "Mirage Initiator activated=1").ConfigureAwait(false);
        }

        await TellAsync(player, InGameText.L(
            $"Выбрано желание: {chosen.NameRu} ({chosen.EffectRu}). Портал Джинна открыт — нажмите на него или введите /bs_mirage enter.",
            $"Wish selected: {chosen.NameEn} ({chosen.EffectEn}). The Djinn Portal is open — click it or type /bs_mirage enter."))
            .ConfigureAwait(false);
        return true;
    }

    async Task<bool> HandleSourceInitiatorUseAsync(Player player, SourceEncounterState st, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int ix, iy;
        lock (st.Gate) (ix, iy) = (st.InitiatorX, st.InitiatorY);

        if (!Game.TryBeginObjectWalk(player, requestedAt, ix, iy, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        await SendWishMenuToChatAsync(player, st).ConfigureAwait(false);
        return true;
    }

    async Task<bool> HandleSourcePortalUseAsync(Player player, SourceEncounterState st, MirageRestoredConfig cfg, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int px, py;
        lock (st.Gate) (px, py) = (st.PortalX, st.PortalY);

        if (!Game.TryBeginObjectWalk(player, requestedAt, px, py, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        await TryEnterMirageAsync(player, st, cfg).ConfigureAwait(false);
        return true;
    }

    async Task TryEnterMirageAsync(Player player, SourceEncounterState st, MirageRestoredConfig cfg)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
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
        lock (st.Gate)
        {
            wish = st.SelectedWish;
            px = st.PortalX;
            py = st.PortalY;
            areaLevel = st.AreaLevel;
        }

        if (wish is null)
        {
            await SendWishMenuToChatAsync(player, st).ConfigureAwait(false);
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
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int rx, ry;
        lock (run.Gate) (rx, ry) = (run.ReturnPortalX, run.ReturnPortalY);

        if (!Game.TryBeginObjectWalk(player, requestedAt, rx, ry, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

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
        lock (run.Gate)
        {
            if (chain.Broken) return;
            chain.Broken = true;
            run.BrokenChains++;
            broken = run.BrokenChains;
            total = Math.Max(1, run.TotalChains);
            if (broken >= total && !run.CompletionRewarded)
            {
                run.CompletionRewarded = true;
                allComplete = true;
            }
        }

        await UpdateMirageObjectStateAsync(
            player, chain.ChainObjectId, AstralChainObjectId, chain.X, chain.Y,
            new StateMachineData([1, 0, 0, 0], 0, ["broken", "chain_1", "chain_2", "chain_3"]),
            "Mirage AstralChain broken=1").ConfigureAwait(false);

        if (chain.AnchorObjectId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, chain.AnchorObjectId, AstralChainAnchorObjectId, chain.X, chain.Y,
                new StateMachineData([0, 2], 0, ["connect_chain", "anomaly_broken"]),
                "Mirage AstralChainAnchor broken").ConfigureAwait(false);
        }

        // Spawn a Mirage Reward Cache right beside the broken chain!
        var cachePos = FindNearbyWalkable(player.Layout, chain.X, chain.Y, 2, 2);
        string chestType = allComplete ? RewardCacheChestId : SmallChestId;
        uint cacheId = player.TakeObjectId();
        var cache = new MirageCacheNode
        {
            ObjectId = cacheId,
            ChestType = chestType,
            X = cachePos.X,
            Y = cachePos.Y,
            IsFinalCache = allComplete,
        };
        lock (run.Gate) run.CachesById[cacheId] = cache;

        StateMachineData? sm = chestType == SmallChestId
            ? new StateMachineData([0], 0, ["chest_opened"])
            : null;
        await SpawnMirageWorldObjectAsync(
            player, cacheId, chestType, cachePos.X, cachePos.Y, sm, interactionFlags: 1,
            $"Mirage reward cache ({chestType})").ConfigureAwait(false);

        await TellAsync(player, allComplete
            ? InGameText.L(
                $"Все Астральные цепи разрушены ({broken}/{total})! Появился главный Тайник Миража.",
                $"All Astral Chains broken ({broken}/{total})! The final Mirage Reward Cache has appeared.")
            : InGameText.L(
                $"Астральная цепь разрушена ({broken}/{total})! Появился тайник Миража.",
                $"Astral Chain broken ({broken}/{total})! A Mirage cache has appeared."))
            .ConfigureAwait(false);
    }

    async Task<bool> HandleMirageCacheUseAsync(Player player, MirageRunState run, MirageCacheNode cache, MirageRestoredConfig cfg, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        if (!Game.TryBeginObjectWalk(player, requestedAt, cache.X, cache.Y, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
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

        StateMachineData? openedSm = cache.ChestType == SmallChestId
            ? new StateMachineData([1], 0, ["chest_opened"])
            : null;
        await SpawnMirageWorldObjectAsync(
            player, cache.ObjectId, cache.ChestType, cache.X, cache.Y, openedSm, interactionFlags: 0,
            $"Mirage cache opened ({cache.ChestType})", opened: true, wake: false).ConfigureAwait(false);

        if (!GameEvents.AllowsLoot(player) || player.Instance is not { } instance) return true;

        var items = Game.ItemsFor(player);
        var rng = Game.AreaRng(player);
        var drops = BuildMirageCacheDrops(player, items, cfg, wish, areaLevel, cache.IsFinalCache, rng);

        // Route through native GameEvents.RunChestDrops so all Balance Studio / module chest hooks compose cleanly
        GameEvents.RunChestDrops(player, "chest", cache.ChestType, drops);

        for (int i = 0; i < drops.Count; i++)
        {
            var spot = FindNearbyWalkable(player.Layout, cache.X, cache.Y, rng.Next(-4, 5), rng.Next(-4, 5));
            var prepared = GameEvents.PrepareGroundItem(player, drops[i].Item);
            var ground = new WorldItemObject(spot.X, spot.Y, prepared);
            if (GameEvents.ClaimGroundItem(player, ground)) continue;
            uint dropId = instance.Ground.Add(ground, player, shared: true);
            if (dropId != 0)
                await Game.SendGroundItem(player, dropId, ground, $"Mirage cache ({drops[i].Type.Name})", justDropped: true)
                    .ConfigureAwait(false);
        }

        return true;
    }

    async Task<bool> HandleFountainUseAsync(Player player, MirageRunState run, MirageRestoredConfig cfg, double requestedAt)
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
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        lock (run.Gate)
        {
            if (run.FountainUsed) return true;
            run.FountainUsed = true;
        }

        await UpdateMirageObjectStateAsync(
            player, run.FountainObjectId, FountainObjectId, fx, fy,
            new StateMachineData([1], 0, ["activated"]),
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
        return true;
    }

    async Task<bool> HandleZarokhSpawnerUseAsync(Player player, MirageRunState run, double requestedAt)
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
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now).ConfigureAwait(false);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        lock (run.Gate)
        {
            if (run.ZarokhActivated) return true;
            run.ZarokhActivated = true;
        }

        await UpdateMirageObjectStateAsync(
            player, run.ZarokhObjectId, ZarokhSpawnerObjectId, zx, zy,
            new StateMachineData([2], 0, ["activated"]),
            "Mirage ZarokhSpawner activated=2").ConfigureAwait(false);

        await SpawnGuardPackAsync(player, zx, zy, areaLevel, ChainWardenId, packSize: 5, Game.AreaRng(player)).ConfigureAwait(false);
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

    static Task NotifyWishCoinRefusalAsync(Player player, string reason, MirageRestoredConfig cfg)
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
            var pos = FindNearbyWalkable(player.Layout, here.X, here.Y, 4, 0);
            byte lvl = (byte)Math.Clamp(ResolveAreaLevel(player), 68, 100);
            await PlaceSourceEncounterAtAsync(player, inst, st, cfg, pos.X, pos.Y, lvl, Random.Shared, announce: true).ConfigureAwait(false);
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
        if (player.Instance is { } curInst && _mirageRuns.TryGetValue(curInst, out var activeRun))
        {
            string wName = InGameText.IsRu ? activeRun.Wish?.NameRu ?? "—" : activeRun.Wish?.NameEn ?? "—";
            await TellAsync(player, InGameText.L(
                $"Мираж активен · Желание: {wName} · Цепи: {activeRun.BrokenChains}/{Math.Max(1, activeRun.TotalChains)} · Выход: /bs_mirage leave",
                $"Inside Mirage · Wish: {wName} · Chains: {activeRun.BrokenChains}/{Math.Max(1, activeRun.TotalChains)} · Exit: /bs_mirage leave"))
                .ConfigureAwait(false);
            return;
        }

        if (player.Instance is { } srcInst && _sourceEncounters.TryGetValue(srcInst, out var srcSt) && srcSt.Spawned)
        {
            await SendWishMenuToChatAsync(player, srcSt).ConfigureAwait(false);
            return;
        }

        await TellAsync(player, InGameText.L(
            $"Восстановленный Мираж активен (шанс {(cfg.GuaranteeOnMaps ? 100 : cfg.BaseChancePct):0.#}%, мин. ур. {cfg.MinAreaLevel}, желаний: {cfg.WishChoicesCount}). Команды: /bs_mirage [1..{cfg.WishChoicesCount} | enter | leave | status].",
            $"Restored Mirage active (chance {(cfg.GuaranteeOnMaps ? 100 : cfg.BaseChancePct):0.#}%, min lvl {cfg.MinAreaLevel}, wishes: {cfg.WishChoicesCount}). Commands: /bs_mirage [1..{cfg.WishChoicesCount} | enter | leave | status]."))
            .ConfigureAwait(false);
    }

    // ---- Low-level Spawn / Packet / Utility Helpers ----

    static async Task SendWishMenuToChatAsync(Player player, SourceEncounterState st)
    {
        List<MirageWishDefinition> list;
        MirageWishDefinition? selected;
        lock (st.Gate)
        {
            list = [.. st.OfferedWishes];
            selected = st.SelectedWish;
        }

        bool ru = InGameText.IsRu;
        var lines = new List<string>(list.Count + 2)
        {
            InGameText.L(ru,
                "Варашта предлагает желания (выберите пункт в диалоге Варашты или введите /bs_mirage 1..N):",
                "Varashta offers Wishes (pick a dialogue option at Varashta or type /bs_mirage 1..N):"),
        };
        for (int i = 0; i < list.Count; i++)
        {
            var w = list[i];
            string opt = i < VarashtaDialogueOptionNames.Length ? VarashtaDialogueOptionNames[i] : $"#{i + 1}";
            string mark = selected?.Id == w.Id ? " [✓]" : "";
            lines.Add(ru
                ? $"  {i + 1}) {w.NameRu} — {w.EffectRu} (диалог: «{opt}»){mark}"
                : $"  {i + 1}) {w.NameEn} — {w.EffectEn} (dialogue: \"{opt}\"){mark}");
        }
        if (selected is not null)
        {
            lines.Add(InGameText.L(ru,
                "Портал Джинна открыт: нажмите на него или введите /bs_mirage enter.",
                "Djinn Portal is open: click it or type /bs_mirage enter."));
        }
        await TellAsync(player, string.Join("\n", lines)).ConfigureAwait(false);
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
        bool wake = true)
    {
        if (QuestObjectTypes.Find(objectType) is not { } info) return;
        bool needsSm = info.Components.Contains("StateMachine");
        if (!QuestObject.CanSerialize(info.Components, haveStateMachine: needsSm && stateMachine is not null))
            return;

        var obj = new QuestObject(x, y, info.Components, Opened: opened)
        {
            Model = info.AnimatedModel,
            InteractionFlags = interactionFlags,
            StateMachine = needsSm ? stateMachine : null,
            Rarity = info.Components.Contains("Chest") ? (byte)ItemRarity.Magic : (byte)0,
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
        int x,
        int y,
        StateMachineData stateMachine,
        string logLabel)
    {
        if (QuestObjectTypes.Find(objectType) is not { } info) return;
        int smIdx = info.Components.ToList().IndexOf("StateMachine");
        if (smIdx >= 0)
        {
            await Game.SendWorldRecord(
                player,
                objId,
                InstanceEntities.StateMachineUpdate(objId, (byte)smIdx, stateMachine),
                $"0x02bc {logLabel} 0x{objId:x}").ConfigureAwait(false);
        }
        else
        {
            await SpawnMirageWorldObjectAsync(player, objId, objectType, x, y, stateMachine, interactionFlags: 1, logLabel, wake: false)
                .ConfigureAwait(false);
        }
    }

    async Task SpawnGuardPackAsync(Player player, int cx, int cy, byte level, string? leaderVarietyId, int packSize, Random rng)
    {
        if (!string.IsNullOrEmpty(leaderVarietyId))
            await TrySpawnSingleMonsterAsync(player, leaderVarietyId, level, MonsterRarity.Rare, cx + 3, cy - 2).ConfigureAwait(false);

        for (int i = 0; i < packSize; i++)
        {
            string vid = GuardMonsterIds[rng.Next(GuardMonsterIds.Length)];
            int ox = rng.Next(-10, 11);
            int oy = rng.Next(-10, 11);
            if (Math.Abs(ox) < 3 && Math.Abs(oy) < 3) ox = ox < 0 ? -5 : 5;
            await TrySpawnSingleMonsterAsync(player, vid, level, i == 0 ? MonsterRarity.Magic : MonsterRarity.Normal, cx + ox, cy + oy)
                .ConfigureAwait(false);
        }
    }

    async Task<uint> TrySpawnSingleMonsterAsync(Player player, string varietyId, byte level, MonsterRarity rarity, int targetX, int targetY)
    {
        if (Game.Monsters.Find(varietyId) is not { } variety) return 0;
        var at = player.Layout.Near((targetX, targetY));
        if (!player.Layout.WalkableFor(at.X, at.Y, 0)) return 0;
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

    static (int X, int Y) FindNearbyWalkable(AreaLayout layout, int cx, int cy, int dx, int dy)
    {
        var candidate = layout.Near((cx + dx, cy + dy));
        if (layout.WalkableFor(candidate.X, candidate.Y, 0)) return candidate;
        var fallback = layout.Near((cx, cy));
        return layout.WalkableFor(fallback.X, fallback.Y, 0) ? fallback : (cx, cy);
    }

    static (int X, int Y) PickOpenCell(AreaLayout layout, IReadOnlyList<(int X, int Y)>? taken, Random rng)
    {
        int w = layout.GridW > 0 ? layout.GridW : 256;
        int h = layout.GridH > 0 ? layout.GridH : 256;
        var spawn = (layout.SpawnX, layout.SpawnY);
        for (int attempt = 0; attempt < 90; attempt++)
        {
            int rx = rng.Next(12, Math.Max(13, w - 12));
            int ry = rng.Next(12, Math.Max(13, h - 12));
            var cell = layout.Near((rx, ry));
            if (!layout.WalkableFor(cell.X, cell.Y, 0)) continue;
            int distSq = (cell.X - spawn.SpawnX) * (cell.X - spawn.SpawnX) + (cell.Y - spawn.SpawnY) * (cell.Y - spawn.SpawnY);
            if (distSq < 18 * 18) continue;
            bool tooClose = false;
            if (taken is { Count: > 0 })
            {
                for (int i = 0; i < taken.Count; i++)
                {
                    int dx = cell.X - taken[i].X;
                    int dy = cell.Y - taken[i].Y;
                    if (dx * dx + dy * dy < 10 * 10)
                    {
                        tooClose = true;
                        break;
                    }
                }
            }
            if (tooClose) continue;
            return cell;
        }
        return FindNearbyWalkable(layout, spawn.SpawnX, spawn.SpawnY, 16, 12);
    }

    static int ResolveAreaLevel(Player player, int hintedLevel = 0)
    {
        if (hintedLevel > 0) return hintedLevel;
        if (Game.MapRunOf(player) is { Area.Level: > 0 } run) return run.Area.Level;
        int fromLayout = ServerLevels.AreaLevel(player.Layout.Id);
        return fromLayout > 0 ? fromLayout : 68;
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

    static Task TellAsync(Player player, string text) =>
        Program.GameLogicOrNull is null ? Task.CompletedTask : Program.PlayerOf(player).Tell("[Mirage] " + text);
}
