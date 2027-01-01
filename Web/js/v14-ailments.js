// Balance Studio V14-07 Nine ailments and curses (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_AILMENTS_I18N = {
  ru: {
    btn: 'Девять состояний и проклятия',
    title: 'Девять состояний и проклятия',
    main: 'Урон со временем',
    second: 'Стихии',
    more: 'Альтернативные состояния',
    on: 'Включить',
    preset: 'Пресеты раздела',
    presetDefault: 'Исходный (база 100%)',
    presetShort: 'Короткие состояния (90% DoT)',
    allValues: 'Сводная таблица всех параметров',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catDot: 'Урон со временем',
    catElements: 'Стихии',
    catAlt: 'Альтернативные состояния',
    catCurses: 'Проклятия',
    catDebuffs: 'Прокол, иссушение, кровь',
    catThreshold: 'Порог, пределы и замедление',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: 'База: стандартная игра (100%)',
    scopeDesc: 'Настраивает длительность и силу девяти состояний, проклятия, прокол, иссушение и порог состояний монстров.',
    atMost: 'Не больше',
    atMostPh: 'Без потолка',
    serverWide: 'Весь сервер',
    leagueScope: 'Слой лиги',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    dotDurationWarn: 'Увеличение длительности поджога, кровотечения или отравления повышает суммарный урон эффекта за время действия. Шанс наложения и DPS не меняются.',
    dotDurationBoostAlert: 'Внимание: длительность урона со временем увеличена — суммарный урон за полное время действия выше базового!',
    altSharedBanner: 'Одна общая пара регуляторов действует сразу на три альтернативных состояния: Опаление, Хрупкость и Ошеломление.',
    altScorch: 'Опаление',
    altBrittle: 'Хрупкость',
    altSap: 'Ошеломление',
    cursesGroup: 'Проклятия',
    cursesNote: 'Предел проклятий применяется отдельно от лимита меток. При нулевом базовом пределе бонус не выдаётся.',
    debuffsGroup: 'Прокол · Иссушение · Осквернённая кровь',
    debuffsNote: 'Для прокола регулируются длительность, число попаданий при создании и запас урона; убывание зарядов не перемножается повторно.',
    thresholdGroup: 'Порог монстров · пределы · замедление',
    monsterThresholdLbl: 'Порог состояний монстров',
    monsterThresholdHint: 'Общесерверный коэффициент порога состояний монстров (база 1, от 0 до 100, шаг 0.01). Значение 0 возвращает расчёт к базовому здоровью.',
    capsNote: 'Пределы охлаждения и шока сохраняют особые источники до 100%. Замедление можно только ослаблять (50–100%), сохраняя заморозку, пол боссов и потолок 90%.',
    liveColDot: 'Поджог 1 000 DPS · итог за длительность',
    liveColAlt: 'Опаление / Хрупкость / Ошеломление',
    liveColCurse: 'Проклятия и предел',
    liveColSlow: 'Замедление и порог монстров',
    prevDotTotal: (igSec, igTot, blTot, poTot) => `Поджог ${igSec} с → ${igTot} ур. · кровь ${blTot} · яд ${poTot}`,
    prevDotLine: (ig, bl, po) => `Длительность: поджог 4 с → ${ig} с · кровотечение 5 с → ${bl} с · отравление 2 с → ${po} с`,
    prevAltLine: (dur, sc, br, sp) => `${dur} с · Опаление ${sc}% · Хрупкость ${br}% · Ошеломление ${sp}%`,
    prevCurseLine: (eff, capTxt) => `Сила ${eff}% · предел: ${capTxt}`,
    prevCurseNoCap: 'без потолка',
    prevCurseCapSample: cap => `не больше ${cap} (из 4 → ${Math.min(4, cap)})`,
    prevSlowLine: (chRes, slRes) => `Охлажд. 20% → ${chRes} · монстр 30% → ${slRes}`,
    prevThresholdLine: (val, isZero) => isZero
      ? 'Порог монстров: 0 (базовое здоровье)'
      : `Порог монстров: ×${val}`,
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры состояний и проклятий',
    resetFieldAria: lbl => `Вернуть базовое значение: ${lbl}`,
    errLoad: 'Не удалось загрузить параметры состояний и проклятий.',
    errSave: 'Не удалось сохранить параметры состояний и проклятий.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max}.`,
    errThreshold: 'Введите число от 0 до 100 с шагом 0.01.',
    toastSaved: 'Настройки состояний и проклятий сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
    r_ignite: 'Поджог',
    r_bleed: 'Кровотечение',
    r_poison: 'Отравление',
    r_chill: 'Охлаждение',
    r_freeze: 'Заморозка',
    r_shock: 'Шок',
    r_altDur: 'Общая длительность',
    r_altEff: 'Общая сила',
    r_curseEff: 'Сила проклятий',
    r_curseCap: 'Предел проклятий',
    r_impaleDur: 'Прокол · время',
    r_impaleHits: 'Прокол · попадания',
    r_impaleDmg: 'Прокол · запас урона',
    r_withered: 'Иссушение · урон хаосом за заряд',
    r_cbDps: 'Осквернённая кровь · урон в секунду',
    r_chillSlow: 'Замедление от охлаждения',
    r_chillCap: 'Предел охлаждения',
    r_shockCap: 'Предел шока',
    r_monSlow: 'Замедление действий монстров',
  },
  en: {
    btn: 'Nine ailments and curses',
    title: 'Nine ailments and curses',
    main: 'Damage over time',
    second: 'Elements',
    more: 'Alternate ailments',
    on: 'Enable',
    preset: 'Section presets',
    presetDefault: 'Default (base 100%)',
    presetShort: 'Short ailments (90% DoT)',
    allValues: 'All parameters summary table',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catDot: 'Damage over time',
    catElements: 'Elements',
    catAlt: 'Alternate ailments',
    catCurses: 'Curses',
    catDebuffs: 'Impale, withered, blood',
    catThreshold: 'Threshold, caps & slowdown',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: 'Base: standard game (100%)',
    scopeDesc: 'Tunes duration and magnitude of all nine ailments, curses, impale, withered, and server-wide monster ailment threshold.',
    atMost: 'At most',
    atMostPh: 'No cap',
    serverWide: 'Server-wide',
    leagueScope: 'League layer',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    dotDurationWarn: 'Increasing ignite, bleeding, or poison duration raises total damage dealt over the full duration. DPS and infliction chance stay unchanged.',
    dotDurationBoostAlert: 'Warning: DoT duration is increased — total damage over full duration exceeds vanilla!',
    altSharedBanner: 'One shared pair of controls governs all three alternate ailments together: Scorch, Brittle, and Sap.',
    altScorch: 'Scorch',
    altBrittle: 'Brittle',
    altSap: 'Sap',
    cursesGroup: 'Curses',
    cursesNote: 'Curse cap is independent of mark limits. Zero base curses never receives a bonus.',
    debuffsGroup: 'Impale · Withered · Corrupted Blood',
    debuffsNote: 'Impale tunes duration, initial hit count, and stored damage; remaining hit decay is never multiplied again.',
    thresholdGroup: 'Monster threshold · caps · slowdown',
    monsterThresholdLbl: 'Monster ailment threshold',
    monsterThresholdHint: 'Server-wide monster ailment threshold scaling (base 1, 0 to 100, step 0.01). Setting 0 reverts to base life.',
    capsNote: 'Chill and shock caps preserve special sources up to 100%. Slowdown can only be softened (50–100%), keeping freeze, boss floors, and the 90% cap intact.',
    liveColDot: 'Ignite 1,000 DPS · total over duration',
    liveColAlt: 'Scorch / Brittle / Sap',
    liveColCurse: 'Curses & cap',
    liveColSlow: 'Slowdown & monster threshold',
    prevDotTotal: (igSec, igTot, blTot, poTot) => `Ignite ${igSec} s → ${igTot} dmg · bleed ${blTot} · poison ${poTot}`,
    prevDotLine: (ig, bl, po) => `Durations: Ignite 4 s → ${ig} s · Bleeding 5 s → ${bl} s · Poison 2 s → ${po} s`,
    prevAltLine: (dur, sc, br, sp) => `${dur} s · Scorch ${sc}% · Brittle ${br}% · Sap ${sp}%`,
    prevCurseLine: (eff, capTxt) => `Effect ${eff}% · cap: ${capTxt}`,
    prevCurseNoCap: 'no cap',
    prevCurseCapSample: cap => `at most ${cap} (4 → ${Math.min(4, cap)})`,
    prevSlowLine: (chRes, slRes) => `20% chill → ${chRes} · 30% monster → ${slRes}`,
    prevThresholdLine: (val, isZero) => isZero
      ? 'Monster threshold: 0 (base life)'
      : `Monster threshold: ×${val}`,
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All ailment and curse parameters',
    resetFieldAria: lbl => `Reset to base value: ${lbl}`,
    errLoad: 'Could not load ailment and curse settings.',
    errSave: 'Could not save ailment and curse settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}.`,
    errThreshold: 'Enter a number from 0 to 100 in 0.01 steps.',
    toastSaved: 'Ailment and curse settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
    r_ignite: 'Ignite',
    r_bleed: 'Bleeding',
    r_poison: 'Poison',
    r_chill: 'Chill',
    r_freeze: 'Freeze',
    r_shock: 'Shock',
    r_altDur: 'Shared duration',
    r_altEff: 'Shared effect',
    r_curseEff: 'Curse effect',
    r_curseCap: 'Curse cap',
    r_impaleDur: 'Impale duration',
    r_impaleHits: 'Impale hits',
    r_impaleDmg: 'Impale stored damage',
    r_withered: 'Withered chaos taken per stack',
    r_cbDps: 'Corrupted Blood DPS',
    r_chillSlow: 'Chill slowdown',
    r_chillCap: 'Chill cap',
    r_shockCap: 'Shock cap',
    r_monSlow: 'Monster action slowdown',
  }
};

const v14Ailments = (() => {
  const VIEW_KEY = 'v1407';
  const SLUG = 'ailments';
  const PAGE_SIZE = 12;
  const SYS_THRESH_KEY = 'monster_ailment_threshold_scaling';

  const ROWS = [
    { id: 'ignite_base_duration_seconds', i18n: 'r_ignite', group: 'dot', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'bleed_base_duration_seconds', i18n: 'r_bleed', group: 'dot', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'poison_base_seconds', i18n: 'r_poison', group: 'dot', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'chill_duration_seconds', i18n: 'r_chill', group: 'elements', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'freeze_duration_seconds', i18n: 'r_freeze', group: 'elements', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'shock_duration_seconds', i18n: 'r_shock', group: 'elements', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'alternate_ailment_duration_seconds', i18n: 'r_altDur', group: 'alternate', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'alternate_ailment_effect', i18n: 'r_altEff', group: 'alternate', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'curse_magnitude_factor', i18n: 'r_curseEff', group: 'curses', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'wave15_curse_limit', i18n: 'r_curseCap', group: 'curses', mode: 'L', min: 1, max: 20, base: null },
    { id: 'impale_duration_scaled', i18n: 'r_impaleDur', group: 'debuffs', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'impale_hits_total', i18n: 'r_impaleHits', group: 'debuffs', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'impale_stored_damage', i18n: 'r_impaleDmg', group: 'debuffs', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'withered_stack_chaos_taken_pct', i18n: 'r_withered', group: 'debuffs', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'corrupted_blood_on_hit_dps', i18n: 'r_cbDps', group: 'debuffs', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'player_ailment_action_factor', i18n: 'r_chillSlow', group: 'threshold_slow', mode: 'Chill', min: 50, max: 100, base: 100 },
    { id: 'ailment_chill_cap', i18n: 'r_chillCap', group: 'threshold_slow', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'ailment_shock_cap', i18n: 'r_shockCap', group: 'threshold_slow', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'monster_action_speed_factor', i18n: 'r_monSlow', group: 'threshold_slow', mode: 'Slow', min: 50, max: 100, base: 100 },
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

  function makeDefaultFlat() {
    const f = { enabled: false };
    for (const r of ROWS) f['v:' + r.id] = '';
    f['sys:' + SYS_THRESH_KEY] = '';
    return f;
  }

  let savedFlat = makeDefaultFlat();
  let draftFlat = makeDefaultFlat();
  let fieldErrors = {};

  let ui = null;
  const paramRows = new Map();
  const groupCards = {};

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function at() {
    return V14_AILMENTS_I18N[curLang()] || V14_AILMENTS_I18N.ru;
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

  function configToFlat(cfg) {
    const out = makeDefaultFlat();
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    out.enabled = Boolean(c.enabled);
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    for (const r of ROWS) {
      const v = vals[r.id];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (Number.isInteger(n) && (r.mode === 'L' || n !== 100)) {
        out['v:' + r.id] = String(n);
      }
    }
    const sys = c.system && typeof c.system === 'object' ? c.system : {};
    if (sys[SYS_THRESH_KEY] !== undefined && sys[SYS_THRESH_KEY] !== null) {
      const s = Number(sys[SYS_THRESH_KEY]);
      if (Number.isFinite(s) && s >= 0 && s <= 100 && Math.abs(s - 1) > 1e-9) {
        out['sys:' + SYS_THRESH_KEY] = String(Math.round(s * 100) / 100);
      }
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

  function parseOptionalThreshold(raw) {
    const s = String(raw ?? '').trim().replace(',', '.');
    if (s === '') return { ok: true, value: null };
    if (!/^\d+(?:\.\d{1,2})?$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isFinite(n) || n < 0 || n > 100) return { ok: false, value: null };
    const rounded = Math.round(n * 100) / 100;
    return { ok: true, value: Math.abs(rounded - 1) <= 1e-9 ? null : rounded };
  }

  function validateFlat(flat, commitErrors = false) {
    const t = at();
    const errs = {};
    const values = {};
    const system = {};

    for (const r of ROWS) {
      const k = 'v:' + r.id;
      const parsed = parseOptionalInt(flat[k], r.min, r.max);
      if (!parsed.ok) errs[k] = t.errInt(r.min, r.max);
      else if (parsed.value !== null && (r.mode === 'L' || parsed.value !== 100)) values[r.id] = parsed.value;
    }

    const sysKey = 'sys:' + SYS_THRESH_KEY;
    const th = parseOptionalThreshold(flat[sysKey]);
    if (!th.ok) errs[sysKey] = t.errThreshold;
    else if (th.value !== null) system[SYS_THRESH_KEY] = th.value;

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
        system,
      },
    };
  }

  function ensureStudioNavRegistered() {
    if (navRegistered || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navRegistered = true;
    studioNav.register(VIEW_KEY, {
      save, discard,
      snapshots: () => bsAdmin.formulaSnapshots(VIEW_KEY, ROWS, at(), savedFlat, draftFlat)
    });
  }

  function syncNav() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
    if (ui) {
      const check = validateFlat(draftFlat, false);
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: check.ok, saving });
    }
  }

  function setControlsLocked(locked) {
    if (ui) ui.hdr.setLocked(locked);
    syncInputsFromDraft(locked);
  }

  function syncInputsFromDraft(forceLocked) {
    const locked = forceLocked !== undefined ? forceLocked : saving;
    if (ui && ui.hdr.onInput) ui.hdr.onInput.checked = Boolean(draftFlat.enabled);

    for (const [k, rowUi] of paramRows.entries()) {
      rowUi.sync(draftFlat[k] ?? '', fieldErrors[k] || '', locked);
    }

    updateGroupCounts();
    updateStatus();
    updatePreview();
    renderAllTable();
  }

  function updateGroupCounts() {
    const countGroup = grp => ROWS.filter(r => r.group === grp && Boolean(draftFlat['v:' + r.id]?.trim())).length;
    groupCards.dot?.setEditCount(countGroup('dot'));
    groupCards.elements?.setEditCount(countGroup('elements'));
    groupCards.alternate?.setEditCount(countGroup('alternate'));
    groupCards.curses?.setEditCount(countGroup('curses'));
    groupCards.debuffs?.setEditCount(countGroup('debuffs'));
    groupCards.threshold_slow?.setEditCount(countGroup('threshold_slow') + (draftFlat['sys:' + SYS_THRESH_KEY]?.trim() ? 1 : 0));
  }

  function updateStatus() {
    const t = at();
    const check = validateFlat(draftFlat, false);
    const v = check.payload;
    const hasEdits = Object.keys(v.values).length > 0 || Object.keys(v.system).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    if (ui) {
      ui.hdr.setStatus(!draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle), isAct ? 'ok' : '');
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: check.ok, saving });
      ui.loadErr.set(t.errLoad, loadFailed, 'danger');
    }
  }

  function updatePreview() {
    if (!ui) return;
    const t = at();
    const v = validateFlat(draftFlat, false).payload;
    const round2 = x => Math.round(x * 100) / 100;

    const igPct = v.values.ignite_base_duration_seconds ?? 100;
    const blPct = v.values.bleed_base_duration_seconds ?? 100;
    const poPct = v.values.poison_base_seconds ?? 100;

    const ig = round2(4 * igPct / 100);
    const bl = round2(5 * blPct / 100);
    const po = round2(2 * poPct / 100);
    const igTot = Math.round(1000 * ig);
    const blTot = Math.round(1000 * bl);
    const poTot = Math.round(500 * po);
    const dotLonger = igPct > 100 || blPct > 100 || poPct > 100;

    const altDur = round2(4 * (v.values.alternate_ailment_duration_seconds ?? 100) / 100);
    const altEff = v.values.alternate_ailment_effect ?? 100;
    const sc = round2(30 * altEff / 100);
    const br = round2(6 * altEff / 100);
    const sp = round2(20 * altEff / 100);

    const curseEff = v.values.curse_magnitude_factor ?? 100;
    const curseCap = v.values.wave15_curse_limit ?? null;
    const capTxt = curseCap === null ? t.prevCurseNoCap : t.prevCurseCapSample(curseCap);

    const chPct = v.values.player_ailment_action_factor ?? 100;
    const chRes = round2(1 - (20 * chPct / 100) / 100);
    const slPct = v.values.monster_action_speed_factor ?? 100;
    const slRes = round2(Math.min(0.9, 1 - 30 * slPct / 10000));

    const threshVal = v.system[SYS_THRESH_KEY] ?? 1;
    const isZero = Math.abs(threshVal) < 1e-9;

    ui.live.setMetric('dot', t.prevDotTotal(ig, igTot, blTot, poTot), {
      tone: dotLonger ? 'warn' : (igPct < 100 || blPct < 100 || poPct < 100 ? 'boosted' : ''),
      sub: t.prevDotLine(ig, bl, po),
    });
    ui.live.setMetric('alt', t.prevAltLine(altDur, sc, br, sp), {
      tone: altEff !== 100 || altDur !== 4 ? 'boosted' : '',
    });
    ui.live.setMetric('curse', t.prevCurseLine(curseEff, capTxt), {
      tone: curseEff !== 100 || curseCap !== null ? 'boosted' : '',
    });
    ui.live.setMetric('slow', t.prevSlowLine(chRes, slRes), {
      tone: chPct !== 100 || slPct !== 100 || threshVal !== 1 ? 'boosted' : '',
      sub: t.prevThresholdLine(threshVal, isZero),
    });
    ui.live.setFoot(dotLonger ? t.dotDurationBoostAlert : '', dotLonger ? 'warn' : '');
  }

  function categoryLabel(group) {
    const t = at();
    if (group === 'dot') return t.catDot;
    if (group === 'elements') return t.catElements;
    if (group === 'alternate') return t.catAlt;
    if (group === 'curses') return t.catCurses;
    if (group === 'debuffs') return t.catDebuffs;
    if (group === 'threshold_slow') return t.catThreshold;
    return t.catAll;
  }

  function renderAllTable() {
    const tbody = byId('v1407Rows');
    if (!tbody || !ui) return;

    const t = at();
    const q = searchQuery.trim().toLowerCase();
    const entries = [
      ...ROWS.map(r => ({
        kind: 'formula',
        row: r,
        group: r.group,
        ru: V14_AILMENTS_I18N.ru[r.i18n],
        en: V14_AILMENTS_I18N.en[r.i18n],
        label: t[r.i18n],
      })),
      {
        kind: 'system',
        group: 'threshold_slow',
        ru: V14_AILMENTS_I18N.ru.monsterThresholdLbl,
        en: V14_AILMENTS_I18N.en.monsterThresholdLbl,
        label: `${t.monsterThresholdLbl} (${t.serverWide})`,
      },
    ];

    const filtered = entries.filter(e => {
      if (categoryFilter !== 'all' && e.group !== categoryFilter) return false;
      const key = e.kind === 'system' ? ('sys:' + SYS_THRESH_KEY) : ('v:' + e.row.id);
      const changed = Boolean(draftFlat[key]?.trim());
      if (changedOnly && !changed) return false;
      if (!q) return true;
      return `${e.ru} ${e.en}`.toLowerCase().includes(q);
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    const editedTotal = entries.filter(e => {
      const key = e.kind === 'system' ? ('sys:' + SYS_THRESH_KEY) : ('v:' + e.row.id);
      return Boolean(draftFlat[key]?.trim());
    }).length;
    ui.allSumUi?.setCount(entries.length, editedTotal);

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
        const key = e.kind === 'system' ? ('sys:' + SYS_THRESH_KEY) : ('v:' + e.row.id);
        const raw = draftFlat[key]?.trim() || '';
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = e.label;
        const tdCat = document.createElement('td');
        tdCat.textContent = categoryLabel(e.group);
        const tdVal = document.createElement('td');
        if (e.kind === 'system') tdVal.textContent = raw === '' ? '×1' : '×' + raw;
        else if (e.row.mode === 'L') tdVal.textContent = raw === '' ? t.atMostPh : `${t.atMost} ${raw}`;
        else tdVal.textContent = raw === '' ? '100%' : raw + '%';

        const tdAct = document.createElement('td');
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'bsu-reset-btn' + (raw !== '' ? ' is-active' : '');
        rst.textContent = '↺';
        rst.disabled = saving || raw === '';
        rst.setAttribute('aria-label', t.resetFieldAria(e.label));
        rst.onclick = () => {
          draftFlat[key] = '';
          delete fieldErrors[key];
          syncInputsFromDraft();
          syncNav();
        };
        tdAct.append(rst);
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    ui.pager.update(tablePage, totalPages, saving);
  }

  function makeFieldRow(spec) {
    const flatKey = 'v:' + spec.id;
    const inputId = 'v1407_f_' + spec.i18n;
    const isL = spec.mode === 'L';
    const rowUi = BSUI.createParamRow({
      formulaId: spec.id,
      fieldKey: flatKey,
      inputId,
      rangeId: inputId + '_rng',
      errId: inputId + '_err',
      labelId: inputId + '_lbl',
      min: spec.min,
      max: spec.max,
      step: '1',
      slider: !isL,
      baseValue: isL ? null : 100,
      unit: isL ? '' : '%',
      rangeText: isL ? `${spec.min}–${spec.max}` : `${spec.min}–${spec.max}%`,
      onChange: val => {
        draftFlat[flatKey] = val;
        const v = validateFlat(draftFlat, false);
        fieldErrors[flatKey] = v.errors[flatKey] || '';
        syncInputsFromDraft();
        syncNav();
      },
    });
    paramRows.set(flatKey, rowUi);
    return rowUi.el;
  }

  function makeThresholdRow() {
    const flatKey = 'sys:' + SYS_THRESH_KEY;
    const rowUi = BSUI.createParamRow({
      fieldKey: flatKey,
      inputId: 'v1407MonsterThreshold',
      errId: 'v1407MonsterThresholdErr',
      labelId: 'v1407MonsterThresholdLbl',
      hintId: 'v1407MonsterThresholdHint',
      min: 0,
      max: 100,
      step: '0.01',
      slider: false,
      baseValue: 1,
      unit: '×',
      rangeText: '0–100',
      onChange: val => {
        const parsed = parseOptionalThreshold(val);
        draftFlat[flatKey] = (parsed.ok && parsed.value === null) ? '' : val;
        const v = validateFlat(draftFlat, false);
        fieldErrors[flatKey] = v.errors[flatKey] || '';
        syncInputsFromDraft();
        syncNav();
      },
    });
    paramRows.set(flatKey, rowUi);
    return rowUi.el;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    root.classList.add('bsu-sheet-host');
    paramRows.clear();

    const sheet = BSUI.el('div', 'bsu-sheet');

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1407',
      titleId: 'v1407Title',
      statusId: 'v1407Status',
      descId: 'v1407ScopeDesc',
      onId: 'v1407On',
      onLabelId: 'v1407OnLbl',
      presetId: 'v1407Preset',
      presetLabelId: 'v1407PresetLbl',
      presets: [
        { value: 'default', optId: 'v1407PreDef' },
        { value: 'short_ailments', optId: 'v1407PreShort' },
      ],
      badges: [{ id: 'v1407ScopeBadge', className: 'bsu-scope-badge' }],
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

    const loadErr = BSUI.createNotice({
      id: 'v1407LoadErr',
      textId: 'v1407LoadErrText',
      retryId: 'v1407Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => load({ keepDraft: isDirty() }),
    });

    const live = BSUI.createLiveSummary({
      id: 'v1407PreviewBox',
      titleId: 'v1407PreviewTitle',
      baseId: 'v1407BaseBadge',
      items: [
        { key: 'dot', valueId: 'v1407PrevDotTotal', subId: 'v1407PrevDot' },
        { key: 'alt', valueId: 'v1407PrevAlt' },
        { key: 'curse', valueId: 'v1407PrevCurse' },
        { key: 'slow', valueId: 'v1407PrevSlow', subId: 'v1407PrevThreshold' },
      ],
    });

    const grid = BSUI.createGroupGrid('bsu-masonry');
    const colLeft = BSUI.createCardColumn();
    const colRight = BSUI.createCardColumn();

    const cDot = BSUI.createGroupCard({ id: 'v1407CardDot', titleId: 'v1407Main' });
    const dotWarn = BSUI.createNotice({ id: 'v1407DotWarn', tone: 'warn' });
    cDot.body.append(dotWarn.el, makeFieldRow(ROWS[0]), makeFieldRow(ROWS[1]), makeFieldRow(ROWS[2]));

    const cElem = BSUI.createGroupCard({ id: 'v1407CardElem', titleId: 'v1407Second' });
    cElem.body.append(makeFieldRow(ROWS[3]), makeFieldRow(ROWS[4]), makeFieldRow(ROWS[5]));

    const cAlt = BSUI.createGroupCard({ id: 'v1407CardAlt', titleId: 'v1407More', descId: 'v1407AltBanner' });
    const altBadges = BSUI.el('div', 'v14-tools');
    for (const bid of ['v1407AltScorch', 'v1407AltBrittle', 'v1407AltSap']) {
      const sp = BSUI.el('span', 'badge');
      sp.id = bid;
      altBadges.append(sp);
    }
    cAlt.body.append(altBadges, makeFieldRow(ROWS[6]), makeFieldRow(ROWS[7]));

    const cCurses = BSUI.createGroupCard({ id: 'v1407CardCurses', titleId: 'v1407CursesTitle', descId: 'v1407CursesNote' });
    cCurses.body.append(makeFieldRow(ROWS[8]), makeFieldRow(ROWS[9]));

    const cDebuffs = BSUI.createGroupCard({ id: 'v1407CardDebuffs', titleId: 'v1407DebuffsTitle', descId: 'v1407DebuffsNote' });
    cDebuffs.body.append(makeFieldRow(ROWS[10]), makeFieldRow(ROWS[11]), makeFieldRow(ROWS[12]), makeFieldRow(ROWS[13]), makeFieldRow(ROWS[14]));

    const cThresh = BSUI.createGroupCard({
      id: 'v1407CardThresh',
      titleId: 'v1407ThreshTitle',
      descId: 'v1407CapsNote',
      scopeBadgeId: 'v1407ServerWideBadge',
    });
    cThresh.body.append(makeThresholdRow(), makeFieldRow(ROWS[16]), makeFieldRow(ROWS[17]), makeFieldRow(ROWS[15]), makeFieldRow(ROWS[18]));

    groupCards.dot = cDot;
    groupCards.elements = cElem;
    groupCards.alternate = cAlt;
    groupCards.curses = cCurses;
    groupCards.debuffs = cDebuffs;
    groupCards.threshold_slow = cThresh;

    colLeft.append(cDot.el, cCurses.el, cDebuffs.el);
    colRight.append(cElem.el, cAlt.el, cThresh.el);
    grid.append(colLeft, colRight);

    const tblCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = document.createElement('details');
    allDet.id = 'v1407AllDet';
    allDet.className = 'bsu-table-details';
    const allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1407AllSum',
      titleId: 'v1407AllSumTitle',
      countId: 'v1407AllCount',
    });
    const allSum = allSumUi.sumEl;

    const filterBar = BSUI.el('div', 'bsu-filter-bar');
    const catSel = document.createElement('select');
    catSel.id = 'v1407CatSel';
    for (const [val, oid] of [
      ['all', 'v1407CatAll'],
      ['dot', 'v1407CatDot'],
      ['elements', 'v1407CatElem'],
      ['alternate', 'v1407CatAlt'],
      ['curses', 'v1407CatCurses'],
      ['debuffs', 'v1407CatDebuffs'],
      ['threshold_slow', 'v1407CatThresh'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      catSel.append(opt);
    }

    const searchInput = document.createElement('input');
    searchInput.id = 'v1407Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;

    const chgWrap = BSUI.el('label', 'v14-tools');
    const chgChk = document.createElement('input');
    chgChk.id = 'v1407ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = BSUI.el('span');
    chgLbl.id = 'v1407ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    filterBar.append(catSel, searchInput, chgWrap);

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1407Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1407ThName', 'v1407ThCat', 'v1407ThVal', 'v1407ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1407Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = BSUI.createPager({
      id: 'v1407Pager',
      prevId: 'v1407PrevBtn',
      infoId: 'v1407PageOut',
      nextId: 'v1407NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTable(); } },
      onNext: () => { tablePage++; renderAllTable(); },
    });

    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    searchInput.oninput = () => { searchQuery = searchInput.value || ''; tablePage = 1; renderAllTable(); };
    chgChk.onchange = () => { changedOnly = Boolean(chgChk.checked); tablePage = 1; renderAllTable(); };

    allDet.append(allSum, filterBar, region, pager.el);
    tblCard.append(allDet);

    sheet.append(hdr.el, loadErr.el, live.el, grid, tblCard);
    root.replaceChildren(sheet);

    ui = { hdr, loadErr, live, dotWarn, pager, searchInput, catSel, allSumUi };
    applyLocalization();
    syncInputsFromDraft();
  }

  function applyPreset(presetId, notify = false) {
    selectedPreset = presetId || 'default';
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (selectedPreset === 'short_ailments') {
      draftFlat['v:ignite_base_duration_seconds'] = '90';
      draftFlat['v:bleed_base_duration_seconds'] = '90';
      draftFlat['v:poison_base_seconds'] = '90';
    } else if (selectedPreset !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === selectedPreset);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values, system: {} });
      }
    }
    if (ui && ui.hdr.presetSel) ui.hdr.presetSel.value = selectedPreset;
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
    if (notify) {
      const t = at();
      emitToast(t.toastPresetApplied(selectedPreset === 'short_ailments' ? t.presetShort : t.presetDefault), 'info');
    }
  }

  function applyLocalization() {
    const t = at();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    setTxt('v1407Btn', t.btn);
    if (ui) {
      ui.hdr.localize({
        title: t.title,
        desc: t.scopeDesc,
        enable: t.on,
        presetsTitle: t.preset,
        presetLabels: { default: t.presetDefault, short_ailments: t.presetShort },
      });
      if (ui.hdr.scopeBadges[0]) ui.hdr.scopeBadges[0].textContent = t.leagueScope;
      ui.loadErr.actionBtn.textContent = t.retry;
      ui.dotWarn.set(t.dotDurationWarn, true, 'warn');
      ui.live.localize({
        baseNote: t.baseNote,
        labels: {
          dot: t.liveColDot,
          alt: t.liveColAlt,
          curse: t.liveColCurse,
          slow: t.liveColSlow,
        },
      });
      ui.pager.localize({ prev: t.prev, next: t.next });
      ui.searchInput.placeholder = t.search;
      ui.searchInput.setAttribute('aria-label', t.search);
      ui.catSel.setAttribute('aria-label', t.category);
    }

    groupCards.dot?.setHeader(t.main, '');
    groupCards.elements?.setHeader(t.second, '');
    groupCards.alternate?.setHeader(t.more, t.altSharedBanner);
    groupCards.curses?.setHeader(t.cursesGroup, t.cursesNote);
    groupCards.debuffs?.setHeader(t.debuffsGroup, t.debuffsNote);
    groupCards.threshold_slow?.setHeader(t.thresholdGroup, t.capsNote, t.serverWide);

    setTxt('v1407AltScorch', t.altScorch);
    setTxt('v1407AltBrittle', t.altBrittle);
    setTxt('v1407AltSap', t.altSap);
    ui?.allSumUi?.localize(t.allValues);
    if (!ui?.allSumUi) setTxt('v1407AllSumTitle', t.allValues);
    setTxt('v1407CatAll', t.catAll);
    setTxt('v1407CatDot', t.catDot);
    setTxt('v1407CatElem', t.catElements);
    setTxt('v1407CatAlt', t.catAlt);
    setTxt('v1407CatCurses', t.catCurses);
    setTxt('v1407CatDebuffs', t.catDebuffs);
    setTxt('v1407CatThresh', t.catThreshold);
    setTxt('v1407ChangedOnlyLbl', t.changedOnly);
    setTxt('v1407ThName', t.thName);
    setTxt('v1407ThCat', t.thCategory);
    setTxt('v1407ThVal', t.thValue);
    setTxt('v1407ThAct', t.thAction);

    for (const r of ROWS) {
      const rowUi = paramRows.get('v:' + r.id);
      if (!rowUi) continue;
      if (r.mode === 'L') {
        rowUi.localize({
          label: t[r.i18n],
          baseText: `${BSUI.dict().basePrefix} ${t.atMostPh}`,
          emptyPlaceholder: '—',
          emptyStateText: t.atMostPh,
          rangeText: `${t.atMost} ${r.min}–${r.max}`,
        });
      } else {
        rowUi.localize({ label: t[r.i18n], rangeText: `${r.min}–${r.max}%` });
      }
    }

    const thRow = paramRows.get('sys:' + SYS_THRESH_KEY);
    if (thRow) {
      thRow.localize({
        label: t.monsterThresholdLbl,
        baseText: `${BSUI.dict().basePrefix} ×1`,
        hint: t.monsterThresholdHint,
      });
    }

    const reg = byId('v1407Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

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
    }

    ensureStudioNavRegistered();
    if (firstLoad && typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
      studioNav.baseline(VIEW_KEY, readFlatDraft);
    } else if (!keepDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, { ...savedFlat });
    }
    syncNav();
    return true;
  }

  async function save(opts = {}) {
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const v = validateFlat(draftFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      emitToast(Object.values(v.errors)[0] || at().errSave, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? at().errConflict
          : (res?.message || at().errSave);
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
      syncInputsFromDraft(false);

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(at().toastSaved, 'ok');
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
      syncNav();
    }
  }

  async function savePart(keys, opts = {}) {
    if (!Array.isArray(keys) || keys.length === 0) return save(opts);
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const partialFlat = { ...savedFlat };
    for (const k of keys) { if (k in draftFlat) partialFlat[k] = draftFlat[k]; }
    const v = validateFlat(partialFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      emitToast(Object.values(v.errors)[0] || at().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        emitToast(res?.status === 409 ? at().errConflict : (res?.message || at().errSave), 'err');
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
      syncInputsFromDraft(false);
      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, patch);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
      syncNav();
    }
  }

  function discard() {
    draftFlat = { ...savedFlat };
    fieldErrors = {};
    selectedPreset = 'default';
    if (ui && ui.hdr.presetSel) ui.hdr.presetSel.value = 'default';
    syncInputsFromDraft();
    syncNav();
  }

  function mount(root) { buildDom(root); }

  function enter(root, signal) {
    active = true;
    activeSignal = signal || (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted ? studioSignal : undefined);
    buildDom(root);
    applyLocalization();
    load({ signal: activeSignal, keepDraft: isDirty() });
    BSUI.consumeFocusField(root);
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
    ui?.hdr?.closePresets?.();
    loadReq.cancel();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'difficulty',
      key: SLUG,
      readOnly: false,
      title: {
        ru: V14_AILMENTS_I18N.ru.title,
        en: V14_AILMENTS_I18N.en.title,
      },
      aliases: 'поджог кровь яд холод шок заморозка опаление хрупкость ошеломление метки ignite bleed poison chill freeze shock scorch brittle sap hex mark прокол иссушение порог impale withered corrupted blood',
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

if (typeof window !== 'undefined') window.v14Ailments = v14Ailments;
