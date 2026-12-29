// Balance Studio V14-13 Kingsmarch (Settlers), Wildwood & Shrine Evolution Hub tabs (7075 Admin only).
// Pure DOM API only, built on BSUI + v14Modules shared v14.modules bsSync domain.
const V14_SETTLERS_I18N = {
  ru: {
    btn: 'Кингсмарш, Дикий лес и эволюция',
    title: 'Кингсмарш, Дикий лес и эволюция',
    main: 'Город',
    mainDesc: 'Золото, зарплаты, добыча, плавка и фермы Кингсмарша.',
    second: 'Дикий лес',
    secondDesc: 'Нативный шанс появления, минимальный уровень локации, огоньки и свет.',
    third: 'Эволюция святилища',
    thirdDesc: 'Коэффициент снижения шанса повторной эволюции святилища в текущей области.',
    more: 'Карты и отдых',
    moreDesc: 'Зачистка карт наёмниками, поиск руды, засады и симуляция в оффлайне.',
    resourcesGroup: 'Ресурсы и порт',
    resourcesDesc: 'Распыление, выход пыли и морские рейсы.',
    settlersNote: 'Изменения применяются в пользовательском слое модуля Кингсмарш. Смена настроек не перематывает активный рейс.',
    wildwoodNote: 'Нативные настройки модуля Дикого леса. Они независимы от отдельного режима Бедствия.',
    shrineNote: 'Коэффициент снижения шанса эволюции святилища в текущей области. Рост значения ускоряет снижение. Вступает в силу после перезагрузки модуля или перезапуска.',
    shrineLiveTitle: 'Пример эволюции святилища',
    shrineLiveBase: 'Базовый шанс 10% · после 1 срабатывания',
    shrineLiveColCoef: 'Коэффициент снижения',
    shrineLiveColNext: 'Следующий шанс',
    shrineExample: (coef, nextPct) => `Пример: при базовом шансе 10% после одного успешного срабатывания и коэффициенте ${coef} следующий шанс составит ${nextPct}%.`,
    fieldBase: val => `База: ${val}`,
    inheritState: 'Наследование',
    inheritPh: val => `По умолчанию (${val})`,
    resetFieldAria: lbl => `Сбросить поле «${lbl}»`,
    errRange: (min, max, step) => `Введите число от ${min} до ${max} (шаг ${step}) или оставьте пустым.`,
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    s_goldBurnRateMultiplier: 'Расход золота',
    s_wageMultiplier: 'Зарплаты',
    s_miningSpeedMultiplier: 'Добыча руды',
    s_smeltingSpeedMultiplier: 'Выплавка',
    s_farmingSpeedMultiplier: 'Скорость земледелия',
    s_cropYieldMultiplier: 'Урожай',
    s_disenchantingSpeedMultiplier: 'Распыление',
    s_dustYieldMultiplier: 'Выход пыли',
    s_shippingSpeedMultiplier: 'Скорость доставки',
    s_shippingRiskMultiplier: 'Риск рейса',
    s_shippingRewardMultiplier: 'Награды рейса',
    s_mappingSpeedMultiplier: 'Скорость зачистки',
    s_mappingDeathChanceMultiplier: 'Риск гибели',
    s_oreFoundMultiplier: 'Найденная руда',
    s_bossAmbushChanceMultiplier: 'Риск засады',
    s_offlineCatchupEnabled: 'Работа в отсутствие игрока',
    w_spawnChancePct: 'Шанс появления леса',
    w_minAreaLevel: 'Мин. уровень области',
    w_wispYieldMultiplier: 'Число огоньков',
    w_fuelMultiplier: 'Запас света',
    sh_evolutionDecline: 'Снижение шанса эволюции',
  },
  en: {
    btn: 'Kingsmarch, Wildwood and evolution',
    title: 'Kingsmarch, Wildwood and evolution',
    main: 'Town',
    mainDesc: 'Gold burn, worker wages, mining, smelting, and farming in Kingsmarch.',
    second: 'Wildwood',
    secondDesc: 'Native spawn chance, minimum area level, wisp yield, and light fuel.',
    third: 'Shrine evolution',
    thirdDesc: 'Diminishing-returns coefficient for repeated shrine evolution within an area.',
    more: 'Maps and downtime',
    moreDesc: 'Map runners, ore discovery, boss ambush risk, and offline catch-up.',
    resourcesGroup: 'Resources and port',
    resourcesDesc: 'Disenchanting, Thaumaturgic Dust yield, and shipping voyages.',
    settlersNote: 'Changes are stored in the Kingsmarch user module layer. Updating settings does not fast-forward an active voyage.',
    wildwoodNote: 'Native Wildwood module settings. These remain independent from the separate Affliction mode.',
    shrineNote: 'Local diminishing-returns coefficient for Shrine evolution within an area. Higher values accelerate decline. Takes effect after module reload or server restart.',
    shrineLiveTitle: 'Shrine evolution example',
    shrineLiveBase: '10% base chance · after 1 upgrade',
    shrineLiveColCoef: 'Decline coefficient',
    shrineLiveColNext: 'Next chance',
    shrineExample: (coef, nextPct) => `Example: from a 10% base chance, after one successful upgrade at coefficient ${coef}, the next chance is ${nextPct}%.`,
    fieldBase: val => `Base: ${val}`,
    inheritState: 'Inherited',
    inheritPh: val => `Default (${val})`,
    resetFieldAria: lbl => `Reset "${lbl}"`,
    errRange: (min, max, step) => `Enter a number from ${min} to ${max} (step ${step}) or leave blank.`,
    errInt: (min, max) => `Enter a whole number from ${min} to ${max} or leave blank.`,
    s_goldBurnRateMultiplier: 'Gold burn rate',
    s_wageMultiplier: 'Worker wages',
    s_miningSpeedMultiplier: 'Mining speed',
    s_smeltingSpeedMultiplier: 'Smelting speed',
    s_farmingSpeedMultiplier: 'Farming speed',
    s_cropYieldMultiplier: 'Crop yield',
    s_disenchantingSpeedMultiplier: 'Disenchanting speed',
    s_dustYieldMultiplier: 'Thaumaturgic Dust yield',
    s_shippingSpeedMultiplier: 'Shipping speed',
    s_shippingRiskMultiplier: 'Shipping risk',
    s_shippingRewardMultiplier: 'Shipping rewards',
    s_mappingSpeedMultiplier: 'Map runner speed',
    s_mappingDeathChanceMultiplier: 'Map runner death chance',
    s_oreFoundMultiplier: 'Ore found',
    s_bossAmbushChanceMultiplier: 'Boss ambush chance',
    s_offlineCatchupEnabled: 'Offline catch-up simulation',
    w_spawnChancePct: 'Viridian Wildwood spawn chance',
    w_minAreaLevel: 'Minimum map area level',
    w_wispYieldMultiplier: 'Wildwood wisp yield',
    w_fuelMultiplier: 'Sacred Wisp light fuel',
    sh_evolutionDecline: 'Decline per success',
  }
};

const v14Settlers = (() => {
  const SETTLERS_FIELDS = [
    { key: 'goldBurnRateMultiplier', i18n: 's_goldBurnRateMultiplier', type: 'number', def: 1, min: 0, max: 100, step: 0.1, unit: '×', group: 'town' },
    { key: 'wageMultiplier', i18n: 's_wageMultiplier', type: 'number', def: 1, min: 0, max: 100, step: 0.1, unit: '×', group: 'town' },
    { key: 'miningSpeedMultiplier', i18n: 's_miningSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'town' },
    { key: 'smeltingSpeedMultiplier', i18n: 's_smeltingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'town' },
    { key: 'farmingSpeedMultiplier', i18n: 's_farmingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'town' },
    { key: 'cropYieldMultiplier', i18n: 's_cropYieldMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'town' },
    { key: 'disenchantingSpeedMultiplier', i18n: 's_disenchantingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'resources' },
    { key: 'dustYieldMultiplier', i18n: 's_dustYieldMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'resources' },
    { key: 'shippingSpeedMultiplier', i18n: 's_shippingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'resources' },
    { key: 'shippingRiskMultiplier', i18n: 's_shippingRiskMultiplier', type: 'number', def: 1, min: 0, max: 10, step: 0.1, unit: '×', group: 'resources' },
    { key: 'shippingRewardMultiplier', i18n: 's_shippingRewardMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'resources' },
    { key: 'mappingSpeedMultiplier', i18n: 's_mappingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'maps' },
    { key: 'mappingDeathChanceMultiplier', i18n: 's_mappingDeathChanceMultiplier', type: 'number', def: 1, min: 0, max: 10, step: 0.1, unit: '×', group: 'maps' },
    { key: 'oreFoundMultiplier', i18n: 's_oreFoundMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, unit: '×', group: 'maps' },
    { key: 'bossAmbushChanceMultiplier', i18n: 's_bossAmbushChanceMultiplier', type: 'number', def: 1, min: 0, max: 10, step: 0.1, unit: '×', group: 'maps' },
    { key: 'offlineCatchupEnabled', i18n: 's_offlineCatchupEnabled', type: 'bool', def: true, group: 'maps' },
  ];

  const WILDWOOD_FIELDS = [
    { key: 'spawnChancePct', i18n: 'w_spawnChancePct', type: 'integer', def: 8, min: 0, max: 100, step: 1, unit: '%', group: 'wildwood' },
    { key: 'minAreaLevel', i18n: 'w_minAreaLevel', type: 'integer', def: 83, min: 1, max: 100, step: 1, unit: '', group: 'wildwood' },
    { key: 'wispYieldMultiplier', i18n: 'w_wispYieldMultiplier', type: 'number', def: 1, min: 0.1, max: 10, step: 0.1, unit: '×', group: 'wildwood' },
    { key: 'fuelMultiplier', i18n: 'w_fuelMultiplier', type: 'number', def: 1, min: 0.1, max: 10, step: 0.1, unit: '×', group: 'wildwood' },
  ];

  const SHRINES_FIELDS = [
    { key: 'evolutionDeclinePerSuccessPermyriad', i18n: 'sh_evolutionDecline', type: 'integer', def: 100, min: 1, max: 10000, step: 1, unit: '', group: 'evolution' },
  ];

  const FIELDS_BY_MODULE = {
    Settlers: SETTLERS_FIELDS,
    Wildwood: WILDWOOD_FIELDS,
    Shrines: SHRINES_FIELDS,
  };

  function stText() {
    const l = typeof v14Modules !== 'undefined' ? v14Modules.curLang() : (typeof lang === 'string' ? lang : 'ru');
    return V14_SETTLERS_I18N[l] || V14_SETTLERS_I18N.ru;
  }

  function parseNumericField(spec, rawVal) {
    if (rawVal === null || rawVal === undefined) return { ok: true, value: null };
    const s = String(rawVal).trim().replace(',', '.');
    if (s === '') return { ok: true, value: null };
    if (spec.type === 'integer') {
      if (!/^-?\d+$/.test(s)) return { ok: false, error: stText().errInt(spec.min, spec.max) };
      const iv = Number(s);
      if (!Number.isInteger(iv) || iv < spec.min || iv > spec.max) {
        return { ok: false, error: stText().errInt(spec.min, spec.max) };
      }
      return { ok: true, value: iv };
    }
    if (!/^-?\d+(?:\.\d+)?$/.test(s)) return { ok: false, error: stText().errRange(spec.min, spec.max, spec.step) };
    const dv = Number(s);
    if (!Number.isFinite(dv) || dv < spec.min || dv > spec.max) {
      return { ok: false, error: stText().errRange(spec.min, spec.max, spec.step) };
    }
    if (spec.step && spec.step > 0) {
      const steps = (dv - spec.min) / spec.step;
      if (Math.abs(steps - Math.round(steps)) > 1e-6) {
        return { ok: false, error: stText().errRange(spec.min, spec.max, spec.step) };
      }
    }
    return { ok: true, value: Math.round(dv * 10000) / 10000 };
  }

  function validateModuleDraft(moduleId, st) {
    const specs = FIELDS_BY_MODULE[moduleId] || [];
    const changes = {};
    for (const spec of specs) {
      const raw = st.draft[spec.key];
      const sv = st.saved[spec.key] ?? null;
      const baseVal = st.base[spec.key] !== undefined ? st.base[spec.key] : spec.def;

      if (spec.type === 'bool') {
        const eff = raw === null || raw === undefined ? null : Boolean(raw);
        const normalized = (eff !== null && eff === Boolean(baseVal) && sv === null) ? null : eff;
        if (!v14Modules.sameDraftValue(sv, normalized)) {
          changes[spec.key] = normalized;
        }
        continue;
      }

      const parsed = parseNumericField(spec, raw);
      if (!parsed.ok) return { ok: false, error: parsed.error };
      const normalized = (parsed.value !== null && v14Modules.sameDraftValue(parsed.value, baseVal) && sv === null)
        ? null
        : parsed.value;
      if (!v14Modules.sameDraftValue(sv, normalized)) {
        changes[spec.key] = normalized;
      }
    }
    return { ok: true, changes };
  }

  if (typeof v14Modules !== 'undefined') {
    for (const [modId, specs] of Object.entries(FIELDS_BY_MODULE)) {
      const labels = {};
      for (const spec of specs) {
        labels[spec.key] = {
          ru: V14_SETTLERS_I18N.ru[spec.i18n],
          en: V14_SETTLERS_I18N.en[spec.i18n],
        };
      }
      v14Modules.registerFieldLabels(modId, labels);
      v14Modules.registerValidator(modId, st => validateModuleDraft(modId, st));
    }
  }

  function countGroupEdits(specs, st) {
    let n = 0;
    for (const spec of specs) {
      const v = st.draft[spec.key];
      if (v === null || v === undefined || v === '') continue;
      const baseVal = st.base[spec.key] !== undefined ? st.base[spec.key] : spec.def;
      if (!v14Modules.sameDraftValue(v, baseVal)) n++;
    }
    return n;
  }

  function buildFieldCell(moduleId, spec, st, onChanged) {
    const stT = stText();
    const mT = v14Modules.mt();
    const ti = v14Modules.timingDisplay(st.applies);
    const labelText = stT[spec.i18n] || spec.key;
    const baseVal = st.base[spec.key] !== undefined ? st.base[spec.key] : spec.def;
    const inputId = `v1413_${moduleId}_${spec.key}`;
    const errId = `${inputId}_err`;

    if (spec.type === 'bool') {
      const row = BSUI.el('div', 'bsu-param-row');
      const curRaw = st.draft[spec.key];
      const curBool = curRaw === null || curRaw === undefined ? Boolean(baseVal) : Boolean(curRaw);
      const isMod = curRaw !== null && curRaw !== undefined && Boolean(curRaw) !== Boolean(baseVal);
      if (isMod) row.classList.add('is-modified');

      const top = BSUI.el('div', 'bsu-param-top');
      const names = BSUI.el('div', 'bsu-param-name-group');
      const lbl = BSUI.el('label', 'bsu-param-lbl', labelText);
      lbl.setAttribute('for', inputId);
      const basePill = BSUI.el('span', 'bsu-base-pill', stT.fieldBase(baseVal ? mT.valEnabled : mT.valDisabled));
      const timingPill = BSUI.el('span', ti.cls, ti.text);
      names.append(lbl, basePill, timingPill);
      top.append(names);

      const ctrl = BSUI.el('div', 'bsu-inline-bar');
      const chk = document.createElement('input');
      chk.id = inputId;
      chk.type = 'checkbox';
      chk.className = 'bs-toggle';
      chk.checked = curBool;

      const resetBtn = BSUI.el('button', 'bsu-reset-btn' + (isMod ? ' is-active' : ''), '↺');
      resetBtn.type = 'button';
      resetBtn.setAttribute('aria-label', stT.resetFieldAria(labelText));
      resetBtn.title = stT.resetFieldAria(labelText);
      resetBtn.disabled = !isMod;

      chk.onchange = () => {
        const nextVal = chk.checked === Boolean(baseVal) ? null : chk.checked;
        v14Modules.setDraftField(moduleId, spec.key, nextVal);
        const mod = nextVal !== null;
        resetBtn.disabled = !mod;
        resetBtn.classList.toggle('is-active', mod);
        row.classList.toggle('is-modified', mod);
        if (typeof onChanged === 'function') onChanged();
      };
      resetBtn.onclick = () => {
        chk.checked = Boolean(baseVal);
        resetBtn.disabled = true;
        resetBtn.classList.remove('is-active');
        row.classList.remove('is-modified');
        v14Modules.resetDraftField(moduleId, spec.key);
        if (typeof onChanged === 'function') onChanged();
      };

      ctrl.append(chk, resetBtn);
      row.append(top, ctrl);
      return row;
    }

    const curRaw = st.draft[spec.key];
    const initStr = curRaw === null || curRaw === undefined ? '' : String(curRaw);
    const initCheck = parseNumericField(spec, initStr);

    const row = BSUI.createParamRow({
      inputId,
      errId,
      fieldKey: spec.key,
      baseValue: null,
      defaultSlider: Number(baseVal),
      slider: false,
      min: spec.min,
      max: spec.max,
      step: spec.step,
      unit: spec.unit || '',
      timingText: ti.text,
      emptyPlaceholder: stT.inheritPh(baseVal),
      emptyStateText: stT.inheritState,
      onChange: rawStr => {
        const trimmed = String(rawStr ?? '').trim();
        const res = parseNumericField(spec, trimmed);
        v14Modules.setDraftField(moduleId, spec.key, trimmed === '' ? null : trimmed);
        row.sync(trimmed, res.ok ? '' : res.error, false);
        if (typeof onChanged === 'function') onChanged();
      },
    });
    if (row.timingPill) row.timingPill.className = ti.cls;
    row.localize({
      label: labelText,
      baseText: stT.fieldBase(spec.unit ? `${baseVal}${spec.unit}` : baseVal),
      rangeText: `${spec.min}–${spec.max}${spec.unit || ''}`,
      resetAria: stT.resetFieldAria(labelText),
    });
    row.sync(initStr, initCheck.ok ? '' : initCheck.error, false);
    return row.el;
  }

  function renderModuleShell(host, tokenCheck, opts) {
    if (!host || typeof v14Modules === 'undefined') return;
    const { moduleId, cardId, titleId, titleTextFn, noteTextFn, buildBody } = opts;
    const isValid = () => host.isConnected && (!tokenCheck || tokenCheck());

    const paint = () => {
      if (!isValid()) return;
      const mT = v14Modules.mt();
      const st = v14Modules.getModuleState(moduleId);
      if (!st) return;

      const sheet = BSUI.el('div', 'bsu-sheet');
      sheet.id = cardId;
      sheet.setAttribute('aria-labelledby', titleId);

      const compareBtn = BSUI.el('button', 'btn-sm primary', mT.compare);
      compareBtn.id = `${cardId}Compare`;
      compareBtn.type = 'button';

      const refreshBtn = BSUI.el('button', 'btn-sm', mT.refresh);
      refreshBtn.id = `${cardId}Refresh`;
      refreshBtn.type = 'button';
      refreshBtn.onclick = async () => {
        await v14Modules.loadModule(moduleId, { keepDraft: true });
        paint();
      };

      const extraActions = [compareBtn, refreshBtn];
      if (st.previousValues) {
        const prevBtn = BSUI.el('button', 'btn-sm', mT.restorePrev);
        prevBtn.id = `${cardId}RestorePrev`;
        prevBtn.type = 'button';
        prevBtn.onclick = () => {
          v14Modules.loadPreviousIntoDraft(moduleId);
          paint();
        };
        extraActions.push(prevBtn);
      }

      const badges = [{ id: `${cardId}TimingBadge`, className: 'bsu-scope-badge' }];
      if (!st.writable) badges.push({ id: `${cardId}ReadOnlyBadge`, className: 'bsu-scope-badge' });

      const hdr = BSUI.createEditorHeader({
        prefix: cardId,
        titleId,
        statusId: `${cardId}Status`,
        showEnable: false,
        showSaveActions: false,
        badges,
        extraActions,
      });
      hdr.localize({ title: titleTextFn(), desc: noteTextFn() });
      const si = v14Modules.statusDisplay(st.status);
      hdr.setStatus(si.text, si.tone);
      const ti = v14Modules.timingDisplay(st.applies);
      if (hdr.scopeBadges[0]) hdr.scopeBadges[0].textContent = ti.text;
      if (!st.writable && hdr.scopeBadges[1]) hdr.scopeBadges[1].textContent = mT.readOnlyBadge;
      sheet.append(hdr.el);

      if (st.error) {
        const errN = BSUI.createNotice({
          tone: 'danger',
          role: 'alert',
          retryId: `${cardId}Retry`,
          onAction: async () => {
            await v14Modules.loadModule(moduleId, { keepDraft: true });
            paint();
          },
        });
        errN.set(st.errorMessage || mT.errLoad, true);
        if (errN.actionBtn) errN.actionBtn.textContent = mT.retry;
        sheet.append(errN.el);
      }

      if (st.external) {
        const ext = BSUI.createNotice({ tone: 'warn', role: 'status' });
        ext.set(mT.externalWarn, true);
        sheet.append(ext.el);
      }

      if (!st.writable) {
        const ro = BSUI.createNotice({ tone: 'info', role: 'status' });
        ro.set(mT.readOnlyInfo, true);
        sheet.append(ro.el);
      }

      const diffBox = BSUI.el('div', 'bsu-table-card');
      diffBox.id = `${cardId}DiffBox`;

      const onFieldChanged = () => {
        v14Modules.renderDiffBox(diffBox, moduleId, () => paint());
      };

      const bodyNode = buildBody(st, onFieldChanged);
      sheet.append(bodyNode);

      v14Modules.renderDiffBox(diffBox, moduleId, () => paint());
      sheet.append(diffBox);

      compareBtn.onclick = async () => {
        compareBtn.disabled = true;
        await v14Modules.requestPreview(moduleId);
        compareBtn.disabled = false;
        if (!isValid()) return;
        v14Modules.renderDiffBox(diffBox, moduleId, () => paint());
      };

      host.replaceChildren(sheet);
    };

    paint();
    const st = v14Modules.getModuleState(moduleId);
    if (st && !st.loaded && !st.loading) {
      v14Modules.loadModule(moduleId, { keepDraft: true }).then(() => {
        if (isValid()) paint();
      });
    }
  }

  function renderSettlersTab(host, tokenCheck) {
    renderModuleShell(host, tokenCheck, {
      moduleId: 'Settlers',
      cardId: 'v1413',
      titleId: 'v1413Title',
      titleTextFn: () => stText().title,
      noteTextFn: () => stText().settlersNote,
      buildBody: (st, onChanged) => {
        const stT = stText();
        const grid = BSUI.createGroupGrid();

        const townSpecs = SETTLERS_FIELDS.filter(f => f.group === 'town');
        const resSpecs = SETTLERS_FIELDS.filter(f => f.group === 'resources');
        const mapSpecs = SETTLERS_FIELDS.filter(f => f.group === 'maps');

        const townCard = BSUI.createGroupCard({ id: 'v1413TownCard', titleId: 'v1413Main' });
        townCard.setHeader(stT.main, stT.mainDesc);
        const resCard = BSUI.createGroupCard({ id: 'v1413ResourcesCard', titleId: 'v1413Resources' });
        resCard.setHeader(stT.resourcesGroup, stT.resourcesDesc);
        const mapsCard = BSUI.createGroupCard({ id: 'v1413MapsCard', titleId: 'v1413More', fullWidth: true });
        mapsCard.setHeader(stT.more, stT.moreDesc);

        const refreshCounts = () => {
          townCard.setEditCount(countGroupEdits(townSpecs, st));
          resCard.setEditCount(countGroupEdits(resSpecs, st));
          mapsCard.setEditCount(countGroupEdits(mapSpecs, st));
          onChanged();
        };

        for (const spec of townSpecs) townCard.body.append(buildFieldCell('Settlers', spec, st, refreshCounts));
        for (const spec of resSpecs) resCard.body.append(buildFieldCell('Settlers', spec, st, refreshCounts));
        const mapsSubGrid = BSUI.createGroupGrid();
        for (const spec of mapSpecs) mapsSubGrid.append(buildFieldCell('Settlers', spec, st, refreshCounts));
        mapsCard.body.append(mapsSubGrid);

        townCard.setEditCount(countGroupEdits(townSpecs, st));
        resCard.setEditCount(countGroupEdits(resSpecs, st));
        mapsCard.setEditCount(countGroupEdits(mapSpecs, st));

        grid.append(townCard.el, resCard.el, mapsCard.el);
        return grid;
      },
    });
  }

  function renderWildwoodTab(host, tokenCheck) {
    renderModuleShell(host, tokenCheck, {
      moduleId: 'Wildwood',
      cardId: 'v1413Wildwood',
      titleId: 'v1413Second',
      titleTextFn: () => stText().second,
      noteTextFn: () => stText().wildwoodNote,
      buildBody: (st, onChanged) => {
        const stT = stText();
        const card = BSUI.createGroupCard({ id: 'v1413WildwoodCard', fullWidth: true });
        card.setHeader(stT.second, stT.secondDesc);
        const innerGrid = BSUI.createGroupGrid();
        const refresh = () => {
          card.setEditCount(countGroupEdits(WILDWOOD_FIELDS, st));
          onChanged();
        };
        for (const spec of WILDWOOD_FIELDS) innerGrid.append(buildFieldCell('Wildwood', spec, st, refresh));
        card.setEditCount(countGroupEdits(WILDWOOD_FIELDS, st));
        card.body.append(innerGrid);
        return card.el;
      },
    });
  }

  function renderShrineEvolutionTab(host, tokenCheck) {
    renderModuleShell(host, tokenCheck, {
      moduleId: 'Shrines',
      cardId: 'v1413Shrine',
      titleId: 'v1413Third',
      titleTextFn: () => stText().third,
      noteTextFn: () => stText().shrineNote,
      buildBody: (st, onChanged) => {
        const stT = stText();
        const spec = SHRINES_FIELDS[0];
        const wrap = BSUI.el('div', 'bsu-sheet');

        const live = BSUI.createLiveSummary({
          id: 'v1413ShrineLive',
          cols: 2,
          items: [
            { key: 'coef' },
            { key: 'next', valueId: 'v1413ShrineNext' },
          ],
        });
        live.localize({
          title: stT.shrineLiveTitle,
          baseNote: stT.shrineLiveBase,
          labels: {
            coef: stT.shrineLiveColCoef,
            next: stT.shrineLiveColNext,
          },
        });

        const exampleFoot = BSUI.el('small', 'bsu-field-meta');
        exampleFoot.id = 'v1413ShrineExample';

        const card = BSUI.createGroupCard({ id: 'v1413ShrineCard', fullWidth: true });
        card.setHeader(stT.third, stT.thirdDesc);

        const updateExample = () => {
          const parsed = parseNumericField(spec, st.draft[spec.key]);
          const baseVal = st.base[spec.key] !== undefined ? Number(st.base[spec.key]) : spec.def;
          const effCoef = parsed.ok && parsed.value !== null ? parsed.value : baseVal;
          const nextBasis = Math.floor((1000 * 10000) / (10000 + Math.max(1, effCoef)));
          const nextPct = (nextBasis / 100).toFixed(2).replace(/\.?0+$/, '');
          live.setMetric('coef', String(effCoef), { tone: effCoef !== baseVal ? 'accent' : '' });
          live.setMetric('next', `${nextPct}%`, { tone: effCoef !== baseVal ? 'accent' : 'ok' });
          exampleFoot.textContent = stText().shrineExample(effCoef, nextPct);
          card.setEditCount(countGroupEdits(SHRINES_FIELDS, st));
        };

        card.body.append(buildFieldCell('Shrines', spec, st, () => {
          updateExample();
          onChanged();
        }), exampleFoot);
        updateExample();

        wrap.append(live.el, card.el);
        return wrap;
      },
    });
  }

  return {
    SETTLERS_FIELDS,
    WILDWOOD_FIELDS,
    SHRINES_FIELDS,
    renderSettlersTab,
    renderWildwoodTab,
    renderShrineEvolutionTab,
  };
})();

if (typeof window !== 'undefined') window.v14Settlers = v14Settlers;
