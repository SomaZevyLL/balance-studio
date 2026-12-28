// Balance Studio V14-39 Mercenaries of Trarthus Hub tab & v14.mercenaries bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses apiRequest() exclusively, never resets studioSignal.
const V14_MERC_I18N = {
  ru: {
    btn: 'Наёмники Трартуса',
    title: 'Наёмники Трартуса',
    main: 'Шанс встречи',
    second: 'Спутник',
    more: 'Ставка и возврат',
    on: 'Включить',
    preview: 'Примерить',
    retry: 'Повторить',
    chanceModeDefault: 'По умолчанию',
    chanceModeCustom: 'Задать процент (0–100)',
    chanceNullHint: 'Значение «По умолчанию» сохраняет исходный шанс, а 0% полностью отключает встречи.',
    permLbl: 'Разрешить постоянного спутника',
    scopeNote: 'Действие правила постоянного спутника общее для всего сервера.',
    slotsTitle: 'Уникальные предметы в слотах (наблюдённые за сессию)',
    slotsEmpty: 'Пока ни один слот экипировки не наблюдался в этой сессии.',
    countersTitle: 'Счётчики',
    sinceLoad: 'С загрузки',
    cntEncounters: 'Встреч',
    cntWins: 'Побед',
    cntLosses: 'Поражений',
    wagerLbl: 'Ставка (W, 50–150%)',
    refundLbl: 'Возврат (D, 50–100%)',
    neutralHint: '100% = исходное',
    loading: 'Загрузка настроек наёмников…',
    errLoad: 'Не удалось загрузить настройки наёмников.',
    errSave: 'Не удалось сохранить настройки наёмников.',
    errConflict: 'Конфликт версии или формул. Обновите вкладку и повторите.',
    errChance: 'Введите целое число от 0 до 100.',
    errWager: 'Введите целое число от 50 до 150.',
    errRefund: 'Введите целое число от 50 до 100.',
    savedToast: 'Настройки наёмников сохранены.',
    previewTitle: 'Предпросмотр правил',
    previewOff: 'Раздел выключен: действуют стандартные правила дуэлей и спутника.',
    previewChanceNull: 'Шанс встречи: по умолчанию.',
    previewChanceVal: p => `Шанс встречи: ${p}%.`,
    previewPerm: on => `Постоянный спутник: ${on ? 'разрешён (весь сервер)' : 'стандартно'}.`,
    previewSlots: n => `Разрешённых уникальных слотов: ${n}.`,
    previewWager: (w, d) => `Ставка: ${w}%, возврат: ${d}%.`,
    resetAria: v => `Вернуть ${v}`,
  },
  en: {
    btn: 'Mercenaries of Trarthus',
    title: 'Mercenaries of Trarthus',
    main: 'Encounter chance',
    second: 'Companion',
    more: 'Wager and refund',
    on: 'Enable',
    preview: 'Preview',
    retry: 'Retry',
    chanceModeDefault: 'Default',
    chanceModeCustom: 'Custom percent (0–100)',
    chanceNullHint: 'Default preserves the native spawn chance, while 0% disables encounters completely.',
    permLbl: 'Allow permanent companion',
    scopeNote: 'The permanent companion rule applies server-wide across eligible leagues.',
    slotsTitle: 'Unique item slots (observed this session)',
    slotsEmpty: 'No companion equipment slots have been observed in this session yet.',
    countersTitle: 'Counters',
    sinceLoad: 'Since load',
    cntEncounters: 'Encounters',
    cntWins: 'Wins',
    cntLosses: 'Losses',
    wagerLbl: 'Wager (W, 50–150%)',
    refundLbl: 'Refund (D, 50–100%)',
    neutralHint: '100% = original',
    loading: 'Loading mercenary settings…',
    errLoad: 'Could not load mercenary settings.',
    errSave: 'Could not save mercenary settings.',
    errConflict: 'Version or formula conflict. Refresh and retry.',
    errChance: 'Enter a whole number from 0 to 100.',
    errWager: 'Enter a whole number from 50 to 150.',
    errRefund: 'Enter a whole number from 50 to 100.',
    savedToast: 'Mercenary settings saved.',
    previewTitle: 'Rules preview',
    previewOff: 'Section disabled: native duel and companion rules apply.',
    previewChanceNull: 'Encounter chance: default.',
    previewChanceVal: p => `Encounter chance: ${p}%.`,
    previewPerm: on => `Permanent companion: ${on ? 'allowed (server-wide)' : 'default'}.`,
    previewSlots: n => `Allowed unique slots: ${n}.`,
    previewWager: (w, d) => `Wager: ${w}%, refund: ${d}%.`,
    resetAria: v => `Reset to ${v}`,
  }
};

const v14Mercenaries = (() => {
  const DOMAIN = 'v14.mercenaries';
  const ORIGIN = 'v14-mercenaries';
  const API_URL = '/api/v14/mercenaries';
  const WAGER_ID = 'mercenary_wager_gold_cost';
  const REFUND_ID = 'mercenary_wager_refund_gold';

  const req = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let loading = false;
  let loadError = false;
  let saving = false;
  let version = 0;
  let meta = { slots: [], encounters: 0, wins: 0, losses: 0, companionScope: 'global' };
  let saved = makeDefault();
  let draft = makeDefault();
  let chanceCustom = false;
  let rawChance = '100';
  let rawWager = '100';
  let rawRefund = '100';
  let previewOpen = false;
  let detailsOpen = false;
  let activeHost = null;
  let activeTokenCheck = null;

  function makeDefault() {
    return { enabled: false, chance: null, permanent: false, uniqueRows: [], values: {} };
  }

  function cloneCfg(c) {
    const vals = {};
    if (c?.values && typeof c.values === 'object') {
      for (const [k, v] of Object.entries(c.values)) {
        if ((k === WAGER_ID || k === REFUND_ID) && typeof v === 'number' && v !== 100) vals[k] = v;
      }
    }
    return {
      enabled: Boolean(c?.enabled),
      chance: c?.chance === null || c?.chance === undefined ? null : Number(c.chance),
      permanent: Boolean(c?.permanent),
      uniqueRows: Array.isArray(c?.uniqueRows) ? [...c.uniqueRows].map(Number).sort((a, b) => a - b) : [],
      values: vals,
    };
  }

  function syncRaw() {
    chanceCustom = draft.chance !== null;
    rawChance = draft.chance !== null ? String(draft.chance) : '100';
    rawWager = String(draft.values[WAGER_ID] ?? 100);
    rawRefund = String(draft.values[REFUND_ID] ?? 100);
  }

  const curLang = () => (typeof lang !== 'undefined' && lang === 'en' ? 'en' : 'ru');
  const tt = () => V14_MERC_I18N[curLang()];
  const getActiveSignal = () => (typeof studioSignal === 'function' ? studioSignal('leagues') : undefined);
  const emitToast = (msg, tone) => {
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  };

  function validate() {
    const t = tt();
    const errors = {};
    let chance = null;
    if (chanceCustom) {
      const s = rawChance.trim();
      if (!/^\d+$/.test(s) || Number(s) < 0 || Number(s) > 100) errors.chance = t.errChance;
      else chance = Number(s);
    }

    const ws = rawWager.trim();
    const wOk = /^\d+$/.test(ws) && Number(ws) >= 50 && Number(ws) <= 150;
    if (!wOk) errors.wager = t.errWager;

    const ds = rawRefund.trim();
    const dOk = /^\d+$/.test(ds) && Number(ds) >= 50 && Number(ds) <= 100;
    if (!dOk) errors.refund = t.errRefund;

    const values = {};
    if (wOk && Number(ws) !== 100) values[WAGER_ID] = Number(ws);
    if (dOk && Number(ds) !== 100) values[REFUND_ID] = Number(ds);

    return {
      ok: Object.keys(errors).length === 0,
      errors,
      payload: {
        enabled: Boolean(draft.enabled),
        chance,
        permanent: Boolean(draft.permanent),
        uniqueRows: [...draft.uniqueRows].sort((a, b) => a - b),
        values,
      },
    };
  }

  function computeDirtyCount() {
    if (!loaded) return 0;
    let d = 0;
    if (Boolean(saved.enabled) !== Boolean(draft.enabled)) d++;
    const wantChance = chanceCustom ? rawChance.trim() : 'null';
    const savedChance = saved.chance === null ? 'null' : String(saved.chance);
    if (wantChance !== savedChance) d++;
    if (Boolean(saved.permanent) !== Boolean(draft.permanent)) d++;
    if (JSON.stringify(saved.uniqueRows) !== JSON.stringify([...draft.uniqueRows].sort((a, b) => a - b))) d++;
    if (String(saved.values[WAGER_ID] ?? 100) !== rawWager.trim()) d++;
    if (String(saved.values[REFUND_ID] ?? 100) !== rawRefund.trim()) d++;
    return d;
  }

  function computeActiveCount() {
    if (!loaded || !draft.enabled) return 0;
    let c = 0;
    if (chanceCustom) c++;
    if (draft.permanent) c++;
    if (draft.uniqueRows.length > 0) c++;
    if ((Number(rawWager) || 100) !== 100) c++;
    if ((Number(rawRefund) || 100) !== 100) c++;
    return c;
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
      saved = cloneCfg(res.data.config);
      if (!loaded || computeDirtyCount() === 0 || force) {
        draft = cloneCfg(res.data.config);
        syncRaw();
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
    const chk = validate();
    if (!chk.ok) {
      if (activeHost && activeHost.isConnected) paint(activeHost);
      const firstErr = Object.values(chk.errors)[0] || tt().errSave;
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
        body: JSON.stringify({ version, config: chk.payload }),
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
      saved = cloneCfg(res.data.config);
      draft = cloneCfg(res.data.config);
      syncRaw();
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
    draft = cloneCfg(saved);
    syncRaw();
    notify('discarded');
    if (activeHost && activeHost.isConnected) paint(activeHost);
    return true;
  }

  function resetDraftToDefault() {
    draft = makeDefault();
    syncRaw();
    notify('draft');
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function paint(host) {
    if (!host) return;
    const t = tt();
    host.replaceChildren();

    const card = document.createElement('div');
    card.className = 'v14-card';
    card.id = 'v1439';
    card.setAttribute('aria-labelledby', 'v1439Title');

    const title = document.createElement('h2');
    title.id = 'v1439Title';
    title.tabIndex = -1;
    title.textContent = t.title;
    card.append(title);

    if (!loaded && loading) {
      const p = document.createElement('p');
      p.textContent = t.loading;
      card.append(p);
      host.append(card);
      return;
    }

    if (loadError) {
      const errWrap = document.createElement('div');
      errWrap.className = 'v14-tools';
      errWrap.setAttribute('role', 'alert');
      const p = document.createElement('span');
      p.textContent = t.errLoad;
      const rb = document.createElement('button');
      rb.type = 'button';
      rb.className = 'btn-sm';
      rb.textContent = t.retry;
      rb.onclick = () => ensureLoaded(true);
      errWrap.append(p, rb);
      card.append(errWrap);
      host.append(card);
      return;
    }

    const chk = validate();

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    const onLbl = document.createElement('label');
    const onCb = document.createElement('input');
    onCb.type = 'checkbox'; onCb.id = 'v1439On'; onCb.checked = Boolean(draft.enabled); onCb.disabled = saving;
    onCb.onchange = () => { draft.enabled = onCb.checked; notify('draft'); paint(host); };
    onLbl.append(onCb, ' ' + t.on);

    const tryBtn = document.createElement('button');
    tryBtn.type = 'button'; tryBtn.className = 'btn-sm'; tryBtn.id = 'v1439Try'; tryBtn.textContent = t.preview;
    tryBtn.onclick = () => { previewOpen = !previewOpen; paint(host); };
    const sinceBadge = document.createElement('span');
    sinceBadge.className = 'badge';
    sinceBadge.textContent = `${t.sinceLoad}: ${t.cntEncounters} ${meta?.encounters ?? 0} · ${t.cntWins} ${meta?.wins ?? 0} · ${t.cntLosses} ${meta?.losses ?? 0}`;
    topTools.append(onLbl, tryBtn, sinceBadge);
    card.append(topTools);

    if (previewOpen) {
      const pBox = document.createElement('div');
      pBox.className = 'v14-card';
      const pTitle = document.createElement('strong');
      pTitle.textContent = t.previewTitle;
      const pBody = document.createElement('p');
      pBody.textContent = !draft.enabled
        ? t.previewOff
        : [
            chanceCustom ? t.previewChanceVal(chk.payload.chance ?? 0) : t.previewChanceNull,
            t.previewPerm(draft.permanent),
            t.previewSlots(draft.uniqueRows.length),
            t.previewWager(rawWager.trim() || '100', rawRefund.trim() || '100'),
          ].join(' ');
      pBox.append(pTitle, pBody);
      card.append(pBox);
    }

    const row = document.createElement('div');
    row.className = 'v14-row';

    // Encounter chance (null != 0)
    const chBox = document.createElement('label');
    const mainSpan = document.createElement('span'); mainSpan.id = 'v1439Main'; mainSpan.textContent = t.main;
    const chModeSel = document.createElement('select'); chModeSel.id = 'v1439ChanceMode'; chModeSel.disabled = saving;
    const optDef = document.createElement('option'); optDef.value = 'default'; optDef.textContent = t.chanceModeDefault;
    const optCus = document.createElement('option'); optCus.value = 'custom'; optCus.textContent = t.chanceModeCustom;
    chModeSel.append(optDef, optCus);
    chModeSel.value = chanceCustom ? 'custom' : 'default';
    chModeSel.onchange = () => {
      chanceCustom = chModeSel.value === 'custom';
      draft.chance = chanceCustom ? (Number(rawChance) >= 0 && Number(rawChance) <= 100 ? Number(rawChance) : 100) : null;
      notify('draft');
      paint(host);
    };
    const chIn = document.createElement('input');
    chIn.type = 'number'; chIn.id = 'v1439ChanceVal'; chIn.min = '0'; chIn.max = '100'; chIn.step = '1';
    chIn.value = rawChance; chIn.hidden = !chanceCustom; chIn.disabled = saving;
    chIn.setAttribute('aria-label', t.main);
    chIn.setAttribute('aria-invalid', String(Boolean(chk.errors.chance)));
    const chErr = document.createElement('small');
    chErr.setAttribute('role', 'alert'); chErr.style.color = 'var(--danger)';
    chErr.hidden = !chk.errors.chance; chErr.textContent = chk.errors.chance || '';
    chIn.oninput = () => {
      rawChance = String(chIn.value);
      const v = validate();
      if (!v.errors.chance) draft.chance = v.payload.chance;
      chErr.hidden = !v.errors.chance; chErr.textContent = v.errors.chance || '';
      chIn.setAttribute('aria-invalid', String(Boolean(v.errors.chance)));
      notify('draft');
    };
    chBox.append(mainSpan, chModeSel, chIn, chErr);

    // Companion rules (permanent + global scope note)
    const compBox = document.createElement('div');
    const secSpan = document.createElement('strong'); secSpan.id = 'v1439Second'; secSpan.textContent = t.second;
    const permLbl = document.createElement('label');
    const permCb = document.createElement('input');
    permCb.type = 'checkbox'; permCb.id = 'v1439Perm'; permCb.checked = Boolean(draft.permanent); permCb.disabled = saving;
    permCb.onchange = () => { draft.permanent = permCb.checked; notify('draft'); paint(host); };
    permLbl.append(permCb, ' ' + t.permLbl);
    const scopeP = document.createElement('p'); scopeP.className = 'muted'; scopeP.textContent = t.scopeNote;
    compBox.append(secSpan, permLbl, scopeP);

    row.append(chBox, compBox);
    card.append(row);

    const chNote = document.createElement('p'); chNote.className = 'muted'; chNote.textContent = t.chanceNullHint;
    card.append(chNote);

    // Observed equipment slots
    const slotsTitle = document.createElement('strong'); slotsTitle.textContent = t.slotsTitle;
    card.append(slotsTitle);
    const slots = Array.isArray(meta?.slots) ? meta.slots : [];
    if (slots.length === 0) {
      const sp = document.createElement('p'); sp.className = 'muted'; sp.textContent = t.slotsEmpty;
      card.append(sp);
    } else {
      const slotTools = document.createElement('div'); slotTools.className = 'v14-tools';
      for (const s of slots) {
        const lbl = document.createElement('label');
        const cb = document.createElement('input');
        cb.type = 'checkbox'; cb.disabled = saving;
        cb.checked = draft.uniqueRows.includes(Number(s.row));
        cb.onchange = () => {
          const n = Number(s.row);
          if (cb.checked) {
            if (!draft.uniqueRows.includes(n) && draft.uniqueRows.length < 12) draft.uniqueRows.push(n);
          } else {
            draft.uniqueRows = draft.uniqueRows.filter(x => x !== n);
          }
          draft.uniqueRows.sort((a, b) => a - b);
          notify('draft');
        };
        lbl.append(cb, ' ' + String(s.label || `Slot #${s.row}`));
        slotTools.append(lbl);
      }
      card.append(slotTools);
    }

    // Closed details: Wager & Refund formula sliders
    const det = document.createElement('details');
    det.id = 'v1439MoreDet'; det.open = Boolean(detailsOpen);
    det.ontoggle = () => { detailsOpen = det.open; };
    const sum = document.createElement('summary'); sum.id = 'v1439More'; sum.textContent = t.more;
    const nHint = document.createElement('p'); nHint.className = 'muted'; nHint.textContent = t.neutralHint;

    const mkSlider = (id, labelTxt, min, max, rawVal, setRaw, errTxt) => {
      const wrap = document.createElement('div');
      const l = document.createElement('label'); l.setAttribute('for', id); l.textContent = labelTxt;
      const tools = document.createElement('div'); tools.className = 'v14-tools';
      const rng = document.createElement('input'); rng.type = 'range'; rng.min = String(min); rng.max = String(max); rng.step = '1';
      rng.value = String(Math.min(max, Math.max(min, Number(rawVal) || 100))); rng.disabled = saving;
      const inp = document.createElement('input'); inp.type = 'number'; inp.id = id; inp.min = String(min); inp.max = String(max); inp.step = '1';
      inp.value = rawVal; inp.disabled = saving;
      inp.setAttribute('aria-invalid', String(Boolean(errTxt)));
      const rw = document.createElement('span');
      const rb = document.createElement('button'); rb.type = 'button'; rb.className = 'btn-sm'; rb.textContent = '↺';
      rb.hidden = rawVal.trim() === '100'; rb.setAttribute('aria-label', t.resetAria('100%'));
      rb.onclick = () => { setRaw('100'); notify('draft'); paint(host); };
      rw.append(rb);
      const errEl = document.createElement('small'); errEl.setAttribute('role', 'alert'); errEl.style.color = 'var(--danger)';
      errEl.hidden = !errTxt; errEl.textContent = errTxt || '';
      rng.oninput = () => { setRaw(String(rng.value)); inp.value = String(rng.value); rb.hidden = rng.value === '100'; notify('draft'); };
      inp.oninput = () => {
        setRaw(String(inp.value));
        const v = validate();
        const curErr = id === 'v1439WagerVal' ? v.errors.wager : v.errors.refund;
        errEl.hidden = !curErr; errEl.textContent = curErr || '';
        inp.setAttribute('aria-invalid', String(Boolean(curErr)));
        if (!curErr) rng.value = String(inp.value);
        rb.hidden = String(inp.value).trim() === '100';
        notify('draft');
      };
      tools.append(rng, inp, rw);
      wrap.append(l, tools, errEl);
      return wrap;
    };

    det.append(
      sum,
      nHint,
      mkSlider('v1439WagerVal', t.wagerLbl, 50, 150, rawWager, v => { rawWager = v; }, chk.errors.wager),
      mkSlider('v1439RefundVal', t.refundLbl, 50, 100, rawRefund, v => { rawRefund = v; }, chk.errors.refund)
    );
    card.append(det);

    host.append(card);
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
    renderTab,
    ensureLoaded,
    save,
    discard,
    resetDraftToDefault,
    getState: () => ({ loaded, version, saved: cloneCfg(saved), draft: cloneCfg(draft), meta }),
    setChanceForTest: val => {
      if (val === null) { chanceCustom = false; draft.chance = null; }
      else { chanceCustom = true; draft.chance = Number(val); rawChance = String(val); }
      notify('draft');
    },
    setEnabledForTest: on => { draft.enabled = Boolean(on); notify('draft'); },
  };
})();

if (typeof window !== 'undefined') window.v14Mercenaries = v14Mercenaries;
