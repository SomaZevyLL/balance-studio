// Balance Studio V14-08 Recovery (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_RECOVERY_I18N = {
  ru: {
    btn: 'Восстановление',
    title: 'Восстановление',
    main: 'Оберег',
    second: 'Энергетический щит',
    more: 'Похищение и возврат',
    on: 'Включить',
    preset: 'Пресеты раздела',
    presetDefault: 'Исходный (база 100%)',
    presetQuickStart: 'Быстрый старт (задержка 90%)',
    allValues: 'Сводная таблица всех параметров',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catPrimary: 'Оберег и щит',
    catLeech: 'Похищение',
    catRecoup: 'Возврат и отложенная потеря',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: 'База: стандартная игра (100%)',
    leagueScope: 'Слой лиги',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    combatNote: 'Изменяются боевые расчёты восстановления; активные экземпляры похищения не пересоздаются при выключении.',
    wardDesc: 'Задержка до восстановления оберега после получения удара (0 с остаётся 0 с).',
    esDesc: 'Задержка запуска и скорость перезарядки энергетического щита в минуту.',
    leechDesc: 'Предел за один удар и общий предел в секунду — сравните темп наполнения лимита.',
    recoupSubhead: 'Возврат урона и отложенная потеря',
    recoupDesc: 'Скорость возврата здоровья, общий возврат маны и доля отложенной потери Окаменелой крови.',
    leechRatioLine: (instVal, secVal, hits) => `До потолка в секунду: ${hits} удар(а) (${instVal}/удар при лимите ${secVal}/с)`,
    liveColWard: 'Оберег (задержка)',
    liveColEs: 'Энергетический щит',
    liveColLeech: 'Похищение · скорость vs лимит',
    liveColRecoup: 'Возврат и отложенная потеря',
    prevWardLine: (pct, sec) => `2 с → ${sec} с (${pct}%)`,
    prevEsDelayLine: (pct, sec) => `Задержка: 2 с → ${sec} с (${pct}%)`,
    prevEsRechLine: (pct, perMin) => `600 → ${perMin} ед./мин (${pct}%)`,
    prevLeechLine: (instVal, secVal, hits) => `${instVal}/удар · потолок ${secVal}/с (${hits} уд.)`,
    prevRecoupLine: (rateVal, manaVal, pbVal) => `50→${rateVal}/с · мана ${manaVal} · потеря ${pbVal}`,
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры восстановления',
    resetFieldAria: lbl => `Вернуть базовое значение: ${lbl}`,
    errLoad: 'Не удалось загрузить параметры восстановления.',
    errSave: 'Не удалось сохранить параметры восстановления.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max}.`,
    toastSaved: 'Настройки восстановления сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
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
    preset: 'Section presets',
    presetDefault: 'Default (base 100%)',
    presetQuickStart: 'Quick start (90% delay)',
    allValues: 'All parameters summary table',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catPrimary: 'Ward & energy shield',
    catLeech: 'Leech',
    catRecoup: 'Recoup & deferred loss',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: 'Base: standard game (100%)',
    leagueScope: 'League layer',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    combatNote: 'Tunes live combat recovery calculations directly; turning it off never resets active leech pools.',
    wardDesc: 'Delay before Ward restores after being broken (0 s stays 0 s).',
    esDesc: 'Energy shield recharge start delay and recharge rate per minute.',
    leechDesc: 'Per-instance cap versus total per-second cap — compare fill speed against limit.',
    recoupSubhead: 'Recoup and deferred loss',
    recoupDesc: 'Recoup rate per second, total mana recoup, and Petrified Blood deferred life loss.',
    leechRatioLine: (instVal, secVal, hits) => `Instances to hit per-second cap: ${hits} (${instVal}/hit vs ${secVal}/s cap)`,
    liveColWard: 'Ward (delay)',
    liveColEs: 'Energy shield',
    liveColLeech: 'Leech · rate vs cap',
    liveColRecoup: 'Recoup & deferred loss',
    prevWardLine: (pct, sec) => `2 s → ${sec} s (${pct}%)`,
    prevEsDelayLine: (pct, sec) => `Delay: 2 s → ${sec} s (${pct}%)`,
    prevEsRechLine: (pct, perMin) => `600 → ${perMin} /min (${pct}%)`,
    prevLeechLine: (instVal, secVal, hits) => `${instVal}/hit · cap ${secVal}/s (${hits} hits)`,
    prevRecoupLine: (rateVal, manaVal, pbVal) => `50→${rateVal}/s · mana ${manaVal} · loss ${pbVal}`,
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All recovery parameters',
    resetFieldAria: lbl => `Reset to base value: ${lbl}`,
    errLoad: 'Could not load recovery settings.',
    errSave: 'Could not save recovery settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}.`,
    toastSaved: 'Recovery settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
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
    { id: 'ward_restoration_delay_seconds', i18n: 'r_wardDelay', group: 'ward', mode: 'Delay', min: 10, max: 300, base: 100 },
    { id: 'energy_shield_recharge_delay_seconds', i18n: 'r_esDelay', group: 'es', mode: 'Delay', min: 10, max: 300, base: 100 },
    { id: 'energy_shield_recharge_per_minute', i18n: 'r_esRecharge', group: 'es', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'leech_max_per_instance', i18n: 'r_leechInst', group: 'leech', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'leech_max_per_second', i18n: 'r_leechSec', group: 'leech', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'recoup_rate_per_second', i18n: 'r_recoupRate', group: 'recoup', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'mana_recoup_total', i18n: 'r_manaRecoup', group: 'recoup', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'petrified_blood_deferred_loss', i18n: 'r_pbDeferred', group: 'recoup', mode: 'P', min: 50, max: 150, base: 100 },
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
    for (const r of ROWS) f['v:' + r.id] = '';
    return f;
  }

  let savedFlat = makeDefaultFlat();
  let draftFlat = makeDefaultFlat();
  let fieldErrors = {};

  let ui = null;
  const paramRows = new Map();
  const groupCards = {};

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
      if (!parsed.ok) errs[k] = t.errInt(r.min, r.max);
      else if (parsed.value !== null && parsed.value !== 100) values[r.id] = parsed.value;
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
    studioNav.register(VIEW_KEY, {
      save, discard,
      snapshots: () => bsAdmin.formulaSnapshots(VIEW_KEY, ROWS, rt(), savedFlat, draftFlat)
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

    updateGroupCounts();
    updateStatus();
    updatePreview();
    renderAllTable();
  }

  function updateGroupCounts() {
    const cnt = grp => ROWS.filter(r => r.group === grp && Boolean(draftFlat['v:' + r.id]?.trim())).length;
    groupCards.ward?.setEditCount(cnt('ward'));
    groupCards.es?.setEditCount(cnt('es'));
    groupCards.leech?.setEditCount(cnt('leech'));
    groupCards.recoup?.setEditCount(cnt('recoup'));
  }

  function updateStatus() {
    const t = rt();
    const check = validateFlat(draftFlat, false);
    const hasEdits = Object.keys(check.payload.values).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    if (ui) {
      ui.hdr.setStatus(!draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle), isAct ? 'ok' : '');
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: check.ok, saving });
      ui.loadErr.set(t.errLoad, loadFailed, 'danger');
    }
  }

  function updatePreview() {
    if (!ui) return;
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

    const instVal = r2(100 * lInstPct / 100);
    const secVal = r2(200 * lSecPct / 100);
    const hitsToCap = instVal > 0 ? r2(secVal / instVal) : 0;

    ui.live.setMetric('ward', t.prevWardLine(wardPct, r2(2 * wardPct / 100)), {
      tone: wardPct < 100 ? 'boosted' : wardPct > 100 ? 'nerfed' : '',
    });
    ui.live.setMetric('es', t.prevEsRechLine(esRechPct, r2(600 * esRechPct / 100)), {
      tone: esRechPct > 100 || esDelayPct < 100 ? 'boosted' : (esRechPct < 100 || esDelayPct > 100 ? 'nerfed' : ''),
      sub: t.prevEsDelayLine(esDelayPct, r2(2 * esDelayPct / 100)),
    });
    ui.live.setMetric('leech', t.prevLeechLine(instVal, secVal, hitsToCap), {
      tone: lInstPct !== 100 || lSecPct !== 100 ? 'boosted' : '',
    });
    ui.live.setMetric('recoup', t.prevRecoupLine(r2(50 * recRatePct / 100), r2(100 * manaRecPct / 100), r2(400 * pbPct / 100)), {
      tone: recRatePct !== 100 || manaRecPct !== 100 || pbPct !== 100 ? 'boosted' : '',
    });

    const leechComp = byId('v1408LeechCompare');
    if (leechComp) leechComp.textContent = t.leechRatioLine(instVal, secVal, hitsToCap);
  }

  function categoryLabel(group) {
    const t = rt();
    if (group === 'ward' || group === 'es') return t.catPrimary;
    if (group === 'leech') return t.catLeech;
    return t.catRecoup;
  }

  function renderAllTable() {
    const tbody = byId('v1408Rows');
    if (!tbody || !ui) return;

    const t = rt();
    const q = searchQuery.trim().toLowerCase();
    const filtered = ROWS.filter(r => {
      const cat = (r.group === 'ward' || r.group === 'es') ? 'primary' : r.group;
      if (categoryFilter !== 'all' && cat !== categoryFilter) return false;
      const raw = draftFlat['v:' + r.id]?.trim() || '';
      if (changedOnly && !raw) return false;
      if (!q) return true;
      return `${V14_RECOVERY_I18N.ru[r.i18n]} ${V14_RECOVERY_I18N.en[r.i18n]}`.toLowerCase().includes(q);
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    const editedTotal = ROWS.filter(r => Boolean(draftFlat['v:' + r.id]?.trim())).length;
    ui.allSumUi?.setCount(ROWS.length, editedTotal);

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
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'bsu-reset-btn' + (raw !== '' ? ' is-active' : '');
        rst.textContent = '↺';
        rst.disabled = saving || raw === '';
        rst.setAttribute('aria-label', t.resetFieldAria(t[r.i18n]));
        rst.onclick = () => {
          draftFlat[key] = '';
          delete fieldErrors[key];
          syncInputsFromDraft();
          syncNav();
        };
        tdAct.append(rst);
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    ui.pager.update(tablePage, totalPages, saving);
  }

  function makeFieldRow(spec) {
    const flatKey = 'v:' + spec.id;
    const inputId = 'v1408_f_' + spec.i18n;
    const rowUi = BSUI.createParamRow({
      formulaId: spec.id,
      fieldKey: flatKey,
      inputId,
      rangeId: inputId + '_rng',
      errId: inputId + '_err',
      labelId: inputId + '_lbl',
      min: spec.min,
      max: spec.max,
      step: '1',
      baseValue: 100,
      unit: '%',
      rangeText: `${spec.min}–${spec.max}%`,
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

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    root.classList.add('bsu-sheet-host');
    paramRows.clear();

    const sheet = BSUI.el('div', 'bsu-sheet');

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1408',
      titleId: 'v1408Title',
      statusId: 'v1408Status',
      descId: 'v1408CombatNote',
      onId: 'v1408On',
      onLabelId: 'v1408OnLbl',
      presetId: 'v1408Preset',
      presetLabelId: 'v1408PresetLbl',
      presets: [
        { value: 'default', optId: 'v1408PreDef' },
        { value: 'quick_start', optId: 'v1408PreQuick' },
      ],
      badges: [{ id: 'v1408ScopeBadge', className: 'bsu-scope-badge' }],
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

    const loadErr = BSUI.createNotice({
      id: 'v1408LoadErr',
      textId: 'v1408LoadErrText',
      retryId: 'v1408Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => load({ keepDraft: isDirty() }),
    });

    const live = BSUI.createLiveSummary({
      id: 'v1408PreviewBox',
      titleId: 'v1408PreviewTitle',
      baseId: 'v1408BaseBadge',
      items: [
        { key: 'ward', valueId: 'v1408PrevWard' },
        { key: 'es', valueId: 'v1408PrevEsRech', subId: 'v1408PrevEsDelay' },
        { key: 'leech', valueId: 'v1408PrevLeech' },
        { key: 'recoup', valueId: 'v1408PrevRecoup' },
      ],
    });

    const grid = BSUI.createGroupGrid('bsu-masonry');
    const colLeft = BSUI.createCardColumn();
    const colRight = BSUI.createCardColumn();

    const cWard = BSUI.createGroupCard({ id: 'v1408CardWard', titleId: 'v1408Main', descId: 'v1408WardDesc' });
    cWard.body.append(makeFieldRow(ROWS[0]));

    const cEs = BSUI.createGroupCard({ id: 'v1408CardEs', titleId: 'v1408Second', descId: 'v1408EsDesc' });
    cEs.body.append(makeFieldRow(ROWS[1]), makeFieldRow(ROWS[2]));

    const cLeech = BSUI.createGroupCard({ id: 'v1408CardLeech', titleId: 'v1408More', descId: 'v1408LeechDesc' });
    const leechComp = BSUI.el('div', 'bsu-inspector-out');
    leechComp.id = 'v1408LeechCompare';
    cLeech.body.append(makeFieldRow(ROWS[3]), makeFieldRow(ROWS[4]), leechComp);

    const cRecoup = BSUI.createGroupCard({ id: 'v1408CardRecoup', titleId: 'v1408RecoupSub', descId: 'v1408RecoupDesc' });
    cRecoup.body.append(makeFieldRow(ROWS[5]), makeFieldRow(ROWS[6]), makeFieldRow(ROWS[7]));

    groupCards.ward = cWard;
    groupCards.es = cEs;
    groupCards.leech = cLeech;
    groupCards.recoup = cRecoup;

    colLeft.append(cWard.el, cRecoup.el);
    colRight.append(cEs.el, cLeech.el);
    grid.append(colLeft, colRight);

    const tblCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = document.createElement('details');
    allDet.id = 'v1408AllDet';
    allDet.className = 'bsu-table-details';
    const allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1408AllSum',
      titleId: 'v1408AllSumTitle',
      countId: 'v1408AllCount',
    });
    const allSum = allSumUi.sumEl;

    const filterBar = BSUI.el('div', 'bsu-filter-bar');
    const catSel = document.createElement('select');
    catSel.id = 'v1408CatSel';
    for (const [val, oid] of [
      ['all', 'v1408CatAll'],
      ['primary', 'v1408CatPrimary'],
      ['leech', 'v1408CatLeech'],
      ['recoup', 'v1408CatRecoup'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      catSel.append(opt);
    }

    const searchInput = document.createElement('input');
    searchInput.id = 'v1408Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;

    const chgWrap = BSUI.el('label', 'v14-tools');
    const chgChk = document.createElement('input');
    chgChk.id = 'v1408ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = BSUI.el('span');
    chgLbl.id = 'v1408ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    filterBar.append(catSel, searchInput, chgWrap);

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1408Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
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

    const pager = BSUI.createPager({
      id: 'v1408Pager',
      prevId: 'v1408PrevBtn',
      infoId: 'v1408PageOut',
      nextId: 'v1408NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTable(); } },
      onNext: () => { tablePage++; renderAllTable(); },
    });

    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    searchInput.oninput = () => { searchQuery = searchInput.value || ''; tablePage = 1; renderAllTable(); };
    chgChk.onchange = () => { changedOnly = Boolean(chgChk.checked); tablePage = 1; renderAllTable(); };

    allDet.append(allSum, filterBar, region, pager.el);
    tblCard.append(allDet);

    sheet.append(hdr.el, loadErr.el, live.el, grid, tblCard);
    root.replaceChildren(sheet);

    ui = { hdr, loadErr, live, pager, searchInput, catSel, allSumUi };
    applyLocalization();
    syncInputsFromDraft();
  }

  function applyPreset(presetId, notify = false) {
    selectedPreset = presetId || 'default';
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (selectedPreset === 'quick_start') {
      draftFlat['v:ward_restoration_delay_seconds'] = '90';
      draftFlat['v:energy_shield_recharge_delay_seconds'] = '90';
    } else if (selectedPreset !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === selectedPreset);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values });
      }
    }
    if (ui && ui.hdr.presetSel) ui.hdr.presetSel.value = selectedPreset;
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
    if (notify) {
      const t = rt();
      emitToast(t.toastPresetApplied(selectedPreset === 'quick_start' ? t.presetQuickStart : t.presetDefault), 'info');
    }
  }

  function applyLocalization() {
    const t = rt();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    setTxt('v1408Btn', t.btn);
    if (ui) {
      ui.hdr.localize({
        title: t.title,
        desc: t.combatNote,
        enable: t.on,
        presetsTitle: t.preset,
        presetLabels: { default: t.presetDefault, quick_start: t.presetQuickStart },
      });
      if (ui.hdr.scopeBadges[0]) ui.hdr.scopeBadges[0].textContent = t.leagueScope;
      ui.loadErr.actionBtn.textContent = t.retry;
      ui.live.localize({
        baseNote: t.baseNote,
        labels: {
          ward: t.liveColWard,
          es: t.liveColEs,
          leech: t.liveColLeech,
          recoup: t.liveColRecoup,
        },
      });
      ui.pager.localize({ prev: t.prev, next: t.next });
      ui.searchInput.placeholder = t.search;
      ui.searchInput.setAttribute('aria-label', t.search);
      ui.catSel.setAttribute('aria-label', t.category);
    }

    groupCards.ward?.setHeader(t.main, t.wardDesc);
    groupCards.es?.setHeader(t.second, t.esDesc);
    groupCards.leech?.setHeader(t.more, t.leechDesc);
    groupCards.recoup?.setHeader(t.recoupSubhead, t.recoupDesc);

    ui?.allSumUi?.localize(t.allValues);
    if (!ui?.allSumUi) setTxt('v1408AllSumTitle', t.allValues);
    setTxt('v1408CatAll', t.catAll);
    setTxt('v1408CatPrimary', t.catPrimary);
    setTxt('v1408CatLeech', t.catLeech);
    setTxt('v1408CatRecoup', t.catRecoup);
    setTxt('v1408ChangedOnlyLbl', t.changedOnly);
    setTxt('v1408ThName', t.thName);
    setTxt('v1408ThCat', t.thCategory);
    setTxt('v1408ThVal', t.thValue);
    setTxt('v1408ThAct', t.thAction);

    for (const r of ROWS) {
      const rowUi = paramRows.get('v:' + r.id);
      if (rowUi) rowUi.localize({ label: t[r.i18n], rangeText: `${r.min}–${r.max}%` });
    }

    const reg = byId('v1408Region');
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
      syncInputsFromDraft(false);

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(rt().toastSaved, 'ok');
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
      emitToast(Object.values(v.errors)[0] || rt().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true);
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
