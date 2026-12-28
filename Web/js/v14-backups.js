// Balance Studio V14-26 Database Backup (7075 Admin only; never loaded on guest portal 7076).
// Classic script, pure DOM nodes only, uses apiRequest() without resetting parent studioSignal.
const V14_BACKUPS_I18N = {
  ru: {
    btn: 'Резервная копия',
    title: 'Резервная копия',
    main: 'Состояние',
    second: 'Последняя копия',
    more: 'Создать копию',
    refresh: 'Обновить',
    retry: 'Повторить',
    runNow: 'Создать копию',
    confirmTitle: 'Создать резервную копию баз',
    confirmBody: 'Будет создана новая проверенная копия баз персонажей и аккаунтов в локальном каталоге резервных копий. Предыдущие копии не удаляются.',
    confirmOk: 'Создать копию',
    confirmCancel: 'Отмена',
    localOnlyBadge: 'Только локальный оператор',
    confirmedOnlyNote: 'Только подтверждённое действие · без скачивания через браузер и без автоудаления старых копий.',
    stateReady: 'Готово к копированию',
    stateBusy: 'Выполняется копирование…',
    stateUnavailable: 'Недоступно',
    reasonClosed: 'Базы сохранений сейчас закрыты или недоступны.',
    reasonProvider: 'Компонент резервного копирования недоступен.',
    reasonSpace: 'Недостаточно свободного места на диске для безопасной копии.',
    reasonUnsafeDir: 'Каталог резервных копий не прошёл проверку безопасности.',
    reasonLocalOnly: 'Операция доступна только локальному оператору сервера.',
    reasonUnavailable: 'Служба резервного копирования остановлена.',
    noBackupsYet: 'Резервных копий пока нет.',
    lastComplete: 'Проверена',
    lastPartial: 'Частичный сбой',
    lastFailed: 'Сбой',
    lastCancelled: 'Прервано',
    partialBanner: 'Последняя копия завершилась с частичным сбоем: неполная пара не считается успешной. Проверьте строки по каждой базе ниже.',
    failedBanner: 'Последняя попытка резервного копирования завершилась ошибкой. Проверьте результаты по каждой базе ниже.',
    startedToast: 'Запущено создание резервной копии.',
    doneToast: 'Резервная копия создана и проверена.',
    partialToast: 'Резервная копия завершилась с частичным сбоем.',
    busyToast: 'Резервное копирование уже выполняется.',
    errLoad: 'Не удалось получить состояние резервного копирования.',
    errRun: 'Не удалось запустить резервное копирование.',
    thDb: 'База данных',
    thResult: 'Результат',
    thCheckedAt: 'Момент проверки',
    thSize: 'Размер',
    dbCharacters: 'Персонажи',
    dbAuth: 'Аккаунты',
    fileOk: 'Проверка пройдена',
    fileFailed: 'Ошибка проверки',
    fileCancelled: 'Отменено',
    filePending: 'Ожидание',
    filesRegion: 'Результаты проверки баз данных',
    idLabel: 'Набор',
    totalSizeLabel: 'Общий размер',
    utcLabel: 'UTC',
    localLabel: 'Местное',
    detailsNote: 'Каждая база копируется отдельно в режиме только для чтения без блокировки игры, затем новая копия открывается отдельно и проходит проверку целостности. Манифест завершённости записывается последним только при успехе обеих баз.',
    loading: 'Загрузка состояния…',
  },
  en: {
    btn: 'Database backup',
    title: 'Database backup',
    main: 'Status',
    second: 'Last backup',
    more: 'Back up now',
    refresh: 'Refresh',
    retry: 'Retry',
    runNow: 'Back up now',
    confirmTitle: 'Create database backup',
    confirmBody: 'A new verified copy of the character and account databases will be created in the local backup directory. Existing backups are never deleted.',
    confirmOk: 'Back up now',
    confirmCancel: 'Cancel',
    localOnlyBadge: 'Local operator only',
    confirmedOnlyNote: 'Confirmed action only · no browser download and no automatic deletion of old backups.',
    stateReady: 'Ready',
    stateBusy: 'Backup in progress…',
    stateUnavailable: 'Unavailable',
    reasonClosed: 'Save databases are currently closed or unavailable.',
    reasonProvider: 'Database backup provider is unavailable.',
    reasonSpace: 'Not enough free disk space for a safe backup.',
    reasonUnsafeDir: 'Backup destination directory failed security validation.',
    reasonLocalOnly: 'This operation is restricted to the local server operator.',
    reasonUnavailable: 'Backup service is stopped.',
    noBackupsYet: 'No backups recorded yet.',
    lastComplete: 'Verified',
    lastPartial: 'Partial failure',
    lastFailed: 'Failed',
    lastCancelled: 'Cancelled',
    partialBanner: 'The last backup ended with a partial failure: an incomplete pair is never marked successful. Inspect each database row below.',
    failedBanner: 'The last backup attempt failed. Inspect each database row below.',
    startedToast: 'Database backup started.',
    doneToast: 'Database backup completed and verified.',
    partialToast: 'Database backup finished with a partial failure.',
    busyToast: 'A backup is already running.',
    errLoad: 'Could not load database backup status.',
    errRun: 'Could not start database backup.',
    thDb: 'Database',
    thResult: 'Result',
    thCheckedAt: 'Checked at',
    thSize: 'Size',
    dbCharacters: 'Characters',
    dbAuth: 'Accounts',
    fileOk: 'Verified',
    fileFailed: 'Check failed',
    fileCancelled: 'Cancelled',
    filePending: 'Pending',
    filesRegion: 'Per-database verification results',
    idLabel: 'Set',
    totalSizeLabel: 'Total size',
    utcLabel: 'UTC',
    localLabel: 'Local',
    detailsNote: 'Each database is copied separately in read-only mode off the game loop, then the newly created copy is opened separately for integrity verification. The completion manifest is published last only when both databases pass.',
    loading: 'Loading backup status…',
  }
};

const v14Backups = (() => {
  const API_STATUS = '/api/v14/backups';
  const API_RUN = '/api/v14/backups/run';
  const POLL_INTERVAL_MS = 1500;

  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let mounted = false;
  let active = false;
  let loading = false;
  let loadFailed = false;
  let runningRequest = false;
  let pollTimer = null;
  let activeSignal = undefined;
  let rootEl = null;
  let lastNotifiedId = '';

  const state = {
    ready: false,
    busy: false,
    reason: null,
    last: null,
  };

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function bt() {
    return V14_BACKUPS_I18N[curLang()] || V14_BACKUPS_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function setStyle(el, props) {
    if (el && el.style && props) Object.assign(el.style, props);
  }

  function formatBytes(bytes) {
    const n = Number(bytes);
    if (!Number.isFinite(n) || n < 0) return '—';
    const isRu = curLang() === 'ru';
    if (n < 1024) return `${Math.round(n)} ${isRu ? 'Б' : 'B'}`;
    if (n < 1024 * 1024) return `${(n / 1024).toFixed(1)} ${isRu ? 'КиБ' : 'KiB'}`;
    return `${(n / (1024 * 1024)).toFixed(2)} ${isRu ? 'МиБ' : 'MiB'}`;
  }

  function formatUtcAndLocal(isoUtc) {
    if (!isoUtc || typeof isoUtc !== 'string') return '—';
    const d = new Date(isoUtc);
    if (Number.isNaN(d.getTime())) return isoUtc;
    const t = bt();
    const pad = v => String(v).padStart(2, '0');
    const utcStr = `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())} ${pad(d.getUTCHours())}:${pad(d.getUTCMinutes())}:${pad(d.getUTCSeconds())} ${t.utcLabel}`;
    const locStr = `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`;
    return `${utcStr} · ${t.localLabel}: ${locStr}`;
  }

  function reasonText(reason) {
    const t = bt();
    if (reason === 'closed') return t.reasonClosed;
    if (reason === 'provider') return t.reasonProvider;
    if (reason === 'space') return t.reasonSpace;
    if (reason === 'unsafe_dir') return t.reasonUnsafeDir;
    if (reason === 'local_only') return t.reasonLocalOnly;
    if (reason === 'unavailable') return t.reasonUnavailable;
    return '';
  }

  function lastStateLabel(st) {
    const t = bt();
    if (st === 'complete') return t.lastComplete;
    if (st === 'partial') return t.lastPartial;
    if (st === 'cancelled') return t.lastCancelled;
    return t.lastFailed;
  }

  function fileStateLabel(st) {
    const t = bt();
    if (st === 'ok') return t.fileOk;
    if (st === 'cancelled') return t.fileCancelled;
    if (st === 'pending') return t.filePending;
    return t.fileFailed;
  }

  function dbKindLabel(kind) {
    const t = bt();
    if (kind === 'characters') return t.dbCharacters;
    if (kind === 'auth') return t.dbAuth;
    return String(kind || '');
  }

  function stopPolling() {
    if (pollTimer) {
      clearTimeout(pollTimer);
      pollTimer = null;
    }
  }

  function schedulePoll() {
    stopPolling();
    if (!active || !state.busy) return;
    pollTimer = setTimeout(() => {
      pollTimer = null;
      if (!active) return;
      loadStatus({ fromPoll: true });
    }, POLL_INTERVAL_MS);
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;

    let titleEl = byId('v1426Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1426Title';
      titleEl.setAttribute('tabindex', '-1');
    }
    setStyle(titleEl, { margin: '0' });

    const hdrBar = document.createElement('div');
    hdrBar.className = 'v14-tools';
    setStyle(hdrBar, { justifyContent: 'space-between', marginBottom: '10px' });

    const titleGroup = document.createElement('div');
    titleGroup.className = 'v14-tools';

    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1426StatusBadge';
    statusBadge.className = 'badge';

    const localBadge = document.createElement('span');
    localBadge.id = 'v1426LocalBadge';
    localBadge.className = 'badge';

    titleGroup.append(titleEl, statusBadge, localBadge);

    const actionGroup = document.createElement('div');
    actionGroup.className = 'v14-tools';

    const runBtn = document.createElement('button');
    runBtn.id = 'v1426RunBtn';
    runBtn.type = 'button';
    runBtn.className = 'btn-sm';

    const refreshBtn = document.createElement('button');
    refreshBtn.id = 'v1426RefreshBtn';
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';

    actionGroup.append(runBtn, refreshBtn);
    hdrBar.append(titleGroup, actionGroup);

    // Load error banner with single Retry button.
    const errBox = document.createElement('div');
    errBox.id = 'v1426LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    setStyle(errBox, { marginBottom: '10px' });
    errBox.hidden = true;

    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    setStyle(errRow, { justifyContent: 'space-between' });
    const errText = document.createElement('span');
    errText.id = 'v1426LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1426Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errText, retryBtn);
    errBox.append(errRow);

    // Prominent partial / failed status banner.
    const warnBanner = document.createElement('div');
    warnBanner.id = 'v1426WarnBanner';
    warnBanner.className = 'warn-banner';
    warnBanner.setAttribute('role', 'alert');
    setStyle(warnBanner, { marginBottom: '10px' });
    warnBanner.hidden = true;

    // Summary row: Status | Last backup | Confirmation policy.
    const summaryRow = document.createElement('div');
    summaryRow.className = 'v14-row';
    setStyle(summaryRow, { marginBottom: '12px' });

    const statusCol = document.createElement('div');
    statusCol.className = 'kpi-tile';
    const statusLbl = document.createElement('strong');
    statusLbl.id = 'v1426Main';
    const statusVal = document.createElement('div');
    statusVal.id = 'v1426StatusVal';
    statusVal.setAttribute('role', 'status');
    statusVal.setAttribute('aria-live', 'polite');
    const statusNote = document.createElement('div');
    statusNote.id = 'v1426StatusNote';
    statusNote.className = 'muted';
    statusCol.append(statusLbl, statusVal, statusNote);

    const lastCol = document.createElement('div');
    lastCol.className = 'kpi-tile';
    const lastLbl = document.createElement('strong');
    lastLbl.id = 'v1426Second';
    const lastVal = document.createElement('div');
    lastVal.id = 'v1426LastVal';
    const lastMeta = document.createElement('div');
    lastMeta.id = 'v1426LastMeta';
    lastMeta.className = 'muted';
    lastCol.append(lastLbl, lastVal, lastMeta);

    const policyCol = document.createElement('div');
    policyCol.className = 'kpi-tile';
    const policyLbl = document.createElement('strong');
    policyLbl.id = 'v1426PolicyLbl';
    const policyNote = document.createElement('div');
    policyNote.id = 'v1426PolicyNote';
    policyNote.className = 'muted';
    policyCol.append(policyLbl, policyNote);

    summaryRow.append(statusCol, lastCol, policyCol);

    // Per-DB verification results table (always renders each DB independently).
    const filesRegion = document.createElement('div');
    filesRegion.id = 'v1426FilesRegion';
    filesRegion.setAttribute('role', 'region');
    filesRegion.setAttribute('tabindex', '0');
    setStyle(filesRegion, { marginBottom: '12px' });

    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1426ThDb', 'v1426ThResult', 'v1426ThCheckedAt', 'v1426ThSize']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);

    const tbody = document.createElement('tbody');
    tbody.id = 'v1426FilesBody';
    table.append(thead, tbody);
    filesRegion.append(table);

    // Closed <details> with #v1426More summary and action note.
    const details = document.createElement('details');
    details.id = 'v1426Details';
    const summary = document.createElement('summary');
    summary.id = 'v1426More';
    setStyle(summary, { cursor: 'pointer' });

    const detailsBody = document.createElement('div');
    setStyle(detailsBody, { marginTop: '8px' });
    const detailsNote = document.createElement('p');
    detailsNote.id = 'v1426DetailsNote';
    detailsNote.className = 'muted';
    setStyle(detailsNote, { margin: '0 0 8px 0' });
    const detailsRunBtn = document.createElement('button');
    detailsRunBtn.id = 'v1426DetailsRunBtn';
    detailsRunBtn.type = 'button';
    detailsRunBtn.className = 'btn-sm';
    detailsBody.append(detailsNote, detailsRunBtn);
    details.append(summary, detailsBody);

    root.replaceChildren(hdrBar, errBox, warnBanner, summaryRow, filesRegion, details);

    // Wire events once.
    runBtn.onclick = () => triggerBackupRun();
    detailsRunBtn.onclick = () => triggerBackupRun();
    refreshBtn.onclick = () => loadStatus({ fromUser: true });
    retryBtn.onclick = () => loadStatus({ fromUser: true });

    applyLocalization();
  }

  function applyLocalization() {
    const t = bt();
    const setTxt = (id, text) => {
      const el = byId(id);
      if (el) el.textContent = text;
    };
    setTxt('v1426Btn', t.btn);
    setTxt('v1426Title', t.title);
    setTxt('v1426Main', t.main);
    setTxt('v1426Second', t.second);
    setTxt('v1426More', t.more);
    setTxt('v1426LocalBadge', t.localOnlyBadge);
    setTxt('v1426RunBtn', t.runNow);
    setTxt('v1426DetailsRunBtn', t.runNow);
    setTxt('v1426RefreshBtn', t.refresh);
    setTxt('v1426Retry', t.retry);
    setTxt('v1426LoadErrText', t.errLoad);
    setTxt('v1426PolicyLbl', t.localOnlyBadge);
    setTxt('v1426PolicyNote', t.confirmedOnlyNote);
    setTxt('v1426DetailsNote', t.detailsNote);
    setTxt('v1426ThDb', t.thDb);
    setTxt('v1426ThResult', t.thResult);
    setTxt('v1426ThCheckedAt', t.thCheckedAt);
    setTxt('v1426ThSize', t.thSize);

    const reg = byId('v1426FilesRegion');
    if (reg) reg.setAttribute('aria-label', t.filesRegion);

    renderState();
  }

  function renderState() {
    const t = bt();
    const badge = byId('v1426StatusBadge');
    const statusVal = byId('v1426StatusVal');
    const statusNote = byId('v1426StatusNote');
    const lastVal = byId('v1426LastVal');
    const lastMeta = byId('v1426LastMeta');
    const warnBanner = byId('v1426WarnBanner');
    const errBox = byId('v1426LoadErr');
    const runBtn = byId('v1426RunBtn');
    const detailsRunBtn = byId('v1426DetailsRunBtn');
    const tbody = byId('v1426FilesBody');

    if (errBox) errBox.hidden = !loadFailed;

    const statusLabel = loading && !state.busy && !state.last
      ? t.loading
      : state.busy
        ? t.stateBusy
        : state.ready
          ? t.stateReady
          : t.stateUnavailable;

    if (badge) {
      badge.textContent = statusLabel;
      badge.className = 'badge' + (state.busy ? ' warn' : state.ready ? ' ok' : '');
    }
    if (statusVal) statusVal.textContent = statusLabel;
    if (statusNote) statusNote.textContent = state.ready || state.busy ? '' : reasonText(state.reason);

    const disableRun = runningRequest || state.busy || !state.ready;
    if (runBtn) runBtn.disabled = disableRun;
    if (detailsRunBtn) detailsRunBtn.disabled = disableRun;

    const last = state.last;
    if (!last) {
      if (lastVal) lastVal.textContent = t.noBackupsYet;
      if (lastMeta) lastMeta.textContent = '';
      if (warnBanner) {
        warnBanner.textContent = '';
        warnBanner.hidden = true;
      }
    } else {
      if (lastVal) lastVal.textContent = `${lastStateLabel(last.state)} · ${formatBytes(last.bytes)}`;
      if (lastMeta) lastMeta.textContent = `${t.idLabel}: ${last.id} · ${formatUtcAndLocal(last.utc)}`;

      if (warnBanner) {
        if (last.state === 'partial') {
          warnBanner.textContent = t.partialBanner;
          warnBanner.hidden = false;
        } else if (last.state === 'failed' || last.state === 'cancelled') {
          warnBanner.textContent = t.failedBanner;
          warnBanner.hidden = false;
        } else {
          warnBanner.textContent = '';
          warnBanner.hidden = true;
        }
      }
    }

    if (!tbody) return;
    tbody.replaceChildren();
    const files = Array.isArray(last?.files) ? last.files : [];
    if (files.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'muted';
      td.textContent = t.noBackupsYet;
      tr.append(td);
      tbody.append(tr);
      return;
    }

    for (const f of files) {
      const tr = document.createElement('tr');

      const tdKind = document.createElement('td');
      tdKind.textContent = dbKindLabel(f.kind);

      const tdState = document.createElement('td');
      const stBadge = document.createElement('span');
      stBadge.className = 'badge' + (f.state === 'ok' ? ' ok' : ' warn');
      stBadge.textContent = fileStateLabel(f.state);
      tdState.append(stBadge);

      const tdUtc = document.createElement('td');
      tdUtc.className = 'mono';
      tdUtc.textContent = formatUtcAndLocal(f.utc);

      const tdBytes = document.createElement('td');
      tdBytes.className = 'mono';
      tdBytes.textContent = formatBytes(f.bytes);

      tr.append(tdKind, tdState, tdUtc, tdBytes);
      tbody.append(tr);
    }
  }

  async function loadStatus(opts = {}) {
    if (typeof apiRequest !== 'function') return false;
    const isCurrent = loadReq.begin();
    const sig = opts.signal
      || (activeSignal && !activeSignal.aborted ? activeSignal : undefined);

    if (!opts.fromPoll) {
      loading = true;
      renderState();
    }

    const reqOpts = sig ? { signal: sig } : undefined;
    const res = await apiRequest(API_STATUS, reqOpts, isCurrent);
    if (!isCurrent()) return false;

    loading = false;
    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      if (res && res.status === 403 && res.data?.code === 'local_only') {
        state.ready = false;
        state.busy = false;
        state.reason = 'local_only';
        loadFailed = false;
        stopPolling();
        renderState();
        return false;
      }
      loadFailed = true;
      stopPolling();
      renderState();
      return false;
    }

    const wasBusy = state.busy;
    const d = res.data;
    state.ready = !!d.ready;
    state.busy = !!d.busy;
    state.reason = d.reason || null;
    state.last = d.last && typeof d.last === 'object' ? d.last : null;
    loadFailed = false;
    renderState();

    if (state.busy) {
      schedulePoll();
    } else {
      stopPolling();
      if (wasBusy && state.last && state.last.id && state.last.id !== lastNotifiedId) {
        lastNotifiedId = state.last.id;
        const t = bt();
        if (typeof toast === 'function') {
          if (state.last.state === 'complete') toast(t.doneToast);
          else toast(t.partialToast, 'warn');
        }
      }
    }
    return true;
  }

  async function triggerBackupRun() {
    if (runningRequest || state.busy || typeof apiRequest !== 'function') return false;
    const t = bt();

    if (typeof bsConfirm === 'function') {
      const confirmed = await bsConfirm(t.confirmBody, {
        title: t.confirmTitle,
        okText: t.confirmOk,
        cancelText: t.confirmCancel,
      });
      if (!confirmed) return false;
    }

    runningRequest = true;
    renderState();
    try {
      // Never bind POST to a view AbortSignal so confirmed backup starts cleanly across tab switches.
      const res = await apiRequest(API_RUN, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ confirm: true }),
      });

      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const code = res?.data?.code || res?.code || '';
        const msg = code === 'busy'
          ? t.busyToast
          : reasonText(code) || res?.message || t.errRun;
        if (typeof toast === 'function') toast(msg, code === 'busy' ? 'warn' : 'err');
        await loadStatus({ fromPoll: true });
        return false;
      }

      state.busy = true;
      renderState();
      if (typeof toast === 'function') toast(t.startedToast);
      schedulePoll();
      return true;
    } finally {
      runningRequest = false;
      renderState();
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
    loadStatus({ signal: activeSignal });
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
    stopPolling();
    loadReq.cancel();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: 'v1426',
      tab: 'access',
      key: 'backups',
      readOnly: true,
      title: {
        ru: V14_BACKUPS_I18N.ru.title,
        en: V14_BACKUPS_I18N.en.title,
      },
      aliases: 'база персонажи аккаунты копия vacuum backup auth characters',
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
    refresh: () => loadStatus({ fromUser: true }),
    runNow: triggerBackupRun,
    getState: () => ({ ...state, loading, loadFailed, active }),
    root: () => rootEl,
  };
})();

if (typeof window !== 'undefined') window.v14Backups = v14Backups;
