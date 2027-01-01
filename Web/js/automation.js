'use strict';

(() => {
  const url = '/api/admin/automation';
  const states = new WeakMap();
  const views = { v1410: 'flasks', v1437: 'maps', v1444: 'prices', challenges: 'uniques', qol: 'ground', loot: 'currency' };
  const element = (tag, cls, ...content) => {
    const el = document.createElement(tag);
    el.className = cls;
    el.append(...content);
    return el;
  };

  function labels(language) {
    const t = (ru, en) => language === 'ru' ? ru : en;
    const chat = ['english', t('Личные сообщения на английском для всех этих функций', 'Use English for all automation chat messages')];
    return {
      flasks: {
        title: t('Автоматическое использование флаконов', 'AutoFlask'),
        intro: t('Пороги считаются от доступного запаса. Ноль отключает соответствующее восстановление. Личная пауза до смены области — /bs_autoflask off, возобновление — /bs_autoflask on.',
          'Thresholds use the unreserved pool. Set a threshold to zero to skip that resource. Use /bs_autoflask off to pause until leaving the area or /bs_autoflask on to resume.'),
        peers: ['qolhub'],
        fields: [
          ['autoFlask', t('Разрешить автофлаконы', 'Enable AutoFlask')],
          ['lifePercent', t('Жизнь, %', 'Life, %'), 0, 100], ['manaPercent', t('Мана, %', 'Mana, %'), 0, 100],
          ['utility', t('Полезные флаконы рядом с врагами', 'Utility flasks near enemies')],
          ['quicksilver', t('Ртутный флакон в движении', 'Quicksilver while moving')], chat
        ]
      },
      ground: {
        title: t('Требования экипировки и предметы на земле', 'Equipment requirements and ground items'),
        intro: t('Камни, явно заданный уровень, правила рук и третьего кольца сохраняются. Уровень на карточке обновится при следующей отправке предмета. Перед отключением проверьте надетые вещи.',
          'Gems, explicit level overrides, hand rules and the third ring keep their requirements. Item tooltips refresh on the next item update. Check equipped gear before disabling.'),
        peers: ['qol', 'loottools'],
        fields: [
          ['noLevelReq', t('Снять требование уровня экипировки', 'Ignore equipment level requirements')],
          ['noAttrReq', t('Снять требования атрибутов', 'Ignore attributes'), t('Заблокировано. Правило затронуло бы камни.', 'Blocked. This would also affect gems.')],
          ['magnet', t('Притянуть добычу · /bs_loot magnet', 'Pull loot · /bs_loot magnet')],
          ['merge', t('Объединить стопки · /bs_loot merge', 'Merge stacks · /bs_loot merge')],
          ['radius', t('Радиус', 'Radius'), 1, 80], ['batch', t('Предметов за команду', 'Items per command'), 1, 64],
          ['directAutoGold', 'DirectAutoGold', t('Заблокировано. Начисление и удаление добычи нельзя подтвердить вместе. Золото остаётся на земле.',
            'Blocked. Crediting and removing the drop cannot be confirmed together. Gold stays on the ground.')], chat
        ]
      },
      uniques: {
        title: t('Личная коллекция уникальных предметов', 'Private unique collection'),
        intro: t('Команда /bs_uniques считает разные места в видимых уникальных вкладках. Без вкладки прогресс неизвестен. Названия неопознанных предметов скрыты.',
          '/bs_uniques counts distinct slots in visible Unique tabs. Progress is unknown without a tab. Unidentified names stay hidden.'),
        peers: ['uniquetracker'], fields: [['uniqueTracker', t('Сообщать о находках в личном чате', 'Notify privately about finds')], chat]
      },
      prices: {
        title: t('Стоимость подобранной валюты', 'Currency pickup value'),
        intro: t('В личный чат отправляется стоимость принятого количества в сферах хаоса. Без актуального курса для лиги сообщений нет.',
          'Private messages show the value of the accepted quantity in Chaos Orbs. No messages are sent without a fresh league rate.'),
        peers: ['qol'], fields: [['pickupValue', t('Сообщать стоимость', 'Report pickup value')], chat]
      },
      currency: {
        title: t('Дополнительная валюта за убийство', 'Bonus currency per kill'),
        intro: t('Например, 1,25 даёт одну единицу и 25% шанса на вторую. Учитываются уровень, запреты, уже выпавшие награды и полные стопки.',
          'For example, 1.25 grants one unit and a 25% chance for a second. Level, exclusions, existing rewards and Full Stack still apply.'),
        peers: ['currencyloot'],
        fields: [['currencyBonus', t('Добавлять валюту', 'Add currency')],
          ['currencyId', t('ID валюты', 'Currency ID'), null], ['currencyRate', t('Единиц за убийство', 'Units per kill'), 0, 10, 'any']]
      },
      maps: {
        title: t('Карты первого тира в конце кампании', 'Tier 1 maps in the late campaign'),
        intro: t('Не более одной дополнительной карты в актах 8–10. Запреты на выпадение карт сохраняются.',
          'At most one extra map in Acts 8–10. Map drop restrictions still apply.'),
        peers: ['mapdrop'], fields: [['campaignMaps', t('Добавлять карты T1', 'Add T1 maps')],
          ['mapChance', t('Шанс, %', 'Chance, %'), 0, 100, 'any']]
      }
    };
  }

  function mount(host, lang, spec) {
    const t = (ru, en) => lang === 'ru' ? ru : en;
    const state = states.get(host) || { sequence: 0 };
    if (state.lang === lang) return;
    state.lang = lang;
    states.set(host, state);
    const inline = host.tagName === 'DIV';
    const head = element(inline ? 'div' : 'summary', 'bs-auto-title', spec.title);
    const panel = element('div', 'bs-auto-body');
    host.replaceChildren(head, panel);
    const status = element('span', 'bs-auto-status');
    status.setAttribute('role', 'status');
    const button = (text, cls) => Object.assign(element('button', cls, text), { type: 'button' });
    const refresh = button(t('Перечитать', 'Reload'), 'btn-sm');
    const save = button(t('Сохранить настройки', 'Save settings'), 'btn primary');
    const grid = element('div', 'bs-auto-grid');
    const notices = element('small', 'bs-auto-warning');
    const actions = element('div', 'bs-auto-actions', save, refresh, status);
    panel.append(element('p', 'muted', spec.intro), notices, grid, actions);
    const inputs = [];
    function render() {
      grid.replaceChildren();
      inputs.length = 0;
      save.disabled = !state.data || state.saving;
      refresh.disabled = !!state.saving;
      if (!state.data) return;
      const conflicts = state.data.conflicts.filter(id => spec.peers.includes(id));
      notices.textContent = conflicts.length ? t('Совпадающие функции приостановлены из-за модов ', 'Overlapping features paused by ') + conflicts.join(', ') : '';
      const draft = state.draft;
      for (const [key, label, min, max, step] of spec.fields) {
        const disabled = typeof min === 'string';
        const type = min === null ? 'text' : typeof min === 'number' ? 'number' : 'checkbox';
        const control = element('input', type === 'checkbox' ? 'bs-toggle' : '');
        control.type = type;
        control.dataset.setting = key;
        control.disabled = disabled || !!state.saving;
        if (type === 'checkbox') control.checked = !!draft[key];
        else {
          if (type === 'number') Object.assign(control, { min, max, step: step || 1 });
          else control.maxLength = 200;
          control.required = true;
          control.value = draft[key];
        }
        const row = element('label', 'bs-auto-field');
        if (type === 'checkbox') row.append(control, element('span', '', label));
        else row.append(element('span', '', label), control);
        if (disabled) row.append(element('small', '', min));
        grid.append(row);
        inputs.push(control);
        control.oninput = () => {
          draft[key] = type === 'checkbox' ? control.checked : type === 'number' ? control.valueAsNumber : control.value.trim();
          state.dirty = spec.fields.some(([name]) => draft[name] !== state.data.config[name]);
          status.textContent = state.dirty ? t('Не сохранено', 'Unsaved') : '';
          studioNav.refresh(studioNav.currentView());
        };
      }
      if (state.dirty) status.textContent = t('Не сохранено', 'Unsaved');
    }
    function accept(payload) {
      state.data = payload;
      state.draft = { ...payload.config };
      state.dirty = false;
      render();
      studioNav.refresh(studioNav.currentView());
    }
    async function load() {
      if (state.saving) return;
      const seq = ++state.sequence;
      status.textContent = t('Загрузка…', 'Loading…');
      save.disabled = refresh.disabled = true;
      const res = await apiRequest(url, { cache: 'no-store', signal: studioSignal, silentError: true });
      if (seq !== state.sequence || state.lang !== lang) return;
      refresh.disabled = false;
      if (!res.ok) {
        status.textContent = t('Настройки недоступны. Повторите чтение.', 'Settings unavailable. Reload to retry.');
        return;
      }
      status.textContent = '';
      accept(res.data);
    }
    refresh.onclick = load;
    save.onclick = async () => {
      if (!state.data || state.saving || !inputs.every(n => n.reportValidity())) return;
      state.saving = true;
      render();
      status.textContent = t('Сохранение…', 'Saving…');
      const res = await apiRequest(url, {
        method: 'POST', headers: { 'Content-Type': 'application/json', 'X-BS-Automation': '1' }, silentError: true,
        body: JSON.stringify({ version: state.data.version, config: state.draft })
      });
      state.saving = false;
      if (res.ok) accept(res.data);
      else render();
      const msg = res.ok ? t('Сохранено', 'Saved') : res.status === 409
        ? t('Настройки изменились. Перечитайте их перед новой правкой.', 'Settings changed. Reload before editing again.')
        : res.status === 422 ? t('Проверьте параметры и ID валюты.', 'Check settings and the currency ID.')
        : t('Не удалось сохранить настройки.', 'Could not save settings.');
      status.textContent = msg;
      if (state.lang !== lang) state.redraw();
      bsToast(msg, res.ok ? 'ok' : 'err');
    };
    for (const name of ['input', 'change']) panel.addEventListener(name, e => e.stopPropagation());
    state.redraw = render;
    state.save = save.onclick;
    state.discard = () => { status.textContent = ''; accept(state.data); };
    state.snapshot = () => {
      const named = cfg => Object.fromEntries(spec.fields.map(([key, label]) => [label, cfg[key]]));
      return { domain: spec.title, before: named(state.data.config), after: named(state.draft) };
    };
    const toggle = () => {
      if (!host.open) { ++state.sequence; return; }
      if (!state.dirty) load();
      else render();
    };
    if (inline) {
      const edit = button('', 'btn-sm');
      head.append(edit);
      const update = () => {
        panel.hidden = !host.open;
        edit.textContent = host.open ? t('Закрыть', 'Close') : t('Настроить', 'Configure');
        edit.setAttribute('aria-expanded', String(!!host.open));
      };
      edit.onclick = () => { host.open = !host.open; update(); toggle(); };
      update();
    } else host.ontoggle = toggle;
    render();
    if (host.open && !state.dirty) load();
  }

  window.bsAutomation = language => {
    const definitions = labels(language);
    for (const host of document.querySelectorAll('[data-automation]')) mount(host, language, definitions[host.dataset.automation]);
  };
  window.bsAutomation.draft = view => {
    if (!views[view] || (view === 'challenges' && chSubTab !== 'dropfeed')) return null;
    const state = states.get(document.querySelector('[data-automation="' + views[view] + '"]'));
    return state?.dirty ? state : null;
  };
})();
