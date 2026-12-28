// Balance Studio V14-09 Charges (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_CHARGES_I18N = {
  ru: {
    btn: 'Заряды',
    title: 'Заряды',
    main: 'Длительность',
    second: 'Выносливость',
    more: 'Ярость и энергия',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetLonger: 'Дольше',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catDuration: 'Длительность и предел',
    catEndurance: 'Выносливость',
    catScales: 'Свойства за заряд',
    catRage: 'Ярость',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    inheritPh: '100%',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    combatNote: 'Свойства за заряд меняются группами целиком без потери связанных строк; отрицательные штрафы физического снижения сохраняют знак.',
    stdCapTitle: 'Обычный предел зарядов',
    stdCapExtraLbl: 'Прибавка к максимуму (+0…3)',
    stdCapLimitLbl: 'Не больше (1…20)',
    stdCapExtraPh: '0',
    stdCapLimitPh: 'Без потолка',
    stdCapHint: 'Прибавка действует только при положительном максимуме; потолок ограничивает итог сверху.',
    scalesGroupTitle: 'Сила свойств за заряд (8 групп)',
    scalesRowsBadge: n => (n === 1 ? '1 строка' : `${n} строки`),
    rageGroupTitle: 'Ярость · потеря и максимум',
    rageDelayHint: 'При неположительной скорости восстановления задержки ранний выход таймера сохраняется.',
    conflictHaltedNote: 'Обнаружен конфликт отката слоя зарядов. Проверьте состояние сервера перед повтором.',
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры зарядов и ярости',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров зарядов…',
    errLoad: 'Не удалось загрузить параметры зарядов.',
    errSave: 'Не удалось сохранить параметры зарядов.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    toastSaved: 'Настройки зарядов сохранены.',
    previewTitle: 'Пример расчёта до и после',
    prevDurLine: (pct, ms) => `Время действия (${pct}%): 10 000 мс → ${ms} мс (0 → 0)`,
    prevCapLine: (zeroRes, threeRes) => `Обычный предел: 0 → ${zeroRes} · 3 → ${threeRes}`,
    prevRedLine: (pPct, pNeg, pPos, ePct, ePos) => `Выносливость: физ. (${pPct}%) −20% → ${pNeg}%, +12% → ${pPos}% · стихии (${ePct}%) 12% → ${ePos}%`,
    prevRageLine: (dPct, dSec, lPct, lRate, mPct, mVal) => `Ярость: задержка (${dPct}%) 2 с → ${dSec} с · потеря (${lPct}%) 10/с → ${lRate}/с · максимум (${mPct}%) 30 → ${mVal}`,
    prevScalesLine: (count, sample) => count === 0
      ? 'Свойства за заряд: исходная сила (100%)'
      : `Свойства за заряд: изменено групп ${count} (${sample})`,
    r_duration: 'Время действия',
    r_stdCap: 'Обычный предел',
    r_physRed: 'Снижение физического урона',
    r_eleRed: 'Снижение стихийного урона',
    r_rageDelay: 'Ярость · задержка потери',
    r_rageLoss: 'Ярость · потеря в секунду',
    r_rageMax: 'Ярость · максимум',
    s_bleed: 'Кровотечение',
    s_coldDot: 'Постепенный урон холодом',
    s_eleTaken: 'Получаемый стихийный урон',
    s_evasion: 'Уклонение',
    s_recovery: 'Скорость восстановления',
    s_manaCost: 'Затраты маны',
    s_pen: 'Пробивание',
    s_armour: 'Броня',
  },
  en: {
    btn: 'Charges',
    title: 'Charges',
    main: 'Duration',
    second: 'Endurance',
    more: 'Frenzy and power',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetLonger: 'Longer',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catDuration: 'Duration & cap',
    catEndurance: 'Endurance',
    catScales: 'Per-charge effects',
    catRage: 'Rage',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    inheritPh: '100%',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    combatNote: 'Per-charge modifier groups scale all linked rows together; negative physical reduction penalties preserve their sign.',
    stdCapTitle: 'Standard charge cap',
    stdCapExtraLbl: 'Bonus maximum (+0…3)',
    stdCapLimitLbl: 'At most (1…20)',
    stdCapExtraPh: '0',
    stdCapLimitPh: 'No cap',
    stdCapHint: 'Bonus applies only when base maximum is positive; the ceiling caps the resulting total.',
    scalesGroupTitle: 'Per-charge effect strength (8 groups)',
    scalesRowsBadge: n => (n === 1 ? '1 row' : `${n} rows`),
    rageGroupTitle: 'Rage · loss and maximum',
    rageDelayHint: 'Non-positive delay recovery rate keeps its early-exit stalled timer behavior.',
    conflictHaltedNote: 'A charge layer rollback conflict was detected. Inspect server state before retrying.',
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All charge and Rage parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading charge settings…',
    errLoad: 'Could not load charge settings.',
    errSave: 'Could not save charge settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    toastSaved: 'Charge settings saved.',
    previewTitle: 'Before and after preview',
    prevDurLine: (pct, ms) => `Duration (${pct}%): 10 000 ms → ${ms} ms (0 → 0)`,
    prevCapLine: (zeroRes, threeRes) => `Standard cap: 0 → ${zeroRes} · 3 → ${threeRes}`,
    prevRedLine: (pPct, pNeg, pPos, ePct, ePos) => `Endurance: physical (${pPct}%) −20% → ${pNeg}%, +12% → ${pPos}% · elemental (${ePct}%) 12% → ${ePos}%`,
    prevRageLine: (dPct, dSec, lPct, lRate, mPct, mVal) => `Rage: delay (${dPct}%) 2 s → ${dSec} s · loss (${lPct}%) 10/s → ${lRate}/s · maximum (${mPct}%) 30 → ${mVal}`,
    prevScalesLine: (count, sample) => count === 0
      ? 'Per-charge effects: original strength (100%)'
      : `Per-charge effects: ${count} group(s) changed (${sample})`,
    r_duration: 'Duration',
    r_stdCap: 'Standard cap',
    r_physRed: 'Physical reduction',
    r_eleRed: 'Elemental reduction',
    r_rageDelay: 'Rage loss delay',
    r_rageLoss: 'Rage loss per second',
    r_rageMax: 'Maximum Rage',
    s_bleed: 'Bleeding',
    s_coldDot: 'Cold damage over time',
    s_eleTaken: 'Elemental damage taken',
    s_evasion: 'Evasion',
    s_recovery: 'Recovery rate',
    s_manaCost: 'Mana cost',
    s_pen: 'Penetration',
    s_armour: 'Armour',
  }
};

const v14Charges = (() => {
  const VIEW_KEY = 'v1409';
  const SLUG = 'charges';
  const PAGE_SIZE = 12;

  const ROWS = [
    { id: 'charge_duration_ms', i18n: 'r_duration', group: 'duration', mode: 'Charge', min: 25, max: 400, base: 100 },
    { id: 'charge_maximum_standard', i18n: 'r_stdCap', group: 'duration', mode: 'PlusL', min: 0, max: 3, base: 0 },
    { id: 'charge_physical_reduction_capped', i18n: 'r_physRed', group: 'endurance', mode: 'C90', min: 50, max: 150, base: 100 },
    { id: 'charge_elemental_reduction_capped', i18n: 'r_eleRed', group: 'endurance', mode: 'C90', min: 50, max: 150, base: 100 },
    { id: 'rage_loss_delay_seconds', i18n: 'r_rageDelay', group: 'rage', mode: 'Delay', min: 10, max: 300, base: 100 },
    { id: 'rage_loss_per_second', i18n: 'r_rageLoss', group: 'rage', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'rage_maximum', i18n: 'r_rageMax', group: 'rage', mode: 'I1', min: 50, max: 150, base: 100 },
  ];

  const SCALE_GROUPS = [
    { stat: 'bleed_damage_+%_per_endurance_charge', i18n: 's_bleed', rows: 1, baseScale: 1 },
    { stat: 'cold_damage_over_time_multiplier_+_per_power_charge', i18n: 's_coldDot', rows: 1, baseScale: 1 },
    { stat: 'elemental_damage_taken_+%_per_endurance_charge', i18n: 's_eleTaken', rows: 3, baseScale: 1 },
    { stat: 'evasion_rating_+%_per_endurance_charge', i18n: 's_evasion', rows: 1, baseScale: 1 },
    { stat: 'life_mana_es_recovery_rate_+%_per_endurance_charge', i18n: 's_recovery', rows: 3, baseScale: 1 },
    { stat: 'mana_cost_-%_per_endurance_charge', i18n: 's_manaCost', rows: 1, baseScale: -1 },
    { stat: 'penetrate_elemental_resistance_per_frenzy_charge_%', i18n: 's_pen', rows: 1, baseScale: 1 },
    { stat: 'physical_damage_reduction_rating_+%_per_frenzy_charge', i18n: 's_armour', rows: 1, baseScale: 1 },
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
    for (const r of ROWS) {
      if (r.mode === 'PlusL') {
        f['pl:' + r.id + ':extra'] = '';
        f['pl:' + r.id + ':limit'] = '';
      } else {
        f['v:' + r.id] = '';
      }
    }
    for (const g of SCALE_GROUPS) f['sc:' + g.stat] = '';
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

  function ct() {
    return V14_CHARGES_I18N[curLang()] || V14_CHARGES_I18N.ru;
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
      if (r.mode === 'PlusL' && typeof v === 'object') {
        const ex = Number(v.extra);
        const lim = v.limit === null || v.limit === undefined ? null : Number(v.limit);
        out['pl:' + r.id + ':extra'] = Number.isInteger(ex) && ex > 0 && ex <= 3 ? String(ex) : '';
        out['pl:' + r.id + ':limit'] = lim !== null && Number.isInteger(lim) && lim >= 1 && lim <= 20 ? String(lim) : '';
      } else {
        const n = Number(v);
        if (Number.isInteger(n) && n !== 100) out['v:' + r.id] = String(n);
      }
    }
    const sc = c.scales && typeof c.scales === 'object' ? c.scales : {};
    for (const g of SCALE_GROUPS) {
      const v = sc[g.stat];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (Number.isInteger(n) && n >= 50 && n <= 150 && n !== 100) out['sc:' + g.stat] = String(n);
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
    const t = ct();
    const errs = {};
    const values = {};
    const scales = {};

    for (const r of ROWS) {
      if (r.mode === 'PlusL') {
        const kEx = 'pl:' + r.id + ':extra';
        const kLim = 'pl:' + r.id + ':limit';
        const ex = parseOptionalInt(flat[kEx], 0, 3);
        const lim = parseOptionalInt(flat[kLim], 1, 20);
        if (!ex.ok) errs[kEx] = t.errInt(0, 3);
        if (!lim.ok) errs[kLim] = t.errInt(1, 20);
        if (ex.ok && lim.ok) {
          const ev = ex.value ?? 0;
          const lv = lim.value;
          if (ev !== 0 || lv !== null) values[r.id] = { extra: ev, limit: lv };
        }
      } else {
        const k = 'v:' + r.id;
        const parsed = parseOptionalInt(flat[k], r.min, r.max);
        if (!parsed.ok) errs[k] = t.errInt(r.min, r.max);
        else if (parsed.value !== null && parsed.value !== 100) values[r.id] = parsed.value;
      }
    }

    for (const g of SCALE_GROUPS) {
      const k = 'sc:' + g.stat;
      const parsed = parseOptionalInt(flat[k], 50, 150);
      if (!parsed.ok) errs[k] = t.errInt(50, 150);
      else if (parsed.value !== null && parsed.value !== 100) scales[g.stat] = parsed.value;
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
        scales,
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
    const onEl = byId('v1409On');
    const preEl = byId('v1409Preset');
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
    const onEl = byId('v1409On');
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
    const t = ct();
    const v = validateFlat(draftFlat, false).payload;
    const hasEdits = Object.keys(v.values).length > 0 || Object.keys(v.scales).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    const statusBadge = byId('v1409Status');
    if (statusBadge) {
      statusBadge.textContent = !draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isAct ? ' ok' : '');
    }

    const conflictBox = byId('v1409ConflictNote');
    if (conflictBox) {
      conflictBox.textContent = t.conflictHaltedNote;
      conflictBox.hidden = !(lastMeta && lastMeta.conflictHalted === true);
    }

    const errBox = byId('v1409LoadErr');
    if (errBox) errBox.hidden = !loadFailed;
  }

  function updatePreview() {
    const box = byId('v1409PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = ct();
    const p = validateFlat(draftFlat, false).payload;
    const r2 = x => Math.round(x * 100) / 100;

    const durPct = p.values.charge_duration_ms ?? 100;
    const durMs = Math.max(1, Math.round(10000 * durPct / 100));

    const pl = p.values.charge_maximum_standard || { extra: 0, limit: null };
    const evalCap = base => {
      const added = base <= 0 ? base : base + (pl.extra || 0);
      return pl.limit !== null && pl.limit !== undefined ? Math.min(pl.limit, added) : added;
    };

    const pPct = p.values.charge_physical_reduction_capped ?? 100;
    const pNeg = Math.min(90, r2(-20 * pPct / 100));
    const pPos = Math.min(90, r2(12 * pPct / 100));
    const ePct = p.values.charge_elemental_reduction_capped ?? 100;
    const ePos = Math.max(0, Math.min(90, r2(12 * ePct / 100)));

    const dPct = p.values.rage_loss_delay_seconds ?? 100;
    const dSec = r2(2 * dPct / 100);
    const lPct = p.values.rage_loss_per_second ?? 100;
    const lRate = r2(10 * lPct / 100);
    const mPct = p.values.rage_maximum ?? 100;
    const mVal = Math.max(1, Math.round(30 * mPct / 100));

    const scKeys = Object.keys(p.scales);
    const sampleNames = SCALE_GROUPS
      .filter(g => p.scales[g.stat] !== undefined)
      .slice(0, 2)
      .map(g => `${t[g.i18n]} ${p.scales[g.stat]}%`)
      .join(', ');

    const setLine = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setLine('v1409PrevDur', t.prevDurLine(durPct, durMs));
    setLine('v1409PrevCap', t.prevCapLine(evalCap(0), evalCap(3)));
    setLine('v1409PrevRed', t.prevRedLine(pPct, pNeg, pPos, ePct, ePos));
    setLine('v1409PrevRage', t.prevRageLine(dPct, dSec, lPct, lRate, mPct, mVal));
    setLine('v1409PrevScales', t.prevScalesLine(scKeys.length, sampleNames));
  }

  function categoryLabel(group) {
    const t = ct();
    if (group === 'duration') return t.catDuration;
    if (group === 'endurance') return t.catEndurance;
    if (group === 'scales') return t.catScales;
    if (group === 'rage') return t.catRage;
    return t.catAll;
  }

  function renderAllTable() {
    const tbody = byId('v1409Rows');
    const pagerOut = byId('v1409PageOut');
    const prevBtn = byId('v1409PrevBtn');
    const nextBtn = byId('v1409NextBtn');
    if (!tbody) return;

    const t = ct();
    const q = searchQuery.trim().toLowerCase();
    const entries = [
      ...ROWS.map(r => {
        if (r.mode === 'PlusL') {
          const ex = draftFlat['pl:' + r.id + ':extra']?.trim() || '';
          const lim = draftFlat['pl:' + r.id + ':limit']?.trim() || '';
          const parts = [];
          if (ex) parts.push('+' + ex);
          if (lim) parts.push('≤ ' + lim);
          return {
            group: r.group,
            ru: V14_CHARGES_I18N.ru[r.i18n],
            en: V14_CHARGES_I18N.en[r.i18n],
            label: t[r.i18n],
            valText: parts.length ? parts.join(' · ') : '0',
            changed: Boolean(ex || lim),
            reset: () => {
              draftFlat['pl:' + r.id + ':extra'] = '';
              draftFlat['pl:' + r.id + ':limit'] = '';
              delete fieldErrors['pl:' + r.id + ':extra'];
              delete fieldErrors['pl:' + r.id + ':limit'];
              syncInputsFromDraft();
              syncNav();
            },
          };
        }
        const k = 'v:' + r.id;
        const raw = draftFlat[k]?.trim() || '';
        return {
          group: r.group,
          ru: V14_CHARGES_I18N.ru[r.i18n],
          en: V14_CHARGES_I18N.en[r.i18n],
          label: t[r.i18n],
          valText: raw === '' ? '100%' : raw + '%',
          changed: raw !== '',
          reset: () => {
            draftFlat[k] = '';
            delete fieldErrors[k];
            syncInputsFromDraft();
            syncNav();
          },
        };
      }),
      ...SCALE_GROUPS.map(g => {
        const k = 'sc:' + g.stat;
        const raw = draftFlat[k]?.trim() || '';
        return {
          group: 'scales',
          ru: V14_CHARGES_I18N.ru[g.i18n],
          en: V14_CHARGES_I18N.en[g.i18n],
          label: `${t[g.i18n]} (${t.scalesRowsBadge(g.rows)})`,
          valText: raw === '' ? '100%' : raw + '%',
          changed: raw !== '',
          reset: () => {
            draftFlat[k] = '';
            delete fieldErrors[k];
            syncInputsFromDraft();
            syncNav();
          },
        };
      }),
    ];

    const filtered = entries.filter(e => {
      if (categoryFilter !== 'all' && e.group !== categoryFilter) return false;
      if (changedOnly && !e.changed) return false;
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
        tdVal.textContent = e.valText;
        const tdAct = document.createElement('td');
        const span = document.createElement('span');
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'btn-sm';
        rst.textContent = '↺';
        rst.hidden = !e.changed;
        rst.disabled = saving;
        rst.setAttribute('aria-label', t.resetFieldAria(e.label));
        rst.onclick = e.reset;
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

  function makePercentControl(flatKey, inputId, min, max, i18nKey, extraBadgeRows = 0) {
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.id = inputId + '_lbl';
    const metaRight = document.createElement('small');
    metaRight.className = 'muted';
    metaRight.id = inputId + '_meta';
    metaRight.textContent = `${min}–${max}%`;
    head.append(nameEl, metaRight);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const rng = document.createElement('input');
    rng.id = rangeId;
    rng.type = 'range';
    rng.min = String(min);
    rng.max = String(max);
    rng.step = '1';
    rng.value = '100';

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = String(min);
    num.max = String(max);
    num.step = '1';
    num.placeholder = '100%';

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
      draftFlat[flatKey] = trimmed === '100' ? '' : String(valStr ?? '');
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
      if (trimmed === '') rng.value = '100';
      else if (Number.isInteger(n) && n >= min && n <= max) rng.value = String(n);
      updateStatus();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    rng.oninput = () => { num.value = rng.value === '100' ? '' : rng.value; onEdit(num.value); };
    num.oninput = () => onEdit(num.value);
    resetBtn.onclick = () => { num.value = ''; rng.value = '100'; onEdit(''); };

    ctrlMap.set(flatKey, { num, rng, resetBtn, errEl, errId, lblEl: nameEl, metaEl: metaRight, i18nKey, min, max, extraBadgeRows, defaultSlider: 100, kind: 'pct' });
    controls.append(rng, num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function makePlusLBlock(spec) {
    const card = document.createElement('div');
    card.className = 'v14-card';
    card.style.marginBottom = '12px';

    const title = document.createElement('strong');
    title.id = 'v1409StdCapTitle';
    const hint = document.createElement('p');
    hint.id = 'v1409StdCapHint';
    hint.className = 'muted';
    hint.style.margin = '4px 0 8px';

    const row = document.createElement('div');
    row.className = 'v14-row';

    const parts = [
      { key: 'extra', id: 'v1409_pl_extra', min: 0, max: 3, neutral: '0', lblKey: 'stdCapExtraLbl', phKey: 'stdCapExtraPh' },
      { key: 'limit', id: 'v1409_pl_limit', min: 1, max: 20, neutral: '', lblKey: 'stdCapLimitLbl', phKey: 'stdCapLimitPh' },
    ];

    for (const part of parts) {
      const flatKey = 'pl:' + spec.id + ':' + part.key;
      const errId = part.id + '_err';

      const lbl = document.createElement('label');
      lbl.setAttribute('for', part.id);
      const spanLbl = document.createElement('span');
      spanLbl.id = part.id + '_lbl';

      const tools = document.createElement('div');
      tools.className = 'v14-tools';

      const num = document.createElement('input');
      num.id = part.id;
      num.type = 'number';
      num.min = String(part.min);
      num.max = String(part.max);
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
        draftFlat[flatKey] = (part.neutral !== '' && trimmed === part.neutral) ? '' : String(valStr ?? '');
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

      ctrlMap.set(flatKey, { num, rng: null, resetBtn, errEl, errId, lblEl: spanLbl, lblKey: part.lblKey, phKey: part.phKey, kind: 'pl' });
      tools.append(num, resetSpan);
      lbl.append(spanLbl, tools, errEl);
      row.append(lbl);
    }

    card.append(title, hint, row);
    return card;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();

    let titleEl = byId('v1409Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1409Title';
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
    baseBadge.id = 'v1409BaseBadge';
    baseBadge.className = 'badge';
    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1409Status';
    statusBadge.className = 'badge';
    titleGroup.append(titleEl, baseBadge, statusBadge);
    hdrBar.append(titleGroup);

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    topTools.style.marginBottom = '10px';

    const onLbl = document.createElement('label');
    onLbl.className = 'v14-tools';
    const onInput = document.createElement('input');
    onInput.id = 'v1409On';
    onInput.type = 'checkbox';
    onInput.className = 'bs-toggle';
    const onSpan = document.createElement('span');
    onSpan.id = 'v1409OnLbl';
    onLbl.append(onInput, onSpan);

    const presetWrap = document.createElement('label');
    presetWrap.className = 'v14-tools';
    const presetLbl = document.createElement('span');
    presetLbl.id = 'v1409PresetLbl';
    const presetSel = document.createElement('select');
    presetSel.id = 'v1409Preset';
    for (const [val, oid] of [['default', 'v1409PreDef'], ['longer', 'v1409PreLonger']]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      presetSel.append(opt);
    }
    presetWrap.append(presetLbl, presetSel);

    const previewBtn = document.createElement('button');
    previewBtn.id = 'v1409PreviewBtn';
    previewBtn.type = 'button';
    previewBtn.className = 'btn-sm';
    topTools.append(onLbl, presetWrap, previewBtn);

    const combatNote = document.createElement('p');
    combatNote.id = 'v1409CombatNote';
    combatNote.className = 'muted';
    combatNote.style.margin = '0 0 10px';

    const conflictBox = document.createElement('div');
    conflictBox.id = 'v1409ConflictNote';
    conflictBox.className = 'warn-banner';
    conflictBox.setAttribute('role', 'alert');
    conflictBox.hidden = true;
    conflictBox.style.marginBottom = '10px';

    const errBox = document.createElement('div');
    errBox.id = 'v1409LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;
    errBox.style.marginBottom = '10px';
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    errRow.style.justifyContent = 'space-between';
    const errTxt = document.createElement('span');
    errTxt.id = 'v1409LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1409Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errTxt, retryBtn);
    errBox.append(errRow);

    const previewBox = document.createElement('div');
    previewBox.id = 'v1409PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = true;
    previewBox.style.marginBottom = '10px';
    const prevTitle = document.createElement('strong');
    prevTitle.id = 'v1409PreviewTitle';
    previewBox.append(prevTitle);
    for (const pid of ['v1409PrevDur', 'v1409PrevCap', 'v1409PrevRed', 'v1409PrevRage', 'v1409PrevScales']) {
      const line = document.createElement('div');
      line.id = pid;
      previewBox.append(line);
    }

    // Duration (#v1409Main) + Standard Cap (separate block)
    const mainHead = document.createElement('h3');
    mainHead.id = 'v1409Main';
    const durGrid = document.createElement('div');
    durGrid.className = 'v14-row';
    durGrid.style.marginBottom = '12px';
    durGrid.append(makePercentControl('v:charge_duration_ms', 'v1409_f_r_duration', 25, 400, 'r_duration'));

    const capBlock = makePlusLBlock(ROWS[1]);

    // Endurance (#v1409Second)
    const secondHead = document.createElement('h3');
    secondHead.id = 'v1409Second';
    const endGrid = document.createElement('div');
    endGrid.className = 'v14-row';
    endGrid.style.marginBottom = '12px';
    endGrid.append(
      makePercentControl('v:charge_physical_reduction_capped', 'v1409_f_r_physRed', 50, 150, 'r_physRed'),
      makePercentControl('v:charge_elemental_reduction_capped', 'v1409_f_r_eleRed', 50, 150, 'r_eleRed')
    );

    // Details 1: Frenzy and power (#v1409More) — 8 per-charge groups (12 rows)
    const fpDet = document.createElement('details');
    fpDet.id = 'v1409ScalesDet';
    fpDet.style.marginBottom = '8px';
    const fpSum = document.createElement('summary');
    fpSum.id = 'v1409More';
    fpSum.style.cursor = 'pointer';
    const fpSub = document.createElement('h4');
    fpSub.id = 'v1409ScalesSub';
    fpSub.style.margin = '10px 0 6px';
    const fpGrid = document.createElement('div');
    fpGrid.className = 'v14-row';
    for (const g of SCALE_GROUPS) {
      fpGrid.append(makePercentControl('sc:' + g.stat, 'v1409_sc_' + g.i18n, 50, 150, g.i18n, g.rows));
    }
    fpDet.append(fpSum, fpSub, fpGrid);

    // Details 2: Rage (separate group)
    const rageDet = document.createElement('details');
    rageDet.id = 'v1409RageDet';
    rageDet.style.marginBottom = '8px';
    const rageSum = document.createElement('summary');
    rageSum.id = 'v1409RageSum';
    rageSum.style.cursor = 'pointer';
    const rageHint = document.createElement('p');
    rageHint.id = 'v1409RageHint';
    rageHint.className = 'muted';
    rageHint.style.margin = '8px 0';
    const rageGrid = document.createElement('div');
    rageGrid.className = 'v14-row';
    rageGrid.append(
      makePercentControl('v:rage_loss_delay_seconds', 'v1409_f_r_rageDelay', 10, 300, 'r_rageDelay'),
      makePercentControl('v:rage_loss_per_second', 'v1409_f_r_rageLoss', 50, 150, 'r_rageLoss'),
      makePercentControl('v:rage_maximum', 'v1409_f_r_rageMax', 50, 150, 'r_rageMax')
    );
    rageDet.append(rageSum, rageHint, rageGrid);

    // Details 3: All values table
    const allDet = document.createElement('details');
    allDet.id = 'v1409AllDet';
    const allSum = document.createElement('summary');
    allSum.id = 'v1409AllSum';
    allSum.style.cursor = 'pointer';

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';
    tblTools.style.margin = '8px 0';

    const catWrap = document.createElement('label');
    catWrap.className = 'v14-tools';
    const catLbl = document.createElement('span');
    catLbl.id = 'v1409CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1409CatSel';
    for (const [val, oid] of [
      ['all', 'v1409CatAll'],
      ['duration', 'v1409CatDur'],
      ['endurance', 'v1409CatEnd'],
      ['scales', 'v1409CatScales'],
      ['rage', 'v1409CatRage'],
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
    searchLbl.id = 'v1409SearchLbl';
    const searchInput = document.createElement('input');
    searchInput.id = 'v1409Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;
    searchWrap.append(searchLbl, searchInput);

    const chgWrap = document.createElement('label');
    chgWrap.className = 'v14-tools';
    const chgChk = document.createElement('input');
    chgChk.id = 'v1409ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = document.createElement('span');
    chgLbl.id = 'v1409ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    tblTools.append(catWrap, searchWrap, chgWrap);

    const region = document.createElement('div');
    region.id = 'v1409Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1409ThName', 'v1409ThCat', 'v1409ThVal', 'v1409ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1409Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    pager.style.marginTop = '8px';
    const prevBtn = document.createElement('button');
    prevBtn.id = 'v1409PrevBtn';
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.disabled = true;
    const pageOut = document.createElement('output');
    pageOut.id = 'v1409PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    pageOut.textContent = '1 / 1';
    const nextBtn = document.createElement('button');
    nextBtn.id = 'v1409NextBtn';
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.disabled = true;
    pager.append(prevBtn, pageOut, nextBtn);

    allDet.append(allSum, tblTools, region, pager);

    root.replaceChildren(
      hdrBar, topTools, combatNote, conflictBox, errBox, previewBox,
      mainHead, durGrid, capBlock,
      secondHead, endGrid,
      fpDet, rageDet, allDet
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
    if (presetId === 'longer') {
      draftFlat['v:charge_duration_ms'] = '110';
    } else if (presetId !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === presetId);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values, scales: {} });
      }
    }
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
  }

  function applyLocalization() {
    const t = ct();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setTxt('v1409Btn', t.btn);
    setTxt('v1409Title', t.title);
    setTxt('v1409BaseBadge', t.baseNote);
    setTxt('v1409OnLbl', t.on);
    setTxt('v1409PresetLbl', t.preset);
    setTxt('v1409PreDef', t.presetDefault);
    setTxt('v1409PreLonger', t.presetLonger);
    setTxt('v1409PreviewBtn', t.preview);
    setTxt('v1409CombatNote', t.combatNote);
    setTxt('v1409LoadErrText', t.errLoad);
    setTxt('v1409Retry', t.retry);
    setTxt('v1409PreviewTitle', t.previewTitle);
    setTxt('v1409Main', t.main);
    setTxt('v1409StdCapTitle', t.stdCapTitle);
    setTxt('v1409StdCapHint', t.stdCapHint);
    setTxt('v1409Second', t.second);
    setTxt('v1409More', t.more);
    setTxt('v1409ScalesSub', t.scalesGroupTitle);
    setTxt('v1409RageSum', t.rageGroupTitle);
    setTxt('v1409RageHint', t.rageDelayHint);
    setTxt('v1409AllSum', t.allValues);
    setTxt('v1409CatLbl', t.category);
    setTxt('v1409CatAll', t.catAll);
    setTxt('v1409CatDur', t.catDuration);
    setTxt('v1409CatEnd', t.catEndurance);
    setTxt('v1409CatScales', t.catScales);
    setTxt('v1409CatRage', t.catRage);
    setTxt('v1409SearchLbl', t.search);
    setTxt('v1409ChangedOnlyLbl', t.changedOnly);
    setTxt('v1409ThName', t.thName);
    setTxt('v1409ThCat', t.thCategory);
    setTxt('v1409ThVal', t.thValue);
    setTxt('v1409ThAct', t.thAction);
    setTxt('v1409PrevBtn', t.prev);
    setTxt('v1409NextBtn', t.next);

    for (const [, c] of ctrlMap.entries()) {
      if (c.kind === 'pl') {
        const lbl = t[c.lblKey];
        if (c.lblEl) c.lblEl.textContent = lbl;
        if (c.num) { c.num.setAttribute('aria-label', lbl); c.num.placeholder = t[c.phKey]; }
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
      } else {
        const lbl = t[c.i18nKey];
        if (c.lblEl) c.lblEl.textContent = lbl;
        if (c.metaEl) {
          c.metaEl.textContent = c.extraBadgeRows > 0
            ? `${c.min}–${c.max}% · ${t.scalesRowsBadge(c.extraBadgeRows)}`
            : `${c.min}–${c.max}%`;
        }
        if (c.num) { c.num.setAttribute('aria-label', lbl); c.num.placeholder = t.inheritPh; }
        if (c.rng) c.rng.setAttribute('aria-label', lbl);
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
      }
    }

    const onEl = byId('v1409On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    const reg = byId('v1409Region');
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
      emitToast(Object.values(v.errors)[0] || ct().errSave, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? ct().errConflict
          : (res?.message || ct().errSave);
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
      if (!opts.silentToast) emitToast(ct().toastSaved, 'ok');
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
      emitToast(Object.values(v.errors)[0] || ct().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true, keys);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        emitToast(res?.status === 409 ? ct().errConflict : (res?.message || ct().errSave), 'err');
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
    const preSel = byId('v1409Preset');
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
        ru: V14_CHARGES_I18N.ru.title,
        en: V14_CHARGES_I18N.en.title,
      },
      aliases: 'заряды выносливость ярость энергия charge endurance frenzy power rage спад',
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

if (typeof window !== 'undefined') window.v14Charges = v14Charges;
