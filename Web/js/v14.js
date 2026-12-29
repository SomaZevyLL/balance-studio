// Balance Studio v1.4 Panel Framework (7075 Admin only; never loaded on guest portal 7076).
// Classic script, zero network calls, zero native dialogs, empty registry by default.
const V14_I18N = {
  ru: {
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
    unavailable: 'Недоступно',
    sectionSettings: 'Настройки раздела',
    conflictReload: 'Настройки изменились в другой вкладке. Обновите раздел и повторите сохранение.',
    versionMissing: 'Сначала загрузите раздел, чтобы получить актуальную версию.',
    invalidSlug: 'Недопустимый раздел.',
  },
  en: {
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
    unavailable: 'Unavailable',
    sectionSettings: 'Section settings',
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
  const versionsBySlug = new Map(); // 'slug' -> number
  const SLUG_RE = /^[a-z0-9][a-z0-9_-]{0,47}$/;

  let active = null;

  function currentLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function t(key) {
    const dict = V14_I18N[currentLang()] || V14_I18N.ru;
    return dict[key] ?? V14_I18N.ru[key] ?? '';
  }

  function ensureEntryDom(entry) {
    if (entry.root) return true;
    const root = document.getElementById(entry.id);
    if (!root) return false;
    entry.root = root;
    entry.btnEl = document.getElementById(entry.id + 'Btn');
    entry.titleEl = document.getElementById(entry.id + 'Title');
    root.setAttribute('data-v14-panel', entry.id);
    root.setAttribute('role', 'tabpanel');
    root.hidden = true;
    localizeEntry(entry);
    return true;
  }

  function localizeEntry(entry) {
    const curLang = currentLang();
    const titleText = entry.title[curLang] || entry.title.ru;
    if (entry.titleEl) entry.titleEl.textContent = titleText;
    if (entry.mounted && entry.root) {
      if (typeof entry.localize === 'function') entry.localize(entry.root, curLang);
      else if (typeof entry.paint === 'function') entry.paint(entry.root, curLang);
    }
    labelEntry(entry, curLang);
  }

  function labelEntry(entry, curLang) {
    if (entry.btnEl) {
      const labels = typeof studioRoutes !== 'undefined' && studioRoutes.labels[entry.tab + '/' + entry.key];
      const text = labels ? labels[curLang === 'en' ? 1 : 0] : entry.title[curLang];
      const lblSpan = entry.btnEl.querySelector?.('.gamba-sub-lbl, .tab-label');
      if (lblSpan) lblSpan.textContent = text;
      else if (typeof setTabButtonText === 'function') setTabButtonText(entry.btnEl, text);
      else entry.btnEl.textContent = text;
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
      // Preserve docked Level-3 navigation bars before a panel's mount() calls root.replaceChildren().
      const parkedNavs = entry.root.querySelectorAll ? [...entry.root.querySelectorAll('nav[data-branch]')] : [];
      const parkTarget = parkedNavs.length
        ? entry.root.closest?.('section[data-page]')?.querySelector?.('.route-nav')
        : null;
      if (parkTarget) {
        for (const nav of parkedNavs) parkTarget.appendChild(nav);
      }
      if (typeof entry.mount === 'function') entry.mount(entry.root);
      if (parkedNavs.length && typeof window !== 'undefined' && typeof window.syncLevel3Nav === 'function') {
        window.syncLevel3Nav();
      }
    }
    localizeEntry(entry);
    const sig = signal || (typeof bsView === 'function' ? bsView(entry.id, true) : undefined);
    if (typeof entry.enter === 'function') entry.enter(entry.root, sig);
    else if (typeof entry.load === 'function') entry.load(entry.root, sig);
    labelEntry(entry, currentLang());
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
        bsStorage.writeUrlHash(studioRoutes.canonical(prev.tab), false);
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

    if (entry.root) entry.root.hidden = false;
    if (entry.btnEl) {
      const siblings = entry.btnEl.parentElement?.querySelectorAll?.('[data-route], .view-btn') || [];
      for (const sib of siblings) {
        if (sib !== entry.btnEl) {
          sib.classList?.remove('active');
          sib.setAttribute?.('aria-selected', 'false');
        }
      }
      entry.btnEl.classList.add('active');
      entry.btnEl.setAttribute?.('aria-selected', 'true');
    }
    active = entry;

    if (options.persist !== false && typeof bsStorage !== 'undefined' && typeof bsStorage.setSubtab === 'function') {
      bsStorage.setSubtab(SUBTABS_KEY, 'v14:' + entry.tab, entry.key);
    }
    if (options.history !== false) {
      if (typeof syncAdminUrl === 'function') {
        if (typeof adminRouteActivated === 'undefined' || adminRouteActivated) syncAdminUrl(false);
      } else if (typeof bsStorage !== 'undefined' && typeof bsStorage.writeUrlHash === 'function') {
        bsStorage.writeUrlHash(studioRoutes.canonical(entry.tab + "/" + entry.key), false);
      }
    }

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
    for (const entry of byId.values()) localizeEntry(entry);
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
