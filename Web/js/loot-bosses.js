const bossEditor = (() => {
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  const route = '/api/loot/bosses/';
  const drafts = new Map();
  let bosses = [], selected, uber = false, serial = 0;
  const mode = () => uber ? selected.uber : selected.normal;
  const key = () => selected.bossKey + (uber ? '|uber' : '|normal');
  const short = b => b.bossKey.split('/').pop();
  const active = () => studioNav.currentView() === 'loot' && lootActiveSub === 'bosses';
  const post = (path, body) => apiRequest(route + path, {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body)
  });
  const pct = n => n.toLocaleString(lang, { maximumFractionDigits: 4 }) + '%';

  function badge(sources) {
    if (!sources?.length) return '';
    const names = [...new Set(sources.map(s => s.bossName))];
    const label = tr('Дроп босса', 'Boss drop');
    const tip = sources.map(s => s.bossName + (s.isUber ? ' · Uber' : ' · Normal')).join('\n');
    return ` <span class="boss-source" title="${esc(tip)}">${label} · ${esc(names[0])}${names.length > 1 ? ' +' + (names.length - 1) : ''}</span>`;
  }

  function localize() {
    $('lSubBosses').textContent = tr('Боссы', 'Bosses');
    const search = $('bossSearch');
    search.placeholder = tr('Найти босса или предмет', 'Search boss or item');
    search.setAttribute('aria-label', search.placeholder);
    search.oninput = list;
    if (selected) render();
  }

  let focusKey;
  async function focus(value) {
    focusKey = value;
    $('bossSearch').value = '';
    await load();
  }

  async function load() {
    if (!active()) return;
    const version = ++serial;
    const res = await apiRequest(route + 'catalog', { signal: bsView('loot') }, () => version === serial);
    if (!res.ok || !active() || version !== serial) return;
    bosses = res.data.bosses.filter(b => b.normal || b.uber).sort((a, b) =>
      Number(b.modified) - Number(a.modified) || a.displayName.localeCompare(b.displayName));
    if (focusKey) {
      selected = bosses.find(b => b.bossKey === focusKey.split('|')[0]);
      uber = focusKey.endsWith('|uber');
      focusKey = null;
    }
    selected = bosses.find(b => b.bossKey === selected?.bossKey) || bosses.find(b => short(b) === 'TheShaperBoss') || bosses[0];
    if (selected) { if (!mode()) uber = !uber; render(); }
    else $('bossEditor').textContent = tr('Нет доступных таблиц', 'No tables available');
  }

  function list() {
    const q = $('bossSearch').value.trim().toLowerCase();
    const root = $('bossList');
    root.innerHTML = bosses.map((b, i) => {
      if (q && !(b.displayName + ' ' + short(b)).toLowerCase().includes(q) &&
        ![b.normal, b.uber].some(m => m?.pools.some(p => p.rows.some(r => r.name.toLowerCase().includes(q))))) return '';
      return `<button type="button" data-boss="${i}" aria-pressed="${b === selected}">
        ${b.modified ? '<span class="mod-tag">' + tr('Изм.', 'Edited') + '</span>' : ''}
        ${esc(b.displayName)}<small>${esc(short(b))}${b.uber ? ' · Uber' : ''}</small></button>`;
    }).join('') || tr('Ничего не найдено', 'No matches');
    root.onclick = e => {
      const button = e.target.closest('[data-boss]');
      if (!button) return;
      selected = bosses[button.dataset.boss];
      if (!mode()) uber = !uber;
      render();
    };
  }

  function groupLabel(group) {
    if (group === 'king_unique' || group === 'king_extra') return tr('Особый бросок Короля', 'Special King roll');
    if (group === 'optional_fragment') return tr('Фрагменты · один бросок', 'Fragments · one roll');
    if (group === 'area_quantity') return tr('Количество в области ×1', 'Area quantity ×1');
    if (group === 'vaal_aspect') return tr('Аспект ваал', 'Vaal aspect');
    if (group === 'encounter') return tr('Награды встречи', 'Encounter rewards');
    if (group.endsWith('_fragment')) return tr('Фрагменты', 'Fragments');
    if (group.endsWith('_unique')) return tr('Выбор награды', 'Reward selection');
    return group === 'uber_independent' ? tr('Награды Uber', 'Uber rewards') : tr('Дополнительные награды', 'Additional rewards');
  }

  function render() {
    list();
    const current = $('bossList').querySelector('[aria-pressed=true]');
    if (current) $('bossList').scrollTop = current.offsetTop - $('bossList').offsetTop - 60;
    const root = $('bossEditor'), data = mode(), rule = drafts.get(key()) || data.rule;
    const rows = data.pools.flatMap(p => p.rows);
    const reset = tr('Сбросить', 'Reset');
    const heading = tr('Защита от невезения', 'Bad luck protection');
    root.innerHTML = `<div class="boss-head">
      <strong>${esc(selected.displayName)}</strong>
      ${['Normal', 'Uber'].map((name, i) => `<button class="btn sm ${uber === !!i ? 'primary' : ''}" data-mode="${i}" ${selected[name.toLowerCase()] ? '' : 'disabled'}>${name}</button>`).join('')}
      <button class="btn danger sm" data-reset>${tr('Сбросить босса', 'Reset boss')}</button>
      <button class="btn primary sm" data-save>${tr('Сохранить', 'Save')}</button>
    </div>
    <div class="boss-body">
      <div class="boss-pity">
        <label><input type="checkbox" class="bs-toggle" data-enable> ${heading}</label>
        <label>${tr('Цель', 'Target')}<select data-target>${data.pityTargets.map(id =>
          `<option value="${esc(id)}">${esc(rows.find(r => r.itemId === id).name)}</option>`).join('')}</select></label>
        <label>${tr('Режим', 'Mode')}<select data-pity-mode><option value="guarantee">${tr('Гарантия на N-м убийстве', 'Guarantee on kill N')}</option>
          <option value="ramp">${tr('Плавный рост до 100%', 'Ramp to 100%')}</option></select></label>
        <label>${tr('Убийств', 'Kills')}<input type="number" data-limit min="1" max="500" required></label>
      </div>
      <details><summary>${tr('Счётчики игроков', 'Player counters')}</summary><div data-counts></div></details>
      <p>${tr('Вес задаёт долю в пуле. Шанс задаётся от 0 до 1. Защита действует отдельно от веса.', 'Weights set pool shares. Enter chances from 0 to 1. Protection applies separately from weights.')}</p>
      <table><thead><tr><th>${tr('Предмет', 'Item')}</th><th>${tr('База', 'Base')}</th><th>${tr('Было', 'Before')}</th>
        <th>${tr('Новое значение', 'New value')}</th><th>${tr('Стало', 'After')}</th><th></th></tr></thead>
      ${data.pools.map(p => `<tbody><tr><th colspan="6">${groupLabel(p.group)} · ${p.type === 'weighted' ? tr('вес', 'weight') : tr('шанс', 'chance')}</th></tr>
        ${p.rows.map(r => `<tr><td title="${esc(r.itemId)}">${esc(r.name)}</td><td>${r.weight}</td><td>${pct(r.beforePct)}</td>
        <td><input type="number" required min="0" max="${p.type === 'weighted' ? 1e9 : 1}" step="any" class="input-sm" aria-label="${esc(r.name)}"
          value="${rule.itemWeightOverrides[r.rowKey] ?? r.weight}"></td><td data-after></td>
        <td><button class="btn sm" data-zero>×0</button> <button class="btn sm" data-stock="${r.weight}">${reset}</button></td></tr>`).join('')}</tbody>`).join('')}
      </table>
    </div>`;
    const get = selector => root.querySelector(selector);
    const enabled = get('[data-enable]'), target = get('[data-target]'), limit = get('[data-limit]'), type = get('[data-pity-mode]');
    enabled.checked = rule.pityEnabled;
    target.value = rule.pityTargetItem || data.pityTargets[0];
    limit.value = rule.pityDryKillsThreshold;
    type.value = rule.pityMode;
    const inputs = [...root.querySelectorAll('tbody input')];
    function update(dirty) {
      for (const control of [target, type, limit]) control.disabled = !enabled.checked;
      let index = 0;
      const weights = {};
      for (const pool of data.pools) {
        const values = pool.rows.map((r, i) => Number(inputs[index + i].value));
        const total = pool.type === 'weighted' ? values.reduce((a, b) => a + b, 0) : 1;
        let left = 1;
        pool.rows.forEach((row, i) => {
          const field = inputs[index++], line = field.closest('tr');
          const chance = total ? Math.min(left, values[i] / total) : 0;
          if (pool.group === 'optional_fragment') left -= chance;
          line.querySelector('[data-after]').textContent = pct(100 * chance);
          line.classList.toggle('changed', row.weight !== values[i]);
          if (row.weight !== values[i]) weights[row.rowKey] = values[i];
        });
      }
      if (dirty) {
        const draft = { itemWeightOverrides: weights, pityEnabled: enabled.checked,
          pityTargetItem: target.value, pityDryKillsThreshold: Number(limit.value), pityMode: type.value };
        if (get(':invalid')) draft.invalid = true;
        if (!draft.invalid && !draft.pityEnabled && !data.rule.pityEnabled && rows.every(r => (weights[r.rowKey] ?? r.weight) === r.value))
          drafts.delete(key());
        else drafts.set(key(), draft);
        studioNav.refresh('loot');
      }
      get('[data-save]').disabled = !drafts.has(key()) || !!get(':invalid');
    }
    root.oninput = () => update(true);
    update(false);
    root.onclick = async e => {
      const btn = e.target.closest('button');
      if (!btn) return;
      if (btn.hasAttribute('data-mode')) { uber = btn.dataset.mode === '1'; render(); return; }
      if (btn.matches('[data-stock],[data-zero]')) {
        btn.closest('tr').querySelector('input').value = btn.dataset.stock ?? 0;
        update(true);
        return;
      }
      if (!btn.matches('[data-save],[data-reset]')) return;
      const id = key(), draft = drafts.get(id), resetBoss = btn.hasAttribute('data-reset');
      const body = { bossKey: selected.bossKey, isUber: uber, rule: draft };
      if (resetBoss && !await bsConfirm(tr('Сбросить таблицу и защиту выбранного режима? Счётчики сохранятся.', 'Reset this mode and its protection? Counters will be kept.'))) return;
      btn.disabled = true;
      const res = await post(resetBoss ? 'reset' : 'save', body);
      btn.disabled = false;
      if (!res.ok) return;
      if (drafts.get(id) === draft) drafts.delete(id);
      studioNav.refresh('loot');
      bsToast(resetBoss ? tr('Таблица сброшена', 'Table reset') : tr('Таблица сохранена', 'Table saved'));
      await load();
    };
    const details = get('details');
    details.ontoggle = () => { if (details.open) counters(get('[data-counts]')); };
  }

  async function counters(node) {
    if (!active()) return;
    const res = await apiRequest(route + 'pity', { signal: bsView('loot') });
    if (!res.ok || !node.isConnected) return;
    const rows = res.data.counters.filter(c => c.key.bossKey === selected.bossKey && c.key.isUber === uber);
    const reset = tr('Сбросить', 'Reset');
    node.innerHTML = (rows.length ? `<table><thead><tr><th>${tr('Аккаунт', 'Account')}</th><th>${tr('Лига', 'League')}</th>
      <th>${tr('Цель', 'Target')}</th><th>${tr('Без дропа', 'Dry kills')}</th><th></th></tr></thead><tbody>
      ${rows.map(({ key: k, dryKills }, i) => `<tr><td>${esc(k.account)}</td><td>${esc(k.league)}</td><td>${esc(k.targetItem.split('/').pop())}</td>
        <td>${dryKills}</td><td><button class="btn sm" data-counter="${i}">${reset}</button></td></tr>`).join('')}</tbody></table>`
      : tr('Нет счётчиков для этого режима', 'No counters for this mode')) +
      ` <button class="btn sm danger" data-counter="all">${tr('Сбросить у всех боссов', 'Reset for all bosses')}</button>`;
    node.onclick = async e => {
      const id = e.target.dataset.counter;
      if (!id) return;
      const all = id === 'all';
      if (!await bsConfirm(all ? tr('Сбросить счётчики всех игроков для всех боссов?', 'Clear all player counters for every boss?')
        : tr('Сбросить этот счётчик?', 'Clear this counter?'))) return;
      if ((await post('pity/reset', all ? { all } : { key: rows[id].key })).ok && node.isConnected) await counters(node);
    };
  }
  async function saveDrafts() {
    if ([...drafts.values()].some(d => d.invalid)) {
      bsToast(tr('Проверьте значения в таблицах боссов', 'Check boss table values'), 'warn');
      return false;
    }
    for (const [id, draft] of [...drafts]) {
      const [bossKey, difficulty] = id.split('|');
      if (!(await post('save', { bossKey, isUber: difficulty === 'uber', rule: draft })).ok) return false;
      if (drafts.get(id) === draft) drafts.delete(id);
    }
    await load();
    return true;
  }
  function discard() {
    drafts.clear();
    if (selected && active()) render();
  }
  return { load, localize, badge, focus, saveDrafts, discard, get dirty() { return drafts.size; } };
})();
