// Balance Studio V14-15 Simulacrum Waves Hub tab & v14.waves bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_WAVES_I18N = {
  ru: {
    btn: 'Симулякр (волны)',
    title: 'Симулякр (волны)',
    main: 'Волна',
    mainDesc: 'Объём, размер групп, интервал спавна, предел активных врагов и шансы боссов.',
    second: 'Прогресс',
    secondDesc: 'Сколько очков прогресса даёт убийство врагов разной редкости.',
    more: 'Дополнительно',
    bonus: 'Бонус с волны · одна стопка',
    bonusDesc: 'Добавляет максимум одну проверенную стопку валюты к наградам подходящей волны без замены штатных.',
    on: 'Включить',
    retry: 'Повторить',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    serverWide: 'Весь сервер',
    serverWideHint: 'Параметры волн Симулякра действуют на весь сервер. Бонус волны добавляет не более одной стопки валюты в список наград без замены штатных наград.',
    baseLbl: v => `База: ${v}`,
    liveLbl: v => `Сейчас: ${v}`,
    valdoTitle: 'Шкатулки и карты с Пустотой',
    valdoHint: 'Настройки шкатулок и карт с Пустотой находятся в карточке Valdo и разделе экономики.',
    openValdoCard: 'Карточка Valdo ↗',
    openGambaTab: 'Раздел экономики ↗',
    bonusEnable: 'Включить бонус волны',
    bonusFromWave: 'Начиная с волны (1–15)',
    bonusItem: 'Валюта бонуса',
    bonusItemNone: '— Не выбрано —',
    bonusCount: 'Количество в стопке',
    bonusMaxHint: n => `Максимум в стопке: ${n}`,
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров Симулякра…',
    errLoad: 'Не удалось загрузить параметры Симулякра.',
    errSave: 'Не удалось сохранить параметры Симулякра.',
    errConflict: 'Настройки изменились в другой вкладке. Обновите данные и повторите сохранение.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    errNum: (min, max) => `Введите число от ${min} до ${max} или оставьте пустым.`,
    errBonusItem: 'Выберите валюту из списка для включённого бонуса.',
    errBonusWave: 'Номер волны должен быть целым числом от 1 до 15.',
    errBonusCount: max => `Размер стопки должен быть целым числом от 1 до ${max}.`,
    savedToast: 'Параметры волн Симулякра сохранены.',
    previewTitle: 'Прогноз волны',
    previewBaseNote: 'Живой расчёт для выбранной волны',
    previewWaveLbl: 'Волна',
    colGoal: 'Цель прогресса',
    colPacing: 'Темп и предел',
    colBosses: 'Боссы и уник',
    colBonus: 'Бонус волны',
    previewGoalVal: (baseGoal, effGoal) => `${baseGoal} → ${effGoal}`,
    previewGoalSub: w => `Очки для волны ${w}`,
    previewPacingVal: (pack, ms, lim) => `${pack} / ${ms} мс`,
    previewPacingSub: lim => `Предел активных: ${lim}`,
    previewBossesVal: (bossPct, uniqPct) => `${bossPct}% / ${uniqPct}%`,
    previewBossesSub: 'Шанс босса / уник-награды',
    previewBonusOnVal: (cnt, name) => `+${cnt}× ${name}`,
    previewBonusOnSub: (fromWave, wave) => wave >= fromWave
      ? `Выдаётся на волне ${wave}`
      : `Начнёт действовать с волны ${fromWave}`,
    previewBonusOffVal: 'Выключен',
    previewBonusOffSub: 'Только штатные награды',
    r_pop: 'Объём волны',
    r_pack: 'Размер группы',
    r_interval: 'Интервал спавна',
    r_active: 'Предел активных врагов',
    r_boss: 'Шанс босса',
    r_unique: 'Шанс уникальной награды',
    r_pNormal: 'Обычные',
    r_pMagic: 'Магические',
    r_pRare: 'Редкие',
    r_pUnique: 'Уникальные',
    uMs: 'мс',
    uPts: 'очк.',
  },
  en: {
    btn: 'Simulacrum waves',
    title: 'Simulacrum waves',
    main: 'Wave',
    mainDesc: 'Wave scale, pack size, spawn interval, active enemy cap, and boss/unique chances.',
    second: 'Progress',
    secondDesc: 'Progress points granted per kill by monster rarity.',
    more: 'More',
    bonus: 'Wave bonus · one stack',
    bonusDesc: 'Appends at most one verified currency stack to eligible wave rewards without replacing native drops.',
    on: 'Enable',
    retry: 'Retry',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    serverWide: 'Server-wide',
    serverWideHint: 'Simulacrum wave parameters apply server-wide. Wave bonus appends at most one verified currency stack without replacing native rewards.',
    baseLbl: v => `Base: ${v}`,
    liveLbl: v => `Live: ${v}`,
    valdoTitle: 'Puzzle boxes and Void maps',
    valdoHint: 'Puzzle box and Void map settings live in the Valdo card and the Economy section.',
    openValdoCard: 'Valdo card ↗',
    openGambaTab: 'Economy section ↗',
    bonusEnable: 'Enable wave bonus',
    bonusFromWave: 'Starting wave (1–15)',
    bonusItem: 'Bonus currency',
    bonusItemNone: '— Not selected —',
    bonusCount: 'Stack size',
    bonusMaxHint: n => `Max stack: ${n}`,
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading Simulacrum wave settings…',
    errLoad: 'Could not load Simulacrum wave settings.',
    errSave: 'Could not save Simulacrum wave settings.',
    errConflict: 'Settings changed elsewhere. Reload and try saving again.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    errNum: (min, max) => `Enter a number from ${min} to ${max}, or leave blank.`,
    errBonusItem: 'Select a currency from the list when wave bonus is enabled.',
    errBonusWave: 'Starting wave must be a whole number from 1 to 15.',
    errBonusCount: max => `Stack size must be a whole number from 1 to ${max}.`,
    savedToast: 'Simulacrum wave settings saved.',
    previewTitle: 'Wave forecast',
    previewBaseNote: 'Live estimate for sample wave',
    previewWaveLbl: 'Wave',
    colGoal: 'Progress goal',
    colPacing: 'Pacing and cap',
    colBosses: 'Boss / unique',
    colBonus: 'Wave bonus',
    previewGoalVal: (baseGoal, effGoal) => `${baseGoal} → ${effGoal}`,
    previewGoalSub: w => `Points for wave ${w}`,
    previewPacingVal: (pack, ms, lim) => `${pack} / ${ms} ms`,
    previewPacingSub: lim => `Active cap: ${lim}`,
    previewBossesVal: (bossPct, uniqPct) => `${bossPct}% / ${uniqPct}%`,
    previewBossesSub: 'Boss / unique reward chance',
    previewBonusOnVal: (cnt, name) => `+${cnt}x ${name}`,
    previewBonusOnSub: (fromWave, wave) => wave >= fromWave
      ? `Active on wave ${wave}`
      : `Starts at wave ${fromWave}`,
    previewBonusOffVal: 'Disabled',
    previewBonusOffSub: 'Native rewards only',
    r_pop: 'Wave scale',
    r_pack: 'Pack size',
    r_interval: 'Spawn interval',
    r_active: 'Active enemy limit',
    r_boss: 'Boss chance',
    r_unique: 'Unique reward chance',
    r_pNormal: 'Normal',
    r_pMagic: 'Magic',
    r_pRare: 'Rare',
    r_pUnique: 'Unique',
    uMs: 'ms',
    uPts: 'pts',
  }
};

const v14Waves = (() => {
  const DOMAIN = 'v14.waves';
  const ORIGIN = 'v14-waves';
  const API_URL = '/api/v14/waves';

  // Only active runtime parameters (unused server table keys are intentionally excluded from UI & search).
  const DEFAULT_ROWS = [
    { key: 'simulacrum_population_scale_pct', i18n: 'r_pop', group: 'wave', base: 100, min: 10, max: 300, type: 'i', unit: '%', writable: true },
    { key: 'simulacrum_pack_size', i18n: 'r_pack', group: 'wave', base: 15, min: 10, max: 20, type: 'i', unit: '', writable: true },
    { key: 'simulacrum_pack_interval_ms', i18n: 'r_interval', group: 'wave', base: 750, min: 250, max: 5000, type: 'i', unitKey: 'uMs', writable: true },
    { key: 'simulacrum_active_limit', i18n: 'r_active', group: 'wave', base: 100, min: 20, max: 100, type: 'i', unit: '', writable: true },
    { key: 'simulacrum_boss_chance_pct', i18n: 'r_boss', group: 'wave', base: 25, min: 0, max: 100, type: 'n', unit: '%', writable: true },
    { key: 'simulacrum_unique_chance_pct', i18n: 'r_unique', group: 'wave', base: 25, min: 0, max: 100, type: 'n', unit: '%', writable: true },
    { key: 'simulacrum_progress_normal', i18n: 'r_pNormal', group: 'progress', base: 1, min: 1, max: 100, type: 'i', unitKey: 'uPts', writable: true },
    { key: 'simulacrum_progress_magic', i18n: 'r_pMagic', group: 'progress', base: 2, min: 1, max: 100, type: 'i', unitKey: 'uPts', writable: true },
    { key: 'simulacrum_progress_rare', i18n: 'r_pRare', group: 'progress', base: 4, min: 1, max: 100, type: 'i', unitKey: 'uPts', writable: true },
    { key: 'simulacrum_progress_unique', i18n: 'r_pUnique', group: 'progress', base: 25, min: 1, max: 100, type: 'i', unitKey: 'uPts', writable: true },
  ];
  const SPEC_BY_KEY = new Map(DEFAULT_ROWS.map(r => [r.key, r]));

  const req = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let loading = false;
  let loadError = false;
  let saving = false;
  let version = 0;
  let meta = { global: true, maxWave: 15, rows: [], bonusItems: [], maxStack: {} };
  let saved = makeDefaultConfig();
  let draft = makeDefaultConfig();
  let rawInputs = {};
  let fieldErrors = {};
  let previewWave = 10;
  let activeHost = null;
  let activeTokenCheck = null;
  let headerRef = null;
  let liveSummaryRef = null;
  let waveCardRef = null;
  let progCardRef = null;
  let bonusCardRef = null;

  function makeDefaultConfig() {
    return {
      enabled: false,
      values: {},
      bonus: { enabled: false, fromWave: 1, itemKey: null, count: 1 }
    };
  }

  function cloneConfig(c) {
    const src = c || makeDefaultConfig();
    const vals = {};
    if (src.values && typeof src.values === 'object') {
      for (const [k, v] of Object.entries(src.values)) {
        if (SPEC_BY_KEY.has(k) && v !== null && v !== undefined && Number.isFinite(Number(v))) {
          vals[k] = Number(v);
        }
      }
    }
    const b = src.bonus || {};
    return {
      enabled: Boolean(src.enabled),
      values: vals,
      bonus: {
        enabled: Boolean(b.enabled),
        fromWave: Number.isInteger(Number(b.fromWave)) ? Number(b.fromWave) : 1,
        itemKey: (typeof b.itemKey === 'string' && b.itemKey.trim()) ? b.itemKey.trim() : null,
        count: Number.isInteger(Number(b.count)) && Number(b.count) >= 1 ? Number(b.count) : 1,
      }
    };
  }

  function syncRawFromDraft() {
    rawInputs = {};
    for (const r of DEFAULT_ROWS) {
      rawInputs[r.key] = draft.values[r.key] !== undefined ? String(draft.values[r.key]) : '';
    }
    rawInputs.__fromWave = String(draft.bonus.fromWave);
    rawInputs.__count = String(draft.bonus.count);
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function wt() {
    return V14_WAVES_I18N[curLang()] || V14_WAVES_I18N.ru;
  }

  function getActiveSignal() {
    if (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted) return studioSignal;
    return undefined;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function getMaxStackFor(itemKey) {
    if (!itemKey) return 1000;
    const ms = meta?.maxStack?.[itemKey];
    if (Number.isInteger(ms) && ms >= 1) return ms;
    const found = (meta?.bonusItems || []).find(x => x.itemKey === itemKey);
    if (found && Number.isInteger(found.maxStack) && found.maxStack >= 1) return found.maxStack;
    return 20;
  }

  function validateDraft(commitErrors = false) {
    const t = wt();
    const errs = {};
    const cleanValues = {};

    for (const r of DEFAULT_ROWS) {
      const rawStr = rawInputs[r.key] !== undefined
        ? String(rawInputs[r.key]).trim().replace(',', '.')
        : (draft.values[r.key] !== undefined ? String(draft.values[r.key]) : '');
      if (rawStr === '') continue;

      if (r.type === 'i') {
        if (!/^-?\d+$/.test(rawStr)) {
          errs[r.key] = t.errInt(r.min, r.max);
          continue;
        }
        const iv = Number(rawStr);
        if (!Number.isInteger(iv) || iv < r.min || iv > r.max) {
          errs[r.key] = t.errInt(r.min, r.max);
          continue;
        }
        if (iv !== r.base) cleanValues[r.key] = iv;
      } else {
        if (!/^-?\d+(?:\.\d+)?$/.test(rawStr)) {
          errs[r.key] = t.errNum(r.min, r.max);
          continue;
        }
        const dv = Number(rawStr);
        if (!Number.isFinite(dv) || dv < r.min || dv > r.max) {
          errs[r.key] = t.errNum(r.min, r.max);
          continue;
        }
        const rounded = Math.round(dv * 100) / 100;
        if (Math.abs(rounded - r.base) > 1e-9) cleanValues[r.key] = rounded;
      }
    }

    const fromWaveStr = (rawInputs.__fromWave !== undefined ? String(rawInputs.__fromWave) : String(draft.bonus.fromWave)).trim();
    let fromWave = 1;
    if (!/^\d+$/.test(fromWaveStr)) {
      errs.__fromWave = t.errBonusWave;
    } else {
      fromWave = Number(fromWaveStr);
      if (!Number.isInteger(fromWave) || fromWave < 1 || fromWave > 15) {
        errs.__fromWave = t.errBonusWave;
      }
    }

    const itemKey = draft.bonus.itemKey || null;
    if (draft.bonus.enabled && !itemKey) {
      errs.__itemKey = t.errBonusItem;
    }

    const maxStack = getMaxStackFor(itemKey);
    const countStr = (rawInputs.__count !== undefined ? String(rawInputs.__count) : String(draft.bonus.count)).trim();
    let count = 1;
    if (!/^\d+$/.test(countStr)) {
      errs.__count = t.errBonusCount(maxStack);
    } else {
      count = Number(countStr);
      if (!Number.isInteger(count) || count < 1 || count > maxStack) {
        errs.__count = t.errBonusCount(maxStack);
      }
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(draft.enabled),
        values: cleanValues,
        bonus: {
          enabled: Boolean(draft.bonus.enabled),
          fromWave,
          itemKey,
          count,
        }
      }
    };
  }

  function computeDirtyCount() {
    if (!loaded) return 0;
    let diffs = 0;
    if (Boolean(saved.enabled) !== Boolean(draft.enabled)) diffs++;
    for (const r of DEFAULT_ROWS) {
      const sv = saved.values[r.key] !== undefined ? String(saved.values[r.key]) : '';
      const dv = rawInputs[r.key] !== undefined ? String(rawInputs[r.key]).trim() : (draft.values[r.key] !== undefined ? String(draft.values[r.key]) : '');
      if (sv !== dv) diffs++;
    }
    if (Boolean(saved.bonus.enabled) !== Boolean(draft.bonus.enabled)) diffs++;
    if (String(saved.bonus.fromWave) !== String(rawInputs.__fromWave ?? draft.bonus.fromWave).trim()) diffs++;
    if ((saved.bonus.itemKey || null) !== (draft.bonus.itemKey || null)) diffs++;
    if (String(saved.bonus.count) !== String(rawInputs.__count ?? draft.bonus.count).trim()) diffs++;
    return diffs;
  }

  function computeActiveCount() {
    if (!loaded || !draft.enabled) return 0;
    let n = Object.keys(draft.values).length;
    if (draft.bonus.enabled && draft.bonus.itemKey) n++;
    return n;
  }

  function notify(kind = 'draft') {
    if (typeof bsSync !== 'undefined') bsSync.notify(DOMAIN, kind, ORIGIN);
    if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
  }

  async function ensureLoaded(force = false) {
    if (loaded && !force) return true;
    if (loading && !force) return loaded;
    loading = true;
    loadError = false;
    const token = req.begin();
    try {
      const sig = getActiveSignal();
      const res = await apiRequest(API_URL, sig ? { cache: 'no-store', signal: sig } : { cache: 'no-store' });
      if (!token()) return loaded;
      loading = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        loadError = true;
        if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
        return false;
      }
      version = Number(res.data.version) || 0;
      meta = res.data.meta || meta;
      saved = cloneConfig(res.data.config);
      if (!loaded || computeDirtyCount() === 0 || force) {
        draft = cloneConfig(res.data.config);
        syncRawFromDraft();
        fieldErrors = {};
      }
      loaded = true;
      notify('loaded');
      if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
      return true;
    } catch {
      if (!token()) return loaded;
      loading = false;
      loadError = true;
      if (activeHost && activeHost.isConnected && (!activeTokenCheck || activeTokenCheck())) paint(activeHost);
      return false;
    }
  }

  async function save(opts = {}) {
    if (!loaded || saving) return { ok: false, error: 'busy' };
    const check = validateDraft(true);
    if (!check.ok) {
      if (activeHost && activeHost.isConnected) paint(activeHost);
      const firstErr = Object.values(check.errors)[0] || wt().errSave;
      if (!opts.silentToast) emitToast(firstErr, 'err');
      return { ok: false, error: firstErr };
    }

    saving = true;
    if (activeHost && activeHost.isConnected) paint(activeHost);
    try {
      const headers = { 'Content-Type': 'application/json' };
      if (opts.skipRevision) headers['X-BS-Skip-Revision'] = '1';
      const res = await apiRequest(API_URL, {
        method: 'POST',
        headers,
        body: JSON.stringify({ version, config: check.payload })
      });
      saving = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const msg = res?.status === 409 ? wt().errConflict : (res?.data?.error || wt().errSave);
        if (res?.status === 409 && typeof res?.data?.version === 'number') version = res.data.version;
        if (!opts.silentToast) emitToast(msg, 'err');
        if (activeHost && activeHost.isConnected) paint(activeHost);
        return { ok: false, error: msg };
      }
      version = Number(res.data.version) || version;
      if (res.data.meta) meta = res.data.meta;
      saved = cloneConfig(res.data.config);
      draft = cloneConfig(res.data.config);
      syncRawFromDraft();
      fieldErrors = {};
      notify('saved');
      if (!opts.silentToast) emitToast(wt().savedToast, 'ok');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: true };
    } catch {
      saving = false;
      const msg = wt().errSave;
      if (!opts.silentToast) emitToast(msg, 'err');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: false, error: msg };
    }
  }

  async function discard() {
    if (!loaded) return true;
    draft = cloneConfig(saved);
    syncRawFromDraft();
    fieldErrors = {};
    notify('discarded');
    if (activeHost && activeHost.isConnected) paint(activeHost);
    return true;
  }

  function resetDraftToDefault() {
    draft = makeDefaultConfig();
    syncRawFromDraft();
    fieldErrors = {};
    notify('draft');
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function leave() {
    req.cancel();
    loading = false;
    activeHost = null;
    activeTokenCheck = null;
    headerRef = null;
    liveSummaryRef = null;
    waveCardRef = null;
    progCardRef = null;
    bonusCardRef = null;
  }

  function getMetaRow(key) {
    return (meta?.rows || []).find(r => r.key === key) || null;
  }

  function computeWavePreview(wave) {
    const w = Math.max(1, Math.min(15, Number(wave) || 10));
    const basePop = w <= 4 ? 300 + (w - 1) * 15 : (w <= 9 ? 380 + (w - 5) * 40 : 550 + (w - 10) * 20);
    const scalePct = draft.enabled && draft.values.simulacrum_population_scale_pct !== undefined
      ? draft.values.simulacrum_population_scale_pct : 100;
    const baseGoal = Math.max(20, Math.min(3000, Math.round(basePop * 1.28)));
    const effGoal = Math.max(20, Math.min(3000, Math.round(basePop * 1.28 * scalePct / 100)));
    const pack = draft.enabled && draft.values.simulacrum_pack_size !== undefined ? draft.values.simulacrum_pack_size : 15;
    const ms = draft.enabled && draft.values.simulacrum_pack_interval_ms !== undefined ? draft.values.simulacrum_pack_interval_ms : 750;
    const lim = draft.enabled && draft.values.simulacrum_active_limit !== undefined ? draft.values.simulacrum_active_limit : 100;
    const boss = draft.enabled && draft.values.simulacrum_boss_chance_pct !== undefined ? draft.values.simulacrum_boss_chance_pct : 25;
    const uniq = draft.enabled && draft.values.simulacrum_unique_chance_pct !== undefined ? draft.values.simulacrum_unique_chance_pct : 25;
    return { wave: w, baseGoal, effGoal, pack, ms, lim, boss, uniq };
  }

  function updateSummaryAndCounts() {
    const t = wt();
    const waveEdits = DEFAULT_ROWS.filter(r => r.group === 'wave' && draft.values[r.key] !== undefined).length;
    const progEdits = DEFAULT_ROWS.filter(r => r.group === 'progress' && draft.values[r.key] !== undefined).length;
    const bonusEdits = draft.bonus.enabled && draft.bonus.itemKey ? 1 : 0;

    if (waveCardRef) waveCardRef.setEditCount(waveEdits);
    if (progCardRef) progCardRef.setEditCount(progEdits);
    if (bonusCardRef) bonusCardRef.setEditCount(bonusEdits);

    if (headerRef) {
      if (!draft.enabled) headerRef.setStatus(t.statusOff, '');
      else if (waveEdits + progEdits + bonusEdits === 0) headerRef.setStatus(t.statusIdle, 'warn');
      else headerRef.setStatus(t.statusOn, 'ok');
      headerRef.setDirtyState({ dirty: computeDirtyCount() > 0, valid: Object.keys(fieldErrors).length === 0, saving });
    }

    if (!liveSummaryRef) return;
    const p = computeWavePreview(previewWave);
    liveSummaryRef.setMetric('goal', t.previewGoalVal(p.baseGoal, p.effGoal), {
      tone: p.effGoal !== p.baseGoal ? 'accent' : '',
      sub: t.previewGoalSub(p.wave),
    });
    liveSummaryRef.setMetric('pacing', t.previewPacingVal(p.pack, p.ms, p.lim), {
      tone: (p.pack !== 15 || p.ms !== 750 || p.lim !== 100) ? 'accent' : '',
      sub: t.previewPacingSub(p.lim),
    });
    liveSummaryRef.setMetric('bosses', t.previewBossesVal(p.boss, p.uniq), {
      tone: (p.boss !== 25 || p.uniq !== 25) ? 'accent' : '',
      sub: t.previewBossesSub,
    });
    if (draft.enabled && draft.bonus.enabled && draft.bonus.itemKey) {
      const curItem = (meta?.bonusItems || []).find(x => x.itemKey === draft.bonus.itemKey);
      const name = curItem ? (curLang() === 'ru' ? curItem.nameRu : curItem.nameEn) : draft.bonus.itemKey;
      liveSummaryRef.setMetric('bonus', t.previewBonusOnVal(draft.bonus.count, name), {
        tone: p.wave >= draft.bonus.fromWave ? 'ok' : '',
        sub: t.previewBonusOnSub(draft.bonus.fromWave, p.wave),
      });
    } else {
      liveSummaryRef.setMetric('bonus', t.previewBonusOffVal, {
        tone: '',
        sub: t.previewBonusOffSub,
      });
    }
  }

  function buildParamRow(spec) {
    const t = wt();
    const labelText = t[spec.i18n] || spec.key;
    const unit = spec.unitKey ? t[spec.unitKey] : (spec.unit || '');
    const liveRow = getMetaRow(spec.key);
    const inputId = 'v1415_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';
    const baseText = t.baseLbl(unit ? `${spec.base} ${unit}` : spec.base)
      + (liveRow && liveRow.effective !== undefined && liveRow.effective !== spec.base
        ? ` · ${t.liveLbl(liveRow.effective)}` : '');

    const row = BSUI.createParamRow({
      inputId,
      rangeId,
      errId,
      fieldKey: spec.key,
      baseValue: spec.base,
      min: spec.min,
      max: spec.max,
      step: spec.type === 'i' ? '1' : '0.5',
      unit,
      onChange: rawStr => {
        rawInputs[spec.key] = rawStr;
        const trimmed = String(rawStr ?? '').trim().replace(',', '.');
        if (trimmed === '') {
          delete draft.values[spec.key];
        } else {
          const parsed = Number(trimmed);
          if (Number.isFinite(parsed) && Math.abs(parsed - spec.base) > 1e-9) {
            draft.values[spec.key] = parsed;
          } else {
            delete draft.values[spec.key];
          }
        }
        const res = validateDraft(false);
        fieldErrors[spec.key] = res.errors[spec.key] || '';
        row.sync(rawInputs[spec.key], fieldErrors[spec.key], saving);
        updateSummaryAndCounts();
        notify('draft');
      },
    });
    row.localize({
      label: labelText,
      baseText,
      rangeText: `${spec.min}–${spec.max}${unit ? ' ' + unit : ''}`,
      resetAria: t.resetFieldAria(labelText),
    });
    row.sync(rawInputs[spec.key] || '', fieldErrors[spec.key] || '', saving);
    return row;
  }

  function paint(host) {
    if (!host) return;
    const t = wt();
    host.replaceChildren();

    const sheet = BSUI.el('div', 'bsu-sheet');
    sheet.id = 'v1415';
    sheet.setAttribute('aria-labelledby', 'v1415Title');

    headerRef = BSUI.createEditorHeader({
      prefix: 'v1415',
      titleId: 'v1415Title',
      statusId: 'v1415Status',
      onId: 'v1415On',
      badges: [{ id: 'v1415ScopeBadge', className: 'warn bsu-scope-badge' }],
      showSaveActions: false,
      onToggle: checked => {
        draft.enabled = checked;
        updateSummaryAndCounts();
        notify('draft');
      },
    });
    headerRef.localize({ title: t.title, desc: t.serverWideHint, enable: t.on });
    if (headerRef.scopeBadges[0]) headerRef.scopeBadges[0].textContent = t.serverWide;
    if (headerRef.onInput) {
      headerRef.onInput.checked = Boolean(draft.enabled);
      headerRef.onInput.disabled = saving;
    }
    sheet.append(headerRef.el);

    if (loading && !loaded) {
      const n = BSUI.createNotice({ tone: 'info' });
      n.set(t.loading, true);
      sheet.append(n.el);
      host.append(sheet);
      updateSummaryAndCounts();
      return;
    }

    if (loadError && !loaded) {
      const n = BSUI.createNotice({
        tone: 'danger',
        role: 'alert',
        retryId: 'v1415Retry',
        onAction: () => ensureLoaded(true),
      });
      n.set(t.errLoad, true);
      if (n.actionBtn) n.actionBtn.textContent = t.retry;
      sheet.append(n.el);
      host.append(sheet);
      updateSummaryAndCounts();
      return;
    }

    // Live forecast strip with inline wave selector
    const wavePickWrap = BSUI.el('label', 'bsu-inline-group');
    wavePickWrap.setAttribute('for', 'v1415PreviewWave');
    const wavePickLbl = BSUI.el('span', 'bsu-mini-lbl', t.previewWaveLbl);
    const wavePickInp = document.createElement('input');
    wavePickInp.id = 'v1415PreviewWave';
    wavePickInp.type = 'number';
    wavePickInp.className = 'input-sm';
    wavePickInp.min = '1';
    wavePickInp.max = '15';
    wavePickInp.step = '1';
    wavePickInp.value = String(previewWave);
    wavePickInp.style.width = '64px';
    wavePickInp.oninput = () => {
      const n = Number(wavePickInp.value);
      if (Number.isInteger(n) && n >= 1 && n <= 15) {
        previewWave = n;
        updateSummaryAndCounts();
      }
    };
    wavePickWrap.append(wavePickLbl, wavePickInp);

    liveSummaryRef = BSUI.createLiveSummary({
      id: 'v1415PreviewBox',
      cols: 4,
      controls: [wavePickWrap],
      items: [
        { key: 'goal', valueId: 'v1415PreviewGoal' },
        { key: 'pacing', valueId: 'v1415PreviewPacing' },
        { key: 'bosses', valueId: 'v1415PreviewBoss' },
        { key: 'bonus', valueId: 'v1415PreviewBonus' },
      ],
    });
    liveSummaryRef.localize({
      title: t.previewTitle,
      baseNote: t.previewBaseNote,
      labels: {
        goal: t.colGoal,
        pacing: t.colPacing,
        bosses: t.colBosses,
        bonus: t.colBonus,
      },
    });
    sheet.append(liveSummaryRef.el);

    const grid = BSUI.createGroupGrid();

    // Card 1: Wave & pacing (6 real parameters)
    waveCardRef = BSUI.createGroupCard({ id: 'v1415WaveCard', titleId: 'v1415Main' });
    waveCardRef.setHeader(t.main, t.mainDesc);
    for (const r of DEFAULT_ROWS.filter(x => x.group === 'wave')) {
      waveCardRef.body.append(buildParamRow(r).el);
    }

    // Card 2: Progress weights (4 real parameters)
    progCardRef = BSUI.createGroupCard({ id: 'v1415ProgressCard', titleId: 'v1415Second' });
    progCardRef.setHeader(t.second, t.secondDesc);
    for (const r of DEFAULT_ROWS.filter(x => x.group === 'progress')) {
      progCardRef.body.append(buildParamRow(r).el);
    }

    // Card 3: Wave bonus · one stack + Valdo cross-links
    bonusCardRef = BSUI.createGroupCard({ id: 'v1415BonusCard', titleId: 'v1415Bonus', fullWidth: true });
    bonusCardRef.setHeader(t.bonus, t.bonusDesc);

    const bonusToggleBar = BSUI.el('div', 'bsu-inline-bar');
    const bonusChkLbl = BSUI.el('label', 'bsu-toggle-pill');
    const bonusChk = document.createElement('input');
    bonusChk.id = 'v1415BonusOn';
    bonusChk.type = 'checkbox';
    bonusChk.className = 'bs-toggle';
    bonusChk.checked = Boolean(draft.bonus.enabled);
    bonusChk.disabled = saving;
    bonusChk.onchange = () => {
      draft.bonus.enabled = Boolean(bonusChk.checked);
      updateSummaryAndCounts();
      notify('draft');
    };
    const bonusChkSpan = BSUI.el('span', 'bsu-toggle-lbl', t.bonusEnable);
    bonusChkLbl.append(bonusChk, bonusChkSpan);
    bonusToggleBar.append(bonusChkLbl);

    const bonusForm = BSUI.el('div', 'bsu-form-grid cols-3');

    // fromWave
    const fwField = BSUI.el('div', 'bsu-field');
    const fwLbl = document.createElement('label');
    fwLbl.setAttribute('for', 'v1415FromWave');
    fwLbl.textContent = t.bonusFromWave;
    const fwInp = document.createElement('input');
    fwInp.id = 'v1415FromWave';
    fwInp.type = 'number';
    fwInp.min = '1';
    fwInp.max = '15';
    fwInp.step = '1';
    fwInp.value = String(rawInputs.__fromWave ?? draft.bonus.fromWave);
    fwInp.disabled = saving;
    const fwErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__fromWave || '');
    fwErr.id = 'v1415FromWaveErr';
    fwErr.setAttribute('role', 'alert');
    fwErr.hidden = !fieldErrors.__fromWave;
    fwInp.oninput = () => {
      rawInputs.__fromWave = fwInp.value;
      const n = Number(fwInp.value);
      if (Number.isInteger(n) && n >= 1 && n <= 15) draft.bonus.fromWave = n;
      const res = validateDraft(false);
      fieldErrors.__fromWave = res.errors.__fromWave || '';
      fwErr.textContent = fieldErrors.__fromWave;
      fwErr.hidden = !fieldErrors.__fromWave;
      if (fieldErrors.__fromWave) fwInp.setAttribute('aria-invalid', 'true');
      else fwInp.removeAttribute('aria-invalid');
      updateSummaryAndCounts();
      notify('draft');
    };
    fwField.append(fwLbl, fwInp, fwErr);

    // itemKey
    const itemField = BSUI.el('div', 'bsu-field');
    const itemLbl = document.createElement('label');
    itemLbl.setAttribute('for', 'v1415BonusItem');
    itemLbl.textContent = t.bonusItem;
    const itemSel = document.createElement('select');
    itemSel.id = 'v1415BonusItem';
    itemSel.disabled = saving;
    const noneOpt = document.createElement('option');
    noneOpt.value = '';
    noneOpt.textContent = t.bonusItemNone;
    itemSel.append(noneOpt);
    for (const item of (meta?.bonusItems || [])) {
      const opt = document.createElement('option');
      opt.value = item.itemKey;
      const lbl = curLang() === 'ru' ? (item.nameRu || item.name) : (item.nameEn || item.name);
      opt.textContent = `${lbl} (1–${item.maxStack})`;
      if (draft.bonus.itemKey === item.itemKey) opt.selected = true;
      itemSel.append(opt);
    }
    const itemErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__itemKey || '');
    itemErr.id = 'v1415BonusItemErr';
    itemErr.setAttribute('role', 'alert');
    itemErr.hidden = !fieldErrors.__itemKey;
    itemField.append(itemLbl, itemSel, itemErr);

    // count
    const curMaxStack = getMaxStackFor(draft.bonus.itemKey);
    const cntField = BSUI.el('div', 'bsu-field');
    const cntLbl = document.createElement('label');
    cntLbl.setAttribute('for', 'v1415BonusCount');
    cntLbl.textContent = t.bonusCount;
    const cntInp = document.createElement('input');
    cntInp.id = 'v1415BonusCount';
    cntInp.type = 'number';
    cntInp.min = '1';
    cntInp.max = String(curMaxStack);
    cntInp.step = '1';
    cntInp.value = String(rawInputs.__count ?? draft.bonus.count);
    cntInp.disabled = saving;
    const cntHint = BSUI.el('small', 'bsu-field-meta', t.bonusMaxHint(curMaxStack));
    const cntErr = BSUI.el('small', 'bsu-param-err', fieldErrors.__count || '');
    cntErr.id = 'v1415BonusCountErr';
    cntErr.setAttribute('role', 'alert');
    cntErr.hidden = !fieldErrors.__count;

    itemSel.onchange = () => {
      draft.bonus.itemKey = itemSel.value || null;
      const ms = getMaxStackFor(draft.bonus.itemKey);
      cntInp.max = String(ms);
      cntHint.textContent = t.bonusMaxHint(ms);
      const res = validateDraft(false);
      fieldErrors.__itemKey = res.errors.__itemKey || '';
      fieldErrors.__count = res.errors.__count || '';
      itemErr.textContent = fieldErrors.__itemKey;
      itemErr.hidden = !fieldErrors.__itemKey;
      cntErr.textContent = fieldErrors.__count;
      cntErr.hidden = !fieldErrors.__count;
      updateSummaryAndCounts();
      notify('draft');
    };
    cntInp.oninput = () => {
      rawInputs.__count = cntInp.value;
      const n = Number(cntInp.value);
      if (Number.isInteger(n) && n >= 1) draft.bonus.count = n;
      const res = validateDraft(false);
      fieldErrors.__count = res.errors.__count || '';
      cntErr.textContent = fieldErrors.__count;
      cntErr.hidden = !fieldErrors.__count;
      if (fieldErrors.__count) cntInp.setAttribute('aria-invalid', 'true');
      else cntInp.removeAttribute('aria-invalid');
      updateSummaryAndCounts();
      notify('draft');
    };
    cntField.append(cntLbl, cntInp, cntHint, cntErr);

    bonusForm.append(fwField, itemField, cntField);

    const valdoBar = BSUI.el('div', 'bsu-inline-bar');
    const valdoTxt = BSUI.el('small', 'bsu-field-meta', `${t.valdoTitle}: ${t.valdoHint}`);
    const valdoBtns = BSUI.el('div', 'bsu-inline-group');
    const btnValdo = BSUI.el('button', 'btn-sm', t.openValdoCard);
    btnValdo.type = 'button';
    btnValdo.id = 'v1415JumpValdo';
    btnValdo.onclick = () => { if (typeof openLeagueCard === 'function') openLeagueCard('valdo'); };
    const btnGamba = BSUI.el('button', 'btn-sm', t.openGambaTab);
    btnGamba.type = 'button';
    btnGamba.id = 'v1415JumpGamba';
    btnGamba.onclick = () => {
      if (typeof switchTab === 'function') switchTab('gamba');
      if (typeof switchGambaSubTab === 'function') switchGambaSubTab('valdo');
    };
    valdoBtns.append(btnValdo, btnGamba);
    valdoBar.append(valdoTxt, valdoBtns);

    bonusCardRef.body.append(bonusToggleBar, bonusForm, valdoBar);

    grid.append(waveCardRef.el, progCardRef.el, bonusCardRef.el);
    sheet.append(grid);
    host.append(sheet);
    updateSummaryAndCounts();
  }

  function renderTab(host, tokenCheck) {
    activeHost = host;
    activeTokenCheck = tokenCheck || null;
    if (!loaded && !loading) {
      paint(host);
      ensureLoaded(false);
    } else {
      paint(host);
    }
  }

  if (typeof bsSync !== 'undefined') {
    bsSync.register(DOMAIN, {
      view: 'leagues',
      baseline: false,
      ensureLoaded: () => ensureLoaded(false),
      isLoaded: () => loaded,
      getDraft: () => draft,
      getSaved: () => saved,
      save: opts => save(opts),
      discard: () => discard(),
      dirtyCount: () => computeDirtyCount(),
      isDirty: () => computeDirtyCount() > 0,
      countActive: () => computeActiveCount(),
      resetDraftToDefault,
    });
  }

  return {
    DOMAIN,
    renderTab,
    leave,
    ensureLoaded,
    save,
    discard,
    resetDraftToDefault,
    getState: () => ({ loaded, version, saved: cloneConfig(saved), draft: cloneConfig(draft), meta }),
    setDraftValue: (key, val) => {
      if (!SPEC_BY_KEY.has(key)) return false;
      rawInputs[key] = val === null || val === undefined ? '' : String(val);
      if (rawInputs[key] === '') delete draft.values[key];
      else if (Number.isFinite(Number(rawInputs[key]))) draft.values[key] = Number(rawInputs[key]);
      notify('draft');
      return true;
    },
    setEnabled: on => { draft.enabled = Boolean(on); notify('draft'); },
    setBonus: patch => {
      Object.assign(draft.bonus, patch || {});
      rawInputs.__fromWave = String(draft.bonus.fromWave);
      rawInputs.__count = String(draft.bonus.count);
      notify('draft');
    },
  };
})();

if (typeof window !== 'undefined') window.v14Waves = v14Waves;
