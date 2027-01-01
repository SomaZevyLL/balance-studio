// Balance Studio V14-10 Flasks and tinctures (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_FLASKS_I18N = {
  ru: {
    btn: 'Флаконы и настойки',
    title: 'Флаконы и настойки',
    main: 'Расход и заряды',
    second: 'Восстановление и длительность',
    more: 'Настойки',
    on: 'Включить',
    preset: 'Пресеты раздела',
    presetDefault: 'Исходный (база 100%)',
    presetReserve: 'Запас (вместимость 110%)',
    allValues: 'Сводная таблица всех параметров',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catCost: 'Расход и заряды',
    catRecovery: 'Восстановление и длительность',
    catTinctures: 'Настойки',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: 'База: стандартная игра (100%)',
    leagueScope: 'Слой лиги',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    combatNote: 'Расход округляется не ниже 1 для платных флаконов; нулевой источник не создаёт заряды, а расход не может превышать вместимость.',
    costDesc: 'Вместимость, стоимость применения и скорость получения зарядов флаконов.',
    recoveryDesc: 'Сила эффектов, объём восстановления и длительность вспомогательных флаконов.',
    tincturesDesc: 'Сгорание маны, перезарядка, сила и интервал истощения для настоек.',
    liveColUses: 'Типовые флаконы (применения и остаток)',
    liveColSmall: 'Малый расход и набор',
    liveColEffect: 'Сила и длительность',
    liveColTinc: 'Настойки',
    liveUsesVal: (u1, rem1, c1, m1, u2, rem2, c2, m2) => `60/80 → ${c1}/${m1} (${u1} прим., ост. ${rem1}) · 15/45 → ${c2}/${m2} (${u2} прим., ост. ${rem2})`,
    liveUsesBad: msg => `Ошибка пары: ${msg}`,
    liveSmallVal: (costPct, oneVal, fiveVal, gainPct) => `Расход ${costPct}%: 0 → 0, 1 → ${oneVal}, 5 → ${fiveVal} · набор ${gainPct}%`,
    liveEffVal: (effPct, recPct, durPct, durSec) => `Сила ${effPct}% · восст. ${recPct}% · 4 с → ${durSec} с (${durPct}%)`,
    liveTincVal: (burnPct, cdSec, effPct, intSec) => `Сгорание ${burnPct}% · перезарядка ${cdSec} с · сила ${effPct}% · интервал ${intSec} с`,
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры флаконов и настоек',
    resetFieldAria: lbl => `Вернуть базовое значение: ${lbl}`,
    errLoad: 'Не удалось загрузить параметры флаконов и настоек.',
    errSave: 'Не удалось сохранить параметры флаконов и настоек.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max}.`,
    errPairOverflow: (cost, max, baseCost, baseMax) => `Расход (${cost}) превышает вместимость (${max}) для флакона ${baseCost}/${baseMax}. Уменьшите расход или увеличьте вместимость.`,
    errPairIncomplete: 'Без полного каталога флаконов нельзя повышать расход или снижать вместимость.',
    toastSaved: 'Настройки флаконов и настоек сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
    r_maxCharges: 'Вместимость',
    r_chargesPerUse: 'Зарядов за применение',
    r_chargeGain: 'Получение зарядов',
    r_killCharges: 'Заряды за убийство',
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
    main: 'Cost and charges',
    second: 'Recovery and duration',
    more: 'Tinctures',
    on: 'Enable',
    preset: 'Section presets',
    presetDefault: 'Default (base 100%)',
    presetReserve: 'Reserve (capacity 110%)',
    allValues: 'All parameters summary table',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catCost: 'Cost and charges',
    catRecovery: 'Recovery and duration',
    catTinctures: 'Tinctures',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: 'Base: standard game (100%)',
    leagueScope: 'League layer',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    combatNote: 'Charge cost rounds to at least 1 for paid uses; zero sources never grant charges, and scaled cost cannot exceed scaled capacity.',
    costDesc: 'Maximum charges, per-use charge cost, and charge gain scaling for flasks.',
    recoveryDesc: 'Flask effect power, life/mana recovery amount, and utility flask duration.',
    tincturesDesc: 'Mana burn rate, cooldown, effect scaling, and debuff interval for tinctures.',
    liveColUses: 'Typical flasks (uses & remainder)',
    liveColSmall: 'Small cost & gain',
    liveColEffect: 'Effect & duration',
    liveColTinc: 'Tinctures',
    liveUsesVal: (u1, rem1, c1, m1, u2, rem2, c2, m2) => `60/80 → ${c1}/${m1} (${u1} use, rem ${rem1}) · 15/45 → ${c2}/${m2} (${u2} uses, rem ${rem2})`,
    liveUsesBad: msg => `Pair check failed: ${msg}`,
    liveSmallVal: (costPct, oneVal, fiveVal, gainPct) => `Cost ${costPct}%: 0 → 0, 1 → ${oneVal}, 5 → ${fiveVal} · gain ${gainPct}%`,
    liveEffVal: (effPct, recPct, durPct, durSec) => `Effect ${effPct}% · recovery ${recPct}% · 4 s → ${durSec} s (${durPct}%)`,
    liveTincVal: (burnPct, cdSec, effPct, intSec) => `Burn ${burnPct}% · cooldown ${cdSec} s · effect ${effPct}% · interval ${intSec} s`,
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All flask and tincture parameters',
    resetFieldAria: lbl => `Reset to base value: ${lbl}`,
    errLoad: 'Could not load flask and tincture settings.',
    errSave: 'Could not save flask and tincture settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}.`,
    errPairOverflow: (cost, max, baseCost, baseMax) => `Scaled cost (${cost}) exceeds scaled capacity (${max}) for flask pair ${baseCost}/${baseMax}. Lower cost or raise capacity.`,
    errPairIncomplete: 'Without full flask catalog coverage, increasing cost or lowering capacity is blocked.',
    toastSaved: 'Flask and tincture settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
    r_maxCharges: 'Capacity',
    r_chargesPerUse: 'Charges per use',
    r_chargeGain: 'Charge gain',
    r_killCharges: 'Charges on kill',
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
    { id: 'flask_kill_charges', i18n: 'r_killCharges', group: 'cost', mode: 'P', min: 50, max: 150, base: 100 },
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
  let searchQuery = '';
  let categoryFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

  let hdr = null;
  let liveSummary = null;
  let pairWarn = null;
  let loadErrNotice = null;
  let pagerUi = null;
  let allSumUi = null;
  const groupCards = new Map();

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
    studioNav.register(VIEW_KEY, {
      save, discard,
      snapshots: () => bsAdmin.formulaSnapshots(VIEW_KEY, ROWS, ft(), savedFlat, draftFlat)
    });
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
      if (hdr) hdr.setLocked(locked);
      for (const c of ctrlMap.values()) {
        c.ui.sync(draftFlat[c.flatKey] ?? '', fieldErrors[c.flatKey] || '', locked);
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

  function updateGroupCounters() {
    const counts = { cost: 0, recovery: 0, tinctures: 0 };
    for (const r of ROWS) {
      if ((draftFlat['v:' + r.id] || '').trim() !== '') counts[r.group]++;
    }
    for (const [g, card] of groupCards.entries()) {
      card.setEditCount(counts[g] || 0);
    }
  }

  function syncInputsFromDraft() {
    if (hdr?.onInput) hdr.onInput.checked = Boolean(draftFlat.enabled);
    for (const [k, c] of ctrlMap.entries()) {
      c.ui.sync(draftFlat[k] ?? '', fieldErrors[k] || '', saving);
    }
    updateStatus();
    updatePreview();
    renderAllTable();
    updateGroupCounters();
    updateHeaderDirty();
  }

  function updateStatus() {
    const t = ft();
    const res = validateFlat(draftFlat, false);
    pairErrorMsg = res.pairError;
    const hasEdits = Object.keys(res.payload.values).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    if (hdr) {
      hdr.setStatus(!draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle), isAct ? 'ok' : '');
    }
    if (pairWarn) pairWarn.set(pairErrorMsg, Boolean(pairErrorMsg), 'danger');
    if (loadErrNotice) loadErrNotice.set(t.errLoad, loadFailed, 'danger');
  }

  function updatePreview() {
    if (!liveSummary) return;
    const t = ft();
    const res = validateFlat(draftFlat, false);
    const v = res.payload.values;
    const r2 = x => Math.round(x * 100) / 100;

    const maxPct = v.flask_max_charges ?? 100;
    const costPct = v.flask_charges_per_use ?? 100;
    const gainPct = v.flask_charge_gain_multiplier ?? 100;
    const killPct = v.flask_kill_charges ?? 100;
    const effPct = v.flask_effect_multiplier ?? 100;
    const recPct = v.flask_recovery_amount ?? 100;
    const durPct = v.utility_flask_duration_seconds ?? 100;
    const burnPct = v.tincture_burn_per_second ?? 100;
    const cdPct = v.tincture_cooldown_seconds ?? 100;
    const tEffPct = v.tincture_effect_multiplier ?? 100;
    const intPct = v.tincture_debuff_interval ?? 100;

    const c1 = scaleIntMin1(60, costPct);
    const m1 = scaleIntMin1(80, maxPct);
    const u1 = c1 > 0 ? Math.floor(m1 / c1) : 0;
    const rem1 = c1 > 0 ? m1 - u1 * c1 : m1;

    const c2 = scaleIntMin1(15, costPct);
    const m2 = scaleIntMin1(45, maxPct);
    const u2 = c2 > 0 ? Math.floor(m2 / c2) : 0;
    const rem2 = c2 > 0 ? m2 - u2 * c2 : m2;

    if (res.pairError) {
      liveSummary.setMetric('uses', t.liveUsesBad(res.pairError), { tone: 'danger' });
    } else {
      liveSummary.setMetric('uses', t.liveUsesVal(u1, rem1, c1, m1, u2, rem2, c2, m2), {
        tone: (costPct !== 100 || maxPct !== 100) ? 'accent' : '',
      });
    }

    liveSummary.setMetric(
      'small',
      t.liveSmallVal(costPct, scaleIntMin1(1, costPct), scaleIntMin1(5, costPct), gainPct) + " · " + t.r_killCharges + " " + killPct + "%",
      { tone: (costPct !== 100 || gainPct !== 100 || killPct !== 100) ? 'accent' : '' }
    );
    liveSummary.setMetric(
      'eff',
      t.liveEffVal(effPct, recPct, durPct, r2(4 * durPct / 100)),
      { tone: (effPct !== 100 || recPct !== 100 || durPct !== 100) ? 'accent' : '' }
    );
    liveSummary.setMetric(
      'tinc',
      t.liveTincVal(burnPct, r2(6 * cdPct / 100), tEffPct, r2(1 * intPct / 100)),
      { tone: (burnPct !== 100 || cdPct !== 100 || tEffPct !== 100 || intPct !== 100) ? 'accent' : '' }
    );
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
    if (!tbody) return;

    const t = ft();
    const q = searchQuery.trim().toLowerCase();
    const filtered = ROWS.filter(r => {
      if (categoryFilter !== 'all' && r.group !== categoryFilter) return false;
      const raw = draftFlat['v:' + r.id]?.trim() || '';
      if (changedOnly && !raw) return false;
      if (!q) return true;
      const extra = r.group === 'tinctures' ? ` ${V14_FLASKS_I18N.ru.catTinctures} ${V14_FLASKS_I18N.en.catTinctures}` : '';
      return `${V14_FLASKS_I18N.ru[r.i18n]} ${V14_FLASKS_I18N.en[r.i18n]}${extra}`.toLowerCase().includes(q);
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    const editedTotal = ROWS.filter(r => Boolean(draftFlat['v:' + r.id]?.trim())).length;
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
        const key = 'v:' + r.id;
        const raw = draftFlat[key]?.trim() || '';
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = t[r.i18n];
        const tdCat = document.createElement('td');
        tdCat.textContent = categoryLabel(r.group);
        const tdVal = document.createElement('td');
        tdVal.className = raw !== '' ? 'mono' : 'muted';
        tdVal.textContent = raw === '' ? '100%' : raw + '%';
        const tdAct = document.createElement('td');
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'bsu-reset-btn' + (raw !== '' ? ' is-active' : '');
        rst.textContent = '↺';
        rst.disabled = saving || raw === '';
        rst.setAttribute('aria-label', t.resetFieldAria(t[r.i18n]));
        rst.onclick = () => {
          draftFlat[key] = '';
          delete fieldErrors[key];
          validateFlat(draftFlat, true);
          syncInputsFromDraft();
          syncNav();
        };
        tdAct.append(rst);
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    if (pagerUi) pagerUi.update(tablePage, totalPages, loading);
  }

  function makeFieldControl(spec) {
    const flatKey = 'v:' + spec.id;
    const inputId = 'v1410_f_' + spec.i18n;
    const ui = BSUI.createParamRow({
      formulaId: spec.id,
      fieldKey: flatKey,
      inputId,
      rangeId: inputId + '_rng',
      labelId: inputId + '_lbl',
      errId: inputId + '_err',
      min: spec.min,
      max: spec.max,
      step: 1,
      baseValue: 100,
      defaultSlider: 100,
      unit: '%',
      rangeText: `${spec.min}–${spec.max}%`,
      onChange: raw => {
        draftFlat[flatKey] = String(raw ?? '');
        validateFlat(draftFlat, true);
        syncInputsFromDraft();
        syncNav();
      },
    });
    ctrlMap.set(flatKey, { ui, spec, flatKey });
    return ui.el;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();
    groupCards.clear();
    root.classList.add('bsu-sheet');

    hdr = BSUI.createEditorHeader({
      prefix: 'v1410',
      titleId: 'v1410Title',
      statusId: 'v1410Status',
      descId: 'v1410CombatNote',
      onId: 'v1410On',
      onLabelId: 'v1410OnLbl',
      presetId: 'v1410Preset',
      presetLabelId: 'v1410PresetLbl',
      presetBtnId: 'v1410PresetBtn',
      presetApplyId: 'v1410PresetApply',
      badges: [{ id: 'v1410ScopeBadge', className: 'bsu-scope-badge' }],
      presets: [
        { value: 'default', optId: 'v1410PreDef' },
        { value: 'reserve', optId: 'v1410PreReserve' },
      ],
      onToggle: checked => {
        draftFlat.enabled = checked;
        updateStatus();
        updatePreview();
        syncNav();
      },
      onApplyPreset: val => applyPreset(val, true),
      onSave: () => save(),
      onDiscard: () => discard(),
    });

    pairWarn = BSUI.createNotice({ id: 'v1410PairWarn', role: 'alert', tone: 'danger', hidden: true });
    loadErrNotice = BSUI.createNotice({
      id: 'v1410LoadErr',
      textId: 'v1410LoadErrText',
      retryId: 'v1410Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => load({ keepDraft: isDirty() }),
    });

    liveSummary = BSUI.createLiveSummary({
      id: 'v1410PreviewBox',
      titleId: 'v1410PreviewTitle',
      baseId: 'v1410BaseBadge',
      cols: 4,
      items: [
        { key: 'uses', valueId: 'v1410PrevPair' },
        { key: 'small', valueId: 'v1410PrevSmall' },
        { key: 'eff', valueId: 'v1410PrevEff' },
        { key: 'tinc', valueId: 'v1410PrevTinc' },
      ],
    });

    const grid = BSUI.createGroupGrid('bsu-masonry');
    const colLeft = BSUI.createCardColumn();
    const colRight = BSUI.createCardColumn();

    const costCard = BSUI.createGroupCard({ id: 'v1410CardCost', titleId: 'v1410Main' });
    for (const r of ROWS.filter(x => x.group === 'cost')) costCard.body.append(makeFieldControl(r));
    groupCards.set('cost', costCard);

    const recCard = BSUI.createGroupCard({ id: 'v1410CardRec', titleId: 'v1410Second' });
    for (const r of ROWS.filter(x => x.group === 'recovery')) recCard.body.append(makeFieldControl(r));
    groupCards.set('recovery', recCard);

    const tincCard = BSUI.createGroupCard({
      id: 'v1410CardTinc',
      titleId: 'v1410More',
      fullWidth: true,
      bodyClass: 'bsu-inner-grid-2',
    });
    for (const r of ROWS.filter(x => x.group === 'tinctures')) tincCard.body.append(makeFieldControl(r));
    groupCards.set('tinctures', tincCard);

    colLeft.append(costCard.el);
    colRight.append(recCard.el);
    grid.append(colLeft, colRight, tincCard.el);

    // Collapsible All Values table
    const tableCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = document.createElement('details');
    allDet.id = 'v1410AllDet';
    allDet.className = 'bsu-table-details';
    allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1410AllSum',
      titleId: 'v1410AllSumTitle',
      countId: 'v1410AllCount',
    });
    const allSum = allSumUi.sumEl;

    const tblTools = BSUI.el('div', 'bsu-filter-bar');

    const catWrap = BSUI.el('label', 'v14-tools');
    const catLbl = BSUI.el('span');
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

    const searchInput = document.createElement('input');
    searchInput.id = 'v1410Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;

    const chgWrap = BSUI.el('label', 'v14-tools');
    const chgChk = document.createElement('input');
    chgChk.id = 'v1410ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = BSUI.el('span');
    chgLbl.id = 'v1410ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    tblTools.append(catWrap, searchInput, chgWrap);

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1410Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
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

    pagerUi = BSUI.createPager({
      id: 'v1410Pager',
      prevId: 'v1410PrevBtn',
      infoId: 'v1410PageOut',
      nextId: 'v1410NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTable(); } },
      onNext: () => { tablePage++; renderAllTable(); },
    });

    allDet.append(allSum, tblTools, region, pagerUi.el);
    tableCard.append(allDet);

    root.replaceChildren(hdr.el, pairWarn.el, loadErrNotice.el, liveSummary.el, grid, tableCard);

    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    searchInput.oninput = () => { searchQuery = searchInput.value || ''; tablePage = 1; renderAllTable(); };
    chgChk.onchange = () => { changedOnly = Boolean(chgChk.checked); tablePage = 1; renderAllTable(); };

    applyLocalization();
    syncInputsFromDraft();
  }

  function applyPreset(presetId, notifyUser = false) {
    selectedPreset = presetId || 'default';
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (selectedPreset === 'reserve') {
      draftFlat['v:flask_max_charges'] = '110';
    } else if (selectedPreset !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === selectedPreset);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values });
      }
    }
    if (hdr?.presetSel) hdr.presetSel.value = selectedPreset;
    fieldErrors = {};
    pairErrorMsg = '';
    validateFlat(draftFlat, true);
    syncInputsFromDraft();
    syncNav();
    if (notifyUser) {
      const t = ft();
      emitToast(t.toastPresetApplied(selectedPreset === 'reserve' ? t.presetReserve : t.presetDefault), 'ok');
    }
  }

  function applyLocalization() {
    const t = ft();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    setTxt('v1410Btn', t.btn);
    if (hdr) {
      hdr.localize({
        title: t.title,
        desc: t.combatNote,
        enable: t.on,
        presetsTitle: t.preset,
        presetLabels: { default: t.presetDefault, reserve: t.presetReserve },
      });
      if (hdr.scopeBadges[0]) hdr.scopeBadges[0].textContent = t.leagueScope;
    }

    if (liveSummary) {
      liveSummary.localize({
        baseNote: t.baseNote,
        labels: {
          uses: t.liveColUses,
          small: t.liveColSmall,
          eff: t.liveColEffect,
          tinc: t.liveColTinc,
        },
      });
    }

    groupCards.get('cost')?.setHeader(t.main, t.costDesc);
    groupCards.get('recovery')?.setHeader(t.second, t.recoveryDesc);
    groupCards.get('tinctures')?.setHeader(t.more, t.tincturesDesc);

    if (loadErrNotice?.actionBtn) loadErrNotice.actionBtn.textContent = t.retry;
    setTxt('v1410LoadErrText', t.errLoad);

    allSumUi?.localize(t.allValues);
    if (!allSumUi) setTxt('v1410AllSumTitle', t.allValues);
    setTxt('v1410CatLbl', t.category);
    setTxt('v1410CatAll', t.catAll);
    setTxt('v1410CatCost', t.catCost);
    setTxt('v1410CatRec', t.catRecovery);
    setTxt('v1410CatTinc', t.catTinctures);
    setTxt('v1410ChangedOnlyLbl', t.changedOnly);
    setTxt('v1410ThName', t.thName);
    setTxt('v1410ThCat', t.thCategory);
    setTxt('v1410ThVal', t.thValue);
    setTxt('v1410ThAct', t.thAction);
    if (pagerUi) pagerUi.localize({ prev: t.prev, next: t.next });

    const qIn = byId('v1410Query');
    if (qIn) {
      qIn.placeholder = t.search;
      qIn.setAttribute('aria-label', t.search);
    }
    const reg = byId('v1410Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

    for (const [, c] of ctrlMap.entries()) {
      const lbl = t[c.spec.i18n];
      c.ui.localize({
        label: lbl,
        resetAria: t.resetFieldAria(lbl),
        rangeText: `${c.spec.min}–${c.spec.max}%`,
      });
    }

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
      pairErrorMsg = '';
      syncInputsFromDraft();
    } else {
      updateStatus();
      updatePreview();
      updateHeaderDirty();
    }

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
