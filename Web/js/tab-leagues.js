// ===== TAB 11: LEAGUE MECHANICS =====
let leaguesLoaded = false;
let leaguesData = null; // { config, groups, params, activeCount, activeGroupsCount }
let leaguesDraft = null; // editable copy of config: { enabled, applyToNonAtlasMaps, values: {}, customMapStats: [] }
let leaguesActiveSub = 'maps_core';
let leaguesFilterText = '';
let leaguesOnlyChanged = false;
const leaguesStatSearchRequests = latestRequest();
let leaguesStatSearchResults = [];

const LEAGUES_I18N = {
  ru: {
    pageTitle: 'Лиговые механики',
    pageSub: 'Свойства карт действуют на обычных картах Атласа (исключая уникальные карты, босс-арены и отдельные сублокации). +N требует подтверждённой встречи. Серверные настройки действуют глобально.',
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
    subMapsCore: 'Карты и базовые встречи',
    subLeagues: 'Лиги на картах',
    subEndgame: 'Delve и Settlers',
    subCustom: 'Свойства карт',
    filterPh: 'Поиск по лиге, параметру или ключу',
    onlyChanged: 'Только изменённые',
    activeBadge: n => `Правок: ${n}`,
    vanillaBadge: 'Базовые',
    defaultLbl: 'База',
    vanillaBase: 'По умолч.',
    resetParam: 'Сбросить',
    endgameNoteTitle: 'Какие правила можно менять',
    endgameNoteBody: 'Здесь доступны настройки карт и сервера для Delve и Settlers. Фиксированные таймеры и правила Sanctum в эту группу не входят.',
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
  },
  en: {
    pageTitle: 'League Mechanics',
    pageSub: 'Map modifiers apply to regular Atlas maps (excluding unique maps, boss arenas, and separate subareas). +N requires a confirmed encounter. Server settings apply globally.',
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
    subMapsCore: 'Maps & Core',
    subLeagues: 'Map Leagues',
    subEndgame: 'Delve & Settlers',
    subCustom: 'Custom Map Stats',
    filterPh: 'Search by league, parameter or key',
    onlyChanged: 'Modified only',
    activeBadge: n => `Edits: ${n}`,
    vanillaBadge: 'Default',
    defaultLbl: 'Base',
    vanillaBase: 'Default',
    resetParam: 'Reset',
    endgameNoteTitle: 'Supported settings',
    endgameNoteBody: 'These map and server settings affect Delve and Settlers. Fixed phase timers and Sanctum rules are outside this group.',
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
  }
};

function LT() { return LEAGUES_I18N[lang] || LEAGUES_I18N.ru; }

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
  expedition: lgSvg('<circle cx="12" cy="13" r="6"/><path d="M12 7V4M12 4l2.5-1.5M7 10l-2-2M17 10l2-2"/>'),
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
  settlers: lgSvg('<path d="M3 18h18M5 18v-6l4-3 4 3v6M13 18v-8l3-2 3 2v8"/>')
};
function leagueGroupIcon(id) { return LG_GROUP_SVG[id] || LG_GROUP_SVG.global_maps; }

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
    }))
  };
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
}

function countLeaguesDraftChanges() {
  if (!leaguesData || !leaguesDraft) return 0;
  let n = 0;
  for (const p of leaguesData.params) {
    if (isLeagueParamChanged(p)) n++;
  }
  n += (leaguesDraft.customMapStats || []).filter(x => x.statId && x.value !== 0).length;
  return n;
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
  if (typeof renderStudioChangeBadges === 'function') renderStudioChangeBadges();
}

async function loadLeagues() {
  const res = await apiRequest('/api/leagues/state', { cache: 'no-store' });
  if (!res.ok) return;
  leaguesData = res.data;
  leaguesDraft = cloneLeaguesConfig(leaguesData.config);
  studioNav.baseline('leagues');
  leaguesLoaded = true;
  renderLeaguesAll();
  if (leaguesActiveSub === 'custom' && leaguesStatSearchResults.length === 0) {
    searchLeagueMapStats($('lgCustomSearch')?.value || '');
  }
}

function switchLeaguesSub(sub, opts = {}) {
  const valid = document.querySelector(`#lgSubtabs [data-lgsub="${CSS.escape(String(sub || ''))}"]`) ? sub : 'maps_core';
  leaguesActiveSub = valid;
  if (opts.persist !== false && typeof bsStorage !== 'undefined') bsStorage.setSubtab('bs_admin_subtabs', 'leagues', valid);
  document.querySelectorAll('#lgSubtabs .subtab').forEach(b => b.classList.toggle('active', b.dataset.lgsub === valid));
  $('lgSubMapsCore').classList.toggle('hidden', valid !== 'maps_core');
  $('lgSubLeagues').classList.toggle('hidden', valid !== 'leagues');
  $('lgSubEndgame').classList.toggle('hidden', valid !== 'endgame');
  $('lgSubCustom').classList.toggle('hidden', valid !== 'custom');
  $('lgFilterBar')?.classList.toggle('hidden', valid === 'custom');
  if (valid === 'custom' && leaguesLoaded && !opts.skipLoad && leaguesStatSearchResults.length === 0) {
    searchLeagueMapStats($('lgCustomSearch')?.value || '');
  }
}

function renderLeaguesAll() {
  applyLangLeagues();
  if (!leaguesData || !leaguesDraft) return;
  $('lgEnabled').checked = !!leaguesDraft.enabled;
  $('lgNonAtlas').checked = !!leaguesDraft.applyToNonAtlasMaps;
  renderLeaguesCustomList();
}

function renderLeaguesSubtabCards(subtab, containerId, applyFilter) {
  const host = $(containerId);
  if (!host || !leaguesData || !leaguesDraft) return;
  const lt = LT();
  const q = applyFilter ? leaguesFilterText.trim().toLowerCase() : '';
  const onlyCh = applyFilter && leaguesOnlyChanged;

  const groups = leaguesData.groups.filter(g => g.subtab === subtab);
  const cardsHtml = [];

  for (const grp of groups) {
    const grpName = lang === 'en' ? grp.nameEn : grp.nameRu;
    const grpDesc = lang === 'en' ? grp.descEn : grp.descRu;
    const allParams = leaguesData.params.filter(p => p.groupId === grp.id);
    const changedCount = allParams.filter(isLeagueParamChanged).length;

    if (onlyCh && changedCount === 0) continue;

    let visibleParams = onlyCh ? allParams.filter(isLeagueParamChanged) : allParams;
    if (q) {
      const grpMatch = grpName.toLowerCase().includes(q)
        || grp.nameRu.toLowerCase().includes(q)
        || grp.nameEn.toLowerCase().includes(q)
        || grp.id.toLowerCase().includes(q);
      if (!grpMatch) {
        visibleParams = visibleParams.filter(p =>
          p.nameRu.toLowerCase().includes(q)
          || p.nameEn.toLowerCase().includes(q)
          || p.key.toLowerCase().includes(q)
          || (p.statName || '').toLowerCase().includes(q)
          || (p.settingKey || '').toLowerCase().includes(q)
          || String(p.statId || '').includes(q)
        );
        if (visibleParams.length === 0) continue;
      }
    }

    const rowsHtml = visibleParams.map(p => {
      const pName = lang === 'en' ? p.nameEn : p.nameRu;
      const pHint = lang === 'en' ? p.hintEn : p.hintRu;
      const curVal = getLeagueDraftValue(p);
      const changed = Math.abs(curVal - p.defaultValue) > 1e-6;
      const origin = { SystemSetting: lt.server, PlayerStat: lt.character, SettlersCallback: lt.settlers }[p.mechanism];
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
    }).join('');

    cardsHtml.push(`<section data-lg-group="${esc(grp.id)}" class="card lg-card${changedCount ? ' is-changed' : ''}">
      <div class="lg-card-heading">
        <div class="lg-card-head-main">
          <span class="lg-group-ico" aria-hidden="true">${leagueGroupIcon(grp.id)}</span>
          <div>
            <h3>${esc(grpName)}</h3>
            <div class="lg-rule-hint" title="${esc(grpDesc)}">${esc(grpDesc)}</div>
          </div>
        </div>
        <span class="badge${changedCount ? ' ok' : ''}">${esc(changedCount ? lt.activeBadge(changedCount) : lt.vanillaBadge)}</span>
      </div>
      <div class="lg-param-list">${rowsHtml}</div>
    </section>`);
  }

  host.innerHTML = cardsHtml.length
    ? cardsHtml.join('')
    : `<div class="card lg-no-match">${esc(lt.customNoMatch)}</div>`;

  // Preserve focus and pointer targets when moving between two inputs.
  function updateRow(el, param, commit) {
    const row = el.closest('.lg-param');
    const card = row.closest('.lg-card');
    const changed = isLeagueParamChanged(param);
    row.classList.toggle('is-changed', changed);
    const reset = row.querySelector('[data-lgreset]');
    if (reset) reset.hidden = !changed;
    const count = leaguesData.params.filter(p => p.groupId === param.groupId && isLeagueParamChanged(p)).length;
    const badge = card.querySelector('.badge');
    card.classList.toggle('is-changed', count > 0);
    badge.classList.toggle('ok', count > 0);
    badge.textContent = count ? lt.activeBadge(count) : lt.vanillaBadge;
    if (commit && onlyCh && !changed) renderLeaguesSubtabCards(subtab, containerId, applyFilter);
  }

  // Wire controls inside this grid
  host.querySelectorAll('[data-lgkey]').forEach(el => {
    const key = el.dataset.lgkey;
    const param = leaguesData.params.find(p => p.key === key);
    if (!param) return;
    if (el.type === 'checkbox') {
      el.onchange = () => {
        setLeagueDraftValue(param, el.checked ? 1 : 0);
        updateRow(el, param, true);
      };
    } else {
      el.oninput = () => {
        if (!validNumbers([el], false)) return;
        setLeagueDraftValue(param, el.value);
        const range = host.querySelector('[data-lgrange="' + CSS.escape(key) + '"]');
        if (range) range.value = el.value;
        updateRow(el, param, false);
      };
      el.onchange = () => {
        if (el.type === 'number' && !validNumbers([el])) return;
        setLeagueDraftValue(param, el.value);
        updateRow(el, param, true);
      };
    }
  });

  host.querySelectorAll('[data-lgrange]').forEach(rng => {
    const key = rng.dataset.lgrange;
    const param = leaguesData.params.find(p => p.key === key);
    if (!param) return;
    rng.oninput = () => {
      const numInp = host.querySelector(`input[type="number"][data-lgkey="${CSS.escape(key)}"]`);
      if (numInp) numInp.value = rng.value;
      setLeagueDraftValue(param, rng.value);
      updateRow(rng, param, false);
    };
    rng.onchange = () => updateRow(rng, param, true);
  });

  host.querySelectorAll('[data-lgreset]').forEach(btn => {
    const key = btn.dataset.lgreset;
    const param = leaguesData.params.find(p => p.key === key);
    if (!param) return;
    btn.onclick = () => {
      setLeagueDraftValue(param, param.defaultValue);
      renderLeaguesSubtabCards(subtab, containerId, applyFilter);
    };
  });
}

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
      }
    };
  });
  body.querySelectorAll('[data-lgcnote]').forEach(inp => {
    inp.onchange = () => {
      const i = Number(inp.dataset.lgcnote);
      if (leaguesDraft.customMapStats[i]) leaguesDraft.customMapStats[i].comment = inp.value;
    };
  });
  body.querySelectorAll('[data-lgcdel]').forEach(btn => {
    btn.onclick = () => {
      const i = Number(btn.dataset.lgcdel);
      leaguesDraft.customMapStats.splice(i, 1);
      updateLeaguesSummaryBadges();
      renderLeaguesCustomList();
    };
  });
}

function applyLeaguesQuickTemplate(kind) {
  if (!leaguesDraft) return;
  const lt = LT();
  if (kind === 'clear') {
    leaguesDraft.values = {};
    leaguesDraft.customMapStats = [];
    renderLeaguesAll();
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
    toast(lt.toastQuick(lt.qAbundance));
  }
}

async function saveLeagues() {
  if (!leaguesDraft) return;
  if (!validNumbers($('panelLeagues').querySelectorAll('input[type="number"]:not(#lgCustomVal)'))) return;
  const payload = {
    enabled: !!leaguesDraft.enabled,
    applyToNonAtlasMaps: !!leaguesDraft.applyToNonAtlasMaps,
    values: leaguesDraft.values || {},
    customMapStats: (leaguesDraft.customMapStats || []).filter(x => x.statId && x.value !== 0)
  };
  const res = await apiRequest('/api/leagues/save', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload)
  });
  if (!res.ok) return;
  const j = res.data;
  if (j.state) {
    leaguesData = j.state;
    leaguesDraft = cloneLeaguesConfig(leaguesData.config);
    studioNav.baseline('leagues');
  }
  renderLeaguesAll();
  toast(LT().toastSaved);
}

async function resetLeagues() {
  if (!(await bsConfirm(LT().confirmReset))) return;
  const res = await apiRequest('/api/leagues/reset', { method: 'POST' });
  if (!res.ok) return;
  const j = res.data;
  if (j.state) {
    leaguesData = j.state;
    leaguesDraft = cloneLeaguesConfig(leaguesData.config);
    studioNav.baseline('leagues');
  }
  renderLeaguesAll();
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
  set('lgSubBtnMapsCore', lt.subMapsCore);
  set('lgSubBtnLeagues', lt.subLeagues);
  set('lgSubBtnEndgame', lt.subEndgame);
  set('lgSubBtnCustom', lt.subCustom);
  set('lblLgOnlyChanged', lt.onlyChanged);
  set('lblLgEndgameNoteTitle', lt.endgameNoteTitle);
  set('lblLgEndgameNoteBody', lt.endgameNoteBody);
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
  updateLeaguesSummaryBadges();
  if (leaguesLoaded) {
    renderLeaguesSubtabCards('maps_core', 'lgMapsCoreGrid', true);
    renderLeaguesSubtabCards('leagues', 'lgLeaguesGrid', true);
    renderLeaguesSubtabCards('endgame', 'lgEndgameGrid', true);
    renderLeaguesStatSearchResults();
    document.querySelectorAll('[data-lgcdel]').forEach(btn => {
      btn.title = lt.removeStat;
      btn.setAttribute('aria-label', lt.removeStat);
    });
  }
}

function wireLeaguesEvents() {
  if ($('btnSaveLeagues')) $('btnSaveLeagues').onclick = saveLeagues;
  if ($('btnResetLeagues')) $('btnResetLeagues').onclick = resetLeagues;
  studioNav.register('leagues', {
    save: saveLeagues,
    discard: async () => {
      if (!leaguesData) return;
      leaguesDraft = cloneLeaguesConfig(leaguesData.config);
      renderLeaguesAll();
      studioNav.baseline('leagues');
    }
  });
  if ($('lgEnabled')) {
    $('lgEnabled').onchange = () => {
      if (!leaguesDraft) return;
      leaguesDraft.enabled = $('lgEnabled').checked;
      updateLeaguesSummaryBadges();
    };
  }
  if ($('lgNonAtlas')) {
    $('lgNonAtlas').onchange = () => {
      if (!leaguesDraft) return;
      leaguesDraft.applyToNonAtlasMaps = $('lgNonAtlas').checked;
    };
  }
  if ($('btnLgQuickCoop')) $('btnLgQuickCoop').onclick = () => applyLeaguesQuickTemplate('coop');
  if ($('btnLgQuickAbundance')) $('btnLgQuickAbundance').onclick = () => applyLeaguesQuickTemplate('abundance');
  if ($('btnLgQuickClear')) $('btnLgQuickClear').onclick = () => applyLeaguesQuickTemplate('clear');

  document.querySelectorAll('#lgSubtabs .subtab').forEach(btn => {
    btn.onclick = () => switchLeaguesSub(btn.dataset.lgsub);
  });

  if ($('lgLeagueFilter')) {
    $('lgLeagueFilter').oninput = e => {
      leaguesFilterText = e.target.value || '';
      renderLeaguesSubtabCards('maps_core', 'lgMapsCoreGrid', true);
      renderLeaguesSubtabCards('leagues', 'lgLeaguesGrid', true);
      renderLeaguesSubtabCards('endgame', 'lgEndgameGrid', true);
    };
  }
  if ($('lgOnlyChanged')) {
    $('lgOnlyChanged').onchange = e => {
      leaguesOnlyChanged = !!e.target.checked;
      renderLeaguesSubtabCards('maps_core', 'lgMapsCoreGrid', true);
      renderLeaguesSubtabCards('leagues', 'lgLeaguesGrid', true);
      renderLeaguesSubtabCards('endgame', 'lgEndgameGrid', true);
    };
  }
  if ($('lgCustomSearch')) {
    $('lgCustomSearch').oninput = e => {
      const q = e.target.value || '';
      leaguesStatSearchRequests.schedule(() => searchLeagueMapStats(q), 180);
    };
  }
}
