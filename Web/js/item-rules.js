'use strict';

(() => {
  const api = '/api/admin/item-rules';
  const views = { affixes: 'crafting', jewels: 'qol', attributes: 'v1405', baseStats: 'v1405', anywhere: 'uniques', foulborn: 'uniques' };
  const fieldsByPanel = { affixes: ['classes'], jewels: ['jewels'], attributes: ['rates'], baseStats: ['bonuses'],
    anywhere: ['chance','tiers','exceptions'], foulborn: ['edits'] };
  const titles = {
    affixes: ['Лимиты аффиксов по классу', 'Affix limits by item class'],
    jewels: ['Самоцветы в дереве', 'Passive tree jewel limits'],
    attributes: ['Бонусы STR, DEX и INT', 'STR, DEX and INT bonuses'],
    baseStats: ['Классы и пороговые бонусы', 'Class and threshold bonuses'],
    anywhere: ['Общий пул уников · T0–T5', 'Global unique pool · T0–T5'],
    foulborn: ['Редактор Foulborn', 'Foulborn editor']
  };
  const errors = {
    conflict: ['Настройки изменились. Перечитайте их перед сохранением.', 'Settings changed. Reload before saving.'],
    rules_unavailable: ['Сервис правил не подключён.', 'Item rules service unavailable.'],
    affix_owner: ['Другой мод управляет лимитами аффиксов.', 'Another mod owns the affix limits.'],
    jewel_owner: ['Карта лимитов уже изменена другим владельцем.', 'Another owner has changed the limit table.'],
    jewel_tree: ['Снижение заблокировано. Лимит нарушит дерево или не все сохранения удалось проверить.',
      'Reduction blocked. It would invalidate a tree or some saves could not be checked.'],
    jewel_api: ['Каталог не использует общий LimitSettings.', 'The catalogue does not use the shared LimitSettings.'],
    attribute_owner: ['Одна из формул занята другим правилом.', 'Another rule owns a formula.'],
    itemforge_owner: ['Загружен ItemForge. Пересекающиеся правила заблокированы.', 'ItemForge is loaded. Overlapping rules are blocked.'],
    pool_owner: ['Пулом уже управляет excitingitems.', 'excitingitems already handles this pool.'],
    foulborn_owner: ['Для этого имени уже действует чужая правка.', 'Another owner already overrides this name.'],
    foulborn_api: ['Нет API замены Foulborn. Запись недоступна.', 'Foulborn overlay API unavailable. Editing is disabled.'],
    foulborn_range: ['Диапазон занят или индекс характеристики неверен.', 'Range already overridden or invalid stat index.'],
    foulborn_pair: ['Проверьте исходное свойство и его замену.', 'Check the original and replacement modifiers.'],
    foulborn_input: ['Проверьте пары, повторы и границы диапазонов.', 'Check pairs, duplicates and range boundaries.'],
    affix_input: ['Проверьте классы и дельты. Класс можно добавить один раз.', 'Check the deltas. Only one row per class is allowed.'],
    jewel_input: ['Проверьте лимиты и повторяющиеся самоцветы.', 'Check limits and duplicate jewels.'],
    bonus_input: ['Проверьте классы, восхождения и пороги.', 'Check classes, ascendancies and thresholds.'],
    attribute_input: ['Допустимы множители от 0 до 10.', 'Multipliers must be between 0 and 10.'],
    pool_input: ['Проверьте имена исключений, шанс и веса.', 'Check exception names, chance and weights.']
  };
  let locale, payload, config, version = 0, detail, selected, request = 0, choice = 0, saving = false;
  const hosts = () => document.querySelectorAll('[data-ir]');
  const tr = (ru, en) => locale === 'ru' ? ru : en;
  const explain = code => tr(...(errors[code] || ['Проверьте значения и соединение.', 'Check inputs and connection.']));
  const node = (tag, cls, ...children) => {
    const el = document.createElement(tag);
    el.className = cls;
    el.append(...children);
    return el;
  };
  const button = (label, fn, cls = 'btn-sm') => {
    const el = node('button', cls, label);
    el.type = 'button';
    el.onclick = fn;
    return el;
  };
  const hint = (...args) => node('p', 'ir-hint', tr(...args));
  const line = (...children) => node('div', 'ir-line', ...children);
  const field = (title, el) => node('label', 'ir-field', node('span', '', title), el);
  const dirty = () => !!config && JSON.stringify(config) !== JSON.stringify(payload.config);
  const incomplete = value => value === null || (typeof value === 'object' && Object.values(value).some(incomplete));
  const dirtyPanel = key => config && (config[key+'Enabled'] !== payload.config[key+'Enabled'] ||
    fieldsByPanel[key].some(field => JSON.stringify(config[field]) !== JSON.stringify(payload.config[field])));
  const refresh = () => {
    const pending = dirty();
    for (const host of hosts()) {
      const save = host.querySelector('[data-ir-save]');
      if (save) save.disabled = !pending || saving;
      const badge = host.querySelector('.ir-state');
      if (badge && config) {
        const on = config[host.dataset.ir + 'Enabled'];
        badge.textContent = (dirtyPanel(host.dataset.ir) ? '• ' : '') + (on ? tr('Вкл.', 'On') : tr('Выкл.', 'Off'));
        badge.classList.toggle('is-on', on);
      }
    }
    for (const el of document.querySelectorAll('[data-ir-builder]')) el.disabled = saving || pending;
    studioNav.refresh(studioNav.currentView());
  };
  function status(text, failed = false) {
    for (const el of document.querySelectorAll('.ir-message')) {
      el.textContent = text;
      el.classList.toggle('ir-error', failed);
    }
  }
  function changed(draw = false) {
    ++request; // Ignore a refresh started before this edit.
    if (draw) render();
    status(dirty() ? tr('Не сохранено', 'Unsaved') : '');
    refresh();
  }
  function number(obj, key, title, min, max, step = 1) {
    const el = node('input', '');
    Object.assign(el, { type: 'number', required: true, value: obj[key], min, max, step });
    el.dataset.value = key;
    el.oninput = () => {
      obj[key] = el.validity.valid ? el.valueAsNumber : null;
      changed();
    };
    return field(title, el);
  }
  function select(title, rows, value, update) {
    const el = node('select', '');
    for (const entry of rows) {
      const [key, text] = Array.isArray(entry) ? entry : [entry, entry];
      el.append(new Option(text, key));
    }
    el.value = value;
    if (update) el.onchange = () => update(el.value);
    return field(title, el);
  }
  const remove = (array, row, custom) => button(tr('Убрать', 'Remove'), () => {
    array.splice(array.indexOf(row), 1);
    custom?.();
    changed(true);
  }, 'btn-sm ir-remove');
  function addRows(box, rows, add, renderRow) {
    const list = node('div', 'ir-rows');
    rows.forEach(row => list.append(renderRow(row)));
    box.append(list, button(tr('+ Добавить строку', '+ Add row'), () => {
      const row = add();
      if (!row) return;
      rows.push(row);
      changed(true);
    }));
  }

  function affixes(box) {
    box.append(hint('Прибавка к действующему лимиту редкого предмета. Свойства самой базы сохраняются. Предел общий для обычного крафта, конструктора и Harvest.',
      'Added to the rare item cap after local base modifiers. Shared by ordinary crafting, Item Builder and Harvest.'));
    const rows = config.classes;
    addRows(box, rows, () => {
      const itemClass = payload.classes.find(k => !rows.some(r => r.itemClass === k));
      return itemClass && { itemClass, prefix: 0, suffix: 0 };
    }, row => line(select(tr('Класс предмета', 'Item class'), payload.classes, row.itemClass, v => { row.itemClass = v; changed(); }),
      number(row, 'prefix', tr('Префиксы · Δ', 'Prefixes · Δ'), -6, 6),
      number(row, 'suffix', tr('Суффиксы · Δ', 'Suffixes · Δ'), -6, 6), remove(rows, row)));
  }

  function jewels(box) {
    box.append(node('span', 'ir-scope', payload.processScope[locale]),
      hint('Ноль снимает лимит. Снижение проверяется по деревьям персонажей. Подсказка клиента может показывать старый лимит.',
        'Zero removes the limit. Reductions are checked against character trees. The client tooltip may show the old limit.'));
    const rows = config.jewels;
    const names = { grand_spectrum: 'Grand Spectrum', impossible_escape: 'Impossible Escape' };
    addRows(box, rows, () => {
      const choice = payload.jewels.find(j => !rows.some(r => r.key === j.key));
      return choice && { key: choice.key, limit: choice.actual };
    }, row => {
      const source = payload.jewels.find(j => j.key === row.key);
      return line(select(tr('Самоцвет', 'Jewel'), payload.jewels.map(j => [j.key, names[j.key] || j.key.replace(/^radius:/, '')]),
        row.key, v => { row.key = v; row.limit = payload.jewels.find(j => j.key === v).actual; changed(true); }),
        node('span', 'ir-hint', tr('Базовый / текущий', 'Stock / current') + ' · ' + source.stock + ' / ' + source.actual),
        number(row, 'limit', tr('Лимит', 'Limit'), 0, 100), remove(rows, row));
    });
  }

  function attributes(box) {
    box.append(hint('Множители штатных бонусов. 1 сохраняет исходный результат. Для STR расчёт урона и его отображение меняются синхронно.',
      'Multipliers for inherent bonuses. Use 1 to keep the default. STR damage and the character sheet use the same rate.'));
    const grid = node('div', 'ir-rates');
    for (const [key, title] of [['life', tr('STR · здоровье', 'STR · life')], ['damage', tr('STR · физ. урон вблизи', 'STR · melee physical')],
      ['accuracy', tr('DEX · меткость', 'DEX · accuracy')], ['evasion', tr('DEX · уклонение', 'DEX · evasion')],
      ['mana', tr('INT · мана', 'INT · mana')], ['shield', tr('INT · энерг. щит', 'INT · energy shield')]])
      grid.append(number(config.rates, key, title + ' ×', 0, 10, 'any'));
    box.append(grid);
  }

  function baseStats(box) {
    const labels = { life: tr('Здоровье', 'Life'), mana: tr('Мана', 'Mana'), shield: tr('Энерг. щит', 'Energy shield'),
      armour: tr('Броня', 'Armour'), evasion: tr('Уклонение', 'Evasion'), fire: tr('Сопр. огню, %', 'Fire res, %'),
      cold: tr('Сопр. холоду, %', 'Cold res, %'), lightning: tr('Сопр. молнии, %', 'Lightning res, %'),
      chaos: tr('Сопр. хаосу, %', 'Chaos res, %'), str: 'STR', dex: 'DEX', int: 'INT' };
    const classes = tr(['Дикарь','Ведьма','Дворянка','Охотница','Гладиатор','Бандит','Жрец'],
      ['Marauder','Witch','Scion','Ranger','Duelist','Shadow','Templar']);
    const inputs = ['str','dex','int'];
    const rows = config.bonuses;
    box.append(hint('Базовый бонус действует один раз. Пороговый бонус начисляется за каждый полный шаг и не может повышать атрибуты.',
      'Flat bonuses apply once. Threshold bonuses apply per full step and cannot grant attributes.'));
    addRows(box, rows, () => ({ classRow: -1, ascendancy: '', stat: 'life', attribute: '', value: 0, every: 10 }), row => {
      const change = key => v => { row[key] = v; changed(true); };
      return line(select(tr('Класс','Class'), [[-1,tr('Все','All')], ...classes.map((v,i) => [i,v])], row.classRow,
        v => { row.classRow = +v; changed(); }),
        select(tr('Восхождение','Ascendancy'), [['', tr('Любое','Any')], ...payload.ascendancies], row.ascendancy, change('ascendancy')),
        select(tr('Бонус','Bonus'), payload.stats.filter(k => !row.attribute || !inputs.includes(k)).map(k => [k,labels[k]]), row.stat, change('stat')),
        number(row,'value',tr('Значение','Value'),-10000,10000),
        select(tr('Условие','Condition'), [['',tr('Базовый','Flat')], ...inputs.map(k => [k,labels[k]])], row.attribute, v => {
          if (v && inputs.includes(row.stat)) row.stat = 'life';
          change('attribute')(v);
        }), ...(row.attribute ? [number(row,'every',tr('За каждые','Per'),1,10000)] : []), remove(rows,row));
    });
  }

  function uniquePicker(box) {
    const current = allUniques.find(u => u.key === selected);
    const search = node('input', '');
    search.type = 'search';
    search.placeholder = tr('Имя или база', 'Unique name or base');
    const choices = node('select', '');
    function fill() {
      const term = search.value.trim().toLowerCase();
      const filtered = allUniques.filter(u => (u.name + ' ' + u.baseName).toLowerCase().includes(term));
      choices.replaceChildren(new Option(filtered.length ? tr('Выберите предмет', 'Select a unique') : tr('Ничего не найдено', 'No results'), ''));
      for (const u of filtered.slice(0,100)) choices.append(new Option(u.name + ' · ' + u.baseName, u.key));
      if (!term && current && ![...choices.options].some(o => o.value === selected))
        choices.append(new Option(current.name + ' · ' + current.baseName, selected));
      if (!term && current) choices.value = selected;
    }
    fill();
    search.oninput = fill;
    choices.onchange = () => { if (choices.value) selectUnique(choices.value, choices.value === selectedUniqueKey); };
    const bar = line(field(tr('Поиск в каталоге', 'Search catalogue'), search), field(tr('Уникальный предмет','Unique item'), choices));
    if (current) bar.prepend(window.bsSprites.frame(current.iconArt, { kind: 'unique', size: 36 }));
    box.append(bar);
    return current;
  }

  function anywhere(box) {
    box.append(hint('Один шанс замены на копию. Уровень, лига и запреты сохраняются. Нулевой вес, адресные награды и фольгированные предметы защищены.',
      'One replacement chance per copy. Level, league and exclusions apply. Zero weights, targeted rewards and foils are protected.'));
    const weights = node('div', 'ir-rates');
    weights.append(number(config,'chance',tr('Шанс, %', 'Chance, %'),0,100,'any'));
    config.tiers.forEach((v,i) => weights.append(number(config.tiers,i,'T' + i + ' ×',0,1000,'any')));
    box.append(weights, hint('Список разрешает только попадание особых уников в пул. Выпавшие особые награды не заменяются.',
      'Exceptions only allow special uniques into the pool. Existing special rewards are never replaced.'));
    const u = uniquePicker(box);
    const add = button(tr('+ Разрешить выбранное имя', '+ Allow selected name'), () => {
      config.exceptions.push(u.name);
      changed(true);
    });
    add.disabled = !u || config.exceptions.includes(u.name);
    box.append(add);
    const list = node('div','ir-rows');
    config.exceptions.forEach(name => list.append(line(node('strong','',name),remove(config.exceptions,name))));
    box.append(list);
  }

  function foulborn(box) {
    box.append(hint('Одна правка действует для всех баз с одинаковым именем. Сохранённые пары заменяют весь набор. Удалите правку, чтобы вернуть штатный набор.',
      'One edit applies to every base sharing a name. Saving replaces the whole set of pairs. Remove the edit to restore the stock set.'));
    const u = uniquePicker(box);
    const edits = config.edits;
    if (edits.length) {
      const list = node('div','ir-rows');
      for (const edit of edits) {
        const row = allUniques.find(x => x.name === edit.name);
        list.append(line(row ? button(edit.name, () => selectUnique(row.key)) : node('strong','',edit.name), remove(edits,edit)));
      }
      box.append(list);
    }
    if (!u || detail?.key !== u.key) {
      if (u) box.append(hint('Загрузка пар…','Loading pairs…'));
      return;
    }
    const { name, stock, active, ranges, originals, options, conflict } = detail;
    const build = button(tr('Открыть в конструкторе', 'Open in Item Builder'), () => {
      window.bsBuilderRequest = { key: detail.key, base: detail.base, foulborn: !conflict && active.length > 0 };
      location.hash = '#server/tools/builder';
    });
    build.disabled = dirty() || saving;
    build.dataset.irBuilder = '';
    const compare = (title, pairs, values) => {
      const pane = node('div', 'ir-side', node('strong','',title));
      for (const p of pairs) pane.append(node('div','',p.original + ' → ' + p.replacement));
      for (const r of values) pane.append(node('div','',r.mod + ' [' + r.stat + '] · ' + r.min + ' … ' + r.max));
      if (!pairs.length) pane.append(hint('Нет замен', 'No replacements'));
      return pane;
    };
    box.append(line(compare(tr('Штатные пары','Stock pairs'),stock,[]),compare(tr('Действующие пары','Effective pairs'),active,ranges)),build);
    if (conflict) { box.append(node('p','ir-error',explain('foulborn_owner'))); return; }
    let edit = edits.find(row => row.name === name);
    function addPair() {
      if (!edit) { edit = { name, pairs: [], ranges: [] }; edits.push(edit); }
      edit.pairs.push({ original: originals[0], replacement: options[0].id });
      changed(true);
    }
    if (edit) {
      const pairs = node('div','ir-rows');
      function prune() {
        edit.ranges = edit.ranges.filter(r => edit.pairs.some(p => p.replacement === r.mod));
        if (!edit.pairs.length) edits.splice(edits.indexOf(edit),1);
      }
      for (const pair of edit.pairs) {
        const mod = options.find(o => o.id === pair.replacement);
        const group = node('div','ir-pair-edit',
          line(select(tr('Оригинал','Original'), originals, pair.original, v => { pair.original = v; changed(); }),
            select(tr('Замена','Replacement'),options.map(o => o.id),pair.replacement,v => { pair.replacement = v; prune(); changed(true); }),
            remove(edit.pairs,pair,prune)));
        if (mod) {
          group.append(node('p','ir-hint',mod.text));
          mod.stats.forEach((stat, i) => {
            const range = edit.ranges.find(r => r.mod === mod.id && r.stat === i);
            const label = node('span','ir-stat',stat.name + ' · ' + stat.min + ' … ' + stat.max);
            if (range) group.append(line(label,number(range,'min',tr('Мин.','Min'),-1000000,1000000),
              number(range,'max',tr('Макс.','Max'),-1000000,1000000),remove(edit.ranges,range)));
            else if (stat.locked) group.append(line(label,hint('Внешний диапазон','External range')));
            else group.append(line(label,button(tr('Изменить диапазон','Override range'),() => {
              edit.ranges.push({ mod:mod.id, stat:i, min:Math.min(stat.min,stat.max), max:Math.max(stat.min,stat.max), implicit:false });
              changed(true);
            })));
          });
        }
        pairs.append(group);
      }
      box.append(pairs);
    }
    const add = button(tr('+ Добавить пару', '+ Add pair'),addPair);
    add.disabled = !originals.length || !options.length;
    box.append(add);
    if (!edit && stock.length && stock.every(p => originals.includes(p.original) && options.some(o => o.id === p.replacement))) {
      box.append(button(tr('Скопировать штатные пары', 'Copy stock pairs'), () => {
        edits.push({ name, pairs: structuredClone(stock), ranges: [] });
        changed(true);
      }));
    }
  }

  const panels = { affixes, jewels, attributes, baseStats, anywhere, foulborn };
  function draw(host) {
    const key = host.dataset.ir;
    const summary = node('summary','',tr(...titles[key]),node('span','ir-state',''));
    const body = node('div','ir-body');
    host.replaceChildren(summary,body);
    if (!host.open) return;
    const note = node('span','ir-message');
    note.setAttribute('role','status');
    const reload = button(tr('Перечитать','Reload'), async () => {
      if (!dirty() || await bsConfirm(tr('Отменить правки правил предметов?', 'Discard item rule changes?'))) load();
    });
    reload.disabled = saving;
    if (config) {
      const blocked = key === 'jewels' && !payload.jewelApi ? 'jewel_api' : key === 'foulborn' && !payload.foulbornApi ? 'foulborn_api' : '';
      const enable = node('input','bs-toggle');
      enable.type = 'checkbox';
      enable.checked = config[key + 'Enabled'];
      enable.dataset.irEnabled = key;
      enable.onchange = () => { config[key + 'Enabled'] = enable.checked; changed(); };
      const fields = node('fieldset','ir-fields',node('label','chk-label',enable,tr('Включить','Enable')));
      fields.disabled = saving || !!blocked || payload.diagnostic === 'rules_unavailable';
      panels[key](fields);
      if (blocked || payload.diagnostic) body.append(node('div','ir-error',explain(blocked || payload.diagnostic)));
      body.append(fields);
      const saveButton = button(tr('Сохранить правила','Save rules'),save,'btn primary');
      saveButton.dataset.irSave = key;
      body.append(node('div','ir-actions',saveButton,reload,note));
    } else body.append(line(reload,note));
  }
  function render() {
    for (const host of hosts()) draw(host);
  }
  async function focusUnique(key) {
    selected = key;
    if (detail?.key !== key) detail = null;
    const active = document.querySelector('[data-ir="foulborn"]');
    const list = document.querySelector('[data-ir="anywhere"]');
    if (list?.open) draw(list);
    if (!active?.open || !config) { if (list?.open) refresh(); return; }
    draw(active);
    refresh();
    if (!key || detail) return;
    const seq = ++choice;
    const signal = studioSignal;
    const res = await apiRequest(api + '/foulborn?key=' + encodeURIComponent(key), { cache:'no-store',signal,silentError:true });
    if (signal.aborted || choice !== seq || key !== selected) return;
    if (res.ok) { detail = res.data; draw(active); refresh(); }
    else status(explain(res.code),true);
  }
  function accept(data) {
    payload = data;
    version = data.version;
    config = structuredClone(data.config);
    detail = null;
    render();
    refresh();
    if (selected && document.querySelector('[data-ir="foulborn"]')?.open) focusUnique(selected);
  }
  async function load() {
    if (saving) return;
    const seq = ++request;
    const signal = studioSignal;
    status(tr('Загрузка…','Loading…'));
    const res = await apiRequest(api,{ cache:'no-store',signal,silentError:true });
    if (signal.aborted || request !== seq || saving) return;
    if (res.ok) accept(res.data);
    else status(explain(res.code), true);
  }
  async function save() {
    if (!dirty() || saving) return;
    for (const el of document.querySelectorAll('.ir-sheet[open] input')) if (!el.reportValidity()) return;
    if (incomplete(config)) { status(explain('rules_input'),true); return; }
    saving = true;
    ++request;
    render();
    refresh();
    status(tr('Сохранение…','Saving…'));
    const res = await apiRequest(api,{method:'POST', headers:{'Content-Type':'application/json','X-BS-Item-Rules':'1'},
      body:JSON.stringify({ version,config }), silentError:true});
    saving = false;
    if (res.ok) accept(res.data);
    else { render(); refresh(); }
    const message = res.ok ? tr('Правила сохранены','Rules saved') : explain(res.code);
    status(message,!res.ok);
    bsToast(message,res.ok ? 'ok' : 'err');
  }
  function mount(language) {
    locale = language;
    for (const host of hosts()) {
      draw(host);
      host.oninput = host.onchange = event => event.stopPropagation();
      host.ontoggle = () => {
        draw(host);
        refresh();
        if (!host.open) return;
        if (typeof selectedUniqueKey !== 'undefined') selected = selectedUniqueKey;
        if (!dirty()) load();
        else if (host.dataset.ir === 'foulborn') focusUnique(selected);
      };
    }
    if (config) refresh();
  }
  window.bsItemRules = { mount, select: focusUnique,
    error: code => Object.hasOwn(errors, code) && code !== 'conflict' ? explain(code) : '',
    reload: () => config && !dirty() ? load() : undefined,
    draft(view) {
    if (!config || !Object.keys(views).some(key => views[key] === view && dirtyPanel(key))) return null;
    return {
      get dirty() { return dirty(); }, get saving() { return saving; }, save,
      discard() { accept(payload); },
      snapshot() { return { domain: tr('Правила предметов','Item rules'), before: payload.config, after: config }; }
    };
  }};
})();
