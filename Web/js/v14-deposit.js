const v14Deposit = (() => {
  const { tr, node, label, tools, button, option, statePanel, reader, post } = v14Private;
  const read = reader();
  let targets = [], index = -1, sent = false, accepted = null, draft = null, busy = false, errorMsg = '', generation = 0;
  const names = {
    3: ['Валюта', 'Currency'], 4: ['Уникальные предметы', 'Uniques'], 5: ['Карты', 'Maps'], 6: ['Карточки гадания', 'Divination cards'],
    8: ['Сущности', 'Essences'], 9: ['Фрагменты', 'Fragments'], 12: ['Спуск', 'Delve'], 13: ['Скверна', 'Blight'],
    14: ['Ультиматум', 'Ultimatum'], 15: ['Делириум', 'Delirium'], 17: ['Флаконы', 'Flasks'], 18: ['Камни', 'Gems']
  };

  function clear() {
    generation++;
    if (typeof v14StashAffinities !== 'undefined') v14StashAffinities.clear();
    if (typeof v14StashCommands !== 'undefined') v14StashCommands.clear();
    sent = busy = false;
    errorMsg = '';
    draft = accepted = null;
    read.cancel();
  }

  function refresh() {
    clear();
    targets = [];
    index = -1;
    busy = true;
    localize();
    read.get('inspect/targets', data => {
      targets = Array.isArray(data?.rows) ? data.rows : [];
      busy = false;
      localize();
    }, () => {
      busy = false;
      errorMsg = tr('Не удалось загрузить список персонажей.', 'Could not load character list.');
      localize();
    });
  }

  async function send(path, payload) {
    if (busy) return;
    const seq = generation;
    busy = true;
    errorMsg = '';
    localize();
    const response = await post(path, payload);
    if (seq !== generation) return;
    busy = false;
    if (response.ok) {
      if (path === 'deposit/unbind') {
        clear();
      } else if (path === 'deposit/request') {
        if (typeof v14StashAffinities !== 'undefined') v14StashAffinities.clear();
        if (typeof v14StashCommands !== 'undefined') v14StashCommands.clear();
        draft = accepted = null;
        sent = true;
      } else {
        sent = false;
        accepted = response.data;
        draft = structuredClone(accepted);
        if (path === 'deposit' && typeof v14StashAffinities !== 'undefined') v14StashAffinities.invalidate();
        if (path === 'deposit' && typeof toast === 'function') {
          toast(tr('Приоритеты вкладок сохранены.', 'Tab priorities saved.'), 'ok');
        }
      }
    } else if (response.status === 403 && draft) {
      clear();
      errorMsg = tr('Сессия привязки завершена. Подтвердите владельца снова.', 'Binding session expired. Bind the owner again.');
    } else {
      errorMsg = tr('Не удалось выполнить операцию. Проверьте код или повторите.', 'Operation failed. Check the code or retry.');
    }
    localize();
  }

  function priority(affinity) {
    const tabs = draft.eligible.filter(t => t.affinities.includes(affinity));
    const row = draft.priorities.find(p => p.affinity === affinity) || { affinity, tabs: [] };
    const title = names[affinity] ? tr(...names[affinity]) : tr('Другие предметы', 'Other items');
    const box = node('div', null, null, 'bsu-affinity-card');
    const list = node('ol', null, null, 'bsu-affinity-list');

    function update(focus) {
      draft.priorities = draft.priorities.filter(p => p.affinity !== affinity);
      if (row.tabs.length) draft.priorities.push(row);
      localize();
      if (focus) document.getElementById(focus)?.focus();
    }

    row.tabs.forEach((id, i) => {
      const li = node('li');
      const name = tabs.find(t => t.id === id)?.name || '—';
      const controls = tools(node('span', name));
      for (const step of [-1, 1]) {
        const next = i + step, prefix = 'v1448Move' + affinity + 'x';
        const move = button(step < 0 ? '↑' : '↓', () => {
          [row.tabs[i], row.tabs[next]] = [row.tabs[next], row.tabs[i]];
          update(prefix + next + 'x' + (next === 0 ? 1 : next === row.tabs.length - 1 ? -1 : step));
        }, next < 0 || next >= row.tabs.length, prefix + i + 'x' + step);
        move.setAttribute('aria-label', name + ' · ' + (step < 0 ? tr('Выше', 'Move up') : tr('Ниже', 'Move down')));
        controls.append(move);
      }
      controls.append(button(tr('Убрать', 'Remove'), () => { row.tabs.splice(i, 1); update(); }));
      li.append(controls);
      list.append(li);
    });

    const choice = node('select');
    option(choice, tr('Добавить вкладку', 'Add tab'), '-1');
    tabs.forEach((t, i) => { if (!row.tabs.includes(t.id)) option(choice, t.name, String(i)); });
    choice.disabled = row.tabs.length >= Math.min(tabs.length, 8);
    choice.onchange = () => { const t = tabs[Number(choice.value)]; if (t) { row.tabs.push(t.id); update(); } };
    box.append(label(title, choice), list);
    return box;
  }

  function localize() {
    const root = document.getElementById('v1448Body');
    if (!root) return;
    const btnEl = document.getElementById('v1448Btn');
    if (btnEl) btnEl.textContent = tr('Тайник и команды', 'Stash and commands');
    const titleEl = document.getElementById('v1448Title');
    if (titleEl) titleEl.textContent = tr('Личный тайник и команды инвентаря', 'Personal stash and inventory commands');

    const form = node('fieldset');
    form.disabled = busy;
    root.replaceChildren(form);

    // Session status indicator bar.
    const isBound = !!draft;
    const sessionBar = node('div', null, 'v1448SessionBar', 'bsu-session-bar');
    const sessionStatusText = isBound
      ? tr('Сессия привязана · до выхода', 'Session bound · until logout')
      : sent
        ? tr('Код отправлен · действует 2 минуты', 'Code sent · valid for 2 minutes')
        : tr('Владелец не привязан', 'Owner not bound');
    const sessionPill = node('span', sessionStatusText, 'v1448SessionPill',
      'badge' + (isBound ? ' ok' : sent ? ' warn' : ''));
    const moreLbl = node('strong', tr('Личный тайник · до выхода', 'Personal stash · until logout'), 'v1448More');
    sessionBar.append(tools(moreLbl, sessionPill));
    if (isBound) {
      sessionBar.append(button(tr('Сбросить привязку', 'Unbind session'), () =>
        send('deposit/unbind', { binding: draft.binding })));
    }
    form.append(sessionBar);

    // Step-by-step binding progress bar.
    const step = isBound ? 3 : sent ? 2 : 1;
    const stepsRow = node('div', null, null, 'bsu-deposit-steps');
    for (const [num, ruTxt, enTxt] of [
      [1, '1. Выбор владельца', '1. Select owner'],
      [2, '2. Код в игре (2 мин)', '2. In-game code (2 min)'],
      [3, '3. Правила и команды', '3. Rules and commands'],
    ]) {
      const cls = 'bsu-step-pill' + (step > num ? ' bsu-step-pill--done' : step === num ? ' bsu-step-pill--active' : '');
      stepsRow.append(node('span', tr(ruTxt, enTxt), null, cls));
    }
    form.append(stepsRow);

    form.append(node('p',
      isBound
        ? tr('Порядок вкладок и правила относятся к выбранному тайнику. Настройки команд действуют на всём сервере.',
          'Tab order and rules apply to the selected stash. Command settings apply to the entire server.')
        : tr('Откройте личный тайник в игре и подтвердите одноразовый код. После этого станут доступны приоритеты вкладок, правила и команды. При выходе из админки привязка сбрасывается.',
          'Open your personal stash in game and confirm the one-time code to access tab priorities, rules and commands. Signing out clears the binding.'),
      null, 'muted'));

    if (errorMsg) {
      form.append(statePanel('warn', errorMsg));
    }

    // Step 1 controls: select owner + request 2-minute code or load existing bound session.
    const target = node('select');
    option(target, tr('Выберите персонажа', 'Select character'), '-1');
    targets.forEach((t, i) => option(target, t.account + ' · ' + t.league, String(i)));
    target.value = String(index);
    target.onchange = () => { clear(); index = Number(target.value); localize(); };

    const top = tools(
      button(tr('Обновить', 'Refresh'), refresh),
      button(tr('Загрузить настройки', 'Load settings'), () => {
        clear();
        index = -1;
        busy = true;
        localize();
        read.get('deposit', data => {
          accepted = data;
          draft = structuredClone(data);
          busy = false;
          localize();
        }, () => {
          busy = false;
          errorMsg = tr('Активная привязка не найдена. Запросите код в игре.', 'No active binding found. Request a 2-minute code in game.');
          localize();
        });
      })
    );
    if (targets.length) {
      top.append(
        label(tr('Аккаунт', 'Account'), target),
        button(tr('Запросить код', 'Request code'), () => send('deposit/request', { token: targets[index].token }), index < 0, null, 'btn-sm primary')
      );
    }
    form.append(top);

    // Step 2: 6-digit code confirmation (shown only after requesting code).
    if (sent) {
      const code = node('input');
      code.type = 'password';
      code.inputMode = 'numeric';
      code.autocomplete = 'off';
      code.maxLength = 6;
      code.placeholder = '000000';
      form.append(tools(
        label(tr('Код (2 мин)', 'Code (2 min)'), code),
        button(tr('Подтвердить код', 'Confirm code'), () => {
          const value = code.value;
          code.value = '';
          if (/^[0-9]{6}$/.test(value)) send('deposit/confirm', { code: value });
          else toast(tr('Введите шесть цифр', 'Enter six digits'), 'err');
        }, false, 'v1448Confirm', 'btn-sm primary')
      ));
    }

    // Step 3: Priority ordering controls (strictly disabled until owner session is bound).
    const orderCard = node('div', null, null, 'bsu-affinity-card' + (isBound ? '' : ' bsu-affinity-card--disabled'));
    const on = node('input');
    on.type = 'checkbox';
    on.className = 'bs-toggle';
    on.checked = !!draft?.enabled;
    on.disabled = !draft;
    on.onchange = () => { draft.enabled = on.checked; };
    orderCard.append(tools(
      label(tr('Включить', 'Enable'), on, 'v1448On'),
      node('strong', tr('Назначение', 'Affinity'), 'v1448Main'),
      node('span', tr('Вкладки по порядку', 'Tabs in order'), 'v1448Second')
    ));

    if (!draft) {
      orderCard.append(node('p',
        tr('Управление порядком неактивно до привязки владельца.', 'Order controls stay disabled until owner binding is completed.'),
        null, 'muted'));
      form.append(orderCard);
      return;
    }

    if (draft.binding) {
      const expired = () => {
        clear();
        errorMsg = tr('Подтвердите владельца заново.', 'Verify the owner again.');
        localize();
      };
      if (typeof v14StashAffinities !== 'undefined') v14StashAffinities.mount(form, draft.binding, expired);
      if (typeof v14StashCommands !== 'undefined') v14StashCommands.mount(form, draft.binding, expired);
    }
    form.append(node('h3', tr('Приоритет вкладок при Ctrl+Click', 'Ctrl+Click tab priority')), orderCard);
    const types = [...new Set((draft.eligible || []).flatMap(t => t.affinities || []))].sort((a, b) => a - b);
    if (!types.length) {
      form.append(statePanel('empty', tr('Нет доступных назначений', 'No eligible affinities')));
    } else {
      const grid = node('div', null, null, 'bsu-affinity-grid');
      for (const a of types) grid.append(priority(a));
      form.append(grid);
    }

    form.append(tools(
      button(tr('Сбросить', 'Discard'), () => { draft = structuredClone(accepted); localize(); }),
      button(tr('Применить', 'Apply'), () => send('deposit', {
        version: draft.version,
        enabled: draft.enabled,
        priorities: draft.enabled ? draft.priorities : []
      }), false, null, 'btn-sm primary')
    ));
  }

  function enter() { localize(); }
  function leave() {
    clear();
    targets = [];
    index = -1;
    document.getElementById('v1448Body')?.replaceChildren();
  }
  function resetOnLogout() {
    clear();
    targets = [];
    index = -1;
    localize();
  }

  document.getElementById('btnJumpQolDeposit')?.addEventListener('click', () => {
    v14Deposit.route = true;
    if (typeof setV14LimitsRouteActive === 'function') setV14LimitsRouteActive(false);
    syncAdminUrl(false);
    document.getElementById('v1448Title')?.focus();
  });

  return { route: false, enter, leave, localize, resetOnLogout };
})();
