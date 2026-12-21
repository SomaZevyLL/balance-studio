// ===== GUEST PORTAL DROP FEED TAB (READ-ONLY, 7076) =====
(function () {
  const DFP_I18N = {
    ru: {
      title: 'Лента редкого дропа',
      sub: 'Редкие уники, босс-дропы, валюта, гадальные карты, скарабеи, 6-линки и Foil в реальном времени.',
      liveBadge: 'Обновление каждые 4 с',
      allCategories: 'Все категории',
      allLeagues: 'Все лиги',
      searchPh: 'Поиск по предмету, базе, персонажу или зоне...',
      refresh: 'Обновить',
      loading: 'Загрузка ленты дропа...',
      loadErr: 'Не удалось загрузить ленту дропа.',
      disabled: 'Лента редкого дропа сейчас выключена на сервере или скрыта для портала.',
      updated: 'Обновлено',
      empty: 'Редких находок пока нет. Они появятся здесь автоматически, когда игрокам выпадут подходящие предметы.',
      emptyFiltered: 'Нет находок по выбранным фильтрам.',
      totalLbl: n => `Показано: ${n}`,
      unidentifiedTag: 'Неопозн.',
      corruptedTag: 'Оскверн.',
      foilTag: 'Foil',
      areaLvlShort: lvl => `ур. ${lvl}`,
      cats: {
        unique: 'Уник',
        boss_unique: 'Босс-уник',
        currency: 'Валюта',
        card: 'Карта',
        scarab: 'Скарабей',
        six_link: '6-линк',
        awakened_foil: 'Awakened / Foil',
      },
    },
    en: {
      title: 'Rare Drop Feed',
      sub: 'Live stream of rare uniques, boss drops, chase currency, divination cards, scarabs, 6-links, and foils.',
      liveBadge: 'Auto-updates every 4s',
      allCategories: 'All categories',
      allLeagues: 'All leagues',
      searchPh: 'Search item, base, character, or area...',
      refresh: 'Refresh',
      loading: 'Loading drop feed...',
      loadErr: 'Failed to load drop feed.',
      disabled: 'Rare drop feed is currently disabled on this server or hidden from the guest portal.',
      updated: 'Updated',
      empty: 'No rare drops yet. Qualifying items will appear here automatically as players find them.',
      emptyFiltered: 'No drops match the active filters.',
      totalLbl: n => `Showing: ${n}`,
      unidentifiedTag: 'Unid',
      corruptedTag: 'Corrupted',
      foilTag: 'Foil',
      areaLvlShort: lvl => `lvl ${lvl}`,
      cats: {
        unique: 'Unique',
        boss_unique: 'Boss Unique',
        currency: 'Currency',
        card: 'Div. Card',
        scarab: 'Scarab',
        six_link: '6-Link',
        awakened_foil: 'Awakened / Foil',
      },
    },
  };

  function iconKindFor(cat) {
    if (cat === 'unique' || cat === 'boss_unique') return 'unique';
    if (cat === 'currency' || cat === 'scarab') return 'currency';
    if (cat === 'awakened_foil') return 'gem';
    return 'item';
  }

  function formatRelativeTime(iso, lang, esc) {
    if (!iso) return '—';
    const ts = Date.parse(iso);
    if (!Number.isFinite(ts)) return esc(iso);
    const diffSec = Math.max(0, Math.floor((Date.now() - ts) / 1000));
    if (diffSec < 60) return lang === 'ru' ? `${diffSec} с назад` : `${diffSec}s ago`;
    const diffMin = Math.floor(diffSec / 60);
    if (diffMin < 60) return lang === 'ru' ? `${diffMin} мин назад` : `${diffMin}m ago`;
    const diffHr = Math.floor(diffMin / 60);
    if (diffHr < 24) return lang === 'ru' ? `${diffHr} ч назад` : `${diffHr}h ago`;
    return new Date(ts).toISOString().slice(0, 16).replace('T', ' ') + ' UTC';
  }

  window.DFP_I18N = DFP_I18N;

  window.mountDropFeedPortal = function mountDropFeedPortal(host, opts) {
    const lang = opts.lang === 'en' ? 'en' : 'ru';
    const d = DFP_I18N[lang];
    const request = opts.request;
    const signal = opts.signal;
    const esc = opts.esc;
    const ico = opts.ico;

    const state = {
      category: '',
      league: '',
      query: '',
      lastVersion: 0,
      enabled: true,
      showOnPortal: true,
      leagues: [],
      entries: [],
      loaded: false,
      error: false,
    };

    const root = document.createElement('div');
    root.className = 'bs-page portal-dropfeed';
    root.innerHTML = `<div class="card df-portal-card">
      <div class="df-head">
        <div>
          <h2 class="df-portal-title">${esc(d.title)}</h2>
          <div class="df-sub">${esc(d.sub)}</div>
        </div>
        <div class="df-head-actions">
          <span class="badge ok df-live-badge" data-dfp-live>${esc(d.liveBadge)}</span>
          <span class="badge" data-dfp-count></span>
          <button type="button" class="btn sm" data-dfp-refresh>${esc(d.refresh)}</button>
        </div>
      </div>
      <div class="df-toolbar">
        <select class="input-sm" data-dfp-cat aria-label="${esc(d.allCategories)}">
          <option value="">${esc(d.allCategories)}</option>
          ${Object.entries(d.cats).map(([k, v]) => `<option value="${esc(k)}">${esc(v)}</option>`).join('')}
        </select>
        <select class="input-sm" data-dfp-league aria-label="${esc(d.allLeagues)}">
          <option value="">${esc(d.allLeagues)}</option>
        </select>
        <input type="search" class="input-sm df-search" data-dfp-search placeholder="${esc(d.searchPh)}">
      </div>
      <div data-dfp-body><div class="portal-empty">${esc(d.loading)}</div></div>
    </div>`;
    host.replaceChildren(root);

    const catSel = root.querySelector('[data-dfp-cat]');
    const lgSel = root.querySelector('[data-dfp-league]');
    const srchInp = root.querySelector('[data-dfp-search]');
    const btnRef = root.querySelector('[data-dfp-refresh]');
    const countEl = root.querySelector('[data-dfp-count]');
    const liveEl = root.querySelector('[data-dfp-live]');
    const bodyEl = root.querySelector('[data-dfp-body]');

    let pollTimer = null;
    let searchTimer = null;
    let inFlight = false;

    function renderBody() {
      const visibleOnPortal = state.enabled && state.showOnPortal;
      liveEl.classList.toggle('hidden', !state.loaded || state.error);
      liveEl.classList.toggle('ok', visibleOnPortal);
      countEl.textContent = visibleOnPortal ? d.totalLbl(state.entries.length) : '';
      countEl.classList.toggle('hidden', !visibleOnPortal || !state.loaded);

      const prevLg = state.league;
      lgSel.innerHTML = `<option value="">${esc(d.allLeagues)}</option>`
        + state.leagues.map(lg => `<option value="${esc(lg)}"${lg === prevLg ? ' selected' : ''}>${esc(lg)}</option>`).join('');
      lgSel.value = prevLg;

      if (state.error) {
        bodyEl.innerHTML = `<div class="df-empty">${esc(d.loadErr)}</div>`;
        return;
      }
      if (!state.loaded) {
        bodyEl.innerHTML = `<div class="df-empty">${esc(d.loading)}</div>`;
        return;
      }
      if (!visibleOnPortal) {
        bodyEl.innerHTML = `<div class="df-empty">${esc(d.disabled)}</div>`;
        return;
      }
      if (state.entries.length === 0) {
        const hasFilter = !!(state.category || state.league || state.query.trim());
        bodyEl.innerHTML = `<div class="df-empty">${esc(hasFilter ? d.emptyFiltered : d.empty)}</div>`;
        return;
      }

      bodyEl.innerHTML = `<div class="df-list">${state.entries.map(e => {
        const cat = e.category || 'unique';
        const catLbl = d.cats[cat] || cat;
        const iconHtml = typeof ico === 'function' ? ico(e.iconArt || '', iconKindFor(cat), 'df-ico') : '';
        const tags = [];
        if (e.tier) tags.push(`<span class="df-tag df-tag-tier">${esc(e.tier)}</span>`);
        if (e.stackSize > 1) tags.push(`<span class="df-tag">×${Number(e.stackSize)}</span>`);
        if (e.links >= 6) tags.push(`<span class="df-tag df-tag-link">${Number(e.links)}L</span>`);
        if (e.foil) tags.push(`<span class="df-tag df-tag-foil">${esc(d.foilTag)}</span>`);
        if (e.corrupted) tags.push(`<span class="df-tag df-tag-corrupt">${esc(d.corruptedTag)}</span>`);
        if (e.identified === false) tags.push(`<span class="df-tag df-tag-unid">${esc(d.unidentifiedTag)}</span>`);
        const baseSub = e.baseType && e.baseType !== e.itemName ? `<span class="df-base">${esc(e.baseType)}</span>` : '';
        const areaLvl = e.areaLevel > 0 ? ` · ${esc(d.areaLvlShort(e.areaLevel))}` : '';
        return `<div class="df-row df-cat-${esc(cat)}">
          <div class="df-row-ico">${iconHtml}</div>
          <div class="df-row-main">
            <div class="df-row-top">
              <span class="df-cat-badge df-cat-${esc(cat)}">${esc(catLbl)}</span>
              <strong class="df-item-name">${esc(e.itemName)}</strong>
              ${baseSub}
              <span class="df-tags">${tags.join('')}</span>
            </div>
            <div class="df-row-meta">
              <span class="df-player">${esc(e.character || 'Exile')}</span>
              <span class="df-sep">·</span>
              <span class="df-area">${esc(e.areaName || 'Wraeclast')}${areaLvl}</span>
              <span class="df-sep">·</span>
              <span class="df-league">${esc(e.league || 'Standard')}</span>
            </div>
          </div>
          <div class="df-row-time" title="${esc(e.timestampUtc || '')}">${formatRelativeTime(e.timestampUtc, lang, esc)}</div>
        </div>`;
      }).join('')}</div>`;
    }

    async function fetchFeed(incremental) {
      if (signal.aborted || inFlight) return;
      inFlight = true;
      try {
        const params = new URLSearchParams();
        if (incremental && state.lastVersion > 0)
          params.set('sinceVersion', String(state.lastVersion));
        if (state.category) params.set('category', state.category);
        if (state.league) params.set('league', state.league);
        if (state.query.trim()) params.set('q', state.query.trim());
        const qs = params.toString();
        const res = await request('/api/portal/drop-feed' + (qs ? '?' + qs : ''));
        if (signal.aborted) return;
        if (!res || !res.ok || !res.data || res.data.ok !== true) {
          if (!state.loaded) {
            state.error = true;
            state.loaded = true;
            renderBody();
          }
          return;
        }
        liveEl.textContent = (res.data.enabled === false || res.data.showOnPortal === false ? '' : d.liveBadge + ' · ') + d.updated + ' ' + new Date().toLocaleTimeString(lang, { hour12: false });
        const first = !state.loaded || state.error;
        state.error = false;
        state.loaded = true;
        state.enabled = res.data.enabled !== false;
        state.showOnPortal = res.data.showOnPortal !== false;
        state.lastVersion = Number(res.data.version || state.lastVersion || 1);
        if (!first && res.data.changed === false) return;
        state.entries = Array.isArray(res.data.entries) ? res.data.entries : [];
        if (Array.isArray(res.data.leagues)) state.leagues = res.data.leagues;
        renderBody();
      } finally {
        inFlight = false;
      }
    }

    catSel.onchange = () => {
      state.category = catSel.value;
      state.lastVersion = 0;
      fetchFeed(false);
    };
    lgSel.onchange = () => {
      state.league = lgSel.value;
      state.lastVersion = 0;
      fetchFeed(false);
    };
    srchInp.oninput = () => {
      state.query = srchInp.value;
      clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        state.lastVersion = 0;
        fetchFeed(false);
      }, 220);
    };
    btnRef.onclick = () => {
      state.lastVersion = 0;
      fetchFeed(false);
    };

    const onVisibility = () => {
      if (!signal.aborted && document.visibilityState === 'visible') {
        fetchFeed(true);
      }
    };
    document.addEventListener('visibilitychange', onVisibility);

    pollTimer = setInterval(() => {
      if (signal.aborted) {
        clearInterval(pollTimer);
        return;
      }
      if (document.visibilityState !== 'visible') return;
      fetchFeed(true);
    }, 4000);

    signal.addEventListener('abort', () => {
      clearInterval(pollTimer);
      clearTimeout(searchTimer);
      document.removeEventListener('visibilitychange', onVisibility);
    }, { once: true });

    fetchFeed(false);
  };
})();
