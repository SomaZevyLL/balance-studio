// ===== TAB 9: COSMETICS & PETS =====
var cosmeticsLoaded = false;
(() => {
let cosmConfig = null;
let cosmCatalog = null;
let cosmAccounts = [];
let cosmCurrentSub = 'drops';
let cosmSelectedAccount = '';
const accountListRequest = latestRequest();
const collectionRequest = latestRequest();
const pendingAccountActions = new Set();
let cosmLastAccountData = null;

// The catalog supplies the English source labels and item types.

const COSM_I18N = {
  ru: {
    pageTitle: 'Косметика и питомцы',
    pageSub: 'Прогрессия выпадения косметики, убежищ и питомцев + умный автосбор питомцами с синергией. В игре: /cosmetics, /pet, /bs_cosmetics.',
    save: 'Сохранить настройки',
    reset: 'Сбросить по умолчанию',
    subDrops: 'Дроп косметики',
    subPets: 'Питомцы и Автосбор',
    subCollection: 'Коллекция аккаунтов (Админ)',
    dropsTitle: 'Прогрессия выпадения косметики',
    dropsDesc: 'Когда включено — игроки выбивают косметику, питомцев и убежища с монстров, боссов и ларцов. При выключении возвращается полный доступ.',
    dropsEnabled: 'Включить дроп косметики',
    dropMode: 'Режим выпадения',
    dropHybrid: 'Гибридный (таргет + случайный)',
    dropTarget: 'Только таргет-фарм по источникам',
    dropBox: 'Только случайная добыча',
    dropModeHlp: 'Гибридный сочетает профильные награды боссов/лиг со случайными выпадениями.',
    priceStrength: 'Сила влияния магазинной цены',
    priceStrengthHlp: '0 = равные шансы, 1.0 = стандарт (дорогие реже), 2.0+ = редчайшие убер-скины.',
    leagueMult: 'Множитель лиговых монстров (×)',
    leagueMultHlp: 'Увеличивает шанс тематической награды с монстров Разлома, Легиона, Делириума и других лиг.',
    scaleIiq: 'Масштабировать шанс от IIQ карты/игрока',
    priceWeights: 'Веса по цене магазина (для случайного дропа)',
    boxHideouts: 'Включать убежища в случайный дроп',
    noticeChat: 'Анонс в чат при разблокировке',
    noticeInGame: 'Всплывающее уведомление в игре',
    chancesTitle: 'Шансы выпадения («1 из N» + процент)',
    chancesHlp: 'Чем меньше N, тем выше базовый шанс до учёта IIQ. Значение 0 отключает источник.',
    chancesDiff: 'Таргет — тематический пул босса/лиги · Случайный — общий каталог.',
    thSrcType: 'Источник / Редкость',
    thTargetOneIn: 'Таргет-фарм (1 из N)',
    thBoxOneIn: 'Случайный дроп (1 из N)',
    chanceTargetShort: 'Таргет',
    chanceBoxShort: 'Случайный',
    chanceOneInPrefix: '1 из',
    chanceOff: 'выкл.',
    rowUber: 'Убер-босс (85+)',
    rowPinnacle: 'Пиннакл-босс',
    rowMapBoss: 'Босс карты',
    rowUnique: 'Уникальный монстр (сюжет / прочие)',
    rowRare: 'Редкий монстр',
    rowMagic: 'Магический монстр',
    rowNormal: 'Обычный монстр',
    rowStrongbox: 'Ларец',
    hoRulesTitle: 'Правила убежищ (ХО) и стартовый доступ',
    hoRulesDesc: 'Единые правила для Хелены, окна косметики (M) и коллекции на сайте.',
    hoHelenaNote: 'Убежища из актов и карт всегда открываются при зачистке их локации и сразу появляются у Хелены. Платные убежища при включённой блокировке скрыты и у Хелены, и в окне косметики (M) до выпадения или выдачи админом.',
    fpbTitle: 'Буст первого питомца',
    fpbDesc: 'Повышенный шанс получить стартового питомца для автосбора.',
    fpbEnabled: 'Включить буст',
    fpbTarget: 'Целевое число питомцев',
    fpbBoss: 'С боссов (1 из N)',
    fpbRare: 'С редких мобов (1 из N)',
    fpbBox: 'Из ларцов (1 из N)',
    copiesTitle: 'Копии за разблокировку',
    copiesDesc: 'Сколько экземпляров выдаётся в коллекцию за одну разблокировку.',
    copyDef: 'Обычная косметика',
    copyPet: 'Питомцы (2 слота)',
    copyWep: 'Эффекты оружия',
    copyInv: 'Невидимые эффекты',
    decMin: 'Декорации: мин. шт.',
    decMax: 'Декорации: макс. шт.',
    copyNonStack: 'Стат-трекеры (нестак.)',
    lockBoughtHo: 'Требовать выбивание платных ХО',
    lockFoundHo: 'Добавлять находимые ХО в дроп с монстров',
    lockDeco: 'Блокировать декорации убежищ',
    keepShop: 'Сохранять выдачи офлайн-магазина',
    allowBoxes: 'Загадочные коробки в дропе',
    alwaysOwned: 'Всегда открытая косметика (через запятую)',
    alwaysOwnedPh: 'Например: Invisible Buff Effect, Wrangler Pet',
    alwaysOwnedHlp: 'Точные названия из каталога, которые будут доступны всем игрокам сразу.',
    petsTitle: 'Умный автосбор питомцем',
    petsDesc: 'Подбор золота, валюты, скарабов, карт, уников и др. с поддержкой 2 слотов и прогрессии по питомцам. Команда /pet. Множитель ускоряет только сбор с разбегом и ограничением скорости. В мгновенном режиме питомцы следуют за игроком как обычно.',
    petsEnabled: 'Включить автосбор питомцем',
    progMode: 'Режим прогрессии',
    progTiered: 'Прогрессия по тирам 0..4 (синергия)',
    progFree: 'Свободный режим (без тиров)',
    pickupMode: 'Способ подбора',
    pickupWalk: 'Питомец подбегает к предмету',
    pickupInstant: 'Мгновенный подбор в радиусе',
    thematicBonus: 'Тематический бонус лиги (+Радиус % / +Скорость %)',
    themRangeShort: 'Радиус +%',
    themSpeedShort: 'Скорость +%',
    themRangeTitle: 'Бонус к радиусу подбора (%)',
    themSpeedTitle: 'Бонус к скорости передвижения (%)',
    thematicBonusHlp: 'Действует, когда питомец соответствует лиге или боссу, откуда получена добыча.',
    parallelDual: 'Два питомца собирают параллельно (слоты 18 и 19)',
    thematicOn: 'Тематический бонус лиги',
    ignoreScrolls: 'По умолчанию пропускать свитки мудрости и портала',
    allowPlayerInstant: 'Разрешить игрокам выбирать режим через /pet instant',
    tiersTitle: 'Таблица прогрессии тиров (0..4)',
    tiersHlp: 'Тир 0 — без питомца. Для Тиров 2..4 достаточно выполнить порог цены надетого пета ИЛИ число открытых петов на аккаунте.',
    thTier: 'Тир',
    thMinVal: 'Мин. цена пета',
    thMinPets: 'Или открыто петов',
    thRange: 'Радиус',
    thSpeed: 'Скорость (×)',
    thInst: 'Мгнов.',
    thCats: 'Категории автосбора',
    tierNames: ['Тир 0 (нет пета)', 'Тир 1 (любой пет)', 'Тир 2 (средний)', 'Тир 3 (редкий)', 'Тир 4 (убер)'],
    petTierAll: 'Все тиры петов',
    petTierShort: ['', 'Тир 1 · Обычный', 'Тир 2 · Средний', 'Тир 3 · Редкий', 'Тир 4 · Убер'],
    petTierDistTitle: 'Питомцев в каталоге по текущим порогам цены:',
    petTierCollects: 'Собирает:',
    freeTitle: 'Настройки свободного режима (любой надетый питомец)',
    freeRange: 'Радиус подбора (5–120)',
    freeSpeed: 'Скорость питомца (×)',
    freeInstant: 'Мгновенный подбор',
    cats: {
      gold: 'Золото',
      basicCurrency: 'Баз. валюта',
      splinters: 'Осколки',
      essences: 'Эссенции',
      divinationCards: 'Гад. карты',
      scarabs: 'Скарабы',
      fragments: 'Фрагменты',
      specialCurrency: 'Фоссилы/Масла/Кат.',
      maps: 'Карты',
      uniques: 'Уники',
      rareJewels: 'Редк. самоцветы'
    },
    accSelect: 'Аккаунт:',
    refreshAccs: 'Обновить',
    grantAll: 'Выдать всё',
    resetAcc: 'Сбросить прогресс',
    kpiCosm: 'Косметика',
    kpiHo: 'Убежища',
    kpiPets: 'Питомцы',
    kpiTier: 'Тир автосбора',
    kpiTierVal: tier => `Тир ${tier}`,
    colSearchPh: 'Поиск «где выбить» по названию, типу или источнику...',
    filtAll: 'Всё',
    filtPets: 'Только питомцы',
    filtOwned: 'Открытые',
    filtMissing: 'Неоткрытые',
    filtHideouts: 'Убежища',
    srcAll: 'Все источники',
    srcBosses: 'Только боссы',
    srcLeagues: 'Только лиги',
    srcMaps: 'Только карты (биомы)',
    thColName: 'Название',
    thColKind: 'Тип',
    thColSource: 'Где выбить',
    thColVal: 'Цена',
    thColStatus: 'Статус',
    thColAction: 'Действие',
    badgePet: 'Питомец',
    stOwned: 'Открыто',
    stFree: 'Бесплатно',
    stLocked: 'Закрыто',
    allOpen: 'Вся косметика доступна всем игрокам по умолчанию',
    dropOff: 'Дроп-прогрессия отключена. Счётчики, фильтры и действия ниже относятся к сохранённому прогрессу и не ограничивают доступ.',
    dropOn: 'Дроп-прогрессия включена. Доступ зависит от коллекции аккаунта и правил бесплатной выдачи.',
    stOpen: 'Доступно (дроп выкл.)',
    progress: 'Прогресс дропа',
    dropped: 'Есть в прогрессе',
    notDropped: 'Нет в прогрессе',
    estimate: 'Оценка тира',
    noTier: 'Вне игры',
    disabled: 'Выключен',
    btnGrant: 'Выдать',
    btnRevoke: 'Снять',
    noAccs: '— нет аккаунтов —',
    colCountFmt: (shown, total) => shown < total ? `Показано ${shown} из ${total} (лимит 150)` : `Найдено: ${total}`,
    colEmpty: 'Ничего не найдено по текущим фильтрам.',
    colNoAcc: 'Нет доступных аккаунтов.',
    srcKindMap: {
      boss: 'босс',
      mapboss: 'босс карты',
      monster: 'лига',
      area: 'карта',
      strongbox: 'ларец'
    },
    toastSaved: 'Настройки «Косметики и питомцев» сохранены!',
    toastReset: 'Настройки сброшены по умолчанию.',
    toastActionOk: 'Коллекция аккаунта обновлена!',
    confirmReset: 'Сбросить все настройки «Косметики и питомцев» по умолчанию?',
    confirmGrantAll: acc => `Выдать ВСЮ косметику и убежища аккаунту «${acc}»?`,
    confirmResetAcc: acc => `Полностью сбросить коллекцию аккаунта «${acc}»?`
  },
  en: {
    pageTitle: 'Cosmetics & Pets',
    pageSub: 'Cosmetic, hideout & pet drop progression + smart pet auto-loot with cosmetic synergy. In-game: /cosmetics, /pet, /bs_cosmetics.',
    save: 'Save Settings',
    reset: 'Reset to Defaults',
    subDrops: 'Cosmetic Drops',
    subPets: 'Pets & Auto-Loot',
    subCollection: 'Account Collection (Admin)',
    dropsTitle: 'Cosmetic Drops Progression',
    dropsDesc: 'When enabled, players unlock cosmetics, pets, and hideouts from monsters, bosses, and strongboxes. Turning it off restores full access.',
    dropsEnabled: 'Enable Cosmetic Drops',
    dropMode: 'Drop Mode',
    dropHybrid: 'Hybrid (target farming + random drops)',
    dropTarget: 'Target farming by source only',
    dropBox: 'Random drops only (Mystery Box style)',
    dropModeHlp: 'Hybrid combines thematic boss/league pools with global random unlocks.',
    priceStrength: 'Shop Price Weight Strength',
    priceStrengthHlp: '0 = equal odds, 1.0 = standard (expensive rarer), 2.0+ = ultra-rare chase skins.',
    leagueMult: 'League Monster Multiplier (×)',
    leagueMultHlp: 'Boosts target-farm chance from league monsters (Breach, Legion, Delirium, etc.).',
    scaleIiq: 'Scale chance with map/player IIQ',
    priceWeights: 'Weight random drops by shop price',
    boxHideouts: 'Include hideouts in random drops',
    noticeChat: 'Announce unlocks in chat',
    noticeInGame: 'In-game unlock toast popup',
    chancesTitle: 'Drop Chances ("1 in N" + live %)',
    chancesHlp: 'Lower N means higher base chance before IIQ. Set 0 to disable a source.',
    chancesDiff: 'Target — boss/league thematic pool · Random — global catalog.',
    thSrcType: 'Source / Rarity',
    thTargetOneIn: 'Target Farm (1 in N)',
    thBoxOneIn: 'Random Drop (1 in N)',
    chanceTargetShort: 'Target',
    chanceBoxShort: 'Random',
    chanceOneInPrefix: '1 in',
    chanceOff: 'off',
    rowUber: 'Uber Boss (85+)',
    rowPinnacle: 'Pinnacle Boss',
    rowMapBoss: 'Map Boss',
    rowUnique: 'Unique Monster (campaign / other)',
    rowRare: 'Rare Monster',
    rowMagic: 'Magic Monster',
    rowNormal: 'Normal Monster',
    rowStrongbox: 'Strongbox',
    hoRulesTitle: 'Hideout Rules & Starter Access',
    hoRulesDesc: 'Unified access across Helena, the in-game Microtransactions window (M), and the web collection.',
    hoHelenaNote: 'Act and map hideouts always unlock when you clear their location and immediately appear at Helena. Locked shop hideouts stay hidden both at Helena and in M until dropped or granted.',
    fpbTitle: 'First-Pet Boost',
    fpbDesc: 'Boosted chance to unlock a starter pet for auto-loot.',
    fpbEnabled: 'Enable boost',
    fpbTarget: 'Target starter pets',
    fpbBoss: 'From Bosses (1 in N)',
    fpbRare: 'From Rares (1 in N)',
    fpbBox: 'From Strongboxes (1 in N)',
    copiesTitle: 'Copies per Unlock',
    copiesDesc: 'How many copies are granted per cosmetic unlock.',
    copyDef: 'Standard cosmetics',
    copyPet: 'Pets (2 slots)',
    copyWep: 'Weapon effects',
    copyInv: 'Invisible effects',
    decMin: 'Decorations: min qty',
    decMax: 'Decorations: max qty',
    copyNonStack: 'Stat-trackers (non-stack)',
    lockBoughtHo: 'Require drops for shop hideouts',
    lockFoundHo: 'Include discoverable hideouts in monster drops',
    lockDeco: 'Lock hideout decorations',
    keepShop: 'Keep offline shop grants',
    allowBoxes: 'Allow Mystery Boxes in drops',
    alwaysOwned: 'Always-owned cosmetics (comma-separated)',
    alwaysOwnedPh: 'e.g. Invisible Buff Effect, Wrangler Pet',
    alwaysOwnedHlp: 'Exact catalog names that remain unlocked for all players.',
    petsTitle: 'Smart Pet Auto-Loot',
    petsDesc: 'Auto-pickup for gold, currency, scarabs, maps, uniques & more with dual-slot support and pet progression. Use /pet in game. The multiplier ramps up to a capped speed only on loot runs. Instant mode keeps normal follow speed.',
    petsEnabled: 'Enable Pet Auto-Loot',
    progMode: 'Progression Mode',
    progTiered: 'Tiered Progression 0..4 (Synergy)',
    progFree: 'Free Mode (No Tiers)',
    pickupMode: 'Pickup Mode',
    pickupWalk: 'Pet walks to item',
    pickupInstant: 'Instant pickup in range',
    thematicBonus: 'Thematic League Bonus (+Range % / +Speed %)',
    themRangeShort: 'Range +%',
    themSpeedShort: 'Speed +%',
    themRangeTitle: 'Pickup range bonus (%)',
    themSpeedTitle: 'Movement speed bonus (%)',
    thematicBonusHlp: 'Applied when equipped pet matches the league/boss source of the area or item.',
    parallelDual: 'Dual pets collect in parallel (slots 18 & 19)',
    thematicOn: 'Thematic league bonus',
    ignoreScrolls: 'Ignore Wisdom & Portal Scrolls by default',
    allowPlayerInstant: 'Allow players to choose pickup mode with /pet instant',
    tiersTitle: 'Tier Progression Table (0..4)',
    tiersHlp: 'Tier 0 = no pet worn. Tiers 2..4 unlock when either equipped pet value OR total owned pets meets the threshold.',
    thTier: 'Tier',
    thMinVal: 'Min Pet Value',
    thMinPets: 'Or Owned Pets',
    thRange: 'Range',
    thSpeed: 'Speed (×)',
    thInst: 'Instant',
    thCats: 'Loot Categories',
    tierNames: ['Tier 0 (no pet)', 'Tier 1 (any pet)', 'Tier 2 (medium)', 'Tier 3 (rare)', 'Tier 4 (uber)'],
    petTierAll: 'All pet tiers',
    petTierShort: ['', 'Tier 1 · Common', 'Tier 2 · Medium', 'Tier 3 · Rare', 'Tier 4 · Uber'],
    petTierDistTitle: 'Catalog pets per tier at current price thresholds:',
    petTierCollects: 'Collects:',
    freeTitle: 'Free Mode Settings (any equipped pet)',
    freeRange: 'Pickup Range (5–120)',
    freeSpeed: 'Pet Speed (×)',
    freeInstant: 'Instant pickup',
    cats: {
      gold: 'Gold',
      basicCurrency: 'Basic Currency',
      splinters: 'Splinters',
      essences: 'Essences',
      divinationCards: 'Div. Cards',
      scarabs: 'Scarabs',
      fragments: 'Fragments',
      specialCurrency: 'Fossils/Oils/Cat.',
      maps: 'Maps',
      uniques: 'Uniques',
      rareJewels: 'Rare Jewels'
    },
    accSelect: 'Account:',
    refreshAccs: 'Refresh',
    grantAll: 'Grant All',
    resetAcc: 'Reset Progress',
    kpiCosm: 'Cosmetics',
    kpiHo: 'Hideouts',
    kpiPets: 'Pets',
    kpiTier: 'Auto-Loot Tier',
    kpiTierVal: tier => `Tier ${tier}`,
    colSearchPh: 'Search "where to farm" by name, kind, or source...',
    filtAll: 'All',
    filtPets: 'Pets only',
    filtOwned: 'Owned',
    filtMissing: 'Missing',
    filtHideouts: 'Hideouts',
    srcAll: 'All sources',
    srcBosses: 'Bosses only',
    srcLeagues: 'Leagues only',
    srcMaps: 'Maps (tilesets) only',
    thColName: 'Name',
    thColKind: 'Kind',
    thColSource: 'Where to Farm',
    thColVal: 'Value',
    thColStatus: 'Status',
    thColAction: 'Action',
    badgePet: 'Pet',
    stOwned: 'Owned',
    stFree: 'Free',
    stLocked: 'Locked',
    allOpen: 'All cosmetics are available to everyone by default',
    dropOff: 'Drop progression is off. Counters, filters and actions below affect saved progress only. Access stays open.',
    dropOn: 'Drop progression is on. Access depends on the account collection and always-owned rules.',
    stOpen: 'Available (drops off)',
    progress: 'Drop progress',
    dropped: 'In saved progress',
    notDropped: 'Missing from progress',
    estimate: 'Estimated tier',
    noTier: 'Offline',
    disabled: 'Disabled',
    btnGrant: 'Grant',
    btnRevoke: 'Revoke',
    noAccs: '— no accounts —',
    colCountFmt: (shown, total) => shown < total ? `Showing ${shown} of ${total} (limit 150)` : `Found: ${total}`,
    colEmpty: 'No items match the current filters.',
    colNoAcc: 'No accounts available.',
    srcKindMap: {
      boss: 'boss',
      mapboss: 'map boss',
      monster: 'league',
      area: 'area',
      strongbox: 'strongbox'
    },
    toastSaved: 'Cosmetics & Pets settings saved!',
    toastReset: 'Settings reset to defaults.',
    toastActionOk: 'Account collection updated!',
    confirmReset: 'Reset all Cosmetics & Pets settings to defaults?',
    confirmGrantAll: acc => `Grant ALL cosmetics & hideouts to account "${acc}"?`,
    confirmResetAcc: acc => `Reset ALL cosmetics progress for account "${acc}"?`
  }
};

function COSM_T() { return COSM_I18N[lang] || COSM_I18N.ru; }

const CAT_FIELDS = [
  'gold', 'basicCurrency', 'splinters', 'essences', 'divinationCards',
  'scarabs', 'fragments', 'specialCurrency', 'maps', 'uniques', 'rareJewels'
];

const CHANCE_ROWS = [
  { key: 'rowUber', tField: 'targetUberBoss', bField: 'boxUberBoss', rarity: 'uber' },
  { key: 'rowPinnacle', tField: 'targetPinnacle', bField: 'boxPinnacle', rarity: 'pinnacle' },
  { key: 'rowMapBoss', tField: 'targetMapBoss', bField: 'boxMapBoss', rarity: 'mapboss' },
  { key: 'rowUnique', tField: 'targetUnique', bField: 'boxUnique', rarity: 'unique' },
  { key: 'rowRare', tField: 'targetRare', bField: 'boxRare', rarity: 'rare' },
  { key: 'rowMagic', tField: 'targetMagic', bField: 'boxMagic', rarity: 'magic' },
  { key: 'rowNormal', tField: 'targetNormal', bField: 'boxNormal', rarity: 'normal' },
  { key: 'rowStrongbox', tField: 'targetStrongbox', bField: 'boxStrongbox', rarity: 'strongbox' }
];

function switchCosmSubtab(sub, opts = {}) {
  const valid = document.querySelector(`#panelCosmetics [data-csub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'drops';
  cosmCurrentSub = valid;
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'cosmetics', valid);
  document.querySelectorAll('#panelCosmetics .subtab').forEach(b => b.classList.toggle('active', b.dataset.csub === valid));
  $('cosmSubDrops').classList.toggle('hidden', valid !== 'drops');
  $('cosmSubPets').classList.toggle('hidden', valid !== 'pets');
  $('cosmSubCollection').classList.toggle('hidden', valid !== 'collection');
  if (valid === 'collection' && cosmSelectedAccount && !opts.skipLoad) loadAccountCollection();
}

function applyLangCosmetics() {
  const ct = COSM_T();
  const map = {
    lblCosmPageTitle: ct.pageTitle, lblCosmPageSub: ct.pageSub,
    btnSaveCosmetics: ct.save, btnResetCosmetics: ct.reset,
    cSubBtnDrops: ct.subDrops, cSubBtnPets: ct.subPets, cSubBtnCollection: ct.subCollection,
    lblCDropsTitle: ct.dropsTitle, hlpCDropsDesc: ct.dropsDesc, lblCDropsEnabled: ct.dropsEnabled,
    lblCDropMode: ct.dropMode, optCDropHybrid: ct.dropHybrid, optCDropTarget: ct.dropTarget, optCDropBox: ct.dropBox,
    hlpCDropMode: ct.dropModeHlp, lblCPriceStrength: ct.priceStrength, hlpCPriceStrength: ct.priceStrengthHlp,
    lblCLeagueMult: ct.leagueMult, hlpCLeagueMult: ct.leagueMultHlp,
    lblCScaleIiq: ct.scaleIiq, lblCPriceWeights: ct.priceWeights, lblCBoxHideouts: ct.boxHideouts,
    lblCNoticeChat: ct.noticeChat, lblCNoticeInGame: ct.noticeInGame,
    lblCChancesTitle: ct.chancesTitle, hlpCChances: ct.chancesHlp, hlpCChancesDiff: ct.chancesDiff,
    lblCHoRulesTitle: ct.hoRulesTitle, hlpCHoRulesDesc: ct.hoRulesDesc, hlpCHoHelenaNote: ct.hoHelenaNote,
    lblCFirstPetTitle: ct.fpbTitle, hlpCFirstPet: ct.fpbDesc, lblCFpbEnabled: ct.fpbEnabled,
    lblCFpbTarget: ct.fpbTarget, lblCFpbBoss: ct.fpbBoss, lblCFpbRare: ct.fpbRare, lblCFpbBox: ct.fpbBox,
    lblCCopiesTitle: ct.copiesTitle, hlpCCopiesDesc: ct.copiesDesc, lblCCopyDef: ct.copyDef, lblCCopyPet: ct.copyPet,
    lblCCopyWep: ct.copyWep, lblCCopyInv: ct.copyInv, lblCDecMin: ct.decMin, lblCDecMax: ct.decMax,
    lblCCopyNonStack: ct.copyNonStack, lblCLockBoughtHo: ct.lockBoughtHo, lblCLockFoundHo: ct.lockFoundHo,
    lblCLockDeco: ct.lockDeco, lblCKeepShop: ct.keepShop, lblCAllowBoxes: ct.allowBoxes,
    lblCAlwaysOwned: ct.alwaysOwned, hlpCAlwaysOwned: ct.alwaysOwnedHlp,
    lblCPetsTitle: ct.petsTitle, hlpCPetsDesc: ct.petsDesc, lblCPetsEnabled: ct.petsEnabled,
    lblCProgMode: ct.progMode, optCProgTiered: ct.progTiered, optCProgFree: ct.progFree,
    lblCPickupMode: ct.pickupMode, optCPickupWalk: ct.pickupWalk, optCPickupInstant: ct.pickupInstant,
    lblCThematicBonus: ct.thematicBonus, lblCThemRangeShort: ct.themRangeShort, lblCThemSpeedShort: ct.themSpeedShort, hlpCThematicBonus: ct.thematicBonusHlp,
    lblCParallelDual: ct.parallelDual, lblCThematicOn: ct.thematicOn,
    lblCIgnoreScrolls: ct.ignoreScrolls, lblCAllowPlayerInstant: ct.allowPlayerInstant,
    lblCTiersTitle: ct.tiersTitle, hlpCTiers: ct.tiersHlp,
    thCTier: ct.thTier, thCMinVal: ct.thMinVal, thCMinPets: ct.thMinPets,
    thCRange: ct.thRange, thCSpeed: ct.thSpeed, thCInst: ct.thInst, thCCats: ct.thCats,
    lblCFreeTitle: ct.freeTitle, lblCFreeRange: ct.freeRange, lblCFreeSpeed: ct.freeSpeed, lblCFreeInstant: ct.freeInstant, lblCFreeCats: ct.thCats,
    lblCAccSelect: ct.accSelect, btnCRefreshAccs: ct.refreshAccs, btnCGrantAll: ct.grantAll, btnCResetAcc: ct.resetAcc,
    optCFiltAll: ct.filtAll, optCFiltPets: ct.filtPets, optCFiltOwned: ct.filtOwned,
    optCFiltMissing: ct.filtMissing, optCFiltHideouts: ct.filtHideouts,
    optCSrcAll: ct.srcAll, optCSrcBosses: ct.srcBosses, optCSrcLeagues: ct.srcLeagues, optCSrcMaps: ct.srcMaps,
    optCPetTierAll: ct.petTierAll, optCPetTier1: ct.petTierShort[1], optCPetTier2: ct.petTierShort[2], optCPetTier3: ct.petTierShort[3], optCPetTier4: ct.petTierShort[4],
    thCColName: ct.thColName, thCColKind: ct.thColKind, thCColSource: ct.thColSource,
    thCColVal: ct.thColVal, thCColStatus: ct.thColStatus, thCColAction: ct.thColAction
  };
  for (const [id, text] of Object.entries(map)) {
    const el = $(id);
    if (el) el.textContent = text;
  }
  if ($('cAlwaysOwned')) $('cAlwaysOwned').placeholder = ct.alwaysOwnedPh;
  if ($('cColSearch')) $('cColSearch').placeholder = ct.colSearchPh;
  if ($('cThemRangePct')) {
    $('cThemRangePct').title = ct.themRangeTitle;
    $('cThemRangePct').setAttribute('aria-label', ct.themRangeTitle);
  }
  if ($('cThemSpeedPct')) {
    $('cThemSpeedPct').title = ct.themSpeedTitle;
    $('cThemSpeedPct').setAttribute('aria-label', ct.themSpeedTitle);
  }
  renderCollectionMode();
  if (cosmCatalog) populateSourceFilter();
  if (!cosmAccounts || cosmAccounts.length === 0) populateAccountsDropdown();
  if (cosmConfig) {
    renderCosmChancesTable();
    updateFpbChancePcts();
    renderCosmTiersTable();
    renderCosmFreeCats();
    renderPetTierDistribution();
  }
  if (cosmLastAccountData?.account === cosmSelectedAccount) {
    renderAccountStats(cosmLastAccountData.stats);
    renderAccountItems(cosmLastAccountData.items || [], cosmLastAccountData.totalMatched || 0);
  } else if (!cosmSelectedAccount) {
    renderNoAccountState();
  }
  syncCosmDisabledStates();
}

async function loadCosmetics() {
  const res = await apiRequest('/api/cosmetics/config');
  if (!res.ok) return;
  const data = res.data;
  cosmConfig = data.config;
  cosmCatalog = data.catalog;
  cosmAccounts = data.accounts || [];
  cosmeticsLoaded = true;
  populateCosmeticsForm();
  studioNav.baseline('cosmetics', readCosmeticsFromForm);
  populateSourceFilter();
  populateAccountsDropdown();
  applyLangCosmetics();
}

function populateCosmeticsForm() {
  if (!cosmConfig) return;
  const d = cosmConfig.drops || {};
  const fpb = d.firstPetBoost || {};
  const p = cosmConfig.pets || {};
  const fm = p.freeMode || {};

  $('cDropsEnabled').checked = !!d.enabled;
  $('cDropMode').value = d.mode || 'hybrid';
  $('cPriceStrength').value = d.priceStrength ?? 1.0;
  $('cLeagueMult').value = d.leagueMonsterMultiplier ?? 3.0;
  $('cScaleIiq').checked = d.scaleWithIiq !== false;
  $('cPriceWeights').checked = d.priceWeights !== false;
  $('cBoxHideouts').checked = d.boxIncludeHideouts !== false;
  $('cNoticeChat').checked = d.noticeChat !== false;
  $('cNoticeInGame').checked = d.noticeInGame !== false;

  $('cFpbEnabled').checked = !!fpb.enabled;
  $('cFpbTarget').value = fpb.targetPetCount ?? 1;
  $('cFpbBoss').value = fpb.bossChanceOneIn ?? 15;
  $('cFpbRare').value = fpb.rareChanceOneIn ?? 80;
  $('cFpbBox').value = fpb.strongboxChanceOneIn ?? 20;

  $('cCopyDef').value = d.copiesDefault ?? 1;
  $('cCopyPet').value = d.copiesPet ?? 2;
  $('cCopyWep').value = d.copiesWeaponEffect ?? 2;
  $('cCopyInv').value = d.copiesInvisible ?? 5;
  $('cDecMin').value = d.decorationsMin ?? 1;
  $('cDecMax').value = d.decorationsMax ?? 5;
  $('cCopyNonStack').value = d.copiesNonStackable ?? 1;
  $('cLockBoughtHo').checked = d.lockBoughtHideouts !== false;
  $('cLockFoundHo').checked = d.lockFoundHideouts !== false;
  $('cLockDeco').checked = d.lockDecorations !== false;
  $('cKeepShop').checked = !!d.keepShopGrants;
  $('cAllowBoxes').checked = !!d.allowMysteryBoxes;
  $('cAlwaysOwned').value = (d.alwaysOwned || []).join(', ');

  $('cPetsEnabled').checked = !!p.enabled;
  $('cProgMode').value = p.progressionMode || 'tiered';
  $('cPickupMode').value = p.pickupMode || 'walk';
  $('cThemRangePct').value = p.thematicRangeBonusPct ?? 25;
  $('cThemSpeedPct').value = p.thematicSpeedBonusPct ?? 35;
  $('cParallelDual').checked = p.parallelDualPets !== false;
  $('cThematicOn').checked = p.thematicBonusEnabled !== false;
  $('cIgnoreScrolls').checked = p.ignoreScrollsByDefault !== false;
  $('cAllowPlayerInstant').checked = !!p.allowPlayerInstantToggle;

  $('cFreeRange').value = fm.range ?? 60;
  $('cFreeSpeed').value = fm.speedMultiplier ?? 2.5;
  $('cFreeInstant').checked = !!fm.allowInstant;

  updateProgModeVisibility();
  renderCosmChancesTable();
  updateFpbChancePcts();
  renderCosmTiersTable();
  renderCosmFreeCats();
  syncCosmDisabledStates();
}

function setContainerControlsEnabled(containerEl, enabled) {
  if (!containerEl) return;
  containerEl.classList.toggle('cosm-is-off', !enabled);
  containerEl.querySelectorAll('input, select, button').forEach(ctrl => {
    if (!enabled) {
      ctrl.disabled = true;
    } else if (ctrl.dataset.alwaysDisabled !== '1') {
      ctrl.disabled = false;
    }
  });
}

function syncCosmDisabledStates() {
  const dropsEl = $('cDropsEnabled');
  if (dropsEl) {
    const dropsOn = !!dropsEl.checked;
    const mode = $('cDropMode') ? $('cDropMode').value : 'hybrid';
    const priceWeightsOn = $('cPriceWeights') ? !!$('cPriceWeights').checked : true;
    const fpbOn = $('cFpbEnabled') ? !!$('cFpbEnabled').checked : false;

    setContainerControlsEnabled($('cDropsCardBody'), dropsOn);
    setContainerControlsEnabled($('cChancesCard'), dropsOn);
    setContainerControlsEnabled($('cHideoutsRulesCard'), dropsOn);
    setContainerControlsEnabled($('cFpbCard'), dropsOn);
    setContainerControlsEnabled($('cCopiesCard'), dropsOn);

    const isTargetOnly = mode === 'target';
    const isBoxOnly = mode === 'box';

    document.querySelectorAll('#cChancesBody [data-cdrop^="target"]').forEach(inp => {
      if (dropsOn && isBoxOnly) inp.disabled = true;
      inp.closest('.cosm-chance-field')?.classList.toggle('cosm-col-off', dropsOn && isBoxOnly);
    });
    document.querySelectorAll('#cChancesBody [data-cdrop^="box"]').forEach(inp => {
      if (dropsOn && isTargetOnly) inp.disabled = true;
      inp.closest('.cosm-chance-field')?.classList.toggle('cosm-col-off', dropsOn && isTargetOnly);
    });

    if (dropsOn) {
      if ($('cLeagueMultField')) $('cLeagueMultField').classList.toggle('cosm-is-off', isBoxOnly);
      if ($('cLeagueMult')) $('cLeagueMult').disabled = isBoxOnly;

      if ($('cBoxHideouts')) $('cBoxHideouts').disabled = isTargetOnly;
      if ($('cBoxHideoutsWrap')) $('cBoxHideoutsWrap').classList.toggle('cosm-col-off', isTargetOnly);
      if ($('cPriceWeights')) $('cPriceWeights').disabled = isTargetOnly;
      if ($('cPriceWeightsWrap')) $('cPriceWeightsWrap').classList.toggle('cosm-col-off', isTargetOnly);

      const priceStrengthOff = isTargetOnly || !priceWeightsOn;
      if ($('cPriceStrengthField')) $('cPriceStrengthField').classList.toggle('cosm-is-off', priceStrengthOff);
      if ($('cPriceStrength')) $('cPriceStrength').disabled = priceStrengthOff;

      setContainerControlsEnabled($('cFpbFields'), fpbOn);
    } else {
      if ($('cLeagueMultField')) $('cLeagueMultField').classList.remove('cosm-is-off');
      if ($('cPriceStrengthField')) $('cPriceStrengthField').classList.remove('cosm-is-off');
      if ($('cBoxHideoutsWrap')) $('cBoxHideoutsWrap').classList.remove('cosm-col-off');
      if ($('cPriceWeightsWrap')) $('cPriceWeightsWrap').classList.remove('cosm-col-off');
      if ($('cFpbFields')) $('cFpbFields').classList.remove('cosm-is-off');
    }
  }

  const petsEl = $('cPetsEnabled');
  if (petsEl) {
    const petsOn = !!petsEl.checked;
    const themOn = $('cThematicOn') ? !!$('cThematicOn').checked : true;

    setContainerControlsEnabled($('cPetsCardBody'), petsOn);
    setContainerControlsEnabled($('cTiersCard'), petsOn);
    setContainerControlsEnabled($('cFreeModeCard'), petsOn);

    if (petsOn) {
      setContainerControlsEnabled($('cThemBonusField'), themOn);
    } else if ($('cThemBonusField')) {
      $('cThemBonusField').classList.remove('cosm-is-off');
    }
  }

  syncAccountActions();
}

function canEditCollection() {
  return !!cosmSelectedAccount && cosmLastAccountData?.account === cosmSelectedAccount
    && !pendingAccountActions.has(cosmSelectedAccount);
}

function syncAccountActions() {
  const hasAcc = canEditCollection();
  $('cColBody').querySelectorAll('[data-cact]').forEach(btn => { btn.disabled = !hasAcc; });
  if ($('btnCGrantAll')) $('btnCGrantAll').disabled = !hasAcc;
  if ($('btnCResetAcc')) $('btnCResetAcc').disabled = !hasAcc;
}

function updateProgModeVisibility() {
  const isFree = $('cProgMode').value === 'free';
  $('cTiersCard').classList.toggle('hidden', isFree);
  $('cFreeModeCard').classList.toggle('hidden', !isFree);
}

function formatOneInPct(val, offLabel) {
  const n = Number(val);
  if (!Number.isFinite(n) || n <= 0) return offLabel;
  const pct = 100 / n;
  if (pct >= 10) return pct.toFixed(pct % 1 === 0 ? 0 : 1) + '%';
  if (pct >= 1) return pct.toFixed(1) + '%';
  if (pct >= 0.05) return pct.toFixed(2) + '%';
  if (pct >= 0.001) return pct.toFixed(3) + '%';
  return '<0.001%';
}

function updateFpbChancePcts() {
  const ct = COSM_T();
  const pairs = [
    ['cFpbBoss', 'pctCFpbBoss'],
    ['cFpbRare', 'pctCFpbRare'],
    ['cFpbBox', 'pctCFpbBox']
  ];
  for (const [inpId, pctId] of pairs) {
    const inp = $(inpId);
    const out = $(pctId);
    if (!inp || !out) continue;
    const n = inp.valueAsNumber;
    out.textContent = formatOneInPct(n, ct.chanceOff);
    out.classList.toggle('is-off', !Number.isFinite(n) || n <= 0);
  }
}

function renderCosmChancesTable() {
  if (!cosmConfig) return;
  const ct = COSM_T();
  const d = cosmConfig.drops || {};
  const renderField = (rowKey, field, shortLbl, fullLbl, val) => {
    const pct = formatOneInPct(val, ct.chanceOff);
    const offCls = !Number.isFinite(Number(val)) || Number(val) <= 0 ? ' is-off' : '';
    return `
      <label class="cosm-chance-field">
        <span class="cosm-chance-col-hdr">
          <span>${esc(shortLbl)}</span>
          <span class="cosm-live-pct${offCls}" data-cdrop-pct="${field}">${esc(pct)}</span>
        </span>
        <span class="cosm-chance-input-wrap">
          <span class="cosm-one-in-pfx">${esc(ct.chanceOneInPrefix)}</span>
          <input type="number" class="input-sm cosm-chance-num" min="0" max="1000000" data-cdrop="${field}" value="${val}" aria-label="${esc(ct[rowKey] + ' — ' + fullLbl)}">
        </span>
      </label>`;
  };
  $('cChancesBody').innerHTML = CHANCE_ROWS.map(r => {
    const tVal = d[r.tField] ?? 0;
    const bVal = d[r.bField] ?? 0;
    return `
      <div class="cosm-chance-card is-rar-${r.rarity}">
        <div class="cosm-chance-info">
          <span class="cosm-rar-dot" aria-hidden="true"></span>
          <strong class="cosm-chance-name">${esc(ct[r.key])}</strong>
        </div>
        <div class="cosm-chance-inputs">
          ${renderField(r.key, r.tField, ct.chanceTargetShort, ct.thTargetOneIn, tVal)}
          ${renderField(r.key, r.bField, ct.chanceBoxShort, ct.thBoxOneIn, bVal)}
        </div>
      </div>`;
  }).join('');
}

function renderPetTierDistribution() {
  const host = $('cPetTierDist');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const petValues = cosmCatalog?.petValues || [];
  const thresh = [0, 0, 160, 280, 450];
  const cfgTiers = (cosmConfig.pets && cosmConfig.pets.tiers) || [];
  for (let t = 2; t <= 4; t++) {
    const inp = document.querySelector(`#cTiersBody [data-tier="${t}"][data-tfield="minPetValue"]`);
    const val = inp ? inp.valueAsNumber : cfgTiers[t]?.minPetValue;
    if (Number.isFinite(val) && val >= 0) thresh[t] = val;
  }
  const counts = [0, 0, 0, 0, 0];
  for (const v of petValues) {
    let best = 1;
    for (let t = 2; t <= 4; t++) {
      if (thresh[t] > 0 && v >= thresh[t]) best = t;
    }
    counts[best]++;
  }
  const chips = [1, 2, 3, 4].map(t =>
    `<span class="pet-tier-chip is-tier-${t}">${esc(ct.petTierShort[t])}: <strong>${counts[t]}</strong></span>`
  ).join('');
  host.innerHTML = `<span class="pet-tier-dist-lbl">${esc(ct.petTierDistTitle)}</span><div class="pet-tier-dist-chips">${chips}</div>`;
}

function renderCosmTiersTable() {
  if (!cosmConfig) return;
  const ct = COSM_T();
  const tiers = (cosmConfig.pets && cosmConfig.pets.tiers) || [];
  $('cTiersBody').innerHTML = tiers.map((t, idx) => {
    const catsHtml = CAT_FIELDS.map(cf => `
      <label class="chk-label">
        <input type="checkbox" data-tier="${idx}" data-tcat="${cf}" ${t[cf] ? 'checked' : ''}>
        <span>${esc(ct.cats[cf])}</span>
      </label>
    `).join('');
    const disAttr = idx <= 1 ? 'disabled data-always-disabled="1"' : '';
    return `
      <tr>
        <td class="cosm-tier-name"><strong>${esc(ct.tierNames[idx] || ('Tier ' + idx))}</strong></td>
        <td><input type="number" class="input-sm cosm-tier-num w-val" min="0" max="100000" data-tier="${idx}" data-tfield="minPetValue" value="${t.minPetValue ?? 0}" ${disAttr}></td>
        <td><input type="number" class="input-sm cosm-tier-num w-pets" min="0" max="1000" data-tier="${idx}" data-tfield="minOwnedPets" value="${t.minOwnedPets ?? 0}" ${disAttr}></td>
        <td><input type="number" class="input-sm cosm-tier-num w-rng" min="5" max="120" data-tier="${idx}" data-tfield="range" value="${t.range ?? 35}"></td>
        <td><input type="number" class="input-sm cosm-tier-num w-spd" step="0.01" min="0.25" max="10" data-tier="${idx}" data-tfield="speedMultiplier" value="${t.speedMultiplier ?? 1.5}"></td>
        <td class="cosm-tier-inst"><input type="checkbox" data-tier="${idx}" data-tfield="allowInstant" ${t.allowInstant ? 'checked' : ''}></td>
        <td><div class="cosm-tier-cats">${catsHtml}</div></td>
      </tr>
    `;
  }).join('');
}

function renderCosmFreeCats() {
  if (!cosmConfig) return;
  const ct = COSM_T();
  const fm = (cosmConfig.pets && cosmConfig.pets.freeMode) || {};
  $('cFreeCatsGrid').innerHTML = CAT_FIELDS.map(cf => `
    <label class="chk-label">
      <input type="checkbox" data-freecat="${cf}" ${fm[cf] ? 'checked' : ''}>
      <span>${esc(ct.cats[cf])}</span>
    </label>
  `).join('');
}

function readCosmeticsFromForm() {
  const prev = cosmConfig || { drops: {}, pets: { tiers: [], freeMode: {} } };
  const drops = {
    ...(prev.drops || {}),
    enabled: $('cDropsEnabled').checked,
    mode: $('cDropMode').value,
    scaleWithIiq: $('cScaleIiq').checked,
    priceWeights: $('cPriceWeights').checked,
    priceStrength: $('cPriceStrength').valueAsNumber,
    leagueMonsterMultiplier: $('cLeagueMult').valueAsNumber,
    boxIncludeHideouts: $('cBoxHideouts').checked,
    noticeChat: $('cNoticeChat').checked,
    noticeInGame: $('cNoticeInGame').checked,
    firstPetBoost: {
      enabled: $('cFpbEnabled').checked,
      targetPetCount: $('cFpbTarget').valueAsNumber,
      bossChanceOneIn: $('cFpbBoss').valueAsNumber,
      rareChanceOneIn: $('cFpbRare').valueAsNumber,
      strongboxChanceOneIn: $('cFpbBox').valueAsNumber
    },
    copiesDefault: $('cCopyDef').valueAsNumber,
    copiesPet: $('cCopyPet').valueAsNumber,
    copiesWeaponEffect: $('cCopyWep').valueAsNumber,
    copiesInvisible: $('cCopyInv').valueAsNumber,
    decorationsMin: $('cDecMin').valueAsNumber,
    decorationsMax: $('cDecMax').valueAsNumber,
    copiesNonStackable: $('cCopyNonStack').valueAsNumber,
    lockBoughtHideouts: $('cLockBoughtHo').checked,
    lockFoundHideouts: $('cLockFoundHo').checked,
    lockDecorations: $('cLockDeco').checked,
    keepShopGrants: $('cKeepShop').checked,
    allowMysteryBoxes: $('cAllowBoxes').checked,
    alwaysOwned: $('cAlwaysOwned').value.split(',').map(s => s.trim()).filter(Boolean)
  };
  document.querySelectorAll('#cChancesBody [data-cdrop]').forEach(inp => {
    drops[inp.dataset.cdrop] = inp.valueAsNumber;
  });

  const tiers = ((prev.pets && prev.pets.tiers) || []).map((t, idx) => ({ ...t, tier: idx }));
  document.querySelectorAll('#cTiersBody [data-tier]').forEach(el => {
    const idx = parseInt(el.dataset.tier, 10);
    if (!tiers[idx]) return;
    if (el.dataset.tcat) {
      tiers[idx][el.dataset.tcat] = el.checked;
    } else if (el.dataset.tfield === 'allowInstant') {
      tiers[idx].allowInstant = el.checked;
    } else if (el.dataset.tfield === 'speedMultiplier') {
      tiers[idx].speedMultiplier = el.valueAsNumber;
    } else if (el.dataset.tfield) {
      tiers[idx][el.dataset.tfield] = el.valueAsNumber;
    }
  });

  const freeMode = {
    ...((prev.pets && prev.pets.freeMode) || {}),
    tier: 1,
    range: $('cFreeRange').valueAsNumber,
    speedMultiplier: $('cFreeSpeed').valueAsNumber,
    allowInstant: $('cFreeInstant').checked
  };
  document.querySelectorAll('#cFreeCatsGrid [data-freecat]').forEach(el => {
    freeMode[el.dataset.freecat] = el.checked;
  });

  const pets = {
    enabled: $('cPetsEnabled').checked,
    progressionMode: $('cProgMode').value,
    pickupMode: $('cPickupMode').value,
    allowPlayerInstantToggle: $('cAllowPlayerInstant').checked,
    parallelDualPets: $('cParallelDual').checked,
    ignoreScrollsByDefault: $('cIgnoreScrolls').checked,
    thematicBonusEnabled: $('cThematicOn').checked,
    thematicRangeBonusPct: $('cThemRangePct').valueAsNumber,
    thematicSpeedBonusPct: $('cThemSpeedPct').valueAsNumber,
    freeMode,
    tiers
  };

  return { drops, pets };
}

async function discardCosmetics() {
  if (!cosmConfig) return;
  populateCosmeticsForm();
  studioNav.baseline('cosmetics', readCosmeticsFromForm);
}

async function saveCosmetics() {
  if (!validNumbers($('panelCosmetics').querySelectorAll('input[type="number"]'))) return;
  const payload = readCosmeticsFromForm();
  const res = await apiRequest('/api/cosmetics/save', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload)
  });
  if (!res.ok) return;
  const data = res.data;
  cosmConfig = data.config;
  populateCosmeticsForm();
  studioNav.baseline('cosmetics', readCosmeticsFromForm);
  clearCollection();
  renderCollectionMode();
  if (cosmCurrentSub === 'collection') await loadAccountCollection();
  toast(COSM_T().toastSaved);
}

async function resetCosmetics() {
  if (!(await bsConfirm(COSM_T().confirmReset))) return;
  const res = await apiRequest('/api/cosmetics/reset', { method: 'POST' });
  if (!res.ok) return;
  const data = res.data;
  cosmConfig = data.config;
  populateCosmeticsForm();
  studioNav.baseline('cosmetics', readCosmeticsFromForm);
  clearCollection();
  renderCollectionMode();
  if (cosmCurrentSub === 'collection') await loadAccountCollection();
  toast(COSM_T().toastReset);
}

// ---- Subtab 3: Account Collection (Admin) ----

function populateSourceFilter() {
  const sel = $('cColSource');
  if (!sel || !cosmCatalog) return;
  const prevVal = sel.value;
  const ct = COSM_T();
  const catalog = lang === 'ru' ? COSM_CATALOG_RU : null;
  // Keep first 4 static options
  while (sel.options.length > 4) sel.remove(4);
  for (const s of (cosmCatalog.sources || [])) {
    const opt = document.createElement('option');
    opt.value = s.id;
    const kindLabel = ct.srcKindMap[s.kind] || s.kind;
    opt.textContent = `${catalog?.sourceNames[s.id] || s.label} (${kindLabel})`;
    sel.appendChild(opt);
  }
  if (prevVal) sel.value = prevVal;
}

function renderNoAccountState() {
  const ct = COSM_T();
  $('cAccKpiGrid').innerHTML = '';
  $('cColCountInfo').textContent = '';
  $('cColBody').innerHTML = `<tr><td colspan="6" class="cosm-col-empty">${esc(ct.colNoAcc)}</td></tr>`;
}

function populateAccountsDropdown() {
  const sel = $('cAccSelect');
  if (!sel) return;
  if (!cosmAccounts || cosmAccounts.length === 0) {
    sel.innerHTML = `<option value="">${esc(COSM_T().noAccs)}</option>`;
    collectionRequest.cancel();
    cosmSelectedAccount = '';
    cosmLastAccountData = null;
    renderNoAccountState();
    syncCosmDisabledStates();
    return;
  }
  if (!cosmSelectedAccount || !cosmAccounts.includes(cosmSelectedAccount))
    cosmSelectedAccount = cosmAccounts[0];
  if (cosmCurrentSub !== 'collection' && cosmLastAccountData?.account !== cosmSelectedAccount) clearCollection();
  sel.innerHTML = cosmAccounts.map(a =>
    `<option value="${esc(a)}" ${a === cosmSelectedAccount ? 'selected' : ''}>${esc(a)}</option>`
  ).join('');
  syncCosmDisabledStates();
  if (cosmCurrentSub === 'collection') loadAccountCollection();
}

async function refreshCosmAccounts() {
  const current = accountListRequest.begin();
  const res = await apiRequest('/api/cosmetics/accounts', undefined, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  cosmAccounts = data.accounts || [];
  populateAccountsDropdown();
}

function clearCollection() {
  collectionRequest.cancel();
  cosmLastAccountData = null;
  syncAccountActions();
  $('cAccKpiGrid').innerHTML = '';
  $('cColCountInfo').textContent = '';
  $('cColBody').innerHTML = '';
}

async function loadAccountCollection() {
  clearCollection();
  const account = cosmSelectedAccount;
  const current = collectionRequest.begin();
  if (!account) {
    renderNoAccountState();
    return;
  }
  const stopSkel = typeof bsDelayedSkeleton === 'function' ? bsDelayedSkeleton($('cColBody'), 'mtx') : () => {};
  const params = new URLSearchParams({
    name: account,
    filter: $('cColFilter').value || 'all',
    source: $('cColSource').value || '',
    petTier: $('cColPetTier')?.value || '',
    q: $('cColSearch').value.trim(),
    limit: '150'
  });
  const res = await apiRequest('/api/cosmetics/account?' + params.toString(), undefined, current);
  stopSkel();
  if (!current() || account !== cosmSelectedAccount || !res.ok || res.data.account !== account) return;
  const data = res.data;
  cosmLastAccountData = data;
  renderCollectionMode();
  renderAccountStats(data.stats);
  renderAccountItems(data.items || [], data.totalMatched || 0);
  syncAccountActions();
}

// Use the applied server snapshot. An unsaved toggle must never change account access.
function dropsEnabled() {
  return cosmLastAccountData?.dropsEnabled ?? cosmConfig?.drops?.enabled ?? false;
}

function renderCollectionMode() {
  const ct = COSM_T(), on = dropsEnabled();
  const note = $('cAccessNote');
  note.classList.toggle('is-open', !on);
  note.innerHTML = on ? esc(ct.dropOn) : `<strong>${esc(ct.allOpen)}</strong> ${esc(ct.dropOff)}`;
  $('optCFiltOwned').textContent = on ? ct.filtOwned : ct.dropped;
  $('optCFiltMissing').textContent = on ? ct.filtMissing : ct.notDropped;
  $('thCColAction').textContent = on ? ct.thColAction : ct.progress;
}

function renderAccountStats(st) {
  if (!st) return;
  const ct = COSM_T();
  const tier = st.autoLootEnabled === false ? ct.disabled
    : st.isOnline === false && !dropsEnabled() ? ct.noTier : ct.kpiTierVal(st.estimatedTier);
  const cards = [
    [ct.kpiCosm, st.ownedCosmetics, st.totalCosmetics],
    [ct.kpiHo, st.ownedHideouts, st.totalHideouts],
    [ct.kpiPets, st.ownedPets, st.totalPets]
  ].map(([label, owned, total]) => [ct.progress + ' · ' + label, owned + ' / ' + total]);
  cards.push([st.isOnline === false ? ct.estimate : ct.kpiTier, tier]);
  $('cAccKpiGrid').innerHTML = cards.map(([title, value]) =>
    `<div class="calc-card"><div class="calc-title">${esc(title)}</div><div class="calc-val">${esc(value)}</div></div>`
  ).join('');
}

function tierCollectTooltip(tierIdx) {
  const ct = COSM_T();
  const tiers = (cosmConfig?.pets?.tiers) || [];
  const t = tiers[tierIdx];
  if (!t) return ct.petTierShort[tierIdx] || '';
  const cats = CAT_FIELDS.filter(cf => t[cf]).map(cf => ct.cats[cf]);
  return `${ct.petTierShort[tierIdx]} · ${ct.petTierCollects} ${cats.length ? cats.join(', ') : '—'}`;
}

function renderAccountItems(items, totalMatched) {
  const ct = COSM_T();
  $('cColCountInfo').textContent = ct.colCountFmt(items.length, totalMatched);
  if (items.length === 0) {
    $('cColBody').innerHTML = `<tr><td colspan="6" class="cosm-col-empty">${esc(ct.colEmpty)}</td></tr>`;
    return;
  }
  $('cColBody').innerHTML = items.map(it => {
    const statusBadge = !dropsEnabled()
      ? `<span class="badge ok">${esc(ct.stOpen)}</span>`
      : it.free
      ? `<span class="badge">${esc(ct.stFree)}</span>`
      : it.owned
        ? `<span class="badge ok">${esc(ct.stOwned)}</span>`
        : `<span class="badge">${esc(ct.stLocked)}</span>`;
    const btnHtml = it.free
      ? ''
      : it.owned
        ? `<button type="button" class="btn-sm danger" data-cact="revoke" data-ctype="${esc(it.type)}" data-chash="${it.hash}" data-crow="${it.row}">${esc(ct.btnRevoke)}</button>`
        : `<button type="button" class="btn-sm primary" data-cact="grant" data-ctype="${esc(it.type)}" data-chash="${it.hash}" data-crow="${it.row}">${esc(ct.btnGrant)}</button>`;
    const catalog = lang === 'ru' ? COSM_CATALOG_RU : null;
    const kindText = catalog?.itemKindMap[it.kind] || it.kind;
    const srcText = catalog?.srcLabelMap[it.sourceLabel] || catalog?.sourceNames[it.source] || it.sourceLabel;
    const tierBadge = it.isPet && it.petTier >= 1
      ? `<span class="pet-tier-badge is-tier-${it.petTier}" title="${esc(tierCollectTooltip(it.petTier))}">${esc(ct.petTierShort[it.petTier] || ('T' + it.petTier))}</span>`
      : '';
    const valHtml = `${it.value || '—'}${tierBadge ? ` ${tierBadge}` : ''}`;
    return `
      <tr>
        <td><strong>${esc(it.name)}</strong>${it.isPet ? ` <span class="badge">${esc(ct.badgePet)}</span>` : ''}</td>
        <td class="cosm-col-kind">${esc(kindText)}</td>
        <td>${esc(srcText)}</td>
        <td class="cosm-col-val">${valHtml}</td>
        <td>${statusBadge}</td>
        <td>${btnHtml}</td>
      </tr>
    `;
  }).join('');

  const collection = cosmLastAccountData;
  $('cColBody').querySelectorAll('[data-cact]').forEach(btn => {
    btn.onclick = () => collection === cosmLastAccountData && runAccountAction(btn.dataset.cact, btn.dataset.ctype, parseInt(btn.dataset.chash, 10) || 0, parseInt(btn.dataset.crow, 10) || 0);
  });
}

async function runAccountAction(action, type, hash, row) {
  if (!canEditCollection()) return;
  const account = cosmLastAccountData.account;
  if (action === 'grant_all' && !(await bsConfirm(COSM_T().confirmGrantAll(account)))) return;
  if (action === 'reset' && !(await bsConfirm(COSM_T().confirmResetAcc(account)))) return;
  pendingAccountActions.add(account);
  syncAccountActions();
  const current = () => cosmSelectedAccount === account;
  try {
    const res = await apiRequest('/api/cosmetics/account/action', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ account, action, type, hash, row })
    }, current);
    if (!current() || !res.ok || res.data.account !== account) return;
    toast(COSM_T().toastActionOk);
    await loadAccountCollection();
  } finally {
    pendingAccountActions.delete(account);
    syncAccountActions();
  }
}

function wireCosmeticsEvents() {
  document.querySelectorAll('#panelCosmetics .subtab').forEach(b => {
    b.onclick = () => switchCosmSubtab(b.dataset.csub);
  });
  $('btnSaveCosmetics').onclick = saveCosmetics;
  studioNav.register('cosmetics', { save: saveCosmetics, discard: discardCosmetics });
  $('btnResetCosmetics').onclick = resetCosmetics;
  $('cDropsEnabled').onchange = syncCosmDisabledStates;
  $('cDropMode').onchange = syncCosmDisabledStates;
  $('cPriceWeights').onchange = syncCosmDisabledStates;
  $('cFpbEnabled').onchange = syncCosmDisabledStates;
  $('cPetsEnabled').onchange = syncCosmDisabledStates;
  $('cThematicOn').onchange = syncCosmDisabledStates;
  $('cProgMode').onchange = updateProgModeVisibility;
  $('cAccSelect').onchange = e => { cosmSelectedAccount = e.target.value; syncCosmDisabledStates(); loadAccountCollection(); };
  $('btnCRefreshAccs').onclick = refreshCosmAccounts;
  $('btnCGrantAll').onclick = () => runAccountAction('grant_all', null, 0, 0);
  $('btnCResetAcc').onclick = () => runAccountAction('reset', null, 0, 0);
  $('cColFilter').onchange = loadAccountCollection;
  $('cColSource').onchange = loadAccountCollection;
  if ($('cColPetTier')) $('cColPetTier').onchange = loadAccountCollection;
  $('cTiersBody')?.addEventListener('input', e => {
    if (e.target.matches('[data-tfield="minPetValue"]')) renderPetTierDistribution();
  });
  $('cChancesBody')?.addEventListener('input', e => {
    if (!e.target.matches('[data-cdrop]')) return;
    const field = e.target.dataset.cdrop;
    const out = document.querySelector(`#cChancesBody [data-cdrop-pct="${CSS.escape(field)}"]`);
    if (!out) return;
    const n = e.target.valueAsNumber;
    out.textContent = formatOneInPct(n, COSM_T().chanceOff);
    out.classList.toggle('is-off', !Number.isFinite(n) || n <= 0);
  });
  ['cFpbBoss', 'cFpbRare', 'cFpbBox'].forEach(id => {
    $(id)?.addEventListener('input', updateFpbChancePcts);
  });
  $('cColSearch').oninput = () => {
    clearCollection();
    collectionRequest.schedule(loadAccountCollection, 200);
  };
}

window.COSM_I18N = COSM_I18N;
window.loadCosmetics = loadCosmetics;
window.applyLangCosmetics = applyLangCosmetics;
window.wireCosmeticsEvents = wireCosmeticsEvents;
window.switchCosmSubtab = switchCosmSubtab;
})();
