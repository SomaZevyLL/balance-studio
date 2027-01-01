const v14StashCommands = (() => {
  const { tr, node, button, statePanel } = v14Private;
  const options = [
    ['enableDeposit', '/bs_deposit', 'bag',
      'Разложить по правилам и приоритетам, кроме списка Keep.',
      'Use personal rules and tab priorities. Keep items stay in the inventory.',
      ['stashaffinities', 'stashqol', 'deposit', 'qol']],
    ['enableSort', '/bs_sort', 'core',
      'Отсортировать инвентарь и рюкзак по отдельности.',
      'Sort inventory and backpack separately.', ['stashqol', 'qol']],
    ['enableIdentify', '/bs_id', 'CurrencyIdentification',
      'Опознать предметы. По умолчанию за каждый нужен свиток мудрости.',
      'Identify items. Costs one Scroll of Wisdom per item by default.', ['qol']],
    ['enablePortal', '/bs_portal', 'CurrencyPortal',
      'Открыть портал, если разрешено в области. Перерыв 2 секунды.',
      'Open a portal where allowed. Two-second cooldown.', ['qol']],
    ['enableMapUpgrade', '/bs_maps_upgrade', 'atlas',
      'Из трёх одинаковых обычных карт T1–15 одного уровня предмета получить одну тиром выше. До 32 обменов.',
      'Trade 3 identical plain T1–15 maps of the same item level for one map a tier higher. Up to 32 trades.', ['stashqol', 'qol']],
    ['enableShiftCurrencyTab', ['Shift + тайник', 'Shift + stash'], 'currency',
      'Открыть тайник на личной вкладке валюты.', 'Open the stash on a personal currency tab.', ['qol']]
  ];

  let binding, expired, host, current, draft, error, busy, controller;
  let generation = 0;
  const changed = () => draft && Object.keys(current.config).some(key => draft[key] !== current.config[key]);
  function clear() {
    generation++;
    controller?.abort();
    binding = expired = host = current = draft = controller = null;
    busy = error = false;
  }

  function mount(form, token, onExpired) {
    const first = token !== binding;
    if (first) clear();
    binding = token;
    expired = onExpired;
    host = node('div', null, null, 'bs68-root bs68-commands');
    form.append(host);
    if (first) request(false);
    else render();
  }

  async function request(save) {
    if (busy || !binding) return;
    const seq = generation;
    const opts = { silentError: true, cache: 'no-store' };
    if (save) Object.assign(opts, { method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ binding, version: current.version, config: draft }) });
    else {
      controller = new AbortController();
      opts.signal = controller.signal;
    }
    busy = true;
    error = false;
    render();
    const r = await apiRequest('/api/v14/deposit/commands', opts, () => seq === generation);
    if (generation !== seq) return;
    busy = false;
    if (r.status === 403 || (r.ok && r.data.binding !== binding)) return expired();
    if (!r.ok) error = r.status || 500;
    else {
      const usesPack = cfg => cfg.enabled && cfg.enableDeposit && cfg.includeBackpackRow84;
      const rowsChanged = current && usesPack(current.config) !== usesPack(r.data.config);
      current = r.data;
      draft = { ...current.config };
      if (rowsChanged) v14StashAffinities.refreshInventory();
      if (save) window.bsToast(tr('Настройки команд сохранены.', 'Command settings saved.'), 'ok');
    }
    render();
  }

  function action(text, key, run, primary = false) {
    const b = button(text, run, false, null, 'btn sm' + (primary ? ' primary' : ''));
    b.dataset.stash = key;
    return b;
  }

  function toggle(key, title, detail, icon, blocked = []) {
    const row = node('label', null, null, 'bs68-choice');
    if (icon) row.append(icon.startsWith('Currency')
      ? window.bsSprites.frame('Art/2DItems/Currency/' + icon, { kind: 'currency', size: 32 })
      : window.bsSprites.glyph(icon, 22));
    const info = node('span', null, null, 'bs68-description');
    info.append(node('strong', title));
    if (detail) info.append(node('small', detail, null, 'muted'));
    const conflicts = blocked.filter(id => current.conflicts.includes(id));
    if (conflicts.length) info.append(node('small', tr('Приостановлено из-за ', 'Paused by ') + conflicts.join(', '), null, 'bs68-warn'));
    const control = node('input', null, null, 'bs-toggle');
    control.type = 'checkbox';
    control.dataset.stash = 'command-' + key;
    control.checked = draft[key];
    control.onchange = () => {
      draft[key] = control.checked;
      sync();
    };
    row.append(info, control);
    return row;
  }

  function sync() {
    const save = host.querySelector('[data-stash="save-commands"]');
    save.disabled = !changed() || error === 409;
    host.querySelector('[data-stash="reset-commands"]').disabled = !changed();
    const status = host.querySelector('.bs68-command-state');
    status.textContent = changed() ? tr('Есть изменения', 'Unsaved changes')
      : draft.enabled ? tr('Включено', 'Enabled') : tr('Выключено', 'Disabled');
    status.classList.toggle('bs68-match', !changed() && draft.enabled);
    const portal = host.querySelector('.bs68-paid');
    portal.hidden = current.paidPortalAvailable || draft.freePortal;
  }

  function render() {
    if (!host) return;
    const shell = node('fieldset');
    shell.disabled = !!busy;
    host.replaceChildren(shell);
    const title = node('h3');
    title.append(window.bsSprites.glyph('core', 18), tr('Команды инвентаря', 'Inventory commands'));
    const top = node('div', null, null, 'bs68-row');
    top.append(title, node('span', busy ? tr('Загрузка…', 'Loading…') : '', null, 'bs68-command-state muted'),
      action(tr('Обновить', 'Refresh'), 'refresh-commands', async () => {
        const seq = generation;
        if ((!changed() || await window.bsConfirm(tr('Отменить изменения команд?', 'Discard command changes?')))
            && seq === generation) request(false);
      }));
    shell.append(top);
    if (error) shell.append(statePanel('error', error === 409
      ? tr('Настройки изменились или тайник закрыт. Откройте личный тайник и обновите данные.',
        'Settings changed or the stash closed. Open your personal stash and refresh.')
      : tr('Не удалось обновить настройки команд.', 'Could not update command settings.')));
    if (!draft) return;
    const panel = node('div', null, null, 'bs68-panel bs68-command-panel');
    panel.append(node('p', tr(
      'Настройки действуют для всех игроков сервера. Команды вводятся в чате игры. Для переноса и обмена карт нужен открытый личный тайник рядом.',
      'These settings apply to everyone on the server. Run commands in game chat. Deposits and map upgrades require an open personal stash nearby.'
    ), null, 'muted'));
    const main = node('div', null, null, 'bs68-command-grid bs68-master');
    main.append(toggle('enabled', tr('Включить команды', 'Enable commands')),
      toggle('includeBackpackRow84', tr('Учитывать рюкзак', 'Include backpack'),
        tr('Ряд 84 при наличии доступа', 'Row 84 when unlocked')));
    panel.append(main);
    const grid = node('div', null, null, 'bs68-command-grid bs68-command-list');
    for (const [key, title, icon, ru, en, conflicts] of options)
      grid.append(toggle(key, Array.isArray(title) ? tr(...title) : title, tr(ru, en), icon, conflicts));
    panel.append(grid, node('h4', tr('Расход свитков', 'Scroll costs')));
    const costs = node('div', null, null, 'bs68-command-grid');
    costs.append(toggle('freeIdentify', tr('Бесплатное опознание', 'Free identification')),
      toggle('freePortal', tr('Бесплатный портал', 'Free portal')));
    panel.append(costs, node('p', tr(
      'Платный портал заблокирован. Ядро не позволяет списать свиток и подтвердить открытие портала за одну операцию. Свиток останется у игрока.',
      'Paid portals are blocked. The server cannot spend a scroll and confirm portal creation in one operation. The player keeps the scroll.'
    ), null, 'bs68-paid bs68-warn'));
    const actions = node('div', null, null, 'bs68-row');
    actions.append(action(tr('Сохранить команды', 'Save commands'), 'save-commands', () => request(true), true),
      action(tr('Отменить изменения', 'Discard changes'), 'reset-commands', () => {
        draft = { ...current.config };
        render();
      }));
    panel.append(actions);
    shell.append(panel);
    sync();
  }

  return { clear, mount };
})();
