// ===== TAB 10: CRAFTING & POOLS (VAAL CORRUPTION, SYNTHESIS, DRY-RUN SIMULATOR) =====
var craftingLoaded = false;
(() => {
let craftingState = null; // { config, summary, targetCategories, vaalOverridesEnriched, vaalInjectedEnriched, synthOverridesEnriched, synthInjectedEnriched }
let craftingSaved = null; // normalized last saved config snapshot
let craftingDraft = null; // working copy of config
let craftModMeta = {}; // modId -> { description, defaultDescription, level, domain, generationType, sourceKind, verifyInCombat, stats }
let craftSynthPage = 1;
let craftSynthTotal = 0;
let craftPoolsSource = 'influence';
let craftPoolsPage = 1;
let craftPoolsTotal = 0;
let craftBenchPage = 1;
let craftBenchTotal = 0;
let craftModalContext = null; // { target: 'vaal'|'synthesis'|'pools'|'bench', kind: 'inject'|'override'|'pool_rule', source: ..., page: 1, picked: null }
const poolsRequests = latestRequest();
const benchRequests = latestRequest();
const synthRequests = latestRequest();
const modRequests = latestRequest();
let lastCraftSimData = null;

const CRAFT_I18N = {
  ru: {
    pageTitle: 'Крафт и пулы',
    pageSub: 'Шансы осквернения, свойства Synthesis, пулы аффиксов и рецепты станка. Проверьте черновик в симуляторе перед сохранением.',
    save: 'Сохранить',
    reset: 'Сбросить',
    subVaal: 'Осквернение (Ваал)',
    subSynth: 'Synthesis (1–3 имплисита)',
    subPools: 'Пулы крафта (Влияния / Эссенции / Delve)',
    subBench: 'Станок и Harvest',
    subSim: 'Симулятор',
    vaalTitle: 'Сфера Ваал и Алтарь осквернения',
    vaalDesc: 'Собственные веса исходов для Сферы Ваал и Алтаря. Поддерживается предпросмотр с Замком Хинекоры. По умолчанию выключено.',
    vaalEnabled: 'Использовать свои правила осквернения',
    vaalDrops: 'Применять пул к осквернённым дропам',
    eqTitle: 'Экипировка (Сфера Ваал)',
    eqNone: 'Ничего не происходит', eqWhite: 'Белые сокеты (1–3)', eqImp: 'Ваал-имплисит', eqBrick: 'Редкий предмет с 6 свойствами',
    jwTitle: 'Самоцветы (Сфера Ваал)',
    jwNone: 'Ничего не происходит', jwImp: 'Ваал-имплисит', jwBrick: 'Редкий самоцвет', jwUniq: 'Уникальный самоцвет Ваал',
    gmTitle: 'Камни умений (Сфера Ваал)',
    gmNone: 'Ничего не происходит', gmLvl: 'Изменение уровня (±1)', gmQual: 'Изменение качества (±1..10%)', gmVaal: 'Ваал-версия камня',
    gmLvlUp: 'Шанс +1 уровня вместо -1 (%)', gmQualUp: 'Шанс +качества вместо -качества (%)',
    gmGuarTitle: 'Гарантированные исходы',
    gmPreset2123: '21/23 Vaal',
    gmPresetWeights: 'По весам',
    gmGuarLvl: '+1 к уровню (до макс.+1)',
    gmGuarQual: '23% качества (без снижения)',
    gmGuarVaal: 'Vaal-версия (если существует)',
    gmGuarHintOff: 'Выключено: действует взвешенный ролл ниже.',
    gmGuarHintOn: 'Включено: выбранные гарантии объединяются, веса ниже игнорируются. Камни без Vaal-версии остаются на своей базе.',
    gmBadgeLvl: '+1 ур',
    gmBadgeQual: '23% кач',
    gmBadgeVaal: 'Vaal',
    dcTitle: 'Двойное осквернение на Алтаре',
    dcTwo: '2 ваал-имплисита', dcWhite: 'Все белые сокеты', dcRare: 'Редкий предмет с влиянием', dcDestroy: 'Уничтожение предмета (0 = выкл)',
    vaalPoolTitle: 'Пул свойств Ваал',
    vaalPoolHlp: 'Добавляйте любые свойства из полного каталога (включая чармы Viridian Wildwood) на выбранные типы предметов или меняйте веса обычных имплиситов.',
    btnVaalInject: '+ Добавить свойство',
    btnQuickCharms: 'Добавить свойства чармов Viridian Wildwood для самоцветов',
    btnVaalNative: 'Изменить исходный пул Ваал',
    injListTitle: 'Добавленные свойства',
    ovListTitle: 'Изменения исходного пула',
    emptyList: 'Пока нет добавленных записей.',
    synthTitle: 'Synthesis предметов',
    synthDesc: 'При выпадении с монстров, боссов и из сундуков предмет получает до трёх собственных свойств разных семейств. По умолчанию выключено.',
    synthEnabled: 'Включить выпадение предметов Synthesis',
    synthMinLvl: 'Мин. уровень локации',
    synthUniq: 'Synthesis уникальных предметов',
    synthUniqOn: 'Разрешить (%)',
    synthKeep: 'Обычные аффиксы',
    synthKeepHlp: 'Сохранять выпавшие явные свойства (иначе чистая база)',
    synthReroll: 'Обновление свойств Synthesis',
    synthRerollHlp: 'Разрешить команду /synth_reroll с оплатой указанной валютой',
    synthRerollCur: 'Валюта для /synth_reroll',
    synthRerollCost: 'Стоимость (шт.)',
    synthSrcTitle: 'Шансы выпадения баз Synthesis по источникам (%)',
    srcNormal: 'Обычные мобы (%)', srcMagic: 'Магические мобы (%)', srcRare: 'Редкие мобы (%)', srcUnique: 'Уникальные мобы (%)',
    srcMapBoss: 'Боссы карт (%)', srcSynthBoss: 'Боссы Synthesis / Кортекс (%)', srcChest: 'Сундуки (%)', srcStrongbox: 'Ларцы (%)',
    synthCntTitle: 'Распределение количества имплиситов (веса)',
    cnt1: '1 имплисит', cnt2: '2 имплисита', cnt3: '3 имплисита',
    synthCntHlp: 'Веса автоматически нормализуются в проценты. Всегда выбираются свойства из разных семейств (без дублей).',
    synthPoolTitle: 'Свойства Synthesis и их веса',
    synthPoolHlp: 'Если у свойства нет веса в каталоге, для колец берётся список награды Winter’s Embrace, для остальных баз — свойства с характеристиками подходящих аффиксов. Расчётный вес равен 500. Свойства без подходящей категории можно добавить вручную.',
    btnSynthInject: '+ Добавить свойство Synthesis',
    synthBrowseTitle: 'Каталог свойств Synthesis',
    synthSearchPh: 'Поиск по тексту свойства или ID мода...',
    simTitle: 'Симулятор крафта (использует текущие настройки на экране)',
    simMode: 'Режим симуляции', simVaal: 'Сфера Ваал', simDouble: 'Двойное осквернение (Алтарь)', simSynth: 'Synthesis (1–3 свойства)', simCraft: 'Крафт аффиксов',
    simInf: 'Влияние (для ролла крафта)',
    poolsTitle: 'Пулы крафта: Влияния, Эссенции, Ископаемые (Delve), Элдрич и Обычные аффиксы',
    poolsDesc: 'Меняет веса, удаляет моды, добавляет целевые теги и усиливает диапазоны Мин..Макс (влияет на валюту, Эссенции, Ископаемые, Влияния и Harvest). По умолчанию выключено. Уникальные варианты Foulborn, моды храма и рекомбинатора доступны в каталоге ItemCrafter ядра 3.29. Здесь редактируются веса обычных пулов.',
    poolsEnabled: 'Включить правки пулов крафта',
    poolsInfMult: 'Множитель весов влияний (×)',
    poolsDelveMult: 'Множитель весов Delve / Ископаемых (×)',
    poolsHighMult: 'Буст верхних тиров Т1–Т2 (×)',
    poolsHighLvl: 'Мин. уровень предмета верхних тиров',
    poolsPresetInf2: 'Усилить пул влияний ×2',
    poolsPresetT12: 'Буст тиров Т1–Т2 ×1.5',
    poolsOpenEditor: '+ Добавить или изменить свойство',
    poolsRulesTitle: 'Активные индивидуальные правила пулов (Было → Стало)',
    poolsBrowseTitle: 'Браузер модов пулов крафта',
    poolsSearchPh: 'Поиск по тексту свойства или ID мода...',
    srcAffix: 'Обычные аффиксы', srcBench: 'Станок крафта',
    poolRemLbl: 'Удалить из пула', poolRemHlp: 'Полностью убрать мод (пустые веса появления)',
    poolMultLbl: 'Множитель веса (×)', poolExtraLbl: 'Доп. теги:вес (через запятую)',
    benchTitle: 'Станок крафта',
    benchDesc: 'Доступ к рецептам и настройка диапазонов станочных свойств.',
    benchEnabled: 'Включить настройки Станка крафта',
    benchUnlock: 'Все рецепты станка в лиге',
    benchUnlockHlp: 'Автоматически выдавать игрокам все рецепты станка при входе в локацию',
    benchMult: 'Глобальный множитель роллов станка (×)',
    benchMultHlp: 'При ×1 диапазоны исходные. При ×1,25 числовые границы увеличены на 25 %. Флаги сохраняются.',
    benchHonestNote: 'Настройки меняют доступ к рецептам и числовые границы свойств. Стоимость в валюте, лимит нескольких свойств и формулы рекомбинатора остаются прежними.',
    harvestTitle: 'Классический крафт Harvest',
    harvestDesc: 'Опциональные рецепты Augment, Remove, Remove-Add по тегам и Reforge Keep Prefixes / Keep Suffixes за реальный Lifeforce (Wild / Vivid / Primal + Sacred). По умолчанию выключено.',
    harvestEnabled: 'Включить классический Harvest',
    harvestAug: 'Augment (добавить мод тега)',
    harvestRem: 'Remove (удалить мод тега)',
    harvestRemAdd: 'Remove-Add (заменить мод тега)',
    harvestKeep: 'Keep Prefixes / Keep Suffixes',
    harvestInf: 'Предметы с влиянием и Synthesis',
    harvestInfHlp: 'Разрешить влияние и Синтез в рецептах по тегу, lucky и upgrade. Для fracture эти предметы всегда запрещены.',
    harvestMeta: 'Защита метамодов',
    harvestMetaHlp: 'Учитывать защиту сторон и запреты модов атаки и чар в исходных рецептах. Расколотые моды защищены всегда.',
    harvestCost: 'Множитель цены Lifeforce (×)',
    harvestCostHlp: 'Диапазон 0.1–10.0. Итоговая стоимость каждого ресурса не ниже 1.',
    harvestDye: 'Тег elemental',
    harvestExpanded: 'Расширенный · fire/cold/lightning',
    harvestLiteral: 'Только буквальный тег elemental',
    harvest311: 'Рецепты Жатвы 3.11',
    harvestPriceHint: 'Введите базовую цену. Рядом показан итог с множителем. Тег выбирает вид Lifeforce. Для augment lucky без тега используется Wild.',
    harvestPriceReset: 'Вернуть базовые цены',
    harvestPriceError: 'Укажите целую цену Lifeforce в допустимом диапазоне.',
    harvestHow: 'Поместите один предмет в станок или возьмите его на курсор. Команда /harvest preview перед рецептом проверяет цену без списания.',
    harvestLocked: 'Расколотые моды и метамоды защищены во всех семи семействах. Идеальные броски станка действуют только на изменяемые значения.',
    harvestConflict: 'Загружен harvestcrafts. Встроенные рецепты приостановлены.',
    harvestTagged: 'По тегу',
    harvestNon: 'Заменить мод без тега на мод с тегом',
    harvestRandom: 'Перебросить числа у модов с тегом',
    harvestLucky: 'Лучшее из двух значений с учётом направления характеристики',
    harvestAugLucky: 'Добавить мод с двумя бросками значений',
    harvestReforge: 'Перековать редкий предмет. more выбирает из 3 по совпадениям, best из 10 по среднему уровню модов.',
    harvestFracture: 'Расколоть мод. Нужно 5 модов или 3 на стороне, без влияния и Синтеза.',
    harvestUpgrade: 'Повысить магический предмет до редкого. Все новые моды должны поместиться. high берёт старшие тиры.',
    harvestWild: 'Дикая',
    harvestVivid: 'Яркая',
    harvestPrimal: 'Первобытная',
    harvestNote: 'Станок поддерживает 11 штатных Augment. Команда /harvest открывает 16 тегов и дополнительные рецепты. Введите /harvest help для списка.',
    benchOvTitle: 'Индивидуальные правки рецептов станка (Было → Стало)',
    benchBrowseTitle: 'Все свойства Станка крафта',
    benchSearchPh: 'Поиск станочного рецепта по названию или ID...',
    toastPresetApplied: 'Быстрый пресет применён в черновик! Нажмите «Сохранить» для активации.',
    simCat: 'Тип предмета', simIlvl: 'Уровень предмета', simCount: 'Число прокруток (10–5000)',
    simRun: 'Прокрутить', simRunning: 'Симуляция...',
    modalTitleInject: 'Добавление свойства из каталога',
    modalTitleOverride: 'Редактор исходного пула',
    modSearchPh: 'Поиск по тексту свойства или ID мода...',
    srcAll: 'Все моды', srcCharm: 'Чармы Viridian Wildwood', srcSynth: 'Имплиситы Synthesis', srcVaal: 'Свойства Ваал', srcInf: 'Влияния', srcEss: 'Эссенции', srcDelve: 'Ископаемые (Delve)',
    pickCats: 'Целевые категории предметов:', pickWeight: 'Вес (0 = удалить из пула)', pickIlvl: 'Мин. уровень предмета', pickStats: 'Диапазоны Мин..Макс',
    confirmAdd: 'Добавить / применить',
    verifyBadge: 'Проверить в бою',
    injectedBadge: 'Инжекция',
    removedBadge: 'Удалён (вес 0)',
    weightLbl: 'Вес', ilvlLbl: 'ур. ≥', ilvlShort: 'ур.', domainLbl: 'Домен', genLbl: 'Тип', editBtn: 'Править', delBtn: 'Удалить', closeBtn: 'Закрыть',
    allTags: 'Все классы / теги',
    countFound: n => `Найдено: ${n}`,
    toastSaved: 'Настройки «Крафт и пулы» сохранены и применены!',
    toastSaveFailed: 'Ошибка сохранения',
    toastReset: 'Настройки «Крафт и пулы» сброшены в ваниль (оверлеи сняты).',
    toastQuickAdded: n => `Добавлено статовых чармов Affliction: ${n}. Нажмите «Сохранить» для применения.`,
    confirmReset: 'Вернуть исходные настройки крафта, осквернения, Synthesis и станка?',
    simError: 'Для этой категории не найдена подходящая база.',
    emptyPool: 'Нет подходящих свойств. Проверьте уровень предмета и веса.',
    simOnly: 'Предпросмотр настроек. В игре этот раздел выключен.',
    needCategory: 'Выберите хотя бы одну категорию предметов.',
    badTags: 'Укажите тег и целый вес от 0 до 1 000 000. Пример — ring:500, default:0.',
    zeroGroup: 'Для каждого включённого набора нужен хотя бы один положительный вес.',
    stock: 'Базовый вес',
    outcomes: {
      no_change: 'Ничего не произошло',
      white_sockets: 'Белые сокеты (1–3)',
      implicit: 'Ваал-имплисит',
      brick_rare: 'Редкий предмет',
      vaal_unique: 'Уникальный самоцвет Ваал',
      two_implicits: '2 ваал-имплисита',
      all_white_sockets: 'Все белые сокеты',
      influenced_rare: 'Редкий предмет с влиянием',
      destroy: 'Уничтожение предмета',
      empty_pool: 'Нет доступных аффиксов', synth_0: 'Synthesis невозможен',
      synth_1: 'Synthesis: 1 имплисит',
      synth_2: 'Synthesis: 2 имплисита',
      synth_3: 'Synthesis: 3 имплисита',
      craft_prefix: 'Префикс',
      craft_suffix: 'Суффикс'
    },
    currencies: {
      'Metadata/Items/Currency/CurrencyRerollRare': 'Сфера хаоса',
      'Metadata/Items/Currency/CurrencyUpgradeMagicToRare': 'Сфера царей',
      'Metadata/Items/Currency/CurrencyRemoveMod': 'Сфера отмены',
      'Metadata/Items/Currency/CurrencyAddModToRare': 'Сфера возвышения',
      'Metadata/Items/Currency/CurrencyModValues': 'Божественная сфера'
    },
    influences: {
      none: 'Нет', shaper: 'Создатель', elder: 'Древний', crusader: 'Крестоносец', redeemer: 'Избавительница', hunter: 'Охотник', warlord: 'Вождь'
    },
    simBase: 'База', simPool: 'Модов в пуле', simInj: 'Инжекций в пуле', simTopTitle: 'ТОП выпавших свойств',
    simThMod: 'Свойство', simThHits: 'Выпало', simThPctRuns: '% от прокруток', simThPctRolls: '% среди роллов',
    simModeStd: 'Обычный симулятор',
    simModeRecomb: 'Recombinator A/B',
    rcTitle: 'Сравнение вариантов Recombinator',
    rcDesc: 'Сравните стоимость в золоте и пыли и шанс переноса для двух вариантов A и B без изменения сохранений.',
    rcItemPairTitle: 'Пара исходных предметов',
    rcOptionsTitle: 'Варианты сравнения A и B',
    rcCompare: 'Сравнить',
    rcSwap: 'Поменять A и B',
    rcReadOnly: 'Только расчёт',
    rcMetric: 'Параметр',
    rcCost: 'Золото и пыль',
    rcGold: 'Золото',
    rcDust: 'Пыль',
    rcChance: 'Шанс переноса',
    rcPair: 'Пара предметов',
    rcBase0: 'Предмет 1',
    rcBase1: 'Предмет 2',
    rcIlvl: 'Уровень предмета',
    rcMod0: 'Свойство 1',
    rcMod1: 'Свойство 2',
    rcModeA: 'Вариант A',
    rcModeB: 'Вариант B',
    rcPred: 'Предсказуемый',
    rcRand: 'Случайный',
    rcModsA: 'Выбор A',
    rcModsB: 'Выбор B',
    rcUse0: 'Свойство предмета 1',
    rcUse1: 'Свойство предмета 2',
    rcGoldUnit: 'золото',
    rcDustUnit: 'пыль',
    rcPpUnit: 'п. п.',
    rcRetry: 'Повторить',
    rcRandomDashNote: 'В случайном режиме шанс переноса не фиксирован и отображается прочерком «—» (это не приравнивается к 0%).',
    rcUnavailable: 'Сервис расчёта Recombinator недоступен (HTTP 503). Проверьте каталоги или повторите попытку позже.',
    rcError: 'Не удалось выполнить сравнение.',
    rcConflict: 'Данные обновились. Нажмите «Сравнить» после обновления каталога.',
    rcRegion: 'Таблица сравнения Recombinator'
  },
  en: {
    pageTitle: 'Crafting & Pools',
    pageSub: 'Custom Vaal & Double Corruptions, Synthesis Return (1–3 implicits), cross-domain Mods.dat injector & Dry-Run simulator.',
    save: 'Save',
    reset: 'Reset',
    subVaal: 'Vaal Corruptions',
    subSynth: 'Synthesis (1–3 Implicits)',
    subPools: 'Crafting Pools (Influences / Essences / Delve)',
    subBench: 'Bench & Harvest',
    subSim: 'Simulator (Dry-Run)',
    vaalTitle: 'Custom Corruptions (Vaal Orb & Double Corrupt)',
    vaalDesc: 'Intercepts Vaal Orb and Altar of Corruption before vanilla logic (supports Hinekora\'s Lock preview). Off by default.',
    vaalEnabled: 'Enable custom corruptions',
    vaalDrops: 'Apply custom pool to corrupted drops',
    eqTitle: 'Equipment (Vaal Orb)',
    eqNone: 'No change', eqWhite: 'White sockets (1–3)', eqImp: 'Vaal implicit', eqBrick: 'Brick to 6-mod rare',
    jwTitle: 'Jewels (Vaal Orb)',
    jwNone: 'No change', jwImp: 'Vaal implicit', jwBrick: 'Brick to rare', jwUniq: 'Vaal unique jewel',
    gmTitle: 'Skill Gems (Vaal Orb)',
    gmNone: 'No change', gmLvl: 'Level change (±1)', gmQual: 'Quality change (±1..10%)', gmVaal: 'Vaal gem variant',
    gmLvlUp: 'Chance of +1 level instead of -1 (%)', gmQualUp: 'Chance of +quality instead of -quality (%)',
    gmGuarTitle: 'Guaranteed outcomes',
    gmPreset2123: '21/23 Vaal',
    gmPresetWeights: 'Weighted',
    gmGuarLvl: '+1 level (up to max+1)',
    gmGuarQual: '23% quality (never lowers)',
    gmGuarVaal: 'Vaal variant (if available)',
    gmGuarHintOff: 'Off: weighted roll below applies.',
    gmGuarHintOn: 'On: selected guarantees combine and bypass the weights below. Gems without a Vaal variant keep their base.',
    gmBadgeLvl: '+1 lvl',
    gmBadgeQual: '23% qual',
    gmBadgeVaal: 'Vaal',
    dcTitle: 'Double Corrupt (Locus of Corruption)',
    dcTwo: '2 Vaal implicits', dcWhite: 'All white sockets', dcRare: 'Influenced rare', dcDestroy: 'Destroy item (0 = never)',
    vaalPoolTitle: 'Custom Vaal Implicit Pool & Cross-Domain Injector',
    vaalPoolHlp: 'Inject any mod from the full Mods.dat catalog (including Affliction Charms) into chosen item categories, or reweight/remove native Vaal implicits.',
    btnVaalInject: '+ Inject Mod',
    btnQuickCharms: 'Quick Add Top Stat Affliction Charms to Jewel Corruptions',
    btnVaalNative: 'Edit Native Vaal Pool',
    injListTitle: 'Injected Mods (Cross-Domain)',
    ovListTitle: 'Native Pool Overrides (Weights / Removal / Ranges)',
    emptyList: 'No entries added yet.',
    synthTitle: 'Synthesis Return (1–3 Implicits)',
    synthDesc: 'Add up to three implicits from different families to monster, boss and chest drops. Off by default.',
    synthEnabled: 'Enable Synthesis item drops',
    synthMinLvl: 'Min area level',
    synthUniq: 'Synthesis on Unique items',
    synthUniqOn: 'Allow (%)',
    synthKeep: 'Regular affixes',
    synthKeepHlp: 'Keep rolled explicit modifiers (else clean normal base)',
    synthReroll: 'Reroll synthesis implicits (/synth_reroll)',
    synthRerollHlp: 'Allow /synth_reroll command (keeps Blessed Orb vanilla)',
    synthRerollCur: 'Currency for /synth_reroll',
    synthRerollCost: 'Cost (stack)',
    synthSrcTitle: 'Synthesis Base Drop Chances by Source (%)',
    srcNormal: 'Normal mobs (%)', srcMagic: 'Magic mobs (%)', srcRare: 'Rare mobs (%)', srcUnique: 'Unique mobs (%)',
    srcMapBoss: 'Map bosses (%)', srcSynthBoss: 'Synthesis bosses / Cortex (%)', srcChest: 'Chests (%)', srcStrongbox: 'Strongboxes (%)',
    synthCntTitle: 'Implicit Count Distribution (Weights)',
    cnt1: '1 implicit', cnt2: '2 implicits', cnt3: '3 implicits',
    synthCntHlp: 'Weights automatically normalize to percentages. Implicits are always drawn from distinct mod families.',
    synthPoolTitle: 'Synthesis Pool Injections & Overrides',
    synthPoolHlp: 'When catalog weights are missing, rings use the Winter’s Embrace pool. Other bases use matching affix stats. Each eligible modifier starts at weight 500. Add unassigned modifiers manually.',
    btnSynthInject: '+ Inject Mod into Synthesis',
    synthBrowseTitle: 'All Native Synthesis Implicits Browser',
    synthSearchPh: 'Search by stat text or ModId (e.g. charge, explode, maximum, onslaught)...',
    simTitle: 'Dry-Run Simulator (uses current draft settings on screen)',
    simMode: 'Simulation Mode', simVaal: 'Vaal Orb', simDouble: 'Double Corrupt (Altar)', simSynth: 'Synthesis Drop (1–3 Implicits)', simCraft: 'Craft Roll (Affixes + Influences)',
    simInf: 'Influence (for Craft Roll)',
    poolsTitle: 'Crafting Pools: Influences, Essences, Fossils (Delve), Eldritch & Affixes',
    poolsDesc: 'Reweights/removes mods, adds target item/influence tags, and buffs Min..Max ranges (affects currency, Essences, Fossils, Influences & Harvest). Off by default. The core 3.29 ItemCrafter catalog includes Foulborn uniques, Temple and Recombinator modifiers. This panel edits regular pool weights.',
    poolsEnabled: 'Enable crafting pool overrides',
    poolsInfMult: 'Influence mod weight multiplier (×)',
    poolsDelveMult: 'Delve / Fossil weight multiplier (×)',
    poolsHighMult: 'High-tier T1–T2 affix boost (×)',
    poolsHighLvl: 'High-tier min ilvl',
    poolsPresetInf2: 'Boost Influence Pool ×2',
    poolsPresetT12: 'Boost T1–T2 Tiers ×1.5',
    poolsOpenEditor: '+ Inject / Edit Pool Mod',
    poolsRulesTitle: 'Active Per-Mod Pool Rules (Before → After)',
    poolsBrowseTitle: 'Crafting Pool Mod Browser',
    poolsSearchPh: 'Search by stat text or ModId (e.g. explode, tailwind, curse, life, suppress)...',
    srcAffix: 'Regular Affixes', srcBench: 'Crafting Bench',
    poolRemLbl: 'Remove from pool', poolRemHlp: 'Completely remove mod (empty SpawnWeights)',
    poolMultLbl: 'Weight multiplier (×)', poolExtraLbl: 'Extra tag:weight (comma-separated)',
    benchTitle: 'Crafting Bench',
    benchDesc: 'Unlock all bench recipes across the league and scale/edit Min..Max roll ranges of Crafting Bench mods (Domain 9). Off by default.',
    benchEnabled: 'Enable Crafting Bench overrides',
    benchUnlock: 'Unlock all bench recipes in league',
    benchUnlockHlp: 'Automatically grants every bench recipe unlock flag when players enter an area',
    benchMult: 'Global bench roll multiplier (×)',
    benchMultHlp: '1.0 = vanilla; 1.25 = +25% numeric Min..Max on all bench crafts (leaves binary flags intact)',
    benchHonestNote: 'These controls affect recipe access and numeric ranges. Currency costs, the crafted modifier limit and Recombinator formulas remain unchanged.',
    harvestTitle: 'Classic Harvest Crafting',
    harvestDesc: 'Optional tagged Augment, Remove, Remove-Add, and Reforge Keep Prefixes / Keep Suffixes crafts for real Lifeforce (Wild / Vivid / Primal + Sacred). Off by default.',
    harvestEnabled: 'Enable Classic Harvest',
    harvestAug: 'Augment (add tagged mod)',
    harvestRem: 'Remove (remove tagged mod)',
    harvestRemAdd: 'Remove-Add (replace tagged mod)',
    harvestKeep: 'Keep Prefixes / Keep Suffixes',
    harvestInf: 'Influenced & Synthesised items',
    harvestInfHlp: 'Allow influence and synthesis in tagged, lucky and upgrade recipes. Fracturing these items is always blocked.',
    harvestMeta: 'Respect metamods',
    harvestMetaHlp: 'Respect side locks and attack or caster bans in original recipes. Fractured modifiers are always protected.',
    harvestCost: 'Lifeforce cost multiplier (×)',
    harvestCostHlp: 'Range 0.1–10.0. Each required currency cost is clamped to at least 1.',
    harvestDye: 'Elemental tag',
    harvestExpanded: 'Expanded · fire/cold/lightning',
    harvestLiteral: 'Literal elemental tag only',
    harvest311: 'Harvest 3.11 recipes',
    harvestPriceHint: 'Enter base prices. The amount beside each price includes the multiplier. Tags select the Lifeforce type. Untagged augment lucky uses Wild.',
    harvestPriceReset: 'Restore base prices',
    harvestPriceError: 'Enter a whole Lifeforce price within the allowed range.',
    harvestHow: 'Place one item in the station or on the cursor. Use /harvest preview before a recipe for a free price check.',
    harvestLocked: 'All seven families protect fractured modifiers and metacrafts. Bench Perfect Rolls only affects changed values.',
    harvestConflict: 'harvestcrafts is loaded. Built-in recipes are suspended.',
    harvestTagged: 'By tag',
    harvestNon: 'Replace an untagged modifier with a tagged one',
    harvestRandom: 'Reroll numeric values of tagged modifiers',
    harvestLucky: 'Keep the better of two rolls for each stat, accounting for lower-is-better values',
    harvestAugLucky: 'Add a modifier with two value rolls',
    harvestReforge: 'Reforge a rare item. More chooses the most matches in 3 rolls, best takes the highest mean modifier level in 10.',
    harvestFracture: 'Fracture one modifier. Requires 5 modifiers or 3 on one side. No influence or synthesis.',
    harvestUpgrade: 'Upgrade magic to rare. All new modifiers must fit. High picks the highest available tiers.',
    harvestWild: 'Wild',
    harvestVivid: 'Vivid',
    harvestPrimal: 'Primal',
    harvestNote: 'The station supports 11 native Augments. Use /harvest for all 16 tags and additional recipes. Type /harvest help for a list.',
    benchOvTitle: 'Per-Recipe Bench Overrides (Before → After)',
    benchBrowseTitle: 'All Crafting Bench Mods (Domain 9)',
    benchSearchPh: 'Search bench craft (e.g. life, resistance, attack speed, craft)...',
    toastPresetApplied: 'Quick preset applied to draft! Click Save to activate.',
    simCat: 'Item Category', simIlvl: 'Item Level (ilvl)', simCount: 'Rolls (10–5000)',
    simRun: 'Simulate', simRunning: 'Simulating...',
    modalTitleInject: 'Mod Injector (All Mods.dat)',
    modalTitleOverride: 'Native Pool Editor',
    modSearchPh: 'Search stat text or ModId (e.g. suppress, crit, reservation, life)...',
    srcAll: 'All Mods', srcCharm: 'Affliction Charms', srcSynth: 'Synthesis Implicits', srcVaal: 'Vaal Corruptions', srcInf: 'Influences', srcEss: 'Essences', srcDelve: 'Fossils (Delve)',
    pickCats: 'Target item categories:', pickWeight: 'Weight (0 = remove from pool)', pickIlvl: 'Min ilvl', pickStats: 'Min..Max Ranges',
    confirmAdd: 'Add / Apply',
    verifyBadge: 'Verify in combat',
    injectedBadge: 'Injected',
    removedBadge: 'Removed (w=0)',
    weightLbl: 'Weight', ilvlLbl: 'ilvl ≥', ilvlShort: 'ilvl', domainLbl: 'Domain', genLbl: 'Gen', editBtn: 'Edit', delBtn: 'Remove', closeBtn: 'Close',
    allTags: 'All classes / tags',
    countFound: n => `Found: ${n}`,
    toastSaved: 'Crafting & Pools settings saved and applied live!',
    toastSaveFailed: 'Save failed',
    toastReset: 'Crafting & Pools reset to vanilla (all overlays cleared).',
    toastQuickAdded: n => `Added ${n} stat Affliction Charms. Click Save to apply.`,
    confirmReset: 'Reset all Vaal Corruption & Synthesis settings to vanilla and clear all overlays?',
    simError: 'No matching item base for this category.',
    emptyPool: 'No eligible modifiers. Check item level and weights.',
    simOnly: 'Settings preview. This section is disabled in game.',
    needCategory: 'Select at least one item category.',
    badTags: 'Use a tag and a whole weight from 0 to 1,000,000. Example — ring:500, default:0.',
    zeroGroup: 'Each enabled set needs at least one positive weight.',
    stock: 'Base weight',
    outcomes: {
      no_change: 'No change',
      white_sockets: 'White sockets (1–3)',
      implicit: 'Vaal implicit',
      brick_rare: 'Brick to rare',
      vaal_unique: 'Vaal unique jewel',
      two_implicits: '2 Vaal implicits',
      all_white_sockets: 'All white sockets',
      influenced_rare: 'Influenced rare',
      destroy: 'Destroyed',
      empty_pool: 'No available affixes', synth_0: 'No synthesis possible',
      synth_1: 'Synthesis: 1 implicit',
      synth_2: 'Synthesis: 2 implicits',
      synth_3: 'Synthesis: 3 implicits',
      craft_prefix: 'Prefix',
      craft_suffix: 'Suffix'
    },
    currencies: {
      'Metadata/Items/Currency/CurrencyRerollRare': 'Chaos Orb',
      'Metadata/Items/Currency/CurrencyUpgradeMagicToRare': 'Regal Orb',
      'Metadata/Items/Currency/CurrencyRemoveMod': 'Orb of Annulment',
      'Metadata/Items/Currency/CurrencyAddModToRare': 'Exalted Orb',
      'Metadata/Items/Currency/CurrencyModValues': 'Divine Orb'
    },
    influences: {
      none: 'None', shaper: 'Shaper', elder: 'Elder', crusader: 'Crusader', redeemer: 'Redeemer', hunter: 'Hunter', warlord: 'Warlord'
    },
    simBase: 'Base', simPool: 'Mods in pool', simInj: 'Injected in pool', simTopTitle: 'Top Rolled Implicits',
    simThMod: 'Modifier', simThHits: 'Hits', simThPctRuns: '% of runs', simThPctRolls: '% of rolls',
    simModeStd: 'Standard simulator',
    simModeRecomb: 'Recombinator A/B',
    rcTitle: 'Compare recombinator options',
    rcDesc: 'Compare gold cost, dust cost, and transfer chance for options A and B without changing saves.',
    rcItemPairTitle: 'Source item pair',
    rcOptionsTitle: 'Comparison options A and B',
    rcCompare: 'Compare',
    rcSwap: 'Swap A and B',
    rcReadOnly: 'Calculation only',
    rcMetric: 'Metric',
    rcCost: 'Gold and dust',
    rcGold: 'Gold',
    rcDust: 'Dust',
    rcChance: 'Transfer chance',
    rcPair: 'Item pair',
    rcBase0: 'Item 1',
    rcBase1: 'Item 2',
    rcIlvl: 'Item level',
    rcMod0: 'Modifier 1',
    rcMod1: 'Modifier 2',
    rcModeA: 'Option A',
    rcModeB: 'Option B',
    rcPred: 'Predictable',
    rcRand: 'Unpredictable',
    rcModsA: 'Selection A',
    rcModsB: 'Selection B',
    rcUse0: 'Use item 1 modifier',
    rcUse1: 'Use item 2 modifier',
    rcGoldUnit: 'gold',
    rcDustUnit: 'dust',
    rcPpUnit: 'pp',
    rcRetry: 'Retry',
    rcRandomDashNote: 'In Unpredictable mode, transfer chance is not fixed and is shown as "—" (this does not mean 0%).',
    rcUnavailable: 'Recombinator calculation service is unavailable (HTTP 503). Check catalogs or retry later.',
    rcError: 'Could not compare options.',
    rcConflict: 'Game data changed. Refresh the catalog and compare again.',
    rcRegion: 'Recombinator comparison table'
  }
};

function CRAFT_T() { return CRAFT_I18N[lang] || CRAFT_I18N.ru; }

function applyLangCrafting() {
  const t = CRAFT_T();
  const set = (id, v) => { const el = $(id); if (el) el.textContent = v; };
  set('lblCraftPageTitle', t.pageTitle);
  set('lblCraftPageSub', t.pageSub);
  set('btnSaveCraft', t.save);
  set('btnResetCraft', t.reset);
  set('cSubVaal', t.subVaal);
  set('cSubSynth', t.subSynth);
  set('cSubPools', t.subPools);
  set('cSubBench', t.subBench);
  set('cSubSim', t.subSim);

  set('lblCVaalTitle', t.vaalTitle);
  set('hlpCVaalDesc', t.vaalDesc);
  set('lblCVaalEnabled', t.vaalEnabled);
  set('lblCVaalDrops', t.vaalDrops);
  set('lblCVaalEqTitle', t.eqTitle);
  set('lblCVEqNone', t.eqNone); set('lblCVEqWhite', t.eqWhite); set('lblCVEqImp', t.eqImp); set('lblCVEqBrick', t.eqBrick);
  set('lblCVaalJwTitle', t.jwTitle);
  set('lblCVJwNone', t.jwNone); set('lblCVJwImp', t.jwImp); set('lblCVJwBrick', t.jwBrick); set('lblCVJwUniq', t.jwUniq);
  set('lblCVaalGmTitle', t.gmTitle);
  set('lblCVGmGuarTitle', t.gmGuarTitle);
  set('btnVGmPreset2123', t.gmPreset2123);
  set('btnVGmPresetWeights', t.gmPresetWeights);
  set('lblCVGmGuarLvl', t.gmGuarLvl);
  set('lblCVGmGuarQual', t.gmGuarQual);
  set('lblCVGmGuarVaal', t.gmGuarVaal);
  set('hlpCVGmGuar', ($('cVGmGuarLvl')?.checked || $('cVGmGuarQual')?.checked || $('cVGmGuarVaal')?.checked) ? t.gmGuarHintOn : t.gmGuarHintOff);
  set('lblCVGmNone', t.gmNone); set('lblCVGmLvl', t.gmLvl); set('lblCVGmQual', t.gmQual); set('lblCVGmVaal', t.gmVaal);
  set('lblCVGmLvlUp', t.gmLvlUp); set('lblCVGmQualUp', t.gmQualUp);
  set('lblCVaalDcTitle', t.dcTitle);
  set('lblCVDcTwo', t.dcTwo); set('lblCVDcWhite', t.dcWhite); set('lblCVDcRare', t.dcRare); set('lblCVDcDestroy', t.dcDestroy);
  set('lblCVaalPoolTitle', t.vaalPoolTitle);
  set('hlpCVaalPool', t.vaalPoolHlp);
  set('btnVaalOpenInjector', t.btnVaalInject);
  set('btnVaalQuickCharms', t.btnQuickCharms);
  set('btnVaalOpenNative', t.btnVaalNative);
  set('lblCVaalInjListTitle', t.injListTitle);
  set('lblCVaalOvListTitle', t.ovListTitle);

  set('lblCSynthTitle', t.synthTitle);
  set('hlpCSynthDesc', t.synthDesc);
  set('lblCSynthEnabled', t.synthEnabled);
  set('lblCSynthMinLvl', t.synthMinLvl);
  set('lblCSynthUniq', t.synthUniq); set('lblCSynthUniqOn', t.synthUniqOn);
  set('lblCSynthKeep', t.synthKeep); set('hlpCSynthKeep', t.synthKeepHlp);
  set('lblCSynthReroll', t.synthReroll); set('hlpCSynthReroll', t.synthRerollHlp);
  set('lblCSynthRerollCur', t.synthRerollCur); set('lblCSynthRerollCost', t.synthRerollCost);
  set('lblCSynthSrcTitle', t.synthSrcTitle);
  set('lblCSrcNormal', t.srcNormal); set('lblCSrcMagic', t.srcMagic); set('lblCSrcRare', t.srcRare); set('lblCSrcUnique', t.srcUnique);
  set('lblCSrcMapBoss', t.srcMapBoss); set('lblCSrcSynthBoss', t.srcSynthBoss); set('lblCSrcChest', t.srcChest); set('lblCSrcStrongbox', t.srcStrongbox);
  set('lblCSynthCntTitle', t.synthCntTitle);
  set('lblCSCnt1', t.cnt1); set('lblCSCnt2', t.cnt2); set('lblCSCnt3', t.cnt3);
  set('hlpCSynthCnt', t.synthCntHlp);
  set('lblCSynthPoolTitle', t.synthPoolTitle);
  set('hlpCSynthPool', t.synthPoolHlp);
  set('btnSynthOpenInjector', t.btnSynthInject);
  set('lblCSynthInjListTitle', t.injListTitle);
  set('lblCSynthOvListTitle', t.ovListTitle);
  set('lblCSynthBrowseTitle', t.synthBrowseTitle);
  if ($('cSynthSearchInput')) $('cSynthSearchInput').placeholder = t.synthSearchPh;

  set('lblCSimTitle', t.simTitle);
  set('lblCSimMode', t.simMode);
  set('optCSimVaal', t.simVaal); set('optCSimDouble', t.simDouble); set('optCSimSynth', t.simSynth); set('optCSimCraft', t.simCraft);
  set('lblCSimCat', t.simCat); set('lblCSimInf', t.simInf); set('lblCSimIlvl', t.simIlvl); set('lblCSimCount', t.simCount);
  set('btnRunCraftSim', t.simRun);

  set('lblCPoolsTitle', t.poolsTitle); set('hlpCPoolsDesc', t.poolsDesc); set('lblCPoolsEnabled', t.poolsEnabled);
  set('lblCPoolsInfMult', t.poolsInfMult); set('lblCPoolsDelveMult', t.poolsDelveMult);
  set('lblCPoolsHighMult', t.poolsHighMult); set('lblCPoolsHighLvl', t.poolsHighLvl);
  set('btnPoolsPresetInf2', t.poolsPresetInf2); set('btnPoolsPresetT12', t.poolsPresetT12);
  set('btnPoolsOpenEditor', t.poolsOpenEditor); set('lblCPoolsRulesTitle', t.poolsRulesTitle);
  set('lblCPoolsBrowseTitle', t.poolsBrowseTitle);
  if ($('cPoolsSearchInput')) $('cPoolsSearchInput').placeholder = t.poolsSearchPh;

  set('lblCBenchTitle', t.benchTitle); set('hlpCBenchDesc', t.benchDesc); set('lblCBenchEnabled', t.benchEnabled);
  set('lblCBenchUnlock', t.benchUnlock); set('hlpCBenchUnlock', t.benchUnlockHlp);
  set('lblCBenchMult', t.benchMult); set('hlpCBenchMult', t.benchMultHlp);
  set('cBenchHonestNote', t.benchHonestNote);
  set('lblCHarvestTitle', t.harvestTitle);
  set('hlpCHarvestDesc', t.harvestDesc);
  set('lblCHarvestEnabled', t.harvestEnabled);
  set('lblCHarvestAugment', t.harvestAug);
  set('lblCHarvestRemove', t.harvestRem);
  set('lblCHarvestRemoveAdd', t.harvestRemAdd);
  set('lblCHarvestKeepPreSuf', t.harvestKeep);
  set('lblCHarvestAllowInfluenced', t.harvestInf);
  set('hlpCHarvestAllowInfluenced', t.harvestInfHlp);
  set('lblCHarvestRespectMetamods', t.harvestMeta);
  set('hlpCHarvestRespectMetamods', t.harvestMetaHlp);
  set('lblCHarvestCostMult', t.harvestCost);
  set('hlpCHarvestCostMult', t.harvestCostHlp);
  set('cHarvestHonestNote', t.harvestNote);
  if (craftingLoaded) bsHarvestRecipes.render(craftingDraft?.classicHarvest);
  set('lblCBenchOvTitle', t.benchOvTitle); set('lblCBenchBrowseTitle', t.benchBrowseTitle);
  if ($('cBenchSearchInput')) $('cBenchSearchInput').placeholder = t.benchSearchPh;

  set('lblCModPoolRem', t.poolRemLbl); set('hlpCModPoolRem', t.poolRemHlp);
  set('lblCModPoolMult', t.poolMultLbl); set('lblCModPoolExtraTags', t.poolExtraLbl);

  if ($('cModSearchInput')) $('cModSearchInput').placeholder = t.modSearchPh;
  set('lblCModPickCats', t.pickCats);
  set('lblCModPickWeight', t.pickWeight);
  set('lblCModPickIlvl', t.pickIlvl);
  set('lblCModPickStatsTitle', t.pickStats);
  set('btnCraftModConfirm', t.confirmAdd);
  if ($('btnCloseCraftModModal')) $('btnCloseCraftModModal').setAttribute('aria-label', t.closeBtn);

  const curSel = $('cSynthRerollCur');
  if (curSel && t.currencies) {
    Array.from(curSel.options).forEach(opt => {
      if (t.currencies[opt.value]) opt.textContent = t.currencies[opt.value];
    });
  }
  const infSel = $('cSimInfluence');
  if (infSel && t.influences) {
    Array.from(infSel.options).forEach(opt => {
      if (t.influences[opt.value]) opt.textContent = t.influences[opt.value];
    });
  }

  populateCraftingCategorySelects();
  renderPoolsSourcePills();
  if (craftingDraft) {
    renderCraftingPools();
    updateCraftNormBadges();
    syncCraftingDisabledStates();
  }
  if (craftingLoaded) {
    if ($('cSynthBrowseCount')) $('cSynthBrowseCount').textContent = t.countFound(craftSynthTotal);
    if ($('cPoolsBrowseCount')) $('cPoolsBrowseCount').textContent = t.countFound(craftPoolsTotal);
    if ($('cBenchBrowseCount')) $('cBenchBrowseCount').textContent = t.countFound(craftBenchTotal);
    if ($('craftSubSynth') && !$('craftSubSynth').classList.contains('hidden')) loadSynthNativeList();
    if ($('craftSubPools') && !$('craftSubPools').classList.contains('hidden')) loadPoolsBrowseList();
    if ($('craftSubBench') && !$('craftSubBench').classList.contains('hidden')) loadBenchNativeList();
  }
  if (craftModalContext && $('craftModModal') && !$('craftModModal').classList.contains('hidden')) {
    $('craftModModalTitle').textContent = craftModalContext.kind === 'inject' ? t.modalTitleInject : t.modalTitleOverride;
    renderCraftModalSourcePills();
    $('cModSearchInfo').textContent = t.countFound(craftModalContext.total || 0);
  }
  if (lastCraftSimData && $('cSimResults') && !$('cSimResults').classList.contains('hidden')) {
    renderCraftSimResults(lastCraftSimData);
  }
  applyLangRecombCompare();
}

let craftingActiveSub = 'vaal';

function switchCraftingSub(sub, opts = {}) {
  const valid = document.querySelector(`#pageCrafting [data-csub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'vaal';
  craftingActiveSub = valid;
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'crafting', valid);
  document.querySelectorAll('#pageCrafting [data-csub]').forEach(b => b.classList.toggle('active', b.dataset.csub === valid));
  $('craftSubVaal').classList.toggle('hidden', valid !== 'vaal');
  $('craftSubSynth').classList.toggle('hidden', valid !== 'synthesis');
  $('craftSubPools').classList.toggle('hidden', valid !== 'pools');
  $('craftSubBench').classList.toggle('hidden', valid !== 'bench');
  $('craftSubSim').classList.toggle('hidden', valid !== 'simulator');
  if (valid !== 'simulator' && typeof window.setRecombinatorRouteActive === 'function') {
    window.setRecombinatorRouteActive(false);
  }
  if (opts.skipLoad || !craftingLoaded) {
    if (valid === 'simulator') mountRecombCompare();
    return;
  }
  if (valid === 'synthesis') loadSynthNativeList();
  if (valid === 'pools') { renderPoolsSourcePills(); loadPoolsBrowseList(); }
  if (valid === 'bench') loadBenchNativeList();
  if (valid === 'simulator') mountRecombCompare();
}

function wireCraftingEvents() {
  document.querySelectorAll('#pageCrafting [data-csub]').forEach(btn => {
    btn.onclick = () => switchCraftingSub(btn.dataset.csub);
  });

  $('btnSaveCraft').onclick = () => saveCrafting();
  $('btnResetCraft').onclick = resetCrafting;
  $('btnVaalOpenInjector').onclick = () => openCraftModModal('vaal', 'inject', 'charm');
  $('btnVaalOpenNative').onclick = () => openCraftModModal('vaal', 'override', 'vaal');
  $('btnVaalQuickCharms').onclick = quickAddAfflictionCharms;
  $('btnSynthOpenInjector').onclick = () => openCraftModModal('synthesis', 'inject', 'all');
  $('btnPoolsOpenEditor').onclick = () => openCraftModModal('pools', 'pool_rule', 'influence');

  const onCraftDomChange = e => {
    const t = e.target;
    if (!t || !craftingLoaded || !craftingDraft) return;
    const id = t.id || '';
    if (/^(?:cSim|cMod|cSynthSearch|cSynthTag|cPoolsSearch|cPoolsTag|cBenchSearch|v14)/.test(id) || t.closest?.('[data-v14-panel], #v1449Details')) return;
    syncCraftingDraftFromDom();
    if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
  };
  if ($('panelCrafting')) {
    $('panelCrafting').addEventListener('input', onCraftDomChange);
    $('panelCrafting').addEventListener('change', onCraftDomChange);
  }

  $('btnPoolsPresetInf2').onclick = () => {
    $('cPoolsEnabled').checked = true;
    $('cPoolsInfMult').value = 2;
    syncCraftingDisabledStates();
    syncCraftingDraftFromDom();
    studioNav.refresh('crafting');
    if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
    toast(CRAFT_T().toastPresetApplied);
  };
  $('btnPoolsPresetT12').onclick = () => {
    $('cPoolsEnabled').checked = true;
    $('cPoolsHighMult').value = 1.5;
    $('cPoolsHighLvl').value = 72;
    syncCraftingDisabledStates();
    syncCraftingDraftFromDom();
    studioNav.refresh('crafting');
    if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
    toast(CRAFT_T().toastPresetApplied);
  };

  ['cVaalEnabled', 'cSynthEnabled', 'cSynthAllowUniques', 'cSynthAllowReroll', 'cPoolsEnabled', 'cBenchEnabled', 'cHarvestEnabled'].forEach(id => {
    const el = $(id);
    if (el) el.onchange = () => {
      syncCraftingDisabledStates();
      if (id === 'cHarvestEnabled') studioNav.refresh('crafting');
    };
  });
  const harvestCostNum = $('cHarvestCostMult');
  const harvestCostRange = $('cHarvestCostMultRange');
  const formatHarvestMult = v => {
    const clamped = Math.min(10, Math.max(0.1, v));
    const rounded = Math.round(clamped * 100) / 100;
    return Number.isInteger(rounded) ? rounded.toFixed(1) : String(rounded);
  };
  const updateHarvestCostBadge = v => {
    const n = Number.isFinite(v) ? Math.min(10, Math.max(0.1, v)) : 1;
    if ($('cHarvestCostBadge')) $('cHarvestCostBadge').textContent = `×${formatHarvestMult(n)}`;
  };
  if (harvestCostRange && harvestCostNum) {
    harvestCostRange.oninput = () => {
      const raw = parseFloat(harvestCostRange.value);
      const snapped = Number.isFinite(raw) ? Math.round(Math.min(10, Math.max(0.1, raw)) * 20) / 20 : 1;
      harvestCostRange.value = String(snapped);
      harvestCostNum.value = String(snapped);
      updateHarvestCostBadge(snapped);
      studioNav.refresh('crafting');
    };
    harvestCostNum.oninput = () => {
      const v = parseFloat(harvestCostNum.value);
      if (Number.isFinite(v)) {
        const clamped = Math.min(10, Math.max(0.1, v));
        harvestCostRange.value = String(Math.round(clamped * 20) / 20);
        updateHarvestCostBadge(clamped);
      }
      studioNav.refresh('crafting');
    };
  }
  const gemGuarIds = ['cVGmGuarLvl', 'cVGmGuarQual', 'cVGmGuarVaal'];
  gemGuarIds.forEach(id => {
    const el = $(id);
    if (el) el.onchange = () => {
      syncCraftingDisabledStates();
      updateCraftNormBadges();
      studioNav.refresh('crafting');
    };
  });
  const setGemGuarantees = on => {
    gemGuarIds.forEach(id => { const el = $(id); if (el) el.checked = on; });
    syncCraftingDisabledStates();
    updateCraftNormBadges();
    syncCraftingDraftFromDom();
    studioNav.refresh('crafting');
    if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
  };
  if ($('btnVGmPreset2123')) $('btnVGmPreset2123').onclick = () => setGemGuarantees(true);
  if ($('btnVGmPresetWeights')) $('btnVGmPresetWeights').onclick = () => setGemGuarantees(false);
  const modRemChk = $('cModPoolRemove');
  if (modRemChk) modRemChk.onchange = syncCraftModalPoolRemoveState;

  $('cPoolsSearchInput').oninput = () => {
    poolsRequests.schedule(() => { craftPoolsPage = 1; loadPoolsBrowseList(); }, 220);
  };
  $('cPoolsTagFilter').onchange = () => { craftPoolsPage = 1; loadPoolsBrowseList(); };
  $('cPoolsPrevPage').onclick = () => { if (craftPoolsPage > 1) { craftPoolsPage--; loadPoolsBrowseList(); } };
  $('cPoolsNextPage').onclick = () => { if (craftPoolsPage * 25 < craftPoolsTotal) { craftPoolsPage++; loadPoolsBrowseList(); } };

  $('cBenchSearchInput').oninput = () => {
    benchRequests.schedule(() => { craftBenchPage = 1; loadBenchNativeList(); }, 220);
  };
  $('cBenchPrevPage').onclick = () => { if (craftBenchPage > 1) { craftBenchPage--; loadBenchNativeList(); } };
  $('cBenchNextPage').onclick = () => { if (craftBenchPage * 25 < craftBenchTotal) { craftBenchPage++; loadBenchNativeList(); } };

  $('cSimMode').onchange = () => {
    const isCraftRoll = $('cSimMode').value === 'craft_roll';
    $('cSimInfluenceWrap').classList.toggle('hidden', !isCraftRoll);
    syncCraftSimGridMode();
  };

  const normInputs = [
    'cVEqNone', 'cVEqWhite', 'cVEqImp', 'cVEqBrick',
    'cVJwNone', 'cVJwImp', 'cVJwBrick', 'cVJwUniq',
    'cVGmNone', 'cVGmLvl', 'cVGmQual', 'cVGmVaal',
    'cVDcTwo', 'cVDcWhite', 'cVDcRare', 'cVDcDestroy',
    'cSCnt1', 'cSCnt2', 'cSCnt3'
  ];
  normInputs.forEach(id => {
    const el = $(id);
    if (el) el.oninput = updateCraftNormBadges;
  });

  $('cSynthSearchInput').oninput = () => {
    synthRequests.schedule(() => { craftSynthPage = 1; loadSynthNativeList(); }, 220);
  };
  $('cSynthTagFilter').onchange = () => { craftSynthPage = 1; loadSynthNativeList(); };
  $('cSynthPrevPage').onclick = () => { if (craftSynthPage > 1) { craftSynthPage--; loadSynthNativeList(); } };
  $('cSynthNextPage').onclick = () => { if (craftSynthPage * 25 < craftSynthTotal) { craftSynthPage++; loadSynthNativeList(); } };

  document.querySelectorAll('[data-csimcnt]').forEach(btn => {
    btn.onclick = () => { $('cSimCount').value = btn.dataset.csimcnt; };
  });
  $('btnRunCraftSim').onclick = runCraftingSimulator;

  $('btnCloseCraftModModal').onclick = closeCraftModModal;
  $('craftModModal').onclick = e => { if (e.target === $('craftModModal')) closeCraftModModal(); };
  $('cModSearchInput').oninput = () => {
    modRequests.schedule(() => { if (craftModalContext) { craftModalContext.page = 1; searchCraftModalMods(); } }, 220);
  };
  $('cModTagFilter').onchange = () => { if (craftModalContext) { craftModalContext.page = 1; searchCraftModalMods(); } };
  $('cModPrevPage').onclick = () => { if (craftModalContext && craftModalContext.page > 1) { craftModalContext.page--; searchCraftModalMods(); } };
  $('cModNextPage').onclick = () => { if (craftModalContext && craftModalContext.page * 30 < (craftModalContext.total || 0)) { craftModalContext.page++; searchCraftModalMods(); } };
  $('btnCraftModConfirm').onclick = confirmCraftModModal;
}

// Classic Harvest uses the existing crafting draft, including its save, discard and mirror paths.
const bsHarvestRecipes = (() => {
  const families = [
    ['enableRemoveNon', 'harvestNon', [['removeNon', 'removenon <tag>']]],
    ['enableRandomise', 'harvestRandom', [['randomise', 'randomise <tag>']]],
    ['enableLucky', 'harvestLucky', [['luckyPrefixes', 'lucky prefixes', 1], ['luckySuffixes', 'lucky suffixes', 2], ['luckyAll', 'lucky all', 3]]],
    ['enableAugmentLucky', 'harvestAugLucky', [['augmentLucky', 'augment [tag] lucky']]],
    ['enableReforge', 'harvestReforge', [['reforge', 'reforge <tag>'], ['reforgeMore', 'reforge <tag> more'], ['reforgeBest', 'reforge best', 3]]],
    ['enableFracture', 'harvestFracture', [['fracture', 'fracture [prefix|suffix]', 3]]],
    ['enableUpgradeMagic', 'harvestUpgrade', [['upgradeMagic', 'upgrade magic 2|3|4', 1], ['upgradeMagicHigh', 'upgrade magic 2|3|4 high', 1]]]
  ];

  function node(tag, cls, ...children) {
    const el = document.createElement(tag);
    el.className = cls;
    el.append(...children);
    return el;
  }

  function updateTotals() {
    const root = $('cHarvestRecipes');
    if (!root) return;
    const mult = $('cHarvestCostMult').valueAsNumber;
    const fmt = new Intl.NumberFormat(lang === 'ru' ? 'ru-RU' : 'en-US');
    for (const input of root.querySelectorAll('[data-lf-price]')) {
      const valid = input.valueAsNumber > 0 && input.valueAsNumber <= Number(input.max)
        && Number.isInteger(input.valueAsNumber) && mult >= 0.1 && mult <= 10;
      const scaled = Math.round(input.valueAsNumber * (Math.round(mult * 100) / 100));
      input.nextElementSibling.textContent = valid ? '→ ' + fmt.format(Math.max(1, scaled)) : '—';
    }
  }

  function read(ch, report) {
    const root = $('cHarvestRecipes');
    if (!root?.querySelector?.('[data-lf-price]')) return true;
    ch.prices = { ...ch.prices };
    ch.literalElemental = root.querySelector('[data-lf-mode]').value === 'literal';
    for (const input of root.querySelectorAll('[data-lf-family]')) ch[input.dataset.lfFamily] = input.checked;
    for (const input of root.querySelectorAll('[data-lf-price]')) {
      if (!Number.isInteger(input.valueAsNumber) || input.valueAsNumber < 1 || input.valueAsNumber > Number(input.max)) {
        if (report) {
          toast(CRAFT_T().harvestPriceError);
          input.focus();
          return false;
        }
      }
      ch.prices[input.dataset.lfPrice] = input.valueAsNumber;
    }
    return true;
  }

  function render(ch) {
    const root = $('cHarvestRecipes');
    const meta = craftingState?.classicHarvestMeta;
    if (!ch || !root || !meta?.defaultPrices) return;
    const t = CRAFT_T();
    const force = [t.harvestTagged, t.harvestWild, t.harvestVivid, t.harvestPrimal];
    const mode = node('select', '');
    mode.dataset.lfMode = 'elemental';
    for (const [value, text] of [['expanded', t.harvestExpanded], ['literal', t.harvestLiteral]]) {
      const opt = node('option', '', text);
      opt.value = value;
      mode.append(opt);
    }
    mode.value = ch.literalElemental ? 'literal' : 'expanded';
    const reset = node('button', 'btn-sm', t.harvestPriceReset);
    reset.type = 'button';
    reset.dataset.lfReset = 'prices';
    reset.onclick = () => {
      for (const input of root.querySelectorAll('[data-lf-price]')) input.value = meta.defaultPrices[input.dataset.lfPrice];
      root.dispatchEvent(new Event('input', { bubbles: true }));
      studioNav.refresh('crafting');
    };
    const header = node('div', 'ir-line', node('strong', '', t.harvest311),
      node('label', 'ir-field', t.harvestDye, mode), reset);
    const tags = node('div', 'lf-tags');
    for (const id of [1, 2, 3]) {
      const names = meta.tags.filter(tag => meta.tagLifeforce[tag] === id);
      tags.append(node('div', 'lf-tag',
        window.bsSprites.frame(meta.lifeforceIcons[id - 1], { kind: 'currency', size: 28 }),
        node('div', '', node('strong', '', force[id]), node('div', 'ir-hint', names.join(' · ')))));
    }
    const grid = node('div', 'lf-recipes');
    for (const [property, hint, rows] of families) {
      const toggle = node('input', 'bs-toggle');
      toggle.type = 'checkbox';
      toggle.checked = !!ch[property];
      toggle.dataset.lfFamily = property;
      const fields = node('div', 'lf-costs');
      for (const [key, command, type = 0] of rows) {
        const input = node('input', '');
        input.type = 'number';
        input.required = true;
        input.min = '1';
        input.max = String(meta.maxPrice);
        input.step = '1';
        input.dataset.lfPrice = key;
        input.value = ch.prices?.[key] ?? meta.defaultPrices[key];
        input.setAttribute('aria-label', command + ' · ' + force[type]);
        fields.append(node('label', 'lf-cost', node('code', 'ir-command', command), node('small', '', force[type]),
          input, node('output', '')));
      }
      grid.append(node('div', 'lf-recipe', node('label', 'lf-toggle', toggle, node('span', '', t[hint])), fields));
    }
    root.replaceChildren(header, node('p', 'ir-hint', t.harvestHow), tags, node('p', 'ir-hint', t.harvestPriceHint),
      grid, node('p', 'ir-hint', t.harvestLocked));
    if (meta.conflict) root.prepend(node('p', 'ir-error', t.harvestConflict));
    updateTotals();
    setCraftContainerEnabled('cHarvestRecipes', !!ch.enabled);
  }
  return { render, read, updateTotals, count: ch => families.filter(([prop]) => ch[prop]).length };
})();

function syncCraftingDraftFromDom() {
  if (!craftingDraft || !$('panelCrafting')) return;
  const setNum = (obj, prop, id) => {
    const el = $(id);
    if (!el) return;
    const v = Number.isFinite(el.valueAsNumber) ? el.valueAsNumber : Number(el.value);
    if (Number.isFinite(v)) obj[prop] = v;
  };
  const setChk = (obj, prop, id) => {
    const el = $(id);
    if (el) obj[prop] = !!el.checked;
  };
  const v = craftingDraft.vaal;
  if (v) {
    setChk(v, 'enabled', 'cVaalEnabled');
    setChk(v, 'applyToCorruptedDrops', 'cVaalDrops');
    if (v.equipment) {
      setNum(v.equipment, 'noChange', 'cVEqNone');
      setNum(v.equipment, 'whiteSockets', 'cVEqWhite');
      setNum(v.equipment, 'implicit', 'cVEqImp');
      setNum(v.equipment, 'brickRare', 'cVEqBrick');
    }
    if (v.jewels) {
      setNum(v.jewels, 'noChange', 'cVJwNone');
      setNum(v.jewels, 'implicit', 'cVJwImp');
      setNum(v.jewels, 'brickRare', 'cVJwBrick');
      setNum(v.jewels, 'vaalUnique', 'cVJwUniq');
    }
    if (v.gems) {
      setNum(v.gems, 'noChange', 'cVGmNone');
      setNum(v.gems, 'levelChange', 'cVGmLvl');
      setNum(v.gems, 'qualityChange', 'cVGmQual');
      setNum(v.gems, 'vaalGem', 'cVGmVaal');
      setNum(v.gems, 'levelUpChancePct', 'cVGmLvlUp');
      setNum(v.gems, 'qualityUpChancePct', 'cVGmQualUp');
      setChk(v.gems, 'guaranteeLevelPlusOne', 'cVGmGuarLvl');
      setChk(v.gems, 'guaranteeQuality23', 'cVGmGuarQual');
      setChk(v.gems, 'guaranteeVaalGem', 'cVGmGuarVaal');
    }
    if (v.doubleCorrupt) {
      setNum(v.doubleCorrupt, 'twoImplicits', 'cVDcTwo');
      setNum(v.doubleCorrupt, 'allWhiteSockets', 'cVDcWhite');
      setNum(v.doubleCorrupt, 'influencedRare', 'cVDcRare');
      setNum(v.doubleCorrupt, 'destroy', 'cVDcDestroy');
    }
  }
  const s = craftingDraft.synthesis;
  if (s) {
    setChk(s, 'enabled', 'cSynthEnabled');
    setNum(s, 'minAreaLevel', 'cSynthMinAreaLvl');
    setChk(s, 'allowOnUniques', 'cSynthAllowUniques');
    setNum(s, 'uniqueChancePct', 'cSynthUniqueChancePct');
    setChk(s, 'keepRegularAffixes', 'cSynthKeepAffixes');
    setChk(s, 'allowSynthRerollCommand', 'cSynthAllowReroll');
    if ($('cSynthRerollCur')) s.rerollCurrencyId = $('cSynthRerollCur').value;
    setNum(s, 'rerollCurrencyCost', 'cSynthRerollCost');
    if (s.sources) {
      setNum(s.sources, 'normalMobPct', 'cSSrcNormal');
      setNum(s.sources, 'magicMobPct', 'cSSrcMagic');
      setNum(s.sources, 'rareMobPct', 'cSSrcRare');
      setNum(s.sources, 'uniqueMobPct', 'cSSrcUnique');
      setNum(s.sources, 'mapBossPct', 'cSSrcMapBoss');
      setNum(s.sources, 'synthesisBossPct', 'cSSrcSynthBoss');
      setNum(s.sources, 'chestPct', 'cSSrcChest');
      setNum(s.sources, 'strongboxPct', 'cSSrcStrongbox');
    }
    setNum(s, 'weight1Implicit', 'cSCnt1');
    setNum(s, 'weight2Implicits', 'cSCnt2');
    setNum(s, 'weight3Implicits', 'cSCnt3');
  }
  const p = craftingDraft.pools;
  if (p) {
    setChk(p, 'enabled', 'cPoolsEnabled');
    setNum(p, 'influenceWeightMultiplier', 'cPoolsInfMult');
    setNum(p, 'delveWeightMultiplier', 'cPoolsDelveMult');
    setNum(p, 'highTierWeightMultiplier', 'cPoolsHighMult');
    setNum(p, 'highTierMinLevel', 'cPoolsHighLvl');
  }
  const b = craftingDraft.bench;
  if (b) {
    setChk(b, 'enabled', 'cBenchEnabled');
    setChk(b, 'unlockAllRecipes', 'cBenchUnlockAll');
    setNum(b, 'rollMultiplier', 'cBenchRollMult');
  }
  const ch = craftingDraft.classicHarvest;
  if (ch) {
    setChk(ch, 'enabled', 'cHarvestEnabled');
    setChk(ch, 'enableAugment', 'cHarvestAugment');
    setChk(ch, 'enableRemove', 'cHarvestRemove');
    setChk(ch, 'enableRemoveAdd', 'cHarvestRemoveAdd');
    setChk(ch, 'enableKeepPrefixesSuffixes', 'cHarvestKeepPreSuf');
    setChk(ch, 'allowInfluencedItems', 'cHarvestAllowInfluenced');
    setNum(ch, 'costMultiplier', 'cHarvestCostMult');
    setChk(ch, 'respectMetamods', 'cHarvestRespectMetamods');
    bsHarvestRecipes.read(ch, false);
    bsHarvestRecipes.updateTotals();
  }
}

function craftingDirtyCount() {
  if (!craftingLoaded || !craftingSaved || !craftingDraft) return 0;
  const curr = ($('panelCrafting') && readCraftingFormIntoDraft(false)) || craftingDraft;
  return typeof bsSync !== 'undefined'
    ? bsSync.countDiffs(craftingSaved, curr)
    : (JSON.stringify(craftingSaved) === JSON.stringify(curr) ? 0 : 1);
}

function countCraftingActive(filterKey) {
  if (!craftingDraft) return 0;
  if (filterKey === 'harvest') {
    const ch = craftingDraft.classicHarvest;
    if (!ch || !ch.enabled) return 0;
    let n = 1;
    if (ch.enableAugment === false) n++;
    if (ch.enableRemove === false) n++;
    if (ch.enableRemoveAdd === false) n++;
    if (ch.enableKeepPrefixesSuffixes === false) n++;
    if (ch.allowInfluencedItems) n++;
    if (ch.literalElemental) n++;
    n += bsHarvestRecipes.count(ch);
    if (ch.respectMetamods === false) n++;
    if (Math.abs((ch.costMultiplier ?? 1) - 1) > 1e-6) n++;
    return n;
  }
  if (filterKey === 'synthesis') {
    const s = craftingDraft.synthesis;
    if (!s || !s.enabled) return 0;
    let n = 1 + (s.injectedMods?.length || 0) + (s.poolOverrides?.length || 0);
    if ((s.minAreaLevel ?? 68) !== 68) n++;
    if (s.allowOnUniques) n++;
    if (s.keepRegularAffixes === false) n++;
    if (s.allowSynthRerollCommand === false) n++;
    return n;
  }
  if (filterKey === 'delve') {
    const p = craftingDraft.pools;
    return (p?.enabled && Math.abs((p.delveWeightMultiplier ?? 1) - 1) > 1e-6) ? 1 : 0;
  }
  let n = 0;
  if (craftingDraft.vaal?.enabled) n++;
  if (craftingDraft.synthesis?.enabled) n++;
  if (craftingDraft.pools?.enabled) n++;
  if (craftingDraft.bench?.enabled) n++;
  if (craftingDraft.classicHarvest?.enabled) n++;
  return n;
}

function commitCraftingBaseline() {
  const snap = ($('panelCrafting') && readCraftingFormIntoDraft(false)) || craftingDraft;
  craftingSaved = JSON.parse(JSON.stringify(snap));
  craftingDraft = JSON.parse(JSON.stringify(snap));
  if (typeof studioNav !== 'undefined') {
    studioNav.baseline('crafting', () => ($('panelCrafting') ? readCraftingFormIntoDraft(false) : craftingDraft) || craftingDraft);
  }
}

async function loadCrafting() {
  const acceptLoad = studioSaves.read('btnSaveCraft');
  const res = await apiRequest('/api/crafting/state');
  if (!acceptLoad()) return false;
  if (!res.ok) return false;
  craftingState = res.data;
  craftingLoaded = true;
  craftingDraft = JSON.parse(JSON.stringify(craftingState.config));
  indexCraftMetaFromState(craftingState);
  populateCraftingCategorySelects();
  if ($('panelCrafting')) {
    fillCraftingFormFromDraft();
    renderCraftingPools();
    updateCraftNormBadges();
  }
  commitCraftingBaseline();
  if (craftingActiveSub === 'synthesis') loadSynthNativeList();
  else if (craftingActiveSub === 'pools') { renderPoolsSourcePills(); loadPoolsBrowseList(); }
  else if (craftingActiveSub === 'bench') loadBenchNativeList();
  if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'loaded', 'crafting');
  return true;
}

function indexCraftMetaFromState(st) {
  const addList = list => {
    (list || []).forEach(x => {
      if (!x || !x.modId) return;
      craftModMeta[x.modId] = {
        description: x.description || x.modId,
        defaultDescription: x.defaultDescription || x.description || x.modId,
        level: x.level || 1,
        domain: x.domain || 0,
        generationType: x.generationType || 0,
        sourceKind: x.sourceKind || 'other',
        verifyInCombat: !!x.verifyInCombat,
        stats: x.stats || []
      };
    });
  };
  addList(st.vaalOverridesEnriched);
  addList(st.vaalInjectedEnriched);
  addList(st.synthOverridesEnriched);
  addList(st.synthInjectedEnriched);
  addList(st.poolsRulesEnriched);
  addList(st.benchOverridesEnriched);
}

function populateCraftingCategorySelects() {
  const cats = (craftingState && craftingState.targetCategories) || [];
  const t = CRAFT_T();

  const fillTagSelect = (id, includeAll) => {
    const sel = $(id);
    if (!sel) return;
    const prev = sel.value;
    let html = includeAll ? `<option value="">${esc(t.allTags)}</option>` : '';
    cats.forEach(c => {
      const lbl = lang === 'en' ? c.labelEn : c.labelRu;
      html += `<option value="${esc(c.sampleTag || c.id)}">${esc(lbl)}</option>`;
    });
    sel.innerHTML = html;
    if (prev) sel.value = prev;
  };
  fillTagSelect('cSynthTagFilter', true);
  fillTagSelect('cPoolsTagFilter', true);
  fillTagSelect('cModTagFilter', true);

  const simSel = $('cSimCategory');
  if (simSel) {
    const prev = simSel.value || 'crimson_jewel';
    const simOpts = [
      { id: 'crimson_jewel', ru: 'Багровый самоцвет', en: 'Crimson Jewel' },
      { id: 'viridian_jewel', ru: 'Изумрудный самоцвет', en: 'Viridian Jewel' },
      { id: 'cobalt_jewel', ru: 'Кобальтовый самоцвет', en: 'Cobalt Jewel' },
      { id: 'abyss_jewel', ru: 'Самоцвет Бездны', en: 'Abyss Jewel' },
      { id: 'ring', ru: 'Кольцо', en: 'Ring' },
      { id: 'amulet', ru: 'Амулет', en: 'Amulet' },
      { id: 'belt', ru: 'Пояс', en: 'Belt' },
      { id: 'body_armour', ru: 'Нагрудник', en: 'Body Armour' },
      { id: 'helmet', ru: 'Шлем', en: 'Helmet' },
      { id: 'gloves', ru: 'Перчатки', en: 'Gloves' },
      { id: 'boots', ru: 'Ботинки', en: 'Boots' },
      { id: 'shield', ru: 'Щит', en: 'Shield' },
      { id: 'quiver', ru: 'Колчан', en: 'Quiver' },
      { id: 'wand', ru: 'Жезл', en: 'Wand' },
      { id: 'bow', ru: 'Лук', en: 'Bow' },
      { id: 'staff', ru: 'Посох', en: 'Staff' },
      { id: 'claw', ru: 'Коготь', en: 'Claw' },
      { id: 'dagger', ru: 'Кинжал', en: 'Dagger' },
      { id: 'sceptre', ru: 'Скипетр', en: 'Sceptre' },
      { id: 'one_hand_weapon', ru: 'Одноручное оружие', en: 'One-Hand Weapon' },
      { id: 'two_hand_weapon', ru: 'Двуручное оружие', en: 'Two-Hand Weapon' }
    ];
    simSel.innerHTML = simOpts.map(o => `<option value="${o.id}">${esc(lang === 'en' ? o.en : o.ru)}</option>`).join('');
    simSel.value = prev;
  }
}

function fillCraftingFormFromDraft() {
  if (!craftingDraft) return;
  const v = craftingDraft.vaal;
  $('cVaalEnabled').checked = !!v.enabled;
  $('cVaalDrops').checked = !!v.applyToCorruptedDrops;
  $('cVEqNone').value = v.equipment.noChange;
  $('cVEqWhite').value = v.equipment.whiteSockets;
  $('cVEqImp').value = v.equipment.implicit;
  $('cVEqBrick').value = v.equipment.brickRare;

  $('cVJwNone').value = v.jewels.noChange;
  $('cVJwImp').value = v.jewels.implicit;
  $('cVJwBrick').value = v.jewels.brickRare;
  $('cVJwUniq').value = v.jewels.vaalUnique;

  $('cVGmNone').value = v.gems.noChange;
  $('cVGmLvl').value = v.gems.levelChange;
  $('cVGmQual').value = v.gems.qualityChange;
  $('cVGmVaal').value = v.gems.vaalGem;
  $('cVGmLvlUp').value = v.gems.levelUpChancePct;
  $('cVGmQualUp').value = v.gems.qualityUpChancePct;
  $('cVGmGuarLvl').checked = !!v.gems.guaranteeLevelPlusOne;
  $('cVGmGuarQual').checked = !!v.gems.guaranteeQuality23;
  $('cVGmGuarVaal').checked = !!v.gems.guaranteeVaalGem;

  $('cVDcTwo').value = v.doubleCorrupt.twoImplicits;
  $('cVDcWhite').value = v.doubleCorrupt.allWhiteSockets;
  $('cVDcRare').value = v.doubleCorrupt.influencedRare;
  $('cVDcDestroy').value = v.doubleCorrupt.destroy;

  const s = craftingDraft.synthesis;
  $('cSynthEnabled').checked = !!s.enabled;
  $('cSynthMinAreaLvl').value = s.minAreaLevel;
  $('cSynthAllowUniques').checked = !!s.allowOnUniques;
  $('cSynthUniqueChancePct').value = s.uniqueChancePct;
  $('cSynthKeepAffixes').checked = !!s.keepRegularAffixes;
  $('cSynthAllowReroll').checked = !!s.allowSynthRerollCommand;
  $('cSynthRerollCur').value = s.rerollCurrencyId || 'Metadata/Items/Currency/CurrencyRerollRare';
  $('cSynthRerollCost').value = s.rerollCurrencyCost;

  $('cSSrcNormal').value = s.sources.normalMobPct;
  $('cSSrcMagic').value = s.sources.magicMobPct;
  $('cSSrcRare').value = s.sources.rareMobPct;
  $('cSSrcUnique').value = s.sources.uniqueMobPct;
  $('cSSrcMapBoss').value = s.sources.mapBossPct;
  $('cSSrcSynthBoss').value = s.sources.synthesisBossPct;
  $('cSSrcChest').value = s.sources.chestPct;
  $('cSSrcStrongbox').value = s.sources.strongboxPct;

  $('cSCnt1').value = s.weight1Implicit;
  $('cSCnt2').value = s.weight2Implicits;
  $('cSCnt3').value = s.weight3Implicits;

  const p = craftingDraft.pools || { enabled: false, influenceWeightMultiplier: 1, delveWeightMultiplier: 1, highTierWeightMultiplier: 1, highTierMinLevel: 72, rules: [] };
  craftingDraft.pools = p;
  $('cPoolsEnabled').checked = !!p.enabled;
  $('cPoolsInfMult').value = p.influenceWeightMultiplier ?? 1;
  $('cPoolsDelveMult').value = p.delveWeightMultiplier ?? 1;
  $('cPoolsHighMult').value = p.highTierWeightMultiplier ?? 1;
  $('cPoolsHighLvl').value = p.highTierMinLevel ?? 72;

  const b = craftingDraft.bench || { enabled: false, unlockAllRecipes: false, rollMultiplier: 1, modOverrides: [] };
  craftingDraft.bench = b;
  $('cBenchEnabled').checked = !!b.enabled;
  $('cBenchUnlockAll').checked = !!b.unlockAllRecipes;
  $('cBenchRollMult').value = b.rollMultiplier ?? 1;

  const ch = craftingDraft.classicHarvest || {
    enabled: false,
    enableAugment: true,
    enableRemove: true,
    enableRemoveAdd: true,
    enableKeepPrefixesSuffixes: true,
    allowInfluencedItems: false,
    costMultiplier: 1,
    respectMetamods: true
  };
  craftingDraft.classicHarvest = ch;
  const chMult = Number.isFinite(Number(ch.costMultiplier)) ? Math.min(10, Math.max(0.1, Number(ch.costMultiplier))) : 1;
  $('cHarvestEnabled').checked = !!ch.enabled;
  bsHarvestRecipes.render(ch);
  $('cHarvestAugment').checked = ch.enableAugment !== false;
  $('cHarvestRemove').checked = ch.enableRemove !== false;
  $('cHarvestRemoveAdd').checked = ch.enableRemoveAdd !== false;
  $('cHarvestKeepPreSuf').checked = ch.enableKeepPrefixesSuffixes !== false;
  $('cHarvestAllowInfluenced').checked = !!ch.allowInfluencedItems;
  $('cHarvestRespectMetamods').checked = ch.respectMetamods !== false;
  const chSnapped = Math.round(chMult * 20) / 20;
  $('cHarvestCostMult').value = String(Math.round(chMult * 100) / 100);
  $('cHarvestCostMultRange').value = String(chSnapped);
  if ($('cHarvestCostBadge')) {
    const r = Math.round(chMult * 100) / 100;
    $('cHarvestCostBadge').textContent = `×${Number.isInteger(r) ? r.toFixed(1) : String(r)}`;
  }

  syncCraftingDisabledStates();
  syncCraftSimGridMode();
}

function setCraftContainerEnabled(containerId, enabled) {
  const el = $(containerId);
  if (!el) return;
  el.classList.toggle('craft-is-off', !enabled);
  el.querySelectorAll('input, select, button').forEach(ctrl => {
    ctrl.disabled = !enabled;
  });
}

function syncCraftingDisabledStates() {
  const vaalOn = !!$('cVaalEnabled')?.checked;
  if ($('cVaalDrops')) $('cVaalDrops').disabled = !vaalOn;
  if ($('cVaalDropsWrap')) $('cVaalDropsWrap').classList.toggle('craft-is-off', !vaalOn);
  setCraftContainerEnabled('cVaalWeightsGrid', vaalOn);
  const anyGemGuar = !!($('cVGmGuarLvl')?.checked || $('cVGmGuarQual')?.checked || $('cVGmGuarVaal')?.checked);
  setCraftContainerEnabled('cVGmWeightsFields', vaalOn && !anyGemGuar);
  if ($('btnVGmPresetWeights')) $('btnVGmPresetWeights').disabled = !vaalOn || !anyGemGuar;
  if ($('hlpCVGmGuar')) $('hlpCVGmGuar').textContent = anyGemGuar ? CRAFT_T().gmGuarHintOn : CRAFT_T().gmGuarHintOff;

  const synthOn = !!$('cSynthEnabled')?.checked;
  setCraftContainerEnabled('cSynthSettingsBody', synthOn);
  setCraftContainerEnabled('cSynthRatesGrid', synthOn);
  if (synthOn) {
    const uniqOn = !!$('cSynthAllowUniques')?.checked;
    if ($('cSynthUniqueChancePct')) $('cSynthUniqueChancePct').disabled = !uniqOn;
    const rerollOn = !!$('cSynthAllowReroll')?.checked;
    if ($('cSynthRerollCur')) $('cSynthRerollCur').disabled = !rerollOn;
    if ($('cSynthRerollCost')) $('cSynthRerollCost').disabled = !rerollOn;
    if ($('cSynthRerollCurField')) $('cSynthRerollCurField').classList.toggle('craft-is-off', !rerollOn);
    if ($('cSynthRerollCostField')) $('cSynthRerollCostField').classList.toggle('craft-is-off', !rerollOn);
  } else {
    if ($('cSynthRerollCurField')) $('cSynthRerollCurField').classList.remove('craft-is-off');
    if ($('cSynthRerollCostField')) $('cSynthRerollCostField').classList.remove('craft-is-off');
  }

  const poolsOn = !!$('cPoolsEnabled')?.checked;
  setCraftContainerEnabled('cPoolsControlsGrid', poolsOn);

  const benchOn = !!$('cBenchEnabled')?.checked;
  setCraftContainerEnabled('cBenchControlsGrid', benchOn);

  const harvestOn = !!$('cHarvestEnabled')?.checked;
  setCraftContainerEnabled('cHarvestControlsWrap', harvestOn);
  setCraftContainerEnabled('cHarvestRecipes', harvestOn);
  bsHarvestRecipes.updateTotals();
}

function syncCraftSimGridMode() {
  const grid = $('cSimFormGrid');
  if (!grid) return;
  const isCraftRoll = $('cSimMode')?.value === 'craft_roll';
  grid.classList.toggle('is-craft-roll', isCraftRoll);
  $('cSimInfluenceWrap')?.classList.toggle('hidden', !isCraftRoll);
}

function syncCraftModalPoolRemoveState() {
  const isPoolRule = craftModalContext?.kind === 'pool_rule';
  const rem = isPoolRule && !!$('cModPoolRemove')?.checked;
  const multEl = $('cModPoolMult');
  const tagsEl = $('cModPoolExtraTags');
  const ilvlEl = $('cModPickIlvl');
  if (multEl) {
    multEl.disabled = rem;
    multEl.closest('.field')?.classList.toggle('craft-pool-dimmed', rem);
  }
  if (tagsEl) {
    tagsEl.disabled = rem;
    tagsEl.closest('.field')?.classList.toggle('craft-pool-dimmed', rem);
  }
  if (ilvlEl) {
    ilvlEl.disabled = rem;
    $('cModPickIlvlWrap')?.classList.toggle('craft-pool-dimmed', rem);
  }
  const statsBox = $('cModPickStats');
  if (statsBox) {
    statsBox.closest('.field')?.classList.toggle('craft-pool-dimmed', rem);
    statsBox.querySelectorAll('input').forEach(inp => { inp.disabled = rem; });
  }
}

function readCraftingFormIntoDraft(report = true) {
  if (!craftingDraft) return null;
  const fields = $('panelCrafting').querySelectorAll('input[type="number"]:not([id^="cSim"]):not([id^="cMod"]):not(#v1449Details input)');
  if (!validNumbers(fields, report, el => el.hasAttribute('data-ov-w'))) return null;
  const num = id => $(id).valueAsNumber;

  const draft = report ? craftingDraft : {
    ...craftingDraft, vaal: { ...craftingDraft.vaal }, synthesis: { ...craftingDraft.synthesis },
    pools: { ...craftingDraft.pools }, bench: { ...craftingDraft.bench },
    classicHarvest: { ...(craftingDraft.classicHarvest || {}) }
  };
  draft.vaal.enabled = $('cVaalEnabled').checked;
  draft.vaal.applyToCorruptedDrops = $('cVaalDrops').checked;
  draft.vaal.equipment = {
    noChange: num('cVEqNone'),
    whiteSockets: num('cVEqWhite'),
    implicit: num('cVEqImp'),
    brickRare: num('cVEqBrick')
  };
  draft.vaal.jewels = {
    noChange: num('cVJwNone'),
    implicit: num('cVJwImp'),
    brickRare: num('cVJwBrick'),
    vaalUnique: num('cVJwUniq')
  };
  draft.vaal.gems = {
    noChange: num('cVGmNone'),
    levelChange: num('cVGmLvl'),
    qualityChange: num('cVGmQual'),
    vaalGem: num('cVGmVaal'),
    levelUpChancePct: num('cVGmLvlUp'),
    qualityUpChancePct: num('cVGmQualUp'),
    guaranteeLevelPlusOne: $('cVGmGuarLvl').checked,
    guaranteeQuality23: $('cVGmGuarQual').checked,
    guaranteeVaalGem: $('cVGmGuarVaal').checked
  };
  draft.vaal.doubleCorrupt = {
    twoImplicits: num('cVDcTwo'),
    allWhiteSockets: num('cVDcWhite'),
    influencedRare: num('cVDcRare'),
    destroy: num('cVDcDestroy')
  };

  draft.synthesis.enabled = $('cSynthEnabled').checked;
  draft.synthesis.minAreaLevel = num('cSynthMinAreaLvl');
  draft.synthesis.allowOnUniques = $('cSynthAllowUniques').checked;
  draft.synthesis.uniqueChancePct = num('cSynthUniqueChancePct');
  draft.synthesis.keepRegularAffixes = $('cSynthKeepAffixes').checked;
  draft.synthesis.allowSynthRerollCommand = $('cSynthAllowReroll').checked;
  draft.synthesis.rerollCurrencyId = $('cSynthRerollCur').value;
  draft.synthesis.rerollCurrencyCost = num('cSynthRerollCost');
  draft.synthesis.sources = {
    normalMobPct: num('cSSrcNormal'),
    magicMobPct: num('cSSrcMagic'),
    rareMobPct: num('cSSrcRare'),
    uniqueMobPct: num('cSSrcUnique'),
    mapBossPct: num('cSSrcMapBoss'),
    synthesisBossPct: num('cSSrcSynthBoss'),
    chestPct: num('cSSrcChest'),
    strongboxPct: num('cSSrcStrongbox')
  };
  draft.synthesis.weight1Implicit = num('cSCnt1');
  draft.synthesis.weight2Implicits = num('cSCnt2');
  draft.synthesis.weight3Implicits = num('cSCnt3');

  draft.pools = draft.pools || { rules: [] };
  draft.pools.enabled = $('cPoolsEnabled').checked;
  draft.pools.influenceWeightMultiplier = num('cPoolsInfMult');
  draft.pools.delveWeightMultiplier = num('cPoolsDelveMult');
  draft.pools.highTierWeightMultiplier = num('cPoolsHighMult');
  draft.pools.highTierMinLevel = num('cPoolsHighLvl');

  draft.bench = draft.bench || { modOverrides: [] };
  draft.bench.enabled = $('cBenchEnabled').checked;
  draft.bench.unlockAllRecipes = $('cBenchUnlockAll').checked;
  draft.bench.rollMultiplier = num('cBenchRollMult');

  draft.classicHarvest = {
    ...(draft.classicHarvest || {}),
    enabled: $('cHarvestEnabled').checked,
    enableAugment: $('cHarvestAugment').checked,
    enableRemove: $('cHarvestRemove').checked,
    enableRemoveAdd: $('cHarvestRemoveAdd').checked,
    enableKeepPrefixesSuffixes: $('cHarvestKeepPreSuf').checked,
    allowInfluencedItems: $('cHarvestAllowInfluenced').checked,
    costMultiplier: num('cHarvestCostMult'),
    respectMetamods: $('cHarvestRespectMetamods').checked
  };
  if (!bsHarvestRecipes.read(draft.classicHarvest, report)) return null;
  const v = draft.vaal, s = draft.synthesis;
  const g = v.gems;
  const anyGemGuar = !!(g.guaranteeLevelPlusOne || g.guaranteeQuality23 || g.guaranteeVaalGem);
  const weightGroups = [
    [v.equipment.noChange, v.equipment.whiteSockets, v.equipment.implicit, v.equipment.brickRare],
    [v.jewels.noChange, v.jewels.implicit, v.jewels.brickRare, v.jewels.vaalUnique],
    [v.doubleCorrupt.twoImplicits, v.doubleCorrupt.allWhiteSockets, v.doubleCorrupt.influencedRare, v.doubleCorrupt.destroy]
  ];
  if (!anyGemGuar) weightGroups.push([g.noChange, g.levelChange, g.qualityChange, g.vaalGem]);
  const empty = (v.enabled && weightGroups.some(set => set.every(x => x === 0)))
    || (s.enabled && s.weight1Implicit + s.weight2Implicits + s.weight3Implicits === 0);
  if (empty) { if (report) toast(CRAFT_T().zeroGroup); return null; }
  return draft;
}

function updateCraftNormBadges() {
  const fmtNorm = ids => {
    const vals = ids.map(id => Math.max(0, parseFloat($(id)?.value) || 0));
    const sum = vals.reduce((a, b) => a + b, 0);
    if (sum <= 0) return '0%';
    const rounded = vals.map(v => Math.round(v * 100 / sum));
    const totalRounded = rounded.reduce((a, b) => a + b, 0);
    if (totalRounded === 100) return rounded.map(p => `${p}%`).join(' / ');
    return vals.map(v => {
      const pct = v * 100 / sum;
      return pct === 0 ? '0%' : `${pct.toFixed(1)}%`;
    }).join(' / ');
  };
  if ($('cVaalEqNorm')) $('cVaalEqNorm').textContent = fmtNorm(['cVEqNone', 'cVEqWhite', 'cVEqImp', 'cVEqBrick']);
  if ($('cVaalJwNorm')) $('cVaalJwNorm').textContent = fmtNorm(['cVJwNone', 'cVJwImp', 'cVJwBrick', 'cVJwUniq']);
  const gmBadge = $('cVaalGmNorm');
  if (gmBadge) {
    const t = CRAFT_T();
    const parts = [];
    if ($('cVGmGuarLvl')?.checked) parts.push(t.gmBadgeLvl);
    if ($('cVGmGuarQual')?.checked) parts.push(t.gmBadgeQual);
    if ($('cVGmGuarVaal')?.checked) parts.push(t.gmBadgeVaal);
    gmBadge.classList.toggle('ok', parts.length > 0);
    gmBadge.textContent = parts.length > 0
      ? parts.join(' + ')
      : fmtNorm(['cVGmNone', 'cVGmLvl', 'cVGmQual', 'cVGmVaal']);
  }
  if ($('cVaalDcNorm')) $('cVaalDcNorm').textContent = fmtNorm(['cVDcTwo', 'cVDcWhite', 'cVDcRare', 'cVDcDestroy']);
  if ($('cSynthCntNorm')) $('cSynthCntNorm').textContent = fmtNorm(['cSCnt1', 'cSCnt2', 'cSCnt3']);
}

async function discardCrafting() {
  if (!craftingState && !craftingSaved) return false;
  craftingDraft = JSON.parse(JSON.stringify(craftingSaved || craftingState.config));
  if ($('panelCrafting')) {
    fillCraftingFormFromDraft();
    renderCraftingPools();
    updateCraftNormBadges();
  }
  commitCraftingBaseline();
  if (craftingActiveSub === 'synthesis') loadSynthNativeList();
  else if (craftingActiveSub === 'pools') { renderPoolsSourcePills(); loadPoolsBrowseList(); }
  else if (craftingActiveSub === 'bench') loadBenchNativeList();
  if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'discarded', 'crafting');
  return true;
}

function saveCrafting(opts = null) {
  return studioSaves.run('btnSaveCraft', 'panelCrafting', () => submitCrafting(opts));
}

async function submitCrafting(opts) {
  const payload = $('panelCrafting') ? readCraftingFormIntoDraft(true) : craftingDraft;
  if (!payload) return false;
  const headers = { 'Content-Type': 'application/json' };
  if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
  const sent = JSON.stringify(payload);
  const res = await apiRequest('/api/crafting/save', {
    method: 'POST',
    headers,
    body: sent
  });
  if (!res.ok) return false;
  const edited = JSON.stringify(craftingDraft) !== sent ? craftingDraft : null;
  craftingState = res.data;
  craftingDraft = JSON.parse(JSON.stringify(craftingState.config));
  indexCraftMetaFromState(craftingState);
  if ($('panelCrafting')) {
    fillCraftingFormFromDraft();
    renderCraftingPools();
    updateCraftNormBadges();
  }
  commitCraftingBaseline();
  if (edited) {
    craftingDraft = edited;
    fillCraftingFormFromDraft();
    renderCraftingPools();
    updateCraftNormBadges();
    studioNav.refresh('crafting');
  }
  if (typeof bsSync !== 'undefined') bsSync.notify('crafting', edited ? 'draft' : 'saved', 'crafting');
  if (!opts?.silentToast && typeof toast === 'function') toast(CRAFT_T().toastSaved);
  return true;
}

async function resetCrafting() {
  if (!(await bsConfirm(CRAFT_T().confirmReset))) return;
  const res = await apiRequest('/api/crafting/reset', { method: 'POST' });
  if (!res.ok) return;
  craftingState = res.data;
  craftingDraft = JSON.parse(JSON.stringify(craftingState.config));
  indexCraftMetaFromState(craftingState);
  if ($('panelCrafting')) {
    fillCraftingFormFromDraft();
    renderCraftingPools();
    updateCraftNormBadges();
  }
  commitCraftingBaseline();
  if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'saved', 'crafting');
  toast(CRAFT_T().toastReset);
}

function catLabel(catId) {
  const cats = (craftingState && craftingState.targetCategories) || [];
  const found = cats.find(c => c.id === catId);
  if (!found) return catId;
  return lang === 'en' ? found.labelEn : found.labelRu;
}

function renderCraftingPools() {
  renderInjectedList('vaal', 'cVaalInjectedList', craftingDraft.vaal.injectedMods || []);
  renderOverridesList('vaal', 'cVaalOverridesList', craftingDraft.vaal.poolOverrides || []);
  renderInjectedList('synthesis', 'cSynthInjectedList', craftingDraft.synthesis.injectedMods || []);
  renderOverridesList('synthesis', 'cSynthOverridesList', craftingDraft.synthesis.poolOverrides || []);
  renderPoolRulesList();
  renderOverridesList('bench', 'cBenchOverridesList', (craftingDraft.bench && craftingDraft.bench.modOverrides) || []);
}

function renderPoolRulesList() {
  const el = $('cPoolsRulesList');
  if (!el) return;
  const t = CRAFT_T();
  const list = (craftingDraft.pools && craftingDraft.pools.rules) || [];
  if (list.length === 0) {
    el.innerHTML = `<div class="craft-empty">${esc(t.emptyList)}</div>`;
    return;
  }
  el.innerHTML = list.map((r, idx) => {
    const meta = craftModMeta[r.modId] || {};
    const before = meta.defaultDescription || meta.description || r.modId;
    const remBadge = r.removeFromPool ? `<span class="badge danger">${esc(t.removedBadge)}</span>` : '';
    const multBadge = !r.removeFromPool && Math.abs((r.weightMultiplier ?? 1) - 1) > 1e-6
      ? `<span class="badge ok">×${r.weightMultiplier}</span>` : '';
    const tagsHtml = (r.extraTagWeights || []).map(tw => `<span class="badge">${esc(tw.tag)}:${tw.weight}</span>`).join(' ');
    const rangesHtml = (r.ranges && r.ranges.length > 0)
      ? `<span style="font-size:11.5px;color:var(--accent2)">[${r.ranges.map(x => `${x.min}..${x.max}`).join(', ')}]</span>` : '';
    return `
      <div class="mod-row" style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;padding:8px 10px;border:1px solid var(--border);border-radius:8px;margin-bottom:6px;background:var(--panel2)">
        <div style="flex:1;min-width:240px">
          <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
            <strong style="font-size:13px">${esc(before)}</strong>
            ${remBadge} ${multBadge} ${tagsHtml} ${rangesHtml}
          </div>
          <div style="font-size:11.5px;color:var(--muted);margin-top:2px">${esc(r.modId)}</div>
        </div>
        <button type="button" class="btn-sm danger" data-prule-del="${idx}">${esc(t.delBtn)}</button>
      </div>`;
  }).join('');

  el.querySelectorAll('[data-prule-del]').forEach(btn => {
    btn.onclick = () => {
      craftingDraft.pools.rules.splice(parseInt(btn.dataset.pruleDel, 10), 1);
      renderCraftingPools();
      if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
    };
  });
}

function renderPoolsSourcePills() {
  const t = CRAFT_T();
  const el = $('cPoolsSourceFilters');
  if (!el) return;
  const defs = [
    ['influence', t.srcInf],
    ['essence', t.srcEss],
    ['delve', t.srcDelve],
    ['affix', t.srcAffix],
    ['all', t.srcAll]
  ];
  el.innerHTML = defs.map(([k, lbl]) =>
    `<button type="button" class="pill ${craftPoolsSource === k ? 'active' : ''}" data-cpsrc="${k}">${esc(lbl)}</button>`
  ).join('');
  el.querySelectorAll('[data-cpsrc]').forEach(btn => {
    btn.onclick = () => {
      craftPoolsSource = btn.dataset.cpsrc;
      craftPoolsPage = 1;
      renderPoolsSourcePills();
      loadPoolsBrowseList();
    };
  });
}

async function loadPoolsBrowseList() {
  const q = $('cPoolsSearchInput')?.value || '';
  const tag = $('cPoolsTagFilter')?.value || '';
  const current = poolsRequests.begin();
  const res = await apiRequest(`/api/crafting/mods/search?source=${encodeURIComponent(craftPoolsSource)}&q=${encodeURIComponent(q)}&tag=${encodeURIComponent(tag)}&page=${craftPoolsPage}&pageSize=25`, undefined, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  craftPoolsTotal = data.total || 0;
  const t = CRAFT_T();
  $('cPoolsBrowseCount').textContent = t.countFound(craftPoolsTotal);
  $('cPoolsPageInfo').textContent = `${craftPoolsPage} / ${Math.max(1, Math.ceil(craftPoolsTotal / 25))}`;

  const el = $('cPoolsBrowseList');
  const items = data.items || [];
  if (items.length === 0) {
    el.innerHTML = `<div class="craft-empty">${esc(t.emptyList)}</div>`;
    return;
  }
  el.innerHTML = items.map(m => {
    craftModMeta[m.modId] = m;
    const existing = ((craftingDraft.pools && craftingDraft.pools.rules) || []).find(r => r.modId.toLowerCase() === m.modId.toLowerCase());
    const tagsStr = (m.spawnWeights || []).slice(0, 4).map(w => `${w.tag}:${w.weight}`).join(', ');
    const metaLine = [esc(m.modId), `${esc(t.ilvlShort)} ${m.level}`, esc(tagsStr)].filter(Boolean).join(' • ');
    const badge = existing
      ? (existing.removeFromPool ? `<span class="badge danger">${esc(t.removedBadge)}</span>` : `<span class="badge ok">×${existing.weightMultiplier}</span>`)
      : '';
    return `
      <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;padding:7px 10px;border-bottom:1px solid var(--border)">
        <div style="flex:1;min-width:240px">
          <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
            <span style="font-size:13px">${esc(m.description)}</span>
            ${badge}
          </div>
          <div style="font-size:11px;color:var(--muted)">${metaLine}</div>
        </div>
        <button type="button" class="btn-sm" data-pool-edit="${esc(m.modId)}">${esc(t.editBtn)}</button>
      </div>`;
  }).join('');

  el.querySelectorAll('[data-pool-edit]').forEach(btn => {
    btn.onclick = () => {
      const m = craftModMeta[btn.dataset.poolEdit];
      if (m) openCraftModModal('pools', 'pool_rule', craftPoolsSource, m);
    };
  });
}

async function loadBenchNativeList() {
  const q = $('cBenchSearchInput')?.value || '';
  const current = benchRequests.begin();
  const res = await apiRequest(`/api/crafting/mods/search?source=bench&q=${encodeURIComponent(q)}&page=${craftBenchPage}&pageSize=25`, undefined, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  craftBenchTotal = data.total || 0;
  const t = CRAFT_T();
  $('cBenchBrowseCount').textContent = t.countFound(craftBenchTotal);
  $('cBenchPageInfo').textContent = `${craftBenchPage} / ${Math.max(1, Math.ceil(craftBenchTotal / 25))}`;

  const el = $('cBenchNativeList');
  const items = data.items || [];
  if (items.length === 0) {
    el.innerHTML = `<div class="craft-empty">${esc(t.emptyList)}</div>`;
    return;
  }
  el.innerHTML = items.map(m => {
    craftModMeta[m.modId] = m;
    const existing = ((craftingDraft.bench && craftingDraft.bench.modOverrides) || []).find(o => o.modId.toLowerCase() === m.modId.toLowerCase());
    const badge = existing ? `<span class="badge ok">${esc(t.editBtn)}</span>` : '';
    return `
      <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;padding:7px 10px;border-bottom:1px solid var(--border)">
        <div style="flex:1;min-width:240px">
          <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
            <span style="font-size:13px">${esc(m.description)}</span>
            ${badge}
          </div>
          <div style="font-size:11px;color:var(--muted)">${esc(m.modId)} • ${esc(t.ilvlShort)} ${m.level}</div>
        </div>
        <button type="button" class="btn-sm" data-bench-edit="${esc(m.modId)}">${esc(t.editBtn)}</button>
      </div>`;
  }).join('');

  el.querySelectorAll('[data-bench-edit]').forEach(btn => {
    btn.onclick = () => {
      const m = craftModMeta[btn.dataset.benchEdit];
      if (m) openCraftModModal('bench', 'override', 'bench', m);
    };
  });
}

function renderInjectedList(target, containerId, list) {
  const el = $(containerId);
  if (!el) return;
  const t = CRAFT_T();
  if (!list || list.length === 0) {
    el.innerHTML = `<div class="craft-empty">${esc(t.emptyList)}</div>`;
    return;
  }
  el.innerHTML = list.map((r, idx) => {
    const meta = craftModMeta[r.modId] || {};
    const desc = meta.description || r.modId;
    const isEnabled = r.enabled !== false;
    const verifyHtml = meta.verifyInCombat
      ? `<span class="badge warn">${esc(t.verifyBadge)}</span>`
      : '';
    const catsHtml = (r.targetCategories || []).map(c => `<span class="badge">${esc(catLabel(c))}</span>`).join(' ');
    const rangesHtml = (r.ranges && r.ranges.length > 0)
      ? `<span style="font-size:11.5px;color:var(--accent2)">[${r.ranges.map(x => `${x.min}..${x.max}`).join(', ')}]</span>`
      : '';
    return `
      <div class="mod-row ${isEnabled ? '' : 'is-row-off'}" style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;padding:8px 10px;border:1px solid var(--border);border-radius:8px;margin-bottom:6px;background:var(--panel2)">
        <div style="flex:1;min-width:240px">
          <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
            <input type="checkbox" data-inj-en="${target}:${idx}" ${isEnabled ? 'checked' : ''}>
            <strong style="font-size:13px">${esc(desc)}</strong>
            ${verifyHtml}
            ${rangesHtml}
          </div>
          <div style="font-size:11.5px;color:var(--muted);margin-top:3px;display:flex;gap:6px;flex-wrap:wrap;align-items:center">
            <span>${esc(r.modId)}</span>
            ${catsHtml}
          </div>
        </div>
        <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
          <label style="font-size:11.5px;color:var(--muted)">${esc(t.weightLbl)}</label>
          <input type="number" class="input-sm" style="width:74px" min="0" max="1000000" value="${r.weight}" ${isEnabled ? '' : 'disabled'} data-inj-w="${target}:${idx}">
          <label style="font-size:11.5px;color:var(--muted)">${esc(t.ilvlLbl)}</label>
          <input type="number" class="input-sm" style="width:58px" min="1" max="100" value="${r.minItemLevel}" ${isEnabled ? '' : 'disabled'} data-inj-ilvl="${target}:${idx}">
          <button type="button" class="btn-sm danger" data-inj-del="${target}:${idx}">${esc(t.delBtn)}</button>
        </div>
      </div>`;
  }).join('');

  el.querySelectorAll('[data-inj-en]').forEach(chk => {
    chk.onchange = () => {
      const [tgt, i] = chk.dataset.injEn.split(':');
      const arr = tgt === 'vaal' ? craftingDraft.vaal.injectedMods : craftingDraft.synthesis.injectedMods;
      arr[parseInt(i, 10)].enabled = chk.checked;
      const row = chk.closest('.mod-row');
      if (row) {
        row.classList.toggle('is-row-off', !chk.checked);
        row.querySelectorAll('[data-inj-w], [data-inj-ilvl]').forEach(inp => { inp.disabled = !chk.checked; });
      }
    };
  });
  el.querySelectorAll('[data-inj-w]').forEach(inp => {
    inp.oninput = () => {
      const [tgt, i] = inp.dataset.injW.split(':');
      const arr = tgt === 'vaal' ? craftingDraft.vaal.injectedMods : craftingDraft.synthesis.injectedMods;
      arr[parseInt(i, 10)].weight = inp.valueAsNumber;
    };
  });
  el.querySelectorAll('[data-inj-ilvl]').forEach(inp => {
    inp.oninput = () => {
      const [tgt, i] = inp.dataset.injIlvl.split(':');
      const arr = tgt === 'vaal' ? craftingDraft.vaal.injectedMods : craftingDraft.synthesis.injectedMods;
      arr[parseInt(i, 10)].minItemLevel = inp.valueAsNumber;
    };
  });
  el.querySelectorAll('[data-inj-del]').forEach(btn => {
    btn.onclick = () => {
      const [tgt, i] = btn.dataset.injDel.split(':');
      const arr = tgt === 'vaal' ? craftingDraft.vaal.injectedMods : craftingDraft.synthesis.injectedMods;
      arr.splice(parseInt(i, 10), 1);
      renderCraftingPools();
      if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
    };
  });
}

function renderOverridesList(target, containerId, list) {
  const el = $(containerId);
  if (!el) return;
  const t = CRAFT_T();
  if (!list || list.length === 0) {
    el.innerHTML = `<div class="craft-empty">${esc(t.emptyList)}</div>`;
    return;
  }
  el.innerHTML = list.map((ov, idx) => {
    const meta = craftModMeta[ov.modId] || {};
    const desc = meta.description || ov.modId;
    const isRemoved = target !== 'bench' && ov.weight === 0;
    const remBadge = isRemoved ? `<span class="badge danger">${esc(t.removedBadge)}</span>` : '';
    const rangesHtml = (ov.ranges && ov.ranges.length > 0)
      ? `<span style="font-size:11.5px;color:var(--accent2)">[${ov.ranges.map(x => `${x.min}..${x.max}`).join(', ')}]</span>`
      : '';
    return `
      <div class="mod-row" style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;padding:8px 10px;border:1px solid var(--border);border-radius:8px;margin-bottom:6px;background:var(--panel2)">
        <div style="flex:1;min-width:240px">
          <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
            <strong style="font-size:13px">${esc(desc)}</strong>
            ${remBadge}
            ${rangesHtml}
          </div>
          <div style="font-size:11.5px;color:var(--muted);margin-top:2px">${esc(ov.modId)}</div>
        </div>
        <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
          ${target === 'bench' ? '' : `<label class="craft-weight">${esc(t.weightLbl)}
            <input type="number" class="input-sm" min="0" max="1000000" step="1" value="${ov.weight ?? ''}" placeholder="—" title="${esc(t.stock)}" data-ov-w="${target}:${idx}"></label>`}
          <button type="button" class="btn-sm danger" data-ov-del="${target}:${idx}">${esc(t.delBtn)}</button>
        </div>
      </div>`;
  }).join('');

  el.querySelectorAll('[data-ov-w]').forEach(inp => {
    inp.oninput = () => {
      const [tgt, i] = inp.dataset.ovW.split(':');
      const arr = tgt === 'vaal' ? craftingDraft.vaal.poolOverrides : tgt === 'bench' ? craftingDraft.bench.modOverrides : craftingDraft.synthesis.poolOverrides;
      const raw = inp.value.trim();
      arr[parseInt(i, 10)].weight = raw === '' ? null : inp.valueAsNumber;
    };
  });
  el.querySelectorAll('[data-ov-del]').forEach(btn => {
    btn.onclick = () => {
      const [tgt, i] = btn.dataset.ovDel.split(':');
      const arr = tgt === 'vaal' ? craftingDraft.vaal.poolOverrides : tgt === 'bench' ? craftingDraft.bench.modOverrides : craftingDraft.synthesis.poolOverrides;
      arr.splice(parseInt(i, 10), 1);
      renderCraftingPools();
      if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
    };
  });
}

async function quickAddAfflictionCharms() {
  const res = await apiRequest('/api/crafting/charms/quick');
  if (!res.ok) return;
  const data = res.data;
  const items = data.items || [];
  let added = 0;
  items.forEach(m => {
    craftModMeta[m.modId] = m;
    const exists = craftingDraft.vaal.injectedMods.some(x => x.modId.toLowerCase() === m.modId.toLowerCase());
    if (!exists) {
      craftingDraft.vaal.injectedMods.push({
        modId: m.modId,
        targetCategories: ['jewel'],
        weight: 400,
        minItemLevel: Math.max(1, m.level || 1),
        ranges: [],
        enabled: true
      });
      added++;
    }
  });
  if (!$('cVaalEnabled').checked) {
    $('cVaalEnabled').checked = true;
    craftingDraft.vaal.enabled = true;
  }
  syncCraftingDisabledStates();
  renderCraftingPools();
  studioNav.refresh('crafting');
  if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
  toast(CRAFT_T().toastQuickAdded(added));
}

async function loadSynthNativeList() {
  const q = $('cSynthSearchInput')?.value || '';
  const tag = $('cSynthTagFilter')?.value || '';
  const current = synthRequests.begin();
  const res = await apiRequest(`/api/crafting/mods/search?source=synthesis&q=${encodeURIComponent(q)}&tag=${encodeURIComponent(tag)}&page=${craftSynthPage}&pageSize=25`, undefined, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  craftSynthTotal = data.total || 0;
  const t = CRAFT_T();
  $('cSynthBrowseCount').textContent = t.countFound(craftSynthTotal);
  $('cSynthPageInfo').textContent = `${craftSynthPage} / ${Math.max(1, Math.ceil(craftSynthTotal / 25))}`;

  const el = $('cSynthNativeList');
  const items = data.items || [];
  if (items.length === 0) {
    el.innerHTML = `<div class="craft-empty">${esc(t.emptyList)}</div>`;
    return;
  }
  el.innerHTML = items.map(m => {
    craftModMeta[m.modId] = m;
    const existing = (craftingDraft.synthesis.poolOverrides || []).find(o => o.modId.toLowerCase() === m.modId.toLowerCase());
    const tagsStr = (m.spawnWeights || []).slice(0, 4).map(w => `${w.tag}:${w.weight}`).join(', ');
    const metaLine = [esc(m.modId), `${esc(t.ilvlShort)} ${m.level}`, esc(tagsStr)].filter(Boolean).join(' • ');
    const badge = existing
      ? (existing.weight === 0
        ? `<span class="badge danger">${esc(t.removedBadge)}</span>`
        : `<span class="badge ok">${esc(t.weightLbl)}: ${existing.weight ?? '—'}</span>`)
      : '';
    return `
      <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;padding:7px 10px;border-bottom:1px solid var(--border)">
        <div style="flex:1;min-width:240px">
          <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
            <span style="font-size:13px">${esc(m.description)}</span>
            ${badge}
          </div>
          <div style="font-size:11px;color:var(--muted)">${metaLine}</div>
        </div>
        <button type="button" class="btn-sm" data-synth-edit="${esc(m.modId)}">${esc(t.editBtn)}</button>
      </div>`;
  }).join('');

  el.querySelectorAll('[data-synth-edit]').forEach(btn => {
    btn.onclick = () => {
      const m = craftModMeta[btn.dataset.synthEdit];
      if (!m) return;
      openCraftModModal('synthesis', 'override', 'synthesis', m);
    };
  });
}

// ---- Mod Injector / Pool Override Modal ----

function openCraftModModal(target, kind, defaultSource, preselectedMod = null) {
  const t = CRAFT_T();
  craftModalContext = { target, kind, source: defaultSource || 'all', page: 1, total: 0, picked: preselectedMod };
  $('craftModModalTitle').textContent = kind === 'inject' ? t.modalTitleInject : t.modalTitleOverride;
  $('cModSearchInput').value = '';
  $('cModTagFilter').value = '';
  renderCraftModalSourcePills();
  $('craftModModal').classList.remove('hidden');
  if (preselectedMod) {
    selectCraftModalMod(preselectedMod);
  } else {
    $('cModPickFooter').classList.add('hidden');
  }
  searchCraftModalMods();
}

function closeCraftModModal() {
  $('craftModModal').classList.add('hidden');
  modRequests.cancel();
  craftModalContext = null;
}

function renderCraftModalSourcePills() {
  const t = CRAFT_T();
  const sources = [
    ['all', t.srcAll],
    ['charm', t.srcCharm],
    ['synthesis', t.srcSynth],
    ['vaal', t.srcVaal],
    ['influence', t.srcInf],
    ['essence', t.srcEss],
    ['delve', t.srcDelve],
    ['affix', t.srcAffix],
    ['bench', t.srcBench]
  ];
  const el = $('cModSourceFilters');
  el.innerHTML = sources.map(([k, lbl]) =>
    `<button type="button" class="pill ${craftModalContext.source === k ? 'active' : ''}" data-cmsrc="${k}">${esc(lbl)}</button>`
  ).join('');
  el.querySelectorAll('[data-cmsrc]').forEach(btn => {
    btn.onclick = () => {
      craftModalContext.source = btn.dataset.cmsrc;
      craftModalContext.page = 1;
      renderCraftModalSourcePills();
      searchCraftModalMods();
    };
  });
}

async function searchCraftModalMods() {
  if (!craftModalContext) return;
  const q = $('cModSearchInput').value || '';
  const tag = $('cModTagFilter').value || '';
  const url = `/api/crafting/mods/search?source=${encodeURIComponent(craftModalContext.source)}&q=${encodeURIComponent(q)}&tag=${encodeURIComponent(tag)}&page=${craftModalContext.page}&pageSize=30`;
  const current = modRequests.begin();
  const res = await apiRequest(url, undefined, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  craftModalContext.total = data.total || 0;
  const t = CRAFT_T();
  $('cModSearchInfo').textContent = t.countFound(data.total || 0);
  $('cModPageInfo').textContent = `${craftModalContext.page} / ${Math.max(1, Math.ceil((data.total || 0) / 30))}`;

  const el = $('cModSearchList');
  const items = data.items || [];
  if (items.length === 0) {
    el.innerHTML = `<div class="craft-empty">${esc(t.emptyList)}</div>`;
    return;
  }
  el.innerHTML = items.map(m => {
    craftModMeta[m.modId] = m;
    const vBadge = m.verifyInCombat
      ? `<span class="badge warn">${esc(t.verifyBadge)}</span>`
      : '';
    return `
      <div class="modal-item" data-cmpick="${esc(m.modId)}" style="cursor:pointer;padding:7px 10px;border-bottom:1px solid var(--border)">
        <div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap">
          <span style="font-size:13px">${esc(m.description)}</span>
          ${vBadge}
        </div>
        <div style="font-size:11px;color:var(--muted)">${esc(m.modId)} • ${esc(t.domainLbl)} ${m.domain} • ${esc(t.genLbl)} ${m.generationType} • ${esc(t.ilvlShort)} ${m.level}</div>
      </div>`;
  }).join('');

  el.querySelectorAll('[data-cmpick]').forEach(row => {
    row.onclick = () => {
      const m = craftModMeta[row.dataset.cmpick];
      if (m) selectCraftModalMod(m);
    };
  });
}

function selectCraftModalMod(m) {
  if (!craftModalContext) return;
  craftModalContext.picked = m;
  const t = CRAFT_T();
  $('cModPickDesc').innerHTML = esc(m.description) + (m.verifyInCombat
    ? ` <span class="badge warn">${esc(t.verifyBadge)}</span>`
    : '');
  $('cModPickMeta').textContent = `${m.modId} (${t.domainLbl} ${m.domain}, ${t.genLbl} ${m.generationType}, ${t.ilvlShort} ${m.level})`;

  const isInject = craftModalContext.kind === 'inject';
  const isPoolRule = craftModalContext.kind === 'pool_rule';
  const isBench = craftModalContext.target === 'bench';
  let existing;
  $('cModPickCategoriesBox').classList.toggle('hidden', !isInject);
  $('cModPickPoolBox').classList.toggle('hidden', !isPoolRule);
  $('cModPickWeightWrap').classList.toggle('hidden', isPoolRule || isBench);
  $('cModPickIlvlWrap').classList.toggle('hidden', !isInject && !isPoolRule);

  if (isInject) {
    const cats = (craftingState && craftingState.targetCategories) || [];
    const defaultCat = m.sourceKind === 'charm' ? 'jewel' : 'ring';
    $('cModPickCategories').innerHTML = cats.map(c => `
      <label class="chk-label" style="font-size:12px;padding:3px 7px;border:1px solid var(--border);border-radius:6px;background:var(--panel2)">
        <input type="checkbox" data-cmcat="${esc(c.id)}" ${c.id === defaultCat ? 'checked' : ''}>
        <span>${esc(lang === 'en' ? c.labelEn : c.labelRu)}</span>
      </label>`).join('');
    $('cModPickWeight').value = 500;
    $('cModPickIlvl').value = Math.max(1, m.level || 1);
  } else if (isPoolRule) {
    existing = ((craftingDraft.pools && craftingDraft.pools.rules) || []).find(r => r.modId.toLowerCase() === m.modId.toLowerCase());
    $('cModPoolRemove').checked = !!(existing && existing.removeFromPool);
    $('cModPoolMult').value = existing ? (existing.weightMultiplier ?? 1) : 1;
    $('cModPoolExtraTags').value = existing && existing.extraTagWeights ? existing.extraTagWeights.map(tw => `${tw.tag}:${tw.weight}`).join(', ') : '';
    $('cModPickIlvl').value = existing && existing.levelOverride ? existing.levelOverride : Math.max(1, m.level || 1);
  } else {
    const arr = craftModalContext.target === 'vaal' ? craftingDraft.vaal.poolOverrides : isBench ? craftingDraft.bench.modOverrides : craftingDraft.synthesis.poolOverrides;
    existing = arr.find(o => o.modId.toLowerCase() === m.modId.toLowerCase());
    $('cModPickWeight').value = existing?.weight ?? '';
    $('cModPickWeight').placeholder = t.stock;
  }

  const statsEl = $('cModPickStats');
  statsEl.innerHTML = (m.stats || []).map(st => `
    <div class="craft-stat-row">
      <span class="craft-stat-name" title="${esc(st.statName)}">${esc(st.statName)}</span>
      <span class="craft-stat-inputs">
        <input type="number" min="-2147483648" max="2147483647" step="1" class="input-sm" data-cmmin="${st.index}" value="${existing?.ranges?.find(r => r.stat === st.index)?.min ?? st.min}">
        <span>..</span>
        <input type="number" min="-2147483648" max="2147483647" step="1" class="input-sm" data-cmmax="${st.index}" value="${existing?.ranges?.find(r => r.stat === st.index)?.max ?? st.max}">
      </span>
    </div>`).join('');

  syncCraftModalPoolRemoveState();
  $('cModPickFooter').classList.remove('hidden');
}

function confirmCraftModModal() {
  if (!craftModalContext || !craftModalContext.picked) return;
  const m = craftModalContext.picked;
  const fields = [...$('cModPickStats').querySelectorAll('input[type="number"]')];
  if (craftModalContext.kind === 'pool_rule') fields.push($('cModPoolMult'), $('cModPickIlvl'));
  else if (craftModalContext.target !== 'bench') fields.push($('cModPickWeight'));
  if (craftModalContext.kind === 'inject') fields.push($('cModPickIlvl'));
  if (!validNumbers(fields, true, e => e.id === 'cModPickWeight' && craftModalContext.kind !== 'inject')) return;
  const weight = $('cModPickWeight').value === '' ? null : $('cModPickWeight').valueAsNumber;
  const ranges = [];
  (m.stats || []).forEach(st => {
    const minEl = $('cModPickStats').querySelector(`[data-cmmin="${st.index}"]`);
    const maxEl = $('cModPickStats').querySelector(`[data-cmmax="${st.index}"]`);
    if (!minEl || !maxEl) return;
    const mn = minEl.valueAsNumber;
    const mx = maxEl.valueAsNumber;
    if (Number.isFinite(mn) && Number.isFinite(mx) && (mn !== st.min || mx !== st.max)) {
      ranges.push({ stat: st.index, min: Math.min(mn, mx), max: Math.max(mn, mx) });
    }
  });

  if (craftModalContext.kind === 'inject') {
    const cats = [];
    $('cModPickCategories').querySelectorAll('[data-cmcat]:checked').forEach(chk => cats.push(chk.dataset.cmcat));
    if (!cats.length) { toast(CRAFT_T().needCategory); return; }
    const ilvl = $('cModPickIlvl').valueAsNumber;
    const arr = craftModalContext.target === 'vaal' ? craftingDraft.vaal.injectedMods : craftingDraft.synthesis.injectedMods;
    arr.push({ modId: m.modId, targetCategories: cats, weight, minItemLevel: ilvl, ranges, enabled: true });
  } else if (craftModalContext.kind === 'pool_rule') {
    const removeFromPool = $('cModPoolRemove').checked;
    const mult = $('cModPoolMult').valueAsNumber;
    const rawTags = ($('cModPoolExtraTags').value || '').split(',').map(s => s.trim()).filter(Boolean);
    const extraTagWeights = [];
    const byTag = new Map();
    for (const part of rawTags) {
      const match = /^([a-z0-9_]+)\s*:\s*(\d+)$/i.exec(part);
      if (!match || Number(match[2]) > 1000000) {
        toast(CRAFT_T().badTags);
        $('cModPoolExtraTags').focus();
        return;
      }
      byTag.set(match[1].toLowerCase(), Number(match[2]));
    }
    for (const [tag, weight] of byTag) extraTagWeights.push({ tag, weight });
    const ilvlInput = $('cModPickIlvl').valueAsNumber;
    const levelOverride = Number.isFinite(ilvlInput) && ilvlInput !== (m.level || 1) ? Math.max(1, Math.min(100, ilvlInput)) : null;
    craftingDraft.pools = craftingDraft.pools || { rules: [] };
    const arr = craftingDraft.pools.rules;
    const idx = arr.findIndex(r => r.modId.toLowerCase() === m.modId.toLowerCase());
    const entry = { modId: m.modId, removeFromPool, weightMultiplier: mult, extraTagWeights, levelOverride, domainOverride: arr[idx]?.domainOverride ?? null, ranges };
    if (idx >= 0) arr[idx] = entry;
    else arr.push(entry);
  } else {
    const isBench = craftModalContext.target === 'bench';
    const arr = craftModalContext.target === 'vaal' ? craftingDraft.vaal.poolOverrides : isBench ? craftingDraft.bench.modOverrides : craftingDraft.synthesis.poolOverrides;
    const idx = arr.findIndex(o => o.modId.toLowerCase() === m.modId.toLowerCase());
    const entry = { modId: m.modId, weight: isBench ? null : weight, ranges };
    if (idx >= 0) arr[idx] = entry;
    else arr.push(entry);
  }

  renderCraftingPools();
  if (craftModalContext.target === 'synthesis') loadSynthNativeList();
  if (craftModalContext.target === 'pools') loadPoolsBrowseList();
  if (craftModalContext.target === 'bench') loadBenchNativeList();
  closeCraftModModal();
  studioNav.refresh('crafting');
  if (typeof bsSync !== 'undefined') bsSync.notify('crafting', 'draft', 'crafting');
}

// ---- Dry-Run Simulator ----

async function runCraftingSimulator() {
  const draft = readCraftingFormIntoDraft();
  if (!draft || !validNumbers([$('cSimIlvl'), $('cSimCount')])) return;
  const t = CRAFT_T();
  const btn = $('btnRunCraftSim');
  btn.disabled = true;
  btn.textContent = t.simRunning;
  try {
    const body = {
      mode: $('cSimMode').value,
      itemCategory: $('cSimCategory').value,
      influence: $('cSimInfluence')?.value || 'none',
      itemLevel: $('cSimIlvl').valueAsNumber,
      count: $('cSimCount').valueAsNumber,
      draftConfig: draft
    };
    const res = await apiRequest('/api/crafting/simulate', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    });
    if (!res.ok) return;
    const data = res.data;
    renderCraftSimResults(data);
  } finally {
    btn.disabled = false;
    btn.textContent = CRAFT_T().simRun;
  }
}

function renderCraftSimResults(data) {
  lastCraftSimData = data;
  const el = $('cSimResults');
  el.classList.remove('hidden');
  const t = CRAFT_T();
  if (!data.ok) {
    el.innerHTML = `<div style="color:var(--danger)">${esc(t.simError)}</div>`;
    return;
  }

  const barsHtml = (data.outcomes || []).map(o => {
    const lbl = t.outcomes[o.key] || o.key;
    const w = Math.max(2, Math.min(100, o.pct));
    return `
      <div style="margin-bottom:8px">
        <div style="display:flex;justify-content:space-between;font-size:12.5px;margin-bottom:3px">
          <span>${esc(lbl)}</span>
          <strong>${o.hits} (${o.pct}%)</strong>
        </div>
        <div style="height:8px;background:var(--bg);border-radius:999px;overflow:hidden;border:1px solid var(--border)">
          <div style="height:100%;width:${w}%;background:var(--accent)"></div>
        </div>
      </div>`;
  }).join('');

  const modsHtml = (data.topMods || []).map(m => `
    <tr>
      <td>
        <span>${esc(m.description)}</span>
        ${m.injected ? `<span class="badge ok" style="margin-left:6px">${esc(t.injectedBadge)}</span>` : ''}
        ${m.verifyInCombat ? `<span class="badge warn u-mt-4">${esc(t.verifyBadge)}</span>` : ''}
        <div style="font-size:11px;color:var(--muted)">${esc(m.modId)}</div>
      </td>
      <td style="text-align:right">${m.hits}</td>
      <td style="text-align:right">${m.pctOfRuns}%</td>
      <td style="text-align:right">${m.pctOfRolls}%</td>
    </tr>`).join('');

  el.innerHTML = `
    <div style="display:flex;gap:12px;flex-wrap:wrap;margin-bottom:14px">
      <span class="badge">${esc(t.simBase)}: ${esc(data.baseName)} (${esc(t.ilvlShort)} ${data.itemLevel})</span>
      <span class="badge">${esc(t.simPool)}: ${data.totalPoolSize}</span>
      <span class="badge ok">${esc(t.simInj)}: ${data.injectedPoolSize}</span>
    </div>
    ${data.previewOnly ? `<p class="help">${esc(t.simOnly)}</p>` : ''}
    <div style="margin-bottom:16px">${barsHtml}</div>
    <h4 style="margin:0 0 8px;font-size:14px;color:var(--accent)">${esc(t.simTopTitle)}</h4>
    <div style="overflow-x:auto">
      <table class="awk-table">
        <thead>
          <tr>
            <th>${esc(t.simThMod)}</th>
            <th style="text-align:right;width:80px">${esc(t.simThHits)}</th>
            <th style="text-align:right;width:110px">${esc(t.simThPctRuns)}</th>
            <th style="text-align:right;width:110px">${esc(t.simThPctRolls)}</th>
          </tr>
        </thead>
        <tbody>${modsHtml || `<tr><td colspan="4" style="color:var(--muted)">${data.totalPoolSize ? "—" : esc(t.emptyPool)}</td></tr>`}</tbody>
      </table>
    </div>`;
}

window.CRAFT_I18N = CRAFT_I18N;
window.loadCrafting = loadCrafting;
window.applyLangCrafting = applyLangCrafting;
window.wireCraftingEvents = wireCraftingEvents;
window.switchCraftingSub = switchCraftingSub;
if (typeof studioNav !== 'undefined') studioNav.register('crafting', { save: saveCrafting, discard: discardCrafting });
if (typeof bsSync !== 'undefined') {
  bsSync.register('crafting', {
    view: 'crafting',
    ensureLoaded: () => (craftingLoaded && craftingDraft) ? Promise.resolve(true) : loadCrafting(),
    isLoaded: () => !!craftingLoaded && !!craftingDraft,
    getDraft: () => craftingDraft,
    getSaved: () => craftingSaved,
    applyExternal: () => {
      if ($('panelCrafting')) {
        fillCraftingFormFromDraft();
        renderCraftingPools();
        updateCraftNormBadges();
      }
    },
    save: opts => saveCrafting(opts),
    discard: opts => discardCrafting(opts),
    dirtyCount: () => craftingDirtyCount(),
    isDirty: () => craftingDirtyCount() > 0,
    countActive: key => countCraftingActive(key)
  });
}

// ===== V14-49: RECOMBINATOR A/B COMPARISON (READ-ONLY SECOND MODE INSIDE #craftSubSim) =====
let rcMounted = false;
let rcActiveMode = false;
let rcCatalog = null;
let rcCatalogRev = null;
let rcUnavailable = false;
let rcCtrl = null;
let rcReqGen = 0;
let rcLastResult = null;
let rcLastErr = '';
let rcEdited = false;
let rc318 = false;
let rcCatalogLanguage;
const rcExtra = [[], []];
const rcText = (ru, en) => lang === 'ru' ? ru : en;
const rcState = {
  base0: 0,
  ilvl0: 84,
  mod0: -1,
  base1: 0,
  ilvl1: 84,
  mod1: -1,
  modeA: 'predictable',
  aUse0: true,
  aUse1: false,
  modeB: 'predictable',
  bUse0: true,
  bUse1: true,
};

function cancelRcReq() {
  if (rcCtrl) {
    try { rcCtrl.abort(); } catch {}
    rcCtrl = null;
  }
}

function makeRcSignal() {
  cancelRcReq();
  if (typeof AbortController === 'undefined') return undefined;
  rcCtrl = new AbortController();
  return rcCtrl.signal;
}

function rcSignedInt(val) {
  if (val === null || val === undefined || !Number.isFinite(Number(val))) return '—';
  const n = Math.trunc(Number(val));
  return n > 0 ? `+${n}` : String(n);
}

function rcFmtInt(val) {
  if (val === null || val === undefined || !Number.isFinite(Number(val))) return '—';
  return String(Math.trunc(Number(val)));
}

function rcFmtPct(bps) {
  if (bps === null || bps === undefined || !Number.isFinite(Number(bps))) return '—';
  return (Number(bps) / 100).toFixed(2) + '%';
}

function rcFmtDeltaPp(bps) {
  if (bps === null || bps === undefined || !Number.isFinite(Number(bps))) return '—';
  const t = CRAFT_T();
  const val = Number(bps) / 100;
  return `${val > 0 ? '+' : ''}${val.toFixed(2)} ${t.rcPpUnit}`;
}

function rcEligibleMods(baseIdx, ilvl) {
  if (!rcCatalog || !Array.isArray(rcCatalog.mods)) return [];
  return rcCatalog.mods.filter(m =>
    Array.isArray(m.baseIndices)
    && m.baseIndices.includes(baseIdx)
    && Number(m.level || 0) <= Number(ilvl || 1));
}

function invalidateRcResult() {
  ++rcReqGen;
  cancelRcReq();
  rcEdited = true;
  rcLastResult = null;
  rcLastErr = '';
  paintRcResults();
}

function refreshRcMods(index) {
  const select = $('v1449Mod' + index);
  if (!select) return;
  const mods = rcEligibleMods(rcState['base' + index], rcState['ilvl' + index]);
  const field = 'mod' + index;
  if (!mods.some(m => m.index === rcState[field])) rcState[field] = (mods[index] || mods[0])?.index ?? -1;
  const choices = document.createDocumentFragment();
  for (const mod of mods) {
    const choice = document.createElement('option');
    choice.textContent = mod.label;
    choice.value = String(mod.index);
    choice.selected = mod.index === rcState[field];
    choices.append(choice);
  }
  select.replaceChildren(choices);
  if (rc318) paintRcExtras(index);
}

function paintRcExtras(index) {
  const host = $('v1449Extra' + index);
  if (!host) return;
  const {node, button} = window.bsUI;
  const mods = rcEligibleMods(rcState['base' + index], rcState['ilvl' + index]);
  const first = rcState['mod' + index];
  const chosen = mods.filter(m => m.index === first);
  const fits = m => !chosen.some(other => m.index === other.index || m.families.some(id => other.families.includes(id)))
    && chosen.filter(other => m.genType === other.genType).length < 3;
  for (const id of rcExtra[index]) {
    const m = mods.find(x => x.index === id);
    if (m && fits(m)) chosen.push(m);
  }
  rcExtra[index] = chosen.slice(1).map(m => m.index);
  host.replaceChildren();
  const update = () => { invalidateRcResult(); paintRcExtras(index); };
  for (const m of chosen.slice(1)) {
    const remove = button('×', 'btn-sm', () => {
      rcExtra[index] = rcExtra[index].filter(id => id !== m.index);
      update();
    });
    remove.setAttribute('aria-label', rcText('Удалить ', 'Remove ') + m.label);
    host.append(node('div', 'rc318-row', node('span', '', m.label), remove));
  }
  const available = mods.filter(fits);
  if (!available.length) return;
  const title = rcText('Добавить свойство', 'Add modifier');
  const add = node('select', '', new Option('+ ' + title, ''), ...available.map(m => new Option(m.label, String(m.index))));
  add.setAttribute('aria-label', title + ' · ' + (index + 1));
  add.onchange = () => { if (add.value) { rcExtra[index].push(Number(add.value)); update(); } };
  host.append(add);
}

function paintRc318() {
  const host = $('v1449Sentinel');
  if (!host) return;
  host.hidden = !rc318;
  $('v1449Region').hidden = rc318;
  $('v1449Reasons').hidden = rc318;
  $('v1449Swap').hidden = rc318;
  host.replaceChildren();
  if (!rc318) return;
  $('v1449RandNote').hidden = true;
  const {node} = window.bsUI;
  const r = rcLastResult;
  if (r?.mode !== '3.18') {
    host.append(node('p', 'muted', rcText('Выберите базы одного класса и до трёх префиксов и суффиксов на каждом предмете.',
      'Choose bases of the same class and up to three prefixes and three suffixes on each item.')));
    return;
  }
  const pct = value => Number(value.toFixed(2)).toLocaleString(lang) + '%';
  const title = node('div', 'rc318-title',
    window.bsSprites.frame('Art/2DItems/Currency/Sentinel/WeaponRecombinator', {kind: 'currency', size: 34}),
    node('strong', '', rcText('Уровень предмета ', 'Item level ') + r.level),
    node('span', 'muted', r.base0 === r.base1 ? r.base0 : r.base0 + ' / ' + r.base1 + ' · 50% / 50%'));
  const table = node('table', 'bsu-table');
  const row = (text, values) => node('tr', '', node('th', '', text), ...values.map(n => node('td', '', pct(n))));
  table.append(node('thead', '', node('tr', '', ...[rcText('Свойства в пуле', 'Affixes in pool'), 0, 1, 2, 3].map(v => node('th', '', v)))),
    node('tbody', '', row(rcText('Префиксы', 'Prefixes') + ' · ' + r.prefixPool, r.prefixes),
      row(rcText('Суффиксы', 'Suffixes') + ' · ' + r.suffixPool, r.suffixes)));
  host.append(title, node('div', 'bsu-table-card', table));
  if (r.familyConflict) host.append(node('p', 'ir-error', rcText(
    'Совпадают семейства. В результате останется не более одного свойства из каждого семейства.',
    'Families overlap. At most one modifier per family can survive.')));
  for (const affix of r.affixes) {
    const direction = (affix.canUpgrade ? ' ↑' : '') + (affix.canDowngrade ? ' ↓' : '');
    host.append(node('div', 'rc318-row', node('span', '', affix.item + ' · ' + affix.label),
      node('strong', '', 'T' + affix.tier + direction + ' · ' + pct(affix.chance))));
  }
  host.append(node('p', 'muted', rcText(
    'Таблица показывает оценку шанса получить от 0 до 3 свойств. Для каждого свойства указан шанс переноса до смены тира. Стрелки отмечают доступные соседние тиры.',
    'The table estimates the chance of retaining 0 to 3 affixes. Individual chances precede tier changes. Arrows indicate available adjacent tiers.')));
}

function readRcLevels() {
  for (const index of [0, 1]) {
    const level = $('v1449Ilvl' + index);
    if (!level || !level.reportValidity()) return false;
    if (rcState['ilvl' + index] !== level.valueAsNumber) {
      rcState['ilvl' + index] = level.valueAsNumber;
      refreshRcMods(index);
    }
  }
  return true;
}
function setRecombMode(isRecomb, opts = {}) {
  rcActiveMode = Boolean(isRecomb);
  const stdBtn = $('cSimModeStdBtn');
  const rcBtn = $('cSimModeRecombBtn');
  const stdPane = $('cSimStdPane');
  const rcPane = $('v1449Details');
  if (stdBtn) {
    stdBtn.classList.toggle('is-active', !rcActiveMode);
    stdBtn.setAttribute('aria-selected', String(!rcActiveMode));
  }
  if (rcBtn) {
    rcBtn.classList.toggle('is-active', rcActiveMode);
    rcBtn.setAttribute('aria-selected', String(rcActiveMode));
  }
  if (stdPane) stdPane.classList.toggle('hidden', rcActiveMode);
  if (rcPane) rcPane.classList.toggle('hidden', !rcActiveMode);
  if (opts.syncUrl && typeof window.setRecombinatorRouteActive === 'function') {
    window.setRecombinatorRouteActive(rcActiveMode);
  }
  if (rcActiveMode) {
    mountRecombCompare();
    if (!rcCatalog && !rcUnavailable) loadRecombCatalog();
  }
}

function paintRcAvailability() {
  const bodyEl = $('v1449Body');
  const compareBtn = $('v1449Compare');
  const swapBtn = $('v1449Swap');
  const errEl = $('v1449Error');
  const errTxt = $('v1449ErrorText');
  const retryBtn = $('v1449Retry');
  const hasErr = Boolean(rcLastErr);
  if (errEl) errEl.hidden = !hasErr;
  if (errTxt) errTxt.textContent = rcLastErr;
  if (retryBtn) retryBtn.hidden = !rcUnavailable;
  if (bodyEl) bodyEl.hidden = rcUnavailable;
  if (compareBtn) compareBtn.disabled = rcUnavailable;
  if (swapBtn) swapBtn.disabled = rcUnavailable;
}

function paintRcControls() {
  const host = $('v1449Controls');
  if (!host) return;
  const t = CRAFT_T();
  if (rcUnavailable || !rcCatalog || !Array.isArray(rcCatalog.bases) || rcCatalog.bases.length === 0) {
    host.replaceChildren();
    paintRcAvailability();
    return;
  }

  const bases = rcCatalog.bases;
  if (rcState.base0 < 0 || rcState.base0 >= bases.length) rcState.base0 = 0;
  if (rcState.base1 < 0 || rcState.base1 >= bases.length) rcState.base1 = 0;

  const mods0 = rcEligibleMods(rcState.base0, rcState.ilvl0);
  const mods1 = rcEligibleMods(rcState.base1, rcState.ilvl1);
  if (!mods0.some(m => m.index === rcState.mod0)) rcState.mod0 = mods0[0] ? mods0[0].index : -1;
  if (!mods1.some(m => m.index === rcState.mod1)) rcState.mod1 = mods1[1] ? mods1[1].index : (mods1[0] ? mods1[0].index : -1);

  function makeField(id, lblText, ctrlEl) {
    const wrap = document.createElement('div');
    wrap.className = 'bsu-field';
    const lbl = document.createElement('label');
    lbl.setAttribute('for', id);
    lbl.textContent = lblText;
    wrap.append(lbl, ctrlEl);
    return wrap;
  }

  function makeBaseSelect(id, curVal, onPick) {
    const sel = document.createElement('select');
    sel.id = id;
    for (const b of bases) {
      const opt = document.createElement('option');
      opt.value = String(b.index);
      opt.textContent = `${b.name} (${b.className})`;
      if (b.index === curVal) opt.selected = true;
      sel.append(opt);
    }
    sel.onchange = () => { onPick(Number(sel.value)); refreshRcMods(Number(id.slice(-1))); invalidateRcResult(); };
    return sel;
  }

  function makeIlvlInput(id, curVal, onChange) {
    const inp = document.createElement('input');
    inp.type = 'number';
    inp.id = id;
    inp.min = '1';
    inp.max = '100';
    inp.step = '1';
    inp.value = String(curVal);
    inp.required = true;
    inp.oninput = invalidateRcResult;
    inp.onchange = () => {
      invalidateRcResult();
      if (!inp.checkValidity()) return;
      onChange(inp.valueAsNumber);
      refreshRcMods(Number(id.slice(-1)));
    };
    return inp;
  }

  function makeModSelect(id, list, curVal, onChange) {
    const sel = document.createElement('select');
    sel.id = id;
    for (const m of list) {
      const opt = document.createElement('option');
      opt.value = String(m.index);
      opt.textContent = m.label;
      if (m.index === curVal) opt.selected = true;
      sel.append(opt);
    }
    sel.onchange = () => {
      onChange(Number(sel.value));
      if (rc318) paintRcExtras(Number(id.slice(-1)));
      invalidateRcResult();
    };
    return sel;
  }

  // Card 1: Source item pair (Item 1 | Item 2)
  const pairCard = document.createElement('div');
  pairCard.className = 'bsu-group-card';
  const pairHead = document.createElement('div');
  pairHead.className = 'bsu-group-head';
  const pairTitle = document.createElement('h3');
  pairTitle.className = 'bsu-group-title';
  pairTitle.textContent = t.rcItemPairTitle;
  pairHead.append(pairTitle);

  const pairGrid = document.createElement('div');
  pairGrid.className = 'bsu-recomb-grid';

  const pane0 = document.createElement('div');
  pane0.className = 'bsu-recomb-pane';
  const p0Title = document.createElement('strong');
  p0Title.textContent = t.rcBase0;
  pane0.append(
    p0Title,
    makeField('v1449Base0', t.rcBase0, makeBaseSelect('v1449Base0', rcState.base0, v => { rcState.base0 = v; })),
    makeField('v1449Ilvl0', `${t.rcIlvl} 1`, makeIlvlInput('v1449Ilvl0', rcState.ilvl0, v => { rcState.ilvl0 = v; })),
    makeField('v1449Mod0', t.rcMod0, makeModSelect('v1449Mod0', mods0, rcState.mod0, v => { rcState.mod0 = v; }))
  );

  const pane1 = document.createElement('div');
  pane1.className = 'bsu-recomb-pane';
  const p1Title = document.createElement('strong');
  p1Title.textContent = t.rcBase1;
  pane1.append(
    p1Title,
    makeField('v1449Base1', t.rcBase1, makeBaseSelect('v1449Base1', rcState.base1, v => { rcState.base1 = v; })),
    makeField('v1449Ilvl1', `${t.rcIlvl} 2`, makeIlvlInput('v1449Ilvl1', rcState.ilvl1, v => { rcState.ilvl1 = v; })),
    makeField('v1449Mod1', t.rcMod1, makeModSelect('v1449Mod1', mods1, rcState.mod1, v => { rcState.mod1 = v; }))
  );

  pairGrid.append(pane0, pane1);
  pairCard.append(pairHead, pairGrid);
  if (rc318) {
    host.replaceChildren(pairCard);
    [pane0, pane1].forEach((pane, i) => {
      pane.append(Object.assign(window.bsUI.node('div', 'bsu-field'), {id: 'v1449Extra' + i}));
      paintRcExtras(i);
    });
    paintRcAvailability();
    return;
  }

  // Card 2: Options A and B side-by-side
  const optsCard = document.createElement('div');
  optsCard.className = 'bsu-group-card';
  const optsHead = document.createElement('div');
  optsHead.className = 'bsu-group-head';
  const optsTitle = document.createElement('h3');
  optsTitle.className = 'bsu-group-title';
  optsTitle.textContent = t.rcOptionsTitle;
  optsHead.append(optsTitle);

  const optsGrid = document.createElement('div');
  optsGrid.className = 'bsu-recomb-grid';

  function makeSidePane(prefix, sideTitle, modeVal, onMode, use0, onUse0, use1, onUse1) {
    const pane = document.createElement('div');
    pane.className = 'bsu-recomb-pane';
    const heading = document.createElement('strong');
    heading.textContent = sideTitle;

    const mSel = document.createElement('select');
    mSel.id = prefix + 'Mode';
    const opP = document.createElement('option'); opP.value = 'predictable'; opP.textContent = t.rcPred; opP.selected = modeVal === 'predictable';
    const opU = document.createElement('option'); opU.value = 'unpredictable'; opU.textContent = t.rcRand; opU.selected = modeVal === 'unpredictable';
    mSel.append(opP, opU);
    mSel.onchange = () => {
      onMode(mSel.value);
      c0.disabled = c1.disabled = mSel.value !== 'predictable';
      invalidateRcResult();
    };

    const checks = document.createElement('div');
    checks.className = 'bsu-inline-group';

    const c0Wrap = document.createElement('label');
    c0Wrap.className = 'bsu-toggle-pill';
    const c0 = document.createElement('input'); c0.type = 'checkbox'; c0.className = 'bs-toggle'; c0.id = prefix + 'Use0'; c0.checked = use0; c0.disabled = modeVal !== 'predictable';
    c0.onchange = () => { onUse0(c0.checked); invalidateRcResult(); };
    const c0T = document.createElement('span'); c0T.textContent = t.rcUse0;
    c0Wrap.append(c0, c0T);

    const c1Wrap = document.createElement('label');
    c1Wrap.className = 'bsu-toggle-pill';
    const c1 = document.createElement('input'); c1.type = 'checkbox'; c1.className = 'bs-toggle'; c1.id = prefix + 'Use1'; c1.checked = use1; c1.disabled = modeVal !== 'predictable';
    c1.onchange = () => { onUse1(c1.checked); invalidateRcResult(); };
    const c1T = document.createElement('span'); c1T.textContent = t.rcUse1;
    c1Wrap.append(c1, c1T);

    checks.append(c0Wrap, c1Wrap);
    pane.append(heading, makeField(prefix + 'Mode', sideTitle, mSel), checks);
    return pane;
  }

  optsGrid.append(
    makeSidePane('v1449A', t.rcModeA, rcState.modeA, v => { rcState.modeA = v; }, rcState.aUse0, v => { rcState.aUse0 = v; }, rcState.aUse1, v => { rcState.aUse1 = v; }),
    makeSidePane('v1449B', t.rcModeB, rcState.modeB, v => { rcState.modeB = v; }, rcState.bUse0, v => { rcState.bUse0 = v; }, rcState.bUse1, v => { rcState.bUse1 = v; })
  );
  optsCard.append(optsHead, optsGrid);

  host.replaceChildren(pairCard, optsCard);
  paintRcAvailability();
}

function paintRcResults() {
  const t = CRAFT_T();
  paintRcAvailability();
  paintRc318();
  if (rcUnavailable || rc318) return;

  const set = (id, v) => { const el = $(id); if (el) el.textContent = v; };
  const hasRandomMode = rcState.modeA === 'unpredictable' || rcState.modeB === 'unpredictable';

  if (!rcLastResult || !Array.isArray(rcLastResult.rows) || rcLastResult.rows.length < 2) {
    set('v1449GoldA', '—'); set('v1449GoldB', '—'); set('v1449GoldDelta', '—');
    set('v1449DustA', '—'); set('v1449DustB', '—'); set('v1449DustDelta', '—');
    set('v1449ChanceA', '—'); set('v1449ChanceB', '—'); set('v1449ChanceDelta', '—');
    set('v1449Reasons', rcEdited ? (lang === 'ru' ? 'Параметры изменены. Сравните ещё раз.' : 'Inputs changed. Compare again.') : '');
    if ($('v1449RandNote')) $('v1449RandNote').hidden = !hasRandomMode;
    return;
  }

  const a = rcLastResult.rows[0];
  const b = rcLastResult.rows[1];
  const d = rcLastResult.delta || {};

  set('v1449GoldA', a.gold === null || a.gold === undefined ? '—' : `${rcFmtInt(a.gold)} ${t.rcGoldUnit}`);
  set('v1449GoldB', b.gold === null || b.gold === undefined ? '—' : `${rcFmtInt(b.gold)} ${t.rcGoldUnit}`);
  set('v1449GoldDelta', d.gold === null || d.gold === undefined ? '—' : `${rcSignedInt(d.gold)} ${t.rcGoldUnit}`);

  set('v1449DustA', a.dust === null || a.dust === undefined ? '—' : `${rcFmtInt(a.dust)} ${t.rcDustUnit}`);
  set('v1449DustB', b.dust === null || b.dust === undefined ? '—' : `${rcFmtInt(b.dust)} ${t.rcDustUnit}`);
  set('v1449DustDelta', d.dust === null || d.dust === undefined ? '—' : `${rcSignedInt(d.dust)} ${t.rcDustUnit}`);

  set('v1449ChanceA', rcFmtPct(a.chanceBps));
  set('v1449ChanceB', rcFmtPct(b.chanceBps));
  set('v1449ChanceDelta', rcFmtDeltaPp(d.chanceBps));

  const showRandNote = hasRandomMode || a.chanceBps === null || b.chanceBps === null;
  if ($('v1449RandNote')) $('v1449RandNote').hidden = !showRandNote;

  const notes = [];
  if (a.reason) notes.push(`A: ${a.reason}`);
  if (b.reason) notes.push(`B: ${b.reason}`);
  set('v1449Reasons', notes.join(' · '));
}

function applyLangRecombCompare() {
  const t = CRAFT_T();
  const set = (id, v) => { const el = $(id); if (el) el.textContent = v; };
  set('cSimModeStdBtn', t.simModeStd);
  set('cSimModeRecombBtn', t.simModeRecomb);
  $('v1449Era')?.setAttribute('aria-label', rcText('Правила рекомбинации', 'Recombination rules'));
  set('v1449Title', rc318 ? rcText('Рекомбинация Sentinel 3.18', 'Sentinel 3.18 recombination') : t.rcTitle);
  set('v1449Desc', rc318 ? rcText('Уровень — среднее с округлением вниз. Расчёт не расходует предметы и не использует станцию Settlers.',
    'Item level is the average rounded down. This preview consumes no items and runs independently of Settlers.') : t.rcDesc);
  set('v1449ReadOnly', t.rcReadOnly);
  set('v1449Swap', t.rcSwap);
  set('v1449Compare', rc318 ? rcText('Рассчитать', 'Calculate') : t.rcCompare);
  set('v1449Retry', t.rcRetry);
  set('v1449ThMetric', t.rcMetric);
  set('v1449Gold', t.rcGold);
  set('v1449Dust', t.rcDust);
  set('v1449Chance', t.rcChance);
  set('v1449RandNoteText', t.rcRandomDashNote);
  if ($('v1449Region')) $('v1449Region').setAttribute('aria-label', t.rcRegion);
  if (rcUnavailable) rcLastErr = t.rcUnavailable;
  if (rcCatalog && rcCatalogLanguage !== lang) {
    rcCatalog = null;
    invalidateRcResult();
    if (rcActiveMode) loadRecombCatalog();
  }
  paintRcControls();
  paintRcResults();
}

async function loadRecombCatalog() {
  if (typeof apiRequest !== 'function') return false;
  const sig = makeRcSignal();
  const myGen = ++rcReqGen;
  const language = lang;
  const res = await apiRequest(`/api/v14/recombinator/catalog?lang=${lang === 'en' ? 'en' : 'ru'}${rc318 ? '&mode=3.18' : ''}`, { signal: sig, cache: 'no-store' });
  if (myGen !== rcReqGen || sig?.aborted) return false;
  if (language !== lang) return loadRecombCatalog();
  if (!res || !res.ok || !res.data || res.data.ok === false || !res.data.available) {
    rcCatalog = null;
    rcLastResult = null;
    rcUnavailable = true;
    rcLastErr = CRAFT_T().rcUnavailable;
    paintRcControls();
    paintRcResults();
    return false;
  }
  rcCatalog = res.data;
  rcCatalogLanguage = lang;
  rcCatalogRev = res.data.revision;
  rcUnavailable = false;
  rcLastErr = '';
  paintRcControls();
  paintRcResults();
  return true;
}

function buildRcOptionQuery(mode, use0, use1) {
  if (mode === 'unpredictable') return 'u:';
  const parts = [];
  if (use0 && rcState.mod0 >= 0) parts.push('0.0');
  if (use1 && rcState.mod1 >= 0) parts.push('1.0');
  return 'p:' + parts.join(',');
}

async function runRecombCompare() {
  if (typeof apiRequest !== 'function') return;
  if (!rcCatalog) {
    const ok = await loadRecombCatalog();
    if (!ok) return;
  }
  if (!readRcLevels()) return;
  rcEdited = false;
  const t = CRAFT_T();
  const sig = makeRcSignal();
  const myGen = ++rcReqGen;
  const modList = i => [rcState['mod' + i], ...(rc318 ? rcExtra[i] : [])].filter(id => id >= 0).join('.');
  const m0 = modList(0), m1 = modList(1);
  const pair = `${rcState.base0}:${rcState.ilvl0}:${m0}|${rcState.base1}:${rcState.ilvl1}:${m1}`;
  const a = buildRcOptionQuery(rcState.modeA, rcState.aUse0, rcState.aUse1);
  const b = buildRcOptionQuery(rcState.modeB, rcState.bUse0, rcState.bUse1);
  const qs = new URLSearchParams({ pair, ...(rc318 ? {mode: '3.18'} : {a, b}), lang: lang === 'en' ? 'en' : 'ru' });
  if (rcCatalogRev !== null && rcCatalogRev !== undefined) qs.set('rev', String(rcCatalogRev));
  const res = await apiRequest('/api/v14/recombinator?' + qs.toString(), { signal: sig });
  if (myGen !== rcReqGen || sig?.aborted) return;
  if (!res || !res.ok || !res.data || res.data.ok === false) {
    rcLastResult = null;
    if (res?.status === 503) {
      rcUnavailable = true;
      rcLastErr = t.rcUnavailable;
      paintRcControls();
      paintRcResults();
      return;
    }
    rcUnavailable = false;
    rcLastErr = res?.status === 409 ? t.rcConflict : (res?.data?.error || res?.message || t.rcError);
    paintRcResults();
    return;
  }
  rcUnavailable = false;
  rcLastErr = '';
  rcLastResult = res.data;
  paintRcResults();
}

function mountRecombCompare() {
  if (!$('v1449Details')) return;
  if (!rcMounted) {
    rcMounted = true;
    $('v1449Era').onchange = event => {
      rc318 = event.target.value === '3.18';
      rcCatalog = null;
      rcCatalogRev = null;
      rcUnavailable = false;
      rcState.base0 = rcState.base1 = 0;
      rcState.mod0 = rcState.mod1 = -1;
      rcExtra[0] = [];
      rcExtra[1] = [];
      invalidateRcResult();
      applyLangRecombCompare();
      loadRecombCatalog();
    };
    const stdBtn = $('cSimModeStdBtn');
    const rcBtn = $('cSimModeRecombBtn');
    if (stdBtn) stdBtn.onclick = () => setRecombMode(false, { syncUrl: true });
    if (rcBtn) rcBtn.onclick = () => setRecombMode(true, { syncUrl: true });
    const compareBtn = $('v1449Compare');
    if (compareBtn) compareBtn.onclick = () => runRecombCompare();
    const retryBtn = $('v1449Retry');
    if (retryBtn) retryBtn.onclick = () => { rcUnavailable = false; loadRecombCatalog(); };
    const swapBtn = $('v1449Swap');
    if (swapBtn) {
      swapBtn.onclick = () => {
      if (!readRcLevels()) return;
      const recompute = !!rcLastResult;
      invalidateRcResult();
        const tmpMode = rcState.modeA, tmp0 = rcState.aUse0, tmp1 = rcState.aUse1;
        rcState.modeA = rcState.modeB; rcState.aUse0 = rcState.bUse0; rcState.aUse1 = rcState.bUse1;
        rcState.modeB = tmpMode; rcState.bUse0 = tmp0; rcState.bUse1 = tmp1;
        paintRcControls();
      if (recompute) runRecombCompare();
      };
    }
  }
  applyLangRecombCompare();
}

window.v14Recombinator = {
  mount: mountRecombCompare,
  setMode: setRecombMode,
  compare: runRecombCompare,
  loadCatalog: loadRecombCatalog,
  getState: () => ({ mounted: rcMounted, active: rcActiveMode, unavailable: rcUnavailable, catalog: rcCatalog, state: { ...rcState }, result: rcLastResult, error: rcLastErr }),
};
})();
