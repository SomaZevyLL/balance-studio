// ===== DROP FEED ADMIN SUBTAB (7075) =====
let dropFeedLoaded = false;
let dropFeedState = null;       // { config, stats, defaults, catalog, feedVersion }
let dropFeedEntries = [];       // DropFeedEntry[]
let dropFeedLeagues = [];       // string[]
let dropFeedTotalCount = 0;
let dropFeedDirty = false;
let dropFeedLastVersion = 0;
let dropFeedFilterCat = '';
let dropFeedFilterLeague = '';
let dropFeedFilterQuery = '';
let dropFeedPollTimer = null;
let dropFeedSearchTimer = null;
let dropFeedVisBound = false;
const dfConfigRequest = latestRequest();
const dfEntriesRequest = latestRequest();

const DROP_FEED_I18N = {
  ru: {
    badgeOn: 'Лента включена',
    badgeOff: 'Выключено',
    settingsTitle: 'Настройки ленты редкого дропа',
    settingsSub: 'Объявления редких находок в игровом чате (кликабельный линк 0x0017) и живая лента на портале 7076. Изменения настроек записываются в историю ревизий отдельно от лога дропов.',
    enabled: 'Включить ленту редкого дропа',
    enabledHint: 'При отключении хук дропа выходит за O(1) без аллокаций и ничего не записывает.',
    announceInChat: 'Объявлять в игровом чате (линк предмета 0x0017)',
    showOnPortal: 'Показывать вкладку «Лента дропа» на гостевом портале 7076',
    includeUniques: 'Уникальные предметы по тиру',
    maxUniqueTier: 'Максимальный тир уника',
    includeBossUniques: 'Босс-уники (EncounterOnly, независимо от тира)',
    includeSixLinks: '6-линки (6 связанных гнёзд)',
    includeAwakenedAndFoil: 'Пробуждённые камни (Awakened) и Foil / Reliquary',
    revealUnidUnique: 'Писать название неопознанного уника в тексте (ссылка остаётся без спойлера роллов)',
    maxHistory: 'Лимит записей истории (50–500)',
    allowCurrency: 'Белый список валюты',
    allowCard: 'Белый список гадальных карт',
    allowScarab: 'Белый список скарабеев',
    addPh: 'Название или BaseItemTypes.Id...',
    addBtn: '+ Добавить',
    restoreDef: 'По умолчанию',
    emptyList: 'Список пуст',
    kpiStored: 'В истории',
    kpiChat: 'Чат игры',
    kpiPortal: 'Портал 7076',
    kpiMaxTier: 'Тир уников',
    on: 'Вкл.',
    off: 'Выкл.',
    feedTitle: 'Живая лента находок',
    feedPollHint: 'Автообновление каждые 4 с при открытой вкладке',
    allCategories: 'Все категории',
    allLeagues: 'Все лиги',
    searchPh: 'Поиск по предмету, базе, персонажу, аккаунту или зоне...',
    refresh: 'Обновить',
    clearFeed: 'Очистить ленту',
    confirmClear: 'Очистить всю сохранённую историю ленты дропа? Настройки фильтров сохранятся.',
    confirmReset: 'Сбросить настройки ленты дропа в нейтральное состояние (выкл.)? История на диске не удалится.',
    toastSaved: 'Настройки ленты дропа сохранены.',
    toastReset: 'Настройки ленты дропа сброшены (выкл.).',
    toastCleared: 'История ленты дропа очищена.',
    toastErr: err => `Ошибка ленты дропа: ${err}`,
    unsavedHint: 'Есть несохранённые изменения — нажмите «Сохранить» справа вверху.',
    emptyFeedOff: 'Лента дропа сейчас выключена. Включите тумблер выше и сохраните настройки, чтобы фиксировать редкие находки.',
    emptyFeedNone: 'Пока нет записанных редких находок.',
    emptyFeedFiltered: 'Нет находок, подходящих под выбранные фильтры.',
    shadowBannedBadge: 'Shadow-banned',
    unidentifiedTag: 'Неопозн.',
    corruptedTag: 'Оскверн.',
    foilTag: 'Foil',
    areaLvlShort: lvl => `ур. ${lvl}`,
    saveBtn: 'Сохранить',
    resetBtn: 'Сбросить',
    cats: {
      unique: 'Уник',
      boss_unique: 'Босс-уник',
      currency: 'Валюта',
      card: 'Карта',
      scarab: 'Скарабей',
      six_link: '6-линк',
      awakened_foil: 'Awakened / Foil',
    },
  },
  en: {
    badgeOn: 'Feed enabled',
    badgeOff: 'Disabled',
    settingsTitle: 'Rare Drop Feed Settings',
    settingsSub: 'Announces rare drops in in-game chat (clickable 0x0017 item link) and streams them to guest portal 7076. Config revisions are tracked separately from live drop history.',
    enabled: 'Enable rare drop feed',
    enabledHint: 'When disabled, the ground-drop observer returns in O(1) with zero allocations.',
    announceInChat: 'Announce in in-game chat (native 0x0017 item link)',
    showOnPortal: 'Show Drop Feed tab on guest portal 7076',
    includeUniques: 'Tiered unique items',
    maxUniqueTier: 'Max unique tier',
    includeBossUniques: 'Boss-only uniques (EncounterOnly, any tier)',
    includeSixLinks: '6-links (6 linked sockets)',
    includeAwakenedAndFoil: 'Awakened gems & Foil / Reliquary items',
    revealUnidUnique: 'Show unidentified unique name in text (link stays spoiler-free)',
    maxHistory: 'Max history entries (50-500)',
    allowCurrency: 'Currency allowlist',
    allowCard: 'Divination card allowlist',
    allowScarab: 'Scarab allowlist',
    addPh: 'Item name or BaseItemTypes.Id...',
    addBtn: '+ Add',
    restoreDef: 'Defaults',
    emptyList: 'List is empty',
    kpiStored: 'Stored Drops',
    kpiChat: 'In-Game Chat',
    kpiPortal: 'Portal 7076',
    kpiMaxTier: 'Unique Tier',
    on: 'On',
    off: 'Off',
    feedTitle: 'Live Drop Feed',
    feedPollHint: 'Auto-refreshes every 4s while tab is visible',
    allCategories: 'All categories',
    allLeagues: 'All leagues',
    searchPh: 'Search item, base, character, account, or area...',
    refresh: 'Refresh',
    clearFeed: 'Clear feed',
    confirmClear: 'Clear all recorded drop feed history? Your filter settings will be preserved.',
    confirmReset: 'Reset drop feed settings to neutral defaults (disabled)? History on disk is preserved.',
    toastSaved: 'Drop feed settings saved.',
    toastReset: 'Drop feed settings reset (disabled).',
    toastCleared: 'Drop feed history cleared.',
    toastErr: err => `Drop feed error: ${err}`,
    unsavedHint: 'Unsaved changes — click "Save" in the top-right.',
    emptyFeedOff: 'Drop feed is currently disabled. Enable the toggle above and click Save to start recording rare drops.',
    emptyFeedNone: 'No rare drops recorded yet.',
    emptyFeedFiltered: 'No drops match the active filters.',
    shadowBannedBadge: 'Shadow-banned',
    unidentifiedTag: 'Unid',
    corruptedTag: 'Corrupted',
    foilTag: 'Foil',
    areaLvlShort: lvl => `lvl ${lvl}`,
    saveBtn: 'Save',
    resetBtn: 'Reset',
    cats: {
      unique: 'Unique',
      boss_unique: 'Boss Unique',
      currency: 'Currency',
      card: 'Div. Card',
      scarab: 'Scarab',
      six_link: '6-Link',
      awakened_foil: 'Awakened / Foil',
    },
  },
};

function dfT() {
  return DROP_FEED_I18N[lang] || DROP_FEED_I18N.ru;
}

function defaultDropFeedConfig() {
  return {
    enabled: false,
    announceInChat: true,
    showOnPortal: true,
    maxHistoryEntries: 300,
    includeUniques: true,
    maxUniqueTier: 1,
    includeBossUniques: true,
    includeSixLinks: true,
    includeAwakenedAndFoil: true,
    includeCurrencyAllowlist: [
      'Mirror of Kalandra',
      "Hinekora's Lock",
      'Divine Orb',
      'Reflecting Mist',
      'Sacred Orb',
      'Fracturing Orb',
    ],
    includeCardAllowlist: [
      'The Apothecary',
      'House of Mirrors',
      'The Doctor',
      'Unrequited Love',
      'The Price of Devotion',
      'The Fiend',
      'Seven Years Bad Luck',
    ],
    includeScarabAllowlist: [],
    revealUnidentifiedUniqueName: true,
  };
}

function isDropFeedAdminActive() {
  const panel = $('panelChallenges');
  return typeof chSubTab === 'string'
    && chSubTab === 'dropfeed'
    && panel
    && !panel.classList.contains('hidden');
}

function stopDropFeedAdminPolling() {
  if (dropFeedPollTimer) {
    clearInterval(dropFeedPollTimer);
    dropFeedPollTimer = null;
  }
  if (dropFeedSearchTimer) {
    clearTimeout(dropFeedSearchTimer);
    dropFeedSearchTimer = null;
  }
}

function startDropFeedAdminPolling() {
  stopDropFeedAdminPolling();
  if (!dropFeedVisBound) {
    dropFeedVisBound = true;
    document.addEventListener('visibilitychange', () => {
      if (document.visibilityState === 'visible' && isDropFeedAdminActive()) {
        loadDropFeedEntries(true);
      }
    });
  }
  dropFeedPollTimer = setInterval(() => {
    if (!isDropFeedAdminActive()) {
      stopDropFeedAdminPolling();
      return;
    }
    if (document.visibilityState !== 'visible') return;
    loadDropFeedEntries(true);
  }, 4000);
}

async function loadDropFeedAdmin() {
  const r = await apiRequest('/api/drop-feed/config', { cache: 'no-store' }, dfConfigRequest.begin());
  if (!r || !r.ok) return;
  const prevCat = dropFeedState?.catalog || null;
  dropFeedState = r.data;
  if (!dropFeedState.catalog && prevCat) dropFeedState.catalog = prevCat;
  dropFeedLoaded = true;
  dropFeedDirty = false;
  dropFeedLastVersion = 0;
  if (isDropFeedAdminActive()) {
    renderDropFeedAdmin();
    await loadDropFeedEntries(false);
    startDropFeedAdminPolling();
  }
}

async function loadDropFeedEntries(incremental) {
  const params = new URLSearchParams();
  if (incremental && dropFeedLastVersion > 0)
    params.set('sinceVersion', String(dropFeedLastVersion));
  if (dropFeedFilterCat) params.set('category', dropFeedFilterCat);
  if (dropFeedFilterLeague) params.set('league', dropFeedFilterLeague);
  if (dropFeedFilterQuery.trim()) params.set('q', dropFeedFilterQuery.trim());

  const qs = params.toString();
  const r = await apiRequest('/api/drop-feed/entries' + (qs ? '?' + qs : ''), { cache: 'no-store' }, dfEntriesRequest.begin());
  if (!r || !r.ok || !r.data) return;

  dropFeedLastVersion = Number(r.data.version || dropFeedLastVersion || 1);
  if (typeof r.data.totalCount === 'number')
    dropFeedTotalCount = r.data.totalCount;

  if (r.data.changed === false) return;

  dropFeedEntries = Array.isArray(r.data.entries) ? r.data.entries : [];
  if (Array.isArray(r.data.leagues))
    dropFeedLeagues = r.data.leagues;

  if (isDropFeedAdminActive()) {
    updateDropFeedListDom();
  }
}

function mountDropFeedAdmin(root) {
  if (!root) return;
  if (!dropFeedState) {
    root.innerHTML = `<div class="card studio-empty-note standalone">${lang === 'ru' ? 'Загрузка…' : 'Loading…'}</div>`;
    loadDropFeedAdmin();
    return;
  }
  renderDropFeedAdmin();
  loadDropFeedEntries(false);
  startDropFeedAdminPolling();
}

function formatDropFeedTime(iso) {
  if (!iso) return '—';
  const ts = Date.parse(iso);
  if (!Number.isFinite(ts)) return esc(iso);
  const diffSec = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (diffSec < 60) return lang === 'ru' ? `${diffSec} с назад` : `${diffSec}s ago`;
  const diffMin = Math.floor(diffSec / 60);
  if (diffMin < 60) return lang === 'ru' ? `${diffMin} мин назад` : `${diffMin}m ago`;
  const diffHr = Math.floor(diffMin / 60);
  if (diffHr < 24) return lang === 'ru' ? `${diffHr} ч назад` : `${diffHr}h ago`;
  const d = new Date(ts);
  return d.toISOString().slice(0, 16).replace('T', ' ') + ' UTC';
}

function dfIconKind(cat) {
  if (cat === 'unique' || cat === 'boss_unique') return 'unique';
  if (cat === 'currency' || cat === 'scarab') return 'currency';
  if (cat === 'awakened_foil') return 'gem';
  return 'item';
}

function renderDropFeedChips(listKey, items, datalistId, t) {
  const chips = (items || []).length === 0
    ? `<span class="df-chip-empty">${esc(t.emptyList)}</span>`
    : items.map((val, idx) =>
        `<span class="df-chip"><span>${esc(val)}</span><button type="button" class="df-chip-x" data-df-rm="${listKey}" data-df-idx="${idx}" aria-label="Remove">×</button></span>`
      ).join('');
  return `<div class="df-allow-block" data-df-list="${listKey}">
    <div class="df-allow-head">
      <strong>${esc(listKey === 'currency' ? t.allowCurrency : listKey === 'card' ? t.allowCard : t.allowScarab)} (${(items || []).length})</strong>
      <button type="button" class="btn sm" data-df-def="${listKey}">${esc(t.restoreDef)}</button>
    </div>
    <div class="df-chip-wrap">${chips}</div>
    <div class="df-allow-add">
      <input type="text" class="input-sm" list="${datalistId}" data-df-input="${listKey}" placeholder="${esc(t.addPh)}">
      <button type="button" class="btn sm" data-df-add="${listKey}">${esc(t.addBtn)}</button>
    </div>
  </div>`;
}

function renderDropFeedDatalist(id, items) {
  if (!Array.isArray(items) || items.length === 0) return `<datalist id="${id}"></datalist>`;
  const seen = new Set();
  const opts = [];
  for (const x of items) {
    if (!x || !x.name || seen.has(x.name)) continue;
    seen.add(x.name);
    opts.push(`<option value="${esc(x.name)}"></option>`);
  }
  return `<datalist id="${id}">${opts.join('')}</datalist>`;
}

function renderDropFeedEntryRows(entries, cfg, t, isAdmin) {
  if (!entries || entries.length === 0) {
    const hasFilter = !!(dropFeedFilterCat || dropFeedFilterLeague || dropFeedFilterQuery.trim());
    const msg = !cfg.enabled && dropFeedTotalCount === 0
      ? t.emptyFeedOff
      : hasFilter ? t.emptyFeedFiltered : t.emptyFeedNone;
    return `<div class="df-empty">${esc(msg)}</div>`;
  }

  return `<div class="df-list">${entries.map(e => {
    const cat = e.category || 'unique';
    const catLbl = (t.cats && t.cats[cat]) || cat;
    const iconHtml = typeof bsIco === 'function'
      ? bsIco(e.iconArt || '', dfIconKind(cat), 'df-ico')
      : '';
    const tags = [];
    if (e.tier) tags.push(`<span class="df-tag df-tag-tier">${esc(e.tier)}</span>`);
    if (e.stackSize > 1) tags.push(`<span class="df-tag">×${Number(e.stackSize)}</span>`);
    if (e.links >= 6) tags.push(`<span class="df-tag df-tag-link">${Number(e.links)}L</span>`);
    if (e.foil) tags.push(`<span class="df-tag df-tag-foil">${esc(t.foilTag)}</span>`);
    if (e.corrupted) tags.push(`<span class="df-tag df-tag-corrupt">${esc(t.corruptedTag)}</span>`);
    if (e.identified === false) tags.push(`<span class="df-tag df-tag-unid">${esc(t.unidentifiedTag)}</span>`);
    if (isAdmin && e.shadowBanned) tags.push(`<span class="df-tag df-tag-shadow">${esc(t.shadowBannedBadge)}</span>`);
    const baseSub = e.baseType && e.baseType !== e.itemName ? `<span class="df-base">${esc(e.baseType)}</span>` : '';
    const accPart = isAdmin && e.account ? ` <span class="df-acc">(${esc(e.account)})</span>` : '';
    const areaLvl = e.areaLevel > 0 ? ` · ${esc(t.areaLvlShort(e.areaLevel))}` : '';
    return `<div class="df-row df-cat-${esc(cat)}${e.shadowBanned ? ' is-shadow' : ''}">
      <div class="df-row-ico">${iconHtml}</div>
      <div class="df-row-main">
        <div class="df-row-top">
          <span class="df-cat-badge df-cat-${esc(cat)}">${esc(catLbl)}</span>
          <strong class="df-item-name">${esc(e.itemName)}</strong>
          ${baseSub}
          <span class="df-tags">${tags.join('')}</span>
        </div>
        <div class="df-row-meta">
          <span class="df-player">${esc(e.character || 'Exile')}${accPart}</span>
          <span class="df-sep">·</span>
          <span class="df-area">${esc(e.areaName || 'Wraeclast')}${areaLvl}</span>
          <span class="df-sep">·</span>
          <span class="df-league">${esc(e.league || 'Standard')}</span>
        </div>
      </div>
      <div class="df-row-time" title="${esc(e.timestampUtc || '')}">${formatDropFeedTime(e.timestampUtc)}</div>
    </div>`;
  }).join('')}</div>`;
}

function updateDropFeedListDom() {
  const t = dfT();
  const cfg = (dropFeedState && dropFeedState.config) || defaultDropFeedConfig();
  const listHost = $('dfEntriesHost');
  if (listHost) listHost.innerHTML = renderDropFeedEntryRows(dropFeedEntries, cfg, t, true);
  const kpiEl = $('dfKpiStoredVal');
  if (kpiEl) kpiEl.textContent = String(dropFeedTotalCount || dropFeedEntries.length || 0);
  const lgSel = $('dfFilterLeague');
  if (lgSel) {
    const prev = dropFeedFilterLeague;
    const opts = [`<option value="">${esc(t.allLeagues)}</option>`]
      .concat(dropFeedLeagues.map(lg => `<option value="${esc(lg)}"${lg === prev ? ' selected' : ''}>${esc(lg)}</option>`));
    lgSel.innerHTML = opts.join('');
    lgSel.value = prev;
  }
}

function renderDropFeedAdmin() {
  const root = $('chContent');
  if (!root || chSubTab !== 'dropfeed') return;
  const t = dfT();
  const cfg = (dropFeedState && dropFeedState.config) || defaultDropFeedConfig();
  const catalog = (dropFeedState && dropFeedState.catalog) || { currencies: [], cards: [], scarabs: [] };

  const badge = $('chActiveBadge');
  if (badge) {
    badge.textContent = cfg.enabled ? t.badgeOn : t.badgeOff;
    badge.className = 'badge' + (cfg.enabled ? ' ok' : '');
  }
  const subBtn = $('chSubBtnDropFeed');
  if (subBtn) subBtn.classList.toggle('has-draft', dropFeedDirty);

  const tierOptions = [0, 1, 2, 3, 4, 5, 6].map(n =>
    `<option value="${n}"${Number(cfg.maxUniqueTier) === n ? ' selected' : ''}>${n === 0 ? 'T0' : `T0–T${n}`}</option>`
  ).join('');

  const catOptions = [`<option value="">${esc(t.allCategories)}</option>`]
    .concat(Object.entries(t.cats).map(([k, v]) =>
      `<option value="${esc(k)}"${dropFeedFilterCat === k ? ' selected' : ''}>${esc(v)}</option>`
    )).join('');

  const lgOptions = [`<option value="">${esc(t.allLeagues)}</option>`]
    .concat(dropFeedLeagues.map(lg =>
      `<option value="${esc(lg)}"${dropFeedFilterLeague === lg ? ' selected' : ''}>${esc(lg)}</option>`
    )).join('');

  const dirtyBanner = dropFeedDirty
    ? `<div class="studio-notice warning ch-unsaved">${esc(t.unsavedHint)}</div>`
    : '';

  root.innerHTML = `${dirtyBanner}
    <div class="card df-settings-card${cfg.enabled ? ' is-modified' : ''}" id="dropFeedPanel">
      <div class="df-head">
        <div>
          <h3 class="df-title">${esc(t.settingsTitle)}</h3>
          <div class="df-sub">${esc(t.settingsSub)}</div>
        </div>
        <div class="df-head-actions">
          <button type="button" class="btn sm primary" id="btnDfSaveInline">${esc(t.saveBtn)}</button>
          <button type="button" class="btn sm danger" id="btnDfResetInline">${esc(t.resetBtn)}</button>
        </div>
      </div>

      <div class="df-kpis">
        <div class="kpi-tile"><span class="kpi-lbl">${esc(t.kpiStored)}</span><strong class="kpi-val" id="dfKpiStoredVal">${Number(dropFeedTotalCount || dropFeedState?.stats?.totalEntries || 0)}</strong></div>
        <div class="kpi-tile"><span class="kpi-lbl">${esc(t.kpiChat)}</span><strong class="kpi-val">${esc(cfg.enabled && cfg.announceInChat ? t.on : t.off)}</strong></div>
        <div class="kpi-tile"><span class="kpi-lbl">${esc(t.kpiPortal)}</span><strong class="kpi-val">${esc(cfg.enabled && cfg.showOnPortal ? t.on : t.off)}</strong></div>
        <div class="kpi-tile"><span class="kpi-lbl">${esc(t.kpiMaxTier)}</span><strong class="kpi-val">${cfg.includeUniques ? (cfg.maxUniqueTier === 0 ? 'T0' : `T0–T${cfg.maxUniqueTier}`) : esc(t.off)}</strong></div>
      </div>

      <div class="df-toggles-grid">
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="dfEnabled"${cfg.enabled ? ' checked' : ''}>
          <span><strong>${esc(t.enabled)}</strong><small>${esc(t.enabledHint)}</small></span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="dfAnnounceInChat"${cfg.announceInChat !== false ? ' checked' : ''}>
          <span>${esc(t.announceInChat)}</span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="dfShowOnPortal"${cfg.showOnPortal !== false ? ' checked' : ''}>
          <span>${esc(t.showOnPortal)}</span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="dfIncludeUniques"${cfg.includeUniques !== false ? ' checked' : ''}>
          <span>${esc(t.includeUniques)}</span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="dfIncludeBossUniques"${cfg.includeBossUniques !== false ? ' checked' : ''}>
          <span>${esc(t.includeBossUniques)}</span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="dfIncludeSixLinks"${cfg.includeSixLinks !== false ? ' checked' : ''}>
          <span>${esc(t.includeSixLinks)}</span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="dfIncludeAwakenedAndFoil"${cfg.includeAwakenedAndFoil !== false ? ' checked' : ''}>
          <span>${esc(t.includeAwakenedAndFoil)}</span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="dfRevealUnid"${cfg.revealUnidentifiedUniqueName !== false ? ' checked' : ''}>
          <span>${esc(t.revealUnidUnique)}</span>
        </label>
      </div>

      <div class="df-params-row">
        <div class="field">
          <label for="dfMaxUniqueTier">${esc(t.maxUniqueTier)}</label>
          <select id="dfMaxUniqueTier" class="input">${tierOptions}</select>
        </div>
        <div class="field">
          <label for="dfMaxHistory">${esc(t.maxHistory)}</label>
          <input type="number" id="dfMaxHistory" class="input" min="50" max="500" step="10" value="${Number(cfg.maxHistoryEntries || 300)}">
        </div>
      </div>

      <div class="df-allow-grid">
        ${renderDropFeedChips('currency', cfg.includeCurrencyAllowlist, 'dfDatalistCurrency', t)}
        ${renderDropFeedChips('card', cfg.includeCardAllowlist, 'dfDatalistCard', t)}
        ${renderDropFeedChips('scarab', cfg.includeScarabAllowlist, 'dfDatalistScarab', t)}
      </div>
      ${renderDropFeedDatalist('dfDatalistCurrency', catalog.currencies)}
      ${renderDropFeedDatalist('dfDatalistCard', catalog.cards)}
      ${renderDropFeedDatalist('dfDatalistScarab', catalog.scarabs)}
    </div>

    <div class="card df-feed-card">
      <div class="df-head">
        <div>
          <h3 class="df-title">${esc(t.feedTitle)}</h3>
          <div class="df-sub">${esc(t.feedPollHint)}</div>
        </div>
        <div class="df-head-actions">
          <button type="button" class="btn sm" id="btnDfRefresh">${esc(t.refresh)}</button>
          <button type="button" class="btn sm danger" id="btnDfClear">${esc(t.clearFeed)}</button>
        </div>
      </div>
      <div class="df-toolbar">
        <select id="dfFilterCat" class="input-sm">${catOptions}</select>
        <select id="dfFilterLeague" class="input-sm">${lgOptions}</select>
        <input type="search" id="dfFilterSearch" class="input-sm df-search" value="${esc(dropFeedFilterQuery)}" placeholder="${esc(t.searchPh)}">
      </div>
      <div id="dfEntriesHost">${renderDropFeedEntryRows(dropFeedEntries, cfg, t, true)}</div>
    </div>`;

  bindDropFeedAdminEvents();
}

function readDropFeedFormIntoConfig() {
  if (!dropFeedState) dropFeedState = { config: defaultDropFeedConfig() };
  const cur = dropFeedState.config || defaultDropFeedConfig();
  const maxTier = Math.min(6, Math.max(0, Math.trunc(Number($('dfMaxUniqueTier')?.value ?? cur.maxUniqueTier ?? 1))));
  const rawMaxH = Number($('dfMaxHistory')?.value ?? cur.maxHistoryEntries ?? 300);
  const maxH = Number.isFinite(rawMaxH) ? Math.min(500, Math.max(50, Math.trunc(rawMaxH))) : 300;
  dropFeedState.config = {
    ...cur,
    enabled: !!$('dfEnabled')?.checked,
    announceInChat: !!$('dfAnnounceInChat')?.checked,
    showOnPortal: !!$('dfShowOnPortal')?.checked,
    includeUniques: !!$('dfIncludeUniques')?.checked,
    maxUniqueTier: maxTier,
    includeBossUniques: !!$('dfIncludeBossUniques')?.checked,
    includeSixLinks: !!$('dfIncludeSixLinks')?.checked,
    includeAwakenedAndFoil: !!$('dfIncludeAwakenedAndFoil')?.checked,
    revealUnidentifiedUniqueName: !!$('dfRevealUnid')?.checked,
    maxHistoryEntries: maxH,
  };
  return dropFeedState.config;
}

function bindDropFeedAdminEvents() {
  const markDirty = () => {
    readDropFeedFormIntoConfig();
    dropFeedDirty = true;
    const subBtn = $('chSubBtnDropFeed');
    if (subBtn) subBtn.classList.add('has-draft');
    if (typeof studioNav !== 'undefined') studioNav.refresh('challenges');
  };

  for (const id of ['dfEnabled', 'dfAnnounceInChat', 'dfShowOnPortal', 'dfIncludeUniques', 'dfIncludeBossUniques', 'dfIncludeSixLinks', 'dfIncludeAwakenedAndFoil', 'dfRevealUnid', 'dfMaxUniqueTier', 'dfMaxHistory']) {
    const el = $(id);
    if (el) el.onchange = markDirty;
  }

  const listProp = key => key === 'currency'
    ? 'includeCurrencyAllowlist'
    : key === 'card'
      ? 'includeCardAllowlist'
      : 'includeScarabAllowlist';

  document.querySelectorAll('#dropFeedPanel [data-df-rm]').forEach(btn => {
    btn.onclick = () => {
      const key = btn.dataset.dfRm;
      const idx = Number(btn.dataset.dfIdx);
      const cfg = readDropFeedFormIntoConfig();
      const prop = listProp(key);
      const next = [...(cfg[prop] || [])];
      if (idx >= 0 && idx < next.length) next.splice(idx, 1);
      dropFeedState.config = { ...cfg, [prop]: next };
      dropFeedDirty = true;
      renderDropFeedAdmin();
    };
  });

  const addItem = key => {
    const input = document.querySelector(`#dropFeedPanel [data-df-input="${key}"]`);
    const val = (input?.value || '').trim();
    if (!val) return;
    const cfg = readDropFeedFormIntoConfig();
    const prop = listProp(key);
    const cur = [...(cfg[prop] || [])];
    if (!cur.some(x => x.toLowerCase() === val.toLowerCase())) {
      cur.push(val);
      dropFeedState.config = { ...cfg, [prop]: cur };
      dropFeedDirty = true;
    }
    renderDropFeedAdmin();
  };

  document.querySelectorAll('#dropFeedPanel [data-df-add]').forEach(btn => {
    btn.onclick = () => addItem(btn.dataset.dfAdd);
  });
  document.querySelectorAll('#dropFeedPanel [data-df-input]').forEach(inp => {
    inp.onkeydown = e => {
      if (e.key === 'Enter') {
        e.preventDefault();
        addItem(inp.dataset.dfInput);
      }
    };
  });
  document.querySelectorAll('#dropFeedPanel [data-df-def]').forEach(btn => {
    btn.onclick = () => {
      const key = btn.dataset.dfDef;
      const defs = dropFeedState?.defaults || {};
      const fallback = defaultDropFeedConfig();
      const prop = listProp(key);
      const items = key === 'currency'
        ? (defs.currency || fallback.includeCurrencyAllowlist)
        : key === 'card'
          ? (defs.card || fallback.includeCardAllowlist)
          : (defs.scarab || fallback.includeScarabAllowlist);
      const cfg = readDropFeedFormIntoConfig();
      dropFeedState.config = { ...cfg, [prop]: [...items] };
      dropFeedDirty = true;
      renderDropFeedAdmin();
    };
  });

  if ($('btnDfSaveInline')) $('btnDfSaveInline').onclick = () => saveDropFeedConfig();
  if ($('btnDfResetInline')) $('btnDfResetInline').onclick = () => resetDropFeedConfig();
  if ($('btnDfRefresh')) $('btnDfRefresh').onclick = () => { dropFeedLastVersion = 0; loadDropFeedEntries(false); };
  if ($('btnDfClear')) $('btnDfClear').onclick = () => clearDropFeedHistory();

  const catSel = $('dfFilterCat');
  if (catSel) {
    catSel.onchange = () => {
      dropFeedFilterCat = catSel.value;
      dropFeedLastVersion = 0;
      loadDropFeedEntries(false);
    };
  }
  const lgSel = $('dfFilterLeague');
  if (lgSel) {
    lgSel.onchange = () => {
      dropFeedFilterLeague = lgSel.value;
      dropFeedLastVersion = 0;
      loadDropFeedEntries(false);
    };
  }
  const srch = $('dfFilterSearch');
  if (srch) {
    srch.oninput = () => {
      dropFeedFilterQuery = srch.value;
      clearTimeout(dropFeedSearchTimer);
      dropFeedSearchTimer = setTimeout(() => {
        dropFeedLastVersion = 0;
        loadDropFeedEntries(false);
      }, 220);
    };
  }
}

async function saveDropFeedConfig() {
  const cfg = readDropFeedFormIntoConfig();
  const r = await apiRequest('/api/drop-feed/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(cfg),
  }, dfConfigRequest.begin());
  if (!r || !r.ok) {
    toast(dfT().toastErr(r?.data?.error || 'HTTP ' + (r?.status || '?')));
    return;
  }
  const prevCat = dropFeedState?.catalog || null;
  dropFeedState = r.data;
  if (!dropFeedState.catalog && prevCat) dropFeedState.catalog = prevCat;
  dropFeedDirty = false;
  if (typeof loadRevisions === 'function') loadRevisions();
  if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
  renderDropFeedAdmin();
  toast(dfT().toastSaved);
}

async function resetDropFeedConfig() {
  if (!(await bsConfirm(dfT().confirmReset))) return;
  const r = await apiRequest('/api/drop-feed/reset', { method: 'POST' }, dfConfigRequest.begin());
  if (!r || !r.ok) {
    toast(dfT().toastErr(r?.data?.error || 'HTTP ' + (r?.status || '?')));
    return;
  }
  const prevCat = dropFeedState?.catalog || null;
  dropFeedState = r.data;
  if (!dropFeedState.catalog && prevCat) dropFeedState.catalog = prevCat;
  dropFeedDirty = false;
  if (typeof loadRevisions === 'function') loadRevisions();
  if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
  renderDropFeedAdmin();
  toast(dfT().toastReset);
}

async function clearDropFeedHistory() {
  if (!(await bsConfirm(dfT().confirmClear))) return;
  const r = await apiRequest('/api/drop-feed/clear', { method: 'POST' });
  if (!r || !r.ok) {
    toast(dfT().toastErr(r?.data?.error || 'HTTP ' + (r?.status || '?')));
    return;
  }
  dropFeedEntries = [];
  dropFeedTotalCount = 0;
  dropFeedLastVersion = Number(r.data?.version || 1);
  updateDropFeedListDom();
  toast(dfT().toastCleared);
}
