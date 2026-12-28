// Balance Studio V14-30 Unique item variants read-only browser (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, read-only R section (no save bar), uses BS14.getSection via apiRequest().
const V14_VARIANTS_I18N = {
  ru: {
    btn: 'Варианты уникальных предметов',
    title: 'Варианты уникальных предметов',
    main: 'Изменённые свойства',
    second: 'Наследные свойства',
    more: 'Исходное свойство',
    newMod: 'Новое свойство',
    legacyMod: 'Наследное свойство',
    search: 'Поиск',
    searchPh: 'Название предмета или свойства…',
    refresh: 'Обновить',
    retry: 'Повторить',
    prev: 'Назад',
    next: 'Далее',
    noResults: 'Ничего не найдено',
    readOnly: 'Только чтение',
    loading: 'Загрузка вариантов уникальных предметов…',
    errLoad: 'Не удалось загрузить каталог вариантов уникальных предметов.',
    countSummary: (items, rows) => `Уникальных предметов: ${items} · строк свойств: ${rows}`,
    multiHint: 'Один уникальный предмет может иметь несколько замен, поэтому строк свойств больше, чем предметов.',
    changesCount: n => `Свойств: ${n}`,
    resultsRegion: 'Список вариантов уникальных предметов',
  },
  en: {
    btn: 'Unique variants',
    title: 'Unique variants',
    main: 'Changed modifiers',
    second: 'Legacy modifiers',
    more: 'Original modifier',
    newMod: 'New modifier',
    legacyMod: 'Legacy modifier',
    search: 'Search',
    searchPh: 'Item or modifier name…',
    refresh: 'Refresh',
    retry: 'Retry',
    prev: 'Previous',
    next: 'Next',
    noResults: 'No results',
    readOnly: 'Read only',
    loading: 'Loading unique item variants…',
    errLoad: 'Could not load unique item variants catalog.',
    countSummary: (items, rows) => `Unique items: ${items} · modifier rows: ${rows}`,
    multiHint: 'A single unique item may have multiple replacements, so modifier rows exceed the number of unique items.',
    changesCount: n => `Modifiers: ${n}`,
    resultsRegion: 'Unique item variants list',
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
  let searchTimer = null;
  let reqGen = 0;

  let currentKind = 'foulborn';
  let currentQuery = '';
  let currentPage = 1;
  let lastPayload = null;
  let loading = false;
  let loadFailed = false;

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
  }

  function makeRequestSignal() {
    cancelLocalRequest();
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

  function paintControls() {
    const d = L();
    if (ui.titleEl) ui.titleEl.textContent = d.title;
    if (ui.roBadge) ui.roBadge.textContent = d.readOnly;
    if (ui.mainBtn) {
      ui.mainBtn.textContent = d.main;
      const isFoul = currentKind === 'foulborn';
      ui.mainBtn.classList.toggle('active', isFoul);
      ui.mainBtn.setAttribute('aria-pressed', String(isFoul));
    }
    if (ui.secondBtn) {
      ui.secondBtn.textContent = d.second;
      const isVest = currentKind === 'vestigial';
      ui.secondBtn.classList.toggle('active', isVest);
      ui.secondBtn.setAttribute('aria-pressed', String(isVest));
    }
    if (ui.searchLblText) ui.searchLblText.textContent = d.search;
    if (ui.searchInput) ui.searchInput.placeholder = d.searchPh;
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.multiHint) ui.multiHint.textContent = d.multiHint;
    if (ui.moreLegend) ui.moreLegend.textContent = d.more;
  }

  function paintBody() {
    if (!ui.stateBox) return;
    const d = L();

    if (loading) {
      const p = document.createElement('p');
      p.textContent = d.loading;
      ui.stateBox.replaceChildren(p);
      return;
    }

    if (loadFailed) {
      const wrap = document.createElement('div');
      wrap.setAttribute('role', 'alert');
      const p = document.createElement('p');
      p.textContent = d.errLoad;
      const retryBtn = document.createElement('button');
      retryBtn.type = 'button';
      retryBtn.className = 'btn-sm';
      retryBtn.id = 'v1430RetryBtn';
      retryBtn.textContent = d.retry;
      retryBtn.onclick = () => fetchVariants(currentPage);
      wrap.append(p, retryBtn);
      ui.stateBox.replaceChildren(wrap);
      return;
    }

    const payload = lastPayload || { rows: [], total: 0, totalRows: 0, page: 1 };
    const rows = Array.isArray(payload.rows) ? payload.rows : [];
    const total = Number.isInteger(payload.total) && payload.total >= 0 ? payload.total : rows.length;
    const totalRows = Number.isInteger(payload.totalRows) && payload.totalRows >= 0 ? payload.totalRows : rows.reduce((acc, r) => acc + (Array.isArray(r.changes) ? r.changes.length : 0), 0);
    const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));
    currentPage = Math.min(Math.max(1, Number(payload.page) || currentPage), totalPages);

    if (ui.countOut) {
      ui.countOut.textContent = d.countSummary(total, totalRows);
    }

    if (rows.length === 0) {
      const p = document.createElement('p');
      p.setAttribute('role', 'status');
      p.textContent = d.noResults;
      ui.stateBox.replaceChildren(p);
      return;
    }

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', d.resultsRegion);
    region.setAttribute('tabindex', '0');

    const listEl = document.createElement('div');
    listEl.id = 'v1430Rows';
    const openedDetails = [];

    for (const item of rows) {
      const det = document.createElement('details');
      det.open = false;
      const changes = Array.isArray(item.changes) ? item.changes : [];

      const sum = document.createElement('summary');
      const nameSpan = document.createElement('strong');
      nameSpan.textContent = String(item.name || '');
      const cntSpan = document.createElement('span');
      cntSpan.textContent = ' · ' + d.changesCount(changes.length);
      sum.append(nameSpan, cntSpan);

      det.addEventListener('toggle', () => {
        if (!det.open) return;
        for (const other of openedDetails) {
          if (other !== det && other.open) other.open = false;
        }
      });
      openedDetails.push(det);

      const tbl = document.createElement('table');
      const thead = document.createElement('thead');
      const htr = document.createElement('tr');
      if (currentKind === 'foulborn') {
        const thFrom = document.createElement('th');
        thFrom.setAttribute('scope', 'col');
        thFrom.textContent = d.more;
        const thTo = document.createElement('th');
        thTo.setAttribute('scope', 'col');
        thTo.textContent = d.newMod;
        htr.append(thFrom, thTo);
      } else {
        const thLeg = document.createElement('th');
        thLeg.setAttribute('scope', 'col');
        thLeg.textContent = d.legacyMod;
        htr.append(thLeg);
      }
      thead.append(htr);

      const tb = document.createElement('tbody');
      for (const ch of changes) {
        const tr = document.createElement('tr');
        if (currentKind === 'foulborn') {
          const tdFrom = document.createElement('td');
          tdFrom.textContent = String(ch?.from ?? '');
          const tdTo = document.createElement('td');
          tdTo.textContent = String(ch?.to ?? '');
          tr.append(tdFrom, tdTo);
        } else {
          const tdTo = document.createElement('td');
          tdTo.textContent = String(ch?.to ?? '');
          tr.append(tdTo);
        }
        tb.append(tr);
      }
      tbl.append(thead, tb);
      det.append(sum, tbl);
      listEl.append(det);
    }

    region.append(listEl);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.id = 'v1430Prev';
    prevBtn.textContent = d.prev;
    prevBtn.disabled = currentPage <= 1;
    prevBtn.onclick = () => { if (currentPage > 1) fetchVariants(currentPage - 1); };

    const pageOut = document.createElement('output');
    pageOut.id = 'v1430PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    pageOut.textContent = `${currentPage} / ${totalPages}`;

    const nextBtn = document.createElement('button');
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.id = 'v1430Next';
    nextBtn.textContent = d.next;
    nextBtn.disabled = currentPage >= totalPages;
    nextBtn.onclick = () => { if (currentPage < totalPages) fetchVariants(currentPage + 1); };

    pager.append(prevBtn, pageOut, nextBtn);
    ui.stateBox.replaceChildren(region, pager);
  }

  async function fetchVariants(targetPage) {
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
    paintBody();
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

    let titleEl = root.querySelector('#v1430Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1430Title';
      titleEl.setAttribute('tabindex', '-1');
      root.append(titleEl);
    }
    ui.titleEl = titleEl;

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';

    const roBadge = document.createElement('span');
    roBadge.id = 'v1430ReadOnly';
    roBadge.className = 'badge';
    ui.roBadge = roBadge;

    const searchLbl = document.createElement('label');
    searchLbl.setAttribute('for', 'v1430Query');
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
    searchLbl.append(searchLblText, searchInput);
    ui.searchLblText = searchLblText;
    ui.searchInput = searchInput;

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1430Refresh';
    refreshBtn.onclick = () => fetchVariants(currentPage);
    ui.refreshBtn = refreshBtn;

    topTools.append(roBadge, searchLbl, refreshBtn);

    const modeBar = document.createElement('div');
    modeBar.className = 'bs-subtabs';

    const mainBtn = document.createElement('button');
    mainBtn.type = 'button';
    mainBtn.className = 'bs-subtab active';
    mainBtn.id = 'v1430Main';
    mainBtn.setAttribute('aria-pressed', 'true');
    mainBtn.onclick = () => switchKind('foulborn');
    ui.mainBtn = mainBtn;

    const secondBtn = document.createElement('button');
    secondBtn.type = 'button';
    secondBtn.className = 'bs-subtab';
    secondBtn.id = 'v1430Second';
    secondBtn.setAttribute('aria-pressed', 'false');
    secondBtn.onclick = () => switchKind('vestigial');
    ui.secondBtn = secondBtn;

    modeBar.append(mainBtn, secondBtn);

    const metaBar = document.createElement('div');
    metaBar.className = 'v14-tools';
    const countOut = document.createElement('output');
    countOut.id = 'v1430Count';
    countOut.setAttribute('aria-live', 'polite');
    const moreLegend = document.createElement('span');
    moreLegend.id = 'v1430More';
    metaBar.append(countOut, moreLegend);
    ui.countOut = countOut;
    ui.moreLegend = moreLegend;

    const multiHint = document.createElement('p');
    multiHint.id = 'v1430Hint';
    ui.multiHint = multiHint;

    const stateBox = document.createElement('div');
    stateBox.id = 'v1430State';
    ui.stateBox = stateBox;

    root.append(topTools, modeBar, metaBar, multiHint, stateBox);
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
    getState: () => ({ kind: currentKind, query: currentQuery, page: currentPage }),
  };
})();

if (typeof window !== 'undefined') window.v14Variants = v14Variants;
