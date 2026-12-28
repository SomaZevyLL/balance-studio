// Balance Studio V14-15 Simulacrum Waves Hub tab & v14.waves bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses apiRequest() exclusively, never resets studioSignal.
const V14_WAVES_I18N = {
  ru: {
    btn: 'Симулякр (волны)',
    title: 'Симулякр (волны)',
    main: 'Волна',
    second: 'Прогресс',
    more: 'Дополнительно',
    bonus: 'Бонус с волны · одна стопка',
    on: 'Включить',
    preview: 'Примерить',
    retry: 'Повторить',
    serverWide: 'Весь сервер',
    serverWideHint: 'Параметры волн Симулякра действуют на весь сервер. Бонус волны добавляет не более одной стопки валюты в список наград без замены штатных наград.',
    baseLbl: v => `База: ${v}`,
    liveLbl: v => `Сейчас: ${v}`,
    inheritPh: v => `Исходное (${v})`,
    unusedTag: 'Не используется',
    unusedNote: 'Эти параметры присутствуют в таблице сервера, но не имеют читателей и доступны только для просмотра.',
    valdoTitle: 'Шкатулки и карты с Пустотой',
    valdoHint: 'Настройки шкатулок и карт с Пустотой настраиваются в карточке шкатулок и разделе экономики.',
    openValdoCard: 'Открыть карточку шкатулок ↗',
    openGambaTab: 'Открыть раздел экономики ↗',
    bonusEnable: 'Включить бонус волны',
    bonusFromWave: 'Начиная с волны (1–15)',
    bonusItem: 'Валюта бонуса',
    bonusItemNone: '— Не выбрано —',
    bonusCount: 'Количество в стопке',
    bonusMaxHint: n => `Максимум в стопке: ${n}`,
    bonusScopeNote: 'Бонус действует в рамках подписки мода и добавляет максимум одну проверенную стопку к наградам подходящей волны.',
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
    previewTitle: 'Предпросмотр обычной волны',
    previewWaveLbl: 'Волна для примера',
    previewGoal: (baseGoal, effGoal) => `Цель прогресса: ${baseGoal} → ${effGoal} очков`,
    previewPacing: (pack, ms, lim) => `Спавн: группы по ${pack} каждые ${ms} мс, лимит активных ${lim}`,
    previewBosses: (bossPct, uniqPct) => `Шанс босса: ${bossPct}% (гарантированные волны сохраняются) · шанс уникальной награды: ${uniqPct}%`,
    previewBonusOn: (fromWave, wave, cnt, name) => wave >= fromWave
      ? `Бонус волны ${wave}: +1 стопка (${cnt}× ${name}) к штатным наградам`
      : `Бонус волны ${wave}: нет (действует с волны ${fromWave})`,
    previewBonusOff: 'Бонус волны выключен — выдаются только штатные награды.',
    r_pop: 'Объём волны, %',
    r_pack: 'Размер группы',
    r_interval: 'Интервал, мс',
    r_active: 'Активные враги',
    r_boss: 'Шанс босса, %',
    r_unique: 'Шанс уникальной награды, %',
    r_pNormal: 'Обычные',
    r_pMagic: 'Магические',
    r_pRare: 'Редкие',
    r_pUnique: 'Уникальные',
    r_unusedWave: 'Врагов за волну',
    r_unusedCount: 'Число врагов',
  },
  en: {
    btn: 'Simulacrum waves',
    title: 'Simulacrum waves',
    main: 'Wave',
    second: 'Progress',
    more: 'More',
    bonus: 'Wave bonus · one stack',
    on: 'Enable',
    preview: 'Preview',
    retry: 'Retry',
    serverWide: 'Server-wide',
    serverWideHint: 'Simulacrum wave parameters apply server-wide. Wave bonus appends at most one verified currency stack without replacing native rewards.',
    baseLbl: v => `Base: ${v}`,
    liveLbl: v => `Live: ${v}`,
    inheritPh: v => `Original (${v})`,
    unusedTag: 'Unused',
    unusedNote: 'These server parameters have no active runtime readers and are displayed as read-only.',
    valdoTitle: 'Puzzle boxes and Void maps',
    valdoHint: 'Puzzle box and Void map settings live in the Valdo card and the Economy section.',
    openValdoCard: 'Open Valdo card ↗',
    openGambaTab: 'Open Economy section ↗',
    bonusEnable: 'Enable wave bonus',
    bonusFromWave: 'Starting wave (1–15)',
    bonusItem: 'Bonus currency',
    bonusItemNone: '— Not selected —',
    bonusCount: 'Stack size',
    bonusMaxHint: n => `Max stack: ${n}`,
    bonusScopeNote: 'Bonus applies within the mod subscription scope and adds at most one verified stack to matching wave rewards.',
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
    previewTitle: 'Normal wave preview',
    previewWaveLbl: 'Sample wave',
    previewGoal: (baseGoal, effGoal) => `Progress goal: ${baseGoal} → ${effGoal} pts`,
    previewPacing: (pack, ms, lim) => `Spawning: packs of ${pack} every ${ms} ms, active cap ${lim}`,
    previewBosses: (bossPct, uniqPct) => `Boss chance: ${bossPct}% (forced boss waves preserved) · unique reward chance: ${uniqPct}%`,
    previewBonusOn: (fromWave, wave, cnt, name) => wave >= fromWave
      ? `Wave ${wave} bonus: +1 stack (${cnt}x ${name}) added to native rewards`
      : `Wave ${wave} bonus: inactive (starts at wave ${fromWave})`,
    previewBonusOff: 'Wave bonus is disabled — only native rewards drop.',
    r_pop: 'Wave scale, %',
    r_pack: 'Pack size',
    r_interval: 'Interval, ms',
    r_active: 'Active enemies',
    r_boss: 'Boss chance, %',
    r_unique: 'Unique reward chance, %',
    r_pNormal: 'Normal',
    r_pMagic: 'Magic',
    r_pRare: 'Rare',
    r_pUnique: 'Unique',
    r_unusedWave: 'Enemies per wave',
    r_unusedCount: 'Enemy count',
  }
};

const v14Waves = (() => {
  const DOMAIN = 'v14.waves';
  const ORIGIN = 'v14-waves';
  const API_URL = '/api/v14/waves';

  const DEFAULT_ROWS = [
    { key: 'simulacrum_population_scale_pct', i18n: 'r_pop', group: 'wave', base: 100, min: 10, max: 300, type: 'i', writable: true },
    { key: 'simulacrum_pack_size', i18n: 'r_pack', group: 'wave', base: 15, min: 10, max: 20, type: 'i', writable: true },
    { key: 'simulacrum_pack_interval_ms', i18n: 'r_interval', group: 'wave', base: 750, min: 250, max: 5000, type: 'i', writable: true },
    { key: 'simulacrum_active_limit', i18n: 'r_active', group: 'wave', base: 100, min: 20, max: 100, type: 'i', writable: true },
    { key: 'simulacrum_boss_chance_pct', i18n: 'r_boss', group: 'wave', base: 25, min: 0, max: 100, type: 'n', writable: true },
    { key: 'simulacrum_unique_chance_pct', i18n: 'r_unique', group: 'wave', base: 25, min: 0, max: 100, type: 'n', writable: true },
    { key: 'simulacrum_progress_normal', i18n: 'r_pNormal', group: 'progress', base: 1, min: 1, max: 100, type: 'i', writable: true },
    { key: 'simulacrum_progress_magic', i18n: 'r_pMagic', group: 'progress', base: 2, min: 1, max: 100, type: 'i', writable: true },
    { key: 'simulacrum_progress_rare', i18n: 'r_pRare', group: 'progress', base: 4, min: 1, max: 100, type: 'i', writable: true },
    { key: 'simulacrum_progress_unique', i18n: 'r_pUnique', group: 'progress', base: 25, min: 1, max: 100, type: 'i', writable: true },
    { key: 'simulacrum_monsters_per_wave', i18n: 'r_unusedWave', group: 'unused', base: 12, min: null, max: null, type: 'R', writable: false },
    { key: 'simulacrum_wave_monsters', i18n: 'r_unusedCount', group: 'unused', base: 80, min: null, max: null, type: 'R', writable: false },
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
  let rawInputs = {}; // key -> string for live editing without coercing blank to 0
  let fieldErrors = {};
  let previewOpen = false;
  let previewWave = 10;
  let detailsOpen = { progress: false, bonus: false, more: false };
  let activeHost = null;
  let activeTokenCheck = null;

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
      if (!r.writable) continue;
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
      if (!r.writable) continue;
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
    const ok = Object.keys(errs).length === 0;
    return {
      ok,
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
      if (!r.writable) continue;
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
      // Never bind POST to view AbortSignal.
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

  function buildWritableField(spec) {
    const t = wt();
    const labelText = t[spec.i18n] || spec.key;
    const liveRow = getMetaRow(spec.key);
    const inputId = 'v1415_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';
    const rawStr = rawInputs[spec.key] !== undefined ? rawInputs[spec.key] : '';
    const errText = fieldErrors[spec.key] || '';
    const isModified = rawStr !== '' && Number(rawStr) !== spec.base;

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.textContent = labelText;
    const metaEl = document.createElement('small');
    metaEl.className = 'muted';
    const effPart = liveRow && liveRow.effective !== undefined && liveRow.effective !== spec.base
      ? ` · ${t.liveLbl(liveRow.effective)}` : '';
    metaEl.textContent = t.baseLbl(spec.base) + effPart;
    head.append(nameEl, metaEl);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const rng = document.createElement('input');
    rng.id = rangeId;
    rng.type = 'range';
    rng.min = String(spec.min);
    rng.max = String(spec.max);
    rng.step = spec.type === 'i' ? '1' : '0.5';
    rng.value = String(draft.values[spec.key] !== undefined ? draft.values[spec.key] : spec.base);
    rng.disabled = saving;
    rng.setAttribute('aria-label', labelText);

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = String(spec.min);
    num.max = String(spec.max);
    num.step = spec.type === 'i' ? '1' : 'any';
    num.placeholder = t.inheritPh(spec.base);
    num.value = rawStr;
    num.disabled = saving;
    num.setAttribute('aria-label', labelText);
    if (errText) {
      num.setAttribute('aria-invalid', 'true');
      num.setAttribute('aria-describedby', errId);
    }

    const resetSpan = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = !isModified;
    resetBtn.disabled = saving;
    resetBtn.setAttribute('aria-label', t.resetFieldAria(labelText));
    resetSpan.append(resetBtn);

    const errEl = document.createElement('small');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.textContent = errText;
    errEl.hidden = !errText;

    const applyRaw = valStr => {
      rawInputs[spec.key] = valStr;
      const trimmed = valStr.trim().replace(',', '.');
      if (trimmed === '') {
        delete draft.values[spec.key];
        rng.value = String(spec.base);
        resetBtn.hidden = true;
      } else {
        const parsed = Number(trimmed);
        if (Number.isFinite(parsed)) {
          draft.values[spec.key] = parsed;
          if (parsed >= spec.min && parsed <= spec.max) rng.value = String(parsed);
          resetBtn.hidden = Math.abs(parsed - spec.base) < 1e-9;
        } else {
          resetBtn.hidden = false;
        }
      }
      const res = validateDraft(false);
      const nextErr = res.errors[spec.key] || '';
      fieldErrors[spec.key] = nextErr;
      errEl.textContent = nextErr;
      errEl.hidden = !nextErr;
      if (nextErr) {
        num.setAttribute('aria-invalid', 'true');
        num.setAttribute('aria-describedby', errId);
      } else {
        num.removeAttribute('aria-invalid');
        num.removeAttribute('aria-describedby');
      }
      updatePreviewBlock();
      notify('draft');
    };

    rng.oninput = () => {
      num.value = rng.value;
      applyRaw(rng.value);
    };
    num.oninput = () => applyRaw(num.value);
    resetBtn.onclick = () => {
      num.value = '';
      applyRaw('');
    };

    controls.append(rng, num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function updatePreviewBlock() {
    if (!activeHost) return;
    const box = activeHost.querySelector('#v1415PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;
    const t = wt();
    const p = computeWavePreview(previewWave);
    const outGoal = box.querySelector('#v1415PreviewGoal');
    const outPacing = box.querySelector('#v1415PreviewPacing');
    const outBoss = box.querySelector('#v1415PreviewBoss');
    const outBonus = box.querySelector('#v1415PreviewBonus');
    if (outGoal) outGoal.textContent = t.previewGoal(p.baseGoal, p.effGoal);
    if (outPacing) outPacing.textContent = t.previewPacing(p.pack, p.ms, p.lim);
    if (outBoss) outBoss.textContent = t.previewBosses(p.boss, p.uniq);
    if (outBonus) {
      if (draft.enabled && draft.bonus.enabled && draft.bonus.itemKey) {
        const curItem = (meta?.bonusItems || []).find(x => x.itemKey === draft.bonus.itemKey);
        const name = curItem ? (curLang() === 'ru' ? curItem.nameRu : curItem.nameEn) : draft.bonus.itemKey;
        outBonus.textContent = t.previewBonusOn(draft.bonus.fromWave, p.wave, draft.bonus.count, name);
      } else {
        outBonus.textContent = t.previewBonusOff;
      }
    }
  }

  function paint(host) {
    if (!host) return;
    const t = wt();
    host.replaceChildren();

    const card = document.createElement('div');
    card.className = 'v14-card';
    card.id = 'v1415';
    card.setAttribute('aria-labelledby', 'v1415Title');

    const titleRow = document.createElement('div');
    titleRow.className = 'v14-tools';
    titleRow.style.justifyContent = 'space-between';

    const titleEl = document.createElement('h2');
    titleEl.id = 'v1415Title';
    titleEl.tabIndex = -1;
    titleEl.textContent = t.title;

    const scopeBadge = document.createElement('span');
    scopeBadge.className = 'badge warn';
    scopeBadge.textContent = t.serverWide;

    titleRow.append(titleEl, scopeBadge);
    card.append(titleRow);

    if (loading && !loaded) {
      const p = document.createElement('p');
      p.className = 'muted';
      p.textContent = t.loading;
      card.append(p);
      host.append(card);
      return;
    }

    if (loadError && !loaded) {
      const errWrap = document.createElement('div');
      errWrap.className = 'v14-tools';
      const msg = document.createElement('span');
      msg.textContent = t.errLoad;
      const retryBtn = document.createElement('button');
      retryBtn.type = 'button';
      retryBtn.className = 'btn-sm';
      retryBtn.textContent = t.retry;
      retryBtn.onclick = () => ensureLoaded(true);
      errWrap.append(msg, retryBtn);
      card.append(errWrap);
      host.append(card);
      return;
    }

    const hint = document.createElement('p');
    hint.className = 'muted';
    hint.textContent = t.serverWideHint;
    card.append(hint);

    // Top controls: Enable + Preview
    const tools = document.createElement('div');
    tools.className = 'v14-tools';

    const onLabel = document.createElement('label');
    const onInput = document.createElement('input');
    onInput.id = 'v1415On';
    onInput.type = 'checkbox';
    onInput.checked = Boolean(draft.enabled);
    onInput.disabled = saving;
    onInput.onchange = () => {
      draft.enabled = Boolean(onInput.checked);
      updatePreviewBlock();
      notify('draft');
    };
    const onText = document.createElement('span');
    onText.textContent = ' ' + t.on;
    onLabel.append(onInput, onText);

    const previewBtn = document.createElement('button');
    previewBtn.type = 'button';
    previewBtn.id = 'v1415PreviewBtn';
    previewBtn.className = 'btn-sm';
    previewBtn.textContent = t.preview;
    previewBtn.onclick = () => {
      previewOpen = !previewOpen;
      updatePreviewBlock();
    };

    tools.append(onLabel, previewBtn);
    card.append(tools);

    // Preview box
    const previewBox = document.createElement('div');
    previewBox.id = 'v1415PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = !previewOpen;
    const prevHead = document.createElement('div');
    prevHead.className = 'v14-tools';
    const prevTitle = document.createElement('strong');
    prevTitle.textContent = t.previewTitle;
    const prevWaveLbl = document.createElement('label');
    prevWaveLbl.textContent = t.previewWaveLbl + ' ';
    const prevWaveInp = document.createElement('input');
    prevWaveInp.type = 'number';
    prevWaveInp.min = '1';
    prevWaveInp.max = '15';
    prevWaveInp.step = '1';
    prevWaveInp.value = String(previewWave);
    prevWaveInp.oninput = () => {
      const n = Number(prevWaveInp.value);
      if (Number.isInteger(n) && n >= 1 && n <= 15) {
        previewWave = n;
        updatePreviewBlock();
      }
    };
    prevWaveLbl.append(prevWaveInp);
    prevHead.append(prevTitle, prevWaveLbl);
    const outGoal = document.createElement('div'); outGoal.id = 'v1415PreviewGoal';
    const outPacing = document.createElement('div'); outPacing.id = 'v1415PreviewPacing';
    const outBoss = document.createElement('div'); outBoss.id = 'v1415PreviewBoss';
    const outBonus = document.createElement('div'); outBonus.id = 'v1415PreviewBonus';
    previewBox.append(prevHead, outGoal, outPacing, outBoss, outBonus);
    card.append(previewBox);

    // Primary section: Wave (6 primary fields)
    const mainHead = document.createElement('h3');
    mainHead.id = 'v1415Main';
    mainHead.textContent = t.main;
    card.append(mainHead);

    const waveGrid = document.createElement('div');
    waveGrid.className = 'v14-row';
    for (const r of DEFAULT_ROWS.filter(x => x.group === 'wave')) {
      waveGrid.append(buildWritableField(r));
    }
    card.append(waveGrid);

    // Details 1: Progress weights (4 fields)
    const progDet = document.createElement('details');
    progDet.id = 'v1415ProgressDetails';
    progDet.open = Boolean(detailsOpen.progress);
    progDet.ontoggle = () => { detailsOpen.progress = progDet.open; };
    const progSum = document.createElement('summary');
    progSum.id = 'v1415Second';
    progSum.textContent = t.second;
    const progGrid = document.createElement('div');
    progGrid.className = 'v14-row';
    for (const r of DEFAULT_ROWS.filter(x => x.group === 'progress')) {
      progGrid.append(buildWritableField(r));
    }
    progDet.append(progSum, progGrid);
    card.append(progDet);

    // Details 2: Wave bonus (one stack)
    const bonusDet = document.createElement('details');
    bonusDet.id = 'v1415BonusDetails';
    bonusDet.open = Boolean(detailsOpen.bonus);
    bonusDet.ontoggle = () => { detailsOpen.bonus = bonusDet.open; };
    const bonusSum = document.createElement('summary');
    bonusSum.id = 'v1415Bonus';
    bonusSum.textContent = t.bonus;
    const bonusNote = document.createElement('p');
    bonusNote.className = 'muted';
    bonusNote.textContent = t.bonusScopeNote;

    const bonusTools = document.createElement('div');
    bonusTools.className = 'v14-tools';
    const bonusChkLbl = document.createElement('label');
    const bonusChk = document.createElement('input');
    bonusChk.id = 'v1415BonusOn';
    bonusChk.type = 'checkbox';
    bonusChk.checked = Boolean(draft.bonus.enabled);
    bonusChk.disabled = saving;
    bonusChk.onchange = () => {
      draft.bonus.enabled = Boolean(bonusChk.checked);
      updatePreviewBlock();
      notify('draft');
    };
    bonusChkLbl.append(bonusChk, document.createTextNode(' ' + t.bonusEnable));
    bonusTools.append(bonusChkLbl);

    const bonusRow = document.createElement('div');
    bonusRow.className = 'v14-row';

    // fromWave
    const fwWrap = document.createElement('label');
    fwWrap.setAttribute('for', 'v1415FromWave');
    fwWrap.textContent = t.bonusFromWave;
    const fwInp = document.createElement('input');
    fwInp.id = 'v1415FromWave';
    fwInp.type = 'number';
    fwInp.min = '1';
    fwInp.max = '15';
    fwInp.step = '1';
    fwInp.value = String(rawInputs.__fromWave ?? draft.bonus.fromWave);
    fwInp.disabled = saving;
    const fwErr = document.createElement('small');
    fwErr.id = 'v1415FromWaveErr';
    fwErr.className = 'muted';
    fwErr.setAttribute('role', 'alert');
    fwErr.textContent = fieldErrors.__fromWave || '';
    fwErr.hidden = !fieldErrors.__fromWave;
    if (fieldErrors.__fromWave) {
      fwInp.setAttribute('aria-invalid', 'true');
      fwInp.setAttribute('aria-describedby', 'v1415FromWaveErr');
    }
    fwInp.oninput = () => {
      rawInputs.__fromWave = fwInp.value;
      const n = Number(fwInp.value);
      if (Number.isInteger(n) && n >= 1 && n <= 15) draft.bonus.fromWave = n;
      const res = validateDraft(false);
      fieldErrors.__fromWave = res.errors.__fromWave || '';
      fwErr.textContent = fieldErrors.__fromWave;
      fwErr.hidden = !fieldErrors.__fromWave;
      if (fieldErrors.__fromWave) {
        fwInp.setAttribute('aria-invalid', 'true');
        fwInp.setAttribute('aria-describedby', 'v1415FromWaveErr');
      } else {
        fwInp.removeAttribute('aria-invalid');
        fwInp.removeAttribute('aria-describedby');
      }
      updatePreviewBlock();
      notify('draft');
    };
    fwWrap.append(fwInp, fwErr);

    // itemKey select
    const itemWrap = document.createElement('label');
    itemWrap.setAttribute('for', 'v1415BonusItem');
    itemWrap.textContent = t.bonusItem;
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
    const itemErr = document.createElement('small');
    itemErr.id = 'v1415BonusItemErr';
    itemErr.className = 'muted';
    itemErr.setAttribute('role', 'alert');
    itemErr.textContent = fieldErrors.__itemKey || '';
    itemErr.hidden = !fieldErrors.__itemKey;
    if (fieldErrors.__itemKey) {
      itemSel.setAttribute('aria-invalid', 'true');
      itemSel.setAttribute('aria-describedby', 'v1415BonusItemErr');
    }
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
      updatePreviewBlock();
      notify('draft');
    };
    itemWrap.append(itemSel, itemErr);

    // count
    const curMaxStack = getMaxStackFor(draft.bonus.itemKey);
    const cntWrap = document.createElement('label');
    cntWrap.setAttribute('for', 'v1415BonusCount');
    cntWrap.textContent = t.bonusCount;
    const cntInp = document.createElement('input');
    cntInp.id = 'v1415BonusCount';
    cntInp.type = 'number';
    cntInp.min = '1';
    cntInp.max = String(curMaxStack);
    cntInp.step = '1';
    cntInp.value = String(rawInputs.__count ?? draft.bonus.count);
    cntInp.disabled = saving;
    const cntHint = document.createElement('small');
    cntHint.className = 'muted';
    cntHint.textContent = t.bonusMaxHint(curMaxStack);
    const cntErr = document.createElement('small');
    cntErr.id = 'v1415BonusCountErr';
    cntErr.className = 'muted';
    cntErr.setAttribute('role', 'alert');
    cntErr.textContent = fieldErrors.__count || '';
    cntErr.hidden = !fieldErrors.__count;
    if (fieldErrors.__count) {
      cntInp.setAttribute('aria-invalid', 'true');
      cntInp.setAttribute('aria-describedby', 'v1415BonusCountErr');
    }
    cntInp.oninput = () => {
      rawInputs.__count = cntInp.value;
      const n = Number(cntInp.value);
      if (Number.isInteger(n) && n >= 1) draft.bonus.count = n;
      const res = validateDraft(false);
      fieldErrors.__count = res.errors.__count || '';
      cntErr.textContent = fieldErrors.__count;
      cntErr.hidden = !fieldErrors.__count;
      if (fieldErrors.__count) {
        cntInp.setAttribute('aria-invalid', 'true');
        cntInp.setAttribute('aria-describedby', 'v1415BonusCountErr');
      } else {
        cntInp.removeAttribute('aria-invalid');
        cntInp.removeAttribute('aria-describedby');
      }
      updatePreviewBlock();
      notify('draft');
    };
    cntWrap.append(cntInp, cntHint, cntErr);

    bonusRow.append(fwWrap, itemWrap, cntWrap);
    bonusDet.append(bonusSum, bonusNote, bonusTools, bonusRow);
    card.append(bonusDet);

    // Details 3: More — 2 Unused R rows + Valdo / #gamba cross-links
    const moreDet = document.createElement('details');
    moreDet.id = 'v1415MoreDetails';
    moreDet.open = Boolean(detailsOpen.more);
    moreDet.ontoggle = () => { detailsOpen.more = moreDet.open; };
    const moreSum = document.createElement('summary');
    moreSum.id = 'v1415More';
    moreSum.textContent = t.more;

    const unusedNote = document.createElement('p');
    unusedNote.className = 'muted';
    unusedNote.textContent = t.unusedNote;

    const unusedRow = document.createElement('div');
    unusedRow.className = 'v14-row';
    for (const r of DEFAULT_ROWS.filter(x => !x.writable)) {
      const liveRow = getMetaRow(r.key);
      const val = liveRow?.effective ?? r.base;
      const roSpan = document.createElement('span');
      roSpan.dataset.v1415Readonly = r.key;
      roSpan.textContent = `${t[r.i18n]}: ${val} · ${t.unusedTag}`;
      unusedRow.append(roSpan);
    }

    const valdoWrap = document.createElement('div');
    valdoWrap.className = 'v14-tools';
    const valdoLbl = document.createElement('span');
    valdoLbl.className = 'muted';
    valdoLbl.textContent = `${t.valdoTitle}: ${t.valdoHint}`;
    const btnValdo = document.createElement('button');
    btnValdo.type = 'button';
    btnValdo.id = 'v1415JumpValdo';
    btnValdo.className = 'btn-sm';
    btnValdo.textContent = t.openValdoCard;
    btnValdo.onclick = () => {
      if (typeof openLeagueCard === 'function') openLeagueCard('valdo');
    };
    const btnGamba = document.createElement('button');
    btnGamba.type = 'button';
    btnGamba.id = 'v1415JumpGamba';
    btnGamba.className = 'btn-sm';
    btnGamba.textContent = t.openGambaTab;
    btnGamba.onclick = () => {
      if (typeof switchTab === 'function') switchTab('gamba');
      if (typeof switchGambaSubTab === 'function') switchGambaSubTab('valdo');
    };
    valdoWrap.append(valdoLbl, btnValdo, btnGamba);

    moreDet.append(moreSum, unusedNote, unusedRow, valdoWrap);
    card.append(moreDet);

    host.append(card);
    updatePreviewBlock();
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
    ensureLoaded,
    save,
    discard,
    resetDraftToDefault,
    getState: () => ({ loaded, version, saved: cloneConfig(saved), draft: cloneConfig(draft), meta }),
    setDraftValue: (key, val) => {
      if (!SPEC_BY_KEY.has(key) || !SPEC_BY_KEY.get(key).writable) return false;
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
