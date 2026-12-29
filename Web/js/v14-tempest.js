// Balance Studio V14-19 Map Tempests Hub card & v14.tempest bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_TEMPEST_I18N = {
  ru: {
    btn: 'Бури',
    title: 'Бури',
    desc: 'Выбор Сияющей бури или относительных весов храмовых бурь для новых карт.',
    main: 'Сияющая буря',
    mainDesc: 'Приоритетный режим: полностью заменяет веса храмовых бурь.',
    second: 'Храмовые бури',
    secondDesc: 'Относительные веса (0–1000) среди совместимых областей.',
    more: 'Относительный вес',
    on: 'Включить',
    retry: 'Повторить',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без весов',
    radiantEnable: 'Выбрать Сияющую бурю',
    radiantNote: 'Сияющая буря имеет приоритет и несовместима с ненулевыми весами храмовых бурь. При включении обычные веса блокируются и сбрасываются.',
    weightsExplain: 'Число означает относительную долю среди всех храмовых бурь с положительным весом. Пропуск или 0 не добавляют вес.',
    conflictNote: 'Обнаружен конфликт с пользовательским свойством карты в лигах. Удалите дубль перед сохранением.',
    nonAtlasOff: 'Для карт вне Атласа действует общий флаг в шапке раздела лиг (сейчас выключен).',
    nonAtlasOn: 'Включён общий флаг карт вне Атласа — буря применяется и на них.',
    resetFieldAria: lbl => `Сбросить вес: ${lbl}`,
    weightPh: '0',
    baseZero: 'База: 0',
    thStorm: 'Буря',
    thWeight: 'Вес',
    thShare: 'Доля',
    tableRegion: 'Доли храмовых бурь',
    loading: 'Загрузка настроек бурь…',
    errLoad: 'Не удалось загрузить настройки бурь.',
    errSave: 'Не удалось сохранить настройки бурь.',
    errConflict: 'Конфликт версии или дублирующего свойства карты. Обновите данные и проверьте раздел своих свойств карт.',
    errWeight: 'Введите целое число от 0 до 1000 или оставьте пустым.',
    savedToast: 'Настройки бурь сохранены.',
    liveTitle: 'Прогноз бури для новой карты',
    liveBaseNote: 'Сияющая буря имеет приоритет',
    colMode: 'Активный режим',
    colTotal: 'Сумма весов',
    colPreview: 'Результат выбора',
    modeOff: 'Выключено',
    modeRadiant: 'Сияющая буря',
    modeTemple: 'Храмовые бури',
    previewOff: 'Действуют штатные правила области',
    previewRadiant: 'Гарантирована Сияющая буря',
    previewNone: 'Все веса равны 0 — буря не добавляется',
    previewTemple: parts => parts,
    s_massive: 'Гиганты',
    s_tiny: 'Миниатюры',
    s_crit: 'Критические удары',
    s_replenishing: 'Пополнение',
    s_immunity: 'Невосприимчивость',
    s_corrupted: 'Осквернение',
    s_rarity: 'Редкость',
  },
  en: {
    btn: 'Tempests',
    title: 'Tempests',
    desc: 'Choose Radiant storm or relative temple storm weights for newly opened maps.',
    main: 'Radiant storm',
    mainDesc: 'Priority mode: overrides and locks all temple storm weights.',
    second: 'Temple storms',
    secondDesc: 'Relative weights (0–1000) in compatible areas.',
    more: 'Relative weight',
    on: 'Enable',
    retry: 'Retry',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with zero weight',
    radiantEnable: 'Enable Radiant storm',
    radiantNote: 'Radiant storm takes precedence and cannot be combined with non-zero temple storm weights. Enabling it locks and clears temple weights.',
    weightsExplain: 'Each number is a relative weight among temple storms with positive values. Blank or 0 adds no weight.',
    conflictNote: 'A conflicting custom map stat is active in League Mechanics. Remove the duplicate before saving.',
    nonAtlasOff: 'Non-Atlas maps follow the shared League Mechanics toggle (currently off).',
    nonAtlasOn: 'Shared non-Atlas map toggle is on — tempests apply outside the Atlas as well.',
    resetFieldAria: lbl => `Reset weight: ${lbl}`,
    weightPh: '0',
    baseZero: 'Base: 0',
    thStorm: 'Storm',
    thWeight: 'Weight',
    thShare: 'Share',
    tableRegion: 'Temple storm shares',
    loading: 'Loading tempest settings…',
    errLoad: 'Could not load tempest settings.',
    errSave: 'Could not save tempest settings.',
    errConflict: 'Version conflict or duplicate custom map stat. Refresh and check Custom Map Stats.',
    errWeight: 'Enter a whole number from 0 to 1000, or leave blank.',
    savedToast: 'Tempest settings saved.',
    liveTitle: 'New map storm forecast',
    liveBaseNote: 'Radiant storm takes precedence',
    colMode: 'Active mode',
    colTotal: 'Total weight',
    colPreview: 'Selection result',
    modeOff: 'Disabled',
    modeRadiant: 'Radiant storm',
    modeTemple: 'Temple storms',
    previewOff: 'Default area rules apply',
    previewRadiant: 'Radiant storm active',
    previewNone: 'All temple weights are 0 — no storm added',
    previewTemple: parts => parts,
    s_massive: 'Giants',
    s_tiny: 'Miniatures',
    s_crit: 'Critical strikes',
    s_replenishing: 'Replenishment',
    s_immunity: 'Immunity',
    s_corrupted: 'Corruption',
    s_rarity: 'Rarity',
  }
};

const v14Tempest = (() => {
  const DOMAIN = 'v14.tempest';
  const ORIGIN = 'v14-tempest';
  const API_URL = '/api/v14/tempest';

  const ROWS = [
    { key: 'massive_storm', i18n: 's_massive' },
    { key: 'tiny_storm', i18n: 's_tiny' },
    { key: 'crit_storm', i18n: 's_crit' },
    { key: 'replenishing_storm', i18n: 's_replenishing' },
    { key: 'status_immunity_storm', i18n: 's_immunity' },
    { key: 'corrupted_drops_storm', i18n: 's_corrupted' },
    { key: 'uber_rarity_storm', i18n: 's_rarity' },
  ];
  const SPEC_BY_KEY = new Map(ROWS.map(r => [r.key, r]));

  const req = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let loading = false;
  let loadError = false;
  let saving = false;
  let version = 0;
  let meta = { rows: [], precedence: 'radiant', radiantConflict: false, applyToNonAtlasMaps: false };
  let saved = makeDefaultConfig();
  let draft = makeDefaultConfig();
  let rawInputs = {};
  let fieldErrors = {};
  let detailsOpen = false;
  let activeHost = null;
  let activeTokenCheck = null;
  let headerRef = null;
  let liveRef = null;
  let templeCardRef = null;

  function makeDefaultConfig() {
    return { enabled: false, radiant: false, weights: {} };
  }

  function cloneConfig(c) {
    const src = c || makeDefaultConfig();
    const weights = {};
    if (src.weights && typeof src.weights === 'object' && !src.radiant) {
      for (const [k, v] of Object.entries(src.weights)) {
        if (SPEC_BY_KEY.has(k) && Number.isInteger(Number(v)) && Number(v) > 0) weights[k] = Number(v);
      }
    }
    return { enabled: Boolean(src.enabled), radiant: Boolean(src.radiant), weights };
  }

  function syncRawFromDraft() {
    rawInputs = {};
    for (const r of ROWS) {
      rawInputs[r.key] = !draft.radiant && draft.weights[r.key] > 0 ? String(draft.weights[r.key]) : '';
    }
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function tt() { return V14_TEMPEST_I18N[curLang()] || V14_TEMPEST_I18N.ru; }

  function getActiveSignal() {
    if (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted) return studioSignal;
    return undefined;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function validateDraft(commitErrors = false) {
    const t = tt();
    const errs = {};
    const cleanWeights = {};
    if (!draft.radiant) {
      for (const r of ROWS) {
        const rawStr = rawInputs[r.key] !== undefined
          ? String(rawInputs[r.key]).trim()
          : (draft.weights[r.key] > 0 ? String(draft.weights[r.key]) : '');
        if (rawStr === '') continue;
        if (!/^-?\d+$/.test(rawStr)) { errs[r.key] = t.errWeight; continue; }
        const iv = Number(rawStr);
        if (!Number.isInteger(iv) || iv < 0 || iv > 1000) { errs[r.key] = t.errWeight; continue; }
        if (iv > 0) cleanWeights[r.key] = iv;
      }
    }
    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: { enabled: Boolean(draft.enabled), radiant: Boolean(draft.radiant), weights: draft.radiant ? {} : cleanWeights },
    };
  }

  function computeDirtyCount() {
    if (!loaded) return 0;
    let diffs = 0;
    if (Boolean(saved.enabled) !== Boolean(draft.enabled)) diffs++;
    if (Boolean(saved.radiant) !== Boolean(draft.radiant)) diffs++;
    for (const r of ROWS) {
      const sv = (!saved.radiant && saved.weights[r.key] > 0) ? String(saved.weights[r.key]) : '';
      const dv = draft.radiant ? '' : (rawInputs[r.key] !== undefined ? String(rawInputs[r.key]).trim() : (draft.weights[r.key] > 0 ? String(draft.weights[r.key]) : ''));
      if (sv !== (dv === '0' ? '' : dv)) diffs++;
    }
    return diffs;
  }

  function computeActiveCount() {
    if (!loaded || !draft.enabled) return 0;
    if (draft.radiant) return 1;
    return Object.values(draft.weights).filter(v => v > 0).length;
  }

  function notify(kind = 'draft') {
    if (typeof bsSync !== 'undefined') bsSync.notify(DOMAIN, kind, ORIGIN);
    if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
  }

  async function ensureLoaded(force = false) {
    if (loaded && !force) return true;
    if (loading && !force) return loaded;
    loading = true;
    loadError = false;
    const token = req.begin();
    try {
      const sig = getActiveSignal();
      const res = await apiRequest(API_URL, sig ? { cache: 'no-store', signal: sig } : { cache: 'no-store' });
      if (!token()) return loaded;
      loading = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        loadError = true;
        if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
        return false;
      }
      version = Number(res.data.version) || 0;
      meta = res.data.meta || meta;
      saved = cloneConfig(res.data.config);
      if (!loaded || computeDirtyCount() === 0 || force) {
        draft = cloneConfig(res.data.config);
        syncRawFromDraft();
        fieldErrors = {};
      }
      loaded = true;
      notify('loaded');
      if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
      return true;
    } catch {
      if (!token()) return loaded;
      loading = false;
      loadError = true;
      if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
      return false;
    }
  }

  async function save(opts = {}) {
    if (!loaded || saving) return { ok: false, error: 'busy' };
    const check = validateDraft(true);
    if (!check.ok) {
      if (activeHost && activeHost.isConnected) paint(activeHost);
      const firstErr = Object.values(check.errors)[0] || tt().errSave;
      if (!opts.silentToast) emitToast(firstErr, 'err');
      return { ok: false, error: firstErr };
    }
    saving = true;
    if (activeHost && activeHost.isConnected) paint(activeHost);
    try {
      const headers = { 'Content-Type': 'application/json' };
      if (opts.skipRevision) headers['X-BS-Skip-Revision'] = '1';
      const res = await apiRequest(API_URL, {
        method: 'POST',
        headers,
        body: JSON.stringify({ version, config: check.payload })
      });
      saving = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const msg = res?.status === 409 ? tt().errConflict : (res?.data?.error || tt().errSave);
        if (res?.status === 409 && typeof res?.data?.version === 'number') version = res.data.version;
        if (!opts.silentToast) emitToast(msg, 'err');
        if (activeHost && activeHost.isConnected) paint(activeHost);
        return { ok: false, error: msg };
      }
      version = Number(res.data.version) || version;
      if (res.data.meta) meta = res.data.meta;
      saved = cloneConfig(res.data.config);
      draft = cloneConfig(res.data.config);
      syncRawFromDraft();
      fieldErrors = {};
      notify('saved');
      if (!opts.silentToast) emitToast(tt().savedToast, 'ok');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: true };
    } catch {
      saving = false;
      const msg = tt().errSave;
      if (!opts.silentToast) emitToast(msg, 'err');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: false, error: msg };
    }
  }

  async function discard() {
    if (!loaded) return true;
    draft = cloneConfig(saved);
    syncRawFromDraft();
    fieldErrors = {};
    notify('discarded');
    if (activeHost && activeHost.isConnected) paint(activeHost);
    return true;
  }

  function resetDraftToDefault() {
    draft = makeDefaultConfig();
    syncRawFromDraft();
    fieldErrors = {};
    notify('draft');
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function leave() {
    req.cancel();
    loading = false;
    activeHost = null;
    activeTokenCheck = null;
    headerRef = null;
    liveRef = null;
    templeCardRef = null;
  }

  function updateSharesAndSummary() {
    const t = tt();
    const total = draft.radiant
      ? 0
      : ROWS.reduce((acc, r) => acc + Math.max(0, Number(draft.weights[r.key]) || 0), 0);
    const activeWeights = draft.radiant ? 0 : Object.values(draft.weights).filter(v => v > 0).length;

    if (templeCardRef) templeCardRef.setEditCount(activeWeights);
    if (headerRef) {
      if (!draft.enabled) headerRef.setStatus(t.statusOff, '');
      else if (draft.radiant || total > 0) headerRef.setStatus(t.statusOn, 'ok');
      else headerRef.setStatus(t.statusIdle, 'warn');
      headerRef.setDirtyState({ dirty: computeDirtyCount() > 0, valid: Object.keys(fieldErrors).length === 0, saving });
    }

    if (liveRef) {
      liveRef.setMetric('mode', !draft.enabled ? t.modeOff : (draft.radiant ? t.modeRadiant : t.modeTemple), {
        tone: !draft.enabled ? '' : (draft.radiant ? 'accent' : (total > 0 ? 'ok' : '')),
      });
      liveRef.setMetric('total', draft.radiant ? '—' : String(total), {
        tone: total > 0 ? 'accent' : '',
      });
      if (!draft.enabled) {
        liveRef.setMetric('preview', t.previewOff, { tone: '' });
      } else if (draft.radiant) {
        liveRef.setMetric('preview', t.previewRadiant, { tone: 'ok' });
      } else if (total <= 0) {
        liveRef.setMetric('preview', t.previewNone, { tone: '' });
      } else {
        const parts = ROWS
          .filter(r => (draft.weights[r.key] || 0) > 0)
          .map(r => `${t[r.i18n]} ${((draft.weights[r.key] / total) * 100).toFixed(1).replace(/\.0$/, '')}%`)
          .join(', ');
        liveRef.setMetric('preview', t.previewTemple(parts), { tone: 'ok' });
      }
    }

    if (!activeHost) return;
    const tbody = activeHost.querySelector('#v1419Rows');
    if (tbody) {
      tbody.replaceChildren();
      for (const r of ROWS) {
        const w = draft.radiant ? 0 : Math.max(0, Number(draft.weights[r.key]) || 0);
        const share = total > 0 ? ((w / total) * 100).toFixed(1).replace(/\.0$/, '') + '%' : '0%';
        const tr = document.createElement('tr');
        const td1 = document.createElement('td'); td1.textContent = t[r.i18n];
        const td2 = document.createElement('td'); td2.textContent = String(w);
        const td3 = document.createElement('td'); td3.textContent = share;
        tr.append(td1, td2, td3);
        tbody.append(tr);
      }
    }
  }

  function buildWeightField(spec) {
    const t = tt();
    const labelText = t[spec.i18n] || spec.key;
    const inputId = 'v1419_w_' + spec.i18n;
    const errId = inputId + '_err';
    const metaRow = (meta?.rows || []).find(x => x.key === spec.key);
    const locked = saving || Boolean(draft.radiant);

    const row = BSUI.createParamRow({
      inputId,
      errId,
      fieldKey: spec.key,
      baseValue: 0,
      slider: false,
      min: 0,
      max: 1000,
      step: 1,
      unit: '',
      timingText: metaRow?.conflict ? '409' : undefined,
      onChange: rawStr => {
        rawInputs[spec.key] = rawStr;
        const trimmed = String(rawStr ?? '').trim();
        if (trimmed === '' || trimmed === '0') {
          delete draft.weights[spec.key];
        } else {
          const iv = Number(trimmed);
          if (Number.isInteger(iv) && iv > 0) draft.weights[spec.key] = iv;
        }
        const res = validateDraft(false);
        fieldErrors[spec.key] = res.errors[spec.key] || '';
        row.sync(rawInputs[spec.key], fieldErrors[spec.key], saving || Boolean(draft.radiant));
        updateSharesAndSummary();
        notify('draft');
      },
    });
    if (row.timingPill && metaRow?.conflict) row.timingPill.className = 'badge danger';
    row.localize({
      label: labelText,
      baseText: t.baseZero,
      rangeText: '0–1000',
      resetAria: t.resetFieldAria(labelText),
    });
    row.sync(draft.radiant ? '' : (rawInputs[spec.key] || ''), draft.radiant ? '' : (fieldErrors[spec.key] || ''), locked);
    return row.el;
  }

  function paint(host) {
    if (!host) return;
    const t = tt();
    host.replaceChildren();

    const sheet = BSUI.el('div', 'bsu-sheet');
    sheet.id = 'v1419';
    sheet.setAttribute('aria-labelledby', 'v1419Title');

    headerRef = BSUI.createEditorHeader({
      prefix: 'v1419',
      titleId: 'v1419Title',
      statusId: 'v1419Status',
      onId: 'v1419On',
      showSaveActions: false,
      onToggle: checked => {
        draft.enabled = checked;
        updateSharesAndSummary();
        notify('draft');
      },
    });
    headerRef.localize({ title: t.title, desc: t.desc, enable: t.on });
    if (headerRef.onInput) {
      headerRef.onInput.checked = Boolean(draft.enabled);
      headerRef.onInput.disabled = saving;
    }
    sheet.append(headerRef.el);

    if (loading && !loaded) {
      const n = BSUI.createNotice({ tone: 'info' });
      n.set(t.loading, true);
      sheet.append(n.el);
      host.append(sheet);
      updateSharesAndSummary();
      return;
    }

    if (loadError && !loaded) {
      const n = BSUI.createNotice({
        tone: 'danger',
        role: 'alert',
        retryId: 'v1419Retry',
        onAction: () => ensureLoaded(true),
      });
      n.set(t.errLoad, true);
      if (n.actionBtn) n.actionBtn.textContent = t.retry;
      sheet.append(n.el);
      host.append(sheet);
      updateSharesAndSummary();
      return;
    }

    const nonAtlasNotice = BSUI.createNotice({ tone: meta?.applyToNonAtlasMaps ? 'ok' : 'info' });
    nonAtlasNotice.set(meta?.applyToNonAtlasMaps ? t.nonAtlasOn : t.nonAtlasOff, true);
    sheet.append(nonAtlasNotice.el);

    if (meta?.radiantConflict || (meta?.rows || []).some(r => r.conflict)) {
      const warn = BSUI.createNotice({ id: 'v1419ConflictWarn', tone: 'danger', role: 'alert' });
      warn.set(t.conflictNote, true);
      sheet.append(warn.el);
    }

    liveRef = BSUI.createLiveSummary({
      id: 'v1419PreviewBox',
      cols: 3,
      items: [
        { key: 'mode' },
        { key: 'total' },
        { key: 'preview', valueId: 'v1419PreviewOut' },
      ],
    });
    liveRef.localize({
      title: t.liveTitle,
      baseNote: t.liveBaseNote,
      labels: {
        mode: t.colMode,
        total: t.colTotal,
        preview: t.colPreview,
      },
    });
    sheet.append(liveRef.el);

    const grid = BSUI.createGroupGrid();

    // Card 1: Radiant storm
    const radCard = BSUI.createGroupCard({ id: 'v1419RadiantCard', titleId: 'v1419Main' });
    radCard.setHeader(t.main, t.mainDesc);
    radCard.setEditCount(draft.radiant ? 1 : 0);

    const radPill = BSUI.el('label', 'bsu-toggle-pill');
    const radInp = document.createElement('input');
    radInp.id = 'v1419Radiant';
    radInp.type = 'checkbox';
    radInp.className = 'bs-toggle';
    radInp.checked = Boolean(draft.radiant);
    radInp.disabled = saving;
    radInp.onchange = () => {
      draft.radiant = Boolean(radInp.checked);
      if (draft.radiant) {
        draft.weights = {};
        fieldErrors = {};
        syncRawFromDraft();
      }
      notify('draft');
      paint(host);
    };
    radPill.append(radInp, BSUI.el('span', 'bsu-toggle-lbl', t.radiantEnable));

    const radNotice = BSUI.createNotice({ id: 'v1419RadiantNote', tone: draft.radiant ? 'warn' : 'info' });
    radNotice.set(t.radiantNote, true);
    radCard.body.append(radPill, radNotice.el);

    // Card 2: Temple storm weights
    templeCardRef = BSUI.createGroupCard({ id: 'v1419TempleCard', titleId: 'v1419Second' });
    templeCardRef.setHeader(t.second, t.secondDesc);
    for (const r of ROWS) templeCardRef.body.append(buildWeightField(r));

    grid.append(radCard.el, templeCardRef.el);
    sheet.append(grid);

    // Share breakdown table
    const tableCard = BSUI.el('div', 'bsu-table-card');
    const det = BSUI.el('details', 'bsu-table-details');
    det.id = 'v1419MoreDetails';
    det.open = Boolean(detailsOpen);
    det.ontoggle = () => { detailsOpen = det.open; };
    const sum = document.createElement('summary');
    sum.id = 'v1419More';
    sum.textContent = t.more;
    const explain = BSUI.el('p', 'bsu-group-desc', t.weightsExplain);

    const reg = BSUI.el('div', 'bsu-table-region');
    reg.setAttribute('role', 'region');
    reg.setAttribute('aria-label', t.tableRegion);
    reg.tabIndex = 0;
    const tbl = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const hTr = document.createElement('tr');
    for (const hTxt of [t.thStorm, t.thWeight, t.thShare]) {
      const th = document.createElement('th');
      th.scope = 'col';
      th.textContent = hTxt;
      hTr.append(th);
    }
    thead.append(hTr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1419Rows';
    tbl.append(thead, tbody);
    reg.append(tbl);

    det.append(sum, explain, reg);
    tableCard.append(det);
    sheet.append(tableCard);

    host.append(sheet);
    updateSharesAndSummary();
  }

  function renderTab(host, tokenCheck) {
    activeHost = host;
    activeTokenCheck = tokenCheck || null;
    if (!loaded && !loading) {
      paint(host);
      ensureLoaded(false);
    } else {
      paint(host);
    }
  }

  if (typeof bsSync !== 'undefined') {
    bsSync.register(DOMAIN, {
      view: 'leagues',
      baseline: false,
      ensureLoaded: () => ensureLoaded(false),
      isLoaded: () => loaded,
      getDraft: () => draft,
      getSaved: () => saved,
      save: opts => save(opts),
      discard: () => discard(),
      dirtyCount: () => computeDirtyCount(),
      isDirty: () => computeDirtyCount() > 0,
      countActive: () => computeActiveCount(),
      resetDraftToDefault,
    });
  }

  return {
    DOMAIN,
    ROWS,
    renderTab,
    leave,
    ensureLoaded,
    save,
    discard,
    resetDraftToDefault,
    getState: () => ({ loaded, version, saved: cloneConfig(saved), draft: cloneConfig(draft), meta }),
    setEnabled: on => { draft.enabled = Boolean(on); notify('draft'); },
    setRadiant: on => {
      draft.radiant = Boolean(on);
      if (draft.radiant) {
        draft.weights = {};
        syncRawFromDraft();
      }
      notify('draft');
    },
    setWeight: (key, val) => {
      if (!SPEC_BY_KEY.has(key) || draft.radiant) return false;
      rawInputs[key] = val === null || val === undefined || val === 0 ? '' : String(val);
      if (rawInputs[key] === '') delete draft.weights[key];
      else if (Number.isInteger(Number(rawInputs[key]))) draft.weights[key] = Number(rawInputs[key]);
      notify('draft');
      return true;
    },
  };
})();

if (typeof window !== 'undefined') window.v14Tempest = v14Tempest;
