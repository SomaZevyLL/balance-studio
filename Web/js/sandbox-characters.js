// Use the server's isolated target list. The console and campaign selections are unrelated.
window.bsCharacters = (() => {
  const { tr, node, label, button, option, table } = v14Private;
  CORE_I18N.ru.modsSubs.sandboxTools = 'Тестовый ростер и инструменты персонажа';
  CORE_I18N.en.modsSubs.sandboxTools = 'Sandbox roster and character tools';
  const messages = {
    disabled: ['Инструменты и предпросмотр ростера выключены.', 'Character tools and roster preview are off.'],
    conflict: ['Конфликт модов. Проверьте statecontrol и overlay.', 'Mod conflict. Check statecontrol and overlay.'],
    isolation: ['Изоляция тестовой лиги не подтверждена.', 'Test league isolation could not be verified.'],
    account: ['Нужен тестовый аккаунт администратора.', 'A test administrator account is required.'],
    tabs: ['Проверьте ID личных вкладок тестового аккаунта.', 'Check the personal tab IDs on the test account.'],
    scope_locked: ['Чтобы изменить аккаунт, лигу или вкладки, отключите копирование при изъятии.',
      'Disable copying on withdrawal before changing the account, league or tabs.'],
    offline: ['В песочнице нет доступных персонажей онлайн.', 'No eligible sandbox characters are online.'],
    invalid_request: ['Проверьте значения и допустимые пределы.', 'Check the values and allowed ranges.'],
    invalid_pantheon: ['Выберите доступное божество Пантеона.', 'Choose an available Pantheon god.'],
    rename_blocked: ['Переименование заблокировано для защиты связей аккаунта, ладдера и снимков.',
      'Renaming is blocked to protect account links, the ladder and snapshots.'],
    level_down: ['Выберите уровень выше текущего. Понижение может нарушить распределение очков.',
      'Select a higher level. Lowering a level could invalidate allocated points.'],
    account_progress: ['Действие может изменить общие достижения аккаунта. Сначала получите их обычным способом.',
      'This action could change account-wide achievements. Earn them through normal play first.'],
    save_global: ['Сохранение может затронуть другие данные. Дождитесь штатного сохранения и обновите список.',
      'The save could affect unrelated data. Wait for the regular save and refresh the list.'],
    unavailable: ['Нет подтверждения от сервера. Обновите данные перед продолжением.',
      'No server confirmation. Refresh before continuing.'],
    changed: ['Данные изменились. Проверьте цель и повторите действие.', 'Data changed. Check the target and try again.'],
    lockout: ['Проверка очков дерева не пройдена. Проверьте лимиты прогрессии.', 'Tree point validation failed. Check progression limits.'],
    creation_blocked: ['Создание заблокировано. Сервер не может одновременно проверить лимит аккаунта и сохранить персонажа со всеми наградами.',
      'Creation is blocked. The server cannot check the account limit and save a character with all rewards in one transaction.'],
    forbidden: ['Требуется локальный администратор.', 'Local administrator access required.']
  };
  const actions = {
    level: ['Повысить уровень', 'Raise level'], gold: ['Добавить золото', 'Add gold'],
    refund: ['Увеличить запас очков сброса', 'Increase refund points'],
    pantheon: ['Открыть силу Пантеона', 'Unlock Pantheon power'], waypoints: ['Открыть путевые точки', 'Grant waypoints'],
    refresh: ['Обновить характеристики', 'Refresh stats'], save: ['Сохранить прогресс', 'Save progress']
  };
  const godNames = {
    TheBrineKing: 'Морской царь', Arakaali: 'Аракаали', Solaris: 'Солярис', Lunaris: 'Лунарис',
    Abberath: 'Абберат', Gruthkul: 'Граткул', Yugul: 'Югул', Ralakesh: 'Ралакеш', Garukhan: 'Гарухан',
    Tukohama: 'Тукохама', Shakari: 'Шакари', Ryslatha: 'Рюслата'
  };
  const message = code => tr(...messages[Object.hasOwn(messages, code) ? code : 'unavailable']);
  const note = (text, error = false) => node('div', text, null, 'sb-note' + (error ? ' sb-error' : ''));
  const toolTitle = () => tr('Быстрые инструменты персонажа', 'Quick character tools');
  const ready = p => p.data?.code === 'ready' && p.data.config.enabled && !p.data.conflict;
  const tools = {}, roster = {};
  function reset(p) {
    p.host?.replaceChildren();
    for (const key of Object.keys(p)) delete p[key];
  }
  const dirty = () => !!tools.values && Object.keys(tools.saved).some(k => tools.saved[k] !== tools.values[k]);
  function accepted(p, data) {
    const c = data?.config;
    if (c?.adminOnly !== true || !Array.isArray(c.tabIds)) return false;
    p.data = data;
    if (p === tools) {
      p.saved = { enabled: c.enabled, account: c.account, league: c.league, tabIds: c.tabIds.join(', ') };
      p.values = { ...p.saved };
    }
    return true;
  }

  async function request(p, path = '', body) {
    if (p.writing || !p.host) return;
    const writing = path === '/action' || path === '/config';
    const current = p.request = {};
    p.busy = true;
    p.writing = writing;
    p.error = p.plan = null;
    if (!body) p.data = p.values = null;
    render(p);
    const opts = { headers: { 'X-BS-Sandbox': '1' }, cache: 'no-store', silentError: true };
    if (!writing) opts.signal = p.signal;
    if (body) {
      opts.method = 'POST';
      opts.headers['Content-Type'] = 'application/json';
      opts.body = JSON.stringify(body);
    }
    const url = '/api/sandbox/tools';
    const r = await apiRequest(url + path, opts, () => current === p.request);
    if (current !== p.request) return;
    if (opts.signal?.aborted) {
      p.busy = false;
      return;
    }
    if (r.ok && path === '/preview') {
      if (r.data.plan?.code === 'ok') p.plan = r.data.plan;
      else p.error = r.data.plan?.code || 'unavailable';
    } else if (r.ok && accepted(p, r.data)) {
      if (writing) {
        bsToast(path === '/action' ? tr('Действие выполнено.', 'Action completed.')
          : tr('Настройки сохранены.', 'Settings saved.'), 'ok');
        p.quick = null;
      }
    } else {
      const forbidden = r.status === 401 || r.status === 403;
      p.error = forbidden ? 'forbidden' : r.code || 'unavailable';
      if (forbidden || path === '/action') p.values = p.data = null;
      // An action consumes the confirmation token even when the game rejects it. Never replay a write.
      if (path === '/action' && !forbidden && !p.signal.aborted) {
        const fresh = await apiRequest(url, { cache: 'no-store', silentError: true, signal: p.signal,
          headers: { 'X-BS-Sandbox': '1' } }, () => current === p.request);
        if (current !== p.request) return;
        if (fresh.ok) accepted(p, fresh.data);
      }
    }
    p.writing = p.busy = false;
    render(p);
    if (p === tools) studioNav.refresh('console');
  }

  function open(p, id, signal) {
    p.host = $(id);
    p.signal = signal;
    p.host.hidden = false;
    if (p === tools && dirty()) render(p);
    else request(p);
  }
  async function refresh(p) {
    const seq = p.request;
    if (p === tools && dirty() && !await bsConfirm(tr('Отменить изменения песочницы?', 'Discard sandbox changes?'))) return;
    if (seq === p.request) request(p);
  }
  async function save() {
    if (tools.busy || !dirty()) return;
    const body = bsSandbox.readScope(tools.values);
    if (!body) {
      tools.error = 'invalid_request';
      render(tools);
      return;
    }
    const seq = tools.request;
    if (body.enabled && !await bsConfirm(tr('Включить инструменты и предпросмотр ростера?', 'Enable tools and roster preview?')
        + '\n' + [body.account, body.league, 'ID ' + body.tabIds.join(', ')].join(' · '))) return;
    if (seq === tools.request && !tools.signal.aborted && dirty() &&
        JSON.stringify(body) === JSON.stringify(bsSandbox.readScope(tools.values))) await request(tools, '/config', body);
  }

  function formFor(p, caption, run) {
    const form = node('form', null, null, p === tools ? 'sb-quick' : 'sb-preview');
    form.autocomplete = 'off';
    form.onsubmit = e => {
      e.preventDefault();
      if (!p.busy && ready(p) && !p.signal.aborted) run();
    };
    const fields = node('fieldset');
    fields.disabled = !!p.busy;
    const grid = node('div', null, null, 'sb-fields');
    const submit = node('button', caption, null, 'btn primary');
    submit.type = 'submit';
    fields.append(grid, submit);
    form.append(fields);
    return { form, fields, grid, submit };
  }
  function select(key, value, options) {
    const control = node('select');
    control.name = key;
    for (const [id, caption] of options) option(control, caption, id);
    control.value = value;
    return control;
  }
  function renderRoster(p) {
    const host = p.host;
    const link = button(toolTitle(), () => openAdminRoute('server/tools'));
    host.append(note(message('creation_blocked')), button(tr('Создать персонажей', 'Create characters'), null, true), link);
    if (!ready(p)) return;
    const draft = p.preview ??= { prefix: 'Trial', level: 68, ascendancy: '' };
    const { form, grid } = formFor(p, tr('Проверить ростер', 'Preview roster'), () => {
      if (!/^[A-Za-z]{3,8}$/.test(draft.prefix)) {
        p.error = 'invalid_request';
        render(p);
        return;
      }
      request(p, '/preview', draft);
    });
    const prefix = node('input');
    prefix.name = 'prefix';
    prefix.type = 'text';
    prefix.maxLength = 8;
    prefix.value = draft.prefix;
    const level = select('level', draft.level, Array.from({ length: 100 }, (_, i) => [i + 1, i + 1]));
    const asc = select('ascendancy', draft.ascendancy, [['', tr('Все', 'All')],
      ...(p.data.ascendancies || []).map(name => [name, bsClassLabel(name)])]);
    grid.append(label(tr('Префикс · 3–8 латинских букв', 'Prefix · 3–8 Latin letters'), prefix),
      label(tr('Уровень', 'Level'), level), label(tr('Восхождение', 'Ascendancy'), asc));
    const result = node('div', null, null, 'sb-results');
    form.oninput = () => {
      Object.assign(draft, { prefix: prefix.value, level: Number(level.value), ascendancy: asc.value });
      p.plan = null;
      result.replaceChildren();
    };
    host.append(form, result);
    const plan = p.plan;
    if (!plan) return;
    result.append(note([
      tr('Занято ', 'Used ') + plan.used + ' / ' + plan.limit, tr('Свободно ', 'Free ') + plan.free,
      tr('Запрошено ', 'Requested ') + plan.rows.length, tr('Очки за уровень ', 'Level points ') + plan.passivePoints,
      tr('Очки Восхождения ', 'Ascendancy points ') + plan.ascendancyPoints
    ].join(' · ')));
    if (!plan.fits) result.append(note(tr('Проверьте свободные слоты и имена.', 'Check free slots and names.'), true));
    result.append(table([tr('Имя', 'Name'), tr('Класс', 'Class'), tr('Восхождение', 'Ascendancy'), tr('Имя доступно', 'Name available')],
      plan.rows.map(row => {
        const portrait = node('span', null, null, 'sb-row');
        const art = bsSprites.classArt({ className: row.class, ascendancyName: row.ascendancy });
        portrait.append(bsSprites.frame(art, { kind: 'class', size: 24 }), bsClassLabel(row.class));
        return [row.name, portrait, bsClassLabel(row.ascendancy), row.taken ? tr('Нет', 'No') : tr('Да', 'Yes')];
      })));
  }

  function renderTools(p) {
    const host = p.host;
    host.append(note(tr('Понижение уровня и переименование заблокированы для защиты дерева, ладдера, аккаунта и снимков.',
      'Lowering levels and renaming are blocked to protect the skill tree, ladder, account and snapshots.')));
    if (!p.values) return;
    host.append(note(p.data.withdrawEnabled ? message('scope_locked') : tr(
      'Используется тот же аккаунт, что и для копирования при изъятии. Нужна закрытая SSF-лига с паролем и родителем Void без миграции. Укажите до 64 личных вкладок по ID, начиная с 0.',
      'This shares the account used by copy on withdrawal. Use a password-protected SSF league with Void as its parent and no migration. Specify up to 64 personal tab IDs, starting at 0.')));
    const config = bsSandbox.scopeForm(p.values, tr('Включить инструменты и ростер', 'Enable tools and roster'),
      dirty, p.busy, p.data.withdrawEnabled, save);
    host.append(config);
    const links = node('div', null, null, 'sb-row sb-links');
    links.append(button(tr('ID вкладок', 'Tab IDs'), () => openAdminRoute('server/stash')),
      button(tr('Тестовый ростер', 'Sandbox roster'), () => openAdminRoute('qol/skip')));
    host.append(links);
    if (!ready(p)) return;
    const { targets, gods, token } = p.data;
    if (!targets?.length || !token) {
      host.append(note(message(targets?.length ? 'unavailable' : 'offline')));
      return;
    }
    const draft = p.quick ??= { action: 'level', character: '', value: '', god: '' };
    const target = targets.find(t => t.character === draft.character);
    if (!target) draft.character = '';
    const chars = select('character', draft.character, [['', tr('Выберите персонажа', 'Choose a character')],
      ...targets.map(t => [t.character, t.character + ' · ' + tr('ур. ', 'Lv. ') + t.level])]);
    const action = select('action', draft.action, Object.entries(actions).map(([id, pair]) => [id, tr(...pair)]));
    const ranges = { level: [tr('Новый уровень', 'New level'), (target?.level || 0) + 1, 100],
      gold: [tr('Добавить золото', 'Gold to add'), 1, 2000000000],
      refund: [tr('Новый запас очков', 'New point total'), 1, 500] };
    const range = ranges[draft.action], pantheon = draft.action === 'pantheon';
    const { form, fields, grid, submit } = formFor(p, tr('Применить', 'Apply'), async () => {
      if (dirty() || !target || submit.disabled) return;
      const body = { token, character: target.character, action: draft.action,
        value: range ? Number(draft.value) : 0, god: pantheon ? draft.god : '' };
      const seq = p.request;
      const summary = [target.character, p.data.config.league, tr(...actions[body.action]), body.god || body.value].filter(Boolean);
      if (!await bsConfirm(summary.join(' · ')) || seq !== p.request || p.signal.aborted || dirty()) return;
      request(p, '/action', body);
    });
    fields.disabled = p.busy || dirty();
    config.oninput = () => { fields.disabled = p.busy || dirty(); studioNav.refresh('console'); };
    grid.append(label(tr('Онлайн в песочнице', 'Online in sandbox'), chars), label(tr('Действие', 'Action'), action));
    chars.onchange = action.onchange = () => {
      p.quick = { character: chars.value, action: action.value, value: '', god: '' };
      render(p);
    };
    submit.disabled = !target;
    if (range) {
      const [caption, min, max] = range;
      const value = node('input');
      Object.assign(value, { name: 'value', type: 'number', min, max, step: 1, value: draft.value });
      value.oninput = () => {
        draft.value = value.value;
        submit.disabled = !target || !value.value || !value.validity.valid;
      };
      value.oninput();
      value.disabled = min > max;
      grid.append(label(min > max ? tr('Достигнут предел', 'Level cap reached') : caption + ' · ' + min + '–' + max, value));
    } else if (pantheon) {
      const god = select('god', draft.god, [['', tr('Выберите божество', 'Choose a god')],
        ...(gods || []).map(g => [g.id, tr(godNames[g.id] || g.name, g.name)])]);
      god.onchange = () => {
        draft.god = god.value;
        submit.disabled = !target || !draft.god || !gods?.some(g => g.id === draft.god);
      };
      god.onchange();
      grid.append(label(tr('Пантеон', 'Pantheon'), god));
    }
    host.append(form);
  }

  function render(p) {
    if (!p.host) return;
    const toolsView = p === tools;
    const top = node('div', null, null, 'sb-row');
    const title = node('h3', null, null, 'sb-row');
    const icon = toolsView ? bsSprites.token('passive', 28, 'currency')
      : bsSprites.frame(bsSprites.classArt({ className: 'Scion' }), { size: 28, kind: 'class' });
    title.append(icon, toolsView ? toolTitle() : tr('Тестовый ростер', 'Sandbox roster'));
    top.append(title, node('span', tr('Только администратор', 'Admin only'), null, 'badge'),
      button(tr('Обновить', 'Refresh'), () => refresh(p), !!p.busy));
    const c = p.data?.config;
    const text = p.busy ? tr('Запрос выполняется…', 'Working…') : p.error ? message(p.error)
      : ready(p) ? [tr('Песочница', 'Sandbox'), c.account, c.league].join(' · ')
      : message(p.data?.conflict ? 'conflict' : p.data?.code);
    const status = note(text, !!p.error || (!p.busy && c?.enabled && !ready(p)));
    status.setAttribute('role', 'status');
    p.host.replaceChildren(top, status);
    if (toolsView) renderTools(p);
    else renderRoster(p);
  }

  return {
    clear() { reset(roster); reset(tools); },
    localize() { render(roster); render(tools); },
    openTools(signal) { open(tools, 'bsCharacterTools', signal); },
    openRoster(signal) {
      if (!$('panelSkipCampaign')?.classList.contains('hidden')) open(roster, 'bsSandboxRoster', signal);
    },
    draft(view) {
      if (view !== 'console' || conActiveSub !== 'console' || !dirty()) return null;
      return {
        get dirty() { return dirty(); },
        get saving() { return !!tools.writing; },
        save,
        discard() { if (!tools.busy) { tools.values = { ...tools.saved }; tools.error = null; render(tools); } },
        snapshot: () => ({ domain: toolTitle(), before: tools.saved, after: tools.values })
      };
    }
  };
})();
