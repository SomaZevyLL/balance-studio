window.bsFeatures = (() => {
  'use strict';
  const { node, button } = window.bsUI;
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  const panels = {
    sentinel: {
      view: 'leagues', art: 'QuestItems/Sentinel/SentinelController', donor: 'sentinel',
      title: ['Усиление Sentinel', 'Sentinel Empower'],
      help: [
        '/bs_sentinel усиливает одну группу ближайших противников в области. Боссы и квестовые цели исключены. Здоровье не меняется.',
        '/bs_sentinel empowers one nearby group per area at a time. Bosses and quest targets are excluded. Life stays unchanged.'
      ],
      fields: [
        ['enabled', 'Включить команду', 'Enable command'],
        ['radius', 'Радиус', 'Radius', 5, 80],
        ['targets', 'Целей до', 'Target cap', 1, 24],
        ['seconds', 'Длительность, с', 'Duration, s', 1, 60],
        ['damagePct', 'Урон, +%', 'Damage, +%', 0, 100],
        ['speedPct', 'Скорость атак и чар, +%', 'Attack and cast speed, +%', 0, 50],
        ['quantity', 'Количество добычи, ×', 'Item quantity, ×', 1, 3, 'any'],
        ['experience', 'Опыт, ×', 'Experience, ×', 1, 3, 'any']
      ]
    }
  };
  const errors = {
    load: ['Не удалось загрузить настройки.', 'Could not load settings.'],
    save: ['Не удалось сохранить настройки.', 'Could not save settings.'],
    stale: ['Настройки изменились. Проверьте черновик и перечитайте данные.', 'Settings changed. Review your draft and reload.'],
    invalid: ['Проверьте значения полей.', 'Check the field values.']
  };
  const dirty = p => p.config && JSON.stringify(p.config) !== JSON.stringify(p.saved);
  const active = p => p.config && p.fields.some(([key, , , min]) => min == null && p.config[key]);
  const api = p => '/api/admin/' + p.id;

  function refresh(p) {
    const busy = !!p.loading || !!p.saving;
    p.badge.textContent = (dirty(p) ? '• ' : '') + (p.config
      ? (active(p) ? (p.external ? tr('Пауза', 'Paused') : tr('Вкл.', 'On')) : tr('Выкл.', 'Off')) : '…');
    p.badge.classList.toggle('is-on', !!active(p) && !p.external);
    p.status.classList.toggle('ir-error', !!p.error);
    p.status.textContent = p.error ? tr(...errors[p.error])
      : p.loading ? tr('Загрузка…', 'Loading…') : p.saving ? tr('Сохранение…', 'Saving…')
        : dirty(p) ? tr('Не сохранено', 'Unsaved') : '';
    p.submit.disabled = busy || !dirty(p);
    p.reload.disabled = p.fieldsHost.disabled = busy;
    studioNav.refresh(p.view);
  }

  function field(p, [key, ru, en, min, max, step = 1]) {
    const toggle = min == null;
    const input = node('input', toggle ? 'bs-toggle' : '');
    input.dataset.featureKey = key;
    if (toggle) Object.assign(input, { type: 'checkbox', checked: p.config[key] });
    else Object.assign(input, { type: 'number', min, max, step, required: true, value: p.config[key] ?? '' });
    input.oninput = () => {
      p.config[key] = toggle ? input.checked : input.valueAsNumber;
      if (p.error !== 'stale') p.error = '';
      refresh(p);
    };
    return toggle ? node('label', 'chk-label', input, tr(ru, en))
      : node('label', 'bsu-field', node('span', '', tr(ru, en)), input, node('small', 'muted', min + ' – ' + max));
  }

  function draw(p) {
    const host = p.host;
    p.badge = node('span', 'ir-state');
    p.status = node('span', 'ir-message');
    p.status.setAttribute('role', 'status');
    p.fieldsHost = node('fieldset', 'ir-fields');
    if (p.config) {
      if (p.external) p.fieldsHost.append(node('p', 'ir-error',
        tr('Правила приостановлены. Загружен мод ', 'Rules paused. Loaded mod · ') + p.donor));
      p.fieldsHost.append(node('p', 'ir-hint', tr(...p.help)), node('div', 'bs-feature-fields', ...p.fields.map(f => field(p, f))));
    }
    p.submit = button(tr('Сохранить', 'Save'), 'btn primary', () => save(p));
    p.submit.dataset.featureSave = p.id;
    p.reload = button(tr('Перечитать', 'Reload'), 'btn', async () => {
      if (!dirty(p) || await bsConfirm(tr('Заменить черновик сохранёнными значениями?', 'Replace draft with saved settings?'))) load(p);
    });
    const sprite = window.bsSprites.frame('Art/2DItems/' + p.art, {kind: 'item', size: 28});
    host.replaceChildren(node('summary', '', p.badge, sprite, tr(...p.title)),
      node('div', 'ir-body', p.fieldsHost, node('div', 'ir-actions', p.submit, p.reload, p.status)));
    refresh(p);
  }

  function accept(p, data) {
    p.version = data.version;
    p.external = data.external;
    p.config = structuredClone(p.saved = data.config);
    p.error = '';
    draw(p);
  }

  async function load(p) {
    if (p.saving || p.loading && !p.loading.signal.aborted) return;
    const signal = studioSignal, token = p.loading = { signal };
    p.error = '';
    refresh(p);
    const res = await apiRequest(api(p), { cache: 'no-store', signal, silentError: true });
    if (token !== p.loading) return;
    p.loading = null;
    if (!signal.aborted && res.ok) accept(p, res.data);
    else {
      if (!signal.aborted) p.error = 'load';
      refresh(p);
    }
  }

  async function save(p) {
    if (p.loading || p.saving || !dirty(p)) return;
    const bad = p.fieldsHost.querySelector('input:invalid');
    if (bad) {
      p.host.open = true;
      p.error = 'invalid';
      refresh(p);
      bad.reportValidity();
      return;
    }
    p.saving = true;
    p.error = '';
    refresh(p);
    const res = await apiRequest(api(p), {
      method: 'POST', silentError: true, headers: {'Content-Type': 'application/json', 'X-BS-Feature': '1'},
      body: JSON.stringify({config: p.config, version: p.version})
    });
    p.saving = false;
    if (res.ok) {
      accept(p, res.data);
      bsToast(tr('Настройки сохранены', 'Settings saved'), 'ok');
    } else {
      p.error = res.status === 409 ? 'stale' : 'save';
      refresh(p);
      bsToast(tr(...errors[p.error]), 'err');
    }
  }

  return {
    mount() {
      for (const host of document.querySelectorAll('[data-bs-feature]')) {
        const id = host.dataset.bsFeature, p = panels[id];
        Object.assign(p, {host, id});
        host.oninput = host.onchange = e => e.stopPropagation();
        host.ontoggle = () => { if (host.open && !p.config) load(p); };
        draw(p);
      }
    },
    activate(view) {
      for (const p of Object.values(panels))
        if (p.host && (view === p.view || view === 'all') && !dirty(p) && p.host.getClientRects().length) load(p);
    },
    focus(host) {
      host.open = true;
      host.querySelector('summary').focus({ preventScroll: true });
      highlightTargetElement(host);
    },
    drafts(view) {
      return Object.values(panels).filter(p => p.view === view && dirty(p)).map(p => ({
        get dirty() { return dirty(p); },
        get saving() { return p.saving; },
        save: () => save(p),
        discard() { if (!p.saving) { p.config = structuredClone(p.saved); p.error = ''; draw(p); } },
        snapshot: () => ({domain: tr(...p.title), before: p.saved, after: p.config})
      }));
    }
  };
})();
