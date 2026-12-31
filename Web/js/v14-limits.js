// Balance Studio V14-21 Character Limits & Gold Auto-Pickup (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM nodes only, uses BS14.getSection / BS14.saveSection via apiRequest().
const V14_LIMITS_I18N = {
  ru: {
    btn: 'Лимиты персонажа и золото',
    title: 'Лимиты персонажа и золото',
    main: 'Рюкзак и подбор золота',
    second: 'Татуировки',
    more: 'Самоцветы',
    on: 'Включить',
    tryBtn: 'Предпросмотр',
    refresh: 'Обновить',
    retry: 'Повторить',
    serverWide: 'Весь сервер',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    introHint: 'Оставьте поле пустым, чтобы использовать базовое значение сервера. Ноль для лимита отключает только соответствующую проверку, а не все ограничения.',
    zeroVsEmpty: 'Пустое поле = наследование базового значения сервера. Значение 0 = выключить автоподбор золота / снять соответствующую проверку лимита.',
    stateInherit: 'Наследование',
    stateZeroGold: 'Выкл (0)',
    stateZeroLimit: 'Снято (0)',
    stateCustom: 'Своё значение',
    goldLbl: 'Радиус подбора',
    backpack: 'Рюкзак на 20 ячеек',
    backpackHint: 'Даёт дополнительный ряд 4 × 5. После отключения вещи остаются на месте. Пока ряд не опустеет, их можно забрать.',
    goldHint: 'База: 20 (0…100). Ноль полностью отключает автоматический подбор золота.',
    tattooTotalLbl: 'Всего татуировок',
    tattooGroupLbl: 'Татуировки группы',
    timelessLbl: 'Вневременные самоцветы',
    impossibleLbl: 'Невозможный побег',
    radiusJewelLbl: 'Самоцветы с радиусом',
    baseShort: v => `База: ${v}`,
    effectiveShort: v => `Факт: ${v}`,
    overrideShort: v => `Приоритетный предел: ${v}`,
    groupOverrideShort: n => `Групповых переопределений: ${n}`,
    zeroGoldText: '0 — автоподбор выключен',
    zeroLimitText: '0 — эта проверка отключена',
    inheritText: v => `Наследуется (${v})`,
    individualNote: 'Может действовать отдельный предел',
    resetFieldAria: lbl => `Сбросить поле «${lbl}» к базе`,
    previewTitle: 'Предпросмотр изменений',
    previewEmpty: 'Изменений от базовых значений нет.',
    previewDisabledNote: 'Переключатель выключен — сохранённые правки вступят в силу только после включения.',
    compatWarn: 'Внимание: снижение или отключение ограничения может повлиять на проверку существующих сборок при следующем импорте. Уже надетые предметы и дерево пассивных умений не пересобираются автоматически.',
    confirmLowerTitle: 'Подтверждение изменения лимитов',
    confirmLowerBody: diff => `Вы снижаете или отключаете ограничения персонажа:\n${diff}\n\nСнижение или отключение ограничения может повлиять на проверку сохранений при следующем импорте. Надетые предметы и дерево не пересобираются. Продолжить?`,
    confirmLowerOk: 'Применить изменения',
    confirmLowerCancel: 'Отмена',
    errLoad: 'Не удалось загрузить настройки лимитов и золота.',
    errGold: 'Радиус подбора золота должен быть числом от 0 до 100 или пустым.',
    errLimitInt: 'Лимит должен быть целым числом от 0 до 1000 или пустым.',
    errConflict: 'Настройки лимитов изменились в другой вкладке. Обновите блок и повторите.',
    errSave: 'Не удалось сохранить настройки лимитов и золота.',
    toastSaved: 'Настройки лимитов и золота сохранены.',
  },
  en: {
    btn: 'Character limits and gold',
    title: 'Character limits and gold',
    main: 'Backpack and gold pickup',
    second: 'Tattoos',
    more: 'Jewels',
    on: 'Enable',
    tryBtn: 'Preview',
    refresh: 'Refresh',
    retry: 'Retry',
    serverWide: 'Server-wide',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    introHint: 'Leave a field empty to inherit the server default. Zero on a limit disables only that specific check, not all limits.',
    zeroVsEmpty: 'Empty field = inherit the server default. Value 0 = disable gold auto-pickup / disable that specific limit check.',
    stateInherit: 'Inherited',
    stateZeroGold: 'Off (0)',
    stateZeroLimit: 'Disabled (0)',
    stateCustom: 'Custom',
    goldLbl: 'Pickup radius',
    backpack: '20-slot backpack',
    backpackHint: 'Adds a 4 × 5 inventory. Disabling it leaves all items in place. You can withdraw them until the backpack is empty.',
    goldHint: 'Base: 20 (0–100). Zero disables automatic gold pickup completely.',
    tattooTotalLbl: 'Total tattoos',
    tattooGroupLbl: 'Tattoo group',
    timelessLbl: 'Timeless jewels',
    impossibleLbl: 'Impossible Escape',
    radiusJewelLbl: 'Radius jewels',
    baseShort: v => `Base: ${v}`,
    effectiveShort: v => `Effective: ${v}`,
    overrideShort: v => `Priority override: ${v}`,
    groupOverrideShort: n => `Group overrides: ${n}`,
    zeroGoldText: '0 — auto-pickup disabled',
    zeroLimitText: '0 — this check is disabled',
    inheritText: v => `Inherited (${v})`,
    individualNote: 'Individual limit may apply',
    resetFieldAria: lbl => `Reset "${lbl}" to default`,
    previewTitle: 'Change preview',
    previewEmpty: 'No differences from server defaults.',
    previewDisabledNote: 'Master toggle is off — saved edits take effect only when enabled.',
    compatWarn: 'Warning: lowering or disabling a limit may affect character build validation on the next import. Already equipped items and passive trees are not rebuilt automatically.',
    confirmLowerTitle: 'Confirm limit changes',
    confirmLowerBody: diff => `You are lowering or disabling character limits:\n${diff}\n\nLowering or disabling a limit may affect saved build compatibility on the next import. Existing items and passive trees are not rebuilt. Continue?`,
    confirmLowerOk: 'Apply changes',
    confirmLowerCancel: 'Cancel',
    errLoad: 'Could not load character limits and gold settings.',
    errGold: 'Gold pickup radius must be a number from 0 to 100 or empty.',
    errLimitInt: 'Limit must be an integer from 0 to 1000 or empty.',
    errConflict: 'Character limits changed elsewhere. Refresh this block and try again.',
    errSave: 'Could not save character limits and gold settings.',
    toastSaved: 'Character limits and gold settings saved.',
  },
};

const v14Limits = (() => {
  const SLUG = 'limits';
  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  const FIELDS = [
    { key: 'gold_auto_loot_radius', draftKey: 'goldRadius', base: 20, min: 0, max: 100, isInt: false, inputId: 'v1421GoldVal', resetId: 'v1421GoldReset', noteId: 'v1421GoldNote', lblId: 'v1421GoldLbl', stateId: 'v1421GoldState', i18nKey: 'goldLbl', group: 'gold', alwaysInd: false },
    { key: 'tattoo_total_limit', draftKey: 'tattooTotal', base: 50, min: 0, max: 1000, isInt: true, inputId: 'v1421TattooTotal', resetId: 'v1421TattooTotalReset', noteId: 'v1421TattooTotalNote', lblId: 'v1421TattooTotalLbl', stateId: 'v1421TattooTotalState', i18nKey: 'tattooTotalLbl', group: 'tattoos', alwaysInd: false },
    { key: 'tattoo_group_limit', draftKey: 'tattooGroup', base: 1, min: 0, max: 1000, isInt: true, inputId: 'v1421TattooGroup', resetId: 'v1421TattooGroupReset', noteId: 'v1421TattooGroupNote', lblId: 'v1421TattooGroupLbl', stateId: 'v1421TattooGroupState', i18nKey: 'tattooGroupLbl', group: 'tattoos', alwaysInd: true },
    { key: 'timeless_jewel_limit', draftKey: 'timeless', base: 1, min: 0, max: 1000, isInt: true, inputId: 'v1421Timeless', resetId: 'v1421TimelessReset', noteId: 'v1421TimelessNote', lblId: 'v1421TimelessLbl', stateId: 'v1421TimelessState', i18nKey: 'timelessLbl', group: 'jewels', alwaysInd: false },
    { key: 'impossible_escape_limit', draftKey: 'impossibleEscape', base: 1, min: 0, max: 1000, isInt: true, inputId: 'v1421Impossible', resetId: 'v1421ImpossibleReset', noteId: 'v1421ImpossibleNote', lblId: 'v1421ImpossibleLbl', stateId: 'v1421ImpossibleState', i18nKey: 'impossibleLbl', group: 'jewels', alwaysInd: false },
    { key: 'radius_jewel_default_limit', draftKey: 'radiusJewel', base: 0, min: 0, max: 1000, isInt: true, inputId: 'v1421RadiusJewel', resetId: 'v1421RadiusJewelReset', noteId: 'v1421RadiusJewelNote', lblId: 'v1421RadiusJewelLbl', stateId: 'v1421RadiusJewelState', i18nKey: 'radiusJewelLbl', group: 'jewels', alwaysInd: true },
  ];

  let loaded = false;
  let saving = false;
  let loadFailed = false;
  let previewOpen = false;
  let routeActive = false;
  let lastMeta = null;

  function makeDefaultDraft() {
    return {
      enabled: false,
      backpack: false,
      goldRadius: '',
      tattooTotal: '',
      tattooGroup: '',
      timeless: '',
      impossibleEscape: '',
      radiusJewel: '',
    };
  }

  let saved = makeDefaultDraft();
  let draft = makeDefaultDraft();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    return 'ru';
  }

  function lt() {
    return V14_LIMITS_I18N[curLang()] || V14_LIMITS_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function fmtNum(val) {
    const n = Number(val);
    if (!Number.isFinite(n)) return '—';
    return String(Math.round(n * 100) / 100);
  }

  function metaRowFor(key) {
    const rows = Array.isArray(lastMeta?.rows) ? lastMeta.rows : [];
    return rows.find(r => r && r.key === key) || null;
  }

  function configToDraft(cfg) {
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    const out = makeDefaultDraft();
    out.enabled = !!c.enabled;
    out.backpack = !!c.backpack;
    for (const f of FIELDS) {
      if (vals[f.key] !== undefined && vals[f.key] !== null && Number.isFinite(Number(vals[f.key]))) {
        out[f.draftKey] = String(vals[f.key]);
      }
    }
    return out;
  }

  function parseFieldValue(field, raw) {
    const s = String(raw ?? '').trim().replace(',', '.');
    if (s === '') return { ok: true, value: null };
    if (field.isInt) {
      if (!/^-?\d+$/.test(s)) return { ok: false, value: null };
      const n = Number(s);
      if (!Number.isInteger(n) || n < field.min || n > field.max) return { ok: false, value: null };
      return { ok: true, value: n };
    }
    if (!/^-?\d+(?:\.\d+)?$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isFinite(n) || n < field.min || n > field.max) return { ok: false, value: null };
    return { ok: true, value: Math.round(n * 100) / 100 };
  }

  function validateDraft(focusFirst = false) {
    const t = lt();
    const parsed = {};
    let firstBadEl = null;
    let firstBadMsg = '';

    const groupErrs = { gold: '', tattoos: '', jewels: '' };
    for (const f of FIELDS) {
      const res = parseFieldValue(f, draft[f.draftKey]);
      parsed[f.key] = res;
      const el = byId(f.inputId);
      if (el) el.setAttribute('aria-invalid', res.ok ? 'false' : 'true');
      if (!res.ok) {
        const msg = f.isInt ? t.errLimitInt : t.errGold;
        if (!groupErrs[f.group]) groupErrs[f.group] = msg;
        if (!firstBadEl) {
          firstBadEl = el;
          firstBadMsg = msg;
        }
      }
    }

    const bindGroupErr = (id, msg) => {
      const el = byId(id);
      if (!el) return;
      el.textContent = msg;
      el.hidden = !msg;
    };
    bindGroupErr('v1421GoldErr', groupErrs.gold);
    bindGroupErr('v1421TattooErr', groupErrs.tattoos);
    bindGroupErr('v1421JewelErr', groupErrs.jewels);

    const ok = !firstBadMsg;
    if (!ok && focusFirst) {
      if (firstBadEl) {
        const det = firstBadEl.closest?.('details');
        if (det) det.open = true;
        if (typeof firstBadEl.focus === 'function') firstBadEl.focus();
      }
      if (typeof toast === 'function') toast(firstBadMsg, 'warn');
    }
    return { ok, parsed };
  }

  function buildPayloadFromValidation(v) {
    const values = {};
    for (const f of FIELDS) {
      const p = v.parsed[f.key];
      if (p && p.ok && p.value !== null && Math.abs(p.value - f.base) > 1e-9) {
        values[f.key] = p.value;
      }
    }
    return {
      enabled: !!draft.enabled,
      backpack: !!draft.backpack,
      values,
    };
  }

  function readDraft() {
    return {
      enabled: !!draft.enabled,
      backpack: !!draft.backpack,
      goldRadius: String(draft.goldRadius ?? ''),
      tattooTotal: String(draft.tattooTotal ?? ''),
      tattooGroup: String(draft.tattooGroup ?? ''),
      timeless: String(draft.timeless ?? ''),
      impossibleEscape: String(draft.impossibleEscape ?? ''),
      radiusJewel: String(draft.radiusJewel ?? ''),
    };
  }

  function isDirty() {
    if (!loaded) return false;
    return JSON.stringify(readDraft()) !== JSON.stringify(saved);
  }

  function effectiveValueFor(field, sourceDraft) {
    const p = parseFieldValue(field, sourceDraft[field.draftKey]);
    if (p.ok && p.value !== null) return p.value;
    const row = metaRowFor(field.key);
    return row && Number.isFinite(Number(row.base)) ? Number(row.base) : field.base;
  }

  function collectDiffRows() {
    const t = lt();
    const diffs = [];
    const loweredOrDisabled = [];
    if (draft.backpack) diffs.push({ label: t.backpack, baseVal: 0, nextText: "+20" });

    for (const f of FIELDS) {
      const p = parseFieldValue(f, draft[f.draftKey]);
      if (!p.ok) continue;
      const baseVal = metaRowFor(f.key)?.base ?? f.base;
      const prevEff = saved.enabled ? effectiveValueFor(f, saved) : baseVal;
      const nextVal = p.value === null ? baseVal : p.value;
      const differsFromBase = Math.abs(nextVal - baseVal) > 1e-9;

      if (differsFromBase) {
        const label = t[f.i18nKey];
        const nextText = nextVal === 0
          ? (f.key === 'gold_auto_loot_radius' ? t.zeroGoldText : t.zeroLimitText)
          : fmtNum(nextVal);
        diffs.push({ field: f, label, baseVal, prevEff, nextVal, nextText });
      }

      if (f.isInt && draft.enabled) {
        const becameZero = nextVal === 0 && prevEff > 0;
        const lowered = nextVal > 0 && prevEff > 0 && nextVal < prevEff;
        const newlyTightened = prevEff === 0 && nextVal > 0;
        if (becameZero || lowered || newlyTightened) {
          const label = t[f.i18nKey];
          const prevTxt = prevEff === 0 ? t.zeroLimitText : fmtNum(prevEff);
          const nextTxt = nextVal === 0 ? t.zeroLimitText : fmtNum(nextVal);
          loweredOrDisabled.push(`${label}: ${prevTxt} → ${nextTxt}`);
        }
      }
    }
    return { diffs, loweredOrDisabled };
  }

  function syncFormValuesFromDraft() {
    const onEl = byId('v1421On');
    if (onEl) onEl.checked = !!draft.enabled;
    const backpack = byId('v1421Backpack');
    if (backpack) backpack.checked = !!draft.backpack;

    for (const f of FIELDS) {
      const el = byId(f.inputId);
      const valStr = String(draft[f.draftKey] ?? '');
      if (el && el.value !== valStr) el.value = valStr;
      const resetBtn = byId(f.resetId);
      if (resetBtn) resetBtn.hidden = valStr.trim() === '';
    }

    const rangeEl = byId('v1421GoldRange');
    if (rangeEl) {
      const p = parseFieldValue(FIELDS[0], draft.goldRadius);
      if (p.ok) rangeEl.value = String(p.value !== null ? p.value : FIELDS[0].base);
    }
  }

  function setSubmittedControlsLocked(locked) {
    const ids = ['v1421On', 'v1421Backpack', 'v1421GoldRange', 'v1421Try', 'v1421Refresh'];
    for (const f of FIELDS) ids.push(f.inputId, f.resetId);
    for (const id of ids) {
      const el = byId(id);
      if (el) el.disabled = locked;
    }
  }

  function renderFieldNotesAndStatus() {
    const t = lt();
    const { diffs, loweredOrDisabled } = collectDiffRows();
    const isActive = !!draft.enabled && diffs.length > 0;

    const statusBadge = byId('v1421Status');
    if (statusBadge) {
      statusBadge.textContent = !draft.enabled ? t.statusOff : (isActive ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isActive ? ' ok' : '');
    }
    const card = byId('v1421Card');
    if (card) card.classList.toggle('is-modified', isActive);

    for (const f of FIELDS) {
      const noteEl = byId(f.noteId);
      if (!noteEl) continue;
      const row = metaRowFor(f.key);
      const baseVal = row && Number.isFinite(Number(row.base)) ? Number(row.base) : f.base;
      const effVal = row && Number.isFinite(Number(row.effective)) ? Number(row.effective) : baseVal;
      const p = parseFieldValue(f, draft[f.draftKey]);
      const stateEl = f.stateId ? byId(f.stateId) : null;
      if (stateEl) {
        if (p.ok && p.value === null) {
          stateEl.textContent = t.stateInherit;
          stateEl.className = 'bsu-state-pill is-neutral';
        } else if (p.ok && p.value === 0) {
          stateEl.textContent = f.key === 'gold_auto_loot_radius' ? t.stateZeroGold : t.stateZeroLimit;
          stateEl.className = 'bsu-state-pill is-warn';
        } else {
          stateEl.textContent = t.stateCustom;
          stateEl.className = 'bsu-state-pill is-edited';
        }
      }
      const parts = [t.baseShort(fmtNum(baseVal))];
      if (loaded) parts.push(t.effectiveShort(fmtNum(effVal)));
      if (p.ok && p.value === 0) {
        parts.push(f.key === 'gold_auto_loot_radius' ? t.zeroGoldText : t.zeroLimitText);
      } else if (p.ok && p.value === null) {
        parts.push(t.inheritText(fmtNum(baseVal)));
      }
      if (row?.hasOverride && row.overrideValue != null) {
        parts.push(t.overrideShort(fmtNum(row.overrideValue)));
      } else if (row?.hasOverride && Number(row.overrideCount) > 0) {
        parts.push(t.groupOverrideShort(Number(row.overrideCount)));
      }
      if (f.alwaysInd || row?.individualLimitMayApply) {
        parts.push(t.individualNote);
      }
      noteEl.textContent = parts.join(' · ');
    }

    const previewBox = byId('v1421PreviewBox');
    const previewList = byId('v1421PreviewList');
    const compatWarn = byId('v1421CompatWarn');
    if (previewBox) {
      previewBox.hidden = !previewOpen && loweredOrDisabled.length === 0;
    }
    if (previewList) {
      previewList.replaceChildren();
      if (diffs.length === 0) {
        const p = document.createElement('div');
        p.textContent = t.previewEmpty;
        previewList.append(p);
      } else {
        if (!draft.enabled) {
          const note = document.createElement('div');
          note.textContent = t.previewDisabledNote;
          previewList.append(note);
        }
        const ul = document.createElement('ul');
        ul.style.margin = '4px 0 0 18px';
        ul.style.padding = '0';
        for (const d of diffs) {
          const li = document.createElement('li');
          li.textContent = `${d.label}: ${fmtNum(d.baseVal)} → ${d.nextText}`;
          ul.append(li);
        }
        previewList.append(ul);
      }
    }
    if (compatWarn) {
      compatWarn.textContent = t.compatWarn;
      compatWarn.hidden = loweredOrDisabled.length === 0;
    }
  }

  function renderLoadError() {
    const box = byId('v1421LoadErr');
    const txt = byId('v1421LoadErrText');
    const retryBtn = byId('v1421Retry');
    const t = lt();
    if (txt) txt.textContent = t.errLoad;
    if (retryBtn) retryBtn.textContent = t.retry;
    if (box) box.hidden = !loadFailed;
  }

  function applyLang() {
    const t = lt();
    const set = (id, text) => {
      const el = byId(id);
      if (el) el.textContent = text;
    };
    set('btnJumpQolLimits', t.btn);
    set('v1421Title', t.title);
    set('v1421GlobalBadge', t.serverWide);
    set('v1421OnLabel', t.on);
    set('v1421Try', t.tryBtn);
    set('v1421Refresh', t.refresh);
    set('v1421IntroHint', t.introHint);
    set('v1421ZeroVsEmptyText', t.zeroVsEmpty);
    set('v1421Main', t.main);
    set('v1421GoldHint', t.goldHint);
    set('v1421BackpackLabel', t.backpack);
    set('v1421BackpackHint', t.backpackHint);
    set('v1421Second', t.second);
    set('v1421More', t.more);
    set('v1421PreviewTitle', t.previewTitle);

    for (const f of FIELDS) {
      const lblText = t[f.i18nKey];
      set(f.lblId, lblText);
      const inp = byId(f.inputId);
      if (inp) inp.placeholder = String(f.base);
      const resetBtn = byId(f.resetId);
      if (resetBtn) resetBtn.setAttribute('aria-label', t.resetFieldAria(lblText));
    }

    const goldRange = byId('v1421GoldRange');
    const goldVal = byId('v1421GoldVal');
    if (goldRange) goldRange.setAttribute('aria-label', t.goldLbl);
    if (goldVal) goldVal.setAttribute('aria-label', t.goldLbl);

    renderLoadError();
    renderFieldNotesAndStatus();
    validateDraft(false);
  }

  async function load(opts = {}) {
    if (typeof BS14 === 'undefined' || typeof BS14.getSection !== 'function') return false;
    const isCurrent = loadReq.begin();
    const signal = opts.silent
      ? undefined
      : (opts.signal || (typeof studioSignal !== 'undefined' ? studioSignal : undefined));

    const res = await BS14.getSection(SLUG, { signal, isCurrent });
    if (!isCurrent()) return false;
    if (!res || !res.ok || !res.data) {
      if (!opts.silent) {
        loadFailed = true;
        renderLoadError();
      }
      return false;
    }

    loadFailed = false;
    renderLoadError();

    const nextSaved = configToDraft(res.data.config);
    const keepDraft = opts.keepDraft === true && loaded && isDirty();
    saved = nextSaved;
    lastMeta = res.data.meta || null;
    loaded = true;
    if (!keepDraft) {
      draft = structuredClone(saved);
      syncFormValuesFromDraft();
    }
    renderFieldNotesAndStatus();
    validateDraft(false);

    if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline('qol', { limits: structuredClone(saved) });
    }
    return true;
  }

  async function save(opts = {}) {
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const v = validateDraft(true);
    if (!v.ok) return false;

    const { loweredOrDisabled } = collectDiffRows();
    if (loweredOrDisabled.length > 0 && !opts.skipConfirm && typeof bsConfirm === 'function') {
      const t = lt();
      const confirmed = await bsConfirm(t.confirmLowerBody(loweredOrDisabled.join('\n')), {
        title: t.confirmLowerTitle,
        okText: t.confirmLowerOk,
        cancelText: t.confirmLowerCancel,
        danger: true,
      });
      if (!confirmed) return false;
    }

    const payload = buildPayloadFromValidation(v);
    saving = true;
    setSubmittedControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data) {
        const t = lt();
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? t.errConflict
          : (res?.message || t.errSave);
        if (typeof toast === 'function') toast(msg, 'err');
        return false;
      }

      const accepted = configToDraft(res.data.config);
      saved = structuredClone(accepted);
      draft = structuredClone(accepted);
      if (res.data.meta !== undefined) lastMeta = res.data.meta;
      loaded = true;
      loadFailed = false;
      syncFormValuesFromDraft();
      renderLoadError();
      renderFieldNotesAndStatus();
      validateDraft(false);

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') {
          studioNav.patchBaseline('qol', { limits: structuredClone(saved) });
        }
        if (typeof studioNav.syncUnsavedBar === 'function') {
          studioNav.syncUnsavedBar();
        }
      }
      if (!opts.silentToast && typeof toast === 'function') {
        toast(lt().toastSaved);
      }
      return true;
    } finally {
      saving = false;
      setSubmittedControlsLocked(false);
    }
  }

  function discard() {
    draft = structuredClone(saved);
    syncFormValuesFromDraft();
    renderFieldNotesAndStatus();
    validateDraft(false);
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh('qol');
    }
  }

  function notifyQolDraft() {
    for (const f of FIELDS) {
      const resetBtn = byId(f.resetId);
      if (resetBtn) resetBtn.hidden = String(draft[f.draftKey] ?? '').trim() === '';
    }
    renderFieldNotesAndStatus();
    validateDraft(false);
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh('qol');
    }
  }

  function focusCard(updateUrl = true) {
    if (typeof v14Deposit !== 'undefined') v14Deposit.route = false;
    routeActive = true;
    if (updateUrl && typeof syncAdminUrl === 'function' && (typeof adminRouteActivated === 'undefined' || adminRouteActivated)) {
      syncAdminUrl(false);
    }
    if (!loaded) load();
    const card = byId('v1421Card');
    const title = byId('v1421Title');
    if (card && typeof card.scrollIntoView === 'function') {
      card.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
    if (title && typeof title.focus === 'function') {
      try { title.focus({ preventScroll: true }); } catch {}
    }
  }

  let wired = false;
  function wireEvents() {
    if (wired) return;
    wired = true;

    const jumpBtn = byId('btnJumpQolLimits');
    if (jumpBtn) {
      jumpBtn.addEventListener('click', () => focusCard(true));
    }

    const onEl = byId('v1421On');
    if (onEl) {
      onEl.onchange = () => {
        draft.enabled = !!onEl.checked;
        notifyQolDraft();
      };
    }

    const goldRange = byId('v1421GoldRange');
    const goldVal = byId('v1421GoldVal');
    const backpack = byId('v1421Backpack');
    if (backpack) backpack.onchange = () => {
      draft.backpack = !!backpack.checked;
      notifyQolDraft();
    };

    if (goldRange) {
      goldRange.oninput = () => {
        draft.goldRadius = String(goldRange.value);
        if (goldVal) goldVal.value = draft.goldRadius;
        notifyQolDraft();
      };
    }

    for (const f of FIELDS) {
      const inp = byId(f.inputId);
      if (inp) {
        inp.oninput = () => {
          draft[f.draftKey] = String(inp.value);
          if (f.key === 'gold_auto_loot_radius' && goldRange) {
            const p = parseFieldValue(f, draft[f.draftKey]);
            if (p.ok) goldRange.value = String(p.value !== null ? p.value : f.base);
          }
          notifyQolDraft();
        };
      }
      const resetBtn = byId(f.resetId);
      if (resetBtn) {
        resetBtn.onclick = () => {
          draft[f.draftKey] = '';
          if (inp) inp.value = '';
          if (f.key === 'gold_auto_loot_radius' && goldRange) {
            goldRange.value = String(f.base);
          }
          notifyQolDraft();
        };
      }
    }

    const tryBtn = byId('v1421Try');
    if (tryBtn) {
      tryBtn.onclick = () => {
        previewOpen = !previewOpen;
        renderFieldNotesAndStatus();
      };
    }

    const refreshBtn = byId('v1421Refresh');
    if (refreshBtn) refreshBtn.onclick = () => load({ keepDraft: isDirty() });

    const retryBtn = byId('v1421Retry');
    if (retryBtn) retryBtn.onclick = () => load({ keepDraft: isDirty() });

    syncFormValuesFromDraft();
    applyLang();
  }

  return {
    FIELDS,
    wireEvents,
    applyLang,
    load,
    save,
    discard,
    readDraft,
    isDirty,
    validate: focusFirst => validateDraft(focusFirst).ok,
    focusCard,
    isRouteActive: () => routeActive,
    setRouteActive: flag => { routeActive = !!flag; },
    isLoaded: () => loaded,
    getMeta: () => lastMeta,
    collectDiffRows,
  };
})();

function wireV14LimitsEvents() { v14Limits.wireEvents(); }
function applyLangV14Limits() { v14Limits.applyLang(); }
function loadV14Limits(opts) { return v14Limits.load(opts); }
function saveV14Limits(opts) { return v14Limits.save(opts); }
function discardV14Limits() { v14Limits.discard(); }
function readV14LimitsDraft() { return v14Limits.readDraft(); }
function isV14LimitsDirty() { return v14Limits.isDirty(); }
function validateV14LimitsDraft(focusFirst) { return v14Limits.validate(focusFirst); }
function focusV14LimitsCard(updateUrl) { v14Limits.focusCard(updateUrl); }
function isV14LimitsRouteActive() { return v14Limits.isRouteActive(); }
function setV14LimitsRouteActive(flag) { v14Limits.setRouteActive(flag); }
