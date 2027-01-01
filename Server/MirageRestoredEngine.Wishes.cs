using System.Globalization;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;

namespace BalanceStudio;

public enum MirageDjinnSigil : byte
{
    None = 0,
    Kelari = 1, // Sand / Green — Coin of Skill, +500% Gold from Astral Anomalies
    Navira = 2, // Water / Blue — Coin of Knowledge, Astral Anomaly monsters at least Magic
    Ruzhan = 3, // Fire / Red — Coin of Power, +100% Astral Anomalies in Mirage
}

public sealed record MirageSigilInfo(
    MirageDjinnSigil Sigil,
    string Id,
    string ClientStringId,
    string NameEn,
    string NameRu,
    string CoinItemId,
    string CoinNameEn,
    string CoinNameRu,
    string EffectEn,
    string EffectRu);

public sealed partial class MirageRestoredEngine
{
    // Verified client.db assets for Wishes 2.0 (resolved dynamically via ClientRegisterCache / catalogs)
    public const string WishCacheUniqueMapId = "Metadata/Chests/Faridun/WishCacheUniqueMap";
    public const string WishCacheUniqueWeaponId = "Metadata/Chests/Faridun/WishCacheUniqueWeapon";
    public const string DjinnJewelCacheBronzeId = "Metadata/Chests/Faridun/DjinnJewelCacheBronze";
    public const string FishingRodItemId = "Metadata/Items/Weapons/TwoHandWeapon/FishingRods/FishingRod1";
    public const string StackedDeckItemId = "Metadata/Items/DivinationCards/DivinationCardDeck";
    public const string WisdomScrollItemId = "Metadata/Items/Currency/CurrencyIdentification";
    public const string PortalScrollItemId = "Metadata/Items/Currency/CurrencyPortal";
    public const string ReflectingMistCurrencyId = "Metadata/Items/Currency/ReflectiveMist";

    public const string FaridunFrogPackId = "FaridunFrogPack";
    public const string FaridunFountainPackId = "FaridunFountainPack";
    public const string FaridunMinibossPackId = "FaridunOverworldMinibossPack";
    public const string GoldenVolatileMonsterId = "Metadata/Monsters/FaridunLeague/GoldenVolatile";
    public const string FaridunFrogMonsterId = "Metadata/Monsters/FaridunLeague/FaridunFrog_";

    public const string BuffTemplateAdrenaline = "MapModPlayerAdrenaline";
    public const string BuffTemplateOnslaught = "MapModPlayerOnslaught";
    public const string BuffTemplateProliferation = "FaridunProliferationBuff";
    public const string BuffTemplateEchoingShrine = "shrine_echoing_player";
    public const string BuffTemplateDivineShrine = "DivineShrineBuff";
    public const string OasisGroundTypeName = "Oasis";

    public const uint OasisGroundOwnerId = 0x4F415349;

    // The core can reject world admission without throwing, or fail while sending an already inserted patch.
    static readonly Func<GameArea, IEnumerable<MonsterPlacedObjects.Ground>>? ReadOases =
        typeof(Game).GetMethod("HostileGroundsIn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static,
            [typeof(GameArea)])?.CreateDelegate<Func<GameArea, IEnumerable<MonsterPlacedObjects.Ground>>>();
    public const double OasisGroundRadius = 12.0;
    public const int OasisPatchCount = 6;
    public const double WishBuffDurationSeconds = 6.0;
    public const double WishBuffRefreshIntervalSeconds = 2.0;

    static readonly string[] AllWishBuffTemplates =
    [
        BuffTemplateAdrenaline,
        BuffTemplateOnslaught,
        BuffTemplateProliferation,
        BuffTemplateEchoingShrine,
        BuffTemplateDivineShrine,
    ];

    public static readonly IReadOnlyList<string> AllWishBuffTemplateIds = AllWishBuffTemplates;

    public static readonly string[] StandaloneAtlasBossIds =
    [
        "Metadata/Monsters/AtlasBosses/PhoenixBossStandalone",
        "Metadata/Monsters/AtlasBosses/HydraBossStandalone",
        "Metadata/Monsters/AtlasBosses/MinotaurBossStandalone",
        "Metadata/Monsters/AtlasBosses/ChimeraBossStandalone",
        "Metadata/Monsters/AtlasBosses/TheElder/ElderGuardian1Standalone",
        "Metadata/Monsters/AtlasBosses/TheElder/ElderGuardian2Standalone",
        "Metadata/Monsters/AtlasBosses/TheElder/ElderGuardian3Standalone_",
        "Metadata/Monsters/AtlasBosses/TheElder/ElderGuardian4_Standalone",
    ];

    public static readonly string[] StandalonePinnacleBossIds =
    [
        "Metadata/Monsters/AtlasBosses/TheShaperBossStandaloneMirage",
        "Metadata/Monsters/AtlasBosses/TheElder/TheElderStandaloneMirage_",
        "Metadata/Monsters/LeagueSynthesis/SynthesisVenariusBossStandaloneMirage",
        "Metadata/Monsters/AtlasExiles/AtlasExile5StandaloneMirage",
        "Metadata/Monsters/AtlasMemory/BenevolenceBossStandaloneMirage",
    ];

    public static readonly string[] AtlasRiskPackPrefixes =
    [
        "AtlasUber-fire",
        "Atlasuber-cold",
        "AtlasUber-Lightning",
        "AtlasUber-Chaos",
        "AtlasUber-Physical",
    ];

    public static readonly IReadOnlyList<MirageSigilInfo> DjinnSigils =
    [
        new(
            MirageDjinnSigil.Kelari,
            "kelari",
            "FaridunAffinitySand",
            "Sigil of Kelari",
            "Сигил Келари",
            CoinSkillGreenId,
            "Coin of Skill",
            "Монета Мастерства (Skill)",
            "Separate Gold attempt on anomaly kills, ×(1 + 5 × weight factor) × R, plus a Coin of Skill roll",
            "Отдельный бросок золота с аномалий ×(1 + 5 × множитель веса) × R и шанс Coin of Skill"),
        new(
            MirageDjinnSigil.Navira,
            "navira",
            "FaridunAffinityWater",
            "Sigil of Navira",
            "Сигил Навиры",
            CoinKnowledgeBlueId,
            "Coin of Knowledge",
            "Монета Знаний (Knowledge)",
            "Astral Anomaly monsters are at least Magic & bonus Coin of Knowledge drops",
            "Монстры Астральных аномалий минимум Магические и шанс дропа Coin of Knowledge"),
        new(
            MirageDjinnSigil.Ruzhan,
            "ruzhan",
            "FaridunAffinityFire",
            "Sigil of Ruzhan",
            "Сигил Ружана",
            CoinPowerRedId,
            "Coin of Power",
            "Монета Силы (Power)",
            "Extra anomalies equal to base count × weight factor (factor capped at 2, total capped at 40), plus a Coin of Power roll",
            "Дополнительные аномалии равны базе × множитель веса (до ×2, всего до 40) и шанс Coin of Power"),
    ];

    // Full 49-wish canonical endgame catalog validated 1:1 against client.db FaridunWishes (rows 0..70, excluding *Low / duplicate High / CampaignWish* / HardMode*).
    // Every single wish has a real, verifiable server-side effect (no empty stubs).
    public static readonly IReadOnlyList<MirageWishDefinition> ExtendedWishCatalog =
    [
        // ---- Sigil 1: Kelari (Sand / Green — 16 wishes) ----
        new(
            "MapModWishNemeses", "FaridunFullMap",
            "Wish for Foes", "Желание Врагов",
            "Rare monsters in Mirage have +2 additional modifiers",
            "Редкие монстры в Мираже получают +2 дополнительных свойства",
            new Dictionary<uint, int> { [Stat.MapRareMonsterNumAdditionalModifiers] = 2 },
            "currency", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_Nemeses", 0, 100, false),
        new(
            "MapModWishRevivingMonsters", "FaridunFullMap",
            "Wish for Rebirth", "Желание Возрождения",
            "Non-unique monsters in Mirage have 20% chance to revive once on death",
            "Обычные, магические и редкие монстры в Мираже имеют 20% шанс возродиться один раз",
            new Dictionary<uint, int> { [Stat.MapMonsterChancePctToReviveOnDeath] = 20 },
            "currency", null, MirageDjinnSigil.Kelari, true, "Varashta_Wish_RevivingMonsters", 0, 100, false),
        new(
            "MapModWishUniqueStrongbox", "FaridunFullMap",
            "Wish for Troves", "Желание Кладов",
            "Mirage contains a Unique Strongbox and +1 extra Strongbox",
            "Мираж содержит Уникальный ларец и +1 дополнительный ларец",
            new Dictionary<uint, int> { [Stat.MapAreaContainsUniqueStrongbox] = 1, [Stat.MapNumExtraStrongboxes] = 1 },
            "currency", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_UniqueStrongbox", 0, 100, true),
        new(
            "MapModWishMoreCurrency", "FaridunFullMap",
            "Wish for Wealth", "Желание Богатства",
            "+100% more Currency drops in Mirage & Currency cache",
            "+100% больше валюты в Мираже и тайник валюты",
            new Dictionary<uint, int> { [Stat.MapCurrencyDropChancePlusPctFinalFromFaridunWish] = 100 },
            "currency", null, MirageDjinnSigil.Kelari, true, "Varashta_Wish_MoreCurrency", 0, 100, true),
        new(
            "MapModWishMoreRarity", "FaridunFullMap",
            "Wish for Treasures", "Желание Сокровищ",
            "+80% unscaled Item Rarity & +20% Item Quantity in Mirage",
            "+80% редкости и +20% количества предметов в Мираже",
            new Dictionary<uint, int> { [Stat.MapUnscaledItemDropRarityPlusPct] = 80, [Stat.MapItemDropQuantityPlusPct] = 20 },
            "unique", null, MirageDjinnSigil.Kelari, true, "Varashta_Wish_MoreRarity", 0, 100, true),
        new(
            "MapModWishDjinnsChestBronze", "JewelCache",
            "Wish for Jewels (Bronze)", "Желание Самоцветов (Бронза)",
            "The first cache on the last chain adds 2 jewel rolls (Bronze Djinn). Drop restrictions apply.",
            "Первый тайник последней цепи добавляет 2 попытки получить самоцвет (Бронзовый Джинн). Действуют запреты дропа.",
            new Dictionary<uint, int> { [Stat.MapContainsDjinnCacheBronze] = 1 },
            "jewel_bronze", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_DjinnsChestBronze", 0, 100, false),
        new(
            "MapModWishDjinnsChestSilver", "JewelCache",
            "Wish for Jewels (Silver)", "Желание Самоцветов (Серебро)",
            "The first cache on the last chain adds 3 jewel rolls (Silver Djinn). Drop restrictions apply.",
            "Первый тайник последней цепи добавляет 3 попытки получить самоцвет (Серебряный Джинн). Действуют запреты дропа.",
            new Dictionary<uint, int> { [Stat.MapContainsDjinnCacheSilver] = 1 },
            "jewel_silver", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_DjinnsChestSilver", 0, 100, false),
        new(
            "MapModWishDjinnsChestGold", "JewelCache",
            "Wish for Jewels (Gold)", "Желание Самоцветов (Золото)",
            "The first cache on the last chain adds 4 jewel rolls (Golden Djinn). Drop restrictions apply.",
            "Первый тайник последней цепи добавляет 4 попытки получить самоцвет (Золотой Джинн). Действуют запреты дропа.",
            new Dictionary<uint, int> { [Stat.MapContainsDjinnCacheGold] = 1 },
            "jewel_gold", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_DjinnsChestGold", 0, 100, false),
        new(
            "MapModWishFaridunMiniboss", "FaridunFullMap",
            "Wish for Rust", "Желание Ржавчины",
            "Guarantees miniboss Ridan, Afarud Commander & elite guard with boosted Maraketh & Coin drops (lv 81+)",
            "Гарантирует минибосса Ридана и стражу с повышенным дропом уников Маракетов и монет (ур. 81+)",
            new Dictionary<uint, int> { [Stat.MapContainsFaridunMiniboss] = 1 },
            "unique", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_FaridunMiniboss", 81, 100, false),
        new(
            "MapModWishExperienceGain", "FaridunFullMap",
            "Wish for Knowledge", "Желание Знаний",
            "+50% Experience gain in Mirage",
            "+50% к получаемому опыту в Мираже",
            new Dictionary<uint, int> { [Stat.MapExperienceGainPlusPct] = 50 },
            "currency", null, MirageDjinnSigil.Kelari, true, "Varashta_Wish_ExperienceGain", 0, 100, true),
        new(
            "MapModWishProliferationBuff", "FaridunFullMap",
            "Wish for Elements", "Желание Стихий",
            "Players in Mirage gain Blessing of the Storm (elemental proliferation buff)",
            "Игроки в Мираже получают Благословение Бури (распространение стихий)",
            new Dictionary<uint, int> { [Stat.MapFaridunProliferationBuff] = 1 },
            "mixed", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_Generic_Random", 0, 100, false),
        new(
            "MapModBossAddition", "FaridunFullMap",
            "Wish for Terror", "Желание Ужаса",
            "Breaking the last Astral Chain summons a standalone Pinnacle Boss (Shaper/Elder/Venarius/Sirus/Dread, lv 81+)",
            "Разрушение последней цепи призывает дополнительного пиннакл-босса (Создатель/Древний/Венарий/Сирус/Ужас, ур. 81+)",
            new Dictionary<uint, int> { [Stat.MapBossSpawnStandalonePinnacle] = 1 },
            "unique", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_BossReplacement", 81, 100, false),
        new(
            "MapModReplacePacksBetrayal", "FaridunFullMap",
            "Wish for Betrayal", "Желание Предательства",
            "Replaces up to 7 Mirage packs with Immortal Syndicate Allflame packs",
            "Заменяет до 7 групп монстров в Мираже отрядами Синдиката Бессмертия",
            new Dictionary<uint, int> { [Stat.MapNumAllflameBetrayalPacks] = 7 },
            "scarab", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_ReplacePacksBetrayal", 0, 100, false),
        new(
            "CacheWishScarabs", "JewelCache",
            "Wish for Skittering", "Желание Скарабеев (Тайник)",
            "First cache on the last chain adds 1–10 Scarab rolls, depending on R.",
            "Первый тайник последней цепи добавляет 1–10 попыток получить скарабеев в зависимости от R.",
            new Dictionary<uint, int> { [Stat.FaridunGrantCacheScarabsOnBreakingChain] = 1 },
            "scarab", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_Generic_Random", 0, 100, false),
        new(
            "CacheWishUniqueMap", "JewelCache",
            "Wish for Strange Horizons", "Желание Странных Горизонтов",
            "First cache on the last chain tries a Unique Map, then a regular Map if unavailable. Drop restrictions apply.",
            "Первый тайник последней цепи пытается выдать уникальную карту, при неудаче обычную. Действуют запреты дропа.",
            new Dictionary<uint, int> { [Stat.FaridunGrantUniqueMapOnBreakingChain] = 1 },
            "unique_map", null, MirageDjinnSigil.Kelari, false, "Varashta_Wish_Generic_Random", 0, 100, false),
        new(
            "CacheWishGreenCoin", "JewelCache",
            "Wish for Sands", "Желание Песков",
            "First cache on the last chain adds a supported Coin of Skill",
            "Первый тайник последней цепи добавляет поддерживаемую Coin of Skill",
            new Dictionary<uint, int> { [Stat.FaridunGrantGreenCoinOnBreakingChain] = 1 },
            "coin", CoinSkillGreenId, MirageDjinnSigil.Kelari, false, "Varashta_Wish_Generic_Random", 0, 100, true),

        // ---- Sigil 2: Navira (Water / Blue — 15 wishes) ----
        new(
            "MapModWishMoreDivCards", "FaridunFullMap",
            "Wish for Foreknowledge", "Желание Пророчества",
            "+100% more Divination Cards in Mirage & Augury cache",
            "+100% больше гадальных карт в Мираже и тайник карт",
            new Dictionary<uint, int> { [Stat.MapDivinationCardDropChancePlusPctFinalFromFaridunWish] = 100 },
            "card", null, MirageDjinnSigil.Navira, true, "Varashta_Wish_MoreDivCards", 0, 100, true),
        new(
            "MapModWishMoreMapDrops", "FaridunFullMap",
            "Wish for Horizons", "Желание Горизонтов",
            "For each Map or MapKey in monster loot, attempt an extra map (base 100%, before limits). Final Astrolabe cache.",
            "За каждую Map или MapKey с монстра — попытка создать карту (базовый шанс 100%, до ограничений). В финале тайник с астролябией.",
            new Dictionary<uint, int> { [Stat.MapMapDropChancePlusPctFinalFromFaridunWish] = 100 },
            "astrolabe", null, MirageDjinnSigil.Navira, true, "Varashta_Wish_MoreMapDrops", 0, 100, true),
        new(
            "MapModWishPackSize", "FaridunFullMap",
            "Wish for Hordes", "Желание Орд",
            "+20% Monster Pack Size in Mirage",
            "+20% к размеру групп монстров в Мираже",
            new Dictionary<uint, int> { [Stat.MapPackSizePlusPct] = 20 },
            "currency", null, MirageDjinnSigil.Navira, true, "Varashta_Wish_Generic_Random", 0, 100, true),
        new(
            "MapModWishStandaloneBosses", "FaridunFullMap",
            "Wish for Titans", "Желание Титанов",
            "Spawns 2 additional standalone Atlas Guardians / Bosses inside Mirage",
            "Призывает 2 дополнительных Хранителей / боссов Атласа внутри Миража",
            new Dictionary<uint, int> { [Stat.MapMirageContainsAdditionalAtlasBosses] = 1 },
            "unique", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_StandaloneBosses", 0, 100, false),
        new(
            "MapModWishZarokhPacks", "FaridunFullMap",
            "Wish for Meddling", "Желание Зароха",
            "+12 additional Zarokh Astral Anomalies inside Mirage",
            "+12 дополнительных Астральных аномалий Зароха внутри Миража",
            new Dictionary<uint, int> { [Stat.MapContainsXAdditionalZarokhPacks] = 12 },
            "mixed", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_ZarokhPacks", 0, 100, true),
        new(
            "MapModWishGoldFountain", "FaridunFullMap",
            "Wish for Prosperity", "Желание Процветания",
            "Spawns an enhanced Fountain of Wealth bursting with Gold & Opulent Volatiles",
            "Создаёт усиленный Фонтан Богатства с золотом и Opulent Volatile",
            new Dictionary<uint, int> { [Stat.MapContainsGoldFountain] = 1 },
            "gold", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_GoldFountain", 0, 100, false),
        new(
            "MapModWishMonstersChilledHindered", "FaridunFullMap",
            "Wish for Hindrance", "Желание Преграды",
            "Monsters in Mirage are permanently Chilled (-15% action speed) and Hindered (-30% movement speed)",
            "Монстры в Мираже постоянно охлаждены (-15% скорости действий) и скованы (-30% скорости передвижения)",
            new Dictionary<uint, int> { [Stat.MapMonstersAreChilled] = 1, [Stat.MapMonstersAreHindered] = 1 },
            "currency", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_MonstersChilledHindered", 0, 100, false),
        new(
            "MapModWishOasisGround", "FaridunFullMap",
            "Wish for Oases", "Желание Оазисов",
            "Spawns 6 Oasis Ground zones in Mirage granting rapid Life & Mana regeneration while standing inside",
            "Создаёт 6 зон Оазиса в Мираже с мощной регенерацией здоровья и маны внутри них",
            new Dictionary<uint, int> { [Stat.MapGroundOasisBaseMagnitude] = 10 },
            "currency", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_OasisGround", 0, 100, false),
        new(
            "MapModWishNamelessSeer", "FaridunFullMap",
            "Wish for Providence", "Желание Провидения",
            "Breaking the last Astral Chain summons the Nameless Seer offering 1 free Unique item",
            "Разрушение последней Астральной цепи призывает Безымянного Провидца (Nameless Seer) с 1 бесплатным уником",
            new Dictionary<uint, int> { [Stat.FaridunSpawnNamelessSeerOnBreakingChain] = 1 },
            "unique", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_NamelessSeer", 0, 100, false),
        new(
            "MapModWishReflectingMist", "FaridunFullMap",
            "Wish for Reflection", "Желание Отражения",
            "Breaking the last Astral Chain summons a Reflecting Mist with mirrored Jewellery / Reflective Mist currency",
            "Разрушение последней Астральной цепи призывает Отражающий Туман (Reflecting Mist) с парой бижутерии или сферой тумана",
            new Dictionary<uint, int> { [Stat.FaridunSpawnReflectingMistOnBreakingChain] = 1 },
            "unique", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_ReflectingMist", 0, 100, false),
        new(
            "MapModWishPlayersCannotDie", "FaridunFullMap",
            "Wish for Godhood", "Желание Божественности",
            "Players in Mirage gain Divine Shrine and Echoing Shrine buffs",
            "Игроки в Мираже получают эффекты Святилища Божественности и Святилища Эха",
            new Dictionary<uint, int> { [Stat.MapPlayerHasEchoingShrine] = 1, [Stat.MapPlayerHasDivineShrine] = 1 },
            "mixed", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_PlayersCannotDie", 0, 100, false),
        new(
            "MapModWishWisps", "FaridunFullMap",
            "Wish for Wisps", "Желание Огоньков",
            "Mirage monsters are empowered by up to 2000 Wildwood Wisps",
            "Монстры в Мираже усиливаются огоньками Дикого Леса (до 2000)",
            new Dictionary<uint, int> { [Stat.MapMonstersCanBeEmpoweredByXWildwoodWisps] = 2000 },
            "currency", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_Generic_Random", 0, 100, false),
        new(
            "MapModReplacePacksEthereal", "FaridunFullMap",
            "Wish for Phantoms", "Желание Фантомов",
            "Replaces up to 11 Mirage packs with Ethereal Allflame packs",
            "Заменяет до 11 групп монстров в Мираже эфирными отрядами Allflame",
            new Dictionary<uint, int> { [Stat.MapNumAllflameCleansedPacks] = 11 },
            "currency", null, MirageDjinnSigil.Navira, false, "Varashta_Wish_Generic_Random", 0, 100, false),
        new(
            "CacheWishStackedDecks", "JewelCache",
            "Wish for Augury", "Желание Предсказаний",
            "First cache on the last chain adds Stacked Decks when supported.",
            "Первый тайник последней цепи добавляет Колоды карт (Stacked Decks), если предмет поддерживается.",
            new Dictionary<uint, int> { [Stat.FaridunGrantCacheStackedDeckOnBreakingChain] = 1 },
            "card", StackedDeckItemId, MirageDjinnSigil.Navira, false, "Varashta_Wish_Generic_Random", 0, 100, false),
        new(
            "CacheWishBlueCoin", "JewelCache",
            "Wish for Tides", "Желание Приливов",
            "First cache on the last chain adds a supported Coin of Knowledge",
            "Первый тайник последней цепи добавляет поддерживаемую Coin of Knowledge",
            new Dictionary<uint, int> { [Stat.FaridunGrantBlueCoinOnBreakingChain] = 1 },
            "coin", CoinKnowledgeBlueId, MirageDjinnSigil.Navira, false, "Varashta_Wish_Generic_Random", 0, 100, true),

        // ---- Sigil 3: Ruzhan (Fire / Red — 17 wishes) ----
        new(
            "MapModWishGemToQualityGem", "FaridunFullMap",
            "Wish for Glittering", "Желание Сияния",
            "Skill and Support Gems from monsters with quality below 10% roll 10–20%. Higher values stay unchanged.",
            "Камни умений и поддержки с монстров при качестве ниже 10% получают 10–20%. Остальные сохраняют качество.",
            new Dictionary<uint, int> { [Stat.MapActiveSkillToQualityActiveSkill] = 1, [Stat.MapSupportToQualitySupport] = 1 },
            "currency", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_Generic_Random", 0, 100, false),
        new(
            "MapModWishMoreScarabs", "FaridunFullMap",
            "Wish for Scarabs", "Желание Скарабеев",
            "+80% more Scarab drops in Mirage & Scarab cache",
            "+80% больше скарабеев в Мираже и тайник скарабеев",
            new Dictionary<uint, int> { [Stat.MapScarabDropChancePlusPctFinalFromFaridunWish] = 80 },
            "scarab", null, MirageDjinnSigil.Ruzhan, true, "Varashta_Wish_MoreScarabs", 0, 100, true),
        new(
            "MapModWishGoldFind", "FaridunFullMap",
            "Wish for Gold", "Желание Золота",
            "+80 percentage points to increased Gold from kills. The Fountain separately rolls 7 piles at ×2R or 9 at ×2.5R if enhanced.",
            "+80 п.п. к увеличению золота с убийств. Фонтан отдельно даёт 7 стопок по ×2R или 9 по ×2,5R при усилении.",
            new Dictionary<uint, int> { [Stat.MapGoldFoundPlusPct] = 80 },
            "gold", null, MirageDjinnSigil.Ruzhan, true, "Varashta_Wish_GoldFind", 0, 100, true),
        new(
            "MapModWishAtlasPacks", "FaridunFullMap",
            "Wish for Risk", "Желание Риска",
            "Spawns up to 12 additional high-tier Atlas Uber monster packs inside Mirage",
            "Добавляет до 12 элитных групп монстров Атласа (AtlasUber) внутри Миража",
            new Dictionary<uint, int> { [Stat.MapMirageContainsXAdditionalAtlasPacks] = 12 },
            "mixed", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_AtlasPacks", 0, 100, false),
        new(
            "MapModWishRandomScarabModifiers", "FaridunFullMap",
            "Wish for Uncertainty", "Желание Неопределённости",
            "Applies 10 random Scarab map modifiers to the recreated Mirage",
            "Добавляет 10 случайных модификаторов Скарабеев на воссозданный Мираж",
            new Dictionary<uint, int> { [Stat.MapNumAdditionalRandomScarabEffects] = 10 },
            "scarab", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_RandomScarabMods", 0, 100, false),
        new(
            "MapModWishGoldenVolatiles", "FaridunFullMap",
            "Wish for Pursuit", "Желание Погони",
            "Monsters in Mirage have 4% chance on death to spawn an Opulent Volatile bursting into Gold",
            "Убитые монстры в Мираже с шансом 4% призывают Opulent Volatile, взрывающийся золотом",
            new Dictionary<uint, int> { [Stat.MapMonsterGoldenVolatileOnDeathChancePct] = 4 },
            "gold", null, MirageDjinnSigil.Ruzhan, true, "Varashta_Wish_GoldenVolatiles", 0, 100, false),
        new(
            "MapModWishPlayersExplodeOnKill", "FaridunFullMap",
            "Wish for Power", "Желание Могущества",
            "Enemies you kill in Mirage explode for 10% of their life as random elemental damage (100% chance)",
            "Убитые вами враги в Мираже взрываются на 10% здоровья случайным уроном стихий (100%)",
            new Dictionary<uint, int> { [Stat.MapPlayerExplodeEnemiesFor10PctLifeAsRandomElementOnKillChancePct] = 100 },
            "currency", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_PlayersExplodeOnKill", 0, 100, false),
        new(
            "MapModWishPlayersAdrenalineOnslaught", "FaridunFullMap",
            "Wish for Momentum", "Желание Натиска",
            "Players in Mirage permanently gain Adrenaline and Onslaught",
            "Игроки в Мираже постоянно получают Адреналин и Боевой раж",
            new Dictionary<uint, int> { [Stat.MapPlayerHasAdrenaline] = 1, [Stat.MapPlayerHasOnslaught] = 1 },
            "currency", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_PlayersAdrenalineOnslaught", 0, 100, false),
        new(
            "MapModWishPlayersSoulEater", "FaridunFullMap",
            "Wish for Souls", "Желание Душ",
            "Players in Mirage gain Soul Eater (consume nearby slain monster souls)",
            "Игроки в Мираже получают Пожиратель душ (Soul Eater)",
            new Dictionary<uint, int> { [Stat.MapPlayerConsumeNearbySouls] = 1 },
            "currency", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_PlayersSoulEater", 0, 100, false),
        new(
            "MapModWishFrogPacks", "FaridunFullMap",
            "Wish for Croaks", "Желание Кваканья",
            "Spawns 5 additional packs of Faridun Frogs inside Mirage",
            "Призывает 5 дополнительных стай лягушек Фаридун внутри Миража",
            new Dictionary<uint, int> { [Stat.MapContainsXAdditionalToadPacks] = 5 },
            "currency", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_FrogPacks_Random", 0, 100, false),
        new(
            "MapModWishScrollConversion", "FaridunFullMap",
            "Wish for Glyphs", "Желание Глифов",
            "Each merged stack of Wisdom or Portal Scrolls from monsters converts into one currency unit. Full Stack applies to the new type afterwards.",
            "Одна объединённая стопка свитков мудрости или портала с монстра обменивается на единицу валюты. Затем Full Stack применяется к новому типу.",
            new Dictionary<uint, int> { [Stat.MapWisdomScrollsDropAsCurrencyInstead] = 1, [Stat.MapPortalScrollsDropAsCurrencyInstead] = 1 },
            "currency", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_Scrolls", 0, 100, false),
        new(
            "MapModWishJewelleryConversion", "FaridunFullMap",
            "Wish for Trinkets", "Желание Украшений",
            "Monster Rings, Amulets and Belts convert into Jewels or Abyss Jewels. Unique jewellery stays if no eligible Unique is rolled.",
            "Кольца, амулеты и пояса с монстров превращаются в самоцветы, включая Бездну. При неудаче подбора уникального самоцвета исходный уник сохраняется.",
            new Dictionary<uint, int> { [Stat.MapJewelleryDropAsJewelsInstead] = 1 },
            "jewel_gold", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_RainJewels", 0, 100, false),
        new(
            "CacheWishUniqueJewel", "JewelCache",
            "Wish for Eminence", "Желание Величия",
            "First cache on the last chain rolls an eligible Unique Jewel, with a Magic or Rare fallback. Drop restrictions apply.",
            "Первый тайник последней цепи пытается выдать допустимый уникальный самоцвет. Запасной вариант — магический или редкий. Действуют запреты дропа.",
            new Dictionary<uint, int> { [Stat.FaridunGrantUniqueJewelOnBreakingChain] = 1 },
            "unique_jewel", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_DjinnsChestGold", 0, 100, true),
        new(
            "MapModReplacePacksGilded", "FaridunFullMap",
            "Wish for Avarice", "Желание Алчности",
            "Replaces up to 12 Mirage packs with Gilded Allflame packs spilling extra Gold",
            "Заменяет до 12 групп монстров в Мираже позолоченными отрядами с дополнительным золотом",
            new Dictionary<uint, int> { [Stat.MapNumAllflameGoldPacks] = 12 },
            "gold", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_ReplacePacksGilded", 0, 100, false),
        new(
            "CacheWishCurrency", "JewelCache",
            "Wish for Fortune", "Желание Удачи",
            "First cache on the last chain includes a supported Djinn-Touched Vaal Orb independently of the random channel, even at ×0.",
            "Первый тайник последней цепи добавляет поддерживаемую Djinn-Touched Vaal Orb отдельно от случайного канала, даже при ×0.",
            new Dictionary<uint, int> { [Stat.FaridunGrantCacheCurrencyOnBreakingChain] = 1 },
            "vaal", DjinnVaalOrbId, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_Generic_Random", 0, 100, true),
        new(
            "CacheWishMaps", "JewelCache",
            "Wish for Distant Horizons", "Желание Дальних Горизонтов",
            "First cache on the last chain adds 1–8 Map attempts (tier 1–16, based on area level).",
            "Первый тайник последней цепи добавляет 1–8 попыток получить карты Атласа тира 1–16 по уровню зоны.",
            new Dictionary<uint, int> { [Stat.FaridunGrantCacheMapsOnBreakingChain] = 1 },
            "maps", null, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_Generic_Random", 0, 100, false),
        new(
            "CacheWishRedCoin", "JewelCache",
            "Wish for Flame", "Желание Пламени",
            "First cache on the last chain adds a supported Coin of Power",
            "Первый тайник последней цепи добавляет поддерживаемую Coin of Power",
            new Dictionary<uint, int> { [Stat.FaridunGrantRedCoinOnBreakingChain] = 1 },
            "coin", CoinPowerRedId, MirageDjinnSigil.Ruzhan, false, "Varashta_Wish_Generic_Random", 0, 100, true),

        // ---- Unaligned Easter Egg (Sigil 0 — 1 wish) ----
        new(
            "MapModWishFishes", "FaridunFullMap",
            "Wish for Fishes", "Желание Рыбалки",
            "Rare secret wish: breaking the Astral Chain spawns a Singular Cache containing a Fishing Rod",
            "Редкое пасхальное желание: разрушение Астральной цепи создаёт тайник с Удочкой (Fishing Rod)",
            new Dictionary<uint, int>(),
            "fishes", FishingRodItemId, MirageDjinnSigil.None, false, "Varashta_Wish_Fisherman", 0, 5, false),
    ];

    public static readonly IReadOnlyList<MirageWishDefinition> ClassicWishCatalog =
        ExtendedWishCatalog.Where(w => w.IsClassicCore).ToArray();

    public static IReadOnlyList<MirageWishDefinition> GetActiveWishCatalog(MirageRestoredConfig cfg) =>
        cfg.EnableExtendedWishes ? ExtendedWishCatalog : ClassicWishCatalog;

    public static MirageSigilInfo? GetSigilInfo(MirageDjinnSigil sigil) =>
        sigil switch
        {
            MirageDjinnSigil.Kelari => DjinnSigils[0],
            MirageDjinnSigil.Navira => DjinnSigils[1],
            MirageDjinnSigil.Ruzhan => DjinnSigils[2],
            _ => null,
        };

    public static MirageDjinnSigil RollActiveSigil(Random rng) =>
        (MirageDjinnSigil)(rng.Next(3) + 1);

    public static MirageDjinnSigil ResolveEffectiveSigil(MirageWishDefinition? wish, MirageDjinnSigil encounterSigil) =>
        wish is { Sigil: not MirageDjinnSigil.None } ? wish.Sigil : encounterSigil;

    public static bool IsSpecialEncounterWish(MirageWishDefinition wish) =>
        string.Equals(wish.Id, "MapModWishNamelessSeer", StringComparison.Ordinal)
        || string.Equals(wish.Id, "MapModWishReflectingMist", StringComparison.Ordinal);

    internal static bool HasWishRow(MirageWishDefinition wish) => wish.BaseWeight > 0
        && (FaridunWishRowsCache.Value.Count == 0 || TryGetFaridunWishRow(wish.Id, out _));

    internal static bool AllowedWish(MirageRestoredConfig cfg, MirageWishDefinition wish, int areaLevel) =>
        (cfg.EnableSpecialEncounters || !IsSpecialEncounterWish(wish))
        && (areaLevel <= 0 || wish.MinAreaLevel <= areaLevel)
        && HasWishRow(wish);

    public static List<MirageWishDefinition> RollWishes(
        MirageRestoredConfig cfg,
        int areaLevel,
        MirageDjinnSigil activeSigil,
        Random rng)
    {
        var source = GetActiveWishCatalog(cfg);
        var eligible = new List<(MirageWishDefinition Wish, double Weight)>(source.Count);
        double sigilMult = 1.0 + Math.Clamp(cfg.SigilWeightBonusPct, MirageRestoredConfig.MinSigilWeightBonusPct, MirageRestoredConfig.MaxSigilWeightBonusPct) / 100.0;

        for (int i = 0; i < source.Count; i++)
        {
            var w = source[i];
            if (!AllowedWish(cfg, w, areaLevel)) continue;
            double weight = w.BaseWeight;
            if (activeSigil != MirageDjinnSigil.None && w.Sigil == activeSigil)
                weight *= sigilMult;
            eligible.Add((w, weight));
        }

        if (eligible.Count == 0) return [];

        int target = Math.Clamp(cfg.WishChoicesCount, MirageRestoredConfig.MinWishChoicesCount, Math.Min(MirageRestoredConfig.MaxWishChoicesCount, eligible.Count));
        var chosen = new List<MirageWishDefinition>(target);
        var seenIds = new HashSet<string>(StringComparer.Ordinal);

        for (int pickIdx = 0; pickIdx < target && eligible.Count > 0; pickIdx++)
        {
            double totalWeight = 0.0;
            for (int i = 0; i < eligible.Count; i++) totalWeight += eligible[i].Weight;
            double roll = rng.NextDouble() * totalWeight;
            int selectedIndex = eligible.Count - 1;
            for (int i = 0; i < eligible.Count; i++)
            {
                roll -= eligible[i].Weight;
                if (roll <= 0.0)
                {
                    selectedIndex = i;
                    break;
                }
            }
            var picked = eligible[selectedIndex].Wish;
            eligible.RemoveAt(selectedIndex);
            if (seenIds.Add(picked.Id))
                chosen.Add(picked);
        }

        return chosen;
    }

    public static double ComputeSigilEffectMultiplier(MirageRestoredConfig cfg, MirageDjinnSigil activeSigil, MirageWishDefinition? wish)
    {
        double bonusPct = Math.Clamp(cfg.SigilWeightBonusPct, MirageRestoredConfig.MinSigilWeightBonusPct, MirageRestoredConfig.MaxSigilWeightBonusPct);
        if (bonusPct <= 0.0) return 1.0;
        bool resonant = wish is not null && activeSigil != MirageDjinnSigil.None && wish.Sigil == activeSigil;
        // Full sigil effect applies to the active sigil's anomaly bonus; resonant wish gets +50% of SigilWeightBonusPct on scalable wish stats.
        return resonant ? 1.0 + (bonusPct / 100.0) * 0.5 : 1.0;
    }

    public static int ComputeEffectiveAnomalyCount(MirageRestoredConfig cfg, MirageRunState? run)
    {
        int baseCount = Math.Clamp(cfg.ZarokhAnomaliesCount, MirageRestoredConfig.MinZarokhAnomaliesCount, MirageRestoredConfig.MaxZarokhAnomaliesCount);
        if (run is null) return baseCount;

        int bonus = 0;
        if (run.Wish?.ExtraStats.TryGetValue(Stat.MapContainsXAdditionalZarokhPacks, out int wishPacks) == true && wishPacks > 0)
            bonus += wishPacks;

        // Sigil of Ruzhan (Fire): +100% Astral Anomalies in Mirage (scaled by SigilWeightBonusPct)
        if (run.EffectiveSigil == MirageDjinnSigil.Ruzhan && baseCount > 0)
        {
            double sigilScale = 1.0 + Math.Clamp(cfg.SigilWeightBonusPct, 0.0, MirageRestoredConfig.MaxSigilWeightBonusPct) / 100.0;
            int ruzhanAdd = (int)Math.Round(baseCount * Math.Min(2.0, sigilScale));
            bonus += ruzhanAdd;
        }

        return Math.Clamp(baseCount + bonus, 0, 40);
    }

    public static MonsterRarity ComputeAnomalyMemberRarity(MirageRestoredConfig cfg, MirageRunState? run, int indexInPack, Random rng)
    {
        var baseRarity = indexInPack == 0 ? MonsterRarity.Rare : (indexInPack <= 2 ? MonsterRarity.Magic : MonsterRarity.Normal);
        if (run?.EffectiveSigil != MirageDjinnSigil.Navira)
            return baseRarity;

        // Sigil of Navira (Water): Astral Anomaly monsters are at least Magic, with extra Rare promotion at high SigilWeightBonusPct.
        if (baseRarity == MonsterRarity.Normal)
            baseRarity = MonsterRarity.Magic;
        double rareUpgradeChance = Math.Clamp((cfg.SigilWeightBonusPct / 300.0) * 0.25, 0.0, 0.25);
        if (baseRarity == MonsterRarity.Magic && rareUpgradeChance > 0.0 && rng.NextDouble() < rareUpgradeChance)
            baseRarity = MonsterRarity.Rare;
        return baseRarity;
    }

    public static double ComputeKelariAnomalyGoldMultiplier(MirageRestoredConfig cfg, MirageRunState? run)
    {
        if (run?.EffectiveSigil != MirageDjinnSigil.Kelari) return 1.0;
        // Canonical Sigil of Kelari: +500% increased Gold from Astral Anomaly monsters (scaled by SigilWeightBonusPct).
        double bonusScale = 1.0 + Math.Clamp(cfg.SigilWeightBonusPct, 0.0, MirageRestoredConfig.MaxSigilWeightBonusPct) / 100.0;
        return 1.0 + 5.0 * bonusScale;
    }

    public static string? ResolveSigilCoinItemId(MirageDjinnSigil sigil) =>
        sigil switch
        {
            MirageDjinnSigil.Kelari => CoinSkillGreenId,
            MirageDjinnSigil.Navira => CoinKnowledgeBlueId,
            MirageDjinnSigil.Ruzhan => CoinPowerRedId,
            _ => null,
        };

    // ---- Wish Runtime Effects: Random Scarab Modifiers, Buffs, Oasis Ground, Extra Packs/Bosses, Drop Conversions ----

    static void MergeRandomScarabModifiers(Dictionary<uint, int> extra, int scarabCount, Random rng)
    {
        var items = Program.Items;
        if (items is null || scarabCount <= 0) return;
        var stats = Program.Stats;
        var scarabModGroups = new List<(int BaseRow, int[] ModRows)>();

        if (ClientTables.TableOrNull("MapFragmentMods") is { } mfmTable)
        {
            foreach (var row in mfmTable)
            {
                if (row.IntOrNull("BaseItemTypesKey") is not int baseRow) continue;
                if (items.Row(baseRow) is not { Supported: true } bt) continue;
                if (!bt.Id.StartsWith("Metadata/Items/Scarabs/", StringComparison.Ordinal)) continue;
                int[] mods = [.. row.Ints("ModsKeys")];
                if (mods.Length > 0)
                    scarabModGroups.Add((baseRow, mods));
            }
        }
        if (scarabModGroups.Count == 0) return;

        int picked = 0;
        var usedRows = new HashSet<int>();
        for (int attempt = 0; attempt < scarabModGroups.Count * 3 && picked < scarabCount; attempt++)
        {
            var (baseRow, modRows) = scarabModGroups[rng.Next(scarabModGroups.Count)];
            if (!usedRows.Add(baseRow)) continue;
            bool addedAny = false;
            for (int m = 0; m < modRows.Length; m++)
            {
                if (items.Mods.Row(modRows[m]) is not { } mod) continue;
                for (int s = 0; s < mod.Stats.Count; s++)
                {
                    var st = mod.Stats[s];
                    string name = stats.Name(st.Id);
                    if (string.IsNullOrEmpty(name) || !name.StartsWith("map_", StringComparison.Ordinal))
                        continue;
                    int val = st.Min == st.Max
                        ? st.Min
                        : rng.Next(Math.Min(st.Min, st.Max), Math.Max(st.Min, st.Max) + 1);
                    if (val == 0) continue;
                    extra[st.Id] = extra.GetValueOrDefault(st.Id) + val;
                    addedAny = true;
                }
            }
            if (addedAny) picked++;
        }
    }

    internal Dictionary<uint, int> OnPlayerStatSources(Player player, Dictionary<uint, int> sources)
    {
        if (_disposed != 0) return sources;
        var cfg = _state.Current.EffectiveMirageRestored;
        if (!cfg.Enabled) return sources;
        if (!IsRecreatedMirage(player)) return sources;

        var mods = Game.MapModsOf(player);
        if (mods is null) return sources;

        // Wish for Power (MapModWishPlayersExplodeOnKill): enemies explode for 10% life as random element on kill
        int explodeChance = mods.Get(Stat.MapPlayerExplodeEnemiesFor10PctLifeAsRandomElementOnKillChancePct);
        if (explodeChance > 0)
        {
            sources[Stat.ExplodeEnemiesFor10PctLifeAsRandomElementOnKillChancePct] =
                sources.GetValueOrDefault(Stat.ExplodeEnemiesFor10PctLifeAsRandomElementOnKillChancePct) + explodeChance;
        }

        // Wish for Oases (MapModWishOasisGround): rapid Life & Mana regeneration while standing on an Oasis patch
        if (player.Instance is { } inst && TryBindSavedRun(inst, out var run))
        {
            double now = Game.AreaTime(player);
            var pos = player.Walk.Position(now);
            if (NeedsOasisFallback(run, pos.X, pos.Y, now))
            {
                int mag = Math.Max(10, mods.Get(Stat.MapGroundOasisBaseMagnitude));
                int regenPerMinPct = mag * 60; // 10%/sec = 600%/min
                sources[Stat.LifeRegenerationRatePerMinutePct] =
                    sources.GetValueOrDefault(Stat.LifeRegenerationRatePerMinutePct) + regenPerMinPct;
                sources[Stat.ManaRegenerationRatePerMinutePct] =
                    sources.GetValueOrDefault(Stat.ManaRegenerationRatePerMinutePct) + regenPerMinPct;
            }
        }

        return sources;
    }

    static List<string> ResolveWishBuffTemplatesForPlayer(Player player, MirageRunState run)
    {
        var result = new List<string>(4);
        var mods = Game.MapModsOf(player);
        var wishStats = run.Wish?.ExtraStats;

        bool HasStat(uint statId) =>
            (mods?.Get(statId) ?? 0) > 0
            || (wishStats is not null && wishStats.TryGetValue(statId, out int v) && v > 0);

        if (HasStat(Stat.MapPlayerHasAdrenaline)) result.Add(BuffTemplateAdrenaline);
        if (HasStat(Stat.MapPlayerHasOnslaught)) result.Add(BuffTemplateOnslaught);
        if (HasStat(Stat.MapFaridunProliferationBuff)) result.Add(BuffTemplateProliferation);
        if (HasStat(Stat.MapPlayerHasEchoingShrine)) result.Add(BuffTemplateEchoingShrine);
        if (HasStat(Stat.MapPlayerHasDivineShrine)) result.Add(BuffTemplateDivineShrine);
        return result;
    }

    void RefreshMirageWishBuffs(Player player, MirageRunState run)
    {
        if (player.Closed || player.LeavingArea || player.PlayerLife == 0) return;
        var templates = ResolveWishBuffTemplatesForPlayer(player, run);
        if (templates.Count == 0) return;

        for (int i = 0; i < templates.Count; i++)
        {
            string tpl = templates[i];
            if (!IsClientRegisteredBuffTemplate(tpl)) continue;
            try
            {
                var spec = Game.BuffFromTemplate(tpl);
                Game.GainTimedBuff(player, spec, WishBuffDurationSeconds);
            }
            catch (Exception ex)
            {
                _log($"[mirage] wish buff {tpl} skipped: {ex.Message}");
            }
        }
    }

    async Task PopulateWishExtrasAsync(
        Player player,
        AreaPopulated area,
        MirageRunState run,
        MirageRestoredConfig cfg,
        List<(int X, int Y)> placedSpots,
        bool[]? reach,
        byte level,
        Random rng)
    {
        var wish = run.Wish;
        if (wish is null) return;

        // 1. Wish for Oases: place 6 Oasis ground patches using Game.GroundKindOf("Oasis") + Game.PlaceHostileGround
        if (wish.ExtraStats.ContainsKey(Stat.MapGroundOasisBaseMagnitude))
        {
            var kind = Game.GroundKindOf(OasisGroundTypeName);
            var oasisSpots = new List<(int X, int Y)>(OasisPatchCount);
            for (int i = 0; i < OasisPatchCount; i++)
            {
                var spot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
                if (spot is not var (ox, oy)) break;
                placedSpots.Add((ox, oy));
                oasisSpots.Add((ox, oy));
            }
            lock (run.Gate) run.OasisPatches.Clear();
            var groundStats = new Dictionary<uint, int>
            {
                [Stat.LifeRegenerationRatePerMinutePct] = 600,
                [Stat.ManaRegenerationRatePerMinutePct] = 600,
            };
            foreach (var spot in oasisSpots)
            {
                double until = Game.AreaTime(player) + 3600.0;
                bool placed = false;
                if (kind is not null)
                {
                    var groundArea = player.Area;
                    try
                    {
                        await Game.PlaceHostileGround(player, OasisGroundOwnerId, kind, groundStats, spot, OasisGroundRadius, 3600.0);
                        placed = true;
                    }
                    catch (Exception ex)
                    {
                        _log($"[mirage] Oasis {spot}: {ex.Message}");
                    }
                    if (ReadOases is not null) placed = ReadOases(groundArea).Any(g =>
                        g.Owner == OasisGroundOwnerId && g.At == spot && g.Until > until - 3600.0);
                }
                lock (run.Gate) run.OasisPatches.Add(new(spot.X, spot.Y, placed, until));
            }
        }

        // 2. Wish for Risk (MapModWishAtlasPacks): spawn up to 12 AtlasUber-* packs
        if (wish.ExtraStats.TryGetValue(Stat.MapMirageContainsXAdditionalAtlasPacks, out int riskPacks) && riskPacks > 0)
        {
            var riskPackIds = ResolvePackIdsByPrefixes(AtlasRiskPackPrefixes);
            if (riskPackIds.Count > 0)
            {
                int count = Math.Clamp(riskPacks, 1, 12);
                for (int i = 0; i < count; i++)
                {
                    var spot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
                    if (spot is not var (rx, ry)) break;
                    placedSpots.Add((rx, ry));
                    string packId = riskPackIds[rng.Next(riskPackIds.Count)];
                    await SpawnPackVarietiesAtAsync(player, packId, rx, ry, level, packCount: rng.Next(4, 7), rng, reach);
                }
            }
        }

        // 3. Wish for Croaks (MapModWishFrogPacks): spawn 5 FaridunFrogPack packs
        if (wish.ExtraStats.TryGetValue(Stat.MapContainsXAdditionalToadPacks, out int frogPacks) && frogPacks > 0)
        {
            int count = Math.Clamp(frogPacks, 1, 10);
            for (int i = 0; i < count; i++)
            {
                var spot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
                if (spot is not var (fx, fy)) break;
                placedSpots.Add((fx, fy));
                int spawned = await SpawnPackVarietiesAtAsync(player, FaridunFrogPackId, fx, fy, level, packCount: 5, rng, reach);
                if (spawned == 0)
                    await TrySpawnSingleMonsterAsync(player, FaridunFrogMonsterId, level, MonsterRarity.Magic, fx, fy, reach);
            }
        }

        // 4. Wish for Titans (MapModWishStandaloneBosses): spawn 2 additional standalone Atlas Guardians / Bosses
        if (wish.ExtraStats.ContainsKey(Stat.MapMirageContainsAdditionalAtlasBosses))
        {
            bool spawn;
            lock (run.Gate) { spawn = !run.TitansReserved && run.TitanIds.Count < 2; if (spawn) run.TitansReserved = true; }
            if (spawn)
            {
                try
                {
                    for (int attempt = 0; attempt < 6; attempt++)
                    {
                        lock (run.Gate) if (run.TitanIds.Count >= 2) break;
                        var spot = PickMainMapSpot(player.Layout, area, placedSpots, rng, preferNearSpawn: false, reach: reach);
                        if (spot is not var (bx, by)) continue;
                        placedSpots.Add((bx, by));
                        string bossId = PickSupportedVariety(StandaloneAtlasBossIds, rng);
                        if (string.IsNullOrEmpty(bossId)) break;
                        uint id = await TrySpawnSingleMonsterAsync(player, bossId, level, MonsterRarity.Unique, bx, by, reach);
                        if (id != 0) lock (run.Gate) { run.TitanIds.Add(id); SaveRun(run); }
                    }
                    if (run.TitanIds.Count < 2)
                        await ReportBossFailure(player, "Titans", run.TitanIds.Count, 2);
                }
                finally { lock (run.Gate) run.TitansReserved = false; }
            }
        }

        // 5. Wish for Prosperity (MapModWishGoldFountain): mark extra Opulent Volatiles burst on Fountain use
        if (wish.ExtraStats.ContainsKey(Stat.MapContainsGoldFountain))
        {
            lock (run.Gate) run.EnhancedGoldFountain = true;
        }
    }

    static string PickSupportedVariety(string[] candidates, Random rng)
    {
        if (candidates.Length == 0) return "";
        int start = rng.Next(candidates.Length);
        for (int offset = 0; offset < candidates.Length; offset++)
        {
            string id = candidates[(start + offset) % candidates.Length];
            if (Game.Monsters?.Find(id) is not null)
                return id;
        }
        return "";
    }

    async Task TrySpawnWishTerrorBossAsync(Player player, MirageRunState run, int chainX, int chainY, byte level, Random rng)
    {
        if (run.Wish?.ExtraStats.ContainsKey(Stat.MapBossSpawnStandalonePinnacle) != true) return;
        lock (run.Gate)
        {
            if (run.TerrorBossSpawned || run.TerrorReserved) return;
            run.TerrorReserved = true;
        }
        try
        {
            var reach = ComputeReachable(player.Layout, ResolveArrivalCell(player.Layout));
            for (int attempt = 0; attempt < 3; attempt++)
            {
                string pinnacleId = PickSupportedVariety(StandalonePinnacleBossIds, rng);
                if (string.IsNullOrEmpty(pinnacleId)) break;
                var pos = FindSpacedMainMapCell(player.Layout, chainX, chainY, 8, 16, [(chainX, chainY)], 6, reach, rng.Next(360), minClearanceRadius: 2);
                uint id = await TrySpawnSingleMonsterAsync(player, pinnacleId, level, MonsterRarity.Unique, pos.X, pos.Y, reach);
                if (id == 0) continue;
                lock (run.Gate) { run.TerrorId = id; run.TerrorBossSpawned = true; SaveRun(run); }
                string bossName = Game.Monsters?.Find(pinnacleId)?.Name ?? pinnacleId.Split('/')[^1];
                _log($"[mirage] {player.Layout.Id}: Wish for Terror summoned {bossName} at ({pos.X},{pos.Y})");
                await TellAsync(player, InGameText.L(
                    $"Желание Ужаса призвало пиннакл-босса {bossName}!",
                    $"Wish for Terror summoned a Pinnacle Boss, {bossName}!"));
                return;
            }
            await ReportBossFailure(player, "Terror", 0, 1);
        }
        finally { lock (run.Gate) run.TerrorReserved = false; }
    }

    async Task HandleWishOnMonsterKilledAsync(Player player, MirageRunState run, MonsterKill kill, MirageRestoredConfig cfg)
    {
        if (player.Closed || player.LeavingArea || kill.Monster.ObjectId == 0) return;
        var wish = run.Wish;
        if (wish is null) return;

        var rng = Game.AreaRng(player);
        byte level = (byte)Math.Clamp(kill.Monster.Level > 0 ? kill.Monster.Level : run.AreaLevel, 1, 100);
        int mx = kill.Monster.X;
        int my = kill.Monster.Y;

        // 1. Wish for Rebirth (MapModWishRevivingMonsters): non-unique non-reborn monsters revive once
        if (wish.ExtraStats.TryGetValue(Stat.MapMonsterChancePctToReviveOnDeath, out int baseRevivePct)
            && baseRevivePct > 0
            && kill.Monster.Rarity != MonsterRarity.Unique
            && !string.Equals(kill.Monster.VarietyId, GoldenVolatileMonsterId, StringComparison.OrdinalIgnoreCase))
        {
            bool canRevive;
            lock (run.Gate)
                canRevive = !run.RebornMonsterIds.Contains(kill.Monster.ObjectId);
            if (canRevive)
            {
                double sigilMult = ComputeSigilEffectMultiplier(cfg, run.ActiveSigil, wish);
                double chance = Math.Clamp((baseRevivePct * sigilMult) / 100.0, 0.0, 0.85);
                if (rng.NextDouble() < chance)
                {
                    uint revivedId = await TrySpawnSingleMonsterAsync(player, kill.Monster.VarietyId, level, kill.Monster.Rarity, mx, my);
                    if (revivedId != 0)
                    {
                        RememberSpawn(run, revivedId, reborn: true);
                    }
                }
            }
        }

        // 2. Wish for Pursuit (MapModWishGoldenVolatiles): chance on death to spawn an Opulent Volatile bursting into Gold
        if (wish.ExtraStats.TryGetValue(Stat.MapMonsterGoldenVolatileOnDeathChancePct, out int volatilePct)
            && volatilePct > 0
            && !string.Equals(kill.Monster.VarietyId, GoldenVolatileMonsterId, StringComparison.OrdinalIgnoreCase))
        {
            double sigilMult = ComputeSigilEffectMultiplier(cfg, run.ActiveSigil, wish);
            double chance = Math.Clamp((volatilePct * sigilMult) / 100.0, 0.0, 0.50);
            if (rng.NextDouble() < chance)
            {
                uint volId = await TrySpawnSingleMonsterAsync(player, GoldenVolatileMonsterId, level, MonsterRarity.Normal, mx, my);
                if (volId != 0)
                {
                    RememberSpawn(run, volId, reborn: false);
                }
            }
        }
    }

    static bool IsMirageJewelCacheKind(string kind) =>
        kind is "jewel_bronze" or "jewel_silver" or "jewel_gold" or "unique_jewel";

    internal static ItemDrops.Drop? TryRollJewelDrop(ItemCatalog items, ItemRolls? rolls, UniqueCatalog? uniques,
        byte areaLevel, bool forceUnique, bool preferRare, Random rng, ItemDrops? drops, DropContext? context,
        bool allowEncounterOnly, bool preserveUnique = false)
    {
        if (forceUnique && uniques is not null && drops is not null)
        {
            var pool = uniques.All.Where(u =>
                items.ById(u.BaseTypeId) is { Supported: true, Class: "Jewel" or "AbyssJewel" } type
                && ItemDrops.Droppable(type)
                && (drops.IsDropEligibleUnique(u, areaLevel, context)
                    || allowEncounterOnly && u.EncounterOnly && !u.Corrupted && type.DropLevel <= areaLevel)).ToArray();
            for (int i = 0; i < 4 && pool.Length != 0; i++)
            {
                if (drops.PickUnique(pool, rng, areaLevel, context) is not { } def) break;
                if (items.ById(def.BaseTypeId) is { Supported: true } ubt && uniques.Create(def with { ItemLevel = areaLevel }, rng) is { } created)
                    return new ItemDrops.Drop(created with { Identified = false }, ubt);
            }
        }
        if (forceUnique && preserveUnique) return null;

        var jewelBases = items.All
            .Where(t => t.Supported && t.Class is "Jewel" or "AbyssJewel" && ItemDrops.Droppable(t))
            .ToArray();
        if (jewelBases.Length == 0) return null;
        var baseType = jewelBases[rng.Next(jewelBases.Length)];
        var item = ItemCatalog.Create(baseType) with { ItemLevel = areaLevel };
        var rarity = preferRare ? ItemRarity.Rare : (rng.Next(100) < 60 ? ItemRarity.Rare : ItemRarity.Magic);
        if (rolls is not null)
            item = rolls.Roll(item, rarity, rng) with { Identified = false };
        else
            item = item with { Rarity = rarity, Identified = false };
        return new ItemDrops.Drop(item, baseType);
    }

    void ApplyWishDropTransformationsAndSigilDrops(
        DropRoll roll,
        MirageRunState run,
        MirageRestoredConfig cfg,
        ItemCatalog items,
        ItemRolls? rolls,
        UniqueCatalog? uniques,
        ItemDrops itemDrops,
        byte ilvl,
        Random rng,
        List<ItemDrops.Drop> drops)
    {
        var wish = run.Wish;
        bool isAnomalyMonster;
        bool isGoldenVolatile;
        lock (run.Gate)
        {
            isAnomalyMonster = run.AnomalyMonsterIds.Contains(roll.Monster.ObjectId);
            isGoldenVolatile = run.VolatileMonsterIds.Contains(roll.Monster.ObjectId)
                || string.Equals(roll.Monster.VarietyId, GoldenVolatileMonsterId, StringComparison.OrdinalIgnoreCase);
        }

        // 1. Opulent Volatile (Wish for Pursuit / Gold Fountain): erupts into rich Gold piles on death
        if (isGoldenVolatile && items.ById(ItemDrops.GoldId) is { Supported: true } goldType)
        {
            int piles = rng.Next(2, 5);
            for (int p = 0; p < piles; p++)
            {
                ushort amt = (ushort)Math.Clamp((int)Math.Round(rng.Next(ilvl * 12, ilvl * 26 + 1) * cfg.RewardMultiplier), 1, Math.Max(1, (int)goldType.MaxStack));
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(goldType) with { StackSize = amt }, goldType));
            }
        }

        // 2. Active Djinn Sigil effects on Astral Anomaly monsters
        if (isAnomalyMonster)
        {
            // Sigil of Kelari: +500% Gold from Astral Anomaly monsters (scaled by SigilWeightBonusPct)
            if (run.EffectiveSigil == MirageDjinnSigil.Kelari)
            {
                double goldMult = ComputeKelariAnomalyGoldMultiplier(cfg, run) * cfg.RewardMultiplier;
                if (itemDrops.Gold(ilvl, roll.Monster.Rarity, rng, goldMult) is { } bonusGold)
                    drops.Add(bonusGold);
            }

            // All 3 Sigils: rare chance for Astral Anomaly monsters to drop their signature Djinn Coin (Skill / Knowledge / Power)
            if (ResolveSigilCoinItemId(run.EffectiveSigil) is { } sigilCoinId
                && items.ById(sigilCoinId) is { Supported: true } coinType
                && cfg.WishCoinsDropMultiplier > 0.0)
            {
                double sigilScale = 1.0 + Math.Clamp(cfg.SigilWeightBonusPct, 0.0, MirageRestoredConfig.MaxSigilWeightBonusPct) / 100.0;
                double baseCoinChance = roll.Monster.Rarity switch
                {
                    MonsterRarity.Unique => 0.25,
                    MonsterRarity.Rare => 0.12,
                    MonsterRarity.Magic => 0.045,
                    _ => 0.015,
                };
                double finalChance = Math.Clamp(baseCoinChance * sigilScale * cfg.WishCoinsDropMultiplier * cfg.RewardMultiplier, 0.0, 1.0);
                if (finalChance >= 1.0 || rng.NextDouble() < finalChance)
                    drops.Add(new ItemDrops.Drop(ItemCatalog.Create(coinType) with { ItemLevel = ilvl }, coinType));
            }
        }

        if (wish is null) return;

        // 3. Wish for Glittering (MapModWishGemToQualityGem): skill & support gems drop with 10-20% quality
        bool qualityGems = wish.ExtraStats.ContainsKey(Stat.MapActiveSkillToQualityActiveSkill)
            || wish.ExtraStats.ContainsKey(Stat.MapSupportToQualitySupport);

        // 4. Wish for Glyphs (MapModWishScrollConversion): Wisdom/Portal scrolls convert to real Currency
        bool convertScrolls = wish.ExtraStats.ContainsKey(Stat.MapWisdomScrollsDropAsCurrencyInstead)
            || wish.ExtraStats.ContainsKey(Stat.MapPortalScrollsDropAsCurrencyInstead);

        // 5. Wish for Trinkets (MapModWishJewelleryConversion): Ring/Amulet/Belt drops convert to Jewels
        bool convertJewellery = wish.ExtraStats.ContainsKey(Stat.MapJewelleryDropAsJewelsInstead);

        // 6. Wish for Horizons (MapModWishMoreMapDrops): +100% more Map drops (scaled)
        int extraMapDropPct = wish.ExtraStats.GetValueOrDefault(Stat.MapMapDropChancePlusPctFinalFromFaridunWish);

        List<ItemDrops.Drop>? extraMaps = null;

        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            if (qualityGems && (d.Type.Class is "Active Skill Gem" or "Support Skill Gem") && d.Item.Quality < 10)
            {
                byte q = (byte)rng.Next(10, 21);
                drops[i] = d with { Item = d.Item with { Quality = q } };
                d = drops[i];
            }

            if (convertScrolls && (string.Equals(d.Type.Id, WisdomScrollItemId, StringComparison.Ordinal)
                || string.Equals(d.Type.Id, PortalScrollItemId, StringComparison.Ordinal)))
            {
                if (itemDrops.CurrencyDrop(ilvl, rng, excludeScrolls: true) is { } cur)
                {
                    // Glyphs exchanges one already-stacked scroll entry for one currency unit.
                    d = cur with { Item = cur.Item with { StackSize = 1 } };
                    drops[i] = d;
                }
            }

            if (convertJewellery && d.Type.Class is "Ring" or "Amulet" or "Belt")
            {
                bool isUniq = d.Item.Rarity == ItemRarity.Unique;
                if (TryRollJewelDrop(items, rolls, uniques, ilvl, forceUnique: isUniq, preferRare: d.Item.Rarity == ItemRarity.Rare, rng,
                    itemDrops, roll.Context, cfg.AllowEncounterOnlyJewels, preserveUnique: true) is { } jewel)
                {
                    drops[i] = jewel;
                    d = jewel;
                }
            }

            if (extraMapDropPct > 0 && d.Type.Class is "Map" or "MapKey")
            {
                double sigilMult = ComputeSigilEffectMultiplier(cfg, run.ActiveSigil, wish);
                double bonusChance = Math.Clamp((extraMapDropPct * sigilMult) / 100.0, 0.0, 2.0);
                int guaranteedExtra = (int)Math.Floor(bonusChance);
                double rem = bonusChance - guaranteedExtra;
                int copies = guaranteedExtra + (rng.NextDouble() < rem ? 1 : 0);
                int tier = Math.Clamp(ilvl - 67, 1, 16);
                for (int c = 0; c < copies; c++)
                {
                    if (itemDrops.Map(ilvl, MonsterRarity.Unique, tier, rng, chanceFactor: 100.0) is { } mapDrop)
                        (extraMaps ??= []).Add(mapDrop);
                }
            }
        }

        if (extraMaps is not null)
            drops.AddRange(extraMaps);
    }

    static void AddWishSpecificCacheDrops(
        Player? player,
        ItemCatalog items,
        ItemRolls? rolls,
        UniqueCatalog? uniques,
        ItemDrops? itemDrops,
        MirageRestoredConfig cfg,
        MirageWishDefinition wish,
        byte areaLevel,
        Random rng,
        List<ItemDrops.Drop> drops)
    {
        // Guaranteed named item (Coins, Djinn Vaal Orb, Stacked Deck, Fishing Rod)
        if (!string.IsNullOrEmpty(wish.GuaranteedItemId)
            && items.ById(wish.GuaranteedItemId) is { Supported: true } guaranteedType)
        {
            if (string.Equals(wish.GuaranteedItemId, StackedDeckItemId, StringComparison.Ordinal))
            {
                ushort decks = (ushort)Math.Clamp((int)Math.Round(rng.Next(6, 13) * cfg.RewardMultiplier), 1, Math.Max(1, (int)guaranteedType.MaxStack));
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(guaranteedType) with { ItemLevel = areaLevel, StackSize = decks }, guaranteedType));
            }
            else
            {
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(guaranteedType) with { ItemLevel = areaLevel }, guaranteedType));
            }
        }

        switch (wish.BonusCacheKind)
        {
            case "scarab" when itemDrops is not null:
            {
                int count = Math.Clamp((int)Math.Round(3 * cfg.RewardMultiplier), 1, 10);
                for (int i = 0; i < count; i++)
                {
                    if (itemDrops.Scarab(rng, areaLevel) is { } sc) drops.Add(sc);
                }
                break;
            }
            case "card" when items.ById(StackedDeckItemId) is { Supported: true } deckType && string.IsNullOrEmpty(wish.GuaranteedItemId):
            {
                ushort amt = (ushort)Math.Clamp((int)Math.Round(rng.Next(3, 7) * cfg.RewardMultiplier), 1, Math.Max(1, (int)deckType.MaxStack));
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(deckType) with { ItemLevel = areaLevel, StackSize = amt }, deckType));
                break;
            }
            case "maps" when itemDrops is not null:
            {
                int tier = Math.Clamp(areaLevel - 67, 1, 16);
                int count = Math.Clamp((int)Math.Round(3 * cfg.RewardMultiplier), 1, 8);
                for (int i = 0; i < count; i++)
                {
                    if (itemDrops.Map(areaLevel, MonsterRarity.Unique, tier, rng, chanceFactor: 100.0) is { } mp) drops.Add(mp);
                }
                break;
            }
            case "unique_map" when itemDrops is not null:
            {
                if (itemDrops.UniqueMapDrop(areaLevel, rng) is { } uMap)
                    drops.Add(uMap);
                else if (itemDrops.Map(areaLevel, MonsterRarity.Unique, Math.Clamp(areaLevel - 67, 1, 16), rng, chanceFactor: 100.0) is { } fallbackMap)
                    drops.Add(fallbackMap);
                break;
            }
            case "astrolabe":
            {
                if (PickRandomAstrolabe(items, rng) is { } astro)
                    drops.Add(new ItemDrops.Drop(ItemCatalog.Create(astro) with { ItemLevel = areaLevel }, astro));
                break;
            }
            case "gold" when items.ById(ItemDrops.GoldId) is { Supported: true } goldType:
            {
                ushort amount = (ushort)Math.Clamp((int)Math.Round(areaLevel * 45 * cfg.RewardMultiplier), 1, Math.Max(1, (int)goldType.MaxStack));
                drops.Add(new ItemDrops.Drop(ItemCatalog.Create(goldType) with { StackSize = amount }, goldType));
                break;
            }
            case "jewel_bronze" or "jewel_silver" or "jewel_gold" or "unique_jewel":
            {
                int count = wish.BonusCacheKind switch
                {
                    "jewel_bronze" => 2,
                    "jewel_silver" => 3,
                    "jewel_gold" => 4,
                    _ => 1,
                };
                bool forceUnique = wish.BonusCacheKind == "unique_jewel";
                bool preferRare = wish.BonusCacheKind is "jewel_silver" or "jewel_gold";
                for (int i = 0; i < count; i++)
                {
                    if (TryRollJewelDrop(items, rolls, uniques, areaLevel, forceUnique: forceUnique && i == 0, preferRare: preferRare, rng,
                        itemDrops, DropContext.Container(areaId: player?.Layout.Id ?? "", leagueId: player?.LeagueModule?.Id ?? "Standard",
                            hardMode: player?.LeagueModule?.HardMode ?? false), cfg.AllowEncounterOnlyJewels) is { } jw)
                        drops.Add(jw);
                }
                break;
            }
            case "currency" or "vaal" when itemDrops is not null:
            {
                int count = Math.Clamp((int)Math.Round(3 * cfg.RewardMultiplier), 1, 10);
                for (int i = 0; i < count; i++)
                {
                    if (itemDrops.CurrencyDrop(areaLevel, rng, excludeScrolls: true) is { } cur)
                        drops.Add(cur);
                }
                break;
            }
        }
    }
}
