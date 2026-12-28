// Balance Studio V14-05 Formula Library (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM nodes only, uses BS14.getSection via apiRequest().
const V14_FORMULAS_I18N = {
  ru: {
    btn: 'Каталог и движок формул',
    title: 'Каталог и движок формул',
    main: 'Категория',
    second: 'Доступно для изменения',
    more: 'Источник значения',
    rule: 'Действует · правило · версия',
    search: 'Поиск',
    searchPlaceholder: 'Название, категория или номер расчёта',
    refresh: 'Обновить',
    retry: 'Повторить',
    previous: 'Назад',
    next: 'Далее',
    readOnlyBadge: 'Только чтение',
    groupAll: 'Все категории',
    groupCombat: 'Бой и защита',
    groupLeague: 'Лиговые механики',
    groupOther: 'Прочие расчёты',
    sourceCode: 'Исходное',
    sourceTable: 'Таблица',
    sourceStudio: 'Настройка студии',
    sourceExternal: 'Внешний мод',
    legendCode: 'Исходное — используется базовый расчёт игры без замен.',
    legendTable: 'Таблица — активно правило из серверной таблицы данных.',
    legendStudio: 'Настройка студии — активно правило из редактора Balance Studio.',
    legendExternal: 'Внешний мод — расчёт изменён сторонним слоем.',
    legendAdminNote: 'Фактический текст активного правила и версия видны только администратору и не редактируются вручную.',
    thIndex: '№',
    thLabel: 'Расчёт',
    thGroup: 'Категория',
    thSource: 'Источник',
    thAction: 'Редактор',
    stateActive: 'Действует',
    stateOriginal: 'Исходное',
    conflictBadge: 'Конфликт',
    openSheet: 'Открыть лист',
    noSheet: 'Только чтение',
    noResults: 'Ничего не найдено',
    loading: 'Загрузка каталога…',
    errLoad: 'Не удалось загрузить каталог расчётов.',
    summaryText: (total, catalog, ver) => `Показано: ${total} из ${catalog} · версия правил v${ver}`,
    pageText: (page, pages) => `${page} / ${pages}`,
    tableRegion: 'Каталог расчётов',
  },
  en: {
    btn: 'Formula library',
    title: 'Formula library',
    main: 'Category',
    second: 'Editable',
    more: 'Value source',
    rule: 'Active · rule · version',
    search: 'Search',
    searchPlaceholder: 'Name, category or calculation number',
    refresh: 'Refresh',
    retry: 'Retry',
    previous: 'Previous',
    next: 'Next',
    readOnlyBadge: 'Read only',
    groupAll: 'All categories',
    groupCombat: 'Combat & defences',
    groupLeague: 'League mechanics',
    groupOther: 'Other calculations',
    sourceCode: 'Original',
    sourceTable: 'Table',
    sourceStudio: 'Studio setting',
    sourceExternal: 'External mod',
    legendCode: 'Original — uses the default game calculation with no override.',
    legendTable: 'Table — active rule from the server data table.',
    legendStudio: 'Studio setting — active rule managed by Balance Studio.',
    legendExternal: 'External mod — overridden by another layer.',
    legendAdminNote: 'Effective rule text and version are strictly admin-only and read-only.',
    thIndex: '#',
    thLabel: 'Calculation',
    thGroup: 'Category',
    thSource: 'Source',
    thAction: 'Editor',
    stateActive: 'Active',
    stateOriginal: 'Original',
    conflictBadge: 'Conflict',
    openSheet: 'Open sheet',
    noSheet: 'Read only',
    noResults: 'No results',
    loading: 'Loading catalog…',
    errLoad: 'Could not load calculation catalog.',
    summaryText: (total, catalog, ver) => `Showing ${total} of ${catalog} · rules version v${ver}`,
    pageText: (page, pages) => `${page} / ${pages}`,
    tableRegion: 'Calculation catalog',
  }
};

const v14Formulas = (() => {
  const SLUG = 'formulas';
  const PAGE_SIZE = 12;
  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let mounted = false;
  let active = false;
  let loading = false;
  let loadFailed = false;
  let searchTimer = null;
  let rootEl = null;

  const state = {
    q: '',
    group: 'all',
    editable: false,
    page: 1,
    total: 0,
    totalCatalog: 0,
    version: 0,
    rows: [],
  };

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function ft() {
    return V14_FORMULAS_I18N[curLang()] || V14_FORMULAS_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function setStyle(el, props) {
    if (el && el.style && props) Object.assign(el.style, props);
  }

  function groupLabel(group) {
    const t = ft();
    if (group === 'combat') return t.groupCombat;
    if (group === 'league') return t.groupLeague;
    if (group === 'other') return t.groupOther;
    return t.groupAll;
  }

  function sourceLabel(source) {
    const t = ft();
    if (source === 'table') return t.sourceTable;
    if (source === 'studio') return t.sourceStudio;
    if (source === 'external') return t.sourceExternal;
    return t.sourceCode;
  }

  function openAllowedSheet(route) {
    if (!route || typeof route !== 'string') return;
    const parts = route.split('/').filter(Boolean);
    if (parts.length === 0) return;
    const tab = parts[0];
    const sub = parts[1] || '';
    const sub2 = parts[2] || '';

    if (tab === 'gamba' && sub === 'faustus') {
      if (typeof BS14 !== 'undefined' && typeof BS14.leave === 'function') {
        BS14.leave({ history: false, clearSaved: true });
      }
      if (typeof switchTab === 'function') switchTab('gamba');
      if (typeof switchGambaSubTab === 'function') switchGambaSubTab('faustus');
      return;
    }

    if (sub && typeof BS14 !== 'undefined' && typeof BS14.has === 'function' && BS14.has(tab, sub)) {
      if (typeof switchTab === 'function') {
        switchTab(tab, undefined, { v14: sub, focusV14: true, force: true });
      } else if (typeof BS14.select === 'function') {
        BS14.select(tab, sub, { history: true, focus: true });
      }
      return;
    }

    if (tab === 'leagues' && sub && typeof openLeagueCard === 'function') {
      if (typeof BS14 !== 'undefined' && typeof BS14.leave === 'function') {
        BS14.leave({ history: false, clearSaved: true });
      }
      if (typeof switchTab === 'function') switchTab('leagues');
      openLeagueCard(sub, sub2 || undefined);
      return;
    }

    if (typeof BS14 !== 'undefined' && typeof BS14.leave === 'function') {
      BS14.leave({ history: false, clearSaved: true });
    }
    if (typeof switchTab === 'function') switchTab(tab);
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;

    // Header bar: reuse #v1405Title + badges + search + refresh.
    let titleEl = byId('v1405Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1405Title';
      titleEl.setAttribute('tabindex', '-1');
    }
    setStyle(titleEl, { margin: '0' });

    const hdrBar = document.createElement('div');
    hdrBar.className = 'v14-tools';
    setStyle(hdrBar, { justifyContent: 'space-between', marginBottom: '10px' });

    const titleGroup = document.createElement('div');
    titleGroup.className = 'v14-tools';

    const countBadge = document.createElement('span');
    countBadge.id = 'v1405Count';
    countBadge.className = 'badge';
    countBadge.textContent = '0';

    const roBadge = document.createElement('span');
    roBadge.id = 'v1405ReadOnly';
    roBadge.className = 'badge';

    const verBadge = document.createElement('span');
    verBadge.id = 'v1405Version';
    verBadge.className = 'badge mono';
    verBadge.textContent = 'v0';

    titleGroup.append(titleEl, countBadge, roBadge, verBadge);

    const searchGroup = document.createElement('div');
    searchGroup.className = 'v14-tools';

    const searchLabel = document.createElement('label');
    searchLabel.id = 'v1405SearchLbl';
    searchLabel.setAttribute('for', 'v1405Query');

    const queryInput = document.createElement('input');
    queryInput.id = 'v1405Query';
    queryInput.type = 'search';
    queryInput.maxLength = 80;
    queryInput.setAttribute('autocomplete', 'off');

    const refreshBtn = document.createElement('button');
    refreshBtn.id = 'v1405Refresh';
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';

    searchGroup.append(searchLabel, queryInput, refreshBtn);
    hdrBar.append(titleGroup, searchGroup);

    // Filter row: category + editable-only + summary.
    const filterRow = document.createElement('div');
    filterRow.className = 'v14-row';
    setStyle(filterRow, { marginBottom: '10px' });

    const catWrap = document.createElement('label');
    const catLbl = document.createElement('span');
    catLbl.id = 'v1405Main';
    const groupSelect = document.createElement('select');
    groupSelect.id = 'v1405Group';
    for (const [val, optId] of [
      ['all', 'v1405OptAll'],
      ['combat', 'v1405OptCombat'],
      ['league', 'v1405OptLeague'],
      ['other', 'v1405OptOther'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = optId;
      groupSelect.append(opt);
    }
    catWrap.append(catLbl, groupSelect);

    const editWrap = document.createElement('label');
    const editTitle = document.createElement('span');
    editTitle.id = 'v1405Second';
    const editBoxWrap = document.createElement('div');
    editBoxWrap.className = 'v14-tools';
    const editChk = document.createElement('input');
    editChk.id = 'v1405Editable';
    editChk.type = 'checkbox';
    editChk.className = 'bs-toggle';
    editChk.setAttribute('aria-labelledby', 'v1405Second');
    editBoxWrap.append(editChk);
    editWrap.append(editTitle, editBoxWrap);

    const summaryWrap = document.createElement('div');
    setStyle(summaryWrap, { display: 'flex', alignItems: 'flex-end' });
    const summaryText = document.createElement('span');
    summaryText.id = 'v1405Summary';
    summaryText.className = 'muted';
    summaryText.setAttribute('role', 'status');
    summaryText.setAttribute('aria-live', 'polite');
    summaryWrap.append(summaryText);

    filterRow.append(catWrap, editWrap, summaryWrap);

    // Collapsible source legend (<details> closed by default).
    const legend = document.createElement('details');
    legend.id = 'v1405Legend';
    setStyle(legend, { marginBottom: '10px' });
    const legendSummary = document.createElement('summary');
    legendSummary.id = 'v1405More';
    setStyle(legendSummary, { cursor: 'pointer' });
    const legendList = document.createElement('ul');
    legendList.id = 'v1405LegendList';
    setStyle(legendList, { margin: '8px 0 0 18px' });
    for (const itemId of ['v1405LegCode', 'v1405LegTable', 'v1405LegStudio', 'v1405LegExternal', 'v1405LegNote']) {
      const li = document.createElement('li');
      li.id = itemId;
      legendList.append(li);
    }
    legend.append(legendSummary, legendList);

    // Load error banner with single retry button.
    const errBox = document.createElement('div');
    errBox.id = 'v1405LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    setStyle(errBox, { marginBottom: '10px' });
    errBox.hidden = true;
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    setStyle(errRow, { justifyContent: 'space-between' });
    const errText = document.createElement('span');
    errText.id = 'v1405LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1405Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errText, retryBtn);
    errBox.append(errRow);

    // Scrollable read-only results table.
    const region = document.createElement('div');
    region.id = 'v1405Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const [thId] of [
      ['v1405ThIndex'],
      ['v1405ThLabel'],
      ['v1405ThGroup'],
      ['v1405ThSource'],
      ['v1405Rule'],
      ['v1405ThAction'],
    ]) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);

    const tbody = document.createElement('tbody');
    tbody.id = 'v1405Rows';
    table.append(thead, tbody);
    region.append(table);

    // Pagination bar.
    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    setStyle(pager, { marginTop: '10px' });
    const prevBtn = document.createElement('button');
    prevBtn.id = 'v1405Prev';
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.disabled = true;

    const pageInfo = document.createElement('output');
    pageInfo.id = 'v1405PageInfo';
    pageInfo.setAttribute('aria-live', 'polite');
    pageInfo.textContent = '1 / 1';

    const nextBtn = document.createElement('button');
    nextBtn.id = 'v1405Next';
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.disabled = true;

    pager.append(prevBtn, pageInfo, nextBtn);

    root.replaceChildren(hdrBar, filterRow, legend, errBox, region, pager);

    // Wire events strictly once.
    queryInput.oninput = () => {
      state.q = String(queryInput.value || '').trim().slice(0, 80);
      state.page = 1;
      if (searchTimer) clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        searchTimer = null;
        fetchPage();
      }, 160);
    };
    queryInput.onkeydown = e => {
      if (e.key === 'Enter') {
        e.preventDefault();
        if (searchTimer) { clearTimeout(searchTimer); searchTimer = null; }
        state.q = String(queryInput.value || '').trim().slice(0, 80);
        state.page = 1;
        fetchPage();
      }
    };
    groupSelect.onchange = () => {
      state.group = String(groupSelect.value || 'all');
      state.page = 1;
      fetchPage();
    };
    editChk.onchange = () => {
      state.editable = !!editChk.checked;
      state.page = 1;
      fetchPage();
    };
    refreshBtn.onclick = () => fetchPage();
    retryBtn.onclick = () => fetchPage();
    prevBtn.onclick = () => {
      if (state.page > 1) {
        state.page--;
        fetchPage();
      }
    };
    nextBtn.onclick = () => {
      const totalPages = Math.max(1, Math.ceil(state.total / PAGE_SIZE));
      if (state.page < totalPages) {
        state.page++;
        fetchPage();
      }
    };

    applyLocalization();
  }

  function applyLocalization() {
    const t = ft();
    const setTxt = (id, text) => {
      const el = byId(id);
      if (el) el.textContent = text;
    };
    setTxt('v1405Btn', t.btn);
    setTxt('v1405Title', t.title);
    setTxt('v1405Main', t.main);
    setTxt('v1405Second', t.second);
    setTxt('v1405More', t.more);
    setTxt('v1405Rule', t.rule);
    setTxt('v1405ReadOnly', t.readOnlyBadge);
    setTxt('v1405SearchLbl', t.search);
    setTxt('v1405Refresh', t.refresh);
    setTxt('v1405Retry', t.retry);
    setTxt('v1405Prev', t.previous);
    setTxt('v1405Next', t.next);
    setTxt('v1405OptAll', t.groupAll);
    setTxt('v1405OptCombat', t.groupCombat);
    setTxt('v1405OptLeague', t.groupLeague);
    setTxt('v1405OptOther', t.groupOther);
    setTxt('v1405LegCode', t.legendCode);
    setTxt('v1405LegTable', t.legendTable);
    setTxt('v1405LegStudio', t.legendStudio);
    setTxt('v1405LegExternal', t.legendExternal);
    setTxt('v1405LegNote', t.legendAdminNote);
    setTxt('v1405ThIndex', t.thIndex);
    setTxt('v1405ThLabel', t.thLabel);
    setTxt('v1405ThGroup', t.thGroup);
    setTxt('v1405ThSource', t.thSource);
    setTxt('v1405ThAction', t.thAction);
    setTxt('v1405LoadErrText', t.errLoad);

    const qEl = byId('v1405Query');
    if (qEl) qEl.setAttribute('placeholder', t.searchPlaceholder);
    const region = byId('v1405Region');
    if (region) region.setAttribute('aria-label', t.tableRegion);

    renderRows();
  }

  function renderRows() {
    const t = ft();
    const tbody = byId('v1405Rows');
    const countEl = byId('v1405Count');
    const verEl = byId('v1405Version');
    const sumEl = byId('v1405Summary');
    const errEl = byId('v1405LoadErr');
    const prevEl = byId('v1405Prev');
    const nextEl = byId('v1405Next');
    const pageEl = byId('v1405PageInfo');

    if (errEl) errEl.hidden = !loadFailed;
    if (countEl) countEl.textContent = String(state.totalCatalog || state.total || 0);
    if (verEl) verEl.textContent = 'v' + String(state.version || 0);

    const totalPages = Math.max(1, Math.ceil((state.total || 0) / PAGE_SIZE));
    const curPage = Math.min(Math.max(1, state.page), totalPages);
    state.page = curPage;

    if (sumEl) {
      sumEl.textContent = loading
        ? t.loading
        : t.summaryText(state.total, state.totalCatalog || state.total, state.version);
    }
    if (pageEl) pageEl.textContent = t.pageText(curPage, totalPages);
    if (prevEl) prevEl.disabled = loading || curPage <= 1;
    if (nextEl) nextEl.disabled = loading || curPage >= totalPages;

    if (!tbody) return;
    tbody.replaceChildren();

    if (loading && state.rows.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 6;
      td.className = 'muted';
      td.textContent = t.loading;
      tr.append(td);
      tbody.append(tr);
      return;
    }

    if (!Array.isArray(state.rows) || state.rows.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 6;
      td.className = 'muted';
      td.textContent = t.noResults;
      tr.append(td);
      tbody.append(tr);
      return;
    }

    for (const row of state.rows) {
      const tr = document.createElement('tr');

      const tdIdx = document.createElement('td');
      tdIdx.className = 'mono';
      tdIdx.textContent = String(row.index ?? '');

      const tdLabel = document.createElement('td');
      tdLabel.textContent = String(row.label ?? '');

      const tdGroup = document.createElement('td');
      tdGroup.textContent = groupLabel(row.group);

      const tdSource = document.createElement('td');
      const srcBadge = document.createElement('span');
      srcBadge.className = 'badge' + (row.source === 'studio' ? ' ok' : '');
      srcBadge.textContent = sourceLabel(row.source);
      tdSource.append(srcBadge);
      if (row.conflict) {
        const confBadge = document.createElement('span');
        confBadge.className = 'badge warn';
        setStyle(confBadge, { marginLeft: '4px' });
        confBadge.textContent = t.conflictBadge;
        tdSource.append(confBadge);
      }

      const tdRule = document.createElement('td');
      const stateSpan = document.createElement('span');
      stateSpan.className = 'badge' + (row.active ? ' ok' : '');
      stateSpan.textContent = row.active ? t.stateActive : t.stateOriginal;

      const ruleCode = document.createElement('code');
      ruleCode.className = 'mono';
      setStyle(ruleCode, { marginLeft: '6px', marginRight: '6px' });
      const rawText = typeof row.text === 'string' ? row.text.trim() : '';
      ruleCode.textContent = rawText.length > 0 ? rawText : t.stateOriginal;

      const verSpan = document.createElement('span');
      verSpan.className = 'muted mono';
      verSpan.textContent = 'v' + String(row.version ?? state.version ?? 0);

      tdRule.append(stateSpan, ruleCode, verSpan);

      const tdAct = document.createElement('td');
      if (row.editable && row.sheetRoute) {
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'btn-sm';
        btn.setAttribute('data-v1405-sheet', String(row.sheetRoute));
        btn.textContent = row.sheetLabel ? `${t.openSheet}: ${row.sheetLabel}` : t.openSheet;
        btn.onclick = () => openAllowedSheet(row.sheetRoute);
        tdAct.append(btn);
      } else {
        const ro = document.createElement('span');
        ro.className = 'muted';
        ro.textContent = t.noSheet;
        tdAct.append(ro);
      }

      tr.append(tdIdx, tdLabel, tdGroup, tdSource, tdRule, tdAct);
      tbody.append(tr);
    }
  }

  async function fetchPage(explicitSignal) {
    if (typeof BS14 === 'undefined' || typeof BS14.getSection !== 'function') return false;
    const isCurrent = loadReq.begin();
    const signal = explicitSignal
      || (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted
        ? studioSignal
        : (typeof bsView === 'function' ? bsView('v1405', false) : undefined));

    loading = true;
    loadFailed = false;
    renderRows();

    const res = await BS14.getSection(SLUG, {
      query: {
        q: state.q,
        page: String(state.page),
        group: state.group,
        editable: state.editable ? '1' : '0',
        lang: curLang(),
      },
      signal,
      isCurrent,
    });

    if (!isCurrent()) return false;
    loading = false;

    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      loadFailed = true;
      renderRows();
      return false;
    }

    const d = res.data;
    state.page = Number.isInteger(Number(d.page)) && Number(d.page) >= 1 ? Number(d.page) : 1;
    state.total = Number.isInteger(Number(d.total)) && Number(d.total) >= 0 ? Number(d.total) : 0;
    state.totalCatalog = Number.isInteger(Number(d.totalCatalog)) && Number(d.totalCatalog) >= 0
      ? Number(d.totalCatalog)
      : Math.max(state.totalCatalog, state.total);
    state.version = Number.isInteger(Number(d.version)) && Number(d.version) >= 0 ? Number(d.version) : 0;
    state.rows = Array.isArray(d.rows) ? d.rows : [];
    loadFailed = false;
    renderRows();
    return true;
  }

  function mount(root) {
    buildDom(root);
  }

  function enter(root, signal) {
    active = true;
    buildDom(root);
    applyLocalization();
    fetchPage(signal);
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
    if (active) fetchPage();
  }

  function leave(_root) {
    active = false;
    if (searchTimer) {
      clearTimeout(searchTimer);
      searchTimer = null;
    }
    loadReq.cancel();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: 'v1405',
      tab: 'difficulty',
      key: 'formulas',
      readOnly: true,
      title: {
        ru: V14_FORMULAS_I18N.ru.title,
        en: V14_FORMULAS_I18N.en.title,
      },
      aliases: 'формулы расчёты песочница formula math sandbox',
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
    refresh: () => fetchPage(),
    getState: () => ({ ...state, rows: [...state.rows], loading, loadFailed, active }),
    openAllowedSheet,
    root: () => rootEl,
  };
})();
