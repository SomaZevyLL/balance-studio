// Balance Studio V14-41 Economy flows (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14 / apiRequest() exclusively, never resets studioSignal.
const V14_FLOWS_I18N = {
  ru: {
    btn: 'Баланс находок',
    title: 'Баланс находок',
    main: 'Поднято',
    second: 'Продано торговцу',
    more: 'Изменение золота',
    on: 'Включить',
    preview: 'Примерить',
    refresh: 'Обновить',
    retry: 'Повторить',
    publishLbl: 'Публиковать сводку гостям',
    hoursLbl: 'Окно истории (ч)',
    search: 'Поиск',
    searchPh: 'Фильтр предметов…',
    previous: 'Назад',
    next: 'Далее',
    noResults: 'Ничего не найдено',
    statusOff: 'Выключено',
    statusOn: 'Сбор активен',
    statusPub: 'Сбор и публикация',
    privacyNote: 'Настройки приватны и исключены из профилей и гостевых заметок. Гости видят только завершённые UTC-часы с 5 и более разными аккаунтами без имён.',
    goldNote: 'Изменение золота уже включает подобранное золото и не суммируется с ним. Разрывы между замерами (выход игрока) начинают новую базу.',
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
    main: 'Picked up',
    second: 'Sold to vendor',
    more: 'Gold change',
    on: 'Enable',
    preview: 'Preview',
    refresh: 'Refresh',
    retry: 'Retry',
    publishLbl: 'Publish guest summary',
    hoursLbl: 'History window (h)',
    search: 'Search',
    searchPh: 'Filter items…',
    previous: 'Previous',
    next: 'Next',
    noResults: 'No results',
    statusOff: 'Disabled',
    statusOn: 'Collecting',
    statusPub: 'Collecting & publishing',
    privacyNote: 'Settings are private and excluded from presets and guest patch notes. Guests see only completed UTC hours with at least 5 distinct accounts and no names.',
    goldNote: 'Gold change already includes picked-up gold and must not be summed with pickups. Offline gaps start a fresh baseline.',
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
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let reqGen = 0;
  let saving = false;
  let loadFailed = false;
  let previewOpen = false;
  let detailsOpen = false;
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
  let tablePage = 1;
  const ui = {};

  const curLang = () => (typeof lang !== 'undefined' && lang === 'en' ? 'en' : 'ru');
  const T = () => V14_FLOWS_I18N[curLang()];
  const cloneCfg = c => ({ enabled: Boolean(c?.enabled), publish: Boolean(c?.publish), hours: Number(c?.hours || 24) });
  const isDirty = () => draft.enabled !== last.enabled || draft.publish !== last.publish || draft.hours !== last.hours;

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
        toastMsg(res?.data?.error || T().errSave, 'err');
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

  function filteredRows() {
    const rows = Array.isArray(meta?.rows) ? meta.rows : [];
    const q = tableQuery.trim().toLowerCase();
    if (!q) return rows;
    return rows.filter(r =>
      String(r.label || '').toLowerCase().includes(q)
      || String(r.hour || '').toLowerCase().includes(q)
      || String(r.tier || '').toLowerCase().includes(q));
  }

  function paintRows() {
    if (!ui.tbody) return;
    const t = T();
    const list = filteredRows();
    const totalPages = Math.max(1, Math.ceil(list.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;

    const start = (tablePage - 1) * PAGE_SIZE;
    const slice = list.slice(start, start + PAGE_SIZE);
    ui.tbody.replaceChildren();

    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 8;
      td.textContent = t.noResults;
      tr.append(td);
      ui.tbody.append(tr);
    } else {
      for (const r of slice) {
        const tr = document.createElement('tr');
        const cells = [
          String(r.hour || '').replace('T', ' ').replace(':00:00Z', ':00'),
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
    }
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
    if (btnEl) btnEl.textContent = t.btn;

    ui.onLbl.textContent = t.on;
    ui.onCb.checked = Boolean(draft.enabled);
    ui.onCb.disabled = saving;
    ui.pubLbl.textContent = t.publishLbl;
    ui.pubCb.checked = Boolean(draft.publish);
    ui.pubCb.disabled = saving;
    ui.statusBadge.textContent = !draft.enabled ? t.statusOff : (draft.publish ? t.statusPub : t.statusOn);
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
    ui.privacyNote.textContent = t.privacyNote;

    ui.moreSummary.textContent = t.more;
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

    ui.errBox.hidden = !loadFailed;
    ui.errBox.replaceChildren();
    if (loadFailed) {
      const p = document.createElement('span');
      p.textContent = t.errLoad + ' ';
      const r = document.createElement('button');
      r.type = 'button';
      r.className = 'btn-sm';
      r.textContent = t.retry;
      r.onclick = () => loadData(isDirty());
      ui.errBox.append(p, r);
    }

    ui.previewBox.hidden = !previewOpen;
    ui.previewTitle.textContent = t.previewTitle;
    ui.previewBody.textContent = draft.enabled ? t.previewOn(draft.hours, draft.publish) : t.previewOff;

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

    paintRows();
  }

  function mount(root) {
    if (mounted || !root) return;
    mounted = true;

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    const onWrap = document.createElement('label');
    const onCb = document.createElement('input');
    onCb.type = 'checkbox';
    onCb.id = 'v1441On';
    onCb.onchange = () => { draft.enabled = onCb.checked; paint(); notifyChanged(); };
    const onLbl = document.createElement('span');
    onWrap.append(onCb, onLbl);

    const pubWrap = document.createElement('label');
    const pubCb = document.createElement('input');
    pubCb.type = 'checkbox';
    pubCb.id = 'v1441Publish';
    pubCb.onchange = () => { draft.publish = pubCb.checked; paint(); notifyChanged(); };
    const pubLbl = document.createElement('span');
    pubWrap.append(pubCb, pubLbl);

    const statusBadge = document.createElement('span');
    statusBadge.className = 'badge';
    const tryBtn = document.createElement('button');
    tryBtn.type = 'button';
    tryBtn.className = 'btn-sm';
    tryBtn.onclick = () => { previewOpen = !previewOpen; paint(); };
    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.onclick = () => loadData(isDirty());
    topTools.append(onWrap, pubWrap, statusBadge, tryBtn, refreshBtn);

    const errBox = document.createElement('div');
    errBox.className = 'v14-tools';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;

    const kpiRow = document.createElement('div');
    kpiRow.className = 'v14-row';
    const mkStat = (id) => {
      const box = document.createElement('div');
      const lbl = document.createElement('span');
      lbl.id = id;
      lbl.className = 'muted';
      const val = document.createElement('strong');
      box.append(lbl, document.createElement('br'), val);
      return { box, lbl, val };
    };
    const mStat = mkStat('v1441Main');
    const sStat = mkStat('v1441Second');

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
    kpiRow.append(mStat.box, sStat.box, hrsWrap);

    const privacyNote = document.createElement('p');
    privacyNote.className = 'muted';

    const covTitle = document.createElement('strong');
    const covList = document.createElement('div');
    covList.className = 'v14-tools';
    const windowInfo = document.createElement('p');
    windowInfo.className = 'muted';

    const previewBox = document.createElement('div');
    previewBox.className = 'v14-card';
    previewBox.hidden = true;
    const previewTitle = document.createElement('strong');
    const previewBody = document.createElement('p');
    previewBox.append(previewTitle, previewBody);

    const moreDet = document.createElement('details');
    moreDet.id = 'v1441MoreDet';
    moreDet.open = Boolean(detailsOpen);
    moreDet.ontoggle = () => { detailsOpen = moreDet.open; };
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1441More';
    const goldDeltaVal = document.createElement('strong');
    const goldNote = document.createElement('p');
    goldNote.className = 'muted';
    const goldGapWarn = document.createElement('p');
    goldGapWarn.setAttribute('role', 'alert');
    goldGapWarn.style.color = 'var(--danger)';
    goldGapWarn.hidden = true;

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';
    const searchWrap = document.createElement('label');
    const searchLbl = document.createElement('span');
    const searchIn = document.createElement('input');
    searchIn.type = 'search';
    searchIn.id = 'v1441Search';
    searchIn.maxLength = 80;
    searchIn.oninput = () => { tableQuery = searchIn.value; tablePage = 1; paintRows(); };
    searchWrap.append(searchLbl, searchIn);
    tblTools.append(searchWrap);

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');
    const table = document.createElement('table');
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
    prevPageBtn.onclick = () => { if (tablePage > 1) { tablePage--; paintRows(); } };
    const pageOut = document.createElement('output');
    pageOut.setAttribute('aria-live', 'polite');
    const nextPageBtn = document.createElement('button');
    nextPageBtn.type = 'button'; nextPageBtn.className = 'btn-sm';
    nextPageBtn.onclick = () => { tablePage++; paintRows(); };
    pager.append(prevPageBtn, pageOut, nextPageBtn);

    moreDet.append(moreSummary, goldDeltaVal, goldNote, goldGapWarn, tblTools, region, pager);
    root.append(topTools, errBox, kpiRow, privacyNote, covTitle, covList, windowInfo, previewBox, moreDet);

    Object.assign(ui, {
      onCb, onLbl, pubCb, pubLbl, statusBadge, tryBtn, refreshBtn, errBox,
      mainLbl: mStat.lbl, mainVal: mStat.val, secondLbl: sStat.lbl, secondVal: sStat.val,
      hoursLbl, hoursRange, hoursIn, hoursReset, hoursErr,
      privacyNote, covTitle, covList, windowInfo,
      previewBox, previewTitle, previewBody,
      moreSummary, goldDeltaVal, goldNote, goldGapWarn,
      searchLbl, searchIn, region, thHour, thItem, thTier, thPicked, thSold, thReward, thCrafts, thGoldDelta,
      tbody, prevPageBtn, pageOut, nextPageBtn,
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
