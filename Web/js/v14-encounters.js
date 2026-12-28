// Balance Studio V14-18 League Calculations & Rewards Hub tab & v14.encounters bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses apiRequest() exclusively, never resets studioSignal.
const V14_ENCOUNTERS_I18N = {
  ru: {
    btn: 'Расчёты лиг',
    title: 'Расчёты лиг',
    main: 'Лига',
    second: 'Затраты',
    more: 'Награды',
    quota: 'Бонус за квоту порта',
    curio: 'Витрина · минимум / замена',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetLowerCosts: 'Дешевле',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    category: 'Категория',
    allCategories: 'Все лиги',
    changedOnly: 'Только изменённые',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    atMost: 'Не больше',
    atMostPh: 'Без потолка',
    inheritPh: '100%',
    readOnlyTag: 'Только чтение',
    readOnlyHint: 'Этот расчёт доступен только для просмотра и не изменяется.',
    changedChip: (lgCnt, totalCnt) => `Изменено: ${lgCnt} (всего ${totalCnt})`,
    depthStartLbl: 'Порог глубины',
    depthScaleLbl: 'Наклон после порога, %',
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
    previewTitle: 'Пример следующего расчёта',
    previewOffNote: 'Переключатель выключен — ниже показан эффект черновика после включения.',
    prevAlertOut: (cur, delta, res) => `Тревога: ${cur} + шаг ${delta} → ${res} (отрицательный шаг и накопленное значение не масштабируются)`,
    prevLockOut: (s1, s10) => `Отсчёт с 20 с: 1 шаг × 1 с → ${s1} с · 10 шагов × 0,1 с → ${s10} с`,
    prevDelveOut: (s, bm, atS, ap, a100) => `Глубина ${s - 1}: ${bm}% · порог ${s}: ${atS}% · глубина ${s + 1}: ${ap}% · глубина ${s + 100}: ${a100}%`,
    prevDustOut: (d1, d2) => `Без пыли (1,0) → ${d1} · с пылью (2,0) → ${d2}`,
    prevLegionOut: (t135, t40) => `135 с → ${t135} с · 40 с → ${t40} с (минимум 30 с)`,
    prevBudgetOk: (lbl, cost, bal) => `${lbl}: цена ${cost} · хватает (остаток ${bal - cost})`,
    prevBudgetShort: (lbl, cost, bal, def) => `${lbl}: цена ${cost} · временно не хватает ${def} (остаток ${bal}, в пределах вместимости)`,
    prevBudgetCap: (lbl, cost, cap) => `${lbl}: непосильная цена ${cost} превышает предел ${cap}`,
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
    main: 'League',
    second: 'Costs',
    more: 'Rewards',
    quota: 'Port quota bonus',
    curio: 'Curio · minimum / replacement',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetLowerCosts: 'Lower costs',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    category: 'Category',
    allCategories: 'All leagues',
    changedOnly: 'Changed only',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    atMost: 'At most',
    atMostPh: 'No cap',
    inheritPh: '100%',
    readOnlyTag: 'Read only',
    readOnlyHint: 'This calculation is read-only and cannot be modified.',
    changedChip: (lgCnt, totalCnt) => `Changed: ${lgCnt} (total ${totalCnt})`,
    depthStartLbl: 'Breakpoint depth',
    depthScaleLbl: 'Slope after breakpoint, %',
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
    previewTitle: 'Next calculation preview',
    previewOffNote: 'Master toggle is off — preview shows draft effect once enabled.',
    prevAlertOut: (cur, delta, res) => `Alert: ${cur} + step ${delta} → ${res} (negative delta and accumulated alert stay unscaled)`,
    prevLockOut: (s1, s10) => `Lockdown from 20 s: 1 step × 1 s → ${s1} s · 10 steps × 0.1 s → ${s10} s`,
    prevDelveOut: (s, bm, atS, ap, a100) => `Depth ${s - 1}: ${bm}% · breakpoint ${s}: ${atS}% · depth ${s + 1}: ${ap}% · depth ${s + 100}: ${a100}%`,
    prevDustOut: (d1, d2) => `No dust (1.0) → ${d1} · with dust (2.0) → ${d2}`,
    prevLegionOut: (t135, t40) => `135 s → ${t135} s · 40 s → ${t40} s (minimum 30 s)`,
    prevBudgetOk: (lbl, cost, bal) => `${lbl}: cost ${cost} · affordable (balance left ${bal - cost})`,
    prevBudgetShort: (lbl, cost, bal, def) => `${lbl}: cost ${cost} · temporarily short by ${def} (balance ${bal}, within capacity)`,
    prevBudgetCap: (lbl, cost, cap) => `${lbl}: unaffordable cost ${cost} exceeds capacity ${cap}`,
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

  // Exact 45 encounter formulas owned by V14-18 (43 editable + 2 read-only R).
  const ROWS = [
    // 1. Heist (4)
    { id: 'heist_reveal_marker_cost', league: 'heist', i18n: 'r_heistReveal', mode: 'I1', min: 50, max: 150, base: 100, sample: 1200 },
    { id: 'heist_modifier_scaled_value', league: 'heist', i18n: 'r_heistMod', mode: 'P', min: 50, max: 150, base: 100, sample: 100 },
    { id: 'wave18_heist_alert_clamp_live', league: 'heist', i18n: 'r_heistAlert', mode: 'Alert', min: 50, max: 150, base: 100, sample: 0.1 },
    { id: 'wave18_heist_lockdown_tick_live', league: 'heist', i18n: 'r_heistLock', mode: 'Lock', min: 25, max: 300, base: 100, sample: 20 },
    // 2. Ritual (6)
    { id: 'ritual_altar_radius_cells', league: 'ritual', i18n: 'r_ritualRadius', mode: 'I1', min: 50, max: 150, base: 100, sample: 87 },
    { id: 'wave18_ritual_defer_cost_live', league: 'ritual', i18n: 'r_ritualDeferCost', mode: 'I', min: 50, max: 150, base: 100, sample: 450 },
    { id: 'wave18_ritual_defer_discount', league: 'ritual', i18n: 'r_ritualDeferDisc', mode: 'I1', min: 50, max: 150, base: 100, sample: 300 },
    { id: 'wave18_ritual_max_rerolls', league: 'ritual', i18n: 'r_ritualRerolls', mode: 'L', min: 1, max: 20, base: null, sample: 3 },
    { id: 'wave18_ritual_reroll_cost_live', league: 'ritual', i18n: 'r_ritualRerollCost', mode: 'I', min: 50, max: 150, base: 100, sample: 2000 },
    { id: 'wave18_ritual_tribute_of', league: 'ritual', i18n: 'r_ritualTribute', mode: 'I', min: 50, max: 150, base: 100, sample: 250 },
    // 3. Expedition (3)
    { id: 'wave18_expedition_blast_radius_live', league: 'expedition', i18n: 'r_expBlast', mode: 'C255', min: 50, max: 150, base: 100, sample: 60 },
    { id: 'wave18_expedition_fuse_scale', league: 'expedition', i18n: 'r_expFuse', mode: 'D4', min: 50, max: 150, base: 100, sample: 1.0 },
    { id: 'wave18_expedition_place_range_live', league: 'expedition', i18n: 'r_expRange', mode: 'P', min: 50, max: 150, base: 100, sample: 80 },
    // 4. Blight (3)
    { id: 'wave18_blight_tower_cost_live', league: 'blight', i18n: 'r_blightCost', mode: 'I', min: 50, max: 150, base: 100, sample: 150 },
    { id: 'wave18_blight_tower_more_mult', league: 'blight', i18n: 'r_blightDmg', mode: 'P', min: 50, max: 150, base: 100, sample: 1.0 },
    { id: 'blight_empower_aura_bonus', league: 'blight', i18n: 'r_blightAura', mode: 'P', min: 50, max: 150, base: 100, sample: 25 },
    // 5. Harvest (4)
    { id: 'wave18_harvest_lifeforce_roll', league: 'harvest', i18n: 'r_harvLife', mode: 'I', min: 50, max: 150, base: 100, sample: 80 },
    { id: 'harvest_blossom_drop_chance', league: 'harvest', i18n: 'r_harvBlossom', mode: 'C1', min: 50, max: 150, base: 100, sample: 0.2 },
    { id: 'harvest_grove_xp_scaled', league: 'harvest', i18n: 'r_harvXp', mode: 'I', min: 50, max: 150, base: 100, sample: 1000 },
    { id: 'harvest_tier_seed_chance', league: 'harvest', i18n: 'r_harvTier', mode: 'C1', min: 50, max: 150, base: 100, sample: 0.15 },
    // 6. Delve (7)
    { id: 'wave18_delve_pack_mult_live', league: 'delve', i18n: 'r_delvePack', mode: 'P', min: 50, max: 150, base: 100, sample: 1.5 },
    { id: 'wave18_delve_rail_finale_waves', league: 'delve', i18n: 'r_delveFinale', mode: 'R', min: null, max: null, base: null, sample: 4 },
    { id: 'delve_darkness_dps', league: 'delve', i18n: 'r_delveDark', mode: 'P', min: 50, max: 150, base: 100, sample: 100 },
    { id: 'delve_flare_duration_sec', league: 'delve', i18n: 'r_delveFlare', mode: 'T', min: 25, max: 300, base: 100, sample: 12 },
    { id: 'delve_light_radius', league: 'delve', i18n: 'r_delveLight', mode: 'P', min: 50, max: 150, base: 100, sample: 40 },
    { id: 'delve_dynamite_damage_pct', league: 'delve', i18n: 'r_delveDyn', mode: 'P', min: 50, max: 150, base: 100, sample: 150 },
    { id: 'delve_reward_depth_quantity_pct', league: 'delve', i18n: 'r_delveDepth', mode: 'Depth', min: 50, max: 150, base: 100, sample: 100 },
    // 7. Abyss (2)
    { id: 'wave18_abyss_spawn_chance_live', league: 'abyss', i18n: 'r_abyssChance', mode: 'C10000', min: 50, max: 150, base: 100, sample: 800 },
    { id: 'abyss_encounter_base_count', league: 'abyss', i18n: 'r_abyssCount', mode: 'I', min: 50, max: 150, base: 100, sample: 2 },
    // 8. Delirium (3)
    { id: 'wave18_delirium_splinter_gain_live', league: 'delirium', i18n: 'r_delirSplint', mode: 'I1', min: 50, max: 150, base: 100, sample: 4 },
    { id: 'delirium_fog_depth_pct', league: 'delirium', i18n: 'r_delirFog', mode: 'C100', min: 50, max: 150, base: 100, sample: 50 },
    { id: 'delirium_monster_depth_pct', league: 'delirium', i18n: 'r_delirMon', mode: 'C100', min: 50, max: 150, base: 100, sample: 40 },
    // 9. Ultimatum (4)
    { id: 'wave18_ultimatum_altar_life_live', league: 'ultimatum', i18n: 'r_ultLife', mode: 'I1', min: 50, max: 150, base: 100, sample: 50000 },
    { id: 'wave18_ultimatum_conquer_radius', league: 'ultimatum', i18n: 'r_ultRadius', mode: 'C30', min: 50, max: 150, base: 100, sample: 10 },
    { id: 'wave18_ultimatum_survival_live', league: 'ultimatum', i18n: 'r_ultSurv', mode: 'T3600', min: 25, max: 300, base: 100, sample: 20 },
    { id: 'ultimatum_exterminate_monster_count', league: 'ultimatum', i18n: 'r_ultExt', mode: 'I1', min: 50, max: 150, base: 100, sample: 24 },
    // 10. Betrayal (1)
    { id: 'betrayal_rank_after_release', league: 'betrayal', i18n: 'r_betrRank', mode: 'R', min: null, max: null, base: null, sample: 2 },
    // 11. Beyond (3)
    { id: 'beyond_boss_spawn_chance_pct', league: 'beyond', i18n: 'r_beyBoss', mode: 'C100', min: 50, max: 150, base: 100, sample: 20 },
    { id: 'beyond_merge_radius', league: 'beyond', i18n: 'r_beyMerge', mode: 'P', min: 50, max: 150, base: 100, sample: 40 },
    { id: 'beyond_portal_chance_pct', league: 'beyond', i18n: 'r_beyPortal', mode: 'C100', min: 50, max: 150, base: 100, sample: 15 },
    // 12. Torment (2)
    { id: 'torment_spirit_taper_less_pct', league: 'torment', i18n: 'r_tormTaper', mode: 'C100', min: 50, max: 150, base: 100, sample: -90, preserveNeg: true },
    { id: 'torment_spirit_touch_damage_taken_pct', league: 'torment', i18n: 'r_tormTouch', mode: 'P', min: 50, max: 150, base: 100, sample: 20 },
    // 13. Incursion (1)
    { id: 'wave18_incursion_kill_sec_live', league: 'incursion', i18n: 'r_incKill', mode: 'T', min: 25, max: 300, base: 100, sample: 1.0 },
    // 14. Legion (1)
    { id: 'legion_domain_timer_sec', league: 'legion', i18n: 'r_legDomain', mode: 'T1', min: 25, max: 300, base: 100, sample: 135, minPos: 30 },
    // 15. Settlers (1)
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
    leagues: [],
    rows: [],
    presets: [],
    ports: DEFAULT_PORTS,
    bonusItems: [],
    maxStack: {},
    maxAllowedStack: 40,
    curioModes: ['minimum', 'replace'],
  };
  let saved = makeDefaultConfig();
  let draft = makeDefaultConfig();
  let rawInputs = {};
  let fieldErrors = {};
  let activeLeague = 'heist';
  let selectedPreset = 'default';
  let previewOpen = false;
  let detailsOpen = { quota: false, curio: false, more: false, all: false };
  let searchQuery = '';
  let tableCategory = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let activeHost = null;
  let activeTokenCheck = null;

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

  function et() {
    return V14_ENCOUNTERS_I18N[curLang()] || V14_ENCOUNTERS_I18N.ru;
  }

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
          if (!/^-?\d+$/.test(startStr)) {
            errs.__depthStart = t.errDepthStart;
          } else {
            start = Number(startStr);
            if (!Number.isInteger(start) || start < 2 || start > 10000) errs.__depthStart = t.errDepthStart;
          }
        }
        if (scaleStr !== '') {
          if (!/^-?\d+$/.test(scaleStr)) {
            errs.__depthScale = t.errDepthScale;
          } else {
            const scale = Number(scaleStr);
            if (!Number.isInteger(scale) || scale < 50 || scale > 150) {
              errs.__depthScale = t.errDepthScale;
            } else if (scale !== 100 && !errs.__depthStart) {
              cleanValues[r.id] = { start, scale };
            }
          }
        }
        continue;
      }

      const rawStr = rawInputs[r.id] !== undefined
        ? String(rawInputs[r.id]).trim()
        : (draft.values[r.id] !== undefined ? String(draft.values[r.id]) : '');
      if (rawStr === '') continue;
      if (!/^-?\d+$/.test(rawStr)) {
        errs[r.id] = t.errInt(r.min, r.max);
        continue;
      }
      const iv = Number(rawStr);
      if (!Number.isInteger(iv) || iv < r.min || iv > r.max) {
        errs[r.id] = t.errInt(r.min, r.max);
        continue;
      }
      if (r.mode === 'L' || iv !== r.base) {
        cleanValues[r.id] = iv;
      }
    }

    // Validate Settlers Port Quota
    const qPort = draft.quota.port || null;
    const qItem = draft.quota.itemKey || null;
    const qMax = getMaxStackFor(qItem, false);
    const qCountStr = String(rawInputs.__quotaCount ?? draft.quota.count).trim();
    let qCount = 1;
    if (draft.quota.enabled && !qPort) errs.__quotaPort = t.errQuotaPort;
    if (draft.quota.enabled && !qItem) errs.__quotaItem = t.errQuotaItem;
    if (!/^\d+$/.test(qCountStr)) {
      errs.__quotaCount = t.errQuotaCount(qMax);
    } else {
      qCount = Number(qCountStr);
      if (!Number.isInteger(qCount) || qCount < 1 || qCount > qMax) {
        errs.__quotaCount = t.errQuotaCount(qMax);
      }
    }

    // Validate Grand Heist Curio
    const cMode = draft.curio.mode === 'replace' ? 'replace' : 'minimum';
    const cItem = draft.curio.itemKey || null;
    const cMax = getMaxStackFor(cItem, true);
    const cCountStr = String(rawInputs.__curioCount ?? draft.curio.count).trim();
    let cCount = 1;
    if (draft.curio.enabled && cMode === 'replace' && !cItem) errs.__curioItem = t.errCurioItem;
    if (!/^\d+$/.test(cCountStr)) {
      errs.__curioCount = t.errCurioCount(cMax);
    } else {
      cCount = Number(cCountStr);
      if (!Number.isInteger(cCount) || cCount < 1 || cCount > cMax) {
        errs.__curioCount = t.errCurioCount(cMax);
      }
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
    if (Boolean(saved.quota.enabled) !== Boolean(draft.quota.enabled)) return true;
    if ((saved.quota.port || null) !== (draft.quota.port || null)) return true;
    if ((saved.quota.itemKey || null) !== (draft.quota.itemKey || null)) return true;
    if (String(saved.quota.count) !== String(rawInputs.__quotaCount ?? draft.quota.count).trim()) return true;
    return false;
  }

  function isCurioDirty() {
    if (Boolean(saved.curio.enabled) !== Boolean(draft.curio.enabled)) return true;
    if (saved.curio.mode !== draft.curio.mode) return true;
    if ((saved.curio.itemKey || null) !== (draft.curio.itemKey || null)) return true;
    if (String(saved.curio.count) !== String(rawInputs.__curioCount ?? draft.curio.count).trim()) return true;
    return false;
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
    for (const r of ROWS) {
      if (isRowDirty(r)) diffs++;
    }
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
      // Never bind POST to view AbortSignal.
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

  function applyPreset(presetId) {
    selectedPreset = presetId;
    // Presets replace ONLY the sheet draft formula values and NEVER toggle 'enabled'.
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
      case 'I':
        return { before: String(base), after: String(Math.max(0, Math.round(base * p / 100))) };
      case 'I1':
        return { before: String(base), after: String(Math.max(1, Math.round(base * p / 100))) };
      case 'C1':
        return { before: String(base), after: String(Math.min(1, Math.max(0, Math.round(base * p * 100) / 10000))) };
      case 'C30':
        return { before: String(base), after: String(Math.min(30, Math.max(1, Math.round(base * p) / 100))) };
      case 'C100': {
        const lo = spec.preserveNeg ? -100 : 0;
        return { before: `${base}%`, after: `${Math.min(100, Math.max(lo, Math.round(base * p) / 100))}%` };
      }
      case 'C255':
        return { before: String(base), after: String(Math.min(255, Math.max(1, Math.floor(base * p / 100)))) };
      case 'C10000':
        return { before: `${(base / 100).toFixed(2)}%`, after: `${(Math.min(10000, Math.max(0, Math.round(base * p / 100))) / 100).toFixed(2)}%` };
      case 'D4': {
        const mul = curLang() === 'ru' ? '×' : 'x';
        return { before: `${base}${mul}`, after: `${Math.min(4, Math.max(0.1, Math.round(base * p) / 100))}${mul}` };
      }
      case 'B': {
        const mul = curLang() === 'ru' ? '×' : 'x';
        return { before: `${base}${mul}`, after: `${(1 + (base - 1) * p / 100).toFixed(2)}${mul}` };
      }
      default:
        return { before: String(base), after: String(base) };
    }
  }

  function updateChangedChip() {
    if (!activeHost) return;
    const chip = activeHost.querySelector('#v1418ChangedChip');
    if (!chip) return;
    const lgCnt = computeDraftChangedCount(activeLeague);
    const totalCnt = computeDraftChangedCount(null);
    chip.textContent = et().changedChip(lgCnt, totalCnt);
  }

  function updatePreviewBlock() {
    if (!activeHost) return;
    const box = activeHost.querySelector('#v1418PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = et();
    const body = box.querySelector('#v1418PreviewLines');
    if (!body) return;
    body.replaceChildren();

    const addLine = txt => {
      const div = document.createElement('div');
      div.textContent = txt;
      body.append(div);
    };

    if (!draft.enabled) {
      const note = document.createElement('small');
      note.className = 'muted';
      note.textContent = t.previewOffNote;
      body.append(note);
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
      const revBal = 1500;
      const revCap = 50000;
      addLine(revCost > revCap
        ? t.prevBudgetCap(t.r_heistReveal, revCost, revCap)
        : (revCost > revBal ? t.prevBudgetShort(t.r_heistReveal, revCost, revBal, revCost - revBal) : t.prevBudgetOk(t.r_heistReveal, revCost, revBal)));

      if (draft.curio.enabled) {
        const curItem = (meta?.bonusItems || []).find(x => x.itemKey === draft.curio.itemKey);
        const curName = curItem ? (curLang() === 'ru' ? curItem.nameRu : curItem.nameEn) : t.curioItemAny;
        addLine(draft.curio.mode === 'replace'
          ? t.prevCurioRep(draft.curio.count, curName)
          : t.prevCurioMin(draft.curio.count, curName));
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
      const t135 = Math.max(30, Math.round(135 * lp / 100));
      const t40 = Math.max(30, Math.round(40 * lp / 100));
      addLine(t.prevLegionOut(t135, t40));
      return;
    } else if (activeLeague === 'ritual') {
      const rerollPct = draft.values.wave18_ritual_reroll_cost_live ?? 100;
      const cost = Math.max(0, Math.round(2000 * rerollPct / 100));
      const bal = 2500;
      const cap = 20000;
      addLine(cost > cap
        ? t.prevBudgetCap(t.r_ritualRerollCost, cost, cap)
        : (cost > bal ? t.prevBudgetShort(t.r_ritualRerollCost, cost, bal, cost - bal) : t.prevBudgetOk(t.r_ritualRerollCost, cost, bal)));
    } else if (activeLeague === 'blight') {
      const costPct = draft.values.wave18_blight_tower_cost_live ?? 100;
      const cost = Math.max(0, Math.round(150 * costPct / 100));
      const bal = 200;
      const cap = 5000;
      addLine(cost > cap
        ? t.prevBudgetCap(t.r_blightCost, cost, cap)
        : (cost > bal ? t.prevBudgetShort(t.r_blightCost, cost, bal, cost - bal) : t.prevBudgetOk(t.r_blightCost, cost, bal)));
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
    const rawStr = rawInputs[spec.id] !== undefined ? rawInputs[spec.id] : '';
    const errText = fieldErrors[spec.id] || '';
    const isModified = rawStr !== '' && (spec.mode === 'L' || Number(rawStr) !== spec.base);

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.textContent = spec.mode === 'L' ? `${labelText} (${t.atMost})` : labelText;
    const rangeEl = document.createElement('small');
    rangeEl.className = 'muted';
    rangeEl.textContent = spec.mode === 'L' ? `${spec.min}–${spec.max}` : `${spec.min}–${spec.max}%`;
    head.append(nameEl, rangeEl);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const rng = document.createElement('input');
    rng.id = rangeId;
    rng.type = 'range';
    rng.min = String(spec.min);
    rng.max = String(spec.max);
    rng.step = '1';
    rng.value = String(draft.values[spec.id] !== undefined ? draft.values[spec.id] : (spec.base ?? spec.max));
    rng.disabled = saving;
    rng.setAttribute('aria-label', labelText);

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = String(spec.min);
    num.max = String(spec.max);
    num.step = '1';
    num.placeholder = spec.mode === 'L' ? t.atMostPh : t.inheritPh;
    num.value = rawStr;
    num.disabled = saving;
    num.setAttribute('aria-label', labelText);
    if (errText) {
      num.setAttribute('aria-invalid', 'true');
      num.setAttribute('aria-describedby', errId);
    }

    const resetSpan = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = !isModified;
    resetBtn.disabled = saving;
    resetBtn.setAttribute('aria-label', t.resetFieldAria(labelText));
    resetSpan.append(resetBtn);

    const errEl = document.createElement('small');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.textContent = errText;
    errEl.hidden = !errText;

    const applyRaw = valStr => {
      rawInputs[spec.id] = valStr;
      const trimmed = valStr.trim();
      if (trimmed === '') {
        delete draft.values[spec.id];
        rng.value = String(spec.base ?? spec.max);
        resetBtn.hidden = true;
      } else {
        const parsed = Number(trimmed);
        if (Number.isInteger(parsed)) {
          if (spec.mode !== 'L' && parsed === spec.base) {
            delete draft.values[spec.id];
            resetBtn.hidden = true;
          } else {
            draft.values[spec.id] = parsed;
            resetBtn.hidden = false;
          }
          if (parsed >= spec.min && parsed <= spec.max) rng.value = String(parsed);
        } else {
          resetBtn.hidden = false;
        }
      }
      const res = validateDraft(false);
      const nextErr = res.errors[spec.id] || '';
      fieldErrors[spec.id] = nextErr;
      errEl.textContent = nextErr;
      errEl.hidden = !nextErr;
      if (nextErr) {
        num.setAttribute('aria-invalid', 'true');
        num.setAttribute('aria-describedby', errId);
      } else {
        num.removeAttribute('aria-invalid');
        num.removeAttribute('aria-describedby');
      }
      updateChangedChip();
      updatePreviewBlock();
      renderAllTableRows();
      notify('draft');
    };

    rng.oninput = () => {
      num.value = rng.value;
      applyRaw(rng.value);
    };
    num.oninput = () => applyRaw(num.value);
    resetBtn.onclick = () => {
      num.value = '';
      applyRaw('');
    };

    controls.append(rng, num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function buildDepthControl(spec) {
    const t = et();
    const box = document.createElement('div');
    box.className = 'v14-card';

    const title = document.createElement('div');
    title.className = 'v14-tools';
    title.style.justifyContent = 'space-between';
    const titleStrong = document.createElement('strong');
    titleStrong.textContent = t[spec.i18n];
    const rstSpan = document.createElement('span');
    const rstBtn = document.createElement('button');
    rstBtn.type = 'button';
    rstBtn.className = 'btn-sm';
    rstBtn.textContent = '↺';
    rstBtn.hidden = draft.values[spec.id] === undefined;
    rstBtn.disabled = saving;
    rstBtn.setAttribute('aria-label', t.resetFieldAria(t[spec.i18n]));
    rstSpan.append(rstBtn);
    title.append(titleStrong, rstSpan);

    const hint = document.createElement('p');
    hint.className = 'muted';
    hint.textContent = t.depthHint;

    const row = document.createElement('div');
    row.className = 'v14-row';

    // Leaf 1: start (2..10000)
    const startLbl = document.createElement('label');
    startLbl.setAttribute('for', 'v1418DepthStart');
    startLbl.textContent = `${t.depthStartLbl} (2–10000)`;
    const startInp = document.createElement('input');
    startInp.id = 'v1418DepthStart';
    startInp.type = 'number';
    startInp.min = '2';
    startInp.max = '10000';
    startInp.step = '1';
    startInp.value = String(rawInputs.__depthStart ?? (draft.values[spec.id]?.start ?? 100));
    startInp.disabled = saving;
    const startErr = document.createElement('small');
    startErr.id = 'v1418DepthStartErr';
    startErr.className = 'muted';
    startErr.setAttribute('role', 'alert');
    startErr.textContent = fieldErrors.__depthStart || '';
    startErr.hidden = !fieldErrors.__depthStart;
    if (fieldErrors.__depthStart) {
      startInp.setAttribute('aria-invalid', 'true');
      startInp.setAttribute('aria-describedby', 'v1418DepthStartErr');
    }
    startLbl.append(startInp, startErr);

    // Leaf 2: scale (50..150%)
    const scaleLbl = document.createElement('label');
    scaleLbl.setAttribute('for', 'v1418DepthScale');
    scaleLbl.textContent = `${t.depthScaleLbl} (50–150%)`;
    const scaleCtrl = document.createElement('div');
    scaleCtrl.className = 'v14-tools';
    const scaleRng = document.createElement('input');
    scaleRng.id = 'v1418DepthScaleRng';
    scaleRng.type = 'range';
    scaleRng.min = '50';
    scaleRng.max = '150';
    scaleRng.step = '1';
    scaleRng.value = String(draft.values[spec.id]?.scale ?? 100);
    scaleRng.disabled = saving;
    scaleRng.setAttribute('aria-label', t.depthScaleLbl);
    const scaleInp = document.createElement('input');
    scaleInp.id = 'v1418DepthScale';
    scaleInp.type = 'number';
    scaleInp.min = '50';
    scaleInp.max = '150';
    scaleInp.step = '1';
    scaleInp.placeholder = t.inheritPh;
    scaleInp.value = String(rawInputs.__depthScale ?? (draft.values[spec.id]?.scale ?? ''));
    scaleInp.disabled = saving;
    const scaleErr = document.createElement('small');
    scaleErr.id = 'v1418DepthScaleErr';
    scaleErr.className = 'muted';
    scaleErr.setAttribute('role', 'alert');
    scaleErr.textContent = fieldErrors.__depthScale || '';
    scaleErr.hidden = !fieldErrors.__depthScale;
    if (fieldErrors.__depthScale) {
      scaleInp.setAttribute('aria-invalid', 'true');
      scaleInp.setAttribute('aria-describedby', 'v1418DepthScaleErr');
    }
    scaleCtrl.append(scaleRng, scaleInp);
    scaleLbl.append(scaleCtrl, scaleErr);

    const syncDepth = () => {
      rawInputs.__depthStart = startInp.value;
      rawInputs.__depthScale = scaleInp.value;
      const stNum = Number(startInp.value.trim());
      const scStr = scaleInp.value.trim();
      const scNum = Number(scStr);
      if (scStr === '' || (Number.isInteger(scNum) && scNum === 100)) {
        delete draft.values[spec.id];
        scaleRng.value = '100';
        rstBtn.hidden = true;
      } else if (Number.isInteger(stNum) && Number.isInteger(scNum)) {
        draft.values[spec.id] = { start: stNum, scale: scNum };
        if (scNum >= 50 && scNum <= 150) scaleRng.value = String(scNum);
        rstBtn.hidden = false;
      } else {
        rstBtn.hidden = false;
      }
      const res = validateDraft(false);
      fieldErrors.__depthStart = res.errors.__depthStart || '';
      fieldErrors.__depthScale = res.errors.__depthScale || '';
      startErr.textContent = fieldErrors.__depthStart;
      startErr.hidden = !fieldErrors.__depthStart;
      scaleErr.textContent = fieldErrors.__depthScale;
      scaleErr.hidden = !fieldErrors.__depthScale;
      if (fieldErrors.__depthStart) {
        startInp.setAttribute('aria-invalid', 'true');
        startInp.setAttribute('aria-describedby', 'v1418DepthStartErr');
      } else {
        startInp.removeAttribute('aria-invalid');
        startInp.removeAttribute('aria-describedby');
      }
      if (fieldErrors.__depthScale) {
        scaleInp.setAttribute('aria-invalid', 'true');
        scaleInp.setAttribute('aria-describedby', 'v1418DepthScaleErr');
      } else {
        scaleInp.removeAttribute('aria-invalid');
        scaleInp.removeAttribute('aria-describedby');
      }
      updateChangedChip();
      updatePreviewBlock();
      renderAllTableRows();
      notify('draft');
    };

    startInp.oninput = syncDepth;
    scaleInp.oninput = syncDepth;
    scaleRng.oninput = () => { scaleInp.value = scaleRng.value; syncDepth(); };
    rstBtn.onclick = () => {
      startInp.value = '100';
      scaleInp.value = '';
      syncDepth();
    };

    row.append(startLbl, scaleLbl);
    box.append(title, hint, row);
    return box;
  }

  function buildReadOnlyField(spec) {
    const t = et();
    const wrap = document.createElement('div');
    wrap.className = 'v14-tools';
    wrap.setAttribute('data-v1418-readonly', '1');
    const txt = document.createElement('span');
    txt.textContent = `${t[spec.i18n]} · ${t.readOnlyTag}`;
    const note = document.createElement('small');
    note.className = 'muted';
    note.textContent = t.readOnlyHint;
    wrap.append(txt, note);
    return wrap;
  }

  function buildQuotaSection() {
    const t = et();
    const det = document.createElement('details');
    det.id = 'v1418QuotaDetails';
    det.open = Boolean(detailsOpen.quota);
    det.ontoggle = () => { detailsOpen.quota = det.open; };

    const sum = document.createElement('summary');
    sum.id = 'v1418Quota';
    sum.textContent = t.quota;

    const hint = document.createElement('p');
    hint.className = 'muted';
    hint.textContent = t.quotaHint;

    const tools = document.createElement('div');
    tools.className = 'v14-tools';
    const chkLbl = document.createElement('label');
    const chk = document.createElement('input');
    chk.id = 'v1418QuotaOn';
    chk.type = 'checkbox';
    chk.checked = Boolean(draft.quota.enabled);
    chk.disabled = saving;
    chk.onchange = () => {
      draft.quota.enabled = Boolean(chk.checked);
      updateChangedChip();
      updatePreviewBlock();
      notify('draft');
    };
    chkLbl.append(chk, document.createTextNode(' ' + t.quotaEnable));
    tools.append(chkLbl);

    const row = document.createElement('div');
    row.className = 'v14-row';

    // Port select
    const portLbl = document.createElement('label');
    portLbl.setAttribute('for', 'v1418QuotaPort');
    portLbl.textContent = t.quotaPort;
    const portSel = document.createElement('select');
    portSel.id = 'v1418QuotaPort';
    portSel.disabled = saving;
    const portNone = document.createElement('option');
    portNone.value = '';
    portNone.textContent = t.quotaPortNone;
    portSel.append(portNone);
    for (const p of getPorts()) {
      const opt = document.createElement('option');
      opt.value = p.id;
      opt.textContent = curLang() === 'ru' ? p.nameRu : p.nameEn;
      if (draft.quota.port === p.id) opt.selected = true;
      portSel.append(opt);
    }
    const portErr = document.createElement('small');
    portErr.id = 'v1418QuotaPortErr';
    portErr.className = 'muted';
    portErr.setAttribute('role', 'alert');
    portErr.textContent = fieldErrors.__quotaPort || '';
    portErr.hidden = !fieldErrors.__quotaPort;
    if (fieldErrors.__quotaPort) {
      portSel.setAttribute('aria-invalid', 'true');
      portSel.setAttribute('aria-describedby', 'v1418QuotaPortErr');
    }
    portSel.onchange = () => {
      draft.quota.port = portSel.value || null;
      const res = validateDraft(false);
      fieldErrors.__quotaPort = res.errors.__quotaPort || '';
      portErr.textContent = fieldErrors.__quotaPort;
      portErr.hidden = !fieldErrors.__quotaPort;
      updateChangedChip();
      updatePreviewBlock();
      notify('draft');
    };
    portLbl.append(portSel, portErr);

    // Currency select
    const itemLbl = document.createElement('label');
    itemLbl.setAttribute('for', 'v1418QuotaItem');
    itemLbl.textContent = t.quotaItem;
    const itemSel = document.createElement('select');
    itemSel.id = 'v1418QuotaItem';
    itemSel.disabled = saving;
    const itemNone = document.createElement('option');
    itemNone.value = '';
    itemNone.textContent = t.quotaItemNone;
    itemSel.append(itemNone);
    for (const it of (meta?.bonusItems || [])) {
      const opt = document.createElement('option');
      opt.value = it.itemKey;
      opt.textContent = curLang() === 'ru' ? it.nameRu : it.nameEn;
      if (draft.quota.itemKey === it.itemKey) opt.selected = true;
      itemSel.append(opt);
    }
    const itemErr = document.createElement('small');
    itemErr.id = 'v1418QuotaItemErr';
    itemErr.className = 'muted';
    itemErr.setAttribute('role', 'alert');
    itemErr.textContent = fieldErrors.__quotaItem || '';
    itemErr.hidden = !fieldErrors.__quotaItem;
    if (fieldErrors.__quotaItem) {
      itemSel.setAttribute('aria-invalid', 'true');
      itemSel.setAttribute('aria-describedby', 'v1418QuotaItemErr');
    }
    itemLbl.append(itemSel, itemErr);

    // Stack count
    const qMax = getMaxStackFor(draft.quota.itemKey, false);
    const cntLbl = document.createElement('label');
    cntLbl.setAttribute('for', 'v1418QuotaCount');
    const cntTitle = document.createElement('span');
    cntTitle.textContent = t.quotaCount;
    const cntMaxEl = document.createElement('small');
    cntMaxEl.className = 'muted';
    cntMaxEl.textContent = draft.quota.itemKey ? t.maxStackHint(qMax) : '';
    const cntInp = document.createElement('input');
    cntInp.id = 'v1418QuotaCount';
    cntInp.type = 'number';
    cntInp.min = '1';
    cntInp.max = String(qMax);
    cntInp.step = '1';
    cntInp.value = String(rawInputs.__quotaCount ?? draft.quota.count);
    cntInp.disabled = saving;
    const cntErr = document.createElement('small');
    cntErr.id = 'v1418QuotaCountErr';
    cntErr.className = 'muted';
    cntErr.setAttribute('role', 'alert');
    cntErr.textContent = fieldErrors.__quotaCount || '';
    cntErr.hidden = !fieldErrors.__quotaCount;
    if (fieldErrors.__quotaCount) {
      cntInp.setAttribute('aria-invalid', 'true');
      cntInp.setAttribute('aria-describedby', 'v1418QuotaCountErr');
    }

    const syncQuotaCount = () => {
      rawInputs.__quotaCount = cntInp.value;
      const n = Number(cntInp.value.trim());
      if (Number.isInteger(n) && n >= 1) draft.quota.count = n;
      const res = validateDraft(false);
      fieldErrors.__quotaCount = res.errors.__quotaCount || '';
      cntErr.textContent = fieldErrors.__quotaCount;
      cntErr.hidden = !fieldErrors.__quotaCount;
      if (fieldErrors.__quotaCount) {
        cntInp.setAttribute('aria-invalid', 'true');
        cntInp.setAttribute('aria-describedby', 'v1418QuotaCountErr');
      } else {
        cntInp.removeAttribute('aria-invalid');
        cntInp.removeAttribute('aria-describedby');
      }
      updateChangedChip();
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
    cntLbl.append(cntTitle, cntMaxEl, cntInp, cntErr);

    row.append(portLbl, itemLbl, cntLbl);
    det.append(sum, hint, tools, row);
    return det;
  }

  function buildCurioSection() {
    const t = et();
    const det = document.createElement('details');
    det.id = 'v1418CurioDetails';
    det.open = Boolean(detailsOpen.curio);
    det.ontoggle = () => { detailsOpen.curio = det.open; };

    const sum = document.createElement('summary');
    sum.id = 'v1418Curio';
    sum.textContent = t.curio;

    const hint = document.createElement('p');
    hint.className = 'muted';
    hint.textContent = t.curioHint;

    const tools = document.createElement('div');
    tools.className = 'v14-tools';
    const chkLbl = document.createElement('label');
    const chk = document.createElement('input');
    chk.id = 'v1418CurioOn';
    chk.type = 'checkbox';
    chk.checked = Boolean(draft.curio.enabled);
    chk.disabled = saving;
    chk.onchange = () => {
      draft.curio.enabled = Boolean(chk.checked);
      updateChangedChip();
      updatePreviewBlock();
      notify('draft');
    };
    chkLbl.append(chk, document.createTextNode(' ' + t.curioEnable));
    tools.append(chkLbl);

    const row = document.createElement('div');
    row.className = 'v14-row';

    // Mode select
    const modeLbl = document.createElement('label');
    modeLbl.setAttribute('for', 'v1418CurioMode');
    modeLbl.textContent = t.curioMode;
    const modeSel = document.createElement('select');
    modeSel.id = 'v1418CurioMode';
    modeSel.disabled = saving;
    const optMin = document.createElement('option');
    optMin.value = 'minimum';
    optMin.textContent = t.curioModeMin;
    optMin.selected = draft.curio.mode !== 'replace';
    const optRep = document.createElement('option');
    optRep.value = 'replace';
    optRep.textContent = t.curioModeReplace;
    optRep.selected = draft.curio.mode === 'replace';
    modeSel.append(optMin, optRep);
    modeLbl.append(modeSel);

    // Item select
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
    const itemErr = document.createElement('small');
    itemErr.id = 'v1418CurioItemErr';
    itemErr.className = 'muted';
    itemErr.setAttribute('role', 'alert');
    itemErr.textContent = fieldErrors.__curioItem || '';
    itemErr.hidden = !fieldErrors.__curioItem;
    if (fieldErrors.__curioItem) {
      itemSel.setAttribute('aria-invalid', 'true');
      itemSel.setAttribute('aria-describedby', 'v1418CurioItemErr');
    }
    itemLbl.append(itemSel, itemErr);

    // Count input
    const cMax = getMaxStackFor(draft.curio.itemKey, true);
    const cntLbl = document.createElement('label');
    cntLbl.setAttribute('for', 'v1418CurioCount');
    const cntTitle = document.createElement('span');
    cntTitle.textContent = t.curioCount;
    const cntMaxEl = document.createElement('small');
    cntMaxEl.className = 'muted';
    cntMaxEl.textContent = t.maxStackHint(cMax);
    const cntInp = document.createElement('input');
    cntInp.id = 'v1418CurioCount';
    cntInp.type = 'number';
    cntInp.min = '1';
    cntInp.max = String(cMax);
    cntInp.step = '1';
    cntInp.value = String(rawInputs.__curioCount ?? draft.curio.count);
    cntInp.disabled = saving;
    const cntErr = document.createElement('small');
    cntErr.id = 'v1418CurioCountErr';
    cntErr.className = 'muted';
    cntErr.setAttribute('role', 'alert');
    cntErr.textContent = fieldErrors.__curioCount || '';
    cntErr.hidden = !fieldErrors.__curioCount;
    if (fieldErrors.__curioCount) {
      cntInp.setAttribute('aria-invalid', 'true');
      cntInp.setAttribute('aria-describedby', 'v1418CurioCountErr');
    }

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
      if (fieldErrors.__curioCount) {
        cntInp.setAttribute('aria-invalid', 'true');
        cntInp.setAttribute('aria-describedby', 'v1418CurioCountErr');
      } else {
        cntInp.removeAttribute('aria-invalid');
        cntInp.removeAttribute('aria-describedby');
      }
      updateChangedChip();
      updatePreviewBlock();
      notify('draft');
    };

    modeSel.onchange = () => {
      draft.curio.mode = modeSel.value === 'replace' ? 'replace' : 'minimum';
      syncCurio();
    };
    itemSel.onchange = () => {
      draft.curio.itemKey = itemSel.value || null;
      syncCurio();
    };
    cntInp.oninput = syncCurio;
    cntLbl.append(cntTitle, cntMaxEl, cntInp, cntErr);

    row.append(modeLbl, itemLbl, cntLbl);
    det.append(sum, hint, tools, row);
    return det;
  }

  function renderAllTableRows() {
    if (!activeHost) return;
    const tbody = activeHost.querySelector('#v1418Rows');
    const pagerOut = activeHost.querySelector('#v1418PageOut');
    const prevBtn = activeHost.querySelector('#v1418PrevBtn');
    const nextBtn = activeHost.querySelector('#v1418NextBtn');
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
        const tdLg = document.createElement('td');
        tdLg.textContent = t['lg_' + r.league] || r.league;

        const tdName = document.createElement('td');
        tdName.textContent = t[r.i18n];

        const tdVal = document.createElement('td');
        const curVal = draft.values[r.id];
        if (r.mode === 'R') {
          tdVal.textContent = t.readOnlyTag;
        } else if (r.mode === 'Depth') {
          tdVal.textContent = curVal ? `>${curVal.start}: ${curVal.scale}%` : '100%';
        } else if (r.mode === 'L') {
          tdVal.textContent = curVal === undefined ? t.atMostPh : `${t.atMost} ${curVal}`;
        } else {
          tdVal.textContent = curVal === undefined ? '100%' : `${curVal}%`;
        }

        const tdAct = document.createElement('td');
        const actWrap = document.createElement('div');
        actWrap.className = 'v14-tools';
        if (r.league !== activeLeague) {
          const openBtn = document.createElement('button');
          openBtn.type = 'button';
          openBtn.className = 'btn-sm';
          openBtn.textContent = t.openLeagueCardBtn;
          openBtn.onclick = () => {
            if (typeof openLeagueCard === 'function') openLeagueCard(r.league, 'calculations', '#v1418Title');
            else { activeLeague = r.league; paint(activeHost); }
          };
          actWrap.append(openBtn);
        }
        if (r.mode !== 'R') {
          const span = document.createElement('span');
          const rst = document.createElement('button');
          rst.type = 'button';
          rst.className = 'btn-sm';
          rst.textContent = '↺';
          rst.hidden = curVal === undefined;
          rst.disabled = saving;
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
          span.append(rst);
          actWrap.append(span);
        }
        tdAct.append(actWrap);

        tr.append(tdLg, tdName, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    if (pagerOut) pagerOut.textContent = `${tablePage} / ${totalPages}`;
    if (prevBtn) prevBtn.disabled = tablePage <= 1;
    if (nextBtn) nextBtn.disabled = tablePage >= totalPages;
    updateChangedChip();
  }

  function paint(host) {
    if (!host) return;
    const t = et();
    host.replaceChildren();

    const card = document.createElement('div');
    card.className = 'v14-card';
    card.id = 'v1418';
    card.setAttribute('aria-labelledby', 'v1418Title');

    const titleRow = document.createElement('div');
    titleRow.className = 'v14-tools';
    titleRow.style.justifyContent = 'space-between';

    const titleEl = document.createElement('h2');
    titleEl.id = 'v1418Title';
    titleEl.tabIndex = -1;
    titleEl.textContent = t.title;

    const badgesWrap = document.createElement('div');
    badgesWrap.className = 'v14-tools';
    const changedChip = document.createElement('span');
    changedChip.id = 'v1418ChangedChip';
    changedChip.className = 'badge';
    changedChip.textContent = t.changedChip(computeDraftChangedCount(activeLeague), computeDraftChangedCount(null));
    const noteBadge = document.createElement('span');
    noteBadge.className = 'badge';
    noteBadge.textContent = t.baseNote;
    badgesWrap.append(changedChip, noteBadge);

    titleRow.append(titleEl, badgesWrap);
    card.append(titleRow);

    if (loading && !loaded) {
      const p = document.createElement('p');
      p.className = 'muted';
      p.textContent = t.loading;
      card.append(p);
      host.append(card);
      return;
    }

    if (loadError && !loaded) {
      const errWrap = document.createElement('div');
      errWrap.className = 'v14-tools';
      const msg = document.createElement('span');
      msg.textContent = t.errLoad;
      const retryBtn = document.createElement('button');
      retryBtn.type = 'button';
      retryBtn.className = 'btn-sm';
      retryBtn.textContent = t.retry;
      retryBtn.onclick = () => ensureLoaded(true);
      errWrap.append(msg, retryBtn);
      card.append(errWrap);
      host.append(card);
      return;
    }

    // Top controls: Enable + Preset + Preview + League selector (#v1418Main)
    const tools = document.createElement('div');
    tools.className = 'v14-tools';

    const onLabel = document.createElement('label');
    const onInput = document.createElement('input');
    onInput.id = 'v1418On';
    onInput.type = 'checkbox';
    onInput.checked = Boolean(draft.enabled);
    onInput.disabled = saving;
    onInput.onchange = () => {
      draft.enabled = Boolean(onInput.checked);
      updatePreviewBlock();
      notify('draft');
    };
    onLabel.append(onInput, document.createTextNode(' ' + t.on));

    const lgLabel = document.createElement('label');
    lgLabel.setAttribute('for', 'v1418LeagueSel');
    const lgSpan = document.createElement('span');
    lgSpan.id = 'v1418Main';
    lgSpan.textContent = t.main;
    const lgSel = document.createElement('select');
    lgSel.id = 'v1418LeagueSel';
    lgSel.disabled = saving;
    for (const lgId of LEAGUES) {
      const opt = document.createElement('option');
      opt.value = lgId;
      opt.textContent = t['lg_' + lgId] || lgId;
      if (lgId === activeLeague) opt.selected = true;
      lgSel.append(opt);
    }
    lgSel.onchange = () => {
      const nextLg = LEAGUE_SET.has(lgSel.value) ? lgSel.value : 'heist';
      activeLeague = nextLg;
      if (typeof openLeagueCard === 'function') openLeagueCard(nextLg, 'calculations', '#v1418Title');
      else paint(host);
    };
    lgLabel.append(lgSpan, document.createTextNode(' '), lgSel);

    const presetLabel = document.createElement('label');
    presetLabel.setAttribute('for', 'v1418Preset');
    presetLabel.textContent = t.preset + ' ';
    const presetSel = document.createElement('select');
    presetSel.id = 'v1418Preset';
    presetSel.disabled = saving;
    const optDef = document.createElement('option');
    optDef.value = 'default';
    optDef.textContent = t.presetDefault;
    optDef.selected = selectedPreset === 'default';
    const optLow = document.createElement('option');
    optLow.value = 'lower_costs';
    optLow.textContent = t.presetLowerCosts;
    optLow.selected = selectedPreset === 'lower_costs';
    presetSel.append(optDef, optLow);
    presetSel.onchange = () => applyPreset(presetSel.value);
    presetLabel.append(presetSel);

    const previewBtn = document.createElement('button');
    previewBtn.type = 'button';
    previewBtn.id = 'v1418PreviewBtn';
    previewBtn.className = 'btn-sm';
    previewBtn.textContent = t.preview;
    previewBtn.onclick = () => {
      previewOpen = !previewOpen;
      updatePreviewBlock();
    };

    tools.append(onLabel, lgLabel, presetLabel, previewBtn);
    card.append(tools);

    // Preview box
    const previewBox = document.createElement('div');
    previewBox.id = 'v1418PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = !previewOpen;
    const prevTitle = document.createElement('strong');
    prevTitle.textContent = t.previewTitle;
    const prevLines = document.createElement('div');
    prevLines.id = 'v1418PreviewLines';
    previewBox.append(prevTitle, prevLines);
    card.append(previewBox);

    // Active league contextual hint
    const leagueHintText = activeLeague === 'heist' ? t.heistHint
      : activeLeague === 'legion' ? t.legionHint
      : activeLeague === 'incursion' ? t.incursionHint
      : activeLeague === 'settlers' ? t.settlersDustHint
      : '';
    if (leagueHintText) {
      const lh = document.createElement('p');
      lh.className = 'muted';
      lh.textContent = leagueHintText;
      card.append(lh);
    }

    // Active league parameters (#v1418Second heading + strictly this league's 1..7 rows)
    const secHead = document.createElement('h3');
    secHead.id = 'v1418Second';
    secHead.textContent = t.second;
    card.append(secHead);

    const leagueRows = ROWS_BY_LEAGUE.get(activeLeague) || [];
    const scalarRows = leagueRows.filter(r => r.mode !== 'Depth' && r.mode !== 'R');
    const depthRows = leagueRows.filter(r => r.mode === 'Depth');
    const roRows = leagueRows.filter(r => r.mode === 'R');

    if (scalarRows.length > 0) {
      const grid = document.createElement('div');
      grid.className = 'v14-row';
      for (const r of scalarRows) {
        grid.append(buildScalarFieldControl(r));
      }
      card.append(grid);
    }

    for (const r of depthRows) {
      card.append(buildDepthControl(r));
    }

    for (const r of roRows) {
      card.append(buildReadOnlyField(r));
    }

    // Context-primary special bonus directly under active league (closed details)
    const quotaDet = buildQuotaSection();
    const curioDet = buildCurioSection();
    if (activeLeague === 'heist') card.append(curioDet);
    else if (activeLeague === 'settlers') card.append(quotaDet);

    // Closed Rewards & All 45 values details (#v1418More)
    const moreDet = document.createElement('details');
    moreDet.id = 'v1418MoreDetails';
    moreDet.open = Boolean(detailsOpen.more);
    moreDet.ontoggle = () => { detailsOpen.more = moreDet.open; };
    const moreSum = document.createElement('summary');
    moreSum.id = 'v1418More';
    moreSum.textContent = t.more;
    moreDet.append(moreSum);

    if (activeLeague !== 'settlers') moreDet.append(quotaDet);
    if (activeLeague !== 'heist') moreDet.append(curioDet);

    // Searchable 45-row all-values table inside closed details (12 rows/page)
    const allDet = document.createElement('details');
    allDet.id = 'v1418AllDetails';
    allDet.open = Boolean(detailsOpen.all);
    allDet.ontoggle = () => { detailsOpen.all = allDet.open; };
    const allSum = document.createElement('summary');
    allSum.textContent = t.allValues;

    const filterRow = document.createElement('div');
    filterRow.className = 'v14-tools';

    const catLbl = document.createElement('label');
    catLbl.setAttribute('for', 'v1418CatFilter');
    catLbl.textContent = t.category + ' ';
    const catSel = document.createElement('select');
    catSel.id = 'v1418CatFilter';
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
    catLbl.append(catSel);

    const qLbl = document.createElement('label');
    qLbl.setAttribute('for', 'v1418Query');
    qLbl.textContent = t.search + ' ';
    const qInp = document.createElement('input');
    qInp.id = 'v1418Query';
    qInp.type = 'search';
    qInp.value = searchQuery;
    qInp.oninput = () => {
      searchQuery = qInp.value;
      tablePage = 1;
      renderAllTableRows();
    };
    qLbl.append(qInp);

    const chLbl = document.createElement('label');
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
    filterRow.append(catLbl, qLbl, chLbl);

    const reg = document.createElement('div');
    reg.setAttribute('role', 'region');
    reg.setAttribute('aria-label', t.resultsRegion);
    reg.tabIndex = 0;

    const tbl = document.createElement('table');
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

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.id = 'v1418PrevBtn';
    prevBtn.className = 'btn-sm';
    prevBtn.textContent = t.prev;
    prevBtn.onclick = () => { if (tablePage > 1) { tablePage--; renderAllTableRows(); } };
    const pageOut = document.createElement('output');
    pageOut.id = 'v1418PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    const nextBtn = document.createElement('button');
    nextBtn.type = 'button';
    nextBtn.id = 'v1418NextBtn';
    nextBtn.className = 'btn-sm';
    nextBtn.textContent = t.next;
    nextBtn.onclick = () => { tablePage++; renderAllTableRows(); };
    pager.append(prevBtn, pageOut, nextBtn);

    allDet.append(allSum, filterRow, reg, pager);
    moreDet.append(allDet);
    card.append(moreDet);

    host.append(card);
    updatePreviewBlock();
    renderAllTableRows();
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
    ensureLoaded,
    save,
    discard,
    applyPreset,
    resetDraftToDefault,
    resetLeagueDraftToDefault,
    isLeagueDirty,
    getState: () => ({ loaded, version, activeLeague, saved: cloneConfig(saved), draft: cloneConfig(draft), meta }),
    setDraftValue: (id, val) => {
      const spec = SPEC_BY_ID.get(id);
      if (!spec || spec.mode === 'R') return false;
      if (spec.mode === 'Depth') {
        if (!val || typeof val !== 'object') {
          delete draft.values[id];
          rawInputs.__depthStart = '100';
          rawInputs.__depthScale = '';
        } else {
          const st = Number.isInteger(Number(val.start)) ? Number(val.start) : 100;
          const sc = Number.isInteger(Number(val.scale)) ? Number(val.scale) : 100;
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
      else if (Number.isInteger(Number(rawInputs[id]))) {
        const iv = Number(rawInputs[id]);
        if (spec.mode !== 'L' && iv === spec.base) delete draft.values[id];
        else draft.values[id] = iv;
      }
      notify('draft');
      return true;
    },
    setQuotaDraft: patch => {
      if (!patch || typeof patch !== 'object') return;
      if ('enabled' in patch) draft.quota.enabled = Boolean(patch.enabled);
      if ('port' in patch) draft.quota.port = patch.port || null;
      if ('itemKey' in patch) draft.quota.itemKey = patch.itemKey || null;
      if ('count' in patch) {
        const n = Number(patch.count);
        rawInputs.__quotaCount = String(patch.count ?? '');
        if (Number.isInteger(n) && n >= 1) draft.quota.count = n;
      }
      notify('draft');
    },
    setCurioDraft: patch => {
      if (!patch || typeof patch !== 'object') return;
      if ('enabled' in patch) draft.curio.enabled = Boolean(patch.enabled);
      if ('mode' in patch) draft.curio.mode = patch.mode === 'replace' ? 'replace' : 'minimum';
      if ('itemKey' in patch) draft.curio.itemKey = patch.itemKey || null;
      if ('count' in patch) {
        const n = Number(patch.count);
        rawInputs.__curioCount = String(patch.count ?? '');
        if (Number.isInteger(n) && n >= 1) draft.curio.count = n;
      }
      notify('draft');
    },
    setEnabled: on => { draft.enabled = Boolean(on); notify('draft'); },
  };
})();

if (typeof window !== 'undefined') window.v14Encounters = v14Encounters;
