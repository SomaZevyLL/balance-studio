const v14StashAffinities = (() => {
  const { tr, node, option, label, button, statePanel } = v14Private;
  const fields = {
    baseType: ['База', 'Base type'], itemClass: ['Класс', 'Item class'], rarity: ['Редкость', 'Rarity'],
    influence: ['Влияние', 'Influence'], identified: ['Опознан', 'Identified'], corrupted: ['Осквернён', 'Corrupted'],
    mirrored: ['Отражён', 'Mirrored'], itemLevel: ['Уровень предмета', 'Item level'], quality: ['Качество', 'Quality'],
    stackSize: ['Размер стопки', 'Stack size'], sockets: ['Гнёзда', 'Sockets'], links: ['Наибольшая связка', 'Largest link group'],
    mapTier: ['Тир карты', 'Map tier'], stat: ['Сумма значений свойства', 'Stat total'], tier: ['Лучший тир свойства', 'Best affix tier']
  };
  const picks = {
    rarity: { Normal: 'Обычная', Magic: 'Магическая', Rare: 'Редкая', Unique: 'Уникальная' },
    influence: { None: 'Нет', Shaper: 'Создатель', Elder: 'Древний', Crusader: 'Крестоносец',
      Redeemer: 'Избавительница', Hunter: 'Охотник', Warlord: 'Вождь' }
  };
  const messages = {
    match: ['Совпало', 'Match'], miss: ['Не совпало', 'No match'], disabled: ['Выключено', 'Disabled'],
    unknown: ['Значение неизвестно', 'Unknown value'], unidentified: ['Предмет не опознан', 'Unidentified item'],
    rule: ['Правило', 'Rule'], priority: ['Приоритет', 'Priority'], affinity: ['Назначение игры', 'Game affinity'],
    reserve: ['Резерв', 'Fallback'], public: ['Публичная', 'Public'], hidden: ['Скрытая', 'Hidden'],
    priced: ['С ценой', 'Priced'], trade: ['Торговая', 'Trade'], folder: ['Папка', 'Folder'],
    unsupported: ['Тип недоступен', 'Unsupported type'], stale: ['Вкладка изменилась или удалена', 'Changed or removed tab'],
    mask: ['Нет совместимого назначения', 'No compatible affinity'], duplicate: ['Уже в списке', 'Already listed'],
    incompatible: ['Не принимает предмет', 'Cannot hold this item'], none: ['Нет подходящих вкладок', 'No eligible tabs'],
    protected: ['Предмет или инвентарь заблокирован', 'Item or inventory locked'],
    conversion: ['Полная стопка может сменить тип предмета', 'A full stack could change item type'],
    keep: ['Останется в инвентаре по списку Keep', 'Stays in inventory due to Keep'],
    budget: ['Лимит вычислений исчерпан', 'Evaluation limit reached'],
    conflict: ['Маршрутизация BS приостановлена из-за stashaffinities.', 'BS routing is paused while stashaffinities is loaded.']
  };
  const text = code => tr(...(messages[code] || messages.unknown));
  const fieldText = key => tr(...(fields[key] || messages.unknown));
  const box = (cls, ...children) => {
    const b = node('div', null, null, 'bs68-' + cls);
    b.append(...children);
    return b;
  };
  const hint = (ru, en) => node('p', tr(ru, en), null, 'muted');
  const row = (...children) => box('row', ...children);
  const heading = (key, title) => {
    const h = node('h3');
    h.append(window.bsSprites.glyph(key, 18), title);
    return h;
  };
  const action = (caption, run, key, disabled = false, primary = false) => {
    const b = button(caption, run, disabled, null, 'btn sm' + (primary ? ' primary' : ''));
    b.dataset.stash = key;
    return b;
  };
  const toggle = (title, on, change, key) => {
    const input = node('input');
    input.type = 'checkbox';
    input.className = 'bs-toggle';
    input.dataset.stash = key;
    input.checked = on;
    input.onchange = () => change(input.checked);
    return label(title, input);
  };
  const input = (value, update, limit = 180) => {
    const n = node('input');
    n.type = 'text';
    n.value = value;
    n.maxLength = limit;
    n.oninput = () => update(n.value);
    return n;
  };
  const number = (value, update, priority = false) => {
    const n = node('input');
    n.type = 'number';
    n.min = priority ? '-999' : '-2147483648';
    n.max = priority ? '999' : '2147483647';
    n.value = value ?? '';
    n.oninput = () => update(n.value === '' ? null : Number(n.value));
    return n;
  };
  let host, binding, expired, model, draft, selected, report, busy, error, controller;
  let generation = 0;
  const dirty = () => !!draft && JSON.stringify(draft) !== JSON.stringify(model.book);

  function clear() {
    generation++;
    controller?.abort();
    host = binding = expired = model = draft = selected = report = controller = null;
    busy = error = false;
  }

  function mount(form, token, onExpired) {
    const first = token !== binding;
    if (first) clear();
    binding = token;
    expired = onExpired;
    host = box('root');
    form.append(host);
    if (first) request('rules');
    else render();
  }

  async function request(path, payload) {
    if (busy || !binding) return;
    const seq = generation;
    const write = !!payload;
    busy = true;
    error = false;
    report = null;
    render();
    const opts = { silentError: true, cache: 'no-store' };
    if (write) Object.assign(opts, { method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ binding, ...payload }) });
    else {
      controller = new AbortController();
      opts.signal = controller.signal;
    }
    const r = await apiRequest('/api/v14/deposit/' + path, opts, () => seq === generation);
    if (seq !== generation) return;
    busy = false;
    if (r.status === 403 || (r.ok && path !== 'explain' && r.data.binding !== binding)) return expired();
    if (!r.ok) error = r.status || 500;
    else if (path === 'explain') report = r.data;
    else {
      model = r.data;
      draft = structuredClone(model.book);
      selected = model.inventory.find(i => i.id === selected)?.id ?? model.inventory[0]?.id;
      if (write) window.bsToast(path === 'rules/delete'
        ? tr('Личные правила удалены.', 'Personal rules deleted.')
        : tr('Правила сохранены.', 'Rules saved.'), 'ok');
    }
    render();
  }

  function mark() {
    report = null;
    const preview = host.querySelector('[data-stash="preview"]');
    if (preview) preview.disabled = dirty() || !selected || model.conflict;
    host.querySelector('.bs68-report')?.replaceChildren();
    const note = host.querySelector('.bs68-dirty');
    if (note) note.hidden = !dirty();
  }
  function change(fn) { fn(); mark(); render(); }
  const emptyCondition = (field = 'baseType') => ({ field, value: picks[field] ? Object.keys(picks[field])[0] : '',
    min: null, max: null, not: false });

  function condition(rule, c, index) {
    const type = node('select');
    for (const k of Object.keys(fields)) option(type, fieldText(k), k);
    if (!Object.hasOwn(fields, c.field)) option(type, text('unknown'), c.field);
    type.value = c.field;
    type.onchange = () => change(() => Object.assign(c, emptyCondition(type.value), { not: c.not }));
    const line = row(label(tr('Условие', 'Condition') + ' ' + (index + 1), type));
    if (Object.hasOwn(picks, c.field)) {
      const value = node('select');
      for (const [en, ru] of Object.entries(picks[c.field])) option(value, tr(ru, en), en);
      value.value = c.value;
      value.onchange = () => { c.value = value.value; mark(); };
      line.append(label(tr('Значение', 'Value'), value));
    }
    if (['baseType', 'itemClass', 'stat', 'tier'].includes(c.field)) {
      const value = input(c.value, s => { c.value = s; mark(); });
      const stat = c.field === 'stat' || c.field === 'tier';
      value.placeholder = stat ? 'maximum_life_+ / ID' : c.field === 'baseType' ? 'Chaos Orb' : 'Body Armour';
      value.dataset.stash = 'value';
      line.append(label(stat ? tr('Ключ свойства', 'Stat key') : tr('Имя или ID', 'Name or ID'), value));
    }
    if (['itemLevel','quality','stackSize','sockets','links','mapTier','stat','tier'].includes(c.field)) {
      line.append(label(tr('От', 'Min'), number(c.min, n => { c.min = n; mark(); })),
        label(tr('До', 'Max'), number(c.max, n => { c.max = n; mark(); })));
    }
    line.append(toggle(tr('НЕ', 'NOT'), c.not, on => { c.not = on; mark(); }, 'not'),
      action(tr('Убрать', 'Remove'), () => change(() => rule.conditions.splice(index, 1)), 'remove-condition', rule.conditions.length === 1));
    return line;
  }

  const tabTitle = t => '#' + t.index + ' · ' + t.name;
  function ruleCard(rule, i) {
    const name = input(rule.name, v => { rule.name = v; mark(); }, 64);
    name.dataset.stash = 'name';
    const card = box('rule', row(
      toggle('#' + (i + 1), rule.enabled, v => { rule.enabled = v; mark(); }, 'rule-on'),
      label(tr('Название', 'Name'), name),
      label(tr('Приоритет', 'Priority'), number(rule.priority, n => { rule.priority = n; mark(); }, true)),
      action(tr('Удалить правило', 'Remove rule'), () => change(() => draft.rules.splice(i, 1)), 'remove-rule')));
    rule.conditions.forEach((c, idx) => card.append(condition(rule, c, idx)));
    const target = node('select');
    target.dataset.stash = 'target';
    option(target, tr('Добавить вкладку', 'Add tab'), '');
    for (const t of model.tabs)
      if (!rule.tabs.some(x => x.index === t.index)) option(target, tabTitle(t), String(t.index));
    target.disabled = rule.tabs.length >= 6 || target.options.length < 2;
    target.onchange = () => {
      if (target.value !== '') change(() => rule.tabs.push(model.tabs.find(t => t.index === Number(target.value))));
    };
    card.append(row(action(tr('+ Условие', '+ Condition'), () => change(() => rule.conditions.push(emptyCondition())),
      'add-condition', rule.conditions.length >= 8), label(tr('По порядку', 'In order'), target)));
    const list = node('ol', null, null, 'bs68-list');
    rule.tabs.forEach((t, idx) => {
      const live = model.tabs.some(x => x.index === t.index && x.name === t.name && x.type === t.type);
      const li = node('li');
      li.append(row(node('span', tabTitle(t) + (live ? '' : ' · ' + text('stale'))),
        action(tr('Выше', 'Move up'), () => change(() => {
          [rule.tabs[idx - 1], rule.tabs[idx]] = [rule.tabs[idx], rule.tabs[idx - 1]];
        }), 'up', !idx),
        action(tr('Убрать', 'Remove'), () => change(() => rule.tabs.splice(idx, 1)), 'remove-tab')));
      list.append(li);
    });
    card.append(list);
    return card;
  }
  function reportView() {
    const el = box('report');
    el.setAttribute('aria-live', 'polite');
    if (!report) return el;
    const winner = report.steps.find(s => !s.reason);
    el.append(node('strong', report.stop ? text(report.stop) :
      tr('Физическая вкладка', 'Physical tab') + ' #' + report.physical + (winner ? ' · ' + winner.name : ''), null, 'bs68-result'));
    if (!model.book.enabled) el.append(hint('Личные правила выключены.', 'Personal rules are off.'));
    for (const verdict of report.rules) {
      const r = model.book.rules.find(x => x.id === verdict.id);
      if (!r) continue;
      const line = box('verdict', node('strong', r.name + ' · ' + text(verdict.status)));
      verdict.conditions.forEach((status, i) => {
        const c = r.conditions[i];
        const tag = (c.not ? tr('НЕ ', 'NOT ') : '') + fieldText(c.field);
        line.append(node('span', tag + ' · ' + text(status), null, status === 'match' ? 'bs68-match' : ''));
      });
      el.append(line);
    }
    if (!report.steps.length) return el;
    el.append(node('h4', tr('Порядок назначения', 'Candidate order')));
    const list = node('ol', null, null, 'bs68-list');
    for (const s of report.steps) {
      const rule = model.book.rules.find(r => r.id === s.rule);
      const title = text(s.source) + (rule ? ' · ' + rule.name : '');
      const li = node('li');
      li.append(node('span', title + ' · #' + s.tab + (s.name ? ' ' + s.name : '') +
        (s.physical != null && s.physical !== s.tab ? ' → #' + s.physical : '')));
      if (s.reason) li.append(node('small', text(s.reason)));
      else if (!s.affinity) li.append(node('small', tr('Только /bs_deposit', '/bs_deposit only')));
      list.append(li);
    }
    el.append(list);
    return el;
  }

  function inspector() {
    const panel = box('panel', heading('search', tr('Проверка маршрута', 'Route inspector')),
      hint('Проверка ничего не перемещает. Выбранная вкладка может быть заполнена.',
           'No items are moved. The selected tab may be full.'));
    const select = node('select');
    select.dataset.stash = 'item';
    for (const i of model.inventory) {
      const n = (i.row === 84 ? tr('Рюкзак · ', 'Backpack · ') : '') + (i.baseType || text('unknown'));
      option(select, n + ' ×' + i.stackSize + ' · (' + (i.x + 1) + ', ' + (i.y + 1) + ')', String(i.id));
    }
    const item = model.inventory.find(i => i.id === selected);
    if (item) {
      select.value = String(selected);
      select.onchange = () => { selected = Number(select.value); report = null; render(); };
      panel.append(row(window.bsSprites.frame(item.iconArt || '', { kind: 'item', size: 36 }),
        label(tr('Инвентарь', 'Inventory'), select)));
      const info = [tr('Класс', 'Class') + ' ' + (item.itemClass || '—'), tr(picks.rarity[item.rarity] || item.rarity, item.rarity)];
      if (!item.identified) info.push(text('unidentified'));
      panel.append(node('p', info.filter(Boolean).join(' · '), null, 'muted'));
      panel.append(action(tr('Проверить маршрут', 'Check route'), () =>
        request('explain', { version: model.book.version, id: selected }), 'preview', dirty() || model.conflict, true));
      const note = node('p', tr('Сначала сохраните изменения.', 'Save changes before checking.'), null, 'bs68-dirty');
      note.hidden = !dirty();
      panel.append(note, reportView());
    } else panel.append(statePanel('empty', tr('Инвентарь пуст', 'Inventory is empty')));
    return panel;
  }

  function save() {
    if (!draft.rules.every(r => r.name.trim() && Number.isInteger(r.priority) && r.priority >= -999 && r.priority <= 999
      && r.tabs.length && r.conditions.every(c => {
        if (['stat','tier','baseType','itemClass'].includes(c.field) && !c.value.trim()) return false;
        if (['stat','tier','links','itemLevel','sockets','stackSize','quality','mapTier'].includes(c.field))
          return (c.min != null || c.max != null) && !(c.min != null && c.max != null && c.min > c.max);
        return true;
      })) || draft.keep.length > 32 || draft.keep.some(k => k.length > 180) || host.querySelector('input:invalid')) {
      window.bsToast(tr('Проверьте названия, условия, диапазоны, вкладки и список Keep.',
        'Check names, conditions, ranges, target tabs and the Keep list.'), 'warn');
      return;
    }
    request('rules', { book: draft });
  }

  function editor() {
    const panel = box('panel', row(heading('filter', tr('Личные правила', 'Personal rules')),
      node('span', tr('Версия ', 'Version ') + draft.version, null, 'badge'),
      toggle(tr('Включить', 'Enable'), draft.enabled, on => { draft.enabled = on; mark(); }, 'enabled')));
    panel.append(hint('Сначала меньший приоритет, затем имя и ID. Все условия должны совпасть. Неизвестное значение пропускает правило даже при НЕ.',
      'Lower priority numbers come first, then name and ID. All conditions must match. Unknown values skip the rule even with NOT.'));
    draft.rules.forEach((r, i) => panel.append(ruleCard(r, i)));
    panel.append(row(action(tr('+ Правило', '+ Rule'), () => change(() => {
      const first = model.inventory.find(i => i.id === selected);
      draft.rules.push({ id: crypto.randomUUID(), name: 'R' + (draft.rules.length + 1), priority: draft.rules.length + 1,
        enabled: false, conditions: [{ ...emptyCondition(), value: first?.baseType || '' }], tabs: [] });
    }), 'add-rule', draft.rules.length >= 16),
    node('span', draft.rules.length + ' / 16', null, 'muted')));
    const keep = node('textarea');
    keep.rows = 2;
    keep.dataset.stash = 'keep';
    keep.value = draft.keep.join('\n');
    keep.oninput = () => { draft.keep = keep.value.split(/\r?\n/).map(x => x.trim()).filter(Boolean); mark(); };
    panel.append(label(tr('Keep · оставить в инвентаре', 'Keep · leave in inventory'), keep),
      hint('До 32 названий или ID баз, по одному в строке. Список действует только для /bs_deposit. Ctrl+Click не меняется.',
           'Up to 32 base names or IDs, one per line. Only affects /bs_deposit. Ctrl+Click is unchanged.'));
    panel.append(row(action(tr('Сохранить правила', 'Save rules'), save, 'save', false, true),
      action(tr('Отменить', 'Discard'), () => change(() => { draft = structuredClone(model.book); }), 'discard'),
      action(tr('Удалить все', 'Delete all'), async () => {
        const seq = generation;
        if (await window.bsConfirm(tr('Удалить все личные правила и восстановить стандартный список Keep?',
          'Delete all personal rules and restore the default Keep list?')) && seq === generation)
          request('rules/delete', { version: model.book.version });
      }, 'delete', !model.book.version)));
    return panel;
  }

  function render() {
    if (!host) return;
    const shell = node('fieldset');
    shell.disabled = busy;
    host.replaceChildren(shell);
    const top = row(heading('bag', tr('Распределение предметов', 'Item routing')),
      action(tr('Обновить данные', 'Refresh data'), async () => {
        const seq = generation;
        if ((!dirty() || await window.bsConfirm(tr('Отменить черновик и обновить данные?', 'Discard the draft and refresh?')))
          && seq === generation) request('rules');
      }, 'refresh'));
    if (busy) top.append(node('span', tr('Загрузка…', 'Loading…'), null, 'muted'));
    shell.append(top);
    if (model?.conflict) shell.append(statePanel('warn', text('conflict')));
    if (error) shell.append(statePanel('error', error === 409
      ? tr('Данные изменились. Откройте личный тайник и обновите данные.', 'Data changed. Open your personal stash and refresh.')
      : error === 422 || error === 400 || error === 413
        ? tr('Проверьте условия, вкладки и размер правил.', 'Check conditions, tabs and rule size.')
        : tr('Не удалось выполнить запрос. Повторите попытку.', 'Request failed. Try again.')));
    if (model) shell.append(box('split', editor(), inspector()));
  }

  function refreshInventory() {
    if (!host || !model || busy) return;
    if (dirty()) mark();
    else request('rules');
  }

  return { mount, clear, refreshInventory, invalidate: () => { report = null; } };
})();
