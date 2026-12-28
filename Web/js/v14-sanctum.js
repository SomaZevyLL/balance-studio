// Balance Studio V14-17 Sanctum Formulas Hub tab & v14.sanctum bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses apiRequest() exclusively, never resets studioSignal.
const V14_SANCTUM_I18N = {
  ru: {
    btn: 'Святилище',
    title: 'Святилище',
    main: 'Решимость',
    second: 'Поглощение',
    more: 'Торговец',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetGentleTraps: 'Мягкие ловушки',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    atMost: 'Не больше',
    atMostPh: 'Без потолка',
    inheritPh: '100%',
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
    previewTitle: 'Пример расчёта решимости и кошелька',
    prevLossLbl: 'Входящая потеря',
    prevPoolLbl: 'Запас вдохновения',
    prevAbsorbOut: (loss, pool, abs, remPool, remLoss) => `Потеря ${loss}, запас ${pool} → поглощено ${abs} (остаток запаса ${remPool}, потеря решимости ${remLoss})`,
    prevBaseCostLbl: 'Базовая цена',
    prevBalanceLbl: 'Остаток ауреусов',
    prevCapLbl: 'Вместимость кошелька',
    prevWalletOk: (price, bal) => `Цена ${price} ауреусов · хватает (остаток после покупки: ${bal - price})`,
    prevWalletShort: (price, bal, def) => `Цена ${price} ауреусов · временно не хватает ${def} (остаток ${bal}, в пределах вместимости)`,
    prevWalletCap: (price, cap) => `Непосильная цена: ${price} ауреусов превышает вместимость кошелька (${cap})`,
    prevRoomsOut: (baseR, effR) => `Видимые комнаты (база ${baseR}): ${effR}`,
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
    main: 'Resolve',
    second: 'Absorption',
    more: 'Merchant',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetGentleTraps: 'Gentle traps',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    atMost: 'At most',
    atMostPh: 'No cap',
    inheritPh: '100%',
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
    previewTitle: 'Resolve and wallet preview',
    prevLossLbl: 'Incoming loss',
    prevPoolLbl: 'Inspiration pool',
    prevAbsorbOut: (loss, pool, abs, remPool, remLoss) => `Loss ${loss}, pool ${pool} → absorbed ${abs} (pool left ${remPool}, resolve lost ${remLoss})`,
    prevBaseCostLbl: 'Base price',
    prevBalanceLbl: 'Aureus balance',
    prevCapLbl: 'Wallet capacity',
    prevWalletOk: (price, bal) => `Price ${price} Aureus · affordable (remaining balance: ${bal - price})`,
    prevWalletShort: (price, bal, def) => `Price ${price} Aureus · temporarily short by ${def} (balance ${bal}, within capacity)`,
    prevWalletCap: (price, cap) => `Unaffordable price: ${price} Aureus exceeds wallet capacity (${cap})`,
    prevRoomsOut: (baseR, effR) => `Visible rooms (base ${baseR}): ${effR}`,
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
  let previewOpen = false;
  let previewState = { loss: 40, pool: 30, baseCost: 360, balance: 200, capacity: 500, baseRooms: 4 };
  let detailsOpen = { defence: false, merchant: false, all: false };
  let searchQuery = '';
  let changedOnly = false;
  let tablePage = 1;
  let activeHost = null;
  let activeTokenCheck = null;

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
      if (r.mode === 'L' || iv !== r.base) {
        cleanValues[r.id] = iv;
      }
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(draft.enabled),
        values: cleanValues,
      }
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

  function applyPreset(presetId) {
    selectedPreset = presetId;
    // Presets replace ONLY the sheet draft values and NEVER toggle 'enabled'.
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
    if (activeHost && activeHost.isConnected) paint(activeHost);
  }

  function evaluatePreview() {
    const loss = Math.max(0, Number(previewState.loss) || 0);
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

    return { loss, pool, absorbed, remPool, remLoss, scaledPrice, bal, cap, exceedsCap, deficit, baseRooms, effRooms };
  }

  function updatePreviewBlock() {
    if (!activeHost) return;
    const box = activeHost.querySelector('#v1417PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;
    const t = st();
    const p = evaluatePreview();
    const outAbs = box.querySelector('#v1417PreviewAbsorb');
    const outWal = box.querySelector('#v1417PreviewWallet');
    const outRooms = box.querySelector('#v1417PreviewRooms');
    if (outAbs) outAbs.textContent = t.prevAbsorbOut(p.loss, p.pool, p.absorbed, p.remPool, p.remLoss);
    if (outWal) {
      outWal.textContent = p.exceedsCap
        ? t.prevWalletCap(p.scaledPrice, p.cap)
        : (p.deficit > 0 ? t.prevWalletShort(p.scaledPrice, p.bal, p.deficit) : t.prevWalletOk(p.scaledPrice, p.bal));
    }
    if (outRooms) outRooms.textContent = t.prevRoomsOut(p.baseRooms, p.effRooms);
  }

  function buildFieldControl(spec) {
    const t = st();
    const labelText = t[spec.i18n] || spec.id;
    const inputId = 'v1417_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';
    const rawStr = rawInputs[spec.id] !== undefined ? rawInputs[spec.id] : '';
    const errText = fieldErrors[spec.id] || '';
    const isModified = rawStr !== '' && (spec.mode === 'L' || Number(rawStr) !== spec.base);

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.textContent = spec.mode === 'L' ? `${labelText} (${t.atMost})` : labelText;
    const baseEl = document.createElement('small');
    baseEl.className = 'muted';
    baseEl.textContent = spec.mode === 'L' ? `${spec.min}–${spec.max}` : `${spec.min}–${spec.max}%`;
    head.append(nameEl, baseEl);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const rng = document.createElement('input');
    rng.id = rangeId;
    rng.type = 'range';
    rng.min = String(spec.min);
    rng.max = String(spec.max);
    rng.step = '1';
    rng.value = String(draft.values[spec.id] !== undefined ? draft.values[spec.id] : (spec.base ?? spec.max));
    rng.disabled = saving;
    rng.setAttribute('aria-label', labelText);

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = String(spec.min);
    num.max = String(spec.max);
    num.step = '1';
    num.placeholder = spec.mode === 'L' ? t.atMostPh : t.inheritPh;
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
      rawInputs[spec.id] = valStr;
      const trimmed = valStr.trim();
      if (trimmed === '') {
        delete draft.values[spec.id];
        rng.value = String(spec.base ?? spec.max);
        resetBtn.hidden = true;
      } else {
        const parsed = Number(trimmed);
        if (Number.isInteger(parsed)) {
          if (spec.mode !== 'L' && parsed === spec.base) {
            delete draft.values[spec.id];
            resetBtn.hidden = true;
          } else {
            draft.values[spec.id] = parsed;
            resetBtn.hidden = false;
          }
          if (parsed >= spec.min && parsed <= spec.max) rng.value = String(parsed);
        } else {
          resetBtn.hidden = false;
        }
      }
      const res = validateDraft(false);
      const nextErr = res.errors[spec.id] || '';
      fieldErrors[spec.id] = nextErr;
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
      renderAllTableRows();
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

  function renderAllTableRows() {
    if (!activeHost) return;
    const tbody = activeHost.querySelector('#v1417Rows');
    const pagerOut = activeHost.querySelector('#v1417PageOut');
    const prevBtn = activeHost.querySelector('#v1417PrevBtn');
    const nextBtn = activeHost.querySelector('#v1417NextBtn');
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
        const span = document.createElement('span');
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'btn-sm';
        rst.textContent = '↺';
        rst.hidden = curVal === undefined;
        rst.disabled = saving;
        rst.setAttribute('aria-label', t.resetFieldAria(t[r.i18n]));
        rst.onclick = () => {
          delete draft.values[r.id];
          rawInputs[r.id] = '';
          delete fieldErrors[r.id];
          notify('draft');
          if (activeHost && activeHost.isConnected) paint(activeHost);
        };
        span.append(rst);
        tdAct.append(span);
        tr.append(tdName, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    if (pagerOut) pagerOut.textContent = `${tablePage} / ${totalPages}`;
    if (prevBtn) prevBtn.disabled = tablePage <= 1;
    if (nextBtn) nextBtn.disabled = tablePage >= totalPages;
  }

  function paint(host) {
    if (!host) return;
    const t = st();
    host.replaceChildren();

    const card = document.createElement('div');
    card.className = 'v14-card';
    card.id = 'v1417';
    card.setAttribute('aria-labelledby', 'v1417Title');

    const titleRow = document.createElement('div');
    titleRow.className = 'v14-tools';
    titleRow.style.justifyContent = 'space-between';

    const titleEl = document.createElement('h2');
    titleEl.id = 'v1417Title';
    titleEl.tabIndex = -1;
    titleEl.textContent = t.title;

    const noteBadge = document.createElement('span');
    noteBadge.className = 'badge';
    noteBadge.textContent = t.baseNote;

    titleRow.append(titleEl, noteBadge);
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

    // Top controls: Enable + Preset + Preview
    const tools = document.createElement('div');
    tools.className = 'v14-tools';

    const onLabel = document.createElement('label');
    const onInput = document.createElement('input');
    onInput.id = 'v1417On';
    onInput.type = 'checkbox';
    onInput.checked = Boolean(draft.enabled);
    onInput.disabled = saving;
    onInput.onchange = () => {
      draft.enabled = Boolean(onInput.checked);
      updatePreviewBlock();
      notify('draft');
    };
    onLabel.append(onInput, document.createTextNode(' ' + t.on));

    const presetLabel = document.createElement('label');
    presetLabel.setAttribute('for', 'v1417Preset');
    presetLabel.textContent = t.preset + ' ';
    const presetSel = document.createElement('select');
    presetSel.id = 'v1417Preset';
    presetSel.disabled = saving;
    const optDef = document.createElement('option');
    optDef.value = 'default';
    optDef.textContent = t.presetDefault;
    optDef.selected = selectedPreset === 'default';
    const optGentle = document.createElement('option');
    optGentle.value = 'gentle_traps';
    optGentle.textContent = t.presetGentleTraps;
    optGentle.selected = selectedPreset === 'gentle_traps';
    presetSel.append(optDef, optGentle);
    presetSel.onchange = () => applyPreset(presetSel.value);
    presetLabel.append(presetSel);

    const previewBtn = document.createElement('button');
    previewBtn.type = 'button';
    previewBtn.id = 'v1417PreviewBtn';
    previewBtn.className = 'btn-sm';
    previewBtn.textContent = t.preview;
    previewBtn.onclick = () => {
      previewOpen = !previewOpen;
      updatePreviewBlock();
    };

    tools.append(onLabel, presetLabel, previewBtn);
    card.append(tools);

    // Preview box: Absorption + Control wallet + Rooms
    const previewBox = document.createElement('div');
    previewBox.id = 'v1417PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = !previewOpen;
    const prevTitle = document.createElement('strong');
    prevTitle.textContent = t.previewTitle;
    const prevInputs = document.createElement('div');
    prevInputs.className = 'v14-row';
    const makeNumPreview = (lbl, field, min, max) => {
      const l = document.createElement('label');
      l.textContent = lbl;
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
          updatePreviewBlock();
        }
      };
      l.append(inp);
      return l;
    };
    prevInputs.append(
      makeNumPreview(t.prevLossLbl, 'loss', 0, 10000),
      makeNumPreview(t.prevPoolLbl, 'pool', 0, 10000),
      makeNumPreview(t.prevBaseCostLbl, 'baseCost', 5, 10000),
      makeNumPreview(t.prevBalanceLbl, 'balance', 0, 100000),
      makeNumPreview(t.prevCapLbl, 'capacity', 0, 100000),
    );
    const outAbs = document.createElement('div'); outAbs.id = 'v1417PreviewAbsorb';
    const outWal = document.createElement('div'); outWal.id = 'v1417PreviewWallet';
    const outRooms = document.createElement('div'); outRooms.id = 'v1417PreviewRooms';
    previewBox.append(prevTitle, prevInputs, outAbs, outWal, outRooms);
    card.append(previewBox);

    // Primary section: Resolve (3 losses, restoration, rooms, merchant price)
    const mainHead = document.createElement('h3');
    mainHead.id = 'v1417Main';
    mainHead.textContent = t.main;
    card.append(mainHead);

    const primGrid = document.createElement('div');
    primGrid.className = 'v14-row';
    for (const r of ROWS.filter(x => x.group === 'primary')) {
      primGrid.append(buildFieldControl(r));
    }
    card.append(primGrid);

    // Details 1: Absorption & Defence
    const defDet = document.createElement('details');
    defDet.id = 'v1417DefenceDetails';
    defDet.open = Boolean(detailsOpen.defence);
    defDet.ontoggle = () => { detailsOpen.defence = defDet.open; };
    const defSum = document.createElement('summary');
    defSum.id = 'v1417Second';
    defSum.textContent = t.second;
    const defNote = document.createElement('p');
    defNote.className = 'muted';
    defNote.textContent = t.absorbHint;
    const defGrid = document.createElement('div');
    defGrid.className = 'v14-row';
    for (const r of ROWS.filter(x => x.group === 'defence')) {
      defGrid.append(buildFieldControl(r));
    }
    defDet.append(defSum, defNote, defGrid);
    card.append(defDet);

    // Details 2: Merchant & Currency
    const curDet = document.createElement('details');
    curDet.id = 'v1417MerchantDetails';
    curDet.open = Boolean(detailsOpen.merchant);
    curDet.ontoggle = () => { detailsOpen.merchant = curDet.open; };
    const curSum = document.createElement('summary');
    curSum.id = 'v1417More';
    curSum.textContent = t.more;
    const curNote = document.createElement('p');
    curNote.className = 'muted';
    curNote.textContent = t.walletHint;
    const curGrid = document.createElement('div');
    curGrid.className = 'v14-row';
    for (const r of ROWS.filter(x => x.group === 'currency')) {
      curGrid.append(buildFieldControl(r));
    }
    curDet.append(curSum, curNote, curGrid);
    card.append(curDet);

    // Details 3: Searchable all-values table (12 rows/page)
    const allDet = document.createElement('details');
    allDet.id = 'v1417AllDetails';
    allDet.open = Boolean(detailsOpen.all);
    allDet.ontoggle = () => { detailsOpen.all = allDet.open; };
    const allSum = document.createElement('summary');
    allSum.textContent = t.allValues;

    const filterRow = document.createElement('div');
    filterRow.className = 'v14-tools';
    const qLbl = document.createElement('label');
    qLbl.setAttribute('for', 'v1417Query');
    qLbl.textContent = t.search + ' ';
    const qInp = document.createElement('input');
    qInp.id = 'v1417Query';
    qInp.type = 'search';
    qInp.value = searchQuery;
    qInp.oninput = () => {
      searchQuery = qInp.value;
      tablePage = 1;
      renderAllTableRows();
    };
    qLbl.append(qInp);

    const chLbl = document.createElement('label');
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
    filterRow.append(qLbl, chLbl);

    const reg = document.createElement('div');
    reg.setAttribute('role', 'region');
    reg.setAttribute('aria-label', t.resultsRegion);
    reg.tabIndex = 0;

    const tbl = document.createElement('table');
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

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.id = 'v1417PrevBtn';
    prevBtn.className = 'btn-sm';
    prevBtn.textContent = t.prev;
    prevBtn.onclick = () => { if (tablePage > 1) { tablePage--; renderAllTableRows(); } };
    const pageOut = document.createElement('output');
    pageOut.id = 'v1417PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    const nextBtn = document.createElement('button');
    nextBtn.type = 'button';
    nextBtn.id = 'v1417NextBtn';
    nextBtn.className = 'btn-sm';
    nextBtn.textContent = t.next;
    nextBtn.onclick = () => { tablePage++; renderAllTableRows(); };
    pager.append(prevBtn, pageOut, nextBtn);

    allDet.append(allSum, filterRow, reg, pager);
    card.append(allDet);

    host.append(card);
    updatePreviewBlock();
    renderAllTableRows();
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
