// The restore token lives only in the current comparison. Never persist account or snapshot data.
(() => {
  'use strict';
  const { node, button } = window.bsUI;
  // tab-core is shared with guests. Register this private subsystem on the admin page only.
  CORE_I18N.ru.modsSubs.saveStates = 'Снимки персонажей и тайников';
  CORE_I18N.en.modsSubs.saveStates = 'Character and stash save states';
  const labels = {
    local: ['Локально · только офлайн', 'Local access · offline only'],
    enable: ['Включить снимки', 'Enable save states'],
    disable: ['Выключить снимки', 'Disable save states'],
    refresh: ['Обновить', 'Refresh'],
    scope: ['Все персонажи аккаунта в лиге и личный тайник попадут в снимок. Сначала выйдите из игры всеми персонажами этого аккаунта.',
      'A snapshot includes all characters on the account in this league and their personal stash. Log out all characters on this account first.'],
    policy: ['Ценности и метаданные персонажа должны совпадать. Перенос между контейнерами запрещён. Перед записью сервер создаст и проверит резервную копию.',
      'Valuables and character metadata must match. Transfers between containers are blocked. The server will create and verify a backup before writing.'],
    characterScope: ['Возвращаются раскладка основной сумки и панель умений.', 'Restores main inventory layout and skill bar.'],
    stashScope: ['Возвращаются названия, цвета, выбор и раскладка обычных личных вкладок. Счётчик NextItemId не уменьшается.',
      'Restores names, colours, selection and layout of regular personal tabs. NextItemId never decreases.'],
    changed: ['Изменения', 'Changes'],
    unchanged: ['Различий нет', 'No differences'],
    inventory: ['Основная сумка', 'Main inventory'],
    controls: ['Панель умений', 'Skill bar'],
    metadata: ['Данные персонажа', 'Character metadata'],
    progress: ['Прогресс', 'Progress'],
    roster: ['Состав персонажей', 'Character roster'],
    counter: ['Счётчик NextItemId', 'NextItemId counter'],
    target: ['Выбор персонажа и снимка', 'Character and snapshot'],
    kind: ['Что восстановить', 'Restore target'],
    character: ['Персонаж', 'Character'],
    stash: ['Личный тайник', 'Personal stash'],
    account: ['Аккаунт', 'Account'],
    league: ['Лига', 'League'],
    name: ['Имя нового снимка', 'New snapshot name'],
    capture: ['Создать снимок', 'Create snapshot'],
    list: ['Загрузить список', 'Load list'],
    saved: ['Снимок', 'Snapshot'],
    empty: ['Снимков нет', 'No snapshots'],
    choose: ['Выберите снимок', 'Select a snapshot'],
    diff: ['Сравнить', 'Compare'],
    compare: ['Сравнение', 'Comparison'],
    start: ['Укажите аккаунт, лигу и персонажа. Загрузите список снимков или создайте новый, затем нажмите «Сравнить».',
      'Enter the account, league and character. Load existing snapshots or create one, then select Compare.'],
    metric: ['Показатель', 'Metric'],
    current: ['Сейчас', 'Current'],
    level: ['Уровень', 'Level'],
    experience: ['Опыт', 'Experience'],
    classId: ['Класс', 'Class'],
    ascendancy: ['Восхождение', 'Ascendancy'],
    none: ['Нет', 'None'],
    items: ['Предметы', 'Items'],
    slots: ['Слоты', 'Slots'],
    currency: ['Валюта', 'Currency'],
    gold: ['Золото', 'Gold'],
    tabs: ['Вкладки', 'Tabs'],
    blocked: ['Доступно только сравнение', 'Comparison only'],
    safe: ['Проверка на дублирование пройдена', 'No duplication risk detected'],
    restore: ['Восстановить', 'Restore'],
    confirm: ['Восстановить из снимка?', 'Restore this snapshot?'],
    busy: ['Выполняется…', 'Working…'],
    captured: ['Снимок создан', 'Snapshot created'],
    restored: ['Восстановлено. Резервная копия', 'Restored. Backup'],
  };
  const errors = {
    disabled: ['Снимки выключены.', 'Save states are disabled.'],
    conflict: ['Активен statecontrol. Отключите его перед работой со снимками.', 'Disable statecontrol before using save states.'],
    forbidden: ['Требуется локальный доступ администратора.', 'Local administrator access is required.'],
    invalid_request: ['Проверьте заполненные поля.', 'Check the form fields.'],
    invalid_name: ['Используйте 1–48 знаков A–Z, a–z, 0–9, _ и -. Префикс auto-before-restore- зарезервирован.', 'Use 1–48 characters from A–Z, a–z, 0–9, _ and -. The auto-before-restore- prefix is reserved.'],
    target_mismatch: ['Аккаунт, лига или персонаж не совпадают.', 'Account, league or character mismatch.'],
    online_blocked: ['Персонаж или другой пользователь тайника в игре. Завершите сеанс и повторите.', 'A character or another stash user is online. Log out and retry.'],
    not_found: ['Цель или снимок не найдены.', 'Target or snapshot not found.'],
    already_exists: ['Имя занято. Выберите другое.', 'This snapshot name is taken. Choose another.'],
    schema_mismatch: ['Версия схемы не поддерживается.', 'Unsupported snapshot schema.'],
    build_mismatch: ['Снимок создан на другой сборке.', 'The snapshot was created on a different build.'],
    integrity_failed: ['Нарушена целостность снимка.', 'Snapshot integrity check failed.'],
    quota_exceeded: ['Достигнут лимит в 20 снимков на аккаунт.', 'The account limit of 20 snapshots was reached.'],
    snapshot_too_large: ['Размер снимка превышает 4 МиБ.', 'Snapshot exceeds 4 MiB.'],
    unavailable: ['Сервис снимков недоступен. Обновите панель.', 'Save states are unavailable. Refresh the panel.'],
    hc_resurrection_blocked: ['Нельзя воскресить погибшего или перенесённого персонажа Hardcore.', 'A dead or migrated Hardcore character cannot be revived.'],
    auth_index_blocked: ['Нельзя гарантировать согласованность индекса auth.db.', 'The auth.db index cannot be safely updated.'],
    anti_dupe_character: ['Изменился инвентарь персонажа.', 'A character inventory has changed.'],
    anti_dupe_stash: ['Изменилось содержимое тайника.', 'Stash contents have changed.'],
    anti_dupe_external: ['Предметы могли быть проданы, удалены или переданы за пределы аккаунта.', 'Items may have been sold, removed or transferred outside the account.'],
    anti_dupe_unverified: ['Не удалось исключить дублирование предметов.', 'Item duplication cannot be ruled out.'],
    stale_version: ['Данные изменились. Сравните заново.', 'Data changed. Compare again.'],
    invalid_token: ['Подтверждение недействительно или уже использовано. Сравните заново.', 'Confirmation expired or was used. Compare again.'],
    autobackup_failed: ['Не удалось создать и проверить резервную копию. Откат отменён.', 'Could not create and verify the backup. Restore cancelled.'],
    restore_failed: ['Сбой восстановления. Проверьте состояние повторно.', 'Restore failed. Check the current state again.'],
  };
  const tr = pair => pair[lang === 'en' ? 1 : 0];
  const t = key => tr(labels[key]);
  const error = code => Object.hasOwn(errors, code) ? tr(errors[code]) + ' (' + code + ')' : tr(errors.unavailable);
  const classNamesRu = {
    Scion: 'Дворянка', Marauder: 'Дикарь', Ranger: 'Охотница', Witch: 'Ведьма',
    Duelist: 'Гладиатор', Templar: 'Жрец', Shadow: 'Бандит',
    Juggernaut: 'Покоритель', Berserker: 'Берсерк', Chieftain: 'Вождь',
    Deadeye: 'Снайпер', Raider: 'Налётчик', Pathfinder: 'Следопыт', Warden: 'Хранительница',
    Necromancer: 'Некромант', Occultist: 'Оккультист', Elementalist: 'Маг стихий',
    Inquisitor: 'Инквизитор', Hierophant: 'Иерофант', Guardian: 'Защитник',
    Slayer: 'Рубака', Gladiator: 'Димахер', Champion: 'Чемпион',
    Assassin: 'Убийца', Saboteur: 'Диверсант', Trickster: 'Плут', Ascendant: 'Вознесшаяся',
  };
  function format(key, value) {
    if (key === 'ascendancy' && (!value || value === 'None')) return t('none');
    if (lang === 'ru' && Object.hasOwn(classNamesRu, value)) return classNamesRu[value];
    return typeof value === 'number' ? value.toLocaleString(lang) : String(value ?? '—');
  }
  window.bsClassLabel = value => format('classId', value);
  const controls = {};
  const captions = new Map();
  let config, signal, busy, preview, message, names;
  let main, target, status, output, icon, scope, toggle, refresh, list, capture, diff, restore;

  function caption(el, key) {
    captions.set(el, key);
    return el;
  }
  function field(key, input = node('input')) {
    input.id = 'ss-' + key;
    input.autocomplete = 'off';
    input.spellcheck = false;
    controls[key] = input;
    return node('label', '', caption(node('span'), key), input);
  }
  function action(key, run, primary = false) {
    const el = button('', primary ? 'btn primary' : 'btn', run);
    el.id = 'ss-' + key;
    return caption(el, key);
  }
  function mount(root) {
    toggle = action('enable', () => request('config', { enabled: !config.enabled }), true);
    refresh = action('refresh', () => request(''));
    status = node('div', 'ss-status');
    status.setAttribute('role', 'status');
    const kind = node('select');
    for (const value of ['character', 'stash']) kind.append(caption(new Option('', value), value));
    icon = node('span');
    scope = node('div', 'ss-policy');
    target = node('div', 'ss-fields', field('account'), field('league'), field('character'), field('kind', kind));
    target.addEventListener('input', reset);
    list = action('list', () => request('list', owner()));
    capture = action('capture', () => request('capture', { ...owner(), name: controls.name.value }));
    diff = action('diff', () => request('diff', { ...owner(), name: controls.saved.value }), true);
    restore = action('restore', confirmRestore, true);
    const name = field('name');
    controls.name.maxLength = 48;
    controls.name.placeholder = 'A–Z  a–z  0–9  _  -';
    controls.name.oninput = () => { message = preview = null; update(); };
    const saved = field('saved', node('select'));
    controls.saved.onchange = () => { message = preview = null; update(); };
    output = node('div', 'ss-output');
    output.setAttribute('aria-live', 'polite');
    main = node('div', 'ss-work',
      node('div', 'ss-input',
        node('div', 'v14-tools', icon, caption(node('strong'), 'target')),
        target, scope, list,
        node('div', 'ss-row', name, capture),
        node('div', 'ss-row', saved, diff)),
      node('div', 'ss-compare', caption(node('strong'), 'compare'), output, restore));
    root.append(node('div', 'bsu-mode-strip', caption(node('strong'), 'local'),
      node('div', 'v14-tools', refresh, toggle)),
      caption(node('p'), 'scope'), status, main, caption(node('p', 'ss-policy'), 'policy'));
  }

  function owner() {
    const { account, character, league, kind } = controls;
    return { account: account.value.trim(), character: character.value.trim(), league: league.value.trim(), kind: kind.value };
  }
  function reset() {
    names = message = preview = null;
    controls.saved.replaceChildren();
    const nav = controls.kind.value === 'stash' ? 'loot' : 'players';
    if (icon.dataset.nav !== nav) {
      icon.dataset.nav = nav;
      icon.replaceChildren(window.bsSprites.frame('', { nav, size: 28 }));
    }
    update();
  }
  function selectNames(values, selected) {
    names = values;
    controls.saved.replaceChildren(new Option('', ''), ...names.map(name => new Option(name, name)));
    controls.saved.value = selected || '';
  }
  function localize() {
    for (const [el, key] of captions) el.textContent = t(key);
    update();
  }
  function update() {
    scope.textContent = t(controls.kind.value + 'Scope');
    const enabled = !!config?.enabled && !config.conflict;
    const locked = !enabled || !!busy;
    refresh.disabled = !!busy;
    toggle.disabled = !!busy || !config || (config.conflict && !config.enabled);
    toggle.textContent = t(config?.enabled ? 'disable' : 'enable');
    main.hidden = !enabled;
    for (const el of Object.values(controls)) el.disabled = locked;
    const ready = !locked && Object.values(owner()).every(Boolean);
    list.disabled = !ready;
    capture.disabled = !ready || !controls.name.value;
    if (!controls.saved.length) controls.saved.add(new Option('', ''));
    controls.saved.options[0].textContent = t(names?.length === 0 ? 'empty' : 'choose');
    controls.saved.disabled = !ready || !names?.length;
    diff.disabled = !ready || !controls.saved.value;
    restore.hidden = !preview?.token || preview.risks.length !== 0;
    restore.disabled = locked || restore.hidden;
    const fault = message?.error || (config?.conflict && 'conflict');
    status.classList.toggle('ss-error', !!fault);
    status.textContent = busy ? t('busy') : fault ? error(fault)
      : message ? t(message.key) + ' · ' + message.name : '';
    output.replaceChildren();
    if (!preview) {
      output.append(node('p', 'ss-policy', t('start')));
      return;
    }
    const { current, saved, risks, changed } = preview;
    output.append(node('div', 'ss-changes', changed.length
      ? t('changed') + ' · ' + changed.map(key => Object.hasOwn(labels, key) ? t(key) : key).join(', ')
      : t('unchanged')));
    const table = node('table', '', node('thead', '', node('tr', '',
      ...['metric', 'current', 'saved'].map(key => node('th', '', t(key))))));
    const body = node('tbody');
    for (const key of ['level', 'experience', 'classId', 'ascendancy', 'items', 'slots', 'currency', 'gold', 'tabs']) {
      body.append(node('tr', current[key] === saved[key] ? '' : 'ss-changed',
        node('th', '', t(key)), node('td', '', format(key, current[key])), node('td', '', format(key, saved[key]))));
    }
    table.append(body);
    output.append(table, node('strong', restore.hidden ? 'ss-error' : 'ss-safe', t(restore.hidden ? 'blocked' : 'safe')));
    for (const risk of risks) output.append(node('div', 'ss-error', error(risk)));
  }

  async function request(action, data) {
    if (busy || signal?.aborted) return;
    if (action === 'capture' && (!/^[A-Za-z0-9_-]{1,48}$/.test(data.name) || /^auto-before-restore-/i.test(data.name))) {
      message = { error: 'invalid_name' };
      update();
      return;
    }
    const read = !action || action === 'list' || action === 'diff';
    const options = {
      headers: { 'X-BS-SaveStates': '1', 'Content-Type': 'application/json' },
      silentError: true, cache: 'no-store',
      ...(read ? { signal } : {}),
      ...(data ? { method: 'POST', body: JSON.stringify(data) } : {}),
    };
    const operation = busy = {};
    message = preview = null;
    if (!action || action === 'config') {
      config = null;
      reset();
    }
    update();
    try {
      const result = await apiRequest('/api/save-states' + (action ? '/' + action : ''), options);
      if (operation !== busy || signal?.aborted) return;
      if (!result.ok) {
        message = { error: result.code || (result.status === 403 ? 'forbidden' : 'unavailable') };
        bsToast(error(message.error), 'err');
        if (['forbidden', 'disabled', 'conflict'].includes(message.error)) config = null;
        return;
      }
      const value = result.data;
      if (action === 'diff') {
        if (value.current && value.saved && Array.isArray(value.changed) && Array.isArray(value.risks)) preview = { ...value, target: data };
        else message = { error: 'unavailable' };
      } else if (action === 'list') {
        selectNames(value.names);
      } else if (action === 'restore' || action === 'capture') {
        const name = action === 'restore' ? value.backup : data.name;
        selectNames([name, ...(names || []).filter(n => n !== name)], name);
        controls.name.value = '';
        message = { key: action === 'restore' ? 'restored' : 'captured', name };
        bsToast(t(message.key) + ' · ' + name, 'ok');
      } else config = value;
    } catch {
      if (operation === busy) message = { error: 'unavailable' };
    } finally {
      if (operation === busy) {
        busy = null;
        update();
      }
    }
  }

  async function confirmRestore() {
    if (busy || !preview?.token || preview.risks.length) return;
    const comparison = preview;
    const { name, account, league, character, kind } = comparison.target;
    const summary = [t(kind), account, league, character, name].join(' · ');
    const confirmed = await bsConfirm(summary + '\n\n' + t(kind + 'Scope') + ' ' + t('policy'), {
      title: t('confirm'), okText: t('restore'), danger: true,
    });
    if (confirmed && comparison === preview) {
      await request('restore', { ...comparison.target, token: comparison.token });
    }
  }

  BS14.register({
    id: 'v1450', tab: 'access', key: 'save-states',
    title: { ru: CORE_I18N.ru.modsSubs.saveStates, en: CORE_I18N.en.modsSubs.saveStates },
    mount, localize,
    enter(root, viewSignal) {
      signal = viewSignal;
      request('');
    },
    leave() {
      busy = config = null;
      controls.account.value = controls.character.value = controls.league.value = controls.name.value = '';
      reset();
    },
  });
})();
