(() => {
  'use strict';
  const el = (tag, cls, ...children) => {
    const n = document.createElement(tag);
    n.className = cls;
    n.append(...children);
    return n;
  };
  const field = (name, input) => el('label', '', name, input);
  const number = (value, min, max) => Object.assign(el('input', ''), {type: 'number', value, min, max, required: true});
  const button = (caption, cls) => Object.assign(el('button', cls, caption), {type: 'button'});
  const select = options => el('select', '', ...options.map(([value, caption]) => new Option(caption, value)));
  const post = (name, data, signal) => apiRequest('/api/loot/analysis/' + name, {
    method: 'POST', signal, silentError: true, headers: {'Content-Type': 'application/json'}, body: JSON.stringify(data)
  });
  function error(result, t) {
    const messages = {
      filter_size: t('Текст превышает 256 КиБ.', 'Text exceeds 256 KiB.'),
      filter_syntax: t('Проверьте блоки и кавычки.', 'Check block headers and quotes.'),
      filter_limit: t('Слишком много блоков, условий или совпадений.', 'Too many blocks, conditions or matches.'),
      filter_timeout: t('Превышено время разбора.', 'Analysis timed out.'),
      simulation_changed: t('Настройки изменились. Повторите расчёт.', 'Settings changed. Recalculate.'),
      shares_catalog: t('Каталог этой лиги ещё не загружен.', 'This league’s catalog is not loaded yet.')
    };
    if (result.status === 401 || result.status === 403) return t('Нужен доступ администратора.', 'Administrator access required.');
    return (messages[result.code] || t('Проверьте данные и доступность симулятора.', 'Check the inputs and simulator availability.'))
      + (result.line ? t(' Строка ', ' Line ') + result.line : '');
  }

  window.lootFilterAnalysis = (host, config, lang, signal) => {
    const t = (ru, en) => lang === 'ru' ? ru : en;
    const text = Object.assign(el('textarea', ''), {
      maxLength: 262144, rows: 6, spellcheck: false, placeholder: 'Show\n    Class "Currency"\nHide\n    Rarity Normal'
    });
    text.setAttribute('aria-label', t('Текст .filter', '.filter text'));
    const file = Object.assign(el('input', ''), {type: 'file', accept: '.filter,text/plain', hidden: true});
    const choose = button(t('Загрузить .filter', 'Load .filter'), 'btn-sm');
    choose.onclick = () => file.click();
    const mode = select([['map', t('Карта', 'Map')], ['boss', t('Босс', 'Boss')], ['campaign', t('Кампания · ур. 35', 'Campaign · level 35')]]);
    const tier = number(16, 1, 17);
    const run = button(t('Сравнить', 'Compare'), 'lf-primary');
    const output = el('div', ''), info = el('output', '');
    const controls = el('div', '', el('h3', '', t('Сравнить .filter', 'Compare .filter')),
      el('p', '', t('Вставьте текст или выберите файл. До 256 КиБ и 1024 блоков. Оба фильтра проверяются на одних выпадениях без изменения добычи.',
        'Paste text or choose a file. Up to 256 KiB and 1,024 blocks. Both filters run on the same sample without changing loot.')),
      choose, file, text, el('div', 'lf-row',
        field(t('Источник', 'Source'), mode), field(t('Тир', 'Tier'), tier), run), info);
    host.append(controls, output);
    let seq = 0;
    function clear(ev) {
      ev.stopPropagation(); // External text is never part of a Filter Studio profile.
      seq++;
      output.replaceChildren();
      info.textContent = '';
      tier.disabled = mode.value === 'campaign';
    }
    controls.addEventListener('input', clear);
    controls.addEventListener('change', clear);
    file.addEventListener('change', async ev => {
      clear(ev);
      const selected = file.files[0];
      if (!selected) return;
      const read = seq;
      text.value = '';
      if (selected.size > 262144) { info.textContent = error({code: 'filter_size'}, t); return; }
      try {
        const content = new TextDecoder('utf-8', {fatal: true}).decode(await selected.arrayBuffer());
        if (read === seq && file.files[0] === selected) text.value = content;
      } catch { if (read === seq) info.textContent = t('Нужен файл UTF-8.', 'Use a UTF-8 file.'); }
    });
    const labels = {
      unsupported: t('Неизвестное условие или язык', 'Unknown condition or language'),
      ambiguous: t('Неоднозначно', 'Ambiguous'), quest: t('Задание', 'Quest item'),
      links: t('6 связей', 'Six links'), minimal: 'Minimal', unique: t('Уникальный', 'Unique'),
      default: t('Нет совпадений', 'No match')
    };
    const verdict = show => show ? t('Показать', 'Show') : t('Скрыть', 'Hide');
    run.onclick = async () => {
      output.replaceChildren();
      if (!text.value.trim() || !tier.reportValidity()) { info.textContent = t('Проверьте текст и тир.', 'Check text and tier.'); return; }
      if (new TextEncoder().encode(text.value).length > 262144) { info.textContent = error({code: 'filter_size'}, t); return; }
      const request = ++seq;
      run.disabled = true;
      info.textContent = t('Анализ…', 'Analysing…');
      const result = await post('explain', {config, input: text.value, tier: Number(tier.value), mode: mode.value}, signal);
      run.disabled = false;
      if (signal?.aborted || !output.isConnected || request !== seq) return;
      if (!result.ok) { info.textContent = error(result, t); return; }
      const {blocks, rows, unsupportedLine} = result.data;
      info.textContent = t('Блоков ', 'Blocks ') + blocks + t(' · предметов ', ' · items ') + rows.length
        + t(' · отличий ', ' · differences ') + rows.filter(x => x.changed).length;
      if (unsupportedLine) output.append(el('p', 'lf-trace', t('Неподдерживаемая строка ', 'Unsupported line ') + unsupportedLine
        + t('. Скрытие запрещено для всей выборки. Цепочки приблизительны.', '. All items kept. Traces are approximate.')));
      for (const item of rows.sort((a,b) => Number(b.changed) - Number(a.changed))) {
        const box = el('div', 'lf-trace', el('div', 'lf-trace-hdr',
          el('strong', '', (item.stackSize > 1 ? item.stackSize + ' × ' : '') + item.baseType),
          el('span', item.changed ? 'lf-reason-badge' : '', 'BS · ' + verdict(item.studio) + ' → .filter · ' + verdict(item.show))));
        if (item.chain.length) box.append(el('div', 'lf-trace-list', item.chain.map(x =>
          t('стр. ', 'line ') + x.line + ' ' + x.action + (x.continue ? ' + Continue' : '')).join(' → ')));
        if (item.protection) box.append(el('small', '', t('Защита · ', 'Protection · ') + labels[item.protection]));
        output.append(box);
      }
    };
  };

  window.lootCurrencyShares = lang => {
    const host = document.getElementById('currencyShares');
    if (!host || host.dataset.lang === lang) return;
    host.dataset.lang = lang;
    const t = (ru, en) => lang === 'ru' ? ru : en;
    const fmt = n => n.toLocaleString(lang, {maximumSignificantDigits: 7});
    const previous = host.querySelector('details');
    const panel = el('details', 'card loot-card', el('summary', 'loot-card-heading',
      window.bsSprites.glyph('currency', 18), t('Доли валют · расчёт без сохранения', 'Currency shares · preview only')));
    panel.open = !!previous?.open;
    const level = number(previous?.querySelector('input[type=number]')?.value || 83, 1, 100);
    const league = Object.assign(el('input', ''), {type: 'text', required: true, maxLength: 128,
      value: previous?.querySelector('input[type=text]')?.value || 'Standard'});
    const mode = select([['normal', t('Обычный', 'Normal')], ['magic', t('Волшебный', 'Magic')],
      ['rare', t('Редкий', 'Rare')], ['map_boss', t('Босс карты', 'Map boss')]]);
    mode.value = previous?.querySelector('select')?.value || 'rare';
    const targets = Object.assign(el('textarea', 'json-box'), {rows: 3, spellcheck: false, maxLength: 32768,
      value: previous?.querySelector('textarea')?.value ?? 'Metadata/Items/Currency/CurrencyRerollRare 60\nMetadata/Items/Currency/CurrencyModValues 40'});
    const run = button(t('Рассчитать', 'Calculate'), 'btn primary');
    const status = el('output', 'sim-help'), output = el('div', 'sim-table-card');
    const controls = el('div', 'sim-form',
      el('p', 'sim-help', t('Учитываются сохранённые веса и усиления тиров. Укажите ID и долю через пробел, по одной валюте в строке. Сумма долей может быть любой.',
        'Uses saved weights and tier boosts. Enter one currency ID and share per line, separated by a space. Shares need not total 100.')),
      el('div', 'sim-fields', field(t('Уровень области', 'Area level'), level), field(t('Лига', 'League'), league),
        field(t('Монстр', 'Monster'), mode), Object.assign(field(t('Валюты и доли', 'Currencies and shares'), targets), {className: 'sim-wide'})),
      el('div', 'sim-toolbar', run, status), output);
    panel.append(controls);
    host.replaceChildren(panel);
    let seq = 0;
    controls.oninput = () => { seq++; output.replaceChildren(); status.textContent = ''; };
    run.onclick = async () => {
      controls.oninput();
      if (![level, league].every(n => n.reportValidity())) return;
      const shares = targets.value.trim().split(/\r?\n/).filter(line => line.trim()).map(line => {
        const [id, value, extra] = line.trim().split(/\s+/);
        return {id, share: extra || !/^\d+(?:[.,]\d+)?$/.test(value) ? NaN : Number(value.replace(',', '.'))};
      });
      if (!shares.length || shares.length > 128 || !shares.every(s => Number.isFinite(s.share))
          || new Set(shares.map(s => s.id)).size !== shares.length) {
        status.textContent = t('Укажите 1–128 разных ID и неотрицательные доли.', 'Enter 1–128 distinct IDs and non-negative shares.');
        return;
      }
      const request = ++seq;
      run.disabled = true;
      status.textContent = t('Расчёт…', 'Calculating…');
      const signal = window.bsView('lootgenerator');
      const result = await post('shares', {level: Number(level.value), league: league.value.trim(), mode: mode.value, shares}, signal);
      run.disabled = false;
      if (!output.isConnected || request !== seq) return;
      if (signal.aborted) { status.textContent = ''; return; }
      if (!result.ok) { status.textContent = error(result, t); return; }
      const {weight, requested, rows, inactive, hardMode, tierPicks} = result.data;
      status.textContent = (hardMode ? 'HardMode' : t('Обычный режим', 'Default mode'))
        + ' · W = ' + fmt(weight) + ' · S = ' + fmt(requested)
        + (requested === 0 ? t(' · без изменений', ' · unchanged') : '');
      if (rows.length) {
        const headers = [t('Валюта', 'Currency'), t('Вес до', 'Before'), t('Вес после', 'After'), t('Доля в группе', 'Group share'), t('Множитель', 'Factor')];
        const table = el('table', 'sim-table', el('thead', '', el('tr', '', ...headers.map(x => el('th', '', x)))));
        const body = el('tbody', '');
        for (const r of rows) body.append(el('tr', 'sim-row',
          el('td', '', el('div', 'sim-toolbar', window.bsSprites.frame(r.iconArt || '', {kind: 'currency', size: 22}), r.name || r.id)),
          el('td', '', fmt(r.before)), el('td', '', fmt(r.after)), el('td', '', fmt(100 * (r.after / weight)) + '%'), el('td', '', '×' + fmt(r.factor))));
        table.append(body);
        output.append(el('div', 'sim-scroll', table));
      }
      for (const id of inactive) output.append(el('p', 'sim-help', t('Неактивный ID · ', 'Inactive ID · '), el('bdi', '', id)));
      output.append(el('p', 'sim-help', t('Сила TierPicks для валюты ', 'Currency TierPicks strength ') + fmt(tierPicks)
        + t(' · применяется отдельно после расчёта весов.', ' · applied separately after weighting.')));
    };
  };
})();
