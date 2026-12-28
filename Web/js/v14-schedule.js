// Balance Studio V14-27 Backup Schedule (7075 Admin only; never loaded on guest portal 7076).
// Classic script, pure DOM nodes only, unified #bsUnsavedBar via studioNav('v1427').
const V14_SCHEDULE_I18N = {
  ru: {
    btn: 'Расписание копий',
    title: 'Расписание копий',
    main: 'Интервал в часах',
    second: 'Предел копий',
    more: 'Следующий запуск',
    enable: 'Включить',
    refresh: 'Обновить',
    retry: 'Повторить',
    localOnlyBadge: 'Только локальный оператор',
    stateOff: 'Выключено',
    stateScheduled: 'По расписанию',
    statePausedLimit: 'Пауза по лимиту',
    stateRunning: 'Выполняется',
    stateRetry: 'Повтор после ошибки',
    limitBanner: 'Пауза по лимиту: достигнут предел каталогов резервных копий (включая неполные). Старые копии не удаляются автоматически — после освобождения места вручную расписание возобновится.',
    quotaHead: 'Каталоги копий',
    quotaPolicy: 'Достижение предела ставит расписание на паузу и не удаляет существующие копии.',
    intervalHint: 'От 1 до 168 часов (целое число).',
    maxSetsHint: 'От 1 до 100 каталогов (целое число).',
    offNote: 'Таймер остановлен: автоматическое копирование выключено.',
    pausedLimitNote: 'Пауза по лимиту: следующий запуск не запланирован, пока число каталогов не станет меньше предела.',
    nextUtcLbl: 'Время UTC',
    nextLocalLbl: 'Местное время',
    countdownLbl: 'До запуска',
    dueNow: 'Готово к запуску на следующем тике',
    retryNote: 'Последний плановый запуск завершился ошибкой — повтор запланирован через 30 минут.',
    errLoad: 'Не удалось загрузить расписание резервного копирования.',
    errInterval: 'Введите целое число часов от 1 до 168.',
    errMaxSets: 'Введите целое число предельного количества копий от 1 до 100.',
    errConflict: 'Расписание изменилось в другой вкладке. Обновите панель и повторите сохранение.',
    errLocalOnly: 'Управление расписанием доступно только локальному оператору сервера.',
    errSave: 'Не удалось сохранить расписание резервного копирования.',
    toastSaved: 'Расписание резервного копирования сохранено.',
    loading: 'Загрузка расписания…',
  },
  en: {
    btn: 'Backup schedule',
    title: 'Backup schedule',
    main: 'Interval in hours',
    second: 'Backup limit',
    more: 'Next run',
    enable: 'Enable',
    refresh: 'Refresh',
    retry: 'Retry',
    localOnlyBadge: 'Local operator only',
    stateOff: 'Disabled',
    stateScheduled: 'Scheduled',
    statePausedLimit: 'Paused at limit',
    stateRunning: 'Running',
    stateRetry: 'Retry scheduled',
    limitBanner: 'Paused at limit: the backup directory limit (including incomplete sets) has been reached. Existing backups are never deleted automatically — free space manually to resume.',
    quotaHead: 'Backup sets',
    quotaPolicy: 'Reaching the limit pauses automation and never deletes existing backups.',
    intervalHint: 'Whole number from 1 to 168 hours.',
    maxSetsHint: 'Whole number from 1 to 100 backup sets.',
    offNote: 'Timer stopped: automatic backups are disabled.',
    pausedLimitNote: 'Paused at limit: no next run is scheduled until the set count is below the limit.',
    nextUtcLbl: 'UTC time',
    nextLocalLbl: 'Local time',
    countdownLbl: 'Time remaining',
    dueNow: 'Due on next scheduler check',
    retryNote: 'The last scheduled run failed — a retry is scheduled 30 minutes later.',
    errLoad: 'Could not load backup schedule.',
    errInterval: 'Enter a whole number of hours from 1 to 168.',
    errMaxSets: 'Enter a whole number backup limit from 1 to 100.',
    errConflict: 'Schedule settings changed elsewhere. Refresh this panel and try again.',
    errLocalOnly: 'Schedule controls are restricted to the local server operator.',
    errSave: 'Could not save backup schedule.',
    toastSaved: 'Backup schedule saved.',
    loading: 'Loading backup schedule…',
  }
};

const v14Schedule = (() => {
  const VIEW_KEY = 'v1427';
  const API_URL = '/api/v14/schedule';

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

  let version = 0;
  let serverState = 'off';
  let nextUtc = null;
  let setsCount = 0;

  function makeDefaultDraft() {
    return {
      enabled: false,
      intervalHours: '24',
      maxSets: '14',
    };
  }

  let saved = makeDefaultDraft();
  let draft = makeDefaultDraft();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function st() {
    return V14_SCHEDULE_I18N[curLang()] || V14_SCHEDULE_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function setStyle(el, props) {
    if (el && el.style && props) Object.assign(el.style, props);
  }

  function configToDraft(cfg) {
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    const ih = Number(c.intervalHours);
    const ms = Number(c.maxSets);
    return {
      enabled: !!c.enabled,
      intervalHours: Number.isInteger(ih) && ih >= 1 && ih <= 168 ? String(ih) : '24',
      maxSets: Number.isInteger(ms) && ms >= 1 && ms <= 100 ? String(ms) : '14',
    };
  }

  function readDraft() {
    return {
      enabled: !!draft.enabled,
      intervalHours: String(draft.intervalHours ?? ''),
      maxSets: String(draft.maxSets ?? ''),
    };
  }

  function isDirty() {
    if (!loaded) return false;
    return JSON.stringify(readDraft()) !== JSON.stringify(saved);
  }

  function parseStrictInt(raw, min, max) {
    const s = String(raw ?? '').trim();
    if (s === '' || !/^\d+$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isInteger(n) || n < min || n > max) return { ok: false, value: null };
    return { ok: true, value: n };
  }

  function validateDraft(focusFirst = false) {
    const t = st();
    const intEl = byId('v1427Interval');
    const intErrEl = byId('v1427IntervalErr');
    const maxEl = byId('v1427MaxSets');
    const maxErrEl = byId('v1427MaxSetsErr');

    const intRes = parseStrictInt(draft.intervalHours, 1, 168);
    const maxRes = parseStrictInt(draft.maxSets, 1, 100);

    if (intEl) intEl.setAttribute('aria-invalid', intRes.ok ? 'false' : 'true');
    if (intErrEl) {
      intErrEl.textContent = intRes.ok ? '' : t.errInterval;
      intErrEl.hidden = intRes.ok;
    }

    if (maxEl) maxEl.setAttribute('aria-invalid', maxRes.ok ? 'false' : 'true');
    if (maxErrEl) {
      maxErrEl.textContent = maxRes.ok ? '' : t.errMaxSets;
      maxErrEl.hidden = maxRes.ok;
    }

    const ok = intRes.ok && maxRes.ok;
    if (!ok && focusFirst) {
      const target = !intRes.ok ? intEl : maxEl;
      if (target && typeof target.focus === 'function') target.focus();
      if (typeof toast === 'function') toast(!intRes.ok ? t.errInterval : t.errMaxSets, 'warn');
    }
    return { ok, intRes, maxRes };
  }

  function stateLabel(code) {
    const t = st();
    if (code === 'paused_limit') return t.statePausedLimit;
    if (code === 'running') return t.stateRunning;
    if (code === 'retry') return t.stateRetry;
    if (code === 'scheduled') return t.stateScheduled;
    return t.stateOff;
  }

  function formatUtcParts(isoUtc) {
    const d = new Date(isoUtc);
    if (Number.isNaN(d.getTime())) return { utc: isoUtc, local: isoUtc, remaining: '' };
    const pad = v => String(v).padStart(2, '0');
    const utc = `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())} ${pad(d.getUTCHours())}:${pad(d.getUTCMinutes())}:${pad(d.getUTCSeconds())} UTC`;
    const local = `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`;

    const diffMs = d.getTime() - Date.now();
    const isRu = curLang() === 'ru';
    let remaining;
    if (diffMs <= 0) {
      remaining = st().dueNow;
    } else {
      const totalMins = Math.ceil(diffMs / 60000);
      const hrs = Math.floor(totalMins / 60);
      const mins = totalMins % 60;
      if (hrs > 0) remaining = isRu ? `${hrs} ч ${mins} мин` : `${hrs}h ${mins}m`;
      else remaining = isRu ? `${mins} мин` : `${mins}m`;
    }
    return { utc, local, remaining };
  }

  function syncInputsFromDraft() {
    const onEl = byId('v1427On');
    const intEl = byId('v1427Interval');
    const maxEl = byId('v1427MaxSets');
    if (onEl) onEl.checked = !!draft.enabled;
    if (intEl && intEl.value !== draft.intervalHours) intEl.value = draft.intervalHours;
    if (maxEl && maxEl.value !== draft.maxSets) maxEl.value = draft.maxSets;
  }

  function setControlsLocked(locked) {
    for (const id of ['v1427On', 'v1427Interval', 'v1427MaxSets']) {
      const el = byId(id);
      if (el) el.disabled = locked;
    }
  }

  function ensureStudioNavRegistered() {
    if (navRegistered || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navRegistered = true;
    studioNav.register(VIEW_KEY, {
      save: () => save(),
      discard: () => discard(),
    });
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;

    let titleEl = byId('v1427Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1427Title';
      titleEl.setAttribute('tabindex', '-1');
    }
    setStyle(titleEl, { margin: '0' });

    const hdrBar = document.createElement('div');
    hdrBar.className = 'v14-tools';
    setStyle(hdrBar, { justifyContent: 'space-between', marginBottom: '10px' });

    const titleGroup = document.createElement('div');
    titleGroup.className = 'v14-tools';

    const stateBadge = document.createElement('span');
    stateBadge.id = 'v1427StateBadge';
    stateBadge.className = 'badge';

    const localBadge = document.createElement('span');
    localBadge.id = 'v1427LocalBadge';
    localBadge.className = 'badge';

    titleGroup.append(titleEl, stateBadge, localBadge);

    const ctlGroup = document.createElement('div');
    ctlGroup.className = 'v14-tools';

    const onWrap = document.createElement('label');
    onWrap.className = 'v14-tools';
    const onInput = document.createElement('input');
    onInput.id = 'v1427On';
    onInput.type = 'checkbox';
    onInput.className = 'bs-toggle';
    const onLbl = document.createElement('span');
    onLbl.id = 'v1427OnLbl';
    onWrap.append(onInput, onLbl);

    const refreshBtn = document.createElement('button');
    refreshBtn.id = 'v1427RefreshBtn';
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';

    ctlGroup.append(onWrap, refreshBtn);
    hdrBar.append(titleGroup, ctlGroup);

    // Load error banner with single Retry button.
    const errBox = document.createElement('div');
    errBox.id = 'v1427LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    setStyle(errBox, { marginBottom: '10px' });
    errBox.hidden = true;
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    setStyle(errRow, { justifyContent: 'space-between' });
    const errText = document.createElement('span');
    errText.id = 'v1427LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1427Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errText, retryBtn);
    errBox.append(errRow);

    // Paused-at-limit banner (shown when serverState === 'paused_limit').
    const limitBanner = document.createElement('div');
    limitBanner.id = 'v1427LimitBanner';
    limitBanner.className = 'warn-banner';
    limitBanner.setAttribute('role', 'status');
    setStyle(limitBanner, { marginBottom: '10px' });
    limitBanner.hidden = true;

    // Main 3-column grid: Interval in hours | Backup limit | Quota summary.
    const row = document.createElement('div');
    row.className = 'v14-row';
    setStyle(row, { marginBottom: '12px' });

    const intLabel = document.createElement('label');
    const intTitle = document.createElement('span');
    intTitle.id = 'v1427Main';
    const intInput = document.createElement('input');
    intInput.id = 'v1427Interval';
    intInput.type = 'number';
    intInput.min = '1';
    intInput.max = '168';
    intInput.step = '1';
    intInput.setAttribute('aria-describedby', 'v1427IntervalErr');
    const intHint = document.createElement('small');
    intHint.id = 'v1427IntervalHint';
    intHint.className = 'muted';
    const intErr = document.createElement('small');
    intErr.id = 'v1427IntervalErr';
    intErr.setAttribute('role', 'alert');
    setStyle(intErr, { color: 'var(--danger)' });
    intErr.hidden = true;
    intLabel.append(intTitle, intInput, intHint, intErr);

    const maxLabel = document.createElement('label');
    const maxTitle = document.createElement('span');
    maxTitle.id = 'v1427Second';
    const maxInput = document.createElement('input');
    maxInput.id = 'v1427MaxSets';
    maxInput.type = 'number';
    maxInput.min = '1';
    maxInput.max = '100';
    maxInput.step = '1';
    maxInput.setAttribute('aria-describedby', 'v1427MaxSetsErr');
    const maxHint = document.createElement('small');
    maxHint.id = 'v1427MaxSetsHint';
    maxHint.className = 'muted';
    const maxErr = document.createElement('small');
    maxErr.id = 'v1427MaxSetsErr';
    maxErr.setAttribute('role', 'alert');
    setStyle(maxErr, { color: 'var(--danger)' });
    maxErr.hidden = true;
    maxLabel.append(maxTitle, maxInput, maxHint, maxErr);

    const quotaTile = document.createElement('div');
    quotaTile.className = 'kpi-tile';
    const quotaHead = document.createElement('strong');
    quotaHead.id = 'v1427QuotaHead';
    const quotaVal = document.createElement('div');
    quotaVal.id = 'v1427QuotaVal';
    quotaVal.className = 'mono';
    const quotaPolicy = document.createElement('div');
    quotaPolicy.id = 'v1427QuotaPolicy';
    quotaPolicy.className = 'muted';
    quotaTile.append(quotaHead, quotaVal, quotaPolicy);

    row.append(intLabel, maxLabel, quotaTile);

    // Closed <details> for Next run (UTC vs Local time; hidden countdown when off or paused_limit).
    const details = document.createElement('details');
    details.id = 'v1427Details';
    const summary = document.createElement('summary');
    summary.id = 'v1427More';
    setStyle(summary, { cursor: 'pointer' });

    const detailsBody = document.createElement('div');
    setStyle(detailsBody, { marginTop: '8px' });

    const offNote = document.createElement('div');
    offNote.id = 'v1427OffNote';
    offNote.className = 'muted';

    const nextWrap = document.createElement('div');
    nextWrap.id = 'v1427NextWrap';
    nextWrap.className = 'v14-row';
    nextWrap.hidden = true;

    const utcTile = document.createElement('div');
    utcTile.className = 'kpi-tile';
    const utcLbl = document.createElement('strong');
    utcLbl.id = 'v1427NextUtcLbl';
    const utcVal = document.createElement('div');
    utcVal.id = 'v1427NextUtcVal';
    utcVal.className = 'mono';
    utcTile.append(utcLbl, utcVal);

    const locTile = document.createElement('div');
    locTile.className = 'kpi-tile';
    const locLbl = document.createElement('strong');
    locLbl.id = 'v1427NextLocalLbl';
    const locVal = document.createElement('div');
    locVal.id = 'v1427NextLocalVal';
    locVal.className = 'mono';
    locTile.append(locLbl, locVal);

    const remTile = document.createElement('div');
    remTile.className = 'kpi-tile';
    const remLbl = document.createElement('strong');
    remLbl.id = 'v1427CountdownLbl';
    const remVal = document.createElement('div');
    remVal.id = 'v1427CountdownVal';
    remVal.className = 'mono';
    const retryNote = document.createElement('div');
    retryNote.id = 'v1427RetryNote';
    retryNote.className = 'muted';
    retryNote.hidden = true;
    remTile.append(remLbl, remVal, retryNote);

    nextWrap.append(utcTile, locTile, remTile);
    detailsBody.append(offNote, nextWrap);
    details.append(summary, detailsBody);

    root.replaceChildren(hdrBar, errBox, limitBanner, row, details);

    // Wire events once.
    onInput.onchange = () => {
      draft.enabled = !!onInput.checked;
      notifyDraftChanged();
    };
    intInput.oninput = () => {
      draft.intervalHours = String(intInput.value);
      notifyDraftChanged();
    };
    maxInput.oninput = () => {
      draft.maxSets = String(maxInput.value);
      notifyDraftChanged();
    };
    refreshBtn.onclick = () => load({ keepDraft: isDirty() });
    retryBtn.onclick = () => load({ keepDraft: isDirty() });

    ensureStudioNavRegistered();
    syncInputsFromDraft();
    applyLocalization();
  }

  function notifyDraftChanged() {
    validateDraft(false);
    renderState();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
  }

  function applyLocalization() {
    const t = st();
    const setTxt = (id, text) => {
      const el = byId(id);
      if (el) el.textContent = text;
    };
    setTxt('v1427Btn', t.btn);
    setTxt('v1427Title', t.title);
    setTxt('v1427Main', t.main);
    setTxt('v1427Second', t.second);
    setTxt('v1427More', t.more);
    setTxt('v1427OnLbl', t.enable);
    setTxt('v1427RefreshBtn', t.refresh);
    setTxt('v1427Retry', t.retry);
    setTxt('v1427LocalBadge', t.localOnlyBadge);
    setTxt('v1427LoadErrText', t.errLoad);
    setTxt('v1427LimitBanner', t.limitBanner);
    setTxt('v1427QuotaHead', t.quotaHead);
    setTxt('v1427QuotaPolicy', t.quotaPolicy);
    setTxt('v1427IntervalHint', t.intervalHint);
    setTxt('v1427MaxSetsHint', t.maxSetsHint);
    setTxt('v1427NextUtcLbl', t.nextUtcLbl);
    setTxt('v1427NextLocalLbl', t.nextLocalLbl);
    setTxt('v1427CountdownLbl', t.countdownLbl);
    setTxt('v1427RetryNote', t.retryNote);

    const onEl = byId('v1427On');
    if (onEl) onEl.setAttribute('aria-label', t.enable);

    validateDraft(false);
    renderState();
  }

  function renderState() {
    const t = st();
    const badge = byId('v1427StateBadge');
    const errBox = byId('v1427LoadErr');
    const limitBanner = byId('v1427LimitBanner');
    const quotaVal = byId('v1427QuotaVal');
    const offNote = byId('v1427OffNote');
    const nextWrap = byId('v1427NextWrap');
    const utcVal = byId('v1427NextUtcVal');
    const locVal = byId('v1427NextLocalVal');
    const remVal = byId('v1427CountdownVal');
    const retryNote = byId('v1427RetryNote');

    if (errBox) errBox.hidden = !loadFailed;

    const badgeText = loading && !loaded ? t.loading : stateLabel(serverState);
    if (badge) {
      badge.textContent = badgeText;
      badge.className = 'badge'
        + (serverState === 'paused_limit' || serverState === 'retry' || serverState === 'running'
          ? ' warn'
          : serverState === 'scheduled'
            ? ' ok'
            : '');
    }

    const isPausedLimit = serverState === 'paused_limit';
    if (limitBanner) {
      limitBanner.textContent = t.limitBanner;
      limitBanner.hidden = !isPausedLimit;
    }

    const displayMax = saved.maxSets || '14';
    if (quotaVal) quotaVal.textContent = `${setsCount} / ${displayMax}`;

    // When off or paused_limit, show no countdown or next run timestamp.
    const showNext = serverState !== 'off' && !isPausedLimit && typeof nextUtc === 'string' && nextUtc.length > 0;
    if (nextWrap) nextWrap.hidden = !showNext;

    if (showNext) {
      const parts = formatUtcParts(nextUtc);
      if (offNote) {
        offNote.textContent = '';
        offNote.hidden = true;
      }
      if (utcVal) utcVal.textContent = parts.utc;
      if (locVal) locVal.textContent = parts.local;
      if (remVal) remVal.textContent = parts.remaining;
      if (retryNote) retryNote.hidden = serverState !== 'retry';
    } else {
      if (utcVal) utcVal.textContent = '';
      if (locVal) locVal.textContent = '';
      if (remVal) remVal.textContent = '';
      if (retryNote) retryNote.hidden = true;
      if (offNote) {
        offNote.textContent = isPausedLimit ? t.pausedLimitNote : t.offNote;
        offNote.hidden = false;
      }
    }
  }

  async function load(opts = {}) {
    if (typeof apiRequest !== 'function') return false;
    const isCurrent = loadReq.begin();
    const sig = opts.signal
      || (activeSignal && !activeSignal.aborted ? activeSignal : undefined);

    loading = true;
    renderState();

    const reqOpts = sig ? { signal: sig } : undefined;
    const res = await apiRequest(API_URL, reqOpts, isCurrent);
    if (!isCurrent()) return false;

    loading = false;
    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      loadFailed = true;
      const errTxt = byId('v1427LoadErrText');
      if (errTxt && res && res.status === 403 && res.data?.code === 'local_only') {
        errTxt.textContent = st().errLocalOnly;
      }
      renderState();
      return false;
    }

    const d = res.data;
    const firstLoad = !loaded;
    const keepDraft = opts.keepDraft === true && loaded && isDirty();

    version = Number.isInteger(Number(d.version)) && Number(d.version) >= 0 ? Number(d.version) : 0;
    serverState = typeof d.state === 'string' ? d.state : 'off';
    nextUtc = typeof d.nextUtc === 'string' ? d.nextUtc : null;
    setsCount = Number.isInteger(Number(d.setsCount)) && Number(d.setsCount) >= 0 ? Number(d.setsCount) : 0;

    saved = configToDraft(d.config);
    loaded = true;
    loadFailed = false;

    if (!keepDraft) {
      draft = structuredClone(saved);
      syncInputsFromDraft();
    }

    ensureStudioNavRegistered();
    if (firstLoad && typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
      studioNav.baseline(VIEW_KEY, readDraft);
    } else if (!keepDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, structuredClone(saved));
    }

    validateDraft(false);
    renderState();
    return true;
  }

  async function save() {
    if (saving || typeof apiRequest !== 'function') return false;
    const v = validateDraft(true);
    if (!v.ok) return false;

    const payload = {
      version,
      config: {
        enabled: !!draft.enabled,
        intervalHours: v.intRes.value,
        maxSets: v.maxRes.value,
      },
    };

    saving = true;
    setControlsLocked(true);
    try {
      // Never bind POST to a view AbortSignal so saves finish cleanly across tab switches.
      const res = await apiRequest(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });

      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const t = st();
        const code = res?.data?.code || res?.code || '';
        const msg = (res && (res.status === 409 || code === 'conflict'))
          ? t.errConflict
          : code === 'local_only'
            ? t.errLocalOnly
            : (res?.message || t.errSave);
        if (typeof toast === 'function') toast(msg, 'err');
        return false;
      }

      const d = res.data;
      version = Number.isInteger(Number(d.version)) && Number(d.version) >= 0 ? Number(d.version) : version + 1;
      serverState = typeof d.state === 'string' ? d.state : (d.config?.enabled ? 'scheduled' : 'off');
      nextUtc = typeof d.nextUtc === 'string' ? d.nextUtc : null;
      setsCount = Number.isInteger(Number(d.setsCount)) && Number(d.setsCount) >= 0 ? Number(d.setsCount) : setsCount;

      const accepted = configToDraft(d.config);
      saved = structuredClone(accepted);
      draft = structuredClone(accepted);
      loaded = true;
      loadFailed = false;

      syncInputsFromDraft();
      validateDraft(false);
      renderState();

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (typeof toast === 'function') toast(st().toastSaved);
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
    }
  }

  function discard() {
    draft = structuredClone(saved);
    syncInputsFromDraft();
    validateDraft(false);
    renderState();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
  }

  function mount(root) {
    buildDom(root);
  }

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
      id: 'v1427',
      tab: 'access',
      key: 'schedule',
      readOnly: false,
      title: {
        ru: V14_SCHEDULE_I18N.ru.title,
        en: V14_SCHEDULE_I18N.en.title,
      },
      aliases: 'таймер бэкап автоматически schedule backup timer',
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
    discard,
    readDraft,
    isDirty,
    getState: () => ({
      loaded,
      loading,
      loadFailed,
      active,
      version,
      serverState,
      nextUtc,
      setsCount,
      saved: { ...saved },
      draft: { ...draft },
    }),
    root: () => rootEl,
  };
})();

if (typeof window !== 'undefined') window.v14Schedule = v14Schedule;
