const v14Deposit = (() => {
  const { tr, node, label, tools, button, option, reader, post } = v14Private;
  const read = reader();
  let targets = [], index = -1, sent = false, accepted, draft, busy = false, generation = 0;
  const names = {
    3:['Валюта','Currency'], 4:['Уникальные предметы','Uniques'], 5:['Карты','Maps'], 6:['Карточки гадания','Divination cards'],
    8:['Сущности','Essences'], 9:['Фрагменты','Fragments'], 12:['Спуск','Delve'], 13:['Скверна','Blight'],
    14:['Ультиматум','Ultimatum'], 15:['Делириум','Delirium'], 17:['Флаконы','Flasks'], 18:['Камни','Gems']
  };
  function clear() {
    generation++;
    sent = busy = false;
    draft = accepted = null;
    read.cancel();
  }
  function refresh() {
    clear();
    targets = [];
    index = -1;
    busy = true;
    localize();
    read.get('inspect/targets', data => { targets = data.rows; busy = false; localize(); },
      () => { busy = false; localize(); });
  }
  async function send(path, payload) {
    if (busy) return;
    const seq = generation;
    busy = true;
    localize();
    const response = await post(path,payload);
    if (seq !== generation) return;
    busy = false;
    if (response.ok) {
      if (path === 'deposit/request') sent = true;
      else {
        sent = false;
        accepted = response.data;
        draft = structuredClone(accepted);
      }
    } else if (response.status === 403 && draft) clear();
    localize();
  }
  function priority(affinity) {
    const tabs = draft.eligible.filter(t => t.affinities.includes(affinity));
    const row = draft.priorities.find(p => p.affinity === affinity) || { affinity, tabs:[] };
    const title = names[affinity] ? tr(...names[affinity]) : tr('Другие предметы','Other items');
    const box = node('div'), list = node('ol');
    function update(focus) {
      draft.priorities = draft.priorities.filter(p => p.affinity !== affinity);
      if (row.tabs.length) draft.priorities.push(row);
      localize();
      if (focus) document.getElementById(focus)?.focus();
    }
    row.tabs.forEach((id,i) => {
      const li = node('li'), name = tabs.find(t => t.id === id)?.name || '—';
      const controls = tools(node('span',name));
      for (const step of [-1,1]) {
        const next = i+step, prefix = 'v1448Move'+affinity+'x';
        const move = button(step < 0 ? '↑' : '↓', () => {
          [row.tabs[i],row.tabs[next]] = [row.tabs[next],row.tabs[i]];
          update(prefix+next+'x'+(next === 0 ? 1 : next === row.tabs.length-1 ? -1 : step));
        }, next < 0 || next >= row.tabs.length,prefix+i+'x'+step);
        move.setAttribute('aria-label',name+' · '+(step < 0 ? tr('Выше','Move up') : tr('Ниже','Move down')));
        controls.append(move);
      }
      controls.append(button(tr('Убрать','Remove'), () => { row.tabs.splice(i,1); update(); }));
      li.append(controls);
      list.append(li);
    });
    const choice = node('select');
    option(choice,tr('Добавить вкладку','Add tab'),'-1');
    tabs.forEach((t,i) => { if (!row.tabs.includes(t.id)) option(choice,t.name,String(i)); });
    choice.disabled = row.tabs.length >= Math.min(tabs.length,8);
    choice.onchange = () => { const t = tabs[Number(choice.value)]; if (t) { row.tabs.push(t.id); update(); } };
    box.append(label(title,choice),list);
    return box;
  }
  function localize() {
    const root = document.getElementById('v1448Body');
    if (!root) return;
    document.getElementById('v1448Btn').textContent = tr('Приоритет вкладок','Tab priority');
    document.getElementById('v1448Title').textContent = tr('Приоритет вкладок при Ctrl+Click','Ctrl+Click tab priority');
    const form = node('fieldset');
    form.disabled = busy;
    root.replaceChildren(form);
    form.append(node('strong',tr('Личный тайник · до выхода','Personal stash · until logout'),'v1448More'),
      node('p',tr('Откройте личный тайник в игре. Код действует две минуты.', 'Open your personal stash in game. The code expires in two minutes.')));
    const target = node('select');
    option(target,tr('Выберите персонажа','Select character'),'-1');
    targets.forEach((t,i) => option(target,t.account+' · '+t.league,String(i)));
    target.value = String(index);
    target.onchange = () => { clear(); index = Number(target.value); localize(); };
    const top = tools(button(tr('Обновить','Refresh'),refresh),
      button(tr('Загрузить мои приоритеты','Load my priorities'), () => {
        clear();
        index = -1;
        busy = true;
        localize();
        read.get('deposit', data => { accepted = data; draft = structuredClone(data); busy = false; localize(); },
          () => { busy = false; localize(); });
      }));
    if (targets.length) top.append(label(tr('Аккаунт','Account'),target),
      button(tr('Запросить код','Request code'), () => send('deposit/request',{token:targets[index].token}),index < 0));
    form.append(top);
    if (sent) {
      const code = node('input');
      code.type = 'password'; code.inputMode = 'numeric'; code.autocomplete = 'off'; code.maxLength = 6;
      form.append(tools(label(tr('Код','Code'),code),button(tr('Подтвердить код','Confirm code'), () => {
        const value = code.value;
        code.value = '';
        if (/^[0-9]{6}$/.test(value)) send('deposit/confirm',{code:value});
        else toast(tr('Введите шесть цифр','Enter six digits'),'err');
      },false,'v1448Confirm')));
    }
    const on = node('input');
    on.type = 'checkbox'; on.checked = !!draft?.enabled; on.disabled = !draft;
    on.onchange = () => { draft.enabled = on.checked; };
    form.append(tools(label(tr('Включить','Enable'),on,'v1448On'),node('strong',tr('Назначение','Affinity'),'v1448Main'),
      node('span',tr('Вкладки по порядку','Tabs in order'),'v1448Second')));
    if (!draft) return;
    const types = [...new Set(draft.eligible.flatMap(t => t.affinities))].sort((a,b) => a-b);
    if (!types.length) form.append(node('p',tr('Нет доступных назначений','No eligible affinities')));
    for (const a of types) form.append(priority(a));
    form.append(tools(button(tr('Сбросить','Discard'), () => { draft = structuredClone(accepted); localize(); }),
      button(tr('Применить','Apply'), () => send('deposit',{ version:draft.version,enabled:draft.enabled,
        priorities:draft.enabled ? draft.priorities : [] }))));
  }
  function enter() { localize(); }
  function leave() { clear(); targets = []; index = -1; document.getElementById('v1448Body')?.replaceChildren(); }
  document.getElementById('btnJumpQolDeposit')?.addEventListener('click', () => {
    v14Deposit.route = true;
    if (typeof setV14LimitsRouteActive === 'function') setV14LimitsRouteActive(false);
    syncAdminUrl(false);
    document.getElementById('v1448Title')?.focus();
  });
  return { route:false, enter, leave, localize };
})();
