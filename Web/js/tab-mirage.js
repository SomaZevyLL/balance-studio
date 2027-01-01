const MIRAGE_I18N = {
  ru: {
    title: "Мираж Фаридун",
    sub: 'Полный цикл энкаунтера Миража на картах Атласа: Варашта и Желания 2.0 (49 желаний), 3 сигила Джиннов (Келари/Навира/Ружан), Nameless Seer, Reflecting Mist, минибосс Ridan, Астральные цепи, The Black Barya (Saresh) и 5 монет CurrencyWish*. Команды: /saresh (/barya), /bs_mirage.',
    refresh: 'Обновить',
    reset: 'Сбросить',
    save: 'Сохранить',
    on: 'Включено',
    off: 'Выключено',
    onGuaranteed: 'Включено (100% на картах)',
    saved: 'Настройки Миража сохранены!',
    resetOk: 'Настройки Миража сброшены в нейтральный старт.',
    confirmRefresh: 'Загрузить сохранённый Мираж и заменить общий черновик в обеих вкладках?',
    confirmReset: 'Сбросить все настройки «Восстановленный Мираж (Faridun)» в значения по умолчанию и выключить модуль?',
    spawnCardTitle: 'Спавн на картах и Вход в Мираж',
    enabled: 'Восстановить энкаунтер Миража на картах',
    enabledHint: 'Нейтральный старт: при выключенном модуле хуки выходят мгновенно (O(1)), не влияя на карты. Внутри уже воссозданного Миража рекурсивный спавн всегда запрещён.',
    baseChancePct: 'Шанс появления на картах Атласа, %',
    minAreaLevel: 'Мин. уровень карты (1–100)',
    guaranteeOnMaps: '100% гарантия появления на обычных картах (для быстрого теста/фарма)',
    wishChoicesCount: "Число вариантов (1–5). При 1–2 выбор в чате, при 3–5 окно показывает первые три. Все доступны по /bs_mirage N.",
    astralChainCount: 'Астральных цепей внутри Миража (1–3)',
    zarokhAnomaliesCount: 'Аномалий Зароха в Мираже (0–30)',
    zarokhCacheChancePct: 'Шанс тайника Джинна с аномалии Зароха, %',
    enableExtendedWishes: 'Желания 2.0: расширенный пул (49 каноничных желаний вместо 15 базовых)',
    sigilWeightBonusPct: "Бонус веса при совпадении сигилов, % (эффект получает половину)",
    enableSpecialEncounters: 'Спец-энкаунтеры желаний: Nameless Seer и Reflecting Mist',
    allowEncounterOnlyJewels: 'Разрешить самоцветы из особых встреч для Eminence и Trinkets (обход ограничения источника)',
    ridanBossChancePct: "Шанс обычного Ridan на последней цепи, % (Rust гарантирует усиленного)",
    enableFaridunDaemon: "Астральный демон у штатного босса карты (без усиления Ridan)",
    applyFaridunLeagueVariants: 'Применять PR #2440 вариации лиг Фаридун внутри копии Миража',
    rewardsCardTitle: 'Награды, The Black Barya (Saresh) и Монеты желаний',
    rewardsCardHint: "В тайниках R меняет число попыток. Ключи и награды желаний исключены из копирования. До 64 дополнительных записей на тайник и 256 на встречу, затем слияние совместимой обычной валюты.",
    blackBaryaChance: "The Black Barya, базовый шанс за босса и главный тайник, %",
    rewardMultiplier: "R — попытки тайников, отдельные шансы или размеры наград, ×",
    wishCoinsMult: 'Множитель дропа 5 монет CurrencyWish* (×)',
    djinnVaalMult: 'Множитель дропа Djinn-Touched Vaal Orb (×)',
    harvestSeedMult: 'Множитель дропа Crystallised Rancour (×)',
    astrolabeMult: 'Множитель дропа Астролябий (11 шт., ×)',
    afarudUniqueMult: 'Множитель дропа 10 уников Afarud / Maraketh (×)',
    enableWishCoins: 'Включить обработчик 5 монет CurrencyWish* (ПКМ → ЛКМ)',
    minGemLevelForWishCoin: 'Мин. уровень активного камня для монет поддержки (1–20)',
    kpiWishes: "Каталог / разрешено / на мин. уровне",
    kpiPairs: 'Пар Afarud ↔ Maraketh',
    kpiAstrolabes: 'Астролябий',
    kpiBarya: 'Ключ Saresh',
    availYes: 'Готов',
    availNo: 'Нет в каталоге',
    infoTitle: 'Как работает восстановленный энкаунтер (честная заметка)',
    infoLine1: "После убийства стражей Варашта предлагает доступные желания. Сигил желания заменяет сигил встречи, если он указан. При совпадении меняется вес и усиливаются масштабируемые эффекты.",
    infoLine2: "Цепь с тремя якорями открывает тайник. На последней цепи бонус желания получает только первый из трёх тайников. Отдельные тайники могут появиться у аномалий.",
    infoLine3: "Nameless Seer дарит один уникальный предмет. Reflecting Mist даёт выбор отражения или сферу. При отказе размещения награда сохраняется за персонажем. Только Rust гарантирует усиленного Ridan.",
    infoLine4: "Для возврата используйте навык возврата или /bs_mirage leave. The Black Barya открывает Saresh через /saresh. Запреты выпадения и доступность предметов действуют после генерации.",
    wishesTitle: "Каталог желаний",
    thWishName: 'Желание',
    thWishSigil: 'Сигил Джинна',
    sigilNone: 'Особое',
    thWishFamily: 'Семейство',
    wishMap: 'Вся карта',
    wishCache: 'Тайник джинна',
    wishUnavailable: 'Нет строки или веса',
    extendedOff: 'Расширенный пул выключен',
    specialOff: 'Спецвстречи выключены',
    wishAt: 'Доступно на ур.',
    wishFrom: 'С ур.',
    thWishEffect: 'Игровой эффект в Мираже',
    pairsTitle: 'Пары конвертации монет Coin of Restoration / Coin of Desecration',
    thAfarud: 'Афаруд-уник (Coin of Restoration →)',
    thMaraketh: 'Маракет-уник (Coin of Desecration →)',
    thBaseType: 'Базовый тип',
    openLeaguesHub: "К лигам ↗",
    forecast: "Прогноз по черновику",
    chance: "На картах",
    wishes: "Желания",
    rewards: "Награды",
    visit: "Мираж на портале",
    all: "Все поля",
    spawn: "Появление",
    wishGroup: "Желания",
    how: "Как работают желания",
    filters: "Группы параметров",
    spawnHeading: "Появление на картах",
    wishHeading: "Желания и встречи",
    guaranteeNote: "Гарантия заменяет обычный шанс на 100%. Введённое значение сохранено.",
    offNote: "Когда Мираж выключен, шанс на карте равен нулю.",
    onShort: "Вкл.",
    offShort: "Выкл.",
    onlyEligible: "Доступные на мин. уровне",
    searchWishes: "Желание, сигил или эффект",
    noWishes: "Подходящих желаний нет",
    resetQuery: "Очистить фильтры",
    badField: "Введите число в указанном диапазоне",
    shortEnabled: "Включить Мираж",
    shortBaseChancePct: "Шанс появления",
    shortMinAreaLevel: "Мин. уровень области",
    shortGuaranteeOnMaps: "На каждой карте",
    shortAstralChainCount: "Астральные цепи",
    shortZarokhAnomaliesCount: "Аномалии Зароха",
    shortZarokhCacheChancePct: "Шанс тайника Джинна",
    shortEnableExtendedWishes: "Расширенный пул желаний",
    shortWishChoicesCount: "Вариантов на выбор",
    shortApplyLeagueVariants: "Варианты лиг Фаридун",
    shortSigilWeightBonusPct: "Вес при совпадении сигила",
    shortRidanBossChancePct: "Шанс появления Ридана",
    shortEnableSpecialEncounters: "Особые встречи",
    shortEncounterJewels: "Самоцветы особых встреч",
    shortEnableFaridunDaemon: "Астральный демон",
    shortRewardMultiplier: "Множитель наград",
    shortBlackBaryaChance: "Шанс The Black Barya",
    shortEnableWishCoins: "Монеты желаний",
    shortWishCoinsMult: "Множитель монет",
    shortMinGemLevel: "Мин. уровень камня",
    shortDjinnVaalMult: "Сферы джинна",
    shortHarvestSeedMult: "Crystallised Rancour",
    shortAstrolabeMult: "Астролябии",
    shortAfarudUniqueMult: "Уники Афаруд и Маракет",
  },
  en: {
    title: "Faridun Mirage",
    sub: 'Full Mirage map encounter loop: Varashta & Wishes 2.0 (49 wishes), 3 Djinn Sigils (Kelari/Navira/Ruzhan), Nameless Seer, Reflecting Mist, miniboss Ridan, Astral Chains, The Black Barya (Saresh), and 5 CurrencyWish* coins. Commands: /saresh (/barya), /bs_mirage.',
    refresh: 'Refresh',
    reset: 'Reset',
    save: 'Save',
    on: 'Enabled',
    off: 'Disabled',
    onGuaranteed: 'Enabled (100% on maps)',
    saved: 'Restored Mirage settings saved!',
    resetOk: 'Restored Mirage settings reset to neutral defaults.',
    confirmRefresh: 'Reload saved Mirage settings and replace the shared draft on both tabs?',
    confirmReset: 'Reset all Restored Mirage (Faridun) settings to defaults and disable the module?',
    spawnCardTitle: 'Map Spawn & Mirage Entry',
    enabled: 'Restore Mirage encounter in Atlas maps',
    enabledHint: 'Neutral default: when disabled, hooks exit immediately in O(1) with zero map impact. Recursive spawn inside an already-recreated Mirage is always blocked.',
    baseChancePct: 'Atlas map spawn chance, %',
    minAreaLevel: 'Min map area level (1-100)',
    guaranteeOnMaps: '100% guarantee on regular Atlas maps (fast testing / farming)',
    wishChoicesCount: "Wishes offered (1–5). Use chat for 1–2. For 3–5 the window shows the first three. All choices are available via /bs_mirage N.",
    astralChainCount: 'Astral Chains inside Mirage (1-3)',
    zarokhAnomaliesCount: 'Zarokh Anomalies in Mirage (0-30)',
    zarokhCacheChancePct: 'Zarokh Anomaly Djinn Cache chance, %',
    enableExtendedWishes: 'Wishes 2.0: full canonical pool (49 wishes instead of 15 classic)',
    sigilWeightBonusPct: "Matching sigil weight bonus, % (half for scalable effects)",
    enableSpecialEncounters: 'Wish special encounters: Nameless Seer & Reflecting Mist',
    allowEncounterOnlyJewels: 'Allow encounter-only Jewels for Eminence and Trinkets (overrides source restriction)',
    ridanBossChancePct: "Normal Ridan chance on last chain, % (Rust guarantees empowered Ridan)",
    enableFaridunDaemon: "Astral Daemon on the authored map boss (does not empower Ridan)",
    applyFaridunLeagueVariants: 'Apply PR #2440 Faridun league variants inside recreated Mirage',
    rewardsCardTitle: 'Rewards, The Black Barya (Saresh) & Wish Coins',
    rewardsCardHint: "R scales cache attempts. Keys and wish rewards are excluded from copying. Up to 64 extra entries per cache and 256 per encounter, then compatible ordinary currency is merged.",
    blackBaryaChance: "The Black Barya, base chance per eligible boss and main cache, %",
    rewardMultiplier: "R — cache attempts, individual chances or reward amounts, ×",
    wishCoinsMult: '5 CurrencyWish* coins drop multiplier (x)',
    djinnVaalMult: 'Djinn-Touched Vaal Orb drop multiplier (x)',
    harvestSeedMult: 'Crystallised Rancour drop multiplier (x)',
    astrolabeMult: 'Astrolabes drop multiplier (11 types, x)',
    afarudUniqueMult: '10 Afarud / Maraketh uniques drop multiplier (x)',
    enableWishCoins: 'Enable 5 CurrencyWish* coin handler (right-click -> left-click)',
    minGemLevelForWishCoin: 'Min active Skill Gem level for Support Wish Coins (1-20)',
    kpiWishes: "Catalog / enabled pool / at min level",
    kpiPairs: 'Afarud <-> Maraketh Pairs',
    kpiAstrolabes: 'Astrolabes',
    kpiBarya: 'Saresh Key',
    availYes: 'Ready',
    availNo: 'Missing',
    infoTitle: 'How the restored encounter works (honest notes)',
    infoLine1: "After the guards die, Varashta offers eligible wishes. A wish sigil overrides the encounter sigil when present. A match increases weight and scales supported effects.",
    infoLine2: "A chain with three anchors opens a cache. Only the first of three caches on the last chain receives the wish bonus. Anomalies may spawn separate caches.",
    infoLine3: "Nameless Seer gives one Unique. Reflecting Mist offers a reflection or currency. A failed placement reserves the reward for the character. Only Rust guarantees empowered Ridan.",
    infoLine4: "Return via the granted skill or /bs_mirage leave. Use The Black Barya with /saresh. Drop restrictions and item availability apply after generation.",
    wishesTitle: "Wish catalogue",
    thWishName: 'Wish',
    thWishSigil: 'Djinn Sigil',
    sigilNone: 'Special',
    thWishFamily: 'Family',
    wishMap: 'Whole map',
    wishCache: 'Djinn cache',
    wishUnavailable: 'Missing row or weight',
    extendedOff: 'Extended pool off',
    specialOff: 'Special encounters off',
    wishAt: 'Eligible at level',
    wishFrom: 'From level',
    thWishEffect: 'Actual Mirage Effect',
    pairsTitle: 'Coin of Restoration / Coin of Desecration Unique Pairs',
    thAfarud: 'Afarud Unique (Coin of Restoration ->)',
    thMaraketh: 'Maraketh Unique (Coin of Desecration ->)',
    thBaseType: 'Base Type',
    openLeaguesHub: "Leagues ↗",
    forecast: "Draft forecast",
    chance: "Map chance",
    wishes: "Wishes",
    rewards: "Rewards",
    visit: "View Mirage on the portal",
    all: "All fields",
    spawn: "Spawning",
    wishGroup: "Wishes",
    how: "How wishes work",
    filters: "Setting groups",
    spawnHeading: "Map encounters",
    wishHeading: "Wishes & encounters",
    guaranteeNote: "Guaranteed encounters use a 100% chance. Your base value is preserved.",
    offNote: "Map chance is zero while Mirage is off.",
    onShort: "On",
    offShort: "Off",
    onlyEligible: "Eligible at minimum level",
    searchWishes: "Wish, sigil or effect",
    noWishes: "No matching wishes",
    resetQuery: "Clear filters",
    badField: "Enter a number in the indicated range",
    shortEnabled: "Enable Mirage",
    shortBaseChancePct: "Spawn chance",
    shortMinAreaLevel: "Min. area level",
    shortGuaranteeOnMaps: "Guarantee on every map",
    shortAstralChainCount: "Astral chains",
    shortZarokhAnomaliesCount: "Zarokh anomalies",
    shortZarokhCacheChancePct: "Djinn cache chance",
    shortEnableExtendedWishes: "Extended wish pool",
    shortWishChoicesCount: "Wish choices",
    shortApplyLeagueVariants: "Faridun league variants",
    shortSigilWeightBonusPct: "Matching sigil bonus",
    shortRidanBossChancePct: "Ridan encounter chance",
    shortEnableSpecialEncounters: "Special encounters",
    shortEncounterJewels: "Encounter-only jewels",
    shortEnableFaridunDaemon: "Astral daemon",
    shortRewardMultiplier: "Reward multiplier",
    shortBlackBaryaChance: "The Black Barya chance",
    shortEnableWishCoins: "Wish coins",
    shortWishCoinsMult: "Coin multiplier",
    shortMinGemLevel: "Min. gem level",
    shortDjinnVaalMult: "Djinn Vaal orbs",
    shortHarvestSeedMult: "Crystallised Rancour",
    shortAstrolabeMult: "Astrolabes",
    shortAfarudUniqueMult: "Afarud & Maraketh uniques",
  },
};
window.MIRAGE_I18N = MIRAGE_I18N;

const MIRAGE_DEFAULTS = {
  enabled: false,
  baseChancePct: 12,
  minAreaLevel: 68,
  guaranteeOnMaps: false,
  wishChoicesCount: 3,
  enableFaridunDaemon: true,
  astralChainCount: 2,
  rewardMultiplier: 1,
  applyFaridunLeagueVariants: true,
  blackBaryaDropChancePct: 15,
  wishCoinsDropMultiplier: 1,
  djinnVaalOrbDropMultiplier: 1,
  harvestSeedDropMultiplier: 1,
  astrolabeDropMultiplier: 1,
  enableWishCoins: true,
  minGemLevelForWishCoin: 1,
  zarokhAnomaliesCount: 8,
  zarokhCacheChancePct: 50,
  afarudUniqueDropMultiplier: 1,
  enableExtendedWishes: true,
  sigilWeightBonusPct: 50,
  enableSpecialEncounters: true,
  allowEncounterOnlyJewels: false,
  ridanBossChancePct: 100,
};

let mirageData = null;
let mirageLoaded = false;
let mirageSaved = null;
let mirageDraft = null;
let mirageBusy = false;
let mirageRequest = 0;
let mirageWired = false;

function mrT() {
  return MIRAGE_I18N[lang] || MIRAGE_I18N.ru;
}

function mrClamp(raw, fallback, min, max) {
  const n = Number(raw);
  return Number.isFinite(n) ? Math.max(min, Math.min(max, n)) : fallback;
}

function normalizeMirageConfig(raw) {
  const src = raw || {};
  return {
    enabled: !!src.enabled,
    baseChancePct: mrClamp(src.baseChancePct, MIRAGE_DEFAULTS.baseChancePct, 0, 100),
    minAreaLevel: Math.round(mrClamp(src.minAreaLevel, MIRAGE_DEFAULTS.minAreaLevel, 1, 100)),
    guaranteeOnMaps: !!src.guaranteeOnMaps,
    wishChoicesCount: Math.round(mrClamp(src.wishChoicesCount, MIRAGE_DEFAULTS.wishChoicesCount, 1, 5)),
    enableFaridunDaemon: src.enableFaridunDaemon !== undefined ? !!src.enableFaridunDaemon : MIRAGE_DEFAULTS.enableFaridunDaemon,
    astralChainCount: Math.round(mrClamp(src.astralChainCount, MIRAGE_DEFAULTS.astralChainCount, 1, 3)),
    rewardMultiplier: mrClamp(src.rewardMultiplier, MIRAGE_DEFAULTS.rewardMultiplier, 0.1, 10),
    applyFaridunLeagueVariants: src.applyFaridunLeagueVariants !== undefined ? !!src.applyFaridunLeagueVariants : MIRAGE_DEFAULTS.applyFaridunLeagueVariants,
    blackBaryaDropChancePct: mrClamp(src.blackBaryaDropChancePct, MIRAGE_DEFAULTS.blackBaryaDropChancePct, 0, 100),
    wishCoinsDropMultiplier: mrClamp(src.wishCoinsDropMultiplier, MIRAGE_DEFAULTS.wishCoinsDropMultiplier, 0, 10),
    djinnVaalOrbDropMultiplier: mrClamp(src.djinnVaalOrbDropMultiplier, MIRAGE_DEFAULTS.djinnVaalOrbDropMultiplier, 0, 10),
    harvestSeedDropMultiplier: mrClamp(src.harvestSeedDropMultiplier, MIRAGE_DEFAULTS.harvestSeedDropMultiplier, 0, 10),
    astrolabeDropMultiplier: mrClamp(src.astrolabeDropMultiplier, MIRAGE_DEFAULTS.astrolabeDropMultiplier, 0, 10),
    enableWishCoins: src.enableWishCoins !== undefined ? !!src.enableWishCoins : MIRAGE_DEFAULTS.enableWishCoins,
    minGemLevelForWishCoin: Math.round(mrClamp(src.minGemLevelForWishCoin, MIRAGE_DEFAULTS.minGemLevelForWishCoin, 1, 20)),
    zarokhAnomaliesCount: Math.round(mrClamp(src.zarokhAnomaliesCount, MIRAGE_DEFAULTS.zarokhAnomaliesCount, 0, 30)),
    zarokhCacheChancePct: mrClamp(src.zarokhCacheChancePct, MIRAGE_DEFAULTS.zarokhCacheChancePct, 0, 100),
    afarudUniqueDropMultiplier: mrClamp(src.afarudUniqueDropMultiplier, MIRAGE_DEFAULTS.afarudUniqueDropMultiplier, 0, 10),
    enableExtendedWishes: src.enableExtendedWishes !== undefined ? !!src.enableExtendedWishes : MIRAGE_DEFAULTS.enableExtendedWishes,
    sigilWeightBonusPct: mrClamp(src.sigilWeightBonusPct, MIRAGE_DEFAULTS.sigilWeightBonusPct, 0, 300),
    enableSpecialEncounters: src.enableSpecialEncounters !== undefined ? !!src.enableSpecialEncounters : MIRAGE_DEFAULTS.enableSpecialEncounters,
    allowEncounterOnlyJewels: src.allowEncounterOnlyJewels === true,
    ridanBossChancePct: mrClamp(src.ridanBossChancePct, MIRAGE_DEFAULTS.ridanBossChancePct, 0, 100),
  };
}

function readMirageConfig() {
  const root = $('panelMirage');
  if (!root) return structuredClone(mirageDraft || MIRAGE_DEFAULTS);
  return normalizeMirageConfig({
    enabled: !!$('mirageEnabled')?.checked,
    baseChancePct: $('mirageBaseChancePct')?.value,
    minAreaLevel: $('mirageMinAreaLevel')?.value,
    guaranteeOnMaps: !!$('mirageGuaranteeOnMaps')?.checked,
    wishChoicesCount: $('mirageWishChoicesCount')?.value,
    enableFaridunDaemon: !!$('mirageEnableFaridunDaemon')?.checked,
    astralChainCount: $('mirageAstralChainCount')?.value,
    rewardMultiplier: $('mirageRewardMultiplier')?.value,
    applyFaridunLeagueVariants: !!$('mirageApplyLeagueVariants')?.checked,
    blackBaryaDropChancePct: $('mirageBlackBaryaChance')?.value,
    wishCoinsDropMultiplier: $('mirageWishCoinsMult')?.value,
    djinnVaalOrbDropMultiplier: $('mirageDjinnVaalMult')?.value,
    harvestSeedDropMultiplier: $('mirageHarvestSeedMult')?.value,
    astrolabeDropMultiplier: $('mirageAstrolabeMult')?.value,
    enableWishCoins: !!$('mirageEnableWishCoins')?.checked,
    minGemLevelForWishCoin: $('mirageMinGemLevel')?.value,
    zarokhAnomaliesCount: $('mirageZarokhAnomaliesCount')?.value,
    zarokhCacheChancePct: $('mirageZarokhCacheChancePct')?.value,
    afarudUniqueDropMultiplier: $('mirageAfarudUniqueMult')?.value,
    enableExtendedWishes: !!$('mirageEnableExtendedWishes')?.checked,
    sigilWeightBonusPct: $('mirageSigilWeightBonusPct')?.value,
    enableSpecialEncounters: !!$('mirageEnableSpecialEncounters')?.checked,
    allowEncounterOnlyJewels: !!$('mirageEncounterJewels')?.checked,
    ridanBossChancePct: $('mirageRidanBossChancePct')?.value,
  });
}

function syncMirageDraftFromDom() {
  mirageDraft = readMirageConfig();
  updateMirageStatusBadge();
  return mirageDraft;
}

function mirageDirtyCount() {
  if (!mirageLoaded || !mirageSaved || !mirageDraft) return 0;
  return typeof bsSync !== 'undefined'
    ? bsSync.countDiffs(mirageSaved, mirageDraft)
    : (JSON.stringify(mirageSaved) === JSON.stringify(mirageDraft) ? 0 : 1);
}

function countMirageActive() {
  const d = mirageDraft || mirageSaved;
  if (!d || !d.enabled) return 0;
  let n = 1;
  if (d.guaranteeOnMaps) n++;
  if (d.enableWishCoins) n++;
  if (Number(d.zarokhAnomaliesCount) !== MIRAGE_DEFAULTS.zarokhAnomaliesCount) n++;
  if (Math.abs(Number(d.zarokhCacheChancePct) - MIRAGE_DEFAULTS.zarokhCacheChancePct) > 1e-6) n++;
  if (Math.abs(Number(d.afarudUniqueDropMultiplier) - MIRAGE_DEFAULTS.afarudUniqueDropMultiplier) > 1e-6) n++;
  if (!!d.enableExtendedWishes !== MIRAGE_DEFAULTS.enableExtendedWishes) n++;
  if (Math.abs(Number(d.sigilWeightBonusPct) - MIRAGE_DEFAULTS.sigilWeightBonusPct) > 1e-6) n++;
  if (!!d.enableSpecialEncounters !== MIRAGE_DEFAULTS.enableSpecialEncounters) n++;
  if (d.allowEncounterOnlyJewels) n++;
  if (Math.abs(Number(d.ridanBossChancePct) - MIRAGE_DEFAULTS.ridanBossChancePct) > 1e-6) n++;
  return n;
}

function selectMirageGroup(key) {
  const editor = $('mrEditor');
  if (!editor) return;
  editor.dataset.filter = key;
  for (const button of $('mrFilters').querySelectorAll('button'))
    button.setAttribute('aria-pressed', String(button.dataset.mrFilter === key));
  for (const group of editor.querySelectorAll('[data-mr-group]'))
    group.hidden = key !== 'all' && group.dataset.mrGroup !== key;
}

function filterMirageWishes() {
  if (!$('mrSearch') || !$('mrWishesBody')?.rows) return;
  const query = $('mrSearch').value.trim().toLocaleLowerCase();
  const onlyEligible = $('mrEligible').checked;
  const rows = $('mrWishesBody').rows;
  let shown = 0;
  for (const row of rows) {
    row.hidden = (onlyEligible && row.cells[2].classList.contains('muted')) ||
      (!!query && !row.textContent.toLocaleLowerCase().includes(query));
    if (!row.hidden) shown++;
  }
  $('mrVisible').textContent = shown || !rows.length ? shown + ' / ' + rows.length : mrT().noWishes;
  $('mrClear').disabled = !query && !onlyEligible;
}

function mirageControls(d) {
  const editor = $('mrEditor');
  if (!editor) return;
  const t = mrT();
  const fmt = n => Number(n).toLocaleString(lang, { maximumFractionDigits: 4 });
  for (const el of editor.querySelectorAll('input[type=checkbox]')) {
    el.previousElementSibling.textContent = el.checked ? t.onShort : t.offShort;
  }
  for (const el of editor.querySelectorAll('input[type=number]')) {
    const invalid = !el.disabled && !el.validity.valid;
    if (invalid) el.setAttribute('aria-invalid', 'true');
    else el.removeAttribute('aria-invalid');
    const label = $(el.getAttribute('aria-describedby').split(' ')[1]);
    const range = fmt(el.min) + '–' + fmt(el.max) + label.dataset.mrRange;
    const hint = el.id === 'mirageBaseChancePct' && d.guaranteeOnMaps ? t.guaranteeNote : '';
    label.textContent = invalid ? t.badField + ' · ' + range : hint || range;
  }
  if (!mirageLoaded) return;
  const chance = $('mrForecastChance');
  chance.textContent = fmt(d.enabled ? (d.guaranteeOnMaps ? 100 : d.baseChancePct) : 0) + '%';
  chance.title = !d.enabled ? t.offNote : d.guaranteeOnMaps ? t.guaranteeNote : t.baseChancePct;
  $('mrForecastReward').textContent = fmt(d.rewardMultiplier) + '×';
}

function initMirageControls() {
  const editor = $('mrEditor');
  if (!editor) return;
  const root = $('panelMirage');
  for (const host of root.querySelectorAll('[data-mr-token]')) {
    const size = host.closest('.mr-forecast') ? 38 : host.closest('h2') ? 30 : 22;
    host.replaceChildren(window.bsSprites.token(host.dataset.mrToken, size));
  }
  $('mrPortal').append(window.bsSprites.glyph('link', 16));
  for (const button of $('mrFilters').querySelectorAll('button')) {
    button.addEventListener('click', () => selectMirageGroup(button.dataset.mrFilter));
  }
  $('mrSearch').addEventListener('input', filterMirageWishes);
  $('mrEligible').addEventListener('change', filterMirageWishes);
  $('mrClear').addEventListener('click', () => {
    $('mrSearch').value = '';
    $('mrEligible').checked = false;
    filterMirageWishes();
    $('mrSearch').focus();
  });
}

function updateMirageStatusBadge() {
  const st = $('mirageStatus');
  const d = mirageDraft || MIRAGE_DEFAULTS;
  const t = mrT();
  if (st) {
    st.textContent = d.enabled ? (d.guaranteeOnMaps ? t.onGuaranteed : t.on) : t.off;
    st.className = 'mr-status' + (d.enabled ? ' is-on' : ' is-off');
  }
  const dirty = mirageDirtyCount() > 0;
  const nonDefault = JSON.stringify(d) !== JSON.stringify(MIRAGE_DEFAULTS);
  if ($('mirageSave')) $('mirageSave').disabled = !mirageLoaded || !dirty || mirageBusy;
  if ($('mirageReset')) $('mirageReset').disabled = !mirageLoaded || !nonDefault || mirageBusy;
  if ($('mrKpiWishes') && mirageData) updateMiragePreview(d, mirageData);

  const chanceInput = $('mirageBaseChancePct');
  if (chanceInput) chanceInput.disabled = !!d.guaranteeOnMaps;
  const minGemInput = $('mirageMinGemLevel');
  if (minGemInput) minGemInput.disabled = !d.enableWishCoins;
  mirageControls(d);
}

function fillMirageForm(payload) {
  const cfg = normalizeMirageConfig(payload?.config || mirageDraft || MIRAGE_DEFAULTS);
  if ($('mirageEnabled')) $('mirageEnabled').checked = cfg.enabled;
  if ($('mirageBaseChancePct')) $('mirageBaseChancePct').value = String(cfg.baseChancePct);
  if ($('mirageMinAreaLevel')) $('mirageMinAreaLevel').value = String(cfg.minAreaLevel);
  if ($('mirageGuaranteeOnMaps')) $('mirageGuaranteeOnMaps').checked = cfg.guaranteeOnMaps;
  if ($('mirageWishChoicesCount')) $('mirageWishChoicesCount').value = String(cfg.wishChoicesCount);
  if ($('mirageEnableFaridunDaemon')) $('mirageEnableFaridunDaemon').checked = cfg.enableFaridunDaemon;
  if ($('mirageAstralChainCount')) $('mirageAstralChainCount').value = String(cfg.astralChainCount);
  if ($('mirageRewardMultiplier')) $('mirageRewardMultiplier').value = String(cfg.rewardMultiplier);
  if ($('mirageApplyLeagueVariants')) $('mirageApplyLeagueVariants').checked = cfg.applyFaridunLeagueVariants;
  if ($('mirageBlackBaryaChance')) $('mirageBlackBaryaChance').value = String(cfg.blackBaryaDropChancePct);
  if ($('mirageWishCoinsMult')) $('mirageWishCoinsMult').value = String(cfg.wishCoinsDropMultiplier);
  if ($('mirageDjinnVaalMult')) $('mirageDjinnVaalMult').value = String(cfg.djinnVaalOrbDropMultiplier);
  if ($('mirageHarvestSeedMult')) $('mirageHarvestSeedMult').value = String(cfg.harvestSeedDropMultiplier);
  if ($('mirageAstrolabeMult')) $('mirageAstrolabeMult').value = String(cfg.astrolabeDropMultiplier);
  if ($('mirageEnableWishCoins')) $('mirageEnableWishCoins').checked = cfg.enableWishCoins;
  if ($('mirageMinGemLevel')) $('mirageMinGemLevel').value = String(cfg.minGemLevelForWishCoin);
  if ($('mirageZarokhAnomaliesCount')) $('mirageZarokhAnomaliesCount').value = String(cfg.zarokhAnomaliesCount);
  if ($('mirageZarokhCacheChancePct')) $('mirageZarokhCacheChancePct').value = String(cfg.zarokhCacheChancePct);
  if ($('mirageAfarudUniqueMult')) $('mirageAfarudUniqueMult').value = String(cfg.afarudUniqueDropMultiplier);
  if ($('mirageEnableExtendedWishes')) $('mirageEnableExtendedWishes').checked = cfg.enableExtendedWishes;
  if ($('mirageSigilWeightBonusPct')) $('mirageSigilWeightBonusPct').value = String(cfg.sigilWeightBonusPct);
  if ($('mirageEnableSpecialEncounters')) $('mirageEnableSpecialEncounters').checked = cfg.enableSpecialEncounters;
  if ($('mirageEncounterJewels')) $('mirageEncounterJewels').checked = cfg.allowEncounterOnlyJewels;
  if ($('mirageRidanBossChancePct')) $('mirageRidanBossChancePct').value = String(cfg.ridanBossChancePct);

  renderMirageCatalogTables(payload || mirageData);
  updateMirageStatusBadge();
}

function mirageFamilyLabel(w, t) {
  if (w.family === 'FaridunFullMap') return t.wishMap;
  if (w.family === 'JewelCache') return t.wishCache;
  return w.family || '';
}

function updateMiragePreview(d, payload) {
  const t = mrT();
  const ru = lang === 'ru';
  const all = payload?.wishes || [];
  const reason = w => {
    if (!w.eligibleRow) return t.wishUnavailable;
    if (!d.enableExtendedWishes && !w.isClassicCore) return t.extendedOff;
    if (!d.enableSpecialEncounters && w.isSpecial) return t.specialOff;
    return '';
  };
  const pool = all.filter(w => !reason(w));
  const active = pool.filter(w => w.minAreaLevel <= d.minAreaLevel);
  if ($('mrKpiWishes')) $('mrKpiWishes').textContent = [all.length, pool.length, active.length].join(' / ');
  const b = d.sigilWeightBonusPct / 100;
  const n = d.zarokhAnomaliesCount;
  const extra = n * Math.min(2, 1 + b);
  const roundEven = v => v % 1 === 0.5 ? 2 * Math.round((v - 0.5) / 2) : Math.round(v);
  const nearestEven = roundEven(extra);
  const total = Math.min(40, n + nearestEven);
  const fmt = v => Number(v.toFixed(4)).toLocaleString(ru ? 'ru-RU' : 'en-US', { maximumFractionDigits: 4 });
  const weight = fmt(1 + b), resonance = fmt(1 + b / 2), gold = fmt((1 + 5 * (1 + b)) * d.rewardMultiplier);
  const base = fmt(d.blackBaryaDropChancePct), minor = fmt(0.35 * d.blackBaryaDropChancePct);
  if ($('mrBudgetPreview')) $('mrBudgetPreview').textContent = ru
    ? `Вес ×${weight} · резонанс ×${resonance} · Келари, отдельный бросок золота ×${gold} с R · Ружан, ${n} → ${total} аномалий до прибавки желания (всего до 40). The Black Barya — первая подходящая смерть босса ${base}%, главный тайник ${base}%, остальные ${minor}% каждый. R на ключ не влияет.`
    : `Weight ×${weight} · resonance ×${resonance} · Kelari separate Gold roll ×${gold} including R · Ruzhan ${n} → ${total} anomalies before wishes (40 total cap). The Black Barya — first eligible boss ${base}%, main cache ${base}%, other caches ${minor}% each. R does not affect keys.`;
  if ($('mrForecastWishes')) {
    $('mrForecastWishes').textContent = String(pool.length);
    $('mrForecastWishes').title = mrT().kpiWishes + ' · ' + [all.length, pool.length, active.length].join(' / ');
  }
  const rows = $('mrWishesBody')?.rows;
  if (!rows) return;
  all.forEach((w, i) => {
    const cell = rows[i]?.cells[2];
    if (!cell) return;
    const why = reason(w) || (w.minAreaLevel > d.minAreaLevel ? t.wishFrom + ' ' + w.minAreaLevel : '');
    cell.textContent = [mirageFamilyLabel(w, t), why || t.wishAt + ' ' + d.minAreaLevel].join(' · ');
    cell.classList.toggle('muted', !!why);
    const effect = rows[i].cells[3];
    if (effect && w.id === 'MapModWishGoldFind') {
      const points = roundEven(80 * (1 + b / 2));
      effect.textContent = ru ? w.effectRu + ' При совпадении сигила +' + points + ' п.п.'
        : w.effectEn + ' Matching sigil adds ' + points + ' pp in total.';
    }
  });
  filterMirageWishes();
}

function renderMirageCatalogTables(payload) {
  const t = mrT();
  const cat = payload?.catalog || {};
  if ($('mrKpiPairs')) $('mrKpiPairs').textContent = String(cat.conversionPairCount ?? payload?.conversionPairs?.length ?? 0);
  if ($('mrKpiAstrolabes')) $('mrKpiAstrolabes').textContent = String(cat.astrolabeCount ?? 11);
  if ($('mrKpiBarya')) $('mrKpiBarya').textContent = cat.blackBaryaAvailable ? t.availYes : t.availNo;

  const wishBody = $('mrWishesBody');
  if (wishBody && Array.isArray(payload?.wishes)) {
    wishBody.replaceChildren();
    for (const w of payload.wishes) {
      const tr = document.createElement('tr');
      const tdName = document.createElement('td');
      tdName.textContent = lang === 'ru' ? (w.nameRu || w.nameEn) : (w.nameEn || w.id);
      if (window.bsSprites)
        tdName.prepend(window.bsSprites.frame(w.iconArt || w.coinArt, { kind: w.iconArt ? 'mirage' : 'currency', size: 24 }));
      const tdSigil = document.createElement('td');
      tdSigil.textContent = lang === 'ru'
        ? (w.sigilNameRu || t.sigilNone)
        : (w.sigilNameEn || t.sigilNone);
      const tdFam = document.createElement('td');
      tdFam.textContent = mirageFamilyLabel(w, t);
      const tdEff = document.createElement('td');
      tdEff.textContent = lang === 'ru' ? (w.effectRu || w.effectEn) : w.effectEn;
      tdSigil.dataset.caption = t.thWishSigil;
      tdFam.dataset.caption = t.thWishFamily;
      tdEff.dataset.caption = t.thWishEffect;
      tr.append(tdName, tdSigil, tdFam, tdEff);
      wishBody.appendChild(tr);
    }
  }

  const pairsBody = $('mrPairsBody');
  if (pairsBody && Array.isArray(payload?.conversionPairs)) {
    pairsBody.replaceChildren();
    for (const p of payload.conversionPairs) {
      const tr = document.createElement('tr');
      const tdA = document.createElement('td');
      tdA.textContent = p.afarudName || '';
      const tdM = document.createElement('td');
      tdM.textContent = p.marakethName || '';
      const tdB = document.createElement('td');
      tdB.textContent = String(p.baseTypeId || '').split('/').pop() || '';
      if (window.bsSprites) {
        tdA.prepend(window.bsSprites.frame(p.afarudIconArt, { kind: 'unique', size: 26 }));
        tdM.prepend(window.bsSprites.frame(p.marakethIconArt, { kind: 'unique', size: 26 }));
      }
      tdM.dataset.caption = t.thMaraketh;
      tdB.dataset.caption = t.thBaseType;
      tr.append(tdA, tdM, tdB);
      pairsBody.appendChild(tr);
    }
  }
}

function applyLangMirage() {
  const root = $('panelMirage');
  if (!root) return;
  const t = mrT();
  root.querySelectorAll('[data-mr-i18n]').forEach(el => {
    const key = el.dataset.mrI18n;
    if (key && typeof t[key] === 'string') el.textContent = t[key];
  });
  if ($('mrEditor')) {
    $('mrFilters').setAttribute('aria-label', t.filters);
    $('mrSearch').placeholder = t.searchWishes;
    $('mrSearch').setAttribute('aria-label', t.searchWishes);
    for (const field of root.querySelectorAll('[data-mr-hint]')) field.title = t[field.dataset.mrHint];
  }
  if (mirageData) renderMirageCatalogTables(mirageData);
  updateMirageStatusBadge();
}

function acceptMirageWrite(data, ticket) {
  const keep = ticket !== mirageRequest && mirageDraft;
  mirageData = data;
  mirageLoaded = true;
  mirageSaved = normalizeMirageConfig(data.config);
  mirageDraft = structuredClone(mirageSaved);
  fillMirageForm(data);
  if (typeof studioNav !== 'undefined') studioNav.baseline('mirage', readMirageConfig);
  if (keep) {
    mirageDraft = keep;
    fillMirageForm({ ...data, config: keep });
    if (typeof studioNav !== 'undefined') studioNav.refresh('mirage');
  }
}

async function loadMirageRestored(force = false) {
  if (mirageBusy) return false;
  if (!force && mirageLoaded && mirageDraft) {
    fillMirageForm({ ...mirageData, config: mirageDraft });
    applyLangMirage();
    return true;
  }
  const ticket = ++mirageRequest;
  const res = await apiRequest('/api/restored/mirage/config');
  if (ticket !== mirageRequest || !res.ok || !res.data?.ok) return false;
  mirageData = res.data;
  mirageLoaded = true;
  const norm = normalizeMirageConfig(mirageData.config);
  mirageSaved = structuredClone(norm);
  mirageDraft = structuredClone(norm);
  fillMirageForm(mirageData);
  applyLangMirage();
  if (typeof studioNav !== 'undefined') studioNav.baseline('mirage', readMirageConfig);
  if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'loaded', 'mirage');
  return true;
}

async function saveMirageRestored(opts = {}) {
  if (mirageBusy) return { ok: false, error: 'busy' };
  if (!opts.fromBatch && globalThis.bsAdmin?.focusInvalid('mirage')) return { ok: false, error: mrT().badField };
  const root = $('panelMirage');
  mirageBusy = true;
  const ticket = ++mirageRequest;
  updateMirageStatusBadge();
  if (root) root.inert = true;
  try {
    const payload = normalizeMirageConfig(opts.fromBatch && mirageDraft ? mirageDraft : readMirageConfig());
    const headers = { 'Content-Type': 'application/json' };
    if (opts.skipRevision) headers['X-BS-Skip-Revision'] = '1';
    const res = await apiRequest('/api/restored/mirage/config', {
      method: 'POST',
      headers,
      silentError: true,
      body: JSON.stringify(payload),
    });
    if (!res.ok || !res.data?.ok) {
      const message = res.message || apiErrorMessage(res.status || 0);
      if (!opts.silentToast) toast(message, 'err');
      return { ok: false, error: message };
    }
    acceptMirageWrite(res.data, ticket);
    if (!opts.skipBadgeRefresh && typeof refreshStudioChanges === 'function') refreshStudioChanges();
    if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'saved', 'mirage');
    if (!opts.silentToast) toast(mrT().saved, 'ok');
    return { ok: true };
  } finally {
    mirageBusy = false;
    if (root) root.inert = false;
    updateMirageStatusBadge();
  }
}

async function discardMirageRestored() {
  if (!mirageSaved) return;
  ++mirageRequest;
  mirageDraft = structuredClone(mirageSaved);
  fillMirageForm({ ...(mirageData || {}), config: mirageDraft });
  if (typeof studioNav !== 'undefined') studioNav.baseline('mirage', readMirageConfig);
  if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'discarded', 'mirage');
}

async function resetMirageRestored() {
  if (mirageBusy) return;
  if (!(await bsConfirm(mrT().confirmReset))) return;
  if (mirageBusy) return;
  const ticket = ++mirageRequest;
  const root = $('panelMirage');
  mirageBusy = true;
  if (root) root.inert = true;
  try {
    updateMirageStatusBadge();
    const res = await apiRequest('/api/restored/mirage/reset', { method: 'POST', silentError: true });
    if (!res.ok || !res.data?.ok) {
      toast(res.message || apiErrorMessage(res.status || 0), 'err');
      return;
    }
    acceptMirageWrite(res.data, ticket);
    if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
    if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'saved', 'mirage');
    toast(mrT().resetOk, 'ok');
  } finally {
    mirageBusy = false;
    if (root) root.inert = false;
    updateMirageStatusBadge();
  }
}

function wireMirageEvents() {
  if (mirageWired) return;
  const root = $('panelMirage');
  if (!root) return;
  mirageWired = true;
  initMirageControls();

  if (typeof studioNav !== 'undefined') {
    studioNav.register('mirage', {
      save: () => saveMirageRestored(),
      discard: discardMirageRestored,
    });
  }

  $('mirageSave')?.addEventListener('click', () => saveMirageRestored());
  $('mirageReset')?.addEventListener('click', () => resetMirageRestored());
  $('mirageRefresh')?.addEventListener('click', async () => {
    if (mirageBusy || (mirageDirtyCount() && !(await bsConfirm(mrT().confirmRefresh)))) return;
    if (await loadMirageRestored(true)) loadPresetsForScope('mirage');
  });
  $('mirageOpenLeaguesHub')?.addEventListener('click', () => {
    if (typeof switchTab === 'function') switchTab('leagues');
    if (typeof openLeagueCard === 'function') openLeagueCard('faridun');
  });

  const onFieldMutated = event => {
    if (!mirageLoaded || mirageBusy || event?.target?.id === 'mrSearch' || event?.target?.id === 'mrEligible') return;
    ++mirageRequest;
    syncMirageDraftFromDom();
    if (typeof studioNav !== 'undefined') studioNav.refresh('mirage');
    if (typeof bsSync !== 'undefined') bsSync.notify('mirage', 'draft', 'mirage');
  };
  root.addEventListener('input', onFieldMutated);
  root.addEventListener('change', onFieldMutated);
}

if (typeof bsSync !== 'undefined') {
  bsSync.register('mirage', {
    view: 'mirage',
    ensureLoaded: () => (mirageLoaded && mirageDraft) ? Promise.resolve(true) : loadMirageRestored(false),
    isLoaded: () => !!mirageLoaded && !!mirageDraft,
    getDraft: () => mirageDraft,
    getSaved: () => mirageSaved,
    applyExternal: () => {
      ++mirageRequest;
      if ($('panelMirage') && mirageDraft) fillMirageForm({ ...(mirageData || {}), config: mirageDraft });
    },
    save: opts => saveMirageRestored(opts),
    discard: () => discardMirageRestored(),
    dirtyCount: () => mirageDirtyCount(),
    isDirty: () => mirageDirtyCount() > 0,
    countActive: () => countMirageActive(),
  });
}
