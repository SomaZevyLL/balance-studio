function v14TradeRows(root, more, saved, id) {
  const { node, tr, table } = v14Private;
  const headers = [tr('Предмет','Item'),tr('Вкладка','Tab'),tr('Цена','Price'),tr('Источник','Source')];
  const rows = saved.rows.filter(r => r.status === 'priced').map(r => [r.base, String(r.tab+1), r.amount+' × '+r.priceLabel,
    r.origin === 'tab' ? tr('Вкладка','Tab') : tr('Предмет','Item')]);
  const skipped = saved.rows.filter(r => r.status !== 'priced');
  root.append(node('strong',tr('Цена вкладки','Tab price'),id+'Second'),
    node('p',tr('Используется, если у предмета нет распознанной цены.', 'Used when the item has no recognized price.')), table(headers,rows));
  more.append(node('summary',tr('Пропущено','Skipped')+' · '+skipped.length,id+'More'),
    table([headers[0],headers[1],tr('Причина','Reason')],skipped.map(r => [r.base,String(r.tab+1),
      r.status === 'skipped' ? tr('Исключено владельцем','Skipped by owner') : tr('Нет допустимой цены','No valid price')])));
}
v14Private.listings(true);
