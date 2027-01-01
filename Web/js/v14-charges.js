// Balance Studio V14-09 Charges (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_CHARGES_I18N = {
  ru: {
    btn: 'Заряды',
    title: 'Заряды',
    main: 'Длительность',
    second: 'Выносливость',
    more: 'Ярость и энергия',
    on: 'Включить',
    preset: 'Пресеты раздела',
    presetDefault: 'Исходный (база 100%)',
    presetLonger: 'Дольше',
    allValues: 'Сводная таблица всех параметров',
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
    baseNote: 'База: стандартная игра (100%)',
    leagueScope: 'Слой лиги',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    combatNote: 'Свойства за заряд масштабируются группами целиком; нулевой минимум зарядов сохраняется, а отрицательные штрафы физического снижения сохраняют знак.',
    stdCapTitle: 'Обычный предел зарядов (минимум 0 сохраняется)',
    stdCapExtraLbl: 'Прибавка к максимуму (+0…3)',
    stdCapLimitLbl: 'Потолок (1…20)',
    stdCapLimitPh: 'Без потолка',
    stdCapHint: 'Прибавка действует только при положительном базовом максимуме (0 → 0); потолок ограничивает итог сверху.',
    scalesGroupTitle: 'Сила свойств за заряд (8 групп)',
    scalesDesc: 'Показывает эффект за 1 заряд и суммарно для полного набора стандартных зарядов.',
    scalesRowsBadge: n => (n === 1 ? '1 строка' : `${n} строки`),
    rageGroupTitle: 'Ярость · потеря и максимум',
    rageDelayHint: 'При неположительной скорости восстановления задержки ранний выход таймера сохраняется.',
    enduranceCompare: (capN, p1, pFull, e1, eFull) => `1 заряд: физ. ${p1}% / стихии ${e1}% · полный набор (${capN}): физ. ${pFull}% / стихии ${eFull}%`,
    conflictHaltedNote: 'Обнаружен конфликт отката слоя зарядов. Проверьте состояние сервера перед повтором.',
    liveColDur: 'Длительность и пределы',
    liveColEnd: 'Выносливость (1 заряд vs набор)',
    liveColRage: 'Ярость',
    liveColScales: 'Свойства за заряд',
    prevDurLine: (pct, ms) => `10 000 мс → ${Number(ms || 0).toLocaleString('ru-RU').replace(/\u00a0/g, ' ')} мс (${pct}%)`,
    prevCapLine: (zeroRes, threeRes) => `Предел: 0 → ${zeroRes} · 3 → ${threeRes}`,
    prevRedLine: (pPct, pNeg, pPos, ePct, ePos) => `Физ. (${pPct}%) −20% → ${Number(pNeg) < 0 ? '−' + Math.abs(Number(pNeg)) : pNeg}%, +12% → +${Math.abs(Number(pPos))}% · стихии (${ePct}%) 12% → ${ePos}%`,
    prevRageLine: (dSec, lRate, mVal) => `Задержка ${dSec} с · потеря ${lRate}/с · макс. ${mVal}`,
    prevScalesLine: (count, sample) => count === 0
      ? 'Исходная сила (100%)'
      : `Изменено групп: ${count} (${sample})`,
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры зарядов и ярости',
    resetFieldAria: lbl => `Вернуть базовое значение: ${lbl}`,
    errLoad: 'Не удалось загрузить параметры зарядов.',
    errSave: 'Не удалось сохранить параметры зарядов.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max}.`,
    toastSaved: 'Настройки зарядов сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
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
    preset: 'Section presets',
    presetDefault: 'Default (base 100%)',
    presetLonger: 'Longer',
    allValues: 'All parameters summary table',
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
    baseNote: 'Base: standard game (100%)',
    leagueScope: 'League layer',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    combatNote: 'Per-charge modifier groups scale all linked rows together; zero minimum stays zero, and negative physical reduction penalties preserve their sign.',
    stdCapTitle: 'Standard charge cap (0 minimum preserved)',
    stdCapExtraLbl: 'Bonus maximum (+0…3)',
    stdCapLimitLbl: 'Ceiling (1…20)',
    stdCapLimitPh: 'No cap',
    stdCapHint: 'Bonus applies only when base maximum is positive (0 → 0); the ceiling caps the final total.',
    scalesGroupTitle: 'Per-charge effect strength (8 groups)',
    scalesDesc: 'Scales effect per single charge and combined across a full standard charge set.',
    scalesRowsBadge: n => (n === 1 ? '1 row' : `${n} rows`),
    rageGroupTitle: 'Rage · loss and maximum',
    rageDelayHint: 'Non-positive delay recovery rate keeps its early-exit stalled timer behavior.',
    enduranceCompare: (capN, p1, pFull, e1, eFull) => `1 charge: phys ${p1}% / ele ${e1}% · full set (${capN}): phys ${pFull}% / ele ${eFull}%`,
    conflictHaltedNote: 'A charge layer rollback conflict was detected. Inspect server state before retrying.',
    liveColDur: 'Duration & caps',
    liveColEnd: 'Endurance (1 charge vs full set)',
    liveColRage: 'Rage',
    liveColScales: 'Per-charge effects',
    prevDurLine: (pct, ms) => `10,000 ms → ${Number(ms || 0).toLocaleString('en-US')} ms (${pct}%)`,
    prevCapLine: (zeroRes, threeRes) => `Cap: 0 → ${zeroRes} · 3 → ${threeRes}`,
    prevRedLine: (pPct, pNeg, pPos, ePct, ePos) => `Phys (${pPct}%) −20% → ${Number(pNeg) < 0 ? '−' + Math.abs(Number(pNeg)) : pNeg}%, +12% → +${Math.abs(Number(pPos))}% · ele (${ePct}%) 12% → ${ePos}%`,
    prevRageLine: (dSec, lRate, mVal) => `Delay ${dSec} s · loss ${lRate}/s · max ${mVal}`,
    prevScalesLine: (count, sample) => count === 0
      ? 'Original strength (100%)'
      : `${count} group(s) changed (${sample})`,
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All charge and Rage parameters',
    resetFieldAria: lbl => `Reset to base value: ${lbl}`,
    errLoad: 'Could not load charge settings.',
    errSave: 'Could not save charge settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}.`,
    toastSaved: 'Charge settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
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

  let ui = null;
  const paramRows = new Map();
  let plusLParts = [];
  let plusLBox = null;
  const groupCards = {};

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
    studioNav.register(VIEW_KEY, {
      save, discard,
      snapshots: () => bsAdmin.formulaSnapshots(VIEW_KEY, ROWS, ct(), savedFlat, draftFlat)
    });
  }

  function syncNav() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
    if (ui) {
      const check = validateFlat(draftFlat, false);
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: check.ok, saving });
    }
  }

  function setControlsLocked(locked) {
    if (ui) ui.hdr.setLocked(locked);
    syncInputsFromDraft(locked);
  }

  function syncInputsFromDraft(forceLocked) {
    const locked = forceLocked !== undefined ? forceLocked : saving;
    if (ui && ui.hdr.onInput) ui.hdr.onInput.checked = Boolean(draftFlat.enabled);

    for (const [k, rowUi] of paramRows.entries()) {
      rowUi.sync(draftFlat[k] ?? '', fieldErrors[k] || '', locked);
    }

    let plMod = false;
    for (const part of plusLParts) {
      const val = draftFlat[part.flatKey] ?? '';
      const err = fieldErrors[part.flatKey] || '';
      const isMod = val.trim() !== '';
      if (isMod) plMod = true;
      const disp = isMod ? val : (part.hasBase ? String(part.def) : '');
      if (part.num.value !== disp) part.num.value = disp;
      part.num.disabled = locked;
      part.resetBtn.disabled = locked || !isMod;
      part.resetBtn.classList.toggle('is-active', isMod && !locked);
      part.errEl.textContent = err;
      part.errEl.hidden = !err;
      if (err) {
        part.num.setAttribute('aria-invalid', 'true');
        part.num.setAttribute('aria-describedby', part.errId);
      } else {
        part.num.removeAttribute('aria-invalid');
        part.num.removeAttribute('aria-describedby');
      }
    }
    if (plusLBox) plusLBox.classList.toggle('is-modified', plMod);

    updateGroupCounts();
    updateStatus();
    updatePreview();
    renderAllTable();
  }

  function updateGroupCounts() {
    const durEdits = (draftFlat['v:charge_duration_ms']?.trim() ? 1 : 0)
      + ((draftFlat['pl:charge_maximum_standard:extra']?.trim() || draftFlat['pl:charge_maximum_standard:limit']?.trim()) ? 1 : 0);
    groupCards.duration?.setEditCount(durEdits);
    groupCards.endurance?.setEditCount(
      (draftFlat['v:charge_physical_reduction_capped']?.trim() ? 1 : 0)
      + (draftFlat['v:charge_elemental_reduction_capped']?.trim() ? 1 : 0)
    );
    groupCards.rage?.setEditCount(ROWS.filter(r => r.group === 'rage' && Boolean(draftFlat['v:' + r.id]?.trim())).length);
    groupCards.scales?.setEditCount(SCALE_GROUPS.filter(g => Boolean(draftFlat['sc:' + g.stat]?.trim())).length);
  }

  function updateStatus() {
    const t = ct();
    const check = validateFlat(draftFlat, false);
    const v = check.payload;
    const hasEdits = Object.keys(v.values).length > 0 || Object.keys(v.scales).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    if (ui) {
      ui.hdr.setStatus(!draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle), isAct ? 'ok' : '');
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: check.ok, saving });
      ui.conflictNotice.set(t.conflictHaltedNote, lastMeta?.conflictHalted === true, 'warn');
      ui.loadErr.set(t.errLoad, loadFailed, 'danger');
    }
  }

  function updatePreview() {
    if (!ui) return;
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
    const fullSet = Math.max(1, evalCap(3));

    const pPct = p.values.charge_physical_reduction_capped ?? 100;
    const pNeg = Math.min(90, r2(-20 * pPct / 100));
    const pPos = Math.min(90, r2(12 * pPct / 100));
    const ePct = p.values.charge_elemental_reduction_capped ?? 100;
    const ePos = Math.max(0, Math.min(90, r2(12 * ePct / 100)));

    const p1 = Math.min(90, r2(4 * pPct / 100));
    const pFull = Math.min(90, r2(4 * fullSet * pPct / 100));
    const e1 = Math.max(0, Math.min(90, r2(4 * ePct / 100)));
    const eFull = Math.max(0, Math.min(90, r2(4 * fullSet * ePct / 100)));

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

    ui.live.setMetric('dur', t.prevDurLine(durPct, durMs), {
      tone: durPct !== 100 || pl.extra > 0 || pl.limit !== null ? 'boosted' : '',
      sub: t.prevCapLine(evalCap(0), evalCap(3)),
    });
    ui.live.setMetric('end', t.enduranceCompare(fullSet, p1, pFull, e1, eFull), {
      tone: pPct !== 100 || ePct !== 100 || fullSet !== 3 ? 'boosted' : '',
      sub: t.prevRedLine(pPct, pNeg, pPos, ePct, ePos),
    });
    ui.live.setMetric('rage', t.prevRageLine(dSec, lRate, mVal), {
      tone: dPct !== 100 || lPct !== 100 || mPct !== 100 ? 'boosted' : '',
    });
    ui.live.setMetric('scales', t.prevScalesLine(scKeys.length, sampleNames), {
      tone: scKeys.length > 0 ? 'boosted' : '',
    });

    const endComp = byId('v1409EndCompare');
    if (endComp) endComp.textContent = t.enduranceCompare(fullSet, p1, pFull, e1, eFull);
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
    if (!tbody || !ui) return;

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

    const editedTotal = entries.filter(e => e.changed).length;
    ui.allSumUi?.setCount(entries.length, editedTotal);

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
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'bsu-reset-btn' + (e.changed ? ' is-active' : '');
        rst.textContent = '↺';
        rst.disabled = saving || !e.changed;
        rst.setAttribute('aria-label', t.resetFieldAria(e.label));
        rst.onclick = e.reset;
        tdAct.append(rst);
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    ui.pager.update(tablePage, totalPages, saving);
  }

  function makePercentRow(flatKey, inputId, min, max, formulaId) {
    const rowUi = BSUI.createParamRow({
      formulaId,
      fieldKey: flatKey,
      inputId,
      rangeId: inputId + '_rng',
      errId: inputId + '_err',
      labelId: inputId + '_lbl',
      metaId: inputId + '_meta',
      min,
      max,
      step: '1',
      baseValue: 100,
      unit: '%',
      rangeText: `${min}–${max}%`,
      onChange: val => {
        draftFlat[flatKey] = val;
        const v = validateFlat(draftFlat, false);
        fieldErrors[flatKey] = v.errors[flatKey] || '';
        syncInputsFromDraft();
        syncNav();
      },
    });
    paramRows.set(flatKey, rowUi);
    return rowUi.el;
  }

  function makePlusLSubBlock(spec) {
    const box = BSUI.el('div', 'bsu-subblock');
    box.setAttribute('data-formula-id', spec.id);
    plusLBox = box;

    const head = BSUI.el('div', 'bsu-subblock-head');
    const title = BSUI.el('strong', 'bsu-subblock-title');
    title.id = 'v1409StdCapTitle';
    const basePill = BSUI.el('span', 'bsu-base-pill');
    basePill.id = 'v1409StdCapBase';
    head.append(title, basePill);

    const hint = BSUI.el('small', 'bsu-param-hint');
    hint.id = 'v1409StdCapHint';

    const grid = BSUI.el('div', 'bsu-subblock-grid cols-2');
    const parts = [
      { key: 'extra', id: 'v1409_pl_extra', min: 0, max: 3, def: 0, hasBase: true, lblKey: 'stdCapExtraLbl' },
      { key: 'limit', id: 'v1409_pl_limit', min: 1, max: 20, def: null, hasBase: false, phKey: 'stdCapLimitPh', lblKey: 'stdCapLimitLbl' },
    ];

    plusLParts = [];
    for (const part of parts) {
      const flatKey = 'pl:' + spec.id + ':' + part.key;
      const errId = part.id + '_err';

      const field = BSUI.el('div', 'bsu-mini-field');
      const lbl = document.createElement('label');
      lbl.className = 'bsu-mini-lbl';
      lbl.id = part.id + '_lbl';
      lbl.setAttribute('for', part.id);

      const ctrl = BSUI.el('div', 'bsu-mini-ctrl');
      const num = document.createElement('input');
      num.type = 'number';
      num.id = part.id;
      num.min = String(part.min);
      num.max = String(part.max);
      num.step = '1';
      num.inputMode = 'numeric';
      if (part.hasBase) num.value = String(part.def);

      const resetBtn = BSUI.el('button', 'bsu-reset-btn', '↺');
      resetBtn.type = 'button';
      resetBtn.disabled = true;

      const errEl = BSUI.el('small', 'bsu-param-err');
      errEl.id = errId;
      errEl.setAttribute('role', 'alert');
      errEl.hidden = true;

      num.oninput = () => {
        const raw = String(num.value ?? '');
        const trimmed = raw.trim();
        const isDef = part.hasBase && trimmed !== '' && Number(trimmed) === part.def;
        draftFlat[flatKey] = trimmed === '' || isDef ? '' : raw;
        const v = validateFlat(draftFlat, false);
        fieldErrors[flatKey] = v.errors[flatKey] || '';
        syncInputsFromDraft();
        syncNav();
      };
      num.onblur = () => {
        if (part.hasBase && String(num.value ?? '').trim() === '') num.value = String(part.def);
      };
      resetBtn.onclick = () => {
        draftFlat[flatKey] = '';
        delete fieldErrors[flatKey];
        syncInputsFromDraft();
        syncNav();
      };

      ctrl.append(num, resetBtn);
      field.append(lbl, ctrl, errEl);
      grid.append(field);
      plusLParts.push({ ...part, flatKey, errId, lblEl: lbl, num, resetBtn, errEl });
    }

    box.append(head, hint, grid);
    return box;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    root.classList.add('bsu-sheet-host');
    paramRows.clear();

    const sheet = BSUI.el('div', 'bsu-sheet');

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1409',
      titleId: 'v1409Title',
      statusId: 'v1409Status',
      descId: 'v1409CombatNote',
      onId: 'v1409On',
      onLabelId: 'v1409OnLbl',
      presetId: 'v1409Preset',
      presetLabelId: 'v1409PresetLbl',
      presets: [
        { value: 'default', optId: 'v1409PreDef' },
        { value: 'longer', optId: 'v1409PreLonger' },
      ],
      badges: [{ id: 'v1409ScopeBadge', className: 'bsu-scope-badge' }],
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

    const conflictNotice = BSUI.createNotice({ id: 'v1409ConflictNote', role: 'alert', tone: 'warn', hidden: true });
    const loadErr = BSUI.createNotice({
      id: 'v1409LoadErr',
      textId: 'v1409LoadErrText',
      retryId: 'v1409Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => load({ keepDraft: isDirty() }),
    });

    const live = BSUI.createLiveSummary({
      id: 'v1409PreviewBox',
      titleId: 'v1409PreviewTitle',
      baseId: 'v1409BaseBadge',
      items: [
        { key: 'dur', valueId: 'v1409PrevDur', subId: 'v1409PrevCap' },
        { key: 'end', valueId: 'v1409PrevEndSet', subId: 'v1409PrevRed' },
        { key: 'rage', valueId: 'v1409PrevRage' },
        { key: 'scales', valueId: 'v1409PrevScales' },
      ],
    });

    const grid = BSUI.createGroupGrid('bsu-stretch');

    const cDur = BSUI.createGroupCard({ id: 'v1409CardDur', titleId: 'v1409Main' });
    cDur.body.append(makePercentRow('v:' + ROWS[0].id, 'v1409_f_' + ROWS[0].i18n, ROWS[0].min, ROWS[0].max, ROWS[0].id), makePlusLSubBlock(ROWS[1]));

    const cEnd = BSUI.createGroupCard({ id: 'v1409CardEnd', titleId: 'v1409Second' });
    const endComp = BSUI.el('div', 'bsu-inspector-out');
    endComp.id = 'v1409EndCompare';
    cEnd.body.append(
      makePercentRow('v:' + ROWS[2].id, 'v1409_f_' + ROWS[2].i18n, ROWS[2].min, ROWS[2].max, ROWS[2].id),
      makePercentRow('v:' + ROWS[3].id, 'v1409_f_' + ROWS[3].i18n, ROWS[3].min, ROWS[3].max, ROWS[3].id),
      endComp
    );

    const cRage = BSUI.createGroupCard({
      id: 'v1409CardRage',
      titleId: 'v1409RageTitle',
      descId: 'v1409RageDelayHint',
      fullWidth: true,
      bodyClass: 'bsu-inner-grid-3',
    });
    cRage.body.append(
      makePercentRow('v:' + ROWS[4].id, 'v1409_f_' + ROWS[4].i18n, ROWS[4].min, ROWS[4].max, ROWS[4].id),
      makePercentRow('v:' + ROWS[5].id, 'v1409_f_' + ROWS[5].i18n, ROWS[5].min, ROWS[5].max, ROWS[5].id),
      makePercentRow('v:' + ROWS[6].id, 'v1409_f_' + ROWS[6].i18n, ROWS[6].min, ROWS[6].max, ROWS[6].id)
    );

    const cScales = BSUI.createGroupCard({
      id: 'v1409CardScales',
      titleId: 'v1409More',
      descId: 'v1409ScalesDesc',
      fullWidth: true,
      bodyClass: 'bsu-inner-grid-2',
    });
    for (const g of SCALE_GROUPS) {
      cScales.body.append(makePercentRow('sc:' + g.stat, 'v1409_sc_' + g.i18n, 50, 150, null));
    }

    groupCards.duration = cDur;
    groupCards.endurance = cEnd;
    groupCards.rage = cRage;
    groupCards.scales = cScales;

    grid.append(cDur.el, cEnd.el, cRage.el, cScales.el);

    const tblCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = document.createElement('details');
    allDet.id = 'v1409AllDet';
    allDet.className = 'bsu-table-details';
    const allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1409AllSum',
      titleId: 'v1409AllSumTitle',
      countId: 'v1409AllCount',
    });
    const allSum = allSumUi.sumEl;

    const filterBar = BSUI.el('div', 'bsu-filter-bar');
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

    const searchInput = document.createElement('input');
    searchInput.id = 'v1409Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;

    const chgWrap = BSUI.el('label', 'v14-tools');
    const chgChk = document.createElement('input');
    chgChk.id = 'v1409ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = BSUI.el('span');
    chgLbl.id = 'v1409ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    filterBar.append(catSel, searchInput, chgWrap);

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1409Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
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

    const pager = BSUI.createPager({
      id: 'v1409Pager',
      prevId: 'v1409PrevBtn',
      infoId: 'v1409PageOut',
      nextId: 'v1409NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTable(); } },
      onNext: () => { tablePage++; renderAllTable(); },
    });

    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    searchInput.oninput = () => { searchQuery = searchInput.value || ''; tablePage = 1; renderAllTable(); };
    chgChk.onchange = () => { changedOnly = Boolean(chgChk.checked); tablePage = 1; renderAllTable(); };

    allDet.append(allSum, filterBar, region, pager.el);
    tblCard.append(allDet);

    sheet.append(hdr.el, conflictNotice.el, loadErr.el, live.el, grid, tblCard);
    root.replaceChildren(sheet);

    ui = { hdr, conflictNotice, loadErr, live, pager, searchInput, catSel, allSumUi };
    applyLocalization();
    syncInputsFromDraft();
  }

  function applyPreset(presetId, notify = false) {
    selectedPreset = presetId || 'default';
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (selectedPreset === 'longer') {
      draftFlat['v:charge_duration_ms'] = '110';
    } else if (selectedPreset !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === selectedPreset);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values, scales: {} });
      }
    }
    if (ui && ui.hdr.presetSel) ui.hdr.presetSel.value = selectedPreset;
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
    if (notify) {
      const t = ct();
      emitToast(t.toastPresetApplied(selectedPreset === 'longer' ? t.presetLonger : t.presetDefault), 'info');
    }
  }

  function applyLocalization() {
    const t = ct();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    setTxt('v1409Btn', t.btn);
    if (ui) {
      ui.hdr.localize({
        title: t.title,
        desc: t.combatNote,
        enable: t.on,
        presetsTitle: t.preset,
        presetLabels: { default: t.presetDefault, longer: t.presetLonger },
      });
      if (ui.hdr.scopeBadges[0]) ui.hdr.scopeBadges[0].textContent = t.leagueScope;
      ui.loadErr.actionBtn.textContent = t.retry;
      ui.live.localize({
        baseNote: t.baseNote,
        labels: {
          dur: t.liveColDur,
          end: t.liveColEnd,
          rage: t.liveColRage,
          scales: t.liveColScales,
        },
      });
      ui.pager.localize({ prev: t.prev, next: t.next });
      ui.searchInput.placeholder = t.search;
      ui.searchInput.setAttribute('aria-label', t.search);
      ui.catSel.setAttribute('aria-label', t.category);
    }

    groupCards.duration?.setHeader(t.main, '');
    groupCards.endurance?.setHeader(t.second, '');
    groupCards.rage?.setHeader(t.rageGroupTitle, t.rageDelayHint);
    groupCards.scales?.setHeader(t.more, t.scalesDesc);

    setTxt('v1409StdCapTitle', t.stdCapTitle);
    setTxt('v1409StdCapBase', `${BSUI.dict().basePrefix} +0 / ${t.stdCapLimitPh}`);
    setTxt('v1409StdCapHint', t.stdCapHint);
    for (const part of plusLParts) {
      const lbl = t[part.lblKey];
      part.lblEl.textContent = lbl;
      part.num.setAttribute('aria-label', lbl);
      if (part.phKey) part.num.placeholder = t[part.phKey];
      part.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
    }

    for (const r of ROWS) {
      if (r.mode === 'PlusL') continue;
      const rowUi = paramRows.get('v:' + r.id);
      if (rowUi) rowUi.localize({ label: t[r.i18n], rangeText: `${r.min}–${r.max}%` });
    }
    for (const g of SCALE_GROUPS) {
      const rowUi = paramRows.get('sc:' + g.stat);
      if (rowUi) {
        rowUi.localize({
          label: t[g.i18n],
          baseText: `${BSUI.dict().basePrefix} 100% · ${t.scalesRowsBadge(g.rows)}`,
          rangeText: '50–150%',
        });
      }
    }

    ui?.allSumUi?.localize(t.allValues);
    if (!ui?.allSumUi) setTxt('v1409AllSumTitle', t.allValues);
    setTxt('v1409CatAll', t.catAll);
    setTxt('v1409CatDur', t.catDuration);
    setTxt('v1409CatEnd', t.catEndurance);
    setTxt('v1409CatScales', t.catScales);
    setTxt('v1409CatRage', t.catRage);
    setTxt('v1409ChangedOnlyLbl', t.changedOnly);
    setTxt('v1409ThName', t.thName);
    setTxt('v1409ThCat', t.thCategory);
    setTxt('v1409ThVal', t.thValue);
    setTxt('v1409ThAct', t.thAction);

    const reg = byId('v1409Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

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
    syncNav();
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
      syncInputsFromDraft(false);

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(ct().toastSaved, 'ok');
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
      syncNav();
    }
  }

  async function savePart(keys, opts = {}) {
    if (!Array.isArray(keys) || keys.length === 0) return save(opts);
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const partialFlat = { ...savedFlat };
    for (const k of keys) { if (k in draftFlat) partialFlat[k] = draftFlat[k]; }
    const v = validateFlat(partialFlat, true);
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
      syncInputsFromDraft(false);
      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, patch);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
      syncNav();
    }
  }

  function discard() {
    draftFlat = { ...savedFlat };
    fieldErrors = {};
    selectedPreset = 'default';
    if (ui && ui.hdr.presetSel) ui.hdr.presetSel.value = 'default';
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
    BSUI.consumeFocusField(root);
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
    ui?.hdr?.closePresets?.();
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
