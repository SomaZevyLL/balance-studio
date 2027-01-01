// Balance Studio V14-22 Party play (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_PARTY_I18N = {
  ru: {
    btn: 'Групповая игра',
    title: 'Групповая игра',
    main: 'Здоровье врагов',
    second: 'Количество добычи',
    more: 'Доля опыта в группе',
    on: 'Включить',
    preset: 'Пресеты раздела',
    presetDefault: 'Исходный (база 100%)',
    presetDuo: 'Вдвоём (здоровье врагов 90%)',
    allValues: 'Сводная таблица всех параметров',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: 'База: стандартная игра (100%)',
    leagueScope: 'Слой лиги',
    scalingGroup: 'Масштабирование в группе',
    scalingDesc: 'Влияет только при 2+ участниках рядом. Одиночная игра, редкость и уникальные предметы не затрагиваются.',
    xpCalcBadge: 'Калькулятор состава',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    scopeNote: 'Прибавка здоровья врагов масштабируется как процентный бонус, количество добычи — относительно 1.0×. Одиночное прохождение, редкость и бонус уникальных предметов не изменяются.',
    lifeHint: 'Масштаб прибавки здоровья монстров за каждого дополнительного участника (50…150%). В одиночной игре прибавка всегда +0%.',
    qtyHint: 'Масштаб бонуса количества добычи сверх 1.0× для брони, украшений и камней (50…150%). В одиночной игре всегда ×1.00.',
    xpNote: 'Расчёт доли опыта выполняется по родной формуле веса уровней без повторного применения глобального множителя опыта.',
    xpLvlALbl: 'Уровень игрока',
    xpLvlBLbl: 'Уровень напарников',
    xpCalcLine: (size, shareA, shareB) => size <= 1
      ? 'Одиночное прохождение (1 участник): доля опыта 100%.'
      : `Группа из ${size}: игрок получает ${shareA}% · каждый напарник (${size - 1}) получает ${shareB}%.`,
    prevSizeLbl: 'Участники',
    prevModeLbl: 'Режим',
    prevModeStd: 'Обычный (+23%/игрок)',
    prevModeHm: 'Усложнённый (+53%/игрок)',
    liveColLife: 'Здоровье монстров',
    liveColQty: 'Количество добычи',
    liveColRef: 'Контроль ×1.50 и опыт',
    prevSoloLife: '1 участник (соло): прибавка +0% (без изменений)',
    prevPartyLife: (n, pct, norm, mag, rare, uniq) =>
      `${n} участн. (${pct}%): обычн. +${norm}% · маг. +${mag}% · редк. +${rare}% · уник. +${uniq}%`,
    prevSoloQty: '1 участник (соло): ×1.00 (без изменений)',
    prevPartyQty: (n, pct, before, after) =>
      `${n} участн. (${pct}%): ×${before} → ×${after} (редкость без изменений)`,
    prevRefQty: (pct, refAfter, shareA) =>
      `×1.50 при ${pct}% → ×${refAfter} · доля опыта игрока ${shareA}%`,
    thName: 'Название',
    thMode: 'Тип',
    thValue: 'Значение',
    thAction: 'Сброс',
    modeEditable: 'Настраиваемый',
    modeCalculator: 'Калькулятор',
    resultsRegion: 'Все параметры групповой игры',
    resetFieldAria: lbl => `Вернуть базовое значение: ${lbl}`,
    errLoad: 'Не удалось загрузить параметры групповой игры.',
    errSave: 'Не удалось сохранить параметры групповой игры.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max}.`,
    toastSaved: 'Настройки групповой игры сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
    r_monsterLife: 'Здоровье врагов',
    r_itemQty: 'Количество добычи',
    r_xpShare: 'Доля опыта в группе',
  },
  en: {
    btn: 'Party play',
    title: 'Party play',
    main: 'Monster life',
    second: 'Item quantity',
    more: 'Party experience share',
    on: 'Enable',
    preset: 'Section presets',
    presetDefault: 'Default (base 100%)',
    presetDuo: 'Duo (monster life 90%)',
    allValues: 'All parameters summary table',
    search: 'Search',
    changedOnly: 'Changed only',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: 'Base: standard game (100%)',
    leagueScope: 'League layer',
    scalingGroup: 'Party scaling',
    scalingDesc: 'Applies only with 2+ nearby party members. Solo play, rarity, and unique drop bonuses remain unchanged.',
    xpCalcBadge: 'Roster calculator',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    scopeNote: 'Monster life scales the added percentage bonus; item quantity scales the bonus above 1.0×. Solo play, item rarity, and unique item party bonuses stay unchanged.',
    lifeHint: 'Scales extra monster life per additional party member (50…150%). Solo play always stays at +0%.',
    qtyHint: 'Scales the party item quantity bonus above 1.0× for armour, jewellery, and gems (50…150%). Solo play always stays at ×1.00.',
    xpNote: 'Experience share is calculated with the native level-weight formula without reapplying the global experience multiplier.',
    xpLvlALbl: 'Player level',
    xpLvlBLbl: 'Allies level',
    xpCalcLine: (size, shareA, shareB) => size <= 1
      ? 'Solo play (1 player): 100% experience share.'
      : `Party of ${size}: player gets ${shareA}% · each ally (${size - 1}) gets ${shareB}%.`,
    prevSizeLbl: 'Party size',
    prevModeLbl: 'Mode',
    prevModeStd: 'Standard (+23%/player)',
    prevModeHm: 'Hard Mode (+53%/player)',
    liveColLife: 'Monster life bonus',
    liveColQty: 'Item quantity',
    liveColRef: '×1.50 sample & XP share',
    prevSoloLife: '1 player (solo): +0% bonus (unchanged)',
    prevPartyLife: (n, pct, norm, mag, rare, uniq) =>
      `${n} players (${pct}%): normal +${norm}% · magic +${mag}% · rare +${rare}% · unique +${uniq}%`,
    prevSoloQty: '1 player (solo): ×1.00 (unchanged)',
    prevPartyQty: (n, pct, before, after) =>
      `${n} players (${pct}%): ×${before} → ×${after} (rarity unchanged)`,
    prevRefQty: (pct, refAfter, shareA) =>
      `×1.50 at ${pct}% → ×${refAfter} · player XP share ${shareA}%`,
    thName: 'Name',
    thMode: 'Type',
    thValue: 'Value',
    thAction: 'Reset',
    modeEditable: 'Editable',
    modeCalculator: 'Calculator',
    resultsRegion: 'All party play parameters',
    resetFieldAria: lbl => `Reset to base value: ${lbl}`,
    errLoad: 'Could not load party play settings.',
    errSave: 'Could not save party play settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}.`,
    toastSaved: 'Party play settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
    r_monsterLife: 'Monster life',
    r_itemQty: 'Item quantity',
    r_xpShare: 'Party experience share',
  }
};

const v14Party = (() => {
  const VIEW_KEY = 'v1422';
  const SLUG = 'party';
  const PAGE_SIZE = 12;

  const ROWS = [
    { id: 'party_monster_life_+%'.slice(0), i18n: 'r_monsterLife', labelId: 'v1422Main', hintKey: 'lifeHint', mode: 'I', min: 50, max: 150, base: 100 },
    { id: 'party_item_quantity_factor', i18n: 'r_itemQty', labelId: 'v1422Second', hintKey: 'qtyHint', mode: 'B', min: 50, max: 150, base: 100 },
    { id: 'progression_party_xp_share', i18n: 'r_xpShare', mode: 'R', min: 0, max: 0, base: null },
  ];
  const EDITABLE_ROWS = ROWS.filter(r => r.mode !== 'R');

  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let mounted = false;
  let active = false;
  let loaded = false;
  let loading = false;
  let saving = false;
  let loadFailed = false;
  let navRegistered = false;
  let activeSignal = undefined;
  let rootEl = null;
  let selectedPreset = 'default';
  let previewSize = 2;
  let previewMode = 'standard';
  let xpLevelA = 80;
  let xpLevelB = 70;
  let searchQuery = '';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

  let hdr = null;
  let liveSummary = null;
  let loadErrNotice = null;
  let scalingCard = null;
  let xpCard = null;
  let pagerUi = null;
  let allSumUi = null;
  const sizeButtons = [];

  function makeDefaultFlat() {
    const f = { enabled: false };
    for (const r of EDITABLE_ROWS) f['v:' + r.id] = '';
    return f;
  }

  let savedFlat = makeDefaultFlat();
  let draftFlat = makeDefaultFlat();
  let fieldErrors = {};
  const ctrlMap = new Map();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function pt() {
    return V14_PARTY_I18N[curLang()] || V14_PARTY_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function emitToast(msg, tone) {
    if (!msg) return;
    if (typeof bsToast === 'function') bsToast(msg, tone);
    else if (typeof toast === 'function') toast(msg, tone);
  }

  function configToFlat(cfg) {
    const out = makeDefaultFlat();
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    out.enabled = Boolean(c.enabled);
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    for (const r of EDITABLE_ROWS) {
      const v = vals[r.id];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (Number.isInteger(n) && n >= r.min && n <= r.max && n !== 100) {
        out['v:' + r.id] = String(n);
      }
    }
    return out;
  }

  function readFlatDraft() { return { ...draftFlat }; }

  function isDirty() {
    if (!loaded) return false;
    return JSON.stringify(draftFlat) !== JSON.stringify(savedFlat);
  }

  function parseOptionalInt(raw, min, max) {
    const s = String(raw ?? '').trim();
    if (s === '') return { ok: true, value: null };
    if (!/^-?\d+$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isInteger(n) || n < min || n > max) return { ok: false, value: null };
    return { ok: true, value: n };
  }

  function validateFlat(flat, commitErrors = false) {
    const t = pt();
    const errs = {};
    const values = {};

    for (const r of EDITABLE_ROWS) {
      const k = 'v:' + r.id;
      const parsed = parseOptionalInt(flat[k], r.min, r.max);
      if (!parsed.ok) errs[k] = t.errInt(r.min, r.max);
      else if (parsed.value !== null && parsed.value !== 100) values[r.id] = parsed.value;
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
      },
    };
  }

  function ensureStudioNavRegistered() {
    if (navRegistered || typeof studioNav === 'undefined' || typeof studioNav.register !== 'function') return;
    navRegistered = true;
    studioNav.register(VIEW_KEY, {
      save, discard,
      snapshots: () => bsAdmin.formulaSnapshots(VIEW_KEY, ROWS, pt(), savedFlat, draftFlat)
    });
  }

  function syncNav() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
    updateHeaderDirty();
  }

  function updateHeaderDirty() {
    if (!hdr) return;
    const res = validateFlat(draftFlat, false);
    hdr.setDirtyState({ dirty: isDirty(), valid: res.ok, saving });
  }

  function setControlsLocked(locked) {
    if (hdr) hdr.setLocked(locked);
    for (const [k, c] of ctrlMap.entries()) {
      c.ui.sync(draftFlat[k] ?? '', fieldErrors[k] || '', locked);
    }
    if (!locked) updateHeaderDirty();
  }

  function computeNativeXpShare(size, lvlA, lvlB) {
    const n = Math.max(1, Math.min(6, Math.round(Number(size) || 1)));
    if (n <= 1) return { shareA: 100, shareB: 100 };
    const a = Math.max(1, Math.min(100, Math.round(Number(lvlA) || 80)));
    const b = Math.max(1, Math.min(100, Math.round(Number(lvlB) || 70)));
    const wA = Math.pow(a + 10, 2.71);
    const wB = Math.pow(b + 10, 2.71);
    const total = wA + (n - 1) * wB;
    const fA = total <= 0 ? 1 : Math.min(1, n * wA / total);
    const fB = total <= 0 ? 1 : Math.min(1, n * wB / total);
    return {
      shareA: Math.round(fA * 1000) / 10,
      shareB: Math.round(fB * 1000) / 10,
    };
  }

  function setPartySize(n) {
    previewSize = Math.max(1, Math.min(6, Math.round(Number(n) || 1)));
    for (const btn of sizeButtons) {
      const activeBtn = Number(btn.dataset.partySize) === previewSize;
      btn.classList.toggle('active', activeBtn);
      btn.setAttribute('aria-pressed', activeBtn ? 'true' : 'false');
    }
    updateXpCalculator();
    updatePreview();
    renderAllTable();
  }

  function syncInputsFromDraft() {
    if (hdr?.onInput) hdr.onInput.checked = Boolean(draftFlat.enabled);
    let editCount = 0;
    for (const [k, c] of ctrlMap.entries()) {
      const val = draftFlat[k] ?? '';
      if (val.trim() !== '') editCount++;
      c.ui.sync(val, fieldErrors[k] || '', saving);
    }
    if (scalingCard) scalingCard.setEditCount(editCount);

    updateStatus();
    updateXpCalculator();
    updatePreview();
    renderAllTable();
    updateHeaderDirty();
  }

  function updateStatus() {
    const t = pt();
    const v = validateFlat(draftFlat, false).payload;
    const hasEdits = Object.keys(v.values).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    if (hdr) {
      hdr.setStatus(!draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle), isAct ? 'ok' : '');
    }
    if (loadErrNotice) loadErrNotice.set(t.errLoad, loadFailed, 'danger');
  }

  function updateXpCalculator() {
    const out = byId('v1422XpCalcOut');
    if (!out) return;
    const t = pt();
    const res = computeNativeXpShare(previewSize, xpLevelA, xpLevelB);
    out.textContent = t.xpCalcLine(previewSize, res.shareA, res.shareB);
  }

  function updatePreview() {
    if (!liveSummary) return;
    const t = pt();
    const v = validateFlat(draftFlat, false).payload;
    const lifePct = v.values['party_monster_life_+%'] ?? 100;
    const qtyPct = v.values.party_item_quantity_factor ?? 100;
    const n = Math.max(1, Math.min(6, Math.round(Number(previewSize) || 1)));
    const extra = n - 1;
    const pc = (lastMeta && lastMeta.partyConstants) || {
      normalLife: 50, magicLife: 60, rareLife: 80, uniqueLife: 100, qtyNormalPct: 23, qtyHardModePct: 53,
    };

    if (extra <= 0) {
      liveSummary.setMetric('life', t.prevSoloLife);
      liveSummary.setMetric('qty', t.prevSoloQty);
    } else {
      const scaleLife = base => Math.max(0, Math.round(extra * base * lifePct / 100));
      liveSummary.setMetric(
        'life',
        t.prevPartyLife(n, lifePct, scaleLife(pc.normalLife), scaleLife(pc.magicLife), scaleLife(pc.rareLife), scaleLife(pc.uniqueLife)),
        { tone: lifePct !== 100 ? 'accent' : '' }
      );

      const perPlayer = previewMode === 'hardmode' ? (pc.qtyHardModePct / 100) : (pc.qtyNormalPct / 100);
      const baseQty = 1 + extra * perPlayer;
      const afterQty = 1 + (baseQty - 1) * qtyPct / 100;
      liveSummary.setMetric(
        'qty',
        t.prevPartyQty(n, qtyPct, baseQty.toFixed(2), afterQty.toFixed(2)),
        { tone: qtyPct !== 100 ? 'accent' : '' }
      );
    }

    const refAfter = (1 + (1.5 - 1) * qtyPct / 100).toFixed(2);
    const xp = computeNativeXpShare(n, xpLevelA, xpLevelB);
    liveSummary.setMetric('ref', t.prevRefQty(qtyPct, refAfter, xp.shareA), {
      tone: qtyPct !== 100 ? 'accent' : '',
    });
  }

  function renderAllTable() {
    const tbody = byId('v1422Rows');
    if (!tbody) return;

    const t = pt();
    const q = searchQuery.trim().toLowerCase();
    const xp = computeNativeXpShare(previewSize, xpLevelA, xpLevelB);

    const entries = ROWS.map(r => {
      const isRo = r.mode === 'R';
      const k = 'v:' + r.id;
      const raw = isRo ? '' : (draftFlat[k] ?? '').trim();
      const changed = !isRo && raw !== '';
      return {
        id: r.id,
        flatKey: k,
        isRo,
        label: t[r.i18n],
        modeText: isRo ? t.modeCalculator : t.modeEditable,
        valText: isRo ? `${xp.shareA}% / ${xp.shareB}%` : (changed ? `${raw}%` : '100%'),
        changed,
        searchText: `${t[r.i18n]} ${V14_PARTY_I18N.ru[r.i18n]} ${V14_PARTY_I18N.en[r.i18n]}`.toLowerCase(),
      };
    });

    const filtered = entries.filter(e => {
      if (changedOnly && !e.changed) return false;
      if (q && !e.searchText.includes(q)) return false;
      return true;
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    const editedTotal = entries.filter(e => e.changed).length;
    allSumUi?.setCount(entries.length, editedTotal);

    const rowEls = [];
    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'muted';
      td.textContent = t.noResults;
      tr.append(td);
      rowEls.push(tr);
    } else {
      for (const item of slice) {
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = item.label;
        const tdMode = document.createElement('td');
        tdMode.textContent = item.modeText;
        const tdVal = document.createElement('td');
        tdVal.className = item.changed ? 'mono' : 'muted';
        tdVal.textContent = item.valText;
        const tdAct = document.createElement('td');
        if (!item.isRo) {
          const btn = document.createElement('button');
          btn.type = 'button';
          btn.className = 'bsu-reset-btn' + (item.changed ? ' is-active' : '');
          btn.textContent = '↺';
          btn.disabled = saving || !item.changed;
          btn.setAttribute('aria-label', t.resetFieldAria(item.label));
          btn.onclick = () => {
            draftFlat[item.flatKey] = '';
            delete fieldErrors[item.flatKey];
            syncInputsFromDraft();
            syncNav();
          };
          tdAct.append(btn);
        } else {
          const sp = BSUI.el('span', 'muted', '—');
          tdAct.append(sp);
        }
        tr.append(tdName, tdMode, tdVal, tdAct);
        rowEls.push(tr);
      }
    }

    tbody.replaceChildren(...rowEls);
    if (pagerUi) pagerUi.update(tablePage, totalPages, loading);
  }

  function applyPreset(presetId, notifyUser = false) {
    selectedPreset = presetId || 'default';
    const next = makeDefaultFlat();
    next.enabled = Boolean(draftFlat.enabled);
    if (selectedPreset === 'duo') {
      next['v:party_monster_life_+%'] = '90';
    }
    draftFlat = next;
    fieldErrors = {};
    if (hdr?.presetSel) hdr.presetSel.value = selectedPreset;
    syncInputsFromDraft();
    syncNav();
    if (notifyUser) {
      const t = pt();
      emitToast(t.toastPresetApplied(selectedPreset === 'duo' ? t.presetDuo : t.presetDefault), 'ok');
    }
  }

  function buildSliderRow(row) {
    const flatKey = 'v:' + row.id;
    const numId = 'v1422_f_' + row.i18n;
    const ui = BSUI.createParamRow({
      formulaId: row.id,
      fieldKey: flatKey,
      inputId: numId,
      rangeId: numId + '_rng',
      labelId: row.labelId,
      hintId: 'v1422_' + row.hintKey,
      errId: numId + '_err',
      min: row.min,
      max: row.max,
      step: 1,
      baseValue: 100,
      defaultSlider: 100,
      unit: '%',
      rangeText: `${row.min}–${row.max}%`,
      onChange: raw => {
        draftFlat[flatKey] = String(raw ?? '');
        validateFlat(draftFlat, true);
        syncInputsFromDraft();
        syncNav();
      },
    });
    ctrlMap.set(flatKey, { ui, row, flatKey });
    return ui.el;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();
    sizeButtons.length = 0;
    root.classList.add('bsu-sheet');

    hdr = BSUI.createEditorHeader({
      prefix: 'v1422',
      titleId: 'v1422Title',
      statusId: 'v1422Status',
      descId: 'v1422ScopeNote',
      onId: 'v1422On',
      onLabelId: 'v1422OnLbl',
      presetId: 'v1422Preset',
      presetLabelId: 'v1422PresetLbl',
      presetBtnId: 'v1422PresetBtn',
      presetApplyId: 'v1422PresetApply',
      badges: [{ id: 'v1422ScopeBadge', className: 'bsu-scope-badge' }],
      presets: [
        { value: 'default', optId: 'v1422OptDefault' },
        { value: 'duo', optId: 'v1422OptDuo' },
      ],
      onToggle: checked => {
        draftFlat.enabled = checked;
        updateStatus();
        syncNav();
      },
      onApplyPreset: val => applyPreset(val, true),
      onSave: () => save(),
      onDiscard: () => discard(),
    });

    loadErrNotice = BSUI.createNotice({
      id: 'v1422LoadErr',
      textId: 'v1422LoadErrText',
      retryId: 'v1422Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => load({ keepDraft: isDirty() }),
    });

    // Live party size segmented switcher (1..6) + league mode selector
    const sizeCtrlWrap = BSUI.el('div', 'bsu-live-ctrl');
    const sizeLbl = BSUI.el('span');
    sizeLbl.id = 'v1422PrevSizeLbl';
    const segGroup = BSUI.el('div', 'bsu-seg-group');
    segGroup.id = 'v1422PrevSizeGroup';
    segGroup.setAttribute('role', 'group');
    for (let n = 1; n <= 6; n++) {
      const btn = BSUI.el('button', 'bsu-seg-btn' + (n === previewSize ? ' active' : ''), String(n));
      btn.type = 'button';
      btn.id = 'v1422SizeBtn' + n;
      btn.dataset.partySize = String(n);
      btn.setAttribute('aria-pressed', n === previewSize ? 'true' : 'false');
      btn.onclick = () => setPartySize(n);
      sizeButtons.push(btn);
      segGroup.append(btn);
    }
    sizeCtrlWrap.append(sizeLbl, segGroup);

    const modeCtrlWrap = BSUI.el('label', 'bsu-live-ctrl');
    const modeLbl = BSUI.el('span');
    modeLbl.id = 'v1422PrevModeLbl';
    const modeSel = document.createElement('select');
    modeSel.id = 'v1422PrevMode';
    const optStd = document.createElement('option');
    optStd.value = 'standard';
    optStd.id = 'v1422OptStd';
    const optHm = document.createElement('option');
    optHm.value = 'hardmode';
    optHm.id = 'v1422OptHm';
    modeSel.append(optStd, optHm);
    modeCtrlWrap.append(modeLbl, modeSel);

    liveSummary = BSUI.createLiveSummary({
      id: 'v1422PreviewBox',
      titleId: 'v1422PrevTitle',
      baseId: 'v1422BaseBadge',
      cols: 3,
      controls: [sizeCtrlWrap, modeCtrlWrap],
      items: [
        { key: 'life', valueId: 'v1422PrevLife' },
        { key: 'qty', valueId: 'v1422PrevQty' },
        { key: 'ref', valueId: 'v1422PrevRef' },
      ],
    });

    const grid = BSUI.createGroupGrid('bsu-stretch');

    // Card 1: Party scaling sliders
    scalingCard = BSUI.createGroupCard({ id: 'v1422CardScaling', titleId: 'v1422ScalingTitle' });
    scalingCard.body.append(buildSliderRow(ROWS[0]), buildSliderRow(ROWS[1]));

    // Card 2: Built-in Experience Share Calculator (formula 431) — visible inline, zero triple "Read only"
    xpCard = BSUI.createGroupCard({
      id: 'v1422CardXp',
      titleId: 'v1422More',
      scopeBadgeId: 'v1422XpBadge',
    });
    xpCard.el.setAttribute('data-formula-id', 'progression_party_xp_share');

    const xpBox = BSUI.el('div', 'bsu-inspector');
    const xpInputs = BSUI.el('div', 'bsu-inspector-inputs');

    const lvlALbl = BSUI.el('label', 'bsu-inspector-field');
    const lvlATxt = BSUI.el('span');
    lvlATxt.id = 'v1422XpLvlALbl';
    const lvlAIn = document.createElement('input');
    lvlAIn.id = 'v1422XpLvlA';
    lvlAIn.type = 'number';
    lvlAIn.min = '1';
    lvlAIn.max = '100';
    lvlAIn.step = '1';
    lvlAIn.value = String(xpLevelA);
    lvlALbl.append(lvlATxt, lvlAIn);

    const lvlBLbl = BSUI.el('label', 'bsu-inspector-field');
    const lvlBTxt = BSUI.el('span');
    lvlBTxt.id = 'v1422XpLvlBLbl';
    const lvlBIn = document.createElement('input');
    lvlBIn.id = 'v1422XpLvlB';
    lvlBIn.type = 'number';
    lvlBIn.min = '1';
    lvlBIn.max = '100';
    lvlBIn.step = '1';
    lvlBIn.value = String(xpLevelB);
    lvlBLbl.append(lvlBTxt, lvlBIn);

    xpInputs.append(lvlALbl, lvlBLbl);

    const xpOut = BSUI.el('div', 'bsu-inspector-out');
    xpOut.id = 'v1422XpCalcOut';

    xpBox.append(xpInputs, xpOut);
    xpCard.body.append(xpBox);

    grid.append(scalingCard.el, xpCard.el);

    // Collapsible All Values table
    const tableCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = document.createElement('details');
    allDet.id = 'v1422AllDet';
    allDet.className = 'bsu-table-details';
    allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1422AllSummary',
      titleId: 'v1422AllSumTitle',
      countId: 'v1422AllCount',
    });
    const allSum = allSumUi.sumEl;

    const filterRow = BSUI.el('div', 'bsu-filter-bar');
    const qIn = document.createElement('input');
    qIn.id = 'v1422Query';
    qIn.type = 'search';
    qIn.maxLength = 80;
    qIn.setAttribute('autocomplete', 'off');

    const chWrap = BSUI.el('label', 'v14-tools');
    const chIn = document.createElement('input');
    chIn.id = 'v1422ChangedOnly';
    chIn.type = 'checkbox';
    const chTxt = BSUI.el('span');
    chTxt.id = 'v1422ChangedOnlyLbl';
    chWrap.append(chIn, chTxt);

    filterRow.append(qIn, chWrap);

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1422Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const headTr = document.createElement('tr');
    for (const thId of ['v1422ThName', 'v1422ThMode', 'v1422ThVal', 'v1422ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headTr.append(th);
    }
    thead.append(headTr);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1422Rows';
    table.append(thead, tbody);
    region.append(table);

    pagerUi = BSUI.createPager({
      id: 'v1422Pager',
      prevId: 'v1422PrevBtn',
      infoId: 'v1422PageOut',
      nextId: 'v1422NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTable(); } },
      onNext: () => { tablePage++; renderAllTable(); },
    });

    allDet.append(allSum, filterRow, region, pagerUi.el);
    tableCard.append(allDet);

    root.replaceChildren(hdr.el, loadErrNotice.el, liveSummary.el, grid, tableCard);

    modeSel.onchange = () => {
      previewMode = modeSel.value === 'hardmode' ? 'hardmode' : 'standard';
      updatePreview();
    };
    lvlAIn.oninput = () => {
      xpLevelA = Math.max(1, Math.min(100, Number(lvlAIn.value) || 1));
      updateXpCalculator();
      updatePreview();
      renderAllTable();
    };
    lvlBIn.oninput = () => {
      xpLevelB = Math.max(1, Math.min(100, Number(lvlBIn.value) || 1));
      updateXpCalculator();
      updatePreview();
      renderAllTable();
    };
    qIn.oninput = () => { searchQuery = String(qIn.value || '').slice(0, 80); tablePage = 1; renderAllTable(); };
    chIn.onchange = () => { changedOnly = Boolean(chIn.checked); tablePage = 1; renderAllTable(); };

    applyLocalization();
    syncInputsFromDraft();
  }

  function applyLocalization() {
    const t = pt();
    const set = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    set('v1422Btn', t.btn);
    if (hdr) {
      hdr.localize({
        title: t.title,
        desc: t.scopeNote,
        enable: t.on,
        presetsTitle: t.preset,
        presetLabels: { default: t.presetDefault, duo: t.presetDuo },
      });
      if (hdr.scopeBadges[0]) hdr.scopeBadges[0].textContent = t.leagueScope;
    }

    if (liveSummary) {
      liveSummary.localize({
        baseNote: t.baseNote,
        labels: {
          life: t.liveColLife,
          qty: t.liveColQty,
          ref: t.liveColRef,
        },
      });
    }

    set('v1422PrevSizeLbl', t.prevSizeLbl);
    set('v1422PrevModeLbl', t.prevModeLbl);
    set('v1422OptStd', t.prevModeStd);
    set('v1422OptHm', t.prevModeHm);

    if (scalingCard) scalingCard.setHeader(t.scalingGroup, t.scalingDesc);
    if (xpCard) xpCard.setHeader(t.more, t.xpNote, t.xpCalcBadge);
    set('v1422XpLvlALbl', t.xpLvlALbl);
    set('v1422XpLvlBLbl', t.xpLvlBLbl);

    if (loadErrNotice?.actionBtn) loadErrNotice.actionBtn.textContent = t.retry;
    set('v1422LoadErrText', t.errLoad);

    allSumUi?.localize(t.allValues);
    if (!allSumUi) set('v1422AllSumTitle', t.allValues);
    set('v1422ChangedOnlyLbl', t.changedOnly);
    set('v1422ThName', t.thName);
    set('v1422ThMode', t.thMode);
    set('v1422ThVal', t.thValue);
    set('v1422ThAct', t.thAction);
    if (pagerUi) pagerUi.localize({ prev: t.prev, next: t.next });

    const qIn = byId('v1422Query');
    if (qIn) {
      qIn.placeholder = t.search;
      qIn.setAttribute('aria-label', t.search);
    }
    const reg = byId('v1422Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

    for (const r of EDITABLE_ROWS) {
      const c = ctrlMap.get('v:' + r.id);
      if (!c) continue;
      const lbl = t[r.i18n];
      c.ui.localize({
        label: lbl,
        hint: t[r.hintKey],
        resetAria: t.resetFieldAria(lbl),
        rangeText: `${r.min}–${r.max}%`,
      });
    }

    validateFlat(draftFlat, true);
    syncInputsFromDraft();
  }

  async function load(opts = {}) {
    if (typeof BS14 === 'undefined' || typeof BS14.getSection !== 'function') return false;
    const isCurrent = loadReq.begin();
    const sig = opts.signal || (activeSignal && !activeSignal.aborted ? activeSignal : undefined);
    loading = true;
    const res = await BS14.getSection(SLUG, { signal: sig, isCurrent });
    if (!isCurrent()) return false;
    loading = false;

    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      loadFailed = true;
      updateStatus();
      return false;
    }

    const firstLoad = !loaded;
    const keepDraft = opts.keepDraft === true && loaded && isDirty();
    lastMeta = res.data.meta || lastMeta;
    savedFlat = configToFlat(res.data.config);
    loaded = true;
    loadFailed = false;

    if (!keepDraft) {
      draftFlat = { ...savedFlat };
      fieldErrors = {};
      syncInputsFromDraft();
    } else {
      updateStatus();
      updateXpCalculator();
      updatePreview();
      renderAllTable();
      updateHeaderDirty();
    }

    ensureStudioNavRegistered();
    if (firstLoad && typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
      studioNav.baseline(VIEW_KEY, readFlatDraft);
    } else if (!keepDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, { ...savedFlat });
    }
    updateHeaderDirty();
    if (rootEl && typeof BSUI !== 'undefined') BSUI.consumeFocusField(rootEl);
    return true;
  }

  async function save(opts = {}) {
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const v = validateFlat(draftFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      const firstErr = Object.values(v.errors)[0] || pt().errSave;
      emitToast(firstErr, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? pt().errConflict
          : (res?.message || pt().errSave);
        emitToast(msg, 'err');
        return false;
      }

      if (res.data.meta !== undefined) lastMeta = res.data.meta;
      const accepted = configToFlat(res.data.config);
      savedFlat = { ...accepted };
      draftFlat = { ...accepted };
      loaded = true;
      loadFailed = false;
      fieldErrors = {};
      syncInputsFromDraft();

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(pt().toastSaved, 'ok');
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
    }
  }

  function discard() {
    draftFlat = { ...savedFlat };
    fieldErrors = {};
    selectedPreset = 'default';
    if (hdr?.presetSel) hdr.presetSel.value = 'default';
    syncInputsFromDraft();
    syncNav();
  }

  function mount(root) { buildDom(root); }

  function enter(root, signal) {
    active = true;
    activeSignal = signal || (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted ? studioSignal : undefined);
    buildDom(root);
    applyLocalization();
    load({ signal: activeSignal, keepDraft: isDirty() });
    if (typeof BSUI !== 'undefined') BSUI.consumeFocusField(root);
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
    hdr?.closePresets();
    loadReq.cancel();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: VIEW_KEY,
      tab: 'difficulty',
      key: SLUG,
      readOnly: false,
      title: {
        ru: V14_PARTY_I18N.ru.title,
        en: V14_PARTY_I18N.en.title,
      },
      aliases: 'кооп пати группа coop party multiplayer xp',
      mount,
      enter,
      localize,
      leave,
    });
  }

  return {
    mount,
    enter,
    localize,
    leave,
    load,
    save,
    discard,
    applyPreset,
    setPartySize,
    readDraft: readFlatDraft,
    isDirty,
    getState: () => ({
      loaded, loading, loadFailed, active, selectedPreset, previewSize, previewMode,
      saved: { ...savedFlat },
      draft: { ...draftFlat },
    }),
    root: () => rootEl,
  };
})();

if (typeof window !== 'undefined') window.v14Party = v14Party;
