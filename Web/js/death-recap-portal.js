// ===== GUEST PORTAL DEATH RECAP TAB (READ-ONLY, 7076) =====
(function () {
  const DRP_I18N = {
    ru: {
      title: 'Разбор смертей',
      sub: 'Детальный анализ последних секунд перед смертью персонажа: убийственный удар, разбивка урона по стихиям, активные дебаффы и срез защит.',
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
      critBadge: 'CRIT',
      blockedBadge: 'BLOCK',
      lvlShort: lvl => `ур. ${lvl}`,
      areaLvlShort: lvl => `зона ${lvl}`,
      totalDmgLbl: n => `${n} урона`,
      killingBlow: 'Убийственный удар',
      breakdownTitle: 'Разбивка урона по типам',
      debuffsTitle: 'Активные дебаффы в момент смерти',
      noDebuffs: 'Дебаффы не зафиксированы',
      defencesTitle: 'Защиты персонажа',
      timelineTitle: 'Таймлайн последних секунд',
      noTimeline: 'Подробности удара не записаны.',
      thTime: 'Время',
      thKind: 'Тип',
      thSource: 'Источник / Скилл',
      thDamage: 'Урон',
      thVitals: 'HP / ES',
      kindHit: 'Удар',
      kindDot: 'DoT',
      kindSelf: 'Self',
      ticksSuffix: n => `×${n} тик.`,
      monsterModsTitle: 'Моды монстра',
      dmgPhys: 'Физ.',
      dmgFire: 'Огонь',
      dmgCold: 'Холод',
      dmgLight: 'Молния',
      dmgChaos: 'Хаос',
      defLife: 'HP',
      defEs: 'ES',
      defWard: 'Ward',
      defArmour: 'Броня',
      defEvasion: 'Уклон.',
      defRes: 'Резисты',
      defSupp: 'Подавл.',
      defBlock: 'Блок',
      detailsToggle: open => open ? 'Свернуть' : 'Разбор',
      rarities: { Normal: 'Обычный', Magic: 'Магический', Rare: 'Редкий', Unique: 'Уникальный' },
    },
    en: {
      title: 'Death Recap',
      sub: 'Detailed breakdown of the final seconds before character death: killing blow, elemental damage split, active debuffs, and defences snapshot.',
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
      critBadge: 'CRIT',
      blockedBadge: 'BLOCK',
      lvlShort: lvl => `lvl ${lvl}`,
      areaLvlShort: lvl => `area ${lvl}`,
      totalDmgLbl: n => `${n} dmg`,
      killingBlow: 'Killing Blow',
      breakdownTitle: 'Damage Breakdown by Type',
      debuffsTitle: 'Active Debuffs at Death',
      noDebuffs: 'No active debuffs recorded',
      defencesTitle: 'Character Defences',
      timelineTitle: 'Final Seconds Timeline',
      noTimeline: 'Hit details were not recorded.',
      thTime: 'Time',
      thKind: 'Type',
      thSource: 'Source / Skill',
      thDamage: 'Damage',
      thVitals: 'HP / ES',
      kindHit: 'Hit',
      kindDot: 'DoT',
      kindSelf: 'Self',
      ticksSuffix: n => `×${n} ticks`,
      monsterModsTitle: 'Monster Mods',
      dmgPhys: 'Phys',
      dmgFire: 'Fire',
      dmgCold: 'Cold',
      dmgLight: 'Light',
      dmgChaos: 'Chaos',
      defLife: 'Life',
      defEs: 'ES',
      defWard: 'Ward',
      defArmour: 'Armour',
      defEvasion: 'Evasion',
      defRes: 'Resists',
      defSupp: 'Suppress',
      defBlock: 'Block',
      detailsToggle: open => open ? 'Collapse' : 'Details',
      rarities: { Normal: 'Normal', Magic: 'Magic', Rare: 'Rare', Unique: 'Unique' },
    },
  };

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

  function renderBreakdown(b, d, esc) {
    const segs = [
      { cls: 'dr-seg-phys', lbl: d.dmgPhys, val: Number(b?.physical || 0), pct: Number(b?.physicalPct || 0) },
      { cls: 'dr-seg-fire', lbl: d.dmgFire, val: Number(b?.fire || 0), pct: Number(b?.firePct || 0) },
      { cls: 'dr-seg-cold', lbl: d.dmgCold, val: Number(b?.cold || 0), pct: Number(b?.coldPct || 0) },
      { cls: 'dr-seg-light', lbl: d.dmgLight, val: Number(b?.lightning || 0), pct: Number(b?.lightningPct || 0) },
      { cls: 'dr-seg-chaos', lbl: d.dmgChaos, val: Number(b?.chaos || 0), pct: Number(b?.chaosPct || 0) },
    ];
    const barHtml = segs
      .filter(s => s.pct > 0)
      .map(s => `<span class="dr-bar-seg ${s.cls}" style="width:${Math.max(2, s.pct)}%" title="${esc(s.lbl)}: ${s.val} (${s.pct}%)"></span>`)
      .join('');
    const legHtml = segs
      .filter(s => s.val > 0)
      .map(s => `<span class="dr-leg-item"><i class="dr-dot ${s.cls}"></i>${esc(s.lbl)}: <strong>${s.val}</strong> (${s.pct}%)</span>`)
      .join('');
    return `<div class="dr-bar">${barHtml || '<span class="dr-bar-empty"></span>'}</div>
      <div class="dr-legend">${legHtml || '<span class="dr-muted">—</span>'}</div>`;
  }

  function renderDetail(e, d, esc) {
    const kb = e.killingBlow || {};
    const def = e.defences || {};
    const debuffs = Array.isArray(e.activeDebuffs) ? e.activeDebuffs : [];
    const mods = Array.isArray(kb.mods) ? kb.mods : [];
    const timeline = Array.isArray(e.timeline) ? e.timeline : [];

    const debuffsHtml = debuffs.length > 0
      ? debuffs.map(x => `<span class="dr-pill dr-pill-debuff">${esc(x)}</span>`).join('')
      : `<span class="dr-muted">${esc(d.noDebuffs)}</span>`;

    const modsHtml = mods.length > 0
      ? `<div class="dr-detail-block"><div class="dr-block-title">${esc(d.monsterModsTitle)}</div><div class="dr-pills">${mods.map(m => `<span class="dr-pill dr-pill-mod">${esc(m)}</span>`).join('')}</div></div>`
      : '';

    const rowsHtml = timeline.map(ev => {
      const kindLbl = ev.kind === 'dot' ? d.kindDot : ev.kind === 'self' ? d.kindSelf : d.kindHit;
      const flags = [];
      if (ev.crit) flags.push(`<span class="dr-tag dr-tag-crit">${esc(d.critBadge)}</span>`);
      if (ev.blocked) flags.push(`<span class="dr-tag">${esc(d.blockedBadge)}</span>`);
      if (ev.ticks > 1) flags.push(`<span class="dr-tag">${esc(d.ticksSuffix(ev.ticks))}</span>`);
      const skillSub = ev.skillName ? ` <span class="dr-muted">· ${esc(ev.skillName)}</span>` : '';
      const dmgParts = [];
      if (ev.physical > 0) dmgParts.push(`<span class="dr-c-phys">${ev.physical}</span>`);
      if (ev.fire > 0) dmgParts.push(`<span class="dr-c-fire">${ev.fire}</span>`);
      if (ev.cold > 0) dmgParts.push(`<span class="dr-c-cold">${ev.cold}</span>`);
      if (ev.lightning > 0) dmgParts.push(`<span class="dr-c-light">${ev.lightning}</span>`);
      if (ev.chaos > 0) dmgParts.push(`<span class="dr-c-chaos">${ev.chaos}</span>`);
      const offsetStr = Number(ev.offsetSeconds || 0).toFixed(2) + 's';
      return `<tr class="dr-tl-row dr-tl-${esc(ev.kind || 'hit')}">
        <td class="dr-mono">${esc(offsetStr)}</td>
        <td><span class="dr-kind-badge dr-kind-${esc(ev.kind || 'hit')}">${esc(kindLbl)}</span></td>
        <td><strong>${esc(ev.source || '')}</strong>${skillSub} ${flags.join('')}</td>
        <td class="dr-mono"><strong>${Number(ev.damage || 0)}</strong>${dmgParts.length ? ` <span class="dr-tl-split">(${dmgParts.join('/')})</span>` : ''}</td>
        <td class="dr-mono">${Number(ev.lifeAfter || 0)} / ${Number(ev.esAfter || 0)}</td>
      </tr>`;
    }).join('');

    return `<div class="dr-detail">
      <div class="dr-detail-grid">
        <div class="dr-detail-block">
          <div class="dr-block-title">${esc(d.breakdownTitle)}</div>
          ${renderBreakdown(e.breakdown, d, esc)}
        </div>
        <div class="dr-detail-block">
          <div class="dr-block-title">${esc(d.defencesTitle)}</div>
          <div class="dr-def-grid">
            <span>${esc(d.defLife)}: <strong>${Number(def.maxLife || 0)}</strong></span>
            <span>${esc(d.defEs)}: <strong>${Number(def.maxEs || 0)}</strong>${def.maxWard > 0 ? ` · ${esc(d.defWard)}: <strong>${Number(def.maxWard)}</strong>` : ''}</span>
            <span>${esc(d.defArmour)}: <strong>${Number(def.armour || 0)}</strong></span>
            <span>${esc(d.defEvasion)}: <strong>${Number(def.evasion || 0)}</strong></span>
            <span>${esc(d.defRes)}: <strong class="dr-c-fire">${Number(def.fireRes || 0)}%</strong> / <strong class="dr-c-cold">${Number(def.coldRes || 0)}%</strong> / <strong class="dr-c-light">${Number(def.lightningRes || 0)}%</strong> / <strong class="dr-c-chaos">${Number(def.chaosRes || 0)}%</strong></span>
            <span>${esc(d.defSupp)}: <strong>${Number(def.spellSuppression || 0)}%</strong> · ${esc(d.defBlock)}: <strong>${Number(def.attackBlock || 0)}% / ${Number(def.spellBlock || 0)}%</strong></span>
          </div>
        </div>
      </div>
      <div class="dr-detail-block">
        <div class="dr-block-title">${esc(d.debuffsTitle)}</div>
        <div class="dr-pills">${debuffsHtml}</div>
      </div>
      ${modsHtml}
      <div class="dr-detail-block">
        <div class="dr-block-title">${esc(d.timelineTitle)} (${timeline.length})</div>
        ${timeline.length > 0 ? `<div class="dr-tl-wrap">
          <table class="dr-tl-table">
            <thead><tr><th>${esc(d.thTime)}</th><th>${esc(d.thKind)}</th><th>${esc(d.thSource)}</th><th>${esc(d.thDamage)}</th><th>${esc(d.thVitals)}</th></tr></thead>
            <tbody>${rowsHtml}</tbody>
          </table>
        </div>` : `<div class="dr-muted">${esc(d.noTimeline)}</div>`}
      </div>
    </div>`;
  }

  window.DRP_I18N = DRP_I18N;

  window.mountDeathRecapPortal = function mountDeathRecapPortal(host, opts) {
    const lang = opts.lang === 'en' ? 'en' : 'ru';
    const d = DRP_I18N[lang];
    const request = opts.request;
    const signal = opts.signal;
    const esc = opts.esc;

    const state = {
      league: '',
      character: '',
      query: '',
      lastVersion: 0,
      enabled: true,
      showOnPortal: true,
      leagues: [],
      entries: [],
      expanded: new Set(),
      autoExpandedFirst: false,
      loaded: false,
      error: false,
    };

    const root = document.createElement('div');
    root.className = 'bs-page portal-deathrecap';
    root.innerHTML = `<div class="card dr-portal-card">
      <div class="df-head">
        <div>
          <h2 class="df-portal-title">${esc(d.title)}</h2>
          <div class="df-sub">${esc(d.sub)}</div>
        </div>
        <div class="df-head-actions">
          <span class="badge ok df-live-badge" data-drp-live>${esc(d.liveBadge)}</span>
          <span class="badge" data-drp-count></span>
          <button type="button" class="btn sm" data-drp-refresh>${esc(d.refresh)}</button>
        </div>
      </div>
      <div class="df-toolbar">
        <select class="input-sm" data-drp-league aria-label="${esc(d.allLeagues)}">
          <option value="">${esc(d.allLeagues)}</option>
        </select>
        <input type="search" class="input-sm" data-drp-char placeholder="${esc(d.charPh)}">
        <input type="search" class="input-sm df-search" data-drp-search placeholder="${esc(d.searchPh)}">
      </div>
      <div data-drp-body><div class="portal-empty">${esc(d.loading)}</div></div>
    </div>`;
    host.replaceChildren(root);

    const lgSel = root.querySelector('[data-drp-league]');
    const charInp = root.querySelector('[data-drp-char]');
    const srchInp = root.querySelector('[data-drp-search]');
    const btnRef = root.querySelector('[data-drp-refresh]');
    const countEl = root.querySelector('[data-drp-count]');
    const liveEl = root.querySelector('[data-drp-live]');
    const bodyEl = root.querySelector('[data-drp-body]');

    let pollTimer = null;
    let searchTimer = null;
    let inFlight = false;

    function renderBody() {
      const visibleOnPortal = state.enabled && state.showOnPortal;
      liveEl.classList.toggle('hidden', !visibleOnPortal);
      countEl.textContent = visibleOnPortal ? d.totalLbl(state.entries.length) : '';
      countEl.classList.toggle('hidden', !visibleOnPortal || !state.loaded);

      const prevLg = state.league;
      lgSel.innerHTML = `<option value="">${esc(d.allLeagues)}</option>`
        + state.leagues.map(lg => `<option value="${esc(lg)}"${lg === prevLg ? ' selected' : ''}>${esc(lg)}</option>`).join('');
      lgSel.value = prevLg;

      if (state.error) {
        bodyEl.innerHTML = `<div class="dr-empty">${esc(d.loadErr)}</div>`;
        return;
      }
      if (!state.loaded) {
        bodyEl.innerHTML = `<div class="dr-empty">${esc(d.loading)}</div>`;
        return;
      }
      if (!visibleOnPortal) {
        bodyEl.innerHTML = `<div class="dr-empty">${esc(d.disabled)}</div>`;
        return;
      }
      if (state.entries.length === 0) {
        const hasFilter = !!(state.league || state.character.trim() || state.query.trim());
        bodyEl.innerHTML = `<div class="dr-empty">${esc(hasFilter ? d.emptyFiltered : d.empty)}</div>`;
        return;
      }

      if (!state.autoExpandedFirst && state.entries.length > 0) {
        state.autoExpandedFirst = true;
        state.expanded.add(state.entries[0].id);
      }

      bodyEl.innerHTML = `<div class="dr-list">${state.entries.map(e => {
        const kb = e.killingBlow || {};
        const open = state.expanded.has(e.id);
        const rarKey = kb.rarity || '';
        const rarLbl = (d.rarities && d.rarities[rarKey]) || rarKey;
        const tags = [];
        if (e.hardcore) tags.push(`<span class="dr-tag dr-tag-hc">${esc(d.hcBadge)}</span>`);
        if (kb.crit) tags.push(`<span class="dr-tag dr-tag-crit">${esc(d.critBadge)}</span>`);
        if (rarLbl) tags.push(`<span class="dr-tag dr-rar-${esc(rarKey.toLowerCase())}">${esc(rarLbl)}</span>`);
        const accPart = e.account ? ` <span class="dr-acc">(${esc(e.account)})</span>` : '';
        const skillPart = kb.skillName ? ` — ${esc(kb.skillName)}` : '';
        return `<div class="dr-card${open ? ' is-open' : ''}">
          <div class="dr-card-head" data-drp-toggle="${esc(e.id)}">
            <div class="dr-card-main">
              <div class="dr-card-top">
                <strong class="dr-char">${esc(e.character || 'Exile')}${accPart}</strong>
                <span class="dr-muted">${esc(e.className || 'Exile')} · ${esc(d.lvlShort(e.characterLevel || 1))}</span>
                <span class="dr-tags">${tags.join('')}</span>
              </div>
              <div class="dr-card-meta">
                <span class="dr-killer">${esc(d.killingBlow)}: <strong>${esc(kb.name || '')}</strong>${skillPart}</span>
                <span class="dr-sep">·</span>
                <span>${esc(e.areaName || 'Wraeclast')} (${esc(d.areaLvlShort(e.areaLevel || 1))})</span>
                <span class="dr-sep">·</span>
                <span>${esc(e.league || 'Standard')}</span>
                <span class="dr-sep">·</span>
                <span class="dr-mono">${esc(d.totalDmgLbl(Number(e.totalDamageTaken || 0)))}</span>
              </div>
            </div>
            <div class="dr-card-right">
              <span class="dr-time" title="${esc(e.timestampUtc || '')}">${formatRelativeTime(e.timestampUtc, lang, esc)}</span>
              <button type="button" class="btn sm" data-drp-toggle="${esc(e.id)}">${esc(d.detailsToggle(open))}</button>
            </div>
          </div>
          ${open ? renderDetail(e, d, esc) : ''}
        </div>`;
      }).join('')}</div>`;

      bodyEl.querySelectorAll('[data-drp-toggle]').forEach(el => {
        el.onclick = ev => {
          ev.stopPropagation();
          const id = el.dataset.drpToggle;
          if (!id) return;
          if (state.expanded.has(id)) state.expanded.delete(id);
          else state.expanded.add(id);
          renderBody();
        };
      });
    }

    async function fetchDeaths(incremental) {
      if (signal.aborted || inFlight) return;
      inFlight = true;
      try {
        const params = new URLSearchParams();
        if (incremental && state.lastVersion > 0)
          params.set('sinceVersion', String(state.lastVersion));
        if (state.league) params.set('league', state.league);
        if (state.character.trim()) params.set('character', state.character.trim());
        if (state.query.trim()) params.set('q', state.query.trim());
        const qs = params.toString();
        const res = await request('/api/portal/deaths' + (qs ? '?' + qs : ''));
        if (signal.aborted) return;
        if (!res || !res.ok || !res.data || res.data.ok !== true) {
          if (!state.loaded) {
            state.error = true;
            state.loaded = true;
            renderBody();
          }
          return;
        }
        state.error = false;
        state.loaded = true;
        state.enabled = res.data.enabled !== false;
        state.showOnPortal = res.data.showOnPortal !== false;
        state.lastVersion = Number(res.data.version || state.lastVersion || 1);
        if (res.data.changed === false) return;
        state.entries = Array.isArray(res.data.entries) ? res.data.entries : [];
        if (Array.isArray(res.data.leagues)) state.leagues = res.data.leagues;
        renderBody();
      } finally {
        inFlight = false;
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
