// Balance Studio V14-20 Sockets and affixes (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_SOCKETS_I18N = {
  ru: {
    btn: 'Гнёзда и свойства',
    title: 'Гнёзда и свойства',
    dropTitle: 'Гнёзда и связи при выпадении', dropEnabled: 'Изменять новые предметы',
    dropHint: "Для новых предметов с монстров. Обычная Simple Robe допускается. Уникальные на этой базе (включая Tabula), Stygian Vise, резонаторы, фиксированные гнёзда и вставленные камни защищены.",
    dropMode: 'Число гнёзд', dropLinkMode: 'Связи', dropMinItemLevel: 'Мин. уровень предмета',
    dropMinSockets: 'Мин. гнёзд', dropMaxSockets: 'Макс. гнёзд', dropMinLinks: 'Мин. в группе', dropMaxLinks: 'Макс. в группе',
    dropNormal: 'Обычные', dropMagic: 'Магические', dropRare: 'Редкие', dropUnique: 'Уникальные',
    dropAllWhite: 'Все гнёзда белые, если разрешено', dropApplyToChests: 'Сундуки', dropApplyToLeagueDrops: 'Награды лиг',
    dropRaise: 'Повысить до диапазона', dropReplace: 'Задать заново', dropCap: 'Ограничить сверху', dropLinksOnly: 'Только связи',
    dropRetail: 'Обычный бросок', dropRange: 'Размер наибольшей группы', dropFull: 'Связать все', dropNone: 'Без связей',
    dropBadRange: 'Проверьте диапазоны. Гнёзда и группы от 1 до 6, уровень от 1 до 100. Минимум не должен превышать максимум.',
    dropRarity: 'Редкость', dropExtras: 'Дополнительно',
    dropKeep: "«Связать все» и «Без связей» задают результат принудительно, даже при повышении и ограничении. «Только связи» сохраняет число и цвет гнёзд.",
    main: 'Цветные гнёзда',
    second: 'Префиксы',
    more: 'Суффиксы',
    on: 'Включить',
    preset: 'Пресеты раздела',
    presetDefault: 'Исходный (сбросить черновик)',
    allValues: 'Сводная таблица всех параметров',
    search: 'Поиск класса или свойства',
    classSearchPh: 'Поиск класса (например: Меч, Щит, Пояс)…',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catAffixes: 'Свойства редких',
    catWeapons: 'Оружие',
    catArmour: 'Доспехи',
    segAllClasses: 'Все (20)',
    segWeapons: 'Оружие (15)',
    segArmour: 'Доспехи (5)',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: 'Шанс цвета — слой лиги · 24 лимита — весь сервер',
    serverWide: 'Весь сервер',
    leagueLayer: 'Слой формул лиги',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    scopeNote: 'Шанс цветных гнёзд действует через слой формул лиги; 24 предела свойств редких предметов и гнёзд классов — на весь сервер. Изменения затрагивают только будущие броски.',
    colorHint: 'Масштаб шанса выпадения цветного (не белого) гнезда от 50% до 150%. 100% снимает правило цвета без сброса пределов гнёзд и свойств.',
    affixSection: 'Пределы свойств редких (0…6)',
    affixDesc: 'Общесерверные лимиты префиксов и суффиксов для редких предметов и самоцветов.',
    classesSection: 'Максимум гнёзд по классам (20 классов)',
    classesDesc: 'Общесерверные верхние лимиты гнёзд для 15 классов оружия и 5 классов доспехов.',
    weaponsGroup: 'Оружие (15 классов)',
    armourGroup: 'Доспехи (5 классов)',
    beltInfoHint: 'Пояс (Belt): максимум гнёзд зафиксирован на 0 правилами ядра и не редактируется.',
    effectiveMeta: eff => `Сейчас: ${eff}`,
    thName: 'Название',
    thCategory: 'Категория',
    thBase: 'База',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры гнёзд и свойств',
    resetFieldAria: lbl => `Вернуть базовое значение: ${lbl}`,
    errLoad: 'Не удалось загрузить параметры гнёзд и свойств.',
    errSave: 'Не удалось сохранить параметры гнёзд и свойств.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max}.`,
    toastSaved: 'Настройки гнёзд и свойств сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
    prevIlvlLbl: 'Уровень',
    prevQualLbl: 'Качество %',
    prevChromLbl: 'Учёт качества',
    liveColColor: 'Шанс цветного гнезда (лига)',
    liveColAffix: 'Свойства редких (сервер)',
    liveColSockets: 'Лимиты гнёзд классов (сервер)',
    prevColorLine: (ilvl, qual, chrom, pct, before, after) =>
      `Ур. ${ilvl}${chrom ? `, кач. ${qual}%` : ''} (${pct}%): ${before}% → ${after}%`,
    prevAffixLine: (p, s, jp, js) =>
      `Предметы ${p} преф. / ${s} суф. · самоцветы ${jp} / ${js}`,
    prevSocketsLine: count => count === 0
      ? 'Все 20 классов по базе'
      : `Изменено классов: ${count} из 20`,
    r_rareMaxPre: 'Префиксы',
    r_rareMaxSuf: 'Суффиксы',
    r_jewelMaxPre: 'Префиксы самоцвета',
    r_jewelMaxSuf: 'Суффиксы самоцвета',
    r_wand: 'Жезл',
    r_1hSword: 'Одноручный меч',
    r_thrustSword: 'Шпага',
    r_1hAxe: 'Одноручный топор',
    r_1hMace: 'Одноручная булава',
    r_sceptre: 'Скипетр',
    r_dagger: 'Кинжал',
    r_runeDagger: 'Рунный кинжал',
    r_claw: 'Коготь',
    r_2hSword: 'Двуручный меч',
    r_2hAxe: 'Двуручный топор',
    r_2hMace: 'Двуручная булава',
    r_bow: 'Лук',
    r_staff: 'Посох',
    r_warstaff: 'Боевой посох',
    r_bodyArmour: 'Нагрудный доспех',
    r_helmet: 'Шлем',
    r_gloves: 'Перчатки',
    r_boots: 'Обувь',
    r_shield: 'Щит',
  },
  en: {
    btn: 'Sockets and affixes',
    title: 'Sockets and affixes',
    dropTitle: 'Sockets and links on drop', dropEnabled: 'Modify new drops',
    dropHint: "For new monster drops. Ordinary Simple Robes are eligible. Uniques on that base (including Tabula), Stygian Vise, resonators, fixed sockets and socketed gems are protected.",
    dropMode: 'Socket count', dropLinkMode: 'Links', dropMinItemLevel: 'Minimum item level',
    dropMinSockets: 'Min sockets', dropMaxSockets: 'Max sockets', dropMinLinks: 'Min group size', dropMaxLinks: 'Max group size',
    dropNormal: 'Normal', dropMagic: 'Magic', dropRare: 'Rare', dropUnique: 'Unique',
    dropAllWhite: 'All white where allowed', dropApplyToChests: 'Chests', dropApplyToLeagueDrops: 'League rewards',
    dropRaise: 'Raise to range', dropReplace: 'Replace', dropCap: 'Cap at maximum', dropLinksOnly: 'Links only',
    dropRetail: 'Standard roll', dropRange: 'Largest group size', dropFull: 'Fully linked', dropNone: 'Unlinked',
    dropBadRange: 'Check the ranges. Use 1 to 6 for sockets and group sizes, 1 to 100 for item level. Minimum cannot exceed maximum.',
    dropRarity: 'Rarity', dropExtras: 'Additional options',
    dropKeep: "Fully linked and Unlinked override Raise and Cap for link groups. Links only preserves socket count and colours.",
    main: 'Coloured sockets',
    second: 'Prefixes',
    more: 'Suffixes',
    on: 'Enable',
    preset: 'Section presets',
    presetDefault: 'Default (reset draft)',
    allValues: 'All parameters summary table',
    search: 'Search class or affix',
    classSearchPh: 'Search item class (e.g. Sword, Shield, Belt)…',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catAffixes: 'Rare affixes',
    catWeapons: 'Weapons',
    catArmour: 'Armour',
    segAllClasses: 'All (20)',
    segWeapons: 'Weapons (15)',
    segArmour: 'Armour (5)',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: 'Colour chance = league layer · 24 limits = server-wide',
    serverWide: 'Server-wide',
    leagueLayer: 'League formula layer',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    scopeNote: 'Coloured socket chance runs through the league formula layer; 24 rare affix limits and item-class socket caps are server-wide. Changes affect future rolls only.',
    colorHint: 'Scales the non-white socket chance from 50% to 150%. Setting 100% removes only the colour rule while keeping socket and affix limits active.',
    affixSection: 'Rare affix limits (0…6)',
    affixDesc: 'Server-wide prefix and suffix limits for rare equipment and jewels.',
    classesSection: 'Max sockets by item class (20 classes)',
    classesDesc: 'Server-wide socket ceilings across 15 weapon classes and 5 armour classes.',
    weaponsGroup: 'Weapons (15 classes)',
    armourGroup: 'Armour (5 classes)',
    beltInfoHint: 'Belt: maximum sockets is fixed at 0 by core rules and is not editable.',
    effectiveMeta: eff => `Live: ${eff}`,
    thName: 'Name',
    thCategory: 'Category',
    thBase: 'Base',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All socket and affix parameters',
    resetFieldAria: lbl => `Reset to base value: ${lbl}`,
    errLoad: 'Could not load socket and affix settings.',
    errSave: 'Could not save socket and affix settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}.`,
    toastSaved: 'Socket and affix settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
    prevIlvlLbl: 'Item level',
    prevQualLbl: 'Quality %',
    prevChromLbl: 'Include quality',
    liveColColor: 'Coloured socket chance (league)',
    liveColAffix: 'Rare affixes (server)',
    liveColSockets: 'Class socket caps (server)',
    prevColorLine: (ilvl, qual, chrom, pct, before, after) =>
      `ilvl ${ilvl}${chrom ? `, qual ${qual}%` : ''} (${pct}%): ${before}% → ${after}%`,
    prevAffixLine: (p, s, jp, js) =>
      `Items ${p} pref. / ${s} suff. · jewels ${jp} / ${js}`,
    prevSocketsLine: count => count === 0
      ? 'All 20 classes at base'
      : `Modified classes: ${count} of 20`,
    r_rareMaxPre: 'Prefixes',
    r_rareMaxSuf: 'Suffixes',
    r_jewelMaxPre: 'Jewel prefixes',
    r_jewelMaxSuf: 'Jewel suffixes',
    r_wand: 'Wand',
    r_1hSword: 'One hand sword',
    r_thrustSword: 'Thrusting sword',
    r_1hAxe: 'One hand axe',
    r_1hMace: 'One hand mace',
    r_sceptre: 'Sceptre',
    r_dagger: 'Dagger',
    r_runeDagger: 'Rune dagger',
    r_claw: 'Claw',
    r_2hSword: 'Two hand sword',
    r_2hAxe: 'Two hand axe',
    r_2hMace: 'Two hand mace',
    r_bow: 'Bow',
    r_staff: 'Staff',
    r_warstaff: 'Warstaff',
    r_bodyArmour: 'Body armour',
    r_helmet: 'Helmet',
    r_gloves: 'Gloves',
    r_boots: 'Boots',
    r_shield: 'Shield',
  }
};

const v14Sockets = (() => {
  const VIEW_KEY = 'v1420';
  const SLUG = 'sockets';
  const PAGE_SIZE = 12;

  // Strictly the 24 editable server-wide limits (socket_max_belt is intentionally excluded from editable lists).
  const WRITABLE_ROWS = [
    { key: 'rare_max_prefixes', i18n: 'r_rareMaxPre', group: 'affixes', base: 3, min: 0, max: 6, labelId: 'v1420Second', syn: 'префиксы prefixes rare' },
    { key: 'rare_max_suffixes', i18n: 'r_rareMaxSuf', group: 'affixes', base: 3, min: 0, max: 6, labelId: 'v1420More', syn: 'суффиксы suffixes rare' },
    { key: 'rare_jewel_max_prefixes', i18n: 'r_jewelMaxPre', group: 'affixes', base: 2, min: 0, max: 6, syn: 'самоцвет префиксы jewel prefixes' },
    { key: 'rare_jewel_max_suffixes', i18n: 'r_jewelMaxSuf', group: 'affixes', base: 2, min: 0, max: 6, syn: 'самоцвет суффиксы jewel suffixes' },

    { key: 'socket_max_wand', i18n: 'r_wand', group: 'weapons', base: 3, min: 0, max: 3, syn: 'жезл wand оружие weapon' },
    { key: 'socket_max_one_hand_sword', i18n: 'r_1hSword', group: 'weapons', base: 3, min: 0, max: 3, syn: 'меч мечи sword swords оружие weapon' },
    { key: 'socket_max_thrusting_one_hand_sword', i18n: 'r_thrustSword', group: 'weapons', base: 3, min: 0, max: 3, syn: 'шпага меч мечи thrusting sword swords оружие weapon' },
    { key: 'socket_max_one_hand_axe', i18n: 'r_1hAxe', group: 'weapons', base: 3, min: 0, max: 3, syn: 'топор axe оружие weapon' },
    { key: 'socket_max_one_hand_mace', i18n: 'r_1hMace', group: 'weapons', base: 3, min: 0, max: 3, syn: 'булава mace оружие weapon' },
    { key: 'socket_max_sceptre', i18n: 'r_sceptre', group: 'weapons', base: 3, min: 0, max: 3, syn: 'скипетр sceptre оружие weapon' },
    { key: 'socket_max_dagger', i18n: 'r_dagger', group: 'weapons', base: 3, min: 0, max: 3, syn: 'кинжал dagger оружие weapon' },
    { key: 'socket_max_rune_dagger', i18n: 'r_runeDagger', group: 'weapons', base: 3, min: 0, max: 3, syn: 'рунный кинжал rune dagger оружие weapon' },
    { key: 'socket_max_claw', i18n: 'r_claw', group: 'weapons', base: 3, min: 0, max: 3, syn: 'коготь claw оружие weapon' },
    { key: 'socket_max_two_hand_sword', i18n: 'r_2hSword', group: 'weapons', base: 6, min: 0, max: 6, syn: 'меч мечи двуручный sword swords оружие weapon' },
    { key: 'socket_max_two_hand_axe', i18n: 'r_2hAxe', group: 'weapons', base: 6, min: 0, max: 6, syn: 'двуручный топор axe оружие weapon' },
    { key: 'socket_max_two_hand_mace', i18n: 'r_2hMace', group: 'weapons', base: 6, min: 0, max: 6, syn: 'двуручная булава mace оружие weapon' },
    { key: 'socket_max_bow', i18n: 'r_bow', group: 'weapons', base: 6, min: 0, max: 6, syn: 'лук bow оружие weapon' },
    { key: 'socket_max_staff', i18n: 'r_staff', group: 'weapons', base: 6, min: 0, max: 6, syn: 'посох staff оружие weapon' },
    { key: 'socket_max_warstaff', i18n: 'r_warstaff', group: 'weapons', base: 6, min: 0, max: 6, syn: 'боевой посох warstaff staff оружие weapon' },

    { key: 'socket_max_body_armour', i18n: 'r_bodyArmour', group: 'armour', base: 6, min: 0, max: 6, syn: 'броня доспех нагрудный body armour armor' },
    { key: 'socket_max_helmet', i18n: 'r_helmet', group: 'armour', base: 4, min: 0, max: 4, syn: 'шлем броня доспехи helmet armour armor' },
    { key: 'socket_max_gloves', i18n: 'r_gloves', group: 'armour', base: 4, min: 0, max: 4, syn: 'перчатки броня доспехи gloves armour armor' },
    { key: 'socket_max_boots', i18n: 'r_boots', group: 'armour', base: 4, min: 0, max: 4, syn: 'обувь ботинки броня доспехи boots armour armor' },
    { key: 'socket_max_shield', i18n: 'r_shield', group: 'armour', base: 3, min: 0, max: 3, syn: 'щит броня доспехи shield armour armor' },
  ];

  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let mounted = false;
  let active = false;
  let loaded = false;
  let loading = false;
  let saving = false;
  let loadFailed = false;
  let navRegistered = false;
  let activeSignal = undefined;
  let rootEl = null;
  let selectedPreset = 'default';
  let previewIlvl = 84;
  let previewQual = 20;
  let previewChrom = true;
  let classSearch = '';
  let classGroupFilter = 'all';
  let searchQuery = '';
  let categoryFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

  let hdr = null;
  let liveSummary = null;
  let loadErrNotice = null;
  let colorCard = null;
  let affixCard = null;
  let classesCard = null;
  let beltCardNotice = null;
  let beltTableNotice = null;
  let pagerUi = null;
  const classFilterBtns = [];
  const classItemEls = new Map();

  const dropDefaults = {
    enabled: false, mode: 'raise', minSockets: 4, maxSockets: 6, minItemLevel: 1, linkMode: 'range',
    minLinks: 4, maxLinks: 6, normal: true, magic: true, rare: true, unique: false,
    allWhite: false, applyToChests: true, applyToLeagueDrops: true,
  };
  const dropOptions = { mode: ['raise', 'replace', 'cap', 'links_only'], linkMode: ['retail', 'range', 'full', 'none'] };
  const dropControls = new Map();
  const dropLabels = new Map();
  const dropKey = key => 'drop' + key[0].toUpperCase() + key.slice(1);
  const dropId = key => 'v1420Drop' + key[0].toUpperCase() + key.slice(1);

  function readDropRules(flat, errors) {
    const rules = {};
    const labels = st();
    for (const [key, def] of Object.entries(dropDefaults)) {
      const value = flat[dropKey(key)];
      if (typeof def === 'number') {
        const n = Number(value);
        if (!Number.isInteger(n) || n < 1 || n > (key === 'minItemLevel' ? 100 : 6)) errors.drops = labels.dropBadRange;
        rules[key] = n;
      } else rules[key] = value;
    }
    if (rules.minSockets > rules.maxSockets || rules.minLinks > rules.maxLinks) errors.drops = labels.dropBadRange;
    return rules;
  }

  function syncDrops(locked = saving) {
    const t = st();
    for (const [label, key] of dropLabels) label.textContent = t[key];
    const mode = draftFlat.dropMode;
    for (const [key, input] of dropControls) {
      const value = draftFlat[dropKey(key)];
      if (typeof dropDefaults[key] === 'boolean') input.checked = !!value;
      else if (input.value !== String(value)) input.value = String(value);
      input.disabled = locked || (!fieldErrors.drops && ((mode === 'links_only' && ['minSockets','maxSockets','allWhite'].includes(key))
        || (mode === 'cap' && ['minSockets','minLinks'].includes(key))
        || (draftFlat.dropLinkMode !== 'range' && ['minLinks','maxLinks'].includes(key))));
    }
    const preview = byId('v1420DropPriority');
    if (preview) {
      const links = draftFlat.dropLinkMode;
      const forced = links === 'full' || links === 'none';
      preview.hidden = !forced;
      const n = mode === 'cap' ? Math.min(4, Number(draftFlat.dropMaxSockets) || 4) : 4;
      const sample = links === 'none' ? Array(n).fill('1').join('+') : n + 'L';
      preview.textContent = mode === 'cap' ? '1+1+1+1 → ' + sample
        : (curLang() === 'ru' ? 'При 4 итоговых гнёздах · ' : 'With 4 final sockets · ') + '4L → ' + sample;
    }
    const error = byId('v1420DropError');
    if (error) {
      error.textContent = fieldErrors.drops || '';
      error.hidden = !fieldErrors.drops;
      if (fieldErrors.drops) byId('v1420DropRules').open = true;
    }
  }

  function buildDropRules() {
    const card = BSUI.el('details', 'bsu-table-details p6-drop-rules');
    card.id = 'v1420DropRules';
    function text(tag, cls, key) {
      const label = BSUI.el(tag, cls);
      dropLabels.set(label, key);
      return label;
    }
    const summary = text('summary', '', 'dropTitle');
    summary.id = 'v1420DropTitle';
    const body = BSUI.el('div', 'p6-drop-body');
    function field(key) {
      const def = dropDefaults[key], check = typeof def === 'boolean';
      const label = BSUI.el('label', check ? 'chk-label' : 'bsu-field');
      const caption = text('span', check ? '' : 'bsu-param-lbl', dropKey(key));
      const node = document.createElement(dropOptions[key] ? 'select' : 'input');
      node.id = dropId(key);
      if (dropOptions[key]) {
        for (const option of dropOptions[key]) {
          const opt = text('option', '', dropKey(option === 'links_only' ? 'linksOnly' : option));
          opt.value = option;
          node.append(opt);
        }
      } else if (check) {
        node.type = 'checkbox';
        if (key === 'enabled') node.className = 'bs-toggle';
      } else {
        node.type = 'number'; node.min = '1'; node.max = key === 'minItemLevel' ? '100' : '6'; node.step = '1';
      }
      const changed = () => {
        draftFlat[dropKey(key)] = check ? !!node.checked : node.value;
        if (draftFlat.dropMode === 'cap') {
          for (const suffix of ['Sockets', 'Links']) {
            const min = 'dropMin' + suffix, max = 'dropMax' + suffix;
            const ceiling = Number(draftFlat[max]);
            if (Number.isInteger(ceiling) && ceiling >= 1 && ceiling <= 6 && Number(draftFlat[min]) > ceiling)
              draftFlat[min] = draftFlat[max];
          }
        }
        validateFlat(draftFlat, true);
        syncDrops(); updateStatus(); syncNav();
      };
      if (typeof def === 'number') node.oninput = changed;
      else node.onchange = changed;
      dropControls.set(key, node);
      if (check) label.append(node, caption);
      else label.append(caption, node);
      return label;
    }
    const grid = BSUI.el('div', 'p6-drop-grid');
    grid.append(...['mode','minSockets','maxSockets','minItemLevel','linkMode','minLinks','maxLinks'].map(field));
    const error = BSUI.el('div', 'bsu-param-err');
    error.id = 'v1420DropError'; error.setAttribute('role', 'alert'); error.hidden = true;
    body.append(field('enabled'), text('p', 'bsu-group-desc', 'dropHint'), grid, error);
    for (const [label, keys] of [['dropRarity', ['normal','magic','rare','unique']],
      ['dropExtras', ['applyToChests','applyToLeagueDrops','allWhite']]]) {
      const row = BSUI.el('div', 'p6-drop-options');
      row.append(text('strong', '', label), ...keys.map(field));
      body.append(row);
    }
    const priority = BSUI.el('p', 'bsu-param-hint');
    priority.id = 'v1420DropPriority';
    body.append(text('p', 'bsu-param-hint', 'dropKeep'), priority);
    card.append(summary, body);
    return card;
  }

  function makeDefaultFlat() {
    const f = { enabled: false, colorPercent: '' };
    for (const [key, def] of Object.entries(dropDefaults)) f[dropKey(key)] = typeof def === 'number' ? String(def) : def;
    for (const r of WRITABLE_ROWS) f['v:' + r.key] = '';
    return f;
  }

  let savedFlat = makeDefaultFlat();
  let draftFlat = makeDefaultFlat();
  let fieldErrors = {};
  const ctrlMap = new Map();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function st() {
    return V14_SOCKETS_I18N[curLang()] || V14_SOCKETS_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function isBeltQuery(q) {
    const low = String(q || '').trim().toLowerCase();
    return low.length > 0 && (low.includes('пояс') || low.includes('belt'));
  }

  function configToFlat(cfg) {
    const out = makeDefaultFlat();
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    out.enabled = Boolean(c.enabled);
    for (const [key, def] of Object.entries(dropDefaults)) {
      const value = c.dropSockets?.[key] ?? def;
      out[dropKey(key)] = typeof def === 'number' ? String(value) : value;
    }
    if (c.colorPercent !== undefined && c.colorPercent !== null) {
      const cp = Number(c.colorPercent);
      if (Number.isInteger(cp) && cp >= 50 && cp <= 150 && cp !== 100) {
        out.colorPercent = String(cp);
      }
    }
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    for (const r of WRITABLE_ROWS) {
      const v = vals[r.key];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (Number.isInteger(n) && n >= r.min && n <= r.max && n !== r.base) {
        out['v:' + r.key] = String(n);
      }
    }
    return out;
  }

  function readFlatDraft() { return { ...draftFlat }; }

  function isDirty() {
    if (!loaded) return false;
    return JSON.stringify(draftFlat) !== JSON.stringify(savedFlat);
  }

  function parseOptionalInt(raw, min, max) {
    const s = String(raw ?? '').trim();
    if (s === '') return { ok: true, value: null };
    if (!/^-?\d+$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isInteger(n) || n < min || n > max) return { ok: false, value: null };
    return { ok: true, value: n };
  }

  function validateFlat(flat, commitErrors = false) {
    const t = st();
    const errs = {};
    const values = {};

    const cpParsed = parseOptionalInt(flat.colorPercent, 50, 150);
    let colorPercent = 100;
    if (!cpParsed.ok) {
      errs.colorPercent = t.errInt(50, 150);
    } else if (cpParsed.value !== null) {
      colorPercent = cpParsed.value;
    }

    for (const r of WRITABLE_ROWS) {
      const k = 'v:' + r.key;
      const parsed = parseOptionalInt(flat[k], r.min, r.max);
      if (!parsed.ok) {
        errs[k] = t.errInt(r.min, r.max);
      } else if (parsed.value !== null && parsed.value !== r.base) {
        values[r.key] = parsed.value;
      }
    }

    const dropSockets = readDropRules(flat, errs);
    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
        colorPercent,
        dropSockets,
      },
    };
  }

  function ensureStudioNavRegistered() {
    if (navRegistered || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navRegistered = true;
    studioNav.register(VIEW_KEY, { save, discard });
  }

  function syncNav() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
    updateHeaderDirty();
  }

  function updateHeaderDirty() {
    if (!hdr) return;
    const res = validateFlat(draftFlat, false);
    hdr.setDirtyState({ dirty: isDirty(), valid: res.ok, saving });
  }

  function setControlsLocked(locked, keys) {
    if (!keys) {
      syncDrops(locked);
      if (hdr) hdr.setLocked(locked);
      for (const [k, c] of ctrlMap.entries()) {
        c.ui.sync(draftFlat[k] ?? '', fieldErrors[k] || '', locked);
      }
      if (!locked) updateHeaderDirty();
      return;
    }
    const keySet = new Set(keys);
    if (keySet.has('enabled') && hdr?.onInput) hdr.onInput.disabled = locked;
    for (const [k, c] of ctrlMap.entries()) {
      if (!keySet.has(k)) continue;
      c.ui.sync(draftFlat[k] ?? '', fieldErrors[k] || '', locked);
    }
    if (!locked) updateHeaderDirty();
  }

  function metaRowFor(key) {
    const list = lastMeta && Array.isArray(lastMeta.rows) ? lastMeta.rows : null;
    if (!list) return null;
    return list.find(r => r && r.key === key) || null;
  }

  function updateCardCounters() {
    if (colorCard) colorCard.setEditCount((draftFlat.colorPercent || '').trim() !== '' ? 1 : 0);
    let affixCnt = 0;
    let classCnt = 0;
    for (const r of WRITABLE_ROWS) {
      if ((draftFlat['v:' + r.key] || '').trim() === '') continue;
      if (r.group === 'affixes') affixCnt++;
      else classCnt++;
    }
    if (affixCard) affixCard.setEditCount(affixCnt);
    if (classesCard) classesCard.setEditCount(classCnt);
  }

  function filterClassCards() {
    const t = st();
    const q = classSearch.trim().toLowerCase();
    const showBelt = isBeltQuery(q);
    if (beltCardNotice) beltCardNotice.set(t.beltInfoHint, showBelt, 'info');

    let weaponsShown = 0;
    let armourShown = 0;
    for (const r of WRITABLE_ROWS) {
      if (r.group === 'affixes') continue;
      const node = classItemEls.get(r.key);
      if (!node) continue;
      const matchesGroup = classGroupFilter === 'all' || classGroupFilter === r.group;
      const hay = `${t[r.i18n]} ${V14_SOCKETS_I18N.ru[r.i18n]} ${V14_SOCKETS_I18N.en[r.i18n]} ${r.syn}`.toLowerCase();
      const matchesQ = !q || hay.includes(q);
      const vis = matchesGroup && matchesQ;
      node.hidden = !vis;
      if (vis) {
        if (r.group === 'weapons') weaponsShown++;
        else if (r.group === 'armour') armourShown++;
      }
    }

    const wHead = byId('v1420WeaponsSummary');
    const wGrid = byId('v1420WeaponsGrid');
    if (wHead) wHead.hidden = weaponsShown === 0;
    if (wGrid) wGrid.hidden = weaponsShown === 0;

    const aHead = byId('v1420ArmourSummary');
    const aGrid = byId('v1420ArmourGrid');
    if (aHead) aHead.hidden = armourShown === 0;
    if (aGrid) aGrid.hidden = armourShown === 0;

    const emptyEl = byId('v1420ClassEmpty');
    if (emptyEl) emptyEl.hidden = weaponsShown > 0 || armourShown > 0 || showBelt;
  }

  function syncInputsFromDraft() {
    syncDrops();
    if (hdr?.onInput) hdr.onInput.checked = Boolean(draftFlat.enabled);
    for (const [k, c] of ctrlMap.entries()) {
      c.ui.sync(draftFlat[k] ?? '', fieldErrors[k] || '', saving);
    }
    updateStatus();
    updatePreview();
    renderAllTable();
    updateCardCounters();
    updateHeaderDirty();
  }

  function updateStatus() {
    const t = st();
    const v = validateFlat(draftFlat, false).payload;
    const hasEdits = v.colorPercent !== 100 || Object.keys(v.values).length > 0
      || v.dropSockets.enabled && ['normal','magic','rare','unique'].some(k => v.dropSockets[k]);
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    if (hdr) {
      hdr.setStatus(!draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle), isAct ? 'ok' : '');
    }
    if (loadErrNotice) loadErrNotice.set(t.errLoad, loadFailed, 'danger');
  }

  function updatePreview() {
    if (!liveSummary) return;
    const t = st();
    const v = validateFlat(draftFlat, false).payload;
    const ilvl = Math.max(0, Math.min(100, Math.round(Number(previewIlvl) || 0)));
    const qual = Math.max(0, Math.min(30, Math.round(Number(previewQual) || 0)));
    const chrom = Boolean(previewChrom);
    const rawBase = 0.05 + 0.0025 * ilvl + (chrom ? 0.0025 * qual : 0);
    const baseChance = Math.max(0.05, Math.min(0.6, rawBase));
    const afterChance = Math.max(0, Math.min(1, baseChance * v.colorPercent / 100));
    const fmtPct = x => String(Math.round(x * 10000) / 100);

    const p = v.values.rare_max_prefixes ?? 3;
    const s = v.values.rare_max_suffixes ?? 3;
    const jp = v.values.rare_jewel_max_prefixes ?? 2;
    const js = v.values.rare_jewel_max_suffixes ?? 2;
    const sockCount = Object.keys(v.values).filter(k => k.startsWith('socket_max_')).length;

    liveSummary.setMetric('color', t.prevColorLine(ilvl, qual, chrom, v.colorPercent, fmtPct(baseChance), fmtPct(afterChance)), {
      tone: v.colorPercent !== 100 ? 'accent' : '',
    });
    liveSummary.setMetric('affix', t.prevAffixLine(p, s, jp, js), {
      tone: (p !== 3 || s !== 3 || jp !== 2 || js !== 2) ? 'accent' : '',
    });
    liveSummary.setMetric('sockets', t.prevSocketsLine(sockCount), {
      tone: sockCount > 0 ? 'accent' : '',
    });
  }

  function categoryLabel(group) {
    const t = st();
    if (group === 'affixes') return t.catAffixes;
    if (group === 'weapons') return t.catWeapons;
    if (group === 'armour') return t.catArmour;
    return t.catAll;
  }

  function renderAllTable() {
    const tbody = byId('v1420Rows');
    if (!tbody) return;

    const t = st();
    const q = searchQuery.trim().toLowerCase();
    const showBelt = isBeltQuery(q);
    if (beltTableNotice) beltTableNotice.set(t.beltInfoHint, showBelt, 'info');

    const entries = WRITABLE_ROWS.map(r => {
      const k = 'v:' + r.key;
      const raw = (draftFlat[k] ?? '').trim();
      const changed = raw !== '';
      return {
        key: r.key,
        flatKey: k,
        row: r,
        label: t[r.i18n],
        group: r.group,
        baseText: String(r.base),
        valText: changed ? raw : String(r.base),
        changed,
        searchText: `${t[r.i18n]} ${V14_SOCKETS_I18N.ru[r.i18n]} ${V14_SOCKETS_I18N.en[r.i18n]} ${categoryLabel(r.group)} ${r.syn}`.toLowerCase(),
      };
    });

    const filtered = entries.filter(e => {
      if (categoryFilter !== 'all' && e.group !== categoryFilter) return false;
      if (changedOnly && !e.changed) return false;
      if (q && !e.searchText.includes(q)) return false;
      return true;
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const start = (tablePage - 1) * PAGE_SIZE;
    const slice = filtered.slice(start, start + PAGE_SIZE);

    const rowEls = [];
    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 5;
      td.className = 'muted';
      td.textContent = showBelt ? t.beltInfoHint : t.noResults;
      tr.append(td);
      rowEls.push(tr);
    } else {
      for (const item of slice) {
        const tr = document.createElement('tr');
        tr.setAttribute('data-v1420-row', item.key);

        const tdName = document.createElement('td');
        tdName.textContent = item.label;

        const tdCat = document.createElement('td');
        tdCat.textContent = categoryLabel(item.group);

        const tdBase = document.createElement('td');
        tdBase.className = 'mono';
        tdBase.textContent = item.baseText;

        const tdVal = document.createElement('td');
        tdVal.className = item.changed ? 'mono' : 'muted';
        tdVal.textContent = item.valText;

        const tdAct = document.createElement('td');
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'bsu-reset-btn' + (item.changed ? ' is-active' : '');
        btn.textContent = '↺';
        btn.disabled = saving || !item.changed;
        btn.setAttribute('aria-label', t.resetFieldAria(item.label));
        btn.onclick = () => {
          draftFlat[item.flatKey] = '';
          delete fieldErrors[item.flatKey];
          syncInputsFromDraft();
          syncNav();
        };
        tdAct.append(btn);

        tr.append(tdName, tdCat, tdBase, tdVal, tdAct);
        rowEls.push(tr);
      }
    }

    tbody.replaceChildren(...rowEls);
    if (pagerUi) pagerUi.update(tablePage, totalPages, loading);
  }

  function applyPreset(presetId, notifyUser = false) {
    selectedPreset = presetId || 'default';
    const next = makeDefaultFlat();
    next.enabled = Boolean(draftFlat.enabled);
    draftFlat = next;
    fieldErrors = {};
    if (hdr?.presetSel) hdr.presetSel.value = selectedPreset;
    syncInputsFromDraft();
    syncNav();
    if (notifyUser) {
      const t = st();
      emitToast(t.toastPresetApplied(t.presetDefault), 'ok');
    }
  }

  function makeNumberFieldCell(row) {
    const flatKey = 'v:' + row.key;
    const inputId = 'v1420_f_' + row.i18n;
    const ui = BSUI.createParamRow({
      fieldKey: flatKey,
      inputId,
      rangeId: inputId + '_rng',
      labelId: row.labelId || (inputId + '_lbl'),
      metaId: inputId + '_meta',
      errId: inputId + '_err',
      min: row.min,
      max: row.max,
      step: 1,
      baseValue: row.base,
      defaultSlider: row.base,
      unit: '',
      rangeText: `${row.min}…${row.max}`,
      compact: row.group !== 'affixes',
      onChange: raw => {
        draftFlat[flatKey] = String(raw ?? '');
        validateFlat(draftFlat, true);
        syncInputsFromDraft();
        syncNav();
      },
    });
    ui.el.setAttribute('data-v1420-field', row.key);
    ctrlMap.set(flatKey, { ui, row, flatKey });
    return ui.el;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();
    classItemEls.clear();
    classFilterBtns.length = 0;
    root.classList.add('bsu-sheet');

    hdr = BSUI.createEditorHeader({
      prefix: 'v1420',
      titleId: 'v1420Title',
      statusId: 'v1420Status',
      descId: 'v1420ScopeNote',
      onId: 'v1420On',
      onLabelId: 'v1420OnLbl',
      presetId: 'v1420Preset',
      presetLabelId: 'v1420PresetLbl',
      presetBtnId: 'v1420PresetBtn',
      presetApplyId: 'v1420PresetApply',
      badges: [
        { id: 'v1420LeagueBadge', className: 'bsu-scope-badge' },
        { id: 'v1420ServerWideBadge', className: 'bsu-scope-badge is-server' },
      ],
      presets: [{ value: 'default', optId: 'v1420OptDefault' }],
      onToggle: checked => {
        draftFlat.enabled = checked;
        updateStatus();
        syncNav();
      },
      onApplyPreset: val => applyPreset(val, true),
      onSave: () => save(),
      onDiscard: () => discard(),
    });

    loadErrNotice = BSUI.createNotice({
      id: 'v1420LoadErr',
      textId: 'v1420LoadErrText',
      retryId: 'v1420Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => load({ keepDraft: isDirty() }),
    });

    // Inline live preview controls (ilvl, quality, chromatic toggle)
    const ilvlWrap = BSUI.el('label', 'bsu-live-ctrl');
    const ilvlTxt = BSUI.el('span');
    ilvlTxt.id = 'v1420PrevIlvlLbl';
    const ilvlIn = document.createElement('input');
    ilvlIn.id = 'v1420PrevIlvl';
    ilvlIn.type = 'number';
    ilvlIn.min = '1';
    ilvlIn.max = '100';
    ilvlIn.step = '1';
    ilvlIn.value = String(previewIlvl);
    ilvlWrap.append(ilvlTxt, ilvlIn);

    const qualWrap = BSUI.el('label', 'bsu-live-ctrl');
    const qualTxt = BSUI.el('span');
    qualTxt.id = 'v1420PrevQualLbl';
    const qualIn = document.createElement('input');
    qualIn.id = 'v1420PrevQual';
    qualIn.type = 'number';
    qualIn.min = '0';
    qualIn.max = '30';
    qualIn.step = '1';
    qualIn.value = String(previewQual);
    qualWrap.append(qualTxt, qualIn);

    const chromWrap = BSUI.el('label', 'bsu-live-ctrl');
    const chromIn = document.createElement('input');
    chromIn.id = 'v1420PrevChrom';
    chromIn.type = 'checkbox';
    chromIn.checked = previewChrom;
    const chromTxt = BSUI.el('span');
    chromTxt.id = 'v1420PrevChromLbl';
    chromWrap.append(chromIn, chromTxt);

    liveSummary = BSUI.createLiveSummary({
      id: 'v1420PreviewBox',
      titleId: 'v1420PrevTitle',
      baseId: 'v1420BaseBadge',
      cols: 3,
      controls: [ilvlWrap, qualWrap, chromWrap],
      items: [
        { key: 'color', valueId: 'v1420PrevColor' },
        { key: 'affix', valueId: 'v1420PrevAffix' },
        { key: 'sockets', valueId: 'v1420PrevSockets' },
      ],
    });

    const grid = BSUI.createGroupGrid();

    // Card 1: Coloured sockets (League formula layer)
    colorCard = BSUI.createGroupCard({
      id: 'v1420CardColor',
      titleId: 'v1420Main',
      scopeBadgeId: 'v1420ColorScopeBadge',
    });
    const colorUi = BSUI.createParamRow({
      formulaId: 'socket_non_white_chance',
      fieldKey: 'colorPercent',
      inputId: 'v1420_color',
      rangeId: 'v1420_color_rng',
      labelId: 'v1420_color_lbl',
      hintId: 'v1420ColorHint',
      errId: 'v1420_color_err',
      min: 50,
      max: 150,
      step: 1,
      baseValue: 100,
      defaultSlider: 100,
      unit: '%',
      rangeText: '50–150%',
      onChange: raw => {
        draftFlat.colorPercent = String(raw ?? '');
        validateFlat(draftFlat, true);
        syncInputsFromDraft();
        syncNav();
      },
    });
    ctrlMap.set('colorPercent', { ui: colorUi, row: null, flatKey: 'colorPercent' });
    colorCard.body.append(colorUi.el);

    // Card 2: Rare affix limits (Server-wide)
    affixCard = BSUI.createGroupCard({
      id: 'v1420CardAffix',
      titleId: 'v1420AffixSection',
      scopeBadgeId: 'v1420AffixScopeBadge',
    });
    if (affixCard.scopeBadge) affixCard.scopeBadge.classList.add('is-server');
    for (const r of WRITABLE_ROWS.filter(x => x.group === 'affixes')) {
      affixCard.body.append(makeNumberFieldCell(r));
    }

    // Card 3 (full-width): 20 Item-class max sockets (Server-wide, zero socket_max_belt in list)
    classesCard = BSUI.createGroupCard({
      id: 'v1420CardClasses',
      titleId: 'v1420ClassesSection',
      scopeBadgeId: 'v1420ClassesScopeBadge',
      fullWidth: true,
    });
    if (classesCard.scopeBadge) classesCard.scopeBadge.classList.add('is-server');

    const clsBar = BSUI.el('div', 'bsu-filter-bar');
    const clsSearch = document.createElement('input');
    clsSearch.id = 'v1420ClassSearch';
    clsSearch.type = 'search';
    clsSearch.maxLength = 80;
    clsSearch.setAttribute('autocomplete', 'off');

    const clsSeg = BSUI.el('div', 'bsu-seg-group');
    clsSeg.setAttribute('role', 'group');
    for (const [val, id] of [['all', 'v1420SegAll'], ['weapons', 'v1420SegWeapons'], ['armour', 'v1420SegArmour']]) {
      const btn = BSUI.el('button', 'bsu-seg-btn' + (val === 'all' ? ' active' : ''));
      btn.type = 'button';
      btn.id = id;
      btn.dataset.classGroup = val;
      btn.setAttribute('aria-pressed', val === 'all' ? 'true' : 'false');
      btn.onclick = () => {
        classGroupFilter = val;
        for (const b of classFilterBtns) {
          const isAct = b.dataset.classGroup === classGroupFilter;
          b.classList.toggle('active', isAct);
          b.setAttribute('aria-pressed', isAct ? 'true' : 'false');
        }
        filterClassCards();
      };
      classFilterBtns.push(btn);
      clsSeg.append(btn);
    }
    clsBar.append(clsSearch, clsSeg);

    beltCardNotice = BSUI.createNotice({ id: 'v1420BeltHint', tone: 'info', hidden: true });

    const weaponsHead = BSUI.el('div', 'bsu-subsec-title');
    weaponsHead.id = 'v1420WeaponsSummary';
    const weaponsGrid = BSUI.createGroupGrid();
    weaponsGrid.id = 'v1420WeaponsGrid';
    for (const r of WRITABLE_ROWS.filter(x => x.group === 'weapons')) {
      const node = makeNumberFieldCell(r);
      classItemEls.set(r.key, node);
      weaponsGrid.append(node);
    }

    const armourHead = BSUI.el('div', 'bsu-subsec-title');
    armourHead.id = 'v1420ArmourSummary';
    const armourGrid = BSUI.createGroupGrid();
    armourGrid.id = 'v1420ArmourGrid';
    for (const r of WRITABLE_ROWS.filter(x => x.group === 'armour')) {
      const node = makeNumberFieldCell(r);
      classItemEls.set(r.key, node);
      armourGrid.append(node);
    }

    const clsEmpty = BSUI.el('div', 'muted');
    clsEmpty.id = 'v1420ClassEmpty';
    clsEmpty.hidden = true;

    classesCard.body.append(clsBar, beltCardNotice.el, weaponsHead, weaponsGrid, armourHead, armourGrid, clsEmpty);

    grid.append(colorCard.el, affixCard.el, classesCard.el);

    // Collapsible All Values table (24 editable limits)
    const tableCard = BSUI.el('div', 'bsu-table-card');
    const allDet = document.createElement('details');
    allDet.id = 'v1420AllDet';
    allDet.className = 'bsu-table-details';
    const allSum = document.createElement('summary');
    allSum.id = 'v1420AllSummary';

    const filterRow = BSUI.el('div', 'bsu-filter-bar');

    const catWrap = BSUI.el('label', 'v14-tools');
    const catLbl = BSUI.el('span');
    catLbl.id = 'v1420CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1420CatSel';
    for (const [val, id] of [
      ['all', 'v1420CatAll'],
      ['affixes', 'v1420CatAffixes'],
      ['weapons', 'v1420CatWeapons'],
      ['armour', 'v1420CatArmour'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = id;
      catSel.append(opt);
    }
    catWrap.append(catLbl, catSel);

    const qIn = document.createElement('input');
    qIn.id = 'v1420Query';
    qIn.type = 'search';
    qIn.maxLength = 80;
    qIn.setAttribute('autocomplete', 'off');

    const chWrap = BSUI.el('label', 'v14-tools');
    const chIn = document.createElement('input');
    chIn.id = 'v1420ChangedOnly';
    chIn.type = 'checkbox';
    const chTxt = BSUI.el('span');
    chTxt.id = 'v1420ChangedOnlyLbl';
    chWrap.append(chIn, chTxt);

    filterRow.append(catWrap, qIn, chWrap);
    beltTableNotice = BSUI.createNotice({ id: 'v1420TableBeltHint', tone: 'info', hidden: true });

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1420Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const headTr = document.createElement('tr');
    for (const thId of ['v1420ThName', 'v1420ThCat', 'v1420ThBase', 'v1420ThVal', 'v1420ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headTr.append(th);
    }
    thead.append(headTr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1420Rows';
    table.append(thead, tbody);
    region.append(table);

    pagerUi = BSUI.createPager({
      id: 'v1420Pager',
      prevId: 'v1420PrevBtn',
      infoId: 'v1420PageOut',
      nextId: 'v1420NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTable(); } },
      onNext: () => { tablePage++; renderAllTable(); },
    });

    allDet.append(allSum, filterRow, beltTableNotice.el, region, pagerUi.el);
    tableCard.append(allDet);

    root.replaceChildren(hdr.el, loadErrNotice.el, liveSummary.el, buildDropRules(), grid, tableCard);

    ilvlIn.oninput = () => { previewIlvl = Math.max(0, Math.min(100, Number(ilvlIn.value) || 0)); updatePreview(); };
    qualIn.oninput = () => { previewQual = Math.max(0, Math.min(30, Number(qualIn.value) || 0)); updatePreview(); };
    chromIn.onchange = () => { previewChrom = Boolean(chromIn.checked); updatePreview(); };
    clsSearch.oninput = () => { classSearch = String(clsSearch.value || '').slice(0, 80); filterClassCards(); };
    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    qIn.oninput = () => { searchQuery = String(qIn.value || '').slice(0, 80); tablePage = 1; renderAllTable(); };
    chIn.onchange = () => { changedOnly = Boolean(chIn.checked); tablePage = 1; renderAllTable(); };

    applyLocalization();
    syncInputsFromDraft();
  }

  function applyLocalization() {
    const t = st();
    const set = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    set('v1420Btn', t.btn);
    if (hdr) {
      hdr.localize({
        title: t.title,
        desc: t.scopeNote,
        enable: t.on,
        presetsTitle: t.preset,
        presetLabels: { default: t.presetDefault },
      });
      if (hdr.scopeBadges[0]) hdr.scopeBadges[0].textContent = t.leagueLayer;
      if (hdr.scopeBadges[1]) hdr.scopeBadges[1].textContent = t.serverWide;
    }

    if (liveSummary) {
      liveSummary.localize({
        baseNote: t.baseNote,
        labels: {
          color: t.liveColColor,
          affix: t.liveColAffix,
          sockets: t.liveColSockets,
        },
      });
    }
    set('v1420PrevIlvlLbl', t.prevIlvlLbl);
    set('v1420PrevQualLbl', t.prevQualLbl);
    set('v1420PrevChromLbl', t.prevChromLbl);

    if (colorCard) colorCard.setHeader(t.main, '', t.leagueLayer);
    if (affixCard) affixCard.setHeader(t.affixSection, t.affixDesc, t.serverWide);
    if (classesCard) classesCard.setHeader(t.classesSection, t.classesDesc, t.serverWide);

    set('v1420SegAll', t.segAllClasses);
    set('v1420SegWeapons', t.segWeapons);
    set('v1420SegArmour', t.segArmour);
    set('v1420WeaponsSummary', t.weaponsGroup);
    set('v1420ArmourSummary', t.armourGroup);
    set('v1420ClassEmpty', t.noResults);

    const clsSearch = byId('v1420ClassSearch');
    if (clsSearch) {
      clsSearch.placeholder = t.classSearchPh;
      clsSearch.setAttribute('aria-label', t.classSearchPh);
    }

    if (loadErrNotice?.actionBtn) loadErrNotice.actionBtn.textContent = t.retry;
    set('v1420LoadErrText', t.errLoad);

    set('v1420AllSummary', t.allValues);
    set('v1420CatLbl', t.category);
    set('v1420CatAll', t.catAll);
    set('v1420CatAffixes', t.catAffixes);
    set('v1420CatWeapons', t.catWeapons);
    set('v1420CatArmour', t.catArmour);
    set('v1420ChangedOnlyLbl', t.changedOnly);
    set('v1420ThName', t.thName);
    set('v1420ThCat', t.thCategory);
    set('v1420ThBase', t.thBase);
    set('v1420ThVal', t.thValue);
    set('v1420ThAct', t.thAction);
    if (pagerUi) pagerUi.localize({ prev: t.prev, next: t.next });

    const qIn = byId('v1420Query');
    if (qIn) {
      qIn.placeholder = t.search;
      qIn.setAttribute('aria-label', t.search);
    }
    const reg = byId('v1420Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

    const colorCtrl = ctrlMap.get('colorPercent');
    if (colorCtrl) {
      colorCtrl.ui.localize({
        label: t.main,
        hint: t.colorHint,
        resetAria: t.resetFieldAria(t.main),
        rangeText: '50–150%',
      });
    }

    for (const r of WRITABLE_ROWS) {
      const c = ctrlMap.get('v:' + r.key);
      if (!c) continue;
      const lbl = t[r.i18n];
      const mr = metaRowFor(r.key);
      const eff = mr && Number.isFinite(Number(mr.effective)) ? Number(mr.effective) : r.base;
      c.ui.localize({
        label: lbl,
        rangeText: `${r.min}…${r.max} · ${t.effectiveMeta(eff)}`,
        resetAria: t.resetFieldAria(lbl),
      });
    }

    filterClassCards();
    validateFlat(draftFlat, true);
    syncInputsFromDraft();
  }

  async function load(opts = {}) {
    if (typeof BS14 === 'undefined' || typeof BS14.getSection !== 'function') return false;
    const isCurrent = loadReq.begin();
    const sig = opts.signal || (activeSignal && !activeSignal.aborted ? activeSignal : undefined);
    loading = true;
    const res = await BS14.getSection(SLUG, { signal: sig, isCurrent });
    if (!isCurrent()) return false;
    loading = false;

    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      loadFailed = true;
      updateStatus();
      return false;
    }

    const firstLoad = !loaded;
    const keepDraft = opts.keepDraft === true && loaded && isDirty();
    lastMeta = res.data.meta || lastMeta;
    savedFlat = configToFlat(res.data.config);
    loaded = true;
    loadFailed = false;

    if (!keepDraft) {
      draftFlat = { ...savedFlat };
      fieldErrors = {};
    }
    applyLocalization();

    ensureStudioNavRegistered();
    if (firstLoad && typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
      studioNav.baseline(VIEW_KEY, readFlatDraft);
    } else if (!keepDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, { ...savedFlat });
    }
    updateHeaderDirty();
    if (rootEl && typeof BSUI !== 'undefined') BSUI.consumeFocusField(rootEl);
    return true;
  }

  async function save(opts = {}) {
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const v = validateFlat(draftFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      const firstErr = Object.values(v.errors)[0] || st().errSave;
      emitToast(firstErr, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? st().errConflict
          : (res?.message || st().errSave);
        emitToast(msg, 'err');
        return false;
      }

      if (res.data.meta !== undefined) lastMeta = res.data.meta;
      const accepted = configToFlat(res.data.config);
      savedFlat = { ...accepted };
      draftFlat = { ...accepted };
      loaded = true;
      loadFailed = false;
      fieldErrors = {};
      applyLocalization();

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(st().toastSaved, 'ok');
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
    }
  }

  function discard() {
    draftFlat = { ...savedFlat };
    fieldErrors = {};
    selectedPreset = 'default';
    if (hdr?.presetSel) hdr.presetSel.value = 'default';
    syncInputsFromDraft();
    syncNav();
  }

  function mount(root) { buildDom(root); }

  function enter(root, signal) {
    active = true;
    activeSignal = signal || (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted ? studioSignal : undefined);
    buildDom(root);
    applyLocalization();
    load({ signal: activeSignal, keepDraft: isDirty() });
    if (typeof BSUI !== 'undefined') BSUI.consumeFocusField(root);
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
    hdr?.closePresets();
    loadReq.cancel();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'crafting',
      key: SLUG,
      readOnly: false,
      title: {
        ru: V14_SOCKETS_I18N.ru.title,
        en: V14_SOCKETS_I18N.en.title,
      },
      aliases: 'сокеты линки цвет аффиксы socket rare prefix suffix',
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    mount,
    enter,
    localize,
    leave,
    load,
    save,
    discard,
    applyPreset,
    readDraft: readFlatDraft,
    isDirty,
    getState: () => ({
      loaded, loading, loadFailed, active, selectedPreset,
      saved: { ...savedFlat },
      draft: { ...draftFlat },
    }),
    root: () => rootEl,
  };
})();

if (typeof window !== 'undefined') window.v14Sockets = v14Sockets;
