// ===== DROP FEED ADMIN SUBTAB (7075) — PURE DOM + BSUI CARDS =====
let dropFeedLoaded = false;
let dropFeedState = null;       // { config, stats, defaults, catalog, categories, feedVersion }
let dropFeedEntries = [];       // DropFeedEntry[]
let dropFeedLeagues = [];       // string[]
let dropFeedTotalCount = 0;
let dropFeedDirty = false;
let dropFeedLastVersion = 0;
let dropFeedPollTimer = null;
let dropFeedVisBound = false;
let dropFeedController = null;
const dfConfigRequest = latestRequest();
const dfEntriesRequest = latestRequest();

const DROP_FEED_I18N = {
  ru: {
    badgeOn: 'Лента включена',
    badgeOff: 'Выключено',
    settingsTitle: 'Настройки ленты редкого дропа',
    settingsSub: 'Мульти-теги, раздельные каналы (игровой чат 0x0017 и веб-лента / портал 7076), защита неопознанных уников и белые списки. Изменения настроек записываются в ревизии отдельно от журнала дропов.',
    cardCoreTitle: 'Основные настройки и каналы',
    cardCoreDesc: 'Управление активностью ленты, каналами публикации и защитой неопознанных уников.',
    cardRareTitle: 'Редкие категории (включены по умолчанию)',
    cardRareDesc: 'Покрывают ключевые редкие находки без спама в чате и ленте.',
    cardOptTitle: 'Опциональные категории (выключены по умолчанию)',
    cardOptDesc: 'Включайте по желанию — могут чаще срабатывать на высокоуровневых картах.',
    cardAllowTitle: 'Белые списки (независимо от весов и тиров)',
    cardAllowDesc: 'Особо ценные уники, валюта, гадальные карты и редкие скарабеи.',
    enabled: 'Включить ленту редкого дропа',
    enabledHint: 'При отключении хуки дропа выходят за O(1) без аллокаций и ничего не записывают.',
    announceInChat: 'Объявлять в игровом чате (линк предмета 0x0017)',
    publishToWebFeed: 'Записывать находки в веб-ленту и историю на диске',
    showOnPortal: 'Показывать вкладку «Лента дропа» на гостевом портале 7076',
    revealUnidUnique: 'Показывать название неопознанного уника (при выкл. скрываются имя, тир, моды и иконка подменяется базовой)',
    maxHistory: 'Лимит записей истории (50–500)',
    chatExcludeLbl: 'Исключить из игрового чата (оставить только в веб-ленте)',
    chatExcludeHint: 'Отмеченные категории записываются в веб-ленту, но не спамят в общий чат.',
    includeUniques: 'Уникальные предметы по тиру',
    maxUniqueTier: 'Макс. тир уника',
    includeUniqueAllow: 'Белый список особо ценных уников (игнорирует тир весов)',
    includeUberUniques: 'Убер-уники (Uber-пул боссов)',
    includeBossUniques: 'Босс-уники (EncounterOnly / пулы боссов)',
    includeFoulborn: 'Foulborn / Vestigial предметы',
    includeReliquaryKeys: 'Ключи реликвария и Valdo Puzzle Box',
    includeUberFragments: 'Убер-фрагменты боссов (Cosmic / Reality / Devouring и др.)',
    includeIdols: 'Уникальные и высокотировые редкие Идолы',
    includeLeagueSpecial: 'Лиговые предметы: Татуировки, Знамения и Allflame',
    includeAwakenedAndFoil: 'Пробуждённые камни (Awakened) и Foil / Reliquary',
    includeHighLevelGems: 'Камни 21/20, 21/23, 20/23 и Vaal 21',
    includeCosmetics: 'Косметика (MTX / Питомцы / Убежища / Mystery Box)',
    includeSixLinks: '6-линки (6 связанных гнёзд)',
    includeFractured: 'Фрактурные предметы (Fractured)',
    fracturedMinIlvl: 'Мин. ilvl фрактура (0 = любой)',
    includeSynthesised: 'Синтезированные предметы (Synthesised)',
    includeDoubleCorrupt: 'Двойные осквернения (2+ имплицита), Heist-базы и Replica',
    includeRareJewelsMaps: 'Карты T17 и Cluster / Abyss самоцветы высокого ilvl',
    rareJewelMinIlvl: 'Мин. ilvl самоцветов (0 = любой)',
    allowUnique: 'Особо ценные уники',
    allowCurrency: 'Валюта',
    allowCard: 'Гадальные карты',
    allowScarab: 'Скарабеи',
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
    feedPollHint: 'Автообновление каждые 4 с · клик по строке раскрывает свойства',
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
    loading: 'Загрузка…',
    saveBtn: 'Сохранить',
    resetBtn: 'Сбросить',
    cats: {
      uber_unique: 'Убер-уник',
      boss_unique: 'Босс-уник',
      unique: 'Уник',
      currency: 'Валюта',
      card: 'Карта',
      scarab: 'Скарабей',
      reliquary_key: 'Ключ / Valdo',
      uber_fragment: 'Убер-фрагмент',
      awakened_foil: 'Awakened / Foil',
      foulborn_vestigial: 'Foulborn / Vestigial',
      idol: 'Идол',
      league_special: 'Лига (Тату/Знамения)',
      six_link: '6-линк',
      fractured: 'Фрактур',
      synthesised: 'Синтез',
      influenced_double_corrupt: '2×Оскв. / Heist',
      rare_jewels_maps: 'T17 / Самоцвет',
      mtx: 'MTX',
      mystery_box: 'Коробка MTX',
    },
  },
  en: {
    badgeOn: 'Feed enabled',
    badgeOff: 'Disabled',
    settingsTitle: 'Rare Drop Feed Settings',
    settingsSub: 'Multi-tag rules, separate in-game chat (0x0017) vs web feed / portal 7076 channels, unidentified unique privacy protection, and allowlists. Config revisions are tracked separately from drop history.',
    cardCoreTitle: 'Core Settings & Channels',
    cardCoreDesc: 'Control master activation, publication channels, and unidentified unique masking.',
    cardRareTitle: 'Core Rare Categories (Enabled by Default)',
    cardRareDesc: 'Covers high-value drops without spamming chat or the live feed.',
    cardOptTitle: 'Optional Categories (Disabled by Default)',
    cardOptDesc: 'Opt-in rules that may fire more frequently in endgame maps.',
    cardAllowTitle: 'Allowlists (Independent of Weights & Tiers)',
    cardAllowDesc: 'Chase uniques, currency, divination cards, and rare scarabs.',
    enabled: 'Enable rare drop feed',
    enabledHint: 'When disabled, drop observers return in O(1) with zero allocations.',
    announceInChat: 'Announce in in-game chat (native 0x0017 item link)',
    publishToWebFeed: 'Record drops in web feed and disk history',
    showOnPortal: 'Show Drop Feed tab on guest portal 7076',
    revealUnidUnique: 'Reveal unidentified unique name (when off: hides name, tier, mods & swaps icon to base)',
    maxHistory: 'Max history entries (50-500)',
    chatExcludeLbl: 'Exclude from in-game chat (keep in web feed only)',
    chatExcludeHint: 'Selected categories still appear in the web feed without announcing in chat.',
    includeUniques: 'Tiered unique items',
    maxUniqueTier: 'Max unique tier',
    includeUniqueAllow: 'Chase unique allowlist (ignores weight tier)',
    includeUberUniques: 'Uber uniques (Uber boss pools)',
    includeBossUniques: 'Boss uniques (EncounterOnly / boss pools)',
    includeFoulborn: 'Foulborn / Vestigial items',
    includeReliquaryKeys: 'Reliquary Keys & Valdo Puzzle Box',
    includeUberFragments: 'Uber boss fragments (Cosmic / Reality / Devouring, etc.)',
    includeIdols: 'Unique & high-tier rare Idols',
    includeLeagueSpecial: 'League specials: Tattoos, Omens & Allflame Embers',
    includeAwakenedAndFoil: 'Awakened gems & Foil / Reliquary items',
    includeHighLevelGems: 'Gems 21/20, 21/23, 20/23 & Vaal 21',
    includeCosmetics: 'Cosmetics (MTX / Pets / Hideouts / Mystery Boxes)',
    includeSixLinks: '6-links (6 linked sockets)',
    includeFractured: 'Fractured items',
    fracturedMinIlvl: 'Min fractured ilvl (0 = any)',
    includeSynthesised: 'Synthesised items',
    includeDoubleCorrupt: 'Double-corrupted implicits (2+), Heist bases & Replicas',
    includeRareJewelsMaps: 'T17 maps & high-ilvl Cluster / Abyss jewels',
    rareJewelMinIlvl: 'Min jewel ilvl (0 = any)',
    allowUnique: 'Chase uniques',
    allowCurrency: 'Currency',
    allowCard: 'Divination cards',
    allowScarab: 'Scarabs',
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
    feedPollHint: 'Auto-refreshes every 4s · click a row to inspect details',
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
    loading: 'Loading…',
    saveBtn: 'Save',
    resetBtn: 'Reset',
    cats: {
      uber_unique: 'Uber Unique',
      boss_unique: 'Boss Unique',
      unique: 'Unique',
      currency: 'Currency',
      card: 'Div. Card',
      scarab: 'Scarab',
      reliquary_key: 'Key / Valdo',
      uber_fragment: 'Uber Fragment',
      awakened_foil: 'Awakened / Foil',
      foulborn_vestigial: 'Foulborn / Vestigial',
      idol: 'Idol',
      league_special: 'League Special',
      six_link: '6-Link',
      fractured: 'Fractured',
      synthesised: 'Synthesised',
      influenced_double_corrupt: '2xCorrupt / Heist',
      rare_jewels_maps: 'T17 / Jewel',
      mtx: 'MTX',
      mystery_box: 'Mystery Box',
    },
  },
};

const DF_CHAT_EXCLUDABLE_CATS = [
  'six_link', 'fractured', 'synthesised', 'rare_jewels_maps',
  'influenced_double_corrupt', 'league_special', 'foulborn_vestigial', 'idol', 'scarab', 'mtx',
];

function dfT() {
  return DROP_FEED_I18N[lang] || DROP_FEED_I18N.ru;
}

function defaultDropFeedConfig() {
  return {
    enabled: false,
    announceInChat: true,
    publishToWebFeed: true,
    showOnPortal: true,
    chatExcludedCategories: ['six_link', 'fractured', 'synthesised', 'rare_jewels_maps'],
    maxHistoryEntries: 300,
    includeUniques: true,
    maxUniqueTier: 1,
    includeUniqueAllowlistEnabled: true,
    includeUniqueAllowlist: [
      'Mageblood', 'Headhunter', 'Original Sin', 'Nimis', 'Progenesis',
      'Ashes of the Stars', "Watcher's Eye", 'Forbidden Flame', 'Forbidden Flesh',
      'Glorious Vanity', 'Lethal Pride', 'Brutal Restraint', 'Militant Faith',
      'Elegant Hubris', 'Defiance of Destiny', 'The Squire', "Kalandra's Touch",
    ],
    includeBossUniques: true,
    includeUberUniques: true,
    includeFoulbornAndVestigial: true,
    includeReliquaryKeys: true,
    includeUberFragments: true,
    includeIdols: true,
    includeLeagueSpecial: true,
    includeAwakenedAndFoil: true,
    includeHighLevelGems: true,
    includeCosmetics: true,
    includeSixLinks: false,
    includeFractured: false,
    fracturedMinItemLevel: 82,
    includeSynthesised: false,
    includeInfluencedDoubleCorrupt: false,
    includeRareJewelsAndMaps: false,
    rareJewelMinItemLevel: 84,
    includeCurrencyAllowlist: [
      'Mirror of Kalandra', "Hinekora's Lock", 'Divine Orb',
      'Reflecting Mist', 'Sacred Orb', 'Fracturing Orb',
    ],
    includeCardAllowlist: [
      'The Apothecary', 'House of Mirrors', 'The Doctor',
      'Unrequited Love', 'The Price of Devotion', 'The Fiend', 'Seven Years Bad Luck',
    ],
    includeScarabAllowlist: [
      'Horned Scarab of Tradition', 'Horned Scarab of Preservation',
      'Horned Scarab of Glittering', 'Horned Scarab of Bloodlines',
      'Horned Scarab of Awakening', 'Horned Scarab of Pandemonium',
      'Legion Scarab of Eternal Conflict', 'Blight Scarab of Blooming',
      'Blight Scarab of Invigoration', 'Harvest Scarab of Cornucopia',
      'Domination Scarab of Terrors', 'Essence Scarab of Calcification',
      'Ultimatum Scarab of Catalysing', 'Ambush Scarab of Containment',
      'Cartography Scarab of Risk', 'Divination Scarab of Pilfering',
    ],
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
  globalThis.bsAdmin?.rememberConfig(dropFeedState);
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
    updateDropFeedListDom(incremental);
  }
}

function mountDropFeedAdmin(root) {
  if (!root) return;
  if (!dropFeedState) {
    root.replaceChildren(dropFeedView.el('div', 'card studio-empty-note standalone', dfT().loading));
    loadDropFeedAdmin();
    return;
  }
  renderDropFeedAdmin();
  loadDropFeedEntries(false);
  startDropFeedAdminPolling();
}

function updateDropFeedListDom(isLivePoll) {
  const kpiEl = $('dfKpiStoredVal');
  if (kpiEl) kpiEl.textContent = String(dropFeedTotalCount || dropFeedEntries.length || 0);
  if (dropFeedController) {
    dropFeedController.setLang(lang);
    dropFeedController.setData(dropFeedEntries, dropFeedLeagues, dropFeedTotalCount, !!isLivePoll);
  }
}

function dfListProp(key) {
  if (key === 'unique') return 'includeUniqueAllowlist';
  if (key === 'currency') return 'includeCurrencyAllowlist';
  if (key === 'card') return 'includeCardAllowlist';
  return 'includeScarabAllowlist';
}

function buildAllowlistBlock(listKey, title, items, datalistId, t, onMutate) {
  const { el } = dropFeedView;
  const block = el('div', 'df-allow-block');
  block.dataset.dfList = listKey;

  const head = el('div', 'df-allow-head');
  head.append(el('strong', '', `${title} (${(items || []).length})`));
  const defBtn = el('button', 'btn sm', t.restoreDef, { type: 'button' });
  defBtn.onclick = () => {
    const defs = dropFeedState?.defaults || {};
    const fb = defaultDropFeedConfig();
    const prop = dfListProp(listKey);
    const preset = listKey === 'unique' ? (defs.unique || fb.includeUniqueAllowlist)
      : listKey === 'currency' ? (defs.currency || fb.includeCurrencyAllowlist)
      : listKey === 'card' ? (defs.card || fb.includeCardAllowlist)
      : (defs.scarab || fb.includeScarabAllowlist);
    onMutate(prop, [...preset]);
  };
  head.append(defBtn);

  const chipWrap = el('div', 'df-chip-wrap');
  if (!items || items.length === 0) {
    chipWrap.append(el('span', 'df-chip-empty', t.emptyList));
  } else {
    items.forEach((val, idx) => {
      const chip = el('span', 'df-chip');
      chip.append(el('span', '', val));
      const rm = el('button', 'df-chip-x', '×', { type: 'button' });
      rm.setAttribute('aria-label', 'Remove ' + val);
      rm.onclick = () => {
        const next = [...items];
        next.splice(idx, 1);
        onMutate(dfListProp(listKey), next);
      };
      chip.append(rm);
      chipWrap.append(chip);
    });
  }

  const addRow = el('div', 'df-allow-add');
  const inp = el('input', 'input-sm', null, { type: 'text', placeholder: t.addPh });
  inp.setAttribute('list', datalistId);
  const addBtn = el('button', 'btn sm', t.addBtn, { type: 'button' });
  const doAdd = () => {
    const val = (inp.value || '').trim();
    if (!val) return;
    const cur = [...(items || [])];
    if (!cur.some(x => x.toLowerCase() === val.toLowerCase())) {
      cur.push(val);
      onMutate(dfListProp(listKey), cur);
    }
  };
  addBtn.onclick = doAdd;
  inp.onkeydown = e => {
    if (e.key === 'Enter') {
      e.preventDefault();
      doAdd();
    }
  };
  addRow.append(inp, addBtn);

  block.append(head, chipWrap, addRow);
  return block;
}

function buildDatalist(id, items) {
  const dl = document.createElement('datalist');
  dl.id = id;
  if (!Array.isArray(items)) return dl;
  const seen = new Set();
  for (const x of items) {
    if (!x || !x.name || seen.has(x.name)) continue;
    seen.add(x.name);
    const opt = document.createElement('option');
    opt.value = x.name;
    dl.append(opt);
  }
  return dl;
}

function renderDropFeedAdmin() {
  const root = $('chContent');
  if (!root || chSubTab !== 'dropfeed') return;
  const t = dfT();
  const cfg = { ...defaultDropFeedConfig(), ...(dropFeedState && dropFeedState.config) };
  const catalog = (dropFeedState && dropFeedState.catalog) || { uniques: [], currencies: [], cards: [], scarabs: [] };
  const { el } = dropFeedView;

  const badge = $('chActiveBadge');
  if (badge) {
    badge.textContent = cfg.enabled ? t.badgeOn : t.badgeOff;
    badge.className = 'badge' + (cfg.enabled ? ' ok' : '');
  }
  const subBtn = $('chSubBtnDropFeed');
  if (subBtn) subBtn.classList.toggle('has-draft', dropFeedDirty);

  const markDirty = () => {
    readDropFeedFormIntoConfig();
    dropFeedDirty = true;
    const sb = $('chSubBtnDropFeed');
    if (sb) sb.classList.add('has-draft');
    if (typeof studioNav !== 'undefined') studioNav.refresh('challenges');
  };

  const makeToggle = (opts) => {
    const lbl = el('label', 'chk-label df-chk');
    const cb = el('input', 'bs-toggle', null, { type: 'checkbox', id: opts.id, checked: !!opts.checked });
    cb.onchange = markDirty;
    const textWrap = el('span');
    if (opts.hint) {
      textWrap.append(el('strong', '', opts.label), el('small', '', opts.hint));
    } else {
      textWrap.textContent = opts.label;
    }
    lbl.append(cb, textWrap);
    return lbl;
  };

  const makeNumberField = (opts) => {
    const wrap = el('div', 'field df-num-field');
    const lbl = el('label', '', opts.label);
    lbl.setAttribute('for', opts.id);
    const inp = el('input', 'input-sm', null, {
      type: 'number', id: opts.id, min: opts.min, max: opts.max, step: opts.step, value: Number(opts.value),
    });
    inp.onchange = markDirty;
    wrap.append(lbl, inp);
    return wrap;
  };

  const frag = document.createDocumentFragment();
  if (dropFeedDirty) {
    frag.append(el('div', 'studio-notice warning ch-unsaved', t.unsavedHint));
  }

  // Settings shell card
  const settingsWrap = el('div', 'card df-settings-card' + (cfg.enabled ? ' is-modified' : ''));
  settingsWrap.id = 'dropFeedPanel';

  const head = el('div', 'df-head');
  const titleWrap = el('div');
  titleWrap.append(el('h3', 'df-title', t.settingsTitle), el('div', 'df-sub', t.settingsSub));
  head.append(titleWrap);

  const kpis = el('div', 'df-kpis');
  const addKpi = (lbl, val, props) => {
    const tile = el('div', 'kpi-tile');
    const vEl = el('strong', 'kpi-val', val, props);
    tile.append(el('span', 'kpi-lbl', lbl), vEl);
    kpis.append(tile);
  };
  addKpi(t.kpiStored, String(dropFeedTotalCount || dropFeedState?.stats?.totalEntries || 0), { id: 'dfKpiStoredVal' });
  addKpi(t.kpiChat, cfg.enabled && cfg.announceInChat ? t.on : t.off);
  addKpi(t.kpiPortal, cfg.enabled && cfg.publishToWebFeed && cfg.showOnPortal ? t.on : t.off);
  addKpi(t.kpiMaxTier, cfg.includeUniques ? (cfg.maxUniqueTier === 0 ? 'T0' : `T0–T${cfg.maxUniqueTier}`) : t.off);

  // 2-column BSUI group cards grid
  const cardsGrid = el('div', 'df-bsui-grid');

  // Card 1: Core & Channels
  const cCore = BSUI.createGroupCard({ id: 'dfCardCore' });
  cCore.setHeader(t.cardCoreTitle, t.cardCoreDesc);
  cCore.body.classList.add('df-card-stack');
  cCore.body.append(
    makeToggle({ id: 'dfEnabled', label: t.enabled, checked: cfg.enabled, hint: t.enabledHint }),
    makeToggle({ id: 'dfAnnounceInChat', label: t.announceInChat, checked: cfg.announceInChat !== false }),
    makeToggle({ id: 'dfPublishToWebFeed', label: t.publishToWebFeed, checked: cfg.publishToWebFeed !== false }),
    makeToggle({ id: 'dfShowOnPortal', label: t.showOnPortal, checked: cfg.showOnPortal !== false }),
    makeToggle({ id: 'dfRevealUnid', label: t.revealUnidUnique, checked: cfg.revealUnidentifiedUniqueName !== false }),
    makeNumberField({ id: 'dfMaxHistory', label: t.maxHistory, value: cfg.maxHistoryEntries ?? 300, min: 50, max: 500, step: 10 })
  );

  // Chat excluded categories chips
  const exclWrap = el('div', 'df-chat-excl');
  exclWrap.append(el('div', 'df-chat-excl-lbl', t.chatExcludeLbl), el('small', 'df-chat-excl-hint', t.chatExcludeHint));
  const exclChips = el('div', 'df-chat-excl-chips');
  const exclSet = new Set((cfg.chatExcludedCategories || []).map(x => String(x).toLowerCase()));
  for (const catKey of DF_CHAT_EXCLUDABLE_CATS) {
    const active = exclSet.has(catKey);
    const chip = el('button', 'df-excl-pill' + (active ? ' is-excluded' : ''), t.cats[catKey] || catKey, { type: 'button' });
    chip.setAttribute('aria-pressed', String(active));
    chip.onclick = () => {
      const curCfg = readDropFeedFormIntoConfig();
      const set = new Set((curCfg.chatExcludedCategories || []).map(x => String(x).toLowerCase()));
      if (set.has(catKey)) set.delete(catKey);
      else set.add(catKey);
      dropFeedState.config = { ...curCfg, chatExcludedCategories: [...set] };
      dropFeedDirty = true;
      if (typeof studioNav !== 'undefined') studioNav.refresh('challenges');
      renderDropFeedAdmin();
    };
    exclChips.append(chip);
  }
  exclWrap.append(exclChips);
  cCore.body.append(exclWrap);

  // Card 2: Core Rare Categories (Default ON)
  const cRare = BSUI.createGroupCard({ id: 'dfCardRare' });
  cRare.setHeader(t.cardRareTitle, t.cardRareDesc);
  cRare.body.classList.add('df-card-stack');

  const tierRow = el('div', 'df-inline-param');
  tierRow.append(makeToggle({ id: 'dfIncludeUniques', label: t.includeUniques, checked: cfg.includeUniques !== false }));
  const tierSelWrap = el('div', 'field df-tier-field');
  const tierLbl = el('label', '', t.maxUniqueTier);
  tierLbl.setAttribute('for', 'dfMaxUniqueTier');
  const tierSel = el('select', 'input-sm', null, { id: 'dfMaxUniqueTier' });
  for (const n of [0, 1, 2, 3, 4, 5, 6]) {
    tierSel.append(el('option', '', n === 0 ? 'T0' : `T0–T${n}`, { value: String(n) }));
  }
  tierSel.value = String(cfg.maxUniqueTier ?? 1);
  tierSel.onchange = markDirty;
  tierSelWrap.append(tierLbl, tierSel);
  tierRow.append(tierSelWrap);

  cRare.body.append(
    tierRow,
    makeToggle({ id: 'dfIncludeUniqueAllow', label: t.includeUniqueAllow, checked: cfg.includeUniqueAllowlistEnabled !== false }),
    makeToggle({ id: 'dfIncludeUberUniques', label: t.includeUberUniques, checked: cfg.includeUberUniques !== false }),
    makeToggle({ id: 'dfIncludeBossUniques', label: t.includeBossUniques, checked: cfg.includeBossUniques !== false }),
    makeToggle({ id: 'dfIncludeFoulborn', label: t.includeFoulborn, checked: cfg.includeFoulbornAndVestigial !== false }),
    makeToggle({ id: 'dfIncludeReliquaryKeys', label: t.includeReliquaryKeys, checked: cfg.includeReliquaryKeys !== false }),
    makeToggle({ id: 'dfIncludeUberFragments', label: t.includeUberFragments, checked: cfg.includeUberFragments !== false }),
    makeToggle({ id: 'dfIncludeIdols', label: t.includeIdols, checked: cfg.includeIdols !== false }),
    makeToggle({ id: 'dfIncludeLeagueSpecial', label: t.includeLeagueSpecial, checked: cfg.includeLeagueSpecial !== false }),
    makeToggle({ id: 'dfIncludeAwakenedAndFoil', label: t.includeAwakenedAndFoil, checked: cfg.includeAwakenedAndFoil !== false }),
    makeToggle({ id: 'dfIncludeHighLevelGems', label: t.includeHighLevelGems, checked: cfg.includeHighLevelGems !== false }),
    makeToggle({ id: 'dfIncludeCosmetics', label: t.includeCosmetics, checked: cfg.includeCosmetics !== false })
  );

  // Card 3: Optional Anti-Spam Categories (Default OFF)
  const cOpt = BSUI.createGroupCard({ id: 'dfCardOpt', fullWidth: true });
  cOpt.setHeader(t.cardOptTitle, t.cardOptDesc);
  cOpt.body.classList.add('df-opt-grid');
  cOpt.body.append(
    makeToggle({ id: 'dfIncludeSixLinks', label: t.includeSixLinks, checked: !!cfg.includeSixLinks }),
    makeToggle({ id: 'dfIncludeSynthesised', label: t.includeSynthesised, checked: !!cfg.includeSynthesised }),
    makeToggle({ id: 'dfIncludeDoubleCorrupt', label: t.includeDoubleCorrupt, checked: !!cfg.includeInfluencedDoubleCorrupt }),
    el('div', 'df-opt-pair', null),
    el('div', 'df-opt-pair', null)
  );
  // Fill the two toggle+ilvl pairs cleanly
  const optPairs = cOpt.body.querySelectorAll('.df-opt-pair');
  optPairs[0].append(
    makeToggle({ id: 'dfIncludeFractured', label: t.includeFractured, checked: !!cfg.includeFractured }),
    makeNumberField({ id: 'dfFracturedMinIlvl', label: t.fracturedMinIlvl, value: cfg.fracturedMinItemLevel ?? 82, min: 0, max: 100, step: 1 })
  );
  optPairs[1].append(
    makeToggle({ id: 'dfIncludeRareJewelsMaps', label: t.includeRareJewelsMaps, checked: !!cfg.includeRareJewelsAndMaps }),
    makeNumberField({ id: 'dfRareJewelMinIlvl', label: t.rareJewelMinIlvl, value: cfg.rareJewelMinItemLevel ?? 84, min: 0, max: 100, step: 1 })
  );

  // Card 4: Allowlists (2x2 grid inside full-width BSUI card)
  const cAllow = BSUI.createGroupCard({ id: 'dfCardAllow', fullWidth: true });
  cAllow.setHeader(t.cardAllowTitle, t.cardAllowDesc);
  cAllow.body.classList.add('df-allow-grid');

  const onAllowMutate = (prop, nextList) => {
    const curCfg = readDropFeedFormIntoConfig();
    dropFeedState.config = { ...curCfg, [prop]: nextList };
    dropFeedDirty = true;
    if (typeof studioNav !== 'undefined') studioNav.refresh('challenges');
    renderDropFeedAdmin();
  };

  cAllow.body.append(
    buildAllowlistBlock('unique', t.allowUnique, cfg.includeUniqueAllowlist, 'dfDatalistUnique', t, onAllowMutate),
    buildAllowlistBlock('currency', t.allowCurrency, cfg.includeCurrencyAllowlist, 'dfDatalistCurrency', t, onAllowMutate),
    buildAllowlistBlock('card', t.allowCard, cfg.includeCardAllowlist, 'dfDatalistCard', t, onAllowMutate),
    buildAllowlistBlock('scarab', t.allowScarab, cfg.includeScarabAllowlist, 'dfDatalistScarab', t, onAllowMutate)
  );

  cardsGrid.append(cCore.el, cRare.el, cOpt.el, cAllow.el);
  settingsWrap.append(
    head,
    kpis,
    cardsGrid,
    buildDatalist('dfDatalistUnique', catalog.uniques),
    buildDatalist('dfDatalistCurrency', catalog.currencies),
    buildDatalist('dfDatalistCard', catalog.cards),
    buildDatalist('dfDatalistScarab', catalog.scarabs)
  );

  // Live Drop Feed card (using shared dropFeedView!)
  const feedCard = el('div', 'card df-feed-card');
  const feedHead = el('div', 'df-head');
  const feedTitleWrap = el('div');
  feedTitleWrap.append(el('h3', 'df-title', t.feedTitle), el('div', 'df-sub', t.feedPollHint));
  const feedActions = el('div', 'df-head-actions');
  const btnRefresh = el('button', 'btn sm', t.refresh, { type: 'button', id: 'btnDfRefresh' });
  const btnClear = el('button', 'btn sm danger', t.clearFeed, { type: 'button', id: 'btnDfClear' });
  btnRefresh.onclick = () => { dropFeedLastVersion = 0; loadDropFeedEntries(false); };
  btnClear.onclick = () => clearDropFeedHistory();
  feedActions.append(btnRefresh, btnClear);
  feedHead.append(feedTitleWrap, feedActions);

  if (dropFeedController) dropFeedController.destroy();
  dropFeedController = dropFeedView.createFeedController({
    lang,
    isAdmin: true,
    emptyMessage: (hasFilter, total) => {
      const tt = dfT();
      const curCfg = dropFeedState?.config || defaultDropFeedConfig();
      if (!curCfg.enabled && total === 0) return tt.emptyFeedOff;
      return hasFilter ? tt.emptyFeedFiltered : tt.emptyFeedNone;
    },
  });
  dropFeedController.setData(dropFeedEntries, dropFeedLeagues, dropFeedTotalCount, false);

  feedCard.append(feedHead, dropFeedController.el);

  frag.append(settingsWrap, feedCard);
  root.replaceChildren(frag);
}

function readDropFeedFormIntoConfig() {
  if (!dropFeedState) dropFeedState = { config: defaultDropFeedConfig() };
  const cur = { ...defaultDropFeedConfig(), ...(dropFeedState.config || {}) };
  const clampInt = (raw, lo, hi, fallback) => {
    const n = Number(raw);
    return Number.isFinite(n) ? Math.min(hi, Math.max(lo, Math.trunc(n))) : fallback;
  };
  dropFeedState.config = {
    ...cur,
    enabled: !!$('dfEnabled')?.checked,
    announceInChat: !!$('dfAnnounceInChat')?.checked,
    publishToWebFeed: !!$('dfPublishToWebFeed')?.checked,
    showOnPortal: !!$('dfShowOnPortal')?.checked,
    revealUnidentifiedUniqueName: !!$('dfRevealUnid')?.checked,
    maxHistoryEntries: clampInt($('dfMaxHistory')?.value, 50, 500, cur.maxHistoryEntries ?? 300),
    includeUniques: !!$('dfIncludeUniques')?.checked,
    maxUniqueTier: clampInt($('dfMaxUniqueTier')?.value, 0, 6, cur.maxUniqueTier ?? 1),
    includeUniqueAllowlistEnabled: !!$('dfIncludeUniqueAllow')?.checked,
    includeUberUniques: !!$('dfIncludeUberUniques')?.checked,
    includeBossUniques: !!$('dfIncludeBossUniques')?.checked,
    includeFoulbornAndVestigial: !!$('dfIncludeFoulborn')?.checked,
    includeReliquaryKeys: !!$('dfIncludeReliquaryKeys')?.checked,
    includeUberFragments: !!$('dfIncludeUberFragments')?.checked,
    includeIdols: !!$('dfIncludeIdols')?.checked,
    includeLeagueSpecial: !!$('dfIncludeLeagueSpecial')?.checked,
    includeAwakenedAndFoil: !!$('dfIncludeAwakenedAndFoil')?.checked,
    includeHighLevelGems: !!$('dfIncludeHighLevelGems')?.checked,
    includeCosmetics: !!$('dfIncludeCosmetics')?.checked,
    includeSixLinks: !!$('dfIncludeSixLinks')?.checked,
    includeFractured: !!$('dfIncludeFractured')?.checked,
    fracturedMinItemLevel: clampInt($('dfFracturedMinIlvl')?.value, 0, 100, cur.fracturedMinItemLevel ?? 82),
    includeSynthesised: !!$('dfIncludeSynthesised')?.checked,
    includeInfluencedDoubleCorrupt: !!$('dfIncludeDoubleCorrupt')?.checked,
    includeRareJewelsAndMaps: !!$('dfIncludeRareJewelsMaps')?.checked,
    rareJewelMinItemLevel: clampInt($('dfRareJewelMinIlvl')?.value, 0, 100, cur.rareJewelMinItemLevel ?? 84),
  };
  return dropFeedState.config;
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
  globalThis.bsAdmin?.rememberConfig(dropFeedState);
  if (!dropFeedState.catalog && prevCat) dropFeedState.catalog = prevCat;
  dropFeedDirty = false;
  dropFeedLastVersion = 0;
  if (typeof loadRevisions === 'function') loadRevisions();
  if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
  renderDropFeedAdmin();
  loadDropFeedEntries(false);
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
  globalThis.bsAdmin?.rememberConfig(dropFeedState);
  if (!dropFeedState.catalog && prevCat) dropFeedState.catalog = prevCat;
  dropFeedDirty = false;
  dropFeedLastVersion = 0;
  if (typeof loadRevisions === 'function') loadRevisions();
  if (typeof refreshStudioChanges === 'function') refreshStudioChanges();
  renderDropFeedAdmin();
  loadDropFeedEntries(false);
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
  if (dropFeedController) dropFeedController.clear();
  const kpiEl = $('dfKpiStoredVal');
  if (kpiEl) kpiEl.textContent = '0';
  toast(dfT().toastCleared);
}
