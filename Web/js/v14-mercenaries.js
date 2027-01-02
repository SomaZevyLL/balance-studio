// Balance Studio V14-39 Mercenaries of Trarthus Hub tab & v14.mercenaries bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_MERC_I18N = {
  ru: {
    btn: 'Наёмники Трартуса',
    title: 'Наёмники Трартуса',
    desc: 'Шанс встречи, ставка и возврат золота в паре, глобальные правила спутника и счётчики исходов.',
    main: 'Встречи, ставка и возврат',
    mainDesc: 'Шанс появления наёмников и экономика дуэли в золоте.',
    second: 'Глобальный спутник и слоты',
    secondDesc: 'Правило постоянного спутника действует на весь сервер независимо от лиги.',
    more: 'Ставка и возврат золота',
    countersCard: 'Счётчики исходов сессии',
    countersDesc: 'Накопительные показатели с момента загрузки сервера (только просмотр).',
    on: 'Включить',
    retry: 'Повторить',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    serverWide: 'Весь сервер',
    chanceModeLbl: 'Режим шанса встречи',
    chanceValLbl: 'Шанс встречи, %',
    chanceModeDefault: 'По умолчанию (наследование)',
    chanceModeCustom: 'Задать процент (0–100%)',
    chanceNullHint: '«По умолчанию» сохраняет исходный шанс игры, а 0% полностью отключает встречи.',
    gateLabel: 'Допустимое превышение уровня области в актах',
    gateHint: 'Пустое поле — обычный порог +10. При 0 уровень персонажа не должен превышать уровень области. 100 снимает ограничение. На карты не влияет.',
    nobleLbl: 'Снять штраф Noble Blood',
    exile: 'Дуэль изгнания',
    exileTerm: 'Естественных встреч (1–30)',
    exileHelp: 'До трёх масок. Повтор обновляет срок. При пустой выборке ядро возвращает полный набор.',
    exileOn: 'Вызов через /bs_merc exile [replace 0–6], затем /bs_merc confirm. Список по /bs_merc status.',
    exilePaused: 'Пауза. Маски и оставшийся срок сохраняются.',
    exileConflict: 'Пауза из-за внешнего mercenaries326.',
    exileMissing: 'Пауза. Модуль Mercenary недоступен.',
    nobleHint: 'Обнуляет только отрицательный бонус к урону постоянного наёмника и его приспешников. Положительные значения сохраняются.',
    permLbl: 'Разрешить постоянного спутника',
    scopeNote: 'Правило постоянного спутника общее для всего сервера во всех совместимых лигах.',
    slotsTitle: 'Уникальные предметы в слотах (наблюдённые за сессию)',
    slotsEmpty: 'Пока ни один слот экипировки не наблюдался в этой сессии.',
    sinceLoad: 'С загрузки сервера',
    cntEncounters: 'Встреч',
    cntWins: 'Побед',
    cntLosses: 'Поражений',
    wagerLbl: 'Ставка золота',
    refundLbl: 'Возврат при поражении',
    neutralHint: 'База: 100% = исходная цена и возврат',
    loading: 'Загрузка настроек наёмников…',
    errLoad: 'Не удалось загрузить настройки наёмников.',
    errSave: 'Не удалось сохранить настройки наёмников.',
    errConflict: 'Конфликт версии или формул. Обновите вкладку и повторите.',
    errChance: 'Введите целое число от 0 до 100.',
    errWager: 'Введите целое число от 50 до 150.',
    errRefund: 'Введите целое число от 50 до 100.',
    savedToast: 'Настройки наёмников сохранены.',
    liveTitle: 'Живой итог правил',
    liveBaseNote: 'Спутник — весь сервер · ставка и возврат — лига',
    colChance: 'Шанс встречи',
    colWager: 'Ставка / возврат',
    colComp: 'Спутник и слоты',
    previewOff: 'Выключено',
    previewChanceNull: 'По умолчанию',
    previewChanceVal: p => `${p}%`,
    previewPermOn: 'Постоянный (сервер)',
    previewPermOff: 'Стандартный',
    previewSlotsSub: n => `Уникальных слотов: ${n}`,
    resetAria: v => `Вернуть ${v}`,
  },
  en: {
    btn: 'Mercenaries of Trarthus',
    title: 'Mercenaries of Trarthus',
    desc: 'Encounter chance paired with wager and refund, global companion settings, and session outcome counters.',
    main: 'Encounters, wager and refund',
    mainDesc: 'Mercenary encounter rate and paired gold duel economics.',
    second: 'Global companion and slots',
    secondDesc: 'The permanent companion rule applies server-wide across eligible leagues.',
    more: 'Gold wager and refund',
    countersCard: 'Session outcome counters',
    countersDesc: 'Cumulative counts since server load (read-only).',
    on: 'Enable',
    retry: 'Retry',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    serverWide: 'Server-wide',
    chanceModeLbl: 'Encounter chance mode',
    chanceValLbl: 'Encounter chance, %',
    chanceModeDefault: 'Default (inherit)',
    chanceModeCustom: 'Custom percent (0–100%)',
    chanceNullHint: 'Default preserves the native spawn chance, while 0% disables encounters completely.',
    gateLabel: 'Allowed levels above the area in campaign acts',
    gateHint: 'Leave blank for the default +10. At 0, the character must be at or below the area level. 100 removes the limit. Maps are unaffected.',
    nobleLbl: 'Remove the Noble Blood penalty',
    exile: 'Exile duel',
    exileTerm: 'Natural encounters (1–30)',
    exileHelp: 'Up to three masks. Repeating one renews its term. An empty pool restores the full selection.',
    exileOn: 'Use /bs_merc exile [replace 0–6], then /bs_merc confirm. Check /bs_merc status for the list.',
    exilePaused: 'Paused. Saved masks and remaining encounters are preserved.',
    exileConflict: 'Paused while the external mercenaries326 mod is loaded.',
    exileMissing: 'Paused. Mercenary module unavailable.',
    nobleHint: 'Clears only a negative damage modifier for the permanent mercenary and their minions. Positive values stay intact.',
    permLbl: 'Allow permanent companion',
    scopeNote: 'The permanent companion rule applies server-wide across all eligible leagues.',
    slotsTitle: 'Unique item slots (observed this session)',
    slotsEmpty: 'No companion equipment slots have been observed in this session yet.',
    sinceLoad: 'Since server load',
    cntEncounters: 'Encounters',
    cntWins: 'Wins',
    cntLosses: 'Losses',
    wagerLbl: 'Gold wager',
    refundLbl: 'Loss refund',
    neutralHint: 'Base: 100% = original cost and refund',
    loading: 'Loading mercenary settings…',
    errLoad: 'Could not load mercenary settings.',
    errSave: 'Could not save mercenary settings.',
    errConflict: 'Version or formula conflict. Refresh and retry.',
    errChance: 'Enter a whole number from 0 to 100.',
    errWager: 'Enter a whole number from 50 to 150.',
    errRefund: 'Enter a whole number from 50 to 100.',
    savedToast: 'Mercenary settings saved.',
    liveTitle: 'Live rules summary',
    liveBaseNote: 'Companion = server-wide · wager/refund = league',
    colChance: 'Encounter chance',
    colWager: 'Wager / refund',
    colComp: 'Companion and slots',
    previewOff: 'Disabled',
    previewChanceNull: 'Default',
    previewChanceVal: p => `${p}%`,
    previewPermOn: 'Permanent (server)',
    previewPermOff: 'Standard',
    previewSlotsSub: n => `Unique slots: ${n}`,
    resetAria: v => `Reset to ${v}`,
  }
};

const v14Mercenaries = (() => {
  const DOMAIN = 'v14.mercenaries';
  const ORIGIN = 'v14-mercenaries';
  const API_URL = '/api/v14/mercenaries';
  const WAGER_ID = 'mercenary_wager_gold_cost';
  const REFUND_ID = 'mercenary_wager_refund_gold';

  const req = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let loading = false;
  let loadError = false;
  let saving = false;
  let version = 0;
  let meta = { slots: [], encounters: 0, wins: 0, losses: 0, companionScope: 'global' };
  let saved = makeDefault();
  let draft = makeDefault();
  let chanceCustom = false;
  let rawChance = '100';
  let rawWager = '100';
  let rawRefund = '100';
  let activeHost = null;
  let activeTokenCheck = null;
  let headerRef = null;
  let liveRef = null;

  function makeDefault() {
    return { enabled: false, chance: null, campaignLevelGate: null, permanent: false, removeNobleBloodPenalty: false, exileDuel: false, exileDuration: 10, uniqueRows: [], values: {} };
  }

  function cloneCfg(c) {
    const vals = {};
    if (c?.values && typeof c.values === 'object') {
      for (const [k, v] of Object.entries(c.values)) {
        if ((k === WAGER_ID || k === REFUND_ID) && typeof v === 'number' && v !== 100) vals[k] = v;
      }
    }
    return {
      enabled: Boolean(c?.enabled),
      chance: c?.chance === null || c?.chance === undefined ? null : Number(c.chance),
      campaignLevelGate: c?.campaignLevelGate ?? null,
      permanent: Boolean(c?.permanent),
      removeNobleBloodPenalty: Boolean(c?.removeNobleBloodPenalty),
      exileDuel: Boolean(c?.exileDuel),
      exileDuration: Number(c?.exileDuration ?? 10),
      uniqueRows: Array.isArray(c?.uniqueRows) ? [...c.uniqueRows].map(Number).sort((a, b) => a - b) : [],
      values: vals,
    };
  }

  function syncRaw() {
    chanceCustom = draft.chance !== null;
    rawChance = draft.chance !== null ? String(draft.chance) : '100';
    rawWager = String(draft.values[WAGER_ID] ?? 100);
    rawRefund = String(draft.values[REFUND_ID] ?? 100);
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  const tt = () => V14_MERC_I18N[curLang()] || V14_MERC_I18N.ru;
  const getActiveSignal = () => (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted ? studioSignal : undefined);
  const emitToast = (msg, tone) => {
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  };

  function validate() {
    const t = tt();
    const errors = {};
    if (!Number.isInteger(draft.exileDuration) || draft.exileDuration < 1 || draft.exileDuration > 30)
      errors.exileDuration = t.exileTerm;
    let chance = null;
    if (chanceCustom) {
      const s = rawChance.trim();
      if (!/^\d+$/.test(s) || Number(s) < 0 || Number(s) > 100) errors.chance = t.errChance;
      else chance = Number(s);
    }
    const gate = draft.campaignLevelGate;
    if (gate !== null && (!Number.isInteger(gate) || gate < 0 || gate > 100)) errors.gate = t.errChance;
    const ws = rawWager.trim();
    const wOk = /^\d+$/.test(ws) && Number(ws) >= 50 && Number(ws) <= 150;
    if (!wOk) errors.wager = t.errWager;

    const ds = rawRefund.trim();
    const dOk = /^\d+$/.test(ds) && Number(ds) >= 50 && Number(ds) <= 100;
    if (!dOk) errors.refund = t.errRefund;

    const values = {};
    if (wOk && Number(ws) !== 100) values[WAGER_ID] = Number(ws);
    if (dOk && Number(ds) !== 100) values[REFUND_ID] = Number(ds);

    return {
      ok: Object.keys(errors).length === 0,
      errors,
      payload: {
        enabled: Boolean(draft.enabled),
        chance,
        campaignLevelGate: gate,
        permanent: Boolean(draft.permanent),
        removeNobleBloodPenalty: Boolean(draft.removeNobleBloodPenalty),
        exileDuel: draft.exileDuel,
        exileDuration: draft.exileDuration,
        uniqueRows: [...draft.uniqueRows].sort((a, b) => a - b),
        values,
      },
    };
  }

  function computeDirtyCount() {
    if (!loaded) return 0;
    let d = 0;
    if (Boolean(saved.enabled) !== Boolean(draft.enabled)) d++;
    const wantChance = chanceCustom ? rawChance.trim() : 'null';
    const savedChance = saved.chance === null ? 'null' : String(saved.chance);
    if (wantChance !== savedChance) d++;
    if (draft.campaignLevelGate !== saved.campaignLevelGate) d++;
    if (Boolean(saved.permanent) !== Boolean(draft.permanent)) d++;
    if (saved.removeNobleBloodPenalty !== draft.removeNobleBloodPenalty) d++;
    if (saved.exileDuel !== draft.exileDuel) d++;
    if (saved.exileDuration !== draft.exileDuration) d++;
    if (JSON.stringify(saved.uniqueRows) !== JSON.stringify([...draft.uniqueRows].sort((a, b) => a - b))) d++;
    if (String(saved.values[WAGER_ID] ?? 100) !== rawWager.trim()) d++;
    if (String(saved.values[REFUND_ID] ?? 100) !== rawRefund.trim()) d++;
    return d;
  }

  function duelEdits() {
    return Number(chanceCustom) + Number((draft.campaignLevelGate ?? 10) !== 10)
      + Number((Number(rawWager) || 100) !== 100) + Number((Number(rawRefund) || 100) !== 100);
  }

  function computeActiveCount() {
    if (!loaded || !draft.enabled) return 0;
    let c = duelEdits();
    if (draft.permanent) c++;
    if (draft.removeNobleBloodPenalty) c++;
    if (draft.exileDuel) c++;
    if (draft.uniqueRows.length > 0) c++;
    return c;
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
      saved = cloneCfg(res.data.config);
      if (!loaded || computeDirtyCount() === 0 || force) {
        draft = cloneCfg(res.data.config);
        syncRaw();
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
    const chk = validate();
    if (!chk.ok) {
      if (activeHost && activeHost.isConnected) paint(activeHost);
      const firstErr = Object.values(chk.errors)[0] || tt().errSave;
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
        body: JSON.stringify({ version, config: chk.payload }),
      });
      saving = false;
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const msg = res?.status === 409 ? tt().errConflict : (res?.data?.error || tt().errSave);
        if (res?.status === 409 && typeof res?.data?.version === 'number') version = res.data.version;
        if (!opts.silentToast) emitToast(msg, 'err');
        if (activeHost && activeHost.isConnected) paint(activeHost);
        return { ok: false, error: msg };
      }
      version = Number(res.data.version) || version;
      if (res.data.meta) meta = res.data.meta;
      saved = cloneCfg(res.data.config);
      draft = cloneCfg(res.data.config);
      syncRaw();
      notify('saved');
      if (!opts.silentToast) emitToast(tt().savedToast, 'ok');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: true };
    } catch {
      saving = false;
      const msg = tt().errSave;
      if (!opts.silentToast) emitToast(msg, 'err');
      if (activeHost && activeHost.isConnected) paint(activeHost);
      return { ok: false, error: msg };
    }
  }

  async function discard() {
    if (!loaded) return true;
    draft = cloneCfg(saved);
    syncRaw();
    notify('discarded');
    if (activeHost && activeHost.isConnected) paint(activeHost);
    return true;
  }

  function resetDraftToDefault() {
    draft = makeDefault();
    syncRaw();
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
  }

  function updateSummary() {
    const t = tt();
    const chk = validate();
    const activeCnt = computeActiveCount();
    const status = activeHost?.querySelector('[data-exile-status]');
    if (status) status.textContent = !draft.enabled || !draft.exileDuel ? t.exilePaused :
      meta.exileConflict ? t.exileConflict : !meta.exileApi ? t.exileMissing : t.exileOn;
    if (headerRef) {
      if (!draft.enabled) headerRef.setStatus(t.statusOff, '');
      else if (activeCnt === 0) headerRef.setStatus(t.statusIdle, 'warn');
      else headerRef.setStatus(t.statusOn, 'ok');
      headerRef.setDirtyState({ dirty: computeDirtyCount() > 0, valid: chk.ok, saving });
    }
    if (!liveRef) return;
    if (!draft.enabled) {
      liveRef.setMetric('chance', t.previewOff, { tone: '' });
      liveRef.setMetric('wager', '100% / 100%', { tone: '' });
      liveRef.setMetric('comp', t.previewPermOff, { tone: '', sub: t.previewSlotsSub(0) });
      return;
    }
    liveRef.setMetric('chance', chanceCustom ? t.previewChanceVal(chk.payload.chance ?? 0) : t.previewChanceNull, {
      tone: chanceCustom ? 'accent' : '',
    });
    const wv = rawWager.trim() || '100';
    const rv = rawRefund.trim() || '100';
    liveRef.setMetric('wager', `${wv}% / ${rv}%`, {
      tone: (wv !== '100' || rv !== '100') ? 'accent' : '',
    });
    liveRef.setMetric('comp', draft.permanent ? t.previewPermOn : t.previewPermOff, {
      tone: draft.permanent ? 'ok' : '',
      sub: t.previewSlotsSub(draft.uniqueRows.length),
    });
  }

  function paint(host) {
    if (!host) return;
    const t = tt();
    host.replaceChildren();

    const sheet = BSUI.el('div', 'bsu-sheet');
    sheet.id = 'v1439';
    sheet.setAttribute('aria-labelledby', 'v1439Title');

    headerRef = BSUI.createEditorHeader({
      prefix: 'v1439',
      titleId: 'v1439Title',
      statusId: 'v1439Status',
      onId: 'v1439On',
      showSaveActions: false,
      onToggle: checked => {
        draft.enabled = checked;
        updateSummary();
        notify('draft');
      },
    });
    headerRef.localize({ title: t.title, desc: t.desc, enable: t.on });
    if (headerRef.onInput) {
      headerRef.onInput.checked = Boolean(draft.enabled);
      headerRef.onInput.disabled = saving;
    }
    sheet.append(headerRef.el);

    if (!loaded && loading) {
      const n = BSUI.createNotice({ tone: 'info' });
      n.set(t.loading, true);
      sheet.append(n.el);
      host.append(sheet);
      updateSummary();
      return;
    }

    if (loadError) {
      const n = BSUI.createNotice({
        tone: 'danger',
        role: 'alert',
        retryId: 'v1439Retry',
        onAction: () => ensureLoaded(true),
      });
      n.set(t.errLoad, true);
      if (n.actionBtn) n.actionBtn.textContent = t.retry;
      sheet.append(n.el);
      host.append(sheet);
      updateSummary();
      return;
    }

    const chk = validate();

    liveRef = BSUI.createLiveSummary({
      id: 'v1439PreviewBox',
      cols: 3,
      items: [
        { key: 'chance' },
        { key: 'wager' },
        { key: 'comp' },
      ],
    });
    liveRef.localize({
      title: t.liveTitle,
      baseNote: t.liveBaseNote,
      labels: {
        chance: t.colChance,
        wager: t.colWager,
        comp: t.colComp,
      },
    });
    sheet.append(liveRef.el);

    const grid = BSUI.createGroupGrid();

    // Card 1: Encounter chance + paired Wager & Refund
    const duelCard = BSUI.createGroupCard({ id: 'v1439DuelCard', titleId: 'v1439Main' });
    duelCard.setHeader(t.main, t.mainDesc);
    duelCard.setEditCount(duelEdits());

    const chGrid = BSUI.el('div', 'bsu-form-grid cols-2');
    const chModeField = BSUI.el('div', 'bsu-field');
    const chModeLbl = document.createElement('label'); chModeLbl.setAttribute('for', 'v1439ChanceMode'); chModeLbl.textContent = t.chanceModeLbl;
    const chModeSel = document.createElement('select'); chModeSel.id = 'v1439ChanceMode'; chModeSel.disabled = saving;
    const optDef = document.createElement('option'); optDef.value = 'default'; optDef.textContent = t.chanceModeDefault;
    const optCus = document.createElement('option'); optCus.value = 'custom'; optCus.textContent = t.chanceModeCustom;
    chModeSel.append(optDef, optCus);
    chModeSel.value = chanceCustom ? 'custom' : 'default';
    chModeSel.onchange = () => {
      chanceCustom = chModeSel.value === 'custom';
      draft.chance = chanceCustom ? (Number(rawChance) >= 0 && Number(rawChance) <= 100 ? Number(rawChance) : 100) : null;
      notify('draft');
      paint(host);
    };
    chModeField.append(chModeLbl, chModeSel);

    const chValField = BSUI.el('div', 'bsu-field');
    chValField.hidden = !chanceCustom;
    const chValLbl = document.createElement('label'); chValLbl.setAttribute('for', 'v1439ChanceVal'); chValLbl.textContent = t.chanceValLbl;
    const chIn = document.createElement('input');
    chIn.type = 'number'; chIn.id = 'v1439ChanceVal'; chIn.min = '0'; chIn.max = '100'; chIn.step = '1';
    chIn.value = rawChance; chIn.disabled = saving;
    chIn.setAttribute('aria-invalid', String(Boolean(chk.errors.chance)));
    const chErr = BSUI.el('small', 'bsu-param-err', chk.errors.chance || '');
    chErr.setAttribute('role', 'alert'); chErr.hidden = !chk.errors.chance;
    chIn.oninput = () => {
      rawChance = String(chIn.value);
      const v = validate();
      if (!v.errors.chance) draft.chance = v.payload.chance;
      chErr.hidden = !v.errors.chance; chErr.textContent = v.errors.chance || '';
      chIn.setAttribute('aria-invalid', String(Boolean(v.errors.chance)));
      updateSummary();
      notify('draft');
    };
    chValField.append(chValLbl, chIn, chErr);
    chGrid.append(chModeField, chValField);

    const chNote = BSUI.el('small', 'bsu-field-meta', t.chanceNullHint);

    const gateField = BSUI.el('div', 'bsu-field');
    const gateLabel = BSUI.el('label', '', t.gateLabel);
    const gate = Object.assign(BSUI.el('input'), {
      id: 'v1439LevelGate', type: 'number', min: '0', max: '100', step: '1',
      placeholder: '+10', value: String(draft.campaignLevelGate ?? ''), disabled: saving
    });
    gateLabel.htmlFor = gate.id;
    const gateHint = BSUI.el('small', 'bsu-field-meta', t.gateHint);
    gateHint.id = 'v1439GateHint';
    gate.setAttribute('aria-describedby', gateHint.id);
    const gateError = BSUI.el('small', 'bsu-param-err', chk.errors.gate || '');
    gateError.setAttribute('role', 'alert');
    gateError.hidden = !chk.errors.gate;
    gate.setAttribute('aria-invalid', String(!!chk.errors.gate));
    gate.oninput = () => {
      draft.campaignLevelGate = gate.value === '' && !gate.validity.badInput ? null : gate.valueAsNumber;
      const error = validate().errors.gate;
      gateError.hidden = !error;
      gateError.textContent = error || '';
      gate.setAttribute('aria-invalid', String(!!error));
      duelCard.setEditCount(duelEdits());
      updateSummary();
      notify('draft');
    };
    gateField.append(gateLabel, gate, gateHint, gateError);

    // Paired wager & refund block (always visible, paired together)
    const wagerHead = BSUI.el('div', 'bsu-subsec-title', t.more);
    wagerHead.id = 'v1439More';

    const wagerRow = BSUI.createParamRow({
      inputId: 'v1439WagerVal',
      baseValue: 100,
      min: 50,
      max: 150,
      step: 1,
      unit: '%',
      onChange: rawStr => {
        rawWager = rawStr === '' ? '100' : String(rawStr);
        const v = validate();
        wagerRow.sync(rawWager === '100' ? '' : rawWager, v.errors.wager || '', saving);
        duelCard.setEditCount(duelEdits());
        updateSummary();
        notify('draft');
      },
    });
    wagerRow.localize({ label: t.wagerLbl, rangeText: '50–150%', resetAria: t.resetAria('100%') });
    wagerRow.sync(rawWager === '100' ? '' : rawWager, chk.errors.wager || '', saving);

    const refundRow = BSUI.createParamRow({
      inputId: 'v1439RefundVal',
      baseValue: 100,
      min: 50,
      max: 100,
      step: 1,
      unit: '%',
      onChange: rawStr => {
        rawRefund = rawStr === '' ? '100' : String(rawStr);
        const v = validate();
        refundRow.sync(rawRefund === '100' ? '' : rawRefund, v.errors.refund || '', saving);
        duelCard.setEditCount(duelEdits());
        updateSummary();
        notify('draft');
      },
    });
    refundRow.localize({ label: t.refundLbl, rangeText: '50–100%', hint: t.neutralHint, resetAria: t.resetAria('100%') });
    refundRow.sync(rawRefund === '100' ? '' : rawRefund, chk.errors.refund || '', saving);

    duelCard.body.append(chGrid, chNote, gateField, wagerHead, wagerRow.el, refundRow.el);

    // Card 2: Global companion & observed equipment slots
    const compCard = BSUI.createGroupCard({ id: 'v1439CompCard', titleId: 'v1439Second', scopeBadgeId: 'v1439CompScope' });
    const updateCompanionCount = () => compCard.setEditCount(Number(draft.permanent)
      + Number(draft.removeNobleBloodPenalty) + Number(draft.uniqueRows.length > 0));
    compCard.setHeader(t.second, t.secondDesc, t.serverWide);
    updateCompanionCount();

    const permPill = BSUI.el('label', 'bsu-toggle-pill');
    const permCb = document.createElement('input');
    permCb.type = 'checkbox'; permCb.id = 'v1439Perm'; permCb.className = 'bs-toggle';
    permCb.checked = Boolean(draft.permanent); permCb.disabled = saving;
    permCb.onchange = () => {
      draft.permanent = permCb.checked;
      updateCompanionCount();
      updateSummary();
      notify('draft');
    };
    permPill.append(permCb, BSUI.el('span', 'bsu-toggle-lbl', t.permLbl));

    const noblePill = BSUI.el('label', 'bsu-toggle-pill');
    const noble = document.createElement('input');
    noble.type = 'checkbox';
    noble.className = 'bs-toggle';
    noble.id = 'v1439Noble';
    noble.checked = draft.removeNobleBloodPenalty;
    noble.disabled = saving;
    noble.onchange = () => {
      draft.removeNobleBloodPenalty = noble.checked;
      updateCompanionCount();
      updateSummary();
      notify('draft');
    };
    noblePill.append(noble, BSUI.el('span', 'bsu-toggle-lbl', t.nobleLbl));

    const scopeNotice = BSUI.createNotice({ tone: 'warn' });
    scopeNotice.set(t.scopeNote, true);

    const slotsHead = BSUI.el('div', 'bsu-subsec-title', t.slotsTitle);
    const slots = Array.isArray(meta?.slots) ? meta.slots : [];
    const slotsHost = BSUI.el('div', 'bsu-chip-list');
    if (slots.length === 0) {
      slotsHost.append(BSUI.el('small', 'muted', t.slotsEmpty));
    } else {
      for (const s of slots) {
        const lbl = BSUI.el('label', 'bsu-chip is-clickable' + (draft.uniqueRows.includes(Number(s.row)) ? ' is-active' : ''));
        const cb = document.createElement('input');
        cb.type = 'checkbox';
        cb.disabled = saving;
        cb.checked = draft.uniqueRows.includes(Number(s.row));
        cb.onchange = () => {
          const n = Number(s.row);
          if (cb.checked) {
            if (!draft.uniqueRows.includes(n) && draft.uniqueRows.length < 12) draft.uniqueRows.push(n);
          } else {
            draft.uniqueRows = draft.uniqueRows.filter(x => x !== n);
          }
          draft.uniqueRows.sort((a, b) => a - b);
          lbl.classList.toggle('is-active', cb.checked);
          updateCompanionCount();
          updateSummary();
          notify('draft');
        };
        lbl.append(cb, document.createTextNode(' ' + String(s.label || `Slot #${s.row}`)));
        slotsHost.append(lbl);
      }
    }
    compCard.body.append(permPill, scopeNotice.el, noblePill, BSUI.el('div', 'bsu-param-hint', t.nobleHint), slotsHead, slotsHost);

    // Card 3: Separate read-only outcome counters
    const cntCard = BSUI.createGroupCard({ id: 'v1439CountersCard', fullWidth: true });
    cntCard.setHeader(t.countersCard, t.countersDesc);
    const kvStrip = BSUI.el('div', 'bsu-kv-strip');
    const addKv = (lbl, val, sub) => {
      const it = BSUI.el('div', 'bsu-kv-item');
      it.append(BSUI.el('span', 'bsu-kv-lbl', lbl), BSUI.el('span', 'bsu-kv-val', String(val)), BSUI.el('span', 'bsu-kv-sub', sub));
      kvStrip.append(it);
    };
    addKv(t.cntEncounters, meta?.encounters ?? 0, t.sinceLoad);
    addKv(t.cntWins, meta?.wins ?? 0, t.sinceLoad);
    addKv(t.cntLosses, meta?.losses ?? 0, t.sinceLoad);
    cntCard.body.append(kvStrip);

    const exile = BSUI.createGroupCard({ id: 'v1439ExileCard', titleId: 'v1439ExileTitle' });
    exile.setHeader(t.exile, t.exileHelp);
    const toggle = Object.assign(BSUI.el('input', 'bs-toggle'), {
      id: 'v1439Exile', type: 'checkbox', checked: draft.exileDuel, disabled: saving
    });
    const term = Object.assign(BSUI.el('input'), {
      type: 'number', id: 'v1439ExileTerm', min: '1', max: '30', step: '1', required: true,
      value: Number.isInteger(draft.exileDuration) ? String(draft.exileDuration) : '', disabled: saving
    });
    const toggleLabel = BSUI.el('label', 'chk-label');
    if (window.bsSprites) toggleLabel.append(window.bsSprites.frame(window.bsSprites.leagueArt('mercenary'), { kind: 'maps', size: 28 }));
    toggleLabel.append(toggle, BSUI.el('span', 'bsu-toggle-lbl', t.exile));
    const termField = BSUI.el('div', 'bsu-field');
    const termLabel = BSUI.el('label', '', t.exileTerm);
    termLabel.htmlFor = term.id;
    termField.append(termLabel, term);
    const line = BSUI.el('div', 'bsu-form-grid cols-2');
    line.append(toggleLabel, termField);
    const status = BSUI.el('small', 'bsu-field-meta');
    status.dataset.exileStatus = '';
    status.setAttribute('role', 'status');
    exile.body.append(line, status);
    exile.setEditCount(Number(draft.exileDuel));
    toggle.onchange = term.oninput = () => {
      draft.exileDuel = toggle.checked;
      draft.exileDuration = term.valueAsNumber;
      exile.setEditCount(Number(draft.exileDuel));
      updateSummary();
      notify('draft');
    };
    const companionColumn = BSUI.el('div', 'bsu-masonry-col');
    companionColumn.append(compCard.el, exile.el);
    grid.append(duelCard.el, companionColumn, cntCard.el);
    sheet.append(grid);
    host.append(sheet);
    updateSummary();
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
    renderTab,
    leave,
    ensureLoaded,
    save,
    discard,
    resetDraftToDefault,
    getState: () => ({ loaded, version, saved: cloneCfg(saved), draft: cloneCfg(draft), meta }),
    setChanceForTest: val => {
      if (val === null) { chanceCustom = false; draft.chance = null; }
      else { chanceCustom = true; draft.chance = Number(val); rawChance = String(val); }
      notify('draft');
    },
    setEnabledForTest: on => { draft.enabled = Boolean(on); notify('draft'); },
  };
})();

if (typeof window !== 'undefined') window.v14Mercenaries = v14Mercenaries;
