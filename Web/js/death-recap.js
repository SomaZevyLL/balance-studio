// ===== DEATH RECAP ADMIN SUBTAB (7075) =====
let deathRecapLoaded = false;
let deathRecapLoadingAdmin = false;
let deathRecapState = null;       // { config, stats, recapVersion }
let deathRecapEntries = [];       // DeathRecapEntry[]
let deathRecapLeagues = [];       // string[]
let deathRecapTotalCount = 0;
let deathRecapPage = { path: [''], next: null, matches: 0 };
let deathRecapDirty = false;
let deathRecapLastVersion = 0;
let deathRecapFilterLeague = '';
let deathRecapFilterQuery = '';
let deathRecapExpandedIds = new Set();
let deathRecapPollTimer = null;
let deathRecapSearchTimer = null;
let deathRecapVisBound = false;
const drConfigRequest = latestRequest();
const drEntriesRequest = latestRequest();
let drEntriesPending = false;

const DEATH_RECAP_I18N = {
  ru: {
    badgeOn: 'Разбор включён',
    portalDetail: 'Детализация на портале',
    levels: { summary: 'Сводка', combat: 'Бой и защиты', full: 'Всё, включая моды и эффекты убийцы' },
    loadError: 'Не удалось загрузить разбор смертей.',
    requestError: 'Не удалось выполнить запрос.',
    badgeOff: 'Выключено',
    settingsTitle: 'Разбор смертей · Death Recap Pro',
    settingsSub: 'Команда /recap показывает игроку его последнюю смерть. Расширенные данные доступны только в админке и личном чате. Настройки сохраняются в ревизиях отдельно от журнала.',
    pro: { title: 'Урон от ударов', burst: 'От первого до последнего события', paid: 'Потеряно', saved: 'Предотвращено',
      unknown: 'Тип неизвестен', sources: 'Основные противники', live: 'Перед смертью', type: 'Тип',
      scorch: 'Опаление', brittle: 'Хрупкость', sap: 'Ошеломление', ignite: 'Поджог', bleed: 'Кровотечение',
      poison: 'Яд', blood: 'Осквернённая кровь', blind: 'Ослепление', decay: 'Разложение', dps: 'урона/с' },
    enabled: 'Включить разбор смертей',
    enabledHint: 'Когда выключено, запись событий боя полностью неактивна и не нагружает сервер.',
    showOnPortal: 'Показывать вкладку «Разбор смертей» на гостевом портале 7076',
    maskAccounts: 'Скрывать имена аккаунтов на портале 7076',
    maskChars: 'Маскировать имена персонажей на портале 7076 (приватный режим)',
    windowSec: 'Окно суммы урона, 3–30 с · в ленте до 64 событий',
    maxHistory: 'Лимит записей в журнале (50–500)',
    kpiStored: 'В журнале',
    kpiHardcore: 'Hardcore на странице',
    kpiPortal: 'Портал 7076',
    kpiWindow: 'Окно',
    on: 'Вкл.',
    off: 'Выкл.',
    secUnit: s => `${s} с`,
    logTitle: 'Журнал смертей персонажей',
    pollHint: 'Автообновление каждые 4 с при открытой вкладке',
    allLeagues: 'Все лиги',
    searchPh: 'Поиск по персонажу, аккаунту, убийце или зоне...',
    refresh: 'Обновить',
    clearLog: 'Очистить журнал',
    confirmClear: 'Очистить весь сохранённый журнал смертей? Настройки сохранятся.',
    confirmReset: 'Сбросить настройки разбора смертей в нейтральное состояние (выкл.)? Журнал на диске не удалится.',
    toastSaved: 'Настройки разбора смертей сохранены.',
    toastReset: 'Настройки разбора смертей сброшены (выкл.).',
    toastCleared: 'Журнал смертей очищен.',
    toastErr: err => `Ошибка разбора смертей: ${err}`,
    unsavedHint: 'Есть несохранённые изменения — нажмите «Сохранить» справа вверху.',
    emptyOff: 'Разбор смертей сейчас выключен. Включите тумблер выше и сохраните настройки, чтобы записывать смерти персонажей.',
    emptyNone: 'Пока нет записанных смертей.',
    emptyFiltered: 'Нет записей, подходящих под выбранные фильтры.',
    shadowBannedBadge: 'Скрыто на портале',
    hcBadge: 'HC',
    lvlShort: lvl => `ур. ${lvl}`,
    areaLvlShort: lvl => `зона ${lvl}`,
    totalDmgLbl: n => `${n} урона`,
    killingBlow: 'Убийственный удар',
    breakdownTitle: 'Разбивка урона по типам',
    defencesTitle: 'Защиты персонажа',
    timelineTitle: 'Таймлайн последних секунд',
    thTime: 'Время',
    thKind: 'Тип',
    thSource: 'Источник / Умение',
    thVitals: 'HP / ES',
    kindHit: 'Удар',
    kindDot: 'DoT',
    ticksSuffix: n => `×${n} тик.`,
    dmgPhys: 'Физ.',
    dmgFire: 'Огонь',
    dmgCold: 'Холод',
    dmgLight: 'Молния',
    dmgChaos: 'Хаос',
    detailsToggle: open => open ? 'Свернуть' : 'Разбор',
    saveBtn: 'Сохранить',
    resetBtn: 'Сбросить',
    v1424Title: 'Личный разбор смерти',
    v1424Main: 'Сообщить в чат',
    v1424MainHint: 'Отправляет одну краткую строку лично погибшему игроку (не в общий чат). Активно только при включённом разборе смертей.',
    v1424Second: 'Язык сообщения',
    v1424LangRu: 'Русский',
    v1424LangEn: 'Английский',
    v1424More: 'Пример',
    v1424PrivacyBadge: 'Лично в чат · скрыто на :7076',
    v1424SampleLangRu: 'Язык сообщения: Русский',
    v1424SampleLangEn: 'Язык сообщения: Английский',
    v1424LangMismatch: msgLang => `Язык сообщения (${msgLang}) отличается от языка панели. Ниже показан перевод.`,
    v1424PreviewLine: 'Последний удар — Kitava · Урон за окно 5420 · Потеря опыта 12500',
    rarities: { Normal: 'Обычный', Magic: 'Магический', Rare: 'Редкий', Unique: 'Уникальный' },
  },
  en: {
    portalDetail: 'Portal detail',
    levels: { summary: 'Summary', combat: 'Combat and defences', full: 'Full, including modifiers and killer effects' },
    loadError: 'Could not load death recap.',
    requestError: 'Request failed.',
    badgeOn: 'Recap enabled',
    badgeOff: 'Disabled',
    settingsTitle: 'Death Recap Pro',
    settingsSub: 'Use /recap to see your last death. Extended details are private to the admin panel and personal chat. Settings are tracked in revision history separately from the log.',
    pro: { title: 'Hit damage', burst: 'First to last event', paid: 'Lost', saved: 'Mitigated',
      unknown: 'Unknown type', sources: 'Top attackers', live: 'Before death', type: 'Type',
      scorch: 'Scorch', brittle: 'Brittle', sap: 'Sap', ignite: 'Ignite', bleed: 'Bleeding',
      poison: 'Poison', blood: 'Corrupted Blood', blind: 'Blind', decay: 'Decay', dps: 'DPS' },
    enabled: 'Enable Death Recap',
    enabledHint: 'When disabled, combat recording stays completely inactive with zero runtime overhead.',
    showOnPortal: 'Show Death Recap tab on guest portal 7076',
    maskAccounts: 'Mask account names on guest portal 7076',
    maskChars: 'Mask character names on guest portal 7076 (private mode)',
    windowSec: 'Damage window, 3–30 s · up to 64 events in the timeline',
    maxHistory: 'Max stored death entries (50-500)',
    kpiStored: 'Stored Deaths',
    kpiHardcore: 'Hardcore on page',
    kpiPortal: 'Portal 7076',
    kpiWindow: 'Window',
    on: 'On',
    off: 'Off',
    secUnit: s => `${s}s`,
    logTitle: 'Character Death Log',
    pollHint: 'Auto-refreshes every 4s while tab is visible',
    allLeagues: 'All leagues',
    searchPh: 'Search character, account, killer, or area...',
    refresh: 'Refresh',
    clearLog: 'Clear log',
    confirmClear: 'Clear all recorded death recap entries? Settings will be preserved.',
    confirmReset: 'Reset death recap settings to neutral defaults (disabled)? Saved log on disk is preserved.',
    toastSaved: 'Death recap settings saved.',
    toastReset: 'Death recap settings reset (disabled).',
    toastCleared: 'Death recap log cleared.',
    toastErr: err => `Death recap error: ${err}`,
    unsavedHint: 'Unsaved changes — click "Save" in the top-right.',
    emptyOff: 'Death recap is currently disabled. Enable the toggle above and click Save to start recording character deaths.',
    emptyNone: 'No character deaths recorded yet.',
    emptyFiltered: 'No death records match the active filters.',
    shadowBannedBadge: 'Shadow-banned',
    hcBadge: 'HC',
    lvlShort: lvl => `lvl ${lvl}`,
    areaLvlShort: lvl => `area ${lvl}`,
    totalDmgLbl: n => `${n} dmg`,
    killingBlow: 'Killing Blow',
    breakdownTitle: 'Damage Breakdown by Type',
    defencesTitle: 'Character Defences',
    timelineTitle: 'Final Seconds Timeline',
    thTime: 'Time',
    thKind: 'Type',
    thSource: 'Source / Skill',
    thVitals: 'HP / ES',
    kindHit: 'Hit',
    kindDot: 'DoT',
    ticksSuffix: n => `×${n} ticks`,
    dmgPhys: 'Phys',
    dmgFire: 'Fire',
    dmgCold: 'Cold',
    dmgLight: 'Light',
    dmgChaos: 'Chaos',
    detailsToggle: open => open ? 'Collapse' : 'Details',
    saveBtn: 'Save',
    resetBtn: 'Reset',
    v1424Title: 'Private death summary',
    v1424Main: 'Send to chat',
    v1424MainHint: 'Sends one short private line strictly to the dying player (never global chat). Active only when Death Recap is enabled.',
    v1424Second: 'Message language',
    v1424LangRu: 'Russian',
    v1424LangEn: 'English',
    v1424More: 'Example',
    v1424PrivacyBadge: 'Private whisper · hidden on :7076',
    v1424SampleLangRu: 'Message language: Russian',
    v1424SampleLangEn: 'Message language: English',
    v1424LangMismatch: msgLang => `Message language (${msgLang}) differs from UI language. A translation is shown below.`,
    v1424PreviewLine: 'Last hit — Kitava · Window damage 5420 · XP lost 12500',
    rarities: { Normal: 'Normal', Magic: 'Magic', Rare: 'Rare', Unique: 'Unique' },
  },
};

function drT() {
  return DEATH_RECAP_I18N[lang] || DEATH_RECAP_I18N.ru;
}

function defaultDeathRecapConfig() {
  return {
    enabled: false,
    showOnPortal: true,
    portalDetail: 'combat',
    maskAccountNames: true,
    maskCharacterNames: false,
    windowSeconds: 8.0,
    maxHistoryEntries: 200,
    chatEnabled: false,
    chatLanguage: 'ru',
  };
}

function isDeathRecapAdminActive() {
  const panel = $('panelChallenges');
  return typeof chSubTab === 'string'
    && chSubTab === 'deathrecap'
    && panel
    && !panel.classList.contains('hidden');
}

function stopDeathRecapAdminPolling() {
  if (deathRecapPollTimer) {
    clearInterval(deathRecapPollTimer);
    deathRecapPollTimer = null;
  }
  if (deathRecapSearchTimer) {
    clearTimeout(deathRecapSearchTimer);
    deathRecapSearchTimer = null;
  }
}

function startDeathRecapAdminPolling() {
  stopDeathRecapAdminPolling();
  if (!deathRecapVisBound) {
    deathRecapVisBound = true;
    document.addEventListener('visibilitychange', () => {
      if (document.visibilityState === 'visible' && isDeathRecapAdminActive()) {
        loadDeathRecapEntries(true);
      }
    });
  }
  deathRecapPollTimer = setInterval(() => {
    if (!isDeathRecapAdminActive()) {
      stopDeathRecapAdminPolling();
      return;
    }
    if (document.visibilityState !== 'visible') return;
    loadDeathRecapEntries(true);
  }, 4000);
}

async function loadDeathRecapAdmin() {
  if (deathRecapLoadingAdmin) return;
  deathRecapLoadingAdmin = true;
  try {
    const r = await apiRequest('/api/death-recap/config', { cache: 'no-store' }, drConfigRequest.begin());
    if (!r || !r.ok) {
      if (isDeathRecapAdminActive() && r && !r.aborted && r.status !== 0) $('chContent').textContent = drT().loadError;
      return;
    }
    deathRecapState = r.data;
    globalThis.bsAdmin?.rememberConfig(deathRecapState);
    deathRecapLoaded = true;
    deathRecapDirty = false;
    deathRecapLastVersion = 0;
    if (isDeathRecapAdminActive()) {
      renderDeathRecapAdmin();
      await loadDeathRecapEntries(false);
      startDeathRecapAdminPolling();
    }
  } finally {
    deathRecapLoadingAdmin = false;
  }
}

async function loadDeathRecapEntries(incremental, path = incremental ? deathRecapPage.path : ['']) {
  const params = new URLSearchParams({ limit: '12' });
  if (path.at(-1)) params.set('cursor', path.at(-1));
  if (incremental && deathRecapLastVersion > 0)
    params.set('sinceVersion', String(deathRecapLastVersion));
  if (deathRecapFilterLeague) params.set('league', deathRecapFilterLeague);
  if (deathRecapFilterQuery.trim()) params.set('q', deathRecapFilterQuery.trim());

  const qs = params.toString();
  // A timer or visibility change must never supersede a manual transition to an older page.
  if (incremental && drEntriesPending) return;
  const current = drEntriesRequest.begin();
  drEntriesPending = true;
  let r;
  try {
    r = await apiRequest('/api/death-recap/entries' + (qs ? '?' + qs : ''), { cache: 'no-store', silentError: true }, current);
  } finally {
    if (current()) drEntriesPending = false;
  }
  if (!current()) return;
  if (!r?.ok || !r.data) {
    if (!incremental && r?.status != null && isDeathRecapAdminActive()) bsToast(drT().loadError, 'error');
    return;
  }

  deathRecapLastVersion = Number(r.data.version || deathRecapLastVersion || 1);
  if (typeof r.data.totalCount === 'number')
    deathRecapTotalCount = r.data.totalCount;

  if (r.data.changed === false) return;
  if (r.data.cursorExpired && path.length > 1) return loadDeathRecapEntries(false);
  deathRecapPage = { path, next: r.data.nextCursor, matches: r.data.matchCount };
  deathRecapEntries = Array.isArray(r.data.entries) ? r.data.entries : [];
  if (Array.isArray(r.data.leagues))
    deathRecapLeagues = r.data.leagues;

  if (isDeathRecapAdminActive()) {
    updateDeathRecapListDom();
  }
}

function mountDeathRecapAdmin(root) {
  if (!root) return;
  if (!deathRecapState) {
    root.replaceChildren(deathRecapView.node('div', 'card studio-empty-note standalone', lang === 'ru' ? 'Загрузка…' : 'Loading…'));
    loadDeathRecapAdmin();
    return;
  }
  renderDeathRecapAdmin();
  loadDeathRecapEntries(false);
  startDeathRecapAdminPolling();
}

function formatDeathRecapTime(iso) {
  if (!iso) return '—';
  const ts = Date.parse(iso);
  if (!Number.isFinite(ts)) return iso;
  const diffSec = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (diffSec < 60) return lang === 'ru' ? `${diffSec} с назад` : `${diffSec}s ago`;
  const diffMin = Math.floor(diffSec / 60);
  if (diffMin < 60) return lang === 'ru' ? `${diffMin} мин назад` : `${diffMin}m ago`;
  const diffHr = Math.floor(diffMin / 60);
  if (diffHr < 24) return lang === 'ru' ? `${diffHr} ч назад` : `${diffHr}h ago`;
  return new Date(ts).toISOString().slice(0, 16).replace('T', ' ') + ' UTC';
}

function updateDeathRecapListDom() {
  const t = drT();
  const cfg = deathRecapState?.config || defaultDeathRecapConfig();
  const host = $('drEntriesHost');
  if (host) {
    const message = !cfg.enabled && !deathRecapTotalCount ? t.emptyOff
      : deathRecapFilterLeague || deathRecapFilterQuery.trim() ? t.emptyFiltered : t.emptyNone;
    host.replaceChildren(deathRecapView.pager(lang, deathRecapPage, loadDeathRecapEntries), deathRecapEntries.length
      ? deathRecapView.list(deathRecapEntries, deathRecapExpandedIds, lang, t, formatDeathRecapTime)
      : deathRecapView.node('div', 'dr-empty', message));
  }
  const kpiStored = $('drKpiStoredVal');
  if (kpiStored) kpiStored.textContent = String(deathRecapTotalCount || deathRecapEntries.length || 0);
  const kpiHc = $('drKpiHcVal');
  if (kpiHc) kpiHc.textContent = String(deathRecapEntries.filter(x => x.hardcore).length);
  const lgSel = $('drFilterLeague');
  if (lgSel) deathRecapView.leagues(lgSel, deathRecapLeagues, t.allLeagues, deathRecapFilterLeague);
}

function renderDeathRecapAdmin() {
  const root = $('chContent');
  if (!root || chSubTab !== 'deathrecap') return;
  const t = drT();
  const cfg = (deathRecapState && deathRecapState.config) || defaultDeathRecapConfig();

  const badge = $('chActiveBadge');
  if (badge) {
    badge.textContent = cfg.enabled ? t.badgeOn : t.badgeOff;
    badge.className = 'badge' + (cfg.enabled ? ' ok' : '');
  }
  const subBtn = $('chSubBtnDeathRecap');
  if (subBtn) subBtn.classList.toggle('has-draft', deathRecapDirty);

  const { node, div, span } = deathRecapView;
  function title(label, hint) {
    return div('', node('h3', 'df-title', label), node('div', 'df-sub', hint));
  }
  function kpi(label, value, props) {
    return div('kpi-tile', span('kpi-lbl', label), node('strong', 'kpi-val', value, props));
  }
  function field(label, input) {
    const el = node('label', 'field-lbl');
    el.append(span('', label), input);
    return el;
  }
  function toggle(label, checked, props, hint) {
    const el = node('label', 'chk-label df-chk');
    const text = span('', label);
    if (hint) text.replaceChildren(node('strong', '', label), node('small', '', hint));
    el.append(node('input', 'bs-toggle', null, { ...props, type: 'checkbox', checked }), text);
    return el;
  }

  const level = node('select', 'input-sm', null, { id: 'drPortalDetail' });
  for (const [value, label] of Object.entries(t.levels)) level.append(node('option', '', label, { value }));
  level.value = cfg.portalDetail || 'combat';
  const chat = node('div', '', null, { id: 'v1424Host' });
  const settings = div('card dr-settings-card' + (cfg.enabled ? ' is-modified' : ''),
    div('df-head', title(t.settingsTitle, t.settingsSub)),
    div('df-kpis', kpi(t.kpiStored, deathRecapTotalCount, { id: 'drKpiStoredVal' }),
      kpi(t.kpiHardcore, deathRecapState?.stats?.hardcoreDeaths || 0, { id: 'drKpiHcVal' }),
      kpi(t.kpiPortal, cfg.enabled && cfg.showOnPortal ? t.on : t.off), kpi(t.kpiWindow, t.secUnit(cfg.windowSeconds))),
    div('df-toggles-grid', toggle(t.enabled, cfg.enabled, { id: 'drEnabled' }, t.enabledHint),
      toggle(t.showOnPortal, cfg.showOnPortal, { id: 'drShowOnPortal' }),
      toggle(t.maskAccounts, cfg.maskAccountNames, { id: 'drMaskAccounts' }),
      toggle(t.maskChars, cfg.maskCharacterNames, { id: 'drMaskChars' })),
    div('df-params-row',
      field(t.windowSec, node('input', 'input-sm', null, { id: 'drWindowSec', type: 'number', min: 3, max: 30, step: 0.1, value: cfg.windowSeconds })),
      field(t.maxHistory, node('input', 'input-sm', null, { id: 'drMaxHistory', type: 'number', min: 50, max: 500, step: 1, value: cfg.maxHistoryEntries })),
      field(t.portalDetail, level)), chat);
  settings.id = 'deathRecapPanel';
  const log = div('card dr-log-card',
    div('df-head', title(t.logTitle, t.pollHint), div('df-head-actions',
      node('button', 'btn sm', t.refresh, { type: 'button', id: 'btnDrRefresh' }),
      node('button', 'btn sm danger', t.clearLog, { type: 'button', id: 'btnDrClear' }))),
    div('df-toolbar', node('select', 'input-sm', null, { id: 'drFilterLeague', ariaLabel: t.allLeagues }),
      node('input', 'input-sm df-search', null, { id: 'drFilterSearch', type: 'search', placeholder: t.searchPh, value: deathRecapFilterQuery })),
    node('div', '', null, { id: 'drEntriesHost' }));
  root.replaceChildren(settings, log);
  if (deathRecapDirty) root.prepend(node('div', 'studio-notice warning ch-unsaved', t.unsavedHint));
  mountV1424ChatSummaryBlock(chat, cfg, t);
  updateDeathRecapListDom();
  wireDeathRecapAdminEvents();
}

function getV1424PreviewText(chatLang) {
  const key = String(chatLang || 'ru').toLowerCase() === 'en' ? 'en' : 'ru';
  return DEATH_RECAP_I18N[key].v1424PreviewLine;
}

function updateV1424PreviewDom(chatLang, t) {
  const norm = String(chatLang || 'ru').toLowerCase() === 'en' ? 'en' : 'ru';
  const uiLang = (typeof lang === 'string' && lang === 'en') ? 'en' : 'ru';
  const trDict = t || drT();
  const prevEl = $('v1424Preview');
  if (prevEl) {
    prevEl.textContent = getV1424PreviewText(uiLang);
    prevEl.setAttribute('lang', uiLang);
    prevEl.setAttribute('data-v1424-sample-lang', norm);
  }
  const langBadge = $('v1424LangBadge');
  if (langBadge) {
    langBadge.textContent = norm === 'en' ? trDict.v1424SampleLangEn : trDict.v1424SampleLangRu;
    langBadge.hidden = norm === uiLang;
  }
  const mismatch = $('v1424LangMismatch');
  if (mismatch) {
    const differs = norm !== uiLang;
    mismatch.hidden = !differs;
    const langLabel = norm === 'en' ? trDict.v1424LangEn : trDict.v1424LangRu;
    mismatch.textContent = differs ? trDict.v1424LangMismatch(langLabel) : '';
  }
}

function mountV1424ChatSummaryBlock(host, cfg, t) {
  if (!host) return;
  const chatLang = String(cfg?.chatLanguage || 'ru').toLowerCase() === 'en' ? 'en' : 'ru';
  const card = document.createElement('div');
  card.className = 'v14-card';
  card.id = 'v1424Card';
  card.setAttribute('aria-labelledby', 'v1424Title');
  card.style.marginTop = '12px';

  const hdr = document.createElement('div');
  hdr.className = 'v14-tools';
  hdr.style.justifyContent = 'space-between';
  hdr.style.marginBottom = '10px';

  const title = document.createElement('h2');
  title.id = 'v1424Title';
  title.tabIndex = -1;
  title.style.margin = '0';
  title.style.fontSize = '14px';
  title.style.color = 'var(--accent)';
  title.textContent = t.v1424Title;

  const privBadge = document.createElement('span');
  privBadge.id = 'v1424PrivacyBadge';
  privBadge.className = 'badge';
  privBadge.textContent = t.v1424PrivacyBadge;

  hdr.append(title, privBadge);
  card.append(hdr);

  const split = document.createElement('div');
  split.className = 'bsu-death-split';

  const left = document.createElement('div');
  left.className = 'bsu-death-controls';

  const chkLbl = document.createElement('label');
  chkLbl.className = 'chk-label';
  chkLbl.style.flexDirection = 'row';
  chkLbl.style.alignItems = 'center';
  chkLbl.style.justifyContent = 'flex-start';
  const chk = document.createElement('input');
  chk.type = 'checkbox';
  chk.className = 'bs-toggle';
  chk.id = 'drChatEnabled';
  chk.checked = !!cfg?.chatEnabled;
  const mainSpan = document.createElement('span');
  mainSpan.id = 'v1424Main';
  mainSpan.textContent = t.v1424Main;
  chkLbl.append(chk, mainSpan);

  const langLbl = document.createElement('label');
  langLbl.setAttribute('for', 'drChatLang');
  langLbl.className = 'field-lbl';
  const secSpan = document.createElement('span');
  secSpan.id = 'v1424Second';
  secSpan.textContent = t.v1424Second;
  const sel = document.createElement('select');
  sel.id = 'drChatLang';
  sel.className = 'input-sm';
  const optRu = document.createElement('option');
  optRu.value = 'ru';
  optRu.textContent = t.v1424LangRu;
  optRu.selected = chatLang === 'ru';
  const optEn = document.createElement('option');
  optEn.value = 'en';
  optEn.textContent = t.v1424LangEn;
  optEn.selected = chatLang === 'en';
  sel.append(optRu, optEn);
  sel.value = chatLang;
  langLbl.append(secSpan, sel);

  const hint = document.createElement('div');
  hint.id = 'v1424MainHint';
  hint.className = 'field-hint';
  hint.textContent = t.v1424MainHint;

  left.append(chkLbl, langLbl, hint);

  const right = document.createElement('div');
  right.className = 'bsu-death-preview-box';
  right.id = 'v1424PreviewBox';

  const prevHdr = document.createElement('div');
  prevHdr.className = 'bsu-death-preview-hdr';
  const moreLbl = document.createElement('strong');
  moreLbl.id = 'v1424More';
  moreLbl.textContent = t.v1424More;
  const langBadge = document.createElement('span');
  langBadge.id = 'v1424LangBadge';
  langBadge.className = 'badge';
  prevHdr.append(moreLbl, langBadge);

  const mismatch = document.createElement('div');
  mismatch.id = 'v1424LangMismatch';
  mismatch.className = 'bsu-lang-mismatch';
  mismatch.setAttribute('role', 'note');

  const preview = document.createElement('div');
  preview.id = 'v1424Preview';
  preview.className = 'bsu-death-preview-line';

  right.append(prevHdr, mismatch, preview);
  split.append(left, right);
  card.append(split);

  host.replaceChildren(card);
  updateV1424PreviewDom(chatLang, t);
}

function readDeathRecapFormConfig() {
  const prev = (deathRecapState && deathRecapState.config) || defaultDeathRecapConfig();
  const winRaw = parseFloat($('drWindowSec')?.value);
  const maxRaw = parseInt($('drMaxHistory')?.value, 10);
  const rawLang = $('drChatLang')?.value;
  const chatLanguage = rawLang ? (String(rawLang).toLowerCase() === 'en' ? 'en' : 'ru') : (prev.chatLanguage || 'ru');
  return {
    ...prev,
    enabled: !!$('drEnabled')?.checked,
    showOnPortal: !!$('drShowOnPortal')?.checked,
    portalDetail: $('drPortalDetail')?.value || prev.portalDetail || 'combat',
    maskAccountNames: !!$('drMaskAccounts')?.checked,
    maskCharacterNames: !!$('drMaskChars')?.checked,
    windowSeconds: Number.isFinite(winRaw) ? Math.min(30, Math.max(3, Math.round(winRaw * 10) / 10)) : prev.windowSeconds,
    maxHistoryEntries: Number.isFinite(maxRaw) ? Math.min(500, Math.max(50, maxRaw)) : prev.maxHistoryEntries,
    chatEnabled: $('drChatEnabled') ? !!$('drChatEnabled').checked : !!prev.chatEnabled,
    chatLanguage,
  };
}

function markDeathRecapDirty() {
  if (!deathRecapState) deathRecapState = { config: defaultDeathRecapConfig() };
  deathRecapState.config = readDeathRecapFormConfig();
  deathRecapDirty = true;
  if (typeof studioNav !== 'undefined') studioNav.refresh('challenges');
  const subBtn = $('chSubBtnDeathRecap');
  if (subBtn) subBtn.classList.add('has-draft');
}

function wireDeathRecapAdminEvents() {
  ['drEnabled', 'drShowOnPortal', 'drPortalDetail', 'drMaskAccounts', 'drMaskChars', 'drWindowSec', 'drMaxHistory', 'drChatEnabled'].forEach(id => {
    const el = $(id);
    if (el) el.onchange = () => markDeathRecapDirty();
  });
  const chatLangSel = $('drChatLang');
  if (chatLangSel) {
    chatLangSel.onchange = () => {
      updateV1424PreviewDom(chatLangSel.value);
      markDeathRecapDirty();
    };
  }

  if ($('btnDrRefresh')) $('btnDrRefresh').onclick = () => { deathRecapLastVersion = 0; loadDeathRecapEntries(false); };
  if ($('btnDrClear')) $('btnDrClear').onclick = () => clearDeathRecapLog();

  if ($('drFilterLeague')) $('drFilterLeague').onchange = e => {
    deathRecapFilterLeague = e.target.value;
    deathRecapLastVersion = 0;
    loadDeathRecapEntries(false);
  };
  if ($('drFilterSearch')) $('drFilterSearch').oninput = e => {
    deathRecapFilterQuery = e.target.value;
    clearTimeout(deathRecapSearchTimer);
    deathRecapSearchTimer = setTimeout(() => {
      deathRecapLastVersion = 0;
      loadDeathRecapEntries(false);
    }, 220);
  };

}

async function saveDeathRecapConfig() {
  const t = drT();
  const payload = readDeathRecapFormConfig();
  const r = await apiRequest('/api/death-recap/config', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  });
  if (!r || !r.ok || !r.data || r.data.ok !== true) {
    bsToast(t.toastErr(t.requestError), 'error');
    return;
  }
  deathRecapState = r.data;
  globalThis.bsAdmin?.rememberConfig(deathRecapState);
  deathRecapDirty = false;
  if (typeof studioNav !== 'undefined') {
    studioNav.refresh('challenges');
    if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
  }
  bsToast(t.toastSaved, 'ok');
  renderDeathRecapAdmin();
  deathRecapLastVersion = 0;
  await loadDeathRecapEntries(false);
}

async function resetDeathRecapConfig() {
  const t = drT();
  const ok = await bsConfirm(t.confirmReset);
  if (!ok) return;
  const r = await apiRequest('/api/death-recap/reset', { method: 'POST' });
  if (!r || !r.ok || !r.data || r.data.ok !== true) {
    bsToast(t.toastErr(t.requestError), 'error');
    return;
  }
  deathRecapState = r.data;
  globalThis.bsAdmin?.rememberConfig(deathRecapState);
  deathRecapDirty = false;
  if (typeof studioNav !== 'undefined') {
    studioNav.refresh('challenges');
    if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
  }
  bsToast(t.toastReset, 'ok');
  renderDeathRecapAdmin();
}

async function clearDeathRecapLog() {
  const t = drT();
  const ok = await bsConfirm(t.confirmClear);
  if (!ok) return;
  const r = await apiRequest('/api/death-recap/clear', { method: 'POST' });
  if (!r || !r.ok || !r.data || r.data.ok !== true) {
    bsToast(t.toastErr(t.requestError), 'error');
    return;
  }
  drEntriesRequest.cancel();
  drEntriesPending = false;
  deathRecapEntries = [];
  deathRecapTotalCount = 0;
  deathRecapPage = { path: [''], next: null, matches: 0 };
  deathRecapExpandedIds.clear();
  deathRecapLastVersion = Number(r.data.version || 0);
  bsToast(t.toastCleared, 'ok');
  updateDeathRecapListDom();
}
