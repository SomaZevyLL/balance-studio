const RATE_EDITOR_I18N = {
  ru: {
    version: 'Версия таблицы',
    savePrice: 'Сохранить правило цен',
    priceSaved: 'Правило цен торговцев сохранено.',
    priceError: 'Не удалось загрузить правило цен.',
    retryPrice: 'Повторить загрузку',
    current: 'Текущая',
    previous: 'Предыдущая версия ',
    price: 'Цена в хаосах',
    volume: 'Оборот',
    publish: 'Опубликовать',
    review: 'Проверить изменения',
    allowSource: 'Сначала разрешите локальный источник в таблице курсов.',
    invalid: 'Проверьте цену и оборот. Выберите от 1 до 32 валют.',
    restorePrompt: 'Восстановить выбранную резервную версию общей таблицы курсов?',
    publishPrompt: 'Заменить общую таблицу курсов опубликованным черновиком? Комиссия Фаустуса в золоте не изменится.',
    stalePrompt: 'Снимок устарел. Публикация не обновит дату курсов, биржа останется недоступна.\n',
    title: 'Публикация курсов',
    cancel: 'Отмена',
    published: 'Курсы опубликованы',
    changed: 'Таблица курсов изменилась. Черновик сохранён — обновите и сравните снова.',
    refresh: 'Обновите данные курсов',
    retain: 'Черновик правок сохранён до явного сброса.',
    loading: 'Загрузка курсов…',
    unused: ' · без привязки',
    baseline: 'базовые цены',
    rateFile: 'файл курсов',
    hour: ' ч',
    stale: 'Устарел',
    baselineMarket: 'Базовый рынок',
    fresh: 'Актуален',
    source: 'Источник: ',
    edits: 'Правок в черновике: ',
    discard: 'Сбросить',
    assignments: 'Привязки таблиц',
    goToLeague: 'Перейти к таблице лиги…',
    gameLeague: 'Игровая лига',
    table: 'Таблица цен',
    expired: 'Срок действия курсов истёк',
    maxAge: 'Предельный возраст в днях',
    manualAge: 'Ручная правка сохраняет дату источника.',
    unavailable: 'Публикация временно заблокирована',
    writing: 'Идёт запись файла.',
    external: 'Обнаружен внешний издатель',
    blocked: ' Редактирование и публикация отключены.',
    localMode: 'Использовать локальный источник для первой публикации',
    fees: 'Комиссия Фаустуса в золоте настраивается отдельно и не меняется публикацией курсов.',
    draft: 'Черновик курсов',
    baseCurrency: 'Базовая валюта. Курс всегда равен 1.',
    clearEdit: 'Сбросить правку этой строки',
    resetRow: 'Сбросить строку',
    currency: 'Валюта',
    rate: 'Текущий курс',
    reset: 'Сброс строки',
    filter: 'Поиск валюты…',
    editedOnly: 'Изменённые на странице',
    compare: 'Сравнить',
    comparePublish: 'Сравнение и публикация',
    staleSnapshot: 'Снимок устарел',
    keepDate: 'Исходная дата сохранится',
    compareHint: 'Нажмите «Сравнить», чтобы увидеть разницу между текущими и черновыми курсами перед публикацией.',
    restoreVersion: 'Восстановление резервной версии таблицы',
    restoreHint: 'Отдельная операция от сброса отдельной строки. Недоступна, пока в черновике есть несохранённые правки.',
    none: 'Не выбрано (режим черновика)',
    restore: 'Восстановить'
  },
  en: {
    version: 'Table version',
    savePrice: 'Save pricing rule',
    priceSaved: 'Vendor pricing rule saved.',
    priceError: 'Could not load the pricing rule.',
    retryPrice: 'Retry loading',
    current: 'Current',
    previous: 'Previous version ',
    price: 'Chaos price',
    volume: 'Volume',
    publish: 'Publish',
    review: 'Review changes',
    allowSource: 'Allow the local source in the rate table first.',
    invalid: 'Check price and volume. Select 1 to 32 currencies.',
    restorePrompt: 'Restore the selected backup version of the shared rate table?',
    publishPrompt: 'Replace the shared rate table with this draft? Faustus gold fees remain unchanged.',
    stalePrompt: 'This snapshot is stale. Publishing keeps its original date and the market will remain unavailable.\n',
    title: 'Publish rates',
    cancel: 'Cancel',
    published: 'Rates published',
    changed: 'Rate table changed. Draft kept — refresh and compare again.',
    refresh: 'Refresh rate data',
    retain: 'Your draft edits are kept until explicitly discarded.',
    loading: 'Loading rates…',
    unused: ' · unused',
    baseline: 'baseline prices',
    rateFile: 'rate file',
    hour: ' h',
    stale: 'Stale',
    baselineMarket: 'Baseline market',
    fresh: 'Fresh',
    source: 'Source: ',
    edits: 'Draft edits: ',
    discard: 'Discard',
    assignments: 'Table assignments',
    goToLeague: 'Go to a league’s table…',
    gameLeague: 'Game league',
    table: 'Rate table',
    expired: 'Rates have expired',
    maxAge: 'Maximum age in days',
    manualAge: 'Manual edits preserve the original timestamp.',
    unavailable: 'Publishing temporarily unavailable',
    writing: 'A file is being written.',
    external: 'External publisher detected',
    blocked: ' Editing and publishing are disabled.',
    localMode: 'Use local source for initial publication',
    fees: 'Faustus gold fees are configured separately and are unaffected by publishing exchange rates.',
    draft: 'Rate draft',
    baseCurrency: 'Base currency. The rate is always 1.',
    clearEdit: 'Reset this row edit',
    resetRow: 'Reset row',
    currency: 'Currency',
    rate: 'Current rate',
    reset: 'Row reset',
    filter: 'Filter currency…',
    editedOnly: 'Edited on this page',
    compare: 'Compare',
    comparePublish: 'Compare & publish',
    staleSnapshot: 'Stale snapshot',
    keepDate: 'Original date will be kept',
    compareHint: 'Click Compare to inspect current vs draft rate changes before publishing.',
    restoreVersion: 'Restore backup rate version',
    restoreHint: 'Separate from per-row reset. Unavailable while manual draft edits are active.',
    none: 'None (draft mode)',
    restore: 'Restore'
  }
};

(() => {
  const { node, label, tools, option, button, search, statePanel, pager, reader, post, table } = v14Private;
  const rateText = () => RATE_EDITOR_I18N[lang === 'ru' ? 'ru' : 'en'];
  const read = reader(), edits = new Map();
  let editedOnly = false;
  let root, data, query = '', local = false, preview, restore = '', busy = false, error = false, active = false;

  // The server denominates every rate in Chaos Orbs. Only its volume can change.
    const chaosId = 'Metadata/Items/Currency/CurrencyRerollRare';
    const originals = new Map();
  const hasDraft = () => edits.size + (restore ? 1 : 0);
  const blocked = () => !data || !!data.blocked || error || !(data.exists || local);
  const priceHost = document.getElementById('v1444Vendor');
  const priceUrl = '/api/gamba/price-level';
  let priceSaved, priceDraft, priceBusy = false, priceError = false;
  const priceDirty = () => priceSaved !== priceDraft;

  function showPrice() {
    if (!priceHost) return;
    const { node, button } = window.bsUI;
    const t = T(), rt = rateText();
    const input = Object.assign(node('input', 'bs-toggle'), {
      id: 'v1444PriceByCharacterLevel', type: 'checkbox', checked: !!priceDraft,
      disabled: priceBusy || priceSaved == null || priceError
    });
    const submit = button(rt.savePrice, 'btn sm primary', savePrice);
    submit.disabled = !priceDirty() || priceBusy;
    input.onchange = () => {
      priceDraft = input.checked;
      submit.disabled = !priceDirty();
      syncActions();
    };
    const retry = priceError && button(rt.retryPrice, 'btn sm', () => loadPrice(studioSignal));
    priceHost.replaceChildren(node('div', 'bsu-rates-section ad-rates-overview',
      window.bsSprites.token('currency', 28), node('strong', '', t.gPriceByCharLevelTitle),
      node('label', 'chk-label', input, t.gPriceByCharLevel), retry || submit,
      node('div', 'bsu-rates-fee-note', priceError ? rt.priceError : t.gPriceByCharLevelHlp)));
  }

  async function loadPrice(signal) {
    if (!priceHost || priceDirty() || priceBusy) return;
    priceError = false;
    priceSaved = priceDraft = undefined;
    showPrice();
    const res = await apiRequest(priceUrl, { cache: 'no-store', signal, silentError: true });
    if (signal?.aborted || !active) return;
    priceError = !res.ok || typeof res.data?.priceByCharacterLevel !== 'boolean';
    if (!priceError) {
      priceSaved = priceDraft = res.data.priceByCharacterLevel;
      // Preserve pending edits in the original gambling form.
      if (gambaConfig && $('gPriceByCharacterLevel').checked === !!gambaConfig.priceByCharacterLevel)
        syncGambaPrice(priceSaved);
    }
    showPrice();
  }

  async function savePrice() {
    if (priceBusy || !priceDirty()) return;
    priceBusy = true;
    showPrice();
    syncActions();
    try {
      const res = await apiRequest(priceUrl, { method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ priceByCharacterLevel: priceDraft }) });
      if (!res.ok) return;
      priceSaved = priceDraft = res.data.priceByCharacterLevel;
      syncGambaPrice(priceSaved);
      bsToast(rateText().priceSaved, 'ok');
    } finally {
      priceBusy = false;
      showPrice();
      syncActions();
    }
  }
  function syncActions() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh('v1444');
  }

  function discard() {
    if (busy) return;
    edits.clear();
    originals.clear();
    restore = '';
    local = editedOnly = false;
    invalidate();
    data = null;
    paint();
    load();
  }

  function snapshots() {
    const before = {}, after = {};
    if (priceDirty()) {
      before[T().gPriceByCharLevel] = priceSaved;
      after[T().gPriceByCharLevel] = priceDraft;
    }
    if (restore) {
      const key = rateText().version;
      before[key] = rateText().current;
      after[key] = rateText().previous + (data.restoreIds.indexOf(restore) + 1);
    }
    for (const [id, edit] of edits) {
      const row = originals.get(id);
      if (!row) continue;
      for (const key of ['chaos', 'volume']) {
        const caption = row.name + ' · ' + (key === 'chaos' ? rateText().price : rateText().volume);
        const last = row[key] ?? (key === 'volume' ? 0 : '');
        if (edit[key] === '' ? last === '' : Number(edit[key]) === last) continue;
        before[caption] = last;
        after[caption] = edit[key];
      }
    }
    return [{ domain: 'v1444', before, after }];
  }

  // Save enters the existing stamp/preview/confirm/publish flow, one step per click.
  if (typeof studioNav !== 'undefined' && typeof studioNav.register === 'function') {
    studioNav.register('v1444', {
      dirtyCount: () => hasDraft() + Number(priceDirty()), snapshots,
      discard() {
        if (busy || priceBusy) return;
        priceDraft = priceSaved;
        showPrice();
        if (hasDraft()) discard();
        else syncActions();
      },
      footer: () => priceDirty() ? { busy: busy || priceBusy, blocked: false, primary: rateText().savePrice } : ({
        busy, blocked: blocked(),
        primary: preview ? rateText().publish : rateText().review,
        hint: data && !data.exists && !local
          ? rateText().allowSource : ''
      }),
      save: async () => {
        if (active && priceDirty() && !busy) return savePrice();
        if (!active || !hasDraft() || busy || blocked()) return;
        if (preview) return publish();
        await compare();
        const diff = root?.querySelector('#v1444Diff');
        if (active && preview && diff) {
          diff.tabIndex = -1;
          diff.scrollIntoView({ block: 'center' });
          diff.focus({ preventScroll: true });
        }
      }
    });
  }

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
    if (busy || !active || blocked()) return;
    const changes = [...edits.values()].map(r => ({ baseId: r.baseId, chaos: Number(r.chaos), volume: Number(r.volume) }));
    if (!restore && (!changes.length || changes.length > 32 ||
        [...edits.values()].some(r => r.chaos === '' || r.volume === '') ||
        changes.some(r => (r.baseId === chaosId && r.chaos !== 1) || !(r.chaos >= 0.0001 && r.chaos <= 100000000 && r.volume >= 0 && r.volume <= 1e12)))) {
      toast(rateText().invalid, 'err');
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
    syncActions();
    const confirmBody = restore
      ? rateText().restorePrompt
      : rateText().publishPrompt;
    const caution = pending.stale ? rateText().stalePrompt : '';
    const yes = await bsConfirm(caution + confirmBody, {
      title: rateText().title,
      okText: rateText().publish,
      cancelText: rateText().cancel,
      danger: true,
    });
    if (!yes || !active || pending !== preview) { busy = false; syncActions(); return; }
    invalidate();
    paint();
    const result = await post('rates/publish', { stamp: data.stamp, token: pending.token });
    busy = false;
    if (result.ok) {
      edits.clear();
      originals.clear();
      restore = '';
      local = false;
      data = null;
      if (active) load();
      toast(rateText().published, 'ok');
    } else {
      toast(rateText().changed, 'warn');
    }
    paint();
  }

  function paint() {
    if (!root || !active) return;
    syncActions();
    const body = node('fieldset');
    body.disabled = busy;
    root.replaceChildren(body);

    if (error) {
      body.append(statePanel('warn',
        rateText().refresh,
        rateText().retain,
        () => load()
      ));
    }
    if (!data) {
      if (!error) body.append(statePanel('loading', rateText().loading));
      return;
    }

    // Card 1: Draft header, league selector, source timestamp/stamp, and separate Faustus fee notice.
    const topCard = node('div', null, null, 'bsu-rates-section ad-rates-overview');
    const league = node('select');
    league.id = 'v1444Table';
    for (const [index, name] of (data.leagues || []).entries()) {
      const unused = data.market?.unusedTables?.includes(name);
      const display = data.market ? bsMarketStatus.label(name, lang, 'Table #' + (index + 1)) : name;
      option(league, display + (unused ? rateText().unused : ''), name);
    }
    league.value = data.league || '';
    league.disabled = edits.size > 0 || !!restore;
    league.onchange = () => { invalidate(); load(1, league.value); };

    const origin = data.source === 'balance-studio' ? 'Balance Studio'
      : data.source === 'baseline' ? rateText().baseline : rateText().rateFile;
    const age = data.ageSeconds == null ? '' : ' · ' + Math.floor(data.ageSeconds / 3600) + rateText().hour;
    const status = data.status === 'stale' ? rateText().stale
      : data.status === 'baseline' ? rateText().baselineMarket : rateText().fresh;
    const stampInfo = node('span',
      rateText().source + origin + (data.exists ? ' · ' + formatStampTime(data.sourceHour) + age + ' · #' + String(data.stamp).slice(0, 8) : ''),
      null,
      'badge'
    );
    const editBadge = node('span',
      rateText().edits + edits.size,
      null,
      'badge' + (edits.size > 0 ? ' warn' : '')
    );

    const discardBtn = button(rateText().discard, async () => {
      if (!hasDraft() || !window.bsAdmin || await bsAdmin.confirmDiscard()) discard();
    });

    if (data.market) {
      const info = node('div', null, 'v1444Market');
      bsMarketStatus.render(info, data.market, lang, data.league);
      if (data.status === 'stale' || data.blocked || !window.bsUI) topCard.append(info);
      else topCard.append(window.bsUI.disclosure(rateText().assignments, [info], 'bsu-options'));
      if (data.market.bindings?.length) {
        const game = node('select', null, 'v1444GameLeague');
        option(game, rateText().goToLeague, '');
        for (const [i, b] of data.market.bindings.entries()) {
          const name = bsMarketStatus.label(b.league, lang, 'League #' + (i + 1));
          option(game, name + ' → ' + bsMarketStatus.label(b.table, lang, '—'), b.league);
        }
        game.disabled = league.disabled;
        game.onchange = () => { if (game.value) { invalidate(); load(1, null, game.value); } };
        topCard.append(tools(label(rateText().gameLeague, game)));
      }
    }
    topCard.append(tools(label(rateText().table, league), stampInfo,
      node('span', status, 'v1444Status', data.status === 'stale' ? 'badge warn' : 'badge'), editBadge, discardBtn));
    if (data.status === 'stale') topCard.append(statePanel('warn',
      rateText().expired,
      rateText().maxAge + ' · ' + data.maxAgeDays + '. ' +
      rateText().manualAge));

    if (data.blocked) {
      topCard.append(statePanel('warn',
        rateText().unavailable,
        (data.blocker === 'writing' ? rateText().writing
          : rateText().external +
            (data.blocker && data.blocker !== 'external' ? ' · ' + data.blocker : '')) +
        rateText().blocked
      ));
    }

    if (!data.exists) {
      const accept = node('input');
      accept.type = 'checkbox';
      accept.checked = local;
      accept.onchange = () => { local = accept.checked; invalidate(); paint(); };
      topCard.append(label(rateText().localMode, accept));
    }

    // Separate Faustus fee notice (explicitly distinct from rate table and version restore).
    topCard.append(node('div',
      rateText().fees,
      null,
      'bsu-rates-fee-note'
    ));
    body.append(topCard);

    // Card 2: Draft editor comparing current values vs editable draft + per-row reset.
    const editorCard = node('div', null, null, 'bsu-rates-section');
    editorCard.append(node('h3', rateText().draft, null, 'bsu-flows-section-title'));

    const main = rateText().price;
    const second = rateText().volume;

    function field(row, key, title, min, max) {
      const f = node('input');
      f.type = 'number';
      f.min = String(min);
      f.max = String(max);
      f.step = 'any';
      f.value = (edits.get(row.baseId) || row)[key] ?? (key === 'volume' ? 0 : '');
      f.setAttribute('aria-label', row.name + ' · ' + title);
      f.disabled = !!restore || !!data.blocked;
      f.dataset.rateKey = key;
      f.dataset.rateId = String(row.baseId);
      if (key === 'chaos' && row.baseId === chaosId) {
          f.readOnly = true;
          f.value = '1';
          f.title = rateText().baseCurrency;
          f.setAttribute('aria-description', f.title);
          return f;
      }
      f.oninput = () => {
        if (!originals.has(row.baseId)) originals.set(row.baseId, row);
        const draft = edits.get(row.baseId) || { baseId: row.baseId, chaos: row.baseId === chaosId ? 1 : row.chaos ?? '', volume: row.volume ?? 0 };
        draft[key] = f.value;
        if (draft.chaos !== '' && draft.volume !== '' && Number(draft.chaos) === row.chaos && Number(draft.volume) === row.volume)
          edits.delete(row.baseId);
        else
          edits.set(row.baseId, draft);
        if (!edits.has(row.baseId)) originals.delete(row.baseId);
        f.setAttribute('aria-invalid', String(!f.value || !f.validity.valid));
        league.disabled = hasDraft() > 0;
        const game = root.querySelector('#v1444GameLeague');
        if (game) game.disabled = league.disabled;
        version.disabled = !!edits.size || !data.exists || !(data.restoreIds || []).length;
        editBadge.textContent = rateText().edits + edits.size;
        editBadge.classList.toggle('warn', !!edits.size);
        const reset = f.closest('tr')?.querySelector('button');
        if (reset) reset.disabled = !!restore || !edits.has(row.baseId);
        invalidate();
        syncActions();
      };
      return f;
    }

    const rows = (data.rows || []).map(r => {
      const curChaos = node('span', r.chaos == null ? '—' : String(r.chaos), null, 'bsu-rates-cur');
      const resetRowBtn = button('↺', () => {
        edits.delete(r.baseId);
        originals.delete(r.baseId);
        invalidate();
        paint();
      }, !!restore || !edits.has(r.baseId));
      if (window.bsSprites) resetRowBtn.replaceChildren(window.bsSprites.glyph('undo', 16));
      resetRowBtn.title = rateText().clearEdit;
      resetRowBtn.setAttribute('aria-label', r.name + ' · ' + rateText().resetRow);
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
      rateText().currency,
      rateText().rate,
      main,
      second,
      rateText().reset,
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
    controls.append(search(query, q => { query = q; load(); }, rateText().filter),
      label(rateText().editedOnly, filter));
    editorCard.append(controls, grid);
    updateRows();
    const pgr = pager(data, p => load(p));
    if (pgr) editorCard.append(pgr);
    body.append(editorCard);

    // Card 3: Compare & Publish preview with explicit confirmation dialog.
    const pubCard = node('div', null, null, 'bsu-rates-section');
    const compareBtn = button(rateText().compare, compare, blocked(), null, 'btn-sm primary');
    pubCard.append(tools(
      node('strong', rateText().comparePublish, 'v1444More'),
      compareBtn
    ));
    const diff = node('div', null, 'v1444Diff');
    if (preview) {
      if (preview.stale) diff.append(statePanel('warn', rateText().staleSnapshot,
        rateText().keepDate + ' · ' + formatStampTime(preview.sourceHour)));
      const value = x => x == null ? '—' : String(x);
      diff.append(
        table(
          [rateText().currency, main, second],
          (preview.diff || []).map(d => [
            d.league + ' · ' + d.name,
            value(d.before) + ' → ' + value(d.after),
            value(d.oldVolume) + ' → ' + value(d.volume),
          ])
        ),
        tools(button(rateText().publish, publish, false, null, 'btn-sm primary'))
      );
    } else {
      diff.append(node('p',
        rateText().compareHint,
        null, 'muted'));
    }
    pubCard.append(diff);
    body.append(pubCard);

    // Card 4: Visually separated Backup Version Restore panel.
    const restoreCard = node('div', null, null, 'bsu-rates-restore-card');
    restoreCard.append(node('strong', rateText().restoreVersion));
    restoreCard.append(node('span',
      rateText().restoreHint,
      null, 'muted'));
    const version = node('select');
    option(version, rateText().none, '');
    (data.restoreIds || []).forEach((id, i) => option(version, rateText().previous + (i + 1), id));
    version.value = restore;
    version.disabled = edits.size > 0 || !data.exists || !(data.restoreIds || []).length;
    version.onchange = () => { restore = version.value; invalidate(); paint(); };
    restoreCard.append(tools(label(rateText().restore, version)));
    body.append(restoreCard);
  }

  BS14.register({
    id: 'v1444',
    tab: 'gamba',
    key: 'rates',
    title: { ru: RATE_EDITOR_I18N.ru.title, en: RATE_EDITOR_I18N.en.title },
    mount(panel) { root = node('div'); panel.append(root); },
    enter(panel, signal) {
      active = true;
      loadPrice(signal);
      paint();
      if (hasDraft()) return;
      const fromLeague = new URLSearchParams(globalThis.location?.search || '').get('gameLeague');
      if (fromLeague) load(1, null, fromLeague);
      else load();
    },
    localize() { showPrice(); paint(); },
    leave() { active = false; read.cancel(); invalidate(); }
  });
})();
