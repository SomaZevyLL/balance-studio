// ===== SHARED I18N, HELPERS, PRESET BAR & APP ROUTER =====
const I18N = {
  ru: {
    tabBuilder: 'Конструктор предметов', tabCore: 'Совместимость', tabTrees: 'Деревья', tabConsole: 'Админка', tabLabOrb: 'Сфера Labyrinth', tabGems: 'Гемы', tabAwk: 'Пробуждённые камни', tabUniques: 'Уники', tabIdols: 'Восстановленный контент', restoredIdols: 'Идолы', tabAffliction: 'Affliction и чармы', tabCadiro: 'Cadiro и Fated-уники', tabMirage: 'Мираж (Faridun)', tabLoot: 'Лут', tabExciting: 'Необычные и Умный лут', tabGamba: 'Экономика', tabCosmetics: 'Косметика и питомцы', tabCrafting: 'Крафт и пулы', tabLeagues: 'Лиговые механики', tabDifficulty: 'Сложность', tabCampaign: 'QoL', tabQol: 'QoL', campaignTab: 'Кампания',
    clientTooltipNotice: 'В игре видны исходные описания. Актуальные значения — на портале :7076.',
    clientTooltipHide: 'Свернуть',
    clientTooltipShow: 'О подсказках в игре :7076',
    gemEditorTab: 'Редактор гемов', lootWeightsTab: 'Веса и дроп', tabLootGenerator: 'Генератор лута', lootFilterTab: 'Фильтр лута',
    campaignGeneralTab: 'Общие настройки', tabSkipCampaign: 'Пропуск кампании', tabFastCampaign: 'Ускоренная кампания', tabChallenges: 'Ладдер и достижения', tabAccess: 'Доступ и сервер',
    gemsPageTitle: 'Редактор камней умений и поддержки', gemsPageSub: 'Изменения применяются на лету без перезапуска сервера. В игре: /bs_gem <имя> [ур] [кач].',
    awkPageSub: 'Шансы и веса 38 пробуждённых камней поддержки в приглашениях, на картах и в боях с Мейвен.',
    uniquesPageTitle: 'Редактор уникальных предметов', uniquesPageSub: 'Правка имплицитов, явных свойств, диапазонов и уровня требований. В игре: /bs_unique <имя>.',
    idolsPageTitle: 'Идолы Атласа (Legacy of Phrecia)', iSubScaling: 'Усложнение карт', iSubMods: 'Свойства Идолов', iSubUniques: '41 уникальный Идол',
    lCalcMaps: 'Карты',
    searchPh: 'Поиск по названию или ID...', onlyMod: 'Только изменённые', allTags: 'Все теги',
    colAll: 'Все', colStr: 'Сила', colDex: 'Ловкость', colInt: 'Интеллект', colWhite: 'Белые',
    catAll: 'Все', catNormal: 'Обычные', catTrans: 'Трансфигурные', catSupport: 'Поддержка', catExc: 'Особые', catAwk: 'Пробуждённые',
    gemTag: { AoE: 'Область действия', Attack: 'Атака', Aura: 'Аура', Awakened: 'Пробуждённый', Brand: 'Клеймо', Channel: 'Поддержание', Chaos: 'Хаос', Cold: 'Холод', Curse: 'Проклятие', Exceptional: 'Особый', Fire: 'Огонь', Golem: 'Голем', Guard: 'Защита', Herald: 'Вестник', Instant: 'Мгновенное', Lightning: 'Молния', Melee: 'Ближний бой', Mine: 'Мина', Minion: 'Приспешник', Nova: 'Нова', Physical: 'Физический', Projectile: 'Снаряд', Slam: 'Мощный удар', Spell: 'Чары', Strike: 'Удар', Support: 'Поддержка', Totem: 'Тотем', Transfigured: 'Преображённый', Trap: 'Ловушка', Travel: 'Перемещение', Vaal: 'Ваал', Warcry: 'Клич' },
    chooseGem: 'Редактор гема', chooseUnique: 'Свойства предмета',
    gemCatBadge: { normal: 'Обычный', transfigured: 'Трансфиг.', support: 'Поддержка', exceptional: 'Особый', awakened: 'Пробуждённый' },
    modTag: 'ИЗМ', maxLvl: 'макс. ур.',
    gemListEmpty: 'Ничего не найдено по текущим фильтрам.',
    gemListCount: (shown, total) => shown < total ? `Показано ${shown} из ${total} (уточните поиск)` : `Найдено: ${total}`,
    bonusLvlPh: '+Ур', bonusQualPh: '+Кач%',
    customStatKeyPh: 'Поиск характеристики (напр. Numb, снаряды, перезарядка, мана)...',
    clearStatTitle: 'Убрать переопределение',
    removeBaseStatTitle: 'Удалить родной стат',
    restoreBaseStatTitle: 'Вернуть родной стат',
    statRemovedBadge: 'Удалён',
    protectedStatConfirmTitle: 'Удалить системную характеристику?',
    protectedStatConfirmBody: k => `Характеристика «${k}» используется ядром для каста, классификации или отображения умения. Удаление может нарушить работу скилла (можно вернуть кнопкой ↺ или сбросом гема). Продолжить?`,
    empty: 'Выберите гем в списке слева. Здесь можно изменить его параметры и сравнить значения по уровням.',
    modified: 'Изменён', vanilla: 'Оригинал',
    gemCoreSec: 'Основные параметры и стоимость',
    gemInspectLvl: lvl => `База на ур. ${lvl}`,
    gemQualitySec: 'Качество гема (эффект за 1% / 20%)',
    gemQualityHint: 'Можно править бонус за 1%, удалять родной и добавлять свой',
    gemQualityNone: 'У этого камня нет родных бонусов качества — можно добавить свой ниже.',
    gemQualityPer1: 'За 1%', gemQualityAt20: 'При 20%', gemQualityScaled: 'Итого при 20%',
    gemQualAddKeyPh: 'Добавить стат качества (поиск по названию или ID)...',
    gemQualAddValPh: 'За 1%',
    gemQualAddBtn: 'Добавить в качество',
    gemQualRemoveTitle: 'Удалить стат качества',
    gemQualRestoreTitle: 'Вернуть родной стат качества',
    gemQualResetValTitle: 'Сбросить значение к базе',
    gemQualRemovedBadge: 'Удалён',
    gemQualCustomBadge: 'Свой',
    gemQualCoreNote: 'Примечание ядра: бонус опыта от качества (Enhance/Empower/Enlighten) и дробный остаток Voltaxic Burst читаются ядром напрямую из таблицы.',
    gemQualXpWarn: 'Ограничение ядра: бонус опыта качества (local_gem_experience_gain_+%) читается ядром напрямую из таблиц игры без хука — изменение этого стата и «Масштаба эффекта качества» не ускоряет прокачку камня.',
    gemCoreLimitBadge: 'Ограничение ядра',
    gemQualEffectPct: 'Масштаб эффекта качества (%)',
    hlpGemQualEffectPct: '0 = база, +100 = удваивает бонус качества (работает для активных, саппортов и 0% Q + бонус качества)',
    gemCostMult: 'Множитель маны поддержки (%)',
    hlpGemCostMult: 'Пусто = ваниль. Например, 100 = ×1.0, 250 = ×2.5 (влияет на ману, жизнь, ЭЩ и резервацию)',
    gemManaCostPct: 'Изменение затрат маны (%)',
    hlpGemManaCostPct: 'Отрицательное снижает стоимость (напр. −50 = вдвое дешевле), 0 = без изменений',
    gemCooldown: 'Базовый кулдаун (мс) и перезарядка (%)',
    hlpGemCooldown: 'Слева: свой базовый кулдаун в мс (пусто = ваниль); справа: скорость перезарядки (%)',
    gemCooldownMsPh: 'мс (ваниль)', gemCooldownSpdPh: '+% КД',
    gemCastCrit: 'Время каста (мс) и базовый крит (+%)',
    hlpGemCastCrit: 'Слева: базовое время сотворения чар (от 50 мс; 0 мс / мгновенный каст не поддерживается ядром, пусто = ваниль); справа: доп. % базового шанса крита',
    gemCastMsPh: 'мс (ваниль)', gemCritPh: '+% крит',
    gemSupportModsTitle: 'Ключевые модификаторы поддержки (урон и триггеры)',
    gemSpecMana: 'Манакост', gemSpecLife: 'Затраты ХП', gemSpecEs: 'Затраты ЭЩ', gemSpecRage: 'Свирепость',
    gemSpecReserve: 'Резервация', gemSpecCostMult: 'Множ. маны', gemSpecCooldown: 'Кулдаун',
    gemSpecUses: 'Зарядов', gemSpecCast: 'Время каста', gemSpecCrit: 'Баз. крит',
    gemSpecDmgEff: 'Эфф. урона', gemSpecBaseMult: 'Баз. множ.', gemSpecAtkSpd: 'Скор. атаки',
    gemStatAcEmpty: 'Подходящих характеристик не найдено',
    gemStatAcGemTag: 'Гем',
    dmgPct: 'Общий урон (%)', hlpDmgPct: 'Добавляет множитель урона умения (0 = без изменений)',
    dmgPerLvl: 'Прирост урона за уровень (%)', hlpDmgPerLvl: 'Доп. % урона за каждый уровень выше 1-го',
    speedPct: 'Скорость атаки / каста (%)', hlpSpeedPct: 'Скорость атаки и сотворения — при сильных правках возможен рассинхрон анимации',
    aoe: 'Плоский радиус (+N) и AoE (%)', hlpAoe: 'Слева: +N к базовому радиусу (клетки, 10 = 1 м); справа: % области действия',
    effectPct: 'Сила поддержки, ауры, проклятия, вестника или голема (%)', hlpEffectPct: 'Масштабирует силу аур, проклятий, баффов вестников и големов, а также числовые статы поддержки (пропускает значения == 1 и ключи из «Точных характеристик»).',
    hlpEffectPctDisabled: 'Не применяется к этому умению (доступно для Поддержек, Аур, Проклятий, Вестников и Големов с баффом).',
    bonusLvlQual: 'Бонус уровня (+N) и качества (+%)', hlpBonusLvlQual: 'Для саппортов: +ур/+кач поддерживаемых гемов; для активных: дельта статов',
    apply: 'Применить', resetGem: 'Сбросить гем в оригинал', copyPatch: 'Скопировать патчноут',
    previewTitle: 'Предпросмотр «Было → Стало»', noChanges: 'Без изменений (ваниль)',
    exactStats: 'Точные характеристики и статы поддержки', addStat: 'Добавить стат',
    thStatKey: 'Характеристика', thStatBase: 'База', thStatOverride: 'Переопределение',
    awkSources: 'Шансы выпадения пробуждённых камней (%)', saveAwk: 'Сохранить настройки',
    awkMaster: 'Выпадение пробуждённых камней',
    atlas10: 'Приглашение Мейвен на 10 боссов', hlpAtlas10: 'Только финальное приглашение Атласа, без сюжетных боёв.',
    endgameInv: 'Особые приглашения Мейвен', hlpEndgameInv: 'Учитываются шесть особых приглашений (Void1–6).',
    normalMaven: 'Обычная Мейвен', hlpNormalMaven: 'Шанс получить один из 35 обычных пробуждённых камней поддержки',
    uberMaven: 'Убер Мейвен', hlpUberMaven: 'Шанс получить один из 35 обычных пробуждённых камней поддержки',
    excBlock: 'Три особых гема (убер / обычная, %)', excAllowNormal: 'Разрешить особые гемы с обычной Мейвен',
    excUberTitle: 'Убер Мейвен (%)', excNormalTitle: 'Обычная Мейвен (%)',
    regBoss: 'Доп. дроп с обычных боссов Атласа', hlpRegBoss: 'Дополнительный шанс получить гем после победы над боссом карты.',
    awkList: '38 пробуждённых камней и их веса',
    thAwkOn: 'Вкл', thAwkName: 'Гем', thAwkPool: 'Пул', thAwkWeight: 'Вес',
    poolOrd: 'Обычный (35)', poolExc: 'Особый (3)',
    toastSaved: 'Сохранено и применено на лету!', toastReset: 'Гем сброшен в оригинал.',
    toastCopied: 'Патчноут скопирован в буфер обмена!', toastAwkSaved: 'Настройки Awakened сохранены!',
    modCount: n => `Применено · ${n}`, awkOn: 'Awakened: ВКЛ', awkOff: 'Awakened: ВЫКЛ', lvl: 'Ур.',
    uSearchPh: 'Поиск уника по названию или базе...', uEmpty: 'Выберите уникальный предмет в списке слева. Здесь появятся его свойства и требования к уровню.',
    uListEmpty: 'Ничего не найдено по текущим фильтрам.',
    uCatAll: 'Все', uCatWeapon: 'Оружие', uCatArmour: 'Броня', uCatJewellery: 'Бижутерия', uCatFlask: 'Флаконы', uCatJewel: 'Самоцветы', uCatMap: 'Карты', uCatOther: 'Прочее',
    uCatBadge: { weapon: 'Оружие', armour: 'Броня', jewellery: 'Бижутерия', flask: 'Флакон', jewel: 'Самоцвет', map: 'Карта', other: 'Прочее' },
    uReqLvl: 'Требуемый уровень', uReqDef: lvl => `Оригинал: ур. ${lvl} (пусто = без изменений)`,
    uImplicits: 'Имплициты', uExplicits: 'Явные свойства', uAddMod: '+ Добавить свойство',
    uNoMods: 'Нет свойств', uDisable: 'Отключить', uRestore: 'Включить', uRemove: 'Удалить',
    uApply: 'Сохранить уник', uReset: 'Сбросить в оригинал', uToastReset: 'Предмет сброшен в оригинал.',
    uStatDefault: (min, max) => `по умолч.: ${min}..${max}`,
    uModalTitleImp: 'Добавить имплицит', uModalTitleExp: 'Добавить явное свойство',
    uModSearchPh: 'Поиск свойства (например: maximum Life, movement speed, culling strike, ID)...',
    uModSearchEmpty: 'Свойства не найдены по текущему запросу.',
    uModCatAll: 'Все', uModCatUnique: 'Уники', uModCatNormal: 'Обычные', uModCatInfluence: 'Влияния', uModCatSynthesis: 'Synthesis', uModCatImplicit: 'Имплициты', uModCatFlask: 'Флаконы', uModCatJewel: 'Самоцветы',
    uModCatBadge: { unique: 'Уник', normal: 'Обычный', influence: 'Влияние', synthesis: 'Synthesis', implicit: 'Имплицит', flask: 'Флакон', jewel: 'Самоцвет' },
    uModCatFallback: 'свойство', uModLvl: 'ур.', uCloseModal: 'Закрыть',
    uConfirmAdd: 'Добавить на предмет', uCount: (shown, total) => shown < total ? `Показано ${shown} из ${total} (уточните поиск)` : `Найдено: ${total}`,
    uPreviewChanges: n => `${n} изм.`,
    uPrevSecStats: 'Изменённые статы',
    uPrevSecAdded: 'Добавленные свойства',
    uPrevSecDisabled: 'Отключённые свойства',
    uBadgeModified: 'Изменён',
    uBadgeAdded: 'Добавлен',
    uBadgeAddedShort: 'Добавлено',
    uBadgeDisabled: 'Отключён',
    uBadgeDisabledShort: 'Отключено',
    uBadgeGrantedSkill: 'Фикс. уровень',
    uGrantedSkillWarnFallback: 'Ограничение ядра: правка числа меняет только текст/значение стата — фактический уровень даруемого навыка жёстко задан в базовых таблицах игры.',
    uTagImplicit: 'Имплицит',
    uTagExplicit: 'Явное',
    uStatWas: range => `было: ${range}`,
    iSysTitle: 'Основные настройки системы Идолов', iSysPanelHlp: 'Управляет левой панелью Атласа на 20 ячеек (4×5).',
    iSysEnabled: 'Включить систему Идолов', iSysAtlasTree: 'Оставить дерево пассивок Атласа', iSysFaustus: 'Вкладка Идолов у Фауста',
    iSysUniqueIdols: 'Уникальные Идолы', iSysUniqueToggleHlp: 'При выключении: не падают, не выдаются у Фауста и уже вставленные не дают эффекты и нагрузку',
    iSysNightmareOnly: 'Только с Nightmare-карт', iSysNightmareToggleHlp: 'Только T17: Sanctuary, Citadel, Fortress, Abomination, Ziggurat',
    iSysDropRate: 'Множитель дропа Идолов на картах', iSysDropRateHlp: 'Настраивает частоту выпадения Идолов. IIQ не влияет. 0 отключает дроп.',
    iSysMinLevel: 'Минимальный уровень локации', iSysMinLevelHlp: 'От 68 — только карты Атласа. Ниже 68 — разрешён дроп и в актах/побочных зонах.',
    iSysUniqueChance: 'Шанс уникального Идола (%)', iSysUniqueChanceHlp: 'Шанс на выпавший идол или покупку идола 1×1 у Фаустуса',
    iSysBaseDrop: 'База: ×0.2', iSysBaseLvl: 'База: 68', iSysBaseUnique: 'База: 0.5%', iSysDisabledBadge: 'Отключено',
    iSysNightmareBadge: 'Режим Nightmare (T17)', iSysUniquesOffBanner: 'Уникальные Идолы отключены в основных настройках — они не выпадают, не выдаются у Фаустуса и не применяются в панели 4×5. Редактировать их свойства по-прежнему можно.',
    iMapTitle: 'Усложнение карт от Идолов («Плата за жадность»)', iMapEnabled: 'Включить усложнение карт',
    iMapMode: 'База расчёта нагрузки', iScaleBaseMode: 'База: Моды',
    iModeMods: 'По активным модам (рекомендуется)', iModeSize: 'По весам размеров (1×1..2×2)', iModeCells: 'По занятым клеткам (1..20)', iModeCount: 'По количеству идолов',
    iModeHintMods: 'Сумма модов активных идолов', iModeHintSize: 'Веса размеров 1×1..2×2 и уники', iModeHintCells: 'Число занятых клеток (1..20)', iModeHintCount: 'Общее число активных идолов',
    iFreeThreshold: 'Бесплатный порог (единиц)', iScaleBaseFree: 'База: 0', iHlpFree: 'Первые N очков без штрафа (вкл. базу)',
    iExponent: 'Кривая роста (экспонента)', iScaleBaseExp: 'База: 0.7', iHlpExp: '0.7 мягче · 1.0 линейно · 1.4 жёстче',
    iUniqueModW: 'Вес уникального Идола (очков)', iScaleBaseUniqueW: 'База: 4', iUniqueModWHlp: 'Для режима «По активным модам»', iUniqueSizeB: 'Доплата за Уник',
    iMatStat: 'Параметр', iMatBase: 'База (при > 0)', iMatPer: 'За 1 ед.', iResetRow: 'Сбросить строку',
    iMatLife: 'ХП монстров (%)', iMatDmg: 'Урон монстров (%)', iMatSpd: 'Скорость монстров (%)', iMatExtra: 'Доп. стат',
    iMatSpdNote: 'Атака, сотворение чар и бег',
    iExtraNone: 'Нет', iExtraPhysDr: 'Физ. снижение урона (%)', iExtraEleRes: 'Стихийные резисты (%)', iExtraCrit: 'Крит. удар (шанс и четверть множ.)', iExtraLifeEs: 'Здоровье в виде энергощита (%)',
    iPreviewTitle: 'Живой предпросмотр сложности карты (4 сценария)',
    thIScen: 'Сценарий панели 4×5', thIUnits: 'Очки (эфф.)', thILife: 'ХП монстров', thIDmg: 'Урон монстров', thISpd: 'Скорость атаки, чар и движения', thIExtra: 'Доп. стат',
    iScen1: '1 идол (старт: 1×1, 4 мода)', iScen10: '10 клеток (полпанели: 2×2 + 2×2 + 1×2)', iScen16: '16 клеток (4× 2×2)', iScen20: '20 клеток (полная панель 4×5: 8 идолов)',
    iModsTitle: 'Редактор свойств обычных / редких Идолов', iHlpCmd: 'Настройка дропа, усложнения карт, свойств и 41 уникального Идола. Команды: /idols, /idols rescue, /bs_idol <имя>, /bs_idol_rescale.',
    iGlobalScale: 'Общий множитель роллов (%):', iSaveScale: 'Применить %', iSaveConfig: 'Сохранить настройки', iResetAll: 'Сбросить все Идолы',
    iModSearchPh: 'Поиск свойства Идола (например: Breach, Scarab, Harvest, ID)...',
    iSideLbl: 'Тип:', iSizeLbl: 'Размер:',
    iSideAll: 'Все', iSidePre: 'Префиксы', iSideSuf: 'Суффиксы', iSideImp: 'Имплиситы',
    iStatMin: 'Минимум', iStatMax: 'Максимум', iSidePreSing: 'префикс', iSideSufSing: 'суффикс', iSideImpSing: 'имплицит',
    iModListEmpty: 'Свойства Идолов не найдены по текущим фильтрам.',
    iModCount: (shown, filtered, total) => filtered === 0 ? `Найдено: 0 из ${total}` : (shown < filtered ? (filtered === total ? `Показано ${shown} из ${total} (уточните поиск)` : `Показано ${shown} из ${filtered} (всего ${total}, уточните поиск)`) : (filtered < total ? `Найдено: ${filtered} из ${total}` : `Всего: ${total}`)),
    iUniquesTitle: '41 уникальный Идол (Legacy of Phrecia)', iHlpUniques: 'Выберите идол, чтобы открыть его свойства в редакторе уникальных предметов.',
    iUniqueSearchPh: 'Поиск уникального Идола...', iEditUnique: 'Редактировать →', iBinaryTag: 'флаг',
    iUniqueListEmpty: 'Уникальные Идолы не найдены по текущему запросу.',
    iUniqueCount: (shown, total) => shown < total ? `Показано ${shown} из ${total}` : `Всего: ${total}`,
    iToastSaved: 'Настройки Идолов сохранены и применены!', iToastReset: 'Все настройки Идолов сброшены в оригинал.',

    // Presets
    pLeagueBtn: 'Профили лиги',
    pTitle: 'Пресеты',
    pBtnLabel: 'Пресеты ▾',
    pNone: '— нет сохранённых пресетов —',
    pSelect: '— выберите пресет —',
    pBuiltInTag: 'Встроенный', pUserTag: 'Мой',
    pApply: 'Применить', pSaveAs: 'Сохранить как...', pOverwrite: 'Обновить', pDelete: 'Удалить', pExportImport: 'Экспорт / Импорт',
    pPromptName: 'В пресет войдут только применённые на сервере настройки. Несохранённые изменения не войдут.\n\nНазвание пресета:',
    pNameLabel: 'Название пресета',
    pConfirmDelete: name => `Удалить пресет «${name}»?`,
    pConfirmOverwrite: name => `Перезаписать пресет «${name}» текущими настройками?`,
    pToastApplied: name => `Пресет «${name}» применён!`,
    pToastSaved: name => `Пресет «${name}» сохранён!`,
    pToastDeleted: 'Пресет удалён.',
    pToastImported: 'Пресет импортирован!',
    diskSaveError: 'Ошибка записи на диск. Проверьте журнал сервера. Изменения могли примениться частично.',
    presetInvalid: 'Проверьте JSON пресета, область и содержимое разделов.',
    presetError: 'Не удалось выполнить операцию с пресетом.',
    presetRefreshError: 'Не удалось обновить данные после операции с пресетом.',
    connectionError: 'Нет ответа сервера. Проверьте состояние перед повтором.',
    pLeagueTitle: 'Профиль баланса · без настроек доступа',
    pLeagueHlp: 'Профиль включает сохранённые настройки баланса, косметики, крафта, лиг, сложности, кампании (включая пропуск и ускорение), достижений и ладдера. Настройки доступа сохраняются отдельно.',
    pLeagueHistoryBtn: 'История и откат',
    pLeagueCreateTitle: 'Создать профиль из текущих настроек',
    pLeagueNamePh: 'Название профиля (напр. Лига 3.29 — Хардкор)',
    pLeagueDescPh: 'Краткое описание (необязательно)',
    pLeagueCreateBtn: 'Создать профиль',
    pLeagueNameReq: 'Введите название профиля.',
    pLeagueEmptyTitle: 'Сохранённых профилей лиги пока нет',
    pLeagueEmptySub: 'Создайте снимок текущих настроек выше или импортируйте готовый JSON-профиль.',
    pLeagueSavedTitle: 'Сохранённые профили',
    pBuiltinTitle: 'Встроенные профили лиги',
    pBuiltinMatch: 'Совпадает',
    pBuiltinConfirm: name => `Применить «${name}» ко всем разделам баланса? Перед заменой текущая конфигурация автоматически сохранится в истории ревизий.`,
    pLeagueSections: n => `Разделов: ${n}`,
    pLeagueAllSections: 'Все разделы',
    pLeagueExportJson: 'JSON',
    pLeagueCurrentChanges: n => `Активных правок на сервере: ${n}`,
    pExportTitle: 'Экспорт / Импорт пресета (JSON)',
    pExportCopy: 'Скопировать JSON выбранного пресета',
    pImportBtn: 'Импортировать JSON',
    pImportApplyChk: 'Сразу применить после импорта',
    pImportPh: 'Вставьте JSON пресета сюда...',

    // Loot & Weights (clean game-friendly labels)
    lTitle: 'Лут и веса выпадения',
    lIntro: 'Настройка количества и редкости лута по типам врагов, редким модам, сундукам, тирам и отдельным предметам. В игре: /bs_loot_info.',
    lSave: 'Сохранить настройки', lReset: 'Сбросить в ваниль',
    lSubMonsters: 'Монстры и сложность', lSubCategories: 'Категории и тиры', lSubItems: 'Отдельные предметы и источники',
    lCalcTitle: 'Живой итог (глобальные × профиль монстра × бонус за аффиксы)',
    lCalcNormal: 'Обычный монстр', lCalcRare4: 'Редкий (4 аффикса)', lCalcMapBoss: 'Босс карты', lCalcUber: 'Убер-босс',
    lProfilesTitle: 'Множители лута по типам монстров',
    lProfilesHlp: '1.0 = стандартная игра. Если монстр относится к особой встрече (например, редкий с Сущностью или одержимый босс), бонусы перемножаются.',
    lGrpBase: 'Обычные и редкие', lGrpBosses: 'Боссы (Карты / Пиннакл / Убер)', lGrpSpecial: 'Особые встречи',
    thLMType: 'Тип монстра', thLMGold: 'Золото (×)', thLMMaps: 'Карты (×)', thLMCards: 'Гад. карты (×)', thLMScarabs: 'Скарабы (×)',
    lAffixTitle: 'Бонус за количество свойств редкого монстра',
    lAffixEnabled: 'Включить бонус за свойства',
    lAffixMin: 'Начиная с N свойств', lAffixMinHlp: '0 = за каждое свойство; 2 = бонус с 3-го свойства и выше',
    lAffixIiq: '+IIQ за свойство (%)', lAffixIir: '+IIR за свойство (%)', lAffixGold: '+Золото за свойство (%)',
    lAffixCards: '+Гад. карты за свойство (%)', lAffixScarabs: '+Скарабы за свойство (%)',
    lDangerTitle: 'Дополнительный бонус за опасные свойства монстров',
    lDangerHlp: "Каждое совпавшее опасное свойство умножает IIQ и IIR. Бонус работает и без счётчика свойств редких монстров.",
    lDangerPh: 'Своё свойство (часть названия или ID)...',
    lAddDanger: '+ Добавить',
    lDangerEmpty: 'Активные опасные свойства не добавлены',
    lDangerMultLbl: 'IIQ/IIR ×',
    lDangerMultTip: 'Множитель IIQ и IIR при убийстве монстра с этим свойством',
    lChestsTitle: 'Сундуки, Strongboxes и сундуки лиг',
    lChestsHlp: '1.0 = стандарт. Выше 1.0 добавляет шанс дополнительного лута при открытии; ниже 1.0 уменьшает количество предметов. Smuggler’s Cache и сундуки лиг настраиваются отдельно от обычных сундуков.',
    lChestQty: 'Обычные сундуки', lChestQtyHlp: 'Обычные сундуки, бочки и ящики на локациях и картах',
    lStrongboxQty: 'Strongboxes (ларцы)', lStrongboxQtyHlp: 'Обычные и осквернённые Strongboxes',
    lVaalQty: 'Сосуды Ваал', lVaalQtyHlp: 'Финальные сундуки в побочных зонах Ваал',
    lSmugglersCacheQty: 'Smuggler’s Cache (Heist)', lSmugglersCacheQtyHlp: 'Изолировано от обычных сундуков: контракты, чертежи и маркеры Heist',
    lHeistChestQty: 'Сундуки Heist', lHeistChestQtyHlp: 'Наградные сундуки внутри контрактов и чертежей Heist',
    lLeagueChestQty: 'Сундуки лиг', lLeagueChestQtyHlp: 'Blight, Expedition, Betrayal, Incursion, Delve, Legion и Labyrinth',
    lCatGlobalTitle: 'Глобальные множители добычи',
    lCatGlobalHlp: 'Общие множители для убийств монстров перемножаются с множителями профилей.',
    lCatKindsTitle: 'Соотношение весов пула',
    lCatKindsHlp: 'Перераспределяет доли внутри базового пула 40/4/8/48; используйте независимые множители справа, если не хотите менять пропорции.',
    lCatIndepTitle: 'Независимые множители категорий',
    lCatIndepHlp: 'Усиливают или урезают дроп только выбранной категории (0–10×), не влияя на остальной лут.',
    lTiersTitle: 'Быстрые множители по редким тирам',
    lTiersHlp: 'Ускоряют настройку редких предметов без ручного перебора. Слева — порог базового веса (≤), справа — множитель (1.0 = без изменений).',
    lTierRareCurr: 'Редкая валюта',
    lTierRareCard: 'Редкие гадальные карты',
    lTierRareScarab: 'Редкие скарабы',
    lTierRareUnique: 'Редкие T0/T1 уники',
    lTierThreshTip: 'Порог базового веса (≤)',
    lTierMultTip: 'Множитель веса (×)',
    lTierMatch: (n, samples) => n === 0 ? 'Подходит 0 предметов' : `Подходит ${n} предм.: ${samples.join(', ')}${n > samples.length ? '…' : ''}`,
    lTpT0: 'Только T0', lTpT01: 'T0 + T1', lTpRare: 'Редкие', lTpVeryRare: 'Очень редкие',
    lItemsTitle: 'Индивидуальные веса по предметам и источникам',
    lItemsHlp: 'Доли рассчитаны внутри пула на выбранном уровне. При нулевом весе шанс остаётся в пуле. Вместо уника выпадает редкий предмет той же базы, остальные отключённые предметы не выпадают.',
    uDropTitle: 'Тир дропа', uDropOrig: 'Ориг', uDropOff: 'Выкл', uDropRare: 'Выкл (→ редкий)',
    uDropHint: 'Кнопки сразу заменяют отдельные настройки источников общим весом. «Выкл» даёт редкий предмет той же базы.',
    uDropNoBase: 'Нет базового веса для расчёта тира.',
    uDropSync: 'Синхронизировать целевые гадальные карты',
    uDropNoCards: 'Нет карт с однозначной наградой за комплект.',
    uDropDraft: 'Сначала сохраните или отмените правки этих весов во вкладке «Лут».',
    lItemSearchPh: 'Поиск по названию (Divine, Apothecary, Mageblood, Ambush)...',
    lOnlyDroppable: 'Только из пула этого уровня',
    lShowIds: 'Показать технические ID',
    lSortRare: 'Редкие сверху (по весу ↑)', lSortCommon: 'Частые сверху (по весу ↓)', lSortAlpha: 'По алфавиту (А–Я)', lSortMod: 'Изменённые сверху',
    lCatCurrency: 'Валюта', lCatCard: 'Гад. карты', lCatScarab: 'Скарабы', lCatUnique: 'Уники',
    lBaseWeight: 'Баз. вес', lFactor: 'Множитель ×', lApplyGlobal: 'Применить глобально',
    lSrcGlobalShort: 'Глобально', lWeightShort: 'Вес ×', lSources: 'Источники', lSrcStrongboxShort: 'Ларцы', lSrcContainerShort: 'Сундуки', lResetRow: 'Сбросить правку',
  lSrcHint: 'Вес источника заменяет общий вес для выбранного типа добычи. Общий ноль отключает уник для всех источников.',
  lZone: 'Уровень зоны:', lZoneHlp: 'Пересчитать шансы в пуле для выбранного уровня зоны (тира карт)',
  lNotInPool: lvl => `Не выпадает в зоне ур. ${lvl} (или вес = 0)`, lNotInPoolShort: 'вне пула',
  lOneIn: n => `1 из ${n}`, lBreakdown: (b, t, i, e) => `база ${fmtWeightVal(b)} × тир ${t} × вес ${i} = ${fmtWeightVal(b * e)}`,
  cardScopeGlobal: 'Общий пул', cardScopeMap: 'Карты', cardScopeMapBoss: 'Карты / Босс', cardScopeBoss: 'Босс', cardScopeLeague: 'Лига', cardScopeCampaign: 'Кампания',
  lLvlWarn: (l, z) => `Минимальный уровень дропа ${l} выше уровня зоны ${z}`, lLvlOk: l => `Минимальный уровень дропа: ${l}`,
  lIndivEdits: 'Индивидуальных правок', lNoTiers: 'Тир-бусты выкл.', lTierChipTip: w => `Тир-буст для предметов с базовым весом ≤ ${w}`,
  lGGoldShort: 'Золото', lGMapsShort: 'Карты', lTierShortCurr: 'Валюта', lTierShortCard: 'Гад. карты', lTierShortScarab: 'Скарабы', lTierShortUniq: 'Уники',
  lItemsEmpty: 'Ничего не найдено по текущим фильтрам',
  lSrcGlobal: 'Общий вес', lSrcMonsters: 'Монстры', lSrcStrongbox: 'Ларцы', lSrcContainer: 'Сундуки / Гвеннен',
    lRarAny: 'Любая редкость', lRarRareUp: 'Редкие / Уники / Боссы', lRarUniqueBoss: 'Уники / Боссы', lRarBoss: 'Только боссы',
    lToastSaved: 'Настройки лута сохранены и применены!', lToastReset: 'Все настройки лута сброшены в ваниль.',
    lToastGlobalApplied: 'Глобальный вес применён ко всем источникам уника!',
    lGGoldUsesQ: 'Умножать золото на Global.Quantity', lGRandomLimit: 'Обычные броски за убийство (без наград босса)', lGGoldLimit: 'Предел золота за убийство после FullStack',
    lGQty: 'Количество предметов (IIQ)', lGRar: 'Редкость предметов (IIR)', lGGold: 'Золото', lGMaps: 'Шанс выпадения карт',
    lGAreaIiq: 'Бонус IIQ области (%)', lGAreaIir: 'Бонус IIR области (%)',
    lKCurr: 'Валюта', lKGems: 'Камни умений', lKFlasks: 'Флаконы', lKEquip: 'Экипировка', lKCards: 'Гадальные карты', lKScarabs: 'Скарабеи',
    lIndCurr: 'Валюта', lIndUniq: 'Уникальные предметы', lIndGems: 'Камни умений', lIndFlasks: 'Флаконы', lIndEquip: 'Экипировка (без уников)', lIndCards: 'Гадальные карты', lIndScarabs: 'Скарабеи',
    lKFRec: 'Флаконы здоровья/маны', lKFUtil: 'Вспомогательные флаконы', lKFTinc: 'Настойки',
    lStatusVanilla: 'Ваниль', lStatusOff: 'Выкл.', lStatusActive: 'Активно', lStatusActiveN: n => `Активно (${n})`,
    pmNormal: 'Обычные', pmMagic: 'Магические', pmRare: 'Редкие', pmUnique: 'Уникальные',
    pmMapBoss: 'Босс карты', pmPinnacle: 'Вершинный босс', pmUber: 'Убер-босс (85+)',
    pmExile: 'Бродячий изгнанник', pmEssence: 'Монстр с Сущностью', pmTorment: 'Одержимый духом', pmLeague: 'Лиговый монстр',

    // Exciting & Well-Rolled
    ePageTitle: 'Необычные предметы и Умный лут',
    ePageSub: 'Улучшенное качество дропа, особые свойства Incursion / Betrayal / Delve и редкие уникальные свойства. В игре: /bs_exciting.',
    eSave: 'Сохранить настройки', eReset: 'Сбросить в ваниль',
    eSubWellRolled: 'Умный лут', eSubSpecial: 'Особые свойства (3+3)', eSubExciting: 'Необычные предметы', eSubScaling: 'Сложность и источники',
    eWrTitle: 'Умный лут в пределах 3+3 свойств', eWrDesc: 'Выбирает лучшие варианты редких и магических предметов с учётом лимита префиксов и суффиксов.',
    eWrEnabled: 'Включить умный лут',
    eWrRerolls: 'Попытки подбора (1–10)', eWrRerollsHlp: 'Сервер сравнивает варианты предмета и выбирает вариант с лучшими тирами.',
    eWrCutPct: 'Отсечение слабых тиров (%)', eWrCutPctHlp: 'Отбрасывает нижние X% тиров каждого свойства (всегда оставляет минимум лучший тир).',
    eWrMinIlvl: 'Мин. уровень предмета', eWrMinIlvlHlp: 'Применять начиная с этого уровня предмета.',
    eWrTargets: 'Типы предметов', eWrEquip: 'Экипировка', eWrJewels: 'Самоцветы', eWrFlasks: 'Флаконы',
    eWrRarities: 'Редкости', eMagic: 'Магические', eRare: 'Редкие', eUnique: 'Уникальные',
    eSpecFrac: 'Расколотый предмет', eSpecFracHlp: 'Раскалывает 1 или 2 существующих свойства в пределах 3+3.',
    eSpecAlva: 'Свойство Храма Альвы', eSpecAlvaHlp: 'Добавляет или заменяет свойство на фирменное свойство Храма (Tacati, Matatl, Topotante и др.).',
    eSpecVeiled: 'Свойство Синдиката', eSpecVeiledHlp: 'Добавляет или заменяет свойство на раскрытое фирменное свойство Синдиката (совместимо со всеми лигами).',
    eSpecDelve: 'Свойство Delve', eSpecDelveHlp: 'Добавляет или заменяет свойство на подземное свойство Delve.',
    eSpecOn: 'Включить', eSpecChance: 'Шанс (1 из N)', eSpecIlvl: 'Мин. ур. предмета', eSpecCount: 'Кол-во расколов (1–2)',
    eImpTitle: 'Уникальные имплициты', eImpDesc: 'Редкий шанс получить свойство с уникального предмета в качестве дополнительного имплицита.',
    eImpEnabled: 'Включить уникальные имплициты',
    eImpC1: '1 имплицит (1 из N)', eImpC2: '2 имплицита (1 из N)', eImpC3: '3 имплицита (1 из N)',
    eImpMode: 'Режим подбора свойств', eImpThematic: 'Тематический (по типу слота)', eImpSanity: 'Строгий (только родные слоты)', eImpWild: 'Свободный (любые слоты)',
    eImpWeights: 'Веса по редкости уника', eImpWeightsHlp: 'Свойства с редких уников (Mageblood и т. д.) выпадают пропорционально реже',
    eBlacklist: 'Чёрный список свойств / классов', eAddBl: '+ Добавить',
    eEmpTitle: 'Усиленный модификатор', eEmpDesc: 'Усиливает одно полезное свойство на предмете на случайный процент.',
    eEmpEnabled: 'Включить усиление свойства', eEmpChance: 'Шанс (1 из N)', eEmpRange: 'Диапазон усиления (%)',
    eExpTitle: 'Экспериментально: нарушение лимита 3+3 (ВЫКЛ по умолчанию)',
    eExpDesc: 'Добавляет лишний расколотый модификатор сверх ванильного лимита (7-й на редком, 5-й на самоцвете, 3-й на магическом, +1 на унике).',
    eExpEnabled: 'Включить доп. расколотый мод', eExpInf: 'Свойства влияний', eExpInfHlp: 'Разрешить свойства Создателя, Древнего и Завоевателей.',
    ePresTitle: 'Отображение и уведомления (только на сервере)',
    eMarkSynth: 'Правило фильтра для синтезированных вещей', eMarkSynthHlp: 'Включает в текст для копирования правило для всех вещей с настоящим синтезом. Свойства предметов не меняются. Для остальных необычных предметов используйте уведомления в чате.',
    eAnnounce: 'Уведомлять в чат о выпадении', eAnnounceHlp: 'Пишет в чат при выпадении предмета с необычным эффектом.',
    eFilterTitle: 'Готовое правило для вашего .filter-файла (скопируйте вручную)', eCopyFilter: 'Скопировать правило',
    eScCalcTitle: 'Живой предпросмотр эффективных шансов (на примере активных эффектов)',
    eScMonTitle: 'Множитель шанса по типам монстров', eScMonHlp: '1.0 = базовый шанс. Например, 3.0 на Убер-боссе превращает 1 из 300 в 1 из 100.',
    thEScType: 'Тип монстра', thEScMult: 'Множитель шанса (×)',
    eScSrcTitle: 'Бонус за аффиксы и источники',
    eScAffixPct: '+% к шансу за каждый аффикс редкого моба', eScAffixHlp: 'Например, +20% × 4 аффикса = ×1.8 к шансу срабатывания.',
    eScWrScale: 'Усиливать Умный лут на боссах и ларцах', eScWrScaleHlp: 'Увеличивает число попыток подбора на сложных целях.',
    eScChest: 'Обычные сундуки', eScStrongbox: 'Ларцы', eScLeague: 'Лиговые сундуки и Дерево Разлома',
    eCalcFrac: 'Расколотые', eCalcImp: 'Имплициты', eCalcEmp: 'Усиление', eOff: 'ВЫКЛ',
    eToastSaved: 'Настройки «Необычных и Умного лута» сохранены!', eToastReset: 'Настройки сброшены в ваниль.', eToastFilterCopied: 'Правило лут-фильтра скопировано!',

    // Gamba
    gPageTitle: 'Сферы, реликварий, наборы карт и Шкатулка Вальдо',
    gPageSub: 'Настройка шансов и независимых весов для Сферы удачи, Древней сферы, Ключа реликвария, Наборов гадальных карт и Шкатулки Вальдо + симулятор на 10 000 попыток. В игре: /bs_gamba_info.',
    gSave: 'Сохранить настройки', gReset: 'Сбросить в ваниль',
    gPriceByCharLevelTitle: 'Гамба у торговцев (золото)',
    gPriceByCharLevel: 'Цена зависит от уровня этого персонажа',
    gPriceByCharLevelHlp: 'Если уровень цен выше уровня персонажа, Фаустус и другие торговцы пересчитают стандартные предложения по уровню персонажа. Особые цены сохраняются.',
    gSubChance: 'Сфера удачи', gSubAncient: 'Древняя сфера', gSubVoidborn: 'Ключ реликвария', gSubStacked: 'Набор карт', gSubValdo: 'Вальдо', gSubFaustus: 'Биржа Фаустуса',
    gChanceTitle: 'Сфера удачи',
    gChanceDesc: 'Управляет шансом превратить обычный предмет в уникальный и весами уников (совместимо с Замком Хинекоры).',
    gChanceBasePct: 'Базовый шанс уника (%)', gChanceBasePctHlp: (base, cap) => `На сервере ${base}%. Итоговый шанс равен базовому шансу × min(1, сумма весов / ${cap}).`,
    gWeightMode: 'Режим весов', gUseLootUniques: 'Учитывать глобальные веса уников из вкладки «Лут»', gUseLootUniquesHlp: 'Если выключено — используются отдельные веса только для этой сферы.',
    gCopyLootUniques: 'Скопировать веса из Лута',
    gChanceTier: 'Быстрый множитель редких T0/T1 уников (вес ≤ / ×)',
    gChanceListTitle: 'Индивидуальные веса уников для Сферы удачи', gChanceListHlp: '0 = нельзя выбить Сферой удачи; >1 = чаще среди уников этой базы.',
    gAncientTitle: 'Древняя сфера',
    gAncientDesc: 'Переролл уникального предмета в другой уник того же класса и размера (совместимо с Замком Хинекоры).',
    gAncientTier: 'Быстрый множитель редких T0/T1 уников (вес ≤ / ×)',
    gAncientListTitle: 'Индивидуальные веса уников для Древней сферы', gAncientListHlp: '0 = исключить уник из ролла Древней сферы; 1.0 = стандартный вес.',
    gVoidbornTitle: 'Ключ реликвария Пустоты',
    gVoidbornDesc: 'Переопределяет веса фойл-уников при открытии сундука в Реликварии (не срабатывает при выбрасывании из инвентаря).',
    gVoidbornEnabled: 'Включить кастомные веса реликвария',
    gVoidbornCopyLoot: 'Применить глобальные веса из Лута',
    gVoidbornTier: 'Быстрый множитель редких фойл-уников (вес ≤ / ×)',
    gVoidbornListTitle: 'Фойл-уники из пула реликвария', gVoidbornListHlp: 'Загружено из стоковой таблицы реликвария. 0 = убрать из дропа, до 1 000 000.',
    gStackedTitle: 'Набор гадальных карт',
    gStackedDesc: 'Отдельные веса гадальных карт при открытии колод (обычный клик, Ctrl+клик в инвентарь и Shift+клик на землю).',
    gStackedEnabled: 'Использовать свои веса для набора карт',
    gStackedUseLoot: 'Учитывать веса гадальных карт из вкладки «Лут»', gStackedUseLootHlp: 'Если выключено — действуют только веса, заданные здесь.',
    gStackedCopyLoot: 'Скопировать веса карт из Лута',
    gStackedTier: 'Быстрый множитель редких карт (вес ≤ / ×)',
    gStackedListTitle: 'Индивидуальные веса гадальных карт', gStackedListHlp: '0 = отключить мусорные карты из колод; >1 = повысить шанс редких карт.',
    gValdoTitle: 'Шкатулка Вальдо',
    gValdoDesc: 'Управляет весами наград, свойствами карт, шансом Void-карты и цветом фойла при открытии Шкатулки Вальдо. Полностью изолировано от таблиц боссов.',
    gValdoEnabled: 'Включить свои правила Шкатулки Вальдо',
    gValdoUseLoot: 'Учитывать глобальные веса уников из вкладки «Лут»',
    gValdoUseLootHlp: 'Если выключено — действуют только веса этого раздела. Таблицы боссов не влияют никогда.',
    gValdoCopyLoot: 'Скопировать веса из Лута',
    gValdoTier: 'Быстрый множитель редких наград T0/T1 (вес ≤ / ×)',
    gValdoMapRules: 'Свойства карты и оформление фойла',
    gValdoModsMin: 'Мин. модов карты',
    gValdoModsMax: 'Макс. модов карты',
    gValdoVoidPct: 'Шанс Void-карты (%)',
    gValdoFoil: 'Цвет фойла',
    gValdoFoilOpt0: 'Как в ванили (по карте)',
    gValdoFoilOpt7: 'Небесный (#7)',
    gValdoFoilOpt8: 'Аметист (#8)',
    gValdoFoilOpt9: 'Изумруд (#9)',
    gValdoFoilOpt10: 'Рубин (#10)',
    gValdoFoilOpt11: 'Кобальт (#11)',
    gValdoFoilOpt12: 'Закат (#12)',
    gValdoModsTitle: 'Моды карт Вальдо (111 свойств)',
    gValdoModsHlp: ' — сверните или раскройте для точечной настройки. 0 = отключить мод.',
    gValdoModsSearchPh: 'Поиск мода карты по названию или ID...',
    gValdoListTitle: 'Награды Шкатулки Вальдо (299 уникальных)',
    gValdoListHlp: '0 = полностью запретить выпадение; >1 = повысить шанс. Поддерживаются общие имена и классовые варианты.',
    gValdoMapsPrefix: 'Карт в таблице:',
    gSimKpiVoid: 'Шанс Void-карт',
    gSimFoilsTitle: 'Распределение фойлов',
    gSimTitle: 'Симулятор (10 000 попыток)', gSimRun: 'Запустить симуляцию (10 000)', gSimRunning: 'Считаю...',
    gSimBaseFilter: 'Поиск базового предмета', gSimBaseFilterPh: 'Например: Heavy Belt, Leather Belt...',
    gSimBase: 'Базовый предмет', gSimTarget: 'Целевой предмет (опционально)', gSimTargetAny: '— любой —',
    gSimTargetPh: 'Например: Mageblood, Headhunter...',
    gSimTargetUniquePh: 'Например: Mageblood, Headhunter...',
    gSimTargetCardPh: 'Например: The Apothecary, House of Mirrors...',
    gSimGroup: 'Класс и габарит предмета', gSimIlvl: 'Уровень предмета (ilvl)', gSimSource: 'Исходный предмет (исключить)',
    gSimKpiTotal: 'Всего уников', gSimKpiEff: 'Эфф. шанс базы', gSimKpiPool: 'В пуле', gSimKpiTarget: 'Целевой дроп', gSimKpiAvg: 'Среднее на 1 шт.',
    gSimTopTitle: 'Топ-15 частых выпадений', gSimRareTitle: 'Топ-15 редких выпадений', gSimDistTitle: 'Распределение по уникам базы',
    gSimThItem: 'Предмет', gSimThHits: 'Выпало', gSimThPct: 'Шанс %', gSimThAvg: 'Среднее попыток', gSimThWeight: 'Вес (баз. → эфф.)',
    gSimNoHits: 'Ни одного выпадения за 10 000 попыток.',
    gEffWeight: 'Эфф. вес', gFoilVariants: 'Фойл-вариантов:', gSearchPh: 'Поиск по названию...',
    gThItem: 'Предмет', gThBase: 'Баз. вес', gThEff: 'Эфф. вес', gThPresets: 'Быстрые пресеты', gThWeight: 'Вес ×',
    gTpUncommon: 'Нечастые', gTpBroad: 'Широкий пул', gListEmpty: 'Ничего не найдено',
    gToastSaved: 'Настройки Гамбы сохранены и применены!', gToastReset: 'Настройки Гамбы сброшены в ваниль.',
    gToastCopied: n => `Скопировано весов из Лута: ${n}`,
    chgNavTitle: 'Навигатор изменений', chgNavEmpty: 'Все настройки соответствуют стандартным значениям сервера.',
    chgNavFilterPh: 'Фильтр по названию или разделу...', chgNavClose: 'Закрыть', modBadgeLbl: 'Изменено'
  },
  en: {
    tabBuilder: 'Item Builder', tabCore: 'Compatibility', tabTrees: 'Trees', tabConsole: 'Admin', tabLabOrb: 'Labyrinth Enchant Orb', tabGems: 'Gems', tabAwk: 'Awakened Gems', tabUniques: 'Uniques', tabIdols: 'Restored Content', restoredIdols: 'Idols', tabAffliction: 'Wildwood & Charms', tabCadiro: 'Cadiro & Fated', tabMirage: 'Mirage (Faridun)', tabLoot: 'Loot', tabExciting: 'Exciting & Smart Loot', tabGamba: 'Economy', tabCosmetics: 'Cosmetics & Pets', tabCrafting: 'Crafting & Pools', tabLeagues: 'League Mechanics', tabDifficulty: 'Difficulty', tabCampaign: 'QoL', tabQol: 'QoL', campaignTab: 'Campaign',
    clientTooltipNotice: 'The game shows original tooltips. See current values on the guest portal :7076.',
    clientTooltipHide: 'Hide',
    clientTooltipShow: 'About in-game tooltips :7076',
    gemEditorTab: 'Gem Editor', lootWeightsTab: 'Weights & Drops', tabLootGenerator: 'Loot Generator', lootFilterTab: 'Loot Filter',
    campaignGeneralTab: 'General Settings', tabSkipCampaign: 'Skip Campaign', tabFastCampaign: 'Fast Campaign', tabChallenges: 'Ladder & Achievements', tabAccess: 'Access & Server',
    gemsPageTitle: 'Skill & Support Gem Editor', gemsPageSub: 'Changes apply live without restarting the server. In-game: /bs_gem <name> [lvl] [qual].',
    awkPageSub: 'Drop chances & pool weights for all 38 Awakened support gems from Maven & Invitations.',
    uniquesPageTitle: 'Unique Items Editor', uniquesPageSub: 'Edit implicits, explicit mods, roll ranges & required levels. In-game: /bs_unique <name>.',
    idolsPageTitle: 'Atlas Idols (Legacy of Phrecia)', iSubScaling: 'Map Scaling', iSubMods: 'Idol Affixes', iSubUniques: '41 Unique Idols',
    lCalcMaps: 'Maps',
    searchPh: 'Search by name or ID...', onlyMod: 'Modified only', allTags: 'All tags',
    colAll: 'All', colStr: 'STR', colDex: 'DEX', colInt: 'INT', colWhite: 'White',
    catAll: 'All', catNormal: 'Normal', catTrans: 'Transfigured', catSupport: 'Supports', catExc: 'Exceptional', catAwk: 'Awakened',
    gemTag: { AoE: 'Area of effect', Attack: 'Attack', Aura: 'Aura', Awakened: 'Awakened', Brand: 'Brand', Channel: 'Channelling', Chaos: 'Chaos', Cold: 'Cold', Curse: 'Curse', Exceptional: 'Exceptional', Fire: 'Fire', Golem: 'Golem', Guard: 'Guard', Herald: 'Herald', Instant: 'Instant', Lightning: 'Lightning', Melee: 'Melee', Mine: 'Mine', Minion: 'Minion', Nova: 'Nova', Physical: 'Physical', Projectile: 'Projectile', Slam: 'Slam', Spell: 'Spell', Strike: 'Strike', Support: 'Support', Totem: 'Totem', Transfigured: 'Transfigured', Trap: 'Trap', Travel: 'Travel', Vaal: 'Vaal', Warcry: 'Warcry' },
    chooseGem: 'Gem editor', chooseUnique: 'Item modifiers',
    gemCatBadge: { normal: 'Normal', transfigured: 'Transfigured', support: 'Support', exceptional: 'Exceptional', awakened: 'Awakened' },
    modTag: 'MOD', maxLvl: 'max lvl',
    gemListEmpty: 'No gems match the current filters.',
    gemListCount: (shown, total) => shown < total ? `Showing ${shown} of ${total} (refine search)` : `Showing: ${total}`,
    bonusLvlPh: '+Lvl', bonusQualPh: '+Qual%',
    customStatKeyPh: 'Search stat (e.g. Numb, projectiles, cooldown, mana)...',
    clearStatTitle: 'Clear override',
    removeBaseStatTitle: 'Remove native stat',
    restoreBaseStatTitle: 'Restore native stat',
    statRemovedBadge: 'Removed',
    protectedStatConfirmTitle: 'Remove system stat?',
    protectedStatConfirmBody: k => `Stat "${k}" is used by the core for casting, classification, or skill display. Removing it may break the skill (you can restore it via ↺ or Reset to Vanilla). Continue?`,
    empty: 'Choose a gem on the left to edit its stats and compare levels.',
    modified: 'Modified', vanilla: 'Vanilla',
    gemCoreSec: 'Core Parameters & Costs',
    gemInspectLvl: lvl => `Baseline at lvl ${lvl}`,
    gemQualitySec: 'Gem Quality (effect per 1% / 20%)',
    gemQualityHint: 'Edit per-1% values, remove native stats, or add custom quality stats',
    gemQualityNone: 'This gem has no native quality bonuses — you can add a custom one below.',
    gemQualityPer1: 'Per 1%', gemQualityAt20: 'At 20%', gemQualityScaled: 'Final at 20%',
    gemQualAddKeyPh: 'Add quality stat (search by name or ID)...',
    gemQualAddValPh: 'Per 1%',
    gemQualAddBtn: 'Add to Quality',
    gemQualRemoveTitle: 'Remove quality stat',
    gemQualRestoreTitle: 'Restore native quality stat',
    gemQualResetValTitle: 'Reset value to vanilla',
    gemQualRemovedBadge: 'Removed',
    gemQualCustomBadge: 'Custom',
    gemQualCoreNote: 'Core note: gem XP quality bonus (Enhance/Empower/Enlighten) and Voltaxic Burst fractional remainder are read directly from client tables.',
    gemQualXpWarn: 'Core limit: quality XP bonus (local_gem_experience_gain_+%) is read directly from game tables without a hook — editing this stat or Quality Effect Scale does not change gem XP gain.',
    gemCoreLimitBadge: 'Core limit',
    gemQualEffectPct: 'Quality Effect Scale (%)',
    hlpGemQualEffectPct: '0 = baseline, +100 = doubles quality bonus (works on active, support & 0% Q + bonus quality)',
    gemCostMult: 'Support Cost Multiplier (%)',
    hlpGemCostMult: 'Empty = vanilla. Example: 100 = ×1.0, 250 = ×2.5 (applies to mana, life, ES and reservation)',
    gemManaCostPct: 'Mana Cost Change (%)',
    hlpGemManaCostPct: 'Negative reduces cost (e.g. −50 = half cost), 0 = unchanged',
    gemCooldown: 'Base Cooldown (ms) & Recovery (%)',
    hlpGemCooldown: 'Left: custom base cooldown in ms (empty = vanilla); right: cooldown recovery rate (%)',
    gemCooldownMsPh: 'ms (vanilla)', gemCooldownSpdPh: '+% CDR',
    gemCastCrit: 'Cast Time (ms) & Base Crit (+%)',
    hlpGemCastCrit: 'Left: base spell cast time override (min 50 ms; 0 ms / instant cast is not supported by core, empty = vanilla); right: added base crit chance (%)',
    gemCastMsPh: 'ms (vanilla)', gemCritPh: '+% crit',
    gemSupportModsTitle: 'Key Support Modifiers (Damage & Triggers)',
    gemSpecMana: 'Mana cost', gemSpecLife: 'Life cost', gemSpecEs: 'ES cost', gemSpecRage: 'Rage',
    gemSpecReserve: 'Reservation', gemSpecCostMult: 'Cost mult', gemSpecCooldown: 'Cooldown',
    gemSpecUses: 'Uses', gemSpecCast: 'Cast time', gemSpecCrit: 'Base crit',
    gemSpecDmgEff: 'Dmg eff.', gemSpecBaseMult: 'Base mult', gemSpecAtkSpd: 'Atk speed',
    gemStatAcEmpty: 'No matching stats found',
    gemStatAcGemTag: 'Gem',
    dmgPct: 'General Damage (%)', hlpDmgPct: 'Adds a final skill damage multiplier (0 = unchanged)',
    dmgPerLvl: 'Damage Scaling per Level (%)', hlpDmgPerLvl: 'Extra % damage per level above 1',
    speedPct: 'Attack / Cast Speed (%)', hlpSpeedPct: 'Attack and cast speed — extreme values may cause minor animation desync',
    aoe: 'Flat Radius (+N) & AoE (%)', hlpAoe: 'Left: +N base radius (cells, 10 = 1 m); right: % area of effect',
    effectPct: 'Support / Aura / Curse / Herald / Golem Effect (%)', hlpEffectPct: 'Scales aura, curse, herald/golem buff effect, and numeric support stats (skips values == 1 and keys in Exact Stats).',
    hlpEffectPctDisabled: 'Not applicable to this skill (Support, Aura, Curse, Herald, or buff-granting Golem only).',
    bonusLvlQual: 'Bonus Level (+N) & Quality (+%)', hlpBonusLvlQual: 'Supports: +lvl/+qual to supported gems; actives: level/quality stat delta',
    apply: 'Apply', resetGem: 'Reset to Vanilla', copyPatch: 'Copy Patch Notes',
    previewTitle: 'Live Preview (Before → After)', noChanges: 'No changes (vanilla)',
    exactStats: 'Exact Stats & Support Modifiers', addStat: 'Add Stat',
    thStatKey: 'Stat', thStatBase: 'Base', thStatOverride: 'Override',
    awkSources: 'Awakened Gem Drop Chances by Source (%)', saveAwk: 'Save Awakened Settings',
    awkMaster: 'Awakened gem drops',
    atlas10: '10-Boss Maven Invitation (Atlas5)', hlpAtlas10: '10-boss Atlas invitation only (excludes story Atlas1..4)',
    endgameInv: 'Endgame Invitations (Void1..6)', hlpEndgameInv: 'Formed / Twisted / Forgotten / Hidden / Elderslayers / Feared',
    normalMaven: 'Normal Maven', hlpNormalMaven: 'Drop chance for the 35 ordinary Awakened supports',
    uberMaven: 'Uber Maven', hlpUberMaven: 'Drop chance for the 35 ordinary Awakened supports',
    excBlock: '3 Exceptional (Uber % / Normal %)', excAllowNormal: 'Allow Exceptional drops from Normal Maven too',
    excUberTitle: 'Uber Maven (%)', excNormalTitle: 'Normal Maven (%)',
    regBoss: 'Extra drops from regular Atlas bosses', hlpRegBoss: 'Extra chance to get a gem after defeating a map boss.',
    awkList: 'All 38 Awakened Gems (enable/disable & pool weight)',
    thAwkOn: 'On', thAwkName: 'Gem', thAwkPool: 'Pool', thAwkWeight: 'Weight',
    poolOrd: 'Ordinary (35)', poolExc: 'Exceptional (3)',
    toastSaved: 'Saved & applied live!', toastReset: 'Gem reset to vanilla.',
    toastCopied: 'Patch notes copied to clipboard!', toastAwkSaved: 'Awakened settings saved!',
    modCount: n => `Applied · ${n}`, awkOn: 'Awakened: ON', awkOff: 'Awakened: OFF', lvl: 'Lvl',
    uSearchPh: 'Search unique by name or base...', uEmpty: 'Choose a unique item on the left to edit its modifiers and level requirement.',
    uListEmpty: 'No uniques match the current filters.',
    uCatAll: 'All', uCatWeapon: 'Weapons', uCatArmour: 'Armour', uCatJewellery: 'Jewellery', uCatFlask: 'Flasks', uCatJewel: 'Jewels', uCatMap: 'Maps', uCatOther: 'Other',
    uCatBadge: { weapon: 'Weapon', armour: 'Armour', jewellery: 'Jewellery', flask: 'Flask', jewel: 'Jewel', map: 'Map', other: 'Other' },
    uReqLvl: 'Required Level', uReqDef: lvl => `Vanilla: lvl ${lvl} (empty = unchanged)`,
    uImplicits: 'Implicits', uExplicits: 'Explicit Mods', uAddMod: '+ Add Property',
    uNoMods: 'No modifiers', uDisable: 'Disable', uRestore: 'Restore', uRemove: 'Remove',
    uApply: 'Save Unique', uReset: 'Reset to Vanilla', uToastReset: 'Unique reset to vanilla.',
    uStatDefault: (min, max) => `default: ${min}..${max}`,
    uModalTitleImp: 'Add Implicit Modifier', uModalTitleExp: 'Add Explicit Modifier',
    uModSearchPh: 'Search modifier (e.g. maximum Life, movement speed, culling strike, ID)...',
    uModSearchEmpty: 'No modifiers match your search.',
    uModCatAll: 'All', uModCatUnique: 'Unique', uModCatNormal: 'Normal', uModCatInfluence: 'Influence', uModCatSynthesis: 'Synthesis', uModCatImplicit: 'Implicit', uModCatFlask: 'Flask', uModCatJewel: 'Jewel',
    uModCatBadge: { unique: 'Unique', normal: 'Normal', influence: 'Influence', synthesis: 'Synthesis', implicit: 'Implicit', flask: 'Flask', jewel: 'Jewel' },
    uModCatFallback: 'mod', uModLvl: 'lvl', uCloseModal: 'Close',
    uConfirmAdd: 'Add to Unique', uCount: (shown, total) => shown < total ? `Showing ${shown} of ${total} (refine search)` : `Showing: ${total}`,
    uPreviewChanges: n => n === 1 ? '1 change' : `${n} changes`,
    uPrevSecStats: 'Modified Stats',
    uPrevSecAdded: 'Added Modifiers',
    uPrevSecDisabled: 'Disabled Modifiers',
    uBadgeModified: 'Modified',
    uBadgeAdded: 'Added',
    uBadgeAddedShort: 'Added',
    uBadgeDisabled: 'Disabled',
    uBadgeDisabledShort: 'Disabled',
    uBadgeGrantedSkill: 'Fixed level',
    uGrantedSkillWarnFallback: 'Core limit: editing this value changes display/stat text only — the actual granted skill level is fixed in the game tables.',
    uTagImplicit: 'Implicit',
    uTagExplicit: 'Explicit',
    uStatWas: range => `was: ${range}`,
    iSysTitle: 'Idol System Core Settings', iSysPanelHlp: 'Native 4×5 Atlas left side panel (20 cells) — 100% server-side.',
    iSysEnabled: 'Enable Idol system', iSysAtlasTree: 'Keep Atlas passive tree', iSysFaustus: 'Faustus Idol gamble tab',
    iSysUniqueIdols: 'Unique Idols', iSysUniqueToggleHlp: 'When off: blocked from drops, Faustus gambles, and placed 4×5 panel effects & map load',
    iSysNightmareOnly: 'Nightmare maps only', iSysNightmareToggleHlp: 'T17 only: Sanctuary, Citadel, Fortress, Abomination, Ziggurat',
    iSysDropRate: 'Map Idol drop rate multiplier', iSysDropRateHlp: 'Controls Idol drop rate. IIQ has no effect. Set 0 to disable.',
    iSysMinLevel: 'Minimum area level', iSysMinLevelHlp: '68+ applies to Atlas maps only. Below 68 also allows campaign and side areas.',
    iSysUniqueChance: 'Unique Idol chance (%)', iSysUniqueChanceHlp: 'Chance per dropped idol or 1×1 idol gamble at Faustus',
    iSysBaseDrop: 'Base: ×0.2', iSysBaseLvl: 'Base: 68', iSysBaseUnique: 'Base: 0.5%', iSysDisabledBadge: 'Disabled',
    iSysNightmareBadge: 'Nightmare only (T17)', iSysUniquesOffBanner: 'Unique Idols are disabled in core settings — drops, Faustus gambles, and 4×5 panel effects are inactive. You can still edit their stats below.',
    iMapTitle: 'Idol Map Difficulty Scaling ("Greed Tax")', iMapEnabled: 'Enable map scaling',
    iMapMode: 'Load unit mode', iScaleBaseMode: 'Base: Mods',
    iModeMods: 'By active mods (recommended)', iModeSize: 'By size weights (1×1..2×2)', iModeCells: 'By occupied cells (1..20)', iModeCount: 'By idol count',
    iModeHintMods: 'Sum of active idol mods', iModeHintSize: 'Size weights 1×1..2×2 and uniques', iModeHintCells: 'Occupied panel cells (1..20)', iModeHintCount: 'Total count of active idols',
    iFreeThreshold: 'Free threshold (units)', iScaleBaseFree: 'Base: 0', iHlpFree: 'First N units add no penalty (incl. base)',
    iExponent: 'Growth curve (exponent)', iScaleBaseExp: 'Base: 0.7', iHlpExp: '0.7 softer · 1.0 linear · 1.4 steeper',
    iUniqueModW: 'Unique Idol weight (units)', iScaleBaseUniqueW: 'Base: 4', iUniqueModWHlp: 'For «By active mods» mode', iUniqueSizeB: 'Unique bonus',
    iMatStat: 'Parameter', iMatBase: 'Base (when > 0)', iMatPer: 'Per unit', iResetRow: 'Reset row',
    iMatLife: 'Monster Life (%)', iMatDmg: 'Monster Damage (%)', iMatSpd: 'Monster Speed (%)', iMatExtra: 'Extra stat',
    iMatSpdNote: 'Attack, cast & movement speed',
    iExtraNone: 'None', iExtraPhysDr: 'Phys Damage Reduction (%)', iExtraEleRes: 'Elemental Resistances (%)', iExtraCrit: 'Crit (chance% / ×0.25 multi)', iExtraLifeEs: 'Life as Energy Shield (%)',
    iPreviewTitle: 'Live Map Difficulty Preview (4 scenarios)',
    thIScen: '4×5 panel scenario', thIUnits: 'Units (eff.)', thILife: 'Monster Life', thIDmg: 'Monster Damage', thISpd: 'Speed (ATK/CAST/MS)', thIExtra: 'Extra stat',
    iScen1: '1 idol (start: 1×1, 4 mods)', iScen10: '10 cells (half: 2×2 + 2×2 + 1×2)', iScen16: '16 cells (4× 2×2)', iScen20: '20 cells (full 4×5 panel: 8 idols)',
    iModsTitle: 'Regular / Rare Idol Affix Editor', iHlpCmd: 'Configure Idol drops, map scaling, affixes, and 41 Unique Idols. In-game: /idols, /idols rescue, /bs_idol <name>, /bs_idol_rescale.',
    iGlobalScale: 'Global roll scale (%):', iSaveScale: 'Apply %', iSaveConfig: 'Save settings', iResetAll: 'Reset all Idols',
    iModSearchPh: 'Search Idol mod (e.g. Breach, Scarab, Harvest, ID)...',
    iSideLbl: 'Type:', iSizeLbl: 'Size:',
    iSideAll: 'All', iSidePre: 'Prefixes', iSideSuf: 'Suffixes', iSideImp: 'Implicits',
    iStatMin: 'Minimum', iStatMax: 'Maximum', iSidePreSing: 'prefix', iSideSufSing: 'suffix', iSideImpSing: 'implicit',
    iModListEmpty: 'No Idol affixes match the current filters.',
    iModCount: (shown, filtered, total) => filtered === 0 ? `Found: 0 of ${total}` : (shown < filtered ? (filtered === total ? `Showing ${shown} of ${total} (refine search)` : `Showing ${shown} of ${filtered} (${total} total, refine search)`) : (filtered < total ? `Found: ${filtered} of ${total}` : `Total: ${total}`)),
    iUniquesTitle: '41 Unique Idols (Legacy of Phrecia)', iHlpUniques: 'Click a card to edit it in the Uniques tab.',
    iUniqueSearchPh: 'Search Unique Idol...', iEditUnique: 'Edit →', iBinaryTag: 'flag',
    iUniqueListEmpty: 'No Unique Idols match your search.',
    iUniqueCount: (shown, total) => shown < total ? `Showing ${shown} of ${total}` : `Total: ${total}`,
    iToastSaved: 'Idol settings saved & applied live!', iToastReset: 'All Idol settings reset to vanilla.',

    // Presets
    pLeagueBtn: 'League Profiles',
    pTitle: 'Presets',
    pBtnLabel: 'Presets ▾',
    pNone: '— no saved presets —',
    pSelect: '— select preset —',
    pBuiltInTag: 'Built-in', pUserTag: 'Mine',
    pApply: 'Apply', pSaveAs: 'Save As...', pOverwrite: 'Update', pDelete: 'Delete', pExportImport: 'Export / Import',
    pPromptName: 'Only settings applied on the server will be saved. Unsaved edits will be excluded.\n\nPreset name:',
    pNameLabel: 'Preset name',
    pConfirmDelete: name => `Delete preset "${name}"?`,
    pConfirmOverwrite: name => `Overwrite preset "${name}" with current settings?`,
    pToastApplied: name => `Preset "${name}" applied!`,
    pToastSaved: name => `Preset "${name}" saved!`,
    pToastDeleted: 'Preset deleted.',
    pToastImported: 'Preset imported!',
    diskSaveError: 'Disk write failed. Check the server log. Some changes may have been applied.',
    presetInvalid: 'Check the preset JSON, scope and section contents.',
    presetError: 'The preset operation failed.',
    presetRefreshError: 'Could not refresh data after the preset operation.',
    connectionError: 'No server response. Check the current state before retrying.',
    pLeagueTitle: 'Balance profile · excludes access settings',
    pLeagueHlp: 'Profiles include saved balance, cosmetics, crafting, league, difficulty, campaign (including Skip and Fast Campaign), challenge and ladder settings. Access settings are saved separately.',
    pLeagueHistoryBtn: 'History & rollback',
    pLeagueCreateTitle: 'Create Profile from Current Settings',
    pLeagueNamePh: 'Profile name (e.g. League 3.29 — Hardcore)',
    pLeagueDescPh: 'Short description (optional)',
    pLeagueCreateBtn: 'Create Profile',
    pLeagueNameReq: 'Enter a profile name.',
    pLeagueEmptyTitle: 'No saved league profiles yet',
    pLeagueEmptySub: 'Save a snapshot of your current server settings above or import a JSON profile.',
    pLeagueSavedTitle: 'Saved Profiles',
    pBuiltinTitle: 'Built-in League Profiles',
    pBuiltinMatch: 'Matches',
    pBuiltinConfirm: name => `Apply “${name}” to all balance sections? Your current configuration will be saved automatically in revision history before replacement.`,
    pLeagueSections: n => `Sections: ${n}`,
    pLeagueAllSections: 'All sections',
    pLeagueExportJson: 'JSON',
    pLeagueCurrentChanges: n => `Active server edits: ${n}`,
    pExportTitle: 'Export / Import Preset (JSON)',
    pExportCopy: 'Copy selected preset JSON',
    pImportBtn: 'Import JSON',
    pImportApplyChk: 'Apply immediately after import',
    pImportPh: 'Paste preset JSON here...',

    // Loot & Weights
    lTitle: 'Loot & Drop Weights',
    lIntro: 'Tune drop quantity & rarity by monster difficulty, rare affixes, chests, rarity tiers and individual items. In-game: /bs_loot_info.',
    lSave: 'Save Settings', lReset: 'Reset to Vanilla',
    lSubMonsters: 'Monsters & Difficulty', lSubCategories: 'Categories & Tiers', lSubItems: 'Single Items & Sources',
    lCalcTitle: 'Live Effective Result (Global × Monster Profile × Affix Bonus)',
    lCalcNormal: 'Normal Monster', lCalcRare4: 'Rare (4 Affixes)', lCalcMapBoss: 'Map Boss', lCalcUber: 'Uber Boss',
    lProfilesTitle: 'Loot Multipliers by Monster Type',
    lProfilesHlp: '1.0 = vanilla. When a monster also matches a special encounter (e.g. Essence Rare or Tormented Boss), multipliers stack multiplicatively.',
    lGrpBase: 'Normal & Rare', lGrpBosses: 'Bosses (Map / Pinnacle / Uber)', lGrpSpecial: 'Special Encounters',
    thLMType: 'Monster Type', thLMGold: 'Gold (×)', thLMMaps: 'Maps (×)', thLMCards: 'Div Cards (×)', thLMScarabs: 'Scarabs (×)',
    lAffixTitle: 'Rare Monster Affix Count Bonus',
    lAffixEnabled: 'Enable affix bonus',
    lAffixMin: 'Starting from N affixes', lAffixMinHlp: '0 = every affix grants bonus; 2 = bonus from 3rd affix onward',
    lAffixIiq: '+IIQ per affix (%)', lAffixIir: '+IIR per affix (%)', lAffixGold: '+Gold per affix (%)',
    lAffixCards: '+Div Cards per affix (%)', lAffixScarabs: '+Scarabs per affix (%)',
    lDangerTitle: 'Extra Bonus for Dangerous Monster Mods',
    lDangerHlp: "Each matching dangerous mod multiplies IIQ and IIR, even with the rare affix count bonus off.",
    lDangerPh: 'Custom mod (name substring or ID)...',
    lAddDanger: '+ Add',
    lDangerEmpty: 'No dangerous mod overrides added yet',
    lDangerMultLbl: 'IIQ/IIR ×',
    lDangerMultTip: 'IIQ and IIR multiplier when killing a monster with this mod',
    lChestsTitle: 'Chests, Strongboxes & League Containers',
    lChestsHlp: '1.0 = vanilla. Above 1.0 adds proportional chance for extra drops on open; below 1.0 thins drops. Smuggler’s Cache and league chests are isolated from Regular Chests.',
    lChestQty: 'Regular Chests', lChestQtyHlp: 'World and map chests, barrels, and crates',
    lStrongboxQty: 'Strongboxes', lStrongboxQtyHlp: 'Regular & corrupted strongboxes',
    lVaalQty: 'Vaal Vessels', lVaalQtyHlp: 'Vaal side area final vessels',
    lSmugglersCacheQty: 'Smuggler’s Cache (Heist)', lSmugglersCacheQtyHlp: 'Isolated from Regular Chests: Heist contracts, blueprints, and markers',
    lHeistChestQty: 'Heist Reward Chests', lHeistChestQtyHlp: 'Reward chests inside Heist contracts and blueprints',
    lLeagueChestQty: 'League Chests', lLeagueChestQtyHlp: 'Blight, Expedition, Betrayal, Incursion, Delve, Legion, and Labyrinth',
    lCatGlobalTitle: 'Global Kill Multipliers',
    lCatGlobalHlp: 'Base multiplier applied to all monster kills before difficulty profiles.',
    lCatKindsTitle: 'Pool Weight Ratio',
    lCatKindsHlp: 'Redistributes shares inside the base 40/4/8/48 pool; use independent multipliers on the right to keep proportions unchanged.',
    lCatIndepTitle: 'Independent Category Multipliers',
    lCatIndepHlp: 'Boost or trim drops of only the chosen category (0–10×) without affecting other loot.',
    lTiersTitle: 'Quick Rare Tier Multipliers',
    lTiersHlp: 'Boost rare tiers without editing hundreds of items. Left: base weight threshold (≤), right: multiplier (1.0 = off).',
    lTierRareCurr: 'Rare Currency',
    lTierRareCard: 'Rare Divination Cards',
    lTierRareScarab: 'Rare Scarabs',
    lTierRareUnique: 'Rare T0/T1 Uniques',
    lTierThreshTip: 'Base weight threshold (≤)',
    lTierMultTip: 'Weight multiplier (×)',
    lTierMatch: (n, samples) => n === 0 ? 'Matches 0 items' : `Matches ${n} items: ${samples.join(', ')}${n > samples.length ? '…' : ''}`,
    lTpT0: 'T0 Only', lTpT01: 'T0 + T1', lTpRare: 'Rare', lTpVeryRare: 'Very Rare',
    lItemsTitle: 'Single Item & Per-Source Weights',
    lItemsHlp: 'Shares refer to the pool at the selected level. Zero keeps the slot in the pool. Disabled uniques drop as rares of the same base. Other disabled items do not drop.',
    uDropTitle: 'Drop tier', uDropOrig: 'Orig', uDropOff: 'Off', uDropRare: 'Off (→ rare)',
    uDropHint: 'Buttons immediately replace source overrides with one global weight. Off drops a rare of the same base.',
    uDropNoBase: 'No base weight available for tier calculation.',
    uDropSync: 'Sync targeted divination cards',
    uDropNoCards: 'No cards with a guaranteed reward for this unique.',
    uDropDraft: 'Save or discard pending changes to these weights in Loot first.',
    lItemSearchPh: 'Search by name (Divine, Apothecary, Mageblood, Ambush)...',
    lOnlyDroppable: 'Only in this level’s pool',
    lShowIds: 'Show technical IDs',
    lSortRare: 'Rarest first (weight ↑)', lSortCommon: 'Most common first (weight ↓)', lSortAlpha: 'Alphabetical (A–Z)', lSortMod: 'Modified first',
    lCatCurrency: 'Currency', lCatCard: 'Div Cards', lCatScarab: 'Scarabs', lCatUnique: 'Uniques',
    lBaseWeight: 'Base weight', lFactor: 'Factor ×', lApplyGlobal: 'Apply globally',
    lSrcGlobalShort: 'Global', lWeightShort: 'Weight ×', lSources: 'Sources', lSrcStrongboxShort: 'Strongboxes', lSrcContainerShort: 'Chests', lResetRow: 'Reset override',
  lSrcHint: 'Source weights override the global weight for matching drops. A global zero disables the unique for all sources.',
  lZone: 'Area level:', lZoneHlp: 'Recalculate pool chances for the selected area level (map tier)',
  lNotInPool: lvl => `Not droppable at area level ${lvl} (or weight = 0)`, lNotInPoolShort: 'not in pool',
  lOneIn: n => `1 in ${n}`, lBreakdown: (b, t, i, e) => `base ${fmtWeightVal(b)} × tier ${t} × weight ${i} = ${fmtWeightVal(b * e)}`,
  cardScopeGlobal: 'Global pool', cardScopeMap: 'Maps', cardScopeMapBoss: 'Maps / Boss', cardScopeBoss: 'Boss', cardScopeLeague: 'League', cardScopeCampaign: 'Campaign',
  lLvlWarn: (l, z) => `Min drop level ${l} is above area level ${z}`, lLvlOk: l => `Min drop level: ${l}`,
  lIndivEdits: 'Individual edits', lNoTiers: 'Tier boosts off', lTierChipTip: w => `Tier boost for items with base weight ≤ ${w}`,
  lGGoldShort: 'Gold', lGMapsShort: 'Maps', lTierShortCurr: 'Currency', lTierShortCard: 'Div cards', lTierShortScarab: 'Scarabs', lTierShortUniq: 'Uniques',
  lItemsEmpty: 'No items match the current filters',
  lSrcGlobal: 'Global (+Breach)', lSrcMonsters: 'Monsters', lSrcStrongbox: 'Strongboxes', lSrcContainer: 'Chests / Gwennen',
    lRarAny: 'Any rarity', lRarRareUp: 'Rare / Unique / Boss', lRarUniqueBoss: 'Unique / Boss', lRarBoss: 'Bosses only',
    lToastSaved: 'Loot settings saved & applied live!', lToastReset: 'All loot settings reset to vanilla.',
    lToastGlobalApplied: 'Global weight applied to all sources for this unique!',
    lGGoldUsesQ: 'Multiply gold by Global.Quantity', lGRandomLimit: 'Ordinary rolls per kill (excludes boss rewards)', lGGoldLimit: 'Gold cap per kill after FullStack',
    lGQty: 'Item Quantity (IIQ)', lGRar: 'Item Rarity (IIR)', lGGold: 'Gold', lGMaps: 'Map Drop Chance',
    lGAreaIiq: 'Area IIQ Bonus (%)', lGAreaIir: 'Area IIR Bonus (%)',
    lKCurr: 'Currency', lKGems: 'Skill Gems', lKFlasks: 'Flasks', lKEquip: 'Equipment', lKCards: 'Divination Cards', lKScarabs: 'Scarabs',
    lIndCurr: 'Currency', lIndUniq: 'Unique Items', lIndGems: 'Skill Gems', lIndFlasks: 'Flasks', lIndEquip: 'Equipment (non-unique)', lIndCards: 'Divination Cards', lIndScarabs: 'Scarabs',
    lKFRec: 'Recovery Flasks (Life/Mana)', lKFUtil: 'Utility Flasks', lKFTinc: 'Tinctures',
    lStatusVanilla: 'Vanilla', lStatusOff: 'Off', lStatusActive: 'Active', lStatusActiveN: n => `Active (${n})`,
    pmNormal: 'Normal', pmMagic: 'Magic', pmRare: 'Rare', pmUnique: 'Unique',
    pmMapBoss: 'Map Boss', pmPinnacle: 'Pinnacle Boss', pmUber: 'Uber Boss (85+)',
    pmExile: 'Rogue Exile', pmEssence: 'Essence Monster', pmTorment: 'Tormented', pmLeague: 'League Monster',

    // Exciting & Well-Rolled
    ePageTitle: 'Exciting Items & Smart Loot',
    ePageSub: 'Well-Rolled ground drops, Alva / Syndicate / Delve special mods and rare unique-mod implicits. In-game: /bs_exciting.',
    eSave: 'Save Settings', eReset: 'Reset to Vanilla',
    eSubWellRolled: 'Smart Loot (Well-Rolled)', eSubSpecial: 'Special Mods (3+3)', eSubExciting: 'Exciting Items', eSubScaling: 'Difficulty & Sources',
    eWrTitle: 'Smart Loot (strictly within 3+3)', eWrDesc: 'Makes magic & rare ground drops noticeably better without breaking vanilla affix caps.',
    eWrEnabled: 'Enable Smart Loot',
    eWrRerolls: 'Reroll count (1–10)', eWrRerollsHlp: 'Server rolls the item N times and keeps the highest tier-score roll.',
    eWrCutPct: 'Cut bottom tiers (%)', eWrCutPctHlp: 'Drops the lowest X% tiers per mod family (always keeps at least the top tier).',
    eWrMinIlvl: 'Minimum item level (ilvl)', eWrMinIlvlHlp: 'Smart Loot applies only at or above this item level.',
    eWrTargets: 'Item categories', eWrEquip: 'Equipment', eWrJewels: 'Jewels', eWrFlasks: 'Flasks',
    eWrRarities: 'Rarities', eMagic: 'Magic', eRare: 'Rare', eUnique: 'Unique',
    eSpecFrac: 'Fractured Item (3+3)', eSpecFracHlp: 'Fractures 1 or 2 existing affixes within vanilla 3+3 limits.',
    eSpecAlva: 'Alva Temple Mod (Incursion)', eSpecAlvaHlp: 'Adds or replaces an affix with a compatible Temple mod (Tacati, Matatl, Topotante, etc.).',
    eSpecVeiled: 'Syndicate Mod (Betrayal)', eSpecVeiledHlp: 'Adds or replaces an affix with an unveiled signature Syndicate mod (works in all leagues).',
    eSpecDelve: 'Delve Mod (Subterranean)', eSpecDelveHlp: 'Adds or replaces an affix with a compatible Subterranean Delve mod.',
    eSpecOn: 'Enable', eSpecChance: 'Chance (1 in N)', eSpecIlvl: 'Min ilvl', eSpecCount: 'Fractured count (1–2)',
    eImpTitle: 'Unique Implicits', eImpDesc: 'Rare chance to gain a modifier from a unique item as an extra implicit.',
    eImpEnabled: 'Enable Unique Implicits',
    eImpC1: '1 implicit (1 in N)', eImpC2: '2 implicits (1 in N)', eImpC3: '3 implicits (1 in N)',
    eImpMode: 'Modifier matching mode', eImpThematic: 'Thematic (by slot role)', eImpSanity: 'Sanity (same slot only)', eImpWild: 'Wild (any gear slot)',
    eImpWeights: 'Weight by unique rarity', eImpWeightsHlp: 'Mods from rarer uniques (Mageblood, etc.) appear proportionally less often',
    eBlacklist: 'Modifier / class blacklist', eAddBl: '+ Add',
    eEmpTitle: 'Empowered Modifier', eEmpDesc: 'Boosts one beneficial modifier on the item by a random percentage.',
    eEmpEnabled: 'Enable Empowered Modifier', eEmpChance: 'Chance (1 in N)', eEmpRange: 'Boost range (%)',
    eExpTitle: 'Experimental: Exceed 3+3 Cap (OFF by default)',
    eExpDesc: 'Adds an extra fractured modifier beyond vanilla caps (7th on rare, 5th on jewel, 3rd on magic, +1 on unique).',
    eExpEnabled: 'Enable extra fractured mod', eExpInf: 'Influence mods', eExpInfHlp: 'Allow influence mod pool (Shaper, Elder, Conqueror)',
    ePresTitle: 'Presentation & Chat Alerts (server-only)',
    eMarkSynth: 'Filter rule for Synthesised items', eMarkSynthHlp: 'Includes a rule for all genuinely Synthesised items in the copyable text. Item properties are unaffected. Use chat announcements for other exciting drops.',
    eAnnounce: 'Announce in chat on drop', eAnnounceHlp: 'Sends a chat message when an exciting item drops.',
    eFilterTitle: 'Ready-to-paste rule for your .filter file (copy manually)', eCopyFilter: 'Copy Rule',
    eScCalcTitle: 'Live Effective Chances Preview (for active effects)',
    eScMonTitle: 'Chance Multiplier by Monster Type', eScMonHlp: '1.0 = base chance. E.g. 3.0 on Uber Boss turns 1 in 300 into 1 in 100.',
    thEScType: 'Monster Type', thEScMult: 'Chance Multiplier (×)',
    eScSrcTitle: 'Affix Bonus & Sources',
    eScAffixPct: '+% chance per rare monster affix', eScAffixHlp: 'E.g. +20% × 4 affixes = ×1.8 trigger chance.',
    eScWrScale: 'Scale Smart Loot on bosses & strongboxes', eScWrScaleHlp: 'Proportionally increases Well-Rolled reroll count on harder targets',
    eScChest: 'Regular Chests', eScStrongbox: 'Strongboxes', eScLeague: 'League Chests & Breach Tree',
    eCalcFrac: 'Fractured', eCalcImp: 'Implicits', eCalcEmp: 'Empowered', eOff: 'OFF',
    eToastSaved: 'Exciting & Smart Loot settings saved!', eToastReset: 'Exciting settings reset to vanilla.', eToastFilterCopied: 'Loot filter rule copied!',

    // Gamba
    gPageTitle: 'Gamba: Chance, Ancient, Reliquary, Stacked Deck & Valdo\'s Puzzle Box',
    gPageSub: 'Tune chances & independent weights for Orb of Chance, Ancient Orb, Voidborn Reliquary Key, Stacked Deck & Valdo\'s Puzzle Box + 10,000-roll simulator. In-game: /bs_gamba_info.',
    gSave: 'Save Settings', gReset: 'Reset to Vanilla',
    gPriceByCharLevelTitle: 'Vendor Gambling (Gold)',
    gPriceByCharLevel: 'Use this character’s level for pricing',
    gPriceByCharLevelHlp: 'When the pricing level exceeds the character level, Faustus and other vendors recalculate standard offers at the character level. Custom prices stay unchanged.',
    gSubChance: 'Orb of Chance', gSubAncient: 'Ancient Orb', gSubVoidborn: 'Voidborn Reliquary Key', gSubStacked: 'Stacked Deck', gSubValdo: 'Valdo\'s Puzzle Box', gSubFaustus: 'Faustus Exchange',
    gChanceTitle: 'Orb of Chance',
    gChanceDesc: 'Controls base chance to upgrade a Normal item into a Unique and per-unique weights (Hinekora\'s Lock compatible).',
    gChanceBasePct: 'Base unique chance (%)', gChanceBasePctHlp: (base, cap) => `Server default ${base}%. Effective chance is the base chance × min(1, total weight / ${cap}).`,
    gWeightMode: 'Weight mode', gUseLootUniques: 'Include global unique weights from Loot tab', gUseLootUniquesHlp: 'When off, uses independent weights for this orb only.',
    gCopyLootUniques: 'Copy weights from Loot',
    gChanceTier: 'Quick rare T0/T1 unique multiplier (weight ≤ / ×)',
    gChanceListTitle: 'Per-unique weights for Orb of Chance', gChanceListHlp: '0 = cannot be chanced; >1 = more likely among uniques of the same base.',
    gAncientTitle: 'Ancient Orb',
    gAncientDesc: 'Reforges a unique item into another unique of the same class & inventory size (Hinekora\'s Lock compatible).',
    gAncientTier: 'Quick rare T0/T1 unique multiplier (weight ≤ / ×)',
    gAncientListTitle: 'Per-unique weights for Ancient Orb', gAncientListHlp: '0 = exclude unique from Ancient Orb pool; 1.0 = stock weight.',
    gVoidbornTitle: 'Voidborn Reliquary Key',
    gVoidbornDesc: 'Overrides foil unique weights when opening the Relic Vault chest (ignores player-dropped items).',
    gVoidbornEnabled: 'Enable custom Reliquary weights',
    gVoidbornCopyLoot: 'Apply global Loot weights',
    gVoidbornTier: 'Quick rare foil unique multiplier (weight ≤ / ×)',
    gVoidbornListTitle: 'Foil uniques in Reliquary pool', gVoidbornListHlp: 'Loaded from stock reliquary outcomes. 0 = disable, up to 1,000,000.',
    gStackedTitle: 'Stacked Deck',
    gStackedDesc: 'Independent divination card weights when opening decks (plain click, Ctrl+click to inventory, Shift+click to ground).',
    gStackedEnabled: 'Enable custom Stacked Deck weights',
    gStackedUseLoot: 'Include divination card weights from Loot tab', gStackedUseLootHlp: 'When off, only weights configured here apply.',
    gStackedCopyLoot: 'Copy card weights from Loot',
    gStackedTier: 'Quick rare card multiplier (weight ≤ / ×)',
    gStackedListTitle: 'Per-card weights for Stacked Deck', gStackedListHlp: '0 = disable junk cards from decks; >1 = boost rare cards.',
    gValdoTitle: 'Valdo\'s Puzzle Box',
    gValdoDesc: 'Controls reward weights, map modifiers, Void map chance and foil style when opening Valdo\'s Puzzle Box. Completely isolated from boss loot tables.',
    gValdoEnabled: 'Enable custom Valdo\'s Puzzle Box rules',
    gValdoUseLoot: 'Include global unique weights from Loot tab',
    gValdoUseLootHlp: 'When off, only weights configured here apply. Boss loot tables never affect Valdo rolls.',
    gValdoCopyLoot: 'Copy weights from Loot',
    gValdoTier: 'Quick rare T0/T1 reward multiplier (weight ≤ / ×)',
    gValdoMapRules: 'Map modifiers & foil style',
    gValdoModsMin: 'Min map mods',
    gValdoModsMax: 'Max map mods',
    gValdoVoidPct: 'Void map chance (%)',
    gValdoFoil: 'Foil style',
    gValdoFoilOpt0: 'Vanilla (per outcome)',
    gValdoFoilOpt7: 'Celestial (#7)',
    gValdoFoilOpt8: 'Amethyst (#8)',
    gValdoFoilOpt9: 'Verdant (#9)',
    gValdoFoilOpt10: 'Ruby (#10)',
    gValdoFoilOpt11: 'Cobalt (#11)',
    gValdoFoilOpt12: 'Sunset (#12)',
    gValdoModsTitle: 'Valdo Map Modifiers (111 mods)',
    gValdoModsHlp: ' — expand to adjust or disable individual map mods (0 = disable).',
    gValdoModsSearchPh: 'Search map mod by name or ID...',
    gValdoListTitle: 'Valdo\'s Puzzle Box Rewards (299 uniques)',
    gValdoListHlp: '0 = completely ban from pool; >1 = boost drop chance. Supports base names and class variants.',
    gValdoMapsPrefix: 'Map outcomes:',
    gSimKpiVoid: 'Void map %',
    gSimFoilsTitle: 'Foil distribution',
    gSimTitle: 'Simulator (10,000 rolls)', gSimRun: 'Run Simulation (10,000)', gSimRunning: 'Simulating...',
    gSimBaseFilter: 'Search base item', gSimBaseFilterPh: 'e.g. Heavy Belt, Leather Belt...',
    gSimBase: 'Base item', gSimTarget: 'Target item (optional)', gSimTargetAny: '— any —',
    gSimTargetPh: 'e.g. Mageblood, Headhunter...',
    gSimTargetUniquePh: 'e.g. Mageblood, Headhunter...',
    gSimTargetCardPh: 'e.g. The Apothecary, House of Mirrors...',
    gSimGroup: 'Item class & size', gSimIlvl: 'Item level (ilvl)', gSimSource: 'Original item (exclude)',
    gSimKpiTotal: 'Total uniques', gSimKpiEff: 'Effective base %', gSimKpiPool: 'Pool size', gSimKpiTarget: 'Target hits', gSimKpiAvg: 'Avg rolls / hit',
    gSimTopTitle: 'Top 15 most frequent drops', gSimRareTitle: 'Top 15 rarest drops', gSimDistTitle: 'Unique distribution on base',
    gSimThItem: 'Item', gSimThHits: 'Hits', gSimThPct: 'Chance %', gSimThAvg: 'Avg rolls', gSimThWeight: 'Weight (base → eff.)',
    gSimNoHits: 'No hits in 10,000 rolls.',
    gEffWeight: 'Eff. weight', gFoilVariants: 'Foil variants:', gSearchPh: 'Search by name...',
    gThItem: 'Item', gThBase: 'Base', gThEff: 'Eff.', gThPresets: 'Quick presets', gThWeight: 'Weight ×',
    gTpUncommon: 'Uncommon', gTpBroad: 'Broad', gListEmpty: 'No matching items',
    gToastSaved: 'Gamba settings saved & applied live!', gToastReset: 'Gamba settings reset to vanilla.',
    gToastCopied: n => `Copied ${n} weight(s) from Loot`,
    chgNavTitle: 'Change Navigator', chgNavEmpty: 'All settings match default server values.',
    chgNavFilterPh: 'Filter by name or tab...', chgNavClose: 'Close', modBadgeLbl: 'Modified'
  }
};

let lang = typeof bsStorage !== 'undefined' ? bsStorage.getLang() : 'ru';
let gemModifiedCount = 0;
let uniqueModifiedCount = 0;
let studioChangesState = null;
let changesNavQuery = '';
let changesRefreshTimer = 0;

// Presets cache by scope
const presetsByScope = { gems: [], uniques: [], idols: [], loot: [], exciting: [], gamba: [], all: [] };
const selectedPresetByScope = { gems: '', uniques: '', idols: '', loot: '', exciting: '', gamba: '', all: '' };

const $ = id => document.getElementById(id);
const T = () => I18N[lang];

function esc(s) {
  return String(s).replace(/[&<>"']/g, m => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[m]));
}

function fmtWeightVal(v) {
  const n = Number(v);
  if (!Number.isFinite(n) || n === 0) return '0';
  const a = Math.abs(n);
  if (a >= 1) return n.toFixed(4).replace(/\.?0+$/, '');
  if (a >= 0.0001) return n.toFixed(6).replace(/\.?0+$/, '');
  return n.toExponential(2);
}

function buildCardScopeBadgeHtml(scope, summary) {
  if (!scope || scope === 'global') return '';
  const t = T();
  const labels = {
    map: t.cardScopeMap,
    map_boss: t.cardScopeMapBoss,
    boss: t.cardScopeBoss,
    league: t.cardScopeLeague,
    campaign: t.cardScopeCampaign
  };
  const label = labels[scope];
  if (!label) return '';
  const tone = scope === 'boss' || scope === 'map_boss' ? ' is-boss' : scope === 'league' ? ' is-league' : '';
  const text = summary ? `${label}: ${summary}` : label;
  return `<span class="card-src-badge${tone}" title="${esc(text)}">${esc(text)}</span>`;
}

// ---- Item icons: /api/portal/icon proxy-cache with built-in SVG placeholders (never a broken image) ----
const BS_ICO_SVG = {
  item: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><rect x="5" y="4" width="14" height="16" rx="2"/><path d="M9 9h6M9 13h6"/></svg>',
  gem: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M6 4h12l4 6-10 11L2 10z"/><path d="M2 10h20M9 4l3 17M15 4l-3 17"/></svg>',
  currency: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="3"/></svg>',
  unique: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><path d="M12 3l2.6 5.6 6.1.7-4.5 4.2 1.2 6L12 16.5 6.6 19.5l1.2-6L3.3 9.3l6.1-.7z"/></svg>',
  cards: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><rect x="6" y="4" width="12" height="16" rx="2"/><path d="M9.5 9h5M9.5 12.5h5M9.5 16h3"/></svg>',
  key: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5"><circle cx="8" cy="15" r="4"/><path d="M11 12l7-7M16 7l2 2M14 9l2 2"/></svg>',
};
function bsIconFail(img) {
  const span = document.createElement('span');
  span.className = img.className + ' bs-ico-fallback';
  span.append(window.bsSprites.glyph(img.dataset.kind));
  img.replaceWith(span);
}
function renderEditorEmpty(element, icon, title, message) {
  if (!element) return;
  const artMap = { gem: 'gems', unique: 'uniques', tree: 'trees' };
  const art = artMap[icon];
  const nodes = [];
  if (art) {
    const img = document.createElement('img');
    img.className = 'studio-empty-art';
    img.loading = 'lazy';
    img.addEventListener('error', () => bsIconFail(img), { once: true });
    img.src = '/icons/nav/' + art + '.png';
    img.width = 44;
    img.height = 44;
    img.alt = '';
    img.decoding = 'async';
    img.setAttribute('aria-hidden', 'true');
    nodes.push(img);
  } else if (BS_ICO_SVG[icon]) {
    const holder = document.createElement('span');
    holder.setAttribute('aria-hidden', 'true');
    holder.append(window.bsSprites.glyph(icon, 36));
    nodes.push(holder);
  }
  const h3 = document.createElement('h3');
  h3.textContent = title ?? '';
  const p = document.createElement('p');
  p.textContent = message ?? '';
  nodes.push(h3, p);
  element.replaceChildren(...nodes);
}

function bsIco(art, kind = 'item', cls = '') {
  if (!art) return `<span class="bs-ico bs-ico-fallback ${esc(cls)}" aria-hidden="true">${BS_ICO_SVG[kind] || BS_ICO_SVG.item}</span>`;
  const sz = cls.includes('xl') ? 64 : cls.includes('lg') ? 40 : cls.includes('sm') ? 22 : 28;
  return `<img class="bs-ico ${esc(cls)}" width="${sz}" height="${sz}" data-kind="${esc(kind)}" loading="lazy" decoding="async" alt="" src="${window.bsSprites.url(art)}" onerror="bsIconFail(this)">`;
}

// Classic tab scripts share this JSON client. Keep window.fetch untouched.
function apiErrorMessage(status, body) {
  const messagesByCode = {
    lockout: ['Изменения заблокированы проверкой очков деревьев.', 'Tree point checks blocked the change.'],
    conflict: ['Данные изменились или ресурс занят. Обновите данные и повторите действие.', 'Data changed or the resource is busy. Refresh and try again.'],
    loot_conflict: ['Настройки лута изменились. Черновики сохранены. Отмените правки лута или обновите страницу.', 'Loot settings changed. Drafts kept. Discard loot edits or reload the page.'],
    range: ['Проверьте допустимые значения.', 'Check the allowed values.'],
    forbidden: ['Нет доступа. Проверьте права и привязку к персонажу.', 'Access denied. Check permissions and character verification.'],
    missing: ['Данные недоступны. Обновите список.', 'Data unavailable. Refresh the list.'],
    unavailable: ['Сервис временно недоступен.', 'The service is temporarily unavailable.'],
    io: ['Не удалось выполнить операцию с файлом.', 'The file operation failed.'],
    invalid_boss: ['Проверьте предмет, веса и режим защиты.', 'Check the item, weights and protection mode.'],
    portal_range: ['Порт должен быть от 1024 до 65535.', 'Port must be between 1024 and 65535.'],
    portal_conflict: ['Гостевому порталу нужен отдельный порт.', 'The guest portal needs a separate port.'],
    stash_target: ['Выберите личный тайник аккаунта и лиги.', 'Choose the personal stash for this account and league.'],
    stash_missing: ['Тайник или база сохранений недоступны.', 'Stash or save database unavailable.'],
    stash_busy: ['Игрок меняет зону или тайник занят. Повторите позже.', 'The player is travelling or the stash is busy. Try again shortly.'],
    stash_confirm: ['Требуется подтверждение операции.', 'Confirm this stash operation.'],
    stash_not_empty: ['Можно удалить только пустую видимую вкладку или пустую папку. Оставьте хотя бы одну вкладку.', 'Only empty visible tabs and empty folders can be removed. Keep at least one tab.'],
    stash_changed: ['Тайник изменился. Обновите список. Откат после перемещения предметов заблокирован.', 'The stash changed. Refresh the list. Undo is blocked after items move.'],
    stash_overflow: ['В частных вкладках Dump не хватает места. Освободите место или добавьте обычную вкладку. Изменений нет.', 'Not enough private Dump space. Free some space or grant a grid tab. No changes were made.'],
    stash_invalid: ['Данные тайника или снимка повреждены. Операция отменена.', 'Invalid stash or snapshot data. Operation cancelled.'],
    stash_item: ['Предмет нельзя безопасно переместить в обычную вкладку. Изменений нет.', 'An item cannot safely move to a grid tab. No changes were made.'],
    stash_no_undo: ['Нет сохранённого шага для отката.', 'No saved step to undo.'],
    stash_size: ['Снимок тайника превышает лимит 32 МБ. Изменений нет.', 'The stash snapshot exceeds 32 MB. No changes were made.'],
    stash_write: ['Не удалось записать тайник или снимок. Операция отменена.', 'Could not write the stash or its snapshot. Operation cancelled.'],
    stash_verify: ['Проверка содержимого не прошла. Изменения отменены.', 'Stash verification failed. Changes were rolled back.'],
    stash_type: ['Выберите допустимый тип вкладки.', 'Choose a valid stash tab type.'],
    stash_count: ['Можно выдать от 1 до 20 вкладок за раз.', 'Grant between 1 and 20 tabs at a time.'],
    stash_color: ['Укажите цвет вкладки в формате #RRGGBB.', 'Use #RRGGBB for the stash tab color.'],
    stash_owner_required: ['Подтвердите владельца в разделе «Тайник и команды» и повторите восстановление.',
      'Verify ownership in Stash and commands, then retry the restore.'],
    console_invalid: ['Введите одну команду.', 'Enter a single command.'],
    console_offline: ['Персонаж вышел из игры. Обновите список.', 'Character offline. Refresh the player list.'],
    console_busy: ['Предыдущая команда ещё выполняется.', 'A previous command is still running.'],
    console_blocked: ['Доступ к этой команде ограничен для выбранного персонажа.', 'This command is restricted for the selected character.'],
    console_unknown: ['Команда не найдена. Проверьте список через /commands.', 'Unknown command. Use /commands to check the list.'],
    console_failed: ['Не удалось выполнить команду. Подробности в журнале сервера.', 'Command failed. Check the server log.']
  };
  if (Object.hasOwn(messagesByCode, body?.code)) return messagesByCode[body.code][lang === 'ru' ? 0 : 1];
  if (body?.code === 'skip_reward_invalid') return (lang === 'ru'
    ? 'Проверьте точный ID, тип и общее количество награды (20 для уников и нестакаемых, до 100 строк).'
    : 'Check the exact ID, type and total amount (20 for uniques or non-stackables, up to 100 rows).') + (body.row ? ' #' + body.row : '');
  if (body?.code === 'invalid_weight') return lang === 'ru' ? 'Неизвестный предмет или недопустимый вес.' : 'Unknown item or invalid weight.';
  if (body?.code === 'unknown_stat' && !body.stat) return lang === 'ru' ? 'Неизвестная характеристика.' : 'Unknown stat.';
  if (body?.code === 'unknown_stat') return (lang === 'ru' ? 'Неизвестная характеристика гема — ' : 'Unknown gem stat — ') + body.stat;
  if (body?.code === 'save_failed') return T().diskSaveError;
  if (body?.code && window.bsItemRules?.error(body.code)) return window.bsItemRules.error(body.code);
  if (body?.code === 'invalid_preset') return T().presetInvalid;
  if (body?.code === 'affliction_range') return lang === 'ru' ? 'Проверьте настройки Affliction.' : 'Check Affliction settings.';
  if (body?.code === 'fast_range') return lang === 'ru' ? 'Множитель опыта от 1 до 100, скорость от 0 до 300%.' : 'XP must be 1–100 and speed 0–300%.';
  if (body?.code === 'pet_rules_invalid') return lang === 'ru'
    ? 'Проверьте задержку подбора и правила для предметов.' : 'Check the pickup delay and per-item rules.';
  if (body?.code && /^(simulation_|invalid_simulation)/.test(body.code)) return lootGenerator.error(body.code) || T().connectionError;
  if (!status) return T().connectionError;
  if (status < 400 && body == null)
    return lang === 'ru' ? 'Некорректный ответ сервера' : 'Invalid server response';
  const messages = lang === 'ru' ? {
    400: 'Некорректный запрос', 401: 'Требуется вход', 403: 'Доступ запрещён',
    404: 'Данные не найдены', 500: 'Внутренняя ошибка сервера'
  } : {
    400: 'Invalid request', 401: 'Sign in required', 403: 'Access denied',
    404: 'Data not found', 500: 'Internal server error'
  };
  const text = typeof body?.error === 'string' ? body.error.trim() : '';
  const translations = {
    'Invalid password': 'Неверный пароль', 'Invalid payload': 'Проверьте данные формы',
    'Invalid JSON payload.': 'Проверьте формат JSON', 'Invalid cosmetics config payload': 'Проверьте параметры косметики',
    'Invalid difficulty section': 'Неизвестный раздел сложности', 'Invalid idol mod id': 'Неизвестное свойство идола',
    'Account and Action are required': 'Выберите аккаунт и действие', 'Account and ChallengeId are required': 'Выберите аккаунт и достижение',
    'Account name is required': 'Выберите аккаунт', 'Account name is required.': 'Выберите аккаунт',
    'Cannot delete preset (not found or built-in)': 'Встроенный или отсутствующий пресет удалить нельзя',
    'Challenge not found': 'Достижение не найдено', 'Character or snapshot not found': 'Персонаж или снимок не найден',
    'Gem not found': 'Гем не найден', 'Invalid gem id': 'Неизвестный гем', 'Invalid item id': 'Неизвестный предмет',
    'Invalid mod id': 'Неизвестный модификатор', 'Invalid unique key': 'Неизвестный уникальный предмет',
    'Unique not found': 'Уникальный предмет не найден', 'Ladder is currently disabled': 'Ладдер отключён',
    'Password must be at least 4 characters': 'Пароль должен содержать не менее четырёх символов',
    'Preset id is required': 'Выберите пресет', 'Preset not found': 'Пресет не найден',
    'Scope and Name are required': 'Выберите раздел и введите имя', 'Snapshot Id is required': 'Выберите снимок',
    'Unknown gamba subtab': 'Неизвестный режим', 'Unknown subtab': 'Неизвестная подвкладка',
    'Invalid simulation request': 'Проверьте настройки симуляции', 'Invalid simulation parameters.': 'Проверьте настройки симуляции',
    'Save database or item catalog is not initialized.': 'База сохранений или каталог ещё недоступны.'
  };
  const detail = lang === 'ru' ? (Object.hasOwn(translations, text) ? translations[text] : '') : /[а-яё]/i.test(text) ? '' : text;
  const label = messages[status] || (lang === 'ru' ? 'Ошибка запроса' : 'Request failed');
  return label + (status >= 400 ? ' (HTTP ' + status + ')' : '') + (detail ? ' — ' + detail : '');
}

let studioSignal = bsView('gems');
// V14 uses a studio-wide revision. Rebase a draft only when the server still
// holds the exact section snapshot the editor loaded. Never replay a POST.
const v14Baselines = new Map();
async function prepareV14Save(url, options) {
  const baseline = v14Baselines.get(url);
  if (!baseline || typeof options.body !== 'string') return options;
  const body = JSON.parse(options.body);
  if (body.version !== baseline.version || !body.config) return options;
  const probe = await apiRequest(url, { cache: 'no-store', silentError: true, sectionProbe: true });
  if (!probe.ok) return options;
  const current = probe.data;
  if (JSON.stringify(current.config) !== baseline.config) return null;
  if (current.ok && current.version !== body.version) {
    return { ...options, body: JSON.stringify({ ...body, version: current.version }) };
  }
  return options;
}

// Button, unsaved bar and mirror all share the same pending operation.
// A late GET from before a save must not replace its confirmed baseline.
const studioSaves = (() => {
  const pending = new Set();
  const versions = new Map();
  const bump = key => {
    const next = (versions.get(key) || 0) + 1;
    versions.set(key, next);
    return next;
  };
  function read(key) {
    if (pending.has(key)) return () => false;
    const token = bump(key);
    return () => token === versions.get(key);
  }
  async function run(key, areaId, operation) {
    if (pending.has(key)) return false;
    const control = $(key), area = $(areaId);
    const disabled = !!control?.disabled, inert = !!area?.inert;
    pending.add(key);
    bump(key);
    try {
      if (control) control.disabled = true;
      const result = operation();
      if (area) area.inert = true;
      return await result;
    } finally {
      pending.delete(key);
      if (control) control.disabled = disabled;
      if (area) area.inert = inert;
    }
  }
  return { run, read, busy: key => pending.has(key) };
})();

function adminCoreRequest(path, options) {
  return apiRequest(path === '/api/core-status/mods' ? '/api/admin/compatibility' : path, options);
}

async function apiRequest(url, options, isCurrent = () => true) {
  // Header, authentication and initial gem data belong to the whole studio.
  const sectionPath = url.split('?')[0];
  const section = /^\/api\/v14\/[a-z0-9_-]+$/.test(sectionPath);
  const sectionSave = section && options?.method === 'POST' && v14Baselines.has(sectionPath);
  const silentError = Boolean(options?.silentError) || sectionSave;
  let fetchOpts = options;
  if (options && Object.hasOwn(options, 'silentError')) {
    const { silentError: _se, sectionProbe: _probe, ...rest } = options;
    fetchOpts = rest;
  }
  const read = (fetchOpts?.method || 'GET').toUpperCase() === 'GET';
  const globalRead = /^\/api\/(?:auth|changes|gems|presets|profiles)(?:[/?]|$)/.test(url);
  const signal = read && !options?.sectionProbe ? fetchOpts?.signal || (!globalRead && studioSignal) : null;
  if (signal) fetchOpts = { ...fetchOpts, signal };
  let response, data;
  try {
    if (sectionSave) {
      fetchOpts = await prepareV14Save(sectionPath, fetchOpts);
      if (!fetchOpts) return { ok: false, status: 409, code: 'conflict', message: apiErrorMessage(409) };
    }
    response = await window.fetch(url, fetchOpts);
    data = await response.json();
  } catch (err) {
    if (err?.name === 'AbortError') return { ok: false };
    // Preserve the HTTP status even when an error page isn't JSON.
    if (response?.ok && err?.name !== 'SyntaxError') response = null;
  }
  if (signal?.aborted || !isCurrent()) return { ok: false };
  const status = response?.status || 0;
  if (response?.ok && data != null && data.ok !== false) {
    if (section && !options?.sectionProbe && data.config && Number.isSafeInteger(data.version)) {
      v14Baselines.set(sectionPath, { version: data.version, config: JSON.stringify(data.config) });
    }
    const isPost = String(fetchOpts?.method || 'GET').toUpperCase() === 'POST';
    const skip = !url || url.startsWith('/api/changes') || url.startsWith('/api/console') || url.startsWith('/api/auth')
      || (url.startsWith('/api/save-states/') && url !== '/api/save-states/config')
      || url.startsWith('/api/loot/analysis/') || url.startsWith('/api/admin/ops/')
      || url.startsWith('/api/filter/') || url.startsWith('/api/builder') || url === '/api/restored/cadiro-fated/preview' || url.startsWith('/api/loot/simulate') || url === '/api/loot/smartid/simulate' || url.startsWith('/api/access/stash/') || url.startsWith('/api/gamba/simulate') || url.startsWith('/api/gem/preview')
      || url.startsWith('/api/trees/format') || (url.startsWith('/api/trees/') && fetchOpts?.signal);
    if (isPost && !skip) scheduleChangesRefresh();
    else if (studioChangesState === null && url === '/api/gems') scheduleChangesRefresh();
    return { ok: true, status, data };
  }
  if (data?.authRequired && typeof updateAuthUI === 'function')
    updateAuthUI({ authorized: false, sessionActive: false, externalLockedNoPassword: status === 403 });
  const message = apiErrorMessage(status, data);
  const lockout = status === 409 && data?.code === 'lockout';
  if (!silentError) {
    if (lockout && globalThis.bsTreePoints) bsTreePoints.showIssues(data.issues);
    else toast(message, 'err');
  }
  return { ok: false, status, message, code: data?.code, line: data?.line,
    ...(lockout ? { issues: data.issues } : {}) };
}

// Invalidate immediately on input, including the debounce interval.
function latestRequest() {
  let version = 0, timer, scheduled;
  function cancel() {
    scheduled?.removeEventListener('abort', cancel);
    clearTimeout(timer);
    version++;
  }
  return {
    cancel,
    schedule(fn, delay) {
      cancel();
      scheduled = studioSignal;
      scheduled.addEventListener('abort', cancel, {once:true});
      timer = setTimeout(() => {
        scheduled.removeEventListener('abort', cancel);
        fn();
      }, delay);
    },
    begin() {
      cancel();
      const token = version;
      return () => token === version;
    }
  };
}

async function postPreset(action, body) {
  const res = await apiRequest('/api/presets/' + action, {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  });
  if (!res.ok) return null;
  if (res.data.ok) return res.data;
  toast(T().presetError);
  return null;
}

let toastTimer;
function toast(msg, tone) {
  if (typeof bsToast === 'function') {
    bsToast(msg, tone);
    return;
  }
  clearTimeout(toastTimer);
  const el = $('toast');
  el.textContent = msg;
  el.classList.add('show');
  toastTimer = setTimeout(() => el.classList.remove('show'), 4000);
}

function updateHeader(gCount, uCount, awkOn) {
  const t = T();
  gemModifiedCount = gCount;
  uniqueModifiedCount = uCount;
  renderHeaderChangeBadge();
  $('hdrAwk').textContent = awkOn ? t.awkOn : t.awkOff;
  $('hdrAwk').className = 'badge ' + (awkOn ? 'ok' : '');
}

function scheduleChangesRefresh() {
  clearTimeout(changesRefreshTimer);
  changesRefreshTimer = setTimeout(() => { refreshStudioChanges(); }, 40);
}

async function refreshStudioChanges() {
  const res = await apiRequest(`/api/changes?lang=${encodeURIComponent(lang)}`, { cache: 'no-store' });
  if (!res.ok) return;
  studioChangesState = res.data;
  renderStudioChangeBadges();
  if (!$('changeNavPopover').classList.contains('hidden')) renderChangeNavigator();
}

function renderHeaderChangeBadge() {
  const t = T();
  const total = studioChangesState ? (studioChangesState.totalCount || 0) : (gemModifiedCount + uniqueModifiedCount);
  const btn = $('hdrModified');
  btn.textContent = t.modCount(total);
  btn.classList.toggle('has-changes', total > 0);
}

function getSavedLeaguesParamCount() {
  const grp = studioChangesState?.groups?.find(g => g.tab === 'leagues');
  if (!grp || !Array.isArray(grp.items)) return Number(studioChangesState?.tabCounts?.leagues || 0);
  return grp.items.filter(it => it.targetKey !== 'Enabled' && it.targetKey !== 'ApplyToNonAtlasMaps').length;
}

function isParagonChangeItem(item) {
  return !!item && item.tab === 'campaign' && (
    item.subtab === 'paragon' || /paragon|парагон/i.test(`${item.title || ''} ${item.entity || ''}`)
  );
}

// Keep original item keys for editor focus and icons, regroup only the navigation.
function changeGroupsByPage() {
  const groups = new Map();
  for (const { items } of studioChangesState?.groups || []) {
    for (const item of items || []) {
      const sheet = BS14.byId(item.targetKey) || BS14.get(item.tab, item.subtab);
      const path = isParagonChangeItem(item) ? 'idols/paragon' : (sheet ? sheet.tab + '/' + sheet.key : item.tab);
      const key = studioRoutes.page(path);
      if (!groups.has(key)) groups.set(key, []);
      groups.get(key).push({ ...item, branch: studioRoutes.branch(path) });
    }
  }
  return groups;
}

function renderStudioChangeBadges() {
  renderHeaderChangeBadge();
  const groups = changeGroupsByPage();
  const totals = {};
  const countsByDomain = { ...studioChangesState?.tabCounts };
  if (groups.size) {
    for (const [page, items] of groups) totals[page] = items.length;
    for (const key of ['gems', 'uniques', 'trees']) {
      countsByDomain[key] = (groups.get('balance') || []).filter(it => it.branch === key).length;
    }
  } else {
    for (const [key, count] of Object.entries(countsByDomain)) {
      const page = studioRoutes.page(key);
      totals[page] = (totals[page] || 0) + Number(count);
    }
  }
  document.querySelectorAll('#studioHeader .tab, #pageBalance .view-switch:first-child button').forEach(btn => {
    const tab = btn.dataset.tab;
    const cnt = tab === 'leagues'
      ? ((typeof leaguesLoaded !== 'undefined' && leaguesLoaded && typeof countLeaguesDraftChanges === 'function')
          ? countLeaguesDraftChanges()
          : getSavedLeaguesParamCount())
      : Number((tab ? totals[tab] : countsByDomain[btn.dataset.route]) || 0);
    let badge = btn.querySelector('.tab-mod-badge');
    if (cnt > 0) {
      if (!badge) {
        badge = document.createElement('span');
        badge.className = 'tab-mod-badge';
        badge.setAttribute('aria-hidden', 'true');
        btn.appendChild(badge);
      }
      badge.textContent = String(cnt);
    } else if (badge) {
      badge.remove();
    }
    btn.classList.toggle('tab-has-changes', cnt > 0);
    btn.setAttribute('aria-label', btn.textContent.trim() + (btn.classList.contains('has-draft') ? ' · ' + btn.title : ''));
  });
}

const NAV_SVG_NS = 'http://www.w3.org/2000/svg';
const NAV_ITEM_ART = {
  balance: 'balance',
  combat: 'combat',
  difficulty: 'difficulty',
  loot: 'loot',
  crafting: 'crafting',
  economy: 'economy',
  leagues: 'leagues',
  content: 'content',
  campaign: 'campaign',
  cosmetics: 'cosmetics',
  players: 'players',
  server: 'server',
  'balance:gems': 'gems',
  'balance:uniques': 'uniques',
  'balance:trees': 'trees',
  'econ:gamba/recipes': 'recipes',
  'econ:gamba/flows': 'flows',
  'econ:gamba/trade': 'trade',
  'econ:gamba/rates': 'rates',
};
const NAV_SVG_SHAPES = {
  // Balance L2 subtabs
  'balance:gems': [['polygon', { points: '6 4 18 4 21 9 12 20 3 9' }], ['path', { d: 'M3 9h18M9 4l3 16 3-16' }]],
  'balance:uniques': [['path', { d: 'M12 3l6 4.5v5c0 4.5-2.6 7.5-6 8.5-3.4-1-6-4-6-8.5v-5z' }], ['path', { d: 'M9.5 11.5l2.5 2.5 3-3.5' }]],
  'balance:trees': [['circle', { cx: '12', cy: '5', r: '2.5' }], ['circle', { cx: '6', cy: '17', r: '2.5' }], ['circle', { cx: '18', cy: '17', r: '2.5' }], ['path', { d: 'M12 7.5V12M12 12L7.5 15M12 12l4.5 3' }]],
};

function createNavSvgElement(iconKey, size = 14) {
  const shapes = NAV_SVG_SHAPES[iconKey];
  if (!shapes || typeof document === 'undefined') return null;
  const svg = document.createElementNS
    ? document.createElementNS(NAV_SVG_NS, 'svg')
    : document.createElement('svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('width', String(size));
  svg.setAttribute('height', String(size));
  svg.setAttribute('fill', 'none');
  svg.setAttribute('stroke', 'currentColor');
  svg.setAttribute('stroke-width', '1.8');
  svg.setAttribute('stroke-linecap', 'round');
  svg.setAttribute('stroke-linejoin', 'round');
  svg.setAttribute('aria-hidden', 'true');
  for (const [tag, attrs] of shapes) {
    const el = document.createElementNS
      ? document.createElementNS(NAV_SVG_NS, tag)
      : document.createElement(tag);
    for (const [k, v] of Object.entries(attrs)) el.setAttribute(k, v);
    svg.appendChild(el);
  }
  return svg;
}

function resolveNavIconSpec(btn) {
  if (!btn) return null;
  if (btn.classList?.contains('tab') && btn.dataset?.tab && NAV_ITEM_ART[btn.dataset.tab]) {
    return { key: btn.dataset.tab, cls: 'tab-ico', lblCls: 'tab-label', size: 20 };
  }
  const route = btn.dataset?.route;
  if (route && btn.parentElement?.dataset?.level === '2' && (NAV_ITEM_ART['balance:' + route] || NAV_SVG_SHAPES['balance:' + route])) {
    return { key: 'balance:' + route, cls: 'tab-ico', lblCls: 'tab-label', size: 18 };
  }
  if (route && NAV_ITEM_ART['econ:' + route]) {
    return { key: 'econ:' + route, cls: 'gamba-sub-ico', lblCls: 'gamba-sub-lbl', size: 20 };
  }
  return null;
}

function setTabButtonText(btn, text) {
  const iconSpec = resolveNavIconSpec(btn);
  const lblCls = iconSpec ? iconSpec.lblCls : 'tab-label';
  let lbl = btn.querySelector('.' + lblCls);
  let ico = iconSpec ? btn.querySelector('.' + iconSpec.cls) : null;
  if (!lbl || (iconSpec && !ico)) {
    const badge = btn.querySelector('.tab-mod-badge');
    if (!lbl) {
      lbl = document.createElement('span');
      lbl.className = lblCls;
    }
    const nodes = [];
    if (iconSpec) {
      if (!ico) {
        const art = NAV_ITEM_ART[iconSpec.key];
        if (art) {
          ico = window.bsSprites.image('', { nav: art, kind: 'item', size: iconSpec.size });
        } else {
          ico = document.createElement('span');
          const svg = createNavSvgElement(iconSpec.key, iconSpec.size);
          if (svg) ico.appendChild(svg);
        }
        ico.className = iconSpec.cls;
        ico.setAttribute('aria-hidden', 'true');
      }
      nodes.push(ico);
    }
    nodes.push(lbl);
    if (badge) nodes.push(badge);
    btn.replaceChildren(...nodes);
  }
  lbl.textContent = text;
}

const CHG_KNOWN_ART = [
  [/mirror of kalandra|зеркал[оа]\s+каландр/i, 'Art/2DItems/Currency/CurrencyDuplicate', 'currency'],
  [/mirror shard|осколок\s+зеркал/i, 'Art/2DItems/Currency/MirrorShard', 'currency'],
  [/divine orb|божественн[аяой]+\s+сфер/i, 'Art/2DItems/Currency/CurrencyModValues', 'currency'],
  [/exalted orb|сфер[аы]\s+возвышен/i, 'Art/2DItems/Currency/CurrencyAddModToRare', 'currency'],
  [/chaos orb|сфер[аы]\s+хаос/i, 'Art/2DItems/Currency/CurrencyRerollRare', 'currency'],
  [/orb of chance|сфер[аы]\s+удач/i, 'Art/2DItems/Currency/CurrencyUpgradeRandomly', 'currency'],
  [/ancient orb|древн[яей]+\s+сфер/i, 'Art/2DItems/Currency/AncientOrb', 'currency'],
  [/stacked deck|колод[аы]\s+карт/i, 'Art/2DItems/Divination/Deck', 'cards'],
  [/voidborn|реликвар/i, 'Art/2DItems/Maps/CosmicCoreSupporterVaultKey', 'key'],
  [/vaal orb|сфер[аы]\s+ваал/i, 'Art/2DItems/Currency/CurrencyVaal', 'currency'],
  [/sacred orb|священн[аяой]+\s+сфер/i, 'Art/2DItems/Currency/SacredOrb', 'currency'],
  [/fracturing orb|сфер[аы]\s+раскол/i, 'Art/2DItems/Currency/FracturingOrbCombined', 'currency'],
  [/orb of annulment|сфер[аы]\s+отмен/i, 'Art/2DItems/Currency/AnnullOrb', 'currency'],
  [/regal orb|сфер[аы]\s+цар/i, 'Art/2DItems/Currency/CurrencyUpgradeMagicToRare', 'currency'],
  [/orb of alchemy|сфер[аы]\s+алхими/i, 'Art/2DItems/Currency/CurrencyUpgradeToRare', 'currency'],
  [/chromatic orb|цветн[аяой]+\s+сфер/i, 'Art/2DItems/Currency/CurrencyRerollSocketColours', 'currency'],
  [/orb of alteration|сфер[аы]\s+перемен/i, 'Art/2DItems/Currency/CurrencyRerollMagic', 'currency'],
  [/orb of fusing|сфер[аы]\s+соединен/i, 'Art/2DItems/Currency/CurrencyRerollSocketLinks', 'currency'],
  [/jeweller'?s orb|сфер[аы]\s+златокузнец/i, 'Art/2DItems/Currency/CurrencyRerollSocketNumbers', 'currency'],
  [/gemcutter'?s prism|призм[аы]\s+камнерез/i, 'Art/2DItems/Currency/CurrencyGemQuality', 'currency'],
  [/harbinger'?s orb|сфер[аы]\s+предвестник/i, 'Art/2DItems/Currency/HarbingerOrb', 'currency'],
  [/awakener'?s orb|сфер[аы]\s+пробудител/i, 'Art/2DItems/Currency/TransferOrb', 'currency'],
  [/orb of dominance|сфер[аы]\s+господств/i, 'Art/2DItems/Currency/MavenOrb', 'currency'],
  [/\bgold\b|золот[оа]/i, 'Art/2DItems/Currency/Ruthless/CoinPileTier2', 'currency']
];

function buildChangeGemLookup() {
  const byId = new Map();
  const byName = new Map();
  if (typeof allGems !== 'undefined' && Array.isArray(allGems)) {
    for (const g of allGems) {
      if (g?.effectId) byId.set(g.effectId, g);
      if (g?.name) byName.set(String(g.name).toLowerCase(), g);
    }
  }
  return { byId, byName };
}

function resolveChangeItemIcon(tab, it, gemLookup = null) {
  let art = it.art || it.iconArt || '';
  let kind = 'item';
  const titleLow = String(it.title || '').toLowerCase();
  if (tab === 'gems') {
    kind = 'gem';
    if (!art && gemLookup) {
      const g = gemLookup.byId.get(it.targetKey) || gemLookup.byName.get(titleLow);
      if (g?.iconArt) art = g.iconArt;
    } else if (!art && typeof allGems !== 'undefined' && Array.isArray(allGems)) {
      const g = allGems.find(x => x.effectId === it.targetKey || String(x.name || '').toLowerCase() === titleLow);
      if (g?.iconArt) art = g.iconArt;
    }
    if (!art && typeof awkData !== 'undefined' && Array.isArray(awkData?.gems)) {
      const g = awkData.gems.find(x => String(x.name || '').toLowerCase() === titleLow);
      if (g?.iconArt) art = g.iconArt;
    }
  } else if (tab === 'uniques') {
    kind = 'unique';
    if (!art && typeof allUniques !== 'undefined' && Array.isArray(allUniques)) {
      const u = allUniques.find(x => x.key === it.targetKey || String(x.name || '').toLowerCase() === titleLow);
      if (u?.iconArt) art = u.iconArt;
    }
    if (!art && typeof gambaUniqueArtMap !== 'undefined' && gambaUniqueArtMap instanceof Map) {
      art = gambaUniqueArtMap.get(titleLow) || '';
    }
  } else {
    const hay = `${it.title || ''} ${it.detail || ''}`;
    for (const [re, path, k] of CHG_KNOWN_ART) {
      if (re.test(hay)) { art = path; kind = k; break; }
    }
    if (!art && (tab === 'loot' || tab === 'gamba') && typeof allUniques !== 'undefined' && Array.isArray(allUniques)) {
      const u = allUniques.find(x => x.key === it.targetKey || String(x.name || '').toLowerCase() === titleLow);
      if (u?.iconArt) { art = u.iconArt; kind = 'unique'; }
    }
    if (!art) {
      if (tab === 'gamba') kind = /card|карт|колод|deck/i.test(hay) ? 'cards' : 'currency';
      else if (tab === 'loot' || tab === 'crafting') kind = 'currency';
      else if (tab === 'idols') kind = 'unique';
    }
  }
  const toneCls = `is-${it.kind || 'neutral'}`;
  const rarCls = kind === 'gem' ? 'bs-ico-gem' : kind === 'unique' ? 'bs-ico-unique' : kind === 'currency' || kind === 'cards' ? 'bs-ico-currency' : '';
  if (art) {
    return `<span class="bs-chg-ico ${toneCls} ${rarCls}" aria-hidden="true"><img width="20" height="20" data-kind="${kind}" loading="lazy" decoding="async" alt="" src="${window.bsSprites.url(art)}" onerror="bsIconFail(this)"></span>`;
  }
  return `<span class="bs-chg-ico ${toneCls} ${rarCls}" aria-hidden="true"><span class="bs-ico-fallback">${BS_ICO_SVG[kind] || BS_ICO_SVG.item}</span></span>`;
}

function renderChangeNavigator() {
  const pop = $('changeNavPopover');
  const t = T();
  const byPage = changeGroupsByPage();
  const groups = Object.entries(studioRoutes.titles).map(([tab, titles]) => ({
    tab, tabLabel: titles[lang === 'en' ? 1 : 0], items: byPage.get(tab) || [],
  }));
  const total = studioChangesState?.totalCount || 0;
  const q = changesNavQuery.trim().toLowerCase();
  const filteredGroups = groups.map(g => ({
    ...g,
    items: (g.items || []).filter(it => !q || `${g.tabLabel} ${it.title} ${it.detail} ${it.targetKey}`.toLowerCase().includes(q)),
  })).filter(g => g.items.length > 0);

  const gemLookup = buildChangeGemLookup();
  const searchHtml = total > 5
    ? `<input type="search" class="bs-chg-search" data-chg-search placeholder="${esc(t.chgNavFilterPh)}" value="${esc(changesNavQuery)}">`
    : '';
  const bodyHtml = total === 0
    ? `<div class="bs-chg-empty">${esc(t.chgNavEmpty)}</div>`
    : filteredGroups.length === 0
      ? `<div class="bs-chg-empty">${esc(t.gemListEmpty)}</div>`
      : filteredGroups.map(g => `
        <div class="bs-chg-group">
          <div class="bs-chg-group-hdr"><span>${esc(g.tabLabel)}</span><span class="badge">${g.items.length}</span></div>
          ${g.items.map((it, idx) => `
            <button type="button" class="bs-chg-item" data-chg-tab="${esc(g.tab)}" data-chg-idx="${idx}">
              ${resolveChangeItemIcon(it.tab, it, gemLookup)}
              <span class="bs-chg-text">
                <strong>${esc(it.title)}</strong>
                ${it.detail ? `<small>${esc(it.detail)}</small>` : ''}
              </span>
            </button>`).join('')}
        </div>`).join('');

  pop.innerHTML = `
    <div class="bs-chg-hdr">
      <strong>${esc(t.chgNavTitle)} <span class="badge">${total}</span></strong>
      <button type="button" class="btn-sm" data-chg-close aria-label="${esc(t.chgNavClose)}">✕</button>
    </div>
    ${searchHtml}
    <div class="bs-chg-body">${bodyHtml}</div>`;

  const inp = pop.querySelector('[data-chg-search]');
  if (inp) {
    inp.oninput = () => {
      const selStart = inp.selectionStart;
      const selEnd = inp.selectionEnd;
      changesNavQuery = inp.value;
      renderChangeNavigator();
      const nextInp = pop.querySelector('[data-chg-search]');
      if (nextInp) {
        nextInp.focus();
        if (selStart != null && selEnd != null) {
          try { nextInp.setSelectionRange(selStart, selEnd); } catch {}
        }
      }
    };
  }
  const closeBtn = pop.querySelector('[data-chg-close]');
  if (closeBtn) closeBtn.onclick = () => closeChangeNavigator();
  pop.querySelectorAll('.bs-chg-item').forEach(btn => {
    btn.onclick = () => {
      const grp = filteredGroups.find(x => x.tab === btn.dataset.chgTab);
      const item = grp?.items[Number(btn.dataset.chgIdx)];
      if (item) navigateToChange(item);
    };
  });
}

function closeChangeNavigator() {
  $('changeNavPopover').classList.add('hidden');
  $('hdrModified').setAttribute('aria-expanded', 'false');
}

function toggleChangeNavigator() {
  const pop = $('changeNavPopover');
  const opening = pop.classList.contains('hidden');
  pop.classList.toggle('hidden', !opening);
  $('hdrModified').setAttribute('aria-expanded', opening ? 'true' : 'false');
  if (opening) {
    renderChangeNavigator();
    refreshStudioChanges();
  }
}

function highlightTargetElement(el) {
  if (!el) return;
  const det = el.closest('details');
  if (det) det.open = true;
  el.scrollIntoView({ behavior: 'smooth', block: 'center' });
  el.classList.remove('bs-nav-highlight');
  void el.offsetWidth;
  el.classList.add('bs-nav-highlight');
  setTimeout(() => el.classList.remove('bs-nav-highlight'), 2100);
}

async function navigateToChange(item) {
  closeChangeNavigator();
  const sandboxRoute = item.targetKey === 'bsSandboxRoster' ? 'qol/skip'
    : item.targetKey === 'bsCharacterTools' ? 'server/tools'
    : item.targetKey === 'v1436' ? 'server/stash' : '';
  if (sandboxRoute) {
    openAdminRoute(sandboxRoute);
    const generation = adminRouteGeneration;
    await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
    if (generation === adminRouteGeneration) highlightTargetElement($(item.targetKey));
    return;
  }
  if (isParagonChangeItem(item)) {
    switchTab('idols', 'paragon', { force: true });
    await Promise.all([loadingViews.get('difficulty')].filter(Boolean));
    await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
    highlightTargetElement($('dcPaneParagon')?.querySelector('.card') || $('panelParagon'));
    return;
  }
  if (item.tab === 'campaign' && (item.targetKey === 'v1404' || item.subtab === 'progression')) {
    switchTab('campaign', 'campaign', { campaignSub: 'campaign', legacyFocus: '#v1404Title', progressionRoute: true, force: true });
    await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
    highlightTargetElement($('v1404Title') || $('v1404Card'));
    return;
  }
  if (item.tab === 'campaign' && (item.targetKey === 'v1421' || item.subtab === 'limits')) {
    switchTab('campaign', 'qol', { legacyFocus: '#v1421Title', limitsRoute: true, force: true });
    await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
    highlightTargetElement($('v1421Title') || $('v1421Card'));
    return;
  }
  if (typeof BS14 !== 'undefined') {
    const v14Entry = (item.targetKey && /^v14\d{2}$/.test(item.targetKey) && typeof BS14.byId === 'function' ? BS14.byId(item.targetKey) : null)
      || (item.tab && item.subtab && typeof BS14.get === 'function' ? BS14.get(item.tab, item.subtab) : null);
    if (v14Entry) {
      switchTab(v14Entry.tab, v14Entry.view || undefined, { v14: v14Entry.key, focusV14: true, force: true });
      await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      if (v14Entry.id === 'v1444' && item.targetKey === 'PriceByCharacterLevel') {
        highlightTargetElement($('v1444Vendor'));
        return;
      }
      if (v14Entry.id === 'v1411' && window.bsPolish?.focus(item.targetKey)) return;
      highlightTargetElement($(v14Entry.id + 'Title') || $(v14Entry.id));
      return;
    }
  }
  if (item.tab === 'trees') {
    switchTab('trees', undefined, { tree: ['atlas', 'breach'].includes(item.view) ? item.view : 'character', target: item.targetKey ? item : undefined });
    return;
  }
  const targetView = item.view || item.tab;
  const switchOpts = item.tab === 'campaign' && targetView === 'campaign'
    ? { campaignSub: item.subtab || 'campaign' }
    : {};
  if (item.tab === 'access') {
    openAdminRoute(item.subtab && item.subtab !== 'firewall' ? 'access/' + item.subtab : 'access');
  } else {
    switchTab(item.tab, item.view || undefined, switchOpts);
  }
  const activeRoute = adminRouteGeneration;
  const signal = studioSignal;
  const waits = [loadingViews.get(targetView), loadingViews.get(item.tab)];
  if (targetView === 'qol') waits.push(loadingViews.get('loot'));
  if (targetView === 'campaign') waits.push(loadingViews.get('difficulty'), loadingViews.get('fastcampaign'), loadingViews.get('skipcampaign'));
  await Promise.all(waits.filter(Boolean));
  await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));

  if (signal.aborted || activeRoute !== adminRouteGeneration) return;
  if (item.tab === 'gems' && targetView === 'gems' && item.targetKey) {
    if (typeof selectGem === 'function') await selectGem(item.targetKey);
    highlightTargetElement($('gemEditorCard'));
    return;
  }
  if (item.tab === 'gems' && targetView === 'awakened') {
    const row = document.querySelector(`#panelAwakened tr[data-awk-name="${CSS.escape(item.targetKey)}"]`)
      || document.getElementById('fld_' + item.targetKey)
      || $('panelAwakened').querySelector('.card');
    highlightTargetElement(row || $('panelAwakened'));
    return;
  }
  if (item.tab === 'uniques' && item.targetKey) {
    if (window.bsPolish?.focus(item.targetKey)) return;
    if (typeof selectUnique === 'function') await selectUnique(item.targetKey);
    highlightTargetElement($('uniqueEditorCard'));
    return;
  }
  if (item.tab === 'idols') {
    if (targetView === 'idols' && item.subtab && typeof switchIdolSub === 'function') switchIdolSub(item.subtab);
    await new Promise(r => requestAnimationFrame(r));
    let el = null;
    if (targetView === 'affliction') {
      el = $('panelAffliction')?.querySelector('.field.is-modified, .card.is-modified, .card');
    } else if (targetView === 'cadiro') {
      el = (item.targetKey && document.getElementById(item.targetKey)?.closest('.field, .card'))
        || $('panelCadiro')?.querySelector('.field.is-modified, .card.is-modified, .card');
    } else if (targetView === 'mirage') {
      el = (item.targetKey && document.getElementById(item.targetKey)?.closest('.field, .card'))
        || $('panelMirage')?.querySelector('.field.is-modified, .card.is-modified, .card');
    } else if (targetView === 'laborb') {
      el = (item.targetKey && document.getElementById(item.targetKey)?.closest('.field, .card'))
        || $('craftSubLabOrb')?.querySelector('.field.is-modified, .card.is-modified, .card');
    } else {
      el = document.querySelector(`[data-im-row="${CSS.escape(item.targetKey)}"]`)
        || document.querySelector(`#panelIdols input[id*="${CSS.escape(item.targetKey)}"]`)?.closest('.field, .card')
        || $('panelIdols')?.querySelector('.card');
    }
    highlightTargetElement(el);
    return;
  }
  if (item.tab === 'loot' && targetView === 'loot') {
    if (item.targetKey === 'bsDropBosses' || item.targetKey === 'bsDropBlight') {
      switchLootSub(item.subtab);
      window.bsTargeted.focus(item.targetKey);
      return;
    }
    if (item.subtab === 'bosses') {
      switchLootSub('bosses', true, { skipLoad: true });
      await bossEditor.focus(item.targetKey);
      highlightTargetElement($('bossEditor'));
      return;
    }
    if (item.subtab && typeof switchLootSub === 'function') switchLootSub(item.subtab);
    await new Promise(r => requestAnimationFrame(r));
    if (window.bsPolish?.focus(item.targetKey)) return;
    let el = document.querySelector(`[data-li-id="${CSS.escape(item.targetKey)}"]`)
      || document.querySelector(`[data-lu-key="${CSS.escape(item.targetKey)}"]`)
      || document.getElementById('fld_' + item.targetKey)
      || document.querySelector(`[data-lp-row="${CSS.escape(item.targetKey)}"]`);
    if (!el && item.subtab === 'items' && $('lootItemSearch')) {
      $('lootItemSearch').value = item.title.split('·')[0].trim();
      if (typeof fetchLootCatalog === 'function') await fetchLootCatalog();
      await new Promise(r => requestAnimationFrame(r));
      el = document.querySelector(`[data-li-id="${CSS.escape(item.targetKey)}"]`)
        || document.querySelector(`[data-lu-key="${CSS.escape(item.targetKey)}"]`);
    }
    highlightTargetElement(el || $('panelLoot').querySelector('.is-modified, .modified-row, .card'));
    return;
  }
  if (item.tab === 'loot' && targetView === 'exciting') {
    if (item.subtab && typeof switchExcSub === 'function') switchExcSub(item.subtab);
    await new Promise(r => requestAnimationFrame(r));
    if (window.bsPolish?.focus(item.targetKey)) return;
    if (!signal.aborted) focusExcitingChange(item.targetKey);
    return;
  }
  if (item.tab === 'gamba') {
    if (item.subtab && typeof switchGambaSubTab === 'function') switchGambaSubTab(item.subtab);
    await new Promise(r => requestAnimationFrame(r));
    const el = document.querySelector(`[data-gkey="${CSS.escape(item.targetKey)}"]`)
      || document.querySelector(`#panelGamba .gamba-row.modified, #panelGamba .loot-item-row.modified, #panelGamba .is-modified, #panelGamba .card`);
    highlightTargetElement(el);
    return;
  }
  if (item.tab === 'cosmetics') {
    if (item.subtab && typeof switchCosmSubtab === 'function') switchCosmSubtab(item.subtab);
    await new Promise(r => requestAnimationFrame(r));
    if (window.bsPolish?.focus(item.targetKey)) return;
    if (!signal.aborted) focusCosmeticChange(item.subtab, item.targetKey);
    return;
  }
  if (item.tab === 'crafting') {
    const btn = document.querySelector(`#pageCrafting [data-csub="${CSS.escape(item.subtab || 'synth')}"]`);
    if (btn) btn.click();
    await new Promise(r => requestAnimationFrame(r));
    highlightTargetElement($('panelCrafting').querySelector('.is-modified, .card'));
    return;
  }
  if (item.tab === 'leagues') {
    if (item.subtab === 'custom') {
      if (typeof switchLeaguesSub === 'function') switchLeaguesSub('custom');
      await new Promise(r => requestAnimationFrame(r));
      highlightTargetElement($('lgSubCustom')?.querySelector('tr, .card') || $('panelLeagues'));
      return;
    }
    const key = item.targetKey || '';
    let cardId = null;
    let innerTab = '';
    let focusSel = '';
    if (item.targetKey === 'v1412' || item.subtab === 'global_maps/modules') {
      cardId = 'global_maps';
      innerTab = 'modules';
      focusSel = '#v1412Title';
    } else if (item.targetKey === 'v1413' || item.subtab === 'settlers/native') {
      cardId = 'settlers';
      innerTab = 'native';
      focusSel = '#v1413Title';
    } else if (item.subtab === 'wildwood/native') {
      cardId = 'wildwood';
      innerTab = 'native';
      focusSel = '#v1413Second';
    } else if (item.subtab === 'shrine/evolution') {
      cardId = 'shrine';
      innerTab = 'evolution';
      focusSel = '#v1413Third';
    } else if (item.targetKey === 'v1415' || item.subtab === 'waves' || item.subtab === 'delirium/simulacrum') {
      cardId = 'delirium';
      innerTab = 'simulacrum';
      focusSel = '#v1415Title';
    } else if (item.targetKey === 'v1417' || item.subtab === 'sanctum' || item.subtab === 'sanctum/formulas') {
      cardId = 'sanctum';
      innerTab = 'formulas';
      focusSel = '#v1417Title';
    } else if (item.targetKey === 'v1418' || item.subtab === 'encounters') {
      cardId = 'heist';
      innerTab = 'calculations';
      focusSel = '#v1418Title';
    } else if (item.targetKey === 'v1419' || item.subtab === 'tempest') {
      cardId = 'tempest';
      innerTab = 'tempest';
      focusSel = '#v1419Title';
    } else if (item.targetKey === 'bsSentinel') {
      switchLeaguesSub('all');
      window.bsFeatures.focus($('bsSentinel'));
      return;
    } else if (item.subtab && item.subtab.includes('/')) {
      const [cId, iTab] = item.subtab.split('/');
      if (cId) {
        cardId = cId;
        innerTab = iTab || '';
      }
    } else if (/^wombgift/i.test(key)) {
      cardId = 'breach';
      innerTab = 'wombgifts';
      focusSel = '#lgWombBox';
    } else if (typeof leaguesData !== 'undefined' && leaguesData?.params) {
      const param = leaguesData.params.find(p => p.key === key);
      if (param) {
        cardId = param.groupId;
        innerTab = typeof getLeagueParamInnerTab === 'function' ? getLeagueParamInnerTab(param) : 'map';
        focusSel = `[data-lgkey="${CSS.escape(param.key)}"]`;
      } else if (leaguesData.groups?.some(g => g.id === key)) {
        cardId = key;
      }
    }
    if (cardId && typeof openLeagueCard === 'function') {
      openLeagueCard(cardId, innerTab, focusSel);
      await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      if (!signal.aborted && window.bsPolish?.focus(item.targetKey)) return;
      if (item.targetKey === 'bsDropShipping') {
        if (!signal.aborted) window.bsTargeted.focus(item.targetKey);
        return;
      }
    } else if (item.subtab && typeof switchLeaguesSub === 'function') {
      switchLeaguesSub(item.subtab);
      await new Promise(r => requestAnimationFrame(r));
    }
    const el = (focusSel && document.querySelector(focusSel)?.closest('.lg-param, .lg-womb-box, .lg-dw-section-box, .lg-card'))
      || $('panelLeagues').querySelector('.lg-param.is-changed, .lg-tile.is-changed, .lg-card, .card');
    highlightTargetElement(el);
    return;
  }
  if (item.tab === 'difficulty' || item.tab === 'campaign') {
    if (item.tab === 'campaign' && targetView === 'qol') {
      const k = item.targetKey || '';
      if (k === 'bsNamesmith') { window.bsFeatures.focus($('bsNamesmith')); return; }
      const option = {
        HeadhunterFilter: 'qolSuppressShroudWalker', CharacterSize: 'qolCharacterSizeEnabled',
        MapRadar: 'qolFullMapReveal', AutoOpen: 'qolAutoOpenDoors', GoldPickupMultiplier: 'qolGoldPickupMultiplier'
      }[k];
      if (option && $(option)) { highlightTargetElement($(option).closest('fieldset')); return; }
      const qolCard = k === 'FullStackDrops' ? $('lootFullStackCard')
        : k === 'AntiClutter' ? $('lootAntiClutterCard')
        : k === 'SmartIdentify' ? $('lootSmartIdCard')
        : (k === 'v1421' || k === 'limits') ? $('v1421Card')
        : $('qolConvenienceCard');
      highlightTargetElement(qolCard || $('panelQol')?.querySelector('.is-modified, .card'));
      return;
    }
    const resolvedSub = item.subtab || (item.tab === 'campaign' ? 'campaign' : 'base');
    if (typeof switchDifficultySubtab === 'function') {
      switchDifficultySubtab(resolvedSub);
      await new Promise(r => requestAnimationFrame(r));
    }
    if (item.tab === 'campaign' && item.targetKey === 'FastCampaign') {
      if (typeof switchDifficultySubtab === 'function') switchDifficultySubtab('fast');
      highlightTargetElement($('panelFastCampaign'));
      return;
    }
    const subPaneMap = {
      base: 'dcPaneBase',
      levels: 'dcPaneLevels',
      bosses: 'dcPaneBosses',
      leagues: 'dcPaneLeagues',
      campaign: 'dcPaneCampaignWrap',
      fast: 'panelFastCampaign',
      skip: 'panelSkipCampaign',
    };
    const host = $(subPaneMap[resolvedSub]) || document.querySelector('main > section:not(.hidden)');
    const el = host?.querySelector('.field.is-modified, .modified-row, .dc-boss-card, .dc-lvl-row.is-modified, .dc-lg-card.is-modified, .is-modified, .card');
    highlightTargetElement(el || host);
    return;
  }
  if (item.tab === 'challenges') {
    const sub = item.subtab || 'ladder';
    const subBtn = document.querySelector(`#panelChallenges [data-sub="${CSS.escape(sub)}"]`);
    if (subBtn) subBtn.click();
    await new Promise(r => requestAnimationFrame(r));
    highlightTargetElement(document.getElementById(item.targetKey)?.closest('.field, .v14-card, .card') || $('chContent').querySelector('.card'));
    return;
  }
  if (item.tab === 'access') {
    const shown = $('panelAccess').querySelector('.bs-page[id^="aSub"]:not(.hidden)');
    highlightTargetElement(shown?.querySelector('.is-modified, .card') || shown);
  }
}

async function copyPatchNotes() {
  const res = await apiRequest(`/api/patchnotes?lang=${lang}`);
  if (res.ok) {
    const data = res.data;
    await patchNotes.copy(data.markdown || data.text, patchI18N[lang], toast);
  }
}

// ===== UNIVERSAL PRESETS BAR =====
function presetDisplayName(p) {
  return (lang === 'en' && p.nameEn) ? p.nameEn : p.name;
}
function presetDisplayDesc(p) {
  return (lang === 'en' && p.descriptionEn) ? p.descriptionEn : (p.description || '');
}

async function loadPresetsForScope(scope) {
  const res = await apiRequest(`/api/presets?scope=${encodeURIComponent(scope)}`);
  if (!res.ok) return false;
  const data = res.data;
  presetsByScope[scope] = data.presets || [];
  renderPresetBarForScope(scope);
  return true;
}

function renderPresetBarForScope(scope) {
  const map = {
    gems: ['presetBarGems', 'presetBarAwakened'],
    uniques: ['presetBarUniques'],
    idols: ['presetBarIdols'],
    affliction: ['presetBarAffliction'],
    cadiro: ['presetBarCadiro'],
    mirage: ['presetBarMirage'],
    loot: ['presetBarLoot'],
    exciting: ['presetBarExciting'],
    gamba: ['presetBarGamba'],
    cosmetics: ['presetBarCosmetics'],
    crafting: ['presetBarCrafting'],
    leagues: ['presetBarLeagues'],
    difficulty: ['presetBarDifficulty'],
    campaign: ['presetBarCampaign', 'presetBarParagon'],
    skipcampaign: ['presetBarSkipCampaign'],
    fastcampaign: ['presetBarFastCampaign'],
    challenges: ['presetBarChallenges'],
    ladder: ['presetBarLadder']
  };
  const ids = map[scope] || [];
  ids.forEach(cid => { if ($(cid)) renderPresetBar(scope, cid, false); });
}

function closeAllPresetPopovers(exceptEl = null) {
  document.querySelectorAll('.preset-bar.preset-pop-wrap.is-open').forEach(wrap => {
    if (exceptEl && wrap === exceptEl) return;
    wrap.classList.remove('is-open');
    wrap.querySelector('.preset-popover')?.classList.add('hidden');
    wrap.querySelector('[data-preset-toggle]')?.setAttribute('aria-expanded', 'false');
  });
}

function fitPresetPopover(wrap) {
  const pop = wrap?.querySelector('[data-preset-menu]');
  if (!pop || pop.classList.contains('hidden') || !pop.getBoundingClientRect) return;
  const trigger = wrap.getBoundingClientRect();
  const edge = 10;
  const width = document.documentElement.clientWidth;
  const height = document.documentElement.clientHeight;
  const view = window.bsViewport?.getBoundingClientRect?.();
  const bounds = view?.width && view.height ? view : { left: 0, right: width, top: 0, bottom: height };
  const inset = bounds.left + edge;
  const end = Math.min(bounds.right, width) - edge;
  pop.style.maxWidth = Math.max(0, end - inset) + 'px';
  pop.style.maxHeight = '';
  const rect = pop.getBoundingClientRect();
  // On narrow screens use the free space to the right of the trigger.
  const opensRight = trigger.left < (inset + end) / 2 || (width < 1200 && trigger.left + rect.width <= end);
  const candidate = opensRight ? trigger.left : trigger.right - rect.width;
  const left = Math.max(inset, Math.min(end - rect.width, candidate));
  pop.style.left = (left - trigger.left) + 'px';
  pop.style.right = 'auto';
  const below = Math.min(height, bounds.bottom) - trigger.bottom - edge - 6;
  const sticky = parseFloat(document.documentElement.style.getPropertyValue('--bs-subnav-h')) || 0;
  const above = trigger.top - bounds.top - sticky - edge - 6;
  const openUp = rect.height > below && above > below;
  pop.style.top = openUp ? 'auto' : 'calc(100% + 6px)';
  pop.style.bottom = openUp ? 'calc(100% + 6px)' : 'auto';
  pop.style.maxHeight = Math.max(0, openUp ? above : below) + 'px';
}

window.addEventListener('resize', () => {
  document.querySelectorAll('.preset-bar.preset-pop-wrap.is-open').forEach(fitPresetPopover);
});

function renderPresetBar(scope, containerId, stackedModal = false) {
  const t = T();
  const el = $(containerId);
  if (!el) return;
  const wasOpen = !stackedModal && el.classList.contains('is-open');
  const list = presetsByScope[scope] || [];
  let selId = selectedPresetByScope[scope] || '';
  if (selId && !list.some(p => p.id === selId)) selId = '';
  if (!selId && list.length > 0) selId = list[0].id;
  selectedPresetByScope[scope] = selId;
  const sel = list.find(p => p.id === selId) || null;

  const opts = list.length === 0
    ? `<option value="">${esc(t.pNone)}</option>`
    : list.map(p => {
        const tag = p.builtIn ? `[${t.pBuiltInTag}]` : `[${t.pUserTag}]`;
        return `<option value="${esc(p.id)}" ${p.id === selId ? 'selected' : ''}>${esc(tag + ' ' + presetDisplayName(p))}</option>`;
      }).join('');

  const descText = sel ? presetDisplayDesc(sel) : '';
  const selTitleAttr = descText ? ` title="${esc(descText)}"` : '';
  const badgeHtml = sel
    ? (sel.builtIn ? `<span class="badge-builtin"${selTitleAttr}>${esc(t.pBuiltInTag)}</span>` : `<span class="badge-user"${selTitleAttr}>${esc(t.pUserTag)}</span>`)
    : '';
  const btnCls = stackedModal ? 'btn' : 'btn sm';

  const buttonsHtml = `
    <button type="button" class="${btnCls} primary" data-papply="${scope}" ${!sel ? 'disabled' : ''}>${esc(t.pApply)}</button>
    <button type="button" class="${btnCls}" data-psaveas="${scope}">${esc(t.pSaveAs)}</button>
    <button type="button" class="${btnCls}" data-pover="${scope}" ${!sel || sel.builtIn ? 'disabled' : ''}>${esc(t.pOverwrite)}</button>
    <button type="button" class="${btnCls}" data-pio="${scope}">${esc(t.pExportImport)}</button>
    <button type="button" class="${btnCls} danger" data-pdel="${scope}" ${!sel || sel.builtIn ? 'disabled' : ''}>${esc(t.pDelete)}</button>
  `;

  if (stackedModal) {
    el.classList.remove('preset-pop-wrap', 'is-open');
    el.classList.add('preset-bar-modal');
    el.innerHTML = `
      <div class="preset-bar-row">
        <span class="preset-bar-title">${esc(t.pTitle)}:</span>
        <select data-psel="${scope}"${selTitleAttr}>${opts}</select>
        ${badgeHtml}
      </div>
      <div class="preset-bar-row">${buttonsHtml}</div>
      ${descText ? `<div class="preset-desc">${esc(descText)}</div>` : ''}
    `;
  } else {
    el.classList.add('preset-pop-wrap');
    el.classList.toggle('is-open', wasOpen);
    el.innerHTML = `
      <button type="button" class="btn preset-trigger${list.length ? ' has-presets' : ''}" data-preset-toggle="${scope}" aria-haspopup="dialog" aria-expanded="${wasOpen ? 'true' : 'false'}">
        <span class="preset-trigger-lbl">${esc(t.pBtnLabel)}</span>
        ${list.length ? `<span class="preset-count">${list.length}</span>` : ''}
      </button>
      <div class="preset-popover${wasOpen ? '' : ' hidden'}" data-preset-menu="${scope}" role="dialog" aria-label="${esc(t.pTitle)}">
        <div class="preset-pop-head">
          <span class="preset-bar-title">${esc(t.pTitle)}</span>
          ${badgeHtml}
        </div>
        <div class="preset-pop-select-row">
          <select data-psel="${scope}"${selTitleAttr}>${opts}</select>
        </div>
        ${descText ? `<div class="preset-desc">${esc(descText)}</div>` : ''}
        <div class="preset-pop-actions">${buttonsHtml}</div>
      </div>
    `;
    const toggleBtn = el.querySelector(`[data-preset-toggle="${scope}"]`);
    const pop = el.querySelector(`[data-preset-menu="${scope}"]`);
    toggleBtn.onclick = e => {
      e.stopPropagation();
      const opening = !el.classList.contains('is-open');
      closeAllPresetPopovers(el);
      el.classList.toggle('is-open', opening);
      pop.classList.toggle('hidden', !opening);
      toggleBtn.setAttribute('aria-expanded', opening ? 'true' : 'false');
      if (opening) fitPresetPopover(el);
    };
    if (wasOpen) fitPresetPopover(el);
  }

  const select = el.querySelector('[data-psel]');
  select.setAttribute('aria-label', t.pTitle);
  el.classList.toggle('no-presets', !stackedModal && !(presetsByScope[scope] || []).length);
  select.onchange = e => {
    selectedPresetByScope[scope] = e.target.value;
    if (stackedModal) renderPresetBar(scope, containerId, true);
    else renderPresetBarForScope(scope);
  };
  el.querySelector(`[data-papply="${scope}"]`).onclick = () => {
    closeAllPresetPopovers();
    applySelectedPreset(scope);
  };
  el.querySelector(`[data-psaveas="${scope}"]`).onclick = () => saveNewPresetPrompt(scope);
  el.querySelector(`[data-pover="${scope}"]`).onclick = () => overwriteSelectedPreset(scope);
  el.querySelector(`[data-pdel="${scope}"]`).onclick = () => deleteSelectedPreset(scope);
  el.querySelector(`[data-pio="${scope}"]`).onclick = () => { closeAllPresetPopovers(); openPresetIoModal(scope); };
}

async function applySelectedPreset(scope) {
  const id = selectedPresetByScope[scope];
  if (!id) return;
  const p = (presetsByScope[scope] || []).find(x => x.id === id);
  if (p?.combinedDifficulty && !(await bsConfirm(lang === 'ru'
    ? 'Старый пресет заменит и сложность, и общие настройки кампании. Продолжить?'
    : 'This legacy preset replaces both difficulty and general campaign settings. Continue?'))) return;
  if (!(await studioNav.confirmPreset(scope, p?.combinedDifficulty))) return;
  const data = await postPreset('apply', { id });
  if (!data) return;
  await reloadTabsAfterPreset(scope, p?.combinedDifficulty);
  toast(T().pToastApplied(p ? presetDisplayName(p) : id));
}

async function saveNewPresetPrompt(scope) {
  const t = T();
  const modal = $('presetModal');
  closeAllPresetPopovers();
  $('presetModalTitle').textContent = t.pSaveAs;
  const form = document.createElement('form');
  form.className = 'u-col u-gap-10';
  form.dataset.presetSaveForm = '';
  const help = document.createElement('p');
  help.className = 'u-muted u-sm';
  help.textContent = t.pPromptName.split('\n')[0];
  const label = document.createElement('label');
  label.className = 'u-col u-gap-4';
  label.textContent = t.pNameLabel;
  const input = document.createElement('input');
  input.name = 'presetName';
  input.pattern = '.*\\S.*';
  input.title = t.pNameLabel;
  input.type = 'text';
  input.autocomplete = 'off';
  input.required = true;
  label.append(input);
  const actions = document.createElement('div');
  actions.className = 'u-row u-gap-6';
  const submit = document.createElement('button');
  submit.type = 'submit';
  submit.className = 'btn primary';
  submit.textContent = t.pSaveAs;
  actions.append(submit);
  form.append(help, label, actions);
  $('presetModalBody').replaceChildren(form);
  form.onsubmit = async e => {
    e.preventDefault();
    const name = input.value.trim();
    if (!name || submit.disabled) return;
    submit.disabled = true;
    try {
      const data = await postPreset('save', { scope, name });
      if (!data) return;
      selectedPresetByScope[scope] = data.preset?.id || '';
      await loadPresetsForScope(scope);
      if (form.isConnected && !modal.classList.contains('hidden')) {
        if (scope === 'all') renderLeagueProfilesModal();
        else closePresetModal();
      }
      toast(T().pToastSaved(name));
    } finally {
      submit.disabled = false;
    }
  };
  const trigger = document.querySelector('[data-preset-toggle="' + CSS.escape(scope) + '"]');
  if (!modal.open && trigger) trigger.focus({ preventScroll: true });
  showPresetModalDialog('input[name=presetName]');
}

async function overwriteSelectedPreset(scope) {
  const id = selectedPresetByScope[scope];
  const p = (presetsByScope[scope] || []).find(x => x.id === id);
  if (!p || p.builtIn) return;
  if (!(await bsConfirm(T().pConfirmOverwrite(presetDisplayName(p))))) return;
  const data = await postPreset('save', { scope, name: p.name, overwriteId: p.id });
  if (!data) return;
  await loadPresetsForScope(scope);
  if (scope === 'all') renderLeagueProfilesModal();
  toast(T().pToastSaved(presetDisplayName(p)));
}

async function deleteSelectedPreset(scope) {
  const id = selectedPresetByScope[scope];
  const p = (presetsByScope[scope] || []).find(x => x.id === id);
  if (!p || p.builtIn) return;
  if (!(await bsConfirm(T().pConfirmDelete(presetDisplayName(p))))) return;
  const data = await postPreset('delete', { id });
  if (!data) return;
  selectedPresetByScope[scope] = '';
  await loadPresetsForScope(scope);
  if (scope === 'all') renderLeagueProfilesModal();
  toast(T().pToastDeleted);
}

async function reloadTabsAfterPreset(scope, combined = false) {
  if (scope === 'all') await window.bsItemRules?.reload();
  if (scope === 'all' || scope === 'loot' || scope === 'leagues') window.bsTargeted?.activate();
  window.bsFeatures?.activate(scope);
  window.bsPolish?.activate(scope === 'all' ? studioNav.currentView() : scope, true);
  if ((scope === 'ladder' || scope === 'all') && typeof loadLadderState === 'function') {
    await loadLadderState();
  }
  if (scope === 'gems' || scope === 'all') {
    await loadGems();
    gemEdits.clear();
    if (selectedId) await selectGem(selectedId, true);
    if (awkData) await loadAwakened();
  }
  if (scope === 'uniques' || scope === 'all') {
    if (uniquesLoaded) {
      await loadUniques();
      uniqueEdits.clear();
      if (selectedUniqueKey) await selectUnique(selectedUniqueKey, true);
    }
  }
  if (scope === 'idols' || scope === 'all') {
    if (idolsLoaded) await loadIdols();
  }
  if (scope === 'loot' || scope === 'all') {
    if (lootLoaded) await loadLoot();
  }
  if (scope === 'exciting' || scope === 'all') {
    if (typeof excitingLoaded !== 'undefined' && excitingLoaded) await loadExciting();
  }
  if (scope === 'gamba' || scope === 'all') {
    if (typeof gambaLoaded !== 'undefined' && gambaLoaded) {
      await loadGamba(true);
    } else if (typeof resetGambaValdoCache === 'function') {
      await resetGambaValdoCache(typeof gambaValdoLoaded !== 'undefined' && gambaValdoLoaded);
    }
    if (typeof faustusLoaded !== 'undefined' && faustusLoaded && typeof loadFaustusExchange === 'function') await loadFaustusExchange();
  }
  if (scope === 'cosmetics' || scope === 'all') {
    if (typeof cosmeticsLoaded !== 'undefined' && cosmeticsLoaded) await loadCosmetics();
  }
  if (scope === 'crafting' || scope === 'idols' || scope === 'all') {
    if ((scope === 'crafting' || scope === 'all') && typeof craftingLoaded !== 'undefined' && craftingLoaded) await loadCrafting();
    if (studioNav.currentView() === 'laborb') {
      await loadLabEnchantOrb(true);
    } else if (typeof resetLabOrbCache === 'function') {
      await resetLabOrbCache(typeof labOrbLoaded !== 'undefined' && labOrbLoaded);
    }
  }
  if (scope === 'leagues' || scope === 'all') {
    if (typeof leaguesLoaded !== 'undefined' && leaguesLoaded) await loadLeagues();
  }
  if (difficultyLoaded && ['difficulty', 'campaign', 'all'].includes(scope))
    await loadDifficulty(combined || scope === 'campaign' ? 'all' : scope);
  if (globalThis.bsTreePoints?.read() && ['difficulty', 'campaign', 'all'].includes(scope))
    await bsTreePoints.load(true);
  if (typeof qolConvenienceLoaded !== 'undefined' && qolConvenienceLoaded && ['campaign', 'all'].includes(scope))
    await loadQolConvenience();
  if (typeof chatHubLoaded !== 'undefined' && chatHubLoaded && scope === 'all')
    await loadChatHub();
  if (skipCampaignLoaded && ['skipcampaign', 'all'].includes(scope)) await loadSkipCampaign();
  if (afflictionState && ['affliction', 'all'].includes(scope)) await loadAffliction(true);
  if (typeof cadiroLoaded !== 'undefined' && cadiroLoaded && ['cadiro', 'all'].includes(scope)) await loadCadiroFated(true);
  if (typeof mirageLoaded !== 'undefined' && mirageLoaded && ['mirage', 'all'].includes(scope)) await loadMirageRestored(true);
  if (fastCampaignLoaded && ['fastcampaign', 'all'].includes(scope)) await loadFastCampaign(true);
  if (scope === 'challenges' || scope === 'all') {
    if (typeof challengesLoaded !== 'undefined' && challengesLoaded) await loadChallenges();
    if (typeof dropFeedLoaded !== 'undefined' && dropFeedLoaded) await loadDropFeedAdmin();
    if (typeof deathRecapLoaded !== 'undefined' && deathRecapLoaded) await loadDeathRecapAdmin();
    if (globalThis.spectreAdmin?.state) await spectreAdmin.reload();
  }
}

let presetModalInitiator = null;

function showPresetModalDialog(focusSelector) {
  const dlg = $('presetModal');
  if (!dlg) return;
  if (dlg.classList.contains('hidden')) {
    presetModalInitiator = document.activeElement instanceof HTMLElement ? document.activeElement : null;
  }
  dlg.classList.remove('hidden');
  if (typeof dlg.showModal === 'function' && !dlg.open) {
    try { dlg.showModal(); } catch {
      closePresetModal();
      toast(T().presetError, 'err');
      return;
    }
  }
  const target = (focusSelector && dlg.querySelector(focusSelector))
    || dlg.querySelector('#lpNewName, #presetImportJson, button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled)')
    || $('btnClosePresetModal');
  if (target && typeof target.focus === 'function') {
    try { target.focus({ preventScroll: true }); } catch {}
  }
}

function closePresetModal() {
  const dlg = $('presetModal');
  if (!dlg) return;
  const wasOpen = !dlg.classList.contains('hidden') || !!dlg.open;
  dlg.classList.add('hidden');
  if (typeof dlg.close === 'function' && dlg.open) {
    try { dlg.close(); } catch {}
  }
  const back = presetModalInitiator;
  presetModalInitiator = null;
  if (wasOpen && back && back.isConnected && typeof back.focus === 'function') {
    try { back.focus({ preventScroll: true }); } catch {}
  }
}

async function openPresetIoModal(scope) {
  const t = T();
  const selId = selectedPresetByScope[scope];
  const sel = (presetsByScope[scope] || []).find(x => x.id === selId) || null;
  const exportable = !!sel;
  $('presetModalTitle').textContent = `${t.pExportTitle} [${scope}]`;
  $('presetModalBody').innerHTML = `
    <div style="display:flex;flex-direction:column;gap:12px">
      ${exportable ? `<div><button type="button" class="btn sm" id="btnDoExportPreset">${esc(t.pExportCopy)} (${esc(presetDisplayName(sel))})</button></div>` : ''}
      <textarea id="presetImportJson" class="json-box" placeholder="${esc(t.pImportPh)}"></textarea>
      <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px">
        <label style="display:flex;align-items:center;gap:6px;font-size:12.5px;cursor:pointer">
          <input type="checkbox" id="presetImportApply">
          <span>${esc(t.pImportApplyChk)}</span>
        </label>
        <button type="button" class="btn primary" id="btnDoImportPreset">${esc(t.pImportBtn)}</button>
      </div>
    </div>`;
  showPresetModalDialog('#presetImportJson');

  if (exportable && $('btnDoExportPreset')) {
    $('btnDoExportPreset').onclick = async () => {
      const res = await apiRequest(`/api/presets/export?id=${encodeURIComponent(sel.id)}`);
      if (!res.ok) return;
      const txt = JSON.stringify(res.data, null, 2);
      $('presetImportJson').value = txt;
      try { await navigator.clipboard.writeText(txt); } catch {}
      toast(t.toastCopied);
    };
  }

  $('btnDoImportPreset').onclick = async () => {
    try {
      const parsed = JSON.parse($('presetImportJson').value);
      if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) throw new SyntaxError();
      const applyNow = $('presetImportApply').checked;
      const target = (parsed.scope ?? scope).toLowerCase();
      const combined = target === 'difficulty' && !!(parsed.data ?? parsed).difficulty;
      if (applyNow && !(await studioNav.confirmPreset(target))) return;
      if (applyNow && combined && !(await bsConfirm(lang === 'ru'
        ? 'Этот пресет изменит и сложность, и общие настройки кампании. Продолжить?'
        : 'This preset will change both difficulty and general campaign settings. Continue?'))) return;
      const data = await postPreset('import', {
        scope: parsed.scope ?? scope,
        name: parsed.name ?? 'Imported Preset',
        description: parsed.description ?? null,
        data: Object.hasOwn(parsed, 'data') ? parsed.data : parsed,
        applyImmediately: applyNow
      });
      if (!data) return;
      const targetScope = data.preset?.scope || scope;
      selectedPresetByScope[targetScope] = data.preset?.id || '';
      await loadPresetsForScope(targetScope);
      if (applyNow) await reloadTabsAfterPreset(targetScope, targetScope === 'difficulty' && combined);
      closePresetModal();
      toast(t.pToastImported);
    } catch (e) {
      toast(e instanceof SyntaxError ? T().presetInvalid : T().presetRefreshError);
    }
  };
}

const leagueProfileSectionsCache = new Map();

async function hydrateLeagueProfileSections(presets) {
  const missing = (presets || []).filter(p => !leagueProfileSectionsCache.has(p.id));
  if (!missing.length) return;
  await Promise.all(missing.map(async p => {
    const res = await apiRequest(`/api/presets/export?id=${encodeURIComponent(p.id)}`);
    if (!res.ok || !res.data?.data) return;
    const count = Object.values(res.data.data).filter(v => v != null).length;
    leagueProfileSectionsCache.set(p.id, count);
    const badge = document.querySelector(`[data-lp-sec="${CSS.escape(p.id)}"]`);
    if (badge) badge.textContent = T().pLeagueSections(count);
  }));
}

let builtInProfiles = [];

async function openLeagueProfilesModal() {
  const trigger = document.activeElement instanceof HTMLElement ? document.activeElement : $('btnLeagueProfiles');
  if ($('presetModal')?.classList.contains('hidden')) presetModalInitiator = trigger;
  const [result] = await Promise.all([apiRequest('/api/profiles'), loadPresetsForScope('all')]);
  builtInProfiles = result.ok ? result.data.profiles : [];
  renderLeagueProfilesModal();
  showPresetModalDialog('#lpNewName');
  hydrateLeagueProfileSections(presetsByScope.all || []);
}

function renderLeagueProfilesModal() {
  const t = T();
  const list = presetsByScope.all || [];
  const totalChanges = studioChangesState?.totalCount ?? (gemModifiedCount + uniqueModifiedCount);
  $('presetModalTitle').textContent = t.pLeagueTitle;
  const listHtml = list.length === 0
    ? `<div class="lp-empty">
        <span class="lp-empty-ico" aria-hidden="true">${BS_ICO_SVG.item}</span>
        <strong>${esc(t.pLeagueEmptyTitle)}</strong>
        <p>${esc(t.pLeagueEmptySub)}</p>
      </div>`
    : `<div class="lp-list">${list.map(p => {
        const desc = presetDisplayDesc(p);
        const secCount = leagueProfileSectionsCache.get(p.id);
        const secLabel = secCount != null ? t.pLeagueSections(secCount) : t.pLeagueAllSections;
        const tagBadge = p.builtIn
          ? `<span class="badge-builtin">${esc(t.pBuiltInTag)}</span>`
          : `<span class="badge-user">${esc(t.pUserTag)}</span>`;
        return `<div class="lp-card" data-lp-id="${esc(p.id)}">
          <div class="lp-card-main">
            <div class="lp-card-top">
              <strong class="lp-card-name">${esc(presetDisplayName(p))}</strong>
              ${tagBadge}
              <span class="badge lp-sec-badge" data-lp-sec="${esc(p.id)}">${esc(secLabel)}</span>
              ${p.updatedAt ? `<span class="lp-card-date">${esc(p.updatedAt)}</span>` : ''}
            </div>
            ${desc ? `<div class="lp-card-desc">${esc(desc)}</div>` : ''}
          </div>
          <div class="lp-card-actions">
            <button type="button" class="btn sm primary" data-lp-apply="${esc(p.id)}">${esc(t.pApply)}</button>
            <button type="button" class="btn sm" data-lp-over="${esc(p.id)}" ${p.builtIn ? 'disabled' : ''}>${esc(t.pOverwrite)}</button>
            <button type="button" class="btn sm" data-lp-export="${esc(p.id)}">${esc(t.pLeagueExportJson)}</button>
            <button type="button" class="btn sm danger" data-lp-del="${esc(p.id)}" ${p.builtIn ? 'disabled' : ''}>${esc(t.pDelete)}</button>
          </div>
        </div>`;
      }).join('')}</div>`;

  $('presetModalBody').innerHTML = `
    <div class="lp-modal" id="presetBarAllModal">
      <div class="lp-head-note">
        <span>${esc(t.pLeagueHlp)}</span>
        <div class="u-row u-gap-6 u-wrap">
          <span class="badge">${esc(t.pLeagueCurrentChanges(totalChanges))}</span>
          <button type="button" class="btn sm ghost" id="btnLpJumpHistory">${esc(t.pLeagueHistoryBtn)}</button>
        </div>
      </div>
      ${builtInProfiles.length ? `
        <div class="lp-sec-hdr">${esc(t.pBuiltinTitle)}</div>
        <div class="lp-builtins">${builtInProfiles.map(p => `
          <div class="lp-builtin${p.matches ? ' is-current' : ''}">
            <strong>${esc(presetDisplayName(p))}</strong>
            <div class="lp-card-desc">${esc(presetDisplayDesc(p))}</div>
            <div class="lp-card-actions">
              <button type="button" class="btn sm primary" data-profile="${esc(p.id)}">${esc(t.pApply)}</button>
              ${p.matches ? `<span class="badge-builtin">${esc(t.pBuiltinMatch)}</span>` : ''}
            </div>
          </div>`).join('')}</div>` : ''}
      <div class="lp-create-card">
        <div class="lp-create-hdr">
          <strong>${esc(t.pLeagueCreateTitle)}</strong>
          <button type="button" class="btn sm" id="btnLpIo" data-pio="all">${esc(t.pExportImport)}</button>
        </div>
        <div class="lp-create-row">
          <input type="text" class="input" id="lpNewName" maxlength="80" placeholder="${esc(t.pLeagueNamePh)}">
          <input type="text" class="input" id="lpNewDesc" maxlength="160" placeholder="${esc(t.pLeagueDescPh)}">
          <button type="button" class="btn primary" id="btnLpCreate">${esc(t.pLeagueCreateBtn)}</button>
        </div>
      </div>
      <div class="lp-sec-hdr">
        <span>${esc(t.pLeagueSavedTitle)}</span>
        <span class="badge">${list.length}</span>
      </div>
      ${listHtml}
    </div>`;

  const body = $('presetModalBody');
  body.querySelectorAll('[data-profile]').forEach(btn => btn.onclick = async () => {
    const profile = builtInProfiles.find(p => p.id === btn.dataset.profile);
    if (!profile || !(await bsConfirm(T().pBuiltinConfirm(presetDisplayName(profile))))) return;
    if (!(await studioNav.confirmPreset('all'))) return;
    const buttons = body.querySelectorAll('button');
    buttons.forEach(b => b.disabled = true);
    try {
      const result = await apiRequest('/api/profiles/apply', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ id: profile.id })
      });
      if (!result.ok) return;
      closePresetModal();
      document.dispatchEvent(new Event('bs-profile-applied'));
      await Promise.all([reloadTabsAfterPreset('all'), refreshStudioChanges(),
        typeof accessLoaded !== 'undefined' && accessLoaded ? loadRevisions() : null]);
      toast(T().pToastApplied(presetDisplayName(profile)), 'ok');
    } finally {
      buttons.forEach(b => b.disabled = false);
    }
  });
  const createBtn = $('btnLpCreate');
  if (createBtn) {
    createBtn.onclick = async () => {
      const name = ($('lpNewName')?.value || '').trim();
      if (!name) {
        toast(t.pLeagueNameReq, 'warn');
        $('lpNewName')?.focus();
        return;
      }
      const description = ($('lpNewDesc')?.value || '').trim() || null;
      const data = await postPreset('save', { scope: 'all', name, description });
      if (!data) return;
      selectedPresetByScope.all = data.preset?.id || '';
      await loadPresetsForScope('all');
      renderLeagueProfilesModal();
      hydrateLeagueProfileSections(presetsByScope.all || []);
      toast(t.pToastSaved(name), 'ok');
    };
  }
  if ($('btnLpIo')) $('btnLpIo').onclick = () => openPresetIoModal('all');
  if ($('btnLpJumpHistory')) {
    $('btnLpJumpHistory').onclick = () => {
      closePresetModal();
      openAdminRoute('access/history');
      requestAnimationFrame(() => {
        const rev = $('aRevisionsCard');
        if (rev) {
          rev.scrollIntoView({ behavior: 'smooth', block: 'start' });
          rev.classList.add('bs-search-highlight');
          setTimeout(() => rev.classList.remove('bs-search-highlight'), 1800);
        }
      });
    };
  }
  body.querySelectorAll('[data-lp-apply]').forEach(btn => btn.onclick = () => {
    selectedPresetByScope.all = btn.dataset.lpApply;
    applySelectedPreset('all');
  });
  body.querySelectorAll('[data-lp-over]').forEach(btn => btn.onclick = async () => {
    selectedPresetByScope.all = btn.dataset.lpOver;
    leagueProfileSectionsCache.delete(btn.dataset.lpOver);
    await overwriteSelectedPreset('all');
    hydrateLeagueProfileSections(presetsByScope.all || []);
  });
  body.querySelectorAll('[data-lp-del]').forEach(btn => btn.onclick = async () => {
    selectedPresetByScope.all = btn.dataset.lpDel;
    leagueProfileSectionsCache.delete(btn.dataset.lpDel);
    await deleteSelectedPreset('all');
  });
  body.querySelectorAll('[data-lp-export]').forEach(btn => btn.onclick = () => {
    selectedPresetByScope.all = btn.dataset.lpExport;
    openPresetIoModal('all');
  });
}

const loadingViews = new Map();

function loadView(view, load, scope = view) {
  if (loadingViews.has(view)) return loadingViews.get(view);
  const task = Promise.all([load(), scope ? loadPresetsForScope(scope) : null])
    .finally(() => { if (loadingViews.get(view) === task) loadingViews.delete(view); });
  loadingViews.set(view, task);
  return task;
}

const ADMIN_TAB_KEY = 'bs_admin_tab';
const ADMIN_SUBTABS_KEY = 'bs_admin_subtabs';
let adminRouteActivated = false;
let initialAdminRoute = null;
let adminHistoryNavigating = false;

function resolveAdminRoute(overrideHash) {
  const pages = [...document.querySelectorAll('[data-domain]')];
  const pageMap = new Map(pages.map(p => [p.dataset.domain, p]));
  const viewToPage = new Map();
  for (const p of pages) {
    for (const v of p.querySelectorAll('[data-view]')) {
      if (v.dataset.view) viewToPage.set(v.dataset.view, p.dataset.domain);
    }
  }
  const url = typeof bsStorage !== 'undefined' ? bsStorage.parseUrlRoute(overrideHash) : { hasUrlTab: false, hashRest: [] };
  let tab = '';
  let view = '';
  let sub = '';
  let fromUrl = false;

  if (url.hasUrlTab) {
    fromUrl = true;
    const raw = [url.tab, url.view, ...(url.hashRest || []), url.sub].filter(Boolean).join('/');
    const path = studioRoutes.internal(raw);
    if (path !== raw) {
      [url.tab, ...url.hashRest] = path.split('/');
      url.view = url.sub = '';
    }
    const v14Token = (url.hashRest[0] || url.sub || '').toLowerCase();
    if (v14Token && typeof BS14 !== 'undefined' && typeof BS14.get === 'function') {
      const v14Entry = BS14.get(url.tab, v14Token);
      if (v14Entry && pageMap.has(v14Entry.tab)) {
        const pageEl = pageMap.get(v14Entry.tab);
        const v14View = v14Entry.view && pageEl.querySelector(`[data-view="${CSS.escape(v14Entry.view)}"]`)
          ? v14Entry.view
          : (pageEl.querySelector('[data-view]')?.dataset.view || v14Entry.tab);
        return { tab: v14Entry.tab, view: v14View, sub: '', v14: v14Entry.key, legacyFocus: '', hashRest: url.hashRest || [], fromUrl };
      }
    }
    if (url.tab === 'crafting' && (url.hashRest[0] || url.sub) === 'recombinator')
      return { tab: 'crafting', view: 'crafting', sub: 'simulator', recombinator: true, fromUrl };
    if (url.tab === 'builder') return { tab: 'console', view: 'console', sub: 'builder', v14: '', fromUrl, legacy: true };
    if (url.tab === 'crafting' && (url.sub || url.view || url.hashRest[0]) === 'laborb')
      return { tab: 'idols', view: 'laborb', sub: '', v14: '', fromUrl, legacy: true };
    const campPart = (url.view || url.hashRest[0] || url.sub || '').toLowerCase();
    if ((url.tab === 'campaign' || url.tab === 'qol') && campPart === 'paragon')
      return { tab: 'idols', view: 'paragon', sub: '', v14: '', fromUrl, legacy: true };
    if (url.tab === 'fastcampaign' || ((url.tab === 'campaign' || url.tab === 'qol') && campPart === 'fastcampaign'))
      return { tab: 'campaign', view: 'campaign', sub: 'fast', v14: '', legacyFocus: '#panelFastCampaign', fastRoute: true, fromUrl, legacy: url.tab === 'fastcampaign' };
    if (url.tab === 'skipcampaign' || ((url.tab === 'campaign' || url.tab === 'qol') && campPart === 'skipcampaign'))
      return { tab: 'campaign', view: 'campaign', sub: 'skip', v14: '', fromUrl, legacy: true };
    if (url.tab === 'campaign' && campPart === 'acts')
      return { tab: 'campaign', view: 'campaign', sub: 'campaign', v14: '', fromUrl, legacy: true };
    if (url.tab === 'campaign' && campPart === 'progression')
      return { tab: 'campaign', view: 'campaign', sub: 'campaign', v14: '', legacyFocus: '#v1404Title', progressionRoute: true, hashRest: url.hashRest || [], fromUrl };
    if (url.tab === 'campaign' && campPart === 'deposit')
      return { tab: 'campaign', view: 'qol', sub: '', v14: '', legacyFocus: '#v1448Title', depositRoute: true, hashRest: url.hashRest || [], fromUrl };
    if (url.tab === 'campaign' && campPart === 'limits')
      return { tab: 'campaign', view: 'qol', sub: '', v14: '', legacyFocus: '#v1421Title', limitsRoute: true, hashRest: url.hashRest || [], fromUrl };
    if (pageMap.has(url.tab)) {
      tab = url.tab;
      const pageEl = pageMap.get(tab);
      if (url.view && pageEl.querySelector(`[data-view="${CSS.escape(url.view)}"]`)) {
        view = url.view;
        sub = url.sub || url.hashRest[0] || '';
      } else if (url.hashRest[0] && pageEl.querySelector(`[data-view="${CSS.escape(url.hashRest[0].toLowerCase())}"]`)) {
        view = url.hashRest[0].toLowerCase();
        sub = url.sub || url.hashRest[1] || '';
      } else {
        sub = url.sub || url.hashRest[0] || '';
      }
    } else if (viewToPage.has(url.tab)) {
      tab = viewToPage.get(url.tab);
      view = url.tab;
      sub = url.sub || url.hashRest[0] || '';
    } else {
      tab = pageMap.has('gems') ? 'gems' : (pages[0]?.dataset.domain || 'gems');
      view = tab;
    }
  } else {
    const savedTab = typeof bsStorage !== 'undefined' ? bsStorage.get(ADMIN_TAB_KEY) : null;
    const savedPath = bsStorage.getSubtab(ADMIN_SUBTABS_KEY, 'route');
    if (savedPath && studioRoutes.page(savedPath) === savedTab) return resolveAdminRoute('#' + savedPath);
    if (savedTab === 'builder') return { tab: 'console', view: 'console', sub: 'builder', v14: '', fromUrl: false };
    if (savedTab === 'crafting' && bsStorage.getSubtab(ADMIN_SUBTABS_KEY, 'crafting') === 'laborb')
      return { tab: 'idols', view: 'laborb', sub: '', v14: '', fromUrl: false };
    if (savedTab === 'fastcampaign')
      return { tab: 'campaign', view: 'campaign', sub: 'fast', v14: '', legacyFocus: '', fastRoute: true, fromUrl: false };
    if (savedTab === 'skipcampaign')
      return { tab: 'campaign', view: 'campaign', sub: 'skip', v14: '', fromUrl: false };
    if (savedTab && !pageMap.has(savedTab) && Object.hasOwn(studioRoutes.titles, savedTab)) return resolveAdminRoute('#' + savedTab);
    if (savedTab && pageMap.has(savedTab)) tab = savedTab;
    else if (savedTab && viewToPage.has(savedTab)) { tab = viewToPage.get(savedTab); view = savedTab; }
    else tab = pageMap.has('gems') ? 'gems' : (pages[0]?.dataset.domain || 'gems');
  }

  const page = pageMap.get(tab);
  let legacyFocus = '';
  let v14 = '';
  if (!fromUrl && typeof BS14 !== 'undefined' && typeof BS14.get === 'function' && typeof bsStorage !== 'undefined') {
    const savedV14 = bsStorage.getSubtab(ADMIN_SUBTABS_KEY, 'v14:' + tab);
    if (savedV14 && BS14.get(tab, savedV14)) v14 = savedV14;
  }
  if (!view) {
    const savedView = typeof bsStorage !== 'undefined' ? bsStorage.getSubtab(ADMIN_SUBTABS_KEY, 'view:' + tab) : null;
    if (fromUrl) {
      view = page?.querySelector('[data-view]')?.dataset.view || tab;
    } else if (tab === 'campaign' && savedView === 'fastcampaign') {
      view = 'campaign';
      sub = 'fast';
    } else if (tab === 'campaign' && savedView === 'skipcampaign') {
      view = 'campaign';
      sub = 'skip';
    } else if (savedView && page?.querySelector(`[data-view="${CSS.escape(savedView)}"]`)) {
      view = savedView;
    } else {
      view = page?.querySelector('[data-view]')?.dataset.view || tab;
    }
  }
  return { tab, view, sub, v14, legacyFocus, hashRest: url.hashRest || [], fromUrl };
}

function restoreAdminSubtabs(route, skipLoad = false) {
  const getSaved = key => {
    if (route?.fromUrl && (key === route.tab || key === route.view)) return null;
    return bsStorage.getSubtab(ADMIN_SUBTABS_KEY, key);
  };
  const pick = (explicit, saved, isValid, fallback) => {
    if (explicit) return isValid(explicit) ? explicit : fallback;
    if (saved && isValid(saved)) return saved;
    return fallback;
  };
  const target = route || { tab: '', view: '', sub: '', fromUrl: false };
  const needs = tab => skipLoad || (!target.v14 && target.tab === tab);
  recombinatorActive = !!target.recombinator;
  const optsFor = tab => ({ persist: false, skipLoad: skipLoad || target.tab !== tab || !!target.v14 });
  const explicitFor = (tab, view) => {
    if (!target.fromUrl || !target.sub) return '';
    if (view && target.view === view) return target.sub;
    if (!view && target.tab === tab) return target.sub;
    return '';
  };

  if (needs('idols') && typeof switchIdolSub === 'function') {
    const val = pick(explicitFor('idols', 'idols'), getSaved('idols'), s => !!document.querySelector(`[data-isub="${CSS.escape(s)}"]`), 'scaling');
    switchIdolSub(val, optsFor('idols'));
  }
  if (needs('loot') && typeof switchLootSub === 'function') {
    const val = pick(explicitFor('loot', 'loot'), getSaved('loot'), s => !!document.querySelector(`[data-lsub="${CSS.escape(s)}"]`), 'categories');
    switchLootSub(val, false, optsFor('loot'));
  }
  if (skipLoad && typeof lootItemCat === 'string' && typeof setLootItemCat === 'function') {
    const savedCat = getSaved('lootItemCat');
    if (savedCat) setLootItemCat(savedCat, false);
  }
  if (needs('loot') && typeof switchExcSub === 'function') {
    const val = pick(explicitFor('loot', 'exciting'), getSaved('exciting'), s => !!document.querySelector(`[data-esub="${CSS.escape(s)}"]`), 'wellrolled');
    switchExcSub(val, false, optsFor('loot'));
  }
  if (needs('gamba') && typeof switchGambaSubTab === 'function') {
    const val = pick(explicitFor('gamba'), getSaved('gamba'), s => !!document.querySelector(`[data-gsub="${CSS.escape(s)}"]`), 'chance');
    // Faustus refresh must use the new view signal, which is set in switchTab below.
    switchGambaSubTab(val, { persist: false, skipLoad: skipLoad || val === 'faustus' ||
      (typeof BS14 !== 'undefined' && !!BS14.currentEntry?.()) });
  }
  if (needs('cosmetics') && typeof switchCosmSubtab === 'function') {
    const val = pick(explicitFor('cosmetics'), getSaved('cosmetics'), s => !!document.querySelector(`#panelCosmetics [data-csub="${CSS.escape(s)}"]`), 'drops');
    switchCosmSubtab(val, optsFor('cosmetics'));
  }
  if (needs('crafting') && typeof switchCraftingSub === 'function') {
    const val = pick(explicitFor('crafting'), getSaved('crafting'), s => !!document.querySelector(`#pageCrafting [data-csub="${CSS.escape(s)}"]`), 'vaal');
    switchCraftingSub(val, optsFor('crafting'));
  }
  if (needs('leagues') && typeof restoreLeaguesRoute === 'function') {
    const categories = ['all', 'maps_core', 'leagues', 'endgame', 'changed', 'custom'];
    const explicitPrimary = explicitFor('leagues');
    const explicitSecondary = (target.fromUrl && target.tab === 'leagues' && Array.isArray(target.hashRest) && target.hashRest[1])
      ? target.hashRest[1]
      : '';
    if (explicitPrimary || target.fromUrl && target.tab === 'leagues') {
      restoreLeaguesRoute(explicitPrimary || 'all', explicitSecondary, optsFor('leagues'));
    } else {
      const savedCard = getSaved('leagues_card');
      const savedInner = getSaved('leagues_inner') || '';
      if (savedCard) {
        restoreLeaguesRoute(savedCard, savedInner, optsFor('leagues'));
      } else {
        const savedSub = getSaved('leagues');
        restoreLeaguesRoute(categories.includes(savedSub) ? savedSub : 'all', '', optsFor('leagues'));
      }
    }
  } else if (needs('leagues') && typeof switchLeaguesSub === 'function') {
    const val = pick(explicitFor('leagues'), getSaved('leagues'), s => !!document.querySelector(`#lgSubtabs [data-lgsub="${CSS.escape(s)}"]`), 'all');
    switchLeaguesSub(val, optsFor('leagues'));
  }
  if (typeof switchDifficultySubtab === 'function') {
    const normDiffSub = s => (s === 'monsters' || s === 'private_league') ? 'base' : s;
    const normCampSub = s => (s === 'acts') ? 'campaign' : ((s === 'fastcampaign' || s === 'fast') ? 'fast' : (s === 'skipcampaign' ? 'skip' : s));
    const dVal = pick(normDiffSub(explicitFor('difficulty')), normDiffSub(getSaved('difficulty')), s => ['base', 'levels', 'bosses', 'leagues'].includes(s), 'base');
    const explicitCamp = target.tab === 'campaign' && target.view === 'campaign'
      ? (target.sub ? normCampSub(target.sub) : (target.fromUrl ? 'campaign' : ''))
      : '';
    const cVal = pick(explicitCamp, normCampSub(getSaved('campaign')), s => ['campaign', 'fast', 'skip'].includes(s), 'campaign');
    if (needs('difficulty')) switchDifficultySubtab(dVal, false);
    if (needs('campaign')) switchDifficultySubtab(cVal, false);
  }
  if (needs('challenges') && typeof switchChallengesSub === 'function') {
    const normChSub = s => s === 'deaths' ? 'deathrecap' : s;
    const val = pick(normChSub(explicitFor('challenges')), normChSub(getSaved('challenges')), s => !!document.querySelector(`#panelChallenges [data-sub="${CSS.escape(s)}"]`), 'ladder');
    // Start these reads only once switchTab installs the new request signal.
    switchChallengesSub(val, ['deathrecap', 'dropfeed', 'spectres'].includes(val)
      ? { persist: false, skipLoad: true } : optsFor('challenges'));
  }
  if (needs('access') && typeof switchAccessSub === 'function') {
    const val = pick(explicitFor('access'), getSaved('access'), s => s === 'history' || !!document.querySelector(`[data-asub="${CSS.escape(s)}"]`), 'firewall');
    switchAccessSub(val, optsFor('access'));
  }
  if (needs('access') && typeof switchConnMode === 'function') {
    const val = pick('', getSaved('accessConnMode'), s => ['porthole', 'vpn'].includes(s), 'porthole');
    switchConnMode(val, optsFor('access'));
  }
  if (needs('core') && typeof corePanel !== 'undefined' && typeof corePanel.setView === 'function') {
    const val = pick(explicitFor('core'), getSaved('core'), s => ['check', 'content', 'mods'].includes(s), 'check');
    corePanel.setView(val, false);
  }
  if (needs('console') && typeof switchConsoleSub === 'function') {
    const requested = target.tab === 'console' ? target.sub || (target.fromUrl ? 'console' : '') : '';
    const val = pick(requested, getSaved('console'), s => ['console', 'moderation', 'builder'].includes(s), 'console');
    switchConsoleSub(val, { persist: false, skipLoad: true });
  }
  if (skipLoad && typeof BS14 !== 'undefined' && typeof BS14.select === 'function') {
    if (target.v14 && BS14.has(target.tab, target.v14)) {
      BS14.select(target.tab, target.v14, { history: false, persist: false, skipEnter: true });
    } else if (typeof BS14.current === 'function' && BS14.current()) {
      BS14.leave({ history: false, clearSaved: false, notifyNav: false });
    }
  }
}

let adminDomain = '';
let adminView = '';
let adminTree = '';
let recombinatorActive = false;
function setRecombinatorRouteActive(active) {
  recombinatorActive = Boolean(active);
  if (adminRouteActivated && !adminHistoryNavigating) syncAdminUrl(false);
}
window.setRecombinatorRouteActive = setRecombinatorRouteActive;

function showAdminPage(tab, view, entry) {
  adminDomain = tab;
  adminView = view;
  const key = studioRoutes.page(entry ? entry.tab + '/' + entry.key : tab);
  document.querySelectorAll('main > section[data-page]').forEach(p => p.classList.toggle('hidden', p.dataset.page !== key));
  document.querySelectorAll('[data-domain]').forEach(p => p.classList.toggle('hidden', !!entry || p.dataset.domain !== tab));
  document.querySelectorAll('#studioHeader .tab').forEach(b => setRouteSelected(b, b.dataset.tab === key));
  const page = document.querySelector('[data-domain="' + tab + '"]');
  page?.querySelectorAll('[data-view]').forEach(p => p.classList.toggle('hidden', p.dataset.view !== view));
}

function setRouteSelected(button, selected) {
  button.classList.toggle('active', selected);
  button.setAttribute('role', 'tab');
  button.setAttribute('aria-selected', String(selected));
  button.tabIndex = selected ? 0 : -1;
  if (selected && button.parentElement?.scrollWidth > button.parentElement?.clientWidth) {
    const row = button.parentElement;
    row.scrollLeft = button.offsetLeft - (row.clientWidth - button.offsetWidth) / 2;
  }
}

function syncSubnavHeight(page) {
  const nav = page?.querySelector('.route-nav');
  if (!nav || !document.documentElement?.style?.setProperty || typeof nav.getBoundingClientRect !== 'function') return;
  const h = Math.ceil(nav.getBoundingClientRect().height);
  if (h > 0) document.documentElement.style.setProperty('--bs-subnav-h', `${h}px`);
}

function resolveLevel3DockTarget(page, branch) {
  const vis = id => {
    const el = $(id);
    return el && !el.hidden && !el.classList.contains('hidden') ? el : null;
  };
  const v14Header = id => {
    const el = vis(id);
    if (!el) return null;
    const hdr = el.querySelector('.bsu-editor-hdr');
    if (hdr) return { el: hdr, mode: 'append' };
    const h2 = el.querySelector(':scope > h2');
    return h2 ? { el: h2, mode: 'after' } : { el, mode: 'prepend' };
  };
  const panelHeader = id => {
    const el = vis(id);
    const hdr = el?.querySelector('.bs-page-header');
    return hdr ? { el: hdr, mode: 'append' } : null;
  };
  if (branch === 'gems') return panelHeader('panelGems') || panelHeader('panelAwakened');
  if (branch === 'uniques') return v14Header('v1430') || panelHeader('panelUniques');
  if (branch === 'trees') {
    const seed = v14Header('v1431');
    if (seed) return seed;
    const trees = vis('panelTrees');
    if (!trees) return null;
    return { el: trees.querySelector('.tree-view') || trees, mode: 'prepend' };
  }
  if (branch === 'crafting') return v14Header('v1420') || v14Header('v1432') || v14Header('v1433') || panelHeader('panelCrafting');
  if (branch === 'crafting/pools' || branch === 'crafting/simulator') return panelHeader('panelCrafting');
  if (branch === 'access') return panelHeader('panelAccess');
  if (branch === 'access/stash') {
    const insp = vis('v1445');
    if (insp) {
      const h2 = insp.querySelector(':scope > h2');
      return h2 ? { el: h2, mode: 'after' } : { el: insp, mode: 'prepend' };
    }
    return panelHeader('panelAccess');
  }
  if (branch === 'access/backups') return v14Header('v1426') || v14Header('v1427') || v14Header('v1450');
  return null;
}

function dockLevel3Bar(page, row, show) {
  const park = page.querySelector('.route-nav');
  if (!show) {
    row.hidden = true;
    if (park && row.parentElement !== park) park.appendChild(row);
    return;
  }
  row.hidden = false;
  const dock = resolveLevel3DockTarget(page, row.dataset.branch);
  if (!dock?.el) return;
  if (dock.mode === 'after') {
    if (dock.el.nextElementSibling !== row) dock.el.after(row);
  } else if (dock.mode === 'prepend') {
    if (row.parentElement !== dock.el || dock.el.firstElementChild !== row) dock.el.prepend(row);
  } else if (row.parentElement !== dock.el) {
    dock.el.appendChild(row);
  }
}

function paintAdminRoute(path) {
  const branch = studioRoutes.branch(path);
  const key = studioRoutes.page(path);
  const page = document.querySelector('main > section[data-page="' + key + '"]');
  if (!page) return;
  page.dataset.routePath = path;
  const hasBranches = !!page.querySelector('nav[data-branch]');
  for (const row of page.querySelectorAll('.route-nav > nav, nav[data-branch]')) {
    const isBranch = !!row.dataset.branch;
    const show = !isBranch || row.dataset.branch === branch;
    if (isBranch) dockLevel3Bar(page, row, show);
    else row.hidden = !show;
    const grouped = row.dataset.level === '2' || (!isBranch && hasBranches);
    const options = [...row.querySelectorAll('[data-route]')];
    const target = grouped ? branch : path;
    const match = options.filter(b => target === b.dataset.route || target.startsWith(b.dataset.route + '/'))
      .sort((a,b) => b.dataset.route.length - a.dataset.route.length)[0] || options[0];
    options.forEach(b => setRouteSelected(b, b === match));
  }
  syncSubnavHeight(page);
}
window.syncLevel3Nav = () => {
  const p = computeAdminPath();
  if (p) paintAdminRoute(p);
};

function preselectAdminRoute(route) {
  showAdminPage(route.tab, route.view, route.v14 && BS14.get(route.tab, route.v14));
  adminTree = route.tab === 'trees' ? route.sub : '';
  restoreAdminSubtabs(route, true);
  if (typeof setV14ProgressionRouteActive === 'function') setV14ProgressionRouteActive(!!route.progressionRoute);
  if (typeof v14Deposit !== 'undefined') v14Deposit.route = !!route.depositRoute;
  if (typeof setV14LimitsRouteActive === 'function') setV14LimitsRouteActive(!!route.limitsRoute);
  paintAdminRoute(computeAdminPath());
}

function computeAdminPath() {
  const tab = adminDomain || 'gems';
  const entry = BS14.currentEntry();
  if (entry) return entry.tab + '/' + entry.key;
  const view = adminView || tab;
  const getSaved = k => typeof bsStorage !== 'undefined' ? bsStorage.getSubtab(ADMIN_SUBTABS_KEY, k) : null;
  let sub = '';
  if (tab === 'trees') {
    sub = adminTree || getSaved('trees') || $('panelTrees')?.querySelector('[data-tree].active')?.dataset.tree || '';
    if (sub === 'character') sub = '';
  } else if (tab === 'idols' && view === 'idols') {
    sub = document.querySelector('#panelIdols [data-isub].active')?.dataset.isub || getSaved('idols') || '';
    if (sub === 'scaling') sub = '';
  } else if (tab === 'loot' && view === 'loot') {
    sub = typeof lootActiveSub === 'string' ? lootActiveSub : (getSaved('loot') || '');
    if (sub === 'categories') sub = '';
  } else if (tab === 'loot' && view === 'exciting') {
    sub = document.querySelector('#panelExciting [data-esub].active')?.dataset.esub || getSaved('exciting') || '';
    if (sub === 'wellrolled') sub = '';
  } else if (tab === 'gamba') {
    sub = typeof gambaSubTab === 'string' ? gambaSubTab : (getSaved('gamba') || '');
    if (sub === 'chance') sub = '';
  } else if (tab === 'cosmetics') {
    sub = document.querySelector('#panelCosmetics [data-csub].active')?.dataset.csub || getSaved('cosmetics') || '';
    if (sub === 'drops') sub = '';
  } else if (tab === 'crafting') {
    if (recombinatorActive) return 'crafting/recombinator';
    sub = typeof craftingActiveSub === 'string' ? craftingActiveSub : document.querySelector('#pageCrafting [data-csub].active')?.dataset.csub || getSaved('crafting') || '';
    if (sub === 'vaal') sub = '';
  } else if (tab === 'leagues') {
    const openCard = typeof getOpenLeagueCard === 'function' ? getOpenLeagueCard() : null;
    if (openCard && openCard.cardId) {
      sub = openCard.innerTab && openCard.innerTab !== openCard.cardId
        ? `${openCard.cardId}/${openCard.innerTab}`
        : openCard.cardId;
    } else {
      sub = document.querySelector('#lgSubtabs [data-lgsub].active')?.dataset.lgsub || getSaved('leagues') || '';
      if (sub === 'all') sub = '';
    }
  } else if (tab === 'difficulty') {
    sub = typeof dcActiveSubtab === 'string' ? dcActiveSubtab : getSaved('difficulty') || '';
    if (sub === 'base' || sub === 'monsters' || sub === 'private_league') sub = '';
  } else if (tab === 'campaign' && view === 'qol') {
    if (typeof v14Deposit !== 'undefined' && v14Deposit.route) return 'campaign/deposit';
    if (typeof isV14LimitsRouteActive === 'function' && isV14LimitsRouteActive()) return 'campaign/limits';
  } else if (tab === 'campaign' && view === 'campaign') {
    if (typeof isV14ProgressionRouteActive === 'function' && isV14ProgressionRouteActive()) return 'campaign/progression';
    sub = document.querySelector('#pageCampaign .bs-subtab.active')?.dataset.sub || getSaved('campaign') || '';
    if (sub === 'fast') return 'campaign/fastcampaign';
    if (sub === 'campaign') sub = '';
  } else if (tab === 'challenges') {
    sub = typeof chSubTab === 'string' ? chSubTab : (getSaved('challenges') || '');
    if (sub === 'ladder') sub = '';
  } else if (tab === 'access') {
    sub = typeof accessSub === 'string' ? accessSub : document.querySelector('[data-asub].active')?.dataset.asub || getSaved('access') || '';
    if (sub === 'firewall') sub = '';
  } else if (tab === 'core') {
    sub = document.querySelector('#panelCore [data-core].active')?.dataset.core || getSaved('core') || '';
    if (sub === 'check') sub = '';
  } else if (tab === 'console') {
    sub = document.querySelector('#conSubtabs [data-consub].active')?.dataset.consub || getSaved('console') || '';
    if (sub === 'console') sub = '';
  }
  const path = studioRoutes.pathFor(view);
  return sub ? path + '/' + sub : path;
}

function computeAdminCanonicalHash() {
  return studioRoutes.canonical(computeAdminPath());
}

function syncAdminUrl(replace = false, canonical = false) {
  const path = computeAdminPath();
  paintAdminRoute(path);
  const hash = studioRoutes.canonical(path);
  bsStorage.set(ADMIN_TAB_KEY, studioRoutes.page(path));
  bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'route', hash);
  bsStorage.writeUrlHash(hash, replace, canonical);
}

function openAdminRoute(path, history = false) {
  const route = resolveAdminRoute('#' + path.replace(/^#/, ''));
  adminHistoryNavigating = true;
  try {
    restoreAdminSubtabs(route);
    activateResolvedRoute(route);
    if (!history && route.tab === 'trees' && !route.v14 && adminTree) {
      bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'trees', adminTree);
    }
    syncAdminUrl(history, true);
  } finally {
    adminHistoryNavigating = false;
  }
}

function activateResolvedRoute(route) {
  switchTab(route.tab, route.view, {
    tree: route.sub, v14: route.v14, legacyFocus: route.legacyFocus,
    progressionRoute: !!route.progressionRoute, limitsRoute: !!route.limitsRoute,
    fastRoute: !!route.fastRoute,
    depositRoute: !!route.depositRoute, recombinator: !!route.recombinator,
    campaignSub: route.view === 'campaign' ? route.sub || 'campaign' : '',
    skipPersist: true, fromHistory: true, force: true,
  });
}

function wireAdminRoutes() {
  document.querySelectorAll('#studioHeader .tab').forEach(btn => {
    btn.onclick = () => {
      // Preserve the open league card when returning from a linked editor.
      if (btn.dataset.tab === 'leagues') switchTab('leagues');
      else openAdminRoute(btn.dataset.tab);
    };
  });
  document.querySelectorAll('[data-route]').forEach(btn => {
    const panel = $(btn.getAttribute('aria-controls'));
    if (panel && !panel.hasAttribute('role')) panel.setAttribute('role', 'tabpanel');
    btn.onclick = () => openAdminRoute(studioRoutes.canonical(btn.dataset.route));
  });
  document.querySelectorAll('#studioHeader .tabs, .route-nav > nav, nav[data-branch]').forEach(row => {
    row.onkeydown = event => {
      const buttons = [...row.querySelectorAll('button')];
      const index = buttons.indexOf(event.target);
      if (index < 0) return;
      const vertical = row.getAttribute('aria-orientation') === 'vertical';
      const next = { ArrowRight: index + 1, ArrowLeft: index - 1, Home: 0, End: buttons.length - 1,
        ...(vertical ? { ArrowDown: index + 1, ArrowUp: index - 1 } : {}) }[event.key];
      if (next !== undefined) {
        event.preventDefault();
        const target = buttons[(next + buttons.length) % buttons.length];
        target.focus({ preventScroll: true });
        target.click();
        if (vertical) target.scrollIntoView({ block: 'nearest', behavior: 'instant' });
      } else if (event.key === 'Escape') {
        if (!globalThis.bsAdmin?.focusRail()) document.querySelector('#studioHeader .tab.active')?.focus({ preventScroll: true });
      }
    };
  });
}

function activateAdminRouteAfterAuth() {
  if (adminRouteActivated) return;
  adminRouteActivated = true;
  const route = initialAdminRoute || resolveAdminRoute();
  loadGems();
  if (!(route.tab === 'gems' && route.view === 'awakened')) loadPresetsForScope('gems');
  activateResolvedRoute(route);
  syncAdminUrl(true, route.fromUrl);
  if (route.tab === 'challenges' && typeof chSubTab === 'string' && ['stats', 'builds', 'ladder', 'dropfeed', 'deathrecap', 'spectres'].includes(chSubTab) && typeof renderChallenges === 'function') {
    renderChallenges();
  }
}

const CLIENT_TOOLTIP_NOTICE_KEY = 'bs_client_notice_collapsed';
const CLIENT_TOOLTIP_NOTICE_TABS = new Set(['gems', 'uniques', 'idols', 'loot', 'gamba', 'trees', 'crafting', 'leagues', 'difficulty', 'campaign']);

function syncClientTooltipNotice(activeTab) {
  const bar = $('bsClientTooltipNotice');
  const hdrBtn = $('btnHeaderClientNotice');
  if (!bar) return;
  const tab = activeTab || adminDomain;
  const visible = CLIENT_TOOLTIP_NOTICE_TABS.has(tab);
  const collapsed = typeof bsStorage !== 'undefined' && bsStorage.get(CLIENT_TOOLTIP_NOTICE_KEY) === '1';
  const showBar = visible && !collapsed;
  bar.classList.toggle('hidden', !showBar);
  bar.classList.toggle('is-collapsed', collapsed);
  const t = T();
  const txt = $('bsClientTooltipNoticeText');
  const btn = $('btnToggleClientTooltipNotice');
  if (txt) txt.textContent = t.clientTooltipNotice;
  if (btn) {
    btn.textContent = t.clientTooltipHide;
    btn.setAttribute('aria-expanded', String(showBar));
  }
  if (hdrBtn) {
    const showHdrBtn = visible && collapsed;
    hdrBtn.classList.toggle('hidden', !showHdrBtn);
    hdrBtn.title = t.clientTooltipShow;
    hdrBtn.setAttribute('aria-label', t.clientTooltipShow);
    hdrBtn.setAttribute('aria-expanded', String(showBar));
  }
  if (document.documentElement?.style?.setProperty) {
    const h = showBar && typeof bar.getBoundingClientRect === 'function'
      ? Math.ceil(bar.getBoundingClientRect().height) + 10
      : 0;
    document.documentElement.style.setProperty('--bs-notice-h', `${h}px`);
  }
}

let adminRouteGeneration = 0;
function switchTab(tab, requestedView, opts = {}) {
  adminRouteGeneration++;
  closeAllPresetPopovers();
  if (tab === 'campaign' && requestedView === 'paragon') {
    tab = 'idols';
    requestedView = 'paragon';
  } else if (tab === 'fastcampaign') {
    tab = 'campaign';
    requestedView = 'campaign';
    opts = { ...opts, campaignSub: 'fast' };
  } else if (tab === 'skipcampaign') {
    tab = 'campaign';
    requestedView = 'campaign';
    opts = { ...opts, campaignSub: 'skip' };
  } else if (tab === 'campaign' && requestedView === 'fastcampaign') {
    requestedView = 'campaign';
    opts = { ...opts, campaignSub: 'fast' };
  } else if (tab === 'campaign' && requestedView === 'skipcampaign') {
    requestedView = 'campaign';
    opts = { ...opts, campaignSub: 'skip' };
  }
  const previous = studioNav.currentView();
  const pages = [...document.querySelectorAll('[data-domain]')];
  const page = pages.find(p => p.dataset.domain === tab);
  if (!page) return;
  const v14Entry = (opts.v14 && typeof BS14 !== 'undefined' && typeof BS14.get === 'function')
    ? BS14.get(tab, opts.v14)
    : null;
  const prevV14 = (typeof BS14 !== 'undefined' && typeof BS14.currentEntry === 'function')
    ? BS14.currentEntry()
    : null;
  const samePage = !!previous && !page.classList.contains('hidden') && !prevV14 && !v14Entry;
  if (previous && !samePage) studioNav.positions.set(previous, window.bsViewport?.scrollTop ?? window.scrollY);
  if (!v14Entry && prevV14 && typeof BS14 !== 'undefined' && typeof BS14.leave === 'function') {
    BS14.leave({ history: false, clearSaved: !opts.skipPersist && prevV14.tab === tab, notifyNav: false });
  }
  syncClientTooltipNotice(tab);
  const validRequested = requestedView && page.querySelector(`[data-view="${CSS.escape(requestedView)}"]`) ? requestedView : '';
  const view = validRequested || page.querySelector('[data-view]:not(.hidden)')?.dataset.view || page.querySelector('[data-view]')?.dataset.view || tab;
  showAdminPage(tab, view, v14Entry);
  if (tab === 'trees') {
    const tree = opts.tree || (!opts.fromHistory && bsStorage.getSubtab(ADMIN_SUBTABS_KEY, 'trees'));
    adminTree = ['atlas', 'breach'].includes(tree) ? tree : 'character';
  }
  recombinatorActive = !!opts.recombinator;
  if (tab === 'crafting' && !v14Entry && typeof window.v14Recombinator?.setMode === 'function') {
    window.v14Recombinator.setMode(recombinatorActive);
  }
  if (typeof v14Deposit !== 'undefined') {
    if (v14Deposit.route && view === 'qol' && !opts.depositRoute) v14Deposit.leave();
    v14Deposit.route = view === 'qol' && !!opts.depositRoute;
    if (view !== 'qol') v14Deposit.leave();
  }
  if (previous === 'leagues' && view !== 'leagues') {
    if (typeof leaveActiveHubV14 === 'function') leaveActiveHubV14();
    if (typeof leaguesHubMirrors !== 'undefined') leaguesHubMirrors.unmountEmbeddedBreachTree();
  }
  if (tab !== 'challenges' || v14Entry) {
    if (typeof closeAdminLadderInspector === 'function') closeAdminLadderInspector(false);
    if (typeof stopDropFeedAdminPolling === 'function') stopDropFeedAdminPolling();
    if (typeof stopDeathRecapAdminPolling === 'function') stopDeathRecapAdminPolling();
  }
  if (v14Entry) {
    BS14.select(tab, v14Entry.key, { history: false, persist: false, skipEnter: true });
    paintAdminRoute(computeAdminPath());
    if (!opts.skipPersist && typeof bsStorage !== 'undefined') {
      bsStorage.set(ADMIN_TAB_KEY, tab);
      if (page.querySelector('[data-view]')) bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'view:' + tab, view);
      bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'v14:' + tab, v14Entry.key);
    }
    if (adminRouteActivated && !opts.fromHistory && !adminHistoryNavigating) {
      syncAdminUrl(false);
    }
    const nextSignal = bsView(v14Entry.id, true);
    studioSignal = nextSignal;
    loadingViews.clear();
    studioNav.positions.set(v14Entry.id, 0);
    studioNav.activate(v14Entry.id, previous, true);
    BS14.enter(v14Entry.id, nextSignal, { focus: !!opts.focusV14 });
    paintAdminRoute(computeAdminPath());
    return;
  }
  if (typeof BS14 !== 'undefined' && typeof BS14.leave === 'function') {
    if (!opts.skipPersist && typeof bsStorage !== 'undefined' && bsStorage.getSubtab(ADMIN_SUBTABS_KEY, 'v14:' + tab)) {
      bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'v14:' + tab, '');
    }
  }
  // Resolve a direct jump before starting any requests for the previous subtab.
  if (tab === 'console' && opts.consoleSub) switchConsoleSub(opts.consoleSub, { skipLoad: true });
  if (tab === 'campaign' && view === 'campaign' && opts.campaignSub && typeof switchDifficultySubtab === 'function') {
    switchDifficultySubtab(opts.campaignSub, !opts.skipPersist);
  }
  if (typeof setV14ProgressionRouteActive === 'function') {
    setV14ProgressionRouteActive(tab === 'campaign' && view === 'campaign' && !!opts.progressionRoute);
  }
  if (typeof setV14LimitsRouteActive === 'function') {
    setV14LimitsRouteActive(tab === 'campaign' && view === 'qol' && !!opts.limitsRoute);
  }
  if (!opts.skipPersist && typeof bsStorage !== 'undefined') {
    bsStorage.set(ADMIN_TAB_KEY, tab);
    if (page.querySelector('[data-view]')) bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'view:' + tab, view);
  }
  if (adminRouteActivated && !opts.fromHistory && !adminHistoryNavigating) {
    syncAdminUrl(false);
  }
  const nextSignal = bsView(view === 'console' ? conActiveSub : view);
  if (studioSignal !== nextSignal) {
    studioSignal = nextSignal;
    loadingViews.clear();
  } else if (samePage && !opts.force && ((tab === 'console' && conActiveSub === 'builder') || tab === 'core' || (tab === 'trees' && !opts.tree && !opts.target) || view === 'filter')) {
    return;
  }
  const resetGroupScroll = !!validRequested || ['gems', 'idols', 'loot', 'campaign'].includes(tab);
  if (resetGroupScroll) studioNav.positions.set(view, 0);
  studioNav.activate(view, previous, resetGroupScroll);
  tab = view;
  if (tab === 'loot' || tab === 'leagues') window.bsTargeted?.activate();
  window.bsFeatures?.activate(tab);
  window.bsPolish?.activate(tab);
  if (tab === 'gems' || tab === 'awakened') {
    if (typeof syncGemsStickyTop === 'function') syncGemsStickyTop();
  }
  if (tab === 'awakened' && !awkData) loadView(tab, loadAwakened, 'gems');
  if (tab === 'paragon') {
    if (!difficultyLoaded) loadView('difficulty', loadDifficulty, null);
    if (!presetsByScope.campaign) loadPresetsForScope('campaign');
  }

  if (tab === 'uniques') {
    if (typeof syncUniquesStickyTop === 'function') syncUniquesStickyTop();
    if (!uniquesLoaded) loadView(tab, loadUniques);
    else refreshUniqueDrop();
  }
  if (tab === 'affliction') loadView(tab, loadAffliction);
  if (tab === 'cadiro') loadView(tab, loadCadiroFated);
  if (tab === 'mirage') loadView(tab, loadMirageRestored);
  if (tab === 'idols' && !idolsLoaded) loadView(tab, loadIdols);
  if (tab === 'loot' && !lootLoaded) loadView(tab, loadLoot);
  else if (tab === 'loot' && lootActiveSub === 'bosses') bossEditor.load();
  else if (tab === 'loot') fetchLootCatalog();
  if (tab === 'exciting' && !excitingLoaded) loadView(tab, loadExciting);
  if (tab === 'filter') filterStudio($('panelLootFilter'), lang, apiRequest, studioSignal);
  if (tab === 'lootgenerator') {
    lootGenerator.update();
    if (typeof ensureLootUniqueArtMap === 'function') {
      const signal = studioSignal;
      ensureLootUniqueArtMap().then(() => { if (!signal.aborted) lootGenerator.rerenderRows?.(); });
    }
  }
  if (tab === 'gamba') {
    if (!gambaLoaded) loadView(tab, loadGamba);
    else if (prevV14 || gambaSubTab === 'faustus') {
      if (gambaSubTab === 'faustus') {
        if (typeof ensureFaustusExchangeLoaded === 'function') ensureFaustusExchangeLoaded();
      } else if (typeof loadGambaCatalog === 'function') {
        loadGambaCatalog(gambaSubTab);
      }
    }
  }
  if (tab === 'cosmetics' && typeof cosmeticsLoaded !== 'undefined' && !cosmeticsLoaded) loadView(tab, loadCosmetics);
  if (tab === 'crafting' && typeof craftingLoaded !== 'undefined' && !craftingLoaded) loadView(tab, loadCrafting);
  if (tab === 'leagues') {
    if (typeof leaguesLoaded !== 'undefined' && !leaguesLoaded) loadView(tab, loadLeagues);
    else if (typeof onLeaguesTabShown === 'function') onLeaguesTabShown();
  }
  if (tab === 'qol') {
    if (typeof qolConvenienceLoaded !== 'undefined' && !qolConvenienceLoaded)
      loadView('qol', loadQolConvenience, null);
    if (!lootLoaded) loadView('loot', loadLoot, null);
    if (typeof v14Deposit !== 'undefined') v14Deposit.enter();
    if (typeof loadV14Limits === 'function') {
      loadView('v1421', () => loadV14Limits({ keepDraft: typeof isV14LimitsDirty === 'function' && isV14LimitsDirty() }), null);
    }
    if (opts.legacyFocus) {
      requestAnimationFrame(() => {
        const target = document.querySelector(opts.legacyFocus);
        if (target && target.offsetParent !== null) {
          if (!opts.progressionRoute && !opts.fastRoute) target.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
          if (target.matches?.('h2[tabindex]')) {
            try { target.focus({ preventScroll: true }); } catch {}
          }
        }
      });
    }
  }
  if (tab === 'difficulty' || tab === 'campaign') {
    if (!difficultyLoaded) loadView('difficulty', loadDifficulty, null);
    if (!presetsByScope[tab]) loadPresetsForScope(tab);
  }
  if (tab === 'campaign') {
    window.bsCharacters?.openRoster(studioSignal);
    if (opts.progressionRoute && globalThis.bsTreePoints) loadView('treePoints', () => bsTreePoints.load(), null);
    loadView('fastcampaign', () => loadFastCampaign(false), presetsByScope.fastcampaign ? null : 'fastcampaign');
    if (!skipCampaignLoaded) loadView('skipcampaign', loadSkipCampaign, 'skipcampaign');
    else if (!presetsByScope.skipcampaign) loadPresetsForScope('skipcampaign');
    if (typeof loadV14Progression === 'function') {
      loadView('v1404', () => loadV14Progression({ keepDraft: typeof isV14ProgressionDirty === 'function' && isV14ProgressionDirty() }), null);
    }
    if (opts.legacyFocus) {
      requestAnimationFrame(() => {
        const target = document.querySelector(opts.legacyFocus);
        if (target && target.offsetParent !== null) {
          if (!opts.progressionRoute && !opts.fastRoute) target.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
          if (target.matches?.('h2[tabindex]')) {
            try { target.focus({ preventScroll: true }); } catch {}
          }
        }
      });
    }
  }
  if (tab === 'challenges') {
    if (typeof challengesLoaded !== 'undefined' && !challengesLoaded) loadView(tab, () => Promise.all([loadChallenges(), loadPresetsForScope('ladder')]));
    if (typeof chSubTab === 'string' && ['dropfeed', 'deathrecap', 'spectres'].includes(chSubTab) && typeof renderChallenges === 'function') renderChallenges();
  }
  if (tab === 'access' && typeof loadAccess === 'function') {
    if (typeof accessSub === 'string' && accessSub === 'stash') window.bsSandbox?.open(studioSignal);
    if (!accessLoaded) loadAccess();
    else if (typeof loadRevisions === 'function') loadRevisions();
    if (typeof chatHubLoaded !== 'undefined' && !chatHubLoaded) loadChatHub();
  }
  if (tab === 'trees') {
    if (!samePage || opts.target || opts.tree) {
      studioSignal = bsView('trees', !samePage || !!opts.target);
    }
    mountAdminTrees(adminTree, opts.target, !opts.skipPersist);
    paintAdminRoute(computeAdminPath());
  }
  if (tab === 'laborb') loadView(tab, loadLabEnchantOrb, null);
  if (tab === 'core') corePanel($('panelCore'), lang, adminCoreRequest, studioSignal);
  if (tab === 'console' && typeof loadConsole === 'function') loadConsole();
}

function validNumbers(inputs, report = true, optional = () => false) {
  for (const input of inputs) {
    if (optional(input) && input.value === '' && !input.validity.badInput) continue;
    const n = input.valueAsNumber;
    if (Number.isFinite(n) && (!input.min || n >= Number(input.min)) && (!input.max || n <= Number(input.max))
        && (input.step !== '1' || Number.isInteger(n)) && !input.validity.stepMismatch) continue;
    if (report) {
      const range = input.min + ' … ' + input.max;
      const step = input.step === 'any' ? '' : (lang === 'ru' ? ', шаг ' : ', step ') + (input.step || '1');
      const label = input.closest('.field')?.querySelector('label')?.textContent || input.dataset.stat || input.id;
      toast((label ? label + ' — ' : '') + (lang === 'ru' ? 'Введите число ' : 'Enter a number ') + range + step, 'warn');
      input.closest('details')?.setAttribute('open', '');
      for (let cur = input; cur; cur = cur.parentElement) {
        if (cur.classList?.contains('bs-collapse-body') && cur.classList.contains('hidden')) {
          cur.classList.remove('hidden');
          if (cur.id) document.querySelector(`[data-bs-collapse="${CSS.escape(cur.id)}"]`)?.setAttribute('aria-expanded', 'true');
        }
      }
      input.focus();
    }
    return false;
  }
  return true;
}

// Localized tables can rebuild controls. Keep repeated fields in row order within each key.
function captureFields(id) {
  const controls = () => $(id).querySelectorAll('input, textarea, select');
  const key = el => el.id || JSON.stringify([el.type, el.name, el.dataset]);
  const values = new Map();
  controls().forEach(el => {
    if (el.type === 'file') return;
    const k = key(el);
    if (!values.has(k)) values.set(k, []);
    values.get(k).push({ value: el.value, checked: el.checked });
  });
  return () => controls().forEach(el => {
    const old = values.get(key(el))?.shift();
    if (!old) return;
    if (el.type === 'checkbox' || el.type === 'radio') el.checked = old.checked;
    else if (el.value !== old.value) el.value = old.value;
  });
}

function localizePanel(id, render) {
  const restore = captureFields(id);
  render();
  restore();
}

function applyLang() {
  document.documentElement.lang = lang;
  window.lootCurrencyShares?.(lang);
  window.bsAutomation?.(lang);
  window.bsItemRules?.mount(lang);
  window.bsTargeted?.mount();
  window.bsFeatures?.mount();
  window.bsPolish?.mount();
  const t = T();
  if (adminRouteActivated && studioNav.currentView() === 'filter') {
    studioSignal = bsView('filter', true);
    filterStudio($('panelLootFilter'), lang, apiRequest, studioSignal);
  }
  if (adminRouteActivated && !$('panelTrees').classList.contains('hidden')) {
    studioSignal = bsView('trees', true);
    mountAdminTrees($('panelTrees').querySelector('[data-tree].active')?.dataset.tree);
  }
  $('conSubBtnBuilder').textContent = t.tabBuilder;
  if (adminRouteActivated && studioNav.currentView() === 'console' && conActiveSub === 'builder') {
    studioSignal = bsView('builder', true);
    itemBuilder($('panelBuilder'), lang, studioSignal);
  }
  if (adminRouteActivated && !$('panelCore').classList.contains('hidden')) {
    studioSignal = bsView('core', true);
    corePanel($('panelCore'), lang, adminCoreRequest, studioSignal);
  }
  if (typeof localizeUiPolish === 'function') localizeUiPolish();
  if (typeof bsTheme !== 'undefined' && typeof bsTheme.localize === 'function') bsTheme.localize();
  $('btnCopyPatchHdr').textContent = t.copyPatch;
  $('btnLeagueProfiles').textContent = t.pLeagueBtn;
  if (typeof applyLangGuide === 'function') applyLangGuide();
  syncClientTooltipNotice();
  refreshStudioChanges();
  ['gems', 'uniques', 'idols', 'affliction', 'cadiro', 'mirage', 'loot', 'exciting', 'gamba', 'cosmetics', 'crafting', 'leagues', 'difficulty', 'campaign', 'skipcampaign', 'fastcampaign', 'challenges', 'ladder'].forEach(renderPresetBarForScope);
  applyLangGems();
  localizePanel('panelUniques', applyLangUniques);
  localizePanel('panelIdols', applyLangIdols);
  if (typeof applyLangLoot === 'function') applyLangLoot();
  if (typeof applyLangExciting === 'function') localizePanel('panelExciting', applyLangExciting);
  if (typeof applyLangGamba === 'function') applyLangGamba();
  if (typeof applyLangCosmetics === 'function') localizePanel('panelCosmetics', applyLangCosmetics);
  if (typeof applyLangCrafting === 'function') localizePanel('panelCrafting', applyLangCrafting);
  if (typeof applyLangLeagues === 'function') localizePanel('panelLeagues', applyLangLeagues);
  if (typeof applyLangDifficulty === 'function') {
    localizePanel('panelDifficulty', () => localizePanel('panelCampaign', () => localizePanel('panelParagon', applyLangDifficulty)));
    if (difficultyLoaded) { syncDifficultyHints(); renderParagonPreview(); }
  }
  if (typeof applyLangQolConvenience === 'function') localizePanel('qolConvenienceCard', applyLangQolConvenience);
  if (typeof applyLangV14Limits === 'function') applyLangV14Limits();
  if (typeof applyLangChatHub === 'function') applyLangChatHub();
  lootGenerator.localize();
  applyLangFastCampaign();
  if (typeof applyLangV14Progression === 'function') applyLangV14Progression();
  globalThis.bsTreePoints?.localize();
  applyLangAffliction();
  applyLangLabEnchantOrb();
  if (typeof applyLangCadiro === 'function') applyLangCadiro();
  if (typeof applyLangMirage === 'function') applyLangMirage();

  if (typeof applyLangSkipCampaign === 'function') localizePanel('panelSkipCampaign', applyLangSkipCampaign);
  if (typeof applyLangChallenges === 'function') localizePanel('panelChallenges', applyLangChallenges);
  if (typeof applyLangAccess === 'function') localizePanel('panelAccess', applyLangAccess);
  if (typeof applyLangConsole === 'function') applyLangConsole();
  window.bsCharacters?.localize();
  if (typeof BS14 !== 'undefined' && typeof BS14.localize === 'function') BS14.localize();
  studioNav.localize();
  if (!$('presetModal').classList.contains('hidden') && $('presetBarAllModal')) renderLeagueProfilesModal();
  updateHeader(gemModifiedCount, uniqueModifiedCount, $('hdrAwk').classList.contains('ok'));
}

function initApp() {
  try {
    if ('scrollRestoration' in history) try { history.scrollRestoration = 'manual'; } catch {}
    globalThis.bsAdmin?.init();
    studioNav.init();
    $('langBtn').onclick = () => {
      lang = lang === 'ru' ? 'en' : 'ru';
      if (typeof bsStorage !== 'undefined') bsStorage.setLang(lang);
      applyLang();
    };
    $('btnCopyPatchHdr').onclick = copyPatchNotes;
    $('hdrModified').onclick = toggleChangeNavigator;
    if ($('btnToggleClientTooltipNotice')) {
      $('btnToggleClientTooltipNotice').onclick = () => {
        if (typeof bsStorage !== 'undefined') bsStorage.set(CLIENT_TOOLTIP_NOTICE_KEY, '1');
        syncClientTooltipNotice();
      };
    }
    if ($('btnHeaderClientNotice')) {
      $('btnHeaderClientNotice').onclick = () => {
        const isCollapsed = typeof bsStorage !== 'undefined' && bsStorage.get(CLIENT_TOOLTIP_NOTICE_KEY) === '1';
        if (typeof bsStorage !== 'undefined') bsStorage.set(CLIENT_TOOLTIP_NOTICE_KEY, isCollapsed ? '0' : '1');
        syncClientTooltipNotice();
      };
    }
    document.addEventListener('click', e => {
      const wrap = $('hdrModified').closest('.bs-chg-wrap');
      if (wrap && !wrap.contains(e.target) && !$('changeNavPopover').classList.contains('hidden')) closeChangeNavigator();
      if (!e.target.closest('.preset-pop-wrap')) closeAllPresetPopovers();
    });
    document.addEventListener('keydown', e => {
      if (e.key === 'Escape' && !$('changeNavPopover').classList.contains('hidden')) closeChangeNavigator();
      if (e.key === 'Escape' && !$('bsConfirmDialog')?.open && !$('presetModal').classList.contains('hidden')) {
        e.preventDefault();
        closePresetModal();
      }
      if (e.key === 'Escape') {
        const openPop = document.querySelector('.preset-bar.preset-pop-wrap.is-open');
        if (openPop) {
          const trigger = openPop.querySelector('[data-preset-toggle]');
          closeAllPresetPopovers();
          trigger?.focus();
        }
      }
    });
    $('btnLeagueProfiles').onclick = openLeagueProfilesModal;
    $('btnClosePresetModal').onclick = closePresetModal;
    $('presetModal').onclick = e => { if (e.target === $('presetModal')) closePresetModal(); };
    $('presetModal').addEventListener('cancel', e => {
      e.preventDefault();
      if (!$('bsConfirmDialog')?.open) closePresetModal();
    });
    $('presetModal').addEventListener('close', () => {
      // A queued close event from the previous dialog can arrive after a quick reopen.
    if (!$('presetModal').open && !$('presetModal').classList.contains('hidden')) closePresetModal();
    });

    wireGemsEvents();
    wireUniquesEvents();
    wireIdolsEvents();
    if (typeof wireLootEvents === 'function') wireLootEvents();
    if (typeof wireExcitingEvents === 'function') wireExcitingEvents();
    if (typeof wireGambaEvents === 'function') wireGambaEvents();
    if (typeof wireFaustusExchangeEvents === 'function') wireFaustusExchangeEvents();
    if (typeof wireCosmeticsEvents === 'function') wireCosmeticsEvents();
    if (typeof wireCraftingEvents === 'function') wireCraftingEvents();
    if (typeof wireLabEnchantOrbEvents === 'function') wireLabEnchantOrbEvents();
    if (typeof wireLeaguesEvents === 'function') wireLeaguesEvents();
    if (typeof wireDifficultyEvents === 'function') wireDifficultyEvents();
    if (typeof wireQolConvenienceEvents === 'function') wireQolConvenienceEvents();
    if (typeof wireV14LimitsEvents === 'function') wireV14LimitsEvents();
    lootGenerator.wire();
    wireFastCampaignEvents();
    if (typeof wireV14ProgressionEvents === 'function') wireV14ProgressionEvents();
    wireAfflictionEvents();
    if (typeof wireCadiroEvents === 'function') wireCadiroEvents();
    if (typeof wireMirageEvents === 'function') wireMirageEvents();

    if (typeof wireSkipCampaignEvents === 'function') wireSkipCampaignEvents();
    if (typeof wireChallengesEvents === 'function') wireChallengesEvents();
    if (typeof wireAccessEvents === 'function') wireAccessEvents();
    if (typeof wireChatHubEvents === 'function') wireChatHubEvents();
    if (typeof wireConsoleEvents === 'function') wireConsoleEvents();
    if (typeof initGuide === 'function') initGuide();
    wireAdminRoutes();
    initialAdminRoute = resolveAdminRoute();
    preselectAdminRoute(initialAdminRoute);
    applyLang();
    if (typeof syncStudioHeaderHeight === 'function') syncStudioHeaderHeight();
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.onSubtabChange === 'function') {
      let pending = false;
      bsStorage.onSubtabChange(ADMIN_SUBTABS_KEY, (name, value) => {
        if (!adminRouteActivated || adminHistoryNavigating || name === 'route' || name.includes(':')) return;
        if (name === 'trees') adminTree = value;
        if (name === 'crafting') recombinatorActive = false;
        if (pending) return;
        pending = true;
        queueMicrotask(() => {
          pending = false;
          if (!adminHistoryNavigating) syncAdminUrl(false);
        });
      });
    }
    let lastUrl = '';
    const onHistory = () => {
      if (!adminRouteActivated || lastUrl === location.href) return;
      openAdminRoute(location.hash || history.state?.bsHash || 'balance', true);
      lastUrl = location.href;
      setTimeout(() => { lastUrl = ''; }, 0);
    };
    window.addEventListener('popstate', onHistory);
    window.addEventListener('hashchange', onHistory);
  } finally {
    if (typeof bsFinishBoot === 'function') bsFinishBoot();
  }
  if (typeof checkAuthStatus === 'function') {
    checkAuthStatus().then(st => {
      updateAuthUI(st);
      if (st.authorized) activateAdminRouteAfterAuth();
    });
  } else {
    activateAdminRouteAfterAuth();
  }
}
