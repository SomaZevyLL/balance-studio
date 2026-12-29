// Balance Studio V14-30 Unique item variants read-only comparison tool (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, read-only R section (no save bar / no #bsUnsavedBar), uses BSUI + BS14.getSection.
const V14_VARIANTS_I18N = {
  ru: {
    btn: 'Варианты уникальных предметов',
    title: 'Варианты уникальных предметов',
    desc: 'Инструмент сравнения уникальных предметов: исходное и заменённое свойство рядом для Foulborn и наследные варианты Vestigial.',
    main: 'Foulborn · Изменённые',
    second: 'Vestigial · Наследные',
    more: 'Исходное свойство',
    newMod: 'Заменённое свойство',
    legacyMod: 'Наследное свойство',
    search: 'Поиск',
    searchPh: 'Название предмета или свойства…',
    refresh: 'Обновить',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    readOnly: 'Только чтение',
    loading: 'Загрузка вариантов уникальных предметов…',
    errLoad: 'Не удалось загрузить каталог вариантов уникальных предметов.',
    liveTitle: 'Раздельные счётчики наборов (пересекаются, не складываются)',
    liveBase: 'Только чтение · изменения не сохраняются',
    liveMetricFoulborn: 'Foulborn (предметы / строки)',
    liveMetricVestigial: 'Vestigial (предметы / строки)',
    liveMetricShown: 'Текущая выборка',
    livePairFmt: (items, rows) => `${items} / ${rows}`,
    livePairSub: (items, rows) => `${items} уников · ${rows} строк свойств`,
    countSummary: (items, rows) => `Найдено уников: ${items} · строк свойств: ${rows}`,
    multiHint: 'Наборы Foulborn и Vestigial пересекаются по предметам, поэтому их счётчики всегда показываются раздельно и не складываются. Один предмет может иметь несколько замен.',
    changesCount: n => `Замен: ${n}`,
    resultsRegion: 'Сравнение вариантов уникальных предметов',
  },
  en: {
    btn: 'Unique variants',
    title: 'Unique variants',
    desc: 'Side-by-side comparison tool for unique items: original vs replaced modifiers in Foulborn and legacy modifiers in Vestigial.',
    main: 'Foulborn · Changed',
    second: 'Vestigial · Legacy',
    more: 'Original modifier',
    newMod: 'Replaced modifier',
    legacyMod: 'Legacy modifier',
    search: 'Search',
    searchPh: 'Item or modifier name…',
    refresh: 'Refresh',
    retry: 'Retry',
    noResults: 'No results',
    readOnly: 'Read only',
    loading: 'Loading unique item variants…',
    errLoad: 'Could not load unique item variants catalog.',
    liveTitle: 'Separate set counters (overlapping sets are never summed)',
    liveBase: 'Read only · no save state or unsaved bar',
    liveMetricFoulborn: 'Foulborn (items / rows)',
    liveMetricVestigial: 'Vestigial (items / rows)',
    liveMetricShown: 'Current view',
    livePairFmt: (items, rows) => `${items} / ${rows}`,
    livePairSub: (items, rows) => `${items} uniques · ${rows} modifier rows`,
    countSummary: (items, rows) => `Matching uniques: ${items} · modifier rows: ${rows}`,
    multiHint: 'Foulborn and Vestigial sets overlap across unique items, so their counters are always kept separate and never summed. One item can have multiple replacements.',
    changesCount: n => `Modifiers: ${n}`,
    resultsRegion: 'Unique item variants comparison',
  }
};

const v14Variants = (() => {
  const VIEW_KEY = 'v1430';
  const SLUG = 'variants';
  const PAGE_SIZE = 12;

  let mounted = false;
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let peerCtrl = null;
  let searchTimer = null;
  let reqGen = 0;

  let currentKind = 'foulborn';
  let currentQuery = '';
  let currentPage = 1;
  let lastPayload = null;
  let loading = false;
  let loadFailed = false;
  const catalogCounts = {
    foulborn: null,
    vestigial: null,
  };

  const ui = {};

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function L() {
    return V14_VARIANTS_I18N[curLang()] || V14_VARIANTS_I18N.ru;
  }

  function cancelLocalRequest() {
    if (searchTimer !== null) {
      clearTimeout(searchTimer);
      searchTimer = null;
    }
    if (localCtrl) {
      try { localCtrl.abort(); } catch {}
      localCtrl = null;
    }
    if (peerCtrl) {
      try { peerCtrl.abort(); } catch {}
      peerCtrl = null;
    }
  }

  function makeRequestSignal() {
    if (searchTimer !== null) {
      clearTimeout(searchTimer);
      searchTimer = null;
    }
    if (localCtrl) {
      try { localCtrl.abort(); } catch {}
      localCtrl = null;
    }
    if (typeof AbortController === 'undefined') return viewSignal;
    localCtrl = new AbortController();
    if (viewSignal) {
      if (viewSignal.aborted) {
        localCtrl.abort();
      } else if (typeof viewSignal.addEventListener === 'function') {
        const ctrl = localCtrl;
        viewSignal.addEventListener('abort', () => { try { ctrl.abort(); } catch {} }, { once: true });
      }
    }
    return localCtrl.signal;
  }

  function recordCounts(kind, data) {
    if (!data || typeof data !== 'object') return;
    const names = Number.isInteger(data.catalogTotalNames) ? data.catalogTotalNames
      : (Number.isInteger(data.total) ? data.total : null);
    const rows = Number.isInteger(data.catalogTotalRows) ? data.catalogTotalRows
      : (Number.isInteger(data.totalRows) ? data.totalRows : null);
    if (names !== null && rows !== null) {
      catalogCounts[kind] = { names, rows };
    }
  }

  function paintCounters() {
    const d = L();
    const fc = catalogCounts.foulborn;
    const vc = catalogCounts.vestigial;

    if (ui.mainCountBadge) {
      ui.mainCountBadge.textContent = fc ? d.livePairFmt(fc.names, fc.rows) : '—';
    }
    if (ui.secondCountBadge) {
      ui.secondCountBadge.textContent = vc ? d.livePairFmt(vc.names, vc.rows) : '—';
    }

    if (ui.live) {
      ui.live.setMetric(
        'foulborn',
        fc ? d.livePairFmt(fc.names, fc.rows) : '—',
        { tone: currentKind === 'foulborn' ? 'accent' : '', sub: fc ? d.livePairSub(fc.names, fc.rows) : '' }
      );
      ui.live.setMetric(
        'vestigial',
        vc ? d.livePairFmt(vc.names, vc.rows) : '—',
        { tone: currentKind === 'vestigial' ? 'accent' : '', sub: vc ? d.livePairSub(vc.names, vc.rows) : '' }
      );
      const payload = lastPayload || { rows: [], total: 0, totalRows: 0 };
      const total = Number.isInteger(payload.total) ? payload.total : 0;
      const totalRows = Number.isInteger(payload.totalRows) ? payload.totalRows : 0;
      ui.live.setMetric('shown', d.livePairFmt(total, totalRows), {
        sub: d.countSummary(total, totalRows),
      });
    }
  }

  function paintControls() {
    const d = L();
    if (ui.hdr) {
      ui.hdr.localize({ title: d.title, desc: d.desc });
      if (ui.hdr.statusBadge) ui.hdr.statusBadge.hidden = true;
    }
    if (ui.roBadge) ui.roBadge.textContent = d.readOnly;
    if (ui.live) {
      ui.live.localize({
        title: d.liveTitle,
        baseNote: d.liveBase,
        labels: {
          foulborn: d.liveMetricFoulborn,
          vestigial: d.liveMetricVestigial,
          shown: d.liveMetricShown,
        },
      });
    }
    if (ui.mainBtn) {
      const isFoul = currentKind === 'foulborn';
      ui.mainBtn.classList.toggle('is-active', isFoul);
      ui.mainBtn.setAttribute('aria-pressed', String(isFoul));
      ui.mainLbl.textContent = d.main;
    }
    if (ui.secondBtn) {
      const isVest = currentKind === 'vestigial';
      ui.secondBtn.classList.toggle('is-active', isVest);
      ui.secondBtn.setAttribute('aria-pressed', String(isVest));
      ui.secondLbl.textContent = d.second;
    }
    if (ui.searchLblText) ui.searchLblText.textContent = d.search;
    if (ui.searchInput) ui.searchInput.placeholder = d.searchPh;
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.multiNotice) ui.multiNotice.set(d.multiHint, true, 'info');
    if (ui.moreLegend) ui.moreLegend.textContent = d.more;
    if (ui.pager) ui.pager.localize();
    paintCounters();
  }

  function paintBody() {
    if (!ui.stateBox) return;
    const d = L();

    if (loading) {
      const p = document.createElement('p');
      p.className = 'muted';
      p.textContent = d.loading;
      ui.stateBox.replaceChildren(p);
      if (ui.pager) ui.pager.update(1, 1);
      return;
    }

    if (loadFailed) {
      const box = BSUI.createNotice({
        tone: 'danger',
        role: 'alert',
        retryId: 'v1430RetryBtn',
        onAction: () => fetchVariants(currentPage),
      });
      box.set(d.errLoad, true, 'danger');
      if (box.actionBtn) box.actionBtn.textContent = d.retry;
      ui.stateBox.replaceChildren(box.el);
      if (ui.pager) ui.pager.update(1, 1);
      return;
    }

    const payload = lastPayload || { rows: [], total: 0, totalRows: 0, page: 1 };
    const rows = Array.isArray(payload.rows) ? payload.rows : [];
    const total = Number.isInteger(payload.total) && payload.total >= 0 ? payload.total : rows.length;
    const totalRows = Number.isInteger(payload.totalRows) && payload.totalRows >= 0
      ? payload.totalRows
      : rows.reduce((acc, r) => acc + (Array.isArray(r.changes) ? r.changes.length : 0), 0);
    const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));
    currentPage = Math.min(Math.max(1, Number(payload.page) || currentPage), totalPages);

    if (ui.countOut) ui.countOut.textContent = d.countSummary(total, totalRows);
    paintCounters();

    if (rows.length === 0) {
      const p = document.createElement('p');
      p.className = 'muted';
      p.setAttribute('role', 'status');
      p.textContent = d.noResults;
      ui.stateBox.replaceChildren(p);
      if (ui.pager) ui.pager.update(1, 1);
      return;
    }

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', d.resultsRegion);
    region.setAttribute('tabindex', '0');

    const listEl = document.createElement('div');
    listEl.className = 'bsu-diff-list';
    listEl.id = 'v1430Rows';

    for (const item of rows) {
      const changes = Array.isArray(item.changes) ? item.changes : [];
      const card = document.createElement('div');
      card.className = 'bsu-diff-card';

      const cardHead = document.createElement('div');
      cardHead.className = 'bsu-diff-head';
      const nameEl = document.createElement('strong');
      nameEl.textContent = String(item.name || '');
      const cntBadge = document.createElement('span');
      cntBadge.className = 'bsu-base-pill';
      cntBadge.textContent = d.changesCount(changes.length);
      cardHead.append(nameEl, cntBadge);
      card.append(cardHead);

      for (const ch of changes) {
        if (currentKind === 'foulborn') {
          const pair = document.createElement('div');
          pair.className = 'bsu-diff-pair';

          const oldCol = document.createElement('div');
          oldCol.className = 'bsu-diff-col is-old';
          const oldLbl = document.createElement('small');
          oldLbl.textContent = d.more;
          const oldTxt = document.createElement('span');
          oldTxt.textContent = String(ch?.from ?? '');
          oldCol.append(oldLbl, oldTxt);

          const newCol = document.createElement('div');
          newCol.className = 'bsu-diff-col is-new';
          const newLbl = document.createElement('small');
          newLbl.textContent = d.newMod;
          const newTxt = document.createElement('span');
          newTxt.textContent = String(ch?.to ?? '');
          newCol.append(newLbl, newTxt);

          pair.append(oldCol, newCol);
          card.append(pair);
        } else {
          const legCol = document.createElement('div');
          legCol.className = 'bsu-diff-col';
          const legLbl = document.createElement('small');
          legLbl.textContent = d.legacyMod;
          const legTxt = document.createElement('span');
          legTxt.textContent = String(ch?.to ?? '');
          legCol.append(legLbl, legTxt);
          card.append(legCol);
        }
      }
      listEl.append(card);
    }

    region.append(listEl);
    ui.stateBox.replaceChildren(region);
    if (ui.pager) ui.pager.update(currentPage, totalPages);
  }

  async function fetchPeerCount(otherKind) {
    if (catalogCounts[otherKind] || typeof BS14 === 'undefined' || typeof BS14.getSection !== 'function') return;
    if (peerCtrl) { try { peerCtrl.abort(); } catch {} peerCtrl = null; }
    peerCtrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
    const sig = peerCtrl?.signal;
    const res = await BS14.getSection(SLUG, {
      query: { kind: otherKind, q: '', page: '1', lang: curLang() },
      signal: sig,
      isCurrent: () => active && !sig?.aborted,
    });
    if (!active || sig?.aborted) return;
    if (res && res.ok && res.data && res.data.ok !== false) {
      recordCounts(otherKind, res.data);
      paintCounters();
    }
  }

  async function fetchVariants(targetPage, forceRefreshPeer = false) {
    const myGen = ++reqGen;
    const pageNum = Math.max(1, Number(targetPage) || 1);
    const sig = makeRequestSignal();

    loading = true;
    loadFailed = false;
    if (ui.refreshBtn) ui.refreshBtn.disabled = true;
    paintBody();

    const res = typeof BS14 !== 'undefined' && typeof BS14.getSection === 'function'
      ? await BS14.getSection(SLUG, {
          query: {
            kind: currentKind,
            q: currentQuery,
            page: String(pageNum),
            lang: curLang(),
          },
          signal: sig,
          isCurrent: () => myGen === reqGen && active && !sig?.aborted,
        })
      : { ok: false, status: 0 };

    if (myGen !== reqGen || sig?.aborted) return;
    loading = false;
    if (ui.refreshBtn) ui.refreshBtn.disabled = false;

    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      paintBody();
      return;
    }

    lastPayload = res.data;
    recordCounts(currentKind, res.data);
    paintBody();

    const otherKind = currentKind === 'foulborn' ? 'vestigial' : 'foulborn';
    if (forceRefreshPeer) catalogCounts[otherKind] = null;
    if (!catalogCounts[otherKind]) fetchPeerCount(otherKind);
  }

  function switchKind(nextKind) {
    const norm = nextKind === 'vestigial' ? 'vestigial' : 'foulborn';
    if (currentKind === norm && lastPayload) return;
    currentKind = norm;
    currentPage = 1;
    paintControls();
    fetchVariants(1);
  }

  function mount(root) {
    if (!root || mounted) return;
    mounted = true;

    const titleEl = root.querySelector('#v1430Title');
    root.classList.add('bsu-sheet');

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1430Refresh';
    refreshBtn.onclick = () => fetchVariants(currentPage, true);

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1430',
      titleEl,
      titleId: 'v1430Title',
      statusId: 'v1430Status',
      showEnable: false,
      showSaveActions: false,
      badges: [{ id: 'v1430ReadOnly', className: 'bsu-scope-badge' }],
      extraActions: [refreshBtn],
    });
    const roBadge = hdr.scopeBadges[0] || null;

    const live = BSUI.createLiveSummary({
      id: 'v1430LiveSummary',
      cols: 3,
      items: [
        { key: 'foulborn' },
        { key: 'vestigial' },
        { key: 'shown' },
      ],
    });

    const multiNotice = BSUI.createNotice({
      id: 'v1430Hint',
      tone: 'info',
    });

    // Mode tabs (Foulborn vs Vestigial) with separate counters + Search bar
    const controlsBar = document.createElement('div');
    controlsBar.className = 'bsu-inline-bar';

    const modeTabs = document.createElement('div');
    modeTabs.className = 'bsu-mode-tabs';

    const mainBtn = document.createElement('button');
    mainBtn.type = 'button';
    mainBtn.className = 'bsu-mode-tab is-active';
    mainBtn.id = 'v1430Main';
    mainBtn.setAttribute('aria-pressed', 'true');
    const mainLbl = document.createElement('span');
    const mainCountBadge = document.createElement('span');
    mainCountBadge.className = 'bsu-base-pill';
    mainCountBadge.id = 'v1430CountFoulborn';
    mainBtn.append(mainLbl, mainCountBadge);
    mainBtn.onclick = () => switchKind('foulborn');

    const secondBtn = document.createElement('button');
    secondBtn.type = 'button';
    secondBtn.className = 'bsu-mode-tab';
    secondBtn.id = 'v1430Second';
    secondBtn.setAttribute('aria-pressed', 'false');
    const secondLbl = document.createElement('span');
    const secondCountBadge = document.createElement('span');
    secondCountBadge.className = 'bsu-base-pill';
    secondCountBadge.id = 'v1430CountVestigial';
    secondBtn.append(secondLbl, secondCountBadge);
    secondBtn.onclick = () => switchKind('vestigial');

    modeTabs.append(mainBtn, secondBtn);

    const searchWrap = document.createElement('label');
    searchWrap.className = 'bsu-inline-group';
    searchWrap.setAttribute('for', 'v1430Query');
    const searchLblText = document.createElement('span');
    const searchInput = document.createElement('input');
    searchInput.type = 'search';
    searchInput.id = 'v1430Query';
    searchInput.maxLength = 80;
    searchInput.autocomplete = 'off';
    searchInput.oninput = () => {
      currentQuery = String(searchInput.value || '').trim().slice(0, 80);
      currentPage = 1;
      if (searchTimer !== null) clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        searchTimer = null;
        if (active) fetchVariants(1);
      }, 150);
    };
    searchWrap.append(searchLblText, searchInput);

    controlsBar.append(modeTabs, searchWrap);

    const metaBar = document.createElement('div');
    metaBar.className = 'bsu-inline-bar';
    const countOut = document.createElement('output');
    countOut.id = 'v1430Count';
    countOut.className = 'muted';
    countOut.setAttribute('aria-live', 'polite');
    const moreLegend = document.createElement('span');
    moreLegend.id = 'v1430More';
    moreLegend.className = 'bsu-base-pill';
    moreLegend.hidden = true;
    metaBar.append(countOut, moreLegend);

    const stateBox = document.createElement('div');
    stateBox.id = 'v1430State';

    const pager = BSUI.createPager({
      id: 'v1430Pager',
      prevId: 'v1430Prev',
      infoId: 'v1430PageOut',
      nextId: 'v1430Next',
      onPrev: () => { if (currentPage > 1) fetchVariants(currentPage - 1); },
      onNext: () => fetchVariants(currentPage + 1),
    });

    root.replaceChildren(hdr.el, live.el, multiNotice.el, controlsBar, metaBar, stateBox, pager.el);

    Object.assign(ui, {
      hdr, roBadge, refreshBtn, live, multiNotice,
      mainBtn, mainLbl, mainCountBadge, secondBtn, secondLbl, secondCountBadge,
      searchLblText, searchInput, countOut, moreLegend, stateBox, pager,
    });
    paintControls();
  }

  function enter(root, signal) {
    mount(root);
    active = true;
    viewSignal = signal;
    paintControls();
    fetchVariants(currentPage);
  }

  function localize(root) {
    if (!mounted && root) mount(root);
    paintControls();
    if (active) fetchVariants(currentPage);
    else paintBody();
  }

  function leave() {
    active = false;
    viewSignal = undefined;
    reqGen++;
    cancelLocalRequest();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'uniques',
      key: SLUG,
      readOnly: true,
      title: { ru: V14_VARIANTS_I18N.ru.title, en: V14_VARIANTS_I18N.en.title },
      desc: {
        ru: 'Сравнить изменённые и наследные свойства уникальных предметов',
        en: 'Compare changed and legacy modifiers of unique items',
      },
      aliases: 'уники варианты замена наследие foulborn vestigial unique',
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
    switchKind,
    getState: () => ({ kind: currentKind, query: currentQuery, page: currentPage, counts: { ...catalogCounts } }),
  };
})();

if (typeof window !== 'undefined') window.v14Variants = v14Variants;
