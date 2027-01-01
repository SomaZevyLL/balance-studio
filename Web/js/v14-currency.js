// Balance Studio V14-32 Currency permissions (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_CURRENCY_I18N = {
  ru: {
    btn: 'Правила применения валют',
    title: 'Правила применения валют',
    desc: 'Группы допуска редких валют и защита шести связей. Отказы совпадают с предпросмотром Замка Хинекоры.',
    main: 'Влияние и редкие сферы',
    second: 'Искажённая валюта',
    more: 'Осквернение',
    on: 'Включить',
    coinTitle: 'Монеты навыков',
    coinToggle: 'Повторный ролл без новой порчи',
    coinHint: 'Первый и повторный ролл сохраняют порчу камня как есть. За одну монету вы получите другую совместимую поддержку выбранного цвета.',
    coinCursor: 'Возьмите активный камень на курсор. Оплата из инвентаря или доступной вкладки личного сундука. Проверка предвидения бесплатна.',
    coinLevel: 'Минимальный уровень камня',
    coinConflict: 'Загружен qolcheats. Встроенный ролл приостановлен.',
    coinInactive: 'Для применения включите правила валюты и сохраните изменения.',
    sixCardTitle: 'Защита шести связей',
    sixCardDesc: 'Отличает полную связку из 6 гнёзд от 6 отдельных гнёзд или раскладки 4+2.',
    sixLink: 'Защитить 6 связанных гнёзд (6-линк)',
    sixLinkHint: 'Блокирует изменение гнёзд, связей и осквернение предметов с одной связкой из 6 гнёзд. Предметы с 6 несвязанными гнёздами (или 4+2) не блокируются.',
    sixContrastLinked: '6 связанных гнёзд — защищено',
    sixContrastUnlinked: '6 гнёзд без полной связи / 4+2 — разрешено',
    sixLinkSupported: 'Поддерживается ядром',
    sixLinkUnsupported: 'Защита недоступна',
    imprintName: 'Вечная сфера',
    imprintUnavailable: 'Слепок недоступен',
    imprintHint: 'Справочная строка (показывается только по поиску): создание и восстановление слепка предмета не реализованы на сервере.',
    refresh: 'Обновить',
    retry: 'Повторить',
    search: 'Поиск',
    searchPh: 'Группа, валюта или «слепок»…',
    changedOnly: 'Только запрещённые',
    noResults: 'Ничего не найдено',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без ограничений',
    liveTitle: 'Живой итог правил валют',
    liveBase: 'База: все поддерживаемые валюты разрешены, защита 6 связей выключена',
    liveMetricBlocked: 'Запрещённые группы',
    liveMetricSix: 'Защита 6 связей',
    liveMetricLock: 'Замок Хинекоры',
    liveNoneBlocked: 'Нет запретов',
    liveSixOn: 'Включена (только 6 связей)',
    liveSixOff: 'Выключена',
    liveLockSync: 'Совпадает с применением',
    liveDisabledSub: 'Раздел выключен — действуют штатные правила',
    availOk: 'Штатная поддержка',
    availNo: 'Недоступно',
    blockedOn: 'Запрещено',
    blockedOff: 'Разрешено',
    denyLabel: 'Запретить',
    membersCount: n => `${n} шт. ▾`,
    membersCountOpen: n => `${n} шт. ▴`,
    membersToggleAria: (name, n) => `Показать состав группы «${name}» (${n})`,
    loading: 'Загрузка правил применения валют…',
    errLoad: 'Не удалось загрузить правила применения валют.',
    errSave: 'Не удалось сохранить правила применения валют.',
    errConflict: 'Настройки изменились в другой вкладке. Обновите раздел и повторите сохранение.',
    toastSaved: 'Правила применения валют сохранены.',
    scopeNote: 'Отказ срабатывает одинаково в предпросмотре Замка Хинекоры и при реальном применении: валюта не тратится, предмет не меняется.',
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
    desc: 'Allow/block groups for rare crafting currencies and six-link protection. Refusals match Hinekora\'s Lock preview.',
    main: 'Eldritch & rare orbs',
    second: 'Tainted currency',
    more: 'Corruption',
    on: 'Enable',
    coinTitle: 'Skill Coins',
    coinToggle: 'Reroll without new corruption',
    coinHint: 'First rolls and rerolls preserve the gem’s corruption state. One coin grants a different compatible support of the chosen colour.',
    coinCursor: 'Hold an active gem on the cursor. Payment comes from inventory or an accessible personal stash tab. Foresight previews are free.',
    coinLevel: 'Minimum gem level',
    coinConflict: 'qolcheats is loaded. Built-in rolls are suspended.',
    coinInactive: 'Enable currency rules and save to apply this setting.',
    sixCardTitle: 'Six-link protection',
    sixCardDesc: 'Distinguishes a true 6-linked socket group from 6 unlinked sockets or a 4+2 layout.',
    sixLink: 'Protect 6 linked sockets (six-link)',
    sixLinkHint: 'Blocks socket, link and corruption currency on items with one group of 6 linked sockets. Items with 6 unlinked sockets (or 4+2) remain allowed.',
    sixContrastLinked: '6 linked sockets — protected',
    sixContrastUnlinked: '6 unlinked sockets / 4+2 — allowed',
    sixLinkSupported: 'Supported by server',
    sixLinkUnsupported: 'Protection unavailable',
    imprintName: 'Eternal Orb',
    imprintUnavailable: 'Imprint unavailable',
    imprintHint: 'Reference row (shown only when searched): creating and restoring item imprints is not implemented on the server.',
    refresh: 'Refresh',
    retry: 'Retry',
    search: 'Search',
    searchPh: 'Group, currency or "imprint"…',
    changedOnly: 'Blocked only',
    noResults: 'No results',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules',
    liveTitle: 'Live currency rules summary',
    liveBase: 'Base: all supported currencies allowed, six-link protection off',
    liveMetricBlocked: 'Blocked groups',
    liveMetricSix: 'Six-link protection',
    liveMetricLock: 'Hinekora\'s Lock',
    liveNoneBlocked: 'None blocked',
    liveSixOn: 'Enabled (6-link only)',
    liveSixOff: 'Disabled',
    liveLockSync: 'Matches real use',
    liveDisabledSub: 'Section disabled — default rules apply',
    availOk: 'Supported natively',
    availNo: 'Unavailable',
    blockedOn: 'Blocked',
    blockedOff: 'Allowed',
    denyLabel: 'Block',
    membersCount: n => `${n} items ▾`,
    membersCountOpen: n => `${n} items ▴`,
    membersToggleAria: (name, n) => `Toggle members of "${name}" (${n})`,
    loading: 'Loading currency permissions…',
    errLoad: 'Could not load currency permissions.',
    errSave: 'Could not save currency permissions.',
    errConflict: 'Settings changed elsewhere. Refresh this section and try again.',
    toastSaved: 'Currency permissions saved.',
    scopeNote: 'Refusals match between Hinekora\'s Lock preview and real application: no currency is spent and targets stay unchanged.',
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
  let filterQuery = '';
  let changedOnly = false;
  let meta = null;
  const expandedGroups = new Set();

  let draft = makeDefaultDraft();
  let last = makeDefaultDraft();
  let navWired = false;
  const ui = {};

  function makeDefaultDraft() {
    const obj = { enabled: false, protectSixLink: false, enableSkillCoinReroll: false };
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
    if (!loaded) return false;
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
      next.enableSkillCoinReroll = Boolean(cfg.enableSkillCoinReroll);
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
      enableSkillCoinReroll: Boolean(draft.enableSkillCoinReroll),
    };
  }

  function discardDraft() {
    draft = cloneDraft(last);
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

  function notifyDraftChanged() {
    paintStatusAndLive();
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

  function matchesImprintSearch(q) {
    const norm = String(q || '').trim().toLowerCase();
    if (!norm) return false;
    return norm.includes('слепок')
      || norm.includes('слепк')
      || norm.includes('eternal')
      || norm.includes('imprint')
      || norm.includes('вечн');
  }

  function matchesFilter(row) {
    if (changedOnly && !draft['deny:' + row.group]) return false;
    if (!filterQuery) return true;
    const q = filterQuery.toLowerCase();
    const lbl = labelForGroup(row).toLowerCase();
    const desc = (descForGroup(row) + ' ' + String(row.description || '')).toLowerCase();
    if (lbl.includes(q) || desc.includes(q) || String(row.group).toLowerCase().includes(q)) return true;
    if (Array.isArray(row.members)) {
      for (const m of row.members) {
        if (String(m?.name || '').toLowerCase().includes(q)) return true;
      }
    }
    return false;
  }

  function buildGroupItem(row) {
    const d = L();
    const wrap = document.createElement('div');
    const isBlocked = Boolean(draft['deny:' + row.group]);
    wrap.className = 'bsu-param-row' + (isBlocked ? ' is-modified' : '');
    wrap.setAttribute('data-v1432-group', row.group);

    const top = document.createElement('div');
    top.className = 'bsu-param-top';

    const left = document.createElement('div');
    left.className = 'bsu-param-name-group';
    const title = document.createElement('strong');
    title.className = 'bsu-param-lbl';
    title.textContent = labelForGroup(row);

    const availBadge = document.createElement('span');
    availBadge.className = 'bsu-base-pill';
    availBadge.textContent = row.available ? d.availOk : d.availNo;

    const statePill = document.createElement('span');
    statePill.className = 'bsu-state-pill ' + (isBlocked ? 'is-warn' : 'is-neutral');
    statePill.textContent = isBlocked ? d.blockedOn : d.blockedOff;

    left.append(title, availBadge, statePill);

    const right = document.createElement('div');
    right.className = 'bsu-inline-group';

    const members = Array.isArray(row.members) ? row.members : [];
    const isOpen = expandedGroups.has(row.group);
    let membersBox = null;
    if (members.length > 0) {
      const countBtn = document.createElement('button');
      countBtn.type = 'button';
      countBtn.className = 'bsu-count-pill';
      countBtn.setAttribute('aria-expanded', String(isOpen));
      countBtn.setAttribute('aria-label', d.membersToggleAria(labelForGroup(row), members.length));
      countBtn.textContent = isOpen ? d.membersCountOpen(members.length) : d.membersCount(members.length);

      membersBox = document.createElement('div');
      membersBox.className = 'bsu-chip-list';
      membersBox.hidden = !isOpen;
      for (const m of members) {
        const chip = document.createElement('span');
        chip.className = 'bsu-chip';
        chip.textContent = `${m.name || ''} · ${m.available ? d.availOk : d.availNo}`;
        membersBox.append(chip);
      }

      countBtn.onclick = () => {
        const nextOpen = !expandedGroups.has(row.group);
        if (nextOpen) expandedGroups.add(row.group);
        else expandedGroups.delete(row.group);
        countBtn.setAttribute('aria-expanded', String(nextOpen));
        countBtn.textContent = nextOpen ? d.membersCountOpen(members.length) : d.membersCount(members.length);
        membersBox.hidden = !nextOpen;
      };
      right.append(countBtn);
    }

    const lbl = document.createElement('label');
    lbl.className = 'bsu-toggle-pill';
    const cb = document.createElement('input');
    cb.type = 'checkbox';
    cb.className = 'bs-toggle';
    cb.id = 'v1432Deny_' + row.group;
    cb.checked = isBlocked;
    cb.disabled = saving;
    cb.onchange = () => {
      draft['deny:' + row.group] = cb.checked;
      wrap.classList.toggle('is-modified', cb.checked);
      statePill.textContent = cb.checked ? d.blockedOn : d.blockedOff;
      statePill.className = 'bsu-state-pill ' + (cb.checked ? 'is-warn' : 'is-neutral');
      notifyDraftChanged();
    };
    const cbTxt = document.createElement('span');
    cbTxt.textContent = d.denyLabel;
    lbl.append(cb, cbTxt);
    right.append(lbl);

    top.append(left, right);
    wrap.append(top);

    const descText = descForGroup(row);
    if (descText) {
      const descP = document.createElement('small');
      descP.className = 'bsu-param-hint';
      descP.textContent = descText;
      wrap.append(descP);
    }
    if (membersBox) wrap.append(membersBox);

    return wrap;
  }

  function paintStatusAndLive() {
    const d = L();
    const rows = getGroupRows();
    const blockedNames = rows.filter(r => draft['deny:' + r.group]).map(labelForGroup);
    const hasAnyRule = draft.protectSixLink || blockedNames.length > 0 || draft.enableSkillCoinReroll;
    if (ui.coinCard) {
      ui.coinCb.checked = draft.enableSkillCoinReroll;
      ui.coinCb.disabled = saving || !loaded;
      ui.coinCard.setEditCount(draft.enableSkillCoinReroll ? 1 : 0);
      ui.coinState.textContent = meta?.skillCoinConflict ? d.coinConflict
        : draft.enableSkillCoinReroll && !draft.enabled ? d.coinInactive : '';
      ui.coinState.hidden = !ui.coinState.textContent;
    }

    if (ui.hdr) {
      if (ui.hdr.onInput) {
        ui.hdr.onInput.checked = Boolean(draft.enabled);
        ui.hdr.onInput.disabled = saving;
      }
      if (!loaded) ui.hdr.setStatus(d.loading, '');
      else if (!draft.enabled) ui.hdr.setStatus(d.statusOff, '');
      else if (hasAnyRule) ui.hdr.setStatus(d.statusOn, 'ok');
      else ui.hdr.setStatus(d.statusIdle, 'warn');
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: true, saving });
    }

    if (ui.sixCb) {
      ui.sixCb.checked = Boolean(draft.protectSixLink);
      ui.sixCb.disabled = saving;
    }
    if (ui.sixCard) ui.sixCard.setEditCount(draft.protectSixLink ? 1 : 0);

    const mainEdits = rows.filter(r => r.category === 'main' && draft['deny:' + r.group]).length;
    const secondEdits = rows.filter(r => r.category === 'second' && draft['deny:' + r.group]).length;
    if (ui.mainCard) ui.mainCard.setEditCount(mainEdits);
    if (ui.secondCard) ui.secondCard.setEditCount(secondEdits);

    if (ui.live) {
      ui.live.setMetric(
        'blocked',
        blockedNames.length > 0 ? String(blockedNames.length) : d.liveNoneBlocked,
        {
          tone: draft.enabled && blockedNames.length > 0 ? 'warn' : '',
          sub: !draft.enabled ? d.liveDisabledSub : (blockedNames.length > 0 ? blockedNames.join(', ') : ''),
        }
      );
      ui.live.setMetric(
        'six',
        draft.protectSixLink ? d.liveSixOn : d.liveSixOff,
        {
          tone: draft.enabled && draft.protectSixLink ? 'ok' : '',
          sub: draft.protectSixLink ? d.sixContrastUnlinked : '',
        }
      );
      ui.live.setMetric('lock', d.liveLockSync, {
        sub: meta?.sixLinkSupported === false ? d.sixLinkUnsupported : d.sixLinkSupported,
      });
    }
  }

  function paint() {
    const d = L();
    if (!ui.root) return;
    if (ui.hdr) ui.hdr.localize({ title: d.title, desc: d.desc, enable: d.on });
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.live) {
      ui.live.localize({
        title: d.liveTitle,
        baseNote: d.liveBase,
        labels: {
          blocked: d.liveMetricBlocked,
          six: d.liveMetricSix,
          lock: d.liveMetricLock,
        },
      });
    }
    if (ui.scopeNotice) ui.scopeNotice.set(d.scopeNote, true, 'info');
    if (ui.errNotice) {
      ui.errNotice.set(d.errLoad, loadFailed, 'danger');
      if (ui.errNotice.actionBtn) ui.errNotice.actionBtn.textContent = d.retry;
    }

    if (ui.searchLbl) ui.searchLbl.textContent = d.search;
    if (ui.searchIn) ui.searchIn.placeholder = d.searchPh;
    if (ui.changedLbl) ui.changedLbl.textContent = d.changedOnly;

    if (ui.mainCard) ui.mainCard.setHeader(d.main);
    if (ui.secondCard) ui.secondCard.setHeader(d.second);
    if (ui.sixCard) ui.sixCard.setHeader(d.sixCardTitle, d.sixCardDesc);
    if (ui.coinCard) {
      ui.coinCard.setHeader(d.coinTitle, d.coinHint);
      ui.coinLbl.textContent = d.coinToggle;
      ui.coinLevel.textContent = d.coinLevel + ' · ' + (meta?.skillCoinMinLevel ?? 1);
      ui.coinHint.textContent = d.coinCursor;
      ui.coinArt.replaceChildren(...(meta?.skillCoinIcons || []).map(art =>
        window.bsSprites.frame(art, { kind: 'currency', size: 26 })));
    }
    if (ui.moreSummary) ui.moreSummary.textContent = d.more;

    if (ui.sixLbl) ui.sixLbl.textContent = d.sixLink;
    if (ui.sixHint) ui.sixHint.textContent = d.sixLinkHint;
    if (ui.sixBadge) {
      ui.sixBadge.textContent = meta?.sixLinkSupported === false ? d.sixLinkUnsupported : d.sixLinkSupported;
      ui.sixBadge.className = 'badge ' + (meta?.sixLinkSupported === false ? 'warn' : 'ok');
    }
    if (ui.sixContrastLinked) ui.sixContrastLinked.textContent = d.sixContrastLinked;
    if (ui.sixContrastUnlinked) ui.sixContrastUnlinked.textContent = d.sixContrastUnlinked;

    // Eternal Orb stub: hidden by default, shown ONLY when search mentions imprint/Eternal/слепок
    const showImprint = matchesImprintSearch(filterQuery);
    if (ui.imprintName) ui.imprintName.textContent = d.imprintName;
    if (ui.imprintBadge) ui.imprintBadge.textContent = d.imprintUnavailable;
    if (ui.imprintHint) ui.imprintHint.textContent = d.imprintHint;
    if (ui.imprintRow) ui.imprintRow.hidden = !showImprint;

    const rows = getGroupRows().filter(matchesFilter);
    const mainRows = rows.filter(r => r.category === 'main');
    const secondRows = rows.filter(r => r.category === 'second');
    const moreRows = rows.filter(r => r.category === 'more');

    if (ui.mainBody) {
      ui.mainBody.replaceChildren(...(mainRows.length ? mainRows.map(buildGroupItem) : [emptyNode(d.noResults)]));
    }
    if (ui.secondBody) {
      ui.secondBody.replaceChildren(...(secondRows.length ? secondRows.map(buildGroupItem) : [emptyNode(d.noResults)]));
    }
    if (ui.moreBody) {
      ui.moreBody.replaceChildren(...(moreRows.length ? moreRows.map(buildGroupItem) : [emptyNode(d.noResults)]));
    }

    paintStatusAndLive();
  }

  function emptyNode(text) {
    const div = document.createElement('div');
    div.className = 'muted';
    div.textContent = text;
    return div;
  }

  async function loadData(preserveDraft = false) {
    if (!mounted) return;
    const myGen = ++reqGen;
    const sig = makeLocalSignal();
    loadFailed = false;
    if (ui.hdr && !loaded) ui.hdr.setStatus(L().loading, '');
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
    paintStatusAndLive();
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
      paintStatusAndLive();
    }
  }

  function mount(root) {
    if (mounted) return;
    mounted = true;
    ui.root = root;
    wireNav();

    const titleEl = root.querySelector('#v1432Title');
    root.classList.add('bsu-sheet');

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1432RefreshBtn';
    refreshBtn.onclick = () => loadData(true);

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1432',
      titleEl,
      titleId: 'v1432Title',
      statusId: 'v1432Status',
      onId: 'v1432On',
      onLabelId: 'v1432OnLbl',
      extraActions: [refreshBtn],
      onToggle: checked => { draft.enabled = checked; notifyDraftChanged(); },
      onSave: () => saveChanges(),
      onDiscard: () => discardDraft(),
    });

    const live = BSUI.createLiveSummary({
      id: 'v1432LiveSummary',
      cols: 3,
      items: [
        { key: 'blocked' },
        { key: 'six' },
        { key: 'lock' },
      ],
    });

    const errNotice = BSUI.createNotice({
      id: 'v1432ErrBox',
      tone: 'danger',
      role: 'alert',
      hidden: true,
      retryId: 'v1432RetryBtn',
      onAction: () => loadData(true),
    });

    const scopeNotice = BSUI.createNotice({
      id: 'v1432ScopeNote',
      tone: 'info',
    });

    const filterRow = document.createElement('div');
    filterRow.className = 'bsu-inline-bar';

    const searchWrap = document.createElement('label');
    searchWrap.className = 'bsu-inline-group';
    const searchLbl = document.createElement('span');
    searchLbl.setAttribute('for', 'v1432Search');
    const searchIn = document.createElement('input');
    searchIn.type = 'search';
    searchIn.id = 'v1432Search';
    searchIn.maxLength = 80;
    searchIn.oninput = () => {
      filterQuery = String(searchIn.value || '').trim();
      paint();
    };
    searchWrap.append(searchLbl, searchIn);

    const changedWrap = document.createElement('label');
    changedWrap.className = 'bsu-toggle-pill';
    const changedCb = document.createElement('input');
    changedCb.type = 'checkbox';
    changedCb.className = 'bs-toggle';
    changedCb.id = 'v1432ChangedOnly';
    changedCb.onchange = () => { changedOnly = changedCb.checked; paint(); };
    const changedLbl = document.createElement('span');
    changedWrap.append(changedCb, changedLbl);

    filterRow.append(searchWrap, changedWrap);

    const grid = BSUI.createGroupGrid();

    const mainCard = BSUI.createGroupCard({ id: 'v1432MainCard', titleId: 'v1432Main' });
    const mainBody = document.createElement('div');
    mainBody.id = 'v1432MainBody';
    mainBody.className = 'bsu-group-body';
    mainCard.body.append(mainBody);

    const rightStack = document.createElement('div');
    rightStack.className = 'bsu-group-body';

    // Six-link protection card with explicit 6-link vs 6-unlinked contrast
    const sixCard = BSUI.createGroupCard({ id: 'v1432SixCard' });
    const sixTools = document.createElement('div');
    sixTools.className = 'bsu-inline-bar';
    const sixWrap = document.createElement('label');
    sixWrap.className = 'bsu-toggle-pill';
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

    const sixHint = document.createElement('small');
    sixHint.className = 'bsu-param-hint';

    const sixContrast = document.createElement('div');
    sixContrast.className = 'bsu-checklist';
    const c1 = document.createElement('div');
    c1.className = 'bsu-check-item is-ok';
    const sixContrastLinked = document.createElement('span');
    c1.append(sixContrastLinked);
    const c2 = document.createElement('div');
    c2.className = 'bsu-check-item';
    const sixContrastUnlinked = document.createElement('span');
    c2.append(sixContrastUnlinked);
    sixContrast.append(c1, c2);

    sixCard.body.append(sixTools, sixHint, sixContrast);

    const secondCard = BSUI.createGroupCard({ id: 'v1432SecondCard', titleId: 'v1432Second' });
    const secondBody = document.createElement('div');
    secondBody.id = 'v1432SecondBody';
    secondBody.className = 'bsu-group-body';
    secondCard.body.append(secondBody);

    const coinCard = BSUI.createGroupCard({ id: 'v1432SkillCoins' });
    const coinRow = document.createElement('div');
    coinRow.className = 'bsu-inline-bar';
    const coinWrap = document.createElement('label');
    coinWrap.className = 'bsu-toggle-pill';
    const coinCb = document.createElement('input');
    coinCb.type = 'checkbox';
    coinCb.className = 'bs-toggle';
    coinCb.id = 'v1432Reroll';
    coinCb.onchange = () => { draft.enableSkillCoinReroll = coinCb.checked; notifyDraftChanged(); };
    const coinLbl = document.createElement('span');
    const coinArt = document.createElement('span');
    coinArt.className = 'bs-ico-row';
    coinWrap.append(coinCb, coinLbl);
    coinRow.append(coinArt, coinWrap);
    const coinHint = document.createElement('small');
    const coinLevel = document.createElement('small');
    const coinState = document.createElement('small');
    for (const el of [coinHint, coinLevel, coinState]) el.className = 'bsu-param-hint';
    const coinCommand = document.createElement('code');
    coinCommand.className = 'ir-command';
    coinCommand.textContent = '/bs_reroll_imbue [red|green|blue]';
    coinCard.body.append(coinRow, coinLevel, coinHint, coinCommand, coinState);
    rightStack.append(coinCard.el, sixCard.el, secondCard.el);
    grid.append(mainCard.el, rightStack);

    // Corruption collapsible group
    const moreDet = document.createElement('details');
    moreDet.className = 'bsu-details';
    moreDet.id = 'v1432MoreDet';
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1432More';
    const moreBody = document.createElement('div');
    moreBody.id = 'v1432MoreBody';
    moreBody.className = 'bsu-group-body';
    moreDet.append(moreSummary, moreBody);

    // Eternal Orb reference stub — hidden by default until user searches imprint/Eternal/слепок
    const imprintRow = document.createElement('div');
    imprintRow.className = 'bsu-group-card';
    imprintRow.id = 'v1432ImprintRow';
    imprintRow.hidden = true;
    const imprintTools = document.createElement('div');
    imprintTools.className = 'bsu-inline-bar';
    const imprintName = document.createElement('strong');
    const imprintBadge = document.createElement('span');
    imprintBadge.className = 'badge warn';
    imprintBadge.id = 'v1432Imprint';
    imprintTools.append(imprintName, imprintBadge);
    const imprintHint = document.createElement('small');
    imprintHint.className = 'bsu-param-hint';
    imprintRow.append(imprintTools, imprintHint);

    root.replaceChildren(hdr.el, live.el, errNotice.el, scopeNotice.el, filterRow, grid, moreDet, imprintRow);

    Object.assign(ui, {
      hdr, refreshBtn, live, errNotice, scopeNotice,
      searchLbl, searchIn, changedLbl,
      mainCard, mainBody, secondCard, secondBody,
      moreDet, moreSummary, moreBody,
      sixCard, sixCb, sixLbl, sixBadge, sixHint, sixContrastLinked, sixContrastUnlinked,
      coinCard, coinCb, coinLbl, coinHint, coinLevel, coinArt, coinState,
      imprintRow, imprintName, imprintBadge, imprintHint,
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
    discard: discardDraft,
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14Currency = v14Currency;
