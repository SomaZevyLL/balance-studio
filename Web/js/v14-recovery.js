// Balance Studio V14-08 Recovery (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_RECOVERY_I18N = {
  ru: {
    btn: 'Восстановление',
    title: 'Восстановление',
    main: 'Оберег',
    second: 'Энергетический щит',
    more: 'Похищение и возврат',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetQuickStart: 'Быстрый старт',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catPrimary: 'Оберег и щит',
    catLeechRecoup: 'Похищение и возврат',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    inheritPh: '100%',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    combatNote: 'Изменяются боевые расчёты восстановления; активные экземпляры похищения не пересоздаются при выключении.',
    leechSubhead: 'Похищение',
    recoupSubhead: 'Возврат полученного урона и отложенная потеря',
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры восстановления',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров восстановления…',
    errLoad: 'Не удалось загрузить параметры восстановления.',
    errSave: 'Не удалось сохранить параметры восстановления.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    toastSaved: 'Настройки восстановления сохранены.',
    previewTitle: 'Пример расчёта до и после',
    prevWardLine: (pct, sec) => `Задержка оберега (${pct}%): 2 с → ${sec} с (0 с → 0 с)`,
    prevEsDelayLine: (pct, sec) => `Задержка щита (${pct}%): 2 с → ${sec} с (0 с → 0 с)`,
    prevEsRechLine: (pct, perMin) => `Перезарядка щита (${pct}%): 600 ед./мин → ${perMin} ед./мин (0 → 0)`,
    prevLeechLine: (instPct, instVal, secPct, secVal) => `Похищение: за удар (${instPct}%) 100 → ${instVal} · в секунду (${secPct}%) 200 → ${secVal}`,
    prevRecoupLine: (ratePct, rateVal, manaPct, manaVal, pbPct, pbVal) => `Возврат: скорость (${ratePct}%) 50/с → ${rateVal}/с · мана (${manaPct}%) 100 → ${manaVal} · отложенная потеря (${pbPct}%) 400 → ${pbVal}`,
    r_wardDelay: 'Задержка оберега',
    r_esDelay: 'Задержка щита',
    r_esRecharge: 'Перезарядка щита',
    r_leechInst: 'Предел за одно похищение',
    r_leechSec: 'Предел за секунду',
    r_recoupRate: 'Скорость возврата',
    r_manaRecoup: 'Возврат маны',
    r_pbDeferred: 'Отложенная потеря',
  },
  en: {
    btn: 'Recovery',
    title: 'Recovery',
    main: 'Ward',
    second: 'Energy shield',
    more: 'Leech and recoup',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetQuickStart: 'Quick start',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catPrimary: 'Ward & energy shield',
    catLeechRecoup: 'Leech & recoup',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    inheritPh: '100%',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    combatNote: 'Tunes live combat recovery calculations directly; turning it off never resets active leech pools.',
    leechSubhead: 'Leech',
    recoupSubhead: 'Recoup and deferred loss',
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All recovery parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading recovery settings…',
    errLoad: 'Could not load recovery settings.',
    errSave: 'Could not save recovery settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    toastSaved: 'Recovery settings saved.',
    previewTitle: 'Before and after preview',
    prevWardLine: (pct, sec) => `Ward delay (${pct}%): 2 s → ${sec} s (0 s → 0 s)`,
    prevEsDelayLine: (pct, sec) => `Shield delay (${pct}%): 2 s → ${sec} s (0 s → 0 s)`,
    prevEsRechLine: (pct, perMin) => `Shield recharge (${pct}%): 600 /min → ${perMin} /min (0 → 0)`,
    prevLeechLine: (instPct, instVal, secPct, secVal) => `Leech: per instance (${instPct}%) 100 → ${instVal} · per second (${secPct}%) 200 → ${secVal}`,
    prevRecoupLine: (ratePct, rateVal, manaPct, manaVal, pbPct, pbVal) => `Recoup: rate (${ratePct}%) 50/s → ${rateVal}/s · mana (${manaPct}%) 100 → ${manaVal} · deferred loss (${pbPct}%) 400 → ${pbVal}`,
    r_wardDelay: 'Ward delay',
    r_esDelay: 'Shield delay',
    r_esRecharge: 'Shield recharge',
    r_leechInst: 'Per instance limit',
    r_leechSec: 'Per second limit',
    r_recoupRate: 'Recoup rate',
    r_manaRecoup: 'Mana recoup',
    r_pbDeferred: 'Deferred loss',
  }
};

const v14Recovery = (() => {
  const VIEW_KEY = 'v1408';
  const SLUG = 'recovery';
  const PAGE_SIZE = 12;

  const ROWS = [
    { id: 'ward_restoration_delay_seconds', i18n: 'r_wardDelay', group: 'primary', mode: 'Delay', min: 10, max: 300, base: 100 },
    { id: 'energy_shield_recharge_delay_seconds', i18n: 'r_esDelay', group: 'primary', mode: 'Delay', min: 10, max: 300, base: 100 },
    { id: 'energy_shield_recharge_per_minute', i18n: 'r_esRecharge', group: 'primary', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'leech_max_per_instance', i18n: 'r_leechInst', group: 'leech_recoup', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'leech_max_per_second', i18n: 'r_leechSec', group: 'leech_recoup', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'recoup_rate_per_second', i18n: 'r_recoupRate', group: 'leech_recoup', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'mana_recoup_total', i18n: 'r_manaRecoup', group: 'leech_recoup', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'petrified_blood_deferred_loss', i18n: 'r_pbDeferred', group: 'leech_recoup', mode: 'P', min: 50, max: 150, base: 100 },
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
  const ctrlMap = new Map();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function rt() {
    return V14_RECOVERY_I18N[curLang()] || V14_RECOVERY_I18N.ru;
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
    const t = rt();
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

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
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
    const onEl = byId('v1408On');
    const preEl = byId('v1408Preset');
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
    const onEl = byId('v1408On');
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
    const t = rt();
    const v = validateFlat(draftFlat, false).payload;
    const hasEdits = Object.keys(v.values).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    const statusBadge = byId('v1408Status');
    if (statusBadge) {
      statusBadge.textContent = !draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isAct ? ' ok' : '');
    }

    const errBox = byId('v1408LoadErr');
    if (errBox) errBox.hidden = !loadFailed;
  }

  function updatePreview() {
    const box = byId('v1408PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = rt();
    const v = validateFlat(draftFlat, false).payload.values;
    const r2 = x => Math.round(x * 100) / 100;

    const wardPct = v.ward_restoration_delay_seconds ?? 100;
    const esDelayPct = v.energy_shield_recharge_delay_seconds ?? 100;
    const esRechPct = v.energy_shield_recharge_per_minute ?? 100;
    const lInstPct = v.leech_max_per_instance ?? 100;
    const lSecPct = v.leech_max_per_second ?? 100;
    const recRatePct = v.recoup_rate_per_second ?? 100;
    const manaRecPct = v.mana_recoup_total ?? 100;
    const pbPct = v.petrified_blood_deferred_loss ?? 100;

    const setLine = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setLine('v1408PrevWard', t.prevWardLine(wardPct, r2(2 * wardPct / 100)));
    setLine('v1408PrevEsDelay', t.prevEsDelayLine(esDelayPct, r2(2 * esDelayPct / 100)));
    setLine('v1408PrevEsRech', t.prevEsRechLine(esRechPct, r2(600 * esRechPct / 100)));
    setLine('v1408PrevLeech', t.prevLeechLine(lInstPct, r2(100 * lInstPct / 100), lSecPct, r2(200 * lSecPct / 100)));
    setLine('v1408PrevRecoup', t.prevRecoupLine(
      recRatePct, r2(50 * recRatePct / 100),
      manaRecPct, r2(100 * manaRecPct / 100),
      pbPct, r2(400 * pbPct / 100)
    ));
  }

  function categoryLabel(group) {
    const t = rt();
    return group === 'primary' ? t.catPrimary : t.catLeechRecoup;
  }

  function renderAllTable() {
    const tbody = byId('v1408Rows');
    const pagerOut = byId('v1408PageOut');
    const prevBtn = byId('v1408PrevBtn');
    const nextBtn = byId('v1408NextBtn');
    if (!tbody) return;

    const t = rt();
    const q = searchQuery.trim().toLowerCase();
    const filtered = ROWS.filter(r => {
      if (categoryFilter !== 'all' && r.group !== categoryFilter) return false;
      const raw = draftFlat['v:' + r.id]?.trim() || '';
      if (changedOnly && !raw) return false;
      if (!q) return true;
      return `${V14_RECOVERY_I18N.ru[r.i18n]} ${V14_RECOVERY_I18N.en[r.i18n]}`.toLowerCase().includes(q);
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
    const inputId = 'v1408_f_' + spec.i18n;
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
      else if (Number.isInteger(n) && n >= spec.min && n <= spec.max) rng.value = String(n);
      updateStatus();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    rng.oninput = () => {
      num.value = rng.value === '100' ? '' : rng.value;
      onEdit(num.value);
    };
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

    let titleEl = byId('v1408Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1408Title';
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
    baseBadge.id = 'v1408BaseBadge';
    baseBadge.className = 'badge';
    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1408Status';
    statusBadge.className = 'badge';
    titleGroup.append(titleEl, baseBadge, statusBadge);
    hdrBar.append(titleGroup);

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    topTools.style.marginBottom = '10px';

    const onLbl = document.createElement('label');
    onLbl.className = 'v14-tools';
    const onInput = document.createElement('input');
    onInput.id = 'v1408On';
    onInput.type = 'checkbox';
    onInput.className = 'bs-toggle';
    const onSpan = document.createElement('span');
    onSpan.id = 'v1408OnLbl';
    onLbl.append(onInput, onSpan);

    const presetWrap = document.createElement('label');
    presetWrap.className = 'v14-tools';
    const presetLbl = document.createElement('span');
    presetLbl.id = 'v1408PresetLbl';
    const presetSel = document.createElement('select');
    presetSel.id = 'v1408Preset';
    for (const [val, oid] of [['default', 'v1408PreDef'], ['quick_start', 'v1408PreQuick']]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      presetSel.append(opt);
    }
    presetWrap.append(presetLbl, presetSel);

    const previewBtn = document.createElement('button');
    previewBtn.id = 'v1408PreviewBtn';
    previewBtn.type = 'button';
    previewBtn.className = 'btn-sm';
    topTools.append(onLbl, presetWrap, previewBtn);

    const combatNote = document.createElement('p');
    combatNote.id = 'v1408CombatNote';
    combatNote.className = 'muted';
    combatNote.style.margin = '0 0 10px';

    const errBox = document.createElement('div');
    errBox.id = 'v1408LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;
    errBox.style.marginBottom = '10px';
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    errRow.style.justifyContent = 'space-between';
    const errTxt = document.createElement('span');
    errTxt.id = 'v1408LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1408Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errTxt, retryBtn);
    errBox.append(errRow);

    const previewBox = document.createElement('div');
    previewBox.id = 'v1408PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = true;
    previewBox.style.marginBottom = '10px';
    const prevTitle = document.createElement('strong');
    prevTitle.id = 'v1408PreviewTitle';
    previewBox.append(prevTitle);
    for (const pid of ['v1408PrevWard', 'v1408PrevEsDelay', 'v1408PrevEsRech', 'v1408PrevLeech', 'v1408PrevRecoup']) {
      const line = document.createElement('div');
      line.id = pid;
      previewBox.append(line);
    }

    // Ward (#v1408Main) & Energy shield (#v1408Second): first three delays and rate
    const mainHead = document.createElement('h3');
    mainHead.id = 'v1408Main';
    const secondHead = document.createElement('h3');
    secondHead.id = 'v1408Second';

    const wardGrid = document.createElement('div');
    wardGrid.className = 'v14-row';
    wardGrid.style.marginBottom = '12px';
    wardGrid.append(makeFieldControl(ROWS[0]));

    const esGrid = document.createElement('div');
    esGrid.className = 'v14-row';
    esGrid.style.marginBottom = '12px';
    esGrid.append(makeFieldControl(ROWS[1]), makeFieldControl(ROWS[2]));

    // Details 1: Leech and recoup (#v1408More)
    const lrDet = document.createElement('details');
    lrDet.id = 'v1408LeechRecoupDet';
    lrDet.style.marginBottom = '8px';
    const lrSum = document.createElement('summary');
    lrSum.id = 'v1408More';
    lrSum.style.cursor = 'pointer';

    const leechSub = document.createElement('h4');
    leechSub.id = 'v1408LeechSub';
    leechSub.style.margin = '10px 0 6px';
    const leechGrid = document.createElement('div');
    leechGrid.className = 'v14-row';
    leechGrid.append(makeFieldControl(ROWS[3]), makeFieldControl(ROWS[4]));

    const recoupSub = document.createElement('h4');
    recoupSub.id = 'v1408RecoupSub';
    recoupSub.style.margin = '10px 0 6px';
    const recoupGrid = document.createElement('div');
    recoupGrid.className = 'v14-row';
    recoupGrid.append(makeFieldControl(ROWS[5]), makeFieldControl(ROWS[6]), makeFieldControl(ROWS[7]));

    lrDet.append(lrSum, leechSub, leechGrid, recoupSub, recoupGrid);

    // Details 2: All values table
    const allDet = document.createElement('details');
    allDet.id = 'v1408AllDet';
    const allSum = document.createElement('summary');
    allSum.id = 'v1408AllSum';
    allSum.style.cursor = 'pointer';

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';
    tblTools.style.margin = '8px 0';

    const catWrap = document.createElement('label');
    catWrap.className = 'v14-tools';
    const catLbl = document.createElement('span');
    catLbl.id = 'v1408CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1408CatSel';
    for (const [val, oid] of [['all', 'v1408CatAll'], ['primary', 'v1408CatPrimary'], ['leech_recoup', 'v1408CatLR']]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      catSel.append(opt);
    }
    catWrap.append(catLbl, catSel);

    const searchWrap = document.createElement('label');
    searchWrap.className = 'v14-tools';
    const searchLbl = document.createElement('span');
    searchLbl.id = 'v1408SearchLbl';
    const searchInput = document.createElement('input');
    searchInput.id = 'v1408Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;
    searchWrap.append(searchLbl, searchInput);

    const chgWrap = document.createElement('label');
    chgWrap.className = 'v14-tools';
    const chgChk = document.createElement('input');
    chgChk.id = 'v1408ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = document.createElement('span');
    chgLbl.id = 'v1408ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    tblTools.append(catWrap, searchWrap, chgWrap);

    const region = document.createElement('div');
    region.id = 'v1408Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1408ThName', 'v1408ThCat', 'v1408ThVal', 'v1408ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1408Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    pager.style.marginTop = '8px';
    const prevBtn = document.createElement('button');
    prevBtn.id = 'v1408PrevBtn';
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.disabled = true;
    const pageOut = document.createElement('output');
    pageOut.id = 'v1408PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    pageOut.textContent = '1 / 1';
    const nextBtn = document.createElement('button');
    nextBtn.id = 'v1408NextBtn';
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.disabled = true;
    pager.append(prevBtn, pageOut, nextBtn);

    allDet.append(allSum, tblTools, region, pager);

    root.replaceChildren(
      hdrBar, topTools, combatNote, errBox, previewBox,
      mainHead, wardGrid,
      secondHead, esGrid,
      lrDet, allDet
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
    if (presetId === 'quick_start') {
      draftFlat['v:ward_restoration_delay_seconds'] = '90';
      draftFlat['v:energy_shield_recharge_delay_seconds'] = '90';
    } else if (presetId !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === presetId);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values });
      }
    }
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
  }

  function applyLocalization() {
    const t = rt();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setTxt('v1408Btn', t.btn);
    setTxt('v1408Title', t.title);
    setTxt('v1408BaseBadge', t.baseNote);
    setTxt('v1408OnLbl', t.on);
    setTxt('v1408PresetLbl', t.preset);
    setTxt('v1408PreDef', t.presetDefault);
    setTxt('v1408PreQuick', t.presetQuickStart);
    setTxt('v1408PreviewBtn', t.preview);
    setTxt('v1408CombatNote', t.combatNote);
    setTxt('v1408LoadErrText', t.errLoad);
    setTxt('v1408Retry', t.retry);
    setTxt('v1408PreviewTitle', t.previewTitle);
    setTxt('v1408Main', t.main);
    setTxt('v1408Second', t.second);
    setTxt('v1408More', t.more);
    setTxt('v1408LeechSub', t.leechSubhead);
    setTxt('v1408RecoupSub', t.recoupSubhead);
    setTxt('v1408AllSum', t.allValues);
    setTxt('v1408CatLbl', t.category);
    setTxt('v1408CatAll', t.catAll);
    setTxt('v1408CatPrimary', t.catPrimary);
    setTxt('v1408CatLR', t.catLeechRecoup);
    setTxt('v1408SearchLbl', t.search);
    setTxt('v1408ChangedOnlyLbl', t.changedOnly);
    setTxt('v1408ThName', t.thName);
    setTxt('v1408ThCat', t.thCategory);
    setTxt('v1408ThVal', t.thValue);
    setTxt('v1408ThAct', t.thAction);
    setTxt('v1408PrevBtn', t.prev);
    setTxt('v1408NextBtn', t.next);

    for (const [, c] of ctrlMap.entries()) {
      const lbl = t[c.spec.i18n];
      if (c.lblEl) c.lblEl.textContent = lbl;
      if (c.num) { c.num.setAttribute('aria-label', lbl); c.num.placeholder = t.inheritPh; }
      if (c.rng) c.rng.setAttribute('aria-label', lbl);
      if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
    }

    const onEl = byId('v1408On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    const reg = byId('v1408Region');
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
      emitToast(Object.values(v.errors)[0] || rt().errSave, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? rt().errConflict
          : (res?.message || rt().errSave);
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
      if (!opts.silentToast) emitToast(rt().toastSaved, 'ok');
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
      emitToast(Object.values(v.errors)[0] || rt().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true, keys);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        emitToast(res?.status === 409 ? rt().errConflict : (res?.message || rt().errSave), 'err');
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
    const preSel = byId('v1408Preset');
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
        ru: V14_RECOVERY_I18N.ru.title,
        en: V14_RECOVERY_I18N.en.title,
      },
      aliases: 'лич рекуп отложенный урон ward es leech recoup',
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

if (typeof window !== 'undefined') window.v14Recovery = v14Recovery;
