(() => {
  const { tr, node, label, tools, option, button, search, statePanel, pager, reader, post, table } = v14Private;
  const read = reader(), edits = new Map();
  let editedOnly = false;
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

  function load(page = 1, league = data?.league, gameLeague = '') {
    error = false;
    const params = new URLSearchParams({ page, q: query });
    if (league) params.set('league', league);
    else if (gameLeague) params.set('gameLeague', gameLeague);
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
    const caution = pending.stale ? tr(
      'Снимок устарел. Публикация не обновит дату курсов, биржа останется недоступна.\n',
      'This snapshot is stale. Publishing keeps its original date and the market will remain unavailable.\n') : '';
    const yes = await bsConfirm(caution + confirmBody, {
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
    league.id = 'v1444Table';
    for (const [index, name] of (data.leagues || []).entries()) {
      const unused = data.market?.unusedTables?.includes(name);
      const display = data.market ? bsMarketStatus.label(name, lang, 'Table #' + (index + 1)) : name;
      option(league, display + (unused ? tr(' · без привязки', ' · unused') : ''), name);
    }
    league.value = data.league || '';
    league.disabled = edits.size > 0 || !!restore;
    league.onchange = () => { invalidate(); load(1, league.value); };

    const origin = data.source === 'balance-studio' ? 'Balance Studio'
      : data.source === 'baseline' ? tr('базовые цены', 'baseline prices') : tr('файл курсов', 'rate file');
    const age = data.ageSeconds == null ? '' : ' · ' + Math.floor(data.ageSeconds / 3600) + tr(' ч', ' h');
    const status = data.status === 'stale' ? tr('Устарел', 'Stale')
      : data.status === 'baseline' ? tr('Базовый рынок', 'Baseline market') : tr('Актуален', 'Fresh');
    const stampInfo = node('span',
      tr('Источник: ', 'Source: ') + origin + (data.exists ? ' · ' + formatStampTime(data.sourceHour) + age + ' · #' + String(data.stamp).slice(0, 8) : ''),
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

    if (data.market) {
      const info = node('div', null, 'v1444Market');
      bsMarketStatus.render(info, data.market, lang, data.league);
      if (data.status === 'stale' || data.blocked || !window.bsUI) topCard.append(info);
      else topCard.append(window.bsUI.disclosure(tr('Привязки таблиц', 'Table assignments'), [info], 'bsu-options'));
      if (data.market.bindings?.length) {
        const game = node('select', null, 'v1444GameLeague');
        option(game, tr('Перейти к таблице лиги…', 'Go to a league’s table…'), '');
        for (const [i, b] of data.market.bindings.entries()) {
          const name = bsMarketStatus.label(b.league, lang, 'League #' + (i + 1));
          option(game, name + ' → ' + bsMarketStatus.label(b.table, lang, '—'), b.league);
        }
        game.disabled = league.disabled;
        game.onchange = () => { if (game.value) { invalidate(); load(1, null, game.value); } };
        topCard.append(tools(label(tr('Игровая лига', 'Game league'), game)));
      }
    }
    topCard.append(tools(label(tr('Таблица цен', 'Rate table'), league), stampInfo,
      node('span', status, 'v1444Status', data.status === 'stale' ? 'badge warn' : 'badge'), editBadge, discardBtn));
    if (data.status === 'stale') topCard.append(statePanel('warn',
      tr('Срок действия курсов истёк', 'Rates have expired'),
      tr('Предельный возраст в днях', 'Maximum age in days') + ' · ' + data.maxAgeDays + '. ' +
      tr('Ручная правка сохраняет дату источника.', 'Manual edits preserve the original timestamp.')));

    if (data.blocked) {
      topCard.append(statePanel('warn',
        tr('Публикация временно заблокирована', 'Publishing temporarily unavailable'),
        (data.blocker === 'writing' ? tr('Идёт запись файла.', 'A file is being written.')
          : tr('Обнаружен внешний издатель', 'External publisher detected') +
            (data.blocker && data.blocker !== 'external' ? ' · ' + data.blocker : '')) +
        tr(' Редактирование и публикация отключены.', ' Editing and publishing are disabled.')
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
        editBadge.textContent = tr('Правок в черновике: ', 'Draft edits: ') + edits.size;
        editBadge.classList.toggle('warn', !!edits.size);
        const reset = f.closest('tr')?.querySelector('button');
        if (reset) reset.disabled = !!restore || !edits.has(row.baseId);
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
        r.iconArt && window.bsSprites
          ? window.bsUI.node('span', 'bs-ico-row', window.bsSprites.frame(r.iconArt, { kind: 'currency', size: 24 }), r.name)
          : String(r.name || ''),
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

    const filter = node('input');
    filter.type = 'checkbox';
    filter.checked = editedOnly;
    const updateRows = () => {
      grid.querySelectorAll('tbody tr').forEach((row, i) => {
        row.hidden = editedOnly && !edits.has(data.rows?.[i]?.baseId);
      });
    };
    filter.onchange = () => { editedOnly = filter.checked; updateRows(); };
    const controls = node('div', null, null, 'bsu-rates-options');
    controls.append(search(query, q => { query = q; load(); }, tr('Поиск валюты…', 'Filter currency…')),
      label(tr('Изменённые на странице', 'Edited on this page'), filter));
    editorCard.append(controls, grid);
    updateRows();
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
      if (preview.stale) diff.append(statePanel('warn', tr('Снимок устарел', 'Stale snapshot'),
        tr('Исходная дата сохранится', 'Original date will be kept') + ' · ' + formatStampTime(preview.sourceHour)));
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
    enter() {
      active = true;
      paint();
      if (edits.size) return;
      const fromLeague = new URLSearchParams(globalThis.location?.search || '').get('gameLeague');
      if (fromLeague) load(1, null, fromLeague);
      else load();
    },
    localize: paint,
    leave() { active = false; read.cancel(); invalidate(); }
  });
})();
