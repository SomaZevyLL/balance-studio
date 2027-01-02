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
    cadiro: () => readCadiroConfig(),
    mirage: () => readMirageConfig(),
    idols: () => collectIdolConfig(),
    awakened: () => Array.from($('panelAwakened').querySelectorAll('input'), el => el.type === 'checkbox' ? el.checked : el.value),
    loot: () => collectLootConfig(),
    exciting: () => collectExcitingConfig(),
    difficulty: () => difficultyPayload('difficulty'),
    qol: () => collectQolConfig(),
    campaign: () => collectCampaignHubConfig(),
    paragon: () => collectParagonForm(),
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

  const views = () => [...document.querySelectorAll('.view-btn')];
  const currentView = () => {
    if (typeof BS14 !== 'undefined' && typeof BS14.current === 'function') {
      const v14 = BS14.current();
      if (v14) return v14;
    }
    const view = typeof adminView !== 'undefined' && adminView || active()?.dataset.tab;
    return view === 'gamba' && typeof gambaSubTab !== 'undefined' && gambaSubTab === 'faustus' ? 'faustus' : view;
  };
  const v14ChildrenOf = page => (page && typeof BS14 !== 'undefined' && typeof BS14.forTab === 'function')
    ? BS14.forTab(page).map(e => e.id)
    : [];

  function canBaseline(tab) {
    return typeof readers[tab] === 'function';
  }

  function baseline(tab, read) {
    if (read) readers[tab] = read;
    if (typeof readers[tab] !== 'function') return;
    saved.set(tab, JSON.stringify(readers[tab]()));
    refresh(tab);
  }

  function patchBaseline(tab, patch) {
    if (!saved.has(tab)) {
      if (readers[tab]) baseline(tab);
      return;
    }
    try {
      const base = JSON.parse(saved.get(tab));
      if (base && typeof base === 'object' && patch && typeof patch === 'object') {
        Object.assign(base, JSON.parse(JSON.stringify(patch)));
        saved.set(tab, JSON.stringify(base));
      }
    } catch {}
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

  function extraLinkedDomains(tab) {
    if (typeof bsSync === 'undefined') return [];
    const fn = handlers.get(tab)?.linkedDomains;
    if (typeof fn !== 'function') return [];
    const list = fn() || [];
    return [...new Set(list)].filter(d => d && d !== tab && bsSync.has(d));
  }

  function linkedSaveDomains(tab) {
    if (typeof bsSync === 'undefined') return [];
    const fn = handlers.get(tab)?.linkedDomains;
    if (typeof fn !== 'function') return [];
    const list = [...new Set(fn() || [])].filter(d => d && bsSync.has(d));
    if (list.length && !list.includes(tab) && bsSync.has(tab)) list.unshift(tab);
    return list;
  }

  function ownDirtyCount(tab) {
    const customCount = handlers.get(tab)?.dirtyCount;
    if (customCount) return customCount();
    if (tab === 'challenges') {
      const dfDirty = typeof dropFeedDirty !== 'undefined' && dropFeedDirty;
      const drDirty = typeof deathRecapDirty !== 'undefined' && deathRecapDirty;
      if (typeof chSubTab === 'string') {
        if (chSubTab === 'ladder') return ladderDirty ? 1 : 0;
        if (chSubTab === 'builder' || chSubTab === 'milestones') return chDirty ? 1 : 0;
        if (chSubTab === 'dropfeed') return dfDirty ? 1 : 0;
        if (chSubTab === 'deathrecap') return drDirty ? 1 : 0;
        if (chSubTab === 'spectres') return globalThis.spectreAdmin?.dirty ? 1 : 0;
        return 0;
      }
      return (chDirty ? 1 : 0) + (ladderDirty ? 1 : 0) + (dfDirty ? 1 : 0) + (drDirty ? 1 : 0);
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

  function extraDrafts(view) {
    return [...(globalThis.bsTargeted?.drafts(view) || []),
      ...(globalThis.bsPolish?.drafts(view) || []),
      ...(globalThis.bsFeatures?.drafts(view) || []),
      globalThis.bsItemRules?.draft(view), globalThis.bsAutomation?.draft(view),
      globalThis.bsSandbox?.draft(view), globalThis.bsCharacters?.draft(view)].filter(Boolean);
  }

  function dirtyCount(tab) {
    let count = ownDirtyCount(tab) + extraDrafts(tab).length;
    for (const domain of extraLinkedDomains(tab)) {
      count += bsSync.dirtyCount(domain);
    }
    return count;
  }

  function setUnsavedBarHidden(bar, isHidden) {
    if (isHidden && typeof bar.contains === 'function' && bar.contains(document.activeElement)) {
      document.activeElement?.blur?.();
    }
    bar.classList.toggle('hidden', isHidden);
    bar.inert = isHidden;
    if (isHidden) {
      bar.setAttribute('inert', '');
      bar.setAttribute('aria-hidden', 'true');
    } else {
      bar.removeAttribute('inert');
      bar.removeAttribute('aria-hidden');
    }
  }

  function syncUnsavedBar() {
    const bar = $('bsUnsavedBar');
    if (!bar) return;
    const view = currentView();
    const [automation] = extraDrafts(view);
    if (!view || (!automation && typeof BS14 !== 'undefined' && typeof BS14.byId === 'function' && BS14.byId(view)?.readOnly) ||
        (view === 'challenges' && typeof chSubTab === 'string' && !['ladder', 'builder', 'milestones', 'dropfeed', 'deathrecap', 'spectres'].includes(chSubTab))) {
      setUnsavedBarHidden(bar, true);
      globalThis.bsAdmin?.sync(view, 0);
      return;
    }
    const isDirtyHere = view === 'challenges' ? dirtyCount('challenges') > 0 : dirty(view);
    const count = isDirtyHere ? Math.max(1, dirtyCount(view)) : 0;
    setUnsavedBarHidden(bar, count === 0);
    $('bsUnsavedCount').textContent = String(count);
    globalThis.bsAdmin?.sync(view, count, automation ? { busy: automation.saving } : handlers.get(view)?.footer?.(), busy);
  }

  function setBarBusy(flag) {
    busy = flag;
    if ($('btnUnsavedSave')) $('btnUnsavedSave').disabled = flag;
    if ($('btnUnsavedDiscard')) $('btnUnsavedDiscard').disabled = flag;
    if ($('btnUnsavedCompare')) $('btnUnsavedCompare').disabled = flag;
  }

  // Use the same readers and adapter boundaries as Save. A snapshot never enters storage.
  function snapshots(view = currentView()) {
    const result = [];
    const append = (domain, before, after) => {
      if (before != null && after != null) result.push({ domain, before, after });
    };
    for (const domain of new Set([view, ...extraLinkedDomains(view)])) {
      const registered = handlers.get(domain);
      const adapter = typeof bsSync !== 'undefined' && bsSync.has(domain) && bsSync.get(domain);
      if (registered?.snapshots) result.push(...registered.snapshots());
      else if (saved.has(domain) && readers[domain])
        append(domain, JSON.parse(saved.get(domain)), readers[domain]());
      else if (adapter) append(domain, adapter.getSaved?.(), adapter.getDraft?.());
      for (const [name, parked] of suspended.get(domain) || []) {
        if (parked.baseline) append(name, JSON.parse(parked.baseline), parked.payload);
      }
    }
    return result;
  }

  async function discard(view = currentView()) {
    if (!view || busy) return;
    setBarBusy(true);
    try {
      for (const automation of extraDrafts(view)) {
        automation.discard();
        if (!dirtyCount(view)) return;
      }
      const reg = handlers.get(view);
      const linked = linkedSaveDomains(view);
      if (linked.length) {
        await bsSync.discardMany(linked);
      } else if (typeof reg?.discard === 'function') {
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
      else if (view === 'difficulty') await loadDifficulty(view);
      else if (view === 'qol' && typeof discardQolAll === 'function') await discardQolAll();
      else if (view === 'paragon' && typeof discardParagon === 'function') await discardParagon();
      else if (view === 'campaign' && typeof discardCampaignHub === 'function') await discardCampaignHub();
      else if (view === 'campaign') await loadDifficulty(view);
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
      for (const automation of extraDrafts(view)) {
        await automation.save();
        if (automation.dirty || !dirtyCount(view)) return;
      }
      const reg = handlers.get(view);
      const linked = linkedSaveDomains(view);
      if (linked.length) {
        await bsSync.saveMany(linked);
      } else if (typeof reg?.save === 'function') {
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
      else if (view === 'qol' && typeof saveQolAll === 'function') await saveQolAll();
      else if (view === 'paragon' && typeof saveParagon === 'function') await saveParagon();
      else if (view === 'campaign' && typeof saveCampaignHub === 'function') await saveCampaignHub();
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

  function ownDirty(tab) {
    const customCount = handlers.get(tab)?.dirtyCount;
    if (customCount) return customCount() > 0;
    if (tab === 'challenges') {
      return chDirty || ladderDirty
        || (typeof dropFeedDirty !== 'undefined' && dropFeedDirty)
        || (typeof deathRecapDirty !== 'undefined' && deathRecapDirty)
        || Boolean(globalThis.spectreAdmin?.dirty);
    }
    if (tab === 'loot' && (lootItemDrafts.size || lootUniqueDrafts.size || bossEditor.dirty)) return true;
    if (tab === 'gamba' && Object.values(gambaRowDrafts).some(m => m.size)) return true;
    if (tab === 'idols' && idolModDrafts.size) return true;
    return !!suspended.get(tab)?.size || changedHere(tab);
  }

  function dirty(tab) {
    if (extraDrafts(tab).length) return true;
    if (ownDirty(tab)) return true;
    return extraLinkedDomains(tab).some(d => bsSync.isDirty(d));
  }

  const drafts = new Set();
  function refresh(tab) {
    const path = studioRoutes.pathFor(tab);
    const page = studioRoutes.page(path);
    const changed = dirty(tab);
    handlers.get(tab)?.onDirty?.(changed);
    if (changed) drafts.add(path);
    else drafts.delete(path);
    const button = tabs().find(b => b.dataset.tab === page);
    for (const sub of views()) {
      const route = sub.dataset.route;
      if (!route) continue;
      const grouped = sub.parentElement.dataset.level === '2'
        || (!sub.parentElement.dataset.branch && !!sub.closest('section[data-page]')?.querySelector('nav[data-branch]'));
      sub.classList.toggle('has-draft', [...drafts].some(p =>
        studioRoutes.page(p) === page && (grouped ? studioRoutes.branch(p) : p) === route));
      label(sub);
    }
    if (!button) {
      syncUnsavedBar();
      return;
    }
    if (suspended.has(tab)) {
      const row = $(tab === 'gems' ? 'gemList' : 'uniqueList').querySelector('.gem-item.selected');
      row?.classList.toggle('has-draft', changedHere(tab));
    }
    if (tab === 'challenges') {
      $('chSubBtnLadder').classList.toggle('has-draft', ladderDirty);
      $('chSubBtnBuilder').classList.toggle('has-draft', chDirty);
      $('chSubBtnMilestones')?.classList.toggle('has-draft', chDirty);
      $('chSubBtnDropFeed')?.classList.toggle('has-draft', typeof dropFeedDirty !== 'undefined' && dropFeedDirty);
      $('chSubBtnDeathRecap')?.classList.toggle('has-draft', typeof deathRecapDirty !== 'undefined' && deathRecapDirty);
      $('chSubBtnSpectres')?.classList.toggle('has-draft', Boolean(globalThis.spectreAdmin?.dirty));
    }
    button.classList.toggle('has-draft', [...drafts].some(p => studioRoutes.page(p) === page));
    label(button);
    syncUnsavedBar();
  }

  function refreshLinked(domain) {
    if (!domain) return;
    for (const [view, reg] of handlers.entries()) {
      if (typeof reg?.linkedDomains !== 'function') continue;
      const list = reg.linkedDomains() || [];
      if (list.includes(domain)) refresh(view);
    }
    syncUnsavedBar();
  }

  const tabText = b => (b.querySelector('.tab-label, .gamba-sub-lbl')?.textContent || b.textContent).trim();

  function label(button) {
    const changed = button.classList.contains('has-draft');
    const title = button.dataset.tab ? tabText(button) : '';
    button.title = [title, changed ? draft() : ''].filter(Boolean).join(' · ');
    button.setAttribute('aria-label', button.textContent.trim() + (changed ? ' · ' + draft() : ''));
    button.setAttribute('aria-selected', String(button.classList.contains('active')));
  }

  function activate(tab, previous, resetScroll = false) {
    [...tabs(), ...views()].forEach(label);
    const targetY = (resetScroll || previous === tab) ? 0 : (positions.get(tab) || 0);
    (window.bsViewport || window).scrollTo({ top: targetY, behavior: 'auto' });
    syncUnsavedBar();
  }

  function localize() {
    const index = lang === 'ru' ? 0 : 1;
    for (const button of tabs()) {
      setTabButtonText(button, studioRoutes.titles[button.dataset.tab][index]);
      label(button);
    }
    for (const button of views()) {
      const key = button.closest('section').dataset.page;
      const text = studioRoutes.label(button)[index];
      const iconLabel = button.querySelector('.gamba-sub-lbl');
      if (iconLabel) iconLabel.textContent = text;
      else setTabButtonText(button, text);
      button.parentElement.setAttribute('aria-label', studioRoutes.titles[key][index]);
      label(button);
    }
    $('combatLink').textContent = tr('Бой · Формулы ↗', 'Combat · Formulas ↗');
    $('skillsLink').textContent = tr('Навыки и призыв ↗', 'Skills and summons ↗');
    $('treePointsLink').textContent = tr('Множители очков ↗', 'Point multipliers ↗');
    $('studioFindLabel').textContent = tr('Поиск', 'Search');
    $('jumpTitle').textContent = tr('Поиск функций и настроек', 'Search features & settings');
    $('jumpQuery').placeholder = tr('Например, автокамни, пити или чат', 'Try auto gems, pity or chat');
    $('jumpQuery').setAttribute('aria-label', $('jumpTitle').textContent);
    $('jumpKeys').textContent = tr('↑ ↓ выбор · Enter открыть', '↑ ↓ select · Enter open');
    $('langBtn').title = tr('Переключить на английский', 'Switch to Russian');
    $('langBtn').textContent = lang.toUpperCase() + ' ⇄ ' + (lang === 'ru' ? 'EN' : 'RU');
    globalThis.bsAdmin?.localize();
  }

  function health() {
    const entries = performance.getEntriesByType('resource');
    if (!entries.length || !('responseStatus' in entries[0])) return;
    const failures = entries.filter(e => e.responseStatus >= 400);
    const failed = failures.length;
    const output = $('jumpHealth');
    if (!output) return;
    output.hidden = failed === 0;
    output.textContent = failed > 0 ? ('HTTP 4xx/5xx · ' + failed + ' / ' + entries.length) : '';
    output.title = failed > 0
      ? failures.slice(-10).map(entry => {
          const url = new URL(entry.name);
          const art = url.pathname === '/api/portal/icon' ? url.searchParams.get('art') : '';
          return entry.responseStatus + ' ' + url.pathname + (art ? ' · ' + art : '');
        }).join('\n')
      : '';
    output.classList.toggle('errors', failed > 0);
  }

  function open() {
    if ($('studioJump').open || document.querySelector('.modal-backdrop:not(.hidden), .auth-overlay:not(.hidden)')) return;
    health();
    quickSearch.open();
  }

  function init() {
    // Large item lists can exhaust the browser default before the last tab loads.
    performance.setResourceTimingBufferSize?.(2000);
    $('studioFind').onclick = open;
    $('jumpClose').onclick = () => $('studioJump').close();
    document.addEventListener('keydown', e => {
      if (e.key === '/' && !e.ctrlKey && !e.metaKey && !e.altKey && !e.defaultPrevented &&
          !e.target.closest?.('input,textarea,select,[contenteditable]') && currentView() !== 'trees' &&
          !document.querySelector('dialog[open]')) {
        e.preventDefault();
        open();
      }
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
        if (!saved.has(tab) && tab !== 'challenges' && typeof handlers.get(tab)?.linkedDomains !== 'function') return;
        if (pendingFrame?.tab === tab) cancelAnimationFrame(pendingFrame.id);
        pendingFrame = { tab, id: requestAnimationFrame(() => refresh(tab)) };
      }, true);
    }
    if ($('btnUnsavedDiscard')) $('btnUnsavedDiscard').onclick = async () => {
      const view = currentView();
      if (!busy && await globalThis.bsAdmin?.confirmDiscard(view) && view === currentView()) await discard(view);
    };
    if ($('btnUnsavedSave')) $('btnUnsavedSave').onclick = () => {
      if (!busy && !globalThis.bsAdmin?.focusInvalid(currentView())) return save();
    };
    document.addEventListener('keydown', e => {
      if (!(e.ctrlKey || e.metaKey) || e.shiftKey || e.altKey || e.code !== 'KeyS' || e.defaultPrevented) return;
      e.preventDefault();
      if (e.repeat || e.isComposing || busy || document.querySelector('dialog[open], .modal-backdrop:not(.hidden):not([hidden])')) return;
      syncUnsavedBar();
      const btn = $('btnUnsavedSave');
      if (btn?.getClientRects().length && !btn.disabled && !btn.closest('[inert]')) btn.click();
    });
  }

  async function confirmPreset(scope, combined = false) {
    const affected = scope === 'all' ? [...saved.keys(), 'challenges']
      : scope === 'gamba' ? ['gamba', 'faustus', ...v14ChildrenOf('gamba')]
      : scope === 'gems' ? ['gems', 'awakened', ...v14ChildrenOf('gems')]
      : scope === 'loot' ? ['loot', 'qol', ...v14ChildrenOf('loot')]
      : (scope === 'fastcampaign' || scope === 'skipcampaign') ? ['campaign', ...v14ChildrenOf('campaign')]
      : scope === 'campaign' ? ['campaign', 'paragon', ...v14ChildrenOf('campaign')]
      : combined ? ['difficulty', 'campaign', 'paragon', 'qol', ...v14ChildrenOf('difficulty'), ...v14ChildrenOf('campaign')]
      : [scope, ...v14ChildrenOf(scope)];
    const changed = scope === 'challenges' ? chDirty : scope === 'ladder' ? ladderDirty : affected.some(dirty);
    return !changed || await bsConfirm(tr('Применение пресета заменит несохранённые изменения. Продолжить?',
      'Applying this preset will replace unsaved changes. Continue?'));
  }

  return { register, editor, dirty, dirtyCount, snapshots, extraDrafts, syncUnsavedBar, discard, save, currentView, confirmPreset, init, positions, activate, localize, canBaseline, baseline, patchBaseline, refresh, refreshLinked };
})();
