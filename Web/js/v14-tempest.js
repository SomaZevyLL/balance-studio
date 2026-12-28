// Balance Studio V14-19 Map Tempests Hub card & v14.tempest bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses apiRequest() exclusively, never resets studioSignal.
const V14_TEMPEST_I18N = {
  ru: {
    btn: 'Бури',
    title: 'Бури',
    main: 'Сияющая буря',
    second: 'Храмовые бури',
    more: 'Относительный вес',
    on: 'Включить',
    preview: 'Примерить',
    retry: 'Повторить',
    radiantEnable: 'Выбрать Сияющую бурю',
    radiantNote: 'Сияющая буря имеет приоритет и несовместима с ненулевыми весами храмовых бурь. При включении обычные веса блокируются и сбрасываются.',
    templeNote: 'Храмовые бури выбираются случайно пропорционально их относительному весу (0–1000) только в совместимых областях.',
    weightsExplain: 'Число означает относительную долю среди всех храмовых бурь с положительным весом. Пропуск или 0 не добавляют вес.',
    conflictNote: 'Обнаружен конфликт с пользовательским свойством карты в лигах. Удалите дубль перед сохранением.',
    nonAtlasOff: 'Для карт вне Атласа действует общий флаг в шапке раздела лиг (сейчас выключен).',
    nonAtlasOn: 'Включён общий флаг карт вне Атласа — буря применяется и на них.',
    resetFieldAria: lbl => `Сбросить вес: ${lbl}`,
    weightPh: '0',
    thStorm: 'Буря',
    thWeight: 'Вес',
    thShare: 'Доля',
    tableRegion: 'Доли храмовых бурь',
    loading: 'Загрузка настроек бурь…',
    errLoad: 'Не удалось загрузить настройки бурь.',
    errSave: 'Не удалось сохранить настройки бурь.',
    errConflict: 'Конфликт версии или дублирующего свойства карты. Обновите данные и проверьте раздел своих свойств карт.',
    errWeight: 'Введите целое число от 0 до 1000 или оставьте пустым.',
    errRadiantMix: 'Сияющую бурю нельзя совмещать с ненулевыми весами храмовых бурь.',
    savedToast: 'Настройки бурь сохранены.',
    previewTitle: 'Предпросмотр выбора бури для новой карты',
    previewOff: 'Бури отключены — действуют штатные правила области.',
    previewRadiant: 'Активна Сияющая буря (приоритет над храмовыми бурями).',
    previewNone: 'Веса всех храмовых бурь равны 0 — буря не добавляется.',
    previewTemple: parts => `Храмовые бури по весам: ${parts}`,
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
    main: 'Radiant storm',
    second: 'Temple storms',
    more: 'Relative weight',
    on: 'Enable',
    preview: 'Preview',
    retry: 'Retry',
    radiantEnable: 'Enable Radiant storm',
    radiantNote: 'Radiant storm takes precedence and cannot be combined with non-zero temple storm weights. Enabling it locks and clears temple weights.',
    templeNote: 'Temple storms roll proportionally to their relative weights (0–1000) only in compatible areas where the storm selector reads them.',
    weightsExplain: 'Each number is a relative weight among temple storms with positive values. Blank or 0 adds no weight.',
    conflictNote: 'A conflicting custom map stat is active in League Mechanics. Remove the duplicate before saving.',
    nonAtlasOff: 'Non-Atlas maps follow the shared League Mechanics toggle (currently off).',
    nonAtlasOn: 'Shared non-Atlas map toggle is on — tempests apply outside the Atlas as well.',
    resetFieldAria: lbl => `Reset weight: ${lbl}`,
    weightPh: '0',
    thStorm: 'Storm',
    thWeight: 'Weight',
    thShare: 'Share',
    tableRegion: 'Temple storm shares',
    loading: 'Loading tempest settings…',
    errLoad: 'Could not load tempest settings.',
    errSave: 'Could not save tempest settings.',
    errConflict: 'Version conflict or duplicate custom map stat. Refresh and check Custom Map Stats.',
    errWeight: 'Enter a whole number from 0 to 1000, or leave blank.',
    errRadiantMix: 'Radiant storm cannot be combined with non-zero temple storm weights.',
    savedToast: 'Tempest settings saved.',
    previewTitle: 'New map storm preview',
    previewOff: 'Tempests are disabled — default area rules apply.',
    previewRadiant: 'Radiant storm is active (takes precedence over temple storms).',
    previewNone: 'All temple storm weights are 0 — no storm weight is added.',
    previewTemple: parts => `Weighted temple storms: ${parts}`,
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
  let previewOpen = false;
  let detailsOpen = false;
  let activeHost = null;
  let activeTokenCheck = null;

  function makeDefaultConfig() {
    return { enabled: false, radiant: false, weights: {} };
  }

  function cloneConfig(c) {
    const src = c || makeDefaultConfig();
    const weights = {};
    if (src.weights && typeof src.weights === 'object' && !src.radiant) {
      for (const [k, v] of Object.entries(src.weights)) {
        if (SPEC_BY_KEY.has(k) && Number.isInteger(Number(v)) && Number(v) > 0) {
          weights[k] = Number(v);
        }
      }
    }
    return {
      enabled: Boolean(src.enabled),
      radiant: Boolean(src.radiant),
      weights,
    };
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

  function tt() {
    return V14_TEMPEST_I18N[curLang()] || V14_TEMPEST_I18N.ru;
  }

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
        if (!/^-?\d+$/.test(rawStr)) {
          errs[r.key] = t.errWeight;
          continue;
        }
        const iv = Number(rawStr);
        if (!Number.isInteger(iv) || iv < 0 || iv > 1000) {
          errs[r.key] = t.errWeight;
          continue;
        }
        if (iv > 0) cleanWeights[r.key] = iv;
      }
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(draft.enabled),
        radiant: Boolean(draft.radiant),
        weights: draft.radiant ? {} : cleanWeights,
      }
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
      const normDv = dv === '0' ? '' : dv;
      if (sv !== normDv) diffs++;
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

  function updateSharesAndPreview() {
    if (!activeHost) return;
    const t = tt();
    const total = draft.radiant
      ? 0
      : ROWS.reduce((acc, r) => acc + Math.max(0, Number(draft.weights[r.key]) || 0), 0);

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

    const box = activeHost.querySelector('#v1419PreviewBox');
    if (box) {
      box.hidden = !previewOpen;
      const out = box.querySelector('#v1419PreviewOut');
      if (out) {
        if (!draft.enabled) {
          out.textContent = t.previewOff;
        } else if (draft.radiant) {
          out.textContent = t.previewRadiant;
        } else if (total <= 0) {
          out.textContent = t.previewNone;
        } else {
          const parts = ROWS
            .filter(r => (draft.weights[r.key] || 0) > 0)
            .map(r => {
              const w = draft.weights[r.key];
              const pct = ((w / total) * 100).toFixed(1).replace(/\.0$/, '');
              return `${t[r.i18n]} ${pct}%`;
            })
            .join(', ');
          out.textContent = t.previewTemple(parts);
        }
      }
    }
  }

  function buildWeightField(spec) {
    const t = tt();
    const labelText = t[spec.i18n] || spec.key;
    const inputId = 'v1419_w_' + spec.i18n;
    const errId = inputId + '_err';
    const rawStr = draft.radiant ? '' : (rawInputs[spec.key] !== undefined ? rawInputs[spec.key] : '');
    const errText = draft.radiant ? '' : (fieldErrors[spec.key] || '');
    const isModified = !draft.radiant && rawStr !== '' && Number(rawStr) > 0;
    const metaRow = (meta?.rows || []).find(x => x.key === spec.key);

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.textContent = labelText;
    head.append(nameEl);
    if (metaRow?.conflict) {
      const cBadge = document.createElement('span');
      cBadge.className = 'badge danger';
      cBadge.textContent = '409';
      head.append(cBadge);
    }

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = '0';
    num.max = '1000';
    num.step = '1';
    num.placeholder = t.weightPh;
    num.value = rawStr;
    num.disabled = saving || Boolean(draft.radiant);
    num.setAttribute('aria-label', labelText);
    if (errText) {
      num.setAttribute('aria-invalid', 'true');
      num.setAttribute('aria-describedby', errId);
    }

    const resetSpan = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = !isModified;
    resetBtn.disabled = saving || Boolean(draft.radiant);
    resetBtn.setAttribute('aria-label', t.resetFieldAria(labelText));
    resetSpan.append(resetBtn);

    const errEl = document.createElement('small');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.textContent = errText;
    errEl.hidden = !errText;

    const applyRaw = valStr => {
      rawInputs[spec.key] = valStr;
      const trimmed = valStr.trim();
      if (trimmed === '' || trimmed === '0') {
        delete draft.weights[spec.key];
        resetBtn.hidden = true;
      } else {
        const iv = Number(trimmed);
        if (Number.isInteger(iv) && iv > 0) {
          draft.weights[spec.key] = iv;
          resetBtn.hidden = false;
        } else {
          resetBtn.hidden = false;
        }
      }
      const res = validateDraft(false);
      const nextErr = res.errors[spec.key] || '';
      fieldErrors[spec.key] = nextErr;
      errEl.textContent = nextErr;
      errEl.hidden = !nextErr;
      if (nextErr) {
        num.setAttribute('aria-invalid', 'true');
        num.setAttribute('aria-describedby', errId);
      } else {
        num.removeAttribute('aria-invalid');
        num.removeAttribute('aria-describedby');
      }
      updateSharesAndPreview();
      notify('draft');
    };

    num.oninput = () => applyRaw(num.value);
    resetBtn.onclick = () => {
      num.value = '';
      applyRaw('');
    };

    controls.append(num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function paint(host) {
    if (!host) return;
    const t = tt();
    host.replaceChildren();

    const card = document.createElement('div');
    card.className = 'v14-card';
    card.id = 'v1419';
    card.setAttribute('aria-labelledby', 'v1419Title');

    const titleEl = document.createElement('h2');
    titleEl.id = 'v1419Title';
    titleEl.tabIndex = -1;
    titleEl.textContent = t.title;
    card.append(titleEl);

    if (loading && !loaded) {
      const p = document.createElement('p');
      p.className = 'muted';
      p.textContent = t.loading;
      card.append(p);
      host.append(card);
      return;
    }

    if (loadError && !loaded) {
      const errWrap = document.createElement('div');
      errWrap.className = 'v14-tools';
      const msg = document.createElement('span');
      msg.textContent = t.errLoad;
      const retryBtn = document.createElement('button');
      retryBtn.type = 'button';
      retryBtn.className = 'btn-sm';
      retryBtn.textContent = t.retry;
      retryBtn.onclick = () => ensureLoaded(true);
      errWrap.append(msg, retryBtn);
      card.append(errWrap);
      host.append(card);
      return;
    }

    const nonAtlasHint = document.createElement('p');
    nonAtlasHint.className = 'muted';
    nonAtlasHint.textContent = meta?.applyToNonAtlasMaps ? t.nonAtlasOn : t.nonAtlasOff;
    card.append(nonAtlasHint);

    if (meta?.radiantConflict || (meta?.rows || []).some(r => r.conflict)) {
      const warn = document.createElement('p');
      warn.id = 'v1419ConflictWarn';
      warn.className = 'badge danger';
      warn.textContent = t.conflictNote;
      card.append(warn);
    }

    // Top tools: Enable + Preview
    const tools = document.createElement('div');
    tools.className = 'v14-tools';

    const onLbl = document.createElement('label');
    const onInp = document.createElement('input');
    onInp.id = 'v1419On';
    onInp.type = 'checkbox';
    onInp.checked = Boolean(draft.enabled);
    onInp.disabled = saving;
    onInp.onchange = () => {
      draft.enabled = Boolean(onInp.checked);
      updateSharesAndPreview();
      notify('draft');
    };
    onLbl.append(onInp, document.createTextNode(' ' + t.on));

    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.id = 'v1419PreviewBtn';
    prevBtn.className = 'btn-sm';
    prevBtn.textContent = t.preview;
    prevBtn.onclick = () => {
      previewOpen = !previewOpen;
      updateSharesAndPreview();
    };

    tools.append(onLbl, prevBtn);
    card.append(tools);

    // Preview box
    const previewBox = document.createElement('div');
    previewBox.id = 'v1419PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = !previewOpen;
    const prevTitle = document.createElement('strong');
    prevTitle.textContent = t.previewTitle;
    const prevOut = document.createElement('div');
    prevOut.id = 'v1419PreviewOut';
    previewBox.append(prevTitle, prevOut);
    card.append(previewBox);

    // Section 1: Radiant storm
    const mainHead = document.createElement('h3');
    mainHead.id = 'v1419Main';
    mainHead.textContent = t.main;
    card.append(mainHead);

    const radTools = document.createElement('div');
    radTools.className = 'v14-tools';
    const radLbl = document.createElement('label');
    const radInp = document.createElement('input');
    radInp.id = 'v1419Radiant';
    radInp.type = 'checkbox';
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
    radLbl.append(radInp, document.createTextNode(' ' + t.radiantEnable));
    radTools.append(radLbl);
    card.append(radTools);

    const radExplain = document.createElement('p');
    radExplain.id = 'v1419RadiantNote';
    radExplain.className = 'muted';
    radExplain.textContent = t.radiantNote;
    card.append(radExplain);

    // Section 2: Temple storms (7 weights, locked when radiant is enabled)
    const secHead = document.createElement('h3');
    secHead.id = 'v1419Second';
    secHead.textContent = t.second;
    card.append(secHead);

    const templeNote = document.createElement('p');
    templeNote.className = 'muted';
    templeNote.textContent = t.templeNote;
    card.append(templeNote);

    const grid = document.createElement('div');
    grid.className = 'v14-row';
    for (const r of ROWS) {
      grid.append(buildWeightField(r));
    }
    card.append(grid);

    // Details: Relative weight shares
    const det = document.createElement('details');
    det.id = 'v1419MoreDetails';
    det.open = Boolean(detailsOpen);
    det.ontoggle = () => { detailsOpen = det.open; };
    const sum = document.createElement('summary');
    sum.id = 'v1419More';
    sum.textContent = t.more;
    const explain = document.createElement('p');
    explain.className = 'muted';
    explain.textContent = t.weightsExplain;

    const reg = document.createElement('div');
    reg.setAttribute('role', 'region');
    reg.setAttribute('aria-label', t.tableRegion);
    reg.tabIndex = 0;

    const tbl = document.createElement('table');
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
    card.append(det);

    host.append(card);
    updateSharesAndPreview();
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
