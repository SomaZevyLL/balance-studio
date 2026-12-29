// Balance Studio V14-18 League Calculations & Rewards Hub tab & v14.encounters bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_ENCOUNTERS_I18N = {
  ru: {
    btn: 'Расчёты лиг',
    title: 'Расчёты лиг',
    desc: 'Точные формулы затрат, наград и таймеров для 15 лиг с общим черновиком и живым прогнозом.',
    main: 'Лига',
    second: 'Параметры лиги',
    more: 'Бонусы и все лиги',
    quota: 'Бонус за квоту порта',
    curio: 'Витрина · минимум / замена',
    on: 'Включить',
    preset: 'Пресеты ▾',
    presetsTitle: 'Пресеты расчётов лиг',
    presetDefault: 'Исходный (сбросить черновик)',
    presetLowerCosts: 'Дешевле (башни и повтор 90%)',
    allValues: 'Все лиги · 45 расчётов',
    allValuesDesc: 'Поиск, фильтр по лиге и переход к любой из 15 карточек с сохранением фильтра и страницы.',
    search: 'Поиск лиги или формулы…',
    category: 'Фильтр по лиге',
    allCategories: 'Все лиги',
    changedOnly: 'Только изменённые',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    baseNote: '100% = исходное',
    atMost: 'Не больше',
    atMostPh: 'Без потолка',
    readOnlyTag: 'Только чтение',
    readOnlyHint: 'Этот расчёт доступен только для просмотра и не изменяется.',
    changedChip: (lgCnt, totalCnt) => `В лиге: ${lgCnt} · всего: ${totalCnt}`,
    depthStartLbl: 'Порог глубины',
    depthScaleLbl: 'Наклон после порога',
    depthHint: 'До выбранной глубины действует штатный расчёт; глубже меняется только наклон без скачка, итог ограничен общим пределом предметов.',
    heistHint: 'Масштабируется только шаг прироста тревоги и шаг отсчёта; накопленная тревога и остаток времени не перемножаются.',
    legionHint: 'Итоговая длительность домена Легиона не опускается ниже 30 с.',
    incursionHint: 'Изменяется только прибавка времени за убийство монстров.',
    settlersDustHint: 'Изменяется только добавка к множителю сверх 1,0; при отсутствии пыли множитель остаётся 1,0.',
    quotaEnable: 'Включить бонус за квоту порта',
    quotaPort: 'Порт назначения',
    quotaPortNone: '— Выберите порт —',
    quotaItem: 'Валюта бонуса',
    quotaItemNone: '— Не выбрано —',
    quotaCount: 'Количество в стопке',
    quotaHint: 'При завершении квоты выбранного порта добавляется одна проверенная стопка валюты в результат этой доставки без внешних выдач.',
    curioEnable: 'Включить правило витрин Grand Heist',
    curioMode: 'Режим витрины',
    curioModeMin: 'Минимум стопки',
    curioModeReplace: 'Замена на валюту',
    curioItem: 'Валюта витрины',
    curioItemAny: 'Любая разрешённая валюта',
    curioItemNone: '— Не выбрано —',
    curioCount: 'Размер стопки',
    curioHint: 'Меняет только совместимые предложения валюты до сохранения витрины; несовместимые витрины и уже сохранённые награды не затрагиваются, число витрин не меняется.',
    maxStackHint: n => `Максимум в стопке: ${n}`,
    openLeagueCardBtn: 'Открыть лигу',
    thLeague: 'Лига',
    thName: 'Название',
    thValue: 'Значение',
    thAction: 'Действие',
    resultsRegion: 'Все 45 расчётов лиг',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка расчётов лиг…',
    errLoad: 'Не удалось загрузить расчёты лиг.',
    errSave: 'Не удалось сохранить расчёты лиг.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите данные и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    errDepthStart: 'Порог глубины должен быть целым числом от 2 до 10000.',
    errDepthScale: 'Наклон должен быть целым числом от 50 до 150.',
    errQuotaPort: 'Выберите порт назначения для включённого бонуса квоты.',
    errQuotaItem: 'Выберите валюту из списка для бонуса квоты.',
    errQuotaCount: max => `Количество должно быть целым числом от 1 до ${max}.`,
    errCurioItem: 'Выберите валюту для режима замены витрины.',
    errCurioCount: max => `Размер стопки должен быть целым числом от 1 до ${max}.`,
    savedToast: 'Расчёты лиг сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
    previewTitle: 'Живой пример расчёта',
    previewBaseNote: 'Показан эффект текущей лиги',
    previewOffNote: 'Переключатель выключен — показан эффект черновика после включения.',
    prevAlertOut: (cur, delta, res) => `Тревога: ${cur} + шаг ${delta} → ${res} (накопленное не масштабируется)`,
    prevLockOut: (s1, s10) => `Отсчёт с 20 с: 1 шаг × 1 с → ${s1} с · 10 шагов × 0,1 с → ${s10} с`,
    prevDelveOut: (s, bm, atS, ap, a100) => `Глубина ${s - 1}: ${bm}% · порог ${s}: ${atS}% · ${s + 1}: ${ap}% · ${s + 100}: ${a100}%`,
    prevDustOut: (d1, d2) => `Без пыли (1,0) → ${d1} · с пылью (2,0) → ${d2}`,
    prevLegionOut: (t135, t40) => `135 с → ${t135} с · 40 с → ${t40} с (минимум 30 с)`,
    prevBudgetOk: (lbl, cost, bal) => `${lbl}: цена ${cost} · хватает (остаток ${bal - cost})`,
    prevBudgetShort: (lbl, cost, bal, def) => `${lbl}: цена ${cost} · не хватает ${def} (остаток ${bal})`,
    prevBudgetCap: (lbl, cost, cap) => `${lbl}: цена ${cost} превышает предел ${cap}`,
    prevSampleLine: (lbl, before, after) => `${lbl}: ${before} → ${after}`,
    prevQuotaOn: (port, cnt, item) => `Бонус квоты (${port}): +1 стопка (${cnt}× ${item})`,
    prevQuotaOff: 'Бонус за квоту порта выключен.',
    prevCurioMin: (cnt, item) => `Витрина (минимум): поднять подходящую стопку до ${cnt} (${item})`,
    prevCurioRep: (cnt, item) => `Витрина (замена): ${cnt}× ${item} для совместимых витрин валюты`,
    prevCurioOff: 'Правило витрин Grand Heist выключено.',
    lg_heist: 'Кража',
    lg_ritual: 'Ритуал',
    lg_expedition: 'Экспедиция',
    lg_blight: 'Скверна',
    lg_harvest: 'Жатва',
    lg_delve: 'Спуск',
    lg_abyss: 'Бездна',
    lg_delirium: 'Делирий',
    lg_ultimatum: 'Ультиматум',
    lg_betrayal: 'Предательство',
    lg_beyond: 'Потусторонние',
    lg_torment: 'Мучения',
    lg_incursion: 'Вмешательство',
    lg_legion: 'Легион',
    lg_settlers: 'Поселенцы',
    r_heistReveal: 'Раскрытие',
    r_heistMod: 'Сила свойств',
    r_heistAlert: 'Прирост тревоги',
    r_heistLock: 'Длительность отсчёта',
    r_ritualRadius: 'Радиус алтаря',
    r_ritualDeferCost: 'Цена отсрочки',
    r_ritualDeferDisc: 'Скидка',
    r_ritualRerolls: 'Число повторов',
    r_ritualRerollCost: 'Цена повтора',
    r_ritualTribute: 'Дань',
    r_expBlast: 'Радиус взрыва',
    r_expFuse: 'Запал',
    r_expRange: 'Дальность установки',
    r_blightCost: 'Цена башни',
    r_blightDmg: 'Урон башни',
    r_blightAura: 'Усиление ауры',
    r_harvLife: 'Жизненная сила',
    r_harvBlossom: 'Цветение',
    r_harvXp: 'Опыт рощи',
    r_harvTier: 'Семена высокого уровня',
    r_delvePack: 'Размер группы',
    r_delveFinale: 'Волны финала',
    r_delveDark: 'Урон тьмы',
    r_delveFlare: 'Длительность факела',
    r_delveLight: 'Радиус света',
    r_delveDyn: 'Динамит',
    r_delveDepth: 'Спуск · порог и наклон',
    r_abyssChance: 'Шанс бездны',
    r_abyssCount: 'Число разломов',
    r_delirSplint: 'Осколки',
    r_delirFog: 'Глубина тумана',
    r_delirMon: 'Глубина монстров',
    r_ultLife: 'Здоровье алтаря',
    r_ultRadius: 'Радиус захвата',
    r_ultSurv: 'Выживание',
    r_ultExt: 'Целей',
    r_betrRank: 'Ранг после освобождения',
    r_beyBoss: 'Шанс босса',
    r_beyMerge: 'Радиус слияния',
    r_beyPortal: 'Шанс портала',
    r_tormTaper: 'Ослабление духа',
    r_tormTouch: 'Урон от касания',
    r_incKill: 'Вмешательство · секунды за убийство',
    r_legDomain: 'Домен Легиона · минимум 30 с',
    r_setDust: 'Поселенцы · добавка от пыли',
  },
  en: {
    btn: 'League calculations',
    title: 'League calculations',
    desc: 'Fine-tuned cost, reward, and timer formulas across 15 leagues with a shared draft and live forecast.',
    main: 'League',
    second: 'League parameters',
    more: 'Bonuses and all leagues',
    quota: 'Port quota bonus',
    curio: 'Curio · minimum / replacement',
    on: 'Enable',
    preset: 'Presets ▾',
    presetsTitle: 'League calculation presets',
    presetDefault: 'Default (reset draft)',
    presetLowerCosts: 'Lower costs (towers & reroll 90%)',
    allValues: 'All leagues · 45 calculations',
    allValuesDesc: 'Search, filter by league, and jump to any of the 15 cards while keeping your filter and page.',
    search: 'Search league or formula…',
    category: 'League filter',
    allCategories: 'All leagues',
    changedOnly: 'Changed only',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    baseNote: '100% = original',
    atMost: 'At most',
    atMostPh: 'No cap',
    readOnlyTag: 'Read only',
    readOnlyHint: 'This calculation is read-only and cannot be modified.',
    changedChip: (lgCnt, totalCnt) => `In league: ${lgCnt} · total: ${totalCnt}`,
    depthStartLbl: 'Breakpoint depth',
    depthScaleLbl: 'Slope after breakpoint',
    depthHint: 'Uses original scaling up to breakpoint depth; deeper nodes scale only the slope with no jump and remain bounded by the item cap.',
    heistHint: 'Scales only the alert gain step and lockdown tick step; accumulated alert and remaining timer are never multiplied.',
    legionHint: 'Effective Legion Domain timer never drops below 30 s.',
    incursionHint: 'Scales only the seconds added per monster kill.',
    settlersDustHint: 'Scales only the bonus multiplier above 1.0; without dust the multiplier remains 1.0.',
    quotaEnable: 'Enable port quota bonus',
    quotaPort: 'Destination port',
    quotaPortNone: '— Select port —',
    quotaItem: 'Bonus currency',
    quotaItemNone: '— Not selected —',
    quotaCount: 'Stack size',
    quotaHint: 'When a shipment completes the selected port quota, adds one verified currency stack to that shipment result with no external grants.',
    curioEnable: 'Enable Grand Heist curio rule',
    curioMode: 'Curio mode',
    curioModeMin: 'Stack minimum',
    curioModeReplace: 'Replace with currency',
    curioItem: 'Curio currency',
    curioItemAny: 'Any allowed currency',
    curioItemNone: '— Not selected —',
    curioCount: 'Stack size',
    curioHint: 'Adjusts only compatible currency offers before saving display cases; incompatible curios and saved rewards stay untouched and case count never changes.',
    maxStackHint: n => `Max stack: ${n}`,
    openLeagueCardBtn: 'Open league',
    thLeague: 'League',
    thName: 'Name',
    thValue: 'Value',
    thAction: 'Action',
    resultsRegion: 'All 45 league calculations',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading league calculations…',
    errLoad: 'Could not load league calculations.',
    errSave: 'Could not save league calculations.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    errDepthStart: 'Breakpoint depth must be a whole number from 2 to 10000.',
    errDepthScale: 'Slope must be a whole number from 50 to 150.',
    errQuotaPort: 'Select a destination port when port quota bonus is enabled.',
    errQuotaItem: 'Select an allowed currency for the port quota bonus.',
    errQuotaCount: max => `Stack size must be a whole number from 1 to ${max}.`,
    errCurioItem: 'Select an allowed currency for curio replacement mode.',
    errCurioCount: max => `Stack size must be a whole number from 1 to ${max}.`,
    savedToast: 'League calculations saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
    previewTitle: 'Live calculation example',
    previewBaseNote: 'Showing active league effect',
    previewOffNote: 'Master toggle is off — showing draft effect once enabled.',
    prevAlertOut: (cur, delta, res) => `Alert: ${cur} + step ${delta} → ${res} (accumulated alert stays unscaled)`,
    prevLockOut: (s1, s10) => `Lockdown from 20 s: 1 step × 1 s → ${s1} s · 10 steps × 0.1 s → ${s10} s`,
    prevDelveOut: (s, bm, atS, ap, a100) => `Depth ${s - 1}: ${bm}% · breakpoint ${s}: ${atS}% · ${s + 1}: ${ap}% · ${s + 100}: ${a100}%`,
    prevDustOut: (d1, d2) => `No dust (1.0) → ${d1} · with dust (2.0) → ${d2}`,
    prevLegionOut: (t135, t40) => `135 s → ${t135} s · 40 s → ${t40} s (minimum 30 s)`,
    prevBudgetOk: (lbl, cost, bal) => `${lbl}: cost ${cost} · affordable (balance left ${bal - cost})`,
    prevBudgetShort: (lbl, cost, bal, def) => `${lbl}: cost ${cost} · short by ${def} (balance ${bal})`,
    prevBudgetCap: (lbl, cost, cap) => `${lbl}: cost ${cost} exceeds capacity ${cap}`,
    prevSampleLine: (lbl, before, after) => `${lbl}: ${before} → ${after}`,
    prevQuotaOn: (port, cnt, item) => `Quota bonus (${port}): +1 stack (${cnt}x ${item})`,
    prevQuotaOff: 'Port quota bonus is disabled.',
    prevCurioMin: (cnt, item) => `Curio (minimum): raise matching stack to ${cnt} (${item})`,
    prevCurioRep: (cnt, item) => `Curio (replace): ${cnt}x ${item} for compatible currency curios`,
    prevCurioOff: 'Grand Heist curio rule is disabled.',
    lg_heist: 'Heist',
    lg_ritual: 'Ritual',
    lg_expedition: 'Expedition',
    lg_blight: 'Blight',
    lg_harvest: 'Harvest',
    lg_delve: 'Delve',
    lg_abyss: 'Abyss',
    lg_delirium: 'Delirium',
    lg_ultimatum: 'Ultimatum',
    lg_betrayal: 'Betrayal',
    lg_beyond: 'Beyond',
    lg_torment: 'Torment',
    lg_incursion: 'Incursion',
    lg_legion: 'Legion',
    lg_settlers: 'Settlers',
    r_heistReveal: 'Reveal cost',
    r_heistMod: 'Modifier effect',
    r_heistAlert: 'Alert gain',
    r_heistLock: 'Lockdown duration',
    r_ritualRadius: 'Altar radius',
    r_ritualDeferCost: 'Deferral cost',
    r_ritualDeferDisc: 'Discount',
    r_ritualRerolls: 'Rerolls',
    r_ritualRerollCost: 'Reroll cost',
    r_ritualTribute: 'Tribute',
    r_expBlast: 'Blast radius',
    r_expFuse: 'Fuse',
    r_expRange: 'Placement range',
    r_blightCost: 'Tower cost',
    r_blightDmg: 'Tower damage',
    r_blightAura: 'Aura bonus',
    r_harvLife: 'Lifeforce',
    r_harvBlossom: 'Blossom chance',
    r_harvXp: 'Grove experience',
    r_harvTier: 'Seed tier chance',
    r_delvePack: 'Pack size',
    r_delveFinale: 'Final waves',
    r_delveDark: 'Darkness damage',
    r_delveFlare: 'Flare duration',
    r_delveLight: 'Light radius',
    r_delveDyn: 'Dynamite',
    r_delveDepth: 'Delve breakpoint and slope',
    r_abyssChance: 'Abyss chance',
    r_abyssCount: 'Abyss count',
    r_delirSplint: 'Splinters',
    r_delirFog: 'Fog depth',
    r_delirMon: 'Monster depth',
    r_ultLife: 'Altar life',
    r_ultRadius: 'Capture radius',
    r_ultSurv: 'Survival time',
    r_ultExt: 'Targets',
    r_betrRank: 'Rank after release',
    r_beyBoss: 'Boss chance',
    r_beyMerge: 'Merge radius',
    r_beyPortal: 'Portal chance',
    r_tormTaper: 'Spirit taper',
    r_tormTouch: 'Touch damage',
    r_incKill: 'Incursion seconds per kill',
    r_legDomain: 'Legion Domain · minimum 30 s',
    r_setDust: 'Settlers dust bonus',
  }
};

const v14Encounters = (() => {
  const DOMAIN = 'v14.encounters';
  const ORIGIN = 'v14-encounters';
  const API_URL = '/api/v14/encounters';
  const PAGE_SIZE = 12;

  const LEAGUES = [
    'heist', 'ritual', 'expedition', 'blight', 'harvest',
    'delve', 'abyss', 'delirium', 'ultimatum', 'betrayal',
    'beyond', 'torment', 'incursion', 'legion', 'settlers',
  ];
  const LEAGUE_SET = new Set(LEAGUES);

  const DEFAULT_PORTS = [
    { id: 'RibenFell', nameRu: 'Рибен-Фелл', nameEn: 'Riben Fell', isKarui: false },
    { id: 'NgakanuIsland', nameRu: 'Нгакану', nameEn: 'Ngakanu', isKarui: true },
    { id: 'Pondium', nameRu: 'Пондиум', nameEn: 'Pondium', isKarui: false },
    { id: 'TeOnui', nameRu: 'Те-Онуи', nameEn: 'Te Onui', isKarui: true },
    { id: 'Kalguuran', nameRu: 'Калгуур', nameEn: 'Kalguur', isKarui: false },
    { id: 'MotiAro', nameRu: 'Моти-Аро', nameEn: 'Moti Aro', isKarui: true },
  ];

  const ROWS = [
    { id: 'heist_reveal_marker_cost', league: 'heist', i18n: 'r_heistReveal', mode: 'I1', min: 50, max: 150, base: 100, sample: 1200 },
    { id: 'heist_modifier_scaled_value', league: 'heist', i18n: 'r_heistMod', mode: 'P', min: 50, max: 150, base: 100, sample: 100 },
    { id: 'wave18_heist_alert_clamp_live', league: 'heist', i18n: 'r_heistAlert', mode: 'Alert', min: 50, max: 150, base: 100, sample: 0.1 },
    { id: 'wave18_heist_lockdown_tick_live', league: 'heist', i18n: 'r_heistLock', mode: 'Lock', min: 25, max: 300, base: 100, sample: 20 },
    { id: 'ritual_altar_radius_cells', league: 'ritual', i18n: 'r_ritualRadius', mode: 'I1', min: 50, max: 150, base: 100, sample: 87 },
    { id: 'wave18_ritual_defer_cost_live', league: 'ritual', i18n: 'r_ritualDeferCost', mode: 'I', min: 50, max: 150, base: 100, sample: 450 },
    { id: 'wave18_ritual_defer_discount', league: 'ritual', i18n: 'r_ritualDeferDisc', mode: 'I1', min: 50, max: 150, base: 100, sample: 300 },
    { id: 'wave18_ritual_max_rerolls', league: 'ritual', i18n: 'r_ritualRerolls', mode: 'L', min: 1, max: 20, base: null, sample: 3 },
    { id: 'wave18_ritual_reroll_cost_live', league: 'ritual', i18n: 'r_ritualRerollCost', mode: 'I', min: 50, max: 150, base: 100, sample: 2000 },
    { id: 'wave18_ritual_tribute_of', league: 'ritual', i18n: 'r_ritualTribute', mode: 'I', min: 50, max: 150, base: 100, sample: 250 },
    { id: 'wave18_expedition_blast_radius_live', league: 'expedition', i18n: 'r_expBlast', mode: 'C255', min: 50, max: 150, base: 100, sample: 60 },
    { id: 'wave18_expedition_fuse_scale', league: 'expedition', i18n: 'r_expFuse', mode: 'D4', min: 50, max: 150, base: 100, sample: 1.0 },
    { id: 'wave18_expedition_place_range_live', league: 'expedition', i18n: 'r_expRange', mode: 'P', min: 50, max: 150, base: 100, sample: 80 },
    { id: 'wave18_blight_tower_cost_live', league: 'blight', i18n: 'r_blightCost', mode: 'I', min: 50, max: 150, base: 100, sample: 150 },
    { id: 'wave18_blight_tower_more_mult', league: 'blight', i18n: 'r_blightDmg', mode: 'P', min: 50, max: 150, base: 100, sample: 1.0 },
    { id: 'blight_empower_aura_bonus', league: 'blight', i18n: 'r_blightAura', mode: 'P', min: 50, max: 150, base: 100, sample: 25 },
    { id: 'wave18_harvest_lifeforce_roll', league: 'harvest', i18n: 'r_harvLife', mode: 'I', min: 50, max: 150, base: 100, sample: 80 },
    { id: 'harvest_blossom_drop_chance', league: 'harvest', i18n: 'r_harvBlossom', mode: 'C1', min: 50, max: 150, base: 100, sample: 0.2 },
    { id: 'harvest_grove_xp_scaled', league: 'harvest', i18n: 'r_harvXp', mode: 'I', min: 50, max: 150, base: 100, sample: 1000 },
    { id: 'harvest_tier_seed_chance', league: 'harvest', i18n: 'r_harvTier', mode: 'C1', min: 50, max: 150, base: 100, sample: 0.15 },
    { id: 'wave18_delve_pack_mult_live', league: 'delve', i18n: 'r_delvePack', mode: 'P', min: 50, max: 150, base: 100, sample: 1.5 },
    { id: 'wave18_delve_rail_finale_waves', league: 'delve', i18n: 'r_delveFinale', mode: 'R', min: null, max: null, base: null, sample: 4 },
    { id: 'delve_darkness_dps', league: 'delve', i18n: 'r_delveDark', mode: 'P', min: 50, max: 150, base: 100, sample: 100 },
    { id: 'delve_flare_duration_sec', league: 'delve', i18n: 'r_delveFlare', mode: 'T', min: 25, max: 300, base: 100, sample: 12 },
    { id: 'delve_light_radius', league: 'delve', i18n: 'r_delveLight', mode: 'P', min: 50, max: 150, base: 100, sample: 40 },
    { id: 'delve_dynamite_damage_pct', league: 'delve', i18n: 'r_delveDyn', mode: 'P', min: 50, max: 150, base: 100, sample: 150 },
    { id: 'delve_reward_depth_quantity_pct', league: 'delve', i18n: 'r_delveDepth', mode: 'Depth', min: 50, max: 150, base: 100, sample: 100 },
    { id: 'wave18_abyss_spawn_chance_live', league: 'abyss', i18n: 'r_abyssChance', mode: 'C10000', min: 50, max: 150, base: 100, sample: 800 },
    { id: 'abyss_encounter_base_count', league: 'abyss', i18n: 'r_abyssCount', mode: 'I', min: 50, max: 150, base: 100, sample: 2 },
    { id: 'wave18_delirium_splinter_gain_live', league: 'delirium', i18n: 'r_delirSplint', mode: 'I1', min: 50, max: 150, base: 100, sample: 4 },
    { id: 'delirium_fog_depth_pct', league: 'delirium', i18n: 'r_delirFog', mode: 'C100', min: 50, max: 150, base: 100, sample: 50 },
    { id: 'delirium_monster_depth_pct', league: 'delirium', i18n: 'r_delirMon', mode: 'C100', min: 50, max: 150, base: 100, sample: 40 },
    { id: 'wave18_ultimatum_altar_life_live', league: 'ultimatum', i18n: 'r_ultLife', mode: 'I1', min: 50, max: 150, base: 100, sample: 50000 },
    { id: 'wave18_ultimatum_conquer_radius', league: 'ultimatum', i18n: 'r_ultRadius', mode: 'C60', min: 50, max: 150, base: 100, sample: 23 },
    { id: 'wave18_ultimatum_survival_live', league: 'ultimatum', i18n: 'r_ultSurv', mode: 'T3600', min: 25, max: 300, base: 100, sample: 20 },
    { id: 'ultimatum_exterminate_monster_count', league: 'ultimatum', i18n: 'r_ultExt', mode: 'I1', min: 50, max: 150, base: 100, sample: 24 },
    { id: 'betrayal_rank_after_release', league: 'betrayal', i18n: 'r_betrRank', mode: 'R', min: null, max: null, base: null, sample: 2 },
    { id: 'beyond_boss_spawn_chance_pct', league: 'beyond', i18n: 'r_beyBoss', mode: 'C100', min: 50, max: 150, base: 100, sample: 20 },
    { id: 'beyond_merge_radius', league: 'beyond', i18n: 'r_beyMerge', mode: 'P', min: 50, max: 150, base: 100, sample: 40 },
    { id: 'beyond_portal_chance_pct', league: 'beyond', i18n: 'r_beyPortal', mode: 'C100', min: 50, max: 150, base: 100, sample: 15 },
    { id: 'torment_spirit_taper_less_pct', league: 'torment', i18n: 'r_tormTaper', mode: 'C100', min: 50, max: 150, base: 100, sample: -90, preserveNeg: true },
    { id: 'torment_spirit_touch_damage_taken_pct', league: 'torment', i18n: 'r_tormTouch', mode: 'P', min: 50, max: 150, base: 100, sample: 20 },
    { id: 'wave18_incursion_kill_sec_live', league: 'incursion', i18n: 'r_incKill', mode: 'T', min: 25, max: 300, base: 100, sample: 1.0 },
    { id: 'legion_domain_timer_sec', league: 'legion', i18n: 'r_legDomain', mode: 'T1', min: 25, max: 300, base: 100, sample: 135, minPos: 30 },
    { id: 'settlers_shipment_dust_multiplier', league: 'settlers', i18n: 'r_setDust', mode: 'B', min: 50, max: 150, base: 100, sample: 2.0 },
  ];

  const SPEC_BY_ID = new Map(ROWS.map(r => [r.id, r]));
  const ROWS_BY_LEAGUE = new Map(LEAGUES.map(lg => [lg, ROWS.filter(r => r.league === lg)]));

  const req = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let loading = false;
  let loadError = false;
  let saving = false;
  let version = 0;
  let meta = {
    leagues: [], rows: [], presets: [], ports: DEFAULT_PORTS,
    bonusItems: [], maxStack: {}, maxAllowedStack: 40, curioModes: ['minimum', 'replace'],
  };
  let saved = makeDefaultConfig();
  let draft = makeDefaultConfig();
  let rawInputs = {};
  let fieldErrors = {};
  let activeLeague = 'heist';
  let selectedPreset = 'default';
  let detailsOpen = { quota: false, curio: false, more: false, all: false };
  let searchQuery = '';
  let tableCategory = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let activeHost = null;
  let activeTokenCheck = null;
  let headerRef = null;
  let pagerRef = null;
  let allSumUi = null;
  let activeCardRef = null;

  function makeDefaultConfig() {
    return {
      enabled: false,
      values: {},
      quota: { enabled: false, port: null, itemKey: null, count: 1 },
      curio: { enabled: false, mode: 'minimum', itemKey: null, count: 1 },
    };
  }

  function cloneConfig(c) {
    const src = c || makeDefaultConfig();
    const vals = {};
    if (src.values && typeof src.values === 'object') {
      for (const [k, v] of Object.entries(src.values)) {
        const spec = SPEC_BY_ID.get(k);
        if (!spec || spec.mode === 'R' || v === null || v === undefined) continue;
        if (spec.mode === 'Depth' && typeof v === 'object') {
          const start = Number.isInteger(Number(v.start)) ? Number(v.start) : 100;
          const scale = Number.isInteger(Number(v.scale)) ? Number(v.scale) : 100;
          if (scale !== 100) vals[k] = { start, scale };
        } else if (Number.isInteger(Number(v))) {
          vals[k] = Number(v);
        }
      }
    }
    const q = src.quota || {};
    const cur = src.curio || {};
    return {
      enabled: Boolean(src.enabled),
      values: vals,
      quota: {
        enabled: Boolean(q.enabled),
        port: (typeof q.port === 'string' && q.port.trim()) ? q.port.trim() : null,
        itemKey: (typeof q.itemKey === 'string' && q.itemKey.trim()) ? q.itemKey.trim() : null,
        count: Number.isInteger(Number(q.count)) && Number(q.count) >= 1 ? Number(q.count) : 1,
      },
      curio: {
        enabled: Boolean(cur.enabled),
        mode: cur.mode === 'replace' ? 'replace' : 'minimum',
        itemKey: (typeof cur.itemKey === 'string' && cur.itemKey.trim()) ? cur.itemKey.trim() : null,
        count: Number.isInteger(Number(cur.count)) && Number(cur.count) >= 1 ? Number(cur.count) : 1,
      },
    };
  }

  function syncRawFromDraft() {
    rawInputs = {};
    for (const r of ROWS) {
      if (r.mode === 'R') continue;
      if (r.mode === 'Depth') {
        const dv = draft.values[r.id];
        rawInputs.__depthStart = dv && dv.start !== undefined ? String(dv.start) : '100';
        rawInputs.__depthScale = dv && dv.scale !== undefined ? String(dv.scale) : '';
      } else {
        rawInputs[r.id] = draft.values[r.id] !== undefined ? String(draft.values[r.id]) : '';
      }
    }
    rawInputs.__quotaCount = String(draft.quota.count);
    rawInputs.__curioCount = String(draft.curio.count);
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function et() { return V14_ENCOUNTERS_I18N[curLang()] || V14_ENCOUNTERS_I18N.ru; }

  function getActiveSignal() {
    if (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted) return studioSignal;
    return undefined;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function getPorts() {
    return Array.isArray(meta?.ports) && meta.ports.length > 0 ? meta.ports : DEFAULT_PORTS;
  }

  function getMaxStackFor(itemKey, allowAnyMax = false) {
    if (!itemKey) {
      if (allowAnyMax) {
        const anyMax = Number(meta?.maxAllowedStack);
        return Number.isInteger(anyMax) && anyMax >= 1 ? anyMax : 40;
      }
      return 1000;
    }
    const ms = meta?.maxStack?.[itemKey];
    if (Number.isInteger(ms) && ms >= 1) return ms;
    const found = (meta?.bonusItems || []).find(x => x.itemKey === itemKey);
    if (found && Number.isInteger(found.maxStack) && found.maxStack >= 1) return found.maxStack;
    return 20;
  }

  function validateDraft(commitErrors = false) {
    const t = et();
    const errs = {};
    const cleanValues = {};
    for (const r of ROWS) {
      if (r.mode === 'R') continue;
      if (r.mode === 'Depth') {
        const startStr = String(rawInputs.__depthStart ?? (draft.values[r.id]?.start ?? 100)).trim();
        const scaleStr = String(rawInputs.__depthScale ?? (draft.values[r.id]?.scale ?? '')).trim();
        let start = 100;
        if (startStr !== '') {
          if (!/^-?\d+$/.test(startStr)) errs.__depthStart = t.errDepthStart;
          else {
            start = Number(startStr);
            if (!Number.isInteger(start) || start < 2 || start > 10000) errs.__depthStart = t.errDepthStart;
          }
        }
        if (scaleStr !== '') {
          if (!/^-?\d+$/.test(scaleStr)) errs.__depthScale = t.errDepthScale;
          else {
            const scale = Number(scaleStr);
            if (!Number.isInteger(scale) || scale < 50 || scale > 150) errs.__depthScale = t.errDepthScale;
            else if (scale !== 100 && !errs.__depthStart) cleanValues[r.id] = { start, scale };
          }
        }
        continue;
      }
      const rawStr = rawInputs[r.id] !== undefined
        ? String(rawInputs[r.id]).trim()
        : (draft.values[r.id] !== undefined ? String(draft.values[r.id]) : '');
      if (rawStr === '') continue;
      if (!/^-?\d+$/.test(rawStr)) { errs[r.id] = t.errInt(r.min, r.max); continue; }
      const iv = Number(rawStr);
      if (!Number.isInteger(iv) || iv < r.min || iv > r.max) { errs[r.id] = t.errInt(r.min, r.max); continue; }
      if (r.mode === 'L' || iv !== r.base) cleanValues[r.id] = iv;
    }

    const qPort = draft.quota.port || null;
    const qItem = draft.quota.itemKey || null;
    const qMax = getMaxStackFor(qItem, false);
    const qCountStr = String(rawInputs.__quotaCount ?? draft.quota.count).trim();
    let qCount = 1;
    if (draft.quota.enabled && !qPort) errs.__quotaPort = t.errQuotaPort;
    if (draft.quota.enabled && !qItem) errs.__quotaItem = t.errQuotaItem;
    if (!/^\d+$/.test(qCountStr)) errs.__quotaCount = t.errQuotaCount(qMax);
    else {
      qCount = Number(qCountStr);
      if (!Number.isInteger(qCount) || qCount < 1 || qCount > qMax) errs.__quotaCount = t.errQuotaCount(qMax);
    }

    const cMode = draft.curio.mode === 'replace' ? 'replace' : 'minimum';
    const cItem = draft.curio.itemKey || null;
    const cMax = getMaxStackFor(cItem, true);
    const cCountStr = String(rawInputs.__curioCount ?? draft.curio.count).trim();
    let cCount = 1;
    if (draft.curio.enabled && cMode === 'replace' && !cItem) errs.__curioItem = t.errCurioItem;
    if (!/^\d+$/.test(cCountStr)) errs.__curioCount = t.errCurioCount(cMax);
    else {
      cCount = Number(cCountStr);
      if (!Number.isInteger(cCount) || cCount < 1 || cCount > cMax) errs.__curioCount = t.errCurioCount(cMax);
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(draft.enabled),
        values: cleanValues,
        quota: { enabled: Boolean(draft.quota.enabled), port: qPort, itemKey: qItem, count: qCount },
        curio: { enabled: Boolean(draft.curio.enabled), mode: cMode, itemKey: cItem, count: cCount },
      },
    };
  }

  function isRowDirty(r) {
    if (r.mode === 'R') return false;
    if (r.mode === 'Depth') {
      const sv = saved.values[r.id];
      const sStart = sv ? String(sv.start) : '100';
      const sScale = sv ? String(sv.scale) : '';
      const dStart = String(rawInputs.__depthStart ?? (draft.values[r.id]?.start ?? 100)).trim();
      const dScale = String(rawInputs.__depthScale ?? (draft.values[r.id]?.scale ?? '')).trim();
      const effDScale = dScale === '100' ? '' : dScale;
      if (sScale === '' && effDScale === '') return false;
      return sStart !== dStart || sScale !== effDScale;
    }
    const sv = saved.values[r.id] !== undefined ? String(saved.values[r.id]) : '';
    const dv = rawInputs[r.id] !== undefined ? String(rawInputs[r.id]).trim() : (draft.values[r.id] !== undefined ? String(draft.values[r.id]) : '');
    const normDv = r.mode !== 'L' && dv === '100' ? '' : dv;
    return sv !== normDv;
  }

  function isQuotaDirty() {
    return Boolean(saved.quota.enabled) !== Boolean(draft.quota.enabled)
      || (saved.quota.port || null) !== (draft.quota.port || null)
      || (saved.quota.itemKey || null) !== (draft.quota.itemKey || null)
      || String(saved.quota.count) !== String(rawInputs.__quotaCount ?? draft.quota.count).trim();
  }

  function isCurioDirty() {
    return Boolean(saved.curio.enabled) !== Boolean(draft.curio.enabled)
      || saved.curio.mode !== draft.curio.mode
      || (saved.curio.itemKey || null) !== (draft.curio.itemKey || null)
      || String(saved.curio.count) !== String(rawInputs.__curioCount ?? draft.curio.count).trim();
  }

  function isLeagueDirty(leagueId) {
    if (!loaded || !LEAGUE_SET.has(leagueId)) return false;
    for (const r of (ROWS_BY_LEAGUE.get(leagueId) || [])) {
      if (isRowDirty(r)) return true;
    }
    if (leagueId === 'settlers' && isQuotaDirty()) return true;
    if (leagueId === 'heist' && isCurioDirty()) return true;
    return false;
  }

  function computeDirtyCount() {
    if (!loaded) return 0;
    let diffs = 0;
    if (Boolean(saved.enabled) !== Boolean(draft.enabled)) diffs++;
    for (const r of ROWS) if (isRowDirty(r)) diffs++;
    if (isQuotaDirty()) diffs++;
    if (isCurioDirty()) diffs++;
    return diffs;
  }

  function computeDraftChangedCount(leagueId) {
    let n = 0;
    const rows = leagueId ? (ROWS_BY_LEAGUE.get(leagueId) || []) : ROWS;
    for (const r of rows) {
      if (r.mode === 'R') continue;
      if (draft.values[r.id] !== undefined) n++;
    }
    if ((!leagueId || leagueId === 'settlers') && draft.quota.enabled && draft.quota.port && draft.quota.itemKey) n++;
    if ((!leagueId || leagueId === 'heist') && draft.curio.enabled && (draft.curio.mode === 'minimum' || draft.curio.itemKey)) n++;
    return n;
  }

  function computeActiveCount(leagueId) {
    if (!loaded || !draft.enabled) return 0;
    return computeDraftChangedCount(leagueId);
  }

  function notify(kind = 'draft') {
    if (typeof bsSync !== 'undefined') bsSync.notify(DOMAIN, kind, ORIGIN);
    if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
  }

  async function ensureLoaded(force = false) {
    if (loaded && !force) return true;
    if (loading && !force) return loaded;
    loading = true;
    loadError = false;
    const token = req.begin();
    try {
      const sig = getActiveSignal();
      const res = await apiRequest(API_URL, sig ? { cache: 'no-store', signal: sig } : { cache: 'no-store' });
      if (!token()) return loaded;
      loading = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        loadError = true;
        if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
        return false;
      }
      version = Number(res.data.version) || 0;
      meta = res.data.meta || meta;
      saved = cloneConfig(res.data.config);
      if (!loaded || computeDirtyCount() === 0 || force) {
        draft = cloneConfig(res.data.config);
        syncRawFromDraft();
        fieldErrors = {};
      }
      loaded = true;
      notify('loaded');
      if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
      return true;
    } catch {
      if (!token()) return loaded;
      loading = false;
      loadError = true;
      if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
      return false;
    }
  }

  async function save(opts = {}) {
    if (!loaded || saving) return { ok: false, error: 'busy' };
    const check = validateDraft(true);
    if (!check.ok) {
      if (activeHost && activeHost.isConnected) paint(activeHost);
      const firstErr = Object.values(check.errors)[0] || et().errSave;
      if (!opts.silentToast) emitToast(firstErr, 'err');
      return { ok: false, error: firstErr };
    }
    saving = true;
    if (activeHost && activeHost.isConnected) paint(activeHost);
    try {
      const headers = { 'Content-Type': 'application/json' };
      if (opts.skipRevision) headers['X-BS-Skip-Revision'] = '1';
      const res = await apiRequest(API_URL, {
        method: 'POST',
        headers,
        body: JSON.stringify({ version, config: check.payload }),
      });
      saving = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const msg = res?.status === 409 ? et().errConflict : (res?.data?.error || et().errSave);
        if (res?.status === 409 && typeof res?.data?.version === 'number') version = res.data.version;
        if (!opts.silentToast) emitToast(msg, 'err');
        if (activeHost && activeHost.isConnected) paint(activeHost);
        return { ok: false, error: msg };
      }
      version = Number(res.data.version) || version;
      if (res.data.meta) meta = res.data.meta;
      saved = cloneConfig(res.data.config);
      draft = cloneConfig(res.data.config);
      syncRawFromDraft();
      fieldErrors = {};
      notify('saved');
      if (!opts.silentToast) emitToast(et().savedToast, 'ok');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: true };
    } catch {
      saving = false;
      const msg = et().errSave;
      if (!opts.silentToast) emitToast(msg, 'err');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: false, error: msg };
    }
  }

  async function discard() {
    if (!loaded) return true;
    draft = cloneConfig(saved);
    syncRawFromDraft();
    fieldErrors = {};
    notify('discarded');
    if (activeHost && activeHost.isConnected) paint(activeHost);
    return true;
  }

  function resetDraftToDefault() {
    draft = makeDefaultConfig();
    syncRawFromDraft();
    fieldErrors = {};
    notify('draft');
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function resetLeagueDraftToDefault(leagueId) {
    if (!LEAGUE_SET.has(leagueId)) return;
    for (const r of (ROWS_BY_LEAGUE.get(leagueId) || [])) {
      if (r.mode === 'R') continue;
      delete draft.values[r.id];
      if (r.mode === 'Depth') {
        rawInputs.__depthStart = '100';
        rawInputs.__depthScale = '';
        delete fieldErrors.__depthStart;
        delete fieldErrors.__depthScale;
      } else {
        rawInputs[r.id] = '';
        delete fieldErrors[r.id];
      }
    }
    if (leagueId === 'settlers') {
      draft.quota = { enabled: false, port: null, itemKey: null, count: 1 };
      rawInputs.__quotaCount = '1';
      delete fieldErrors.__quotaPort;
      delete fieldErrors.__quotaItem;
      delete fieldErrors.__quotaCount;
    }
    if (leagueId === 'heist') {
      draft.curio = { enabled: false, mode: 'minimum', itemKey: null, count: 1 };
      rawInputs.__curioCount = '1';
      delete fieldErrors.__curioItem;
      delete fieldErrors.__curioCount;
    }
    notify('draft');
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function leave() {
    req.cancel();
    loading = false;
    activeHost = null;
    activeTokenCheck = null;
    headerRef = null;
    pagerRef = null;
    activeCardRef = null;
  }

  function applyPreset(presetId) {
    selectedPreset = presetId;
    const nextVals = {};
    if (presetId === 'lower_costs') {
      nextVals.wave18_blight_tower_cost_live = 90;
      nextVals.wave18_ritual_reroll_cost_live = 90;
    } else if (presetId !== 'default') {
      const found = (meta?.presets || []).find(p => p.id === presetId);
      if (found && found.values && typeof found.values === 'object') {
        for (const [k, v] of Object.entries(found.values)) {
          const spec = SPEC_BY_ID.get(k);
          if (!spec || spec.mode === 'R') continue;
          if (spec.mode === 'Depth' && v && typeof v === 'object') {
            nextVals[k] = { start: Number(v.start) || 100, scale: Number(v.scale) || 100 };
          } else if (Number.isInteger(Number(v))) {
            nextVals[k] = Number(v);
          }
        }
      }
    }
    draft.values = nextVals;
    syncRawFromDraft();
    fieldErrors = {};
    notify('draft');
    const t = et();
    emitToast(t.toastPresetApplied(presetId === 'lower_costs' ? t.presetLowerCosts : t.presetDefault), 'info');
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function evalSampleValue(spec) {
    const val = draft.values[spec.id];
    const base = spec.sample;
    if (spec.mode === 'R' || val === undefined) return { before: String(base), after: String(base) };
    if (spec.mode === 'L') return { before: String(base), after: String(Math.min(base, val)) };
    const p = Number(val);
    switch (spec.mode) {
      case 'P':
      case 'T':
        return { before: String(base), after: String(Math.round(base * p) / 100) };
      case 'T1': {
        const floor = spec.minPos || 1;
        const u = curLang() === 'ru' ? 'с' : 's';
        return { before: `${base} ${u}`, after: `${Math.max(floor, Math.round(base * p / 100))} ${u}` };
      }
      case 'T3600': {
        const u = curLang() === 'ru' ? 'с' : 's';
        return { before: `${base} ${u}`, after: `${Math.min(3600, Math.round(base * p) / 100)} ${u}` };
      }
      case 'I': return { before: String(base), after: String(Math.max(0, Math.round(base * p / 100))) };
      case 'I1': return { before: String(base), after: String(Math.max(1, Math.round(base * p / 100))) };
      case 'C1': return { before: String(base), after: String(Math.min(1, Math.max(0, Math.round(base * p * 100) / 10000))) };
      case 'C30': return { before: String(base), after: String(Math.min(30, Math.max(1, Math.round(base * p) / 100))) };
      case 'C60': return { before: String(base), after: String(Math.min(60, Math.max(1, Math.round(base * p) / 100))) };
      case 'C100': {
        const lo = spec.preserveNeg ? -100 : 0;
        return { before: `${base}%`, after: `${Math.min(100, Math.max(lo, Math.round(base * p) / 100))}%` };
      }
      case 'C255': return { before: String(base), after: String(Math.min(255, Math.max(1, Math.floor(base * p / 100)))) };
      case 'C10000': return { before: `${(base / 100).toFixed(2)}%`, after: `${(Math.min(10000, Math.max(0, Math.round(base * p / 100))) / 100).toFixed(2)}%` };
      case 'D4': {
        const mul = curLang() === 'ru' ? '×' : 'x';
        return { before: `${base}${mul}`, after: `${Math.min(4, Math.max(0.1, Math.round(base * p) / 100))}${mul}` };
      }
      case 'B': {
        const mul = curLang() === 'ru' ? '×' : 'x';
        return { before: `${base}${mul}`, after: `${(1 + (base - 1) * p / 100).toFixed(2)}${mul}` };
      }
      default: return { before: String(base), after: String(base) };
    }
  }

  function updateHeaderAndChip() {
    const t = et();
    const lgCnt = computeDraftChangedCount(activeLeague);
    const totalCnt = computeDraftChangedCount(null);
    if (activeCardRef) activeCardRef.setEditCount(lgCnt);
    if (headerRef) {
      if (!draft.enabled) headerRef.setStatus(t.statusOff, '');
      else if (totalCnt === 0) headerRef.setStatus(t.statusIdle, 'warn');
      else headerRef.setStatus(t.statusOn, 'ok');
      headerRef.setDirtyState({ dirty: computeDirtyCount() > 0, valid: Object.keys(fieldErrors).length === 0, saving });
      if (headerRef.scopeBadges[0]) headerRef.scopeBadges[0].textContent = `${t.main}: ${t['lg_' + activeLeague] || activeLeague}`;
      if (headerRef.scopeBadges[1]) headerRef.scopeBadges[1].textContent = t.changedChip(lgCnt, totalCnt);
    }
  }

  function updatePreviewBlock() {
    if (!activeHost) return;
    const body = activeHost.querySelector('#v1418PreviewLines');
    if (!body) return;
    const t = et();
    body.replaceChildren();

    const addLine = txt => body.append(BSUI.el('div', '', txt));

    if (!draft.enabled) {
      body.append(BSUI.el('small', 'muted', t.previewOffNote));
    }

    if (activeLeague === 'heist') {
      const alertPct = draft.values.wave18_heist_alert_clamp_live ?? 100;
      const alertRes = Math.min(1, Math.max(0, 0.2 + 0.1 * alertPct / 100)).toFixed(3);
      addLine(t.prevAlertOut('0.20', '0.10', alertRes));
      const lockPct = draft.values.wave18_heist_lockdown_tick_live ?? 100;
      const lock1 = Math.max(0, 20 - 1.0 * 100 / lockPct).toFixed(2);
      let rem = 20;
      for (let i = 0; i < 10; i++) rem = Math.max(0, rem - 0.1 * 100 / lockPct);
      addLine(t.prevLockOut(lock1, rem.toFixed(2)));
      const revPct = draft.values.heist_reveal_marker_cost ?? 100;
      const revCost = Math.max(1, Math.round(1200 * revPct / 100));
      addLine(revCost > 50000
        ? t.prevBudgetCap(t.r_heistReveal, revCost, 50000)
        : (revCost > 1500 ? t.prevBudgetShort(t.r_heistReveal, revCost, 1500, revCost - 1500) : t.prevBudgetOk(t.r_heistReveal, revCost, 1500)));
      if (draft.curio.enabled) {
        const curItem = (meta?.bonusItems || []).find(x => x.itemKey === draft.curio.itemKey);
        const curName = curItem ? (curLang() === 'ru' ? curItem.nameRu : curItem.nameEn) : t.curioItemAny;
        addLine(draft.curio.mode === 'replace' ? t.prevCurioRep(draft.curio.count, curName) : t.prevCurioMin(draft.curio.count, curName));
      } else {
        addLine(t.prevCurioOff);
      }
      return;
    }

    if (activeLeague === 'delve') {
      const dv = draft.values.delve_reward_depth_quantity_pct;
      const start = dv ? dv.start : 100;
      const scale = dv ? dv.scale : 100;
      const evalD = d => d <= start ? Math.max(1, d - 1) : Math.min(100000, Math.round(((start - 1) + (d - start) * scale / 100) * 10) / 10);
      addLine(t.prevDelveOut(start, evalD(start - 1), evalD(start), evalD(start + 1), evalD(start + 100)));
    } else if (activeLeague === 'settlers') {
      const dustPct = draft.values.settlers_shipment_dust_multiplier ?? 100;
      const d1 = (1 + (1 - 1) * dustPct / 100).toFixed(2);
      const d2 = (1 + (2 - 1) * dustPct / 100).toFixed(2);
      addLine(t.prevDustOut(d1, d2));
      if (draft.quota.enabled && draft.quota.port && draft.quota.itemKey) {
        const pObj = getPorts().find(p => p.id === draft.quota.port);
        const pName = pObj ? (curLang() === 'ru' ? pObj.nameRu : pObj.nameEn) : draft.quota.port;
        const cObj = (meta?.bonusItems || []).find(x => x.itemKey === draft.quota.itemKey);
        const cName = cObj ? (curLang() === 'ru' ? cObj.nameRu : cObj.nameEn) : draft.quota.itemKey;
        addLine(t.prevQuotaOn(pName, draft.quota.count, cName));
      } else {
        addLine(t.prevQuotaOff);
      }
      return;
    } else if (activeLeague === 'legion') {
      const lp = draft.values.legion_domain_timer_sec ?? 100;
      addLine(t.prevLegionOut(Math.max(30, Math.round(135 * lp / 100)), Math.max(30, Math.round(40 * lp / 100))));
      return;
    } else if (activeLeague === 'ritual') {
      const cost = Math.max(0, Math.round(2000 * (draft.values.wave18_ritual_reroll_cost_live ?? 100) / 100));
      addLine(cost > 20000 ? t.prevBudgetCap(t.r_ritualRerollCost, cost, 20000) : (cost > 2500 ? t.prevBudgetShort(t.r_ritualRerollCost, cost, 2500, cost - 2500) : t.prevBudgetOk(t.r_ritualRerollCost, cost, 2500)));
    } else if (activeLeague === 'blight') {
      const cost = Math.max(0, Math.round(150 * (draft.values.wave18_blight_tower_cost_live ?? 100) / 100));
      addLine(cost > 5000 ? t.prevBudgetCap(t.r_blightCost, cost, 5000) : (cost > 200 ? t.prevBudgetShort(t.r_blightCost, cost, 200, cost - 200) : t.prevBudgetOk(t.r_blightCost, cost, 200)));
    }

    for (const r of (ROWS_BY_LEAGUE.get(activeLeague) || [])) {
      if (r.mode === 'R' || r.mode === 'Depth') continue;
      const sample = evalSampleValue(r);
      addLine(t.prevSampleLine(t[r.i18n], sample.before, sample.after));
    }
  }

  function buildScalarFieldControl(spec) {
    const t = et();
    const labelText = t[spec.i18n] || spec.id;
    const inputId = 'v1418_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';
    const isCap = spec.mode === 'L';

    const row = BSUI.createParamRow({
      inputId,
      rangeId,
      errId,
      formulaId: spec.id,
      baseValue: isCap ? null : spec.base,
      defaultSlider: isCap ? spec.max : spec.base,
      min: spec.min,
      max: spec.max,
      step: 1,
      unit: isCap ? '' : '%',
      emptyPlaceholder: isCap ? t.atMostPh : '',
      emptyStateText: isCap ? t.atMostPh : '',
      onChange: rawStr => {
        rawInputs[spec.id] = rawStr;
        const trimmed = String(rawStr ?? '').trim();
        if (trimmed === '') {
          delete draft.values[spec.id];
        } else {
          const parsed = Number(trimmed);
          if (Number.isInteger(parsed)) {
            if (!isCap && parsed === spec.base) delete draft.values[spec.id];
            else draft.values[spec.id] = parsed;
          }
        }
        const res = validateDraft(false);
        fieldErrors[spec.id] = res.errors[spec.id] || '';
        row.sync(rawInputs[spec.id], fieldErrors[spec.id], saving);
        updateHeaderAndChip();
        updatePreviewBlock();
        renderAllTableRows();
        notify('draft');
      },
    });
    row.localize({
      label: isCap ? `${labelText} (${t.atMost})` : labelText,
      baseText: isCap ? t.atMostPh : `${BSUI.dict().basePrefix} ${spec.base}%`,
      rangeText: isCap ? `${spec.min}–${spec.max}` : `${spec.min}–${spec.max}%`,
      resetAria: t.resetFieldAria(labelText),
    });
    row.sync(rawInputs[spec.id] || '', fieldErrors[spec.id] || '', saving);
    return row.el;
  }

  function buildDepthControl(spec) {
    const t = et();
    const card = BSUI.createGroupCard({ id: 'v1418DepthCard', fullWidth: true });
    card.setHeader(t[spec.i18n], t.depthHint);
    card.setEditCount(draft.values[spec.id] !== undefined ? 1 : 0);

    const row = BSUI.el('div', 'bsu-form-grid cols-2');

    const startField = BSUI.el('div', 'bsu-field');
    const startLbl = document.createElement('label');
    startLbl.setAttribute('for', 'v1418DepthStart');
    startLbl.textContent = `${t.depthStartLbl} (2–10000)`;
    const startInp = document.createElement('input');
    startInp.id = 'v1418DepthStart';
    startInp.type = 'number';
    startInp.min = '2'; startInp.max = '10000'; startInp.step = '1';
    startInp.value = String(rawInputs.__depthStart ?? (draft.values[spec.id]?.start ?? 100));
    startInp.disabled = saving;
    const startErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__depthStart || '');
    startErr.id = 'v1418DepthStartErr';
    startErr.setAttribute('role', 'alert');
    startErr.hidden = !fieldErrors.__depthStart;
    startField.append(startLbl, startInp, startErr);

    const scaleRow = BSUI.createParamRow({
      inputId: 'v1418DepthScale',
      rangeId: 'v1418DepthScaleRng',
      errId: 'v1418DepthScaleErr',
      baseValue: 100,
      min: 50,
      max: 150,
      step: 1,
      unit: '%',
      onChange: rawVal => {
        rawInputs.__depthScale = rawVal;
        syncDepth();
      },
    });
    scaleRow.localize({
      label: t.depthScaleLbl,
      rangeText: '50–150%',
      resetAria: t.resetFieldAria(t[spec.i18n]),
    });
    scaleRow.sync(rawInputs.__depthScale || '', fieldErrors.__depthScale || '', saving);

    function syncDepth() {
      rawInputs.__depthStart = startInp.value;
      const stNum = Number(startInp.value.trim());
      const scStr = String(rawInputs.__depthScale ?? '').trim();
      const scNum = Number(scStr);
      if (scStr === '' || (Number.isInteger(scNum) && scNum === 100)) {
        delete draft.values[spec.id];
      } else if (Number.isInteger(stNum) && Number.isInteger(scNum)) {
        draft.values[spec.id] = { start: stNum, scale: scNum };
      }
      const res = validateDraft(false);
      fieldErrors.__depthStart = res.errors.__depthStart || '';
      fieldErrors.__depthScale = res.errors.__depthScale || '';
      startErr.textContent = fieldErrors.__depthStart;
      startErr.hidden = !fieldErrors.__depthStart;
      scaleRow.sync(rawInputs.__depthScale || '', fieldErrors.__depthScale, saving);
      card.setEditCount(draft.values[spec.id] !== undefined ? 1 : 0);
      updateHeaderAndChip();
      updatePreviewBlock();
      renderAllTableRows();
      notify('draft');
    }

    startInp.oninput = syncDepth;
    row.append(startField, scaleRow.el);
    card.body.append(row);
    return card.el;
  }

  function buildReadOnlyField(spec) {
    const t = et();
    const box = BSUI.createNotice({ tone: 'info' });
    box.el.setAttribute('data-v1418-readonly', '1');
    box.set(`${t[spec.i18n]} (${t.readOnlyTag}): ${t.readOnlyHint}`, true);
    return box.el;
  }

  function buildQuotaSection() {
    const t = et();
    const wrap = BSUI.el('div', 'bsu-table-card');
    const det = BSUI.el('details', 'bsu-table-details');
    det.id = 'v1418QuotaDetails';
    det.open = Boolean(detailsOpen.quota);
    det.ontoggle = () => { detailsOpen.quota = det.open; };

    const sum = document.createElement('summary');
    sum.id = 'v1418Quota';
    sum.textContent = t.quota;

    const hint = BSUI.el('p', 'bsu-group-desc', t.quotaHint);

    const toggleBar = BSUI.el('div', 'bsu-inline-bar');
    const chkLbl = BSUI.el('label', 'bsu-toggle-pill');
    const chk = document.createElement('input');
    chk.id = 'v1418QuotaOn';
    chk.type = 'checkbox';
    chk.className = 'bs-toggle';
    chk.checked = Boolean(draft.quota.enabled);
    chk.disabled = saving;
    chk.onchange = () => {
      draft.quota.enabled = Boolean(chk.checked);
      updateHeaderAndChip();
      updatePreviewBlock();
      notify('draft');
    };
    chkLbl.append(chk, BSUI.el('span', 'bsu-toggle-lbl', t.quotaEnable));
    toggleBar.append(chkLbl);

    const row = BSUI.el('div', 'bsu-form-grid cols-3');

    const portField = BSUI.el('div', 'bsu-field');
    const portLbl = document.createElement('label');
    portLbl.setAttribute('for', 'v1418QuotaPort');
    portLbl.textContent = t.quotaPort;
    const portSel = document.createElement('select');
    portSel.id = 'v1418QuotaPort';
    portSel.disabled = saving;
    const portNone = document.createElement('option');
    portNone.value = ''; portNone.textContent = t.quotaPortNone;
    portSel.append(portNone);
    for (const p of getPorts()) {
      const opt = document.createElement('option');
      opt.value = p.id;
      opt.textContent = curLang() === 'ru' ? p.nameRu : p.nameEn;
      if (draft.quota.port === p.id) opt.selected = true;
      portSel.append(opt);
    }
    const portErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__quotaPort || '');
    portErr.id = 'v1418QuotaPortErr';
    portErr.setAttribute('role', 'alert');
    portErr.hidden = !fieldErrors.__quotaPort;
    portSel.onchange = () => {
      draft.quota.port = portSel.value || null;
      const res = validateDraft(false);
      fieldErrors.__quotaPort = res.errors.__quotaPort || '';
      portErr.textContent = fieldErrors.__quotaPort;
      portErr.hidden = !fieldErrors.__quotaPort;
      updateHeaderAndChip();
      updatePreviewBlock();
      notify('draft');
    };
    portField.append(portLbl, portSel, portErr);

    const itemField = BSUI.el('div', 'bsu-field');
    const itemLbl = document.createElement('label');
    itemLbl.setAttribute('for', 'v1418QuotaItem');
    itemLbl.textContent = t.quotaItem;
    const itemSel = document.createElement('select');
    itemSel.id = 'v1418QuotaItem';
    itemSel.disabled = saving;
    const itemNone = document.createElement('option');
    itemNone.value = ''; itemNone.textContent = t.quotaItemNone;
    itemSel.append(itemNone);
    for (const it of (meta?.bonusItems || [])) {
      const opt = document.createElement('option');
      opt.value = it.itemKey;
      opt.textContent = curLang() === 'ru' ? it.nameRu : it.nameEn;
      if (draft.quota.itemKey === it.itemKey) opt.selected = true;
      itemSel.append(opt);
    }
    const itemErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__quotaItem || '');
    itemErr.id = 'v1418QuotaItemErr';
    itemErr.setAttribute('role', 'alert');
    itemErr.hidden = !fieldErrors.__quotaItem;
    itemField.append(itemLbl, itemSel, itemErr);

    const qMax = getMaxStackFor(draft.quota.itemKey, false);
    const cntField = BSUI.el('div', 'bsu-field');
    const cntLbl = document.createElement('label');
    cntLbl.setAttribute('for', 'v1418QuotaCount');
    cntLbl.textContent = t.quotaCount;
    const cntInp = document.createElement('input');
    cntInp.id = 'v1418QuotaCount';
    cntInp.type = 'number';
    cntInp.min = '1'; cntInp.max = String(qMax); cntInp.step = '1';
    cntInp.value = String(rawInputs.__quotaCount ?? draft.quota.count);
    cntInp.disabled = saving;
    const cntMaxEl = BSUI.el('small', 'bsu-field-meta', draft.quota.itemKey ? t.maxStackHint(qMax) : '');
    const cntErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__quotaCount || '');
    cntErr.id = 'v1418QuotaCountErr';
    cntErr.setAttribute('role', 'alert');
    cntErr.hidden = !fieldErrors.__quotaCount;

    const syncQuotaCount = () => {
      rawInputs.__quotaCount = cntInp.value;
      const n = Number(cntInp.value.trim());
      if (Number.isInteger(n) && n >= 1) draft.quota.count = n;
      const res = validateDraft(false);
      fieldErrors.__quotaCount = res.errors.__quotaCount || '';
      cntErr.textContent = fieldErrors.__quotaCount;
      cntErr.hidden = !fieldErrors.__quotaCount;
      updateHeaderAndChip();
      updatePreviewBlock();
      notify('draft');
    };
    itemSel.onchange = () => {
      draft.quota.itemKey = itemSel.value || null;
      const nextMax = getMaxStackFor(draft.quota.itemKey, false);
      cntInp.max = String(nextMax);
      cntMaxEl.textContent = draft.quota.itemKey ? t.maxStackHint(nextMax) : '';
      const res = validateDraft(false);
      fieldErrors.__quotaItem = res.errors.__quotaItem || '';
      itemErr.textContent = fieldErrors.__quotaItem;
      itemErr.hidden = !fieldErrors.__quotaItem;
      syncQuotaCount();
    };
    cntInp.oninput = syncQuotaCount;
    cntField.append(cntLbl, cntInp, cntMaxEl, cntErr);

    row.append(portField, itemField, cntField);
    det.append(sum, hint, toggleBar, row);
    wrap.append(det);
    return wrap;
  }

  function buildCurioSection() {
    const t = et();
    const wrap = BSUI.el('div', 'bsu-table-card');
    const det = BSUI.el('details', 'bsu-table-details');
    det.id = 'v1418CurioDetails';
    det.open = Boolean(detailsOpen.curio);
    det.ontoggle = () => { detailsOpen.curio = det.open; };

    const sum = document.createElement('summary');
    sum.id = 'v1418Curio';
    sum.textContent = t.curio;

    const hint = BSUI.el('p', 'bsu-group-desc', t.curioHint);

    const toggleBar = BSUI.el('div', 'bsu-inline-bar');
    const chkLbl = BSUI.el('label', 'bsu-toggle-pill');
    const chk = document.createElement('input');
    chk.id = 'v1418CurioOn';
    chk.type = 'checkbox';
    chk.className = 'bs-toggle';
    chk.checked = Boolean(draft.curio.enabled);
    chk.disabled = saving;
    chk.onchange = () => {
      draft.curio.enabled = Boolean(chk.checked);
      updateHeaderAndChip();
      updatePreviewBlock();
      notify('draft');
    };
    chkLbl.append(chk, BSUI.el('span', 'bsu-toggle-lbl', t.curioEnable));
    toggleBar.append(chkLbl);

    const row = BSUI.el('div', 'bsu-form-grid cols-3');

    const modeField = BSUI.el('div', 'bsu-field');
    const modeLbl = document.createElement('label');
    modeLbl.setAttribute('for', 'v1418CurioMode');
    modeLbl.textContent = t.curioMode;
    const modeSel = document.createElement('select');
    modeSel.id = 'v1418CurioMode';
    modeSel.disabled = saving;
    const optMin = document.createElement('option');
    optMin.value = 'minimum'; optMin.textContent = t.curioModeMin; optMin.selected = draft.curio.mode !== 'replace';
    const optRep = document.createElement('option');
    optRep.value = 'replace'; optRep.textContent = t.curioModeReplace; optRep.selected = draft.curio.mode === 'replace';
    modeSel.append(optMin, optRep);
    modeField.append(modeLbl, modeSel);

    const itemField = BSUI.el('div', 'bsu-field');
    const itemLbl = document.createElement('label');
    itemLbl.setAttribute('for', 'v1418CurioItem');
    itemLbl.textContent = t.curioItem;
    const itemSel = document.createElement('select');
    itemSel.id = 'v1418CurioItem';
    itemSel.disabled = saving;
    const itemFirst = document.createElement('option');
    itemFirst.value = '';
    itemFirst.textContent = draft.curio.mode === 'replace' ? t.curioItemNone : t.curioItemAny;
    itemSel.append(itemFirst);
    for (const it of (meta?.bonusItems || [])) {
      const opt = document.createElement('option');
      opt.value = it.itemKey;
      opt.textContent = curLang() === 'ru' ? it.nameRu : it.nameEn;
      if (draft.curio.itemKey === it.itemKey) opt.selected = true;
      itemSel.append(opt);
    }
    const itemErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__curioItem || '');
    itemErr.id = 'v1418CurioItemErr';
    itemErr.setAttribute('role', 'alert');
    itemErr.hidden = !fieldErrors.__curioItem;
    itemField.append(itemLbl, itemSel, itemErr);

    const cMax = getMaxStackFor(draft.curio.itemKey, true);
    const cntField = BSUI.el('div', 'bsu-field');
    const cntLbl = document.createElement('label');
    cntLbl.setAttribute('for', 'v1418CurioCount');
    cntLbl.textContent = t.curioCount;
    const cntInp = document.createElement('input');
    cntInp.id = 'v1418CurioCount';
    cntInp.type = 'number';
    cntInp.min = '1'; cntInp.max = String(cMax); cntInp.step = '1';
    cntInp.value = String(rawInputs.__curioCount ?? draft.curio.count);
    cntInp.disabled = saving;
    const cntMaxEl = BSUI.el('small', 'bsu-field-meta', t.maxStackHint(cMax));
    const cntErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__curioCount || '');
    cntErr.id = 'v1418CurioCountErr';
    cntErr.setAttribute('role', 'alert');
    cntErr.hidden = !fieldErrors.__curioCount;

    const syncCurio = () => {
      rawInputs.__curioCount = cntInp.value;
      const n = Number(cntInp.value.trim());
      if (Number.isInteger(n) && n >= 1) draft.curio.count = n;
      const nextMax = getMaxStackFor(draft.curio.itemKey, true);
      cntInp.max = String(nextMax);
      cntMaxEl.textContent = t.maxStackHint(nextMax);
      itemFirst.textContent = draft.curio.mode === 'replace' ? t.curioItemNone : t.curioItemAny;
      const res = validateDraft(false);
      fieldErrors.__curioItem = res.errors.__curioItem || '';
      fieldErrors.__curioCount = res.errors.__curioCount || '';
      itemErr.textContent = fieldErrors.__curioItem;
      itemErr.hidden = !fieldErrors.__curioItem;
      cntErr.textContent = fieldErrors.__curioCount;
      cntErr.hidden = !fieldErrors.__curioCount;
      updateHeaderAndChip();
      updatePreviewBlock();
      notify('draft');
    };
    modeSel.onchange = () => { draft.curio.mode = modeSel.value === 'replace' ? 'replace' : 'minimum'; syncCurio(); };
    itemSel.onchange = () => { draft.curio.itemKey = itemSel.value || null; syncCurio(); };
    cntInp.oninput = syncCurio;
    cntField.append(cntLbl, cntInp, cntMaxEl, cntErr);

    row.append(modeField, itemField, cntField);
    det.append(sum, hint, toggleBar, row);
    wrap.append(det);
    return wrap;
  }

  function renderAllTableRows() {
    if (!activeHost) return;
    const tbody = activeHost.querySelector('#v1418Rows');
    if (!tbody) return;
    const t = et();
    const q = searchQuery.trim().toLowerCase();
    const filtered = ROWS.filter(r => {
      if (tableCategory !== 'all' && r.league !== tableCategory) return false;
      const hasVal = draft.values[r.id] !== undefined;
      if (changedOnly && !hasVal) return false;
      if (!q) return true;
      const lgRu = V14_ENCOUNTERS_I18N.ru['lg_' + r.league] || r.league;
      const lgEn = V14_ENCOUNTERS_I18N.en['lg_' + r.league] || r.league;
      const hay = `${lgRu} ${lgEn} ${V14_ENCOUNTERS_I18N.ru[r.i18n]} ${V14_ENCOUNTERS_I18N.en[r.i18n]}`.toLowerCase();
      return hay.includes(q);
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    const editedTotal = ROWS.filter(r => draft.values[r.id] !== undefined).length;
    allSumUi?.setCount(ROWS.length, editedTotal);

    tbody.replaceChildren();
    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'muted';
      td.textContent = t.noResults;
      tr.append(td);
      tbody.append(tr);
    } else {
      for (const r of slice) {
        const tr = document.createElement('tr');
        const tdLg = document.createElement('td'); tdLg.textContent = t['lg_' + r.league] || r.league;
        const tdName = document.createElement('td'); tdName.textContent = t[r.i18n];
        const tdVal = document.createElement('td');
        const curVal = draft.values[r.id];
        if (r.mode === 'R') tdVal.textContent = t.readOnlyTag;
        else if (r.mode === 'Depth') tdVal.textContent = curVal ? `>${curVal.start}: ${curVal.scale}%` : '100%';
        else if (r.mode === 'L') tdVal.textContent = curVal === undefined ? t.atMostPh : `${t.atMost} ${curVal}`;
        else tdVal.textContent = curVal === undefined ? '100%' : `${curVal}%`;

        const tdAct = document.createElement('td');
        const actWrap = BSUI.el('div', 'bsu-inline-group');
        if (r.league !== activeLeague) {
          const openBtn = BSUI.el('button', 'btn-sm', t.openLeagueCardBtn);
          openBtn.type = 'button';
          openBtn.onclick = () => {
            if (typeof openLeagueCard === 'function') openLeagueCard(r.league, 'calculations', '#v1418Title');
            else { activeLeague = r.league; paint(activeHost); }
          };
          actWrap.append(openBtn);
        }
        if (r.mode !== 'R') {
          const rst = BSUI.el('button', 'bsu-reset-btn' + (curVal !== undefined ? ' is-active' : ''), '↺');
          rst.type = 'button';
          rst.disabled = saving || curVal === undefined;
          rst.setAttribute('aria-label', t.resetFieldAria(t[r.i18n]));
          rst.onclick = () => {
            delete draft.values[r.id];
            if (r.mode === 'Depth') {
              rawInputs.__depthStart = '100';
              rawInputs.__depthScale = '';
              delete fieldErrors.__depthStart;
              delete fieldErrors.__depthScale;
            } else {
              rawInputs[r.id] = '';
              delete fieldErrors[r.id];
            }
            notify('draft');
            if (activeHost && activeHost.isConnected) paint(activeHost);
          };
          actWrap.append(rst);
        }
        tdAct.append(actWrap);
        tr.append(tdLg, tdName, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    if (pagerRef) pagerRef.update(tablePage, totalPages, saving);
    updateHeaderAndChip();
  }

  function paint(host) {
    if (!host) return;
    const t = et();
    host.replaceChildren();

    const sheet = BSUI.el('div', 'bsu-sheet');
    sheet.id = 'v1418';
    sheet.setAttribute('aria-labelledby', 'v1418Title');

    // No redundant second league <select> in the header: active league is auto-selected by the Hub card and shown as a badge.
    headerRef = BSUI.createEditorHeader({
      prefix: 'v1418',
      titleId: 'v1418Title',
      statusId: 'v1418Status',
      onId: 'v1418On',
      presetId: 'v1418Preset',
      badges: [
        { id: 'v1418Main', className: 'bsu-scope-badge' },
        { id: 'v1418ChangedChip', className: 'bsu-scope-badge' },
      ],
      showSaveActions: false,
      presets: [
        { value: 'default' },
        { value: 'lower_costs' },
      ],
      onToggle: checked => {
        draft.enabled = checked;
        updateHeaderAndChip();
        updatePreviewBlock();
        notify('draft');
      },
      onApplyPreset: val => applyPreset(val),
    });
    headerRef.localize({
      title: t.title,
      desc: t.desc,
      enable: t.on,
      presets: t.preset,
      presetsTitle: t.presetsTitle,
      presetLabels: {
        default: t.presetDefault,
        lower_costs: t.presetLowerCosts,
      },
    });
    if (headerRef.presetSel) headerRef.presetSel.value = selectedPreset;
    if (headerRef.onInput) {
      headerRef.onInput.checked = Boolean(draft.enabled);
      headerRef.onInput.disabled = saving;
    }
    sheet.append(headerRef.el);

    if (loading && !loaded) {
      const n = BSUI.createNotice({ tone: 'info' });
      n.set(t.loading, true);
      sheet.append(n.el);
      host.append(sheet);
      updateHeaderAndChip();
      return;
    }

    if (loadError && !loaded) {
      const n = BSUI.createNotice({
        tone: 'danger',
        role: 'alert',
        retryId: 'v1418Retry',
        onAction: () => ensureLoaded(true),
      });
      n.set(t.errLoad, true);
      if (n.actionBtn) n.actionBtn.textContent = t.retry;
      sheet.append(n.el);
      host.append(sheet);
      updateHeaderAndChip();
      return;
    }

    // Live calculation example card (always visible)
    const previewBox = BSUI.el('div', 'bsu-inspector');
    previewBox.id = 'v1418PreviewBox';
    const prevHead = BSUI.el('div', 'bsu-inspector-head');
    prevHead.append(
      BSUI.el('span', 'bsu-inspector-title', `${t.previewTitle} · ${t['lg_' + activeLeague] || activeLeague}`),
      BSUI.el('small', 'muted', t.baseNote)
    );
    const prevLines = BSUI.el('div', 'bsu-inspector-out');
    prevLines.id = 'v1418PreviewLines';
    previewBox.append(prevHead, prevLines);
    sheet.append(previewBox);

    const leagueHintText = activeLeague === 'heist' ? t.heistHint
      : activeLeague === 'legion' ? t.legionHint
      : activeLeague === 'incursion' ? t.incursionHint
      : activeLeague === 'settlers' ? t.settlersDustHint
      : '';
    if (leagueHintText) {
      const n = BSUI.createNotice({ tone: 'info' });
      n.set(leagueHintText, true);
      sheet.append(n.el);
    }

    // Active league parameters card
    activeCardRef = BSUI.createGroupCard({ id: 'v1418ActiveCard', titleId: 'v1418Second', fullWidth: true });
    activeCardRef.setHeader(`${t.second} · ${t['lg_' + activeLeague] || activeLeague}`);

    const leagueRows = ROWS_BY_LEAGUE.get(activeLeague) || [];
    const scalarRows = leagueRows.filter(r => r.mode !== 'Depth' && r.mode !== 'R');
    const depthRows = leagueRows.filter(r => r.mode === 'Depth');
    const roRows = leagueRows.filter(r => r.mode === 'R');

    if (scalarRows.length > 0) {
      const pGrid = BSUI.createGroupGrid();
      for (const r of scalarRows) pGrid.append(buildScalarFieldControl(r));
      activeCardRef.body.append(pGrid);
    }
    for (const r of roRows) activeCardRef.body.append(buildReadOnlyField(r));
    sheet.append(activeCardRef.el);

    for (const r of depthRows) sheet.append(buildDepthControl(r));

    const quotaWrap = buildQuotaSection();
    const curioWrap = buildCurioSection();
    if (activeLeague === 'heist') sheet.append(curioWrap);
    else if (activeLeague === 'settlers') sheet.append(quotaWrap);

    // Clean "All leagues" filterable table card (preserving filter, search & page across cards)
    const allCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = BSUI.el('details', 'bsu-table-details');
    allDet.id = 'v1418AllDetails';
    allDet.open = Boolean(detailsOpen.all);
    allDet.ontoggle = () => { detailsOpen.all = allDet.open; };
    allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1418AllSummary',
      titleId: 'v1418AllSumTitle',
      countId: 'v1418AllCount',
    });
    allSumUi.setTitle(t.allValues);
    const allSum = allSumUi.sumEl;

    const allDesc = BSUI.el('p', 'bsu-group-desc', t.allValuesDesc);
    const filterRow = BSUI.el('div', 'bsu-filter-bar');

    const catSel = document.createElement('select');
    catSel.id = 'v1418CatFilter';
    catSel.setAttribute('aria-label', t.category);
    const catAll = document.createElement('option');
    catAll.value = 'all';
    catAll.textContent = t.allCategories;
    catAll.selected = tableCategory === 'all';
    catSel.append(catAll);
    for (const lgId of LEAGUES) {
      const opt = document.createElement('option');
      opt.value = lgId;
      opt.textContent = t['lg_' + lgId] || lgId;
      if (tableCategory === lgId) opt.selected = true;
      catSel.append(opt);
    }
    catSel.onchange = () => {
      tableCategory = catSel.value;
      tablePage = 1;
      renderAllTableRows();
    };

    const qInp = document.createElement('input');
    qInp.id = 'v1418Query';
    qInp.type = 'search';
    qInp.placeholder = t.search;
    qInp.setAttribute('aria-label', t.search);
    qInp.value = searchQuery;
    qInp.oninput = () => {
      searchQuery = qInp.value;
      tablePage = 1;
      renderAllTableRows();
    };

    const chLbl = BSUI.el('label', 'chk-label');
    const chInp = document.createElement('input');
    chInp.id = 'v1418ChangedOnly';
    chInp.type = 'checkbox';
    chInp.checked = changedOnly;
    chInp.onchange = () => {
      changedOnly = Boolean(chInp.checked);
      tablePage = 1;
      renderAllTableRows();
    };
    chLbl.append(chInp, document.createTextNode(' ' + t.changedOnly));
    filterRow.append(catSel, qInp, chLbl);

    const reg = BSUI.el('div', 'bsu-table-region');
    reg.setAttribute('role', 'region');
    reg.setAttribute('aria-label', t.resultsRegion);
    reg.tabIndex = 0;

    const tbl = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const headTr = document.createElement('tr');
    for (const hTxt of [t.thLeague, t.thName, t.thValue, t.thAction]) {
      const th = document.createElement('th');
      th.scope = 'col';
      th.textContent = hTxt;
      headTr.append(th);
    }
    thead.append(headTr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1418Rows';
    tbl.append(thead, tbody);
    reg.append(tbl);

    pagerRef = BSUI.createPager({
      prevId: 'v1418PrevBtn',
      infoId: 'v1418PageOut',
      nextId: 'v1418NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTableRows(); } },
      onNext: () => { tablePage++; renderAllTableRows(); },
    });
    pagerRef.localize({ prev: t.prev, next: t.next });

    allDet.append(allSum, allDesc, filterRow, reg, pagerRef.el);
    allCard.append(allDet);
    sheet.append(allCard);

    // Other cross-league bonus rules inside collapsed details (#v1418More)
    const moreCard = BSUI.el('div', 'bsu-table-card');
    const moreDet = BSUI.el('details', 'bsu-table-details');
    moreDet.id = 'v1418MoreDetails';
    moreDet.open = Boolean(detailsOpen.more);
    moreDet.ontoggle = () => { detailsOpen.more = moreDet.open; };
    const moreSum = document.createElement('summary');
    moreSum.id = 'v1418More';
    moreSum.textContent = t.more;
    moreDet.append(moreSum);
    if (activeLeague !== 'settlers') moreDet.append(quotaWrap);
    if (activeLeague !== 'heist') moreDet.append(curioWrap);
    moreCard.append(moreDet);
    sheet.append(moreCard);

    host.append(sheet);
    updatePreviewBlock();
    renderAllTableRows();
    if (typeof BSUI !== 'undefined' && typeof BSUI.consumeFocusField === 'function') {
      BSUI.consumeFocusField(host);
    }
  }

  function renderTab(host, leagueId, tokenCheck) {
    activeHost = host;
    activeTokenCheck = tokenCheck || null;
    if (leagueId && LEAGUE_SET.has(leagueId)) activeLeague = leagueId;
    if (!loaded && !loading) {
      paint(host);
      ensureLoaded(false);
    } else {
      paint(host);
    }
  }

  if (typeof bsSync !== 'undefined') {
    bsSync.register(DOMAIN, {
      view: 'leagues',
      baseline: false,
      ensureLoaded: () => ensureLoaded(false),
      isLoaded: () => loaded,
      getDraft: () => draft,
      getSaved: () => saved,
      save: opts => save(opts),
      discard: () => discard(),
      dirtyCount: () => computeDirtyCount(),
      isDirty: () => computeDirtyCount() > 0,
      isLeagueDirty: lg => isLeagueDirty(lg),
      countActive: lg => computeActiveCount(lg),
      resetDraftToDefault,
      resetLeagueDraftToDefault,
    });
  }

  return {
    DOMAIN,
    LEAGUES,
    ROWS,
    renderTab,
    leave,
    ensureLoaded,
    save,
    discard,
    applyPreset,
    resetDraftToDefault,
    resetLeagueDraftToDefault,
    isLeagueDirty,
    getState: () => ({ loaded, version, activeLeague, tableCategory, searchQuery, changedOnly, tablePage, saved: cloneConfig(saved), draft: cloneConfig(draft), meta }),
    setDraftValue: (id, val) => {
      const spec = SPEC_BY_ID.get(id);
      if (!spec || spec.mode === 'R') return false;
      if (spec.mode === 'Depth') {
        if (val === null || val === undefined) {
          delete draft.values[id];
          rawInputs.__depthStart = '100';
          rawInputs.__depthScale = '';
        } else if (typeof val === 'object') {
          const st = Number(val.start) || 100;
          const sc = Number(val.scale) || 100;
          rawInputs.__depthStart = String(st);
          rawInputs.__depthScale = sc === 100 ? '' : String(sc);
          if (sc === 100) delete draft.values[id];
          else draft.values[id] = { start: st, scale: sc };
        }
        notify('draft');
        return true;
      }
      rawInputs[id] = val === null || val === undefined ? '' : String(val);
      if (rawInputs[id] === '') delete draft.values[id];
      else if (Number.isInteger(Number(rawInputs[id]))) draft.values[id] = Number(rawInputs[id]);
      notify('draft');
      return true;
    },
    setEnabled: on => { draft.enabled = Boolean(on); notify('draft'); },
    setQuota: patch => {
      Object.assign(draft.quota, patch || {});
      rawInputs.__quotaCount = String(draft.quota.count);
      notify('draft');
    },
    setQuotaDraft: patch => {
      Object.assign(draft.quota, patch || {});
      rawInputs.__quotaCount = String(draft.quota.count);
      notify('draft');
    },
    setCurio: patch => {
      Object.assign(draft.curio, patch || {});
      rawInputs.__curioCount = String(draft.curio.count);
      notify('draft');
    },
    setCurioDraft: patch => {
      Object.assign(draft.curio, patch || {});
      rawInputs.__curioCount = String(draft.curio.count);
      notify('draft');
    },
  };
})();

if (typeof window !== 'undefined') window.v14Encounters = v14Encounters;
