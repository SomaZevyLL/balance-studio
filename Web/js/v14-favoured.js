// Balance Studio V14-37 Favoured areas (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_FAVOURED_I18N = {
  ru: {
    btn: 'Избранные области',
    title: 'Избранные области',
    desc: 'Повышает шанс выпадения ключа карты внутри выбранных обычных областей Атласа (до 12 областей, 100–200%).',
    main: 'Область',
    second: 'Шанс ключа',
    more: 'Бонус в области',
    on: 'Включить',
    refresh: 'Обновить',
    retry: 'Повторить',
    search: 'Поиск',
    searchPh: 'Фильтр областей…',
    changedOnly: 'Только выше 100%',
    addCardTitle: 'Добавить область',
    addCardDesc: 'Выберите обычную область Атласа и задайте множитель шанса ключа.',
    listCardTitle: 'Настроенные области',
    listCardDesc: 'Итоговый множитель применяется сразу при запуске соответствующей области.',
    addBtn: 'Добавить область',
    removeBtn: 'Убрать',
    noResults: 'Ничего не найдено',
    limitReached: 'Достигнут лимит 12 областей. Уберите одну запись, чтобы добавить другую.',
    duplicateArea: 'Эта область уже добавлена в список.',
    pickArea: 'Выберите область',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без бонусов',
    liveTitle: 'Живой итог в области',
    liveBase: 'База: 100% (исходный шанс ключа)',
    liveMetricArea: 'Выбранная область',
    liveMetricChance: 'Шанс ключа',
    liveMetricActive: 'Области с бонусом',
    liveAreaNone: 'Не выбрана',
    liveDisabledSub: 'Раздел выключен — действует база 100%',
    liveIdleSub: 'Добавьте бонус выше 100%, чтобы изменить шанс',
    liveActiveSub: mult => `Множитель ×${mult} внутри этой области`,
    liveDraftSub: 'Черновик новой записи (ещё не добавлена)',
    modeNote: 'Множитель шанса ключа работает только внутри выбранной обычной области Атласа. Выбор конкретной выпавшей локации не поддерживается.',
    effectBefore: 'До применения: 100%',
    effectAfter: (name, pct) => `В «${name}»: ${pct}% (×${(pct / 100).toFixed(2).replace(/\.?0+$/, '')})`,
    emptySelected: 'Список избранных областей пуст.',
    allRegion: 'Список избранных областей и бонусов',
    thArea: 'Область',
    thChance: 'Шанс ключа',
    thEffect: 'Итог',
    thAction: 'Действие',
    resetAria: 'Вернуть 100%',
    errPercent: 'Введите целое число от 100 до 200.',
    errLoad: 'Не удалось загрузить избранные области.',
    errSave: 'Не удалось сохранить избранные области.',
    errConflict: 'Настройки изменились в другой вкладке. Обновите раздел и повторите сохранение.',
    toastSaved: 'Настройки избранных областей сохранены.',
    loading: 'Загрузка списка областей…',
    countBadge: (n, max) => `${n} / ${max}`,
    rangePct: '100…200%',
  },
  en: {
    btn: 'Favoured areas',
    title: 'Favoured areas',
    desc: 'Boosts map key drop chance inside selected regular Atlas areas (up to 12 areas, 100–200%).',
    main: 'Area',
    second: 'Key chance',
    more: 'Area bonus',
    on: 'Enable',
    refresh: 'Refresh',
    retry: 'Retry',
    search: 'Search',
    searchPh: 'Filter areas…',
    changedOnly: 'Above 100% only',
    addCardTitle: 'Add area',
    addCardDesc: 'Choose a regular Atlas area and set its map key chance multiplier.',
    listCardTitle: 'Configured areas',
    listCardDesc: 'The effective multiplier applies directly inside the matching area.',
    addBtn: 'Add area',
    removeBtn: 'Remove',
    noResults: 'No results',
    limitReached: 'Maximum of 12 areas reached. Remove one entry to add another.',
    duplicateArea: 'This area is already in the list.',
    pickArea: 'Select an area',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no bonuses',
    liveTitle: 'Live area outcome',
    liveBase: 'Base: 100% (standard key chance)',
    liveMetricArea: 'Focus area',
    liveMetricChance: 'Key chance',
    liveMetricActive: 'Boosted areas',
    liveAreaNone: 'None selected',
    liveDisabledSub: 'Section disabled — base 100% applies',
    liveIdleSub: 'Raise any area above 100% to change drops',
    liveActiveSub: mult => `×${mult} multiplier inside this area`,
    liveDraftSub: 'Draft entry (not added yet)',
    modeNote: 'The map key chance multiplier applies only while running the selected regular Atlas area. Choosing which specific layout drops is not supported.',
    effectBefore: 'Before apply: 100%',
    effectAfter: (name, pct) => `In "${name}": ${pct}% (×${(pct / 100).toFixed(2).replace(/\.?0+$/, '')})`,
    emptySelected: 'No favoured areas configured.',
    allRegion: 'Configured favoured areas and bonuses',
    thArea: 'Area',
    thChance: 'Key chance',
    thEffect: 'Outcome',
    thAction: 'Action',
    resetAria: 'Reset to 100%',
    errPercent: 'Enter a whole number from 100 to 200.',
    errLoad: 'Could not load favoured areas.',
    errSave: 'Could not save favoured areas.',
    errConflict: 'Settings changed elsewhere. Refresh this section and try again.',
    toastSaved: 'Favoured areas settings saved.',
    loading: 'Loading area catalog…',
    countBadge: (n, max) => `${n} / ${max}`,
    rangePct: '100…200%',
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
  let loadedLang = '';
  let viewSignal = undefined;
  let localCtrl = null;
  let reqGen = 0;
  let saving = false;
  let loadFailed = false;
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

  function fmtMult(pct) {
    return (Number(pct || 100) / 100).toFixed(2).replace(/\.?0+$/, '');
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

  function allRowsValid() {
    for (const a of draft.areas) {
      if (!validatePctStr(rowRawById.get(a.id) ?? String(a.percent)).ok) return false;
    }
    return true;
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

  function discardDraft() {
    draft = cloneConfig(last);
    syncRowRaws();
    paint();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navWired = true;
    studioNav.register(VIEW_KEY, {
      async save() {
        await saveChanges();
      },
      async discard() {
        discardDraft();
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
    const pChk = validatePctStr(pctRaw);
    if (ui.addBtn) ui.addBtn.disabled = saving || atLimit || !selectedAreaId || !pChk.ok;
    if (ui.limitNotice) ui.limitNotice.set(d.limitReached, atLimit, 'warn');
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
      td.colSpan = 4;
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
        tools.className = 'bsu-inline-group';
        const raw = rowRawById.get(item.id) ?? String(item.percent);
        const chk = validatePctStr(raw);
        const num = document.createElement('input');
        num.type = 'number';
        num.className = 'bsu-num-input';
        num.min = '100';
        num.max = '200';
        num.step = '1';
        num.value = raw;
        num.disabled = saving;
        num.setAttribute('aria-label', `${areaName(item.id)} ${d.second}`);
        num.setAttribute('aria-invalid', String(!chk.ok));

        const resetBtn = document.createElement('button');
        resetBtn.type = 'button';
        resetBtn.className = 'bsu-reset-btn' + (String(raw) !== '100' && !saving ? ' is-active' : '');
        resetBtn.textContent = '↺';
        resetBtn.disabled = saving || String(raw) === '100';
        resetBtn.setAttribute('aria-label', d.resetAria);
        resetBtn.title = d.resetAria;

        const errEl = document.createElement('small');
        errEl.className = 'bsu-param-err';
        errEl.setAttribute('role', 'alert');
        errEl.hidden = chk.ok;
        errEl.textContent = chk.ok ? '' : d.errPercent;

        const tdEff = document.createElement('td');
        tdEff.className = 'muted';
        const updateOutcomeCell = valChk => {
          if (!valChk.ok) { tdEff.textContent = '—'; return; }
          tdEff.textContent = draft.enabled
            ? `${valChk.value}% (×${fmtMult(valChk.value)})`
            : `100% (${d.statusOff})`;
        };
        updateOutcomeCell(chk);

        num.oninput = () => {
          rowRawById.set(item.id, String(num.value));
          const v = validatePctStr(num.value);
          if (v.ok) item.percent = v.value;
          num.setAttribute('aria-invalid', String(!v.ok));
          errEl.hidden = v.ok;
          errEl.textContent = v.ok ? '' : d.errPercent;
          const isBase = String(num.value) === '100';
          resetBtn.disabled = saving || isBase;
          resetBtn.classList.toggle('is-active', !saving && !isBase);
          updateOutcomeCell(v);
          notifyChanged();
        };
        resetBtn.onclick = () => {
          item.percent = 100;
          rowRawById.set(item.id, '100');
          num.value = '100';
          num.setAttribute('aria-invalid', 'false');
          errEl.hidden = true;
          resetBtn.disabled = true;
          resetBtn.classList.remove('is-active');
          updateOutcomeCell({ ok: true, value: 100 });
          notifyChanged();
        };
        tools.append(num, resetBtn);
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
        tr.append(tdName, tdPct, tdEff, tdAct);
        rows.push(tr);
      }
      ui.tbody.replaceChildren(...rows);
    }

    if (ui.pager) ui.pager.update(tablePage, totalPages);
  }

  function paintDynamic() {
    const d = L();
    const activeBonusCount = draft.areas.filter(a => {
      const v = validatePctStr(rowRawById.get(a.id) ?? String(a.percent));
      return v.ok && v.value > 100;
    }).length;

    if (ui.hdr) {
      if (ui.hdr.onInput) {
        ui.hdr.onInput.checked = draft.enabled;
        ui.hdr.onInput.disabled = saving;
      }
      if (!loaded) {
        ui.hdr.setStatus(d.loading, '');
      } else if (!draft.enabled) {
        ui.hdr.setStatus(d.statusOff, '');
      } else if (activeBonusCount > 0) {
        ui.hdr.setStatus(d.statusOn, 'ok');
      } else {
        ui.hdr.setStatus(d.statusIdle, 'warn');
      }
      if (ui.countBadge) ui.countBadge.textContent = d.countBadge(draft.areas.length, MAX_AREAS);
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: allRowsValid(), saving });
    }

    const atLimit = draft.areas.length >= MAX_AREAS;
    const pChk = validatePctStr(pctRaw);
    if (ui.pctRow) {
      const syncVal = pctRaw === '100' ? '' : pctRaw;
      ui.pctRow.sync(syncVal, pChk.ok ? '' : d.errPercent, saving || atLimit);
    }

    if (ui.listCard) ui.listCard.setEditCount(activeBonusCount);

    // Always-visible live outcome in focus area
    if (ui.live) {
      let focusName = d.liveAreaNone;
      let focusPct = 100;
      let focusSub = d.liveIdleSub;
      let focusTone = '';

      if (selectedAreaId && pChk.ok) {
        focusName = areaName(selectedAreaId);
        focusPct = pChk.value;
        focusSub = draft.enabled ? d.liveDraftSub : d.liveDisabledSub;
        focusTone = pChk.value > 100 ? (draft.enabled ? 'accent' : '') : '';
      } else if (draft.areas.length > 0) {
        const best = draft.areas.find(a => Number(rowRawById.get(a.id) ?? a.percent) > 100) || draft.areas[0];
        const bv = validatePctStr(rowRawById.get(best.id) ?? String(best.percent));
        focusName = areaName(best.id);
        focusPct = bv.ok ? bv.value : 100;
        if (!draft.enabled) {
          focusSub = d.liveDisabledSub;
        } else if (focusPct > 100) {
          focusSub = d.liveActiveSub(fmtMult(focusPct));
          focusTone = 'ok';
        } else {
          focusSub = d.liveIdleSub;
        }
      } else if (!draft.enabled) {
        focusSub = d.liveDisabledSub;
      }

      const shownPct = draft.enabled ? focusPct : 100;
      ui.live.setMetric('area', focusName, { sub: focusSub });
      ui.live.setMetric('chance', `${shownPct}% (×${fmtMult(shownPct)})`, { tone: focusTone });
      ui.live.setMetric('active', `${activeBonusCount} / ${MAX_AREAS}`, {
        tone: draft.enabled && activeBonusCount > 0 ? 'ok' : '',
        sub: d.countBadge(draft.areas.length, MAX_AREAS),
      });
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

    paintAreaSelect();
  }

  function paint() {
    const d = L();
    if (!ui.root) return;
    if (ui.hdr) {
      ui.hdr.localize({ title: d.title, desc: d.desc, enable: d.on });
    }
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.live) {
      ui.live.localize({
        title: d.liveTitle,
        baseNote: d.liveBase,
        labels: {
          area: d.liveMetricArea,
          chance: d.liveMetricChance,
          active: d.liveMetricActive,
        },
      });
    }
    if (ui.errNotice) {
      ui.errNotice.set(d.errLoad, loadFailed, 'danger');
      if (ui.errNotice.actionBtn) ui.errNotice.actionBtn.textContent = d.retry;
    }
    if (ui.modeNotice) ui.modeNotice.set(d.modeNote, true, 'info');
    if (ui.addCard) ui.addCard.setHeader(d.addCardTitle, d.addCardDesc);
    if (ui.listCard) ui.listCard.setHeader(d.listCardTitle, d.listCardDesc);
    if (ui.mainLbl) ui.mainLbl.textContent = d.main;
    if (ui.areaFilterLbl) ui.areaFilterLbl.textContent = d.search;
    if (ui.areaFilterIn) ui.areaFilterIn.placeholder = d.searchPh;
    if (ui.pctRow) {
      ui.pctRow.localize({
        label: d.second,
        rangeText: d.rangePct,
        resetAria: d.resetAria,
      });
    }
    if (ui.addBtn) ui.addBtn.textContent = d.addBtn;
    if (ui.tblSearchLbl) ui.tblSearchLbl.textContent = d.search;
    if (ui.tblSearchIn) ui.tblSearchIn.placeholder = d.searchPh;
    if (ui.changedLbl) ui.changedLbl.textContent = d.changedOnly;
    if (ui.region) ui.region.setAttribute('aria-label', d.allRegion);
    if (ui.thArea) ui.thArea.textContent = d.thArea;
    if (ui.thChance) ui.thChance.textContent = d.thChance;
    if (ui.thEffect) ui.thEffect.textContent = d.thEffect;
    if (ui.thAction) ui.thAction.textContent = d.thAction;
    if (ui.pager) ui.pager.localize();

    paintRows();
    paintDynamic();
  }

  async function loadData(preserveDraft = false) {
    if (!mounted) return;
    const myGen = ++reqGen;
    const reqLang = curLang();
    const sig = makeLocalSignal();
    loadFailed = false;
    if (ui.hdr && !loaded) ui.hdr.setStatus(L().loading, '');
    const res = await BS14.getSection(SLUG, {
      query: { lang: reqLang },
      signal: sig,
      isCurrent: () => active && myGen === reqGen,
    });
    if (myGen !== reqGen || sig?.aborted) return;
    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      paint();
      return;
    }
    loadedLang = reqLang;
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

    const titleEl = root.querySelector('#v1437Title');
    root.classList.add('bsu-sheet');

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1437RefreshBtn';
    refreshBtn.onclick = () => loadData(true);

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1437',
      titleEl,
      titleId: 'v1437Title',
      statusId: 'v1437Status',
      onId: 'v1437On',
      badges: [{ id: 'v1437Count', className: 'bsu-scope-badge' }],
      extraActions: [refreshBtn],
      onToggle: checked => { draft.enabled = checked; paintRows(); notifyChanged(); },
      onSave: () => saveChanges(),
      onDiscard: () => discardDraft(),
    });
    const countBadge = hdr.scopeBadges[0] || null;

    const live = BSUI.createLiveSummary({
      id: 'v1437LiveSummary',
      cols: 3,
      items: [
        { key: 'area' },
        { key: 'chance' },
        { key: 'active' },
      ],
    });

    const errNotice = BSUI.createNotice({
      id: 'v1437ErrBox',
      tone: 'danger',
      role: 'alert',
      hidden: true,
      retryId: 'v1437RetryBtn',
      onAction: () => loadData(true),
    });

    const modeNotice = BSUI.createNotice({
      id: 'v1437ModeNote',
      tone: 'info',
    });

    const grid = BSUI.createGroupGrid();

    // Left card: Add favoured area
    const addCard = BSUI.createGroupCard({ id: 'v1437AddCard' });

    const areaForm = document.createElement('div');
    areaForm.className = 'bsu-form-grid cols-2';

    const filterField = document.createElement('div');
    filterField.className = 'bsu-field';
    const areaFilterLbl = document.createElement('label');
    areaFilterLbl.setAttribute('for', 'v1437AreaFilter');
    const areaFilterIn = document.createElement('input');
    areaFilterIn.type = 'search';
    areaFilterIn.id = 'v1437AreaFilter';
    areaFilterIn.oninput = () => { areaFilter = areaFilterIn.value || ''; paintAreaSelect(); };
    filterField.append(areaFilterLbl, areaFilterIn);

    const areaField = document.createElement('div');
    areaField.className = 'bsu-field';
    const mainLbl = document.createElement('label');
    mainLbl.id = 'v1437Main';
    mainLbl.setAttribute('for', 'v1437AreaSel');
    const areaSel = document.createElement('select');
    areaSel.id = 'v1437AreaSel';
    areaSel.onchange = () => { selectedAreaId = areaSel.value || ''; paintDynamic(); };
    areaField.append(mainLbl, areaSel);

    areaForm.append(filterField, areaField);

    const pctRow = BSUI.createParamRow({
      labelId: 'v1437Second',
      inputId: 'v1437Pct',
      rangeId: 'v1437PctRange',
      errId: 'v1437PctErr',
      min: 100,
      max: 200,
      step: 1,
      baseValue: 100,
      defaultSlider: 100,
      unit: '%',
      onChange: raw => {
        pctRaw = raw === '' ? '100' : String(raw);
        paintDynamic();
      },
    });

    const limitNotice = BSUI.createNotice({
      id: 'v1437LimitHint',
      tone: 'warn',
      hidden: true,
    });

    const actionBar = document.createElement('div');
    actionBar.className = 'bsu-inline-bar';
    const addBtn = document.createElement('button');
    addBtn.type = 'button';
    addBtn.className = 'btn primary';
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
    actionBar.append(addBtn, effectLine);

    addCard.body.append(areaForm, pctRow.el, limitNotice.el, actionBar);

    // Right card: Configured areas table
    const listCard = BSUI.createGroupCard({ id: 'v1437ListCard', titleId: 'v1437More' });

    const tblBar = document.createElement('div');
    tblBar.className = 'bsu-inline-bar';
    const tblSearchWrap = document.createElement('label');
    tblSearchWrap.className = 'bsu-inline-group';
    const tblSearchLbl = document.createElement('span');
    const tblSearchIn = document.createElement('input');
    tblSearchIn.type = 'search';
    tblSearchIn.id = 'v1437TableSearch';
    tblSearchIn.oninput = () => { tableQuery = tblSearchIn.value || ''; tablePage = 1; paintRows(); };
    tblSearchWrap.append(tblSearchLbl, tblSearchIn);

    const chWrap = document.createElement('label');
    chWrap.className = 'bsu-toggle-pill';
    const chCb = document.createElement('input');
    chCb.type = 'checkbox';
    chCb.className = 'bs-toggle';
    chCb.id = 'v1437ChangedOnly';
    chCb.onchange = () => { changedOnly = chCb.checked; tablePage = 1; paintRows(); };
    const changedLbl = document.createElement('span');
    chWrap.append(chCb, changedLbl);
    tblBar.append(tblSearchWrap, chWrap);

    const region = document.createElement('div');
    region.className = 'bsu-table-card';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');
    const table = document.createElement('table');
    table.className = 'bsu-table';
    const thead = document.createElement('thead');
    const hr = document.createElement('tr');
    const thArea = document.createElement('th'); thArea.scope = 'col';
    const thChance = document.createElement('th'); thChance.scope = 'col';
    const thEffect = document.createElement('th'); thEffect.scope = 'col';
    const thAction = document.createElement('th'); thAction.scope = 'col';
    hr.append(thArea, thChance, thEffect, thAction);
    thead.append(hr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1437Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = BSUI.createPager({
      id: 'v1437Pager',
      onPrev: () => { if (tablePage > 1) { tablePage--; paintRows(); } },
      onNext: () => { tablePage++; paintRows(); },
    });

    listCard.body.append(tblBar, region, pager.el);
    grid.append(addCard.el, listCard.el);

    root.replaceChildren(hdr.el, live.el, errNotice.el, modeNotice.el, grid);

    Object.assign(ui, {
      hdr, countBadge, refreshBtn, live, errNotice, modeNotice,
      addCard, listCard, mainLbl, areaSel, areaFilterLbl, areaFilterIn,
      pctRow, addBtn, effectLine, limitNotice,
      tblSearchLbl, tblSearchIn, changedLbl, region,
      thArea, thChance, thEffect, thAction, tbody, pager,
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
    if (active && loaded && loadedLang !== curLang()) loadData(true);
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
    discard: discardDraft,
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Favoured = v14Favoured;
