// Private, in-memory views. Never persist targets, session information or search terms.
const v14Private = (() => {
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  function node(tag, text, id) {
    const n = document.createElement(tag);
    if (text != null) n.textContent = text;
    if (id) n.id = id;
    return n;
  }
  function tools(...children) {
    const row = node('div');
    row.className = 'v14-tools';
    row.append(...children);
    return row;
  }
  function button(text, run, disabled = false, id) {
    const b = node('button', text, id);
    b.type = 'button';
    b.className = 'btn-sm';
    b.disabled = disabled;
    b.onclick = run;
    return b;
  }
  function label(text, field, id) {
    const l = node('label');
    l.append(node('span', text, id), field);
    return l;
  }
  function option(select, text, value) {
    const o = node('option', text);
    o.value = value;
    select.append(o);
  }
  function search(value, submit) {
    const field = node('input');
    field.type = 'search';
    field.maxLength = 80;
    field.value = value;
    field.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); submit(field.value); } };
    return tools(label(tr('Поиск', 'Search'), field), button(tr('Найти', 'Find'), () => submit(field.value)));
  }
  function pager(data, go) {
    const count = Math.max(1, Math.ceil(data.total / 12));
    const out = node('output', data.page + ' / ' + count);
    out.setAttribute('aria-live', 'polite');
    return tools(button(tr('Назад','Previous'), () => go(data.page-1), data.page <= 1), out,
      button(tr('Далее','Next'), () => go(data.page+1), data.page >= count));
  }
  function table(head, rows) {
    const region = node('div');
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', head[0]);
    region.tabIndex = 0;
    const grid = node('table'), titles = node('tr');
    for (const text of head) {
      const th = node('th', text);
      th.scope = 'col';
      titles.append(th);
    }
    grid.append(titles);
    for (const values of rows) {
      const row = node('tr');
      for (const value of values) {
        const cell = node('td');
        cell.append(value ?? '—');
        row.append(cell);
      }
      grid.append(row);
    }
    region.append(grid);
    if (!rows.length) region.append(node('p', tr('Ничего не найдено','No results')));
    return region;
  }
  function reader() {
    let controller, generation = 0;
    function cancel() { generation++; controller?.abort(); }
    async function get(url, done, failed) {
      cancel();
      const seq = generation;
      controller = new AbortController();
      const r = await apiRequest('/api/v14/' + url, { signal: controller.signal }, () => seq === generation);
      if (seq !== generation) return;
      if (r.ok) done(r.data);
      else failed(r.status);
    }
    return { get, cancel };
  }
  const post = (path, body) => apiRequest('/api/v14/' + path, {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body)
  });

  function listings(trade) {
    const key = trade ? 'trade' : 'inspect', id = trade ? 'v1443' : 'v1445';
    const read = reader();
    let root, targets = [], selected = -1, saved, query = '', filter = '', error = false, busy = false;
    function failure() { error = true; busy = false; paint(); }
    function load(page = 1, tab = saved?.tab) {
      saved = null;
      error = false;
      read.cancel();
      const target = targets[selected];
      busy = !!target;
      paint();
      if (!target) return;
      const params = new URLSearchParams({ token: target.token, page, q: query, lang });
      if (!trade && tab >= 0) params.set('tab', tab);
      read.get(key + '?' + params, data => { saved = data; busy = false; paint(); }, failure);
    }
    function refresh() {
      selected = -1;
      targets = [];
      query = '';
      saved = null;
      busy = true;
      error = false;
      paint();
      read.get('inspect/targets' + (filter ? '?q=' + encodeURIComponent(filter) : ''), data => {
        targets = data.rows;
        busy = false;
        paint();
      }, failure);
    }
    function paint() {
      if (!root) return;
      const controls = node('select');
      option(controls, tr('Выберите тайник', 'Select stash'), '-1');
      targets.forEach((t,i) => option(controls, (trade ? tr('Витрина ', 'Store ') + (i+1) : t.account) + ' · ' + t.league, String(i)));
      controls.value = String(selected);
      controls.onchange = () => { selected = Number(controls.value); query = ''; load(1, null); };
      const top = tools(label(trade ? tr('Объявления','Listings') : tr('Аккаунт','Account'), controls, id+'Main'),
        button(error ? tr('Повторить','Retry') : tr('Обновить','Refresh'), refresh));
      root.replaceChildren(top);
      if (!trade) {
        const tabs = node('select');
        for (const t of saved?.tabs || []) option(tabs,t.name,String(t.index));
        tabs.value = String(saved?.tab ?? -1);
        tabs.disabled = !saved?.tabs.length;
        tabs.onchange = () => load(1, Number(tabs.value));
        top.append(label(tr('Вкладка','Tab'), tabs, id+'Second'), button(tr('Приоритет вкладок','Tab priority'), () =>
          switchTab('campaign','qol',{ depositRoute:true, legacyFocus:'#v1448Title', force:true })));
        if (selected < 0) root.append(search(filter, s => { filter = s; refresh(); }));
      }
      root.append(node('p', trade ? tr('Сохранённые объявления. Цена при покупке может отличаться.', 'Saved listings. The purchase price may differ.')
        : tr('Сохранённый снимок может отличаться от открытого тайника.', 'The saved snapshot may lag behind the open stash.')));
      if (selected >= 0) root.append(search(query, s => { query = s; load(); }));
      if (error || busy || !targets.length) root.append(node('p', error ? tr('Не удалось загрузить данные.', 'Could not load data.')
        : busy ? tr('Загрузка…','Loading…') : tr('Ничего не найдено','No results')));
      if (!saved) return;
      const more = node('details');
      if (trade) {
        v14TradeRows(root, more, saved, id);
      } else {
        const status = { allowed:tr('доступны','allowed'), denied:tr('нет','denied'), unknown:tr('неизвестно','unknown') };
        root.append(tools(node('strong',tr('Права гильдии','Guild permissions'),id+'Guild'), node('span',status[saved.guild.manage])));
        const cells = node('pre');
        const w = Math.min(255, saved.width || 12), h = Math.min(255, saved.height || 12);
        const grid = Array.from({length:h}, () => Array(w).fill('·'));
        saved.rows.forEach((r,i) => {
          for (let y=r.y; y<Math.min(h,r.y+r.h); y++)
            for (let x=r.x; x<Math.min(w,r.x+r.w); x++) grid[y][x] = String.fromCharCode(65+i);
        });
        cells.textContent = grid.map((row,y) => String(y).padStart(2,' ')+'  '+row.join(' ')).join('\n');
        const region = node('div');
        region.setAttribute('role','region');
        region.setAttribute('aria-label',tr('Схема страницы','Page layout'));
        region.tabIndex = 0;
        region.append(cells);
        root.append(node('p',tr('Схема текущей страницы. Точки обозначают ячейки без показанных предметов.', 'Current page. Dots mark cells without displayed items.')),region);
        more.append(node('summary',tr('Сохранённые предметы','Saved items'),id+'More'),
          table([tr('Предмет','Item'),'X, Y',tr('Размер','Size'),tr('Количество','Stack')],
            saved.rows.map((r,i) => [String.fromCharCode(65+i)+' · '+r.name, r.x+', '+r.y, r.w+' × '+r.h, String(r.stack)])));
      }
      root.append(more,pager(saved,p => load(p)));
    }
    BS14.register({ id, key, tab: trade ? 'gamba' : 'access',
      title: trade ? { ru:'Асинхронная торговля', en:'Asynchronous trade' } : { ru:'Инспектор тайника', en:'Stash inspector' },
      mount(panel) { root = node('div'); panel.append(root); },
      enter() { refresh(); },
      localize() { if (saved) load(saved.page); else paint(); },
      leave() { read.cancel(); targets = []; selected = -1; saved = null; filter = query = ''; root?.replaceChildren(); }
    });
  }
  return { tr, node, label, tools, option, button, search, table, pager, reader, post, listings };
})();
v14Private.listings(false);
