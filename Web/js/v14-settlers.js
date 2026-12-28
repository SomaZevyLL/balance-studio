// Balance Studio V14-13 Kingsmarch (Settlers), Wildwood & Shrine Evolution Hub tabs (7075 Admin only).
// Pure DOM API only, builds on v14Modules and shared v14.modules bsSync domain.
const V14_SETTLERS_I18N = {
  ru: {
    btn: 'Кингсмарш, Дикий лес и эволюция',
    title: 'Кингсмарш, Дикий лес и эволюция',
    main: 'Город',
    second: 'Дикий лес',
    third: 'Эволюция святилища',
    more: 'Карты и отдых',
    resourcesGroup: 'Ресурсы и порт',
    settlersNote: 'Изменения применяются в пользовательском слое модуля Кингсмарш. Смена настроек не перематывает активный рейс.',
    wildwoodNote: 'Нативные настройки модуля Дикого леса. Они независимы от отдельного режима Бедствия.',
    shrineNote: 'Коэффициент снижения шанса эволюции святилища в текущей области. Рост значения ускоряет снижение. Вступает в силу после перезагрузки модуля или перезапуска.',
    shrineExample: (coef, nextPct) => `Пример: при базовом шансе 10% после одного успешного срабатывания и коэффициенте ${coef} следующий шанс составит ${nextPct}%.`,
    fieldBase: val => `База: ${val}`,
    inheritPh: val => `По умолчанию (${val})`,
    resetFieldAria: lbl => `Сбросить поле «${lbl}»`,
    errRange: (min, max, step) => `Введите число от ${min} до ${max} (шаг ${step}) или оставьте пустым.`,
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    // Settlers (16)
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
    // Wildwood (4)
    w_spawnChancePct: 'Шанс появления леса, %',
    w_minAreaLevel: 'Мин. уровень области',
    w_wispYieldMultiplier: 'Число огоньков',
    w_fuelMultiplier: 'Запас света',
    // Shrines (1)
    sh_evolutionDecline: 'Снижение шанса эволюции',
  },
  en: {
    btn: 'Kingsmarch, Wildwood and evolution',
    title: 'Kingsmarch, Wildwood and evolution',
    main: 'Town',
    second: 'Wildwood',
    third: 'Shrine evolution',
    more: 'Maps and downtime',
    resourcesGroup: 'Resources and port',
    settlersNote: 'Changes are stored in the Kingsmarch user module layer. Updating settings does not fast-forward an active voyage.',
    wildwoodNote: 'Native Wildwood module settings. These remain independent from the separate Affliction mode.',
    shrineNote: 'Local diminishing-returns coefficient for Shrine evolution within an area. Higher values accelerate decline. Takes effect after module reload or server restart.',
    shrineExample: (coef, nextPct) => `Example: from a 10% base chance, after one successful upgrade at coefficient ${coef}, the next chance is ${nextPct}%.`,
    fieldBase: val => `Base: ${val}`,
    inheritPh: val => `Default (${val})`,
    resetFieldAria: lbl => `Reset "${lbl}"`,
    errRange: (min, max, step) => `Enter a number from ${min} to ${max} (step ${step}) or leave blank.`,
    errInt: (min, max) => `Enter a whole number from ${min} to ${max} or leave blank.`,
    // Settlers (16)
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
    // Wildwood (4)
    w_spawnChancePct: 'Viridian Wildwood spawn chance (%)',
    w_minAreaLevel: 'Minimum map area level',
    w_wispYieldMultiplier: 'Wildwood wisp yield',
    w_fuelMultiplier: 'Sacred Wisp light fuel',
    // Shrines (1)
    sh_evolutionDecline: 'Decline per success',
  }
};

const v14Settlers = (() => {
  const SETTLERS_FIELDS = [
    { key: 'goldBurnRateMultiplier', i18n: 's_goldBurnRateMultiplier', type: 'number', def: 1, min: 0, max: 100, step: 0.1, group: 'town' },
    { key: 'wageMultiplier', i18n: 's_wageMultiplier', type: 'number', def: 1, min: 0, max: 100, step: 0.1, group: 'town' },
    { key: 'miningSpeedMultiplier', i18n: 's_miningSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'town' },
    { key: 'smeltingSpeedMultiplier', i18n: 's_smeltingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'town' },
    { key: 'farmingSpeedMultiplier', i18n: 's_farmingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'town' },
    { key: 'cropYieldMultiplier', i18n: 's_cropYieldMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'town' },
    { key: 'disenchantingSpeedMultiplier', i18n: 's_disenchantingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'resources' },
    { key: 'dustYieldMultiplier', i18n: 's_dustYieldMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'resources' },
    { key: 'shippingSpeedMultiplier', i18n: 's_shippingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'resources' },
    { key: 'shippingRiskMultiplier', i18n: 's_shippingRiskMultiplier', type: 'number', def: 1, min: 0, max: 10, step: 0.1, group: 'resources' },
    { key: 'shippingRewardMultiplier', i18n: 's_shippingRewardMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'resources' },
    { key: 'mappingSpeedMultiplier', i18n: 's_mappingSpeedMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'maps' },
    { key: 'mappingDeathChanceMultiplier', i18n: 's_mappingDeathChanceMultiplier', type: 'number', def: 1, min: 0, max: 10, step: 0.1, group: 'maps' },
    { key: 'oreFoundMultiplier', i18n: 's_oreFoundMultiplier', type: 'number', def: 1, min: 0.1, max: 100, step: 0.1, group: 'maps' },
    { key: 'bossAmbushChanceMultiplier', i18n: 's_bossAmbushChanceMultiplier', type: 'number', def: 1, min: 0, max: 10, step: 0.1, group: 'maps' },
    { key: 'offlineCatchupEnabled', i18n: 's_offlineCatchupEnabled', type: 'bool', def: true, group: 'maps' },
  ];

  const WILDWOOD_FIELDS = [
    { key: 'spawnChancePct', i18n: 'w_spawnChancePct', type: 'integer', def: 8, min: 0, max: 100, step: 1, group: 'wildwood' },
    { key: 'minAreaLevel', i18n: 'w_minAreaLevel', type: 'integer', def: 83, min: 1, max: 100, step: 1, group: 'wildwood' },
    { key: 'wispYieldMultiplier', i18n: 'w_wispYieldMultiplier', type: 'number', def: 1, min: 0.1, max: 10, step: 0.1, group: 'wildwood' },
    { key: 'fuelMultiplier', i18n: 'w_fuelMultiplier', type: 'number', def: 1, min: 0.1, max: 10, step: 0.1, group: 'wildwood' },
  ];

  const SHRINES_FIELDS = [
    { key: 'evolutionDeclinePerSuccessPermyriad', i18n: 'sh_evolutionDecline', type: 'integer', def: 100, min: 1, max: 10000, step: 1, group: 'evolution' },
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

  function setStyle(el, props) {
    if (el && el.style && props) Object.assign(el.style, props);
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

  // Register field labels and strict validators into v14Modules once on load.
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

  function buildFieldCell(moduleId, spec, st, onChanged) {
    const stT = stText();
    const mT = v14Modules.mt();
    const labelText = stT[spec.i18n] || spec.key;
    const baseVal = st.base[spec.key] !== undefined ? st.base[spec.key] : spec.def;
    const inputId = `v1413_${moduleId}_${spec.key}`;
    const errId = `${inputId}_err`;

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const lblTop = document.createElement('div');
    lblTop.className = 'v14-tools';
    setStyle(lblTop, { justifyContent: 'space-between', gap: '4px' });
    const nameSpan = document.createElement('span');
    nameSpan.textContent = labelText;
    const baseSpan = document.createElement('small');
    baseSpan.className = 'muted';
    baseSpan.textContent = stT.fieldBase(spec.type === 'bool' ? (baseVal ? mT.valEnabled : mT.valDisabled) : baseVal);
    lblTop.append(nameSpan, baseSpan);

    const ctrlRow = document.createElement('div');
    ctrlRow.className = 'v14-tools';

    const resetWrap = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.setAttribute('aria-label', stT.resetFieldAria(labelText));
    resetBtn.textContent = '↺';
    resetWrap.append(resetBtn);

    const errEl = document.createElement('div');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    if (spec.type === 'bool') {
      const chk = document.createElement('input');
      chk.id = inputId;
      chk.type = 'checkbox';
      chk.className = 'bs-toggle';
      const curBool = st.draft[spec.key] === null || st.draft[spec.key] === undefined
        ? Boolean(baseVal)
        : Boolean(st.draft[spec.key]);
      chk.checked = curBool;
      resetBtn.hidden = st.draft[spec.key] === null || st.draft[spec.key] === undefined || Boolean(st.draft[spec.key]) === Boolean(baseVal);

      chk.onchange = () => {
        const nextVal = chk.checked === Boolean(baseVal) ? null : chk.checked;
        v14Modules.setDraftField(moduleId, spec.key, nextVal);
        resetBtn.hidden = nextVal === null;
        if (typeof onChanged === 'function') onChanged();
      };
      resetBtn.onclick = () => {
        chk.checked = Boolean(baseVal);
        resetBtn.hidden = true;
        v14Modules.resetDraftField(moduleId, spec.key);
        if (typeof onChanged === 'function') onChanged();
      };
      ctrlRow.append(chk, resetWrap);
      wrap.append(lblTop, ctrlRow, errEl);
      return wrap;
    }

    const inp = document.createElement('input');
    inp.id = inputId;
    inp.type = 'number';
    inp.className = 'input-sm';
    inp.min = String(spec.min);
    inp.max = String(spec.max);
    inp.step = String(spec.step);
    inp.placeholder = stT.inheritPh(baseVal);
    inp.setAttribute('aria-describedby', errId);
    const curRaw = st.draft[spec.key];
    inp.value = curRaw === null || curRaw === undefined ? '' : String(curRaw);
    resetBtn.hidden = inp.value === '';

    const updateValidity = () => {
      const res = parseNumericField(spec, inp.value);
      inp.setAttribute('aria-invalid', res.ok ? 'false' : 'true');
      errEl.textContent = res.ok ? '' : res.error;
      errEl.hidden = res.ok;
      return res;
    };

    const onInput = () => {
      const rawStr = inp.value;
      resetBtn.hidden = rawStr.trim() === '';
      updateValidity();
      v14Modules.setDraftField(moduleId, spec.key, rawStr.trim() === '' ? null : rawStr.trim());
      if (typeof onChanged === 'function') onChanged();
    };
    inp.oninput = onInput;
    inp.onchange = onInput;

    resetBtn.onclick = () => {
      inp.value = '';
      resetBtn.hidden = true;
      inp.setAttribute('aria-invalid', 'false');
      errEl.textContent = '';
      errEl.hidden = true;
      v14Modules.resetDraftField(moduleId, spec.key);
      if (typeof onChanged === 'function') onChanged();
    };

    ctrlRow.append(inp, resetWrap);
    wrap.append(lblTop, ctrlRow, errEl);
    return wrap;
  }

  function renderModuleShell(host, tokenCheck, opts) {
    if (!host || typeof v14Modules === 'undefined') return;
    const { moduleId, cardId, titleId, applyTitleId, titleTextFn, noteTextFn, buildBody } = opts;
    const isValid = () => host.isConnected && (!tokenCheck || tokenCheck());

    const paint = () => {
      if (!isValid()) return;
      const mT = v14Modules.mt();
      const st = v14Modules.getModuleState(moduleId);
      if (!st) return;

      const card = document.createElement('div');
      card.id = cardId;
      card.className = 'v14-card';
      card.setAttribute('aria-labelledby', titleId);

      // Header
      const hdr = document.createElement('div');
      hdr.className = 'v14-tools';
      setStyle(hdr, { justifyContent: 'space-between', marginBottom: '10px' });

      const left = document.createElement('div');
      left.className = 'v14-tools';
      const titleEl = document.createElement('h2');
      if (typeof applyTitleId === 'function') applyTitleId(titleEl);
      else titleEl.id = titleId;
      titleEl.setAttribute('tabindex', '-1');
      setStyle(titleEl, { margin: '0' });
      titleEl.textContent = titleTextFn();

      const si = v14Modules.statusDisplay(st.status);
      const statusBadge = document.createElement('span');
      statusBadge.id = `${cardId}Status`;
      statusBadge.className = si.cls;
      statusBadge.textContent = si.text;
      left.append(titleEl, statusBadge);

      if (st.applies === 'restart') {
        const restartBadge = document.createElement('span');
        restartBadge.className = 'badge';
        restartBadge.textContent = mT.appliesRestart;
        left.append(restartBadge);
      }

      const right = document.createElement('div');
      right.className = 'v14-tools';
      const compareBtn = document.createElement('button');
      compareBtn.id = `${cardId}Compare`;
      compareBtn.type = 'button';
      compareBtn.className = 'btn-sm';
      compareBtn.textContent = mT.compare;

      const refreshBtn = document.createElement('button');
      refreshBtn.id = `${cardId}Refresh`;
      refreshBtn.type = 'button';
      refreshBtn.className = 'btn-sm';
      refreshBtn.textContent = mT.refresh;
      refreshBtn.onclick = async () => {
        await v14Modules.loadModule(moduleId, { keepDraft: true });
        paint();
      };

      right.append(compareBtn, refreshBtn);
      if (st.previousValues) {
        const prevBtn = document.createElement('button');
        prevBtn.id = `${cardId}RestorePrev`;
        prevBtn.type = 'button';
        prevBtn.className = 'btn-sm';
        prevBtn.textContent = mT.restorePrev;
        prevBtn.onclick = () => {
          v14Modules.loadPreviousIntoDraft(moduleId);
          paint();
        };
        right.append(prevBtn);
      }

      hdr.append(left, right);
      card.append(hdr);

      // Note
      const note = document.createElement('div');
      note.className = 'muted';
      setStyle(note, { marginBottom: '12px' });
      note.textContent = noteTextFn();
      card.append(note);

      // Error / External / Read-only banners
      if (st.error) {
        const errBox = document.createElement('div');
        errBox.className = 'warn-banner';
        errBox.setAttribute('role', 'alert');
        setStyle(errBox, { marginBottom: '10px' });
        const row = document.createElement('div');
        row.className = 'v14-tools';
        setStyle(row, { justifyContent: 'space-between' });
        const msg = document.createElement('span');
        msg.textContent = st.errorMessage || mT.errLoad;
        const retryBtn = document.createElement('button');
        retryBtn.type = 'button';
        retryBtn.className = 'btn-sm';
        retryBtn.textContent = mT.retry;
        retryBtn.onclick = async () => {
          await v14Modules.loadModule(moduleId, { keepDraft: true });
          paint();
        };
        row.append(msg, retryBtn);
        errBox.append(row);
        card.append(errBox);
      }

      if (st.external) {
        const ext = document.createElement('div');
        ext.className = 'warn-banner';
        ext.setAttribute('role', 'status');
        setStyle(ext, { marginBottom: '10px' });
        ext.textContent = mT.externalWarn;
        card.append(ext);
      }

      if (!st.writable) {
        const ro = document.createElement('div');
        ro.className = 'warn-banner';
        ro.setAttribute('role', 'status');
        setStyle(ro, { marginBottom: '10px' });
        ro.textContent = mT.readOnlyWarn;
        card.append(ro);
      }

      // Diff preview box (rendered after fields)
      const diffBox = document.createElement('div');
      diffBox.id = `${cardId}DiffBox`;
      diffBox.className = 'v14-card';
      setStyle(diffBox, { marginTop: '12px' });

      const onFieldChanged = () => {
        v14Modules.renderDiffBox(diffBox, moduleId, () => paint());
      };

      const bodyNode = buildBody(st, onFieldChanged);
      card.append(bodyNode);

      v14Modules.renderDiffBox(diffBox, moduleId, () => paint());
      card.append(diffBox);

      compareBtn.onclick = async () => {
        compareBtn.disabled = true;
        await v14Modules.requestPreview(moduleId);
        compareBtn.disabled = false;
        if (!isValid()) return;
        v14Modules.renderDiffBox(diffBox, moduleId, () => paint());
      };

      host.replaceChildren(card);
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
      applyTitleId: el => { el.id = 'v1413Title'; },
      titleTextFn: () => stText().title,
      noteTextFn: () => stText().settlersNote,
      buildBody: (st, onChanged) => {
        const stT = stText();
        const wrap = document.createElement('div');

        // Visible top group: Town (first 6 parameters)
        const mainHeading = document.createElement('h3');
        mainHeading.id = 'v1413Main';
        setStyle(mainHeading, { margin: '0 0 8px 0' });
        mainHeading.textContent = stT.main;

        const townGrid = document.createElement('div');
        townGrid.className = 'v14-row';
        setStyle(townGrid, { marginBottom: '12px' });
        for (const spec of SETTLERS_FIELDS.slice(0, 6)) {
          townGrid.append(buildFieldCell('Settlers', spec, st, onChanged));
        }

        // Closed details 1: Resources and port (parameters 7..11)
        const detRes = document.createElement('details');
        detRes.id = 'v1413ResourcesDetails';
        setStyle(detRes, { marginBottom: '10px' });
        const sumRes = document.createElement('summary');
        sumRes.id = 'v1413Resources';
        setStyle(sumRes, { cursor: 'pointer', fontWeight: '600', marginBottom: '8px' });
        sumRes.textContent = stT.resourcesGroup;
        const resGrid = document.createElement('div');
        resGrid.className = 'v14-row';
        setStyle(resGrid, { marginTop: '8px' });
        for (const spec of SETTLERS_FIELDS.slice(6, 11)) {
          resGrid.append(buildFieldCell('Settlers', spec, st, onChanged));
        }
        detRes.append(sumRes, resGrid);

        // Closed details 2: Maps and downtime (parameters 12..16)
        const detMaps = document.createElement('details');
        detMaps.id = 'v1413MapsDetails';
        const sumMaps = document.createElement('summary');
        sumMaps.id = 'v1413More';
        setStyle(sumMaps, { cursor: 'pointer', fontWeight: '600', marginBottom: '8px' });
        sumMaps.textContent = stT.more;
        const mapsGrid = document.createElement('div');
        mapsGrid.className = 'v14-row';
        setStyle(mapsGrid, { marginTop: '8px' });
        for (const spec of SETTLERS_FIELDS.slice(11, 16)) {
          mapsGrid.append(buildFieldCell('Settlers', spec, st, onChanged));
        }
        detMaps.append(sumMaps, mapsGrid);

        wrap.append(mainHeading, townGrid, detRes, detMaps);
        return wrap;
      },
    });
  }

  function renderWildwoodTab(host, tokenCheck) {
    renderModuleShell(host, tokenCheck, {
      moduleId: 'Wildwood',
      cardId: 'v1413Wildwood',
      titleId: 'v1413Second',
      applyTitleId: el => { el.id = 'v1413Second'; },
      titleTextFn: () => stText().second,
      noteTextFn: () => stText().wildwoodNote,
      buildBody: (st, onChanged) => {
        const grid = document.createElement('div');
        grid.className = 'v14-row';
        for (const spec of WILDWOOD_FIELDS) {
          grid.append(buildFieldCell('Wildwood', spec, st, onChanged));
        }
        return grid;
      },
    });
  }

  function renderShrineEvolutionTab(host, tokenCheck) {
    renderModuleShell(host, tokenCheck, {
      moduleId: 'Shrines',
      cardId: 'v1413Shrine',
      titleId: 'v1413Third',
      applyTitleId: el => { el.id = 'v1413Third'; },
      titleTextFn: () => stText().third,
      noteTextFn: () => stText().shrineNote,
      buildBody: (st, onChanged) => {
        const wrap = document.createElement('div');
        const spec = SHRINES_FIELDS[0];
        const previewEl = document.createElement('div');
        previewEl.id = 'v1413ShrineExample';
        previewEl.className = 'muted';
        setStyle(previewEl, { marginTop: '8px' });

        const updateExample = () => {
          const parsed = parseNumericField(spec, st.draft[spec.key]);
          const baseVal = st.base[spec.key] !== undefined ? Number(st.base[spec.key]) : spec.def;
          const effCoef = parsed.ok && parsed.value !== null ? parsed.value : baseVal;
          const nextBasis = Math.floor((1000 * 10000) / (10000 + Math.max(1, effCoef)));
          const nextPct = (nextBasis / 100).toFixed(2).replace(/\.?0+$/, '');
          previewEl.textContent = stText().shrineExample(effCoef, nextPct);
        };

        const grid = document.createElement('div');
        grid.className = 'v14-row';
        grid.append(buildFieldCell('Shrines', spec, st, () => {
          updateExample();
          onChanged();
        }));
        updateExample();
        wrap.append(grid, previewEl);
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
