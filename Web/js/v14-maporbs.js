// Balance Studio V14-33 Map orbs (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_MAPORBS_I18N = {
  ru: {
    btn: 'Сферы карт',
    title: 'Сферы карт',
    desc: 'Правила Сферы Предвестника (+1 ступень для ключей карт) и Сферы горизонтов (смена старых именных карт).',
    main: 'Повысить ступень',
    second: 'Сменить карту',
    more: 'Таблица основ T1–T16',
    on: 'Включить',
    refresh: 'Обновить',
    retry: 'Повторить',
    maxTierLbl: 'Максимальная ступень',
    maxTierRange: '2…16',
    upgradeCardDesc: 'Сфера Предвестника повышает чистый обычный опознанный ключ карты на +1 ступень.',
    horizonCardDesc: 'Нестандартное правило для Сферы горизонтов на чистых обычных старых именных картах.',
    upgradeHint: 'Карты T16 никогда не превращаются в особые ключи.',
    horizonHint: 'Для общих ключей карт смена отключена.',
    horizonConfirmTitle: 'Подтверждение нестандартного правила',
    horizonConfirmMsg: 'Включить нестандартную смену старых именных карт Сферой горизонтов? Общие ключи карт по-прежнему не изменяются.',
    horizonConfirmOk: 'Включить',
    horizonConfirmCancel: 'Отмена',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правил',
    availOk: 'Доступно',
    availNo: 'Недоступно',
    availSummaryTitle: 'Сводка доступности',
    availUpgradeLbl: 'Сфера Предвестника',
    availHorizonLbl: 'Сфера горизонтов',
    availGenericLbl: 'Общие ключи карт: смена Сферой горизонтов запрещена',
    liveTitle: 'Живой результат для ступени',
    liveBase: 'База: правило выключено, порог T16',
    sampleTierLbl: 'Пример ступени:',
    liveMetricAvail: 'Доступность сфер',
    liveMetricUpgrade: 'Сфера Предвестника',
    liveMetricHorizon: 'Сфера горизонтов',
    liveAvailText: (u, h) => `Предвестник: ${u} · Горизонты: ${h}`,
    liveOffSub: 'Раздел выключен',
    liveUpgradeOff: 'Не активно',
    liveUpgradeT16: 'T16 остаётся T16 (без особых ключей)',
    liveUpgradeCap: cap => `Ограничено порогом T${cap}`,
    liveUpgradeStep: (from, to) => `T${from} → T${to}`,
    liveHorizonOff: 'Не активно',
    liveHorizonZero: '0 альтернатив для старых карт',
    liveHorizonAlts: n => `${n} допустимых альтернатив`,
    liveHorizonSub: 'Общие ключи всегда защищены',
    tableZeroNote: 'Примечание: значение «0» в столбце альтернатив означает, что на этой ступени нет другой допустимой старой именной карты для смены.',
    thTier: 'Ступень',
    thGeneric: 'Общих ключей',
    thLegacy: 'Старых основ',
    thAlts: 'Альтернатив',
    tiersRegion: 'Доступные основы карт по ступеням T1–T16',
    errLoad: 'Не удалось загрузить настройки сфер карт.',
    errSave: 'Не удалось сохранить настройки сфер карт.',
    errConflict: 'Настройки изменились в другой вкладке. Обновите раздел и повторите сохранение.',
    errMaxTier: 'Укажите целую ступень от 2 до 16.',
    toastSaved: 'Настройки сфер карт сохранены.',
    resetAria: 'Вернуть значение 16',
    loading: 'Загрузка каталога карт…',
    note: 'Смена на общий ключ карты отключена. Карта T16 не превращается в особый ключ.',
  },
  en: {
    btn: 'Map orbs',
    title: 'Map orbs',
    desc: 'Rules for Harbinger\'s Orb (+1 tier on generic map keys) and Orb of Horizons (legacy named map rerolls).',
    main: 'Upgrade tier',
    second: 'Change map',
    more: 'Eligible bases table (T1–T16)',
    on: 'Enable',
    refresh: 'Refresh',
    retry: 'Retry',
    maxTierLbl: 'Maximum tier',
    maxTierRange: '2…16',
    upgradeCardDesc: 'Harbinger\'s Orb upgrades a clean normal identified generic map key by +1 tier.',
    horizonCardDesc: 'Non-standard Orb of Horizons rule for clean normal legacy named maps.',
    upgradeHint: 'Tier 16 keys never turn into special keys.',
    horizonHint: 'Rerolling generic map keys is always blocked.',
    horizonConfirmTitle: 'Confirm non-standard rule',
    horizonConfirmMsg: 'Enable the non-standard Orb of Horizons rule for legacy named maps? Generic map keys remain blocked.',
    horizonConfirmOk: 'Enable',
    horizonConfirmCancel: 'Cancel',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no rules',
    availOk: 'Available',
    availNo: 'Unavailable',
    availSummaryTitle: 'Availability summary',
    availUpgradeLbl: 'Harbinger\'s Orb',
    availHorizonLbl: 'Orb of Horizons',
    availGenericLbl: 'Generic map keys: Orb of Horizons stays blocked',
    liveTitle: 'Live tier outcome',
    liveBase: 'Base: disabled, cap T16',
    sampleTierLbl: 'Sample tier:',
    liveMetricAvail: 'Orb availability',
    liveMetricUpgrade: 'Harbinger\'s Orb',
    liveMetricHorizon: 'Orb of Horizons',
    liveAvailText: (u, h) => `Harbinger: ${u} · Horizons: ${h}`,
    liveOffSub: 'Section disabled',
    liveUpgradeOff: 'Inactive',
    liveUpgradeT16: 'T16 stays T16 (no special keys)',
    liveUpgradeCap: cap => `Capped at T${cap}`,
    liveUpgradeStep: (from, to) => `T${from} → T${to}`,
    liveHorizonOff: 'Inactive',
    liveHorizonZero: '0 alternatives for legacy maps',
    liveHorizonAlts: n => `${n} eligible alternatives`,
    liveHorizonSub: 'Generic keys always blocked',
    tableZeroNote: 'Note: "0" in the Alternatives column means no other eligible legacy named map exists at that tier.',
    thTier: 'Tier',
    thGeneric: 'Generic keys',
    thLegacy: 'Legacy bases',
    thAlts: 'Alternatives',
    tiersRegion: 'Eligible map bases by tier T1–T16',
    errLoad: 'Could not load map orbs settings.',
    errSave: 'Could not save map orbs settings.',
    errConflict: 'Settings changed elsewhere. Refresh this section and try again.',
    errMaxTier: 'Enter a whole tier from 2 to 16.',
    toastSaved: 'Map orbs settings saved.',
    resetAria: 'Reset to 16',
    loading: 'Loading map catalog…',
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
  let meta = null;

  let draft = { enabled: false, upgrade: false, horizonLegacy: false, maxTier: 16 };
  let last = { enabled: false, upgrade: false, horizonLegacy: false, maxTier: 16 };
  let maxTierRaw = '16';
  let sampleTier = 10;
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
    if (!loaded) return false;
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

  function discardDraft() {
    draft = cloneDraft(last);
    maxTierRaw = String(last.maxTier);
    paint();
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') studioNav.refresh(VIEW_KEY);
  }

  function wireNav() {
    if (navWired || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navWired = true;
    studioNav.register(VIEW_KEY, {
      async save() {
        await saveChanges();
      },
      async discard() {
        discardDraft();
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
    const tierCheck = validateMaxTier();
    const hasRules = draft.upgrade || draft.horizonLegacy;

    if (ui.hdr) {
      if (ui.hdr.onInput) {
        ui.hdr.onInput.checked = draft.enabled;
        ui.hdr.onInput.disabled = saving;
      }
      if (!loaded) ui.hdr.setStatus(d.loading, '');
      else if (!draft.enabled) ui.hdr.setStatus(d.statusOff, '');
      else if (hasRules) ui.hdr.setStatus(d.statusOn, 'ok');
      else ui.hdr.setStatus(d.statusIdle, 'warn');
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: tierCheck.ok, saving });
    }

    if (ui.upgradeCb) { ui.upgradeCb.checked = draft.upgrade; ui.upgradeCb.disabled = saving; }
    if (ui.horizonCb) { ui.horizonCb.checked = draft.horizonLegacy; ui.horizonCb.disabled = saving; }

    if (ui.maxTierRow) {
      const syncVal = String(maxTierRaw) === '16' ? '' : String(maxTierRaw);
      ui.maxTierRow.sync(syncVal, tierCheck.ok ? '' : d.errMaxTier, saving);
    }

    const upOk = meta?.upgradeOrbAvailable !== false;
    const hzOk = meta?.horizonOrbAvailable !== false;
    if (ui.availUpgradeItem) {
      ui.availUpgradeItem.className = 'bsu-check-item ' + (upOk ? 'is-ok' : 'is-warn');
      ui.availUpgradeVal.textContent = upOk ? d.availOk : d.availNo;
    }
    if (ui.availHorizonItem) {
      ui.availHorizonItem.className = 'bsu-check-item ' + (hzOk ? 'is-ok' : 'is-warn');
      ui.availHorizonVal.textContent = hzOk ? d.availOk : d.availNo;
    }

    if (ui.mainCard) ui.mainCard.setEditCount((draft.upgrade ? 1 : 0) + (String(maxTierRaw) !== '16' ? 1 : 0));
    if (ui.secondCard) ui.secondCard.setEditCount(draft.horizonLegacy ? 1 : 0);

    // Live summary for selected sample tier
    if (ui.live) {
      const cap = tierCheck.ok ? tierCheck.value : draft.maxTier;
      const tiers = Array.isArray(meta?.tiers) ? meta.tiers : [];
      const row = tiers.find(x => Number(x.tier) === sampleTier) || { tier: sampleTier, generic: 0, legacy: 0, horizonAlternatives: 0 };

      ui.live.setMetric('avail', d.liveAvailText(upOk ? d.availOk : d.availNo, hzOk ? d.availOk : d.availNo), {
        tone: upOk && hzOk ? 'ok' : 'warn',
      });

      if (!draft.enabled || !draft.upgrade) {
        ui.live.setMetric('upgrade', d.liveUpgradeOff, { sub: !draft.enabled ? d.liveOffSub : '' });
      } else if (sampleTier >= 16) {
        ui.live.setMetric('upgrade', d.liveUpgradeT16, { tone: 'accent' });
      } else if (sampleTier >= cap) {
        ui.live.setMetric('upgrade', d.liveUpgradeCap(cap), { tone: 'warn' });
      } else {
        ui.live.setMetric('upgrade', d.liveUpgradeStep(sampleTier, sampleTier + 1), { tone: 'ok' });
      }

      if (!draft.enabled || !draft.horizonLegacy) {
        ui.live.setMetric('horizon', d.liveHorizonOff, { sub: !draft.enabled ? d.liveOffSub : d.liveHorizonSub });
      } else {
        const alts = Number(row.horizonAlternatives ?? 0);
        ui.live.setMetric(
          'horizon',
          alts === 0 ? d.liveHorizonZero : d.liveHorizonAlts(alts),
          { tone: alts > 0 ? 'ok' : 'warn', sub: d.liveHorizonSub }
        );
      }
    }
  }

  function paintTiers() {
    if (!ui.tbody) return;
    const tiers = Array.isArray(meta?.tiers) ? meta.tiers : [];
    const rows = [];
    for (const item of tiers) {
      const tr = document.createElement('tr');
      if (Number(item.tier) === sampleTier) tr.className = 'is-selected';
      const tdT = document.createElement('td');
      tdT.textContent = 'T' + item.tier;
      const tdG = document.createElement('td');
      tdG.textContent = String(item.generic ?? 0);
      const tdL = document.createElement('td');
      tdL.textContent = String(item.legacy ?? 0);
      const tdA = document.createElement('td');
      const alts = Number(item.horizonAlternatives ?? 0);
      tdA.textContent = String(alts);
      if (alts === 0) tdA.className = 'muted';
      tr.append(tdT, tdG, tdL, tdA);
      rows.push(tr);
    }
    ui.tbody.replaceChildren(...rows);
  }

  function paint() {
    const d = L();
    if (!ui.root) return;
    if (ui.hdr) ui.hdr.localize({ title: d.title, desc: d.desc, enable: d.on });
    if (ui.refreshBtn) ui.refreshBtn.textContent = d.refresh;
    if (ui.live) {
      ui.live.localize({
        title: d.liveTitle,
        baseNote: d.liveBase,
        labels: {
          avail: d.liveMetricAvail,
          upgrade: d.liveMetricUpgrade,
          horizon: d.liveMetricHorizon,
        },
      });
    }
    if (ui.sampleTierLbl) ui.sampleTierLbl.textContent = d.sampleTierLbl;
    if (ui.errNotice) {
      ui.errNotice.set(d.errLoad, loadFailed, 'danger');
      if (ui.errNotice.actionBtn) ui.errNotice.actionBtn.textContent = d.retry;
    }
    if (ui.mainCard) ui.mainCard.setHeader(d.main, d.upgradeCardDesc);
    if (ui.secondCard) ui.secondCard.setHeader(d.second, d.horizonCardDesc);
    if (ui.mainLbl) ui.mainLbl.textContent = d.main;
    if (ui.upgradeHint) ui.upgradeHint.textContent = d.upgradeHint;
    if (ui.secondLbl) ui.secondLbl.textContent = d.second;
    if (ui.horizonHint) ui.horizonHint.textContent = d.horizonHint;
    if (ui.maxTierRow) {
      ui.maxTierRow.localize({
        label: d.maxTierLbl,
        rangeText: d.maxTierRange,
        resetAria: d.resetAria,
      });
    }
    if (ui.availTitle) ui.availTitle.textContent = d.availSummaryTitle;
    if (ui.availUpgradeLbl) ui.availUpgradeLbl.textContent = d.availUpgradeLbl;
    if (ui.availHorizonLbl) ui.availHorizonLbl.textContent = d.availHorizonLbl;
    if (ui.availGenericLbl) ui.availGenericLbl.textContent = d.availGenericLbl;
    if (ui.moreSummary) ui.moreSummary.textContent = d.more;
    if (ui.tableZeroNote) ui.tableZeroNote.set(d.tableZeroNote, true, 'info');
    if (ui.region) ui.region.setAttribute('aria-label', d.tiersRegion);
    if (ui.thTier) ui.thTier.textContent = d.thTier;
    if (ui.thGeneric) ui.thGeneric.textContent = d.thGeneric;
    if (ui.thLegacy) ui.thLegacy.textContent = d.thLegacy;
    if (ui.thAlts) ui.thAlts.textContent = d.thAlts;

    paintTiers();
    paintDynamic();
  }

  async function loadData(preserveDraft = false) {
    if (!mounted) return;
    const myGen = ++reqGen;
    const sig = makeLocalSignal();
    loadFailed = false;
    if (ui.hdr && !loaded) ui.hdr.setStatus(L().loading, '');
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

    const titleEl = root.querySelector('#v1433Title');
    root.classList.add('bsu-sheet');

    const refreshBtn = document.createElement('button');
    refreshBtn.type = 'button';
    refreshBtn.className = 'btn-sm';
    refreshBtn.id = 'v1433RefreshBtn';
    refreshBtn.onclick = () => loadData(true);

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1433',
      titleEl,
      titleId: 'v1433Title',
      statusId: 'v1433Status',
      onId: 'v1433On',
      extraActions: [refreshBtn],
      onToggle: checked => { draft.enabled = checked; notifyChanged(); },
      onSave: () => saveChanges(),
      onDiscard: () => discardDraft(),
    });

    const sampleWrap = document.createElement('label');
    sampleWrap.className = 'bsu-inline-group';
    const sampleTierLbl = document.createElement('span');
    sampleTierLbl.className = 'muted';
    const sampleSel = document.createElement('select');
    sampleSel.id = 'v1433SampleTier';
    for (let t = 1; t <= 16; t++) {
      const opt = document.createElement('option');
      opt.value = String(t);
      opt.textContent = 'T' + t;
      if (t === sampleTier) opt.selected = true;
      sampleSel.append(opt);
    }
    sampleSel.onchange = () => {
      sampleTier = Number(sampleSel.value) || 1;
      paintTiers();
      paintDynamic();
    };
    sampleWrap.append(sampleTierLbl, sampleSel);

    const live = BSUI.createLiveSummary({
      id: 'v1433LiveSummary',
      cols: 3,
      controls: [sampleWrap],
      items: [
        { key: 'avail' },
        { key: 'upgrade' },
        { key: 'horizon' },
      ],
    });

    const errNotice = BSUI.createNotice({
      id: 'v1433ErrBox',
      tone: 'danger',
      role: 'alert',
      hidden: true,
      retryId: 'v1433RetryBtn',
      onAction: () => loadData(true),
    });

    const grid = BSUI.createGroupGrid();

    // Left card: Upgrade tier (Harbinger's Orb)
    const mainCard = BSUI.createGroupCard({ id: 'v1433MainCard' });
    const mainWrap = document.createElement('label');
    mainWrap.className = 'bsu-toggle-pill';
    const upgradeCb = document.createElement('input');
    upgradeCb.type = 'checkbox';
    upgradeCb.className = 'bs-toggle';
    upgradeCb.id = 'v1433UpgradeCb';
    upgradeCb.onchange = () => { draft.upgrade = upgradeCb.checked; notifyChanged(); };
    const mainLbl = document.createElement('span');
    mainLbl.id = 'v1433Main';
    mainWrap.append(upgradeCb, mainLbl);

    const maxTierRow = BSUI.createParamRow({
      inputId: 'v1433MaxTier',
      rangeId: 'v1433MaxTierRange',
      errId: 'v1433MaxTierErr',
      min: 2,
      max: 16,
      step: 1,
      baseValue: 16,
      defaultSlider: 16,
      unit: '',
      onChange: raw => {
        maxTierRaw = raw === '' ? '16' : String(raw);
        const chk = validateMaxTier();
        if (chk.ok) draft.maxTier = chk.value;
        notifyChanged();
      },
    });

    const upgradeHint = document.createElement('small');
    upgradeHint.className = 'bsu-param-hint';
    mainCard.body.append(mainWrap, maxTierRow.el, upgradeHint);

    // Right card: Change map (Orb of Horizons) + Unified availability checklist
    const secondCard = BSUI.createGroupCard({ id: 'v1433SecondCard' });
    const secondWrap = document.createElement('label');
    secondWrap.className = 'bsu-toggle-pill';
    const horizonCb = document.createElement('input');
    horizonCb.type = 'checkbox';
    horizonCb.className = 'bs-toggle';
    horizonCb.id = 'v1433HorizonCb';
    horizonCb.onchange = () => { draft.horizonLegacy = horizonCb.checked; notifyChanged(); };
    const secondLbl = document.createElement('span');
    secondLbl.id = 'v1433Second';
    secondWrap.append(horizonCb, secondLbl);

    const horizonHint = document.createElement('small');
    horizonHint.className = 'bsu-param-hint';

    const availTitle = document.createElement('strong');
    availTitle.className = 'bsu-param-lbl';
    const availList = document.createElement('div');
    availList.className = 'bsu-checklist';

    const availUpgradeItem = document.createElement('div');
    availUpgradeItem.className = 'bsu-check-item';
    const availUpgradeLbl = document.createElement('span');
    const availUpgradeVal = document.createElement('span');
    availUpgradeVal.className = 'badge';
    availUpgradeItem.append(availUpgradeLbl, availUpgradeVal);

    const availHorizonItem = document.createElement('div');
    availHorizonItem.className = 'bsu-check-item';
    const availHorizonLbl = document.createElement('span');
    const availHorizonVal = document.createElement('span');
    availHorizonVal.className = 'badge';
    availHorizonItem.append(availHorizonLbl, availHorizonVal);

    const availGenericItem = document.createElement('div');
    availGenericItem.className = 'bsu-check-item is-ok';
    const availGenericLbl = document.createElement('span');
    availGenericItem.append(availGenericLbl);

    availList.append(availUpgradeItem, availHorizonItem, availGenericItem);
    secondCard.body.append(secondWrap, horizonHint, availTitle, availList);

    grid.append(mainCard.el, secondCard.el);

    // Full T1–T16 table on demand, explaining 0 alternatives ONCE
    const moreDet = document.createElement('details');
    moreDet.className = 'bsu-details';
    moreDet.id = 'v1433MoreDet';
    const moreSummary = document.createElement('summary');
    moreSummary.id = 'v1433More';

    const tableZeroNote = BSUI.createNotice({ id: 'v1433ZeroNote', tone: 'info' });

    const region = document.createElement('div');
    region.className = 'bsu-table-card';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');
    const table = document.createElement('table');
    table.className = 'bsu-table';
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
    moreDet.append(moreSummary, tableZeroNote.el, region);

    root.replaceChildren(hdr.el, live.el, errNotice.el, grid, moreDet);

    Object.assign(ui, {
      hdr, refreshBtn, live, sampleTierLbl, sampleSel, errNotice,
      mainCard, secondCard, upgradeCb, mainLbl, upgradeHint, maxTierRow,
      horizonCb, secondLbl, horizonHint,
      availTitle, availUpgradeItem, availUpgradeLbl, availUpgradeVal,
      availHorizonItem, availHorizonLbl, availHorizonVal, availGenericLbl,
      moreDet, moreSummary, tableZeroNote, region, thTier, thGeneric, thLegacy, thAlts, tbody,
    });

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
    discard: discardDraft,
    save: saveChanges,
  };
})();

if (typeof window !== 'undefined') window.v14MapOrbs = v14MapOrbs;
