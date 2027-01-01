const labyrinthMap = (() => {
  let tier = 'normal', date = '', mode = 'shortest', timer, version = 0;
  return async (root, lang, read, signal) => {
    const request = ++version;
    clearInterval(timer);
    const tr = (ru,en) => lang === 'ru' ? ru : en;
    const tiers = {normal:tr('Обычный','Normal'), cruel:tr('Жестокий','Cruel'),
      merciless:tr('Безжалостный','Merciless'), uber:tr('Вечный / Убер','Eternal / Uber')};
    const routes = {shortest:tr('Кратчайший путь к Изаро','Shortest path to Izaro'),
      shrines:tr('Тёмные святыни','Darkshrines'), keys:tr('Все ключи и Аргус','All keys and Argus')};
    const icons = {
      start:['▶','var(--info)','Вход','Entrance'], boss:['☠','var(--danger-hi)','Изаро','Izaro'],
      Hidden:['♜','var(--ok-hi)','Тёмная святыня','Darkshrine'], Argus:['♞','var(--danger-hi)','Аргус','Argus'],
      GoldKey:['⚿','var(--accent-hi)','Золотой ключ','Golden key'], GoldDoor:['▥','var(--accent-hi)','Золотая дверь','Golden door'],
      SilverKey:['⚿','var(--text)','Серебряный ключ','Silver key'], SilverDoorReward:['▣','var(--text)','Серебряная дверь и тайник','Silver door and cache'],
      SecretPassage:['⇄','var(--poe-gem)','Тайный проход','Secret passage'], Trinket:['♢','var(--accent-hi)','Забытый реликварий','Forgotten reliquary'],
      Gauntlet:['♨','var(--poe-magic)','Коридор ловушек','Gauntlet'], Puzzle:['✦','var(--poe-magic)','Головоломка','Puzzle'],
      Payload:['◈','var(--poe-magic)','Сопровождение','Escort']
    };
    const mechanics = {ChronoStatues:['Статуи времени','Chrono statues'],ToggleStatues:['Переключаемые статуи','Toggle statues'],
      Portals:['Порталы защитников','Portals'],Gargoyles:['Горгульи','Gargoyles'],Lieutenants:['Лейтенанты','Lieutenants'],
      PowerSymbols:['Символы силы','Power symbols'],PowerPylons:['Пилоны силы','Power pylons'],Elemental:['Стихии','Elementals'],
      ChargeDisruptors:['Прерыватели зарядов','Charge disruptors'],Pedestals:['Пьедесталы','Pedestals'],BossFriend:['Союзник Изаро','Izaro’s ally']};
    const key = id => id === 'GoldDoorModal' ? 'GoldDoor' : id;
    const label = id => icons[key(id)] ? tr(...icons[key(id)].slice(2)) :
      tr(...(mechanics[id.replace(/(Normal|Cruel|Merciless|Endgame)?\d+$/,'')] || [id,id]));
    const marks = r => [...(!r.index ? ['start'] : []), ...(r.izaro ? ['boss'] : []),
      ...r.secrets.map(s=>key(s.id)).filter(k=>icons[k])];
    const summary = r => r.secrets.map(s=>label(s.id)).join(' · ');
    const labels = {
      ru: { date: 'Дата по UTC', today: 'Сегодня', route: 'Маршрут', loading: 'Загрузка…', rooms: 'Комнаты', unavailable: 'Путь недоступен',
        reset: 'Сброс через', details: 'Подробности', seed: 'Сид', reward: 'Финал даёт 1 ключ от сокровищницы плюс бонусы святынь.',
        on: 'На маршруте', off: 'Вне маршрута', none: 'Без особых событий', chest: 'Возможная награда — Любопытный ларец',
        exits: 'Выходы', failed: 'Не удалось загрузить карту. Проверьте дату.' },
      en: { date: 'UTC date', today: 'Today', route: 'Route', loading: 'Loading…', rooms: 'Rooms', unavailable: 'Route unavailable',
        reset: 'Reset in', details: 'Details', seed: 'Seed', reward: 'Final reward is 1 Treasure Key plus shrine bonuses.',
        on: 'On route', off: 'Off route', none: 'No special events', chest: 'Possible reward — Curious Lockbox',
        exits: 'Exits', failed: 'Map unavailable. Check the date.' }
    };
    const d = labels[lang] || labels.ru;
    const { node, button, disclosure } = window.bsUI;
    const svg = (tag, attrs, ...children) => {
      const el = document.createElementNS('http://www.w3.org/2000/svg', tag);
      for (const [k, v] of Object.entries(attrs)) el.setAttribute(k, v);
      el.append(...children);
      return el;
    };
    const reload = () => labyrinthMap(root, lang, read, signal);
    const bar = node('div', 'lm-bar');
    Object.entries(tiers).forEach(([k, title]) => {
      const btn = button(title, 'btn', () => { tier = k; reload(); });
      btn.dataset.tier = k;
      btn.setAttribute('aria-pressed', String(tier === k));
      bar.append(btn);
    });
    const calendar = node('input');
    Object.assign(calendar, { type: 'date', min: '1970-01-01', value: date });
    calendar.setAttribute('aria-label', d.date);
    calendar.onchange = () => { date = calendar.value; reload(); };
    const today = button(d.today, 'btn', () => { date = ''; reload(); });
    today.dataset.today = '';
    const selectRoute = node('select');
    selectRoute.setAttribute('aria-label', d.route);
    for (const [value, title] of Object.entries(routes)) selectRoute.append(new Option(title, value));
    selectRoute.value = mode;
    selectRoute.onchange = () => { mode = selectRoute.value; reload(); };
    bar.append(calendar, today, selectRoute);
    const legend = node('div', 'lm-legend', node('span', '', '━ ' + d.route));
    for (const [k, [symbol]] of Object.entries(icons)) {
      const mark = node('b', 'lm-sym', symbol);
      mark.dataset.kind = k;
      legend.append(node('span', '', mark, label(k)));
    }
    const chart = node('div', 'lm-chart', d.loading);
    const aside = node('aside');
    const box = node('div', 'lm', bar, node('div', 'lm-body', chart, aside), legend);
    root.replaceChildren(box);
    try {
      const res = await read('/api/labyrinth?difficulty=' + tier + (date ? '&date=' + date : ''));
      if (!res.ok) throw Error();
      if (signal.aborted || !box.isConnected || version !== request) return;
      const info = res.data;
      calendar.value = info.date;
      const { rooms, edges } = info.graph, path = info.graph[mode];
      const xy = r => [39 + 90 * (r.slot * 4 + r.x), 72 + r.y * 122];
      const map = svg('svg', { viewBox: '0 0 1070 380', role: 'group', 'aria-label': tiers[tier] },
        svg('path', { stroke: 'var(--border-hi)', 'stroke-dasharray': '4 7', d: 'M354 18V362M714 18V362' }));
      for (const e of edges) {
        const [x,y] = xy(rooms[e.from]), [u,v] = xy(rooms[e.to]);
        const active = path.some((n,i) => (n === e.from && path[i + 1] === e.to) || (n === e.to && path[i + 1] === e.from));
        const color = e.kind === 'gold' ? 'var(--accent-hi)' : e.kind === 'secret' ? 'var(--poe-gem)' : active ? 'var(--info)' : 'var(--border-hi)';
        const via = e.kind === 'secret' ? `Q ${(x + u) / 2} ${(y + v) / 2 - 45}` : 'L';
        map.append(svg('path', { class: active ? 'lm-route' : '', stroke: color, 'stroke-width': active ? 5 : 2.5,
          fill: 'none', 'stroke-dasharray': e.kind === 'secret' ? '7 6' : 'none', d: `M ${x} ${y} ${via} ${u} ${v}` }));
      }

      const ordered = node('ol', 'lm-steps');
      ordered.setAttribute('aria-label', d.route);
      const detail = node('div', 'lm-detail');
      detail.setAttribute('aria-live', 'polite');
      const time = node('time');
      function select(i) {
        const r = rooms[i];
        box.querySelectorAll('[data-room]').forEach(el => {
          el.classList.toggle('selected', +el.dataset.room === i);
          el.setAttribute('aria-pressed', String(+el.dataset.room === i));
        });
        const exits = node('div', 'lm-exits', d.exits);
        for (const next of new Set(r.links)) {
          const link = button(next + 1, 'btn sm', () => {
            select(next);
            detail.focus({ preventScroll: true });
          });
          link.dataset.exit = next;
          exits.append(link);
        }
        detail.tabIndex = -1;
        detail.replaceChildren(node('h3', '', (i + 1) + ' · ' + r.name), node('small', '', path.includes(i) ? d.on : d.off),
          node('p', '', summary(r) || d.none));
        if (r.secrets.some(s => ['Gauntlet', 'Puzzle', 'Payload'].includes(s.id))) detail.append(node('p', '', d.chest));
        detail.append(exits);
      }
      for (const room of rooms) {
        const index = room.index, list = marks(room);
        const color = room.izaro ? 'var(--danger-hi)' : path.includes(index) ? 'var(--info)' : 'var(--muted)';
        const title = [index + 1, room.name, summary(room)].filter(Boolean).join(' · ');
        const group = svg('g', { transform: 'translate(' + xy(room) + ')', tabindex: 0, role: 'button', 'data-room': index, 'aria-label': title },
          svg('title', {}, title),
          svg('circle', { r: 20, stroke: color, 'stroke-width': 2.5, fill: path.includes(index) ? 'var(--surface-2)' : 'var(--surface-1)' }),
          svg('text', { y: 6, fill: 'var(--text)' }, String(index + 1)));
        list.forEach((k,i) => group.append(svg('text', { x: (i - (list.length - 1) / 2) * 23,
          y: -27, fill: icons[k][1], 'font-size': 23 }, icons[k][0])));
        group.onclick = () => select(index);
        group.onkeydown = e => { if (['Enter',' '].includes(e.key)) { e.preventDefault(); select(index); } };
        map.append(group);
      }
      const addStep = (list, i) => {
        const btn = button((i + 1) + ' · ' + rooms[i].name, 'btn', () => select(i));
        btn.dataset.room = i;
        list.append(node('li', '', btn));
      };
      for (const i of path) addStep(ordered, i);
      const allRooms = node('ul', 'lm-steps');
      for (const r of rooms) addStep(allRooms, r.index);
      chart.replaceChildren(map, node('div', 'lm-path', path.length ? path.map(i => i + 1).join(' → ') : d.unavailable),
        ordered, disclosure(d.rooms, [allRooms], 'lm-room-list'));
      aside.append(node('small', '', d.reset + ' ', time, ' UTC'),
        disclosure(d.details, [node('small', '', d.seed + ' ' + info.seed)]), detail, node('h3', '', label('boss')),
        ...rooms.filter(r => r.izaro).map(r => node('p', '', r.izaro + ' (#' + (r.index + 1) + ') · ' + summary(r))),
        node('small', '', d.reward));
      select(0);
      function tick() {
        if (!box.isConnected || signal.aborted) return clearInterval(timer);
        const ms = Date.parse(info.reset) - Date.now();
        if (ms <= 0) return read.refresh();
        time.textContent = new Date(ms).toISOString().slice(11, 19);
      }
      timer = setInterval(tick, 1000);
      const activeTimer = timer;
      signal.addEventListener('abort', () => clearInterval(activeTimer), { once: true });
      tick();
    } catch {
      if (signal.aborted || !box.isConnected || version !== request) return;
      chart.textContent = d.failed;
    }
  };
})();
