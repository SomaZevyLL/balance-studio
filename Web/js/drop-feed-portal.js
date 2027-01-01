// ===== GUEST PORTAL DROP FEED TAB (READ-ONLY, 7076) — PURE DOM =====
(function () {
  const DFP_I18N = {
    ru: {
      title: 'Лента находок',
      live: 'Эфир', paused: 'Пауза', pause: 'Приостановить обновления', resume: 'Возобновить обновления', stale: 'Нет связи',
      sub: 'Живая лента редких уников, убер- и босс-находок, валюты, гадальных карт, скарабеев, идолов, ключей и Foil.',
      liveBadge: 'Обновление каждые 4 с',
      refresh: 'Обновить',
      loading: 'Загрузка ленты дропа...',
      loadErr: 'Не удалось загрузить ленту дропа.',
      disabled: 'Лента редкого дропа сейчас выключена на сервере или скрыта для портала.',
      updated: 'Обновлено',
      empty: 'Редких находок пока нет. Они появятся здесь автоматически, когда игрокам выпадут подходящие предметы.',
      emptyFiltered: 'Нет находок по выбранным фильтрам.',
      totalLbl: n => `Показано: ${n}`,
    },
    en: {
      title: 'Drop Feed',
      live: 'Live', paused: 'Paused', pause: 'Pause updates', resume: 'Resume updates', stale: 'Disconnected',
      sub: 'Live stream of rare uniques, uber & boss drops, chase currency, divination cards, scarabs, idols, keys, and foils.',
      liveBadge: 'Auto-updates every 4s',
      refresh: 'Refresh',
      loading: 'Loading drop feed...',
      loadErr: 'Failed to load drop feed.',
      disabled: 'Rare drop feed is currently disabled on this server or hidden from the guest portal.',
      updated: 'Updated',
      empty: 'No rare drops yet. Qualifying items will appear here automatically as players find them.',
      emptyFiltered: 'No drops match the active filters.',
      totalLbl: n => `Showing: ${n}`,
    },
  };

  window.DFP_I18N = DFP_I18N;

  window.mountDropFeedPortal = function mountDropFeedPortal(host, opts) {
    const lang = opts.lang === 'en' ? 'en' : 'ru';
    const d = DFP_I18N[lang];
    const request = opts.request;
    const signal = opts.signal;
    const { el } = dropFeedView;

    const state = {
      lastVersion: 0,
      enabled: true,
      showOnPortal: true,
      loaded: false,
      error: false,
    };

    const root = el('div', 'bs-page portal-dropfeed');
    const card = el('div', 'card df-portal-card');

    const head = el('div', 'df-head');
    const titleWrap = el('div');
    titleWrap.append(el('h2', 'df-portal-title', d.title), el('div', 'df-sub', d.sub));

    const actions = el('div', 'df-head-actions');
    const liveEl = el('button', 'df-live-badge pl-live', '', { type: 'button' });
    let paused = false;
    let stale = false;
    let timestamp = '';
    function showLive() {
      const heading = paused ? d.paused : stale ? d.stale : d.live;
      const action = paused ? d.resume : d.pause;
      liveEl.title = [action, d.liveBadge, timestamp].filter(Boolean).join(' · ');
      liveEl.setAttribute('aria-label', heading + ' · ' + action);
      liveEl.classList.toggle('pl-paused', paused || stale);
      liveEl.replaceChildren(window.bsSprites.glyph(paused ? 'play' : 'pause', 15), document.createTextNode(heading));
    }
    liveEl.onclick = () => {
      paused = !paused;
      showLive();
      if (!paused) loadPortalFeed(true);
    };
    showLive();
    const countEl = el('span', 'badge hidden');
    const btnRef = el('button', 'btn sm', d.refresh, { type: 'button' });
    actions.append(liveEl, countEl, btnRef);
    head.append(titleWrap, actions);

    const statusHost = el('div');
    const feedHost = el('div');

    const controller = dropFeedView.createFeedController({
      lang,
      isAdmin: false,
      emptyMessage: hasFilter => hasFilter ? d.emptyFiltered : d.empty,
      onCountChange: shown => {
        const visibleOnPortal = state.enabled && state.showOnPortal && state.loaded && !state.error;
        countEl.textContent = visibleOnPortal && shown ? d.totalLbl(shown) : '';
        countEl.classList.toggle('hidden', !visibleOnPortal || !shown);
      },
    });
    feedHost.append(controller.el);
    feedHost.hidden = true;
    statusHost.append(el('div', 'df-empty', d.loading));

    card.append(head, statusHost, feedHost);
    root.append(card);
    host.replaceChildren(root);

    let pollTimer = null;
    let inFlight = false;

    function syncVisibility() {
      const visibleOnPortal = state.enabled && state.showOnPortal;
      liveEl.classList.toggle('hidden', !state.loaded || state.error || !visibleOnPortal);
      liveEl.classList.toggle('ok', visibleOnPortal);

      if (state.error) {
        statusHost.replaceChildren(el('div', 'df-empty', d.loadErr));
        statusHost.hidden = false;
        feedHost.hidden = true;
        countEl.classList.add('hidden');
        return false;
      }
      if (!state.loaded) {
        statusHost.replaceChildren(el('div', 'df-empty', d.loading));
        statusHost.hidden = false;
        feedHost.hidden = true;
        countEl.classList.add('hidden');
        return false;
      }
      if (!visibleOnPortal) {
        statusHost.replaceChildren(el('div', 'df-empty', d.disabled));
        statusHost.hidden = false;
        feedHost.hidden = true;
        countEl.classList.add('hidden');
        return false;
      }
      statusHost.hidden = true;
      feedHost.hidden = false;
      return true;
    }

    async function loadPortalFeed(incremental) {
      if (signal.aborted || inFlight || (paused && incremental)) return;
      inFlight = true;
      try {
        const params = new URLSearchParams();
        if (incremental && state.lastVersion > 0)
          params.set('sinceVersion', String(state.lastVersion));
        const qs = params.toString();
        const res = await request('/api/portal/drop-feed' + (qs ? '?' + qs : ''));
        if (signal.aborted || (paused && incremental)) return;
        if (!res || !res.ok || !res.data || res.data.ok !== true) {
          stale = true;
          showLive();
          if (!state.loaded) {
            state.error = true;
            state.loaded = true;
            syncVisibility();
          }
          return;
        }
        const stamp = new Date().toLocaleTimeString(lang, { hour12: false });
        stale = false;
        timestamp = d.updated + ' ' + stamp;
        showLive();

        const first = !state.loaded || state.error;
        state.error = false;
        state.loaded = true;
        state.enabled = res.data.enabled !== false;
        state.showOnPortal = res.data.showOnPortal !== false;
        state.lastVersion = Number(res.data.version || state.lastVersion || 1);

        if (!syncVisibility()) return;
        if (!first && res.data.changed === false) return;

        const entries = Array.isArray(res.data.entries) ? res.data.entries : [];
        const leagues = Array.isArray(res.data.leagues) ? res.data.leagues : [];
        const total = typeof res.data.totalCount === 'number' ? res.data.totalCount : entries.length;
        controller.setData(entries, leagues, total, !first && incremental);
        if (first && opts.selectedFind) controller.reveal(opts.selectedFind);
      } finally {
        inFlight = false;
      }
    }

    btnRef.onclick = () => {
      state.lastVersion = 0;
      loadPortalFeed(false);
    };

    const onVisibility = () => {
      if (!signal.aborted && document.visibilityState === 'visible') {
        loadPortalFeed(true);
      }
    };
    document.addEventListener('visibilitychange', onVisibility);

    pollTimer = setInterval(() => {
      if (signal.aborted) {
        clearInterval(pollTimer);
        return;
      }
      if (document.visibilityState !== 'visible') return;
      loadPortalFeed(true);
    }, 4000);

    signal.addEventListener('abort', () => {
      clearInterval(pollTimer);
      controller.destroy();
      document.removeEventListener('visibilitychange', onVisibility);
    }, { once: true });

    loadPortalFeed(false);
  };
})();
