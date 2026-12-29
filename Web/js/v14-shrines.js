// Balance Studio V14-40 Shrine combinations Hub tab & v14.shrines bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_SHRINES_I18N = {
  ru: {
    btn: 'Сочетания святилищ',
    title: 'Сочетания святилищ',
    main: 'Основной эффект',
    second: 'Дополнение',
    more: 'Длительность (1–45 с)',
    on: 'Включить',
    retry: 'Повторить',
    addBtn: 'Добавить пару',
    removeBtn: 'Убрать',
    pickEffect: 'Выберите эффект',
    limitReached: 'Достигнут лимит 8 сочетаний. Уберите одну пару, чтобы добавить другую.',
    moduleMissing: 'Модуль святилищ сейчас не загружен — включение сочетаний недоступно.',
    conflictV13: 'В лиговых механиках включён случайный дополнительный эффект святилищ. Отключите его перед сохранением сочетаний.',
    note: 'Одно касание святилища даёт ровно одно дополнительное благословение без рекурсии. Максимум 8 пар.',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без пар',
    statusUnavailable: 'Модуль не загружен',
    statusConflict: 'Конфликт правил',
    builderCard: 'Добавить сочетание',
    builderDesc: 'Выберите основное и дополнительное благословение и задайте длительность.',
    pairsCard: 'Настроенные сочетания',
    pairsDesc: 'При касании основного святилища игрок получает указанное дополнение.',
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
    liveTitle: 'Пример одного контакта',
    liveBaseNote: 'Без рекурсии · до 8 пар',
    liveColStatus: 'Состояние',
    liveColPairs: 'Настроено пар',
    liveColExample: 'Одно касание святилища',
    previewOff: 'Выключено — действуют стандартные святилища',
    previewEmpty: 'Выберите пару эффектов, чтобы увидеть пример контакта',
    previewDraft: (src, bon, sec) => `Черновик: ${src} → +${bon} (${sec} с)`,
    previewPair: (src, bon, sec) => `${src} → +${bon} (${sec} с)`,
    previewSub: 'Дополнение выдаётся один раз без цепной реакции',
    baseSec: s => `База: ${s} с`,
    resetAria: 'Вернуть базовые секунды',
    secUnit: 'с',
    countBadge: (n, max) => `${n} / ${max}`,
  },
  en: {
    btn: 'Shrine combinations',
    title: 'Shrine combinations',
    main: 'Main effect',
    second: 'Extra effect',
    more: 'Duration (1–45 s)',
    on: 'Enable',
    retry: 'Retry',
    addBtn: 'Add pair',
    removeBtn: 'Remove',
    pickEffect: 'Select an effect',
    limitReached: 'Maximum of 8 combinations reached. Remove one pair to add another.',
    moduleMissing: 'The Shrines module is not loaded — enabling combinations is unavailable.',
    conflictV13: 'Random extra shrine effects are active in League Mechanics. Disable them before saving combinations.',
    note: 'One shrine contact grants exactly one extra blessing without recursion. Up to 8 pairs.',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no pairs',
    statusUnavailable: 'Module unavailable',
    statusConflict: 'Rule conflict',
    builderCard: 'Add combination',
    builderDesc: 'Choose a primary shrine, an extra blessing, and its duration.',
    pairsCard: 'Configured combinations',
    pairsDesc: 'Touching the primary shrine also grants the paired extra blessing.',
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
    liveTitle: 'Single-contact example',
    liveBaseNote: 'No recursion · up to 8 pairs',
    liveColStatus: 'Status',
    liveColPairs: 'Configured pairs',
    liveColExample: 'One shrine contact',
    previewOff: 'Disabled — standard shrines apply',
    previewEmpty: 'Pick a pair of effects to preview a contact',
    previewDraft: (src, bon, sec) => `Draft: ${src} → +${bon} (${sec} s)`,
    previewPair: (src, bon, sec) => `${src} → +${bon} (${sec} s)`,
    previewSub: 'Extra blessing triggers once with no chaining',
    baseSec: s => `Base: ${s} s`,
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
  let loadedLang = null;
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
  let activeHost = null;
  let activeTokenCheck = null;
  let liveSummaryRef = null;
  let headerRef = null;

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

  async function ensureLoaded(force = false, opts = {}) {
    const reqLang = curLang();
    const langChanged = loaded && loadedLang !== reqLang;
    const keepDraft = Boolean(opts.keepDraft || langChanged);
    if (loaded && !force && !langChanged) return true;
    if (loading && !force && !langChanged) return loaded;
    loading = true;
    loadError = false;
    const token = req.begin();
    try {
      const sig = getActiveSignal();
      const res = await apiRequest(
        `${API_URL}?lang=${encodeURIComponent(reqLang)}`,
        sig ? { cache: 'no-store', signal: sig } : { cache: 'no-store' }
      );
      if (!token() || reqLang !== curLang()) return loaded;
      loading = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        if (!loaded) loadError = true;
        if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
        return loaded;
      }
      version = Number(res.data.version) || 0;
      meta = res.data.meta || meta;
      loadedLang = reqLang;
      saved = cloneCfg(res.data.config);
      if (!loaded || (!keepDraft && (computeDirtyCount() === 0 || force))) {
        draft = cloneCfg(res.data.config);
      }
      loaded = true;
      notify('loaded');
      if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
      return true;
    } catch {
      if (!token()) return loaded;
      loading = false;
      if (!loaded) loadError = true;
      if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
      return loaded;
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
      const res = await apiRequest(`${API_URL}?lang=${encodeURIComponent(curLang())}`, {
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
      if (res.data.meta) {
        meta = res.data.meta;
        loadedLang = curLang();
      }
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

  function leave() {
    req.cancel();
    loading = false;
    activeHost = null;
    activeTokenCheck = null;
    liveSummaryRef = null;
    headerRef = null;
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

  function syncLiveAndHeader() {
    const t = tt();
    const unavailable = meta?.available === false;
    const conflict = Boolean(meta?.conflictV13);
    if (headerRef) {
      if (unavailable) headerRef.setStatus(t.statusUnavailable, 'danger');
      else if (conflict) headerRef.setStatus(t.statusConflict, 'danger');
      else if (!draft.enabled) headerRef.setStatus(t.statusOff, '');
      else if (draft.pairs.length === 0) headerRef.setStatus(t.statusIdle, 'warn');
      else headerRef.setStatus(t.statusOn, 'ok');
      headerRef.setDirtyState({ dirty: computeDirtyCount() > 0, valid: true, saving });
      if (headerRef.scopeBadges[0]) {
        headerRef.scopeBadges[0].textContent = t.countBadge(draft.pairs.length, MAX_PAIRS);
      }
    }
    if (!liveSummaryRef) return;
    const statusText = unavailable
      ? t.statusUnavailable
      : conflict ? t.statusConflict
      : !draft.enabled ? t.statusOff
      : draft.pairs.length > 0 ? t.statusOn : t.statusIdle;
    liveSummaryRef.setMetric('status', statusText, {
      tone: (unavailable || conflict) ? 'danger' : (draft.enabled && draft.pairs.length > 0 ? 'ok' : ''),
    });
    liveSummaryRef.setMetric('pairs', t.countBadge(draft.pairs.length, MAX_PAIRS), {
      tone: draft.pairs.length > 0 ? 'accent' : '',
    });

    const secChk = validateSec(rawSeconds);
    const secVal = secChk.ok ? secChk.value : 15;
    if (selSource && selBonus && selSource !== selBonus) {
      liveSummaryRef.setMetric('example', t.previewDraft(effectTitle(selSource), effectTitle(selBonus), secVal), {
        tone: 'accent',
        sub: t.previewSub,
      });
    } else if (draft.pairs.length > 0) {
      const first = draft.pairs[0];
      liveSummaryRef.setMetric('example', t.previewPair(effectTitle(first.source), effectTitle(first.bonus), first.seconds), {
        tone: draft.enabled ? 'ok' : '',
        sub: draft.enabled ? t.previewSub : t.previewOff,
      });
    } else {
      liveSummaryRef.setMetric('example', draft.enabled ? t.previewEmpty : t.previewOff, {
        tone: '',
        sub: '',
      });
    }
  }

  function paint(host) {
    if (!host) return;
    const t = tt();
    const effects = Array.isArray(meta?.effects) ? meta.effects : [];
    const usedSources = new Set(draft.pairs.map(p => p.source));
    const secChk = validateSec(rawSeconds);
    host.replaceChildren();

    const sheet = BSUI.el('div', 'bsu-sheet');
    sheet.id = 'v1440';
    sheet.setAttribute('aria-labelledby', 'v1440Title');

    headerRef = BSUI.createEditorHeader({
      prefix: 'v1440',
      titleId: 'v1440Title',
      statusId: 'v1440Status',
      onId: 'v1440On',
      badges: [{ id: 'v1440CountBadge', className: 'bsu-scope-badge' }],
      showSaveActions: false,
      onToggle: checked => {
        draft.enabled = checked;
        syncLiveAndHeader();
        notify('draft');
      },
    });
    headerRef.localize({ title: t.title, desc: t.note, enable: t.on });
    if (headerRef.onInput) {
      headerRef.onInput.checked = Boolean(draft.enabled);
      headerRef.onInput.disabled = saving || meta?.available === false || Boolean(meta?.conflictV13);
    }
    sheet.append(headerRef.el);

    if (loading && !loaded) {
      const loadNotice = BSUI.createNotice({ tone: 'info' });
      loadNotice.set(t.loading, true);
      sheet.append(loadNotice.el);
      host.append(sheet);
      syncLiveAndHeader();
      return;
    }

    if (loadError && !loaded) {
      const errNotice = BSUI.createNotice({
        tone: 'danger',
        role: 'alert',
        retryId: 'v1440Retry',
        onAction: () => ensureLoaded(true),
      });
      errNotice.set(t.errLoad, true);
      if (errNotice.actionBtn) errNotice.actionBtn.textContent = t.retry;
      sheet.append(errNotice.el);
      host.append(sheet);
      syncLiveAndHeader();
      return;
    }

    if (meta?.available === false) {
      const warn = BSUI.createNotice({ tone: 'danger', role: 'status' });
      warn.set(t.moduleMissing, true);
      sheet.append(warn.el);
    }
    if (meta?.conflictV13) {
      const warn = BSUI.createNotice({ tone: 'danger', role: 'status' });
      warn.set(t.conflictV13, true);
      sheet.append(warn.el);
    }

    liveSummaryRef = BSUI.createLiveSummary({
      id: 'v1440PreviewBox',
      cols: 3,
      items: [
        { key: 'status' },
        { key: 'pairs' },
        { key: 'example', valueId: 'v1440PreviewOut' },
      ],
    });
    liveSummaryRef.localize({
      title: t.liveTitle,
      baseNote: t.liveBaseNote,
      labels: {
        status: t.liveColStatus,
        pairs: t.liveColPairs,
        example: t.liveColExample,
      },
    });
    sheet.append(liveSummaryRef.el);

    const grid = BSUI.createGroupGrid();

    // Card 1: Combination builder (source, bonus, duration, add)
    const builderCard = BSUI.createGroupCard({ id: 'v1440BuilderCard' });
    builderCard.setHeader(t.builderCard, t.builderDesc);

    const selectGrid = BSUI.el('div', 'bsu-form-grid cols-2');

    const srcField = BSUI.el('div', 'bsu-field');
    const srcLbl = document.createElement('label');
    srcLbl.id = 'v1440Main';
    srcLbl.setAttribute('for', 'v1440SourceSel');
    srcLbl.textContent = t.main;
    const srcSel = document.createElement('select');
    srcSel.id = 'v1440SourceSel';
    srcSel.disabled = saving || draft.pairs.length >= MAX_PAIRS;
    srcField.append(srcLbl, srcSel);

    const bonField = BSUI.el('div', 'bsu-field');
    const bonLbl = document.createElement('label');
    bonLbl.id = 'v1440Second';
    bonLbl.setAttribute('for', 'v1440BonusSel');
    bonLbl.textContent = t.second;
    const bonSel = document.createElement('select');
    bonSel.id = 'v1440BonusSel';
    bonSel.disabled = saving || draft.pairs.length >= MAX_PAIRS;
    bonField.append(bonLbl, bonSel);

    selectGrid.append(srcField, bonField);

    // Duration param row (visible directly inside builder card, 1..45 s)
    const baseSec = selSource ? baseSecondsFor(selSource) : 15;
    const secRow = BSUI.createParamRow({
      inputId: 'v1440SecVal',
      rangeId: 'v1440SecRange',
      labelId: 'v1440More',
      errId: 'v1440SecErr',
      baseValue: baseSec,
      min: 1,
      max: 45,
      step: 1,
      unit: t.secUnit,
      onChange: raw => {
        rawSeconds = raw === '' ? String(selSource ? baseSecondsFor(selSource) : 15) : String(raw);
        const v = validateSec(rawSeconds);
        secRow.sync(rawSeconds === String(selSource ? baseSecondsFor(selSource) : 15) ? '' : rawSeconds, v.ok ? '' : t.errSec, saving);
        syncLiveAndHeader();
      },
    });
    secRow.localize({
      label: t.more,
      baseText: t.baseSec(baseSec),
      rangeText: `1–45 ${t.secUnit}`,
      resetAria: t.resetAria,
    });
    secRow.sync(String(rawSeconds) === String(baseSec) ? '' : rawSeconds, secChk.ok ? '' : t.errSec, saving);

    const addBar = BSUI.el('div', 'bsu-inline-bar');
    const limitMsg = BSUI.el('small', 'bsu-field-meta', draft.pairs.length >= MAX_PAIRS ? t.limitReached : '');
    const addBtn = BSUI.el('button', 'btn primary', t.addBtn);
    addBtn.type = 'button';
    addBtn.id = 'v1440AddBtn';

    const syncSelectors = () => {
      buildOptionList(srcSel, effects, selSource, selBonus, usedSources, true);
      buildOptionList(bonSel, effects, selBonus, selSource, usedSources, false);
      selSource = srcSel.value;
      selBonus = bonSel.value;
      addBtn.disabled = saving || draft.pairs.length >= MAX_PAIRS || !selSource || !selBonus || selSource === selBonus;
      syncLiveAndHeader();
    };

    srcSel.onchange = () => {
      selSource = srcSel.value;
      const nextBase = selSource ? baseSecondsFor(selSource) : 15;
      rawSeconds = String(nextBase);
      secRow.localize({ baseText: t.baseSec(nextBase) });
      secRow.num.value = rawSeconds;
      if (secRow.rng) secRow.rng.value = rawSeconds;
      secRow.sync('', '', saving);
      syncSelectors();
    };
    bonSel.onchange = () => {
      selBonus = bonSel.value;
      syncSelectors();
    };
    addBtn.onclick = () => {
      if (draft.pairs.length >= MAX_PAIRS) { emitToast(t.limitReached, 'err'); return; }
      if (!selSource || !selBonus || selSource === selBonus) { emitToast(t.errSame, 'err'); return; }
      const sc = validateSec(rawSeconds);
      if (!sc.ok) { emitToast(t.errSec, 'err'); return; }
      draft.pairs.push({ source: selSource, bonus: selBonus, seconds: sc.value });
      draft.pairs.sort((a, b) => a.source.localeCompare(b.source));
      selSource = '';
      selBonus = '';
      rawSeconds = '15';
      notify('draft');
      paint(host);
    };

    addBar.append(limitMsg, addBtn);
    builderCard.body.append(selectGrid, secRow.el, addBar);

    // Card 2: Configured pairs table (up to 8 pairs)
    const pairsCard = BSUI.createGroupCard({ id: 'v1440PairsCard' });
    pairsCard.setHeader(t.pairsCard, t.pairsDesc);
    pairsCard.setEditCount(draft.pairs.length);

    const reg = BSUI.el('div', 'bsu-table-region');
    reg.setAttribute('role', 'region');
    reg.setAttribute('aria-label', t.pairsRegion);
    reg.tabIndex = 0;

    const tbl = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const hTr = document.createElement('tr');
    for (const hTxt of [t.thMain, t.thExtra, t.thSec, t.thAction]) {
      const th = document.createElement('th');
      th.scope = 'col';
      th.textContent = hTxt;
      hTr.append(th);
    }
    thead.append(hTr);

    const tbody = document.createElement('tbody');
    tbody.id = 'v1440Rows';
    if (draft.pairs.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'muted';
      td.textContent = t.emptyPairs;
      tr.append(td);
      tbody.append(tr);
    } else {
      for (const pair of draft.pairs) {
        const tr = document.createElement('tr');
        const tdS = document.createElement('td'); tdS.textContent = effectTitle(pair.source);
        const tdB = document.createElement('td'); tdB.textContent = effectTitle(pair.bonus);
        const tdT = document.createElement('td'); tdT.textContent = `${pair.seconds} ${t.secUnit}`;
        const tdA = document.createElement('td');
        const rm = BSUI.el('button', 'btn-sm danger', t.removeBtn);
        rm.type = 'button';
        rm.disabled = saving;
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
    pairsCard.body.append(reg);

    grid.append(builderCard.el, pairsCard.el);
    sheet.append(grid);
    host.append(sheet);
    syncSelectors();
  }

  function renderTab(host, tokenCheck) {
    activeHost = host;
    activeTokenCheck = tokenCheck || null;
    if (!loaded && !loading) {
      paint(host);
      ensureLoaded(false);
    } else if (loaded && loadedLang !== curLang()) {
      paint(host);
      ensureLoaded(true, { keepDraft: true });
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
    leave,
    ensureLoaded,
    save,
    discard,
    resetDraftToDefault,
    getState: () => ({ loaded, loadedLang, version, saved: cloneCfg(saved), draft: cloneCfg(draft), meta }),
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
