// ===== DEATH RECAP ADMIN SUBTAB (7075) =====
let deathRecapLoaded = false;
let deathRecapState = null;       // { config, stats, recapVersion }
let deathRecapEntries = [];       // DeathRecapEntry[]
let deathRecapLeagues = [];       // string[]
let deathRecapTotalCount = 0;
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

const DEATH_RECAP_I18N = {
  ru: {
    badgeOn: 'Разбор включён',
    badgeOff: 'Выключено',
    settingsTitle: 'Настройки разбора смертей (Death Recap)',
    settingsSub: 'Записывать удары, постепенный урон и эффекты перед смертью персонажа. Настройки сохраняются в истории ревизий отдельно от журнала.',
    enabled: 'Включить разбор смертей',
    enabledHint: 'Когда выключено, запись событий боя полностью неактивна и не нагружает сервер.',
    showOnPortal: 'Показывать вкладку «Разбор смертей» на гостевом портале 7076',
    maskAccounts: 'Скрывать имена аккаунтов на портале 7076',
    maskChars: 'Маскировать имена персонажей на портале 7076 (приватный режим)',
    windowSec: 'Окно таймлайна до смерти, сек (3–30)',
    maxHistory: 'Лимит записей в журнале (50–500)',
    kpiStored: 'В журнале',
    kpiHardcore: 'Hardcore',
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
    shadowBannedBadge: 'Shadow-banned',
    hcBadge: 'HC',
    critBadge: 'CRIT',
    blockedBadge: 'BLOCK',
    lvlShort: lvl => `ур. ${lvl}`,
    areaLvlShort: lvl => `зона ${lvl}`,
    totalDmgLbl: n => `${n} урона`,
    killingBlow: 'Убийственный удар',
    breakdownTitle: 'Разбивка урона по типам',
    debuffsTitle: 'Активные дебаффы и проклятия в момент смерти',
    noDebuffs: 'Дебаффы не зафиксированы',
    defencesTitle: 'Защиты персонажа',
    timelineTitle: 'Таймлайн последних секунд',
    thTime: 'Время',
    thKind: 'Тип',
    thSource: 'Источник / Скилл',
    thDamage: 'Урон',
    thVitals: 'HP / ES',
    kindHit: 'Удар',
    kindDot: 'DoT',
    kindSelf: 'Self',
    ticksSuffix: n => `×${n} тик.`,
    monsterModsTitle: 'Моды монстра',
    dmgPhys: 'Физ.',
    dmgFire: 'Огонь',
    dmgCold: 'Холод',
    dmgLight: 'Молния',
    dmgChaos: 'Хаос',
    defLife: 'HP',
    defEs: 'ES',
    defWard: 'Ward',
    defArmour: 'Броня',
    defEvasion: 'Уклон.',
    defRes: 'Резисты',
    defSupp: 'Подавл.',
    defBlock: 'Блок',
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
    v1424LangMismatch: msgLang => `Язык примера (${msgLang}) отличается от языка интерфейса`,
    v1424PreviewLine: 'Последний удар — Kitava · Урон за окно 5420 · Потеря опыта 12500',
    rarities: { Normal: 'Обычный', Magic: 'Магический', Rare: 'Редкий', Unique: 'Уникальный' },
  },
  en: {
    badgeOn: 'Recap enabled',
    badgeOff: 'Disabled',
    settingsTitle: 'Death Recap Settings',
    settingsSub: 'Record hits, damage over time and effects before character death. Settings are tracked in revision history separately from the death log.',
    enabled: 'Enable Death Recap',
    enabledHint: 'When disabled, combat recording stays completely inactive with zero runtime overhead.',
    showOnPortal: 'Show Death Recap tab on guest portal 7076',
    maskAccounts: 'Mask account names on guest portal 7076',
    maskChars: 'Mask character names on guest portal 7076 (private mode)',
    windowSec: 'Timeline window before death, sec (3-30)',
    maxHistory: 'Max stored death entries (50-500)',
    kpiStored: 'Stored Deaths',
    kpiHardcore: 'Hardcore',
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
    critBadge: 'CRIT',
    blockedBadge: 'BLOCK',
    lvlShort: lvl => `lvl ${lvl}`,
    areaLvlShort: lvl => `area ${lvl}`,
    totalDmgLbl: n => `${n} dmg`,
    killingBlow: 'Killing Blow',
    breakdownTitle: 'Damage Breakdown by Type',
    debuffsTitle: 'Active Debuffs & Curses at Death',
    noDebuffs: 'No active debuffs recorded',
    defencesTitle: 'Character Defences',
    timelineTitle: 'Final Seconds Timeline',
    thTime: 'Time',
    thKind: 'Type',
    thSource: 'Source / Skill',
    thDamage: 'Damage',
    thVitals: 'HP / ES',
    kindHit: 'Hit',
    kindDot: 'DoT',
    kindSelf: 'Self',
    ticksSuffix: n => `×${n} ticks`,
    monsterModsTitle: 'Monster Mods',
    dmgPhys: 'Phys',
    dmgFire: 'Fire',
    dmgCold: 'Cold',
    dmgLight: 'Light',
    dmgChaos: 'Chaos',
    defLife: 'Life',
    defEs: 'ES',
    defWard: 'Ward',
    defArmour: 'Armour',
    defEvasion: 'Evasion',
    defRes: 'Resists',
    defSupp: 'Suppress',
    defBlock: 'Block',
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
    v1424LangMismatch: msgLang => `Sample language (${msgLang}) differs from UI language`,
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
  const r = await apiRequest('/api/death-recap/config', { cache: 'no-store' }, drConfigRequest.begin());
  if (!r || !r.ok) return;
  deathRecapState = r.data;
  deathRecapLoaded = true;
  deathRecapDirty = false;
  deathRecapLastVersion = 0;
  if (isDeathRecapAdminActive()) {
    renderDeathRecapAdmin();
    await loadDeathRecapEntries(false);
    startDeathRecapAdminPolling();
  }
}

async function loadDeathRecapEntries(incremental) {
  const params = new URLSearchParams();
  if (incremental && deathRecapLastVersion > 0)
    params.set('sinceVersion', String(deathRecapLastVersion));
  if (deathRecapFilterLeague) params.set('league', deathRecapFilterLeague);
  if (deathRecapFilterQuery.trim()) params.set('q', deathRecapFilterQuery.trim());

  const qs = params.toString();
  const r = await apiRequest('/api/death-recap/entries' + (qs ? '?' + qs : ''), { cache: 'no-store' }, drEntriesRequest.begin());
  if (!r || !r.ok || !r.data) return;

  deathRecapLastVersion = Number(r.data.version || deathRecapLastVersion || 1);
  if (typeof r.data.totalCount === 'number')
    deathRecapTotalCount = r.data.totalCount;

  if (r.data.changed === false) return;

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
    root.innerHTML = `<div class="card studio-empty-note standalone">${lang === 'ru' ? 'Загрузка…' : 'Loading…'}</div>`;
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
  if (!Number.isFinite(ts)) return esc(iso);
  const diffSec = Math.max(0, Math.floor((Date.now() - ts) / 1000));
  if (diffSec < 60) return lang === 'ru' ? `${diffSec} с назад` : `${diffSec}s ago`;
  const diffMin = Math.floor(diffSec / 60);
  if (diffMin < 60) return lang === 'ru' ? `${diffMin} мин назад` : `${diffMin}m ago`;
  const diffHr = Math.floor(diffMin / 60);
  if (diffHr < 24) return lang === 'ru' ? `${diffHr} ч назад` : `${diffHr}h ago`;
  return new Date(ts).toISOString().slice(0, 16).replace('T', ' ') + ' UTC';
}

function renderDeathBreakdownBar(b, t) {
  const segs = [
    { key: 'phys', cls: 'dr-seg-phys', lbl: t.dmgPhys, val: Number(b?.physical || 0), pct: Number(b?.physicalPct || 0) },
    { key: 'fire', cls: 'dr-seg-fire', lbl: t.dmgFire, val: Number(b?.fire || 0), pct: Number(b?.firePct || 0) },
    { key: 'cold', cls: 'dr-seg-cold', lbl: t.dmgCold, val: Number(b?.cold || 0), pct: Number(b?.coldPct || 0) },
    { key: 'light', cls: 'dr-seg-light', lbl: t.dmgLight, val: Number(b?.lightning || 0), pct: Number(b?.lightningPct || 0) },
    { key: 'chaos', cls: 'dr-seg-chaos', lbl: t.dmgChaos, val: Number(b?.chaos || 0), pct: Number(b?.chaosPct || 0) },
  ];
  const barHtml = segs
    .filter(s => s.pct > 0)
    .map(s => `<span class="dr-bar-seg ${s.cls}" style="width:${Math.max(2, s.pct)}%" title="${esc(s.lbl)}: ${s.val} (${s.pct}%)"></span>`)
    .join('');
  const legendHtml = segs
    .filter(s => s.val > 0)
    .map(s => `<span class="dr-leg-item"><i class="dr-dot ${s.cls}"></i>${esc(s.lbl)}: <strong>${s.val}</strong> (${s.pct}%)</span>`)
    .join('');
  return `<div class="dr-bar">${barHtml || '<span class="dr-bar-empty"></span>'}</div>
    <div class="dr-legend">${legendHtml || '<span class="dr-muted">—</span>'}</div>`;
}

function renderDeathCardDetail(e, t) {
  const kb = e.killingBlow || {};
  const def = e.defences || {};
  const debuffs = Array.isArray(e.activeDebuffs) ? e.activeDebuffs : [];
  const mods = Array.isArray(kb.mods) ? kb.mods : [];
  const timeline = Array.isArray(e.timeline) ? e.timeline : [];

  const debuffsHtml = debuffs.length > 0
    ? debuffs.map(d => `<span class="dr-pill dr-pill-debuff">${esc(d)}</span>`).join('')
    : `<span class="dr-muted">${esc(t.noDebuffs)}</span>`;

  const modsHtml = mods.length > 0
    ? `<div class="dr-detail-block"><div class="dr-block-title">${esc(t.monsterModsTitle)}</div><div class="dr-pills">${mods.map(m => `<span class="dr-pill dr-pill-mod">${esc(m)}</span>`).join('')}</div></div>`
    : '';

  const rowsHtml = timeline.map(ev => {
    const kindLbl = ev.kind === 'dot' ? t.kindDot : ev.kind === 'self' ? t.kindSelf : t.kindHit;
    const flags = [];
    if (ev.crit) flags.push(`<span class="dr-tag dr-tag-crit">${esc(t.critBadge)}</span>`);
    if (ev.blocked) flags.push(`<span class="dr-tag">${esc(t.blockedBadge)}</span>`);
    if (ev.ticks > 1) flags.push(`<span class="dr-tag">${esc(t.ticksSuffix(ev.ticks))}</span>`);
    const skillSub = ev.skillName ? ` <span class="dr-muted">· ${esc(ev.skillName)}</span>` : '';
    const dmgParts = [];
    if (ev.physical > 0) dmgParts.push(`<span class="dr-c-phys">${ev.physical}</span>`);
    if (ev.fire > 0) dmgParts.push(`<span class="dr-c-fire">${ev.fire}</span>`);
    if (ev.cold > 0) dmgParts.push(`<span class="dr-c-cold">${ev.cold}</span>`);
    if (ev.lightning > 0) dmgParts.push(`<span class="dr-c-light">${ev.lightning}</span>`);
    if (ev.chaos > 0) dmgParts.push(`<span class="dr-c-chaos">${ev.chaos}</span>`);
    const offsetStr = Number(ev.offsetSeconds || 0).toFixed(2) + 's';
    return `<tr class="dr-tl-row dr-tl-${esc(ev.kind || 'hit')}">
      <td class="dr-mono">${esc(offsetStr)}</td>
      <td><span class="dr-kind-badge dr-kind-${esc(ev.kind || 'hit')}">${esc(kindLbl)}</span></td>
      <td><strong>${esc(ev.source || '')}</strong>${skillSub} ${flags.join('')}</td>
      <td class="dr-mono"><strong>${Number(ev.damage || 0)}</strong>${dmgParts.length ? ` <span class="dr-tl-split">(${dmgParts.join('/')})</span>` : ''}</td>
      <td class="dr-mono">${Number(ev.lifeAfter || 0)} / ${Number(ev.esAfter || 0)}</td>
    </tr>`;
  }).join('');

  return `<div class="dr-detail">
    <div class="dr-detail-grid">
      <div class="dr-detail-block">
        <div class="dr-block-title">${esc(t.breakdownTitle)}</div>
        ${renderDeathBreakdownBar(e.breakdown, t)}
      </div>
      <div class="dr-detail-block">
        <div class="dr-block-title">${esc(t.defencesTitle)}</div>
        <div class="dr-def-grid">
          <span>${esc(t.defLife)}: <strong>${Number(def.maxLife || 0)}</strong></span>
          <span>${esc(t.defEs)}: <strong>${Number(def.maxEs || 0)}</strong>${def.maxWard > 0 ? ` · ${esc(t.defWard)}: <strong>${Number(def.maxWard)}</strong>` : ''}</span>
          <span>${esc(t.defArmour)}: <strong>${Number(def.armour || 0)}</strong></span>
          <span>${esc(t.defEvasion)}: <strong>${Number(def.evasion || 0)}</strong></span>
          <span>${esc(t.defRes)}: <strong class="dr-c-fire">${Number(def.fireRes || 0)}%</strong> / <strong class="dr-c-cold">${Number(def.coldRes || 0)}%</strong> / <strong class="dr-c-light">${Number(def.lightningRes || 0)}%</strong> / <strong class="dr-c-chaos">${Number(def.chaosRes || 0)}%</strong></span>
          <span>${esc(t.defSupp)}: <strong>${Number(def.spellSuppression || 0)}%</strong> · ${esc(t.defBlock)}: <strong>${Number(def.attackBlock || 0)}% / ${Number(def.spellBlock || 0)}%</strong></span>
        </div>
      </div>
    </div>
    <div class="dr-detail-block">
      <div class="dr-block-title">${esc(t.debuffsTitle)}</div>
      <div class="dr-pills">${debuffsHtml}</div>
    </div>
    ${modsHtml}
    <div class="dr-detail-block">
      <div class="dr-block-title">${esc(t.timelineTitle)} (${timeline.length})</div>
      <div class="dr-tl-wrap">
        <table class="dr-tl-table">
          <thead><tr><th>${esc(t.thTime)}</th><th>${esc(t.thKind)}</th><th>${esc(t.thSource)}</th><th>${esc(t.thDamage)}</th><th>${esc(t.thVitals)}</th></tr></thead>
          <tbody>${rowsHtml}</tbody>
        </table>
      </div>
    </div>
  </div>`;
}

function renderDeathRecapRows(entries, cfg, t) {
  if (!entries || entries.length === 0) {
    const hasFilter = !!(deathRecapFilterLeague || deathRecapFilterQuery.trim());
    const msg = !cfg.enabled && deathRecapTotalCount === 0
      ? t.emptyOff
      : hasFilter ? t.emptyFiltered : t.emptyNone;
    return `<div class="dr-empty">${esc(msg)}</div>`;
  }

  return `<div class="dr-list">${entries.map(e => {
    const kb = e.killingBlow || {};
    const open = deathRecapExpandedIds.has(e.id);
    const rarKey = kb.rarity || '';
    const rarLbl = (t.rarities && t.rarities[rarKey]) || rarKey;
    const tags = [];
    if (e.hardcore) tags.push(`<span class="dr-tag dr-tag-hc">${esc(t.hcBadge)}</span>`);
    if (kb.crit) tags.push(`<span class="dr-tag dr-tag-crit">${esc(t.critBadge)}</span>`);
    if (rarLbl) tags.push(`<span class="dr-tag dr-rar-${esc(rarKey.toLowerCase())}">${esc(rarLbl)}</span>`);
    if (e.shadowBanned) tags.push(`<span class="dr-tag dr-tag-shadow">${esc(t.shadowBannedBadge)}</span>`);
    const accPart = e.account ? ` <span class="dr-acc">(${esc(e.account)})</span>` : '';
    const skillPart = kb.skillName ? ` — ${esc(kb.skillName)}` : '';
    return `<div class="dr-card${e.shadowBanned ? ' is-shadow' : ''}${open ? ' is-open' : ''}">
      <div class="dr-card-head" data-dr-toggle="${esc(e.id)}">
        <div class="dr-card-main">
          <div class="dr-card-top">
            <strong class="dr-char">${esc(e.character || 'Exile')}${accPart}</strong>
            <span class="dr-muted">${esc(e.className || 'Exile')} · ${esc(t.lvlShort(e.characterLevel || 1))}</span>
            <span class="dr-tags">${tags.join('')}</span>
          </div>
          <div class="dr-card-meta">
            <span class="dr-killer">${esc(t.killingBlow)}: <strong>${esc(kb.name || '')}</strong>${skillPart}</span>
            <span class="dr-sep">·</span>
            <span>${esc(e.areaName || 'Wraeclast')} (${esc(t.areaLvlShort(e.areaLevel || 1))})</span>
            <span class="dr-sep">·</span>
            <span>${esc(e.league || 'Standard')}</span>
            <span class="dr-sep">·</span>
            <span class="dr-mono">${esc(t.totalDmgLbl(Number(e.totalDamageTaken || 0)))}</span>
          </div>
        </div>
        <div class="dr-card-right">
          <span class="dr-time" title="${esc(e.timestampUtc || '')}">${formatDeathRecapTime(e.timestampUtc)}</span>
          <button type="button" class="btn sm" data-dr-toggle="${esc(e.id)}">${esc(t.detailsToggle(open))}</button>
        </div>
      </div>
      ${open ? renderDeathCardDetail(e, t) : ''}
    </div>`;
  }).join('')}</div>`;
}

function updateDeathRecapListDom() {
  const t = drT();
  const cfg = (deathRecapState && deathRecapState.config) || defaultDeathRecapConfig();
  const listHost = $('drEntriesHost');
  if (listHost) listHost.innerHTML = renderDeathRecapRows(deathRecapEntries, cfg, t);
  const kpiStored = $('drKpiStoredVal');
  if (kpiStored) kpiStored.textContent = String(deathRecapTotalCount || deathRecapEntries.length || 0);
  const kpiHc = $('drKpiHcVal');
  if (kpiHc) kpiHc.textContent = String(deathRecapEntries.filter(x => x.hardcore).length);
  const lgSel = $('drFilterLeague');
  if (lgSel) {
    const prev = deathRecapFilterLeague;
    lgSel.innerHTML = `<option value="">${esc(t.allLeagues)}</option>`
      + deathRecapLeagues.map(lg => `<option value="${esc(lg)}"${lg === prev ? ' selected' : ''}>${esc(lg)}</option>`).join('');
    lgSel.value = prev;
  }
  wireDeathRecapListEvents();
}

function wireDeathRecapListEvents() {
  const host = $('drEntriesHost');
  if (!host) return;
  host.querySelectorAll('[data-dr-toggle]').forEach(el => {
    el.onclick = ev => {
      ev.stopPropagation();
      const id = el.dataset.drToggle;
      if (!id) return;
      if (deathRecapExpandedIds.has(id)) deathRecapExpandedIds.delete(id);
      else deathRecapExpandedIds.add(id);
      updateDeathRecapListDom();
    };
  });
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

  const lgOptions = `<option value="">${esc(t.allLeagues)}</option>`
    + deathRecapLeagues.map(lg => `<option value="${esc(lg)}"${deathRecapFilterLeague === lg ? ' selected' : ''}>${esc(lg)}</option>`).join('');

  const dirtyBanner = deathRecapDirty
    ? `<div class="studio-notice warning ch-unsaved">${esc(t.unsavedHint)}</div>`
    : '';

  root.innerHTML = `${dirtyBanner}
    <div class="card dr-settings-card${cfg.enabled ? ' is-modified' : ''}" id="deathRecapPanel">
      <div class="df-head">
        <div>
          <h3 class="df-title">${esc(t.settingsTitle)}</h3>
          <div class="df-sub">${esc(t.settingsSub)}</div>
        </div>
      </div>

      <div class="df-kpis">
        <div class="kpi-tile"><span class="kpi-lbl">${esc(t.kpiStored)}</span><strong class="kpi-val" id="drKpiStoredVal">${Number(deathRecapTotalCount || deathRecapState?.stats?.totalEntries || 0)}</strong></div>
        <div class="kpi-tile"><span class="kpi-lbl">${esc(t.kpiHardcore)}</span><strong class="kpi-val" id="drKpiHcVal">${Number(deathRecapState?.stats?.hardcoreDeaths || 0)}</strong></div>
        <div class="kpi-tile"><span class="kpi-lbl">${esc(t.kpiPortal)}</span><strong class="kpi-val">${esc(cfg.enabled && cfg.showOnPortal ? t.on : t.off)}</strong></div>
        <div class="kpi-tile"><span class="kpi-lbl">${esc(t.kpiWindow)}</span><strong class="kpi-val">${esc(t.secUnit(Number(cfg.windowSeconds || 8)))}</strong></div>
      </div>

      <div class="df-toggles-grid">
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="drEnabled"${cfg.enabled ? ' checked' : ''}>
          <span><strong>${esc(t.enabled)}</strong><small>${esc(t.enabledHint)}</small></span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="drShowOnPortal"${cfg.showOnPortal ? ' checked' : ''}>
          <span>${esc(t.showOnPortal)}</span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="drMaskAccounts"${cfg.maskAccountNames ? ' checked' : ''}>
          <span>${esc(t.maskAccounts)}</span>
        </label>
        <label class="chk-label df-chk">
          <input type="checkbox" class="bs-toggle" id="drMaskChars"${cfg.maskCharacterNames ? ' checked' : ''}>
          <span>${esc(t.maskChars)}</span>
        </label>
      </div>

      <div class="df-params-row">
        <label class="field-lbl">
          <span>${esc(t.windowSec)}</span>
          <input type="number" class="input-sm" id="drWindowSec" min="3" max="30" step="0.5" value="${Number(cfg.windowSeconds || 8)}">
        </label>
        <label class="field-lbl">
          <span>${esc(t.maxHistory)}</span>
          <input type="number" class="input-sm" id="drMaxHistory" min="50" max="500" step="10" value="${Number(cfg.maxHistoryEntries || 200)}">
        </label>
      </div>
      <div id="v1424Host"></div>
    </div>

    <div class="card dr-log-card">
      <div class="df-head">
        <div>
          <h3 class="df-title">${esc(t.logTitle)}</h3>
          <div class="df-sub">${esc(t.pollHint)}</div>
        </div>
        <div class="df-head-actions">
          <button type="button" class="btn sm" id="btnDrRefresh">${esc(t.refresh)}</button>
          <button type="button" class="btn sm danger" id="btnDrClear">${esc(t.clearLog)}</button>
        </div>
      </div>
      <div class="df-toolbar">
        <select class="input-sm" id="drFilterLeague" aria-label="${esc(t.allLeagues)}">${lgOptions}</select>
        <input type="search" class="input-sm df-search" id="drFilterSearch" placeholder="${esc(t.searchPh)}" value="${esc(deathRecapFilterQuery)}">
      </div>
      <div id="drEntriesHost">${renderDeathRecapRows(deathRecapEntries, cfg, t)}</div>
    </div>`;

  mountV1424ChatSummaryBlock($('v1424Host'), cfg, t);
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
    prevEl.textContent = getV1424PreviewText(norm);
    prevEl.setAttribute('lang', norm);
    prevEl.setAttribute('data-v1424-sample-lang', norm);
  }
  const langBadge = $('v1424LangBadge');
  if (langBadge) {
    langBadge.textContent = norm === 'en' ? trDict.v1424SampleLangEn : trDict.v1424SampleLangRu;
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
  ['drEnabled', 'drShowOnPortal', 'drMaskAccounts', 'drMaskChars', 'drWindowSec', 'drMaxHistory', 'drChatEnabled'].forEach(id => {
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

  wireDeathRecapListEvents();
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
    bsToast(t.toastErr(r?.data?.error || 'HTTP error'), 'error');
    return;
  }
  deathRecapState = r.data;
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
    bsToast(t.toastErr(r?.data?.error || 'HTTP error'), 'error');
    return;
  }
  deathRecapState = r.data;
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
    bsToast(t.toastErr(r?.data?.error || 'HTTP error'), 'error');
    return;
  }
  deathRecapEntries = [];
  deathRecapTotalCount = 0;
  deathRecapExpandedIds.clear();
  deathRecapLastVersion = Number(r.data.version || 0);
  bsToast(t.toastCleared, 'ok');
  updateDeathRecapListDom();
}
