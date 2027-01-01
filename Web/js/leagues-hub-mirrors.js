// Declarative League Hub registry (v1.4-ready) & live two-way sync mirrors over window.bsSync.
// Never duplicate native #id attributes; every mirror control uses data-sync-domain + data-sync-field.

const LEAGUES_HUB_I18N = {
  ru: {
    backAll: '← Все лиги',
    resetLeague: 'Сбросить лигу',
    confirmResetLeague: name => `Сбросить настройки лиги «${name}» к исходным?`,
    toastLeagueReset: name => `Настройки лиги «${name}» сброшены в черновике.`,
    syncedBadge: 'Синхронизировано ↔',
    loadingDomain: 'Загрузка связанных настроек…',
    relatedLabel: 'Связанные разделы:',
    tagMaps: 'Карты',
    tagSub: 'Подлодка',
    tagWomb: 'Wombgifts',
    tagTree: 'Дерево',
    tagCraft: 'Крафт',
    tagRestored: 'Восстановленное',
    tagDiff: 'Сложность',
    tagExchange: 'Биржа',
    tagEconomy: 'Экономика',
    tagLoot: 'Лут',
    tagModules: 'Модули',
    tagWaves: 'Симулякр',
    tagFormulas: 'Формулы',
    tagTempest: 'Бури',
    tabMap: 'Встречи на картах',
    tabGlobalModules: 'Модули',
    tabGlobalKirac: 'Устройство карт',
    tabSettlersNative: 'Кингсмарш',
    tabWildwoodNative: 'Модуль леса',
    tabShrineEvolution: 'Эволюция',
    tabShrineCombinations: 'Сочетания святилищ',
    tabMercTrarthus: 'Дуэли и спутник',
    tabDeliriumSimulacrum: 'Волны Симулякра',
    tabSanctumFormulas: 'Решимость и ловушки',
    tabCalculations: 'Расчёты и награды',
    tabTempest: 'Бури',
    tabBreachMap: 'Встречи и карты',
    tabWombgifts: 'Wombgifts',
    tabBreachTree: 'Дерево Breach',
    tabDwSurface: 'Встречи на картах',
    tabDwDive: 'Подлодка, сера и фонари',
    tabDwSeabed: 'Сундуки, дно и бутылки',
    tabWildwoodSpawn: 'Спавн леса и огоньки',
    tabWildwoodAff: 'Affliction: Восхождения, Чармы и TWWT',
    tabHarvestGrove: 'Священная роща',
    tabHarvestClassic: 'Classic Harvest',
    tabDelveMine: 'Шахта и Нико',
    tabDelvePools: 'Фоссилы и пулы',
    tabSettlersOres: 'Жилы руды и боссы',
    tabSynthDrop: 'Синтез и дроп',
    tabLabOrb: 'Lab Enchant Orb',
    tabCadiro: 'Cadiro и Fated-уники',
    tabMirageRestored: 'Восстановленный энкаунтер',
    tabValdo: "Valdo's Puzzle Box",
    tabDifficulty: 'Сложность монстров',
    openBreachGraph: 'Открыть граф Breach ↗',
    openAffliction: 'Открыть раздел Affliction ↗',
    openCraftBench: 'Открыть Верстак ↗',
    openCraftPools: 'Открыть Крафт → Пулы ↗',
    openCraftSynth: 'Открыть Крафт → Synthesis ↗',
    openLabOrb: 'Открыть раздел Лабиринта ↗',
    openCadiro: 'Открыть раздел Cadiro ↗',
    openMirage: 'Настроить в Контенте ↗',
    openGambaValdo: 'Открыть редактор пула Valdo ↗',
    openFaustus: 'Экономика → Биржа Фаустуса ↗',
    openDiffLeagues: 'Открыть Сложность → Лиги ↗',
    openDiffBosses: 'Сложность → Боссы ↗',
    openLootBosses: 'Лут → Боссы ↗',
    openLootLycia: 'Лут → Боссы (Lycia) ↗',
    openLootChests: 'Лут → Сундуки ↗',
    openAtlasTree: 'Дерево Атласа ↗',
    openCraftVaal: 'Крафт → Осквернение (Ваал) ↗',
    settlersBannerTitle: 'Биржа валют Фаустуса (Kingsmarch)',
    settlersBannerBody: 'Комиссия в золоте, белый список валют, слоты и лимиты ордеров настраиваются на вкладке экономики.',
    breachTreeTitle: 'Настройки Дерева Breach',
    breachTreeSub: 'Лимиты очков по 4 веткам, общий множитель узлов и параметры наград. Изменения мгновенно синхронизируются с «Деревья → Breach».',
    breachSettingsShow: 'Развернуть настройки',
    breachSettingsHide: 'Свернуть настройки',
    breachGraphTitle: 'Интерактивный граф Дерева Breach',
    breachGraphSub: 'Кликните по любому из 98 узлов для правки статов. Изменения мгновенно синхронизируются с «Деревья → Breach».',
    wwSpawnTitle: 'Режим появления Viridian Wildwood на картах',
    wwModeVanillaTitle: '1. Ваниль (ур. 83+)',
    wwModeVanillaDesc: 'Стандартные правила игры без гарантии и без переопределения шанса.',
    wwModeAffTitle: '2. Настраиваемый шанс (Affliction)',
    wwModeAffDesc: 'Управляется минимальным уровнем и процентом входа из модуля Affliction.',
    wwModeForceTitle: '3. 100% гарантия на картах',
    wwModeForceDesc: 'Искривлённая нора появляется на каждой обычной карте вне зависимости от шанса.',
    wwPriorityNote: 'Гарантия 100% на картах имеет приоритет: настройки шанса и мин. уровня Affliction ниже временно не влияют на обычные карты.',
    wwAffOffWarn: 'Встроенный модуль Affliction выключен — настраиваемый шанс входа начнёт действовать после его включения.',
    wwEnableAffBtn: 'Включить Affliction',
    wwAffTitle: 'Affliction: Восхождения, Чармы и TWWT',
    wwAffSub: 'Синхронное зеркало настроек «Восстановленный контент → Affliction». Появление леса настраивается на первой вкладке карточки.',
    wwAscTitle: 'Наставники и 3 восхождения Wildwood',
    wwTwwtTitle: 'That Which Was Taken',
    wwCharmsTitle: 'Чармы Wildwood',
    harvestClassicTitle: 'Классический крафт Harvest',
    harvestClassicSub: 'Синхронное зеркало настроек «Крафт и пулы → Станок и Harvest».',
    delvePoolsTitle: 'Вес модов Delve (фоссилы)',
    delvePoolsSub: 'Синхронное зеркало множителя модов Delve в разделе «Крафт и пулы → Пулы крафта».',
    delvePoolsEnable: 'Включить правки пулов крафта',
    delveWeightMult: 'Множитель веса модов Delve (×)',
    diffTitle: 'Сложность монстров этой лиги',
    diffSub: 'Отдельные множители врагов для этой механики. Синхронизировано с «Сложность → Лиги».',
    diffMasterOff: 'Общий переключатель «Сложность монстров» сейчас выключен — множители начнут действовать после его включения.',
    diffEnableBtn: 'Включить сложность монстров',
    diffResetOne: 'Сбросить множители',
    synthMirrorTitle: 'Выпадение и переброс Synthesis (1–3 имплисита)',
    synthMirrorSub: 'Синхронное зеркало настроек «Крафт и пулы → Synthesis». Индивидуальные инъекции и каталог модов открываются в полном разделе.',
    labOrbMirrorTitle: 'Сфера зачарования Лабиринта',
    labOrbMirrorSub: 'Синхронное зеркало настроек «Восстановленный контент → Сфера Labyrinth». Полный каталог зачарований доступен в основном разделе.',
    cadiroMirrorTitle: 'Cadiro Perandus и Fated-уники',
    cadiroMirrorSub: 'Синхронное зеркало основных настроек «Восстановленный контент → Cadiro». Индивидуальные тиры и таблица Fated-уников — в основном разделе.',
    cadiroFatedWarn: 'Fated-уники включены, но сам Cadiro выключен — предложения не появятся на картах, пока не включён Cadiro.',
    mirageBannerTitle: 'Восстановленный энкаунтер Миража (Faridun)',
    mirageBannerSub: 'Спавн Варашты и Портала Джинна на картах, желания, копия карты (CopyOf), The Black Barya (Saresh) и 5 монет CurrencyWish*.',
    mirageStatusOn: 'Вкл',
    mirageStatusOff: 'Выкл',
    mirageMirrorTitle: 'Восстановленный Мираж (Faridun)',
    mirageMirrorSub: 'Синхронное зеркало настроек «Контент → Мираж». Полный список желаний и пар конвертации — в основном разделе.',
    valdoMirrorTitle: "Valdo's Puzzle Box",
    valdoMirrorSub: 'Синхронное зеркало базовых параметров шкатулки «Экономика → Valdo\'s Puzzle Box». Индивидуальные веса карт и наград — в полном редакторе пула.',
    dwVeinsTitle: 'Доли жил Dead Man\'s Sulphur на дне',
    dwVeinsReset: 'Сбросить доли',
    dwVeinsColType: 'Тип жилы',
    dwVeinsColYield: 'Выход',
    dwVeinsColBase: 'База',
    dwVeinsColWeight: 'Вес',
    dwVeinsColShare: 'Доля',
    dwVeinsAvg: (avg, mult) => `Среднее: ${avg} серы/жилу (×${mult} к базе)`,
    dwVeinsZeroWarn: 'Сумма всех 4 долей равна 0 — сервер вернёт базовые доли 40 / 35 / 20 / 5.',
    dwSeabedWeightsTitle: 'Веса объектов дна погружения',
    dwSeabedReset: 'Сбросить веса дна',
    dwSeabedColObj: 'Объект дна',
    dwSeabedAnchorName: 'Sunken Loot (Затонувшая добыча)',
    dwSeabedFixed: 'Фиксировано ядром',
    dwSeabedAnchorHint: 'Базовый сундук Sunken Loot всегда имеет фиксированный вес 50 в ядре игры; доли остальных 8 объектов пересчитываются относительно общей суммы с учётом 50.',
    dwBottlesTitle: 'Исходы «Message in a Bottle» (14 видов)',
    dwBottlesReset: 'Сбросить бутылки',
    dwBottlesColOutcome: 'Исход бутылки',
    dwBottlesTotal: n => `Сумма весов: ${n}`,
    dwBottlesZeroWarn: 'Сумма всех 14 весов равна 0 — сервер восстановит базовые веса бутылок.',
  },
  en: {
    backAll: '← All leagues',
    resetLeague: 'Reset league',
    confirmResetLeague: name => `Reset settings for "${name}" back to defaults?`,
    toastLeagueReset: name => `Settings for "${name}" were reset in the draft.`,
    syncedBadge: 'Synced ↔',
    loadingDomain: 'Loading linked settings…',
    relatedLabel: 'Related sections:',
    tagMaps: 'Maps',
    tagSub: 'Submarine',
    tagWomb: 'Wombgifts',
    tagTree: 'Tree',
    tagCraft: 'Crafting',
    tagRestored: 'Restored',
    tagDiff: 'Difficulty',
    tagExchange: 'Exchange',
    tagEconomy: 'Economy',
    tagLoot: 'Loot',
    tagModules: 'Modules',
    tagWaves: 'Simulacrum',
    tagFormulas: 'Formulas',
    tagTempest: 'Tempests',
    tabMap: 'Map Encounters',
    tabGlobalModules: 'Modules',
    tabGlobalKirac: 'Map device',
    tabSettlersNative: 'Kingsmarch',
    tabWildwoodNative: 'Forest Module',
    tabShrineEvolution: 'Evolution',
    tabShrineCombinations: 'Shrine combinations',
    tabMercTrarthus: 'Duels & companion',
    tabDeliriumSimulacrum: 'Simulacrum waves',
    tabSanctumFormulas: 'Resolve & traps',
    tabCalculations: 'Calculations & rewards',
    tabTempest: 'Tempests',
    tabBreachMap: 'Encounters & Maps',
    tabWombgifts: 'Wombgifts',
    tabBreachTree: 'Breach Tree',
    tabDwSurface: 'Map Encounters',
    tabDwDive: 'Submarine, Sulphur & Lanterns',
    tabDwSeabed: 'Chests, Seabed & Bottles',
    tabWildwoodSpawn: 'Forest Spawn & Wisps',
    tabWildwoodAff: 'Affliction: Ascendancies, Charms & TWWT',
    tabHarvestGrove: 'Sacred Grove',
    tabHarvestClassic: 'Classic Harvest',
    tabDelveMine: 'Mine & Niko',
    tabDelvePools: 'Fossils & Pools',
    tabSettlersOres: 'Ore Veins & Bosses',
    tabSynthDrop: 'Synthesis & Drops',
    tabLabOrb: 'Lab Enchant Orb',
    tabCadiro: 'Cadiro & Fated',
    tabMirageRestored: 'Restored Encounter',
    tabValdo: "Valdo's Puzzle Box",
    tabDifficulty: 'Monster Difficulty',
    openBreachGraph: 'Open Breach Graph ↗',
    openAffliction: 'Open Affliction Tab ↗',
    openCraftBench: 'Open Crafting Bench ↗',
    openCraftPools: 'Open Crafting → Pools ↗',
    openCraftSynth: 'Open Crafting → Synthesis ↗',
    openLabOrb: 'Open Labyrinth Tab ↗',
    openCadiro: 'Open Cadiro Tab ↗',
    openMirage: 'Configure in Content ↗',
    openGambaValdo: 'Open Valdo Pool Editor ↗',
    openFaustus: 'Economy → Faustus Exchange ↗',
    openDiffLeagues: 'Open Difficulty → Leagues ↗',
    openDiffBosses: 'Difficulty → Bosses ↗',
    openLootBosses: 'Loot → Bosses ↗',
    openLootLycia: 'Loot → Bosses (Lycia) ↗',
    openLootChests: 'Loot → Chests ↗',
    openAtlasTree: 'Atlas Tree ↗',
    openCraftVaal: 'Crafting → Vaal Corruption ↗',
    settlersBannerTitle: 'Faustus Currency Exchange (Kingsmarch)',
    settlersBannerBody: 'Gold fees, currency allowlist, order slots, and stack limits are configured in the Economy tab.',
    breachTreeTitle: 'Breach Genesis Tree Settings',
    breachTreeSub: 'Branch point caps across all 4 branches, global node multiplier, and reward tuning. Changes sync live with Trees → Breach.',
    breachSettingsShow: 'Expand settings',
    breachSettingsHide: 'Collapse settings',
    breachGraphTitle: 'Interactive Breach Genesis Tree Graph',
    breachGraphSub: 'Click any of the 98 nodes to edit stats directly. Changes sync live with Trees → Breach.',
    wwSpawnTitle: 'Viridian Wildwood Map Spawn Mode',
    wwModeVanillaTitle: '1. Vanilla (lvl 83+)',
    wwModeVanillaDesc: 'Default game rules without guarantee or custom roll override.',
    wwModeAffTitle: '2. Custom Chance (Affliction)',
    wwModeAffDesc: 'Controlled by minimum area level and entrance chance from Affliction.',
    wwModeForceTitle: '3. 100% Map Guarantee',
    wwModeForceDesc: 'Twisted Burrow spawns on every regular map regardless of roll chance.',
    wwPriorityNote: '100% map guarantee takes priority: Affliction chance and min area level settings below are temporarily bypassed on regular maps.',
    wwAffOffWarn: 'Built-in Affliction module is disabled — custom entrance chance takes effect once enabled.',
    wwEnableAffBtn: 'Enable Affliction',
    wwAffTitle: 'Affliction: Ascendancies, Charms & TWWT',
    wwAffSub: 'Live mirror of Restored Content → Affliction. Forest spawn mode is controlled on the first tab of this card.',
    wwAscTitle: 'Wildwood Mentors & 3 Ascendancies',
    wwTwwtTitle: 'That Which Was Taken',
    wwCharmsTitle: 'Wildwood Charms',
    harvestClassicTitle: 'Classic Harvest Crafting',
    harvestClassicSub: 'Live mirror of Crafting & Pools → Bench & Harvest.',
    delvePoolsTitle: 'Delve Mod Pool Weight (Fossils)',
    delvePoolsSub: 'Live mirror of the Delve weight multiplier under Crafting & Pools → Crafting Pools.',
    delvePoolsEnable: 'Enable crafting pool overrides',
    delveWeightMult: 'Delve mod weight multiplier (×)',
    diffTitle: 'League Monster Difficulty',
    diffSub: 'Dedicated enemy scaling for this mechanic. Synced live with Difficulty → Leagues.',
    diffMasterOff: 'Master "Monster Difficulty" switch is currently off — multipliers apply once enabled.',
    diffEnableBtn: 'Enable Monster Difficulty',
    diffResetOne: 'Reset multipliers',
    synthMirrorTitle: 'Synthesis Drops & Rerolls (1–3 Implicits)',
    synthMirrorSub: 'Live mirror of Crafting & Pools → Synthesis. Custom mod injections and the native catalog live in the full section.',
    labOrbMirrorTitle: 'Labyrinth Enchant Orb',
    labOrbMirrorSub: 'Live mirror of Restored Content → Labyrinth Enchant Orb. Full enchantment browser is available in the main section.',
    cadiroMirrorTitle: 'Cadiro Perandus & Fated Uniques',
    cadiroMirrorSub: 'Live mirror of key Restored Content → Cadiro settings. Individual tier weights and Fated table live in the main section.',
    cadiroFatedWarn: 'Fated Uniques are enabled while Cadiro is off — offers will not appear in maps until Cadiro is enabled.',
    mirageBannerTitle: 'Restored Mirage (Faridun) Encounter',
    mirageBannerSub: 'Varashta & Djinn Portal spawns in maps, Wishes, recreated map copy (CopyOf), The Black Barya (Saresh), and 5 CurrencyWish* coins.',
    mirageStatusOn: 'On',
    mirageStatusOff: 'Off',
    mirageMirrorTitle: 'Restored Mirage (Faridun)',
    mirageMirrorSub: 'Live mirror of Content → Mirage settings. Full wish catalog and unique conversion pairs live in the main section.',
    valdoMirrorTitle: "Valdo's Puzzle Box",
    valdoMirrorSub: "Live mirror of core Economy → Valdo's Puzzle Box settings. Individual map mod and reward weights live in the full pool editor.",
    dwVeinsTitle: 'Dead Man\'s Sulphur Seabed Vein Shares',
    dwVeinsReset: 'Reset shares',
    dwVeinsColType: 'Vein Tier',
    dwVeinsColYield: 'Yield',
    dwVeinsColBase: 'Base',
    dwVeinsColWeight: 'Weight',
    dwVeinsColShare: 'Share',
    dwVeinsAvg: (avg, mult) => `Avg: ${avg} Sulphur/vein (×${mult} vs base)`,
    dwVeinsZeroWarn: 'All 4 vein shares sum to 0 — the server restores default shares 40 / 35 / 20 / 5.',
    dwSeabedWeightsTitle: 'Seabed Object Spawn Weights',
    dwSeabedReset: 'Reset seabed weights',
    dwSeabedColObj: 'Seabed Object',
    dwSeabedAnchorName: 'Sunken Loot',
    dwSeabedFixed: 'Fixed by core',
    dwSeabedAnchorHint: 'Base Sunken Loot chests always have a fixed weight of 50 in the game core; shares of the other 8 objects are calculated including that 50.',
    dwBottlesTitle: 'Message in a Bottle Outcomes (14 types)',
    dwBottlesReset: 'Reset bottles',
    dwBottlesColOutcome: 'Bottle Outcome',
    dwBottlesTotal: n => `Total weight: ${n}`,
    dwBottlesZeroWarn: 'All 14 weights sum to 0 — the server restores default bottle weights.',
  }
};

// Declarative Hub registry — future v1.4 tickets (V14-13 Settlers, V14-15 Simulacrum, V14-17 Sanctum,
// V14-18 League Calculations, V14-19 Tempest, V14-39 Mercenaries, V14-40 Shrines) extend innerTabs here.
const LEAGUE_HUB_REGISTRY = {
  global_maps: {
    diffKey: null,
    badges: [['tagMaps', ''], ['tagModules', 'accent']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'modules', labelKey: 'tabGlobalModules', kind: 'v14_modules', domain: 'v14.modules', moduleId: 'Game' },
      { id: 'kirac', labelKey: 'tabGlobalKirac', kind: 'v14_kirac', domain: 'v14.kirac' }
    ],
    related: []
  },
  atlas_endgame: {
    diffKey: null,
    badges: [['tagMaps', ''], ['tagTree', 'info'], ['tagLoot', '']],
    related: [
      { labelKey: 'openAtlasTree', jump: () => switchTab('trees', undefined, { tree: 'atlas' }) },
      { labelKey: 'openLootBosses', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('bosses'); } }
    ]
  },
  strongbox: {
    diffKey: 'strongbox',
    badges: [['tagMaps', ''], ['tagDiff', 'info']],
    related: [{ labelKey: 'openLootChests', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('monsters'); } }]
  },
  shrine: {
    diffKey: null,
    badges: [['tagMaps', ''], ['tagModules', 'accent']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'evolution', labelKey: 'tabShrineEvolution', kind: 'v14_shrine_evolution', domain: 'v14.modules', moduleId: 'Shrines' },
      { id: 'combinations', labelKey: 'tabShrineCombinations', kind: 'v14_shrines', domain: 'v14.shrines' }
    ],
    related: []
  },
  anarchy: { diffKey: 'rogue_exile', badges: [['tagMaps', ''], ['tagDiff', 'info']], related: [] },
  torment: {
    diffKey: 'torment',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'torment' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  vaal_side: {
    diffKey: 'vaal_side',
    badges: [['tagMaps', ''], ['tagCraft', ''], ['tagDiff', 'info']],
    related: [
      { labelKey: 'openCraftVaal', jump: () => { switchTab('crafting'); if (typeof switchCraftingSub === 'function') switchCraftingSub('vaal'); } },
      { labelKey: 'openLootChests', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('monsters'); } }
    ]
  },
  allflame_embers: { diffKey: null, badges: [['tagMaps', '']], related: [] },
  deepwater: {
    diffKey: 'deepwater',
    badges: [['tagMaps', ''], ['tagSub', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'surface', labelKey: 'tabDwSurface', kind: 'dw_surface' },
      { id: 'dive', labelKey: 'tabDwDive', kind: 'dw_dive' },
      { id: 'seabed', labelKey: 'tabDwSeabed', kind: 'dw_seabed' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  faridun: {
    diffKey: null,
    badges: [['tagMaps', ''], ['tagRestored', 'ok']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'faridun_map', domain: 'mirage' },
      { id: 'mirage', labelKey: 'tabMirageRestored', kind: 'mirror_mirage', domain: 'mirage' }
    ],
    related: [{ labelKey: 'openMirage', jump: () => switchTab('idols', 'mirage') }]
  },
  mercenary: {
    diffKey: 'mercenary',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'trarthus', labelKey: 'tabMercTrarthus', kind: 'v14_mercenaries', domain: 'v14.mercenaries' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  wildwood: {
    diffKey: 'wildwood',
    badges: [['tagMaps', ''], ['tagModules', 'accent'], ['tagRestored', 'ok'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabWildwoodSpawn', kind: 'wildwood_spawn', domain: 'affliction' },
      { id: 'native', labelKey: 'tabWildwoodNative', kind: 'v14_wildwood_native', domain: 'v14.modules', moduleId: 'Wildwood' },
      { id: 'affliction', labelKey: 'tabWildwoodAff', kind: 'mirror_affliction', domain: 'affliction' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  harvest: {
    diffKey: 'harvest',
    badges: [['tagMaps', ''], ['tagCraft', 'accent'], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabHarvestGrove', kind: 'map' },
      { id: 'classic_harvest', labelKey: 'tabHarvestClassic', kind: 'mirror_harvest', domain: 'crafting', craftKey: 'harvest' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'harvest' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  breach: {
    diffKey: 'breach',
    badges: [['tagMaps', ''], ['tagWomb', 'accent'], ['tagTree', 'ok'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabBreachMap', kind: 'breach_map' },
      { id: 'wombgifts', labelKey: 'tabWombgifts', kind: 'breach_wombgifts' },
      { id: 'breach_tree', labelKey: 'tabBreachTree', kind: 'mirror_breach_tree', domain: 'trees.breach' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  expedition: {
    diffKey: 'expedition',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'expedition' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: [{ labelKey: 'openLootChests', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('monsters'); } }]
  },
  legion: {
    diffKey: 'legion',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'legion' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: [{ labelKey: 'openLootChests', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('monsters'); } }]
  },
  blight: {
    diffKey: 'blight',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'blight' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: [{ labelKey: 'openLootChests', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('monsters'); } }]
  },
  abyss: {
    diffKey: 'abyss',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'abyss' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  delirium: {
    diffKey: 'delirium',
    badges: [['tagMaps', ''], ['tagWaves', 'accent'], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'simulacrum', labelKey: 'tabDeliriumSimulacrum', kind: 'v14_waves', domain: 'v14.waves' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'delirium' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  ritual: {
    diffKey: null,
    badges: [['tagMaps', ''], ['tagFormulas', 'accent']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'ritual' }
    ],
    related: []
  },
  essence: {
    diffKey: 'essence',
    badges: [['tagMaps', ''], ['tagCraft', ''], ['tagDiff', 'info']],
    related: [{ labelKey: 'openCraftPools', jump: () => { switchTab('crafting'); if (typeof switchCraftingSub === 'function') switchCraftingSub('pools'); } }]
  },
  beyond: {
    diffKey: 'beyond',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'beyond' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  betrayal: {
    diffKey: 'betrayal',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'betrayal' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: [{ labelKey: 'openLootBosses', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('bosses'); } }]
  },
  incursion: {
    diffKey: 'incursion',
    badges: [['tagMaps', ''], ['tagCraft', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'incursion' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: [{ labelKey: 'openCraftVaal', jump: () => { switchTab('crafting'); if (typeof switchCraftingSub === 'function') switchCraftingSub('vaal'); } }]
  },
  bestiary: { diffKey: 'bestiary', badges: [['tagMaps', ''], ['tagDiff', 'info']], related: [] },
  ultimatum: {
    diffKey: 'ultimatum',
    badges: [['tagMaps', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'ultimatum' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  harbinger: { diffKey: 'harbinger', badges: [['tagMaps', ''], ['tagDiff', 'info']], related: [] },
  heist: {
    diffKey: 'heist',
    badges: [['tagMaps', ''], ['tagLoot', ''], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'heist' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: [{ labelKey: 'openLootChests', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('monsters'); } }]
  },
  delve: {
    diffKey: 'delve',
    badges: [['tagMaps', ''], ['tagCraft', 'accent'], ['tagFormulas', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabDelveMine', kind: 'map' },
      { id: 'delve_pools', labelKey: 'tabDelvePools', kind: 'mirror_delve_pools', domain: 'crafting', craftKey: 'delve' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'delve' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  settlers: {
    diffKey: 'settlers',
    badges: [['tagMaps', ''], ['tagModules', 'accent'], ['tagFormulas', 'accent'], ['tagExchange', 'ok'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'map', labelKey: 'tabSettlersOres', kind: 'settlers_map' },
      { id: 'native', labelKey: 'tabSettlersNative', kind: 'v14_settlers_native', domain: 'v14.modules', moduleId: 'Settlers' },
      { id: 'calculations', labelKey: 'tabCalculations', kind: 'v14_encounters', domain: 'v14.encounters', encounterLeague: 'settlers' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: []
  },
  synthesis: {
    virtual: true,
    subtab: 'endgame',
    nameRu: 'Синтез (Synthesis)',
    nameEn: 'Synthesis',
    descRu: 'Выпадение предметов Synthesis с 1–3 собственными свойствами, команда /synth_reroll и сложность монстров.',
    descEn: 'Synthesised item drops with 1–3 implicits, /synth_reroll command, and monster difficulty scaling.',
    diffKey: 'synthesis',
    badges: [['tagCraft', 'accent'], ['tagDiff', 'info']],
    innerTabs: [
      { id: 'synthesis', labelKey: 'tabSynthDrop', kind: 'mirror_synthesis', domain: 'crafting', craftKey: 'synthesis' },
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }
    ],
    related: [
      { labelKey: 'openLootBosses', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('bosses'); } }
    ]
  },
  labyrinth: {
    virtual: true,
    subtab: 'endgame',
    nameRu: 'Лабиринт (Labyrinth)',
    nameEn: 'Labyrinth',
    descRu: 'Сфера зачарования Лабиринта для шлема, перчаток, ботинок и пояса, дроп с Изаро и сундуков.',
    descEn: 'Labyrinth Enchant Orb for helmets, gloves, boots and belts, plus Izaro and Lab chest drops.',
    diffKey: null,
    badges: [['tagRestored', 'ok'], ['tagLoot', '']],
    innerTabs: [
      { id: 'lab_orb', labelKey: 'tabLabOrb', kind: 'mirror_lab_orb', domain: 'lab_orb' }
    ],
    related: [
      { labelKey: 'openDiffBosses', jump: () => { switchTab('difficulty'); if (typeof switchDifficultySubtab === 'function') switchDifficultySubtab('bosses'); } },
      { labelKey: 'openLootBosses', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('bosses'); } },
      { labelKey: 'openLootChests', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('monsters'); } }
    ]
  },
  cadiro: {
    virtual: true,
    subtab: 'leagues',
    nameRu: 'Перандус (Кадиро)',
    nameEn: 'Perandus (Cadiro)',
    descRu: 'Торговец Cadiro Perandus на картах за обычное золото 3.29, сундуки Перандуса и отключённые Fated-уники.',
    descEn: 'Cadiro Perandus map merchant for regular 3.29 Gold, Perandus chests, and retired Fated Uniques.',
    diffKey: null,
    badges: [['tagRestored', 'ok']],
    innerTabs: [
      { id: 'cadiro', labelKey: 'tabCadiro', kind: 'mirror_cadiro', domain: 'cadiro' }
    ],
    related: []
  },
  valdo: {
    virtual: true,
    subtab: 'endgame',
    nameRu: 'Карты Вальдо',
    nameEn: "Valdo's Maps",
    descRu: "Шкатулка Valdo's Puzzle Box: количество модов, шанс Void-карты, фойл-отделка и буст редких наград.",
    descEn: "Valdo's Puzzle Box: map mod counts, Void map chance, foil finish, and rare reward boost.",
    diffKey: null,
    badges: [['tagEconomy', 'ok']],
    innerTabs: [
      { id: 'valdo', labelKey: 'tabValdo', kind: 'mirror_valdo', domain: 'gamba.valdo' }
    ],
    related: []
  },
  sanctum: {
    virtual: true,
    subtab: 'endgame',
    nameRu: 'Запретное святилище (Sanctum)',
    nameEn: 'Forbidden Sanctum',
    descRu: 'Сложность монстров, решимость, ловушки, торговец Запретного Святилища и настройки дропа босса Lycia.',
    descEn: 'Forbidden Sanctum monster difficulty, resolve, traps, merchant tuning and Lycia boss drop table.',
    diffKey: 'sanctum',
    badges: [['tagDiff', 'info'], ['tagFormulas', 'accent'], ['tagLoot', '']],
    innerTabs: [
      { id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' },
      { id: 'formulas', labelKey: 'tabSanctumFormulas', kind: 'v14_sanctum', domain: 'v14.sanctum' }
    ],
    related: [
      { labelKey: 'openLootLycia', jump: () => { switchTab('loot', 'loot'); if (typeof switchLootSub === 'function') switchLootSub('bosses'); } }
    ]
  },
  tempest: {
    virtual: true,
    subtab: 'maps_core',
    nameRu: 'Бури',
    nameEn: 'Tempests',
    descRu: 'Сияющая буря и относительные веса храмовых бурь для новых карт.',
    descEn: 'Radiant storm and relative temple storm weights for newly opened maps.',
    diffKey: null,
    badges: [['tagMaps', ''], ['tagTempest', 'accent']],
    innerTabs: [
      { id: 'tempest', labelKey: 'tabTempest', kind: 'v14_tempest', domain: 'v14.tempest' }
    ],
    related: []
  }
};

const VIRTUAL_HUB_GROUPS = Object.entries(LEAGUE_HUB_REGISTRY)
  .filter(([, reg]) => reg.virtual)
  .map(([id, reg]) => ({
    id,
    subtab: reg.subtab,
    nameRu: reg.nameRu,
    nameEn: reg.nameEn,
    descRu: reg.descRu,
    descEn: reg.descEn,
    virtual: true
  }));

const leaguesHubMirrors = (() => {
  const HT = () => LEAGUES_HUB_I18N[lang] || LEAGUES_HUB_I18N.ru;
  const ORIGIN = 'leagues-hub';

  const ENCOUNTER_LEAGUE_SET = new Set([
    'heist', 'ritual', 'expedition', 'blight', 'harvest',
    'delve', 'abyss', 'delirium', 'ultimatum', 'betrayal',
    'beyond', 'torment', 'incursion', 'legion', 'settlers'
  ]);

  function getVirtualGroups() {
    return VIRTUAL_HUB_GROUPS;
  }

  function getCardSpec(groupId) {
    const reg = LEAGUE_HUB_REGISTRY[groupId] || { diffKey: null, badges: [['tagMaps', '']], related: [] };
    const tabs = reg.innerTabs || [
      { id: 'map', labelKey: 'tabMap', kind: 'map' },
      ...(reg.diffKey ? [{ id: 'difficulty', labelKey: 'tabDifficulty', kind: 'mirror_difficulty', domain: 'difficulty' }] : [])
    ];
    return { ...reg, innerTabs: tabs };
  }

  function getCardDomains(groupId) {
    const spec = getCardSpec(groupId);
    const out = new Set(spec.virtual ? [] : ['leagues']);
    for (const tab of spec.innerTabs) {
      if (tab.domain) out.add(tab.domain);
    }
    if (spec.diffKey) out.add('difficulty');
    return [...out];
  }

  function countCardActiveEdits(groupId) {
    if (typeof bsSync === 'undefined') return 0;
    const spec = getCardSpec(groupId);
    let total = spec.virtual ? 0 : bsSync.countActive('leagues', groupId);
    if (groupId === 'breach') total += bsSync.countActive('trees.breach');
    if (groupId === 'wildwood') total += bsSync.countActive('affliction');
    if (groupId === 'harvest') total += bsSync.countActive('crafting', 'harvest');
    if (groupId === 'delve') total += bsSync.countActive('crafting', 'delve');
    if (groupId === 'synthesis') total += bsSync.countActive('crafting', 'synthesis');
    if (groupId === 'labyrinth') total += bsSync.countActive('lab_orb');
    if (groupId === 'cadiro') total += bsSync.countActive('cadiro');
    if (groupId === 'faridun') total += bsSync.countActive('mirage');
    if (groupId === 'valdo') total += bsSync.countActive('gamba.valdo');
    if (groupId === 'global_maps') {
      total += bsSync.countActive('v14.modules', 'Game');
      total += bsSync.countActive('v14.kirac');
    }
    if (groupId === 'settlers') total += bsSync.countActive('v14.modules', 'Settlers');
    if (groupId === 'wildwood') total += bsSync.countActive('v14.modules', 'Wildwood');
    if (groupId === 'shrine') {
      total += bsSync.countActive('v14.modules', 'Shrines');
      total += bsSync.countActive('v14.shrines');
    }
    if (groupId === 'delirium') total += bsSync.countActive('v14.waves');
    if (groupId === 'sanctum') total += bsSync.countActive('v14.sanctum');
    if (groupId === 'tempest') total += bsSync.countActive('v14.tempest');
    if (groupId === 'mercenary') total += bsSync.countActive('v14.mercenaries');
    if (ENCOUNTER_LEAGUE_SET.has(groupId)) total += bsSync.countActive('v14.encounters', groupId);
    if (spec.diffKey) total += bsSync.countActive('difficulty', spec.diffKey);
    return total;
  }

  function hasCardDraft(groupId) {
    if (typeof bsSync === 'undefined') return false;
    const spec = getCardSpec(groupId);
    if (!spec.virtual) {
      const lgAd = bsSync.get('leagues');
      if (lgAd && lgAd.isLoaded?.()) {
        const saved = lgAd.getSaved?.();
        const draft = lgAd.getDraft?.();
        if (saved && draft && typeof leaguesData !== 'undefined' && leaguesData?.params) {
          for (const p of leaguesData.params) {
            if (p.groupId !== groupId) continue;
            const sv = saved.values?.[p.key] ?? p.defaultValue;
            const dv = draft.values?.[p.key] ?? p.defaultValue;
            if (Math.abs(Number(sv) - Number(dv)) > 1e-6) return true;
          }
          if (groupId === 'breach' && bsSync.countDiffs(saved.wombgifts, draft.wombgifts) > 0) return true;
        }
      }
    }
    if (groupId === 'breach' && bsSync.isDirty('trees.breach')) return true;
    if (groupId === 'wildwood' && bsSync.isDirty('affliction')) return true;
    if (groupId === 'harvest') {
      const cAd = bsSync.get('crafting');
      if (cAd?.isLoaded?.() && bsSync.countDiffs(cAd.getSaved()?.classicHarvest, cAd.getDraft()?.classicHarvest) > 0) return true;
    }
    if (groupId === 'delve') {
      const cAd = bsSync.get('crafting');
      if (cAd?.isLoaded?.()) {
        const sp = cAd.getSaved()?.pools;
        const dp = cAd.getDraft()?.pools;
        if (sp && dp && (sp.enabled !== dp.enabled || Math.abs((sp.delveWeightMultiplier ?? 1) - (dp.delveWeightMultiplier ?? 1)) > 1e-6)) return true;
      }
    }
    if (groupId === 'synthesis') {
      const cAd = bsSync.get('crafting');
      if (cAd?.isLoaded?.() && bsSync.countDiffs(cAd.getSaved()?.synthesis, cAd.getDraft()?.synthesis) > 0) return true;
    }
    if (groupId === 'labyrinth' && bsSync.isDirty('lab_orb')) return true;
    if (groupId === 'cadiro' && bsSync.isDirty('cadiro')) return true;
    if (groupId === 'faridun' && bsSync.isDirty('mirage')) return true;
    if (groupId === 'valdo' && bsSync.isDirty('gamba.valdo')) return true;
    const modByGroup = { global_maps: 'Game', settlers: 'Settlers', wildwood: 'Wildwood', shrine: 'Shrines' };
    if (modByGroup[groupId] && bsSync.get('v14.modules')?.isModuleDirty?.(modByGroup[groupId])) return true;
    if (groupId === 'delirium' && bsSync.isDirty('v14.waves')) return true;
    if (groupId === 'sanctum' && bsSync.isDirty('v14.sanctum')) return true;
    if (groupId === 'global_maps' && bsSync.isDirty('v14.kirac')) return true;
    if (groupId === 'shrine' && bsSync.isDirty('v14.shrines')) return true;
    if (groupId === 'tempest' && bsSync.isDirty('v14.tempest')) return true;
    if (groupId === 'mercenary' && bsSync.isDirty('v14.mercenaries')) return true;
    if (ENCOUNTER_LEAGUE_SET.has(groupId) && bsSync.get('v14.encounters')?.isLeagueDirty?.(groupId)) return true;
    if (spec.diffKey) {
      const dAd = bsSync.get('difficulty');
      if (dAd?.isLoaded?.()) {
        const sd = dAd.getSaved()?.leagueMechanics?.[spec.diffKey] || null;
        const dd = dAd.getDraft()?.leagueMechanics?.[spec.diffKey] || null;
        if (bsSync.countDiffs(sd, dd) > 0) return true;
      }
    }
    return false;
  }

  function countInnerTabActive(groupId, tab) {
    if (typeof bsSync === 'undefined') return 0;
    const spec = getCardSpec(groupId);
    if (tab.kind === 'mirror_breach_tree') return bsSync.countActive('trees.breach');
    if (tab.kind === 'mirror_affliction') return bsSync.countActive('affliction');
    if (tab.kind === 'mirror_harvest') return bsSync.countActive('crafting', 'harvest');
    if (tab.kind === 'mirror_delve_pools') return bsSync.countActive('crafting', 'delve');
    if (tab.kind === 'mirror_synthesis') return bsSync.countActive('crafting', 'synthesis');
    if (tab.kind === 'mirror_lab_orb') return bsSync.countActive('lab_orb');
    if (tab.kind === 'mirror_cadiro') return bsSync.countActive('cadiro');
    if (tab.kind === 'mirror_mirage') return bsSync.countActive('mirage');
    if (tab.kind === 'mirror_valdo') return bsSync.countActive('gamba.valdo');
    if (tab.kind === 'v14_modules') return bsSync.countActive('v14.modules', 'Game');
    if (tab.kind === 'v14_settlers_native') return bsSync.countActive('v14.modules', 'Settlers');
    if (tab.kind === 'v14_wildwood_native') return bsSync.countActive('v14.modules', 'Wildwood');
    if (tab.kind === 'v14_shrine_evolution') return bsSync.countActive('v14.modules', 'Shrines');
    if (tab.kind === 'v14_kirac') return bsSync.countActive('v14.kirac');
    if (tab.kind === 'v14_shrines') return bsSync.countActive('v14.shrines');
    if (tab.kind === 'v14_mercenaries') return bsSync.countActive('v14.mercenaries');
    if (tab.kind === 'v14_waves') return bsSync.countActive('v14.waves');
    if (tab.kind === 'v14_sanctum') return bsSync.countActive('v14.sanctum');
    if (tab.kind === 'v14_tempest') return bsSync.countActive('v14.tempest');
    if (tab.kind === 'v14_encounters') return bsSync.countActive('v14.encounters', tab.encounterLeague || groupId);
    if (tab.kind === 'mirror_difficulty') return spec.diffKey ? bsSync.countActive('difficulty', spec.diffKey) : 0;
    return 0;
  }

  function searchMirrorEntries(groupId, q) {
    const hits = [];
    const ht = HT();
    const spec = getCardSpec(groupId);
    const pushIf = (hay, label, innerTab, focusSelector) => {
      if (hay.toLowerCase().includes(q)) hits.push({ label, innerTab, focusSelector });
    };
    if (groupId === 'global_maps') {
      pushIf('модуль настройки перезагрузка modules overrides reload ии бюджет ai timing budgeted', ht.tabGlobalModules, 'modules', '#v1412Title');
      pushIf('кирак крафты устройство усиления kirac device crafts защита регенерация натиск onslaught recharge', ht.tabGlobalKirac, 'kirac', '#v1438Title');
    }
    if (groupId === 'shrine') {
      pushIf('эволюция святилище снижение шанса shrine evolution decline', ht.tabShrineEvolution, 'evolution', '#v1413Third');
      pushIf('святилище благословение шрайн shrine buff custom combinations сочетания', ht.tabShrineCombinations, 'combinations', '#v1440Title');
    }
    if (groupId === 'mercenary') {
      pushIf('наёмник ставка дуэль экипировка trarthus mercenary wager hire companion', ht.tabMercTrarthus, 'trarthus', '#v1439Title');
    }
    if (groupId === 'faridun') {
      pushIf('мираж варашта желания black barya saresh монеты currencywish mirage varashta djinn portal', ht.tabMirageRestored, 'mirage', '[data-sync-domain="mirage"]');
    }
    if (groupId === 'breach') {
      pushIf('breach tree genesis branch points cap power foulborn дерево брич ветки очки награды', ht.tabBreachTree, 'breach_tree', '.lg-breach-tree-mirror');
    }
    if (groupId === 'wildwood') {
      pushIf('дикий лес огоньки свет топливо шанс уровень wildwood wisps fuel spawn area level native', ht.tabWildwoodNative, 'native', '#v1413Second');
      pushIf('affliction primalist warden warlock charm twwt that which was taken forest chance уровень чармы восхождения прималист хранитель чернокнижник', ht.tabWildwoodAff, 'affliction', '.lg-aff-mirror');
    }
    if (groupId === 'harvest') {
      pushIf('classic harvest augment remove keep prefixes suffixes lifeforce cost классический крафт жатва аугмент суффиксы префиксы', ht.tabHarvestClassic, 'classic_harvest', '.lg-harvest-mirror');
    }
    if (groupId === 'delve') {
      pushIf('fossil delve pool weight multiplier фоссилы ископаемые пулы вес модов', ht.tabDelvePools, 'delve_pools', '.lg-delve-pools-mirror');
    }
    if (groupId === 'settlers') {
      pushIf('поселенцы кингсмарш руда зарплата золото плавка ферма порт карты отдых settlers kingsmarch ore wage gold smelting farming shipping mapping offline native', ht.tabSettlersNative, 'native', '#v1413Title');
      pushIf('faustus currency exchange gold биржа фаустус обмен валюты', ht.openFaustus, 'map', '.lg-settlers-exchange');
    }
    if (groupId === 'synthesis') {
      pushIf('synthesis implicit synth_reroll cortex unique drop синтез имплисит кортекс переброс', ht.tabSynthDrop, 'synthesis', '.lg-synth-mirror');
    }
    if (groupId === 'labyrinth') {
      pushIf('labyrinth lab enchant orb helmet gloves boots belt izaro eternal merciless лабиринт сфера зачарования изаро энчант', ht.tabLabOrb, 'lab_orb', '.lg-laborb-mirror');
    }
    if (groupId === 'cadiro') {
      pushIf('cadiro perandus fated unique gold chest guard кадиро перандус золото сундуки уники судьбы торговец', ht.tabCadiro, 'cadiro', '.lg-cadiro-mirror');
    }
    if (groupId === 'valdo') {
      pushIf('valdo puzzle box void map foil mods reward вальдо шкатулка фойл войд карта моды', ht.tabValdo, 'valdo', '.lg-valdo-mirror');
    }
    if (groupId === 'delirium') {
      pushIf('симулякр омни коссис волны бонус награды simulacrum kosis omniphobia waves bonus reward', ht.tabDeliriumSimulacrum, 'simulacrum', '#v1415Title');
    }
    if (groupId === 'sanctum') {
      pushIf('решимость вдохновение ловушки ауреусы торговец эгида resolve inspiration trap merchant aureus aegis sanctum', ht.tabSanctumFormulas, 'formulas', '#v1417Title');
      pushIf('sanctum forbidden lycia resolve санктум святилище запретное лиция', ht.tabDifficulty, 'difficulty', '.lg-diff-mirror');
    }
    if (groupId === 'tempest') {
      pushIf('бури храм сияние сияющая буря гиганты миниатюры tempest storm radiant temple weight', ht.tabTempest, 'tempest', '#v1419Title');
    }
    if (ENCOUNTER_LEAGUE_SET.has(groupId)) {
      const calcTerms = {
        heist: 'кража витрина тревога отсчёт раскрытие heist curio alert lockdown reveal',
        ritual: 'ритуал дань повтор отсрочка скидка алтарь ritual tribute reroll defer discount altar',
        expedition: 'экспедиция взрыв запал дальность expedition blast fuse range',
        blight: 'скверна башня цена урон аура blight tower cost damage aura',
        harvest: 'жатва жизненная сила цветение семена роща harvest lifeforce blossom seed grove',
        delve: 'спуск глубина наклон тьма факел динамит delve depth slope darkness flare dynamite',
        abyss: 'бездна разлом шанс abyss crack count chance',
        delirium: 'делирий осколки туман глубина delirium splinter fog depth',
        ultimatum: 'ультиматум алтарь захват выживание ultimatum altar capture survival',
        betrayal: 'предательство ранг betrayal rank',
        beyond: 'потусторонние портал босс слияние beyond portal boss merge',
        torment: 'мучения духи ослабление касание torment spirit taper touch',
        incursion: 'вмешательство убийство таймер incursion kill timer',
        legion: 'легион домен таймер 30 legion domain timer',
        settlers: 'поселенцы квота порт пыль settlers quota port dust'
      };
      pushIf((calcTerms[groupId] || '') + ' расчёты формулы calculations rewards', ht.tabCalculations, 'calculations', '#v1418Title');
    }
    if (spec.diffKey) {
      pushIf('monster difficulty hp damage speed crit res сложность монстров здоровье урон скорость резисты', ht.tabDifficulty, 'difficulty', '.lg-diff-mirror');
    }
    return hits;
  }

  function renderRelatedBar(groupId) {
    const spec = getCardSpec(groupId);
    if (!spec.related || !spec.related.length) return '';
    const ht = HT();
    return `<div class="lg-related-bar">
      <span class="lg-related-lbl">${esc(ht.relatedLabel)}</span>
      ${spec.related.map((r, i) => `<button type="button" class="lg-related-chip" data-lg-rel="${esc(groupId)}:${i}">${esc(ht[r.labelKey] || r.labelKey)}</button>`).join('')}
    </div>`;
  }

  function wireRelatedBar(root, groupId) {
    const spec = getCardSpec(groupId);
    if (!root || !spec.related?.length) return;
    root.querySelectorAll('[data-lg-rel]').forEach(btn => {
      const idx = Number(btn.dataset.lgRel.split(':')[1]);
      const item = spec.related[idx];
      if (item && typeof item.jump === 'function') btn.onclick = () => item.jump();
    });
  }

  async function ensureAndRender(host, domain, renderFn, tokenCheck) {
    if (!host || typeof bsSync === 'undefined') return;
    const adapter = bsSync.get(domain);
    if (!adapter) return;
    if (!adapter.isLoaded?.()) {
      host.innerHTML = `<div class="card lg-mirror-loading">${esc(HT().loadingDomain)}</div>`;
      const ok = await bsSync.ensureLoaded(domain);
      if (!ok || !host.isConnected || (tokenCheck && !tokenCheck())) return;
    }
    renderFn();
  }

  // ---- 1. Breach Tree Mirror (.lg-breach-tree-mirror, zero native settings form pollution) ----
  const BREACH_REWARD_KEYS = ['rareMinAffixes', 'rareMaxAffixTier', 'extraDivineRerolls', 'rareToUniqueUpgradeChancePct', 'foulbornChanceOverridePct'];
  let embeddedBreachAbort = null;
  let embeddedBreachCtrl = null;
  let embeddedBreachSlot = null;
  let breachMirrorSettingsCollapsed = false;

  function unmountEmbeddedBreachTree() {
    if (embeddedBreachAbort) {
      try { embeddedBreachAbort.abort(); } catch {}
      embeddedBreachAbort = null;
    }
    embeddedBreachCtrl = null;
    if (embeddedBreachSlot) {
      embeddedBreachSlot.replaceChildren();
      embeddedBreachSlot = null;
    }
  }

  function mountEmbeddedBreachIntoSlot(slot) {
    unmountEmbeddedBreachTree();
    if (!slot || typeof window === 'undefined' || typeof window.mountEmbeddedBreachTree !== 'function') return null;
    embeddedBreachSlot = slot;
    embeddedBreachAbort = new AbortController();
    embeddedBreachCtrl = window.mountEmbeddedBreachTree(slot, embeddedBreachAbort.signal);
    return embeddedBreachCtrl;
  }

  function ensureEmbeddedBreachTreeMounted(root) {
    const slot = root?.querySelector('.lg-breach-graph-host');
    if (!slot) return false;
    if (slot.querySelector('.tree-map canvas') && embeddedBreachAbort && !embeddedBreachAbort.signal.aborted) return true;
    return !!mountEmbeddedBreachIntoSlot(slot);
  }

  function formatBreachSummary(draft, branches, tt) {
    const caps = branches.map(b => draft.branchPointCaps?.[b.index] ?? b.vanillaCap).join('/');
    const pwr = Number(draft.globalNodePowerMultiplier ?? 1);
    const parts = [`${tt.points}: ${caps}`, `×${pwr}`];
    if (draft.rewardTuning?.enabled) parts.push(`${tt.rewards}: ${tt.enabled || 'ON'}`);
    return parts.join(' · ');
  }

  function syncBreachTreeMirrorInPlace(root, kind = 'sync') {
    const card = root?.querySelector('.lg-breach-tree-mirror');
    const adapter = typeof bsSync !== 'undefined' ? bsSync.get('trees.breach') : null;
    const draft = adapter?.getDraft?.();
    if (card && draft) {
      const branches = adapter.getBranches?.() || [0, 1, 2, 3].map(index => ({ index, vanillaCap: 16, nodeCount: 39 }));
      const rewards = draft.rewardTuning || {};
      const tt = (typeof TREE_I18N !== 'undefined' && TREE_I18N[lang]) || { points: 'Points', rewards: 'Rewards', enabled: 'ON' };
      const sumEl = card.querySelector('[data-lg-breach-summary]');
      if (sumEl) sumEl.textContent = formatBreachSummary(draft, branches, tt);
      card.querySelectorAll('[data-sync-domain="trees.breach"]').forEach(el => {
        const field = el.dataset.syncField;
        const wrap = el.closest('.lg-mirror-field');
        const isFocused = typeof document !== 'undefined' && document.activeElement === el;
        const forceVal = kind === 'discarded' || kind === 'saved';
        if (field.startsWith('cap')) {
          const idx = Number(field.slice(3));
          const b = branches.find(x => x.index === idx) || { vanillaCap: 16 };
          const val = draft.branchPointCaps?.[idx] ?? b.vanillaCap;
          if ((forceVal || !isFocused) && String(el.value) !== String(val)) el.value = String(val);
          if (wrap) wrap.classList.toggle('is-modified', Number(val) !== Number(b.vanillaCap));
        } else if (field === 'power') {
          const val = draft.globalNodePowerMultiplier ?? 1;
          if ((forceVal || !isFocused) && String(el.value) !== String(val)) el.value = String(val);
          if (wrap) wrap.classList.toggle('is-modified', Math.abs(Number(val) - 1) > 1e-6);
        } else if (field === 'rew.enabled') {
          el.checked = !!rewards.enabled;
        } else if (field.startsWith('rew.')) {
          const k = field.slice(4);
          const defVal = k === 'foulbornChanceOverridePct' ? -1 : 0;
          const val = rewards[k] ?? defVal;
          el.disabled = !rewards.enabled;
          if ((forceVal || !isFocused) && String(el.value) !== String(val)) el.value = String(val);
          if (wrap) wrap.classList.toggle('is-modified', !!rewards.enabled && Math.abs(Number(val) - defVal) > 1e-6);
        }
      });
    }
    if ((kind === 'saved' || kind === 'discarded' || kind === 'nodes-saved')
        && embeddedBreachCtrl && typeof embeddedBreachCtrl.refresh === 'function') {
      embeddedBreachCtrl.refresh();
    }
  }

  function renderBreachTreeMirror(host, tokenCheck) {
    unmountEmbeddedBreachTree();
    const ht = HT();
    const tt = (typeof TREE_I18N !== 'undefined' && TREE_I18N[lang]) || {
      points: 'Points', branchNames: ['Branch 1', 'Branch 2', 'Branch 3', 'Branch 4'], nodeCount: 'nodes',
      power: 'Power', rewards: 'Reward tuning', enabled: 'ON', rewardFields: ['Min affixes', 'Max tier', 'Extra Divine', 'Rare->Unique %', 'Foulborn %'], off: 'Off'
    };
    const fields = BREACH_REWARD_KEYS;
    ensureAndRender(host, 'trees.breach', () => {
      const adapter = bsSync.get('trees.breach');
      const draft = adapter?.getDraft?.();
      if (!draft) return;
      const branches = adapter.getBranches?.() || [0, 1, 2, 3].map(index => ({ index, vanillaCap: 16, nodeCount: 39 }));
      const rewards = draft.rewardTuning || {};
      const capFields = branches.map(b => {
        const val = draft.branchPointCaps?.[b.index] ?? b.vanillaCap;
        const mod = Number(val) !== Number(b.vanillaCap);
        const label = `${tt.branchNames?.[b.index] || ('#' + b.index)} (${b.nodeCount})`;
        return `<div class="lg-mirror-field${mod ? ' is-modified' : ''}">
          <label>${esc(label)}</label>
          <input type="number" class="input-sm" data-sync-domain="trees.breach" data-sync-field="cap${b.index}" min="0" max="${b.nodeCount}" step="1" value="${val}">
        </div>`;
      }).join('');
      const pwrMod = Math.abs((draft.globalNodePowerMultiplier ?? 1) - 1) > 1e-6;
      const rewNumFields = fields.slice(1).map((k, i) => {
        const min = i === 3 ? -1 : 0;
        const max = i < 2 ? 10 : 100;
        const step = i < 2 ? 1 : 'any';
        const val = rewards[k] ?? (i === 3 ? -1 : 0);
        const defVal = i === 3 ? -1 : 0;
        const mod = rewards.enabled && Math.abs(Number(val) - defVal) > 1e-6;
        return `<div class="lg-mirror-field${mod ? ' is-modified' : ''}">
          <label>${esc(tt.rewardFields?.[i + 1] || k)}</label>
          <input type="number" class="input-sm" data-sync-domain="trees.breach" data-sync-field="rew.${k}" min="${min}" max="${max}" step="${step}" value="${val}" ${rewards.enabled ? '' : 'disabled'}>
        </div>`;
      }).join('');
      const collapsed = breachMirrorSettingsCollapsed;

      host.innerHTML = `<div class="card lg-mirror-card lg-breach-tree-mirror${collapsed ? ' is-collapsed' : ''}">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.breachTreeTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
            <span class="lg-breach-summary-pill" data-lg-breach-summary="1">${esc(formatBreachSummary(draft, branches, tt))}</span>
          </div>
          <div class="lg-breach-head-actions">
            <button type="button" class="btn-sm ghost" data-lg-breach-toggle="1" aria-expanded="${!collapsed}">${esc(collapsed ? ht.breachSettingsShow : ht.breachSettingsHide)}</button>
            <button type="button" class="btn-sm" data-lg-jump="breach-graph">${esc(ht.openBreachGraph)}</button>
          </div>
        </div>
        <div class="lg-breach-settings-body${collapsed ? ' hidden' : ''}" data-lg-breach-body="1">
          <div class="lg-rule-hint">${esc(ht.breachTreeSub)}</div>
          <div class="lg-mirror-grid cols-5">
            ${capFields}
            <div class="lg-mirror-field${pwrMod ? ' is-modified' : ''}">
              <label>${esc(tt.power + ' ×')}</label>
              <input type="number" class="input-sm" data-sync-domain="trees.breach" data-sync-field="power" min="0.1" max="10" step="any" value="${draft.globalNodePowerMultiplier ?? 1}">
            </div>
          </div>
          <div class="lg-mirror-subbox lg-breach-rew-box">
            <label class="chk-label">
              <input type="checkbox" class="bs-toggle" data-sync-domain="trees.breach" data-sync-field="rew.enabled" ${rewards.enabled ? 'checked' : ''}>
              <span>${esc(tt.rewards)}</span>
            </label>
            <div class="lg-mirror-grid cols-5" data-lg-breach-rew-grid="1">
              <div class="lg-mirror-field${rewards.enabled && (rewards.rareMinAffixes || 0) !== 0 ? ' is-modified' : ''}">
                <label>${esc(tt.rewardFields?.[0] || 'rareMinAffixes')}</label>
                <select class="input-sm" data-sync-domain="trees.breach" data-sync-field="rew.rareMinAffixes" ${rewards.enabled ? '' : 'disabled'}>
                  ${[0, 4, 5, 6].map(v => `<option value="${v}" ${v === Number(rewards.rareMinAffixes || 0) ? 'selected' : ''}>${v || esc(tt.off)}</option>`).join('')}
                </select>
              </div>
              ${rewNumFields}
            </div>
          </div>
        </div>
      </div>
      <div class="card lg-breach-graph-card">
        <div class="lg-breach-graph-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.breachGraphTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <div class="lg-rule-hint">${esc(ht.breachGraphSub)}</div>
        </div>
        <div class="lg-breach-graph-host"></div>
      </div>`;

      const toggleBtn = host.querySelector('[data-lg-breach-toggle]');
      const bodyEl = host.querySelector('[data-lg-breach-body]');
      const mirrorCard = host.querySelector('.lg-breach-tree-mirror');
      if (toggleBtn && bodyEl && mirrorCard) {
        toggleBtn.onclick = () => {
          breachMirrorSettingsCollapsed = !breachMirrorSettingsCollapsed;
          bodyEl.classList.toggle('hidden', breachMirrorSettingsCollapsed);
          mirrorCard.classList.toggle('is-collapsed', breachMirrorSettingsCollapsed);
          toggleBtn.setAttribute('aria-expanded', String(!breachMirrorSettingsCollapsed));
          toggleBtn.textContent = breachMirrorSettingsCollapsed ? ht.breachSettingsShow : ht.breachSettingsHide;
        };
      }

      host.querySelector('[data-lg-jump="breach-graph"]')?.addEventListener('click', () => {
        switchTab('trees', undefined, { tree: 'breach' });
      });

      const wireControl = el => {
        const field = el.dataset.syncField;
        const apply = () => {
          bsSync.update('trees.breach', d => {
            if (field.startsWith('cap')) {
              const idx = Number(field.slice(3));
              const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
              if (Number.isFinite(v)) d.branchPointCaps[idx] = v;
            } else if (field === 'power') {
              const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
              if (Number.isFinite(v)) d.globalNodePowerMultiplier = v;
            } else if (field === 'rew.enabled') {
              d.rewardTuning.enabled = !!el.checked;
              host.querySelectorAll('[data-lg-breach-rew-grid] input, [data-lg-breach-rew-grid] select').forEach(c => { c.disabled = !el.checked; });
            } else if (field.startsWith('rew.')) {
              const k = field.slice(4);
              const v = Number(el.value);
              if (Number.isFinite(v)) d.rewardTuning[k] = v;
            }
          }, ORIGIN);
          syncBreachTreeMirrorInPlace(host, 'draft');
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        if (el.type === 'checkbox' || el.tagName === 'SELECT') el.onchange = apply;
        else { el.oninput = apply; el.onchange = apply; }
      };
      host.querySelectorAll('[data-sync-domain="trees.breach"]').forEach(wireControl);

      const graphSlot = host.querySelector('.lg-breach-graph-host');
      if (graphSlot) mountEmbeddedBreachIntoSlot(graphSlot);
    }, tokenCheck);
  }

  // ---- 2. Wildwood Unified 3-Mode Spawn Block (Tab 1 of Viridian Wildwood) ----
  function renderWildwoodSpawnBlock(host, wildwoodForceParam, onForceUpdated, tokenCheck) {
    const ht = HT();
    const at = (typeof AFF_I18N !== 'undefined' && AFF_I18N[lang]) || {};
    ensureAndRender(host, 'affliction', () => {
      const affDraft = bsSync.get('affliction')?.getDraft?.() || {};
      const isForce = wildwoodForceParam && typeof getLeagueDraftValue === 'function'
        ? getLeagueDraftValue(wildwoodForceParam) >= 0.5
        : false;
      const mode = isForce ? 'force' : (affDraft.forestOverride ? 'affliction' : 'vanilla');
      const forceAria = wildwoodForceParam
        ? (lang === 'en' ? wildwoodForceParam.nameEn : wildwoodForceParam.nameRu)
        : ht.wwModeForceTitle;

      host.innerHTML = `<div class="card lg-ww-spawn-card">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.wwSpawnTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <button type="button" class="btn-sm" data-lg-jump="affliction">${esc(ht.openAffliction)}</button>
        </div>
        <div class="lg-ww-modes" role="radiogroup" aria-label="${esc(ht.wwSpawnTitle)}">
          <button type="button" class="lg-ww-mode-btn${mode === 'vanilla' ? ' active' : ''}" data-ww-mode="vanilla" aria-pressed="${mode === 'vanilla'}">
            <span class="lg-ww-mode-title">${esc(ht.wwModeVanillaTitle)}</span>
            <span class="lg-ww-mode-desc">${esc(ht.wwModeVanillaDesc)}</span>
          </button>
          <button type="button" class="lg-ww-mode-btn${mode === 'affliction' ? ' active' : ''}" data-ww-mode="affliction" aria-pressed="${mode === 'affliction'}">
            <span class="lg-ww-mode-title">${esc(ht.wwModeAffTitle)}</span>
            <span class="lg-ww-mode-desc">${esc(ht.wwModeAffDesc)}</span>
          </button>
          <button type="button" class="lg-ww-mode-btn${mode === 'force' ? ' active' : ''}" data-ww-mode="force" data-lgkey="wildwood_force" aria-label="${esc(forceAria)}" aria-pressed="${mode === 'force'}">
            <span class="lg-ww-mode-title">${esc(ht.wwModeForceTitle)}</span>
            <span class="lg-ww-mode-desc">${esc(ht.wwModeForceDesc)}</span>
          </button>
        </div>
        ${mode === 'affliction' && !affDraft.enabled ? `<div class="lg-mirror-warn">
          <span>${esc(ht.wwAffOffWarn)}</span>
          <button type="button" class="btn-sm primary" data-ww-enable-aff="1">${esc(ht.wwEnableAffBtn)}</button>
        </div>` : ''}
        ${mode === 'force' ? `<div class="lg-ww-override-note">${esc(ht.wwPriorityNote)}</div>` : ''}
        <div class="lg-ww-aff-fields${mode === 'force' ? ' is-overridden' : ''}"${mode === 'vanilla' ? ' hidden' : ''}>
          <div class="lg-mirror-grid cols-2">
            <div class="lg-mirror-field">
              <label>${esc(at.forestMinLevel || 'Min area level')}</label>
              <input type="number" class="input-sm" data-sync-domain="affliction" data-sync-field="forestMinLevel" min="1" max="100" step="1" value="${affDraft.forestMinLevel ?? 68}" ${mode === 'force' ? 'disabled' : ''}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(at.forestChancePct || 'Entrance chance, %')}</label>
              <input type="number" class="input-sm" data-sync-domain="affliction" data-sync-field="forestChancePct" min="0" max="100" step="1" value="${affDraft.forestChancePct ?? 25}" ${mode === 'force' ? 'disabled' : ''}>
            </div>
          </div>
          <label class="chk-label">
            <input type="checkbox" class="bs-toggle" data-sync-domain="affliction" data-sync-field="forestCampaign" ${affDraft.forestCampaign ? 'checked' : ''} ${mode === 'force' ? 'disabled' : ''}>
            <span>${esc(at.forestCampaign || 'Apply to campaign areas too')}</span>
          </label>
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="affliction"]')?.addEventListener('click', () => switchTab('idols', 'affliction'));
      host.querySelector('[data-ww-enable-aff]')?.addEventListener('click', () => {
        bsSync.update('affliction', d => { d.enabled = true; }, ORIGIN);
        renderWildwoodSpawnBlock(host, wildwoodForceParam, onForceUpdated, tokenCheck);
        if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
      });

      host.querySelectorAll('[data-ww-mode]').forEach(btn => {
        btn.onclick = () => {
          const next = btn.dataset.wwMode;
          if (next === 'vanilla') {
            if (wildwoodForceParam) setLeagueDraftValue(wildwoodForceParam, 0);
            bsSync.update('affliction', d => { d.forestOverride = false; }, ORIGIN);
          } else if (next === 'affliction') {
            if (wildwoodForceParam) setLeagueDraftValue(wildwoodForceParam, 0);
            bsSync.update('affliction', d => { d.forestOverride = true; }, ORIGIN);
          } else if (next === 'force') {
            if (wildwoodForceParam) setLeagueDraftValue(wildwoodForceParam, 1);
          }
          renderWildwoodSpawnBlock(host, wildwoodForceParam, onForceUpdated, tokenCheck);
          if (typeof onForceUpdated === 'function') onForceUpdated();
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
      });

      host.querySelectorAll('[data-sync-domain="affliction"]').forEach(el => {
        const field = el.dataset.syncField;
        const apply = () => {
          bsSync.update('affliction', d => {
            if (el.type === 'checkbox') d[field] = !!el.checked;
            else {
              const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
              if (Number.isFinite(v)) d[field] = v;
            }
          }, ORIGIN);
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        if (el.type === 'checkbox') el.onchange = apply;
        else { el.oninput = apply; el.onchange = apply; }
      });
    }, tokenCheck);
  }

  // ---- 3. Affliction Full Mirror (Tab 2 of Viridian Wildwood) ----
  function renderAfflictionMirror(host, tokenCheck) {
    const ht = HT();
    const at = (typeof AFF_I18N !== 'undefined' && AFF_I18N[lang]) || {};
    const defs = (typeof AFF_DEFAULTS !== 'undefined' && AFF_DEFAULTS) || {};
    ensureAndRender(host, 'affliction', () => {
      const d = bsSync.get('affliction')?.getDraft?.();
      if (!d) return;
      const scaleOf = k => (k === 'twwtDropChance' || k === 'charmDropRate') ? 100 : 1;
      const fmtVal = k => Number((Number(d[k] ?? defs[k] ?? 0) * scaleOf(k)).toPrecision(15));
      const isMod = k => {
        const defVal = defs[k];
        if (typeof defVal === 'boolean') return Boolean(d[k]) !== Boolean(defVal);
        return Math.abs(Number(d[k] ?? 0) - Number(defVal ?? 0)) > 1e-9;
      };
      const chk = (k, lbl) => `<label class="chk-label${isMod(k) ? ' is-modified' : ''}">
        <input type="checkbox" class="bs-toggle" data-sync-domain="affliction" data-sync-field="${k}" ${d[k] ? 'checked' : ''}>
        <span>${esc(lbl || at[k] || k)}</span>
      </label>`;
      const num = (k, min, max, step, lbl) => `<div class="lg-mirror-field${isMod(k) ? ' is-modified' : ''}">
        <label>${esc(lbl || at[k] || k)}</label>
        <input type="number" class="input-sm" data-sync-domain="affliction" data-sync-field="${k}" min="${min}" max="${max}" step="${step}" value="${fmtVal(k)}">
      </div>`;

      const computeShares = () => {
        const rooms = ['Primalist', 'Warden', 'Warlock'];
        const names = lang === 'ru' ? ['Охотница', 'Хранитель', 'Нарушитель Клятв'] : rooms;
        const w = rooms.map(r => d['enable' + r] ? Math.min(1000, Math.max(0, Number(d['roomWeight' + r]) || 0)) : 0);
        const tot = w.reduce((a, b) => a + b, 0);
        const fmt = new Intl.NumberFormat(lang, { style: 'percent', maximumFractionDigits: 1 });
        return w.map((x, i) => `${names[i]} ${fmt.format(tot ? x / tot : 0)}`).join(' · ');
      };

      const conflict = typeof afflictionState !== 'undefined' && !!afflictionState?.originalActive;
      host.innerHTML = `<div class="card lg-mirror-card lg-aff-mirror">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.wwAffTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <button type="button" class="btn-sm" data-lg-jump="affliction">${esc(ht.openAffliction)}</button>
        </div>
        <div class="lg-rule-hint">${esc(ht.wwAffSub)}</div>
        ${conflict ? `<div class="lg-mirror-warn"><span>${esc(at.conflict || '')}</span></div>` : ''}
        <div class="lg-mirror-toggles">${chk('enabled')}</div>
        <div class="lg-mirror-subbox">
          <h5>${esc(ht.wwAscTitle)}</h5>
          <div class="lg-mirror-toggles">
            ${chk('huntress')}${chk('forestTrials')}${chk('wildwoodCommand')}
            ${chk('enablePrimalist')}${chk('enableWarden')}${chk('enableWarlock')}
            ${chk('allowFreeClassSwitch')}${chk('fixOathOfTheMajiBootsSpeed')}
          </div>
          <div class="lg-mirror-grid cols-3">
            ${num('roomWeightPrimalist', 0, 1000, 1)}
            ${num('roomWeightWarden', 0, 1000, 1)}
            ${num('roomWeightWarlock', 0, 1000, 1)}
          </div>
          <div class="lg-rule-hint" data-aff-mirror-shares="1">${esc(computeShares())}</div>
        </div>
        <div class="lg-mirror-subbox">
          <h5>${esc(ht.wwTwwtTitle)}</h5>
          <div class="lg-mirror-toggles">${chk('enableTWWT')}</div>
          <div class="lg-mirror-grid cols-3">
            ${num('twwtDropWeight', 0, 100, 'any')}
            ${num('twwtDropChance', 0, 100, 'any')}
            ${num('twwtMinAreaLevel', 20, 100, 1)}
          </div>
        </div>
        <div class="lg-mirror-subbox">
          <h5>${esc(ht.wwCharmsTitle)}</h5>
          <div class="lg-mirror-toggles">
            ${chk('enableCharms')}${chk('globalCharms')}${chk('charmTwoModifiers')}${chk('excludeInertModifiers')}
          </div>
          <div class="lg-mirror-grid cols-3">
            ${num('charmDropRate', 0, 100, 'any')}
            ${num('charmMinAreaLevel', 0, 100, 1)}
            ${num('forestCharmChancePct', 0, 100, 1)}
          </div>
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="affliction"]')?.addEventListener('click', () => switchTab('idols', 'affliction'));
      host.querySelectorAll('[data-sync-domain="affliction"]').forEach(el => {
        const field = el.dataset.syncField;
        const apply = () => {
          bsSync.update('affliction', draft => {
            if (el.type === 'checkbox') draft[field] = !!el.checked;
            else {
              const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
              if (Number.isFinite(v)) draft[field] = v / scaleOf(field);
            }
          }, ORIGIN);
          const sharesEl = host.querySelector('[data-aff-mirror-shares]');
          if (sharesEl) sharesEl.textContent = computeShares();
          el.closest('.lg-mirror-field, .chk-label')?.classList.toggle('is-modified', isMod(field));
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        if (el.type === 'checkbox') el.onchange = apply;
        else { el.oninput = apply; el.onchange = apply; }
      });
    }, tokenCheck);
  }

  // ---- 4. Classic Harvest Mirror (Tab 2 of Harvest) ----
  function renderClassicHarvestMirror(host, tokenCheck) {
    const ht = HT();
    const ct = (typeof CRAFT_I18N !== 'undefined' && CRAFT_I18N[lang]) || {};
    ensureAndRender(host, 'crafting', () => {
      const draft = bsSync.get('crafting')?.getDraft?.();
      if (!draft) return;
      const ch = draft.classicHarvest || (draft.classicHarvest = {
        enabled: false, enableAugment: true, enableRemove: true, enableRemoveAdd: true,
        enableKeepPrefixesSuffixes: true, allowInfluencedItems: false, costMultiplier: 1, respectMetamods: true
      });
      const mult = Number.isFinite(Number(ch.costMultiplier)) ? Math.min(10, Math.max(0.1, Number(ch.costMultiplier))) : 1;
      const fmtMult = v => {
        const r = Math.round(Math.min(10, Math.max(0.1, v)) * 100) / 100;
        return `×${Number.isInteger(r) ? r.toFixed(1) : String(r)}`;
      };
      const chk = (prop, lbl) => `<label class="chk-label">
        <input type="checkbox" class="bs-toggle" data-sync-domain="crafting" data-sync-field="classicHarvest.${prop}" ${ch[prop] ? 'checked' : ''} ${ch.enabled ? '' : 'disabled'}>
        <span>${esc(lbl)}</span>
      </label>`;

      host.innerHTML = `<div class="card lg-mirror-card lg-harvest-mirror">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.harvestClassicTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <button type="button" class="btn-sm" data-lg-jump="craft-bench">${esc(ht.openCraftBench)}</button>
        </div>
        <div class="lg-rule-hint">${esc(ht.harvestClassicSub)}</div>
        <label class="chk-label">
          <input type="checkbox" class="bs-toggle" data-sync-domain="crafting" data-sync-field="classicHarvest.enabled" ${ch.enabled ? 'checked' : ''}>
          <span>${esc(ct.harvestEnabled || ht.harvestClassicTitle)}</span>
        </label>
        <div class="lg-mirror-subbox" data-lg-harvest-controls="1">
          <div class="lg-mirror-toggles">
            ${chk('enableAugment', ct.harvestAugment || 'Augment')}
            ${chk('enableRemove', ct.harvestRemove || 'Remove')}
            ${chk('enableRemoveAdd', ct.harvestRemoveAdd || 'Remove/Add')}
            ${chk('enableKeepPrefixesSuffixes', ct.harvestKeepPreSuf || 'Keep Prefixes / Suffixes')}
            ${chk('allowInfluencedItems', ct.harvestAllowInfluenced || 'Allow Influenced Items')}
            ${chk('respectMetamods', ct.harvestRespectMetamods || 'Respect Metamods')}
          </div>
          <div class="lg-mirror-field${Math.abs(mult - 1) > 1e-6 ? ' is-modified' : ''}">
            <label>${esc(ct.harvestCostMult || 'Lifeforce cost multiplier')} <strong data-lg-harvest-badge="1">${esc(fmtMult(mult))}</strong></label>
            <div class="lg-mirror-range-row">
              <input type="range" min="0.1" max="10" step="0.05" value="${Math.round(mult * 20) / 20}" data-sync-domain="crafting" data-sync-field="classicHarvest.costMultiplierRange" ${ch.enabled ? '' : 'disabled'}>
              <input type="number" class="input-sm" min="0.1" max="10" step="0.05" value="${Math.round(mult * 100) / 100}" data-sync-domain="crafting" data-sync-field="classicHarvest.costMultiplier" ${ch.enabled ? '' : 'disabled'}>
            </div>
          </div>
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="craft-bench"]')?.addEventListener('click', () => {
        switchTab('crafting');
        if (typeof switchCraftingSub === 'function') switchCraftingSub('bench');
      });

      const rng = host.querySelector('[data-sync-field="classicHarvest.costMultiplierRange"]');
      const numInp = host.querySelector('[data-sync-field="classicHarvest.costMultiplier"]');
      const badge = host.querySelector('[data-lg-harvest-badge]');
      const setCost = raw => {
        if (!Number.isFinite(raw)) return;
        const clamped = Math.min(10, Math.max(0.1, raw));
        const snapped = Math.round(clamped * 100) / 100;
        if (badge) badge.textContent = fmtMult(snapped);
        bsSync.update('crafting', d => {
          d.classicHarvest = d.classicHarvest || {};
          d.classicHarvest.costMultiplier = snapped;
        }, ORIGIN);
        if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
      };
      if (rng) rng.oninput = () => {
        const s = Math.round(Math.min(10, Math.max(0.1, parseFloat(rng.value) || 1)) * 20) / 20;
        if (numInp) numInp.value = String(s);
        setCost(s);
      };
      if (numInp) {
        const onNum = () => {
          const v = parseFloat(numInp.value);
          if (!Number.isFinite(v)) return;
          if (rng) rng.value = String(Math.round(Math.min(10, Math.max(0.1, v)) * 20) / 20);
          setCost(v);
        };
        numInp.oninput = onNum;
        numInp.onchange = onNum;
      }
      host.querySelectorAll('input[type="checkbox"][data-sync-domain="crafting"]').forEach(el => {
        const prop = el.dataset.syncField.split('.')[1];
        el.onchange = () => {
          bsSync.update('crafting', d => {
            d.classicHarvest = d.classicHarvest || {};
            d.classicHarvest[prop] = !!el.checked;
          }, ORIGIN);
          if (prop === 'enabled') {
            host.querySelectorAll('[data-lg-harvest-controls] input').forEach(c => { c.disabled = !el.checked; });
          }
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
      });
    }, tokenCheck);
  }

  // ---- 5. Delve Pools Mirror (Tab 2 of Delve) ----
  function renderDelvePoolsMirror(host, tokenCheck) {
    const ht = HT();
    ensureAndRender(host, 'crafting', () => {
      const draft = bsSync.get('crafting')?.getDraft?.();
      if (!draft) return;
      const p = draft.pools || (draft.pools = { enabled: false, influenceWeightMultiplier: 1, delveWeightMultiplier: 1, highTierWeightMultiplier: 1, highTierMinLevel: 72, rules: [] });
      const val = Number.isFinite(Number(p.delveWeightMultiplier)) ? Number(p.delveWeightMultiplier) : 1;
      host.innerHTML = `<div class="card lg-mirror-card lg-delve-pools-mirror">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.delvePoolsTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <button type="button" class="btn-sm" data-lg-jump="craft-pools">${esc(ht.openCraftPools)}</button>
        </div>
        <div class="lg-rule-hint">${esc(ht.delvePoolsSub)}</div>
        <label class="chk-label">
          <input type="checkbox" class="bs-toggle" data-sync-domain="crafting" data-sync-field="pools.enabled" ${p.enabled ? 'checked' : ''}>
          <span>${esc(ht.delvePoolsEnable)}</span>
        </label>
        <div class="lg-mirror-field${p.enabled && Math.abs(val - 1) > 1e-6 ? ' is-modified' : ''}">
          <label>${esc(ht.delveWeightMult)}</label>
          <div class="lg-mirror-range-row">
            <input type="range" min="0" max="10" step="0.1" value="${Math.min(10, Math.max(0, val))}" data-sync-domain="crafting" data-sync-field="pools.delveWeightMultiplierRange" ${p.enabled ? '' : 'disabled'}>
            <input type="number" class="input-sm" min="0" max="100" step="0.1" value="${val}" data-sync-domain="crafting" data-sync-field="pools.delveWeightMultiplier" ${p.enabled ? '' : 'disabled'}>
          </div>
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="craft-pools"]')?.addEventListener('click', () => {
        switchTab('crafting');
        if (typeof switchCraftingSub === 'function') switchCraftingSub('pools');
      });
      const en = host.querySelector('[data-sync-field="pools.enabled"]');
      const rng = host.querySelector('[data-sync-field="pools.delveWeightMultiplierRange"]');
      const numInp = host.querySelector('[data-sync-field="pools.delveWeightMultiplier"]');
      if (en) en.onchange = () => {
        bsSync.update('crafting', d => { d.pools = d.pools || {}; d.pools.enabled = !!en.checked; }, ORIGIN);
        if (rng) rng.disabled = !en.checked;
        if (numInp) numInp.disabled = !en.checked;
        if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
      };
      const applyVal = raw => {
        const v = Number(raw);
        if (!Number.isFinite(v)) return;
        bsSync.update('crafting', d => { d.pools = d.pools || {}; d.pools.delveWeightMultiplier = v; }, ORIGIN);
        if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
      };
      if (rng) rng.oninput = () => { if (numInp) numInp.value = rng.value; applyVal(rng.value); };
      if (numInp) {
        numInp.oninput = () => { if (rng && Number.isFinite(numInp.valueAsNumber)) rng.value = String(Math.min(10, Math.max(0, numInp.valueAsNumber))); applyVal(numInp.valueAsNumber); };
        numInp.onchange = numInp.oninput;
      }
    }, tokenCheck);
  }

  // ---- 6. Difficulty League Multipliers Mirror ----
  function renderDifficultyMirror(host, diffKey, tokenCheck) {
    const ht = HT();
    const dt = (typeof DC_I18N !== 'undefined' && DC_I18N[lang]) || {};
    ensureAndRender(host, 'difficulty', () => {
      const draft = bsSync.get('difficulty')?.getDraft?.();
      if (!draft) return;
      const lp = {
        hpPct: 100, damagePct: 100, speedPct: 0, allEleResPct: 0, chaosResPct: 0, critChancePct: 0, critMultiPct: 0,
        ...(draft.leagueMechanics?.[diffKey] || {})
      };
      const fields = [
        ['hpPct', dt.thHp || 'HP %', 100, 10, 2000, 0.1, false],
        ['damagePct', dt.thDmg || 'Damage %', 100, 10, 1000, 0.1, false],
        ['speedPct', dt.lvlColSpd || 'Speed %', 0, -60, 150, 1, true],
        ['allEleResPct', dt.thEleRes || 'Ele Res %', 0, -100, 75, 1, true],
        ['chaosResPct', dt.thChaosRes || 'Chaos Res %', 0, -100, 75, 1, true],
        ['critChancePct', dt.thCritC || 'Crit Chance %', 0, 0, 500, 1, true],
        ['critMultiPct', dt.thCritM || 'Crit Multi %', 0, 0, 300, 1, true]
      ];
      const isAnyMod = fields.some(([k, , def]) => Math.abs((lp[k] ?? def) - def) > 1e-6);

      host.innerHTML = `<div class="card lg-mirror-card lg-diff-mirror" data-diff-mirror-key="${esc(diffKey)}">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.diffTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <div class="lg-detail-actions">
            <button type="button" class="btn-sm ghost" data-lg-diff-reset="${esc(diffKey)}" ${isAnyMod ? '' : 'disabled'}>${esc(ht.diffResetOne)}</button>
            <button type="button" class="btn-sm" data-lg-jump="diff-leagues">${esc(ht.openDiffLeagues)}</button>
          </div>
        </div>
        <div class="lg-rule-hint">${esc(ht.diffSub)}</div>
        ${!draft.enabled ? `<div class="lg-mirror-warn">
          <span>${esc(ht.diffMasterOff)}</span>
          <button type="button" class="btn-sm primary" data-lg-diff-enable="1">${esc(ht.diffEnableBtn)}</button>
        </div>` : ''}
        <div class="lg-mirror-grid cols-4">
          ${fields.map(([k, lbl, def, min, max, step]) => {
            const mod = Math.abs((lp[k] ?? def) - def) > 1e-6;
            return `<div class="lg-mirror-field${mod ? ' is-modified' : ''}">
              <label>${esc(lbl)}</label>
              <input type="number" class="input-sm" data-sync-domain="difficulty" data-sync-field="league.${esc(diffKey)}.${k}" min="${min}" max="${max}" step="${step}" value="${lp[k] ?? def}">
            </div>`;
          }).join('')}
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="diff-leagues"]')?.addEventListener('click', () => {
        switchTab('difficulty');
        if (typeof switchDifficultySubtab === 'function') switchDifficultySubtab('leagues');
      });
      host.querySelector('[data-lg-diff-enable]')?.addEventListener('click', () => {
        bsSync.update('difficulty', d => { d.enabled = true; }, ORIGIN);
        renderDifficultyMirror(host, diffKey, tokenCheck);
        if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
      });
      host.querySelector('[data-lg-diff-reset]')?.addEventListener('click', () => {
        bsSync.update('difficulty', d => {
          if (d.leagueMechanics) delete d.leagueMechanics[diffKey];
        }, ORIGIN);
        renderDifficultyMirror(host, diffKey, tokenCheck);
        if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
      });

      const readAll = () => {
        const next = {};
        for (const [k, , def, , , , isInt] of fields) {
          const inp = host.querySelector(`[data-sync-field="league.${CSS.escape(diffKey)}.${k}"]`);
          const v = Number.isFinite(inp?.valueAsNumber) ? inp.valueAsNumber : def;
          next[k] = isInt ? Math.round(v) : v;
        }
        return next;
      };
      host.querySelectorAll('[data-sync-domain="difficulty"]').forEach(el => {
        const apply = () => {
          const next = readAll();
          const mod = fields.some(([k, , def]) => Math.abs((next[k] ?? def) - def) > 1e-6);
          bsSync.update('difficulty', d => {
            d.leagueMechanics = d.leagueMechanics || {};
            if (mod) d.leagueMechanics[diffKey] = next;
            else delete d.leagueMechanics[diffKey];
          }, ORIGIN);
          const rst = host.querySelector('[data-lg-diff-reset]');
          if (rst) rst.disabled = !mod;
          const prop = el.dataset.syncField.split('.').pop();
          const defVal = fields.find(f => f[0] === prop)?.[2] ?? 0;
          el.closest('.lg-mirror-field')?.classList.toggle('is-modified', Math.abs((next[prop] ?? defVal) - defVal) > 1e-6);
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        el.oninput = apply;
        el.onchange = apply;
      });
    }, tokenCheck);
  }

  // ---- 7. Synthesis Mirror (Tab 1 of Synthesis card, bsSync domain 'crafting') ----
  function renderSynthesisMirror(host, tokenCheck) {
    const ht = HT();
    const ct = (typeof CRAFT_I18N !== 'undefined' && CRAFT_I18N[lang]) || {};
    ensureAndRender(host, 'crafting', () => {
      const draft = bsSync.get('crafting')?.getDraft?.();
      if (!draft) return;
      const s = draft.synthesis || (draft.synthesis = {
        enabled: false, minAreaLevel: 68, allowOnUniques: false, uniqueChancePct: 1,
        keepRegularAffixes: true, allowSynthRerollCommand: true,
        rerollCurrencyId: 'Metadata/Items/Currency/CurrencyRerollRare', rerollCurrencyCost: 5,
        sources: { normalMobPct: 0.05, magicMobPct: 0.15, rareMobPct: 0.6, uniqueMobPct: 2, mapBossPct: 5, synthesisBossPct: 100, chestPct: 0.25, strongboxPct: 1.5 },
        weight1Implicit: 70, weight2Implicits: 25, weight3Implicits: 5, injectedMods: [], poolOverrides: []
      });
      s.sources = s.sources || { normalMobPct: 0.05, magicMobPct: 0.15, rareMobPct: 0.6, uniqueMobPct: 2, mapBossPct: 5, synthesisBossPct: 100, chestPct: 0.25, strongboxPct: 1.5 };
      const currencies = ct.currencies || {
        'Metadata/Items/Currency/CurrencyRerollRare': 'Chaos Orb',
        'Metadata/Items/Currency/CurrencyUpgradeMagicToRare': 'Regal Orb',
        'Metadata/Items/Currency/CurrencyRemoveMod': 'Orb of Annulment',
        'Metadata/Items/Currency/CurrencyAddModToRare': 'Exalted Orb',
        'Metadata/Items/Currency/CurrencyModValues': 'Divine Orb'
      };
      const fmtNorm = () => {
        const arr = [s.weight1Implicit ?? 70, s.weight2Implicits ?? 25, s.weight3Implicits ?? 5].map(x => Math.max(0, Number(x) || 0));
        const sum = arr.reduce((a, b) => a + b, 0);
        return sum > 0 ? arr.map(v => `${Math.round(v * 100 / sum)}%`).join(' / ') : '0%';
      };
      const dis = s.enabled ? '' : 'disabled';
      const srcFields = [
        ['normalMobPct', ct.srcNormal || 'Normal mobs (%)'],
        ['magicMobPct', ct.srcMagic || 'Magic mobs (%)'],
        ['rareMobPct', ct.srcRare || 'Rare mobs (%)'],
        ['uniqueMobPct', ct.srcUnique || 'Unique mobs (%)'],
        ['mapBossPct', ct.srcMapBoss || 'Map bosses (%)'],
        ['synthesisBossPct', ct.srcSynthBoss || 'Synthesis bosses (%)'],
        ['chestPct', ct.srcChest || 'Chests (%)'],
        ['strongboxPct', ct.srcStrongbox || 'Strongboxes (%)']
      ];
      host.innerHTML = `<div class="card lg-mirror-card lg-synth-mirror">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.synthMirrorTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <button type="button" class="btn-sm" data-lg-jump="craft-synth">${esc(ht.openCraftSynth)}</button>
        </div>
        <div class="lg-rule-hint">${esc(ht.synthMirrorSub)}</div>
        <label class="chk-label">
          <input type="checkbox" class="bs-toggle" data-sync-domain="crafting" data-sync-field="synthesis.enabled" ${s.enabled ? 'checked' : ''}>
          <span>${esc(ct.synthEnabled || ht.synthMirrorTitle)}</span>
        </label>
        <div class="lg-mirror-subbox" data-lg-synth-body="1">
          <div class="lg-mirror-grid cols-3">
            <div class="lg-mirror-field">
              <label>${esc(ct.synthMinLvl || 'Min area level')}</label>
              <input type="number" class="input-sm" min="1" max="100" step="1" value="${s.minAreaLevel ?? 68}" data-sync-domain="crafting" data-sync-field="synthesis.minAreaLevel" ${dis}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc((ct.synthUniq || 'Uniques') + ' · ' + (ct.synthUniqOn || '%'))}</label>
              <input type="number" class="input-sm" min="0" max="100" step="any" value="${s.uniqueChancePct ?? 1}" data-sync-domain="crafting" data-sync-field="synthesis.uniqueChancePct" ${(s.enabled && s.allowOnUniques) ? '' : 'disabled'}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(ct.synthRerollCost || 'Reroll cost')}</label>
              <input type="number" class="input-sm" min="1" max="1000" step="1" value="${s.rerollCurrencyCost ?? 5}" data-sync-domain="crafting" data-sync-field="synthesis.rerollCurrencyCost" ${(s.enabled && s.allowSynthRerollCommand) ? '' : 'disabled'}>
            </div>
          </div>
          <div class="lg-mirror-toggles">
            <label class="chk-label">
              <input type="checkbox" class="bs-toggle" data-sync-domain="crafting" data-sync-field="synthesis.allowOnUniques" ${s.allowOnUniques ? 'checked' : ''} ${dis}>
              <span>${esc(ct.synthUniq || 'Synthesis on Uniques')}</span>
            </label>
            <label class="chk-label">
              <input type="checkbox" class="bs-toggle" data-sync-domain="crafting" data-sync-field="synthesis.keepRegularAffixes" ${s.keepRegularAffixes !== false ? 'checked' : ''} ${dis}>
              <span>${esc(ct.synthKeepHlp || 'Keep regular affixes')}</span>
            </label>
            <label class="chk-label">
              <input type="checkbox" class="bs-toggle" data-sync-domain="crafting" data-sync-field="synthesis.allowSynthRerollCommand" ${s.allowSynthRerollCommand !== false ? 'checked' : ''} ${dis}>
              <span>${esc(ct.synthReroll || 'Allow /synth_reroll')}</span>
            </label>
          </div>
          <div class="lg-mirror-field">
            <label>${esc(ct.synthRerollCur || 'Currency for /synth_reroll')}</label>
            <select class="input-sm" data-sync-domain="crafting" data-sync-field="synthesis.rerollCurrencyId" ${(s.enabled && s.allowSynthRerollCommand) ? '' : 'disabled'}>
              ${Object.entries(currencies).map(([id, lbl]) => `<option value="${esc(id)}" ${id === (s.rerollCurrencyId || 'Metadata/Items/Currency/CurrencyRerollRare') ? 'selected' : ''}>${esc(lbl)}</option>`).join('')}
            </select>
          </div>
        </div>
        <div class="lg-mirror-subbox" data-lg-synth-rates="1">
          <h5>${esc(ct.synthSrcTitle || 'Drop chances by source (%)')}</h5>
          <div class="lg-mirror-grid cols-4">
            ${srcFields.map(([k, lbl]) => `<div class="lg-mirror-field">
              <label>${esc(lbl)}</label>
              <input type="number" class="input-sm" min="0" max="100" step="any" value="${s.sources[k] ?? 0}" data-sync-domain="crafting" data-sync-field="synthesis.sources.${k}" ${dis}>
            </div>`).join('')}
          </div>
        </div>
        <div class="lg-mirror-subbox" data-lg-synth-counts="1">
          <div class="lg-dw-section-head">
            <h5>${esc(ct.synthCntTitle || 'Implicit Count Distribution')}</h5>
            <span class="lg-dw-summary-pill" data-lg-synth-norm="1">${esc(fmtNorm())}</span>
          </div>
          <div class="lg-mirror-grid cols-3">
            <div class="lg-mirror-field">
              <label>${esc(ct.cnt1 || '1 implicit')}</label>
              <input type="number" class="input-sm" min="0" max="10000" step="1" value="${s.weight1Implicit ?? 70}" data-sync-domain="crafting" data-sync-field="synthesis.weight1Implicit" ${dis}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(ct.cnt2 || '2 implicits')}</label>
              <input type="number" class="input-sm" min="0" max="10000" step="1" value="${s.weight2Implicits ?? 25}" data-sync-domain="crafting" data-sync-field="synthesis.weight2Implicits" ${dis}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(ct.cnt3 || '3 implicits')}</label>
              <input type="number" class="input-sm" min="0" max="10000" step="1" value="${s.weight3Implicits ?? 5}" data-sync-domain="crafting" data-sync-field="synthesis.weight3Implicits" ${dis}>
            </div>
          </div>
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="craft-synth"]')?.addEventListener('click', () => {
        switchTab('crafting');
        if (typeof switchCraftingSub === 'function') switchCraftingSub('synthesis');
      });

      const syncSubDisabled = () => {
        const on = !!host.querySelector('[data-sync-field="synthesis.enabled"]')?.checked;
        const uniqOn = !!host.querySelector('[data-sync-field="synthesis.allowOnUniques"]')?.checked;
        const rerollOn = !!host.querySelector('[data-sync-field="synthesis.allowSynthRerollCommand"]')?.checked;
        host.querySelectorAll('[data-lg-synth-body] input, [data-lg-synth-body] select, [data-lg-synth-rates] input, [data-lg-synth-counts] input').forEach(c => {
          c.disabled = !on;
        });
        if (on) {
          const uPct = host.querySelector('[data-sync-field="synthesis.uniqueChancePct"]');
          if (uPct) uPct.disabled = !uniqOn;
          const rCur = host.querySelector('[data-sync-field="synthesis.rerollCurrencyId"]');
          const rCost = host.querySelector('[data-sync-field="synthesis.rerollCurrencyCost"]');
          if (rCur) rCur.disabled = !rerollOn;
          if (rCost) rCost.disabled = !rerollOn;
        }
      };

      host.querySelectorAll('[data-sync-domain="crafting"]').forEach(el => {
        const field = el.dataset.syncField;
        const apply = () => {
          bsSync.update('crafting', d => {
            d.synthesis = d.synthesis || {};
            d.synthesis.sources = d.synthesis.sources || {};
            if (field.startsWith('synthesis.sources.')) {
              const k = field.slice('synthesis.sources.'.length);
              const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
              if (Number.isFinite(v)) d.synthesis.sources[k] = v;
            } else {
              const k = field.slice('synthesis.'.length);
              if (el.type === 'checkbox') d.synthesis[k] = !!el.checked;
              else if (el.tagName === 'SELECT') d.synthesis[k] = el.value;
              else {
                const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
                if (Number.isFinite(v)) d.synthesis[k] = v;
              }
            }
          }, ORIGIN);
          if (field === 'synthesis.enabled' || field === 'synthesis.allowOnUniques' || field === 'synthesis.allowSynthRerollCommand') syncSubDisabled();
          const normEl = host.querySelector('[data-lg-synth-norm]');
          if (normEl) normEl.textContent = fmtNorm();
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        if (el.type === 'checkbox' || el.tagName === 'SELECT') el.onchange = apply;
        else { el.oninput = apply; el.onchange = apply; }
      });
    }, tokenCheck);
  }

  // ---- 8. Labyrinth Enchant Orb Mirror (Tab 1 of Labyrinth card, bsSync domain 'lab_orb') ----
  function renderLabOrbMirror(host, tokenCheck) {
    const ht = HT();
    const lt = (typeof LAB_ORB_I18N !== 'undefined' && LAB_ORB_I18N[lang]) || {};
    ensureAndRender(host, 'lab_orb', () => {
      const d = bsSync.get('lab_orb')?.getDraft?.();
      if (!d) return;
      const chk = (k, lbl) => `<label class="chk-label">
        <input type="checkbox" class="bs-toggle" data-sync-domain="lab_orb" data-sync-field="${k}" ${d[k] ? 'checked' : ''}>
        <span>${esc(lbl)}</span>
      </label>`;
      const tiers = [
        ['eternal', lt.tierEternal || 'Eternal'],
        ['merciless', lt.tierMerciless || 'Merciless'],
        ['cruel', lt.tierCruel || 'Cruel'],
        ['normal', lt.tierNormal || 'Normal'],
        ['all', lt.tierAll || 'All tiers']
      ];
      host.innerHTML = `<div class="card lg-mirror-card lg-laborb-mirror">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.labOrbMirrorTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <button type="button" class="btn-sm" data-lg-jump="laborb">${esc(ht.openLabOrb)}</button>
        </div>
        <div class="lg-rule-hint">${esc(ht.labOrbMirrorSub)}</div>
        <div class="lg-mirror-toggles">${chk('enabled', lt.enabled || ht.labOrbMirrorTitle)}</div>
        <div class="lg-mirror-subbox">
          <h5>${esc(lt.slotsTitle || 'Allowed Slots')}</h5>
          <div class="lg-mirror-toggles">
            ${chk('allowHelmet', lt.allowHelmet || 'Helmet')}
            ${chk('allowGloves', lt.allowGloves || 'Gloves')}
            ${chk('allowBoots', lt.allowBoots || 'Boots')}
            ${chk('allowBelt', lt.allowBelt || 'Belt')}
          </div>
        </div>
        <div class="lg-mirror-subbox">
          <h5>${esc(lt.rulesTitle || 'Roll Rules')}</h5>
          <div class="lg-mirror-grid cols-2">
            <div class="lg-mirror-field">
              <label>${esc(lt.tierMode || 'Tier mode')}</label>
              <select class="input-sm" data-sync-domain="lab_orb" data-sync-field="tierMode">
                ${tiers.map(([val, lbl]) => `<option value="${val}" ${val === (d.tierMode || 'eternal') ? 'selected' : ''}>${esc(lbl)}</option>`).join('')}
              </select>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(lt.skillBias || 'Equipped skill bias (×)')}</label>
              <input type="number" class="input-sm" min="0.1" max="50" step="0.1" value="${d.equippedSkillBiasMultiplier ?? 1}" data-sync-domain="lab_orb" data-sync-field="equippedSkillBiasMultiplier">
            </div>
          </div>
          <div class="lg-mirror-toggles">
            ${chk('allowCorrupted', lt.allowCorrupted || 'Allow corrupted items')}
            ${chk('preventRepeatCurrentEnchant', lt.preventRepeat || 'Prevent repeat enchant')}
            ${chk('announceRollInChat', lt.announceChat || 'Announce roll in chat')}
          </div>
        </div>
        <div class="lg-mirror-subbox">
          <h5>${esc(lt.dropsTitle || 'Orb Drop Sources')}</h5>
          <div class="lg-mirror-toggles">
            ${chk('dropFromLabBosses', lt.dropBosses || 'Drop from Izaro')}
            ${chk('dropFromLabChests', lt.dropChests || 'Drop from Lab chests')}
          </div>
          <div class="lg-mirror-grid cols-3">
            <div class="lg-mirror-field">
              <label>${esc(lt.bossChance || 'Izaro chance (%)')}</label>
              <input type="number" class="input-sm" min="0" max="100" step="0.5" value="${d.labBossDropChancePct ?? 100}" data-sync-domain="lab_orb" data-sync-field="labBossDropChancePct" ${d.dropFromLabBosses ? '' : 'disabled'}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(lt.chestChance || 'Lab chest chance (%)')}</label>
              <input type="number" class="input-sm" min="0" max="100" step="0.5" value="${d.labChestDropChancePct ?? 20}" data-sync-domain="lab_orb" data-sync-field="labChestDropChancePct" ${d.dropFromLabChests ? '' : 'disabled'}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(lt.globalChance || 'Global drop chance (%)')}</label>
              <input type="number" class="input-sm" min="0" max="100" step="0.01" value="${d.globalDropChancePct ?? 0}" data-sync-domain="lab_orb" data-sync-field="globalDropChancePct">
            </div>
          </div>
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="laborb"]')?.addEventListener('click', () => switchTab('idols', 'laborb'));
      host.querySelectorAll('[data-sync-domain="lab_orb"]').forEach(el => {
        const field = el.dataset.syncField;
        const apply = () => {
          bsSync.update('lab_orb', draft => {
            if (el.type === 'checkbox') draft[field] = !!el.checked;
            else if (el.tagName === 'SELECT') draft[field] = el.value;
            else {
              const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
              if (Number.isFinite(v)) draft[field] = v;
            }
          }, ORIGIN);
          if (field === 'dropFromLabBosses') {
            const b = host.querySelector('[data-sync-field="labBossDropChancePct"]');
            if (b) b.disabled = !el.checked;
          }
          if (field === 'dropFromLabChests') {
            const c = host.querySelector('[data-sync-field="labChestDropChancePct"]');
            if (c) c.disabled = !el.checked;
          }
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        if (el.type === 'checkbox' || el.tagName === 'SELECT') el.onchange = apply;
        else { el.oninput = apply; el.onchange = apply; }
      });
    }, tokenCheck);
  }

  // ---- 9. Perandus (Cadiro) Mirror (Tab 1 of Cadiro card, bsSync domain 'cadiro') ----
  function renderCadiroMirror(host, tokenCheck) {
    const ht = HT();
    const ct = (typeof CADIRO_I18N !== 'undefined' && CADIRO_I18N[lang]) || {};
    ensureAndRender(host, 'cadiro', () => {
      const d = bsSync.get('cadiro')?.getDraft?.();
      if (!d) return;
      const chk = (k, lbl) => `<label class="chk-label">
        <input type="checkbox" class="bs-toggle" data-sync-domain="cadiro" data-sync-field="${k}" ${d[k] ? 'checked' : ''}>
        <span>${esc(lbl)}</span>
      </label>`;
      const num = (k, lbl, min, max, step, disabled = false) => `<div class="lg-mirror-field">
        <label>${esc(lbl)}</label>
        <input type="number" class="input-sm" min="${min}" max="${max}" step="${step}" value="${d[k] ?? 0}" data-sync-domain="cadiro" data-sync-field="${k}" ${disabled ? 'disabled' : ''}>
      </div>`;
      host.innerHTML = `<div class="card lg-mirror-card lg-cadiro-mirror">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.cadiroMirrorTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <button type="button" class="btn-sm" data-lg-jump="cadiro">${esc(ht.openCadiro)}</button>
        </div>
        <div class="lg-rule-hint">${esc(ht.cadiroMirrorSub)}</div>
        <div class="lg-mirror-toggles">
          ${chk('cadiroEnabled', ct.cadiroEnabled || 'Enable Cadiro Perandus')}
          ${chk('fatedUniquesEnabled', ct.fatedEnabled || 'Enable Fated Uniques')}
          ${chk('spawnGuards', ct.spawnGuards || 'Spawn Perandus guards')}
        ${chk('allowSecondCadiroInMirage', ct.allowSecondCadiroInMirage)}
        </div>
        <div class="lg-mirror-warn${(d.fatedUniquesEnabled && !d.cadiroEnabled) ? '' : ' hidden'}" data-lg-cadiro-warn="1">
          <span>${esc(ht.cadiroFatedWarn)}</span>
        </div>
        <div class="lg-mirror-grid cols-3">
          ${num('mapSpawnChancePct', ct.spawnChance || 'Map spawn chance, %', 0, 100, 1)}
          ${num('offersPerSpawn', ct.offersPerSpawn || 'Offers per spawn (1–3)', 1, 3, 1)}
          ${num('priceMultiplier', ct.priceMult || 'Gold price multiplier (×)', 0.05, 20, 0.05)}
        </div>
        <div class="lg-mirror-subbox">
          <h5>${esc(ct.chestsTitle || 'Perandus Gold Chests')}</h5>
          <div class="lg-mirror-toggles">${chk('perandusGoldChestsEnabled', ct.chestsEnabled || 'Spawn Perandus Gold Chests')}</div>
          <div class="lg-mirror-grid cols-3" data-lg-cadiro-chests="1">
            ${num('goldChestsMin', ct.chestsMin || 'Min chests', 1, 4, 1, !d.perandusGoldChestsEnabled)}
            ${num('goldChestsMax', ct.chestsMax || 'Max chests', 1, 4, 1, !d.perandusGoldChestsEnabled)}
            ${num('goldChestDropMultiplier', ct.chestsMult || 'Gold chest multiplier (×)', 0.1, 20, 0.1, !d.perandusGoldChestsEnabled)}
          </div>
        </div>
        <div class="lg-mirror-subbox">
          <h5>${esc(ct.catCardTitle || 'Offer Category Weights')}</h5>
          <div class="lg-mirror-grid cols-3">
            ${num('categoryWeightFated', ct.wFated || 'Fated Uniques', 0, 10000, 1)}
            ${num('categoryWeightRegularUnique', ct.wRegular || 'Regular Uniques', 0, 10000, 1)}
            ${num('categoryWeightCurrency', ct.wCurrency || 'Currency', 0, 10000, 1)}
          </div>
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="cadiro"]')?.addEventListener('click', () => switchTab('idols', 'cadiro'));
      host.querySelectorAll('[data-sync-domain="cadiro"]').forEach(el => {
        const field = el.dataset.syncField;
        const apply = () => {
          bsSync.update('cadiro', draft => {
            if (el.type === 'checkbox') draft[field] = !!el.checked;
            else {
              const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
              if (Number.isFinite(v)) draft[field] = v;
            }
          }, ORIGIN);
          const cur = bsSync.get('cadiro')?.getDraft?.() || {};
          host.querySelector('[data-lg-cadiro-warn]')?.classList.toggle('hidden', !(cur.fatedUniquesEnabled && !cur.cadiroEnabled));
          if (field === 'perandusGoldChestsEnabled') {
            host.querySelectorAll('[data-lg-cadiro-chests] input').forEach(c => { c.disabled = !el.checked; });
          }
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        if (el.type === 'checkbox') el.onchange = apply;
        else { el.oninput = apply; el.onchange = apply; }
      });
    }, tokenCheck);
  }

  // ---- 9b. Mirage (Faridun) Status Banner & Pure-DOM Mirror (bsSync domain 'mirage') ----
  function renderMirageStatusBanner(host, tokenCheck) {
    if (!host) return;
    const ht = HT();
    ensureAndRender(host, 'mirage', () => {
      const d = bsSync.get('mirage')?.getDraft?.() || {};
      const on = !!d.enabled;
      const card = document.createElement('div');
      card.className = 'card lg-mirror-card lg-mirage-banner';

      const row = document.createElement('div');
      row.className = 'lg-mirage-banner-row';

      const titleWrap = document.createElement('div');
      titleWrap.className = 'lg-mirror-title-row';
      const h4 = document.createElement('h4');
      h4.textContent = ht.mirageBannerTitle;
      const pill = document.createElement('span');
      pill.className = 'lg-mirage-pill' + (on ? ' is-on' : '');
      pill.textContent = on ? ht.mirageStatusOn : ht.mirageStatusOff;
      titleWrap.append(h4, pill);

      const jumpBtn = document.createElement('button');
      jumpBtn.type = 'button';
      jumpBtn.className = 'btn-sm primary';
      jumpBtn.dataset.lgJump = 'mirage';
      jumpBtn.textContent = ht.openMirage;
      jumpBtn.addEventListener('click', () => switchTab('idols', 'mirage'));

      row.append(titleWrap, jumpBtn);
      const hint = document.createElement('div');
      hint.className = 'lg-rule-hint';
      hint.textContent = ht.mirageBannerSub;

      card.append(row, hint);
      host.replaceChildren(card);
    }, tokenCheck);
  }

  function renderMirageMirror(host, tokenCheck) {
    if (!host) return;
    const ht = HT();
    const mt = (typeof MIRAGE_I18N !== 'undefined' && MIRAGE_I18N[lang]) || {};
    ensureAndRender(host, 'mirage', () => {
      const d = bsSync.get('mirage')?.getDraft?.();
      if (!d) return;

      const card = document.createElement('div');
      card.className = 'card lg-mirror-card lg-mirage-mirror';

      const head = document.createElement('div');
      head.className = 'lg-mirror-head';
      const titleRow = document.createElement('div');
      titleRow.className = 'lg-mirror-title-row';
      const h4 = document.createElement('h4');
      h4.textContent = ht.mirageMirrorTitle;
      const badge = document.createElement('span');
      badge.className = 'lg-sync-pill';
      badge.textContent = ht.syncedBadge;
      titleRow.append(h4, badge);

      const jumpBtn = document.createElement('button');
      jumpBtn.type = 'button';
      jumpBtn.className = 'btn-sm';
      jumpBtn.dataset.lgJump = 'mirage';
      jumpBtn.textContent = ht.openMirage;
      jumpBtn.addEventListener('click', () => switchTab('idols', 'mirage'));
      head.append(titleRow, jumpBtn);

      const sub = document.createElement('div');
      sub.className = 'lg-rule-hint';
      sub.textContent = ht.mirageMirrorSub;

      const mkChk = (field, labelText) => {
        const lbl = document.createElement('label');
        lbl.className = 'chk-label';
        const inp = document.createElement('input');
        inp.type = 'checkbox';
        inp.className = 'bs-toggle';
        inp.checked = !!d[field];
        inp.dataset.syncDomain = 'mirage';
        inp.dataset.syncField = field;
        inp.addEventListener('change', () => {
          bsSync.update('mirage', draft => { draft[field] = !!inp.checked; }, ORIGIN);
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        });
        const span = document.createElement('span');
        span.textContent = labelText;
        lbl.append(inp, span);
        return lbl;
      };

      const mkNum = (field, labelText, min, max, step) => {
        const wrap = document.createElement('div');
        wrap.className = 'lg-mirror-field';
        const lbl = document.createElement('label');
        lbl.textContent = labelText;
        const inp = document.createElement('input');
        inp.type = 'number';
        inp.className = 'input-sm';
        inp.min = String(min);
        inp.max = String(max);
        inp.step = String(step);
        inp.value = String(d[field] ?? 0);
        inp.dataset.syncDomain = 'mirage';
        inp.dataset.syncField = field;
        const onNum = () => {
          const v = Number.isFinite(inp.valueAsNumber) ? inp.valueAsNumber : Number(inp.value);
          if (!Number.isFinite(v)) return;
          bsSync.update('mirage', draft => { draft[field] = v; }, ORIGIN);
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        inp.addEventListener('input', onNum);
        inp.addEventListener('change', onNum);
        wrap.append(lbl, inp);
        return wrap;
      };

      const toggles = document.createElement('div');
      toggles.className = 'lg-mirror-toggles';
      toggles.append(
        mkChk('enabled', mt.enabled || 'Restore Mirage encounter in maps'),
        mkChk('guaranteeOnMaps', mt.guaranteeOnMaps || '100% guarantee on maps'),
        mkChk('enableExtendedWishes', mt.enableExtendedWishes || 'Wishes 2.0 (49 canonical wishes)'),
        mkChk('enableSpecialEncounters', mt.enableSpecialEncounters || 'Special encounters (Nameless Seer & Reflecting Mist)'),
        mkChk('allowEncounterOnlyJewels', mt.allowEncounterOnlyJewels),
        mkChk('enableFaridunDaemon', mt.enableFaridunDaemon || 'Astral Daemon map boss'),
        mkChk('enableWishCoins', mt.enableWishCoins || 'Enable 5 CurrencyWish* coins')
      );

      const grid = document.createElement('div');
      grid.className = 'lg-mirror-grid cols-3';
      grid.append(
        mkNum('baseChancePct', mt.baseChancePct || 'Map spawn chance, %', 0, 100, 1),
        mkNum('minAreaLevel', mt.minAreaLevel || 'Min map area level', 1, 100, 1),
        mkNum('wishChoicesCount', mt.wishChoicesCount || 'Wish choices (1-5)', 1, 5, 1),
        mkNum('sigilWeightBonusPct', mt.sigilWeightBonusPct || 'Djinn sigil bonus (0-300%)', 0, 300, 5),
        mkNum('ridanBossChancePct', mt.ridanBossChancePct || 'Ridan miniboss chance, %', 0, 100, 5),
        mkNum('astralChainCount', mt.astralChainCount || 'Astral chains (1-3)', 1, 3, 1),
        mkNum('zarokhAnomaliesCount', mt.zarokhAnomaliesCount || 'Zarokh anomalies (0-30)', 0, 30, 1),
        mkNum('zarokhCacheChancePct', mt.zarokhCacheChancePct || 'Zarokh cache chance, %', 0, 100, 5),
        mkNum('blackBaryaDropChancePct', mt.blackBaryaChance || 'The Black Barya chance, %', 0, 100, 1),
        mkNum('rewardMultiplier', mt.rewardMultiplier || 'Reward multiplier (x)', 0.1, 10, 0.1),
        mkNum('afarudUniqueDropMultiplier', mt.afarudUniqueMult || 'Afarud/Maraketh uniques (x)', 0, 10, 0.1)
      );

      card.append(head, sub, toggles, grid);
      host.replaceChildren(card);
    }, tokenCheck);
  }

  // ---- 10. Valdo's Maps Mirror (Tab 1 of Valdo card, bsSync domain 'gamba.valdo') ----
  function renderValdoMirror(host, tokenCheck) {
    const ht = HT();
    const gt = typeof T === 'function' ? T() : {};
    ensureAndRender(host, 'gamba.valdo', () => {
      const d = bsSync.get('gamba.valdo')?.getDraft?.();
      if (!d) return;
      const dis = d.enabled ? '' : 'disabled';
      const foils = [0, 7, 8, 9, 10, 11, 12];
      host.innerHTML = `<div class="card lg-mirror-card lg-valdo-mirror">
        <div class="lg-mirror-head">
          <div class="lg-mirror-title-row">
            <h4>${esc(ht.valdoMirrorTitle)}</h4>
            <span class="lg-sync-pill">${esc(ht.syncedBadge)}</span>
          </div>
          <button type="button" class="btn-sm" data-lg-jump="gamba-valdo">${esc(ht.openGambaValdo)}</button>
        </div>
        <div class="lg-rule-hint">${esc(ht.valdoMirrorSub)}</div>
        <div class="lg-mirror-toggles">
          <label class="chk-label">
            <input type="checkbox" class="bs-toggle" data-sync-domain="gamba.valdo" data-sync-field="enabled" ${d.enabled ? 'checked' : ''}>
            <span>${esc(gt.gValdoEnabled || "Enable Valdo's Puzzle Box overrides")}</span>
          </label>
          <label class="chk-label">
            <input type="checkbox" class="bs-toggle" data-sync-domain="gamba.valdo" data-sync-field="useLootWeights" ${d.useLootWeights ? 'checked' : ''} ${dis}>
            <span>${esc(gt.gValdoUseLoot || 'Use Loot unique weights')}</span>
          </label>
        </div>
        <div class="lg-mirror-subbox" data-lg-valdo-body="1">
          <h5>${esc(gt.gValdoMapRules || 'Map Generation Rules')}</h5>
          <div class="lg-mirror-grid cols-4">
            <div class="lg-mirror-field">
              <label>${esc(gt.gValdoModsMin || 'Min map mods')}</label>
              <input type="number" class="input-sm" min="1" max="10" step="1" value="${d.mapModsMin ?? 4}" data-sync-domain="gamba.valdo" data-sync-field="mapModsMin" ${dis}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(gt.gValdoModsMax || 'Max map mods')}</label>
              <input type="number" class="input-sm" min="1" max="10" step="1" value="${d.mapModsMax ?? 7}" data-sync-domain="gamba.valdo" data-sync-field="mapModsMax" ${dis}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(gt.gValdoVoidPct || 'Void map chance (%)')}</label>
              <input type="number" class="input-sm" min="0" max="100" step="1" value="${d.voidMapChancePct ?? 25}" data-sync-domain="gamba.valdo" data-sync-field="voidMapChancePct" ${dis}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc(gt.gValdoFoil || 'Foil finish')}</label>
              <select class="input-sm" data-sync-domain="gamba.valdo" data-sync-field="foilOverride" ${dis}>
                ${foils.map(f => `<option value="${f}" ${f === Number(d.foilOverride ?? 0) ? 'selected' : ''}>${esc(gt['gValdoFoilOpt' + f] || String(f))}</option>`).join('')}
              </select>
            </div>
          </div>
          <div class="lg-mirror-grid cols-2">
            <div class="lg-mirror-field">
              <label>${esc((gt.gValdoTier || 'Rare rewards') + ' · ≤')}</label>
              <input type="number" class="input-sm" min="0" max="1000" step="any" value="${d.rareRewards?.maxBaseWeight ?? 0.05}" data-sync-domain="gamba.valdo" data-sync-field="rareRewards.maxBaseWeight" ${dis}>
            </div>
            <div class="lg-mirror-field">
              <label>${esc((gt.gValdoTier || 'Rare rewards') + ' · ×')}</label>
              <input type="number" class="input-sm" min="0" max="1000" step="0.1" value="${d.rareRewards?.multiplier ?? 1}" data-sync-domain="gamba.valdo" data-sync-field="rareRewards.multiplier" ${dis}>
            </div>
          </div>
        </div>
      </div>`;

      host.querySelector('[data-lg-jump="gamba-valdo"]')?.addEventListener('click', () => {
        switchTab('gamba');
        if (typeof switchGambaSubTab === 'function') switchGambaSubTab('valdo');
      });
      host.querySelectorAll('[data-sync-domain="gamba.valdo"]').forEach(el => {
        const field = el.dataset.syncField;
        const apply = () => {
          bsSync.update('gamba.valdo', draft => {
            draft.rareRewards = draft.rareRewards || { maxBaseWeight: 0.05, multiplier: 1 };
            if (field === 'enabled') {
              draft.enabled = !!el.checked;
              host.querySelectorAll('[data-lg-valdo-body] input, [data-lg-valdo-body] select, [data-sync-field="useLootWeights"]').forEach(c => {
                c.disabled = !el.checked;
              });
            } else if (field === 'useLootWeights') {
              draft.useLootWeights = !!el.checked;
            } else if (field.startsWith('rareRewards.')) {
              const k = field.slice('rareRewards.'.length);
              const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
              if (Number.isFinite(v)) draft.rareRewards[k] = v;
            } else {
              const v = Number(el.value);
              if (Number.isFinite(v)) draft[field] = v;
            }
          }, ORIGIN);
          if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
        };
        if (el.type === 'checkbox' || el.tagName === 'SELECT') el.onchange = apply;
        else { el.oninput = apply; el.onchange = apply; }
      });
    }, tokenCheck);
  }

  async function resetCardLinkedDomains(groupId) {
    if (typeof bsSync === 'undefined') return;
    const spec = getCardSpec(groupId);
    if (groupId === 'breach' && bsSync.get('trees.breach')?.isLoaded?.()) {
      const branches = bsSync.get('trees.breach').getBranches?.() || [];
      bsSync.update('trees.breach', d => {
        for (const b of branches) d.branchPointCaps[b.index] = b.vanillaCap;
        d.globalNodePowerMultiplier = 1;
        d.rewardTuning = { enabled: false, rareMinAffixes: 0, rareMaxAffixTier: 0, extraDivineRerolls: 0, rareToUniqueUpgradeChancePct: 0, foulbornChanceOverridePct: -1 };
      }, ORIGIN);
    }
    if (groupId === 'wildwood' && bsSync.get('affliction')?.isLoaded?.() && typeof AFF_DEFAULTS !== 'undefined') {
      bsSync.update('affliction', d => { Object.assign(d, AFF_DEFAULTS); }, ORIGIN);
    }
    if (groupId === 'harvest' && bsSync.get('crafting')?.isLoaded?.()) {
      bsSync.update('crafting', d => {
        d.classicHarvest = { enabled: false, enableAugment: true, enableRemove: true, enableRemoveAdd: true, enableKeepPrefixesSuffixes: true, allowInfluencedItems: false, costMultiplier: 1, respectMetamods: true };
      }, ORIGIN);
    }
    if (groupId === 'delve' && bsSync.get('crafting')?.isLoaded?.()) {
      bsSync.update('crafting', d => {
        if (d.pools) d.pools.delveWeightMultiplier = 1;
      }, ORIGIN);
    }
    if (groupId === 'synthesis' && bsSync.get('crafting')?.isLoaded?.()) {
      bsSync.update('crafting', d => {
        d.synthesis = {
          enabled: false, minAreaLevel: 68, allowOnUniques: false, uniqueChancePct: 1,
          keepRegularAffixes: true, allowSynthRerollCommand: true,
          rerollCurrencyId: 'Metadata/Items/Currency/CurrencyRerollRare', rerollCurrencyCost: 5,
          sources: { normalMobPct: 0.05, magicMobPct: 0.15, rareMobPct: 0.6, uniqueMobPct: 2, mapBossPct: 5, synthesisBossPct: 100, chestPct: 0.25, strongboxPct: 1.5 },
          weight1Implicit: 70, weight2Implicits: 25, weight3Implicits: 5,
          injectedMods: [], poolOverrides: []
        };
      }, ORIGIN);
    }
    if (groupId === 'labyrinth' && bsSync.get('lab_orb')?.isLoaded?.() && typeof LAB_ORB_DEFAULTS !== 'undefined') {
      bsSync.update('lab_orb', d => { Object.assign(d, LAB_ORB_DEFAULTS); }, ORIGIN);
    }
    if (groupId === 'cadiro' && bsSync.get('cadiro')?.isLoaded?.() && typeof CF_DEFAULTS !== 'undefined') {
      bsSync.update('cadiro', d => { Object.assign(d, structuredClone(CF_DEFAULTS)); }, ORIGIN);
    }
    if (groupId === 'faridun' && bsSync.get('mirage')?.isLoaded?.() && typeof MIRAGE_DEFAULTS !== 'undefined') {
      bsSync.update('mirage', d => { Object.assign(d, structuredClone(MIRAGE_DEFAULTS)); }, ORIGIN);
    }
    if (groupId === 'valdo' && bsSync.get('gamba.valdo')?.isLoaded?.() && typeof GAMBA_VALDO_DEFAULTS !== 'undefined') {
      bsSync.update('gamba.valdo', d => { Object.assign(d, structuredClone(GAMBA_VALDO_DEFAULTS)); }, ORIGIN);
    }
    const modByGroup = { global_maps: 'Game', settlers: 'Settlers', wildwood: 'Wildwood', shrine: 'Shrines' };
    if (modByGroup[groupId] && bsSync.get('v14.modules')?.resetModuleDraftToBase) {
      bsSync.get('v14.modules').resetModuleDraftToBase(modByGroup[groupId]);
    }
    if (groupId === 'delirium' && bsSync.get('v14.waves')?.isLoaded?.()) {
      bsSync.get('v14.waves').resetDraftToDefault?.();
    }
    if (groupId === 'sanctum' && bsSync.get('v14.sanctum')?.isLoaded?.()) {
      bsSync.get('v14.sanctum').resetDraftToDefault?.();
    }
    if (groupId === 'global_maps' && bsSync.get('v14.kirac')?.isLoaded?.()) {
      bsSync.get('v14.kirac').resetDraftToDefault?.();
    }
    if (groupId === 'shrine' && bsSync.get('v14.shrines')?.isLoaded?.()) {
      bsSync.get('v14.shrines').resetDraftToDefault?.();
    }
    if (groupId === 'tempest' && bsSync.get('v14.tempest')?.isLoaded?.()) {
      bsSync.get('v14.tempest').resetDraftToDefault?.();
    }
    if (groupId === 'mercenary' && bsSync.get('v14.mercenaries')?.isLoaded?.()) {
      bsSync.get('v14.mercenaries').resetDraftToDefault?.();
    }
    if (ENCOUNTER_LEAGUE_SET.has(groupId) && bsSync.get('v14.encounters')?.isLoaded?.()) {
      bsSync.get('v14.encounters').resetLeagueDraftToDefault?.(groupId);
    }
    if (spec.diffKey && bsSync.get('difficulty')?.isLoaded?.()) {
      bsSync.update('difficulty', d => {
        if (d.leagueMechanics) delete d.leagueMechanics[spec.diffKey];
      }, ORIGIN);
    }
  }

  return {
    getVirtualGroups,
    getCardSpec,
    getCardDomains,
    countCardActiveEdits,
    hasCardDraft,
    countInnerTabActive,
    searchMirrorEntries,
    renderRelatedBar,
    wireRelatedBar,
    renderBreachTreeMirror,
    unmountEmbeddedBreachTree,
    ensureEmbeddedBreachTreeMounted,
    syncBreachTreeMirrorInPlace,
    renderWildwoodSpawnBlock,
    renderAfflictionMirror,
    renderClassicHarvestMirror,
    renderDelvePoolsMirror,
    renderDifficultyMirror,
    renderSynthesisMirror,
    renderLabOrbMirror,
    renderCadiroMirror,
    renderMirageStatusBanner,
    renderMirageMirror,
    renderValdoMirror,
    resetCardLinkedDomains,
    ORIGIN
  };
})();

if (typeof window !== 'undefined') window.leaguesHubMirrors = leaguesHubMirrors;
