// Balance Studio V14-12 Module Overrides & shared v14.modules bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses apiRequest() exclusively, never resets studioSignal.
const V14_MODULES_I18N = {
  ru: {
    btn: 'Переопределения модулей',
    title: 'Переопределения модулей',
    main: 'Модуль',
    second: 'Изменения',
    more: 'Ожидается загрузка',
    ai: 'ИИ · обычный / с бюджетом',
    refresh: 'Обновить',
    retry: 'Повторить',
    compare: 'Сравнить',
    confirmApply: 'Подтвердить',
    restorePrev: 'Вернуть прошлые значения',
    copyJson: 'Копировать плоский JSON',
    copiedJson: 'Плоский JSON скопирован в буфер обмена.',
    copyFailed: 'Не удалось скопировать JSON.',
    statusReady: 'Готово',
    statusPending: 'Ожидается загрузка',
    statusExternal: 'Внешнее изменение',
    statusUnreadable: 'Недоступно',
    readOnlyWarn: 'Каталог настроек доступен только для чтения. Можно сравнить изменения и скопировать плоский JSON.',
    externalWarn: 'Файл настроек модуля был изменён вне студии. Обновите данные перед новым сравнением.',
    pendingNote: 'Изменения записаны на диск и ожидают подтверждения перезагрузки модуля сервером. Если автослежение выключено, статус останется в ожидании до перезагрузки.',
    nextAreaNote: 'Режим планировщика ИИ действует для новых локаций после подтверждённой загрузки модуля. Соседние параметры модуля не читаются и не изменяются.',
    aiInherit: 'Наследовать (обычный)',
    aiBase: 'Обычный',
    aiBudgeted: 'С бюджетом (4 мс, 32 пути)',
    aiResetAria: 'Вернуть наследование режима ИИ',
    modGame: 'Игровое ядро · ИИ монстров',
    modSettlers: 'Кингсмарш',
    modWildwood: 'Дикий лес',
    modShrines: 'Святилища · эволюция',
    thStatus: 'Состояние',
    thAction: 'Переход',
    openCard: 'Открыть карточку',
    hereLabel: 'Открыто здесь',
    noOverrides: 'Базовые',
    overridesCount: n => `Правок: ${n}`,
    loading: 'Загрузка состояния модулей…',
    errLoad: 'Не удалось загрузить настройки модуля.',
    errPreview: 'Не удалось построить предпросмотр изменений.',
    errConflict: 'Файл настроек модуля изменился или токен подтверждения устарел. Обновите модуль и повторите сравнение.',
    errApply: 'Не удалось применить настройки модуля.',
    noDiff: 'Отличий от текущих настроек нет — запись не требуется.',
    diffTitle: 'Предпросмотр изменений',
    thField: 'Параметр',
    thBefore: 'Было',
    thAfter: 'Станет',
    valInherited: 'По умолчанию',
    valEnabled: 'Вкл.',
    valDisabled: 'Выкл.',
    confirmTitle: 'Подтвердить запись настроек модуля',
    confirmOk: 'Применить',
    confirmCancel: 'Отмена',
    confirmBody: (modName, lines) => `Записать изменения для «${modName}» в пользовательский слой модулей?\n\n${lines}\n\nПосле записи модуль перейдёт в ожидание перезагрузки.`,
    toastAppliedPending: modName => `Настройки «${modName}» записаны. Ожидается перезагрузка модуля.`,
    toastRestoredDraft: 'Прошлые значения загружены в черновик. Сравните и подтвердите запись.',
    auditTitle: 'Журнал операций этой сессии',
    auditEmpty: 'Операций записи в этой сессии не было.',
    appliesNow: 'Применяется при загрузке модуля',
    appliesNextArea: 'Применяется в новых областях',
    appliesRestart: 'Требует перезагрузки модуля или перезапуска',
    tableRegion: 'Статусы модулей',
    diffRegion: 'Сравнение изменений',
  },
  en: {
    btn: 'Module overrides',
    title: 'Module overrides',
    main: 'Module',
    second: 'Changes',
    more: 'Reload pending',
    ai: 'AI · base / budgeted',
    refresh: 'Refresh',
    retry: 'Retry',
    compare: 'Compare',
    confirmApply: 'Confirm',
    restorePrev: 'Load previous values',
    copyJson: 'Copy flat JSON',
    copiedJson: 'Flat JSON copied to clipboard.',
    copyFailed: 'Could not copy JSON.',
    statusReady: 'Ready',
    statusPending: 'Reload pending',
    statusExternal: 'External edit',
    statusUnreadable: 'Unavailable',
    readOnlyWarn: 'Module settings file is read-only. Preview and flat JSON copy are available.',
    externalWarn: 'This module settings file was modified externally. Refresh before previewing again.',
    pendingNote: 'Changes were written to disk and are awaiting module reload confirmation from the server. When file watching is off, status stays pending until reload.',
    nextAreaNote: 'AI timing mode applies to newly created areas after confirmed reload. Adjacent module settings are neither disclosed nor altered.',
    aiInherit: 'Inherit (base)',
    aiBase: 'Base',
    aiBudgeted: 'Budgeted (4 ms, 32 paths)',
    aiResetAria: 'Reset AI timing mode to inherit',
    modGame: 'Game core · Monster AI',
    modSettlers: 'Kingsmarch',
    modWildwood: 'Wildwood',
    modShrines: 'Shrines · evolution',
    thStatus: 'Status',
    thAction: 'Card',
    openCard: 'Open card',
    hereLabel: 'Shown here',
    noOverrides: 'Default',
    overridesCount: n => `Overrides: ${n}`,
    loading: 'Loading module status…',
    errLoad: 'Could not load module settings.',
    errPreview: 'Could not build change preview.',
    errConflict: 'Module settings changed on disk or the preview token expired. Refresh and compare again.',
    errApply: 'Could not apply module overrides.',
    noDiff: 'No differences from current settings — nothing to write.',
    diffTitle: 'Change preview',
    thField: 'Setting',
    thBefore: 'Before',
    thAfter: 'After',
    valInherited: 'Default',
    valEnabled: 'On',
    valDisabled: 'Off',
    confirmTitle: 'Confirm module override write',
    confirmOk: 'Apply',
    confirmCancel: 'Cancel',
    confirmBody: (modName, lines) => `Write overrides for "${modName}" into the user module layer?\n\n${lines}\n\nStatus remains reload pending until confirmed by the server.`,
    toastAppliedPending: modName => `Overrides for "${modName}" written. Reload pending.`,
    toastRestoredDraft: 'Previous values loaded into the draft. Compare and confirm to apply.',
    auditTitle: 'Session operation log',
    auditEmpty: 'No writes recorded in this session.',
    appliesNow: 'Applies on module reload',
    appliesNextArea: 'Applies to newly entered areas',
    appliesRestart: 'Requires module reload or restart',
    tableRegion: 'Module statuses',
    diffRegion: 'Change preview',
  }
};

const v14Modules = (() => {
  const DOMAIN = 'v14.modules';
  const ORIGIN = 'v14-modules';
  const MODULE_IDS = ['Game', 'Settlers', 'Wildwood', 'Shrines'];
  const CARD_BY_MODULE = {
    Game: { cardId: 'global_maps', innerTab: 'modules' },
    Settlers: { cardId: 'settlers', innerTab: 'native' },
    Wildwood: { cardId: 'wildwood', innerTab: 'native' },
    Shrines: { cardId: 'shrine', innerTab: 'evolution' },
  };
  const MODULE_BY_CARD_INNER = {
    'global_maps/modules': 'Game',
    'settlers/native': 'Settlers',
    'wildwood/native': 'Wildwood',
    'shrine/evolution': 'Shrines',
  };

  const fieldLabelRegistry = new Map();
  fieldLabelRegistry.set('Game.aiTimingMode', {
    ru: V14_MODULES_I18N.ru.ai,
    en: V14_MODULES_I18N.en.ai,
  });

  const validatorsByModule = new Map();
  const reqTracker = () => (typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} });

  const summaryReq = reqTracker();
  const moduleReqs = new Map(MODULE_IDS.map(id => [id, reqTracker()]));

  let summariesLoaded = false;
  let summariesLoading = false;
  let summariesError = false;
  let summaries = [];

  const modules = new Map();
  for (const id of MODULE_IDS) {
    modules.set(id, {
      id,
      loaded: false,
      loading: false,
      error: false,
      errorMessage: '',
      stamp: 'absent',
      status: 'ready',
      external: false,
      writable: true,
      applies: id === 'Game' ? 'nextArea' : id === 'Shrines' ? 'restart' : 'now',
      base: {},
      saved: {},
      draft: {},
      previousValues: null,
      schema: [],
      audit: [],
      preview: null, // { stamp, diff, token, flatJson, writable }
      saving: false,
    });
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function mt() {
    return V14_MODULES_I18N[curLang()] || V14_MODULES_I18N.ru;
  }

  function getActiveSignal() {
    // Reuse existing view AbortSignal without ever resetting the global studioSignal.
    if (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted) return studioSignal;
    return undefined;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function setStyle(el, props) {
    if (el && el.style && props) Object.assign(el.style, props);
  }

  function moduleDisplayName(id) {
    const t = mt();
    if (id === 'Game') return t.modGame;
    if (id === 'Settlers') return t.modSettlers;
    if (id === 'Wildwood') return t.modWildwood;
    if (id === 'Shrines') return t.modShrines;
    return id;
  }

  function statusDisplay(status) {
    const t = mt();
    if (status === 'pending') return { text: t.statusPending, cls: 'badge warn' };
    if (status === 'external') return { text: t.statusExternal, cls: 'badge warn' };
    if (status === 'unreadable') return { text: t.statusUnreadable, cls: 'badge danger' };
    return { text: t.statusReady, cls: 'badge ok' };
  }

  function registerFieldLabels(moduleId, mapObj) {
    if (!moduleId || !mapObj || typeof mapObj !== 'object') return;
    for (const [k, pair] of Object.entries(mapObj)) {
      if (pair && typeof pair.ru === 'string' && typeof pair.en === 'string') {
        fieldLabelRegistry.set(`${moduleId}.${k}`, { ru: pair.ru, en: pair.en });
      }
    }
  }

  function registerValidator(moduleId, fn) {
    if (moduleId && typeof fn === 'function') validatorsByModule.set(moduleId, fn);
  }

  function fieldLabel(moduleId, key) {
    const entry = fieldLabelRegistry.get(`${moduleId}.${key}`);
    if (entry) return curLang() === 'en' ? entry.en : entry.ru;
    return mt().main;
  }

  function formatDisplayValue(moduleId, key, val) {
    const t = mt();
    if (val === null || val === undefined || val === '') return t.valInherited;
    if (typeof val === 'boolean') return val ? t.valEnabled : t.valDisabled;
    if (moduleId === 'Game' && key === 'aiTimingMode') {
      if (val === 'budgeted') return t.aiBudgeted;
      if (val === 'base') return t.aiBase;
    }
    return String(val);
  }

  function normalizeScalarCompare(val) {
    if (val === null || val === undefined) return null;
    if (typeof val === 'string') {
      const s = val.trim();
      return s === '' ? null : s;
    }
    if (typeof val === 'boolean') return val;
    if (typeof val === 'number') return Number.isFinite(val) ? Math.round(val * 10000) / 10000 : null;
    return val;
  }

  function sameDraftValue(a, b) {
    const na = normalizeScalarCompare(a);
    const nb = normalizeScalarCompare(b);
    if (na === null && nb === null) return true;
    if (na === null || nb === null) return false;
    if (typeof na === 'number' && typeof nb === 'number') return Math.abs(na - nb) <= 1e-6;
    return String(na) === String(nb);
  }

  function cloneMap(obj) {
    const out = {};
    if (!obj || typeof obj !== 'object') return out;
    for (const [k, v] of Object.entries(obj)) out[k] = v === undefined ? null : v;
    return out;
  }

  function getModuleState(moduleId) {
    return modules.get(moduleId) || null;
  }

  function getOpenModuleId() {
    if (typeof getOpenLeagueCard !== 'function') return null;
    const open = getOpenLeagueCard();
    if (!open || !open.cardId || !open.innerTab) return null;
    return MODULE_BY_CARD_INNER[`${open.cardId}/${open.innerTab}`] || null;
  }

  function countModuleDirty(moduleId) {
    const st = modules.get(moduleId);
    if (!st || !st.loaded) return 0;
    const keys = new Set([...Object.keys(st.base || {}), ...Object.keys(st.saved || {}), ...Object.keys(st.draft || {})]);
    let count = 0;
    for (const k of keys) {
      const sv = st.saved[k] ?? null;
      const dv = st.draft[k] ?? null;
      const bv = st.base[k];
      // Treat setting draft equal to base when saved is null as clean (matches server behavior).
      const effDraft = (dv !== null && bv !== undefined && sameDraftValue(dv, bv) && sv === null) ? null : dv;
      if (!sameDraftValue(sv, effDraft)) count++;
    }
    return count;
  }

  function totalDirtyCount() {
    let n = 0;
    for (const id of MODULE_IDS) n += countModuleDirty(id);
    return n;
  }

  function countModuleActive(moduleId) {
    if (!moduleId) {
      let sum = 0;
      for (const id of MODULE_IDS) sum += countModuleActive(id);
      return sum;
    }
    const st = modules.get(moduleId);
    if (st && st.loaded) {
      let n = 0;
      for (const [k, v] of Object.entries(st.draft)) {
        if (v === null || v === undefined || v === '') continue;
        if (st.base[k] !== undefined && sameDraftValue(v, st.base[k])) continue;
        n++;
      }
      return n;
    }
    const sumRow = summaries.find(x => x.id === moduleId);
    return sumRow && Number.isFinite(Number(sumRow.overridesCount)) ? Number(sumRow.overridesCount) : 0;
  }

  function notifySync(kind = 'draft') {
    if (typeof bsSync !== 'undefined' && typeof bsSync.notify === 'function') {
      bsSync.notify(DOMAIN, kind, ORIGIN);
    }
    if (typeof refreshLeagueHubBadges === 'function') {
      refreshLeagueHubBadges();
    }
  }

  function setDraftField(moduleId, key, rawVal) {
    const st = modules.get(moduleId);
    if (!st) return;
    const next = (rawVal === '' || rawVal === undefined) ? null : rawVal;
    st.draft[key] = next;
    st.preview = null;
    notifySync('draft');
  }

  function resetDraftField(moduleId, key) {
    setDraftField(moduleId, key, null);
  }

  function resetModuleDraftToBase(moduleId) {
    const st = modules.get(moduleId);
    if (!st || !st.loaded) return;
    for (const k of Object.keys(st.base)) st.draft[k] = null;
    st.preview = null;
    notifySync('draft');
  }

  function loadPreviousIntoDraft(moduleId) {
    const st = modules.get(moduleId);
    if (!st || !st.loaded || !st.previousValues) return false;
    for (const k of Object.keys(st.base)) {
      st.draft[k] = k in st.previousValues ? st.previousValues[k] : null;
    }
    st.preview = null;
    notifySync('draft');
    emitToast(mt().toastRestoredDraft, 'info');
    return true;
  }

  function discardModuleDraft(moduleId) {
    const st = modules.get(moduleId);
    if (!st || !st.loaded) return;
    st.draft = cloneMap(st.saved);
    st.preview = null;
  }

  async function loadSummaries(opts = {}) {
    if (typeof apiRequest !== 'function') return false;
    const isCurrent = summaryReq.begin();
    summariesLoading = true;
    summariesError = false;
    const signal = opts.signal !== undefined ? opts.signal : getActiveSignal();
    const res = await apiRequest('/api/v14/modules', signal ? { signal, cache: 'no-store' } : { cache: 'no-store' }, isCurrent);
    if (!isCurrent()) return false;
    summariesLoading = false;
    if (!res || !res.ok || !res.data || res.data.ok !== true || !Array.isArray(res.data.modules)) {
      summariesError = true;
      return false;
    }
    summaries = res.data.modules;
    summariesLoaded = true;
    summariesError = false;
    for (const row of summaries) {
      const st = modules.get(row.id);
      if (st && !st.loaded) {
        st.status = row.status || 'ready';
        st.external = !!row.external;
        st.stamp = row.stamp || 'absent';
        st.writable = row.writable !== false;
      }
    }
    if (typeof refreshLeagueHubBadges === 'function') refreshLeagueHubBadges();
    return true;
  }

  async function loadModule(moduleId, opts = {}) {
    const st = modules.get(moduleId);
    if (!st || typeof apiRequest !== 'function') return false;
    const isCurrent = moduleReqs.get(moduleId).begin();
    const keepDraft = opts.keepDraft !== false && st.loaded && countModuleDirty(moduleId) > 0;
    st.loading = true;
    st.error = false;
    st.errorMessage = '';

    const signal = opts.signal !== undefined ? opts.signal : getActiveSignal();
    const url = '/api/v14/modules?id=' + encodeURIComponent(moduleId);
    const res = await apiRequest(url, signal ? { signal, cache: 'no-store' } : { cache: 'no-store' }, isCurrent);
    if (!isCurrent()) return false;
    st.loading = false;

    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      st.error = true;
      st.errorMessage = res?.message || mt().errLoad;
      return false;
    }

    const d = res.data;
    st.stamp = String(d.stamp || 'absent');
    st.status = String(d.status || 'ready');
    st.external = !!d.external;
    st.writable = d.writable !== false;
    st.applies = String(d.applies || st.applies);
    st.base = cloneMap(d.base);
    st.saved = cloneMap(d.values);
    st.previousValues = d.previousValues && typeof d.previousValues === 'object' ? cloneMap(d.previousValues) : null;
    st.schema = Array.isArray(d.schema) ? d.schema : [];
    st.audit = Array.isArray(d.audit) ? d.audit : [];
    st.loaded = true;
    st.error = false;
    if (!keepDraft) {
      st.draft = cloneMap(st.saved);
      st.preview = null;
    }

    const sumRow = summaries.find(x => x.id === moduleId);
    if (sumRow) {
      sumRow.status = st.status;
      sumRow.external = st.external;
      sumRow.stamp = st.stamp;
      sumRow.writable = st.writable;
      sumRow.overridesCount = countModuleActive(moduleId);
    }

    notifySync('loaded');
    return true;
  }

  function buildChangesPayload(moduleId) {
    const st = modules.get(moduleId);
    if (!st || !st.loaded) return { ok: false, error: mt().errLoad, changes: {} };

    const customValidator = validatorsByModule.get(moduleId);
    if (typeof customValidator === 'function') {
      const checked = customValidator(st);
      if (!checked || checked.ok !== true) {
        return { ok: false, error: checked?.error || mt().errPreview, changes: {} };
      }
      return { ok: true, changes: checked.changes };
    }

    // Default builder for Game (strictly aiTimingMode only).
    const changes = {};
    if (moduleId === 'Game') {
      const raw = st.draft.aiTimingMode;
      const sv = st.saved.aiTimingMode ?? null;
      const normalized = (raw === null || raw === undefined || raw === '') ? null : String(raw);
      if (!sameDraftValue(sv, normalized)) {
        changes.aiTimingMode = normalized;
      }
    }
    return { ok: true, changes };
  }

  async function requestPreview(moduleId) {
    const st = modules.get(moduleId);
    if (!st || !st.loaded || typeof apiRequest !== 'function') {
      return { ok: false, status: 0, error: mt().errLoad };
    }

    const built = buildChangesPayload(moduleId);
    if (!built.ok) {
      emitToast(built.error, 'warn');
      return { ok: false, status: 422, error: built.error };
    }

    // Never attach view AbortSignal to POST operations.
    const res = await apiRequest('/api/v14/modules/preview', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        id: moduleId,
        stamp: st.stamp,
        changes: built.changes,
      }),
    });

    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      if (res && res.status === 409) {
        st.external = true;
        st.status = 'external';
        if (res.data?.stamp) st.stamp = String(res.data.stamp);
        st.preview = null;
        emitToast(mt().errConflict, 'err');
        return { ok: false, status: 409, code: 'conflict', error: mt().errConflict };
      }
      const msg = res?.message || mt().errPreview;
      emitToast(msg, 'err');
      return { ok: false, status: res?.status || 0, error: msg };
    }

    const d = res.data;
    st.writable = d.writable !== false;
    st.preview = {
      stamp: String(d.stamp || st.stamp),
      diff: Array.isArray(d.diff) ? d.diff : [],
      token: d.token || null,
      flatJson: typeof d.flatJson === 'string' ? d.flatJson : '{}',
      writable: st.writable,
    };
    return { ok: true, status: 200, preview: st.preview };
  }

  async function confirmAndApplyModule(moduleId, opts = {}) {
    const st = modules.get(moduleId);
    if (!st || !st.loaded || st.saving) return { ok: false, error: 'unavailable' };

    st.saving = true;
    try {
      let preview = st.preview;
      if (!preview || preview.stamp !== st.stamp || !preview.token) {
        const pr = await requestPreview(moduleId);
        if (!pr.ok) return { ok: false, error: pr.error || 'preview_failed' };
        preview = pr.preview;
      }

      if (!preview.diff || preview.diff.length === 0) {
        if (!opts.silentToast) emitToast(mt().noDiff, 'info');
        return { ok: true, noChanges: true };
      }

      if (!preview.writable || !preview.token) {
        emitToast(mt().readOnlyWarn, 'warn');
        return { ok: false, error: 'read_only' };
      }

      const lines = preview.diff
        .map(item => `• ${fieldLabel(moduleId, item.key)}: ${formatDisplayValue(moduleId, item.key, item.before)} → ${formatDisplayValue(moduleId, item.key, item.after)}`)
        .join('\n');
      const t = mt();
      const confirmed = typeof bsConfirm === 'function'
        ? await bsConfirm(t.confirmBody(moduleDisplayName(moduleId), lines), {
            title: t.confirmTitle,
            okText: t.confirmOk,
            cancelText: t.confirmCancel,
            danger: false,
          })
        : true;
      if (!confirmed) {
        return { ok: false, cancelled: true, error: 'cancelled' };
      }

      const headers = { 'Content-Type': 'application/json' };
      if (opts.skipRevision) headers['X-BS-Skip-Revision'] = '1';

      // Never attach view AbortSignal to POST apply.
      const res = await apiRequest('/api/v14/modules/apply', {
        method: 'POST',
        headers,
        body: JSON.stringify({
          id: moduleId,
          stamp: preview.stamp,
          token: preview.token,
        }),
      });

      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        st.preview = null;
        if (res && res.status === 409) {
          st.external = true;
          st.status = 'external';
          if (res.data?.stamp) st.stamp = String(res.data.stamp);
          emitToast(t.errConflict, 'err');
          return { ok: false, status: 409, error: 'conflict' };
        }
        emitToast(res?.message || t.errApply, 'err');
        return { ok: false, status: res?.status || 0, error: 'apply_failed' };
      }

      // Apply succeeded (202 Accepted, status === "pending"): update ONLY this module, never sibling module drafts.
      const nextSaved = cloneMap(st.saved);
      for (const item of preview.diff) {
        nextSaved[item.key] = item.after === undefined ? null : item.after;
      }
      st.previousValues = cloneMap(st.saved);
      st.saved = nextSaved;
      st.draft = cloneMap(nextSaved);
      st.stamp = String(res.data.stamp || st.stamp);
      st.status = String(res.data.status || 'pending');
      st.external = false;
      st.preview = null;

      const sumRow = summaries.find(x => x.id === moduleId);
      if (sumRow) {
        sumRow.status = st.status;
        sumRow.external = false;
        sumRow.stamp = st.stamp;
        sumRow.overridesCount = countModuleActive(moduleId);
      }

      emitToast(t.toastAppliedPending(moduleDisplayName(moduleId)), 'ok');
      notifySync('saved');
      return { ok: true, status: res.status || 202, moduleStatus: st.status, stamp: st.stamp };
    } finally {
      st.saving = false;
    }
  }

  async function copyFlatJson(text) {
    const t = mt();
    try {
      if (typeof navigator !== 'undefined' && navigator.clipboard && typeof navigator.clipboard.writeText === 'function') {
        await navigator.clipboard.writeText(text);
        emitToast(t.copiedJson, 'ok');
        return true;
      }
    } catch {}
    emitToast(t.copyFailed, 'warn');
    return false;
  }

  function renderDiffBox(box, moduleId, onAfterApply) {
    const t = mt();
    const st = modules.get(moduleId);
    box.replaceChildren();
    if (!st || !st.preview) {
      box.hidden = true;
      return;
    }
    box.hidden = false;
    const p = st.preview;

    const head = document.createElement('div');
    head.className = 'v14-tools';
    setStyle(head, { justifyContent: 'space-between', marginBottom: '8px' });
    const title = document.createElement('strong');
    title.textContent = t.diffTitle;
    head.append(title);

    const actions = document.createElement('div');
    actions.className = 'v14-tools';

    if (!p.writable) {
      const copyBtn = document.createElement('button');
      copyBtn.type = 'button';
      copyBtn.className = 'btn-sm';
      copyBtn.textContent = t.copyJson;
      copyBtn.onclick = () => copyFlatJson(p.flatJson || '{}');
      actions.append(copyBtn);
    } else if (p.diff.length > 0 && p.token) {
      const applyBtn = document.createElement('button');
      applyBtn.type = 'button';
      applyBtn.className = 'btn-sm primary';
      applyBtn.setAttribute('data-v14mod-confirm', moduleId);
      applyBtn.textContent = t.confirmApply;
      applyBtn.onclick = async () => {
        applyBtn.disabled = true;
        const res = await confirmAndApplyModule(moduleId);
        applyBtn.disabled = false;
        if (typeof onAfterApply === 'function') onAfterApply(res);
      };
      actions.append(applyBtn);
    }
    head.append(actions);
    box.append(head);

    if (p.diff.length === 0) {
      const msg = document.createElement('div');
      msg.className = 'muted';
      msg.textContent = t.noDiff;
      box.append(msg);
      return;
    }

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', t.diffRegion);
    region.setAttribute('tabindex', '0');

    const tbl = document.createElement('table');
    const thead = document.createElement('thead');
    const htr = document.createElement('tr');
    for (const lbl of [t.thField, t.thBefore, t.thAfter]) {
      const th = document.createElement('th');
      th.setAttribute('scope', 'col');
      th.textContent = lbl;
      htr.append(th);
    }
    thead.append(htr);

    const tbody = document.createElement('tbody');
    for (const item of p.diff) {
      const tr = document.createElement('tr');
      const tdK = document.createElement('td');
      tdK.textContent = fieldLabel(moduleId, item.key);
      const tdB = document.createElement('td');
      tdB.className = 'mono';
      tdB.textContent = formatDisplayValue(moduleId, item.key, item.before);
      const tdA = document.createElement('td');
      tdA.className = 'mono';
      tdA.textContent = formatDisplayValue(moduleId, item.key, item.after);
      tr.append(tdK, tdB, tdA);
      tbody.append(tr);
    }
    tbl.append(thead, tbody);
    region.append(tbl);
    box.append(region);

    if (!p.writable) {
      const pre = document.createElement('pre');
      pre.className = 'mono';
      setStyle(pre, { marginTop: '8px', overflowX: 'auto' });
      pre.textContent = p.flatJson || '{}';
      box.append(pre);
    }
  }

  function renderGlobalModulesTab(host, tokenCheck) {
    if (!host) return;
    const isValid = () => host.isConnected && (!tokenCheck || tokenCheck());

    const paint = () => {
      if (!isValid()) return;
      const t = mt();
      const gameSt = modules.get('Game');

      const card = document.createElement('div');
      card.id = 'v1412';
      card.className = 'v14-card';
      card.setAttribute('aria-labelledby', 'v1412Title');

      // 1) Header
      const hdr = document.createElement('div');
      hdr.className = 'v14-tools';
      setStyle(hdr, { justifyContent: 'space-between', marginBottom: '12px' });

      const left = document.createElement('div');
      left.className = 'v14-tools';
      const titleEl = document.createElement('h2');
      titleEl.id = 'v1412Title';
      titleEl.setAttribute('tabindex', '-1');
      setStyle(titleEl, { margin: '0' });
      titleEl.textContent = t.title;

      const stInfo = statusDisplay(gameSt.status);
      const badge = document.createElement('span');
      badge.id = 'v1412Status';
      badge.className = stInfo.cls;
      badge.textContent = stInfo.text;
      left.append(titleEl, badge);

      const right = document.createElement('div');
      right.className = 'v14-tools';
      const refreshBtn = document.createElement('button');
      refreshBtn.id = 'v1412Refresh';
      refreshBtn.type = 'button';
      refreshBtn.className = 'btn-sm';
      refreshBtn.textContent = t.refresh;
      refreshBtn.onclick = async () => {
        await Promise.all([loadSummaries(), loadModule('Game', { keepDraft: true })]);
        paint();
      };
      right.append(refreshBtn);
      hdr.append(left, right);
      card.append(hdr);

      // 2) Error / External / Read-only banners
      if (summariesError || gameSt.error) {
        const errBox = document.createElement('div');
        errBox.id = 'v1412LoadErr';
        errBox.className = 'warn-banner';
        errBox.setAttribute('role', 'alert');
        setStyle(errBox, { marginBottom: '10px' });
        const row = document.createElement('div');
        row.className = 'v14-tools';
        setStyle(row, { justifyContent: 'space-between' });
        const msg = document.createElement('span');
        msg.textContent = gameSt.errorMessage || t.errLoad;
        const retryBtn = document.createElement('button');
        retryBtn.id = 'v1412Retry';
        retryBtn.type = 'button';
        retryBtn.className = 'btn-sm';
        retryBtn.textContent = t.retry;
        retryBtn.onclick = async () => {
          await Promise.all([loadSummaries(), loadModule('Game', { keepDraft: true })]);
          paint();
        };
        row.append(msg, retryBtn);
        errBox.append(row);
        card.append(errBox);
      }

      if (gameSt.external) {
        const ext = document.createElement('div');
        ext.className = 'warn-banner';
        ext.setAttribute('role', 'status');
        setStyle(ext, { marginBottom: '10px' });
        ext.textContent = t.externalWarn;
        card.append(ext);
      }

      if (!gameSt.writable) {
        const ro = document.createElement('div');
        ro.className = 'warn-banner';
        ro.setAttribute('role', 'status');
        setStyle(ro, { marginBottom: '10px' });
        ro.textContent = t.readOnlyWarn;
        card.append(ro);
      }

      // 3) Status table of all 4 core modules
      const statusRegion = document.createElement('div');
      statusRegion.setAttribute('role', 'region');
      statusRegion.setAttribute('aria-label', t.tableRegion);
      statusRegion.setAttribute('tabindex', '0');
      setStyle(statusRegion, { marginBottom: '14px' });

      const tbl = document.createElement('table');
      const thead = document.createElement('thead');
      const htr = document.createElement('tr');
      const thMod = document.createElement('th');
      thMod.id = 'v1412Main';
      thMod.setAttribute('scope', 'col');
      thMod.textContent = t.main;
      const thChg = document.createElement('th');
      thChg.id = 'v1412Second';
      thChg.setAttribute('scope', 'col');
      thChg.textContent = t.second;
      const thSt = document.createElement('th');
      thSt.setAttribute('scope', 'col');
      thSt.textContent = t.thStatus;
      const thAct = document.createElement('th');
      thAct.setAttribute('scope', 'col');
      thAct.textContent = t.thAction;
      htr.append(thMod, thChg, thSt, thAct);
      thead.append(htr);

      const tbody = document.createElement('tbody');
      tbody.id = 'v1412StatusRows';
      for (const modId of MODULE_IDS) {
        const tr = document.createElement('tr');
        const mSt = modules.get(modId);
        const sumRow = summaries.find(x => x.id === modId);
        const effStatus = mSt?.loaded ? mSt.status : (sumRow?.status || mSt?.status || 'ready');
        const ovCnt = countModuleActive(modId);

        const tdName = document.createElement('td');
        tdName.textContent = moduleDisplayName(modId);

        const tdOv = document.createElement('td');
        const ovBadge = document.createElement('span');
        ovBadge.className = 'badge' + (ovCnt > 0 ? ' ok' : '');
        ovBadge.textContent = ovCnt > 0 ? t.overridesCount(ovCnt) : t.noOverrides;
        tdOv.append(ovBadge);

        const tdStat = document.createElement('td');
        const sBadge = document.createElement('span');
        const si = statusDisplay(effStatus);
        sBadge.className = si.cls;
        sBadge.textContent = si.text;
        tdStat.append(sBadge);

        const tdGo = document.createElement('td');
        if (modId === 'Game') {
          const here = document.createElement('span');
          here.className = 'muted';
          here.textContent = t.hereLabel;
          tdGo.append(here);
        } else {
          const target = CARD_BY_MODULE[modId];
          const btn = document.createElement('button');
          btn.type = 'button';
          btn.className = 'btn-sm';
          btn.setAttribute('data-v1412-jump', modId);
          btn.textContent = t.openCard;
          btn.onclick = () => {
            if (typeof openLeagueCard === 'function' && target) {
              openLeagueCard(target.cardId, target.innerTab);
            }
          };
          tdGo.append(btn);
        }

        tr.append(tdName, tdOv, tdStat, tdGo);
        tbody.append(tr);
      }
      tbl.append(thead, tbody);
      statusRegion.append(tbl);
      card.append(statusRegion);

      // 4) Game AI timing control (strictly aiTimingMode ONLY)
      const aiSection = document.createElement('div');
      setStyle(aiSection, { marginBottom: '12px' });

      const aiRow = document.createElement('div');
      aiRow.className = 'v14-tools';

      const aiLbl = document.createElement('label');
      aiLbl.id = 'v1412Ai';
      aiLbl.setAttribute('for', 'v1412AiSelect');
      aiLbl.textContent = t.ai;

      const aiSel = document.createElement('select');
      aiSel.id = 'v1412AiSelect';
      aiSel.className = 'input-sm';
      const curVal = gameSt.draft.aiTimingMode == null ? '' : String(gameSt.draft.aiTimingMode);
      for (const [val, txt] of [
        ['', t.aiInherit],
        ['base', t.aiBase],
        ['budgeted', t.aiBudgeted],
      ]) {
        const opt = document.createElement('option');
        opt.value = val;
        opt.textContent = txt;
        if (val === curVal) opt.selected = true;
        aiSel.append(opt);
      }
      aiSel.value = curVal;

      const resetWrap = document.createElement('span');
      const aiReset = document.createElement('button');
      aiReset.id = 'v1412AiReset';
      aiReset.type = 'button';
      aiReset.className = 'btn-sm';
      aiReset.setAttribute('aria-label', t.aiResetAria);
      aiReset.textContent = '↺';
      aiReset.hidden = curVal === '';
      resetWrap.append(aiReset);

      const compareBtn = document.createElement('button');
      compareBtn.id = 'v1412Compare';
      compareBtn.type = 'button';
      compareBtn.className = 'btn-sm';
      compareBtn.textContent = t.compare;

      aiRow.append(aiLbl, aiSel, resetWrap, compareBtn);

      if (gameSt.previousValues) {
        const prevBtn = document.createElement('button');
        prevBtn.id = 'v1412RestorePrev';
        prevBtn.type = 'button';
        prevBtn.className = 'btn-sm';
        prevBtn.textContent = t.restorePrev;
        prevBtn.onclick = () => {
          loadPreviousIntoDraft('Game');
          paint();
        };
        aiRow.append(prevBtn);
      }

      const aiHint = document.createElement('div');
      aiHint.className = 'muted';
      setStyle(aiHint, { marginTop: '6px' });
      aiHint.textContent = t.nextAreaNote;

      aiSection.append(aiRow, aiHint);
      card.append(aiSection);

      // 5) Inline Preview Diff box
      const diffBox = document.createElement('div');
      diffBox.id = 'v1412DiffBox';
      diffBox.className = 'v14-card';
      setStyle(diffBox, { marginBottom: '12px' });
      renderDiffBox(diffBox, 'Game', () => paint());
      card.append(diffBox);

      aiSel.onchange = () => {
        setDraftField('Game', 'aiTimingMode', aiSel.value === '' ? null : aiSel.value);
        aiReset.hidden = aiSel.value === '';
        renderDiffBox(diffBox, 'Game', () => paint());
      };
      aiReset.onclick = () => {
        aiSel.value = '';
        aiReset.hidden = true;
        resetDraftField('Game', 'aiTimingMode');
        renderDiffBox(diffBox, 'Game', () => paint());
      };
      compareBtn.onclick = async () => {
        compareBtn.disabled = true;
        await requestPreview('Game');
        compareBtn.disabled = false;
        if (!isValid()) return;
        renderDiffBox(diffBox, 'Game', () => paint());
      };

      // 6) Collapsible reload & audit details (closed by default)
      const details = document.createElement('details');
      details.id = 'v1412Details';
      const summary = document.createElement('summary');
      summary.id = 'v1412More';
      setStyle(summary, { cursor: 'pointer' });
      summary.textContent = t.more;

      const noteP = document.createElement('div');
      noteP.className = 'muted';
      setStyle(noteP, { marginTop: '8px', marginBottom: '8px' });
      noteP.textContent = t.pendingNote;

      const auditHeading = document.createElement('div');
      auditHeading.textContent = t.auditTitle;
      setStyle(auditHeading, { fontWeight: '600', marginBottom: '4px' });

      const auditList = document.createElement('ul');
      setStyle(auditList, { margin: '4px 0 0 18px' });
      if (!gameSt.audit.length) {
        const li = document.createElement('li');
        li.className = 'muted';
        li.textContent = t.auditEmpty;
        auditList.append(li);
      } else {
        for (const rec of gameSt.audit.slice(-8).reverse()) {
          const li = document.createElement('li');
          const when = rec.unixMs ? new Date(rec.unixMs).toLocaleTimeString() : '';
          const labels = (rec.keys || []).map(k => fieldLabel(rec.moduleId || 'Game', k)).join(', ');
          li.textContent = `${when} · ${rec.actor || 'admin'} · ${labels}`;
          auditList.append(li);
        }
      }

      details.append(summary, noteP, auditHeading, auditList);
      card.append(details);

      host.replaceChildren(card);
    };

    paint();
    const gameSt = modules.get('Game');
    const needSummaries = !summariesLoaded && !summariesLoading;
    const needGame = !gameSt.loaded && !gameSt.loading;
    if (needSummaries || needGame) {
      Promise.all([
        needSummaries ? loadSummaries() : Promise.resolve(true),
        needGame ? loadModule('Game', { keepDraft: true }) : Promise.resolve(true),
      ]).then(() => {
        if (isValid()) paint();
      });
    }
  }

  // Register unified bsSync domain 'v14.modules'
  const syncAdapter = {
    view: 'leagues',
    baseline: false,
    isLoaded: () => summariesLoaded || MODULE_IDS.some(id => modules.get(id).loaded),
    ensureLoaded: () => summariesLoaded ? Promise.resolve(true) : loadSummaries(),
    getDraft: () => {
      const out = {};
      for (const id of MODULE_IDS) out[id] = cloneMap(modules.get(id).draft);
      return out;
    },
    getSaved: () => {
      const out = {};
      for (const id of MODULE_IDS) out[id] = cloneMap(modules.get(id).saved);
      return out;
    },
    isModuleDirty: id => countModuleDirty(id) > 0,
    dirtyCount: () => totalDirtyCount(),
    isDirty: () => totalDirtyCount() > 0,
    countActive: moduleId => countModuleActive(moduleId),
    resetModuleDraftToBase,
    save: async (opts = {}) => {
      const activeId = getOpenModuleId();
      if (activeId && countModuleDirty(activeId) > 0) {
        return confirmAndApplyModule(activeId, opts);
      }
      const dirtyIds = MODULE_IDS.filter(id => countModuleDirty(id) > 0);
      if (dirtyIds.length === 0) return { ok: true };
      let allOk = true;
      for (const id of dirtyIds) {
        const res = await confirmAndApplyModule(id, opts);
        if (!res.ok) allOk = false;
      }
      return { ok: allOk };
    },
    discard: async () => {
      const activeId = getOpenModuleId();
      if (activeId && countModuleDirty(activeId) > 0) {
        discardModuleDraft(activeId);
      } else {
        for (const id of MODULE_IDS) discardModuleDraft(id);
      }
      notifySync('discarded');
      return true;
    },
  };

  if (typeof BS14 !== 'undefined' && typeof BS14.registerSyncDomain === 'function') {
    BS14.registerSyncDomain('modules', syncAdapter);
  } else if (typeof bsSync !== 'undefined' && typeof bsSync.register === 'function') {
    bsSync.register(DOMAIN, syncAdapter);
  }

  return {
    DOMAIN,
    ORIGIN,
    MODULE_IDS,
    mt,
    curLang,
    statusDisplay,
    moduleDisplayName,
    fieldLabel,
    formatDisplayValue,
    sameDraftValue,
    registerFieldLabels,
    registerValidator,
    getModuleState,
    countModuleDirty,
    countModuleActive,
    setDraftField,
    resetDraftField,
    resetModuleDraftToBase,
    loadPreviousIntoDraft,
    discardModuleDraft,
    loadSummaries,
    loadModule,
    requestPreview,
    confirmAndApplyModule,
    copyFlatJson,
    renderDiffBox,
    renderGlobalModulesTab,
  };
})();

if (typeof window !== 'undefined') window.v14Modules = v14Modules;
