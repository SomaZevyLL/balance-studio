// Balance Studio V14-40 Shrine combinations Hub tab & v14.shrines bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses apiRequest() exclusively, never resets studioSignal.
const V14_SHRINES_I18N = {
  ru: {
    btn: 'Сочетания святилищ',
    title: 'Сочетания святилищ',
    main: 'Основной эффект',
    second: 'Дополнение',
    more: 'Секунды',
    on: 'Включить',
    preview: 'Примерить',
    retry: 'Повторить',
    addBtn: 'Добавить пару',
    removeBtn: 'Убрать',
    pickEffect: 'Выберите эффект',
    limitReached: 'Достигнут лимит 8 сочетаний. Уберите одну пару, чтобы добавить другую.',
    moduleMissing: 'Модуль святилищ сейчас не загружен — включение сочетаний недоступно.',
    conflictV13: 'В лиговых механиках включён случайный дополнительный эффект святилищ. Отключите его перед сохранением сочетаний.',
    note: 'Одно касание святилища даёт ровно одно дополнительное благословение без рекурсии.',
    emptyPairs: 'Сочетания пока не добавлены.',
    thMain: 'Основной эффект',
    thExtra: 'Дополнение',
    thSec: 'Секунды',
    thAction: 'Действие',
    pairsRegion: 'Настроенные сочетания святилищ',
    loading: 'Загрузка каталога святилищ…',
    errLoad: 'Не удалось загрузить сочетания святилищ.',
    errSave: 'Не удалось сохранить сочетания святилищ.',
    errConflict: 'Конфликт версии или активного случайного эффекта святилищ.',
    errSec: 'Введите целую длительность от 1 до 45 секунд.',
    errSame: 'Основной и дополнительный эффекты должны различаться.',
    savedToast: 'Сочетания святилищ сохранены.',
    previewTitle: 'Предпросмотр сочетаний',
    previewOff: 'Раздел выключен: действуют стандартные святилища.',
    previewEmpty: 'Пары эффектов не настроены.',
    resetAria: 'Вернуть базовые секунды',
    secUnit: 'с',
    countBadge: (n, max) => `${n} / ${max}`,
  },
  en: {
    btn: 'Shrine combinations',
    title: 'Shrine combinations',
    main: 'Main effect',
    second: 'Extra effect',
    more: 'Seconds',
    on: 'Enable',
    preview: 'Preview',
    retry: 'Retry',
    addBtn: 'Add pair',
    removeBtn: 'Remove',
    pickEffect: 'Select an effect',
    limitReached: 'Maximum of 8 combinations reached. Remove one pair to add another.',
    moduleMissing: 'The Shrines module is not loaded — enabling combinations is unavailable.',
    conflictV13: 'Random extra shrine effects are active in League Mechanics. Disable them before saving combinations.',
    note: 'One shrine contact grants exactly one extra blessing without recursion.',
    emptyPairs: 'No combinations added yet.',
    thMain: 'Main effect',
    thExtra: 'Extra effect',
    thSec: 'Seconds',
    thAction: 'Action',
    pairsRegion: 'Configured shrine combinations',
    loading: 'Loading shrine catalog…',
    errLoad: 'Could not load shrine combinations.',
    errSave: 'Could not save shrine combinations.',
    errConflict: 'Version conflict or active random extra shrine effect.',
    errSec: 'Enter a whole duration from 1 to 45 seconds.',
    errSame: 'Main and extra effects must be different.',
    savedToast: 'Shrine combinations saved.',
    previewTitle: 'Combinations preview',
    previewOff: 'Section disabled: standard shrines apply.',
    previewEmpty: 'No effect pairs configured.',
    resetAria: 'Reset to base seconds',
    secUnit: 's',
    countBadge: (n, max) => `${n} / ${max}`,
  }
};

const v14Shrines = (() => {
  const DOMAIN = 'v14.shrines';
  const ORIGIN = 'v14-shrines';
  const API_URL = '/api/v14/shrines';
  const MAX_PAIRS = 8;

  const req = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let loading = false;
  let loadError = false;
  let saving = false;
  let version = 0;
  let meta = { effects: [], available: true, conflictV13: false };
  let saved = { enabled: false, pairs: [] };
  let draft = { enabled: false, pairs: [] };
  let selSource = '';
  let selBonus = '';
  let rawSeconds = '15';
  let previewOpen = false;
  let detailsOpen = false;
  let activeHost = null;
  let activeTokenCheck = null;

  function cloneCfg(c) {
    const raw = Array.isArray(c?.pairs) ? c.pairs : [];
    const seen = new Set();
    const pairs = [];
    for (const p of raw) {
      const s = String(p?.source || '').trim();
      const b = String(p?.bonus || '').trim();
      if (!s || !b || s === b || seen.has(s) || pairs.length >= MAX_PAIRS) continue;
      seen.add(s);
      const sec = Number.isInteger(Number(p?.seconds)) ? Math.min(45, Math.max(1, Number(p.seconds))) : 15;
      pairs.push({ source: s, bonus: b, seconds: sec });
    }
    pairs.sort((x, y) => x.source.localeCompare(y.source));
    return { enabled: Boolean(c?.enabled), pairs };
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function tt() { return V14_SHRINES_I18N[curLang()] || V14_SHRINES_I18N.ru; }

  function effectTitle(id) {
    const found = (meta?.effects || []).find(e => e.id === id);
    return found?.title || id;
  }

  function baseSecondsFor(id) {
    const found = (meta?.effects || []).find(e => e.id === id);
    return Number.isInteger(Number(found?.seconds)) ? Math.min(45, Math.max(1, Number(found.seconds))) : 15;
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

  function validateSec(raw) {
    const trimmed = String(raw ?? '').trim();
    if (!/^\d+$/.test(trimmed)) return { ok: false, value: null };
    const n = Number(trimmed);
    if (!Number.isInteger(n) || n < 1 || n > 45) return { ok: false, value: null };
    return { ok: true, value: n };
  }

  function computeDirtyCount() {
    if (!loaded) return 0;
    let d = 0;
    if (Boolean(saved.enabled) !== Boolean(draft.enabled)) d++;
    const a = saved.pairs.map(p => `${p.source}:${p.bonus}:${p.seconds}`).sort().join('|');
    const b = draft.pairs.map(p => `${p.source}:${p.bonus}:${p.seconds}`).sort().join('|');
    if (a !== b) d++;
    return d;
  }

  function computeActiveCount() {
    if (!loaded || !draft.enabled) return 0;
    return draft.pairs.length;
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
      const res = await apiRequest(`${API_URL}?lang=${encodeURIComponent(curLang())}`, sig ? { cache: 'no-store', signal: sig } : { cache: 'no-store' });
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
    saving = true;
    if (activeHost && activeHost.isConnected) paint(activeHost);
    try {
      const headers = { 'Content-Type': 'application/json' };
      if (opts.skipRevision) headers['X-BS-Skip-Revision'] = '1';
      const payload = { enabled: Boolean(draft.enabled), pairs: draft.pairs };
      const res = await apiRequest(API_URL, {
        method: 'POST',
        headers,
        body: JSON.stringify({ version, config: payload })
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
    notify('discarded');
    if (activeHost && activeHost.isConnected) paint(activeHost);
    return true;
  }

  function resetDraftToDefault() {
    draft = { enabled: false, pairs: [] };
    notify('draft');
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function buildOptionList(sel, list, currentVal, blockedId, usedSourceIds, isSource) {
    const t = tt();
    const opts = [];
    const ph = document.createElement('option');
    ph.value = '';
    ph.textContent = t.pickEffect;
    opts.push(ph);
    for (const item of list) {
      const opt = document.createElement('option');
      opt.value = item.id;
      opt.textContent = item.title || item.id;
      opt.disabled = item.id === blockedId || (isSource && usedSourceIds.has(item.id));
      opt.selected = item.id === currentVal && !opt.disabled;
      opts.push(opt);
    }
    sel.replaceChildren(...opts);
    if (currentVal && currentVal !== blockedId && (!isSource || !usedSourceIds.has(currentVal))) {
      sel.value = currentVal;
    } else {
      sel.value = '';
    }
  }

  function updatePreview() {
    if (!activeHost) return;
    const box = activeHost.querySelector('#v1440PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;
    const t = tt();
    const out = box.querySelector('#v1440PreviewOut');
    if (!out) return;
    const lines = [];
    if (!draft.enabled) lines.push(t.previewOff);
    else if (draft.pairs.length === 0) lines.push(t.previewEmpty);
    else {
      for (const p of draft.pairs) {
        lines.push(`${effectTitle(p.source)} + ${effectTitle(p.bonus)} (${p.seconds} ${t.secUnit})`);
      }
    }
    out.replaceChildren(...lines.map(txt => {
      const div = document.createElement('div');
      div.textContent = txt;
      return div;
    }));
  }

  function paint(host) {
    if (!host) return;
    const t = tt();
    const effects = Array.isArray(meta?.effects) ? meta.effects : [];
    const usedSources = new Set(draft.pairs.map(p => p.source));
    const secChk = validateSec(rawSeconds);
    host.replaceChildren();

    const card = document.createElement('div');
    card.className = 'v14-card';
    card.id = 'v1440';
    card.setAttribute('aria-labelledby', 'v1440Title');

    const titleEl = document.createElement('h2');
    titleEl.id = 'v1440Title';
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
      const ew = document.createElement('div');
      ew.className = 'v14-tools';
      const msg = document.createElement('span'); msg.textContent = t.errLoad;
      const retry = document.createElement('button');
      retry.type = 'button'; retry.className = 'btn-sm'; retry.textContent = t.retry;
      retry.onclick = () => ensureLoaded(true);
      ew.append(msg, retry);
      card.append(ew);
      host.append(card);
      return;
    }

    if (meta?.available === false) {
      const warn = document.createElement('p');
      warn.className = 'badge danger';
      warn.textContent = t.moduleMissing;
      card.append(warn);
    }
    if (meta?.conflictV13) {
      const warn = document.createElement('p');
      warn.className = 'badge danger';
      warn.textContent = t.conflictV13;
      card.append(warn);
    }

    const tools = document.createElement('div');
    tools.className = 'v14-tools';
    const onLbl = document.createElement('label');
    const onInp = document.createElement('input');
    onInp.id = 'v1440On'; onInp.type = 'checkbox';
    onInp.checked = Boolean(draft.enabled);
    onInp.disabled = saving || meta?.available === false || Boolean(meta?.conflictV13);
    onInp.onchange = () => { draft.enabled = onInp.checked; updatePreview(); notify('draft'); };
    onLbl.append(onInp, document.createTextNode(' ' + t.on));

    const cBadge = document.createElement('span');
    cBadge.className = 'badge';
    cBadge.textContent = t.countBadge(draft.pairs.length, MAX_PAIRS);

    const prevBtn = document.createElement('button');
    prevBtn.type = 'button'; prevBtn.id = 'v1440PreviewBtn'; prevBtn.className = 'btn-sm';
    prevBtn.textContent = t.preview;
    prevBtn.onclick = () => { previewOpen = !previewOpen; updatePreview(); };
    tools.append(onLbl, cBadge, prevBtn);
    card.append(tools);

    const pBox = document.createElement('div');
    pBox.id = 'v1440PreviewBox'; pBox.className = 'v14-card'; pBox.hidden = !previewOpen;
    const pTitle = document.createElement('strong'); pTitle.textContent = t.previewTitle;
    const pOut = document.createElement('div'); pOut.id = 'v1440PreviewOut';
    pBox.append(pTitle, pOut);
    card.append(pBox);

    const row = document.createElement('div');
    row.className = 'v14-row';
    row.style.marginTop = '12px';

    const srcWrap = document.createElement('label');
    srcWrap.setAttribute('for', 'v1440SourceSel');
    const mainLbl = document.createElement('span'); mainLbl.id = 'v1440Main'; mainLbl.textContent = t.main;
    const srcSel = document.createElement('select'); srcSel.id = 'v1440SourceSel';
    srcSel.disabled = saving || draft.pairs.length >= MAX_PAIRS;
    srcWrap.append(mainLbl, srcSel);

    const bonWrap = document.createElement('label');
    bonWrap.setAttribute('for', 'v1440BonusSel');
    const secLbl = document.createElement('span'); secLbl.id = 'v1440Second'; secLbl.textContent = t.second;
    const bonSel = document.createElement('select'); bonSel.id = 'v1440BonusSel';
    bonSel.disabled = saving || draft.pairs.length >= MAX_PAIRS;
    bonWrap.append(secLbl, bonSel);

    const syncSelectors = () => {
      buildOptionList(srcSel, effects, selSource, selBonus, usedSources, true);
      buildOptionList(bonSel, effects, selBonus, selSource, usedSources, false);
      selSource = srcSel.value;
      selBonus = bonSel.value;
      if (addBtn) addBtn.disabled = saving || draft.pairs.length >= MAX_PAIRS || !selSource || !selBonus || selSource === selBonus;
    };
    srcSel.onchange = () => {
      selSource = srcSel.value;
      if (selSource) rawSeconds = String(baseSecondsFor(selSource));
      syncSelectors();
      if (secIn) secIn.value = rawSeconds;
      if (secRange && validateSec(rawSeconds).ok) secRange.value = rawSeconds;
    };
    bonSel.onchange = () => { selBonus = bonSel.value; syncSelectors(); };

    const addWrap = document.createElement('div');
    addWrap.style.display = 'flex';
    addWrap.style.alignItems = 'flex-end';
    const addBtn = document.createElement('button');
    addBtn.type = 'button'; addBtn.id = 'v1440AddBtn'; addBtn.className = 'btn-sm primary';
    addBtn.textContent = t.addBtn;
    addBtn.onclick = () => {
      if (draft.pairs.length >= MAX_PAIRS) { emitToast(t.limitReached, 'err'); return; }
      if (!selSource || !selBonus || selSource === selBonus) { emitToast(t.errSame, 'err'); return; }
      const sc = validateSec(rawSeconds);
      if (!sc.ok) { emitToast(t.errSec, 'err'); return; }
      draft.pairs.push({ source: selSource, bonus: selBonus, seconds: sc.value });
      draft.pairs.sort((a, b) => a.source.localeCompare(b.source));
      selSource = ''; selBonus = '';
      notify('draft');
      paint(host);
    };
    addWrap.append(addBtn);

    row.append(srcWrap, bonWrap, addWrap);
    card.append(row);

    const det = document.createElement('details');
    det.id = 'v1440MoreDet';
    det.open = Boolean(detailsOpen);
    det.ontoggle = () => { detailsOpen = det.open; };
    const sum = document.createElement('summary');
    sum.id = 'v1440More';
    sum.textContent = t.more;

    const secTools = document.createElement('div');
    secTools.className = 'v14-tools';
    secTools.style.marginTop = '8px';
    const secRange = document.createElement('input');
    secRange.type = 'range'; secRange.id = 'v1440SecRange'; secRange.min = '1'; secRange.max = '45'; secRange.step = '1';
    secRange.value = secChk.ok ? String(secChk.value) : '15';
    const secIn = document.createElement('input');
    secIn.type = 'number'; secIn.id = 'v1440SecVal'; secIn.min = '1'; secIn.max = '45'; secIn.step = '1';
    secIn.value = rawSeconds; secIn.setAttribute('aria-label', t.more);
    secIn.setAttribute('aria-invalid', String(!secChk.ok));
    const secResetWrap = document.createElement('span');
    const secReset = document.createElement('button');
    secReset.type = 'button'; secReset.className = 'btn-sm'; secReset.textContent = '↺';
    secReset.setAttribute('aria-label', t.resetAria);
    secReset.onclick = () => {
      const base = selSource ? baseSecondsFor(selSource) : 15;
      rawSeconds = String(base); secIn.value = rawSeconds; secRange.value = rawSeconds;
      secErr.hidden = true; secIn.setAttribute('aria-invalid', 'false');
    };
    secResetWrap.append(secReset);
    const secErr = document.createElement('small');
    secErr.id = 'v1440SecErr'; secErr.setAttribute('role', 'alert'); secErr.style.color = 'var(--danger)';
    secErr.hidden = secChk.ok; secErr.textContent = secChk.ok ? '' : t.errSec;
    secRange.oninput = () => { rawSeconds = String(secRange.value); secIn.value = rawSeconds; secErr.hidden = true; secIn.setAttribute('aria-invalid', 'false'); };
    secIn.oninput = () => {
      rawSeconds = String(secIn.value);
      const v = validateSec(rawSeconds);
      if (v.ok) secRange.value = String(v.value);
      secErr.hidden = v.ok; secErr.textContent = v.ok ? '' : t.errSec;
      secIn.setAttribute('aria-invalid', String(!v.ok));
    };
    secTools.append(secRange, secIn, secResetWrap);

    const reg = document.createElement('div');
    reg.setAttribute('role', 'region'); reg.setAttribute('aria-label', t.pairsRegion); reg.tabIndex = 0;
    const tbl = document.createElement('table');
    const thead = document.createElement('thead');
    const hTr = document.createElement('tr');
    for (const hTxt of [t.thMain, t.thExtra, t.thSec, t.thAction]) {
      const th = document.createElement('th'); th.scope = 'col'; th.textContent = hTxt; hTr.append(th);
    }
    thead.append(hTr);
    const tbody = document.createElement('tbody'); tbody.id = 'v1440Rows';
    if (draft.pairs.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td'); td.colSpan = 4; td.className = 'muted'; td.textContent = t.emptyPairs;
      tr.append(td); tbody.append(tr);
    } else {
      for (const pair of draft.pairs) {
        const tr = document.createElement('tr');
        const tdS = document.createElement('td'); tdS.textContent = effectTitle(pair.source);
        const tdB = document.createElement('td'); tdB.textContent = effectTitle(pair.bonus);
        const tdT = document.createElement('td'); tdT.textContent = String(pair.seconds);
        const tdA = document.createElement('td');
        const rm = document.createElement('button');
        rm.type = 'button'; rm.className = 'btn-sm danger'; rm.textContent = t.removeBtn; rm.disabled = saving;
        rm.onclick = () => {
          draft.pairs = draft.pairs.filter(p => p.source !== pair.source);
          notify('draft');
          paint(host);
        };
        tdA.append(rm);
        tr.append(tdS, tdB, tdT, tdA);
        tbody.append(tr);
      }
    }
    tbl.append(thead, tbody);
    reg.append(tbl);
    det.append(sum, secTools, secErr, reg);
    card.append(det);

    const noteP = document.createElement('p');
    noteP.className = 'muted';
    noteP.textContent = t.note;
    card.append(noteP);

    host.append(card);
    syncSelectors();
    updatePreview();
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
    setEnabled: on => { draft.enabled = Boolean(on); notify('draft'); },
    addPair: (source, bonus, seconds = 15) => {
      if (!source || !bonus || source === bonus || draft.pairs.length >= MAX_PAIRS) return false;
      if (draft.pairs.some(p => p.source === source)) return false;
      draft.pairs.push({ source, bonus, seconds: Math.min(45, Math.max(1, Number(seconds) || 15)) });
      notify('draft');
      return true;
    },
  };
})();

if (typeof window !== 'undefined') window.v14Shrines = v14Shrines;
