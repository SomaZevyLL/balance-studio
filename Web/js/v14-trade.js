function v14TradeSearches() {
  const { node, tr, tools, label, button, option } = v14Private;
  const key = 'bs_trade_queries';
  const versions = new Map();
  let watching = false, timer, nextNotice = 0;

  function criteria() {
    try {
      const list = JSON.parse(window.bsStorage.get(key));
      return Array.isArray(list) ? list.filter(q => typeof q === 'string' && q.trim() && q.length <= 80).slice(0, 8) : [];
    } catch { return []; }
  }
  function write(list) {
    if (window.bsStorage.set(key, JSON.stringify(list))) return true;
    window.bsToast(tr('Хранилище браузера недоступно.', 'Browser storage is unavailable.'), 'warn');
    return false;
  }
  function pause() { if (timer != null) clearTimeout(timer); timer = null; }
  function stop() { pause(); watching = false; }
  function reset() { stop(); versions.clear(); }
  function accepted(query, version) {
    if (!query || !version || !criteria().includes(query)) return;
    const before = versions.get(query);
    if (before && before !== version) {
      // Recheck on the next authorized response. Never queue a private notification after leaving.
      if (Date.now() < nextNotice) return;
      nextNotice = Date.now() + 60000;
      window.bsToast(tr('Изменились результаты сохранённого поиска.', 'Saved search results changed.'), 'info');
    }
    versions.set(query, version);
  }
  function paint(form, query, version, run, recheck) {
    const field = form.querySelector('input');
    const saved = criteria();
    form.append(button(tr('Сохранить поиск', 'Save search'), () => {
      const q = field.value.trim();
      if (!q || q.length > 80) {
        window.bsToast(tr('Укажите название предмета.', 'Enter an item name.'), 'warn');
        return;
      }
      const list = [q, ...saved.filter(x => x !== q)].slice(0, 8);
      if (!write(list)) return;
      for (const old of versions.keys()) if (!list.includes(old)) versions.delete(old);
      run(q);
    }));
    if (!saved.length) { stop(); return; }
    const picker = node('select');
    for (const q of saved) option(picker, q, q);
    if (saved.includes(query)) picker.value = query;
    const group = tools(label(tr('Мои запросы · до 8', 'My searches · up to 8'), picker),
      button(tr('Проверить', 'Check now'), () => run(picker.value)),
      button(tr('Удалить', 'Remove'), () => {
        if (!write(saved.filter(q => q !== picker.value))) return;
        versions.delete(picker.value);
        run(query);
      }));
    form.append(group);
    if (!saved.includes(query) || !version) { stop(); return; }
    const watch = node('input');
    watch.type = 'checkbox';
    watch.checked = watching;
    function schedule() {
      pause();
      if (!watching) return;
      timer = setTimeout(() => {
        if (!form.isConnected || !form.getClientRects().length || !criteria().includes(query)) { stop(); return; }
        if (document.hidden || document.activeElement === field || field.value.trim() !== query) schedule();
        else recheck();
      }, 30000);
    }
    watch.onchange = () => { watching = watch.checked; schedule(); };
    group.append(label(tr('Следить за текущим поиском каждые 30 с', 'Watch current search every 30 s'), watch));
    schedule();
  }
  return { pause, stop, reset, accepted, paint };
}

function v14TradeRows(root, saved, id) {
  const { node, tr, table } = v14Private;
  const allRows = Array.isArray(saved?.rows) ? saved.rows : [];
  const priced = allRows.filter(r => r.status === 'priced');
  const skipped = allRows.filter(r => r.status !== 'priced');

  const headNote = node('div', null, null, 'v14-tools');
  headNote.append(
    node('strong', tr('Цена вкладки', 'Tab price'), id + 'Second'),
    node('span', tr('Используется, если у предмета нет собственной распознанной цены.', 'Used when the item has no recognized price of its own.'), null, 'muted')
  );

  const chaos = n => n == null ? '—' : Number(n).toLocaleString(lang, {maximumFractionDigits: 8}) + ' ' + tr('хаос.', 'chaos');
  const batch = saved.batch, market = saved.market;
  if (batch && market) {
    const freshness = {
      fresh: tr('актуально', 'fresh'), missing: tr('нет курса', 'unavailable'),
      stale: tr('курс устарел', 'stale'), baseline: tr('базовый курс не подтверждён', 'unverified baseline')
    };
    const stamp = market.sourceHour ? new Date(market.sourceHour * 1000).toLocaleString(lang) : '';
    const source = [tr('Обмен валюты', 'Currency Exchange'), market.table,
      freshness[market.status] || tr('неизвестно', 'unknown'), stamp].filter(Boolean).join(' · ');
    root.append(node('p', source, null, 'muted'),
      node('strong', tr('Все страницы', 'All pages') + ' · ' + tr('Оценено единиц', 'Units valued') +
        ' ' + batch.valued + ' / ' + batch.quantity + ' · ' + tr('Сумма', 'Total') + ' ' + chaos(batch.sum)),
      node('p', tr('Исключено объявлений', 'Listings excluded') + ' · ' +
        tr('по просьбе владельца', 'by owner') + ' ' + batch.skipped + ' · ' +
        tr('без допустимой цены', 'invalid price') + ' ' + batch.invalid + ' · ' +
        tr('без актуального курса', 'no fresh rate') + ' ' + batch.missing, null, 'muted'));
  }
  const headers = [tr('Предмет', 'Item'), tr('Вкладка', 'Tab'), tr('Цена и источник', 'Price & source'),
    tr('Ориентир за ед.', 'Estimate per unit'), tr('За стопку', 'Stack value'), tr('Доверие', 'Confidence')];
  const rows = priced.map(r => {
    const priceWrap = node('span', null, null, 'bsu-trade-price-cell');
    priceWrap.append(
      node('span', `${r.amount} × ${r.priceLabel}`, null, 'bsu-trade-price'),
      node('span', r.origin === 'tab' ? tr('Вкладка', 'Tab') : tr('Предмет', 'Item'), null, 'bsu-trade-src')
    );
    const item = node('span');
    if (r.iconArt && window.bsSprites) item.append(window.bsSprites.frame(r.iconArt, { kind: 'item', size: 24 }));
    item.append(String(r.base || '—') + ' × ' + (r.quantity ?? 1));
    const confidence = r.confidence === 'traded' ? tr('Среднее · есть сделки', 'Medium · traded') :
      r.confidence === 'low' ? tr('Низкое · нет объёма', 'Low · no volume') : tr('Нет данных', 'No data');
    return [item, String((Number(r.tab) || 0) + 1), priceWrap, chaos(r.unit), chaos(r.stack), confidence];
  });

  root.append(headNote, table(headers, rows));

  // Show Skipped block strictly when skipped count > 0.
  if (skipped.length > 0) {
    const more = node('details', null, null, 'bsu-trade-skipped');
    more.append(
      node('summary', tr('Пропущено', 'Skipped') + ' · ' + skipped.length, id + 'More'),
      table(
        [headers[0], headers[1], tr('Причина', 'Reason')],
        skipped.map(r => [
          String(r.base || '—'),
          String((Number(r.tab) || 0) + 1),
          r.status === 'skipped' ? tr('Исключено владельцем', 'Skipped by owner') : tr('Нет допустимой цены', 'No valid price'),
        ])
      )
    );
    root.append(more);
  }
}
v14Private.listings(true);
