// Balance Studio v1.4 Panel Framework (7075 Admin only; never loaded on guest portal 7076).
// Classic script, zero network calls, zero native dialogs, empty registry by default.
const V14_I18N = {
  ru: {
    more: 'Ещё',
    backToSettings: 'Назад к настройкам',
    close: 'Закрыть',
    enable: 'Включить',
    search: 'Поиск',
    preset: 'Набор',
    preview: 'Примерить',
    allValues: 'Все значения',
    previous: 'Назад',
    next: 'Далее',
    save: 'Сохранить',
    discard: 'Сбросить',
    noResults: 'Ничего не найдено',
    retry: 'Повторить',
    defaultOrigin: '100% = исходное',
    atMost: 'Не больше',
    serverWide: 'Весь сервер',
    readOnly: 'Только чтение',
    changedOnly: 'Только изменённые',
    defaultPreset: 'Исходный',
    unavailable: 'Недоступно',
    sectionSettings: 'Настройки раздела',
    menuLabel: 'Дополнительные разделы',
    rules: 'Правила',
    activeChanges: 'Действующие изменения',
    noChanges: 'Без изменений',
    refresh: 'Обновить',
    stateAndRules: 'Состояние и публичные правила',
    conflictReload: 'Настройки изменились в другой вкладке. Обновите раздел и повторите сохранение.',
    versionMissing: 'Сначала загрузите раздел, чтобы получить актуальную версию.',
    invalidSlug: 'Недопустимый раздел.',
  },
  en: {
    more: 'More',
    backToSettings: 'Back to settings',
    close: 'Close',
    enable: 'Enable',
    search: 'Search',
    preset: 'Preset',
    preview: 'Preview',
    allValues: 'All values',
    previous: 'Previous',
    next: 'Next',
    save: 'Save',
    discard: 'Discard',
    noResults: 'No results',
    retry: 'Retry',
    defaultOrigin: '100% = original',
    atMost: 'At most',
    serverWide: 'Server-wide',
    readOnly: 'Read only',
    changedOnly: 'Changed only',
    defaultPreset: 'Default',
    unavailable: 'Unavailable',
    sectionSettings: 'Section settings',
    menuLabel: 'Additional sections',
    rules: 'Rules',
    activeChanges: 'Active changes',
    noChanges: 'No changes',
    refresh: 'Refresh',
    stateAndRules: 'State and public rules',
    conflictReload: 'Settings changed elsewhere. Refresh this section and try again.',
    versionMissing: 'Load the section first to get the current version.',
    invalidSlug: 'Invalid section.',
  }
};

const BS14 = (() => {
  // BS14 serves non-hub tabs only. League tickets extend LEAGUE_HUB_REGISTRY + bsSync (#panelLeagues);
  // QoL tickets live inside #panelQol (#qolQuickAnchors).
  const ALLOWED_TABS = new Set([
    'gems', 'uniques', 'idols', 'loot', 'gamba', 'crafting', 'difficulty', 'access', 'campaign'
  ]);
  const CAMPAIGN_RESERVED_KEYS = new Set([
    'qol', 'campaign', 'fastcampaign', 'skipcampaign', 'acts', 'paragon', 'skip', 'limits', 'deposit'
  ]);
  const SUBTABS_KEY = 'bs_admin_subtabs';

  const byId = new Map();       // 'v14NN' -> entry
  const byRoute = new Map();    // 'tab/key' -> entry
  const byTab = new Map();      // 'tab' -> entry[]
  const byBtnId = new Map();    // 'v14NNBtn' -> entry
  const barsByTab = new Map();  // 'tab' -> { bar, menu, summary, list, backBtn }
  const versionsBySlug = new Map(); // 'slug' -> number
  const SLUG_RE = /^[a-z0-9][a-z0-9_-]{0,47}$/;

  let active = null;
  let globalListenersWired = false;

  function currentLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function t(key) {
    const dict = V14_I18N[currentLang()] || V14_I18N.ru;
    return dict[key] ?? V14_I18N.ru[key] ?? '';
  }

  function escapeCss(val) {
    if (typeof CSS !== 'undefined' && typeof CSS.escape === 'function') return CSS.escape(val);
    return String(val).replace(/[^a-zA-Z0-9_-]/g, '\\$&');
  }

  function getTabSection(tab) {
    if (typeof document === 'undefined' || !document.querySelector) return null;
    return document.querySelector(`main > section[data-page="${escapeCss(tab)}"]`)
      || document.querySelector(`section[data-page="${escapeCss(tab)}"]`);
  }

  function wireGlobalListeners() {
    if (globalListenersWired || typeof document === 'undefined' || typeof document.addEventListener !== 'function') return;
    globalListenersWired = true;
    document.addEventListener('click', e => {
      for (const refs of barsByTab.values()) {
        if (refs.menu?.open && !refs.menu.contains?.(e.target)) {
          refs.menu.open = false;
        }
      }
    });
    document.addEventListener('keydown', e => {
      if (e.key !== 'Escape') return;
      for (const refs of barsByTab.values()) {
        if (refs.menu?.open) {
          e.preventDefault();
          refs.menu.open = false;
          try { refs.summary?.focus?.({ preventScroll: true }); } catch {}
          break;
        }
      }
    });
  }

  function ensureBar(tab) {
    const section = getTabSection(tab);
    if (!section) return null;
    const existing = barsByTab.get(tab);
    if (existing && existing.bar?.parentElement === section) return existing;

    wireGlobalListeners();
    const curLang = currentLang();
    const dict = V14_I18N[curLang] || V14_I18N.ru;

    let bar = section.querySelector?.(`[data-v14-bar="${escapeCss(tab)}"]`) || null;
    let menu, summary, list, backBtn;
    if (!bar) {
      bar = document.createElement('div');
      bar.className = 'v14-tools';
      bar.setAttribute('data-v14-bar', tab);

      menu = document.createElement('details');
      menu.setAttribute('data-v14-menu', tab);
      menu.setAttribute('aria-label', dict.menuLabel);

      summary = document.createElement('summary');
      summary.className = 'btn-sm';
      summary.textContent = dict.more;

      list = document.createElement('div');
      list.setAttribute('data-v14-list', tab);

      menu.append(summary, list);

      backBtn = document.createElement('button');
      backBtn.type = 'button';
      backBtn.className = 'btn-sm';
      backBtn.setAttribute('data-v14-back', tab);
      backBtn.hidden = true;
      backBtn.textContent = dict.backToSettings;

      bar.append(menu, backBtn);
      if (typeof section.prepend === 'function') {
        section.prepend(bar);
      } else if (typeof section.insertBefore === 'function') {
        section.insertBefore(bar, section.firstChild || null);
      } else {
        section.append(bar);
      }
    } else {
      menu = bar.querySelector?.('[data-v14-menu]');
      summary = menu?.querySelector?.('summary');
      list = menu?.querySelector?.('[data-v14-list]');
      backBtn = bar.querySelector?.('[data-v14-back]');
    }

    if (backBtn && !backBtn._v14Wired) {
      backBtn._v14Wired = true;
      backBtn.onclick = () => {
        if (menu) menu.open = false;
        if (typeof switchTab === 'function') {
          switchTab(tab, undefined, { force: true });
        } else {
          leave({ history: true, clearSaved: true });
        }
      };
    }

    const refs = { bar, menu, summary, list, backBtn };
    barsByTab.set(tab, refs);
    return refs;
  }

  function ensureEntryDom(entry) {
    const section = getTabSection(entry.tab);
    if (!section) return false;
    const refs = ensureBar(entry.tab);
    if (!refs) return false;

    const curLang = currentLang();
    const titleText = entry.title[curLang] || entry.title.ru;
    const btnId = entry.id + 'Btn';
    const titleId = entry.id + 'Title';

    // Reuse static button if present in section (avoid duplicate IDs / duplicate menu buttons).
    let btn = entry.btnEl
      || (typeof document.getElementById === 'function' ? document.getElementById(btnId) : null)
      || section.querySelector?.('#' + escapeCss(btnId))
      || null;
    if (!btn) {
      btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'btn-sm';
      btn.id = btnId;
    }
    btn.type = 'button';
    if (!btn.classList?.contains('btn-sm')) btn.classList?.add('btn-sm');
    btn.setAttribute('data-v14-btn', entry.id);
    btn.hidden = false;
    btn.textContent = titleText;
    if (btn.parentElement !== refs.list) {
      refs.list.append(btn);
    }
    if (!btn._v14Wired) {
      btn._v14Wired = true;
      btn.onclick = () => {
        if (refs.menu) refs.menu.open = false;
        if (typeof switchTab === 'function') {
          switchTab(entry.tab, entry.view || undefined, { v14: entry.key, focusV14: true, force: true });
        } else {
          select(entry.tab, entry.key, { history: true, focus: true });
        }
      };
    }
    entry.btnEl = btn;

    // Reuse static panel div if present in section, otherwise append at end of section.
    let root = entry.root
      || (typeof document.getElementById === 'function' ? document.getElementById(entry.id) : null)
      || section.querySelector?.('#' + escapeCss(entry.id))
      || null;
    if (!root) {
      root = document.createElement('div');
      root.id = entry.id;
      root.className = 'v14-card';
      root.hidden = true;
      section.append(root);
    } else if (root.parentElement !== section) {
      section.append(root);
    }
    if (!root.classList?.contains('v14-card')) root.classList?.add('v14-card');
    root.setAttribute('data-v14-panel', entry.id);
    root.setAttribute('aria-labelledby', titleId);
    if (active !== entry) root.hidden = true;

    let titleEl = entry.titleEl
      || (typeof document.getElementById === 'function' ? document.getElementById(titleId) : null)
      || root.querySelector?.('#' + escapeCss(titleId))
      || null;
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = titleId;
      titleEl.setAttribute('tabindex', '-1');
      if (typeof root.prepend === 'function') root.prepend(titleEl);
      else root.append(titleEl);
    } else if (!titleEl.hasAttribute?.('tabindex')) {
      titleEl.setAttribute('tabindex', '-1');
    }
    titleEl.textContent = titleText;

    entry.root = root;
    entry.titleEl = titleEl;
    return true;
  }

  function localizeBar(tab) {
    const refs = barsByTab.get(tab);
    if (!refs) return;
    const dict = V14_I18N[currentLang()] || V14_I18N.ru;
    if (refs.summary) refs.summary.textContent = dict.more;
    if (refs.menu) refs.menu.setAttribute('aria-label', dict.menuLabel);
    if (refs.backBtn) refs.backBtn.textContent = dict.backToSettings;
  }

  function localizeEntry(entry) {
    const curLang = currentLang();
    const titleText = entry.title[curLang] || entry.title.ru;
    if (entry.btnEl) entry.btnEl.textContent = titleText;
    if (entry.titleEl) entry.titleEl.textContent = titleText;
    if (entry.mounted && entry.root) {
      if (typeof entry.localize === 'function') entry.localize(entry.root, curLang);
      else if (typeof entry.paint === 'function') entry.paint(entry.root, curLang);
    }
  }

  function normalizeDescriptor(descriptor) {
    if (!descriptor || typeof descriptor !== 'object') return null;
    const tab = String(descriptor.tab || '').trim().toLowerCase();
    if (!ALLOWED_TABS.has(tab)) return null;

    const key = String(descriptor.key || '').trim().toLowerCase();
    if (!/^[a-z0-9][a-z0-9_-]*$/.test(key)) return null;
    if (tab === 'campaign' && CAMPAIGN_RESERVED_KEYS.has(key)) return null;

    let nn = '';
    let id = '';
    if (descriptor.id != null) {
      const m = String(descriptor.id).trim().match(/^v14(\d{2})$/);
      if (!m) return null;
      nn = m[1];
      id = 'v14' + nn;
    }
    if (descriptor.nn != null) {
      const rawNn = String(descriptor.nn).trim();
      if (!/^\d{2}$/.test(rawNn)) return null;
      if (nn && nn !== rawNn) return null;
      nn = rawNn;
      id = 'v14' + nn;
    }
    if (!id || !nn) return null;

    const rawTitle = descriptor.title || descriptor.labels;
    if (!rawTitle || typeof rawTitle !== 'object') return null;
    const ru = typeof rawTitle.ru === 'string' ? rawTitle.ru.trim() : '';
    const en = typeof rawTitle.en === 'string' ? rawTitle.en.trim() : '';
    if (!ru || !en) return null;

    const rawDesc = descriptor.desc && typeof descriptor.desc === 'object' ? descriptor.desc : null;
    const desc = {
      ru: (rawDesc && typeof rawDesc.ru === 'string' && rawDesc.ru.trim()) ? rawDesc.ru.trim() : V14_I18N.ru.sectionSettings,
      en: (rawDesc && typeof rawDesc.en === 'string' && rawDesc.en.trim()) ? rawDesc.en.trim() : V14_I18N.en.sectionSettings,
    };

    const view = typeof descriptor.view === 'string' ? descriptor.view.trim().toLowerCase() : '';
    const aliases = typeof descriptor.aliases === 'string' ? descriptor.aliases.trim() : '';

    return {
      id,
      nn,
      tab,
      key,
      view,
      readOnly: Boolean(descriptor.readOnly),
      title: { ru, en },
      desc,
      aliases,
      mount: typeof descriptor.mount === 'function' ? descriptor.mount : null,
      enter: typeof descriptor.enter === 'function' ? descriptor.enter : null,
      localize: typeof descriptor.localize === 'function' ? descriptor.localize : null,
      leave: typeof descriptor.leave === 'function' ? descriptor.leave : null,
      load: typeof descriptor.load === 'function' ? descriptor.load : null,
      paint: typeof descriptor.paint === 'function' ? descriptor.paint : null,
      collect: typeof descriptor.collect === 'function' ? descriptor.collect : null,
      savePart: typeof descriptor.savePart === 'function' ? descriptor.savePart : null,
      mounted: false,
      root: null,
      titleEl: null,
      btnEl: null,
    };
  }

  function register(descriptor) {
    const entry = normalizeDescriptor(descriptor);
    if (!entry) return false;
    const routeKey = `${entry.tab}/${entry.key}`;
    if (byId.has(entry.id) || byRoute.has(routeKey)) return false;

    byId.set(entry.id, entry);
    byRoute.set(routeKey, entry);
    byBtnId.set(entry.id + 'Btn', entry);
    if (!byTab.has(entry.tab)) byTab.set(entry.tab, []);
    byTab.get(entry.tab).push(entry);

    ensureEntryDom(entry);
    return true;
  }

  function get(tab, key) {
    if (!tab || !key) return null;
    return byRoute.get(`${String(tab).trim().toLowerCase()}/${String(key).trim().toLowerCase()}`) || null;
  }

  function has(tab, key) {
    return get(tab, key) !== null;
  }

  function enterEntry(entry, signal, options = {}) {
    if (!entry) return false;
    ensureEntryDom(entry);
    if (!entry.mounted) {
      entry.mounted = true;
      if (typeof entry.mount === 'function') entry.mount(entry.root);
    }
    localizeBar(entry.tab);
    localizeEntry(entry);
    const sig = signal || (typeof bsView === 'function' ? bsView(entry.id, true) : undefined);
    if (typeof entry.enter === 'function') entry.enter(entry.root, sig);
    else if (typeof entry.load === 'function') entry.load(entry.root, sig);
    if (options.focus && entry.titleEl && typeof entry.titleEl.focus === 'function') {
      try { entry.titleEl.focus({ preventScroll: true }); } catch {}
    }
    return true;
  }

  function leaveInternal(options = {}) {
    if (!active) return false;
    const prev = active;
    if (typeof prev.leave === 'function') prev.leave(prev.root);
    if (prev.root) prev.root.hidden = true;

    const section = getTabSection(prev.tab);
    if (section?.children) {
      for (const child of [...section.children]) {
        child.removeAttribute?.('data-v14-covered');
      }
    }
    const refs = barsByTab.get(prev.tab);
    if (refs) {
      if (refs.backBtn) refs.backBtn.hidden = true;
      if (refs.menu) refs.menu.open = false;
    }
    if (prev.btnEl) {
      prev.btnEl.removeAttribute?.('aria-current');
      prev.btnEl.classList?.remove('active');
    }

    active = null;

    if (options.clearSaved !== false && typeof bsStorage !== 'undefined' && typeof bsStorage.setSubtab === 'function') {
      bsStorage.setSubtab(SUBTABS_KEY, 'v14:' + prev.tab, '');
    }
    if (options.history === true) {
      if (typeof syncAdminUrl === 'function') {
        if (typeof adminRouteActivated === 'undefined' || adminRouteActivated) syncAdminUrl(false);
      } else if (typeof bsStorage !== 'undefined' && typeof bsStorage.writeUrlHash === 'function') {
        bsStorage.writeUrlHash(prev.tab, false);
      }
    }
    if (options.notifyNav !== false && typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(prev.tab);
    }
    return true;
  }

  function select(tab, key, options = {}) {
    const entry = get(tab, key);
    if (!entry) return false;
    ensureEntryDom(entry);

    if (active && active !== entry) {
      leaveInternal({ clearSaved: false, history: false, notifyNav: false });
    }

    const section = getTabSection(entry.tab);
    if (section?.children) {
      for (const child of [...section.children]) {
        if (child.hasAttribute?.('data-v14-bar') || child.hasAttribute?.('data-v14-panel')) continue;
        child.setAttribute?.('data-v14-covered', '1');
      }
    }

    for (const sibling of byTab.get(entry.tab) || []) {
      const isTarget = sibling === entry;
      if (sibling.root) sibling.root.hidden = !isTarget;
      if (sibling.btnEl) {
        if (isTarget) sibling.btnEl.setAttribute?.('aria-current', 'page');
        else sibling.btnEl.removeAttribute?.('aria-current');
        sibling.btnEl.classList?.toggle('active', isTarget);
      }
    }

    const refs = barsByTab.get(entry.tab);
    if (refs) {
      if (refs.backBtn) refs.backBtn.hidden = false;
      if (refs.menu) refs.menu.open = false;
    }

    active = entry;

    if (options.persist !== false && typeof bsStorage !== 'undefined' && typeof bsStorage.setSubtab === 'function') {
      bsStorage.setSubtab(SUBTABS_KEY, 'v14:' + entry.tab, entry.key);
    }
    if (options.history !== false) {
      if (typeof syncAdminUrl === 'function') {
        if (typeof adminRouteActivated === 'undefined' || adminRouteActivated) syncAdminUrl(false);
      } else if (typeof bsStorage !== 'undefined' && typeof bsStorage.writeUrlHash === 'function') {
        bsStorage.writeUrlHash(`${entry.tab}/${entry.key}`, false);
      }
    }

    localizeBar(entry.tab);
    if (options.skipEnter !== true) {
      enterEntry(entry, options.signal, { focus: !!options.focus });
      if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') {
        studioNav.syncUnsavedBar();
      }
    }
    return true;
  }

  function enter(id, signal, options = {}) {
    return enterEntry(byId.get(id) || null, signal, options);
  }

  function leave(options = {}) {
    return leaveInternal(options);
  }

  function current() {
    return active ? active.id : null;
  }

  function currentEntry() {
    return active;
  }

  function localize() {
    for (const [tab, list] of byTab.entries()) {
      ensureBar(tab);
      localizeBar(tab);
      for (const entry of list) {
        ensureEntryDom(entry);
        localizeEntry(entry);
      }
    }
  }

  function isValidSlug(slug) {
    return typeof slug === 'string' && SLUG_RE.test(slug);
  }

  function versionOf(slug) {
    return versionsBySlug.has(slug) ? versionsBySlug.get(slug) : null;
  }

  function setVersion(slug, version) {
    const n = Number(version);
    if (!isValidSlug(slug) || !Number.isInteger(n) || n < 0) return false;
    versionsBySlug.set(slug, n);
    return true;
  }

  function clearVersion(slug) {
    if (!slug) versionsBySlug.clear();
    else versionsBySlug.delete(slug);
  }

  async function getSection(slug, opts = {}) {
    if (!isValidSlug(slug)) {
      return { ok: false, status: 400, code: 'invalid', message: t('invalidSlug') };
    }
    if (typeof apiRequest !== 'function') {
      return { ok: false, status: 0, code: 'unavailable', message: t('unavailable') };
    }
    let url = '/api/v14/' + encodeURIComponent(slug);
    if (opts.query && typeof opts.query === 'object') {
      const qs = new URLSearchParams();
      for (const [k, v] of Object.entries(opts.query)) {
        if (v !== undefined && v !== null && String(v) !== '') qs.set(k, String(v));
      }
      const qStr = qs.toString();
      if (qStr) url += '?' + qStr;
    }
    const reqOpts = opts.signal ? { signal: opts.signal } : undefined;
    const res = await apiRequest(url, reqOpts, opts.isCurrent);
    if (res && res.ok && res.data && Number.isInteger(Number(res.data.version)) && Number(res.data.version) >= 0) {
      versionsBySlug.set(slug, Number(res.data.version));
    }
    return res || { ok: false, status: 0 };
  }

  async function saveSection(slug, config, opts = {}) {
    if (!isValidSlug(slug)) {
      return { ok: false, status: 400, code: 'invalid', message: t('invalidSlug') };
    }
    if (typeof apiRequest !== 'function') {
      return { ok: false, status: 0, code: 'unavailable', message: t('unavailable') };
    }
    const version = opts.version !== undefined ? Number(opts.version) : versionsBySlug.get(slug);
    if (!Number.isInteger(version) || version < 0) {
      return { ok: false, status: 400, code: 'invalid', message: t('versionMissing') };
    }
    const headers = { 'Content-Type': 'application/json' };
    if (opts.skipRevision === true) headers['X-BS-Skip-Revision'] = '1';
    // Never bind POST requests to a view AbortSignal; saves must finish cleanly across tab switches.
    const res = await apiRequest('/api/v14/' + encodeURIComponent(slug), {
      method: 'POST',
      headers,
      body: JSON.stringify({ version, config }),
    });
    if (res && res.ok && res.data && Number.isInteger(Number(res.data.version)) && Number(res.data.version) >= 0) {
      versionsBySlug.set(slug, Number(res.data.version));
    } else if (res && !res.ok && (res.status === 409 || res.code === 'conflict')) {
      return {
        ...res,
        code: 'conflict',
        conflict: true,
        message: res.message || t('conflictReload'),
      };
    }
    return res || { ok: false, status: 0 };
  }

  function registerSyncDomain(slug, adapter) {
    if (!isValidSlug(slug) || !adapter || typeof adapter !== 'object') return null;
    if (typeof bsSync === 'undefined' || typeof bsSync.register !== 'function') return null;
    return bsSync.register('v14.' + slug, adapter);
  }

  return {
    register,
    select,
    current,
    localize,
    leave,
    enter,
    has,
    get,
    byId: id => byId.get(id) || null,
    byButtonId: btnId => byBtnId.get(btnId) || null,
    currentEntry,
    forTab: tab => [...(byTab.get(String(tab || '').toLowerCase()) || [])],
    list: () => [...byId.values()],
    isValidSlug,
    versionOf,
    setVersion,
    clearVersion,
    getSection,
    saveSection,
    registerSyncDomain,
    t,
    i18n: V14_I18N,
  };
})();

if (typeof window !== 'undefined') window.BS14 = BS14;
