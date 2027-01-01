// Shared read-only renderers. Layouts reposition the same live nodes in portal.css.
window.bsPortalViews = (() => {
  'use strict';
  const { node, button } = window.bsUI;
  const { frame, image, glyph, token, classArt } = window.bsSprites;
  const shell = window.bsPortalShell;
  const words = {
    ru: {
      league: 'Лига', day: 'День', leagueNews: 'Вести лиги', leagueAtlas: 'Атлас лиги', leagues: 'Лиги сервера',
      mirage: 'Мираж Фаридун', mirageAtlas: 'Атлас Миража', openMirage: 'Открыть Мираж',
      rules: 'Правила лиги', atlasTip: 'Выберите созвездие, чтобы открыть раздел.',
      summary: 'Следите за находками игроков, сравнивайте билды и изучайте действующие правила.',
      mirageTip: 'Разорвите астральные цепи, выберите желание и заберите награду джинна.',
      online: 'Игроков онлайн', xp: 'Опыт в актах', fastXp: 'Опыт в ускоренной кампании',
      loot: 'Добыча', lootTip: 'Общий множитель количества добычи',
      chance: 'Шанс Миража', characters: 'Персонажи', groups: 'Механики лиг',
      feed: 'Лента находок', allFeed: 'Вся лента', leaders: 'Лидеры лиги', allLadder: 'Весь ладдер',
      noLeaders: 'Рейтинговых персонажей пока нет.', noLadder: 'Ладдер отключён на сервере.',
      noFeed: 'Лента находок отключена на сервере.', emptyFeed: 'Новых находок пока нет.',
      featured: 'Свежая находка', viewDrop: 'Рассмотреть трофей', viewBuild: 'Посмотреть билд',
      mechanic: 'Механика лиги', mechanics: 'Механики и правила', mechanicTip: 'Какие настройки действуют на сервере и что изменилось по сравнению с базовыми значениями.',
      active: 'Активно', disabled: 'Мираж отключён', disabledTip: 'Встречи с джинном сейчас недоступны. Ниже можно изучить механику и справочник желаний.',
      chains: 'Астральные цепи', chainsTip: 'Найдите встречу на карте подходящего уровня и разорвите цепи.',
      choices: 'Выбор желания', choicesTip: 'Выберите одно из предложений джинна. Сигил повышает вес связанных с ним желаний.',
      cache: 'Тайник с наградой', cacheTip: 'Завершите встречу и откройте тайник. Множитель влияет на число попыток выдачи награды.',
      level: 'Уровень', fromLevel: 'Уровень области', rewards: 'Награды', wishes: 'Предложений',
      wishTitle: 'Каталог желаний', wishSearch: 'Поиск по желанию, описанию или сигилу', available: 'Доступные', reference: 'Справка',
      wishOffline: 'Вне текущего пула', guaranteed: 'Гарантия на картах', assigned: 'Выбрано на сервере',
      uniques: 'Уникальные предметы', uniqueSearch: 'Название предмета или базовый тип', favourite: 'Избранное',
      add: 'В избранное', remove: 'Убрать из избранного', boss: 'Босс', other: 'Без тира', tier: 'Тир',
      changed: 'Изменено', all: 'Все', items: 'Предметы', page: 'Страница', previous: 'Назад', next: 'Далее',
      empty: 'Совпадений нет. Попробуйте изменить фильтры.', noneSaved: 'Добавляйте предметы в избранное с помощью звезды на карточке.',
      reset: 'Сбросить', blocked: 'Хранилище браузера недоступно. Избранное сохранится до закрытия страницы.',
      loading: 'Загрузка…', error: 'Не удалось получить данные с сервера.', retry: 'Повторить'
    },
    en: {
      league: 'League', day: 'Day', leagueNews: 'League news', leagueAtlas: 'League Atlas', leagues: 'Server leagues',
      mirage: 'Faridun Mirage', mirageAtlas: 'Mirage Atlas', openMirage: 'Explore Mirage',
      rules: 'League rules', atlasTip: 'Choose a constellation to open a section.',
      summary: 'Follow recent finds, compare character builds and explore the current league rules.',
      mirageTip: 'Break the astral chains, choose a wish and claim the Djinn’s reward.',
      online: 'Players online', xp: 'Campaign XP', fastXp: 'Fast Campaign XP',
      loot: 'Loot', lootTip: 'Global item quantity multiplier',
      chance: 'Mirage chance', characters: 'Characters', groups: 'League mechanics',
      feed: 'Recent finds', allFeed: 'All finds', leaders: 'League leaders', allLadder: 'Full ladder',
      noLeaders: 'No ranked characters yet.', noLadder: 'The ladder is disabled on this server.',
      noFeed: 'The drop feed is disabled on this server.', emptyFeed: 'No recent finds yet.',
      featured: 'Latest find', viewDrop: 'Inspect find', viewBuild: 'View build',
      mechanic: 'League mechanic', mechanics: 'Mechanics & rules', mechanicTip: 'See which settings are active and how they differ from the default values.',
      active: 'Active', disabled: 'Mirage is disabled', disabledTip: 'Djinn encounters are currently unavailable. You can still explore the mechanic and wish catalogue below.',
      chains: 'Astral chains', chainsTip: 'Find an encounter on an eligible map and break the chains.',
      choices: 'Choose a wish', choicesTip: 'Select one of the Djinn’s offers. A matching sigil increases the weight of a wish.',
      cache: 'Reward cache', cacheTip: 'Complete the encounter and open the cache. The multiplier affects the number of reward rolls.',
      level: 'Level', fromLevel: 'Area level', rewards: 'Rewards', wishes: 'Choices',
      wishTitle: 'Wish catalogue', wishSearch: 'Search wishes, effects or sigils', available: 'Available', reference: 'Reference',
      wishOffline: 'Outside the current pool', guaranteed: 'Guaranteed on maps', assigned: 'Server settings',
      uniques: 'Unique items', uniqueSearch: 'Item name or base type', favourite: 'Favourites',
      add: 'Add to favourites', remove: 'Remove from favourites', boss: 'Boss', other: 'Unranked', tier: 'Tier',
      changed: 'Modified', all: 'All', items: 'Items', page: 'Page', previous: 'Previous', next: 'Next',
      empty: 'No matches. Try changing the filters.', noneSaved: 'Use the star on an item card to add it to your favourites.',
      reset: 'Reset', blocked: 'Browser storage is unavailable. Favourites will last until you close this page.',
      loading: 'Loading…', error: 'Could not retrieve data from the server.', retry: 'Retry'
    }
  };
  function art(id, cls) {
    const ns = 'http://www.w3.org/2000/svg';
    const svg = document.createElementNS(ns, 'svg');
    svg.setAttribute('class', cls);
    svg.setAttribute('viewBox', id === 'panorama' ? '0 0 1280 360' : '0 0 600 600');
    svg.setAttribute('preserveAspectRatio', id === 'panorama' ? 'xMaxYMid slice' : 'xMidYMid meet');
    svg.setAttribute('aria-hidden', 'true');
    svg.setAttribute('focusable', 'false');
    const use = document.createElementNS(ns, 'use');
    use.setAttribute('href', '#pl-' + id);
    svg.append(use);
    return svg;
  }
  const compact = values => values.filter(v => v != null && v !== '').join(' · ');
  const number = (value, lang) => Number.isFinite(value)
    ? value.toLocaleString(lang, { maximumFractionDigits: 3 }) : '—';
  const multiplier = (value, lang) => Number.isFinite(value) ? '×' + number(value, lang) : '—';
  const chance = (cfg, lang) => number(cfg.guaranteeOnMaps ? 100 : cfg.baseChancePct, lang) + '%';
  const label = text => node('span', 'pl-kicker', text);
  function badge(text) {
    if (!text) return null;
    const tag = node('span', 'pl-tier', text);
    if (/^T[0-6]$/i.test(text)) tag.dataset.tier = text.toLowerCase();
    return tag;
  }
  function link(text, action, cls = 'pl-link', icon = 'arrow') {
    const b = button(text, cls, action);
    if (icon) b.append(glyph(icon, 16));
    return b;
  }
  function metric(icon, value, title, tip) {
    const box = node('div', 'pl-metric', glyph(icon, 20),
      node('div', '', node('strong', '', value), node('span', '', title)));
    if (tip) box.title = tip;
    return box;
  }
  function block(title, icon, action, fn) {
    const body = node('div', 'pl-rows');
    const heading = node('div', 'pl-block-title', node('h2', '', glyph(icon, 20), title), link(action, fn));
    return { box: node('section', 'pl-block pl-' + icon, heading, body), body };
  }
  function error(host, d, retry) {
    const panel = node('div', 'pl-empty', d.error, button(d.retry, 'btn sm', retry));
    panel.setAttribute('role', 'alert');
    host.replaceChildren(panel);
  }
  function home(host, { lang, data, request, signal, go, inspect, find }) {
    const d = words[lang];
    const to = id => () => go(id);
    const nav = shell.labels[lang];
    const intro = node('div', 'pl-intro');
    const chart = node('div', 'pl-chart', art('orrery', 'pl-dial'));
    for (const id of shell.primary.slice(1)) {
      const point = button('', 'pl-point', to(id));
      point.dataset.point = id;
      point.append(glyph(id, 21), node('span', '', nav[id]));
      chart.append(point);
    }
    const stats = node('div', 'pl-metrics');
    const feature = node('div', 'pl-feature');
    const copy = node('div', 'pl-edition');
    const hero = node('section', 'pl-hero', art('panorama', 'pl-landscape'), intro, chart, feature, copy, stats);
    const feed = block(d.feed, 'dropfeed', d.allFeed, to('dropfeed'));
    const leaders = block(d.leaders, 'ladder', d.allLadder, to('ladder'));
    const mechanic = node('section', 'pl-block pl-mechanic');
    const grid = node('div', 'pl-home', hero, feed.box, leaders.box, mechanic);
    host.replaceChildren(grid);
    let storyKey, rosterKey;
    function update(fresh) {
      if (signal.aborted) return;
      const info = fresh.overview || {};
      const mr = info.mirage;
      const headline = info.league ? d.league + ' ' + info.league : fresh.portal?.title || d.leagues;
      const elapsed = Date.now() - Date.parse(info.leagueStartUtc);
      const day = elapsed >= 0 ? d.day + ' ' + (Math.floor(elapsed / 86400000) + 1) : '';
      const titleLine = compact([info.league ? d.league + ' «' + info.league + '»' : d.leagues, day]);
      const key = JSON.stringify([mr, headline, titleLine]);
      if (key !== storyKey) {
        storyKey = key;
        hero.classList.toggle('pl-league-only', !mr);
        const actions = node('div', 'pl-hero-actions');
        if (mr) actions.append(link(d.openMirage, to('mirage'), 'pl-cta'));
        actions.append(link(d.rules, to('rules'), mr ? 'pl-cta pl-outline' : 'pl-cta', 'patchnotes'));
        const kicker = label('');
        kicker.append(node('span', 'pl-story-title', mr ? titleLine : compact([fresh.portal?.title || d.league, day])),
          node('span', 'pl-atlas-title', titleLine));
        intro.replaceChildren(kicker,
          node('h2', 'pl-headline', node('span', 'pl-story-title', mr ? d.mirage : headline),
            node('span', 'pl-atlas-title', mr ? d.mirageAtlas : d.leagueAtlas)),
          node('p', 'pl-story-tip', mr ? d.mirageTip : d.summary), node('p', 'pl-chart-tip', d.atlasTip), actions);
        copy.replaceChildren(label(titleLine), node('h2', '', d.leagueNews), link(d.rules, to('rules')));
        mechanic.replaceChildren(mr ? token('mirage', 46) : glyph('patchnotes', 30),
          node('div', '', label(d.mechanic), node('h2', '', mr ? d.mirage : d.mechanics),
            node('p', '', mr ? compact([d.fromLevel + ' ' + mr.minAreaLevel + '+', d.wishes + ' ' + mr.wishChoicesCount,
              d.rewards + ' ' + multiplier(mr.rewardMultiplier, lang)]) : d.mechanicTip),
            link(mr ? d.openMirage : d.rules, to(mr ? 'mirage' : 'rules'))));
      }
      const rapid = info.fastCampaignXp > 1;
      const xp = rapid ? info.actsXp * info.fastCampaignXp : info.actsXp;
      stats.replaceChildren(
        metric('users', number(info.online, lang), d.online),
        metric('xp', multiplier(xp, lang), rapid ? d.fastXp : d.xp),
        metric('bag', multiplier(info.lootQuantity, lang), d.loot, d.lootTip),
        mr ? metric('mirage', chance(mr, lang), d.chance, d.fromLevel + ' ' + mr.minAreaLevel + '+')
          : Number.isFinite(info.characters) ? metric('ladder', number(info.characters, lang), d.characters)
            : metric('atlas', number(info.activeLeagueGroups, lang), d.groups));
      const rows = info.leaders || [];
      const published = fresh.counts?.ladderEnabled !== false;
      const ranking = JSON.stringify([published, rows]);
      if (rosterKey === ranking) return;
      rosterKey = ranking;
      leaders.box.querySelector('.pl-link').hidden = !published;
      const list = rows.map((c, i) => {
        const btn = button('', 'pl-rank', () => inspect(c.name));
        btn.title = d.viewBuild + ' · ' + c.name;
        btn.append(node('span', 'pl-place', String(i + 1).padStart(2, '0')), frame(classArt(c), { size: 36, kind: 'ladder' }),
          node('span', 'pl-details', node('strong', '', c.name), node('small', '', c.ascendancyName || c.className)),
          node('strong', 'pl-level', c.level, c.paragonLevel ? ' +' + c.paragonLevel : ''));
        return btn;
      });
      leaders.body.replaceChildren(...(list.length ? list : [node('p', 'pl-empty', published ? d.noLeaders : d.noLadder)]));
    }
    update(data);
    feed.body.replaceChildren(node('p', 'pl-empty', d.loading));
    let pending = false;
    let version = 0;
    function updateTimes() {
      for (const time of feed.body.querySelectorAll('time'))
        time.textContent = dropFeedView.formatRelativeTime(time.dateTime, lang);
    }
    async function loadFinds() {
      if (signal.aborted || pending || document.visibilityState === 'hidden') return;
      pending = true;
      const res = await request('/api/portal/drop-feed?view=overview' + (version ? '&sinceVersion=' + version : ''));
      pending = false;
      if (signal.aborted) return;
      const list = res.data;
      if (!res.ok || !list?.ok) {
        version = 0;
        feature.replaceChildren();
        hero.classList.remove('pl-featured');
        return error(feed.body, d, loadFinds);
      }
      if (list.changed === false) return updateTimes();
      version = list.version || 0;
      const enabled = list.enabled !== false && list.showOnPortal !== false;
      const entries = enabled ? (list.entries || []).slice(0, 6) : [];
      hero.classList.toggle('pl-featured', entries.length > 0);
      feature.replaceChildren();
      if (!entries.length) {
        feed.body.replaceChildren(node('p', 'pl-empty', enabled ? d.emptyFeed : d.noFeed));
        return;
      }
      const [latest] = entries;
      const name = e => e.itemName || e.baseType || d.featured;
      const meta = e => compact([e.character, e.areaName || e.league]);
      const tier = e => e.tier || (e.stackSize > 1 ? '×' + e.stackSize : '');
      feature.append(node('div', 'pl-display', art('orrery', 'pl-dial'),
        image(latest.iconArt, { kind: 'unique', size: 180 })),
        node('div', 'pl-feature-caption', label(compact([d.featured, tier(latest)])),
          node('h2', 'pl-headline', name(latest)), node('p', '', meta(latest)),
          link(d.viewDrop, () => find(latest.id))));
      feed.body.replaceChildren(...entries.map(e => {
        const btn = button('', 'pl-find', () => find(e.id));
        const time = node('time', '');
        time.dateTime = e.timestampUtc;
        time.title = dropFeedView.formatUtcTime(e.timestampUtc);
        const tone = dropFeedView.resolveVisualTone(e);
        btn.dataset.tone = tone;
        btn.append(frame(e.iconArt, { size: 44, tier: e.tier, kind: tone }),
          node('span', 'pl-details', node('span', 'pl-title-line', node('strong', '', name(e)), badge(tier(e))),
            node('small', '', meta(e))), time, glyph('next', 14));
        return btn;
      }));
      updateTimes();
    }
    loadFinds();
    const timer = setInterval(loadFinds, 12000);
    document.addEventListener('visibilitychange', loadFinds);
    signal.addEventListener('abort', () => {
      clearInterval(timer);
      document.removeEventListener('visibilitychange', loadFinds);
    }, { once: true });
    return { update };
  }

  function searchBox(title) {
    const search = node('input', 'pl-search');
    search.type = 'search';
    search.placeholder = title;
    search.setAttribute('aria-label', title);
    return search;
  }
  function toggle(title, onChange) {
    const btn = button(title, 'pl-toggle', () => {
      btn.setAttribute('aria-pressed', String(!pressed(btn)));
      onChange();
    });
    btn.setAttribute('aria-pressed', 'false');
    return btn;
  }
  const pressed = el => el.getAttribute('aria-pressed') === 'true';
  const matches = (terms, values) => {
    const haystack = values.join(' ').toLowerCase();
    return terms.every(q => haystack.includes(q));
  };
  async function catalogue(id, host, ctx, draw) {
    const { signal, request, lang } = ctx;
    const d = words[lang];
    host.replaceChildren(node('p', 'pl-empty', d.loading));
    const res = await request('/api/portal/summary?view=' + id, { cache: 'no-store' });
    if (signal.aborted) return;
    if (!res.ok || !res.data?.ok) return error(host, d, request.refresh);
    draw(res.data, d);
  }

  function mirage(host, ctx) {
    const { lang, go } = ctx;
    return catalogue('mirage', host, ctx, (cfg, d) => {
      const text = (w, key) => w[key + (lang === 'ru' ? 'Ru' : 'En')] || w[key + 'En'] || '';
      const wishes = cfg.wishes || [];
      const step = (n, title, tip, value, sprite) => node('article', 'pl-step',
        node('div', 'pl-step-art', sprite, label('0' + n)),
        node('h3', '', title), node('p', '', tip), node('strong', '', value));
      const steps = node('div', 'pl-steps',
        step(1, d.chains, d.chainsTip, compact([d.fromLevel + ' ' + cfg.minAreaLevel + '+',
          d.chains + ' ×' + cfg.astralChainCount]), token('mirage', 42)),
        step(2, d.choices, d.choicesTip, compact([d.wishes + ' ' + cfg.wishChoicesCount, '+' + number(cfg.sigilWeightBonusPct, lang) + '%']),
          frame(wishes.find(w => w.coinArt)?.coinArt, { size: 42, kind: 'currency' })),
        step(3, d.cache, d.cacheTip, d.rewards + ' ' + multiplier(cfg.rewardMultiplier, lang),
          token('reward', 42, 'unique')));
      const search = searchBox(d.wishSearch);
      const enabled = toggle(d.available, filter);
      enabled.hidden = !cfg.enabled;
      const count = node('span', 'pl-count');
      count.setAttribute('role', 'status');
      const grid = node('div', 'pl-wishes');
      const notes = node('div', 'pl-page-head',
        node('div', '', label(cfg.enabled ? d.mechanic : d.reference), node('h2', '', d.mirage)),
        link(d.rules, () => go('rules')));
      const summary = node('div', 'pl-mirage-note', glyph('mirage', 26),
        cfg.enabled ? node('strong', '', compact([d.active, d.chance + ' ' + chance(cfg, lang), cfg.guaranteeOnMaps ? d.guaranteed : '']))
          : node('div', '', node('strong', '', d.disabled), node('p', '', d.disabledTip)));
      host.replaceChildren(node('div', 'pl-catalogue', notes, summary, steps,
        node('div', 'pl-toolbar', node('h2', '', d.wishTitle), count, search, enabled), grid));
      search.oninput = filter;
      function filter() {
        const terms = search.value.toLowerCase().trim().split(/\s+/);
        const filtered = wishes.filter(w => (!pressed(enabled) || w.available) && matches(terms,
          [text(w, 'name'), text(w, 'effect'), text(w, 'sigilName'), w.nameEn]));
        count.textContent = filtered.length + ' / ' + wishes.length;
        grid.replaceChildren(...filtered.map(w => node('article', 'pl-wish',
          frame(w.iconArt || w.coinArt, { size: 39, kind: 'mirage' }),
          node('div', '', node('h3', '', text(w, 'name')), node('p', '', text(w, 'effect')),
            node('small', '', compact([text(w, 'sigilName'), w.minAreaLevel > 0 ? d.level + ' ' + w.minAreaLevel + '+' : '',
              cfg.enabled && !w.available ? d.wishOffline : '']))))));
        if (!filtered.length) grid.append(node('p', 'pl-empty', d.empty));
      }
      filter();
    });
  }

  const favouriteKey = 'bs_portal_unique_favourites';
  let memory;
  function readFavourites() {
    if (memory) return memory;
    try {
      const saved = JSON.parse(bsStorage.get(favouriteKey));
      if (Array.isArray(saved)) return new Set(saved.filter(k => typeof k === 'string'));
    } catch { /* An invalid preference cannot prevent catalogue access. */ }
    return new Set();
  }
  function uniques(host, ctx) {
    return catalogue('uniques', host, ctx, (data, d) => {
      const rows = data.uniques || [];
      const favourites = readFavourites();
      const search = searchBox(d.uniqueSearch);
      const tier = node('select', 'pl-select');
      tier.setAttribute('aria-label', d.tier);
      for (const id of ['all', 'T0', 'T1', 'T2', 'T3', 'T4', 'T5', 'T6', 'boss', 'other']) {
        const option = node('option', '', id === 'all' ? d.tier + ' · ' + d.all : d[id] || id);
        option.value = id;
        tier.append(option);
      }
      const count = node('span', 'pl-count');
      count.setAttribute('role', 'status');
      const starred = toggle(d.favourite, filter);
      starred.prepend(glyph('star', 16));
      const changed = toggle(d.changed, filter);
      const grid = node('div', 'pl-uniques');
      const pageLabel = node('span', '');
      const warning = node('span', 'pl-message');
      warning.setAttribute('role', 'status');
      const previous = button(d.previous, 'btn', () => move(-1));
      const next = button(d.next, 'btn', () => move(1));
      const paging = node('div', 'pl-pages', previous, pageLabel, next);
      const bar = node('div', 'pl-toolbar', search, tier, starred, changed, button(d.reset, 'pl-link', reset));
      const heading = node('div', 'pl-page-head', node('h2', '', d.uniques), count, warning);
      host.replaceChildren(node('div', 'pl-catalogue', heading, bar, grid, paging));
      const size = 48;
      let results, page, pages;
      function renderCard(u, index) {
        const star = button('', 'pl-star', () => {
          if (favourites.has(u.key)) favourites.delete(u.key);
          else favourites.add(u.key);
          const saved = bsStorage.set(favouriteKey, JSON.stringify([...favourites]));
          memory = saved ? undefined : favourites;
          warning.textContent = saved ? '' : d.blocked;
          if (pressed(starred)) {
            filter(false);
            const buttons = grid.querySelectorAll('.pl-star');
            (buttons[Math.min(index, buttons.length - 1)] || starred).focus({ preventScroll: true });
          } else sync();
        });
        star.append(glyph('star', 19));
        function sync() {
          const marked = favourites.has(u.key);
          star.title = (marked ? d.remove : d.add) + ' · ' + u.name;
          star.setAttribute('aria-label', star.title);
          star.setAttribute('aria-pressed', String(marked));
        }
        sync();
        return node('article', 'pl-unique',
          frame(u.iconArt, { kind: 'unique', size: 64, tier: u.tier }),
          node('div', 'pl-item-copy', node('h3', '', u.name), node('p', '', u.baseName),
            node('div', 'pl-tags', badge(u.tier || (u.boss ? d.boss : d.other)),
              u.defaultRequiredLevel > 0 ? node('small', '', d.level + ' ' + u.defaultRequiredLevel) : null,
              u.modified ? node('small', 'pl-modified', d.changed) : null)), star);
      }
      function paint() {
        const offset = (page - 1) * size;
        grid.replaceChildren(...results.slice(offset, offset + size).map(renderCard));
        if (!results.length) grid.append(node('p', 'pl-empty', pressed(starred) && !favourites.size ? d.noneSaved : d.empty));
        count.textContent = results.length + ' / ' + rows.length;
        previous.disabled = page === 1;
        next.disabled = page === pages;
        pageLabel.textContent = d.page + ' ' + page + ' / ' + pages;
        paging.hidden = pages < 2;
      }
      function filter(first = true) {
        const terms = search.value.trim().toLowerCase().split(/\s+/);
        const selected = tier.value;
        results = rows.filter(u => {
          if (pressed(starred) && !favourites.has(u.key)) return false;
          if (pressed(changed) && !u.modified) return false;
          if (selected === 'boss' ? !u.boss : selected === 'other' ? u.tier || u.boss
              : selected !== 'all' && selected !== u.tier) return false;
          return matches(terms, [u.name, u.baseName, u.tier, u.category, u.boss ? d.boss : '']);
        });
        pages = Math.max(1, Math.ceil(results.length / size));
        page = first ? 1 : Math.min(page, pages);
        paint();
      }
      function move(increment) {
        page = Math.max(1, Math.min(page + increment, pages));
        paint();
        grid.querySelector('.pl-star')?.focus({ preventScroll: true });
        bar.scrollIntoView({ block: 'start' });
      }
      function reset() {
        search.value = '';
        tier.value = 'all';
        for (const btn of [starred, changed]) btn.setAttribute('aria-pressed', 'false');
        filter();
        search.focus();
      }
      search.oninput = tier.onchange = () => filter();
      filter();
    });
  }
  return Object.freeze({ home, mirage, uniques });
})();
