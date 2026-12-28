// Balance Studio V14-22 Party play (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_PARTY_I18N = {
  ru: {
    btn: 'Групповая игра',
    title: 'Групповая игра',
    main: 'Здоровье врагов',
    second: 'Количество добычи',
    more: 'Доля опыта',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetDuo: 'Вдвоём',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    readOnly: 'Только чтение',
    inheritPh: '100%',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    scopeNote: 'Прибавка здоровья врагов масштабируется как процентный бонус, количество добычи — относительно 1.0×. Одиночное прохождение, редкость и бонус уникальных предметов не изменяются.',
    lifeHint: 'Масштаб прибавки здоровья монстров за каждого дополнительного участника (50…150%). В одиночной игре прибавка всегда +0%.',
    qtyHint: 'Масштаб бонуса количества добычи сверх 1.0× для брони, украшений и камней (50…150%). В одиночной игре всегда ×1.00.',
    xpNote: 'Расчёт доли опыта выполняется по родной формуле веса уровней без повторного применения глобального множителя опыта.',
    xpLvlALbl: 'Уровень игрока',
    xpLvlBLbl: 'Уровень напарника',
    xpCalcLine: (size, shareA, shareB) => size <= 1
      ? 'Одиночное прохождение (1 участник): доля опыта 100%.'
      : `Группа из ${size}: доля игрока ${shareA}% · доля напарника ${shareB}% (без повторного глобального множителя).`,
    previewTitle: 'Пример расчёта по размеру группы',
    prevSizeLbl: 'Участников в группе',
    prevModeLbl: 'Режим лиги',
    prevModeStd: 'Обычный (+23% добычи/игрок)',
    prevModeHm: 'Усложнённый (+53% добычи/игрок)',
    prevSoloLife: '1 участник (одиночка): прибавка здоровья +0% (исходные настройки)',
    prevPartyLife: (n, pct, norm, mag, rare, uniq) =>
      `${n} участн. (${pct}%): обычн. +${norm}% · маг. +${mag}% · редк. +${rare}% · уник. +${uniq}%`,
    prevSoloQty: '1 участник (одиночка): множитель добычи ×1.00 (без изменений)',
    prevPartyQty: (n, pct, before, after) =>
      `${n} участн. (${pct}%): количество добычи ×${before} → ×${after} (редкость и уники без изменений)`,
    prevRefQty: (pct, refAfter) =>
      `Контроль шаблона: коэффициент ×1.50 при ${pct}% → ×${refAfter}`,
    thName: 'Название',
    thMode: 'Режим',
    thValue: 'Значение',
    thAction: 'Сброс',
    modeEditable: 'Настраиваемый',
    resultsRegion: 'Все параметры групповой игры',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров групповой игры…',
    errLoad: 'Не удалось загрузить параметры групповой игры.',
    errSave: 'Не удалось сохранить параметры групповой игры.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    toastSaved: 'Настройки групповой игры сохранены.',
    r_monsterLife: 'Здоровье врагов',
    r_itemQty: 'Количество добычи',
    r_xpShare: 'Доля опыта',
  },
  en: {
    btn: 'Party play',
    title: 'Party play',
    main: 'Monster life',
    second: 'Item quantity',
    more: 'Experience share',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetDuo: 'Duo',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    readOnly: 'Read only',
    inheritPh: '100%',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    scopeNote: 'Monster life scales the added percentage bonus; item quantity scales the bonus above 1.0×. Solo play, item rarity, and unique item party bonuses stay unchanged.',
    lifeHint: 'Scales extra monster life per additional party member (50…150%). Solo play always stays at +0%.',
    qtyHint: 'Scales the party item quantity bonus above 1.0× for armour, jewellery, and gems (50…150%). Solo play always stays at ×1.00.',
    xpNote: 'Experience share is calculated with the native level-weight formula without reapplying the global experience multiplier.',
    xpLvlALbl: 'Player level',
    xpLvlBLbl: 'Ally level',
    xpCalcLine: (size, shareA, shareB) => size <= 1
      ? 'Solo play (1 player): 100% experience share.'
      : `Party of ${size}: player share ${shareA}% · ally share ${shareB}% (without reapplying global multiplier).`,
    previewTitle: 'Preview by party size',
    prevSizeLbl: 'Party members',
    prevModeLbl: 'League mode',
    prevModeStd: 'Standard (+23% quantity/player)',
    prevModeHm: 'Hard Mode (+53% quantity/player)',
    prevSoloLife: '1 player (solo): +0% monster life bonus (original settings)',
    prevPartyLife: (n, pct, norm, mag, rare, uniq) =>
      `${n} players (${pct}%): normal +${norm}% · magic +${mag}% · rare +${rare}% · unique +${uniq}%`,
    prevSoloQty: '1 player (solo): item quantity ×1.00 (unchanged)',
    prevPartyQty: (n, pct, before, after) =>
      `${n} players (${pct}%): item quantity ×${before} → ×${after} (rarity and uniques unchanged)`,
    prevRefQty: (pct, refAfter) =>
      `Template reference: factor ×1.50 at ${pct}% → ×${refAfter}`,
    thName: 'Name',
    thMode: 'Mode',
    thValue: 'Value',
    thAction: 'Reset',
    modeEditable: 'Editable',
    resultsRegion: 'All party play parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading party play settings…',
    errLoad: 'Could not load party play settings.',
    errSave: 'Could not save party play settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    toastSaved: 'Party play settings saved.',
    r_monsterLife: 'Monster life',
    r_itemQty: 'Item quantity',
    r_xpShare: 'Experience share',
  }
};

const v14Party = (() => {
  const VIEW_KEY = 'v1422';
  const SLUG = 'party';
  const PAGE_SIZE = 12;

  const ROWS = [
    { id: 'party_monster_life_+%'.slice(0), i18n: 'r_monsterLife', mode: 'I', min: 50, max: 150, base: 100 },
    { id: 'party_item_quantity_factor', i18n: 'r_itemQty', mode: 'B', min: 50, max: 150, base: 100 },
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
  let previewOpen = false;
  let previewSize = 2;
  let previewMode = 'standard';
  let xpLevelA = 80;
  let xpLevelB = 70;
  let searchQuery = '';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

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
    studioNav.register(VIEW_KEY, { save, discard });
  }

  function syncNav() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
  }

  function setControlsLocked(locked) {
    const onEl = byId('v1422On');
    const preEl = byId('v1422Preset');
    if (onEl) onEl.disabled = locked;
    if (preEl) preEl.disabled = locked;
    for (const c of ctrlMap.values()) {
      if (c.num) c.num.disabled = locked;
      if (c.rng) c.rng.disabled = locked;
      if (c.resetBtn) c.resetBtn.disabled = locked;
    }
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

  function syncInputsFromDraft() {
    const onEl = byId('v1422On');
    if (onEl) onEl.checked = Boolean(draftFlat.enabled);

    for (const [k, c] of ctrlMap.entries()) {
      const valStr = draftFlat[k] ?? '';
      if (c.num && c.num.value !== valStr) c.num.value = valStr;
      if (c.rng) {
        const trimmed = valStr.trim();
        if (trimmed === '') {
          c.rng.value = '100';
        } else {
          const n = Number(trimmed);
          if (Number.isFinite(n) && n >= Number(c.rng.min) && n <= Number(c.rng.max)) {
            c.rng.value = String(n);
          }
        }
      }
      if (c.resetBtn) c.resetBtn.hidden = valStr.trim() === '';
      const errText = fieldErrors[k] || '';
      if (c.errEl) { c.errEl.textContent = errText; c.errEl.hidden = !errText; }
      if (c.num) {
        if (errText) {
          c.num.setAttribute('aria-invalid', 'true');
          c.num.setAttribute('aria-describedby', c.errId);
        } else {
          c.num.removeAttribute('aria-invalid');
          c.num.removeAttribute('aria-describedby');
        }
      }
    }

    updateStatus();
    updateXpCalculator();
    updatePreview();
    renderAllTable();
  }

  function updateStatus() {
    const t = pt();
    const v = validateFlat(draftFlat, false).payload;
    const hasEdits = Object.keys(v.values).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    const statusBadge = byId('v1422Status');
    if (statusBadge) {
      statusBadge.textContent = !draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isAct ? ' ok' : '');
    }

    const errBox = byId('v1422LoadErr');
    if (errBox) errBox.hidden = !loadFailed;
  }

  function updateXpCalculator() {
    const out = byId('v1422XpCalcOut');
    if (!out) return;
    const t = pt();
    const res = computeNativeXpShare(previewSize, xpLevelA, xpLevelB);
    out.textContent = t.xpCalcLine(previewSize, res.shareA, res.shareB);
  }

  function updatePreview() {
    const box = byId('v1422PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = pt();
    const v = validateFlat(draftFlat, false).payload;
    const lifePct = v.values['party_monster_life_+%'] ?? 100;
    const qtyPct = v.values.party_item_quantity_factor ?? 100;
    const n = Math.max(1, Math.min(6, Math.round(Number(previewSize) || 1)));
    const extra = n - 1;
    const pc = (lastMeta && lastMeta.partyConstants) || {
      normalLife: 50, magicLife: 60, rareLife: 80, uniqueLife: 100, qtyNormalPct: 23, qtyHardModePct: 53,
    };

    const setLine = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    if (extra <= 0) {
      setLine('v1422PrevLife', t.prevSoloLife);
      setLine('v1422PrevQty', t.prevSoloQty);
    } else {
      const scaleLife = base => Math.max(0, Math.round(extra * base * lifePct / 100));
      setLine('v1422PrevLife', t.prevPartyLife(
        n, lifePct,
        scaleLife(pc.normalLife),
        scaleLife(pc.magicLife),
        scaleLife(pc.rareLife),
        scaleLife(pc.uniqueLife)
      ));

      const perPlayer = previewMode === 'hardmode' ? (pc.qtyHardModePct / 100) : (pc.qtyNormalPct / 100);
      const baseQty = 1 + extra * perPlayer;
      const afterQty = 1 + (baseQty - 1) * qtyPct / 100;
      setLine('v1422PrevQty', t.prevPartyQty(n, qtyPct, baseQty.toFixed(2), afterQty.toFixed(2)));
    }

    const refAfter = (1 + (1.5 - 1) * qtyPct / 100).toFixed(2);
    setLine('v1422PrevRef', t.prevRefQty(qtyPct, refAfter));

    const xp = computeNativeXpShare(n, xpLevelA, xpLevelB);
    setLine('v1422PrevXp', t.xpCalcLine(n, xp.shareA, xp.shareB));
  }

  function renderAllTable() {
    const tbody = byId('v1422Rows');
    const pagerOut = byId('v1422PageOut');
    const prevBtn = byId('v1422PrevBtn');
    const nextBtn = byId('v1422NextBtn');
    if (!tbody) return;

    const t = pt();
    const q = searchQuery.trim().toLowerCase();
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
        modeText: isRo ? t.readOnly : t.modeEditable,
        valText: isRo ? t.readOnly : (changed ? `${raw}%` : '100%'),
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
        if (item.changed) {
          const btn = document.createElement('button');
          btn.type = 'button';
          btn.className = 'btn-sm';
          btn.textContent = '↺';
          btn.setAttribute('aria-label', t.resetFieldAria(item.label));
          btn.onclick = () => {
            draftFlat[item.flatKey] = '';
            delete fieldErrors[item.flatKey];
            syncInputsFromDraft();
            syncNav();
          };
          tdAct.append(btn);
        } else if (item.isRo) {
          const sp = document.createElement('span');
          sp.className = 'muted';
          sp.textContent = t.readOnly;
          tdAct.append(sp);
        }
        tr.append(tdName, tdMode, tdVal, tdAct);
        rowEls.push(tr);
      }
    }

    tbody.replaceChildren(...rowEls);
    if (pagerOut) pagerOut.textContent = `${tablePage} / ${totalPages}`;
    if (prevBtn) prevBtn.disabled = tablePage <= 1;
    if (nextBtn) nextBtn.disabled = tablePage >= totalPages;
  }

  function applyPreset(presetId) {
    selectedPreset = presetId || 'default';
    const next = makeDefaultFlat();
    next.enabled = Boolean(draftFlat.enabled);
    if (selectedPreset === 'duo') {
      next['v:party_monster_life_+%'] = '90';
    }
    draftFlat = next;
    fieldErrors = {};
    const sel = byId('v1422Preset');
    if (sel) sel.value = selectedPreset;
    syncInputsFromDraft();
    syncNav();
  }

  function buildSliderRow(row, labelId, hintId) {
    const flatKey = 'v:' + row.id;
    const numId = 'v1422_f_' + row.i18n;
    const rngId = numId + '_rng';
    const errId = numId + '_err';

    const card = document.createElement('div');
    card.className = 'v14-card';
    card.style.marginBottom = '10px';

    const tools = document.createElement('div');
    tools.className = 'v14-tools';

    const lbl = document.createElement('label');
    lbl.id = labelId;
    lbl.setAttribute('for', numId);
    lbl.style.minWidth = '11rem';
    lbl.style.fontWeight = '600';

    const rng = document.createElement('input');
    rng.id = rngId;
    rng.type = 'range';
    rng.min = String(row.min);
    rng.max = String(row.max);
    rng.step = '1';
    rng.value = '100';

    const num = document.createElement('input');
    num.id = numId;
    num.type = 'number';
    num.min = String(row.min);
    num.max = String(row.max);
    num.step = '1';
    num.inputMode = 'numeric';

    const resetWrap = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = true;
    resetWrap.append(resetBtn);

    tools.append(lbl, rng, num, resetWrap);

    const hint = document.createElement('div');
    hint.id = hintId;
    hint.className = 'muted';
    hint.style.marginTop = '4px';

    const errEl = document.createElement('span');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    rng.oninput = () => {
      const v = Number(rng.value);
      draftFlat[flatKey] = v === 100 ? '' : String(v);
      delete fieldErrors[flatKey];
      syncInputsFromDraft();
      syncNav();
    };
    num.oninput = () => {
      draftFlat[flatKey] = String(num.value ?? '');
      const parsed = parseOptionalInt(draftFlat[flatKey], row.min, row.max);
      if (parsed.ok) delete fieldErrors[flatKey];
      else fieldErrors[flatKey] = pt().errInt(row.min, row.max);
      syncInputsFromDraft();
      syncNav();
    };
    resetBtn.onclick = () => {
      draftFlat[flatKey] = '';
      delete fieldErrors[flatKey];
      syncInputsFromDraft();
      syncNav();
    };

    ctrlMap.set(flatKey, { num, rng, resetBtn, errEl, errId, lblEl: lbl, row });
    card.append(tools, hint, errEl);
    return card;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();

    let titleEl = byId('v1422Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1422Title';
      titleEl.setAttribute('tabindex', '-1');
    }
    titleEl.style.margin = '0';

    const hdrBar = document.createElement('div');
    hdrBar.className = 'v14-tools';
    hdrBar.style.justifyContent = 'space-between';
    hdrBar.style.marginBottom = '10px';

    const leftHdr = document.createElement('div');
    leftHdr.className = 'v14-tools';
    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1422Status';
    statusBadge.className = 'badge';
    const baseBadge = document.createElement('span');
    baseBadge.id = 'v1422BaseBadge';
    baseBadge.className = 'badge';
    leftHdr.append(titleEl, statusBadge, baseBadge);

    const rightHdr = document.createElement('div');
    rightHdr.className = 'v14-tools';

    const onLabel = document.createElement('label');
    onLabel.className = 'v14-tools';
    const onChk = document.createElement('input');
    onChk.id = 'v1422On';
    onChk.type = 'checkbox';
    onChk.className = 'bs-toggle';
    const onTxt = document.createElement('span');
    onTxt.id = 'v1422OnLbl';
    onLabel.append(onChk, onTxt);

    const preLabel = document.createElement('label');
    preLabel.className = 'v14-tools';
    const preTxt = document.createElement('span');
    preTxt.id = 'v1422PresetLbl';
    const preSel = document.createElement('select');
    preSel.id = 'v1422Preset';
    const optDef = document.createElement('option');
    optDef.value = 'default';
    optDef.id = 'v1422OptDefault';
    const optDuo = document.createElement('option');
    optDuo.value = 'duo';
    optDuo.id = 'v1422OptDuo';
    preSel.append(optDef, optDuo);
    preLabel.append(preTxt, preSel);

    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.id = 'v1422PreviewBtn';

    rightHdr.append(onLabel, preLabel, prevBtn);
    hdrBar.append(leftHdr, rightHdr);

    const scopeNote = document.createElement('p');
    scopeNote.id = 'v1422ScopeNote';
    scopeNote.className = 'muted';
    scopeNote.style.margin = '0 0 10px 0';

    const errBox = document.createElement('div');
    errBox.id = 'v1422LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.style.marginBottom = '10px';
    errBox.hidden = true;
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    errRow.style.justifyContent = 'space-between';
    const errTxt = document.createElement('span');
    errTxt.id = 'v1422LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1422Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errTxt, retryBtn);
    errBox.append(errRow);

    // Interactive Preview Box (party size 1..6 + standard/hardmode)
    const previewBox = document.createElement('div');
    previewBox.id = 'v1422PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.style.marginBottom = '12px';
    previewBox.hidden = true;

    const prevTitle = document.createElement('strong');
    prevTitle.id = 'v1422PrevTitle';
    prevTitle.style.display = 'block';
    prevTitle.style.marginBottom = '8px';

    const prevCtrls = document.createElement('div');
    prevCtrls.className = 'v14-row';
    prevCtrls.style.marginBottom = '8px';

    const sizeLbl = document.createElement('label');
    const sizeTxt = document.createElement('span');
    sizeTxt.id = 'v1422PrevSizeLbl';
    const sizeSel = document.createElement('select');
    sizeSel.id = 'v1422PrevSize';
    for (let n = 1; n <= 6; n++) {
      const opt = document.createElement('option');
      opt.value = String(n);
      opt.textContent = String(n);
      if (n === previewSize) opt.selected = true;
      sizeSel.append(opt);
    }
    sizeLbl.append(sizeTxt, sizeSel);

    const modeLbl = document.createElement('label');
    const modeTxt = document.createElement('span');
    modeTxt.id = 'v1422PrevModeLbl';
    const modeSel = document.createElement('select');
    modeSel.id = 'v1422PrevMode';
    const optStd = document.createElement('option');
    optStd.value = 'standard';
    optStd.id = 'v1422OptStd';
    const optHm = document.createElement('option');
    optHm.value = 'hardmode';
    optHm.id = 'v1422OptHm';
    modeSel.append(optStd, optHm);
    modeLbl.append(modeTxt, modeSel);

    prevCtrls.append(sizeLbl, modeLbl);

    const prevLife = document.createElement('div');
    prevLife.id = 'v1422PrevLife';
    prevLife.className = 'mono';
    const prevQty = document.createElement('div');
    prevQty.id = 'v1422PrevQty';
    prevQty.className = 'mono';
    const prevRef = document.createElement('div');
    prevRef.id = 'v1422PrevRef';
    prevRef.className = 'muted';
    const prevXp = document.createElement('div');
    prevXp.id = 'v1422PrevXp';
    prevXp.className = 'muted';

    previewBox.append(prevTitle, prevCtrls, prevLife, prevQty, prevRef, prevXp);

    // 2 editable sliders
    const lifeCard = buildSliderRow(ROWS[0], 'v1422Main', 'v1422LifeHint');
    const qtyCard = buildSliderRow(ROWS[1], 'v1422Second', 'v1422QtyHint');

    // Read-only Experience Share details (closed by default)
    const xpDet = document.createElement('details');
    xpDet.id = 'v1422XpDet';
    xpDet.style.marginBottom = '10px';
    const xpSum = document.createElement('summary');
    xpSum.id = 'v1422More';
    xpSum.style.cursor = 'pointer';

    const xpInner = document.createElement('div');
    xpInner.style.marginTop = '8px';

    const xpHead = document.createElement('div');
    xpHead.className = 'v14-tools';
    xpHead.style.marginBottom = '6px';
    const xpRoBadge = document.createElement('span');
    xpRoBadge.id = 'v1422XpRoBadge';
    xpRoBadge.className = 'badge';
    const xpNote = document.createElement('span');
    xpNote.id = 'v1422XpNote';
    xpNote.className = 'muted';
    xpHead.append(xpRoBadge, xpNote);

    const xpRow = document.createElement('div');
    xpRow.className = 'v14-row';
    xpRow.style.marginBottom = '6px';

    const lvlALbl = document.createElement('label');
    const lvlATxt = document.createElement('span');
    lvlATxt.id = 'v1422XpLvlALbl';
    const lvlAIn = document.createElement('input');
    lvlAIn.id = 'v1422XpLvlA';
    lvlAIn.type = 'number';
    lvlAIn.min = '1';
    lvlAIn.max = '100';
    lvlAIn.step = '1';
    lvlAIn.value = String(xpLevelA);
    lvlALbl.append(lvlATxt, lvlAIn);

    const lvlBLbl = document.createElement('label');
    const lvlBTxt = document.createElement('span');
    lvlBTxt.id = 'v1422XpLvlBLbl';
    const lvlBIn = document.createElement('input');
    lvlBIn.id = 'v1422XpLvlB';
    lvlBIn.type = 'number';
    lvlBIn.min = '1';
    lvlBIn.max = '100';
    lvlBIn.step = '1';
    lvlBIn.value = String(xpLevelB);
    lvlBLbl.append(lvlBTxt, lvlBIn);

    xpRow.append(lvlALbl, lvlBLbl);

    const xpOut = document.createElement('div');
    xpOut.id = 'v1422XpCalcOut';
    xpOut.className = 'mono';

    xpInner.append(xpHead, xpRow, xpOut);
    xpDet.append(xpSum, xpInner);

    // Collapsible All Values table
    const allDet = document.createElement('details');
    allDet.id = 'v1422AllDet';
    const allSum = document.createElement('summary');
    allSum.id = 'v1422AllSummary';
    allSum.style.cursor = 'pointer';

    const filterRow = document.createElement('div');
    filterRow.className = 'v14-row';
    filterRow.style.margin = '8px 0';

    const qWrap = document.createElement('label');
    const qLbl = document.createElement('span');
    qLbl.id = 'v1422QueryLbl';
    const qIn = document.createElement('input');
    qIn.id = 'v1422Query';
    qIn.type = 'search';
    qIn.maxLength = 80;
    qIn.setAttribute('autocomplete', 'off');
    qWrap.append(qLbl, qIn);

    const chWrap = document.createElement('label');
    chWrap.className = 'v14-tools';
    const chIn = document.createElement('input');
    chIn.id = 'v1422ChangedOnly';
    chIn.type = 'checkbox';
    const chTxt = document.createElement('span');
    chTxt.id = 'v1422ChangedOnlyLbl';
    chWrap.append(chIn, chTxt);

    filterRow.append(qWrap, chWrap);

    const region = document.createElement('div');
    region.id = 'v1422Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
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

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    pager.style.marginTop = '8px';
    const pPrev = document.createElement('button');
    pPrev.id = 'v1422PrevBtn';
    pPrev.type = 'button';
    pPrev.className = 'btn-sm';
    const pOut = document.createElement('output');
    pOut.id = 'v1422PageOut';
    pOut.setAttribute('aria-live', 'polite');
    pOut.textContent = '1 / 1';
    const pNext = document.createElement('button');
    pNext.id = 'v1422NextBtn';
    pNext.type = 'button';
    pNext.className = 'btn-sm';
    pager.append(pPrev, pOut, pNext);

    allDet.append(allSum, filterRow, region, pager);

    root.replaceChildren(
      hdrBar,
      scopeNote,
      errBox,
      previewBox,
      lifeCard,
      qtyCard,
      xpDet,
      allDet
    );

    // Wire events once (never resetting studioSignal in local handlers).
    onChk.onchange = () => {
      draftFlat.enabled = Boolean(onChk.checked);
      updateStatus();
      syncNav();
    };
    preSel.onchange = () => applyPreset(preSel.value);
    prevBtn.onclick = () => {
      previewOpen = !previewOpen;
      updatePreview();
    };
    sizeSel.onchange = () => {
      previewSize = Math.max(1, Math.min(6, Number(sizeSel.value) || 1));
      updateXpCalculator();
      updatePreview();
    };
    modeSel.onchange = () => {
      previewMode = modeSel.value === 'hardmode' ? 'hardmode' : 'standard';
      updatePreview();
    };
    lvlAIn.oninput = () => {
      xpLevelA = Math.max(1, Math.min(100, Number(lvlAIn.value) || 1));
      updateXpCalculator();
      updatePreview();
    };
    lvlBIn.oninput = () => {
      xpLevelB = Math.max(1, Math.min(100, Number(lvlBIn.value) || 1));
      updateXpCalculator();
      updatePreview();
    };
    qIn.oninput = () => {
      searchQuery = String(qIn.value || '').slice(0, 80);
      tablePage = 1;
      renderAllTable();
    };
    chIn.onchange = () => {
      changedOnly = Boolean(chIn.checked);
      tablePage = 1;
      renderAllTable();
    };
    pPrev.onclick = () => {
      if (tablePage > 1) {
        tablePage--;
        renderAllTable();
      }
    };
    pNext.onclick = () => {
      tablePage++;
      renderAllTable();
    };
    retryBtn.onclick = () => load({ keepDraft: isDirty() });
  }

  function applyLocalization() {
    const t = pt();
    const set = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    set('v1422Title', t.title);
    set('v1422BaseBadge', t.baseNote);
    set('v1422OnLbl', t.on);
    set('v1422PresetLbl', t.preset);
    set('v1422OptDefault', t.presetDefault);
    set('v1422OptDuo', t.presetDuo);
    set('v1422PreviewBtn', t.preview);
    set('v1422ScopeNote', t.scopeNote);
    set('v1422LoadErrText', t.errLoad);
    set('v1422Retry', t.retry);
    set('v1422PrevTitle', t.previewTitle);
    set('v1422PrevSizeLbl', t.prevSizeLbl);
    set('v1422PrevModeLbl', t.prevModeLbl);
    set('v1422OptStd', t.prevModeStd);
    set('v1422OptHm', t.prevModeHm);
    set('v1422Main', t.main);
    set('v1422LifeHint', t.lifeHint);
    set('v1422Second', t.second);
    set('v1422QtyHint', t.qtyHint);
    set('v1422More', t.more);
    set('v1422XpRoBadge', t.readOnly);
    set('v1422XpNote', t.xpNote);
    set('v1422XpLvlALbl', t.xpLvlALbl);
    set('v1422XpLvlBLbl', t.xpLvlBLbl);
    set('v1422AllSummary', t.allValues);
    set('v1422QueryLbl', t.search);
    set('v1422ChangedOnlyLbl', t.changedOnly);
    set('v1422ThName', t.thName);
    set('v1422ThMode', t.thMode);
    set('v1422ThVal', t.thValue);
    set('v1422ThAct', t.thAction);
    set('v1422PrevBtn', t.prev);
    set('v1422NextBtn', t.next);

    for (const r of EDITABLE_ROWS) {
      const c = ctrlMap.get('v:' + r.id);
      if (!c) continue;
      const lbl = t[r.i18n];
      if (c.num) {
        c.num.placeholder = t.inheritPh;
        c.num.setAttribute('aria-label', lbl);
      }
      if (c.rng) c.rng.setAttribute('aria-label', lbl);
      if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
    }

    const onEl = byId('v1422On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    const reg = byId('v1422Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

    const v = validateFlat(draftFlat, true);
    for (const [k, c] of ctrlMap.entries()) {
      const msg = v.errors[k] || '';
      if (c.errEl) { c.errEl.textContent = msg; c.errEl.hidden = !msg; }
    }
    updateStatus();
    updateXpCalculator();
    updatePreview();
    renderAllTable();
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
    }

    ensureStudioNavRegistered();
    if (firstLoad && typeof studioNav !== 'undefined' && typeof studioNav.baseline === 'function') {
      studioNav.baseline(VIEW_KEY, readFlatDraft);
    } else if (!keepDraft && typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline(VIEW_KEY, { ...savedFlat });
    }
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
    const preSel = byId('v1422Preset');
    if (preSel) preSel.value = 'default';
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
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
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
