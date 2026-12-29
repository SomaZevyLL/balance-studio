// Shared by the admin subtab, admin ladder inspector modal, and the read-only guest portal inspector.
function csFormatPlaytime(seconds, language) {
  const sec = Math.max(0, Math.floor(Number(seconds || 0)));
  const ru = language === 'ru';
  if (sec <= 0) return ru ? '0 мин' : '0m';
  const h = Math.floor(sec / 3600);
  const m = Math.floor((sec % 3600) / 60);
  if (h === 0) {
    const mins = m > 0 ? m : 1;
    return mins + (ru ? ' мин' : 'm');
  }
  return m > 0
    ? `${h}${ru ? ' ч ' : 'h '}${m}${ru ? ' мин' : 'm'}`
    : `${h}${ru ? ' ч' : 'h'}`;
}

function csCurrGlyph(tint) {
  return `<svg viewBox="0 0 24 24" fill="none" stroke="${tint}" stroke-width="1.6" aria-hidden="true"><circle cx="12" cy="12" r="8.2" fill="${tint}" fill-opacity=".094"/><circle cx="12" cy="12" r="4.2"/><path d="M12 3.8v2.4M12 17.8v2.4M3.8 12h2.4M17.8 12h2.4"/></svg>`;
}

const CS_CURRENCIES = [
  ['Mirror of Kalandra', 'Зеркало Каландры', 'mirror', 'var(--poe-gold)'],
  ['Divine Orb', 'Божественная сфера', 'rare', 'var(--poe-gold)'],
  ['Exalted Orb', 'Сфера возвышения', 'rare', 'var(--accent)'],
  ['Chaos Orb', 'Сфера хаоса', 'rare', 'var(--accent)'],
  ['Sacred Orb', 'Священная сфера', 'mid', 'var(--accent-hi)'],
  ['Veiled Orb', 'Завуалированная сфера', 'mid', 'var(--poe-abyss)'],
  ['Fracturing Orb', 'Сфера раскола', 'mid', 'var(--info)'],
  ['Orb of Dominance', 'Сфера господства', 'mid', 'var(--ok-hi)'],
  ["Awakener's Orb", 'Сфера Пробудителя', 'mid', 'var(--poe-unique)'],
  ['Orb of Annulment', 'Сфера отмены', 'mid', 'var(--white)'],
  ['Ancient Orb', 'Древняя сфера', 'mid', 'var(--int)'],
  ["Harbinger's Orb", 'Сфера Предвестника', 'mid', 'var(--info)'],
  ['Mirror Shard', 'Осколок зеркала', 'mirror', 'var(--poe-gold)'],
  ['Regal Orb', 'Сфера царей', 'common', 'var(--accent)'],
  ['Orb of Alchemy', 'Сфера алхимии', 'common', 'var(--accent-hi)'],
  ['Vaal Orb', 'Сфера ваал', 'common', 'var(--danger-hi)'],
  ['Orb of Scouring', 'Сфера очищения', 'common', 'var(--text-secondary)'],
  ['Orb of Regret', 'Сфера раскаяния', 'common', 'var(--int)'],
  ['Blessed Orb', 'Благодатная сфера', 'common', 'var(--poe-currency)'],
  ["Gemcutter's Prism", 'Призма камнереза', 'common', 'var(--ok-hi)'],
  ['Orb of Fusing', 'Сфера соединения', 'common', 'var(--poe-currency)'],
  ["Jeweller's Orb", 'Сфера златокузнеца', 'common', 'var(--text-secondary)'],
  ['Chromatic Orb', 'Цветная сфера', 'common', 'var(--info)'],
  ['Orb of Chance', 'Сфера удачи', 'common', 'var(--poe-currency)'],
  ['Orb of Alteration', 'Сфера перемен', 'common', 'var(--int)'],
  ['Orb of Augmentation', 'Сфера усиления', 'common', 'var(--int)'],
  ['Orb of Transmutation', 'Сфера превращения', 'common', 'var(--int)'],
  ["Cartographer's Chisel", 'Резец картографа', 'common', 'var(--muted)'],
  ["Glassblower's Bauble", 'Стекольная масса', 'common', 'var(--poe-gem)'],
  ["Blacksmith's Whetstone", 'Точильный камень', 'common', 'var(--muted)'],
  ["Armourer's Scrap", 'Деталь доспеха', 'common', 'var(--text-dim)'],
  ['Scroll of Wisdom', 'Свиток мудрости', 'common', 'var(--poe-currency)'],
  ['Portal Scroll', 'Свиток портала', 'common', 'var(--info)'],
];

const CS_CORE_CURRENCIES = [
  'Mirror of Kalandra', 'Divine Orb', 'Exalted Orb', 'Chaos Orb',
  'Orb of Alchemy', 'Vaal Orb', 'Chromatic Orb', 'Orb of Alteration', 'Orb of Transmutation',
];

function characterStatsHtml(stats, language, escape, opts) {
  const ru = language === 'ru';
  const tr = (a, b) => ru ? a : b;
  const title = tr('Статистика персонажа', 'Character statistics');
  if (!stats?.record) {
    return `<div class="cs-report cs-empty-state"><strong>${escape(title)}</strong><p>${escape(tr('Пока нет данных', 'No statistics yet'))}</p></div>`;
  }
  const s = stats.record;
  const hideZeros = !!opts?.hideZeros;
  const n = v => Number(v || 0).toLocaleString(ru ? 'ru-RU' : 'en-US');
  const duration = v => {
    const sec = Math.max(0, Math.floor(Number(v || 0)));
    return [Math.floor(sec / 3600), Math.floor(sec / 60) % 60, sec % 60]
      .map(x => String(x).padStart(2, '0')).join(':');
  };
  const sorted = o => Object.entries(o || {}).sort((a, b) => Number(b[1] || 0) - Number(a[1] || 0));
  const total = o => Object.values(o || {}).reduce((a, b) => a + Number(b || 0), 0);

  const currMeta = new Map(CS_CURRENCIES.map(([en, ruName, tier, tint], idx) => [en, { en, ru: ruName, tier, tint, order: idx }]));
  const formatCurrency = key => {
    const m = currMeta.get(key);
    return {
      main: ru ? (m?.ru || key) : key,
      sub: ru && m?.ru && m.ru !== key ? key : '',
      tier: m?.tier || 'common',
      tint: m?.tint || 'var(--muted)',
      order: m?.order ?? 999,
    };
  };

  const validDeathAreas = Object.entries(s.deathAreas || {}).filter(([k, v]) => {
    const key = String(k || '').trim();
    return Number(v || 0) > 0 && key && key !== '0' && key !== '-' && key.toLowerCase() !== 'null';
  }).sort((a, b) => b[1] - a[1]);
  const topMap = sorted(s.maps)[0];
  const topMapLabel = topMap ? `${escape(topMap[0])} × ${n(topMap[1])}` : '—';

  const deathKindLabel = k => {
    const key = String(k || '').trim().toLowerCase();
    if (key === '0' || key === 'hit' || key === 'normal') return tr('Удар', 'Hit');
    if (key === '1' || key === 'degen') return tr('Постепенный урон', 'DoT / Degen');
    if (!key) return tr('Неизвестно', 'Unknown');
    return k;
  };
  const topDeathArea = validDeathAreas[0];
  const normalizedDeathKinds = new Map();
  for (const [k, v] of Object.entries(s.deathKinds || {})) {
    const cnt = Number(v || 0);
    if (cnt <= 0) continue;
    const lbl = deathKindLabel(k);
    normalizedDeathKinds.set(lbl, (normalizedDeathKinds.get(lbl) || 0) + cnt);
  }
  const topDeathKind = [...normalizedDeathKinds.entries()].sort((a, b) => b[1] - a[1])[0];

  let mostDeathsHtml = '—';
  if (topDeathArea) {
    mostDeathsHtml = `${escape(topDeathArea[0])} × ${n(topDeathArea[1])}`;
    if (topDeathKind) mostDeathsHtml += ` <span class="cs-sep">·</span> <span class="cs-kind-chip">${escape(topDeathKind[0])} × ${n(topDeathKind[1])}</span>`;
  } else if (Number(s.deaths || 0) > 0) {
    mostDeathsHtml = escape(tr('Неизвестная зона', 'Unknown area'));
    if (topDeathKind) mostDeathsHtml += ` <span class="cs-sep">·</span> <span class="cs-kind-chip">${escape(topDeathKind[0])} × ${n(topDeathKind[1])}</span>`;
  }

  const recentList = (s.recentSessions || []).filter(x => Number(x) >= 0).slice(0, 6);
  const recentHtml = recentList.length
    ? recentList.map(sec => `<span class="cs-pill" title="${escape(duration(sec))}">${escape(csFormatPlaytime(sec, language))}</span>`).join('')
    : '<span class="cs-muted">—</span>';

  const mtxHtml = !stats.mtxEnabled
    ? `<span class="cs-pill muted">${escape(tr('Дроп MTX выключен', 'MTX drops disabled'))}</span>`
    : stats.total > 0
      ? `<span class="cs-mtx-progress"><strong>${n(stats.owned)} / ${n(stats.total)}</strong><progress aria-label="MTX" value="${Number(stats.owned || 0)}" max="${Number(stats.total || 1)}"></progress></span>`
      : `<span class="cs-pill muted">${escape(tr('Каталог пуст', 'Empty catalog'))}</span>`;

  const kpi = (label, value, sub, cls = '') => `
    <div class="cs-kpi ${cls}">
      <span class="cs-kpi-lbl">${escape(label)}</span>
      <strong class="cs-kpi-val">${value}</strong>
      ${sub ? `<span class="cs-kpi-sub">${escape(sub)}</span>` : ''}
    </div>`;

  // Currencies: non-zero first (sorted by rarity order then count), then dimmed zeros.
  const allCurrKeys = new Set([...CS_CORE_CURRENCIES, ...Object.keys(s.currency || {})]);
  const currRows = [...allCurrKeys].map(key => {
    const count = Number((s.currency || {})[key] || 0);
    const meta = formatCurrency(key);
    return { key, count, ...meta };
  }).sort((a, b) => {
    if ((a.count > 0) !== (b.count > 0)) return b.count > 0 ? 1 : -1;
    if (a.order !== b.order) return a.order - b.order;
    if (b.count !== a.count) return b.count - a.count;
    return a.key.localeCompare(b.key);
  });
  const visibleCurrRows = hideZeros ? currRows.filter(c => c.count > 0) : currRows;
  const zeroCurrCount = currRows.filter(c => c.count === 0).length;
  const currIconsMap = stats.currencyIcons || {};

  const currCardsHtml = visibleCurrRows.length === 0
    ? `<div class="cs-empty-inline">${escape(tr('Валюта ещё не подобрана', 'No currency picked up yet'))}</div>`
    : `<div class="cs-curr-grid">${visibleCurrRows.map(c => {
        const iconData = currIconsMap[c.key];
        const icoEl = iconData && /^data:image\/png;base64,[a-z0-9+/=]+$/i.test(iconData)
          ? `<img class="cs-curr-ico" src="${iconData}" alt="">`
          : `<span class="cs-curr-ico-svg">${csCurrGlyph(c.tint)}</span>`;
        const cardCls = [
          'cs-curr-card',
          c.count === 0 ? 'cs-curr-zero' : 'cs-curr-nonzero',
          c.count > 0 && c.tier === 'mirror' ? 'cs-curr-mirror' : '',
          c.count > 0 && c.tier === 'rare' ? 'cs-curr-rare' : '',
        ].filter(Boolean).join(' ');
        return `<div class="${cardCls}">
          <div class="cs-curr-left">
            <span class="cs-curr-frame">${icoEl}</span>
            <div class="cs-curr-names">
              <span class="cs-curr-main">${escape(c.main)}</span>
              ${c.sub ? `<span class="cs-curr-sub">${escape(c.sub)}</span>` : ''}
            </div>
          </div>
          <strong class="cs-curr-num">${n(c.count)}</strong>
        </div>`;
      }).join('')}</div>`;

  // Kills by type: PoE rarity colors + stacked distribution bar
  const killDefs = [
    ['normal', tr('Обычные', 'Normal'), 'kill-normal', 'var(--poe-normal)'],
    ['magic', tr('Магические', 'Magic'), 'kill-magic', 'var(--info)'],
    ['rare', tr('Редкие', 'Rare'), 'kill-rare', 'var(--poe-rare)'],
    ['unique', tr('Уникальные', 'Unique'), 'kill-unique', 'var(--poe-unique)'],
    ['map_boss', tr('Боссы зон и карт', 'Area & map bosses'), 'kill-boss', 'var(--accent)'],
    ['league_boss', tr('Боссы лиг', 'League bosses'), 'kill-league', 'var(--poe-abyss)'],
    ['pinnacle', tr('Вершинные', 'Pinnacle'), 'kill-pinnacle', 'var(--danger-hi)'],
    ['uber', tr('Убер', 'Uber'), 'kill-uber', 'var(--danger)'],
  ];
  const ktTotal = Math.max(0, killDefs.reduce((acc, [k]) => acc + Number((s.killTypes || {})[k] || 0), 0));
  const killBarHtml = ktTotal > 0
    ? `<div class="cs-kill-bar" role="img" aria-label="${escape(tr('Распределение убийств', 'Kill distribution'))}">
        ${killDefs.map(([k, label, , color]) => {
          const v = Number((s.killTypes || {})[k] || 0);
          if (v <= 0) return '';
          const pct = Math.max(1.5, Math.round(v * 1000 / ktTotal) / 10);
          return `<span class="cs-kill-seg" style="width:${pct}%;background:${color}" title="${escape(label)}: ${n(v)} (${pct}%)"></span>`;
        }).join('')}
      </div>`
    : '';
  const killCardsHtml = `<div class="cs-kills-grid">${killDefs.map(([k, label, cls, color]) => {
    const v = Number((s.killTypes || {})[k] || 0);
    const pct = ktTotal > 0 && v > 0 ? `${(v * 100 / ktTotal).toFixed(1)}%` : '';
    return `<div class="cs-kill-card ${cls} ${v === 0 ? 'is-zero' : ''}" style="--k-color:${color}">
      <div class="cs-kill-head"><span class="cs-kill-dot" style="background:${color}"></span><span class="cs-kill-lbl">${escape(label)}</span></div>
      <div class="cs-kill-foot"><strong class="cs-kill-val">${n(v)}</strong>${pct ? `<span class="cs-kill-pct">${pct}</span>` : ''}</div>
    </div>`;
  }).join('')}</div>`;

  // Unique drops: rarest unique showcase + tier grid
  const uniqTotal = total(s.uniques);
  const rarestName = String(s.rarest || '').trim();
  const rarestIcon = stats.rarestIcon && /^data:image\/png;base64,[a-z0-9+/=]+$/i.test(stats.rarestIcon)
    ? `<img class="cs-rarest-img" src="${stats.rarestIcon}" alt="">`
    : `<span class="cs-rarest-svg"><svg viewBox="0 0 24 24" fill="none" stroke="var(--poe-unique)" stroke-width="1.6"><path d="M12 3l2.6 5.6 6.1.7-4.5 4.2 1.2 6L12 16.5 6.6 19.5l1.2-6L3.3 9.3l6.1-.7z"/></svg></span>`;
  const rarestCard = `<div class="cs-rarest-card ${rarestName ? 'has-rarest' : ''}">
    <div class="cs-rarest-left">
      <div class="cs-rarest-frame">${rarestIcon}</div>
      <div>
        <div class="cs-rarest-kicker">${escape(tr('Редчайшая находка', 'Rarest drop'))}</div>
        <div class="cs-rarest-name">${escape(rarestName || '—')}</div>
      </div>
    </div>
    <div class="cs-rarest-right">
      <span class="cs-rarest-lbl">${escape(tr('Всего уников', 'Total uniques'))}</span>
      <strong class="cs-rarest-total">${n(uniqTotal)}</strong>
    </div>
  </div>`;
  const uniqTierDefs = [
    ['T0', 'var(--poe-gold)'], ['T1', 'var(--poe-unique)'], ['T2', 'var(--info)'], ['T3+', 'var(--muted)'], ['?', 'var(--text-dim)'],
  ];
  const uniqGridHtml = `<div class="cs-tier-grid">${uniqTierDefs.map(([tier, col]) => {
    const cnt = Number((s.uniques || {})[tier] || 0);
    return `<div class="cs-tier-tile ${cnt === 0 ? 'is-zero' : ''}" style="--t-col:${col}">
      <span>${tier}</span><strong>${n(cnt)}</strong>
    </div>`;
  }).join('')}</div>`;

  // Crafts grid
  const craftEntries = sorted(s.crafts);
  const craftsHtml = craftEntries.length === 0
    ? `<div class="cs-empty-inline">${escape(tr('Валюта для крафта ещё не применялась', 'No currency crafts recorded yet'))}</div>`
    : `<div class="cs-curr-grid">${craftEntries.map(([k, v]) => {
        const cm = formatCurrency(k);
        const iconData = currIconsMap[k];
        const icoEl = iconData && /^data:image\/png;base64,[a-z0-9+/=]+$/i.test(iconData)
          ? `<img class="cs-curr-ico" src="${iconData}" alt="">`
          : `<span class="cs-curr-ico-svg">${csCurrGlyph(cm.tint)}</span>`;
        return `<div class="cs-curr-card cs-curr-nonzero">
          <div class="cs-curr-left">
            <span class="cs-curr-frame">${icoEl}</span>
            <div class="cs-curr-names">
              <span class="cs-curr-main">${escape(cm.main)}</span>
              ${cm.sub ? `<span class="cs-curr-sub">${escape(cm.sub)}</span>` : ''}
            </div>
          </div>
          <strong class="cs-curr-num">${n(v)}</strong>
        </div>`;
      }).join('')}</div>`;

  // Completed challenges
  const compList = stats.completed || [];
  const challengesSection = stats.challengesEnabled === false
    ? `<div class="cs-section">
        <div class="cs-sec-head"><span class="cs-sec-title">${escape(tr('Достижения отключены', 'Challenges disabled'))}</span></div>
      </div>`
    : `<div class="cs-section">
        <div class="cs-sec-head">
          <span class="cs-sec-title">${escape(tr('Выполненные достижения', 'Completed challenges'))}</span>
          <span class="cs-sec-badge">${n(compList.length)}</span>
        </div>
        ${compList.length
          ? `<div class="cs-ch-pills">${compList.map(c => `<span class="cs-ch-pill">${escape((ru ? c.titleRu : c.titleEn) || c.titleEn || c.titleRu)}</span>`).join('')}</div>`
          : `<div class="cs-empty-inline">${escape(tr('Пока нет выполненных достижений', 'No completed challenges yet'))}</div>`}
      </div>`;

  const zeroToggleHtml = zeroCurrCount > 0
    ? `<button type="button" class="cs-zero-btn ${hideZeros ? 'active' : ''}" data-cs-zeros="${hideZeros ? '1' : '0'}" aria-pressed="${hideZeros}">
        ${escape(hideZeros ? tr(`Показать нули (${zeroCurrCount})`, `Show zeros (${zeroCurrCount})`) : tr('Скрыть нули', 'Hide zeros'))}
      </button>`
    : '';

  return `<div class="cs-report">
    <div class="cs-hero">
      <div class="cs-hero-left">
        <span class="cs-hero-title">${escape(title)}</span>
        <span class="cs-sep">·</span>
        <strong class="cs-hero-char">${escape(s.name)}</strong>
      </div>
      <span class="cs-status-pill ${s.online ? 'online' : 'offline'}">
        <span class="cs-dot"></span>${escape(s.online ? tr('В игре', 'Online') : tr('Вне игры', 'Offline'))}
      </span>
    </div>

    <div class="cs-kpi-grid">
      ${kpi(tr('В игре всего', 'Total playtime'), escape(csFormatPlaytime(s.seconds, language)), s.seconds > 0 ? duration(s.seconds) : '00:00:00', 'cs-kpi-gold')}
      ${kpi(tr('Сессии', 'Sessions'), n(s.sessions))}
      ${kpi(tr('Убийства', 'Kills'), n(s.kills), '', 'cs-kpi-accent')}
      ${kpi(tr('Смерти', 'Deaths'), n(s.deaths), '', Number(s.deaths || 0) > 0 ? 'cs-kpi-danger' : '')}
      ${kpi(tr('Без смертей / рекорд', 'Kill streak / best'), `${n(s.streak)} / ${n(s.bestStreak)}`)}
      ${kpi(tr('Любимая карта', 'Favourite map'), topMapLabel)}
    </div>

    <div class="cs-meta-strip">
      <div class="cs-meta-item"><span class="cs-meta-lbl">${escape(tr('Последние сессии', 'Recent sessions'))}</span><div class="cs-meta-val">${recentHtml}</div></div>
      <div class="cs-meta-item"><span class="cs-meta-lbl">${escape(tr('Смерти чаще всего', 'Most deaths'))}</span><div class="cs-meta-val">${mostDeathsHtml}</div></div>
      <div class="cs-meta-item"><span class="cs-meta-lbl">MTX · ${escape(tr('Аккаунт', 'Account'))}</span><div class="cs-meta-val">${mtxHtml}</div></div>
    </div>

    <div class="cs-section">
      <div class="cs-sec-head">
        <div class="cs-sec-title-group">
          <span class="cs-sec-title">${escape(tr('Подобранная валюта', 'Currency picked up'))}</span>
          <span class="cs-sec-badge gold">${n(total(s.currency))}</span>
        </div>
        ${zeroToggleHtml}
      </div>
      ${currCardsHtml}
    </div>

    <div class="cs-section">
      <div class="cs-sec-head">
        <span class="cs-sec-title">${escape(tr('Убийства по типу', 'Kills by type'))}</span>
        <span class="cs-sec-badge">${n(ktTotal)}</span>
      </div>
      ${killBarHtml}
      ${killCardsHtml}
    </div>

    <div class="cs-section">
      <div class="cs-sec-head">
        <span class="cs-sec-title">${escape(tr('Уникальные находки', 'Unique drops'))}</span>
        <span class="cs-sec-badge">${n(uniqTotal)}</span>
      </div>
      ${rarestCard}
      ${uniqGridHtml}
      <div class="cs-tier-note">${escape(tr('Расчётные тиры по базовому весу · T0 ≤ 0.003 · T1 ≤ 0.02 · T2 ≤ 0.08 · T3+ > 0.08 · ? нет веса', 'Estimated tiers by base weight · T0 ≤ 0.003 · T1 ≤ 0.02 · T2 ≤ 0.08 · T3+ > 0.08 · ? unknown weight'))}</div>
    </div>

    <div class="cs-section">
      <div class="cs-sec-head">
        <span class="cs-sec-title">${escape(tr('Крафт по валюте', 'Crafts by currency'))}</span>
        <span class="cs-sec-badge">${n(total(s.crafts))}</span>
      </div>
      ${craftsHtml}
    </div>

    ${challengesSection}
  </div>`;
}

// Shared two-tab Character Inspector Modal (Equipment & Build first by default, Statistics second)
function bsRenderSocketsHtml(sockets, links, escape) {
  if (!sockets || sockets.length === 0) return '';
  const groups = [];
  let idx = 0;
  const lnk = links && links.length > 0 ? links : sockets.map(() => 1);
  for (const sz of lnk) {
    if (idx >= sockets.length) break;
    const take = Math.min(Math.max(1, sz), sockets.length - idx);
    const seg = [];
    for (let k = 0; k < take; k++) {
      const col = sockets[idx++];
      seg.push(`<span class="ld-sock ld-sock-${escape(col)}">${escape(col)}</span>`);
    }
    groups.push(seg.join('<span class="ld-link-bar">-</span>'));
  }
  while (idx < sockets.length) {
    const col = sockets[idx++];
    groups.push(`<span class="ld-sock ld-sock-${escape(col)}">${escape(col)}</span>`);
  }
  return `<div class="ld-sockets">${groups.join('<span style="width:6px;display:inline-block"></span>')}</div>`;
}

function bsRenderPoeTooltipHtml(item, slotNames, icoFn, icoKindFn, tr, escape) {
  if (!item) return '';
  const rarCls = 'poe-rarity-' + (item.rarity || 'normal').toLowerCase();
  const slotLabel = slotNames[item.slotKey] || item.slotKey;
  const showName = item.name && item.name.toLowerCase() !== (item.baseName || '').toLowerCase();
  const badges = [];
  if (item.itemLevel) badges.push(`iLvl ${item.itemLevel}`);
  if (item.quality > 0) badges.push(`+${item.quality}% ${tr('качества', 'Qual')}`);
  if (item.synthesised) badges.push(tr('Синтезировано', 'Synthesised'));
  if (item.fracturedCount > 0) badges.push(`${tr('Расколото', 'Fractured')} (${item.fracturedCount})`);
  (item.influences || []).forEach(inf => badges.push(inf));

  const secEnch = (item.enchants || []).length
    ? `<div class="poe-tt-sec">${item.enchants.map(l => `<div class="poe-mod-enchant">${escape(l)}</div>`).join('')}</div>` : '';
  const secImp = (item.implicits || []).length
    ? `<div class="poe-tt-sec">${item.implicits.map(l => `<div class="poe-mod-implicit">${escape(l)}</div>`).join('')}</div>` : '';
  const secScourge = (item.scourge || []).length
    ? `<div class="poe-tt-sec">${item.scourge.map(l => `<div class="poe-mod-scourge">${escape(l)}</div>`).join('')}</div>` : '';
  const secExp = (item.explicits || []).length
    ? `<div class="poe-tt-sec">${item.explicits.map(m => {
        const cls = m.fractured ? 'poe-mod-fractured' : m.crafted ? 'poe-mod-crafted' : 'poe-mod-explicit';
        const tag = m.fractured ? tr(' [Расколото]', ' [Fractured]') : m.crafted ? tr(' [Станок]', ' [Crafted]') : '';
        return `<div class="${cls}">${escape(m.text)}${tag ? `<span style="opacity:.75;font-size:11px">${tag}</span>` : ''}</div>`;
      }).join('')}</div>` : '';
  const secGems = (item.gems || []).length
    ? `<div class="poe-tt-sec">
        <div style="font-size:11px;color:var(--muted);margin-bottom:4px">${escape(tr('Камни в гнездах', 'Socketed Gems'))} (${item.gems.length}):</div>
        ${item.gems.map(g => `<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;font-size:12px;margin-bottom:3px">
          <span class="bs-ico-row" style="gap:5px">${icoFn(g.iconArt, 'gem', 'bs-ico-gem sm')} <span class="ld-sock ld-sock-${escape(g.colour)}" style="width:14px;height:14px;font-size:9px">${escape(g.colour)}</span>${escape(g.name)}</span>
          <span style="color:var(--muted)">${escape(tr('Ур.', 'Lvl'))} ${g.level}${g.quality > 0 ? ` / ${g.quality}%` : ''}${g.corrupted ? ` <span class="poe-mod-corrupted">${tr('Осквернено', 'Corrupted')}</span>` : ''}</span>
        </div>`).join('')}
      </div>` : '';
  const secFlags = (item.corrupted || item.mirrored)
    ? `<div class="poe-tt-sec" style="text-align:center">
        ${item.mirrored ? `<div class="poe-mod-mirrored">${tr('Отражено', 'Mirrored')}</div>` : ''}
        ${item.corrupted ? `<div class="poe-mod-corrupted">${tr('Осквернено', 'Corrupted')}</div>` : ''}
      </div>` : '';

  return `<div class="poe-tooltip ${rarCls}">
    <div class="poe-tt-hdr">
      <div style="text-align:center;margin-bottom:6px">${icoFn(item.iconArt, icoKindFn(item.itemClass), 'xl')}</div>
      <div style="font-size:11px;color:var(--muted);text-transform:uppercase">${escape(slotLabel)} · ${escape(item.itemClass || '')}</div>
      ${showName ? `<div style="font-size:15px;font-weight:800" class="${rarCls}">${escape(item.name)}</div>` : ''}
      <div style="font-size:13.5px;font-weight:600" class="${showName ? '' : rarCls}">${escape(item.baseName)}</div>
      ${badges.length ? `<div style="display:flex;justify-content:center;gap:6px;flex-wrap:wrap;margin-top:5px">${badges.map(b => `<span class="badge">${escape(b)}</span>`).join('')}</div>` : ''}
      ${item.sockets?.length ? `<div style="display:flex;justify-content:center;margin-top:6px">${bsRenderSocketsHtml(item.sockets, item.links, escape)}</div>` : ''}
    </div>
    ${secEnch}${secImp}${secScourge}${secExp}${secGems}${secFlags}
  </div>`;
}

function bsCharacterModalHtml(opts) {
  const {
    charName, loading, inspectData, snapId, modalTab = 'build', selectedItemIdx = 0,
    language, escape, icoFn, icoKindFn, statsHtml, labels,
    backdropId = 'pLdModalBackdrop', closeBtnId = 'btnPLdClose',
    checkBtnId = 'btnPLdCheckBuildModal', pobBtnId = 'btnPLdCopyPobModal',
  } = opts;
  const ru = language === 'ru';
  const tr = (a, b) => ru ? a : b;
  const closeLbl = labels?.close || tr('Закрыть', 'Close');

  if (!charName) return '';
  if (loading) {
    return `<div class="modal-backdrop" id="${backdropId}">
      <div class="modal ld-char-modal">
        <div class="modal-hdr ld-char-modal-hdr"><h3>${escape(charName)}</h3><button type="button" class="btn-sm" id="${closeBtnId}">${escape(closeLbl)}</button></div>
        <div class="modal-body ld-char-modal-body" data-bs-skel="character"><div class="u-muted u-sm ld-char-loading">${escape(labels?.loading || tr('Загрузка сборки…', 'Loading build…'))}</div></div>
      </div>
    </div>`;
  }

  const b = inspectData?.build;
  const avail = inspectData?.availableSnapshots || [];
  if (!b) {
    return `<div class="modal-backdrop" id="${backdropId}">
      <div class="modal ld-char-modal">
        <div class="modal-hdr ld-char-modal-hdr"><h3>${escape(charName)}</h3><button type="button" class="btn-sm" id="${closeBtnId}">${escape(closeLbl)}</button></div>
        <div class="modal-body ld-char-modal-body ld-char-empty">${escape(labels?.empty || tr('Персонаж не найден', 'Character not found'))}</div>
      </div>
    </div>`;
  }

  const slotNames = labels?.slotNames || {};
  const equip = b.equipment || [];
  const itemIdx = selectedItemIdx >= equip.length ? 0 : Math.max(0, selectedItemIdx);
  const selectedItem = equip[itemIdx] || null;
  const tel = b.telemetry || {};
  const ps = b.passives || {};
  const lvlShort = tr('Ур.', 'Lvl');
  const lvlDisplay = b.paragonLevel > 0 ? `100 (+${b.paragonLevel})` : b.level;
  const banditText = (() => {
    const raw = typeof b.bandit === 'string' ? b.bandit.trim() : '';
    if (raw === 'Kraityn') return tr('Крайтын', 'Kraityn');
    if (raw === 'Alira') return tr('Алира', 'Alira');
    if (raw === 'Oak') return tr('Дуб', 'Oak');
    if (raw === 'None') return tr('Убить всех (Эрамир)', 'Kill All (Eramir)');
    return tr('Нет данных в снимке', 'Not recorded in snapshot');
  })();
  const pobParagonHint = b.paragonLevel > 0
    ? tr(
        `В PoB XML уровень ограничен 1–100; дополнительные уровни Paragon (+${b.paragonLevel}) добавлены в заметки сборки.`,
        `PoB XML clamps character level to 1–100; Paragon super-levels (+${b.paragonLevel}) are exported in Build Notes.`
      )
    : tr(
        'Экспорт PoB включает выбор разбойника из снимка; для старых снимков без данных указывается «Убить всех» с пометкой.',
        'PoB export includes the snapshot bandit choice; older snapshots without bandit data default to Kill All with a note.'
      );
  const vitalsLine = (b.liveMaxLife || b.liveMaxEnergyShield)
    ? `<span class="badge danger">${tr('Здоровье', 'Life')}: ${Number(b.liveMaxLife || 0).toLocaleString()}</span> <span class="badge info">${tr('Энергощит', 'ES')}: ${Number(b.liveMaxEnergyShield || 0).toLocaleString()}</span>`
    : '';

  const tmPills = [
    `<button type="button" class="ld-tm-pill ${snapId === 'live' ? 'active' : ''}" data-ld-snap="live">${escape(labels?.tmLive || tr('Сейчас (Live)', 'Live'))}</button>`,
    ...avail.map(s => {
      const lbl = ru ? (s.label || s.labelEn) : (s.labelEn || s.label);
      const lvl = s.paragonLevel > 0 ? `100(+${s.paragonLevel})` : s.level;
      return `<button type="button" class="ld-tm-pill ${snapId === s.id ? 'active' : ''}" data-ld-snap="${escape(s.id)}">${escape(lbl)} · ${escape(lvlShort)} ${lvl}</button>`;
    }),
  ].join('');

  const bySlot = {};
  equip.forEach((it, idx) => { (bySlot[it.slotKey] = bySlot[it.slotKey] || []).push({ it, idx }); });
  const rarKey = it => { const r = String(it.rarity || '').toLowerCase(); return r === 'unique' ? 'r-unique' : r === 'rare' ? 'r-rare' : r === 'magic' ? 'r-magic' : ''; };
  const pdSockets = (sockets, links) => {
    if (!sockets || !sockets.length) return '';
    const lnk = links && links.length ? links : sockets.map(() => 1);
    let i = 0; const out = [];
    for (const sz of lnk) {
      for (let k = 0; k < sz && i < sockets.length; k++, i++) {
        if (k > 0) out.push('<b></b>');
        out.push(`<i class="${escape(sockets[i])}"></i>`);
      }
    }
    while (i < sockets.length) out.push(`<i class="${escape(sockets[i++])}"></i>`);
    return `<span class="pd-sock">${out.join('')}</span>`;
  };
  const pdCell = (key, nth = 0, cls = '') => {
    const label = slotNames[key] || key;
    const e = (bySlot[key] || [])[nth];
    if (!e) return `<div class="pd-slot empty ${cls}" title="${escape(label)}"><span class="pd-lbl">${escape(label)}</span></div>`;
    const it = e.it;
    return `<div class="pd-slot ${rarKey(it)} ${cls} ${e.idx === itemIdx ? 'selected' : ''}" data-ld-item-idx="${e.idx}" title="${escape(it.name || it.baseName)}">
      ${icoFn(it.iconArt, icoKindFn(it.itemClass), 'pd-img')}
      ${pdSockets(it.sockets, it.links)}
    </div>`;
  };
  const spacer = '<div></div>';
  const hasSwap = (bySlot.Weapon2 || bySlot.Offhand2);
  const flasks = (bySlot.Flask || []).slice().sort((a, b) => (a.it.x ?? 0) - (b.it.x ?? 0));
  const jewels = bySlot.PassiveJewel || [];
  const pdFlaskCell = e => `<div class="pd-slot ${rarKey(e.it)} ${e.idx === itemIdx ? 'selected' : ''}" data-ld-item-idx="${e.idx}" title="${escape(e.it.name || e.it.baseName)}">${icoFn(e.it.iconArt, 'flask', 'pd-img')}</div>`;
  const dollHtml = `<div class="pd-wrap">
    <div class="pd-doll">
      ${pdCell('Weapon1')}${pdCell('Helmet')}${pdCell('Offhand1')}
      ${pdCell('Ring1')}${pdCell('BodyArmour')}${pdCell('Amulet')}
      ${pdCell('Gloves')}${pdCell('Belt')}${pdCell('Boots')}
      ${pdCell('Ring2')}${spacer}${pdCell('Ring3')}
      ${hasSwap ? `${pdCell('Weapon2')}${spacer}${pdCell('Offhand2')}` : ''}
    </div>
    ${flasks.length ? `<div class="pd-flasks">${flasks.map(pdFlaskCell).join('')}</div>` : ''}
    ${jewels.length ? `<div class="pd-flasks">${jewels.map(e => `<div class="pd-slot ${rarKey(e.it)} ${e.idx === itemIdx ? 'selected' : ''}" style="width:52px;height:52px" data-ld-item-idx="${e.idx}" title="${escape(e.it.name || e.it.baseName)}">${icoFn(e.it.iconArt, 'jewel', 'pd-img')}</div>`).join('')}</div>` : ''}
  </div>`;

  const equipHtml = equip.length === 0
    ? `<div style="color:var(--muted);font-size:12.5px">—</div>`
    : `<div class="pd-layout">${dollHtml}<div>${bsRenderPoeTooltipHtml(selectedItem, slotNames, icoFn, icoKindFn, tr, escape)}</div></div>
      <details class="pd-list"><summary>${escape(tr('Список экипировки', 'Equipment list'))} (${equip.length})</summary><div class="ld-equip-grid">${equip.map((it, idx) => {
        const rarCls = 'poe-rarity-' + (it.rarity || 'normal').toLowerCase();
        const slotLabel = slotNames[it.slotKey] || it.slotKey;
        const slotSub = it.slotKey === 'Flask' ? ` #${(it.x ?? 0) + 1}` : it.slotKey === 'PassiveJewel' ? ` #${idx + 1}` : '';
        const tags = [];
        if (it.corrupted) tags.push(`<span class="u-tone-danger">${tr('Осквернено', 'Corrupted')}</span>`);
        if (it.synthesised) tags.push(`<span class="u-tone-info">${tr('Синтезировано', 'Synth')}</span>`);
        if (it.fracturedCount > 0) tags.push(`<span class="u-tone-gold">${tr('Расколото', 'Frac')}</span>`);
        (it.influences || []).forEach(inf => tags.push(`<span class="u-tone-influence">${escape(inf)}</span>`));
        return `<div class="ld-item-card ${rarCls} ${idx === itemIdx ? 'selected' : ''}" data-ld-item-idx="${idx}">
          <div class="ld-item-slot">${escape(slotLabel + slotSub)}</div>
          <div class="ld-item-name ${rarCls}">${escape(it.name || it.baseName)}</div>
          ${it.name && it.name !== it.baseName ? `<div class="ld-item-base">${escape(it.baseName)}</div>` : ''}
          ${tags.length ? `<div style="font-size:10.5px;display:flex;gap:5px;flex-wrap:wrap">${tags.join(' · ')}</div>` : ''}
          ${bsRenderSocketsHtml(it.sockets, it.links, escape)}
        </div>`;
      }).join('')}</div></details>`;

  const skillGroups = b.skillGroups || [];
  const skillsHtml = skillGroups.length === 0
    ? `<div style="color:var(--muted);font-size:12.5px">—</div>`
    : `<div class="grid-2">${skillGroups.map(grp => {
        const slotLbl = slotNames[grp.slotKey] || grp.slotKey;
        return `<div class="portal-card" style="padding:10px 12px">
          <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px">
            <strong style="font-size:13px;color:var(--accent)">${escape(grp.mainGem || slotLbl)}</strong>
            <span class="badge">${escape(slotLbl)} · ${grp.linkCount}L</span>
          </div>
          <div style="display:flex;flex-direction:column;gap:3px">
            ${(grp.gems || []).map(g => `<div style="display:flex;justify-content:space-between;font-size:12px">
              <span class="bs-ico-row" style="gap:5px">${icoFn(g.iconArt, 'gem', 'bs-ico-gem sm')}<span class="ld-sock ld-sock-${escape(g.colour)}" style="width:14px;height:14px;font-size:9px">${escape(g.colour)}</span>${escape(g.name)}${g.isSupport ? ' <span style="color:var(--muted);font-size:10.5px">(Support)</span>' : ''}</span>
              <span style="color:var(--muted)">${g.level}/${g.quality}%</span>
            </div>`).join('')}
          </div>
        </div>`;
      }).join('')}</div>`;

  const killsCount = Number(inspectData?.stats?.record?.kills ?? tel.totalKills ?? 0);
  const statsBadge = b.isOnline
    ? `<span class="ld-mtab-badge online">${escape(tr('В игре', 'Online'))}</span>`
    : `<span class="ld-mtab-badge">${killsCount.toLocaleString(ru ? 'ru-RU' : 'en-US')}</span>`;

  const hdrSummaryHtml = `<div class="ld-hdr-summary">
    <span class="ld-hdr-sum-item">${icoFn(inspectData?.mainSkillIcon, 'gem', 'bs-ico-gem sm')}<span>${escape(tr('Навык', 'Main skill'))}:</span> <strong>${escape(b.mainSkill || '—')}</strong></span>
    <span class="ld-hdr-sep" aria-hidden="true">·</span>
    <span class="ld-hdr-sum-item"><span>${escape(tr('Дерево / Атлас', 'Tree / Atlas'))}:</span> <strong>${ps.allocatedCount || 0} · ${ps.atlasAllocatedCount || 0}/${ps.atlasPoints || 0}</strong></span>
    <span class="ld-hdr-sep" aria-hidden="true">·</span>
    <span class="ld-hdr-sum-item"><span>${escape(tr('Убийства / Смерти', 'Kills / Deaths'))}:</span> <strong>${Number(tel.totalKills || 0).toLocaleString()} / ${Number(tel.deaths || 0).toLocaleString()}</strong></span>
    <span class="ld-hdr-sep" aria-hidden="true">·</span>
    <span class="ld-hdr-sum-item"><span>${escape(tr('В игре', 'Playtime'))}:</span> <strong>${escape(csFormatPlaytime(tel.playtimeSeconds, language))}</strong> · <span>${escape(tr('Карты', 'Maps'))}:</span> <strong>${Number(tel.mapsCompleted || 0).toLocaleString()}</strong></span>
  </div>`;

  const buildBodyHtml = `
    <div class="portal-card" style="margin-bottom:12px">
      <div class="portal-card-hdr"><div class="portal-card-title">${escape(tr('Экипировка и самоцветы', 'Equipment & Jewels'))}</div></div>
      ${equipHtml}
    </div>

    <div class="portal-card" style="margin-bottom:12px">
      <div class="portal-card-hdr"><div class="portal-card-title">${escape(tr('Связки камней', 'Skill Links'))}</div></div>
      ${skillsHtml}
    </div>

    <div class="portal-card">
      <div class="portal-card-hdr">
        <div class="portal-card-title">${escape(tr('Дерево пассивных умений и Атлас', 'Passive Tree & Atlas'))}</div>
        <span class="badge">${escape(tr(`Узлов: ${ps.allocatedCount || 0} · Кластер: ${ps.clusterCount || 0} · Мастерства: ${ps.masteryCount || 0}`, `Nodes: ${ps.allocatedCount || 0} · Cluster: ${ps.clusterCount || 0} · Masteries: ${ps.masteryCount || 0}`))}</span>
      </div>
      <div style="display:flex;flex-direction:column;gap:10px">
        ${(ps.ascendancyNodeNames || []).length ? `<div><div style="font-size:11.5px;color:var(--muted);margin-bottom:4px">${escape(tr('Восхождение', 'Ascendancy'))}: ${escape(ps.ascendancyName || '')}</div><div class="ld-passive-pills">${ps.ascendancyNodeNames.map(n => `<span class="ld-passive-pill asc">${escape(n)}</span>`).join('')}</div></div>` : ''}
        ${(ps.keystones || []).length ? `<div><div style="font-size:11.5px;color:var(--muted);margin-bottom:4px">${escape(tr('Ключевые пассивные умения', 'Keystones'))}</div><div class="ld-passive-pills">${ps.keystones.map(k => `<span class="ld-passive-pill keystone">${escape(k.name)}</span>`).join('')}</div></div>` : ''}
        ${(ps.notables || []).length ? `<div><div style="font-size:11.5px;color:var(--muted);margin-bottom:4px">${escape(tr('Значимые умения', 'Notables'))} (${ps.notables.length})</div><div class="ld-passive-pills">${ps.notables.map(n => `<span class="ld-passive-pill">${escape(n.name)}</span>`).join('')}</div></div>` : ''}
        <div style="font-size:12px;color:var(--muted);display:flex;gap:14px;flex-wrap:wrap">
          <span><strong>${escape(tr('Выбор разбойника', 'Bandit choice'))}:</strong> ${escape(banditText)}</span>
          <span><strong>${escape(tr('Пантеон', 'Pantheon'))}:</strong> ${escape(ps.pantheonMajor || tr('Нет', 'None'))} / ${escape(ps.pantheonMinor || tr('Нет', 'None'))}</span>
          <span><strong>${escape(tr('Атлас', 'Atlas'))}:</strong> ${ps.atlasAllocatedCount || 0} / ${ps.atlasPoints || 0}</span>
        </div>
        <div class="field-hint">${escape(pobParagonHint)}</div>
      </div>
    </div>`;

  const statsBodyHtml = `
    <div class="portal-card">
      ${snapId === 'live' ? '' : `<div class="cs-snap-note">${escape(tr('Показана живая статистика персонажа на текущий момент', 'Showing current live character statistics'))}</div>`}
      ${statsHtml}
    </div>`;

  return `<div class="modal-backdrop" id="${backdropId}">
    <div class="modal ld-char-modal">
      <div class="modal-hdr ld-char-modal-hdr">
        <div class="ld-char-hdr-main">
          <div class="ld-char-hdr-top">
            ${b.isOnline ? '<span class="ld-online-dot"></span>' : ''}
            <h3>${escape(b.name)}</h3>
            <span class="badge">${escape(b.account)}</span>
            <span class="badge ok">${escape(b.ascendancyName || b.className)} · ${escape(lvlShort)} ${lvlDisplay}</span>
            <span class="badge">${escape(b.league)}</span>
            ${vitalsLine}
          </div>
          ${hdrSummaryHtml}
        </div>
        <div class="ld-char-hdr-actions">
          <button type="button" class="btn" id="${checkBtnId}">${escape(tr('Проверить билд', 'Check Build'))}</button>
          <button type="button" class="btn primary" id="${pobBtnId}">${escape(tr('Копировать PoB', 'Copy PoB'))}</button>
          <button type="button" class="btn-sm" id="${closeBtnId}">${escape(closeLbl)}</button>
        </div>
      </div>
      <div class="ld-modal-bar">
        <div class="ld-modal-tabs" role="tablist">
          <button type="button" class="ld-modal-tab ${modalTab === 'build' ? 'active' : ''}" data-ld-mtab="build" role="tab" aria-selected="${modalTab === 'build'}">${escape(tr('Экипировка и билд', 'Equipment & Build'))}</button>
          <button type="button" class="ld-modal-tab ${modalTab === 'stats' ? 'active' : ''}" data-ld-mtab="stats" role="tab" aria-selected="${modalTab === 'stats'}">${escape(tr('Статистика', 'Statistics'))}${statsBadge}</button>
        </div>
        <div class="ld-timemachine-inline">
          <span class="ld-tm-lbl">${escape(tr('Снимок:', 'Time Machine:'))}</span>
          ${tmPills}
        </div>
      </div>
      <div class="bsu-modal-pob-strip">
        <span><strong>${escape(tr('Выбор разбойника', 'Bandit choice'))}:</strong> ${escape(banditText)}${!b.bandit ? ` <span class="bsu-pob-assumption">${escape(tr('Старый снимок: в PoB «Убить всех»', 'Legacy snapshot: Kill All in PoB'))}</span>` : ''}</span>
        <span><strong>${escape(tr('PoB уровень', 'PoB level'))}:</strong> ${b.paragonLevel > 0 ? escape(tr(`XML макс. 100 · Paragon +${b.paragonLevel} в заметках`, `XML max 100 · Paragon +${b.paragonLevel} in Build Notes`)) : escape(tr(`XML ур. ${Math.min(100, Number(b.level || 1))}`, `XML lvl ${Math.min(100, Number(b.level || 1))}`))}</span>
      </div>
      <div class="modal-body ld-char-modal-body">
        ${modalTab === 'stats' ? statsBodyHtml : buildBodyHtml}
      </div>
    </div>
  </div>`;
}
