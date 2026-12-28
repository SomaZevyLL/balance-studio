// Balance Studio V14-10 Flasks and tinctures (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_FLASKS_I18N = {
  ru: {
    btn: 'Флаконы и настойки',
    title: 'Флаконы и настойки',
    main: 'Расход',
    second: 'Восстановление',
    more: 'Настойки',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetReserve: 'Запас',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catCost: 'Расход',
    catRecovery: 'Восстановление',
    catTinctures: 'Настойки',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    inheritPh: '100%',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    combatNote: 'Расход округляется не ниже 1 для платных флаконов; нулевой источник не создаёт заряды, а расход не может превышать вместимость.',
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры флаконов и настоек',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров флаконов…',
    errLoad: 'Не удалось загрузить параметры флаконов и настоек.',
    errSave: 'Не удалось сохранить параметры флаконов и настоек.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    errPairOverflow: (cost, max, baseCost, baseMax) => `Расход (${cost}) превышает вместимость (${max}) для флакона ${baseCost}/${baseMax}. Уменьшите расход или увеличьте вместимость.`,
    errPairIncomplete: 'Без полного каталога флаконов нельзя повышать расход или снижать вместимость.',
    toastSaved: 'Настройки флаконов и настоек сохранены.',
    previewTitle: 'Пример расчёта до и после',
    prevPairOk: (cost, max) => `Проверка пар расход ≤ вместимость (образец 60/80): ${cost} / ${max} · допустимо`,
    prevPairBad: msg => `Ошибка проверки пар: ${msg}`,
    prevSmallLine: (costPct, oneVal, fiveVal) => `Малый расход (${costPct}%): 0 → 0 · 1 → ${oneVal} · 5 → ${fiveVal}`,
    prevEffectLine: (effPct, recPct, durPct, durSec) => `Действие: сила ${effPct}% · восстановление ${recPct}% · длительность (${durPct}%) 4 с → ${durSec} с`,
    prevTincLine: (burnPct, cdPct, cdSec, effPct, intPct, intSec) => `Настойки: сгорание ${burnPct}% · перезарядка (${cdPct}%) 6 с → ${cdSec} с · сила ${effPct}% · интервал (${intPct}%) 1 с → ${intSec} с`,
    r_maxCharges: 'Вместимость',
    r_chargesPerUse: 'Зарядов за применение',
    r_chargeGain: 'Получение зарядов',
    r_flaskEffect: 'Сила флакона',
    r_recoveryAmt: 'Объём восстановления',
    r_utilityDur: 'Длительность действия',
    r_tincBurn: 'Сгорание за секунду',
    r_tincCd: 'Перезарядка настойки',
    r_tincEffect: 'Сила настойки',
    r_tincInterval: 'Интервал истощения',
  },
  en: {
    btn: 'Flasks and tinctures',
    title: 'Flasks and tinctures',
    main: 'Cost',
    second: 'Recovery',
    more: 'Tinctures',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetReserve: 'Reserve',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catCost: 'Cost',
    catRecovery: 'Recovery',
    catTinctures: 'Tinctures',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    inheritPh: '100%',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    combatNote: 'Charge cost rounds to at least 1 for paid uses; zero sources never grant charges, and scaled cost cannot exceed scaled capacity.',
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All flask and tincture parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading flask settings…',
    errLoad: 'Could not load flask and tincture settings.',
    errSave: 'Could not save flask and tincture settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    errPairOverflow: (cost, max, baseCost, baseMax) => `Scaled cost (${cost}) exceeds scaled capacity (${max}) for flask pair ${baseCost}/${baseMax}. Lower cost or raise capacity.`,
    errPairIncomplete: 'Without full flask catalog coverage, increasing cost or lowering capacity is blocked.',
    toastSaved: 'Flask and tincture settings saved.',
    previewTitle: 'Before and after preview',
    prevPairOk: (cost, max) => `Cost <= capacity pair check (60/80 sample): ${cost} / ${max} · valid`,
    prevPairBad: msg => `Pair check failed: ${msg}`,
    prevSmallLine: (costPct, oneVal, fiveVal) => `Small charges (${costPct}%): 0 → 0 · 1 → ${oneVal} · 5 → ${fiveVal}`,
    prevEffectLine: (effPct, recPct, durPct, durSec) => `Effect: flask ${effPct}% · recovery ${recPct}% · utility duration (${durPct}%) 4 s → ${durSec} s`,
    prevTincLine: (burnPct, cdPct, cdSec, effPct, intPct, intSec) => `Tinctures: burn ${burnPct}% · cooldown (${cdPct}%) 6 s → ${cdSec} s · effect ${effPct}% · interval (${intPct}%) 1 s → ${intSec} s`,
    r_maxCharges: 'Capacity',
    r_chargesPerUse: 'Charges per use',
    r_chargeGain: 'Charge gain',
    r_flaskEffect: 'Flask effect',
    r_recoveryAmt: 'Recovery amount',
    r_utilityDur: 'Utility duration',
    r_tincBurn: 'Burn per second',
    r_tincCd: 'Tincture cooldown',
    r_tincEffect: 'Tincture effect',
    r_tincInterval: 'Debuff interval',
  }
};

const v14Flasks = (() => {
  const VIEW_KEY = 'v1410';
  const SLUG = 'flasks';
  const PAGE_SIZE = 12;

  const ROWS = [
    { id: 'flask_max_charges', i18n: 'r_maxCharges', group: 'cost', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'flask_charges_per_use', i18n: 'r_chargesPerUse', group: 'cost', mode: 'Cost', min: 10, max: 200, base: 100 },
    { id: 'flask_charge_gain_multiplier', i18n: 'r_chargeGain', group: 'cost', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'flask_effect_multiplier', i18n: 'r_flaskEffect', group: 'recovery', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'flask_recovery_amount', i18n: 'r_recoveryAmt', group: 'recovery', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'utility_flask_duration_seconds', i18n: 'r_utilityDur', group: 'recovery', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'tincture_burn_per_second', i18n: 'r_tincBurn', group: 'tinctures', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'tincture_cooldown_seconds', i18n: 'r_tincCd', group: 'tinctures', mode: 'Delay', min: 10, max: 300, base: 100 },
    { id: 'tincture_effect_multiplier', i18n: 'r_tincEffect', group: 'tinctures', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'tincture_debuff_interval', i18n: 'r_tincInterval', group: 'tinctures', mode: 'Delay', min: 10, max: 300, base: 100 },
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
    return f;
  }

  let savedFlat = makeDefaultFlat();
  let draftFlat = makeDefaultFlat();
  let fieldErrors = {};
  let pairErrorMsg = '';
  const ctrlMap = new Map();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function ft() {
    return V14_FLASKS_I18N[curLang()] || V14_FLASKS_I18N.ru;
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

  function roundAway(x) {
    return x < 0 ? -Math.floor(-x + 0.5) : Math.floor(x + 0.5);
  }

  function scaleIntMin1(base, pct) {
    if (base <= 0) return 0;
    if (pct === 100) return base;
    return Math.max(1, roundAway(base * pct / 100));
  }

  function checkChargePairs(costPct, maxPct) {
    const t = ft();
    if (costPct === 100 && maxPct === 100) return { ok: true, error: '' };
    const pairs = Array.isArray(lastMeta?.supportedPairs) ? lastMeta.supportedPairs : [];
    const complete = lastMeta?.coverageComplete === true && pairs.length > 0;
    if (!complete) {
      if (costPct > 100 || maxPct < 100) {
        return { ok: false, error: t.errPairIncomplete };
      }
      return { ok: true, error: '' };
    }
    for (const pair of pairs) {
      const bc = Number(pair.cost);
      const bm = Number(pair.max);
      if (!(bc > 0 && bm > 0)) continue;
      const ec = scaleIntMin1(bc, costPct);
      const em = scaleIntMin1(bm, maxPct);
      if (ec > em) {
        return { ok: false, error: t.errPairOverflow(ec, em, bc, bm) };
      }
    }
    return { ok: true, error: '' };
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
      if (Number.isInteger(n) && n !== 100) out['v:' + r.id] = String(n);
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
    const t = ft();
    const errs = {};
    const values = {};

    for (const r of ROWS) {
      const k = 'v:' + r.id;
      const parsed = parseOptionalInt(flat[k], r.min, r.max);
      if (!parsed.ok) {
        errs[k] = t.errInt(r.min, r.max);
      } else if (parsed.value !== null && parsed.value !== 100) {
        values[r.id] = parsed.value;
      }
    }

    let pairErr = '';
    if (!errs['v:flask_charges_per_use'] && !errs['v:flask_max_charges']) {
      const pairRes = checkChargePairs(values.flask_charges_per_use ?? 100, values.flask_max_charges ?? 100);
      if (!pairRes.ok) {
        pairErr = pairRes.error;
        errs['v:flask_charges_per_use'] = pairErr;
      }
    }

    if (commitErrors) {
      fieldErrors = errs;
      pairErrorMsg = pairErr;
    }
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      pairError: pairErr,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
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
    const onEl = byId('v1410On');
    const preEl = byId('v1410Preset');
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
    const onEl = byId('v1410On');
    if (onEl) onEl.checked = Boolean(draftFlat.enabled);

    for (const [k, c] of ctrlMap.entries()) {
      const valStr = draftFlat[k] ?? '';
      if (c.num && c.num.value !== valStr) c.num.value = valStr;
      if (c.rng) {
        const trimmed = valStr.trim();
        if (trimmed === '') {
          c.rng.value = '100';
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
    const t = ft();
    const res = validateFlat(draftFlat, false);
    pairErrorMsg = res.pairError;
    const hasEdits = Object.keys(res.payload.values).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    const statusBadge = byId('v1410Status');
    if (statusBadge) {
      statusBadge.textContent = !draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isAct ? ' ok' : '');
    }

    const pairWarn = byId('v1410PairWarn');
    if (pairWarn) {
      pairWarn.textContent = pairErrorMsg;
      pairWarn.hidden = !pairErrorMsg;
    }

    const errBox = byId('v1410LoadErr');
    if (errBox) errBox.hidden = !loadFailed;
  }

  function updatePreview() {
    const box = byId('v1410PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = ft();
    const res = validateFlat(draftFlat, false);
    const v = res.payload.values;
    const r2 = x => Math.round(x * 100) / 100;

    const maxPct = v.flask_max_charges ?? 100;
    const costPct = v.flask_charges_per_use ?? 100;
    const effPct = v.flask_effect_multiplier ?? 100;
    const recPct = v.flask_recovery_amount ?? 100;
    const durPct = v.utility_flask_duration_seconds ?? 100;
    const burnPct = v.tincture_burn_per_second ?? 100;
    const cdPct = v.tincture_cooldown_seconds ?? 100;
    const tEffPct = v.tincture_effect_multiplier ?? 100;
    const intPct = v.tincture_debuff_interval ?? 100;

    const pairLine = res.pairError
      ? t.prevPairBad(res.pairError)
      : t.prevPairOk(scaleIntMin1(60, costPct), scaleIntMin1(80, maxPct));

    const setLine = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setLine('v1410PrevPair', pairLine);
    setLine('v1410PrevSmall', t.prevSmallLine(costPct, scaleIntMin1(1, costPct), scaleIntMin1(5, costPct)));
    setLine('v1410PrevEff', t.prevEffectLine(effPct, recPct, durPct, r2(4 * durPct / 100)));
    setLine('v1410PrevTinc', t.prevTincLine(burnPct, cdPct, r2(6 * cdPct / 100), tEffPct, intPct, r2(1 * intPct / 100)));
  }

  function categoryLabel(group) {
    const t = ft();
    if (group === 'cost') return t.catCost;
    if (group === 'recovery') return t.catRecovery;
    if (group === 'tinctures') return t.catTinctures;
    return t.catAll;
  }

  function renderAllTable() {
    const tbody = byId('v1410Rows');
    const pagerOut = byId('v1410PageOut');
    const prevBtn = byId('v1410PrevBtn');
    const nextBtn = byId('v1410NextBtn');
    if (!tbody) return;

    const t = ft();
    const q = searchQuery.trim().toLowerCase();
    const filtered = ROWS.filter(r => {
      if (categoryFilter !== 'all' && r.group !== categoryFilter) return false;
      const raw = draftFlat['v:' + r.id]?.trim() || '';
      if (changedOnly && !raw) return false;
      if (!q) return true;
      const catText = `${V14_FLASKS_I18N.ru.catTinctures} ${V14_FLASKS_I18N.en.catTinctures}`;
      const extra = r.group === 'tinctures' ? ' ' + catText : '';
      return `${V14_FLASKS_I18N.ru[r.i18n]} ${V14_FLASKS_I18N.en[r.i18n]}${extra}`.toLowerCase().includes(q);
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
        const key = 'v:' + r.id;
        const raw = draftFlat[key]?.trim() || '';
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = t[r.i18n];
        const tdCat = document.createElement('td');
        tdCat.textContent = categoryLabel(r.group);
        const tdVal = document.createElement('td');
        tdVal.textContent = raw === '' ? '100%' : raw + '%';
        const tdAct = document.createElement('td');
        const span = document.createElement('span');
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'btn-sm';
        rst.textContent = '↺';
        rst.hidden = raw === '';
        rst.disabled = saving;
        rst.setAttribute('aria-label', t.resetFieldAria(t[r.i18n]));
        rst.onclick = () => {
          draftFlat[key] = '';
          delete fieldErrors[key];
          validateFlat(draftFlat, true);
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
    const inputId = 'v1410_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.id = inputId + '_lbl';
    const rangeMeta = document.createElement('small');
    rangeMeta.className = 'muted';
    rangeMeta.textContent = `${spec.min}–${spec.max}%`;
    head.append(nameEl, rangeMeta);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const rng = document.createElement('input');
    rng.id = rangeId;
    rng.type = 'range';
    rng.min = String(spec.min);
    rng.max = String(spec.max);
    rng.step = '1';
    rng.value = '100';

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = String(spec.min);
    num.max = String(spec.max);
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
      const v = validateFlat(draftFlat, true);
      for (const [k, c] of ctrlMap.entries()) {
        const msg = v.errors[k] || '';
        if (c.errEl) { c.errEl.textContent = msg; c.errEl.hidden = !msg; }
        if (c.num) {
          if (msg) {
            c.num.setAttribute('aria-invalid', 'true');
            c.num.setAttribute('aria-describedby', c.errId);
          } else {
            c.num.removeAttribute('aria-invalid');
            c.num.removeAttribute('aria-describedby');
          }
        }
      }
      resetBtn.hidden = draftFlat[flatKey].trim() === '';
      const n = Number(trimmed);
      if (trimmed === '') rng.value = '100';
      else if (Number.isInteger(n) && n >= spec.min && n <= spec.max) rng.value = String(n);
      updateStatus();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    rng.oninput = () => { num.value = rng.value === '100' ? '' : rng.value; onEdit(num.value); };
    num.oninput = () => onEdit(num.value);
    resetBtn.onclick = () => { num.value = ''; rng.value = '100'; onEdit(''); };

    ctrlMap.set(flatKey, { num, rng, resetBtn, errEl, errId, lblEl: nameEl, spec });
    controls.append(rng, num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();

    let titleEl = byId('v1410Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1410Title';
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
    baseBadge.id = 'v1410BaseBadge';
    baseBadge.className = 'badge';
    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1410Status';
    statusBadge.className = 'badge';
    titleGroup.append(titleEl, baseBadge, statusBadge);
    hdrBar.append(titleGroup);

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    topTools.style.marginBottom = '10px';

    const onLbl = document.createElement('label');
    onLbl.className = 'v14-tools';
    const onInput = document.createElement('input');
    onInput.id = 'v1410On';
    onInput.type = 'checkbox';
    onInput.className = 'bs-toggle';
    const onSpan = document.createElement('span');
    onSpan.id = 'v1410OnLbl';
    onLbl.append(onInput, onSpan);

    const presetWrap = document.createElement('label');
    presetWrap.className = 'v14-tools';
    const presetLbl = document.createElement('span');
    presetLbl.id = 'v1410PresetLbl';
    const presetSel = document.createElement('select');
    presetSel.id = 'v1410Preset';
    for (const [val, oid] of [['default', 'v1410PreDef'], ['reserve', 'v1410PreReserve']]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      presetSel.append(opt);
    }
    presetWrap.append(presetLbl, presetSel);

    const previewBtn = document.createElement('button');
    previewBtn.id = 'v1410PreviewBtn';
    previewBtn.type = 'button';
    previewBtn.className = 'btn-sm';
    topTools.append(onLbl, presetWrap, previewBtn);

    const combatNote = document.createElement('p');
    combatNote.id = 'v1410CombatNote';
    combatNote.className = 'muted';
    combatNote.style.margin = '0 0 10px';

    const pairWarn = document.createElement('div');
    pairWarn.id = 'v1410PairWarn';
    pairWarn.className = 'warn-banner';
    pairWarn.setAttribute('role', 'alert');
    pairWarn.hidden = true;
    pairWarn.style.marginBottom = '10px';

    const errBox = document.createElement('div');
    errBox.id = 'v1410LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;
    errBox.style.marginBottom = '10px';
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    errRow.style.justifyContent = 'space-between';
    const errTxt = document.createElement('span');
    errTxt.id = 'v1410LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1410Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errTxt, retryBtn);
    errBox.append(errRow);

    const previewBox = document.createElement('div');
    previewBox.id = 'v1410PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = true;
    previewBox.style.marginBottom = '10px';
    const prevTitle = document.createElement('strong');
    prevTitle.id = 'v1410PreviewTitle';
    previewBox.append(prevTitle);
    for (const pid of ['v1410PrevPair', 'v1410PrevSmall', 'v1410PrevEff', 'v1410PrevTinc']) {
      const line = document.createElement('div');
      line.id = pid;
      previewBox.append(line);
    }

    // Cost (#v1410Main)
    const mainHead = document.createElement('h3');
    mainHead.id = 'v1410Main';
    const costGrid = document.createElement('div');
    costGrid.className = 'v14-row';
    costGrid.style.marginBottom = '12px';
    costGrid.append(makeFieldControl(ROWS[0]), makeFieldControl(ROWS[1]), makeFieldControl(ROWS[2]));

    // Recovery (#v1410Second)
    const secondHead = document.createElement('h3');
    secondHead.id = 'v1410Second';
    const recGrid = document.createElement('div');
    recGrid.className = 'v14-row';
    recGrid.style.marginBottom = '12px';
    recGrid.append(makeFieldControl(ROWS[3]), makeFieldControl(ROWS[4]), makeFieldControl(ROWS[5]));

    // Details 1: Tinctures (#v1410More)
    const tincDet = document.createElement('details');
    tincDet.id = 'v1410TincturesDet';
    tincDet.style.marginBottom = '8px';
    const tincSum = document.createElement('summary');
    tincSum.id = 'v1410More';
    tincSum.style.cursor = 'pointer';
    const tincGrid = document.createElement('div');
    tincGrid.className = 'v14-row';
    tincGrid.style.marginTop = '8px';
    tincGrid.append(makeFieldControl(ROWS[6]), makeFieldControl(ROWS[7]), makeFieldControl(ROWS[8]), makeFieldControl(ROWS[9]));
    tincDet.append(tincSum, tincGrid);

    // Details 2: All values table
    const allDet = document.createElement('details');
    allDet.id = 'v1410AllDet';
    const allSum = document.createElement('summary');
    allSum.id = 'v1410AllSum';
    allSum.style.cursor = 'pointer';

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';
    tblTools.style.margin = '8px 0';

    const catWrap = document.createElement('label');
    catWrap.className = 'v14-tools';
    const catLbl = document.createElement('span');
    catLbl.id = 'v1410CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1410CatSel';
    for (const [val, oid] of [['all', 'v1410CatAll'], ['cost', 'v1410CatCost'], ['recovery', 'v1410CatRec'], ['tinctures', 'v1410CatTinc']]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      catSel.append(opt);
    }
    catWrap.append(catLbl, catSel);

    const searchWrap = document.createElement('label');
    searchWrap.className = 'v14-tools';
    const searchLbl = document.createElement('span');
    searchLbl.id = 'v1410SearchLbl';
    const searchInput = document.createElement('input');
    searchInput.id = 'v1410Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;
    searchWrap.append(searchLbl, searchInput);

    const chgWrap = document.createElement('label');
    chgWrap.className = 'v14-tools';
    const chgChk = document.createElement('input');
    chgChk.id = 'v1410ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = document.createElement('span');
    chgLbl.id = 'v1410ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    tblTools.append(catWrap, searchWrap, chgWrap);

    const region = document.createElement('div');
    region.id = 'v1410Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1410ThName', 'v1410ThCat', 'v1410ThVal', 'v1410ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1410Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    pager.style.marginTop = '8px';
    const prevBtn = document.createElement('button');
    prevBtn.id = 'v1410PrevBtn';
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.disabled = true;
    const pageOut = document.createElement('output');
    pageOut.id = 'v1410PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    pageOut.textContent = '1 / 1';
    const nextBtn = document.createElement('button');
    nextBtn.id = 'v1410NextBtn';
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.disabled = true;
    pager.append(prevBtn, pageOut, nextBtn);

    allDet.append(allSum, tblTools, region, pager);

    root.replaceChildren(
      hdrBar, topTools, combatNote, pairWarn, errBox, previewBox,
      mainHead, costGrid,
      secondHead, recGrid,
      tincDet, allDet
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
    searchInput.oninput = () => {
      searchQuery = searchInput.value || '';
      tablePage = 1;
      const qLow = searchQuery.trim().toLowerCase();
      if (qLow && (qLow.includes('настой') || qLow.includes('тинктур') || qLow.includes('tinctur') || qLow.includes('сгоран') || qLow.includes('истощен') || qLow.includes('burn'))) {
        tincDet.open = true;
      }
      renderAllTable();
    };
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
    if (presetId === 'reserve') {
      draftFlat['v:flask_max_charges'] = '110';
    } else if (presetId !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === presetId);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values });
      }
    }
    fieldErrors = {};
    pairErrorMsg = '';
    syncInputsFromDraft();
    syncNav();
  }

  function applyLocalization() {
    const t = ft();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setTxt('v1410Btn', t.btn);
    setTxt('v1410Title', t.title);
    setTxt('v1410BaseBadge', t.baseNote);
    setTxt('v1410OnLbl', t.on);
    setTxt('v1410PresetLbl', t.preset);
    setTxt('v1410PreDef', t.presetDefault);
    setTxt('v1410PreReserve', t.presetReserve);
    setTxt('v1410PreviewBtn', t.preview);
    setTxt('v1410CombatNote', t.combatNote);
    setTxt('v1410LoadErrText', t.errLoad);
    setTxt('v1410Retry', t.retry);
    setTxt('v1410PreviewTitle', t.previewTitle);
    setTxt('v1410Main', t.main);
    setTxt('v1410Second', t.second);
    setTxt('v1410More', t.more);
    setTxt('v1410AllSum', t.allValues);
    setTxt('v1410CatLbl', t.category);
    setTxt('v1410CatAll', t.catAll);
    setTxt('v1410CatCost', t.catCost);
    setTxt('v1410CatRec', t.catRecovery);
    setTxt('v1410CatTinc', t.catTinctures);
    setTxt('v1410SearchLbl', t.search);
    setTxt('v1410ChangedOnlyLbl', t.changedOnly);
    setTxt('v1410ThName', t.thName);
    setTxt('v1410ThCat', t.thCategory);
    setTxt('v1410ThVal', t.thValue);
    setTxt('v1410ThAct', t.thAction);
    setTxt('v1410PrevBtn', t.prev);
    setTxt('v1410NextBtn', t.next);

    for (const [, c] of ctrlMap.entries()) {
      const lbl = t[c.spec.i18n];
      if (c.lblEl) c.lblEl.textContent = lbl;
      if (c.num) { c.num.setAttribute('aria-label', lbl); c.num.placeholder = t.inheritPh; }
      if (c.rng) c.rng.setAttribute('aria-label', lbl);
      if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
    }

    const onEl = byId('v1410On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    const reg = byId('v1410Region');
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
      pairErrorMsg = '';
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
      emitToast(Object.values(v.errors)[0] || ft().errSave, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? ft().errConflict
          : (res?.message || ft().errSave);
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
      pairErrorMsg = '';
      syncInputsFromDraft();

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(ft().toastSaved, 'ok');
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
      emitToast(Object.values(v.errors)[0] || ft().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true, keys);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        emitToast(res?.status === 409 ? ft().errConflict : (res?.message || ft().errSave), 'err');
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
    pairErrorMsg = '';
    selectedPreset = 'default';
    const preSel = byId('v1410Preset');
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
        ru: V14_FLASKS_I18N.ru.title,
        en: V14_FLASKS_I18N.en.title,
      },
      aliases: 'фласки тинктуры flask tincture burn',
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
      loaded, loading, loadFailed, active, selectedPreset, pairError: pairErrorMsg,
      saved: { ...savedFlat },
      draft: { ...draftFlat },
    }),
    root: () => rootEl,
  };
})();

if (typeof window !== 'undefined') window.v14Flasks = v14Flasks;
