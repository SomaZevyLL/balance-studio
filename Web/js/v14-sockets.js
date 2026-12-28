// Balance Studio V14-20 Sockets and affixes (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_SOCKETS_I18N = {
  ru: {
    btn: 'Гнёзда и свойства',
    title: 'Гнёзда и свойства',
    main: 'Цветные гнёзда',
    second: 'Префиксы',
    more: 'Суффиксы',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catAffixes: 'Свойства редких',
    catWeapons: 'Оружие',
    catArmour: 'Доспехи',
    catOther: 'Прочее',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    serverWide: 'Весь сервер',
    leagueLayer: 'Слой формул лиги',
    readOnly: 'Только чтение',
    lockedZero: 'Заблокировано: 0',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    scopeNote: 'Шанс цветных гнёзд действует через слой формул лиги; пределы свойств редких предметов и гнёзд классов — на весь сервер. Изменения затрагивают только будущие броски и не меняют существующие предметы.',
    colorHint: 'Масштаб шанса выпадения цветного (не белого) гнезда от 50% до 150%. 100% снимает правило цвета без сброса пределов гнёзд и свойств.',
    affixSection: 'Пределы свойств редких предметов (0…6)',
    weaponsGroup: 'Оружие · максимум гнёзд (15 классов)',
    armourGroup: 'Доспехи · максимум гнёзд (5 классов)',
    otherGroup: 'Прочее · пояс',
    beltNote: 'Для пояса максимум гнёзд зафиксирован на 0 и рост заблокирован.',
    inheritPh: '100%',
    basePh: v => `База: ${v}`,
    rangeMeta: (base, min, max) => `База ${base} · ${min}…${max}`,
    effectiveMeta: (eff) => `Сейчас: ${eff}`,
    thName: 'Название',
    thCategory: 'Категория',
    thBase: 'База',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры гнёзд и свойств',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров гнёзд и свойств…',
    errLoad: 'Не удалось загрузить параметры гнёзд и свойств.',
    errSave: 'Не удалось сохранить параметры гнёзд и свойств.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    toastSaved: 'Настройки гнёзд и свойств сохранены.',
    previewTitle: 'Предпросмотр шанса цветного гнезда',
    prevIlvlLbl: 'Уровень предмета (1…100)',
    prevQualLbl: 'Качество (0…30%)',
    prevChromLbl: 'Учёт качества (хроматическая сфера / станок)',
    prevColorLine: (ilvl, qual, chrom, pct, before, after) =>
      `Уровень ${ilvl}${chrom ? `, качество ${qual}%` : ''}, масштаб ${pct}%: шанс цветного гнезда ${before}% → ${after}%`,
    prevAffixLine: (p, s, jp, js) =>
      `Редкие свойства (весь сервер): предметы ${p} преф. / ${s} суф. · самоцветы ${jp} преф. / ${js} суф.`,
    prevSocketsLine: (count) => count === 0
      ? 'Максимум гнёзд по классам: исходные пределы (пояс 0)'
      : `Максимум гнёзд по классам: изменено классов ${count} (пояс 0)`,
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
    r_belt: 'Пояс',
  },
  en: {
    btn: 'Sockets and affixes',
    title: 'Sockets and affixes',
    main: 'Coloured sockets',
    second: 'Prefixes',
    more: 'Suffixes',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catAffixes: 'Rare affixes',
    catWeapons: 'Weapons',
    catArmour: 'Armour',
    catOther: 'Other',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    serverWide: 'Server-wide',
    leagueLayer: 'League formula layer',
    readOnly: 'Read only',
    lockedZero: 'Locked: 0',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    scopeNote: 'Coloured socket chance runs through the league formula layer; rare affix limits and item-class socket caps are server-wide. Changes affect future rolls only and leave existing items untouched.',
    colorHint: 'Scales the non-white socket chance from 50% to 150%. Setting 100% removes only the colour rule while keeping socket and affix limits active.',
    affixSection: 'Rare item affix limits (0…6)',
    weaponsGroup: 'Weapons · max sockets (15 classes)',
    armourGroup: 'Armour · max sockets (5 classes)',
    otherGroup: 'Other · belt',
    beltNote: 'Belt socket capacity is fixed at 0 and cannot be raised.',
    inheritPh: '100%',
    basePh: v => `Base: ${v}`,
    rangeMeta: (base, min, max) => `Base ${base} · ${min}…${max}`,
    effectiveMeta: (eff) => `Live: ${eff}`,
    thName: 'Name',
    thCategory: 'Category',
    thBase: 'Base',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All socket and affix parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading socket and affix settings…',
    errLoad: 'Could not load socket and affix settings.',
    errSave: 'Could not save socket and affix settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    toastSaved: 'Socket and affix settings saved.',
    previewTitle: 'Coloured socket chance preview',
    prevIlvlLbl: 'Item level (1…100)',
    prevQualLbl: 'Quality (0…30%)',
    prevChromLbl: 'Include quality (Chromatic Orb / bench)',
    prevColorLine: (ilvl, qual, chrom, pct, before, after) =>
      `Item level ${ilvl}${chrom ? `, quality ${qual}%` : ''}, scale ${pct}%: coloured socket chance ${before}% → ${after}%`,
    prevAffixLine: (p, s, jp, js) =>
      `Rare affixes (server-wide): items ${p} pref. / ${s} suff. · jewels ${jp} pref. / ${js} suff.`,
    prevSocketsLine: (count) => count === 0
      ? 'Max sockets by class: default limits (belt 0)'
      : `Max sockets by class: ${count} class(es) modified (belt 0)`,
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
    r_belt: 'Belt',
  }
};

const v14Sockets = (() => {
  const VIEW_KEY = 'v1420';
  const SLUG = 'sockets';
  const PAGE_SIZE = 12;

  const ROWS = [
    { key: 'rare_max_prefixes', i18n: 'r_rareMaxPre', group: 'affixes', base: 3, min: 0, max: 6, writable: true, labelId: 'v1420Second', syn: 'префиксы prefixes rare' },
    { key: 'rare_max_suffixes', i18n: 'r_rareMaxSuf', group: 'affixes', base: 3, min: 0, max: 6, writable: true, labelId: 'v1420More', syn: 'суффиксы suffixes rare' },
    { key: 'rare_jewel_max_prefixes', i18n: 'r_jewelMaxPre', group: 'affixes', base: 2, min: 0, max: 6, writable: true, syn: 'самоцвет префиксы jewel prefixes' },
    { key: 'rare_jewel_max_suffixes', i18n: 'r_jewelMaxSuf', group: 'affixes', base: 2, min: 0, max: 6, writable: true, syn: 'самоцвет суффиксы jewel suffixes' },

    { key: 'socket_max_wand', i18n: 'r_wand', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'жезл wand оружие weapon' },
    { key: 'socket_max_one_hand_sword', i18n: 'r_1hSword', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'меч мечи sword swords оружие weapon' },
    { key: 'socket_max_thrusting_one_hand_sword', i18n: 'r_thrustSword', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'шпага меч мечи thrusting sword swords оружие weapon' },
    { key: 'socket_max_one_hand_axe', i18n: 'r_1hAxe', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'топор axe оружие weapon' },
    { key: 'socket_max_one_hand_mace', i18n: 'r_1hMace', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'булава mace оружие weapon' },
    { key: 'socket_max_sceptre', i18n: 'r_sceptre', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'скипетр sceptre оружие weapon' },
    { key: 'socket_max_dagger', i18n: 'r_dagger', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'кинжал dagger оружие weapon' },
    { key: 'socket_max_rune_dagger', i18n: 'r_runeDagger', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'рунный кинжал rune dagger оружие weapon' },
    { key: 'socket_max_claw', i18n: 'r_claw', group: 'weapons', base: 3, min: 0, max: 3, writable: true, syn: 'коготь claw оружие weapon' },
    { key: 'socket_max_two_hand_sword', i18n: 'r_2hSword', group: 'weapons', base: 6, min: 0, max: 6, writable: true, syn: 'меч мечи двуручный sword swords оружие weapon' },
    { key: 'socket_max_two_hand_axe', i18n: 'r_2hAxe', group: 'weapons', base: 6, min: 0, max: 6, writable: true, syn: 'двуручный топор axe оружие weapon' },
    { key: 'socket_max_two_hand_mace', i18n: 'r_2hMace', group: 'weapons', base: 6, min: 0, max: 6, writable: true, syn: 'двуручная булава mace оружие weapon' },
    { key: 'socket_max_bow', i18n: 'r_bow', group: 'weapons', base: 6, min: 0, max: 6, writable: true, syn: 'лук bow оружие weapon' },
    { key: 'socket_max_staff', i18n: 'r_staff', group: 'weapons', base: 6, min: 0, max: 6, writable: true, syn: 'посох staff оружие weapon' },
    { key: 'socket_max_warstaff', i18n: 'r_warstaff', group: 'weapons', base: 6, min: 0, max: 6, writable: true, syn: 'боевой посох warstaff staff оружие weapon' },

    { key: 'socket_max_body_armour', i18n: 'r_bodyArmour', group: 'armour', base: 6, min: 0, max: 6, writable: true, syn: 'броня доспех нагрудный body armour armor' },
    { key: 'socket_max_helmet', i18n: 'r_helmet', group: 'armour', base: 4, min: 0, max: 4, writable: true, syn: 'шлем броня доспехи helmet armour armor' },
    { key: 'socket_max_gloves', i18n: 'r_gloves', group: 'armour', base: 4, min: 0, max: 4, writable: true, syn: 'перчатки броня доспехи gloves armour armor' },
    { key: 'socket_max_boots', i18n: 'r_boots', group: 'armour', base: 4, min: 0, max: 4, writable: true, syn: 'обувь ботинки броня доспехи boots armour armor' },
    { key: 'socket_max_shield', i18n: 'r_shield', group: 'armour', base: 3, min: 0, max: 3, writable: true, syn: 'щит броня доспехи shield armour armor' },

    { key: 'socket_max_belt', i18n: 'r_belt', group: 'other', base: 0, min: 0, max: 0, writable: false, syn: 'пояс belt прочее other' },
  ];
  const WRITABLE_ROWS = ROWS.filter(r => r.writable);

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
  let previewOpen = false;
  let previewIlvl = 84;
  let previewQual = 20;
  let previewChrom = true;
  let searchQuery = '';
  let categoryFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

  function makeDefaultFlat() {
    const f = { enabled: false, colorPercent: '' };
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

  function configToFlat(cfg) {
    const out = makeDefaultFlat();
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    out.enabled = Boolean(c.enabled);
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

  function readFlatDraft() {
    return { ...draftFlat };
  }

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

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
        colorPercent,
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
  }

  function setControlsLocked(locked, keys) {
    const onEl = byId('v1420On');
    const preEl = byId('v1420Preset');
    if (!keys) {
      if (onEl) onEl.disabled = locked;
      if (preEl) preEl.disabled = locked;
      for (const c of ctrlMap.values()) {
        if (c.num) c.num.disabled = locked;
        if (c.rng) c.rng.disabled = locked;
        if (c.resetBtn) c.resetBtn.disabled = locked;
      }
      return;
    }
    const keySet = new Set(keys);
    if (keySet.has('enabled') && onEl) onEl.disabled = locked;
    for (const [k, c] of ctrlMap.entries()) {
      if (!keySet.has(k)) continue;
      if (c.num) c.num.disabled = locked;
      if (c.rng) c.rng.disabled = locked;
      if (c.resetBtn) c.resetBtn.disabled = locked;
    }
  }

  function metaRowFor(key) {
    const list = lastMeta && Array.isArray(lastMeta.rows) ? lastMeta.rows : null;
    if (!list) return null;
    return list.find(r => r && r.key === key) || null;
  }

  function syncInputsFromDraft() {
    const onEl = byId('v1420On');
    if (onEl) onEl.checked = Boolean(draftFlat.enabled);

    for (const [k, c] of ctrlMap.entries()) {
      const valStr = draftFlat[k] ?? '';
      if (c.num && c.num.value !== valStr) c.num.value = valStr;
      if (c.rng) {
        const trimmed = valStr.trim();
        if (trimmed === '') {
          c.rng.value = String(c.defaultSlider);
        } else {
          const n = Number(trimmed);
          if (Number.isFinite(n) && n >= Number(c.rng.min) && n <= Number(c.rng.max)) {
            c.rng.value = String(n);
          }
        }
      }
      if (c.resetBtn) c.resetBtn.hidden = valStr.trim() === '';
      const errText = fieldErrors[k] || '';
      if (c.errEl) {
        c.errEl.textContent = errText;
        c.errEl.hidden = !errText;
      }
      if (c.num) {
        if (errText) {
          c.num.setAttribute('aria-invalid', 'true');
          c.num.setAttribute('aria-describedby', c.errId);
        } else {
          c.num.removeAttribute('aria-invalid');
          c.num.removeAttribute('aria-describedby');
        }
      }
    }

    updateStatus();
    updatePreview();
    renderAllTable();
  }

  function updateStatus() {
    const t = st();
    const v = validateFlat(draftFlat, false).payload;
    const hasEdits = v.colorPercent !== 100 || Object.keys(v.values).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    const statusBadge = byId('v1420Status');
    if (statusBadge) {
      statusBadge.textContent = !draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isAct ? ' ok' : '');
    }

    const errBox = byId('v1420LoadErr');
    if (errBox) errBox.hidden = !loadFailed;
  }

  function updatePreview() {
    const box = byId('v1420PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = st();
    const v = validateFlat(draftFlat, false).payload;
    const ilvl = Math.max(0, Math.min(100, Math.round(Number(previewIlvl) || 0)));
    const qual = Math.max(0, Math.min(100, Math.round(Number(previewQual) || 0)));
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

    const setLine = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setLine('v1420PrevColor', t.prevColorLine(ilvl, qual, chrom, v.colorPercent, fmtPct(baseChance), fmtPct(afterChance)));
    setLine('v1420PrevAffix', t.prevAffixLine(p, s, jp, js));
    setLine('v1420PrevSockets', t.prevSocketsLine(sockCount));
  }

  function categoryLabel(group) {
    const t = st();
    if (group === 'affixes') return t.catAffixes;
    if (group === 'weapons') return t.catWeapons;
    if (group === 'armour') return t.catArmour;
    if (group === 'other') return t.catOther;
    return t.catAll;
  }

  function renderAllTable() {
    const tbody = byId('v1420Rows');
    const pagerOut = byId('v1420PageOut');
    const prevBtn = byId('v1420PrevBtn');
    const nextBtn = byId('v1420NextBtn');
    if (!tbody) return;

    const t = st();
    const q = searchQuery.trim().toLowerCase();

    const entries = ROWS.map(r => {
      const k = 'v:' + r.key;
      const raw = r.writable ? (draftFlat[k] ?? '').trim() : '';
      const changed = r.writable && raw !== '';
      const mr = metaRowFor(r.key);
      const eff = mr && Number.isFinite(Number(mr.effective)) ? Number(mr.effective) : r.base;
      const disp = !r.writable ? t.lockedZero : (changed ? raw : `${r.base}`);
      return {
        key: r.key,
        flatKey: k,
        row: r,
        label: t[r.i18n],
        group: r.group,
        baseText: String(r.base),
        effText: String(eff),
        valText: disp,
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
      td.textContent = t.noResults;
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
        if (item.changed) {
          const btn = document.createElement('button');
          btn.type = 'button';
          btn.className = 'btn-sm';
          btn.textContent = '↺';
          btn.setAttribute('aria-label', t.resetFieldAria(item.label));
          btn.onclick = () => {
            draftFlat[item.flatKey] = '';
            delete fieldErrors[item.flatKey];
            syncInputsFromDraft();
            syncNav();
          };
          tdAct.append(btn);
        } else if (!item.row.writable) {
          const span = document.createElement('span');
          span.className = 'muted';
          span.textContent = t.readOnly;
          tdAct.append(span);
        }

        tr.append(tdName, tdCat, tdBase, tdVal, tdAct);
        rowEls.push(tr);
      }
    }

    tbody.replaceChildren(...rowEls);
    if (pagerOut) pagerOut.textContent = `${tablePage} / ${totalPages}`;
    if (prevBtn) prevBtn.disabled = tablePage <= 1;
    if (nextBtn) nextBtn.disabled = tablePage >= totalPages;
  }

  function applyPreset(presetId) {
    selectedPreset = presetId || 'default';
    const next = makeDefaultFlat();
    next.enabled = Boolean(draftFlat.enabled);
    draftFlat = next;
    fieldErrors = {};
    const sel = byId('v1420Preset');
    if (sel) sel.value = selectedPreset;
    syncInputsFromDraft();
    syncNav();
  }

  function makeNumberFieldCell(row) {
    const flatKey = 'v:' + row.key;
    const inputId = 'v1420_f_' + row.i18n;
    const errId = inputId + '_err';
    const metaId = inputId + '_meta';

    const wrap = document.createElement('label');
    wrap.setAttribute('data-v1420-field', row.key);

    const lblRow = document.createElement('div');
    lblRow.className = 'v14-tools';
    lblRow.style.justifyContent = 'space-between';

    const lblSpan = document.createElement('span');
    lblSpan.id = row.labelId || (inputId + '_lbl');

    const resetHolder = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = true;
    resetHolder.append(resetBtn);
    lblRow.append(lblSpan, resetHolder);

    const num = document.createElement('input');
    num.type = 'number';
    num.id = inputId;
    num.min = String(row.min);
    num.max = String(row.max);
    num.step = '1';
    num.inputMode = 'numeric';

    const metaSpan = document.createElement('span');
    metaSpan.id = metaId;
    metaSpan.className = 'muted';

    const errEl = document.createElement('span');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    num.oninput = () => {
      draftFlat[flatKey] = String(num.value ?? '');
      const parsed = parseOptionalInt(draftFlat[flatKey], row.min, row.max);
      if (parsed.ok) delete fieldErrors[flatKey];
      else fieldErrors[flatKey] = st().errInt(row.min, row.max);
      syncInputsFromDraft();
      syncNav();
    };
    resetBtn.onclick = () => {
      draftFlat[flatKey] = '';
      delete fieldErrors[flatKey];
      syncInputsFromDraft();
      syncNav();
    };

    ctrlMap.set(flatKey, { num, rng: null, resetBtn, errEl, errId, lblSpan, metaSpan, row, defaultSlider: row.base });
    wrap.append(lblRow, num, metaSpan, errEl);
    return wrap;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();

    let titleEl = byId('v1420Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1420Title';
      titleEl.setAttribute('tabindex', '-1');
    }
    titleEl.style.margin = '0';

    const hdrBar = document.createElement('div');
    hdrBar.className = 'v14-tools';
    hdrBar.style.justifyContent = 'space-between';
    hdrBar.style.marginBottom = '10px';

    const leftHdr = document.createElement('div');
    leftHdr.className = 'v14-tools';
    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1420Status';
    statusBadge.className = 'badge';
    const swBadge = document.createElement('span');
    swBadge.id = 'v1420ServerWideBadge';
    swBadge.className = 'badge';
    const baseBadge = document.createElement('span');
    baseBadge.id = 'v1420BaseBadge';
    baseBadge.className = 'badge';
    leftHdr.append(titleEl, statusBadge, swBadge, baseBadge);

    const rightHdr = document.createElement('div');
    rightHdr.className = 'v14-tools';

    const onLabel = document.createElement('label');
    onLabel.className = 'v14-tools';
    const onChk = document.createElement('input');
    onChk.id = 'v1420On';
    onChk.type = 'checkbox';
    onChk.className = 'bs-toggle';
    const onTxt = document.createElement('span');
    onTxt.id = 'v1420OnLbl';
    onLabel.append(onChk, onTxt);

    const preLabel = document.createElement('label');
    preLabel.className = 'v14-tools';
    const preTxt = document.createElement('span');
    preTxt.id = 'v1420PresetLbl';
    const preSel = document.createElement('select');
    preSel.id = 'v1420Preset';
    const optDef = document.createElement('option');
    optDef.value = 'default';
    optDef.id = 'v1420OptDefault';
    preSel.append(optDef);
    preLabel.append(preTxt, preSel);

    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.id = 'v1420PreviewBtn';

    rightHdr.append(onLabel, preLabel, prevBtn);
    hdrBar.append(leftHdr, rightHdr);

    const scopeNote = document.createElement('p');
    scopeNote.id = 'v1420ScopeNote';
    scopeNote.className = 'muted';
    scopeNote.style.margin = '0 0 10px 0';

    const errBox = document.createElement('div');
    errBox.id = 'v1420LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.style.marginBottom = '10px';
    errBox.hidden = true;
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    errRow.style.justifyContent = 'space-between';
    const errTxt = document.createElement('span');
    errTxt.id = 'v1420LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1420Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errTxt, retryBtn);
    errBox.append(errRow);

    // Interactive Preview Box (Coloured socket chance by item level & quality)
    const previewBox = document.createElement('div');
    previewBox.id = 'v1420PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.style.marginBottom = '12px';
    previewBox.hidden = true;

    const prevTitle = document.createElement('strong');
    prevTitle.id = 'v1420PrevTitle';
    prevTitle.style.display = 'block';
    prevTitle.style.marginBottom = '8px';

    const prevInputs = document.createElement('div');
    prevInputs.className = 'v14-row';
    prevInputs.style.marginBottom = '8px';

    const ilvlLbl = document.createElement('label');
    const ilvlTxt = document.createElement('span');
    ilvlTxt.id = 'v1420PrevIlvlLbl';
    const ilvlIn = document.createElement('input');
    ilvlIn.id = 'v1420PrevIlvl';
    ilvlIn.type = 'number';
    ilvlIn.min = '1';
    ilvlIn.max = '100';
    ilvlIn.step = '1';
    ilvlIn.value = String(previewIlvl);
    ilvlLbl.append(ilvlTxt, ilvlIn);

    const qualLbl = document.createElement('label');
    const qualTxt = document.createElement('span');
    qualTxt.id = 'v1420PrevQualLbl';
    const qualIn = document.createElement('input');
    qualIn.id = 'v1420PrevQual';
    qualIn.type = 'number';
    qualIn.min = '0';
    qualIn.max = '30';
    qualIn.step = '1';
    qualIn.value = String(previewQual);
    qualLbl.append(qualTxt, qualIn);

    const chromWrap = document.createElement('label');
    chromWrap.className = 'v14-tools';
    const chromIn = document.createElement('input');
    chromIn.id = 'v1420PrevChrom';
    chromIn.type = 'checkbox';
    chromIn.checked = previewChrom;
    const chromTxt = document.createElement('span');
    chromTxt.id = 'v1420PrevChromLbl';
    chromWrap.append(chromIn, chromTxt);

    prevInputs.append(ilvlLbl, qualLbl, chromWrap);

    const prevColor = document.createElement('div');
    prevColor.id = 'v1420PrevColor';
    prevColor.className = 'mono';
    const prevAffix = document.createElement('div');
    prevAffix.id = 'v1420PrevAffix';
    prevAffix.className = 'muted';
    const prevSockets = document.createElement('div');
    prevSockets.id = 'v1420PrevSockets';
    prevSockets.className = 'muted';

    previewBox.append(prevTitle, prevInputs, prevColor, prevAffix, prevSockets);

    // Top 1: Coloured sockets (separate league formula layer)
    const colorBlock = document.createElement('div');
    colorBlock.className = 'v14-card';
    colorBlock.style.marginBottom = '12px';

    const colorHead = document.createElement('div');
    colorHead.className = 'v14-tools';
    colorHead.style.justifyContent = 'space-between';
    colorHead.style.marginBottom = '6px';
    const colorLbl = document.createElement('strong');
    colorLbl.id = 'v1420Main';
    const colorScopeBadge = document.createElement('span');
    colorScopeBadge.id = 'v1420ColorScopeBadge';
    colorScopeBadge.className = 'badge';
    colorHead.append(colorLbl, colorScopeBadge);

    const colorTools = document.createElement('div');
    colorTools.className = 'v14-tools';
    const colorRng = document.createElement('input');
    colorRng.id = 'v1420_color_rng';
    colorRng.type = 'range';
    colorRng.min = '50';
    colorRng.max = '150';
    colorRng.step = '1';
    colorRng.value = '100';
    const colorNum = document.createElement('input');
    colorNum.id = 'v1420_color';
    colorNum.type = 'number';
    colorNum.min = '50';
    colorNum.max = '150';
    colorNum.step = '1';
    colorNum.inputMode = 'numeric';
    const colorResetWrap = document.createElement('span');
    const colorResetBtn = document.createElement('button');
    colorResetBtn.type = 'button';
    colorResetBtn.className = 'btn-sm';
    colorResetBtn.textContent = '↺';
    colorResetBtn.hidden = true;
    colorResetWrap.append(colorResetBtn);
    colorTools.append(colorRng, colorNum, colorResetWrap);

    const colorHint = document.createElement('div');
    colorHint.id = 'v1420ColorHint';
    colorHint.className = 'muted';
    colorHint.style.marginTop = '4px';

    const colorErr = document.createElement('span');
    colorErr.id = 'v1420_color_err';
    colorErr.className = 'muted';
    colorErr.setAttribute('role', 'alert');
    colorErr.hidden = true;

    colorBlock.append(colorHead, colorTools, colorHint, colorErr);
    ctrlMap.set('colorPercent', {
      num: colorNum,
      rng: colorRng,
      resetBtn: colorResetBtn,
      errEl: colorErr,
      errId: 'v1420_color_err',
      lblSpan: colorLbl,
      metaSpan: null,
      row: null,
      defaultSlider: 100,
    });

    // Top 2: 4 Rare affix limits (server-wide)
    const affixBlock = document.createElement('div');
    affixBlock.className = 'v14-card';
    affixBlock.style.marginBottom = '12px';

    const affixHead = document.createElement('div');
    affixHead.className = 'v14-tools';
    affixHead.style.justifyContent = 'space-between';
    affixHead.style.marginBottom = '8px';
    const affixTitle = document.createElement('strong');
    affixTitle.id = 'v1420AffixSection';
    const affixScopeBadge = document.createElement('span');
    affixScopeBadge.id = 'v1420AffixScopeBadge';
    affixScopeBadge.className = 'badge';
    affixHead.append(affixTitle, affixScopeBadge);

    const affixGrid = document.createElement('div');
    affixGrid.className = 'v14-row';
    for (const r of ROWS.filter(x => x.group === 'affixes')) {
      affixGrid.append(makeNumberFieldCell(r));
    }
    affixBlock.append(affixHead, affixGrid);

    // Collapsible class socket groups (Weapons / Armour / Other)
    const weaponsDet = document.createElement('details');
    weaponsDet.id = 'v1420WeaponsDet';
    weaponsDet.style.marginBottom = '10px';
    const weaponsSum = document.createElement('summary');
    weaponsSum.id = 'v1420WeaponsSummary';
    weaponsSum.style.cursor = 'pointer';
    const weaponsGrid = document.createElement('div');
    weaponsGrid.className = 'v14-row';
    weaponsGrid.style.marginTop = '8px';
    for (const r of ROWS.filter(x => x.group === 'weapons')) {
      weaponsGrid.append(makeNumberFieldCell(r));
    }
    weaponsDet.append(weaponsSum, weaponsGrid);

    const armourDet = document.createElement('details');
    armourDet.id = 'v1420ArmourDet';
    armourDet.style.marginBottom = '10px';
    const armourSum = document.createElement('summary');
    armourSum.id = 'v1420ArmourSummary';
    armourSum.style.cursor = 'pointer';
    const armourGrid = document.createElement('div');
    armourGrid.className = 'v14-row';
    armourGrid.style.marginTop = '8px';
    for (const r of ROWS.filter(x => x.group === 'armour')) {
      armourGrid.append(makeNumberFieldCell(r));
    }
    armourDet.append(armourSum, armourGrid);

    const otherDet = document.createElement('details');
    otherDet.id = 'v1420OtherDet';
    otherDet.style.marginBottom = '10px';
    const otherSum = document.createElement('summary');
    otherSum.id = 'v1420OtherSummary';
    otherSum.style.cursor = 'pointer';
    const beltRow = document.createElement('div');
    beltRow.className = 'v14-tools';
    beltRow.style.marginTop = '8px';
    const beltLbl = document.createElement('strong');
    beltLbl.id = 'v1420BeltLbl';
    const beltBadge = document.createElement('span');
    beltBadge.id = 'v1420BeltBadge';
    beltBadge.className = 'badge';
    const beltHint = document.createElement('span');
    beltHint.id = 'v1420BeltNote';
    beltHint.className = 'muted';
    beltRow.append(beltLbl, beltBadge, beltHint);
    otherDet.append(otherSum, beltRow);

    // Collapsible All Values table with category filter + search + changed-only + pagination
    const allDet = document.createElement('details');
    allDet.id = 'v1420AllDet';
    const allSum = document.createElement('summary');
    allSum.id = 'v1420AllSummary';
    allSum.style.cursor = 'pointer';

    const filterRow = document.createElement('div');
    filterRow.className = 'v14-row';
    filterRow.style.margin = '8px 0';

    const catWrap = document.createElement('label');
    const catLbl = document.createElement('span');
    catLbl.id = 'v1420CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1420CatSel';
    for (const [val, id] of [
      ['all', 'v1420CatAll'],
      ['affixes', 'v1420CatAffixes'],
      ['weapons', 'v1420CatWeapons'],
      ['armour', 'v1420CatArmour'],
      ['other', 'v1420CatOther'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = id;
      catSel.append(opt);
    }
    catWrap.append(catLbl, catSel);

    const qWrap = document.createElement('label');
    const qLbl = document.createElement('span');
    qLbl.id = 'v1420QueryLbl';
    const qIn = document.createElement('input');
    qIn.id = 'v1420Query';
    qIn.type = 'search';
    qIn.maxLength = 80;
    qIn.setAttribute('autocomplete', 'off');
    qWrap.append(qLbl, qIn);

    const chWrap = document.createElement('label');
    chWrap.className = 'v14-tools';
    const chIn = document.createElement('input');
    chIn.id = 'v1420ChangedOnly';
    chIn.type = 'checkbox';
    const chTxt = document.createElement('span');
    chTxt.id = 'v1420ChangedOnlyLbl';
    chWrap.append(chIn, chTxt);

    filterRow.append(catWrap, qWrap, chWrap);

    const region = document.createElement('div');
    region.id = 'v1420Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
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

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    pager.style.marginTop = '8px';
    const pPrev = document.createElement('button');
    pPrev.id = 'v1420PrevBtn';
    pPrev.type = 'button';
    pPrev.className = 'btn-sm';
    const pOut = document.createElement('output');
    pOut.id = 'v1420PageOut';
    pOut.setAttribute('aria-live', 'polite');
    pOut.textContent = '1 / 1';
    const pNext = document.createElement('button');
    pNext.id = 'v1420NextBtn';
    pNext.type = 'button';
    pNext.className = 'btn-sm';
    pager.append(pPrev, pOut, pNext);

    allDet.append(allSum, filterRow, region, pager);

    root.replaceChildren(
      hdrBar,
      scopeNote,
      errBox,
      previewBox,
      colorBlock,
      affixBlock,
      weaponsDet,
      armourDet,
      otherDet,
      allDet
    );

    // Wire events once (never resetting studioSignal in local handlers).
    onChk.onchange = () => {
      draftFlat.enabled = Boolean(onChk.checked);
      updateStatus();
      syncNav();
    };
    preSel.onchange = () => applyPreset(preSel.value);
    prevBtn.onclick = () => {
      previewOpen = !previewOpen;
      updatePreview();
    };
    ilvlIn.oninput = () => {
      previewIlvl = Math.max(0, Math.min(100, Number(ilvlIn.value) || 0));
      updatePreview();
    };
    qualIn.oninput = () => {
      previewQual = Math.max(0, Math.min(30, Number(qualIn.value) || 0));
      updatePreview();
    };
    chromIn.onchange = () => {
      previewChrom = Boolean(chromIn.checked);
      updatePreview();
    };
    colorRng.oninput = () => {
      const v = Number(colorRng.value);
      draftFlat.colorPercent = v === 100 ? '' : String(v);
      delete fieldErrors.colorPercent;
      syncInputsFromDraft();
      syncNav();
    };
    colorNum.oninput = () => {
      draftFlat.colorPercent = String(colorNum.value ?? '');
      const parsed = parseOptionalInt(draftFlat.colorPercent, 50, 150);
      if (parsed.ok) delete fieldErrors.colorPercent;
      else fieldErrors.colorPercent = st().errInt(50, 150);
      syncInputsFromDraft();
      syncNav();
    };
    colorResetBtn.onclick = () => {
      draftFlat.colorPercent = '';
      delete fieldErrors.colorPercent;
      syncInputsFromDraft();
      syncNav();
    };
    catSel.onchange = () => {
      categoryFilter = catSel.value || 'all';
      tablePage = 1;
      renderAllTable();
    };
    qIn.oninput = () => {
      searchQuery = String(qIn.value || '').slice(0, 80);
      tablePage = 1;
      renderAllTable();
    };
    chIn.onchange = () => {
      changedOnly = Boolean(chIn.checked);
      tablePage = 1;
      renderAllTable();
    };
    pPrev.onclick = () => {
      if (tablePage > 1) {
        tablePage--;
        renderAllTable();
      }
    };
    pNext.onclick = () => {
      tablePage++;
      renderAllTable();
    };
    retryBtn.onclick = () => load({ keepDraft: isDirty() });
  }

  function applyLocalization() {
    const t = st();
    const set = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    set('v1420Title', t.title);
    set('v1420ServerWideBadge', t.serverWide);
    set('v1420BaseBadge', t.baseNote);
    set('v1420OnLbl', t.on);
    set('v1420PresetLbl', t.preset);
    set('v1420OptDefault', t.presetDefault);
    set('v1420PreviewBtn', t.preview);
    set('v1420ScopeNote', t.scopeNote);
    set('v1420LoadErrText', t.errLoad);
    set('v1420Retry', t.retry);
    set('v1420PrevTitle', t.previewTitle);
    set('v1420PrevIlvlLbl', t.prevIlvlLbl);
    set('v1420PrevQualLbl', t.prevQualLbl);
    set('v1420PrevChromLbl', t.prevChromLbl);
    set('v1420Main', t.main);
    set('v1420ColorScopeBadge', t.leagueLayer);
    set('v1420ColorHint', t.colorHint);
    set('v1420AffixSection', t.affixSection);
    set('v1420AffixScopeBadge', t.serverWide);
    set('v1420WeaponsSummary', t.weaponsGroup);
    set('v1420ArmourSummary', t.armourGroup);
    set('v1420OtherSummary', t.otherGroup);
    set('v1420BeltLbl', t.r_belt);
    set('v1420BeltBadge', t.lockedZero);
    set('v1420BeltNote', t.beltNote);
    set('v1420AllSummary', t.allValues);
    set('v1420CatLbl', t.category);
    set('v1420CatAll', t.catAll);
    set('v1420CatAffixes', t.catAffixes);
    set('v1420CatWeapons', t.catWeapons);
    set('v1420CatArmour', t.catArmour);
    set('v1420CatOther', t.catOther);
    set('v1420QueryLbl', t.search);
    set('v1420ChangedOnlyLbl', t.changedOnly);
    set('v1420ThName', t.thName);
    set('v1420ThCat', t.thCategory);
    set('v1420ThBase', t.thBase);
    set('v1420ThVal', t.thValue);
    set('v1420ThAct', t.thAction);
    set('v1420PrevBtn', t.prev);
    set('v1420NextBtn', t.next);

    const colorCtrl = ctrlMap.get('colorPercent');
    if (colorCtrl) {
      if (colorCtrl.num) {
        colorCtrl.num.placeholder = t.inheritPh;
        colorCtrl.num.setAttribute('aria-label', t.main);
      }
      if (colorCtrl.rng) colorCtrl.rng.setAttribute('aria-label', t.main);
      if (colorCtrl.resetBtn) colorCtrl.resetBtn.setAttribute('aria-label', t.resetFieldAria(t.main));
    }

    for (const r of WRITABLE_ROWS) {
      const c = ctrlMap.get('v:' + r.key);
      if (!c) continue;
      const lbl = t[r.i18n];
      if (c.lblSpan) c.lblSpan.textContent = lbl;
      if (c.num) {
        c.num.placeholder = t.basePh(r.base);
        c.num.setAttribute('aria-label', lbl);
      }
      if (c.metaSpan) {
        const mr = metaRowFor(r.key);
        const eff = mr && Number.isFinite(Number(mr.effective)) ? Number(mr.effective) : r.base;
        c.metaSpan.textContent = `${t.rangeMeta(r.base, r.min, r.max)} · ${t.effectiveMeta(eff)}`;
      }
      if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
    }

    const onEl = byId('v1420On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    const reg = byId('v1420Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

    const v = validateFlat(draftFlat, true);
    for (const [k, c] of ctrlMap.entries()) {
      const msg = v.errors[k] || '';
      if (c.errEl) { c.errEl.textContent = msg; c.errEl.hidden = !msg; }
    }
    updateStatus();
    updatePreview();
    renderAllTable();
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
      syncInputsFromDraft();
    } else {
      updateStatus();
      updatePreview();
      renderAllTable();
    }
    applyLocalization();

    ensureStudioNavRegistered();
    if (firstLoad && typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
      studioNav.baseline(VIEW_KEY, readFlatDraft);
    } else if (!keepDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, { ...savedFlat });
    }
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
      syncInputsFromDraft();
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
    const preSel = byId('v1420Preset');
    if (preSel) preSel.value = 'default';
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
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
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
