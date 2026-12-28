// Balance Studio V14-33 Map orbs (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest().
const V14_MAPORBS_I18N = {
  ru: {
    btn: 'Сферы карт',
    title: 'Сферы карт',
    main: 'Повысить ступень',
    second: 'Сменить карту',
    more: 'Подходящие основы',
    on: 'Включить',
    preview: 'Примерить',
    refresh: 'Обновить',
    retry: 'Повторить',
    maxTierLbl: 'Максимальная ступень (2…16)',
    upgradeHint: 'Повышает только чистый обычный опознанный ключ карты на +1 ступень без превращения T16 в особый ключ.',
    horizonHint: 'Меняет только чистую обычную старую именную карту на другую допустимую основу той же ступени. Для общих ключей смена отключена.',
    horizonConfirmTitle: 'Подтверждение нестандартного правила',
    horizonConfirmMsg: 'Включить нестандартную смену старых именных карт Сферой горизонтов? Общие ключи карт по-прежнему не изменяются.',
    horizonConfirmOk: 'Включить',
    horizonConfirmCancel: 'Отмена',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правил',
    availOk: 'Доступно',
    availNo: 'Недоступно',
    thTier: 'Ступень',
    thGeneric: 'Общих ключей',
    thLegacy: 'Старых основ',
    thAlts: 'Альтернатив',
    noAltsTag: '0 альтернатив',
    tiersRegion: 'Доступные основы карт по ступеням',
    errLoad: 'Не удалось загрузить настройки сфер карт.',
    errSave: 'Не удалось сохранить настройки сфер карт.',
    errConflict: 'Настройки изменились в другой вкладке. Обновите раздел и повторите сохранение.',
    errMaxTier: 'Укажите целую ступень от 2 до 16.',
    toastSaved: 'Настройки сфер карт сохранены.',
    previewTitle: 'Предпросмотр правил сфер карт',
    previewOff: 'Раздел выключен: Сфера Предвестника и Сфера горизонтов не активны.',
    previewIdle: 'Раздел включён, но ни одно правило не выбрано.',
    previewUpgrade: t => `Повышение ключей карт: до T${t} включительно.`,
    previewHorizon: 'Смена старых именных карт: включена (общие ключи запрещены).',
    resetAria: 'Вернуть значение 16',
    loading: 'Загрузка каталога карт…',
    noChanges: 'Без изменений',
    note: 'Смена на общий ключ карты отключена. Карта T16 не превращается в особый ключ.',
  },
  en: {
    btn: 'Map orbs',
    title: 'Map orbs',
    main: 'Upgrade tier',
    second: 'Change map',
    more: 'Eligible bases',
    on: 'Enable',
    preview: 'Preview',
    refresh: 'Refresh',
    retry: 'Retry',
    maxTierLbl: 'Maximum tier (2…16)',
    upgradeHint: 'Upgrades only clean normal identified generic map keys by +1 tier. Tier 16 keys never turn into special keys.',
    horizonHint: 'Rerolls only clean normal legacy named maps into another eligible base of the same tier. Blocked on generic map keys.',
    horizonConfirmTitle: 'Confirm non-standard rule',
    horizonConfirmMsg: 'Enable the non-standard Orb of Horizons rule for legacy named maps? Generic map keys remain blocked.',
    horizonConfirmOk: 'Enable',
    horizonConfirmCancel: 'Cancel',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules',
    availOk: 'Available',
    availNo: 'Unavailable',
    thTier: 'Tier',
    thGeneric: 'Generic keys',
    thLegacy: 'Legacy bases',
    thAlts: 'Alternatives',
    noAltsTag: '0 alternatives',
    tiersRegion: 'Eligible map bases by tier',
    errLoad: 'Could not load map orbs settings.',
    errSave: 'Could not save map orbs settings.',
    errConflict: 'Settings changed elsewhere. Refresh this section and try again.',
    errMaxTier: 'Enter a whole tier from 2 to 16.',
    toastSaved: 'Map orbs settings saved.',
    previewTitle: 'Map orbs rule preview',
    previewOff: 'Section disabled: Harbinger\'s Orb and Orb of Horizons are inactive.',
    previewIdle: 'Section enabled, but no rules are active.',
    previewUpgrade: t => `Generic map key upgrades: up to T${t} inclusive.`,
    previewHorizon: 'Legacy named map rerolls: enabled (generic keys blocked).',
    resetAria: 'Reset to 16',
    loading: 'Loading map catalog…',
    noChanges: 'No changes',
    note: 'Orb of Horizons on generic map keys is blocked. Tier 16 keys never turn into special keys.',
  }
};

const v14MapOrbs = (() => {
  const VIEW_KEY = 'v1433';
  const SLUG = 'maporbs';

  let mounted = false;
  let loaded = false;
  let active = false;
  let viewSignal = undefined;
  let localCtrl = null;
  let reqGen = 0;
  let saving = false;
  let loadFailed = false;
  let previewOpen = false;
  let meta = null;

  let draft = { enabled: false, upgrade: false, horizonLegacy: false, maxTier: 16 };
  let last = { enabled: false, upgrade: false, horizonLegacy: false, maxTier: 16 };
  let maxTierRaw = '16';
  let navWired = false;
  const ui = {};

  function cloneDraft(src) {
    return {
      enabled: Boolean(src?.enabled),
      upgrade: Boolean(src?.upgrade),
      horizonLegacy: Boolean(src?.horizonLegacy),
      maxTier: Number.isInteger(Number(src?.maxTier)) ? Number(src.maxTier) : 16,
    };
  }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function L() {
    return V14_MAPORBS_I18N[curLang()] || V14_MAPORBS_I18N.ru;
  }

  function cancelLocalRequest() {
    if (localCtrl) {
      try { localCtrl.abort(); } catch {}
      localCtrl = null;
    }
  }

  function makeLocalSignal() {
    cancelLocalRequest();
    if (typeof AbortController === 'undefined') return viewSignal;
    localCtrl = new AbortController();
    if (viewSignal) {
      if (viewSignal.aborted) localCtrl.abort();
      else if (typeof viewSignal.addEventListener === 'function') {
        const ctrl = localCtrl;
        viewSignal.addEventListener('abort', () => { try { ctrl.abort(); } catch {} }, { once: true });
      }
    }
    return localCtrl.signal;
  }

  function isDirty() {
    return draft.enabled !== last.enabled
      || draft.upgrade !== last.upgrade
      || draft.horizonLegacy !== last.horizonLegacy
      || String(maxTierRaw) !== String(last.maxTier);
  }

  function validateMaxTier() {
    const trimmed = String(maxTierRaw ?? '').trim();
    if (!/^\d+$/.test(trimmed)) return { ok: false, value: null };
    const n = Number(trimmed);
    if (!Number.isInteger(n) || n < 2 || n > 16) return { ok: false, value: null };
    return { ok: true, value: n };
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navWired = true;
    studioNav.register(VIEW_KEY, {
      async save() {
        await saveChanges();
      },
      async discard() {
        draft = cloneDraft(last);
        maxTierRaw = String(last.maxTier);
        paint();
        if (typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
      }
    });
  }

  function notifyChanged() {
    paintDynamic();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
  }

  function paintDynamic() {
    const d = L();
    if (ui.onCb) { ui.onCb.checked = draft.enabled; ui.onCb.disabled = saving; }
    if (ui.upgradeCb) { ui.upgradeCb.checked = draft.upgrade; ui.upgradeCb.disabled = saving; }
    if (ui.horizonCb) { ui.horizonCb.checked = draft.horizonLegacy; ui.horizonCb.disabled = saving; }

    const tierCheck = validateMaxTier();
    if (ui.maxTierIn) {
      if (ui.maxTierIn.value !== maxTierRaw) ui.maxTierIn.value = maxTierRaw;
      ui.maxTierIn.disabled = saving;
      ui.maxTierIn.setAttribute('aria-invalid', String(!tierCheck.ok));
    }
    if (ui.maxTierRange) {
      ui.maxTierRange.disabled = saving;
      if (tierCheck.ok) ui.maxTierRange.value = String(tierCheck.value);
    }
    if (ui.maxTierReset) {
      ui.maxTierReset.hidden = String(maxTierRaw) === '16';
      ui.maxTierReset.setAttribute('aria-label', d.resetAria);
    }
    if (ui.maxTierErr) {
      ui.maxTierErr.hidden = tierCheck.ok;
      ui.maxTierErr.textContent = tierCheck.ok ? '' : d.errMaxTier;
    }

    if (ui.statusBadge) {
      const hasRules = draft.upgrade || draft.horizonLegacy;
      ui.statusBadge.textContent = !draft.enabled ? d.statusOff : hasRules ? d.statusOn : d.statusIdle;
    }
    if (ui.upgradeBadge) {
      ui.upgradeBadge.textContent = meta?.upgradeOrbAvailable === false ? d.availNo : d.availOk;
    }
    if (ui.horizonBadge) {
      ui.horizonBadge.textContent = meta?.horizonOrbAvailable === false ? d.availNo : d.availOk;
    }
    if (ui.previewBox) {
      ui.previewBox.hidden = !previewOpen;
      if (previewOpen) {
        const lines = [];
        if (!draft.enabled) lines.push(d.previewOff);
        else if (!draft.upgrade && !draft.horizonLegacy) lines.push(d.previewIdle);
        else {
          if (draft.upgrade) lines.push(d.previewUpgrade(tierCheck.ok ? tierCheck.value : draft.maxTier));
          if (draft.horizonLegacy) lines.push(d.previewHorizon);
        }
        ui.previewList.replaceChildren(...lines.map(txt => {
          const div = document.createElement('div');
          div.textContent = txt;
          return div;
        }));
      }
    }
  }

  function paintTiers() {
    const d = L();
    if (!ui.tbody) return;
    const tiers = Array.isArray(meta?.tiers) ? meta.tiers : [];
    const rows = [];
    for (const item of tiers) {
      const tr = document.createElement('tr');
      const tdT = document.createElement('td');
      tdT.textContent = 'T' + item.tier;
      const tdG = document.createElement('td');
      tdG.textContent = String(item.generic ?? 0);
      const tdL = document.createElement('td');
      tdL.textContent = String(item.legacy ?? 0);
      const tdA = document.createElement('td');
      const alts = Number(item.horizonAlternatives ?? 0);
      tdA.textContent = alts === 0 ? d.noAltsTag : String(alts);
      tr.append(tdT, tdG, tdL, tdA);
      rows.push(tr);
    }
    ui.tbody.replaceChildren(...rows);
  }

  function paint() {
    const d = L();
    if (!ui.root) return;
    if (ui.titleEl) ui.titleEl.textContent = d.title;
    if (ui.onLbl) ui.onLbl.textContent = d.on;
    if (ui.tryBtn) ui.tryBtn.textContent = d.preview;
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.mainLbl) ui.mainLbl.textContent = d.main;
    if (ui.upgradeHint) ui.upgradeHint.textContent = d.upgradeHint;
    if (ui.secondLbl) ui.secondLbl.textContent = d.second;
    if (ui.horizonHint) ui.horizonHint.textContent = d.horizonHint;
    if (ui.maxTierLbl) ui.maxTierLbl.textContent = d.maxTierLbl;
    if (ui.moreSummary) ui.moreSummary.textContent = d.more;
    if (ui.region) ui.region.setAttribute('aria-label', d.tiersRegion);
    if (ui.thTier) ui.thTier.textContent = d.thTier;
    if (ui.thGeneric) ui.thGeneric.textContent = d.thGeneric;
    if (ui.thLegacy) ui.thLegacy.textContent = d.thLegacy;
    if (ui.thAlts) ui.thAlts.textContent = d.thAlts;
    if (ui.noteEl) ui.noteEl.textContent = d.note;
    if (ui.errBox) {
      ui.errBox.hidden = !loadFailed;
      if (loadFailed) {
        const msg = document.createElement('span');
        msg.textContent = d.errLoad;
        const retry = document.createElement('button');
        retry.type = 'button';
        retry.className = 'btn-sm';
        retry.id = 'v1433RetryBtn';
        retry.textContent = d.retry;
        retry.onclick = () => loadData();
        ui.errBox.replaceChildren(msg, retry);
      }
    }
    paintTiers();
    paintDynamic();
  }

  async function loadData(preserveDraft = false) {
    if (!mounted) return;
    const myGen = ++reqGen;
    const sig = makeLocalSignal();
    loadFailed = false;
    if (ui.statusBadge && !loaded) ui.statusBadge.textContent = L().loading;
    const res = await BS14.getSection(SLUG, {
      query: { lang: curLang() },
      signal: sig,
      isCurrent: () => active && myGen === reqGen,
    });
    if (myGen !== reqGen || sig?.aborted) return;
    if (!res || !res.ok || !res.data || res.data.ok === false) {
      loadFailed = true;
      paint();
      return;
    }
    meta = res.data.meta || null;
    const server = cloneDraft(res.data.config);
    last = cloneDraft(server);
    if (!loaded || (!preserveDraft && !isDirty())) {
      draft = cloneDraft(server);
      maxTierRaw = String(server.maxTier);
      loaded = true;
      if (typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
        studioNav.baseline(VIEW_KEY, () => ({ ...cloneDraft(draft), maxTierRaw: String(maxTierRaw) }));
      }
    }
    paint();
    if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') {
      studioNav.syncUnsavedBar();
    }
  }

  async function saveChanges() {
    if (saving || !loaded) return;
    const d = L();
    const tierCheck = validateMaxTier();
    if (!tierCheck.ok) {
      paintDynamic();
      if (typeof bsToast === 'function') bsToast(d.errMaxTier, 'err');
      return;
    }
    if (draft.horizonLegacy && !last.horizonLegacy && typeof bsConfirm === 'function') {
      const ok = await bsConfirm(d.horizonConfirmMsg, {
        title: d.horizonConfirmTitle,
        okText: d.horizonConfirmOk,
        cancelText: d.horizonConfirmCancel,
      });
      if (!ok) return;
    }

    saving = true;
    paintDynamic();
    try {
      const payload = {
        enabled: Boolean(draft.enabled),
        upgrade: Boolean(draft.upgrade),
        horizonLegacy: Boolean(draft.horizonLegacy),
        maxTier: tierCheck.value,
      };
      const res = await BS14.saveSection(SLUG, payload);
      if (!res || !res.ok || !res.data || res.data.ok === false) {
        const msg = res?.conflict ? d.errConflict : (res?.message || d.errSave);
        if (typeof bsToast === 'function') bsToast(msg, 'err');
        return;
      }
      meta = res.data.meta || meta;
      const accepted = cloneDraft(res.data.config || payload);
      last = cloneDraft(accepted);
      draft = cloneDraft(accepted);
      maxTierRaw = String(accepted.maxTier);
      if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
        studioNav.patchBaseline(VIEW_KEY, { ...accepted, maxTierRaw });
      }
      if (typeof studioNav !== 'undefined' && typeof studioNav.syncUnsavedBar === 'function') {
        studioNav.syncUnsavedBar();
      }
      if (typeof bsToast === 'function') bsToast(d.toastSaved, 'ok');
      paint();
    } finally {
      saving = false;
      paintDynamic();
    }
  }

  function mount(root) {
    if (mounted) return;
    mounted = true;
    ui.root = root;
    wireNav();

    let titleEl = root.querySelector('#v1433Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1433Title';
      titleEl.setAttribute('tabindex', '-1');
      root.append(titleEl);
    }
    ui.titleEl = titleEl;

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';

    const onWrap = document.createElement('label');
    onWrap.style.display = 'inline-flex';
    onWrap.style.alignItems = 'center';
    onWrap.style.gap = '6px';
    const onCb = document.createElement('input');
    onCb.type = 'checkbox';
    onCb.className = 'bs-toggle';
    onCb.id = 'v1433On';
    onCb.onchange = () => { draft.enabled = onCb.checked; notifyChanged(); };
    const onLbl = document.createElement('span');
    onWrap.append(onCb, onLbl);

    const statusBadge = document.createElement('span');
    statusBadge.className = 'badge';
    statusBadge.id = 'v1433Status';
    statusBadge.setAttribute('role', 'status');

    const tryBtn = document.createElement('button');
    tryBtn.type = 'button';
    tryBtn.className = 'btn-sm';
    tryBtn.id = 'v1433TryBtn';
    tryBtn.onclick = () => { previewOpen = !previewOpen; paintDynamic(); };

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1433RefreshBtn';
    refreshBtn.onclick = () => loadData(true);

    topTools.append(onWrap, statusBadge, tryBtn, refreshBtn);

    const errBox = document.createElement('div');
    errBox.className = 'v14-tools warn-banner';
    errBox.id = 'v1433ErrBox';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;

    const grid = document.createElement('div');
    grid.className = 'v14-row';
    grid.style.marginTop = '12px';

    const mainCard = document.createElement('div');
    mainCard.className = 'v14-card';
    const mainTools = document.createElement('div');
    mainTools.className = 'v14-tools';
    const mainWrap = document.createElement('label');
    mainWrap.style.display = 'inline-flex';
    mainWrap.style.alignItems = 'center';
    mainWrap.style.gap = '6px';
    const upgradeCb = document.createElement('input');
    upgradeCb.type = 'checkbox';
    upgradeCb.className = 'bs-toggle';
    upgradeCb.id = 'v1433UpgradeCb';
    upgradeCb.onchange = () => { draft.upgrade = upgradeCb.checked; notifyChanged(); };
    const mainLbl = document.createElement('span');
    mainLbl.id = 'v1433Main';
    mainWrap.append(upgradeCb, mainLbl);
    const upgradeBadge = document.createElement('span');
    upgradeBadge.className = 'badge';
    mainTools.append(mainWrap, upgradeBadge);
    const upgradeHint = document.createElement('div');
    upgradeHint.className = 'field-hint';
    mainCard.append(mainTools, upgradeHint);

    const secondCard = document.createElement('div');
    secondCard.className = 'v14-card';
    const secondTools = document.createElement('div');
    secondTools.className = 'v14-tools';
    const secondWrap = document.createElement('label');
    secondWrap.style.display = 'inline-flex';
    secondWrap.style.alignItems = 'center';
    secondWrap.style.gap = '6px';
    const horizonCb = document.createElement('input');
    horizonCb.type = 'checkbox';
    horizonCb.className = 'bs-toggle';
    horizonCb.id = 'v1433HorizonCb';
    horizonCb.onchange = () => { draft.horizonLegacy = horizonCb.checked; notifyChanged(); };
    const secondLbl = document.createElement('span');
    secondLbl.id = 'v1433Second';
    secondWrap.append(horizonCb, secondLbl);
    const horizonBadge = document.createElement('span');
    horizonBadge.className = 'badge';
    secondTools.append(secondWrap, horizonBadge);
    const horizonHint = document.createElement('div');
    horizonHint.className = 'field-hint';
    secondCard.append(secondTools, horizonHint);

    grid.append(mainCard, secondCard);

    const tierTools = document.createElement('div');
    tierTools.className = 'v14-tools';
    tierTools.style.marginTop = '12px';
    const maxTierLbl = document.createElement('label');
    maxTierLbl.setAttribute('for', 'v1433MaxTier');
    const maxTierRange = document.createElement('input');
    maxTierRange.type = 'range';
    maxTierRange.id = 'v1433MaxTierRange';
    maxTierRange.min = '2';
    maxTierRange.max = '16';
    maxTierRange.step = '1';
    maxTierRange.value = '16';
    const maxTierIn = document.createElement('input');
    maxTierIn.type = 'number';
    maxTierIn.id = 'v1433MaxTier';
    maxTierIn.min = '2';
    maxTierIn.max = '16';
    maxTierIn.step = '1';
    maxTierIn.value = '16';
    maxTierIn.setAttribute('aria-describedby', 'v1433MaxTierErr');
    const resetWrap = document.createElement('span');
    const maxTierReset = document.createElement('button');
    maxTierReset.type = 'button';
    maxTierReset.className = 'btn-sm';
    maxTierReset.id = 'v1433MaxTierReset';
    maxTierReset.textContent = '↺';
    maxTierReset.hidden = true;
    maxTierReset.onclick = () => { maxTierRaw = '16'; draft.maxTier = 16; notifyChanged(); };
    resetWrap.append(maxTierReset);

    maxTierRange.oninput = () => {
      maxTierRaw = String(maxTierRange.value);
      draft.maxTier = Number(maxTierRange.value);
      notifyChanged();
    };
    maxTierIn.oninput = () => {
      maxTierRaw = String(maxTierIn.value);
      const chk = validateMaxTier();
      if (chk.ok) draft.maxTier = chk.value;
      notifyChanged();
    };
    tierTools.append(maxTierLbl, maxTierRange, maxTierIn, resetWrap);

    const maxTierErr = document.createElement('div');
    maxTierErr.id = 'v1433MaxTierErr';
    maxTierErr.className = 'field-hint';
    maxTierErr.setAttribute('role', 'alert');
    maxTierErr.style.color = 'var(--danger)';
    maxTierErr.hidden = true;

    const noteEl = document.createElement('div');
    noteEl.className = 'studio-explainer';
    noteEl.style.marginTop = '8px';

    const previewBox = document.createElement('div');
    previewBox.className = 'v14-card studio-notice';
    previewBox.id = 'v1433PreviewBox';
    previewBox.setAttribute('role', 'status');
    previewBox.style.marginTop = '12px';
    previewBox.hidden = true;
    const previewList = document.createElement('div');
    previewBox.append(previewList);

    const moreDet = document.createElement('details');
    moreDet.id = 'v1433MoreDet';
    moreDet.style.marginTop = '12px';
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1433More';
    moreSummary.style.cursor = 'pointer';
    moreSummary.style.fontWeight = '600';

    const region = document.createElement('div');
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');
    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const hr = document.createElement('tr');
    const thTier = document.createElement('th'); thTier.scope = 'col';
    const thGeneric = document.createElement('th'); thGeneric.scope = 'col';
    const thLegacy = document.createElement('th'); thLegacy.scope = 'col';
    const thAlts = document.createElement('th'); thAlts.scope = 'col';
    hr.append(thTier, thGeneric, thLegacy, thAlts);
    thead.append(hr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1433Rows';
    table.append(thead, tbody);
    region.append(table);
    moreDet.append(moreSummary, region);

    root.append(topTools, errBox, grid, tierTools, maxTierErr, noteEl, previewBox, moreDet);

    ui.onCb = onCb;
    ui.onLbl = onLbl;
    ui.statusBadge = statusBadge;
    ui.tryBtn = tryBtn;
    ui.refreshBtn = refreshBtn;
    ui.errBox = errBox;
    ui.upgradeCb = upgradeCb;
    ui.mainLbl = mainLbl;
    ui.upgradeBadge = upgradeBadge;
    ui.upgradeHint = upgradeHint;
    ui.horizonCb = horizonCb;
    ui.secondLbl = secondLbl;
    ui.horizonBadge = horizonBadge;
    ui.horizonHint = horizonHint;
    ui.maxTierLbl = maxTierLbl;
    ui.maxTierRange = maxTierRange;
    ui.maxTierIn = maxTierIn;
    ui.maxTierReset = maxTierReset;
    ui.maxTierErr = maxTierErr;
    ui.noteEl = noteEl;
    ui.previewBox = previewBox;
    ui.previewList = previewList;
    ui.moreSummary = moreSummary;
    ui.region = region;
    ui.thTier = thTier;
    ui.thGeneric = thGeneric;
    ui.thLegacy = thLegacy;
    ui.thAlts = thAlts;
    ui.tbody = tbody;

    paint();
  }

  function enter(_root, signal) {
    active = true;
    viewSignal = signal;
    loadData(isDirty());
  }

  function localize() {
    if (!mounted) return;
    paint();
    if (active && loaded) loadData(true);
  }

  function leave() {
    active = false;
    cancelLocalRequest();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'crafting',
      key: 'maporbs',
      title: { ru: V14_MAPORBS_I18N.ru.btn, en: V14_MAPORBS_I18N.en.btn },
      desc: { ru: 'Повышение ступени ключей карт и смена старых карт', en: 'Map key tier upgrades and legacy map rerolls' },
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    getState: () => ({ loaded, active, dirty: isDirty(), draft: cloneDraft(draft), meta }),
    isDirty,
    discard: () => {
      draft = cloneDraft(last);
      maxTierRaw = String(last.maxTier);
      paint();
      if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
    },
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14MapOrbs = v14MapOrbs;
