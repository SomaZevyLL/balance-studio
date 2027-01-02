// ===== TAB 9: COSMETICS & PETS (P3.1 UNIFIED T0-T6 TIERS, MYSTERY BOXES, PURE DOM) =====
var cosmeticsLoaded = false;
(() => {
let cosmConfig = null;
let cosmCatalog = null;
let cosmAccounts = [];
let cosmCurrentSub = 'drops';
let cosmSelectedAccount = '';
const accountListRequest = latestRequest();
const collectionRequest = latestRequest();
const catalogBrowserRequest = latestRequest();
const pendingAccountActions = new Set();
let cosmLastAccountData = null;

// Draft override maps (kept live before Save so browser, Mystery Box table, and T0..T6 preview stay in sync)
let draftItemOverrides = {};
let draftKindOverrides = {};
let draftShopTagOverrides = {};
let draftItemMeta = {}; // id -> { value, kind, shopTagId, shopTagGroup, flags }
let catPage = 1;
let catTotalPages = 1;
let catLastData = null;

const COSM_I18N = {
  ru: {
    pageTitle: 'Косметика и питомцы',
    pageSub: 'Единая шкала тиров T0–T6 для всей косметики, убежищ и коробок + умный автосбор питомцами. В игре: /cosmetics, /pet, /bs_cosmetics.',
    save: 'Сохранить настройки',
    reset: 'Сбросить по умолчанию',
    subDrops: 'Дроп косметики',
    subPets: 'Питомцы и Автосбор',
    subCollection: 'Коллекция аккаунтов (Админ)',
    modelTitle: 'Модель персонажа',
    modelOn: 'Включить смену модели',
    modelHint: 'Меняет внешность и анимации. Класс, пассивные умения и восхождение сохраняются.',
    modelDefault: 'Модель по умолчанию',
    modelOptions: ['Исходный класс', 'Дикарь', 'Ведьма', 'Дворянка', 'Охотница', 'Гладиатор', 'Бандит', 'Жрец'],
    modelCommand: 'Разрешить игрокам /model',
    modelReload: 'Применять сразу в безопасных хабах',
    modelUsage: "/model 0…6 выбирает модель. /model default отключает подмену BS для персонажа. Другие моды могут назначить свою модель. /model reset возвращает настройку BS. /model покажет выбор и итог сервера. В бою смена произойдёт при следующем переходе.",
    dropsTitle: 'Прогрессия выпадения косметики',
    dropsDesc: 'Когда включено — игроки выбивают косметику, питомцев, убежища и (опционально) коробки с монстров, боссов и ларцов. При выключении возвращается полный доступ.',
    dropsEnabled: 'Включить дроп косметики',
    dropMode: 'Режим выпадения',
    dropHybrid: 'Гибридный (таргет + случайный)',
    dropTarget: 'Только таргет-фарм по источникам',
    dropBox: 'Только случайная добыча',
    dropModeHlp: "Одна проверка за убийство, включая обе коробки. Берётся наибольший шанс, при успехе источник выбирается с весом 1/N. Бонус первых питомцев проверяется отдельно.",
    rollMode: 'Режим расчёта шансов (T0–T6)',
    rollTiered: 'По тирам T0–T6 (двухступенчатый)',
    rollLegacy: 'Наследие по цене (экспонент)',
    rollModeHlp: 'По тирам: сначала выбирается непустой тир T0–T6 по весу, затем предмет внутри тира. Наследие: старая формула по цене.',
    intraTierPrice: 'Внутритировый модификатор по цене',
    intraTierStrength: 'Сила цены внутри тира',
    intraTierStrengthHlp: '0 = только вес предмета внутри тира, 0.25–1.0 = более дорогие внутри тира чуть реже.',
    priceStrength: 'Сила экспонента цены (наследие)',
    priceStrengthHlp: '0 = отключает поправку по цене (остаются базовые веса предмета и типа), 1.0 = стандарт (дорогие реже), 2.0+ = редчайшие дорогие скины.',
    leagueMult: 'Множитель лиговых монстров (×)',
    leagueMultHlp: 'Увеличивает шанс тематической награды с монстров Разлома, Легиона, Делириума и других лиг.',
    scaleIiq: "Масштабировать шанс по Quantity броска убийства",
    priceWeights: 'Веса по цене магазина (режим наследия)',
    boxHideouts: 'Включать убежища в случайный дроп',
    noticeChat: 'Анонс в чат при разблокировке',
    noticeInGame: 'Всплывающее уведомление в игре',
    tierSysTitle: 'Единая шкала тиров косметики T0 (топ) → T6 (база)',
    tierSysDesc: 'Пороги цены и веса тиров для двухступенчатой выборки. Число предметов и итоговый % пересчитываются мгновенно.',
    thTSysTier: 'Тир',
    thTSysMinVal: 'Цена от',
    thTSysWeight: 'Вес тира',
    thTSysCount: 'Предметов',
    thTSysChance: 'Шанс тира',
    tierSysFoot: (total, drop, excl) => `Всего в каталоге: ${total} · В дроп-пуле: ${drop} · Исключено: ${excl}`,
    pricelessTitle: 'Бесценные предметы (ивенты, гонки, достижения)',
    pricelessDesc: 'Классификация предметов с ценой 0 по тегам магазина (ShopTag) из каталога игры.',
    pricelessNote: 'Просроченные (Expired) питомцы и 26 ложных записей без механики открытия автоматически исключены из дропа. Неизвестные бесценные без ShopTag помечаются значком неопределённости.',
    pricelessGroups: {
      race: { name: 'Гонки (RaceRewards)', sub: 'Альтернативные арты и награды гонок' },
      challenge: { name: 'Испытания лиг (ChallengeRewards)', sub: 'Награды за испытания лиг' },
      supporter_prestige: { name: 'Престижные Supporter', sub: 'Release, PoE 2, Atlas, Oriath и др.' },
      kirac_vault: { name: 'Хранилище Кирака (Kirac\'s Vault)', sub: 'Награды боевого пропуска Кирака' },
      core_supporter: { name: 'Core Supporter (2021–2024)', sub: 'Серии Core 2021–2024' },
      seasonal_event: { name: 'Сезонные и ивентовые', sub: 'Лиговые и тематические ShopTag' },
      promo_misc: { name: 'Промо и прочие (Misc)', sub: 'MiscellaneousTheme / EffectsTheme' },
      consumable: { name: 'Расходники (ConsumableTheme)', sub: 'Фейерверки и прочие расходники' },
      unknown: { name: 'Неизвестные бесценные (fallback)', sub: 'Без ShopTag — помечаются в каталоге' }
    },
    mbTitle: 'Загадочные коробки (Mystery Boxes)',
    mbDesc: 'По умолчанию выключено. 98 настоящих коробок из каталога игры (включая Blade Soul Box и Skadi Pet Bowl Box), с атомарным открытием без дублей и потери награды.',
    allowBoxes: 'Включить выпадение коробок',
    mbBadgeFmt: n => `${n} коробок в каталоге`,
    mbDefaultTier: 'Базовый тир коробок',
    mbRewardMin: 'Мин. тир награды (самый редкий)',
    mbRewardMax: 'Макс. тир награды (самый частый)',
    mbPreventDupes: 'Защита от дубликатов при открытии',
    mbAllowPets: 'Разрешить питомцев в коробках',
    mbAllowHideouts: 'Разрешить убежища в коробках',
    mbUseCustomWeights: 'Свои веса тиров для содержимого коробок',
    mbCustomWeightsTitle: 'Веса тиров T0–T6 внутри Mystery Box',
    mbChancesTitle: 'Шансы выпадения коробок по источникам (1 из N, 0 = выкл.)',
    mbListTitle: 'Реальные коробки (индивидуальный тир / исключение)',
    mbListSearchPh: 'Поиск коробки по названию...',
    thMbName: 'Коробка',
    thMbTier: 'Итоговый тир',
    thMbOverride: 'Оверрайд',
    browserTitle: 'Браузер каталога и ручные тиры (HO / Бесценные / Питомцы / Коробки)',
    browserDesc: 'Приоритет: Ручной override (предмет → категория → ShopTag) → ShopTag бесценных → пороги цены → fallback.',
    browserResetOverrides: 'Сбросить ручные тиры',
    bulkKindLbl: 'Категория:',
    bulkTagLbl: 'ShopTag:',
    bulkApply: 'Применить',
    bulkSelectKindPh: '— выбрать категорию —',
    bulkSelectTagPh: '— выбрать ShopTag —',
    browserSearchPh: 'Поиск по названию, типу, ShopTag или источнику...',
    scopeAll: 'Весь каталог',
    scopeHo: 'Убежища (HO)',
    scopePets: 'Питомцы',
    scopePriceless: 'Бесценные (0)',
    scopeBoxes: 'Коробки (Mystery Boxes)',
    scopeOverridden: 'Изменённые вручную',
    catTierAll: 'Все тиры T0–T6',
    catTierExcl: 'Исключённые',
    catShopTagAll: 'Все ShopTag',
    catKindAll: 'Все категории',
    catHoHint: 'Все 75 покупных убежищ в каталоге имеют одинаковую базовую цену 600 (по умолчанию попадают в T1). Настройте индивидуальные тиры убежищ ниже или задайте правило для категории Hideout.',
    thCatName: 'Предмет',
    thCatKind: 'Категория',
    thCatVal: 'Цена',
    thCatTier: 'Тир',
    thCatOrigin: 'Источник тира',
    thCatOverride: 'Переопределение',
    ovAuto: 'Авто',
    ovExclude: 'Исключить',
    originLabels: {
      manual_item: 'Вручную (предмет)',
      manual_kind: 'Вручную (категория)',
      manual_shoptag: 'Вручную (ShopTag)',
      shoptag: 'ShopTag',
      price: 'Цена',
      box_default: 'Коробка',
      fallback: 'Fallback (без тега)',
      excluded: 'Исключён'
    },
    badgeUncertain: 'Неопределённый',
    badgeHo600: 'База 600 — настройте тир',
    badgeBox: 'Коробка',
    pagePrev: '← Назад',
    pageNext: 'Вперёд →',
    catPageFmt: (p, tp, tot) => `Стр. ${p} из ${tp} · найдено: ${tot}`,
    chancesTitle: 'Шансы выпадения косметики («1 из N» + процент)',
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
    alwaysOwned: 'Всегда открытая косметика (через запятую)',
    alwaysOwnedPh: 'Например: Invisible Buff Effect, Wrangler Pet',
    alwaysOwnedHlp: 'Точные названия из каталога, которые будут доступны всем игрокам сразу.',
    petsTitle: 'Умный автосбор питомцем',
    petsDesc: 'Подбор золота, валюты, скарабов, карт, уников и др. с поддержкой 2 слотов, независимыми порогами тиров T0–T6 и авто-депозитом в личный сундук. Команда /pet.',
    petsEnabled: 'Включить автосбор питомцем',
    progMode: 'Режим прогрессии',
    progTiered: 'Прогрессия по тирам T0–T6 (синергия)',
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
    autoDepTitle: 'Авто-депозит в личный сундук',
    autoDepDesc: 'Отправляет подобранные питомцем предметы напрямую в личный сундук (приоритеты игрока → affinity → обычная личная вкладка). Золото всегда идёт в баланс аккаунта.',
    autoDepEnabled: 'Включить авто-депозит',
    autoDepAllowSsf: 'Разрешить в SSF',
    autoDepRequireOptIn: 'Требовать согласие игрока (/pet deposit)',
    autoDepNormalTab: 'Резерв: обычная личная вкладка (если нет affinity)',
    autoDepFallback: 'При полном сундуке',
    autoDepFbInv: 'В инвентарь (иначе на земле)',
    autoDepFbGround: 'Оставлять на земле',
    autoDepTelTitle: 'Телеметрия сессии:',
    autoDepTelDeposited: (items, units) => `В сундук: ${items} (${units} шт.)`,
    autoDepTelFbInv: n => `В инвентарь: ${n}`,
    autoDepTelFbGround: n => `На земле: ${n}`,
    autoDepTierToggle: 'Вкл. на тире',
    autoDepLootOffTip: 'Выключено в основном автосборе этого тира — не будет депонироваться',
    noPetTitle: 'Профиль «Без питомца»',
    noPetDesc: 'Отдельный профиль, когда на персонаже не надет ни один питомец (не пересекается с тиром T0!).',
    noPetAutoDepNote: 'Авто-депозит в личный сундук недоступен без надетого питомца.',
    noPetBadge: 'Без питомца',
    noPetRange: 'Радиус (5–120)',
    noPetSpeed: 'Скорость (×)',
    noPetInstant: 'Аура без питомца',
    noPetInstantHlp: 'Мгновенный сбор без питомца, без авто-депозита. Если категории пусты, включится базовая валюта.',
    pickupDelay: 'Задержка подбора (с)',
    pickupDelayHlp: 'От 0 до 10 с после появления предмета. Проверить добычу рядом можно командой /pet nearby.',
    petRules: 'Правила для отдельных предметов',
    petRulesHlp: 'Имя или MetadataId и минимальный размер стопки. 0 запрещает подбор. ID важнее имени. Действуют выбранные категории.',
    petRuleAdd: '+ Правило', petRuleRemove: 'Удалить', petRuleName: 'Имя или MetadataId', petRuleMin: 'Минимум (0–65535)',
    petRuleBad: 'Укажите разные непустые имена или MetadataId и целые значения от 0 до 65535. Допускается до 256 правил.',
    tiersTitle: 'Профили питомцев T0 (лучший) → T6 (базовый)',
    tiersHlp: 'Пороги цены питомцев настраиваются независимо от остальной косметики (ручные оверрайды отдельных питомцев сохраняют высший приоритет). Автосбор и авто-депозит определяются строго тиром надетого питомца.',
    thTier: 'Тир',
    thMinVal: 'Порог цены (петы)',
    thRange: 'Радиус',
    thSpeed: 'Скорость (×)',
    thInst: 'Мгнов.',
    thCats: 'Категории автосбора',
    thAutoDep: 'Авто-депозит',
    tierNames: [
      'T0 · Мифический',
      'T1 · Убер',
      'T2 · Очень редкий',
      'T3 · Редкий',
      'T4 · Необычный',
      'T5 · Обычный',
      'T6 · Базовый'
    ],
    tierShort: ['T0', 'T1', 'T2', 'T3', 'T4', 'T5', 'T6'],
    petTierAll: 'Все тиры (T0–T6)',
    petTierDistTitle: 'Питомцев в каталоге по пет-шкале T0–T6:',
    petTierCollects: 'Собирает:',
    freeTitle: 'Настройки свободного режима (любой надетый питомец)',
    freeRange: 'Радиус подбора (5–120)',
    freeSpeed: 'Скорость питомца (×)',
    freeInstant: 'Мгновенный подбор',
    freeAutoDep: 'Авто-депозит (свободный режим)',
    freeAutoDepOn: 'Включить авто-депозит в свободном режиме',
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
    adCats: {
      currency: 'Валюта',
      essences: 'Эссенции',
      divinationCards: 'Гад. карты',
      scarabs: 'Скарабеи',
      fragments: 'Фрагменты',
      maps: 'Карты',
      uniques: 'Уники',
      rares: 'Редкие'
    },
    accSelect: 'Аккаунт:',
    refreshAccs: 'Обновить',
    grantAll: 'Выдать всё',
    resetAcc: 'Сбросить прогресс',
    kpiCosm: 'Косметика',
    kpiHo: 'Убежища',
    kpiPets: 'Питомцы',
    kpiBoxes: 'Коробки',
    kpiTier: 'Тир питомца',
    kpiTierFmt: tier => tier === null ? 'Без питомца' : `T${tier}`,
    colSearchPh: 'Поиск «где выбить» по названию, типу или источнику...',
    filtAll: 'Всё',
    filtPets: 'Только питомцы',
    filtOwned: 'Открытые',
    filtMissing: 'Неоткрытые',
    filtHideouts: 'Убежища',
    filtBoxes: 'Коробки (Mystery Boxes)',
    srcAll: 'Все источники',
    srcBosses: 'Только боссы',
    srcLeagues: 'Только лиги',
    srcMaps: 'Только карты (биомы)',
    thColName: 'Название',
    thColKind: 'Тип',
    thColSource: 'Где выбить',
    thColVal: 'Цена / Тир',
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
    toastOverridesCleared: 'Ручные оверрайды тиров очищены (нажмите «Сохранить» для применения).',
    confirmReset: 'Сбросить все настройки «Косметики и питомцев» по умолчанию?',
    confirmResetOverrides: 'Сбросить все ручные переопределения тиров (предметы, категории и ShopTag)?',
    confirmGrantAll: acc => `Выдать ВСЮ косметику и убежища аккаунту «${acc}»?`,
    confirmResetAcc: acc => `Полностью сбросить коллекцию аккаунта «${acc}»?`
  },
  en: {
    pageTitle: 'Cosmetics & Pets',
    pageSub: 'Unified T0–T6 rarity tier scale for all cosmetics, hideouts & mystery boxes + smart pet auto-loot. In-game: /cosmetics, /pet, /bs_cosmetics.',
    save: 'Save Settings',
    reset: 'Reset to Defaults',
    subDrops: 'Cosmetic Drops',
    subPets: 'Pets & Auto-Loot',
    subCollection: 'Account Collection (Admin)',
    modelTitle: 'Character model',
    modelOn: 'Enable model switching',
    modelHint: 'Changes appearance and animations. Class, passives and Ascendancy stay the same.',
    modelDefault: 'Default model',
    modelOptions: ['Original class', 'Marauder', 'Witch', 'Scion', 'Ranger', 'Duelist', 'Shadow', 'Templar'],
    modelCommand: 'Allow players to use /model',
    modelReload: 'Apply immediately in safe hubs',
    modelUsage: "/model 0…6 selects a model. /model default skips BS for this character. Other mods may still set a model. /model reset uses the BS setting. /model shows the choice and server result. In combat the change applies on the next area entry.",
    dropsTitle: 'Cosmetic Drops Progression',
    dropsDesc: 'When enabled, players unlock cosmetics, pets, hideouts, and (optionally) mystery boxes from monsters, bosses, and strongboxes. Turning it off restores full access.',
    dropsEnabled: 'Enable Cosmetic Drops',
    dropMode: 'Drop Mode',
    dropHybrid: 'Hybrid (target farming + random drops)',
    dropTarget: 'Target farming by source only',
    dropBox: 'Random drops only',
    dropModeHlp: "One roll per kill, including both boxes. The highest chance wins, then a source is selected with weight 1/N. First-Pet Boost rolls separately.",
    rollMode: 'Drop Roll Mode (T0–T6)',
    rollTiered: 'Tiered T0–T6 (two-stage roll)',
    rollLegacy: 'Legacy price exponent',
    rollModeHlp: 'Tiered: first rolls a non-empty T0–T6 tier by weight, then picks an item inside it. Legacy: original price-exponent formula.',
    intraTierPrice: 'Intra-tier price modifier',
    intraTierStrength: 'Intra-tier price strength',
    intraTierStrengthHlp: '0 = item weight only inside the tier, 0.25–1.0 = pricier items slightly rarer inside the same tier.',
    priceStrength: 'Legacy Price Exponent Strength',
    priceStrengthHlp: '0 = disables price scaling (base item & category weights still apply), 1.0 = standard (pricier rarer), 2.0+ = ultra-rare expensive skins.',
    leagueMult: 'League Monster Multiplier (×)',
    leagueMultHlp: 'Boosts target-farm chance from league monsters (Breach, Legion, Delirium, etc.).',
    scaleIiq: "Scale chance by the kill roll’s Quantity",
    priceWeights: 'Weight random drops by shop price (legacy)',
    boxHideouts: 'Include hideouts in random drops',
    noticeChat: 'Announce unlocks in chat',
    noticeInGame: 'In-game unlock toast popup',
    tierSysTitle: 'Unified Cosmetic Tier Scale T0 (Top) → T6 (Base)',
    tierSysDesc: 'Configurable price thresholds and two-stage tier weights. Item counts and final % odds update instantly.',
    thTSysTier: 'Tier',
    thTSysMinVal: 'Min Price',
    thTSysWeight: 'Tier Weight',
    thTSysCount: 'Items',
    thTSysChance: 'Tier Odds',
    tierSysFoot: (total, drop, excl) => `Total catalog: ${total} · Droppable pool: ${drop} · Excluded: ${excl}`,
    pricelessTitle: 'Priceless Items (Events, Races, Challenges)',
    pricelessDesc: 'Classification of value=0 items using game catalog ShopTags.',
    pricelessNote: 'Expired pets and 26 unopenable legacy entries are automatically excluded. Unknown priceless items without a ShopTag carry an uncertainty badge.',
    pricelessGroups: {
      race: { name: 'Race Rewards (RaceRewards)', sub: 'Alternate art & race season rewards' },
      challenge: { name: 'League Challenges (ChallengeRewards)', sub: 'League challenge rewards' },
      supporter_prestige: { name: 'Prestige Supporter', sub: 'Release, PoE 2, Atlas, Oriath, etc.' },
      kirac_vault: { name: "Kirac's Vault (KiracsVaultTheme)", sub: "Kirac's Vault pass rewards" },
      core_supporter: { name: 'Core Supporter (2021–2024)', sub: 'Core 2021–2024 supporter packs' },
      seasonal_event: { name: 'Seasonal & Event', sub: 'League & seasonal ShopTags' },
      promo_misc: { name: 'Promo & Misc', sub: 'MiscellaneousTheme / EffectsTheme' },
      consumable: { name: 'Consumables (ConsumableTheme)', sub: 'Fireworks & consumable tags' },
      unknown: { name: 'Unknown Priceless (Fallback)', sub: 'Missing ShopTag — flagged in browser' }
    },
    mbTitle: 'Mystery Boxes',
    mbDesc: 'Disabled by default. 98 verified boxes from the game catalog (including Blade Soul Box & Skadi Pet Bowl Box), with atomic single-open & persistent rewards.',
    allowBoxes: 'Enable Mystery Box Drops',
    mbBadgeFmt: n => `${n} verified boxes`,
    mbDefaultTier: 'Default Box Tier',
    mbRewardMin: 'Min Reward Tier (Rarest)',
    mbRewardMax: 'Max Reward Tier (Most Common)',
    mbPreventDupes: 'Prevent duplicates on open',
    mbAllowPets: 'Allow pets inside boxes',
    mbAllowHideouts: 'Allow hideouts inside boxes',
    mbUseCustomWeights: 'Custom reward tier weights for boxes',
    mbCustomWeightsTitle: 'Custom T0–T6 Reward Weights Inside Mystery Boxes',
    mbChancesTitle: 'Mystery Box Drop Chances by Source (1 in N, 0 = off)',
    mbListTitle: 'Verified Mystery Boxes (Per-Box Tier / Exclude)',
    mbListSearchPh: 'Search mystery box by name...',
    thMbName: 'Mystery Box',
    thMbTier: 'Resolved Tier',
    thMbOverride: 'Override',
    browserTitle: 'Catalog Browser & Manual Tier Overrides (Hideouts / Priceless / Pets / Boxes)',
    browserDesc: 'Strict priority: Manual override (item → category → ShopTag) → Priceless ShopTag → Price thresholds → Fallback.',
    browserResetOverrides: 'Clear Manual Overrides',
    bulkKindLbl: 'Category:',
    bulkTagLbl: 'ShopTag:',
    bulkApply: 'Apply',
    bulkSelectKindPh: '— select category —',
    bulkSelectTagPh: '— select ShopTag —',
    browserSearchPh: 'Search by name, category, ShopTag, or source...',
    scopeAll: 'Full Catalog',
    scopeHo: 'Hideouts (HO)',
    scopePets: 'Pets',
    scopePriceless: 'Priceless (0)',
    scopeBoxes: 'Mystery Boxes',
    scopeOverridden: 'Manually Overridden',
    catTierAll: 'All Tiers T0–T6',
    catTierExcl: 'Excluded',
    catShopTagAll: 'All ShopTags',
    catKindAll: 'All Categories',
    catHoHint: 'All 75 shop hideouts share a uniform 600 base value (defaulting to T1). Customize individual hideout tiers below or apply a bulk Hideout category rule.',
    thCatName: 'Item',
    thCatKind: 'Category',
    thCatVal: 'Value',
    thCatTier: 'Tier',
    thCatOrigin: 'Tier Source',
    thCatOverride: 'Override',
    ovAuto: 'Auto',
    ovExclude: 'Exclude',
    originLabels: {
      manual_item: 'Manual (item)',
      manual_kind: 'Manual (category)',
      manual_shoptag: 'Manual (ShopTag)',
      shoptag: 'ShopTag',
      price: 'Price',
      box_default: 'Mystery Box',
      fallback: 'Fallback (untagged)',
      excluded: 'Excluded'
    },
    badgeUncertain: 'Uncertain',
    badgeHo600: 'Uniform 600 — customize tier',
    badgeBox: 'Box',
    pagePrev: '← Prev',
    pageNext: 'Next →',
    catPageFmt: (p, tp, tot) => `Page ${p} of ${tp} · matched: ${tot}`,
    chancesTitle: 'Cosmetic Drop Chances ("1 in N" + live %)',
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
    alwaysOwned: 'Always-owned cosmetics (comma-separated)',
    alwaysOwnedPh: 'e.g. Invisible Buff Effect, Wrangler Pet',
    alwaysOwnedHlp: 'Exact catalog names that remain unlocked for all players.',
    petsTitle: 'Smart Pet Auto-Loot',
    petsDesc: 'Auto-pickup for gold, currency, scarabs, maps, uniques & more with dual-slot support, independent T0–T6 pet thresholds, and personal-stash auto-deposit. Use /pet in game.',
    petsEnabled: 'Enable Pet Auto-Loot',
    progMode: 'Progression Mode',
    progTiered: 'Tiered Progression T0–T6 (Synergy)',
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
    autoDepTitle: 'Auto-Deposit to Personal Stash',
    autoDepDesc: 'Sends eligible pet pickups straight to personal stash (confirmed priorities → affinity → ordinary personal tab). Gold always goes to account balance.',
    autoDepEnabled: 'Enable Auto-Deposit',
    autoDepAllowSsf: 'Allow in SSF',
    autoDepRequireOptIn: 'Require player opt-in (/pet deposit)',
    autoDepNormalTab: 'Fallback to ordinary personal tab when no affinity tab fits',
    autoDepFallback: 'When stash is full',
    autoDepFbInv: 'To inventory (else ground)',
    autoDepFbGround: 'Leave on ground',
    autoDepTelTitle: 'Session telemetry:',
    autoDepTelDeposited: (items, units) => `Deposited: ${items} (${units} pcs)`,
    autoDepTelFbInv: n => `To inventory: ${n}`,
    autoDepTelFbGround: n => `Left on ground: ${n}`,
    autoDepTierToggle: 'Enable tier',
    autoDepLootOffTip: 'Disabled in this tier base auto-loot — will not auto-deposit',
    noPetTitle: 'No-Pet Profile',
    noPetDesc: 'Explicit profile used when no pet is equipped (strictly separate from T0!).',
    noPetAutoDepNote: 'Auto-deposit to personal stash is unavailable without an equipped pet.',
    noPetBadge: 'No pet',
    noPetRange: 'Range (5–120)',
    noPetSpeed: 'Speed (×)',
    noPetInstant: 'No-Pet Aura',
    noPetInstantHlp: 'Instant pickup without a pet. No auto-deposit. If no category is selected, basic currency is enabled.',
    pickupDelay: 'Pickup delay (s)',
    pickupDelayHlp: 'Wait 0 to 10 seconds after a drop appears. Use /pet nearby to check visible loot.',
    petRules: 'Per-item rules',
    petRulesHlp: 'Name or MetadataId and minimum stack size. Set 0 to block pickup. ID takes priority over name. Selected categories still apply.',
    petRuleAdd: '+ Rule', petRuleRemove: 'Remove', petRuleName: 'Item name or MetadataId', petRuleMin: 'Minimum (0–65535)',
    petRuleBad: 'Enter distinct, non-empty names or MetadataIds and whole numbers from 0 to 65535. Up to 256 rules.',
    tiersTitle: 'Pet Profiles T0 (Best) → T6 (Base)',
    tiersHlp: 'Pet price thresholds are configured independently from other cosmetics (manual per-pet overrides retain highest priority). Auto-loot and auto-deposit follow strictly the equipped pet tier.',
    thTier: 'Tier',
    thMinVal: 'Pet Min Price',
    thRange: 'Range',
    thSpeed: 'Speed (×)',
    thInst: 'Instant',
    thCats: 'Loot Categories',
    thAutoDep: 'Auto-Deposit',
    tierNames: [
      'T0 · Mythic',
      'T1 · Uber',
      'T2 · Very Rare',
      'T3 · Rare',
      'T4 · Uncommon',
      'T5 · Common',
      'T6 · Base'
    ],
    tierShort: ['T0', 'T1', 'T2', 'T3', 'T4', 'T5', 'T6'],
    petTierAll: 'All Tiers (T0–T6)',
    petTierDistTitle: 'Catalog pets across independent T0–T6 pet scale:',
    petTierCollects: 'Collects:',
    freeTitle: 'Free Mode Settings (any equipped pet)',
    freeRange: 'Pickup Range (5–120)',
    freeSpeed: 'Pet Speed (×)',
    freeInstant: 'Instant pickup',
    freeAutoDep: 'Auto-Deposit (Free Mode)',
    freeAutoDepOn: 'Enable auto-deposit in Free Mode',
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
    adCats: {
      currency: 'Currency',
      essences: 'Essences',
      divinationCards: 'Div. Cards',
      scarabs: 'Scarabs',
      fragments: 'Fragments',
      maps: 'Maps',
      uniques: 'Uniques',
      rares: 'Rares'
    },
    accSelect: 'Account:',
    refreshAccs: 'Refresh',
    grantAll: 'Grant All',
    resetAcc: 'Reset Progress',
    kpiCosm: 'Cosmetics',
    kpiHo: 'Hideouts',
    kpiPets: 'Pets',
    kpiBoxes: 'Boxes',
    kpiTier: 'Pet Tier',
    kpiTierFmt: tier => tier === null ? 'No pet' : `T${tier}`,
    colSearchPh: 'Search "where to farm" by name, kind, or source...',
    filtAll: 'All',
    filtPets: 'Pets only',
    filtOwned: 'Owned',
    filtMissing: 'Missing',
    filtHideouts: 'Hideouts',
    filtBoxes: 'Mystery Boxes',
    srcAll: 'All sources',
    srcBosses: 'Bosses only',
    srcLeagues: 'Leagues only',
    srcMaps: 'Maps (tilesets) only',
    thColName: 'Name',
    thColKind: 'Kind',
    thColSource: 'Where to Farm',
    thColVal: 'Value / Tier',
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
    toastOverridesCleared: 'Manual tier overrides cleared (click Save to persist).',
    confirmReset: 'Reset all Cosmetics & Pets settings to defaults?',
    confirmResetOverrides: 'Clear all manual tier overrides (items, categories, and ShopTags)?',
    confirmGrantAll: acc => `Grant ALL cosmetics & hideouts to account "${acc}"?`,
    confirmResetAcc: acc => `Reset ALL cosmetics progress for account "${acc}"?`
  }
};

function COSM_T() { return COSM_I18N[lang] || COSM_I18N.ru; }

const CAT_FIELDS = [
  'gold', 'basicCurrency', 'splinters', 'essences', 'divinationCards',
  'scarabs', 'fragments', 'specialCurrency', 'maps', 'uniques', 'rareJewels'
];

const AUTO_DEPOSIT_FIELDS = [
  'currency', 'essences', 'divinationCards', 'scarabs',
  'fragments', 'maps', 'uniques', 'rares'
];

const AUTO_DEPOSIT_LOOT_DEPS = {
  currency: ['basicCurrency', 'splinters', 'specialCurrency'],
  essences: ['essences'],
  divinationCards: ['divinationCards'],
  scarabs: ['scarabs'],
  fragments: ['fragments'],
  maps: ['maps'],
  uniques: ['uniques'],
  rares: ['rareJewels']
};

const DEFAULT_PET_MIN_PRICES = [550, 400, 280, 200, 150, 100, 1];

const PRICELESS_GROUP_KEYS = [
  'race', 'challenge', 'supporter_prestige', 'kirac_vault', 'core_supporter',
  'seasonal_event', 'promo_misc', 'consumable', 'unknown'
];

const CHANCE_ROWS = [
  { key: 'rowUber', tField: 'targetUberBoss', bField: 'boxUberBoss', mbField: 'uberBoss', rarity: 'uber' },
  { key: 'rowPinnacle', tField: 'targetPinnacle', bField: 'boxPinnacle', mbField: 'pinnacle', rarity: 'pinnacle' },
  { key: 'rowMapBoss', tField: 'targetMapBoss', bField: 'boxMapBoss', mbField: 'mapBoss', rarity: 'mapboss' },
  { key: 'rowUnique', tField: 'targetUnique', bField: 'boxUnique', mbField: 'unique', rarity: 'unique' },
  { key: 'rowRare', tField: 'targetRare', bField: 'boxRare', mbField: 'rare', rarity: 'rare' },
  { key: 'rowMagic', tField: 'targetMagic', bField: 'boxMagic', mbField: 'magic', rarity: 'magic' },
  { key: 'rowNormal', tField: 'targetNormal', bField: 'boxNormal', mbField: 'normal', rarity: 'normal' },
  { key: 'rowStrongbox', tField: 'targetStrongbox', bField: 'boxStrongbox', mbField: 'strongbox', rarity: 'strongbox' }
];

const DEFAULT_TIER_RULES = [
  { tier: 0, minValue: 1000, weight: 1 },
  { tier: 1, minValue: 600, weight: 3 },
  { tier: 2, minValue: 400, weight: 10 },
  { tier: 3, minValue: 280, weight: 30 },
  { tier: 4, minValue: 160, weight: 100 },
  { tier: 5, minValue: 80, weight: 300 },
  { tier: 6, minValue: 1, weight: 1000 }
];

// Pure DOM element factory (declarative createElement/textContent only)
function mkEl(tag, opts, ...children) {
  const node = document.createElement(tag);
  if (opts) {
    if (opts.className) node.className = opts.className;
    if (opts.text !== undefined) node.textContent = String(opts.text);
    if (opts.type) node.type = opts.type;
    if (opts.value !== undefined) node.value = String(opts.value);
    if (opts.checked !== undefined) node.checked = !!opts.checked;
    if (opts.disabled !== undefined) node.disabled = !!opts.disabled;
    if (opts.title !== undefined) node.title = String(opts.title);
    if (opts.placeholder !== undefined) node.placeholder = String(opts.placeholder);
    if (opts.colSpan !== undefined) node.colSpan = opts.colSpan;
    if (opts.attrs) {
      for (const [k, v] of Object.entries(opts.attrs)) {
        if (v !== undefined && v !== null) node.setAttribute(k, String(v));
      }
    }
    if (opts.dataset) {
      for (const [k, v] of Object.entries(opts.dataset)) {
        if (v !== undefined && v !== null) node.dataset[k] = String(v);
      }
    }
    if (opts.on) {
      for (const [ev, fn] of Object.entries(opts.on)) node.addEventListener(ev, fn);
    }
  }
  for (const ch of children) {
    if (ch === null || ch === undefined || ch === false) continue;
    node.append(typeof ch === 'string' || typeof ch === 'number' ? document.createTextNode(String(ch)) : ch);
  }
  return node;
}

function mkTierBadge(tier, excluded, useFullName = false) {
  const ct = COSM_T();
  if (excluded || tier === null || tier === undefined) {
    return mkEl('span', { className: 'cosm-tier-badge is-excluded', text: ct.ovExclude });
  }
  const t = Math.max(0, Math.min(6, Number(tier)));
  return mkEl('span', {
    className: `cosm-tier-badge is-t${t}`,
    text: useFullName ? (ct.tierNames[t] || `T${t}`) : `T${t}`
  });
}

function populateTierSelectOptions(sel, { includeAuto = false, includeExclude = false } = {}) {
  if (!sel) return;
  const ct = COSM_T();
  const prev = sel.value;
  const opts = [];
  if (includeAuto) opts.push(mkEl('option', { value: '', text: ct.ovAuto }));
  for (let i = 0; i < 7; i++) {
    opts.push(mkEl('option', { value: `T${i}`, text: ct.tierNames[i] || `T${i}` }));
  }
  if (includeExclude) opts.push(mkEl('option', { value: 'exclude', text: ct.ovExclude }));
  sel.replaceChildren(...opts);
  if (prev !== undefined && Array.from(sel.options).some(o => o.value === prev)) sel.value = prev;
}

function parseTierNum(raw) {
  if (raw === null || raw === undefined) return null;
  const s = String(raw).trim().toUpperCase();
  if (/^T[0-6]$/.test(s)) return parseInt(s[1], 10);
  if (/^[0-6]$/.test(s)) return parseInt(s, 10);
  return null;
}

function focusCosmeticChange(section, target) {
  if (target === 'bsOutfits') { window.bsFeatures.focus($('bsOutfits')); return; }
  if (section === 'collection') return highlightTargetElement($('cModelCard'));
  if (section !== 'pets') return highlightTargetElement($('cosmSubDrops').querySelector('.is-modified, .card'));
  const [group, key, child] = String(target || '').split('.');
  const fields = {
    Enabled: 'cPetsEnabled', PickupDelaySeconds: 'cPickupDelay', ProgressionMode: 'cProgMode', PickupMode: 'cPickupMode',
    ParallelDualPets: 'cParallelDual', ThematicBonusEnabled: 'cThematicOn', ThematicRangeBonusPct: 'cThemRangePct',
    ThematicSpeedBonusPct: 'cThemSpeedPct', IgnoreScrollsByDefault: 'cIgnoreScrolls', AllowPlayerInstantToggle: 'cAllowPlayerInstant',
    AutoDepositEnabled: 'cAutoDepEnabled', AutoDepositFallback: 'cAutoDepFallback', AutoDepositAllowInSsf: 'cAutoDepAllowSsf',
    AutoDepositNormalTabFallback: 'cAutoDepNormalTab', AutoDepositRequirePlayerOptIn: 'cAutoDepRequireOptIn',
    NoPetAura: 'cNoPetInstant', ItemRules: 'cPetRules', MapFilter: 'cMapFilterEnabled'
  };
  let field = $(fields[group] || 'cPetsEnabled');
  const camel = value => value ? value[0].toLowerCase() + value.slice(1) : '';
  if (/^T[0-6]$/.test(group)) {
    const inputs = [...document.querySelectorAll('#cTiersBody [data-tier="' + group[1] + '"]')];
    field = inputs.find(e => {
      const d = e.dataset;
      if (key === 'AutoDeposit') return child === 'Enabled' ? d.adEn != null : d.adCat === camel(child);
      if (key === 'MinPrice') return d.petMinPrice != null;
      return d.tfield === camel(key) || d.tcat === camel(key);
    }) || inputs[0];
  } else if (group === 'NoPet' || group === 'FreeMode') {
    const free = group === 'FreeMode';
    const suffix = { Range: 'Range', SpeedMultiplier: 'Speed', AllowInstant: 'Instant' }[key];
    if (suffix) field = $((free ? 'cFree' : 'cNoPet') + suffix);
    else if (key === 'AutoDeposit') field = child === 'Enabled' ? $('cFreeAutoDepOn')
      : document.querySelector('[data-freeadcat="' + CSS.escape(camel(child)) + '"]');
    else field = document.querySelector('[data-' + (free ? 'freecat' : 'nopetcat') + '="' + CSS.escape(camel(key)) + '"]');
  }
  if (!field?.getClientRects().length) field = $('cProgMode');
  field.focus({ preventScroll: true });
  highlightTargetElement(field.closest('tr, .field, label') || field);
}

function switchCosmSubtab(sub, opts = {}) {
  const valid = document.querySelector(`#panelCosmetics [data-csub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'drops';
  cosmCurrentSub = valid;
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'cosmetics', valid);
  document.querySelectorAll('#panelCosmetics .subtab').forEach(b => b.classList.toggle('active', b.dataset.csub === valid));
  $('cosmSubDrops').classList.toggle('hidden', valid !== 'drops');
  $('cosmSubPets').classList.toggle('hidden', valid !== 'pets');
  $('cosmSubCollection').classList.toggle('hidden', valid !== 'collection');
  window.bsFeatures.activate('cosmetics');
  if (!opts.skipLoad && studioNav.currentView() === 'cosmetics') window.bsPolish?.activate('cosmetics');
  if (valid === 'collection' && cosmSelectedAccount && !opts.skipLoad) loadAccountCollection();
}

function populateCharacterModels(selected) {
  const select = $('cModelDefault');
  if (!select) return;
  const value = selected === undefined ? select.value : selected;
  select.replaceChildren(...COSM_T().modelOptions.map((name, i) =>
    new Option(i ? (i - 1) + ' · ' + name : name, i ? String(i - 1) : '')));
  select.value = value == null ? '' : String(value);
}

function applyLangCosmetics() {
  const ct = COSM_T();
  const map = {
    lblCosmPageTitle: ct.pageTitle, lblCosmPageSub: ct.pageSub,
    btnSaveCosmetics: ct.save, btnResetCosmetics: ct.reset,
    cSubBtnDrops: ct.subDrops, cSubBtnPets: ct.subPets, cSubBtnCollection: ct.subCollection,
    cModelTitle: ct.modelTitle, cModelEnabledLabel: ct.modelOn, cModelHint: ct.modelHint,
    cModelDefaultLabel: ct.modelDefault, cModelCommandLabel: ct.modelCommand,
    cModelReloadLabel: ct.modelReload, cModelUsage: ct.modelUsage,
    lblCDropsTitle: ct.dropsTitle, hlpCDropsDesc: ct.dropsDesc, lblCDropsEnabled: ct.dropsEnabled,
    lblCDropMode: ct.dropMode, optCDropHybrid: ct.dropHybrid, optCDropTarget: ct.dropTarget, optCDropBox: ct.dropBox,
    hlpCDropMode: ct.dropModeHlp,
    lblCRollMode: ct.rollMode, optCRollTiered: ct.rollTiered, optCRollLegacy: ct.rollLegacy, hlpCRollMode: ct.rollModeHlp,
    lblCIntraTierPrice: ct.intraTierPrice, lblCIntraTierStrength: ct.intraTierStrength, hlpCIntraTierStrength: ct.intraTierStrengthHlp,
    lblCPriceStrength: ct.priceStrength, hlpCPriceStrength: ct.priceStrengthHlp,
    lblCLeagueMult: ct.leagueMult, hlpCLeagueMult: ct.leagueMultHlp,
    lblCScaleIiq: ct.scaleIiq, lblCPriceWeights: ct.priceWeights, lblCBoxHideouts: ct.boxHideouts,
    lblCNoticeChat: ct.noticeChat, lblCNoticeInGame: ct.noticeInGame,
    lblCTierSysTitle: ct.tierSysTitle, hlpCTierSysDesc: ct.tierSysDesc,
    thCTSysTier: ct.thTSysTier, thCTSysMinVal: ct.thTSysMinVal, thCTSysWeight: ct.thTSysWeight,
    thCTSysCount: ct.thTSysCount, thCTSysChance: ct.thTSysChance,
    lblCPricelessTitle: ct.pricelessTitle, hlpCPricelessDesc: ct.pricelessDesc, hlpCPricelessNote: ct.pricelessNote,
    lblCMbTitle: ct.mbTitle, hlpCMbDesc: ct.mbDesc, lblCAllowBoxes: ct.allowBoxes,
    lblCMbDefaultTier: ct.mbDefaultTier, lblCMbRewardMin: ct.mbRewardMin, lblCMbRewardMax: ct.mbRewardMax,
    lblCMbPreventDupes: ct.mbPreventDupes, lblCMbAllowPets: ct.mbAllowPets, lblCMbAllowHideouts: ct.mbAllowHideouts,
    lblCMbUseCustomWeights: ct.mbUseCustomWeights, lblCMbCustomWeightsTitle: ct.mbCustomWeightsTitle,
    lblCMbChancesTitle: ct.mbChancesTitle, lblCMbListTitle: ct.mbListTitle,
    thCMbName: ct.thMbName, thCMbTier: ct.thMbTier, thCMbOverride: ct.thMbOverride,
    lblCBrowserTitle: ct.browserTitle, hlpCBrowserDesc: ct.browserDesc, btnCCatResetOverrides: ct.browserResetOverrides,
    lblCBulkKind: ct.bulkKindLbl, lblCBulkTag: ct.bulkTagLbl,
    btnCBulkKindApply: ct.bulkApply, btnCBulkTagApply: ct.bulkApply,
    optCCatScopeAll: ct.scopeAll, optCCatScopeHo: ct.scopeHo, optCCatScopePets: ct.scopePets,
    optCCatScopePriceless: ct.scopePriceless, optCCatScopeBoxes: ct.scopeBoxes, optCCatScopeOverridden: ct.scopeOverridden,
    optCCatTierAll: ct.catTierAll, optCCatTierExcl: ct.catTierExcl,
    thCCatName: ct.thCatName, thCCatKind: ct.thCatKind, thCCatVal: ct.thCatVal,
    thCCatTier: ct.thCatTier, thCCatOrigin: ct.thCatOrigin, thCCatOverride: ct.thCatOverride,
    btnCCatPrev: ct.pagePrev, btnCCatNext: ct.pageNext,
    lblCChancesTitle: ct.chancesTitle, hlpCChances: ct.chancesHlp, hlpCChancesDiff: ct.chancesDiff,
    lblCHoRulesTitle: ct.hoRulesTitle, hlpCHoRulesDesc: ct.hoRulesDesc, hlpCHoHelenaNote: ct.hoHelenaNote,
    lblCFirstPetTitle: ct.fpbTitle, hlpCFirstPet: ct.fpbDesc, lblCFpbEnabled: ct.fpbEnabled,
    lblCFpbTarget: ct.fpbTarget, lblCFpbBoss: ct.fpbBoss, lblCFpbRare: ct.fpbRare, lblCFpbBox: ct.fpbBox,
    lblCCopiesTitle: ct.copiesTitle, hlpCCopiesDesc: ct.copiesDesc, lblCCopyDef: ct.copyDef, lblCCopyPet: ct.copyPet,
    lblCCopyWep: ct.copyWep, lblCCopyInv: ct.copyInv, lblCDecMin: ct.decMin, lblCDecMax: ct.decMax,
    lblCCopyNonStack: ct.copyNonStack, lblCLockBoughtHo: ct.lockBoughtHo, lblCLockFoundHo: ct.lockFoundHo,
    lblCLockDeco: ct.lockDeco, lblCKeepShop: ct.keepShop,
    lblCAlwaysOwned: ct.alwaysOwned, hlpCAlwaysOwned: ct.alwaysOwnedHlp,
    lblCPetsTitle: ct.petsTitle, hlpCPetsDesc: ct.petsDesc, lblCPetsEnabled: ct.petsEnabled,
    lblCProgMode: ct.progMode, optCProgTiered: ct.progTiered, optCProgFree: ct.progFree,
    lblCPickupMode: ct.pickupMode, optCPickupWalk: ct.pickupWalk, optCPickupInstant: ct.pickupInstant,
    lblCThematicBonus: ct.thematicBonus, lblCThemRangeShort: ct.themRangeShort, lblCThemSpeedShort: ct.themSpeedShort, hlpCThematicBonus: ct.thematicBonusHlp,
    lblCParallelDual: ct.parallelDual, lblCThematicOn: ct.thematicOn,
    lblCIgnoreScrolls: ct.ignoreScrolls, lblCAllowPlayerInstant: ct.allowPlayerInstant,
    lblCAutoDepTitle: ct.autoDepTitle, hlpCAutoDepDesc: ct.autoDepDesc, lblCAutoDepEnabled: ct.autoDepEnabled,
    lblCAutoDepAllowSsf: ct.autoDepAllowSsf, lblCAutoDepRequireOptIn: ct.autoDepRequireOptIn,
    lblCAutoDepNormalTab: ct.autoDepNormalTab, lblCAutoDepFallback: ct.autoDepFallback,
    optCAutoDepFbInv: ct.autoDepFbInv, optCAutoDepFbGround: ct.autoDepFbGround,
    lblCNoPetTitle: ct.noPetTitle, hlpCNoPetDesc: ct.noPetDesc, hlpCNoPetAutoDep: ct.noPetAutoDepNote, badgeCNoPet: ct.noPetBadge,
    lblCPickupDelay: ct.pickupDelay, hlpCPickupDelay: ct.pickupDelayHlp, hlpCNoPetInstant: ct.noPetInstantHlp,
    lblCPetRules: ct.petRules, hlpCPetRules: ct.petRulesHlp, cAddPetRule: ct.petRuleAdd,
    lblCNoPetRange: ct.noPetRange, lblCNoPetSpeed: ct.noPetSpeed, lblCNoPetInstant: ct.noPetInstant, lblCNoPetCats: ct.thCats,
    lblCTiersTitle: ct.tiersTitle, hlpCTiers: ct.tiersHlp,
    thCTier: ct.thTier, thCMinVal: ct.thMinVal,
    thCRange: ct.thRange, thCSpeed: ct.thSpeed, thCInst: ct.thInst, thCCats: ct.thCats, thCAutoDep: ct.thAutoDep,
    lblCFreeTitle: ct.freeTitle, lblCFreeRange: ct.freeRange, lblCFreeSpeed: ct.freeSpeed, lblCFreeInstant: ct.freeInstant, lblCFreeCats: ct.thCats,
    lblCFreeAutoDep: ct.freeAutoDep, lblCFreeAutoDepOn: ct.freeAutoDepOn,
    lblCAccSelect: ct.accSelect, btnCRefreshAccs: ct.refreshAccs, btnCGrantAll: ct.grantAll, btnCResetAcc: ct.resetAcc,
    optCFiltAll: ct.filtAll, optCFiltPets: ct.filtPets, optCFiltOwned: ct.filtOwned,
    optCFiltMissing: ct.filtMissing, optCFiltHideouts: ct.filtHideouts, optCFiltBoxes: ct.filtBoxes,
    optCSrcAll: ct.srcAll, optCSrcBosses: ct.srcBosses, optCSrcLeagues: ct.srcLeagues, optCSrcMaps: ct.srcMaps,
    optCPetTierAll: ct.petTierAll,
    optCPetTier0: ct.tierNames[0], optCPetTier1: ct.tierNames[1], optCPetTier2: ct.tierNames[2],
    optCPetTier3: ct.tierNames[3], optCPetTier4: ct.tierNames[4], optCPetTier5: ct.tierNames[5], optCPetTier6: ct.tierNames[6],
    thCColName: ct.thColName, thCColKind: ct.thColKind, thCColSource: ct.thColSource,
    thCColVal: ct.thColVal, thCColStatus: ct.thColStatus, thCColAction: ct.thColAction
  };
  populateCharacterModels();
  for (const [id, text] of Object.entries(map)) {
    const el = $(id);
    if (el) el.textContent = text;
  }
  if ($('cAlwaysOwned')) $('cAlwaysOwned').placeholder = ct.alwaysOwnedPh;
  if ($('cColSearch')) $('cColSearch').placeholder = ct.colSearchPh;
  if ($('cCatSearch')) $('cCatSearch').placeholder = ct.browserSearchPh;
  if ($('cMbListSearch')) $('cMbListSearch').placeholder = ct.mbListSearchPh;
  if ($('cCatHoHint')) $('cCatHoHint').textContent = ct.catHoHint;
  if ($('cThemRangePct')) {
    $('cThemRangePct').title = ct.themRangeTitle;
    $('cThemRangePct').setAttribute('aria-label', ct.themRangeTitle);
  }
  if ($('cThemSpeedPct')) {
    $('cThemSpeedPct').title = ct.themSpeedTitle;
    $('cThemSpeedPct').setAttribute('aria-label', ct.themSpeedTitle);
  }

  populateTierSelectOptions($('cMbDefaultTier'));
  populateTierSelectOptions($('cMbRewardMinTier'));
  populateTierSelectOptions($('cMbRewardMaxTier'));
  populateTierSelectOptions($('cBulkKindTier'), { includeExclude: true });
  populateTierSelectOptions($('cBulkTagTier'), { includeExclude: true });

  renderCollectionMode();
  if (cosmCatalog) {
    populateSourceFilter();
    populateBrowserFilterSelects();
    if ($('cMbCatalogBadge')) $('cMbCatalogBadge').textContent = ct.mbBadgeFmt(cosmCatalog.totalMysteryBoxes || 0);
  }
  if (!cosmAccounts || cosmAccounts.length === 0) populateAccountsDropdown();
  if (cosmConfig) {
    renderTierRulesTable();
    renderPricelessRules();
    renderMbCustomWeights();
    renderMbChancesGrid();
    renderMbTable();
    renderBulkChips();
    renderCosmChancesTable();
    updateFpbChancePcts();
    renderCosmNoPetCats(true);
    renderPetMapFilter(adminOptions.read(PET_MAP_OPTIONS));
    for (const row of $('cPetRules').children) translatePetRule(row);
    renderCosmTiersTable();
    renderCosmFreeCats();
    renderCosmFreeAutoDepCats();
    renderAutoDepositTelemetry();
    recalcLiveTiers();
    if (catLastData) renderCatalogBrowserRows(catLastData);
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
  syncDraftOverridesFromConfig();
  populateCosmeticsForm();
  studioNav.baseline('cosmetics', readCosmeticsFromForm);
  populateSourceFilter();
  populateBrowserFilterSelects();
  populateAccountsDropdown();
  applyLangCosmetics();
  loadCatalogBrowser(1);
}

function syncDraftOverridesFromConfig() {
  const ts = cosmConfig?.drops?.tierSystem || {};
  draftItemOverrides = { ...(ts.itemOverrides || {}) };
  draftKindOverrides = { ...(ts.kindOverrides || {}) };
  draftShopTagOverrides = { ...(ts.shopTagOverrides || {}) };
  draftItemMeta = { ...(cosmCatalog?.overriddenMeta || {}) };
}

function populateCosmeticsForm() {
  if (!cosmConfig) return;
  const d = cosmConfig.drops || {};
  const ts = d.tierSystem || {};
  const mb = d.mysteryBoxes || {};
  const fpb = d.firstPetBoost || {};
  const p = cosmConfig.pets || {};
  const np = p.noPet || {};
  const fm = p.freeMode || {};

  const model = cosmConfig.characterModel || {};
  $('cModelEnabled').checked = !!model.enabled;
  populateCharacterModels(model.defaultModel ?? null);
  $('cModelCommand').checked = model.allowPlayerCommand !== false;
  $('cModelReload').checked = model.instantReloadInHub !== false;
  $('cDropsEnabled').checked = !!d.enabled;
  $('cDropMode').value = d.mode || 'hybrid';
  $('cRollMode').value = ts.rollMode === 'legacy' ? 'legacy' : 'tiered';
  $('cIntraTierPrice').checked = !!ts.intraTierPriceWeights;
  $('cIntraTierStrength').value = ts.intraTierPriceStrength ?? 0.25;
  $('cPriceStrength').value = d.priceStrength ?? 1.0;
  $('cLeagueMult').value = d.leagueMonsterMultiplier ?? 3.0;
  $('cScaleIiq').checked = d.scaleWithIiq !== false;
  $('cPriceWeights').checked = d.priceWeights !== false;
  $('cBoxHideouts').checked = d.boxIncludeHideouts !== false;
  $('cNoticeChat').checked = d.noticeChat !== false;
  $('cNoticeInGame').checked = d.noticeInGame !== false;

  // Mystery Boxes
  $('cAllowBoxes').checked = !!d.allowMysteryBoxes;
  populateTierSelectOptions($('cMbDefaultTier'));
  populateTierSelectOptions($('cMbRewardMinTier'));
  populateTierSelectOptions($('cMbRewardMaxTier'));
  $('cMbDefaultTier').value = `T${mb.defaultBoxTier ?? 2}`;
  $('cMbRewardMinTier').value = `T${mb.rewardMinTier ?? 0}`;
  $('cMbRewardMaxTier').value = `T${mb.rewardMaxTier ?? 5}`;
  $('cMbPreventDupes').checked = mb.preventDuplicates !== false;
  $('cMbAllowPets').checked = mb.allowPets !== false;
  $('cMbAllowHideouts').checked = mb.allowHideouts !== false;
  $('cMbUseCustomWeights').checked = !!mb.useCustomTierWeights;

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

  $('cAutoDepEnabled').checked = !!p.autoDepositEnabled;
  $('cAutoDepAllowSsf').checked = !!p.autoDepositAllowInSsf;
  $('cAutoDepRequireOptIn').checked = p.autoDepositRequirePlayerOptIn !== false;
  $('cAutoDepNormalTab').checked = p.autoDepositNormalTabFallback !== false;
  $('cAutoDepFallback').value = p.autoDepositFallback === 'ground' ? 'ground' : 'inventory';

  $('cNoPetRange').value = np.range ?? 20;
  $('cNoPetSpeed').value = np.speedMultiplier ?? 1.0;
  $('cNoPetInstant').checked = p.noPetAura ?? !!np.allowInstant;
  $('cPickupDelay').value = p.pickupDelaySeconds ?? 0;
  renderPetMapFilter(p.mapFilter || {});
  $('cPetRules').replaceChildren(...Object.entries(p.itemRules || {}).map(([name, min]) => petRuleRow(name, min)));

  $('cFreeRange').value = fm.range ?? 60;
  $('cFreeSpeed').value = fm.speedMultiplier ?? 2.5;
  $('cFreeInstant').checked = !!fm.allowInstant;
  $('cFreeAutoDepOn').checked = !!fm.autoDeposit?.enabled;

  updateProgModeVisibility();
  renderTierRulesTable();
  renderPricelessRules();
  renderMbCustomWeights();
  renderMbChancesGrid();
  renderMbTable();
  renderBulkChips();
  renderCosmChancesTable();
  updateFpbChancePcts();
  renderCosmNoPetCats();
  renderCosmTiersTable();
  renderCosmFreeCats();
  renderCosmFreeAutoDepCats();
  renderAutoDepositTelemetry();
  recalcLiveTiers();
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
    const rollMode = $('cRollMode') ? $('cRollMode').value : 'tiered';
    const isTieredRoll = rollMode !== 'legacy';
    const intraPriceOn = $('cIntraTierPrice') ? !!$('cIntraTierPrice').checked : false;
    const priceWeightsOn = $('cPriceWeights') ? !!$('cPriceWeights').checked : true;
    const boxesOn = $('cAllowBoxes') ? !!$('cAllowBoxes').checked : false;
    const customMbWeights = $('cMbUseCustomWeights') ? !!$('cMbUseCustomWeights').checked : false;
    const fpbOn = $('cFpbEnabled') ? !!$('cFpbEnabled').checked : false;

    $('cIntraTierStrengthField')?.classList.toggle('hidden', !isTieredRoll);
    $('cIntraTierPriceWrap')?.classList.toggle('hidden', !isTieredRoll);
    $('cPriceStrengthField')?.classList.toggle('hidden', isTieredRoll);
    $('cPriceWeightsWrap')?.classList.toggle('hidden', isTieredRoll);
    $('cMbCustomWeightsWrap')?.classList.toggle('hidden', !customMbWeights);

    setContainerControlsEnabled($('cDropsCardBody'), dropsOn);
    setContainerControlsEnabled($('cTierSystemCard'), dropsOn);
    setContainerControlsEnabled($('cPricelessCard'), dropsOn);
    setContainerControlsEnabled($('cMysteryBoxCard'), dropsOn);
    setContainerControlsEnabled($('cTierBrowserCard'), dropsOn);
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
      if ($('cAllowBoxes')) $('cAllowBoxes').disabled = false;
      setContainerControlsEnabled($('cMbCardBody'), boxesOn);

      if ($('cLeagueMultField')) $('cLeagueMultField').classList.toggle('cosm-is-off', isBoxOnly);
      if ($('cLeagueMult')) $('cLeagueMult').disabled = isBoxOnly;
      if ($('cBoxHideouts')) $('cBoxHideouts').disabled = isTargetOnly;
      if ($('cBoxHideoutsWrap')) $('cBoxHideoutsWrap').classList.toggle('cosm-col-off', isTargetOnly);

      if (isTieredRoll) {
        if ($('cIntraTierStrengthField')) $('cIntraTierStrengthField').classList.toggle('cosm-is-off', !intraPriceOn);
        if ($('cIntraTierStrength')) $('cIntraTierStrength').disabled = !intraPriceOn;
      } else {
        if ($('cPriceWeights')) $('cPriceWeights').disabled = isTargetOnly;
        if ($('cPriceWeightsWrap')) $('cPriceWeightsWrap').classList.toggle('cosm-col-off', isTargetOnly);
        const priceStrengthOff = isTargetOnly || !priceWeightsOn;
        if ($('cPriceStrengthField')) $('cPriceStrengthField').classList.toggle('cosm-is-off', priceStrengthOff);
        if ($('cPriceStrength')) $('cPriceStrength').disabled = priceStrengthOff;
      }

      setContainerControlsEnabled($('cFpbFields'), fpbOn);
    } else {
      $('cMbCardBody')?.classList.remove('cosm-is-off');
      $('cLeagueMultField')?.classList.remove('cosm-is-off');
      $('cIntraTierStrengthField')?.classList.remove('cosm-is-off');
      $('cPriceStrengthField')?.classList.remove('cosm-is-off');
      $('cBoxHideoutsWrap')?.classList.remove('cosm-col-off');
      $('cPriceWeightsWrap')?.classList.remove('cosm-col-off');
      $('cFpbFields')?.classList.remove('cosm-is-off');
      // Keep read-only catalog browser filters/paging and Mystery Box search interactive even before enabling drops.
      ['cCatSearch', 'cCatScope', 'cCatTier', 'cCatShopTag', 'cCatKind', 'cMbListSearch'].forEach(id => {
        if ($(id)) $(id).disabled = false;
      });
      if ($('btnCCatPrev')) $('btnCCatPrev').disabled = catPage <= 1;
      if ($('btnCCatNext')) $('btnCCatNext').disabled = catPage >= catTotalPages;
    }
  }

  const petsEl = $('cPetsEnabled');
  if (petsEl) {
    const petsOn = !!petsEl.checked;
    const themOn = $('cThematicOn') ? !!$('cThematicOn').checked : true;
    const adOn = $('cAutoDepEnabled') ? !!$('cAutoDepEnabled').checked : false;

    setContainerControlsEnabled($('cPetsCardBody'), petsOn);
    setContainerControlsEnabled($('cAutoDepositCard'), petsOn);
    setContainerControlsEnabled($('cNoPetCard'), petsOn);
    setContainerControlsEnabled($('cTiersCard'), petsOn);
    setContainerControlsEnabled($('cFreeModeCard'), petsOn);

    if (petsOn) {
      syncPetMapFilter();
      setContainerControlsEnabled($('cThemBonusField'), themOn);
      if ($('cAutoDepEnabled')) $('cAutoDepEnabled').disabled = false;
      setContainerControlsEnabled($('cAutoDepBody'), adOn);

      document.querySelectorAll('#cTiersBody .cosm-ad-cell').forEach(cell => {
        const tierToggle = cell.querySelector('[data-ad-en]');
        const tierAdOn = adOn && !!tierToggle?.checked;
        cell.classList.toggle('cosm-is-off', !adOn);
        if (tierToggle) tierToggle.disabled = !adOn;
        cell.querySelectorAll('[data-ad-cat]').forEach(cb => {
          cb.disabled = !tierAdOn;
        });
        cell.querySelector('.cosm-ad-cats')?.classList.toggle('cosm-is-off', adOn && !tierAdOn);
      });

      const freeAdWrap = $('cFreeAutoDepWrap');
      if (freeAdWrap) {
        const freeAdOn = adOn && !!$('cFreeAutoDepOn')?.checked;
        freeAdWrap.classList.toggle('cosm-is-off', !adOn);
        if ($('cFreeAutoDepOn')) $('cFreeAutoDepOn').disabled = !adOn;
        freeAdWrap.querySelectorAll('[data-freeadcat]').forEach(cb => {
          cb.disabled = !freeAdOn;
        });
      }
    } else {
      $('cThemBonusField')?.classList.remove('cosm-is-off');
      $('cAutoDepBody')?.classList.remove('cosm-is-off');
      document.querySelectorAll('#cTiersBody .cosm-ad-cell').forEach(c => c.classList.remove('cosm-is-off'));
    }
    syncAutoDepositRowIntersections();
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

// ---- Unified T0..T6 Tier System Table & Instant Client-Side Recalculation ----

function currentTierRulesDraft() {
  const saved = cosmConfig?.drops?.tierSystem?.tiers || DEFAULT_TIER_RULES;
  const rules = [];
  for (let i = 0; i < 7; i++) {
    const mvEl = document.querySelector(`#cTierRulesBody [data-tsys-min="${i}"]`);
    const wEl = document.querySelector(`#cTierRulesBody [data-tsys-w="${i}"]`);
    const mv = mvEl && Number.isFinite(mvEl.valueAsNumber) ? Math.max(0, Math.round(mvEl.valueAsNumber)) : (saved[i]?.minValue ?? DEFAULT_TIER_RULES[i].minValue);
    const w = wEl && Number.isFinite(wEl.valueAsNumber) ? Math.max(0, wEl.valueAsNumber) : (saved[i]?.weight ?? DEFAULT_TIER_RULES[i].weight);
    rules.push({ tier: i, minValue: mv, weight: w });
  }
  return rules;
}

function currentPricelessTiersDraft() {
  const saved = cosmConfig?.drops?.tierSystem?.pricelessTagTiers || {};
  const out = {};
  for (const g of PRICELESS_GROUP_KEYS) {
    const sel = document.querySelector(`#cPricelessBody [data-pgrp="${g}"]`);
    out[g] = sel ? sel.value : (saved[g] || 'T4');
  }
  return out;
}

function currentPetMinPricesDraft() {
  const saved = cosmConfig?.pets?.profiles || [];
  const prices = [];
  for (let i = 0; i < 7; i++) {
    const el = document.querySelector(`#cTiersBody [data-pet-min-price="${i}"]`);
    const fallback = (saved[i] && typeof saved[i].minPrice === 'number' && saved[i].minPrice >= 0)
      ? saved[i].minPrice
      : DEFAULT_PET_MIN_PRICES[i];
    const val = el && Number.isFinite(el.valueAsNumber)
      ? Math.max(i === 6 ? 1 : 0, Math.round(el.valueAsNumber))
      : fallback;
    prices.push(val);
  }
  return prices;
}

function resolveTierLocal(value, kind, shopTagId, shopTagGroup, isBox, isServiceExcluded, rules, pricelessMap, defaultBoxTier, itemOverrideVal, isPet = false, petMinPrices = null) {
  if (itemOverrideVal) {
    if (itemOverrideVal === 'exclude') return { tier: null, excluded: true, origin: 'manual_item' };
    const t = parseTierNum(itemOverrideVal);
    if (t !== null) return { tier: t, excluded: false, origin: 'manual_item' };
  }
  if (kind && draftKindOverrides[kind]) {
    const v = draftKindOverrides[kind];
    if (v === 'exclude') return { tier: null, excluded: true, origin: 'manual_kind' };
    const t = parseTierNum(v);
    if (t !== null) return { tier: t, excluded: false, origin: 'manual_kind' };
  }
  if (shopTagId && draftShopTagOverrides[shopTagId]) {
    const v = draftShopTagOverrides[shopTagId];
    if (v === 'exclude') return { tier: null, excluded: true, origin: 'manual_shoptag' };
    const t = parseTierNum(v);
    if (t !== null) return { tier: t, excluded: false, origin: 'manual_shoptag' };
  }
  if (isBox) return { tier: defaultBoxTier, excluded: false, origin: 'box_default' };
  if (isServiceExcluded) return { tier: null, excluded: true, origin: 'excluded' };
  if (value <= 0) {
    const grp = shopTagGroup || 'unknown';
    const raw = pricelessMap[grp] || pricelessMap.unknown || 'T4';
    if (raw === 'exclude') return { tier: null, excluded: true, origin: 'excluded' };
    const t = parseTierNum(raw);
    return { tier: t !== null ? t : 4, excluded: false, origin: grp === 'unknown' ? 'fallback' : 'shoptag' };
  }
  if (isPet || String(kind || '').toLowerCase() === 'pet') {
    const pp = petMinPrices || currentPetMinPricesDraft();
    for (let i = 0; i < 7; i++) {
      if (value >= pp[i]) return { tier: i, excluded: false, origin: 'price' };
    }
    return { tier: 6, excluded: false, origin: 'price' };
  }
  for (let i = 0; i < 7; i++) {
    if (value >= rules[i].minValue) return { tier: i, excluded: false, origin: 'price' };
  }
  return { tier: 6, excluded: false, origin: 'price' };
}

function renderTierRulesTable() {
  const body = $('cTierRulesBody');
  if (!body || !cosmConfig) return;
  const ct = COSM_T();
  const saved = cosmConfig?.drops?.tierSystem?.tiers || DEFAULT_TIER_RULES;
  const rows = [];
  for (let i = 0; i < 7; i++) {
    const r = saved[i] || DEFAULT_TIER_RULES[i];
    const minInp = mkEl('input', {
      type: 'number',
      className: 'input-sm',
      value: r.minValue,
      attrs: { min: i === 6 ? '1' : '0', max: '100000', 'aria-label': `${ct.tierNames[i]} — ${ct.thTSysMinVal}` },
      dataset: { tsysMin: i }
    });
    const wInp = mkEl('input', {
      type: 'number',
      className: 'input-sm',
      value: r.weight,
      attrs: { min: '0', max: '1000000', step: '0.5', 'aria-label': `${ct.tierNames[i]} — ${ct.thTSysWeight}` },
      dataset: { tsysW: i }
    });
    const countCell = mkEl('td', { className: 'cosm-col-val', dataset: { tsysCnt: i }, text: '0' });
    const pctVal = mkEl('span', { dataset: { tsysPct: i }, text: '0%' });
    const barFill = mkEl('div', { className: `cosm-tier-bar-fill is-t${i}`, dataset: { tsysBar: i } });
    const pctCell = mkEl('td', { className: 'cosm-tier-pct-cell' },
      mkEl('div', { className: 'cosm-tier-pct-top' }, pctVal),
      mkEl('div', { className: 'cosm-tier-bar' }, barFill)
    );
    rows.push(mkEl('tr', null,
      mkEl('td', null, mkTierBadge(i, false, true)),
      mkEl('td', null, minInp),
      mkEl('td', null, wInp),
      countCell,
      pctCell
    ));
  }
  body.replaceChildren(...rows);
}

function renderPricelessRules() {
  const host = $('cPricelessBody');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const savedMap = cosmConfig?.drops?.tierSystem?.pricelessTagTiers || {};
  const grpCounts = cosmCatalog?.tierSummary?.pricelessGroupCounts || {};
  const rows = [];
  for (const gk of PRICELESS_GROUP_KEYS) {
    const meta = ct.pricelessGroups[gk] || { name: gk, sub: '' };
    const sel = mkEl('select', { dataset: { pgrp: gk }, attrs: { 'aria-label': meta.name } });
    populateTierSelectOptions(sel, { includeExclude: true });
    sel.value = savedMap[gk] || 'T4';
    const nameChildren = [mkEl('span', { text: meta.name })];
    if (gk === 'unknown') {
      nameChildren.push(mkEl('span', { className: 'cosm-origin-pill is-uncertain', text: ct.badgeUncertain }));
    }
    const cnt = grpCounts[gk] ?? 0;
    rows.push(mkEl('div', { className: 'cosm-priceless-row' },
      mkEl('div', { className: 'cosm-priceless-info' },
        mkEl('div', { className: 'cosm-priceless-name' }, ...nameChildren),
        mkEl('div', { className: 'cosm-priceless-sub', text: meta.sub })
      ),
      mkEl('span', { className: 'cosm-priceless-cnt', text: String(cnt) }),
      sel
    ));
  }
  host.replaceChildren(...rows);
}

function recalcLiveTiers() {
  if (!cosmConfig || !cosmCatalog) return;
  const ct = COSM_T();
  const rules = currentTierRulesDraft();
  const petMinPrices = currentPetMinPricesDraft();
  const pricelessMap = currentPricelessTiersDraft();
  const rollMode = $('cRollMode')?.value === 'legacy' ? 'legacy' : 'tiered';
  const defaultBoxTier = parseTierNum($('cMbDefaultTier')?.value) ?? 2;
  const kinds = cosmCatalog.kinds || [];
  const tags = cosmCatalog.shopTags || [];
  const buckets = cosmCatalog.previewBuckets || [];

  const allCounts = [0, 0, 0, 0, 0, 0, 0];
  const dropCounts = [0, 0, 0, 0, 0, 0, 0];
  const petCounts = [0, 0, 0, 0, 0, 0, 0];
  const legacySums = [0, 0, 0, 0, 0, 0, 0];
  let excludedCount = 0;

  const priceStrength = Number.isFinite($('cPriceStrength')?.valueAsNumber) ? Math.max(0, $('cPriceStrength').valueAsNumber) : 1;
  const priceWeightsOn = $('cPriceWeights')?.checked !== false;

  for (const b of buckets) {
    const [val, kIdx, tIdx, gIdx, flags, cnt] = b;
    const kind = kIdx >= 0 ? kinds[kIdx] : '';
    const tagId = tIdx >= 0 ? tags[tIdx]?.id || '' : '';
    const grp = PRICELESS_GROUP_KEYS[gIdx] || 'unknown';
    const isPet = (flags & 1) !== 0;
    const isBox = (flags & 4) !== 0;
    const dropBase = (flags & 8) !== 0;
    const isService = (flags & 16) !== 0;
    const res = resolveTierLocal(val, kind, tagId, grp, isBox, isService, rules, pricelessMap, defaultBoxTier, '', isPet, petMinPrices);
    if (res.excluded || res.tier === null) {
      excludedCount += cnt;
    } else {
      allCounts[res.tier] += cnt;
      if (dropBase && !isBox) {
        dropCounts[res.tier] += cnt;
        const effVal = val > 0 ? val : 150;
        const w = priceWeightsOn ? Math.pow(100 / (100 + effVal), priceStrength) : 1;
        legacySums[res.tier] += w * cnt;
      }
      if (isPet) petCounts[res.tier] += cnt;
    }
  }

  // Apply delta for individual item overrides present in draftItemOverrides
  for (const [itemId, ovVal] of Object.entries(draftItemOverrides)) {
    const meta = draftItemMeta[itemId];
    if (!meta) continue;
    const isPet = (meta.flags & 1) !== 0;
    const isBox = (meta.flags & 4) !== 0;
    const dropBase = (meta.flags & 8) !== 0;
    const isService = (meta.flags & 16) !== 0;
    const baseRes = resolveTierLocal(meta.value, meta.kind, meta.shopTagId, meta.shopTagGroup, isBox, isService, rules, pricelessMap, defaultBoxTier, '', isPet, petMinPrices);
    const ovRes = resolveTierLocal(meta.value, meta.kind, meta.shopTagId, meta.shopTagGroup, isBox, isService, rules, pricelessMap, defaultBoxTier, ovVal, isPet, petMinPrices);
    if (baseRes.tier === ovRes.tier && baseRes.excluded === ovRes.excluded) continue;

    if (baseRes.excluded || baseRes.tier === null) excludedCount = Math.max(0, excludedCount - 1);
    else {
      allCounts[baseRes.tier] = Math.max(0, allCounts[baseRes.tier] - 1);
      if (dropBase && !isBox) dropCounts[baseRes.tier] = Math.max(0, dropCounts[baseRes.tier] - 1);
      if (isPet) petCounts[baseRes.tier] = Math.max(0, petCounts[baseRes.tier] - 1);
    }

    if (ovRes.excluded || ovRes.tier === null) excludedCount++;
    else {
      allCounts[ovRes.tier]++;
      if (dropBase && !isBox) dropCounts[ovRes.tier]++;
      if (isPet) petCounts[ovRes.tier]++;
    }
  }

  const pcts = [0, 0, 0, 0, 0, 0, 0];
  if (rollMode === 'tiered') {
    let wSum = 0;
    for (let i = 0; i < 7; i++) {
      if (dropCounts[i] > 0 && rules[i].weight > 0) wSum += rules[i].weight;
    }
    if (wSum > 0) {
      for (let i = 0; i < 7; i++) {
        if (dropCounts[i] > 0 && rules[i].weight > 0) pcts[i] = (rules[i].weight * 100) / wSum;
      }
    }
  } else {
    const lSum = legacySums.reduce((a, b) => a + b, 0);
    if (lSum > 0) {
      for (let i = 0; i < 7; i++) pcts[i] = (legacySums[i] * 100) / lSum;
    }
  }

  for (let i = 0; i < 7; i++) {
    const cntEl = document.querySelector(`#cTierRulesBody [data-tsys-cnt="${i}"]`);
    if (cntEl) cntEl.textContent = String(allCounts[i]);
    const pctEl = document.querySelector(`#cTierRulesBody [data-tsys-pct="${i}"]`);
    if (pctEl) pctEl.textContent = pcts[i] >= 10 ? pcts[i].toFixed(1) + '%' : pcts[i].toFixed(2) + '%';
    const barEl = document.querySelector(`#cTierRulesBody [data-tsys-bar="${i}"]`);
    if (barEl) barEl.style.width = `${Math.min(100, Math.max(pcts[i] > 0 ? 2 : 0, pcts[i])).toFixed(1)}%`;

    const rangeSub = document.querySelector(`#cTiersBody [data-pet-range-lbl="${i}"]`);
    if (rangeSub) {
      const hi = i > 0 ? petMinPrices[i - 1] - 1 : null;
      rangeSub.textContent = i === 0 ? `≥ ${petMinPrices[0]}` : `${petMinPrices[i]}–${Math.max(petMinPrices[i], hi)}`;
    }
  }

  const totalCatalog = allCounts.reduce((a, b) => a + b, 0) + excludedCount;
  const totalDrop = dropCounts.reduce((a, b) => a + b, 0);
  if ($('cTierSysFoot')) {
    $('cTierSysFoot').textContent = ct.tierSysFoot(totalCatalog, totalDrop, excludedCount);
  }

  renderPetTierDistribution(petCounts);
}

// ---- Mystery Boxes Card Rendering ----

function renderMbCustomWeights() {
  const host = $('cMbCustomWeightsGrid');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const weights = cosmConfig?.drops?.mysteryBoxes?.rewardTierWeights || [2, 6, 18, 45, 120, 260, 400];
  const cells = [];
  for (let i = 0; i < 7; i++) {
    cells.push(mkEl('div', { className: 'cosm-mb-weight-cell' },
      mkTierBadge(i, false, false),
      mkEl('input', {
        type: 'number',
        className: 'input-sm',
        value: weights[i] ?? 0,
        attrs: { min: '0', max: '1000000', step: '1', 'aria-label': `Mystery Box T${i} ${ct.thTSysWeight}` },
        dataset: { mbWeight: i }
      })
    ));
  }
  host.replaceChildren(...cells);
}

function renderMbChancesGrid() {
  const host = $('cMbChancesBody');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const mb = cosmConfig?.drops?.mysteryBoxes || {};
  const cards = CHANCE_ROWS.map(r => {
    const val = mb[r.mbField] ?? 0;
    const pctText = formatOneInPct(val, ct.chanceOff);
    const pctSpan = mkEl('span', {
      className: 'cosm-live-pct' + (val <= 0 ? ' is-off' : ''),
      dataset: { mbPct: r.mbField },
      text: pctText
    });
    const inp = mkEl('input', {
      type: 'number',
      className: 'input-sm cosm-chance-num',
      value: val,
      attrs: { min: '0', max: '1000000', 'aria-label': `${ct[r.key]} — ${ct.mbTitle}` },
      dataset: { mbDrop: r.mbField }
    });
    return mkEl('div', { className: 'cosm-mb-chance-item' },
      mkEl('div', { className: 'cosm-mb-chance-top' },
        mkEl('span', { text: ct[r.key] }),
        pctSpan
      ),
      mkEl('span', { className: 'cosm-chance-input-wrap' },
        mkEl('span', { className: 'cosm-one-in-pfx', text: ct.chanceOneInPrefix }),
        inp
      )
    );
  });
  host.replaceChildren(...cards);
}

function renderMbTable() {
  const body = $('cMbListBody');
  if (!body || !cosmCatalog) return;
  const ct = COSM_T();
  const q = ($('cMbListSearch')?.value || '').trim().toLowerCase();
  const defBoxTier = parseTierNum($('cMbDefaultTier')?.value) ?? 2;
  const list = (cosmCatalog.mysteryBoxes || []).filter(b => !q || (b.name || '').toLowerCase().includes(q));

  if (list.length === 0) {
    body.replaceChildren(mkEl('tr', null, mkEl('td', { colSpan: 3, className: 'cosm-col-empty', text: ct.colEmpty })));
    return;
  }

  const rows = list.map(b => {
    const ov = draftItemOverrides[b.id] || '';
    const isExcl = ov === 'exclude';
    const resolvedTier = isExcl ? null : (parseTierNum(ov) ?? defBoxTier);
    const sel = mkEl('select', { attrs: { 'aria-label': b.name } });
    populateTierSelectOptions(sel, { includeAuto: true, includeExclude: true });
    sel.value = ov;
    sel.onchange = () => {
      draftItemMeta[b.id] = { value: 0, kind: 'Consumable', shopTagId: '', shopTagGroup: 'mystery_box', flags: 4 };
      if (sel.value) draftItemOverrides[b.id] = sel.value;
      else delete draftItemOverrides[b.id];
      renderMbTable();
      recalcLiveTiers();
      if (catLastData) renderCatalogBrowserRows(catLastData);
      studioNav.checkDirty?.('cosmetics');
    };
    return mkEl('tr', null,
      mkEl('td', null, b.iconArt ? window.bsSprites.frame(b.iconArt, { kind: 'mtx', size: 28 }) : null, mkEl('strong', { text: b.name })),
      mkEl('td', null, mkTierBadge(resolvedTier, isExcl, false)),
      mkEl('td', null, sel)
    );
  });
  body.replaceChildren(...rows);
}

// ---- Catalog Browser & Manual Tier Override Editor ----

function populateBrowserFilterSelects() {
  if (!cosmCatalog) return;
  const ct = COSM_T();
  const catalogRu = lang === 'ru' ? COSM_CATALOG_RU : null;
  const kinds = cosmCatalog.kinds || [];
  const tags = cosmCatalog.shopTags || [];

  const fillKinds = (sel, firstLabel) => {
    if (!sel) return;
    const prev = sel.value;
    const opts = [mkEl('option', { value: '', text: firstLabel })];
    for (const k of kinds) opts.push(mkEl('option', { value: k, text: catalogRu?.itemKindMap?.[k] || k }));
    sel.replaceChildren(...opts);
    if (Array.from(sel.options).some(o => o.value === prev)) sel.value = prev;
  };
  fillKinds($('cCatKind'), ct.catKindAll);
  fillKinds($('cBulkKind'), ct.bulkSelectKindPh);

  const fillTags = (sel, firstLabel, includeGroups) => {
    if (!sel) return;
    const prev = sel.value;
    const opts = [mkEl('option', { value: '', text: firstLabel })];
    if (includeGroups) {
      for (const gk of PRICELESS_GROUP_KEYS) {
        opts.push(mkEl('option', { value: '@' + gk, text: `[${ct.pricelessGroups[gk]?.name || gk}]` }));
      }
    }
    for (const st of tags) {
      opts.push(mkEl('option', { value: st.id, text: `${st.id} (${st.pricelessCount}/${st.totalCount})` }));
    }
    sel.replaceChildren(...opts);
    if (Array.from(sel.options).some(o => o.value === prev)) sel.value = prev;
  };
  fillTags($('cCatShopTag'), ct.catShopTagAll, true);
  fillTags($('cBulkTag'), ct.bulkSelectTagPh, false);
}

function renderBulkChips() {
  const host = $('cBulkChips');
  if (!host) return;
  const ct = COSM_T();
  const catalogRu = lang === 'ru' ? COSM_CATALOG_RU : null;
  const chips = [];

  for (const [k, v] of Object.entries(draftKindOverrides)) {
    const label = `${ct.bulkKindLbl} ${catalogRu?.itemKindMap?.[k] || k} → ${v === 'exclude' ? ct.ovExclude : v}`;
    const btn = mkEl('button', { type: 'button', text: '×', attrs: { 'aria-label': label } });
    btn.onclick = () => {
      delete draftKindOverrides[k];
      renderBulkChips();
      recalcLiveTiers();
      if (catLastData) renderCatalogBrowserRows(catLastData);
      $('panelCosmetics')?.dispatchEvent(new Event('change', { bubbles: true }));
    };
    chips.push(mkEl('span', { className: 'cosm-bulk-chip' }, label, btn));
  }

  for (const [tag, v] of Object.entries(draftShopTagOverrides)) {
    const label = `${ct.bulkTagLbl} ${tag} → ${v === 'exclude' ? ct.ovExclude : v}`;
    const btn = mkEl('button', { type: 'button', text: '×', attrs: { 'aria-label': label } });
    btn.onclick = () => {
      delete draftShopTagOverrides[tag];
      renderBulkChips();
      recalcLiveTiers();
      if (catLastData) renderCatalogBrowserRows(catLastData);
      $('panelCosmetics')?.dispatchEvent(new Event('change', { bubbles: true }));
    };
    chips.push(mkEl('span', { className: 'cosm-bulk-chip' }, label, btn));
  }

  host.replaceChildren(...chips);
  host.classList.toggle('hidden', chips.length === 0);
}

async function loadCatalogBrowser(page = 1) {
  const current = catalogBrowserRequest.begin();
  catPage = Math.max(1, page);
  const scope = $('cCatScope')?.value || 'all';
  $('cCatHoHint')?.classList.toggle('hidden', scope !== 'hideouts');

  const params = new URLSearchParams({
    scope,
    tier: $('cCatTier')?.value || 'all',
    shopTag: $('cCatShopTag')?.value || '',
    kind: $('cCatKind')?.value || '',
    q: ($('cCatSearch')?.value || '').trim(),
    page: String(catPage),
    pageSize: '50'
  });
  const res = await apiRequest('/api/cosmetics/catalog?' + params.toString(), undefined, current);
  if (!current() || !res.ok) return;
  catLastData = res.data;
  catPage = res.data.page || 1;
  catTotalPages = res.data.totalPages || 1;
  renderCatalogBrowserRows(res.data);
}

function renderCatalogBrowserRows(data) {
  const body = $('cCatBody');
  if (!body || !data) return;
  const ct = COSM_T();
  const catalogRu = lang === 'ru' ? COSM_CATALOG_RU : null;
  const rules = currentTierRulesDraft();
  const petMinPrices = currentPetMinPricesDraft();
  const pricelessMap = currentPricelessTiersDraft();
  const defaultBoxTier = parseTierNum($('cMbDefaultTier')?.value) ?? 2;

  if ($('cCatPageInfo')) $('cCatPageInfo').textContent = ct.catPageFmt(data.page || 1, data.totalPages || 1, data.totalMatched || 0);
  if ($('btnCCatPrev')) $('btnCCatPrev').disabled = (data.page || 1) <= 1;
  if ($('btnCCatNext')) $('btnCCatNext').disabled = (data.page || 1) >= (data.totalPages || 1);

  const items = data.items || [];
  if (items.length === 0) {
    body.replaceChildren(mkEl('tr', null, mkEl('td', { colSpan: 6, className: 'cosm-col-empty', text: ct.colEmpty })));
    return;
  }

  const rows = items.map(it => {
    const manualVal = draftItemOverrides[it.id] || '';
    const isServiceExcl = it.origin === 'excluded' && !manualVal && !draftKindOverrides[it.kind] && !draftShopTagOverrides[it.shopTagId];
    const resolved = resolveTierLocal(
      it.value, it.kind, it.shopTagId, it.shopTagGroup,
      it.isMysteryBox, isServiceExcl, rules, pricelessMap, defaultBoxTier, manualVal, !!it.isPet, petMinPrices
    );
    const kindText = catalogRu?.itemKindMap?.[it.kind] || it.kind;

    const nameCell = mkEl('td', null, mkEl('strong', { text: it.name }));
      nameCell.prepend(window.bsSprites.frame(it.iconArt, { kind: it.kind === 'Hideout' ? 'home' : 'mtx', tier: it.tierKey, size: 30 }));
    if (it.isPet) nameCell.append(' ', mkEl('span', { className: 'badge', text: ct.badgePet }));
    if (it.isMysteryBox) nameCell.append(' ', mkEl('span', { className: 'cosm-origin-pill is-box', text: ct.badgeBox }));
    if (it.sameBaseHint && !manualVal && !draftKindOverrides.Hideout) {
      nameCell.append(' ', mkEl('span', { className: 'cosm-origin-pill is-ho600', text: ct.badgeHo600 }));
    }

    const originCls = resolved.origin.startsWith('manual') ? 'cosm-origin-pill is-manual'
      : resolved.origin === 'shoptag' ? 'cosm-origin-pill is-shoptag'
      : resolved.origin === 'box_default' ? 'cosm-origin-pill is-box'
      : resolved.origin === 'fallback' ? 'cosm-origin-pill is-uncertain'
      : 'cosm-origin-pill';
    const originText = (ct.originLabels[resolved.origin] || resolved.origin)
      + (resolved.origin === 'shoptag' && it.shopTagId ? `: ${it.shopTagId}` : '');
    const originCell = mkEl('td', null, mkEl('span', { className: originCls, text: originText }));
    if (resolved.origin === 'fallback' || (it.isUncertain && !manualVal)) {
      originCell.append(' ', mkEl('span', { className: 'cosm-origin-pill is-uncertain', text: ct.badgeUncertain }));
    }

    const sel = mkEl('select', { attrs: { 'aria-label': `${it.name} — ${ct.thCatOverride}` } });
    populateTierSelectOptions(sel, { includeAuto: true, includeExclude: true });
    sel.value = manualVal;
    sel.onchange = () => {
      const flags = (it.isPet ? 1 : 0) | (it.type === 'hideout' ? 2 : 0) | (it.isMysteryBox ? 4 : 0) | (it.droppable ? 8 : 0);
      draftItemMeta[it.id] = {
        value: it.value, kind: it.kind, shopTagId: it.shopTagId || '', shopTagGroup: it.shopTagGroup || 'unknown', flags
      };
      if (sel.value) draftItemOverrides[it.id] = sel.value;
      else delete draftItemOverrides[it.id];
      renderCatalogBrowserRows(catLastData);
      recalcLiveTiers();
      if (it.isMysteryBox) renderMbTable();
    };

    return mkEl('tr', null,
      nameCell,
      mkEl('td', { className: 'cosm-col-kind', text: kindText }),
      mkEl('td', { className: 'cosm-col-val', text: it.value > 0 ? String(it.value) : '0' }),
      mkEl('td', null, mkTierBadge(resolved.tier, resolved.excluded, false)),
      originCell,
      mkEl('td', null, sel)
    );
  });

  body.replaceChildren(...rows);
}

// ---- Drop Chances Cards (Pure DOM, keeping .cosm-chance-card.is-rar-*) ----

function renderCosmChancesTable() {
  const host = $('cChancesBody');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const d = cosmConfig.drops || {};

  const buildField = (rowKey, field, shortLbl, fullLbl, val) => {
    const pct = formatOneInPct(val, ct.chanceOff);
    const pctEl = mkEl('span', {
      className: 'cosm-live-pct' + (!Number.isFinite(Number(val)) || Number(val) <= 0 ? ' is-off' : ''),
      dataset: { cdropPct: field },
      text: pct
    });
    const inp = mkEl('input', {
      type: 'number',
      className: 'input-sm cosm-chance-num',
      value: val,
      attrs: { min: '0', max: '1000000', 'aria-label': `${ct[rowKey]} — ${fullLbl}` },
      dataset: { cdrop: field }
    });
    return mkEl('label', { className: 'cosm-chance-field' },
      mkEl('span', { className: 'cosm-chance-col-hdr' }, mkEl('span', { text: shortLbl }), pctEl),
      mkEl('span', { className: 'cosm-chance-input-wrap' }, mkEl('span', { className: 'cosm-one-in-pfx', text: ct.chanceOneInPrefix }), inp)
    );
  };

  const cards = CHANCE_ROWS.map(r => {
    const tVal = d[r.tField] ?? 0;
    const bVal = d[r.bField] ?? 0;
    return mkEl('div', { className: `cosm-chance-card is-rar-${r.rarity}` },
      mkEl('div', { className: 'cosm-chance-info' },
        mkEl('span', { className: 'cosm-rar-dot', attrs: { 'aria-hidden': 'true' } }),
        mkEl('strong', { className: 'cosm-chance-name', text: ct[r.key] })
      ),
      mkEl('div', { className: 'cosm-chance-inputs' },
        buildField(r.key, r.tField, ct.chanceTargetShort, ct.thTargetOneIn, tVal),
        buildField(r.key, r.bField, ct.chanceBoxShort, ct.thBoxOneIn, bVal)
      )
    );
  });
  host.replaceChildren(...cards);
}

// ---- Pets & Auto-Loot (NoPet + 7 Tier Profiles T0..T6) ----
const PET_MAP_OPTIONS = [{
  title: ['Фильтр карт питомца', 'Pet map filter'],
  art: 'Art/2DItems/Maps/Labyrinth',
  hint: [
    'Действует для профилей с подбором карт. Выберите хотя бы одну редкость, чтобы питомец собирал карты. Для осквернённых, кошмарных карт и карт хранителей нужно также разрешить их тип. Журналы, контракты, чертежи и морские карты не зависят от редкости и тира.',
    'Applies to profiles that pick up maps. Select at least one rarity to collect maps. Corrupted, Nightmare and Guardian maps also need their own permission. Logbooks, contracts, blueprints and charts ignore rarity and tier.'
  ],
  fields: [
    { key: 'enabled', id: 'cMapFilterEnabled', label: ['Включить фильтр', 'Enable map filter'] },
    { key: 'minMapTier', id: 'cMinMapTier', label: ['Мин. тир карты', 'Minimum map tier'], min: 1, max: 16, base: 1 },
    { key: 'normal', id: 'cMapNormal', label: ['Обычные', 'Normal'] },
    { key: 'magic', id: 'cMapMagic', label: ['Волшебные', 'Magic'] },
    { key: 'rare', id: 'cMapRare', label: ['Редкие', 'Rare'] },
    { key: 'unique', id: 'cMapUnique', label: ['Уникальные', 'Unique'] },
    { key: 'corrupted', id: 'cMapCorrupted', label: ['Осквернённые', 'Corrupted'] },
    { key: 'guardian', id: 'cMapGuardian', label: ['Карты хранителей', 'Guardian maps'] },
    { key: 'nightmare', id: 'cMapNightmare', label: ['Кошмарные', 'Nightmare maps'] },
    { key: 'skipBlightedMaps', id: 'cSkipBlightedMaps', label: ['Пропускать заражённые', 'Skip Blighted maps'] },
    { key: 'skipDeliriousMaps', id: 'cSkipDeliriousMaps', label: ['Пропускать карты с Делириумом', 'Skip Delirious maps'] },
    { key: 'expeditionLogbooks', id: 'cExpeditionLogbooks', label: ['Журналы экспедиции', 'Expedition logbooks'] },
    { key: 'heistContracts', id: 'cHeistContracts', label: ['Контракты Кражи', 'Heist contracts'] },
    { key: 'heistBlueprints', id: 'cHeistBlueprints', label: ['Чертежи Кражи', 'Heist blueprints'] },
    { key: 'deepwaterCharts', id: 'cDeepwaterCharts', label: ['Морские карты', 'Deepwater charts'] }
  ]
}];

function renderPetMapFilter(config) {
  adminOptions.draw($('cMapFilter'), PET_MAP_OPTIONS, config);
  $('cMapFilterEnabled').onchange = syncPetMapFilter;
}

function syncPetMapFilter() {
  const master = $('cMapFilterEnabled');
  if (!master) return;
  for (const input of $('cMapFilter').querySelectorAll('input')) {
    if (input !== master) input.disabled = !master.checked;
  }
}

function renderPetTierDistribution(overrideCounts) {
  const host = $('cPetTierDist');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const counts = overrideCounts || cosmCatalog?.petTierCounts || [0, 0, 0, 0, 0, 0, 0];
  const chipsWrap = mkEl('div', { className: 'pet-tier-dist-chips' });
  for (let i = 0; i < 7; i++) {
    chipsWrap.append(mkEl('span', { className: `cosm-tier-chip is-t${i}` },
      `${ct.tierShort[i]}: `,
      mkEl('strong', { text: String(counts[i] ?? 0) })
    ));
  }
  host.replaceChildren(
    mkEl('span', { className: 'pet-tier-dist-lbl', text: ct.petTierDistTitle }),
    chipsWrap
  );
}

function translatePetRule(row) {
  const ct = COSM_T();
  const [name, size, remove] = row.children;
  name.placeholder = ct.petRuleName;
  name.setAttribute('aria-label', ct.petRuleName);
  size.title = ct.petRuleMin;
  size.setAttribute('aria-label', ct.petRuleMin);
  remove.textContent = ct.petRuleRemove;
}

function petRuleRow(name = '', min = 1) {
  const row = mkEl('div', { className: 'cosm-pet-rule' },
    mkEl('input', { type: 'text', value: name, attrs: { maxlength: 256, autocomplete: 'off' } }),
    mkEl('input', { type: 'number', value: min, attrs: { min: 0, max: 65535, step: 1 } }),
    mkEl('button', { type: 'button', className: 'secondary', on: { click() {
      row.remove();
      studioNav.checkDirty?.('cosmetics');
    } } })
  );
  translatePetRule(row);
  return row;
}

function petRuleEntries() {
  return Array.from($('cPetRules').children, row =>
    [row.children[0].value.trim(), row.children[1].valueAsNumber]);
}

function validPetRules() {
  const seen = new Set();
  for (const [key, min] of petRuleEntries()) {
    if (!key || key.length > 256 || /[\u0000-\u001f\u007f-\u009f]/.test(key)
        || ['__proto__', 'constructor', 'prototype'].includes(key) || seen.has(key.toUpperCase())
        || !Number.isInteger(min) || min < 0 || min > 65535 || seen.size >= 256) return false;
    seen.add(key.toUpperCase());
  }
  return true;
}

function renderCosmNoPetCats(preserve = false) {
  const host = $('cNoPetCatsGrid');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const np = preserve && host.childElementCount
    ? Object.fromEntries(Array.from(host.querySelectorAll('[data-nopetcat]'), el => [el.dataset.nopetcat, el.checked]))
    : cosmConfig?.pets?.noPet || {};
  host.replaceChildren(...CAT_FIELDS.map(cf =>
    mkEl('label', { className: 'chk-label' },
      mkEl('input', { type: 'checkbox', checked: !!np[cf], dataset: { nopetcat: cf } }),
      mkEl('span', { text: ct.cats[cf] })
    )
  ));
}

function renderAutoDepositTelemetry() {
  const host = $('cAutoDepTelemetry');
  if (!host) return;
  const ct = COSM_T();
  const tel = cosmCatalog?.autoDepositTelemetry || { depositedItems: 0, depositedUnits: 0, fallbackInventory: 0, fallbackGround: 0, byCategory: {} };
  const chips = [
    mkEl('span', { className: 'cosm-ad-stat-chip is-ok', text: ct.autoDepTelDeposited(tel.depositedItems || 0, tel.depositedUnits || 0) }),
    mkEl('span', { className: 'cosm-ad-stat-chip', text: ct.autoDepTelFbInv(tel.fallbackInventory || 0) }),
    mkEl('span', { className: 'cosm-ad-stat-chip', text: ct.autoDepTelFbGround(tel.fallbackGround || 0) })
  ];
  const byCat = tel.byCategory || {};
  const catMap = [
    ['currency', 'currency'], ['essences', 'essences'], ['divination_cards', 'divinationCards'],
    ['scarabs', 'scarabs'], ['fragments', 'fragments'], ['maps', 'maps'], ['uniques', 'uniques'], ['rares', 'rares']
  ];
  for (const [apiKey, uiKey] of catMap) {
    const cnt = byCat[apiKey] || 0;
    if (cnt > 0) {
      chips.push(mkEl('span', { className: 'cosm-ad-stat-chip is-cat', text: `${ct.adCats[uiKey]}: ${cnt}` }));
    }
  }
  host.replaceChildren(
    mkEl('span', { className: 'cosm-ad-tel-lbl', text: ct.autoDepTelTitle }),
    ...chips
  );
}

function syncAutoDepositRowIntersections() {
  const ct = COSM_T();
  for (let i = 0; i < 7; i++) {
    const row = document.querySelector(`#cTiersBody tr[data-pet-row="${i}"]`);
    if (!row) continue;
    const lootMap = {};
    row.querySelectorAll('[data-tcat]').forEach(cb => { lootMap[cb.dataset.tcat] = !!cb.checked; });
    row.querySelectorAll('[data-ad-cat]').forEach(cb => {
      const adKey = cb.dataset.adCat;
      const deps = AUTO_DEPOSIT_LOOT_DEPS[adKey] || [];
      const baseLootOn = deps.some(k => !!lootMap[k]);
      const lbl = cb.closest('.chk-label');
      if (lbl) {
        lbl.classList.toggle('is-loot-off', !baseLootOn);
        lbl.title = baseLootOn ? '' : ct.autoDepLootOffTip;
      }
    });
  }
  const freeLoot = {};
  document.querySelectorAll('#cFreeCatsGrid [data-freecat]').forEach(cb => { freeLoot[cb.dataset.freecat] = !!cb.checked; });
  document.querySelectorAll('#cFreeAutoDepCatsGrid [data-freeadcat]').forEach(cb => {
    const deps = AUTO_DEPOSIT_LOOT_DEPS[cb.dataset.freeadcat] || [];
    const baseLootOn = deps.some(k => !!freeLoot[k]);
    const lbl = cb.closest('.chk-label');
    if (lbl) {
      lbl.classList.toggle('is-loot-off', !baseLootOn);
      lbl.title = baseLootOn ? '' : ct.autoDepLootOffTip;
    }
  });
}

function renderCosmTiersTable() {
  const body = $('cTiersBody');
  if (!body || !cosmConfig) return;
  const ct = COSM_T();
  const profiles = cosmConfig?.pets?.profiles || [];

  const rows = [];
  for (let i = 0; i < 7; i++) {
    const t = profiles[i] || {};
    const minPriceVal = (typeof t.minPrice === 'number' && t.minPrice >= 0) ? t.minPrice : DEFAULT_PET_MIN_PRICES[i];
    const ad = t.autoDeposit || { enabled: i === 0, currency: true, essences: true, divinationCards: true, scarabs: true, fragments: true, maps: true, uniques: true, rares: false };

    const catsWrap = mkEl('div', { className: 'cosm-tier-cats' },
      ...CAT_FIELDS.map(cf =>
        mkEl('label', { className: 'chk-label' },
          mkEl('input', { type: 'checkbox', checked: !!t[cf], dataset: { tier: i, tcat: cf } }),
          mkEl('span', { text: ct.cats[cf] })
        )
      )
    );

    const adToggle = mkEl('label', { className: 'chk-label cosm-ad-tier-toggle' },
      mkEl('input', { type: 'checkbox', className: 'bs-toggle', checked: !!ad.enabled, dataset: { tier: i, adEn: '1' } }),
      mkEl('span', { text: ct.autoDepTierToggle })
    );
    const adCatsWrap = mkEl('div', { className: 'cosm-ad-cats' },
      ...AUTO_DEPOSIT_FIELDS.map(af =>
        mkEl('label', { className: 'chk-label' },
          mkEl('input', { type: 'checkbox', checked: !!ad[af], dataset: { tier: i, adCat: af } }),
          mkEl('span', { text: ct.adCats[af] })
        )
      )
    );
    const adCell = mkEl('td', null, mkEl('div', { className: 'cosm-ad-cell' }, adToggle, adCatsWrap));

    const priceInp = mkEl('input', {
      type: 'number',
      className: 'input-sm cosm-tier-num w-val',
      value: minPriceVal,
      attrs: { min: i === 6 ? '1' : '0', max: '100000', 'aria-label': `${ct.tierNames[i]} — ${ct.thMinVal}` },
      dataset: { tier: i, petMinPrice: i }
    });
    const priceCell = mkEl('td', null,
      mkEl('div', { className: 'cosm-pet-price-cell' },
        priceInp,
        mkEl('span', { className: 'cosm-pet-range-sub', dataset: { petRangeLbl: i }, text: '' })
      )
    );

    rows.push(mkEl('tr', { dataset: { petRow: i } },
      mkEl('td', { className: 'cosm-tier-name' }, mkTierBadge(i, false, true)),
      priceCell,
      mkEl('td', null, mkEl('input', { type: 'number', className: 'input-sm cosm-tier-num w-rng', value: t.range ?? 35, attrs: { min: '5', max: '120', 'aria-label': `${ct.tierNames[i]} — ${ct.thRange}` }, dataset: { tier: i, tfield: 'range' } })),
      mkEl('td', null, mkEl('input', { type: 'number', className: 'input-sm cosm-tier-num w-spd', value: t.speedMultiplier ?? 1.5, attrs: { step: '0.01', min: '0.25', max: '10', 'aria-label': `${ct.tierNames[i]} — ${ct.thSpeed}` }, dataset: { tier: i, tfield: 'speedMultiplier' } })),
      mkEl('td', { className: 'cosm-tier-inst' }, mkEl('input', { type: 'checkbox', checked: !!t.allowInstant, attrs: { 'aria-label': `${ct.tierNames[i]} — ${ct.thInst}` }, dataset: { tier: i, tfield: 'allowInstant' } })),
      mkEl('td', null, catsWrap),
      adCell
    ));
  }
  body.replaceChildren(...rows);
  syncAutoDepositRowIntersections();
}

function renderCosmFreeCats() {
  const host = $('cFreeCatsGrid');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const fm = cosmConfig?.pets?.freeMode || {};
  host.replaceChildren(...CAT_FIELDS.map(cf =>
    mkEl('label', { className: 'chk-label' },
      mkEl('input', { type: 'checkbox', checked: !!fm[cf], dataset: { freecat: cf } }),
      mkEl('span', { text: ct.cats[cf] })
    )
  ));
}

function renderCosmFreeAutoDepCats() {
  const host = $('cFreeAutoDepCatsGrid');
  if (!host || !cosmConfig) return;
  const ct = COSM_T();
  const ad = cosmConfig?.pets?.freeMode?.autoDeposit || {};
  host.replaceChildren(...AUTO_DEPOSIT_FIELDS.map(af =>
    mkEl('label', { className: 'chk-label' },
      mkEl('input', { type: 'checkbox', checked: !!ad[af], dataset: { freeadcat: af } }),
      mkEl('span', { text: ct.adCats[af] })
    )
  ));
}

function readCosmeticsFromForm() {
  const prev = cosmConfig || { drops: {}, pets: {} };
  const tierRules = currentTierRulesDraft();
  const pricelessTagTiers = currentPricelessTiersDraft();
  const unkTierNum = parseTierNum(pricelessTagTiers.unknown);

  const mbChances = {};
  document.querySelectorAll('#cMbChancesBody [data-mb-drop]').forEach(inp => {
    mbChances[inp.dataset.mbDrop] = inp.valueAsNumber;
  });
  const mbWeights = [];
  for (let i = 0; i < 7; i++) {
    const inp = document.querySelector(`#cMbCustomWeightsGrid [data-mb-weight="${i}"]`);
    mbWeights.push(inp ? inp.valueAsNumber : (prev.drops?.mysteryBoxes?.rewardTierWeights?.[i] ?? 10));
  }

  const drops = {
    ...(prev.drops || {}),
    enabled: $('cDropsEnabled').checked,
    mode: $('cDropMode').value,
    scaleWithIiq: $('cScaleIiq').checked,
    tierSystem: {
      rollMode: $('cRollMode').value === 'legacy' ? 'legacy' : 'tiered',
      intraTierPriceWeights: $('cIntraTierPrice').checked,
      intraTierPriceStrength: $('cIntraTierStrength').valueAsNumber,
      tiers: tierRules,
      pricelessFallbackTier: unkTierNum !== null ? unkTierNum : 4,
      pricelessTagTiers,
      shopTagOverrides: { ...draftShopTagOverrides },
      kindOverrides: { ...draftKindOverrides },
      itemOverrides: { ...draftItemOverrides }
    },
    mysteryBoxes: {
      ...(prev.drops?.mysteryBoxes || {}),
      defaultBoxTier: parseTierNum($('cMbDefaultTier').value) ?? 2,
      ...mbChances,
      rewardMinTier: parseTierNum($('cMbRewardMinTier').value) ?? 0,
      rewardMaxTier: parseTierNum($('cMbRewardMaxTier').value) ?? 5,
      useCustomTierWeights: $('cMbUseCustomWeights').checked,
      rewardTierWeights: mbWeights,
      preventDuplicates: $('cMbPreventDupes').checked,
      allowPets: $('cMbAllowPets').checked,
      allowHideouts: $('cMbAllowHideouts').checked
    },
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

  const noPet = {
    ...(prev.pets?.noPet || {}),
    tier: null,
    minPrice: 0,
    range: $('cNoPetRange').valueAsNumber,
    speedMultiplier: $('cNoPetSpeed').valueAsNumber,
    allowInstant: $('cNoPetInstant').checked,
    autoDeposit: { enabled: false, currency: false, essences: false, divinationCards: false, scarabs: false, fragments: false, maps: false, uniques: false, rares: false }
  };
  document.querySelectorAll('#cNoPetCatsGrid [data-nopetcat]').forEach(el => {
    noPet[el.dataset.nopetcat] = el.checked;
  });

  const petPrices = currentPetMinPricesDraft();
  const profiles = Array.from({ length: 7 }, (_, idx) => ({
    ...(prev.pets?.profiles?.[idx] || {}),
    tier: idx,
    minPrice: petPrices[idx],
    autoDeposit: {
      ...(prev.pets?.profiles?.[idx]?.autoDeposit || {}),
      enabled: idx === 0,
      currency: true, essences: true, divinationCards: true, scarabs: true, fragments: true, maps: true, uniques: true, rares: false
    }
  }));
  document.querySelectorAll('#cTiersBody [data-tier]').forEach(el => {
    const idx = parseInt(el.dataset.tier, 10);
    if (!profiles[idx]) return;
    if (el.dataset.tcat) profiles[idx][el.dataset.tcat] = el.checked;
    else if (el.dataset.petMinPrice !== undefined) profiles[idx].minPrice = el.valueAsNumber;
    else if (el.dataset.adEn !== undefined) profiles[idx].autoDeposit.enabled = el.checked;
    else if (el.dataset.adCat) profiles[idx].autoDeposit[el.dataset.adCat] = el.checked;
    else if (el.dataset.tfield === 'allowInstant') profiles[idx].allowInstant = el.checked;
    else if (el.dataset.tfield === 'speedMultiplier') profiles[idx].speedMultiplier = el.valueAsNumber;
    else if (el.dataset.tfield) profiles[idx][el.dataset.tfield] = el.valueAsNumber;
  });

  const freeAutoDep = {
    enabled: !!$('cFreeAutoDepOn')?.checked,
    currency: false, essences: false, divinationCards: false, scarabs: false, fragments: false, maps: false, uniques: false, rares: false
  };
  document.querySelectorAll('#cFreeAutoDepCatsGrid [data-freeadcat]').forEach(el => {
    freeAutoDep[el.dataset.freeadcat] = el.checked;
  });
  const freeMode = {
    ...(prev.pets?.freeMode || {}),
    tier: null,
    minPrice: 0,
    range: $('cFreeRange').valueAsNumber,
    speedMultiplier: $('cFreeSpeed').valueAsNumber,
    allowInstant: $('cFreeInstant').checked,
    autoDeposit: freeAutoDep
  };
  document.querySelectorAll('#cFreeCatsGrid [data-freecat]').forEach(el => {
    freeMode[el.dataset.freecat] = el.checked;
  });

  const pets = {
    enabled: $('cPetsEnabled').checked,
    progressionMode: $('cProgMode').value,
    pickupMode: $('cPickupMode').value,
    pickupDelaySeconds: $('cPickupDelay').valueAsNumber,
    mapFilter: adminOptions.read(PET_MAP_OPTIONS),
    noPetAura: $('cNoPetInstant').checked,
    itemRules: Object.fromEntries(petRuleEntries()),
    allowPlayerInstantToggle: $('cAllowPlayerInstant').checked,
    parallelDualPets: $('cParallelDual').checked,
    ignoreScrollsByDefault: $('cIgnoreScrolls').checked,
    autoDepositEnabled: $('cAutoDepEnabled').checked,
    autoDepositAllowInSsf: $('cAutoDepAllowSsf').checked,
    autoDepositRequirePlayerOptIn: $('cAutoDepRequireOptIn').checked,
    autoDepositFallback: $('cAutoDepFallback').value === 'ground' ? 'ground' : 'inventory',
    autoDepositNormalTabFallback: $('cAutoDepNormalTab').checked,
    thematicBonusEnabled: $('cThematicOn').checked,
    thematicRangeBonusPct: $('cThemRangePct').valueAsNumber,
    thematicSpeedBonusPct: $('cThemSpeedPct').valueAsNumber,
    noPet,
    freeMode,
    profiles
  };

  const value = $('cModelDefault').value;
  const characterModel = {
    enabled: $('cModelEnabled').checked,
    defaultModel: value === '' ? null : Number(value),
    allowPlayerCommand: $('cModelCommand').checked,
    instantReloadInHub: $('cModelReload').checked,
  };
  return { schemaVersion: 2, drops, pets, characterModel };
}

async function discardCosmetics() {
  if (!cosmConfig) return;
  syncDraftOverridesFromConfig();
  populateCosmeticsForm();
  studioNav.baseline('cosmetics', readCosmeticsFromForm);
  if (catLastData) renderCatalogBrowserRows(catLastData);
}

async function saveCosmetics() {
  if (!validPetRules()) { toast(COSM_T().petRuleBad, 'err'); return; }
  if (!validNumbers($('panelCosmetics').querySelectorAll('input[type="number"]'))) return;
  const payload = readCosmeticsFromForm();
  const res = await apiRequest('/api/cosmetics/save', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload)
  });
  if (!res.ok) return;
  const data = res.data;
  cosmConfig = data.config;
  if (data.catalog) cosmCatalog = data.catalog;
  syncDraftOverridesFromConfig();
  populateCosmeticsForm();
  studioNav.baseline('cosmetics', readCosmeticsFromForm);
  clearCollection();
  renderCollectionMode();
  await loadCatalogBrowser(catPage);
  if (cosmCurrentSub === 'collection') await loadAccountCollection();
  toast(COSM_T().toastSaved);
}

async function resetCosmetics() {
  if (!(await bsConfirm(COSM_T().confirmReset))) return;
  const res = await apiRequest('/api/cosmetics/reset', { method: 'POST' });
  if (!res.ok) return;
  const data = res.data;
  cosmConfig = data.config;
  if (data.catalog) cosmCatalog = data.catalog;
  syncDraftOverridesFromConfig();
  populateCosmeticsForm();
  studioNav.baseline('cosmetics', readCosmeticsFromForm);
  clearCollection();
  renderCollectionMode();
  await loadCatalogBrowser(1);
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
  while (sel.options.length > 4) sel.remove(4);
  for (const s of (cosmCatalog.sources || [])) {
    const kindLabel = ct.srcKindMap[s.kind] || s.kind;
    sel.append(mkEl('option', { value: s.id, text: `${catalog?.sourceNames[s.id] || s.label} (${kindLabel})` }));
  }
  if (prevVal) sel.value = prevVal;
}

function renderNoAccountState() {
  const ct = COSM_T();
  $('cAccKpiGrid').replaceChildren();
  $('cColCountInfo').textContent = '';
  $('cColBody').replaceChildren(mkEl('tr', null, mkEl('td', { colSpan: 6, className: 'cosm-col-empty', text: ct.colNoAcc })));
}

function populateAccountsDropdown() {
  const sel = $('cAccSelect');
  if (!sel) return;
  if (!cosmAccounts || cosmAccounts.length === 0) {
    sel.replaceChildren(mkEl('option', { value: '', text: COSM_T().noAccs }));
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
  sel.replaceChildren(...cosmAccounts.map(a => mkEl('option', { value: a, text: a })));
  sel.value = cosmSelectedAccount;
  syncCosmDisabledStates();
  if (cosmCurrentSub === 'collection') loadAccountCollection();
}

async function refreshCosmAccounts() {
  const current = accountListRequest.begin();
  const res = await apiRequest('/api/cosmetics/accounts', undefined, current);
  if (!current() || !res.ok) return;
  cosmAccounts = res.data.accounts || [];
  populateAccountsDropdown();
}

function clearCollection() {
  collectionRequest.cancel();
  cosmLastAccountData = null;
  syncAccountActions();
  $('cAccKpiGrid').replaceChildren();
  $('cColCountInfo').textContent = '';
  $('cColBody').replaceChildren();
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
  const tierVal = $('cColPetTier')?.value || 'all';
  const params = new URLSearchParams({
    name: account,
    filter: $('cColFilter').value || 'all',
    source: $('cColSource').value || '',
    tier: tierVal,
    q: $('cColSearch').value.trim(),
    limit: '150'
  });
  const res = await apiRequest('/api/cosmetics/account?' + params.toString(), undefined, current);
  stopSkel();
  if (!current() || account !== cosmSelectedAccount || !res.ok || res.data.account !== account) return;
  cosmLastAccountData = res.data;
  renderCollectionMode();
  renderAccountStats(res.data.stats);
  renderAccountItems(res.data.items || [], res.data.totalMatched || 0);
  syncAccountActions();
}

function dropsEnabled() {
  return cosmLastAccountData?.dropsEnabled ?? cosmConfig?.drops?.enabled ?? false;
}

function renderCollectionMode() {
  const ct = COSM_T(), on = dropsEnabled();
  const note = $('cAccessNote');
  if (!note) return;
  note.classList.toggle('is-open', !on);
  if (on) {
    note.replaceChildren(document.createTextNode(ct.dropOn));
  } else {
    note.replaceChildren(mkEl('strong', { text: ct.allOpen }), ' ', document.createTextNode(ct.dropOff));
  }
  $('optCFiltOwned').textContent = on ? ct.filtOwned : ct.dropped;
  $('optCFiltMissing').textContent = on ? ct.filtMissing : ct.notDropped;
  $('thCColAction').textContent = on ? ct.thColAction : ct.progress;
}

function renderAccountStats(st) {
  if (!st) return;
  const ct = COSM_T();
  const ownTier = st.ownTier === undefined ? null : st.ownTier;
  const tierText = st.autoLootEnabled === false ? ct.disabled
    : st.isOnline === false && !dropsEnabled() ? ct.noTier
    : ct.kpiTierFmt(ownTier);
  const cards = [
    [ct.progress + ' · ' + ct.kpiCosm, `${st.ownedCosmetics} / ${st.totalCosmetics}`],
    [ct.progress + ' · ' + ct.kpiHo, `${st.ownedHideouts} / ${st.totalHideouts}`],
    [ct.progress + ' · ' + ct.kpiPets, `${st.ownedPets} / ${st.totalPets}`],
    [ct.kpiBoxes, String(st.ownedBoxes ?? 0)],
    [st.isOnline === false ? ct.estimate : ct.kpiTier, tierText]
  ];
  $('cAccKpiGrid').replaceChildren(...cards.map(([title, value]) =>
    mkEl('div', { className: 'calc-card' },
      mkEl('div', { className: 'calc-title', text: title }),
      mkEl('div', { className: 'calc-val', text: value })
    )
  ));
}

function tierCollectTooltip(tierIdx) {
  const ct = COSM_T();
  const profiles = cosmConfig?.pets?.profiles || [];
  const t = profiles[tierIdx];
  if (!t) return ct.tierNames[tierIdx] || `T${tierIdx}`;
  const cats = CAT_FIELDS.filter(cf => t[cf]).map(cf => ct.cats[cf]);
  return `${ct.tierNames[tierIdx]} · ${ct.petTierCollects} ${cats.length ? cats.join(', ') : '—'}`;
}

function renderAccountItems(items, totalMatched) {
  const ct = COSM_T();
  const body = $('cColBody');
  $('cColCountInfo').textContent = ct.colCountFmt(items.length, totalMatched);
  if (items.length === 0) {
    body.replaceChildren(mkEl('tr', null, mkEl('td', { colSpan: 6, className: 'cosm-col-empty', text: ct.colEmpty })));
    return;
  }

  const catalog = lang === 'ru' ? COSM_CATALOG_RU : null;
  const collection = cosmLastAccountData;
  const rows = items.map(it => {
    const statusBadge = !dropsEnabled()
      ? mkEl('span', { className: 'badge ok', text: ct.stOpen })
      : it.free
        ? mkEl('span', { className: 'badge', text: ct.stFree })
        : it.owned
          ? mkEl('span', { className: 'badge ok', text: it.isMysteryBox && it.boxCount > 1 ? `${ct.stOwned} ×${it.boxCount}` : ct.stOwned })
          : mkEl('span', { className: 'badge', text: ct.stLocked });

    const actionCell = mkEl('td');
    if (!it.free) {
      const actBtn = mkEl('button', {
        type: 'button',
        className: it.owned ? 'btn-sm danger' : 'btn-sm primary',
        text: it.owned ? ct.btnRevoke : ct.btnGrant,
        dataset: { cact: it.owned ? 'revoke' : 'grant', ctype: it.type, chash: it.hash, crow: it.row }
      });
      actBtn.onclick = () => collection === cosmLastAccountData && runAccountAction(actBtn.dataset.cact, actBtn.dataset.ctype, parseInt(actBtn.dataset.chash, 10) || 0, parseInt(actBtn.dataset.crow, 10) || 0);
      actionCell.append(actBtn);
    }

    const kindText = catalog?.itemKindMap?.[it.kind] || it.kind;
    const srcText = catalog?.srcLabelMap?.[it.sourceLabel] || catalog?.sourceNames?.[it.source] || it.sourceLabel;

    const nameCell = mkEl('td', null, mkEl('strong', { text: it.name }));
      nameCell.prepend(window.bsSprites.frame(it.iconArt, { kind: it.kind === 'Hideout' ? 'home' : 'mtx', tier: it.tierKey, size: 30 }));
    if (it.isPet) nameCell.append(' ', mkEl('span', { className: 'badge', text: ct.badgePet }));
    if (it.isMysteryBox) nameCell.append(' ', mkEl('span', { className: 'cosm-origin-pill is-box', text: ct.badgeBox }));

    const valCell = mkEl('td', { className: 'cosm-col-val' }, String(it.value || '—'), ' ');
    const badge = mkTierBadge(it.tier, it.tier === null || it.tier === undefined, false);
    if (it.isPet && it.tier !== null && it.tier !== undefined) badge.title = tierCollectTooltip(it.tier);
    valCell.append(badge);

    return mkEl('tr', null,
      nameCell,
      mkEl('td', { className: 'cosm-col-kind', text: kindText }),
      mkEl('td', { text: srcText }),
      valCell,
      mkEl('td', null, statusBadge),
      actionCell
    );
  });

  body.replaceChildren(...rows);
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
  $('cRollMode').onchange = () => { syncCosmDisabledStates(); recalcLiveTiers(); };
  $('cIntraTierPrice').onchange = syncCosmDisabledStates;
  $('cPriceWeights').onchange = () => { syncCosmDisabledStates(); recalcLiveTiers(); };
  $('cPriceStrength').oninput = recalcLiveTiers;
  $('cAllowBoxes').onchange = syncCosmDisabledStates;
  $('cMbUseCustomWeights').onchange = syncCosmDisabledStates;
  $('cMbDefaultTier').onchange = () => { renderMbTable(); recalcLiveTiers(); if (catLastData) renderCatalogBrowserRows(catLastData); };
  $('cFpbEnabled').onchange = syncCosmDisabledStates;
  $('cPetsEnabled').onchange = syncCosmDisabledStates;
  $('cAddPetRule').onclick = () => {
    if ($('cPetRules').childElementCount >= 256) { toast(COSM_T().petRuleBad, 'err'); return; }
    const row = petRuleRow();
    $('cPetRules').append(row);
    row.firstElementChild.focus();
    studioNav.checkDirty?.('cosmetics');
  };
  $('cNoPetInstant').onchange = () => {
    const grid = $('cNoPetCatsGrid');
    if ($('cNoPetInstant').checked && !grid.querySelector('input:checked'))
      grid.querySelector('[data-nopetcat="basicCurrency"]').checked = true;
    studioNav.checkDirty?.('cosmetics');
  };
  $('cAutoDepEnabled').onchange = syncCosmDisabledStates;
  $('cFreeAutoDepOn').onchange = syncCosmDisabledStates;
  $('cThematicOn').onchange = syncCosmDisabledStates;
  $('cProgMode').onchange = updateProgModeVisibility;

  $('cTiersBody')?.addEventListener('input', e => {
    if (e.target.matches('[data-pet-min-price]')) {
      recalcLiveTiers();
      if (catLastData) renderCatalogBrowserRows(catLastData);
    }
  });
  $('cTiersBody')?.addEventListener('change', e => {
    if (e.target.matches('[data-ad-en]')) {
      syncCosmDisabledStates();
    } else if (e.target.matches('[data-tcat], [data-ad-cat]')) {
      syncAutoDepositRowIntersections();
    }
  });
  $('cFreeCatsGrid')?.addEventListener('change', syncAutoDepositRowIntersections);
  $('cFreeAutoDepCatsGrid')?.addEventListener('change', syncAutoDepositRowIntersections);

  $('cTierRulesBody')?.addEventListener('input', () => {
    recalcLiveTiers();
    if (catLastData) renderCatalogBrowserRows(catLastData);
  });
  $('cPricelessBody')?.addEventListener('change', () => {
    recalcLiveTiers();
    if (catLastData) renderCatalogBrowserRows(catLastData);
  });
  $('cMbChancesBody')?.addEventListener('input', e => {
    if (!e.target.matches('[data-mb-drop]')) return;
    const field = e.target.dataset.mbDrop;
    const out = document.querySelector(`#cMbChancesBody [data-mb-pct="${CSS.escape(field)}"]`);
    if (!out) return;
    const n = e.target.valueAsNumber;
    out.textContent = formatOneInPct(n, COSM_T().chanceOff);
    out.classList.toggle('is-off', !Number.isFinite(n) || n <= 0);
  });
  $('cMbListSearch')?.addEventListener('input', renderMbTable);

  $('btnCBulkKindApply')?.addEventListener('click', () => {
    const k = $('cBulkKind')?.value;
    const v = $('cBulkKindTier')?.value;
    if (!k || !v) return;
    draftKindOverrides[k] = v;
    renderBulkChips();
    recalcLiveTiers();
    if (catLastData) renderCatalogBrowserRows(catLastData);
  });
  $('btnCBulkTagApply')?.addEventListener('click', () => {
    const tag = $('cBulkTag')?.value;
    const v = $('cBulkTagTier')?.value;
    if (!tag || !v) return;
    draftShopTagOverrides[tag] = v;
    renderBulkChips();
    recalcLiveTiers();
    if (catLastData) renderCatalogBrowserRows(catLastData);
  });
  $('btnCCatResetOverrides')?.addEventListener('click', async () => {
    if (!(await bsConfirm(COSM_T().confirmResetOverrides))) return;
    draftItemOverrides = {};
    draftKindOverrides = {};
    draftShopTagOverrides = {};
    renderBulkChips();
    renderMbTable();
    recalcLiveTiers();
    if (catLastData) renderCatalogBrowserRows(catLastData);
    $('panelCosmetics')?.dispatchEvent(new Event('change', { bubbles: true }));
    toast(COSM_T().toastOverridesCleared);
  });

  ['cCatScope', 'cCatTier', 'cCatShopTag', 'cCatKind'].forEach(id => {
    $(id)?.addEventListener('change', () => loadCatalogBrowser(1));
  });
  $('cCatSearch')?.addEventListener('input', () => catalogBrowserRequest.schedule(() => loadCatalogBrowser(1), 200));
  $('btnCCatPrev')?.addEventListener('click', () => { if (catPage > 1) loadCatalogBrowser(catPage - 1); });
  $('btnCCatNext')?.addEventListener('click', () => { if (catPage < catTotalPages) loadCatalogBrowser(catPage + 1); });

  $('cAccSelect').onchange = e => { cosmSelectedAccount = e.target.value; syncCosmDisabledStates(); loadAccountCollection(); };
  $('btnCRefreshAccs').onclick = refreshCosmAccounts;
  $('btnCGrantAll').onclick = () => runAccountAction('grant_all', null, 0, 0);
  $('btnCResetAcc').onclick = () => runAccountAction('reset', null, 0, 0);
  $('cColFilter').onchange = loadAccountCollection;
  $('cColSource').onchange = loadAccountCollection;
  if ($('cColPetTier')) $('cColPetTier').onchange = loadAccountCollection;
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

window.bsFeatures.register('outfits', {
  view: 'cosmetics', art: 'Armours/Helmets/HelmetStr1', donor: 'transmog-outfits',
  title: ['Личные образы', 'Private outfits'],
  help: [
    '/outfit сохраняет косметику героя, режим портала, эффекты камней и дополнительные эффекты. Портрет, рамка, интерфейс и курсор остаются личными. Слоты питомцев доступны для просмотра.',
    '/outfit saves worn cosmetics, portal mode, gem effects and extra effects. Portrait, frame, HUD and cursor remain personal. Pet slots are preview only.'
  ],
  fields: [
    ['enabled', 'Включить образы и /outfit', 'Enable outfits and /outfit'],
    ['maxOutfitsPerAccount', 'Лимит на аккаунт', 'Outfits per account', 1, 100]
  ],
  attach: mountOutfitManager
});

function mountOutfitManager(host, settings) {
  const { node, button } = window.bsUI;
  const t = (ru, en) => lang === 'ru' ? ru : en;
  const messages = {
    player: ['Персонаж недоступен. Вернитесь в игру и повторите привязку.', 'Character unavailable. Return to the game and link again.'],
    link: ['Код истёк или уже использован. Введите в игре /outfit link.', 'Code expired or already used. Enter /outfit link in game.'],
    forbidden: ['Нужна локальная сессия владельца.', 'A local owner session is required.'],
    unavailable: ['Образы отключены или доступ приостановлен.', 'Outfits are off or paused.'],
    invalid: ['Проверьте название и код.', 'Check the name and code.'],
    method: ['Действие недоступно.', 'Action unavailable.'],
    action: ['Неизвестное действие.', 'Unknown action.'],
    missing: ['Образ не найден. Обновите список.', 'Outfit not found. Refresh the list.'],
    changed: ['Состояние изменилось. Повторите просмотр.', 'State changed. Preview again.'],
    busy: ['Дождитесь завершения операции.', 'Wait for the current operation to finish.'],
    name: ['Введите название до 32 символов без разметки.', 'Enter a plain name up to 32 characters.'],
    exists: ['Название уже занято.', 'That name is already in use.'],
    quota: ['Достигнут лимит образов.', 'Outfit limit reached.'],
    empty: ['Нет надетой косметики.', 'No cosmetics equipped.'],
    size: ['Код слишком длинный или в образе больше 96 элементов.', 'Code too long or more than 96 pieces.'],
    code: ['Код повреждён или имеет неверный формат.', 'Invalid or damaged code.'],
    duplicate: ['В коде повторяется слот.', 'Duplicate slot in code.'],
    hash: ['Неизвестный MTX.', 'Unknown MTX.'],
    slot: ['Недопустимый слот для этого MTX.', 'Invalid slot for this MTX.'],
    option: ['Неизвестный уровень эффекта.', 'Invalid effect tier.'],
    gem: ['Камень и эффект несовместимы.', 'Gem and effect do not match.'],
    catalog: ['Каталог косметики изменился.', 'Cosmetics catalog changed.'],
    write: ['Не удалось сохранить изменения. Запись отменена.', 'Save failed. The change was rolled back.'],
    restored: ['Ошибка синхронизации. Исходный образ восстановлен.', 'Sync failed. The previous outfit was restored.'],
    sync: ['Обновление не подтверждено. Проверьте образ после входа.', 'Sync unconfirmed. Check the outfit on re-entry.'],
    storage: ['Не удалось обработать данные образа.', 'Could not process outfit data.'],
    saved: ['Образ сохранён.', 'Outfit saved.'],
    imported: ['Образ импортирован.', 'Outfit imported.'],
    deleted: ['Образ удалён.', 'Outfit deleted.'],
    exported: ['Скопируйте код из поля. Передавайте его только по своему решению.', 'Copy the code from the field. Share it only if you choose.'],
    ready: ['Можно надеть', 'Ready'],
    applied: ['Надето', 'Applied'],
    same: ['Уже надето', 'Already equipped'],
    unowned: ['Нет этого MTX', 'MTX not owned'],
    locked: ['Уровень закрыт', 'Tier locked'],
    model: ['Не подходит модели или снаряжению', 'Incompatible model or equipment'],
    target: ['Нет проверяемой активной цели для этого слота', 'No verifiable active target for this slot'],
    socket: ['Нет подходящего камня', 'No matching socketed gem'],
    capacity: ['Дополнительные слоты заняты', 'Extra slots full'],
    pet: ['Несовместимый питомец', 'Incompatible pet'],
    petApi: ['Нет открытого API обновления питомцев', 'Pet refresh API unavailable'],
    portal: ['Вариант портала недоступен', 'Portal variation unavailable']
  };
  const msg = key => t(...(messages[key] || messages.storage));
  const notice = node('div', 'ir-message');
  notice.setAttribute('role', 'status');
  const body = node('fieldset', 'ir-fields');
  const container = node('div', 'ir-body outfit-manager', notice, body);
  host.append(container);
  let active = true, rows = [], character = '', busy = false, expiry;
  const signal = studioSignal;
  const act = (key, text, fn, primary = false) => {
    const b = button(text, primary ? 'btn primary' : 'btn', fn);
    b.dataset.outfit = key;
    return b;
  };
  const input = (key, label, maxLength, type = 'text') => {
    const field = node(type === 'textarea' ? 'textarea' : 'input');
    if (type !== 'textarea') field.type = type;
    Object.assign(field, { autocomplete: 'off', maxLength, spellcheck: false });
    field.dataset.outfit = key;
    return [field, node('label', 'bsu-field', node('span', '', label), field)];
  };
  function render(data, name) {
    if (data.status === 'unlinked') {
      clearTimeout(expiry);
      rows = [];
      character = '';
      const [pin, label] = input('pin', t('Одноразовый код', 'One-time code'), 16, 'password');
      const link = act('link', t('Привязать героя', 'Link character'), () => send('link', {code: pin.value.trim()}), true);
      pin.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); link.click(); } };
      body.replaceChildren(node('p', 'ir-hint', t(
        'Введите /outfit link в игре и укажите полученный код в течение 90 секунд. Привязка действует до 5 минут или до смены области.',
        'Enter /outfit link in game and use the code within 90 seconds. The link lasts up to 5 minutes or until you change areas.'
      )), node('div', 'ir-line', label, link));
      return;
    }

    if (data.remainingMs != null) {
      clearTimeout(expiry);
      expiry = setTimeout(() => {
        render({status:'unlinked'});
        notice.textContent = msg('link');
      }, data.remainingMs);
    }
    if (data.rows) rows = data.rows;
    if (data.character) character = data.character;
    const [title, titleLabel] = input('name', t('Название нового образа', 'New outfit name'), 32);
    const [code, codeLabel] = input('code', t('Код образа', 'Outfit code'), 1600, 'textarea');
    code.rows = 2;
    const transfer = node('details', 'outfit-code', node('summary', '', t('Обмен кодом', 'Share a code')), codeLabel);
    if (data.code) {
      code.readOnly = true;
      code.value = data.code;
      transfer.open = true;
      transfer.append(act('select', t('Выделить код', 'Select code'), () => code.select()),
        act('close', t('Скрыть код', 'Hide code'), () => render({}, '')));
    } else {
      transfer.append(node('p', 'ir-hint', t(
        'При импорте через чат ядро пишет команду и код в журнал. Для приватного обмена используйте это поле.',
        'The server logs in-game import commands and codes. Use this field for private transfers.'
      )), act('import', t('Импортировать под новым названием', 'Import with new name'),
        () => send('import', { name: title.value.trim(), code: code.value.trim() })));
    }
    const list = node('div', 'outfit-list');
    if (!rows.length) list.append(node('p', 'ir-hint', t('Сохраните первый образ или импортируйте код.', 'Save your first outfit or import a code.')));
    for (const row of rows) {
      const item = {name: row.name};
      const use = async () => {
        if (await bsConfirm(t('Надеть доступные элементы? Остальные слоты сохранятся.', 'Wear available pieces? Other slots will stay unchanged.') + ' · ' + row.name))
          await send('wear', item);
      };
      const remove = async () => {
        if (await bsConfirm(t('Удалить образ?', 'Delete outfit?') + ' · ' + row.name)) await send('delete', item);
      };
      list.append(node('div', 'outfit-row',
        node('strong', '', row.name + ' · ' + row.count), act('preview', t('Состав', 'Preview'), () => send('preview', item)),
        act('wear', t('Надеть', 'Wear'), use), act('export', t('Экспорт', 'Export'), () => send('export', item)),
        act('delete', t('Удалить', 'Delete'), remove)));
    }
    const details = node('div', 'outfit-details');
    if (data.pieces?.length) {
      const n = status => data.pieces.filter(d => d.status === status).length;
      const applied = data.status === 'worn';
      const count = n(applied ? 'applied' : 'ready');
      const missing = n('unowned');
      const blocked = data.pieces.length - count - missing - n('same');
      details.append(node('strong', '', name), node('p', 'ir-hint',
        (applied ? msg('applied') : msg('ready')) + ' ' + count + ' · ' + msg('same') + ' ' + n('same')
        + ' · ' + t('Нет MTX', 'Missing MTX') + ' ' + missing + ' · ' + t('Недоступно', 'Unavailable') + ' ' + blocked));
      for (const d of data.pieces) {
        const p = d.piece;
        const slot = p.slot === 255 ? t('Камень ', 'Gem ') + p.gem.toString(16) + '/' + p.skillType
          : p.slot === 254 ? t('Доп. эффект', 'Extra effect') : t('Слот ', 'Slot ') + p.slot;
        const label = p.hash ? d.name : t('Случайный портал · режим ', 'Random portal · mode ') + p.option;
        const cls = ['applied', 'ready', 'same'].includes(d.status) ? 'muted' : 'ir-error';
        const icon = d.iconArt ? window.bsSprites.frame(d.iconArt, {kind: 'mtx', size: 26}) : null;
        details.append(node('div', 'outfit-row', node('span', 'muted', slot), icon, node('strong', '', label), node('span', cls, msg(d.status))));
      }
    }
    body.replaceChildren(
      node('div', 'outfit-row', node('strong', '', character + ' · ' + rows.length + '/' + settings.maxOutfitsPerAccount),
        act('refresh', t('Обновить', 'Refresh'), () => send()), act('unlink', t('Отвязать', 'Unlink'), () => send('unlink', {}))),
      node('div', 'ir-line', titleLabel,
        act('save', t('Сохранить надетое', 'Save equipped'), () => send('save', {name: title.value.trim()}), true)),
      transfer, details, list);
    if (data.code) code.select();
  }
  async function send(action = '', payload) {
    if (!active || busy) return;
    busy = body.disabled = true;
    notice.textContent = t('Загрузка…', 'Loading…');
    notice.classList.remove('ir-error');
    const res = await apiRequest('/api/cosmetics/outfits' + (action ? '/' + action : ''), {
      silentError: true, cache: 'no-store',
      ...(action ? {method: 'POST', headers: {'Content-Type':'application/json','X-BS-Outfit':'1'}, body: JSON.stringify(payload)} : {signal})
    });
    if (!active || signal?.aborted) return;
    busy = body.disabled = false;
    if (!res.ok) {
      if (res.status === 403 || ['player','unavailable'].includes(res.code)) render({status:'unlinked'});
      notice.textContent = res.code ? msg(res.code) : t('Не удалось связаться с сервером.', 'Could not reach the server.');
      notice.classList.add('ir-error');
      return;
    }
    const data = res.data.data;
    notice.textContent = messages[data.status] ? msg(data.status) : '';
    render(data, payload?.name || '');
  }
  function detach() {
    active = false;
    clearTimeout(expiry);
    rows = [];
    signal?.removeEventListener('abort', detach);
    window.removeEventListener('pagehide', detach);
    container.remove();
  }
  window.addEventListener('pagehide', detach, {once:true});
  signal?.addEventListener('abort', detach, {once:true});
  send();
  return detach;
}

window.COSM_I18N = COSM_I18N;
window.loadCosmetics = loadCosmetics;
window.applyLangCosmetics = applyLangCosmetics;
window.wireCosmeticsEvents = wireCosmeticsEvents;
window.switchCosmSubtab = switchCosmSubtab;
window.focusCosmeticChange = focusCosmeticChange;
})();
