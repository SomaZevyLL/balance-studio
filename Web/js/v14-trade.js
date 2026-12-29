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

  const headers = [tr('Предмет', 'Item'), tr('Вкладка', 'Tab'), tr('Цена и источник', 'Price & source')];
  const rows = priced.map(r => {
    const priceWrap = node('span', null, null, 'bsu-trade-price-cell');
    priceWrap.append(
      node('span', `${r.amount} × ${r.priceLabel}`, null, 'bsu-trade-price'),
      node('span', r.origin === 'tab' ? tr('Вкладка', 'Tab') : tr('Предмет', 'Item'), null, 'bsu-trade-src')
    );
    return [String(r.base || '—'), String((Number(r.tab) || 0) + 1), priceWrap];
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
