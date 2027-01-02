// Admin only. The portal receives no book data or controls.
window.spectreAdmin = (() => {
  'use strict';
  const el = bsDom.el;
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  const path = '/api/spectres';
  const playerKey = p => new URLSearchParams({ account: p.account, league: p.league, character: p.character }).toString();
  const visible = () => chSubTab === 'spectres' && !$('panelChallenges').classList.contains('hidden');
  const hint = text => el('div', 'field-hint', text);
  const title = (text, badge) => el('div', 'spectre-title', el('h3', null, text), badge);
  let state, saved, current, book, failure, request, view, writing = false;
  let search = '', favorites = false;

  function labels() {
    return {
      enabled: tr('Библиотека спектров', 'Spectre library'),
      quota: tr('Записей на персонажа', 'Entries per character')
    };
  }

  function errorText(code) {
    switch (code) {
      case 'local_only': return tr('Библиотека доступна только с локального компьютера.', 'The library requires local access.');
      case 'off': case 'disabled': return tr('Библиотека выключена.', 'The library is disabled.');
      case 'busy': return tr('Операция ещё выполняется. Повторите позже.', 'An operation is in progress. Try again later.');
      case 'offline': return tr('Персонаж вышел из игры. Обновите список.', 'Character offline. Refresh the list.');
      case 'invalid': return tr('Проверьте выбранного персонажа и параметры.', 'Check the character and settings.');
      case 'missing': return tr('Запись не найдена. Обновите книгу.', 'Entry not found. Refresh the book.');
      case 'quota': return tr('В книге нет места. Проверьте лимит записей.', 'The book is full. Check the entry limit.');
      case 'itemised': return tr('Право на редкое тело нельзя подтвердить. Размещение запрещено.', 'Ownership of this itemised corpse cannot be verified. Placement is blocked.');
      case 'bank': return tr('Этого вида нет в банке спектров.', 'This species is missing from the spectre bank.');
      case 'unsafe': return tr('Нужны живой владелец вне города, восстановленные существа и свободная клетка.', 'Placement requires a living owner outside town, restored summons and an open tile.');
      case 'storage': return tr('Хранилище книги недоступно.', 'Book storage is unavailable.');
      case 'conflict': return tr('Настройки изменились. Нажмите «Отменить правки» и внесите изменения заново.',
        'Settings changed. Choose Discard edits to reload, then reapply your changes.');
      default: return tr('Не удалось выполнить запрос. Проверьте доступ и повторите.', 'Request failed. Check access and retry.');
    }
  }

  function button(text, run, props) {
    const node = el('button', { type: 'button', class: 'btn', ...props }, text);
    node.onclick = run;
    return node;
  }

  const dirty = () => Boolean(state && (state.config.enabled !== saved.enabled || state.config.quota !== saved.quota));

  function selectPlayer(p) {
    if (!p || !current || playerKey(p) !== playerKey(current)) {
      search = '';
      favorites = false;
    }
    current = p;
    book = null;
  }

  function accept(data) {
    state = data;
    saved = { ...data.config };
    globalThis.bsAdmin?.rememberConfig(state);
    const online = data.active ? data.players || [] : [];
    selectPlayer(online.find(p => current && playerKey(p) === playerKey(current)) || online[0]);
    studioNav.refresh('challenges');
  }

  async function read(player) {
    if (!visible() || writing) return;
    const token = request = { player };
    const signal = studioSignal;
    failure = null;
    book = null;
    draw();
    const result = await apiRequest(path + (player ? '?' + playerKey(player) : ''),
      { cache: 'no-store', silentError: true, signal });
    if (token !== request) return;
    request = null;
    if (!visible() || signal.aborted) return;
    if (!result.ok) failure = result.code || 'unavailable';
    else if (player) book = result.data;
    else {
      accept(result.data);
      if (current) return read(current);
    }
    draw();
  }

  function reload() {
    if (!visible()) {
      if (!dirty()) state = null;
      return;
    }
    return read();
  }

  async function write(action, entry) {
    if (writing || request || !state) return;
    const settings = action === 'config';
    const owner = current;
    if (!settings && (!owner || !book)) return;
    if (action === 'remove' && !await bsConfirm(tr('Удалить запись из книги?', 'Remove this entry from the book?') +
      ' ' + (entry.name || entry.id))) return;
    if (writing || request || !visible() || owner !== current) return;
    const body = settings ? { action, config: state.config, version: state.version }
      : { action, account: owner.account, league: owner.league, character: owner.character, id: entry?.id || '' };
    writing = true;
    failure = null;
    draw();
    const result = await apiRequest(path, {
      method: 'POST', silentError: true, headers: { 'Content-Type': 'application/json', 'X-BS-Spectres': '1' },
      body: JSON.stringify(body)
    });
    writing = false;
    if (!result.ok) {
      bsToast(errorText(result.code), 'error');
      if (!settings && result.code === 'offline') { book = null; failure = 'offline'; }
    } else {
      if (settings) accept(result.data);
      else book = result.data;
      bsToast(settings ? tr('Настройки сохранены', 'Settings saved') :
        action === 'place' ? tr('Тело размещено', 'Corpse placed') : tr('Книга обновлена', 'Book updated'), 'ok');
      if (settings && current && visible()) return read(current);
    }
    draw();
  }

  function save() {
    if (!state || !dirty()) return;
    const q = state.config.quota;
    if (!Number.isInteger(q) || q < 1 || q > 256)
      return bsToast(tr('Укажите целое число от 1 до 256.', 'Enter a whole number from 1 to 256.'), 'error');
    return write('config');
  }

  function settingsCard() {
    const l = labels();
    const enabled = el('input', { type: 'checkbox', id: 'spectresEnabled', checked: state.config.enabled });
    const quota = el('input', { type: 'number', class: 'input-sm', required: true, min: 1, max: 256, step: 1, value: state.config.quota });
    enabled.onchange = quota.oninput = () => {
      state.config.enabled = enabled.checked;
      state.config.quota = quota.valueAsNumber;
      studioNav.refresh('challenges');
    };
    return el('div', 'card spectre-settings',
      el('div', 'spectre-bar',
        bsSprites.frame('Art/2DItems/Gems/RaiseSpectre', { kind: 'gem', size: 32 }),
        el('label', 'chk-label', enabled, l.enabled),
        el('span', state.active ? 'badge ok' : 'badge', state.active ? tr('Активна', 'Active') : tr('Выключена', 'Off')),
        el('label', 'spectre-bar', l.quota, quota),
        button(tr('Обновить', 'Refresh'), () => dirty() ? read(current) : reload(), { disabled: Boolean(request) })),
      state.external ? el('div', 'studio-notice warning', tr('Загружен spectremanager. Библиотека Balance Studio заблокирована.',
        'spectremanager is loaded. The Balance Studio library is blocked.')) :
        hint(tr('В игре используйте /spectres. Книга и избранное хранятся отдельно для каждого персонажа.',
          'Use /spectres in game. Each character has a separate book and favorites.')));
  }

  function details(row, format, pair, unknown) {
    return [
      el('dl', 'spectre-values', pair(tr('Уровень', 'Level'), format(row.level)),
        pair(tr('Базовая меткость', 'Base accuracy'), format(row.baseAccuracy)),
        pair(tr('Базовое уклонение', 'Base evasion'), format(row.baseEvasion))),
      el('details', null,
        el('summary', null, tr('Умения и свойства', 'Abilities and modifiers')),
        hint(row.variety || unknown),
        el('strong', null, tr('Умения', 'Abilities')),
        row.abilities?.length ? row.abilities.map(a => el('div', 'spectre-bar',
          a.name || unknown, tr('Расчётный DPS ', 'Estimated DPS ') + format(a.dps),
          tr('Шанс крита ', 'Crit chance ') + format(a.criticalChance, '%'))) : hint(unknown),
        el('strong', null, tr('Свойства', 'Modifiers')),
        row.modifiers?.length ? row.modifiers.map(m => el('div', null, m)) : hint(unknown))
    ];
  }

  function renderBook() {
    const entries = book.entries || [];
    const list = el('div', 'spectre-list');
    const filter = el('input', { type: 'search', value: search, placeholder: tr('Поиск по виду', 'Search species'),
      'aria-label': tr('Поиск по виду', 'Search species') });
    const only = el('input', { type: 'checkbox', checked: favorites });
    function update() {
      search = filter.value;
      favorites = only.checked;
      const q = search.trim().toLowerCase();
      const matches = entries.filter(e => (!favorites || e.favorite) && [e.name, e.id].some(s => s?.toLowerCase().includes(q)));
      list.replaceChildren(...matches.map(e => {
        const name = e.name || e.id;
        const blocked = e.itemised || !e.canPlace;
        const reason = e.itemised ? tr('Редкое тело заблокировано', 'Itemised corpse blocked') :
          blocked ? tr('Размещение недоступно', 'Placement unavailable') : null;
        return el('div', 'spectre-row',
          button(bsSprites.glyph('star', 18), () => write('favorite', e), {
            'aria-pressed': String(e.favorite), 'aria-label': tr('Избранное · ', 'Favorite · ') + name }),
          el('div', 'spectre-entry', el('strong', { title: e.id }, name), reason && hint(reason)),
          button(tr('Выложить', 'Place'), () => write('place', e), { disabled: blocked }),
          button(tr('Удалить', 'Remove'), () => write('remove', e)));
      }));
      if (!matches.length) list.append(hint(entries.length ? tr('Совпадений нет.', 'No matches.') :
        tr('Книга пуста. Импортируйте виды из банка.', 'Book empty. Import species from the bank.')));
    }
    filter.oninput = only.onchange = update;
    update();
    return el('div', 'card spectre-book',
      title(tr('Личная книга', 'Personal book'), el('span', 'badge', entries.length + ' / ' + saved.quota)),
      el('div', 'spectre-bar', filter, el('label', 'chk-label', only, tr('Избранное', 'Favorites')),
        button(tr('Импорт из банка', 'Import from bank'), () => write('import'))),
      hint(tr('Запись не даёт права на тело. Размещение доступно живому владельцу вне города. Редкие тела заблокированы.',
        'An entry grants no corpse rights. Placement requires a living owner outside town. Itemised corpses are blocked.')),
      list);
  }

  function draw() {
    if (!visible()) return;
    const panel = el('fieldset', { class: 'spectre-panel', disabled: writing || (!!request && !request.player),
      'aria-label': labels().enabled, 'aria-busy': String(writing || !!request) });
    if (state) panel.append(settingsCard());
    if (current) {
      const select = el('select', { 'aria-label': tr('Персонаж', 'Character') }, state.players.map((p, i) =>
        el('option', { value: i, selected: p === current }, [p.character, p.league, p.account].join(' · '))));
      select.onchange = () => { selectPlayer(state.players[select.selectedIndex]); read(current); };
      panel.append(el('div', 'spectre-bar', el('label', 'spectre-bar', tr('В игре', 'Online'), select),
        book && el('span', 'badge', tr('Выложено тел · ', 'Corpses placed · ') + book.laid)));
    } else if (state?.active) panel.append(hint(tr('Нет персонажей в игре.', 'No characters online.')));
    if (failure) panel.append(el('div', { class: 'studio-notice warning', role: 'alert' }, errorText(failure),
      button(tr('Повторить', 'Retry'), () => dirty() ? read(current) : reload())));
    if (request) panel.append(el('div', { role: 'status' }, tr('Загрузка…', 'Loading…')));
    if (book) panel.append(el('div', 'spectre-grid',
      el('div', 'card spectre-inspector', title(tr('Активные спектры', 'Active spectres'),
        el('span', 'badge', book.spectres?.length || '0')),
        book.spectres?.length ? renderActiveSpectres(book.spectres, tr, el, details) :
          hint(tr('Нет активных спектров.', 'No active spectres.'))),
      renderBook()));
    $('chContent').replaceChildren(panel);
  }

  function mount(root) {
    if (!visible()) return;
    if (view === studioSignal && root.querySelector('.spectre-panel')) return draw();
    view = studioSignal;
    if (writing) return draw();
    if (!dirty()) return reload();
    return current ? read(current) : draw();
  }

  return { get state() { return state; }, get labels() { return labels(); }, get dirty() { return dirty(); },
    mount, reload, save };
})();
