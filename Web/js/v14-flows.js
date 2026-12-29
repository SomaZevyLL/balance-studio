// Balance Studio V14-41 Economy flows (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14 / apiRequest() exclusively, never resets studioSignal.
const V14_FLOWS_I18N = {
  ru: {
    btn: 'Баланс находок',
    title: 'Баланс находок',
    subtitle: 'Управление сбором почасовой статистики и публикацией анонимной сводки на гостевой портал :7076.',
    controlsTitle: 'Управление сбором и публикацией',
    reportTitle: 'Почасовой отчёт',
    main: 'Поднято',
    second: 'Продано торговцу',
    more: 'Изменение золота',
    goldSub: 'уже включает подбор',
    on: 'Включить сбор',
    preview: 'Примерить',
    refresh: 'Обновить',
    retry: 'Повторить',
    publishLbl: 'Публиковать сводку гостям (:7076)',
    hoursLbl: 'Окно истории (ч)',
    hourFilterLbl: 'Час (UTC)',
    allHours: 'Все часы',
    search: 'Предмет',
    searchPh: 'Фильтр по названию или тиру…',
    previous: 'Назад',
    next: 'Далее',
    noResults: 'По текущим фильтрам строк не найдено.',
    stateDisabledTitle: 'Сбор баланса находок выключен',
    stateDisabledSub: 'Включите сбор в блоке управления выше и сохраните настройки, чтобы собирать почасовые данные.',
    stateEmptyTitle: 'За выбранное окно данных пока нет',
    stateEmptySub: 'Строки появятся после завершённых игровых событий подбора, продаж, крафта или замеров золота.',
    stateErrTitle: 'Не удалось загрузить баланс находок',
    stateErrSub: 'Проверьте доступность сервера и повторите запрос.',
    statusOff: 'Выключено',
    statusOn: 'Сбор активен',
    statusPub: 'Сбор и публикация',
    privacyNote: 'Настройки приватны и исключены из профилей и гостевых заметок. Гости видят только завершённые UTC-часы с 5 и более разными аккаунтами без имён.',
    goldNote: 'Δ золота уже включает подобранное золото — не суммируйте его со строками подбора. Разрывы между замерами (выход игрока) начинают новую базу.',
    goldGapWarn: 'Зафиксированы разрывы выборки золота — для отключённых аккаунтов база сбрасывалась.',
    coverageTitle: 'Охват источников',
    covPicked: 'Подбор с земли',
    covVendor: 'Продажа торговцу',
    covCraft: 'Применение валют',
    covGold: 'Выборка золота (60 с)',
    covOn: 'активно',
    covOff: 'выкл.',
    windowLbl: (from, to) => `Окно: ${from} — ${to}`,
    thHour: 'Час (UTC)',
    thItem: 'Предмет',
    thTier: 'Тир',
    thPicked: 'Поднято',
    thSold: 'Продано',
    thReward: 'Награда',
    thCrafts: 'Применений',
    thGoldDelta: 'Δ Золото',
    rowsRegion: 'Сводка потоков экономики по часам',
    previewTitle: 'Сводка настроек сбора',
    previewOff: 'Сбор выключен: подписки и таймер золота не зарегистрированы.',
    previewOn: (hrs, pub) => `Сбор за ${hrs} ч. Публикация гостям: ${pub ? 'да (≥5 аккаунтов, завершённые часы)' : 'нет'}.`,
    errHours: 'Введите целое число от 1 до 168.',
    errLoad: 'Не удалось загрузить баланс находок.',
    errSave: 'Не удалось сохранить настройки баланса находок.',
    errConflict: 'Настройки изменились в другой вкладке. Обновите раздел и повторите.',
    toastSaved: 'Настройки баланса находок сохранены.',
    loading: 'Загрузка баланса находок…',
    resetAria: 'Вернуть 24 ч',
  },
  en: {
    btn: 'Economy flows',
    title: 'Economy flows',
    subtitle: 'Manage hourly flow collection and anonymous guest portal (:7076) publication.',
    controlsTitle: 'Collection & publication settings',
    reportTitle: 'Hourly report',
    main: 'Picked up',
    second: 'Sold to vendor',
    more: 'Gold change',
    goldSub: 'already includes pickups',
    on: 'Enable collection',
    preview: 'Preview',
    refresh: 'Refresh',
    retry: 'Retry',
    publishLbl: 'Publish guest summary (:7076)',
    hoursLbl: 'History window (h)',
    hourFilterLbl: 'Hour (UTC)',
    allHours: 'All hours',
    search: 'Item',
    searchPh: 'Filter by item or tier…',
    previous: 'Previous',
    next: 'Next',
    noResults: 'No rows match the active filters.',
    stateDisabledTitle: 'Economy flow collection is disabled',
    stateDisabledSub: 'Enable collection above and save settings to start recording hourly pickups, sales, crafts, and gold change.',
    stateEmptyTitle: 'No flow data recorded for this window',
    stateEmptySub: 'Rows will appear once completed pickups, vendor sales, crafts, or gold samples are logged.',
    stateErrTitle: 'Could not load economy flows',
    stateErrSub: 'Check server availability and retry.',
    statusOff: 'Disabled',
    statusOn: 'Collecting',
    statusPub: 'Collecting & publishing',
    privacyNote: 'Settings are private and excluded from presets and guest patch notes. Guests see only completed UTC hours with at least 5 distinct accounts and no names.',
    goldNote: 'Gold delta already includes picked-up gold — do not sum it with pickup rows. Offline gaps start a fresh baseline.',
    goldGapWarn: 'Gold sampling gaps were detected; baselines reset when accounts went offline.',
    coverageTitle: 'Source coverage',
    covPicked: 'Ground pickups',
    covVendor: 'Vendor sales',
    covCraft: 'Currency crafts',
    covGold: 'Gold sample (60 s)',
    covOn: 'active',
    covOff: 'off',
    windowLbl: (from, to) => `Window: ${from} — ${to}`,
    thHour: 'Hour (UTC)',
    thItem: 'Item',
    thTier: 'Tier',
    thPicked: 'Picked up',
    thSold: 'Sold',
    thReward: 'Reward',
    thCrafts: 'Craft uses',
    thGoldDelta: 'Gold delta',
    rowsRegion: 'Hourly economy flow breakdown',
    previewTitle: 'Collection settings preview',
    previewOff: 'Collection disabled: no event handlers or gold timer are registered.',
    previewOn: (hrs, pub) => `Collecting ${hrs} h. Guest publication: ${pub ? 'enabled (≥5 accounts, completed hours)' : 'disabled'}.`,
    errHours: 'Enter a whole number from 1 to 168.',
    errLoad: 'Could not load economy flows.',
    errSave: 'Could not save economy flows settings.',
    errConflict: 'Settings changed elsewhere. Refresh this section and try again.',
    toastSaved: 'Economy flows settings saved.',
    loading: 'Loading economy flows…',
    resetAria: 'Reset to 24 h',
  }
};

const v14Flows = (() => {
  const VIEW_KEY = 'v1441';
  const SLUG = 'flows';
  const API_URL = '/api/v14/flows';
  const PAGE_SIZE = 12;

  let mounted = false;
  let loaded = false;
  let loading = false;
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let reqGen = 0;
  let saving = false;
  let loadFailed = false;
  let previewOpen = false;
  let navWired = false;
  let version = 0;

  let last = { enabled: false, publish: false, hours: 24 };
  let draft = { enabled: false, publish: false, hours: 24 };
  let hoursRaw = '24';
  let meta = {
    fromUtc: '',
    toUtc: '',
    coverage: { groundPicked: false, vendorSale: false, currencyCrafted: false, goldSample: false, goldIntervalSeconds: 60 },
    hasGoldGaps: false,
    rows: [],
  };
  let tableQuery = '';
  let hourFilter = '';
  let tablePage = 1;
  const ui = {};

  const curLang = () => (typeof lang !== 'undefined' && lang === 'en' ? 'en' : 'ru');
  const T = () => V14_FLOWS_I18N[curLang()];
  const cloneCfg = c => ({ enabled: Boolean(c?.enabled), publish: Boolean(c?.publish), hours: Number(c?.hours || 24) });
  const isDirty = () => draft.enabled !== last.enabled || draft.publish !== last.publish || draft.hours !== last.hours;
  const fmtHour = h => String(h || '').replace('T', ' ').replace(':00:00Z', ':00');

  function toastMsg(msg, tone) {
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function cancelLocal() {
    reqGen++;
    if (localCtrl) {
      try { localCtrl.abort(); } catch {}
      localCtrl = null;
    }
  }

  function notifyChanged() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined') return;
    navWired = true;
    studioNav.baseline(VIEW_KEY, () => ({
      enabled: draft.enabled,
      publish: draft.publish,
      hours: draft.hours,
    }));
    studioNav.register(VIEW_KEY, {
      save: saveChanges,
      discard: async () => {
        draft = cloneCfg(last);
        hoursRaw = String(draft.hours);
        paint();
        notifyChanged();
      },
    });
  }

  function validateHours() {
    const s = String(hoursRaw ?? '').trim();
    if (!/^\d+$/.test(s)) return { ok: false, error: T().errHours };
    const n = Number(s);
    if (!Number.isInteger(n) || n < 1 || n > 168) return { ok: false, error: T().errHours };
    return { ok: true, value: n };
  }

  async function loadData(preserveDraft) {
    cancelLocal();
    const myGen = reqGen;
    localCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
    loading = true;
    loadFailed = false;
    paint();

    const sig = localCtrl ? localCtrl.signal : viewSignal;
    let res;
    try {
      res = await apiRequest(API_URL, { method: 'GET', signal: sig });
    } catch {
      res = { ok: false, status: 0 };
    }
    if (!active || myGen !== reqGen) return;

    loading = false;
    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      paint();
      return;
    }

    version = Number(res.data.version || 0);
    const serverCfg = {
      enabled: Boolean(res.data.config?.enabled),
      publish: Boolean(res.data.config?.publish),
      hours: Number(res.data.config?.hours || 24),
    };
    meta = res.data.meta && typeof res.data.meta === 'object' ? res.data.meta : meta;
    last = cloneCfg(serverCfg);
    if (!preserveDraft) {
      draft = cloneCfg(serverCfg);
      hoursRaw = String(draft.hours);
    }
    loaded = true;
    wireNav();
    if (!preserveDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, cloneCfg(last));
    }
    paint();
    notifyChanged();
  }

  async function saveChanges() {
    const hv = validateHours();
    if (!hv.ok) {
      paint();
      toastMsg(hv.error, 'err');
      return false;
    }
    if (saving) return false;
    saving = true;
    paint();

    const body = {
      version,
      config: { enabled: Boolean(draft.enabled), publish: Boolean(draft.publish), hours: hv.value },
    };
    let res;
    try {
      res = await apiRequest(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
      });
    } catch {
      res = { ok: false, status: 0 };
    }
    saving = false;

    if (!res || !res.ok || !res.data || res.data.ok === false) {
      if (res?.status === 409) {
        if (typeof res.data?.version === 'number') version = res.data.version;
        toastMsg(T().errConflict, 'err');
      } else {
        toastMsg(T().errSave, 'err');
      }
      paint();
      return false;
    }

    version = Number(res.data.version || version);
    const accepted = cloneCfg(res.data.config || body.config);
    last = cloneCfg(accepted);
    draft = cloneCfg(accepted);
    hoursRaw = String(draft.hours);
    if (res.data.meta) meta = res.data.meta;
    if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, cloneCfg(accepted));
    }
    notifyChanged();
    paint();
    toastMsg(T().toastSaved, 'ok');
    return true;
  }

  function uniqueHours() {
    const rows = Array.isArray(meta?.rows) ? meta.rows : [];
    const seen = new Set();
    const out = [];
    for (const r of rows) {
      const h = String(r.hour || '');
      if (h && !seen.has(h)) {
        seen.add(h);
        out.push(h);
      }
    }
    return out;
  }

  function filteredRows() {
    const rows = Array.isArray(meta?.rows) ? meta.rows : [];
    const q = tableQuery.trim().toLowerCase();
    return rows.filter(r => {
      if (hourFilter && String(r.hour || '') !== hourFilter) return false;
      if (!q) return true;
      return String(r.label || '').toLowerCase().includes(q)
        || String(r.hour || '').toLowerCase().includes(q)
        || String(r.tier || '').toLowerCase().includes(q);
    });
  }

  function paintReportState() {
    const t = T();
    const allRows = Array.isArray(meta?.rows) ? meta.rows : [];

    // Rebuild hour selector options cleanly while preserving selection if still present.
    const hours = uniqueHours();
    if (hourFilter && !hours.includes(hourFilter)) hourFilter = '';
    ui.hourSel.replaceChildren();
    const allOpt = document.createElement('option');
    allOpt.value = '';
    allOpt.textContent = t.allHours;
    ui.hourSel.append(allOpt);
    for (const h of hours) {
      const opt = document.createElement('option');
      opt.value = h;
      opt.textContent = fmtHour(h);
      ui.hourSel.append(opt);
    }
    ui.hourSel.value = hourFilter;
    ui.hourSel.disabled = hours.length === 0;

    // Distinct report states: loading | error | disabled | empty | ready
    const setReportPanel = (cls, role, title, sub, withRetry) => {
      ui.reportStateBox.hidden = false;
      ui.reportStateBox.className = cls;
      ui.reportStateBox.setAttribute('role', role);
      const body = document.createElement('div');
      body.className = 'bsu-state-panel-body';
      const ttl = document.createElement('div');
      ttl.className = 'bsu-state-panel-title';
      ttl.textContent = title;
      body.append(ttl);
      if (sub) {
        const sb = document.createElement('div');
        sb.className = 'bsu-state-panel-sub';
        sb.textContent = sub;
        body.append(sb);
      }
      if (withRetry) {
        const btn = document.createElement('button');
        btn.id = 'v1441Retry';
        btn.type = 'button';
        btn.className = 'btn-sm';
        btn.textContent = t.retry;
        btn.onclick = () => loadData(isDirty());
        ui.reportStateBox.replaceChildren(body, btn);
      } else {
        ui.reportStateBox.replaceChildren(body);
      }
      ui.region.hidden = true;
      ui.pager.hidden = true;
      ui.tbody.replaceChildren();
    };

    if (loading && !loaded) {
      setReportPanel('bsu-state-panel', 'status', t.loading, '', false);
      return;
    }
    if (loadFailed) {
      setReportPanel('bsu-state-panel bsu-state-panel--error', 'alert', t.stateErrTitle, t.stateErrSub, true);
      return;
    }
    if (!last.enabled && !draft.enabled && allRows.length === 0) {
      setReportPanel('bsu-state-panel bsu-state-panel--empty', 'status', t.stateDisabledTitle, t.stateDisabledSub, false);
      return;
    }
    if (allRows.length === 0) {
      setReportPanel('bsu-state-panel bsu-state-panel--empty', 'status', t.stateEmptyTitle, t.stateEmptySub, false);
      return;
    }

    const list = filteredRows();
    if (list.length === 0) {
      setReportPanel('bsu-state-panel bsu-state-panel--empty', 'status', t.noResults, '', false);
      return;
    }

    ui.reportStateBox.hidden = true;
    ui.region.hidden = false;

    const totalPages = Math.max(1, Math.ceil(list.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;

    const start = (tablePage - 1) * PAGE_SIZE;
    const slice = list.slice(start, start + PAGE_SIZE);
    ui.tbody.replaceChildren();

    for (const r of slice) {
      const tr = document.createElement('tr');
      const cells = [
        fmtHour(r.hour),
        String(r.label || ''),
        r.tier ? String(r.tier) : '—',
        String(r.picked ?? 0),
        String(r.sold ?? 0),
        String(r.reward ?? 0),
        String(r.craftEvents ?? 0),
        String(r.goldDelta ?? 0),
      ];
      for (const text of cells) {
        const td = document.createElement('td');
        td.textContent = text;
        tr.append(td);
      }
      ui.tbody.append(tr);
    }

    ui.pager.hidden = totalPages <= 1;
    ui.pageOut.textContent = `${tablePage} / ${totalPages}`;
    ui.prevPageBtn.disabled = tablePage <= 1;
    ui.nextPageBtn.disabled = tablePage >= totalPages;
  }

  function paint() {
    if (!mounted) return;
    const t = T();
    const titleEl = document.getElementById('v1441Title');
    if (titleEl) titleEl.textContent = t.title;
    const btnEl = document.getElementById('v1441Btn');
    if (btnEl) {
      const rLbl = typeof studioRoutes !== 'undefined' && studioRoutes.labels?.['gamba/flows'];
      const txt = rLbl ? rLbl[curLang() === 'en' ? 1 : 0] : t.btn;
      const lbl = btnEl.querySelector?.('.gamba-sub-lbl, .tab-label');
      if (lbl) lbl.textContent = txt;
      else if (typeof setTabButtonText === 'function') setTabButtonText(btnEl, txt);
      else btnEl.textContent = txt;
    }

    ui.subtitle.textContent = t.subtitle;
    ui.controlsTitle.textContent = t.controlsTitle;
    ui.reportTitle.textContent = t.reportTitle;

    ui.onLbl.textContent = t.on;
    ui.onCb.checked = Boolean(draft.enabled);
    ui.onCb.disabled = saving;
    ui.pubLbl.textContent = t.publishLbl;
    ui.pubCb.checked = Boolean(draft.publish);
    ui.pubCb.disabled = saving;
    ui.statusBadge.textContent = !draft.enabled ? t.statusOff : (draft.publish ? t.statusPub : t.statusOn);
    ui.statusBadge.className = 'badge' + (draft.enabled ? ' ok' : '');
    ui.tryBtn.textContent = t.preview;
    ui.refreshBtn.textContent = t.refresh;

    ui.hoursLbl.textContent = t.hoursLbl;
    ui.hoursIn.value = hoursRaw;
    ui.hoursIn.disabled = saving;
    ui.hoursRange.value = String(Math.min(168, Math.max(1, draft.hours)));
    ui.hoursRange.disabled = saving;
    ui.hoursReset.hidden = hoursRaw.trim() === '24';
    ui.hoursReset.setAttribute('aria-label', t.resetAria);

    const hv = validateHours();
    ui.hoursErr.hidden = hv.ok;
    ui.hoursErr.textContent = hv.ok ? '' : hv.error;
    ui.hoursIn.setAttribute('aria-invalid', String(!hv.ok));

    const rows = Array.isArray(meta?.rows) ? meta.rows : [];
    const totalPicked = rows.reduce((s, r) => s + Number(r.picked || 0), 0);
    const totalSold = rows.reduce((s, r) => s + Number(r.sold || 0), 0);
    const totalGoldDelta = rows.reduce((s, r) => s + Number(r.goldDelta || 0), 0);
    ui.mainLbl.textContent = t.main;
    ui.mainVal.textContent = String(totalPicked);
    ui.secondLbl.textContent = t.second;
    ui.secondVal.textContent = String(totalSold);
    ui.goldKpiLbl.textContent = t.more;
    ui.goldKpiVal.textContent = String(totalGoldDelta);
    ui.goldKpiSub.textContent = t.goldSub;
    ui.privacyNote.textContent = t.privacyNote;

    ui.goldNote.textContent = t.goldNote;
    ui.goldDeltaVal.textContent = `${t.thGoldDelta}: ${totalGoldDelta}`;
    ui.goldGapWarn.hidden = !meta?.hasGoldGaps;
    ui.goldGapWarn.textContent = t.goldGapWarn;

    const cov = meta?.coverage || {};
    ui.covTitle.textContent = t.coverageTitle;
    ui.covList.replaceChildren();
    for (const [lbl, on] of [
      [t.covPicked, Boolean(cov.groundPicked)],
      [t.covVendor, Boolean(cov.vendorSale)],
      [t.covCraft, Boolean(cov.currencyCrafted)],
      [t.covGold, Boolean(cov.goldSample)],
    ]) {
      const span = document.createElement('span');
      span.className = 'badge' + (on ? ' ok' : '');
      span.textContent = `${lbl}: ${on ? t.covOn : t.covOff}`;
      ui.covList.append(span);
    }

    ui.windowInfo.textContent = meta?.fromUtc && meta?.toUtc
      ? t.windowLbl(meta.fromUtc.replace('T', ' ').replace('Z', ''), meta.toUtc.replace('T', ' ').replace('Z', ''))
      : '';

    ui.previewBox.hidden = !previewOpen;
    ui.previewTitle.textContent = t.previewTitle;
    ui.previewBody.textContent = draft.enabled ? t.previewOn(draft.hours, draft.publish) : t.previewOff;

    ui.hourFilterLbl.textContent = t.hourFilterLbl;
    ui.searchLbl.textContent = t.search;
    ui.searchIn.placeholder = t.searchPh;
    ui.thHour.textContent = t.thHour;
    ui.thItem.textContent = t.thItem;
    ui.thTier.textContent = t.thTier;
    ui.thPicked.textContent = t.thPicked;
    ui.thSold.textContent = t.thSold;
    ui.thReward.textContent = t.thReward;
    ui.thCrafts.textContent = t.thCrafts;
    ui.thGoldDelta.textContent = t.thGoldDelta;
    ui.region.setAttribute('aria-label', t.rowsRegion);
    ui.prevPageBtn.textContent = t.previous;
    ui.nextPageBtn.textContent = t.next;

    paintReportState();
  }

  function mount(root) {
    if (mounted || !root) return;
    mounted = true;

    const headerBar = document.createElement('div');
    headerBar.className = 'bsu-header';
    const headerMain = document.createElement('div');
    headerMain.className = 'bsu-header-main';
    const titleEl = document.getElementById('v1441Title');
    const titleLine = document.createElement('div');
    titleLine.className = 'v14-tools';
    const statusBadge = document.createElement('span');
    statusBadge.className = 'badge';
    if (titleEl) {
      titleEl.className = 'bsu-title';
      titleLine.append(titleEl, statusBadge);
    } else {
      titleLine.append(statusBadge);
    }
    const subtitle = document.createElement('p');
    subtitle.className = 'bsu-subtitle';
    headerMain.append(titleLine, subtitle);

    const headerActions = document.createElement('div');
    headerActions.className = 'bsu-header-actions';
    const tryBtn = document.createElement('button');
    tryBtn.type = 'button';
    tryBtn.className = 'btn-sm';
    tryBtn.onclick = () => { previewOpen = !previewOpen; paint(); };
    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.onclick = () => loadData(isDirty());
    headerActions.append(tryBtn, refreshBtn);
    headerBar.append(headerMain, headerActions);

    // Live KPI summary row.
    const kpiRow = document.createElement('div');
    kpiRow.className = 'bsu-backup-grid';
    const mkStat = (id) => {
      const box = document.createElement('div');
      box.className = 'bsu-backup-tile';
      const lbl = document.createElement('span');
      lbl.id = id;
      lbl.className = 'bsu-backup-tile-lbl';
      const val = document.createElement('div');
      val.className = 'bsu-backup-tile-val';
      const sub = document.createElement('div');
      sub.className = 'bsu-backup-tile-meta';
      box.append(lbl, val, sub);
      return { box, lbl, val, sub };
    };
    const mStat = mkStat('v1441Main');
    const sStat = mkStat('v1441Second');
    const gStat = mkStat('v1441More');
    kpiRow.append(mStat.box, sStat.box, gStat.box);

    // Section 1: Controls card (separated from report).
    const controlsCard = document.createElement('div');
    controlsCard.className = 'bsu-flows-section';
    const controlsTitle = document.createElement('h3');
    controlsTitle.className = 'bsu-flows-section-title';

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    const onWrap = document.createElement('label');
    onWrap.className = 'chk-label';
    const onCb = document.createElement('input');
    onCb.type = 'checkbox';
    onCb.className = 'bs-toggle';
    onCb.id = 'v1441On';
    onCb.onchange = () => { draft.enabled = onCb.checked; paint(); notifyChanged(); };
    const onLbl = document.createElement('span');
    onWrap.append(onCb, onLbl);

    const pubWrap = document.createElement('label');
    pubWrap.className = 'chk-label';
    const pubCb = document.createElement('input');
    pubCb.type = 'checkbox';
    pubCb.className = 'bs-toggle';
    pubCb.id = 'v1441Publish';
    pubCb.onchange = () => { draft.publish = pubCb.checked; paint(); notifyChanged(); };
    const pubLbl = document.createElement('span');
    pubWrap.append(pubCb, pubLbl);
    topTools.append(onWrap, pubWrap);

    const hrsWrap = document.createElement('label');
    hrsWrap.setAttribute('for', 'v1441Hours');
    const hoursLbl = document.createElement('span');
    const hrsTools = document.createElement('div');
    hrsTools.className = 'v14-tools';
    const hoursRange = document.createElement('input');
    hoursRange.type = 'range'; hoursRange.min = '1'; hoursRange.max = '168'; hoursRange.step = '1';
    const hoursIn = document.createElement('input');
    hoursIn.type = 'number'; hoursIn.id = 'v1441Hours'; hoursIn.min = '1'; hoursIn.max = '168'; hoursIn.step = '1';
    hoursIn.setAttribute('aria-describedby', 'v1441HoursErr');
    const rstSpan = document.createElement('span');
    const hoursReset = document.createElement('button');
    hoursReset.type = 'button'; hoursReset.className = 'btn-sm'; hoursReset.textContent = '↺';
    hoursReset.onclick = () => {
      draft.hours = 24; hoursRaw = '24'; paint(); notifyChanged();
    };
    rstSpan.append(hoursReset);
    hoursRange.oninput = () => {
      hoursRaw = String(hoursRange.value);
      draft.hours = Number(hoursRange.value);
      paint();
      notifyChanged();
    };
    hoursIn.oninput = () => {
      hoursRaw = String(hoursIn.value);
      const v = validateHours();
      if (v.ok) draft.hours = v.value;
      paint();
      notifyChanged();
    };
    hrsTools.append(hoursRange, hoursIn, rstSpan);
    const hoursErr = document.createElement('small');
    hoursErr.id = 'v1441HoursErr';
    hoursErr.setAttribute('role', 'alert');
    hoursErr.style.color = 'var(--danger)';
    hoursErr.hidden = true;
    hrsWrap.append(hoursLbl, hrsTools, hoursErr);

    const privacyNote = document.createElement('p');
    privacyNote.className = 'muted';

    const covTitle = document.createElement('strong');
    const covList = document.createElement('div');
    covList.className = 'v14-tools';

    const previewBox = document.createElement('div');
    previewBox.className = 'bsu-state-panel';
    previewBox.hidden = true;
    const previewBodyWrap = document.createElement('div');
    previewBodyWrap.className = 'bsu-state-panel-body';
    const previewTitle = document.createElement('div');
    previewTitle.className = 'bsu-state-panel-title';
    const previewBody = document.createElement('div');
    previewBody.className = 'bsu-state-panel-sub';
    previewBodyWrap.append(previewTitle, previewBody);
    previewBox.append(previewBodyWrap);

    controlsCard.append(controlsTitle, topTools, hrsWrap, privacyNote, covTitle, covList, previewBox);

    // Section 2: Report card (separated from controls, with hour & item filters + gold delta callout).
    const reportCard = document.createElement('div');
    reportCard.className = 'bsu-flows-section';
    const reportHead = document.createElement('div');
    reportHead.className = 'v14-tools';
    reportHead.style.justifyContent = 'space-between';
    const reportTitle = document.createElement('h3');
    reportTitle.className = 'bsu-flows-section-title';
    const windowInfo = document.createElement('span');
    windowInfo.className = 'muted';
    reportHead.append(reportTitle, windowInfo);

    const goldCallout = document.createElement('div');
    goldCallout.className = 'bsu-gold-callout';
    goldCallout.setAttribute('role', 'note');
    const goldNote = document.createElement('span');
    const goldDeltaVal = document.createElement('strong');
    goldCallout.append(goldNote, goldDeltaVal);

    const goldGapWarn = document.createElement('div');
    goldGapWarn.className = 'warn-banner';
    goldGapWarn.setAttribute('role', 'alert');
    goldGapWarn.hidden = true;

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';

    const hourWrap = document.createElement('label');
    hourWrap.setAttribute('for', 'v1441HourFilter');
    const hourFilterLbl = document.createElement('span');
    const hourSel = document.createElement('select');
    hourSel.id = 'v1441HourFilter';
    hourSel.onchange = () => { hourFilter = hourSel.value; tablePage = 1; paintReportState(); };
    hourWrap.append(hourFilterLbl, hourSel);

    const searchWrap = document.createElement('label');
    searchWrap.setAttribute('for', 'v1441Search');
    const searchLbl = document.createElement('span');
    const searchIn = document.createElement('input');
    searchIn.type = 'search';
    searchIn.id = 'v1441Search';
    searchIn.maxLength = 80;
    searchIn.oninput = () => { tableQuery = searchIn.value; tablePage = 1; paintReportState(); };
    searchWrap.append(searchLbl, searchIn);

    tblTools.append(hourWrap, searchWrap);

    const reportStateBox = document.createElement('div');
    reportStateBox.id = 'v1441ReportState';
    reportStateBox.hidden = true;

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');
    const table = document.createElement('table');
    table.className = 'bsu-table';
    const thead = document.createElement('thead');
    const hr = document.createElement('tr');
    const thHour = document.createElement('th'); thHour.scope = 'col';
    const thItem = document.createElement('th'); thItem.scope = 'col';
    const thTier = document.createElement('th'); thTier.scope = 'col';
    const thPicked = document.createElement('th'); thPicked.scope = 'col';
    const thSold = document.createElement('th'); thSold.scope = 'col';
    const thReward = document.createElement('th'); thReward.scope = 'col';
    const thCrafts = document.createElement('th'); thCrafts.scope = 'col';
    const thGoldDelta = document.createElement('th'); thGoldDelta.scope = 'col';
    hr.append(thHour, thItem, thTier, thPicked, thSold, thReward, thCrafts, thGoldDelta);
    thead.append(hr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1441Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    const prevPageBtn = document.createElement('button');
    prevPageBtn.type = 'button'; prevPageBtn.className = 'btn-sm';
    prevPageBtn.onclick = () => { if (tablePage > 1) { tablePage--; paintReportState(); } };
    const pageOut = document.createElement('output');
    pageOut.setAttribute('aria-live', 'polite');
    const nextPageBtn = document.createElement('button');
    nextPageBtn.type = 'button'; nextPageBtn.className = 'btn-sm';
    nextPageBtn.onclick = () => { tablePage++; paintReportState(); };
    pager.append(prevPageBtn, pageOut, nextPageBtn);

    reportCard.append(reportHead, goldCallout, goldGapWarn, tblTools, reportStateBox, region, pager);
    root.append(headerBar, kpiRow, controlsCard, reportCard);

    Object.assign(ui, {
      subtitle, controlsTitle, reportTitle,
      onCb, onLbl, pubCb, pubLbl, statusBadge, tryBtn, refreshBtn,
      mainLbl: mStat.lbl, mainVal: mStat.val,
      secondLbl: sStat.lbl, secondVal: sStat.val,
      goldKpiLbl: gStat.lbl, goldKpiVal: gStat.val, goldKpiSub: gStat.sub,
      hoursLbl, hoursRange, hoursIn, hoursReset, hoursErr,
      privacyNote, covTitle, covList, windowInfo,
      previewBox, previewTitle, previewBody,
      goldDeltaVal, goldNote, goldGapWarn,
      hourFilterLbl, hourSel, searchLbl, searchIn, reportStateBox,
      region, thHour, thItem, thTier, thPicked, thSold, thReward, thCrafts, thGoldDelta,
      tbody, pager, prevPageBtn, pageOut, nextPageBtn,
    });
    paint();
  }

  function enter(_root, signal) {
    active = true;
    viewSignal = signal;
    loadData(isDirty());
  }

  function localize() {
    if (!mounted) return;
    paint();
  }

  function leave() {
    active = false;
    cancelLocal();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'gamba',
      key: SLUG,
      title: { ru: V14_FLOWS_I18N.ru.btn, en: V14_FLOWS_I18N.en.btn },
      desc: { ru: 'Сравнение найденных валют, наград и расхода за час', en: 'Hourly item pickups, vendor sales, crafts and gold delta' },
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    getState: () => ({ loaded, active, dirty: isDirty(), draft: cloneCfg(draft), version }),
    isDirty,
    setHoursForTest: h => { hoursRaw = String(h); const v = validateHours(); if (v.ok) draft.hours = v.value; paint(); notifyChanged(); return v.ok; },
    setPublishForTest: p => { draft.publish = Boolean(p); paint(); notifyChanged(); },
    discard: () => { draft = cloneCfg(last); hoursRaw = String(draft.hours); paint(); notifyChanged(); },
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Flows = v14Flows;
