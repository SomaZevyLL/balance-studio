'use strict';

const TREE_EDIT_I18N = {
  ru: {
    save: 'Сохранить', reset: 'Сбросить узел', resetEffect: 'Сбросить эффект', resetTree: 'Сбросить дерево',
    confirm: 'Сбросить все правки выбранного дерева?', include: 'Эффекты мастерства тоже будут сброшены.',
    zero: 'Обнулить характеристики узла', zeroEffect: 'Обнулить характеристики эффекта', remove: 'Удалить',
    search: 'Найти характеристику', value: 'Значение', add: 'Добавить', empty: 'Ничего не найдено',
    valid: 'Укажите целое число от −2147483648 до 2147483647.', required: 'Добавьте характеристику или включите обнуление.',
    saved: 'Изменения сохранены', cleared: 'Исходные значения восстановлены', pending: 'Сохранение…'
  },
  en: {
    save: 'Save', reset: 'Reset node', resetEffect: 'Reset effect', resetTree: 'Reset tree',
    confirm: 'Reset all edits for the selected tree?', include: 'Mastery effects will also be reset.',
    zero: 'Zero node stats', zeroEffect: 'Zero effect stats', remove: 'Remove',
    search: 'Find a stat', value: 'Value', add: 'Add', empty: 'No results',
    valid: 'Enter an integer from −2147483648 to 2147483647.', required: 'Add a stat or select zero stats.',
    saved: 'Changes saved', cleared: 'Original values restored', pending: 'Saving…'
  }
};

const mountAdminTrees = (() => {
  const drafts = new Map();
  let writing = false;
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

  function editor(host, { tree, item, before, edit, preview, refresh, signal }) {
    const t = TREE_EDIT_I18N[lang];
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
        <div class="tree-stats"></div>
        <div class="tree-add">
          <input type="search" placeholder="${t.search}" aria-label="${t.search}" autocomplete="off">
          <input type="number" value="1" step="1" aria-label="${t.value}">
        </div>
        <div class="tree-options" hidden></div>
      </div>
      <div class="tree-actions">
        <button class="btn primary">${t.save}</button>
        <button class="btn">${mastery ? t.resetEffect : t.reset}</button>
      </div>`;
    host.append(form);
    const zero = form.querySelector('[type=checkbox]'), fields = form.querySelector('.tree-fields');
    const rows = form.querySelector('.tree-stats'), options = form.querySelector('.tree-options');
    const [query, amount] = form.querySelectorAll('.tree-add input');
    const [save, undo] = form.querySelectorAll('.tree-actions button');
    const valid = v => Number.isInteger(v) && v >= -2147483648 && v <= 2147483647;
    function update() {
      drafts.set(key, draft);
      fields.hidden = draft.zeroed;
      preview(draft.zeroed ? [] : draft.stats);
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
        input.oninput = () => {
          stat.value = Number.isFinite(input.valueAsNumber) ? input.valueAsNumber : null;
          update();
        };
        row.lastChild.onclick = () => {
          draft.stats.splice(draft.stats.indexOf(stat), 1);
          render();
          update();
        };
        rows.append(row);
      }
    }
    zero.checked = fields.hidden = draft.zeroed;
    zero.onchange = () => { draft.zeroed = zero.checked; update(); };
    render();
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
      tree, target, lang, storage: ADMIN_SUBTABS_KEY, signal: studioSignal, request: apiRequest, admin: { editor, reset }
    });
  };
})();
