// Balance Studio V14-38 Map device rules (Kirac) Hub tab & v14.kirac bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + apiRequest() exclusively, never resets studioSignal.
const V14_KIRAC_I18N = {
  ru: {
    btn: 'Правила устройства карт',
    title: 'Правила устройства карт',
    desc: 'Бесплатное постоянное усиление для обычных карт Атласа, защита при открытии и Натиск монстров.',
    main: 'Бесплатное усиление',
    mainDesc: 'Одно бесплатное постоянное правило для каждой подходящей обычной карты Атласа. Валюта не списывается.',
    second: 'Ступени карты (1–16)',
    more: 'Доступность эффектов',
    guardsCard: 'Защита открытия и Натиск',
    guardsDesc: 'Защита срабатывает первой на опознанной карте; Натиск действует на все области лиги с этим свойством.',
    on: 'Включить',
    regen: 'Запретить «без регенерации»',
    shield: 'Запретить «без перезарядки щита»',
    onslaught: 'Натиск монстров',
    retry: 'Повторить',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правил',
    effectLbl: 'Тип усиления',
    amountLbl: 'Добавка',
    minTierLbl: 'Мин. ступень',
    maxTierLbl: 'Макс. ступень',
    onslaughtHint: 'Действует на все области с этим свойством в лиге (без фильтра по ступени). Базовое значение — 20%.',
    guardHint: 'Защита проверяется первой для опознанной карты и не зависит от бесплатного усиления и диапазона ступеней.',
    availFreeTitle: 'Бесплатное усиление',
    availFreeOk: 'Доступно · без списания валюты',
    availGuardTitle: 'Защита свойств карты',
    availGuardOk: 'Доступна для опознанных карт',
    availGuardNo: 'Недоступна на текущем сервере',
    availOnslaughtTitle: 'База Натиска монстров',
    availOnslaughtOk: base => `Доступна · база ${base}%`,
    availOnslaughtNo: 'Недоступна или изменена внешним слоем',
    leaguesExtrasTitle: 'Добавки из настроек лиг',
    leaguesExtrasOff: 'Общие добавки лиг выключены',
    leaguesExtrasLine: (sh, bx, pk) => `Святилища +${sh}, Ларцы +${bx}, Группы +${pk}%`,
    tagOk: 'Доступно',
    tagOff: 'Выключено',
    tagNo: 'Недоступно',
    effNone: 'Нет усиления',
    effShrines: 'Святилища',
    effBoxes: 'Ларцы',
    effPack: 'Размер групп, %',
    loading: 'Загрузка правил устройства карт…',
    errLoad: 'Не удалось загрузить правила устройства карт.',
    errSave: 'Не удалось сохранить правила устройства карт.',
    errConflict: 'Конфликт версии или внешнего оверлея Натиска. Обновите данные.',
    errAmount: max => `Введите целое число от 0 до ${max}.`,
    errTiers: 'Укажите ступени от 1 до 16 (мин. не больше макс.).',
    errOnslaught: 'Введите целое число от 0 до 40.',
    savedToast: 'Правила устройства карт сохранены.',
    liveTitle: 'Живой итог открытия карты',
    liveBaseNote: 'Бесплатное правило · без валюты',
    colBonus: 'Бесплатное усиление',
    colGuards: 'Защита свойств',
    colOnslaught: 'Натиск монстров',
    previewOff: 'Выключено',
    previewBonus: (eff, amt, minT, maxT) => `${eff} +${amt} (T${minT}–T${maxT})`,
    previewNoBonus: 'Не выбрано',
    previewGuardsNone: 'Без ограничений',
    previewOnslaught: pct => `${pct}% к скоростям`,
    baseOnslaught: v => `База: ${v}%`,
    resetAria: v => `Вернуть ${v}`,
  },
  en: {
    btn: 'Map device rules',
    title: 'Map device rules',
    desc: 'Free persistent enhancement for regular Atlas maps, opening guards, and Monster Onslaught.',
    main: 'Free enhancement',
    mainDesc: 'One free persistent rule applied to each eligible newly opened regular Atlas map. No currency is charged.',
    second: 'Map tiers (1–16)',
    more: 'Effect availability',
    guardsCard: 'Opening guards and Onslaught',
    guardsDesc: 'Guards run first on identified maps; Onslaught scales all league areas with that modifier.',
    on: 'Enable',
    regen: 'Block no regeneration',
    shield: 'Block no ES recharge',
    onslaught: 'Monster Onslaught',
    retry: 'Retry',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules',
    effectLbl: 'Enhancement type',
    amountLbl: 'Bonus amount',
    minTierLbl: 'Min tier',
    maxTierLbl: 'Max tier',
    onslaughtHint: 'Applies to all areas with this modifier in the league regardless of tier filter. Base value is 20%.',
    guardHint: 'Guards run first on identified maps independently of the free enhancement and tier bounds.',
    availFreeTitle: 'Free enhancement',
    availFreeOk: 'Available · zero currency cost',
    availGuardTitle: 'Map mod guards',
    availGuardOk: 'Available for identified maps',
    availGuardNo: 'Unavailable on current server',
    availOnslaughtTitle: 'Monster Onslaught baseline',
    availOnslaughtOk: base => `Available · base ${base}%`,
    availOnslaughtNo: 'Unavailable or overridden externally',
    leaguesExtrasTitle: 'Separate League Mechanics extras',
    leaguesExtrasOff: 'League Mechanics extras are disabled',
    leaguesExtrasLine: (sh, bx, pk) => `Shrines +${sh}, Strongboxes +${bx}, Pack size +${pk}%`,
    tagOk: 'Available',
    tagOff: 'Off',
    tagNo: 'Unavailable',
    effNone: 'No enhancement',
    effShrines: 'Shrines',
    effBoxes: 'Strongboxes',
    effPack: 'Pack size, %',
    loading: 'Loading map device rules…',
    errLoad: 'Could not load map device rules.',
    errSave: 'Could not save map device rules.',
    errConflict: 'Version conflict or external Onslaught overlay. Refresh and try again.',
    errAmount: max => `Enter a whole number from 0 to ${max}.`,
    errTiers: 'Enter tiers from 1 to 16 (min must not exceed max).',
    errOnslaught: 'Enter a whole number from 0 to 40.',
    savedToast: 'Map device rules saved.',
    liveTitle: 'Live map opening summary',
    liveBaseNote: 'Free rule · no currency charged',
    colBonus: 'Free enhancement',
    colGuards: 'Opening guards',
    colOnslaught: 'Monster Onslaught',
    previewOff: 'Disabled',
    previewBonus: (eff, amt, minT, maxT) => `${eff} +${amt} (T${minT}–T${maxT})`,
    previewNoBonus: 'None',
    previewGuardsNone: 'No blocks',
    previewOnslaught: pct => `${pct}% to all speeds`,
    baseOnslaught: v => `Base: ${v}%`,
    resetAria: v => `Reset to ${v}`,
  }
};

const v14Kirac = (() => {
  const DOMAIN = 'v14.kirac';
  const ORIGIN = 'v14-kirac';
  const API_URL = '/api/v14/kirac';

  const req = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let loading = false;
  let loadError = false;
  let saving = false;
  let version = 0;
  let meta = {
    effects: [{ id: 'shrines', unit: 'count', max: 3 }, { id: 'boxes', unit: 'count', max: 3 }, { id: 'pack', unit: 'pct', max: 20 }],
    free: true, guardAvailable: true, onslaughtBase: 20, onslaughtAvailable: true,
    leaguesExtras: { active: false, shrines: 0, boxes: 0, pack: 0 }
  };
  let saved = makeDefault();
  let draft = makeDefault();
  let rawAmount = '0';
  let rawMinTier = '1';
  let rawMaxTier = '16';
  let rawOnslaught = '20';
  let activeHost = null;
  let activeTokenCheck = null;
  let headerRef = null;
  let liveRef = null;

  function makeDefault() {
    return {
      enabled: false, effect: 'none', amount: 0, minTier: 1, maxTier: 16,
      blockNoRegen: false, blockNoEsRecharge: false, onslaughtPct: 20
    };
  }

  function cloneCfg(c) {
    const src = c || makeDefault();
    const eff = ['none', 'shrines', 'boxes', 'pack'].includes(src.effect) ? src.effect : 'none';
    return {
      enabled: Boolean(src.enabled),
      effect: eff,
      amount: Number.isInteger(Number(src.amount)) ? Number(src.amount) : 0,
      minTier: Number.isInteger(Number(src.minTier)) ? Number(src.minTier) : 1,
      maxTier: Number.isInteger(Number(src.maxTier)) ? Number(src.maxTier) : 16,
      blockNoRegen: Boolean(src.blockNoRegen),
      blockNoEsRecharge: Boolean(src.blockNoEsRecharge),
      onslaughtPct: Number.isInteger(Number(src.onslaughtPct)) ? Number(src.onslaughtPct) : 20,
    };
  }

  function syncRaw() {
    rawAmount = String(draft.amount);
    rawMinTier = String(draft.minTier);
    rawMaxTier = String(draft.maxTier);
    rawOnslaught = String(draft.onslaughtPct);
  }

  function maxAmtFor(eff) {
    return eff === 'pack' ? 20 : (eff === 'shrines' || eff === 'boxes') ? 3 : 0;
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function tt() { return V14_KIRAC_I18N[curLang()] || V14_KIRAC_I18N.ru; }

  function getActiveSignal() {
    if (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted) return studioSignal;
    return undefined;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function validate() {
    const t = tt();
    const errs = {};
    const maxA = maxAmtFor(draft.effect);
    let amt = 0;
    if (!/^\d+$/.test(rawAmount.trim())) errs.amount = t.errAmount(maxA);
    else {
      amt = Number(rawAmount.trim());
      if (amt < 0 || amt > maxA) errs.amount = t.errAmount(maxA);
    }
    let minT = 1, maxT = 16;
    if (!/^\d+$/.test(rawMinTier.trim()) || !/^\d+$/.test(rawMaxTier.trim())) errs.tiers = t.errTiers;
    else {
      minT = Number(rawMinTier.trim());
      maxT = Number(rawMaxTier.trim());
      if (minT < 1 || minT > 16 || maxT < 1 || maxT > 16 || minT > maxT) errs.tiers = t.errTiers;
    }
    let ons = 20;
    if (!/^\d+$/.test(rawOnslaught.trim())) errs.onslaught = t.errOnslaught;
    else {
      ons = Number(rawOnslaught.trim());
      if (ons < 0 || ons > 40) errs.onslaught = t.errOnslaught;
    }
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(draft.enabled),
        effect: draft.effect,
        amount: draft.effect === 'none' ? 0 : amt,
        minTier: minT,
        maxTier: maxT,
        blockNoRegen: Boolean(draft.blockNoRegen),
        blockNoEsRecharge: Boolean(draft.blockNoEsRecharge),
        onslaughtPct: ons,
      }
    };
  }

  function computeDirtyCount() {
    if (!loaded) return 0;
    let d = 0;
    if (Boolean(saved.enabled) !== Boolean(draft.enabled)) d++;
    if (saved.effect !== draft.effect) d++;
    if (String(saved.amount) !== rawAmount.trim()) d++;
    if (String(saved.minTier) !== rawMinTier.trim()) d++;
    if (String(saved.maxTier) !== rawMaxTier.trim()) d++;
    if (Boolean(saved.blockNoRegen) !== Boolean(draft.blockNoRegen)) d++;
    if (Boolean(saved.blockNoEsRecharge) !== Boolean(draft.blockNoEsRecharge)) d++;
    if (String(saved.onslaughtPct) !== rawOnslaught.trim()) d++;
    return d;
  }

  function computeActiveCount() {
    if (!loaded || !draft.enabled) return 0;
    let c = 0;
    if (draft.effect !== 'none' && draft.amount > 0) c++;
    if (draft.blockNoRegen) c++;
    if (draft.blockNoEsRecharge) c++;
    if (draft.onslaughtPct !== 20) c++;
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
        body: JSON.stringify({ version, config: chk.payload })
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
    if (headerRef) {
      if (!draft.enabled) headerRef.setStatus(t.statusOff, '');
      else if (activeCnt === 0) headerRef.setStatus(t.statusIdle, 'warn');
      else headerRef.setStatus(t.statusOn, 'ok');
      headerRef.setDirtyState({ dirty: computeDirtyCount() > 0, valid: chk.ok, saving });
    }
    if (!liveRef) return;
    if (!draft.enabled) {
      liveRef.setMetric('bonus', t.previewOff, { tone: '' });
      liveRef.setMetric('guards', t.previewOff, { tone: '' });
      liveRef.setMetric('onslaught', t.previewOnslaught(meta?.onslaughtBase ?? 20), { tone: '' });
      return;
    }
    const effName = draft.effect === 'shrines' ? t.effShrines : draft.effect === 'boxes' ? t.effBoxes : draft.effect === 'pack' ? t.effPack : '';
    if (effName && draft.amount > 0) {
      liveRef.setMetric('bonus', t.previewBonus(effName, draft.amount, draft.minTier, draft.maxTier), { tone: 'ok' });
    } else {
      liveRef.setMetric('bonus', t.previewNoBonus, { tone: '' });
    }
    const guards = [];
    if (draft.blockNoRegen) guards.push(t.regen);
    if (draft.blockNoEsRecharge) guards.push(t.shield);
    liveRef.setMetric('guards', guards.length ? guards.join(' · ') : t.previewGuardsNone, {
      tone: guards.length ? 'accent' : '',
    });
    liveRef.setMetric('onslaught', t.previewOnslaught(draft.onslaughtPct), {
      tone: draft.onslaughtPct !== 20 ? 'accent' : '',
    });
  }

  function paint(host) {
    if (!host) return;
    const t = tt();
    const chk = validate();
    host.replaceChildren();

    const sheet = BSUI.el('div', 'bsu-sheet');
    sheet.id = 'v1438';
    sheet.setAttribute('aria-labelledby', 'v1438Title');

    headerRef = BSUI.createEditorHeader({
      prefix: 'v1438',
      titleId: 'v1438Title',
      statusId: 'v1438Status',
      onId: 'v1438On',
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

    if (loading && !loaded) {
      const n = BSUI.createNotice({ tone: 'info' });
      n.set(t.loading, true);
      sheet.append(n.el);
      host.append(sheet);
      updateSummary();
      return;
    }

    if (loadError && !loaded) {
      const n = BSUI.createNotice({
        tone: 'danger',
        role: 'alert',
        retryId: 'v1438Retry',
        onAction: () => ensureLoaded(true),
      });
      n.set(t.errLoad, true);
      if (n.actionBtn) n.actionBtn.textContent = t.retry;
      sheet.append(n.el);
      host.append(sheet);
      updateSummary();
      return;
    }

    liveRef = BSUI.createLiveSummary({
      id: 'v1438PreviewBox',
      cols: 3,
      items: [
        { key: 'bonus', valueId: 'v1438PreviewOut' },
        { key: 'guards' },
        { key: 'onslaught' },
      ],
    });
    liveRef.localize({
      title: t.liveTitle,
      baseNote: t.liveBaseNote,
      labels: {
        bonus: t.colBonus,
        guards: t.colGuards,
        onslaught: t.colOnslaught,
      },
    });
    sheet.append(liveRef.el);

    const grid = BSUI.createGroupGrid();

    // Card 1: Free enhancement & tiers paired with Effect availability status
    const freeCard = BSUI.createGroupCard({ id: 'v1438FreeCard', titleId: 'v1438Main' });
    freeCard.setHeader(t.main, t.mainDesc);
    freeCard.setEditCount(draft.effect !== 'none' && draft.amount > 0 ? 1 : 0);

    const effField = BSUI.el('div', 'bsu-field');
    const effLbl = document.createElement('label');
    effLbl.setAttribute('for', 'v1438Effect');
    effLbl.textContent = t.effectLbl;
    const effSel = document.createElement('select');
    effSel.id = 'v1438Effect';
    effSel.disabled = saving;
    for (const [val, lbl] of [['none', t.effNone], ['shrines', t.effShrines], ['boxes', t.effBoxes], ['pack', t.effPack]]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.textContent = lbl;
      opt.selected = draft.effect === val;
      effSel.append(opt);
    }
    effSel.onchange = () => {
      draft.effect = effSel.value;
      const mx = maxAmtFor(draft.effect);
      if (draft.effect === 'none') { draft.amount = 0; rawAmount = '0'; }
      else if (draft.amount > mx) { draft.amount = mx; rawAmount = String(mx); }
      notify('draft');
      paint(host);
    };
    effField.append(effLbl, effSel);

    const maxA = maxAmtFor(draft.effect);
    const amtRow = BSUI.createParamRow({
      inputId: 'v1438Amount',
      rangeId: 'v1438AmountRange',
      errId: 'v1438AmountErr',
      baseValue: 0,
      min: 0,
      max: Math.max(1, maxA),
      step: 1,
      unit: draft.effect === 'pack' ? '%' : '',
      onChange: rawStr => {
        rawAmount = rawStr === '' ? '0' : String(rawStr);
        const v = validate();
        if (!v.errors.amount) draft.amount = v.payload.amount;
        amtRow.sync(rawAmount === '0' ? '' : rawAmount, v.errors.amount || '', saving || draft.effect === 'none');
        freeCard.setEditCount(draft.effect !== 'none' && draft.amount > 0 ? 1 : 0);
        updateSummary();
        notify('draft');
      },
    });
    amtRow.localize({
      label: t.amountLbl,
      baseText: `${BSUI.dict().basePrefix} 0`,
      rangeText: `0–${maxA}${draft.effect === 'pack' ? '%' : ''}`,
      resetAria: t.resetAria('0'),
    });
    amtRow.sync(rawAmount === '0' ? '' : rawAmount, chk.errors.amount || '', saving || draft.effect === 'none');

    const tierSub = BSUI.el('div', 'bsu-subblock');
    const tierTitle = BSUI.el('span', 'bsu-subblock-title', t.second);
    tierTitle.id = 'v1438Second';
    const tierGrid = BSUI.el('div', 'bsu-form-grid cols-2');
    const minField = BSUI.el('div', 'bsu-field');
    const minLbl = document.createElement('label'); minLbl.setAttribute('for', 'v1438MinTier'); minLbl.textContent = t.minTierLbl;
    const minIn = document.createElement('input');
    minIn.type = 'number'; minIn.id = 'v1438MinTier'; minIn.min = '1'; minIn.max = '16'; minIn.step = '1';
    minIn.value = rawMinTier; minIn.disabled = saving;
    minField.append(minLbl, minIn);

    const maxField = BSUI.el('div', 'bsu-field');
    const maxLbl = document.createElement('label'); maxLbl.setAttribute('for', 'v1438MaxTier'); maxLbl.textContent = t.maxTierLbl;
    const maxIn = document.createElement('input');
    maxIn.type = 'number'; maxIn.id = 'v1438MaxTier'; maxIn.min = '1'; maxIn.max = '16'; maxIn.step = '1';
    maxIn.value = rawMaxTier; maxIn.disabled = saving;
    maxField.append(maxLbl, maxIn);

    const tierErr = BSUI.el('small', 'bsu-param-err', chk.errors.tiers || '');
    tierErr.id = 'v1438TierErr';
    tierErr.setAttribute('role', 'alert');
    tierErr.hidden = !chk.errors.tiers;

    const onTierInput = () => {
      rawMinTier = String(minIn.value);
      rawMaxTier = String(maxIn.value);
      const v = validate();
      if (!v.errors.tiers) { draft.minTier = v.payload.minTier; draft.maxTier = v.payload.maxTier; }
      tierErr.hidden = !v.errors.tiers;
      tierErr.textContent = v.errors.tiers || '';
      updateSummary();
      notify('draft');
    };
    minIn.oninput = onTierInput;
    maxIn.oninput = onTierInput;
    tierGrid.append(minField, maxField);
    tierSub.append(tierTitle, tierGrid, tierErr);

    // Effect availability status checklist right inside card
    const availHead = BSUI.el('div', 'bsu-subsec-title', t.more);
    availHead.id = 'v1438More';
    const checklist = BSUI.el('div', 'bsu-checklist');
    const addStatusItem = (titleTxt, detailTxt, tone, badgeTxt) => {
      const item = BSUI.el('div', 'bsu-check-item' + (tone ? ' is-' + tone : ''));
      const main = BSUI.el('div', 'bsu-check-main');
      main.append(BSUI.el('span', 'bsu-check-title', titleTxt), BSUI.el('span', 'bsu-check-detail', detailTxt));
      const b = BSUI.el('span', 'badge' + (tone === 'ok' ? ' ok' : tone === 'danger' ? ' danger' : ''), badgeTxt);
      item.append(main, b);
      checklist.append(item);
    };
    addStatusItem(t.availFreeTitle, t.availFreeOk, 'ok', t.tagOk);
    addStatusItem(t.availGuardTitle, meta?.guardAvailable === false ? t.availGuardNo : t.availGuardOk, meta?.guardAvailable === false ? 'danger' : 'ok', meta?.guardAvailable === false ? t.tagNo : t.tagOk);
    addStatusItem(t.availOnslaughtTitle, meta?.onslaughtAvailable === false ? t.availOnslaughtNo : t.availOnslaughtOk(meta?.onslaughtBase ?? 20), meta?.onslaughtAvailable === false ? 'danger' : 'ok', meta?.onslaughtAvailable === false ? t.tagNo : t.tagOk);
    const ex = meta?.leaguesExtras;
    addStatusItem(t.leaguesExtrasTitle, ex?.active ? t.leaguesExtrasLine(ex.shrines || 0, ex.boxes || 0, ex.pack || 0) : t.leaguesExtrasOff, ex?.active ? 'ok' : '', ex?.active ? t.tagOk : t.tagOff);

    freeCard.body.append(effField, amtRow.el, tierSub, availHead, checklist);

    // Card 2: Opening guards + Monster Onslaught
    const guardCard = BSUI.createGroupCard({ id: 'v1438GuardsCard' });
    guardCard.setHeader(t.guardsCard, t.guardsDesc);
    const guardEdits = (draft.blockNoRegen ? 1 : 0) + (draft.blockNoEsRecharge ? 1 : 0) + (draft.onslaughtPct !== 20 ? 1 : 0);
    guardCard.setEditCount(guardEdits);

    const guardList = BSUI.el('div', 'bsu-inline-group');
    const regenLbl = BSUI.el('label', 'bsu-toggle-pill');
    const regenCb = document.createElement('input');
    regenCb.type = 'checkbox'; regenCb.id = 'v1438RegenCb'; regenCb.className = 'bs-toggle';
    regenCb.checked = Boolean(draft.blockNoRegen); regenCb.disabled = saving;
    regenCb.onchange = () => { draft.blockNoRegen = regenCb.checked; guardCard.setEditCount((draft.blockNoRegen ? 1 : 0) + (draft.blockNoEsRecharge ? 1 : 0) + (draft.onslaughtPct !== 20 ? 1 : 0)); updateSummary(); notify('draft'); };
    const regenSpan = BSUI.el('span', 'bsu-toggle-lbl', t.regen); regenSpan.id = 'v1438Regen';
    regenLbl.append(regenCb, regenSpan);

    const shLbl = BSUI.el('label', 'bsu-toggle-pill');
    const shCb = document.createElement('input');
    shCb.type = 'checkbox'; shCb.id = 'v1438ShieldCb'; shCb.className = 'bs-toggle';
    shCb.checked = Boolean(draft.blockNoEsRecharge); shCb.disabled = saving;
    shCb.onchange = () => { draft.blockNoEsRecharge = shCb.checked; guardCard.setEditCount((draft.blockNoRegen ? 1 : 0) + (draft.blockNoEsRecharge ? 1 : 0) + (draft.onslaughtPct !== 20 ? 1 : 0)); updateSummary(); notify('draft'); };
    const shSpan = BSUI.el('span', 'bsu-toggle-lbl', t.shield); shSpan.id = 'v1438Shield';
    shLbl.append(shCb, shSpan);
    guardList.append(regenLbl, shLbl);

    const guardNote = BSUI.createNotice({ tone: 'info' });
    guardNote.set(t.guardHint, true);

    const onsRow = BSUI.createParamRow({
      inputId: 'v1438OnslaughtVal',
      rangeId: 'v1438OnslaughtRange',
      labelId: 'v1438Onslaught',
      errId: 'v1438OnslaughtErr',
      baseValue: 20,
      min: 0,
      max: 40,
      step: 1,
      unit: '%',
      onChange: rawStr => {
        rawOnslaught = rawStr === '' ? '20' : String(rawStr);
        const v = validate();
        if (!v.errors.onslaught) draft.onslaughtPct = v.payload.onslaughtPct;
        onsRow.sync(rawOnslaught === '20' ? '' : rawOnslaught, v.errors.onslaught || '', saving || meta?.onslaughtAvailable === false);
        guardCard.setEditCount((draft.blockNoRegen ? 1 : 0) + (draft.blockNoEsRecharge ? 1 : 0) + (draft.onslaughtPct !== 20 ? 1 : 0));
        updateSummary();
        notify('draft');
      },
    });
    onsRow.localize({
      label: t.onslaught,
      baseText: t.baseOnslaught(meta?.onslaughtBase ?? 20),
      rangeText: '0–40%',
      hint: t.onslaughtHint,
      resetAria: t.resetAria('20%'),
    });
    onsRow.sync(rawOnslaught === '20' ? '' : rawOnslaught, chk.errors.onslaught || '', saving || meta?.onslaughtAvailable === false);

    guardCard.body.append(guardList, guardNote.el, onsRow.el);

    grid.append(freeCard.el, guardCard.el);
    sheet.append(grid);
    host.append(sheet);
    updateSummary();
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
    setEnabled: on => { draft.enabled = Boolean(on); notify('draft'); },
    setEffect: (eff, amt = 1) => {
      if (!['none', 'shrines', 'boxes', 'pack'].includes(eff)) return false;
      draft.effect = eff;
      draft.amount = eff === 'none' ? 0 : Math.min(maxAmtFor(eff), Math.max(0, amt));
      rawAmount = String(draft.amount);
      notify('draft');
      return true;
    },
  };
})();

if (typeof window !== 'undefined') window.v14Kirac = v14Kirac;
