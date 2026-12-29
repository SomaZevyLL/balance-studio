// Balance Studio V14-12 Module Overrides & shared v14.modules bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_MODULES_I18N = {
  ru: {
    btn: 'Переопределения модулей',
    title: 'Переопределения модулей',
    desc: 'Управление настройками модулей в пользовательском слое с предварительным сравнением и подтверждением записи.',
    main: 'Модуль',
    second: 'Изменения',
    more: 'Ожидается загрузка',
    ai: 'ИИ · обычный / с бюджетом',
    aiCardTitle: 'Игровое ядро · планировщик ИИ',
    statusCardTitle: 'Состояние модулей',
    refresh: 'Обновить',
    retry: 'Повторить',
    compare: 'Сравнить',
    confirmApply: 'Подтвердить и применить',
    restorePrev: 'Вернуть прошлые значения',
    copyJson: 'Копировать плоский JSON',
    copiedJson: 'Плоский JSON скопирован в буфер обмена.',
    copyFailed: 'Не удалось скопировать JSON.',
    statusReady: 'Готово',
    statusPending: 'Ожидается загрузка',
    statusExternal: 'Внешнее изменение',
    statusUnreadable: 'Недоступно',
    readOnlyBadge: 'Только чтение',
    readOnlyInfo: 'Режим только для чтения: вы можете сравнить черновик с текущими значениями и скопировать готовый плоский JSON для ручной установки.',
    externalWarn: 'Файл настроек модуля был изменён вне студии. Обновите данные перед новым сравнением.',
    pendingNote: 'Изменения записаны на диск и ожидают подтверждения перезагрузки модуля сервером. Если автослежение выключено, статус останется в ожидании до перезагрузки.',
    nextAreaNote: 'Режим планировщика ИИ действует для новых локаций после подтверждённой загрузки модуля. Соседние параметры модуля не читаются и не изменяются.',
    aiInherit: 'Наследовать (обычный)',
    aiBase: 'Обычный',
    aiBudgeted: 'С бюджетом (4 мс, 32 пути)',
    aiBaseBadge: 'База: Обычный',
    aiResetAria: 'Вернуть наследование режима ИИ',
    modGame: 'Игровое ядро · ИИ монстров',
    modSettlers: 'Кингсмарш',
    modWildwood: 'Дикий лес',
    modShrines: 'Святилища · эволюция',
    thStatus: 'Состояние',
    thTiming: 'Применение',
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
    diffTitle: 'Сравнение изменений перед применением',
    diffReadOnlyTitle: 'Сравнение изменений и плоский JSON (только чтение)',
    flatJsonLbl: 'Плоский JSON для ручного применения',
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
    appliesNow: 'При загрузке модуля',
    appliesNextArea: 'Для новых областей',
    appliesRestart: 'После перезагрузки / рестарта',
    tableRegion: 'Статусы модулей',
    diffRegion: 'Сравнение изменений',
  },
  en: {
    btn: 'Module overrides',
    title: 'Module overrides',
    desc: 'Manage user-layer overrides for core modules with preview comparison and confirmed writes.',
    main: 'Module',
    second: 'Changes',
    more: 'Reload pending',
    ai: 'AI · base / budgeted',
    aiCardTitle: 'Game core · Monster AI scheduler',
    statusCardTitle: 'Module statuses',
    refresh: 'Refresh',
    retry: 'Retry',
    compare: 'Compare',
    confirmApply: 'Confirm and apply',
    restorePrev: 'Load previous values',
    copyJson: 'Copy flat JSON',
    copiedJson: 'Flat JSON copied to clipboard.',
    copyFailed: 'Could not copy JSON.',
    statusReady: 'Ready',
    statusPending: 'Reload pending',
    statusExternal: 'External edit',
    statusUnreadable: 'Unavailable',
    readOnlyBadge: 'Read only',
    readOnlyInfo: 'Read-only mode: you can compare your draft against current values and copy a flat JSON snippet for manual deployment.',
    externalWarn: 'This module settings file was modified externally. Refresh before previewing again.',
    pendingNote: 'Changes were written to disk and are awaiting module reload confirmation from the server. When file watching is off, status stays pending until reload.',
    nextAreaNote: 'AI timing mode applies to newly created areas after confirmed reload. Adjacent module settings are neither disclosed nor altered.',
    aiInherit: 'Inherit (base)',
    aiBase: 'Base',
    aiBudgeted: 'Budgeted (4 ms, 32 paths)',
    aiBaseBadge: 'Base: Base',
    aiResetAria: 'Reset AI timing mode to inherit',
    modGame: 'Game core · Monster AI',
    modSettlers: 'Kingsmarch',
    modWildwood: 'Wildwood',
    modShrines: 'Shrines · evolution',
    thStatus: 'Status',
    thTiming: 'Takes effect',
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
    diffTitle: 'Change comparison before applying',
    diffReadOnlyTitle: 'Change comparison and flat JSON (read-only)',
    flatJsonLbl: 'Flat JSON for manual deployment',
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
    appliesNow: 'On module reload',
    appliesNextArea: 'On newly entered areas',
    appliesRestart: 'After module reload / restart',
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
      preview: null,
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
    if (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted) return studioSignal;
    return undefined;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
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
    if (status === 'pending') return { text: t.statusPending, cls: 'badge warn', tone: 'warn' };
    if (status === 'external') return { text: t.statusExternal, cls: 'badge warn', tone: 'warn' };
    if (status === 'unreadable') return { text: t.statusUnreadable, cls: 'badge danger', tone: 'danger' };
    return { text: t.statusReady, cls: 'badge ok', tone: 'ok' };
  }

  function timingDisplay(applies) {
    const t = mt();
    if (applies === 'restart') return { text: t.appliesRestart, cls: 'bsu-timing-tag is-restart' };
    if (applies === 'nextArea') return { text: t.appliesNextArea, cls: 'bsu-timing-tag is-next' };
    return { text: t.appliesNow, cls: 'bsu-timing-tag is-now' };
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

  function leave() {
    summaryReq.cancel();
    summariesLoading = false;
    for (const [id, tracker] of moduleReqs.entries()) {
      tracker.cancel();
      const st = modules.get(id);
      if (st) st.loading = false;
    }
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
        emitToast(mt().readOnlyInfo, 'info');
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
    const ti = timingDisplay(st.applies);

    const head = BSUI.el('div', 'bsu-inline-bar');
    const headLeft = BSUI.el('div', 'bsu-inline-group');
    const title = BSUI.el('strong', '', p.writable ? t.diffTitle : t.diffReadOnlyTitle);
    const timingPill = BSUI.el('span', ti.cls, ti.text);
    headLeft.append(title, timingPill);

    const actions = BSUI.el('div', 'bsu-inline-group');
    if (!p.writable) {
      const copyBtn = BSUI.el('button', 'btn-sm primary', t.copyJson);
      copyBtn.type = 'button';
      copyBtn.onclick = () => copyFlatJson(p.flatJson || '{}');
      actions.append(copyBtn);
    } else if (p.diff.length > 0 && p.token) {
      const applyBtn = BSUI.el('button', 'btn-sm primary', t.confirmApply);
      applyBtn.type = 'button';
      applyBtn.setAttribute('data-v14mod-confirm', moduleId);
      applyBtn.onclick = async () => {
        applyBtn.disabled = true;
        const res = await confirmAndApplyModule(moduleId);
        applyBtn.disabled = false;
        if (typeof onAfterApply === 'function') onAfterApply(res);
      };
      actions.append(applyBtn);
    }
    head.append(headLeft, actions);
    box.append(head);

    if (p.diff.length === 0) {
      const msg = BSUI.el('div', 'muted', t.noDiff);
      box.append(msg);
      return;
    }

    const region = BSUI.el('div', 'bsu-table-region');
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', t.diffRegion);
    region.setAttribute('tabindex', '0');

    const tbl = BSUI.el('table', 'bsu-table');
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
      const jsonWrap = BSUI.el('div', 'bsu-json-box');
      const jsonLbl = BSUI.el('small', 'bsu-field-meta', t.flatJsonLbl);
      const pre = BSUI.el('pre', 'bsu-json-pre', p.flatJson || '{}');
      jsonWrap.append(jsonLbl, pre);
      box.append(jsonWrap);
    }
  }

  function renderGlobalModulesTab(host, tokenCheck) {
    if (!host) return;
    const isValid = () => host.isConnected && (!tokenCheck || tokenCheck());

    const paint = () => {
      if (!isValid()) return;
      const t = mt();
      const gameSt = modules.get('Game');

      const sheet = BSUI.el('div', 'bsu-sheet');
      sheet.id = 'v1412';
      sheet.setAttribute('aria-labelledby', 'v1412Title');

      const refreshBtn = BSUI.el('button', 'btn-sm', t.refresh);
      refreshBtn.id = 'v1412Refresh';
      refreshBtn.type = 'button';
      refreshBtn.onclick = async () => {
        await Promise.all([loadSummaries(), loadModule('Game', { keepDraft: true })]);
        paint();
      };

      const badges = !gameSt.writable ? [{ id: 'v1412ReadOnlyBadge', className: 'bsu-scope-badge' }] : [];
      const hdr = BSUI.createEditorHeader({
        prefix: 'v1412',
        titleId: 'v1412Title',
        statusId: 'v1412Status',
        showEnable: false,
        showSaveActions: false,
        badges,
        extraActions: [refreshBtn],
      });
      hdr.localize({ title: t.title, desc: t.desc });
      const stInfo = statusDisplay(gameSt.status);
      hdr.setStatus(stInfo.text, stInfo.tone);
      if (!gameSt.writable && hdr.scopeBadges[0]) hdr.scopeBadges[0].textContent = t.readOnlyBadge;
      sheet.append(hdr.el);

      if (summariesError || gameSt.error) {
        const errN = BSUI.createNotice({
          id: 'v1412LoadErr',
          tone: 'danger',
          role: 'alert',
          retryId: 'v1412Retry',
          onAction: async () => {
            await Promise.all([loadSummaries(), loadModule('Game', { keepDraft: true })]);
            paint();
          },
        });
        errN.set(gameSt.errorMessage || t.errLoad, true);
        if (errN.actionBtn) errN.actionBtn.textContent = t.retry;
        sheet.append(errN.el);
      }

      if (gameSt.external) {
        const ext = BSUI.createNotice({ tone: 'warn', role: 'status' });
        ext.set(t.externalWarn, true);
        sheet.append(ext.el);
      }

      if (!gameSt.writable) {
        const ro = BSUI.createNotice({ tone: 'info', role: 'status' });
        ro.set(t.readOnlyInfo, true);
        sheet.append(ro.el);
      }

      // Status overview card
      const statusCard = BSUI.createGroupCard({ id: 'v1412StatusCard', fullWidth: true });
      statusCard.setHeader(t.statusCardTitle);

      const statusRegion = BSUI.el('div', 'bsu-table-region');
      statusRegion.setAttribute('role', 'region');
      statusRegion.setAttribute('aria-label', t.tableRegion);
      statusRegion.setAttribute('tabindex', '0');

      const tbl = BSUI.el('table', 'bsu-table');
      const thead = document.createElement('thead');
      const htr = document.createElement('tr');
      const thMod = document.createElement('th'); thMod.id = 'v1412Main'; thMod.scope = 'col'; thMod.textContent = t.main;
      const thChg = document.createElement('th'); thChg.id = 'v1412Second'; thChg.scope = 'col'; thChg.textContent = t.second;
      const thSt = document.createElement('th'); thSt.scope = 'col'; thSt.textContent = t.thStatus;
      const thTm = document.createElement('th'); thTm.scope = 'col'; thTm.textContent = t.thTiming;
      const thAct = document.createElement('th'); thAct.scope = 'col'; thAct.textContent = t.thAction;
      htr.append(thMod, thChg, thSt, thTm, thAct);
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
        const ovBadge = BSUI.el('span', 'badge' + (ovCnt > 0 ? ' ok' : ''), ovCnt > 0 ? t.overridesCount(ovCnt) : t.noOverrides);
        tdOv.append(ovBadge);

        const tdStat = document.createElement('td');
        const si = statusDisplay(effStatus);
        tdStat.append(BSUI.el('span', si.cls, si.text));

        const tdTm = document.createElement('td');
        const ti = timingDisplay(mSt?.applies);
        tdTm.append(BSUI.el('span', ti.cls, ti.text));

        const tdGo = document.createElement('td');
        if (modId === 'Game') {
          tdGo.append(BSUI.el('span', 'muted', t.hereLabel));
        } else {
          const target = CARD_BY_MODULE[modId];
          const btn = BSUI.el('button', 'btn-sm', t.openCard);
          btn.type = 'button';
          btn.setAttribute('data-v1412-jump', modId);
          btn.onclick = () => {
            if (typeof openLeagueCard === 'function' && target) {
              openLeagueCard(target.cardId, target.innerTab);
            }
          };
          tdGo.append(btn);
        }

        tr.append(tdName, tdOv, tdStat, tdTm, tdGo);
        tbody.append(tr);
      }
      tbl.append(thead, tbody);
      statusRegion.append(tbl);
      statusCard.body.append(statusRegion);
      sheet.append(statusCard.el);

      // Game AI timing card
      const aiCard = BSUI.createGroupCard({ id: 'v1412AiCard', fullWidth: true });
      aiCard.setHeader(t.aiCardTitle, t.nextAreaNote);
      aiCard.setEditCount(countModuleActive('Game'));

      const aiRow = BSUI.el('div', 'bsu-param-row');
      const curVal = gameSt.draft.aiTimingMode == null ? '' : String(gameSt.draft.aiTimingMode);
      if (curVal !== '') aiRow.classList.add('is-modified');

      const aiTop = BSUI.el('div', 'bsu-param-top');
      const aiNames = BSUI.el('div', 'bsu-param-name-group');
      const aiLbl = BSUI.el('label', 'bsu-param-lbl', t.ai);
      aiLbl.id = 'v1412Ai';
      aiLbl.setAttribute('for', 'v1412AiSelect');
      const basePill = BSUI.el('span', 'bsu-base-pill', t.aiBaseBadge);
      const gameTi = timingDisplay(gameSt.applies);
      const timingPill = BSUI.el('span', gameTi.cls, gameTi.text);
      aiNames.append(aiLbl, basePill, timingPill);
      aiTop.append(aiNames);

      const aiCtrl = BSUI.el('div', 'bsu-inline-bar');
      const aiCtrlLeft = BSUI.el('div', 'bsu-inline-group');
      const aiSel = document.createElement('select');
      aiSel.id = 'v1412AiSelect';
      aiSel.className = 'input-sm';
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

      const aiReset = BSUI.el('button', 'bsu-reset-btn' + (curVal !== '' ? ' is-active' : ''), '↺');
      aiReset.id = 'v1412AiReset';
      aiReset.type = 'button';
      aiReset.setAttribute('aria-label', t.aiResetAria);
      aiReset.title = t.aiResetAria;
      aiReset.disabled = curVal === '';
      aiCtrlLeft.append(aiSel, aiReset);

      const aiCtrlRight = BSUI.el('div', 'bsu-inline-group');
      const compareBtn = BSUI.el('button', 'btn-sm primary', t.compare);
      compareBtn.id = 'v1412Compare';
      compareBtn.type = 'button';
      aiCtrlRight.append(compareBtn);

      if (gameSt.previousValues) {
        const prevBtn = BSUI.el('button', 'btn-sm', t.restorePrev);
        prevBtn.id = 'v1412RestorePrev';
        prevBtn.type = 'button';
        prevBtn.onclick = () => {
          loadPreviousIntoDraft('Game');
          paint();
        };
        aiCtrlRight.append(prevBtn);
      }

      aiCtrl.append(aiCtrlLeft, aiCtrlRight);
      aiRow.append(aiTop, aiCtrl);
      aiCard.body.append(aiRow);
      sheet.append(aiCard.el);

      // Diff comparison / flat JSON box
      const diffBox = BSUI.el('div', 'bsu-table-card');
      diffBox.id = 'v1412DiffBox';
      renderDiffBox(diffBox, 'Game', () => paint());
      sheet.append(diffBox);

      aiSel.onchange = () => {
        setDraftField('Game', 'aiTimingMode', aiSel.value === '' ? null : aiSel.value);
        aiReset.disabled = aiSel.value === '';
        aiReset.classList.toggle('is-active', aiSel.value !== '');
        aiRow.classList.toggle('is-modified', aiSel.value !== '');
        aiCard.setEditCount(countModuleActive('Game'));
        renderDiffBox(diffBox, 'Game', () => paint());
      };
      aiReset.onclick = () => {
        aiSel.value = '';
        aiReset.disabled = true;
        aiReset.classList.remove('is-active');
        aiRow.classList.remove('is-modified');
        resetDraftField('Game', 'aiTimingMode');
        aiCard.setEditCount(countModuleActive('Game'));
        renderDiffBox(diffBox, 'Game', () => paint());
      };
      compareBtn.onclick = async () => {
        compareBtn.disabled = true;
        await requestPreview('Game');
        compareBtn.disabled = false;
        if (!isValid()) return;
        renderDiffBox(diffBox, 'Game', () => paint());
      };

      // Collapsible reload & audit details
      const auditWrap = BSUI.el('div', 'bsu-table-card');
      const details = BSUI.el('details', 'bsu-table-details');
      details.id = 'v1412Details';
      const summary = document.createElement('summary');
      summary.id = 'v1412More';
      summary.textContent = t.more;

      const noteP = BSUI.el('p', 'bsu-group-desc', t.pendingNote);
      const auditHeading = BSUI.el('div', 'bsu-subsec-title', t.auditTitle);
      const auditList = document.createElement('ul');
      if (!gameSt.audit.length) {
        const li = BSUI.el('li', 'muted', t.auditEmpty);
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
      auditWrap.append(details);
      sheet.append(auditWrap);

      host.replaceChildren(sheet);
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
    timingDisplay,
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
    leave,
  };
})();

if (typeof window !== 'undefined') window.v14Modules = v14Modules;
