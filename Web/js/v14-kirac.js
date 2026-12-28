// Balance Studio V14-38 Map device rules Hub tab & v14.kirac bsSync domain (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses apiRequest() exclusively, never resets studioSignal.
const V14_KIRAC_I18N = {
  ru: {
    btn: 'Правила устройства карт',
    title: 'Правила устройства карт',
    main: 'Усиление',
    second: 'Ступени карты',
    more: 'Без оплаты',
    on: 'Включить',
    regen: 'Запретить без регенерации',
    shield: 'Запретить без перезарядки щита',
    onslaught: 'Натиск монстров',
    preview: 'Примерить',
    retry: 'Повторить',
    amountLbl: 'Добавка',
    minTierLbl: 'Мин. ступень',
    maxTierLbl: 'Макс. ступень',
    onslaughtHint: 'Действует на все области с этим свойством в лиге (без фильтра по ступени). Исходное значение — 20%.',
    guardHint: 'Защита проверяется первой для опознанной карты и не зависит от бесплатного усиления и диапазона ступеней.',
    freeNote: 'Одно бесплатное постоянное правило для каждой подходящей новой обычной карты Атласа. Валюта не списывается.',
    leaguesExtrasTitle: 'Отдельные добавки из настроек лиг',
    leaguesExtrasOff: 'Общие добавки лиг выключены.',
    leaguesExtrasLine: (sh, bx, pk) => `Святилища: +${sh}, Ларцы: +${bx}, Размер групп: +${pk}%`,
    onslaughtUnavailable: 'База Натиска монстров недоступна или изменена внешним оверлеем.',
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
    previewTitle: 'Предпросмотр правила открытия',
    previewOff: 'Раздел выключен: карты открываются по стандартным правилам.',
    previewBonus: (eff, amt, minT, maxT) => `Бесплатное усиление для T${minT}–T${maxT}: ${eff} +${amt}`,
    previewNoBonus: 'Бесплатное усиление не выбрано.',
    previewGuards: list => `Защита при открытии: ${list}`,
    previewOnslaught: pct => `Натиск монстров: ${pct}% к трём скоростям`,
    resetAria: v => `Вернуть ${v}`,
  },
  en: {
    btn: 'Map device rules',
    title: 'Map device rules',
    main: 'Enhancement',
    second: 'Map tiers',
    more: 'Free',
    on: 'Enable',
    regen: 'Block no regeneration',
    shield: 'Block no ES recharge',
    onslaught: 'Monster Onslaught',
    preview: 'Preview',
    retry: 'Retry',
    amountLbl: 'Bonus amount',
    minTierLbl: 'Min tier',
    maxTierLbl: 'Max tier',
    onslaughtHint: 'Applies to all areas with this modifier in the league regardless of tier filter. Base value is 20%.',
    guardHint: 'Guards run first on identified maps independently of the free enhancement and tier bounds.',
    freeNote: 'One free persistent rule applied to each eligible newly opened regular Atlas map. No currency is charged.',
    leaguesExtrasTitle: 'Separate League Mechanics extras',
    leaguesExtrasOff: 'League Mechanics extras are currently disabled.',
    leaguesExtrasLine: (sh, bx, pk) => `Shrines: +${sh}, Strongboxes: +${bx}, Pack size: +${pk}%`,
    onslaughtUnavailable: 'Monster Onslaught baseline is unavailable or modified by another overlay.',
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
    previewTitle: 'Map opening rule preview',
    previewOff: 'Section disabled: maps open with default rules.',
    previewBonus: (eff, amt, minT, maxT) => `Free enhancement for T${minT}–T${maxT}: ${eff} +${amt}`,
    previewNoBonus: 'No free enhancement selected.',
    previewGuards: list => `Opening guards: ${list}`,
    previewOnslaught: pct => `Monster Onslaught: ${pct}% to all three speeds`,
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
  let previewOpen = false;
  let detailsOpen = false;
  let activeHost = null;
  let activeTokenCheck = null;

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

  function updatePreview() {
    if (!activeHost) return;
    const box = activeHost.querySelector('#v1438PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;
    const t = tt();
    const out = box.querySelector('#v1438PreviewOut');
    if (!out) return;
    const lines = [];
    if (!draft.enabled) lines.push(t.previewOff);
    else {
      const effName = draft.effect === 'shrines' ? t.effShrines : draft.effect === 'boxes' ? t.effBoxes : draft.effect === 'pack' ? t.effPack : '';
      if (effName && draft.amount > 0) lines.push(t.previewBonus(effName, draft.amount, draft.minTier, draft.maxTier));
      else lines.push(t.previewNoBonus);
      const guards = [];
      if (draft.blockNoRegen) guards.push(t.regen);
      if (draft.blockNoEsRecharge) guards.push(t.shield);
      if (guards.length) lines.push(t.previewGuards(guards.join(', ')));
      if (draft.onslaughtPct !== 20) lines.push(t.previewOnslaught(draft.onslaughtPct));
    }
    out.replaceChildren(...lines.map(txt => {
      const div = document.createElement('div');
      div.textContent = txt;
      return div;
    }));
  }

  function paint(host) {
    if (!host) return;
    const t = tt();
    const chk = validate();
    host.replaceChildren();

    const card = document.createElement('div');
    card.className = 'v14-card';
    card.id = 'v1438';
    card.setAttribute('aria-labelledby', 'v1438Title');

    const titleEl = document.createElement('h2');
    titleEl.id = 'v1438Title';
    titleEl.tabIndex = -1;
    titleEl.textContent = t.title;
    card.append(titleEl);

    if (loading && !loaded) {
      const p = document.createElement('p');
      p.className = 'muted';
      p.textContent = t.loading;
      card.append(p);
      host.append(card);
      return;
    }

    if (loadError && !loaded) {
      const ew = document.createElement('div');
      ew.className = 'v14-tools';
      const msg = document.createElement('span');
      msg.textContent = t.errLoad;
      const retry = document.createElement('button');
      retry.type = 'button';
      retry.className = 'btn-sm';
      retry.textContent = t.retry;
      retry.onclick = () => ensureLoaded(true);
      ew.append(msg, retry);
      card.append(ew);
      host.append(card);
      return;
    }

    const tools = document.createElement('div');
    tools.className = 'v14-tools';
    const onLbl = document.createElement('label');
    const onInp = document.createElement('input');
    onInp.id = 'v1438On';
    onInp.type = 'checkbox';
    onInp.checked = Boolean(draft.enabled);
    onInp.disabled = saving;
    onInp.onchange = () => { draft.enabled = onInp.checked; updatePreview(); notify('draft'); };
    onLbl.append(onInp, document.createTextNode(' ' + t.on));

    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.id = 'v1438PreviewBtn';
    prevBtn.className = 'btn-sm';
    prevBtn.textContent = t.preview;
    prevBtn.onclick = () => { previewOpen = !previewOpen; updatePreview(); };
    tools.append(onLbl, prevBtn);
    card.append(tools);

    const pBox = document.createElement('div');
    pBox.id = 'v1438PreviewBox';
    pBox.className = 'v14-card';
    pBox.hidden = !previewOpen;
    const pTitle = document.createElement('strong');
    pTitle.textContent = t.previewTitle;
    const pOut = document.createElement('div');
    pOut.id = 'v1438PreviewOut';
    pBox.append(pTitle, pOut);
    card.append(pBox);

    // Row 1: Enhancement + amount + tier range
    const row = document.createElement('div');
    row.className = 'v14-row';
    row.style.marginTop = '12px';

    const effLbl = document.createElement('label');
    effLbl.setAttribute('for', 'v1438Effect');
    const effSpan = document.createElement('span');
    effSpan.id = 'v1438Main';
    effSpan.textContent = t.main;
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
    effLbl.append(effSpan, effSel);

    const amtWrap = document.createElement('div');
    const amtLbl = document.createElement('label');
    amtLbl.setAttribute('for', 'v1438Amount');
    amtLbl.textContent = t.amountLbl;
    const amtTools = document.createElement('div');
    amtTools.className = 'v14-tools';
    const maxA = maxAmtFor(draft.effect);
    const amtRange = document.createElement('input');
    amtRange.type = 'range';
    amtRange.id = 'v1438AmountRange';
    amtRange.min = '0';
    amtRange.max = String(Math.max(1, maxA));
    amtRange.step = '1';
    amtRange.value = String(Math.min(maxA, Math.max(0, draft.amount)));
    amtRange.disabled = saving || draft.effect === 'none';
    const amtIn = document.createElement('input');
    amtIn.type = 'number';
    amtIn.id = 'v1438Amount';
    amtIn.min = '0';
    amtIn.max = String(maxA);
    amtIn.step = '1';
    amtIn.value = rawAmount;
    amtIn.disabled = saving || draft.effect === 'none';
    amtIn.setAttribute('aria-invalid', String(Boolean(chk.errors.amount)));
    amtIn.setAttribute('aria-describedby', 'v1438AmountErr');
    const amtErr = document.createElement('small');
    amtErr.id = 'v1438AmountErr';
    amtErr.setAttribute('role', 'alert');
    amtErr.style.color = 'var(--danger)';
    amtErr.hidden = !chk.errors.amount;
    amtErr.textContent = chk.errors.amount || '';
    amtRange.oninput = () => { rawAmount = String(amtRange.value); draft.amount = Number(amtRange.value); amtIn.value = rawAmount; updatePreview(); notify('draft'); };
    amtIn.oninput = () => {
      rawAmount = String(amtIn.value);
      const v = validate();
      if (!v.errors.amount) draft.amount = v.payload.amount;
      amtErr.hidden = !v.errors.amount;
      amtErr.textContent = v.errors.amount || '';
      amtIn.setAttribute('aria-invalid', String(Boolean(v.errors.amount)));
      if (!v.errors.amount) amtRange.value = String(v.payload.amount);
      updatePreview();
      notify('draft');
    };
    amtTools.append(amtRange, amtIn);
    amtWrap.append(amtLbl, amtTools, amtErr);

    const tierWrap = document.createElement('div');
    const tierHead = document.createElement('strong');
    tierHead.id = 'v1438Second';
    tierHead.textContent = t.second;
    const tierTools = document.createElement('div');
    tierTools.className = 'v14-tools';
    const minIn = document.createElement('input');
    minIn.type = 'number'; minIn.id = 'v1438MinTier'; minIn.min = '1'; minIn.max = '16'; minIn.step = '1';
    minIn.value = rawMinTier; minIn.disabled = saving; minIn.setAttribute('aria-label', t.minTierLbl);
    const maxIn = document.createElement('input');
    maxIn.type = 'number'; maxIn.id = 'v1438MaxTier'; maxIn.min = '1'; maxIn.max = '16'; maxIn.step = '1';
    maxIn.value = rawMaxTier; maxIn.disabled = saving; maxIn.setAttribute('aria-label', t.maxTierLbl);
    const tierErr = document.createElement('small');
    tierErr.id = 'v1438TierErr'; tierErr.setAttribute('role', 'alert'); tierErr.style.color = 'var(--danger)';
    tierErr.hidden = !chk.errors.tiers; tierErr.textContent = chk.errors.tiers || '';
    const onTierInput = () => {
      rawMinTier = String(minIn.value);
      rawMaxTier = String(maxIn.value);
      const v = validate();
      if (!v.errors.tiers) { draft.minTier = v.payload.minTier; draft.maxTier = v.payload.maxTier; }
      tierErr.hidden = !v.errors.tiers; tierErr.textContent = v.errors.tiers || '';
      updatePreview(); notify('draft');
    };
    minIn.oninput = onTierInput;
    maxIn.oninput = onTierInput;
    tierTools.append(minIn, document.createTextNode(' – '), maxIn);
    tierWrap.append(tierHead, tierTools, tierErr);

    row.append(effLbl, amtWrap, tierWrap);
    card.append(row);

    // Guards
    const guardTools = document.createElement('div');
    guardTools.className = 'v14-tools';
    guardTools.style.marginTop = '12px';
    const regenLbl = document.createElement('label');
    const regenCb = document.createElement('input');
    regenCb.type = 'checkbox'; regenCb.id = 'v1438RegenCb'; regenCb.checked = Boolean(draft.blockNoRegen); regenCb.disabled = saving;
    regenCb.onchange = () => { draft.blockNoRegen = regenCb.checked; updatePreview(); notify('draft'); };
    const regenSpan = document.createElement('span'); regenSpan.id = 'v1438Regen'; regenSpan.textContent = t.regen;
    regenLbl.append(regenCb, document.createTextNode(' '), regenSpan);

    const shLbl = document.createElement('label');
    const shCb = document.createElement('input');
    shCb.type = 'checkbox'; shCb.id = 'v1438ShieldCb'; shCb.checked = Boolean(draft.blockNoEsRecharge); shCb.disabled = saving;
    shCb.onchange = () => { draft.blockNoEsRecharge = shCb.checked; updatePreview(); notify('draft'); };
    const shSpan = document.createElement('span'); shSpan.id = 'v1438Shield'; shSpan.textContent = t.shield;
    shLbl.append(shCb, document.createTextNode(' '), shSpan);

    guardTools.append(regenLbl, shLbl);
    card.append(guardTools);

    const guardNote = document.createElement('p');
    guardNote.className = 'muted';
    guardNote.textContent = t.guardHint;
    card.append(guardNote);

    // Monster Onslaught
    const onsHead = document.createElement('h3');
    onsHead.id = 'v1438Onslaught';
    onsHead.textContent = t.onslaught;
    card.append(onsHead);
    if (meta?.onslaughtAvailable === false) {
      const warn = document.createElement('p');
      warn.className = 'badge danger';
      warn.textContent = t.onslaughtUnavailable;
      card.append(warn);
    }
    const onsTools = document.createElement('div');
    onsTools.className = 'v14-tools';
    const onsRange = document.createElement('input');
    onsRange.type = 'range'; onsRange.id = 'v1438OnslaughtRange'; onsRange.min = '0'; onsRange.max = '40'; onsRange.step = '1';
    onsRange.value = String(Math.min(40, Math.max(0, draft.onslaughtPct)));
    onsRange.disabled = saving || meta?.onslaughtAvailable === false;
    const onsIn = document.createElement('input');
    onsIn.type = 'number'; onsIn.id = 'v1438OnslaughtVal'; onsIn.min = '0'; onsIn.max = '40'; onsIn.step = '1';
    onsIn.value = rawOnslaught; onsIn.disabled = saving || meta?.onslaughtAvailable === false;
    onsIn.setAttribute('aria-label', t.onslaught);
    onsIn.setAttribute('aria-invalid', String(Boolean(chk.errors.onslaught)));
    const onsResetWrap = document.createElement('span');
    const onsReset = document.createElement('button');
    onsReset.type = 'button'; onsReset.className = 'btn-sm'; onsReset.textContent = '↺';
    onsReset.hidden = rawOnslaught.trim() === '20';
    onsReset.setAttribute('aria-label', t.resetAria('20%'));
    onsReset.onclick = () => {
      draft.onslaughtPct = 20; rawOnslaught = '20';
      onsIn.value = '20'; onsRange.value = '20'; onsReset.hidden = true;
      updatePreview(); notify('draft');
    };
    onsResetWrap.append(onsReset);
    const onsErr = document.createElement('small');
    onsErr.id = 'v1438OnslaughtErr'; onsErr.setAttribute('role', 'alert'); onsErr.style.color = 'var(--danger)';
    onsErr.hidden = !chk.errors.onslaught; onsErr.textContent = chk.errors.onslaught || '';
    onsRange.oninput = () => {
      rawOnslaught = String(onsRange.value); draft.onslaughtPct = Number(onsRange.value);
      onsIn.value = rawOnslaught; onsReset.hidden = rawOnslaught === '20';
      updatePreview(); notify('draft');
    };
    onsIn.oninput = () => {
      rawOnslaught = String(onsIn.value);
      const v = validate();
      if (!v.errors.onslaught) { draft.onslaughtPct = v.payload.onslaughtPct; onsRange.value = String(v.payload.onslaughtPct); }
      onsReset.hidden = rawOnslaught.trim() === '20';
      onsErr.hidden = !v.errors.onslaught; onsErr.textContent = v.errors.onslaught || '';
      onsIn.setAttribute('aria-invalid', String(Boolean(v.errors.onslaught)));
      updatePreview(); notify('draft');
    };
    onsTools.append(onsRange, onsIn, onsResetWrap);
    card.append(onsTools, onsErr);

    const onsNote = document.createElement('p');
    onsNote.className = 'muted';
    onsNote.textContent = t.onslaughtHint;
    card.append(onsNote);

    // Details: Free note + separate League Mechanics extras
    const det = document.createElement('details');
    det.id = 'v1438MoreDet';
    det.open = Boolean(detailsOpen);
    det.ontoggle = () => { detailsOpen = det.open; };
    const sum = document.createElement('summary');
    sum.id = 'v1438More';
    sum.textContent = t.more;
    const freeP = document.createElement('p');
    freeP.className = 'muted';
    freeP.textContent = t.freeNote;
    const exTitle = document.createElement('strong');
    exTitle.textContent = t.leaguesExtrasTitle;
    const exP = document.createElement('p');
    exP.className = 'muted';
    const ex = meta?.leaguesExtras;
    exP.textContent = ex?.active ? t.leaguesExtrasLine(ex.shrines || 0, ex.boxes || 0, ex.pack || 0) : t.leaguesExtrasOff;
    det.append(sum, freeP, exTitle, exP);
    card.append(det);

    host.append(card);
    updatePreview();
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
