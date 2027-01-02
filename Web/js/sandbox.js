// Admin only. Keep test identities and drafts in memory and forget them at sign-out.
window.bsSandbox = (() => {
  const { tr, node, label, button } = v14Private;
  CORE_I18N.ru.modsSubs.sandboxWithdraw = 'Копирование при изъятии';
  CORE_I18N.en.modsSubs.sandboxWithdraw = 'Copy on withdrawal';
  const title = () => tr(CORE_I18N.ru.modsSubs.sandboxWithdraw, CORE_I18N.en.modsSubs.sandboxWithdraw);
  const messages = {
    disabled: ['Выключено. Предметы изымаются как обычно.', 'Off. Withdrawals work as usual.'],
    ready: ['Копирование разрешено в песочнице.', 'Copying is available in the sandbox.'],
    conflict: ['Копирование заблокировано из-за конфликта с qolcheats.', 'Copying is blocked by a conflict with qolcheats.'],
    scope_locked: ['Чтобы изменить аккаунт, лигу или вкладки, отключите инструменты персонажа.',
      'Disable character tools before changing the account, league or tabs.'],
    isolation: ['Изоляция тестовой лиги не подтверждена. Копирование заблокировано.',
      'Test league isolation could not be verified. Copying is blocked.'],
    account: ['Нужен существующий тестовый аккаунт администратора.', 'An existing test administrator account is required.'],
    tabs: ['Проверьте ID личных вкладок тестового аккаунта. Подходят обычные, Premium и Quad вне папок.',
      'Check the personal tab IDs on the test account. Use normal, Premium or Quad tabs outside folders.'],
    unavailable: ['Безопасность копирования не подтверждена. Обновите данные.',
      'Safe copying could not be verified. Refresh the settings.'],
    invalid_request: ['Укажите аккаунт, ID лиги и до 64 разных ID вкладок от 0 до 65535 через запятую.',
      'Enter an account, league ID and up to 64 distinct tab IDs from 0 to 65535, separated by commas.'],
    forbidden: ['Доступ только для локального администратора.', 'Local administrator access required.'],
    changed: ['Проверьте конфликт модов и обновите настройки.', 'Check for a mod conflict and refresh the settings.'],
    failed: ['Не удалось подтвердить сохранение. Обновите настройки.', 'Save could not be confirmed. Refresh the settings.']
  };

  let host, data, saved, values, error, loading, saving;
  let generation = 0;
  const dirty = () => !!values && Object.keys(saved).some(k => saved[k] !== values[k]);
  function clear() {
    ++generation;
    host?.replaceChildren();
    host = data = saved = values = error = loading = saving = null;
  }

  function readScope(values) {
    const account = values.account.trim(), league = values.league.trim();
    const parts = values.tabIds.trim() ? values.tabIds.split(',').map(part => part.trim()) : [];
    const tabIds = parts.map(Number);
    if (parts.length > 64 || parts.some(id => !/^\d{1,5}$/.test(id) || Number(id) > 65535)
        || new Set(tabIds).size !== parts.length || (values.enabled && (!account || !league || !tabIds.length))) return null;
    return { enabled: values.enabled, account, league, tabIds };
  }

  async function request(body, signal) {
    if (saving || (loading && !loading.aborted)) return;
    const seq = ++generation;
    saving = !!body;
    loading = signal;
    error = null;
    if (!saving) data = saved = values = null;
    render();
    const headers = { 'X-BS-Sandbox': '1' };
    const opts = { cache: 'no-store', silentError: true, headers, signal };
    if (body) {
      headers['Content-Type'] = 'application/json';
      opts.method = 'POST';
      opts.body = JSON.stringify(body);
    }
    const r = await apiRequest('/api/sandbox/withdraw' + (body ? '/config' : ''), opts, () => seq === generation);
    if (seq !== generation) return;
    saving = loading = null;
    if (signal?.aborted) return;
    const c = r.data?.config;
    if (r.ok && c?.adminOnly === true && Array.isArray(c.tabIds)) {
      data = r.data;
      saved = { enabled: c.enabled, account: c.account, league: c.league, tabIds: c.tabIds.join(', ') };
      values = { ...saved };
      if (body) bsToast(tr('Настройки песочницы сохранены.', 'Sandbox settings saved.'), 'ok');
    } else if (r.status === 403 || r.status === 401) {
      error = 'forbidden';
      data = saved = values = null;
    } else {
      error = Object.hasOwn(messages, r.code) ? r.code
        : r.status === 409 ? 'changed' : body ? 'failed' : 'unavailable';
    }
    render();
    studioNav.refresh('access');
  }

  async function save() {
    if (saving || !dirty()) return;
    const body = readScope(values);
    if (!body) {
      error = 'invalid_request';
      render();
      return;
    }
    const seq = generation;
    if (body.enabled && !await bsConfirm(tr(
      'Разрешить копирование только в этой песочнице?', 'Allow copying only in this sandbox?')
      + '\n' + [body.account, body.league, 'ID ' + body.tabIds.join(', ')].join(' · '))) return;
    if (seq === generation && dirty() && JSON.stringify(body) === JSON.stringify(readScope(values))) await request(body);
  }

  async function refresh() {
    const seq = generation;
    if (dirty() && !await bsConfirm(tr('Отменить изменения песочницы?', 'Discard sandbox changes?'))) return;
    if (seq === generation) await request(null, studioSignal);
  }

  function render() {
    if (!host) return;
    const top = node('div', null, null, 'sb-row');
    const heading = node('h3', null, null, 'sb-row');
    heading.append(window.bsSprites.frame('Art/2DItems/Currency/CurrencyDuplicate', { kind: 'currency', size: 28 }), title());
    top.append(heading, node('span', tr('Только администратор', 'Admin only'), null, 'badge'),
      button(tr('Обновить', 'Refresh'), refresh, !!(saving || loading)));
    const code = data?.conflict ? 'conflict' : Object.hasOwn(messages, data?.code) ? data.code : 'unavailable';
    const status = node('div', loading ? tr('Загрузка…', 'Loading…') : saving ? tr('Сохранение…', 'Saving…')
      : tr(...(messages[error || code] || messages.unavailable)), null, 'sb-note');
    status.setAttribute('role', 'status');
    if (!saving && !loading && !error && code === 'ready') status.classList.add('sb-ok');
    if (error || (data?.config.enabled && code !== 'ready')) status.classList.add('sb-error');
    host.replaceChildren(top, status);
    if (!values) return;
    const form = scopeForm(values, tr('Включить копирование', 'Enable copying'), dirty, saving, data.toolsEnabled, save);
    if (data.toolsEnabled) host.append(node('div', tr(...messages.scope_locked), null, 'sb-note'));
    host.append(node('div', tr(
      'Нужна отдельная закрытая SSF-лига с паролем и родителем Void без миграции. В таблице ниже найдите ID личных вкладок вне папок (обычные, Premium или Quad). Отсчёт с 0. Названия не учитываются.',
      'Use a password-protected private SSF league with Void as its parent and no migration. Find personal tabs outside folders (normal, Premium or Quad) in the table below. IDs start at 0. Tab names are ignored.'
    ), null, 'sb-note'), form);
    const details = node('details', null, null, 'sb-note');
    details.append(node('summary', tr('Какие действия создают копию?', 'Which actions create a copy?')),
      node('div', tr(
        'Взятие предмета, разделение стопки или перенос одного предмета создают одну копию на ID оригинала. Перезапуск этот лимит не сбрасывает. Массовый перенос, вложенные вкладки, масла Скверны и Жатва работают как обычно.',
        'Picking up an item, splitting a stack or transferring a single item allows one copy per source item ID, even across restarts. Bulk transfers, sub-tabs, Blight oils and Harvest work as usual.'
      ), null, 'sb-note'));
    host.append(details);
  }

  function scopeForm(values, caption, dirty, saving, locked, save) {
    const form = node('form');
    form.autocomplete = 'off';
    form.onsubmit = e => { e.preventDefault(); save(); };
    const fields = node('fieldset');
    fields.disabled = !!saving;
    const grid = node('div', null, null, 'sb-fields');
    const submit = node('button', tr('Сохранить песочницу', 'Save sandbox'), null, 'btn primary');
    submit.type = 'submit';
    submit.disabled = !dirty();
    const input = (key, text) => {
      const toggle = key === 'enabled';
      const el = node('input');
      el.type = toggle ? 'checkbox' : 'text';
      el.name = key;
      if (toggle) {
        el.className = 'bs-toggle';
        el.checked = values[key];
      } else {
        el.value = values[key];
        el.readOnly = !!locked;
        el.maxLength = key === 'tabIds' ? 512 : 128;
        el.spellcheck = false;
      }
      el.oninput = () => {
        values[key] = toggle ? el.checked : el.value;
        submit.disabled = !dirty();
      };
      return label(text, el);
    };
    grid.append(input('account', tr('Тестовый аккаунт', 'Test account')),
      input('league', tr('ID тестовой лиги', 'Test league ID')),
      input('tabIds', tr('ID личных вкладок через запятую', 'Personal tab IDs, comma-separated')));
    const actions = node('div', null, null, 'sb-row sb-actions');
    const toggle = input('enabled', caption);
    toggle.className = 'sb-row';
    actions.append(toggle, submit);
    fields.append(grid, actions);
    form.append(fields);
    return form;
  }

  return {
    clear, localize: render, readScope, scopeForm,
    open(signal) {
      host = $('v1436');
      host.hidden = false;
      if (!dirty()) request(null, signal);
    },
    draft(view) {
      if (view !== 'access' || accessSub !== 'stash' || !dirty()) return null;
      return {
        get dirty() { return dirty(); },
        get saving() { return !!saving; },
        save,
        discard() { if (!saving) { values = { ...saved }; error = null; render(); } },
        snapshot: () => ({ domain: title(), before: saved, after: values })
      };
    }
  };
})();
