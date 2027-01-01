// Shares the Exciting draft, validation, row resets and save operation.
const excDropRules = (() => {
  'use strict';
  const chance = (key, ru, en) => ({ key, label: [ru, en], base: 0, min: 0, max: 100, unit: '%', step: 'any' });
  const rules = [
    {
      group: 'AscendantJewels', art: 'Jewels/basicstr', kind: 'item',
      title: ['Самоцветы Восхождения', 'Ascendant Jewels'],
      hint: [
        'Магические и редкие самоцветы могут давать значимые умения Восхождения без развилок. Подходят только багровые, изумрудные и кобальтовые.',
        'Only magic and rare Crimson, Viridian and Cobalt Jewels can grant Ascendancy notables without choice branches.'
      ],
      fields: [
        chance('chancePct', 'Шанс на самоцвет', 'Chance per jewel'),
        { key: 'maxNodes', label: ['Максимум узлов', 'Node cap'], base: 1, min: 1, max: 3 }
      ]
    },
    {
      group: 'EmpoweredGems', art: 'Gems/Support/Empower', kind: 'gem',
      title: ['Усиленные камни', 'Empowered Gems'],
      hint: [
        'Камень получает либо +1 сверх максимального уровня, либо качество выше 20%. Укажите 0 для отключения бонуса уровня и 20% для отключения бонуса качества.',
        'A gem gets either +1 above its normal level cap or quality above 20%. Set the level bonus to 0 or quality cap to 20% to disable that effect.'
      ],
      fields: [
        chance('chancePct', 'Шанс на камень умения', 'Chance per skill gem'),
        { key: 'maxOverLevel', label: ['Уровней сверх предела', 'Levels above cap'], base: 1, min: 0, max: 1 },
        { key: 'maxQuality', label: ['Предел качества', 'Quality cap'], base: 23, min: 20, max: 30, unit: '%' }
      ]
    },
    {
      group: 'Jackpot', art: 'Currency/CurrencyUpgradeRandomly', kind: 'currency',
      title: ['Джекпот', 'Jackpot'],
      hint: [
        'Сначала проверяется шанс на четыре свойства, затем на три и два. Если среди включённых ниже и в «Особых свойствах» мало совместимых эффектов, джекпот не сработает.',
        'Chances are checked from four effects down to two. No jackpot if there are too few distinct compatible effects enabled below or under Special Mods.'
      ],
      fields: [
        chance('fourPct', 'Четыре свойства', 'Four effects'),
        chance('threePct', 'Три свойства', 'Three effects'),
        chance('twoPct', 'Два свойства', 'Two effects')
      ]
    },
    {
      group: 'Symbiotic', art: 'Rings/Ring1', kind: 'item',
      title: ['Парные редкие предметы', 'Symbiotic Rare Pairs'],
      hint: [
        'Наденьте обе вещи в той же лиге и на том же аккаунте. Бонус +30 к максимуму здоровья не суммируется и пропадает при изменении свойств или заметки.',
        'Both items drop together. Equip the original pair on the same account and league for +30 maximum life. This bonus does not stack. Editing modifiers or notes disables it.'
      ],
      fields: [
        chance('bossChancePct', 'Шанс с босса', 'Boss chance'),
        chance('strongboxChancePct', 'Шанс из ларца', 'Strongbox chance')
      ]
    }
  ];
  const select = labels => labels[lang === 'en' ? 1 : 0];
  const lower = key => key[0].toLowerCase() + key.slice(1);

  function mount() {
    const el = window.bsUI.node;
    for (const rule of rules) {
      rule.card = $('exc' + rule.group);
      rule.titleNode = el('h3');
      rule.titleNode.id = rule.card.id + 'Title';
      rule.hintNode = el('div', 'loot-rule-hint');
      rule.toggle = el('input', 'bs-toggle');
      rule.toggle.type = 'checkbox';
      rule.toggle.id = rule.card.id + 'Enabled';
      rule.toggle.setAttribute('aria-labelledby', rule.titleNode.id);
      rule.toggle.addEventListener('change', sync);
      rule.toggleLabel = el('span');
      const body = el('div', 'loot-param-list exc-card-body');
      rule.card.append(
        el('div', 'loot-card-heading',
          el('div', 'loot-card-head-main',
            window.bsSprites.frame('Art/2DItems/' + rule.art, { kind: rule.kind, size: 32 }), rule.titleNode),
          el('label', 'chk-label loot-hdr-toggle', rule.toggle, rule.toggleLabel)),
        rule.hintNode, body);
      for (const field of rule.fields) {
        const id = rule.card.id + field.key[0].toUpperCase() + field.key.slice(1);
        field.input = Object.assign(el('input', 'input-sm exc-num-wide'), {
          type: 'number', id, value: field.base, min: field.min, max: field.max, step: field.step || 1, required: true
        });
        field.labelNode = el('label', 'loot-param-lbl');
        field.labelNode.htmlFor = id;
        const base = el('span', 'loot-param-base');
        base.dataset.ebase = id;
        const reset = el('button', 'btn sm loot-row-reset', '↺');
        reset.type = 'button';
        reset.hidden = true;
        reset.dataset.ereset = id;
        EXC_STATIC_DEFAULTS[id] = { def: field.base, unit: field.unit || '' };
        const row = el('div', 'exc-param-row', field.labelNode, el('div', 'exc-param-ctrl exc-ctrl-noslider',
          field.input, el('span', 'loot-param-unit', field.unit || ''), base, reset));
        row.dataset.excRow = id;
        body.append(row);
      }
    }
    sync();
  }

  function translate() {
    $('excDropConflict').textContent = select([
      'Загружен мод excitingitems. Balance Studio приостанавливает эти четыре правила, чтобы избежать повторной выдачи.',
      'The excitingitems mod is loaded. Balance Studio has paused these four rules to prevent duplicate drops.'
    ]);
    for (const rule of rules) {
      rule.titleNode.textContent = select(rule.title);
      rule.hintNode.textContent = select(rule.hint);
      rule.toggleLabel.textContent = select(['Включить', 'Enable']);
      for (const field of rule.fields) {
        field.labelNode.textContent = select(field.label);
        field.input.dataset.stat = select(rule.title) + ' · ' + select(field.label);
        field.input.title = field.min + ' … ' + field.max + (field.unit || '');
      }
    }
  }

  function sync() {
    for (const rule of rules) {
      if (!rule.toggle.checked) {
        for (const field of rule.fields) {
          if (!field.input.validity.valid) field.input.value = excitingConfig?.[lower(rule.group)]?.[field.key] ?? field.base;
        }
      }
      setExcCardEnabled(rule.card, rule.toggle);
    }
  }

  function fill(config) {
    for (const rule of rules) {
      const saved = config[lower(rule.group)];
      rule.toggle.checked = !!saved?.enabled;
      for (const field of rule.fields) field.input.value = saved?.[field.key] ?? field.base;
    }
  }

  function collect() {
    const result = {};
    for (const rule of rules) {
      const values = { enabled: rule.toggle.checked };
      for (const field of rule.fields) values[field.key] = field.input.valueAsNumber;
      result[lower(rule.group)] = values;
    }
    return result;
  }

  function focus(group, key) {
    const rule = rules.find(r => r.group === group);
    if (!rule) return false;
    const field = key && rule.fields.find(f => f.key === lower(key));
    (rule.toggle.checked && field ? field.input : rule.toggle).focus({ preventScroll: true });
    highlightTargetElement(rule.card);
    return true;
  }

  return { mount, translate, sync, fill, collect, focus, conflict: external => { $('excDropConflict').hidden = !external; } };
})();
