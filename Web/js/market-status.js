// One presentation for the actual core snapshot on Faustus, Rates and guest Rules.
const bsMarketStatus = (() => {
  const label = (value, language, fallback) => {
    const s = String(value || '');
    return !s || (language === 'en' && /[\u0400-\u052f]/.test(s)) ? fallback : s;
  };
  function render(host, market, language, selectedTable = '') {
    if (!host) return;
    const tr = (ru, en) => language === 'ru' ? ru : en;
    const bindings = market?.bindings || [];
    const status = market?.status || 'unknown';
    const stale = status === 'stale';
    const warn = stale || status === 'unknown' || bindings.some(b => b.available !== true);
    const text = status === 'baseline' ? tr('Базовые цены', 'Baseline prices')
      : stale ? tr('Курсы устарели. Новые заявки и исполнение Listed приостановлены.', 'Rates expired. New orders and Listed fills are paused.')
      : status === 'fresh' ? tr('Курсы актуальны', 'Rates are fresh')
      : tr('Не удалось проверить курсы', 'Rate availability unknown');
    const head = document.createElement('strong');
    head.textContent = 'Faustus · ' + text;
    host.className = 'field-hint bs-market-status' + (warn ? ' studio-notice warning' : '');
    host.dataset.marketStatus = status;
    host.replaceChildren(head);
    function line(value) {
      const row = document.createElement('div');
      row.textContent = value;
      host.append(row);
    }
    if (!market || status === 'unknown') return;
    const hour = new Date(Number(market.sourceHour) * 1000);
    if (status !== 'baseline' && market.sourceHour && Number.isFinite(hour.getTime()))
      line(tr('Источник ', 'Source ') + hour.toISOString().slice(0, 16).replace('T', ' ') + ' UTC · '
        + tr('срок ', 'valid for ') + market.maxAgeDays + tr(' дн.', ' days'));
    const table = value => label(value, language, '—');
    line('Standard → ' + table(market.standardTable) + ' · ' + tr('Остальные лиги', 'Other leagues') + ' → ' + table(market.leagueTable));
    if (bindings.length) line(bindings.map((b, i) => label(b.league, language, 'League #' + (i + 1)) + ' → ' + table(b.table)
      + (b.available === true ? '' : tr(' (нет торгов)', ' (unavailable)'))).join(' · '));
    if (selectedTable) {
      const assigned = bindings.reduce((arr, b, i) => {
        if (b.table === selectedTable) arr.push(label(b.league, language, 'League #' + (i + 1)));
        return arr;
      }, []);
      line(tr('Выбрана таблица ', 'Selected table ') + table(selectedTable) + ' · ' +
        (assigned.join(', ') || tr('без привязки к загруженным лигам', 'unused by loaded leagues')));
    }
    if (market.unusedTables?.length)
      line(tr('Без привязки к загруженным лигам · ', 'Unused by loaded leagues · ') + market.unusedTables.map(table).join(', '));
  }
  return { render, label };
})();
