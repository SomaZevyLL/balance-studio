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

function csArt(el, art, kind, cls, size, data) {
  const embedded = typeof data === 'string' && /^data:image\/png;base64,[a-z0-9+/=]+$/i.test(data);
  const sprites = typeof window === 'object' ? window.bsSprites : null;
  if (el === bsDom.el && sprites && !embedded) return sprites.image(art, { kind, cls, size });
  const src = embedded ? data : sprites?.url(art);
  if (!src) return el('svg', { viewBox: '0 0 24 24', class: cls, 'aria-hidden': 'true', fill: 'none', stroke: 'currentColor', 'stroke-width': 1.6 },
    el('path', { d: kind === 'currency' ? 'M12 3a9 9 0 1 0 0 18 9 9 0 1 0 0-18m0 4 4 5-4 5-4-5Z' : 'M12 2 22 10 12 22 2 10ZM2 10h20L12 2Z' }));
  const img = el('img', { class: cls, src, width: size, height: size, loading: 'lazy', decoding: 'async', alt: '', 'data-kind': kind });
  if (el === bsDom.el) img.addEventListener('error', () => img.replaceWith(sprites.glyph(kind, size)), { once: true });
  return img;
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
  return String(characterStatsView(stats, language, opts, bsDom.html));
}

function characterStatsView(stats, language, opts, el = bsDom.el) {
  const ru = language === 'ru';
  const tr = (a, b) => ru ? a : b;
  const title = tr('Статистика персонажа', 'Character statistics');
  if (!stats?.record) {
    return el('div', 'cs-report cs-empty-state', el('strong', null, title), el('p', null, tr('Пока нет данных', 'No statistics yet')));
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
  const topMapLabel = topMap ? `${topMap[0]} × ${n(topMap[1])}` : '—';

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

  const mostDeaths = topDeathArea || Number(s.deaths || 0) > 0
    ? [topDeathArea ? topDeathArea[0] + ' × ' + n(topDeathArea[1]) : tr('Неизвестная зона', 'Unknown area'),
      topDeathKind && [el('span', 'cs-sep', '·'), el('span', 'cs-kind-chip', topDeathKind[0] + ' × ' + n(topDeathKind[1]))]]
    : '—';
  const recent = (s.recentSessions || []).filter(sec => Number(sec) >= 0).slice(0, 6);
  const sessions = recent.length
    ? recent.map(sec => el('span', { class: 'cs-pill', title: duration(sec) }, csFormatPlaytime(sec, language)))
    : el('span', 'cs-muted', '—');
  const mtx = !stats.mtxEnabled
    ? el('span', 'cs-pill muted', tr('Дроп MTX выключен', 'MTX drops disabled'))
    : stats.total > 0
      ? el('span', 'cs-mtx-progress', el('strong', null, n(stats.owned) + ' / ' + n(stats.total)),
          el('progress', { 'aria-label': 'MTX', value: Number(stats.owned || 0), max: Number(stats.total || 1) }))
      : el('span', 'cs-pill muted', tr('Каталог пуст', 'Empty catalog'));
  const kpi = (label, value, sub, cls = '') => el('div', 'cs-kpi ' + cls,
    el('span', 'cs-kpi-lbl', label), el('strong', 'cs-kpi-val', value), sub && el('span', 'cs-kpi-sub', sub));
  const meta = (label, value) => el('div', 'cs-meta-item', el('span', 'cs-meta-lbl', label), el('div', 'cs-meta-val', value));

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
  function currencyCards(rows, empty) {
    if (!rows.length) return el('div', 'cs-empty-inline', empty);
    return el('div', 'cs-curr-grid', rows.map(c => {
      const cls = ['cs-curr-card', c.count ? 'cs-curr-nonzero' : 'cs-curr-zero',
        c.count && ['mirror', 'rare'].includes(c.tier) ? 'cs-curr-' + c.tier : ''].join(' ');
      const icon = csArt(el, stats.currencyArt?.[c.key], 'currency', 'cs-curr-ico', 27, stats.currencyIcons?.[c.key]);
      return el('div', cls,
        el('div', 'cs-curr-left', el('span', 'cs-curr-frame', icon),
          el('div', 'cs-curr-names', el('span', 'cs-curr-main', c.main), c.sub && el('span', 'cs-curr-sub', c.sub))),
        el('strong', 'cs-curr-num', n(c.count)));
    }));
  }
  const currencies = currencyCards(visibleCurrRows, tr('Валюта ещё не подобрана', 'No currency picked up yet'));
  const crafts = currencyCards(sorted(s.crafts).map(([key, count]) => ({ key, count, ...formatCurrency(key) })),
    tr('Валюта для крафта ещё не применялась', 'No currency crafts recorded yet'));
  const zeroToggle = zeroCurrCount > 0 && el('button', {
    type: 'button', class: 'cs-zero-btn' + (hideZeros ? ' active' : ''),
    'data-cs-zeros': hideZeros ? '1' : '0', 'aria-pressed': String(hideZeros)
  }, hideZeros ? tr('Показать нули', 'Show zeros') + ' (' + zeroCurrCount + ')' : tr('Скрыть нули', 'Hide zeros'));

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
  const killBar = ktTotal > 0 && el('div', { class: 'cs-kill-bar', role: 'img', 'aria-label': tr('Распределение убийств', 'Kill distribution') },
    killDefs.map(([key, label, , color]) => {
      const count = Number(s.killTypes?.[key] || 0);
      const pct = Math.round(count * 1000 / ktTotal) / 10;
      return count > 0 && el('span', { class: 'cs-kill-seg', style: 'width:' + Math.max(1.5, pct) + '%;background:' + color,
        title: label + ' · ' + n(count) + ' (' + pct + '%)' });
    }));
  const kills = el('div', 'cs-kills-grid', killDefs.map(([key, label, cls, color]) => {
    const count = Number(s.killTypes?.[key] || 0);
    return el('div', { class: 'cs-kill-card ' + cls + (count ? '' : ' is-zero'), style: '--k-color:' + color },
      el('div', 'cs-kill-head', el('span', { class: 'cs-kill-dot', style: 'background:' + color }), el('span', 'cs-kill-lbl', label)),
      el('div', 'cs-kill-foot', el('strong', 'cs-kill-val', n(count)),
        count > 0 && ktTotal > 0 && el('span', 'cs-kill-pct', (count * 100 / ktTotal).toFixed(1) + '%')));
  }));

  const uniqTotal = total(s.uniques);
  const rarestName = String(s.rarest || '').trim();
  const rarest = el('div', 'cs-rarest-card' + (rarestName ? ' has-rarest' : ''),
    el('div', 'cs-rarest-left',
      el('div', 'cs-rarest-frame', csArt(el, stats.rarestArt, 'unique', 'cs-rarest-img', 51, stats.rarestIcon)),
      el('div', null, el('div', 'cs-rarest-kicker', tr('Редчайшая находка', 'Rarest drop')), el('div', 'cs-rarest-name', rarestName || '—'))),
    el('div', 'cs-rarest-right', el('span', 'cs-rarest-lbl', tr('Всего уников', 'Total uniques')), el('strong', 'cs-rarest-total', n(uniqTotal))));
  const tiers = [
    ['T0', 'var(--poe-gold)'], ['T1', 'var(--poe-unique)'], ['T2', 'var(--info)'], ['T3+', 'var(--muted)'], ['?', 'var(--text-dim)']
  ];
  const tierGrid = el('div', 'cs-tier-grid', tiers.map(([tier, color]) => {
    const count = Number(s.uniques?.[tier] || 0);
    return el('div', { class: 'cs-tier-tile' + (count ? '' : ' is-zero'), style: '--t-col:' + color },
      el('span', null, tier), el('strong', null, n(count)));
  }));
  const tierNote = tr('Расчётные тиры по базовому весу · T0 ≤ 0.003 · T1 ≤ 0.02 · T2 ≤ 0.08 · T3+ > 0.08 · ? нет веса',
    'Estimated tiers by base weight · T0 ≤ 0.003 · T1 ≤ 0.02 · T2 ≤ 0.08 · T3+ > 0.08 · ? unknown weight');
  const section = (name, count, ...body) => el('div', 'cs-section',
    el('div', 'cs-sec-head', el('span', 'cs-sec-title', name), count != null && el('span', 'cs-sec-badge', n(count))), body);
  const completed = stats.completed || [];
  const challenges = stats.challengesEnabled === false
    ? section(tr('Достижения отключены', 'Challenges disabled'))
    : section(tr('Выполненные достижения', 'Completed challenges'), completed.length,
        completed.length ? el('div', 'cs-ch-pills', completed.map(c => el('span', 'cs-ch-pill', (ru && c.titleRu) || c.titleEn || c.id || '—')))
          : el('div', 'cs-empty-inline', tr('Пока нет выполненных достижений', 'No completed challenges yet')));
  return el('div', 'cs-report',
    el('div', 'cs-hero',
      el('div', 'cs-hero-left', el('span', 'cs-hero-title', title), el('span', 'cs-sep', '·'), el('strong', 'cs-hero-char', s.name)),
      el('span', 'cs-status-pill ' + (s.online ? 'online' : 'offline'), el('span', 'cs-dot'),
        s.online ? tr('В игре', 'Online') : tr('Вне игры', 'Offline'))),
    el('div', 'cs-kpi-grid',
      kpi(tr('В игре всего', 'Total playtime'), csFormatPlaytime(s.seconds, language), duration(s.seconds), 'cs-kpi-gold'),
      kpi(tr('Сессии', 'Sessions'), n(s.sessions)),
      kpi(tr('Убийства', 'Kills'), n(s.kills), '', 'cs-kpi-accent'),
      kpi(tr('Смерти', 'Deaths'), n(s.deaths), '', Number(s.deaths || 0) > 0 ? 'cs-kpi-danger' : ''),
      kpi(tr('Без смертей / рекорд', 'Kill streak / best'), n(s.streak) + ' / ' + n(s.bestStreak)),
      kpi(tr('Любимая карта', 'Favourite map'), topMapLabel)),
    el('div', 'cs-meta-strip', meta(tr('Последние сессии', 'Recent sessions'), sessions),
      meta(tr('Смерти чаще всего', 'Most deaths'), mostDeaths), meta('MTX · ' + tr('Аккаунт', 'Account'), mtx)),
    el('div', 'cs-section', el('div', 'cs-sec-head',
      el('div', 'cs-sec-title-group', el('span', 'cs-sec-title', tr('Подобранная валюта', 'Currency picked up')),
        el('span', 'cs-sec-badge gold', n(total(s.currency)))), zeroToggle), currencies),
    section(tr('Убийства по типу', 'Kills by type'), ktTotal, killBar, kills),
    section(tr('Уникальные находки', 'Unique drops'), uniqTotal, rarest, tierGrid, el('div', 'cs-tier-note', tierNote)),
    section(tr('Крафт по валюте', 'Crafts by currency'), total(s.crafts), crafts),
    challenges);
}

function renderPlayerSockets(sockets, links, el = bsDom.el, tiny = false) {
  if (!sockets?.length) return '';
  const marks = [];
  let index = 0;
  for (const group of links || []) {
    if (index >= sockets.length) break;
    if (index && !tiny) marks.push(el('span', 'ld-link-space'));
    const end = Math.min(sockets.length, index + Math.max(1, Number(group) || 1));
    for (let i = index; i < end; i++) {
      if (i !== index) marks.push(tiny ? el('b') : el('span', 'ld-link-bar', '-'));
      marks.push(mark(sockets[i]));
    }
    index = end;
  }
  while (index < sockets.length) {
    if (index && !tiny) marks.push(el('span', 'ld-link-space'));
    marks.push(mark(sockets[index++]));
  }
  function mark(col) {
    return tiny ? el('i', col) : el('span', 'ld-sock ld-sock-' + col, col);
  }
  return el('span', { class: tiny ? 'pd-sock' : 'ld-sockets', 'aria-hidden': tiny ? 'true' : null }, marks);
}

function renderPlayerGem(g, tr, el, summary = false) {
  return el('div', 'ld-gem-line',
    el('span', 'bs-ico-row', csArt(el, g.iconArt, 'gem', 'bs-ico bs-ico-gem sm', 20),
      el('span', 'ld-sock ld-sock-' + g.colour, g.colour), g.name,
      summary && g.isSupport && el('small', 'u-muted', tr('(поддержка)', '(support)'))),
    el('span', 'u-muted', summary ? g.level + '/' + g.quality + '%' : tr('Ур. ', 'Lvl ') + g.level + (g.quality > 0 ? ' / ' + g.quality + '%' : ''),
      g.corrupted && el('span', 'poe-mod-corrupted', tr(' Осквернено', ' Corrupted'))));
}

function renderPlayerTooltip(item, slotNames, icoKindFn, tr, el = bsDom.el) {
  if (!item) return '';
  const rarity = 'poe-rarity-' + (item.rarity || 'normal').toLowerCase();
  const slot = slotNames[item.slotKey] || item.slotKey;
  const hasName = item.name && item.name.toLowerCase() !== (item.baseName || '').toLowerCase();
  const badges = [];
  if (item.itemLevel) badges.push('iLvl ' + item.itemLevel);
  if (item.quality > 0) badges.push('+' + item.quality + '% ' + tr('качества', 'Qual'));
  if (item.synthesised) badges.push(tr('Синтезировано', 'Synthesised'));
  if (item.fracturedCount > 0) badges.push(tr('Расколото', 'Fractured') + ' (' + item.fracturedCount + ')');
  badges.push(...(item.influences || []));
  const mods = (rows, kind) => rows?.length > 0 && el('div', 'poe-tt-sec',
    rows.map(line => el('div', 'poe-mod-' + kind, line)));
  return el('div', 'poe-tooltip ' + rarity,
    el('div', 'poe-tt-hdr',
      el('div', 'ld-tt-icon', csArt(el, item.iconArt, icoKindFn(item.itemClass), 'bs-ico xl', 48)),
      el('div', 'ld-tt-slot', slot + ' · ' + (item.itemClass || '')),
      hasName && el('div', 'ld-tt-name ' + rarity, item.name),
      el('div', 'ld-tt-base ' + (hasName ? '' : rarity), item.baseName),
      badges.length > 0 && el('div', 'ld-tt-tags', badges.map(b => el('span', 'badge', b))),
      renderPlayerSockets(item.sockets, item.links, el)),
    mods(item.enchants, 'enchant'), mods(item.implicits, 'implicit'), mods(item.scourge, 'scourge'),
    item.explicits?.length > 0 && el('div', 'poe-tt-sec', item.explicits.map(m => {
      const kind = m.fractured ? 'fractured' : m.crafted ? 'crafted' : 'explicit';
      const tag = m.fractured ? tr(' [Расколото]', ' [Fractured]') : m.crafted ? tr(' [Станок]', ' [Crafted]') : '';
      return el('div', 'poe-mod-' + kind, m.text, tag && el('small', null, tag));
    })),
    item.gems?.length > 0 && el('div', 'poe-tt-sec',
      el('small', 'u-muted', tr('Камни в гнёздах', 'Socketed gems') + ' (' + item.gems.length + ')'),
      item.gems.map(g => renderPlayerGem(g, tr, el))),
    (item.corrupted || item.mirrored) && el('div', 'poe-tt-sec ld-tt-flags',
      item.mirrored && el('div', 'poe-mod-mirrored', tr('Отражено', 'Mirrored')),
      item.corrupted && el('div', 'poe-mod-corrupted', tr('Осквернено', 'Corrupted'))));
}

function renderPlayerGear(equipment, selected, slots, icoKindFn, tr, el) {
  if (!equipment.length) return el('div', 'u-muted', '—');
  const bySlot = Object.create(null);
  equipment.forEach((item, index) => (bySlot[item.slotKey] ||= []).push({ item, index }));
  const button = (i, cls, props, ...content) => el('button', {
    type: 'button', class: cls + (i === selected ? ' selected' : ''), 'data-ld-item-idx': i,
    'aria-pressed': String(i === selected), ...props
  }, content);
  function cell(key, entry = bySlot[key]?.[0], kind) {
    const label = slots[key] || key;
    if (!entry) return el('div', { class: 'pd-slot empty', title: label }, el('span', 'pd-lbl', label));
    const { item, index } = entry;
    const name = item.name || item.baseName;
    const rarity = String(item.rarity || '').toLowerCase();
    const cls = 'pd-slot' + (['unique', 'rare', 'magic'].includes(rarity) ? ' r-' + rarity : '');
    return button(index, cls, { 'aria-label': label + ' · ' + name, title: name },
      csArt(el, item.iconArt, kind || icoKindFn(item.itemClass), 'bs-ico pd-img', 48),
      renderPlayerSockets(item.sockets, item.links, el, true));
  }
  const flasks = (bySlot.Flask || []).slice().sort((a, b) => (a.item.x ?? 0) - (b.item.x ?? 0));
  const jewels = bySlot.PassiveJewel || [];
  const grid = ['Weapon1', 'Helmet', 'Offhand1', 'Ring1', 'BodyArmour', 'Amulet', 'Gloves', 'Belt', 'Boots', 'Ring2', '', 'Ring3'];
  if (bySlot.Weapon2 || bySlot.Offhand2) grid.push('Weapon2', '', 'Offhand2');
  const mannequin = el('div', 'pd-wrap',
    el('div', 'pd-doll', grid.map(key => key ? cell(key) : el('div'))),
    flasks.length > 0 && el('div', 'pd-flasks', flasks.map(e => cell('Flask', e, 'flask'))),
    jewels.length > 0 && el('div', 'pd-flasks pd-jewels', jewels.map(e => cell('PassiveJewel', e, 'jewel'))));
  function listEntry(item, index) {
    const slot = slots[item.slotKey] || item.slotKey;
    const suffix = item.slotKey === 'Flask' ? ' #' + ((item.x ?? 0) + 1) : item.slotKey === 'PassiveJewel' ? ' #' + (index + 1) : '';
    const rarity = 'poe-rarity-' + (item.rarity || 'normal').toLowerCase();
    const tags = [];
    if (item.corrupted) tags.push(el('span', 'u-tone-danger', tr('Осквернено', 'Corrupted')));
    if (item.synthesised) tags.push(el('span', 'u-tone-info', tr('Синтезировано', 'Synth')));
    if (item.fracturedCount > 0) tags.push(el('span', 'u-tone-gold', tr('Расколото', 'Frac')));
    for (const inf of item.influences || []) tags.push(el('span', 'u-tone-influence', inf));
    return button(index, 'ld-item-card ' + rarity, {},
      el('span', 'ld-item-slot', slot + suffix), el('span', 'ld-item-name ' + rarity, item.name || item.baseName),
      item.name && item.name !== item.baseName && el('span', 'ld-item-base', item.baseName),
      tags.length > 0 && el('span', 'ld-item-tags', tags), renderPlayerSockets(item.sockets, item.links, el));
  }
  return [
    el('div', 'pd-layout', mannequin, el('div', null, renderPlayerTooltip(equipment[selected], slots, icoKindFn, tr, el))),
    el('details', 'pd-list', el('summary', null, tr('Список экипировки', 'Equipment list') + ' (' + equipment.length + ')'),
      el('div', 'ld-equip-grid', equipment.map(listEntry)))
  ];
}

// Public cards read only the projected fields. The private inspector adds its own detail nodes.
function renderActiveSpectres(rows, tr, el, details) {
  const unknown = tr('Неизвестно', 'Unknown');
  const format = (n, unit = '') => Number.isFinite(n)
    ? n.toLocaleString(tr('ru-RU', 'en-US'), { maximumFractionDigits: 2 }) + unit : unknown;
  const pair = (key, value) => el('div', null, el('dt', null, key), el('dd', null, value));
  return el('div', 'spectre-cards', rows.map(row => {
    const res = row.resistances || {};
    return el('article', 'spectre-card',
      el('div', 'spectre-title',
        csArt(el, 'Art/2DItems/Gems/RaiseSpectre', 'gem', 'bs-ico bs-ico-gem', 28),
        el('strong', null, row.name || unknown),
        el('span', 'badge', tr('Расчётный DPS', 'Estimated DPS') + ' · ' + format(row.dps))),
      el('dl', 'spectre-values',
        pair(tr('Здоровье', 'HP'), format(row.hp)), pair(tr('Энергощит', 'ES'), format(row.es)),
        pair(tr('Огонь', 'Fire res.'), format(res.fire, '%')), pair(tr('Холод', 'Cold res.'), format(res.cold, '%')),
        pair(tr('Молния', 'Lightning res.'), format(res.lightning, '%')), pair(tr('Хаос', 'Chaos res.'), format(res.chaos, '%'))),
      details?.(row, format, pair, unknown));
  }));
}

function renderPlayerInspector(opts, el = bsDom.el) {
  const {
    charName, loading, inspectData, snapId, modalTab = 'build', selectedItemIdx = 0,
    language, icoKindFn, hideZeros, labels,
    backdropId = 'pLdModalBackdrop', closeBtnId = 'btnPLdClose',
    checkBtnId = 'btnPLdCheckBuildModal', pobBtnId = 'btnPLdCopyPobModal',
  } = opts;
  if (!charName) return '';
  const ru = language === 'ru';
  const tr = (a, b) => ru ? a : b;
  const fmt = n => Number(n || 0).toLocaleString(ru ? 'ru-RU' : 'en-US');
  const titleId = backdropId + 'Title';
  const bodyId = backdropId + 'Body';
  const native = el === bsDom.el;
  const label = { 'aria-modal': 'true', 'aria-labelledby': titleId };
  const shell = (...content) => el(native ? 'dialog' : 'div',
    { class: 'modal-backdrop', id: backdropId, ...(native ? label : {}) },
    el('div', { class: 'modal ld-char-modal', ...(native ? {} : { role: 'dialog', ...label }) }, content));
  const action = (id, cls, label) => el('button', { type: 'button', class: cls, id }, label);
  const close = action(closeBtnId, 'btn-sm', labels?.close || tr('Закрыть', 'Close'));
  const b = inspectData?.build;
  if (loading || !b) {
    return shell(el('div', 'modal-hdr ld-char-modal-hdr', el('h3', { id: titleId }, charName), close),
      loading ? el('div', { class: 'modal-body ld-char-modal-body', 'data-bs-skel': 'character', role: 'status' },
        el('div', 'u-muted u-sm ld-char-loading', labels?.loading || tr('Загрузка сборки…', 'Loading build…')))
        : el('div', 'modal-body ld-char-modal-body ld-char-empty', labels?.empty || tr('Персонаж не найден', 'Character not found')));
  }
  const slots = labels?.slotNames || {};
  const equip = b.equipment || [];
  const itemIdx = selectedItemIdx >= equip.length ? 0 : Math.max(0, selectedItemIdx);
  const tel = b.telemetry || {};
  const ps = b.passives || {};
  const level = row => tr('Ур. ', 'Lvl ') + (row.paragonLevel > 0 ? '100 (+' + row.paragonLevel + ')' : row.level);
  const banditText = (() => {
    const raw = typeof b.bandit === 'string' ? b.bandit.trim() : '';
    if (raw === 'Kraityn') return tr('Крайтын', 'Kraityn');
    if (raw === 'Alira') return tr('Алира', 'Alira');
    if (raw === 'Oak') return tr('Дуб', 'Oak');
    if (raw === 'None') return tr('Убить всех (Эрамир)', 'Kill All (Eramir)');
    return tr('Нет данных в снимке', 'Not recorded in snapshot');
  })();
  const banditLabel = tr('Выбор разбойника', 'Bandit choice');
  const pobParagonHint = b.paragonLevel > 0
    ? tr('В PoB XML уровень ограничен 1–100. Уровни Paragon (+' + b.paragonLevel + ') добавлены в заметки сборки.',
      'PoB XML clamps the character level to 1–100. Paragon levels (+' + b.paragonLevel + ') are exported in Build Notes.')
    : tr('В PoB передаётся выбор разбойника из снимка. Если он неизвестен, в экспорте указано «Убить всех» с пометкой.',
      'PoB export includes the snapshot bandit choice. Older snapshots without bandit data default to Kill All with a note.');
  const snapshot = (id, text) => el('button', {
    type: 'button', class: 'ld-tm-pill' + (snapId === id ? ' active' : ''), 'data-ld-snap': id, 'aria-pressed': String(snapId === id)
  }, text);
  const snapshots = el('div', 'ld-timemachine-inline',
    el('span', 'ld-tm-lbl', tr('Снимок', 'Time Machine')), snapshot('live', labels?.tmLive || tr('Сейчас (Live)', 'Live')),
    (inspectData.availableSnapshots || []).map(s => snapshot(s.id, ((ru && s.label) || s.labelEn || s.id) + ' · ' + level(s))));
  const tab = (id, label, badge) => el('button', {
    type: 'button', class: 'ld-modal-tab' + (modalTab === id ? ' active' : ''), 'data-ld-mtab': id,
    role: 'tab', 'aria-selected': String(modalTab === id), 'aria-controls': bodyId, id: bodyId + '-' + id
  }, label, badge);
  const tabs = el('div', { class: 'ld-modal-tabs', role: 'tablist', 'aria-label': charName },
    tab('build', tr('Экипировка и билд', 'Equipment & Build')), tab('stats', tr('Статистика', 'Statistics'),
      b.isOnline ? el('span', 'ld-mtab-badge online', tr('В игре', 'Online'))
        : el('span', 'ld-mtab-badge', fmt(inspectData.stats?.record?.kills ?? tel.totalKills))));
  const headerItem = (label, value, icon) => el('span', 'ld-hdr-sum-item', icon, el('span', null, label), el('strong', null, value));
  const summary = el('div', 'ld-hdr-summary',
    headerItem(tr('Навык', 'Main skill'), b.mainSkill || '—', csArt(el, inspectData.mainSkillIcon, 'gem', 'bs-ico bs-ico-gem sm', 20)),
    headerItem(tr('Дерево / Атлас', 'Tree / Atlas'), (ps.allocatedCount || 0) + ' · ' + (ps.atlasAllocatedCount || 0) + '/' + (ps.atlasPoints || 0)),
    headerItem(tr('Убийства / Смерти', 'Kills / Deaths'), fmt(tel.totalKills) + ' / ' + fmt(tel.deaths)),
    headerItem(tr('В игре', 'Playtime'), csFormatPlaytime(tel.playtimeSeconds, language)),
    headerItem(tr('Карты', 'Maps'), fmt(tel.mapsCompleted)));
  const header = el('div', 'modal-hdr ld-char-modal-hdr',
    el('div', 'ld-char-hdr-main',
      el('div', 'ld-char-hdr-top',
        b.isOnline && el('span', 'ld-online-dot'), el('h3', { id: titleId }, b.name || charName), el('span', 'badge', b.account),
        el('span', 'badge ok', (b.ascendancyName || b.className || '—') + ' · ' + level(b)), el('span', 'badge', b.league),
        !!(b.liveMaxLife || b.liveMaxEnergyShield) && [
          el('span', 'badge danger', tr('Здоровье ', 'Life ') + fmt(b.liveMaxLife)),
          el('span', 'badge info', tr('Энергощит ', 'ES ') + fmt(b.liveMaxEnergyShield))]),
      summary),
    el('div', 'ld-char-hdr-actions', action(checkBtnId, 'btn', tr('Проверить билд', 'Check Build')),
      action(pobBtnId, 'btn primary', tr('Копировать PoB', 'Copy PoB')), close));
  const note = el('div', 'bsu-modal-pob-strip',
    el('span', null, el('strong', null, banditLabel), ' ' + banditText,
      !b.bandit && el('span', 'bsu-pob-assumption', tr(' Старый снимок · в PoB «Убить всех»', ' Legacy snapshot · Kill All in PoB'))),
    el('span', null, el('strong', null, tr('PoB уровень', 'PoB level')), b.paragonLevel > 0
      ? tr(' XML макс. 100 · Paragon +' + b.paragonLevel + ' в заметках', ' XML max 100 · Paragon +' + b.paragonLevel + ' in Build Notes')
      : tr(' XML ур. ', ' XML lvl ') + Math.min(100, Number(b.level || 1))));

  function buildBody() {
    const section = (name, content, badge) => el('div', 'portal-card',
      el('div', 'portal-card-hdr', el('div', 'portal-card-title', name), badge), content);
    const skills = b.skillGroups?.length ? el('div', 'grid-2', b.skillGroups.map(group => {
      const slot = slots[group.slotKey] || group.slotKey;
      return el('div', 'portal-card ld-gem-card',
        el('div', 'ld-gem-line', el('strong', null, group.mainGem || slot), el('span', 'badge', slot + ' · ' + group.linkCount + 'L')),
        (group.gems || []).map(g => renderPlayerGem(g, tr, el, true)));
    })) : el('div', 'u-muted', '—');
    const pills = (values, label, cls = '') => values?.length > 0 && el('div', null, el('div', 'u-muted', label),
      el('div', 'ld-passive-pills', values.map(n => el('span', 'ld-passive-pill ' + cls, n.name || n))));
    const none = tr('Нет', 'None');
    const tree = el('div', 'ld-passives',
      pills(ps.ascendancyNodeNames, tr('Восхождение', 'Ascendancy') + ' · ' + (ps.ascendancyName || none), 'asc'),
      pills(ps.keystones, tr('Ключевые пассивные умения', 'Keystones'), 'keystone'),
      pills(ps.notables, tr('Значимые умения', 'Notables') + ' (' + (ps.notables?.length || 0) + ')'),
      el('div', 'ld-tree-stats',
        headerItem(banditLabel, banditText),
        headerItem(tr('Пантеон', 'Pantheon'), (ps.pantheonMajor || none) + ' / ' + (ps.pantheonMinor || none)),
        headerItem(tr('Атлас', 'Atlas'), (ps.atlasAllocatedCount || 0) + ' / ' + (ps.atlasPoints || 0))),
      el('div', 'field-hint', pobParagonHint));
    return [
      snapId === 'live' && inspectData.requestedSnapshot === 'live' && inspectData.spectres?.length > 0 &&
        section(tr('Активные спектры', 'Active spectres'), renderActiveSpectres(inspectData.spectres, tr, el)),
      section(tr('Экипировка и самоцветы', 'Equipment & Jewels'), renderPlayerGear(equip, itemIdx, slots, icoKindFn, tr, el)),
      section(tr('Связки камней', 'Skill Links'), skills),
      section(tr('Дерево пассивных умений и Атлас', 'Passive Tree & Atlas'), tree,
        el('span', 'badge', tr('Узлов ', 'Nodes ') + fmt(ps.allocatedCount) + tr(' · Кластер ', ' · Cluster ') +
          fmt(ps.clusterCount) + tr(' · Мастерства ', ' · Masteries ') + fmt(ps.masteryCount)))
    ];
  }
  function statsBody() {
    return el('div', 'portal-card',
      snapId !== 'live' && el('div', 'cs-snap-note', tr('Показана живая статистика персонажа на текущий момент', 'Showing current live character statistics')),
      characterStatsView(inspectData.stats, language, { hideZeros }, el));
  }
  return shell(header, el('div', 'ld-modal-bar', tabs, snapshots), note,
    el('div', { class: 'modal-body ld-char-modal-body', id: bodyId, role: 'tabpanel',
      'aria-labelledby': bodyId + '-' + modalTab, tabindex: 0 }, modalTab === 'stats' ? statsBody() : buildBody()));
}

// Retain the string-returning adapters used by the existing admin view.
function bsRenderSocketsHtml(sockets, links) {
  return String(renderPlayerSockets(sockets, links, bsDom.html));
}
function bsRenderPoeTooltipHtml(item, slotNames, icoFn, icoKindFn, tr) {
  return String(renderPlayerTooltip(item, slotNames, icoKindFn, tr, bsDom.html));
}
function bsCharacterModalHtml(opts) {
  return String(renderPlayerInspector(opts, bsDom.html));
}
