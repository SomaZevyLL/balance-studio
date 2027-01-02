// ===== LOOT & WEIGHTS TAB =====
let lootLoaded = false;
let lootProcessScope = null;
function renderLootProcessScope() {
  const scope = lootProcessScope?.[lang] || (lang === 'ru' ? 'Все лиги процесса' : 'All leagues in this process');
  $('lootProcessScope').textContent = (lang === 'ru'
    ? 'Системные веса валюты, камней, флаконов и экипировки · '
    : 'System weights for currency, gems, flasks and equipment · ') + scope;
}
let lootConfig = null;
let lootStamp = '';
let lootNeedsRead = false;

function updateLootStamp(data) {
  if (data?.lootStamp) lootStamp = data.lootStamp;
}
function postLootPart(path, payload) {
  return studioSaves.run('btnSaveLoot', 'panelLoot', async () => {
    const headers = { 'Content-Type': 'application/json' };
    if (lootLoaded && lootStamp) headers['X-BS-Loot-Stamp'] = lootStamp;
    const result = await apiRequest(path, { method: 'POST', headers, body: JSON.stringify(payload) });
    if (result.ok) updateLootStamp(result.data);
    else if (!result.status || result.status === 409 || result.status >= 500) lootNeedsRead = true;
    return result;
  });
}
let lootGlobalLimits = {factor: 1000, randomMin: 32, randomMax: 1024, goldMax: 5000000, randomDefault: 256, goldDefault: 50000};
let lootProfileKeys = [
  'normal', 'magic', 'rare', 'unique',
  'map_boss', 'pinnacle_boss', 'uber_boss',
  'rogue_exile', 'essence', 'tormented', 'league'
];
let lootCounts = { currency: 0, card: 0, scarab: 0, unique: 0 };
let lootBaseWeights = { currency: 40, gems: 4, flasks: 8, equipment: 48 };
let lootActiveSub = 'categories';
let lootItemCat = 'currency';
let lootCatalogItems = [];
let lootCatalogTotal = 0;
const lootSearchRequests = latestRequest();
const lootTierRequests = latestRequest();
let lootDangerMods = {};
let lootFsOverrides = {};
let lootTierPreviewData = null;

const LOOT_FS_GROUPS = [
  { key: 'currency', max: 65535 },
  { key: 'divCards', max: 65535 },
  { key: 'fragments', max: 65535 },
  { key: 'mapFragments', max: 65535 },
  { key: 'gold', max: 50000 },
  { key: 'azurite', max: 1000000 }
];

const LOOT_SI_WEIGHT_KEYS = [
  'life', 'energyShield', 'defences', 'elementalRes', 'chaosRes',
  'spellSuppression', 'attributes', 'movementSpeed', 'weaponDps',
  'spellDamage', 'attackCastSpeed', 'crit', 'gemLevels', 'rarity'
];

const LOOT_SI_PRESETS = {
  balanced: {
    life: 10, energyShield: 4, defences: 3, elementalRes: 8, chaosRes: 7,
    spellSuppression: 8, attributes: 3, movementSpeed: 12, weaponDps: 8,
    spellDamage: 6, attackCastSpeed: 8, crit: 6, gemLevels: 25, rarity: 2
  },
  life_attack: {
    life: 12, energyShield: 0, defences: 4, elementalRes: 8, chaosRes: 6,
    spellSuppression: 10, attributes: 4, movementSpeed: 12, weaponDps: 18,
    spellDamage: 0, attackCastSpeed: 12, crit: 10, gemLevels: 6, rarity: 1
  },
  life_caster: {
    life: 12, energyShield: 2, defences: 3, elementalRes: 8, chaosRes: 6,
    spellSuppression: 10, attributes: 3, movementSpeed: 12, weaponDps: 0,
    spellDamage: 16, attackCastSpeed: 12, crit: 9, gemLevels: 30, rarity: 1
  },
  energy_shield: {
    life: 0, energyShield: 18, defences: 1, elementalRes: 8, chaosRes: 10,
    spellSuppression: 4, attributes: 4, movementSpeed: 12, weaponDps: 0,
    spellDamage: 14, attackCastSpeed: 10, crit: 8, gemLevels: 28, rarity: 1
  }
};

const LOOT_UI_I18N = {
  ru: {
    subGlobal: 'Общие множители',
    subMonsters: 'Монстры и сложность',
    subItems: 'Отдельные предметы и источники',
    lGQtyHlp: "Обычные броски с монстров, до бюджета. Ползунок до ×5, числовое поле до ×1 000.",
    lGRarHlp: 'Общий множитель редкости предметов (IIR) для убийств монстров',
    lGGoldHlp: "Золото с монстров. Действуют также IIR, профиль, группа и свойства области.",
    lGMapsHlp: 'Частота выпадения карт Атласа и побочных зон',
    lGAreaIiqHlp: 'Прямой бонус IIQ локации для монстров, сундуков, ларцов, золота и карт',
    lGAreaIirHlp: 'Прямой бонус IIR локации для монстров, сундуков и ларцов',
    lKCurrHlp: 'Вес валюты в базовом пуле (монстры, сундуки и ларцы)',
    lKGemsHlp: 'Вес камней умений и поддержки в базовом пуле',
    lKFlasksHlp: 'Вес флаконов и настоек в базовом пуле (0 = отключить)',
    lKEquipHlp: 'Вес экипировки в базовом пуле (броня, оружие, бижутерия)',
    lIndCurrHlp: 'Независимый множитель валюты для монстров и сундуков (0 = отключить)',
    lIndUniqHlp: 'Случайные уники (монстры и сундуки) без раздувания шмота; 0 = выкл. (эксклюзивы боссов и квесты не трогаются)',
    lIndGemsHlp: 'Независимый множитель камней умений и поддержки (монстры и сундуки)',
    lIndFlasksHlp: 'Обычные и магические флаконы/настойки (не влияет на валюту, шмот и уники)',
    lIndEquipHlp: 'Только обычная, магическая и редкая экипировка (уники и остальной лут не затрагиваются)',
    lIndCardsHlp: 'Независимый ролл гадальных карт в локации и на картах',
    lIndScarabsHlp: 'Независимый ролл скарабеев на картах Атласа',
    lKFRecHlp: 'Сохранение флаконов здоровья, маны и гибридных (55% пула флаконов)',
    lKFUtilHlp: 'Сохранение вспомогательных флаконов (35% пула флаконов)',
    lKFTincHlp: 'Сохранение настоек (10% пула флаконов)',
    flaskSubTitle: 'Подпулы флаконов (сохранение 0–1)',
    flaskSubHelp: 'Отдельно урезает флаконы здоровья/маны, не снижая вспомогательные флаконы и остальной лут.',
    flaskSubNoteBody: 'Сохранение применяется к обычным и магическим флаконам (и настойкам) и не затрагивает уникальные флаконы. 0 = отключить, 1.0 = ваниль.',
    kindsFormulaBody: 'Веса нормируются по сумме (база 40/4/8/48). На редких/уникальных монстрах валюта и камни сохраняют 20% роллов, поэтому снижение Экипировки растит долю Флаконов.',
    indepNoteBody: 'Изменение одного ползунка не влияет на остальные 6 категорий. 0 = отключить, 1.0 = ваниль.',
    shareFmt: (nPct, vPct, rPct) => `Доля ${nPct}% · Редк. ${rPct}%`,
    flaskSubShare: (effPct, subPct) => `${effPct}% дропа · ${subPct}% пула`,
    tierPicksTitle: 'Влияние IIR на тиры дропа',
    tierPicksHelp: '0 = ваниль (IIR не влияет на тир). При 1.0 каждые +100% IIR дают +1 дополнительный ролл с выбором самого редкого результата.',
    tpCurrLbl: 'Валюта (сила IIR)',
    tpCardLbl: 'Гад. карты (сила IIR)',
    tpUniqLbl: 'Уники (сила IIR)',
    acViewCells: 'Дальность видимости лута (кл., 0 = ваниль)',
    tiersFormulaHint: 'Порог базового веса (≤) × Множитель — быстрое усиление редких тиров без ручного перебора',
    tierThreshLbl: 'Порог ≤',
    tierMultLbl: 'Множитель ×',
    itemsN: n => `${n} предм.`,
    tierEmpty: 'Нет подходящих предметов',
    colIiq: 'IIQ',
    colIir: 'IIR',
    colGold: 'Золото',
    colMaps: 'Карты',
    colCards: 'Гад. карты',
    colScarabs: 'Скарабы',
    baseBtn: 'Базовые',
    resetGroupTip: 'Сбросить группу к 1.0',
    editsN: n => `Правок: ${n}`,
    baseVal: v => `База ${v}`,
    resetParam: 'Сбросить',
    thItem: 'Предмет',
    thChance: 'Шанс и доля дропа',
    sortItems: 'Порядок предметов', groupItems: 'Категория предметов', factor: 'Вес', rarityLabel: 'Редкость монстра',
    thControl: 'Вес и управление',
    liveTitle: "Примеры до лимитов, карты и группы",
    liveFormula: "Глобальные × профили × бонус за аффиксы. Без опасных модов и особых встреч.",
    globalFormulaTitle: 'Как работают множители',
    globalFormulaBody: "Q = 0 убирает обычные попытки. Для золота действует отдельный переключатель. Maps = 0 отключает основной бросок карты. У сундуков, таблиц боссов и добавок лиг свои правила. Разные опасные свойства перемножают IIQ и IIR даже при выключенном бонусе за число свойств.",
    globalCmdHint: 'Проверка активных множителей в игре: /bs_loot_info',
    fsTitle: 'Полные стаки при дропе',
    fsHelp: "FullStack увеличивает стопки до проверки правил питомца. Фактически увеличенные стопки пропускают Merge. После промаха применяется обычный порог слияния.",
    fsEnabled: 'Включить полные стаки',
    fsEnabledHelp: 'Пока переключатель выключен, правила ниже сохраняются, но не влияют на дроп.',
    fsOffHint: 'Включите переключатель выше, чтобы применить сохранённые правила полных стаков.',
    fsEmptyOnHint: 'Функция включена, но правила ещё не заданы. Выберите режим для нужной группы ниже (шанс автоматически станет 100%) или добавьте точечное правило.',
    fsStatusDisabledRules: n => `Выкл. · правил: ${n}`,
    fsSave: 'Сохранить стаки',
    fsReset: 'Сбросить стаки',
    quickJumpLbl: 'Быстрый переход:',
    quickJumpStacks: 'Стаки',
    quickJumpMerge: 'Очистка и слияние',
    quickJumpIdentify: 'Опознавание',
    advExceptionsBtn: 'Исключения',
    advWeightsBtn: 'Изменить веса',
    advProfilesBtn: (n, mod) => mod > 0 ? `Поля группы (${n}) · Правок: ${mod}` : `Поля группы (${n})`,
    overRangeBadge: v => `выше шкалы · ×${v}`,
    fsColGroup: 'Группа',
    fsColMode: 'Режим',
    fsColChance: 'Шанс %',
    fsColAmount: 'Размер стака',
    fsModeOff: 'Выкл. / Без изм.',
    fsModeFull: 'Полный стак',
    fsModeFullAz: 'Выкл. / Без изм.',
    fsModeFixed: 'Фиксированный',
    fsModeRandom: 'Случайный (мин–макс)',
    fsChanceOff: 'выкл.',
    fsChanceEvery: 'каждый дроп',
    fsChancePct: n => `шанс ${n}%`,
    fsChanceNa: 'каждый дроп',
    fsMaxStackLbl: 'до MaxStack',
    fsGoldCapLbl: '50 000 (MaxStack)',
    fsAzOffLbl: 'без изменений',
    fsOvTitle: 'Точечные правила по имени предмета',
    fsOvHelp: 'Формат: шанс [full|fixed N|random A-B]. Пример: 50, 100 full, 100 fixed 10, 30 random 5-15, 0 (не менять).',
    fsOvNamePh: 'Имя предмета (напр. Chaos Orb)',
    fsOvRulePh: 'Правило (напр. 100 fixed 10)',
    fsOvAdd: 'Добавить',
    fsOvEmpty: 'Точечных правил нет — действуют настройки групп.',
    fsOvExcluded: 'исключён',
    fsOvBadInput: 'Укажите имя предмета и корректное правило (например: 50, 100 full, 100 fixed 10, 30 random 5-15, 0).',
    fsNote: 'Защиты: золото ограничено табличным MaxStack (1–50 000); все стаки (включая золото) никогда не уменьшаются и не превышают MaxStack. Флаконы, квестовые и нестакаемые предметы игнорируются. Азурит применяется к приросту баланса Delve при сборе осколков.',
    fsSaved: 'Правила полных стаков сохранены!',
    fsResetDone: 'Правила полных стаков сброшены в ваниль.',
    fsResetConfirm: 'Сбросить все правила полных стаков в ваниль?',
    fsGrp_currency: 'Валюта',
    fsGrpHint_currency: 'Сферы, свитки, осколки, сущности, фоссилы, резонаторы, предзнаменования',
    fsGrp_divCards: 'Гадальные карты',
    fsGrpHint_divCards: 'Все стакаемые гадальные карты',
    fsGrp_fragments: 'Фрагменты и скарабеи',
    fsGrpHint_fragments: 'Скарабеи, сферы Delirium, осколки Симулякра/Breach/Legion, эмблемы',
    fsGrp_mapFragments: 'Фрагменты карт и ключи боссов',
    fsGrpHint_mapFragments: 'Vaal, Shaper, Elder, Sirus, Maven, uber-фрагменты, ключи',
    fsGrp_gold: 'Золото',
    fsGrpHint_gold: 'Ограничение 1–50 000 (табличный MaxStack); существующий стек никогда не уменьшается',
    fsGrp_azurite: 'Азурит (Delve)',
    fsGrpHint_azurite: 'Прирост при сборе осколков Delve (fixed с шансом или random min–max)',
    acTitle: 'Очистка и слияние лута',
    acHelp: "Слияние мелкой валюты, проверка и удаление скрытого встроенным фильтром. По умолчанию всё выключено.",
    acSave: 'Сохранить очистку',
    acReset: 'Сбросить очистку',
    acMergeEnabled: 'Слияние мелкой валюты и свитков',
    acMergeHelp: "Порог на тип валюты, игрока и область. При M = 5 стопки 3 + 3 дают 6, остаток ниже порога может пропасть при смене области. Увеличенные FullStack стопки проходят отдельно. Питомец проверяет итоговый размер.",
    acMergeFactor: "Порог слияния (2–20)",
    acMergeMinLvl: 'С уровня зоны (0–100)',
    acMergeScrolls: 'Свитки (Wisdom, Portal)',
    acMergeBasic: 'Базовые орбы и мелкие осколки',
    acDry: 'Dry Run · только журнал, без удаления фильтром',
    acJournal: 'Последние 64 решения Dry Run за сеанс сервера',
    acRefresh: 'Обновить журнал', acEmpty: 'Нет записей', acFail: 'Не удалось прочитать журнал',
    acConfirm: 'Сервер отменит выпадение для всех игроков по встроенному фильтру. Применить удаление с уровнем',
    acReason: { area: 'ниже порога уровня зоны', protected: 'защита', strictness: 'строгость', auto: 'базовое правило', balance: 'веса', error: 'ошибка вычисления', manual: 'правило', custom: 'условие' },
    acAction: { keep: 'Защищён', show: 'Показать', hide: 'Был бы удалён' },
    acDeleteEnabled: "Удалять по встроенному серверному фильтру",
    acDeleteHelp: "Hide отменяет появление предмета для всех до автосбора. Сервер не читает личные файлы, Show-исключения игрока и экспорт Студии. Сначала сохраните Dry Run и проверьте журнал.",
    acStrictness: 'Строгость (S0–S6)',
    acDeleteMinLvl: 'С уровня зоны (0–100)',
    acUseBalance: 'Учитывать изменённые веса дропа',
    acStrictOpt: ['S0 · Показывать всё', 'S1 · Мягкий', 'S2 · Обычный', 'S3 · Строгий', 'S4 · Очень строгий', 'S5 · Убер-строгий', 'S6 · Макс. строгий'],
    acNote: "Даже S6 сохраняет выброшенные игроком предметы, квесты, золото, ключи лабиринта, 6L, уникальные предметы, особые камни, зеркальные, расколотые и синтезированные предметы, Stygian Vise, резонаторы и особые гнёзда. Tabula защищена как уникальная. Обычная Simple Robe подчиняется фильтру. FullStack обходит слияние только при увеличении стопки.",
    acSaved: 'Настройки очистки и слияния лута сохранены!',
    acResetDone: 'Настройки очистки и слияния лута сброшены в ваниль.',
    acResetConfirm: 'Сбросить настройки очистки и слияния лута в ваниль?',
    siTitle: 'Умное опознавание дропа',
    siHelp: 'Сравнивает редкие и магические предметы с экипировкой. Уникальные можно опознавать без порога. Команда /bs_score сравнивает опознанный предмет на курсоре с надетым.',
    siUnique: 'Уникальные без порога', siScore: 'Разрешить /bs_score',
    siClass: 'Класс предмета', siBaseline: 'Оценка надетого предмета', siSim: 'Симулировать 500 редких (ilvl 84)',
    siSimHelp: 'Проверка черновика весов и порога. Выборка одинакова для каждого класса. Симуляция доступна и при выключенном опознавании.',
    siWait: 'Считаем выборку…', siPass: 'Выше порога', siCutoff: 'Порог', siMedian: 'Медиана', siTop: 'Лучшие 5% от', siExamples: 'Лучшие предметы',
    siSave: 'Сохранить опознавание',
    siReset: 'Сбросить опознавание',
    siEnabled: 'Включить умное опознавание',
    siEnabledHelp: 'Сравнивает готовый предмет после всех перероллов с надетым в соответствующий слот (для колец и дуал-вилда — со слабейшим в паре).',
    siMinLvl: 'С уровня зоны (0–100)',
    siMinUpgrade: 'Мин. перевес (%)',
    siRare: 'Редкие (Rare)',
    siMagic: 'Магические (Magic)',
    siEmptySlot: 'Опознавать, если доступный слот пуст (включая Ring3)',
    siThird: 'Третье кольцо', siThirdScore: 'Оценка Ring3', siSlots: ['Недоступно', 'Пусто', 'Надето'],
    siEmptyPass: 'Пустой Ring3 · без порога', siEmptySkip: 'Пустой Ring3 · пропустить',
    siCompareUnique: 'Сравнивать с надетыми униками',
    siPresetsLbl: 'Профиль весов:',
    siPreset_balanced: 'Сбалансированный',
    siPreset_life_attack: 'Жизнь + Атака',
    siPreset_life_caster: 'Жизнь + Чары',
    siPreset_energy_shield: 'Энергощит',
    siWeightsTitle: 'Веса статов (0–100)',
    siWeightsHelp: '0 — игнорировать стат. Пресет только заполняет поля, любой вес можно поправить вручную.',
    siW_life: 'Здоровье',
    siW_energyShield: 'Энергощит',
    siW_defences: 'Броня / Укл.',
    siW_elementalRes: 'Стих. рез.',
    siW_chaosRes: 'Рез. хаоса',
    siW_spellSuppression: 'Подавл. чар',
    siW_attributes: 'Атрибуты',
    siW_movementSpeed: 'Скор. бега',
    siW_weaponDps: 'Урон оружия',
    siW_spellDamage: 'Урон чар / стих.',
    siW_attackCastSpeed: 'Скор. ат./каста',
    siW_crit: 'Крит',
    siW_gemLevels: '+ур. камней',
    siW_rarity: 'Редкость (IIR)',
    siNote: 'Меняется только флаг опознавания. Уровень зоны, блокировки лута и очистка действуют для всех редкостей. Квестовые, стопочные, осквернённые, отзеркаленные и выброшенные игроком предметы пропускаются. Уникальные эффекты не оцениваются при автоматическом опознавании.',
    siSaved: 'Настройки умного опознавания сохранены!',
    siResetDone: 'Настройки умного опознавания сброшены в ваниль.',
    siResetConfirm: 'Сбросить настройки умного опознавания дропа в ваниль?',
    unsavedRemain: n => `Ещё не сохранено на вкладке «Лут»: ${n}.`
  },
  en: {
    subGlobal: 'Global Multipliers',
    subMonsters: 'Monsters & Difficulty',
    subItems: 'Individual Items & Sources',
    lGQtyHlp: "Ordinary monster rolls before the budget. Slider up to ×5, numeric input up to ×1,000.",
    lGRarHlp: 'Global item rarity (IIR) multiplier for monster kills',
    lGGoldHlp: "Monster gold. IIR, profiles, party and area modifiers also apply.",
    lGMapsHlp: 'Drop rate of Atlas and side-area maps',
    lGAreaIiqHlp: 'Flat Area IIQ% bonus for monsters, chests, strongboxes, gold & maps',
    lGAreaIirHlp: 'Flat Area IIR% bonus for monsters, chests & strongboxes',
    lKCurrHlp: 'Currency weight in the base pool (monsters, chests & strongboxes)',
    lKGemsHlp: 'Skill & support gem weight in the base pool',
    lKFlasksHlp: 'Flask & tincture weight in the base pool (0 = off)',
    lKEquipHlp: 'Equipment weight in the base pool (armour, weapons & jewellery)',
    lIndCurrHlp: 'Independent currency multiplier for monsters & chests (0 = disable)',
    lIndUniqHlp: 'Random uniques (monsters & chests) without inflating gear; 0 = off (boss-exclusive & quest drops untouched)',
    lIndGemsHlp: 'Independent skill & support gem multiplier (monsters & chests)',
    lIndFlasksHlp: 'Non-unique flasks & tinctures only (leaves currency, gear & uniques intact)',
    lIndEquipHlp: 'Normal, magic & rare equipment only (uniques and all other loot stay untouched)',
    lIndCardsHlp: 'Separate divination card drop roll in areas & maps',
    lIndScarabsHlp: 'Separate scarab drop roll in Atlas maps',
    lKFRecHlp: 'Keep rate for Life, Mana & Hybrid flasks (55% of flask pool)',
    lKFUtilHlp: 'Keep rate for Utility flasks (35% of flask pool)',
    lKFTincHlp: 'Keep rate for Tinctures (10% of flask pool)',
    flaskSubTitle: 'Flask Sub-Pools (Keep Rate 0–1)',
    flaskSubHelp: 'Trim Recovery (Life/Mana) flasks separately while keeping Utility flasks and other loot intact.',
    flaskSubNoteBody: 'Keep rate applies to normal and magic flasks (and tinctures) and does not affect unique flasks. 0 = disable, 1.0 = vanilla.',
    kindsFormulaBody: 'Normalized by weight sum (base 40/4/8/48). On Rare & Unique kills Currency & Gems keep 20% of rolls, so lowering Equipment raises Flask share.',
    indepNoteBody: 'Changing one slider never alters the other 6 categories. 0 = disable, 1.0 = vanilla.',
    shareFmt: (nPct, vPct, rPct) => `Share ${nPct}% · Rare ${rPct}%`,
    flaskSubShare: (effPct, subPct) => `${effPct}% drop · ${subPct}% pool`,
    tierPicksTitle: 'IIR Tier Upgrades',
    tierPicksHelp: '0 = vanilla (IIR does not upgrade tiers). At 1.0, each +100% IIR adds +1 extra pick keeping the rarest outcome.',
    tpCurrLbl: 'Currency (IIR scale)',
    tpCardLbl: 'Div Cards (IIR scale)',
    tpUniqLbl: 'Uniques (IIR scale)',
    acViewCells: 'Ground item view radius (cells, 0 = vanilla)',
    tiersFormulaHint: 'Base weight threshold (≤) × Multiplier — boost rare tiers without editing items one by one',
    tierThreshLbl: 'Threshold ≤',
    tierMultLbl: 'Multiplier ×',
    itemsN: n => `${n} items`,
    tierEmpty: 'No matching items',
    colIiq: 'IIQ',
    colIir: 'IIR',
    colGold: 'Gold',
    colMaps: 'Maps',
    colCards: 'Cards',
    colScarabs: 'Scarabs',
    baseBtn: 'Default',
    resetGroupTip: 'Reset group to 1.0',
    editsN: n => `Edits: ${n}`,
    baseVal: v => `Base ${v}`,
    resetParam: 'Reset',
    thItem: 'Item',
    thChance: 'Drop Chance & Share',
    sortItems: 'Item order', groupItems: 'Item category', factor: 'Weight', rarityLabel: 'Monster rarity',
    thControl: 'Weight & Actions',
    liveTitle: "Examples before caps, map and party modifiers",
    liveFormula: "Global × profiles × affix bonus. Excludes dangerous mods and special encounters.",
    globalFormulaTitle: 'How multipliers stack',
    globalFormulaBody: "Q = 0 stops ordinary rolls. Gold has its own switch. Maps = 0 stops the main map roll. Chests, boss tables and league extras have separate rules. Different dangerous mods multiply IIQ and IIR even when the affix count bonus is off.",
    globalCmdHint: 'Check active multipliers in-game: /bs_loot_info',
    fsTitle: 'Full Stack Drops',
    fsHelp: "FullStack increases stacks before pet rules. Enlarged stacks skip Merge. A missed roll uses the normal merge threshold.",
    fsEnabled: 'Enable full-stack drops',
    fsEnabledHelp: 'While off, rules below are preserved but have zero effect on drops.',
    fsOffHint: 'Turn on the toggle above to apply your saved full-stack rules.',
    fsEmptyOnHint: 'Enabled, but no rules are active yet. Choose a mode for any group below (chance auto-sets to 100%) or add an item override.',
    fsStatusDisabledRules: n => `Off · rules: ${n}`,
    fsSave: 'Save Stacks',
    fsReset: 'Reset Stacks',
    quickJumpLbl: 'Quick jump:',
    quickJumpStacks: 'Stacks',
    quickJumpMerge: 'Cleanup & Merging',
    quickJumpIdentify: 'Smart Identify',
    advExceptionsBtn: 'Exceptions',
    advWeightsBtn: 'Edit weights',
    advProfilesBtn: (n, mod) => mod > 0 ? `Group fields (${n}) · Edits: ${mod}` : `Group fields (${n})`,
    overRangeBadge: v => `above scale · ×${v}`,
    fsColGroup: 'Group',
    fsColMode: 'Mode',
    fsColChance: 'Chance %',
    fsColAmount: 'Stack Size',
    fsModeOff: 'Off / Vanilla',
    fsModeFull: 'Full Stack',
    fsModeFullAz: 'Off / Unchanged',
    fsModeFixed: 'Fixed',
    fsModeRandom: 'Random (min–max)',
    fsChanceOff: 'off',
    fsChanceEvery: 'every drop',
    fsChancePct: n => `${n}% chance`,
    fsChanceNa: 'every drop',
    fsMaxStackLbl: 'up to MaxStack',
    fsGoldCapLbl: '50,000 (MaxStack)',
    fsAzOffLbl: 'unchanged',
    fsOvTitle: 'Per-Item Overrides',
    fsOvHelp: 'Format: chance [full|fixed N|random A-B]. Example: 50, 100 full, 100 fixed 10, 30 random 5-15, 0 (never change).',
    fsOvNamePh: 'Item name (e.g. Chaos Orb)',
    fsOvRulePh: 'Rule (e.g. 100 fixed 10)',
    fsOvAdd: 'Add',
    fsOvEmpty: 'No per-item overrides — group rules apply.',
    fsOvExcluded: 'excluded',
    fsOvBadInput: 'Enter an item name and valid rule (e.g. 50, 100 full, 100 fixed 10, 30 random 5-15, 0).',
    fsNote: 'Safety guards: gold is capped at table MaxStack (1–50,000); no stack (including gold) is ever reduced or pushed above MaxStack. Flasks, quest items, and non-stackables are ignored. Azurite applies to Delve balance gains when shards are collected.',
    fsSaved: 'Full Stack Drops rules saved!',
    fsResetDone: 'Full Stack Drops rules reset to vanilla.',
    fsResetConfirm: 'Reset all Full Stack Drops rules to vanilla?',
    fsGrp_currency: 'Currency',
    fsGrpHint_currency: 'Orbs, scrolls, shards, essences, fossils, resonators, omens',
    fsGrp_divCards: 'Divination Cards',
    fsGrpHint_divCards: 'All stackable divination cards',
    fsGrp_fragments: 'Fragments & Scarabs',
    fsGrpHint_fragments: 'Scarabs, Delirium orbs, Simulacrum/Breach/Legion splinters, emblems',
    fsGrp_mapFragments: 'Map Fragments & Boss Keys',
    fsGrpHint_mapFragments: 'Vaal, Shaper, Elder, Sirus, Maven, uber fragments, keys',
    fsGrp_gold: 'Gold',
    fsGrpHint_gold: 'Clamped to 1–50,000 (table MaxStack); existing gold stacks are never reduced',
    fsGrp_azurite: 'Azurite (Delve)',
    fsGrpHint_azurite: 'Delve shard pickup gain (fixed with chance or random min–max)',
    acTitle: 'Loot Cleanup & Merging',
    acHelp: "Small currency merging, built-in filter checks and removal of hidden drops. All off by default.",
    acSave: 'Save Cleanup',
    acReset: 'Reset Cleanup',
    acMergeEnabled: 'Merge small currency & scrolls',
    acMergeHelp: "Threshold per currency, player and area. With M = 5, stacks of 3 + 3 yield 6. A remainder below the threshold may be lost on area change. Enlarged FullStack drops stay separate. Pet rules use the final size.",
    acMergeFactor: "Merge threshold (2–20)",
    acMergeMinLvl: 'Min area level (0–100)',
    acMergeScrolls: 'Scrolls (Wisdom, Portal)',
    acMergeBasic: 'Basic orbs & low shards',
    acDry: 'Dry Run · log only, no filter deletion',
    acJournal: 'Last 64 Dry Run decisions this server session',
    acRefresh: 'Refresh log', acEmpty: 'No entries', acFail: 'Could not read log',
    acConfirm: 'The built-in server filter will cancel drops for all players. Apply deletion with strictness',
    acReason: { area: 'below area threshold', protected: 'protected', strictness: 'strictness', auto: 'base rule', balance: 'weights', error: 'evaluation error', manual: 'rule', custom: 'condition' },
    acAction: { keep: 'Kept', show: 'Show', hide: 'Would delete' },
    acDeleteEnabled: "Delete via the built-in server filter",
    acDeleteHelp: "Hide prevents spawning for everyone before auto-loot. Personal files, player Show exceptions and Studio exports are ignored. Save Dry Run first, then review the log.",
    acStrictness: 'Strictness (S0–S6)',
    acDeleteMinLvl: 'Min area level (0–100)',
    acUseBalance: 'Use modified drop weights',
    acStrictOpt: ['S0 · Show All', 'S1 · Soft', 'S2 · Regular', 'S3 · Strict', 'S4 · Very Strict', 'S5 · Uber Strict', 'S6 · Max Strict'],
    acNote: "Even S6 keeps player drops, quest items, gold, labyrinth keys, 6-links, uniques, special gems, mirrored, fractured and synthesised items, Stygian Vise, resonators and special sockets. Tabula is protected as a unique. Ordinary Simple Robes follow the filter. Only stacks increased by FullStack bypass merging.",
    acSaved: 'Loot Cleanup & Merging settings saved!',
    acResetDone: 'Loot Cleanup & Merging settings reset to vanilla.',
    acResetConfirm: 'Reset all Loot Cleanup & Merging settings to vanilla?',
    siTitle: 'Smart Drop Identification',
    siHelp: 'Compares rare and magic drops with equipped items. Uniques can be identified without a threshold. Use /bs_score to compare an identified item on your cursor with the equipped slot.',
    siUnique: 'Uniques without a threshold', siScore: 'Enable /bs_score',
    siClass: 'Item class', siBaseline: 'Equipped item score', siSim: 'Simulate 500 rares (ilvl 84)',
    siSimHelp: 'Tests draft weights and the upgrade threshold on a fixed sample per class. Available even when identification is off.',
    siWait: 'Scoring the sample…', siPass: 'Above threshold', siCutoff: 'Threshold', siMedian: 'Median', siTop: 'Top 5% from', siExamples: 'Best items',
    siSave: 'Save Smart ID',
    siReset: 'Reset Smart ID',
    siEnabled: 'Enable smart identification',
    siEnabledHelp: 'Compares the final rolled drop against the equipped slot (for rings and dual-wielding, compares against the weaker item in the pair).',
    siMinLvl: 'Min area level (0–100)',
    siMinUpgrade: 'Min upgrade (%)',
    siRare: 'Rare',
    siMagic: 'Magic',
    siEmptySlot: 'Identify if an available slot is empty (including Ring3)',
    siThird: 'Third ring', siThirdScore: 'Ring3 score', siSlots: ['Unavailable', 'Empty', 'Equipped'],
    siEmptyPass: 'Empty Ring3 · no threshold', siEmptySkip: 'Empty Ring3 · skip',
    siCompareUnique: 'Compare equipped uniques',
    siPresetsLbl: 'Weight preset:',
    siPreset_balanced: 'Balanced',
    siPreset_life_attack: 'Life Attack',
    siPreset_life_caster: 'Life Caster',
    siPreset_energy_shield: 'Energy Shield',
    siWeightsTitle: 'Stat Weights (0–100)',
    siWeightsHelp: '0 ignores a stat. Presets only populate the fields; every weight can be tuned manually.',
    siW_life: 'Life',
    siW_energyShield: 'Energy Shield',
    siW_defences: 'Armour / Evasion',
    siW_elementalRes: 'Elemental Res',
    siW_chaosRes: 'Chaos Res',
    siW_spellSuppression: 'Suppression',
    siW_attributes: 'Attributes',
    siW_movementSpeed: 'Move Speed',
    siW_weaponDps: 'Weapon DPS',
    siW_spellDamage: 'Spell / Ele Dmg',
    siW_attackCastSpeed: 'Atk / Cast Spd',
    siW_crit: 'Crit',
    siW_gemLevels: 'Gem Levels',
    siW_rarity: 'Rarity (IIR)',
    siNote: 'Only the identified flag changes. Area level, loot exclusions and cleanup apply to every rarity. Quest, stackable, corrupted, mirrored and player-dropped items are skipped. Unique effects bypass scoring for automatic identification.',
    siSaved: 'Smart Drop Identification settings saved!',
    siResetDone: 'Smart Drop Identification settings reset to vanilla.',
    siResetConfirm: 'Reset all Smart Drop Identification settings to vanilla?',
    unsavedRemain: n => `Still unsaved in Loot: ${n}.`
  }
};

function LTU() { return LOOT_UI_I18N[lang] || LOOT_UI_I18N.ru; }

const lootSvg = body => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;
const LOOT_SVG = {
  base: lootSvg('<circle cx="12" cy="12" r="8"/><path d="M9 12h6M12 9v6"/>'),
  bosses: lootSvg('<path d="M12 3l3 5 5 1-3.5 4 .5 5-5-2.5L7 18l.5-5L4 9l5-1z"/>'),
  special: lootSvg('<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/>'),
  affix: lootSvg('<polygon points="12 2 19 8 16 20 8 20 5 8"/><path d="M12 2v18M5 8h14"/>'),
  chests: lootSvg('<rect x="3" y="8" width="18" height="12" rx="2"/><path d="M3 12h18M7 8V6a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v2"/><circle cx="12" cy="14" r="1.5"/>'),
  global: lootSvg('<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>'),
  kinds: lootSvg('<rect x="3" y="4" width="7" height="7" rx="1.5"/><rect x="14" y="4" width="7" height="7" rx="1.5"/><rect x="3" y="13" width="7" height="7" rx="1.5"/><rect x="14" y="13" width="7" height="7" rx="1.5"/>'),
  indep: lootSvg('<line x1="4" y1="6" x2="20" y2="6"/><circle cx="9" cy="6" r="2"/><line x1="4" y1="12" x2="20" y2="12"/><circle cx="15" cy="12" r="2"/><line x1="4" y1="18" x2="20" y2="18"/><circle cx="11" cy="18" r="2"/>'),
  flask: lootSvg('<path d="M9 3h6M10 3v5l-4.5 8a2.5 2.5 0 0 0 2.2 3.7h8.6a2.5 2.5 0 0 0 2.2-3.7L14 8V3"/><path d="M7.5 14h9"/>'),
  tiers: lootSvg('<polygon points="12 3 21 8.5 12 14 3 8.5"/><polyline points="3 13.5 12 19 21 13.5"/><polyline points="3 17.5 12 22 21 17.5"/>'),
  currency: lootSvg('<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="3"/>'),
  card: lootSvg('<rect x="6" y="4" width="12" height="16" rx="2"/><path d="M9.5 9h5M9.5 12.5h5M9.5 16h3"/>'),
  scarab: lootSvg('<ellipse cx="12" cy="13" rx="5" ry="6.5"/><path d="M12 6.5V4M8 9l-3-2M16 9l3-2M7 14H4M20 14h-3M8.5 18l-2.5 2M15.5 18l2.5 2"/>'),
  unique: lootSvg('<path d="M12 3l2.6 5.6 6.1.7-4.5 4.2 1.2 6L12 16.5 6.6 19.5l1.2-6L3.3 9.3l6.1-.7z"/>'),
  sim: lootSvg('<polygon points="6 4 20 12 6 20 6 4"/>'),
  info: lootSvg('<circle cx="12" cy="12" r="9"/><path d="M12 16v-4M12 8h.01"/>'),
  stacks: lootSvg('<ellipse cx="12" cy="6" rx="7" ry="3"/><path d="M5 6v6c0 1.7 3.1 3 7 3s7-1.3 7-3V6"/><path d="M5 12v6c0 1.7 3.1 3 7 3s7-1.3 7-3v-6"/>'),
  filter: lootSvg('<polygon points="22 3 2 3 10 12.46 10 19 14 21 14 12.46 22 3"/>'),
  search: lootSvg('<circle cx="11" cy="11" r="7"/><path d="M20 20l-3.5-3.5"/>')
};

const LOOT_CURRENCY_ART = {
  'mirror of kalandra': 'Art/2DItems/Currency/CurrencyDuplicate',
  'mirror shard': 'Art/2DItems/Currency/MirrorShard',
  'divine orb': 'Art/2DItems/Currency/CurrencyModValues',
  'exalted orb': 'Art/2DItems/Currency/CurrencyAddModToRare',
  'chaos orb': 'Art/2DItems/Currency/CurrencyRerollRare',
  'sacred orb': 'Art/2DItems/Currency/SacredOrb',
  'vaal orb': 'Art/2DItems/Currency/CurrencyVaal',
  'regal orb': 'Art/2DItems/Currency/CurrencyUpgradeMagicToRare',
  'orb of alchemy': 'Art/2DItems/Currency/CurrencyUpgradeToRare',
  'orb of scouring': 'Art/2DItems/Currency/CurrencyConvertToNormal',
  'orb of regret': 'Art/2DItems/Currency/CurrencyPassiveSkillRefund',
  'orb of unmaking': 'Art/2DItems/Currency/RegretOrb',
  'orb of annulment': 'Art/2DItems/Currency/AnnullOrb',
  'orb of chance': 'Art/2DItems/Currency/CurrencyUpgradeRandomly',
  'orb of alteration': 'Art/2DItems/Currency/CurrencyRerollMagic',
  'orb of augmentation': 'Art/2DItems/Currency/CurrencyAddModToMagic',
  'orb of transmutation': 'Art/2DItems/Currency/CurrencyUpgradeToMagic',
  'orb of fusing': 'Art/2DItems/Currency/CurrencyRerollSocketLinks',
  'chromatic orb': 'Art/2DItems/Currency/CurrencyRerollSocketColours',
  "jeweller's orb": 'Art/2DItems/Currency/CurrencyRerollSocketNumbers',
  'blessed orb': 'Art/2DItems/Currency/CurrencyImplicitMod',
  "gemcutter's prism": 'Art/2DItems/Currency/CurrencyGemQuality',
  "cartographer's chisel": 'Art/2DItems/Currency/CurrencyMapQuality',
  "glassblower's bauble": 'Art/2DItems/Currency/CurrencyFlaskQuality',
  "blacksmith's whetstone": 'Art/2DItems/Currency/CurrencyWeaponQuality',
  "armourer's scrap": 'Art/2DItems/Currency/CurrencyArmourQuality',
  'scroll of wisdom': 'Art/2DItems/Currency/CurrencyIdentification',
  'portal scroll': 'Art/2DItems/Currency/CurrencyPortal',
  'stacked deck': 'Art/2DItems/Divination/Deck',
  'instilling orb': 'Art/2DItems/Currency/Expedition/FlaskInjector',
  'enkindling orb': 'Art/2DItems/Currency/Expedition/FlaskPlate',
  'orb of binding': 'Art/2DItems/Currency/BindingOrb',
  'orb of horizons': 'Art/2DItems/Currency/HorizonOrb',
  "engineer's orb": 'Art/2DItems/Currency/EngineersOrb',
  'ancient orb': 'Art/2DItems/Currency/AncientOrb',
  "harbinger's orb": 'Art/2DItems/Currency/HarbingerOrb',
  'fracturing orb': 'Art/2DItems/Currency/FracturingOrbCombined',
  "awakener's orb": 'Art/2DItems/Currency/TransferOrb',
  'orb of dominance': 'Art/2DItems/Currency/MavenOrb',
  "hinekora's lock": 'Art/2DItems/Currency/HinekorasLock',
  'gold': 'Art/2DItems/Currency/Ruthless/CoinPileTier2'
};

const LOOT_SCARAB_ART = {
  abyss: 'Art/2DItems/Currency/Scarabs/LesserScarabAbyss',
  ambush: 'Art/2DItems/Currency/Scarabs/LesserScarabStrongboxes',
  anarchy: 'Art/2DItems/Currency/Scarabs/LesserScarabAnarchy',
  bestiary: 'Art/2DItems/Currency/Scarabs/LesserScarabBeasts',
  betrayal: 'Art/2DItems/Currency/Scarabs/LesserScarabBetrayal',
  beyond: 'Art/2DItems/Currency/Scarabs/LesserScarabBeyond',
  blight: 'Art/2DItems/Currency/Scarabs/LesserScarabBlight',
  breach: 'Art/2DItems/Currency/Scarabs/AltLesserScarabBreach',
  cartography: 'Art/2DItems/Currency/Scarabs/GreaterScarabMaps',
  delirium: 'Art/2DItems/Currency/Scarabs/LesserScarabDelirium',
  divination: 'Art/2DItems/Currency/Scarabs/GreaterScarabDivination',
  domination: 'Art/2DItems/Currency/Scarabs/LesserScarabDomination',
  essence: 'Art/2DItems/Currency/Scarabs/LesserScarabEssence',
  expedition: 'Art/2DItems/Currency/Scarabs/LesserScarabExpedition',
  harbinger: 'Art/2DItems/Currency/Scarabs/LesserScarabHarbingers',
  harvest: 'Art/2DItems/Currency/Scarabs/LesserScarabHarvest',
  horned: 'Art/2DItems/Currency/Scarabs/SuperScarab4',
  incursion: 'Art/2DItems/Currency/Scarabs/LesserScarabIncursion',
  influencing: 'Art/2DItems/Currency/Scarabs/GreaterScarabElder',
  kalguuran: 'Art/2DItems/Currency/Scarabs/LesserScarabSettlers',
  legion: 'Art/2DItems/Currency/Scarabs/LesserScarabLegion',
  ritual: 'Art/2DItems/Currency/Scarabs/GreaterScarabRitual',
  sulphite: 'Art/2DItems/Currency/Scarabs/LesserScarabSulphite',
  titanic: 'Art/2DItems/Currency/Scarabs/LesserScarabUnique',
  torment: 'Art/2DItems/Currency/Scarabs/LesserScarabTorment',
  trarthan: 'Art/2DItems/Currency/Scarabs/LesserScarabMercenaries',
  ultimatum: 'Art/2DItems/Currency/Scarabs/LesserScarabUltimatum'
};

let lootUniqueArtMap = null;
let lootUniqueArtPromise = null;

function ensureLootUniqueArtMap() {
  if (lootUniqueArtMap) return Promise.resolve(lootUniqueArtMap);
  if (typeof gambaUniqueArtMap !== 'undefined' && gambaUniqueArtMap instanceof Map && gambaUniqueArtMap.size) {
    lootUniqueArtMap = gambaUniqueArtMap;
    return Promise.resolve(lootUniqueArtMap);
  }
  if (typeof allUniques !== 'undefined' && Array.isArray(allUniques) && allUniques.length) {
    lootUniqueArtMap = new Map();
    for (const u of allUniques) {
      if (u?.name && u?.iconArt) lootUniqueArtMap.set(u.name.toLowerCase(), u.iconArt);
    }
    return Promise.resolve(lootUniqueArtMap);
  }
  if (!lootUniqueArtPromise) {
    lootUniqueArtPromise = apiRequest('/api/uniques').then(res => {
      lootUniqueArtMap = new Map();
      if (res.ok && Array.isArray(res.data?.uniques)) {
        for (const u of res.data.uniques) {
          if (u?.name && u?.iconArt) lootUniqueArtMap.set(u.name.toLowerCase(), u.iconArt);
        }
        if (lootLoaded && lootItemCat === 'unique') renderLootCatalogList();
      }
      return lootUniqueArtMap;
    }).finally(() => {
      lootUniqueArtPromise = null;
    });
  }
  return lootUniqueArtPromise;
}

function lootResolveItemArt(category, name, id) {
  const low = String(name || '').toLowerCase();
  if (category === 'unique') {
    if (lootUniqueArtMap?.has(low)) return lootUniqueArtMap.get(low);
    if (typeof gambaUniqueArtMap !== 'undefined' && gambaUniqueArtMap instanceof Map && gambaUniqueArtMap.has(low)) {
      return gambaUniqueArtMap.get(low);
    }
    return '';
  }
  if (category === 'card') return 'Art/2DItems/Divination/InventoryIcon';
  if (category === 'scarab') {
    const firstWord = low.split(/\s+/)[0];
    if (LOOT_SCARAB_ART[firstWord]) return LOOT_SCARAB_ART[firstWord];
    for (const [k, v] of Object.entries(LOOT_SCARAB_ART)) {
      if (low.includes(k)) return v;
    }
    return 'Art/2DItems/Currency/Scarabs/AltLesserScarabMisc';
  }
  if (category === 'currency' || category === 'gold') {
    if (LOOT_CURRENCY_ART[low]) return LOOT_CURRENCY_ART[low];
    const idStr = String(id || '');
    if (/DeliriumOrb/i.test(idStr) || /delirium orb/i.test(low)) return 'Art/2DItems/Currency/Delirium/DeliriumOrbCurrency';
    if (/Fossil/i.test(idStr) || /fossil/i.test(low)) return 'Art/2DItems/Currency/Delve/LucentFossil';
    if (/Essence/i.test(idStr) || /essence/i.test(low)) return 'Art/2DItems/Currency/Essence/Greed1';
    if (/Splinter/i.test(low)) return 'Art/2DItems/Currency/Breach/BreachShardChaos';
    if (/Catalyst/i.test(low)) return 'Art/2DItems/Currency/Catalysts/TurbulentCatalyst';
    if (/Oil/i.test(low)) return 'Art/2DItems/Currency/Oils/GoldenOil';
    return 'Art/2DItems/Currency/CurrencyRerollRare';
  }
  return '';
}

function lootRowIconHtml(category, item, size = 32) {
  const cat = category === 'unique' ? 'unique' : category === 'card' ? 'card' : category === 'scarab' ? 'scarab' : 'currency';
  const kind = cat === 'card' ? 'cards' : cat === 'unique' ? 'unique' : cat === 'currency' ? 'currency' : 'item';
  const frameCls = cat === 'unique' ? 'is-unique' : 'is-currency';
  const art = lootResolveItemArt(cat, item?.name, item?.id);
  if (!art) {
    const svg = cat === 'scarab' ? LOOT_SVG.scarab : (BS_ICO_SVG[kind] || BS_ICO_SVG.item);
    return `<span class="loot-ico-frame ${frameCls}" aria-hidden="true"><span class="loot-ico-img bs-ico-fallback">${svg}</span></span>`;
  }
  return `<span class="loot-ico-frame ${frameCls}"><img class="loot-ico-img" width="${size}" height="${size}" data-kind="${kind}" loading="lazy" decoding="async" alt="" src="${window.bsSprites.url(art)}" onerror="bsIconFail(this)"></span>`;
}

function injectLootStaticIcons() {
  document.querySelectorAll('#groupLoot [data-loot-ico], #panelQol [data-loot-ico]').forEach(el => {
    const key = el.dataset.lootIco;
    el.innerHTML = LOOT_SVG[key] || LOOT_SVG.global;
  });
}

const PROFILE_GROUPS = [
  { id: 'base', cardId: 'lootCardGrpBase', icon: 'base', titleKey: 'lGrpBase', keys: ['normal', 'magic', 'rare', 'unique'] },
  { id: 'bosses', cardId: 'lootCardGrpBosses', icon: 'bosses', titleKey: 'lGrpBosses', keys: ['map_boss', 'pinnacle_boss', 'uber_boss'] },
  { id: 'special', cardId: 'lootCardGrpSpecial', icon: 'special', titleKey: 'lGrpSpecial', keys: ['rogue_exile', 'essence', 'tormented', 'league'] }
];

const PROFILE_LABEL_MAP = {
  normal: 'pmNormal', magic: 'pmMagic', rare: 'pmRare', unique: 'pmUnique',
  map_boss: 'pmMapBoss', pinnacle_boss: 'pmPinnacle', uber_boss: 'pmUber',
  rogue_exile: 'pmExile', essence: 'pmEssence', tormented: 'pmTorment', league: 'pmLeague'
};

const POPULAR_DANGER_MODS = [
  { pattern: 'SoulEater', ru: 'Пожиратель душ (Soul Eater)', en: 'Soul Eater' },
  { pattern: 'Haste', ru: 'Ускорение (Hasted)', en: 'Hasted' },
  { pattern: 'Crit', ru: 'Критический урон (Crit)', en: 'Crit' },
  { pattern: 'EmpoweredElements', ru: 'Усиление стихий (Empowered Elements)', en: 'Empowered Elements' },
  { pattern: 'ManaSiphoner', ru: 'Похититель маны (Mana Siphoner)', en: 'Mana Siphoner' },
  { pattern: 'Consecrat', ru: 'Освящённая земля (Consecrator)', en: 'Consecrator' },
  { pattern: 'TemporalBubble', ru: 'Временной пузырь (Temporal Bubble)', en: 'Temporal Bubble' },
  { pattern: 'ProximityShield', ru: 'Щит близости (Proximity Shield)', en: 'Proximity Shield' }
];

const lootItemDrafts = new Map();
const lootUniqueDrafts = new Map();
const lootEarlyToggleEdits = new Map();

function applyLangLoot() {
  const t = T();
  const ltu = LTU();
  injectLootStaticIcons();

  $('lblLootTitle').textContent = t.lTitle;
  $('hlpLootIntro').textContent = t.lIntro;
  $('btnSaveLoot').textContent = t.lSave;
  $('btnResetLoot').textContent = t.lReset;
  $('lSubCategories').textContent = ltu.subGlobal;
  $('lSubMonsters').textContent = ltu.subMonsters;
  $('lSubItems').textContent = ltu.subItems;
  bossEditor.localize();

  // Sub 1
  $('lblLootCalcTitle').textContent = ltu.liveTitle;
  $('lblLootCalcFormula').textContent = ltu.liveFormula;
  $('lblLootProfilesTitle').textContent = t.lProfilesTitle;
  $('hlpLootProfiles').textContent = t.lProfilesHlp;
  $('hlpLootGlobalFormula').textContent = ltu.globalFormulaBody;
  $('hlpLootGlobalCmd').textContent = ltu.globalCmdHint;

  $('lblLootAffixTitle').textContent = t.lAffixTitle;
  $('lblLootAffixEnabled').textContent = t.lAffixEnabled;
  $('lblLAffixMin').textContent = t.lAffixMin;
  $('hlpLAffixMin').textContent = t.lAffixMinHlp;
  $('lblLAffixIiq').textContent = t.lAffixIiq;
  $('lblLAffixIir').textContent = t.lAffixIir;
  $('lblLAffixGold').textContent = t.lAffixGold;
  $('lblLAffixCards').textContent = t.lAffixCards;
  $('lblLAffixScarabs').textContent = t.lAffixScarabs;
  $('lblLDangerTitle').textContent = t.lDangerTitle;
  $('hlpLDanger').textContent = t.lDangerHlp;
  $('lDangerPattern').placeholder = t.lDangerPh;
  $('lblLDangerMult').textContent = t.lDangerMultLbl;
  $('lDangerMult').title = t.lDangerMultTip;
  $('btnAddDangerMod').textContent = t.lAddDanger;

  $('lblLootChestsTitle').textContent = t.lChestsTitle;
  $('hlpLootChests').textContent = t.lChestsHlp;

  document.querySelectorAll('#lootAffixParams [data-base-for]').forEach(el => {
    const id = el.dataset.baseFor;
    el.textContent = id === 'lAffixMin' ? ltu.baseVal(0) : ltu.baseVal('0%');
  });
  document.querySelectorAll('#lootAffixParams [data-affix-reset]').forEach(btn => {
    btn.title = ltu.resetParam;
    btn.setAttribute('aria-label', ltu.resetParam);
  });

  // Sub 1 (Global Multipliers & Tiers)
  if ($('btnToggleFsOv')) $('btnToggleFsOv').textContent = ltu.advExceptionsBtn;
  if ($('btnToggleSiWeights')) $('btnToggleSiWeights').textContent = ltu.advWeightsBtn;
  if ($('btnToggleDangerOv')) $('btnToggleDangerOv').textContent = ltu.advExceptionsBtn;
  $('lblLCatGlobalTitle').textContent = t.lCatGlobalTitle;
  $('hlpLCatGlobal').textContent = t.lCatGlobalHlp;
  $('lblLCatKindsTitle').textContent = t.lCatKindsTitle;
  $('hlpLCatKinds').textContent = t.lCatKindsHlp;
  renderLootProcessScope();
  if ($('lblLCatIndepTitle')) $('lblLCatIndepTitle').textContent = t.lCatIndepTitle;
  if ($('hlpLCatIndep')) $('hlpLCatIndep').textContent = t.lCatIndepHlp;
  if ($('hlpLootIndepNote')) $('hlpLootIndepNote').textContent = ltu.indepNoteBody;
  if ($('lblLootFlaskSubTitle')) $('lblLootFlaskSubTitle').textContent = ltu.flaskSubTitle;
  if ($('hlpLootFlaskSub')) $('hlpLootFlaskSub').textContent = ltu.flaskSubHelp;
  if ($('hlpLootFlaskSubNote')) $('hlpLootFlaskSubNote').textContent = ltu.flaskSubNoteBody;
  if ($('hlpLootKindsFormula')) $('hlpLootKindsFormula').textContent = ltu.kindsFormulaBody;
  if ($('lblLootTierPicksTitle')) $('lblLootTierPicksTitle').textContent = ltu.tierPicksTitle;
  if ($('hlpLootTierPicks')) $('hlpLootTierPicks').textContent = ltu.tierPicksHelp;
  if ($('lblLTpCurr')) $('lblLTpCurr').textContent = ltu.tpCurrLbl;
  if ($('lblLTpCard')) $('lblLTpCard').textContent = ltu.tpCardLbl;
  if ($('lblLTpUniq')) $('lblLTpUniq').textContent = ltu.tpUniqLbl;
  if ($('lblLAcViewCells')) $('lblLAcViewCells').textContent = ltu.acViewCells;
  $('lblLTiersTitle').textContent = t.lTiersTitle;
  $('hlpLTiers').textContent = ltu.tiersFormulaHint;
  $('lblLTierRareCurr').textContent = t.lTierRareCurr;
  $('lblLTierRareCard').textContent = t.lTierRareCard;
  $('lblLTierRareScarab').textContent = t.lTierRareScarab;
  $('lblLTierRareUnique').textContent = t.lTierRareUnique;
  document.querySelectorAll('#lootSubCategories [data-tier-lbl="thresh"]').forEach(el => { el.textContent = ltu.tierThreshLbl; });
  document.querySelectorAll('#lootSubCategories [data-tier-lbl="mult"]').forEach(el => { el.textContent = ltu.tierMultLbl; });
  document.querySelectorAll('#lootSubCategories [data-tier-base]').forEach(el => { el.textContent = ltu.baseVal('1×'); });
  ['lTierCurrThresh', 'lTierCardThresh', 'lTierScarabThresh', 'lTierUniqThresh']
    .forEach(id => { $(id).title = t.lTierThreshTip; });
  ['lTierCurrMult', 'lTierCardMult', 'lTierScarabMult', 'lTierUniqMult']
    .forEach(id => { $(id).title = t.lTierMultTip; });
  const tierSliderLabels = {
    lTierCurrMult: t.lTierRareCurr,
    lTierCardMult: t.lTierRareCard,
    lTierScarabMult: t.lTierRareScarab,
    lTierUniqMult: t.lTierRareUnique,
  };
  document.querySelectorAll('#lootSubCategories [data-tier-range]').forEach(el => {
    const lbl = tierSliderLabels[el.dataset.tierRange];
    if (lbl) el.setAttribute('aria-label', lbl);
  });
  document.querySelectorAll('#lootAffixParams [data-affix-range]').forEach(el => {
    const lbl = el.closest('.loot-affix-row, .field, .loot-param-row')?.querySelector('label')?.textContent?.trim();
    if (lbl) el.setAttribute('aria-label', lbl);
  });
  document.querySelectorAll('#lootSubCategories [data-tier-reset]').forEach(btn => {
    btn.title = ltu.resetParam;
    btn.setAttribute('aria-label', ltu.resetParam);
  });

  // Full Stack Drops
  $('lblLootFsTitle').textContent = ltu.fsTitle;
  $('hlpLootFs').textContent = ltu.fsHelp;
  if ($('lblLFsEnabled')) $('lblLFsEnabled').textContent = ltu.fsEnabled;
  if ($('hlpLFsEnabled')) $('hlpLFsEnabled').textContent = ltu.fsEnabledHelp;
  if ($('lootFsMasterWarning')) $('lootFsMasterWarning').textContent = ltu.fsOffHint;
  if ($('lootFsEmptyHint')) $('lootFsEmptyHint').textContent = ltu.fsEmptyOnHint;
  $('btnSaveFullStack').textContent = ltu.fsSave;
  $('btnResetFullStack').textContent = ltu.fsReset;
  $('lblLootFsColGroup').textContent = ltu.fsColGroup;
  $('lblLootFsColMode').textContent = ltu.fsColMode;
  $('lblLootFsColChance').textContent = ltu.fsColChance;
  $('lblLootFsColAmount').textContent = ltu.fsColAmount;
  $('lblLootFsOvTitle').textContent = ltu.fsOvTitle;
  $('hlpLootFsOv').textContent = ltu.fsOvHelp;
  $('lFsOvName').placeholder = ltu.fsOvNamePh;
  $('lFsOvRule').placeholder = ltu.fsOvRulePh;
  $('btnAddFsOv').textContent = ltu.fsOvAdd;
  $('hlpLootFsNote').textContent = ltu.fsNote;
  applyLangFullStackRows();

  // Anti-Clutter
  $('lblLootAcTitle').textContent = ltu.acTitle;
  $('hlpLootAc').textContent = ltu.acHelp;
  $('btnSaveAntiClutter').textContent = ltu.acSave;
  $('btnResetAntiClutter').textContent = ltu.acReset;
  $('lblLAcMergeEnabled').textContent = ltu.acMergeEnabled;
  $('hlpLAcMerge').textContent = ltu.acMergeHelp;
  $('lblLAcMergeFactor').textContent = ltu.acMergeFactor;
  $('lblLAcMergeMinLvl').textContent = ltu.acMergeMinLvl;
  $('lblLAcMergeScrolls').textContent = ltu.acMergeScrolls;
  $('lblLAcMergeBasic').textContent = ltu.acMergeBasic;
  $('lblLAcDryRun').textContent = ltu.acDry;
  $('lblLAcJournal').textContent = ltu.acJournal;
  $('btnLAcJournal').textContent = ltu.acRefresh;
  renderAntiClutterJournal();
  $('hlpLAcDelete').textContent = ltu.acDeleteHelp;
  $('lblLAcStrictness').textContent = ltu.acStrictness;
  $('lblLAcDeleteMinLvl').textContent = ltu.acDeleteMinLvl;
  $('lblLAcUseBalance').textContent = ltu.acUseBalance;
  $('hlpLootAcNote').textContent = ltu.acNote;
  const acSel = $('lAcStrictness');
  if (acSel && Array.isArray(ltu.acStrictOpt)) {
    [...acSel.options].forEach((opt, i) => {
      if (ltu.acStrictOpt[i]) opt.textContent = ltu.acStrictOpt[i];
    });
  }
  updateAntiClutterCardState();
  applyLangSmartIdentify();

  // Sub 3
  $('lblLItemsTitle').textContent = t.lItemsTitle;
  $('hlpLItems').textContent = t.lItemsHlp;
  $('lootItemSearch').placeholder = t.lItemSearchPh;
  $('lblLootOnlyDroppable').textContent = t.lOnlyDroppable;
  $('lblLootOnlyModified').textContent = t.onlyMod;
  $('lblLootShowIds').textContent = t.lShowIds;
  $('lootItemSort').setAttribute('aria-label', ltu.sortItems);
  $('lootItemCatFilters').setAttribute('aria-label', ltu.groupItems);
  $('optSortRare').textContent = t.lSortRare;
  $('optSortCommon').textContent = t.lSortCommon;
  $('optSortAlpha').textContent = t.lSortAlpha;
  $('optSortMod').textContent = t.lSortMod;
  $('lblLootZone').textContent = t.lZone;
  $('lblLootZone').title = t.lZoneHlp;
  renderLootZoneSwitch();

  if (lootLoaded) {
    PROFILE_GROUPS.forEach(grp => {
      const card = $(grp.cardId);
      if (!card) return;
      const h3 = card.querySelector('.loot-card-heading h3');
      if (h3) h3.textContent = t[grp.titleKey];
      const hdrCols = card.querySelectorAll('.loot-prof-hdr span');
      const colLabels = ['', ltu.colIiq, ltu.colIir, ltu.colGold, ltu.colMaps, ltu.colCards, ltu.colScarabs, ''];
      hdrCols.forEach((span, idx) => { if (colLabels[idx] !== undefined) span.textContent = colLabels[idx]; });
      card.querySelectorAll('[data-lp-row]').forEach(row => {
        const key = row.dataset.lpRow;
        const lbl = row.querySelector('.loot-prof-name');
        if (lbl) lbl.textContent = t[PROFILE_LABEL_MAP[key]] || key;
      });
      updateLootProfileGroupHeader(grp.id);
    });
    for (const id of ['lootGlobalGrid', 'lootKindsGrid', 'lootIndepGrid', 'lootFlaskSubGrid', 'lootChestsGrid']) {
      if (!$(id)) continue;
      $(id).querySelectorAll('label[for]').forEach(label => {
        const key = label.htmlFor;
        label.textContent = t[key];
        if (label.hasAttribute('title')) label.title = t[key];
        const helpText = t[key + 'Hlp'] || ltu[key + 'Hlp'] || '';
        const help = $('fld_' + key)?.querySelector('.loot-rule-hint');
        if (help) {
          help.textContent = helpText;
          help.title = helpText;
        }
      });
      $(id).querySelectorAll('.loot-param-base').forEach(b => {
        const baseStr = b.dataset.baseLbl || '1×';
        b.textContent = ltu.baseVal(baseStr);
      });
      $(id).querySelectorAll('.loot-row-reset').forEach(b => {
        b.title = ltu.resetParam;
        b.setAttribute('aria-label', ltu.resetParam);
      });
      $(id).querySelectorAll('[data-lrow-over]').forEach(badge => {
        const inp = $(badge.dataset.lrowOver);
        const rng = $(id).querySelector(`[data-lrange="${CSS.escape(badge.dataset.lrowOver)}"]`);
        const v = Number(inp?.value);
        const max = Number(rng?.max || 5);
        const over = Number.isFinite(v) && v > max + 1e-6;
        badge.hidden = !over;
        badge.textContent = over ? ltu.overRangeBadge(v) : '';
      });
    }
    updateLootCategoryShares();
    renderLootQuickDangerChips();
    renderLootDangerMods();
    renderTierPresets();
    updateTierHighlights();
    renderTierPreview();
    renderLootCalculator();
    updateLootCardBadges();
    renderLootItemCatPills();
    renderLootCatalogList();
  }
}

async function loadLoot() {
  const acceptLoad = studioSaves.read('btnSaveLoot');
  const res = await apiRequest('/api/loot/config');
  if (!acceptLoad()) return false;
  if (!res.ok) return;
  const data = res.data;
  lootConfig = data.config || {};
  updateLootStamp(data);
  lootNeedsRead = false;
  if (data.globalLimits) lootGlobalLimits = data.globalLimits;
  lootProcessScope = data.processScope;
  renderLootProcessScope();
  if (data.profileKeys) lootProfileKeys = data.profileKeys;
  if (data.counts) lootCounts = data.counts;
  if (data.baseWeights) lootBaseWeights = data.baseWeights;
  lootLoaded = true;
  if (lootActiveSub === 'bosses') bossEditor.load();
  fillLootInputs(lootConfig);
  studioNav.baseline('loot');
  if (typeof qolSyncLootSectionsBaseline === 'function') qolSyncLootSectionsBaseline();
  if (lootEarlyToggleEdits.size > 0) {
    for (const [id, checked] of lootEarlyToggleEdits.entries()) {
      const el = $(id);
      if (el) el.checked = checked;
    }
    lootEarlyToggleEdits.clear();
    updateFullStackCardState();
    updateAntiClutterCardState();
    updateSmartIdentifyCardState();
    studioNav.refresh('qol');
  }
  renderLootItemCatPills();
  await Promise.all([fetchLootCatalog(), fetchTierPreview()]);
}

function fillLootBalanceInputs(cfg) {
  const aff = cfg.rareAffixScaling || {};
  $('lAffixEnabled').checked = !!aff.enabled;
  $('lAffixMin').value = aff.minAffixes ?? 0;
  // Convert decimal fractions (0.15) to intuitive percents (15)
  $('lAffixIiq').value = Math.round((aff.iiqPerAffix ?? 0) * 1000) / 10;
  $('lAffixIir').value = Math.round((aff.iirPerAffix ?? 0) * 1000) / 10;
  $('lAffixGold').value = Math.round((aff.goldPerAffix ?? 0) * 1000) / 10;
  $('lAffixCards').value = Math.round((aff.cardsPerAffix ?? 0) * 1000) / 10;
  $('lAffixScarabs').value = Math.round((aff.scarabsPerAffix ?? 0) * 1000) / 10;
  lootDangerMods = { ...(aff.dangerousMods || {}) };

  const tb = cfg.tierBoosts || {};
  $('lTierCurrThresh').value = tb.rareCurrency?.maxBaseWeight ?? 5;
  $('lTierCurrMult').value = tb.rareCurrency?.multiplier ?? 1;
  $('lTierCardThresh').value = tb.rareCards?.maxBaseWeight ?? 100;
  $('lTierCardMult').value = tb.rareCards?.multiplier ?? 1;
  $('lTierScarabThresh').value = tb.rareScarabs?.maxBaseWeight ?? 100;
  $('lTierScarabMult').value = tb.rareScarabs?.multiplier ?? 1;
  $('lTierUniqThresh').value = tb.rareUniques?.maxBaseWeight ?? 0.02;
  $('lTierUniqMult').value = tb.rareUniques?.multiplier ?? 1;
  const tp = cfg.tierPicks || {};
  if ($('lTpCurr')) $('lTpCurr').value = tp.currencyStrength ?? 0;
  if ($('lTpCard')) $('lTpCard').value = tp.cardStrength ?? 0;
  if ($('lTpUniq')) $('lTpUniq').value = tp.uniqueStrength ?? 0;

  renderLootProfiles();
  renderLootQuickDangerChips();
  renderLootDangerMods();
  renderLootChestsGrid();
  renderLootGlobalAndKinds();
  renderTierPresets();
  updateTierHighlights();
  renderLootCalculator();
  updateLootCardBadges();
}

function applyFullStackInputs(fs = {}) {
  lootFsOverrides = { ...(fs.overrides || {}) };
  if ($('lFsEnabled')) $('lFsEnabled').checked = !!fs.enabled;
  renderFullStackGrid(fs);
  renderFullStackOverrides();
}

function fillLootQolInputs(cfg) {
  applyFullStackInputs(cfg.fullStackDrops || {});
  fillAntiClutterInputs(cfg.antiClutter || {});
  fillSmartIdentifyInputs(cfg.smartIdentify || {});
}

function fillLootInputs(cfg) {
  fillLootBalanceInputs(cfg);
  fillLootQolInputs(cfg);
}

function buildLootSliderRowHtml(id, label, help, val, max = 100, sliderMax = 5, opts = {}) {
  const ltu = LTU();
  const minVal = opts.min ?? 0;
  const defVal = opts.def ?? 1;
  const stepVal = opts.step ?? 0.1;
  const inpStep = opts.inpStep ?? 0.001;
  const baseLbl = opts.baseLbl ?? '1×';
  const numVal = Number.isFinite(Number(val)) ? Number(val) : defVal;
  const isMod = Math.abs(numVal - defVal) > 1e-6;
  const isOver = numVal > sliderMax + 1e-6;
  const clamped = Math.max(minVal, Math.min(sliderMax, numVal));
  const shareSlot = opts.shareKey ? `<span class="loot-cat-share" data-cat-share="${esc(opts.shareKey)}"></span>` : '';
  return `<div class="loot-param-row ${isMod ? 'is-modified' : ''}" id="fld_${id}">
    <div class="loot-param-info">
      <div class="loot-param-head">
        <label for="${id}" class="loot-param-lbl" title="${esc(label)}">${esc(label)}</label>
        ${shareSlot}
      </div>
      ${help ? `<div class="loot-rule-hint" title="${esc(help)}">${esc(help)}</div>` : ''}
    </div>
    <div class="loot-param-ctrl loot-param-ctrl-slider">
      <input type="range" class="loot-slider${isOver ? ' is-over-max' : ''}" data-lrange="${id}" min="${minVal}" max="${sliderMax}" step="${stepVal}" value="${clamped}" aria-label="${esc(label)}">
      <input type="number" step="${inpStep}" min="${minVal}" max="${max}" id="${id}" value="${numVal}" data-ldef="${defVal}" class="loot-mult-inp">
      <span class="badge loot-over-range" data-lrow-over="${id}" ${isOver ? '' : 'hidden'}>${isOver ? esc(ltu.overRangeBadge(numVal)) : ''}</span>
      <span class="loot-param-base" data-base-lbl="${esc(baseLbl)}">${esc(ltu.baseVal(baseLbl))}</span>
      <button type="button" class="btn sm loot-row-reset" data-lrow-reset="${id}" data-ldef="${defVal}" title="${esc(ltu.resetParam)}" aria-label="${esc(ltu.resetParam)}" ${isMod ? '' : 'hidden'}>↺</button>
    </div>
  </div>`;
}

function updateLootCategoryShares() {
  const ltu = LTU();
  const num = (id, def = 1) => {
    const v = Number($(id)?.value);
    return Number.isFinite(v) && v >= 0 ? v : def;
  };
  const bw = lootBaseWeights || { currency: 40, gems: 4, flasks: 8, equipment: 48 };
  const cCur = num('lKCurr', 1), cGem = num('lKGems', 1), cFlk = num('lKFlasks', 1), cEq = num('lKEquip', 1);
  const fRec = Math.min(1, num('lKFRec', 1)), fUtil = Math.min(1, num('lKFUtil', 1)), fTinc = Math.min(1, num('lKFTinc', 1));
  const vTot = bw.currency + bw.gems + bw.flasks + bw.equipment;
  const wCur = bw.currency * cCur, wGem = bw.gems * cGem, wFlk = bw.flasks * cFlk, wEq = bw.equipment * cEq;
  const tot = wCur + wGem + wFlk + wEq;
  // Rare/Unique monster effective surviving shares (Currency & Gems have 0.2 noRarityShare; Flasks & Equipment 1.0)
  const rCur = wCur * 0.2, rGem = wGem * 0.2, rFlk = wFlk, rEq = wEq;
  const rTot = rCur + rGem + rFlk + rEq;
  const pct = (a, b) => b > 0 ? ((a / b) * 100).toFixed(1) : '0.0';
  const set = (key, txt, tone = '') => {
    const el = document.querySelector(`[data-cat-share="${key}"]`);
    if (!el) return;
    el.textContent = txt;
    el.className = 'loot-cat-share' + (tone ? ' ' + tone : '');
  };
  const toneOf = (n, v) => n > v + 0.25 ? 'is-up' : (n < v - 0.25 ? 'is-down' : '');
  const nCur = Number(pct(wCur, tot)), vCur = Number(pct(bw.currency, vTot));
  const nGem = Number(pct(wGem, tot)), vGem = Number(pct(bw.gems, vTot));
  const nFlk = Number(pct(wFlk, tot)), vFlk = Number(pct(bw.flasks, vTot));
  const nEq = Number(pct(wEq, tot)), vEq = Number(pct(bw.equipment, vTot));
  set('currency', ltu.shareFmt(nCur.toFixed(1), vCur.toFixed(1), pct(rCur, rTot)), toneOf(nCur, vCur));
  set('gems', ltu.shareFmt(nGem.toFixed(1), vGem.toFixed(1), pct(rGem, rTot)), toneOf(nGem, vGem));
  set('flasks', ltu.shareFmt(nFlk.toFixed(1), vFlk.toFixed(1), pct(rFlk, rTot)), toneOf(nFlk, vFlk));
  set('equipment', ltu.shareFmt(nEq.toFixed(1), vEq.toFixed(1), pct(rEq, rTot)), toneOf(nEq, vEq));
  // Flask sub-pools (55% Recovery, 35% Utility, 10% Tincture)
  const subSum = 55 * fRec + 35 * fUtil + 10 * fTinc;
  set('fRec', ltu.flaskSubShare((nFlk * 0.55 * fRec).toFixed(1), pct(55 * fRec, subSum)), fRec < 1 - 1e-6 ? 'is-down' : '');
  set('fUtil', ltu.flaskSubShare((nFlk * 0.35 * fUtil).toFixed(1), pct(35 * fUtil, subSum)), fUtil < 1 - 1e-6 ? 'is-down' : '');
  set('fTinc', ltu.flaskSubShare((nFlk * 0.10 * fTinc).toFixed(1), pct(10 * fTinc, subSum)), fTinc < 1 - 1e-6 ? 'is-down' : '');
}

function updateLootCardBadges() {
  if (!lootLoaded) return;
  const t = T();
  const ltu = LTU();

  const affixOn = !!$('lAffixEnabled')?.checked;
  const affixCard = $('lootAffixCard');
  if (affixCard) affixCard.classList.toggle('is-off', !affixOn);

  const affixIds = ['lAffixMin', 'lAffixIiq', 'lAffixIir', 'lAffixGold', 'lAffixCards', 'lAffixScarabs'];
  let affixFields = 0;
  affixIds.forEach(id => {
    const inp = $(id);
    const v = Number(inp?.value ?? 0);
    const changed = Number.isFinite(v) && Math.abs(v) > 1e-6;
    if (changed && id !== 'lAffixMin') affixFields++;
    const row = document.querySelector(`[data-affix-row="${id}"]`);
    if (row) row.classList.toggle('is-modified', changed);
    const rng = document.querySelector(`[data-affix-range="${id}"]`);
    if (rng && Number.isFinite(v)) {
      const min = Number(rng.min || 0);
      const max = Number(rng.max || 100);
      rng.value = String(Math.max(min, Math.min(max, v)));
    }
    const rst = document.querySelector(`[data-affix-reset="${id}"]`);
    if (rst) rst.hidden = !changed;
  });

  const dangerCount = Object.keys(lootDangerMods).length;
  const affixEdits = affixFields + dangerCount;
  const affixActive = affixOn || dangerCount > 0;
  const affixBadge = $('lootAffixBadge');
  if (affixBadge) {
    affixBadge.className = `badge ${affixActive ? 'ok' : ''}`;
    affixBadge.textContent = affixActive
      ? (affixEdits > 0 ? t.lStatusActiveN(affixEdits) : t.lStatusActive)
      : t.lStatusOff;
  }

  const chestEdits = ['lChestQty', 'lStrongboxQty', 'lVaalQty', 'lSmugglersCacheQty', 'lHeistChestQty', 'lLeagueChestQty'].filter(id => {
    const v = Number($(id)?.value ?? 1);
    return !isNaN(v) && Math.abs(v - 1.0) > 1e-6;
  }).length;
  const chestsBadge = $('lootChestsBadge');
  if (chestsBadge) {
    chestsBadge.className = `badge ${chestEdits > 0 ? 'ok' : ''}`;
    chestsBadge.textContent = chestEdits > 0 ? t.lStatusActiveN(chestEdits) : t.lStatusVanilla;
  }

  const syncGroupBtn = (btnId, ids) => {
    const btn = $(btnId);
    if (!btn) return;
    const modCount = ids.filter(id => {
      const el = $(id);
      const def = Number(el?.dataset.ldef ?? 1);
      const v = el?.type === 'checkbox' ? Number(el.checked) : Number(el?.value ?? def);
      return !isNaN(v) && Math.abs(v - def) > 1e-6;
    }).length;
    btn.disabled = modCount === 0;
    btn.textContent = modCount > 0 ? `${ltu.editsN(modCount)} · ${ltu.baseBtn}` : ltu.baseBtn;
    btn.title = ltu.resetGroupTip;
  };
  syncGroupBtn('btnResetLootGlobal', ['lGQty', 'lGRar', 'lGGold', 'lGMaps', 'lGAreaIiq', 'lGAreaIir', 'lGGoldUsesQ', 'lGRandomLimit', 'lGGoldLimit']);
  syncGroupBtn('btnResetLootKinds', ['lKCurr', 'lKGems', 'lKFlasks', 'lKEquip']);
  syncGroupBtn('btnResetLootIndep', ['lIndCurr', 'lIndUniq', 'lIndGems', 'lIndFlasks', 'lIndEquip', 'lIndCards', 'lIndScarabs']);
  syncGroupBtn('btnResetLootFlaskSub', ['lKFRec', 'lKFUtil', 'lKFTinc']);
  updateLootCategoryShares();
  updateFullStackCardState();
  updateAntiClutterCardState();
  updateSmartIdentifyCardState();
}

function fillAntiClutterInputs(ac = {}) {
  $('lAcMergeEnabled').checked = !!ac.mergeSmallCurrency;
  $('lAcMergeFactor').value = Number.isFinite(Number(ac.mergeFactor)) ? Math.max(2, Math.min(20, Math.round(Number(ac.mergeFactor)))) : 5;
  $('lAcMergeScrolls').checked = ac.mergeScrolls !== false;
  $('lAcMergeBasic').checked = ac.mergeBasicCurrency !== false;
  $('lAcMergeMinLvl').value = Number.isFinite(Number(ac.minAreaLevel)) ? Math.max(0, Math.min(100, Math.round(Number(ac.minAreaLevel)))) : 1;
  $('lAcDryRun').checked = !!ac.dryRun;
  $('lAcDeleteEnabled').checked = !!ac.deleteFilterHidden && !ac.dryRun;
  $('lAcStrictness').value = String(Number.isFinite(Number(ac.filterStrictness)) ? Math.max(0, Math.min(6, Math.round(Number(ac.filterStrictness)))) : 2);
  $('lAcUseBalance').checked = ac.useBalanceFilterWeights !== false;
  $('lAcDeleteMinLvl').value = Number.isFinite(Number(ac.deleteMinAreaLevel)) ? Math.max(0, Math.min(100, Math.round(Number(ac.deleteMinAreaLevel)))) : 68;
  if ($('lAcViewCells')) $('lAcViewCells').value = Number.isFinite(Number(ac.groundItemViewCells)) ? Math.max(0, Math.min(300, Math.round(Number(ac.groundItemViewCells)))) : 0;
  updateAntiClutterCardState();
}

function collectAntiClutterConfig() {
  const numOr = (id, def, min, max) => {
    const v = $(id)?.valueAsNumber;
    return Number.isFinite(v) ? Math.max(min, Math.min(max, Math.round(v))) : def;
  };
  return {
    mergeSmallCurrency: !!$('lAcMergeEnabled')?.checked,
    mergeFactor: numOr('lAcMergeFactor', 5, 2, 20),
    mergeScrolls: $('lAcMergeScrolls')?.checked !== false,
    mergeBasicCurrency: $('lAcMergeBasic')?.checked !== false,
    minAreaLevel: numOr('lAcMergeMinLvl', 1, 0, 100),
    dryRun: !!$('lAcDryRun')?.checked,
    deleteFilterHidden: !!$('lAcDeleteEnabled')?.checked && !$('lAcDryRun')?.checked,
    filterStrictness: numOr('lAcStrictness', 2, 0, 6),
    useBalanceFilterWeights: $('lAcUseBalance')?.checked !== false,
    deleteMinAreaLevel: numOr('lAcDeleteMinLvl', 68, 0, 100),
    groundItemViewCells: numOr('lAcViewCells', 0, 0, 300)
  };
}

let acJournalRows = [];
function renderAntiClutterJournal() {
  const root = $('lAcJournal'), t = LTU();
  root.replaceChildren();
  const row = value => {
    const line = document.createElement('li');
    line.textContent = value;
    root.append(line);
  };
  if (!acJournalRows?.length) return row(acJournalRows ? t.acEmpty : t.acFail);
  for (const r of [...acJournalRows].reverse()) {
    row([new Date(r.utc).toLocaleTimeString(), r.base, 'Lv ' + r.level, 'S' + r.strictness,
      r.weights ? t.acReason.balance : '', t.acAction[r.action], r.rule, t.acReason[r.reason] || r.reason].filter(Boolean).join(' · '));
  }
}

function updateAntiClutterCardState() {
  const card = $('lootAntiClutterCard');
  if (!card) return;
  const mergeOn = !!$('lAcMergeEnabled')?.checked;
  const deleteOn = !!$('lAcDeleteEnabled')?.checked || !!$('lAcDryRun')?.checked;
  $('lblLAcDeleteEnabled').textContent = LTU().acDeleteEnabled + ' (S' + ($('lAcStrictness').value || '2') + ')';
  const viewOn = Number($('lAcViewCells')?.value ?? 0) > 0;
  const active = (mergeOn ? 1 : 0) + (deleteOn ? 1 : 0) + (viewOn ? 1 : 0);
  $('lootAcMergePanel')?.classList.toggle('is-off', !mergeOn);
  $('lootAcMergePanel')?.classList.toggle('is-modified', mergeOn);
  $('lootAcDeletePanel')?.classList.toggle('is-off', !deleteOn);
  $('lootAcDeletePanel')?.classList.toggle('is-modified', deleteOn);
  card.classList.toggle('is-changed', active > 0);
  const badge = $('lootAcBadge');
  if (badge) {
    const t = T();
    badge.className = `badge ${active > 0 ? 'ok' : ''}`;
    badge.textContent = active > 0 ? t.lStatusActiveN(active) : t.lStatusVanilla;
  }
  const rstBtn = $('btnResetAntiClutter');
  if (rstBtn) rstBtn.disabled = active === 0;
}

function renderSmartIdentifyWeights(weights = {}) {
  const host = $('lootSiWeightsGrid');
  if (!host) return;
  const ltu = LTU();
  const base = LOOT_SI_PRESETS.balanced;
  host.replaceChildren(...LOOT_SI_WEIGHT_KEYS.map(k => {
    const raw = weights?.[k];
    const v = Number.isFinite(Number(raw)) ? Math.max(0, Math.min(100, Math.round(Number(raw)))) : base[k];
    const text = ltu['siW_' + k] || k;
    const cell = document.createElement('div'), label = document.createElement('label'), field = document.createElement('input');
    cell.className = 'loot-si-wcell';
    field.type = 'number';
    field.className = 'input-sm';
    field.id = 'lSiW_' + k;
    field.dataset.siW = k;
    field.min = '0';
    field.max = '100';
    field.step = '1';
    field.value = String(v);
    field.setAttribute('aria-label', text);
    label.htmlFor = field.id;
    label.dataset.siWlbl = k;
    label.textContent = text;
    label.title = text;
    cell.append(label, field);
    return cell;
  }));
  host.querySelectorAll('input[data-si-w]').forEach(inp => {
    inp.addEventListener('input', updateSmartIdentifyCardState);
  });
}

function renderSmartIdentifyPresets() {
  const host = $('lootSiPresets');
  if (!host) return;
  const ltu = LTU();
  host.replaceChildren(...Object.keys(LOOT_SI_PRESETS).map(key => {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'qchip';
    button.dataset.siPreset = key;
    button.textContent = ltu['siPreset_' + key] || key;
    return button;
  }));
  host.querySelectorAll('[data-si-preset]').forEach(btn => {
    btn.onclick = () => {
      const p = LOOT_SI_PRESETS[btn.dataset.siPreset];
      if (!p) return;
      LOOT_SI_WEIGHT_KEYS.forEach(k => {
        const inp = $('lSiW_' + k);
        if (inp) inp.value = String(p[k]);
      });
      updateSmartIdentifyCardState();
    };
  });
  updateSmartIdentifyPresetHighlights();
}

function updateSmartIdentifyPresetHighlights() {
  const host = $('lootSiPresets');
  if (!host) return;
  const cur = collectSmartIdentifyWeights();
  host.querySelectorAll('[data-si-preset]').forEach(btn => {
    const p = LOOT_SI_PRESETS[btn.dataset.siPreset];
    const match = !!p && LOOT_SI_WEIGHT_KEYS.every(k => cur[k] === p[k]);
    btn.classList.toggle('active', match);
  });
}

const smartIdClasses = [
  ['Ring', 'Кольцо'], ['Amulet', 'Амулет'], ['Belt', 'Пояс'], ['Helmet', 'Шлем'],
  ['Body Armour', 'Нагрудник'], ['Gloves', 'Перчатки'], ['Boots', 'Ботинки'], ['Shield', 'Щит'],
  ['Bow', 'Лук'], ['Quiver', 'Колчан'], ['Claw', 'Коготь'], ['Dagger', 'Кинжал'],
  ['Rune Dagger', 'Рунический кинжал'], ['Wand', 'Жезл'], ['Sceptre', 'Скипетр'],
  ['One Hand Sword', 'Одноручный меч'], ['Thrusting One Hand Sword', 'Колющее оружие'],
  ['One Hand Axe', 'Одноручный топор'], ['One Hand Mace', 'Одноручная булава'],
  ['Staff', 'Посох'], ['Warstaff', 'Боевой посох'], ['Two Hand Sword', 'Двуручный меч'],
  ['Two Hand Axe', 'Двуручный топор'], ['Two Hand Mace', 'Двуручная булава']
];
let smartIdResult = null, smartIdPending = false;

function smartIdRequest() {
  const itemClass = $('lSiClass').value;
  const ring3 = itemClass === 'Ring' ? $('lSiThird').value : 'locked';
  return JSON.stringify({ itemClass, baseline: $('lSiBaseline').valueAsNumber, ring3,
    ring3Score: ring3 === 'occupied' ? $('lSiThirdScore').valueAsNumber : 0, config: collectSmartIdentifyConfig() });
}

function showSmartIdResult() {
  const ring = $('lSiClass').value === 'Ring';
  const occupied = ring && $('lSiThird').value === 'occupied';
  $('siThirdField').classList.toggle('hidden', !ring);
  $('siThirdScoreField').classList.toggle('hidden', !occupied);
  $('lSiThirdScore').disabled = !occupied;
  const host = $('lootSiResult');
  if (!host) return;
  const t = LTU();
  if (smartIdPending) { host.textContent = t.siWait; return; }
  if (!smartIdResult || smartIdResult.key !== smartIdRequest()) { host.replaceChildren(); return; }
  const data = smartIdResult.data;
  const format = n => Number(n).toLocaleString(lang, { maximumFractionDigits: 2 });
  function line(tag, text) {
    const el = document.createElement(tag);
    el.textContent = text;
    return el;
  }
  host.replaceChildren(
    line('strong', t.siPass + ' · ' + format(data.passPct) + '% (' + data.passed + '/' + data.count + ')'),
    line('span', data.slotEmpty ? (data.eligible ? t.siEmptyPass : t.siEmptySkip) : t.siCutoff + ' > ' + format(data.threshold)),
    line('span', t.siMedian + ' · ' + format(data.median)),
    line('span', t.siTop + ' ' + format(data.top5Cutoff)),
    line('small', t.siExamples + ' · ' + data.examples.map(x => x.name + ' (' + format(x.score) + ')').join(' · '))
  );
}

async function simulateSmartId() {
  if (smartIdPending || !validNumbers($('lootSmartIdCard').querySelectorAll('input[type="number"]'))) return;
  const key = smartIdRequest();
  smartIdPending = true;
  smartIdResult = null;
  $('btnSimSmartId').disabled = true;
  showSmartIdResult();
  try {
    const res = await apiRequest('/api/loot/smartid/simulate', {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: key
    });
    if (res.ok) smartIdResult = { key, data: res.data };
  } finally {
    smartIdPending = false;
    $('btnSimSmartId').disabled = false;
    showSmartIdResult();
  }
}

function applyLangSmartIdentify() {
  const ltu = LTU();
  const titleEl = $('lblLootSiTitle');
  if (!titleEl) return;
  titleEl.textContent = ltu.siTitle;
  $('hlpLootSi').textContent = ltu.siHelp;
  $('btnSaveSmartId').textContent = ltu.siSave;
  $('btnResetSmartId').textContent = ltu.siReset;
  $('lblLSiEnabled').textContent = ltu.siEnabled;
  $('hlpLSiEnabled').textContent = ltu.siEnabledHelp;
  $('lblLSiMinLvl').textContent = ltu.siMinLvl;
  $('lblLSiMinUpgrade').textContent = ltu.siMinUpgrade;
  $('lblLSiRare').textContent = ltu.siRare;
  $('lblLSiMagic').textContent = ltu.siMagic;
  $('lblLSiUnique').textContent = ltu.siUnique;
  $('lblLSiScore').textContent = ltu.siScore;
  $('lblLSiClass').textContent = ltu.siClass;
  $('lblLSiBaseline').textContent = ltu.siBaseline;
  $('lblLSiThird').textContent = ltu.siThird;
  $('lblLSiThirdScore').textContent = ltu.siThirdScore;
  [...$('lSiThird').options].forEach((o, i) => { o.textContent = ltu.siSlots[i]; });
  $('btnSimSmartId').textContent = ltu.siSim;
  $('hlpLSiSim').textContent = ltu.siSimHelp;
  const current = $('lSiClass').value || 'Ring';
  $('lSiClass').replaceChildren(...smartIdClasses.map(([key, ru]) => {
    const option = document.createElement('option');
    option.value = key;
    option.textContent = lang === 'ru' ? ru : key;
    return option;
  }));
  $('lSiClass').value = current;
  $('lblLSiEmptySlot').textContent = ltu.siEmptySlot;
  $('lblLSiCompareUnique').textContent = ltu.siCompareUnique;
  $('lblLSiPresets').textContent = ltu.siPresetsLbl;
  $('lblLSiWeightsTitle').textContent = ltu.siWeightsTitle;
  $('hlpLSiWeights').textContent = ltu.siWeightsHelp;
  $('hlpLootSiNote').textContent = ltu.siNote;
  if (!$('lootSiWeightsGrid')?.children.length) {
    renderSmartIdentifyWeights(LOOT_SI_PRESETS.balanced);
  } else {
    LOOT_SI_WEIGHT_KEYS.forEach(k => {
      const lblText = ltu['siW_' + k] || k;
      const lbl = document.querySelector(`[data-si-wlbl="${k}"]`);
      if (lbl) { lbl.textContent = lblText; lbl.title = lblText; }
      const inp = $('lSiW_' + k);
      if (inp) inp.setAttribute('aria-label', lblText);
    });
  }
  renderSmartIdentifyPresets();
  updateSmartIdentifyCardState();
}

function collectSmartIdentifyWeights() {
  const base = LOOT_SI_PRESETS.balanced;
  const weights = {};
  LOOT_SI_WEIGHT_KEYS.forEach(k => {
    const v = $('lSiW_' + k)?.valueAsNumber;
    weights[k] = Number.isFinite(v) ? Math.max(0, Math.min(100, Math.round(v))) : base[k];
  });
  return weights;
}

function fillSmartIdentifyInputs(si = {}) {
  if (!$('lSiEnabled')) return;
  $('lSiEnabled').checked = !!si.enabled;
  $('lSiRare').checked = si.identifyRare !== false;
  $('lSiMagic').checked = !!si.identifyMagic;
  $('lSiUnique').checked = !!si.identifyUnique;
  $('lSiScore').checked = !!si.enableScoreCommand;
  $('lSiMinLvl').value = Number.isFinite(Number(si.minAreaLevel)) ? Math.max(0, Math.min(100, Math.round(Number(si.minAreaLevel)))) : 1;
  $('lSiMinUpgrade').value = Number.isFinite(Number(si.minUpgradePct)) ? Math.max(0, Math.min(100, Math.round(Number(si.minUpgradePct)))) : 5;
  $('lSiEmptySlot').checked = si.identifyIfSlotEmpty !== false;
  $('lSiCompareUnique').checked = !!si.compareUniqueEquipped;
  renderSmartIdentifyWeights(si.weights || LOOT_SI_PRESETS.balanced);
  renderSmartIdentifyPresets();
  updateSmartIdentifyCardState();
}

function collectSmartIdentifyConfig() {
  const numOr = (id, def, min, max) => {
    const v = $(id)?.valueAsNumber;
    return Number.isFinite(v) ? Math.max(min, Math.min(max, Math.round(v))) : def;
  };
  return {
    enabled: !!$('lSiEnabled')?.checked,
    identifyRare: $('lSiRare')?.checked !== false,
    identifyMagic: !!$('lSiMagic')?.checked,
    identifyUnique: !!$('lSiUnique')?.checked,
    enableScoreCommand: !!$('lSiScore')?.checked,
    minAreaLevel: numOr('lSiMinLvl', 1, 0, 100),
    minUpgradePct: numOr('lSiMinUpgrade', 5, 0, 100),
    identifyIfSlotEmpty: $('lSiEmptySlot')?.checked !== false,
    compareUniqueEquipped: !!$('lSiCompareUnique')?.checked,
    weights: collectSmartIdentifyWeights()
  };
}

function updateSmartIdentifyCardState() {
  const card = $('lootSmartIdCard');
  if (!card) return;
  const on = !!$('lSiEnabled')?.checked;
  $('lootSiPanel')?.classList.toggle('is-off', !on);
  $('lootSiPanel')?.classList.toggle('is-modified', on);
  card.classList.toggle('is-changed', on);
  const badge = $('lootSiBadge');
  if (badge) {
    const t = T();
    badge.className = `badge ${on ? 'ok' : ''}`;
    badge.textContent = on ? t.lStatusActive : t.lStatusVanilla;
  }
  const rstBtn = $('btnResetSmartId');
  if (rstBtn) rstBtn.disabled = !on;
  updateSmartIdentifyPresetHighlights();
  showSmartIdResult();
}

function parseFullStackOverrideJs(raw, maxLimit = 65535) {
  const s = String(raw ?? '').trim().replace(/[–—]/g, '-');
  if (!s) return null;
  const tok = s.split(/\s+/);
  const chanceRaw = tok[0].replace(/%$/, '').replace(/,/g, '.');
  const chance = Number(chanceRaw);
  if (!Number.isFinite(chance) || chance < 0 || chance > 100) return null;
  const c = Math.round(chance * 100) / 100;
  if (tok.length === 1) return { chance: c, mode: 'full' };
  const mode = tok[1].toLowerCase();
  if (mode === 'full') return tok.length === 2 ? { chance: c, mode: 'full' } : null;
  if (mode === 'fixed') {
    if (tok.length !== 3 || !/^\d+$/.test(tok[2])) return null;
    const n = Number(tok[2]);
    if (!Number.isInteger(n) || n <= 0) return null;
    return { chance: c, mode: 'fixed', fixed: Math.min(n, maxLimit) };
  }
  if (mode === 'random') {
    const rest = tok.slice(2).join('');
    const parts = rest.split('-').filter(Boolean);
    if (parts.length !== 2 || !/^\d+$/.test(parts[0]) || !/^\d+$/.test(parts[1])) return null;
    let a = Number(parts[0]), b = Number(parts[1]);
    if (!Number.isInteger(a) || !Number.isInteger(b) || a <= 0 || b <= 0) return null;
    a = Math.min(a, maxLimit);
    b = Math.min(b, maxLimit);
    if (a > b) [a, b] = [b, a];
    return { chance: c, mode: 'random', min: a, max: b };
  }
  return null;
}

function formatFullStackOverrideJs(p) {
  if (!p) return '';
  if (p.chance <= 0) return '0';
  if (p.mode === 'fixed') return `${p.chance} fixed ${p.fixed}`;
  if (p.mode === 'random') return `${p.chance} random ${p.min}-${p.max}`;
  return `${p.chance} full`;
}

function resolveFullStackUiMode(key, rule = {}) {
  const rawMode = rule.mode === 'fixed' || rule.mode === 'random' ? rule.mode : 'full';
  const rawChance = Number.isFinite(Number(rule.chancePct)) ? Math.max(0, Math.min(100, Number(rule.chancePct))) : 0;
  if (rawMode === 'random') return 'random';
  if (rawChance <= 0) return 'off';
  if (key === 'azurite' && rawMode === 'full') return 'off';
  return rawMode;
}

function formatFullStackChanceHint(uiMode, chance) {
  const ltu = LTU();
  if (uiMode === 'random') return { text: ltu.fsChanceEvery, cls: 'is-every' };
  if (uiMode === 'off' || !Number.isFinite(chance) || chance <= 0) return { text: ltu.fsChanceOff, cls: 'is-off' };
  if (chance >= 100) return { text: ltu.fsChanceEvery, cls: 'is-every' };
  const pretty = Math.round(chance * 100) / 100;
  return { text: ltu.fsChancePct(pretty), cls: 'is-pct' };
}

function renderFullStackGrid(fsCfg = {}) {
  const ltu = LTU();
  const host = $('lootFsGrid');
  if (!host) return;
  if ($('lFsEnabled')) $('lFsEnabled').checked = !!fsCfg.enabled;
  host.innerHTML = LOOT_FS_GROUPS.map(({ key, max }) => {
    const r = fsCfg[key] || {};
    const uiMode = resolveFullStackUiMode(key, r);
    const rawChance = Number.isFinite(Number(r.chancePct)) ? Math.max(0, Math.min(100, Number(r.chancePct))) : 0;
    const chance = uiMode === 'random' ? 100 : (uiMode === 'off' ? 0 : rawChance);
    const fixed = Number.isFinite(Number(r.fixedCount)) && Number(r.fixedCount) >= 1 ? Math.round(Number(r.fixedCount)) : 1;
    const min = Number.isFinite(Number(r.minCount)) && Number(r.minCount) >= 1 ? Math.round(Number(r.minCount)) : 1;
    const maxV = Number.isFinite(Number(r.maxCount)) && Number(r.maxCount) >= 1 ? Math.round(Number(r.maxCount)) : 1;
    const fullDesc = key === 'gold' ? ltu.fsGoldCapLbl : ltu.fsMaxStackLbl;
    const chHint = formatFullStackChanceHint(uiMode, chance);
    const fullOptHtml = key === 'azurite'
      ? ''
      : `<option value="full" ${uiMode === 'full' ? 'selected' : ''}>${esc(ltu.fsModeFull)}</option>`;
    return `<div class="loot-fs-row" data-fs-row="${key}">
      <div class="loot-fs-grp">
        <span class="loot-fs-grp-name" data-fs-name="${key}">${esc(ltu['fsGrp_' + key])}</span>
        <span class="loot-fs-grp-hint" data-fs-hint="${key}">${esc(ltu['fsGrpHint_' + key])}</span>
      </div>
      <select data-fs-mode="${key}" data-prev-mode="${uiMode}" aria-label="${esc(ltu['fsGrp_' + key])}">
        <option value="off" ${uiMode === 'off' ? 'selected' : ''}>${esc(ltu.fsModeOff)}</option>
        ${fullOptHtml}
        <option value="fixed" ${uiMode === 'fixed' ? 'selected' : ''}>${esc(ltu.fsModeFixed)}</option>
        <option value="random" ${uiMode === 'random' ? 'selected' : ''}>${esc(ltu.fsModeRandom)}</option>
      </select>
      <div class="loot-fs-chance-wrap" data-fs-chance-wrap="${key}">
        <input type="number" class="input-sm" min="0" max="100" step="0.5" data-fs-chance="${key}" value="${chance}" ${(uiMode === 'off' || uiMode === 'random') ? 'hidden' : ''} aria-label="${esc(ltu['fsGrp_' + key] + ' %')}">
        <span class="loot-fs-chance-hint ${chHint.cls}" data-fs-chance-hint="${key}">${esc(chHint.text)}</span>
      </div>
      <div class="loot-fs-amt" data-fs-amt="${key}">
        <span class="loot-fs-full-lbl" data-fs-off-lbl="${key}" ${uiMode === 'off' ? '' : 'hidden'}>${esc(ltu.fsAzOffLbl)}</span>
        <span class="loot-fs-full-lbl" data-fs-full-lbl="${key}" ${uiMode === 'full' ? '' : 'hidden'}>${esc(fullDesc)}</span>
        <input type="number" class="input-sm" min="1" max="${max}" step="1" data-fs-fixed="${key}" value="${fixed}" ${uiMode === 'fixed' ? '' : 'hidden'} aria-label="${esc(ltu['fsGrp_' + key] + ' N')}">
        <input type="number" class="input-sm" min="1" max="${max}" step="1" data-fs-min="${key}" value="${min}" ${uiMode === 'random' ? '' : 'hidden'} aria-label="${esc(ltu['fsGrp_' + key] + ' min')}">
        <span class="loot-fs-dash" data-fs-dash="${key}" ${uiMode === 'random' ? '' : 'hidden'}>–</span>
        <input type="number" class="input-sm" min="1" max="${max}" step="1" data-fs-max="${key}" value="${maxV}" ${uiMode === 'random' ? '' : 'hidden'} aria-label="${esc(ltu['fsGrp_' + key] + ' max')}">
      </div>
      <button type="button" class="btn sm loot-row-reset" data-fs-reset="${key}" title="${esc(ltu.resetParam)}" aria-label="${esc(ltu.resetParam)}" ${uiMode === 'off' ? 'hidden' : ''}>↺</button>
    </div>`;
  }).join('');

  host.querySelectorAll('[data-fs-mode]').forEach(sel => {
    sel.onchange = () => {
      const k = sel.dataset.fsMode;
      const prev = sel.dataset.prevMode || 'off';
      const next = sel.value;
      const ch = host.querySelector(`[data-fs-chance="${k}"]`);
      if (ch) {
        if (next === 'off') {
          ch.value = '0';
        } else if (next === 'random') {
          ch.value = '100';
        } else if (prev === 'off' || !(ch.valueAsNumber > 0)) {
          ch.value = '100';
        }
      }
      sel.dataset.prevMode = next;
      syncFullStackRowVisibility(k);
      updateFullStackCardState();
    };
  });
  host.querySelectorAll('input[data-fs-chance]').forEach(inp => {
    inp.addEventListener('input', () => updateFullStackCardState());
    inp.addEventListener('change', () => {
      const k = inp.dataset.fsChance;
      const v = inp.valueAsNumber;
      if (!Number.isFinite(v) || v <= 0) {
        const sel = host.querySelector(`[data-fs-mode="${k}"]`);
        inp.value = '0';
        if (sel) {
          sel.value = 'off';
          sel.dataset.prevMode = 'off';
        }
        syncFullStackRowVisibility(k);
      }
      updateFullStackCardState();
    });
  });
  host.querySelectorAll('input[type="number"]:not([data-fs-chance])').forEach(inp => {
    inp.addEventListener('input', () => updateFullStackCardState());
  });
  host.querySelectorAll('[data-fs-reset]').forEach(btn => {
    btn.onclick = () => {
      const k = btn.dataset.fsReset;
      const sel = host.querySelector(`[data-fs-mode="${k}"]`);
      const ch = host.querySelector(`[data-fs-chance="${k}"]`);
      const fx = host.querySelector(`[data-fs-fixed="${k}"]`);
      const mn = host.querySelector(`[data-fs-min="${k}"]`);
      const mx = host.querySelector(`[data-fs-max="${k}"]`);
      if (sel) { sel.value = 'off'; sel.dataset.prevMode = 'off'; }
      if (ch) ch.value = '0';
      if (fx) fx.value = '1';
      if (mn) mn.value = '1';
      if (mx) mx.value = '1';
      syncFullStackRowVisibility(k);
      updateFullStackCardState();
    };
  });
  updateFullStackCardState();
}

function syncFullStackRowVisibility(key) {
  const host = $('lootFsGrid');
  if (!host) return;
  const sel = host.querySelector(`[data-fs-mode="${key}"]`);
  const uiMode = sel?.value || 'off';
  const ch = host.querySelector(`[data-fs-chance="${key}"]`);
  const offLbl = host.querySelector(`[data-fs-off-lbl="${key}"]`);
  const fullLbl = host.querySelector(`[data-fs-full-lbl="${key}"]`);
  const fx = host.querySelector(`[data-fs-fixed="${key}"]`);
  const mn = host.querySelector(`[data-fs-min="${key}"]`);
  const dash = host.querySelector(`[data-fs-dash="${key}"]`);
  const mx = host.querySelector(`[data-fs-max="${key}"]`);
  if (ch) ch.hidden = uiMode === 'off' || uiMode === 'random';
  if (offLbl) offLbl.hidden = uiMode !== 'off';
  if (fullLbl) fullLbl.hidden = uiMode !== 'full';
  if (fx) fx.hidden = uiMode !== 'fixed';
  if (mn) mn.hidden = uiMode !== 'random';
  if (dash) dash.hidden = uiMode !== 'random';
  if (mx) mx.hidden = uiMode !== 'random';
}

function applyLangFullStackRows() {
  const ltu = LTU();
  const host = $('lootFsGrid');
  if (!host) return;
  LOOT_FS_GROUPS.forEach(({ key }) => {
    const nm = host.querySelector(`[data-fs-name="${key}"]`);
    const ht = host.querySelector(`[data-fs-hint="${key}"]`);
    if (nm) nm.textContent = ltu['fsGrp_' + key];
    if (ht) ht.textContent = ltu['fsGrpHint_' + key];
    const sel = host.querySelector(`[data-fs-mode="${key}"]`);
    if (sel) {
      sel.setAttribute('aria-label', ltu['fsGrp_' + key]);
      const oOff = sel.querySelector('option[value="off"]');
      const oFull = sel.querySelector('option[value="full"]');
      const oFix = sel.querySelector('option[value="fixed"]');
      const oRnd = sel.querySelector('option[value="random"]');
      if (oOff) oOff.textContent = ltu.fsModeOff;
      if (oFull) oFull.textContent = ltu.fsModeFull;
      if (oFix) oFix.textContent = ltu.fsModeFixed;
      if (oRnd) oRnd.textContent = ltu.fsModeRandom;
    }
    const offLbl = host.querySelector(`[data-fs-off-lbl="${key}"]`);
    if (offLbl) offLbl.textContent = ltu.fsAzOffLbl;
    const fl = host.querySelector(`[data-fs-full-lbl="${key}"]`);
    if (fl) fl.textContent = key === 'gold' ? ltu.fsGoldCapLbl : ltu.fsMaxStackLbl;
    const rst = host.querySelector(`[data-fs-reset="${key}"]`);
    if (rst) { rst.title = ltu.resetParam; rst.setAttribute('aria-label', ltu.resetParam); }
  });
  renderFullStackOverrides();
  updateFullStackCardState();
}

function renderFullStackOverrides() {
  const el = $('lFsOvList');
  if (!el) return;
  const ltu = LTU();
  const keys = Object.keys(lootFsOverrides);
  if (keys.length === 0) {
    el.innerHTML = `<span class="loot-danger-empty">${esc(ltu.fsOvEmpty)}</span>`;
    return;
  }
  el.innerHTML = keys.map(k => {
    const rule = String(lootFsOverrides[k] ?? '');
    const isZero = rule === '0';
    const cls = isZero ? 'loot-fs-ov-chip-zero' : 'loot-fs-ov-chip-rule';
    const lbl = isZero ? `0 (${ltu.fsOvExcluded})` : rule;
    return `<span class="danger-chip">
      <span>${esc(k)}</span>
      <strong class="${cls}">${esc(lbl)}</strong>
      <button type="button" data-del-fsov="${esc(k)}">×</button>
    </span>`;
  }).join('');
  el.querySelectorAll('[data-del-fsov]').forEach(btn => {
    btn.onclick = () => {
      delete lootFsOverrides[btn.dataset.delFsov];
      renderFullStackOverrides();
      updateFullStackCardState();
    };
  });
}

function collectFullStackConfig() {
  const host = $('lootFsGrid');
  const out = { enabled: !!$('lFsEnabled')?.checked, overrides: { ...lootFsOverrides } };
  LOOT_FS_GROUPS.forEach(({ key, max }) => {
    const uiMode = host?.querySelector(`[data-fs-mode="${key}"]`)?.value || 'off';
    const chVal = host?.querySelector(`[data-fs-chance="${key}"]`)?.valueAsNumber;
    const fxVal = host?.querySelector(`[data-fs-fixed="${key}"]`)?.valueAsNumber;
    const mnVal = host?.querySelector(`[data-fs-min="${key}"]`)?.valueAsNumber;
    const mxVal = host?.querySelector(`[data-fs-max="${key}"]`)?.valueAsNumber;
    const fixedCount = Number.isFinite(fxVal) ? Math.max(1, Math.min(max, Math.round(fxVal))) : 1;
    let minCount = Number.isFinite(mnVal) ? Math.max(1, Math.min(max, Math.round(mnVal))) : 1;
    let maxCount = Number.isFinite(mxVal) ? Math.max(1, Math.min(max, Math.round(mxVal))) : 1;
    if (minCount > maxCount) [minCount, maxCount] = [maxCount, minCount];
    if (uiMode === 'off') {
      out[key] = { chancePct: 0, mode: 'full', fixedCount, minCount, maxCount };
    } else if (uiMode === 'random') {
      out[key] = { chancePct: 100, mode: 'random', fixedCount, minCount, maxCount };
    } else {
      const chancePct = Number.isFinite(chVal) ? Math.max(0, Math.min(100, chVal)) : 0;
      out[key] = { chancePct, mode: uiMode, fixedCount, minCount, maxCount };
    }
  });
  return out;
}

function updateFullStackCardState() {
  const host = $('lootFsGrid');
  const card = $('lootFullStackCard');
  const badge = $('lootFsBadge');
  const rstAll = $('btnResetFullStack');
  if (!host) return;
  const enabled = !!$('lFsEnabled')?.checked;
  let active = 0;
  LOOT_FS_GROUPS.forEach(({ key }) => {
    const uiMode = host.querySelector(`[data-fs-mode="${key}"]`)?.value || 'off';
    const ch = Number(host.querySelector(`[data-fs-chance="${key}"]`)?.value ?? 0);
    const isAct = uiMode === 'random' || (uiMode !== 'off' && Number.isFinite(ch) && ch > 0);
    if (isAct) active++;
    host.querySelector(`[data-fs-row="${key}"]`)?.classList.toggle('is-modified', enabled && isAct);
    const hint = host.querySelector(`[data-fs-chance-hint="${key}"]`);
    if (hint) {
      const h = formatFullStackChanceHint(uiMode, ch);
      hint.textContent = h.text;
      hint.className = `loot-fs-chance-hint ${h.cls}`;
    }
    const rst = host.querySelector(`[data-fs-reset="${key}"]`);
    if (rst) rst.hidden = uiMode === 'off';
  });
  const total = active + Object.keys(lootFsOverrides).length;
  $('lootFsMasterBar')?.classList.toggle('is-modified', enabled);
  $('lootFsBody')?.classList.toggle('is-off', !enabled);
  $('lootFsMasterWarning')?.classList.toggle('hidden', enabled || total === 0);
  $('lootFsEmptyHint')?.classList.toggle('hidden', !enabled || total > 0);
  if (card) card.classList.toggle('is-changed', enabled && total > 0);
  if (badge) {
    const t = T();
    const ltu = LTU();
    if (enabled && total > 0) {
      badge.className = 'badge ok';
      badge.textContent = t.lStatusActiveN(total);
    } else if (enabled) {
      badge.className = 'badge ok';
      badge.textContent = t.lStatusActive;
    } else if (total > 0) {
      badge.className = 'badge';
      badge.textContent = ltu.fsStatusDisabledRules(total);
    } else {
      badge.className = 'badge';
      badge.textContent = t.lStatusVanilla;
    }
  }
  if (rstAll) rstAll.disabled = !enabled && total === 0;
}

function wireMultFieldGroup(container) {
  container.querySelectorAll('input[type="number"]').forEach(inp => {
    const defVal = Number(inp.dataset.ldef ?? 1);
    const sync = () => {
      const v = Number(inp.value);
      const isMod = !isNaN(v) && Math.abs(v - defVal) > 1e-6;
      const fld = $('fld_' + inp.id);
      if (fld) fld.classList.toggle('is-modified', isMod);
      const rst = container.querySelector(`[data-lrow-reset="${CSS.escape(inp.id)}"]`);
      if (rst) rst.hidden = !isMod;
      const rng = container.querySelector(`[data-lrange="${CSS.escape(inp.id)}"]`);
      const overBadge = container.querySelector(`[data-lrow-over="${CSS.escape(inp.id)}"]`);
      if (rng) {
        const min = Number(rng.min || 0);
        const max = Number(rng.max || 5);
        const over = Number.isFinite(v) && v > max + 1e-6;
        if (Number.isFinite(v)) rng.value = String(Math.max(min, Math.min(max, v)));
        rng.classList.toggle('is-over-max', over);
        if (overBadge) {
          overBadge.hidden = !over;
          overBadge.textContent = over ? LTU().overRangeBadge(v) : '';
        }
      }
      renderLootCalculator();
      updateLootCardBadges();
    };
    inp.addEventListener('input', sync);
  });
  container.querySelectorAll('[data-lrange]').forEach(rng => {
    rng.addEventListener('input', () => {
      const inp = $(rng.dataset.lrange);
      if (!inp) return;
      inp.value = rng.value;
      inp.dispatchEvent(new Event('input', { bubbles: true }));
    });
  });
  container.querySelectorAll('[data-lrow-reset]').forEach(btn => {
    btn.onclick = () => {
      const inp = $(btn.dataset.lrowReset);
      if (!inp) return;
      inp.value = String(btn.dataset.ldef ?? inp.dataset.ldef ?? '1');
      inp.dispatchEvent(new Event('input', { bubbles: true }));
    };
  });
}

function renderLootChestsGrid() {
  const t = T();
  const ch = (lootConfig && lootConfig.chests) || {};
  const el = $('lootChestsGrid');
  el.innerHTML = [
    buildLootSliderRowHtml('lChestQty', t.lChestQty, t.lChestQtyHlp, ch.chestMultiplier ?? 1, 20, 5),
    buildLootSliderRowHtml('lStrongboxQty', t.lStrongboxQty, t.lStrongboxQtyHlp, ch.strongboxMultiplier ?? 1, 20, 5),
    buildLootSliderRowHtml('lVaalQty', t.lVaalQty, t.lVaalQtyHlp, ch.vaalVesselMultiplier ?? 1, 20, 5),
    buildLootSliderRowHtml('lSmugglersCacheQty', t.lSmugglersCacheQty, t.lSmugglersCacheQtyHlp, ch.smugglersCacheMultiplier ?? 1, 20, 5),
    buildLootSliderRowHtml('lHeistChestQty', t.lHeistChestQty, t.lHeistChestQtyHlp, ch.heistChestMultiplier ?? 1, 20, 5),
    buildLootSliderRowHtml('lLeagueChestQty', t.lLeagueChestQty, t.lLeagueChestQtyHlp, ch.leagueChestMultiplier ?? 1, 20, 5)
  ].join('');
  wireMultFieldGroup(el);
}

function renderLootGlobalAndKinds() {
  const t = T();
  const ltu = LTU();
  const g = (lootConfig && lootConfig.global) || {};
  const c = (lootConfig && lootConfig.categories) || {};
  const rawInd = (lootConfig && lootConfig.independentMultipliers) || {};
  const indCur = rawInd.currency !== undefined && Math.abs(rawInd.currency - 1) > 1e-6
    ? rawInd.currency : (g.currencyMore ?? rawInd.currency ?? 1);
  const indCards = rawInd.divinationCards !== undefined && Math.abs(rawInd.divinationCards - 1) > 1e-6
    ? rawInd.divinationCards : (c.cards ?? rawInd.divinationCards ?? 1);
  const indScarabs = rawInd.scarabs !== undefined && Math.abs(rawInd.scarabs - 1) > 1e-6
    ? rawInd.scarabs : (c.scarabs ?? rawInd.scarabs ?? 1);

  const gEl = $('lootGlobalGrid');
  gEl.innerHTML = [
    buildLootSliderRowHtml('lGQty', t.lGQty, ltu.lGQtyHlp, g.quantity ?? 1, lootGlobalLimits.factor, 5),
    buildLootSliderRowHtml('lGRar', t.lGRar, ltu.lGRarHlp, g.rarity ?? 1, lootGlobalLimits.factor, 5),
    buildLootSliderRowHtml('lGGold', t.lGGold, ltu.lGGoldHlp, g.gold ?? 1, lootGlobalLimits.factor, 5),
    buildLootSliderRowHtml('lGMaps', t.lGMaps, ltu.lGMapsHlp, g.maps ?? 1, lootGlobalLimits.factor, 5),
    buildLootSliderRowHtml('lGAreaIiq', t.lGAreaIiq, ltu.lGAreaIiqHlp, g.areaIiqBonusPct ?? 0, 500, 200, { min: -90, def: 0, step: 5, inpStep: 1, baseLbl: '0%' }),
    buildLootSliderRowHtml('lGAreaIir', t.lGAreaIir, ltu.lGAreaIirHlp, g.areaIirBonusPct ?? 0, 1000, 300, { min: -90, def: 0, step: 10, inpStep: 1, baseLbl: '0%' })
  ].join('');
  const limits = lootGlobalLimits;
  for (const [{id}, value, base, min, max] of [
    [{id: 'lGRandomLimit'}, g.maxRandomDropsPerKill, limits.randomDefault, limits.randomMin, limits.randomMax],
    [{id: 'lGGoldLimit'}, g.maxGoldPerKill, limits.goldDefault, 0, limits.goldMax],
    [{id: 'lGGoldUsesQ'}, g.goldUsesGlobalQuantity, 0]
  ]) {
    const row = document.createElement('div');
    row.className = 'loot-param-row';
    row.id = 'fld_' + id;
    const caption = document.createElement('label');
    caption.className = 'loot-param-lbl';
    caption.htmlFor = id;
    caption.textContent = t[id];
    const input = document.createElement('input');
    input.id = id;
    input.dataset.ldef = String(base);
    if (min == null) {
      input.type = 'checkbox';
      input.checked = !!value;
      input.oninput = () => { renderLootCalculator(); updateLootCardBadges(); };
    } else {
      Object.assign(input, {type: 'number', min, max, step: 1, required: true, value: value ?? base, className: 'loot-mult-inp'});
    }
    row.append(caption, input);
    gEl.append(row);
  }
  wireMultFieldGroup(gEl);

  const kEl = $('lootKindsGrid');
  kEl.innerHTML = [
    buildLootSliderRowHtml('lKCurr', t.lKCurr, ltu.lKCurrHlp, c.currency ?? 1, 100, 5, { shareKey: 'currency' }),
    buildLootSliderRowHtml('lKGems', t.lKGems, ltu.lKGemsHlp, c.gems ?? 1, 100, 5, { shareKey: 'gems' }),
    buildLootSliderRowHtml('lKFlasks', t.lKFlasks, ltu.lKFlasksHlp, c.flasks ?? 1, 100, 5, { shareKey: 'flasks' }),
    buildLootSliderRowHtml('lKEquip', t.lKEquip, ltu.lKEquipHlp, c.equipment ?? 1, 100, 5, { shareKey: 'equipment' })
  ].join('');
  wireMultFieldGroup(kEl);

  const iEl = $('lootIndepGrid');
  if (iEl) {
    const indOpts = { step: 0.05, inpStep: 0.01 };
    iEl.innerHTML = [
      buildLootSliderRowHtml('lIndCurr', t.lIndCurr, ltu.lIndCurrHlp, indCur, 10, 10, indOpts),
      buildLootSliderRowHtml('lIndUniq', t.lIndUniq, ltu.lIndUniqHlp, rawInd.uniques ?? 1, 10, 10, indOpts),
      buildLootSliderRowHtml('lIndGems', t.lIndGems, ltu.lIndGemsHlp, rawInd.gems ?? 1, 10, 10, indOpts),
      buildLootSliderRowHtml('lIndFlasks', t.lIndFlasks, ltu.lIndFlasksHlp, rawInd.flasks ?? 1, 10, 10, indOpts),
      buildLootSliderRowHtml('lIndEquip', t.lIndEquip, ltu.lIndEquipHlp, rawInd.equipment ?? 1, 10, 10, indOpts),
      buildLootSliderRowHtml('lIndCards', t.lIndCards, ltu.lIndCardsHlp, indCards, 10, 10, indOpts),
      buildLootSliderRowHtml('lIndScarabs', t.lIndScarabs, ltu.lIndScarabsHlp, indScarabs, 10, 10, indOpts)
    ].join('');
    wireMultFieldGroup(iEl);
  }

  const fEl = $('lootFlaskSubGrid');
  if (fEl) {
    fEl.innerHTML = [
      buildLootSliderRowHtml('lKFRec', t.lKFRec, ltu.lKFRecHlp, c.recoveryFlasks ?? 1, 1, 1, { step: 0.05, inpStep: 0.05, shareKey: 'fRec' }),
      buildLootSliderRowHtml('lKFUtil', t.lKFUtil, ltu.lKFUtilHlp, c.utilityFlasks ?? 1, 1, 1, { step: 0.05, inpStep: 0.05, shareKey: 'fUtil' }),
      buildLootSliderRowHtml('lKFTinc', t.lKFTinc, ltu.lKFTincHlp, c.tinctures ?? 1, 1, 1, { step: 0.05, inpStep: 0.05, shareKey: 'fTinc' })
    ].join('');
    wireMultFieldGroup(fEl);
  }
  updateLootCardBadges();
}

function updateLootProfileGroupHeader(grpId) {
  const grp = PROFILE_GROUPS.find(g => g.id === grpId);
  if (!grp) return;
  const card = $(grp.cardId);
  if (!card) return;
  const ltu = LTU();
  const modRows = card.querySelectorAll('.loot-prof-row.is-modified').length;
  card.classList.toggle('is-changed', modRows > 0);
  const btn = card.querySelector(`[data-lp-group-reset="${grpId}"]`);
  if (btn) {
    btn.disabled = modRows === 0;
    btn.textContent = modRows > 0 ? `${ltu.editsN(modRows)} · ${ltu.baseBtn}` : ltu.baseBtn;
  }
  const toggleBtn = card.querySelector(`[data-bs-collapse="lootProfBody_${grpId}"]`);
  if (toggleBtn) {
    toggleBtn.textContent = ltu.advProfilesBtn(grp.keys.length, modRows);
  }
}

function renderLootProfiles() {
  const t = T();
  const ltu = LTU();
  const profiles = (lootConfig && lootConfig.monsterProfiles) || {};

  PROFILE_GROUPS.forEach((grp, grpIdx) => {
    const card = $(grp.cardId);
    if (!card) return;
    const prevBody = card.querySelector(`#lootProfBody_${grp.id}`);
    const wasOpen = prevBody ? !prevBody.classList.contains('hidden') : null;
    let modCount = 0;
    const rowsHtml = grp.keys.map(key => {
      const p = profiles[key] || { quantity: 1, rarity: 1, gold: 1, maps: 1, cards: 1, scarabs: 1 };
      const isMod = Math.abs((p.quantity ?? 1) - 1) > 1e-6 || Math.abs((p.rarity ?? 1) - 1) > 1e-6
        || Math.abs((p.gold ?? 1) - 1) > 1e-6 || Math.abs((p.maps ?? 1) - 1) > 1e-6
        || Math.abs((p.cards ?? 1) - 1) > 1e-6 || Math.abs((p.scarabs ?? 1) - 1) > 1e-6;
      if (isMod) modCount++;
      const label = t[PROFILE_LABEL_MAP[key]] || key;
      return `<div class="loot-prof-row ${isMod ? 'is-modified' : ''}" data-lp-row="${esc(key)}">
        <span class="loot-prof-name" title="${esc(label)}">${esc(label)}</span>
        <input type="number" class="input-sm" step="0.001" min="0" max="1000" data-lp="${esc(key)}" data-field="quantity" value="${p.quantity ?? 1}" aria-label="${esc(label + ' IIQ')}">
        <input type="number" class="input-sm" step="0.001" min="0" max="1000" data-lp="${esc(key)}" data-field="rarity" value="${p.rarity ?? 1}" aria-label="${esc(label + ' IIR')}">
        <input type="number" class="input-sm" step="0.001" min="0" max="1000" data-lp="${esc(key)}" data-field="gold" value="${p.gold ?? 1}" aria-label="${esc(label + ' Gold')}">
        <input type="number" class="input-sm" step="0.001" min="0" max="1000" data-lp="${esc(key)}" data-field="maps" value="${p.gold != null || p.maps != null ? (p.maps ?? 1) : 1}" aria-label="${esc(label + ' Maps')}">
        <input type="number" class="input-sm" step="0.001" min="0" max="1000" data-lp="${esc(key)}" data-field="cards" value="${p.cards ?? 1}" aria-label="${esc(label + ' Cards')}">
        <input type="number" class="input-sm" step="0.001" min="0" max="1000" data-lp="${esc(key)}" data-field="scarabs" value="${p.scarabs ?? 1}" aria-label="${esc(label + ' Scarabs')}">
        <button type="button" class="btn sm loot-row-reset" data-lp-reset="${esc(key)}" title="1.0" aria-label="${esc(ltu.resetParam + ' · ' + label)}" ${isMod ? '' : 'hidden'}>↺</button>
      </div>`;
    }).join('');
    const startOpen = wasOpen !== null ? wasOpen : (grpIdx === 0 || modCount > 0);
    const bodyId = `lootProfBody_${grp.id}`;

    card.innerHTML = `
      <div class="loot-card-heading">
        <div class="loot-card-head-main">
          <span class="loot-group-ico" aria-hidden="true">${LOOT_SVG[grp.icon] || LOOT_SVG.base}</span>
          <h3>${esc(t[grp.titleKey])}</h3>
        </div>
        <div class="u-row u-gap-6">
          <button type="button" class="btn sm bs-collapse-btn" data-bs-collapse="${bodyId}" aria-expanded="${startOpen}" aria-controls="${bodyId}">${esc(ltu.advProfilesBtn(grp.keys.length, modCount))}</button>
          <button type="button" class="btn sm loot-card-base-btn" data-lp-group-reset="${grp.id}" title="${esc(ltu.resetGroupTip)}" disabled>${esc(ltu.baseBtn)}</button>
        </div>
      </div>
      <div id="${bodyId}" class="bs-collapse-body${startOpen ? '' : ' hidden'}">
        <div class="loot-prof-hdr">
          <span></span>
          <span>${esc(ltu.colIiq)}</span>
          <span>${esc(ltu.colIir)}</span>
          <span>${esc(ltu.colGold)}</span>
          <span>${esc(ltu.colMaps)}</span>
          <span>${esc(ltu.colCards)}</span>
          <span>${esc(ltu.colScarabs)}</span>
          <span></span>
        </div>
        <div class="loot-param-list">${rowsHtml}</div>
      </div>
    `;
    updateLootProfileGroupHeader(grp.id);
  });

  const body = $('lootProfilesBody');
  body.querySelectorAll('input[data-lp]').forEach(inp => {
    inp.oninput = () => {
      const key = inp.dataset.lp;
      const row = body.querySelector(`[data-lp-row="${CSS.escape(key)}"]`);
      if (row) {
        const anyMod = [...row.querySelectorAll('input')].some(i => Math.abs(i.valueAsNumber - 1) > 1e-6);
        row.classList.toggle('is-modified', anyMod);
        const rst = row.querySelector('[data-lp-reset]');
        if (rst) rst.hidden = !anyMod;
        const grp = PROFILE_GROUPS.find(g => g.keys.includes(key));
        if (grp) updateLootProfileGroupHeader(grp.id);
      }
      renderLootCalculator();
    };
  });

  body.querySelectorAll('[data-lp-reset]').forEach(btn => {
    btn.onclick = () => {
      const key = btn.dataset.lpReset;
      const row = body.querySelector(`[data-lp-row="${CSS.escape(key)}"]`);
      if (row) {
        row.querySelectorAll('input[data-lp]').forEach(inp => { inp.value = '1'; });
        row.classList.remove('is-modified');
      }
      btn.hidden = true;
      const grp = PROFILE_GROUPS.find(g => g.keys.includes(key));
      if (grp) updateLootProfileGroupHeader(grp.id);
      renderLootCalculator();
    };
  });

  body.querySelectorAll('[data-lp-group-reset]').forEach(btn => {
    btn.onclick = () => {
      const grpId = btn.dataset.lpGroupReset;
      const grp = PROFILE_GROUPS.find(g => g.id === grpId);
      if (!grp) return;
      const card = $(grp.cardId);
      if (!card) return;
      card.querySelectorAll('input[data-lp]').forEach(inp => { inp.value = '1'; });
      card.querySelectorAll('.loot-prof-row').forEach(r => r.classList.remove('is-modified'));
      card.querySelectorAll('[data-lp-reset]').forEach(b => { b.hidden = true; });
      updateLootProfileGroupHeader(grpId);
      renderLootCalculator();
    };
  });
}

function renderLootCalculator() {
  if (!lootLoaded) return;
  const t = T();
  const cfg = collectLootConfig();
  const g = cfg.global;
  const c = cfg.categories;
  const mp = cfg.monsterProfiles;
  const aff = cfg.rareAffixScaling;

  const prof = k => mp[k] || { quantity: 1, rarity: 1, gold: 1, maps: 1, cards: 1, scarabs: 1 };

  const gold = (...parts) => parts.reduce((v, p) => v * p.gold * p.quantity,
    g.gold * (g.goldUsesGlobalQuantity ? g.quantity : 1));
  const pNorm = prof('normal');
  const pRare = prof('rare');
  const pUniq = prof('unique');
  const pMapBoss = prof('map_boss');
  const pUber = prof('uber_boss');

  const effAff = aff.enabled ? Math.max(0, 4 - (aff.minAffixes || 0)) : 0;

  const indScb = cfg.independentMultipliers?.scarabs ?? c.scarabs ?? 1;
  const scenarios = [
    {
      title: t.lCalcNormal,
      tone: 'is-normal',
      gold: gold(pNorm),
      iiq: g.quantity * pNorm.quantity,
      iir: g.rarity * pNorm.rarity,
      maps: g.maps * pNorm.maps,
      scarabs: indScb * pNorm.scarabs
    },
    {
      title: t.lCalcRare4,
      tone: 'is-rare',
      gold: gold(pRare) * (1 + effAff * aff.iiqPerAffix) * (1 + effAff * aff.goldPerAffix),
      iiq: g.quantity * pRare.quantity * (1 + effAff * aff.iiqPerAffix),
      iir: g.rarity * pRare.rarity * (1 + effAff * aff.iirPerAffix),
      maps: g.maps * pRare.maps,
      scarabs: indScb * pRare.scarabs * (1 + effAff * aff.scarabsPerAffix)
    },
    {
      title: t.lCalcMapBoss,
      tone: 'is-boss',
      gold: gold(pUniq, pMapBoss),
      iiq: g.quantity * pUniq.quantity * pMapBoss.quantity,
      iir: g.rarity * pUniq.rarity * pMapBoss.rarity,
      maps: g.maps * pUniq.maps * pMapBoss.maps,
      scarabs: indScb * pUniq.scarabs * pMapBoss.scarabs
    },
    {
      title: t.lCalcUber,
      tone: 'is-uber',
      gold: gold(pUniq, pUber),
      iiq: g.quantity * pUniq.quantity * pUber.quantity,
      iir: g.rarity * pUniq.rarity * pUber.rarity,
      maps: g.maps * pUniq.maps * pUber.maps,
      scarabs: indScb * pUniq.scarabs * pUber.scarabs
    }
  ];

  const grid = $('lootCalcGrid');
  grid.replaceChildren();
  const node = (tag, css, text) => {
    const el = document.createElement(tag);
    if (css) el.className = css;
    if (text != null) el.textContent = text;
    return el;
  };
  for (const s of scenarios) {
    const col = node('div', 'loot-live-col ' + s.tone);
    const header = node('div', 'loot-live-col-hdr');
    const dot = node('span', 'loot-live-dot');
    dot.setAttribute('aria-hidden', 'true');
    header.append(dot, node('h4', '', s.title));
    const metrics = node('div', 'loot-live-metrics');
    for (const [label, v] of [['IIQ', s.iiq], ['IIR', s.iir], [t.lGGold, s.gold], [t.lCalcMaps, s.maps], [t.lKScarabs, s.scarabs]]) {
      const row = node('div', 'loot-live-kv');
      const cls = v > 1.001 ? 'boosted' : (v < 0.999 ? 'nerfed' : '');
      row.append(node('span', '', label), node('strong', 'val ' + cls, '×' + v.toFixed(2)));
      metrics.append(row);
    }
    col.append(header, metrics);
    grid.append(col);
  }
}

function renderLootQuickDangerChips() {
  const el = $('lQuickDangerChips');
  el.innerHTML = POPULAR_DANGER_MODS.map(m => {
    const active = m.pattern in lootDangerMods;
    const label = lang === 'en' ? m.en : m.ru;
    return `<button type="button" class="qchip ${active ? 'active' : ''}" data-qdanger="${esc(m.pattern)}">+ ${esc(label)}</button>`;
  }).join('');
  el.querySelectorAll('[data-qdanger]').forEach(btn => {
    btn.onclick = () => {
      const pat = btn.dataset.qdanger;
      if (!(pat in lootDangerMods) && !validNumbers([$('lDangerMult')])) return;
      const mult = $('lDangerMult').valueAsNumber;
      if (pat in lootDangerMods) delete lootDangerMods[pat];
      else lootDangerMods[pat] = mult;
      renderLootQuickDangerChips();
      renderLootDangerMods();
      updateLootCardBadges();
    };
  });
}

function renderLootDangerMods() {
  const el = $('lDangerList');
  const keys = Object.keys(lootDangerMods);
  if (keys.length === 0) {
    el.innerHTML = `<span class="loot-danger-empty">${esc(T().lDangerEmpty)}</span>`;
    return;
  }
  el.innerHTML = keys.map(k => `
    <span class="danger-chip">
      <span>${esc(k)}</span>
      <strong class="loot-danger-val">×${lootDangerMods[k]}</strong>
      <button type="button" data-del-danger="${esc(k)}">×</button>
    </span>`).join('');
  el.querySelectorAll('[data-del-danger]').forEach(btn => {
    btn.onclick = () => {
      delete lootDangerMods[btn.dataset.delDanger];
      renderLootQuickDangerChips();
      renderLootDangerMods();
      updateLootCardBadges();
    };
  });
}

// ===== TIER PRESETS & LIVE PREVIEW =====
function renderTierPresets() {
  const t = T();
  const sets = [
    ['tierPresetsCurr', 'lTierCurrThresh', [[0.5, t.lTpT0], [5, t.lTpT01], [25, t.lTpRare]]],
    ['tierPresetsCard', 'lTierCardThresh', [[0.00005, t.lTpT0], [0.0005, t.lTpVeryRare], [0.003, t.lTpRare]]],
    ['tierPresetsScarab', 'lTierScarabThresh', [[30, t.lTpT0], [100, t.lTpVeryRare], [300, t.lTpRare]]],
    ['tierPresetsUniq', 'lTierUniqThresh', [[0.003, t.lTpT0], [0.02, t.lTpT01], [0.08, t.lTpRare]]]
  ];
  sets.forEach(([cid, targetId, opts]) => {
    const el = $(cid);
    el.innerHTML = opts.map(([v, lbl]) =>
      `<button type="button" class="qchip loot-tp-btn" data-tp-target="${targetId}" data-tp-val="${v}" title="≤ ${v}">${esc(lbl)}</button>`
    ).join('');
    el.querySelectorAll('button').forEach(b => {
      b.onclick = () => {
        const inp = $(b.dataset.tpTarget);
        if (!inp) return;
        inp.value = b.dataset.tpVal;
        inp.dispatchEvent(new Event('input', { bubbles: true }));
        scheduleTierPreview();
      };
    });
  });
  updateTierPresetChips();
}

function updateTierPresetChips() {
  document.querySelectorAll('#panelLoot [data-tp-target]').forEach(btn => {
    const cur = Number($(btn.dataset.tpTarget)?.value);
    const val = Number(btn.dataset.tpVal);
    btn.classList.toggle('active', !isNaN(cur) && Math.abs(cur - val) < 1e-9);
  });
}

function updateTierHighlights() {
  const t = T();
  const pairs = [
    ['tierCardCurr', 'lTierCurrMult', 'curr'],
    ['tierCardCard', 'lTierCardMult', 'card'],
    ['tierCardScarab', 'lTierScarabMult', 'scarab'],
    ['tierCardUniq', 'lTierUniqMult', 'uniq']
  ];
  let modCount = 0;
  pairs.forEach(([cardId, multId, resetKey]) => {
    const v = Number($(multId)?.value ?? 1);
    const isMod = !isNaN(v) && Math.abs(v - 1.0) > 1e-6;
    if (isMod) modCount++;
    $(cardId)?.classList.toggle('is-modified', isMod);
    const rng = document.querySelector(`[data-tier-range="${multId}"]`);
    const overBadge = document.querySelector(`[data-tier-over="${multId}"]`);
    if (rng) {
      const min = Number(rng.min || 0);
      const max = Number(rng.max || 10);
      const over = Number.isFinite(v) && v > max + 1e-6;
      if (Number.isFinite(v)) rng.value = String(Math.max(min, Math.min(max, v)));
      rng.classList.toggle('is-over-max', over);
      if (overBadge) {
        overBadge.hidden = !over;
        overBadge.textContent = over ? LTU().overRangeBadge(v) : '';
      }
    }
    const rst = document.querySelector(`[data-tier-reset="${resetKey}"]`);
    if (rst) rst.hidden = !isMod;
  });
  const tpMod = ['lTpCurr', 'lTpCard', 'lTpUniq'].filter(id => Number($(id)?.value ?? 0) > 1e-6).length;
  modCount += tpMod;
  const tiersCard = $('lootTiersCard');
  if (tiersCard) tiersCard.classList.toggle('is-changed', modCount > 0);
  const tiersBadge = $('lootTiersBadge');
  if (tiersBadge) {
    tiersBadge.className = `badge ${modCount > 0 ? 'ok' : ''}`;
    tiersBadge.textContent = modCount > 0 ? t.lStatusActiveN(modCount) : t.lStatusVanilla;
  }
  updateTierPresetChips();
}

function scheduleTierPreview() {
  updateTierHighlights();
  lootTierRequests.schedule(fetchTierPreview, 180);
}

async function fetchTierPreview() {
  const thresholds = ['lTierCurrThresh', 'lTierCardThresh', 'lTierScarabThresh', 'lTierUniqThresh'].map(id => $(id));
  if (!validNumbers(thresholds, false)) return;
  const [curr, card, scarab, uniq] = thresholds.map(el => el.valueAsNumber);
  const current = lootTierRequests.begin();
  const res = await apiRequest(`/api/loot/tier-preview?curr=${curr}&card=${card}&scarab=${scarab}&uniq=${uniq}`, undefined, current);
  if (!current() || !res.ok) return;
  lootTierPreviewData = res.data;
  renderTierPreview();
}

function renderTierPreview() {
  if (!lootTierPreviewData) return;
  const ltu = LTU();
  const d = lootTierPreviewData;
  const apply = (countId, previewId, info) => {
    const count = info?.count || 0;
    const samples = info?.samples || [];
    const cntEl = $(countId);
    if (cntEl) cntEl.textContent = ltu.itemsN(count);
    const pvEl = $(previewId);
    if (pvEl) {
      const full = samples.join(', ') + (count > samples.length ? '…' : '');
      pvEl.textContent = count > 0 ? full : ltu.tierEmpty;
      pvEl.title = count > 0 ? full : ltu.tierEmpty;
    }
  };
  apply('tierCountCurr', 'tierPreviewCurr', d.currency);
  apply('tierCountCard', 'tierPreviewCard', d.card);
  apply('tierCountScarab', 'tierPreviewScarab', d.scarab);
  apply('tierCountUniq', 'tierPreviewUniq', d.unique);
}

function collectLootConfig() {
  const monsterProfiles = {};
  lootProfileKeys.forEach(key => {
    const profile = {};
    const row = $('lootProfilesBody').querySelector('[data-lp-row="' + CSS.escape(key) + '"]');
    if (!row) return;
    row.querySelectorAll('[data-field]').forEach(input => {
      profile[input.dataset.field] = input.valueAsNumber;
    });
    monsterProfiles[key] = profile;
  });

  const numOr = (id, def) => {
    const v = $(id)?.valueAsNumber;
    return Number.isFinite(v) ? v : def;
  };

  return {
    global: {
      quantity: numOr('lGQty', 1),
      rarity: numOr('lGRar', 1),
      gold: numOr('lGGold', 1),
      maps: numOr('lGMaps', 1),
      goldUsesGlobalQuantity: !!$('lGGoldUsesQ')?.checked,
      maxRandomDropsPerKill: numOr('lGRandomLimit', lootGlobalLimits.randomDefault),
      maxGoldPerKill: numOr('lGGoldLimit', lootGlobalLimits.goldDefault),
      currencyMore: 1,
      areaIiqBonusPct: Math.round(numOr('lGAreaIiq', 0)),
      areaIirBonusPct: Math.round(numOr('lGAreaIir', 0))
    },
    categories: {
      currency: numOr('lKCurr', 1),
      gems: numOr('lKGems', 1),
      flasks: numOr('lKFlasks', 1),
      equipment: numOr('lKEquip', 1),
      cards: 1,
      scarabs: 1,
      recoveryFlasks: numOr('lKFRec', 1),
      utilityFlasks: numOr('lKFUtil', 1),
      tinctures: numOr('lKFTinc', 1)
    },
    independentMultipliers: {
      currency: numOr('lIndCurr', 1),
      uniques: numOr('lIndUniq', 1),
      gems: numOr('lIndGems', 1),
      flasks: numOr('lIndFlasks', 1),
      equipment: numOr('lIndEquip', 1),
      divinationCards: numOr('lIndCards', 1),
      scarabs: numOr('lIndScarabs', 1)
    },
    monsterProfiles,
    rareAffixScaling: {
      enabled: $('lAffixEnabled').checked,
      minAffixes: $('lAffixMin').valueAsNumber,
      // Convert percents back to decimal fractions
      iiqPerAffix: numOr('lAffixIiq', 0) / 100.0,
      iirPerAffix: numOr('lAffixIir', 0) / 100.0,
      goldPerAffix: numOr('lAffixGold', 0) / 100.0,
      cardsPerAffix: numOr('lAffixCards', 0) / 100.0,
      scarabsPerAffix: numOr('lAffixScarabs', 0) / 100.0,
      dangerousMods: { ...lootDangerMods }
    },
    chests: {
      chestMultiplier: numOr('lChestQty', 1),
      strongboxMultiplier: numOr('lStrongboxQty', 1),
      vaalVesselMultiplier: numOr('lVaalQty', 1),
      smugglersCacheMultiplier: numOr('lSmugglersCacheQty', 1),
      heistChestMultiplier: numOr('lHeistChestQty', 1),
      leagueChestMultiplier: numOr('lLeagueChestQty', 1)
    },
    tierBoosts: {
      rareCurrency: { maxBaseWeight: numOr('lTierCurrThresh', 5), multiplier: numOr('lTierCurrMult', 1) },
      rareCards: { maxBaseWeight: numOr('lTierCardThresh', 100), multiplier: numOr('lTierCardMult', 1) },
      rareScarabs: { maxBaseWeight: numOr('lTierScarabThresh', 100), multiplier: numOr('lTierScarabMult', 1) },
      rareUniques: { maxBaseWeight: numOr('lTierUniqThresh', 0.02), multiplier: numOr('lTierUniqMult', 1) }
    },
    tierPicks: {
      currencyStrength: numOr('lTpCurr', 0),
      cardStrength: numOr('lTpCard', 0),
      uniqueStrength: numOr('lTpUniq', 0)
    }
  };
}

function setLootItemCat(cat, persist = true) {
  const valid = ['currency', 'card', 'scarab', 'unique'].includes(cat) ? cat : 'currency';
  lootItemCat = valid;
  if (persist && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'lootItemCat', valid);
}

// ===== SUB 3: SINGLE ITEMS & SOURCES =====
function renderLootItemCatPills() {
  const t = T();
  const cats = [
    ['currency', t.lCatCurrency, lootCounts.currency || 0],
    ['card', t.lCatCard, lootCounts.card || 0],
    ['scarab', t.lCatScarab, lootCounts.scarab || 0],
    ['unique', t.lCatUnique, lootCounts.unique || 0]
  ];
  const host = $('lootItemCatFilters');
  const focused = host.contains(document.activeElement);
  const controls = cats.map(([v, label, cnt]) => {
    const active = lootItemCat === v;
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'loot-seg-btn' + (active ? ' active' : '');
    button.dataset.licat = v;
    button.id = 'lootCat-' + v;
    if (active) $('lootItemList').setAttribute('aria-labelledby', button.id);
    button.setAttribute('role', 'tab');
    button.setAttribute('aria-selected', String(active));
    button.setAttribute('aria-controls', 'lootItemList');
    button.tabIndex = active ? 0 : -1;
    const name = document.createElement('span');
    const count = document.createElement('span');
    name.textContent = label;
    count.className = 'cnt';
    count.textContent = '(' + cnt + ')';
    button.append(name, count);
    button.onclick = () => {
      setLootItemCat(v, true);
      renderLootItemCatPills();
      host.querySelector('[aria-selected="true"]')?.focus({ preventScroll: true });
      fetchLootCatalog();
    };
    return button;
  });
  host.replaceChildren(...controls);
  if (focused) controls.find(btn => btn.tabIndex === 0)?.focus({ preventScroll: true });
  host.onkeydown = e => {
    const i = controls.indexOf(e.target);
    const next = { ArrowLeft: i - 1, ArrowRight: i + 1, Home: 0, End: controls.length - 1 }[e.key];
    if (i === -1 || next === undefined) return;
    e.preventDefault();
    controls[(next + controls.length) % controls.length].click();
  };
}

function scheduleLootCatalogSearch() {
  lootSearchRequests.schedule(fetchLootCatalog, 160);
}

const lootExpandedUniques = new Set();
let lootAreaLevel = 83;
let lootSummary = null;
const LOOT_ZONE_PRESETS = [68, 75, 83, 85];

function fmtLootPct(p) {
  if (p === null || p === undefined || isNaN(p)) return '—';
  if (p === 0) return '0%';
  const s = p >= 10 ? p.toFixed(1) : p >= 1 ? p.toFixed(2) : p >= 0.01 ? p.toFixed(3) : p.toPrecision(2);
  return s + '%';
}

function fmtLootOneInN(n) {
  if (n === null || n === undefined || isNaN(n)) return '—';
  if (n >= 100) return Math.round(n).toLocaleString('en-US').replace(/,/g, ' ');
  return n >= 10 ? n.toFixed(0) : n.toFixed(1);
}

function fmtLootMult(v) {
  if (v === null || v === undefined || isNaN(v)) return '?';
  if (Math.abs(v) >= 100) return String(Math.round(v));
  return String(Math.round(v * 1000) / 1000);
}

// "было % → стало %  (1 из N → 1 из M)"
function buildLootChanceHtml(c) {
  const t = T();
  if (!c) return `<span class="lc-none">—</span>`;
  if (!c.inPool) return `<span class="lc-none" title="${esc(t.lNotInPool(lootAreaLevel))}">${esc(t.lNotInPoolShort)}</span>`;
  // Even untouched items change their share when the pool denominator changes.
  const changed = fmtLootPct(c.baseChancePct) !== fmtLootPct(c.effectiveChancePct)
    || fmtLootOneInN(c.baseOneInN) !== fmtLootOneInN(c.effectiveOneInN);
  const cls = !changed ? '' : (c.effectiveChancePct > c.baseChancePct ? 'up' : 'down');
  const tip = t.lBreakdown(c.baseWeight, c.tierMult, c.individualMult, c.effectiveMult);
  const arrow = changed
    ? `<span class="lc-old">${fmtLootPct(c.baseChancePct)}</span><span class="lc-arrow">→</span><span class="lc-new ${cls}">${fmtLootPct(c.effectiveChancePct)}</span>`
    : `<span class="lc-new">${fmtLootPct(c.baseChancePct)}</span>`;
  const oneTo = c.effectiveOneInN != null ? t.lOneIn(fmtLootOneInN(c.effectiveOneInN)) : '—';
  const one = changed
    ? `${t.lOneIn(fmtLootOneInN(c.baseOneInN))} → ${oneTo}`
    : t.lOneIn(fmtLootOneInN(c.baseOneInN));
  return `<div class="lc-box" title="${esc(tip)}">
    <div class="lc-pct">${arrow}</div>
    <div class="lc-one">(${one})</div>
    <div class="lc-formula">${esc(tip)}</div>
  </div>`;
}

function buildLvlBadgeHtml(c) {
  const t = T();
  if (!c?.dropLevel) return '';
  const warn = c.dropLevel > lootAreaLevel;
  return `<span class="lvl-badge ${warn ? 'warn' : ''}" title="${esc(warn ? t.lLvlWarn(c.dropLevel, lootAreaLevel) : t.lLvlOk(c.dropLevel))}">${warn ? '⚠ ' : ''}${t.lvl} ${c.dropLevel}+</span>`;
}

function buildSourceBadgesHtml(w) {
  const t = T();
  const out = [];
  const on = v => v !== null && v !== undefined && Math.abs(v - 1) > 1e-6;
  if (on(w.monsterKillFactor)) {
    const rarity = { rare_up: t.lRarRareUp, unique_boss: t.lRarUniqueBoss, boss: t.lRarBoss }[w.monsterRarity];
    const r = rarity ? ` (${rarity})` : '';
    out.push(`${t.lSrcMonsters}${r} ×${fmtLootMult(w.monsterKillFactor)}`);
  }
  if (on(w.strongboxFactor)) out.push(`${t.lSrcStrongboxShort} ×${fmtLootMult(w.strongboxFactor)}`);
  if (on(w.containerFactor)) out.push(`${t.lSrcContainerShort} ×${fmtLootMult(w.containerFactor)}`);
  return out.map(s => `<span class="src-badge">${esc(s)}</span>`).join('');
}

function buildSourceChancesHtml(c) {
  const t = T();
  if (!c || !c.sources) return '';
  const names = { mobs: t.lSrcMonsters, strongbox: t.lSrcStrongboxShort, container: t.lSrcContainerShort };
  return `<div class="lsrc-chances">` + Object.keys(c.sources).map(k => {
    const s = c.sources[k];
    const oneStr = s.effectiveOneInN != null ? ` (${t.lOneIn(fmtLootOneInN(s.effectiveOneInN))})` : '';
    return `<span>${esc(names[k] || k)}: <b>${fmtLootPct(s.effectiveChancePct)}</b>${oneStr}</span>`;
  }).join('') + `</div>`;
}

function renderLootZoneSwitch() {
  const box = $('lootZoneBtns');
  if (!box) return;
  box.innerHTML = LOOT_ZONE_PRESETS.map(v =>
    `<button type="button" class="qchip ${v === lootAreaLevel ? 'active' : ''}" data-zone="${v}">${v}</button>`).join('');
  box.querySelectorAll('[data-zone]').forEach(b => b.onclick = () => setLootAreaLevel(Number(b.dataset.zone)));
}

function setLootAreaLevel(v) {
  if (isNaN(v)) return;
  lootAreaLevel = Math.max(1, Math.min(100, Math.round(v)));
  $('lootZoneInput').value = lootAreaLevel;
  renderLootZoneSwitch();
  fetchLootCatalog();
}

async function fetchLootCatalog() {
  if (lootItemCat === 'unique') ensureLootUniqueArtMap();
  const q = $('lootItemSearch').value.trim();
  const onlyMod = $('lootOnlyModified').checked ? '1' : '0';
  const onlyDrop = $('lootOnlyDroppable').checked ? '1' : '0';
  const sort = $('lootItemSort').value || 'rare';
  const current = lootSearchRequests.begin();
  const res = await apiRequest(`/api/loot/catalog?cat=${encodeURIComponent(lootItemCat)}&q=${encodeURIComponent(q)}&onlyMod=${onlyMod}&onlyDroppable=${onlyDrop}&sort=${encodeURIComponent(sort)}&limit=120&areaLevel=${lootAreaLevel}`, undefined, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  lootCatalogItems = data.items || [];
  lootCatalogTotal = data.total || 0;
  lootSummary = data.summary || lootSummary;
  renderLootCatalogList();
}

function renderLootCatalogList() {
  const t = T();
  const ltu = LTU();
  const showIds = $('lootShowIds').checked;
  $('lootItemCountInfo').textContent = t.uCount(lootCatalogItems.length, lootCatalogTotal);
  const el = $('lootItemList');
  renderLootZoneSwitch();

  if (lootCatalogItems.length === 0) {
    el.innerHTML = `<div class="loot-empty">${esc(t.lItemsEmpty)}</div>`;
    return;
  }

  if (lootItemCat === 'unique') {
    el.innerHTML = `
      <table class="loot-catalog-table">
        <thead>
          <tr>
            <th>${esc(ltu.thItem)}</th>
            <th>${esc(ltu.thChance)}</th>
            <th class="loot-th-ctrl">${esc(ltu.thControl)}</th>
          </tr>
        </thead>
        <tbody>
          ${lootCatalogItems.map(u => {
            const w = u.weights || {};
            const c = u.chance;
            const open = lootExpandedUniques.has(u.key);
            const gv = w.globalFactor ?? '';
            return `
              <tr class="loot-cat-row${u.modified ? ' modified' : ''}" data-lu-key="${esc(u.key)}" data-saved-global="${gv}">
                <td>
                  <div class="loot-cell-item">
                    ${lootRowIconHtml('unique', u, 32)}
                    <div class="loot-item-info">
                      <div class="loot-item-title-line">
                        <span class="loot-item-name is-unique">${esc(u.name)}</span>
                        <span class="loot-item-sub">${esc(u.baseName)}${bossEditor.badge(u.bossSources)}</span>
                      </div>
                      <div class="loot-item-meta">
                        ${buildLvlBadgeHtml(c)}
                        ${buildSourceBadgesHtml(w)}
                      </div>
                      ${showIds ? `<div class="mod-id">${esc(u.baseTypeId || u.key)}</div>` : ''}
                    </div>
                  </div>
                </td>
                <td class="loot-cell-chance">${buildLootChanceHtml(c)}</td>
                <td class="loot-cell-edit">
                  <div class="loot-edit-row">
                    <span class="loot-edit-lbl">${esc(t.lSrcGlobalShort)}</span>
                    <input type="number" class="input-sm" step="any" min="0" max="1000000" data-lu-f="globalFactor" value="${gv}" placeholder="1.0">
                    <button type="button" class="btn sm loot-apply-btn" data-lu-save="${esc(u.key)}" title="${esc(t.apply)}" aria-label="${esc(t.apply)}">✓</button>
                    <button type="button" class="btn sm loot-src-btn${open ? ' is-open' : ''}" data-lu-toggle="${esc(u.key)}">${esc(t.lSources)} ${open ? '▴' : '▾'}</button>
                    ${u.modified ? `<button type="button" class="btn sm loot-row-reset" data-lu-reset="${esc(u.key)}" title="${esc(t.lResetRow)}" aria-label="${esc(t.lResetRow)}">↺</button>` : '<span class="lrow-reset-ph" aria-hidden="true"></span>'}
                  </div>
                </td>
              </tr>
              <tr class="loot-src-tr${open ? '' : ' hidden'}" data-lu-src-for="${esc(u.key)}">
                <td colspan="3">
                  <div class="loot-src-panel">
                    <div class="loot-src-inline">
                      <div class="loot-src-box">
                        <label>${esc(t.lSrcMonsters)}</label>
                        <div class="loot-src-mob-row">
                          <input type="number" step="0.0001" min="0" max="1000000" data-lu-f="monsterKillFactor" value="${w.monsterKillFactor ?? ''}" placeholder="—">
                          <select data-lu-f="monsterRarity">
                            <option value="any" ${(w.monsterRarity || 'any') === 'any' ? 'selected' : ''}>${esc(t.lRarAny)}</option>
                            <option value="rare_up" ${w.monsterRarity === 'rare_up' ? 'selected' : ''}>${esc(t.lRarRareUp)}</option>
                            <option value="unique_boss" ${w.monsterRarity === 'unique_boss' ? 'selected' : ''}>${esc(t.lRarUniqueBoss)}</option>
                            <option value="boss" ${w.monsterRarity === 'boss' ? 'selected' : ''}>${esc(t.lRarBoss)}</option>
                          </select>
                        </div>
                      </div>
                      <div class="loot-src-box">
                        <label>${esc(t.lSrcStrongbox)}</label>
                        <input type="number" step="0.0001" min="0" max="1000000" data-lu-f="strongboxFactor" value="${w.strongboxFactor ?? ''}" placeholder="—">
                      </div>
                      <div class="loot-src-box">
                        <label>${esc(t.lSrcContainer)}</label>
                        <input type="number" step="0.0001" min="0" max="1000000" data-lu-f="containerFactor" value="${w.containerFactor ?? ''}" placeholder="—">
                      </div>
                    </div>
                    ${buildSourceChancesHtml(c)}
                    <div class="lrow-hint">${esc(t.lSrcHint)}</div>
                  </div>
                </td>
              </tr>`;
          }).join('')}
        </tbody>
      </table>`;

    el.querySelectorAll('[data-lu-save]').forEach(btn => {
      btn.onclick = () => saveLootUniqueRow(btn.dataset.luSave);
    });
    el.querySelectorAll('[data-lu-reset]').forEach(btn => {
      btn.onclick = () => saveLootUniqueRow(btn.dataset.luReset, true);
    });
    el.querySelectorAll('[data-lu-toggle]').forEach(btn => {
      btn.onclick = () => {
        const key = btn.dataset.luToggle;
        if (lootExpandedUniques.has(key)) lootExpandedUniques.delete(key); else lootExpandedUniques.add(key);
        const srcRow = el.querySelector(`tr[data-lu-src-for="${CSS.escape(key)}"]`);
        const isOpen = lootExpandedUniques.has(key);
        if (srcRow) srcRow.classList.toggle('hidden', !isOpen);
        btn.classList.toggle('is-open', isOpen);
        btn.textContent = `${T().lSources} ${isOpen ? '▴' : '▾'}`;
      };
    });
    el.querySelectorAll('tr.loot-cat-row[data-lu-key]').forEach(row => {
      const key = row.dataset.luKey;
      const srcRow = el.querySelector(`tr[data-lu-src-for="${CSS.escape(key)}"]`);
      const fields = [...row.querySelectorAll('[data-lu-f]'), ...(srcRow ? srcRow.querySelectorAll('[data-lu-f]') : [])];
      const itemName = row.querySelector('.loot-item-name')?.textContent || key;
      const names = { globalFactor: t.lSrcGlobalShort, monsterKillFactor: t.lSrcMonsters, strongboxFactor: t.lSrcStrongbox,
        containerFactor: t.lSrcContainer, monsterRarity: ltu.rarityLabel };
      for (const f of fields) f.setAttribute('aria-label', itemName + ' · ' + names[f.dataset.luF]);
      if (globalThis.bsSprites) row.querySelector('[data-lu-save]')?.replaceChildren(bsSprites.glyph('check', 17));
      const draft = lootUniqueDrafts.get(key);
      if (draft) fields.forEach(fld => { if (draft[fld.dataset.luF] !== undefined) fld.value = draft[fld.dataset.luF]; });
      const mark = () => {
        const item = lootCatalogItems.find(x => x.key === key);
        const saved = item?.weights || {};
        const cur = readUniqueRowWeights(key);
        const eq = (a, b) => (a ?? null) === (b ?? null);
        const dirty = !(eq(cur.globalFactor, saved.globalFactor) && eq(cur.monsterKillFactor, saved.monsterKillFactor)
          && eq(cur.strongboxFactor, saved.strongboxFactor) && eq(cur.containerFactor, saved.containerFactor)
          && (cur.monsterRarity || 'any') === (saved.monsterRarity || 'any'));
        if (dirty) lootUniqueDrafts.set(key, {
          ...Object.fromEntries(fields.map(fld => [fld.dataset.luF, fld.value])),
          invalid: fields.some(fld => !fld.validity.valid)
        });
        else lootUniqueDrafts.delete(key);
        globalThis.bsAdmin?.trackRow('loot', lootUniqueDrafts, key, item?.name || key, fields.map(field => {
            const name = field.dataset.luF;
            return [name, saved[name] ?? (name === 'monsterRarity' ? 'any' : ''), field.value];
        }));
        row.classList.toggle('dirty', dirty);
        row.querySelector('[data-lu-save]')?.classList.toggle('is-dirty', dirty);
        studioNav.refresh('loot');
      };
      row.classList.toggle('dirty', !!draft);
      row.querySelector('[data-lu-save]')?.classList.toggle('is-dirty', !!draft);
      fields.forEach(i => { i.addEventListener('input', mark); i.addEventListener('change', mark); });
      fields.filter(i => i.tagName === 'INPUT').forEach(i => i.addEventListener('keydown', e => {
        if (e.key === 'Enter') saveLootUniqueRow(key);
      }));
    });
    return;
  }

  const catCls = lootItemCat === 'card' ? 'is-card' : lootItemCat === 'scarab' ? 'is-scarab' : 'is-currency';
  el.innerHTML = `
    <table class="loot-catalog-table">
      <thead>
        <tr>
          <th>${esc(ltu.thItem)}</th>
          <th>${esc(ltu.thChance)}</th>
          <th class="loot-th-ctrl">${esc(ltu.thControl)}</th>
        </tr>
      </thead>
      <tbody>
        ${lootCatalogItems.map(item => {
          const c = item.chance;
          return `
            <tr class="loot-cat-row${item.modified ? ' modified' : ''}" data-li-id="${esc(item.id)}" data-saved-factor="${item.factor}" title="${esc(item.id)}">
              <td>
                <div class="loot-cell-item">
                  ${lootRowIconHtml(lootItemCat, item, 32)}
                  <div class="loot-item-info">
                    <div class="loot-item-title-line">
                      <span class="loot-item-name ${catCls}">${esc(item.name)}</span>
                    </div>
                    <div class="loot-item-meta">
                      <span class="loot-item-sub">${esc(t.lBaseWeight)}: <b title="${esc(item.baseWeight)}">${esc(fmtWeightVal(item.baseWeight))}</b></span>
                      ${buildLvlBadgeHtml(c)}
                      ${lootItemCat === 'card' ? buildCardScopeBadgeHtml(item.dropScope, item.dropSourceSummary) : ''}
                    </div>
                    ${showIds ? `<div class="mod-id">${esc(item.id)}</div>` : ''}
                  </div>
                </div>
              </td>
              <td class="loot-cell-chance">${buildLootChanceHtml(c)}</td>
              <td class="loot-cell-edit">
                <div class="loot-edit-row">
                  <span class="loot-edit-lbl">${esc(t.lWeightShort)}</span>
                  <input type="number" class="input-sm" step="any" min="0" max="1000000" data-li-val="${esc(item.id)}" value="${item.factor}">
                  <button type="button" class="btn sm loot-apply-btn" data-li-save="${esc(item.id)}" title="${esc(t.apply)}" aria-label="${esc(t.apply)}">✓</button>
                  <button type="button" class="btn sm danger" data-li-zero="${esc(item.id)}">${esc(t.uDropOff)}</button>
                  ${item.modified ? `<button type="button" class="btn sm loot-row-reset" data-li-one="${esc(item.id)}" title="${esc(t.lResetRow)}" aria-label="${esc(t.lResetRow)}">↺</button>` : '<span class="lrow-reset-ph" aria-hidden="true"></span>'}
                </div>
              </td>
            </tr>`;
        }).join('')}
      </tbody>
    </table>`;

  el.querySelectorAll('[data-li-save]').forEach(btn => {
    btn.onclick = () => {
      const id = btn.dataset.liSave;
      const inp = el.querySelector(`input[data-li-val="${CSS.escape(id)}"]`);
      if (inp && validNumbers([inp])) saveLootItemWeight(id, inp.valueAsNumber);
    };
  });
  el.querySelectorAll('[data-li-zero]').forEach(btn => {
    btn.onclick = () => saveLootItemWeight(btn.dataset.liZero, 0);
  });
  el.querySelectorAll('[data-li-one]').forEach(btn => {
    btn.onclick = () => saveLootItemWeight(btn.dataset.liOne, 1);
  });
  el.querySelectorAll('input[data-li-val]').forEach(inp => {
    const row = inp.closest('tr.loot-cat-row');
    const id = inp.dataset.liVal;
    const name = row.querySelector('.loot-item-name')?.textContent || id;
    inp.setAttribute('aria-label', name + ' · ' + ltu.factor);
    if (globalThis.bsSprites) row.querySelector('[data-li-save]')?.replaceChildren(bsSprites.glyph('check', 17));
    const draft = lootItemDrafts.get(id);
    if (draft) inp.value = draft.value;
    const highlight = dirty => {
      row.classList.toggle('dirty', dirty);
      row.querySelector('[data-li-save]')?.classList.toggle('is-dirty', dirty);
    };
    highlight(!!draft);
    inp.addEventListener('input', () => {
      const dirty = inp.valueAsNumber !== Number(row.dataset.savedFactor);
      if (dirty) lootItemDrafts.set(id, { value: inp.value });
      else lootItemDrafts.delete(id);
      globalThis.bsAdmin?.trackRow('loot', lootItemDrafts, id,
          name, [['weight', row.dataset.savedFactor, inp.value]]);
      highlight(dirty);
      studioNav.refresh('loot');
    });
    inp.addEventListener('keydown', e => {
      if (e.key === 'Enter' && validNumbers([inp])) saveLootItemWeight(id, inp.valueAsNumber);
    });
  });
}

async function saveLootItemWeight(id, factor) {
  if (!Number.isFinite(factor) || factor < 0 || factor > 1000000) return;
  const submitted = lootItemDrafts.get(id);
  const res = await postLootPart('/api/loot/item/save', { id, factor });
  if (res.ok) {
    if (lootItemDrafts.get(id) === submitted) lootItemDrafts.delete(id);
    studioNav.refresh('loot');
    await fetchLootCatalog(); // pool percentages of every row depend on this weight
    toast(T().lToastSaved);
  }
}

function readUniqueRowWeights(key) {
  const list = $('lootItemList');
  const row = list.querySelector(`tr[data-lu-key="${CSS.escape(key)}"]`);
  const srcRow = list.querySelector(`tr[data-lu-src-for="${CSS.escape(key)}"]`);
  const findField = f => row?.querySelector(`[data-lu-f="${f}"]`) || srcRow?.querySelector(`[data-lu-f="${f}"]`);
  const parseOpt = f => {
    const el = findField(f);
    if (!el) return null;
    return el.value === '' && !el.validity.badInput ? null : el.valueAsNumber;
  };
  return {
    globalFactor: parseOpt('globalFactor'),
    monsterKillFactor: parseOpt('monsterKillFactor'),
    monsterRarity: findField('monsterRarity')?.value || 'any',
    strongboxFactor: parseOpt('strongboxFactor'),
    containerFactor: parseOpt('containerFactor')
  };
}

async function saveLootUniqueRow(key, reset = false) {
  const list = $('lootItemList');
  const row = list.querySelector('tr[data-lu-key="' + CSS.escape(key) + '"]');
  const srcRow = list.querySelector('tr[data-lu-src-for="' + CSS.escape(key) + '"]');
  const inputs = [
    ...(row ? row.querySelectorAll('input[data-lu-f]') : []),
    ...(srcRow ? srcRow.querySelectorAll('input[data-lu-f]') : [])
  ];
  if (!reset && !validNumbers(inputs, true, () => true)) return;
  const submitted = lootUniqueDrafts.get(key);
  const weights = reset ? null : readUniqueRowWeights(key);
  const res = await postLootPart('/api/loot/unique/save', { key, weights });
  if (res.ok) {
    if (lootUniqueDrafts.get(key) === submitted) lootUniqueDrafts.delete(key);
    studioNav.refresh('loot');
    await fetchLootCatalog();
    toast(T().lToastSaved);
  }
}

function switchLootSub(sub, resetScroll = false, opts = {}) {
  const valid = document.querySelector(`[data-lsub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'categories';
  lootActiveSub = valid;
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'loot', valid);
  document.querySelectorAll('[data-lsub]').forEach(b => b.classList.toggle('active', b.dataset.lsub === valid));
  $('lootSubCategories').classList.toggle('hidden', valid !== 'categories');
  $('lootSubMonsters').classList.toggle('hidden', valid !== 'monsters');
  $('lootSubItems').classList.toggle('hidden', valid !== 'items');
  $('lootLiveSummaryCard')?.classList.toggle('hidden', valid === 'items' || valid === 'bosses');
  for (const id of ['btnSaveLoot', 'btnResetLoot']) $(id).classList.toggle('hidden', valid === 'bosses');
  $('lootSubBosses').classList.toggle('hidden', valid !== 'bosses');
  $('bsDropBosses').classList.toggle('hidden', valid !== 'bosses');
  if (!opts.skipLoad && studioNav.currentView() === 'loot') {
    window.bsTargeted?.activate();
    window.bsPolish?.activate('loot');
  }
  if (!opts.skipLoad && valid === 'bosses' && studioNav.currentView() === 'loot') bossEditor.load();
  if (resetScroll) {
    studioNav.positions.set('loot', 0);
    (window.bsViewport || window).scrollTo({ top: 0, behavior: 'auto' });
  }
}

function commitLootSectionBaseline(sectionKey, payloadSent, serverSaved, applyFn, collectFn, baseToastMsg, opts = null) {
  const liveAfter = collectFn();
  const editedInFlight = payloadSent != null && JSON.stringify(liveAfter) !== JSON.stringify(payloadSent);
  applyFn(serverSaved);
  const confirmedSection = collectFn();
  if (editedInFlight) {
    applyFn(liveAfter);
  }
  lootConfig = { ...(lootConfig || {}), [sectionKey]: confirmedSection };
  if (typeof qolSyncLootSaved === 'function') qolSyncLootSaved(sectionKey, confirmedSection);
  if (typeof studioNav?.patchBaseline === 'function') {
    studioNav.patchBaseline('qol', { [sectionKey]: confirmedSection });
  } else {
    studioNav.refresh('qol');
  }
  if (!opts?.silentToast) {
    const rem = typeof studioNav?.dirtyCount === 'function' ? studioNav.dirtyCount('qol') : 0;
    toast(rem > 0 ? `${baseToastMsg} ${LTU().unsavedRemain(rem)}` : baseToastMsg);
  }
}

function saveLootFullStackSection(opts = null) {
  return studioSaves.run('btnSaveFullStack', 'lootFullStackCard', () => submitLootFullStackSection(opts));
}

async function submitLootFullStackSection(opts) {
  const fields = $('lootFsGrid').querySelectorAll('input[type="number"]:not([hidden])');
  if (!validNumbers(fields)) return false;
  const payload = collectFullStackConfig();
  const headers = { 'Content-Type': 'application/json' };
  if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
  const res = await apiRequest('/api/loot/fullstack/save', {
    method: 'POST', headers,
    body: JSON.stringify(payload)
  });
  if (!res.ok) return false;
  const saved = res.data?.fullStackDrops || payload;
  commitLootSectionBaseline('fullStackDrops', payload, saved, applyFullStackInputs, collectFullStackConfig, LTU().fsSaved, opts);
  return true;
}

function saveLootAntiClutterSection(opts = null) {
  return studioSaves.run('btnSaveAntiClutter', 'lootAntiClutterCard', () => submitLootAntiClutterSection(opts));
}

async function submitLootAntiClutterSection(opts) {
  const fields = $('lootAntiClutterCard').querySelectorAll('input[type="number"]');
  if (!validNumbers(fields)) return false;
  const payload = collectAntiClutterConfig();
  const before = lootConfig?.antiClutter || {};
  if (payload.deleteFilterHidden && ['deleteFilterHidden','filterStrictness','useBalanceFilterWeights','deleteMinAreaLevel']
    .some(k => before[k] !== payload[k]) && !await bsConfirm(LTU().acConfirm + ' S' + payload.filterStrictness + '?')) return false;
  const headers = { 'Content-Type': 'application/json' };
  if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
  const res = await apiRequest('/api/loot/anticlutter/save', {
    method: 'POST', headers,
    body: JSON.stringify(payload)
  });
  if (!res.ok) return false;
  const saved = res.data?.antiClutter || payload;
  commitLootSectionBaseline('antiClutter', payload, saved, fillAntiClutterInputs, collectAntiClutterConfig, LTU().acSaved, opts);
  return true;
}

function saveLootSmartIdSection(opts = null) {
  return studioSaves.run('btnSaveSmartId', 'lootSiPanel', () => submitLootSmartIdSection(opts));
}

async function submitLootSmartIdSection(opts) {
  const fields = $('lootSiPanel').querySelectorAll('input[type="number"]');
  if (!validNumbers(fields)) return false;
  const payload = collectSmartIdentifyConfig();
  const headers = { 'Content-Type': 'application/json' };
  if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
  const res = await apiRequest('/api/loot/smartid/save', {
    method: 'POST', headers,
    body: JSON.stringify(payload)
  });
  if (!res.ok) return false;
  const saved = res.data?.smartIdentify || payload;
  commitLootSectionBaseline('smartIdentify', payload, saved, fillSmartIdentifyInputs, collectSmartIdentifyConfig, LTU().siSaved, opts);
  return true;
}

function wireLootEvents() {
  injectLootStaticIcons();
  document.querySelectorAll('[data-lsub]').forEach(btn => {
    btn.onclick = () => switchLootSub(btn.dataset.lsub, true);
  });

  ['lAffixEnabled', 'lAffixMin', 'lAffixIiq', 'lAffixIir', 'lAffixGold', 'lAffixCards', 'lAffixScarabs']
    .forEach(id => {
      const onAffixChange = () => {
        renderLootCalculator();
        updateLootCardBadges();
      };
      $(id).addEventListener('input', onAffixChange);
      $(id).addEventListener('change', onAffixChange);
    });

  document.querySelectorAll('#lootAffixParams [data-affix-range]').forEach(rng => {
    rng.addEventListener('input', () => {
      const inp = $(rng.dataset.affixRange);
      if (!inp) return;
      inp.value = rng.value;
      inp.dispatchEvent(new Event('input', { bubbles: true }));
    });
  });

  document.querySelectorAll('#lootAffixParams [data-affix-reset]').forEach(btn => {
    btn.onclick = () => {
      const inp = $(btn.dataset.affixReset);
      if (!inp) return;
      inp.value = '0';
      inp.dispatchEvent(new Event('input'));
    };
  });

  const resetGroupIds = ids => {
    ids.forEach(id => {
      const inp = $(id);
      if (inp) {
        if (inp.type === 'checkbox') inp.checked = false;
        else inp.value = String(inp.dataset.ldef ?? '1');
        inp.dispatchEvent(new Event('input', { bubbles: true }));
      }
    });
  };
  $('btnResetLootGlobal').onclick = () => resetGroupIds(['lGQty', 'lGRar', 'lGGold', 'lGMaps', 'lGAreaIiq', 'lGAreaIir', 'lGGoldUsesQ', 'lGRandomLimit', 'lGGoldLimit']);
  $('btnResetLootKinds').onclick = () => resetGroupIds(['lKCurr', 'lKGems', 'lKFlasks', 'lKEquip']);
  if ($('btnResetLootIndep')) $('btnResetLootIndep').onclick = () => resetGroupIds(['lIndCurr', 'lIndUniq', 'lIndGems', 'lIndFlasks', 'lIndEquip', 'lIndCards', 'lIndScarabs']);
  if ($('btnResetLootFlaskSub')) $('btnResetLootFlaskSub').onclick = () => resetGroupIds(['lKFRec', 'lKFUtil', 'lKFTinc']);
  ['lTpCurr', 'lTpCard', 'lTpUniq'].forEach(id => {
    $(id)?.addEventListener('input', updateTierHighlights);
  });

  ['lTierCurrThresh', 'lTierCardThresh', 'lTierScarabThresh', 'lTierUniqThresh',
   'lTierCurrMult', 'lTierCardMult', 'lTierScarabMult', 'lTierUniqMult']
    .forEach(id => $(id).addEventListener('input', scheduleTierPreview));

  document.querySelectorAll('#lootSubCategories [data-tier-range]').forEach(rng => {
    rng.addEventListener('input', () => {
      const inp = $(rng.dataset.tierRange);
      if (!inp) return;
      inp.value = rng.value;
      inp.dispatchEvent(new Event('input', { bubbles: true }));
    });
  });

  document.querySelectorAll('#lootSubCategories [data-tier-reset]').forEach(btn => {
    btn.onclick = () => {
      const map = { curr: 'lTierCurrMult', card: 'lTierCardMult', scarab: 'lTierScarabMult', uniq: 'lTierUniqMult' };
      const inp = $(map[btn.dataset.tierReset]);
      if (inp) {
        inp.value = '1';
        inp.dispatchEvent(new Event('input', { bubbles: true }));
        scheduleTierPreview();
      }
    };
  });

  $('btnAddDangerMod').onclick = () => {
    const pat = $('lDangerPattern').value.trim();
    if (!pat || !validNumbers([$('lDangerMult')])) return;
    const mult = $('lDangerMult').valueAsNumber;
    lootDangerMods[pat] = mult;
    $('lDangerPattern').value = '';
    renderLootQuickDangerChips();
    renderLootDangerMods();
    updateLootCardBadges();
  };
  ['lDangerPattern', 'lDangerMult'].forEach(id => {
    $(id).addEventListener('keydown', e => {
      if (e.key === 'Enter') $('btnAddDangerMod').click();
    });
  });

  $('btnAddFsOv').onclick = () => {
    const name = $('lFsOvName').value.trim();
    const rawRule = $('lFsOvRule').value.trim();
    const isGoldKey = /^gold$/i.test(name) || /^Metadata\/Items\/Currency\/GoldCoin$/i.test(name);
    const parsed = parseFullStackOverrideJs(rawRule, isGoldKey ? 50000 : 65535);
    if (!name || !parsed) {
      toast(LTU().fsOvBadInput, 'warn');
      return;
    }
    lootFsOverrides[name] = formatFullStackOverrideJs(parsed);
    $('lFsOvName').value = '';
    $('lFsOvRule').value = '';
    renderFullStackOverrides();
    updateFullStackCardState();
  };
  ['lFsOvName', 'lFsOvRule'].forEach(id => {
    $(id).addEventListener('keydown', e => {
      if (e.key === 'Enter') $('btnAddFsOv').click();
    });
  });
  $('lFsEnabled')?.addEventListener('change', () => {
    if (!lootLoaded) lootEarlyToggleEdits.set('lFsEnabled', !!$('lFsEnabled').checked);
    updateFullStackCardState();
  });
  $('btnSaveFullStack').onclick = () => saveLootFullStackSection();
  $('btnResetFullStack').onclick = async () => {
    if (!(await bsConfirm(LTU().fsResetConfirm))) return;
    const before = collectFullStackConfig();
    const res = await apiRequest('/api/loot/fullstack/reset', { method: 'POST' });
    if (!res.ok) return;
    const saved = res.data?.fullStackDrops || {};
    commitLootSectionBaseline('fullStackDrops', before, saved, applyFullStackInputs, collectFullStackConfig, LTU().fsResetDone);
  };

  ['lAcMergeEnabled', 'lAcMergeScrolls', 'lAcMergeBasic', 'lAcDeleteEnabled', 'lAcDryRun', 'lAcStrictness', 'lAcUseBalance'].forEach(id => {
    $(id).addEventListener('change', () => {
      if ($(id).checked && (id === 'lAcDryRun' || id === 'lAcDeleteEnabled')) {
        const other = id === 'lAcDryRun' ? 'lAcDeleteEnabled' : 'lAcDryRun';
        $(other).checked = false;
        if (!lootLoaded) lootEarlyToggleEdits.set(other, false);
      }
      if (!lootLoaded && (id === 'lAcMergeEnabled' || id === 'lAcDeleteEnabled' || id === 'lAcDryRun'))
        lootEarlyToggleEdits.set(id, !!$(id).checked);
      updateAntiClutterCardState();
    });
  });
  ['lAcMergeFactor', 'lAcMergeMinLvl', 'lAcDeleteMinLvl', 'lAcViewCells'].forEach(id => {
    $(id)?.addEventListener('input', updateAntiClutterCardState);
  });
  $('btnLAcJournal').onclick = async () => {
    const btn = $('btnLAcJournal');
    if (btn.disabled) return;
    btn.disabled = true;
    try {
      const res = await apiRequest('/api/loot/anticlutter/dry-run');
      acJournalRows = res.ok ? res.data?.rows || [] : null;
    } catch { acJournalRows = null; }
    finally { btn.disabled = false; renderAntiClutterJournal(); }
  };
  $('btnSaveAntiClutter').onclick = () => saveLootAntiClutterSection();
  $('btnResetAntiClutter').onclick = async () => {
    if (!(await bsConfirm(LTU().acResetConfirm))) return;
    const before = collectAntiClutterConfig();
    const res = await apiRequest('/api/loot/anticlutter/reset', { method: 'POST' });
    if (!res.ok) return;
    const saved = res.data?.antiClutter || {};
    commitLootSectionBaseline('antiClutter', before, saved, fillAntiClutterInputs, collectAntiClutterConfig, LTU().acResetDone);
  };

  renderSmartIdentifyWeights(LOOT_SI_PRESETS.balanced);
  renderSmartIdentifyPresets();
  ['lSiEnabled', 'lSiRare', 'lSiMagic', 'lSiUnique', 'lSiScore', 'lSiEmptySlot', 'lSiCompareUnique'].forEach(id => {
    $(id)?.addEventListener('change', () => {
      if (!lootLoaded && id === 'lSiEnabled')
        lootEarlyToggleEdits.set(id, !!$(id).checked);
      updateSmartIdentifyCardState();
    });
  });
  ['lSiMinLvl', 'lSiMinUpgrade'].forEach(id => {
    $(id)?.addEventListener('input', updateSmartIdentifyCardState);
  });
  $('btnSimSmartId').onclick = simulateSmartId;
  $('lSiClass').onchange = showSmartIdResult;
  $('lSiThird').onchange = showSmartIdResult;
  $('lSiThirdScore').oninput = showSmartIdResult;
  $('lSiBaseline').oninput = showSmartIdResult;
  $('btnSaveSmartId').onclick = () => saveLootSmartIdSection();
  $('btnResetSmartId').onclick = async () => {
    if (!(await bsConfirm(LTU().siResetConfirm))) return;
    const before = collectSmartIdentifyConfig();
    const res = await apiRequest('/api/loot/smartid/reset', { method: 'POST' });
    if (!res.ok) return;
    const saved = res.data?.smartIdentify || {};
    commitLootSectionBaseline('smartIdentify', before, saved, fillSmartIdentifyInputs, collectSmartIdentifyConfig, LTU().siResetDone);
  };

  function parseLootDraftNum(raw, allowEmpty = false) {
    const s = String(raw ?? '').trim().replace(/,/g, '.');
    if (s === '') return allowEmpty ? null : NaN;
    const n = Number(s);
    return Number.isFinite(n) && n >= 0 && n <= 1000000 ? n : NaN;
  }

  function saveLoot() {
    return studioSaves.run('btnSaveLoot', 'panelLoot', () => submitLoot());
  }

  async function submitLoot() {
    const fields = document.querySelectorAll('#lootSubMonsters input[type="number"]:not(#lDangerMult):not([hidden]):not([data-targeted] input), #lootSubCategories input[type="number"]:not([hidden]):not([data-polish] input)');
    if (!validNumbers(fields)) return;

    const pendingItems = [];
    for (const [id, draft] of lootItemDrafts.entries()) {
      const factor = parseLootDraftNum(draft?.value, false);
      if (!Number.isFinite(factor)) {
        const inp = $('lootItemList')?.querySelector(`input[data-li-val="${CSS.escape(id)}"]`);
        if (inp) inp.focus();
        toast((lang === 'ru' ? 'Проверьте вес предмета: ' : 'Check item weight: ') + id, 'warn');
        return;
      }
      pendingItems.push([id, draft, factor]);
    }

    const pendingUniques = [];
    for (const [key, draft] of lootUniqueDrafts.entries()) {
      if (draft?.invalid) {
        toast((lang === 'ru' ? 'Проверьте вес уникального предмета: ' : 'Check unique weight: ') + key, 'warn');
        return;
      }
      const g = parseLootDraftNum(draft?.globalFactor, true);
      const mk = parseLootDraftNum(draft?.monsterKillFactor, true);
      const sb = parseLootDraftNum(draft?.strongboxFactor, true);
      const ct = parseLootDraftNum(draft?.containerFactor, true);
      if ([g, mk, sb, ct].some(v => Number.isNaN(v))) {
        toast((lang === 'ru' ? 'Проверьте вес уникального предмета: ' : 'Check unique weight: ') + key, 'warn');
        return;
      }
      pendingUniques.push([key, draft, {
        globalFactor: g,
        monsterKillFactor: mk,
        monsterRarity: draft?.monsterRarity || 'any',
        strongboxFactor: sb,
        containerFactor: ct
      }]);
    }

    const bossBatch = bossEditor.prepareBatch();
    if (!bossBatch || !lootLoaded || !lootStamp) return false;
    const commitId = globalThis.crypto?.randomUUID?.() || (Date.now() + '-' + Math.random());
    const payload = collectLootConfig();
    const res = await apiRequest('/api/loot/save', {
      method: 'POST', headers: { 'Content-Type': 'application/json', 'X-BS-Loot-Batch': '1' },
      body: JSON.stringify({
        config: payload, lootStamp, commitId, bosses: bossBatch.bosses,
        items: pendingItems.map(([id, , factor]) => ({ id, factor })),
        uniques: pendingUniques.map(([key, , weights]) => ({ key, weights })),
      }),
      silentError: true
    });
    let data = res.data;
    if (!res.ok) {
      // A dropped response may hide an already committed write. Only this
      // operation's receipt is allowed to clear the submitted drafts.
      if (!res.status || res.status >= 500 || res.status === 200) {
        lootNeedsRead = true;
        const check = await apiRequest('/api/loot/config', { cache: 'no-store', sectionProbe: true, silentError: true });
        if (check.ok && check.data.commitId === commitId) data = check.data;
      }
      if (data?.commitId !== commitId) {
        if (res.status === 409) lootNeedsRead = true;
        const conflict = lang === 'ru' ? 'Лут изменился. Черновик сохранён. Отмена перечитает настройки сервера.'
          : 'Loot changed. Draft kept. Discard to reload the server settings.';
        toast(res.status === 409 ? conflict : (res.message || apiErrorMessage(res.status || 0)), 'err');
        return false;
      }
    }
    if (!data?.config || data.commitId !== commitId) {
      lootNeedsRead = true;
      toast(apiErrorMessage(0), 'err');
      return false;
    }
    updateLootStamp(data);
    lootNeedsRead = false;
    for (const [id, draft] of pendingItems) if (lootItemDrafts.get(id) === draft) lootItemDrafts.delete(id);
    for (const [key, draft] of pendingUniques) if (lootUniqueDrafts.get(key) === draft) lootUniqueDrafts.delete(key);
    const bossRefresh = bossBatch.commit();
    lootConfig = data.config;
    fillLootBalanceInputs(lootConfig);
    studioNav.baseline('loot');
    await Promise.all([fetchLootCatalog(), fetchTierPreview(), bossRefresh]);
    toast(T().lToastSaved);
    return true;
  }

  async function discardLoot() {
    if (!lootConfig || studioSaves.busy('btnSaveLoot')) return;
    if (lootNeedsRead) {
      const current = await apiRequest('/api/loot/config', { cache: 'no-store' });
      if (!current.ok) return;
      lootConfig = current.data.config;
      updateLootStamp(current.data);
      lootNeedsRead = false;
      if (lootActiveSub === 'bosses') await bossEditor.load();
    }
    bossEditor.discard();
    lootItemDrafts.clear();
    lootUniqueDrafts.clear();
    fillLootBalanceInputs(lootConfig);
    studioNav.baseline('loot');
    await fetchLootCatalog();
  }

  $('btnSaveLoot').onclick = saveLoot;

  $('btnResetLoot').onclick = async () => {
    if (!(await bsConfirm(lang === 'ru' ? 'Сбросить все настройки лута в ваниль?' : 'Reset all loot settings to vanilla?'))) return;
    const res = await postLootPart('/api/loot/reset');
    if (res.ok) {
      const data = res.data;
      bossEditor.discard();
      lootItemDrafts.clear();
      lootUniqueDrafts.clear();
      lootNeedsRead = false;
      lootConfig = data.config || {};
      fillLootInputs(lootConfig);
      studioNav.baseline('loot');
      if (typeof qolSyncLootSectionsBaseline === 'function') qolSyncLootSectionsBaseline();
      await Promise.all([fetchLootCatalog(), fetchTierPreview()]);
      toast(T().lToastReset);
    }
  };

  studioNav.register('loot', { save: saveLoot, discard: discardLoot });

  $('lootItemSearch').oninput = scheduleLootCatalogSearch;
  $('lootOnlyModified').onchange = fetchLootCatalog;
  $('lootOnlyDroppable').onchange = fetchLootCatalog;
  $('lootItemSort').onchange = fetchLootCatalog;
  $('lootShowIds').onchange = renderLootCatalogList;
  $('lootZoneInput').value = lootAreaLevel;
  $('lootZoneInput').onchange = () => {
    if (validNumbers([$('lootZoneInput')])) setLootAreaLevel($('lootZoneInput').valueAsNumber);
  };
  renderLootZoneSwitch();
}
