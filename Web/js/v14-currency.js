// Balance Studio V14-32 Currency permissions (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest().
const V14_CURRENCY_I18N = {
  ru: {
    btn: 'Правила применения валют',
    title: 'Правила применения валют',
    main: 'Влияние',
    second: 'Искажённая валюта',
    more: 'Осквернение',
    on: 'Включить',
    sixLink: 'Защитить 6-линк',
    sixLinkHint: 'Блокирует изменение гнёзд, связей и осквернение предметов с группой из 6 связанных гнёзд (6 отдельных гнёзд и 4+2 не блокируются).',
    sixLinkSupported: 'Поддерживается ядром',
    sixLinkUnsupported: 'Защита недоступна',
    imprintName: 'Вечная сфера',
    imprintUnavailable: 'Слепок недоступен',
    imprintHint: 'Справочная строка: создание и восстановление слепка предмета не реализованы на сервере.',
    preview: 'Примерить',
    refresh: 'Обновить',
    retry: 'Повторить',
    search: 'Поиск',
    searchPh: 'Фильтр групп или валют…',
    changedOnly: 'Только изменённые',
    noResults: 'Ничего не найдено',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без ограничений',
    availOk: 'Штатная поддержка',
    availNo: 'Недоступно',
    blockedOn: 'Запрещено',
    blockedOff: 'Разрешено',
    denyLabel: 'Запретить',
    membersLabel: n => `Состав (${n})`,
    loading: 'Загрузка правил применения валют…',
    errLoad: 'Не удалось загрузить правила применения валют.',
    errSave: 'Не удалось сохранить правила применения валют.',
    errConflict: 'Настройки изменились в другой вкладке. Обновите раздел и повторите сохранение.',
    toastSaved: 'Правила применения валют сохранены.',
    previewTitle: 'Предпросмотр ограничений',
    previewOff: 'Раздел выключен: все поддерживаемые валюты работают штатно.',
    previewNone: 'Раздел включён, но запретов и защиты 6-линка нет.',
    previewBlocked: list => `Запрещённые группы: ${list}`,
    previewSixOn: 'Защита 6-линка: включена',
    previewSixOff: 'Защита 6-линка: выключена',
    scopeNote: 'Отказ срабатывает одинаково в предпросмотре Замка Хинекоры и при реальном применении: валюта не тратится, предмет не меняется.',
    emptyCoreGroup: 'Справочный список групп загружается с сервера.',
    groupLabels: {
      eldritch: 'Влияние',
      conflict: 'Конфликт',
      dominance: 'Господство',
      fracture: 'Раскол',
      mist: 'Отражающий туман',
      tainted: 'Искажённая валюта',
      volatile: 'Нестабильная сфера',
      vaalFlask: 'Флаконы',
      vaalMap: 'Карты',
    },
    groupDescs: {
      eldritch: 'Четыре иххора, четыре угля и три сферы Элдрича',
      conflict: 'Сфера конфликта для собственных свойств Элдрича',
      dominance: 'Сфера господства для свойств влияния',
      fracture: 'Сфера раскола для закрепления случайного свойства',
      mist: 'Создаёт две отражённые копии без перехвата успеха',
      tainted: 'Валюта для осквернённых предметов',
      volatile: 'Нестабильная сфера Ваал для уникальной экипировки',
      vaalFlask: 'Применение обычной Сферы Ваал к флаконам',
      vaalMap: 'Применение обычной Сферы Ваал к картам',
    },
  },
  en: {
    btn: 'Currency permissions',
    title: 'Currency permissions',
    main: 'Eldritch',
    second: 'Tainted currency',
    more: 'Corruption',
    on: 'Enable',
    sixLink: 'Protect six-link',
    sixLinkHint: 'Blocks socket, link and corruption currency on items with a group of 6 linked sockets (6 unlinked sockets and 4+2 are allowed).',
    sixLinkSupported: 'Supported by server',
    sixLinkUnsupported: 'Protection unavailable',
    imprintName: 'Eternal Orb',
    imprintUnavailable: 'Imprint unavailable',
    imprintHint: 'Reference row: creating and restoring item imprints is not implemented on the server.',
    preview: 'Preview',
    refresh: 'Refresh',
    retry: 'Retry',
    search: 'Search',
    searchPh: 'Filter groups or currencies…',
    changedOnly: 'Changed only',
    noResults: 'No results',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules',
    availOk: 'Supported natively',
    availNo: 'Unavailable',
    blockedOn: 'Blocked',
    blockedOff: 'Allowed',
    denyLabel: 'Block',
    membersLabel: n => `Members (${n})`,
    loading: 'Loading currency permissions…',
    errLoad: 'Could not load currency permissions.',
    errSave: 'Could not save currency permissions.',
    errConflict: 'Settings changed elsewhere. Refresh this section and try again.',
    toastSaved: 'Currency permissions saved.',
    previewTitle: 'Active rule preview',
    previewOff: 'Section disabled: all supported currencies follow default rules.',
    previewNone: 'Section enabled, but no groups or six-link protection are selected.',
    previewBlocked: list => `Blocked groups: ${list}`,
    previewSixOn: 'Six-link protection: enabled',
    previewSixOff: 'Six-link protection: disabled',
    scopeNote: 'Refusals match between Hinekora\'s Lock preview and real application: no currency is spent and targets stay unchanged.',
    emptyCoreGroup: 'Reference group list loads from the server.',
    groupLabels: {
      eldritch: 'Eldritch',
      conflict: 'Conflict',
      dominance: 'Dominance',
      fracture: 'Fracture',
      mist: 'Reflecting Mist',
      tainted: 'Tainted currency',
      volatile: 'Volatile Vaal Orb',
      vaalFlask: 'Flasks',
      vaalMap: 'Maps',
    },
    groupDescs: {
      eldritch: 'Four Ichors, four Embers and three Eldritch orbs',
      conflict: 'Orb of Conflict for Eldritch implicits',
      dominance: 'Orb of Dominance for influenced modifiers',
      fracture: 'Fracturing Orb to fracture a random modifier',
      mist: 'Creates two reflected copies without intercepting success',
      tainted: 'Currency for corrupted items',
      volatile: 'Volatile Vaal Orb for unique equipment',
      vaalFlask: 'Regular Vaal Orb applied to flasks',
      vaalMap: 'Regular Vaal Orb applied to maps',
    },
  }
};

const v14Currency = (() => {
  const VIEW_KEY = 'v1432';
  const SLUG = 'currency';
  const GROUP_ORDER = ['eldritch', 'conflict', 'dominance', 'fracture', 'mist', 'tainted', 'volatile', 'vaalFlask', 'vaalMap'];

  let mounted = false;
  let loaded = false;
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let reqGen = 0;
  let saving = false;
  let loadFailed = false;
  let previewOpen = false;
  let filterQuery = '';
  let changedOnly = false;
  let meta = null;

  let draft = makeDefaultDraft();
  let last = makeDefaultDraft();
  let navWired = false;
  const ui = {};

  function makeDefaultDraft() {
    const obj = { enabled: false, protectSixLink: false };
    for (const g of GROUP_ORDER) obj['deny:' + g] = false;
    return obj;
  }

  function cloneDraft(src) {
    return Object.assign(makeDefaultDraft(), src || {});
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function L() {
    return V14_CURRENCY_I18N[curLang()] || V14_CURRENCY_I18N.ru;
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

  function isDirty() {
    for (const k of Object.keys(draft)) {
      if (Boolean(draft[k]) !== Boolean(last[k])) return true;
    }
    return false;
  }

  function applyConfigToFlat(cfg) {
    const next = makeDefaultDraft();
    if (cfg && typeof cfg === 'object') {
      next.enabled = Boolean(cfg.enabled);
      next.protectSixLink = Boolean(cfg.protectSixLink);
      if (Array.isArray(cfg.deny)) {
        for (const g of cfg.deny) {
          if (GROUP_ORDER.includes(g)) next['deny:' + g] = true;
        }
      }
    }
    return next;
  }

  function buildPayloadFromDraft() {
    const deny = [];
    for (const g of GROUP_ORDER) {
      if (draft['deny:' + g]) deny.push(g);
    }
    return {
      enabled: Boolean(draft.enabled),
      deny,
      protectSixLink: Boolean(draft.protectSixLink),
    };
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navWired = true;
    studioNav.register(VIEW_KEY, {
      async save() {
        await saveChanges();
      },
      async discard() {
        draft = cloneDraft(last);
        paint();
        if (typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
      }
    });
  }

  function notifyDraftChanged() {
    paintStatusAndPreview();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
  }

  function getGroupRows() {
    const apiRows = Array.isArray(meta?.rows) ? meta.rows : [];
    const byKey = new Map();
    for (const r of apiRows) {
      if (r && r.group) byKey.set(r.group, r);
    }
    return GROUP_ORDER.map(key => {
      const api = byKey.get(key);
      return api || {
        group: key,
        category: key === 'tainted' ? 'second' : (key === 'volatile' || key === 'vaalFlask' || key === 'vaalMap') ? 'more' : 'main',
        label: key,
        description: '',
        available: false,
        blocked: false,
        itemCount: 0,
        availableCount: 0,
        members: [],
      };
    });
  }

  function labelForGroup(row) {
    const d = L();
    if (d.groupLabels && row?.group && d.groupLabels[row.group]) return d.groupLabels[row.group];
    return row?.label || row?.group || '';
  }

  function descForGroup(row) {
    const d = L();
    if (d.groupDescs && row?.group && d.groupDescs[row.group]) return d.groupDescs[row.group];
    return '';
  }

  function matchesFilter(row) {
    if (changedOnly && !draft['deny:' + row.group]) return false;
    if (!filterQuery) return true;
    const q = filterQuery.toLowerCase();
    const lbl = labelForGroup(row).toLowerCase();
    const desc = String(row.description || '').toLowerCase();
    if (lbl.includes(q) || desc.includes(q) || String(row.group).toLowerCase().includes(q)) return true;
    if (Array.isArray(row.members)) {
      for (const m of row.members) {
        if (String(m?.name || '').toLowerCase().includes(q)) return true;
      }
    }
    return false;
  }

  function buildGroupCard(row) {
    const d = L();
    const wrap = document.createElement('div');
    wrap.className = 'v14-card';
    wrap.setAttribute('data-v1432-group', row.group);

    const head = document.createElement('div');
    head.className = 'v14-tools';

    const title = document.createElement('strong');
    title.textContent = labelForGroup(row);

    const availBadge = document.createElement('span');
    availBadge.className = 'badge';
    availBadge.textContent = row.available ? d.availOk : d.availNo;

    const lbl = document.createElement('label');
    lbl.style.display = 'inline-flex';
    lbl.style.alignItems = 'center';
    lbl.style.gap = '6px';
    const cb = document.createElement('input');
    cb.type = 'checkbox';
    cb.className = 'bs-toggle';
    cb.id = 'v1432Deny_' + row.group;
    cb.checked = Boolean(draft['deny:' + row.group]);
    cb.disabled = saving;
    cb.onchange = () => {
      draft['deny:' + row.group] = cb.checked;
      notifyDraftChanged();
      stateBadge.textContent = cb.checked ? d.blockedOn : d.blockedOff;
    };
    const cbTxt = document.createElement('span');
    cbTxt.textContent = d.denyLabel;
    lbl.append(cb, cbTxt);

    const stateBadge = document.createElement('span');
    stateBadge.className = 'badge';
    stateBadge.textContent = cb.checked ? d.blockedOn : d.blockedOff;

    head.append(title, availBadge, stateBadge, lbl);
    wrap.append(head);

    const descText = descForGroup(row);
    if (descText) {
      const descP = document.createElement('div');
      descP.className = 'field-hint';
      descP.textContent = descText;
      wrap.append(descP);
    }

    const members = Array.isArray(row.members) ? row.members : [];
    if (members.length > 0) {
      const det = document.createElement('details');
      det.style.marginTop = '6px';
      const sum = document.createElement('summary');
      sum.textContent = d.membersLabel(members.length);
      sum.style.cursor = 'pointer';
      const list = document.createElement('ul');
      list.style.margin = '6px 0 0 18px';
      list.style.padding = '0';
      for (const m of members) {
        const li = document.createElement('li');
        li.textContent = `${m.name || ''} · ${m.available ? d.availOk : d.availNo}`;
        list.append(li);
      }
      det.append(sum, list);
      wrap.append(det);
    }

    return wrap;
  }

  function paintStatusAndPreview() {
    const d = L();
    if (ui.onCb) {
      ui.onCb.checked = Boolean(draft.enabled);
      ui.onCb.disabled = saving;
    }
    if (ui.sixCb) {
      ui.sixCb.checked = Boolean(draft.protectSixLink);
      ui.sixCb.disabled = saving;
    }
    if (ui.statusBadge) {
      const hasAnyRule = draft.protectSixLink || GROUP_ORDER.some(g => draft['deny:' + g]);
      ui.statusBadge.textContent = !draft.enabled ? d.statusOff : hasAnyRule ? d.statusOn : d.statusIdle;
    }
    if (ui.previewBox) {
      ui.previewBox.hidden = !previewOpen;
      if (previewOpen) {
        const lines = [];
        if (!draft.enabled) {
          lines.push(d.previewOff);
        } else {
          const rows = getGroupRows();
          const blockedNames = rows.filter(r => draft['deny:' + r.group]).map(labelForGroup);
          if (blockedNames.length === 0 && !draft.protectSixLink) {
            lines.push(d.previewNone);
          } else {
            if (blockedNames.length > 0) lines.push(d.previewBlocked(blockedNames.join(', ')));
            lines.push(draft.protectSixLink ? d.previewSixOn : d.previewSixOff);
          }
        }
        const nodes = lines.map(txt => {
          const p = document.createElement('div');
          p.textContent = txt;
          return p;
        });
        ui.previewList.replaceChildren(...nodes);
      }
    }
  }

  function paint() {
    const d = L();
    if (!ui.root) return;
    if (ui.titleEl) ui.titleEl.textContent = d.title;
    if (ui.onLbl) ui.onLbl.textContent = d.on;
    if (ui.tryBtn) ui.tryBtn.textContent = d.preview;
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.scopeNote) ui.scopeNote.textContent = d.scopeNote;
    if (ui.searchLbl) ui.searchLbl.textContent = d.search;
    if (ui.searchIn) ui.searchIn.placeholder = d.searchPh;
    if (ui.changedLbl) ui.changedLbl.textContent = d.changedOnly;
    if (ui.mainHead) ui.mainHead.textContent = d.main;
    if (ui.secondHead) ui.secondHead.textContent = d.second;
    if (ui.moreSummary) ui.moreSummary.textContent = d.more;
    if (ui.sixLbl) ui.sixLbl.textContent = d.sixLink;
    if (ui.sixHint) ui.sixHint.textContent = d.sixLinkHint;
    if (ui.sixBadge) ui.sixBadge.textContent = meta?.sixLinkSupported === false ? d.sixLinkUnsupported : d.sixLinkSupported;
    if (ui.imprintName) ui.imprintName.textContent = d.imprintName;
    if (ui.imprintBadge) ui.imprintBadge.textContent = d.imprintUnavailable;
    if (ui.imprintHint) ui.imprintHint.textContent = d.imprintHint;
    if (ui.errBox) {
      ui.errBox.hidden = !loadFailed;
      if (loadFailed) {
        const msg = document.createElement('span');
        msg.textContent = d.errLoad;
        const retry = document.createElement('button');
        retry.type = 'button';
        retry.className = 'btn-sm';
        retry.id = 'v1432RetryBtn';
        retry.textContent = d.retry;
        retry.onclick = () => loadData();
        ui.errBox.replaceChildren(msg, retry);
      }
    }

    const rows = getGroupRows().filter(matchesFilter);
    const mainRows = rows.filter(r => r.category === 'main');
    const secondRows = rows.filter(r => r.category === 'second');
    const moreRows = rows.filter(r => r.category === 'more');

    if (ui.mainBody) {
      ui.mainBody.replaceChildren(...(mainRows.length ? mainRows.map(buildGroupCard) : [emptyNode(d.noResults)]));
    }
    if (ui.secondBody) {
      ui.secondBody.replaceChildren(...(secondRows.length ? secondRows.map(buildGroupCard) : [emptyNode(d.noResults)]));
    }
    if (ui.moreBody) {
      ui.moreBody.replaceChildren(...(moreRows.length ? moreRows.map(buildGroupCard) : [emptyNode(d.noResults)]));
    }

    paintStatusAndPreview();
  }

  function emptyNode(text) {
    const div = document.createElement('div');
    div.className = 'field-hint';
    div.textContent = text;
    return div;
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
    meta = res.data.meta || null;
    const serverFlat = applyConfigToFlat(res.data.config);
    last = cloneDraft(serverFlat);
    if (!loaded || (!preserveDraft && !isDirty())) {
      draft = cloneDraft(serverFlat);
      loaded = true;
      if (typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
        studioNav.baseline(VIEW_KEY, () => cloneDraft(draft));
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
    saving = true;
    paintStatusAndPreview();
    try {
      const payload = buildPayloadFromDraft();
      const res = await BS14.saveSection(SLUG, payload);
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const msg = res?.conflict ? d.errConflict : (res?.message || d.errSave);
        if (typeof bsToast === 'function') bsToast(msg, 'err');
        return;
      }
      meta = res.data.meta || meta;
      const accepted = applyConfigToFlat(res.data.config || payload);
      last = cloneDraft(accepted);
      draft = cloneDraft(accepted);
      if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
        studioNav.patchBaseline(VIEW_KEY, accepted);
      }
      if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') {
        studioNav.syncUnsavedBar();
      }
      if (typeof bsToast === 'function') bsToast(d.toastSaved, 'ok');
      paint();
    } finally {
      saving = false;
      paintStatusAndPreview();
    }
  }

  function mount(root) {
    if (mounted) return;
    mounted = true;
    ui.root = root;
    wireNav();

    let titleEl = root.querySelector('#v1432Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1432Title';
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
    onCb.id = 'v1432On';
    onCb.checked = false;
    onCb.onchange = () => { draft.enabled = onCb.checked; notifyDraftChanged(); };
    const onLbl = document.createElement('span');
    onLbl.id = 'v1432OnLbl';
    onWrap.append(onCb, onLbl);

    const statusBadge = document.createElement('span');
    statusBadge.className = 'badge';
    statusBadge.id = 'v1432Status';
    statusBadge.setAttribute('role', 'status');

    const tryBtn = document.createElement('button');
    tryBtn.type = 'button';
    tryBtn.className = 'btn-sm';
    tryBtn.id = 'v1432TryBtn';
    tryBtn.onclick = () => { previewOpen = !previewOpen; paintStatusAndPreview(); };

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1432RefreshBtn';
    refreshBtn.onclick = () => loadData(true);

    topTools.append(onWrap, statusBadge, tryBtn, refreshBtn);

    const scopeNote = document.createElement('p');
    scopeNote.className = 'studio-explainer';
    scopeNote.id = 'v1432ScopeNote';

    const errBox = document.createElement('div');
    errBox.className = 'v14-tools warn-banner';
    errBox.id = 'v1432ErrBox';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;

    const filterRow = document.createElement('div');
    filterRow.className = 'v14-tools';
    filterRow.style.marginTop = '8px';

    const searchLbl = document.createElement('label');
    searchLbl.setAttribute('for', 'v1432Search');
    const searchIn = document.createElement('input');
    searchIn.type = 'search';
    searchIn.id = 'v1432Search';
    searchIn.maxLength = 80;
    searchIn.oninput = () => {
      filterQuery = String(searchIn.value || '').trim();
      paint();
    };

    const changedWrap = document.createElement('label');
    changedWrap.style.display = 'inline-flex';
    changedWrap.style.alignItems = 'center';
    changedWrap.style.gap = '6px';
    const changedCb = document.createElement('input');
    changedCb.type = 'checkbox';
    changedCb.id = 'v1432ChangedOnly';
    changedCb.onchange = () => { changedOnly = changedCb.checked; paint(); };
    const changedLbl = document.createElement('span');
    changedWrap.append(changedCb, changedLbl);

    filterRow.append(searchLbl, searchIn, changedWrap);

    const mainHead = document.createElement('h3');
    mainHead.id = 'v1432Main';
    mainHead.style.margin = '12px 0 6px';
    const mainBody = document.createElement('div');
    mainBody.id = 'v1432MainBody';
    mainBody.className = 'v14-row';

    const secondHead = document.createElement('h3');
    secondHead.id = 'v1432Second';
    secondHead.style.margin = '12px 0 6px';
    const secondBody = document.createElement('div');
    secondBody.id = 'v1432SecondBody';

    const moreDet = document.createElement('details');
    moreDet.id = 'v1432MoreDet';
    moreDet.style.marginTop = '12px';
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1432More';
    moreSummary.style.cursor = 'pointer';
    moreSummary.style.fontWeight = '600';
    const moreBody = document.createElement('div');
    moreBody.id = 'v1432MoreBody';
    moreBody.className = 'v14-row';
    moreBody.style.marginTop = '8px';
    moreDet.append(moreSummary, moreBody);

    const sixRow = document.createElement('div');
    sixRow.className = 'v14-card';
    sixRow.style.marginTop = '12px';
    const sixTools = document.createElement('div');
    sixTools.className = 'v14-tools';
    const sixWrap = document.createElement('label');
    sixWrap.style.display = 'inline-flex';
    sixWrap.style.alignItems = 'center';
    sixWrap.style.gap = '6px';
    const sixCb = document.createElement('input');
    sixCb.type = 'checkbox';
    sixCb.className = 'bs-toggle';
    sixCb.id = 'v1432Six';
    sixCb.onchange = () => { draft.protectSixLink = sixCb.checked; notifyDraftChanged(); };
    const sixLbl = document.createElement('span');
    sixWrap.append(sixCb, sixLbl);
    const sixBadge = document.createElement('span');
    sixBadge.className = 'badge';
    sixTools.append(sixWrap, sixBadge);
    const sixHint = document.createElement('div');
    sixHint.className = 'field-hint';
    sixRow.append(sixTools, sixHint);

    const imprintRow = document.createElement('div');
    imprintRow.className = 'v14-card';
    imprintRow.style.marginTop = '12px';
    const imprintTools = document.createElement('div');
    imprintTools.className = 'v14-tools';
    const imprintName = document.createElement('strong');
    const imprintBadge = document.createElement('span');
    imprintBadge.className = 'badge';
    imprintBadge.id = 'v1432Imprint';
    imprintTools.append(imprintName, imprintBadge);
    const imprintHint = document.createElement('div');
    imprintHint.className = 'field-hint';
    imprintRow.append(imprintTools, imprintHint);

    const previewBox = document.createElement('div');
    previewBox.className = 'v14-card studio-notice';
    previewBox.id = 'v1432PreviewBox';
    previewBox.setAttribute('role', 'status');
    previewBox.style.marginTop = '12px';
    previewBox.hidden = true;
    const previewList = document.createElement('div');
    previewBox.append(previewList);

    root.append(topTools, scopeNote, errBox, filterRow, mainHead, mainBody, secondHead, secondBody, moreDet, sixRow, imprintRow, previewBox);

    ui.onCb = onCb;
    ui.onLbl = onLbl;
    ui.statusBadge = statusBadge;
    ui.tryBtn = tryBtn;
    ui.refreshBtn = refreshBtn;
    ui.scopeNote = scopeNote;
    ui.errBox = errBox;
    ui.searchLbl = searchLbl;
    ui.searchIn = searchIn;
    ui.changedLbl = changedLbl;
    ui.mainHead = mainHead;
    ui.mainBody = mainBody;
    ui.secondHead = secondHead;
    ui.secondBody = secondBody;
    ui.moreSummary = moreSummary;
    ui.moreBody = moreBody;
    ui.sixCb = sixCb;
    ui.sixLbl = sixLbl;
    ui.sixBadge = sixBadge;
    ui.sixHint = sixHint;
    ui.imprintName = imprintName;
    ui.imprintBadge = imprintBadge;
    ui.imprintHint = imprintHint;
    ui.previewBox = previewBox;
    ui.previewList = previewList;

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
    if (active && loaded) loadData(true);
  }

  function leave() {
    active = false;
    cancelLocalRequest();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'crafting',
      key: 'currency',
      title: { ru: V14_CURRENCY_I18N.ru.btn, en: V14_CURRENCY_I18N.en.btn },
      desc: { ru: 'Ограничение групп валют и защита 6-линка', en: 'Currency group permissions and six-link protection' },
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    getState: () => ({ loaded, active, dirty: isDirty(), draft: cloneDraft(draft), meta }),
    isDirty,
    discard: () => {
      draft = cloneDraft(last);
      paint();
      if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    },
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Currency = v14Currency;
