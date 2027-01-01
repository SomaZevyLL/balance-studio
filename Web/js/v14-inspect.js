// Targets, credentials and results remain in memory. Trade can save explicit item filters only.
const v14Private = (() => {
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  const resetListeners = [];

  function node(tag, text, id, cls) {
    const n = document.createElement(tag);
    if (text != null) n.textContent = text;
    if (id) n.id = id;
    if (cls) n.className = cls;
    return n;
  }
  function tools(...children) {
    const row = node('div', null, null, 'v14-tools');
    row.append(...children);
    return row;
  }
  function button(text, run, disabled = false, id, cls = 'btn-sm') {
    const b = node('button', text, id, cls);
    b.type = 'button';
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
  function search(value, submit, placeholder) {
    const field = node('input');
    field.type = 'search';
    field.maxLength = 80;
    field.value = value;
    if (placeholder) field.placeholder = placeholder;
    field.onkeydown = e => { if (e.key === 'Enter') { e.preventDefault(); submit(field.value); } };
    return tools(label(tr('Поиск', 'Search'), field), button(tr('Найти', 'Find'), () => submit(field.value)));
  }
  function statePanel(kind, title, sub, retryFn) {
    const cls = kind === 'error'
      ? 'bsu-state-panel bsu-state-panel--error'
      : kind === 'warn'
        ? 'bsu-state-panel bsu-state-panel--warn'
        : kind === 'empty'
          ? 'bsu-state-panel bsu-state-panel--empty'
          : 'bsu-state-panel';
    const box = node('div', null, null, cls);
    box.setAttribute('role', kind === 'error' || kind === 'warn' ? 'alert' : 'status');
    const body = node('div', null, null, 'bsu-state-panel-body');
    body.append(node('div', title, null, 'bsu-state-panel-title'));
    if (sub) body.append(node('div', sub, null, 'bsu-state-panel-sub'));
    box.append(body);
    if (retryFn) box.append(button(tr('Повторить', 'Retry'), retryFn));
    return box;
  }
  function pager(data, go) {
    const count = Math.max(1, Math.ceil((data.total || 0) / 12));
    if (count <= 1) return null;
    const out = node('output', data.page + ' / ' + count);
    out.setAttribute('aria-live', 'polite');
    return tools(
      button(tr('Назад', 'Previous'), () => go(data.page - 1), data.page <= 1),
      out,
      button(tr('Далее', 'Next'), () => go(data.page + 1), data.page >= count)
    );
  }
  function table(head, rows, rowOpts) {
    const region = node('div');
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', head[0]);
    region.tabIndex = 0;
    const grid = node('table', null, null, 'bsu-table');
    const thead = node('thead');
    const titles = node('tr');
    for (const text of head) {
      const th = node('th', text);
      th.scope = 'col';
      titles.append(th);
    }
    thead.append(titles);
    const tbody = node('tbody');
    rows.forEach((values, idx) => {
      const row = node('tr');
      if (rowOpts && typeof rowOpts.onRow === 'function') rowOpts.onRow(row, idx);
      for (const value of values) {
        const cell = node('td');
        cell.append(value ?? '—');
        row.append(cell);
      }
      tbody.append(row);
    });
    grid.append(thead, tbody);
    region.append(grid);
    if (!rows.length) {
      region.append(statePanel('empty', tr('Ничего не найдено', 'No results')));
    }
    return region;
  }
  function reader() {
    let controller, generation = 0;
    function cancel() { generation++; controller?.abort(); }
    async function get(url, done, failed, opts) {
      cancel();
      const seq = generation;
      controller = new AbortController();
      const reqOpts = opts?.silentError
        ? { signal: controller.signal, silentError: true }
        : { signal: controller.signal };
      const r = await apiRequest('/api/v14/' + url, reqOpts, () => seq === generation);
      if (seq !== generation) return;
      if (r.ok) done(r.data);
      else failed(r.status);
    }
    return { get, cancel };
  }
  const post = (path, body) => apiRequest('/api/v14/' + path, {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body)
  });

  function renderStashGridAndItems(saved, selectedIdx, onSelect, id) {
    const split = node('div', null, null, 'bsu-stash-split');

    // Left pane: interactive stash page grid with shared highlight.
    const leftPane = node('div', null, null, 'bsu-stash-pane');
    leftPane.append(node('h3', tr('Схема страницы', 'Page layout'), null, 'bsu-stash-pane-title'));
    leftPane.append(node('p', tr('Нажмите на ячейку или строку таблицы, чтобы подсветить предмет.', 'Click a cell or item row to highlight it across grid and list.'), null, 'muted'));

    const w = Math.max(1, Math.min(255, Number(saved.width) || 12));
    const h = Math.max(1, Math.min(255, Number(saved.height) || 12));
    const rows = Array.isArray(saved.rows) ? saved.rows : [];
    const cellItemIdx = Array.from({ length: h }, () => Array(w).fill(-1));
    rows.forEach((r, i) => {
      const rx = Number(r.x) || 0, ry = Number(r.y) || 0;
      const rw = Math.max(1, Number(r.w) || 1), rh = Math.max(1, Number(r.h) || 1);
      for (let y = ry; y < Math.min(h, ry + rh); y++) {
        for (let x = rx; x < Math.min(w, rx + rw); x++) {
          if (y >= 0 && x >= 0) cellItemIdx[y][x] = i;
        }
      }
    });

    const gridRegion = node('div');
    gridRegion.setAttribute('role', 'region');
    gridRegion.setAttribute('aria-label', tr('Схема страницы', 'Page layout'));
    gridRegion.tabIndex = 0;

    if (w <= 24 && h <= 24) {
      const gridEl = node('div', null, id + 'Grid', 'bsu-stash-grid');
      gridEl.style.gridTemplateColumns = `repeat(${w}, auto)`;
      const isQuad = w > 12 || h > 12;
      for (let y = 0; y < h; y++) {
        for (let x = 0; x < w; x++) {
          const itemIdx = cellItemIdx[y][x];
          const occupied = itemIdx >= 0;
          const letter = occupied ? String.fromCharCode(65 + (itemIdx % 26)) : '·';
          const cell = node(occupied ? 'button' : 'span', letter);
          if (occupied) cell.type = 'button';
          cell.className = 'bsu-stash-cell'
            + (isQuad ? ' bsu-stash-cell--quad' : '')
            + (occupied ? ' bsu-stash-cell--occupied' : '')
            + (occupied && itemIdx === selectedIdx ? ' bsu-stash-cell--selected' : '');
          if (occupied) {
            const it = rows[itemIdx];
            cell.title = `${letter} · ${it.name || ''} (${it.x}, ${it.y} · ${it.w}×${it.h})`;
            cell.setAttribute('aria-pressed', String(itemIdx === selectedIdx));
            cell.onclick = () => onSelect(itemIdx === selectedIdx ? -1 : itemIdx);
          }
          gridEl.append(cell);
        }
      }
      gridRegion.append(gridEl);
    } else {
      const cells = node('pre');
      cells.textContent = cellItemIdx.map((row, y) =>
        String(y).padStart(2, ' ') + '  ' + row.map(i => i >= 0 ? String.fromCharCode(65 + (i % 26)) : '·').join(' ')
      ).join('\n');
      gridRegion.append(cells);
    }
    leftPane.append(gridRegion);

    // Right pane: Saved items list OPEN BY DEFAULT with shared highlight.
    const rightPane = node('div', null, null, 'bsu-stash-pane');
    rightPane.append(node('h3', tr('Сохранённые предметы', 'Saved items') + ' (' + rows.length + ')', id + 'More', 'bsu-stash-pane-title'));
    const tbl = table(
      [tr('Предмет', 'Item'), 'X, Y', tr('Размер', 'Size'), tr('Количество', 'Stack')],
      rows.map((r, i) => {
        const letter = String.fromCharCode(65 + (i % 26));
        const nameWrap = node('span');
        nameWrap.append(node('span', letter, null, 'bsu-stash-letter'), document.createTextNode(String(r.name || '—')));
        return [nameWrap, `${r.x}, ${r.y}`, `${r.w} × ${r.h}`, String(r.stack ?? 1)];
      }),
      {
        onRow(trEl, idx) {
          trEl.className = 'bsu-stash-row--clickable' + (idx === selectedIdx ? ' bsu-stash-row--selected' : '');
          trEl.setAttribute('aria-selected', String(idx === selectedIdx));
          trEl.onclick = () => onSelect(idx === selectedIdx ? -1 : idx);
        }
      }
    );
    rightPane.append(tbl);

    split.append(leftPane, rightPane);
    return split;
  }

  function listings(trade) {
    const key = trade ? 'trade' : 'inspect', id = trade ? 'v1443' : 'v1445';
    const read = reader();
    const searches = trade ? v14TradeSearches() : null;
    let root, targets = [], selected = -1, saved = null, selectedItem = -1;
    let query = '', filter = '', errorStatus = 0, busy = false;

    function resetState() {
      searches?.reset();
      read.cancel();
      targets = [];
      selected = -1;
      saved = null;
      selectedItem = -1;
      query = '';
      filter = '';
      errorStatus = 0;
      busy = false;
      root?.replaceChildren();
    }
    resetListeners.push(resetState);

    function failure(status) {
      searches?.reset();
      errorStatus = status || 500;
      busy = false;
      paint();
    }

    function load(page = 1, tab = saved?.tab) {
      searches?.pause();
      // Strictly clear previous owner/page data BEFORE requesting new data and cancel stale requests.
      saved = null;
      selectedItem = -1;
      errorStatus = 0;
      read.cancel();
      const target = targets[selected];
      busy = !!target;
      paint();
      if (!target) return;
      const params = new URLSearchParams({ token: target.token, page, q: query, lang });
      if (!trade && tab >= 0) params.set('tab', tab);
      read.get(key + '?' + params, data => {
        searches?.accepted(query, data.version);
        saved = data;
        selectedItem = -1;
        busy = false;
        paint();
      }, failure);
    }

    function refresh() {
      searches?.reset();
      read.cancel();
      selected = -1;
      targets = [];
      query = '';
      saved = null;
      selectedItem = -1;
      busy = true;
      errorStatus = 0;
      paint();
      read.get('inspect/targets' + (filter ? '?q=' + encodeURIComponent(filter) : ''), data => {
        targets = Array.isArray(data?.rows) ? data.rows : [];
        busy = false;
        paint();
      }, failure);
    }

    function renderErrorState() {
      if (errorStatus === 503) {
        return statePanel('warn',
          tr('Сервис временно недоступен', 'Service temporarily unavailable'),
          tr('Данные тайников сейчас недоступны. Повторите запрос позже.', 'Stash data is currently unavailable. Retry shortly.'),
          () => (selected >= 0 ? load(1, null) : refresh())
        );
      }
      if (errorStatus === 403 || errorStatus === 404) {
        return statePanel('warn',
          tr('Доступ ограничен', 'Access restricted'),
          tr('Недостаточно прав для чтения этого снимка.', 'Insufficient permissions to read this snapshot.'),
          refresh
        );
      }
      return statePanel('error',
        tr('Не удалось загрузить данные.', 'Could not load data.'),
        tr('Повторите попытку или обновите список.', 'Retry or refresh the list.'),
        () => (selected >= 0 ? load(1, null) : refresh())
      );
    }

    function paint() {
      if (!root) return;
      const controls = node('select');
      option(controls, trade ? tr('Выберите витрину', 'Select store') : tr('Выберите аккаунт', 'Select account'), '-1');
      targets.forEach((t, i) => option(
        controls,
        (trade ? tr('Витрина ', 'Store ') + (i + 1) : t.account) + ' · ' + t.league,
        String(i)
      ));
      controls.value = String(selected);
      controls.onchange = () => {
        searches?.reset();
        selected = Number(controls.value);
        query = '';
        load(1, null);
      };

      const top = tools(
        label(trade ? tr('Объявления', 'Listings') : tr('Аккаунт', 'Account'), controls, id + 'Main'),
        button(errorStatus ? tr('Повторить', 'Retry') : tr('Обновить', 'Refresh'), refresh)
      );
      root.replaceChildren(top);

      if (!trade) {
        const tabs = node('select');
        for (const t of saved?.tabs || []) option(tabs, t.name, String(t.index));
        tabs.value = String(saved?.tab ?? -1);
        tabs.disabled = !saved?.tabs?.length;
        tabs.onchange = () => load(1, Number(tabs.value));
        top.append(
          label(tr('Вкладка', 'Tab'), tabs, id + 'Second'),
          button(tr('Вкладки сундука', 'Stash tabs'), () => {
            if (typeof switchTab === 'function') switchTab('access', 'stash', { force: true });
          }),
          button(tr('Приоритет вкладок', 'Tab priority'), () => {
            if (typeof switchTab === 'function') {
              switchTab('campaign', 'qol', { depositRoute: true, legacyFocus: '#v1448Title', force: true });
            }
          })
        );
        if (selected < 0) root.append(search(filter, s => { filter = s; refresh(); }, tr('Фильтр аккаунтов…', 'Filter accounts…')));
      }

      root.append(node('p', trade
        ? tr('Сохранённые объявления (только просмотр, владелец скрыт). Цена при покупке может отличаться.',
          'Saved listings (read-only, owner hidden). The purchase price may differ.')
        : tr('Только чтение сохранённого снимка. Права редактирования и выдачи вкладок находятся отдельно в «Вкладки сундука».',
          'Read-only saved snapshot. Granting and editing tabs is kept separately under Stash Tabs.'), null, 'muted'));

      if (selected >= 0) {
        const run = s => { searches?.stop(); query = s.trim(); load(); };
        const form = search(query, run, tr('Поиск предметов…', 'Search items…'));
        root.append(form);
        if (trade && saved) searches.paint(form, query, saved.version, run, () => load(saved.page));
      }

      if (errorStatus) {
        root.append(renderErrorState());
        return;
      }
      if (busy) {
        root.append(statePanel('loading', tr('Загрузка…', 'Loading…')));
        return;
      }
      if (!targets.length) {
        root.append(statePanel('empty',
          trade ? tr('Витрины с объявлениями не найдены', 'No trade storefronts found') : tr('Сохранённые тайники не найдены', 'No saved stashes found'),
          tr('Нажмите «Обновить» после входа игроков в игру.', 'Click Refresh once players have saved stash data.')
        ));
        return;
      }
      if (!saved) return;

      if (trade) {
        v14TradeRows(root, saved, id);
      } else {
        const manage = saved.guild?.manage || 'unknown';
        const guildLabels = {
          allowed: tr('разрешено', 'allowed'),
          denied: tr('запрещено', 'denied'),
          unknown: tr('неизвестно', 'unknown'),
        };
        const guildCls = manage === 'allowed'
          ? 'bsu-guild-pill bsu-guild-pill--allowed'
          : manage === 'denied'
            ? 'bsu-guild-pill bsu-guild-pill--denied'
            : 'bsu-guild-pill bsu-guild-pill--unknown';

        const guildBar = node('div', null, null, 'bsu-guild-bar');
        const guildLeft = tools(
          node('strong', tr('Права гильдии', 'Guild permissions'), id + 'Guild'),
          node('span', guildLabels[manage] || guildLabels.unknown, id + 'GuildState', guildCls)
        );
        const guildNote = node('span', tr('Справочный статус · без изменения прав', 'Read-only status · never modifies permissions'), null, 'muted');
        guildBar.append(guildLeft, guildNote);
        root.append(guildBar);

        root.append(renderStashGridAndItems(saved, selectedItem, idx => {
          selectedItem = idx;
          paint();
        }, id));
      }

      const pgr = pager(saved, p => load(p));
      if (pgr) root.append(pgr);
    }

    BS14.register({
      id,
      key,
      tab: trade ? 'gamba' : 'access',
      title: trade ? { ru: 'Асинхронная торговля', en: 'Asynchronous trade' } : { ru: 'Инспектор тайника', en: 'Stash inspector' },
      mount(panel) { root = node('div'); panel.append(root); },
      enter() { refresh(); },
      localize() { if (saved) load(saved.page); else paint(); },
      leave() { resetState(); }
    });
  }

  function resetAll() {
    for (const fn of resetListeners) {
      try { fn(); } catch {}
    }
  }

  return { tr, node, label, tools, option, button, search, statePanel, table, pager, reader, post, listings, resetAll };
})();
v14Private.listings(false);
