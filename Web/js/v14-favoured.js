// Balance Studio V14-37 Favoured areas (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest().
const V14_FAVOURED_I18N = {
  ru: {
    btn: 'Избранные области',
    title: 'Избранные области',
    main: 'Область',
    second: 'Шанс ключа',
    more: 'Бонус в области',
    on: 'Включить',
    preview: 'Примерить',
    refresh: 'Обновить',
    retry: 'Повторить',
    search: 'Поиск',
    searchPh: 'Фильтр областей…',
    changedOnly: 'Только изменённые',
    addBtn: 'Добавить область',
    removeBtn: 'Убрать',
    previous: 'Назад',
    next: 'Далее',
    noResults: 'Ничего не найдено',
    limitReached: 'Достигнут лимит 12 областей. Уберите одну запись, чтобы добавить другую.',
    duplicateArea: 'Эта область уже добавлена в список.',
    pickArea: 'Выберите область',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без бонусов',
    modeNote: 'Множитель шанса ключа работает только внутри выбранной обычной области Атласа. Выбор конкретной выпавшей локации не поддерживается.',
    effectBefore: 'До применения: 100% (исходный шанс ключа)',
    effectAfter: (name, pct) => `В области «${name}»: ${pct}% шанса ключа (×${(pct / 100).toFixed(2).replace(/\.?0+$/, '')})`,
    previewTitle: 'Предпросмотр эффекта в области',
    previewOff: 'Раздел выключен: для всех областей действует исходный шанс ключа (100%).',
    previewIdle: 'Раздел включён, но ни одна область не получила бонус выше 100%.',
    emptySelected: 'Список избранных областей пуст.',
    allRegion: 'Список избранных областей и бонусов',
    thArea: 'Область',
    thChance: 'Шанс ключа',
    thAction: 'Действие',
    resetAria: 'Вернуть 100%',
    errPercent: 'Введите целое число от 100 до 200.',
    errLoad: 'Не удалось загрузить избранные области.',
    errSave: 'Не удалось сохранить избранные области.',
    errConflict: 'Настройки изменились в другой вкладке. Обновите раздел и повторите сохранение.',
    toastSaved: 'Настройки избранных областей сохранены.',
    loading: 'Загрузка списка областей…',
    countBadge: (n, max) => `${n} / ${max}`,
  },
  en: {
    btn: 'Favoured areas',
    title: 'Favoured areas',
    main: 'Area',
    second: 'Key chance',
    more: 'Area bonus',
    on: 'Enable',
    preview: 'Preview',
    refresh: 'Refresh',
    retry: 'Retry',
    search: 'Search',
    searchPh: 'Filter areas…',
    changedOnly: 'Changed only',
    addBtn: 'Add area',
    removeBtn: 'Remove',
    previous: 'Previous',
    next: 'Next',
    noResults: 'No results',
    limitReached: 'Maximum of 12 areas reached. Remove one entry to add another.',
    duplicateArea: 'This area is already in the list.',
    pickArea: 'Select an area',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no bonuses',
    modeNote: 'The map key chance multiplier applies only while running the selected regular Atlas area. Choosing which specific layout drops is not supported.',
    effectBefore: 'Before apply: 100% (base key chance)',
    effectAfter: (name, pct) => `In "${name}": ${pct}% key chance (×${(pct / 100).toFixed(2).replace(/\.?0+$/, '')})`,
    previewTitle: 'Area effect preview',
    previewOff: 'Section disabled: all areas keep the base key chance (100%).',
    previewIdle: 'Section enabled, but no area has a bonus above 100%.',
    emptySelected: 'No favoured areas configured.',
    allRegion: 'Configured favoured areas and bonuses',
    thArea: 'Area',
    thChance: 'Key chance',
    thAction: 'Action',
    resetAria: 'Reset to 100%',
    errPercent: 'Enter a whole number from 100 to 200.',
    errLoad: 'Could not load favoured areas.',
    errSave: 'Could not save favoured areas.',
    errConflict: 'Settings changed elsewhere. Refresh this section and try again.',
    toastSaved: 'Favoured areas settings saved.',
    loading: 'Loading area catalog…',
    countBadge: (n, max) => `${n} / ${max}`,
  }
};

const v14Favoured = (() => {
  const VIEW_KEY = 'v1437';
  const SLUG = 'favoured';
  const MAX_AREAS = 12;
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
  let navWired = false;

  let catalog = [];
  let catalogById = new Map();
  let last = { enabled: false, areas: [] };
  let draft = { enabled: false, areas: [] };
  let selectedAreaId = '';
  let pctRaw = '120';
  let areaFilter = '';
  let tableQuery = '';
  let changedOnly = false;
  let tablePage = 1;
  let rowRawById = new Map();
  const ui = {};

  function cloneConfig(src) {
    const rawAreas = Array.isArray(src?.areas) ? src.areas : [];
    const seen = new Set();
    const areas = [];
    for (const a of rawAreas) {
      const id = String(a?.id || '').trim();
      if (!id || seen.has(id) || areas.length >= MAX_AREAS) continue;
      seen.add(id);
      const pct = Number.isInteger(Number(a?.percent)) ? Math.min(200, Math.max(100, Number(a.percent))) : 100;
      areas.push({ id, percent: pct });
    }
    areas.sort((x, y) => x.id.localeCompare(y.id));
    return { enabled: Boolean(src?.enabled), areas };
  }

  function syncRowRaws() {
    rowRawById = new Map();
    for (const a of draft.areas) rowRawById.set(a.id, String(a.percent));
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function L() {
    return V14_FAVOURED_I18N[curLang()] || V14_FAVOURED_I18N.ru;
  }

  function areaName(id) {
    return catalogById.get(id)?.name || id;
  }

  function serializeBaseline() {
    return {
      enabled: Boolean(draft.enabled),
      areas: draft.areas.map(a => `${a.id}:${rowRawById.get(a.id) ?? a.percent}`).sort().join(','),
    };
  }

  function isDirty() {
    if (!loaded) return false;
    if (Boolean(draft.enabled) !== Boolean(last.enabled)) return true;
    const a = draft.areas.map(x => `${x.id}:${rowRawById.get(x.id) ?? x.percent}`).sort().join(',');
    const b = last.areas.map(x => `${x.id}:${x.percent}`).sort().join(',');
    return a !== b;
  }

  function validatePctStr(raw) {
    const trimmed = String(raw ?? '').trim();
    if (!/^\d+$/.test(trimmed)) return { ok: false, value: null };
    const n = Number(trimmed);
    if (!Number.isInteger(n) || n < 100 || n > 200) return { ok: false, value: null };
    return { ok: true, value: n };
  }

  function cancelLocalRequest() {
    if (localCtrl) {
      try { localCtrl.abort(); } catch {}
      localCtrl = null;
    }
  }

  function makeLocalSignal() {
    cancelLocalRequest();
    if (typeof AbortController === 'undefined') return viewSignal;
    localCtrl = new AbortController();
    if (viewSignal) {
      if (viewSignal.aborted) localCtrl.abort();
      else if (typeof viewSignal.addEventListener === 'function') {
        const ctrl = localCtrl;
        viewSignal.addEventListener('abort', () => { try { ctrl.abort(); } catch {} }, { once: true });
      }
    }
    return localCtrl.signal;
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navWired = true;
    studioNav.register(VIEW_KEY, {
      async save() {
        await saveChanges();
      },
      async discard() {
        draft = cloneConfig(last);
        syncRowRaws();
        paint();
        if (typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
      }
    });
  }

  function notifyChanged() {
    paintDynamic();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
  }

  function paintAreaSelect() {
    const d = L();
    if (!ui.areaSel) return;
    const q = areaFilter.trim().toLowerCase();
    const usedIds = new Set(draft.areas.map(a => a.id));
    const filtered = catalog.filter(item => {
      if (!q) return true;
      return item.name.toLowerCase().includes(q) || item.id.toLowerCase().includes(q);
    });
    const opts = [];
    const ph = document.createElement('option');
    ph.value = '';
    ph.textContent = d.pickArea;
    opts.push(ph);

    for (const item of filtered) {
      const opt = document.createElement('option');
      opt.value = item.id;
      const inList = usedIds.has(item.id);
      opt.textContent = inList ? `${item.name} ✓` : item.name;
      opt.disabled = inList || draft.areas.length >= MAX_AREAS;
      opts.push(opt);
    }
    ui.areaSel.replaceChildren(...opts);
    if (selectedAreaId && !usedIds.has(selectedAreaId) && draft.areas.length < MAX_AREAS
        && filtered.some(x => x.id === selectedAreaId)) {
      ui.areaSel.value = selectedAreaId;
    } else {
      ui.areaSel.value = '';
      if (usedIds.has(selectedAreaId) || draft.areas.length >= MAX_AREAS) selectedAreaId = '';
    }
    const atLimit = draft.areas.length >= MAX_AREAS;
    ui.areaSel.disabled = saving || atLimit;
    if (ui.addBtn) ui.addBtn.disabled = saving || atLimit || !selectedAreaId;
    if (ui.limitHint) {
      ui.limitHint.hidden = !atLimit;
      ui.limitHint.textContent = atLimit ? d.limitReached : '';
    }
  }

  function paintRows() {
    const d = L();
    if (!ui.tbody) return;
    const q = tableQuery.trim().toLowerCase();
    let list = draft.areas.slice();
    if (changedOnly) list = list.filter(a => Number(rowRawById.get(a.id) ?? a.percent) > 100);
    if (q) {
      list = list.filter(a => {
        const name = areaName(a.id).toLowerCase();
        return name.includes(q) || a.id.toLowerCase().includes(q);
      });
    }
    const totalPages = Math.max(1, Math.ceil(list.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = list.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 3;
      td.className = 'muted';
      td.textContent = draft.areas.length === 0 ? d.emptySelected : d.noResults;
      tr.append(td);
      ui.tbody.replaceChildren(tr);
    } else {
      const rows = [];
      for (const item of slice) {
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = areaName(item.id);

        const tdPct = document.createElement('td');
        const tools = document.createElement('div');
        tools.className = 'v14-tools';
        const raw = rowRawById.get(item.id) ?? String(item.percent);
        const chk = validatePctStr(raw);
        const num = document.createElement('input');
        num.type = 'number';
        num.min = '100';
        num.max = '200';
        num.step = '1';
        num.value = raw;
        num.disabled = saving;
        num.setAttribute('aria-label', `${areaName(item.id)} ${d.second}`);
        num.setAttribute('aria-invalid', String(!chk.ok));

        const resetWrap = document.createElement('span');
        const resetBtn = document.createElement('button');
        resetBtn.type = 'button';
        resetBtn.className = 'btn-sm';
        resetBtn.textContent = '↺';
        resetBtn.hidden = String(raw) === '100';
        resetBtn.setAttribute('aria-label', d.resetAria);
        resetBtn.disabled = saving;
        resetWrap.append(resetBtn);

        const errEl = document.createElement('small');
        errEl.className = 'field-hint';
        errEl.setAttribute('role', 'alert');
        errEl.style.color = 'var(--danger)';
        errEl.hidden = chk.ok;
        errEl.textContent = chk.ok ? '' : d.errPercent;

        num.oninput = () => {
          rowRawById.set(item.id, String(num.value));
          const v = validatePctStr(num.value);
          if (v.ok) item.percent = v.value;
          num.setAttribute('aria-invalid', String(!v.ok));
          errEl.hidden = v.ok;
          errEl.textContent = v.ok ? '' : d.errPercent;
          resetBtn.hidden = String(num.value) === '100';
          notifyChanged();
        };
        resetBtn.onclick = () => {
          item.percent = 100;
          rowRawById.set(item.id, '100');
          num.value = '100';
          num.setAttribute('aria-invalid', 'false');
          errEl.hidden = true;
          resetBtn.hidden = true;
          notifyChanged();
        };
        tools.append(num, resetWrap);
        tdPct.append(tools, errEl);

        const tdAct = document.createElement('td');
        const rmBtn = document.createElement('button');
        rmBtn.type = 'button';
        rmBtn.className = 'btn-sm danger';
        rmBtn.textContent = d.removeBtn;
        rmBtn.disabled = saving;
        rmBtn.onclick = () => {
          draft.areas = draft.areas.filter(x => x.id !== item.id);
          rowRawById.delete(item.id);
          paint();
          notifyChanged();
        };
        tdAct.append(rmBtn);
        tr.append(tdName, tdPct, tdAct);
        rows.push(tr);
      }
      ui.tbody.replaceChildren(...rows);
    }

    if (ui.pageOut) ui.pageOut.textContent = `${tablePage} / ${totalPages}`;
    if (ui.prevPageBtn) ui.prevPageBtn.disabled = tablePage <= 1;
    if (ui.nextPageBtn) ui.nextPageBtn.disabled = tablePage >= totalPages;
  }

  function paintDynamic() {
    const d = L();
    if (ui.onCb) { ui.onCb.checked = draft.enabled; ui.onCb.disabled = saving; }
    if (ui.countBadge) ui.countBadge.textContent = d.countBadge(draft.areas.length, MAX_AREAS);

    const activeBonusCount = draft.areas.filter(a => {
      const v = validatePctStr(rowRawById.get(a.id) ?? String(a.percent));
      return v.ok && v.value > 100;
    }).length;
    if (ui.statusBadge) {
      ui.statusBadge.textContent = !draft.enabled ? d.statusOff : activeBonusCount > 0 ? d.statusOn : d.statusIdle;
    }

    const pChk = validatePctStr(pctRaw);
    if (ui.pctIn) {
      if (ui.pctIn.value !== pctRaw) ui.pctIn.value = pctRaw;
      ui.pctIn.disabled = saving || draft.areas.length >= MAX_AREAS;
      ui.pctIn.setAttribute('aria-invalid', String(!pChk.ok));
    }
    if (ui.pctRange) {
      ui.pctRange.disabled = saving || draft.areas.length >= MAX_AREAS;
      if (pChk.ok) ui.pctRange.value = String(pChk.value);
    }
    if (ui.pctReset) {
      ui.pctReset.hidden = String(pctRaw) === '100';
      ui.pctReset.setAttribute('aria-label', d.resetAria);
    }
    if (ui.pctErr) {
      ui.pctErr.hidden = pChk.ok;
      ui.pctErr.textContent = pChk.ok ? '' : d.errPercent;
    }

    if (ui.effectLine) {
      if (selectedAreaId && pChk.ok) {
        ui.effectLine.textContent = `${d.effectBefore} → ${d.effectAfter(areaName(selectedAreaId), pChk.value)}`;
      } else if (draft.areas.length > 0) {
        const first = draft.areas[0];
        const v = validatePctStr(rowRawById.get(first.id) ?? String(first.percent));
        ui.effectLine.textContent = v.ok ? `${d.effectBefore} → ${d.effectAfter(areaName(first.id), v.value)}` : d.effectBefore;
      } else {
        ui.effectLine.textContent = d.effectBefore;
      }
    }

    if (ui.previewBox) {
      ui.previewBox.hidden = !previewOpen;
      if (previewOpen) {
        const lines = [];
        if (!draft.enabled) lines.push(d.previewOff);
        else if (activeBonusCount === 0) lines.push(d.previewIdle);
        else {
          for (const a of draft.areas) {
            const v = validatePctStr(rowRawById.get(a.id) ?? String(a.percent));
            if (v.ok && v.value > 100) lines.push(d.effectAfter(areaName(a.id), v.value));
          }
        }
        ui.previewList.replaceChildren(...lines.map(txt => {
          const div = document.createElement('div');
          div.textContent = txt;
          return div;
        }));
      }
    }
    paintAreaSelect();
  }

  function paint() {
    const d = L();
    if (!ui.root) return;
    if (ui.titleEl) ui.titleEl.textContent = d.title;
    if (ui.onLbl) ui.onLbl.textContent = d.on;
    if (ui.tryBtn) ui.tryBtn.textContent = d.preview;
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.mainLbl) ui.mainLbl.textContent = d.main;
    if (ui.secondLbl) ui.secondLbl.textContent = d.second;
    if (ui.areaFilterLbl) ui.areaFilterLbl.textContent = d.search;
    if (ui.areaFilterIn) ui.areaFilterIn.placeholder = d.searchPh;
    if (ui.addBtn) ui.addBtn.textContent = d.addBtn;
    if (ui.modeNote) ui.modeNote.textContent = d.modeNote;
    if (ui.previewTitle) ui.previewTitle.textContent = d.previewTitle;
    if (ui.moreSummary) ui.moreSummary.textContent = d.more;
    if (ui.tblSearchLbl) ui.tblSearchLbl.textContent = d.search;
    if (ui.tblSearchIn) ui.tblSearchIn.placeholder = d.searchPh;
    if (ui.changedLbl) ui.changedLbl.textContent = d.changedOnly;
    if (ui.region) ui.region.setAttribute('aria-label', d.allRegion);
    if (ui.thArea) ui.thArea.textContent = d.thArea;
    if (ui.thChance) ui.thChance.textContent = d.thChance;
    if (ui.thAction) ui.thAction.textContent = d.thAction;
    if (ui.prevPageBtn) ui.prevPageBtn.textContent = d.previous;
    if (ui.nextPageBtn) ui.nextPageBtn.textContent = d.next;

    if (ui.errBox) {
      ui.errBox.hidden = !loadFailed;
      if (loadFailed) {
        const msg = document.createElement('span');
        msg.textContent = d.errLoad;
        const retry = document.createElement('button');
        retry.type = 'button';
        retry.className = 'btn-sm';
        retry.id = 'v1437RetryBtn';
        retry.textContent = d.retry;
        retry.onclick = () => loadData();
        ui.errBox.replaceChildren(msg, retry);
      }
    }
    paintRows();
    paintDynamic();
  }

  async function loadData(preserveDraft = false) {
    if (!mounted) return;
    const myGen = ++reqGen;
    const sig = makeLocalSignal();
    loadFailed = false;
    if (ui.statusBadge && !loaded) ui.statusBadge.textContent = L().loading;
    const res = await BS14.getSection(SLUG, {
      query: { lang: curLang() },
      signal: sig,
      isCurrent: () => active && myGen === reqGen,
    });
    if (myGen !== reqGen || sig?.aborted) return;
    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      paint();
      return;
    }
    const rawAreas = Array.isArray(res.data.meta?.areas) ? res.data.meta.areas : [];
    catalog = rawAreas.map(a => ({ id: String(a.id || ''), name: String(a.name || a.id || '') })).filter(a => a.id);
    catalogById = new Map(catalog.map(a => [a.id, a]));

    const server = cloneConfig(res.data.config);
    last = cloneConfig(server);
    if (!loaded || (!preserveDraft && !isDirty())) {
      draft = cloneConfig(server);
      syncRowRaws();
      loaded = true;
      if (typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
        studioNav.baseline(VIEW_KEY, serializeBaseline);
      }
    }
    paint();
    if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') {
      studioNav.syncUnsavedBar();
    }
  }

  async function saveChanges() {
    if (saving || !loaded) return;
    const d = L();
    const areasPayload = [];
    for (const a of draft.areas) {
      const v = validatePctStr(rowRawById.get(a.id) ?? String(a.percent));
      if (!v.ok) {
        paint();
        if (typeof bsToast === 'function') bsToast(d.errPercent, 'err');
        return;
      }
      areasPayload.push({ id: a.id, percent: v.value });
    }
    saving = true;
    paintDynamic();
    try {
      const payload = { enabled: Boolean(draft.enabled), areas: areasPayload };
      const res = await BS14.saveSection(SLUG, payload);
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const msg = res?.conflict ? d.errConflict : (res?.message || d.errSave);
        if (typeof bsToast === 'function') bsToast(msg, 'err');
        return;
      }
      const accepted = cloneConfig(res.data.config || payload);
      last = cloneConfig(accepted);
      draft = cloneConfig(accepted);
      syncRowRaws();
      if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
        studioNav.patchBaseline(VIEW_KEY, serializeBaseline());
      }
      if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') {
        studioNav.syncUnsavedBar();
      }
      if (typeof bsToast === 'function') bsToast(d.toastSaved, 'ok');
      paint();
    } finally {
      saving = false;
      paintDynamic();
    }
  }

  function mount(root) {
    if (mounted) return;
    mounted = true;
    ui.root = root;
    wireNav();

    let titleEl = root.querySelector('#v1437Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1437Title';
      titleEl.setAttribute('tabindex', '-1');
      root.append(titleEl);
    }
    ui.titleEl = titleEl;

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    const onWrap = document.createElement('label');
    onWrap.style.display = 'inline-flex';
    onWrap.style.alignItems = 'center';
    onWrap.style.gap = '6px';
    const onCb = document.createElement('input');
    onCb.type = 'checkbox';
    onCb.className = 'bs-toggle';
    onCb.id = 'v1437On';
    onCb.onchange = () => { draft.enabled = onCb.checked; notifyChanged(); };
    const onLbl = document.createElement('span');
    onWrap.append(onCb, onLbl);

    const statusBadge = document.createElement('span');
    statusBadge.className = 'badge';
    statusBadge.id = 'v1437Status';
    statusBadge.setAttribute('role', 'status');

    const countBadge = document.createElement('span');
    countBadge.className = 'badge';
    countBadge.id = 'v1437Count';

    const tryBtn = document.createElement('button');
    tryBtn.type = 'button';
    tryBtn.className = 'btn-sm';
    tryBtn.id = 'v1437TryBtn';
    tryBtn.onclick = () => { previewOpen = !previewOpen; paintDynamic(); };

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1437RefreshBtn';
    refreshBtn.onclick = () => loadData(true);

    topTools.append(onWrap, statusBadge, countBadge, tryBtn, refreshBtn);

    const errBox = document.createElement('div');
    errBox.className = 'v14-tools warn-banner';
    errBox.id = 'v1437ErrBox';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;

    const row = document.createElement('div');
    row.className = 'v14-row';
    row.style.marginTop = '12px';

    const areaWrap = document.createElement('label');
    areaWrap.setAttribute('for', 'v1437AreaSel');
    const mainLbl = document.createElement('span');
    mainLbl.id = 'v1437Main';
    const areaSel = document.createElement('select');
    areaSel.id = 'v1437AreaSel';
    areaSel.onchange = () => { selectedAreaId = areaSel.value || ''; paintDynamic(); };
    areaWrap.append(mainLbl, areaSel);

    const filterWrap = document.createElement('label');
    filterWrap.setAttribute('for', 'v1437AreaFilter');
    const areaFilterLbl = document.createElement('span');
    const areaFilterIn = document.createElement('input');
    areaFilterIn.type = 'search';
    areaFilterIn.id = 'v1437AreaFilter';
    areaFilterIn.oninput = () => { areaFilter = areaFilterIn.value || ''; paintAreaSelect(); };
    filterWrap.append(areaFilterLbl, areaFilterIn);

    const pctWrap = document.createElement('div');
    const secondLbl = document.createElement('label');
    secondLbl.id = 'v1437Second';
    secondLbl.setAttribute('for', 'v1437Pct');
    const pctTools = document.createElement('div');
    pctTools.className = 'v14-tools';
    const pctRange = document.createElement('input');
    pctRange.type = 'range';
    pctRange.id = 'v1437PctRange';
    pctRange.min = '100';
    pctRange.max = '200';
    pctRange.step = '1';
    pctRange.value = '120';
    const pctIn = document.createElement('input');
    pctIn.type = 'number';
    pctIn.id = 'v1437Pct';
    pctIn.min = '100';
    pctIn.max = '200';
    pctIn.step = '1';
    pctIn.value = '120';
    pctIn.setAttribute('aria-describedby', 'v1437PctErr');
    const pctResetWrap = document.createElement('span');
    const pctReset = document.createElement('button');
    pctReset.type = 'button';
    pctReset.className = 'btn-sm';
    pctReset.id = 'v1437PctReset';
    pctReset.textContent = '↺';
    pctReset.onclick = () => { pctRaw = '100'; paintDynamic(); };
    pctResetWrap.append(pctReset);
    pctRange.oninput = () => { pctRaw = String(pctRange.value); paintDynamic(); };
    pctIn.oninput = () => { pctRaw = String(pctIn.value); paintDynamic(); };
    pctTools.append(pctRange, pctIn, pctResetWrap);
    const pctErr = document.createElement('div');
    pctErr.id = 'v1437PctErr';
    pctErr.className = 'field-hint';
    pctErr.setAttribute('role', 'alert');
    pctErr.style.color = 'var(--danger)';
    pctErr.hidden = true;
    pctWrap.append(secondLbl, pctTools, pctErr);

    row.append(areaWrap, filterWrap, pctWrap);

    const actionTools = document.createElement('div');
    actionTools.className = 'v14-tools';
    actionTools.style.marginTop = '8px';
    const addBtn = document.createElement('button');
    addBtn.type = 'button';
    addBtn.className = 'btn-sm primary';
    addBtn.id = 'v1437AddBtn';
    addBtn.onclick = () => {
      const d = L();
      if (draft.areas.length >= MAX_AREAS) {
        if (typeof bsToast === 'function') bsToast(d.limitReached, 'err');
        return;
      }
      if (!selectedAreaId) return;
      if (draft.areas.some(a => a.id === selectedAreaId)) {
        if (typeof bsToast === 'function') bsToast(d.duplicateArea, 'err');
        return;
      }
      const pChk = validatePctStr(pctRaw);
      if (!pChk.ok) {
        paintDynamic();
        if (typeof bsToast === 'function') bsToast(d.errPercent, 'err');
        return;
      }
      draft.areas.push({ id: selectedAreaId, percent: pChk.value });
      draft.areas.sort((a, b) => a.id.localeCompare(b.id));
      rowRawById.set(selectedAreaId, String(pChk.value));
      selectedAreaId = '';
      paint();
      notifyChanged();
    };
    const effectLine = document.createElement('span');
    effectLine.id = 'v1437EffectLine';
    effectLine.className = 'muted';
    const limitHint = document.createElement('span');
    limitHint.id = 'v1437LimitHint';
    limitHint.className = 'field-hint';
    limitHint.style.color = 'var(--danger)';
    limitHint.hidden = true;
    actionTools.append(addBtn, effectLine, limitHint);

    const modeNote = document.createElement('div');
    modeNote.className = 'studio-explainer';
    modeNote.style.marginTop = '8px';

    const previewBox = document.createElement('div');
    previewBox.className = 'v14-card studio-notice';
    previewBox.id = 'v1437PreviewBox';
    previewBox.setAttribute('role', 'status');
    previewBox.style.marginTop = '12px';
    previewBox.hidden = true;
    const previewTitle = document.createElement('strong');
    const previewList = document.createElement('div');
    previewBox.append(previewTitle, previewList);

    const moreDet = document.createElement('details');
    moreDet.id = 'v1437MoreDet';
    moreDet.style.marginTop = '12px';
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1437More';
    moreSummary.style.cursor = 'pointer';
    moreSummary.style.fontWeight = '600';

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';
    tblTools.style.marginTop = '8px';
    const tblSearchWrap = document.createElement('label');
    const tblSearchLbl = document.createElement('span');
    const tblSearchIn = document.createElement('input');
    tblSearchIn.type = 'search';
    tblSearchIn.id = 'v1437TableSearch';
    tblSearchIn.oninput = () => { tableQuery = tblSearchIn.value || ''; tablePage = 1; paintRows(); };
    tblSearchWrap.append(tblSearchLbl, document.createTextNode(' '), tblSearchIn);

    const chWrap = document.createElement('label');
    chWrap.style.display = 'inline-flex';
    chWrap.style.alignItems = 'center';
    chWrap.style.gap = '6px';
    const chCb = document.createElement('input');
    chCb.type = 'checkbox';
    chCb.id = 'v1437ChangedOnly';
    chCb.onchange = () => { changedOnly = chCb.checked; tablePage = 1; paintRows(); };
    const changedLbl = document.createElement('span');
    chWrap.append(chCb, changedLbl);
    tblTools.append(tblSearchWrap, chWrap);

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');
    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const hr = document.createElement('tr');
    const thArea = document.createElement('th'); thArea.scope = 'col';
    const thChance = document.createElement('th'); thChance.scope = 'col';
    const thAction = document.createElement('th'); thAction.scope = 'col';
    hr.append(thArea, thChance, thAction);
    thead.append(hr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1437Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    const prevPageBtn = document.createElement('button');
    prevPageBtn.type = 'button';
    prevPageBtn.className = 'btn-sm';
    prevPageBtn.onclick = () => { if (tablePage > 1) { tablePage--; paintRows(); } };
    const pageOut = document.createElement('output');
    pageOut.setAttribute('aria-live', 'polite');
    const nextPageBtn = document.createElement('button');
    nextPageBtn.type = 'button';
    nextPageBtn.className = 'btn-sm';
    nextPageBtn.onclick = () => { tablePage++; paintRows(); };
    pager.append(prevPageBtn, pageOut, nextPageBtn);

    moreDet.append(moreSummary, tblTools, region, pager);
    root.append(topTools, errBox, row, actionTools, modeNote, previewBox, moreDet);

    ui.onCb = onCb;
    ui.onLbl = onLbl;
    ui.statusBadge = statusBadge;
    ui.countBadge = countBadge;
    ui.tryBtn = tryBtn;
    ui.refreshBtn = refreshBtn;
    ui.errBox = errBox;
    ui.mainLbl = mainLbl;
    ui.areaSel = areaSel;
    ui.areaFilterLbl = areaFilterLbl;
    ui.areaFilterIn = areaFilterIn;
    ui.secondLbl = secondLbl;
    ui.pctRange = pctRange;
    ui.pctIn = pctIn;
    ui.pctReset = pctReset;
    ui.pctErr = pctErr;
    ui.addBtn = addBtn;
    ui.effectLine = effectLine;
    ui.limitHint = limitHint;
    ui.modeNote = modeNote;
    ui.previewBox = previewBox;
    ui.previewTitle = previewTitle;
    ui.previewList = previewList;
    ui.moreSummary = moreSummary;
    ui.tblSearchLbl = tblSearchLbl;
    ui.tblSearchIn = tblSearchIn;
    ui.changedLbl = changedLbl;
    ui.region = region;
    ui.thArea = thArea;
    ui.thChance = thChance;
    ui.thAction = thAction;
    ui.tbody = tbody;
    ui.prevPageBtn = prevPageBtn;
    ui.pageOut = pageOut;
    ui.nextPageBtn = nextPageBtn;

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
    cancelLocalRequest();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'loot',
      key: 'favoured',
      title: { ru: V14_FAVOURED_I18N.ru.btn, en: V14_FAVOURED_I18N.en.btn },
      desc: { ru: 'Повышение шанса ключа в выбранных областях', en: 'Key drop chance bonus in selected areas' },
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    getState: () => ({ loaded, active, dirty: isDirty(), draft: cloneConfig(draft), catalogCount: catalog.length }),
    isDirty,
    addAreaForTest: (id, pct = 120) => {
      if (draft.areas.length >= MAX_AREAS || draft.areas.some(a => a.id === id)) return false;
      draft.areas.push({ id, percent: pct });
      rowRawById.set(id, String(pct));
      paint();
      notifyChanged();
      return true;
    },
    discard: () => {
      draft = cloneConfig(last);
      syncRowRaws();
      paint();
      if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    },
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Favoured = v14Favoured;
