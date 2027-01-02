// ===== TAB 11: UNIFIED LEAGUE MECHANICS HUB =====
let leaguesLoaded = false;
let leaguesData = null; // { config, groups, params, activeCount, activeGroupsCount, wombgiftCatalog }
let leaguesSaved = null; // normalized last saved snapshot
let leaguesDraft = null; // editable copy of config: { enabled, applyToNonAtlasMaps, values: {}, customMapStats: [], wombgifts }
let leaguesActiveSub = 'all'; // 'all' | 'maps_core' | 'leagues' | 'endgame' | 'changed' | 'custom'
let leaguesActiveCard = null; // groupId when focused card (Mode B) is open, or null for overview (Mode A)
let leaguesActiveInner = null; // active inner tab id inside Mode B
let leaguesPendingFocus = null; // optional selector to scroll/highlight after render
let leaguesFilterText = '';
let deepwaterSearchQuery = '';
let leaguesRenderSeq = 0;
let leaguesSyncWired = false;
let leaguesDetailStale = false;
const leaguesStatSearchRequests = latestRequest();
let leaguesStatSearchResults = [];

const LEAGUES_I18N = {
  ru: {
    pageTitle: 'Лиговые механики',
    pageSub: 'Единый хаб лиг: откройте нужную карточку для настройки встреч на картах, погружений, крафта, деревьев и сложности монстров.',
    btnSave: 'Сохранить настройки',
    btnReset: 'Вернуть исходные настройки',
    server: 'Сервер',
    character: 'Карта (перс.)',
    settlers: 'Settlers',
    removeStat: 'Убрать свойство',
    nonZero: 'Укажите ненулевое значение для нового свойства.',
    masterLabel: 'Включить правки лиговых механик',
    masterOffHint: 'Сейчас действуют стандартные правила лиг.',
    masterOnHint: 'После сохранения правки карт действуют при их открытии.',
    nonAtlasLabel: 'Включить карты вне Атласа',
    nonAtlasHint: 'Применять к ним те же свойства, что и к картам Атласа.',
    quickLabel: 'Шаблоны для черновика',
    qCoop: 'Совместная игра ×1,5',
    qAbundance: 'Обилие механик на картах',
    qClearAll: 'Обнулить все поля',
    subAll: 'Все',
    subMapsCore: 'Базовые',
    subLeagues: 'Лиги',
    subEndgame: 'Эндгейм',
    subChanged: 'Изменённые',
    subCustom: 'Свойства карт',
    filterPh: 'Поиск по лиге, скрытому параметру, сере, бутылкам, дереву…',
    hubStats: (shown, total) => `${shown} / ${total}`,
    activeBadge: n => `Правок: ${n}`,
    vanillaBadge: 'Базовые',
    defaultLbl: 'База',
    vanillaBase: 'По умолч.',
    resetParam: 'Сбросить',
    customTitle: 'Дополнительные свойства карт',
    customSub: 'Найдите свойство, укажите значение и добавьте его в список. Эффект зависит от механик конкретной карты. Ноль исключает свойство при сохранении.',
    customSearchPh: 'Имя или ID свойства, например harvest или 16357',
    customValPh: 'Значение',
    customNotePh: 'Заметка (необязательно)',
    customAdd: '+ Добавить свойство',
    customEmpty: 'Дополнительные свойства не выбраны.',
    customNoMatch: 'Совпадений не найдено.',
    thStat: 'Свойство и ID',
    thVal: 'Значение',
    thNote: 'Заметка',
    toastSaved: 'Настройки лиговых механик сохранены и применены!',
    toastReset: 'Восстановлены исходные настройки лиг.',
    toastQuick: name => `Заготовка «${name}» загружена в форму. Нажмите «Сохранить настройки» для применения.`,
    toastAdded: 'Свойство добавлено в список (не забудьте сохранить).',
    toastDup: 'Это свойство уже есть в списке — обновите его значение ниже.',
    confirmReset: 'Вернуть исходные настройки лиг и отключить их изменение?',
    wombTitle: 'Соотношение и множители Wombgifts',
    wombColType: 'Вид',
    wombColBase: 'База',
    wombColWeight: 'Вес',
    wombColShare: 'Доля',
    wombColMult: 'Множитель',
    wombIgnoreLvl: "Игнорировать уровень зоны при замене и дополнительных бросках",
    wombReset: 'Сбросить Wombgifts',
    wombOff: 'выкл',
    wombHint: "Сначала ядро проверяет исходную базу и уровень. Переключатель расширяет только пул замен и дополнительных бросков. Веса меняются с учётом Атласа и персонажа. Входящий Ancient сохраняется, включая гарантированный. До 10 предметов на исходник.",
    wombAllZero: "При нулевых весах повторный выбор ничего не даёт. Защищённый Ancient сохраняется.",
    dwSearchPh: 'Поиск по 51 параметру Глубоководья (сера, бутылки, дно, сложность)…',
    dwNoMatches: 'В этой области совпадений не найдено.',
    dwAreaEdits: (label, edits, matches) => matches !== null ? `${label}: ${edits} · совп. ${matches}` : `${label}: ${edits}`,
  },
  en: {
    pageTitle: 'League Mechanics',
    pageSub: 'Unified league hub: open any league card to configure map encounters, dives, crafting, trees, and monster difficulty.',
    btnSave: 'Save Settings',
    btnReset: 'Restore defaults',
    server: 'Server',
    character: 'Map (char)',
    settlers: 'Settlers',
    removeStat: 'Remove stat',
    nonZero: 'Enter a non-zero value for the new stat.',
    masterLabel: 'Enable League Mechanics Overrides',
    masterOffHint: 'Standard league rules are in effect.',
    masterOnHint: 'After saving, map changes apply to newly opened maps.',
    nonAtlasLabel: 'Include non-Atlas maps',
    nonAtlasHint: 'Apply the same map modifiers outside the Atlas.',
    quickLabel: 'Draft templates',
    qCoop: 'Co-op ×1.5',
    qAbundance: 'Abundant Map Mechanics',
    qClearAll: 'Clear All Fields',
    subAll: 'All',
    subMapsCore: 'Core',
    subLeagues: 'Leagues',
    subEndgame: 'Endgame',
    subChanged: 'Modified',
    subCustom: 'Custom Map Stats',
    filterPh: 'Search leagues, hidden params, sulphur, bottles, tree…',
    hubStats: (shown, total) => `${shown} / ${total}`,
    activeBadge: n => `Edits: ${n}`,
    vanillaBadge: 'Default',
    defaultLbl: 'Base',
    vanillaBase: 'Default',
    resetParam: 'Reset',
    customTitle: 'Additional map stats',
    customSub: 'Choose a stat and add its value to the list. Effects depend on the mechanics present in each map. Saving a zero value removes that stat.',
    customSearchPh: 'Stat name or ID, e.g. harvest or 16357',
    customValPh: 'Value',
    customNotePh: 'Comment (optional)',
    customAdd: '+ Add Stat',
    customEmpty: 'No custom map stats selected.',
    customNoMatch: 'No matching stats found.',
    thStat: 'Stat and ID',
    thVal: 'Value',
    thNote: 'Comment',
    toastSaved: 'League mechanics settings saved and applied!',
    toastReset: 'Default league settings restored.',
    toastQuick: name => `Template "${name}" loaded into the form. Click "Save Settings" to apply.`,
    toastAdded: 'Stat added to the list (remember to save).',
    toastDup: 'This stat is already in the list — edit its value below.',
    confirmReset: 'Restore default league settings and disable overrides?',
    wombTitle: 'Wombgift Weights & Multipliers',
    wombColType: 'Type',
    wombColBase: 'Base',
    wombColWeight: 'Weight',
    wombColShare: 'Share',
    wombColMult: 'Multiplier',
    wombIgnoreLvl: "Ignore area level for replacements and extra rolls",
    wombReset: 'Reset Wombgifts',
    wombOff: 'off',
    wombHint: "The core checks the original base and level first. The switch expands only the pool for rerolls and extras. Weights include Atlas and character bonuses. Incoming Ancient drops are protected by default, including guarantees. Up to 10 items per source.",
    wombAllZero: "Zero weights suppress rerolls. Protected Ancient drops remain.",
    dwSearchPh: 'Search all 51 Deepwater settings (sulphur, bottles, seabed, difficulty)…',
    dwNoMatches: 'No matching settings in this area.',
    dwAreaEdits: (label, edits, matches) => matches !== null ? `${label}: ${edits} · ${matches} hit` : `${label}: ${edits}`,
  }
};

function LT() { return LEAGUES_I18N[lang] || LEAGUES_I18N.ru; }
function LHT() { return (typeof LEAGUES_HUB_I18N !== 'undefined' && LEAGUES_HUB_I18N[lang]) || (typeof LEAGUES_HUB_I18N !== 'undefined' ? LEAGUES_HUB_I18N.ru : {}); }

const lgSvg = body => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;
const LG_GROUP_SVG = {
  global_maps: lgSvg('<circle cx="12" cy="12" r="9"/><polygon points="12 6 14 10 18 12 14 14 12 18 10 14 6 12 10 10"/>'),
  strongbox: lgSvg('<rect x="3" y="8" width="18" height="12" rx="2"/><path d="M3 12h18M7 8V6a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v2"/><circle cx="12" cy="14" r="1.5"/>'),
  shrine: lgSvg('<path d="M7 20h10M9 20v-7l3-9 3 9v7"/><path d="M9 13h6"/>'),
  anarchy: lgSvg('<path d="M14.5 4.5l5 5L8 21H3v-5z"/><path d="M5.5 4.5l5 5M14 14l5 5"/>'),
  torment: lgSvg('<path d="M12 3c3 3.5 5 6 5 9.5a5 5 0 1 1-10 0C7 9 9 6.5 12 3z"/><circle cx="12" cy="13" r="1.5"/>'),
  vaal_side: lgSvg('<path d="M12 3v18M5 8l7-5 7 5M5 16l7 5 7-5"/><circle cx="12" cy="12" r="2.5"/>'),
  atlas_endgame: lgSvg('<polygon points="3 6 9 3 15 6 21 3 21 18 15 21 9 18 3 21"/><line x1="9" y1="3" x2="9" y2="18"/><line x1="15" y1="6" x2="15" y2="21"/>'),
  harvest: lgSvg('<path d="M12 20V10"/><path d="M12 14c-4 0-6-3-6-6 3 0 6 2 6 6z"/><path d="M12 11c4 0 6-3 6-6-3 0-6 2-6 6z"/>'),
  breach: lgSvg('<path d="M12 3v4M12 17v4M4.5 7.5l3.5 2M16 14.5l3.5 2M19.5 7.5l-3.5 2M8 14.5l-3.5 2"/><circle cx="12" cy="12" r="4"/>'),
  expedition: lgSvg('<circle cx="12" cy="13" r="6"/><path d="M12 7V4M12 4l2.5-1.5M7 10l-2-2M17 10l-2-2"/>'),
  legion: lgSvg('<path d="M12 3l2.5 5H19l-3.5 3.5L17 17l-5-3-5 3 1.5-5.5L5 8h4.5z"/>'),
  blight: lgSvg('<path d="M12 4v16M7 9c0-2.5 2.2-4.5 5-4.5s5 2 5 4.5M6 15h12M8 19h8"/>'),
  abyss: lgSvg('<path d="M3 10l5 3-3 5 7-2 5 4 2-6 2-3-5-1-3-6-4 5z"/>'),
  delirium: lgSvg('<path d="M4 12c2.5-4 5.5-6 8-6s5.5 2 8 6c-2.5 4-5.5 6-8 6s-5.5-2-8-6z"/><circle cx="12" cy="12" r="2.5"/>'),
  ritual: lgSvg('<circle cx="12" cy="12" r="8"/><polygon points="12 6 17.2 15 6.8 15"/><circle cx="12" cy="12" r="1.5"/>'),
  essence: lgSvg('<polygon points="12 2 18 9 15 21 9 21 6 9"/><path d="M12 2v19M6 9h12"/>'),
  beyond: lgSvg('<circle cx="12" cy="12" r="8"/><path d="M8.5 8.5c2-1.5 5-1.5 7 0M8.5 15.5c2 1.5 5 1.5 7 0M12 4v16"/>'),
  betrayal: lgSvg('<path d="M12 3l7 4v5c0 4.5-3 7.5-7 9-4-1.5-7-4.5-7-9V7z"/><path d="M9.5 11.5h5M12 9v5"/>'),
  incursion: lgSvg('<polygon points="12 3 20 19 4 19"/><polygon points="12 9 16 17 8 17"/>'),
  bestiary: lgSvg('<path d="M6 15c0-3 2.5-5 6-5s6 2 6 5-2.5 5-6 5-6-2-6-5z"/><circle cx="7" cy="8" r="1.5"/><circle cx="11" cy="6.5" r="1.5"/><circle cx="15" cy="7.5" r="1.5"/><circle cx="18" cy="10" r="1.5"/>'),
  ultimatum: lgSvg('<circle cx="12" cy="12" r="8"/><path d="M9 9l6 6M15 9l-6 6"/>'),
  harbinger: lgSvg('<circle cx="12" cy="7" r="3"/><path d="M6 20c0-3.3 2.7-6 6-6s6 2.7 6 6"/><path d="M4 12h3M17 12h3"/>'),
  heist: lgSvg('<path d="M12 15v2"/><rect x="5" y="10" width="14" height="10" rx="2"/><path d="M8 10V7a4 4 0 0 1 8 0v3"/>'),
  wildwood: lgSvg('<path d="M12 22v-6m-7 1 4-6H6l6-9 6 9h-3l4 6Z"/><circle cx="4" cy="6" r="1"/><circle cx="20" cy="4" r="1"/>'),
  faridun: lgSvg('<path d="M5 3h14M5 21h14M7 3v4l10 10v4M17 3v4L7 17v4M8 18h8"/>'),
  deepwater: lgSvg('<path d="M3 10c2-2 4-2 6 0s4 2 6 0 4-2 6 0"/><path d="M3 15c2-2 4-2 6 0s4 2 6 0 4-2 6 0"/><circle cx="12" cy="5.5" r="1.5"/>'),
  mercenary: lgSvg('<path d="M12 3l6 4.5v5c0 4.5-2.6 7.5-6 8.5-3.4-1-6-4-6-8.5v-5z"/><path d="M9 12l2 2 4-4"/>'),
  allflame_embers: lgSvg('<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/><path d="M18.5 3.5v3M17 5h3"/>'),
  delve: lgSvg('<path d="M4 19l4-10 4 5 4-8 4 13z"/><circle cx="12" cy="6" r="1.5"/>'),
  settlers: lgSvg('<path d="M3 18h18M5 18v-6l4-3 4 3v6M13 18v-8l3-2 3 2v8"/>'),
  synthesis: lgSvg('<polygon points="12 2 20 7 20 17 12 22 4 17 4 7"/><circle cx="12" cy="12" r="3"/><path d="M12 2v7M20 7l-5.4 3.2M4 7l5.4 3.2"/>'),
  labyrinth: lgSvg('<rect x="3" y="3" width="18" height="18" rx="2"/><path d="M3 9h12v6H9v-3h3M15 3v3M9 21v-3"/>'),
  cadiro: lgSvg('<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="4"/><path d="M12 4v4M12 16v4M4 12h4M16 12h4"/>'),
  valdo: lgSvg('<rect x="4" y="6" width="16" height="13" rx="2"/><path d="M4 11h16M12 6v13M8.5 6C8.5 4.3 10 3.5 12 6c2-2.5 3.5-1.7 3.5 0"/>'),
  sanctum: lgSvg('<path d="M12 3l7 5v11H5V8l7-5z"/><path d="M9 19v-6a3 3 0 0 1 6 0v6"/>'),
  tempest: lgSvg('<path d="M13 2L4 14h7l-1 8 9-12h-7l1-8z"/>')
};
function leagueGroupIcon(id) { return LG_GROUP_SVG[id] || LG_GROUP_SVG.global_maps; }
function getAllHubGroups() {
  const base = leaguesData?.groups || [];
  const virtual = typeof leaguesHubMirrors !== 'undefined' && typeof leaguesHubMirrors.getVirtualGroups === 'function'
    ? leaguesHubMirrors.getVirtualGroups()
    : [];
  const seen = new Set(base.map(g => g.id));
  return [...base, ...virtual.filter(g => !seen.has(g.id))];
}

const DEFAULT_WOMBGIFT_CATALOG = [
  { key: 'EquipmentFruit', baseItemId: 'Metadata/Items/Chayula/EquipmentFruit', nameRu: 'Provisioning Wombgift', nameEn: 'Provisioning Wombgift', vanillaWeight: 44, dropLevel: 1 },
  { key: 'CurrencyFruit', baseItemId: 'Metadata/Items/Chayula/CurrencyFruit', nameRu: 'Lavish Wombgift', nameEn: 'Lavish Wombgift', vanillaWeight: 24, dropLevel: 13 },
  { key: 'UniqueItemFruit', baseItemId: 'Metadata/Items/Chayula/UniqueItemFruit', nameRu: 'Ancient Wombgift', nameEn: 'Ancient Wombgift', vanillaWeight: 19, dropLevel: 21 },
  { key: 'MiscFruit', baseItemId: 'Metadata/Items/Chayula/MiscFruit', nameRu: 'Mysterious Wombgift', nameEn: 'Mysterious Wombgift', vanillaWeight: 13, dropLevel: 68 }
];

const DW_CHART_KEYS = new Set(['dw_chart_magic', 'dw_chart_rare', 'dw_chart_unidentified']);
const DW_SULPHUR_VEINS = [
  { key: 'dw_sulphur_share_small', yield: 50, base: 40 },
  { key: 'dw_sulphur_share_base', yield: 100, base: 35 },
  { key: 'dw_sulphur_share_large', yield: 150, base: 20 },
  { key: 'dw_sulphur_share_huge', yield: 200, base: 5 }
];
const DW_SEABED_WEIGHT_KEYS = new Set([
  'dw_w_gold_pile', 'dw_w_treasure_clam', 'dw_w_bottle', 'dw_w_pirates_locker',
  'dw_w_drowned_offering', 'dw_w_golden_lantern', 'dw_w_soothing_coral', 'dw_w_allflame_kindling'
]);
const DW_SULPHUR_SHARE_KEYS = new Set(DW_SULPHUR_VEINS.map(v => v.key));
const DW_SUNKEN_ANCHOR_WEIGHT = 50;

function getLeagueParamInnerTab(param) {
  if (!param) return 'map';
  if (param.groupId === 'deepwater') {
    if (DW_CHART_KEYS.has(param.key) || param.subgroup === 'dw_dive') return 'dive';
    if (param.subgroup === 'dw_seabed' || param.subgroup === 'dw_bottles') return 'seabed';
    return 'surface';
  }
  if (param.groupId === 'breach' && param.key === 'breach_wombgift') return 'wombgifts';
  return 'map';
}

function getWombgiftCatalog() {
  return (leaguesData && Array.isArray(leaguesData.wombgiftCatalog) && leaguesData.wombgiftCatalog.length)
    ? leaguesData.wombgiftCatalog
    : DEFAULT_WOMBGIFT_CATALOG;
}

function cloneWombgiftsConfig(wg) {
  const types = {};
  const src = wg?.types || {};
  for (const [k, v] of Object.entries(src)) {
    if (!v || typeof v !== 'object') continue;
    types[k] = {
      weight: Number.isFinite(Number(v.weight)) ? Number(v.weight) : 0,
      multiplier: Number.isFinite(Number(v.multiplier)) ? Number(v.multiplier) : 1
    };
  }
  return {
    ignoreDropLevel: !!wg?.ignoreDropLevel,
    replaceAncient: !!wg?.replaceAncient,
    types
  };
}

function cloneLeaguesConfig(cfg) {
  return {
    enabled: !!cfg?.enabled,
    applyToNonAtlasMaps: !!cfg?.applyToNonAtlasMaps,
    values: Object.assign({}, cfg?.values || {}),
    customMapStats: (cfg?.customMapStats || []).map(x => ({
      statId: x.statId,
      statKey: x.statKey || '',
      value: Number(x.value) || 0,
      comment: x.comment || ''
    })),
    wombgifts: cloneWombgiftsConfig(cfg?.wombgifts)
  };
}

function getWombgiftWeight(desc) {
  const rule = leaguesDraft?.wombgifts?.types?.[desc.key];
  return (rule && Number.isFinite(rule.weight)) ? rule.weight : desc.vanillaWeight;
}

function getWombgiftMult(desc) {
  const rule = leaguesDraft?.wombgifts?.types?.[desc.key];
  return (rule && Number.isFinite(rule.multiplier)) ? rule.multiplier : 1;
}

function setWombgiftRule(desc, weight, mult) {
  if (!leaguesDraft) return;
  if (!leaguesDraft.wombgifts) leaguesDraft.wombgifts = { ignoreDropLevel: false, types: {} };
  const w = Math.max(0, Math.min(1000, Number.isFinite(weight) ? weight : desc.vanillaWeight));
  const m = Math.max(0, Math.min(10, Number.isFinite(mult) ? mult : 1));
  const wDef = Math.abs(w - desc.vanillaWeight) < 1e-6;
  const mDef = Math.abs(m - 1) < 1e-6;
  if (wDef && mDef) {
    delete leaguesDraft.wombgifts.types[desc.key];
  } else {
    leaguesDraft.wombgifts.types[desc.key] = { weight: w, multiplier: m };
  }
  updateLeaguesSummaryBadges();
  notifyLeaguesDraft();
}

function countWombgiftChanges() {
  const wg = leaguesDraft?.wombgifts;
  if (!wg) return 0;
  let n = Number(!!wg.ignoreDropLevel) + Number(!!wg.replaceAncient);
  for (const desc of getWombgiftCatalog()) {
    if (Math.abs(getWombgiftWeight(desc) - desc.vanillaWeight) > 1e-6) n++;
    if (Math.abs(getWombgiftMult(desc) - 1) > 1e-6) n++;
  }
  return n;
}

function resetWombgiftsDraft() {
  if (!leaguesDraft) return;
  leaguesDraft.wombgifts = { ignoreDropLevel: false, types: {} };
  updateLeaguesSummaryBadges();
  notifyLeaguesDraft();
}

function getLeagueDraftValue(param) {
  if (!leaguesDraft || !leaguesDraft.values) return param.defaultValue;
  const v = leaguesDraft.values[param.key];
  return (typeof v === 'number' && Number.isFinite(v)) ? v : param.defaultValue;
}

function isLeagueParamChanged(param) {
  return Math.abs(getLeagueDraftValue(param) - param.defaultValue) > 1e-6;
}

function setLeagueDraftValue(param, val) {
  if (!leaguesDraft) return;
  const num = Number(val);
  if (!Number.isFinite(num)) return;
  const clamped = param.controlType === 'toggle'
    ? (num >= 0.5 ? 1 : 0)
    : Math.max(param.min, Math.min(param.max, num));
  if (Math.abs(clamped - param.defaultValue) < 1e-6) {
    delete leaguesDraft.values[param.key];
  } else {
    leaguesDraft.values[param.key] = clamped;
  }
  updateLeaguesSummaryBadges();
  notifyLeaguesDraft();
}

function countLeaguesDraftChanges() {
  if (!leaguesData || !leaguesDraft) return 0;
  let n = 0;
  for (const p of leaguesData.params) {
    if (isLeagueParamChanged(p)) n++;
  }
  n += (leaguesDraft.customMapStats || []).filter(x => x.statId && x.value !== 0).length;
  n += countWombgiftChanges();
  return n;
}

function leaguesDirtyCount() {
  if (!leaguesLoaded || !leaguesSaved || !leaguesDraft) return 0;
  return typeof bsSync !== 'undefined'
    ? bsSync.countDiffs(leaguesSaved, leaguesDraft)
    : (JSON.stringify(leaguesSaved) === JSON.stringify(leaguesDraft) ? 0 : 1);
}

function notifyLeaguesDraft() {
  if (typeof bsSync !== 'undefined') bsSync.notify('leagues', 'draft', 'leagues');
}

function countLeaguesActiveByGroup(groupId) {
  if (!leaguesData || !leaguesDraft) return 0;
  if (!groupId) return countLeaguesDraftChanges();
  let n = leaguesData.params.filter(p => p.groupId === groupId && isLeagueParamChanged(p)).length;
  if (groupId === 'breach') n += countWombgiftChanges();
  return n;
}

function countGroupAggregatedEdits(groupId) {
  if (typeof leaguesHubMirrors !== 'undefined') {
    return leaguesHubMirrors.countCardActiveEdits(groupId);
  }
  return countLeaguesActiveByGroup(groupId);
}

function refreshLeagueHubBadges() {
  updateLeaguesSummaryBadges();
  if (!leaguesLoaded) return;
  if (leaguesActiveCard) {
    const detailBadge = $('lgDetailHost')?.querySelector('[data-lg-detail-badge]');
    const cnt = countGroupAggregatedEdits(leaguesActiveCard);
    if (detailBadge) {
      detailBadge.textContent = cnt > 0 ? LT().activeBadge(cnt) : LT().vanillaBadge;
      detailBadge.className = 'badge' + (cnt > 0 ? ' ok' : '');
    }
    const spec = typeof leaguesHubMirrors !== 'undefined' ? leaguesHubMirrors.getCardSpec(leaguesActiveCard) : null;
    if (spec) {
      $('lgDetailHost')?.querySelectorAll('[data-lg-inner]').forEach(btn => {
        const tab = spec.innerTabs.find(t => t.id === btn.dataset.lgInner);
        if (!tab) return;
        const c = countDetailTabEdits(leaguesActiveCard, tab);
        let pill = btn.querySelector('.lg-inner-cnt');
        if (c > 0) {
          if (!pill) {
            pill = document.createElement('span');
            pill.className = 'lg-inner-cnt';
            btn.appendChild(pill);
          }
          pill.textContent = String(c);
        } else if (pill) {
          pill.remove();
        }
      });
    }
  } else if (leaguesActiveSub !== 'custom') {
    renderLeagueHubGrid();
  }
}

function updateLeaguesSummaryBadges() {
  const lt = LT();
  const total = countLeaguesDraftChanges();
  const badge = $('lgActiveBadge');
  if (badge) {
    badge.textContent = total > 0 ? lt.activeBadge(total) : lt.vanillaBadge;
    badge.className = 'badge ' + (leaguesDraft?.enabled && total > 0 ? 'ok' : '');
  }
  const hint = $('lgMasterHint');
  if (hint) {
    hint.textContent = leaguesDraft?.enabled ? lt.masterOnHint : lt.masterOffHint;
    hint.classList.toggle('is-on', !!leaguesDraft?.enabled);
  }
  if (typeof renderStudioChangeBadges === 'function' && !(typeof bsSync !== 'undefined' && bsSync.isBatching())) {
    renderStudioChangeBadges();
  }
}

async function loadLeagues() {
  const res = await apiRequest('/api/leagues/state', { cache: 'no-store' });
  if (!res.ok) return false;
  leaguesData = res.data;
  leaguesSaved = cloneLeaguesConfig(leaguesData.config);
  leaguesDraft = cloneLeaguesConfig(leaguesData.config);
  if (typeof studioNav !== 'undefined') studioNav.baseline('leagues');
  leaguesLoaded = true;
  if (leaguesActiveCard && !getAllHubGroups().some(g => g.id === leaguesActiveCard)) {
    leaguesActiveCard = null;
    leaguesActiveInner = null;
  }
  renderLeaguesAll();
  if (leaguesActiveSub === 'custom' && leaguesStatSearchResults.length === 0) {
    searchLeagueMapStats($('lgCustomSearch')?.value || '');
  }
  if (typeof bsSync !== 'undefined') bsSync.notify('leagues', 'loaded', 'leagues');
  return true;
}

async function discardLeagues() {
  if (!leaguesData && !leaguesSaved) return false;
  leaguesDraft = cloneLeaguesConfig(leaguesSaved || leaguesData.config);
  renderLeaguesAll();
  if (typeof studioNav !== 'undefined') studioNav.baseline('leagues');
  if (typeof bsSync !== 'undefined') bsSync.notify('leagues', 'discarded', 'leagues');
  return true;
}

function syncLeaguesModeVisibility() {
  const isCustom = leaguesActiveSub === 'custom' && !leaguesActiveCard;
  const isDetail = !!leaguesActiveCard;
  $('lgHubOverview')?.classList.toggle('hidden', isCustom || isDetail);
  $('lgHubDetail')?.classList.toggle('hidden', !isDetail);
  $('lgSubCustom')?.classList.toggle('hidden', !isCustom);
  $('lgFilterBar')?.classList.toggle('hidden', isCustom || isDetail);
  document.querySelectorAll('#lgSubtabs .subtab').forEach(b => {
    b.classList.toggle('active', !isDetail && b.dataset.lgsub === leaguesActiveSub);
  });
}

function persistLeaguesNavState(opts = {}) {
  if (opts.persist === false || typeof bsStorage === 'undefined') return;
  bsStorage.setSubtab('bs_admin_subtabs', 'leagues', leaguesActiveSub);
  bsStorage.setSubtab('bs_admin_subtabs', 'leagues_card', leaguesActiveCard || '');
  bsStorage.setSubtab('bs_admin_subtabs', 'leagues_inner', leaguesActiveCard ? (leaguesActiveInner || '') : '');
}

function leaveActiveHubV14() {
  if (typeof v14Modules !== 'undefined' && typeof v14Modules.leave === 'function') v14Modules.leave();
  if (typeof v14Waves !== 'undefined' && typeof v14Waves.leave === 'function') v14Waves.leave();
  if (typeof v14Sanctum !== 'undefined' && typeof v14Sanctum.leave === 'function') v14Sanctum.leave();
  if (typeof v14Encounters !== 'undefined' && typeof v14Encounters.leave === 'function') v14Encounters.leave();
  if (typeof v14Tempest !== 'undefined' && typeof v14Tempest.leave === 'function') v14Tempest.leave();
  if (typeof v14Kirac !== 'undefined' && typeof v14Kirac.leave === 'function') v14Kirac.leave();
  if (typeof v14Shrines !== 'undefined' && typeof v14Shrines.leave === 'function') v14Shrines.leave();
  if (typeof v14Mercenaries !== 'undefined' && typeof v14Mercenaries.leave === 'function') v14Mercenaries.leave();
}

function switchLeaguesSub(sub, opts = {}) {
  leaveActiveHubV14();
  const allowed = ['all', 'maps_core', 'leagues', 'endgame', 'changed', 'custom'];
  const valid = allowed.includes(sub) ? sub : 'all';
  leaguesActiveSub = valid;
  leaguesActiveCard = null;
  leaguesActiveInner = null;
  leaguesPendingFocus = null;
  syncLeaguesModeVisibility();
  persistLeaguesNavState(opts);
  if (leaguesLoaded) {
    if (valid === 'custom') {
      if (!opts.skipLoad && leaguesStatSearchResults.length === 0) {
        searchLeagueMapStats($('lgCustomSearch')?.value || '');
      }
    } else {
      renderLeagueHubGrid();
    }
  }
}

function getOpenLeagueCard() {
  return leaguesActiveCard ? { cardId: leaguesActiveCard, innerTab: leaguesActiveInner || '' } : null;
}

function resolveValidInnerTab(cardId, requestedInner) {
  const spec = typeof leaguesHubMirrors !== 'undefined' ? leaguesHubMirrors.getCardSpec(cardId) : { innerTabs: [{ id: 'map' }] };
  if (requestedInner && spec.innerTabs.some(t => t.id === requestedInner)) return requestedInner;
  return spec.innerTabs[0]?.id || 'map';
}

function openLeagueCard(cardId, innerTab = '', focusSelector = '', opts = {}) {
  if (!cardId) return;
  leaguesActiveCard = cardId;
  leaguesActiveInner = resolveValidInnerTab(cardId, innerTab);
  leaguesPendingFocus = focusSelector || null;
  syncLeaguesModeVisibility();
  persistLeaguesNavState(opts);
  if (leaguesLoaded) {
    // URL restoration runs before switchTab replaces the previous view's abort signal.
    // Mount both shipping and quota editors from onLeaguesTabShown on this transition.
    if (cardId === 'settlers' && leaguesActiveInner === 'calculations' && !isLeaguesPanelVisible())
      leaguesDetailStale = true;
    else renderLeagueDetailView();
  }
}

function isLeaguesPanelVisible() {
  const p = $('panelLeagues');
  return !!(p && !p.classList.contains('hidden'));
}

function onLeaguesTabShown() {
  if (!leaguesLoaded) return;
  if (leaguesActiveCard) {
    if (leaguesDetailStale) {
      leaguesDetailStale = false;
      renderLeagueDetailView();
    } else if (leaguesActiveCard === 'breach' && leaguesActiveInner === 'breach_tree' && typeof leaguesHubMirrors !== 'undefined') {
      const detailHost = $('lgDetailHost');
      leaguesHubMirrors.syncBreachTreeMirrorInPlace(detailHost, 'sync');
      leaguesHubMirrors.ensureEmbeddedBreachTreeMounted(detailHost);
      refreshLeagueHubBadges();
    } else {
      refreshLeagueHubBadges();
    }
  } else if (leaguesDetailStale) {
    leaguesDetailStale = false;
    if (leaguesActiveSub !== 'custom') renderLeagueHubGrid();
  }
}

function closeLeagueCard(opts = {}) {
  leaveActiveHubV14();
  if (typeof leaguesHubMirrors !== 'undefined') leaguesHubMirrors.unmountEmbeddedBreachTree();
  leaguesActiveCard = null;
  leaguesActiveInner = null;
  leaguesPendingFocus = null;
  deepwaterSearchQuery = '';
  if (leaguesActiveSub === 'custom') leaguesActiveSub = 'all';
  syncLeaguesModeVisibility();
  persistLeaguesNavState(opts);
  if (leaguesLoaded) renderLeagueHubGrid();
}

function restoreLeaguesRoute(primary, secondary, opts = {}) {
  const categories = ['all', 'maps_core', 'leagues', 'endgame', 'changed', 'custom'];
  if (primary && !categories.includes(primary)) {
    openLeagueCard(primary, secondary || '', '', { persist: false, ...opts });
    return;
  }
  switchLeaguesSub(primary || 'all', { persist: false, fromUser: false, ...opts });
}

function renderLeaguesAll() {
  applyLangLeagues();
  if (!leaguesData || !leaguesDraft) return;
  if ($('lgEnabled')) $('lgEnabled').checked = !!leaguesDraft.enabled;
  if ($('lgNonAtlas')) $('lgNonAtlas').checked = !!leaguesDraft.applyToNonAtlasMaps;
  renderLeaguesCustomList();
  syncLeaguesModeVisibility();
}

// ---- Mode A: Unified Card Grid + Deep Hidden-Parameter Search ----
function findGroupSearchMatches(grp, q) {
  const hits = [];
  const seen = new Set();
  const pushHit = (label, innerTab, focusSelector) => {
    const k = `${innerTab}|${label}`;
    if (seen.has(k)) return;
    seen.add(k);
    hits.push({ label, innerTab, focusSelector });
  };
  const allParams = leaguesData.params.filter(p => p.groupId === grp.id);
  for (const p of allParams) {
    const hay = `${p.nameRu} ${p.nameEn} ${p.key} ${p.statName || ''} ${p.settingKey || ''} ${p.statId || ''} ${p.hintRu || ''} ${p.hintEn || ''}`.toLowerCase();
    if (hay.includes(q)) {
      const label = lang === 'en' ? p.nameEn : p.nameRu;
      pushHit(label, getLeagueParamInnerTab(p), `[data-lgkey="${CSS.escape(p.key)}"]`);
    }
  }
  if (grp.id === 'breach') {
    const wombHit = q.includes('womb') || q.includes('утроб') || q.includes('дар')
      || getWombgiftCatalog().some(w => `${w.nameRu} ${w.nameEn} ${w.key}`.toLowerCase().includes(q));
    if (wombHit) pushHit(LT().wombTitle, 'wombgifts', '#lgWombBox');
  }
  if (grp.id === 'deepwater') {
    if (q.includes('sunken') || q.includes('затонув')) pushHit('Sunken Loot (50)', 'seabed', '[data-dw-anchor="sunken_loot"]');
  }
  if (typeof leaguesHubMirrors !== 'undefined') {
    for (const h of leaguesHubMirrors.searchMirrorEntries(grp.id, q)) {
      pushHit(h.label, h.innerTab, h.focusSelector);
    }
  }
  return hits;
}

function renderLeagueHubGrid() {
  const host = $('lgHubGrid');
  if (!host || !leaguesData || !leaguesDraft) return;
  const lt = LT();
  const ht = LHT();
  const q = leaguesFilterText.trim().toLowerCase();
  const onlyCh = leaguesActiveSub === 'changed';
  const sentinel = $('bsSentinel');
  if (sentinel) {
    sentinel.hidden = !['all', 'leagues', 'changed'].includes(leaguesActiveSub)
      || (onlyCh && !sentinel.querySelector('.is-on') && !window.bsFeatures?.drafts('leagues').length)
      || (!!q && !('sentinel empower усиление усилители /bs_sentinel ' + sentinel.textContent.toLowerCase()).includes(q));
  }
  const allGroups = getAllHubGroups();
  const totalGroups = allGroups.length;
  const tiles = [];

  for (const grp of allGroups) {
    if (['maps_core', 'leagues', 'endgame'].includes(leaguesActiveSub) && grp.subtab !== leaguesActiveSub) continue;
    const aggCount = countGroupAggregatedEdits(grp.id);
    const hasDraft = typeof leaguesHubMirrors !== 'undefined' && leaguesHubMirrors.hasCardDraft(grp.id);
    if (onlyCh && aggCount === 0 && !hasDraft) continue;

    const grpName = lang === 'en' ? grp.nameEn : grp.nameRu;
    const grpDesc = lang === 'en' ? grp.descEn : grp.descRu;
    let hits = [];
    if (q) {
      const grpMatch = `${grpName} ${grp.nameRu} ${grp.nameEn} ${grp.descRu} ${grp.descEn} ${grp.id}`.toLowerCase().includes(q);
      hits = findGroupSearchMatches(grp, q);
      if (!grpMatch && hits.length === 0) continue;
    }

    const spec = typeof leaguesHubMirrors !== 'undefined' ? leaguesHubMirrors.getCardSpec(grp.id) : { badges: [['tagMaps', '']] };
    const tagsHtml = (spec.badges || []).map(([k, tone]) =>
      `<span class="lg-sys-tag"${tone ? ` data-tone="${tone}"` : ''}>${esc(ht[k] || k)}</span>`
    ).join('');
    const hitsHtml = q && hits.length
      ? `<div class="lg-tile-hits">${hits.slice(0, 3).map((h, i) =>
          `<button type="button" class="lg-hit-chip" data-lg-hit="${esc(grp.id)}" data-lg-hit-tab="${esc(h.innerTab)}" data-lg-hit-sel="${esc(h.focusSelector || '')}" title="${esc(h.label)}">${esc(h.label)}</button>`
        ).join('')}</div>`
      : '';

    tiles.push(`<div class="lg-tile${aggCount > 0 ? ' is-changed' : ''}${hasDraft ? ' has-draft' : ''}" role="button" tabindex="0" data-lg-group="${esc(grp.id)}" data-lg-tile="${esc(grp.id)}">
      <div class="lg-tile-head">
        <span class="lg-group-ico" aria-hidden="true">${leagueGroupIcon(grp.id)}</span>
        <div class="lg-tile-title-wrap">
          <h3 class="lg-tile-title" title="${esc(grpName)}">${esc(grpName)}</h3>
          ${hasDraft ? `<span class="lg-tile-draft-dot" aria-hidden="true"></span>` : ''}
        </div>
        <div class="lg-tile-badges">
          <span class="badge${aggCount > 0 ? ' ok' : ''}">${esc(aggCount > 0 ? lt.activeBadge(aggCount) : lt.vanillaBadge)}</span>
        </div>
      </div>
      <div class="lg-tile-desc" title="${esc(grpDesc)}">${esc(grpDesc)}</div>
      <div class="lg-tile-tags">${tagsHtml}</div>
      ${hitsHtml}
    </div>`);
  }

  if ($('lgHubStats')) $('lgHubStats').textContent = lt.hubStats(tiles.length, totalGroups);
  host.innerHTML = tiles.length
    ? tiles.join('')
    : `<div class="card lg-no-match lg-hub-empty">${esc(lt.customNoMatch)}</div>`;

  if (sentinel && !sentinel.hidden && !tiles.length) host.replaceChildren();

  host.querySelectorAll('[data-lg-tile]').forEach(tile => {
    const id = tile.dataset.lgTile;
    const art = window.bsSprites?.leagueArt(id);
    if (art) tile.querySelector('.lg-group-ico')?.replaceChildren(window.bsSprites.image(art, { kind: 'maps', size: 32 }));
    tile.onclick = e => {
      const chip = e.target.closest('[data-lg-hit]');
      if (chip) {
        e.stopPropagation();
        openLeagueCard(chip.dataset.lgHit, chip.dataset.lgHitTab, chip.dataset.lgHitSel);
        return;
      }
      openLeagueCard(id);
    };
    tile.onkeydown = e => {
      if (e.key === 'Enter' || e.key === ' ') {
        e.preventDefault();
        openLeagueCard(id);
      }
    };
  });
}

// ---- Mode B: Focused Card View ----
function getParamsForDetailTab(groupId, tab) {
  const all = leaguesData.params.filter(p => p.groupId === groupId);
  if (groupId === 'deepwater') {
    if (tab.kind === 'dw_surface') return all.filter(p => getLeagueParamInnerTab(p) === 'surface');
    if (tab.kind === 'dw_dive') return all.filter(p => getLeagueParamInnerTab(p) === 'dive');
    if (tab.kind === 'dw_seabed') return all.filter(p => getLeagueParamInnerTab(p) === 'seabed');
    return [];
  }
  if (groupId === 'breach') {
    if (tab.kind === 'breach_map') return all.filter(p => p.key !== 'breach_wombgift');
    if (tab.kind === 'breach_wombgifts') return all.filter(p => p.key === 'breach_wombgift');
    return [];
  }
  if (groupId === 'wildwood') {
    if (tab.kind === 'wildwood_spawn') return all;
    return [];
  }
  if (tab.kind === 'map' || tab.kind === 'settlers_map' || tab.kind === 'faridun_map') return all;
  return [];
}

function countDetailTabEdits(groupId, tab) {
  if (tab.kind.startsWith('mirror_') || tab.kind.startsWith('v14_')) {
    return typeof leaguesHubMirrors !== 'undefined' ? leaguesHubMirrors.countInnerTabActive(groupId, tab) : 0;
  }
  const params = getParamsForDetailTab(groupId, tab);
  let n = params.filter(isLeagueParamChanged).length;
  if (tab.kind === 'breach_wombgifts') n += countWombgiftChanges();
  return n;
}

function renderParamRowHtml(p) {
  const lt = LT();
  const pName = lang === 'en' ? p.nameEn : p.nameRu;
  const pHint = lang === 'en' ? p.hintEn : p.hintRu;
  const curVal = getLeagueDraftValue(p);
  const changed = Math.abs(curVal - p.defaultValue) > 1e-6;
  const origin = { SystemSetting: lt.server, PlayerStat: lt.character, SettlersCallback: lt.settlers, WombgiftEngine: lt.server, SulphurEngine: lt.server }[p.mechanism];
  const ref = [p.key, p.statName || p.settingKey, p.statId ? '#' + p.statId : ''].filter(Boolean).join(' · ');
  const label = `<span class="lg-rule-title" title="${esc(ref)}">${esc(pName)}${origin ? ` <small>${esc(origin)}</small>` : ''}</span>`;
  const attrs = `aria-label="${esc(pName)}" data-lgkey="${esc(p.key)}"`;
  const hint = `<div class="lg-rule-hint" title="${esc(pHint)}">${esc(pHint)}</div>`;
  const cls = 'lg-param' + (changed ? ' is-changed' : '');
  if (p.controlType === 'toggle') {
    return `<div class="${cls} lg-toggle">
      <div class="lg-row-info">${label}${hint}</div>
      <div class="lg-row-ctrl lg-row-ctrl-toggle">
        <input type="checkbox" class="bs-toggle" ${attrs} ${curVal >= 0.5 ? 'checked' : ''}>
      </div>
    </div>`;
  }
  const step = p.mechanism === 'MapStat' || p.mechanism === 'PlayerStat' || Number.isInteger(p.step) ? 1 : 0.001;
  const unitText = p.unit === 's' ? (lang === 'ru' ? 'с' : 's') : (p.unit || '');
  const baseText = (lang === 'en' ? p.baseEn : p.baseRu)
    || (p.defaultValue === 0 && (p.mechanism === 'MapStat' || p.mechanism === 'PlayerStat')
      ? lt.vanillaBase
      : `${lt.defaultLbl} ${p.defaultValue}${unitText}`);
  return `<div class="${cls}">
    <div class="lg-row-info">${label}${hint}</div>
    <div class="lg-row-ctrl">
      <input type="range" class="lg-slider" aria-label="${esc(pName)}" data-lgrange="${esc(p.key)}" min="${p.min}" max="${p.max}" step="${p.step}" value="${curVal}">
      <input type="number" class="input-sm lg-num" ${attrs} min="${p.min}" max="${p.max}" step="${step}" value="${curVal}">
      <span class="lg-unit">${esc(unitText)}</span>
      <span class="lg-base" title="${esc(baseText)}">${esc(baseText)}</span>
      <button type="button" class="btn sm lg-reset-btn" data-lgreset="${esc(p.key)}" title="${esc(lt.resetParam)}" aria-label="${esc(lt.resetParam + ' · ' + pName)}" ${changed ? '' : 'hidden'}>↺</button>
    </div>
  </div>`;
}

function renderWombSubBlockHtml() {
  const lt = LT();
  const catalog = getWombgiftCatalog();
  const totalWeight = catalog.reduce((acc, w) => acc + Math.max(0, getWombgiftWeight(w)), 0);
  const ignoreLvl = !!leaguesDraft.wombgifts?.ignoreDropLevel;
  const anyWombChanged = countWombgiftChanges() > 0;
  const rows = catalog.map(w => {
    const wVal = getWombgiftWeight(w);
    const mVal = getWombgiftMult(w);
    const sharePct = totalWeight > 0 ? (Math.max(0, wVal) / totalWeight * 100) : 0;
    const shareTxt = wVal <= 0 ? lt.wombOff : (sharePct.toFixed(1).replace(/\.0$/, '') + '%');
    const rowChanged = Math.abs(wVal - w.vanillaWeight) > 1e-6 || Math.abs(mVal - 1) > 1e-6;
    const name = lang === 'en' ? w.nameEn : w.nameRu;
    return `<tr class="lg-womb-row${rowChanged ? ' is-changed' : ''}${wVal <= 0 ? ' is-off' : ''}" data-lgwrow="${esc(w.key)}">
      <td class="lg-womb-name">${esc(name)} <span class="lg-womb-lvl">L${w.dropLevel}+</span></td>
      <td class="lg-womb-base lg-col-base">${w.vanillaWeight}%</td>
      <td class="lg-womb-cell lg-col-weight"><input type="number" class="input-sm lg-womb-num" data-lgww="${esc(w.key)}" aria-label="${esc(lt.wombColWeight + ' · ' + name)}" min="0" max="1000" step="1" value="${wVal}"></td>
      <td class="lg-womb-share lg-col-share" data-lgwshare="${esc(w.key)}">${esc(shareTxt)}</td>
      <td class="lg-womb-cell lg-col-mult"><span class="lg-womb-mult-wrap"><span class="lg-womb-x" aria-hidden="true">×</span><input type="number" class="input-sm lg-womb-num" data-lgwm="${esc(w.key)}" aria-label="${esc(lt.wombColMult + ' · ' + name)}" min="0" max="10" step="0.1" value="${mVal}"></span></td>
    </tr>`;
  }).join('');
  return `<div id="lgWombBox" class="lg-womb-box${anyWombChanged ? ' is-changed' : ''}" data-lgwbox="breach">
    <div class="lg-womb-head">
      <span class="lg-womb-title">${esc(lt.wombTitle)}</span>
      <button type="button" class="btn sm lg-womb-reset" data-lgwreset="breach"${anyWombChanged ? '' : ' hidden'}>${esc(lt.wombReset)}</button>
    </div>
    <table class="lg-womb-tbl">
      <thead>
        <tr>
          <th>${esc(lt.wombColType)}</th>
          <th class="num lg-col-base">${esc(lt.wombColBase)}</th>
          <th class="num lg-col-weight">${esc(lt.wombColWeight)}</th>
          <th class="num lg-col-share">${esc(lt.wombColShare)}</th>
          <th class="num lg-col-mult">${esc(lt.wombColMult)}</th>
        </tr>
      </thead>
      <tbody>${rows}</tbody>
    </table>
    <div class="lg-womb-warn${totalWeight <= 0 ? '' : ' hidden'}" data-lgwwarn="breach">${esc(lt.wombAllZero)}</div>
    <div class="lg-womb-foot">
      <label class="lg-womb-ignore">
        <input type="checkbox" data-lgwignore="breach" ${ignoreLvl ? 'checked' : ''}>
        <span>${esc(lt.wombIgnoreLvl)}</span>
      </label>
      <div class="lg-rule-hint">${esc(lt.wombHint)}</div>
    </div>
  </div>`;
}

function renderDwSulphurVeinsBoxHtml(veinParams) {
  const ht = LHT();
  const byKey = new Map(veinParams.map(p => [p.key, p]));
  const vals = DW_SULPHUR_VEINS.map(v => {
    const p = byKey.get(v.key);
    return { ...v, p, val: p ? Math.max(0, getLeagueDraftValue(p)) : v.base };
  });
  const sum = vals.reduce((a, x) => a + x.val, 0);
  const avg = sum > 0 ? vals.reduce((a, x) => a + x.val * x.yield, 0) / sum : 95;
  const mult = (avg / 95).toFixed(2);
  const anyChanged = vals.some(x => x.p && isLeagueParamChanged(x.p));
  const rows = vals.map(x => {
    const p = x.p;
    if (!p) return '';
    const name = lang === 'en' ? p.nameEn : p.nameRu;
    const pct = sum > 0 ? (x.val / sum * 100) : 0;
    const changed = isLeagueParamChanged(p);
    return `<tr class="lg-womb-row${changed ? ' is-changed' : ''}${x.val <= 0 ? ' is-off' : ''}" data-dwvrow="${esc(p.key)}">
      <td class="lg-womb-name">${esc(name)}</td>
      <td class="lg-womb-base lg-col-yield">×${x.yield}</td>
      <td class="lg-womb-base lg-col-base">${x.base}</td>
      <td class="lg-womb-cell lg-col-weight"><input type="number" class="input-sm lg-womb-num" data-lgkey="${esc(p.key)}" data-dwv-inp="${esc(p.key)}" aria-label="${esc(name)}" min="${p.min}" max="${p.max}" step="${p.step}" value="${x.val}"></td>
      <td class="lg-womb-share lg-col-share" data-dwvshare="${esc(p.key)}">${pct.toFixed(1).replace(/\.0$/, '')}%</td>
    </tr>`;
  }).join('');

  return `<div class="lg-dw-section-box" data-dw-veins="1">
    <div class="lg-dw-section-head">
      <span class="lg-dw-section-title">${esc(ht.dwVeinsTitle)}</span>
      <div class="lg-detail-actions">
        <span class="lg-dw-summary-pill" data-dwv-avg="1">${esc(ht.dwVeinsAvg(avg.toFixed(1).replace(/\.0$/, ''), mult))}</span>
        <button type="button" class="btn sm" data-dwv-reset="1"${anyChanged ? '' : ' hidden'}>${esc(ht.dwVeinsReset)}</button>
      </div>
    </div>
    <table class="lg-womb-tbl">
      <thead>
        <tr>
          <th>${esc(ht.dwVeinsColType)}</th>
          <th class="num lg-col-yield">${esc(ht.dwVeinsColYield)}</th>
          <th class="num lg-col-base">${esc(ht.dwVeinsColBase)}</th>
          <th class="num lg-col-weight">${esc(ht.dwVeinsColWeight)}</th>
          <th class="num lg-col-share">${esc(ht.dwVeinsColShare)}</th>
        </tr>
      </thead>
      <tbody>${rows}</tbody>
    </table>
    <div class="lg-womb-warn${sum <= 0 ? '' : ' hidden'}" data-dwv-warn="1">${esc(ht.dwVeinsZeroWarn)}</div>
  </div>`;
}

function renderDwSeabedWeightsBoxHtml(weightParams) {
  const ht = LHT();
  const total = DW_SUNKEN_ANCHOR_WEIGHT + weightParams.reduce((a, p) => a + Math.max(0, getLeagueDraftValue(p)), 0);
  const anchorPct = total > 0 ? (DW_SUNKEN_ANCHOR_WEIGHT / total * 100) : 0;
  const anyChanged = weightParams.some(isLeagueParamChanged);
  const rows = weightParams.map(p => {
    const name = lang === 'en' ? p.nameEn : p.nameRu;
    const val = Math.max(0, getLeagueDraftValue(p));
    const pct = total > 0 ? (val / total * 100) : 0;
    const changed = isLeagueParamChanged(p);
    return `<tr class="lg-womb-row${changed ? ' is-changed' : ''}${val <= 0 ? ' is-off' : ''}" data-dwsrow="${esc(p.key)}">
      <td class="lg-womb-name" title="${esc(lang === 'en' ? p.hintEn : p.hintRu)}">${esc(name)}</td>
      <td class="lg-womb-base lg-col-base">${p.defaultValue}</td>
      <td class="lg-womb-cell lg-col-weight"><input type="number" class="input-sm lg-womb-num" data-lgkey="${esc(p.key)}" data-dws-inp="${esc(p.key)}" aria-label="${esc(name)}" min="${p.min}" max="${p.max}" step="${p.step}" value="${val}"></td>
      <td class="lg-womb-share lg-col-share" data-dwsshare="${esc(p.key)}">${pct.toFixed(1).replace(/\.0$/, '')}%</td>
    </tr>`;
  }).join('');

  return `<div class="lg-dw-section-box" data-dw-seabed-weights="1">
    <div class="lg-dw-section-head">
      <span class="lg-dw-section-title">${esc(ht.dwSeabedWeightsTitle)}</span>
      <button type="button" class="btn sm" data-dws-reset="1"${anyChanged ? '' : ' hidden'}>${esc(ht.dwSeabedReset)}</button>
    </div>
    <table class="lg-womb-tbl">
      <thead>
        <tr>
          <th>${esc(ht.dwSeabedColObj)}</th>
          <th class="num lg-col-base">${esc(ht.dwVeinsColBase)}</th>
          <th class="num lg-col-weight">${esc(ht.dwVeinsColWeight)}</th>
          <th class="num lg-col-share">${esc(ht.dwVeinsColShare)}</th>
        </tr>
      </thead>
      <tbody>
        <tr class="lg-dw-anchor-row" data-dw-anchor="sunken_loot">
          <td class="lg-womb-name">${esc(ht.dwSeabedAnchorName)} <span class="lg-dw-fixed-pill">${esc(ht.dwSeabedFixed)}</span></td>
          <td class="lg-womb-base lg-col-base">${DW_SUNKEN_ANCHOR_WEIGHT}</td>
          <td class="lg-womb-cell lg-col-weight"><strong>${DW_SUNKEN_ANCHOR_WEIGHT}</strong></td>
          <td class="lg-womb-share lg-col-share" data-dwsshare="sunken_loot">${anchorPct.toFixed(1).replace(/\.0$/, '')}%</td>
        </tr>
        ${rows}
      </tbody>
    </table>
    <div class="lg-rule-hint">${esc(ht.dwSeabedAnchorHint)}</div>
  </div>`;
}

function renderDwBottlesBoxHtml(bottleParams) {
  const ht = LHT();
  const total = bottleParams.reduce((a, p) => a + Math.max(0, getLeagueDraftValue(p)), 0);
  const anyChanged = bottleParams.some(isLeagueParamChanged);
  const rows = bottleParams.map(p => {
    const name = lang === 'en' ? p.nameEn : p.nameRu;
    const val = Math.max(0, getLeagueDraftValue(p));
    const pct = total > 0 ? (val / total * 100) : 0;
    const changed = isLeagueParamChanged(p);
    return `<tr class="lg-womb-row${changed ? ' is-changed' : ''}${val <= 0 ? ' is-off' : ''}" data-dwbrow="${esc(p.key)}">
      <td class="lg-womb-name" title="${esc(lang === 'en' ? p.hintEn : p.hintRu)}">${esc(name)}</td>
      <td class="lg-womb-base lg-col-base">${p.defaultValue}</td>
      <td class="lg-womb-cell lg-col-weight"><input type="number" class="input-sm lg-womb-num" data-lgkey="${esc(p.key)}" data-dwb-inp="${esc(p.key)}" aria-label="${esc(name)}" min="${p.min}" max="${p.max}" step="${p.step}" value="${val}"></td>
      <td class="lg-womb-share lg-col-share" data-dwbshare="${esc(p.key)}">${pct.toFixed(2).replace(/\.?0+$/, '')}%</td>
    </tr>`;
  }).join('');

  return `<div class="lg-dw-section-box" data-dw-bottles="1">
    <div class="lg-dw-section-head">
      <span class="lg-dw-section-title">${esc(ht.dwBottlesTitle)}</span>
      <div class="lg-detail-actions">
        <span class="lg-dw-summary-pill" data-dwb-total="1">${esc(ht.dwBottlesTotal(Math.round(total)))}</span>
        <button type="button" class="btn sm" data-dwb-reset="1"${anyChanged ? '' : ' hidden'}>${esc(ht.dwBottlesReset)}</button>
      </div>
    </div>
    <table class="lg-womb-tbl">
      <thead>
        <tr>
          <th>${esc(ht.dwBottlesColOutcome)}</th>
          <th class="num lg-col-base">${esc(ht.dwVeinsColBase)}</th>
          <th class="num lg-col-weight">${esc(ht.dwVeinsColWeight)}</th>
          <th class="num lg-col-share">${esc(ht.dwVeinsColShare)}</th>
        </tr>
      </thead>
      <tbody>${rows}</tbody>
    </table>
    <div class="lg-womb-warn${total <= 0 ? '' : ' hidden'}" data-dwb-warn="1">${esc(ht.dwBottlesZeroWarn)}</div>
  </div>`;
}

function wireParamControls(root) {
  if (!root || !leaguesData) return;
  const updateRow = (el, param) => {
    const row = el.closest('.lg-param');
    if (row) {
      const changed = isLeagueParamChanged(param);
      row.classList.toggle('is-changed', changed);
      const reset = row.querySelector('[data-lgreset]');
      if (reset) reset.hidden = !changed;
    }
    refreshLeagueHubBadges();
  };

  root.querySelectorAll('[data-lgkey]').forEach(el => {
    if (el.hasAttribute('data-ww-mode')) return;
    const key = el.dataset.lgkey;
    const param = leaguesData.params.find(p => p.key === key);
    if (!param) return;
    if (el.type === 'checkbox') {
      el.onchange = () => {
        setLeagueDraftValue(param, el.checked ? 1 : 0);
        updateRow(el, param);
      };
    } else {
      el.oninput = () => {
        if (!validNumbers([el], false)) return;
        setLeagueDraftValue(param, el.value);
        const range = root.querySelector('[data-lgrange="' + CSS.escape(key) + '"]');
        if (range) range.value = el.value;
        updateRow(el, param);
        if (el.hasAttribute('data-dwv-inp')) updateDwVeinsLive(root);
        if (el.hasAttribute('data-dws-inp')) updateDwSeabedLive(root);
        if (el.hasAttribute('data-dwb-inp')) updateDwBottlesLive(root);
      };
      el.onchange = () => {
        if (el.type === 'number' && !validNumbers([el])) return;
        setLeagueDraftValue(param, el.value);
        updateRow(el, param);
        if (el.hasAttribute('data-dwv-inp')) updateDwVeinsLive(root);
        if (el.hasAttribute('data-dws-inp')) updateDwSeabedLive(root);
        if (el.hasAttribute('data-dwb-inp')) updateDwBottlesLive(root);
      };
    }
  });

  root.querySelectorAll('[data-lgrange]').forEach(rng => {
    const key = rng.dataset.lgrange;
    const param = leaguesData.params.find(p => p.key === key);
    if (!param) return;
    rng.oninput = () => {
      const numInp = root.querySelector(`input[type="number"][data-lgkey="${CSS.escape(key)}"]`);
      if (numInp) numInp.value = rng.value;
      setLeagueDraftValue(param, rng.value);
      updateRow(rng, param);
    };
  });

  root.querySelectorAll('[data-lgreset]').forEach(btn => {
    const key = btn.dataset.lgreset;
    const param = leaguesData.params.find(p => p.key === key);
    if (!param) return;
    btn.onclick = () => {
      setLeagueDraftValue(param, param.defaultValue);
      renderLeagueDetailView();
    };
  });

  // Wombgifts box wiring
  const wombBox = root.querySelector('[data-lgwbox="breach"]');
  if (wombBox) {
    const lt = LT();
    const catalog = getWombgiftCatalog();
    const updateWombUi = () => {
      const totalWeight = catalog.reduce((acc, w) => acc + Math.max(0, getWombgiftWeight(w)), 0);
      for (const w of catalog) {
        const wVal = getWombgiftWeight(w);
        const mVal = getWombgiftMult(w);
        const sharePct = totalWeight > 0 ? (Math.max(0, wVal) / totalWeight * 100) : 0;
        const shareEl = wombBox.querySelector(`[data-lgwshare="${CSS.escape(w.key)}"]`);
        if (shareEl) shareEl.textContent = wVal <= 0 ? lt.wombOff : (sharePct.toFixed(1).replace(/\.0$/, '') + '%');
        const tr = wombBox.querySelector(`[data-lgwrow="${CSS.escape(w.key)}"]`);
        if (tr) {
          tr.classList.toggle('is-changed', Math.abs(wVal - w.vanillaWeight) > 1e-6 || Math.abs(mVal - 1) > 1e-6);
          tr.classList.toggle('is-off', wVal <= 0);
        }
      }
      wombBox.querySelector('[data-lgwwarn]')?.classList.toggle('hidden', totalWeight > 0);
      const anyChanged = countWombgiftChanges() > 0;
      wombBox.classList.toggle('is-changed', anyChanged);
      const resetBtn = wombBox.querySelector('[data-lgwreset]');
      if (resetBtn) resetBtn.hidden = !anyChanged;
      refreshLeagueHubBadges();
    };
    wombBox.querySelectorAll('[data-lgww]').forEach(inp => {
      const desc = catalog.find(w => w.key === inp.dataset.lgww);
      if (!desc) return;
      const sync = commit => {
        if (!validNumbers([inp], commit)) return;
        setWombgiftRule(desc, Number(inp.value), getWombgiftMult(desc));
        updateWombUi();
      };
      inp.oninput = () => sync(false);
      inp.onchange = () => sync(true);
    });
    wombBox.querySelectorAll('[data-lgwm]').forEach(inp => {
      const desc = catalog.find(w => w.key === inp.dataset.lgwm);
      if (!desc) return;
      const sync = commit => {
        if (!validNumbers([inp], commit)) return;
        setWombgiftRule(desc, getWombgiftWeight(desc), Number(inp.value));
        updateWombUi();
      };
      inp.oninput = () => sync(false);
      inp.onchange = () => sync(true);
    });
    const ign = wombBox.querySelector('[data-lgwignore="breach"]');
    if (ign && !wombBox.querySelector('[data-replace-ancient]')) {
      const control = document.createElement('label');
      control.className = 'lg-womb-ignore';
      const allow = document.createElement('input');
      allow.type = 'checkbox';
      allow.dataset.replaceAncient = 'true';
      allow.checked = !!leaguesDraft.wombgifts?.replaceAncient;
      allow.onchange = () => {
        leaguesDraft.wombgifts ??= {ignoreDropLevel: false, types: {}};
        leaguesDraft.wombgifts.replaceAncient = allow.checked;
        updateLeaguesSummaryBadges();
        notifyLeaguesDraft();
        updateWombUi();
      };
      control.append(allow, document.createTextNode(lang === 'ru'
        ? 'Разрешить замену Ancient Wombgift, включая гарантированную награду колонии'
        : 'Allow Ancient Wombgift replacement, including the guaranteed Hive Colony reward'));
      ign.closest('label').after(control);
    }
    if (ign) {
      ign.onchange = () => {
        if (!leaguesDraft.wombgifts) leaguesDraft.wombgifts = { ignoreDropLevel: false, types: {} };
        leaguesDraft.wombgifts.ignoreDropLevel = !!ign.checked;
        updateLeaguesSummaryBadges();
        notifyLeaguesDraft();
        updateWombUi();
      };
    }
    const rst = wombBox.querySelector('[data-lgwreset="breach"]');
    if (rst) {
      rst.onclick = () => {
        resetWombgiftsDraft();
        renderLeagueDetailView();
      };
    }
  }

  // Deepwater tables reset buttons
  root.querySelector('[data-dwv-reset]')?.addEventListener('click', () => {
    for (const v of DW_SULPHUR_VEINS) {
      const p = leaguesData.params.find(x => x.key === v.key);
      if (p) setLeagueDraftValue(p, p.defaultValue);
    }
    renderLeagueDetailView();
  });
  root.querySelector('[data-dws-reset]')?.addEventListener('click', () => {
    for (const p of leaguesData.params) {
      if (DW_SEABED_WEIGHT_KEYS.has(p.key)) setLeagueDraftValue(p, p.defaultValue);
    }
    renderLeagueDetailView();
  });
  root.querySelector('[data-dwb-reset]')?.addEventListener('click', () => {
    for (const p of leaguesData.params) {
      if (p.subgroup === 'dw_bottles') setLeagueDraftValue(p, p.defaultValue);
    }
    renderLeagueDetailView();
  });
}

function updateDwVeinsLive(root) {
  const box = root.querySelector('[data-dw-veins]');
  if (!box) return;
  const ht = LHT();
  const vals = DW_SULPHUR_VEINS.map(v => {
    const p = leaguesData.params.find(x => x.key === v.key);
    return { ...v, p, val: p ? Math.max(0, getLeagueDraftValue(p)) : v.base };
  });
  const sum = vals.reduce((a, x) => a + x.val, 0);
  const avg = sum > 0 ? vals.reduce((a, x) => a + x.val * x.yield, 0) / sum : 95;
  const mult = (avg / 95).toFixed(2);
  let anyChanged = false;
  for (const x of vals) {
    const pct = sum > 0 ? (x.val / sum * 100) : 0;
    const shareEl = box.querySelector(`[data-dwvshare="${CSS.escape(x.key)}"]`);
    if (shareEl) shareEl.textContent = pct.toFixed(1).replace(/\.0$/, '') + '%';
    const tr = box.querySelector(`[data-dwvrow="${CSS.escape(x.key)}"]`);
    const ch = x.p && isLeagueParamChanged(x.p);
    if (ch) anyChanged = true;
    if (tr) {
      tr.classList.toggle('is-changed', !!ch);
      tr.classList.toggle('is-off', x.val <= 0);
    }
  }
  const avgEl = box.querySelector('[data-dwv-avg]');
  if (avgEl) avgEl.textContent = ht.dwVeinsAvg(avg.toFixed(1).replace(/\.0$/, ''), mult);
  box.querySelector('[data-dwv-warn]')?.classList.toggle('hidden', sum > 0);
  const rst = box.querySelector('[data-dwv-reset]');
  if (rst) rst.hidden = !anyChanged;
}

function updateDwSeabedLive(root) {
  const box = root.querySelector('[data-dw-seabed-weights]');
  if (!box) return;
  const params = leaguesData.params.filter(p => DW_SEABED_WEIGHT_KEYS.has(p.key));
  const total = DW_SUNKEN_ANCHOR_WEIGHT + params.reduce((a, p) => a + Math.max(0, getLeagueDraftValue(p)), 0);
  const anchorEl = box.querySelector('[data-dwsshare="sunken_loot"]');
  if (anchorEl) anchorEl.textContent = (total > 0 ? (DW_SUNKEN_ANCHOR_WEIGHT / total * 100) : 0).toFixed(1).replace(/\.0$/, '') + '%';
  let anyChanged = false;
  for (const p of params) {
    const val = Math.max(0, getLeagueDraftValue(p));
    const pct = total > 0 ? (val / total * 100) : 0;
    const shareEl = box.querySelector(`[data-dwsshare="${CSS.escape(p.key)}"]`);
    if (shareEl) shareEl.textContent = pct.toFixed(1).replace(/\.0$/, '') + '%';
    const ch = isLeagueParamChanged(p);
    if (ch) anyChanged = true;
    const tr = box.querySelector(`[data-dwsrow="${CSS.escape(p.key)}"]`);
    if (tr) {
      tr.classList.toggle('is-changed', ch);
      tr.classList.toggle('is-off', val <= 0);
    }
  }
  const rst = box.querySelector('[data-dws-reset]');
  if (rst) rst.hidden = !anyChanged;
}

function updateDwBottlesLive(root) {
  const box = root.querySelector('[data-dw-bottles]');
  if (!box) return;
  const ht = LHT();
  const params = leaguesData.params.filter(p => p.subgroup === 'dw_bottles');
  const total = params.reduce((a, p) => a + Math.max(0, getLeagueDraftValue(p)), 0);
  let anyChanged = false;
  for (const p of params) {
    const val = Math.max(0, getLeagueDraftValue(p));
    const pct = total > 0 ? (val / total * 100) : 0;
    const shareEl = box.querySelector(`[data-dwbshare="${CSS.escape(p.key)}"]`);
    if (shareEl) shareEl.textContent = pct.toFixed(2).replace(/\.?0+$/, '') + '%';
    const ch = isLeagueParamChanged(p);
    if (ch) anyChanged = true;
    const tr = box.querySelector(`[data-dwbrow="${CSS.escape(p.key)}"]`);
    if (tr) {
      tr.classList.toggle('is-changed', ch);
      tr.classList.toggle('is-off', val <= 0);
    }
  }
  const totEl = box.querySelector('[data-dwb-total]');
  if (totEl) totEl.textContent = ht.dwBottlesTotal(Math.round(total));
  box.querySelector('[data-dwb-warn]')?.classList.toggle('hidden', total > 0);
  const rst = box.querySelector('[data-dwb-reset]');
  if (rst) rst.hidden = !anyChanged;
}

function countDeepwaterAreaMatches(tab, q) {
  if (!q || !leaguesData?.params) return null;
  const query = q.trim().toLowerCase();
  if (!query) return null;
  if (tab.id === 'difficulty') {
    const hay = 'monster difficulty hp damage speed crit res сложность монстров здоровье урон скорость резисты deepwater глубоководье';
    return hay.includes(query) ? 1 : 0;
  }
  const params = getParamsForDetailTab('deepwater', tab);
  let hits = 0;
  for (const p of params) {
    const hay = `${p.key || ''} ${p.nameRu || ''} ${p.nameEn || ''} ${p.descRu || ''} ${p.descEn || ''}`.toLowerCase();
    if (hay.includes(query)) hits++;
  }
  return hits;
}

function applyDeepwaterSearchFilter(body, q) {
  if (!body) return;
  const query = (q || '').trim().toLowerCase();
  const rows = body.querySelectorAll('.lg-param, [data-dwvrow], [data-dwsrow], [data-dwbrow]');
  let visible = 0;
  rows.forEach(row => {
    if (!query) {
      row.hidden = false;
      visible++;
      return;
    }
    const key = row.getAttribute('data-lgkey') || row.getAttribute('data-dwvrow') || row.getAttribute('data-dwsrow') || row.getAttribute('data-dwbrow') || '';
    const p = leaguesData?.params?.find(x => x.key === key);
    const extra = p ? ` ${p.key} ${p.nameRu || ''} ${p.nameEn || ''} ${p.descRu || ''} ${p.descEn || ''}` : '';
    const hay = ((row.textContent || '') + extra).toLowerCase();
    const match = hay.includes(query);
    row.hidden = !match;
    if (match) visible++;
  });
  const emptyEl = body.querySelector('[data-dw-empty]');
  if (emptyEl) emptyEl.hidden = !query || visible > 0 || rows.length === 0;
}

function renderLeagueDetailView() {
  leaveActiveHubV14();
  if (typeof leaguesHubMirrors !== 'undefined') leaguesHubMirrors.unmountEmbeddedBreachTree();
  leaguesDetailStale = false;
  const host = $('lgDetailHost');
  if (!host || !leaguesData || !leaguesDraft || !leaguesActiveCard) return;
  const allGroups = getAllHubGroups();
  const grp = allGroups.find(g => g.id === leaguesActiveCard);
  if (!grp) {
    closeLeagueCard();
    return;
  }
  const seq = ++leaguesRenderSeq;
  const lt = LT();
  const ht = LHT();
  const spec = typeof leaguesHubMirrors !== 'undefined'
    ? leaguesHubMirrors.getCardSpec(grp.id)
    : { diffKey: null, innerTabs: [{ id: 'map', labelKey: 'tabMap', kind: 'map' }], related: [] };
  leaguesActiveInner = resolveValidInnerTab(grp.id, leaguesActiveInner);
  const activeTab = spec.innerTabs.find(t => t.id === leaguesActiveInner) || spec.innerTabs[0];
  const grpName = lang === 'en' ? grp.nameEn : grp.nameRu;
  const grpDesc = lang === 'en' ? grp.descEn : grp.descRu;
  const aggCount = countGroupAggregatedEdits(grp.id);

  const jumpOptions = allGroups.map(g => {
    const n = lang === 'en' ? g.nameEn : g.nameRu;
    return `<option value="${esc(g.id)}" ${g.id === grp.id ? 'selected' : ''}>${esc(n)}</option>`;
  }).join('');

  const innerTabsHtml = spec.innerTabs.map(t => {
    const c = countDetailTabEdits(grp.id, t);
    const active = t.id === activeTab.id;
    const btnIdAttr = (grp.id === 'global_maps' && t.id === 'modules')
      ? ' id="v1412Btn"'
      : (grp.id === 'global_maps' && t.id === 'kirac')
        ? ' id="v1438Btn"'
        : (grp.id === 'shrine' && t.id === 'combinations')
          ? ' id="v1440Btn"'
          : (grp.id === 'settlers' && t.id === 'native')
            ? ' id="v1413Btn"'
            : (grp.id === 'delirium' && t.id === 'simulacrum')
              ? ' id="v1415Btn"'
              : (grp.id === 'sanctum' && t.id === 'formulas')
                ? ' id="v1417Btn"'
                : (t.id === 'calculations')
                  ? ' id="v1418Btn"'
                  : (grp.id === 'mercenary' && t.id === 'trarthus')
                    ? ' id="v1439Btn"'
                    : '';
    return `<button type="button"${btnIdAttr} class="lg-inner-tab${active ? ' active' : ''}" data-lg-inner="${esc(t.id)}" aria-pressed="${active}">
      <span>${esc(ht[t.labelKey] || t.id)}</span>
      ${c > 0 ? `<span class="lg-inner-cnt">${c}</span>` : ''}
    </button>`;
  }).join('');

  host.innerHTML = `<div class="lg-detail-shell" data-lg-group="${esc(grp.id)}">
    <div class="card lg-detail-header">
      <div class="lg-detail-top">
        <div class="lg-detail-nav">
          <button type="button" class="btn-sm lg-back-btn" data-lg-back="1">${esc(ht.backAll)}</button>
          <select class="input-sm lg-card-jump" data-lg-jump-card="1" aria-label="${esc(lt.pageTitle)}">${jumpOptions}</select>
        </div>
        <div class="lg-detail-actions">
          <span class="badge${aggCount > 0 ? ' ok' : ''}" data-lg-detail-badge="1">${esc(aggCount > 0 ? lt.activeBadge(aggCount) : lt.vanillaBadge)}</span>
          <button type="button" class="btn-sm danger" data-lg-reset-card="1">${esc(ht.resetLeague)}</button>
        </div>
      </div>
      <div class="lg-detail-identity">
        <span class="lg-group-ico" aria-hidden="true">${leagueGroupIcon(grp.id)}</span>
        <div>
          <h3>${esc(grpName)}</h3>
          <div class="lg-rule-hint">${esc(grpDesc)}</div>
        </div>
      </div>
      ${spec.innerTabs.length > 1 ? `<div class="lg-detail-tabs">${innerTabsHtml}</div>` : ''}
    </div>
    <div class="lg-detail-body" data-lg-detail-body="1"></div>
    ${typeof leaguesHubMirrors !== 'undefined' ? leaguesHubMirrors.renderRelatedBar(grp.id) : ''}
  </div>`;

  if (grp.id === 'deepwater') {
    const bodyRef = host.querySelector('[data-lg-detail-body]');
    if (bodyRef && bodyRef.parentNode) {
      const dwBar = document.createElement('div');
      dwBar.className = 'bsu-dw-toolbar';
      dwBar.id = 'v1416Toolbar';

      const searchRow = document.createElement('div');
      searchRow.className = 'bsu-filter-bar';
      const searchInp = document.createElement('input');
      searchInp.id = 'v1416Search';
      searchInp.type = 'search';
      searchInp.placeholder = lt.dwSearchPh;
      searchInp.setAttribute('aria-label', lt.dwSearchPh);
      searchInp.value = deepwaterSearchQuery;
      searchRow.append(searchInp);

      const areaRow = document.createElement('div');
      areaRow.className = 'bsu-dw-areas';
      areaRow.id = 'v1416Areas';

      const paintDwChips = () => {
        areaRow.replaceChildren();
        for (const tabSpec of spec.innerTabs) {
          const edits = countDetailTabEdits('deepwater', tabSpec);
          const matches = countDeepwaterAreaMatches(tabSpec, deepwaterSearchQuery);
          const chip = document.createElement('button');
          chip.type = 'button';
          chip.className = 'bsu-dw-area-chip' + (tabSpec.id === activeTab.id ? ' active' : '') + (edits > 0 ? ' has-edits' : '');
          chip.dataset.dwArea = tabSpec.id;
          chip.textContent = lt.dwAreaEdits(ht[tabSpec.labelKey] || tabSpec.id, edits, matches);
          chip.onclick = () => openLeagueCard('deepwater', tabSpec.id);
          areaRow.append(chip);
        }
      };
      paintDwChips();

      searchInp.oninput = () => {
        deepwaterSearchQuery = searchInp.value || '';
        paintDwChips();
        applyDeepwaterSearchFilter(bodyRef, deepwaterSearchQuery);
      };

      dwBar.append(searchRow, areaRow);
      bodyRef.parentNode.insertBefore(dwBar, bodyRef);
    }
  }

  host.querySelector('[data-lg-back]')?.addEventListener('click', () => closeLeagueCard());
  const jumpSel = host.querySelector('[data-lg-jump-card]');
  if (jumpSel) jumpSel.onchange = () => openLeagueCard(jumpSel.value);
  host.querySelectorAll('[data-lg-inner]').forEach(btn => {
    btn.onclick = () => openLeagueCard(grp.id, btn.dataset.lgInner);
  });
  host.querySelector('[data-lg-reset-card]')?.addEventListener('click', async () => {
    if (!(await bsConfirm(ht.confirmResetLeague(grpName)))) return;
    for (const p of leaguesData.params) {
      if (p.groupId === grp.id) setLeagueDraftValue(p, p.defaultValue);
    }
    if (grp.id === 'breach') resetWombgiftsDraft();
    if (typeof leaguesHubMirrors !== 'undefined') await leaguesHubMirrors.resetCardLinkedDomains(grp.id);
    renderLeagueDetailView();
    toast(ht.toastLeagueReset(grpName));
  });
  if (typeof leaguesHubMirrors !== 'undefined') leaguesHubMirrors.wireRelatedBar(host, grp.id);

  const body = host.querySelector('[data-lg-detail-body]');
  const tokenCheck = () => seq === leaguesRenderSeq && leaguesActiveCard === grp.id && leaguesActiveInner === activeTab.id;

  if (activeTab.kind === 'mirror_breach_tree' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderBreachTreeMirror(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_affliction' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderAfflictionMirror(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_harvest' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderClassicHarvestMirror(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_delve_pools' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderDelvePoolsMirror(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_synthesis' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderSynthesisMirror(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_lab_orb' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderLabOrbMirror(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_cadiro' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderCadiroMirror(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_mirage' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderMirageMirror(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_valdo' && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderValdoMirror(body, tokenCheck);
  } else if (activeTab.kind === 'v14_modules' && typeof v14Modules !== 'undefined') {
    v14Modules.renderGlobalModulesTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_settlers_native' && typeof v14Settlers !== 'undefined') {
    v14Settlers.renderSettlersTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_wildwood_native' && typeof v14Settlers !== 'undefined') {
    v14Settlers.renderWildwoodTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_shrine_evolution' && typeof v14Settlers !== 'undefined') {
    v14Settlers.renderShrineEvolutionTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_waves' && typeof v14Waves !== 'undefined') {
    v14Waves.renderTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_sanctum' && typeof v14Sanctum !== 'undefined') {
    v14Sanctum.renderTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_encounters' && typeof v14Encounters !== 'undefined') {
    const host = grp.id === 'settlers' ? window.bsTargeted.shipping(body) : body;
    if (grp.id === 'settlers') window.bsPolish?.shipping(body, host);
    v14Encounters.renderTab(host, activeTab.encounterLeague || grp.id, tokenCheck);
  } else if (activeTab.kind === 'v14_tempest' && typeof v14Tempest !== 'undefined') {
    v14Tempest.renderTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_kirac' && typeof v14Kirac !== 'undefined') {
    v14Kirac.renderTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_shrines' && typeof v14Shrines !== 'undefined') {
    v14Shrines.renderTab(body, tokenCheck);
  } else if (activeTab.kind === 'v14_mercenaries' && typeof v14Mercenaries !== 'undefined') {
    v14Mercenaries.renderTab(body, tokenCheck);
  } else if (activeTab.kind === 'mirror_difficulty' && spec.diffKey && typeof leaguesHubMirrors !== 'undefined') {
    leaguesHubMirrors.renderDifficultyMirror(body, spec.diffKey, tokenCheck);
  } else if (activeTab.kind === 'wildwood_spawn') {
    const params = getParamsForDetailTab(grp.id, activeTab);
    const forceParam = params.find(p => p.key === 'wildwood_force');
    const restParams = params.filter(p => p.key !== 'wildwood_force');
    body.innerHTML = `<div data-ww-spawn-slot="1"></div>
      <div class="card lg-card"><div class="lg-param-list">${restParams.map(renderParamRowHtml).join('')}</div></div>`;
    wireParamControls(body);
    if (typeof leaguesHubMirrors !== 'undefined') {
      leaguesHubMirrors.renderWildwoodSpawnBlock(body.querySelector('[data-ww-spawn-slot]'), forceParam, () => refreshLeagueHubBadges(), tokenCheck);
    }
  } else if (activeTab.kind === 'faridun_map') {
    const params = getParamsForDetailTab(grp.id, activeTab);
    body.innerHTML = `<div data-mr-banner-slot="1"></div>
      <div class="card lg-card"><div class="lg-param-list">${params.map(renderParamRowHtml).join('')}</div></div>`;
    wireParamControls(body);
    if (typeof leaguesHubMirrors !== 'undefined') {
      leaguesHubMirrors.renderMirageStatusBanner(body.querySelector('[data-mr-banner-slot]'), tokenCheck);
    }
  } else if (activeTab.kind === 'breach_wombgifts') {
    const params = getParamsForDetailTab(grp.id, activeTab);
    body.innerHTML = `<div class="card lg-card">
      <div class="lg-param-list">${params.map(renderParamRowHtml).join('')}</div>
      ${renderWombSubBlockHtml()}
    </div>`;
    wireParamControls(body);
  } else if (activeTab.kind === 'dw_dive') {
    const params = getParamsForDetailTab(grp.id, activeTab);
    const sulphurMultParam = params.find(p => p.key === 'dw_sulphur_mult');
    const veinParams = params.filter(p => DW_SULPHUR_SHARE_KEYS.has(p.key));
    const otherParams = params.filter(p => p.key !== 'dw_sulphur_mult' && !DW_SULPHUR_SHARE_KEYS.has(p.key));
    body.innerHTML = `<div class="card lg-card">
      <div class="lg-param-list">${sulphurMultParam ? renderParamRowHtml(sulphurMultParam) : ''}</div>
      ${renderDwSulphurVeinsBoxHtml(veinParams)}
      <div class="lg-param-list">${otherParams.map(renderParamRowHtml).join('')}</div>
    </div>`;
    wireParamControls(body);
  } else if (activeTab.kind === 'dw_seabed') {
    const params = getParamsForDetailTab(grp.id, activeTab);
    const generalParams = params.filter(p => !DW_SEABED_WEIGHT_KEYS.has(p.key) && p.subgroup !== 'dw_bottles');
    const weightParams = params.filter(p => DW_SEABED_WEIGHT_KEYS.has(p.key));
    const bottleParams = params.filter(p => p.subgroup === 'dw_bottles');
    body.innerHTML = `<div class="card lg-card">
      <div class="lg-param-list">${generalParams.map(renderParamRowHtml).join('')}</div>
      ${renderDwSeabedWeightsBoxHtml(weightParams)}
      ${renderDwBottlesBoxHtml(bottleParams)}
    </div>`;
    wireParamControls(body);
  } else {
    const params = getParamsForDetailTab(grp.id, activeTab);
    const settlersBanner = activeTab.kind === 'settlers_map'
      ? `<div class="card lg-mirror-card lg-settlers-exchange">
          <div class="lg-mirror-head">
            <div class="lg-mirror-title-row"><h4>${esc(ht.settlersBannerTitle)}</h4></div>
            <button type="button" class="btn-sm primary" data-lg-jump="faustus">${esc(ht.openFaustus)}</button>
          </div>
          <div class="lg-rule-hint">${esc(ht.settlersBannerBody)}</div>
        </div>`
      : '';
    body.innerHTML = `<div class="card lg-card"><div class="lg-param-list">${params.map(renderParamRowHtml).join('')}</div></div>${settlersBanner}`;
    wireParamControls(body);
    body.querySelector('[data-lg-jump="faustus"]')?.addEventListener('click', () => {
      switchTab('gamba');
      if (typeof switchGambaSubTab === 'function') switchGambaSubTab('faustus');
    });
  }

  if (grp.id === 'deepwater' && activeTab.kind !== 'mirror_difficulty') {
    const emptyNote = document.createElement('div');
    emptyNote.className = 'muted';
    emptyNote.dataset.dwEmpty = '1';
    emptyNote.textContent = lt.dwNoMatches;
    emptyNote.hidden = true;
    body.append(emptyNote);
    if (deepwaterSearchQuery) applyDeepwaterSearchFilter(body, deepwaterSearchQuery);
  }

  if (leaguesPendingFocus) {
    const sel = leaguesPendingFocus;
    leaguesPendingFocus = null;
    requestAnimationFrame(() => {
      if (!tokenCheck()) return;
      const target = host.querySelector(sel);
      if (target) {
        const box = target.closest('.lg-param, .lg-womb-box, .lg-dw-section-box, .lg-mirror-card, .v14-card') || target;
        if (typeof highlightTargetElement === 'function') highlightTargetElement(box);
        else box.scrollIntoView?.({ behavior: 'smooth', block: 'center' });
        if (target.matches?.('h2[tabindex]')) {
          try { target.focus({ preventScroll: true }); } catch {}
        }
      }
    });
  }
}

// ---- Custom Map Stats ----
async function searchLeagueMapStats(q) {
  const current = leaguesStatSearchRequests.begin();
  const res = await apiRequest(`/api/leagues/stats/search?q=${encodeURIComponent(q || '')}&limit=60`, { cache: 'no-store' }, current);
  if (!current() || !res.ok) return;
  const data = res.data;
  leaguesStatSearchResults = data.items || [];
  renderLeaguesStatSearchResults();
}

function renderLeaguesStatSearchResults() {
  const box = $('lgCustomSearchResults');
  if (!box) return;
  const lt = LT();
  if (!leaguesStatSearchResults.length) {
    box.innerHTML = `<div class="lg-custom-no-match">${esc(lt.customNoMatch)}</div>`;
    return;
  }
  box.innerHTML = leaguesStatSearchResults.map(s => `
    <div class="lg-custom-res-row">
      <div class="lg-custom-res-key">
        <code class="lg-custom-code">${esc(s.statKey)}</code>
        <span class="lg-custom-id">#${s.statId}</span>
      </div>
      <button type="button" class="btn-sm" data-lgpickid="${s.statId}" data-lgpickkey="${esc(s.statKey)}">${esc(lt.customAdd)}</button>
    </div>`).join('');

  box.querySelectorAll('[data-lgpickid]').forEach(btn => {
    btn.onclick = () => {
      const statId = Number(btn.dataset.lgpickid);
      const statKey = btn.dataset.lgpickkey;
      if (!validNumbers([$('lgCustomVal')])) return;
      const val = $('lgCustomVal').valueAsNumber;
      const comment = ($('lgCustomComment')?.value || '').trim();
      addCustomLeagueStat(statId, statKey, val, comment);
    };
  });
}

function addCustomLeagueStat(statId, statKey, value, comment) {
  if (!leaguesDraft || !statId) return;
  const lt = LT();
  if (value === 0) return toast(lt.nonZero);
  const existing = leaguesDraft.customMapStats.find(x => x.statId === statId);
  if (existing) {
    toast(lt.toastDup);
    return;
  }
  leaguesDraft.customMapStats.push({ statId, statKey, value, comment: comment || '' });
  updateLeaguesSummaryBadges();
  renderLeaguesCustomList();
  notifyLeaguesDraft();
  toast(lt.toastAdded);
}

function renderLeaguesCustomList() {
  const body = $('lgCustomBody');
  const empty = $('lgCustomEmpty');
  if (!body || !empty || !leaguesDraft) return;
  const list = leaguesDraft.customMapStats || [];
  empty.classList.toggle('hidden', list.length > 0);
  body.closest('table').classList.toggle('hidden', list.length === 0);
  body.innerHTML = list.map((x, idx) => `
    <tr>
      <td><code class="lg-custom-code">${esc(x.statKey)}</code> <span class="lg-custom-id">#${x.statId}</span></td>
      <td class="lg-custom-td-val"><input type="number" min="-100000" max="100000" step="1" class="input-sm lg-custom-inp-full" data-lgcval="${idx}" value="${x.value}"></td>
      <td><input type="text" class="input-sm lg-custom-inp-full" data-lgcnote="${idx}" value="${esc(x.comment || '')}"></td>
      <td class="lg-custom-td-del"><button type="button" class="btn-sm danger" data-lgcdel="${idx}" aria-label="${esc(LT().removeStat)}" title="${esc(LT().removeStat)}">×</button></td>
    </tr>`).join('');

  body.querySelectorAll('[data-lgcval]').forEach(inp => {
    inp.onchange = () => {
      const i = Number(inp.dataset.lgcval);
      if (leaguesDraft.customMapStats[i]) {
        if (!validNumbers([inp])) return;
        leaguesDraft.customMapStats[i].value = inp.valueAsNumber;
        updateLeaguesSummaryBadges();
        notifyLeaguesDraft();
      }
    };
  });
  body.querySelectorAll('[data-lgcnote]').forEach(inp => {
    inp.onchange = () => {
      const i = Number(inp.dataset.lgcnote);
      if (leaguesDraft.customMapStats[i]) {
        leaguesDraft.customMapStats[i].comment = inp.value;
        notifyLeaguesDraft();
      }
    };
  });
  body.querySelectorAll('[data-lgcdel]').forEach(btn => {
    btn.onclick = () => {
      const i = Number(btn.dataset.lgcdel);
      leaguesDraft.customMapStats.splice(i, 1);
      updateLeaguesSummaryBadges();
      renderLeaguesCustomList();
      notifyLeaguesDraft();
    };
  });
}

function applyLeaguesQuickTemplate(kind) {
  if (!leaguesDraft) return;
  const lt = LT();
  if (kind === 'clear') {
    leaguesDraft.values = {};
    leaguesDraft.customMapStats = [];
    leaguesDraft.wombgifts = { ignoreDropLevel: false, types: {} };
    renderLeaguesAll();
    notifyLeaguesDraft();
    toast(lt.toastQuick(lt.qClearAll));
    return;
  }

  leaguesDraft.enabled = true;
  if (kind === 'coop') {
    leaguesDraft.values = {
      global_league_add_chance: 15,
      sys_pack_density: 1.25,
      sys_pack_size: 1.25,
      sys_gold_mult: 1.5,
      sys_xp_mult: 1.5,
      atlas_iiq: 30,
      atlas_pack_size: 15,
      harvest_lifeforce: 50,
      breach_hiveblood: 50,
      exp_artifacts: 50,
      deli_splinters: 50,
      ritual_tribute_map: 50,
      delve_sulphite_pct: 50,
      settlers_ore_found: 50,
      settlers_cb_ore_mult: 1.5,
      settlers_cb_boss_mult: 1.5,
    };
    renderLeaguesAll();
    notifyLeaguesDraft();
    toast(lt.toastQuick(lt.qCoop));
  } else if (kind === 'abundance') {
    leaguesDraft.values = {
      global_league_add_chance: 35,
      sb_chance: 60,
      sb_extra: 3,
      shrine_chance: 50,
      shrine_extra: 2,
      exile_chance: 100,
      exile_extra: 2,
      torment_chance: 45,
      torment_extra: 2,
      harvest_chance_flat: 40,
      breach_chance_flat: 40,
      exp_chance: 40,
      legion_chance: 40,
      blight_chance: 40,
      abyss_chance: 40,
      deli_chance: 40,
      ritual_chance: 40,
      essence_chance: 60,
      essence_extra_monoliths: 2,
      beyond_chance: 50,
      harb_force: 1,
      harb_extra: 2,
      heist_cache_chance: 40,
      settlers_ore_chance: 50,
      merc_chance: 50,
    };
    renderLeaguesAll();
    notifyLeaguesDraft();
    toast(lt.toastQuick(lt.qAbundance));
  }
}

async function saveLeagues(opts = null) {
  if (!leaguesDraft) return false;
  const panel = $('panelLeagues');
  if (panel && typeof validNumbers === 'function' && !validNumbers(panel.querySelectorAll('input[type="number"]:not(#lgCustomVal)'))) return false;
  const payload = {
    enabled: !!leaguesDraft.enabled,
    applyToNonAtlasMaps: !!leaguesDraft.applyToNonAtlasMaps,
    values: leaguesDraft.values || {},
    customMapStats: (leaguesDraft.customMapStats || []).filter(x => x.statId && x.value !== 0),
    wombgifts: leaguesDraft.wombgifts || { ignoreDropLevel: false, types: {} }
  };
  const headers = { 'Content-Type': 'application/json' };
  if (opts?.skipRevision) headers['X-BS-Skip-Revision'] = '1';
  const res = await apiRequest('/api/leagues/save', {
    method: 'POST',
    headers,
    body: JSON.stringify(payload)
  });
  if (!res.ok) return false;
  const j = res.data;
  if (j.state) {
    const prevGroups = leaguesData?.groups || [];
    const prevParams = leaguesData?.params || [];
    const prevWomb = leaguesData?.wombgiftCatalog;
    leaguesData = {
      ...j.state,
      groups: (j.state.groups && j.state.groups.length) ? j.state.groups : prevGroups,
      params: (j.state.params && j.state.params.length) ? j.state.params : prevParams,
      wombgiftCatalog: (j.state.wombgiftCatalog && j.state.wombgiftCatalog.length) ? j.state.wombgiftCatalog : prevWomb
    };
    leaguesSaved = cloneLeaguesConfig(leaguesData.config);
    leaguesDraft = cloneLeaguesConfig(leaguesData.config);
    if (typeof studioNav !== 'undefined') studioNav.baseline('leagues');
  } else {
    leaguesSaved = cloneLeaguesConfig(payload);
    leaguesDraft = cloneLeaguesConfig(payload);
    if (typeof studioNav !== 'undefined') studioNav.baseline('leagues');
  }
  renderLeaguesAll();
  if (typeof bsSync !== 'undefined') bsSync.notify('leagues', 'saved', 'leagues');
  if (!opts?.silentToast && typeof toast === 'function') toast(LT().toastSaved);
  return true;
}

async function resetLeagues() {
  if (!(await bsConfirm(LT().confirmReset))) return;
  const res = await apiRequest('/api/leagues/reset', { method: 'POST' });
  if (!res.ok) return;
  const j = res.data;
  if (j.state) {
    const prevGroups = leaguesData?.groups || [];
    const prevParams = leaguesData?.params || [];
    const prevWomb = leaguesData?.wombgiftCatalog;
    leaguesData = {
      ...j.state,
      groups: (j.state.groups && j.state.groups.length) ? j.state.groups : prevGroups,
      params: (j.state.params && j.state.params.length) ? j.state.params : prevParams,
      wombgiftCatalog: (j.state.wombgiftCatalog && j.state.wombgiftCatalog.length) ? j.state.wombgiftCatalog : prevWomb
    };
    leaguesSaved = cloneLeaguesConfig(leaguesData.config);
    leaguesDraft = cloneLeaguesConfig(leaguesData.config);
    if (typeof studioNav !== 'undefined') studioNav.baseline('leagues');
  }
  renderLeaguesAll();
  if (typeof bsSync !== 'undefined') bsSync.notify('leagues', 'saved', 'leagues');
  toast(LT().toastReset);
}

function applyLangLeagues() {
  const lt = LT();
  const set = (id, txt) => { if ($(id)) $(id).textContent = txt; };
  set('lblLgPageTitle', lt.pageTitle);
  set('lblLgPageSub', lt.pageSub);
  set('btnSaveLeagues', lt.btnSave);
  set('btnResetLeagues', lt.btnReset);
  set('lblLgEnabled', lt.masterLabel);
  set('lblLgNonAtlas', lt.nonAtlasLabel);
  set('hlpLgNonAtlas', lt.nonAtlasHint);
  set('lblLgQuick', lt.quickLabel);
  set('btnLgQuickCoop', lt.qCoop);
  set('btnLgQuickAbundance', lt.qAbundance);
  set('btnLgQuickClear', lt.qClearAll);
  set('lgSubBtnAll', lt.subAll);
  set('lgSubBtnMapsCore', lt.subMapsCore);
  set('lgSubBtnLeagues', lt.subLeagues);
  set('lgSubBtnEndgame', lt.subEndgame);
  set('lgSubBtnChanged', lt.subChanged);
  set('lgSubBtnCustom', lt.subCustom);
  set('lblLgCustomTitle', lt.customTitle);
  set('lblLgCustomSub', lt.customSub);
  set('lgCustomEmpty', lt.customEmpty);
  set('thLgCustomStat', lt.thStat);
  set('thLgCustomVal', lt.thVal);
  set('thLgCustomNote', lt.thNote);
  if ($('lgLeagueFilter')) $('lgLeagueFilter').placeholder = lt.filterPh;
  if ($('lgCustomSearch')) $('lgCustomSearch').placeholder = lt.customSearchPh;
  if ($('lgCustomVal')) $('lgCustomVal').placeholder = lt.customValPh;
  if ($('lgCustomComment')) $('lgCustomComment').placeholder = lt.customNotePh;
  if (typeof leaguesHubMirrors !== 'undefined') leaguesHubMirrors.unmountEmbeddedBreachTree();
  updateLeaguesSummaryBadges();
  if (leaguesLoaded) {
    if (!isLeaguesPanelVisible()) {
      leaguesDetailStale = true;
    } else if (leaguesActiveCard) {
      renderLeagueDetailView();
    } else {
      renderLeagueHubGrid();
    }
    renderLeaguesStatSearchResults();
    document.querySelectorAll('[data-lgcdel]').forEach(btn => {
      btn.title = lt.removeStat;
      btn.setAttribute('aria-label', lt.removeStat);
    });
  }
}

function wireLeaguesSyncSubscriptions() {
  if (leaguesSyncWired || typeof bsSync === 'undefined') return;
  leaguesSyncWired = true;
  const origin = typeof leaguesHubMirrors !== 'undefined' ? leaguesHubMirrors.ORIGIN : 'leagues-hub';
  const onLinkedChange = payload => {
    if (!leaguesLoaded) return;
    if (!isLeaguesPanelVisible()) {
      leaguesDetailStale = true;
      updateLeaguesSummaryBadges();
      return;
    }
    if (leaguesActiveCard) {
      if (payload.kind === 'loaded') {
        refreshLeagueHubBadges();
        return;
      }
      if (leaguesActiveCard === 'breach' && leaguesActiveInner === 'breach_tree' && payload.domain === 'trees.breach'
          && typeof leaguesHubMirrors !== 'undefined' && $('lgDetailHost')?.querySelector('.lg-breach-graph-host canvas')) {
        leaguesHubMirrors.syncBreachTreeMirrorInPlace($('lgDetailHost'), payload.kind);
        refreshLeagueHubBadges();
        return;
      }
      if ((payload.domain === 'v14.modules' || payload.domain === 'v14.waves' || payload.domain === 'v14.sanctum' || payload.domain === 'v14.encounters' || payload.domain === 'v14.tempest' || payload.domain === 'v14.kirac' || payload.domain === 'v14.shrines' || payload.domain === 'v14.mercenaries') && payload.kind === 'draft') {
        refreshLeagueHubBadges();
        return;
      }
      const domains = typeof leaguesHubMirrors !== 'undefined' ? leaguesHubMirrors.getCardDomains(leaguesActiveCard) : ['leagues'];
      if (domains.includes(payload.domain)) {
        renderLeagueDetailView();
      } else {
        refreshLeagueHubBadges();
      }
    } else if (leaguesActiveSub !== 'custom') {
      renderLeagueHubGrid();
    }
  };
  for (const domain of ['affliction', 'trees.breach', 'crafting', 'difficulty', 'lab_orb', 'cadiro', 'mirage', 'gamba.valdo', 'v14.modules', 'v14.waves', 'v14.sanctum', 'v14.encounters', 'v14.tempest', 'v14.kirac', 'v14.shrines', 'v14.mercenaries']) {
    bsSync.subscribe(domain, onLinkedChange, origin);
  }
}

function wireLeaguesEvents() {
  if ($('btnSaveLeagues')) $('btnSaveLeagues').onclick = () => {
    if (typeof studioNav !== 'undefined') studioNav.save('leagues');
    else saveLeagues();
  };
  if ($('btnResetLeagues')) $('btnResetLeagues').onclick = resetLeagues;
  studioNav.register('leagues', {
    save: saveLeagues,
    discard: discardLeagues,
    linkedDomains: () => ['v14.modules', 'v14.waves', 'v14.sanctum', 'v14.encounters', 'v14.tempest', 'v14.kirac', 'v14.shrines', 'v14.mercenaries', 'leagues', 'affliction', 'trees.breach', 'crafting', 'difficulty', 'lab_orb', 'cadiro', 'mirage', 'gamba.valdo']
  });
  wireLeaguesSyncSubscriptions();
  if ($('lgEnabled')) {
    $('lgEnabled').onchange = () => {
      if (!leaguesDraft) return;
      leaguesDraft.enabled = $('lgEnabled').checked;
      updateLeaguesSummaryBadges();
      notifyLeaguesDraft();
    };
  }
  if ($('lgNonAtlas')) {
    $('lgNonAtlas').onchange = () => {
      if (!leaguesDraft) return;
      leaguesDraft.applyToNonAtlasMaps = $('lgNonAtlas').checked;
      notifyLeaguesDraft();
    };
  }
  if ($('btnLgQuickCoop')) $('btnLgQuickCoop').onclick = () => applyLeaguesQuickTemplate('coop');
  if ($('btnLgQuickAbundance')) $('btnLgQuickAbundance').onclick = () => applyLeaguesQuickTemplate('abundance');
  if ($('btnLgQuickClear')) $('btnLgQuickClear').onclick = () => applyLeaguesQuickTemplate('clear');

  document.querySelectorAll('#lgSubtabs .subtab').forEach(btn => {
    btn.onclick = () => switchLeaguesSub(btn.dataset.lgsub, { fromUser: true });
  });

  if ($('lgLeagueFilter')) {
    $('lgLeagueFilter').oninput = e => {
      leaguesFilterText = e.target.value || '';
      if (!leaguesActiveCard) renderLeagueHubGrid();
    };
  }
  if ($('lgCustomSearch')) {
    $('lgCustomSearch').oninput = e => {
      const q = e.target.value || '';
      leaguesStatSearchRequests.schedule(() => searchLeagueMapStats(q), 180);
    };
  }
}

if (typeof window !== 'undefined') {
  window.openLeagueCard = openLeagueCard;
  window.closeLeagueCard = closeLeagueCard;
  window.getOpenLeagueCard = getOpenLeagueCard;
  window.getLeagueParamInnerTab = getLeagueParamInnerTab;
  window.restoreLeaguesRoute = restoreLeaguesRoute;
  window.refreshLeagueHubBadges = refreshLeagueHubBadges;
  window.onLeaguesTabShown = onLeaguesTabShown;
}

if (typeof bsSync !== 'undefined') {
  bsSync.register('leagues', {
    view: 'leagues',
    ensureLoaded: () => (leaguesLoaded && leaguesDraft) ? Promise.resolve(true) : loadLeagues(),
    isLoaded: () => !!leaguesLoaded && !!leaguesDraft,
    getDraft: () => leaguesDraft,
    getSaved: () => leaguesSaved,
    applyExternal: () => { renderLeaguesAll(); },
    save: opts => saveLeagues(opts),
    discard: opts => discardLeagues(opts),
    dirtyCount: () => leaguesDirtyCount(),
    isDirty: () => leaguesDirtyCount() > 0,
    countActive: groupId => countLeaguesActiveByGroup(groupId)
  });
}
