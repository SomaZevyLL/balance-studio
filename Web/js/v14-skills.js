// Balance Studio V14-11 Skills and summons (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_SKILLS_I18N = {
  ru: {
    btn: 'Навыки и призыв',
    title: 'Навыки и призыв',
    main: 'Души Ваал',
    second: 'Резервирование и стоимость',
    more: 'Пределы призыва и прибавки',
    on: 'Включить',
    preset: 'Пресеты раздела',
    presetDefault: 'Исходный (база 100%)',
    presetSavings: 'Экономия (цена маны 90%)',
    allValues: 'Сводная таблица всех параметров',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catVaal: 'Души Ваал',
    catReservation: 'Мана и резервирование',
    catLimits: 'Пределы призыва',
    catMechanics: 'Умения и механики',
    catAuras: 'Ауры · исходящий урон',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: 'База: стандартная игра (100%)',
    leagueScope: 'Слой лиги',
    atMost: 'Не больше',
    atMostPh: 'Без потолка',
    perEnemyBadge: 'На одном враге',
    outgoingOnlyNote: 'Масштабируется только исходящий урон по врагам; собственный урон игроку остаётся неизменным.',
    cooldownRateNote: 'Скорость восстановления умений задаётся темпом (множителем), отдельно от индивидуальных настроек камней и длительности.',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    combatNote: 'Души Ваал рассчитываются последовательно от новой цены к вместимости; прибавки семейств призыва действуют только на игрока.',
    vaalDesc: 'Последовательный пересчёт цены применения, вместимости и притока душ Ваал.',
    resvDesc: 'Масштабирование итоговой цены маны и объёма резервирования умений.',
    limitsDesc: 'Верхние потолки для големов/тотемов и прибавки к максимуму семейств призыва игрока (+0…3).',
    capsSubhead: 'Потолки призыва · Не больше',
    bonusesSubhead: 'Прибавки семейств призыва игрока (+0…3)',
    mechanicsSubhead: 'Умения и механики',
    aurasGroupTitle: 'Ауры · только исходящий урон',
    liveColVaal: 'Души Ваал (база 20, 2 прим.)',
    liveColMana: 'Мана и резерв (из 1000)',
    liveColCd: 'Перезарядка и механики',
    liveColAuras: 'Исходящий урон аур',
    prevVaalLine: (cPct, req, midCap, capPct, finalCap) => `Цена ${cPct}% → ${req}/${midCap} · вмест. ${capPct}% → ${req}/${finalCap}`,
    prevManaOk: (cost, unres, resv) => `Цена ${cost} при свободном запасе ${unres} (резерв ${resv})`,
    prevManaShort: (cost, unres, resv) => `Нехватка: цена ${cost} выше свободной маны ${unres} (резерв ${resv})!`,
    prevCdMech: (rate, sec, radOut, projPct, chOne) => `Темп ${rate}× (2 с → ${sec} с) · радиус ${radOut}% · снаряды ${projPct}% · цеп. 1 → ${chOne}`,
    prevAurasLine: (rfPct, doPct) => `RF ${rfPct}% · Клятва смерти ${doPct}% (урон себе 100%)`,
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры навыков и призыва',
    resetFieldAria: lbl => `Вернуть базовое значение: ${lbl}`,
    errLoad: 'Не удалось загрузить параметры навыков и призыва.',
    errSave: 'Не удалось сохранить параметры навыков и призыва.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max}.`,
    toastSaved: 'Настройки навыков и призыва сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
    r_vaalCost: 'Цена в душах',
    r_vaalCap: 'Вместимость душ',
    r_vaalRate: 'Душ в секунду',
    r_manaCost: 'Итоговая стоимость',
    r_reserved: 'Зарезервировано',
    r_golems: 'Големы',
    r_totems: 'Тотемы',
    r_cooldown: 'Скорость восстановления умений',
    r_radius: 'Радиус области',
    r_projSpeed: 'Скорость снаряда',
    r_chains: 'Дополнительные цепочки',
    r_rf: 'RF · только исходящий урон',
    r_deathAura: 'Клятва смерти · только исходящий урон',
    b_zombies: 'Зомби',
    b_skeletons: 'Скелеты',
    b_spectres: 'Призраки',
    b_traps: 'Ловушки',
    b_mines: 'Мины',
    b_brands: 'Клейма',
  },
  en: {
    btn: 'Skills and summons',
    title: 'Skills and summons',
    main: 'Vaal souls',
    second: 'Mana and reservation',
    more: 'Summon limits and bonuses',
    on: 'Enable',
    preset: 'Section presets',
    presetDefault: 'Default (base 100%)',
    presetSavings: 'Savings (mana cost 90%)',
    allValues: 'All parameters summary table',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catVaal: 'Vaal souls',
    catReservation: 'Mana & reservation',
    catLimits: 'Summon limits',
    catMechanics: 'Skills & mechanics',
    catAuras: 'Auras · outgoing damage',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: 'Base: standard game (100%)',
    leagueScope: 'League layer',
    atMost: 'At most',
    atMostPh: 'No cap',
    perEnemyBadge: 'Per enemy',
    outgoingOnlyNote: 'Scales outgoing damage against enemies only; self-damage to the player remains unchanged.',
    cooldownRateNote: 'Cooldown recovery rate scales the recovery speed multiplier separately from per-gem overrides and duration.',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    combatNote: 'Vaal souls evaluate required cost before capacity; summon family bonuses apply strictly to players.',
    vaalDesc: 'Sequential scaling of Vaal soul cost, stored capacity, and gain per second.',
    resvDesc: 'Final mana cost and total reservation requirements for active skills and auras.',
    limitsDesc: 'Global ceilings for golems/totems plus player-only summon family bonuses (+0…3).',
    capsSubhead: 'Summon ceilings · At most',
    bonusesSubhead: 'Player summon family bonuses (+0…3)',
    mechanicsSubhead: 'Skills and mechanics',
    aurasGroupTitle: 'Auras · outgoing damage only',
    liveColVaal: 'Vaal souls (base 20, 2 uses)',
    liveColMana: 'Mana & reservation (of 1000)',
    liveColCd: 'Cooldown & mechanics',
    liveColAuras: 'Outgoing aura damage',
    prevVaalLine: (cPct, req, midCap, capPct, finalCap) => `Cost ${cPct}% → ${req}/${midCap} · cap ${capPct}% → ${req}/${finalCap}`,
    prevManaOk: (cost, unres, resv) => `Cost ${cost} with ${unres} unreserved (${resv} reserved)`,
    prevManaShort: (cost, unres, resv) => `Shortfall: cost ${cost} exceeds ${unres} unreserved (${resv} reserved)!`,
    prevCdMech: (rate, sec, radOut, projPct, chOne) => `Rate ${rate}× (2 s → ${sec} s) · radius ${radOut}% · proj ${projPct}% · chain 1 → ${chOne}`,
    prevAurasLine: (rfPct, doPct) => `RF ${rfPct}% · Death’s Oath ${doPct}% (self-damage 100%)`,
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All skill and summon parameters',
    resetFieldAria: lbl => `Reset to base value: ${lbl}`,
    errLoad: 'Could not load skill and summon settings.',
    errSave: 'Could not save skill and summon settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}.`,
    toastSaved: 'Skill and summon settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
    r_vaalCost: 'Soul cost',
    r_vaalCap: 'Soul capacity',
    r_vaalRate: 'Souls per second',
    r_manaCost: 'Final mana cost',
    r_reserved: 'Reserved total',
    r_golems: 'Golems',
    r_totems: 'Totems',
    r_cooldown: 'Cooldown recovery rate',
    r_radius: 'Area radius',
    r_projSpeed: 'Projectile speed',
    r_chains: 'Additional chains',
    r_rf: 'RF · outgoing damage only',
    r_deathAura: 'Death’s Oath · outgoing damage only',
    b_zombies: 'Zombies',
    b_skeletons: 'Skeletons',
    b_spectres: 'Spectres',
    b_traps: 'Traps',
    b_mines: 'Mines',
    b_brands: 'Brands',
  }
};

const v14Skills = (() => {
  const VIEW_KEY = 'v1411';
  const SLUG = 'skills';
  const PAGE_SIZE = 12;

  const ROWS = [
    { id: 'vaal_soul_cost_required', i18n: 'r_vaalCost', group: 'vaal', mode: 'Cost', min: 10, max: 200, base: 100 },
    { id: 'vaal_soul_capacity', i18n: 'r_vaalCap', group: 'vaal', mode: 'Capacity', min: 50, max: 150, base: 100 },
    { id: 'wave13_vaal_souls_per_sec', i18n: 'r_vaalRate', group: 'vaal', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'mana_cost_final_multiplied', i18n: 'r_manaCost', group: 'reservation', mode: 'Cost', min: 10, max: 200, base: 100 },
    { id: 'reservation_required_total', i18n: 'r_reserved', group: 'reservation', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'golem_limit', i18n: 'r_golems', group: 'limits', mode: 'L', min: 1, max: 20, base: null },
    { id: 'totem_shared_limit', i18n: 'r_totems', group: 'limits', mode: 'L', min: 1, max: 20, base: null },
    { id: 'cooldown_recovery_rate', i18n: 'r_cooldown', group: 'mechanics', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'skill_area_radius_percent', i18n: 'r_radius', group: 'mechanics', mode: 'Radius', min: 50, max: 150, base: 100 },
    { id: 'projectile_speed_scaled', i18n: 'r_projSpeed', group: 'mechanics', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'skill_chain_count_final', i18n: 'r_chains', group: 'mechanics', mode: 'Plus', min: 0, max: 3, base: 0 },
    { id: 'righteous_fire_burn_dps', i18n: 'r_rf', group: 'auras', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'death_aura_scaled_dps', i18n: 'r_deathAura', group: 'auras', mode: 'P', min: 50, max: 150, base: 100 },
  ];

  const BONUSES = [
    { key: 'zombies', i18n: 'b_zombies', perEnemy: false },
    { key: 'skeletons', i18n: 'b_skeletons', perEnemy: false },
    { key: 'spectres', i18n: 'b_spectres', perEnemy: false },
    { key: 'traps', i18n: 'b_traps', perEnemy: false },
    { key: 'mines', i18n: 'b_mines', perEnemy: false },
    { key: 'brands', i18n: 'b_brands', perEnemy: true },
  ];

  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let mounted = false;
  let active = false;
  let loaded = false;
  let loading = false;
  let saving = false;
  let loadFailed = false;
  let navRegistered = false;
  let activeSignal = undefined;
  let rootEl = null;
  let selectedPreset = 'default';
  let searchQuery = '';
  let categoryFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

  let hdr = null;
  let liveSummary = null;
  let loadErrNotice = null;
  let auraNotice = null;
  let pagerUi = null;
  let allSumUi = null;
  const groupCards = new Map();

  function makeDefaultFlat() {
    const f = { enabled: false };
    for (const r of ROWS) f['v:' + r.id] = '';
    for (const b of BONUSES) f['b:' + b.key] = '';
    return f;
  }

  let savedFlat = makeDefaultFlat();
  let draftFlat = makeDefaultFlat();
  let fieldErrors = {};
  const ctrlMap = new Map();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function st() {
    return V14_SKILLS_I18N[curLang()] || V14_SKILLS_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function roundAway(x) {
    return x < 0 ? -Math.floor(-x + 0.5) : Math.floor(x + 0.5);
  }

  function configToFlat(cfg) {
    const out = makeDefaultFlat();
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    out.enabled = Boolean(c.enabled);
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    for (const r of ROWS) {
      const v = vals[r.id];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (!Number.isInteger(n)) continue;
      if (r.mode === 'L') {
        if (n >= 1 && n <= 20) out['v:' + r.id] = String(n);
      } else if (r.mode === 'Plus') {
        if (n >= 1 && n <= 3) out['v:' + r.id] = String(n);
      } else if (n !== 100) {
        out['v:' + r.id] = String(n);
      }
    }
    const bonus = c.bonus && typeof c.bonus === 'object' ? c.bonus : {};
    for (const b of BONUSES) {
      const v = bonus[b.key];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (Number.isInteger(n) && n >= 1 && n <= 3) out['b:' + b.key] = String(n);
    }
    return out;
  }

  function readFlatDraft() { return { ...draftFlat }; }

  function isDirty() {
    if (!loaded) return false;
    return JSON.stringify(draftFlat) !== JSON.stringify(savedFlat);
  }

  function parseOptionalInt(raw, min, max) {
    const s = String(raw ?? '').trim();
    if (s === '') return { ok: true, value: null };
    if (!/^-?\d+$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isInteger(n) || n < min || n > max) return { ok: false, value: null };
    return { ok: true, value: n };
  }

  function validateFlat(flat, commitErrors = false) {
    const t = st();
    const errs = {};
    const values = {};
    const bonus = {};

    for (const r of ROWS) {
      const k = 'v:' + r.id;
      const parsed = parseOptionalInt(flat[k], r.min, r.max);
      if (!parsed.ok) {
        errs[k] = t.errInt(r.min, r.max);
      } else if (parsed.value !== null) {
        if (r.mode === 'L') values[r.id] = parsed.value;
        else if (r.mode === 'Plus') { if (parsed.value > 0) values[r.id] = parsed.value; }
        else if (parsed.value !== 100) values[r.id] = parsed.value;
      }
    }

    for (const b of BONUSES) {
      const k = 'b:' + b.key;
      const parsed = parseOptionalInt(flat[k], 0, 3);
      if (!parsed.ok) errs[k] = t.errInt(0, 3);
      else if (parsed.value !== null && parsed.value > 0) bonus[b.key] = parsed.value;
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
        bonus,
      },
    };
  }

  function ensureStudioNavRegistered() {
    if (navRegistered || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navRegistered = true;
    studioNav.register(VIEW_KEY, {
      save, discard,
      snapshots: () => bsAdmin.formulaSnapshots(VIEW_KEY, ROWS, st(), savedFlat, draftFlat)
    });
  }

  function syncNav() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
    updateHeaderDirty();
  }

  function updateHeaderDirty() {
    if (!hdr) return;
    const res = validateFlat(draftFlat, false);
    hdr.setDirtyState({ dirty: isDirty(), valid: res.ok, saving });
  }

  function setControlsLocked(locked, keys) {
    if (!keys) {
      if (hdr) hdr.setLocked(locked);
      for (const c of ctrlMap.values()) {
        c.ui.sync(draftFlat[c.flatKey] ?? '', fieldErrors[c.flatKey] || '', locked);
      }
      if (!locked) updateHeaderDirty();
      return;
    }
    const keySet = new Set(keys);
    if (keySet.has('enabled') && hdr?.onInput) hdr.onInput.disabled = locked;
    for (const [k, c] of ctrlMap.entries()) {
      if (!keySet.has(k)) continue;
      c.ui.sync(draftFlat[k] ?? '', fieldErrors[k] || '', locked);
    }
    if (!locked) updateHeaderDirty();
  }

  function updateGroupCounters() {
    const counts = { vaal: 0, reservation: 0, limits: 0, mechanics: 0, auras: 0 };
    for (const r of ROWS) {
      if ((draftFlat['v:' + r.id] || '').trim() !== '') counts[r.group]++;
    }
    for (const b of BONUSES) {
      if ((draftFlat['b:' + b.key] || '').trim() !== '') counts.limits++;
    }
    for (const [g, card] of groupCards.entries()) {
      card.setEditCount(counts[g] || 0);
    }
  }

  function syncInputsFromDraft() {
    if (hdr?.onInput) hdr.onInput.checked = Boolean(draftFlat.enabled);
    for (const [k, c] of ctrlMap.entries()) {
      c.ui.sync(draftFlat[k] ?? '', fieldErrors[k] || '', saving);
    }
    updateStatus();
    updatePreview();
    renderAllTable();
    updateGroupCounters();
    updateHeaderDirty();
  }

  function updateStatus() {
    const t = st();
    const p = validateFlat(draftFlat, false).payload;
    const hasEdits = Object.keys(p.values).length > 0 || Object.keys(p.bonus).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    if (hdr) {
      hdr.setStatus(!draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle), isAct ? 'ok' : '');
    }
    if (loadErrNotice) loadErrNotice.set(t.errLoad, loadFailed, 'danger');
  }

  function updatePreview() {
    if (!liveSummary) return;
    const t = st();
    const v = validateFlat(draftFlat, false).payload.values;
    const r2 = x => Math.round(x * 100) / 100;

    const vCostPct = v.vaal_soul_cost_required ?? 100;
    const vCapPct = v.vaal_soul_capacity ?? 100;
    const req = vCostPct === 100 ? 20 : Math.max(1, roundAway(20 * vCostPct / 100));
    const midCap = req * 2;
    const finalCap = vCapPct === 100 ? midCap : Math.max(req, Math.max(1, roundAway(midCap * vCapPct / 100)));

    const manaPct = v.mana_cost_final_multiplied ?? 100;
    const resvPct = v.reservation_required_total ?? 100;
    const effManaCost = r2(80 * manaPct / 100);
    const effReserved = resvPct === 100 ? 700 : Math.max(1, roundAway(700 * resvPct / 100));
    const unreserved = Math.max(0, 1000 - effReserved);
    const manaShort = effManaCost > unreserved;

    const cdPct = v.cooldown_recovery_rate ?? 100;
    const cdRate = r2(1.0 * cdPct / 100);
    const cdSec = cdRate > 0 ? r2(2.0 / cdRate) : 0;

    const radPct = v.skill_area_radius_percent ?? 100;
    const radOut = Math.max(-100, roundAway(100 * radPct / 100) - 100);
    const projPct = v.projectile_speed_scaled ?? 100;
    const chPlus = v.skill_chain_count_final ?? 0;
    const rfPct = v.righteous_fire_burn_dps ?? 100;
    const doPct = v.death_aura_scaled_dps ?? 100;

    liveSummary.setMetric('vaal', t.prevVaalLine(vCostPct, req, midCap, vCapPct, finalCap), {
      tone: (vCostPct !== 100 || vCapPct !== 100) ? 'accent' : '',
    });
    liveSummary.setMetric(
      'mana',
      manaShort ? t.prevManaShort(effManaCost, unreserved, effReserved) : t.prevManaOk(effManaCost, unreserved, effReserved),
      { tone: manaShort ? 'danger' : ((manaPct !== 100 || resvPct !== 100) ? 'accent' : '') }
    );
    liveSummary.setMetric(
      'cd',
      t.prevCdMech(cdRate, cdSec, radOut, projPct, 1 + chPlus),
      { tone: (cdPct !== 100 || radPct !== 100 || projPct !== 100 || chPlus > 0) ? 'accent' : '' }
    );
    liveSummary.setMetric(
      'auras',
      t.prevAurasLine(rfPct, doPct),
      { tone: (rfPct !== 100 || doPct !== 100) ? 'accent' : '' }
    );
  }

  function categoryLabel(group) {
    const t = st();
    if (group === 'vaal') return t.catVaal;
    if (group === 'reservation') return t.catReservation;
    if (group === 'limits') return t.catLimits;
    if (group === 'mechanics') return t.catMechanics;
    if (group === 'auras') return t.catAuras;
    return t.catAll;
  }

  function renderAllTable() {
    const tbody = byId('v1411Rows');
    if (!tbody) return;

    const t = st();
    const q = searchQuery.trim().toLowerCase();
    const entries = [
      ...ROWS.map(r => {
        const key = 'v:' + r.id;
        const raw = draftFlat[key]?.trim() || '';
        let valText;
        if (r.mode === 'L') valText = raw === '' ? t.atMostPh : `${t.atMost} ${raw}`;
        else if (r.mode === 'Plus') valText = raw === '' ? '0' : `+${raw}`;
        else valText = raw === '' ? '100%' : raw + '%';
        return {
          group: r.group,
          ru: V14_SKILLS_I18N.ru[r.i18n],
          en: V14_SKILLS_I18N.en[r.i18n],
          label: t[r.i18n],
          valText,
          changed: raw !== '',
          reset: () => {
            draftFlat[key] = '';
            delete fieldErrors[key];
            syncInputsFromDraft();
            syncNav();
          },
        };
      }),
      ...BONUSES.map(b => {
        const key = 'b:' + b.key;
        const raw = draftFlat[key]?.trim() || '';
        const lbl = b.perEnemy ? `${t[b.i18n]} (${t.perEnemyBadge})` : t[b.i18n];
        return {
          group: 'limits',
          ru: V14_SKILLS_I18N.ru[b.i18n],
          en: V14_SKILLS_I18N.en[b.i18n],
          label: lbl,
          valText: raw === '' ? '0' : `+${raw}`,
          changed: raw !== '',
          reset: () => {
            draftFlat[key] = '';
            delete fieldErrors[key];
            syncInputsFromDraft();
            syncNav();
          },
        };
      }),
    ];

    const filtered = entries.filter(e => {
      if (categoryFilter !== 'all' && e.group !== categoryFilter) return false;
      if (changedOnly && !e.changed) return false;
      if (!q) return true;
      return `${e.ru} ${e.en}`.toLowerCase().includes(q);
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    const editedTotal = entries.filter(e => e.changed).length;
    allSumUi?.setCount(entries.length, editedTotal);

    tbody.replaceChildren();
    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'muted';
      td.textContent = t.noResults;
      tr.append(td);
      tbody.append(tr);
    } else {
      for (const e of slice) {
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = e.label;
        const tdCat = document.createElement('td');
        tdCat.textContent = categoryLabel(e.group);
        const tdVal = document.createElement('td');
        tdVal.className = e.changed ? 'mono' : 'muted';
        tdVal.textContent = e.valText;
        const tdAct = document.createElement('td');
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'bsu-reset-btn' + (e.changed ? ' is-active' : '');
        rst.textContent = '↺';
        rst.disabled = saving || !e.changed;
        rst.setAttribute('aria-label', t.resetFieldAria(e.label));
        rst.onclick = e.reset;
        tdAct.append(rst);
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    if (pagerUi) pagerUi.update(tablePage, totalPages, loading);
  }

  function makeRowControl(spec) {
    const flatKey = 'v:' + spec.id;
    const inputId = 'v1411_f_' + spec.i18n;
    const isL = spec.mode === 'L';
    const isPlus = spec.mode === 'Plus';
    const ui = BSUI.createParamRow({
      formulaId: spec.id,
      fieldKey: flatKey,
      inputId,
      rangeId: isL ? undefined : inputId + '_rng',
      labelId: inputId + '_lbl',
      metaId: inputId + '_meta',
      errId: inputId + '_err',
      slider: !isL,
      min: spec.min,
      max: spec.max,
      step: 1,
      baseValue: isL ? null : (isPlus ? 0 : 100),
      defaultSlider: isPlus ? 0 : 100,
      unit: isL ? '' : (isPlus ? '' : '%'),
      rangeText: isL ? `${spec.min}–${spec.max}` : isPlus ? '+0–3' : `${spec.min}–${spec.max}%`,
      onChange: raw => {
        draftFlat[flatKey] = String(raw ?? '');
        validateFlat(draftFlat, true);
        syncInputsFromDraft();
        syncNav();
      },
    });
    ctrlMap.set(flatKey, { ui, spec, flatKey, kind: 'row' });
    return ui.el;
  }

  function makeBonusControl(bonusSpec) {
    const flatKey = 'b:' + bonusSpec.key;
    const inputId = 'v1411_b_' + bonusSpec.key;
    const ui = BSUI.createParamRow({
      fieldKey: flatKey,
      inputId,
      rangeId: inputId + '_rng',
      labelId: inputId + '_lbl',
      metaId: inputId + '_meta',
      errId: inputId + '_err',
      min: 0,
      max: 3,
      step: 1,
      baseValue: 0,
      defaultSlider: 0,
      unit: '',
      rangeText: '+0…3',
      compact: true,
      onChange: raw => {
        draftFlat[flatKey] = String(raw ?? '');
        validateFlat(draftFlat, true);
        syncInputsFromDraft();
        syncNav();
      },
    });
    ctrlMap.set(flatKey, { ui, bonusSpec, flatKey, kind: 'bonus' });
    return ui.el;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();
    groupCards.clear();
    root.classList.add('bsu-sheet');

    hdr = BSUI.createEditorHeader({
      prefix: 'v1411',
      titleId: 'v1411Title',
      statusId: 'v1411Status',
      descId: 'v1411CombatNote',
      onId: 'v1411On',
      onLabelId: 'v1411OnLbl',
      presetId: 'v1411Preset',
      presetLabelId: 'v1411PresetLbl',
      presetBtnId: 'v1411PresetBtn',
      presetApplyId: 'v1411PresetApply',
      badges: [{ id: 'v1411ScopeBadge', className: 'bsu-scope-badge' }],
      presets: [
        { value: 'default', optId: 'v1411PreDef' },
        { value: 'savings', optId: 'v1411PreSav' },
      ],
      onToggle: checked => {
        draftFlat.enabled = checked;
        updateStatus();
        updatePreview();
        syncNav();
      },
      onApplyPreset: val => applyPreset(val, true),
      onSave: () => save(),
      onDiscard: () => discard(),
    });

    loadErrNotice = BSUI.createNotice({
      id: 'v1411LoadErr',
      textId: 'v1411LoadErrText',
      retryId: 'v1411Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => load({ keepDraft: isDirty() }),
    });

    liveSummary = BSUI.createLiveSummary({
      id: 'v1411PreviewBox',
      titleId: 'v1411PreviewTitle',
      baseId: 'v1411BaseBadge',
      cols: 4,
      items: [
        { key: 'vaal', valueId: 'v1411PrevVaal' },
        { key: 'mana', valueId: 'v1411PrevMana' },
        { key: 'cd', valueId: 'v1411PrevCd' },
        { key: 'auras', valueId: 'v1411PrevAuras' },
      ],
    });

    const grid = BSUI.createGroupGrid('bsu-masonry');
    const colLeft = BSUI.createCardColumn();
    const colRight = BSUI.createCardColumn();

    const vaalCard = BSUI.createGroupCard({ id: 'v1411CardVaal', titleId: 'v1411Main' });
    for (const r of ROWS.filter(x => x.group === 'vaal')) vaalCard.body.append(makeRowControl(r));
    groupCards.set('vaal', vaalCard);

    const resvCard = BSUI.createGroupCard({ id: 'v1411CardResv', titleId: 'v1411Second' });
    for (const r of ROWS.filter(x => x.group === 'reservation')) resvCard.body.append(makeRowControl(r));
    groupCards.set('reservation', resvCard);

    const limitsCard = BSUI.createGroupCard({ id: 'v1411CardLimits', titleId: 'v1411More', fullWidth: true });
    const capsSub = BSUI.el('div', 'bsu-subsec-title');
    capsSub.id = 'v1411CapsSub';
    const capsGrid = BSUI.createGroupGrid();
    for (const r of ROWS.filter(x => x.group === 'limits')) capsGrid.append(makeRowControl(r));

    const bonusSub = BSUI.el('div', 'bsu-subsec-title');
    bonusSub.id = 'v1411BonusesSub';
    const bonusGrid = BSUI.createGroupGrid();
    for (const b of BONUSES) bonusGrid.append(makeBonusControl(b));
    limitsCard.body.append(capsSub, capsGrid, bonusSub, bonusGrid);
    groupCards.set('limits', limitsCard);

    const mechCard = BSUI.createGroupCard({ id: 'v1411CardMech', titleId: 'v1411MechSub', descId: 'v1411CdNote' });
    for (const r of ROWS.filter(x => x.group === 'mechanics')) mechCard.body.append(makeRowControl(r));
    groupCards.set('mechanics', mechCard);

    const auraCard = BSUI.createGroupCard({ id: 'v1411CardAuras', titleId: 'v1411AurasSum' });
    auraNotice = BSUI.createNotice({ id: 'v1411OutgoingNote', tone: 'info' });
    auraCard.body.append(auraNotice.el);
    for (const r of ROWS.filter(x => x.group === 'auras')) auraCard.body.append(makeRowControl(r));
    groupCards.set('auras', auraCard);

    // Balanced 2-column masonry: Left (Vaal 3 + Auras notice+2) ≈ Right (Reservation 2 + Mechanics 4), Limits 2x(1+3) full width below
    colLeft.append(vaalCard.el, auraCard.el);
    colRight.append(resvCard.el, mechCard.el);
    grid.append(colLeft, colRight, limitsCard.el);

    // Collapsible All Values summary table
    const tableCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = document.createElement('details');
    allDet.id = 'v1411AllDet';
    allDet.className = 'bsu-table-details';
    allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1411AllSum',
      titleId: 'v1411AllSumTitle',
      countId: 'v1411AllCount',
    });
    const allSum = allSumUi.sumEl;

    const tblTools = BSUI.el('div', 'bsu-filter-bar');

    const catWrap = BSUI.el('label', 'v14-tools');
    const catLbl = BSUI.el('span');
    catLbl.id = 'v1411CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1411CatSel';
    for (const [val, oid] of [
      ['all', 'v1411CatAll'],
      ['vaal', 'v1411CatVaal'],
      ['reservation', 'v1411CatResv'],
      ['limits', 'v1411CatLimits'],
      ['mechanics', 'v1411CatMech'],
      ['auras', 'v1411CatAuras'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      catSel.append(opt);
    }
    catWrap.append(catLbl, catSel);

    const searchInput = document.createElement('input');
    searchInput.id = 'v1411Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;

    const chgWrap = BSUI.el('label', 'v14-tools');
    const chgChk = document.createElement('input');
    chgChk.id = 'v1411ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = BSUI.el('span');
    chgLbl.id = 'v1411ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    tblTools.append(catWrap, searchInput, chgWrap);

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1411Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1411ThName', 'v1411ThCat', 'v1411ThVal', 'v1411ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1411Rows';
    table.append(thead, tbody);
    region.append(table);

    pagerUi = BSUI.createPager({
      id: 'v1411Pager',
      prevId: 'v1411PrevBtn',
      infoId: 'v1411PageOut',
      nextId: 'v1411NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTable(); } },
      onNext: () => { tablePage++; renderAllTable(); },
    });

    allDet.append(allSum, tblTools, region, pagerUi.el);
    tableCard.append(allDet);

    root.replaceChildren(hdr.el, loadErrNotice.el, liveSummary.el, grid, tableCard);
    window.bsPolish?.combat(root);

    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    searchInput.oninput = () => { searchQuery = searchInput.value || ''; tablePage = 1; renderAllTable(); };
    chgChk.onchange = () => { changedOnly = Boolean(chgChk.checked); tablePage = 1; renderAllTable(); };

    applyLocalization();
    syncInputsFromDraft();
  }

  function applyPreset(presetId, notifyUser = false) {
    selectedPreset = presetId || 'default';
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (selectedPreset === 'savings') {
      draftFlat['v:mana_cost_final_multiplied'] = '90';
    } else if (selectedPreset !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === selectedPreset);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values, bonus: {} });
      }
    }
    if (hdr?.presetSel) hdr.presetSel.value = selectedPreset;
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
    if (notifyUser) {
      const t = st();
      emitToast(t.toastPresetApplied(selectedPreset === 'savings' ? t.presetSavings : t.presetDefault), 'ok');
    }
  }

  function applyLocalization() {
    const t = st();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    setTxt('v1411Btn', t.btn);
    if (hdr) {
      hdr.localize({
        title: t.title,
        desc: t.combatNote,
        enable: t.on,
        presetsTitle: t.preset,
        presetLabels: { default: t.presetDefault, savings: t.presetSavings },
      });
      if (hdr.scopeBadges[0]) hdr.scopeBadges[0].textContent = t.leagueScope;
    }

    if (liveSummary) {
      liveSummary.localize({
        baseNote: t.baseNote,
        labels: {
          vaal: t.liveColVaal,
          mana: t.liveColMana,
          cd: t.liveColCd,
          auras: t.liveColAuras,
        },
      });
    }

    groupCards.get('vaal')?.setHeader(t.main, t.vaalDesc);
    groupCards.get('reservation')?.setHeader(t.second, t.resvDesc);
    groupCards.get('limits')?.setHeader(t.more, t.limitsDesc);
    groupCards.get('mechanics')?.setHeader(t.mechanicsSubhead, t.cooldownRateNote);
    groupCards.get('auras')?.setHeader(t.aurasGroupTitle);
    if (auraNotice) auraNotice.set(t.outgoingOnlyNote, true, 'info');

    setTxt('v1411CapsSub', t.capsSubhead);
    setTxt('v1411BonusesSub', t.bonusesSubhead);
    if (loadErrNotice?.actionBtn) loadErrNotice.actionBtn.textContent = t.retry;
    setTxt('v1411LoadErrText', t.errLoad);

    allSumUi?.localize(t.allValues);
    if (!allSumUi) setTxt('v1411AllSumTitle', t.allValues);
    setTxt('v1411CatLbl', t.category);
    setTxt('v1411CatAll', t.catAll);
    setTxt('v1411CatVaal', t.catVaal);
    setTxt('v1411CatResv', t.catReservation);
    setTxt('v1411CatLimits', t.catLimits);
    setTxt('v1411CatMech', t.catMechanics);
    setTxt('v1411CatAuras', t.catAuras);
    setTxt('v1411ChangedOnlyLbl', t.changedOnly);
    setTxt('v1411ThName', t.thName);
    setTxt('v1411ThCat', t.thCategory);
    setTxt('v1411ThVal', t.thValue);
    setTxt('v1411ThAct', t.thAction);
    if (pagerUi) pagerUi.localize({ prev: t.prev, next: t.next });

    const qIn = byId('v1411Query');
    if (qIn) {
      qIn.placeholder = t.search;
      qIn.setAttribute('aria-label', t.search);
    }
    const reg = byId('v1411Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

    for (const [, c] of ctrlMap.entries()) {
      if (c.kind === 'bonus') {
        const lbl = t[c.bonusSpec.i18n];
        c.ui.localize({
          label: lbl,
          baseText: c.bonusSpec.perEnemy ? `${t.perEnemyBadge} · +0` : `${BSUI.dict().basePrefix} +0`,
          rangeText: '+0…3',
          resetAria: t.resetFieldAria(lbl),
        });
      } else {
        const lbl = t[c.spec.i18n];
        const isL = c.spec.mode === 'L';
        const isPlus = c.spec.mode === 'Plus';
        c.ui.localize({
          label: isL ? `${lbl} · ${t.atMost}` : lbl,
          baseText: isL ? t.atMostPh : (isPlus ? `${BSUI.dict().basePrefix} 0` : undefined),
          emptyPlaceholder: isL ? t.atMostPh : undefined,
          emptyStateText: isL ? t.atMostPh : undefined,
          rangeText: isL ? `${t.atMost} ${c.spec.min}–${c.spec.max}` : isPlus ? '+0–3' : `${c.spec.min}–${c.spec.max}%`,
          resetAria: t.resetFieldAria(lbl),
        });
      }
    }

    validateFlat(draftFlat, true);
    syncInputsFromDraft();
  }

  async function load(opts = {}) {
    if (typeof BS14 === 'undefined' || typeof BS14.getSection !== 'function') return false;
    const isCurrent = loadReq.begin();
    const sig = opts.signal || (activeSignal && !activeSignal.aborted ? activeSignal : undefined);
    loading = true;
    const res = await BS14.getSection(SLUG, { signal: sig, isCurrent });
    if (!isCurrent()) return false;
    loading = false;

    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      loadFailed = true;
      updateStatus();
      return false;
    }

    const firstLoad = !loaded;
    const keepDraft = opts.keepDraft === true && loaded && isDirty();
    lastMeta = res.data.meta || lastMeta;
    savedFlat = configToFlat(res.data.config);
    loaded = true;
    loadFailed = false;

    if (!keepDraft) {
      draftFlat = { ...savedFlat };
      fieldErrors = {};
      syncInputsFromDraft();
    } else {
      updateStatus();
      updatePreview();
      updateHeaderDirty();
    }

    ensureStudioNavRegistered();
    if (firstLoad && typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
      studioNav.baseline(VIEW_KEY, readFlatDraft);
    } else if (!keepDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, { ...savedFlat });
    }
    updateHeaderDirty();
    if (rootEl && typeof BSUI !== 'undefined') BSUI.consumeFocusField(rootEl);
    return true;
  }

  async function save(opts = {}) {
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const v = validateFlat(draftFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      emitToast(Object.values(v.errors)[0] || st().errSave, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? st().errConflict
          : (res?.message || st().errSave);
        emitToast(msg, 'err');
        return false;
      }

      if (res.data.meta !== undefined) lastMeta = res.data.meta;
      const accepted = configToFlat(res.data.config);
      savedFlat = { ...accepted };
      draftFlat = { ...accepted };
      loaded = true;
      loadFailed = false;
      fieldErrors = {};
      syncInputsFromDraft();

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(st().toastSaved, 'ok');
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
    }
  }

  async function savePart(keys, opts = {}) {
    if (!Array.isArray(keys) || keys.length === 0) return save(opts);
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const partialFlat = { ...savedFlat };
    for (const k of keys) {
      if (k in draftFlat) partialFlat[k] = draftFlat[k];
    }
    const v = validateFlat(partialFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      emitToast(Object.values(v.errors)[0] || st().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true, keys);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        emitToast(res?.status === 409 ? st().errConflict : (res?.message || st().errSave), 'err');
        return false;
      }
      if (res.data.meta !== undefined) lastMeta = res.data.meta;
      const acceptedFull = configToFlat(res.data.config);
      const patch = {};
      for (const k of keys) {
        if (k in acceptedFull) {
          savedFlat[k] = acceptedFull[k];
          draftFlat[k] = acceptedFull[k];
          patch[k] = acceptedFull[k];
        }
      }
      syncInputsFromDraft();
      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, patch);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      return true;
    } finally {
      saving = false;
      setControlsLocked(false, keys);
    }
  }

  function discard() {
    draftFlat = { ...savedFlat };
    fieldErrors = {};
    selectedPreset = 'default';
    if (hdr?.presetSel) hdr.presetSel.value = 'default';
    syncInputsFromDraft();
    syncNav();
  }

  function mount(root) { buildDom(root); }

  function enter(root, signal) {
    active = true;
    activeSignal = signal || (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted ? studioSignal : undefined);
    buildDom(root);
    applyLocalization();
    window.bsPolish?.activate(VIEW_KEY);
    load({ signal: activeSignal, keepDraft: isDirty() });
    if (typeof BSUI !== 'undefined') BSUI.consumeFocusField(root);
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
    hdr?.closePresets();
    loadReq.cancel();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'gems',
      key: SLUG,
      readOnly: false,
      title: {
        ru: V14_SKILLS_I18N.ru.title,
        en: V14_SKILLS_I18N.en.title,
      },
      aliases: 'ваал ловушки мины клейма тотемы зомби големы mana brand mines trap minion totem перезарядка область цепочки снаряды cooldown area chains projectile rf death',
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    mount,
    enter,
    localize,
    leave,
    load,
    save,
    savePart,
    discard,
    applyPreset,
    readDraft: readFlatDraft,
    isDirty,
    getState: () => ({
      loaded, loading, loadFailed, active, selectedPreset,
      saved: { ...savedFlat },
      draft: { ...draftFlat },
    }),
    root: () => rootEl,
  };
})();

if (typeof window !== 'undefined') window.v14Skills = v14Skills;
