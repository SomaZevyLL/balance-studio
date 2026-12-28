// Balance Studio V14-07 Nine ailments and curses (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_AILMENTS_I18N = {
  ru: {
    btn: 'Девять состояний и проклятия',
    title: 'Девять состояний и проклятия',
    main: 'Урон со временем',
    second: 'Стихии',
    more: 'Альтернативные состояния',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetShort: 'Короткие состояния',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catDot: 'Урон со временем',
    catElements: 'Стихии',
    catAlt: 'Альтернативные состояния',
    catCurses: 'Проклятия',
    catDebuffs: 'Прокол, иссушение, кровь',
    catThreshold: 'Порог, пределы и замедление',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    atMost: 'Не больше',
    atMostPh: 'Без потолка',
    inheritPh: '100%',
    serverWide: 'Весь сервер',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    dotDurationWarn: 'Увеличение длительности поджога, кровотечения или отравления повышает суммарный урон эффекта. Шанс наложения при этом не меняется.',
    altSharedBanner: 'Одна общая пара регуляторов действует сразу на три альтернативных состояния: Опаление, Хрупкость и Ошеломление.',
    altScorch: 'Опаление',
    altBrittle: 'Хрупкость',
    altSap: 'Ошеломление',
    cursesGroup: 'Проклятия',
    cursesNote: 'Предел проклятий применяется отдельно от лимита меток. При нулевом пределе бонус не выдаётся.',
    debuffsGroup: 'Прокол · Иссушение · Осквернённая кровь',
    debuffsNote: 'Для прокола регулируются длительность, число попаданий при создании и запас урона; убывание зарядов не перемножается повторно.',
    thresholdGroup: 'Порог монстров · пределы · замедление',
    monsterThresholdLbl: 'Порог состояний монстров',
    monsterThresholdHint: 'Общесерверный коэффициент порога состояний монстров (1 по умолчанию, от 0 до 100 с шагом 0.01). Значение 0 возвращает расчёт к базовому здоровью.',
    capsNote: 'Пределы охлаждения и шока масштабируются с учётом особых источников, но не превышают 100%. Замедление можно только ослаблять (50–100%), при этом сохраняются заморозка, обратное охлаждение, пол боссов и верхний предел 90%.',
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры состояний и проклятий',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров состояний и проклятий…',
    errLoad: 'Не удалось загрузить параметры состояний и проклятий.',
    errSave: 'Не удалось сохранить параметры состояний и проклятий.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    errThreshold: 'Введите число от 0 до 100 с шагом 0.01 или оставьте пустым.',
    toastSaved: 'Настройки состояний и проклятий сохранены.',
    previewTitle: 'Пример расчёта до и после',
    prevDotLine: (ig, bl, po) => `Длительность: поджог 4 с → ${ig} с · кровотечение 5 с → ${bl} с · отравление 2 с → ${po} с`,
    prevAltLine: (dur, sc, br, sp) => `Общий эффект (${dur} с): Опаление ${sc}% · Хрупкость ${br}% · Ошеломление ${sp}%`,
    prevCurseLine: (eff, capTxt) => `Проклятия: сила ${eff}% · предел: ${capTxt}`,
    prevCurseNoCap: 'без потолка',
    prevCurseCapSample: cap => `не больше ${cap} (из 4 → ${Math.min(4, cap)})`,
    prevSlowLine: (chRes, slRes) => `Замедление: охлаждение 20% → скорость ${chRes} · замедление монстра 30% → скорость ${slRes}`,
    prevThresholdLine: (val, sw, isZero) => isZero
      ? `Порог состояний монстров (${sw}): 0 (возврат к базовому здоровью)`
      : `Порог состояний монстров (${sw}): ×${val}`,
    r_ignite: 'Поджог',
    r_bleed: 'Кровотечение',
    r_poison: 'Отравление',
    r_chill: 'Охлаждение',
    r_freeze: 'Заморозка',
    r_shock: 'Шок',
    r_altDur: 'Общая длительность',
    r_altEff: 'Общая сила',
    r_curseEff: 'Сила проклятий',
    r_curseCap: 'Предел проклятий',
    r_impaleDur: 'Прокол · время',
    r_impaleHits: 'Прокол · попадания',
    r_impaleDmg: 'Прокол · запас урона',
    r_withered: 'Иссушение · урон хаосом за заряд',
    r_cbDps: 'Осквернённая кровь · урон в секунду',
    r_chillSlow: 'Замедление от охлаждения',
    r_chillCap: 'Предел охлаждения',
    r_shockCap: 'Предел шока',
    r_monSlow: 'Замедление действий монстров',
  },
  en: {
    btn: 'Nine ailments and curses',
    title: 'Nine ailments and curses',
    main: 'Damage over time',
    second: 'Elements',
    more: 'Alternate ailments',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetShort: 'Short ailments',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catDot: 'Damage over time',
    catElements: 'Elements',
    catAlt: 'Alternate ailments',
    catCurses: 'Curses',
    catDebuffs: 'Impale, withered, blood',
    catThreshold: 'Threshold, caps & slowdown',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    atMost: 'At most',
    atMostPh: 'No cap',
    inheritPh: '100%',
    serverWide: 'Server-wide',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    dotDurationWarn: 'Increasing ignite, bleeding, or poison duration increases total damage dealt over the full duration. Infliction chance stays unchanged.',
    altSharedBanner: 'One shared pair of controls governs all three alternate ailments together: Scorch, Brittle, and Sap.',
    altScorch: 'Scorch',
    altBrittle: 'Brittle',
    altSap: 'Sap',
    cursesGroup: 'Curses',
    cursesNote: 'Curse cap is independent of mark limits. Zero base curses never receives a bonus.',
    debuffsGroup: 'Impale · Withered · Corrupted Blood',
    debuffsNote: 'Impale tunes duration, initial hit count, and stored damage; remaining hit decay is never multiplied again.',
    thresholdGroup: 'Monster threshold · caps · slowdown',
    monsterThresholdLbl: 'Monster ailment threshold',
    monsterThresholdHint: 'Server-wide monster ailment threshold scaling (1 default, 0 to 100 in 0.01 steps). Setting 0 reverts to base life.',
    capsNote: 'Chill and shock caps preserve special sources up to 100%. Slowdown can only be softened (50–100%), keeping freeze, reversed chill, boss action floors, and the 90% cap intact.',
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All ailment and curse parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading ailment and curse settings…',
    errLoad: 'Could not load ailment and curse settings.',
    errSave: 'Could not save ailment and curse settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    errThreshold: 'Enter a number from 0 to 100 in 0.01 steps, or leave blank.',
    toastSaved: 'Ailment and curse settings saved.',
    previewTitle: 'Before and after preview',
    prevDotLine: (ig, bl, po) => `Durations: Ignite 4 s → ${ig} s · Bleeding 5 s → ${bl} s · Poison 2 s → ${po} s`,
    prevAltLine: (dur, sc, br, sp) => `Shared alternate effect (${dur} s): Scorch ${sc}% · Brittle ${br}% · Sap ${sp}%`,
    prevCurseLine: (eff, capTxt) => `Curses: effect ${eff}% · cap: ${capTxt}`,
    prevCurseNoCap: 'no cap',
    prevCurseCapSample: cap => `at most ${cap} (4 → ${Math.min(4, cap)})`,
    prevSlowLine: (chRes, slRes) => `Slowdown: 20% chill → speed ${chRes} · 30% monster slow → speed ${slRes}`,
    prevThresholdLine: (val, sw, isZero) => isZero
      ? `Monster ailment threshold (${sw}): 0 (reverts to base life)`
      : `Monster ailment threshold (${sw}): ×${val}`,
    r_ignite: 'Ignite',
    r_bleed: 'Bleeding',
    r_poison: 'Poison',
    r_chill: 'Chill',
    r_freeze: 'Freeze',
    r_shock: 'Shock',
    r_altDur: 'Shared duration',
    r_altEff: 'Shared effect',
    r_curseEff: 'Curse effect',
    r_curseCap: 'Curse cap',
    r_impaleDur: 'Impale duration',
    r_impaleHits: 'Impale hits',
    r_impaleDmg: 'Impale stored damage',
    r_withered: 'Withered chaos taken per stack',
    r_cbDps: 'Corrupted Blood DPS',
    r_chillSlow: 'Chill slowdown',
    r_chillCap: 'Chill cap',
    r_shockCap: 'Shock cap',
    r_monSlow: 'Monster action slowdown',
  }
};

const v14Ailments = (() => {
  const VIEW_KEY = 'v1407';
  const SLUG = 'ailments';
  const PAGE_SIZE = 12;
  const SYS_THRESH_KEY = 'monster_ailment_threshold_scaling';

  const ROWS = [
    { id: 'ignite_base_duration_seconds', i18n: 'r_ignite', group: 'dot', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'bleed_base_duration_seconds', i18n: 'r_bleed', group: 'dot', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'poison_base_seconds', i18n: 'r_poison', group: 'dot', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'chill_duration_seconds', i18n: 'r_chill', group: 'elements', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'freeze_duration_seconds', i18n: 'r_freeze', group: 'elements', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'shock_duration_seconds', i18n: 'r_shock', group: 'elements', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'alternate_ailment_duration_seconds', i18n: 'r_altDur', group: 'alternate', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'alternate_ailment_effect', i18n: 'r_altEff', group: 'alternate', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'curse_magnitude_factor', i18n: 'r_curseEff', group: 'curses', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'wave15_curse_limit', i18n: 'r_curseCap', group: 'curses', mode: 'L', min: 1, max: 20, base: null },
    { id: 'impale_duration_scaled', i18n: 'r_impaleDur', group: 'debuffs', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'impale_hits_total', i18n: 'r_impaleHits', group: 'debuffs', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'impale_stored_damage', i18n: 'r_impaleDmg', group: 'debuffs', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'withered_stack_chaos_taken_pct', i18n: 'r_withered', group: 'debuffs', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'corrupted_blood_on_hit_dps', i18n: 'r_cbDps', group: 'debuffs', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'player_ailment_action_factor', i18n: 'r_chillSlow', group: 'threshold_slow', mode: 'Chill', min: 50, max: 100, base: 100 },
    { id: 'ailment_chill_cap', i18n: 'r_chillCap', group: 'threshold_slow', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'ailment_shock_cap', i18n: 'r_shockCap', group: 'threshold_slow', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'monster_action_speed_factor', i18n: 'r_monSlow', group: 'threshold_slow', mode: 'Slow', min: 50, max: 100, base: 100 },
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
  let previewOpen = false;
  let searchQuery = '';
  let categoryFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

  function makeDefaultFlat() {
    const f = { enabled: false };
    for (const r of ROWS) f['v:' + r.id] = '';
    f['sys:' + SYS_THRESH_KEY] = '';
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

  function at() {
    return V14_AILMENTS_I18N[curLang()] || V14_AILMENTS_I18N.ru;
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
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    for (const r of ROWS) {
      const v = vals[r.id];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (Number.isInteger(n) && (r.mode === 'L' || n !== 100)) {
        out['v:' + r.id] = String(n);
      }
    }
    const sys = c.system && typeof c.system === 'object' ? c.system : {};
    if (sys[SYS_THRESH_KEY] !== undefined && sys[SYS_THRESH_KEY] !== null) {
      const s = Number(sys[SYS_THRESH_KEY]);
      if (Number.isFinite(s) && s >= 0 && s <= 100 && Math.abs(s - 1) > 1e-9) {
        out['sys:' + SYS_THRESH_KEY] = String(Math.round(s * 100) / 100);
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

  function parseOptionalThreshold(raw) {
    const s = String(raw ?? '').trim().replace(',', '.');
    if (s === '') return { ok: true, value: null };
    if (!/^\d+(?:\.\d{1,2})?$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isFinite(n) || n < 0 || n > 100) return { ok: false, value: null };
    const rounded = Math.round(n * 100) / 100;
    return { ok: true, value: Math.abs(rounded - 1) <= 1e-9 ? null : rounded };
  }

  function validateFlat(flat, commitErrors = false) {
    const t = at();
    const errs = {};
    const values = {};
    const system = {};

    for (const r of ROWS) {
      const k = 'v:' + r.id;
      const parsed = parseOptionalInt(flat[k], r.min, r.max);
      if (!parsed.ok) {
        errs[k] = t.errInt(r.min, r.max);
      } else if (parsed.value !== null && (r.mode === 'L' || parsed.value !== 100)) {
        values[r.id] = parsed.value;
      }
    }

    const sysKey = 'sys:' + SYS_THRESH_KEY;
    const th = parseOptionalThreshold(flat[sysKey]);
    if (!th.ok) {
      errs[sysKey] = t.errThreshold;
    } else if (th.value !== null) {
      system[SYS_THRESH_KEY] = th.value;
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
        system,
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
    const onEl = byId('v1407On');
    const preEl = byId('v1407Preset');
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

  function syncInputsFromDraft() {
    const onEl = byId('v1407On');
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
          if (Number.isFinite(n) && n >= Number(c.rng.min) && n <= Number(c.rng.max)) c.rng.value = String(n);
        }
      }
      if (c.resetBtn) c.resetBtn.hidden = valStr.trim() === '';
      const errText = fieldErrors[k] || '';
      if (c.errEl) { c.errEl.textContent = errText; c.errEl.hidden = !errText; }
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
    const t = at();
    const v = validateFlat(draftFlat, false).payload;
    const hasEdits = Object.keys(v.values).length > 0 || Object.keys(v.system).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    const statusBadge = byId('v1407Status');
    if (statusBadge) {
      statusBadge.textContent = !draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isAct ? ' ok' : '');
    }

    const errBox = byId('v1407LoadErr');
    if (errBox) errBox.hidden = !loadFailed;
  }

  function updatePreview() {
    const box = byId('v1407PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = at();
    const v = validateFlat(draftFlat, false).payload;
    const round2 = x => Math.round(x * 100) / 100;

    const ig = round2(4 * (v.values.ignite_base_duration_seconds ?? 100) / 100);
    const bl = round2(5 * (v.values.bleed_base_duration_seconds ?? 100) / 100);
    const po = round2(2 * (v.values.poison_base_seconds ?? 100) / 100);

    const altDur = round2(4 * (v.values.alternate_ailment_duration_seconds ?? 100) / 100);
    const altEff = v.values.alternate_ailment_effect ?? 100;
    const sc = round2(30 * altEff / 100);
    const br = round2(6 * altEff / 100);
    const sp = round2(20 * altEff / 100);

    const curseEff = v.values.curse_magnitude_factor ?? 100;
    const curseCap = v.values.wave15_curse_limit ?? null;
    const capTxt = curseCap === null ? t.prevCurseNoCap : t.prevCurseCapSample(curseCap);

    const chPct = v.values.player_ailment_action_factor ?? 100;
    const chRes = round2(1 - (20 * chPct / 100) / 100);
    const slPct = v.values.monster_action_speed_factor ?? 100;
    const slRes = round2(Math.min(0.9, 1 - 30 * slPct / 10000));

    const threshVal = v.system[SYS_THRESH_KEY] ?? 1;
    const isZero = Math.abs(threshVal) < 1e-9;

    const setLine = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setLine('v1407PrevDot', t.prevDotLine(ig, bl, po));
    setLine('v1407PrevAlt', t.prevAltLine(altDur, sc, br, sp));
    setLine('v1407PrevCurse', t.prevCurseLine(curseEff, capTxt));
    setLine('v1407PrevSlow', t.prevSlowLine(chRes, slRes));
    setLine('v1407PrevThreshold', t.prevThresholdLine(threshVal, t.serverWide, isZero));
  }

  function categoryLabel(group) {
    const t = at();
    if (group === 'dot') return t.catDot;
    if (group === 'elements') return t.catElements;
    if (group === 'alternate') return t.catAlt;
    if (group === 'curses') return t.catCurses;
    if (group === 'debuffs') return t.catDebuffs;
    if (group === 'threshold_slow') return t.catThreshold;
    return t.catAll;
  }

  function renderAllTable() {
    const tbody = byId('v1407Rows');
    const pagerOut = byId('v1407PageOut');
    const prevBtn = byId('v1407PrevBtn');
    const nextBtn = byId('v1407NextBtn');
    if (!tbody) return;

    const t = at();
    const q = searchQuery.trim().toLowerCase();
    const entries = [
      ...ROWS.map(r => ({ kind: 'formula', row: r, group: r.group, ru: V14_AILMENTS_I18N.ru[r.i18n], en: V14_AILMENTS_I18N.en[r.i18n], label: t[r.i18n] })),
      { kind: 'system', group: 'threshold_slow', ru: V14_AILMENTS_I18N.ru.monsterThresholdLbl, en: V14_AILMENTS_I18N.en.monsterThresholdLbl, label: `${t.monsterThresholdLbl} (${t.serverWide})` },
    ];

    const filtered = entries.filter(e => {
      if (categoryFilter !== 'all' && e.group !== categoryFilter) return false;
      const key = e.kind === 'system' ? ('sys:' + SYS_THRESH_KEY) : ('v:' + e.row.id);
      const changed = Boolean(draftFlat[key]?.trim());
      if (changedOnly && !changed) return false;
      if (!q) return true;
      return `${e.ru} ${e.en}`.toLowerCase().includes(q);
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
      for (const e of slice) {
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = e.label;
        const tdCat = document.createElement('td');
        tdCat.textContent = categoryLabel(e.group);
        const tdVal = document.createElement('td');
        const tdAct = document.createElement('td');
        const span = document.createElement('span');

        const key = e.kind === 'system' ? ('sys:' + SYS_THRESH_KEY) : ('v:' + e.row.id);
        const raw = draftFlat[key]?.trim() || '';
        if (e.kind === 'system') {
          tdVal.textContent = raw === '' ? '×1' : '×' + raw;
        } else if (e.row.mode === 'L') {
          tdVal.textContent = raw === '' ? t.atMostPh : `${t.atMost} ${raw}`;
        } else {
          tdVal.textContent = raw === '' ? '100%' : raw + '%';
        }

        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'btn-sm';
        rst.textContent = '↺';
        rst.hidden = raw === '';
        rst.disabled = saving;
        rst.setAttribute('aria-label', t.resetFieldAria(e.label));
        rst.onclick = () => {
          draftFlat[key] = '';
          delete fieldErrors[key];
          syncInputsFromDraft();
          syncNav();
        };
        span.append(rst);
        tdAct.append(span);
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    if (pagerOut) pagerOut.textContent = `${tablePage} / ${totalPages}`;
    if (prevBtn) prevBtn.disabled = tablePage <= 1;
    if (nextBtn) nextBtn.disabled = tablePage >= totalPages;
  }

  function makeFieldControl(spec) {
    const flatKey = 'v:' + spec.id;
    const inputId = 'v1407_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';
    const defaultSlider = spec.mode === 'L' ? spec.max : 100;

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.id = inputId + '_lbl';
    const rangeMeta = document.createElement('small');
    rangeMeta.className = 'muted';
    rangeMeta.textContent = spec.mode === 'L' ? `${spec.min}–${spec.max}` : `${spec.min}–${spec.max}%`;
    head.append(nameEl, rangeMeta);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const rng = document.createElement('input');
    rng.id = rangeId;
    rng.type = 'range';
    rng.min = String(spec.min);
    rng.max = String(spec.max);
    rng.step = '1';
    rng.value = String(defaultSlider);

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = String(spec.min);
    num.max = String(spec.max);
    num.step = '1';

    const resetSpan = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = true;
    resetSpan.append(resetBtn);

    const errEl = document.createElement('small');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    const onEdit = valStr => {
      const trimmed = String(valStr ?? '').trim();
      const isDef = spec.mode !== 'L' && trimmed === '100';
      draftFlat[flatKey] = isDef ? '' : String(valStr ?? '');
      const v = validateFlat(draftFlat, false);
      fieldErrors[flatKey] = v.errors[flatKey] || '';
      if (v.errors[flatKey]) {
        errEl.textContent = v.errors[flatKey];
        errEl.hidden = false;
        num.setAttribute('aria-invalid', 'true');
        num.setAttribute('aria-describedby', errId);
      } else {
        errEl.textContent = '';
        errEl.hidden = true;
        num.removeAttribute('aria-invalid');
        num.removeAttribute('aria-describedby');
      }
      resetBtn.hidden = draftFlat[flatKey].trim() === '';
      const n = Number(trimmed);
      if (trimmed === '') rng.value = String(defaultSlider);
      else if (Number.isInteger(n) && n >= spec.min && n <= spec.max) rng.value = String(n);
      updateStatus();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    rng.oninput = () => {
      num.value = (spec.mode !== 'L' && rng.value === '100') ? '' : rng.value;
      onEdit(num.value);
    };
    num.oninput = () => onEdit(num.value);
    resetBtn.onclick = () => { num.value = ''; rng.value = String(defaultSlider); onEdit(''); };

    ctrlMap.set(flatKey, { num, rng, resetBtn, errEl, errId, lblEl: nameEl, spec, defaultSlider });
    controls.append(rng, num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function makeThresholdControl() {
    const flatKey = 'sys:' + SYS_THRESH_KEY;
    const inputId = 'v1407MonsterThreshold';
    const errId = 'v1407MonsterThresholdErr';

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.id = 'v1407MonsterThresholdLbl';
    const swBadge = document.createElement('span');
    swBadge.id = 'v1407ServerWideBadge';
    swBadge.className = 'badge';
    head.append(nameEl, swBadge);

    const tools = document.createElement('div');
    tools.className = 'v14-tools';

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = '0';
    num.max = '100';
    num.step = '0.01';
    num.placeholder = '1';

    const resetSpan = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = true;
    resetSpan.append(resetBtn);

    const hintEl = document.createElement('small');
    hintEl.id = 'v1407MonsterThresholdHint';
    hintEl.className = 'muted';

    const errEl = document.createElement('small');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    const onEdit = valStr => {
      const trimmed = String(valStr ?? '').trim();
      const parsed = parseOptionalThreshold(trimmed);
      draftFlat[flatKey] = (parsed.ok && parsed.value === null) ? '' : String(valStr ?? '');
      const v = validateFlat(draftFlat, false);
      fieldErrors[flatKey] = v.errors[flatKey] || '';
      if (v.errors[flatKey]) {
        errEl.textContent = v.errors[flatKey];
        errEl.hidden = false;
        num.setAttribute('aria-invalid', 'true');
        num.setAttribute('aria-describedby', errId);
      } else {
        errEl.textContent = '';
        errEl.hidden = true;
        num.removeAttribute('aria-invalid');
        num.removeAttribute('aria-describedby');
      }
      resetBtn.hidden = draftFlat[flatKey].trim() === '';
      updateStatus();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    num.oninput = () => onEdit(num.value);
    resetBtn.onclick = () => { num.value = ''; onEdit(''); };

    ctrlMap.set(flatKey, { num, rng: null, resetBtn, errEl, errId, lblEl: nameEl, isSystem: true, defaultSlider: 1 });
    tools.append(num, resetSpan);
    wrap.append(head, tools, hintEl, errEl);
    return wrap;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();

    let titleEl = byId('v1407Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1407Title';
      titleEl.setAttribute('tabindex', '-1');
    }
    titleEl.style.margin = '0';

    const hdrBar = document.createElement('div');
    hdrBar.className = 'v14-tools';
    hdrBar.style.justifyContent = 'space-between';
    hdrBar.style.marginBottom = '10px';
    const titleGroup = document.createElement('div');
    titleGroup.className = 'v14-tools';
    const baseBadge = document.createElement('span');
    baseBadge.id = 'v1407BaseBadge';
    baseBadge.className = 'badge';
    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1407Status';
    statusBadge.className = 'badge';
    titleGroup.append(titleEl, baseBadge, statusBadge);
    hdrBar.append(titleGroup);

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    topTools.style.marginBottom = '10px';

    const onLbl = document.createElement('label');
    onLbl.className = 'v14-tools';
    const onInput = document.createElement('input');
    onInput.id = 'v1407On';
    onInput.type = 'checkbox';
    onInput.className = 'bs-toggle';
    const onSpan = document.createElement('span');
    onSpan.id = 'v1407OnLbl';
    onLbl.append(onInput, onSpan);

    const presetWrap = document.createElement('label');
    presetWrap.className = 'v14-tools';
    const presetLbl = document.createElement('span');
    presetLbl.id = 'v1407PresetLbl';
    const presetSel = document.createElement('select');
    presetSel.id = 'v1407Preset';
    for (const [val, oid] of [['default', 'v1407PreDef'], ['short_ailments', 'v1407PreShort']]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      presetSel.append(opt);
    }
    presetWrap.append(presetLbl, presetSel);

    const previewBtn = document.createElement('button');
    previewBtn.id = 'v1407PreviewBtn';
    previewBtn.type = 'button';
    previewBtn.className = 'btn-sm';
    topTools.append(onLbl, presetWrap, previewBtn);

    const errBox = document.createElement('div');
    errBox.id = 'v1407LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;
    errBox.style.marginBottom = '10px';
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    errRow.style.justifyContent = 'space-between';
    const errTxt = document.createElement('span');
    errTxt.id = 'v1407LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1407Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errTxt, retryBtn);
    errBox.append(errRow);

    const previewBox = document.createElement('div');
    previewBox.id = 'v1407PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = true;
    previewBox.style.marginBottom = '10px';
    const prevTitle = document.createElement('strong');
    prevTitle.id = 'v1407PreviewTitle';
    previewBox.append(prevTitle);
    for (const pid of ['v1407PrevDot', 'v1407PrevAlt', 'v1407PrevCurse', 'v1407PrevSlow', 'v1407PrevThreshold']) {
      const line = document.createElement('div');
      line.id = pid;
      previewBox.append(line);
    }

    // Group 1: Damage over time (Ignite, Bleeding, Poison)
    const dotHead = document.createElement('h3');
    dotHead.id = 'v1407Main';
    const dotWarn = document.createElement('p');
    dotWarn.id = 'v1407DotWarn';
    dotWarn.className = 'muted';
    dotWarn.style.margin = '0 0 8px';
    const dotGrid = document.createElement('div');
    dotGrid.className = 'v14-row';
    dotGrid.style.marginBottom = '12px';
    for (const r of ROWS.filter(x => x.group === 'dot')) dotGrid.append(makeFieldControl(r));

    // Group 2: Elements (Chill, Freeze, Shock)
    const eleHead = document.createElement('h3');
    eleHead.id = 'v1407Second';
    const eleGrid = document.createElement('div');
    eleGrid.className = 'v14-row';
    eleGrid.style.marginBottom = '12px';
    for (const r of ROWS.filter(x => x.group === 'elements')) eleGrid.append(makeFieldControl(r));

    // Details 1: Alternate ailments (Scorch, Brittle, Sap -> ONE shared pair of inputs!)
    const altDet = document.createElement('details');
    altDet.id = 'v1407AltDet';
    altDet.style.marginBottom = '8px';
    const altSum = document.createElement('summary');
    altSum.id = 'v1407More';
    altSum.style.cursor = 'pointer';
    const altBanner = document.createElement('p');
    altBanner.id = 'v1407AltBanner';
    altBanner.className = 'muted';
    altBanner.style.margin = '8px 0';
    const altBadges = document.createElement('div');
    altBadges.className = 'v14-tools';
    altBadges.style.marginBottom = '8px';
    for (const bid of ['v1407AltScorch', 'v1407AltBrittle', 'v1407AltSap']) {
      const b = document.createElement('span');
      b.id = bid;
      b.className = 'badge';
      altBadges.append(b);
    }
    const altGrid = document.createElement('div');
    altGrid.className = 'v14-row';
    for (const r of ROWS.filter(x => x.group === 'alternate')) altGrid.append(makeFieldControl(r));
    altDet.append(altSum, altBanner, altBadges, altGrid);

    // Details 2: Curses
    const curDet = document.createElement('details');
    curDet.id = 'v1407CursesDet';
    curDet.style.marginBottom = '8px';
    const curSum = document.createElement('summary');
    curSum.id = 'v1407CursesSum';
    curSum.style.cursor = 'pointer';
    const curNote = document.createElement('p');
    curNote.id = 'v1407CursesNote';
    curNote.className = 'muted';
    curNote.style.margin = '8px 0';
    const curGrid = document.createElement('div');
    curGrid.className = 'v14-row';
    for (const r of ROWS.filter(x => x.group === 'curses')) curGrid.append(makeFieldControl(r));
    curDet.append(curSum, curNote, curGrid);

    // Details 3: Impale, Withered, Corrupted Blood
    const debDet = document.createElement('details');
    debDet.id = 'v1407DebuffsDet';
    debDet.style.marginBottom = '8px';
    const debSum = document.createElement('summary');
    debSum.id = 'v1407DebuffsSum';
    debSum.style.cursor = 'pointer';
    const debNote = document.createElement('p');
    debNote.id = 'v1407DebuffsNote';
    debNote.className = 'muted';
    debNote.style.margin = '8px 0';
    const debGrid = document.createElement('div');
    debGrid.className = 'v14-row';
    for (const r of ROWS.filter(x => x.group === 'debuffs')) debGrid.append(makeFieldControl(r));
    debDet.append(debSum, debNote, debGrid);

    // Details 4: Monster threshold (server-wide), caps & slowdown
    const thrDet = document.createElement('details');
    thrDet.id = 'v1407ThresholdDet';
    thrDet.style.marginBottom = '8px';
    const thrSum = document.createElement('summary');
    thrSum.id = 'v1407ThresholdSum';
    thrSum.style.cursor = 'pointer';
    const thrNote = document.createElement('p');
    thrNote.id = 'v1407CapsNote';
    thrNote.className = 'muted';
    thrNote.style.margin = '8px 0';
    const thrGrid = document.createElement('div');
    thrGrid.className = 'v14-row';
    thrGrid.append(makeThresholdControl());
    for (const r of ROWS.filter(x => x.group === 'threshold_slow')) thrGrid.append(makeFieldControl(r));
    thrDet.append(thrSum, thrNote, thrGrid);

    // Details 5: All values table (12/page)
    const allDet = document.createElement('details');
    allDet.id = 'v1407AllDet';
    const allSum = document.createElement('summary');
    allSum.id = 'v1407AllSum';
    allSum.style.cursor = 'pointer';

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';
    tblTools.style.margin = '8px 0';

    const catWrap = document.createElement('label');
    catWrap.className = 'v14-tools';
    const catLbl = document.createElement('span');
    catLbl.id = 'v1407CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1407CatSel';
    for (const [val, oid] of [
      ['all', 'v1407CatAll'], ['dot', 'v1407CatDot'], ['elements', 'v1407CatElements'],
      ['alternate', 'v1407CatAlt'], ['curses', 'v1407CatCurses'],
      ['debuffs', 'v1407CatDebuffs'], ['threshold_slow', 'v1407CatThreshold'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      catSel.append(opt);
    }
    catWrap.append(catLbl, catSel);

    const searchWrap = document.createElement('label');
    searchWrap.className = 'v14-tools';
    const searchLbl = document.createElement('span');
    searchLbl.id = 'v1407SearchLbl';
    const searchInput = document.createElement('input');
    searchInput.id = 'v1407Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;
    searchWrap.append(searchLbl, searchInput);

    const chgWrap = document.createElement('label');
    chgWrap.className = 'v14-tools';
    const chgChk = document.createElement('input');
    chgChk.id = 'v1407ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = document.createElement('span');
    chgLbl.id = 'v1407ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    tblTools.append(catWrap, searchWrap, chgWrap);

    const region = document.createElement('div');
    region.id = 'v1407Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1407ThName', 'v1407ThCat', 'v1407ThVal', 'v1407ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1407Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    pager.style.marginTop = '8px';
    const prevBtn = document.createElement('button');
    prevBtn.id = 'v1407PrevBtn';
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.disabled = true;
    const pageOut = document.createElement('output');
    pageOut.id = 'v1407PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    pageOut.textContent = '1 / 1';
    const nextBtn = document.createElement('button');
    nextBtn.id = 'v1407NextBtn';
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.disabled = true;
    pager.append(prevBtn, pageOut, nextBtn);

    allDet.append(allSum, tblTools, region, pager);

    root.replaceChildren(
      hdrBar, topTools, errBox, previewBox,
      dotHead, dotWarn, dotGrid,
      eleHead, eleGrid,
      altDet, curDet, debDet, thrDet, allDet
    );

    onInput.onchange = () => {
      draftFlat.enabled = Boolean(onInput.checked);
      updateStatus();
      updatePreview();
      syncNav();
    };
    presetSel.onchange = () => applyPreset(presetSel.value);
    previewBtn.onclick = () => { previewOpen = !previewOpen; updatePreview(); };
    retryBtn.onclick = () => load({ keepDraft: isDirty() });

    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    searchInput.oninput = () => { searchQuery = searchInput.value || ''; tablePage = 1; renderAllTable(); };
    chgChk.onchange = () => { changedOnly = Boolean(chgChk.checked); tablePage = 1; renderAllTable(); };
    prevBtn.onclick = () => { if (tablePage > 1) { tablePage--; renderAllTable(); } };
    nextBtn.onclick = () => { tablePage++; renderAllTable(); };

    applyLocalization();
    syncInputsFromDraft();
  }

  function applyPreset(presetId) {
    selectedPreset = presetId;
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (presetId === 'short_ailments') {
      draftFlat['v:ignite_base_duration_seconds'] = '90';
      draftFlat['v:bleed_base_duration_seconds'] = '90';
      draftFlat['v:poison_base_seconds'] = '90';
    } else if (presetId !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === presetId);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values, system: {} });
      }
    }
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
  }

  function applyLocalization() {
    const t = at();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setTxt('v1407Btn', t.btn);
    setTxt('v1407Title', t.title);
    setTxt('v1407BaseBadge', t.baseNote);
    setTxt('v1407OnLbl', t.on);
    setTxt('v1407PresetLbl', t.preset);
    setTxt('v1407PreDef', t.presetDefault);
    setTxt('v1407PreShort', t.presetShort);
    setTxt('v1407PreviewBtn', t.preview);
    setTxt('v1407LoadErrText', t.errLoad);
    setTxt('v1407Retry', t.retry);
    setTxt('v1407PreviewTitle', t.previewTitle);
    setTxt('v1407Main', t.main);
    setTxt('v1407DotWarn', t.dotDurationWarn);
    setTxt('v1407Second', t.second);
    setTxt('v1407More', t.more);
    setTxt('v1407AltBanner', t.altSharedBanner);
    setTxt('v1407AltScorch', t.altScorch);
    setTxt('v1407AltBrittle', t.altBrittle);
    setTxt('v1407AltSap', t.altSap);
    setTxt('v1407CursesSum', t.cursesGroup);
    setTxt('v1407CursesNote', t.cursesNote);
    setTxt('v1407DebuffsSum', t.debuffsGroup);
    setTxt('v1407DebuffsNote', t.debuffsNote);
    setTxt('v1407ThresholdSum', t.thresholdGroup);
    setTxt('v1407CapsNote', t.capsNote);
    setTxt('v1407MonsterThresholdLbl', t.monsterThresholdLbl);
    setTxt('v1407ServerWideBadge', t.serverWide);
    setTxt('v1407MonsterThresholdHint', t.monsterThresholdHint);
    setTxt('v1407AllSum', t.allValues);
    setTxt('v1407CatLbl', t.category);
    setTxt('v1407CatAll', t.catAll);
    setTxt('v1407CatDot', t.catDot);
    setTxt('v1407CatElements', t.catElements);
    setTxt('v1407CatAlt', t.catAlt);
    setTxt('v1407CatCurses', t.catCurses);
    setTxt('v1407CatDebuffs', t.catDebuffs);
    setTxt('v1407CatThreshold', t.catThreshold);
    setTxt('v1407SearchLbl', t.search);
    setTxt('v1407ChangedOnlyLbl', t.changedOnly);
    setTxt('v1407ThName', t.thName);
    setTxt('v1407ThCat', t.thCategory);
    setTxt('v1407ThVal', t.thValue);
    setTxt('v1407ThAct', t.thAction);
    setTxt('v1407PrevBtn', t.prev);
    setTxt('v1407NextBtn', t.next);

    for (const [, c] of ctrlMap.entries()) {
      if (c.isSystem) {
        if (c.num) c.num.setAttribute('aria-label', t.monsterThresholdLbl);
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(t.monsterThresholdLbl));
      } else if (c.spec) {
        const baseLbl = t[c.spec.i18n];
        const displayLbl = c.spec.mode === 'L' ? `${baseLbl} (${t.atMost})` : baseLbl;
        if (c.lblEl) c.lblEl.textContent = displayLbl;
        if (c.num) {
          c.num.setAttribute('aria-label', displayLbl);
          c.num.placeholder = c.spec.mode === 'L' ? t.atMostPh : t.inheritPh;
        }
        if (c.rng) c.rng.setAttribute('aria-label', displayLbl);
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(baseLbl));
      }
    }

    const onEl = byId('v1407On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    const reg = byId('v1407Region');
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
    }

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
      emitToast(Object.values(v.errors)[0] || at().errSave, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? at().errConflict
          : (res?.message || at().errSave);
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

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(at().toastSaved, 'ok');
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
    }
  }

  async function savePart(keys, opts = {}) {
    if (!Array.isArray(keys) || keys.length === 0) return save(opts);
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const partialFlat = { ...savedFlat };
    for (const k of keys) {
      if (k in draftFlat) partialFlat[k] = draftFlat[k];
    }
    const v = validateFlat(partialFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      emitToast(Object.values(v.errors)[0] || at().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true, keys);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        emitToast(res?.status === 409 ? at().errConflict : (res?.message || at().errSave), 'err');
        return false;
      }
      if (res.data.meta !== undefined) lastMeta = res.data.meta;
      const acceptedFull = configToFlat(res.data.config);
      const patch = {};
      for (const k of keys) {
        if (k in acceptedFull) {
          savedFlat[k] = acceptedFull[k];
          draftFlat[k] = acceptedFull[k];
          patch[k] = acceptedFull[k];
        }
      }
      syncInputsFromDraft();
      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, patch);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      return true;
    } finally {
      saving = false;
      setControlsLocked(false, keys);
    }
  }

  function discard() {
    draftFlat = { ...savedFlat };
    fieldErrors = {};
    selectedPreset = 'default';
    const preSel = byId('v1407Preset');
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
      tab: 'difficulty',
      key: SLUG,
      readOnly: false,
      title: {
        ru: V14_AILMENTS_I18N.ru.title,
        en: V14_AILMENTS_I18N.en.title,
      },
      aliases: 'поджог кровь яд холод шок заморозка опаление хрупкость ошеломление метки ignite bleed poison chill freeze shock scorch brittle sap hex mark прокол иссушение порог impale withered corrupted blood',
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
    savePart,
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

if (typeof window !== 'undefined') window.v14Ailments = v14Ailments;
