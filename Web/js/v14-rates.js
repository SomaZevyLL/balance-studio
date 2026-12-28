(() => {
  const { tr, node, label, tools, option, button, search, pager, reader, post, table } = v14Private;
  const read = reader(), edits = new Map();
  let root, data, query = '', local = false, preview, restore = '', busy = false, error = false, active = false;
  function invalidate() {
    preview = null;
    const diff = root?.querySelector('#v1444Diff');
    if (diff) diff.replaceChildren();
  }
  function load(page = 1, league = data?.league) {
    error = false;
    const params = new URLSearchParams({ page, q:query });
    if (league) params.set('league',league);
    read.get('rates?' + params, next => {
      if (edits.size && data?.stamp !== next.stamp) {
        error = true;
        invalidate();
      } else data = next;
      paint();
    }, () => { error = true; paint(); });
  }
  async function compare() {
    const changes = [...edits.values()].map(r => ({ baseId:r.baseId, chaos:Number(r.chaos), volume:Number(r.volume) }));
    if (!restore && (!changes.length || changes.length > 32 ||
        [...edits.values()].some(r => r.chaos === '' || r.volume === '') ||
        changes.some(r => !(r.chaos >= 0.0001 && r.chaos <= 1000000 && r.volume >= 0 && r.volume <= 1e12)))) {
      toast(tr('Проверьте цену и оборот. Выберите от 1 до 32 валют.', 'Check price and volume. Select 1 to 32 currencies.'),'err');
      return;
    }
    busy = true;
    invalidate();
    paint();
    const result = await post('rates/preview',restore ? { stamp:data.stamp,restoreId:restore } :
      { stamp:data.stamp,league:data.league,edits:changes });
    busy = false;
    if (active && result.ok) preview = result.data;
    paint();
  }
  async function publish() {
    const pending = preview;
    if (busy || !pending) return;
    busy = true;
    const yes = await bsConfirm(tr('Заменить общую таблицу курсов?', 'Replace the shared rate table?'), {
      title:tr('Публикация курсов','Publish rates'), okText:tr('Опубликовать','Publish'), cancelText:tr('Отмена','Cancel'), danger:true });
    if (!yes || !active || pending !== preview) { busy = false; return; }
    invalidate();
    paint();
    const result = await post('rates/publish',{stamp:data.stamp,token:pending.token});
    busy = false;
    if (result.ok) {
      edits.clear();
      restore = '';
      local = false;
      data = null;
      if (active) load();
      toast(tr('Курсы опубликованы','Rates published'),'ok');
    }
    paint();
  }
  function paint() {
    if (!root || !active) return;
    const body = node('fieldset');
    body.disabled = busy;
    root.replaceChildren(body);
    if (error) body.append(node('p',tr('Обновите данные. Черновик сохранён до сброса.', 'Refresh the data. The draft is kept until discarded.')));
    if (!data) {
      body.append(error ? button(tr('Повторить','Retry'), () => load()) : node('p',tr('Загрузка…','Loading…')));
      return;
    }
    const league = node('select');
    for (const name of data.leagues) option(league,name,name);
    league.value = data.league;
    league.disabled = edits.size > 0 || !!restore;
    league.onchange = () => { invalidate(); load(1,league.value); };
    const version = node('select');
    option(version,tr('Текущие цены','Current prices'),'');
    data.restoreIds.forEach((id,i) => option(version,tr('Предыдущая версия ','Previous version ')+(i+1),id));
    version.value = restore;
    version.disabled = edits.size > 0 || !data.exists;
    version.onchange = () => { restore = version.value; invalidate(); paint(); };
    body.append(tools(label(tr('Лига','League'),league),label(tr('Восстановить','Restore'),version),
      node('span',new Date(data.sourceHour*1000).toISOString()),button(tr('Сбросить','Discard'), () => {
        edits.clear(); restore = ''; local = false; invalidate(); data = null; paint(); load();
      })));
    body.append(node('p',tr('Курсы обмена не меняют комиссию в золоте.','Exchange rates leave the gold fee unchanged.')));
    if (data.blocked) body.append(node('p',tr('Курсы обновляет другой источник. Публикация недоступна.', 'Another source is updating rates. Publishing is unavailable.')));
    if (!data.exists) {
      const accept = node('input');
      accept.type = 'checkbox';
      accept.checked = local;
      accept.onchange = () => { local = accept.checked; invalidate(); paint(); };
      body.append(label(tr('Использовать локальный источник для первой публикации','Use local source for initial publication'),accept));
    }
    const main = tr('Цена в хаосах','Chaos price'), second = tr('Оборот','Volume');
    function field(row, key, title, min, max) {
      const f = node('input');
      f.type = 'number'; f.min = String(min); f.max = String(max); f.step = 'any';
      f.value = (edits.get(row.baseId) || row)[key] ?? (key === 'volume' ? 0 : '');
      f.setAttribute('aria-label',row.name+' · '+title);
      f.disabled = !!restore || data.blocked;
      f.oninput = () => {
        const draft = edits.get(row.baseId) || { baseId:row.baseId, chaos:row.chaos ?? '', volume:row.volume ?? 0 };
        draft[key] = f.value;
        if (draft.chaos !== '' && draft.volume !== '' && Number(draft.chaos) === row.chaos && Number(draft.volume) === row.volume)
          edits.delete(row.baseId);
        else edits.set(row.baseId,draft);
        f.setAttribute('aria-invalid',String(!f.value || !f.validity.valid));
        invalidate();
      };
      return f;
    }
    const rows = data.rows.map(r => [r.name,field(r,'chaos',main,0.0001,1000000),field(r,'volume',second,0,1e12),
      button('↺', () => { edits.delete(r.baseId); invalidate(); paint(); },!!restore)]);
    const grid = table([tr('Валюта','Currency'),main,second,tr('Сбросить','Discard')],rows);
    const headers = grid.querySelectorAll('th');
    headers[1].id = 'v1444Main';
    headers[2].id = 'v1444Second';
    body.append(search(query,q => { query = q; load(); }),grid,pager(data,p => load(p)));
    const more = node('details'), diff = node('div',null,'v1444Diff');
    more.open = !!preview;
    more.append(node('summary',tr('Опубликовать','Publish'),'v1444More'),diff);
    if (preview) {
      const value = x => x == null ? '—' : String(x);
      diff.append(table([tr('Валюта','Currency'),main,second],preview.diff.map(d => [
        d.league+' · '+d.name,value(d.before)+' → '+value(d.after),value(d.oldVolume)+' → '+value(d.volume)])),
        button(tr('Опубликовать','Publish'),publish));
    }
    body.append(button(tr('Сравнить','Compare'),compare,data.blocked || error || !(data.exists || local)),more);
  }
  BS14.register({ id:'v1444',tab:'gamba',key:'rates',title:{ru:'Публикация курсов',en:'Publish rates'},
    mount(panel) { root = node('div'); panel.append(root); },
    enter() { active = true; paint(); if (!edits.size) load(); },
    localize:paint,
    leave() { active = false; read.cancel(); invalidate(); }
  });
})();
