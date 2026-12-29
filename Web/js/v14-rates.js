(() => {
  const { tr, node, label, tools, option, button, search, statePanel, pager, reader, post, table } = v14Private;
  const read = reader(), edits = new Map();
  let root, data, query = '', local = false, preview, restore = '', busy = false, error = false, active = false;

  function invalidate() {
    preview = null;
    const diff = root?.querySelector('#v1444Diff');
    if (diff) diff.replaceChildren();
  }

  function formatStampTime(sec) {
    const n = Number(sec);
    if (!Number.isFinite(n) || n <= 0) return '—';
    const d = new Date(n * 1000);
    if (Number.isNaN(d.getTime())) return '—';
    return d.toISOString().replace('T', ' ').slice(0, 16) + ' UTC';
  }

  function load(page = 1, league = data?.league) {
    error = false;
    const params = new URLSearchParams({ page, q: query });
    if (league) params.set('league', league);
    read.get('rates?' + params, next => {
      if (edits.size && data?.stamp !== next.stamp) {
        error = true;
        invalidate();
      } else {
        data = next;
      }
      paint();
    }, () => { error = true; paint(); }, { silentError: true });
  }

  async function compare() {
    const changes = [...edits.values()].map(r => ({ baseId: r.baseId, chaos: Number(r.chaos), volume: Number(r.volume) }));
    if (!restore && (!changes.length || changes.length > 32 ||
        [...edits.values()].some(r => r.chaos === '' || r.volume === '') ||
        changes.some(r => !(r.chaos >= 0.0001 && r.chaos <= 100000000 && r.volume >= 0 && r.volume <= 1e12)))) {
      toast(tr('Проверьте цену и оборот. Выберите от 1 до 32 валют.', 'Check price and volume. Select 1 to 32 currencies.'), 'err');
      return;
    }
    busy = true;
    invalidate();
    paint();
    const result = await post('rates/preview', restore
      ? { stamp: data.stamp, restoreId: restore }
      : { stamp: data.stamp, league: data.league, edits: changes });
    busy = false;
    if (active && result.ok) preview = result.data;
    paint();
  }

  async function publish() {
    const pending = preview;
    if (busy || !pending) return;
    busy = true;
    const confirmBody = restore
      ? tr('Восстановить выбранную резервную версию общей таблицы курсов?', 'Restore the selected backup version of the shared rate table?')
      : tr('Заменить общую таблицу курсов опубликованным черновиком? Комиссия Фаустуса в золоте не изменится.',
        'Replace the shared rate table with this draft? Faustus gold fees remain unchanged.');
    const yes = await bsConfirm(confirmBody, {
      title: tr('Публикация курсов', 'Publish rates'),
      okText: tr('Опубликовать', 'Publish'),
      cancelText: tr('Отмена', 'Cancel'),
      danger: true,
    });
    if (!yes || !active || pending !== preview) { busy = false; return; }
    invalidate();
    paint();
    const result = await post('rates/publish', { stamp: data.stamp, token: pending.token });
    busy = false;
    if (result.ok) {
      edits.clear();
      restore = '';
      local = false;
      data = null;
      if (active) load();
      toast(tr('Курсы опубликованы', 'Rates published'), 'ok');
    } else {
      toast(tr('Таблица курсов изменилась. Черновик сохранён — обновите и сравните снова.', 'Rate table changed. Draft kept — refresh and compare again.'), 'warn');
    }
    paint();
  }

  function paint() {
    if (!root || !active) return;
    const body = node('fieldset');
    body.disabled = busy;
    root.replaceChildren(body);

    if (error) {
      body.append(statePanel('warn',
        tr('Обновите данные курсов', 'Refresh rate data'),
        tr('Черновик правок сохранён до явного сброса.', 'Your draft edits are kept until explicitly discarded.'),
        () => load()
      ));
    }
    if (!data) {
      if (!error) body.append(statePanel('loading', tr('Загрузка курсов…', 'Loading rates…')));
      return;
    }

    // Card 1: Draft header, league selector, source timestamp/stamp, and separate Faustus fee notice.
    const topCard = node('div', null, null, 'bsu-rates-section');
    const league = node('select');
    for (const name of data.leagues || []) option(league, name, name);
    league.value = data.league || '';
    league.disabled = edits.size > 0 || !!restore;
    league.onchange = () => { invalidate(); load(1, league.value); };

    const stampInfo = node('span',
      tr('Источник: ', 'Source: ') + formatStampTime(data.sourceHour) + (data.stamp ? ' · #' + String(data.stamp).slice(0, 8) : ''),
      null,
      'badge'
    );
    const editBadge = node('span',
      tr('Правок в черновике: ', 'Draft edits: ') + edits.size,
      null,
      'badge' + (edits.size > 0 ? ' warn' : '')
    );

    const discardBtn = button(tr('Сбросить', 'Discard'), () => {
      edits.clear();
      restore = '';
      local = false;
      invalidate();
      data = null;
      paint();
      load();
    });

    topCard.append(tools(label(tr('Лига', 'League'), league), stampInfo, editBadge, discardBtn));

    if (data.blocked) {
      topCard.append(statePanel('warn',
        tr('Публикация временно заблокирована', 'Publishing temporarily unavailable'),
        tr('Курсы обновляет другой источник. Редактирование и публикация отключены.', 'Another source is updating rates. Editing and publishing are disabled.')
      ));
    }

    if (!data.exists) {
      const accept = node('input');
      accept.type = 'checkbox';
      accept.checked = local;
      accept.onchange = () => { local = accept.checked; invalidate(); paint(); };
      topCard.append(label(tr('Использовать локальный источник для первой публикации', 'Use local source for initial publication'), accept));
    }

    // Separate Faustus fee notice (explicitly distinct from rate table and version restore).
    topCard.append(node('div',
      tr('Комиссия Фаустуса в золоте настраивается отдельно и не меняется публикацией курсов.',
        'Faustus gold fees are configured separately and are unaffected by publishing exchange rates.'),
      null,
      'bsu-rates-fee-note'
    ));
    body.append(topCard);

    // Card 2: Draft editor comparing current values vs editable draft + per-row reset.
    const editorCard = node('div', null, null, 'bsu-rates-section');
    editorCard.append(node('h3', tr('Черновик курсов', 'Rate draft'), null, 'bsu-flows-section-title'));

    const main = tr('Цена в хаосах', 'Chaos price');
    const second = tr('Оборот', 'Volume');

    function field(row, key, title, min, max) {
      const f = node('input');
      f.type = 'number';
      f.min = String(min);
      f.max = String(max);
      f.step = 'any';
      f.value = (edits.get(row.baseId) || row)[key] ?? (key === 'volume' ? 0 : '');
      f.setAttribute('aria-label', row.name + ' · ' + title);
      f.disabled = !!restore || !!data.blocked;
      f.oninput = () => {
        const draft = edits.get(row.baseId) || { baseId: row.baseId, chaos: row.chaos ?? '', volume: row.volume ?? 0 };
        draft[key] = f.value;
        if (draft.chaos !== '' && draft.volume !== '' && Number(draft.chaos) === row.chaos && Number(draft.volume) === row.volume)
          edits.delete(row.baseId);
        else
          edits.set(row.baseId, draft);
        f.setAttribute('aria-invalid', String(!f.value || !f.validity.valid));
        invalidate();
      };
      return f;
    }

    const rows = (data.rows || []).map(r => {
      const curChaos = node('span', r.chaos == null ? '—' : String(r.chaos), null, 'bsu-rates-cur');
      const resetRowBtn = button('↺', () => {
        edits.delete(r.baseId);
        invalidate();
        paint();
      }, !!restore || !edits.has(r.baseId));
      resetRowBtn.title = tr('Сбросить правку этой строки', 'Reset this row edit');
      resetRowBtn.setAttribute('aria-label', r.name + ' · ' + tr('Сбросить строку', 'Reset row'));
      return [
        String(r.name || ''),
        curChaos,
        field(r, 'chaos', main, 0.0001, 100000000),
        field(r, 'volume', second, 0, 1e12),
        resetRowBtn,
      ];
    });

    const grid = table([
      tr('Валюта', 'Currency'),
      tr('Текущий курс', 'Current rate'),
      main,
      second,
      tr('Сброс строки', 'Row reset'),
    ], rows);
    const headers = grid.querySelectorAll('th');
    if (headers[2]) headers[2].id = 'v1444Main';
    if (headers[3]) headers[3].id = 'v1444Second';

    editorCard.append(search(query, q => { query = q; load(); }, tr('Поиск валюты…', 'Filter currency…')), grid);
    const pgr = pager(data, p => load(p));
    if (pgr) editorCard.append(pgr);
    body.append(editorCard);

    // Card 3: Compare & Publish preview with explicit confirmation dialog.
    const pubCard = node('div', null, null, 'bsu-rates-section');
    const compareBtn = button(tr('Сравнить', 'Compare'), compare, !!data.blocked || error || !(data.exists || local), null, 'btn-sm primary');
    pubCard.append(tools(
      node('strong', tr('Сравнение и публикация', 'Compare & publish'), 'v1444More'),
      compareBtn
    ));
    const diff = node('div', null, 'v1444Diff');
    if (preview) {
      const value = x => x == null ? '—' : String(x);
      diff.append(
        table(
          [tr('Валюта', 'Currency'), main, second],
          (preview.diff || []).map(d => [
            d.league + ' · ' + d.name,
            value(d.before) + ' → ' + value(d.after),
            value(d.oldVolume) + ' → ' + value(d.volume),
          ])
        ),
        tools(button(tr('Опубликовать', 'Publish'), publish, false, null, 'btn-sm primary'))
      );
    } else {
      diff.append(node('p',
        tr('Нажмите «Сравнить», чтобы увидеть разницу между текущими и черновыми курсами перед публикацией.',
          'Click Compare to inspect current vs draft rate changes before publishing.'),
        null, 'muted'));
    }
    pubCard.append(diff);
    body.append(pubCard);

    // Card 4: Visually separated Backup Version Restore panel.
    const restoreCard = node('div', null, null, 'bsu-rates-restore-card');
    restoreCard.append(node('strong', tr('Восстановление резервной версии таблицы', 'Restore backup rate version')));
    restoreCard.append(node('span',
      tr('Отдельная операция от сброса отдельной строки. Недоступна, пока в черновике есть несохранённые правки.',
        'Separate from per-row reset. Unavailable while manual draft edits are active.'),
      null, 'muted'));
    const version = node('select');
    option(version, tr('Не выбрано (режим черновика)', 'None (draft mode)'), '');
    (data.restoreIds || []).forEach((id, i) => option(version, tr('Предыдущая версия ', 'Previous version ') + (i + 1), id));
    version.value = restore;
    version.disabled = edits.size > 0 || !data.exists || !(data.restoreIds || []).length;
    version.onchange = () => { restore = version.value; invalidate(); paint(); };
    restoreCard.append(tools(label(tr('Восстановить', 'Restore'), version)));
    body.append(restoreCard);
  }

  BS14.register({
    id: 'v1444',
    tab: 'gamba',
    key: 'rates',
    title: { ru: 'Публикация курсов', en: 'Publish rates' },
    mount(panel) { root = node('div'); panel.append(root); },
    enter() { active = true; paint(); if (!edits.size) load(); },
    localize: paint,
    leave() { active = false; read.cancel(); invalidate(); }
  });
})();
