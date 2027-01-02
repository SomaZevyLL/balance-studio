const BS_ADMIN_I18N = {
  ru: {
    sections: 'Разделы', about: 'Справка о разделе', balance: 'Баланс игры', world: 'Мир и экономика', manage: 'Управление',
    collapse: 'Свернуть меню', expand: 'Развернуть меню', open: 'Открыть разделы', close: 'Закрыть',
    guest: 'Гостевой портал', guestMirage: 'Мираж на портале', find: 'Найти настройку', locale: 'Переключить на английский',
    connected: 'На связи', checking: 'Проверка', offline: 'Нет связи', server: 'Сервер',
    clean: 'Нет изменений', draft: 'Есть черновик', elsewhere: 'Черновики в других разделах',
    compare: 'Сравнить', discard: 'Отменить', save: 'Сохранить', pending: 'Сохранение…',
    reset: 'Отменить изменения?', keep: 'Оставить черновик', confirm: 'Заменить изменения в этом разделе сохранёнными значениями?',
    differences: 'Изменения в черновике', field: 'Параметр', before: 'Сохранено', after: 'Черновик',
    item: 'Строка', changed: 'Изменено', retained: 'Другие изменения доступны в редакторе раздела.',
    limited: 'Показаны первые 200 различий.', on: 'Вкл.', off: 'Выкл.', invalid: 'Проверьте значение',
    rowLabels: {
      weight: 'Вес', globalFactor: 'Общий вес', monsterKillFactor: 'Монстры', monsterRarity: 'Редкость монстра',
      strongboxFactor: 'Ларцы', containerFactor: 'Контейнеры', pityEnabled: 'Гарантированная добыча',
      pityTargetItem: 'Цель', pityMode: 'Режим', pityDryKillsThreshold: 'Порог убийств'
    },
    savedChanges: 'Применённые правки', nothing: 'Нет изменений в этом разделе',
    empty: 'Не задано', page: 'Текущий раздел', unavailable: 'Не удалось сравнить. Черновик сохранён в редакторе.'
  },
  en: {
    sections: 'Sections', about: 'About this section', balance: 'Game balance', world: 'World & economy', manage: 'Management',
    collapse: 'Collapse sidebar', expand: 'Expand sidebar', open: 'Open sections', close: 'Close',
    guest: 'Guest portal', guestMirage: 'Mirage on the portal', find: 'Find a setting', locale: 'Switch to Russian',
    connected: 'Connected', checking: 'Checking', offline: 'Offline', server: 'Server',
    clean: 'No changes', draft: 'Unsaved draft', elsewhere: 'Drafts in other sections',
    compare: 'Compare', discard: 'Discard', save: 'Save', pending: 'Saving…',
    reset: 'Discard changes?', keep: 'Keep draft', confirm: 'Replace the edits in this section with saved values?',
    differences: 'Draft changes', field: 'Setting', before: 'Saved', after: 'Draft',
    item: 'Row', changed: 'Changed', retained: 'Additional changes are available in the section editor.',
    limited: 'Showing the first 200 differences.', on: 'On', off: 'Off', invalid: 'Check this value',
    rowLabels: {
      weight: 'Weight', globalFactor: 'Overall weight', monsterKillFactor: 'Monsters', monsterRarity: 'Monster rarity',
      strongboxFactor: 'Strongboxes', containerFactor: 'Containers', pityEnabled: 'Guaranteed drop',
      pityTargetItem: 'Target', pityMode: 'Mode', pityDryKillsThreshold: 'Kill threshold'
    },
    savedChanges: 'Applied changes', nothing: 'No changes in this section',
    empty: 'Unset', page: 'Current section', unavailable: 'Could not compare. Your draft is still in the editor.'
  }
};

// One navigation tree and one active editor. Draft ownership stays with studioNav/bsSync.
window.bsAdmin = (() => {
  'use strict';
  const { node } = window.bsUI;
  const { glyph } = window.bsSprites;
  const byId = id => document.getElementById(id);
  const root = document.documentElement;
  const rail = byId('studioRail');
  const main = document.querySelector('body > main');
  const mobile = matchMedia('(max-width: 930px)');
  const narrow = matchMedia('(max-width: 1199px)');
  const pref = 'bs_admin_rail';
  const t = () => BS_ADMIN_I18N[root.lang === 'en' ? 'en' : 'ru'];
  const currentButton = () => rail.querySelector('.tab.active');
  let open = false;
  let compact;
  let connectionState = 'checking';
  let lastView;
  let syncingHealth = false;
  let ready = false;
  function text(el, value) {
    if (el && el.textContent !== value) el.textContent = value;
  }
  function label(el, title) {
    el.title = title;
    el.setAttribute('aria-label', title);
  }
  function action(id, kind, title, key) {
    const el = byId(id);
    if (el.querySelector('svg') && el.dataset.adText === title) return;
    const pieces = [glyph(kind, 17), node('span', '', title)];
    if (key) pieces.push(node('kbd', '', key));
    el.replaceChildren(...pieces);
    el.dataset.adText = title;
    if (key) {
      el.title = title + ' · ' + key;
      el.removeAttribute('aria-label');
    } else label(el, title);
  }
  function guestAddress(route) {
    const address = new URL('/portal', location.href);
    const portal = typeof accessData !== 'undefined' && accessData?.network?.portal;
    if (portal?.enabled && portal.running && portal.port) address.port = portal.port;
    else if (!portal && location.port === '7075') address.port = '7076';
    address.hash = route;
    return address.href;
  }
  function updateRail() {
    const d = t();
    const thin = !mobile.matches && (compact ?? narrow.matches);
    const show = mobile.matches && open;
    root.dataset.rail = mobile.matches ? 'mobile' : thin ? 'compact' : 'full';
    rail.hidden = mobile.matches && !open;
    byId('adScrim').hidden = !show;
    for (const el of [main, byId('studioFooter'), byId('studioToolbar')]) el.inert = show;
    const toggle = byId('adNavToggle');
    toggle.setAttribute('aria-expanded', String(mobile.matches ? open : !thin));
    action('adNavToggle', mobile.matches ? 'menu' : thin ? 'next' : 'collapse', mobile.matches ? d.open : thin ? d.expand : d.collapse);
  }
  function closeRail() {
    if (!open) return;
    open = false;
    updateRail();
    byId('adNavToggle').focus({ preventScroll: true });
  }
  function focusRail() {
    if (rail.hidden) byId('adNavToggle').focus({ preventScroll: true });
    else currentButton()?.focus({ preventScroll: false });
    return true;
  }
  function toggleRail() {
    if (mobile.matches) {
      open = !open;
      updateRail();
      focusRail();
      return;
    }
    compact = root.dataset.rail !== 'compact';
    bsStorage.set(pref, compact ? 'compact' : 'full');
    updateRail();
  }
  function keyboard(e) {
    if (!open) return;
    if (e.key === 'Escape') {
      e.preventDefault();
      e.stopPropagation();
      closeRail();
    } else if (e.key === 'Tab') {
      const first = byId('adCloseRail'), last = byId('adGuest');
      if (e.shiftKey && e.target === first || !e.shiftKey && e.target === last) {
        e.preventDefault();
        (e.shiftKey ? last : first).focus();
      }
    } else if (e.code === 'KeyK' && (e.ctrlKey || e.metaKey)) closeRail();
  }
  function connection(state) {
    if (state) connectionState = state.unavailable ? 'offline' : 'connected';
    const el = byId('adConnection'), d = t();
    text(el, d[connectionState]);
    el.dataset.state = connectionState;
    label(el, d.server + ' · ' + d[connectionState]);
  }
  async function check() {
    if (document.hidden || syncingHealth || typeof checkAuthStatus !== 'function') return;
    syncingHealth = true;
    try {
      connection(await checkAuthStatus());
    } finally { syncingHealth = false; }
  }
  function breadcrumb() {
    const tab = currentButton();
    if (!tab) return;
    const heading = tab.querySelector('.tab-label')?.textContent || tab.textContent;
    const crumb = byId('adCurrent');
    if (crumb.textContent !== heading) {
      text(crumb, heading);
      if (!rail.hidden) tab.scrollIntoView({ block: 'nearest', behavior: 'instant' });
    }
    const current = main.querySelector('section:not(.hidden) .route-nav .view-btn.active');
    const child = current?.querySelector('.tab-label,.gamba-sub-lbl')?.textContent || current?.textContent.trim() || '';
    text(byId('adSub'), child === heading ? '' : child);
    byId('adCrumb').title = [heading, child].filter(Boolean).join(' → ');
  }
  function sync(view, count, state = {}, busy = false) {
    if (!ready) return;
    const d = t();
    const page = currentButton()?.dataset.tab || '';
    if (lastView !== view || !byId('adCurrent').textContent) breadcrumb();
    lastView = view;
    if (rowEdits.size) pruneRows();
    const other = rail.querySelectorAll('.tab.has-draft:not(.active)').length;
    text(byId('adSaved'), other ? d.elsewhere + ' · ' + other : d.clean);
    text(byId('bsUnsavedText'), d.draft);
    const primary = state.primary || d.save;
    action('btnUnsavedSave', 'save', primary, 'Ctrl S');
    action('adCleanSave', 'save', primary, 'Ctrl S');
    const waiting = !!(busy || state.busy);
    byId('btnUnsavedSave').disabled = waiting || !!state.blocked;
    byId('btnUnsavedDiscard').disabled = waiting;
    byId('btnUnsavedCompare').disabled = waiting || !!state.noCompare;
    const footer = byId('studioFooter');
    footer.dataset.page = page;
    footer.setAttribute('aria-busy', String(waiting));
    if (count && state.hint) byId('bsUnsavedText').title = state.hint;
    else byId('bsUnsavedText').removeAttribute('title');
  }
  // Keep the original localized elements, including their ids and command examples.
  function installPageNotes() {
    let sequence = 0;
    for (const head of main.querySelectorAll('.bs-page-header-top')) {
      const group = head.firstElementChild;
      const title = group?.querySelector('.bs-page-title');
      const notes = group?.querySelectorAll(':scope > .bs-page-sub');
      if (!title || !notes?.length) continue;
      const page = head.closest('section[data-page]')?.dataset.page;
      const wrap = node('div', 'ad-page-info', ...notes);
      wrap.id = 'adPageNote' + (++sequence);
      wrap.hidden = true;
      const help = window.bsUI.button(glyph('help', 18), 'ad-help', () => {
        wrap.hidden = !wrap.hidden;
        help.setAttribute('aria-expanded', String(!wrap.hidden));
      });
      help.setAttribute('aria-controls', wrap.id);
      help.setAttribute('aria-expanded', 'false');
      group.classList.add('ad-page-heading');
      if (page) group.prepend(window.bsSprites.frame('', { nav: page, size: 30 }));
      group.append(help);
      head.after(wrap);
    }
  }

  function installRanges() {
    const form = ':is(#faustusEconomyBody,.cosm-drops-num-pair) .field';
    for (const input of main.querySelectorAll(form + ' > input[type="number"][min][max]')) {
      const marker = node('small', 'ad-range');
      marker.id = input.id + 'Range';
      input.before(marker);
      input.parentElement.classList.add('ad-numeric');
      const ids = [marker.id, input.getAttribute('aria-describedby')].filter(Boolean);
      input.setAttribute('aria-describedby', ids.join(' '));
    }
  }
  function localizeRanges() {
    const fmt = new Intl.NumberFormat(root.lang, { maximumFractionDigits: 5 });
    for (const marker of main.querySelectorAll('.ad-numeric .ad-range')) {
      const input = marker.nextElementSibling;
      text(marker, fmt.format(input.min) + '–' + fmt.format(input.max));
    }
  }

  function localize() {
    localizeRanges();
    const d = t();
    for (const key of ['balance', 'world', 'manage']) text(byId('adGroup-' + key), d[key]);
    text(byId('adSections'), d.sections);
    for (const help of main.querySelectorAll('.ad-help')) label(help, d.about);
    text(byId('studioFindLabel'), d.find);
    label(rail, d.sections);
    rail.querySelector('.tabs').setAttribute('aria-label', d.sections);
    byId('studioFind').title = d.find + ' · Ctrl K';
    byId('langBtn').title = d.locale;
    label(byId('btnQuickGuide'), byId('btnQuickGuideLabel').textContent);
    byId('changeNavPopover').setAttribute('aria-label', d.savedChanges);
    action('adGuest', 'globe', d.guest);
    action('adCloseRail', 'close', d.close);
    action('adCompareClose', 'close', d.close);
    for (const prefix of ['adClean', 'btnUnsaved']) {
      action(prefix + 'Compare', 'compare', d.compare);
      action(prefix + 'Discard', 'undo', d.discard);
    }
    for (const [id, kind] of [['btnCopyPatchHdr', 'patchnotes'], ['btnLeagueProfiles', 'more']]) {
      const button = byId(id);
      action(id, kind, button.textContent.trim());
    }
    for (const [id, anchor] of [['adGuest','home'], ['mrPortal','mirage']]) {
      const link = byId(id);
      if (!link) continue;
      link.href = guestAddress(anchor);
      link.onclick = () => { link.href = guestAddress(anchor); };
    }
    if (byId('adGuest').childElementCount === 2) byId('adGuest').append(glyph('link', 14));
    updateRail();
    connection();
    breadcrumb();
    studioNav.syncUnsavedBar();
  }
  function focusInvalid(view) {
    const region = view === 'mirage' ? byId('panelMirage') : view === 'v1444' ? byId('v1444') : null;
    if (!region) return false;
    const el = region.querySelector('input:invalid:not(:disabled),input[aria-invalid="true"]:not(:disabled)');
    if (!el) return false;
    if (view === 'mirage') byId('mrFilters')?.querySelector('[data-mr-filter="all"]')?.click();
    el.setAttribute('aria-invalid', 'true');
    el.scrollIntoView({ block: 'center' });
    el.focus({ preventScroll: true });
    const bounds = [el.min, el.max].filter(v => v !== '').join('–');
    toast([t().invalid, bounds].filter(Boolean).join(' · '), 'err');
    return true;
  }
  function confirmDiscard() {
    const d = t();
    return bsConfirm(d.confirm, { title: d.reset, okText: d.discard, cancelText: d.keep });
  }

  // The modal shows draft values only. The header badge remains the navigator for published changes.
  function formulaSnapshots(domain, rows, names, baseline, draft) {
    // Blank serialized percentages stand for the formula's base value.
    const before = {}, after = {};
    const add = (key, title, base, suffix = '') => {
      if (baseline[key] === draft[key]) return;
      const show = raw => {
        const value = raw === '' || raw == null ? base : raw;
        return value === null || typeof value === 'boolean' ? value : String(value) + suffix;
      };
      before[title] = show(baseline[key]);
      after[title] = show(draft[key]);
    };
    add('enabled', names.on, false);
    for (const row of rows) {
      const title = names[row.i18n] || row.id;
      if (row.mode === 'Cap') {
        add('cap:' + row.id + ':shift', title + ' · ' + names.capShiftLbl, 0);
        add('cap:' + row.id + ':scale', title + ' · ' + names.capScaleLbl, 100);
        add('cap:' + row.id + ':limit', title + ' · ' + names.capLimitLbl, names.capLimitPh);
      } else if (row.mode === 'PlusL') {
        add('pl:' + row.id + ':extra', names.stdCapExtraLbl, 0);
        add('pl:' + row.id + ':limit', names.stdCapLimitLbl, names.stdCapLimitPh);
      } else add('v:' + row.id, title, row.base, '%');
    }
    add('sys:monster_base_crit_chance_permyriad', names.monsterCritTitle, 5, '%');
    add('sys:monster_ailment_threshold_scaling', names.monsterThresholdLbl, 1);
    return [{ domain, before, after }];
  }

  // Player tools mutate a response in place. Keep only its original config
  // for as long as that exact response is alive, independent of the current subtab.
  const configs = new WeakMap();
  function rememberConfig(state) {
    if (state?.config) configs.set(state, JSON.stringify(state.config));
  }
  function playerChanges() {
    const state = chSubTab === 'ladder' ? ladderState :
      chSubTab === 'spectres' ? spectreAdmin.state :
      chSubTab === 'dropfeed' ? dropFeedState :
      chSubTab === 'deathrecap' ? deathRecapState : challengesState;
    if (!configs.has(state)) return [];
    const before = JSON.parse(configs.get(state));
    const after = state.config;
    if (chSubTab === 'ladder') {
      const l = chT();
      const names = { enabled: l.ldEnabledLbl, autoSnapshotsEnabled: l.ldAutoSnapLbl,
        leagueStartUtc: l.ldStartLbl, maxManualSnapshots: l.ldMaxManualLbl };
      const named = values => Object.fromEntries(Object.entries(values).map(([k,v]) => [names[k] || k, v]));
      return [{ domain: '', before: named(before), after: named(after) }];
    }
    const labels = chSubTab === 'dropfeed' ? dfT() : chSubTab === 'deathrecap' ? drT() :
      chSubTab === 'spectres' ? spectreAdmin.labels : null;
    const named = values => !labels ? values : Object.fromEntries(Object.entries(values)
      .map(([key,v]) => [typeof labels[key] === 'string' ? labels[key] : key, v]));
    return [{ domain: '', before: named(before), after: named(after) }];
  }

  // Row editors page through a catalog. Capture display values on edit, never
  // scrape a different page or add UI metadata to the row's save payload.
  const rowEdits = new Map();
  function trackRow(view, drafts, key, name, values) {
    if (!rowEdits.has(drafts)) rowEdits.set(drafts, new Map());
    const tracked = rowEdits.get(drafts);
    if (drafts.has(key)) tracked.set(key, { view, name, values, draft: drafts.get(key) });
    else tracked.delete(key);
  }
  function pruneRows() {
    for (const [drafts, tracked] of rowEdits) {
      for (const [key, edit] of tracked) {
        if (!drafts.has(key) || drafts.get(key) !== edit.draft) tracked.delete(key);
      }
      if (!tracked.size) rowEdits.delete(drafts);
    }
  }

  function changes() {
    const d = t();
    const records = [];
    const format = value => {
      if (value == null || value === '') return d.empty;
      if (typeof value === 'boolean') return value ? d.on : d.off;
      return typeof value === 'number' ? value.toLocaleString(root.lang, { maximumFractionDigits: 10 }) : String(value);
    };
    const fields = new Map();
    const slug = value => value.toLowerCase().replace(/[^a-z0-9]/g, '');
    for (const el of main.querySelectorAll('section:not(.hidden) :is(input,select,textarea)')) {
      if (el.closest('.bs-page.hidden')) continue;
      const title = el.closest('.mr-control')?.querySelector('[data-mr-i18n^="short"]')?.textContent ||
        el.getAttribute('aria-label') || el.labels?.[0]?.textContent.replace(/\s+/g, ' ').trim();
      if (!title) continue;
      for (const key of [el.dataset.mrKey, el.dataset.syncField, el.name, el.id, el.id?.replace(/^mirage|^faustus/i, '')]) {
        if (key) fields.set(slug(key), title);
      }
    }
    if (studioNav.currentView() === 'faustus') {
      const aliases = { goldFeeMultiplier: 'GoldFee', notifyReasonInChat: 'NotifyChat',
        maxQuantityPerOrder: 'MaxQty', maxOrdersPerDayPerAccount: 'MaxPerDay' };
      for (const [key, suffix] of Object.entries(aliases)) {
        const label = fields.get(slug('faustus' + suffix));
        if (label) fields.set(slug(key), label);
      }
    }
    function describe(domain, path) {
      const key = path.at(-1) || '';
      const label = (slug(key) && fields.get(slug(key))) || key.replace(/([a-z])([A-Z])/g, '$1 $2');
      return [domain, ...path.slice(0, -1), label].filter(Boolean).join(' · ');
    }
    function walk(domain, path, left, right) {
      if (records.length > 200 || Object.is(left, right)) return;
      if (/(?:password|passphrase|secret|token|credential|apikey|privatekey|sessionid|authkey)/i.test(path.join(''))) return;
      if ((left && typeof left === 'object') || (right && typeof right === 'object')) {
        const a = left && typeof left === 'object' ? left : {};
        const b = right && typeof right === 'object' ? right : {};
        for (const key of new Set([...Object.keys(a), ...Object.keys(b)])) {
          const name = /^\d+$/.test(key) ? d.item + ' ' + (Number(key) + 1) : key;
          walk(domain, [...path, name], a[key], b[key]);
          if (records.length > 200) break;
        }
      } else {
        records.push([describe(domain, path), format(left), format(right)]);
      }
    }
    const currentView = studioNav.currentView();
    const sources = currentView === 'challenges' ? playerChanges() : studioNav.snapshots();
    for (const extra of studioNav.extraDrafts(currentView)) sources.push(extra.snapshot());
    for (const { domain, before, after } of sources) {
      walk(sources.length === 1 ? '' : domain, [], before, after);
    }
    for (const tracked of rowEdits.values()) {
      for (const { view, name, values } of tracked.values()) {
        if (view !== currentView) continue;
        for (const [field, oldValue, draft] of values) {
          if (String(oldValue ?? '') === String(draft ?? '')) continue;
          const title = [name, d.rowLabels[field] || field].filter(Boolean).join(' · ');
          records.push([title, format(oldValue), format(draft)]);
          if (records.length > 200) return records;
        }
      }
    }
    return records;
  }
  function compare() {
    const d = t();
    const dialog = byId('adCompare');
    const region = byId('adChanges');
    text(byId('adCompareTitle'), d.differences + ' · ' + (byId('adSub').textContent || byId('adCurrent').textContent));
    region.replaceChildren();
    try {
      const rows = changes();
      if (rows.length) {
        const header = node('tr', '', ...[d.field, d.before, d.after].map(label => {
          const th = node('th', '', label);
          th.scope = 'col';
          return th;
        }));
        const lines = rows.slice(0, 200).map(([title, a, b]) =>
          node('tr', '', node('th', '', title), node('td', '', node('del', '', a)), node('td', '', node('strong', '', b))));
        region.append(node('table', 'ad-diff', node('thead', '', header), node('tbody', '', ...lines)));
      }
      if (rows.length > 200) region.append(node('p', '', d.limited));
      else if (!rows.length || rows.length < Number(byId('bsUnsavedCount').textContent)) region.append(node('p', '', d.retained));
    } catch {
      region.replaceChildren(node('p', '', d.unavailable));
    }
    if (!dialog.open) dialog.showModal();
    region.scrollTop = 0;
  }
  function init() {
    if (ready) return;
    ready = true;
    byId('btnQuickGuide').querySelector('.bs-guide-q').append(glyph('help', 18));
    installPageNotes();
    installRanges();
    const previous = bsStorage.get(pref);
    if (previous === 'compact' || previous === 'full') compact = previous === 'compact';
    byId('adNavToggle').onclick = toggleRail;
    byId('adScrim').onclick = closeRail;
    byId('adCloseRail').onclick = closeRail;
    byId('adCompareClose').onclick = () => byId('adCompare').close();
    byId('btnUnsavedCompare').onclick = compare;
    byId('adCompare').addEventListener('close', () => byId('adChanges').replaceChildren());
    rail.addEventListener('click', e => {
      if (e.target.closest('.tab') && e.isTrusted) closeRail();
    });
    document.addEventListener('keydown', keyboard, true);
    mobile.addEventListener('change', () => {
      open = false;
      updateRail();
    });
    narrow.addEventListener('change', updateRail);
    document.addEventListener('visibilitychange', check);
    window.addEventListener('online', check);
    window.addEventListener('offline', () => connection({ unavailable: true }));
    setInterval(check, 30000);
    updateRail();
  }
  return Object.freeze({ init, localize, connection, focusRail, focusInvalid, sync, confirmDiscard, formulaSnapshots, rememberConfig, trackRow });
})();
