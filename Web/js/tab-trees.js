'use strict';

const TREE_EDIT_I18N = {
  ru: {
    copy: 'Копировать статы', paste: 'Вставить статы', copied: 'Статы скопированы', bulk: 'Массовые правки',
    import: 'Импорт JSON', replace: 'Заменить', merge: 'Объединить', preview: 'Предпросмотр', apply: 'Применить',
    affected: 'Затронуто', all: 'Все', type: 'Тип узла', branch: 'Ветка', query: 'Поиск или #ID',
    stat: 'Фильтр statId', newStat: 'Новый statId', operation: 'Операция', multiply: 'Умножить', increment: 'Прибавить',
    addStat: 'Добавить стат', clear: 'Обнулить', restore: 'Вернуть исходные', round: 'Округление',
    nearest: 'До ближайшего', floor: 'Вниз', ceil: 'Вверх', invalid: 'Проверьте файл JSON', cancel: 'Закрыть',
    scope: 'Без стартов, мастерств и служебных узлов. Пустые фильтры охватывают всё дерево.',
    replaceNote: 'Замена удалит текущие правки всех деревьев, которых нет в файле.',
    save: 'Сохранить', reset: 'Сбросить узел', resetEffect: 'Сбросить эффект', resetTree: 'Сбросить дерево',
    confirm: 'Сбросить все правки выбранного дерева?', include: 'Эффекты мастерства тоже будут сброшены.',
    zero: 'Обнулить характеристики узла', zeroEffect: 'Обнулить характеристики эффекта', remove: 'Удалить',
    search: 'Найти характеристику', value: 'Значение', add: 'Добавить', empty: 'Ничего не найдено',
    valid: 'Укажите целое число от −2147483648 до 2147483647.', required: 'Добавьте характеристику или включите обнуление.',
    saved: 'Изменения сохранены', cleared: 'Исходные значения восстановлены', pending: 'Сохранение…',
    unsavedHint: 'Есть несохранённые правки — нажмите «Сохранить», чтобы применить к дереву.',
    clampHint: max => `Предел ядра: ≤ ${max}`,
    clampWarn: max => `Значение выше предела ядра (≤ ${max}): сервер ограничит его до ${max}.`,
    clampMutCurHint: 'Потолок ядра: итоговый шанс мутированной валюты ≤ 65% (сумма до +713%).',
    clampMutCurWarn: 'Выше потолка ядра: итоговый шанс мутированной валюты ограничен 65%.',
    clampMutUniqHint: 'Потолок ядра: итоговый шанс Foulborn-мутации ≤ 95% (сумма до +375%).',
    clampMutUniqWarn: 'Выше потолка ядра: итоговый шанс Foulborn-мутации ограничен 95%.',
    clampIlvlHint: 'Потолок ядра: итоговый уровень предмета (ilvl) ограничен 86.'
  },
  en: {
    copy: 'Copy stats', paste: 'Paste stats', copied: 'Stats copied', bulk: 'Bulk Edit',
    import: 'Import JSON', replace: 'Replace', merge: 'Merge', preview: 'Preview', apply: 'Apply',
    affected: 'Affected', all: 'All', type: 'Node type', branch: 'Branch', query: 'Search or #ID',
    stat: 'Filter by statId', newStat: 'New statId', operation: 'Operation', multiply: 'Multiply', increment: 'Add constant',
    addStat: 'Add stat', clear: 'Zero', restore: 'Restore original', round: 'Rounding',
    nearest: 'Nearest', floor: 'Floor', ceil: 'Ceil', invalid: 'Check the JSON file', cancel: 'Close',
    scope: 'Excludes starts, masteries and service nodes. Empty filters match the entire tree.',
    replaceNote: 'Replace removes existing edits to all trees that are missing from the file.',
    save: 'Save', reset: 'Reset node', resetEffect: 'Reset effect', resetTree: 'Reset tree',
    confirm: 'Reset all edits for the selected tree?', include: 'Mastery effects will also be reset.',
    zero: 'Zero node stats', zeroEffect: 'Zero effect stats', remove: 'Remove',
    search: 'Find a stat', value: 'Value', add: 'Add', empty: 'No results',
    valid: 'Enter an integer from −2147483648 to 2147483647.', required: 'Add a stat or select zero stats.',
    saved: 'Changes saved', cleared: 'Original values restored', pending: 'Saving…',
    unsavedHint: 'Unsaved changes — click "Save" to apply to the tree.',
    clampHint: max => `Server cap: ≤ ${max}`,
    clampWarn: max => `Exceeds server cap (≤ ${max}): the server will clamp it to ${max}.`,
    clampMutCurHint: 'Server cap: final mutated currency chance ≤ 65% (sum up to +713%).',
    clampMutCurWarn: 'Exceeds server cap: final mutated currency chance is clamped at 65%.',
    clampMutUniqHint: 'Server cap: final Foulborn mutation chance ≤ 95% (sum up to +375%).',
    clampMutUniqWarn: 'Exceeds server cap: final Foulborn mutation chance is clamped at 95%.',
    clampIlvlHint: 'Server cap: final item level (ilvl) is clamped at 86.'
  }
};

const BREACH_STAT_CLAMPS = {
  'brequel_equipment_fruit_weapon_and_armour_X_lucky_socket_number_and_links_rolls': { max: 80 },
  'brequel_unique_fruit_weapon_and_armour_X_lucky_socket_number_and_links_rolls': { max: 80 },
  'brequel_equipment_fruit_X_divine_rolls': { max: 10 },
  'brequel_unique_fruit_X_lucky_rolls': { max: 5 },
  'brequel_currency_fruit_X_lucky_rolls': { max: 5 },
  'brequel_currency_fruit_mutated_currency_chance_+%': { max: 713, kind: 'mutCur' },
  'brequel_unique_fruit_mutation_chance_+%': { max: 375, kind: 'mutUniq' },
  'brequel_equipment_fruit_additional_item_level_%': { kind: 'ilvl' }
};

const mountAdminTrees = (() => {
  const drafts = new Map();
  let writing = false, clipboard;
  let pendingSearch;
  async function write(button, path, body, key, refresh) {
    if (writing) return;
    writing = true;
    const normal = button.textContent;
    button.textContent = TREE_EDIT_I18N[lang].pending;
    button.disabled = true;
    try {
      const result = await apiRequest('/api/trees/' + path + '?lang=' + lang, {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body)
      });
      if (!result.ok) return;
      if (key) drafts.delete(key);
      else for (const id of drafts.keys()) if (id.startsWith(body.tree + '/')) drafts.delete(id);
      const t = TREE_EDIT_I18N[lang];
      bsToast(path.endsWith('save') ? t.saved : t.cleared, 'ok');
      await refresh(body.hash);
    } finally {
      writing = false;
      button.disabled = false;
      button.textContent = normal;
    }
  }

  function reset(toolbar, getTree, refresh) {
    const t = TREE_EDIT_I18N[lang];
    const button = document.createElement('button');
    button.className = 'btn danger tree-reset';
    button.textContent = t.resetTree;
    button.onclick = async () => {
      const tree = getTree();
      const message = [TREE_I18N[lang][tree], t.confirm, tree === 'character' ? t.include : ''].join(' ');
      if (await bsConfirm(message, { title: t.resetTree, okText: t.resetTree }))
        await write(button, 'reset', { tree }, null, refresh);
    };
    toolbar.append(button);
    return button;
  }

  function tools(bar, context, refresh, signal) {
    const t = TREE_EDIT_I18N[lang], labels = TREE_I18N[lang];
    bar.insertAdjacentHTML('afterbegin', `<button class="btn btn-sm tree-bulk">${t.bulk}</button>
      <button class="btn btn-sm tree-import">${t.import}</button><input type="file" accept=".json,application/json" hidden>`);
    const picker = bar.querySelector('input');
    bar.querySelector('.tree-import').onclick = () => { picker.value = ''; picker.click(); };
    picker.onchange = async () => {
      if (!picker.files.length) return;
      try {
        const config = JSON.parse(await picker.files[0].text());
        if (!config || Array.isArray(config) || typeof config !== 'object') throw Error();
        if (!signal.aborted) open(config);
      } catch { bsToast(t.invalid, 'err'); }
    };
    bar.querySelector('.tree-bulk').onclick = () => open();
    function open(config) {
      const { tree, graph, query, config: previous } = context();
      if (!graph) return;
      const path = config ? 'import' : 'bulk';
      const modal = document.createElement('dialog');
      modal.className = 'tree-dialog';
      const field = (name, title, values) => `<label>${title}${values ? `<select name="${name}"></select>` :
        `<input name="${name}" autocomplete="off">`}</label>`;
      modal.innerHTML = `<h3>${t[path]}${config ? '' : ' · ' + labels[tree]}</h3>
        <p>${config ? t.replaceNote : t.scope}</p>
        <form>${config ? field('mode', t.import, true) :
          field('kind', t.type, true) + field('branch', t.branch, true) + field('query', t.query) +
          field('statId', t.stat) + field('operation', t.operation, true) + field('value', t.value) +
          field('rounding', t.round, true) + field('addStatId', t.newStat)}</form>
        <div class="tree-report" role="status"></div>
        <div class="tree-actions">
          <button class="btn">${t.cancel}</button>
          <button class="btn tree-preview">${t.preview}</button>
          <button class="btn primary tree-apply" disabled>${t.apply}</button>
        </div>`;
      bar.append(modal);
      const form = modal.querySelector('form'), fields = form.elements, report = modal.querySelector('.tree-report');
      const [close, preview, apply] = modal.querySelectorAll('button');
      const options = (name, pairs) => {
        for (const [value, text] of pairs) fields[name].add(new Option(text, value));
      };
      if (config) options('mode', [['merge', t.merge], ['replace', t.replace]]);
      else {
        options('kind', [['all', t.all], ...['normal','notable','keystone','ascendancy','descendancy']
          .slice(0, tree === 'character' ? 5 : 3).map(k => [k, graph.labels[k][lang]])]);
        options('branch', [['', t.all], ...graph.branches.map((b, i) => [i, b.name])]);
        options('operation', [['multiply', t.multiply], ['add', t.increment], ['addStat', t.addStat], ['zero', t.clear], ['reset', t.restore]]);
        options('rounding', [['nearest', t.nearest], ['floor', t.floor], ['ceil', t.ceil]]);
        fields.query.value = query;
        fields.value.type = 'number';
        fields.value.step = 'any';
        fields.value.value = '1.5';
      }
      let generation = 0, confirmed;
      function invalidate(event) {
        ++generation;
        apply.disabled = true;
        confirmed = null;
        report.replaceChildren();
        if (config) return;
        const op = fields.operation.value;
        fields.addStatId.parentElement.hidden = op !== 'addStat';
        fields.rounding.parentElement.hidden = op !== 'multiply';
        fields.value.parentElement.hidden = ['zero','reset'].includes(op);
        fields.value.step = op === 'multiply' ? 'any' : '1';
        if (event?.target === fields.operation && ['add','addStat'].includes(op) &&
            !Number.isInteger(fields.value.valueAsNumber)) fields.value.value = 1;
      }
      form.oninput = form.onchange = invalidate;
      form.onsubmit = e => { e.preventDefault(); preview.click(); };
      invalidate();
      function body() {
        if (config) return { config, mode: fields.mode.value };
        const { branch, query, statId, operation, kind, value, rounding, addStatId } = fields;
        const r = { tree, kind: kind.value, query: query.value, statId: statId.value.trim() || null, operation: operation.value };
        if (branch.value) {
          const b = graph.branches[Number(branch.value)];
          r[{ ascendancies: 'ascendancyKey', descendancies: 'descendancyKey', atlasGroups: 'atlasGroup', breachBranches: 'breachBranch' }[b.type]] = b.key;
          r.groupId = b.groupId;
        }
        if (!value.parentElement.hidden) r.value = value.valueAsNumber;
        if (r.operation === 'multiply') r.rounding = rounding.value;
        if (r.operation === 'addStat') r.addStatId = addStatId.value.trim();
        return r;
      }
      const post = (payload, dry) => apiRequest('/api/trees/' + path + '?lang=' + lang, {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, signal: dry ? signal : undefined,
        body: JSON.stringify({ ...payload, preview: dry })
      });
      preview.onclick = async () => {
        invalidate();
        const token = generation, request = body();
        if (request.value !== undefined && (!Number.isFinite(request.value) ||
            request.operation !== 'multiply' && !Number.isInteger(request.value))) {
          report.textContent = t.valid;
          return;
        }
        preview.disabled = true;
        const res = await post(request, true);
        preview.disabled = false;
        if (token !== generation || !modal.open) return;
        if (!res.ok) { report.textContent = res.message || t.invalid; return; }
        const { counts, examples, affectedCount, previewToken } = res.data;
        const summary = document.createElement('strong');
        summary.textContent = t.affected + ' · ' + affectedCount;
        if (config) summary.textContent += ' — ' + [labels.character + ' ' + counts.characterNodes,
          labels.emblem + ' ' + counts.masteryEffects, labels.atlas + ' ' + counts.atlasNodes, labels.breach + ' ' + counts.breachNodes].join(' · ');
        report.append(summary);
        const show = stats => [...new Set(stats.map(s => s.text))].join(' · ') || labels.none;
        for (const example of examples) {
          const row = document.createElement('p');
          row.textContent = (example.section === 'mastery' ? labels.emblem : labels[example.section]) +
            ' #' + example.id + ' · ' + show(example.before) + ' → ' + show(example.after);
          report.append(row);
        }
        confirmed = { ...request, previewToken };
        apply.disabled = !affectedCount;
      };
      apply.onclick = async () => {
        if (!confirmed || writing) return;
        writing = apply.disabled = preview.disabled = close.disabled = true;
        try {
          const result = await post(confirmed, false);
          if (!result.ok) { invalidate(); report.textContent = result.message || t.invalid; return; }
          for (const key of drafts.keys()) {
            const [scope, type, id] = key.split('/');
            const group = type === 'mastery' ? 'masteryEffects' : scope + 'Nodes';
            const editAt = cfg => (scope === 'breach' ? cfg.breach.nodeOverrides : cfg[group])[id];
            if (JSON.stringify(editAt(previous)) !== JSON.stringify(editAt(result.data.config))) drafts.delete(key);
          }
          bsToast(t.saved + ' · ' + result.data.affectedCount, 'ok');
          modal.close();
          await refresh();
        } finally {
          writing = preview.disabled = close.disabled = false;
        }
      };
      close.onclick = () => modal.close();
      const dismiss = () => modal.close();
      signal.addEventListener('abort', dismiss, { once: true });
      modal.onclose = () => { signal.removeEventListener('abort', dismiss); modal.remove(); };
      modal.showModal();
    }
  }

  function settings(host, config, branches, fields, refresh) {
    const t = TREE_I18N[lang], edit = TREE_EDIT_I18N[lang];
    const form = document.createElement('form');
    const rewards = config.rewardTuning;
    const input = (key, label, value, min, max, step = 1) =>
      `<label>${label}<input type="number" name="${key}" min="${min}" max="${max}" step="${step}" value="${value}" required></label>`;
    form.innerHTML = `<div class="breach-grid">
      ${branches.map(b => input('cap' + b.index, t.points + ' · ' + t.branchNames[b.index] + ' · ' + b.nodeCount + ' ' + t.nodeCount,
        config.branchPointCaps[b.index] ?? b.vanillaCap, 0, b.nodeCount)).join('')}
      ${input('power', t.power + ' ×', config.globalNodePowerMultiplier, .1, 10, 'any')}</div>
      <label class="breach-rewards"><input type="checkbox" class="bs-toggle" name="enabled" ${rewards.enabled ? 'checked' : ''}> ${t.rewards}</label>
      <fieldset class="breach-grid">
        <label>${t.rewardFields[0]}<select name="${fields[0]}">${[0,4,5,6].map(v =>
          `<option value="${v}" ${v === rewards[fields[0]] ? 'selected' : ''}>${v || t.off}</option>`).join('')}</select></label>
        ${fields.slice(1).map((k,i) => input(k, t.rewardFields[i+1], rewards[k], i === 3 ? -1 : 0,
          i < 2 ? 10 : 100, i < 2 ? 1 : 'any')).join('')}
      </fieldset><div class="breach-save"><p>${t.rewardNote}</p><button class="btn primary">${edit.save}</button></div>`;
    host.append(form);
    const controls = form.elements;
    const sync = () => { form.querySelector('fieldset').disabled = !controls.enabled.checked; };
    controls.enabled.onchange = sync;
    sync();
    form.onsubmit = e => {
      e.preventDefault();
      const rewardTuning = { enabled: controls.enabled.checked };
      for (const key of fields) rewardTuning[key] = Number(controls[key].value);
      const body = { branchPointCaps: {}, globalNodePowerMultiplier: controls.power.valueAsNumber, rewardTuning };
      for (const b of branches) body.branchPointCaps[b.index] = controls['cap' + b.index].valueAsNumber;
      write(form.querySelector('button'), 'breach/save', body, 'breach/settings', refresh);
    };
  }

  function editor(host, { tree, item, before, edit, preview, refresh, signal, enablers }) {
    const t = TREE_EDIT_I18N[lang];
    const protectedStat = (id, value) => tree === 'breach' && (enablers.includes(id) || value <= -100);
    const mastery = item.hash != null;
    const type = mastery ? 'mastery' : 'node';
    const target = mastery ? { hash: item.hash } : { tree, graphId: item.graphId };
    const key = [tree, type, item.hash ?? item.graphId].join('/');
    const draft = drafts.get(key) || {
      zeroed: !!edit?.zeroed,
      stats: (edit && !edit.zeroed ? edit.stats : before).map(({ statId, value }) => ({ statId, value }))
    };
    const form = document.createElement('div');
    form.className = 'tree-editor';
    form.innerHTML = `<label><input type="checkbox"> ${mastery ? t.zeroEffect : t.zero}</label>
      <div class="tree-fields">
        <div class="tree-quick">${[.5, 1.5, 2, 3, 5].map(x => `<button class="btn btn-sm" data-scale="${x}">×${x}</button>`).join('')}</div>
        <div class="tree-quick"><button class="btn btn-sm tree-copy">${t.copy}</button><button class="btn btn-sm tree-paste">${t.paste}</button></div>
        <div class="tree-stats"></div>
        <div class="tree-add">
          <input type="search" placeholder="${t.search}" aria-label="${t.search}" autocomplete="off">
          <input type="number" value="1" step="1" aria-label="${t.value}">
        </div>
        <div class="tree-options" hidden></div>
      </div>
      <div class="tree-draft-note" hidden>${t.unsavedHint}</div>
      <div class="tree-actions">
        <button class="btn primary">${t.save}</button>
        <button class="btn">${mastery ? t.resetEffect : t.reset}</button>
      </div>`;
    host.append(form);
    const zero = form.querySelector('[type=checkbox]'), fields = form.querySelector('.tree-fields');
    const rows = form.querySelector('.tree-stats'), options = form.querySelector('.tree-options');
    const draftNote = form.querySelector('.tree-draft-note');
    const [query, amount] = form.querySelectorAll('.tree-add input');
    const [save, undo] = form.querySelectorAll('.tree-actions button');
    const valid = v => Number.isInteger(v) && v >= -2147483648 && v <= 2147483647;
    const savedState = {
      zeroed: !!edit?.zeroed,
      stats: (edit && !edit.zeroed ? edit.stats : before).map(({ statId, value }) => ({ statId, value }))
    };
    const isDraftDirty = () => {
      if (draft.zeroed !== savedState.zeroed) return true;
      if (draft.zeroed) return false;
      if (draft.stats.length !== savedState.stats.length) return true;
      return draft.stats.some((s, i) => s.statId !== savedState.stats[i].statId || s.value !== savedState.stats[i].value);
    };
    const syncDraftNote = () => {
      if (draftNote) draftNote.hidden = !isDraftDirty();
    };
    let previewTimer, generation = 0;
    form.querySelector('.tree-copy').onclick = () => {
      if (!draft.stats.length || draft.stats.some(s => !valid(s.value))) return bsToast(t.required, 'warn');
      clipboard = structuredClone(draft.stats);
      document.querySelectorAll('.tree-paste').forEach(b => b.disabled = false);
      bsToast(t.copied, 'ok');
    };
    const paste = form.querySelector('.tree-paste');
    paste.disabled = !clipboard;
    paste.onclick = () => {
      draft.stats = structuredClone(clipboard);
      render();
      update();
    };
    for (const button of form.querySelectorAll('[data-scale]')) button.onclick = () => {
      const scaled = draft.stats.map(({ statId, value }) => ({
        statId, value: value == null || protectedStat(statId, value) ? value : Math.sign(value) * Math.round(Math.abs(value) * Number(button.dataset.scale))
      }));
      if (!scaled.every(s => valid(s.value))) return bsToast(t.valid, 'warn');
      draft.stats = scaled;
      render();
      update();
    };
    function update() {
      if (isDraftDirty()) drafts.set(key, draft);
      else drafts.delete(key);
      syncDraftNote();
      fields.hidden = draft.zeroed;
      clearTimeout(previewTimer);
      const token = ++generation;
      if (draft.zeroed || !draft.stats.length) return preview([]);
      if (!draft.stats.every(s => valid(s.value))) return preview(draft.stats);
      previewTimer = setTimeout(async () => {
        if (!form.isConnected || signal.aborted) return;
        const res = await apiRequest('/api/trees/format?lang=' + lang, {
          method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(draft.stats), signal
        }, () => token === generation && form.isConnected);
        if (res.ok && token === generation) preview(res.data.stats);
      }, 140);
    }
    function breachClampInfo(statId, value) {
      if (tree !== 'breach') return null;
      const rule = BREACH_STAT_CLAMPS[statId];
      if (!rule) return null;
      const num = Number.isFinite(value) ? value : 0;
      if (rule.kind === 'mutCur') {
        const over = num > rule.max;
        return { warn: over, text: over ? t.clampMutCurWarn : t.clampMutCurHint };
      }
      if (rule.kind === 'mutUniq') {
        const over = num > rule.max;
        return { warn: over, text: over ? t.clampMutUniqWarn : t.clampMutUniqHint };
      }
      if (rule.kind === 'ilvl') {
        return { warn: false, text: t.clampIlvlHint };
      }
      const over = num > rule.max;
      return { warn: over, text: over ? t.clampWarn(rule.max) : t.clampHint(rule.max) };
    }
    function render() {
      rows.replaceChildren();
      for (const stat of draft.stats) {
        const row = document.createElement('div');
        row.innerHTML = `<span></span><input type="number" step="1"><button class="btn ghost" title="${t.remove}">×</button>`;
        row.firstChild.textContent = stat.statId;
        const input = row.querySelector('input');
        input.setAttribute('aria-label', stat.statId);
        input.value = stat.value ?? '';
        let hintEl = null;
        const syncClampHint = () => {
          const info = breachClampInfo(stat.statId, stat.value);
          if (!info) return;
          if (!hintEl) {
            hintEl = document.createElement('div');
            hintEl.className = 'tree-clamp-hint';
            row.append(hintEl);
          }
          hintEl.textContent = info.text;
          hintEl.classList.toggle('is-warn', !!info.warn);
          input.classList.toggle('is-warn', !!info.warn);
        };
        const syncInput = () => {
          stat.value = Number.isFinite(input.valueAsNumber) ? input.valueAsNumber : null;
          syncClampHint();
          update();
        };
        input.oninput = syncInput;
        input.onchange = syncInput;
        row.lastChild.onclick = () => {
          draft.stats.splice(draft.stats.indexOf(stat), 1);
          render();
          update();
        };
        syncClampHint();
        rows.append(row);
      }
    }
    zero.checked = fields.hidden = draft.zeroed;
    zero.onchange = () => { draft.zeroed = zero.checked; update(); };
    render();
    syncDraftNote();
    if (drafts.has(key)) update();

    let timer, sequence = 0;
    function close() {
      clearTimeout(timer);
      if (timer === pendingSearch) pendingSearch = null;
      ++sequence;
      options.hidden = true;
      options.replaceChildren();
    }
    query.onkeydown = e => { if (e.key === 'Escape') close(); };
    query.oninput = () => {
      close();
      const q = query.value.trim(), token = sequence;
      if (!q) return;
      clearTimeout(pendingSearch);
      pendingSearch = timer = setTimeout(async () => {
        if (signal.aborted || !form.isConnected) return;
        const res = await apiRequest('/api/trees/stats/search?q=' + encodeURIComponent(q) + '&limit=30&lang=' + lang, { signal });
        if (!res.ok || token !== sequence || !form.isConnected) return;
        options.hidden = false;
        if (!res.data.stats.length) options.textContent = t.empty;
        for (const { statId, text } of res.data.stats) {
          const button = document.createElement('button');
          button.title = t.add;
          button.textContent = '+ ' + statId + (text ? '\n' + text : '');
          button.onclick = () => {
            const value = amount.valueAsNumber;
            if (!valid(value)) return bsToast(t.valid, 'warn');
            draft.stats.push({ statId, value });
            query.value = '';
            close();
            render();
            update();
          };
          options.append(button);
        }
      }, 240);
    };
    save.onclick = () => {
      const inputs = rows.querySelectorAll('input[type=number]');
      inputs.forEach((inp, idx) => {
        if (draft.stats[idx]) draft.stats[idx].value = Number.isFinite(inp.valueAsNumber) ? inp.valueAsNumber : null;
      });
      const { zeroed, stats } = draft;
      if (!zeroed && !stats.length) return bsToast(t.required, 'warn');
      if (!zeroed && !stats.every(s => valid(s.value))) return bsToast(t.valid, 'warn');
      return write(save, type + '/save', { ...target, zeroed, stats: zeroed ? [] : stats }, key, refresh);
    };
    undo.onclick = () => write(undo, type + '/reset', target, key, refresh);
  }

  return function mountAdminTrees(tree, target, persist) {
    if (persist && tree) bsStorage.setSubtab(ADMIN_SUBTABS_KEY, 'trees', tree);
    studioSignal.addEventListener('abort', () => clearTimeout(pendingSearch), { once: true });
    return mountTrees($('panelTrees'), {
      tree, target, lang, storage: ADMIN_SUBTABS_KEY, signal: studioSignal, request: apiRequest, admin: { editor, reset, tools, settings }
    });
  };
})();
