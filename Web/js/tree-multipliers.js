// Admin only. The server repeats the complete check on every write.
window.bsTreePoints = (() => {
  'use strict';
  const endpoint = '/api/tree-multipliers';
  const el = bsDom.el;
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  const fields = [
    ['level', 'За уровень', 'Level', 1, 100],
    ['books', 'Книги', 'Books', 0, 10000],
    ['ascendancy', 'Восхождение', 'Ascendancy', 0, 1],
    ['wildwood', 'Диколесье', 'Wildwood', 0, 1],
    ['atlas', 'Атлас', 'Atlas', 0, 10000]
  ];
  const title = () => tr('Множители очков деревьев', 'Tree point multipliers');
  let state, draft, check, pending, error, serial = 0;
  const dirty = () => !!state && JSON.stringify(state.config) !== JSON.stringify(draft);
  const read = () => draft ? { ...draft } : null;
  const button = (label, run) => {
    const b = el('button', { type: 'button', class: 'btn' }, label);
    b.onclick = run;
    return b;
  };

  function reason(code) {
    switch (code) {
      case 'external': return tr('Загружен passivemultiplier. Управление заблокировано.',
        'passivemultiplier is loaded. Changes are blocked.');
      case 'level_conflict': return tr('За очки уровня отвечает другой мод. Изменение заблокировано.',
        'Another mod owns points per level. Changes are blocked.');
      case 'atlas_unavailable': return tr('Модуль Atlas недоступен. Оставьте множитель Атласа равным 1.',
        'The Atlas module is unavailable. Keep its multiplier at 1.');
      case 'unsafeAscendancy': case 'unsafeWildwood':
        return tr('Для Восхождения и Диколесья разрешены только 0 и 1. При повышении расход сверх базового лимита может заблокировать вход после выгрузки мода.',
          'Ascendancy and Wildwood allow only 0 and 1. Spending above the base limit could prevent login after the mod unloads.');
      case 'passives': return tr('Дерево пассивных умений', 'Passive tree');
      case 'ascendancy': return tr('Восхождение и Родословная', 'Ascendancy and Bloodline');
      case 'wildwood': return tr('Диколесье', 'Wildwood');
      case 'atlas': return tr('Атлас', 'Atlas');
      case 'local_only': return tr('Доступно только с локального компьютера.', 'Local access required.');
      case 'invalid': return tr('Проверьте диапазоны. Все множители должны быть целыми.', 'Check the ranges. All multipliers must be whole numbers.');
      case 'conflict': return tr('Данные изменились. Обновите настройки и повторите проверку.', 'Settings changed. Reload and run the check again.');
      case 'unavailable': return tr('Проверка очков недоступна. Повторите позже.', 'Point checks are unavailable. Try again later.');
      case 'lockout': return tr('Изменение заблокировано. Деревья персонажей сохранены без сброса.',
        'Change blocked. No character trees were reset.');
      default: return tr('Данные неполны или недоступны. Изменение заблокировано.', 'Data is incomplete or unavailable. Change blocked.');
    }
  }

  function report(issues) {
    const blocked = !Array.isArray(issues) || issues.length > 0;
    const box = el('div', { class: 'tree-points-report', role: blocked ? 'alert' : 'status' },
      el('strong', null, blocked ? reason('lockout') : tr('Проверка пройдена. При сохранении сервер проверит данные ещё раз.',
        'Check passed. The server will check again when saving.')));
    if (!issues?.length) return box;
    const list = el('ul', { tabindex: 0, 'aria-label': tr('Причины отказа', 'Reasons for refusal') });
    for (const issue of issues) {
      const owner = [issue.character, issue.league].filter(Boolean).join(' · ');
      const balance = issue.spent != null && issue.available != null
        ? tr('Потрачено / доступно', 'Spent / available') + ' ' + issue.spent + ' / ' + issue.available : '';
      list.append(el('li', null, [owner, reason(issue.code), balance].filter(Boolean).join(' · ')));
    }
    box.append(list);
    return box;
  }

  // A preset, profile or revision can fail outside the progression page.
  function showIssues(issues) {
    const dialog = el('dialog', { class: 'tree-points-dialog', 'aria-label': title() },
      el('h2', null, title()), report(issues?.length ? issues : null),
      button(tr('Закрыть', 'Close'), () => dialog.close()));
    dialog.onclose = () => dialog.remove();
    document.body.append(dialog);
    dialog.showModal();
  }

  function validate() {
    if (!draft) return false;
    for (const [key, ru, en, min, max] of fields) {
      const value = draft[key];
      if (!Number.isInteger(value) || value < min || value > max) {
        const unsafe = max === 1 && value > 1;
        bsToast(tr(ru, en) + ' · ' + reason(unsafe ? 'unsafeAscendancy' : 'invalid'), 'error');
        $('treePointsPanel').querySelector('[name="' + key + '"]')?.focus();
        return false;
      }
    }
    return true;
  }

  function accept(data) {
    state = data;
    draft = { ...data.config };
    check = data.issues?.length ? data.issues : null;
    error = null;
    studioNav.patchBaseline('campaign', { treePoints: read() });
  }

  async function load(force = false) {
    if (pending || (dirty() && !force)) return render();
    const id = ++serial;
    const result = await apiRequest(endpoint, { cache: 'no-store', silentError: true, signal: studioSignal });
    if (id !== serial || result.status == null || (dirty() && !force)) return;
    if (result.ok) accept(result.data);
    else error = result.code || 'unavailable';
    render();
  }

  function discard() {
    if (!state || pending) return;
    draft = { ...state.config };
    check = null;
    error = null;
    render();
  }

  async function submit(action, opts = {}) {
    if (pending || !validate()) return false;
    ++serial;
    pending = action;
    error = null;
    check = null;
    render();
    try {
      // Other campaign sections share a version. Accept a newer one only for an unchanged config.
      const latest = await apiRequest(endpoint, { cache: 'no-store', silentError: true, sectionProbe: true });
      if (!latest.ok || JSON.stringify(latest.data.config) !== JSON.stringify(state.config)) {
        error = latest.ok ? 'conflict' : (latest.code || 'unavailable');
        bsToast(reason(error), 'error');
        return false;
      }
      state = latest.data;
      const headers = { 'Content-Type': 'application/json', 'X-BS-Tree': '1' };
      if (opts.skipRevision) headers['X-BS-Skip-Revision'] = '1';
      const result = await apiRequest(endpoint, {
        method: 'POST', silentError: true, headers, body: JSON.stringify({ action, version: state.version, config: draft })
      });
      if (!result.ok) {
        if (result.code === 'lockout' && result.issues?.length) {
          check = result.issues;
          if (!$('treePointsPanel').getClientRects().length) showIssues(check);
        } else error = result.code || 'unavailable';
        bsToast(reason(result.code || 'unavailable'), 'error');
        return false;
      }
      if (action === 'check') {
        check = result.data.issues;
        if (!Array.isArray(check)) error = 'unavailable';
        return !error && !check.length;
      }
      accept(result.data);
      if (!opts.silentToast) bsToast(tr('Множители сохранены', 'Multipliers saved'), 'ok');
      return true;
    } finally {
      pending = null;
      render();
      studioNav.refresh('campaign');
    }
  }

  function render() {
    const root = $('treePointsPanel');
    if (!state && !error) return;
    root.hidden = false;
    const refresh = button(tr('Обновить', 'Reload'), async () => {
      if (!dirty() || await bsConfirm(tr('Отменить правки множителей и загрузить сохранённые значения?',
        'Discard multiplier edits and reload saved values?'))) await load(true);
    });
    const header = el('div', 'tree-points-actions', bsSprites.token('passive', 30),
      el('h2', 'bsu-hdr-title', title()), refresh);
    const form = el('fieldset', { disabled: !!pending, 'aria-label': title(), 'aria-busy': String(!!pending) }, header);
    root.replaceChildren(form);
    if (state) {
      const toggle = el('input', { type: 'checkbox', class: 'bs-toggle', checked: draft.enabled });
      header.insertBefore(el('label', 'bsu-toggle-pill', toggle, tr('Включить', 'Enable')), refresh);
      header.append(button(pending === 'check' ? tr('Проверка…', 'Checking…') : tr('Проверить очки', 'Check points'), () => submit('check')));
      const badge = el('span', state.active ? 'badge ok' : 'badge',
        state.active ? tr('Сейчас активно', 'Currently active') : tr('Сейчас неактивно', 'Currently inactive'));
      header.querySelector('h2').after(badge);
      const grid = el('div', 'tree-points-fields');
      const notes = el('div', 'tree-points-notes');
      const status = el('div', 'tree-points-status');
      form.append(grid, notes, status);
      function warnings() {
        const lines = [reason('unsafeAscendancy')];
        if (state.external) lines.push(reason('external'));
        if (state.levelConflict) lines.push(reason('level_conflict'));
        if (!state.atlasAvailable) lines.push(reason('atlas_unavailable'));
        if (state.campaignBonus && draft.enabled && draft.atlas !== 1)
          lines.push(tr('В кампании включён бонус Атласа. Множитель применяется только к шести базовым источникам.',
            'The campaign Atlas bonus is enabled. The multiplier applies only to the six base sources.'));
        notes.replaceChildren(...lines.map(line => el('div', 'studio-notice warning', line)));
      }
      function edit(key, value) {
        draft[key] = value;
        check = null;
        error = null;
        status.replaceChildren();
        warnings();
        studioNav.refresh('campaign');
      }
      toggle.onchange = () => edit('enabled', toggle.checked);
      for (const [key, ru, en, min, max] of fields) {
        const input = el('input', { type: 'number', name: key, min, max, step: 1, required: true, value: draft[key] });
        input.oninput = () => edit(key, input.valueAsNumber);
        grid.append(el('label', null, el('strong', null, tr(ru, en)), input, el('small', null, min + '–' + max)));
      }
      warnings();
      if (check) status.append(report(check));
      form.append(el('div', 'field-hint', tr('При 1 награда не меняется. Для книг используются исходные значения. Проверка охватывает все лиги и офлайн-персонажей. Дерево Genesis настраивается отдельно.',
        '1 keeps the original reward. Books use the original point values. Checks include all leagues and offline characters. Genesis has separate settings.')));
    }
    if (error) form.append(el('div', { class: 'studio-notice warning', role: 'alert' }, reason(error)));
  }

  return { read, load, dirty, validate, save: opts => submit('save', opts), discard, showIssues, localize: render };
})();
