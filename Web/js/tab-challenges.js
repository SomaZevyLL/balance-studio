// ===== TAB 13: CHALLENGES & LADDER (CHALLENGES BUILDER, MILESTONES, PROGRESS & LADDER/SNAPSHOTS) =====
let challengesLoaded = false;
let challengesState = null; // { config, activeCount, rotations, completionRates, accounts, catalogs }
let ladderLoaded = false;
let ladderLoadingPromise = null;
let ladderState = null;     // { config, effectiveLeagueStartUtc, totalCharacters, onlineCount, leagues, accounts, snapshotGroups, topPreview }
let ladderDirty = false;
let snapshotBusy = false;
const ADMIN_LADDER_LEAGUE_KEY = 'bs_ladder_league';
function readSavedAdminLadderLeague() {
  const saved = typeof bsStorage !== 'undefined' ? bsStorage.get(ADMIN_LADDER_LEAGUE_KEY) : null;
  return typeof saved === 'string' ? saved : '';
}
function resolveAdminLadderLeague(leagues) {
  const current = ladderForm.league;
  if (!current) return '';
  return Array.isArray(leagues) && leagues.includes(current) ? current : '';
}
const ladderForm = { label: '', league: readSavedAdminLadderLeague(), account: '' };
let chSubTab = 'ladder';
let chStatsHideZeros = false;
let adminLdChar = null;
let adminLdRequest = 0;
let adminLdSnap = 'live';
let adminLdData = null;
let adminLdLoading = false;
let adminLdModalTab = 'build';
let adminLdSelectedItem = 0;
let adminLdPobChar = '';
let adminLdPobSnap = 'live';
const adminLdPobMetaCache = new Map();
const adminLdPobMetaReq = typeof latestRequest === 'function' ? latestRequest() : { begin: () => () => true, cancel() {} };
let chFilterRotation = '';
let chFilterDifficulty = '';
let chFilterStatus = '';
let chSearchText = '';
let chSelectedAccount = '';
let chModalContext = null;  // { mode: 'challenge'|'milestone', index: -1|idx, draft: {...}, rewardSearchTimer: null, rewardSearchResults: [] }

const CH_T = {
  ru: {
    pageTitle: 'Ладдер и достижения',
    pageSub: 'Цели, этапы лиги и награды за выполнение. В игре используйте /challenges и /claim.',
    save: 'Сохранить',
    reset: 'Сбросить',
    activeBadge: (n, on) => on ? `Активно: ${n}` : 'Выключено',
    subBuilds: 'Сборки / PoB',
    subBuilder: 'Достижения',
    subMilestones: 'Вехи и ротации',
    subPlayers: 'Прогресс игроков',
    subStats: 'Статистика персонажа',
    subDropFeed: 'Лента дропа',
    subDeathRecap: 'Разбор смертей',
    subSpectres: 'Спектры',
    subLadder: 'Ладдер',
    ldEnabledLbl: 'Показывать ладдер и сборки персонажей на гостевом портале',
    ldAutoSnapLbl: 'Создавать снимки по расписанию от начала лиги',
    ldStartLbl: 'Дата и время старта лиги (UTC)',
    ldStartNow: 'Поставить текущее время',
    ldStartEff: utc => `Эффективный старт: ${utc}`,
    ldMaxManualLbl: 'Максимум ручных снимков',
    ldMilestonesTitle: 'Расписание снимков в часах от начала лиги',
    ldAddMs: '+ Добавить точку',
    ldMsHours: 'Часов',
    ldMsRu: 'Подпись (RU)',
    ldMsEn: 'Подпись (EN)',
    ldHideAccTitle: 'Скрытые аккаунты в ладдере',
    ldHideAccPh: 'Добавить аккаунт...',
    ldAddAcc: '+ Скрыть',
    ldManualTitle: 'Снимок вручную',
    ldManualSub: 'Сохраняет экипировку, камни, самоцветы и дерево пассивных умений всех персонажей выбранных лиг.',
    ldManualPh: 'Подпись, например «Старт лиги»',
    ldManualAllLeagues: 'Все лиги',
    ldManualBtn: 'Сохранить снимок сейчас',
    ldManualCapturing: 'Создаю снимок…',
    ldManualDone: n => `Снимок сохранён. Записано персонажей: ${n}`,
    ldSnapsTitle: 'Сохранённые снимки',
    ldSnapsEmpty: 'Снимков пока нет. Создайте первый вручную или включите расписание.',
    ldThLabel: 'Метка',
    ldThKind: 'Тип',
    ldThDate: 'Дата (UTC)',
    ldThChars: 'Персонажей',
    ldThSize: 'Размер',
    ldKindAuto: 'Авто',
    ldKindManual: 'Ручной',
    ldTopTitle: 'Первые 10 мест в ладдере',
    ldTopEmpty: 'Персонажей в базе пока нет.',
    ldToastSaved: 'Настройки ладдера и снимков сохранены.',
    ldToastReset: 'Настройки ладдера сброшены по умолчанию.',
    ldToastDel: 'Снимок удалён.',
    ldConfirmDelSnap: 'Удалить снимок и все сохранённые в нём сборки?',
    ldConfirmReset: 'Вернуть исходные настройки ладдера? Снимки останутся на диске.',
    v1425Title: 'Экспорт сборки',
    v1425Main: 'Выбор разбойника',
    v1425MainDesc: 'Выбор Акта 2 (Крайтын, Алира, Дуб или Убить всех) читается из сохранённых флагов снимка. Для старых снимков без данных о разбойнике используется «Убить всех» с пометкой в заметках.',
    v1425Second: 'Дополнительные уровни',
    v1425SecondDesc: 'В XML Path of Building уровень персонажа всегда ограничен 1–100. Дополнительные уровни Paragon (+N) выносятся отдельной строкой в заметках сборки (при выключенном Paragon обнуляются и ограничиваются верхним пределом).',
    v1425More: 'Копировать код',
    v1425MoreHint: 'Выберите персонажа и снимок (живой или архивный) для копирования кода Path of Building, либо откройте карточку персонажа ниже.',
    v1425CharLbl: 'Персонаж',
    v1425SnapLbl: 'Снимок',
    v1425LiveOpt: 'Сейчас (Live)',
    v1425CopyBtn: 'Копировать код PoB',
    v1425NoChars: 'Нет персонажей для экспорта.',
    v1425BanditUnknown: 'Не записан в снимке',
    v1425LegacyAssumption: 'Старый снимок: по умолчанию «Убить всех»',
    v1425ParagonSummary: (lvl, p) => p > 0 ? `XML макс. 100 · Paragon +${p} (в заметках сборки)` : `XML ур. ${Math.min(100, Number(lvl || 1))} · без Paragon`,
    v1425LoadingMeta: 'Загрузка данных снимка…',
    v1425PobShort: 'PoB',
    v1425SelectedBar: 'Экспорт PoB выбранного персонажа',
    v1425OpenModal: 'Карточка билда',
    enabledLbl: 'Отслеживать прогресс достижений',
    announceLbl: 'Сообщать о выполнении достижений в общем чате',
    autoMtxLbl: 'Выдавать косметику и питомцев автоматически',
    loadStarter: 'Загрузить 12 стартовых достижений',
    newChallenge: '+ Новое достижение',
    newMilestone: '+ Новая веха',
    filterAllRot: 'Все ротации',
    filterAllDiff: 'Любая сложность',
    filterAllStatus: 'Любой статус',
    searchPh: 'Поиск по названию, условию или награде...',
    diff: { easy: 'Лёгкое', medium: 'Среднее', hard: 'Сложное', uber: 'Убер' },
    status: { active: 'Активно', archived: 'Архив', hidden: 'Скрыто' },
    pts: n => `${n} очк.`,
    completedBy: pct => `Выполнили: ${pct}%`,
    edit: 'Редактировать',
    duplicate: 'Дублировать',
    archive: 'В архив',
    activate: 'Активировать',
    del: 'Удалить',
    noChallenges: 'Создайте первое достижение или загрузите стартовый набор.',
    noFiltered: 'Нет достижений, подходящих под выбранные фильтры.',
    msTitle: 'Вехи лиги (награды за количество выполненных достижений или очков)',
    msEmpty: 'Вехи ещё не настроены. Добавьте веху за 3/6/12 достижений или N очков.',
    msMetricCompleted: 'Выполнено достижений',
    msMetricPoints: 'Набрано очков',
    rotTitle: 'Управление ротациями / сезонами',
    rotSub: 'Быстрое переключение видимости целой ротации в один клик (после изменения нажмите «Сохранить»).',
    rotEmpty: 'Нет ротаций — они появляются автоматически из поля «Ротация» в достижениях.',
    rotActiveAll: 'Активировать все',
    rotArchiveAll: 'В архив',
    rotHideAll: 'Скрыть все',
    rotHighlight: 'Сделать текущей',
    rotCurrent: 'Текущая ротация',
    playersTitle: 'Прогресс игроков и базовая телеметрия',
    playersSub: 'Выберите аккаунт для ручного зачёта или сброса достижений (например, за ивенты или конкурсы).',
    noPlayers: 'Пока нет данных об игроках. Статистика появится, как только кто-нибудь зайдёт в игру.',
    thAccount: 'Аккаунт / Персонаж',
    thDone: 'Выполнено',
    thPoints: 'Очки',
    thUnclaimed: 'К получению (/claim)',
    thTelemetry: 'Телеметрия (Убийства / Карты / Ур. / Делв / Часы)',
    thAction: 'Управление',
    manageAcc: 'Управлять',
    accDetailTitle: acc => `Чеклист достижений аккаунта: ${acc}`,
    grantBtn: 'Засчитать',
    revokeBtn: 'Сбросить',
    claimedBadge: 'Награда получена',
    unclaimedBadge: 'Ждёт /claim',
    inProgressBadge: 'В процессе',
    modalNewCh: 'Новое достижение',
    modalEditCh: 'Редактирование достижения',
    modalNewMs: 'Новая веха лиги',
    modalEditMs: 'Редактирование вехи лиги',
    cancel: 'Отмена',
    apply: 'Применить',
    fTitleRu: 'Название (RU)',
    fTitleEn: 'Название (EN)',
    fDescRu: 'Описание (RU)',
    fDescEn: 'Описание (EN)',
    fDiff: 'Сложность',
    fPoints: 'Очки',
    fRotation: 'Ротация / Группа',
    fStatus: 'Статус',
    fSort: 'Порядок сортировки',
    fCond: 'Тип условия',
    fTarget: 'Целевое число',
    fFilter: 'Фильтр / Параметр',
    fRewards: 'Награды (можно добавить несколько)',
    fMetric: 'Метрика вехи',
    fThreshold: 'Порог (число)',
    rType: { mtx: 'MTX / Питомец', currency: 'Валюта', unique: 'Уник', item: 'Предмет', gold: 'Золото' },
    rSearchPh: 'Поиск награды по каталогу...',
    rAmount: 'Кол-во',
    rAdd: '+ Добавить награду',
    rNone: 'Награды не добавлены',
    toastSaved: 'Настройки достижений сохранены и применены!',
    toastReset: 'Настройки достижений сброшены.',
    toastStarter: 'Стартовый набор (12 достижений + 3 вехи) загружен в редактор. Проверьте и нажмите «Сохранить»!',
    toastGrantOk: 'Прогресс игрока обновлён!',
    confirmReset: 'Сбросить все настройки достижений и вех? (Прогресс игроков на диске не удалится.)',
    confirmDel: 'Удалить эту запись?',
    unsavedHint: 'Есть несохранённые изменения — нажмите «Сохранить» справа вверху.',
    ldCheckBuild: 'Проверить билд',
    ldInspect: 'Осмотреть',
  },
  en: {
    pageTitle: 'Ladder & Achievements',
    pageSub: 'Live Challenge & Milestone builder with automatic tracking and safe reward delivery (MTX, pets, currency, uniques, gold). In-game: /challenges & /claim.',
    save: 'Save',
    reset: 'Reset',
    activeBadge: (n, on) => on ? `Active: ${n}` : 'Disabled',
    subBuilds: 'Builds / PoB',
    subBuilder: 'Achievements',
    subMilestones: 'Milestones & Rotations',
    subPlayers: 'Player Progress',
    subStats: 'Character statistics',
    subDropFeed: 'Drop Feed',
    subDeathRecap: 'Death Recap',
    subSpectres: 'Spectres',
    subLadder: 'Ladder',
    ldEnabledLbl: 'Enable Ladder and Build Inspector on Guest Portal',
    ldAutoSnapLbl: 'Automatic Time Machine (scheduled snapshots by hours since league start)',
    ldStartLbl: 'League Start Date & Time (UTC)',
    ldStartNow: 'Set Current Time',
    ldStartEff: utc => `Effective start: ${utc}`,
    ldMaxManualLbl: 'Max manual snapshots',
    ldMilestonesTitle: 'Auto-Snapshot Schedule (hours since league start)',
    ldAddMs: '+ Add Milestone',
    ldMsHours: 'Hours',
    ldMsRu: 'Label (RU)',
    ldMsEn: 'Label (EN)',
    ldHideAccTitle: 'Hidden / Test Accounts (excluded from public ladder)',
    ldHideAccPh: 'Add account name...',
    ldAddAcc: '+ Hide',
    ldManualTitle: 'Manual Snapshot (Time Machine)',
    ldManualSub: 'Captures an instant snapshot of gear, gems, jewels, and passive tree for all characters on the server.',
    ldManualPh: 'Snapshot label (e.g. Pre-Ubers / Day 1 Launch)...',
    ldManualAllLeagues: 'All Leagues',
    ldManualBtn: 'Capture Snapshot of All Characters Now',
    ldManualCapturing: 'Capturing snapshot...',
    ldManualDone: n => `Snapshot saved! Captured ${n} character(s).`,
    ldSnapsTitle: 'Saved Snapshots on Disk',
    ldSnapsEmpty: 'No snapshots yet. Click the button above or enable auto-snapshots.',
    ldThLabel: 'Label',
    ldThKind: 'Type',
    ldThDate: 'Captured (UTC)',
    ldThChars: 'Characters',
    ldThSize: 'Size',
    ldKindAuto: 'Auto',
    ldKindManual: 'Manual',
    ldTopTitle: 'Ladder Top-10 Preview',
    ldTopEmpty: 'No characters in save database yet.',
    ldToastSaved: 'Ladder & snapshot settings saved!',
    ldToastReset: 'Ladder settings reset to defaults.',
    ldToastDel: 'Snapshot deleted from disk.',
    ldConfirmDelSnap: 'Delete this snapshot group and all its saved builds from disk?',
    ldConfirmReset: 'Reset ladder settings to defaults? (Saved snapshots on disk are preserved.)',
    v1425Title: 'Build export',
    v1425Main: 'Bandit choice',
    v1425MainDesc: 'Act 2 bandit allegiance (Kraityn, Alira, Oak, or Kill All) is read from the snapshot quest flags. Older snapshots without recorded bandit data default to Kill All with a note in Build Notes.',
    v1425Second: 'Paragon levels',
    v1425SecondDesc: 'Path of Building XML always clamps character level to 1–100. Paragon super-levels (+N) are exported separately in Build Notes (zeroed when Paragon is off and clamped to the configured ceiling).',
    v1425More: 'Copy code',
    v1425MoreHint: 'Pick a character and snapshot (live or archived) to copy the Path of Building code, or open a character card below.',
    v1425CharLbl: 'Character',
    v1425SnapLbl: 'Snapshot',
    v1425LiveOpt: 'Live',
    v1425CopyBtn: 'Copy PoB code',
    v1425NoChars: 'No characters available for export.',
    v1425BanditUnknown: 'Not recorded in snapshot',
    v1425LegacyAssumption: 'Legacy snapshot: defaults to Kill All',
    v1425ParagonSummary: (lvl, p) => p > 0 ? `XML max 100 · Paragon +${p} (in Build Notes)` : `XML lvl ${Math.min(100, Number(lvl || 1))} · no Paragon`,
    v1425LoadingMeta: 'Loading snapshot details…',
    v1425PobShort: 'PoB',
    v1425SelectedBar: 'PoB export for selected character',
    v1425OpenModal: 'Inspect build',
    enabledLbl: 'Enable Challenges system and automatic tracking',
    announceLbl: 'Announce completions in chat to all online players',
    autoMtxLbl: 'Automatically grant MTX / Pets to account on completion',
    loadStarter: 'Load Starter Pack (12 Challenges)',
    newChallenge: '+ New Challenge',
    newMilestone: '+ New Milestone',
    filterAllRot: 'All Rotations',
    filterAllDiff: 'Any Difficulty',
    filterAllStatus: 'Any Status',
    searchPh: 'Search by title, condition, or reward...',
    diff: { easy: 'Easy', medium: 'Medium', hard: 'Hard', uber: 'Uber' },
    status: { active: 'Active', archived: 'Archived', hidden: 'Hidden' },
    pts: n => `${n} pts`,
    completedBy: pct => `Completed by: ${pct}%`,
    edit: 'Edit',
    duplicate: 'Duplicate',
    archive: 'Archive',
    activate: 'Activate',
    del: 'Delete',
    noChallenges: 'No challenges configured yet. Click "Load Starter Pack (12 Challenges)" or create your own.',
    noFiltered: 'No challenges match the current filters.',
    msTitle: 'League Milestones (rewards for total completed challenges or points)',
    msEmpty: 'No milestones yet. Add a milestone for 3/6/12 challenges or N points.',
    msMetricCompleted: 'Completed Challenges',
    msMetricPoints: 'Challenge Points',
    rotTitle: 'Rotations / Seasons Management',
    rotSub: 'Toggle visibility of an entire rotation in one click (click "Save" when done).',
    rotEmpty: 'No rotations yet — they appear automatically from the Rotation field on challenges.',
    rotActiveAll: 'Activate All',
    rotArchiveAll: 'Archive All',
    rotHideAll: 'Hide All',
    rotHighlight: 'Set Current',
    rotCurrent: 'Current Rotation',
    playersTitle: 'Player Progress & Base Telemetry',
    playersSub: 'Select an account to manually grant or reset challenges (e.g. for events or contests).',
    noPlayers: 'No player data yet. Telemetry appears once players log in and play.',
    thAccount: 'Account / Character',
    thDone: 'Completed',
    thPoints: 'Points',
    thUnclaimed: 'Pending (/claim)',
    thTelemetry: 'Telemetry (Kills / Maps / Lvl / Delve / Hours)',
    thAction: 'Actions',
    manageAcc: 'Manage',
    accDetailTitle: acc => `Challenge Checklist for Account: ${acc}`,
    grantBtn: 'Grant',
    revokeBtn: 'Reset',
    claimedBadge: 'Claimed',
    unclaimedBadge: 'Pending /claim',
    inProgressBadge: 'In Progress',
    modalNewCh: 'New Challenge',
    modalEditCh: 'Edit Challenge',
    modalNewMs: 'New Milestone',
    modalEditMs: 'Edit Milestone',
    cancel: 'Cancel',
    apply: 'Apply',
    fTitleRu: 'Title (RU)',
    fTitleEn: 'Title (EN)',
    fDescRu: 'Description (RU)',
    fDescEn: 'Description (EN)',
    fDiff: 'Difficulty',
    fPoints: 'Points',
    fRotation: 'Rotation / Group',
    fStatus: 'Status',
    fSort: 'Sort Order',
    fCond: 'Condition Type',
    fTarget: 'Target Value',
    fFilter: 'Optional Filter',
    fRewards: 'Rewards (multiple allowed)',
    fMetric: 'Milestone Metric',
    fThreshold: 'Threshold',
    rType: { mtx: 'MTX / Pet', currency: 'Currency', unique: 'Unique', item: 'Item', gold: 'Gold' },
    rSearchPh: 'Search reward catalog...',
    rAmount: 'Amount',
    rAdd: '+ Add Reward',
    rNone: 'No rewards attached',
    toastSaved: 'Challenges saved and applied live!',
    toastReset: 'Challenges reset.',
    toastStarter: 'Starter pack (12 challenges + 3 milestones) loaded into editor. Review and click "Save"!',
    toastGrantOk: 'Player progress updated!',
    confirmReset: 'Reset all challenge & milestone definitions? (Player progress on disk is preserved.)',
    confirmDel: 'Delete this entry?',
    unsavedHint: 'Unsaved changes — click "Save" in the top-right.',
    ldCheckBuild: 'Check Build',
    ldInspect: 'Inspect',
  },
};

let chDirty = false;
const chRewardRequest = latestRequest();
const chStateRequest = latestRequest();
const ldStateRequest = latestRequest();

function chRotationName(name) {
  const value = name || 'Постоянные';
  return lang === 'en' ? value.replace(/^Постоянные$/, 'Permanent').replace(/^Ротация (\d+)$/, 'Rotation $1') : value;
}

function chTargetRange(type) {
  if (type === 'reach_level') return [1, 100];
  if (type === 'reach_paragon') return [101, 120];
  if (type === 'manual' || type === 'quest_flag') return [1, 1];
  return [1, 1000000000];
}

function chT() { return CH_T[lang] || CH_T.ru; }

async function loadChallenges() {
  try {
    const r = await apiRequest('/api/challenges/state', { cache: 'no-store' }, chStateRequest.begin());
    if (!r.ok) return;
    challengesState = r.data;
    globalThis.bsAdmin?.rememberConfig(challengesState);
    challengesLoaded = true;
    chDirty = false;
    if (chSubTab !== 'stats' && !(chSubTab === 'ladder' && ladderState)) renderChallenges();
  } catch (e) {
    console.error('loadChallenges failed', e);
  }
}

function loadLadderState() {
  if (!ladderLoadingPromise) {
    ladderLoadingPromise = fetchLadderState().finally(() => { ladderLoadingPromise = null; });
  }
  return ladderLoadingPromise;
}

async function fetchLadderState() {
  const host = ['ladder','builds'].includes(chSubTab) && !ladderState ? $('chContent') : null;
  const stopSkel = host && typeof bsDelayedSkeleton === 'function' ? bsDelayedSkeleton(host, 'ladder') : () => {};
  try {
    const r = await apiRequest('/api/ladder/state', { cache: 'no-store' }, ldStateRequest.begin());
    stopSkel();
    if (!r.ok) {
      if (r.message && ['ladder','builds'].includes(chSubTab) && !ladderState) $('chContent').textContent = r.message;
      return;
    }
    ladderState = r.data;
    globalThis.bsAdmin?.rememberConfig(ladderState);
    ladderLoaded = true;
    ladderDirty = false;
    if (['ladder','builds'].includes(chSubTab)) renderChallenges();
  } catch (e) {
    stopSkel();
    console.error('loadLadderState failed', e);
  }
}

function applyLangChallenges() {
  const t = chT();
  if ($('lblChPageTitle')) $('lblChPageTitle').textContent = t.pageTitle;
  if ($('lblChPageSub')) $('lblChPageSub').textContent = t.pageSub;
  if ($('btnSaveChallenges')) $('btnSaveChallenges').textContent = t.save;
  if ($('btnResetChallenges')) $('btnResetChallenges').textContent = t.reset;
  $('chSubBtnBuilds').textContent = t.subBuilds;
  if ($('chSubBtnBuilder')) $('chSubBtnBuilder').textContent = t.subBuilder;
  if ($('chSubBtnMilestones')) $('chSubBtnMilestones').textContent = t.subMilestones;
  if ($('chSubBtnPlayers')) $('chSubBtnPlayers').textContent = t.subPlayers;
  $('chSubBtnStats').textContent = t.subStats;
  if ($('chSubBtnDropFeed')) $('chSubBtnDropFeed').textContent = t.subDropFeed;
  if ($('chSubBtnDeathRecap')) $('chSubBtnDeathRecap').textContent = t.subDeathRecap;
  if ($('chSubBtnSpectres')) $('chSubBtnSpectres').textContent = t.subSpectres;
  if ($('chSubBtnLadder')) $('chSubBtnLadder').textContent = t.subLadder;
  if ($('btnCancelChModal')) $('btnCancelChModal').textContent = t.cancel;
  $('btnCloseChModal').setAttribute('aria-label', t.cancel);
  $('btnCloseChModal').title = t.cancel;
  if ($('btnConfirmChModal')) $('btnConfirmChModal').textContent = t.apply;
  if (challengesLoaded || ladderLoaded || ['stats', 'dropfeed', 'deathrecap', 'spectres'].includes(chSubTab)) renderChallenges();
  if (chModalContext) { syncChModalFieldsToDraft(); renderChModalBody(); }
}

function switchChallengesSub(sub, opts = {}) {
  const valid = document.querySelector(`#panelChallenges [data-sub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'ladder';
  if (chSubTab === 'dropfeed' && valid !== 'dropfeed' && typeof stopDropFeedAdminPolling === 'function')
    stopDropFeedAdminPolling();
  if (chSubTab === 'deathrecap' && valid !== 'deathrecap' && typeof stopDeathRecapAdminPolling === 'function')
    stopDeathRecapAdminPolling();
  if (valid !== 'ladder') closeAdminLadderInspector(false);
  chSubTab = valid;
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'challenges', valid);
  document.querySelectorAll('#panelChallenges .bs-subtab').forEach(b => b.classList.toggle('active', b.dataset.sub === chSubTab));
  if (!opts.skipLoad) renderChallenges();
}

function wireChallengesEvents() {
  if ($('btnSaveChallenges')) $('btnSaveChallenges').onclick = () => {
    if (chSubTab === 'spectres') return spectreAdmin.save();
    return chSubTab === 'ladder' ? saveLadderConfig() : chSubTab === 'dropfeed' ? saveDropFeedConfig() : chSubTab === 'deathrecap' ? saveDeathRecapConfig() : saveChallenges();
  };
  if ($('btnResetChallenges')) $('btnResetChallenges').onclick = () => {
    if (chSubTab === 'spectres') return spectreAdmin.reload();
    return chSubTab === 'ladder' ? resetLadderConfig() : chSubTab === 'dropfeed' ? resetDropFeedConfig() : chSubTab === 'deathrecap' ? resetDeathRecapConfig() : resetChallenges();
  };
  studioNav.register('challenges', {
    save: async () => {
      if (chSubTab === 'ladder') await saveLadderConfig();
      else if (chSubTab === 'dropfeed') await saveDropFeedConfig();
      else if (chSubTab === 'deathrecap') await saveDeathRecapConfig();
      else if (chSubTab === 'spectres') await spectreAdmin.save();
      else if (chSubTab === 'builder' || chSubTab === 'milestones') await saveChallenges();
    },
    discard: async () => {
      if (chSubTab === 'ladder') await loadLadderState();
      else if (chSubTab === 'dropfeed') await loadDropFeedAdmin();
      else if (chSubTab === 'deathrecap') await loadDeathRecapAdmin();
      else if (chSubTab === 'spectres') await spectreAdmin.reload();
      else if (chSubTab === 'builder' || chSubTab === 'milestones') await loadChallenges();
    }
  });
  document.querySelectorAll('#panelChallenges .bs-subtab').forEach(btn => {
    btn.onclick = () => switchChallengesSub(btn.dataset.sub);
  });
  if ($('btnCloseChModal')) $('btnCloseChModal').onclick = closeChModal;
  if ($('btnCancelChModal')) $('btnCancelChModal').onclick = closeChModal;
  if ($('btnConfirmChModal')) $('btnConfirmChModal').onclick = confirmChModal;
  if ($('chEditModal')) $('chEditModal').onclick = e => { if (e.target === $('chEditModal')) closeChModal(); };
}

async function saveLadderConfig() {
  if (!ladderState) return;
  if (!validNumbers(document.querySelectorAll('#chContent input[type=number]'))) return;
  const hours = ladderState.config.snapshotMilestonesHours.map(m => m.hours);
  if (new Set(hours).size !== hours.length) return toast(lang === 'ru' ? 'Укажите разное время для каждого снимка.' : 'Use a different hour for each snapshot.');
  const payload = JSON.stringify(ladderState.config);
  const res = await apiRequest('/api/ladder/save', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: payload,
  }, ldStateRequest.begin());
  if (!res.ok) return;
  ladderDirty = JSON.stringify(ladderState.config) !== payload;
  globalThis.bsAdmin?.rememberConfig(res.data.state);
  if (ladderDirty) res.data.state.config = ladderState.config;
  ladderState = res.data.state;
  renderChallenges();
  toast(chT().ldToastSaved);
}

async function resetLadderConfig() {
  if (!(await bsConfirm(chT().ldConfirmReset))) return;
  const res = await apiRequest('/api/ladder/reset', { method: 'POST' });
  if (!res.ok) return;
  const data = res.data;
  ladderState = data.state;
  globalThis.bsAdmin?.rememberConfig(ladderState);
  ladderDirty = false;
  renderChallenges();
  toast(chT().ldToastReset);
}

async function saveChallenges() {
  if (!challengesState) return;
  const payload = JSON.stringify(challengesState.config);
  const res = await apiRequest('/api/challenges/save', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: payload,
  }, chStateRequest.begin());
  if (!res.ok) return;
  chDirty = JSON.stringify(challengesState.config) !== payload;
  globalThis.bsAdmin?.rememberConfig(res.data.state);
  if (chDirty) res.data.state.config = challengesState.config;
  challengesState = res.data.state;
  renderChallenges();
  toast(chT().toastSaved);
}

async function resetChallenges() {
  if (!(await bsConfirm(chT().confirmReset))) return;
  const res = await apiRequest('/api/challenges/reset', { method: 'POST' });
  if (!res.ok) return;
  const data = res.data;
  challengesState = data.state;
  globalThis.bsAdmin?.rememberConfig(challengesState);
  chDirty = false;
  renderChallenges();
  toast(chT().toastReset);
}

async function loadStarterPack() {
  const res = await apiRequest('/api/challenges/starter-pack', { method: 'POST' });
  if (!res.ok) return;
  const data = res.data;
  if (!data.config) return;
  challengesState.config = {
    ...data.config,
    enabled: challengesState.config.enabled,
  };
  chDirty = true;
  renderChallenges();
  toast(chT().toastStarter);
}

function formatRewardPill(r) {
  const cls = r.type === 'mtx' ? 'r-mtx'
    : r.type === 'unique' ? 'r-unique'
    : r.type === 'gold' ? 'r-gold'
    : 'r-currency';
  const tag = chT().rType[r.type] || '';
  const text = r.type === 'gold'
    ? `${Number(r.amount || 0).toLocaleString()} ${chT().rType.gold}`
    : r.type === 'mtx'
      ? `MTX: ${r.label || r.target}`
      : `${r.amount > 1 ? r.amount + '× ' : ''}${r.label || r.target}`;
  const art = r.iconArt || (challengesState?.rewardIcons || {})[`${r.type}|${r.target}`] || '';
  const rIco = (r.type === 'gold' || r.type === 'mtx') ? '' : bsIco(art, r.type === 'unique' ? 'unique' : 'currency', `sm ${r.type === 'unique' ? 'bs-ico-unique' : 'bs-ico-currency'}`);
  return `<span class="ch-reward-pill ${cls}" title="${esc(tag)}">${rIco}${esc(text)}</span>`;
}

function formatConditionLine(ch) {
  const cat = (challengesState?.catalogs?.conditions || []).find(x => x.id === ch.conditionType);
  const name = cat ? (lang === 'en' ? cat.nameEn : cat.nameRu) : ch.conditionType;
  let extra = '';
  if (ch.conditionType === 'kill_monsters') {
    const kf = (challengesState?.catalogs?.killFilters || []).find(x => x.id === (ch.optionalFilter || 'any'));
    extra = kf ? ` [${lang === 'en' ? kf.nameEn : kf.nameRu}]` : '';
  } else if (ch.conditionType === 'complete_maps' && ch.optionalFilter) {
    extra = ` [T${ch.optionalFilter}+]`;
  } else if (ch.optionalFilter) {
    extra = ` [${ch.optionalFilter}]`;
  }
  return `${name}${extra} → ${Number(ch.targetValue || 1).toLocaleString()}`;
}

let selectedStatsCharacter;
let statsRequest = 0;

async function loadCharacterStats(root) {
  const request = ++statsRequest;
  const ru = lang === 'ru';
  const query = selectedStatsCharacter ? '?' + new URLSearchParams(selectedStatsCharacter) : '';
  root.textContent = ru ? 'Загрузка…' : 'Loading…';
  const response = await apiRequest('/api/character-stats' + query, { cache: 'no-store' });
  if (request !== statsRequest || chSubTab !== 'stats') return;
  if (!response.ok) {
    root.textContent = ru ? 'Не удалось загрузить статистику' : 'Failed to load statistics';
    return;
  }
  const { characters, stats } = response.data;
  const selected = characters.findIndex(c => c.name === selectedStatsCharacter?.name && c.account === selectedStatsCharacter?.account);
  const options = characters.map((c, i) => `<option value="${i}" ${i === selected ? 'selected' : ''}>${esc(c.name)} · ${esc(c.account)}</option>`).join('');
  const renderStatsCard = () => {
    root.innerHTML = `<div class="card">
      <div class="cs-tools"><select aria-label="${ru ? 'Персонаж' : 'Character'}" ${options ? '' : 'disabled'}>${options}</select>
      <button class="btn" type="button" data-cs-refresh>${ru ? 'Обновить' : 'Refresh'}</button></div>
      ${characterStatsHtml(stats, lang, esc, { hideZeros: chStatsHideZeros })}</div>`;
    const select = root.querySelector('select');
    selectedStatsCharacter = characters[select.selectedIndex];
    select.onchange = () => {
      selectedStatsCharacter = characters[select.selectedIndex];
      loadCharacterStats(root);
    };
    root.querySelector('[data-cs-refresh]').onclick = () => loadCharacterStats(root);
    const zBtn = root.querySelector('[data-cs-zeros]');
    if (zBtn) zBtn.onclick = () => { chStatsHideZeros = !chStatsHideZeros; renderStatsCard(); };
  };
  renderStatsCard();
}

function renderChallenges() {
  studioNav.refresh('challenges');
  const t = chT();
  const root = $('chContent');
  if (!root) return;
  const ladder = chSubTab === 'ladder';
  root.dataset.section = chSubTab;
  const stats = chSubTab === 'stats';
  const players = chSubTab === 'players';
  const dropfeed = chSubTab === 'dropfeed';
  const deathrecap = chSubTab === 'deathrecap';
  const spectres = chSubTab === 'spectres';
  const builds = chSubTab === 'builds';
  const hideActions = stats || players || builds;
  for (const el of [$('btnSaveChallenges'), $('btnResetChallenges')]) {
    if (el) el.classList.toggle('hidden', hideActions);
  }
  if ($('chActiveBadge')) $('chActiveBadge').classList.toggle('hidden', builds || stats || dropfeed || deathrecap || spectres);
  if ($('btnSaveChallenges') && $('btnResetChallenges')) {
    const ru = lang === 'ru';
    if (ladder) {
      $('btnSaveChallenges').textContent = ru ? 'Сохранить ладдер' : 'Save Ladder';
      $('btnResetChallenges').textContent = ru ? 'Сбросить ладдер' : 'Reset Ladder';
    } else if (dropfeed) {
      $('btnSaveChallenges').textContent = ru ? 'Сохранить ленту дропа' : 'Save Drop Feed';
      $('btnResetChallenges').textContent = ru ? 'Сбросить правила ленты' : 'Reset Drop Feed Rules';
    } else if (deathrecap) {
      $('btnSaveChallenges').textContent = ru ? 'Сохранить разбор смертей' : 'Save Death Recap';
      $('btnResetChallenges').textContent = ru ? 'Сбросить правила разбора' : 'Reset Death Recap Rules';
    } else if (spectres) {
      $('btnSaveChallenges').textContent = ru ? 'Сохранить настройки' : 'Save settings';
      $('btnResetChallenges').textContent = ru ? 'Отменить правки' : 'Discard edits';
    } else {
      $('btnSaveChallenges').textContent = t.save;
      $('btnResetChallenges').textContent = t.reset;
    }
  }
  $('presetBarChallenges').classList.toggle('hidden', builds || ladder || stats || dropfeed || deathrecap || spectres);
  $('presetBarLadder').classList.toggle('hidden', !ladder);
  $('chSubBtnLadder').classList.toggle('has-draft', ladderDirty);
  $('chSubBtnBuilder').classList.toggle('has-draft', chDirty);
  if ($('chSubBtnDropFeed')) $('chSubBtnDropFeed').classList.toggle('has-draft', typeof dropFeedDirty !== 'undefined' && dropFeedDirty);
  if ($('chSubBtnDeathRecap')) $('chSubBtnDeathRecap').classList.toggle('has-draft', typeof deathRecapDirty !== 'undefined' && deathRecapDirty);
  if (builds) {
    root.replaceChildren();
    if (ladderState) mountV1425BuildExportCard(root, ladderState, t);
    else {
      root.textContent = lang === 'ru' ? 'Загрузка…' : 'Loading…';
      loadLadderState();
    }
    return;
  }
  if (stats) return loadCharacterStats(root);
  if (spectres) return spectreAdmin.mount(root);
  if (dropfeed) return typeof mountDropFeedAdmin === 'function' ? mountDropFeedAdmin(root) : null;
  if (deathrecap) return typeof mountDeathRecapAdmin === 'function' ? mountDeathRecapAdmin(root) : null;
  if (ladder) {
    const badge = $('chActiveBadge');
    const enabled = ladderState?.config?.enabled;
    badge.textContent = enabled == null ? '…' : enabled ? (lang === 'ru' ? 'Ладдер включён' : 'Ladder enabled') : t.activeBadge(0, false);
    badge.className = 'badge' + (enabled ? ' ok' : '');
    if (!ladderState) {
      root.innerHTML = `<div class="card studio-empty-note standalone">${lang === 'ru' ? 'Загрузка…' : 'Loading…'}</div>`;
      if (!ladderLoaded) loadLadderState();
      return;
    }
    const dirtyBanner = ladderDirty
      ? `<div class="studio-notice warning ch-unsaved">${esc(t.unsavedHint)}</div>`
      : '';
    root.innerHTML = dirtyBanner + renderLadderSubtab(ladderState, t);
    bindLadderSubtabEvents();
    return;
  }

  if (!challengesState) return;
  const cfg = challengesState.config;
  const activeCount = (cfg.challenges || []).filter(c => c.status === 'active').length;
  const badge = $('chActiveBadge');
  if (badge) {
    badge.textContent = t.activeBadge(activeCount, cfg.enabled);
    badge.className = 'badge ' + (cfg.enabled && activeCount > 0 ? 'ok' : '');
  }

  const dirtyBanner = chDirty
    ? `<div class="studio-notice warning ch-unsaved">${esc(t.unsavedHint)}</div>`
    : '';

  if (chSubTab === 'builder') root.innerHTML = dirtyBanner + renderBuilderSubtab(cfg, t);
  else if (chSubTab === 'milestones') root.innerHTML = dirtyBanner + renderMilestonesSubtab(cfg, t);
  else root.innerHTML = dirtyBanner + renderPlayersSubtab(cfg, t);

  bindChallengesSubtabEvents(cfg);
}

function renderBuilderSubtab(cfg, t) {
  const rotations = [...new Set((cfg.challenges || []).map(c => c.rotation).filter(Boolean))].sort();
  const rates = challengesState.completionRates || {};

  const filtered = (cfg.challenges || [])
    .map((c, idx) => ({ c, idx }))
    .filter(({ c }) => {
      if (chFilterRotation && c.rotation !== chFilterRotation) return false;
      if (chFilterDifficulty && c.difficulty !== chFilterDifficulty) return false;
      if (chFilterStatus && c.status !== chFilterStatus) return false;
      if (chSearchText) {
        const q = chSearchText.toLowerCase();
        const blob = `${c.titleRu} ${c.titleEn} ${c.descriptionRu} ${c.descriptionEn} ${c.conditionType} ${c.optionalFilter} ${(c.rewards || []).map(r => r.label + ' ' + r.target).join(' ')}`.toLowerCase();
        if (!blob.includes(q)) return false;
      }
      return true;
    })
    .sort((a, b) => (a.c.sortOrder || 0) - (b.c.sortOrder || 0));

  const cardsHtml = (cfg.challenges || []).length === 0
    ? `<div class="card studio-empty-note standalone">${esc(t.noChallenges)}</div>`
    : filtered.length === 0
      ? `<div class="card studio-empty-note standalone">${esc(t.noFiltered)}</div>`
      : `<div class="ch-grid">${filtered.map(({ c, idx }) => {
          const title = lang === 'en' ? (c.titleEn || c.titleRu) : (c.titleRu || c.titleEn);
          const desc = lang === 'en' ? (c.descriptionEn || c.descriptionRu) : (c.descriptionRu || c.descriptionEn);
          const diffLbl = t.diff[c.difficulty] || c.difficulty;
          const stLbl = t.status[c.status] || c.status;
          const cardCls = c.status === 'archived' ? 'archived' : c.status === 'hidden' ? 'hidden-ch' : '';
          const pct = rates[c.id] ?? 0;
          return `<div class="ch-card ${cardCls}">
            <div class="ch-card-top">
              <div>
                <div class="ch-card-title">${esc(title)}</div>
                <div style="display:flex;gap:6px;flex-wrap:wrap;margin-top:4px">
                  <span class="badge ch-diff-${esc(c.difficulty)}">${esc(diffLbl)} · ${esc(t.pts(c.points))}</span>
                  <span class="badge">${esc(chRotationName(c.rotation))}</span>
                  ${c.status !== 'active' ? `<span class="badge">${esc(stLbl)}</span>` : ''}
                  <span class="badge">${esc(t.completedBy(pct))}</span>
                </div>
              </div>
            </div>
            ${desc ? `<div class="ch-card-desc">${esc(desc)}</div>` : ''}
            <div class="ch-condition">${esc(formatConditionLine(c))}</div>
            <div class="ch-rewards-row">
              ${(c.rewards || []).length ? c.rewards.map(formatRewardPill).join('') : `<span style="font-size:11.5px;color:var(--muted)">${esc(t.rNone)}</span>`}
            </div>
            <div class="ch-card-actions">
              <button type="button" class="btn-sm" data-ch-edit="${idx}">${esc(t.edit)}</button>
              <button type="button" class="btn-sm" data-ch-dup="${idx}">${esc(t.duplicate)}</button>
              <button type="button" class="btn-sm" data-ch-toggle-arch="${idx}">${esc(c.status === 'active' ? t.archive : t.activate)}</button>
              <button type="button" class="btn-sm danger" data-ch-del="${idx}" style="margin-left:auto">${esc(t.del)}</button>
            </div>
          </div>`;
        }).join('')}</div>`;

  return `
    <div class="card" style="margin-bottom:12px">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap">
        <div style="display:flex;flex-direction:column;gap:8px">
          <label class="chk-label"><input type="checkbox" class="bs-toggle" id="chEnabledToggle" ${cfg.enabled ? 'checked' : ''}><span style="font-weight:600">${esc(t.enabledLbl)}</span></label>
          <div style="display:flex;gap:18px;flex-wrap:wrap">
            <label class="chk-label"><input type="checkbox" id="chAnnounceChk" ${cfg.announceGlobally ? 'checked' : ''}><span>${esc(t.announceLbl)}</span></label>
            <label class="chk-label"><input type="checkbox" id="chAutoMtxChk" ${cfg.autoGrantMtxOnComplete ? 'checked' : ''}><span>${esc(t.autoMtxLbl)}</span></label>
          </div>
        </div>
        <div style="display:flex;gap:8px;flex-wrap:wrap">
          <button type="button" class="btn" id="btnChLoadStarter">${esc(t.loadStarter)}</button>
          <button type="button" class="btn primary" id="btnChAddNew">${esc(t.newChallenge)}</button>
        </div>
      </div>
    </div>

    <div class="card ch-filters">
      <div class="ch-filter-row">
        <input type="search" id="chSearchInput" placeholder="${esc(t.searchPh)}" value="${esc(chSearchText)}">
        <select id="chRotFilter">
          <option value="">${esc(t.filterAllRot)}</option>
          ${rotations.map(r => `<option value="${esc(r)}" ${chFilterRotation === r ? 'selected' : ''}>${esc(chRotationName(r))}</option>`).join('')}
        </select>
        <select id="chDiffFilter">
          <option value="">${esc(t.filterAllDiff)}</option>
          ${['easy', 'medium', 'hard', 'uber'].map(d => `<option value="${d}" ${chFilterDifficulty === d ? 'selected' : ''}>${esc(t.diff[d])}</option>`).join('')}
        </select>
        <select id="chStatusFilter">
          <option value="">${esc(t.filterAllStatus)}</option>
          ${['active', 'archived', 'hidden'].map(s => `<option value="${s}" ${chFilterStatus === s ? 'selected' : ''}>${esc(t.status[s])}</option>`).join('')}
        </select>
      </div>
    </div>

    ${cardsHtml}
  `;
}

function renderMilestonesSubtab(cfg, t) {
  const msList = cfg.milestones || [];
  const rotMap = new Map();
  (cfg.challenges || []).forEach(c => {
    const r = c.rotation || 'Постоянные';
    if (!rotMap.has(r)) rotMap.set(r, { total: 0, active: 0, archived: 0, hidden: 0 });
    const entry = rotMap.get(r);
    entry.total++;
    if (c.status === 'active') entry.active++;
    else if (c.status === 'archived') entry.archived++;
    else entry.hidden++;
  });

  const msHtml = msList.length === 0
    ? `<div class="studio-empty-note">${esc(t.msEmpty)}</div>`
    : `<div class="ch-ms-strip">${msList.map((m, idx) => {
        const title = lang === 'en' ? (m.titleEn || m.titleRu) : (m.titleRu || m.titleEn);
        const metricLbl = m.metric === 'points' ? t.msMetricPoints : t.msMetricCompleted;
        return `<div class="ch-ms-card">
          <div style="display:flex;justify-content:space-between;align-items:center;gap:6px">
            <strong style="font-size:13.5px">${esc(title)}</strong>
            <span class="badge ok">${esc(m.threshold)} · ${esc(metricLbl)}</span>
          </div>
          <div class="ch-rewards-row">
            ${(m.rewards || []).length ? m.rewards.map(formatRewardPill).join('') : `<span style="font-size:11.5px;color:var(--muted)">${esc(t.rNone)}</span>`}
          </div>
          <div style="display:flex;gap:6px;margin-top:auto;padding-top:6px;border-top:1px solid var(--border)">
            <button type="button" class="btn-sm" data-ms-edit="${idx}">${esc(t.edit)}</button>
            <button type="button" class="btn-sm danger" data-ms-del="${idx}" style="margin-left:auto">${esc(t.del)}</button>
          </div>
        </div>`;
      }).join('')}</div>`;

  const rotRows = [...rotMap.entries()].sort((a, b) => a[0].localeCompare(b[0])).map(([name, st]) => {
    const isCur = cfg.activeRotation && cfg.activeRotation.toLowerCase() === name.toLowerCase();
    return `<tr>
      <td><strong>${esc(chRotationName(name))}</strong> ${isCur ? `<span class="badge ok">${esc(t.rotCurrent)}</span>` : ''}</td>
      <td>${st.active} / ${st.total} (${t.status.archived}: ${st.archived}, ${t.status.hidden}: ${st.hidden})</td>
      <td style="text-align:right;white-space:nowrap">
        <button type="button" class="btn-sm" data-rot-set="active" data-rot-name="${esc(name)}">${esc(t.rotActiveAll)}</button>
        <button type="button" class="btn-sm" data-rot-set="archived" data-rot-name="${esc(name)}">${esc(t.rotArchiveAll)}</button>
        <button type="button" class="btn-sm" data-rot-set="hidden" data-rot-name="${esc(name)}">${esc(t.rotHideAll)}</button>
        <button type="button" class="btn-sm primary" data-rot-cur="${esc(name)}">${esc(t.rotHighlight)}</button>
      </td>
    </tr>`;
  }).join('');

  return `
    <div class="card" style="margin-bottom:12px">
      <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;margin-bottom:12px;flex-wrap:wrap">
        <h3 style="margin:0;font-size:15px;color:var(--accent)">${esc(t.msTitle)}</h3>
        <button type="button" class="btn primary" id="btnChAddMilestone">${esc(t.newMilestone)}</button>
      </div>
      ${msHtml}
    </div>

    <div class="card">
      <h3 style="margin:0 0 4px;font-size:15px;color:var(--accent)">${esc(t.rotTitle)}</h3>
      <div style="font-size:12px;color:var(--muted);margin-bottom:12px">${esc(t.rotSub)}</div>
      ${rotMap.size === 0
        ? `<div class="studio-empty-note">${esc(t.rotEmpty)}</div>`
        : `<table><thead><tr><th>${esc(t.fRotation)}</th><th>${esc(t.fStatus)}</th><th></th></tr></thead><tbody>${rotRows}</tbody></table>`}
    </div>
  `;
}

function renderPlayersSubtab(cfg, t) {
  const accounts = challengesState.accounts || [];
  if (accounts.length === 0) {
    return `<div class="card studio-empty-note standalone">${esc(t.noPlayers)}</div>`;
  }

  if (!chSelectedAccount || !accounts.some(a => a.account === chSelectedAccount)) {
    chSelectedAccount = accounts[0].account;
  }

  const rowsHtml = accounts.map(a => {
    const tel = a.telemetry || {};
    const hrs = Math.floor((tel.playtimeSeconds || 0) / 3600);
    const lvlStr = tel.maxParagonLevel > 100 ? `100 (+${tel.maxParagonLevel - 100})` : (tel.maxLevel || 0);
    const isSel = a.account === chSelectedAccount;
    return `<tr style="${isSel ? 'background:var(--accent-bg)' : ''}">
      <td><strong>${esc(a.account)}</strong>${a.lastCharacter ? `<div style="font-size:11.5px;color:var(--muted)">${esc(a.lastCharacter)}</div>` : ''}</td>
      <td>${a.completedCount} / ${a.totalActiveChallenges}</td>
      <td><strong>${a.earnedPoints}</strong> / ${a.totalActivePoints}</td>
      <td>${a.unclaimedRewardsCount > 0 ? `<span class="badge ch-diff-hard">${a.unclaimedRewardsCount}</span>` : '0'}</td>
      <td style="font-size:12px;color:var(--muted)">
        ${lang === 'ru'
          ? `Убийств ${Number(tel.totalKills || 0).toLocaleString('ru')} · Карт ${tel.mapsCompleted || 0} · Ур. ${lvlStr} · Шахта ${tel.maxDelveDepth || 0} · ${hrs} ч`
          : `${Number(tel.totalKills || 0).toLocaleString('en')} kills · ${tel.mapsCompleted || 0} maps · Lvl ${lvlStr} · Delve ${tel.maxDelveDepth || 0} · ${hrs}h`}
      </td>
      <td style="text-align:right">
        <button type="button" class="btn-sm ${isSel ? 'primary' : ''}" data-acc-select="${esc(a.account)}">${esc(t.manageAcc)}</button>
      </td>
    </tr>`;
  }).join('');

  const selAcc = accounts.find(a => a.account === chSelectedAccount);
  const detailRows = (cfg.challenges || []).map(ch => {
    const p = selAcc?.progress?.[ch.id] || { progress: 0, completed: false, claimed: false };
    const title = lang === 'en' ? (ch.titleEn || ch.titleRu) : (ch.titleRu || ch.titleEn);
    const statusBadge = p.completed
      ? (p.claimed ? `<span class="badge ok">${esc(t.claimedBadge)}</span>` : `<span class="badge ch-diff-hard">${esc(t.unclaimedBadge)}</span>`)
      : `<span class="badge">${esc(p.progress)} / ${esc(ch.targetValue)}</span>`;
    return `<tr>
      <td><strong>${esc(title)}</strong> <span class="badge ch-diff-${esc(ch.difficulty)}">${esc(t.diff[ch.difficulty] || ch.difficulty)}</span></td>
      <td>${statusBadge}</td>
      <td style="text-align:right;white-space:nowrap">
        ${!p.completed
          ? `<button type="button" class="btn-sm primary" data-acc-grant="1" data-ch-id="${esc(ch.id)}">${esc(t.grantBtn)}</button>`
          : `<button type="button" class="btn-sm danger" data-acc-grant="0" data-ch-id="${esc(ch.id)}">${esc(t.revokeBtn)}</button>`}
      </td>
    </tr>`;
  }).join('');

  return `
    <div class="card" style="margin-bottom:12px">
      <h3 style="margin:0 0 4px;font-size:15px;color:var(--accent)">${esc(t.playersTitle)}</h3>
      <div style="font-size:12px;color:var(--muted);margin-bottom:12px">${esc(t.playersSub)}</div>
      <table>
        <thead><tr>
          <th>${esc(t.thAccount)}</th>
          <th>${esc(t.thDone)}</th>
          <th>${esc(t.thPoints)}</th>
          <th>${esc(t.thUnclaimed)}</th>
          <th>${esc(t.thTelemetry)}</th>
          <th></th>
        </tr></thead>
        <tbody>${rowsHtml}</tbody>
      </table>
    </div>

    ${selAcc ? `<div class="card">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.accDetailTitle(selAcc.account))}</h3>
      <table><tbody>${detailRows}</tbody></table>
    </div>` : ''}
  `;
}

function bindChallengesSubtabEvents(cfg) {
  if ($('chEnabledToggle')) $('chEnabledToggle').onchange = e => { cfg.enabled = e.target.checked; chDirty = true; renderChallenges(); };
  if ($('chAnnounceChk')) $('chAnnounceChk').onchange = e => { cfg.announceGlobally = e.target.checked; chDirty = true; };
  if ($('chAutoMtxChk')) $('chAutoMtxChk').onchange = e => { cfg.autoGrantMtxOnComplete = e.target.checked; chDirty = true; };
  if ($('btnChLoadStarter')) $('btnChLoadStarter').onclick = loadStarterPack;
  if ($('btnChAddNew')) $('btnChAddNew').onclick = () => openChallengeModal(-1);
  if ($('btnChAddMilestone')) $('btnChAddMilestone').onclick = () => openMilestoneModal(-1);

  if ($('chSearchInput')) $('chSearchInput').oninput = e => {
    const { value, selectionStart, selectionEnd } = e.target;
    chSearchText = value;
    renderChallenges();
    const inp = $('chSearchInput');
    if (inp) {
      inp.focus({ preventScroll: true });
      inp.setSelectionRange(selectionStart, selectionEnd);
    }
  };
  if ($('chRotFilter')) $('chRotFilter').onchange = e => { chFilterRotation = e.target.value; renderChallenges(); };
  if ($('chDiffFilter')) $('chDiffFilter').onchange = e => { chFilterDifficulty = e.target.value; renderChallenges(); };
  if ($('chStatusFilter')) $('chStatusFilter').onchange = e => { chFilterStatus = e.target.value; renderChallenges(); };

  document.querySelectorAll('[data-ch-edit]').forEach(b => b.onclick = () => openChallengeModal(Number(b.dataset.chEdit)));
  document.querySelectorAll('[data-ch-dup]').forEach(b => b.onclick = () => {
    const idx = Number(b.dataset.chDup);
    const src = cfg.challenges[idx];
    if (!src) return;
    const copy = JSON.parse(JSON.stringify(src));
    copy.id = `${src.id}_copy_${Date.now().toString().slice(-4)}`;
    copy.titleRu = `${src.titleRu} (копия)`;
    copy.titleEn = `${src.titleEn} (copy)`;
    cfg.challenges.splice(idx + 1, 0, copy);
    chDirty = true;
    renderChallenges();
  });
  document.querySelectorAll('[data-ch-toggle-arch]').forEach(b => b.onclick = () => {
    const idx = Number(b.dataset.chToggleArch);
    const ch = cfg.challenges[idx];
    if (!ch) return;
    ch.status = ch.status === 'active' ? 'archived' : 'active';
    chDirty = true;
    renderChallenges();
  });
  document.querySelectorAll('[data-ch-del]').forEach(b => b.onclick = async () => {
    if (!(await bsConfirm(chT().confirmDel))) return;
    cfg.challenges.splice(Number(b.dataset.chDel), 1);
    chDirty = true;
    renderChallenges();
  });

  document.querySelectorAll('[data-ms-edit]').forEach(b => b.onclick = () => openMilestoneModal(Number(b.dataset.msEdit)));
  document.querySelectorAll('[data-ms-del]').forEach(b => b.onclick = async () => {
    if (!(await bsConfirm(chT().confirmDel))) return;
    cfg.milestones.splice(Number(b.dataset.msDel), 1);
    chDirty = true;
    renderChallenges();
  });

  document.querySelectorAll('[data-rot-set]').forEach(b => b.onclick = () => {
    const rotName = b.dataset.rotName;
    const nextStatus = b.dataset.rotSet;
    (cfg.challenges || []).forEach(c => {
      if ((c.rotation || 'Постоянные') === rotName) c.status = nextStatus;
    });
    chDirty = true;
    renderChallenges();
  });
  document.querySelectorAll('[data-rot-cur]').forEach(b => b.onclick = () => {
    cfg.activeRotation = b.dataset.rotCur;
    chDirty = true;
    renderChallenges();
  });

  document.querySelectorAll('[data-acc-select]').forEach(b => b.onclick = () => {
    chSelectedAccount = b.dataset.accSelect;
    renderChallenges();
  });
  document.querySelectorAll('[data-acc-grant]').forEach(b => b.onclick = async () => {
    if (chDirty) return toast(lang === 'ru' ? 'Сначала сохраните изменения достижений.' : 'Save challenge changes first.');
    const completed = b.dataset.accGrant === '1';
    const challengeId = b.dataset.chId;
    const res = await apiRequest('/api/challenges/account/grant', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ account: chSelectedAccount, challengeId, completed, resetClaimed: false }),
    });
    if (!res.ok) return;
    const data = res.data;
    globalThis.bsAdmin?.rememberConfig(data.state);
    if (chDirty) data.state.config = challengesState.config;
    challengesState = data.state;
    renderChallenges();
    toast(chT().toastGrantOk);
  });
}

// ---- Challenge / Milestone Editor Modal with Live Reward Search ----

function openChallengeModal(index) {
  const cfg = challengesState.config;
  const draft = index >= 0
    ? JSON.parse(JSON.stringify(cfg.challenges[index]))
    : {
        id: `ch_${Date.now().toString().slice(-6)}`,
        titleRu: '',
        titleEn: '',
        descriptionRu: '',
        descriptionEn: '',
        difficulty: 'medium',
        points: 2,
        rotation: cfg.activeRotation || 'Постоянные',
        status: 'active',
        sortOrder: ((cfg.challenges || []).length + 1) * 10,
        conditionType: 'kill_monsters',
        targetValue: 100,
        optionalFilter: 'any',
        rewards: [],
      };
  chModalContext = { mode: 'challenge', index, draft, rewardType: 'currency', rewardSearch: '', rewardAmount: 1, rewardResults: [] };
  $('chModalTitle').textContent = index >= 0 ? chT().modalEditCh : chT().modalNewCh;
  renderChModalBody();
  $('chEditModal').classList.remove('hidden');
}

function openMilestoneModal(index) {
  const cfg = challengesState.config;
  const draft = index >= 0
    ? JSON.parse(JSON.stringify(cfg.milestones[index]))
    : {
        id: `ms_${Date.now().toString().slice(-6)}`,
        titleRu: '',
        titleEn: '',
        metric: 'completed',
        threshold: 3,
        rewards: [],
      };
  chModalContext = { mode: 'milestone', index, draft, rewardType: 'mtx', rewardSearch: '', rewardAmount: 1, rewardResults: [] };
  $('chModalTitle').textContent = index >= 0 ? chT().modalEditMs : chT().modalNewMs;
  renderChModalBody();
  $('chEditModal').classList.remove('hidden');
}

function closeChModal() {
  chRewardRequest.cancel();
  clearTimeout(chModalContext?.rewardSearchTimer);
  $('chEditModal').classList.add('hidden');
  chModalContext = null;
}

function renderChModalBody() {
  if (!chModalContext) return;
  const t = chT();
  const d = chModalContext.draft;
  const conds = challengesState?.catalogs?.conditions || [];
  const kFilters = challengesState?.catalogs?.killFilters || [];

  let fieldsHtml = '';
  if (chModalContext.mode === 'challenge') {
    const [min, max] = chTargetRange(d.conditionType);
    const curCond = conds.find(x => x.id === d.conditionType);
    let filterInputHtml = '';
    if (d.conditionType === 'kill_monsters') {
      filterInputHtml = `<select id="chMFilter">${kFilters.map(k => `<option value="${esc(k.id)}" ${(d.optionalFilter || 'any') === k.id ? 'selected' : ''}>${esc(lang === 'en' ? k.nameEn : k.nameRu)}</option>`).join('')}</select>`;
    } else if (d.conditionType === 'complete_maps') {
      filterInputHtml = `<input type="number" id="chMFilter" min="1" max="17" placeholder="1–17" value="${esc(d.optionalFilter || '')}">`;
    } else {
      const hint = curCond ? (lang === 'en' ? curCond.filterHintEn : curCond.filterHintRu) : '';
      filterInputHtml = `<input type="text" id="chMFilter" placeholder="${esc(hint)}" value="${esc(d.optionalFilter || '')}">`;
    }

    fieldsHtml = `
      <div class="grid-2" style="margin-bottom:10px">
        <div class="field"><label>${esc(t.fTitleRu)}</label><input type="text" id="chMTitleRu" value="${esc(d.titleRu)}"></div>
        <div class="field"><label>${esc(t.fTitleEn)}</label><input type="text" id="chMTitleEn" value="${esc(d.titleEn)}"></div>
        <div class="field"><label>${esc(t.fDescRu)}</label><input type="text" id="chMDescRu" value="${esc(d.descriptionRu)}"></div>
        <div class="field"><label>${esc(t.fDescEn)}</label><input type="text" id="chMDescEn" value="${esc(d.descriptionEn)}"></div>
      </div>
      <div class="grid-4" style="margin-bottom:10px">
        <div class="field"><label>${esc(t.fDiff)}</label>
          <select id="chMDiff">
            ${['easy', 'medium', 'hard', 'uber'].map(k => `<option value="${k}" ${d.difficulty === k ? 'selected' : ''}>${esc(t.diff[k])}</option>`).join('')}
          </select>
        </div>
        <div class="field"><label>${esc(t.fPoints)}</label><input type="number" id="chMPoints" min="1" max="100" value="${esc(d.points)}"></div>
        <div class="field"><label>${esc(t.fRotation)}</label><input type="text" id="chMRotation" value="${esc(chRotationName(d.rotation))}"></div>
        <div class="field"><label>${esc(t.fStatus)}</label>
          <select id="chMStatus">
            ${['active', 'archived', 'hidden'].map(k => `<option value="${k}" ${d.status === k ? 'selected' : ''}>${esc(t.status[k])}</option>`).join('')}
          </select>
        </div>
      </div>
      <div class="grid-3" style="margin-bottom:12px">
        <div class="field"><label>${esc(t.fCond)}</label>
          <select id="chMCond">
            ${conds.map(c => `<option value="${esc(c.id)}" ${d.conditionType === c.id ? 'selected' : ''}>${esc(lang === 'en' ? c.nameEn : c.nameRu)}</option>`).join('')}
          </select>
        </div>
        <div class="field"><label>${esc(t.fTarget)}</label><input type="number" id="chMTarget" min="${min}" max="${max}" ${min === max ? 'readonly' : ''} value="${esc(d.targetValue)}"></div>
        ${curCond?.needsFilter ? `<div class="field"><label>${esc(t.fFilter)}</label>${filterInputHtml}</div>` : ''}
      </div>
    `;
  } else {
    fieldsHtml = `
      <div class="grid-2" style="margin-bottom:10px">
        <div class="field"><label>${esc(t.fTitleRu)}</label><input type="text" id="chMTitleRu" value="${esc(d.titleRu)}"></div>
        <div class="field"><label>${esc(t.fTitleEn)}</label><input type="text" id="chMTitleEn" value="${esc(d.titleEn)}"></div>
        <div class="field"><label>${esc(t.fMetric)}</label>
          <select id="chMMetric">
            <option value="completed" ${d.metric === 'completed' ? 'selected' : ''}>${esc(t.msMetricCompleted)}</option>
            <option value="points" ${d.metric === 'points' ? 'selected' : ''}>${esc(t.msMetricPoints)}</option>
          </select>
        </div>
        <div class="field"><label>${esc(t.fThreshold)}</label><input type="number" id="chMThreshold" min="1" max="10000" value="${esc(d.threshold)}"></div>
      </div>
    `;
  }

  const rewardsListHtml = (d.rewards || []).length === 0
    ? `<div style="font-size:12px;color:var(--muted);margin-bottom:8px">${esc(t.rNone)}</div>`
    : `<div class="ch-rewards-row" style="margin-bottom:10px">${d.rewards.map((r, ri) =>
        `<span class="ch-reward-pill ${r.type === 'mtx' ? 'r-mtx' : r.type === 'unique' ? 'r-unique' : r.type === 'gold' ? 'r-gold' : 'r-currency'}">
          ${esc(r.type === 'gold' ? `${Number(r.amount).toLocaleString()} ${chT().rType.gold}` : `${r.amount > 1 ? r.amount + '× ' : ''}${r.label || r.target}`)}
          <button type="button" data-ch-rem-reward="${ri}" style="background:none;border:none;color:inherit;cursor:pointer;padding:0 2px;font-weight:700">×</button>
        </span>`
      ).join('')}</div>`;

  const isGold = chModalContext.rewardType === 'gold';
  const pickerHtml = `
    <div style="border-top:1px solid var(--border);padding-top:10px">
      <div style="font-size:13px;font-weight:600;color:var(--accent);margin-bottom:6px">${esc(t.fRewards)}</div>
      ${rewardsListHtml}
      <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;margin-bottom:6px">
        <select id="chRType">
          ${['mtx', 'currency', 'unique', 'item', 'gold'].map(rt => `<option value="${rt}" ${chModalContext.rewardType === rt ? 'selected' : ''}>${esc(t.rType[rt])}</option>`).join('')}
        </select>
        ${isGold ? '' : `<input type="text" id="chRSearch" style="flex:1;min-width:180px" placeholder="${esc(t.rSearchPh)}" value="${esc(chModalContext.rewardSearch)}">`}
        <input type="number" id="chRAmount" style="width:110px" min="1" max="${isGold ? 100000000 : chModalContext.rewardType === 'unique' ? 20 : 10000}" ${chModalContext.rewardType === 'mtx' ? 'hidden' : ''} value="${esc(chModalContext.rewardAmount)}" placeholder="${esc(t.rAmount)}">
        ${isGold ? `<button type="button" class="btn-sm primary" id="btnChAddGoldReward">${esc(t.rAdd)}</button>` : ''}
      </div>
      ${isGold ? '' : `<div id="chRSearchList" class="modal-list" style="max-height:170px"></div>`}
    </div>
  `;

  $('chModalBody').innerHTML = fieldsHtml + pickerHtml;
  bindChModalEvents();
  if (!isGold) runChRewardSearch();
}

function syncChModalFieldsToDraft() {
  if (!chModalContext) return;
  const d = chModalContext.draft;
  if ($('chMTitleRu')) d.titleRu = $('chMTitleRu').value;
  if ($('chMTitleEn')) d.titleEn = $('chMTitleEn').value;
  if (chModalContext.mode === 'challenge') {
    if ($('chMDescRu')) d.descriptionRu = $('chMDescRu').value;
    if ($('chMDescEn')) d.descriptionEn = $('chMDescEn').value;
    if ($('chMDiff')) d.difficulty = $('chMDiff').value;
    if ($('chMPoints')) d.points = Number($('chMPoints').value) || 1;
    if ($('chMRotation') && $('chMRotation').value !== chRotationName(d.rotation))
      d.rotation = $('chMRotation').value.trim();
    if ($('chMStatus')) d.status = $('chMStatus').value;
    if ($('chMCond')) d.conditionType = $('chMCond').value;
    if ($('chMTarget')) d.targetValue = Number($('chMTarget').value) || 1;
    if ($('chMFilter')) d.optionalFilter = $('chMFilter').value;
  } else {
    if ($('chMMetric')) d.metric = $('chMMetric').value;
    if ($('chMThreshold')) d.threshold = Number($('chMThreshold').value) || 1;
  }
}

function bindChModalEvents() {
  if ($('chMDiff')) $('chMDiff').onchange = () => {
    syncChModalFieldsToDraft();
    const defPts = { easy: 1, medium: 2, hard: 4, uber: 8 }[chModalContext.draft.difficulty] || 1;
    chModalContext.draft.points = defPts;
    if ($('chMPoints')) $('chMPoints').value = defPts;
  };
  if ($('chMCond')) $('chMCond').onchange = () => {
    syncChModalFieldsToDraft();
    const [min, max] = chTargetRange(chModalContext.draft.conditionType);
    chModalContext.draft.targetValue = Math.max(min, Math.min(max, chModalContext.draft.targetValue));
    chModalContext.draft.optionalFilter = chModalContext.draft.conditionType === 'kill_monsters' ? 'any' : '';
    renderChModalBody();
  };
  if ($('chRType')) $('chRType').onchange = e => {
    syncChModalFieldsToDraft();
    chModalContext.rewardType = e.target.value;
    chModalContext.rewardSearch = '';
    chModalContext.rewardAmount = chModalContext.rewardType === 'gold' ? 50000 : 1;
    renderChModalBody();
  };
  if ($('chRAmount')) $('chRAmount').oninput = e => { chModalContext.rewardAmount = Math.max(1, Number(e.target.value) || 1); };
  if ($('chRSearch')) $('chRSearch').oninput = e => {
    chModalContext.rewardSearch = e.target.value;
    chRewardRequest.cancel();
    clearTimeout(chModalContext.rewardSearchTimer);
    chModalContext.rewardSearchTimer = setTimeout(runChRewardSearch, 180);
  };
  if ($('btnChAddGoldReward')) $('btnChAddGoldReward').onclick = () => {
    syncChModalFieldsToDraft();
    if (!validNumbers([$('chRAmount')])) return;
    const amt = $('chRAmount').valueAsNumber;
    chModalContext.draft.rewards.push({ type: 'gold', target: '', label: 'Gold', amount: amt });
    renderChModalBody();
  };
  document.querySelectorAll('[data-ch-rem-reward]').forEach(b => b.onclick = () => {
    syncChModalFieldsToDraft();
    chModalContext.draft.rewards.splice(Number(b.dataset.chRemReward), 1);
    renderChModalBody();
  });
}

async function runChRewardSearch() {
  if (!chModalContext || chModalContext.rewardType === 'gold') return;
  const listEl = $('chRSearchList');
  if (!listEl) return;
  try {
    const ctx = chModalContext;
    const current = chRewardRequest.begin();
    const r = await apiRequest(`/api/challenges/rewards/search?type=${encodeURIComponent(chModalContext.rewardType)}&q=${encodeURIComponent(chModalContext.rewardSearch || '')}`, undefined, () => current() && ctx === chModalContext && listEl.isConnected);
    if (!r.ok) return;
    const data = r.data;
    const items = data.items || [];
    if (items.length === 0) {
      listEl.innerHTML = `<div style="padding:10px;color:var(--muted);font-size:12px">—</div>`;
      return;
    }
    listEl.innerHTML = items.map((it, i) => `
      <div class="modal-item" data-ch-pick-r="${i}" style="display:flex;justify-content:space-between;align-items:center;gap:8px">
        <div class="bs-ico-row" style="min-width:0">
          ${it.iconArt ? bsIco(it.iconArt, chModalContext.rewardType === 'unique' ? 'unique' : 'currency', `sm ${chModalContext.rewardType === 'unique' ? 'bs-ico-unique' : 'bs-ico-currency'}`) : ''}
          <div>
            <strong>${esc(it.label)}</strong>
            ${it.isPet ? `<span class="badge ok" style="margin-left:4px">${lang === 'ru' ? 'Питомец' : 'Pet'}</span>` : ''}
            <div style="font-size:11px;color:var(--muted)">${esc(it.sub || it.target)}</div>
          </div>
        </div>
        <span class="btn-sm primary">+</span>
      </div>
    `).join('');
    listEl.querySelectorAll('[data-ch-pick-r]').forEach(el => {
      el.onclick = () => {
        syncChModalFieldsToDraft();
        const picked = items[Number(el.dataset.chPickR)];
        if (!picked || !validNumbers([$('chRAmount')])) return;
        const amt = chModalContext.rewardType === 'mtx' ? 1 : Math.max(1, Number($('chRAmount')?.value) || 1);
        chModalContext.draft.rewards.push({
          type: chModalContext.rewardType,
          target: picked.target,
          label: picked.label,
          amount: amt,
        });
        renderChModalBody();
      };
    });
  } catch { }
}

function confirmChModal() {
  if (!chModalContext || !validNumbers(document.querySelectorAll('#chModalBody input[type=number]:not(#chRAmount)'), true, el => el.id === 'chMFilter')) return;
  if (['kill_boss_id', 'quest_flag'].includes($('chMCond')?.value) && !$('chMFilter')?.value.trim()) {
    toast(lang === 'ru' ? 'Для этого условия нужен параметр.' : 'This condition requires a filter.');
    $('chMFilter')?.focus();
    return;
  }
  syncChModalFieldsToDraft();
  const cfg = challengesState.config;
  const d = chModalContext.draft;
  if (chModalContext.mode === 'challenge') {
    if (chModalContext.index >= 0) cfg.challenges[chModalContext.index] = d;
    else cfg.challenges.push(d);
  } else {
    if (chModalContext.index >= 0) cfg.milestones[chModalContext.index] = d;
    else cfg.milestones.push(d);
  }
  chDirty = true;
  closeChModal();
  renderChallenges();
}

// ---- Subtab 4: Ladder & Snapshots (Admin) ----

function formatBytesShort(bytes) {
  if (!bytes || bytes < 1024) return `${bytes || 0} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

function isoToDatetimeLocal(iso) {
  if (!iso) return '';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '';
  const pad = n => String(n).padStart(2, '0');
  return `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())}T${pad(d.getUTCHours())}:${pad(d.getUTCMinutes())}`;
}

function adminSlotNames() {
  return lang === 'ru' ? {
    Weapon1: 'Оружие', Offhand1: 'Вторая рука', Weapon2: 'Оружие II', Offhand2: 'Вторая рука II',
    Helmet: 'Шлем', BodyArmour: 'Доспех', Gloves: 'Перчатки', Boots: 'Сапоги',
    Belt: 'Пояс', Amulet: 'Амулет', Ring1: 'Кольцо 1', Ring2: 'Кольцо 2', Ring3: 'Кольцо 3',
    Flask: 'Флакон', PassiveJewel: 'Самоцвет',
  } : {
    Weapon1: 'Weapon', Offhand1: 'Offhand', Weapon2: 'Weapon 2', Offhand2: 'Offhand 2',
    Helmet: 'Helmet', BodyArmour: 'Body Armour', Gloves: 'Gloves', Boots: 'Boots',
    Belt: 'Belt', Amulet: 'Amulet', Ring1: 'Ring 1', Ring2: 'Ring 2', Ring3: 'Ring 3',
    Flask: 'Flask', PassiveJewel: 'Jewel',
  };
}

async function openAdminLadderInspector(charName, snapId = 'live', resetTab = true) {
  const request = ++adminLdRequest;
  adminLdChar = charName;
  adminLdSnap = snapId || 'live';
  adminLdLoading = true;
  adminLdSelectedItem = 0;
  if (resetTab) adminLdModalTab = 'build';
  drawAdminLadderInspector();
  const skelHost = document.querySelector('#adminLdModalHost [data-bs-skel="character"]');
  const stopSkel = skelHost && typeof bsDelayedSkeleton === 'function' ? bsDelayedSkeleton(skelHost, 'character') : () => {};

  const params = new URLSearchParams({ name: charName, snapshot: adminLdSnap });
  const res = await apiRequest('/api/ladder/character?' + params.toString(), { cache: 'no-store' });
  stopSkel();
  if (request !== adminLdRequest) return;
  adminLdData = res.ok && res.data?.found ? res.data : null;
  adminLdLoading = false;
  drawAdminLadderInspector(resetTab ? null : '[data-ld-snap].active');
}

async function copyAdminCharacterPob(charName, snapId = 'live') {
  const params = new URLSearchParams({ name: charName, snapshot: snapId || 'live' });
  const res = await apiRequest('/api/ladder/pob?' + params.toString(), { cache: 'no-store' });
  if (!res.ok || !res.data?.code) return;
  try {
    if (navigator.clipboard?.writeText) await navigator.clipboard.writeText(res.data.code);
    else {
      const ta = document.createElement('textarea');
      ta.value = res.data.code;
      document.body.appendChild(ta);
      ta.select();
      document.execCommand('copy');
      ta.remove();
    }
    toast(lang === 'ru' ? 'Код PoB скопирован в буфер!' : 'PoB code copied to clipboard!');
  } catch {
    toast(lang === 'ru' ? 'Не удалось скопировать PoB' : 'Failed to copy PoB');
  }
}

function renderAdminLadderModal() {
  if (!adminLdChar) return '';
  const icoKindFn = cls => {
    const c = String(cls || '').toLowerCase();
    if (/flask|gem|jewel|ring|amulet|belt/.test(c)) return c.includes('flask') ? 'item' : c.includes('gem') ? 'gem' : 'unique';
    return 'item';
  };
  return renderPlayerInspector({
    charName: adminLdChar,
    loading: adminLdLoading,
    inspectData: adminLdData,
    snapId: adminLdSnap,
    modalTab: adminLdModalTab,
    selectedItemIdx: adminLdSelectedItem,
    language: lang,
    icoKindFn,
    hideZeros: chStatsHideZeros,
    labels: {
      close: lang === 'ru' ? 'Закрыть' : 'Close',
      loading: lang === 'ru' ? 'Загрузка сборки…' : 'Loading build…',
      empty: lang === 'ru' ? 'Персонаж не найден' : 'Character not found',
      tmLive: lang === 'ru' ? 'Сейчас (Live)' : 'Live',
      slotNames: adminSlotNames(),
    },
    backdropId: 'adminLdModalBackdrop',
    closeBtnId: 'btnAdminLdClose',
    checkBtnId: 'btnAdminLdCheckBuild',
    pobBtnId: 'btnAdminLdCopyPob',
  });
}

function formatBanditLabel(rawBandit) {
  const raw = typeof rawBandit === 'string' ? rawBandit.trim() : '';
  const ru = lang === 'ru';
  if (raw === 'Kraityn') return { text: ru ? 'Крайтын' : 'Kraityn', assumed: false };
  if (raw === 'Alira') return { text: ru ? 'Алира' : 'Alira', assumed: false };
  if (raw === 'Oak') return { text: ru ? 'Дуб' : 'Oak', assumed: false };
  if (raw === 'None') return { text: ru ? 'Убить всех (Эрамир)' : 'Kill All (Eramir)', assumed: false };
  return { text: chT().v1425BanditUnknown, assumed: true };
}

async function fetchAdminPobMeta(charName, snapId, onDone) {
  if (!charName || typeof apiRequest !== 'function') return;
  const key = `${charName}::${snapId || 'live'}`;
  if (adminLdPobMetaCache.has(key)) {
    if (onDone) onDone(adminLdPobMetaCache.get(key));
    return;
  }
  const current = adminLdPobMetaReq.begin();
  const params = new URLSearchParams({ name: charName, snapshot: snapId || 'live' });
  const res = await apiRequest('/api/ladder/character?' + params.toString(), { cache: 'no-store' }, current);
  if (!current()) return;
  const build = res?.ok && res.data?.found ? res.data.build : null;
  if (build) adminLdPobMetaCache.set(key, build);
  if (onDone) onDone(build);
}

function renderLadderSubtab(st, t) {
  const cfg = st.config || {};
  const milestones = cfg.snapshotMilestonesHours || [];
  const hiddenSet = new Set((cfg.hideAccounts || []).map(a => a.toLowerCase()));
  const allAccounts = [...new Set([...(st.accounts || []), ...(cfg.hideAccounts || [])])].sort((a, b) => a.localeCompare(b));
  const groups = st.snapshotGroups || [];
  const top = st.topPreview || [];
  const leagues = st.leagues || [];
  const selectedLeague = resolveAdminLadderLeague(leagues);
  if (ladderForm.league && !selectedLeague) ladderForm.league = '';

  if (!adminLdPobChar || !top.some(r => r.name === adminLdPobChar)) {
    adminLdPobChar = top[0]?.name || '';
  }
  const selRow = top.find(r => r.name === adminLdPobChar) || top[0] || null;
  const metaKey = selRow ? `${selRow.name}::${adminLdPobSnap || 'live'}` : '';
  const cachedBuild = metaKey ? adminLdPobMetaCache.get(metaKey) : null;
  const banditInfo = cachedBuild ? formatBanditLabel(cachedBuild.bandit) : null;
  const paragonLvl = Number(cachedBuild?.paragonLevel ?? selRow?.paragonLevel ?? 0);
  const charLvl = Number(cachedBuild?.level ?? selRow?.level ?? 1);

  const inlinePobBar = !selRow ? '' : `
    <div class="bsu-pob-bar" id="ldInlinePobBar">
      <div class="bsu-pob-bar-top">
        <div>
          <strong style="color:var(--accent);font-size:13.5px">${esc(t.v1425SelectedBar)}: ${esc(selRow.name)}</strong>
          <span class="badge" style="margin-left:6px">${esc(selRow.ascendancyName || selRow.className)} · ${charLvl}${paragonLvl > 0 ? ` (+${paragonLvl})` : ''}</span>
        </div>
        <div class="v14-tools">
          <label style="font-size:12px;color:var(--muted)">${esc(t.v1425SnapLbl)}
            <select id="ldInlinePobSnap" class="input-sm">
              <option value="live" ${adminLdPobSnap === 'live' ? 'selected' : ''}>${esc(t.v1425LiveOpt)}</option>
              ${groups.map(g => `<option value="${esc(g.id)}" ${adminLdPobSnap === g.id ? 'selected' : ''}>${esc(lang === 'en' ? (g.labelEn || g.label || g.id) : (g.label || g.labelEn || g.id))}</option>`).join('')}
            </select>
          </label>
          <button type="button" class="btn-sm primary" id="btnLdInlineCopyPob">${esc(t.v1425CopyBtn)}</button>
        </div>
      </div>
      <div class="bsu-pob-meta-grid">
        <div class="bsu-pob-meta-item">
          <strong>${esc(t.v1425Main)}</strong>
          <div class="bsu-pob-meta-val" id="ldInlineBanditVal">${esc(banditInfo ? banditInfo.text : t.v1425LoadingMeta)}</div>
          ${banditInfo?.assumed ? `<span class="bsu-pob-assumption">${esc(t.v1425LegacyAssumption)}</span>` : ''}
        </div>
        <div class="bsu-pob-meta-item">
          <strong>${esc(t.v1425Second)}</strong>
          <div class="bsu-pob-meta-val" id="ldInlineParagonVal">${esc(t.v1425ParagonSummary(charLvl, paragonLvl))}</div>
        </div>
      </div>
    </div>`;

  const msRows = milestones.map((m, idx) => `
    <tr>
      <td><input type="number" min="1" max="8760" aria-label="${esc(t.ldMsHours)} · ${idx + 1}" data-ld-ms-h="${idx}" value="${esc(m.hours)}"></td>
      <td><input type="text" data-ld-ms-ru="${idx}" value="${esc(m.labelRu || '')}" placeholder="${esc(t.ldMsRu)}"></td>
      <td><input type="text" data-ld-ms-en="${idx}" value="${esc(m.labelEn || '')}" placeholder="${esc(t.ldMsEn)}"></td>
      <td style="text-align:right"><button type="button" class="btn-sm danger" data-ld-ms-del="${idx}">${esc(t.del)}</button></td>
    </tr>
  `).join('');

  const accChips = allAccounts.length === 0
    ? `<span style="font-size:12px;color:var(--muted)">—</span>`
    : allAccounts.map(acc => {
        const isHidden = hiddenSet.has(acc.toLowerCase());
        return `<label class="chk-label" style="padding:4px 8px;border:1px solid ${isHidden ? 'var(--danger)' : 'var(--border)'};border-radius:6px;background:var(--panel2)">
          <input type="checkbox" data-ld-hide-acc="${esc(acc)}" ${isHidden ? 'checked' : ''}>
          <span>${esc(acc)}</span>
        </label>`;
      }).join('');

  const snapRows = groups.length === 0
    ? `<div class="studio-empty-note">${esc(t.ldSnapsEmpty)}</div>`
    : `<table>
        <thead><tr>
          <th>${esc(t.ldThLabel)}</th>
          <th>${esc(t.ldThKind)}</th>
          <th>${esc(t.ldThDate)}</th>
          <th>${esc(t.ldThChars)}</th>
          <th>${esc(t.ldThSize)}</th>
          <th></th>
        </tr></thead>
        <tbody>${groups.map(g => `
          <tr>
            <td><strong>${esc(lang === 'en' ? (g.labelEn || g.label) : (g.label || g.labelEn))}</strong>${g.leagueFilter ? ` <span class="badge">${esc(g.leagueFilter)}</span>` : ''}</td>
            <td><span class="badge ${g.kind === 'auto' ? 'ok' : ''}">${esc(g.kind === 'auto' ? t.ldKindAuto : t.ldKindManual)}</span></td>
            <td style="font-size:12px;color:var(--muted)">${esc((g.capturedUtc || '').replace('T', ' ').slice(0, 19))}</td>
            <td>${g.characterCount || 0}</td>
            <td style="font-size:12px;color:var(--muted)">${formatBytesShort(g.sizeBytes)}</td>
            <td style="text-align:right"><button type="button" class="btn-sm danger" data-ld-snap-del="${esc(g.id)}">${esc(t.del)}</button></td>
          </tr>
        `).join('')}</tbody>
      </table>`;

  const topRows = top.length === 0
    ? `<div class="studio-empty-note">${esc(t.ldTopEmpty)}</div>`
    : `<table>
        <thead><tr>
          <th style="width:48px">#</th>
          <th>${esc(t.thAccount)}</th>
          <th>${lang === 'ru' ? 'Класс' : 'Class'}</th>
          <th>${lang === 'ru' ? 'Уровень' : 'Level'}</th>
          <th>${lang === 'ru' ? 'Основной навык' : 'Main Skill'}</th>
          <th>${lang === 'ru' ? 'Убийства / смерти' : 'Kills / Deaths'}</th>
          <th>${lang === 'ru' ? 'Время' : 'Played'}</th>
          <th>${lang === 'ru' ? 'Снимки' : 'Snapshots'}</th>
          <th></th>
        </tr></thead>
        <tbody>${top.map(r => `
          <tr class="ld-admin-row ${selRow && selRow.name === r.name ? 'bsu-stash-row--selected' : ''}" data-ld-admin-open="${esc(r.name)}">
            <td><strong>#${r.rank}</strong></td>
            <td>
              ${r.isOnline ? `<span class="ld-online-dot" title="${lang === 'ru' ? 'В игре' : 'Online'}"></span>` : ''}
              <strong>${esc(r.name)}</strong>
              <span style="font-size:11.5px;color:var(--muted)">(${esc(r.account)} · ${esc(r.league)})</span>
            </td>
            <td>${esc(r.ascendancyName || r.className)}</td>
            <td><strong>${r.level}</strong>${r.paragonLevel > 0 ? ` <span class="badge ok">+${r.paragonLevel}</span>` : ''}</td>
            <td style="font-size:12px;color:var(--accent2)"><span class="bs-ico-row" style="gap:6px">${r.mainSkill ? bsIco(r.mainSkillIcon, 'gem', 'bs-ico-gem sm') : ''}${esc(r.mainSkill || '—')}</span></td>
            <td style="font-size:12px;color:var(--muted)">${Number(r.totalKills || 0).toLocaleString()} / ${Number(r.deaths || 0).toLocaleString()}</td>
            <td style="font-size:12px;color:var(--muted)">${esc(csFormatPlaytime(r.playtimeSeconds, lang))}</td>
            <td><span class="badge">${r.snapshotCount || 0}</span></td>
            <td style="text-align:right;white-space:nowrap">
              <button type="button" class="btn-sm primary" data-ld-admin-inspect="${esc(r.name)}">${esc(t.ldInspect)}</button>
              <button type="button" class="btn-sm" data-ld-admin-pob="${esc(r.name)}">${esc(t.v1425PobShort)}</button>
              <button type="button" class="btn-sm" data-ld-admin-check="${esc(r.name)}">${esc(t.ldCheckBuild)}</button>
            </td>
          </tr>
        `).join('')}</tbody>
      </table>`;

  const enabledMod = cfg.enabled === false;
  const autoSnapMod = !!cfg.autoSnapshotsEnabled;
  const startMod = !!(cfg.leagueStartUtc);
  const maxManMod = (cfg.maxManualSnapshots || 20) !== 20;
  const modLbl = lang === 'ru' ? 'Изменено' : 'Modified';
  const modPill = on => on ? `<span class="mod-tag">${esc(modLbl)}</span>` : '';

  return `
    <div class="card" style="margin-bottom:12px">
      <div style="display:flex;flex-direction:column;gap:12px">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap">
          <div style="display:flex;flex-direction:column;gap:8px">
            <label class="chk-label"><input type="checkbox" class="bs-toggle" id="ldEnabledToggle" ${cfg.enabled !== false ? 'checked' : ''}><span style="font-weight:600">${esc(t.ldEnabledLbl)} ${modPill(enabledMod)}</span></label>
            <label class="chk-label"><input type="checkbox" class="bs-toggle" id="ldAutoSnapToggle" ${autoSnapMod ? 'checked' : ''}><span>${esc(t.ldAutoSnapLbl)} ${modPill(autoSnapMod)}</span></label>
          </div>
          <div style="display:flex;gap:8px;align-items:center">
            <span class="badge">${st.totalCharacters || 0} ${lang === 'ru' ? 'перс.' : 'characters'}</span>
            <span class="badge ${st.onlineCount > 0 ? 'ok' : ''}">${st.onlineCount || 0} ${lang === 'ru' ? 'в игре' : 'online'}</span>
          </div>
        </div>

        <div class="ld-settings">
          <div class="field ${startMod ? 'is-modified' : ''}">
            <label for="ldLeagueStartInput">${esc(t.ldStartLbl)} ${modPill(startMod)}</label>
            <div class="ld-start-row">
              <input type="datetime-local" id="ldLeagueStartInput" value="${esc(isoToDatetimeLocal(cfg.leagueStartUtc || st.effectiveLeagueStartUtc))}" >
              <button type="button" class="btn-sm" id="btnLdSetNow">${esc(t.ldStartNow)}</button>
            </div>
            <small>${esc(t.ldStartEff((st.effectiveLeagueStartUtc || '').replace('T', ' ').slice(0, 19) + ' UTC'))}</small>
          </div>
          <div class="field ${maxManMod ? 'is-modified' : ''}">
            <label for="ldMaxManualInput">${esc(t.ldMaxManualLbl)} ${modPill(maxManMod)}</label>
            <input type="number" id="ldMaxManualInput" min="1" max="200" value="${esc(cfg.maxManualSnapshots || 20)}">
          </div>
        </div>
      </div>
    </div>

    <div class="card" style="margin-bottom:12px">
      <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.ldTopTitle)}</h3>
      ${inlinePobBar}
      ${topRows}
    </div>

    <div class="card" style="margin-bottom:12px">
      <h3 style="margin:0 0 4px;font-size:15px;color:var(--accent)">${esc(t.ldManualTitle)}</h3>
      <div style="font-size:12px;color:var(--muted);margin-bottom:10px">${esc(t.ldManualSub)}</div>
      <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center">
        <input type="text" id="ldManualLabelInput" style="flex:1;min-width:220px" placeholder="${esc(t.ldManualPh)}">
        <select id="ldManualLeagueSelect" aria-label="${esc(t.ldManualAllLeagues)}">
          <option value="" ${selectedLeague === '' ? 'selected' : ''}>${esc(t.ldManualAllLeagues)}</option>
          ${leagues.map(l => `<option value="${esc(l)}" ${selectedLeague === l ? 'selected' : ''}>${esc(l)}</option>`).join('')}
        </select>
        <button type="button" class="btn primary" id="btnLdSnapNow">${esc(t.ldManualBtn)}</button>
      </div>
    </div>

    <div class="card" style="margin-bottom:12px">
      <h3 style="margin:0 0 10px;font-size:15px;color:var(--accent)">${esc(t.ldSnapsTitle)}</h3>
      ${snapRows}
    </div>

    <div class="grid-2" style="margin-bottom:12px">
      <div class="card">
        <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;gap:8px">
          <h3 style="margin:0;font-size:14.5px;color:var(--accent)">${esc(t.ldMilestonesTitle)}</h3>
          <button type="button" class="btn-sm primary" id="btnLdAddMs">${esc(t.ldAddMs)}</button>
        </div>
        <div style="overflow-x:auto">
          <table class="ld-ms-table">
            <thead><tr><th style="width:72px">${esc(t.ldMsHours)}</th><th>${esc(t.ldMsRu)}</th><th>${esc(t.ldMsEn)}</th><th style="width:74px"></th></tr></thead>
            <tbody>${msRows}</tbody>
          </table>
        </div>
      </div>

      <div class="card">
        <h3 style="margin:0 0 10px;font-size:14.5px;color:var(--accent)">${esc(t.ldHideAccTitle)}</h3>
        <div style="display:flex;gap:6px;flex-wrap:wrap;margin-bottom:10px">${accChips}</div>
        <div style="display:flex;gap:8px">
          <input type="text" id="ldHideAccCustom" style="flex:1" placeholder="${esc(t.ldHideAccPh)}">
          <button type="button" class="btn-sm" id="btnLdHideAccAdd">${esc(t.ldAddAcc)}</button>
        </div>
      </div>
    </div>
  `;
}

function mountV1425BuildExportCard(host, st, t) {
  if (!host) return;
  const top = Array.isArray(st?.topPreview) ? st.topPreview : [];
  const groups = Array.isArray(st?.snapshotGroups) ? st.snapshotGroups : [];

  const card = document.createElement('div');
  card.className = 'v14-card';
  card.id = 'v1425Card';
  card.setAttribute('aria-labelledby', 'v1425Title');

  const hdr = document.createElement('div');
  hdr.className = 'bsu-pob-bar-top';
  hdr.style.marginBottom = '10px';
  const title = document.createElement('h2');
  title.id = 'v1425Title';
  title.tabIndex = -1;
  title.style.margin = '0';
  title.style.fontSize = '15px';
  title.style.color = 'var(--accent)';
  title.textContent = t.v1425Title;
  const moreLbl = document.createElement('span');
  moreLbl.id = 'v1425More';
  moreLbl.className = 'badge';
  moreLbl.textContent = t.v1425More;
  hdr.append(title, moreLbl);
  card.append(hdr);

  const hint = document.createElement('div');
  hint.className = 'field-hint';
  hint.style.marginBottom = '10px';
  hint.textContent = t.v1425MoreHint;
  card.append(hint);

  const tools = document.createElement('div');
  tools.className = 'v14-tools';
  tools.style.marginBottom = '12px';

  const metaGrid = document.createElement('div');
  metaGrid.className = 'bsu-pob-meta-grid';

  const banditBox = document.createElement('div');
  banditBox.className = 'bsu-pob-meta-item';
  const banditTitle = document.createElement('strong');
  banditTitle.id = 'v1425Main';
  banditTitle.textContent = t.v1425Main;
  const banditVal = document.createElement('div');
  banditVal.id = 'v1425BanditVal';
  banditVal.className = 'bsu-pob-meta-val';
  const banditAssumption = document.createElement('span');
  banditAssumption.id = 'v1425BanditAssumption';
  banditAssumption.className = 'bsu-pob-assumption';
  banditAssumption.hidden = true;
  banditAssumption.textContent = t.v1425LegacyAssumption;
  const banditDesc = document.createElement('div');
  banditDesc.className = 'field-hint';
  banditDesc.textContent = t.v1425MainDesc;
  banditBox.append(banditTitle, banditVal, banditAssumption, banditDesc);

  const paragonBox = document.createElement('div');
  paragonBox.className = 'bsu-pob-meta-item';
  const paragonTitle = document.createElement('strong');
  paragonTitle.id = 'v1425Second';
  paragonTitle.textContent = t.v1425Second;
  const paragonVal = document.createElement('div');
  paragonVal.id = 'v1425ParagonVal';
  paragonVal.className = 'bsu-pob-meta-val';
  const paragonDesc = document.createElement('div');
  paragonDesc.className = 'field-hint';
  paragonDesc.textContent = t.v1425SecondDesc;
  paragonBox.append(paragonTitle, paragonVal, paragonDesc);

  metaGrid.append(banditBox, paragonBox);

  const updateMetaPreview = (charName, snapId) => {
    const row = top.find(x => x.name === charName) || top[0] || null;
    if (!row) {
      banditVal.textContent = '—';
      banditAssumption.hidden = true;
      paragonVal.textContent = '—';
      return;
    }
    const key = `${row.name}::${snapId || 'live'}`;
    const applyBuild = b => {
      const bi = formatBanditLabel(b?.bandit);
      banditVal.textContent = b ? bi.text : t.v1425BanditUnknown;
      banditAssumption.hidden = !b || !bi.assumed;
      const lvl = Number(b?.level ?? row.level ?? 1);
      const pg = Number(b?.paragonLevel ?? row.paragonLevel ?? 0);
      paragonVal.textContent = t.v1425ParagonSummary(lvl, pg);
    };
    paragonVal.textContent = t.v1425ParagonSummary(row.level || 1, row.paragonLevel || 0);
    if (adminLdPobMetaCache.has(key)) {
      applyBuild(adminLdPobMetaCache.get(key));
    } else if (typeof apiRequest === 'function') {
      banditVal.textContent = t.v1425LoadingMeta;
      banditAssumption.hidden = true;
      fetchAdminPobMeta(row.name, snapId || 'live', b => {
        if (banditVal.isConnected) applyBuild(b);
      });
    } else {
      banditVal.textContent = t.v1425BanditUnknown;
      banditAssumption.hidden = false;
    }
  };

  if (top.length === 0) {
    const empty = document.createElement('span');
    empty.className = 'field-hint';
    empty.textContent = t.v1425NoChars;
    tools.append(empty);
    updateMetaPreview('', 'live');
  } else {
    const charLbl = document.createElement('label');
    charLbl.textContent = t.v1425CharLbl + ' ';
    const charSel = document.createElement('select');
    charSel.id = 'v1425CharSelect';
    charSel.className = 'input-sm';
    for (const r of top) {
      const opt = document.createElement('option');
      opt.value = r.name || '';
      const lvlStr = r.paragonLevel > 0 ? `100 (+${r.paragonLevel})` : String(r.level || 1);
      opt.textContent = `${r.name} · ${r.ascendancyName || r.className} · ${lvlStr}`;
      if (adminLdPobChar && r.name === adminLdPobChar) opt.selected = true;
      charSel.append(opt);
    }
    charLbl.append(charSel);

    const snapLbl = document.createElement('label');
    snapLbl.textContent = t.v1425SnapLbl + ' ';
    const snapSel = document.createElement('select');
    snapSel.id = 'v1425SnapSelect';
    snapSel.className = 'input-sm';
    const liveOpt = document.createElement('option');
    liveOpt.value = 'live';
    liveOpt.textContent = t.v1425LiveOpt;
    snapSel.append(liveOpt);
    for (const g of groups) {
      const opt = document.createElement('option');
      opt.value = g.id || '';
      opt.textContent = lang === 'en' ? (g.labelEn || g.label || g.id) : (g.label || g.labelEn || g.id);
      if (adminLdPobSnap && g.id === adminLdPobSnap) opt.selected = true;
      snapSel.append(opt);
    }
    snapLbl.append(snapSel);

    const copyBtn = document.createElement('button');
    copyBtn.type = 'button';
    copyBtn.className = 'btn-sm primary';
    copyBtn.id = 'v1425CopyBtn';
    copyBtn.textContent = t.v1425CopyBtn;
    copyBtn.onclick = () => copyAdminCharacterPob(charSel.value, snapSel.value || 'live');

    charSel.onchange = () => {
      adminLdPobChar = charSel.value;
      updateMetaPreview(charSel.value, snapSel.value || 'live');
    };
    snapSel.onchange = () => {
      adminLdPobSnap = snapSel.value || 'live';
      updateMetaPreview(charSel.value, snapSel.value || 'live');
    };

    tools.append(charLbl, snapLbl, copyBtn);
    updateMetaPreview(charSel.value, snapSel.value || 'live');
  }

  card.append(tools, metaGrid);
  host.replaceChildren(card);
}

const ladderSections = new Set();
function bindLadderSubtabEvents() {
  if (!ladderState) return;
  const cfg = ladderState.config;
  const t = chT();

  if (window.bsUI) {
    const extra = (selector, names) => {
      const el = document.querySelector(selector);
      if (!el) return;
      const details = window.bsUI.disclosure(names[lang === 'ru' ? 0 : 1], [], 'bsu-options');
      el.replaceWith(details);
      details.append(el);
      details.open = ladderSections.has(selector);
      details.addEventListener('toggle', () => {
        if (details.open) ladderSections.add(selector);
        else ladderSections.delete(selector);
      });
    };
    extra('#panelChallenges .ld-settings', ['Период и лимит снимков', 'Period and snapshot limit']);
    extra('#ldInlinePobBar .bsu-pob-meta-grid', ['Параметры билда', 'Build parameters']);
    for (const table of document.querySelectorAll('#chContent .card > table:not(.ld-ms-table)')) {
      const headers = table.tHead?.rows[0]?.cells;
      if (!headers || !table.tBodies[0]) continue;
      table.classList.add('ad-records');
      for (const row of table.tBodies[0].rows) {
        for (const cell of row.cells) {
          const title = headers[cell.cellIndex]?.textContent.trim();
          if (title && title !== '#') cell.dataset.caption = title;
        }
      }
    }
    const top = new Map((ladderState.topPreview || []).map(c => [c.name, c]));
    document.querySelectorAll('.ld-admin-row[data-ld-admin-open]').forEach(row => {
      const c = top.get(row.dataset.ldAdminOpen);
      if (c) row.cells[2]?.prepend(window.bsSprites.frame(window.bsSprites.classArt(c), { kind: 'class', size: 24 }));
    });
  }
  const labelInput = $('ldManualLabelInput');
  const leagueInput = $('ldManualLeagueSelect');
  const accountInput = $('ldHideAccCustom');
  labelInput.value = ladderForm.label;
  leagueInput.value = ladderForm.league;
  accountInput.value = ladderForm.account;
  labelInput.oninput = () => ladderForm.label = labelInput.value;
  leagueInput.onchange = () => {
    ladderForm.league = leagueInput.value;
    if (typeof bsStorage !== 'undefined') bsStorage.set(ADMIN_LADDER_LEAGUE_KEY, ladderForm.league);
  };
  accountInput.oninput = () => ladderForm.account = accountInput.value;
  if (snapshotBusy) {
    $('btnLdSnapNow').disabled = true;
    $('btnLdSnapNow').textContent = t.ldManualCapturing;
  }
  if ($('ldEnabledToggle')) $('ldEnabledToggle').onchange = e => { cfg.enabled = e.target.checked; ladderDirty = true; renderChallenges(); };
  if ($('ldAutoSnapToggle')) $('ldAutoSnapToggle').onchange = e => { cfg.autoSnapshotsEnabled = e.target.checked; ladderDirty = true; };
  $('ldMaxManualInput').oninput = e => {
    if (!validNumbers([e.target], false)) return;
    cfg.maxManualSnapshots = e.target.valueAsNumber;
    ladderDirty = true;
  };
  if ($('ldLeagueStartInput')) $('ldLeagueStartInput').onchange = e => {
    const val = e.target.value;
    const d = new Date(val + 'Z');
    if (val && !Number.isFinite(d.getTime())) return;
    cfg.leagueStartUtc = val ? d.toISOString() : '';
    ladderDirty = true;
  };
  if ($('btnLdSetNow')) $('btnLdSetNow').onclick = () => {
    cfg.leagueStartUtc = new Date().toISOString();
    ladderDirty = true;
    renderChallenges();
  };

  if ($('btnLdAddMs')) $('btnLdAddMs').onclick = () => {
    cfg.snapshotMilestonesHours = cfg.snapshotMilestonesHours || [];
    const hours = new Set(cfg.snapshotMilestonesHours.map(m => m.hours));
    const ids = new Set(cfg.snapshotMilestonesHours.map(m => m.id));
    let nextH = Math.max(0, ...hours) + 24;
    if (nextH > 8760) nextH = 24;
    while (nextH <= 8760 && (hours.has(nextH) || ids.has('h_' + nextH))) nextH += 24;
    if (nextH > 8760) return toast(lang === 'ru' ? 'Все суточные точки заняты.' : 'All daily milestones are in use.');
    cfg.snapshotMilestonesHours.push({ id: `h_${nextH}`, hours: nextH, labelRu: `День ${Math.round(nextH / 24)}`, labelEn: `Day ${Math.round(nextH / 24)}` });
    ladderDirty = true;
    renderChallenges();
  };

  document.querySelectorAll('[data-ld-ms-h]').forEach(inp => inp.oninput = () => {
    const idx = Number(inp.dataset.ldMsH);
    if (cfg.snapshotMilestonesHours[idx]) {
      if (!validNumbers([inp], false)) return;
      cfg.snapshotMilestonesHours[idx].hours = inp.valueAsNumber;
      ladderDirty = true;
    }
  });
  document.querySelectorAll('[data-ld-ms-ru]').forEach(inp => inp.oninput = () => {
    const idx = Number(inp.dataset.ldMsRu);
    if (cfg.snapshotMilestonesHours[idx]) {
      cfg.snapshotMilestonesHours[idx].labelRu = inp.value;
      ladderDirty = true;
    }
  });
  document.querySelectorAll('[data-ld-ms-en]').forEach(inp => inp.oninput = () => {
    const idx = Number(inp.dataset.ldMsEn);
    if (cfg.snapshotMilestonesHours[idx]) {
      cfg.snapshotMilestonesHours[idx].labelEn = inp.value;
      ladderDirty = true;
    }
  });
  document.querySelectorAll('[data-ld-ms-del]').forEach(btn => btn.onclick = () => {
    cfg.snapshotMilestonesHours.splice(Number(btn.dataset.ldMsDel), 1);
    ladderDirty = true;
    renderChallenges();
  });

  document.querySelectorAll('[data-ld-hide-acc]').forEach(chk => chk.onchange = () => {
    const acc = chk.dataset.ldHideAcc;
    cfg.hideAccounts = (cfg.hideAccounts || []).filter(a => a.toLowerCase() !== acc.toLowerCase());
    if (chk.checked) cfg.hideAccounts.push(acc);
    ladderDirty = true;
    renderChallenges();
  });

  if ($('btnLdHideAccAdd')) $('btnLdHideAccAdd').onclick = () => {
    const val = ($('ldHideAccCustom')?.value || '').trim();
    if (!val) return;
    cfg.hideAccounts = cfg.hideAccounts || [];
    if (!cfg.hideAccounts.some(a => a.toLowerCase() === val.toLowerCase())) {
      cfg.hideAccounts.push(val);
      ladderForm.account = '';
      ladderDirty = true;
      renderChallenges();
    }
  };

  if ($('btnLdSnapNow')) $('btnLdSnapNow').onclick = async () => {
    if (snapshotBusy) return;
    const btn = $('btnLdSnapNow');
    const label = ($('ldManualLabelInput')?.value || '').trim();
    const league = ($('ldManualLeagueSelect')?.value || '').trim();
    snapshotBusy = true;
    btn.disabled = true;
    btn.textContent = t.ldManualCapturing;
    try {
      const res = await apiRequest('/api/ladder/snapshot-now', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ label, league }),
      });
      if (!res.ok) return;
      const data = res.data;
      globalThis.bsAdmin?.rememberConfig(data.state);
      if (ladderDirty || cfg !== ladderState.config) data.state.config = ladderState.config;
      if (ladderForm.label.trim() === label) ladderForm.label = '';
      ladderState = data.state;
      renderChallenges();
      toast(chT().ldManualDone(data.savedCount || 0));
    } finally {
      snapshotBusy = false;
      if ($('btnLdSnapNow')) {
        $('btnLdSnapNow').disabled = false;
        $('btnLdSnapNow').textContent = chT().ldManualBtn;
      }
    }
  };

  document.querySelectorAll('[data-ld-snap-del]').forEach(btn => btn.onclick = async () => {
    if (!(await bsConfirm(t.ldConfirmDelSnap))) return;
    const id = btn.dataset.ldSnapDel;
    const res = await apiRequest('/api/ladder/snapshot/delete', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ id }),
    });
    if (!res.ok) return;
    const data = res.data;
    globalThis.bsAdmin?.rememberConfig(data.state);
    if (ladderDirty) data.state.config = ladderState.config;
    ladderState = data.state;
    renderChallenges();
    toast(t.ldToastDel);
  });

  document.querySelectorAll('[data-ld-admin-open]').forEach(row => {
    row.onclick = e => {
      if (e.target.closest('button')) return;
      openAdminLadderInspector(row.dataset.ldAdminOpen, 'live', true);
    };
  });

  document.querySelectorAll('[data-ld-admin-inspect]').forEach(btn => {
    btn.onclick = e => {
      e.stopPropagation();
      openAdminLadderInspector(btn.dataset.ldAdminInspect, 'live', true);
    };
  });

  document.querySelectorAll('[data-ld-admin-pob]').forEach(btn => {
    btn.onclick = e => {
      e.stopPropagation();
      adminLdPobChar = btn.dataset.ldAdminPob;
      renderChallenges();
      const bar = $('ldInlinePobBar');
      if (bar && typeof bar.scrollIntoView === 'function') bar.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    };
  });

  if ($('ldInlinePobSnap')) {
    $('ldInlinePobSnap').onchange = e => {
      adminLdPobSnap = e.target.value || 'live';
      renderChallenges();
    };
  }
  if ($('btnLdInlineCopyPob')) {
    $('btnLdInlineCopyPob').onclick = () => {
      if (adminLdPobChar) copyAdminCharacterPob(adminLdPobChar, adminLdPobSnap || 'live');
    };
  }
  if (adminLdPobChar && !adminLdPobMetaCache.has(`${adminLdPobChar}::${adminLdPobSnap || 'live'}`)) {
    fetchAdminPobMeta(adminLdPobChar, adminLdPobSnap || 'live', () => {
      if (chSubTab === 'ladder' && $('ldInlinePobBar')) renderChallenges();
    });
  }

  document.querySelectorAll('[data-ld-admin-check]').forEach(btn => {
    btn.onclick = () => {
      if (typeof corePanel?.queueCharacterCheck === 'function') {
        corePanel.queueCharacterCheck(btn.dataset.ldAdminCheck, 'live');
        if (typeof switchTab === 'function') switchTab('core');
      }
    };
  });
}

// Keep the ladder, its current edits and the opener mounted while browsing a build.
function closeAdminLadderInspector(restore = true) {
  if (!adminLdChar) return;
  ++adminLdRequest;
  const name = adminLdChar;
  adminLdChar = adminLdData = null;
  adminLdLoading = false;
  const dialog = $('adminLdModalBackdrop');
  dialog?.close();
  dialog?.remove();
  if (restore) {
    const opener = [...document.querySelectorAll('[data-ld-admin-inspect]')]
      .find(button => button.dataset.ldAdminInspect === name);
    (opener || $('chSubBtnLadder'))?.focus({ preventScroll: true });
  }
}

function drawAdminLadderInspector(focusSelector, preserve = false) {
  if (!adminLdChar || chSubTab !== 'ladder') return;
  const previous = $('adminLdModalBackdrop');
  const scroll = previous?.querySelector('.ld-char-modal-body')?.scrollTop || 0;
  const panelScroll = previous?.querySelector('.ld-char-modal')?.scrollTop || 0;
  const listOpen = previous?.querySelector('.pd-list')?.open;
  const next = renderAdminLadderModal();
  const dialog = previous || next;
  if (previous) {
    previous.replaceChildren(...next.childNodes);
  } else {
    $('adminLdModalHost').append(dialog);
    dialog.oncancel = e => { e.preventDefault(); closeAdminLadderInspector(); };
    dialog.onclick = e => { if (e.target === dialog) closeAdminLadderInspector(); };
    dialog.showModal();
  }
  $('btnAdminLdClose').onclick = () => closeAdminLadderInspector();
  const check = $('btnAdminLdCheckBuild');
  if (check) check.onclick = () => {
    const name = adminLdChar;
    closeAdminLadderInspector(false);
    if (name && typeof corePanel?.queueCharacterCheck === 'function') {
      corePanel.queueCharacterCheck(name, adminLdSnap);
      switchTab('core');
    }
  };
  const pob = $('btnAdminLdCopyPob');
  if (pob) pob.onclick = () => copyAdminCharacterPob(adminLdChar, adminLdSnap);
  const tabs = [...dialog.querySelectorAll('[data-ld-mtab]')];
  for (const button of tabs) {
    button.onclick = () => {
      adminLdModalTab = button.dataset.ldMtab;
      drawAdminLadderInspector('[data-ld-mtab].active');
    };
    button.onkeydown = e => {
      if (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') return;
      e.preventDefault();
      tabs.find(tab => tab !== button)?.click();
    };
  }
  for (const button of dialog.querySelectorAll('[data-ld-snap]')) {
    button.onclick = () => openAdminLadderInspector(adminLdChar, button.dataset.ldSnap, false);
  }
  for (const item of dialog.querySelectorAll('[data-ld-item-idx]')) {
    item.onclick = () => {
      adminLdSelectedItem = Number(item.dataset.ldItemIdx);
      drawAdminLadderInspector(item.classList.contains('pd-slot') ? '.pd-slot.selected' : '.ld-item-card.selected', true);
    };
  }
  const zeros = dialog.querySelector('[data-cs-zeros]');
  if (zeros) zeros.onclick = () => {
    chStatsHideZeros = !chStatsHideZeros;
    drawAdminLadderInspector('[data-cs-zeros]', true);
  };
  if (preserve) {
    const list = dialog.querySelector('.pd-list');
    if (list) list.open = !!listOpen;
    dialog.querySelector('.ld-char-modal-body').scrollTop = scroll;
    dialog.querySelector('.ld-char-modal').scrollTop = panelScroll;
  }
  const focus = focusSelector && dialog.querySelector(focusSelector);
  (focus || $('btnAdminLdClose')).focus({ preventScroll: true });
}
