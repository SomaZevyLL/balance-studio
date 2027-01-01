using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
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
    string? GuaranteedItemId = null,
    MirageDjinnSigil Sigil = MirageDjinnSigil.None,
    bool ScalesWithEffect = false,
    string? AudioId = null,
    int MinAreaLevel = 0,
    int BaseWeight = 100,
    bool IsClassicCore = false);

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
public sealed partial class MirageRestoredEngine : IDisposable
{
    public const ushort MirageLoadingScreen = 1; // LoadingScreenOverrides[0] = Mirage ("Mirage of {0}")
    public const byte DefaultFaridunRulesetRow = 168; // Rulesets.dat row 168 (0xa8) = FaridunRules (ClientFaridun)
    public const int NativeWishChoiceCount = 3; // FaridunChoicesWindow always allocates exactly 3 card widgets
    public const byte FaridunRulesSubIdRegion = 0x00; // S->C 0x02c9 ruleset 168: u8 0, i32 entryX, i32 entryY, u16 lz4Len, lz4(bitset)
    public const byte FaridunRulesSubIdShowWishes = 0x01; // S->C 0x02c9 ruleset 168: u8 1, u8 count(3), 3 * u16 LE FaridunWishes row
    public const byte FaridunRulesSubIdClearWishes = 0x02;
    public const byte FaridunRulesSubIdComplete = 0x02; // S->C 0x02c9 ruleset 168: u8 2 ("MIRAGE COMPLETE")
    public const byte FaridunRulesActionChooseWish = 0x00; // C->S 0x02ca ruleset 168: u8 0, u8 wishIndex (0..2)
    public const byte FaridunWishesUiKind = 102; // S->C 0x007b kind 0x66 (102): native FaridunChoicesWindow

    // P5.5 Mirage 2.0 native protocol constants (resolved/validated dynamically via client.db)
    public const string MirageEnvironmentId = "FaridunLeagueMirage";
    public const ushort DefaultMirageEnvironmentRow = 1382;
    public const string MirageEnvironmentKey = "mirage";
    public const string MirageShockwaveArt = "Metadata/Effects/Spells/monsters_effects/League_Faridun/mechanics/initial_shockwave/shockwave.ao";
    public const double MirageShockwaveDurationSeconds = 3.0;
    public const string AstralChainBeamId = "FaridunAstralChainLarge";
    public const string AstralChainBeamBone = "phys_tri_astralChain_large_01_jntBnd";
    public const float BeamWorldUnitsPerCell = 250f / 23f;
    public const double BeamBreakDelaySeconds = 0.4;
    public const double ChainCacheDelaySeconds = 0.3;
    public const double ChainRemoveDelaySeconds = 1.7;
    public const float ChainPullDurationSeconds = 0.3f;
    public const int CanonicalFaridunEssenceChancePct = 4;
    public const ushort MirageReturnSkillId = 36692;
    public const string MirageReturnEffectId = "MiragePortalReturn";
    public const double MirageReturnCastSeconds = 0.5;
    public const ushort MirageExitPortalVariation = 256; // MicrotransactionPortalVariations Index 256 = SekhemaPortal
    public const int ZarokhAnomalyWakeRadius = 25;
    public const double ZarokhWatchIntervalSeconds = 0.25;
    public const int SourceGuardWardenCount = 2;
    const long ZarokhAudioCooldownMs = 12_000;
    const int CoOpEntryWaitTimeoutMs = 15_000;

    // Varashta Kubera/rig.amd clip indices (S->C 0x01b2) and Astral Chain break clip
    public const uint VarashtaEmergeClip = 0;
    public const uint VarashtaIdleClip = 1;
    public const uint VarashtaPortalClip = 3;
    public const uint VarashtaPortalEndClip = 4;
    public const uint VarashtaPortalStartClip = 5;
    public const uint AstralChainBreakClip = 0;

    // InstanceState.ContentState keys (survive re-entry and party join)
    const string ContentKeySource = "bs.mirage.source";
    const string ContentKeySourceMirageInstance = "bs.mirage.instance";
    const string ContentKeySourceFreed = "bs.mirage.freed";
    const string ContentKeySourceGuards = "bs.mirage.guards";
    const string ContentKeySourceWish = "bs.mirage.wish";
    const string ContentKeySourceSigil = "bs.mirage.sigil";
    const string ContentKeySourceComplete = "bs.mirage.complete";
    const string ContentKeySourceTold = "bs.mirage.told";
    const string ContentKeyRealmReturn = "bs.mirage.return";
    const string ContentKeyRealmSigil = "bs.mirage.realm.sigil";
    const string ContentKeyRealmDone = "bs.mirage.done";
    const string ContentKeyRealmBroken = "bs.mirage.broken";
    const string ContentKeyRealmChainAt = "bs.mirage.chainat";
    const string ContentKeyRealmTriggered = "bs.mirage.triggered";

    static readonly (int Dx, int Dy)[] AnchorOffsets = [(0, -20), (17, 10), (-17, 10)];

    // Confirmed NPC & NPCTextAudio identifiers (resolved dynamically by Id from client.db)
    public const string ZarokhNpcId = "Metadata/Monsters/FaridunLeague/Zarokh/Zarokh";
    public const string AudioVarashtaIntroId = "Varashta_Introduction_Wild";
    public const string AudioVarashtaWishGenericId = "Varashta_Wish_Generic_Random";
    public const string AudioVarashtaBreakChainId = "Varashta_Tutorial_02";
    public const string AudioVarashtaDjinnFreedId = "Varashta_DjinnFreed_Random";
    public const string AudioZarokhAnomalyId = "Zarokh_Mirage_Rescue_Random";
    public const string AudioZarokhAnomalyFallbackId = "Zarokh_Mirage_Anomaly_Random";

    public static readonly string[] AllMirageAudioIds =
        new[]
        {
            AudioVarashtaIntroId,
            AudioVarashtaWishGenericId,
            AudioVarashtaBreakChainId,
            AudioVarashtaDjinnFreedId,
            AudioZarokhAnomalyId,
            AudioZarokhAnomalyFallbackId,
            AudioVarashtaMinibossId,
        }
        .Concat(ExtendedWishCatalog.Select(w => w.AudioId).Where(a => !string.IsNullOrEmpty(a)).Select(a => a!))
        .Distinct(StringComparer.Ordinal)
        .ToArray();

    public static readonly string[] AllMirageSpecialMiscObjectIds =
    [
        BeamEffectObject.TypePath,
        MapPortalObject.MetadataPath,
        EffectObject.TypePath,
    ];

    public static readonly string[] MinorCacheBronzeIds =
    [
        "Metadata/Chests/Faridun/MinorCacheBronzeCurrency",
        "Metadata/Chests/Faridun/MinorCacheBronzeJewellery",
        "Metadata/Chests/Faridun/MinorCacheBronzeMisc",
        "Metadata/Chests/Faridun/MinorCacheBronzeWeapons",
        "Metadata/Chests/Faridun/MinorCacheBronzeArmour",
    ];

    public static readonly string[] MinorCacheSilverIds =
    [
        "Metadata/Chests/Faridun/MinorCacheSilverCurrency",
        "Metadata/Chests/Faridun/MinorCacheSilverJewellery",
        "Metadata/Chests/Faridun/MinorCacheSilverMisc",
        "Metadata/Chests/Faridun/MinorCacheSilverWeapons",
        "Metadata/Chests/Faridun/MinorCacheSilverArmour",
    ];

    public static readonly string[] MinorCacheGoldIds =
    [
        "Metadata/Chests/Faridun/MinorCacheGoldCurrency",
        "Metadata/Chests/Faridun/MinorCacheGoldJewellery",
        "Metadata/Chests/Faridun/MinorCacheGoldMisc",
        "Metadata/Chests/Faridun/MinorCacheGoldWeapons",
        "Metadata/Chests/Faridun/MinorCacheGoldArmour",
    ];

    public static readonly string[] ZarokhMonsterPackIds =
    [
        "FaridunWishZarokhMonsters1",
        "FaridunWishZarokhMonsters2",
        "FaridunWishZarokhMonsters3",
    ];

    public static readonly string[] AfarudMonsterPackIds =
    [
        "FaridunOverworldHumanShieldPack",
        "FaridunOverworldHumanDaggerPack",
    ];

    public const string AfarudShieldbearerId = "Metadata/Monsters/FaridunLeague/FaridunHumanShield";
    public const string AfarudBladedancerId = "Metadata/Monsters/FaridunLeague/FaridunHumanDaggers__";
    public const string ZarokhBladesoulId = "Metadata/Monsters/FaridunLeague/FaridunWraith/FaridunMinorDjinn";
    public const string ZarokhWarlockId = "Metadata/Monsters/FaridunLeague/FaridunWraith/FaridunMinorDjinnCaster";
    public const string ZarokhAstralInstrumentId = "Metadata/Monsters/FaridunLeague/FaridunWisp";
    public const string AstralAcolyteId = "Metadata/Monsters/FaridunLeague/FaridunAstralAcolyte";
    public const string AstralLichId = "Metadata/Monsters/FaridunLeague/FaridunGolemancer/FaridunGolemancer";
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
    public const string DjinnJewelCacheSilverId = "Metadata/Chests/Faridun/DjinnJewelCacheSilver";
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
        .. MinorCacheBronzeIds,
        .. MinorCacheSilverIds,
        .. MinorCacheGoldIds,
        RewardCacheChestId,
        WishCacheScarabsId,
        WishCacheStackedDecksId,
        WishCacheMapsId,
        WishCacheUniqueMapId,
        WishCacheUniqueJewelId,
        WishCacheUniqueWeaponId,
        WishCacheRedCoinId,
        WishCacheBlueCoinId,
        WishCacheGreenCoinId,
        DjinnJewelCacheBronzeId,
        DjinnJewelCacheSilverId,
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

    public const string InitiatorWardenId = "Metadata/Monsters/FaridunLeague/FaridunWarlock/FaridunWarlockTortureDevice___";
    public const string ChainWardenId = "Metadata/Monsters/FaridunLeague/FaridunWarlock/FaridunWarlockAstralChain";
    public const string WildBossId = "Metadata/Monsters/FaridunLeague/FaridunWildBoss/FaridunWildBoss";

    public static readonly string[] AllMirageMonsterIds =
    [
        .. GuardMonsterIds,
        InitiatorWardenId,
        ChainWardenId,
        WildBossId,
        AfarudShieldbearerId,
        AfarudBladedancerId,
        ZarokhBladesoulId,
        ZarokhWarlockId,
        ZarokhAstralInstrumentId,
        AstralAcolyteId,
        AstralLichId,
        GoldenVolatileMonsterId,
        FaridunFrogMonsterId,
        .. StandaloneAtlasBossIds,
        .. StandalonePinnacleBossIds,
    ];

    static readonly string[] AfarudUniqueNames =
    [
        "Saresh's Darkness",
        "The Bane of Hope",
        "Fleshrender",
        "The Desecrated Chalice",
        "Khatal's Weeping",
    ];

    static readonly string[] RestoredMarakethUniqueNames =
    [
        "Solerai's Radiance",
        "The Flame of Hope",
        "Skysunder",
        "The Sacred Chalice",
        "Khatal's Geyser",
    ];

    public static IReadOnlyList<string> AllAfarudUniqueNames => AfarudUniqueNames;
    public static IReadOnlyList<string> AllRestoredMarakethUniqueNames => RestoredMarakethUniqueNames;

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

    // Full 49-wish canonical Wishes 2.0 catalog defined in MirageRestoredEngine.Wishes.cs
    public static IReadOnlyList<MirageWishDefinition> WishCatalog => ExtendedWishCatalog;

    // Live PR #2440 & Mirage 2.0 Faridun league variant target stats applied inside recreated Mirage copies (via SetDeltaToAtLeast, zero double-counting).
    // Note: MapEssencePctChanceToHaveAdditionalFaridunEssence is applied dynamically in BuildMirageExtraStats from CanonicalFaridunEssenceChancePct (4%).
    static readonly (uint StatId, int TargetValue)[] MirageLeagueVariantStats =
    [
        (Stat.MapShrinesPctChanceToBeFaridun, 100),
        (Stat.MapStrongboxesContainXFaridunPacks, 2),
        (Stat.MapStrongboxesChanceToBeOpalescentPct, 10),
        (Stat.MapFaridunTormentedSpiritPctChanceToBeDeserter, 100),
        (Stat.MapBeyondFaridunRecreateEnabled, 1),
        (Stat.MapHarvestPctChanceForFaridunSeed, 50),
        (Stat.MapRitualFaridunPctChanceFaridunReward, 50),
        (Stat.MapRitualAllRewardsRevealed, 1),
        (Stat.MapLegionFaridunReplaceMarakethFaction, 1),
        (Stat.MapRogueExilePctChanceToBeFaridun, 100),
        (Stat.MapExpeditionPctChanceLogbooksDropWithFaridunImplicit, 50),
        (Stat.MapExpeditionFaridunMonsterMarkerCountPlus, 8),
        (Stat.MapBlightFaridunAdditionalSpecialLane, 1),
        (Stat.MapBreachFaridunEmpoweredMonsters, 1),
        (Stat.MapBreachFaridunSpecialModifiersEnabled, 1),
        (Stat.MapBreachHivebloodQuantityPlusPct, 10),
        (Stat.MapAbyssFaridunSurpriseEnabled, 1),
        (Stat.MapAbyssFaridunSpirePctChanceToDropSpecialAbyssBelt, 50),
        (Stat.MapDeliriumFaridunAdditionalMonsterSpawners, 2),
        (Stat.MapDeliriumPctChanceForHybridClusterJewels, 10),
        (Stat.MapUltimatumFaridunSpecialModifiersEnabled, 1),
        (Stat.MapUltimatumFaridunPctChanceCatalystRewardsConvertedToNewType, 50),
        (Stat.MapBlueprintsDropWithAdditionalSpecialImplicitPctChance, 25),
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
        ConcurrentDictionary<string, MirageChestSpec?> ResolvedChests,
        Dictionary<string, ushort> MiscBeamRows,
        Dictionary<string, ushort> EnvironmentRows,
        Dictionary<string, ushort> NpcRows,
        Dictionary<string, ushort> TextAudioRows,
        HashSet<string> MiscAnimatedPaths,
        HashSet<string> GrantedEffectIds,
        HashSet<ushort> PortalVariationIndices,
        Dictionary<string, (string VarietyId, int Weight)[]> MonsterPackMembers,
        HashSet<ushort> TownAndHideoutHashes,
        Dictionary<string, byte> RulesetRows,
        Dictionary<string, int> WishSigilById,
        HashSet<string> BuffTemplateIds,
        HashSet<string> GroundEffectTypeIds,
        HashSet<string> ClientStringIds,
        HashSet<int> NamelessSeerGiftTalkRows,
        StateMachineData? ReflectingMistStateMachine);

    static volatile ClientRegisterCache? _registerCache;

    sealed class ClickDebounceState
    {
        public uint LastObjectId;
        public long LastObjectTick;
        public bool HasObjectTick;
        public long LastPortalTick;
        public bool HasPortalTick;
        public int PortalTransferInFlight;
        public long LastReminderTick;
        public bool HasReminderTick;
        public long LastMapDeviceHintTick;
        public bool HasMapDeviceHintTick;
    }

    sealed class ReturnCastState(InstanceState instance)
    {
        public InstanceState Instance { get; } = instance;
        public volatile int Action;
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
        public bool MirageCompleted;
        public bool ChainBrokenTold;
        public int LiveGuardCount;
        public ulong MirageInstanceNumber;
        public TaskCompletionSource<ulong>? MirageEntryInFlight;
        public readonly HashSet<uint> GuardWardenIds = [];
        public List<MirageWishDefinition> OfferedWishes = [];
        public IReadOnlyList<MirageWishDefinition> NativeChoices => OfferedWishes;
        public MirageDjinnSigil ActiveSigil;
        public MirageWishDefinition? SelectedWish;
        internal sealed record NpcRef(uint Id);
        internal readonly ConditionalWeakTable<Player, NpcRef> VarashtaByPlayer = new();
    }

    internal sealed class MirageChainAnchor
    {
        public int AnchorIndex;
        public uint AnchorObjectId;
        public uint BeamObjectId;
        public uint WardenMonsterId;
        public int X;
        public int Y;
        public bool Broken;
        [System.Text.Json.Serialization.JsonIgnore] public MirageChainNode Chain = null!;
    }

    internal sealed class MirageChainNode
    {
        public int Index;
        public uint ChainObjectId;
        public uint AnchorObjectId;
        public int X;
        public int Y;
        public int CurrentX;
        public int CurrentY;
        public bool Broken;
        public bool Removed;
        public uint WardenMonsterId;
        public List<MirageChainAnchor> Anchors = [];
    }

    internal sealed class MirageZarokhAnomaly
    {
        public int Index;
        public uint ObjectId;
        public int X;
        public int Y;
        public bool Awakened;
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
        public InstanceState? SourceInstance;
        public ushort ReturnAreaHash;
        public ulong ReturnInstanceNumber;
        public int ReturnX;
        public int ReturnY;
        public byte AreaLevel;
        public MirageWishDefinition? Wish;
        public MirageDjinnSigil ActiveSigil;
        public MirageDjinnSigil EffectiveSigil;
        public byte[]? RegionPacket;
        public uint ReturnPortalObjectId;
        public int ReturnPortalX;
        public int ReturnPortalY;
        public uint FountainObjectId;
        public int FountainX;
        public int FountainY;
        public bool FountainUsed;
        public bool EnhancedGoldFountain;
        public uint ZarokhObjectId;
        public int ZarokhX;
        public int ZarokhY;
        public bool ZarokhActivated;
        internal readonly Dictionary<uint, MirageChainNode> ChainsById = [];
        internal readonly Dictionary<uint, MirageChainAnchor> AnchorsById = [];
        internal readonly Dictionary<uint, MirageChainAnchor> AnchorsByWardenId = [];
        internal readonly List<MirageZarokhAnomaly> Anomalies = [];
        internal readonly Dictionary<uint, MirageZarokhAnomaly> AnomaliesById = [];
        internal readonly Dictionary<uint, MirageCacheNode> CachesById = [];
        public int TotalChains;
        public int BrokenChains;
        public bool CompletionRewarded;
        public bool BossKeyRolledOnBoss;
        public bool EnvironmentApplied;
        public bool ZarokhAudioPlayed;
        public long LastZarokhAudioTick;
        public uint RidanMonsterId;
        public bool RidanSpawned;
        public bool RidanEmpoweredByWish;
        public bool RidanSlain;
        public bool TerrorBossSpawned;
        public bool SeerSpawned;
        public bool SeerClaimed;
        public string SeerNpcPath = "";
        public int SeerX;
        public int SeerY;
        public int SeerOfferSeed;
        public List<Item>? SeerOfferedItems;
        internal readonly ConditionalWeakTable<Player, SourceEncounterState.NpcRef> SeerByPlayer = new();
        public bool ReflectingMistSpawned;
        public bool ReflectingMistSpent;
        public uint ReflectingMistObjectId;
        public int ReflectingMistX;
        public int ReflectingMistY;
        public readonly List<OasisPatch> OasisPatches = [];
        internal WeakReference<InstanceState>? Owner;
        internal int ExtraRewards;
        internal uint TerrorId;
        internal readonly HashSet<uint> TitanIds = [];
        internal bool TerrorReserved, RidanReserved, TitansReserved;
        public readonly HashSet<uint> AnomalyMonsterIds = [];
        public readonly HashSet<uint> RebornMonsterIds = [];
        public readonly HashSet<uint> VolatileMonsterIds = [];
        internal readonly ConditionalWeakTable<Player, StrongBox<bool>> ShockwavePlayedByPlayer = new();
    }

    public sealed record PendingMirageHandoff(
        string CharacterKey,
        ushort SourceAreaHash,
        ulong SourceInstanceNumber,
        int ReturnX,
        int ReturnY,
        byte AreaLevel,
        MirageWishDefinition Wish,
        long CreatedTick,
        InstanceState? SourceInstance = null,
        MirageDjinnSigil ActiveSigil = MirageDjinnSigil.None);

    readonly BalanceStudioState _state;
    readonly Action<string> _log;
    readonly ConditionalWeakTable<InstanceState, SourceEncounterState> _sourceEncounters = new();
    readonly ConditionalWeakTable<InstanceState, MirageRunState> _mirageRuns = new();
    readonly ConditionalWeakTable<Player, StrongBox<bool>> _faridunRulesAttached = new();
    readonly ConditionalWeakTable<Player, ClickDebounceState> _clickDebounce = new();
    readonly ConditionalWeakTable<SkillCatalog, GrantedSkill[]> _returnSkillsByCatalog = new();
    readonly ConditionalWeakTable<Player, ReturnCastState> _returnCastInFlight = new();
    readonly ConcurrentDictionary<string, PendingMirageHandoff> _pendingHandoffs = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<ulong, MirageRunState> _mirageRunsByInstanceNumber = new();
    readonly Lazy<IReadOnlyDictionary<int, int>> _lifeScalingByLevel = new(LoadLifeScalingPerLevel);
    readonly Lazy<HashSet<uint>> _wishCoinHashes;

    internal Func<Player, byte[], string?, Task>? PacketSink { get; set; }
    internal Func<Player, string, Task>? TellSink { get; set; }
    internal Func<long>? ClockMs { get; set; }
    internal Func<Player, ushort, ulong, Task<bool>>? InstanceGoneCheck { get; set; }

    uint _blackBaryaHash;
    IDisposable? _areaRulesetSub;
    IDisposable? _lakeAreaRulesetSub;
    IDisposable? _rulesetActionSub;
    IDisposable? _lakeRulesetActionSub;
    IDisposable? _playerStatSourcesSub;
    IDisposable? _seerBuySub;
    IDisposable? _seerCtrlBuySub;
    IDisposable? _seerDialogueClosingSub;
    IDisposable? _mistInventoryPickSub;
    IDisposable? _mistQuickPickSub;
    IDisposable? _mistCloseSub;
    IDisposable? _commandsBuildingSub;
    IDisposable? _mapDeviceOpenedSub;
    IDisposable? _areaPopulatedSub;
    IDisposable? _areaTickSub;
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
    IDisposable? _grantedSkillsSub;
    IDisposable? _skillBarBuildingSub;
    IDisposable? _portalBlockedSub;
    IDisposable? _travelRefusalSub;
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
        && _lakeAreaRulesetSub is not null
        && _rulesetActionSub is not null
        && _lakeRulesetActionSub is not null
        && _playerStatSourcesSub is not null
        && _commandsBuildingSub is not null
        && _skillCoinOwner is not null
        && _mapDeviceOpenedSub is not null
        && _areaTickSub is not null
        && _grantedSkillsSub is not null
        && _skillBarBuildingSub is not null
        && _portalBlockedSub is not null
        && _travelRefusalSub is not null
        && _disposed == 0;

    public void Register(string ownerId)
    {
        if (_disposed != 0) return;
        string id = string.IsNullOrWhiteSpace(ownerId) ? "balance-studio-mirage" : ownerId;
        _areaRulesetSub ??= GameEvents.AreaRuleset.Add(id, OnAreaRuleset);
        _lakeAreaRulesetSub ??= GameEvents.AreaRuleset.Add(id, OnLakeAreaRuleset);
        _rulesetActionSub ??= GameEvents.RulesetAction(ResolveFaridunRulesetRow()).Add(id, OnFaridunRulesetAction);
        _lakeRulesetActionSub ??= GameEvents.RulesetAction(ResolveLakeCraftingRulesetRow()).Add(id, OnLakeRulesetActionAsync);
        _playerStatSourcesSub ??= GameEvents.PlayerStatSources.Add(id, OnPlayerStatSources);
        _seerBuySub ??= GameEvents.Packet(InstanceNpcs.BuyId).Add(id, OnSeerBuyPacketAsync);
        _seerCtrlBuySub ??= GameEvents.Packet(InstanceNpcs.CtrlBuyId).Add(id, OnSeerCtrlBuyPacketAsync);
        _seerDialogueClosingSub ??= GameEvents.NpcDialogueClosing.Add(id, OnSeerDialogueClosingAsync);
        _mistInventoryPickSub ??= GameEvents.InventoryPick.Add(id, OnReflectingMistInventoryPickAsync);
        _mistQuickPickSub ??= GameEvents.Packet(0x00fe).Add(id, OnReflectingMistQuickPickAsync);
        _mistCloseSub ??= GameEvents.Packet(InstanceBench.CloseId).Add(id, OnReflectingMistClosePacketAsync);
        _commandsBuildingSub ??= GameEvents.CommandsBuilding.Add(id, OnCommandsBuilding);
        _mapDeviceOpenedSub ??= GameEvents.MapDeviceOpened.Add(id, OnMapDeviceOpened);
        _areaPopulatedSub ??= GameEvents.AreaPopulated.Add(id, OnAreaPopulated);
        _areaTickSub ??= GameEvents.AreaTick.Add(id, OnAreaTick);
        _playerEnteredSub ??= GameEvents.PlayerEntered.Add(id, OnPlayerEntered);
        _deliverySub ??= GameEvents.InventoryChanged.Add(id, OnDeliveryInventoryChanged);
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
        RegisterSkillCoins(id);
        _mirroredCurrencyUseSub ??= GameEvents.MirroredCurrencyUse.Add(id, OnMirroredCurrencyUse);
        _grantedSkillsSub ??= GameEvents.GrantedSkills.Add(id, OnGrantedSkills);
        _skillBarBuildingSub ??= GameEvents.SkillBarBuilding.Add(id, OnSkillBarBuilding);
        _portalBlockedSub ??= GameEvents.PortalBlocked.Add(id, OnPortalBlocked);
        _travelRefusalSub ??= GameEvents.TravelRefusal.Add(id, OnTravelRefusal);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _areaRulesetSub?.Dispose(); _areaRulesetSub = null;
        _lakeAreaRulesetSub?.Dispose(); _lakeAreaRulesetSub = null;
        _rulesetActionSub?.Dispose(); _rulesetActionSub = null;
        _lakeRulesetActionSub?.Dispose(); _lakeRulesetActionSub = null;
        _playerStatSourcesSub?.Dispose(); _playerStatSourcesSub = null;
        _seerBuySub?.Dispose(); _seerBuySub = null;
        _seerCtrlBuySub?.Dispose(); _seerCtrlBuySub = null;
        _seerDialogueClosingSub?.Dispose(); _seerDialogueClosingSub = null;
        _mistInventoryPickSub?.Dispose(); _mistInventoryPickSub = null;
        _mistQuickPickSub?.Dispose(); _mistQuickPickSub = null;
        _mistCloseSub?.Dispose(); _mistCloseSub = null;
        _commandsBuildingSub?.Dispose(); _commandsBuildingSub = null;
        _mapDeviceOpenedSub?.Dispose(); _mapDeviceOpenedSub = null;
        _areaPopulatedSub?.Dispose(); _areaPopulatedSub = null;
        _areaTickSub?.Dispose(); _areaTickSub = null;
        _playerEnteredSub?.Dispose(); _playerEnteredSub = null;
        _deliverySub?.Dispose(); _deliverySub = null;
        _pendingDelivery.Clear();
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
        DisposeSkillCoins();
        _mirroredCurrencyUseSub?.Dispose(); _mirroredCurrencyUseSub = null;
        _grantedSkillsSub?.Dispose(); _grantedSkillsSub = null;
        _skillBarBuildingSub?.Dispose(); _skillBarBuildingSub = null;
        _portalBlockedSub?.Dispose(); _portalBlockedSub = null;
        _travelRefusalSub?.Dispose(); _travelRefusalSub = null;
        _pendingHandoffs.Clear();
        _mirageRunsByInstanceNumber.Clear();
        _mirageRuns.Clear();
        _sourceEncounters.Clear();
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
        TryBindSavedRun(instance, out run);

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
            if (TryBindSavedRun(inst, out _)) return true;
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

    public static List<MirageWishDefinition> RollWishes(int count, Random rng) =>
        RollWishes(MirageRestoredConfig.Default with { WishChoicesCount = count }, areaLevel: 100, MirageDjinnSigil.None, rng);

    public static Dictionary<uint, int> BuildMirageExtraStats(
        MirageRestoredConfig cfg,
        MirageWishDefinition wish,
        IReadOnlyDictionary<uint, int>? existingSourceStats,
        MirageDjinnSigil activeSigil = MirageDjinnSigil.None,
        Random? rng = null)
    {
        var extra = new Dictionary<uint, int>();

        void SetDeltaToAtLeast(uint statId, int target)
        {
            int already = existingSourceStats?.GetValueOrDefault(statId) ?? 0;
            int inExtra = extra.GetValueOrDefault(statId);
            int missing = target - (already + inExtra);
            if (missing > 0)
                extra[statId] = inExtra + missing;
        }

        // Canonical Mirage copy invariants (strictly via SetDeltaToAtLeast, zero double-counting)
        SetDeltaToAtLeast(Stat.MapIsDjinnRecreatedArea, 1);
        SetDeltaToAtLeast(Stat.MapMinimapRevealed, 1);
        SetDeltaToAtLeast(Stat.MapCannotContainAbyssDepths, 1);
        SetDeltaToAtLeast(Stat.MapAreaPortalVariation, MirageExitPortalVariation);

        if (cfg.EnableFaridunDaemon)
            SetDeltaToAtLeast(Stat.MapEnableFaridunDaemon, 1);

        if (cfg.ApplyFaridunLeagueVariants)
        {
            int essenceChancePct = Math.Clamp(
                (int)Math.Round(CanonicalFaridunEssenceChancePct * cfg.RewardMultiplier),
                1,
                100);
            SetDeltaToAtLeast(Stat.MapEssencePctChanceToHaveAdditionalFaridunEssence, essenceChancePct);

            for (int i = 0; i < MirageLeagueVariantStats.Length; i++)
            {
                var (statId, target) = MirageLeagueVariantStats[i];
                SetDeltaToAtLeast(statId, target);
            }
        }

        double sigilEffectMult = wish.ScalesWithEffect
            ? ComputeSigilEffectMultiplier(cfg, activeSigil, wish)
            : 1.0;

        foreach (var (statId, rawDelta) in wish.ExtraStats)
        {
            if (rawDelta == 0) continue;
            if (!cfg.EnableSpecialEncounters
                && (statId == Stat.FaridunSpawnNamelessSeerOnBreakingChain || statId == Stat.FaridunSpawnReflectingMistOnBreakingChain))
                continue;

            int delta = wish.ScalesWithEffect && sigilEffectMult > 1.0
                ? Math.Max(1, (int)Math.Round(rawDelta * sigilEffectMult))
                : rawDelta;

            if (statId is Stat.MapShrinesPctChanceToBeFaridun
                or Stat.MapFaridunTormentedSpiritPctChanceToBeDeserter
                or Stat.MapAreaContainsUniqueStrongbox
                or Stat.MapContainsFaridunMiniboss
                or Stat.MapFaridunProliferationBuff
                or Stat.MapBossSpawnStandalonePinnacle
                or Stat.MapMirageContainsAdditionalAtlasBosses
                or Stat.MapContainsGoldFountain
                or Stat.MapMonstersAreChilled
                or Stat.MapMonstersAreHindered
                or Stat.FaridunSpawnNamelessSeerOnBreakingChain
                or Stat.FaridunSpawnReflectingMistOnBreakingChain
                or Stat.MapPlayerHasEchoingShrine
                or Stat.MapPlayerHasDivineShrine
                or Stat.MapActiveSkillToQualityActiveSkill
                or Stat.MapSupportToQualitySupport
                or Stat.MapPlayerHasAdrenaline
                or Stat.MapPlayerHasOnslaught
                or Stat.MapPlayerConsumeNearbySouls
                or Stat.MapWisdomScrollsDropAsCurrencyInstead
                or Stat.MapPortalScrollsDropAsCurrencyInstead
                or Stat.MapJewelleryDropAsJewelsInstead)
            {
                SetDeltaToAtLeast(statId, delta);
            }
            else
            {
                extra[statId] = extra.GetValueOrDefault(statId) + delta;
            }
        }

        if (wish.ExtraStats.TryGetValue(Stat.MapNumAdditionalRandomScarabEffects, out int scarabCount) && scarabCount > 0)
            MergeRandomScarabModifiers(extra, scarabCount, rng ?? Random.Shared);

        return extra;
    }

    /// <summary>
    /// Builds the native <c>S-&gt;C 0x02c9</c> ruleset 168 (<c>FaridunRules</c>) <c>op 0</c> region packet
    /// (<c>u8 0x00, i32 LE entryX, i32 LE entryY, u16 LE lz4Len, lz4(bitset)</c>) over the half-tile grid
    /// <c>W = 2 * (GridW / 23) + 1</c>, <c>H = 2 * (GridH / 23) + 1</c> so <c>ClientFaridun</c> arms the Mirage
    /// boundary/HUD state and renders the <c>op 2</c> (<c>MIRAGE COMPLETE</c>) banner when the Astral Chain breaks.
    /// </summary>
    public static byte[]? BuildMirageRegionPacket(AreaLayout layout, (int X, int Y) entryCell)
    {
        if (layout.GridW <= 0 || layout.GridH <= 0 || layout.GridW % 23 != 0 || layout.GridH % 23 != 0)
            return null;

        int w = 2 * (layout.GridW / 23) + 1;
        int h = 2 * (layout.GridH / 23) + 1;
        int totalBits = w * h;
        byte[] bits = new byte[(totalBits + 7) / 8];

        var walkable = layout.Walkable;
        if (walkable is null)
        {
            for (int idx = 0; idx < totalBits; idx++)
                bits[idx >> 3] |= (byte)(1 << (idx & 7));
        }
        else
        {
            for (int j = 0; j < h; j++)
            {
                int cy = j * 23 / 2;
                int rowOffset = j * w;
                for (int i = 0; i < w; i++)
                {
                    int cx = i * 23 / 2;
                    bool open = false;
                    for (int oy = -4; oy <= 4 && !open; oy += 4)
                    {
                        int y = cy + oy;
                        if ((uint)y >= (uint)layout.GridH) continue;
                        for (int ox = -4; ox <= 4; ox += 4)
                        {
                            int x = cx + ox;
                            if ((uint)x < (uint)layout.GridW && walkable(x, y))
                            {
                                open = true;
                                break;
                            }
                        }
                    }
                    if (open)
                    {
                        int idx = rowOffset + i;
                        bits[idx >> 3] |= (byte)(1 << (idx & 7));
                    }
                }
            }
        }

        // Always mark the entry vertex as included so ClientFaridun treats the player as inside the Mirage region.
        int ei = Math.Clamp((int)Math.Round(entryCell.X * 2.0 / 23.0), 0, w - 1);
        int ej = Math.Clamp((int)Math.Round(entryCell.Y * 2.0 / 23.0), 0, h - 1);
        int entryBit = ej * w + ei;
        bits[entryBit >> 3] |= (byte)(1 << (entryBit & 7));

        byte[] compressed = InstanceShop.CompressLz4RawBlock(bits);
        if (compressed.Length > ushort.MaxValue)
            return null;

        byte[] payload = new byte[11 + compressed.Length];
        payload[0] = FaridunRulesSubIdRegion;
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(1), entryCell.X);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(5), entryCell.Y);
        BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(9), (ushort)compressed.Length);
        compressed.CopyTo(payload, 11);
        return InstanceRulesets.Data(ResolveFaridunRulesetRow(), payload);
    }

    public static byte[] BuildMirageCompletePacket() =>
        InstanceRulesets.Data(ResolveFaridunRulesetRow(), [FaridunRulesSubIdComplete]);

    /// <summary>
    /// Serializes a native <c>Metadata/Effects/ServerBeamEffect</c> connecting an anchor to the central
    /// <c>FaridunAstralChain</c>'s <c>phys_tri_astralChain_large_01_jntBnd</c> bone (Beam component 0x1416710c0:
    /// flags 0x97, 0x1C, 0x00, world scale 250/23 units per cell).
    /// </summary>
    public static byte[] BuildAstralChainBeamBlob(
        int startX,
        int startY,
        uint startObjectId,
        int endX,
        int endY,
        uint endObjectId,
        ushort beamRow,
        string endBone = AstralChainBeamBone)
    {
        byte[] boneBytes = Encoding.ASCII.GetBytes(endBone);
        var w = new BlobWriter();
        w.U8(0).U8(0); // object flags, base data entries
        w.I32(startX).I32(startY).F32(0f).U16(0).U8(0).U8(0); // Positioned (19 bytes before Animated/Beam)
        w.U8(0); // Animated: use Beam row art
        w.U16((ushort)(beamRow + 1))
            .U8(0x97).U8(0x1C).U8(0x00) // Start object + End object with EndBone (B4 = 0x10)
            .F32(startX * BeamWorldUnitsPerCell).F32(startY * BeamWorldUnitsPerCell).U32(startObjectId).U32(0)
            .F32(endX * BeamWorldUnitsPerCell).F32(endY * BeamWorldUnitsPerCell).U32(endObjectId)
            .U32((uint)boneBytes.Length).Bytes(boneBytes);
        w.U8(0); // tasks
        return w.ToArray();
    }

    public static byte[] BuildMirageExitListPacket(uint portalObjectId, ushort destAreaHash, string ownerName)
    {
        ushort variation = IsClientRegisteredPortalVariation(MirageExitPortalVariation)
            ? MirageExitPortalVariation
            : (ushort)0;
        return InstanceMapDevice.Portals(
            0,
            [new InstanceMapDevice.Portal(portalObjectId, destAreaHash, ownerName ?? "", 0, variation)]);
    }

    public static PendingTransfer BuildMirageEnterTransfer(
        ushort sourceAreaHash,
        InstanceState sourceInstance,
        uint sourceSeed,
        MirageRestoredConfig cfg,
        MirageWishDefinition wish,
        Action<ControlResponse>? onDone = null,
        MirageDjinnSigil activeSigil = MirageDjinnSigil.None,
        Random? rng = null)
    {
        var extra = BuildMirageExtraStats(cfg, wish, sourceInstance.KeptAreaStats, activeSigil, rng);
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
    /// on eligible source maps (for <c>FaridunChoicesWindow</c>) AND inside recreated Mirage copies (for <c>op 2 MIRAGE COMPLETE</c>).
    /// </summary>
    internal (byte Row, byte? PreloadGroup)? OnAreaRuleset(Player player)
    {
        if (_disposed != 0) return null;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return null;

        if (IsRecreatedMirage(player))
        {
            _faridunRulesAttached.AddOrUpdate(player, new StrongBox<bool>(true));
            return (ResolveFaridunRulesetRow(), null);
        }

        string areaId = player.Layout.Id ?? "";
        bool isMap = ServerLevels.IsMapArea(areaId) || (Game.MapDevices?.IsMapArea(player.Layout.Hash) ?? false);
        bool isCampaign = Game.IsCampaignCombatArea(areaId);
        if (EvaluateSourceSkipReason(areaId, isMap, isCampaign, areaLevel: 100, minAreaLevel: 1) is not null)
            return null;

        _faridunRulesAttached.AddOrUpdate(player, new StrongBox<bool>(true));
        return (ResolveFaridunRulesetRow(), null);
    }

    /// <summary>
    /// Strict O(1) zero-allocation exit when disabled or outside recreated Mirage.
    /// Grants native <c>MiragePortalReturn</c> (skill id 36692) inside recreated Mirage copies.
    /// </summary>
    internal IReadOnlyList<GrantedSkill> OnGrantedSkills(Player player)
    {
        if (_disposed != 0) return [];
        if (!_state.Current.EffectiveMirageRestored.Enabled) return [];
        if (!IsRecreatedMirage(player)) return [];
        if (!IsClientRegisteredGrantedEffect(MirageReturnEffectId)) return [];

        SkillCatalog? skills;
        try { skills = Game.SkillsFor(player); }
        catch { return []; }
        if (skills is null) return [];

        return _returnSkillsByCatalog.GetValue(skills, static catalog =>
            catalog.Find(MirageReturnSkillId, MirageReturnEffectId, 1) is { } granted
                ? [granted]
                : []);
    }

    /// <summary>
    /// Strict O(1) zero-allocation exit when disabled or outside recreated Mirage.
    /// Places native <c>MiragePortalReturn</c> (36692) into the first empty keyboard skill-bar slot (indices 3..12).
    /// </summary>
    internal void OnSkillBarBuilding(Player player, ushort[] ids)
    {
        if (_disposed != 0 || ids is null || ids.Length <= 3) return;
        if (!_state.Current.EffectiveMirageRestored.Enabled) return;
        if (!IsRecreatedMirage(player)) return;
        if (!IsClientRegisteredGrantedEffect(MirageReturnEffectId)) return;
        if (Array.IndexOf(ids, MirageReturnSkillId) >= 0) return;

        for (int i = 3; i < ids.Length; i++)
        {
            if (ids[i] == 0)
            {
                ids[i] = MirageReturnSkillId;
                return;
            }
        }
    }

    /// <summary>
    /// Strict O(1) zero-allocation exit when disabled. Blocks town portal scrolls / Portal skill inside recreated Mirage.
    /// </summary>
    internal bool OnPortalBlocked(Player player)
    {
        if (_disposed != 0) return false;
        if (!_state.Current.EffectiveMirageRestored.Enabled) return false;
        return IsRecreatedMirage(player);
    }

    /// <summary>
    /// Strict O(1) zero-allocation exit when disabled. Prevents leaving a recreated Mirage copy via unrelated area
    /// transitions while allowing return to the source map copy, towns/hideouts, and checkpoint exits.
    /// </summary>
    internal string? OnTravelRefusal(Player player, PendingTransfer transfer)
    {
        if (_disposed != 0) return null;
        if (!_state.Current.EffectiveMirageRestored.Enabled) return null;
        if (player.Instance is null || player.PlayerLife == 0 || !IsRecreatedMirage(player)) return null;
        if (transfer.Area == 0) return null;
        if (transfer.Area == player.Layout.Hash) return null;
        if (IsTownOrHideoutArea(transfer.Area)) return null;
        if (Game.MapCheckpointExit(player) is { Area: var exitArea } && exitArea == transfer.Area) return null;
        return InGameText.L(
            "Из Миража нельзя перейти в другую зону — вернитесь на карту через выходной портал.",
            "The Mirage holds no way into another area.");
    }

    /// <summary>
    /// Strict O(1) zero-allocation exit when disabled or outside recreated Mirage.
    /// Inside recreated Mirage, returns a throttled proximity watcher (0.25s) that wakes nearby Zarokh anomalies (~25 cells).
    /// </summary>
    internal Func<Player, double, Task>? OnAreaTick(Player player)
    {
        if (_disposed != 0) return null;
        if (!_state.Current.EffectiveMirageRestored.Enabled) return null;
        if (!IsRecreatedMirage(player)) return null;

        double elapsed = 0.0;
        double buffElapsed = WishBuffRefreshIntervalSeconds;
        return (tickPlayer, dt) =>
        {
            if (_disposed != 0 || tickPlayer.Closed || tickPlayer.LeavingArea || tickPlayer.PlayerLife == 0)
                return Task.CompletedTask;
            if (!_state.Current.EffectiveMirageRestored.Enabled)
                return Task.CompletedTask;
            elapsed += dt;
            buffElapsed += dt;

            if (buffElapsed >= WishBuffRefreshIntervalSeconds)
            {
                buffElapsed = 0.0;
                if (tickPlayer.Instance is { } bInst && TryBindSavedRun(bInst, out var bRun))
                    RefreshMirageWishBuffs(tickPlayer, bRun);
            }

            if (elapsed < ZarokhWatchIntervalSeconds)
                return Task.CompletedTask;
            elapsed = 0.0;
            return CheckProximityZarokhAnomaliesAsync(tickPlayer);
        };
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
        _returnCastInFlight.Remove(player);
        if (string.Equals(why, "disconnected", StringComparison.OrdinalIgnoreCase))
        {
            _clickDebounce.Remove(player);
        }
        else if (_clickDebounce.TryGetValue(player, out var debounce))
        {
            lock (debounce)
            {
                debounce.LastObjectId = 0;
                debounce.HasObjectTick = false;
                debounce.HasReminderTick = false;
            }
        }
        if (player.Instance is { } inst)
        {
            if (_sourceEncounters.TryGetValue(inst, out var st))
            {
                lock (st.Gate)
                    st.VarashtaByPlayer.Remove(player);
            }
            if (TryBindSavedRun(inst, out var run))
            {
                lock (run.Gate)
                    run.SeerByPlayer.Remove(player);
            }
        }
        lock (player.Npcs) _activeSeerOffers.Remove(player);
        return CloseReflectingMistUiAsync(player, leaving: true);
    }

    internal Task OnPlayerDied(Player player, uint killerId)
    {
        if (_disposed != 0) return Task.CompletedTask;
        // Clear pending handoff if player died before transfer completed; keep active Mirage return portal intact.
        string charKey = CharacterKeyOf(player);
        if (!string.IsNullOrEmpty(charKey))
            _pendingHandoffs.TryRemove(charKey, out _);
        lock (player.Npcs) _activeSeerOffers.Remove(player);
        return CloseReflectingMistUiAsync(player, leaving: false);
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
                SourceInstance = handoff.SourceInstance ?? transfer.CopyOf.Source,
                ReturnAreaHash = handoff.SourceAreaHash,
                ReturnInstanceNumber = handoff.SourceInstanceNumber,
                ReturnX = handoff.ReturnX,
                ReturnY = handoff.ReturnY,
                AreaLevel = handoff.AreaLevel,
                Wish = handoff.Wish,
                ActiveSigil = handoff.ActiveSigil,
                EffectiveSigil = ResolveEffectiveSigil(handoff.Wish, handoff.ActiveSigil),
            };
            _mirageRunsByInstanceNumber[response.Instance] = run;

            if (transfer.CopyOf.Source is { } sourceInst)
            {
                sourceInst.ContentState[ContentKeySourceMirageInstance] = response.Instance.ToString(CultureInfo.InvariantCulture);
                if (_sourceEncounters.TryGetValue(sourceInst, out var srcSt))
                {
                    TaskCompletionSource<ulong>? waiting;
                    lock (srcSt.Gate)
                    {
                        if (srcSt.MirageInstanceNumber == 0)
                            srcSt.MirageInstanceNumber = response.Instance;
                        waiting = srcSt.MirageEntryInFlight;
                        srcSt.MirageEntryInFlight = null;
                    }
                    waiting?.TrySetResult(response.Instance);
                }
            }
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
        if (player.Instance is not { } instance) return FalseTask;

        // Branch 1: Nameless Seer inside recreated Mirage (Wish for Providence)
        if (cfg.EnableSpecialEncounters
            && IsNamelessSeerNpcId(option.Npc)
            && TryBindSavedRun(instance, out var run))
        {
            return HandleNamelessSeerOptionAsync(option, run);
        }

        // Branch 2: Varashta fallback dialogue option on source Atlas map
        if (!_sourceEncounters.TryGetValue(instance, out var st))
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

        // Native Return to Mirage Portal hotkey (skill id 36692) inside recreated Mirage copy
        if (use.SkillId == MirageReturnSkillId
            && (use.TargetId == player.Id || use.TargetId == 0)
            && IsRecreatedMirage(player))
        {
            return HandleMiragePortalReturnSkillAsync(player, use, requestedAt);
        }

        if (use.TargetId == 0) return FalseTask;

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

        if (TryBindSavedRun(instance, out var run))
        {
            uint retId, fountainId, mistId;
            MirageChainNode? chain;
            MirageChainAnchor? anchor;
            MirageCacheNode? cache;
            MirageZarokhAnomaly? anomaly;
            lock (run.Gate)
            {
                retId = run.ReturnPortalObjectId;
                fountainId = run.FountainObjectId;
                mistId = run.ReflectingMistObjectId;
                run.ChainsById.TryGetValue(use.TargetId, out chain);
                run.AnchorsById.TryGetValue(use.TargetId, out anchor);
                run.CachesById.TryGetValue(use.TargetId, out cache);
                run.AnomaliesById.TryGetValue(use.TargetId, out anomaly);
            }
            if (use.TargetId == retId)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleReturnPortalUseAsync(player, run, requestedAt);
            }
            if (mistId != 0 && use.TargetId == mistId && cfg.EnableSpecialEncounters)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleReflectingMistUseAsync(player, run, requestedAt);
            }
            if (anchor is not null)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleAstralChainAnchorUseAsync(player, run, anchor, cfg, requestedAt);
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
            if (anomaly is not null)
            {
                if (IsRepeatedObjectClick(player, use.TargetId, use.InitialPress)) return TrueTask;
                return HandleZarokhSpawnerUseAsync(player, run, anomaly, use, requestedAt);
            }
        }

        return FalseTask;
    }

    internal IReadOnlyDictionary<uint, int>? OnMonsterSpawnStats(Player player, string variety, MonsterRarity rarity)
    {
        if (_disposed != 0) return null;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return null;
        if (!IsRecreatedMirage(player)) return null;

        Dictionary<uint, int>? stats = null;

        // Wish for Hindrance: monsters in Mirage are permanently Chilled & Hindered
        var mods = Game.MapModsOf(player);
        if (mods is not null)
        {
            if (mods.Get(Stat.MapMonstersAreChilled) > 0)
            {
                stats ??= new Dictionary<uint, int>(6);
                stats[Stat.ActionSpeedMinusPct] = stats.GetValueOrDefault(Stat.ActionSpeedMinusPct) + 15;
            }
            if (mods.Get(Stat.MapMonstersAreHindered) > 0)
            {
                stats ??= new Dictionary<uint, int>(6);
                stats[Stat.BaseMovementVelocityPlusPct] = stats.GetValueOrDefault(Stat.BaseMovementVelocityPlusPct) - 30;
            }
        }

        if (string.Equals(variety, WildBossId, StringComparison.OrdinalIgnoreCase))
        {
            bool empowered = false;
            if (player.Instance is { } inst && TryBindSavedRun(inst, out var run))
            {
                lock (run.Gate)
                    empowered = run.RidanEmpoweredByWish || run.Wish?.ExtraStats.ContainsKey(Stat.MapContainsFaridunMiniboss) == true;
            }
            var ridanStats = BuildRidanMinibossSpawnStats(ResolveAreaLevel(player), _lifeScalingByLevel.Value, empowered);
            if (stats is null) return ridanStats;
            foreach (var (k, v) in ridanStats) stats[k] = stats.GetValueOrDefault(k) + v;
            return stats;
        }

        if (variety.StartsWith("Metadata/Monsters/FaridunLeague/", StringComparison.Ordinal))
        {
            int lvl = Math.Clamp(ResolveAreaLevel(player), 1, 100);
            if (_lifeScalingByLevel.Value.TryGetValue(lvl, out int moreLife) && moreLife > 0)
            {
                stats ??= new Dictionary<uint, int>(2);
                stats[MonsterModCatalog.EncounterLifeStat] = moreLife;
            }
        }

        return stats;
    }

    internal Task OnMonsterKilled(MonsterKill kill)
    {
        if (_disposed != 0) return Task.CompletedTask;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return Task.CompletedTask;
        if (kill.Player.Instance is not { } instance || kill.Monster.ObjectId == 0)
            return Task.CompletedTask;

        // Branch 1: Source Atlas map — killing Rotheld Wardens around Free the Djinn updates warlock & releases Varashta
        if (_sourceEncounters.TryGetValue(instance, out var src))
        {
            bool matchedGuard = false;
            int remainingGuards = 0;
            lock (src.Gate)
            {
                if (src.Spawned && !src.InitiatorActivated)
                {
                    if (src.GuardWardenIds.Remove(kill.Monster.ObjectId))
                    {
                        matchedGuard = true;
                        src.LiveGuardCount = Math.Max(0, src.GuardWardenIds.Count);
                        remainingGuards = src.LiveGuardCount;
                    }
                    else if (src.LiveGuardCount > 0
                        && string.Equals(kill.Monster.VarietyId, InitiatorWardenId, StringComparison.Ordinal))
                    {
                        matchedGuard = true;
                        src.LiveGuardCount = Math.Max(0, src.LiveGuardCount - 1);
                        remainingGuards = src.LiveGuardCount;
                    }
                }
            }
            if (matchedGuard)
                return HandleSourceGuardKilledAsync(kill.Player, instance, src, remainingGuards);
        }

        // Branch 2: Recreated Mirage copy — Astral Warden anchor break, Ridan miniboss kill, and Wish on-death triggers
        if (TryBindSavedRun(instance, out var run))
        {
            MirageChainAnchor? matchedAnchor = null;
            bool ridanSlainNow = false;
            bool hasWishKillTriggers = false;
            lock (run.Gate)
            {
                if (run.AnchorsByWardenId.TryGetValue(kill.Monster.ObjectId, out var a) && !a.Broken)
                    matchedAnchor = a;
                if ((run.RidanMonsterId == kill.Monster.ObjectId
                    || string.Equals(kill.Monster.VarietyId, WildBossId, StringComparison.OrdinalIgnoreCase))
                    && !run.RidanSlain)
                {
                    run.RidanSlain = true;
                    SaveRun(run);
                    ridanSlainNow = true;
                }
                if (run.Wish is { } w
                    && (w.ExtraStats.ContainsKey(Stat.MapMonsterChancePctToReviveOnDeath)
                        || w.ExtraStats.ContainsKey(Stat.MapMonsterGoldenVolatileOnDeathChancePct)))
                {
                    hasWishKillTriggers = true;
                }
            }
            if (matchedAnchor is not null || ridanSlainNow || hasWishKillTriggers)
                return HandleMirageMonsterKilledAsync(kill.Player, run, kill, matchedAnchor, ridanSlainNow, hasWishKillTriggers, cfg);
        }

        return Task.CompletedTask;
    }

    async Task HandleMirageMonsterKilledAsync(
        Player player,
        MirageRunState run,
        MonsterKill kill,
        MirageChainAnchor? matchedAnchor,
        bool ridanSlainNow,
        bool hasWishKillTriggers,
        MirageRestoredConfig cfg)
    {
        if (matchedAnchor is not null)
            await BreakChainAnchorAsync(player, run, matchedAnchor, cfg);
        if (ridanSlainNow)
        {
            await TellAsync(player, InGameText.L(
                "Минибосс Ридан, Командир Афарудов, повержен!",
                "Miniboss Ridan, Afarud Commander, has been defeated!"));
        }
        if (hasWishKillTriggers)
            await HandleWishOnMonsterKilledAsync(player, run, kill, cfg);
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
        RollCacheBonus(items, cfg, ilvl, rng, drops, 1);
    }

    bool ClaimsCoin(CurrencyUseContext ctx, BalanceSnapshot snapshot, out bool repeatable)
    {
        repeatable = false;
        if (_disposed != 0 || ctx.Result != null || ctx.Refusal != null) return false;
        var cfg = snapshot.EffectiveMirageRestored;
        bool wishes = cfg.Enabled && cfg.EnableWishCoins;
        bool coins = CurrencyConfig.SkillCoinsEnabled(snapshot);
        if (!wishes && !coins) return false;
        if (!_wishCoinHashes.Value.Contains(ctx.Currency.TypeHash)) return false;
        if (SkillCoinColour(Program.Items.ByHash(ctx.Currency.TypeHash)?.Id) == 0) return wishes;
        if (Program.ServerMods.IsLoaded("qolcheats")) return false;
        repeatable = coins;
        return wishes || repeatable;
    }

    internal Task OnCurrencyUse(CurrencyUseContext ctx)
    {
        var snapshot = _state.Current;
        if (!ClaimsCoin(ctx, snapshot, out bool repeatable)) return Task.CompletedTask;
        return HandleWishCoinUseAsync(ctx, snapshot, repeatable);
    }

    internal Task OnMirroredCurrencyUse(CurrencyUseContext ctx)
    {
        if (!ClaimsCoin(ctx, _state.Current, out _)) return Task.CompletedTask;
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
            await PopulateMirageCopyAsync(area, instance, cfg);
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
        await PlaceSourceEncounterAtAsync(player, instance, st, cfg, cx, cy, (byte)Math.Clamp(areaLevel, 1, 100), rng, announce: false, reach: reach);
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
        var activeSigil = RollActiveSigil(rng);
        var wishes = RollWishes(cfg, areaLevel, activeSigil, rng);
        var varashtaPos = FindSpacedMainMapCell(
            player.Layout, cx, cy,
            EncounterEntityMinSpacing, EncounterEntityMaxSpacing,
            [(cx, cy)], EncounterEntityMinSpacing, reach, rng.Next(360), minClearanceRadius: 4);
        var portalPos = FindSpacedMainMapCell(
            player.Layout, varashtaPos.X, varashtaPos.Y,
            EncounterEntityMinSpacing, EncounterEntityMaxSpacing,
            [(cx, cy), varashtaPos], EncounterEntityMinSpacing, reach, rng.Next(360), minClearanceRadius: 4);

        uint initId = player.TakeObjectId();

        // Spawn Rotheld Warden guards in a clean ring around initiator (never overlapping initiator or varashtaPos)
        var avoidRing = new List<(int X, int Y)>(2) { (cx, cy), varashtaPos };
        var wardenIds = new List<uint>(SourceGuardWardenCount);
        int baseAngle = rng.Next(360);
        for (int i = 0; i < SourceGuardWardenCount; i++)
        {
            int angle = (baseAngle + i * (360 / SourceGuardWardenCount) + rng.Next(-20, 21) + 360) % 360;
            var guardPos = FindSpacedMainMapCell(player.Layout, cx, cy, minDist: 10, maxDist: 18, avoidRing, minAvoidDist: 8, reach, angle);
            uint wid = await TrySpawnSingleMonsterAsync(player, InitiatorWardenId, areaLevel, MonsterRarity.Rare, guardPos.X, guardPos.Y, reach);
            if (wid != 0) wardenIds.Add(wid);
        }

        // Spawn Afarud supporting guards in the outer ring
        await SpawnGuardPackAsync(player, cx, cy, areaLevel, null, packSize: 3, rng, reach, minRadius: 12, maxRadius: 20, avoidPoint: varashtaPos);

        int initialWarlockState = Math.Clamp(wardenIds.Count, 0, 3);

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
            st.ActiveSigil = activeSigil;
            st.SelectedWish = null;
            st.InitiatorActivated = false;
            st.VarashtaSpawned = false;
            st.PortalSpawned = false;
            st.PortalOpen = false;
            st.MirageCompleted = false;
            st.ChainBrokenTold = false;
            st.MirageInstanceNumber = 0;
            st.MirageEntryInFlight = null;
            st.GuardWardenIds.Clear();
            for (int i = 0; i < wardenIds.Count; i++) st.GuardWardenIds.Add(wardenIds[i]);
            st.LiveGuardCount = wardenIds.Count;
            st.VarashtaByPlayer.Clear();
        }

        // Persist encounter summary in InstanceState.ContentState so re-entry & party join survive cleanly
        instance.ContentState[ContentKeySource] = $"{cx},{cy}|{varashtaPos.X},{varashtaPos.Y}|{portalPos.X},{portalPos.Y}";
        instance.ContentState[ContentKeySourceGuards] = wardenIds.Count.ToString(CultureInfo.InvariantCulture);
        instance.ContentState[ContentKeySourceFreed] = "0";
        instance.ContentState[ContentKeySourceSigil] = ((byte)activeSigil).ToString(CultureInfo.InvariantCulture);
        instance.ContentState.TryRemove(ContentKeySourceComplete, out _);
        instance.ContentState.TryRemove(ContentKeySourceTold, out _);

        int dist = (int)Math.Round(double.Hypot(cx - player.Layout.SpawnX, cy - player.Layout.SpawnY));
        _log($"[mirage] {player.Layout.Id} (lv{areaLevel}): spawned at ({cx},{cy}) [wardens={wardenIds.Count}, varashta=({varashtaPos.X},{varashtaPos.Y}), portal=({portalPos.X},{portalPos.Y}), dist={dist}, wishes={wishes.Count}{(announce ? ", manual" : "")}]");

        // Phase A: spawn Free the Djinn (FaridunInitiatorTEMP) with activated=0, warlock=<liveGuardCount>.
        // Killing the guards updates warlock -> 4 and automatically summons Varashta; clicking works as safe fallback if guards are gone.
        await SpawnMirageWorldObjectAsync(
            player, initId, InitiatorObjectId, cx, cy,
            new StateMachineData([0, 0, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"])
                .Set("activated", 0)
                .Set("warlock", initialWarlockState)
                .Set("chain1", 1).Set("chain2", 1).Set("chain3", 1),
            interactionFlags: 1, "Mirage initiator");

        if (announce)
        {
            await TellAsync(player, InGameText.L(
                "Энкаунтер Миража создан рядом с вами. Победите стражей (Rotheld Warden) вокруг Джинна, чтобы освободить Варашту.",
                "Mirage encounter spawned nearby. Defeat the Rotheld Wardens around the Djinn to free Varashta."));
        }
    }

    async Task HandleSourceGuardKilledAsync(Player player, InstanceState instance, SourceEncounterState st, int remainingGuards)
    {
        if (player.Closed || player.LeavingArea) return;
        instance.ContentState[ContentKeySourceGuards] = Math.Max(0, remainingGuards).ToString(CultureInfo.InvariantCulture);

        uint initId;
        bool alreadyActivated;
        lock (st.Gate)
        {
            initId = st.InitiatorObjectId;
            alreadyActivated = st.InitiatorActivated;
        }
        if (alreadyActivated) return;

        if (remainingGuards > 0)
        {
            if (initId != 0)
            {
                await UpdateMirageObjectStateAsync(
                    player, initId, InitiatorObjectId,
                    new StateMachineData([0, 0, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"])
                        .Set("activated", 0)
                        .Set("warlock", Math.Clamp(remainingGuards, 1, 3))
                        .Set("chain1", 1).Set("chain2", 1).Set("chain3", 1),
                    $"Mirage Initiator warlock={remainingGuards}");
            }
            return;
        }

        await FreeDjinnAndSummonVarashtaAsync(player, instance, st, viaManualFallback: false);
    }

    async Task FreeDjinnAndSummonVarashtaAsync(Player player, InstanceState instance, SourceEncounterState st, bool viaManualFallback)
    {
        uint initId;
        int ix, iy, vx, vy;
        string areaId;
        lock (st.Gate)
        {
            if (st.InitiatorActivated) return;
            st.InitiatorActivated = true;
            st.LiveGuardCount = 0;
            st.GuardWardenIds.Clear();
            initId = st.InitiatorObjectId;
            ix = st.InitiatorX;
            iy = st.InitiatorY;
            vx = st.VarashtaX;
            vy = st.VarashtaY;
            areaId = st.AreaId;
        }

        instance.ContentState[ContentKeySourceGuards] = "0";
        instance.ContentState[ContentKeySourceFreed] = "1";

        // Spawn Varashta first at clean spaced cell (sets globals.varashtaNPC on client), with emerge animation & intro audio.
        await EnsureVarashtaSpawnedForInstanceAsync(player, st, playEmergeSequence: true);

        // Transition initiator to warlock=4 with activated=0 (guards cleared, waiting for Wish; activated=1 on Wish select,
        // and activated=3 ONLY after the Astral Chain inside Mirage is actually broken).
        if (initId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, initId, InitiatorObjectId,
                new StateMachineData([0, 0, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"])
                    .Set("activated", 0).Set("warlock", 4).Set("chain1", 0).Set("chain2", 0).Set("chain3", 0),
                "Mirage Initiator guards cleared (activated=0, warlock=4)");
        }

        _log($"[mirage] {(string.IsNullOrEmpty(areaId) ? player.Layout.Id : areaId)}: Djinn freed ({(viaManualFallback ? "manual fallback" : "guards slain")}) at ({ix},{iy}), Varashta emerged at ({vx},{vy})");

        await TellAsync(player, InGameText.L(
            "Джинн освобождён! Поговорите с Вараштой рядом, чтобы выбрать желание.",
            "The Djinn is freed! Speak with Varashta nearby to choose a Wish."));
    }

    async Task EnsureVarashtaSpawnedForPlayerAsync(Player player, SourceEncounterState st, bool playEmergeSequence = false)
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
        int initialEmerge = playEmergeSequence ? 0 : (portalOpen ? 3 : 2);
        var spawnNpc = baseNpc with { StateMachine = new StateMachineData([initialEmerge], 0, ["emerge"]) };
        uint npcId = await Game.SpawnNpc(player, spawnNpc, vx, vy, 0f);
        lock (st.Gate)
        {
            st.VarashtaByPlayer.AddOrUpdate(player, new(npcId));
            st.VarashtaSpawned = true;
        }

        if (playEmergeSequence)
        {
            // Native emerge presentation: emerge=1 (enables rendering + ethereal look) -> 0x01b2 Emerge clip ->
            // Varashta intro voice line (0x01c7 InstanceNpcs.TextAudio) -> Idle clip + emerge=2 (ShowMinimapIcon + EnableTargetable).
            await SendVarashtaEmergeStateAsync(player, baseNpc, npcId, 1, "0x02bc Varashta emerge=1");
            await SendVarashtaAnimationAsync(player, npcId, kind: 0, VarashtaEmergeClip, "0x01b2 Varashta Emerge");
            await SendMirageTextAudioAsync(player, npcId, VarashtaNpcId, AudioVarashtaIntroId, "0x01c7 Varashta intro");

            if (player.HasClient && Program.GameLogicOrNull is not null)
            {
                var inst = player.Instance;
                _ = AreaFrames.Start(async () =>
                {
                    try
                    {
                        await Game.AreaDelay(player, 1.2);
                        if (_disposed != 0 || player.Closed || player.LeavingArea || !ReferenceEquals(player.Instance, inst)) return;
                        bool nowPortalOpen;
                        lock (st.Gate) nowPortalOpen = st.PortalOpen;
                        await SendVarashtaAnimationAsync(player, npcId, kind: 1, VarashtaIdleClip, "0x01b2 Varashta Idle");
                        await SendVarashtaEmergeStateAsync(player, baseNpc, npcId, nowPortalOpen ? 3 : 2, "0x02bc Varashta emerge=2");
                    }
                    catch { /* ignore disconnect/area exit during emerge */ }
                });
            }
            else
            {
                await SendVarashtaAnimationAsync(player, npcId, kind: 1, VarashtaIdleClip, "0x01b2 Varashta Idle");
                await SendVarashtaEmergeStateAsync(player, baseNpc, npcId, portalOpen ? 3 : 2, "0x02bc Varashta emerge=2");
            }
        }
        else
        {
            // On re-entry, SpawnNpc already serialized initialEmerge (2 or 3); only set the Idle clip so we never replay emerge transitions.
            await SendVarashtaAnimationAsync(player, npcId, kind: 1, VarashtaIdleClip, "0x01b2 Varashta Idle");
        }
    }

    async Task MaybePlayChainBrokenOnSourceAsync(Player player, InstanceState instance, SourceEncounterState st)
    {
        if (player.Closed || player.LeavingArea) return;

        bool completed;
        bool alreadyTold;
        uint initId;
        lock (st.Gate)
        {
            if (!st.Spawned || !st.InitiatorActivated) return;
            completed = st.MirageCompleted
                || (instance.ContentState.TryGetValue(ContentKeySourceComplete, out var cVal) && cVal == "1");
            alreadyTold = st.ChainBrokenTold
                || (instance.ContentState.TryGetValue(ContentKeySourceTold, out var tVal) && tVal == "1");
            if (!completed || alreadyTold) return;
            st.MirageCompleted = true;
            st.ChainBrokenTold = true;
            initId = st.InitiatorObjectId;
        }

        instance.ContentState[ContentKeySourceComplete] = "1";
        instance.ContentState[ContentKeySourceTold] = "1";

        if (initId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, initId, InitiatorObjectId,
                new StateMachineData([0, 0, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"])
                    .Set("activated", 3).Set("warlock", 4).Set("chain1", 0).Set("chain2", 0).Set("chain3", 0),
                "Mirage Initiator Astral Chain broken (activated=3, warlock=4)");
        }

        var recipients = CollectInstancePlayers(player);
        for (int i = 0; i < recipients.Count; i++)
        {
            var member = recipients[i];
            uint varashtaNpcId = 0;
            lock (st.Gate)
            {
                if (st.VarashtaByPlayer.TryGetValue(member, out var vRef))
                    varashtaNpcId = vRef.Id;
            }
            if (varashtaNpcId != 0)
                await SendMirageTextAudioAsync(member, varashtaNpcId, VarashtaNpcId, AudioVarashtaDjinnFreedId, "0x01c7 Varashta: The Astral Chain is broken");
        }
    }

    async Task SendVarashtaEmergeStateAsync(Player player, NpcCatalog.Npc baseNpc, uint npcId, int emergeValue, string logLabel)
    {
        if (player.Closed || player.LeavingArea || npcId == 0) return;
        int smIdx = baseNpc.Components?.ToList().IndexOf("StateMachine") ?? -1;
        if (smIdx < 0) return;

        var packet = InstanceEntities.StateMachineUpdate(npcId, (byte)smIdx, new StateMachineData([0], 0, ["emerge"]).Set("emerge", emergeValue));
        if (PacketSink is { } sink)
            await sink(player, packet, logLabel);

        // Scope ViewOf to this player so the private NPC's StateMachineUpdate never leaks into shared Area.Objects.
        var previousView = Program.ViewOf.Value;
        Program.ViewOf.Value = player;
        try
        {
            await Game.SendWorldRecord(player, npcId, packet, logLabel);
        }
        finally
        {
            Program.ViewOf.Value = previousView;
        }
    }

    async Task SendVarashtaAnimationAsync(Player player, uint npcId, byte kind, uint clipIndex, string logLabel)
    {
        if (player.Closed || player.LeavingArea || npcId == 0) return;
        var packet = InstanceProtocol.AnimationUpdate(npcId, kind, clipIndex, 1f);
        if (PacketSink is { } sink)
            await sink(player, packet, logLabel);

        var previousView = Program.ViewOf.Value;
        Program.ViewOf.Value = player;
        try
        {
            await Game.SendWorldRecord(player, npcId, packet, logLabel);
        }
        finally
        {
            Program.ViewOf.Value = previousView;
        }
    }

    async Task SendMirageTextAudioAsync(Player player, uint speakerObjectId, string npcId, string audioId, string logLabel)
    {
        if (player.Closed || player.LeavingArea) return;
        if (ResolveNpcRow(npcId) is not ushort npcRow) return;
        if (ResolveTextAudioRow(audioId) is not ushort audioRow) return;
        var packet = InstanceNpcs.TextAudio(speakerObjectId, npcRow, audioRow, delayMs: 0);
        await SendPacketAsync(player, packet, $"{logLabel} (npc={npcRow}, audio={audioRow})");
    }

    async Task HandlePlayerEnteredAsync(Player player, MirageRestoredConfig cfg)
    {
        await RetryDeliveriesAsync(player);
        if (player.Closed || player.LeavingArea || player.Instance is not { } instance) return;

        if (_sourceEncounters.TryGetValue(instance, out var st))
        {
            await EnsureVarashtaSpawnedForPlayerAsync(player, st, playEmergeSequence: false);
            await MaybePlayChainBrokenOnSourceAsync(player, instance, st);
        }

        if (IsRecreatedMirage(player))
        {
            var run = BindOrCreateMirageRun(player, instance);

            // 1. Activate native Mirage environment (FaridunLeagueMirage = 1382, resolved from client.db)
            if (ResolveMirageEnvironmentRow() is ushort envRow)
            {
                await AreaEnvironments.Set(player, MirageEnvironmentKey, envRow, 0f, "0x00df Mirage environment");
                lock (run.Gate) run.EnvironmentApplied = true;
            }

            // 2. Send native S->C 0x02c9 ruleset 168 op 0 (MirageRegion) so ClientFaridun arms the Mirage HUD/banner state
            byte[]? regionPkt;
            lock (run.Gate) regionPkt = run.RegionPacket;
            if (regionPkt is null)
            {
                regionPkt = BuildMirageRegionPacket(player.Layout, ResolveArrivalCell(player.Layout));
                if (regionPkt is not null)
                    lock (run.Gate) run.RegionPacket ??= regionPkt;
            }
            if (regionPkt is not null)
                await SendPacketAsync(player, regionPkt, "0x02c9 FaridunRules op 0: Mirage region");

            // Ensure any already-broken Astral Chains (e.g. player re-entering after completion) have their markers removed
            List<(uint ChainId, List<uint> AnchorIds)>? staleBrokenChains = null;
            lock (run.Gate)
            {
                foreach (var ch in run.ChainsById.Values)
                {
                    if (ch.Broken && !ch.Removed)
                    {
                        ch.Removed = true;
                        (staleBrokenChains ??= []).Add((ch.ChainObjectId, ch.Anchors.Select(a => a.AnchorObjectId).ToList()));
                    }
                }
            }
            if (staleBrokenChains is not null)
            {
                for (int i = 0; i < staleBrokenChains.Count; i++)
                {
                    var (cid, aids) = staleBrokenChains[i];
                    RemoveMirageSharedObject(player, instance, cid, destroy: false, $"0x02bd remove broken AstralChain 0x{cid:x}");
                    for (int k = 0; k < aids.Count; k++)
                        RemoveMirageSharedObject(player, instance, aids[k], destroy: false, $"0x02bd remove broken AstralChainAnchor 0x{aids[k]:x}");
                }
            }

            // 3. Re-list native MultiplexPortal exit (0x008f ExitList with variation 256) for entering / co-op player
            uint retPortalId;
            ushort destAreaHash;
            lock (run.Gate)
            {
                retPortalId = run.ReturnPortalObjectId;
                destAreaHash = run.ReturnAreaHash != 0 ? run.ReturnAreaHash : player.Layout.Hash;
            }
            if (retPortalId != 0 && IsClientRegisteredMiscObject(MapPortalObject.MetadataPath))
            {
                var exitPkt = BuildMirageExitListPacket(retPortalId, destAreaHash, Program.CharacterName(player));
                await SendPacketAsync(player, exitPkt, $"0x008f Mirage exit portal 0x{retPortalId:x}");

                if (player.HasClient && Program.GameLogicOrNull is not null)
                {
                    var capturedInst = instance;
                    _ = AreaFrames.Start(async () =>
                    {
                        try
                        {
                            await Game.AreaDelay(player, 1.0);
                            if (_disposed != 0 || player.Closed || player.LeavingArea || !ReferenceEquals(player.Instance, capturedInst)) return;
                            await Program.Send(player, exitPkt, $"0x008f Mirage exit portal relist 0x{retPortalId:x}");
                        }
                        catch { /* ignore disconnect/area exit */ }
                    });
                }
            }

            // 4. Play verified entrance shockwave.ao cleanly once per entering player (if registered in client.db & live viewers)
            await TryPlayMirageEntryShockwaveAsync(player, run);

            // 4b. Ensure Nameless Seer is spawned for entering/re-entering players if already summoned, and apply initial wish buffs
            await EnsureNamelessSeerSpawnedForPlayerAsync(player, instance, run);
            RefreshMirageWishBuffs(player, run);

            // 5. Compact 1-line Mirage entry chat (no multi-line spam)
            if (run.Wish is { } w)
            {
                var sigilInfo = GetSigilInfo(run.EffectiveSigil);
                string sigilRu = sigilInfo is not null ? $" · {sigilInfo.NameRu}" : "";
                string sigilEn = sigilInfo is not null ? $" · {sigilInfo.NameEn}" : "";
                await TellAsync(player, InGameText.L(
                    $"Мираж: {w.NameRu}{sigilRu} · Цепи: {run.BrokenChains}/{Math.Max(1, run.TotalChains)} · Возврат к порталу: T",
                    $"Mirage: {w.NameEn}{sigilEn} · Chains: {run.BrokenChains}/{Math.Max(1, run.TotalChains)} · Return skill: T"));
            }
        }
    }

    async Task TryPlayMirageEntryShockwaveAsync(Player player, MirageRunState run)
    {
        if (player.Closed || player.LeavingArea || player.Instance is null) return;
        if (!IsClientRegisteredMiscObject(EffectObject.TypePath) || !IsClientRegisteredEffectArt(MirageShockwaveArt))
            return;

        lock (run.Gate)
        {
            if (run.ShockwavePlayedByPlayer.TryGetValue(player, out var box) && box.Value)
                return;
            run.ShockwavePlayedByPlayer.AddOrUpdate(player, new StrongBox<bool>(true));
        }

        if (!player.Connection.PlayerSent) return;

        try
        {
            var at = ResolveArrivalCell(player.Layout);
            await Game.PlayEffect(player, MirageShockwaveArt, at, MirageShockwaveDurationSeconds, scale: 1f, playClip: true);
        }
        catch (Exception ex)
        {
            _log($"[mirage] entrance shockwave skipped: {ex.Message}");
        }
    }

    internal MirageRunState BindOrCreateMirageRun(Player player, InstanceState instance)
    {
        if (TryBindSavedRun(instance, out var existing)) return existing;
        lock (instance.ContentState) return BindNewRun(player, instance);
    }

    MirageRunState BindNewRun(Player player, InstanceState instance)
    {
        if (TryBindSavedRun(instance, out var existing))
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

            // Restore persisted return link from InstanceState.ContentState if present (re-entry / reload resilience)
            if (instance.ContentState.TryGetValue(ContentKeyRealmReturn, out var savedRet))
            {
                var parts = savedRet.Split(',');
                if (parts.Length == 4
                    && ushort.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort rArea)
                    && ulong.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong rInst)
                    && int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int rX)
                    && int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int rY))
                {
                    bound.ReturnAreaHash = rArea;
                    bound.ReturnInstanceNumber = rInst;
                    bound.ReturnX = rX;
                    bound.ReturnY = rY;
                }
            }
            if (instance.ContentState.TryGetValue(ContentKeyRealmDone, out var doneFlag) && doneFlag == "1")
                bound.CompletionRewarded = true;
            if (instance.ContentState.TryGetValue(ContentKeyRealmSigil, out var sigilFlag)
                && byte.TryParse(sigilFlag, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte parsedSigil)
                && parsedSigil is >= 1 and <= 3)
            {
                bound.ActiveSigil = (MirageDjinnSigil)parsedSigil;
                bound.EffectiveSigil = ResolveEffectiveSigil(bound.Wish, bound.ActiveSigil);
            }
        }
        else if (bound.ReturnAreaHash != 0 && bound.ReturnInstanceNumber != 0)
        {
            instance.ContentState[ContentKeyRealmReturn] =
                $"{bound.ReturnAreaHash},{bound.ReturnInstanceNumber},{bound.ReturnX},{bound.ReturnY}";
            if (bound.EffectiveSigil != MirageDjinnSigil.None)
                instance.ContentState[ContentKeyRealmSigil] = ((byte)bound.EffectiveSigil).ToString(CultureInfo.InvariantCulture);
        }

        bound.Owner = new(instance);
        _mirageRuns.AddOrUpdate(instance, bound);
        SaveRun(bound);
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
        var placedSpots = new List<(int X, int Y)>(area.Taken.Count + 48);
        placedSpots.AddRange(area.Taken);

        // 1. Place native MultiplexPortal return exit near arrival (with 0x008f ExitList & variation 256)
        var returnPos = FindSpacedMainMapCell(player.Layout, arrival.X, arrival.Y, minDist: 6, maxDist: 14, avoid: [arrival], minAvoidDist: 6, reach: reach, angleSeed: rng.Next(360), minClearanceRadius: 2);
        uint returnPortalId = player.TakeObjectId();
        ushort destAreaHash;
        lock (run.Gate)
        {
            run.ReturnPortalObjectId = returnPortalId;
            run.ReturnPortalX = returnPos.X;
            run.ReturnPortalY = returnPos.Y;
            destAreaHash = run.ReturnAreaHash != 0 ? run.ReturnAreaHash : player.Layout.Hash;
        }
        await SpawnMirageReturnPortalAsync(player, returnPortalId, returnPos.X, returnPos.Y, destAreaHash);

        // 2. Place Astral Chains — each chain has 1 central FaridunAstralChain + 3 FaridunAstralChainAnchor +
        //    3 ServerBeamEffect beams (FaridunAstralChainLarge -> phys_tri_astralChain_large_01_jntBnd) + 3 AstralWardens
        int chainCount = Math.Clamp(cfg.AstralChainCount, MirageRestoredConfig.MinAstralChainCount, MirageRestoredConfig.MaxAstralChainCount);
        ushort? beamRow = ResolveAstralChainBeamRow();
        bool canSpawnBeam = beamRow.HasValue && IsClientRegisteredMiscObject(BeamEffectObject.TypePath);
        int placedChains = 0;

        for (int i = 0; i < chainCount; i++)
        {
            var chainSpot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
            if (chainSpot is null) break;
            var (cx, cy) = chainSpot.Value;
            placedSpots.Add((cx, cy));

            uint chainId = player.TakeObjectId();
            placedChains++;
            var node = new MirageChainNode
            {
                Index = placedChains,
                ChainObjectId = chainId,
                X = cx,
                Y = cy,
                CurrentX = cx,
                CurrentY = cy,
            };

            // Spawn central FaridunAstralChain FIRST (broken = live anchor count 3 -> 2 -> 1 -> 0, non-clickable so caches/monsters take priority)
            await SpawnMirageWorldObjectAsync(
                player, chainId, AstralChainObjectId, cx, cy,
                new StateMachineData([0, 0, 0, 0], 0, ["broken", "chain_1", "chain_2", "chain_3"])
                    .Set("broken", AnchorOffsets.Length).Set("chain_1", 1).Set("chain_2", 1).Set("chain_3", 1),
                interactionFlags: 0, $"Mirage AstralChain #{placedChains}");

            for (int a = 0; a < AnchorOffsets.Length; a++)
            {
                var (odx, ody) = AnchorOffsets[a];
                var anchorPos = FindNearbyWalkable(player.Layout, cx, cy, odx, ody, reach);
                uint anchorId = player.TakeObjectId();
                uint beamId = canSpawnBeam ? player.TakeObjectId() : 0;

                // Spawn Astral Warden near this anchor (~4 cells inward toward chain)
                int wdx = Math.Sign(cx - anchorPos.X) * 4;
                int wdy = Math.Sign(cy - anchorPos.Y) * 4;
                var wardenPos = FindNearbyWalkable(player.Layout, anchorPos.X, anchorPos.Y, wdx == 0 ? 3 : wdx, wdy, reach);
                uint wardenId = await TrySpawnSingleMonsterAsync(player, ChainWardenId, level, MonsterRarity.Rare, wardenPos.X, wardenPos.Y, reach);

                await SpawnMirageWorldObjectAsync(
                    player, anchorId, AstralChainAnchorObjectId, anchorPos.X, anchorPos.Y,
                    new StateMachineData([0, 0], 0, ["connect_chain", "anomaly_broken"])
                        .Set("connect_chain", 1).Set("anomaly_broken", 1),
                    interactionFlags: 0, $"Mirage AstralChainAnchor #{placedChains}.{a + 1}");

                if (canSpawnBeam && beamId != 0)
                {
                    byte[] beamBlob = BuildAstralChainBeamBlob(
                        anchorPos.X, anchorPos.Y, anchorId,
                        cx, cy, chainId,
                        beamRow!.Value, AstralChainBeamBone);
                    await Game.SendWorldCreate(
                        player, beamId,
                        () => InstanceEntities.CreateObject(beamId, InstanceEntities.ObjectTypeHash(BeamEffectObject.TypePath), beamBlob),
                        $"0x02bb Mirage AstralChain beam #{placedChains}.{a + 1} 0x{beamId:x}",
                        wake: true);
                }

                var anchorNode = new MirageChainAnchor
                {
                    AnchorIndex = a,
                    AnchorObjectId = anchorId,
                    BeamObjectId = beamId,
                    WardenMonsterId = wardenId,
                    X = anchorPos.X,
                    Y = anchorPos.Y,
                    Chain = node,
                };
                node.Anchors.Add(anchorNode);
                if (a == 0)
                {
                    node.AnchorObjectId = anchorId;
                    node.WardenMonsterId = wardenId;
                }
                lock (run.Gate)
                {
                    run.AnchorsById[anchorId] = anchorNode;
                    if (wardenId != 0) run.AnchorsByWardenId[wardenId] = anchorNode;
                }
            }

            // On the final chain, roll/spawn miniboss Ridan, Afarud Commander & elite guard (100% under Wish for Rust, else RidanBossChancePct)
            if (i == chainCount - 1)
                await SpawnRidanMinibossAsync(player, run, cfg, cx, cy, level, reach, rng);

            await SpawnAfarudPackAtAsync(player, cx, cy, level, rng, reach);

            lock (run.Gate) run.ChainsById[chainId] = node;
        }
        lock (run.Gate) run.TotalChains = placedChains;

        // 3. Place Fountain of Wealth (always 1 inside Mirage, boosted by Wish for Gold / Prosperity)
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
                interactionFlags: 1, "Mirage Fountain of Wealth");
        }

        // 4. Place configurable Zarokh Anomaly Spawners (scaled by Wish for Meddling and Sigil of Ruzhan);
        //    woken automatically by proximity (~25 cells) in AreaTick (with click fallback preserved).
        int anomalyTarget = ComputeEffectiveAnomalyCount(cfg, run);
        int placedAnomalies = 0;
        for (int z = 0; z < anomalyTarget; z++)
        {
            var zarokhSpot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
            if (zarokhSpot is null) break;
            var (zx, zy) = zarokhSpot.Value;
            placedSpots.Add((zx, zy));
            uint zarokhId = player.TakeObjectId();
            var anomaly = new MirageZarokhAnomaly
            {
                Index = placedAnomalies,
                ObjectId = zarokhId,
                X = zx,
                Y = zy,
            };
            placedAnomalies++;
            lock (run.Gate)
            {
                run.Anomalies.Add(anomaly);
                run.AnomaliesById[zarokhId] = anomaly;
                if (run.ZarokhObjectId == 0)
                {
                    run.ZarokhObjectId = zarokhId;
                    run.ZarokhX = zx;
                    run.ZarokhY = zy;
                }
            }
            await SpawnMirageWorldObjectAsync(
                player, zarokhId, ZarokhSpawnerObjectId, zx, zy,
                new StateMachineData([0], 0, ["activated"]).Set("activated", 1),
                interactionFlags: 1, $"Mirage ZarokhSpawner #{placedAnomalies}",
                intVariables: new Dictionary<uint, int> { [ZarokhRandomNumberVar] = rng.Next(8) },
                floatVariables: new Dictionary<uint, float> { [ZarokhRandomHeightOffsetVar] = 0f });
        }

        // 5. Spawn 2 extra Afarud packs across the Mirage so Afarud uniques have consistent monster sources
        for (int ap = 0; ap < 2; ap++)
        {
            var afarudSpot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
            if (afarudSpot is not var (ax, ay)) break;
            placedSpots.Add((ax, ay));
            await SpawnAfarudPackAtAsync(player, ax, ay, level, rng, reach);
        }

        // 6. Populate Wish 2.0 area extras (Oasis ground patches, AtlasUber risk packs, Faridun Frog packs, Standalone Atlas bosses, enhanced Fountain)
        await PopulateWishExtrasAsync(player, area, run, cfg, placedSpots, reach, level, rng);
        SaveRun(run);

        _log($"[mirage] {player.Layout.Id} (lv{level}): recreated Mirage populated (chains={placedChains}, beams={(canSpawnBeam ? placedChains * 3 : 0)}, anomalies={placedAnomalies}, sigil={run.EffectiveSigil}, ridan={run.RidanSpawned}, return=({returnPos.X},{returnPos.Y}))");
    }

    async Task SpawnMirageReturnPortalAsync(Player player, uint portalId, int x, int y, ushort destAreaHash)
    {
        if (IsClientRegisteredMiscObject(MapPortalObject.MetadataPath))
        {
            // Native MultiplexPortal with 0x008f ExitList (MapAreaPortalVariation = 256)
            var exitList = BuildMirageExitListPacket(portalId, destAreaHash, Program.CharacterName(player));
            await SendPacketAsync(player, exitList, $"0x008f Mirage exit portal 0x{portalId:x} (before create)");

            var portalBlob = new MapPortalObject(x, y, -1, Game.MapPortalType, Open: 1, Rotation: 0f).Blob();
            await Game.SendWorldCreate(
                player, portalId,
                () => InstanceEntities.CreateObject(portalId, InstanceEntities.ObjectTypeHash(MapPortalObject.MetadataPath), portalBlob),
                $"0x02bb Mirage return MultiplexPortal 0x{portalId:x} at ({x}, {y})",
                wake: true);

            await SendPacketAsync(player, exitList, $"0x008f Mirage exit portal 0x{portalId:x} (after create)");
            return;
        }

        // Safe fallback if MultiplexPortal is absent in custom test tables
        await SpawnMirageWorldObjectAsync(
            player, portalId, DjinnPortalObjectId, x, y,
            new StateMachineData([0], 0, ["ready"]).Set("ready", 1),
            interactionFlags: 1, "Mirage return DjinnPortal (fallback)");
    }

    // ---- Varashta Native Wish UI (FaridunChoicesWindow), Selection, and Portal Entry ----

    async Task<bool> HandleVarashtaTalkAsync(Player player, SourceEncounterState st)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return false;

        bool portalOpen;
        MirageWishDefinition? selected;
        List<MirageWishDefinition> offered;
        lock (st.Gate)
        {
            portalOpen = st.PortalOpen;
            selected = st.SelectedWish;
            offered = [.. st.OfferedWishes];
        }

        if (portalOpen && selected is not null)
        {
            if (TryConsumeReminderCooldown(player))
            {
                await TellAsync(player, InGameText.L(
                    $"Желание уже выбрано ({selected.NameRu}). Нажмите на Портал Джинна рядом, чтобы войти в Мираж.",
                    $"Wish already selected ({selected.NameEn}). Click the Djinn Portal nearby to enter the Mirage."));
            }
            return true;
        }

        // Preferred path (all regular Atlas maps): send S->C 0x02c9 ruleset 168 sub-id 1 (3 FaridunWishes rows)
        // followed by S->C 0x007b OpenUi(102) so FaridunChoicesWindow opens cleanly, closes on Esc, and re-opens reliably.
        if (HasFaridunRulesAttached(player)
            && TryBuildFaridunChoicesPacket(offered, out var displayed) is { } packet)
        {
            if (offered.Count > NativeWishChoiceCount) await SendFallbackDialogueHintAsync(player, offered);
            string wishIds = string.Join(", ", displayed.Select(w => w.Id));
            await SendPacketAsync(
                player, packet,
                $"0x02c9 FaridunRules show {displayed.Count} wishes ({wishIds})");
            await SendPacketAsync(
                player,
                InstanceWaypoints.OpenUi(FaridunWishesUiKind),
                $"0x007b open FaridunChoicesWindow (kind {FaridunWishesUiKind})");
            return true;
        }

        // Fallback (only when Mirage was enabled mid-map after 0x001d and spawned manually via /bs_mirage spawn):
        // allow native 0x0084 dialogue to open and provide one concise non-duplicated option hint without command spam.
        if (TryConsumeReminderCooldown(player))
            await SendFallbackDialogueHintAsync(player, offered);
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
            var list = st.OfferedWishes;
            if (list.Count < NativeWishChoiceCount || nativeWishIndex < 0 || nativeWishIndex >= NativeWishChoiceCount)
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
            try { await Program.WorldOf(player).NpcClose("0x0084 close Varashta wish dialogue"); }
            catch { /* ignore on disconnected test players */ }
        }

        if (needActivateInitiator)
            await EnsureVarashtaSpawnedForInstanceAsync(player, st, playEmergeSequence: false);

        // Transition initiator to activated=1, warlock=4 (portal open; activated=3 is reserved strictly for post-chain-break return).
        if (initId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, initId, InitiatorObjectId,
                new StateMachineData([0, 0, 0, 0, 0], 0, ["activated", "warlock", "chain1", "chain2", "chain3"])
                    .Set("activated", 1).Set("warlock", 4).Set("chain1", 0).Set("chain2", 0).Set("chain3", 0),
                "Mirage Initiator wish selected (activated=1, warlock=4)");
        }

        if (player.Instance is { } inst)
        {
            inst.ContentState[ContentKeySourceFreed] = "1";
            inst.ContentState[ContentKeySourceWish] = chosen.Id;
        }

        await PlayVarashtaPortalPoseAsync(player, st, chosen);

        if (portalId != 0)
        {
            if (needSpawnPortal)
            {
                await SpawnMirageWorldObjectAsync(
                    player, portalId, DjinnPortalObjectId, px, py,
                    new StateMachineData([0], 0, ["ready"]).Set("ready", 1),
                    interactionFlags: 1, "Mirage DjinnPortal (open)");
            }
            else
            {
                await UpdateMirageObjectStateAsync(
                    player, portalId, DjinnPortalObjectId,
                    new StateMachineData([0], 0, ["ready"]).Set("ready", 1),
                    "Mirage DjinnPortal ready=1");
            }
        }

        _log($"[mirage] {(string.IsNullOrEmpty(areaId) ? player.Layout.Id : areaId)}: wish selected ({chosen.Id}), DjinnPortal open at ({px},{py})");

        await TellAsync(player, InGameText.L(
            $"Желание: {chosen.NameRu} — портал Миража открыт рядом.",
            $"Wish: {chosen.NameEn} — Mirage portal is open nearby."));
        return true;
    }

    async Task EnsureVarashtaSpawnedForInstanceAsync(Player player, SourceEncounterState st, bool playEmergeSequence = false)
    {
        await EnsureVarashtaSpawnedForPlayerAsync(player, st, playEmergeSequence);
        if (player.Instance is { } instance)
        {
            foreach (var peer in instance.InGamePlayers())
            {
                if (peer != player)
                    await EnsureVarashtaSpawnedForPlayerAsync(peer, st, playEmergeSequence);
            }
        }
    }

    async Task PlayVarashtaPortalPoseAsync(Player player, SourceEncounterState st, MirageWishDefinition chosen)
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

        string wishAudioId = !string.IsNullOrEmpty(chosen.AudioId) && ResolveTextAudioRow(chosen.AudioId).HasValue
            ? chosen.AudioId
            : AudioVarashtaWishGenericId;

        for (int i = 0; i < targets.Count; i++)
        {
            var (target, npcId) = targets[i];
            await SendMirageTextAudioAsync(target, npcId, VarashtaNpcId, wishAudioId, $"0x01c7 Varashta wish ({chosen.Id})");
            await SendVarashtaAnimationAsync(target, npcId, kind: 0, VarashtaPortalStartClip, "0x01b2 Varashta PortalStart");
            await SendVarashtaAnimationAsync(target, npcId, kind: 1, VarashtaPortalClip, "0x01b2 Varashta Portal");
            await SendVarashtaEmergeStateAsync(target, baseNpc, npcId, 5, "0x02bc Varashta emerge=5");

            if (target.HasClient && Program.GameLogicOrNull is not null)
            {
                var capturedInst = target.Instance;
                _ = AreaFrames.Start(async () =>
                {
                    try
                    {
                        await Game.AreaDelay(target, 2.0);
                        if (_disposed != 0 || target.Closed || target.LeavingArea || !ReferenceEquals(target.Instance, capturedInst)) return;
                        await SendVarashtaAnimationAsync(target, npcId, kind: 0, VarashtaPortalEndClip, "0x01b2 Varashta PortalEnd");
                        await SendVarashtaAnimationAsync(target, npcId, kind: 1, VarashtaIdleClip, "0x01b2 Varashta Idle");
                        await SendVarashtaEmergeStateAsync(target, baseNpc, npcId, 3, "0x02bc Varashta emerge=3");
                    }
                    catch { /* ignore disconnect/area exit */ }
                });
            }
            else
            {
                await SendVarashtaAnimationAsync(target, npcId, kind: 0, VarashtaPortalEndClip, "0x01b2 Varashta PortalEnd");
                await SendVarashtaAnimationAsync(target, npcId, kind: 1, VarashtaIdleClip, "0x01b2 Varashta Idle");
                await SendVarashtaEmergeStateAsync(target, baseNpc, npcId, 3, "0x02bc Varashta emerge=3");
            }
        }
    }

    int ReconcileLiveSourceGuards(Player player, SourceEncounterState st)
    {
        var monsters = player.Area?.Monsters;
        lock (st.Gate)
        {
            if (st.InitiatorActivated) return 0;
            if (monsters is not null && st.GuardWardenIds.Count > 0)
            {
                var dead = new List<uint>();
                foreach (uint id in st.GuardWardenIds)
                {
                    if (!monsters.TryGetValue(id, out var m) || m.Dead || m.Life <= 0)
                        dead.Add(id);
                }
                for (int i = 0; i < dead.Count; i++) st.GuardWardenIds.Remove(dead[i]);
                st.LiveGuardCount = st.GuardWardenIds.Count;
            }
            return Math.Max(0, st.LiveGuardCount);
        }
    }

    async Task<bool> HandleSourceInitiatorUseAsync(Player player, SourceEncounterState st, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0 || player.Instance is not { } instance) return true;
        int ix, iy;
        lock (st.Gate)
        {
            if (st.InitiatorActivated) return true;
            ix = st.InitiatorX;
            iy = st.InitiatorY;
        }

        if (!Game.TryBeginObjectWalk(player, requestedAt, ix, iy, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        int liveGuards = ReconcileLiveSourceGuards(player, st);
        if (liveGuards > 0)
        {
            // Guards still alive -> emit 1 concise debounced hint (no spam), do not bypass guards prematurely.
            if (TryConsumeReminderCooldown(player))
            {
                await TellAsync(player, InGameText.L(
                    $"Сначала победите стражей (Rotheld Warden) вокруг Джинна (осталось: {liveGuards}), чтобы освободить Варашту.",
                    $"Defeat the Rotheld Wardens guarding the Djinn first ({liveGuards} remaining) to free Varashta."));
            }
            return true;
        }

        // Anti-softlock fallback: if all guards were already cleared/despawned/stuck, free Djinn & summon Varashta cleanly.
        await FreeDjinnAndSummonVarashtaAsync(player, instance, st, viaManualFallback: true);
        return true;
    }

    async Task<bool> HandleSourcePortalUseAsync(Player player, SourceEncounterState st, MirageRestoredConfig cfg, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0) return true;
        var debounce = _clickDebounce.GetOrCreateValue(player);
        if (Volatile.Read(ref debounce.PortalTransferInFlight) != 0 || IsOnPortalCooldown(player))
            return true;

        int px, py;
        lock (st.Gate) (px, py) = (st.PortalX, st.PortalY);

        if (!Game.TryBeginObjectWalk(player, requestedAt, px, py, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0)
            return true;

        if (!TryConsumePortalCooldown(player)) return true;
        if (Interlocked.CompareExchange(ref debounce.PortalTransferInFlight, 1, 0) != 0)
            return true;
        try
        {
            await TryEnterMirageAsync(player, st, cfg);
        }
        finally
        {
            Interlocked.Exchange(ref debounce.PortalTransferInFlight, 0);
        }
        return true;
    }

    Task<bool> IsInstanceGoneAsync(Player player, ushort areaHash, ulong instanceNumber) =>
        InstanceGoneCheck is { } check
            ? check(player, areaHash, instanceNumber)
            : AreaInstances.Gone(player, areaHash, instanceNumber);

    async Task TryEnterMirageAsync(Player player, SourceEncounterState st, MirageRestoredConfig cfg)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0) return;
        if (IsRecreatedMirage(player))
        {
            await TellAsync(player, InGameText.L(
                "Вы уже находитесь в воссозданном Мираже — рекурсивный вход запрещён.",
                "You are already inside a recreated Mirage — recursive entry is disabled."));
            return;
        }

        MirageWishDefinition? wish;
        MirageDjinnSigil activeSigil;
        int px, py, vx, vy;
        byte areaLevel;
        List<MirageWishDefinition> nativeChoices;
        lock (st.Gate)
        {
            wish = st.SelectedWish;
            activeSigil = st.ActiveSigil;
            px = st.PortalX;
            py = st.PortalY;
            vx = st.VarashtaX;
            vy = st.VarashtaY;
            areaLevel = st.AreaLevel;
            nativeChoices = [.. st.OfferedWishes];
        }

        if (wish is null)
        {
            if (HasFaridunRulesAttached(player)
                && TryBuildFaridunChoicesPacket(nativeChoices, out var displayed) is { } packet)
            {
                if (nativeChoices.Count > NativeWishChoiceCount) await SendFallbackDialogueHintAsync(player, nativeChoices);
                await SendPacketAsync(player, packet, "0x02c9 FaridunRules show wishes (from portal)");
                await SendPacketAsync(player, InstanceWaypoints.OpenUi(FaridunWishesUiKind), "0x007b open FaridunChoicesWindow (from portal)");
                return;
            }
            if (TryConsumeReminderCooldown(player))
            {
                await SendFallbackDialogueHintAsync(player, nativeChoices);
            }
            return;
        }

        if (player.Instance is not { } sourceInstance || sourceInstance.KeptAreaStats is null || player.Seed == 0)
        {
            await TellAsync(player, InGameText.L(
                "Не удалось скопировать текущую карту для Миража (нет данных зоны).",
                "Could not copy the current map for Mirage (area stats unavailable)."));
            return;
        }

        // Co-op synchronized entry via TaskCompletionSource<ulong> + ContentState:
        // party members entering simultaneously or sequentially always land in the SAME created Mirage instance.
        ushort sourceAreaHash = player.Layout.Hash;
        while (true)
        {
            if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0)
                return;

            ulong existingMirage;
            TaskCompletionSource<ulong>? pending;
            TaskCompletionSource<ulong>? created = null;
            lock (st.Gate)
            {
                if (st.MirageInstanceNumber == 0
                    && sourceInstance.ContentState.TryGetValue(ContentKeySourceMirageInstance, out var savedInst)
                    && ulong.TryParse(savedInst, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong parsedInst)
                    && parsedInst != 0)
                {
                    st.MirageInstanceNumber = parsedInst;
                }

                existingMirage = st.MirageInstanceNumber;
                pending = st.MirageEntryInFlight;
                if (existingMirage == 0 && pending is null)
                {
                    created = new TaskCompletionSource<ulong>(TaskCreationOptions.RunContinuationsAsynchronously);
                    st.MirageEntryInFlight = created;
                }
            }

            if (existingMirage != 0)
            {
                bool gone = await IsInstanceGoneAsync(player, sourceAreaHash, existingMirage);
                if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0)
                    return;

                if (gone)
                {
                    lock (st.Gate)
                    {
                        if (st.MirageInstanceNumber == existingMirage)
                            st.MirageInstanceNumber = 0;
                    }
                    sourceInstance.ContentState.TryRemove(ContentKeySourceMirageInstance, out _);
                    _mirageRunsByInstanceNumber.TryRemove(existingMirage, out _);
                    continue;
                }

                var joinTransfer = new PendingTransfer(sourceAreaHash, existingMirage, New: false, AtSpawn: true)
                {
                    LoadingScreen = MirageLoadingScreen,
                };
                await TellAsync(player, InGameText.L(
                    $"Вход в Мираж ({wish.NameRu})...",
                    $"Joining Mirage ({wish.NameEn})..."));
                await Game.ChangeArea(player, joinTransfer, $"balance-studio: join Mirage ({wish.Id})");
                return;
            }

            if (pending is not null)
            {
                using var cts = new CancellationTokenSource(CoOpEntryWaitTimeoutMs);
                try { await pending.Task.WaitAsync(cts.Token); }
                catch (OperationCanceledException) { return; }
                continue;
            }

            void CompleteInFlight(ulong mirageInstId)
            {
                lock (st.Gate)
                {
                    if (mirageInstId != 0 && st.MirageInstanceNumber == 0)
                        st.MirageInstanceNumber = mirageInstId;
                    if (ReferenceEquals(st.MirageEntryInFlight, created))
                        st.MirageEntryInFlight = null;
                }
                if (mirageInstId != 0)
                    sourceInstance.ContentState[ContentKeySourceMirageInstance] = mirageInstId.ToString(CultureInfo.InvariantCulture);
                created!.TrySetResult(mirageInstId);
            }

            string charKey = CharacterKeyOf(player);
            var returnCell = ResolveSourceReturnCell(player.Layout, px, py, vx, vy);
            var handoff = new PendingMirageHandoff(
                charKey,
                sourceAreaHash,
                player.InstanceNumber,
                returnCell.X,
                returnCell.Y,
                areaLevel,
                wish,
                Environment.TickCount64,
                sourceInstance,
                activeSigil);
            if (!string.IsNullOrEmpty(charKey))
                _pendingHandoffs[charKey] = handoff;

            var transfer = BuildMirageEnterTransfer(
                sourceAreaHash,
                sourceInstance,
                player.Seed,
                cfg,
                wish,
                onDone: r =>
                {
                    ulong instId = r.Ok ? r.Instance : 0;
                    if (!r.Ok && !string.IsNullOrEmpty(charKey))
                        _pendingHandoffs.TryRemove(charKey, out _);
                    CompleteInFlight(instId);
                },
                activeSigil: activeSigil,
                rng: new Random(unchecked((int)player.Seed ^ 0x57495348)));

            _ = player.Connection.Ended.Task.ContinueWith(_ => CompleteInFlight(0), TaskScheduler.Default);
            _ = Task.Delay(CoOpEntryWaitTimeoutMs).ContinueWith(_ => CompleteInFlight(0), TaskScheduler.Default);

            try
            {
                await TellAsync(player, InGameText.L(
                    $"Вход в Мираж ({wish.NameRu})...",
                    $"Entering Mirage ({wish.NameEn})..."));
                await Game.ChangeArea(player, transfer, $"balance-studio: enter Mirage ({wish.Id})");
            }
            catch
            {
                if (!string.IsNullOrEmpty(charKey))
                    _pendingHandoffs.TryRemove(charKey, out _);
                CompleteInFlight(0);
                throw;
            }
            return;
        }
    }

    // ---- Inside Mirage Interactions: Return Hotkey 36692, MultiplexPortal Exit, Astral Chains, Caches, Fountain, Zarokh ----

    async Task<bool> HandleMiragePortalReturnSkillAsync(Player player, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0 || player.Instance is not { } instance)
            return true;

        if (_returnCastInFlight.TryGetValue(player, out var existing) && ReferenceEquals(existing.Instance, instance))
        {
            // Keep rapid re-presses from cancelling an already-started cast (matches mirage.dll ReturnCast)
            existing.Action = player.ActionCount;
            return true;
        }

        var cast = new ReturnCastState(instance);
        _returnCastInFlight.AddOrUpdate(player, cast);

        try
        {
            var here = player.Walk.Position(Game.AreaTime(player));
            if (!Game.TryBeginObjectWalk(player, requestedAt, here.X, here.Y, 1000, out var walk))
            {
                if (use.Started)
                    await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null);
                return true;
            }
            cast.Action = walk.Action;

            if (!use.Started)
            {
                var startPkt = InstanceProtocol.ActionStarted(
                    player.Id, here.X, here.Y, here.X, here.Y,
                    use.SkillId, use.Sequence, use.Flags, targetObjectId: player.Id);
                if (PacketSink is { } sink)
                    await sink(player, startPkt, "0x01ab Return to Mirage Portal");
                await Game.SendWorldRecord(
                    player, player.Id, startPkt,
                    "0x01ab Return to Mirage Portal",
                    still: () => Game.PlayerActionCurrent(player, cast.Action));
            }

            // CRITICAL: Stay on AreaFrames SynchronizationContext (NO ConfigureAwait(false)) so
            // Game.FadeTeleportPlayer commits player.Walk.Teleport + 0x01b7 on the area frame without rubber-banding.
            if (player.HasClient && Program.GameLogicOrNull is not null)
                await Game.AreaDelay(player, MirageReturnCastSeconds);

            if (!Game.PlayerActionCurrent(player, cast.Action) || player.Closed || player.LeavingArea || !ReferenceEquals(player.Instance, instance) || player.PlayerLife == 0)
            {
                await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null);
                return true;
            }

            await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null,
                still: () => Game.PlayerActionCurrent(player, cast.Action));

            var fallbackArrival = ResolveArrivalCell(player.Layout);
            (int X, int Y) targetCell = fallbackArrival;
            if (TryBindSavedRun(instance, out var run))
            {
                int rpx, rpy;
                uint rpId;
                lock (run.Gate)
                {
                    rpId = run.ReturnPortalObjectId;
                    rpx = run.ReturnPortalX;
                    rpy = run.ReturnPortalY;
                }
                if (rpId != 0)
                    targetCell = ResolveMirageReturnLandingCell(player.Layout, rpx, rpy, fallbackArrival);
            }

            await Game.FadeTeleportPlayer(
                player, targetCell, "Return to Mirage Portal",
                still: () => _disposed == 0 && !player.Closed && !player.LeavingArea && ReferenceEquals(player.Instance, instance) && player.PlayerLife > 0,
                freeze: player.HasClient);
            return true;
        }
        finally
        {
            if (_returnCastInFlight.TryGetValue(player, out var current) && ReferenceEquals(current, cast))
                _returnCastInFlight.Remove(player);
        }
    }

    async Task<bool> HandleReturnPortalUseAsync(Player player, MirageRunState run, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0) return true;
        var debounce = _clickDebounce.GetOrCreateValue(player);
        if (Volatile.Read(ref debounce.PortalTransferInFlight) != 0 || IsOnPortalCooldown(player))
            return true;

        int rx, ry;
        lock (run.Gate) (rx, ry) = (run.ReturnPortalX, run.ReturnPortalY);

        if (!Game.TryBeginObjectWalk(player, requestedAt, rx, ry, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PendingTransfer is not null || player.PlayerLife == 0)
            return true;

        if (!TryConsumePortalCooldown(player)) return true;
        if (Interlocked.CompareExchange(ref debounce.PortalTransferInFlight, 1, 0) != 0)
            return true;
        try
        {
            await ReturnFromMirageAsync(player, run);
        }
        finally
        {
            Interlocked.Exchange(ref debounce.PortalTransferInFlight, 0);
        }
        return true;
    }

    public async Task ReturnFromMirageAsync(Player player, MirageRunState? run)
    {
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null) return;

        if (run is null && player.Instance is { } currentInst)
            run = BindOrCreateMirageRun(player, currentInst);

        if (run is null || run.ReturnAreaHash == 0 || run.ReturnInstanceNumber == 0)
        {
            var fallback = Game.ExpiredMapFallbackTransfer(player);
            await TellAsync(player, InGameText.L(
                "Исходная карта больше недоступна — возвращаемся в убежище/город.",
                "The source map instance has expired — returning to hideout/town."));
            await Game.ChangeArea(player, fallback, "balance-studio: mirage return expired fallback");
            return;
        }

        // CRITICAL: Stay on AreaFrames SynchronizationContext (NO ConfigureAwait(false)) across IsInstanceGoneAsync
        // so Game.ChangeArea runs on the area's frame and never throws Area.AssertOwner().
        bool sourceGone = await IsInstanceGoneAsync(player, run.ReturnAreaHash, run.ReturnInstanceNumber);
        if (player.Closed || player.LeavingArea || player.PendingTransfer is not null) return;

        if (sourceGone)
        {
            var fallback = Game.ExpiredMapFallbackTransfer(player);
            await TellAsync(player, InGameText.L(
                "Исходная карта истекла — возвращаемся в убежище/город.",
                "The source map instance has expired — returning to hideout/town."));
            await Game.ChangeArea(player, fallback, "balance-studio: mirage expired map fallback");
            return;
        }

        var ret = BuildMirageReturnTransfer(run);
        await TellAsync(player, InGameText.L(
            "Возвращение на исходную карту...",
            "Returning to the source map..."));
        await Game.ChangeArea(player, ret, "balance-studio: return from Mirage");
    }

    bool IsWardenAliveInArea(Player player, uint wardenId)
    {
        if (wardenId == 0) return false;
        var monsters = player.Area?.Monsters;
        if (monsters is null) return false;
        return monsters.TryGetValue(wardenId, out var m) && !m.Dead && m.Life > 0;
    }

    async Task<bool> HandleAstralChainAnchorUseAsync(Player player, MirageRunState run, MirageChainAnchor anchor, MirageRestoredConfig cfg, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        if (!Game.TryBeginObjectWalk(player, requestedAt, anchor.X, anchor.Y, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        bool alreadyBroken;
        uint wardenId;
        lock (run.Gate)
        {
            alreadyBroken = anchor.Broken;
            wardenId = anchor.WardenMonsterId;
        }
        if (alreadyBroken) return true;

        // Safe click fallback: only allow breaking anchor by click if its Astral Warden did not spawn or is already dead/missing.
        if (IsWardenAliveInArea(player, wardenId))
        {
            if (TryConsumeReminderCooldown(player))
            {
                await TellAsync(player, InGameText.L(
                    "Сначала убейте Стража Астральной цепи (Astral Warden) у этого якоря, чтобы разорвать луч.",
                    "Slay the Astral Warden guarding this anchor first to sever its beam."));
            }
            return true;
        }

        await BreakChainAnchorAsync(player, run, anchor, cfg);
        return true;
    }

    async Task<bool> HandleAstralChainUseAsync(Player player, MirageRunState run, MirageChainNode chain, MirageRestoredConfig cfg, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int tx, ty;
        lock (run.Gate) (tx, ty) = (chain.CurrentX, chain.CurrentY);

        if (!Game.TryBeginObjectWalk(player, requestedAt, tx, ty, ObjectInteractReach, out var walk))
            return true;
        var (action, now, _, _, arrive) = walk;
        if (arrive > now) await Game.AreaDelay(player, arrive - now);
        if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
            return true;

        // Check if any anchor's warden is still alive; break any unguarded anchor as safe fallback, or inform player if wardens remain.
        List<MirageChainAnchor> unbroken;
        lock (run.Gate)
            unbroken = chain.Anchors.Where(a => !a.Broken).ToList();

        if (unbroken.Count == 0)
        {
            await BreakAstralChainAsync(player, run, chain, cfg);
            return true;
        }

        var unguarded = unbroken.Where(a => !IsWardenAliveInArea(player, a.WardenMonsterId)).ToList();
        if (unguarded.Count == 0)
        {
            if (TryConsumeReminderCooldown(player))
            {
                await TellAsync(player, InGameText.L(
                    $"Убейте Стражей Астральной цепи ({unbroken.Count} луча активно), чтобы разорвать цепь.",
                    $"Slay the Astral Wardens ({unbroken.Count} beam(s) active) to shatter the Astral Chain."));
            }
            return true;
        }

        for (int i = 0; i < unguarded.Count; i++)
            await BreakChainAnchorAsync(player, run, unguarded[i], cfg);
        return true;
    }

    void RemoveMirageSharedObject(Player player, InstanceState? instance, uint entityId, bool destroy, string logLabel)
    {
        if (entityId == 0) return;
        var area = instance?.World?.Frames?.Area ?? player.Area;
        if (area is null) return;

        void Run(GameArea a)
        {
            if (instance is not null)
            {
                foreach (var member in instance.InGamePlayers())
                    member.RemoveBlocker(entityId);
            }
            player.RemoveBlocker(entityId);

            if (destroy && a.Objects.Has(entityId))
            {
                a.Delta.Add(
                    entityId,
                    InstanceProtocol.DestroyObject(entityId, InstanceProtocol.WorldOrderKey(entityId), 0x2000),
                    $"{logLabel} (0x01a8 destroy)",
                    AreaDelta.Kind.World);
            }
            a.Delta.RemoveSharedObject(entityId, InstanceProtocol.RemoveObject(entityId), logLabel);
        }

        if (area.Driven && !area.Owned)
            area.Defer(Run);
        else
            Run(area);
    }

    void ScheduleMirageSharedRemoval(Player player, InstanceState? instance, uint entityId, double delaySeconds, bool destroy, string logLabel)
    {
        if (entityId == 0) return;
        if (delaySeconds > 0 && player.HasClient && Program.GameLogicOrNull is not null)
        {
            var capturedArea = instance?.World?.Frames?.Area ?? player.Area;
            _ = AreaFrames.Start(async () =>
            {
                try
                {
                    await Game.AreaDelay(player, delaySeconds);
                    if (_disposed != 0) return;
                    if (capturedArea is not null && !ReferenceEquals(player.Area, capturedArea) && instance is null) return;
                    RemoveMirageSharedObject(player, instance, entityId, destroy, logLabel);
                }
                catch { /* ignore disconnect/area exit during delayed removal */ }
            });
            return;
        }
        RemoveMirageSharedObject(player, instance, entityId, destroy, logLabel);
    }

    async Task BreakChainAnchorAsync(Player player, MirageRunState run, MirageChainAnchor anchor, MirageRestoredConfig cfg)
    {
        var chain = anchor.Chain;
        uint beamId, anchorId, chainId;
        int brokenAnchorsOnChain, totalAnchorsOnChain, remainingAnchorsCount;
        bool chain1Active, chain2Active, chain3Active;
        bool pullNeeded = false;
        int pullTargetX = chain.CurrentX;
        int pullTargetY = chain.CurrentY;

        lock (run.Gate)
        {
            if (anchor.Broken) return;
            anchor.Broken = true;
            beamId = anchor.BeamObjectId;
            anchorId = anchor.AnchorObjectId;
            chainId = chain.ChainObjectId;
            totalAnchorsOnChain = Math.Max(1, chain.Anchors.Count);
            brokenAnchorsOnChain = chain.Anchors.Count(a => a.Broken);
            remainingAnchorsCount = Math.Max(0, totalAnchorsOnChain - brokenAnchorsOnChain);

            chain1Active = chain.Anchors.Count > 0 && !chain.Anchors[0].Broken;
            chain2Active = chain.Anchors.Count > 1 && !chain.Anchors[1].Broken;
            chain3Active = chain.Anchors.Count > 2 && !chain.Anchors[2].Broken;

            // Compute PullChain centroid of remaining intact anchors
            var remaining = chain.Anchors.Where(a => !a.Broken).ToList();
            if (remaining.Count > 0)
            {
                int avgX = (int)Math.Round(remaining.Average(a => a.X));
                int avgY = (int)Math.Round(remaining.Average(a => a.Y));
                var snapped = FindNearbyWalkable(player.Layout, avgX, avgY, 0, 0);
                if (snapped.X != chain.CurrentX || snapped.Y != chain.CurrentY)
                {
                    chain.CurrentX = snapped.X;
                    chain.CurrentY = snapped.Y;
                    pullTargetX = snapped.X;
                    pullTargetY = snapped.Y;
                    pullNeeded = true;
                }
            }
        }

        var inst = player.Instance;
        if (inst is not null)
        {
            SaveRun(run);
            string brokenList = string.Join(",", chain.Anchors.Where(a => a.Broken).Select(a => a.AnchorIndex));
            inst.ContentState[$"{ContentKeyRealmBroken}.{chain.Index}"] = brokenList;
            if (pullNeeded)
                inst.ContentState[$"{ContentKeyRealmChainAt}.{chain.Index}"] = $"{pullTargetX},{pullTargetY}";
        }

        // 1. Play beam break animation (0x01b2 clip 0) and remove the beam cleanly
        if (beamId != 0)
        {
            var animPkt = InstanceProtocol.AnimationUpdate(beamId, kind: 0, AstralChainBreakClip, 1f);
            if (PacketSink is { } sink)
                await sink(player, animPkt, $"0x01b2 AstralChain beam 0x{beamId:x} break");
            await Game.SendWorldRecord(player, beamId, animPkt, $"0x01b2 AstralChain beam 0x{beamId:x} break");

            ScheduleMirageSharedRemoval(player, inst, beamId, BeamBreakDelaySeconds, destroy: false, $"0x02bd remove AstralChain beam 0x{beamId:x}");
        }

        // 2. Update Anchor state (connect_chain=0, anomaly_broken=2)
        if (anchorId != 0)
        {
            await UpdateMirageObjectStateAsync(
                player, anchorId, AstralChainAnchorObjectId,
                new StateMachineData([0, 0], 0, ["connect_chain", "anomaly_broken"])
                    .Set("connect_chain", 0).Set("anomaly_broken", 2),
                $"Mirage AstralChainAnchor #{chain.Index}.{anchor.AnchorIndex + 1} broken");
        }

        // 3. Update central AstralChain active beam states (broken counts down remaining intact anchors: 3 -> 2 -> 1 -> 0)
        await UpdateMirageObjectStateAsync(
            player, chainId, AstralChainObjectId,
            new StateMachineData([0, 0, 0, 0], 0, ["broken", "chain_1", "chain_2", "chain_3"])
                .Set("broken", remainingAnchorsCount)
                .Set("chain_1", chain1Active ? 1 : 0)
                .Set("chain_2", chain2Active ? 1 : 0)
                .Set("chain_3", chain3Active ? 1 : 0),
            $"Mirage AstralChain #{chain.Index} anchors ({brokenAnchorsOnChain}/{totalAnchorsOnChain}, remaining={remainingAnchorsCount})");

        // 4. Physically pull central Astral Chain toward remaining intact anchors via S->C 0x01ba MoveTo
        if (pullNeeded && chainId != 0)
        {
            var movePkt = InstanceProtocol.MoveTo(
                chainId, pullTargetX, pullTargetY,
                ChainPullDurationSeconds, InstanceProtocol.FollowTerrain, 0);
            if (PacketSink is { } sink)
                await sink(player, movePkt, $"0x01ba PullChain 0x{chainId:x} -> ({pullTargetX},{pullTargetY})");
            await Game.SendWorldRecord(
                player, chainId, movePkt,
                $"0x01ba PullChain 0x{chainId:x} -> ({pullTargetX},{pullTargetY})");
        }

        // 5. If all 3 anchors of this chain are now severed -> shatter the chain!
        if (brokenAnchorsOnChain >= totalAnchorsOnChain)
            await BreakAstralChainAsync(player, run, chain, cfg);
    }

    async Task BreakAstralChainAsync(Player player, MirageRunState run, MirageChainNode chain, MirageRestoredConfig cfg)
    {
        int broken, total;
        int chainX, chainY;
        bool allComplete = false;
        MirageWishDefinition? wish;
        InstanceState? sourceInst;
        List<MirageChainAnchor> remainingAnchors;
        List<uint> allAnchorIds;
        lock (run.Gate)
        {
            if (chain.Broken) return;
            chain.Broken = true;
            run.BrokenChains++;
            broken = run.BrokenChains;
            total = Math.Max(1, run.TotalChains);
            wish = run.Wish;
            sourceInst = run.SourceInstance;
            chainX = chain.CurrentX != 0 ? chain.CurrentX : chain.X;
            chainY = chain.CurrentY != 0 ? chain.CurrentY : chain.Y;
            remainingAnchors = chain.Anchors.Where(a => !a.Broken).ToList();
            allAnchorIds = chain.Anchors.Select(a => a.AnchorObjectId).Where(id => id != 0).ToList();
            for (int i = 0; i < remainingAnchors.Count; i++) remainingAnchors[i].Broken = true;
            if (broken >= total && !run.CompletionRewarded)
            {
                run.CompletionRewarded = true;
                allComplete = true;
            }
            SaveRun(run);
        }

        var inst = player.Instance;

        // Clean up any still-attached beams/anchors if chain was shattered directly
        for (int i = 0; i < remainingAnchors.Count; i++)
        {
            var a = remainingAnchors[i];
            if (a.BeamObjectId != 0)
                ScheduleMirageSharedRemoval(player, inst, a.BeamObjectId, BeamBreakDelaySeconds, destroy: false, $"0x02bd remove AstralChain beam 0x{a.BeamObjectId:x}");
            if (a.AnchorObjectId != 0)
            {
                await UpdateMirageObjectStateAsync(
                    player, a.AnchorObjectId, AstralChainAnchorObjectId,
                    new StateMachineData([0, 0], 0, ["connect_chain", "anomaly_broken"])
                        .Set("connect_chain", 0).Set("anomaly_broken", 2),
                    "Mirage AstralChainAnchor broken");
            }
        }

        await UpdateMirageObjectStateAsync(
            player, chain.ChainObjectId, AstralChainObjectId,
            new StateMachineData([0, 0, 0, 0], 0, ["broken", "chain_1", "chain_2", "chain_3"])
                .Set("broken", 0).Set("chain_1", 0).Set("chain_2", 0).Set("chain_3", 0),
            "Mirage AstralChain broken=0 (shattered)");

        var breakAnim = InstanceProtocol.AnimationUpdate(chain.ChainObjectId, kind: 0, AstralChainBreakClip, 1f);
        if (PacketSink is { } sink)
            await sink(player, breakAnim, $"0x01b2 AstralChain 0x{chain.ChainObjectId:x} break");
        await Game.SendWorldRecord(player, chain.ChainObjectId, breakAnim, $"0x01b2 AstralChain 0x{chain.ChainObjectId:x} break");

        // On final chain completion -> mark source & realm complete and send S->C 0x02c9 ruleset 168 op 2 (MIRAGE COMPLETE) on the area frame.
        if (allComplete)
        {
            if (inst is not null)
                inst.ContentState[ContentKeyRealmDone] = "1";

            if (sourceInst is not null)
            {
                sourceInst.ContentState[ContentKeySourceComplete] = "1";
                if (_sourceEncounters.TryGetValue(sourceInst, out var srcSt))
                {
                    lock (srcSt.Gate) srcSt.MirageCompleted = true;
                }
            }

            byte[] completePkt = BuildMirageCompletePacket();
            var recipients = CollectInstancePlayers(player);
            for (int i = 0; i < recipients.Count; i++)
                await SendPacketAsync(recipients[i], completePkt, "0x02c9 FaridunRules op 2: MIRAGE COMPLETE");
        }

        // Wait a short beat (0.3s on live client, matching mirage.dll) after shatter before spawning clickable Chests.dat caches.
        if (player.HasClient && Program.GameLogicOrNull is not null)
            await Game.AreaDelay(player, ChainCacheDelaySeconds);

        Player? spawner = (!player.Closed && !player.LeavingArea)
            ? player
            : inst?.InGamePlayers().FirstOrDefault(p => !p.Closed && !p.LeavingArea);

        if (spawner is not null)
        {
            // Spawn visible, unopened, clickable Chests.dat caches cleanly spaced around the shattered chain.
            List<string> cacheIdsToSpawn = allComplete
                ? BuildFinalCacheChestIds(wish)
                : [SelectMirageCacheChestId(wish, isFinalCache: false)];

            var usedSpots = new List<(int X, int Y)>(cacheIdsToSpawn.Count + 1) { (chainX, chainY) };
            for (int i = 0; i < cacheIdsToSpawn.Count; i++)
            {
                if (ResolveMirageChestWithFallback(cacheIdsToSpawn[i]) is not { } spec) continue;
                int angleSeed = (i * 120 + 30) % 360;
                var cachePos = FindSpacedMainMapCell(
                    spawner.Layout, chainX, chainY,
                    minDist: 5, maxDist: 10,
                    usedSpots, minAvoidDist: 5,
                    reach: null, angleSeed: angleSeed, minClearanceRadius: 1);
                usedSpots.Add(cachePos);

                uint cacheId = spawner.TakeObjectId();
                var cache = new MirageCacheNode
                {
                    ObjectId = cacheId,
                    ChestType = spec.ChestId,
                    X = cachePos.X,
                    Y = cachePos.Y,
                    IsFinalCache = allComplete && i == 0,
                };
                lock (run.Gate) { run.CachesById[cacheId] = cache; SaveRun(run); }

                await SpawnMirageCacheAsync(
                    spawner, cacheId, spec, cachePos.X, cachePos.Y,
                    $"Mirage reward cache #{i + 1} ({spec.ChestId})");
            }

            // P5.6 Special Encounters & Pinnacle Boss on final Astral Chain completion
            if (allComplete && wish is not null && inst is not null)
            {
                var rng = Game.AreaRng(spawner);
                var arrival = ResolveArrivalCell(spawner.Layout);
                var reach = ComputeReachable(spawner.Layout, arrival);
                byte level = run.AreaLevel > 0 ? run.AreaLevel : (byte)Math.Clamp(ResolveAreaLevel(spawner), 1, 100);

                if (cfg.EnableSpecialEncounters && wish.ExtraStats.ContainsKey(Stat.FaridunSpawnNamelessSeerOnBreakingChain))
                {
                    await SpawnNamelessSeerForRunAsync(spawner, inst, run, chainX, chainY, usedSpots, reach, rng);
                    lock (run.Gate)
                    {
                        if (run.SeerSpawned) usedSpots.Add((run.SeerX, run.SeerY));
                    }
                }

                if (cfg.EnableSpecialEncounters && wish.ExtraStats.ContainsKey(Stat.FaridunSpawnReflectingMistOnBreakingChain))
                {
                    await SpawnReflectingMistForRunAsync(spawner, inst, run, chainX, chainY, usedSpots, reach, rng);
                    lock (run.Gate)
                    {
                        if (run.ReflectingMistSpawned) usedSpots.Add((run.ReflectingMistX, run.ReflectingMistY));
                    }
                }

                if (wish.ExtraStats.ContainsKey(Stat.MapBossSpawnStandalonePinnacle))
                    await TrySpawnWishTerrorBossAsync(spawner, run, chainX, chainY, level, rng);
            }
        }

        // Remove the broken FaridunAstralChain + anchors (0x01a8 DestroyObject + 0x02bd RemoveObject) so the active chain
        // marker disappears cleanly from the minimap (after 1.7s shatter beat on live client, immediately in headless tests).
        void RemoveChainAndAnchors()
        {
            lock (run.Gate)
            {
                if (chain.Removed) return;
                chain.Removed = true;
            SaveRun(run);
            }
            RemoveMirageSharedObject(player, inst, chain.ChainObjectId, destroy: true, $"0x02bd remove shattered AstralChain 0x{chain.ChainObjectId:x}");
            for (int i = 0; i < allAnchorIds.Count; i++)
                RemoveMirageSharedObject(player, inst, allAnchorIds[i], destroy: true, $"0x02bd remove shattered AstralChainAnchor 0x{allAnchorIds[i]:x}");
        }

        if (player.HasClient && Program.GameLogicOrNull is not null)
        {
            _ = AreaFrames.Start(async () =>
            {
                try
                {
                    await Game.AreaDelay(player, ChainRemoveDelaySeconds);
                    if (_disposed != 0) return;
                    RemoveChainAndAnchors();
                }
                catch { /* ignore disconnect/area exit */ }
            });
        }
        else
        {
            RemoveChainAndAnchors();
        }

        await TellAsync(player, allComplete
            ? InGameText.L(
                $"Мираж завершён ({broken}/{total})! Появились тайники Миража.",
                $"Mirage complete ({broken}/{total})! Mirage reward caches have appeared.")
            : InGameText.L(
                $"Астральная цепь разрушена ({broken}/{total}) — появился тайник.",
                $"Astral Chain broken ({broken}/{total}) — a Mirage cache has appeared."));
    }

    static List<string> BuildFinalCacheChestIds(MirageWishDefinition? wish)
    {
        string primary = SelectMirageCacheChestId(wish, isFinalCache: true);
        string secondary = string.Equals(primary, DjinnJewelCacheGoldId, StringComparison.Ordinal)
            ? RewardCacheChestId
            : DjinnJewelCacheGoldId;
        string tertiary = string.Equals(primary, SmallChestGoldId, StringComparison.Ordinal)
            ? SmallChestId
            : SmallChestGoldId;
        return [primary, secondary, tertiary];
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
                still: () => Game.PlayerActionCurrent(player, current));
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
                still: () => Game.PlayerActionCurrent(player, action));
        }
        try
        {
            if (arrive > now) await Game.AreaDelay(player, arrive - now);
            if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
                return true;

            MirageWishDefinition? wish;
            byte areaLevel;
            lock (run.Gate)
            {
                if (cache.Opened) return true;
                cache.Opened = true;
            SaveRun(run);
                wish = run.Wish;
                areaLevel = run.AreaLevel > 0 ? run.AreaLevel : (byte)Math.Clamp(ResolveAreaLevel(player), 1, 100);
            }

            // Open the existing chest in place via S->C 0x01bd (native open clip, SoundEvents, ChestEffects,
            // nameplate hide, and AreaObjectRecords replay). Never re-send 0x02bb with the same entity ID.
            await ChestAnimations.Open(player, cache.ObjectId, openerId: player.Id);
            if (ResolveMirageChest(cache.ChestType) is { StateMachineIndex: >= 0, InitialStateMachine: { } initSm } spec
                && initSm.IndexOf("chest_opened") >= 0)
            {
                await Game.SendWorldRecord(
                    player, cache.ObjectId,
                    InstanceEntities.StateMachineUpdate(cache.ObjectId, (byte)spec.StateMachineIndex, initSm.Set("chest_opened", 1)),
                    $"0x02bc Mirage cache chest_opened=1 0x{cache.ObjectId:x}");
            }

            if (!GameEvents.AllowsLoot(player) || player.Instance is not { } instance) return true;

            var items = Game.ItemsFor(player);
            var rng = Game.AreaRng(player);
            var drops = BuildMirageCacheDrops(player, items, cfg, wish, areaLevel, cache.IsFinalCache, rng);

            // Route through native GameEvents.RunChestDrops so all Balance Studio / module chest hooks compose cleanly
            GameEvents.RunChestDrops(player, "league_chest", cache.ChestType, drops);
        ApplyCacheBudget(run, drops);

            var placed = new List<(uint Id, WorldItemObject Ground, string Label)>(drops.Count);
            for (int i = 0; i < drops.Count; i++)
            {
                var spot = FindNearbyWalkable(player.Layout, cache.X, cache.Y, rng.Next(-4, 5), rng.Next(-4, 5));
                var ground = new WorldItemObject(spot.X, spot.Y, drops[i].Item);
                uint dropId = instance.Ground.Add(ground, player, shared: true);
                if (dropId != 0)
                    placed.Add((dropId, ground, $"Mirage cache ({drops[i].Type.Name})"));
            }

            if (placed.Count > 0)
            {
                await ChestAnimations.DropAfterOpen(player, ChestAnimations.ChestDropDelaySeconds, async viewer =>
                {
                    for (int i = 0; i < placed.Count; i++)
                        await Game.SendGroundItem(viewer, placed[i].Id, placed[i].Ground, placed[i].Label, justDropped: true);
                });
            }
        }
        finally
        {
            await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null,
                still: () => Game.PlayerActionCurrent(player, action));
        }

        return true;
    }

    async Task<bool> HandleFountainUseAsync(Player player, MirageRunState run, MirageRestoredConfig cfg, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int fx, fy;
        byte areaLevel;
        bool goldWish;
        bool enhancedFountain;
        lock (run.Gate)
        {
            if (run.FountainUsed) return true;
            fx = run.FountainX;
            fy = run.FountainY;
            areaLevel = run.AreaLevel > 0 ? run.AreaLevel : (byte)Math.Clamp(ResolveAreaLevel(player), 1, 100);
            goldWish = string.Equals(run.Wish?.BonusCacheKind, "gold", StringComparison.Ordinal);
            enhancedFountain = run.EnhancedGoldFountain || run.Wish?.ExtraStats.ContainsKey(Stat.MapContainsGoldFountain) == true;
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
                still: () => Game.PlayerActionCurrent(player, action));
        }
        try
        {
            if (arrive > now) await Game.AreaDelay(player, arrive - now);
            if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
                return true;

            lock (run.Gate)
            {
                if (run.FountainUsed) return true;
                run.FountainUsed = true;
            SaveRun(run);
            }

            await UpdateMirageObjectStateAsync(
                player, run.FountainObjectId, FountainObjectId,
                new StateMachineData([0], 0, ["activated"]).Set("activated", 1),
                "Mirage Fountain shattered");

            if (!GameEvents.AllowsLoot(player) || player.Instance is not { } instance) return true;
            var items = Game.ItemsFor(player);
            var rng = Game.AreaRng(player);

            if (items.ById(ItemDrops.GoldId) is { Supported: true } goldType)
            {
                int piles = enhancedFountain ? 9 : (goldWish ? 7 : 4);
                double mult = cfg.RewardMultiplier * (enhancedFountain ? 2.5 : (goldWish ? 2.0 : 1.0));
                for (int i = 0; i < piles; i++)
                {
                    ushort amt = (ushort)Math.Clamp((int)Math.Round(rng.Next(areaLevel * 18, areaLevel * 36 + 1) * mult), 1, Math.Max(1, (int)goldType.MaxStack));
                    var gold = ItemCatalog.Create(goldType) with { StackSize = amt };
                    var spot = FindNearbyWalkable(player.Layout, fx, fy, rng.Next(-4, 5), rng.Next(-4, 5));
                    var ground = new WorldItemObject(spot.X, spot.Y, gold);
                    uint id = instance.Ground.Add(ground, player, shared: true);
                    if (id != 0)
                        await Game.SendGroundItem(player, id, ground, $"Fountain of Wealth ({amt} gold)", justDropped: true);
                }
            }

            if (enhancedFountain)
            {
                // Wish for Prosperity: unleash Opulent Volatiles around the Fountain of Wealth
                int volatileCount = rng.Next(3, 5);
                for (int v = 0; v < volatileCount; v++)
                {
                    var vSpot = FindNearbyWalkable(player.Layout, fx, fy, rng.Next(-6, 7), rng.Next(-6, 7));
                    uint vid = await TrySpawnSingleMonsterAsync(player, GoldenVolatileMonsterId, areaLevel, MonsterRarity.Normal, vSpot.X, vSpot.Y);
                    if (vid != 0)
                    {
                        RememberSpawn(run, vid, reborn: false);
                    }
                }
            }
        }
        finally
        {
            await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null,
                still: () => Game.PlayerActionCurrent(player, action));
        }
        return true;
    }

    async Task CheckProximityZarokhAnomaliesAsync(Player player)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0 || player.Instance is not { } instance)
            return;
        if (!TryBindSavedRun(instance, out var run)) return;

        var pos = player.Walk.Position(Game.AreaTime(player));
        long maxDistSq = (long)ZarokhAnomalyWakeRadius * ZarokhAnomalyWakeRadius;
        List<MirageZarokhAnomaly>? toWake = null;

        lock (run.Gate)
        {
            for (int i = 0; i < run.Anomalies.Count; i++)
            {
                var a = run.Anomalies[i];
                if (a.Awakened) continue;
                long dx = pos.X - a.X;
                long dy = pos.Y - a.Y;
                if (dx * dx + dy * dy <= maxDistSq)
                    (toWake ??= []).Add(a);
            }
        }

        if (toWake is null) return;
        var cfg = _state.Current.EffectiveMirageRestored;
        for (int i = 0; i < toWake.Count; i++)
            await WakeZarokhAnomalyAsync(player, run, toWake[i], cfg);
    }

    async Task WakeZarokhAnomalyAsync(Player player, MirageRunState run, MirageZarokhAnomaly anomaly, MirageRestoredConfig cfg)
    {
        if (player.Closed || player.LeavingArea || player.Instance is not { } instance) return;
        byte areaLevel;
        bool shouldPlayAudio;
        long nowMs = ClockMs?.Invoke() ?? Environment.TickCount64;

        lock (run.Gate)
        {
            if (anomaly.Awakened) return;
            anomaly.Awakened = true;
            if (anomaly.ObjectId == run.ZarokhObjectId)
                run.ZarokhActivated = true;
            areaLevel = run.AreaLevel > 0 ? run.AreaLevel : (byte)Math.Clamp(ResolveAreaLevel(player), 1, 100);
            shouldPlayAudio = !run.ZarokhAudioPlayed || (nowMs - run.LastZarokhAudioTick >= ZarokhAudioCooldownMs);
            if (shouldPlayAudio)
            {
                run.ZarokhAudioPlayed = true;
                run.LastZarokhAudioTick = nowMs;
            }
        }

        string triggeredCsv;
        lock (run.Gate)
            triggeredCsv = string.Join(",", run.Anomalies.Where(a => a.Awakened).Select(a => a.Index));
        instance.ContentState[ContentKeyRealmTriggered] = triggeredCsv;
        SaveRun(run);

        await UpdateMirageObjectStateAsync(
            player, anomaly.ObjectId, ZarokhSpawnerObjectId,
            new StateMachineData([0], 0, ["activated"]).Set("activated", 2),
            $"Mirage ZarokhSpawner #{anomaly.Index + 1} activated=2");

        if (shouldPlayAudio)
        {
            string audioId = ResolveTextAudioRow(AudioZarokhAnomalyId).HasValue
                ? AudioZarokhAnomalyId
                : AudioZarokhAnomalyFallbackId;
            var recipients = CollectInstancePlayers(player);
            for (int i = 0; i < recipients.Count; i++)
                await SendMirageTextAudioAsync(recipients[i], 0, ZarokhNpcId, audioId, "0x01c7 Zarokh anomaly wakes");
        }

        // Spawn validated FaridunWishZarokhMonsters1..3 pack from client.db (respecting Sigil of Navira Magic/Rare floor and tracking IDs for Kelari/Sigil drops)
        var rng = Game.AreaRng(player);
        string packId = ZarokhMonsterPackIds[rng.Next(ZarokhMonsterPackIds.Length)];
        var anomalyIds = new List<uint>(8);
        int spawned = await SpawnPackVarietiesAtAsync(
            player, packId, anomaly.X, anomaly.Y, areaLevel, packCount: rng.Next(4, 7), rng,
            raritySelector: (idx, r) => ComputeAnomalyMemberRarity(cfg, run, idx, r),
            spawnedIds: anomalyIds);
        if (spawned == 0)
            await SpawnGuardPackAsync(player, anomaly.X, anomaly.Y, areaLevel, ChainWardenId, packSize: 4, rng);
        if (anomalyIds.Count > 0)
        {
            lock (run.Gate)
            {
                for (int i = 0; i < anomalyIds.Count; i++)
                    run.AnomalyMonsterIds.Add(anomalyIds[i]);
                SaveRun(run);
            }
        }

        // Roll configurable chance (ZarokhCacheChancePct, default 50%) to leave a validated MinorCache{Bronze|Silver|Gold}* chest
        double cacheChance = Math.Clamp(cfg.ZarokhCacheChancePct / 100.0, 0.0, 1.0);
        if (cacheChance > 0.0 && (cacheChance >= 1.0 || rng.NextDouble() < cacheChance))
        {
            string chestId = PickRandomMinorCacheChestId(rng);
            if (ResolveMirageChestWithFallback(chestId) is { } spec)
            {
                var cachePos = FindNearbyWalkable(player.Layout, anomaly.X, anomaly.Y, 3, 3);
                uint cacheId = player.TakeObjectId();
                var cache = new MirageCacheNode
                {
                    ObjectId = cacheId,
                    ChestType = spec.ChestId,
                    X = cachePos.X,
                    Y = cachePos.Y,
                    IsFinalCache = false,
                };
                lock (run.Gate) { run.CachesById[cacheId] = cache; SaveRun(run); }
                await SpawnMirageCacheAsync(
                    player, cacheId, spec, cachePos.X, cachePos.Y,
                    $"Mirage Zarokh cache ({spec.ChestId})");
            }
        }
    }

    async Task<bool> HandleZarokhSpawnerUseAsync(Player player, MirageRunState run, MirageZarokhAnomaly anomaly, InstanceTransfer.UseSkillOnObject use, double requestedAt)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return true;
        int zx = anomaly.X, zy = anomaly.Y;
        lock (run.Gate)
        {
            if (anomaly.Awakened) return true;
        }

        if (!Game.TryBeginObjectWalk(player, requestedAt, zx, zy, ObjectInteractReach, out var walk))
            return true;
        var (action, now, here, _, arrive) = walk;
        if (!use.Started)
        {
            await Game.SendWorldRecord(
                player, player.Id,
                InstanceProtocol.ActionStarted(player.Id, here.X, here.Y, zx, zy, use.SkillId, use.Sequence, use.Flags, targetObjectId: anomaly.ObjectId),
                null,
                still: () => Game.PlayerActionCurrent(player, action));
        }
        try
        {
            if (arrive > now) await Game.AreaDelay(player, arrive - now);
            if (!Game.PlayerActionCurrent(player, action) || player.Closed || player.LeavingArea || player.PlayerLife == 0)
                return true;

            await WakeZarokhAnomalyAsync(player, run, anomaly, _state.Current.EffectiveMirageRestored);
        }
        finally
        {
            await Game.SendWorldRecord(player, player.Id, InstanceProtocol.ActionEnded(player.Id), null,
                still: () => Game.PlayerActionCurrent(player, action));
        }
        return true;
    }

    // ---- Mirage Drops (Monsters + Caches + The Black Barya + 10 Afarud/Maraketh Uniques) ----

    public static bool IsAfarudUniqueSourceVariety(string? varietyId)
    {
        if (string.IsNullOrEmpty(varietyId)) return false;
        return string.Equals(varietyId, AfarudShieldbearerId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(varietyId, AfarudBladedancerId, StringComparison.OrdinalIgnoreCase)
            || varietyId.Contains("FaridunHumanShield", StringComparison.OrdinalIgnoreCase)
            || varietyId.Contains("FaridunHumanDaggers", StringComparison.OrdinalIgnoreCase)
            || varietyId.Contains("Exile", StringComparison.OrdinalIgnoreCase) && varietyId.Contains("Faridun", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsRestoredMarakethUniqueSourceVariety(string? varietyId)
    {
        if (string.IsNullOrEmpty(varietyId)) return false;
        return string.Equals(varietyId, ChainWardenId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(varietyId, WildBossId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(varietyId, ZarokhBladesoulId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(varietyId, ZarokhWarlockId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(varietyId, ZarokhAstralInstrumentId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(varietyId, AstralAcolyteId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(varietyId, AstralLichId, StringComparison.OrdinalIgnoreCase)
            || varietyId.Contains("Astral", StringComparison.OrdinalIgnoreCase);
    }

    public static double ComputeAfarudUniqueBaseChance(MonsterRarity rarity, bool isRidan) =>
        isRidan
            ? 0.50
            : rarity switch
            {
                MonsterRarity.Unique => 0.25,
                MonsterRarity.Rare => 0.03,
                MonsterRarity.Magic => 0.006,
                _ => 0.002,
            };

    public static ItemDrops.Drop? TryRollCanonicalMirageUnique(
        ItemCatalog items,
        UniqueCatalog? uniques,
        bool restoredMarakethPool,
        byte ilvl,
        Random rng)
    {
        if (uniques is null) return null;
        var names = restoredMarakethPool ? RestoredMarakethUniqueNames : AfarudUniqueNames;
        int start = rng.Next(names.Length);
        for (int offset = 0; offset < names.Length; offset++)
        {
            string uniqueName = names[(start + offset) % names.Length];
            if (uniques.Find(uniqueName) is not { } def) continue;
            if (items.ById(def.BaseTypeId) is not { Supported: true } baseType) continue;
            if (uniques.Create(def with { ItemLevel = ilvl }, rng) is not { } created) continue;
            return new ItemDrops.Drop(created, baseType);
        }
        return null;
    }

    void HandleMirageMonsterDrops(DropRoll roll, MirageRestoredConfig cfg)
    {
        var player = roll.Player;
        var items = Game.ItemsFor(player);
        var uniques = Game.UniquesFor(player);
        var rolls = Game.RollsFor(player);
        var itemDrops = Game.DropsFor(player);
        var rng = Game.AreaRng(player);
        byte ilvl = (byte)Math.Clamp(roll.Monster.Level > 0 ? roll.Monster.Level : ResolveAreaLevel(player), 1, 100);

        string varietyId = roll.Monster.VarietyId ?? "";
        bool isFaridunBoss = string.Equals(varietyId, WildBossId, StringComparison.OrdinalIgnoreCase);
        bool isUnique = roll.Monster.Rarity == MonsterRarity.Unique;
        bool isRare = roll.Monster.Rarity == MonsterRarity.Rare;
        bool canDropAfarud = cfg.AfarudUniqueDropMultiplier > 0.0 && IsAfarudUniqueSourceVariety(varietyId);
        bool canDropRestored = cfg.AfarudUniqueDropMultiplier > 0.0 && IsRestoredMarakethUniqueSourceVariety(varietyId);

        MirageRunState? activeRun = null;
        bool ridanEmpowered = false;
        if (player.Instance is { } dropInst && TryBindSavedRun(dropInst, out var foundRun))
        {
            activeRun = foundRun;
            lock (foundRun.Gate)
                ridanEmpowered = foundRun.RidanEmpoweredByWish || foundRun.Wish?.ExtraStats.ContainsKey(Stat.MapContainsFaridunMiniboss) == true;
        }

        if (!isUnique && !isRare && !canDropAfarud && !canDropRestored && activeRun is null) return;

        roll.AddPlacing(drops =>
        {
            if (_disposed != 0 || roll.Cancel || roll.Quantity <= 0) return;

            // P5.6 Wishes 2.0 drop transformations (Quality Gems, Scroll->Currency, Jewellery->Jewels, +100% Maps, Opulent Volatiles, Sigil Anomaly Gold/Coins)
            if (activeRun is not null)
                ApplyWishDropTransformationsAndSigilDrops(roll, activeRun, cfg, items, rolls, uniques, itemDrops, ilvl, rng, drops);

            // Roll 5 canonical Afarud uniques from Afarud packs/monsters inside Mirage
            if (canDropAfarud)
            {
                double chance = Math.Clamp(
                    ComputeAfarudUniqueBaseChance(roll.Monster.Rarity, isRidan: false) * cfg.AfarudUniqueDropMultiplier * cfg.RewardMultiplier,
                    0.0, 1.0);
                if (chance >= 1.0 || rng.NextDouble() < chance)
                {
                    if (TryRollCanonicalMirageUnique(items, uniques, restoredMarakethPool: false, ilvl, rng) is { } drop)
                        drops.Add(drop);
                }
            }

            // Miniboss Ridan: elevated Restored Maraketh unique + signature Coin of Skill/Restoration/Desecration drops
            if (isFaridunBoss)
            {
                RollRidanMinibossDrops(items, uniques, cfg, ridanEmpowered, ilvl, rng, drops);
            }
            else if (canDropRestored)
            {
                // Roll 5 canonical Restored Maraketh uniques from Astral monsters / Chain Wardens
                double chance = Math.Clamp(
                    ComputeAfarudUniqueBaseChance(roll.Monster.Rarity, isRidan: false) * cfg.AfarudUniqueDropMultiplier * cfg.RewardMultiplier,
                    0.0, 1.0);
                if (chance >= 1.0 || rng.NextDouble() < chance)
                {
                    if (TryRollCanonicalMirageUnique(items, uniques, restoredMarakethPool: true, ilvl, rng) is { } drop)
                        drops.Add(drop);
                }
            }

            if (!isUnique && !isRare) return;

            // Roll Mirage currency drops on Rare/Unique monsters inside Mirage
            RollMirageBonusCurrencyDrops(items, cfg, ilvl, rng, drops, isBossOrCache: isUnique);

            // Roll The Black Barya (Saresh boss key) on Mirage Unique Boss / WildBoss (deduped per kill)
            if (isUnique && cfg.BlackBaryaDropChancePct > 0.0
                && items.ById(BlackBaryaId) is { Supported: true } keyType)
            {
                bool eligibleForBossKey = roll.Context?.IsBoss == true || LootBalanceHooks.MirageBoss(varietyId, player.Instance) is not null;
                if (!eligibleForBossKey) return;
                if (player.Instance is not { } bossInstance || !ReserveBossRoll(bossInstance, roll.Monster.ObjectId))
                    return;

                if (activeRun is not null)
                {
                    lock (activeRun.Gate)
                    {
                        if (activeRun.BossKeyRolledOnBoss) return;
                        activeRun.BossKeyRolledOnBoss = true;
                    SaveRun(activeRun);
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

        // 1. Wish-specific reward guarantee on final cache (Coins, Scarabs, Stacked Decks, Jewels, Maps, Unique Maps, Astrolabes, Gold, Fishing Rod)
        if (isFinalCache && wish is not null)
        {
            var rollsCatalog = player is not null ? Game.RollsFor(player) : null;
            var uniquesCatalog = player is not null ? Game.UniquesFor(player) : Game.Uniques;
            var dropsCatalog = player is not null ? Game.DropsFor(player) : null;
            AddWishSpecificCacheDrops(player, items, rollsCatalog, uniquesCatalog, dropsCatalog, cfg, wish, areaLevel, rng, drops);
            foreach (var reward in drops) ItemDropPipeline.Protect(reward.Item);
        }

        // 2. Roll active Mirage currencies (5 Wish Coins, Djinn-Touched Vaal Orb, Crystallised Rancour, Astrolabes)
        RollCacheBonus(items, cfg, areaLevel, rng, drops, isFinalCache ? 3 : 2);

        // 3. Roll Restored Maraketh unique on final Mirage reward caches (when AfarudUniqueDropMultiplier > 0)
        if (isFinalCache && cfg.AfarudUniqueDropMultiplier > 0.0)
        {
            UniqueCatalog? uniques = player is not null ? Game.UniquesFor(player) : Game.Uniques;
            double marakethChance = Math.Clamp(0.18 * cfg.AfarudUniqueDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
            if (marakethChance >= 1.0 || rng.NextDouble() < marakethChance)
            {
                if (TryRollCanonicalMirageUnique(items, uniques, restoredMarakethPool: true, areaLevel, rng) is { } uDrop)
                    drops.Add(uDrop);
            }
        }

        // 4. Roll The Black Barya (Saresh boss key) from Mirage caches (full chance on final cache, 35% of base on side caches)
        if (cfg.BlackBaryaDropChancePct > 0.0 && items.ById(BlackBaryaId) is { Supported: true } keyType)
        {
            double mult = isFinalCache ? 1.0 : 0.35;
            double chance = Math.Clamp(cfg.BlackBaryaDropChancePct * mult / 100.0, 0.0, 1.0);
            if (chance >= 1.0 || rng.NextDouble() < chance)
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(keyType) with { ItemLevel = areaLevel }, keyType));
        }

        // 5. Fallback standard currency if cache would otherwise be empty
        if (drops.Count == 0 && player is not null)
        {
            if (Game.DropsFor(player).CurrencyDrop(areaLevel, rng, excludeScrolls: true) is { } cur)
                drops.Add(cur);
        }
        foreach (var d in drops)
            if (Progression(d) || d.Item.Rarity == ItemRarity.Unique) ItemDropPipeline.ProtectProgress(d.Item);
        return drops;
    }

    public static void RollMirageBonusCurrencyDrops(
        ItemCatalog items,
        MirageRestoredConfig cfg,
        byte ilvl,
        Random rng,
        List<ItemDrops.Drop> drops,
        bool isBossOrCache, bool scaleChance = true)
    {
        double baseScale = (isBossOrCache ? 1.0 : 0.15) * (scaleChance ? cfg.RewardMultiplier : 1.0);

        // 5 CurrencyWish* coins
        double coinChance = Math.Clamp(0.28 * baseScale * cfg.WishCoinsDropMultiplier, 0.0, 1.0);
        if (coinChance > 0.0 && rng.NextDouble() < coinChance)
        {
            if (PickWeightedWishCoin(items, rng) is { } coinType)
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(coinType) with { ItemLevel = ilvl }, coinType));
        }

        // Djinn-Touched Vaal Orb (CurrencyMoreCorrupt)
        double vaalChance = Math.Clamp(0.14 * baseScale * cfg.DjinnVaalOrbDropMultiplier, 0.0, 1.0);
        if (vaalChance > 0.0 && rng.NextDouble() < vaalChance
            && items.ById(DjinnVaalOrbId) is { Supported: true } vaalType)
        {
            drops.Add(new ItemDrops.Drop(ItemCatalog.Create(vaalType) with { ItemLevel = ilvl }, vaalType));
        }

        // Crystallised Rancour (HarvestSeedFaridun)
        double seedChance = Math.Clamp(0.16 * baseScale * cfg.HarvestSeedDropMultiplier, 0.0, 1.0);
        if (seedChance > 0.0 && rng.NextDouble() < seedChance
            && items.ById(HarvestSeedFaridunId) is { Supported: true } seedType)
        {
            drops.Add(new ItemDrops.Drop(ItemCatalog.Create(seedType) with { ItemLevel = ilvl }, seedType));
        }

        // Astrolabes (mirage_astrolabes, 11 types)
        double astroChance = Math.Clamp(0.12 * baseScale * cfg.AstrolabeDropMultiplier, 0.0, 1.0);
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

    async Task HandleWishCoinUseAsync(CurrencyUseContext ctx, BalanceSnapshot snapshot, bool repeatable)
    {
        var cfg = snapshot.EffectiveMirageRestored;
        var items = Game.ItemsFor(ctx.Player);
        var uniques = Game.UniquesFor(ctx.Player);
        var rolls = Game.RollsFor(ctx.Player);
        var supports = Game.Supports;

        var applied = TryApplyWishCoin(items, uniques, rolls, supports, ctx.Currency, ctx.Target, cfg, ctx.Random,
            repeatable, ctx.Player);
        if (!applied.Ok || applied.Result is null)
        {
            ctx.Refusal = applied.RefusalReason ?? "invalid_target";
            ctx.ErrorCode = applied.ErrorCode ?? LabEnchantOrbEngine.ItemErrorWrongBaseType;
            if (!ctx.Preview)
                await NotifyWishCoinRefusalAsync(ctx.Player, applied.RefusalReason ?? "invalid_target", cfg);
            return;
        }

        if (repeatable)
        {
            // Gateway has already checked FirstCurrencyRefusal and owns payment. No await before it commits.
            ctx.Result = applied.Result;
            if (!ReferenceEquals(snapshot, _state.Current) || _disposed != 0 || StaleSkillPreview(ctx, applied.Result)
                || !ctx.Preview && !ClaimCoinTarget(ctx.Target, ctx))
            {
                ctx.Result = null;
                ctx.Refusal = "skill_coin_changed";
                ctx.ErrorCode = LabEnchantOrbEngine.ItemErrorWrongBaseType;
                return;
            }
            return;
        }
        ctx.Result = applied.Result;
        if (!ctx.Preview && !string.IsNullOrEmpty(applied.Detail))
        {
            await TellAsync(ctx.Player, applied.Detail);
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
        Random rng,
        bool repeatable = false,
        Player? player = null)
    {
        if (catalog.ByHash(currency.TypeHash) is not { Supported: true } coinType)
            return new(false, null, null, null, "unknown_coin", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (target.Mirrored)
            return new(false, null, coinType.Id, null, "mirrored", InstanceItems.ItemErrorItemMirrored);

        int colour = SkillCoinColour(coinType.Id);
        if (target.Corrupted && !(repeatable && colour > 0))
            return new(false, null, coinType.Id, null, "corrupted", InstanceItems.ItemErrorTargetCorrupted);
        if (colour > 0 && (!SpendableCoin(currency) || target.MercenaryLocked || target.Vestigial ||
            target.Stolen || target.Reservation != null))
            return new(false, null, coinType.Id, null, "locked", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (target.StackSize > 1)
            return new(false, null, coinType.Id, null, "wrong_base_type", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (colour != 0) return ApplySupportGemCoin(catalog, supports, target, colour, coinType.Id, cfg, rng, repeatable, player);
        return coinType.Id switch
        {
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
        Random rng,
        bool repeatable,
        Player? player)
    {
        if (catalog.ByHash(target.TypeHash) is not { Supported: true } targetType
            || catalog.Gem(targetType) is not { IsSupport: false } gem)
            return new(false, null, coinId, null, "not_active_skill_gem", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (gem.IsVaal || gem.IsAwakened)
            return new(false, null, coinId, null, "cannot_imbue_vaal_or_awakened", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        if (target.SupportGemIndex > 0 && !repeatable)
            return new(false, null, coinId, null, "already_imbued", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        int gemLevel = catalog.GemLevel(target);
        if (gemLevel < cfg.MinGemLevelForWishCoin)
            return new(false, null, coinId, null, "gem_level_too_low", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        var variant = gem.Variant(target.GemVariant);
        var activeEffect = supports?.Of(variant.Effect);
        if (activeEffect is not { CannotBeSupported: false } || supports is null)
            return new(false, null, coinId, null, "cannot_be_supported", LabEnchantOrbEngine.ItemErrorWrongBaseType);

        var pool = CompatibleSkillSupports(catalog, supports, variant.Effect, requiredColour, target.SupportGemIndex, player, gemLevel);
        if (pool.Count == 0)
            return new(false, null, coinId, null, "no_compatible_support", LabEnchantOrbEngine.ItemErrorFailedToGenerateMod);

        var chosen = pool[rng.Next(pool.Count)];
        var updated = target with
        {
            Corrupted = target.Corrupted || !repeatable,
            SupportGemIndex = (ushort)chosen.Index,
        };
        if (repeatable) updated = ItemRolls.ClearForesee(updated);
        string detail = repeatable
            ? InGameText.L($"Камень {targetType.Name} получил поддержку ур. 1 «{chosen.Name}».",
                $"{targetType.Name} imbued with Level 1 {chosen.Name}.")
            : InGameText.L($"Камень {targetType.Name} осквернён и наделён поддержкой ур. 1 «{chosen.Name}».",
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
            "skill_coin_changed" => InGameText.L(ru, "Изменился камень, монета или режим. Монета не списана.", "Gem, coin or mode changed. No coin was spent."),
            "blocked" => InGameText.L(ru, "Применение этой монеты заблокировано.", "This currency use is blocked."),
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
            if (player.Instance is { } inst && TryBindSavedRun(inst, out var run))
            {
                await ReturnFromMirageAsync(player, run);
                return;
            }
            if (IsRecreatedMirage(player))
            {
                await ReturnFromMirageAsync(player, null);
                return;
            }
            await TellAsync(player, InGameText.L(
                "Вы не находитесь внутри Миража.",
                "You are not currently inside a Mirage."));
            return;
        }

        if (!cfg.Enabled)
        {
            await TellAsync(player, InGameText.L(
                "Модуль «Восстановленный Мираж (Faridun)» выключен в настройках Balance Studio (Контент → Мираж).",
                "Restored Mirage (Faridun) is disabled in Balance Studio (Content -> Mirage)."));
            return;
        }

        if (sub == "spawn")
        {
            if (!isAdmin)
            {
                await TellAsync(player, InGameText.L("Команда /bs_mirage spawn доступна только администраторам.", "/bs_mirage spawn is restricted to admins."));
                return;
            }
            if (player.Instance is not { } inst || IsRecreatedMirage(player))
            {
                await TellAsync(player, InGameText.L("Нельзя заспавнить Мираж внутри уже воссозданного Миража.", "Cannot spawn Mirage inside an already-recreated Mirage."));
                return;
            }
            var st = _sourceEncounters.GetOrCreateValue(inst);
            var here = Program.PlayerOf(player).Position;
            bool[]? localReach = player.Layout.InFeatureArea(here.X, here.Y) ? null : ComputeReachable(player.Layout, here);
            var pos = FindSpacedMainMapCell(player.Layout, here.X, here.Y, minDist: 4, maxDist: 16, [here], minAvoidDist: 3, localReach, 0, minClearanceRadius: 3);
            byte lvl = (byte)Math.Clamp(ResolveAreaLevel(player), 68, 100);
            await PlaceSourceEncounterAtAsync(player, inst, st, cfg, pos.X, pos.Y, lvl, Random.Shared, announce: true, reach: localReach);
            return;
        }

        if (sub == "enter")
        {
            if (player.Instance is { } inst && _sourceEncounters.TryGetValue(inst, out var st) && st.Spawned)
            {
                await TryEnterMirageAsync(player, st, cfg);
                return;
            }
            await TellAsync(player, InGameText.L("На этой карте нет активного портала Миража.", "No active Mirage portal on this map."));
            return;
        }

        if (sub == "wish" && args.Length >= 2 && int.TryParse(args[1], out int wishNum)
            || int.TryParse(sub, out wishNum))
        {
            if (player.Instance is { } inst && _sourceEncounters.TryGetValue(inst, out var st) && st.Spawned)
            {
                if (!await HandleSelectWishAsync(player, st, wishNum - 1, closeNpcDialogue: false))
                {
                    await TellAsync(player, InGameText.L(
                        $"Укажите номер желания от 1 до {st.OfferedWishes.Count}.",
                        $"Choose a wish number from 1 to {st.OfferedWishes.Count}."));
                }
                return;
            }
            await TellAsync(player, InGameText.L("На этой карте нет активной Варашты.", "No active Varashta encounter on this map."));
            return;
        }

        // Default: status
        bool ru = InGameText.IsRu;
        (int X, int Y)? playerPos = Program.GameLogicOrNull is not null ? Program.PlayerOf(player).Position : null;
        if (player.Instance is { } curInst && TryBindSavedRun(curInst, out var activeRun))
        {
            await TellAsync(player, FormatMirageRunStatus(activeRun, playerPos, ru));
            return;
        }

        if (player.Instance is { } srcInst && _sourceEncounters.TryGetValue(srcInst, out var srcSt))
        {
            await TellAsync(player, FormatSourceStatus(srcSt, cfg, playerPos, ru));
            return;
        }

        await TellAsync(player, FormatUnrolledStatus(player.Layout.Id ?? "", cfg, ru));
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
            await ReplySareshAsync(player, commands, BuildSareshDisabledReply(InGameText.IsRu));
            return;
        }

        if (player.PlayerLife == 0)
        {
            await ReplySareshAsync(player, commands, InGameText.L(
                "Нельзя открыть порталы к Saresh (The Black Barya), пока персонаж мёртв — ключ не потрачен.",
                "Cannot open Saresh (The Black Barya) portals while dead — your key was not consumed."));
            return;
        }

        bool handled;
        try
        {
            handled = await GameEvents.RequestMapDeviceActivation(player, BlackBaryaActivationArgs);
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
                "Could not activate the Map Device for The Black Barya — make sure you are at a Map Device; your key was not consumed."));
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

        await SendChatLineAsync(player, BuildMapDeviceSareshHint(InGameText.IsRu));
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
            await sink(player, formatted);
        if (commands is not null)
            await commands.Reply(formatted);
        else
            await SendPacketAsync(player, InstanceChat.ChatLine(formatted), $"0x0017 chat line \"{formatted}\"");
    }

    async Task SendChatLineAsync(Player player, string text)
    {
        string formatted = "[Mirage] " + text;
        if (TellSink is { } sink)
            await sink(player, formatted);
        await SendPacketAsync(player, InstanceChat.ChatLine(formatted), $"0x0017 chat line \"{formatted}\"");
    }

    internal static string FormatMirageRunStatus(MirageRunState activeRun, (int X, int Y)? playerPos, bool ru)
    {
        string wName;
        MirageDjinnSigil sigil;
        int broken, total, rx, ry;
        lock (activeRun.Gate)
        {
            wName = ru ? activeRun.Wish?.NameRu ?? "—" : activeRun.Wish?.NameEn ?? "—";
            sigil = activeRun.EffectiveSigil;
            broken = activeRun.BrokenChains;
            total = Math.Max(1, activeRun.TotalChains);
            rx = activeRun.ReturnPortalX;
            ry = activeRun.ReturnPortalY;
        }
        var sigilInfo = GetSigilInfo(sigil);
        string sigilPart = sigilInfo is null ? "" : (ru ? $" · {sigilInfo.NameRu}" : $" · {sigilInfo.NameEn}");
        string retLoc = FormatTargetLocation(playerPos, rx, ry, ru);
        return InGameText.L(ru,
            $"Мираж активен · Желание: {wName}{sigilPart} · Цепи: {broken}/{total} · Портал возврата: {retLoc} · Выход: /bs_mirage leave",
            $"Inside Mirage · Wish: {wName}{sigilPart} · Chains: {broken}/{total} · Return portal: {retLoc} · Exit: /bs_mirage leave");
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
        long now = ClockMs?.Invoke() ?? Environment.TickCount64;
        var st = _clickDebounce.GetOrCreateValue(player);
        lock (st)
        {
            long elapsed = now - st.LastObjectTick;
            if (!initialPress && st.HasObjectTick && st.LastObjectId == targetId && elapsed >= 0 && elapsed < RepeatClickDebounceMs)
                return true;
            st.LastObjectId = targetId;
            st.LastObjectTick = now;
            st.HasObjectTick = true;
            return false;
        }
    }

    bool IsOnPortalCooldown(Player player)
    {
        long now = ClockMs?.Invoke() ?? Environment.TickCount64;
        var st = _clickDebounce.GetOrCreateValue(player);
        lock (st)
        {
            long elapsed = now - st.LastPortalTick;
            return st.HasPortalTick && elapsed >= 0 && elapsed < PortalTransferCooldownMs;
        }
    }

    bool TryConsumePortalCooldown(Player player)
    {
        long now = ClockMs?.Invoke() ?? Environment.TickCount64;
        var st = _clickDebounce.GetOrCreateValue(player);
        lock (st)
        {
            long elapsed = now - st.LastPortalTick;
            if (st.HasPortalTick && elapsed >= 0 && elapsed < PortalTransferCooldownMs)
                return false;
            st.HasPortalTick = true;
            st.LastPortalTick = now;
            return true;
        }
    }

    bool TryConsumeReminderCooldown(Player player)
    {
        long now = ClockMs?.Invoke() ?? Environment.TickCount64;
        var st = _clickDebounce.GetOrCreateValue(player);
        lock (st)
        {
            long elapsed = now - st.LastReminderTick;
            if (st.HasReminderTick && elapsed >= 0 && elapsed < ReminderCooldownMs)
                return false;
            st.HasReminderTick = true;
            st.LastReminderTick = now;
            return true;
        }
    }

    async Task SendFallbackDialogueHintAsync(Player player, IReadOnlyList<MirageWishDefinition> list)
    {
        if (list.Count == 0) return;
        bool ru = InGameText.IsRu;
        var parts = list.Select((w, i) => $"{i + 1}. {(ru ? w.NameRu : w.NameEn)}");
        string msg = (ru ? "Выберите желание командой /bs_mirage N. " : "Choose a wish with /bs_mirage N. ") + string.Join(" · ", parts);
        await TellAsync(player, msg);
    }

    async Task SendPacketAsync(Player player, byte[] bytes, string? log)
    {
        if (PacketSink is { } sink)
            await sink(player, bytes, log);
        await Program.Send(player, bytes, log);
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

        var miscBeamRows = new Dictionary<string, ushort>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("MiscBeams") is { } beamTable)
        {
            foreach (var row in beamTable)
            {
                if (row.Index >= 0 && row.Index <= ushort.MaxValue && row.TextOrNull("Id") is { Length: > 0 } id)
                    miscBeamRows[id] = (ushort)row.Index;
            }
        }

        var envRows = new Dictionary<string, ushort>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("Environments") is { } envTable)
        {
            foreach (var row in envTable)
            {
                if (row.Index >= 0 && row.Index <= ushort.MaxValue && row.TextOrNull("Id") is { Length: > 0 } id)
                    envRows[id] = (ushort)row.Index;
            }
        }

        var npcRows = new Dictionary<string, ushort>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("NPCs") is { } npcTable)
        {
            foreach (var row in npcTable)
            {
                if (row.Index >= 0 && row.Index <= ushort.MaxValue && row.TextOrNull("Id") is { Length: > 0 } id)
                    npcRows[id] = (ushort)row.Index;
            }
        }

        var textAudioRows = new Dictionary<string, ushort>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("NPCTextAudio") is { } audioTable)
        {
            foreach (var row in audioTable)
            {
                if (row.Index >= 0 && row.Index <= ushort.MaxValue && row.TextOrNull("Id") is { Length: > 0 } id)
                    textAudioRows[id] = (ushort)row.Index;
            }
        }

        var miscAnimatedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (ClientTables.TableOrNull("MiscAnimated") is { } animTable)
        {
            foreach (var row in animTable)
            {
                if (row.TextOrNull("AOFile") is { Length: > 0 } ao)
                    miscAnimatedPaths.Add(ao);
            }
        }

        var grantedEffectIds = new HashSet<string>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("GrantedEffects") is { } geTable)
        {
            foreach (var row in geTable)
            {
                if (row.TextOrNull("Id") is { Length: > 0 } id)
                    grantedEffectIds.Add(id);
            }
        }

        var portalVariations = new HashSet<ushort>();
        if (ClientTables.TableOrNull("MicrotransactionPortalVariations") is { } pvTable)
        {
            foreach (var row in pvTable)
            {
                int idx = row.IntOrNull("Index") ?? -1;
                if (idx >= 0 && idx <= ushort.MaxValue)
                    portalVariations.Add((ushort)idx);
            }
        }

        var packMembers = new Dictionary<string, (string VarietyId, int Weight)[]>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("MonsterPacks") is { } mpTable
            && ClientTables.TableOrNull("MonsterPackEntries") is { } mpeTable
            && ClientTables.TableOrNull("MonsterVarieties") is { } mvTable)
        {
            var packIdByRow = new Dictionary<int, string>();
            foreach (var row in mpTable)
            {
                if (row.TextOrNull("Id") is { Length: > 0 } id
                    && (id.StartsWith("Faridun", StringComparison.OrdinalIgnoreCase)
                        || id.StartsWith("AtlasUber", StringComparison.OrdinalIgnoreCase)
                        || id.StartsWith("AllFlame", StringComparison.OrdinalIgnoreCase)))
                    packIdByRow[row.Index] = id;
            }
            var varietyIdByRow = new Dictionary<int, string>();
            foreach (var row in mvTable)
            {
                if (row.TextOrNull("Id") is { Length: > 0 } id)
                    varietyIdByRow[row.Index] = id;
            }
            var grouped = new Dictionary<string, List<(string VarietyId, int Weight)>>(StringComparer.Ordinal);
            foreach (var row in mpeTable)
            {
                int mpKey = row.IntOrNull("MonsterPacksKey") ?? -1;
                if (!packIdByRow.TryGetValue(mpKey, out var packId)) continue;
                int mvKey = row.IntOrNull("MonsterVarietiesKey") ?? -1;
                if (!varietyIdByRow.TryGetValue(mvKey, out var varId)) continue;
                int weight = Math.Max(1, row.IntOrNull("Weight") ?? 1);
                if (!grouped.TryGetValue(packId, out var list)) grouped[packId] = list = [];
                list.Add((varId, weight));
            }
            foreach (var (packId, list) in grouped)
                packMembers[packId] = list.ToArray();
        }

        var townAndHideouts = new HashSet<ushort>();
        if (ClientTables.TableOrNull("WorldAreas") is { } waTable)
        {
            foreach (var row in waTable)
            {
                bool isTown = row.BoolOrNull("IsTown") == true;
                bool isHideout = row.BoolOrNull("IsHideout") == true;
                if (!isTown && !isHideout) continue;
                int h16 = row.IntOrNull("HASH16") ?? 0;
                if (h16 > 0 && h16 <= ushort.MaxValue)
                    townAndHideouts.Add((ushort)h16);
            }
        }

        var rulesetRows = new Dictionary<string, byte>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("Rulesets") is { } rsTable)
        {
            foreach (var row in rsTable)
            {
                if (row.Index >= 0 && row.Index <= byte.MaxValue && row.TextOrNull("Id") is { Length: > 0 } id)
                    rulesetRows[id] = (byte)row.Index;
            }
        }

        var wishSigilById = new Dictionary<string, int>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("FaridunWishes") is { } fwTable)
        {
            foreach (var row in fwTable)
            {
                if (row.TextOrNull("Id") is { Length: > 0 } id)
                    wishSigilById[id] = row.IntOrNull("__col13") ?? 0;
            }
        }

        var buffTemplateIds = new HashSet<string>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("BuffTemplates") is { } btTable)
        {
            foreach (var row in btTable)
            {
                if (row.TextOrNull("Id") is { Length: > 0 } id)
                    buffTemplateIds.Add(id);
            }
        }

        var groundEffectTypeIds = new HashSet<string>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("GroundEffectTypes") is { } getTable)
        {
            foreach (var row in getTable)
            {
                if (row.TextOrNull("Id") is { Length: > 0 } id)
                    groundEffectTypeIds.Add(id);
            }
        }

        var clientStringIds = new HashSet<string>(StringComparer.Ordinal);
        if (ClientTables.TableOrNull("ClientStrings") is { } csTable)
        {
            foreach (var row in csTable)
            {
                if (row.TextOrNull("Id") is { Length: > 0 } id)
                    clientStringIds.Add(id);
            }
        }

        var seerTalkRows = new HashSet<int>();
        if (ClientTables.TableOrNull("NPCTalk") is { } talkTable)
        {
            var seerNpcRows = new HashSet<int>();
            if (npcRows.TryGetValue(NamelessSeerPrimaryId, out ushort r1)) seerNpcRows.Add(r1);
            if (npcRows.TryGetValue(NamelessSeerFallbackId, out ushort r2)) seerNpcRows.Add(r2);
            foreach (var row in talkTable)
            {
                int npcKey = row.IntOrNull("NPCKey") ?? -1;
                string? opt = row.TextOrNull("DialogueOption");
                if (seerNpcRows.Contains(npcKey) && string.Equals(opt, "Choose Gift", StringComparison.OrdinalIgnoreCase))
                    seerTalkRows.Add(row.Index);
            }
        }

        StateMachineData? mistSm = null;
        if (ClientTables.TableOrNull("object_types") is { Count: > 0 } otTable && otTable.First("type", ReflectingMistObjectId) is { } mistOtRow)
            mistSm = ObjectTypes.StateMachine(mistOtRow, ObjectTypes.SharedStates());

        var built = new ClientRegisterCache(
            key,
            miscPaths,
            chestRows,
            new ConcurrentDictionary<string, MirageChestSpec?>(StringComparer.Ordinal),
            miscBeamRows,
            envRows,
            npcRows,
            textAudioRows,
            miscAnimatedPaths,
            grantedEffectIds,
            portalVariations,
            packMembers,
            townAndHideouts,
            rulesetRows,
            wishSigilById,
            buffTemplateIds,
            groundEffectTypeIds,
            clientStringIds,
            seerTalkRows,
            mistSm);
        _registerCache = built;
        return built;
    }

    public static bool IsClientRegisteredMiscObject(string objectType) =>
        !string.IsNullOrEmpty(objectType) && GetRegisterCache().MiscObjectPaths.Contains(objectType);

    public static ushort? ResolveMirageEnvironmentRow() =>
        GetRegisterCache().EnvironmentRows.TryGetValue(MirageEnvironmentId, out ushort row) ? row : null;

    public static ushort? ResolveAstralChainBeamRow() =>
        GetRegisterCache().MiscBeamRows.TryGetValue(AstralChainBeamId, out ushort row) ? row : null;

    public static ushort? ResolveNpcRow(string npcId) =>
        !string.IsNullOrEmpty(npcId) && GetRegisterCache().NpcRows.TryGetValue(npcId, out ushort row) ? row : null;

    public static ushort? ResolveTextAudioRow(string audioId) =>
        !string.IsNullOrEmpty(audioId) && GetRegisterCache().TextAudioRows.TryGetValue(audioId, out ushort row) ? row : null;

    public static bool IsClientRegisteredEffectArt(string aoPath) =>
        !string.IsNullOrEmpty(aoPath) && GetRegisterCache().MiscAnimatedPaths.Contains(aoPath);

    public static bool IsClientRegisteredGrantedEffect(string effectId) =>
        !string.IsNullOrEmpty(effectId) && GetRegisterCache().GrantedEffectIds.Contains(effectId);

    public static bool IsClientRegisteredPortalVariation(ushort variationIndex) =>
        GetRegisterCache().PortalVariationIndices.Contains(variationIndex);

    public static IReadOnlyList<(string VarietyId, int Weight)> ResolveMonsterPackVarieties(string packId) =>
        !string.IsNullOrEmpty(packId) && GetRegisterCache().MonsterPackMembers.TryGetValue(packId, out var members)
            ? members
            : [];

    public static bool IsTownOrHideoutArea(ushort areaHash) =>
        areaHash != 0 && GetRegisterCache().TownAndHideoutHashes.Contains(areaHash);

    public static bool IsClientRegisteredBuffTemplate(string templateId) =>
        !string.IsNullOrEmpty(templateId) && GetRegisterCache().BuffTemplateIds.Contains(templateId);

    public static bool IsClientRegisteredGroundEffectType(string groundTypeId) =>
        !string.IsNullOrEmpty(groundTypeId) && GetRegisterCache().GroundEffectTypeIds.Contains(groundTypeId);

    public static bool IsClientRegisteredClientString(string clientStringId) =>
        !string.IsNullOrEmpty(clientStringId) && GetRegisterCache().ClientStringIds.Contains(clientStringId);

    public static bool TryGetFaridunWishSigilRow(string wishId, out int sigil) =>
        GetRegisterCache().WishSigilById.TryGetValue(wishId, out sigil);

    public static IReadOnlyList<string> ResolvePackIdsByPrefixes(IReadOnlyList<string> prefixes)
    {
        var cache = GetRegisterCache();
        var list = new List<string>();
        foreach (var (packId, members) in cache.MonsterPackMembers)
        {
            if (members.Length == 0) continue;
            for (int i = 0; i < prefixes.Count; i++)
            {
                if (packId.StartsWith(prefixes[i], StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(packId);
                    break;
                }
            }
        }
        return list;
    }

    public static string PickRandomMinorCacheChestId(Random rng)
    {
        double roll = rng.NextDouble();
        string[] tier = roll < 0.50
            ? MinorCacheBronzeIds
            : roll < 0.85 ? MinorCacheSilverIds : MinorCacheGoldIds;
        return tier[rng.Next(tier.Length)];
    }

    static List<Player> CollectInstancePlayers(Player primary)
    {
        var list = new List<Player>(4);
        if (!primary.Closed && !primary.LeavingArea) list.Add(primary);
        if (primary.Instance is { } inst)
        {
            foreach (var peer in inst.InGamePlayers())
            {
                if (peer != primary && !peer.Closed && !peer.LeavingArea)
                    list.Add(peer);
            }
        }
        return list;
    }

    async Task<int> SpawnPackVarietiesAtAsync(
        Player player,
        string packId,
        int cx,
        int cy,
        byte level,
        int packCount,
        Random rng,
        bool[]? reach = null,
        Func<int, Random, MonsterRarity>? raritySelector = null,
        List<uint>? spawnedIds = null)
    {
        var members = ResolveMonsterPackVarieties(packId);
        if (members.Count == 0) return 0;

        int totalWeight = 0;
        for (int i = 0; i < members.Count; i++) totalWeight += members[i].Weight;
        if (totalWeight <= 0) return 0;

        int spawned = 0;
        int baseAngle = rng.Next(360);
        for (int i = 0; i < packCount; i++)
        {
            int pick = rng.Next(totalWeight);
            string varietyId = members[0].VarietyId;
            for (int m = 0; m < members.Count; m++)
            {
                pick -= members[m].Weight;
                if (pick < 0)
                {
                    varietyId = members[m].VarietyId;
                    break;
                }
            }
            int angle = (baseAngle + i * (360 / Math.Max(1, packCount)) + rng.Next(-20, 21) + 360) % 360;
            var pos = FindSpacedMainMapCell(player.Layout, cx, cy, minDist: 4, maxDist: 10, [(cx, cy)], minAvoidDist: 3, reach, angle);
            var rarity = raritySelector is not null
                ? raritySelector(i, rng)
                : (i == 0 ? MonsterRarity.Rare : (i <= 2 ? MonsterRarity.Magic : MonsterRarity.Normal));
            uint monsterId = await TrySpawnSingleMonsterAsync(player, varietyId, level, rarity, pos.X, pos.Y, reach);
            if (monsterId != 0)
            {
                spawned++;
                spawnedIds?.Add(monsterId);
            }
        }
        return spawned;
    }

    async Task SpawnAfarudPackAtAsync(Player player, int cx, int cy, byte level, Random rng, bool[]? reach = null)
    {
        string packId = AfarudMonsterPackIds[rng.Next(AfarudMonsterPackIds.Length)];
        int spawned = await SpawnPackVarietiesAtAsync(player, packId, cx, cy, level, packCount: 4, rng, reach);
        if (spawned == 0)
            await SpawnGuardPackAsync(player, cx, cy, level, null, packSize: 3, rng, reach);
    }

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
                "maps" => WishCacheMapsId,
                "unique_map" => WishCacheUniqueMapId,
                "astrolabe" => WishCacheMapsId,
                "jewel_bronze" => DjinnJewelCacheBronzeId,
                "jewel_silver" => DjinnJewelCacheSilverId,
                "jewel_gold" => DjinnJewelCacheGoldId,
                "unique_jewel" => WishCacheUniqueJewelId,
                "unique" => WishCacheUniqueJewelId,
                "fishes" => WishCacheUniqueWeaponId,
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
            Awake = true,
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
            wake: true);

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
            Awake = wake,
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
            wake: wake);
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
            $"0x02bc {logLabel} 0x{objId:x}");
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
            await TrySpawnSingleMonsterAsync(player, leaderVarietyId, level, MonsterRarity.Rare, leaderPos.X, leaderPos.Y, reach);
        }

        int baseAngle = rng.Next(360);
        for (int i = 0; i < packSize; i++)
        {
            string vid = GuardMonsterIds[rng.Next(GuardMonsterIds.Length)];
            int sectorAngle = (baseAngle + i * (360 / Math.Max(1, packSize)) + rng.Next(-20, 21) + 360) % 360;
            var guardPos = FindSpacedMainMapCell(player.Layout, cx, cy, minRadius, maxRadius, avoid, minAvoidDist: Math.Min(minRadius, 8), reach, sectorAngle);
            await TrySpawnSingleMonsterAsync(player, vid, level, i == 0 ? MonsterRarity.Magic : MonsterRarity.Normal, guardPos.X, guardPos.Y, reach);
        }
    }

    async Task ReportBossFailure(Player player, string encounter, int spawned, int wanted)
    {
        _log($"[mirage] {player.Layout.Id} {encounter}: {spawned}/{wanted} spawned, no valid variety, cell or monster id after retries.");
        await TellAsync(player, InGameText.L(
            $"{encounter} — удалось призвать {spawned} из {wanted}. Сервер не подтвердил появление остальных боссов.",
            $"{encounter} — summoned {spawned} of {wanted}. The server could not confirm the remaining spawns."));
    }

    async Task<uint> TrySpawnSingleMonsterAsync(Player player, string varietyId, byte level, MonsterRarity rarity, int targetX, int targetY, bool[]? reach = null)
    {
        if (Game.Monsters?.Find(varietyId) is not { } variety) return 0;
        var at = FindNearbyWalkable(player.Layout, targetX, targetY, 0, 0, reach);
        if (!IsMainMapCell(player.Layout, reach, at.X, at.Y, 0)) return 0;
        try
        {
            return await Game.SpawnMonster(player, variety, level, rarity, at.X, at.Y);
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
    /// Verifies that every cell within Euclidean <paramref name="radius"/> of <c>(cx, cy)</c> is in bounds,
    /// outside <c>FeatureAreas</c>, reachable (when <paramref name="reach"/> is provided), and walkable.
    /// Prevents initiator, Varashta, and <c>ENTER MIRAGE</c> portal from clipping walls or statue plinths (e.g. City Square).
    /// </summary>
    internal static bool HasWalkableNeighborhood(AreaLayout layout, bool[]? reach, int cx, int cy, int radius)
    {
        if (radius <= 0) return IsMainMapCell(layout, reach, cx, cy, 0);
        int w = layout.GridW;
        int h = layout.GridH;
        if (w <= 0 || h <= 0) return false;
        if (cx < radius || cy < radius || cx >= w - radius || cy >= h - radius) return false;

        int rSq = radius * radius;
        for (int oy = -radius; oy <= radius; oy++)
        {
            int y = cy + oy;
            int row = y * w;
            int oySq = oy * oy;
            for (int ox = -radius; ox <= radius; ox++)
            {
                if (ox * ox + oySq > rSq) continue;
                int x = cx + ox;
                if (layout.InFeatureArea(x, y)) return false;
                if (reach is not null && !reach[row + x]) return false;
                if (!layout.WalkableFor(x, y, 0)) return false;
            }
        }
        return true;
    }

    internal static (int X, int Y) ResolveSourceReturnCell(AreaLayout layout, int portalX, int portalY, int varashtaX, int varashtaY)
    {
        var avoid = varashtaX != 0 || varashtaY != 0
            ? new (int X, int Y)[] { (portalX, portalY), (varashtaX, varashtaY) }
            : [(portalX, portalY)];
        return FindSpacedMainMapCell(layout, portalX, portalY, minDist: 5, maxDist: 9, avoid, minAvoidDist: 4, reach: null, angleSeed: 135, minClearanceRadius: 2);
    }

    internal static (int X, int Y) ResolveMirageReturnLandingCell(AreaLayout layout, int portalX, int portalY, (int X, int Y) fallbackArrival)
    {
        var cand = FindSpacedMainMapCell(
            layout, portalX, portalY,
            minDist: 5, maxDist: 9,
            [(portalX, portalY)], minAvoidDist: 5,
            reach: null, angleSeed: 225, minClearanceRadius: 2);
        double dist = double.Hypot(cand.X - portalX, cand.Y - portalY);
        if (IsMainMapCell(layout, null, cand.X, cand.Y, 0) && dist >= 4.0 && dist <= 12.0)
            return cand;
        if (IsMainMapCell(layout, null, fallbackArrival.X, fallbackArrival.Y, 0))
            return fallbackArrival;
        return FindNearbyWalkable(layout, portalX, portalY, -6, -6);
    }

    /// <summary>
    /// Finds a reachable main-map cell spaced cleanly in <c>[minDist..maxDist]</c> around <c>(anchorX, anchorY)</c>
    /// while staying at least <c>minAvoidDist</c> away from every point in <paramref name="avoid"/> and preferring
    /// a full walkable neighborhood of <paramref name="minClearanceRadius"/> cells before relaxing on narrow corridors.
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
        int angleSeed = 0,
        int minClearanceRadius = 0)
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

        (int X, int Y)? SearchBand(int rMin, int rMax, int avoidReq, int clearance, int neighborhoodRadius = 0)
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
                        if (neighborhoodRadius > 0 && !HasWalkableNeighborhood(layout, reach, x, y, neighborhoodRadius)) continue;
                        if (!FarEnoughFromAvoid(x, y, avoidReq)) continue;
                        return (x, y);
                    }
                }
            }
            return null;
        }

        // Pass 0: honor requested open walkable neighborhood radius (e.g. 4 -> 3 -> expanded 3 -> 2)
        if (minClearanceRadius >= 2)
        {
            for (int nr = minClearanceRadius; nr >= Math.Min(3, minClearanceRadius); nr--)
            {
                if (SearchBand(minDist, maxDist, minAvoidDist, clearance: 1, neighborhoodRadius: nr) is { } pClear)
                    return pClear;
            }
            if (minClearanceRadius >= 3)
            {
                int expMin = Math.Max(6, minDist - 4);
                int expMax = maxDist + 10;
                int expAvoid = Math.Max(6, minAvoidDist - 4);
                if (SearchBand(expMin, expMax, expAvoid, clearance: 1, neighborhoodRadius: 3) is { } pExpClear)
                    return pExpClear;
            }
            if (SearchBand(minDist, maxDist, minAvoidDist, clearance: 1, neighborhoodRadius: 2) is { } pClear2)
                return pClear2;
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
        // prefer the core's canonical EncounterSpot first when it has comfortable 3-cell open clearance.
        (int X, int Y)? coreWideCandidate = null;
        if (!preferNearSpawn && area is not null && layout.Walkable is not null
            && AreaPopulation.EncounterSpot(area, taken ?? [], rng, spacing: 24) is { } coreWideSpot
            && IsValidSpot(coreWideSpot, 1))
        {
            if (HasWalkableNeighborhood(layout, reach, coreWideSpot.X, coreWideSpot.Y, 3))
                return coreWideSpot;
            coreWideCandidate = coreWideSpot;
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

        var nearBandClear4 = new List<(int X, int Y)>();
        var nearBandClear3 = new List<(int X, int Y)>();
        var nearBand = new List<(int X, int Y)>();
        var mainPoolClear4 = new List<(int X, int Y)>();
        var mainPoolClear3 = new List<(int X, int Y)>();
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

                bool clear3 = HasWalkableNeighborhood(layout, reach, x, y, 3);
                bool clear4 = clear3 && HasWalkableNeighborhood(layout, reach, x, y, 4);
                bool inNearBand = distSq >= nearBandMinSq && distSq <= nearBandMaxSq;

                mainPool.Add((x, y));
                if (clear3) mainPoolClear3.Add((x, y));
                if (clear4) mainPoolClear4.Add((x, y));
                if (inNearBand)
                {
                    nearBand.Add((x, y));
                    if (clear3) nearBandClear3.Add((x, y));
                    if (clear4) nearBandClear4.Add((x, y));
                }
            }
        }

        if (preferNearSpawn)
        {
            if (nearBandClear4.Count > 0) return nearBandClear4[rng.Next(nearBandClear4.Count)];
            if (nearBandClear3.Count > 0) return nearBandClear3[rng.Next(nearBandClear3.Count)];
            if (nearBand.Count > 0) return nearBand[rng.Next(nearBand.Count)];
        }
        if (mainPoolClear4.Count > 0)
            return mainPoolClear4[rng.Next(mainPoolClear4.Count)];
        if (mainPoolClear3.Count > 0)
            return mainPoolClear3[rng.Next(mainPoolClear3.Count)];
        if (coreWideCandidate is { } cw)
            return cw;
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
            await sink(player, formatted);
        if (Program.GameLogicOrNull is not null)
            await Program.PlayerOf(player).Tell(formatted);
    }
}
