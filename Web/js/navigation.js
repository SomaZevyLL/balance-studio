// Session-only navigation. Never store form values or request URLs in browser storage.
const studioNav = (() => {
  const positions = new Map();
  const saved = new Map();
  const handlers = new Map();
  let busy = false;
  const readers = {
    leagues: () => leaguesDraft,
    gems: () => currentGemDetail && collectOverride(false),
    uniques: () => currentUniqueState && collectUniqueOverride(),
    affliction: () => readAffliction(),
    idols: () => collectIdolConfig(),
    awakened: () => Array.from($('panelAwakened').querySelectorAll('input'), el => el.type === 'checkbox' ? el.checked : el.value),
    loot: () => collectLootConfig(),
    exciting: () => collectExcitingConfig(),
    difficulty: () => difficultyPayload('difficulty'),
    campaign: () => difficultyPayload('campaign'),
    fastcampaign: () => readFastCampaign(),
    skipcampaign: () => readSkipCampaignPayload(),
    access: () => ({ ...accessDraft, portalPort: $('aPortalPort').value })
  };

  function register(view, opts) {
    if (!view || !opts) return;
    handlers.set(view, opts);
  }
  const tabs = () => [...document.querySelectorAll('#studioHeader .tab')];
  const active = () => document.querySelector('#studioHeader .tab.active');
  const tr = (ru, en) => lang === 'ru' ? ru : en;
  const draft = () => tr('Не сохранено', 'Unsaved');
  let items = [], matches = [], index = 0;

  const views = () => [...document.querySelectorAll('.view-btn')];
  const currentView = () => document.querySelector('main > section:not(.hidden) .view-btn.active')?.dataset.open || active()?.dataset.tab;

  function baseline(tab, read) {
    if (read) readers[tab] = read;
    saved.set(tab, JSON.stringify(readers[tab]()));
    refresh(tab);
  }

  const suspended = new Map();
  const changedHere = tab => saved.has(tab) && saved.get(tab) !== JSON.stringify(readers[tab]());

  // Keep the saved baseline together with each edited item. A new selection
  // should not silently replace either the form or its original comparison.
  function editor(tab, id) {
    const edits = new Map();
    suspended.set(tab, edits);
    return {
      park(key, data) {
        if (key && changedHere(tab)) {
          let payload = null;
          try { if (readers[tab]) payload = JSON.parse(JSON.stringify(readers[tab]())); } catch {}
          edits.set(key, { data, payload, restore: captureFields(id), baseline: saved.get(tab) });
        }
        saved.delete(tab);
      },
      take(key, render) {
        const edit = edits.get(key);
        if (!edit) return false;
        edits.delete(key);
        render(edit.data);
        edit.restore();
        saved.set(tab, edit.baseline);
        refresh(tab);
        return true;
      },
      entries() { return [...edits.entries()]; },
      remove(key) { edits.delete(key); refresh(tab); },
      count() { return edits.size; },
      clear() { edits.clear(); saved.delete(tab); },
      has(key, selected = false) { return edits.has(key) || selected && changedHere(tab); }
    };
  }

  function countDiffs(a, b) {
    if (Object.is(a, b)) return 0;
    if (a == null || b == null || typeof a !== 'object' || typeof b !== 'object') return 1;
    if (Array.isArray(a) || Array.isArray(b)) {
      if (!Array.isArray(a) || !Array.isArray(b)) return 1;
      const len = Math.max(a.length, b.length);
      let c = 0;
      for (let i = 0; i < len; i++) c += i >= a.length || i >= b.length ? 1 : countDiffs(a[i], b[i]);
      return c;
    }
    const keys = new Set([...Object.keys(a), ...Object.keys(b)]);
    let c = 0;
    for (const k of keys) c += countDiffs(a[k], b[k]);
    return c;
  }

  function dirtyCount(tab) {
    if (tab === 'challenges') {
      if (typeof chSubTab === 'string') {
        if (chSubTab === 'ladder') return ladderDirty ? 1 : 0;
        if (chSubTab === 'builder' || chSubTab === 'milestones') return chDirty ? 1 : 0;
        return 0;
      }
      return (chDirty ? 1 : 0) + (ladderDirty ? 1 : 0);
    }
    let count = suspended.get(tab)?.size || 0;
    if (saved.has(tab) && readers[tab]) {
      try {
        const base = JSON.parse(saved.get(tab));
        const curr = JSON.parse(JSON.stringify(readers[tab]()));
        count += countDiffs(base, curr);
      } catch {
        if (changedHere(tab)) count += 1;
      }
    }
    if (tab === 'loot') count += lootItemDrafts.size + lootUniqueDrafts.size + bossEditor.dirty;
    if (tab === 'gamba') count += Object.values(gambaRowDrafts).reduce((n, m) => n + m.size, 0);
    if (tab === 'idols') count += idolModDrafts.size;
    return count;
  }

  function syncUnsavedBar() {
    const bar = $('bsUnsavedBar');
    if (!bar) return;
    const view = currentView();
    if (!view || (view === 'challenges' && typeof chSubTab === 'string' && !['ladder', 'builder', 'milestones'].includes(chSubTab))) {
      bar.classList.add('hidden');
      return;
    }
    const isDirtyHere = view === 'challenges' ? dirtyCount('challenges') > 0 : dirty(view);
    const count = isDirtyHere ? Math.max(1, dirtyCount(view)) : 0;
    bar.classList.toggle('hidden', count === 0);
    $('bsUnsavedCount').textContent = String(count);
  }

  function setBarBusy(flag) {
    busy = flag;
    if ($('btnUnsavedSave')) $('btnUnsavedSave').disabled = flag;
    if ($('btnUnsavedDiscard')) $('btnUnsavedDiscard').disabled = flag;
  }

  async function discard(view = currentView()) {
    if (!view || busy) return;
    setBarBusy(true);
    try {
      const reg = handlers.get(view);
      if (typeof reg?.discard === 'function') {
        await reg.discard();
      } else if (view === 'gems') { gemEdits.clear(); if (selectedId) await selectGem(selectedId, true); }
      else if (view === 'awakened' && awkData) renderAwakened();
      else if (view === 'uniques') { uniqueEdits.clear(); if (selectedUniqueKey) await selectUnique(selectedUniqueKey, true); }
      else if (view === 'idols' && idolCatalogData) {
        idolModDrafts.clear();
        fillIdolConfigInputs(idolCatalogData.config || {});
        renderIdolPreview();
        renderIdolModList();
        baseline('idols');
      }
      else if (view === 'affliction') await loadAffliction(true);
      else if (view === 'loot') {
        lootItemDrafts.clear();
        lootUniqueDrafts.clear();
        fillLootInputs(lootConfig);
        baseline('loot');
        await fetchLootCatalog();
      }
      else if (view === 'exciting') { fillExcitingInputs(excitingConfig); baseline('exciting'); }
      else if (view === 'gamba') {
        clearGambaDrafts();
        fillGambaForm(gambaConfig);
        baseline('gamba', collectGambaForm);
        loadGambaCatalog(gambaSubTab);
      }
      else if (view === 'leagues' && leaguesData) {
        leaguesDraft = cloneLeaguesConfig(leaguesData.config);
        renderLeaguesAll();
        baseline('leagues');
      }
      else if (view === 'difficulty' || view === 'campaign') await loadDifficulty(view);
      else if (view === 'skipcampaign') await loadSkipCampaign();
      else if (view === 'fastcampaign') await loadFastCampaign(true);
      else if (view === 'challenges') {
        if (chSubTab === 'ladder') await loadLadderState();
        else if (chSubTab === 'builder' || chSubTab === 'milestones') await loadChallenges();
      }
      else if (view === 'access' && accessData) setAccessConfig(accessData);
    } finally {
      setBarBusy(false);
      refresh(view);
      syncUnsavedBar();
    }
  }

  async function save(view = currentView()) {
    if (!view || busy) return;
    setBarBusy(true);
    try {
      const reg = handlers.get(view);
      if (typeof reg?.save === 'function') {
        await reg.save();
      } else if (view === 'gems') await saveGem(false);
      else if (view === 'awakened') $('btnSaveAwk')?.click();
      else if (view === 'uniques') await saveUnique(false);
      else if (view === 'idols') await saveIdolConfig();
      else if (view === 'affliction') await loadAffliction(true, 'save');
      else if (view === 'loot') $('btnSaveLoot')?.click();
      else if (view === 'exciting') $('btnSaveExc')?.click();
      else if (view === 'gamba') await saveGamba();
      else if (view === 'leagues') await saveLeagues();
      else if (view === 'difficulty') await saveDifficulty('difficulty');
      else if (view === 'campaign') await saveDifficulty('campaign');
      else if (view === 'skipcampaign') await saveSkipCampaignConfig();
      else if (view === 'fastcampaign') $('fcSave')?.click();
      else if (view === 'challenges') {
        if (chSubTab === 'ladder') await saveLadderConfig();
        else if (chSubTab === 'builder' || chSubTab === 'milestones') await saveChallenges();
      }
      else if (view === 'access') await saveAccess();
    } finally {
      setBarBusy(false);
      refresh(view);
      syncUnsavedBar();
    }
  }

  function dirty(tab) {
    if (tab === 'challenges') return chDirty || ladderDirty;
    if (tab === 'loot' && (lootItemDrafts.size || lootUniqueDrafts.size || bossEditor.dirty)) return true;
    if (tab === 'gamba' && Object.values(gambaRowDrafts).some(m => m.size)) return true;
    if (tab === 'idols' && idolModDrafts.size) return true;
    return !!suspended.get(tab)?.size || changedHere(tab);
  }

  function refresh(tab) {
    const sub = views().find(b => b.dataset.open === tab);
    const page = sub?.closest('section')?.dataset.page || tab;
    const button = tabs().find(b => b.dataset.tab === page);
    if (!button) return;
    let changed = dirty(tab);
    if (suspended.has(tab)) {
      const row = $(tab === 'gems' ? 'gemList' : 'uniqueList').querySelector('.gem-item.selected');
      row?.classList.toggle('has-draft', changedHere(tab));
    }
    if (tab === 'challenges') {
      $('chSubBtnLadder').classList.toggle('has-draft', ladderDirty);
      $('chSubBtnBuilder').classList.toggle('has-draft', chDirty);
      $('chSubBtnMilestones')?.classList.toggle('has-draft', chDirty);
    }
    if (sub) {
      sub.classList.toggle('has-draft', changed);
      label(sub);
      changed = !!sub.parentElement.querySelector('.has-draft');
    }
    button.classList.toggle('has-draft', changed);
    label(button);
    syncUnsavedBar();
  }

  const tabText = b => (b.querySelector('.tab-label')?.textContent || b.textContent).trim();

  function label(button) {
    const changed = button.classList.contains('has-draft');
    button.title = changed ? draft() : '';
    button.setAttribute('aria-label', tabText(button) + (changed ? ' · ' + draft() : ''));
    button.setAttribute('aria-pressed', button.classList.contains('active'));
  }

  function activate(tab, previous, resetScroll = false) {
    [...tabs(), ...views()].forEach(label);
    const targetY = (resetScroll || previous === tab) ? 0 : (positions.get(tab) || 0);
    window.scrollTo(0, targetY);
    if (targetY === 0) {
      requestAnimationFrame(() => { if (window.scrollY > 0) window.scrollTo(0, 0); });
    }
    syncUnsavedBar();
  }

  function localize() {
    for (const button of views()) {
      button.textContent = T()[button.dataset.label];
      const parent = button.closest('section').dataset.page;
      button.parentElement.setAttribute('aria-label', tabText(tabs().find(b => b.dataset.tab === parent)));
      label(button);
    }
    tabs().forEach(label);
    $('studioFindLabel').textContent = tr('Быстрый переход', 'Quick jump');
    $('jumpTitle').textContent = $('studioFindLabel').textContent;
    $('jumpQuery').placeholder = tr('Вкладка или раздел текущей страницы…', 'Tab or section on this page…');
    $('jumpQuery').setAttribute('aria-label', $('jumpQuery').placeholder);
    $('jumpKeys').textContent = tr('↑ ↓ выбор · Enter открыть', '↑ ↓ select · Enter open');
    $('langBtn').title = tr('Переключить на английский', 'Switch to Russian');
    $('langBtn').textContent = lang.toUpperCase() + ' ⇄ ' + (lang === 'ru' ? 'EN' : 'RU');
  }

  function health() {
    const entries = performance.getEntriesByType('resource');
    if (!entries.length || !('responseStatus' in entries[0])) return;
    const failures = entries.filter(e => e.responseStatus >= 400);
    const failed = failures.length;
    const output = $('jumpHealth');
    output.textContent = 'HTTP 4xx/5xx · ' + failed + ' / ' + entries.length;
    output.title = tr('Ресурсы в буфере браузера с момента загрузки', 'Resources in the browser buffer since page load');
    if (failed) {
      output.title = failures.slice(-10).map(entry => {
        const url = new URL(entry.name);
        const art = url.pathname === '/api/portal/icon' ? url.searchParams.get('art') : '';
        return entry.responseStatus + ' ' + url.pathname + (art ? ' · ' + art : '');
      }).join('\n');
    }
    output.classList.toggle('errors', failed > 0);
  }

  function open() {
    if ($('studioJump').open || document.querySelector('.modal-backdrop:not(.hidden), .auth-overlay:not(.hidden)')) return;
    const page = document.querySelector('main > section:not(.hidden)');
    items = tabs().map(button => {
      const key = button.id.replace('tabBtn', 'tab');
      return {
        title: tabText(button),
        alias: key === 'tabCore'
          ? [CORE_I18N.ru.title, CORE_I18N.en.title, CORE_I18N.ru.content, CORE_I18N.en.content].join(' ')
          : I18N[lang === 'ru' ? 'en' : 'ru'][key],
        hint: button.classList.contains('has-draft') ? draft()
          : button === active() ? tr('Открыта', 'Current') : tr('Вкладка', 'Tab'),
        action: () => { button.focus({ preventScroll: true }); button.click(); }
      };
    });
    for (const button of views()) {
      const group = button.closest('section').dataset.page;
      const parent = tabs().find(b => b.dataset.tab === group);
      const other = I18N[lang === 'ru' ? 'en' : 'ru'];
      items.push({
        title: button.textContent,
        alias: [button.dataset.open === 'affliction' ? 'wildwood charms чармы TWWT That Which Was Taken afflictionrelics' : '', other[button.dataset.label], tabText(parent), other[parent.id.replace('tabBtn', 'tab')]].join(' '),
        hint: button.classList.contains('has-draft') ? draft() : tabText(parent),
        action() { button.click(); button.focus({ preventScroll: true }); }
      });
    }
    for (const tree of ['character', 'atlas', 'breach']) {
      items.push({
        title: TREE_I18N[lang][tree], hint: T().tabTrees,
        alias: TREE_I18N[lang === 'ru' ? 'en' : 'ru'][tree],
        action: () => switchTab('trees', undefined, { tree })
      });
    }
    for (const key of ['Ladder', 'Stats']) {
      const button = $('chSubBtn' + key);
      items.push({
        title: chT()['sub' + key],
        alias: CH_T[lang === 'ru' ? 'en' : 'ru']['sub' + key] + (key === 'Stats' ? ' /bs_stats' : ''),
        hint: tabText($('tabBtnChallenges')),
        action() { switchTab('challenges'); button.click(); }
      });
    }
    for (const el of page.querySelectorAll('.bs-subtabs button:not(#chSubBtnStats):not(#chSubBtnLadder), button.subtab, h3, h4, [data-lgkey]')) {
      const title = el.getAttribute('aria-label') || el.innerText.trim();
      if (!el.offsetWidth || !title) continue;
      const sub = el.matches('button');
      items.push({
        title, hint: active().textContent,
        action() {
          if (sub) { el.click(); window.scrollTo(0, 0); }
          else {
            if (!el.matches('input')) el.tabIndex = -1;
            window.scrollBy(0, el.getBoundingClientRect().top - $('studioHeader').offsetHeight - 22);
          }
          el.focus({ preventScroll: true });
        }
      });
    }
    $('jumpQuery').value = '';
    health();
    $('studioJump').showModal();
    filter();
  }

  function select(next) {
    const list = $('jumpList');
    list.children[index]?.setAttribute('aria-selected', 'false');
    index = next;
    const option = list.children[index];
    option.setAttribute('aria-selected', 'true');
    option.scrollIntoView({ block: 'nearest' });
    $('jumpQuery').setAttribute('aria-activedescendant', option.id);
  }

  function filter() {
    const words = $('jumpQuery').value.toLowerCase().trim().split(/\s+/);
    matches = items.filter(item => {
      const text = [item.title, item.alias, item.hint === draft() ? item.hint : ''].join(' ').toLowerCase();
      return words.every(word => text.includes(word));
    });
    const list = $('jumpList');
    list.replaceChildren();
    $('jumpQuery').removeAttribute('aria-activedescendant');
    if (!matches.length) {
      list.textContent = tr('Ничего не найдено', 'No matches');
      return;
    }
    matches.forEach((item, i) => {
      const row = document.createElement('div');
      row.id = 'jumpOption' + i;
      row.setAttribute('role', 'option');
      row.textContent = item.title;
      const hint = document.createElement('small');
      hint.textContent = item.hint;
      row.append(hint);
      row.onclick = () => choose(i);
      list.append(row);
    });
    select(0);
  }

  function choose(i) {
    const item = matches[i];
    if (!item) return;
    $('studioJump').close();
    item.action();
  }

  function init() {
    // Large item lists can exhaust the browser default before the last tab loads.
    performance.setResourceTimingBufferSize?.(2000);
    $('studioFind').onclick = open;
    $('jumpClose').onclick = () => $('studioJump').close();
    $('studioJump').onclose = () => {
      if ($('studioJump').open) return;
      matches = [];
      items = [];
      $('jumpList').replaceChildren();
    };
    $('jumpQuery').oninput = filter;
    $('jumpQuery').onkeydown = e => {
      if (e.isComposing || !matches.length) return;
      if (e.key === 'Enter') { e.preventDefault(); choose(index); }
      if (e.key === 'ArrowUp' || e.key === 'ArrowDown') {
        e.preventDefault();
        select((index + (e.key === 'ArrowUp' ? -1 : 1) + matches.length) % matches.length);
      }
    };
    document.addEventListener('keydown', e => {
      if ((e.ctrlKey || e.metaKey) && !e.shiftKey && !e.altKey && e.code === 'KeyK') {
        e.preventDefault();
        open();
      }
    });
    // Capture before a dynamic editor replaces the control, compare after its handlers.
    let pendingFrame;
    for (const event of ['input', 'change', 'click']) {
      document.addEventListener(event, e => {
        if (!e.target.closest('main, #chEditModal, #modModal, #craftModModal')) return;
        const tab = currentView();
        if (!saved.has(tab) && tab !== 'challenges') return;
        if (pendingFrame?.tab === tab) cancelAnimationFrame(pendingFrame.id);
        pendingFrame = { tab, id: requestAnimationFrame(() => refresh(tab)) };
      }, true);
    }
    if ($('btnUnsavedDiscard')) $('btnUnsavedDiscard').onclick = () => discard();
    if ($('btnUnsavedSave')) $('btnUnsavedSave').onclick = () => save();
  }

  async function confirmPreset(scope, combined = false) {
    const affected = scope === 'all' ? [...saved.keys(), 'challenges']
      : scope === 'gems' ? ['gems', 'awakened'] : combined ? ['difficulty', 'campaign'] : [scope];
    const changed = scope === 'challenges' ? chDirty : scope === 'ladder' ? ladderDirty : affected.some(dirty);
    return !changed || await bsConfirm(tr('Применение пресета заменит несохранённые изменения. Продолжить?',
      'Applying this preset will replace unsaved changes. Continue?'));
  }

  return { register, editor, dirty, dirtyCount, syncUnsavedBar, discard, save, currentView, confirmPreset, init, positions, activate, localize, baseline, refresh };
})();
