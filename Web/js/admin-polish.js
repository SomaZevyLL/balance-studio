// Private editors on existing pages. Each POST is restricted to one card's fields.
window.bsPolish = (() => {
  'use strict';
  const { node, button } = window.bsUI;
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  const rarity = { min: 0, max: 5, step: 'any', base: 0 };
  const bias = { min: -100, max: 100, base: 0 };
  const weight = { min: 0, max: 1000000, base: 0 };
  const cooldown = { min: 0, max: 5, step: 'any', base: 1 };
  const shipment = { min: 0, max: 10, step: 'any', base: 1 };
  const panels = {
    bsRarity: {
      view: 'loot', art: 'Art/2DItems/Currency/CurrencyUpgradeToRare',
      title: ['Редкость 3.30 · влияние на тиры', '3.30 rarity · tier selection'],
      hint: [
        'Коэффициент выше 0 заменяет прежнее правило редкости для своей категории. При 0 остаётся прежнее правило. Влияет и снижение редкости. Например, при +50% редкости и коэффициенте 2 число попыток выбора тира удваивается.',
        'A positive factor replaces the previous rarity rule for that category. Zero keeps that rule. Reduced rarity counts too. For example, +50% rarity with a factor of 2 doubles the number of tier picks.'
      ],
      fields: [
        { key: 'rarityEnabled', id: 'bsRarityEnabled', label: ['Включить влияние редкости', 'Enable rarity scaling'] },
        { ...rarity, key: 'currencyEffect', id: 'bsCurrencyEffect', label: ['Валюта', 'Currency'] },
        { ...rarity, key: 'divinationCardsEffect', id: 'bsDivinationCardsEffect', label: ['Гадальные карты', 'Divination cards'] },
        { ...rarity, key: 'uniquesEffect', id: 'bsUniquesEffect', label: ['Уникальные предметы', 'Unique items'] }
      ]
    },
    bsRollBias: {
      view: 'exciting', art: 'Art/2DItems/Currency/CurrencyModValues',
      title: ['Смещение значений свойств', 'Roll bias'],
      hint: [
        'Положительное значение повышает шанс лучшего результата, отрицательное — худшего. Ноль сохраняет обычный бросок. На выбранных источниках приоритет у идеальных бросков. Выбор варианта, например номера Вневременного самоцвета или кольца Нити надежды, не меняется.',
        'Positive values favor better rolls, negative values favor worse rolls. Zero keeps the ordinary roll. Perfect Rolls takes priority for selected sources. Choices such as Timeless Jewel seeds and Thread of Hope rings stay unchanged.'
      ],
      fields: [
        { ...bias, key: 'uniqueModifierBiasPct', id: 'bsUniqueModifierBiasPct', label: ['Свойства уников, %', 'Unique modifiers, %'] },
        { ...bias, key: 'baseDefenceBiasPct', id: 'bsBaseDefenceBiasPct', label: ['Базовая защита, %', 'Base defences, %'] }
      ]
    },
    bsShipping: {
      view: 'leagues', art: window.bsSprites.leagueArt('settlers'),
      title: ['Кингсмарш · множители наград за поставки', 'Kingsmarch · shipping rewards'],
      hint: [
        '1× сохраняет обычную награду. Дробный остаток задаёт шанс ещё одной единицы. Например, 1,5× для одного предмета даёт 50% шанс второго. Защищённые особые уникальные предметы сохраняются без изменений.',
        '1× keeps the usual reward. The fractional remainder is the chance for one more unit. For example, 1.5× for one item gives a 50% chance of a second. Protected special uniques stay unchanged.'
      ],
      fields: [
        { key: 'shippingEnabled', id: 'bsShippingEnabled', label: ['Включить множители', 'Enable multipliers'] },
        { ...shipment, key: 'shippingCurrency', id: 'bsShippingCurrency', label: ['Валюта, ×', 'Currency, ×'] },
        { ...shipment, key: 'shippingTattoos', id: 'bsShippingTattoos', label: ['Татуировки, ×', 'Tattoos, ×'] },
        { ...shipment, key: 'shippingEquipment', id: 'bsShippingEquipment', label: ['Снаряжение, ×', 'Equipment, ×'] },
        { ...shipment, key: 'shippingUniques', id: 'bsShippingUniques', label: ['Уники, ×', 'Uniques, ×'] }
      ]
    },
    bsVoices: {
      view: 'uniques', art: window.bsSprites.leagueArt('delirium'),
      title: ['Голоса · веса малых пассивных умений', 'Voices · small passive weights'],
      hint: [
        'Укажите относительный вес каждого варианта. Все нули сохраняют обычные шансы. Если задан хотя бы один вес, варианты с нулём исключаются.',
        'Set the relative weight of each variant. All zeros keep the default odds. With at least one positive weight, zero-weight variants are excluded.'
      ],
      fields: [
        { ...weight, key: 'voices1', id: 'bsVoices1', label: ['1 умение', '1 passive'] },
        { ...weight, key: 'voices3', id: 'bsVoices3', label: ['3 умения', '3 passives'] },
        { ...weight, key: 'voices5', id: 'bsVoices5', label: ['5 умений', '5 passives'] },
        { ...weight, key: 'voices7', id: 'bsVoices7', label: ['7 умений', '7 passives'] }
      ]
    },
    bsCooldowns: {
      view: 'v1411', art: 'Art/2DItems/Gems/Support/CastOnCrit',
      title: ['Перезарядка триггеров и возмездия', 'Trigger and retaliation cooldowns'],
      hint: [
        '1× сохраняет обычное время. При 0× у триггера остаётся 1 мс, у CwC — минимум 10 мс. Собственная перезарядка умения сохраняется. Возмездие требует выполнения условия. Подсказки камней могут показывать исходные значения.',
        '1× keeps the usual delay. At 0×, triggers retain 1 ms and CwC has a 10 ms minimum. A skill’s own cooldown still applies. Retaliation still requires its activation condition. Gem tooltips may show original values.'
      ],
      fields: [
        { key: 'cooldownsEnabled', id: 'bsCooldownsEnabled', label: ['Включить множители времени', 'Enable time multipliers'] },
        { ...cooldown, key: 'castOnCriticalStrike', id: 'bsCastOnCriticalStrike', label: ['При критическом ударе (CoC), ×', 'Cast on Critical Strike, ×'] },
        { ...cooldown, key: 'castOnMeleeKill', id: 'bsCastOnMeleeKill', label: ['При убийстве в ближнем бою, ×', 'Cast on Melee Kill, ×'] },
        { ...cooldown, key: 'castWhenDamageTaken', id: 'bsCastWhenDamageTaken', label: ['При получении урона (CWDT), ×', 'Cast when Damage Taken, ×'] },
        { ...cooldown, key: 'castWhenStunned', id: 'bsCastWhenStunned', label: ['При оглушении, ×', 'Cast when Stunned, ×'] },
        { ...cooldown, key: 'castOnWardBreak', id: 'bsCastOnWardBreak', label: ['При разрушении оберега, ×', 'Cast on Ward Break, ×'] },
        { ...cooldown, key: 'spellslinger', id: 'bsSpellslinger', label: ['Пращник чар, ×', 'Spellslinger, ×'] },
        { ...cooldown, key: 'markOnHit', id: 'bsMarkOnHit', label: ['Метка при попадании, ×', 'Mark on Hit, ×'] },
        { ...cooldown, key: 'manaforgedArrows', id: 'bsManaforgedArrows', label: ['Выкованные маной стрелы, ×', 'Manaforged Arrows, ×'] },
        { ...cooldown, key: 'intuitiveLink', id: 'bsIntuitiveLink', label: ['Интуитивная связь, ×', 'Intuitive Link, ×'] },
        { ...cooldown, key: 'autoexertion', id: 'bsAutoexertion', label: ['Автоматическое усиление, ×', 'Autoexertion, ×'] },
        { ...cooldown, key: 'snipe', id: 'bsSnipe', label: ['Прицельный выстрел, ×', 'Snipe, ×'] },
        { ...cooldown, key: 'itemTriggers', id: 'bsItemTriggers', label: ['Триггеры предметов, ×', 'Item triggers, ×'] },
        { ...cooldown, key: 'cwcMultiplier', id: 'bsCwcMultiplier', label: ['Интервал при поддержании (CwC), ×', 'Cast while Channelling interval, ×'] },
        { ...cooldown, key: 'retaliationMultiplier', id: 'bsRetaliationMultiplier', label: ['Возмездие, ×', 'Retaliation, ×'] }
      ]
    },
    bsCombatSandbox: {
      view: 'v1411', art: 'Art/2DItems/Gems/Fireball',
      title: ['Цепное распространение и снаряды', 'Chain proliferation and projectiles'],
      hint: [
        'Распространённые состояния могут передаваться дальше. Разные снаряды одного выстрела могут поразить одну цель. Возвращающийся Огненный шар дополнительно взрывается в точке разворота. Настройки снарядов могут затронуть монстров и наёмников.',
        'Proliferated ailments can spread again. Shotgunning allows multiple projectiles from one cast to hit the same target. Returning Fireballs gain an extra explosion at the turnaround point. Projectile changes may also affect monsters and mercenaries.'
      ],
      fields: [
        { key: 'chainIgnites', id: 'bsChainIgnites', label: ['Цепное распространение поджога', 'Chain ignites'] },
        { key: 'chainElementalAilments', id: 'bsChainElementalAilments', label: ['Цепное охлаждение, заморозка и шок', 'Chain chill, freeze and shock'] },
        { key: 'shotgunning', id: 'bsShotgunning', label: ['Множественные попадания снарядов', 'Shotgunning'] },
        { key: 'fireballReturnExplosion', id: 'bsFireballReturnExplosion', label: ['Огненный шар · взрыв при развороте', 'Fireball return explosion'] }
      ]
    },
    bsRestored: {
      view: 'v1411', art: window.bsSprites.classArt({ ascendancyName: 'Trickster' }),
      title: ['Возврат прежних свойств', 'Restore previous effects'],
      hint: [
        'Для изменений пассивных умений заново войдите в область. Для изменений Стража призовите его снова. Настройка кольца разрешает прежнее свойство поджога при создании новых вариантов.',
        'Re-enter the area for passive changes. Summon the Sentinel again to update its effects. The ring option allows the retired ignite modifier on newly generated variants.'
      ],
      fields: [
        { key: 'sentinelOfRadiance', id: 'bsSentinelOfRadiance', label: ['Страж сияния · радиус и горение', 'Sentinel of Radiance · radius and burn'] },
        { key: 'golemBuffEffect', id: 'bsGolemBuffEffect', label: ['Эффект усилений големов', 'Golem buff effect'] },
        { key: 'trickster', id: 'bsTrickster', label: ['Пассивные умения Плута', 'Trickster passives'] },
        { key: 'doubleFoulbornBereksRespite', id: 'bsDoubleFoulbornBereksRespite', label: ['Передышка Берека · два свойства Foulborn', 'Double-Foulborn Berek’s Respite'] }
      ]
    },
    bsOrbEffects: {
      view: 'cosmetics', art: 'Art/2DItems/Currency/CurrencyRerollSocketColours',
      title: ['Эффекты зарядов в виде валютных сфер', 'Currency Orb Charge Effects'],
      hint: [
        'Открывает 14 вариантов сфер в этом косметическом эффекте, даже если игрок ещё не использовал такую валюту. Валюта не расходуется.',
        'Unlocks 14 orb variants in this cosmetic effect even before the account uses that currency. No currency is consumed.'
      ],
      fields: [
        { key: 'unlockCurrencyOrbEffects', id: 'bsUnlockCurrencyOrbEffects', label: ['Открыть все варианты сфер', 'Unlock all orb variants'] }
      ]
    }
  };

  const status = {
    loading: ['Загрузка настроек…', 'Loading settings…'],
    saving: ['Сохранение…', 'Saving…'],
    loadError: ['Не удалось загрузить настройки.', 'Could not load settings.'],
    saveError: ['Не удалось сохранить настройки. Черновик сохранён.', 'Save failed. Your draft is still available.'],
    conflict: ['Настройки изменились. Обновите данные перед сохранением.', 'Settings changed. Reload before saving.'],
    invalid: ['Проверьте диапазоны значений.', 'Check value ranges.'],
    dirty: ['Есть несохранённые изменения', 'Unsaved changes'],
    saved: ['Настройки сохранены', 'Settings saved']
  };
  const api = '/api/polish';
  const changed = p => p.saved && p.fields.some(f => p.saved[f.key] !== p.draft[f.key]);
  const reading = p => p.signal && !p.signal.aborted;
  const extract = (p, data) => Object.fromEntries(p.fields.map(({ key, base }) =>
    [key, data[key] ?? base ?? false]));

  function refresh(p) {
    const busy = reading(p) || p.saving;
    const dirty = changed(p);
    p.group.disabled = !!busy || !p.saved;
    p.submit.disabled = !!busy || !dirty;
    p.reload.disabled = !!busy;
    p.host.classList.toggle('is-modified', !!dirty);
    const state = p.saving ? 'saving' : reading(p) ? 'loading' : p.error || (dirty ? 'dirty' : 'saved');
    p.notice.textContent = tr(...status[state]);
    p.notice.classList.toggle('ir-error', !!p.error && !busy);
    if (p.host.id === 'bsVoices' && p.draft) {
      const weights = Object.values(p.draft), total = weights.reduce((a, b) => a + b, 0);
      if (total > 0 && !p.group.querySelector('input:invalid')) {
        const format = new Intl.NumberFormat(lang, { style: 'percent', maximumFractionDigits: 2 });
        p.notice.textContent += ' · ' + weights.map((w, i) => (2 * i + 1) + ' — ' + format.format(w / total)).join(' / ');
      }
    }
    studioNav.refresh(p.view);
  }

  function draw(p) {
    adminOptions.draw(p.host, [p], p.draft || {});
    p.group = p.host.querySelector('fieldset');
    p.submit = button(tr('Сохранить', 'Save'), 'btn sm primary', () => save(p));
    p.submit.dataset.polishSave = p.host.id;
    p.reload = button(tr('Обновить', 'Reload'), 'btn sm', async () => {
      if (!changed(p) || await bsConfirm(tr('Заменить черновик этой карточки?', 'Replace this card’s draft?')))
        load([p], studioSignal);
    });
    p.notice = node('span', 'muted');
    p.notice.setAttribute('role', 'status');
    p.host.append(node('div', 'ir-actions', p.submit, p.reload, p.notice));
    p.host.oninput = p.host.onchange = e => {
      e.stopPropagation();
      if (!p.saved || reading(p) || p.saving) return;
      p.draft = adminOptions.read([p]);
      p.error = '';
      refresh(p);
    };
    refresh(p);
  }

  function accept(p, data) {
    p.saved = extract(p, data);
    p.draft = { ...p.saved };
    p.error = '';
    draw(p);
  }

  // One read for the three combat cards. An expired view cannot overwrite a newer read.
  async function load(cards, signal) {
    if (!cards.length || signal.aborted) return;
    for (const p of cards) {
      p.signal = signal;
      p.error = '';
      draw(p);
    }
    const res = await apiRequest(api, { cache: 'no-store', signal, silentError: true });
    for (const p of cards) {
      if (p.signal !== signal) continue;
      p.signal = null;
      if (signal.aborted) continue;
      if (res.ok && res.data?.config) accept(p, res.data.config);
      else { p.error = 'loadError'; refresh(p); }
    }
  }

  async function save(p) {
    if (reading(p) || p.saving || !changed(p)) return;
    if (!validNumbers(p.group.querySelectorAll('input[type="number"]'))) {
      p.error = 'invalid';
      refresh(p);
      return;
    }
    p.saving = true;
    p.error = '';
    refresh(p);
    try {
      const res = await apiRequest(api, { method: 'POST', silentError: true,
        headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(p.draft) });
      if (res.ok && res.data?.config) {
        accept(p, res.data.config);
        bsToast(tr(...p.title) + ' · ' + tr(...status.saved), 'ok');
      } else {
        p.error = res.status === 409 ? 'conflict' : res.status === 422 ? 'invalid' : 'saveError';
        bsToast(tr(...status[p.error]), 'err');
      }
    } finally {
      p.saving = false;
      refresh(p);
    }
  }

  function attach(host) {
    const p = panels[host.id];
    p.host = host;
    if (p.saved || p.error || p.saving || reading(p)) draw(p);
  }

  function activate(view, force = false) {
    const cards = Object.values(panels).filter(p =>
      p.view === view && p.host?.getClientRects().length && !p.saving && !reading(p) && !changed(p)
      && (force || p.loadedView !== studioSignal || !p.saved));
    for (const p of cards) p.loadedView = studioSignal;
    return load(cards, studioSignal);
  }

  return {
    activate,
    mount() { document.querySelectorAll('[data-polish]').forEach(attach); },
    shipping(body, before) {
      const host = node('div');
      host.id = 'bsShipping';
      host.dataset.polish = '';
      body.insertBefore(host, before);
      attach(host);
      activate('leagues');
    },
    combat(root) {
      const cooldowns = node('div'), sandbox = node('div'), restored = node('div');
      cooldowns.id = 'bsCooldowns';
      sandbox.id = 'bsCombatSandbox';
      restored.id = 'bsRestored';
      for (const host of [cooldowns, sandbox, restored]) {
        host.dataset.polish = '';
        root.append(host);
        attach(host);
      }
    },
    focus(key) {
      const p = panels[key === 'bsSandbox' ? 'bsCombatSandbox' : key];
      if (!p?.host?.getClientRects().length) return false;
      highlightTargetElement(p.host);
      return true;
    },
    drafts(view) {
      return Object.values(panels).filter(p => p.view === view && changed(p)).map(p => ({
        get dirty() { return changed(p); },
        get saving() { return p.saving; },
        save: () => save(p),
        discard() { if (!p.saving && !reading(p)) accept(p, p.saved); },
        snapshot: () => ({ domain: tr(...p.title), before: p.saved, after: p.draft })
      }));
    }
  };
})();
