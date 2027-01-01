// The three editors share an endpoint and version, but only post their own fields.
window.bsTargeted = (() => {
  'use strict';
  const api = '/api/admin/targeted-drops';
  const { node, button } = window.bsUI;
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  const panels = {
    blight: { view: 'loot', title: ['Сундуки Скверны и Rotting Legion', 'Blight chests and Rotting Legion'],
      keys: ['blightEnabled', 'blightMultipliers', 'rottingEnabled', 'rottingChancePct'] },
    bosses: { view: 'loot', title: ['Раритетные награды боссов', 'Legacy Boss Drops'],
      keys: ['bossesEnabled', 'bossChances'] },
    shipping: { view: 'leagues', title: ['Поставки поселенцев', 'Settlers Shipping'],
      keys: ['shippingEnabled', 'allianceChancePct', 'taleChancePct', 'masterworkChancePct'] }
  };
  const errors = {
    stale: ['Настройки изменились. Черновик сохранён в форме. Сверьте изменения и перечитайте настройки.',
      'Settings changed. Your draft is still in the form. Review your changes and reload.'],
    invalid: ['Проверьте диапазон и точность чисел.', 'Check the range and precision of the numbers.'],
    section: ['Неизвестный раздел правил.', 'Unknown rule section.'],
    save_failed: ['Не удалось записать правила. Повторите попытку.', 'Could not save the rules. Try again.'],
    unavailable: ['Не удалось прочитать правила. Повторите попытку.', 'Could not load the rules. Try again.']
  };
  const reasons = {
    native: ['Штатная награда', 'Native reward'],
    unavailable: ['Предмет недоступен', 'Item unavailable'],
    context: ['Источник не подтверждён', 'Unverified source']
  };
  const same = (a, b) => JSON.stringify(a) === JSON.stringify(b);
  const dirty = p => !!p.config && !same(p.config, p.saved);
  const invalid = v => v && typeof v === 'object' ? Object.values(v).some(invalid) :
    typeof v === 'number' && !Number.isFinite(v);
  const hint = (...texts) => node('p', 'ir-hint', tr(...texts));
  const ref = pct => tr('Ориентир ', 'Reference ') + pct.toLocaleString(lang, {maximumFractionDigits: 8}) + '%';
  const icon = art => window.bsSprites.frame(art, {kind: 'unique', size: 30});
  let saving = false;

  function refresh(p) {
    const host = p.host;
    if (!host?.isConnected) return;
    const badge = host.querySelector('.ir-state');
    if (p.config) {
      const c = p.config;
      const enabled = c.blightEnabled || c.rottingEnabled || c.bossesEnabled || c.shippingEnabled;
      badge.textContent = (dirty(p) ? '• ' : '') + (enabled ? tr('Вкл.', 'On') : tr('Выкл.', 'Off'));
      badge.classList.toggle('is-on', !!enabled);
    }
    const status = host.querySelector('.ir-message');
    if (!status) return;
    status.classList.toggle('ir-error', !!p.error);
    status.textContent = p.error ? tr(...(errors[p.error] || errors.unavailable)) :
      p.loading ? tr('Загрузка…', 'Loading…') : p.saving ? tr('Сохранение…', 'Saving…') :
      dirty(p) ? tr('Не сохранено', 'Unsaved') : '';
    host.querySelector('[data-td-save]').disabled = !dirty(p) || saving || p.loading;
    host.querySelector('[data-td-reload]').disabled = saving || p.loading;
    host.querySelector('fieldset').disabled = !!(p.saving || p.loading);
  }

  function changed(p) {
    if (p.error !== 'stale') p.error = '';
    refresh(p);
    studioNav.refresh(p.view);
  }

  function toggle(p, key, ru, en) {
    const el = Object.assign(node('input', 'bs-toggle'), {type: 'checkbox', checked: p.config[key]});
    el.dataset.tdKey = key;
    el.onchange = () => { p.config[key] = el.checked; changed(p); };
    return node('label', 'chk-label', el, tr(ru, en));
  }

  function value(p, target, key, label, mode = 'chance') {
    const inherit = mode === 'inherit', sparse = mode === 'boss';
    const field = Object.assign(node('input'), {
      type: 'number', min: 0, max: inherit ? 20 : 100, step: inherit ? 0.001 : 'any',
      required: !inherit, placeholder: inherit ? tr('Общий', 'Inherit') : '',
      value: target[key] ?? (sparse ? 0 : '')
    });
    field.dataset.tdKey = key;
    const unit = inherit ? '×' : '%';
    field.setAttribute('aria-label', label + ' ' + unit);
    field.oninput = () => {
      if (!field.validity.valid) target[key] = NaN;
      else if ((inherit && !field.value) || (sparse && field.valueAsNumber === 0)) delete target[key];
      else target[key] = field.valueAsNumber;
      changed(p);
    };
    return node('label', 'td-value', field, unit);
  }

  function reward(p, name, key, pct) {
    return node('div', 'td-row', icon(p.catalog.art[key]),
      node('div', 'td-name', node('strong', '', name), node('small', '', ref(pct))),
      value(p, p.config, key + 'ChancePct', name));
  }

  function list(p, rows, ru, en) {
    const search = Object.assign(node('input'), {type: 'search', placeholder: tr(ru, en), value: p.query || ''});
    search.setAttribute('aria-label', search.placeholder);
    const count = node('span', 'ir-stat');
    const empty = hint('Совпадений нет.', 'No matches.');
    const grid = node('div', 'td-list', ...rows, empty);
    search.oninput = () => {
      p.query = search.value;
      const query = p.query.trim().toLowerCase();
      let n = 0;
      for (const row of rows) {
        row.hidden = !row.textContent.toLowerCase().includes(query);
        if (!row.hidden) n++;
      }
      empty.hidden = n > 0;
      count.textContent = n + ' / ' + rows.length;
      grid.scrollTop = 0;
    };
    search.oninput();
    return node('div', 'td-catalog', node('div', 'td-search', search, count), grid);
  }

  function blight(p, body) {
    body.append(toggle(p, 'blightEnabled', 'Индивидуальные множители Скверны', 'Per-chest Blight multipliers'),
      hint('Оставьте поле пустым для общего множителя сундуков лиг. Значение от 0 до 20 заменяет его. Ноль отключает награду.',
        'Leave a field blank to inherit the league chest multiplier. Values from 0 to 20 replace it. Zero disables the reward.'),
      list(p, p.catalog.chests.map(chest => {
        const title = tr(chest.ru, chest.en);
        return node('div', 'td-row td-chest', node('div', 'td-name', node('strong', '', title),
          node('small', '', chest.suffix)), value(p, p.config.blightMultipliers, chest.suffix, title, 'inherit'));
      }), 'Найти тип сундука или ID', 'Search chest type or ID'),
      toggle(p, 'rottingEnabled', 'Дополнительный шанс Rotting Legion', 'Additional Rotting Legion chance'),
      hint('Одна попытка на непустой сундук после всех повторов на заражённых и разорённых Скверной картах. Уже выданный предмет не дублируется.',
        'One attempt per non-empty chest after all repeats on Blighted and Blight-ravaged Maps. Existing rewards are not duplicated.'),
      reward(p, 'Rotting Legion', 'rotting', 0.42));
  }

  function bosses(p, body) {
    const supported = p.catalog.bosses.filter(b => b.supported).length;
    body.append(toggle(p, 'bossesEnabled', 'Дополнительные награды боссов', 'Additional boss rewards'),
      hint('Подтверждено пар для дополнительного броска — ' + supported + '. Шансы независимы от гарантий и счётчиков неудач.',
        supported + ' pairs support an extra roll. Chances are independent of guarantees and pity counters.'),
      list(p, p.catalog.bosses.map(b => {
        const source = b.varietyId.split('/').pop();
        const status = b.supported ? ref(b.referencePct) : tr(...(reasons[b.status] || reasons.unavailable));
        return node('div', 'td-row', icon(b.art),
          node('div', 'td-name', node('strong', '', b.unique), node('small', '', [source, b.area, status].filter(Boolean).join(' · '))),
          b.supported ? value(p, p.config.bossChances, b.key, source + ' · ' + b.unique, 'boss') : node('span', 'ir-stat', '—'));
      }), 'Босс, уникальный предмет или область', 'Boss, unique item or area'));
  }

  function shipping(p, body) {
    body.append(toggle(p, 'shippingEnabled', 'Дополнительные уникальные предметы за поставки', 'Additional shipping uniques'),
      hint('NgakanuIsland, TeOnui, MotiAro · уровень игрока от 20 и выполненная квота.',
        'NgakanuIsland, TeOnui, MotiAro · player level 20 or higher and quota met.'),
      reward(p, 'Honoured Alliance', 'alliance', 0.315), reward(p, "Warrior's Tale", 'tale', 0.0109),
      hint('Kalguuran · уровень игрока от 53, квота не требуется.',
        'Kalguuran · player level 53 or higher, no quota required.'),
      reward(p, "Serle's Masterwork", 'masterwork', 0.315));
  }

  function draw(p) {
    const host = p.host;
    if (!host?.isConnected) return;
    const summary = node('h3', '', tr(...p.title), node('span', 'ir-state'));
    summary.tabIndex = -1;
    host.replaceChildren(summary);
    const body = node('fieldset', 'ir-fields');
    if (p.config) {
      if (p.catalog.external) body.append(node('p', 'ir-error', tr(
        'Загружен legacydrops. Дополнительные шансы приостановлены. Множители сундуков продолжают действовать.',
        'legacydrops is loaded. Extra chances are paused. Chest multipliers still apply.')));
      ({blight, bosses, shipping})[p.section](p, body);
    }
    const status = node('span', 'ir-message');
    status.setAttribute('role', 'status');
    const submit = button(tr('Сохранить правила', 'Save rules'), 'btn primary', () => save(p));
    submit.dataset.tdSave = p.section;
    const reload = button(tr('Перечитать', 'Reload'), 'btn', async () => {
      if (!dirty(p) || await bsConfirm(tr('Заменить черновик раздела сохранёнными значениями?', 'Replace this draft with saved settings?'))) load(p);
    });
    reload.dataset.tdReload = p.section;
    host.append(node('div', 'ir-body', body, node('div', 'ir-actions', submit, reload, status)));
    refresh(p);
  }

  function accept(p, data) {
    p.catalog = data;
    p.saved = Object.fromEntries(p.keys.map(k => [k, data.config[k]]));
    p.config = structuredClone(p.saved);
    p.version = data.version;
    p.error = '';
    draw(p);
    studioNav.refresh(p.view);
  }

  async function load(p) {
    if (p.saving || p.loading && !p.loading.signal.aborted) return;
    p.error = '';
    const signal = studioSignal, token = p.loading = {signal};
    refresh(p);
    const response = await apiRequest(api, {cache: 'no-store', signal, silentError: true});
    if (p.loading !== token) return;
    p.loading = null;
    if (!signal.aborted && response.ok) accept(p, response.data);
    else {
      p.error = 'unavailable';
      refresh(p);
    }
  }

  async function save(p) {
    if (saving || p.loading || !dirty(p)) return;
    if (invalid(p.config)) {
      p.error = 'invalid';
      refresh(p);
      bsToast(tr(...errors.invalid), 'err');
      return;
    }
    saving = p.saving = true;
    for (const other of Object.values(panels)) refresh(other);
    const result = await apiRequest(api, {method: 'POST', silentError: true,
      headers: {'Content-Type': 'application/json', 'X-BS-Targeted-Drops': '1'},
      body: JSON.stringify({section: p.section, config: p.config, version: p.version})});
    saving = p.saving = false;
    if (result.ok) {
      // Advance sibling drafts only if the server still has their original values.
      for (const other of Object.values(panels)) {
        if (other !== p && other.saved && other.keys.every(k => same(result.data.config[k], other.saved[k])))
          other.version = result.data.version;
      }
      accept(p, result.data);
      bsToast(tr('Правила сохранены', 'Rules saved'), 'ok');
    } else {
      p.error = result.status === 409 ? 'stale' : result.code || 'save_failed';
      bsToast(tr(...(errors[p.error] || errors.save_failed)), 'err');
    }
    for (const other of Object.values(panels)) refresh(other);
  }

  function attach(host) {
    const section = host.dataset.targeted, p = panels[section];
    Object.assign(p, {host, section});
    host.oninput = host.onchange = event => event.stopPropagation();
    draw(p);
  }

  return {
    mount() { document.querySelectorAll('[data-targeted]').forEach(attach); },
    shipping(body) {
      const host = node('div', 'ir-sheet');
      host.id = 'bsDropShipping';
      host.dataset.targeted = 'shipping';
      const encounters = node('div');
      body.append(host, encounters);
      attach(host);
      if (!dirty(panels.shipping)) load(panels.shipping);
      return encounters;
    },
    focus(id) {
      const host = document.getElementById(id);
      if (!host) return;
      host.querySelector('h3').focus({preventScroll: true});
      highlightTargetElement(host);
    },
    activate() {
      for (const p of Object.values(panels)) if (p.host?.getClientRects().length && !dirty(p)) load(p);
    },
    drafts(view) {
      return Object.values(panels).filter(p => p.view === view && dirty(p)).map(p => ({
        get dirty() { return dirty(p); },
        get saving() { return saving; },
        save: () => save(p),
        discard() { if (!saving) accept(p, p.catalog); },
        snapshot: () => ({domain: tr(...p.title), before: p.saved, after: p.config})
      }));
    }
  };
})();
