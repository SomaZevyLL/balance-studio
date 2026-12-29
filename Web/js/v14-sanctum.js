// Balance Studio V14-17 Sanctum Formulas Hub tab & v14.sanctum bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_SANCTUM_I18N = {
  ru: {
    btn: 'Святилище',
    title: 'Святилище',
    desc: 'Потеря решимости, поглощение защитой и цены торговца с живым примером комнаты.',
    main: 'Решимость',
    mainDesc: 'Входящая потеря решимости, восстановление, предел видимых комнат и цена торговца.',
    second: 'Поглощение',
    secondDesc: 'Эгида, вдохновение, броня, уклонение и спасение от смерти.',
    more: 'Торговец',
    moreDesc: 'Масштаб получаемых ауреусов и поведение контрольного кошелька.',
    on: 'Включить',
    preset: 'Пресеты ▾',
    presetsTitle: 'Пресеты Святилища',
    presetDefault: 'Исходный (сбросить черновик)',
    presetGentleTraps: 'Мягкие ловушки',
    allValues: 'Сводная таблица всех параметров',
    search: 'Поиск параметра…',
    changedOnly: 'Только изменённые',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    baseNote: 'База: 100% = исходная игра',
    atMost: 'Не больше',
    atMostPh: 'Без потолка',
    absorbHint: 'Поглощение можно только уменьшать (50–100%). Итог никогда не превышает доступный запас и входящую потерю.',
    walletHint: 'Контрольный кошелёк сравнивает итоговую цену с вместимостью и текущим остатком. Нехватка показана заранее; валюта не увеличивается автоматически.',
    thName: 'Название',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры Святилища',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров Святилища…',
    errLoad: 'Не удалось загрузить параметры Святилища.',
    errSave: 'Не удалось сохранить параметры Святилища.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите данные и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    savedToast: 'Параметры Святилища сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
    liveTitle: 'Живой пример комнаты и кошелька',
    liveBaseNote: 'Меняется сразу при правке ползунков',
    colAbsorb: 'Решимость и поглощение',
    colWallet: 'Цена торговца и кошелёк',
    colRooms: 'Видимые комнаты',
    ctxTitle: 'Контекст примера (кошелёк и базовая цена)',
    prevLossLbl: 'Удар / потеря',
    prevPoolLbl: 'Вдохновение',
    prevBaseCostLbl: 'Базовая цена',
    prevBalanceLbl: 'Остаток ауреусов',
    prevCapLbl: 'Вместимость',
    prevAbsorbVal: (remLoss, abs) => `−${remLoss} реш. (погл. ${abs})`,
    prevAbsorbSub: (loss, pool, remPool) => `Удар ${loss}, вдохновение ${pool} → остаток ${remPool}`,
    prevWalletOkVal: price => `${price} ауреусов · хватает`,
    prevWalletOkSub: rem => `Остаток после покупки: ${rem}`,
    prevWalletShortVal: (price, def) => `${price} · не хватает ${def}`,
    prevWalletShortSub: bal => `Текущий остаток: ${bal} (в пределах вместимости)`,
    prevWalletCapVal: price => `${price} · сверх лимита`,
    prevWalletCapSub: cap => `Превышает вместимость кошелька (${cap})`,
    prevRoomsVal: (baseR, effR) => `${baseR} → ${effR}`,
    prevRoomsSub: lim => lim === null ? 'Без ограничения комнат' : `Потолок: не больше ${lim}`,
    r_flatLoss: 'Прямая потеря',
    r_hitLoss: 'Потеря от удара',
    r_trapLoss: 'Потеря от ловушки',
    r_restore: 'Восстановление',
    r_rooms: 'Видимые комнаты',
    r_merchant: 'Цена торговца',
    r_aureus: 'Ауреусы',
    r_aegisAbsorb: 'Поглощение эгидой',
    r_armourMit: 'Защита брони',
    r_esAegis: 'Эгида от щита',
    r_evasion: 'Шанс уклонения',
    r_inspAbsorb: 'Расход вдохновения',
    r_defyDeath: 'Спасение от смерти',
  },
  en: {
    btn: 'Sanctum',
    title: 'Sanctum',
    desc: 'Resolve loss, defensive absorption, and merchant pricing linked to a live room example.',
    main: 'Resolve',
    mainDesc: 'Incoming resolve loss, restoration, visible room cap, and merchant pricing.',
    second: 'Absorption',
    secondDesc: 'Aegis, inspiration, armour mitigation, evasion, and death prevention.',
    more: 'Merchant',
    moreDesc: 'Aureus drop scaling and control wallet behaviour.',
    on: 'Enable',
    preset: 'Presets ▾',
    presetsTitle: 'Sanctum presets',
    presetDefault: 'Default (reset draft)',
    presetGentleTraps: 'Gentle traps',
    allValues: 'All parameters summary table',
    search: 'Search parameter…',
    changedOnly: 'Changed only',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    baseNote: 'Base: 100% = standard game',
    atMost: 'At most',
    atMostPh: 'No cap',
    absorbHint: 'Absorption values can only be reduced (50–100%). Absorbed amount never exceeds available pool or incoming loss.',
    walletHint: 'Control wallet compares scaled cost against wallet capacity and balance. Shortfall is shown ahead of confirmation; Aureus is never increased automatically.',
    thName: 'Name',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All Sanctum parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading Sanctum settings…',
    errLoad: 'Could not load Sanctum settings.',
    errSave: 'Could not save Sanctum settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    savedToast: 'Sanctum settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
    liveTitle: 'Live room and wallet example',
    liveBaseNote: 'Updates live as sliders change',
    colAbsorb: 'Resolve and absorption',
    colWallet: 'Merchant price and wallet',
    colRooms: 'Visible rooms',
    ctxTitle: 'Sample context (wallet and base price)',
    prevLossLbl: 'Incoming loss',
    prevPoolLbl: 'Inspiration',
    prevBaseCostLbl: 'Base price',
    prevBalanceLbl: 'Aureus balance',
    prevCapLbl: 'Wallet cap',
    prevAbsorbVal: (remLoss, abs) => `−${remLoss} resolve (${abs} abs.)`,
    prevAbsorbSub: (loss, pool, remPool) => `Hit ${loss}, pool ${pool} → left ${remPool}`,
    prevWalletOkVal: price => `${price} Aureus · affordable`,
    prevWalletOkSub: rem => `Remaining balance: ${rem}`,
    prevWalletShortVal: (price, def) => `${price} · short by ${def}`,
    prevWalletShortSub: bal => `Current balance: ${bal} (within capacity)`,
    prevWalletCapVal: price => `${price} · exceeds cap`,
    prevWalletCapSub: cap => `Exceeds wallet capacity (${cap})`,
    prevRoomsVal: (baseR, effR) => `${baseR} → ${effR}`,
    prevRoomsSub: lim => lim === null ? 'No room visibility cap' : `Cap: at most ${lim}`,
    r_flatLoss: 'Flat loss',
    r_hitLoss: 'Hit loss',
    r_trapLoss: 'Trap loss',
    r_restore: 'Restoration',
    r_rooms: 'Visible rooms',
    r_merchant: 'Merchant price',
    r_aureus: 'Aureus',
    r_aegisAbsorb: 'Aegis absorption',
    r_armourMit: 'Armour mitigation',
    r_esAegis: 'Shield aegis',
    r_evasion: 'Evasion chance',
    r_inspAbsorb: 'Inspiration absorption',
    r_defyDeath: 'Death prevention',
  }
};

const v14Sanctum = (() => {
  const DOMAIN = 'v14.sanctum';
  const ORIGIN = 'v14-sanctum';
  const API_URL = '/api/v14/sanctum';
  const PAGE_SIZE = 12;

  const ROWS = [
    { id: 'wave18_sanctum_flat_loss', i18n: 'r_flatLoss', group: 'primary', mode: 'I', min: 50, max: 150, base: 100 },
    { id: 'wave18_sanctum_hit_resolve_loss', i18n: 'r_hitLoss', group: 'primary', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'wave18_sanctum_trap_loss', i18n: 'r_trapLoss', group: 'primary', mode: 'I', min: 50, max: 150, base: 100 },
    { id: 'wave18_sanctum_restore_amount', i18n: 'r_restore', group: 'primary', mode: 'I', min: 50, max: 150, base: 100 },
    { id: 'wave18_sanctum_rooms_visible', i18n: 'r_rooms', group: 'primary', mode: 'L', min: 1, max: 20, base: null },
    { id: 'wave18_sanctum_scaled_merchant', i18n: 'r_merchant', group: 'primary', mode: 'I5', min: 50, max: 150, base: 100 },
    { id: 'wave18_sanctum_aegis_absorb', i18n: 'r_aegisAbsorb', group: 'defence', mode: 'D', min: 50, max: 100, base: 100 },
    { id: 'wave16_sanctum_inspiration_absorb', i18n: 'r_inspAbsorb', group: 'defence', mode: 'D', min: 50, max: 100, base: 100 },
    { id: 'wave18_sanctum_armour_mit_pct', i18n: 'r_armourMit', group: 'defence', mode: 'C75', min: 50, max: 150, base: 100 },
    { id: 'wave18_sanctum_es_aegis', i18n: 'r_esAegis', group: 'defence', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'wave18_sanctum_evasion_avoid_pct', i18n: 'r_evasion', group: 'defence', mode: 'C40', min: 50, max: 150, base: 100 },
    { id: 'sanctum_defy_death_resolve', i18n: 'r_defyDeath', group: 'defence', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'wave18_sanctum_scaled_aureus', i18n: 'r_aureus', group: 'currency', mode: 'I1', min: 50, max: 150, base: 100 },
  ];
  const SPEC_BY_ID = new Map(ROWS.map(r => [r.id, r]));

  const req = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let loading = false;
  let loadError = false;
  let saving = false;
  let version = 0;
  let meta = { rows: [], presets: [], walletDefaults: { minorBoonCost: 180, majorBoonCost: 360, minMerchantPrice: 5, aureusCapacity: 10000 } };
  let saved = makeDefaultConfig();
  let draft = makeDefaultConfig();
  let rawInputs = {};
  let fieldErrors = {};
  let selectedPreset = 'default';
  let previewState = { loss: 40, pool: 30, baseCost: 360, balance: 200, capacity: 500, baseRooms: 4 };
  let detailsOpen = { all: false };
  let searchQuery = '';
  let changedOnly = false;
  let tablePage = 1;
  let activeHost = null;
  let activeTokenCheck = null;
  let headerRef = null;
  let liveRef = null;
  let pagerRef = null;
  let allSumUi = null;
  let cardRefs = {};

  function makeDefaultConfig() {
    return { enabled: false, values: {} };
  }

  function cloneConfig(c) {
    const src = c || makeDefaultConfig();
    const vals = {};
    if (src.values && typeof src.values === 'object') {
      for (const [k, v] of Object.entries(src.values)) {
        if (SPEC_BY_ID.has(k) && v !== null && v !== undefined && Number.isInteger(Number(v))) {
          vals[k] = Number(v);
        }
      }
    }
    return { enabled: Boolean(src.enabled), values: vals };
  }

  function syncRawFromDraft() {
    rawInputs = {};
    for (const r of ROWS) {
      rawInputs[r.id] = draft.values[r.id] !== undefined ? String(draft.values[r.id]) : '';
    }
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function st() {
    return V14_SANCTUM_I18N[curLang()] || V14_SANCTUM_I18N.ru;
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

  function validateDraft(commitErrors = false) {
    const t = st();
    const errs = {};
    const cleanValues = {};
    for (const r of ROWS) {
      const rawStr = rawInputs[r.id] !== undefined
        ? String(rawInputs[r.id]).trim()
        : (draft.values[r.id] !== undefined ? String(draft.values[r.id]) : '');
      if (rawStr === '') continue;
      if (!/^-?\d+$/.test(rawStr)) {
        errs[r.id] = t.errInt(r.min, r.max);
        continue;
      }
      const iv = Number(rawStr);
      if (!Number.isInteger(iv) || iv < r.min || iv > r.max) {
        errs[r.id] = t.errInt(r.min, r.max);
        continue;
      }
      if (r.mode === 'L' || iv !== r.base) cleanValues[r.id] = iv;
    }
    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: { enabled: Boolean(draft.enabled), values: cleanValues },
    };
  }

  function computeDirtyCount() {
    if (!loaded) return 0;
    let diffs = 0;
    if (Boolean(saved.enabled) !== Boolean(draft.enabled)) diffs++;
    for (const r of ROWS) {
      const sv = saved.values[r.id] !== undefined ? String(saved.values[r.id]) : '';
      const dv = rawInputs[r.id] !== undefined ? String(rawInputs[r.id]).trim() : (draft.values[r.id] !== undefined ? String(draft.values[r.id]) : '');
      if (sv !== dv) diffs++;
    }
    return diffs;
  }

  function computeActiveCount() {
    if (!loaded || !draft.enabled) return 0;
    return Object.keys(draft.values).length;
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
      const firstErr = Object.values(check.errors)[0] || st().errSave;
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
        const msg = res?.status === 409 ? st().errConflict : (res?.data?.error || st().errSave);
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
      if (!opts.silentToast) emitToast(st().savedToast, 'ok');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: true };
    } catch {
      saving = false;
      const msg = st().errSave;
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
    liveRef = null;
    pagerRef = null;
    cardRefs = {};
  }

  function applyPreset(presetId) {
    selectedPreset = presetId;
    const nextVals = {};
    if (presetId === 'gentle_traps') {
      nextVals.wave18_sanctum_trap_loss = 80;
    } else if (presetId !== 'default') {
      const found = (meta?.presets || []).find(p => p.id === presetId);
      if (found && found.values && typeof found.values === 'object') {
        for (const [k, v] of Object.entries(found.values)) {
          if (SPEC_BY_ID.has(k) && Number.isInteger(Number(v))) nextVals[k] = Number(v);
        }
      }
    }
    draft.values = nextVals;
    syncRawFromDraft();
    fieldErrors = {};
    notify('draft');
    const t = st();
    emitToast(t.toastPresetApplied(presetId === 'gentle_traps' ? t.presetGentleTraps : t.presetDefault), 'info');
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function evaluatePreview() {
    const baseLoss = Math.max(0, Number(previewState.loss) || 0);
    const hitPct = draft.enabled && draft.values.wave18_sanctum_hit_resolve_loss !== undefined
      ? Math.max(50, Math.min(150, draft.values.wave18_sanctum_hit_resolve_loss)) : 100;
    const loss = baseLoss === 0 ? 0 : Math.max(1, Math.round(baseLoss * hitPct / 100));
    const pool = Math.max(0, Number(previewState.pool) || 0);
    const inspPct = draft.enabled && draft.values.wave16_sanctum_inspiration_absorb !== undefined
      ? Math.max(50, Math.min(100, draft.values.wave16_sanctum_inspiration_absorb)) : 100;
    const baseAbsorb = Math.min(loss, pool);
    const absorbed = pool === 0 || loss === 0 ? 0 : Math.min(baseAbsorb, Math.floor(baseAbsorb * inspPct / 100));
    const remPool = pool - absorbed;
    const remLoss = loss - absorbed;

    const baseCost = Math.max(5, Number(previewState.baseCost) || 180);
    const merchPct = draft.enabled && draft.values.wave18_sanctum_scaled_merchant !== undefined
      ? Math.max(50, Math.min(150, draft.values.wave18_sanctum_scaled_merchant)) : 100;
    const scaledPrice = Math.max(5, Math.round(baseCost * merchPct / 100));
    const bal = Math.max(0, Number(previewState.balance) || 0);
    const cap = Math.max(0, Number(previewState.capacity) || 0);
    const exceedsCap = scaledPrice > cap;
    const deficit = Math.max(0, scaledPrice - bal);

    const baseRooms = Math.max(0, Number(previewState.baseRooms) || 4);
    const roomLim = draft.enabled && draft.values.wave18_sanctum_rooms_visible !== undefined
      ? Math.max(1, Math.min(20, draft.values.wave18_sanctum_rooms_visible)) : null;
    const effRooms = roomLim === null ? baseRooms : Math.min(baseRooms, roomLim);

    return { loss, pool, absorbed, remPool, remLoss, scaledPrice, bal, cap, exceedsCap, deficit, baseRooms, effRooms, roomLim };
  }

  function updateSummaryAndCounts() {
    const t = st();
    const counts = { primary: 0, defence: 0, currency: 0 };
    for (const r of ROWS) {
      if (draft.values[r.id] !== undefined) counts[r.group]++;
    }
    if (cardRefs.primary) cardRefs.primary.setEditCount(counts.primary);
    if (cardRefs.defence) cardRefs.defence.setEditCount(counts.defence);
    if (cardRefs.currency) cardRefs.currency.setEditCount(counts.currency);

    const totalEdits = counts.primary + counts.defence + counts.currency;
    if (headerRef) {
      if (!draft.enabled) headerRef.setStatus(t.statusOff, '');
      else if (totalEdits === 0) headerRef.setStatus(t.statusIdle, 'warn');
      else headerRef.setStatus(t.statusOn, 'ok');
      headerRef.setDirtyState({ dirty: computeDirtyCount() > 0, valid: Object.keys(fieldErrors).length === 0, saving });
    }

    if (!liveRef) return;
    const p = evaluatePreview();
    liveRef.setMetric('absorb', t.prevAbsorbVal(p.remLoss, p.absorbed), {
      tone: p.remLoss > 0 ? 'accent' : 'ok',
      sub: t.prevAbsorbSub(p.loss, p.pool, p.remPool),
    });
    if (p.exceedsCap) {
      liveRef.setMetric('wallet', t.prevWalletCapVal(p.scaledPrice), {
        tone: 'danger',
        sub: t.prevWalletCapSub(p.cap),
      });
    } else if (p.deficit > 0) {
      liveRef.setMetric('wallet', t.prevWalletShortVal(p.scaledPrice, p.deficit), {
        tone: 'warn',
        sub: t.prevWalletShortSub(p.bal),
      });
    } else {
      liveRef.setMetric('wallet', t.prevWalletOkVal(p.scaledPrice), {
        tone: 'ok',
        sub: t.prevWalletOkSub(p.bal - p.scaledPrice),
      });
    }
    liveRef.setMetric('rooms', t.prevRoomsVal(p.baseRooms, p.effRooms), {
      tone: p.roomLim !== null ? 'accent' : '',
      sub: t.prevRoomsSub(p.roomLim),
    });
  }

  function buildFieldControl(spec) {
    const t = st();
    const labelText = t[spec.i18n] || spec.id;
    const inputId = 'v1417_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';
    const isCap = spec.mode === 'L';

    const row = BSUI.createParamRow({
      inputId,
      rangeId,
      errId,
      formulaId: spec.id,
      baseValue: isCap ? null : spec.base,
      defaultSlider: isCap ? spec.max : spec.base,
      min: spec.min,
      max: spec.max,
      step: 1,
      unit: isCap ? '' : '%',
      emptyPlaceholder: isCap ? t.atMostPh : '',
      emptyStateText: isCap ? t.atMostPh : '',
      onChange: rawStr => {
        rawInputs[spec.id] = rawStr;
        const trimmed = String(rawStr ?? '').trim();
        if (trimmed === '') {
          delete draft.values[spec.id];
        } else {
          const parsed = Number(trimmed);
          if (Number.isInteger(parsed)) {
            if (!isCap && parsed === spec.base) delete draft.values[spec.id];
            else draft.values[spec.id] = parsed;
          }
        }
        const res = validateDraft(false);
        fieldErrors[spec.id] = res.errors[spec.id] || '';
        row.sync(rawInputs[spec.id], fieldErrors[spec.id], saving);
        updateSummaryAndCounts();
        renderAllTableRows();
        notify('draft');
      },
    });
    row.localize({
      label: isCap ? `${labelText} (${t.atMost})` : labelText,
      baseText: isCap ? t.atMostPh : `${BSUI.dict().basePrefix} ${spec.base}%`,
      rangeText: isCap ? `${spec.min}–${spec.max}` : `${spec.min}–${spec.max}%`,
      resetAria: t.resetFieldAria(labelText),
    });
    row.sync(rawInputs[spec.id] || '', fieldErrors[spec.id] || '', saving);
    return row.el;
  }

  function renderAllTableRows() {
    if (!activeHost) return;
    const tbody = activeHost.querySelector('#v1417Rows');
    if (!tbody) return;
    const t = st();
    const q = searchQuery.trim().toLowerCase();
    const filtered = ROWS.filter(r => {
      const hasVal = draft.values[r.id] !== undefined;
      if (changedOnly && !hasVal) return false;
      if (!q) return true;
      const hay = `${V14_SANCTUM_I18N.ru[r.i18n]} ${V14_SANCTUM_I18N.en[r.i18n]}`.toLowerCase();
      return hay.includes(q);
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    const editedTotal = ROWS.filter(r => draft.values[r.id] !== undefined).length;
    allSumUi?.setCount(ROWS.length, editedTotal);

    tbody.replaceChildren();
    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 3;
      td.className = 'muted';
      td.textContent = t.noResults;
      tr.append(td);
      tbody.append(tr);
    } else {
      for (const r of slice) {
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = t[r.i18n];
        const tdVal = document.createElement('td');
        const curVal = draft.values[r.id];
        tdVal.textContent = curVal === undefined
          ? (r.mode === 'L' ? t.atMostPh : '100%')
          : (r.mode === 'L' ? `${t.atMost} ${curVal}` : `${curVal}%`);
        const tdAct = document.createElement('td');
        const rst = BSUI.el('button', 'bsu-reset-btn' + (curVal !== undefined ? ' is-active' : ''), '↺');
        rst.type = 'button';
        rst.disabled = saving || curVal === undefined;
        rst.setAttribute('aria-label', t.resetFieldAria(t[r.i18n]));
        rst.onclick = () => {
          delete draft.values[r.id];
          rawInputs[r.id] = '';
          delete fieldErrors[r.id];
          notify('draft');
          if (activeHost && activeHost.isConnected) paint(activeHost);
        };
        tdAct.append(rst);
        tr.append(tdName, tdVal, tdAct);
        tbody.append(tr);
      }
    }
    if (pagerRef) pagerRef.update(tablePage, totalPages, saving);
  }

  function paint(host) {
    if (!host) return;
    const t = st();
    host.replaceChildren();

    const sheet = BSUI.el('div', 'bsu-sheet');
    sheet.id = 'v1417';
    sheet.setAttribute('aria-labelledby', 'v1417Title');

    headerRef = BSUI.createEditorHeader({
      prefix: 'v1417',
      titleId: 'v1417Title',
      statusId: 'v1417Status',
      onId: 'v1417On',
      presetId: 'v1417Preset',
      showSaveActions: false,
      presets: [
        { value: 'default' },
        { value: 'gentle_traps' },
      ],
      onToggle: checked => {
        draft.enabled = checked;
        updateSummaryAndCounts();
        notify('draft');
      },
      onApplyPreset: val => applyPreset(val),
    });
    headerRef.localize({
      title: t.title,
      desc: t.desc,
      enable: t.on,
      presets: t.preset,
      presetsTitle: t.presetsTitle,
      presetLabels: {
        default: t.presetDefault,
        gentle_traps: t.presetGentleTraps,
      },
    });
    if (headerRef.presetSel) headerRef.presetSel.value = selectedPreset;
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
        retryId: 'v1417Retry',
        onAction: () => ensureLoaded(true),
      });
      n.set(t.errLoad, true);
      if (n.actionBtn) n.actionBtn.textContent = t.retry;
      sheet.append(n.el);
      host.append(sheet);
      updateSummaryAndCounts();
      return;
    }

    // Live room & wallet preview strip + inline sample context inputs
    liveRef = BSUI.createLiveSummary({
      id: 'v1417PreviewBox',
      cols: 3,
      items: [
        { key: 'absorb', valueId: 'v1417PreviewAbsorb' },
        { key: 'wallet', valueId: 'v1417PreviewWallet' },
        { key: 'rooms', valueId: 'v1417PreviewRooms' },
      ],
    });
    liveRef.localize({
      title: t.liveTitle,
      baseNote: t.liveBaseNote,
      labels: {
        absorb: t.colAbsorb,
        wallet: t.colWallet,
        rooms: t.colRooms,
      },
    });

    const ctxBox = BSUI.el('div', 'bsu-inspector');
    const ctxHead = BSUI.el('div', 'bsu-inspector-head');
    ctxHead.append(BSUI.el('span', 'bsu-inspector-title', t.ctxTitle));
    const ctxInputs = BSUI.el('div', 'bsu-inspector-inputs');
    const makeCtxInput = (lbl, field, min, max) => {
      const f = BSUI.el('label', 'bsu-inspector-field');
      f.append(BSUI.el('span', '', lbl));
      const inp = document.createElement('input');
      inp.type = 'number';
      inp.min = String(min);
      inp.max = String(max);
      inp.step = '1';
      inp.value = String(previewState[field]);
      inp.oninput = () => {
        const n = Number(inp.value);
        if (Number.isFinite(n) && n >= min) {
          previewState[field] = n;
          updateSummaryAndCounts();
        }
      };
      f.append(inp);
      return f;
    };
    ctxInputs.append(
      makeCtxInput(t.prevLossLbl, 'loss', 0, 10000),
      makeCtxInput(t.prevPoolLbl, 'pool', 0, 10000),
      makeCtxInput(t.prevBaseCostLbl, 'baseCost', 5, 10000),
      makeCtxInput(t.prevBalanceLbl, 'balance', 0, 100000),
      makeCtxInput(t.prevCapLbl, 'capacity', 0, 100000),
    );
    ctxBox.append(ctxHead, ctxInputs);
    liveRef.el.append(ctxBox);
    sheet.append(liveRef.el);

    const grid = BSUI.createGroupGrid();

    const primCard = BSUI.createGroupCard({ id: 'v1417PrimaryCard', titleId: 'v1417Main' });
    primCard.setHeader(t.main, t.mainDesc);
    for (const r of ROWS.filter(x => x.group === 'primary')) primCard.body.append(buildFieldControl(r));

    const defCard = BSUI.createGroupCard({ id: 'v1417DefenceCard', titleId: 'v1417Second' });
    defCard.setHeader(t.second, t.secondDesc);
    const absorbNotice = BSUI.createNotice({ tone: 'info' });
    absorbNotice.set(t.absorbHint, true);
    defCard.body.append(absorbNotice.el);
    for (const r of ROWS.filter(x => x.group === 'defence')) defCard.body.append(buildFieldControl(r));

    const curCard = BSUI.createGroupCard({ id: 'v1417MerchantCard', titleId: 'v1417More', fullWidth: true });
    curCard.setHeader(t.more, t.moreDesc);
    const walNotice = BSUI.createNotice({ tone: 'info' });
    walNotice.set(t.walletHint, true);
    curCard.body.append(walNotice.el);
    for (const r of ROWS.filter(x => x.group === 'currency')) curCard.body.append(buildFieldControl(r));

    cardRefs = { primary: primCard, defence: defCard, currency: curCard };
    grid.append(primCard.el, defCard.el, curCard.el);
    sheet.append(grid);

    // Searchable summary table
    const tableCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = BSUI.el('details', 'bsu-table-details');
    allDet.id = 'v1417AllDetails';
    allDet.open = Boolean(detailsOpen.all);
    allDet.ontoggle = () => { detailsOpen.all = allDet.open; };
    allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1417AllSummary',
      titleId: 'v1417AllSumTitle',
      countId: 'v1417AllCount',
    });
    allSumUi.setTitle(t.allValues);
    const allSum = allSumUi.sumEl;

    const filterRow = BSUI.el('div', 'bsu-filter-bar');
    const qInp = document.createElement('input');
    qInp.id = 'v1417Query';
    qInp.type = 'search';
    qInp.placeholder = t.search;
    qInp.setAttribute('aria-label', t.search);
    qInp.value = searchQuery;
    qInp.oninput = () => {
      searchQuery = qInp.value;
      tablePage = 1;
      renderAllTableRows();
    };

    const chLbl = BSUI.el('label', 'chk-label');
    const chInp = document.createElement('input');
    chInp.id = 'v1417ChangedOnly';
    chInp.type = 'checkbox';
    chInp.checked = changedOnly;
    chInp.onchange = () => {
      changedOnly = Boolean(chInp.checked);
      tablePage = 1;
      renderAllTableRows();
    };
    chLbl.append(chInp, document.createTextNode(' ' + t.changedOnly));
    filterRow.append(qInp, chLbl);

    const reg = BSUI.el('div', 'bsu-table-region');
    reg.setAttribute('role', 'region');
    reg.setAttribute('aria-label', t.resultsRegion);
    reg.tabIndex = 0;

    const tbl = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const headTr = document.createElement('tr');
    for (const hTxt of [t.thName, t.thValue, t.thAction]) {
      const th = document.createElement('th');
      th.scope = 'col';
      th.textContent = hTxt;
      headTr.append(th);
    }
    thead.append(headTr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1417Rows';
    tbl.append(thead, tbody);
    reg.append(tbl);

    pagerRef = BSUI.createPager({
      prevId: 'v1417PrevBtn',
      infoId: 'v1417PageOut',
      nextId: 'v1417NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTableRows(); } },
      onNext: () => { tablePage++; renderAllTableRows(); },
    });
    pagerRef.localize({ prev: t.prev, next: t.next });

    allDet.append(allSum, filterRow, reg, pagerRef.el);
    tableCard.append(allDet);
    sheet.append(tableCard);

    host.append(sheet);
    updateSummaryAndCounts();
    renderAllTableRows();
    if (typeof BSUI !== 'undefined' && typeof BSUI.consumeFocusField === 'function') {
      BSUI.consumeFocusField(host);
    }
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
    ROWS,
    renderTab,
    leave,
    ensureLoaded,
    save,
    discard,
    applyPreset,
    resetDraftToDefault,
    getState: () => ({ loaded, version, saved: cloneConfig(saved), draft: cloneConfig(draft), meta }),
    setDraftValue: (id, val) => {
      if (!SPEC_BY_ID.has(id)) return false;
      rawInputs[id] = val === null || val === undefined ? '' : String(val);
      if (rawInputs[id] === '') delete draft.values[id];
      else if (Number.isInteger(Number(rawInputs[id]))) draft.values[id] = Number(rawInputs[id]);
      notify('draft');
      return true;
    },
    setEnabled: on => { draft.enabled = Boolean(on); notify('draft'); },
  };
})();

if (typeof window !== 'undefined') window.v14Sanctum = v14Sanctum;
