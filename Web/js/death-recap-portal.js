// ===== GUEST PORTAL DEATH RECAP TAB (READ-ONLY, 7076) =====
(function () {
  const DRP_I18N = {
    ru: {
      title: 'Разбор смертей',
      sub: 'Последние смерти персонажей. Состав разбора зависит от настроек портала.',
      liveBadge: 'Обновление каждые 4 с',
      allLeagues: 'Все лиги',
      charPh: 'Фильтр по персонажу...',
      searchPh: 'Поиск по персонажу, убийце или зоне...',
      refresh: 'Обновить',
      loading: 'Загрузка разбора смертей...',
      loadErr: 'Не удалось загрузить разбор смертей.',
      disabled: 'Разбор смертей сейчас выключен на сервере или скрыт для гостевого портала.',
      empty: 'Пока нет записанных смертей персонажей.',
      emptyFiltered: 'Нет записей по выбранным фильтрам.',
      totalLbl: n => `Показано: ${n}`,
      hcBadge: 'HC',
      lvlShort: lvl => `ур. ${lvl}`,
      areaLvlShort: lvl => `зона ${lvl}`,
      totalDmgLbl: n => `${n} урона`,
      killingBlow: 'Убийственный удар',
      breakdownTitle: 'Разбивка урона по типам',
      defencesTitle: 'Защиты персонажа',
      timelineTitle: 'Таймлайн последних секунд',
      thTime: 'Время',
      thKind: 'Тип',
      thSource: 'Источник / Умение',
      thVitals: 'HP / ES',
      kindHit: 'Удар',
      kindDot: 'DoT',
      ticksSuffix: n => `×${n} тик.`,
      dmgPhys: 'Физ.',
      dmgFire: 'Огонь',
      dmgCold: 'Холод',
      dmgLight: 'Молния',
      dmgChaos: 'Хаос',
      detailsToggle: open => open ? 'Свернуть' : 'Разбор',
      rarities: { Normal: 'Обычный', Magic: 'Магический', Rare: 'Редкий', Unique: 'Уникальный' },
    },
    en: {
      title: 'Death Recap',
      sub: 'Recent character deaths. The portal settings determine which details are shown.',
      liveBadge: 'Auto-updates every 4s',
      allLeagues: 'All leagues',
      charPh: 'Filter character...',
      searchPh: 'Search character, killer, or area...',
      refresh: 'Refresh',
      loading: 'Loading death recap...',
      loadErr: 'Failed to load death recap.',
      disabled: 'Death recap is currently disabled on this server or hidden from the guest portal.',
      empty: 'No character deaths recorded yet.',
      emptyFiltered: 'No death records match the active filters.',
      totalLbl: n => `Showing: ${n}`,
      hcBadge: 'HC',
      lvlShort: lvl => `lvl ${lvl}`,
      areaLvlShort: lvl => `area ${lvl}`,
      totalDmgLbl: n => `${n} dmg`,
      killingBlow: 'Killing Blow',
      breakdownTitle: 'Damage Breakdown by Type',
      defencesTitle: 'Character Defences',
      timelineTitle: 'Final Seconds Timeline',
      thTime: 'Time',
      thKind: 'Type',
      thSource: 'Source / Skill',
      thVitals: 'HP / ES',
      kindHit: 'Hit',
      kindDot: 'DoT',
      ticksSuffix: n => `×${n} ticks`,
      dmgPhys: 'Phys',
      dmgFire: 'Fire',
      dmgCold: 'Cold',
      dmgLight: 'Light',
      dmgChaos: 'Chaos',
      detailsToggle: open => open ? 'Collapse' : 'Details',
      rarities: { Normal: 'Normal', Magic: 'Magic', Rare: 'Rare', Unique: 'Unique' },
    },
  };

  function formatRelativeTime(iso, lang) {
    if (!iso) return '—';
    const ts = Date.parse(iso);
    if (!Number.isFinite(ts)) return iso;
    const diffSec = Math.max(0, Math.floor((Date.now() - ts) / 1000));
    if (diffSec < 60) return lang === 'ru' ? `${diffSec} с назад` : `${diffSec}s ago`;
    const diffMin = Math.floor(diffSec / 60);
    if (diffMin < 60) return lang === 'ru' ? `${diffMin} мин назад` : `${diffMin}m ago`;
    const diffHr = Math.floor(diffMin / 60);
    if (diffHr < 24) return lang === 'ru' ? `${diffHr} ч назад` : `${diffHr}h ago`;
    return new Date(ts).toISOString().slice(0, 16).replace('T', ' ') + ' UTC';
  }

  window.DRP_I18N = DRP_I18N;

  window.mountDeathRecapPortal = function mountDeathRecapPortal(host, opts) {
    const lang = opts.lang === 'en' ? 'en' : 'ru';
    const d = DRP_I18N[lang];
    const request = opts.request;
    const signal = opts.signal;
    const { node, div, span } = deathRecapView;

    const state = {
      league: '',
      character: '',
      query: '',
      lastVersion: 0,
      enabled: true,
      showOnPortal: true,
      leagues: [],
      entries: [],
      page: { path: [''], next: null, matches: 0 },
      expanded: new Set(),
      autoExpandedFirst: false,
      loaded: false,
      error: false,
    };

    const lgSel = node('select', 'input-sm', null, { ariaLabel: d.allLeagues });
    const charInp = node('input', 'input-sm', null, { type: 'search', placeholder: d.charPh, ariaLabel: d.charPh });
    const srchInp = node('input', 'input-sm df-search', null, { type: 'search', placeholder: d.searchPh, ariaLabel: d.searchPh });
    const btnRef = node('button', 'btn sm', d.refresh, { type: 'button' });
    const countEl = span('badge', '');
    const liveEl = span('badge ok df-live-badge', d.liveBadge);
    const errorEl = node('output', 'studio-notice warning', d.loadErr, { hidden: true });
    const bodyEl = div('', node('div', 'portal-empty', d.loading));
    for (const [key, el] of Object.entries({ league: lgSel, char: charInp, search: srchInp,
      refresh: btnRef, count: countEl, live: liveEl, body: bodyEl })) el.setAttribute('data-drp-' + key, '');
    const header = div('df-head', div('', node('h2', 'df-portal-title', d.title), node('div', 'df-sub', d.sub)),
      div('df-head-actions', errorEl, liveEl, countEl, btnRef));
    host.replaceChildren(div('bs-page portal-deathrecap', div('card dr-portal-card', header,
      div('df-toolbar', lgSel, charInp, srchInp), bodyEl)));

    let pollTimer = null;
    let searchTimer = null;
    let requestNumber = 0, busy = false;

    function renderBody() {
      const visibleOnPortal = state.enabled && state.showOnPortal;
      liveEl.classList.toggle('hidden', !visibleOnPortal);
      countEl.textContent = visibleOnPortal ? d.totalLbl(state.entries.length + ' / ' + state.page.matches) : '';
      countEl.classList.toggle('hidden', !visibleOnPortal || !state.loaded);

      deathRecapView.leagues(lgSel, state.leagues, d.allLeagues, state.league);
      const filtered = state.league || state.character.trim() || state.query.trim();
      const message = state.error ? d.loadErr : !state.loaded ? d.loading : !visibleOnPortal ? d.disabled
        : !state.entries.length ? (filtered ? d.emptyFiltered : d.empty) : '';
      if (message) {
        bodyEl.replaceChildren(node('div', 'dr-empty', message));
        return;
      }
      if (!state.autoExpandedFirst) {
        state.autoExpandedFirst = true;
        state.expanded.add(state.entries[0].id);
      }
      bodyEl.replaceChildren(deathRecapView.pager(lang, state.page, fetchDeaths),
        deathRecapView.list(state.entries, state.expanded, lang, d, formatRelativeTime, true));
    }

    async function fetchDeaths(incremental, path = incremental ? state.page.path : ['']) {
      if (signal.aborted || (incremental && busy)) return;
      const sequence = ++requestNumber;
      busy = true;
      try {
        const params = new URLSearchParams({ limit: '12' });
        if (path.at(-1)) params.set('cursor', path.at(-1));
        if (incremental && state.lastVersion > 0)
          params.set('sinceVersion', String(state.lastVersion));
        if (state.league) params.set('league', state.league);
        if (state.character.trim()) params.set('character', state.character.trim());
        if (state.query.trim()) params.set('q', state.query.trim());
        const qs = params.toString();
        const res = await request('/api/portal/deaths' + (qs ? '?' + qs : ''));
        if (signal.aborted || sequence !== requestNumber) return;
        if (!res || !res.ok || !res.data || res.data.ok !== true) {
          if (state.loaded) {
            errorEl.hidden = false;
            liveEl.hidden = true;
          } else {
            state.error = true;
            state.loaded = true;
            renderBody();
          }
          return;
        }
        errorEl.hidden = true;
        liveEl.hidden = false;
        state.error = false;
        state.loaded = true;
        state.enabled = res.data.enabled !== false;
        state.showOnPortal = res.data.showOnPortal !== false;
        state.lastVersion = Number(res.data.version || state.lastVersion || 1);
        if (res.data.changed === false) return;
        if (res.data.cursorExpired && path.length > 1) return fetchDeaths(false);
        state.page = { path, next: res.data.nextCursor, matches: res.data.matchCount || 0 };
        state.entries = Array.isArray(res.data.entries) ? res.data.entries : [];
        if (Array.isArray(res.data.leagues)) state.leagues = res.data.leagues;
        renderBody();
      } finally {
        if (sequence === requestNumber) busy = false;
      }
    }

    lgSel.onchange = () => {
      state.league = lgSel.value;
      state.lastVersion = 0;
      fetchDeaths(false);
    };
    const scheduleSearch = () => {
      clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        state.lastVersion = 0;
        fetchDeaths(false);
      }, 220);
    };
    charInp.oninput = () => {
      state.character = charInp.value;
      scheduleSearch();
    };
    srchInp.oninput = () => {
      state.query = srchInp.value;
      scheduleSearch();
    };
    btnRef.onclick = () => {
      state.lastVersion = 0;
      fetchDeaths(false);
    };

    const onVisibility = () => {
      if (!signal.aborted && document.visibilityState === 'visible') {
        fetchDeaths(true);
      }
    };
    document.addEventListener('visibilitychange', onVisibility);

    pollTimer = setInterval(() => {
      if (signal.aborted) {
        clearInterval(pollTimer);
        return;
      }
      if (document.visibilityState !== 'visible') return;
      fetchDeaths(true);
    }, 4000);

    signal.addEventListener('abort', () => {
      clearInterval(pollTimer);
      clearTimeout(searchTimer);
      document.removeEventListener('visibilitychange', onVisibility);
    }, { once: true });

    fetchDeaths(false);
  };
})();
