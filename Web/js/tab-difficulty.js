// ===== TAB 12: DIFFICULTY (UNIFIED) & CAMPAIGN =====
let difficultyLoaded = false;
let difficultyState = null; // { config, activeCount, monsterCount, campaignCount, categories, areaLevelPresets, bossCategories, configuredBossesMeta, leagueMechanicsMeta, passiveQuests, quickPresets }
let difficultySaved = null; // Normalized last saved snapshot of config.monsters
let campaignDifficultySaved = null; // Normalized last saved snapshot of { campaign, paragon }
let campaignOnlySaved = null;
let paragonSaved = null;
const PARAGON_DEFAULTS = {
  enabled: false,
  maxLevel: 120,
  baseXpFor101: 50000000,
  xpGrowthFactor: 1.25,
  passivePointsPerLevel: 1,
  flatLifePerLevel: 0,
  allAttributesPerLevel: 0,
  iiqPctPerLevel: 0,
  announceLevelUp: true,
};
const CAMPAIGN_DEFAULTS = {
  enabled: false,
  actsXpMultiplier: 1,
  actsLootQuantityMultiplier: 1,
  actsLootRarityMultiplier: 1,
  kitavaPenaltyMode: 'vanilla',
  kitavaCustomCompensationPct: 0,
  deathPenaltyActsPct: null,
  deathPenaltyMapsPct: null,
  campaignChestDensityMultiplier: 1,
  disableCampaignDoors: false,
  disableDropLevelPenalty: false,
  campaignCardChancePct: null,
  campaignMapDropMultiplier: 1,
  autoUnlockCampaignWaypoints: false,
  questGemsAllClasses: false,
  newCharacterStartingLevel: 1,
  newCharacterBonusRefundPoints: 0,
  bonusPassivesPerQuest: 0,
  flatBonusPassives: 0,
  flatBonusRefundPoints: 0,
  flatBonusAtlasPoints: 0,
  atlasObjectiveBonusPct: 0,
};
let dcDraft = null;         // Mutable draft of config.monsters across all 4 Difficulty subtabs
let dcBossMetaCache = new Map(); // bossKey -> { key, category, nameRu, nameEn, subtitleRu, subtitleEn, isUber, isMultiPhase, phaseCount }
let dcBossSearchCategory = 'all';
let dcBossSearchQuery = '';
let dcBossSearchResults = [];
let dcBossSearchLoading = false;
let dcBossSearchLoaded = false;
let dcBossSearchTimer = null;
let dcLeagueFilterGroup = 'all';
let dcLeagueSearchQuery = '';
let dcActiveSubtab = 'base';
const difficultyRequest = latestRequest();
const dcBossSearchRequest = latestRequest();

const DC_SVG = {
  global: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7"><path d="M12 3l8 4v6c0 5-3.5 7.5-8 9-4.5-1.5-8-4-8-9V7l8-4z"/><path d="M12 8v8M8 12h8"/></svg>',
  extra: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7"><path d="M13 2L4 14h7l-1 8 10-12h-7l0-8z"/></svg>',
  player: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7"><circle cx="12" cy="8" r="4"/><path d="M5 20a7 7 0 0114 0"/><path d="M17 5l4 4M21 5l-4 4"/></svg>',
  density: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7"><circle cx="7" cy="7" r="2.5"/><circle cx="17" cy="7" r="2.5"/><circle cx="7" cy="17" r="2.5"/><circle cx="17" cy="17" r="2.5"/><circle cx="12" cy="12" r="2.5"/></svg>',
  profiles: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7"><path d="M4 6h16M4 12h16M4 18h16"/><circle cx="9" cy="6" r="2" fill="currentColor"/><circle cx="15" cy="12" r="2" fill="currentColor"/><circle cx="11" cy="18" r="2" fill="currentColor"/></svg>',
  levels: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7"><path d="M4 19h16M6 16v-4M10 16V9M14 16V6M18 16V4"/></svg>',
  bosses: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7"><path d="M5 17l2-9 5 4 5-4 2 9H5z"/><path d="M7 20h10"/></svg>',
  leagues: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7"><circle cx="12" cy="12" r="8"/><path d="M12 4v16M4 12h16M6.5 6.5l11 11M17.5 6.5l-11 11"/></svg>',
};

const DC_LEAGUE_UI = {
  breach:      { ru: 'Разлом', icon: 'breach' },
  legion:      { ru: 'Легион', icon: 'legion' },
  delirium:    { ru: 'Делириум и Симулякр', icon: 'delirium' },
  harvest:     { ru: 'Жатва', icon: 'harvest' },
  expedition:  { ru: 'Экспедиция', icon: 'expedition' },
  essence:     { ru: 'Сущность', icon: 'essence' },
  blight:      { ru: 'Скверна', icon: 'blight' },
  abyss:       { ru: 'Бездна', icon: 'abyss' },
  ultimatum:   { ru: 'Ультиматум', icon: 'ultimatum' },
  strongbox:   { ru: 'Ларцы', icon: 'strongbox' },
  rogue_exile: { ru: 'Бродячие изгнанники', icon: 'anarchy' },
  beyond:      { ru: 'Потустороннее', icon: 'beyond' },
  harbinger:   { ru: 'Предвестники', icon: 'harbinger' },
  torment:     { ru: 'Мучение (духи)', icon: 'torment' },
  bestiary:    { ru: 'Бестиарий (Эйнар)', icon: 'bestiary' },
  incursion:   { ru: 'Вмешательство (Альва)', icon: 'incursion' },
  betrayal:    { ru: 'Предательство (Джун)', icon: 'betrayal' },
  settlers:    { ru: 'Поселенцы (Кингсмарч)', icon: 'settlers' },
  wildwood:    { ru: 'Диколесье (Виридианский лес)', icon: 'wildwood' },
  delve:       { ru: 'Спуск (Нико)', icon: 'delve' },
  heist:       { ru: 'Кража', icon: 'heist' },
  sanctum:     { ru: 'Запретное святилище', icon: 'sanctum' },
  deepwater:   { ru: 'Глубоководье (3.29)', icon: 'deepwater' },
  mercenary:   { ru: 'Наёмники', icon: 'mercenary' },
  synthesis:   { ru: 'Синтез', icon: 'synthesis' },
  vaal_side:   { ru: 'Побочные зоны Ваал', icon: 'vaal_side' },
};

const DC_I18N = {
  ru: {
    pageTitle: 'Сложность монстров и боссов',
    pageSub: 'Общие множители, усложнения игроков, уровни локаций, конкретные боссы и лиги.',
    save: 'Сохранить и применить',
    reset: 'Сбросить настройки',
    subBase: 'База и усложнения',
    subLevels: 'По уровню локации',
    subBosses: 'Конкретные боссы',
    subLeagues: 'Лиговые механики',
    subCampaign: 'Акты',
    subFast: 'Ускорение',
    subParagon: 'Парагон (101–120)',
    subSkip: 'Пропуск',
    lgTagMap: 'Карта',
    lgTagEndgame: 'Эндгейм',
    xpComboTitle: 'Итог в боях актов 1–10:',
    xpComboFormula: (a, f) => `Акты ×${a} × Ускорение ×${f}`,
    xpComboStackWarn: 'Оба множителя перемножаются!',
    xpComboJumpFast: 'Ускорение ↗',
    xpComboJumpActs: 'Акты ↗',
    doorQolHint: 'Убирает двери при генерации зон. Чтобы двери оставались, но открывались сами (~30 кл.):',
    doorQolBtn: 'Автооткрытие в QoL ↗',
    mMasterTitle: 'Единая сложность монстров',
    mMasterOn: 'Включить настройку сложности',
    mMasterHint: 'Действует в актах, на картах, в T17, Delve, Heist, Sanctum и на аренах боссов. По умолчанию выключено.',
    mMasterOffBadge: 'Выключено (ваниль)',
    mMasterOnBadge: 'Активно',
    mQuickPresets: 'Пресеты:',
    liveTitle: "База до уровня, лиг и босса",
    liveFormula: "ХП × · урон в п.п. · атака и ходьба отдельно",
    liveStackNote: "Фактор ХП и урона ограничен диапазоном 0,1–50. Лиги учитывают обе крайности. Урон ×2 вносит +100 п.п. в increased, отдельного more нет. При исходных +100% это ×1,5 к удару. ХП умножается отдельно.",
    idolWarn: 'Включено «Усложнение карт Идолами» — на картах Атласа оно дополнительно усиливает ХП и урон монстров поверх этих множителей.',
    idolOpenBtn: 'Идолы ↗',
    lvlGap84Warn: 'Уровни 84+ (T17, вершинные и убер-арены) не покрыты активными правилами — для них применится база 100%. Добавьте тир «Эндгейм / T17+ и Уберы (84–100)» выше.',
    liveNormal: 'Обычный монстр',
    liveRare: 'Редкий монстр',
    liveMapBoss: 'Босс карты',
    livePinnacle: 'Вершинный босс',
    liveHp: 'ХП',
    liveDmg: "Урон, п.п.",
    liveSpd: "Атака / чары",
    moveOnly: 'Ходьба', limitHp: 'Ограничить добавку к ХП', hpCeiling: 'Предел ХП (не снижает базу)',
    dpsLimit: 'Предел модельного DPS относительно карты без сложности (×1–100, 0 выкл.)',
    dpsExplain: 'Модель сервера — 1 000 физического урона, базовый интервал 1 секунда, без критов и защиты. Предел ограничивает прибавки к урону и скорости атаки и чар. Умения с другими параметрами могут давать другой DPS.',
    probeLabel: 'Последняя проба сервера', saturations: 'срабатываний предела ХП', castRate: 'чары', capped: 'DPS ограничен',
    mGlobalTitle: 'Общие множители монстров',
    mGlobalSub: 'Применяются ко всем врагам во всех зонах',
    mGlobalHp: 'Глобальный множитель ХП (×)',
    mGlobalDmg: "Коэффициент добавки к урону (×)",
    mGlobalSpd: 'Глобальная скорость (+%)',
    mGlobalCritC: 'Глобальный шанс крита (+%)',
    mGlobalCritM: 'Глобальный множитель крита (+%)',
    mExtraTitle: 'Дополнительный урон и снаряды монстров',
    mExtraSub: 'Стихийный и хаос-урон от физы (все зоны) + снаряды (только карты)',
    plFire: '+% физ. урона как Огонь',
    plCold: '+% физ. урона как Холод',
    plLight: '+% физ. урона как Молния',
    plChaos: '+% физ. урона как Хаос',
    plProj: 'Доп. снаряды монстров (+0..4)',
    plMapsOnly: 'Только карты',
    plPlayerTitle: 'Усложнения для игроков',
    plPlayerSub: 'Синхронизируются с окном персонажа (C) и Tab-оверлеем карты',
    plElePen: '-% ко всем стихийным резистам',
    plChaosPen: '-% к сопротивлению хаосу',
    plDmgTaken: '+% получаемого игроком урона',
    plRecMinus: '-% скорости восстановления здоровья',
    plOverlayOn: 'Показывать активные правила сложности в Tab-оверлее карты',
    mCatTitle: 'Профили категорий монстров и боссов',
    mCatHint: 'Базовые здоровье и урон равны 100%. Скорость, сопротивления и криты стартуют с 0%.',
    mCatResetAll: 'Базовые',
    mCatResetRow: 'Сбросить категорию',
    thCat: 'Категория', thHp: 'ХП %', thDmg: 'Урон %', thAtkSpd: 'Ск. ат/к %', thMs: 'Бег %', thEleRes: 'Стих. рез %', thChaosRes: 'Хаос рез %', thCritC: 'Крит ш. %', thCritM: 'Крит м. %', thActions: '',
    mDensTitle: 'Моды монстров и плотность групп',
    mDensSub: 'Настройка количества аффиксов, размера и редкости групп',
    mDensMapsSub: 'Только карты',
    mDensGlobalSub: 'Все зоны и акты',
    mMapMagicMods: 'Доп. модов у Магических',
    mMapRareMods: 'Доп. модов у Редких',
    mMapPackSize: 'Размер групп на картах (+%)',
    mMapExtraNorm: 'Доп. обычных групп',
    mMapExtraMag: 'Доп. магических групп',
    mMapExtraRare: 'Доп. редких групп',
    mPackDensMult: 'Плотность групп (×)',
    mPackSizeMult: 'Размер групп (×)',
    mCampMagPct: 'Шанс магич. · Акты (%)',
    mCampRarePct: 'Шанс редк. · Акты (%)',
    mMapMagPct: 'Шанс магич. · Карты (%)',
    mMapRarePct: 'Шанс редк. · Карты (%)',
    mDefaultHint: v => `по умолч. ${v}%`,
    lvlTitle: 'Сложность по уровню локации (1–100)',
    lvlSub: "Сервер проверяет уровень монстра. В оверлее Tab используется уровень карты или зоны, он может отличаться.",
    lvlOverlapRule: 'Правило перекрытия: если диапазоны пересекаются, применяется первое сверху активное (изменённое) правило. Меняйте приоритет кнопками ↑ / ↓.',
    lvlQuickTiers: 'Готовые тиры:',
    lvlAddCustom: '+ Добавить свой диапазон',
    lvlResetAll: 'Очистить всё',
    lvlCoverageLbl: 'Покрытие уровней 1–100:',
    lvlEmpty: 'Диапазоны уровней ещё не добавлены. Выберите готовый тир выше или нажмите «+ Добавить свой диапазон».',
    lvlColOrder: '#', lvlColName: 'Название', lvlColMin: 'От', lvlColMax: 'До', lvlColSpd: 'Скор. %',
    lvlOverlapWarn: 'Перекрытие',
    lvlCustomName: (a, b) => `Диапазон ${a}–${b}`,
    lvlUp: 'Выше', lvlDown: 'Ниже', lvlResetRow: 'Сбросить значения', lvlDeleteRow: 'Удалить диапазон',
    bossTitle: 'Точечная настройка конкретных боссов',
    bossSub: 'Настройте отдельных боссов из базы игры. Для многофазных боссов (Сирус, Мейвен, Китава, Катарина, Лиция и др.) правка автоматически действует на все фазы боя.',
    bossSearchPh: 'Поиск босса по имени или локации (Сирус, Мейвен, Дарессо, Китава...)...',
    bossCatAll: 'Все',
    bossCatalogCount: n => `В каталоге: ${n}`,
    bossAdd: '+ Добавить',
    bossAdded: 'Добавлен',
    bossUberBadge: 'УБЕР',
    bossMultiPhase: 'Многофазный',
    bossNoSearchHits: 'По вашему запросу боссы не найдены.',
    bossLoading: 'Поиск боссов...',
    bossConfiguredTitle: 'Настроенные боссы',
    bossEmpty: 'По умолчанию список пуст — все боссы используют глобальные множители и профили категорий. Найдите нужного босса выше и нажмите «+ Добавить».',
    bossModeLbl: 'Режим расчёта:',
    bossModeMultiply: 'Умножать на общую сложность',
    bossModeReplace: 'Заменить базовый профиль категории',
    bossExtraFire: '+Огонь %', bossExtraCold: '+Холод %', bossExtraLight: '+Молния %', bossExtraChaos: '+Хаос %',
    bossResetOne: 'Сбросить', bossRemoveOne: 'Убрать',
    lgTitle: 'Сложность конкретных лиговых механик',
    lgSub: "При совпадении нескольких лиг для ХП и урона берутся сильнейшее усиление и сильнейшее ослабление вместе. Например, ×2 и ×0,5 дают ×1. Для скорости, сопротивлений и критических ударов выбирается наибольшая по модулю поправка к каждому стату.",
    lgSearchPh: 'Поиск лиговой механики...',
    lgGrpAll: 'Все',
    lgGrpMap: 'Встречи на картах',
    lgGrpEndgame: 'Эндгейм-режимы',
    lgGrpMod: 'Только изменённые',
    lgResetAll: 'Базовые',
    lgResetOne: 'Базовые',
    lgModBadge: 'ИЗМ',
    lgEmptyFiltered: 'Нет механик по выбранному фильтру.',
    lgActiveCount: (m, tot) => `Изменено: ${m} из ${tot}`,
    modTag: 'ИЗМ',
    baseTag: 'База',
    basePrefix: 'База',
    cMasterTitle: 'Прогрессия актов 1–10',
    cMasterOn: 'Включить настройки кампании и бонусных очков',
    cWarnMaster: 'Настройки ниже не действуют, пока выключен главный переключатель кампании выше.',
    cEnableNow: 'Включить сейчас',
    cRatesTitle: 'Опыт, добыча, штраф Китавы и штраф при смерти',
    cActsXp: 'Множитель опыта в актах (×)',
    cActsIiq: 'Множитель количества лута в актах (IIQ ×)',
    cActsIir: 'Множитель редкости лута в актах (IIR ×)',
    cKitavaMode: 'Штраф резистов Китавы (Акты 5 и 10)',
    cKitVanilla: 'Базовое значение (-30% / -60%)',
    cKitHalf: 'Половинный (-15% / -30%)',
    cKitNone: 'Без штрафа (0%)',
    cKitCustom: 'Ручная компенсация (+%)',
    cKitCustomVal: 'Ручная компенсация резистов (+%)',
    cDeathActs: 'Штраф XP при смерти в актах, % (пусто — по умолчанию, 0 — без штрафа)',
    cDeathMaps: 'Штраф XP при смерти на картах, % (пусто — по умолчанию, 0 — без штрафа)',
    cComfortTitle: 'Комфорт кампании и новые персонажи',
    cChestDens: 'Плотность сундуков в актах (×) — новая зона',
    cCardPct: 'Шанс гадальных карт в актах % (по умолч. 0.5)',
    cMapMult: 'Множитель дропа карт в актах (×)',
    cNoDoors: 'Отключить двери в актах (нужна новая зона)',
    cNoDropPen: 'Отключить штраф дропа за высокий уровень в актах',
    questGems: 'Квестовые камни для всех классов',
    questGemsHint: "Для NPC объединяются только камни с GemColour 1–4. У остальных наград сохраняются классы. Обычный режим и Ruthless разделены.",
    questGemsActive: 'Активно', questGemsOff: 'Выключено',
    questGemsConflict: 'Запрошено · таблицей владеет другой мод',
    questGemsRequested: 'Запрошено', questGemsOverwritten: 'Запрошено · таблица перезаписана', questGemsDraft: 'Черновик',
    questGemsError: 'Не удалось обновить таблицу наград',
    cAutoWp: 'Открывать путевые точки актов и Площади претендентов при входе (нужна смена зоны / перезаход)',
    cStartLvl: 'Стартовый уровень новых персонажей (1–100, только новые)',
    cStartRefund: 'Очки сброса для новых персонажей (только новые)',
    cPointsTitle: 'Дополнительные очки пассивных умений и Атласа',
    cQuestBonus: 'Доп. очки за задания с наградой в виде пассивных умений (0–3)',
    cQuestCount: n => `В базе найдено сюжетных квестов с наградой пассивками: ${n}`,
    cFlatPassives: 'Доп. очки пассивных умений для всех персонажей (0–30)',
    cFlatRefund: 'Доп. очки сброса (0–200)',
    cFlatAtlas: 'Доп. очки Атласа (0–40)',
    cAtlasObjPct: 'Бонус очков Атласа за закрытые цели (+0..100%)',
    pgMasterTitle: 'Уровни Парагона (101–120)',
    pgMasterOn: 'Включить Парагон',
    pgNote: 'Клиент показывает максимум 100-й уровень. Дальнейший опыт учитывает сервер. Очки можно тратить на дереве пассивных умений, бонусы видны в окне персонажа (C). Для проверки прогресса введите /paragon.',
    pgMaxLvl: 'Потолок сверх-уровня (100–120)',
    pgBaseXp: 'Опыт для 101-го уровня',
    pgGrowth: 'Множитель опыта за каждый следующий уровень',
    pgPtsPerLvl: 'Очков пассивного дерева за сверх-уровень',
    pgLifePerLvl: '+Макс. здоровья за сверх-уровень',
    pgAttrPerLvl: '+Ко всем атрибутам за сверх-уровень',
    pgIiqPerLvl: '+% IIQ за сверх-уровень',
    pgAnnounce: 'Объявлять в чат при получении нового сверх-уровня',
    pgPreviewTitle: 'Предпросмотр кривой опыта (101–120)',
    thPgLvl: 'Уровень', thPgReq: 'XP до уровня', thPgCum: 'Суммарный XP', thPgPts: 'Всего доп. пассивок',
    toastSaved: 'Настройки раздела применены.',
    toastReset: 'Возвращены стандартные настройки раздела.',
    toastPresetLoaded: name => `Пресет «${name}» загружен в форму. Нажмите «Сохранить и применить».`,
    confirmReset: 'Вернуть стандартные настройки сложности (база, уровни локаций, боссы и лиги)?',
  },
  en: {
    pageTitle: 'Monster & Boss Difficulty',
    pageSub: 'Global multipliers, player penalties, area-level ranges, specific bosses, and league mechanics.',
    save: 'Save & Apply',
    reset: 'Reset to Vanilla',
    subBase: 'Base & Penalties',
    subLevels: 'By Area Level',
    subBosses: 'Specific Bosses',
    subLeagues: 'League Mechanics',
    subCampaign: 'Acts',
    subFast: 'Fast Acts',
    subParagon: 'Paragon (101–120)',
    subSkip: 'Skip',
    lgTagMap: 'Map',
    lgTagEndgame: 'Endgame',
    xpComboTitle: 'Effective Acts 1–10 combat XP:',
    xpComboFormula: (a, f) => `Acts ×${a} × Fast Acts ×${f}`,
    xpComboStackWarn: 'Both multipliers stack multiplicatively!',
    xpComboJumpFast: 'Fast Acts ↗',
    xpComboJumpActs: 'Acts ↗',
    doorQolHint: 'Removes doors during zone generation. To keep doors and auto-open them on approach (~30 cells):',
    doorQolBtn: 'Auto-open in QoL ↗',
    mMasterTitle: 'Unified Monster Difficulty',
    mMasterOn: 'Enable difficulty settings',
    mMasterHint: 'Applies across acts, maps, T17, Delve, Heist, Sanctum, and boss arenas. Disabled by default.',
    mMasterOffBadge: 'Disabled (vanilla)',
    mMasterOnBadge: 'Active',
    mQuickPresets: 'Presets:',
    liveTitle: "Base before level, leagues and boss",
    liveFormula: "HP × · additive damage (pp) · attack and movement separately",
    liveStackNote: "HP and damage factors are limited to 0.1–50. Leagues use both extremes. Damage ×2 adds 100 percentage points to increased damage, with no separate more multiplier. Starting at +100% this gives ×1.5 per hit. HP scales separately.",
    idolWarn: 'Idol Map Scaling is active — on Atlas maps it adds extra monster HP and damage on top of these multipliers.',
    idolOpenBtn: 'Idols ↗',
    lvlGap84Warn: 'Levels 84+ (T17, Pinnacle, and Uber arenas) are not covered by active rules — they will use 100% base scaling. Add the "Endgame / T17+ & Ubers (84–100)" preset tier above.',
    liveNormal: 'Normal Monster',
    liveRare: 'Rare Monster',
    liveMapBoss: 'Map Boss',
    livePinnacle: 'Pinnacle Boss',
    liveHp: 'HP',
    liveDmg: "Damage, pp",
    liveSpd: "Attack / cast",
    moveOnly: 'Movement', limitHp: 'Limit added HP', hpCeiling: 'HP ceiling (preserves base life)',
    dpsLimit: 'Model DPS ceiling relative to this map without difficulty (×1–100, 0 off)',
    dpsExplain: 'Server model uses a 1,000 physical hit with a 1-second base interval before crits or defence. The ceiling limits added damage, attack and cast speed. Actual skill DPS may differ.',
    probeLabel: 'Last server sample', saturations: 'HP limits reached', castRate: 'casts', capped: 'DPS limited',
    mGlobalTitle: 'Global Monster Multipliers',
    mGlobalSub: 'Applies to all hostile enemies in every zone',
    mGlobalHp: 'Global HP Multiplier (×)',
    mGlobalDmg: "Damage contribution factor (×)",
    mGlobalSpd: 'Global Speed (+%)',
    mGlobalCritC: 'Global Crit Chance (+%)',
    mGlobalCritM: 'Global Crit Multiplier (+%)',
    mExtraTitle: 'Extra Monster Damage & Projectiles',
    mExtraSub: 'Extra elemental & chaos damage (all zones) + projectiles (maps only)',
    plFire: '+% Phys as Extra Fire',
    plCold: '+% Phys as Extra Cold',
    plLight: '+% Phys as Extra Lightning',
    plChaos: '+% Phys as Extra Chaos',
    plProj: 'Additional Monster Projectiles (+0..4)',
    plMapsOnly: 'Maps only',
    plPlayerTitle: 'Player Penalties',
    plPlayerSub: 'Synced to the character sheet (C) and Tab map overlay',
    plElePen: '-% All Elemental Resistances',
    plChaosPen: '-% Chaos Resistance',
    plDmgTaken: '+% Player Damage Taken',
    plRecMinus: '-% Life Recovery Rate',
    plOverlayOn: 'Show active difficulty rules in Tab map overlay',
    mCatTitle: 'Monster & Boss Category Profiles',
    mCatHint: 'Base life and damage are 100%. Speed, resistances and crit bonuses start at 0%.',
    mCatResetAll: 'Defaults',
    mCatResetRow: 'Reset category',
    thCat: 'Category', thHp: 'HP %', thDmg: 'Dmg %', thAtkSpd: 'Atk/Cast %', thMs: 'Move %', thEleRes: 'Ele Res %', thChaosRes: 'Chaos Res %', thCritC: 'Crit %', thCritM: 'Crit M %', thActions: '',
    mDensTitle: 'Monster Modifiers & Pack Density',
    mDensSub: 'Extra affixes, pack size, and magic/rare pack frequency',
    mDensMapsSub: 'Maps only',
    mDensGlobalSub: 'All zones & acts',
    mMapMagicMods: 'Extra Magic mods',
    mMapRareMods: 'Extra Rare mods',
    mMapPackSize: 'Map Pack Size (+%)',
    mMapExtraNorm: 'Extra Normal packs',
    mMapExtraMag: 'Extra Magic packs',
    mMapExtraRare: 'Extra Rare packs',
    mPackDensMult: 'Pack Density (×)',
    mPackSizeMult: 'Pack Size (×)',
    mCampMagPct: 'Magic pack · Acts (%)',
    mCampRarePct: 'Rare pack · Acts (%)',
    mMapMagPct: 'Magic pack · Maps (%)',
    mMapRarePct: 'Rare pack · Maps (%)',
    mDefaultHint: v => `default ${v}%`,
    lvlTitle: 'Difficulty by Area Level (1–100)',
    lvlSub: "Rules use the monster level. The Tab overlay uses the map or area level, which can differ.",
    lvlOverlapRule: 'Overlap rule: when ranges overlap, the first active (modified) rule from top to bottom applies. Reorder priority with ↑ / ↓.',
    lvlQuickTiers: 'Preset tiers:',
    lvlAddCustom: '+ Add Custom Range',
    lvlResetAll: 'Clear all',
    lvlCoverageLbl: 'Level 1–100 coverage:',
    lvlEmpty: 'No area-level ranges configured yet. Pick a preset tier above or click "+ Add Custom Range".',
    lvlColOrder: '#', lvlColName: 'Label', lvlColMin: 'Min', lvlColMax: 'Max', lvlColSpd: 'Spd %',
    lvlOverlapWarn: 'Overlap',
    lvlCustomName: (a, b) => `Range ${a}–${b}`,
    lvlUp: 'Move up', lvlDown: 'Move down', lvlResetRow: 'Reset values', lvlDeleteRow: 'Remove range',
    bossTitle: 'Specific Boss Overrides',
    bossSub: 'Tune individual bosses from the game catalog. Multi-phase encounters (Sirus, Maven, Kitava, Catarina, Lycia, etc.) automatically scale across every phase.',
    bossSearchPh: 'Search boss by name or area (Sirus, Maven, Daresso, Kitava...)...',
    bossCatAll: 'All',
    bossCatalogCount: n => `Catalog: ${n}`,
    bossAdd: '+ Add',
    bossAdded: 'Added',
    bossUberBadge: 'UBER',
    bossMultiPhase: 'Multi-phase',
    bossNoSearchHits: 'No bosses matched your query.',
    bossLoading: 'Searching bosses...',
    bossConfiguredTitle: 'Configured Bosses',
    bossEmpty: 'Empty by default — all bosses use global multipliers and category profiles. Search above and click "+ Add" to customize a boss.',
    bossModeLbl: 'Scaling mode:',
    bossModeMultiply: 'Multiply with overall difficulty',
    bossModeReplace: 'Replace base category profile',
    bossExtraFire: '+Fire %', bossExtraCold: '+Cold %', bossExtraLight: '+Light %', bossExtraChaos: '+Chaos %',
    bossResetOne: 'Reset', bossRemoveOne: 'Remove',
    lgTitle: 'League Mechanic Difficulty',
    lgSub: "For overlapping leagues, HP and damage combine the strongest increase and the strongest decrease. For example, ×2 and ×0.5 give ×1. Speed, resistances and critical stats each use the largest adjustment by absolute value.",
    lgSearchPh: 'Search league mechanic...',
    lgGrpAll: 'All',
    lgGrpMap: 'Map Encounters',
    lgGrpEndgame: 'Endgame Modes',
    lgGrpMod: 'Modified Only',
    lgResetAll: 'Defaults',
    lgResetOne: 'Defaults',
    lgModBadge: 'MOD',
    lgEmptyFiltered: 'No mechanics match the active filter.',
    lgActiveCount: (m, tot) => `Modified: ${m} of ${tot}`,
    modTag: 'MOD',
    baseTag: 'Base',
    basePrefix: 'Vanilla',
    cMasterTitle: 'Campaign (Acts 1–10) & Bonus Skill Points',
    cMasterOn: 'Enable campaign & bonus skill points rules',
    cWarnMaster: 'Settings below have no effect until the campaign master toggle above is enabled.',
    cEnableNow: 'Enable now',
    cRatesTitle: 'Experience, Loot, Kitava Penalty & Death Penalty',
    cActsXp: 'Acts XP Multiplier (×)',
    cActsIiq: 'Acts Loot Quantity Multiplier (IIQ ×)',
    cActsIir: 'Acts Loot Rarity Multiplier (IIR ×)',
    cKitavaMode: 'Kitava Resistance Penalty (Acts 5 & 10)',
    cKitVanilla: 'Vanilla (-30% / -60%)',
    cKitHalf: 'Half (-15% / -30%)',
    cKitNone: 'No Penalty (0%)',
    cKitCustom: 'Custom Compensation (+%)',
    cKitCustomVal: 'Custom Resistance Compensation (+%)',
    cDeathActs: 'Death XP Penalty in Acts % (blank=vanilla, 0=none)',
    cDeathMaps: 'Death XP Penalty in Maps % (blank=vanilla, 0=none)',
    cComfortTitle: 'Campaign Comfort & New Characters',
    cChestDens: 'Acts Chest Density Multiplier (×) — new zone',
    cCardPct: 'Acts Divination Card Chance % (default 0.5)',
    cMapMult: 'Acts Map Drop Multiplier (×)',
    cNoDoors: 'Disable campaign doors (requires new zone)',
    cNoDropPen: 'Disable high-level drop penalty in Acts',
    questGems: 'Quest gems for all classes',
    questGemsHint: "NPC offers combine only gems with GemColour 1–4. Other rewards retain their class restrictions. Normal and Ruthless remain separate.",
    questGemsActive: 'Active', questGemsOff: 'Off',
    questGemsConflict: 'Requested · another mod owns the table',
    questGemsRequested: 'Requested', questGemsOverwritten: 'Requested · table overwritten', questGemsDraft: 'Draft',
    questGemsError: 'Failed to update the reward table',
    cAutoWp: 'Auto-unlock all campaign waypoints on login (requires zone change / relog)',
    cStartLvl: 'New Character Starting Level (1–100, new chars only)',
    cStartRefund: 'New Character Bonus Refund Points (new chars only)',
    cPointsTitle: 'Bonus Character Passive Points & Atlas Points',
    cQuestBonus: 'Extra passives per campaign passive-point quest (+0..3)',
    cQuestCount: n => `Campaign passive-reward quests detected: ${n}`,
    cFlatPassives: 'Flat bonus passive points for all characters (+0..30)',
    cFlatRefund: 'Flat bonus refund (respec) points (+0..200)',
    cFlatAtlas: 'Flat bonus Atlas passive points (+0..40)',
    cAtlasObjPct: 'Bonus Atlas points from completed objectives (+0..100%)',
    pgMasterTitle: 'Paragon Super-Levels (101–120)',
    pgMasterOn: 'Enable Paragon super-levels',
    pgNote: 'The client displays up to level 100. The server tracks Paragon XP beyond that point. Spend points in the passive tree and view bonus stats on the character panel (C). Use /paragon to see progress.',
    pgMaxLvl: 'Max Paragon Level (100–120)',
    pgBaseXp: 'Base XP for Level 101',
    pgGrowth: 'XP Growth Factor per Level',
    pgPtsPerLvl: 'Passive Skill Points per Super-Level',
    pgLifePerLvl: '+Max Life per Super-Level',
    pgAttrPerLvl: '+All Attributes per Super-Level',
    pgIiqPerLvl: '+% IIQ per Super-Level',
    pgAnnounce: 'Announce Paragon level-ups in chat',
    pgPreviewTitle: 'XP Curve Preview (101–120)',
    thPgLvl: 'Level', thPgReq: 'XP Needed', thPgCum: 'Cumulative XP', thPgPts: 'Total Bonus Passives',
    toastSaved: 'Section settings applied.',
    toastReset: 'Section defaults restored.',
    toastPresetLoaded: name => `Preset "${name}" loaded into form. Click "Save & Apply" to activate.`,
    confirmReset: 'Restore default difficulty settings (base, area levels, bosses, and leagues)?',
  },
};

function dcT() { return DC_I18N[lang] || DC_I18N.ru; }

function dcFormatXp(n) {
  return new Intl.NumberFormat(lang === 'ru' ? 'ru-RU' : 'en-US', {
    notation: n >= 1000 ? 'compact' : 'standard', maximumFractionDigits: 2
  }).format(n);
}

function dcEnsureDraft(raw) {
  const m = raw ? structuredClone(raw) : {};
  m.enabled = !!m.enabled;
  m.limitHp = !!m.limitHp;
  m.maxMonsterHp = m.maxMonsterHp ?? 1500000000;
  m.maxDpsMultiplier = m.maxDpsMultiplier ?? 0;
  m.globalHpMultiplier = Number.isFinite(m.globalHpMultiplier) ? m.globalHpMultiplier : 1;
  m.globalDamageMultiplier = Number.isFinite(m.globalDamageMultiplier) ? m.globalDamageMultiplier : 1;
  m.globalSpeedPct = Number.isFinite(m.globalSpeedPct) ? m.globalSpeedPct : 0;
  m.globalCritChancePct = Number.isFinite(m.globalCritChancePct) ? m.globalCritChancePct : 0;
  m.globalCritMultiPct = Number.isFinite(m.globalCritMultiPct) ? m.globalCritMultiPct : 0;
  m.physAsExtraFirePct = Number.isFinite(m.physAsExtraFirePct) ? m.physAsExtraFirePct : 0;
  m.physAsExtraColdPct = Number.isFinite(m.physAsExtraColdPct) ? m.physAsExtraColdPct : 0;
  m.physAsExtraLightningPct = Number.isFinite(m.physAsExtraLightningPct) ? m.physAsExtraLightningPct : 0;
  m.physAsExtraChaosPct = Number.isFinite(m.physAsExtraChaosPct) ? m.physAsExtraChaosPct : 0;
  m.mapExtraProjectiles = Number.isFinite(m.mapExtraProjectiles) ? m.mapExtraProjectiles : 0;
  m.showInMapOverlay = m.showInMapOverlay !== false;
  m.playerPenalties = Object.assign({
    allEleResPenaltyPct: 0,
    chaosResPenaltyPct: 0,
    damageTakenPlusPct: 0,
    recoveryRateMinusPct: 0,
  }, m.playerPenalties || {});
  m.profiles = m.profiles || {};
  m.density = Object.assign({
    mapMagicExtraMods: 0, mapRareExtraMods: 0, mapPackSizePlusPct: 0,
    mapExtraNormalPacks: 0, mapExtraMagicPacks: 0, mapExtraRarePacks: 0,
    packDensityMultiplier: 1, packSizeMultiplier: 1,
    campaignMagicPackChancePct: null, campaignRarePackChancePct: null,
    mapMagicPackChancePct: null, mapRarePackChancePct: null,
  }, m.density || {});
  m.areaLevelRules = Array.isArray(m.areaLevelRules) ? m.areaLevelRules : [];
  m.bossOverrides = m.bossOverrides || {};
  m.leagueMechanics = m.leagueMechanics || {};
  return m;
}

function dcDefaultProfile() {
  return { hpPct: 100, damagePct: 100, attackCastSpeedPct: 0, moveSpeedPct: 0, allEleResPct: 0, chaosResPct: 0, critChancePct: 0, critMultiPct: 0 };
}

function dcDefaultBossOverride() {
  return {
    mode: 'multiply', hpPct: 100, damagePct: 100, attackCastSpeedPct: 0, moveSpeedPct: 0,
    allEleResPct: 0, chaosResPct: 0, critChancePct: 0, critMultiPct: 0,
    physAsExtraFirePct: 0, physAsExtraColdPct: 0, physAsExtraLightningPct: 0, physAsExtraChaosPct: 0,
  };
}

function dcDefaultLeagueProfile() {
  return { hpPct: 100, damagePct: 100, speedPct: 0, allEleResPct: 0, chaosResPct: 0, critChancePct: 0, critMultiPct: 0 };
}

function dcIsProfileModified(p) {
  if (!p) return false;
  return Math.abs((p.hpPct ?? 100) - 100) > 1e-6 || Math.abs((p.damagePct ?? 100) - 100) > 1e-6
    || (p.attackCastSpeedPct ?? 0) !== 0 || (p.moveSpeedPct ?? 0) !== 0
    || (p.allEleResPct ?? 0) !== 0 || (p.chaosResPct ?? 0) !== 0
    || (p.critChancePct ?? 0) !== 0 || (p.critMultiPct ?? 0) !== 0;
}

function dcIsLevelRuleModified(r) {
  if (!r) return false;
  return Math.abs((r.hpPct ?? 100) - 100) > 1e-6 || Math.abs((r.damagePct ?? 100) - 100) > 1e-6
    || (r.speedPct ?? 0) !== 0 || (r.allEleResPct ?? 0) !== 0 || (r.chaosResPct ?? 0) !== 0
    || (r.critChancePct ?? 0) !== 0 || (r.critMultiPct ?? 0) !== 0;
}

function dcIsBossModified(b) {
  if (!b) return false;
  return b.mode === 'replace_category'
    || Math.abs((b.hpPct ?? 100) - 100) > 1e-6 || Math.abs((b.damagePct ?? 100) - 100) > 1e-6
    || (b.attackCastSpeedPct ?? 0) !== 0 || (b.moveSpeedPct ?? 0) !== 0
    || (b.allEleResPct ?? 0) !== 0 || (b.chaosResPct ?? 0) !== 0
    || (b.critChancePct ?? 0) !== 0 || (b.critMultiPct ?? 0) !== 0
    || (b.physAsExtraFirePct ?? 0) !== 0 || (b.physAsExtraColdPct ?? 0) !== 0
    || (b.physAsExtraLightningPct ?? 0) !== 0 || (b.physAsExtraChaosPct ?? 0) !== 0;
}

function dcIsLeagueModified(lp) {
  if (!lp) return false;
  return Math.abs((lp.hpPct ?? 100) - 100) > 1e-6 || Math.abs((lp.damagePct ?? 100) - 100) > 1e-6
    || (lp.speedPct ?? 0) !== 0 || (lp.allEleResPct ?? 0) !== 0 || (lp.chaosResPct ?? 0) !== 0
    || (lp.critChancePct ?? 0) !== 0 || (lp.critMultiPct ?? 0) !== 0;
}

function difficultyDirtyCount() {
  if (!difficultyLoaded || !difficultySaved || !dcDraft) return 0;
  const curr = difficultyPayload('difficulty').monsters;
  return typeof bsSync !== 'undefined'
    ? bsSync.countDiffs(difficultySaved, curr)
    : (JSON.stringify(difficultySaved) === JSON.stringify(curr) ? 0 : 1);
}

function dcNotifyDraft() {
  if (typeof studioNav !== 'undefined') studioNav.refresh('difficulty');
  if (typeof bsSync !== 'undefined') bsSync.notify('difficulty', 'draft', 'difficulty');
}

function countDifficultyActive(filterKey) {
  if (!dcDraft) return 0;
  if (filterKey) {
    const lp = dcDraft.leagueMechanics?.[filterKey];
    if (!dcIsLeagueModified(lp)) return 0;
    let n = 0;
    if (Math.abs((lp.hpPct ?? 100) - 100) > 1e-6) n++;
    if (Math.abs((lp.damagePct ?? 100) - 100) > 1e-6) n++;
    if ((lp.speedPct ?? 0) !== 0) n++;
    if ((lp.allEleResPct ?? 0) !== 0) n++;
    if ((lp.chaosResPct ?? 0) !== 0) n++;
    if ((lp.critChancePct ?? 0) !== 0) n++;
    if ((lp.critMultiPct ?? 0) !== 0) n++;
    return n;
  }
  return Number(difficultyState?.monsterCount || 0);
}

async function loadDifficulty(scope = 'all') {
  const current = difficultyRequest.begin();
  const r = await apiRequest('/api/difficulty/state', { cache: 'no-store' }, current);
  if (!current() || !r.ok) return false;
  acceptDifficulty(r.data, difficultyLoaded ? scope : 'all', 'loaded');
  return true;
}

function acceptDifficulty(data, scope, notifyKind = 'loaded') {
  difficultyState = data;
  difficultyLoaded = true;
  if (scope !== 'campaign' && scope !== 'paragon' || !dcDraft) {
    dcDraft = dcEnsureDraft(data?.config?.monsters);
    difficultySaved = structuredClone(difficultyPayload('difficulty').monsters);
  }
  if (data?.configuredBossesMeta) {
    for (const [k, meta] of Object.entries(data.configuredBossesMeta)) {
      dcBossMetaCache.set(k, meta);
    }
  }
  renderDifficultyAll(scope);
  if (scope !== 'campaign' && scope !== 'paragon' && typeof studioNav !== 'undefined') studioNav.baseline('difficulty');
  if (scope !== 'difficulty' && scope !== 'paragon') {
    campaignOnlySaved = structuredClone(collectCampaignForm());
    if (typeof studioNav?.patchBaseline === 'function') studioNav.patchBaseline('campaign', { campaign: campaignOnlySaved });
    else if (typeof studioNav !== 'undefined') studioNav.baseline('campaign');
    updateCampaignXpCombo();
    if (notifyKind === 'saved' && typeof refreshV14ProgressionMeta === 'function') {
      refreshV14ProgressionMeta();
    } else if (typeof syncV14ProgressionDropPreview === 'function') {
      syncV14ProgressionDropPreview();
    }
  }
  if (scope !== 'difficulty' && scope !== 'campaign') {
    paragonSaved = structuredClone(collectParagonForm());
    if (typeof studioNav !== 'undefined') studioNav.baseline('paragon');
  }
  if (scope !== 'difficulty') {
    campaignDifficultySaved = {
      campaign: structuredClone(campaignOnlySaved || data?.config?.campaign || CAMPAIGN_DEFAULTS),
      paragon: structuredClone(paragonSaved || data?.config?.paragon || PARAGON_DEFAULTS),
    };
  }
  if (scope !== 'campaign' && scope !== 'paragon' && typeof bsSync !== 'undefined') bsSync.notify('difficulty', notifyKind, 'difficulty');
  if (dcActiveSubtab === 'bosses' && !dcBossSearchLoaded) {
    fetchDifficultyBossSearch();
  }
}

async function discardDifficulty() {
  if (!difficultySaved && !difficultyState) return loadDifficulty('difficulty');
  dcDraft = dcEnsureDraft(difficultySaved || difficultyState?.config?.monsters);
  renderDifficultyAll('difficulty');
  if (typeof studioNav !== 'undefined') studioNav.baseline('difficulty');
  if (typeof bsSync !== 'undefined') bsSync.notify('difficulty', 'discarded', 'difficulty');
  return true;
}

function showQuestPublication() {
  const tag = $('dcQuestGemsStatus'), input = $('dcQuestGems');
  if (!tag || !input || !difficultyState) return;
  const t = dcT(), status = difficultyState.questGemsStatus;
  const draft = input.checked !== !!difficultyState.questGemsRequested;
  const labels = { active: t.questGemsActive, conflict: t.questGemsConflict, error: t.questGemsError,
    requested: t.questGemsRequested, overwritten: t.questGemsOverwritten };
  tag.className = 'badge' + (status === 'active' ? ' ok' : status === 'disabled' ? '' : ' warn');
  tag.textContent = (draft ? t.questGemsDraft + ' · ' : '') + (labels[status] || t.questGemsOff);
}
async function refreshQuestPublication() {
  const state = difficultyState;
  if (!state || !$('dcQuestGemsStatus')?.getClientRects().length) return;
  const result = await apiRequest('/api/difficulty/quest-gems', {cache:'no-store', silentError:true});
  if (state !== difficultyState) return;
  state.questGemsStatus = result.ok ? result.data.status : 'error';
  if (result.ok) state.questGemsRequested = result.data.requested;
  showQuestPublication();
}
window.addEventListener('focus', refreshQuestPublication);

function switchDifficultySubtab(sub, persist = true) {
  if (sub === 'campaign' || sub === 'acts') requestAnimationFrame(refreshQuestPublication);
  const mapped = (sub === 'monsters' || sub === 'private_league') ? 'base'
    : (sub === 'acts') ? 'campaign'
    : (sub === 'fastcampaign' || sub === 'fast') ? 'fast'
    : (sub === 'skipcampaign') ? 'skip'
    : sub;
  if (mapped === 'paragon') {
    if (typeof switchTab === 'function') switchTab('idols', 'paragon');
    return;
  }
  const valid = ['base', 'levels', 'bosses', 'leagues', 'campaign', 'fast', 'skip'].includes(mapped) ? mapped : 'base';
  const campaign = valid === 'campaign' || valid === 'fast' || valid === 'skip';
  if (!campaign) dcActiveSubtab = valid;
  if (persist && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', campaign ? 'campaign' : 'difficulty', valid);
  if (campaign && (persist || valid !== 'campaign') && typeof setV14ProgressionRouteActive === 'function') {
    setV14ProgressionRouteActive(false);
  }
  const root = $(campaign ? 'pageCampaign' : 'panelDifficulty');
  if (root) {
    root.querySelectorAll('.bs-subtab').forEach(button => {
      const selected = button.dataset.sub === valid;
      button.classList.toggle('active', selected);
      if (campaign) button.setAttribute('aria-selected', String(selected));
      else button.setAttribute('aria-pressed', String(selected));
      if (!campaign) {
        const pane = $(button.getAttribute('aria-controls'));
        if (pane) pane.classList.toggle('hidden', !selected);
      }
    });
  }
  if (campaign) {
    $('dcPaneCampaignWrap')?.classList.toggle('hidden', valid === 'skip');
    $('panelSkipCampaign')?.classList.toggle('hidden', valid !== 'skip');
    if (typeof syncLevel3Nav === 'function') syncLevel3Nav();
  }
  if (!campaign && valid === 'bosses' && difficultyLoaded && !dcBossSearchLoaded) {
    fetchDifficultyBossSearch();
  }
}

function applyLangDifficulty() {
  const t = dcT();
  const setTxt = (id, v) => { const el = $(id); if (el) el.textContent = v; };
  setTxt('lblCampaignTitle', lang === 'ru' ? 'Прогрессия актов 1–10' : 'Acts 1–10 Progression');
  setTxt('lblCampaignSub', lang === 'ru'
    ? 'Множители опыта и дропа в актах, штрафы Китавы и смерти, комфорт прохождения и бонусные очки умений.'
    : 'Acts 1–10 XP & loot multipliers, Kitava & death penalties, comfort options, and bonus skill points.');
  setTxt('btnSaveCampaign', t.save);
  setTxt('btnResetCampaign', t.reset);
  setTxt('lblParagonTitle', t.subParagon);
  setTxt('lblParagonSub', lang === 'ru'
    ? 'Сверх-уровни после 100-го, кривая опыта, бонусы и очки пассивных умений.'
    : 'Super-levels beyond 100, XP curve, bonuses, and passive skill points.');
  setTxt('btnSaveParagon', t.save);
  setTxt('btnResetParagon', t.reset);
  setTxt('lblDcPageTitle', t.pageTitle);
  setTxt('lblDcPageSub', t.pageSub);
  setTxt('btnSaveDifficulty', t.save);
  setTxt('btnResetDifficulty', t.reset);
  setTxt('dcSubBtnBase', t.subBase);
  setTxt('dcSubBtnLevels', t.subLevels);
  setTxt('dcSubBtnBosses', t.subBosses);
  setTxt('dcSubBtnLeagues', t.subLeagues);
  setTxt('dcSubBtnCampaign', t.subCampaign);
  setTxt('dcSubBtnFast', t.subFast);
  setTxt('dcSubBtnSkip', t.subSkip);
  if (difficultyLoaded) renderDifficultyAll();
}

function dcSliderField(id, labelHtml, val, baseVal, min, max, step, unit = '%') {
  const v = val ?? baseVal;
  const isBase = Math.abs(Number(v) - Number(baseVal)) < 1e-6;
  const baseTxt = `${dcT().basePrefix}: ${baseVal}${unit}`;
  const numStep = Number.isInteger(step) ? 1 : 0.01;
  return `<div class="field dc-slider-field ${isBase ? '' : 'is-modified'}">
    <div class="dc-slider-label">
      <label for="${id}"><span class="dc-lbl-text">${labelHtml}</span><span class="mod-tag dc-mod-pill${isBase ? ' hidden' : ''}">${esc(dcT().modTag)}</span></label>
      <button type="button" class="bs-base-hint ${isBase ? 'is-base' : ''}" data-dc-reset="${id}" data-dc-base="${baseVal}" title="${esc(baseTxt)}">${esc(baseTxt)}</button>
    </div>
    <div class="dc-slider-ctrl">
      <input type="range" data-dc-range="${id}" min="${min}" max="${max}" step="${step}" value="${v}">
      <input type="number" step="${numStep}" min="${min}" max="${max}" id="${id}" value="${v}">
    </div>
  </div>`;
}

function dcComputeArchetypePreview(catKey) {
  const m = dcDraft || dcEnsureDraft(null);
  if (!m.enabled) return { hp: 1, dmg: 1, spd: 0, move: 0, off: true };
  const prof = (m.profiles && m.profiles[catKey]) || dcDefaultProfile();
  const hp = Math.max(0.1, Math.min(50, (Number(m.globalHpMultiplier) || 1) * ((Number(prof.hpPct ?? 100)) / 100)));
  const dmg = Math.max(0.1, Math.min(50, (Number(m.globalDamageMultiplier) || 1) * ((Number(prof.damagePct ?? 100)) / 100)));
  const spd = Math.max(-80, Math.min(300, Math.round((Number(m.globalSpeedPct) || 0) + (Number(prof.attackCastSpeedPct) || 0))));
  const move = Math.max(-80, Math.min(300, Math.round(m.globalSpeedPct + Number(prof.moveSpeedPct || 0))));
  return { hp, dmg, spd, move, off: false };
}

function dcFmtMult(x) {
  return '×' + (Math.round(x * 100) / 100).toFixed(2).replace(/\.?0+$/, m => m.startsWith('.') ? '' : m);
}

function dcFmtSignedPct(v) {
  return (v > 0 ? '+' : '') + v + '%';
}

function dcValClass(val, neutral, harderUp = true) {
  if (Math.abs(val - neutral) < 1e-6) return '';
  const harder = harderUp ? val > neutral : val < neutral;
  return harder ? 'harder' : 'easier';
}

function updateDcLiveSummary() {
  const host = $('dcLiveStrip');
  if (!host || !dcDraft) return;
  const t = dcT();
  const badge = $('dcMasterStatusBadge');
  if (badge) {
    badge.textContent = dcDraft.enabled ? t.mMasterOnBadge : t.mMasterOffBadge;
    badge.className = 'badge' + (dcDraft.enabled ? ' ok' : '');
  }
  const archetypes = [
    ['normal', t.liveNormal, 'is-normal'],
    ['rare', t.liveRare, 'is-rare'],
    ['map_boss', t.liveMapBoss, 'is-boss'],
    ['pinnacle_boss', t.livePinnacle, 'is-uber'],
  ];
  host.replaceChildren();
  const append = (parent, tag, cls, text = '') => {
    const el = document.createElement(tag);
    el.className = cls;
    el.textContent = text;
    parent.append(el);
    return el;
  };
  for (const [key, title, cls] of archetypes) {
    const r = dcComputeArchetypePreview(key);
    const col = append(host, 'div', 'dc-live-col ' + cls + (r.off ? ' is-off' : ''));
    const head = append(col, 'div', 'dc-live-col-hdr');
    append(head, 'span', 'dc-live-dot');
    append(head, 'h4', '', title);
    const panel = append(col, 'div', 'dc-live-metrics');
    const metric = (name, value, neutral, text) => {
      const row = append(panel, 'div', 'dc-live-kv');
      append(row, 'span', '', name);
      append(row, 'span', 'val ' + dcValClass(value, neutral), text);
    };
    const pp = (r.dmg - 1) * 100;
    const damage = Math.abs(pp % 1) === 0.5 ? Math.round(pp / 2) * 2 : Math.round(pp);
    metric(t.liveHp, r.hp, 1, dcFmtMult(r.hp));
    metric(t.liveDmg, damage, 0, (damage > 0 ? '+' : '') + damage);
    metric(t.liveSpd, r.spd, 0, dcFmtSignedPct(r.spd));
    metric(t.moveOnly, r.move, 0, dcFmtSignedPct(r.move));
  }
}

function dcRenderLimits(m) {
  const t = dcT();
  const host = $('dcLiveStrip')?.parentElement;
  if (!host) return;
  const panel = document.createElement('div');
  panel.className = 'dc-grid-2';
  const field = (id, key, caption, min, max, step) => {
    const row = document.createElement('label');
    row.className = 'field';
    const input = document.createElement('input');
    input.id = id;
    if (key === 'limitHp') {
      input.type = 'checkbox';
      input.checked = !!m[key];
      input.className = 'bs-toggle';
    } else {
      Object.assign(input, { type: 'number', min, max, step, value: m[key] });
    }
    input.onchange = () => {
      if (!input.reportValidity() || (input.type === 'number' && !Number.isFinite(input.valueAsNumber))) {
        input.value = m[key];
        return;
      }
      m[key] = input.type === 'checkbox' ? input.checked : input.valueAsNumber;
      if (key === 'maxDpsMultiplier' && m[key] > 0 && m[key] < 1) input.value = m[key] = 1;
      dcNotifyDraft();
    };
    row.append(caption, input);
    panel.append(row);
  };
  field('dcLimitHp', 'limitHp', t.limitHp);
  field('dcHpCeiling', 'maxMonsterHp', t.hpCeiling, 1, 2147483647, 1);
  field('dcDpsLimit', 'maxDpsMultiplier', t.dpsLimit, 0, 100, 0.01);
  const note = document.createElement('p');
  note.className = 'dc-muted-line';
  note.textContent = t.dpsExplain;
  const sample = difficultyState.combatSample;
  if (sample && difficultyState.config?.monsters?.enabled) {
    const last = document.createElement('p');
    last.className = 'dc-muted-line';
    last.textContent = t.probeLabel + ' L' + sample.level + ' · ' + t.liveHp + ' ' + sample.hpBase + ' → ' +
      Math.round(sample.hpRaw) + ' → ' + sample.hpApplied + ' · ' + t.saturations + ' ' + sample.saturations +
      ' · ' + sample.hit + ' × ' + sample.attacksPerSecond + '/s = ' + sample.dps + ' DPS · ' +
      t.castRate + ' ' + sample.castsPerSecond + '/s' + (sample.dpsLimited ? ' · ' + t.capped : '');
    panel.append(last);
  }
  host.append(panel, note);
}

function updateDcSubtabCounts() {
  if (!dcDraft) return;
  const t = dcT();
  const lvlCnt = (dcDraft.areaLevelRules || []).filter(dcIsLevelRuleModified).length;
  const bossCnt = Object.values(dcDraft.bossOverrides || {}).filter(dcIsBossModified).length;
  const lgCnt = Object.values(dcDraft.leagueMechanics || {}).filter(dcIsLeagueModified).length;
  const setSub = (id, label, cnt) => {
    const el = $(id);
    if (!el) return;
    el.innerHTML = esc(label) + (cnt > 0 ? ` <span class="dc-sub-cnt">${cnt}</span>` : '');
  };
  setSub('dcSubBtnBase', t.subBase, 0);
  setSub('dcSubBtnLevels', t.subLevels, lvlCnt);
  setSub('dcSubBtnBosses', t.subBosses, bossCnt);
  setSub('dcSubBtnLeagues', t.subLeagues, lgCnt);
}

function renderDifficultyBasePane() {
  const pane = $('dcPaneBase');
  if (!pane || !difficultyState || !dcDraft) return;
  const m = dcDraft;
  const d = m.density || {};
  const pp = m.playerPenalties || {};
  const t = dcT();

  const presetsHtml = (difficultyState.quickPresets || []).map(p => `
    <button type="button" class="btn-sm" data-dc-preset="${esc(p.id)}" title="${esc(lang === 'en' ? p.descEn : p.descRu)}">
      ${esc(lang === 'en' ? p.nameEn : p.nameRu)}
    </button>`).join('');

  const catRows = (difficultyState.categories || []).map(cat => {
    const prof = (m.profiles && m.profiles[cat.key]) || dcDefaultProfile();
    const hp = prof.hpPct ?? 100;
    const dmg = prof.damagePct ?? 100;
    const atkSpd = prof.attackCastSpeedPct ?? 0;
    const ms = prof.moveSpeedPct ?? 0;
    const eleRes = prof.allEleResPct ?? 0;
    const chaosRes = prof.chaosResPct ?? 0;
    const critC = prof.critChancePct ?? 0;
    const critM = prof.critMultiPct ?? 0;
    const isMod = dcIsProfileModified(prof);
    return `
      <tr class="${isMod ? 'modified-row' : ''}" data-dc-cat="${esc(cat.key)}">
        <td>
          <strong>${esc(lang === 'en' ? cat.nameEn : cat.nameRu)}</strong>${isMod ? ` <span class="mod-tag">${esc(t.modTag)}</span>` : ''}
          <div class="dc-description">${esc(lang === 'en' ? cat.descEn : cat.descRu)}</div>
        </td>
        <td><input type="number" step="0.1" min="10" max="2000" class="dc-cat-hp" value="${hp}"></td>
        <td><input type="number" step="0.1" min="10" max="1000" class="dc-cat-dmg" value="${dmg}"></td>
        <td><input type="number" step="1" min="-60" max="150" class="dc-cat-atkspd" value="${atkSpd}"></td>
        <td><input type="number" step="1" min="-60" max="150" class="dc-cat-ms" value="${ms}"></td>
        <td><input type="number" step="1" min="-100" max="75" class="dc-cat-eleres" value="${eleRes}"></td>
        <td><input type="number" step="1" min="-100" max="75" class="dc-cat-chaosres" value="${chaosRes}"></td>
        <td><input type="number" step="1" min="0" max="500" class="dc-cat-critc" value="${critC}"></td>
        <td><input type="number" step="1" min="0" max="300" class="dc-cat-critm" value="${critM}"></td>
        <td class="dc-row-act"><button type="button" class="btn-sm ghost" data-dc-cat-reset="${esc(cat.key)}" title="${esc(t.mCatResetRow)}" ${isMod ? '' : 'disabled'}>↺</button></td>
      </tr>`;
  }).join('');

  const anyCatMod = (difficultyState.categories || []).some(c => dcIsProfileModified(m.profiles?.[c.key]));

  pane.innerHTML = `
    <div class="card dc-master-card">
      <div class="dc-master-top">
        <div class="dc-master-info">
          <div class="dc-master-title-row">
            <h3 class="dc-card-h">${esc(t.mMasterTitle)}</h3>
            <span id="dcMasterStatusBadge" class="badge ${m.enabled ? 'ok' : ''}">${esc(m.enabled ? t.mMasterOnBadge : t.mMasterOffBadge)}</span>
          </div>
          <div class="dc-muted-line">${esc(t.mMasterHint)}</div>
        </div>
        <div class="dc-master-right">
          <div class="dc-presets-row">
            <span class="dc-presets-lbl">${esc(t.mQuickPresets)}</span>
            ${presetsHtml}
          </div>
          <label class="chk-label dc-master-toggle">
            <input type="checkbox" class="bs-toggle" id="dcMonstersEnabled" ${m.enabled ? 'checked' : ''}>
            <span>${esc(t.mMasterOn)}</span>
          </label>
        </div>
      </div>
      <div class="dc-live-summary">
        <div class="dc-live-head">
          <span class="dc-live-title">${esc(t.liveTitle)}</span>
          <span class="dc-live-formula">${esc(t.liveFormula)}</span>
        </div>
        <div class="dc-live-strip" id="dcLiveStrip"></div>
        <div class="dc-stack-note">${esc(t.liveStackNote)}</div>
        ${difficultyState.idolMapScaling?.enabled ? `<div class="dc-idol-warn">
          <span>${esc(t.idolWarn)}</span>
          <button type="button" class="btn-sm" data-dc-jump-idols="1">${esc(t.idolOpenBtn)}</button>
        </div>` : ''}
      </div>
    </div>

    <div class="dc-grid-2">
      <div class="dc-col">
        <div class="card dc-card">
          <div class="dc-card-head">
            <span class="dc-group-ico" aria-hidden="true">${DC_SVG.global}</span>
            <div>
              <h3>${esc(t.mGlobalTitle)}</h3>
              <div class="dc-muted-line">${esc(t.mGlobalSub)}</div>
            </div>
          </div>
          <div class="dc-sliders-stack">
            ${dcSliderField('dcGlobalHp', esc(t.mGlobalHp), m.globalHpMultiplier, 1, 0.2, 20, 0.05, '×')}
            ${dcSliderField('dcGlobalDmg', esc(t.mGlobalDmg), m.globalDamageMultiplier, 1, 0.2, 10, 0.05, '×')}
            ${dcSliderField('dcGlobalSpd', esc(t.mGlobalSpd), m.globalSpeedPct, 0, -50, 100, 1, '%')}
            ${dcSliderField('dcGlobalCritC', esc(t.mGlobalCritC), m.globalCritChancePct, 0, 0, 500, 5, '%')}
            ${dcSliderField('dcGlobalCritM', esc(t.mGlobalCritM), m.globalCritMultiPct, 0, 0, 300, 5, '%')}
          </div>
        </div>

        <div class="card dc-card">
          <div class="dc-card-head">
            <span class="dc-group-ico" aria-hidden="true">${DC_SVG.player}</span>
            <div>
              <h3>${esc(t.plPlayerTitle)}</h3>
              <div class="dc-muted-line">${esc(t.plPlayerSub)}</div>
            </div>
          </div>
          <div class="dc-sliders-stack">
            ${dcSliderField('dcPlayerElePen', esc(t.plElePen), pp.allEleResPenaltyPct, 0, 0, 60, 1, '%')}
            ${dcSliderField('dcPlayerChaosPen', esc(t.plChaosPen), pp.chaosResPenaltyPct, 0, 0, 60, 1, '%')}
            ${dcSliderField('dcPlayerDmgTaken', esc(t.plDmgTaken), pp.damageTakenPlusPct, 0, 0, 100, 1, '%')}
            ${dcSliderField('dcPlayerRecMinus', esc(t.plRecMinus), pp.recoveryRateMinusPct, 0, 0, 80, 1, '%')}
          </div>
          <div class="dc-overlay-row">
            <label class="chk-label">
              <input type="checkbox" class="bs-toggle" id="dcShowOverlay" ${m.showInMapOverlay !== false ? 'checked' : ''}>
              <span>${esc(t.plOverlayOn)}</span>
            </label>
          </div>
        </div>
      </div>

      <div class="dc-col">
        <div class="card dc-card">
          <div class="dc-card-head">
            <span class="dc-group-ico" aria-hidden="true">${DC_SVG.extra}</span>
            <div>
              <h3>${esc(t.mExtraTitle)}</h3>
              <div class="dc-muted-line">${esc(t.mExtraSub)}</div>
            </div>
          </div>
          <div class="dc-sliders-stack">
            ${dcSliderField('dcExtraFire', esc(t.plFire), m.physAsExtraFirePct, 0, 0, 150, 5, '%')}
            ${dcSliderField('dcExtraCold', esc(t.plCold), m.physAsExtraColdPct, 0, 0, 150, 5, '%')}
            ${dcSliderField('dcExtraLight', esc(t.plLight), m.physAsExtraLightningPct, 0, 0, 150, 5, '%')}
            ${dcSliderField('dcExtraChaos', esc(t.plChaos), m.physAsExtraChaosPct, 0, 0, 100, 5, '%')}
            ${dcSliderField('dcMapExtraProj', `${esc(t.plProj)} <span class="badge dc-inline-badge">${esc(t.plMapsOnly)}</span>`, m.mapExtraProjectiles, 0, 0, 4, 1, '')}
          </div>
        </div>

        <div class="card dc-card">
          <div class="dc-card-head">
            <span class="dc-group-ico" aria-hidden="true">${DC_SVG.density}</span>
            <div>
              <h3>${esc(t.mDensTitle)}</h3>
              <div class="dc-muted-line">${esc(t.mDensSub)}</div>
            </div>
          </div>
          <div class="dc-sub-kicker">${esc(t.mDensMapsSub)}</div>
          <div class="dc-dens-grid">
            <div class="field"><label for="dcMapMagicMods">${esc(t.mMapMagicMods)}</label><input type="number" step="1" min="0" max="3" id="dcMapMagicMods" value="${d.mapMagicExtraMods ?? 0}"></div>
            <div class="field"><label for="dcMapRareMods">${esc(t.mMapRareMods)}</label><input type="number" step="1" min="0" max="4" id="dcMapRareMods" value="${d.mapRareExtraMods ?? 0}"></div>
            <div class="field"><label for="dcMapPackSize">${esc(t.mMapPackSize)}</label><input type="number" step="1" min="-50" max="200" id="dcMapPackSize" value="${d.mapPackSizePlusPct ?? 0}"></div>
            <div class="field"><label for="dcMapExtraNorm">${esc(t.mMapExtraNorm)}</label><input type="number" step="1" min="0" max="30" id="dcMapExtraNorm" value="${d.mapExtraNormalPacks ?? 0}"></div>
            <div class="field"><label for="dcMapExtraMag">${esc(t.mMapExtraMag)}</label><input type="number" step="1" min="0" max="30" id="dcMapExtraMag" value="${d.mapExtraMagicPacks ?? 0}"></div>
            <div class="field"><label for="dcMapExtraRare">${esc(t.mMapExtraRare)}</label><input type="number" step="1" min="0" max="30" id="dcMapExtraRare" value="${d.mapExtraRarePacks ?? 0}"></div>
          </div>
          <div class="dc-sub-kicker dc-kicker-gap">${esc(t.mDensGlobalSub)}</div>
          <div class="dc-dens-grid">
            <div class="field"><label for="dcPackDensMult">${esc(t.mPackDensMult)}</label><input type="number" step="0.01" min="0.2" max="5" id="dcPackDensMult" value="${d.packDensityMultiplier ?? 1}"></div>
            <div class="field"><label for="dcPackSizeMult">${esc(t.mPackSizeMult)}</label><input type="number" step="0.01" min="0.2" max="5" id="dcPackSizeMult" value="${d.packSizeMultiplier ?? 1}"></div>
            <div class="field"><label for="dcCampMagPct">${esc(t.mCampMagPct)}</label><input type="number" step="0.01" min="0" max="100" id="dcCampMagPct" value="${d.campaignMagicPackChancePct ?? ''}" placeholder="12"><small>${esc(t.mDefaultHint(12))}</small></div>
            <div class="field"><label for="dcCampRarePct">${esc(t.mCampRarePct)}</label><input type="number" step="0.01" min="0" max="100" id="dcCampRarePct" value="${d.campaignRarePackChancePct ?? ''}" placeholder="6"><small>${esc(t.mDefaultHint(6))}</small></div>
            <div class="field"><label for="dcMapMagPct">${esc(t.mMapMagPct)}</label><input type="number" step="0.01" min="0" max="100" id="dcMapMagPct" value="${d.mapMagicPackChancePct ?? ''}" placeholder="20"><small>${esc(t.mDefaultHint(20))}</small></div>
            <div class="field"><label for="dcMapRarePct">${esc(t.mMapRarePct)}</label><input type="number" step="0.01" min="0" max="100" id="dcMapRarePct" value="${d.mapRarePackChancePct ?? ''}" placeholder="30"><small>${esc(t.mDefaultHint(30))}</small></div>
          </div>
        </div>
      </div>
    </div>

    <div class="card dc-card">
      <div class="dc-card-head dc-card-head-between">
        <div class="dc-card-head-main">
          <span class="dc-group-ico" aria-hidden="true">${DC_SVG.profiles}</span>
          <div>
            <h3>${esc(t.mCatTitle)}</h3>
            <div class="dc-muted-line">${esc(t.mCatHint)}</div>
          </div>
        </div>
        <button type="button" class="btn-sm" id="btnDcResetCats" ${anyCatMod ? '' : 'disabled'}>${esc(t.mCatResetAll)}</button>
      </div>
      <div class="dc-table-scroll">
        <table class="dc-profiles">
          <thead>
            <tr>
              <th>${esc(t.thCat)}</th>
              <th>${esc(t.thHp)}</th>
              <th>${esc(t.thDmg)}</th>
              <th>${esc(t.thAtkSpd)}</th>
              <th>${esc(t.thMs)}</th>
              <th>${esc(t.thEleRes)}</th>
              <th>${esc(t.thChaosRes)}</th>
              <th>${esc(t.thCritC)}</th>
              <th>${esc(t.thCritM)}</th>
              <th>${esc(t.thActions)}</th>
            </tr>
          </thead>
          <tbody id="dcCatTableBody">${catRows}</tbody>
        </table>
      </div>
    </div>
  `;

  updateDcLiveSummary();
  dcRenderLimits(m);
  wireDcBasePaneEvents();
}

function wireDcBasePaneEvents() {
  const pane = $('dcPaneBase');
  if (!pane || !dcDraft) return;
  const m = dcDraft;
  const markDirty = () => {
    updateDcLiveSummary();
    updateDcSubtabCounts();
    dcNotifyDraft();
  };

  $('dcMonstersEnabled').onchange = e => {
    m.enabled = !!e.target.checked;
    markDirty();
  };
  $('dcShowOverlay').onchange = e => {
    m.showInMapOverlay = !!e.target.checked;
    markDirty();
  };

  pane.querySelector('[data-dc-jump-idols]')?.addEventListener('click', () => {
    if (typeof switchTab === 'function') switchTab('idols', 'idols');
  });

  pane.querySelectorAll('[data-dc-preset]').forEach(btn => {
    btn.onclick = () => {
      const pid = btn.dataset.dcPreset;
      const preset = (difficultyState.quickPresets || []).find(p => p.id === pid);
      if (!preset) return;
      dcDraft = dcEnsureDraft(preset.config.monsters);
      renderDifficultyBasePane();
      renderDifficultyLevelsPane();
      renderDifficultyBossesPane();
      renderDifficultyLeaguesPane();
      updateDcSubtabCounts();
      dcNotifyDraft();
      toast(dcT().toastPresetLoaded(lang === 'en' ? preset.nameEn : preset.nameRu));
    };
  });

  const sliderBindMap = {
    dcGlobalHp: v => { m.globalHpMultiplier = v; },
    dcGlobalDmg: v => { m.globalDamageMultiplier = v; },
    dcGlobalSpd: v => { m.globalSpeedPct = Math.round(v); },
    dcGlobalCritC: v => { m.globalCritChancePct = Math.round(v); },
    dcGlobalCritM: v => { m.globalCritMultiPct = Math.round(v); },
    dcExtraFire: v => { m.physAsExtraFirePct = Math.round(v); },
    dcExtraCold: v => { m.physAsExtraColdPct = Math.round(v); },
    dcExtraLight: v => { m.physAsExtraLightningPct = Math.round(v); },
    dcExtraChaos: v => { m.physAsExtraChaosPct = Math.round(v); },
    dcMapExtraProj: v => { m.mapExtraProjectiles = Math.round(v); },
    dcPlayerElePen: v => { m.playerPenalties.allEleResPenaltyPct = Math.round(v); },
    dcPlayerChaosPen: v => { m.playerPenalties.chaosResPenaltyPct = Math.round(v); },
    dcPlayerDmgTaken: v => { m.playerPenalties.damageTakenPlusPct = Math.round(v); },
    dcPlayerRecMinus: v => { m.playerPenalties.recoveryRateMinusPct = Math.round(v); },
  };

  pane.querySelectorAll('[data-dc-range]').forEach(rng => {
    const id = rng.dataset.dcRange;
    const inp = $(id);
    const chip = pane.querySelector(`[data-dc-reset="${id}"]`);
    const field = inp?.closest('.field');
    const baseVal = Number(chip?.dataset.dcBase ?? 0);
    const apply = raw => {
      const val = Number(raw);
      if (!Number.isFinite(val)) return;
      if (sliderBindMap[id]) sliderBindMap[id](val);
      const isBase = Math.abs(val - baseVal) < 1e-6;
      if (chip) chip.classList.toggle('is-base', isBase);
      if (field) field.classList.toggle('is-modified', !isBase);
      const pill = field?.querySelector('.dc-mod-pill');
      if (pill) pill.classList.toggle('hidden', isBase);
      markDirty();
    };
    rng.setAttribute('aria-label', field?.querySelector('label')?.textContent || id);
    rng.oninput = () => { if (inp) inp.value = rng.value; apply(rng.value); };
    if (inp) inp.oninput = () => { if (Number.isFinite(inp.valueAsNumber)) { rng.value = inp.value; apply(inp.valueAsNumber); } };
    if (chip) chip.onclick = () => {
      if (inp) inp.value = baseVal;
      rng.value = baseVal;
      apply(baseVal);
    };
  });

  const densBindings = [
    ['dcMapMagicMods', v => { m.density.mapMagicExtraMods = Math.round(v); }, false],
    ['dcMapRareMods', v => { m.density.mapRareExtraMods = Math.round(v); }, false],
    ['dcMapPackSize', v => { m.density.mapPackSizePlusPct = Math.round(v); }, false],
    ['dcMapExtraNorm', v => { m.density.mapExtraNormalPacks = Math.round(v); }, false],
    ['dcMapExtraMag', v => { m.density.mapExtraMagicPacks = Math.round(v); }, false],
    ['dcMapExtraRare', v => { m.density.mapExtraRarePacks = Math.round(v); }, false],
    ['dcPackDensMult', v => { m.density.packDensityMultiplier = v; }, false],
    ['dcPackSizeMult', v => { m.density.packSizeMultiplier = v; }, false],
    ['dcCampMagPct', v => { m.density.campaignMagicPackChancePct = v; }, true],
    ['dcCampRarePct', v => { m.density.campaignRarePackChancePct = v; }, true],
    ['dcMapMagPct', v => { m.density.mapMagicPackChancePct = v; }, true],
    ['dcMapRarePct', v => { m.density.mapRarePackChancePct = v; }, true],
  ];
  for (const [id, setter, opt] of densBindings) {
    const el = $(id);
    if (!el) continue;
    el.oninput = () => {
      if (opt && el.value === '') { setter(null); markDirty(); return; }
      if (Number.isFinite(el.valueAsNumber)) { setter(el.valueAsNumber); markDirty(); }
    };
  }

  const tbody = $('dcCatTableBody');
  if (tbody) {
    const headers = tbody.closest('table').tHead.rows[0].cells;
    for (const row of tbody.rows) {
      const key = row.dataset.dcCat;
      const name = row.cells[0].querySelector('strong')?.textContent || key;
      const inputs = row.querySelectorAll('input');
      inputs.forEach((input, idx) => {
        input.setAttribute('aria-label', name + ' · ' + headers[idx + 1].textContent);
        input.oninput = () => {
          const prof = {
            hpPct: row.querySelector('.dc-cat-hp').valueAsNumber,
            damagePct: row.querySelector('.dc-cat-dmg').valueAsNumber,
            attackCastSpeedPct: Math.round(row.querySelector('.dc-cat-atkspd').valueAsNumber || 0),
            moveSpeedPct: Math.round(row.querySelector('.dc-cat-ms').valueAsNumber || 0),
            allEleResPct: Math.round(row.querySelector('.dc-cat-eleres').valueAsNumber || 0),
            chaosResPct: Math.round(row.querySelector('.dc-cat-chaosres').valueAsNumber || 0),
            critChancePct: Math.round(row.querySelector('.dc-cat-critc').valueAsNumber || 0),
            critMultiPct: Math.round(row.querySelector('.dc-cat-critm').valueAsNumber || 0),
          };
          if (!Number.isFinite(prof.hpPct) || !Number.isFinite(prof.damagePct)) return;
          const isMod = dcIsProfileModified(prof);
          if (isMod) m.profiles[key] = prof;
          else delete m.profiles[key];
          row.classList.toggle('modified-row', isMod);
          const rst = row.querySelector('[data-dc-cat-reset]');
          if (rst) rst.disabled = !isMod;
          const rstAll = $('btnDcResetCats');
          if (rstAll) rstAll.disabled = !Object.values(m.profiles).some(dcIsProfileModified);
          markDirty();
        };
      });
      const resetBtn = row.querySelector('[data-dc-cat-reset]');
      if (resetBtn) {
        resetBtn.onclick = () => {
          delete m.profiles[key];
          renderDifficultyBasePane();
          dcNotifyDraft();
        };
      }
    }
  }
  const rstAllBtn = $('btnDcResetCats');
  if (rstAllBtn) {
    rstAllBtn.onclick = () => {
      m.profiles = {};
      renderDifficultyBasePane();
      dcNotifyDraft();
    };
  }
}

// ---- Subtab 2: Area Level Rules ----
function dcComputeLevelOverlaps(rules) {
  const overlaps = new Set();
  for (let i = 0; i < rules.length; i++) {
    const a = rules[i];
    if (!dcIsLevelRuleModified(a)) continue;
    for (let j = i + 1; j < rules.length; j++) {
      const b = rules[j];
      if (!dcIsLevelRuleModified(b)) continue;
      if (a.minLevel <= b.maxLevel && b.minLevel <= a.maxLevel) {
        overlaps.add(i);
        overlaps.add(j);
      }
    }
  }
  return overlaps;
}

function renderDifficultyLevelsPane() {
  const pane = $('dcPaneLevels');
  if (!pane || !difficultyState || !dcDraft) return;
  const t = dcT();
  const rules = dcDraft.areaLevelRules || [];
  const presets = difficultyState.areaLevelPresets || [];
  const overlaps = dcComputeLevelOverlaps(rules);

  const presetBtns = presets.map(p => {
    const exists = rules.some(r => r.minLevel === p.minLevel && r.maxLevel === p.maxLevel);
    const lbl = `${lang === 'en' ? p.nameEn : p.nameRu} (${p.minLevel}–${p.maxLevel})`;
    return `<button type="button" class="btn-sm ${exists ? 'is-added' : ''}" data-dc-lvl-preset="${esc(p.id)}">${exists ? '✓ ' : '+ '}${esc(lbl)}</button>`;
  }).join('');

  // Coverage track 1..100
  const trackSegs = rules.map((r, idx) => {
    const leftPct = Math.max(0, Math.min(99, (r.minLevel - 1)));
    const widthPct = Math.max(1, Math.min(100 - leftPct, r.maxLevel - r.minLevel + 1));
    const isMod = dcIsLevelRuleModified(r);
    const cls = isMod ? (r.hpPct > 100 || r.damagePct > 100 || r.speedPct > 0 ? 'is-harder' : 'is-easier') : 'is-neutral';
    return `<span class="dc-lvl-seg ${cls}" style="left:${leftPct}%;width:${widthPct}%" title="#${idx + 1} ${esc(r.label || t.lvlCustomName(r.minLevel, r.maxLevel))} (${r.minLevel}–${r.maxLevel})"></span>`;
  }).join('');

  const rowsHtml = rules.length === 0
    ? `<div class="dc-empty-plate">${esc(t.lvlEmpty)}</div>`
    : `<div class="dc-table-scroll"><table class="dc-lvl-table">
        <thead><tr>
          <th>${esc(t.lvlColOrder)}</th>
          <th>${esc(t.lvlColName)}</th>
          <th>${esc(t.lvlColMin)}</th>
          <th>${esc(t.lvlColMax)}</th>
          <th>${esc(t.thHp)}</th>
          <th>${esc(t.thDmg)}</th>
          <th>${esc(t.lvlColSpd)}</th>
          <th>${esc(t.thEleRes)}</th>
          <th>${esc(t.thChaosRes)}</th>
          <th>${esc(t.thCritC)}</th>
          <th>${esc(t.thCritM)}</th>
          <th></th>
        </tr></thead>
        <tbody id="dcLvlTableBody">
          ${rules.map((r, i) => {
            const isMod = dcIsLevelRuleModified(r);
            const hasOv = overlaps.has(i);
            return `<tr class="dc-lvl-row ${isMod ? 'is-modified' : ''}" data-dc-lvl-idx="${i}">
              <td class="dc-lvl-order">
                <div class="dc-order-btns">
                  <button type="button" class="btn-sm ghost" data-dc-lvl-up="${i}" title="${esc(t.lvlUp)}" ${i === 0 ? 'disabled' : ''}>↑</button>
                  <span class="dc-ord-num">#${i + 1}</span>
                  <button type="button" class="btn-sm ghost" data-dc-lvl-dn="${i}" title="${esc(t.lvlDown)}" ${i === rules.length - 1 ? 'disabled' : ''}>↓</button>
                </div>
              </td>
              <td class="dc-lvl-name-cell">
                <div class="dc-lvl-name-wrap">
                  <input type="text" class="dc-lvl-label" value="${esc(r.label || '')}" placeholder="${esc(t.lvlCustomName(r.minLevel, r.maxLevel))}">
                  ${isMod ? `<span class="mod-tag">${esc(t.modTag)}</span>` : `<span class="badge">${esc(t.baseTag)}</span>`}
                  ${hasOv ? `<span class="badge warn" title="${esc(t.lvlOverlapRule)}">${esc(t.lvlOverlapWarn)}</span>` : ''}
                </div>
              </td>
              <td><input type="number" step="1" min="1" max="100" class="dc-lvl-min" value="${r.minLevel}"></td>
              <td><input type="number" step="1" min="1" max="100" class="dc-lvl-max" value="${r.maxLevel}"></td>
              <td><input type="number" step="0.1" min="10" max="2000" class="dc-lvl-hp" value="${r.hpPct ?? 100}"></td>
              <td><input type="number" step="0.1" min="10" max="1000" class="dc-lvl-dmg" value="${r.damagePct ?? 100}"></td>
              <td><input type="number" step="1" min="-60" max="150" class="dc-lvl-spd" value="${r.speedPct ?? 0}"></td>
              <td><input type="number" step="1" min="-100" max="75" class="dc-lvl-ele" value="${r.allEleResPct ?? 0}"></td>
              <td><input type="number" step="1" min="-100" max="75" class="dc-lvl-chaos" value="${r.chaosResPct ?? 0}"></td>
              <td><input type="number" step="1" min="0" max="500" class="dc-lvl-critc" value="${r.critChancePct ?? 0}"></td>
              <td><input type="number" step="1" min="0" max="300" class="dc-lvl-critm" value="${r.critMultiPct ?? 0}"></td>
              <td class="dc-row-act">
                <button type="button" class="btn-sm ghost" data-dc-lvl-rst="${i}" title="${esc(t.lvlResetRow)}" ${isMod ? '' : 'disabled'}>↺</button>
                <button type="button" class="btn-sm ghost danger" data-dc-lvl-del="${i}" title="${esc(t.lvlDeleteRow)}">✕</button>
              </td>
            </tr>`;
          }).join('')}
        </tbody>
      </table></div>`;

  pane.innerHTML = `
    <div class="card dc-card">
      <div class="dc-card-head dc-card-head-between">
        <div class="dc-card-head-main">
          <span class="dc-group-ico" aria-hidden="true">${DC_SVG.levels}</span>
          <div>
            <h3>${esc(t.lvlTitle)}</h3>
            <div class="dc-muted-line">${esc(t.lvlSub)}</div>
          </div>
        </div>
        <div class="dc-head-actions">
          <button type="button" class="btn-sm primary" id="btnDcAddCustomLvl">${esc(t.lvlAddCustom)}</button>
          <button type="button" class="btn-sm" id="btnDcClearLvls" ${rules.length ? '' : 'disabled'}>${esc(t.lvlResetAll)}</button>
        </div>
      </div>

      <div class="dc-lvl-presets-bar">
        <span class="dc-presets-lbl">${esc(t.lvlQuickTiers)}</span>
        <div class="dc-preset-chips">${presetBtns}</div>
      </div>

      <div class="dc-lvl-coverage">
        <div class="dc-lvl-cov-head">
          <span>${esc(t.lvlCoverageLbl)}</span>
        </div>
        <div class="dc-lvl-track">${trackSegs}</div>
        <div class="dc-lvl-ticks" aria-hidden="true">
          <span style="left:0%">1</span>
          <span style="left:44.44%">45</span>
          <span style="left:67.68%">68</span>
          <span style="left:77.78%">78</span>
          <span style="left:83.84%">84</span>
          <span style="left:100%">100</span>
        </div>
      </div>

      <div class="dc-rule-callout">${esc(t.lvlOverlapRule)}</div>
      ${rules.some(r => dcIsLevelRuleModified(r) && r.maxLevel >= 78 && r.maxLevel <= 83)
        && !rules.some(r => dcIsLevelRuleModified(r) && r.minLevel <= 84 && r.maxLevel >= 84)
        ? `<div class="dc-lvl-gap-note">${esc(t.lvlGap84Warn)}</div>` : ''}
    </div>

    <div class="card dc-card">
      ${rowsHtml}
    </div>
  `;

  wireDcLevelsPaneEvents();
}

function wireDcLevelsPaneEvents() {
  const pane = $('dcPaneLevels');
  if (!pane || !dcDraft) return;
  const rules = dcDraft.areaLevelRules;
  const presets = difficultyState.areaLevelPresets || [];
  const refresh = () => {
    renderDifficultyLevelsPane();
    updateDcSubtabCounts();
    dcNotifyDraft();
  };

  pane.querySelectorAll('[data-dc-lvl-preset]').forEach(btn => {
    btn.onclick = () => {
      const p = presets.find(x => x.id === btn.dataset.dcLvlPreset);
      if (!p) return;
      if (rules.length >= 32) return;
      rules.push({
        id: `${p.id}_${Date.now().toString(36)}`,
        label: lang === 'en' ? p.nameEn : p.nameRu,
        minLevel: p.minLevel,
        maxLevel: p.maxLevel,
        hpPct: 100, damagePct: 100, speedPct: 0,
        allEleResPct: 0, chaosResPct: 0, critChancePct: 0, critMultiPct: 0,
      });
      refresh();
    };
  });

  const addBtn = $('btnDcAddCustomLvl');
  if (addBtn) addBtn.onclick = () => {
    if (rules.length >= 32) return;
    rules.push({
      id: `custom_${Date.now().toString(36)}`,
      label: dcT().lvlCustomName(68, 83),
      minLevel: 68, maxLevel: 83,
      hpPct: 100, damagePct: 100, speedPct: 0,
      allEleResPct: 0, chaosResPct: 0, critChancePct: 0, critMultiPct: 0,
    });
    refresh();
  };

  const clrBtn = $('btnDcClearLvls');
  if (clrBtn) clrBtn.onclick = () => {
    dcDraft.areaLevelRules = [];
    refresh();
  };

  pane.querySelectorAll('[data-dc-lvl-up]').forEach(btn => {
    btn.onclick = () => {
      const i = Number(btn.dataset.dcLvlUp);
      if (i > 0) { [rules[i - 1], rules[i]] = [rules[i], rules[i - 1]]; refresh(); }
    };
  });
  pane.querySelectorAll('[data-dc-lvl-dn]').forEach(btn => {
    btn.onclick = () => {
      const i = Number(btn.dataset.dcLvlDn);
      if (i < rules.length - 1) { [rules[i], rules[i + 1]] = [rules[i + 1], rules[i]]; refresh(); }
    };
  });
  pane.querySelectorAll('[data-dc-lvl-rst]').forEach(btn => {
    btn.onclick = () => {
      const i = Number(btn.dataset.dcLvlRst);
      if (!rules[i]) return;
      Object.assign(rules[i], { hpPct: 100, damagePct: 100, speedPct: 0, allEleResPct: 0, chaosResPct: 0, critChancePct: 0, critMultiPct: 0 });
      refresh();
    };
  });
  pane.querySelectorAll('[data-dc-lvl-del]').forEach(btn => {
    btn.onclick = () => {
      const i = Number(btn.dataset.dcLvlDel);
      rules.splice(i, 1);
      refresh();
    };
  });

  const updateLvlTrackLive = () => {
    const t = dcT();
    const overlaps = dcComputeLevelOverlaps(rules);
    const track = pane.querySelector('.dc-lvl-track');
    if (track) {
      track.innerHTML = rules.map((r, idx) => {
        const leftPct = Math.max(0, Math.min(99, (r.minLevel - 1)));
        const widthPct = Math.max(1, Math.min(100 - leftPct, r.maxLevel - r.minLevel + 1));
        const isMod = dcIsLevelRuleModified(r);
        const cls = isMod ? (r.hpPct > 100 || r.damagePct > 100 || r.speedPct > 0 ? 'is-harder' : 'is-easier') : 'is-neutral';
        return `<span class="dc-lvl-seg ${cls}" style="left:${leftPct}%;width:${widthPct}%" title="#${idx + 1} ${esc(r.label || t.lvlCustomName(r.minLevel, r.maxLevel))} (${r.minLevel}–${r.maxLevel})"></span>`;
      }).join('');
    }
    pane.querySelectorAll('#dcLvlTableBody tr[data-dc-lvl-idx]').forEach(row => {
      const idx = Number(row.dataset.dcLvlIdx);
      const item = rules[idx];
      if (!item) return;
      const isMod = dcIsLevelRuleModified(item);
      row.classList.toggle('is-modified', isMod);
      const wrap = row.querySelector('.dc-lvl-name-wrap');
      if (wrap) {
        wrap.querySelectorAll('.mod-tag, .badge').forEach(b => b.remove());
        wrap.insertAdjacentHTML('beforeend',
          (isMod ? `<span class="mod-tag">${esc(t.modTag)}</span>` : `<span class="badge">${esc(t.baseTag)}</span>`)
          + (overlaps.has(idx) ? `<span class="badge warn" title="${esc(t.lvlOverlapRule)}">${esc(t.lvlOverlapWarn)}</span>` : ''));
      }
      const rst = row.querySelector('[data-dc-lvl-rst]');
      if (rst) rst.disabled = !isMod;
    });
  };

  pane.querySelectorAll('#dcLvlTableBody tr[data-dc-lvl-idx]').forEach(tr => {
    const i = Number(tr.dataset.dcLvlIdx);
    const r = rules[i];
    if (!r) return;
    const bindText = (sel, key) => {
      const el = tr.querySelector(sel);
      if (el) el.oninput = () => { r[key] = el.value; dcNotifyDraft(); };
    };
    const bindNum = (sel, key, isInt = true, rerender = false) => {
      const el = tr.querySelector(sel);
      if (!el) return;
      el.oninput = () => {
        if (!Number.isFinite(el.valueAsNumber)) return;
        r[key] = isInt ? Math.round(el.valueAsNumber) : el.valueAsNumber;
        updateLvlTrackLive();
        updateDcSubtabCounts();
        dcNotifyDraft();
      };
      if (rerender) el.onchange = () => refresh();
    };
    bindText('.dc-lvl-label', 'label');
    bindNum('.dc-lvl-min', 'minLevel', true, true);
    bindNum('.dc-lvl-max', 'maxLevel', true, true);
    bindNum('.dc-lvl-hp', 'hpPct', false, false);
    bindNum('.dc-lvl-dmg', 'damagePct', false, false);
    bindNum('.dc-lvl-spd', 'speedPct', true, false);
    bindNum('.dc-lvl-ele', 'allEleResPct', true, false);
    bindNum('.dc-lvl-chaos', 'chaosResPct', true, false);
    bindNum('.dc-lvl-critc', 'critChancePct', true, false);
    bindNum('.dc-lvl-critm', 'critMultiPct', true, false);
  });
}

// ---- Subtab 3: Specific Bosses ----
async function fetchDifficultyBossSearch() {
  const token = dcBossSearchRequest.begin();
  dcBossSearchLoading = true;
  renderDcBossSearchResults();
  const params = new URLSearchParams({
    q: dcBossSearchQuery,
    category: dcBossSearchCategory,
    limit: '60',
  });
  const r = await apiRequest('/api/difficulty/bosses/search?' + params.toString(), { cache: 'no-store' }, token);
  if (!token()) return;
  dcBossSearchLoading = false;
  dcBossSearchLoaded = true;
  if (r.ok && Array.isArray(r.data?.bosses)) {
    dcBossSearchResults = r.data.bosses;
    for (const b of dcBossSearchResults) dcBossMetaCache.set(b.key, b);
  }
  renderDcBossSearchResults();
}

function dcBossCategoryLabel(catKey) {
  const found = (difficultyState?.bossCategories || []).find(c => c.key === catKey);
  if (found) return lang === 'en' ? found.nameEn : found.nameRu;
  return catKey;
}

function renderDcBossSearchResults() {
  const host = $('dcBossSearchList');
  if (!host) return;
  const t = dcT();
  if (dcBossSearchLoading && !dcBossSearchResults.length) {
    host.innerHTML = `<div class="dc-empty-plate compact">${esc(t.bossLoading)}</div>`;
    return;
  }
  if (!dcBossSearchResults.length) {
    host.innerHTML = `<div class="dc-empty-plate compact">${esc(t.bossNoSearchHits)}</div>`;
    return;
  }
  const overrides = dcDraft?.bossOverrides || {};
  host.innerHTML = dcBossSearchResults.map(b => {
    const added = Object.prototype.hasOwnProperty.call(overrides, b.key);
    const name = lang === 'en' ? b.nameEn : b.nameRu;
    const sub = lang === 'en' ? b.subtitleEn : b.subtitleRu;
    return `<div class="dc-boss-pick-row ${added ? 'is-added' : ''}">
      <div class="dc-boss-pick-info">
        <div class="dc-boss-pick-title">
          <strong>${esc(name)}</strong>
          <span class="badge">${esc(dcBossCategoryLabel(b.category))}</span>
          ${b.isUber ? `<span class="badge danger">${esc(t.bossUberBadge)}</span>` : ''}
          ${b.isMultiPhase ? `<span class="badge info">${esc(t.bossMultiPhase)}</span>` : ''}
        </div>
        ${sub ? `<div class="dc-boss-pick-sub">${esc(sub)}</div>` : ''}
      </div>
      <button type="button" class="btn-sm ${added ? '' : 'primary'}" data-dc-boss-add="${esc(b.key)}" ${added ? 'disabled' : ''}>
        ${esc(added ? t.bossAdded : t.bossAdd)}
      </button>
    </div>`;
  }).join('');

  host.querySelectorAll('[data-dc-boss-add]').forEach(btn => {
    btn.onclick = () => {
      const key = btn.dataset.dcBossAdd;
      if (!dcDraft.bossOverrides[key]) {
        // Default newly added boss with +25% HP? No — neutral 100% ready to edit, OR keep in draft until removed!
        dcDraft.bossOverrides[key] = dcDefaultBossOverride();
        renderDcBossConfiguredList();
        renderDcBossSearchResults();
        updateDcSubtabCounts();
        dcNotifyDraft();
      }
    };
  });
}

function renderDcBossConfiguredList() {
  const host = $('dcBossConfiguredList');
  if (!host || !dcDraft) return;
  const t = dcT();
  const entries = Object.entries(dcDraft.bossOverrides || {});
  const cntBadge = $('dcBossConfiguredCount');
  if (cntBadge) cntBadge.textContent = String(entries.length);

  if (entries.length === 0) {
    host.innerHTML = `<div class="dc-empty-plate">${esc(t.bossEmpty)}</div>`;
    return;
  }

  host.innerHTML = entries.map(([key, b]) => {
    const meta = dcBossMetaCache.get(key);
    const name = meta ? (lang === 'en' ? meta.nameEn : meta.nameRu) : key;
    const sub = meta ? (lang === 'en' ? meta.subtitleEn : meta.subtitleRu) : '';
    const isMod = dcIsBossModified(b);
    return `<div class="dc-boss-card ${isMod ? 'is-modified' : ''}" data-dc-boss-key="${esc(key)}">
      <div class="dc-boss-card-head">
        <div class="dc-boss-card-title">
          <strong>${esc(name)}</strong>
          ${meta ? `<span class="badge">${esc(dcBossCategoryLabel(meta.category))}</span>` : ''}
          ${meta?.isUber ? `<span class="badge danger">${esc(t.bossUberBadge)}</span>` : ''}
          ${meta?.isMultiPhase ? `<span class="badge info">${esc(t.bossMultiPhase)}</span>` : ''}
          ${isMod ? `<span class="mod-tag">${esc(t.modTag)}</span>` : `<span class="badge">${esc(t.baseTag)}</span>`}
          ${sub ? `<div class="dc-boss-pick-sub">${esc(sub)}</div>` : ''}
        </div>
        <div class="dc-boss-card-ctrl">
          <label class="dc-boss-mode-lbl">
            <span>${esc(t.bossModeLbl)}</span>
            <select class="dc-boss-mode">
              <option value="multiply" ${b.mode !== 'replace_category' ? 'selected' : ''}>${esc(t.bossModeMultiply)}</option>
              <option value="replace_category" ${b.mode === 'replace_category' ? 'selected' : ''}>${esc(t.bossModeReplace)}</option>
            </select>
          </label>
          <button type="button" class="btn-sm ghost" data-dc-boss-rst="${esc(key)}" title="${esc(t.bossResetOne)}" ${isMod ? '' : 'disabled'}>↺</button>
          <button type="button" class="btn-sm ghost danger" data-dc-boss-del="${esc(key)}" title="${esc(t.bossRemoveOne)}">✕</button>
        </div>
      </div>
      <div class="dc-boss-params-grid">
        <div class="dc-mini-field"><label>${esc(t.thHp)}</label><input type="number" step="0.1" min="10" max="2000" class="dc-b-hp" value="${b.hpPct ?? 100}"></div>
        <div class="dc-mini-field"><label>${esc(t.thDmg)}</label><input type="number" step="0.1" min="10" max="1000" class="dc-b-dmg" value="${b.damagePct ?? 100}"></div>
        <div class="dc-mini-field"><label>${esc(t.thAtkSpd)}</label><input type="number" step="1" min="-60" max="150" class="dc-b-atk" value="${b.attackCastSpeedPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thMs)}</label><input type="number" step="1" min="-60" max="150" class="dc-b-ms" value="${b.moveSpeedPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thEleRes)}</label><input type="number" step="1" min="-100" max="75" class="dc-b-ele" value="${b.allEleResPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thChaosRes)}</label><input type="number" step="1" min="-100" max="75" class="dc-b-chaos" value="${b.chaosResPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thCritC)}</label><input type="number" step="1" min="0" max="500" class="dc-b-critc" value="${b.critChancePct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thCritM)}</label><input type="number" step="1" min="0" max="300" class="dc-b-critm" value="${b.critMultiPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.bossExtraFire)}</label><input type="number" step="1" min="0" max="150" class="dc-b-fire" value="${b.physAsExtraFirePct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.bossExtraCold)}</label><input type="number" step="1" min="0" max="150" class="dc-b-cold" value="${b.physAsExtraColdPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.bossExtraLight)}</label><input type="number" step="1" min="0" max="150" class="dc-b-light" value="${b.physAsExtraLightningPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.bossExtraChaos)}</label><input type="number" step="1" min="0" max="100" class="dc-b-exchaos" value="${b.physAsExtraChaosPct ?? 0}"></div>
      </div>
    </div>`;
  }).join('');

  host.querySelectorAll('.dc-boss-card').forEach(card => {
    const key = card.dataset.dcBossKey;
    const b = dcDraft.bossOverrides[key];
    if (!b) return;
    const sync = () => {
      const isMod = dcIsBossModified(b);
      card.classList.toggle('is-modified', isMod);
      const statusBadge = card.querySelector('.dc-boss-card-title > .mod-tag, .dc-boss-card-title > .badge:last-of-type');
      if (statusBadge && (statusBadge.classList.contains('mod-tag') || statusBadge.textContent === dcT().baseTag || statusBadge.textContent === dcT().modTag)) {
        statusBadge.className = isMod ? 'mod-tag' : 'badge';
        statusBadge.textContent = isMod ? dcT().modTag : dcT().baseTag;
      }
      const rst = card.querySelector('[data-dc-boss-rst]');
      if (rst) rst.disabled = !isMod;
      updateDcSubtabCounts();
      dcNotifyDraft();
    };
    const modeSel = card.querySelector('.dc-boss-mode');
    if (modeSel) modeSel.onchange = () => { b.mode = modeSel.value; sync(); };
    const bindings = [
      ['.dc-b-hp', 'hpPct', false], ['.dc-b-dmg', 'damagePct', false],
      ['.dc-b-atk', 'attackCastSpeedPct', true], ['.dc-b-ms', 'moveSpeedPct', true],
      ['.dc-b-ele', 'allEleResPct', true], ['.dc-b-chaos', 'chaosResPct', true],
      ['.dc-b-critc', 'critChancePct', true], ['.dc-b-critm', 'critMultiPct', true],
      ['.dc-b-fire', 'physAsExtraFirePct', true], ['.dc-b-cold', 'physAsExtraColdPct', true],
      ['.dc-b-light', 'physAsExtraLightningPct', true], ['.dc-b-exchaos', 'physAsExtraChaosPct', true],
    ];
    for (const [sel, prop, isInt] of bindings) {
      const inp = card.querySelector(sel);
      if (inp) inp.oninput = () => {
        if (!Number.isFinite(inp.valueAsNumber)) return;
        b[prop] = isInt ? Math.round(inp.valueAsNumber) : inp.valueAsNumber;
        sync();
      };
    }
    const rstBtn = card.querySelector('[data-dc-boss-rst]');
    if (rstBtn) rstBtn.onclick = () => {
      dcDraft.bossOverrides[key] = dcDefaultBossOverride();
      renderDcBossConfiguredList();
      updateDcSubtabCounts();
      dcNotifyDraft();
    };
    const delBtn = card.querySelector('[data-dc-boss-del]');
    if (delBtn) delBtn.onclick = () => {
      delete dcDraft.bossOverrides[key];
      renderDcBossConfiguredList();
      renderDcBossSearchResults();
      updateDcSubtabCounts();
      dcNotifyDraft();
    };
  });
}

function renderDifficultyBossesPane() {
  const pane = $('dcPaneBosses');
  if (!pane || !difficultyState || !dcDraft) return;
  const t = dcT();
  const cats = [{ key: 'all', nameRu: t.bossCatAll, nameEn: t.bossCatAll }, ...(difficultyState.bossCategories || [])];
  const catPills = cats.map(c => `
    <button type="button" class="dc-seg-btn ${dcBossSearchCategory === c.key ? 'active' : ''}" data-dc-boss-cat="${esc(c.key)}">
      ${esc(lang === 'en' ? c.nameEn : c.nameRu)}
    </button>`).join('');

  pane.innerHTML = `
    <div class="card dc-card">
      <div class="dc-card-head dc-card-head-between">
        <div class="dc-card-head-main">
          <span class="dc-group-ico" aria-hidden="true">${DC_SVG.bosses}</span>
          <div>
            <h3>${esc(t.bossTitle)}</h3>
            <div class="dc-muted-line">${esc(t.bossSub)}</div>
          </div>
        </div>
        <span class="badge">${esc(t.bossCatalogCount(difficultyState.bossCatalogTotal || 0))}</span>
      </div>

      <div class="dc-boss-toolbar">
        <input type="search" id="dcBossSearchInput" class="dc-search-input" value="${esc(dcBossSearchQuery)}" placeholder="${esc(t.bossSearchPh)}">
        <div class="dc-seg-group">${catPills}</div>
      </div>

      <div class="dc-boss-search-list" id="dcBossSearchList"></div>
    </div>

    <div class="card dc-card">
      <div class="dc-card-head dc-card-head-between">
        <div class="dc-card-head-main">
          <h3>${esc(t.bossConfiguredTitle)}</h3>
          <span class="badge" id="dcBossConfiguredCount">${Object.keys(dcDraft.bossOverrides || {}).length}</span>
        </div>
      </div>
      <div class="dc-boss-configured-list" id="dcBossConfiguredList"></div>
    </div>
  `;

  const searchInp = $('dcBossSearchInput');
  if (searchInp) {
    searchInp.oninput = () => {
      dcBossSearchQuery = searchInp.value;
      clearTimeout(dcBossSearchTimer);
      dcBossSearchTimer = setTimeout(() => fetchDifficultyBossSearch(), 180);
    };
  }
  pane.querySelectorAll('[data-dc-boss-cat]').forEach(btn => {
    btn.onclick = () => {
      dcBossSearchCategory = btn.dataset.dcBossCat;
      pane.querySelectorAll('[data-dc-boss-cat]').forEach(b => b.classList.toggle('active', b === btn));
      fetchDifficultyBossSearch();
    };
  });

  renderDcBossSearchResults();
  renderDcBossConfiguredList();
}

// ---- Subtab 4: League Mechanics ----
function renderDifficultyLeaguesPane() {
  const pane = $('dcPaneLeagues');
  if (!pane || !difficultyState || !dcDraft) return;
  const t = dcT();
  const metas = difficultyState.leagueMechanicsMeta || [];
  const leagues = dcDraft.leagueMechanics || {};
  const modCount = metas.filter(m => dcIsLeagueModified(leagues[m.key])).length;

  const groupBtns = [
    ['all', t.lgGrpAll],
    ['map', t.lgGrpMap],
    ['endgame', t.lgGrpEndgame],
    ['modified', t.lgGrpMod],
  ].map(([k, lbl]) => `
    <button type="button" class="dc-seg-btn ${dcLeagueFilterGroup === k ? 'active' : ''}" data-dc-lg-grp="${k}">${esc(lbl)}</button>`).join('');

  pane.innerHTML = `
    <div class="card dc-card">
      <div class="dc-card-head dc-card-head-between">
        <div class="dc-card-head-main">
          <span class="dc-group-ico" aria-hidden="true">${DC_SVG.leagues}</span>
          <div>
            <h3>${esc(t.lgTitle)}</h3>
            <div class="dc-muted-line">${esc(t.lgSub)}</div>
          </div>
        </div>
        <div class="dc-head-actions">
          <span class="badge ${modCount > 0 ? 'ok' : ''}" id="dcLeagueModBadge">${esc(t.lgActiveCount(modCount, metas.length))}</span>
          <button type="button" class="btn-sm" id="btnDcResetLeagues" ${modCount > 0 ? '' : 'disabled'}>${esc(t.lgResetAll)}</button>
        </div>
      </div>

      <div class="dc-boss-toolbar">
        <input type="search" id="dcLeagueSearchInput" class="dc-search-input" value="${esc(dcLeagueSearchQuery)}" placeholder="${esc(t.lgSearchPh)}">
        <div class="dc-seg-group">${groupBtns}</div>
      </div>
    </div>

    <div class="dc-lg-grid" id="dcLeagueCardsGrid"></div>
  `;

  const searchInp = $('dcLeagueSearchInput');
  if (searchInp) {
    searchInp.oninput = () => {
      dcLeagueSearchQuery = searchInp.value;
      renderDcLeagueCardsGrid();
    };
  }
  pane.querySelectorAll('[data-dc-lg-grp]').forEach(btn => {
    btn.onclick = () => {
      dcLeagueFilterGroup = btn.dataset.dcLgGrp;
      pane.querySelectorAll('[data-dc-lg-grp]').forEach(b => b.classList.toggle('active', b === btn));
      renderDcLeagueCardsGrid();
    };
  });
  const rstAll = $('btnDcResetLeagues');
  if (rstAll) rstAll.onclick = () => {
    dcDraft.leagueMechanics = {};
    renderDifficultyLeaguesPane();
    updateDcSubtabCounts();
    dcNotifyDraft();
  };

  renderDcLeagueCardsGrid();
}

function renderDcLeagueCardsGrid() {
  const grid = $('dcLeagueCardsGrid');
  if (!grid || !difficultyState || !dcDraft) return;
  const t = dcT();
  const metas = difficultyState.leagueMechanicsMeta || [];
  const leagues = dcDraft.leagueMechanics || {};
  const q = dcLeagueSearchQuery.trim().toLowerCase();

  const filtered = metas.filter(meta => {
    const isMod = dcIsLeagueModified(leagues[meta.key]);
    if (dcLeagueFilterGroup === 'modified' && !isMod) return false;
    if ((dcLeagueFilterGroup === 'map' || dcLeagueFilterGroup === 'endgame') && meta.group !== dcLeagueFilterGroup) return false;
    if (q) {
      const ui = DC_LEAGUE_UI[meta.key];
      const hay = `${ui?.ru || ''} ${meta.nameRu} ${meta.nameEn} ${meta.descRu} ${meta.descEn} ${meta.key}`.toLowerCase();
      if (!hay.includes(q)) return false;
    }
    return true;
  });

  if (filtered.length === 0) {
    grid.innerHTML = `<div class="card dc-empty-plate dc-lg-span-all">${esc(t.lgEmptyFiltered)}</div>`;
    return;
  }

  grid.innerHTML = filtered.map(meta => {
    const lp = leagues[meta.key] || dcDefaultLeagueProfile();
    const isMod = dcIsLeagueModified(lp);
    const ui = DC_LEAGUE_UI[meta.key];
    const title = lang === 'en' ? meta.nameEn : (ui?.ru || meta.nameRu);
    const desc = lang === 'en' ? meta.descEn : meta.descRu;
    const icoSvg = (typeof leagueGroupIcon === 'function' && ui?.icon)
      ? leagueGroupIcon(ui.icon)
      : DC_SVG.leagues;
    const grpTag = meta.group === 'endgame' ? t.lgTagEndgame : t.lgTagMap;
    return `<div class="card dc-lg-card ${isMod ? 'is-modified' : ''}" data-dc-lg-key="${esc(meta.key)}">
      <div class="dc-lg-card-head">
        <div class="dc-lg-card-lead">
          <span class="dc-lg-ico" aria-hidden="true">${icoSvg}</span>
          <div class="dc-lg-card-title">
            <div class="dc-lg-title-row">
              <strong>${esc(title)}</strong>
              <span class="dc-lg-grp-pill">${esc(grpTag)}</span>${isMod ? ` <span class="mod-tag">${esc(t.lgModBadge)}</span>` : ''}
            </div>
            <div class="dc-lg-card-desc">${esc(desc)}</div>
          </div>
        </div>
        <button type="button" class="btn-sm ghost" data-dc-lg-rst="${esc(meta.key)}" ${isMod ? '' : 'disabled'}>${esc(t.lgResetOne)}</button>
      </div>
      <div class="dc-lg-params-grid">
        <div class="dc-mini-field"><label>${esc(t.thHp)}</label><input type="number" step="0.1" min="10" max="2000" class="dc-l-hp" value="${lp.hpPct ?? 100}"></div>
        <div class="dc-mini-field"><label>${esc(t.thDmg)}</label><input type="number" step="0.1" min="10" max="1000" class="dc-l-dmg" value="${lp.damagePct ?? 100}"></div>
        <div class="dc-mini-field"><label>${esc(t.lvlColSpd)}</label><input type="number" step="1" min="-60" max="150" class="dc-l-spd" value="${lp.speedPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thEleRes)}</label><input type="number" step="1" min="-100" max="75" class="dc-l-ele" value="${lp.allEleResPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thChaosRes)}</label><input type="number" step="1" min="-100" max="75" class="dc-l-chaos" value="${lp.chaosResPct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thCritC)}</label><input type="number" step="1" min="0" max="500" class="dc-l-critc" value="${lp.critChancePct ?? 0}"></div>
        <div class="dc-mini-field"><label>${esc(t.thCritM)}</label><input type="number" step="1" min="0" max="300" class="dc-l-critm" value="${lp.critMultiPct ?? 0}"></div>
      </div>
    </div>`;
  }).join('');

  grid.querySelectorAll('.dc-lg-card').forEach(card => {
    const key = card.dataset.dcLgKey;
    const sync = () => {
      const lp = {
        hpPct: card.querySelector('.dc-l-hp').valueAsNumber,
        damagePct: card.querySelector('.dc-l-dmg').valueAsNumber,
        speedPct: Math.round(card.querySelector('.dc-l-spd').valueAsNumber || 0),
        allEleResPct: Math.round(card.querySelector('.dc-l-ele').valueAsNumber || 0),
        chaosResPct: Math.round(card.querySelector('.dc-l-chaos').valueAsNumber || 0),
        critChancePct: Math.round(card.querySelector('.dc-l-critc').valueAsNumber || 0),
        critMultiPct: Math.round(card.querySelector('.dc-l-critm').valueAsNumber || 0),
      };
      if (!Number.isFinite(lp.hpPct) || !Number.isFinite(lp.damagePct)) return;
      const isMod = dcIsLeagueModified(lp);
      if (isMod) dcDraft.leagueMechanics[key] = lp;
      else delete dcDraft.leagueMechanics[key];
      card.classList.toggle('is-modified', isMod);
      const titleBox = card.querySelector('.dc-lg-title-row') || card.querySelector('.dc-lg-card-title');
      if (titleBox) {
        let pill = titleBox.querySelector('.mod-tag');
        if (isMod && !pill) {
          titleBox.insertAdjacentHTML('beforeend', ` <span class="mod-tag">${esc(dcT().lgModBadge)}</span>`);
        } else if (!isMod && pill) {
          pill.remove();
        }
      }
      const rst = card.querySelector('[data-dc-lg-rst]');
      if (rst) rst.disabled = !isMod;
      const modCount = metas.filter(m => dcIsLeagueModified(dcDraft.leagueMechanics[m.key])).length;
      const badge = $('dcLeagueModBadge');
      if (badge) {
        badge.textContent = dcT().lgActiveCount(modCount, metas.length);
        badge.className = 'badge' + (modCount > 0 ? ' ok' : '');
      }
      const rstAll = $('btnDcResetLeagues');
      if (rstAll) rstAll.disabled = modCount === 0;
      updateDcSubtabCounts();
      dcNotifyDraft();
    };
    card.querySelectorAll('input').forEach(inp => { inp.oninput = sync; });
    const rstBtn = card.querySelector('[data-dc-lg-rst]');
    if (rstBtn) rstBtn.onclick = () => {
      delete dcDraft.leagueMechanics[key];
      renderDifficultyLeaguesPane();
      updateDcSubtabCounts();
      dcNotifyDraft();
    };
  });
}

function renderDifficultyAll(scope = 'all') {
  if (!difficultyState) return;
  const cfg = difficultyState.config || {};
  const c = cfg.campaign || {};
  const pg = cfg.paragon || {};
  const t = dcT();

  const pgActive = !!(pg.enabled && (pg.maxLevel ?? 120) > 100);
  const campaignOnlyCount = Math.max(0, Number(difficultyState.campaignCount ?? 0) - (pgActive ? 1 : 0));
  for (const [id, cnt] of [['dcActiveBadge', difficultyState.monsterCount], ['campaignActiveBadge', campaignOnlyCount]]) {
    const badge = $(id);
    if (!badge) continue;
    badge.textContent = (lang === 'en' ? 'Active rules · ' : 'Активных правил · ') + (cnt ?? '—');
    badge.className = 'badge' + (cnt > 0 ? ' ok' : '');
  }
  const pgBadge = $('paragonActiveBadge');
  if (pgBadge) {
    pgBadge.textContent = pgActive
      ? (lang === 'en' ? `Active (101–${pg.maxLevel ?? 120})` : `Активно (101–${pg.maxLevel ?? 120})`)
      : (lang === 'en' ? 'Disabled' : 'Выключено');
    pgBadge.className = 'badge' + (pgActive ? ' ok' : '');
  }

  if (scope !== 'campaign' && scope !== 'paragon') {
    if (!dcDraft) dcDraft = dcEnsureDraft(cfg.monsters);
    renderDifficultyBasePane();
    renderDifficultyLevelsPane();
    renderDifficultyBossesPane();
    renderDifficultyLeaguesPane();
    updateDcSubtabCounts();
  }

  // ---- Campaign & Skill Points ----
  const questCount = (difficultyState.passiveQuests || []).length;
  const kitMode = (c.kitavaPenaltyMode || 'vanilla').toLowerCase();
  if (scope !== 'difficulty' && scope !== 'paragon') $('dcPaneCampaign').innerHTML = `
    <div class="card">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap">
        <h3 style="margin:0;font-size:15px">${esc(lang === 'ru' ? 'Включение и статус' : 'Status & Toggle')}</h3>
        <label class="chk-label" style="font-weight:600">
          <input type="checkbox" class="bs-toggle" id="dcCampEnabled" ${c.enabled ? 'checked' : ''}>
          <span>${esc(t.cMasterOn)}</span>
        </label>
      </div>
      <div id="dcCampMasterWarning" class="studio-notice warning" style="margin-top:10px">${esc(t.cWarnMaster)}
        <button class="btn-sm" type="button" id="dcEnableCampMaster">${esc(t.cEnableNow)}</button>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.cRatesTitle)}</h3>
      <div class="grid-3">
        <div class="field"><label>${esc(t.cActsXp)}</label><input type="number" step="0.01" min="0.1" max="20" id="dcActsXp" value="${c.actsXpMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.cActsIiq)}</label><input type="number" step="0.01" min="0.1" max="10" id="dcActsIiq" value="${c.actsLootQuantityMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.cActsIir)}</label><input type="number" step="0.01" min="0.1" max="10" id="dcActsIir" value="${c.actsLootRarityMultiplier ?? 1}"></div>
      </div>
      <div id="dcXpComboBanner" class="dc-xp-combo" aria-live="polite"></div>
      <div class="grid-2 dc-penalties">
        <div class="field">
          <label for="dcKitavaMode">${esc(t.cKitavaMode)}</label>
          <select id="dcKitavaMode">
            <option value="vanilla" ${kitMode === 'vanilla' ? 'selected' : ''}>${esc(t.cKitVanilla)}</option>
            <option value="half" ${kitMode === 'half' ? 'selected' : ''}>${esc(t.cKitHalf)}</option>
            <option value="none" ${kitMode === 'none' ? 'selected' : ''}>${esc(t.cKitNone)}</option>
            <option value="custom" ${kitMode === 'custom' ? 'selected' : ''}>${esc(t.cKitCustom)}</option>
          </select>
        </div>
        <div class="field"><label for="dcKitavaCustom">${esc(t.cKitCustomVal)}</label><input type="number" step="1" min="0" max="60" id="dcKitavaCustom" value="${c.kitavaCustomCompensationPct ?? 0}"></div>
        <div class="field"><label>${esc(t.cDeathActs)}</label><input type="number" step="0.01" min="0" max="20" id="dcDeathActs" value="${c.deathPenaltyActsPct ?? ''}" placeholder="0 / 5 / 10"></div>
        <div class="field"><label>${esc(t.cDeathMaps)}</label><input type="number" step="0.01" min="0" max="20" id="dcDeathMaps" value="${c.deathPenaltyMapsPct ?? ''}" placeholder="10"></div>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.cComfortTitle)}</h3>
      <div class="grid-3" style="margin-bottom:10px">
        <div class="field"><label>${esc(t.cChestDens)}</label><input type="number" step="0.01" min="0.2" max="10" id="dcChestDens" value="${c.campaignChestDensityMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.cCardPct)}</label><input type="number" step="0.01" min="0" max="100" id="dcCampCardPct" value="${c.campaignCardChancePct ?? ''}" placeholder="0.5"></div>
        <div class="field"><label>${esc(t.cMapMult)}</label><input type="number" step="0.01" min="0.1" max="20" id="dcCampMapMult" value="${c.campaignMapDropMultiplier ?? 1}"></div>
        <div class="field"><label>${esc(t.cStartLvl)}</label><input type="number" step="1" min="1" max="100" id="dcStartLvl" value="${c.newCharacterStartingLevel ?? 1}"></div>
        <div class="field"><label>${esc(t.cStartRefund)}</label><input type="number" step="1" min="0" max="200" id="dcStartRefund" value="${c.newCharacterBonusRefundPoints ?? 0}"></div>
      </div>
      <div style="display:flex;flex-direction:column;gap:8px">
        <div class="dc-door-row">
          <label class="chk-label"><input type="checkbox" class="bs-toggle" id="dcNoDoors" ${c.disableCampaignDoors ? 'checked' : ''}><span>${esc(t.cNoDoors)}</span></label>
          <div class="dc-door-hint">
            <span>${esc(t.doorQolHint)}</span>
            <button type="button" class="btn-sm ghost" id="btnJumpQolDoors">${esc(t.doorQolBtn)}</button>
          </div>
        </div>
        <label class="chk-label"><input type="checkbox" class="bs-toggle" id="dcNoDropPen" ${c.disableDropLevelPenalty ? 'checked' : ''}><span>${esc(t.cNoDropPen)}</span></label>
        <label class="chk-label"><input type="checkbox" class="bs-toggle" id="dcAutoWp" ${c.autoUnlockCampaignWaypoints ? 'checked' : ''}><span>${esc(t.cAutoWp)}</span></label>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.cPointsTitle)}</h3>
      <div class="grid-3">
        <div class="field">
          <label>${esc(t.cQuestBonus)}</label>
          <input type="number" step="1" min="0" max="3" id="dcBonusPerQuest" value="${c.bonusPassivesPerQuest ?? 0}">
          <small>${esc(t.cQuestCount(questCount))}</small>
        </div>
        <div class="field"><label>${esc(t.cFlatPassives)}</label><input type="number" step="1" min="0" max="30" id="dcFlatPassives" value="${c.flatBonusPassives ?? 0}"></div>
        <div class="field"><label>${esc(t.cFlatRefund)}</label><input type="number" step="1" min="0" max="200" id="dcFlatRefund" value="${c.flatBonusRefundPoints ?? 0}"></div>
        <div class="field"><label>${esc(t.cFlatAtlas)}</label><input type="number" step="1" min="0" max="40" id="dcFlatAtlas" value="${c.flatBonusAtlasPoints ?? 0}"></div>
        <div class="field"><label>${esc(t.cAtlasObjPct)}</label><input type="number" step="1" min="0" max="100" id="dcAtlasObjPct" value="${c.atlasObjectiveBonusPct ?? 0}"></div>
      </div>
    </div>
  `;

  if (scope !== 'difficulty' && scope !== 'paragon') {
    const box = document.createElement('div');
    box.className = 'dc-door-row';
    const line = document.createElement('label');
    line.className = 'chk-label';
    const toggle = document.createElement('input');
    toggle.type = 'checkbox';
    toggle.className = 'bs-toggle';
    toggle.id = 'dcQuestGems';
    toggle.checked = !!c.questGemsAllClasses;
    const title = document.createElement('span');
    title.id = 'dcQuestGemsTitle';
    title.textContent = t.questGems;
    const badge = document.createElement('span');
    toggle.addEventListener('change', showQuestPublication);
    badge.className = 'badge';
    badge.id = 'dcQuestGemsStatus';

    line.append(toggle, title, badge);
    const hint = document.createElement('div');
    hint.className = 'dc-door-hint';
    hint.textContent = t.questGemsHint;
    const reach = document.createElement('div');
    reach.className = 'warn-banner';
    reach.textContent = difficultyState.processScope?.[lang] || (lang === 'ru' ? 'Все лиги процесса' : 'All leagues in this process');
    box.append(line, hint, reach);
    $('dcAutoWp')?.closest('label')?.after(box);
    showQuestPublication();
  }

  // ---- Paragon 101-120 ----
  if (scope !== 'difficulty' && scope !== 'campaign') $('dcPaneParagon').innerHTML = `
    <div class="card">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap">
        <h3 style="margin:0;font-size:15px">${esc(t.pgMasterTitle)}</h3>
        <label class="chk-label" style="font-weight:600">
          <input type="checkbox" class="bs-toggle" id="dcPgEnabled" ${pg.enabled ? 'checked' : ''}>
          <span>${esc(t.pgMasterOn)}</span>
        </label>
      </div>
      <div style="margin-top:10px;padding:10px 12px;border:1px solid var(--border);border-radius:8px;background:var(--bg);font-size:12px;color:var(--muted);line-height:1.45">
        ${esc(t.pgNote)}
      </div>
    </div>

    <div class="card">
      <div class="grid-4">
        <div class="field"><label>${esc(t.pgMaxLvl)}</label><input type="number" step="1" min="100" max="120" id="dcPgMaxLvl" value="${pg.maxLevel ?? 120}"></div>
        <div class="field"><label>${esc(t.pgBaseXp)}</label><input type="number" step="1" min="1000000" max="2000000000" id="dcPgBaseXp" value="${pg.baseXpFor101 ?? 50000000}"></div>
        <div class="field"><label>${esc(t.pgGrowth)}</label><input type="number" step="0.001" min="1" max="3" id="dcPgGrowth" value="${pg.xpGrowthFactor ?? 1.25}"></div>
        <div class="field"><label>${esc(t.pgPtsPerLvl)}</label><input type="number" step="1" min="0" max="5" id="dcPgPtsPerLvl" value="${pg.passivePointsPerLevel ?? 1}"></div>
        <div class="field"><label>${esc(t.pgLifePerLvl)}</label><input type="number" step="1" min="0" max="100" id="dcPgLifePerLvl" value="${pg.flatLifePerLevel ?? 0}"></div>
        <div class="field"><label>${esc(t.pgAttrPerLvl)}</label><input type="number" step="1" min="0" max="20" id="dcPgAttrPerLvl" value="${pg.allAttributesPerLevel ?? 0}"></div>
        <div class="field"><label>${esc(t.pgIiqPerLvl)}</label><input type="number" step="1" min="0" max="10" id="dcPgIiqPerLvl" value="${pg.iiqPctPerLevel ?? 0}"></div>
      </div>
      <div style="margin-top:10px">
        <label class="chk-label"><input type="checkbox" class="bs-toggle" id="dcPgAnnounce" ${pg.announceLevelUp !== false ? 'checked' : ''}><span>${esc(t.pgAnnounce)}</span></label>
      </div>
    </div>

    <div class="card">
      <h3 style="margin:0 0 8px;font-size:14.5px;color:var(--accent)">${esc(t.pgPreviewTitle)}</h3>
      <div style="overflow-x:auto">
        <table>
          <thead>
            <tr>
              <th>${esc(t.thPgLvl)}</th>
              <th>${esc(t.thPgReq)}</th>
              <th>${esc(t.thPgCum)}</th>
              <th>${esc(t.thPgPts)}</th>
            </tr>
          </thead>
          <tbody id="dcPgPreviewBody"></tbody>
        </table>
      </div>
    </div>
  `;

  if (scope !== 'difficulty' && scope !== 'campaign') {
    ['dcPgMaxLvl', 'dcPgBaseXp', 'dcPgGrowth', 'dcPgPtsPerLvl'].forEach(id => {
      const el = $(id);
      if (el) el.oninput = renderParagonPreview;
    });
    for (const field of document.querySelectorAll('#dcPaneParagon .field')) {
      const label = field.querySelector(':scope > label:not(.chk-label)');
      const control = field.querySelector('input[type=number], select');
      if (!label || !control?.id) continue;
      label.htmlFor = control.id;
    }
    renderParagonPreview();
  }
  if (scope !== 'difficulty' && scope !== 'paragon') {
    for (const field of document.querySelectorAll('#dcPaneCampaign .field')) {
      const label = field.querySelector(':scope > label:not(.chk-label)');
      const control = field.querySelector('input[type=number], select');
      if (!label || !control?.id) continue;
      label.htmlFor = control.id;
    }
    if ($('dcKitavaMode')) $('dcKitavaMode').onchange = syncDifficultyHints;
    if ($('dcCampEnabled')) $('dcCampEnabled').onchange = () => {
      syncDifficultyHints();
      updateCampaignXpCombo();
      if (typeof syncV14ProgressionDropPreview === 'function') syncV14ProgressionDropPreview();
    };
    if ($('dcNoDropPen')) $('dcNoDropPen').onchange = () => {
      if (typeof syncV14ProgressionDropPreview === 'function') syncV14ProgressionDropPreview();
    };
    if ($('dcActsXp')) $('dcActsXp').oninput = updateCampaignXpCombo;
    if ($('dcEnableCampMaster')) $('dcEnableCampMaster').onclick = () => {
      const master = $('dcCampEnabled');
      if (!master.checked) master.click();
      master.focus({ preventScroll: true });
    };
    if ($('btnJumpQolDoors')) $('btnJumpQolDoors').onclick = () => {
      if (typeof switchTab === 'function') switchTab('campaign', 'qol');
      setTimeout(() => {
        const target = $('qolAutoOpenDoors')?.closest('.is-modified, div') || $('qolAutoOpenDoors') || $('qolConvenienceCard');
        if (target) {
          target.scrollIntoView?.({ behavior: 'smooth', block: 'center' });
          target.classList?.add('bs-search-highlight');
          setTimeout(() => target.classList?.remove('bs-search-highlight'), 1800);
        }
      }, 80);
    };
    syncDifficultyHints();
    updateCampaignXpCombo();
  }
}

function updateCampaignXpCombo() {
  const t = dcT();
  const campOn = !!$('dcCampEnabled')?.checked;
  const actsRaw = $('dcActsXp')?.valueAsNumber;
  const actsMult = campOn && Number.isFinite(actsRaw) && actsRaw > 0 ? actsRaw : 1;
  const fastConflict = typeof fastCampaignState !== 'undefined' && !!fastCampaignState?.originalActive;
  const fastOn = !!$('fcEnabled')?.checked && !fastConflict;
  const fastRaw = $('fcXp')?.valueAsNumber;
  const fastMult = fastOn && Number.isFinite(fastRaw) && fastRaw > 0 ? fastRaw : 1;
  const total = Math.round(actsMult * fastMult * 100) / 100;
  const fmt = x => (Math.round(x * 100) / 100).toFixed(2).replace(/\.?0+$/, '');
  const stacked = actsMult > 1.0001 && fastMult > 1.0001;

  const paintCombo = (el, jumpRoute, jumpLabel, alwaysShow) => {
    if (!el) return;
    const show = alwaysShow || stacked || actsMult > 1.0001 || fastMult > 1.0001;
    el.classList.toggle('hidden', !show);
    el.classList.toggle('is-stacked', stacked);
    el.innerHTML = `<div class="dc-xp-combo-main">
        <span>${esc(t.xpComboTitle)}</span>
        <span class="dc-xp-combo-val">×${esc(fmt(total))}</span>
        <span class="dc-xp-combo-formula">(${esc(t.xpComboFormula(fmt(actsMult), fmt(fastMult)))})</span>
      </div><div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap">${stacked ? `<span class="dc-xp-combo-warn">⚠ ${esc(t.xpComboStackWarn)}</span>` : ''}<button type="button" class="btn-sm ghost" data-xp-jump="${esc(jumpRoute)}">${esc(jumpLabel)}</button></div>`;
    const btn = el.querySelector('[data-xp-jump]');
    if (btn) btn.onclick = () => {
      if (typeof openAdminRoute === 'function') openAdminRoute(btn.dataset.xpJump);
    };
  };

  paintCombo($('dcXpComboBanner'), 'qol/fastcampaign', t.xpComboJumpFast, true);
  paintCombo($('fcXpComboBanner'), 'qol/acts', t.xpComboJumpActs, false);
}

function syncDifficultyHints() {
  if (!difficultyLoaded) return;
  const campWarn = $('dcCampMasterWarning');
  if (campWarn && $('dcCampEnabled')) campWarn.classList.toggle('hidden', $('dcCampEnabled').checked);
  const custom = $('dcKitavaCustom');
  if (custom && $('dcKitavaMode')) {
    custom.disabled = $('dcKitavaMode').value !== 'custom';
    if (custom.disabled && !validNumbers([custom], false)) custom.value = difficultyState.config.campaign.kitavaCustomCompensationPct ?? 0;
  }
}

function renderParagonPreview() {
  const tbody = $('dcPgPreviewBody');
  if (!tbody) return;
  const fields = ['dcPgMaxLvl', 'dcPgBaseXp', 'dcPgGrowth', 'dcPgPtsPerLvl'].map(id => $(id));
  if (!validNumbers(fields, false)) return;
  const [maxLvl, baseXp, growth, ptsPer] = fields.map(el => el.valueAsNumber);

  let cum = 0;
  let rows = '';
  for (let lvl = 101; lvl <= maxLvl; lvl++) {
    const idx = lvl - 101;
    const raw = baseXp * Math.pow(growth, idx);
    const req = raw % 1 === .5 ? Math.round(raw / 2) * 2 : Math.round(raw);
    cum += req;
    const totalPts = (lvl - 100) * ptsPer;
    rows += `<tr>
      <td><strong>100 (+${lvl - 100}) = ${lvl}</strong></td>
      <td>${esc(dcFormatXp(req))}</td>
      <td style="color:var(--muted)">${esc(dcFormatXp(cum))}</td>
      <td style="color:var(--ok)">+${totalPts}</td>
    </tr>`;
  }
  tbody.innerHTML = rows || `<tr><td colspan="4" style="color:var(--muted);text-align:center">—</td></tr>`;
}

function collectDifficultyForm() {
  const num = id => $(id)?.valueAsNumber;
  const optNum = id => !$(id) || $(id).value === '' ? null : num(id);

  const m = dcDraft ? structuredClone(dcDraft) : dcEnsureDraft(null);
  // Strip neutral-only boss/league entries before saving/diffing so adding & leaving neutral doesn't bloat config.
  const cleanBosses = {};
  for (const [k, v] of Object.entries(m.bossOverrides || {})) {
    if (dcIsBossModified(v)) cleanBosses[k] = v;
  }
  const cleanLeagues = {};
  for (const [k, v] of Object.entries(m.leagueMechanics || {})) {
    if (dcIsLeagueModified(v)) cleanLeagues[k] = v;
  }
  const cleanProfiles = {};
  for (const [k, v] of Object.entries(m.profiles || {})) {
    if (dcIsProfileModified(v)) cleanProfiles[k] = v;
  }

  return {
    monsters: {
      enabled: !!m.enabled,
      limitHp: !!m.limitHp,
      maxMonsterHp: m.maxMonsterHp,
      maxDpsMultiplier: m.maxDpsMultiplier,
      privateLeague: m.privateLeague,
      globalHpMultiplier: m.globalHpMultiplier,
      globalDamageMultiplier: m.globalDamageMultiplier,
      globalSpeedPct: m.globalSpeedPct,
      globalCritChancePct: m.globalCritChancePct,
      globalCritMultiPct: m.globalCritMultiPct,
      physAsExtraFirePct: m.physAsExtraFirePct,
      physAsExtraColdPct: m.physAsExtraColdPct,
      physAsExtraLightningPct: m.physAsExtraLightningPct,
      physAsExtraChaosPct: m.physAsExtraChaosPct,
      mapExtraProjectiles: m.mapExtraProjectiles,
      playerPenalties: m.playerPenalties,
      showInMapOverlay: !!m.showInMapOverlay,
      profiles: cleanProfiles,
      density: m.density,
      areaLevelRules: m.areaLevelRules || [],
      bossOverrides: cleanBosses,
      leagueMechanics: cleanLeagues,
    },
    campaign: {
      enabled: !!$('dcCampEnabled')?.checked,
      actsXpMultiplier: num('dcActsXp'),
      actsLootQuantityMultiplier: num('dcActsIiq'),
      actsLootRarityMultiplier: num('dcActsIir'),
      kitavaPenaltyMode: $('dcKitavaMode')?.value || 'vanilla',
      kitavaCustomCompensationPct: num('dcKitavaCustom'),
      deathPenaltyActsPct: optNum('dcDeathActs'),
      deathPenaltyMapsPct: optNum('dcDeathMaps'),
      campaignChestDensityMultiplier: num('dcChestDens'),
      disableCampaignDoors: !!$('dcNoDoors')?.checked,
      disableDropLevelPenalty: !!$('dcNoDropPen')?.checked,
      campaignCardChancePct: optNum('dcCampCardPct'),
      campaignMapDropMultiplier: num('dcCampMapMult'),
      autoUnlockCampaignWaypoints: !!$('dcAutoWp')?.checked,
      questGemsAllClasses: !!$('dcQuestGems')?.checked,
      newCharacterStartingLevel: num('dcStartLvl'),
      newCharacterBonusRefundPoints: num('dcStartRefund'),
      bonusPassivesPerQuest: num('dcBonusPerQuest'),
      flatBonusPassives: num('dcFlatPassives'),
      flatBonusRefundPoints: num('dcFlatRefund'),
      flatBonusAtlasPoints: num('dcFlatAtlas'),
      atlasObjectiveBonusPct: num('dcAtlasObjPct'),
    },
    paragon: {
      enabled: !!$('dcPgEnabled')?.checked,
      maxLevel: num('dcPgMaxLvl'),
      baseXpFor101: num('dcPgBaseXp'),
      xpGrowthFactor: num('dcPgGrowth'),
      passivePointsPerLevel: num('dcPgPtsPerLvl'),
      flatLifePerLevel: num('dcPgLifePerLvl'),
      allAttributesPerLevel: num('dcPgAttrPerLvl'),
      iiqPctPerLevel: num('dcPgIiqPerLvl'),
      announceLevelUp: !!$('dcPgAnnounce')?.checked,
    },
  };
}

function collectCampaignForm() {
  return collectDifficultyForm().campaign;
}

function collectParagonForm() {
  return collectDifficultyForm().paragon;
}

function difficultyPayload(scope) {
  const { monsters, campaign, paragon } = collectDifficultyForm();
  if (scope === 'difficulty') return { monsters };
  if (scope === 'paragon') {
    return {
      campaign: structuredClone(campaignOnlySaved || difficultyState?.config?.campaign || CAMPAIGN_DEFAULTS),
      paragon,
    };
  }
  return {
    campaign,
    paragon: structuredClone(paragonSaved || difficultyState?.config?.paragon || PARAGON_DEFAULTS),
  };
}

function collectCampaignHubConfig() {
  return {
    campaign: collectCampaignForm(),
    fastCampaign: typeof readFastCampaign === 'function' ? readFastCampaign() : null,
    skipCampaign: typeof readSkipCampaignPayload === 'function' ? readSkipCampaignPayload() : null,
    progression: typeof readV14ProgressionDraft === 'function' ? readV14ProgressionDraft() : null,
    treePoints: globalThis.bsTreePoints?.read() ?? null,
  };
}

function isCampaignDifficultyDirty() {
  return difficultyLoaded && campaignOnlySaved
    && JSON.stringify(collectCampaignForm()) !== JSON.stringify(campaignOnlySaved);
}

async function saveDifficulty(scope, reset = false, opts = null) {
  if (!difficultyLoaded || !difficultyState.scopedSave) {
    if (!opts?.silentToast && typeof toast === 'function') {
      toast(lang === 'ru' ? 'Для раздельного сохранения обновите сервер.' : 'Reload the server to save sections separately.');
    }
    return false;
  }
  const campaign = scope === 'campaign';
  const root = $(campaign ? 'panelCampaign' : 'panelDifficulty');
  if (root?.inert) return false;
  const optional = new Set(['dcCampMagPct', 'dcCampRarePct', 'dcMapMagPct', 'dcMapRarePct', 'dcDeathActs', 'dcDeathMaps', 'dcCampCardPct']);
  const numInputs = campaign
    ? document.querySelectorAll('#dcPaneCampaign input[type="number"]')
    : (root ? root.querySelectorAll('input[type="number"]') : []);
  if (reset) {
    if (!(await bsConfirm(campaign ? (lang === 'ru' ? 'Вернуть стандартные настройки кампании и очков умений?' : 'Restore campaign progression defaults?') : dcT().confirmReset))) return false;
  } else if (root && typeof validNumbers === 'function' && !validNumbers(numInputs, true, el => optional.has(el.id))) return false;
  if (root) root.inert = true;
  try {
    const path = campaign && reset
      ? '/api/difficulty/save?scope=campaign'
      : '/api/difficulty/' + (reset ? 'reset' : 'save') + '?scope=' + scope;
    const headers = { 'Content-Type': 'application/json' };
    if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
    const bodyObj = campaign && reset
      ? {
          campaign: structuredClone(CAMPAIGN_DEFAULTS),
          paragon: structuredClone(paragonSaved || difficultyState?.config?.paragon || PARAGON_DEFAULTS),
        }
      : (reset ? undefined : difficultyPayload(scope));
    const r = await apiRequest(path, {
      method: 'POST', headers,
      body: bodyObj ? JSON.stringify(bodyObj) : undefined
    });
    if (!r.ok) return false;
    acceptDifficulty(r.data.state, scope, 'saved');
    if (!opts?.silentToast && typeof toast === 'function') toast(reset ? dcT().toastReset : dcT().toastSaved);
    return true;
  } finally {
    if (root) root.inert = false;
  }
}

async function saveParagon(reset = false, opts = null) {
  if (!difficultyLoaded || !difficultyState?.scopedSave) {
    if (!opts?.silentToast && typeof toast === 'function') {
      toast(lang === 'ru' ? 'Для раздельного сохранения обновите сервер.' : 'Reload the server to save sections separately.');
    }
    return false;
  }
  const root = $('panelParagon');
  if (root?.inert) return false;
  const numInputs = document.querySelectorAll('#dcPaneParagon input[type="number"]');
  if (reset) {
    if (!(await bsConfirm(lang === 'ru' ? 'Вернуть стандартные настройки Парагона?' : 'Restore Paragon defaults?'))) return false;
  } else if (typeof validNumbers === 'function' && !validNumbers(numInputs, true)) return false;
  if (root) root.inert = true;
  try {
    const headers = { 'Content-Type': 'application/json' };
    if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
    const bodyObj = {
      campaign: structuredClone(campaignOnlySaved || difficultyState?.config?.campaign || CAMPAIGN_DEFAULTS),
      paragon: reset ? structuredClone(PARAGON_DEFAULTS) : collectParagonForm(),
    };
    const r = await apiRequest('/api/difficulty/save?scope=campaign', {
      method: 'POST', headers,
      body: JSON.stringify(bodyObj),
    });
    if (!r.ok) return false;
    acceptDifficulty(r.data.state, 'paragon', 'saved');
    if (!opts?.silentToast && typeof toast === 'function') toast(reset ? dcT().toastReset : dcT().toastSaved);
    return true;
  } finally {
    if (root) root.inert = false;
  }
}

async function discardParagon() {
  if (difficultyLoaded && difficultyState) {
    renderDifficultyAll('paragon');
    paragonSaved = structuredClone(collectParagonForm());
    if (typeof studioNav !== 'undefined') studioNav.baseline('paragon');
  } else {
    await loadDifficulty('paragon');
  }
}

async function saveCampaignHub() {
  const optional = new Set(['dcDeathActs', 'dcDeathMaps', 'dcCampCardPct']);
  const tasks = [];
  if (globalThis.bsTreePoints?.dirty()) {
    tasks.push({ validate: bsTreePoints.validate, run: bsTreePoints.save });
  }
  if (isCampaignDifficultyDirty()) {
    tasks.push({
      validate: () => typeof validNumbers !== 'function'
        || validNumbers(document.querySelectorAll('#dcPaneCampaign input[type="number"]'), true, el => optional.has(el.id)),
      run: opts => saveDifficulty('campaign', false, opts),
    });
  }
  if (typeof isFastCampaignDirty === 'function' && isFastCampaignDirty()) {
    tasks.push({
      validate: () => typeof validNumbers !== 'function' || validNumbers([$('fcXp'), $('fcSpeed')]),
      run: opts => saveFastCampaign(opts),
    });
  }
  if (typeof isSkipCampaignDirty === 'function' && isSkipCampaignDirty()) {
    tasks.push({
      validate: () => typeof validNumbers !== 'function' || validNumbers($('panelSkipCampaign').querySelectorAll('input[type="number"]:not(#scRewardAmount)')),
      run: opts => saveSkipCampaignConfig(opts),
    });
  }
  if (typeof isV14ProgressionDirty === 'function' && isV14ProgressionDirty()) {
    tasks.push({
      validate: () => typeof validateV14ProgressionDraft !== 'function' || validateV14ProgressionDraft(true),
      run: opts => saveV14Progression(opts),
    });
  }
  if (tasks.length === 0) return saveDifficulty('campaign');
  for (const task of tasks) {
    if (!task.validate()) return false;
  }
  for (let i = 0; i < tasks.length; i++) {
    const ok = await tasks[i].run({
      skipRevision: i < tasks.length - 1,
      silentToast: tasks.length > 1,
    });
    if (!ok) return false;
  }
  if (tasks.length > 1) {
    if (typeof loadRevisions === 'function') loadRevisions();
    toast(dcT().toastSaved);
  }
  return true;
}

async function discardCampaignHub() {
  if (difficultyLoaded && difficultyState) {
    renderDifficultyAll('campaign');
    campaignOnlySaved = structuredClone(collectCampaignForm());
    campaignDifficultySaved = {
      campaign: structuredClone(campaignOnlySaved),
      paragon: structuredClone(paragonSaved || difficultyState?.config?.paragon || PARAGON_DEFAULTS),
    };
  } else {
    await loadDifficulty('campaign');
  }
  if (typeof discardFastCampaign === 'function') discardFastCampaign();
  if (typeof discardSkipCampaign === 'function') discardSkipCampaign();
  if (typeof discardV14Progression === 'function') discardV14Progression();
  globalThis.bsTreePoints?.discard();
  if (typeof studioNav !== 'undefined') studioNav.baseline('campaign');
  updateCampaignXpCombo();
}

function wireDifficultyEvents() {
  const panes = {
    base: 'dcPaneBase',
    levels: 'dcPaneLevels',
    bosses: 'dcPaneBosses',
    leagues: 'dcPaneLeagues',
    campaign: 'dcPaneCampaignWrap',
    fast: 'panelFastCampaign',
    skip: 'panelSkipCampaign',
  };
  document.querySelectorAll('#panelDifficulty .bs-subtab, #pageCampaign .bs-subtab').forEach(btn => {
    btn.setAttribute('aria-controls', panes[btn.dataset.sub]);
    btn.onclick = () => switchDifficultySubtab(btn.dataset.sub);
  });
  switchDifficultySubtab('base', false);
  switchDifficultySubtab('campaign', false);
  $('btnSaveDifficulty').onclick = () => saveDifficulty('difficulty');
  $('btnResetDifficulty').onclick = () => saveDifficulty('difficulty', true);
  studioNav.register('difficulty', {
    save: () => saveDifficulty('difficulty'),
    discard: discardDifficulty
  });
  $('btnSaveCampaign').onclick = () => saveCampaignHub();
  $('btnResetCampaign').onclick = () => saveDifficulty('campaign', true);
  studioNav.register('campaign', {
    save: saveCampaignHub,
    discard: discardCampaignHub
  });
  if ($('btnSaveParagon')) $('btnSaveParagon').onclick = () => saveParagon(false);
  if ($('btnResetParagon')) $('btnResetParagon').onclick = () => saveParagon(true);
  studioNav.register('paragon', {
    save: () => saveParagon(false),
    discard: discardParagon
  });
}

if (typeof bsSync !== 'undefined') {
  bsSync.register('difficulty', {
    view: 'difficulty',
    ensureLoaded: () => (difficultyLoaded && dcDraft) ? Promise.resolve(true) : loadDifficulty('difficulty'),
    isLoaded: () => !!difficultyLoaded && !!dcDraft,
    getDraft: () => dcDraft,
    getSaved: () => difficultySaved,
    applyExternal: () => {
      if (difficultyState) renderDifficultyAll('difficulty');
    },
    save: opts => saveDifficulty('difficulty', false, opts),
    discard: opts => discardDifficulty(opts),
    dirtyCount: () => difficultyDirtyCount(),
    isDirty: () => difficultyDirtyCount() > 0,
    countActive: key => countDifficultyActive(key)
  });
}
