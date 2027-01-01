// Balance Studio V14-04 Progression Synchronization (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM nodes only, uses BS14.getSection / BS14.saveSection via apiRequest().
const V14_PROG_I18N = {
  ru: {
    btn: 'Синхронизация прогрессии',
    title: 'Синхронизация прогрессии',
    desc: 'Возврат потери XP, кривая штрафа добычи, сверка расхождений и правила активной лиги.',
    liveTitle: 'Живой пример прогрессии',
    liveBase: 'Возврат XP — весь сервер · штраф дропа — персонаж 80 в зоне 60',
    liveRefundLbl: 'Возврат штрафа XP',
    liveDropLbl: 'Кривая штрафа добычи',
    diagSummarySub: 'Сверка базовых и фактических правил (только чтение)',
    ownerFastCamp: 'Ускорение кампании / студия',
    ownerParagon: 'Парагон / студия',
    ownerStudio: 'Слой студии',
    ownerExternal: 'Внешний слой / мод',
    stateWithOwner: (st, owner) => `${st} · владелец: ${owner}`,
    main: 'Опыт',
    second: 'Предел уровня',
    more: 'Очки за уровень',
    refund: 'Вернуть потерю XP · весь сервер',
    drop: 'Сдвиг · потеря за уровень · предел',
    league: 'Правила лиги · опыт камней',
    on: 'Включить',
    refresh: 'Обновить',
    retry: 'Повторить',
    serverWide: 'Весь сервер',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    refundHint: '0% оставляет слот хука свободным и сохраняет стандартный штраф опыта.',
    refundPreview: (pct, after) => `Весь сервер: при штрафе 40% возврат ${pct}% даст ${after}% опыта. Делители 95+ и минимум 1% сохраняются.`,
    refundResetAria: 'Вернуть 0%',
    hookForeign: 'Слот штрафа опыта занят другим модом. Возврат потери XP заблокирован до освобождения слота.',
    hookOurs: 'Слот возврата потери XP активен на всём сервере.',
    dropHint: 'Пустое поле наследует базовое значение сервера.',
    dropOffsetLbl: 'Безопасный сдвиг, ур.',
    dropPerLvlLbl: 'Потеря за уровень, %',
    dropCapLbl: 'Потолок уровня персонажа',
    dropSuppressedBadge: 'Подавлено флагом кампании',
    dropSuppressedNote: 'Флаг «Отключить штраф дропа за высокий уровень в актах» имеет приоритет и сейчас обнуляет штраф добычи.',
    dropExample: (pct, suppressed) => suppressed
      ? `Пример (персонаж 80 в зоне 60): 100% — штраф добычи отключён флагом кампании (кривая дала бы ${pct}%).`
      : `Пример (персонаж 80 в зоне 60): множитель добычи валюты и карт ${pct}% до прочих поправок.`,
    dropFormulaNote: 'Дополнительно активна пользовательская формула штрафа добычи.',
    diagSummary: 'Опыт · уровень · очки',
    diagMismatchBadge: 'Есть расхождение',
    diagSyncBadge: 'Синхронизировано',
    thMetric: 'Показатель',
    thBase: 'База',
    thActual: 'Фактически',
    thState: 'Состояние',
    stateSync: 'Совпадает',
    stateOwned: 'Слой активен',
    stateMismatch: 'Расхождение',
    stateConflict: 'Конфликт внешней правки',
    unavailable: 'Недоступно',
    gemXpLabel: 'Опыт камней',
    flagHardMode: 'Безжалостный режим',
    flagNoBench: 'Без верстака',
    flagNoFlaskRefill: 'Флаконы не восполняются в городе',
    flagPersistsVitals: 'Сохранение здоровья и маны',
    flagVoidDeath: 'Смерть в Пустоту',
    flagDrops: 'Дроп',
    flagGold: 'Золото',
    flagRarity: 'Редкость',
    flagXpPenaltyFrom: 'Штраф XP с ур.',
    errLoad: 'Не удалось загрузить диагностику прогрессии.',
    errRefund: 'Введите целое число от 0 до 100.',
    errDropOffset: 'Сдвиг должен быть целым числом от 0 до 100 или пустым.',
    errDropPerLvl: 'Потеря за уровень должна быть числом от 0 до 100 с шагом 0.1 или пустой.',
    errDropCap: 'Потолок уровня должен быть целым числом от 1 до 100 или пустым.',
    errConflict: 'Настройки прогрессии изменились или слот штрафа опыта занят другим модом. Обновите блок и повторите.',
    errSave: 'Не удалось сохранить настройки синхронизации прогрессии.',
    toastSaved: 'Настройки синхронизации прогрессии сохранены.',
  },
  en: {
    btn: 'Progression sync',
    title: 'Progression sync',
    desc: 'XP penalty recovery, drop penalty curve, mismatch diagnostics, and active league rules.',
    liveTitle: 'Live progression preview',
    liveBase: 'XP recovery = server-wide · drop curve = lvl 80 in area 60',
    liveRefundLbl: 'XP penalty recovery',
    liveDropLbl: 'Drop penalty curve',
    diagSummarySub: 'Base vs actual server rules (read-only)',
    ownerFastCamp: 'Fast Campaign / Studio',
    ownerParagon: 'Paragon / Studio',
    ownerStudio: 'Studio layer',
    ownerExternal: 'External layer / mod',
    stateWithOwner: (st, owner) => `${st} · owner: ${owner}`,
    main: 'Experience',
    second: 'Level cap',
    more: 'Points per level',
    refund: 'Recover lost XP · server-wide',
    drop: 'Offset · loss per level · cap',
    league: 'League rules · gem XP',
    on: 'Enable',
    refresh: 'Refresh',
    retry: 'Retry',
    serverWide: 'Server-wide',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    refundHint: '0% keeps the hook slot free and leaves the standard level XP penalty unchanged.',
    refundPreview: (pct, after) => `Server-wide: at a 40% penalty, ${pct}% recovery yields ${after}% XP. Level 95+ divisors and the 1% floor stay intact.`,
    refundResetAria: 'Reset to 0%',
    hookForeign: 'Another mod owns the XP penalty hook slot. XP penalty recovery stays blocked until that slot is free.',
    hookOurs: 'Server-wide XP penalty recovery hook is active.',
    dropHint: 'Leave a field empty to inherit the server default.',
    dropOffsetLbl: 'Safe level offset',
    dropPerLvlLbl: 'Loss per level, %',
    dropCapLbl: 'Character level cap',
    dropSuppressedBadge: 'Suppressed by campaign flag',
    dropSuppressedNote: 'The campaign high-level drop penalty toggle takes priority and currently disables the drop penalty curve.',
    dropExample: (pct, suppressed) => suppressed
      ? `Example (level 80 character in area 60): 100% — drop penalty disabled by campaign flag (curve would yield ${pct}%).`
      : `Example (level 80 character in area 60): currency and card drop multiplier is ${pct}% before other modifiers.`,
    dropFormulaNote: 'A custom drop penalty formula override is also active.',
    diagSummary: 'Experience · level · points',
    diagMismatchBadge: 'Mismatch detected',
    diagSyncBadge: 'In sync',
    thMetric: 'Metric',
    thBase: 'Base',
    thActual: 'Actual',
    thState: 'Status',
    stateSync: 'In sync',
    stateOwned: 'Layer active',
    stateMismatch: 'Mismatch',
    stateConflict: 'External edit conflict',
    unavailable: 'Unavailable',
    gemXpLabel: 'Gem XP',
    flagHardMode: 'Ruthless mode',
    flagNoBench: 'No crafting bench',
    flagNoFlaskRefill: 'No town flask refill',
    flagPersistsVitals: 'Persistent vitals',
    flagVoidDeath: 'Hardcore death to Void',
    flagDrops: 'Drops',
    flagGold: 'Gold',
    flagRarity: 'Rarity',
    flagXpPenaltyFrom: 'XP penalty from lvl',
    errLoad: 'Could not load progression diagnostics.',
    errRefund: 'Enter an integer from 0 to 100.',
    errDropOffset: 'Offset must be an integer from 0 to 100 or empty.',
    errDropPerLvl: 'Loss per level must be between 0 and 100 in steps of 0.1 or empty.',
    errDropCap: 'Character level cap must be an integer from 1 to 100 or empty.',
    errConflict: 'Progression settings changed elsewhere or another mod owns the XP penalty hook. Refresh and retry.',
    errSave: 'Could not save progression synchronization settings.',
    toastSaved: 'Progression synchronization settings saved.',
  }
};

const v14Progression = (() => {
  const SLUG = 'progression';
  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let loaded = false;
  let saving = false;
  let loadFailed = false;
  let routeActive = false;
  let selectedPlayer = '';
  let lastMeta = null;

  function makeDefaultDraft() {
    return {
      enabled: false,
      xpRefundPct: '0',
      dropOffset: '',
      dropPerLvl: '',
      dropCap: '',
    };
  }

  let saved = makeDefaultDraft();
  let draft = makeDefaultDraft();

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    return 'ru';
  }

  function pt() {
    return V14_PROG_I18N[curLang()] || V14_PROG_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function fmtNum(val) {
    const n = Number(val);
    if (!Number.isFinite(n)) return '—';
    return String(Math.round(n * 1000) / 1000);
  }

  function configToDraft(cfg) {
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    const d = c.drop && typeof c.drop === 'object' ? c.drop : {};
    const refundNum = Number(c.xpRefundPct);
    const refund = Number.isInteger(refundNum) && refundNum >= 0 && refundNum <= 100 ? String(refundNum) : '0';
    return {
      enabled: !!c.enabled,
      xpRefundPct: refund,
      dropOffset: d.drop_penalty_level_offset != null ? String(d.drop_penalty_level_offset) : '',
      dropPerLvl: d.drop_penalty_per_level_pct != null ? String(d.drop_penalty_per_level_pct) : '',
      dropCap: d.drop_penalty_character_level_cap != null ? String(d.drop_penalty_character_level_cap) : '',
    };
  }

  function parseOptionalInt(raw, min, max) {
    const s = String(raw ?? '').trim();
    if (s === '') return { ok: true, value: null };
    if (!/^-?\d+$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isInteger(n) || n < min || n > max) return { ok: false, value: null };
    return { ok: true, value: n };
  }

  function parseOptionalStepTenth(raw, min, max) {
    const s = String(raw ?? '').trim().replace(',', '.');
    if (s === '') return { ok: true, value: null };
    if (!/^-?\d+(?:\.\d+)?$/.test(s)) return { ok: false, value: null };
    const n = Number(s);
    if (!Number.isFinite(n) || n < min || n > max) return { ok: false, value: null };
    if (Math.abs(n * 10 - Math.round(n * 10)) > 1e-6) return { ok: false, value: null };
    return { ok: true, value: Math.round(n * 10) / 10 };
  }

  function parseRefundInt(raw) {
    const s = String(raw ?? '').trim();
    if (s === '' || !/^\d+$/.test(s)) return { ok: false, value: 0 };
    const n = Number(s);
    if (!Number.isInteger(n) || n < 0 || n > 100) return { ok: false, value: 0 };
    return { ok: true, value: n };
  }

  function validateDraft(focusFirst = false) {
    const t = pt();
    const refundEl = byId('v1404RefundVal');
    const refundErrEl = byId('v1404RefundErr');
    const offEl = byId('v1404DropOffset');
    const perEl = byId('v1404DropPerLvl');
    const capEl = byId('v1404DropCap');
    const dropErrEl = byId('v1404DropErr');

    const refundRes = parseRefundInt(draft.xpRefundPct);
    const offRes = parseOptionalInt(draft.dropOffset, 0, 100);
    const perRes = parseOptionalStepTenth(draft.dropPerLvl, 0, 100);
    const capRes = parseOptionalInt(draft.dropCap, 1, 100);

    if (refundEl) refundEl.setAttribute('aria-invalid', refundRes.ok ? 'false' : 'true');
    if (refundErrEl) {
      refundErrEl.textContent = refundRes.ok ? '' : t.errRefund;
      refundErrEl.hidden = refundRes.ok;
    }

    if (offEl) offEl.setAttribute('aria-invalid', offRes.ok ? 'false' : 'true');
    if (perEl) perEl.setAttribute('aria-invalid', perRes.ok ? 'false' : 'true');
    if (capEl) capEl.setAttribute('aria-invalid', capRes.ok ? 'false' : 'true');

    let dropErr = '';
    if (!offRes.ok) dropErr = t.errDropOffset;
    else if (!perRes.ok) dropErr = t.errDropPerLvl;
    else if (!capRes.ok) dropErr = t.errDropCap;

    if (dropErrEl) {
      dropErrEl.textContent = dropErr;
      dropErrEl.hidden = !dropErr;
    }

    const ok = refundRes.ok && offRes.ok && perRes.ok && capRes.ok;
    if (!ok && focusFirst) {
      const target = !refundRes.ok ? refundEl : !offRes.ok ? offEl : !perRes.ok ? perEl : capEl;
      if (target && typeof target.focus === 'function') target.focus();
      if (typeof toast === 'function') toast(!refundRes.ok ? t.errRefund : dropErr, 'warn');
    }
    return { ok, refundRes, offRes, perRes, capRes };
  }

  function buildPayloadFromValidation(v) {
    const drop = {};
    if (v.offRes.value !== null) drop.drop_penalty_level_offset = v.offRes.value;
    if (v.perRes.value !== null) drop.drop_penalty_per_level_pct = v.perRes.value;
    if (v.capRes.value !== null) drop.drop_penalty_character_level_cap = v.capRes.value;
    return {
      enabled: !!draft.enabled,
      xpRefundPct: v.refundRes.value,
      drop,
    };
  }

  function readDraft() {
    return {
      enabled: !!draft.enabled,
      xpRefundPct: String(draft.xpRefundPct ?? ''),
      dropOffset: String(draft.dropOffset ?? ''),
      dropPerLvl: String(draft.dropPerLvl ?? ''),
      dropCap: String(draft.dropCap ?? ''),
    };
  }

  function isDirty() {
    if (!loaded) return false;
    return JSON.stringify(readDraft()) !== JSON.stringify(saved);
  }

  function syncFormValuesFromDraft() {
    const onEl = byId('v1404On');
    const rangeEl = byId('v1404RefundRange');
    const valEl = byId('v1404RefundVal');
    const offEl = byId('v1404DropOffset');
    const perEl = byId('v1404DropPerLvl');
    const capEl = byId('v1404DropCap');

    if (onEl) onEl.checked = !!draft.enabled;
    if (valEl && valEl.value !== draft.xpRefundPct) valEl.value = draft.xpRefundPct;
    const parsedRefund = parseRefundInt(draft.xpRefundPct);
    if (rangeEl && parsedRefund.ok) rangeEl.value = String(parsedRefund.value);
    if (offEl && offEl.value !== draft.dropOffset) offEl.value = draft.dropOffset;
    if (perEl && perEl.value !== draft.dropPerLvl) perEl.value = draft.dropPerLvl;
    if (capEl && capEl.value !== draft.dropCap) capEl.value = draft.dropCap;
  }

  function setSubmittedControlsLocked(locked) {
    for (const id of ['v1404On', 'v1404RefundRange', 'v1404RefundVal', 'v1404RefundReset', 'v1404DropOffset', 'v1404DropPerLvl', 'v1404DropCap']) {
      const el = byId(id);
      if (el) el.disabled = locked;
    }
  }

  function renderStatusAndPreviews() {
    const t = pt();
    const parsedRefund = parseRefundInt(draft.xpRefundPct);
    const refundPct = parsedRefund.ok ? parsedRefund.value : 0;
    const hasAnyDrop = draft.dropOffset.trim() !== '' || draft.dropPerLvl.trim() !== '' || draft.dropCap.trim() !== '';
    const isActive = !!draft.enabled && (refundPct > 0 || hasAnyDrop);

    const statusBadge = byId('v1404Status');
    if (statusBadge) {
      statusBadge.textContent = !draft.enabled ? t.statusOff : (isActive ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isActive ? ' ok' : '');
    }

    const resetBtn = byId('v1404RefundReset');
    if (resetBtn) {
      resetBtn.hidden = refundPct === 0 && draft.xpRefundPct.trim() === '0';
      resetBtn.setAttribute('aria-label', t.refundResetAria);
    }

    const previewEl = byId('v1404RefundPreview');
    if (previewEl) {
      if (refundPct > 0) {
        const afterPct = Math.round((0.4 + 0.6 * (refundPct / 100)) * 1000) / 10;
        previewEl.textContent = t.refundPreview(refundPct, fmtNum(afterPct));
      } else {
        previewEl.textContent = t.refundHint;
      }
    }

    renderDropPreview();
  }

  function renderDropPreview() {
    const t = pt();
    const campOn = !!byId('dcCampEnabled')?.checked;
    const campDisableDrop = !!byId('dcNoDropPen')?.checked;
    const metaDrop = lastMeta?.dropCurve || null;
    const suppressed = (campOn && campDisableDrop)
      || (metaDrop ? (!!metaDrop.suppressedByCampaign || metaDrop.enabled === false) : false);

    const supBadge = byId('v1404DropSuppressed');
    if (supBadge) {
      supBadge.textContent = t.dropSuppressedBadge;
      supBadge.hidden = !suppressed;
    }
    const supBanner = byId('v1404DropSuppressedBanner');
    if (supBanner) {
      supBanner.textContent = t.dropSuppressedNote;
      supBanner.hidden = !suppressed;
    }

    const offRes = parseOptionalInt(draft.dropOffset, 0, 100);
    const perRes = parseOptionalStepTenth(draft.dropPerLvl, 0, 100);
    const capRes = parseOptionalInt(draft.dropCap, 1, 100);

    const baseOff = metaDrop?.baseOffset ?? 2;
    const basePer = metaDrop?.basePerLevelPct ?? 2.5;
    const baseCap = metaDrop?.baseCap ?? 68;
    const effOff = draft.enabled && offRes.ok && offRes.value !== null ? offRes.value : (metaDrop?.effectiveOffset ?? baseOff);
    const effPer = draft.enabled && perRes.ok && perRes.value !== null ? perRes.value : (metaDrop?.effectivePerLevelPct ?? basePer);
    const effCap = draft.enabled && capRes.ok && capRes.value !== null ? capRes.value : (metaDrop?.effectiveCap ?? baseCap);

    const excess = Math.min(80, effCap) - (60 + effOff);
    const curveMult = excess > 0 ? Math.max(0, 1 - excess * (effPer / 100)) : 1;
    const curvePct = fmtNum(Math.round(curveMult * 10000) / 100);

    const exampleEl = byId('v1404DropExample');
    if (exampleEl) {
      const formulaExtra = metaDrop?.formulaOverrideActive ? ' ' + t.dropFormulaNote : '';
      exampleEl.textContent = t.dropExample(curvePct, suppressed) + formulaExtra;
    }
  }

  function renderDiagnostics() {
    const t = pt();
    const hookBanner = byId('v1404HookBanner');
    const hookState = lastMeta?.hook || 'free';
    if (hookBanner) {
      if (hookState === 'foreign') {
        hookBanner.textContent = t.hookForeign;
        hookBanner.hidden = false;
      } else if (hookState === 'ours') {
        hookBanner.textContent = t.hookOurs;
        hookBanner.hidden = false;
      } else {
        hookBanner.textContent = '';
        hookBanner.hidden = true;
      }
    }

    const rows = Array.isArray(lastMeta?.rows) ? lastMeta.rows : [];
    const byKey = new Map(rows.map(r => [r.key, r]));
    const rowSpecs = [
      ['experience_multiplier', 'v1404Main', 'v1404MainBase', 'v1404MainActual', 'v1404MainState', t.main],
      ['max_level', 'v1404Second', 'v1404SecondBase', 'v1404SecondActual', 'v1404SecondState', t.second],
      ['passive_points_per_level', 'v1404More', 'v1404MoreBase', 'v1404MoreActual', 'v1404MoreState', t.more],
    ];

    let anyMismatch = false;
    for (const [key, lblId, baseId, actualId, stateId, labelText] of rowSpecs) {
      const lblEl = byId(lblId);
      const baseEl = byId(baseId);
      const actualEl = byId(actualId);
      const stateEl = byId(stateId);
      if (lblEl) lblEl.textContent = labelText;
      const row = byKey.get(key);
      if (!row) {
        if (baseEl) baseEl.textContent = '—';
        if (actualEl) actualEl.textContent = '—';
        if (stateEl) stateEl.textContent = t.unavailable;
        continue;
      }
      if (row.mismatch || row.conflict) anyMismatch = true;
      if (baseEl) baseEl.textContent = key === 'experience_multiplier' ? '×' + fmtNum(row.base) : fmtNum(row.base);
      if (actualEl) actualEl.textContent = key === 'experience_multiplier' ? '×' + fmtNum(row.actual) : fmtNum(row.actual);
      if (stateEl) {
        const defaultOwner = key === 'experience_multiplier'
          ? t.ownerFastCamp
          : key === 'max_level'
            ? t.ownerParagon
            : t.ownerStudio;
        if (row.conflict) {
          stateEl.textContent = t.stateWithOwner(t.stateConflict, row.owner || t.ownerExternal);
        } else if (row.mismatch) {
          stateEl.textContent = t.stateWithOwner(t.stateMismatch, row.owner || (row.owned ? defaultOwner : t.ownerExternal));
        } else if (row.owned) {
          stateEl.textContent = t.stateWithOwner(t.stateOwned, row.owner || defaultOwner);
        } else {
          stateEl.textContent = t.stateSync;
        }
      }
    }

    const mismatchBadge = byId('v1404MismatchBadge');
    if (mismatchBadge) {
      if (rows.length === 0) {
        mismatchBadge.textContent = '';
        mismatchBadge.hidden = true;
      } else {
        mismatchBadge.hidden = false;
        mismatchBadge.textContent = anyMismatch ? t.diagMismatchBadge : t.diagSyncBadge;
        mismatchBadge.className = 'badge' + (anyMismatch ? '' : ' ok');
      }
    }

    renderLeagueRulesRow();
  }

  function renderLeagueRulesRow() {
    const t = pt();
    const playerSelect = byId('v1404PlayerSelect');
    const valEl = byId('v1404LeagueVal');
    const online = Array.isArray(lastMeta?.onlinePlayers) ? lastMeta.onlinePlayers : [];

    if (playerSelect) {
      playerSelect.replaceChildren();
      if (online.length > 1) {
        for (const p of online) {
          const opt = document.createElement('option');
          opt.value = p.name || p.id || '';
          opt.textContent = p.league ? `${p.name} (${p.league})` : (p.name || p.id || '');
          playerSelect.append(opt);
        }
        const activeName = selectedPlayer || lastMeta?.selectedPlayer || online[0]?.name || '';
        playerSelect.value = activeName;
        playerSelect.hidden = false;
      } else {
        playerSelect.hidden = true;
      }
    }

    if (!valEl) return;
    const lr = lastMeta?.leagueRules;
    if (!lr || lr.available !== true) {
      valEl.textContent = t.unavailable;
      return;
    }

    const gemXp = lastMeta?.gemXp ?? lr.gemXpMultiplier ?? 1;
    const parts = [];
    if (lr.league) parts.push(String(lr.league));
    parts.push(`${t.gemXpLabel} ×${fmtNum(gemXp)}`);
    if (lr.hardMode) parts.push(t.flagHardMode);
    if (Number.isFinite(lr.itemDropMultiplier) && Math.abs(lr.itemDropMultiplier - 1) > 1e-6)
      parts.push(`${t.flagDrops} ×${fmtNum(lr.itemDropMultiplier)}`);
    if (Number.isFinite(lr.goldMultiplier) && Math.abs(lr.goldMultiplier - 1) > 1e-6)
      parts.push(`${t.flagGold} ×${fmtNum(lr.goldMultiplier)}`);
    if (Number.isFinite(lr.equipmentRarityMultiplier) && Math.abs(lr.equipmentRarityMultiplier - 1) > 1e-6)
      parts.push(`${t.flagRarity} ×${fmtNum(lr.equipmentRarityMultiplier)}`);
    if (lr.experiencePenaltyStartLevel != null)
      parts.push(`${t.flagXpPenaltyFrom} ${lr.experiencePenaltyStartLevel}`);
    if (lr.craftingBench === false) parts.push(t.flagNoBench);
    if (lr.townRefillsFlasks === false) parts.push(t.flagNoFlaskRefill);
    if (lr.persistsVitals === true) parts.push(t.flagPersistsVitals);
    if (lr.hardcoreDeathToVoid === true) parts.push(t.flagVoidDeath);

    valEl.textContent = parts.join(' · ');
  }

  function renderLoadError() {
    const t = pt();
    const box = byId('v1404LoadErr');
    const txt = byId('v1404LoadErrText');
    const retry = byId('v1404Retry');
    if (box) box.hidden = !loadFailed;
    if (txt) txt.textContent = t.errLoad;
    if (retry) retry.textContent = t.retry;
  }

  function applyLang() {
    const t = pt();
    const setTxt = (id, text) => {
      const el = byId(id);
      if (el) el.textContent = text;
    };
    setTxt('v1404Btn', t.btn);
    setTxt('v1404Title', t.title);
    setTxt('v1404Desc', t.desc);
    setTxt('v1404LiveTitle', t.liveTitle);
    setTxt('v1404LiveBase', t.liveBase);
    setTxt('v1404LiveRefundLbl', t.liveRefundLbl);
    setTxt('v1404LiveDropLbl', t.liveDropLbl);
    setTxt('v1404DiagSummarySub', t.diagSummarySub);
    setTxt('v1404Main', t.main);
    setTxt('v1404Second', t.second);
    setTxt('v1404More', t.more);
    setTxt('v1404Refund', t.refund);
    setTxt('v1404Drop', t.drop);
    setTxt('v1404League', t.league);
    setTxt('v1404OnLabel', t.on);
    const onEl = byId('v1404On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    setTxt('v1404Refresh', t.refresh);
    setTxt('v1404GlobalBadge', t.serverWide);
    setTxt('v1404DropHint', t.dropHint);
    setTxt('v1404DropOffsetLbl', t.dropOffsetLbl);
    setTxt('v1404DropPerLvlLbl', t.dropPerLvlLbl);
    setTxt('v1404DropCapLbl', t.dropCapLbl);
    setTxt('v1404DiagSummaryText', t.diagSummary);
    setTxt('v1404ThMetric', t.thMetric);
    setTxt('v1404ThBase', t.thBase);
    setTxt('v1404ThActual', t.thActual);
    setTxt('v1404ThState', t.thState);
    renderLoadError();
    renderStatusAndPreviews();
    renderDiagnostics();
    validateDraft(false);
  }

  async function load(opts = {}) {
    if (typeof BS14 === 'undefined' || typeof BS14.getSection !== 'function') return false;
    const isCurrent = loadReq.begin();
    const signal = opts.silent
      ? undefined
      : (opts.signal || (typeof studioSignal !== 'undefined' ? studioSignal : (typeof bsView === 'function' ? bsView('campaign') : undefined)));
    const query = {};
    const wantedPlayer = opts.player !== undefined ? opts.player : selectedPlayer;
    if (wantedPlayer) query.player = wantedPlayer;

    const res = await BS14.getSection(SLUG, { query, signal, isCurrent });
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
    if (lastMeta && typeof lastMeta.selectedPlayer === 'string' && !selectedPlayer) {
      selectedPlayer = lastMeta.selectedPlayer;
    }
    loaded = true;
    if (!keepDraft) {
      draft = structuredClone(saved);
      syncFormValuesFromDraft();
    }
    renderStatusAndPreviews();
    renderDiagnostics();
    validateDraft(false);

    if (typeof studioNav !== 'undefined' && typeof studioNav.patchBaseline === 'function') {
      studioNav.patchBaseline('campaign', { progression: structuredClone(saved) });
    }
    return true;
  }

  async function save(opts = {}) {
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const v = validateDraft(true);
    if (!v.ok) return false;

    const payload = buildPayloadFromValidation(v);
    saving = true;
    setSubmittedControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data) {
        const t = pt();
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
      renderStatusAndPreviews();
      renderDiagnostics();
      validateDraft(false);

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') {
          studioNav.patchBaseline('campaign', { progression: structuredClone(saved) });
        }
        if (typeof studioNav.syncUnsavedBar === 'function') {
          studioNav.syncUnsavedBar();
        }
      }
      if (!opts.silentToast && typeof toast === 'function') {
        toast(pt().toastSaved);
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
    renderStatusAndPreviews();
    validateDraft(false);
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh('campaign');
    }
  }

  function notifyCampaignDraft() {
    renderStatusAndPreviews();
    validateDraft(false);
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh('campaign');
    }
  }

  function focusCard(updateUrl = true) {
    routeActive = true;
    if (typeof switchDifficultySubtab === 'function') {
      switchDifficultySubtab('campaign', false);
    }
    routeActive = true;
    if (updateUrl && typeof syncAdminUrl === 'function' && (typeof adminRouteActivated === 'undefined' || adminRouteActivated)) {
      syncAdminUrl(false);
    } else if (typeof syncLevel3Nav === 'function') {
      syncLevel3Nav();
    }
    if (!loaded) load();
    if (typeof window !== 'undefined' && typeof window.scrollTo === 'function') {
      (window.bsViewport || window).scrollTo({ top: 0, behavior: 'auto' });
    }
    const title = byId('v1404Title');
    if (title && typeof title.focus === 'function') {
      try { title.focus({ preventScroll: true }); } catch {}
    }
  }

  let wired = false;
  function wireEvents() {
    if (wired) return;
    wired = true;

    const btn = byId('v1404Btn');
    if (btn) btn.onclick = () => {
      if (typeof openAdminRoute === 'function') openAdminRoute('qol/progression');
      else focusCard(true);
    };

    const onEl = byId('v1404On');
    if (onEl) onEl.onchange = () => {
      draft.enabled = !!onEl.checked;
      notifyCampaignDraft();
    };

    const rangeEl = byId('v1404RefundRange');
    const valEl = byId('v1404RefundVal');
    if (rangeEl) rangeEl.oninput = () => {
      draft.xpRefundPct = String(rangeEl.value);
      if (valEl) valEl.value = draft.xpRefundPct;
      notifyCampaignDraft();
    };
    if (valEl) valEl.oninput = () => {
      draft.xpRefundPct = String(valEl.value);
      const parsed = parseRefundInt(draft.xpRefundPct);
      if (rangeEl && parsed.ok) rangeEl.value = String(parsed.value);
      notifyCampaignDraft();
    };

    const resetBtn = byId('v1404RefundReset');
    if (resetBtn) resetBtn.onclick = () => {
      draft.xpRefundPct = '0';
      if (rangeEl) rangeEl.value = '0';
      if (valEl) valEl.value = '0';
      notifyCampaignDraft();
    };

    const bindDropInput = (id, key) => {
      const el = byId(id);
      if (!el) return;
      el.oninput = () => {
        draft[key] = String(el.value);
        notifyCampaignDraft();
      };
    };
    bindDropInput('v1404DropOffset', 'dropOffset');
    bindDropInput('v1404DropPerLvl', 'dropPerLvl');
    bindDropInput('v1404DropCap', 'dropCap');

    const refreshBtn = byId('v1404Refresh');
    if (refreshBtn) refreshBtn.onclick = () => load({ keepDraft: isDirty() });

    const retryBtn = byId('v1404Retry');
    if (retryBtn) retryBtn.onclick = () => load({ keepDraft: isDirty() });

    const playerSelect = byId('v1404PlayerSelect');
    if (playerSelect) playerSelect.onchange = () => {
      selectedPlayer = String(playerSelect.value || '');
      load({ keepDraft: isDirty(), player: selectedPlayer });
    };

    syncFormValuesFromDraft();
    applyLang();
  }

  return {
    wireEvents,
    applyLang,
    load,
    save,
    discard,
    readDraft,
    isDirty,
    validate: focusFirst => validateDraft(focusFirst).ok,
    refreshMeta: () => load({ keepDraft: isDirty(), silent: true }),
    syncDropPreview: renderDropPreview,
    focusCard,
    isRouteActive: () => routeActive,
    setRouteActive: flag => { routeActive = !!flag; },
    isLoaded: () => loaded,
    getMeta: () => lastMeta,
  };
})();

function wireV14ProgressionEvents() { v14Progression.wireEvents(); }
function applyLangV14Progression() { v14Progression.applyLang(); }
function loadV14Progression(opts) { return v14Progression.load(opts); }
function saveV14Progression(opts) { return v14Progression.save(opts); }
function discardV14Progression() { v14Progression.discard(); }
function readV14ProgressionDraft() { return v14Progression.readDraft(); }
function isV14ProgressionDirty() { return v14Progression.isDirty(); }
function validateV14ProgressionDraft(focusFirst) { return v14Progression.validate(focusFirst); }
function refreshV14ProgressionMeta() { return v14Progression.refreshMeta(); }
function syncV14ProgressionDropPreview() { v14Progression.syncDropPreview(); }
function isV14ProgressionRouteActive() { return v14Progression.isRouteActive(); }
function setV14ProgressionRouteActive(flag) { v14Progression.setRouteActive(flag); }
