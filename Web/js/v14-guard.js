// Balance Studio V14-06 Defences and critical strikes (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_GUARD_I18N = {
  ru: {
    btn: 'Защита и криты',
    title: 'Защита и криты',
    main: 'Броня',
    second: 'Сопротивления',
    more: 'Критические удары',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetGentle: 'Бережный',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catPrimary: 'Броня и пределы',
    catCrits: 'Критические удары',
    catFort: 'Укрепление',
    catElusive: 'Неуловимость',
    catRecovery: 'Восстановление',
    catMonsters: 'Монстры',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    serverWide: 'Весь сервер',
    readOnly: 'Только чтение',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    sharedWarning: 'Общие расчёты защиты и критов могут затрагивать также монстров. Блок рассчитывается до последующих эффектов.',
    critChainWarning: 'Внимание: одновременно изменены критический урон и множитель критического удара одной цепочки — их эффекты перемножаются.',
    capShiftLbl: 'Сдвиг, п. п.',
    capScaleLbl: 'Масштаб бонуса, %',
    capLimitLbl: 'Потолок, %',
    capLimitPh: 'Без потолка',
    capDistinction: 'Раздельно задаются предел и масштаб бонуса; фактический шанс ограничен сверху этим пределом.',
    evasionNote: 'Уклонение · только чтение',
    fortGroup: 'Укрепление',
    elusiveGroup: 'Неуловимость',
    recoveryGroup: 'Восстановление',
    monstersGroup: 'Монстры · базовый крит и регенерация',
    monsterCritTitle: 'Базовый крит монстров',
    monsterCritHint: 'Базовый шанс критического удара монстров на всём сервере (5% по умолчанию, от 0% до 100% с шагом 0.01%).',
    inheritPh: '100%',
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры защиты и критов',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров защиты и критов…',
    errLoad: 'Не удалось загрузить параметры защиты и критов.',
    errSave: 'Не удалось сохранить параметры защиты и критов.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    errCritPct: 'Введите число от 0 до 100 с шагом 0.01 или оставьте пустым.',
    toastSaved: 'Настройки защиты и критов сохранены.',
    previewTitle: 'Пример расчёта до и после',
    prevArmourLine: (pct, a40, a89) => `Броня (${pct}%): 40% → ${a40}%, 89% → ${a89}% (предел 90%)`,
    prevCapLine: (name, res) => `${name} (база 75%, бонус +4%): → ${res}%`,
    prevFortLine: (pct, res) => `Укрепление · снижение от ударов (${pct}%): множитель 0.8 → ${res}`,
    prevTickLine: (pct, tickOut) => `Восстановление после оглушения и блока (${pct}%): 0.033 с → ${tickOut} с (предел 60 с)`,
    prevCritLine: (pct, sw) => `Базовый крит монстров (${sw}): 5% → ${pct}%`,
    r_armour: 'Броня',
    r_evasion: 'Уклонение',
    r_maxRes: 'Предел сопротивления',
    r_maxBlock: 'Предел блока',
    r_maxSpellBlock: 'Предел блока чар',
    r_suppChance: 'Подавление чар',
    r_suppEffect: 'Сила подавления',
    r_critDmg: 'Критический урон',
    r_critFactor: 'Множитель критического удара',
    r_critChance: 'Шанс критического удара',
    r_fortDur: 'Укрепление · время',
    r_fortMax: 'Укрепление · максимум',
    r_fortHit: 'Снижение от ударов',
    r_elusiveAvoid: 'Неуловимость · избегание',
    r_elusiveMove: 'Неуловимость · скорость',
    r_stunDur: 'Оглушение · с',
    r_blockRec: 'Восстановление после блока · с',
    r_monRegen: 'Регенерация монстров',
  },
  en: {
    btn: 'Defences and critical strikes',
    title: 'Defences and critical strikes',
    main: 'Armour',
    second: 'Resistances',
    more: 'Critical strikes',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetGentle: 'Gentle',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catPrimary: 'Armour & caps',
    catCrits: 'Critical strikes',
    catFort: 'Fortification',
    catElusive: 'Elusive',
    catRecovery: 'Recovery',
    catMonsters: 'Monsters',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    serverWide: 'Server-wide',
    readOnly: 'Read only',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    sharedWarning: 'Shared defence and critical formulas may also affect monsters. Block caps apply before subsequent effects.',
    critChainWarning: 'Warning: both critical damage and critical factor in the same chain are modified — their multipliers stack.',
    capShiftLbl: 'Shift, pp',
    capScaleLbl: 'Bonus scale, %',
    capLimitLbl: 'Ceiling, %',
    capLimitPh: 'No cap',
    capDistinction: 'Cap ceiling and bonus scaling are configured separately from the actual chance.',
    evasionNote: 'Evasion · read only',
    fortGroup: 'Fortification',
    elusiveGroup: 'Elusive',
    recoveryGroup: 'Recovery',
    monstersGroup: 'Monsters · base crit and regeneration',
    monsterCritTitle: 'Monster base crit',
    monsterCritHint: 'Server-wide monster base critical strike chance (5% default, 0% to 100% in 0.01% steps).',
    inheritPh: '100%',
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All defence and critical parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading defence and critical settings…',
    errLoad: 'Could not load defence and critical settings.',
    errSave: 'Could not save defence and critical settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    errCritPct: 'Enter a number from 0 to 100 in 0.01 steps, or leave blank.',
    toastSaved: 'Defence and critical settings saved.',
    previewTitle: 'Before and after preview',
    prevArmourLine: (pct, a40, a89) => `Armour (${pct}%): 40% → ${a40}%, 89% → ${a89}% (90% cap)`,
    prevCapLine: (name, res) => `${name} (base 75%, +4% bonus): → ${res}%`,
    prevFortLine: (pct, res) => `Fortification hit mitigation (${pct}%): factor 0.8 → ${res}`,
    prevTickLine: (pct, tickOut) => `Stun and block recovery (${pct}%): 0.033 s → ${tickOut} s (60 s cap)`,
    prevCritLine: (pct, sw) => `Monster base crit (${sw}): 5% → ${pct}%`,
    r_armour: 'Armour',
    r_evasion: 'Evasion',
    r_maxRes: 'Resistance cap',
    r_maxBlock: 'Block cap',
    r_maxSpellBlock: 'Spell block cap',
    r_suppChance: 'Spell suppression',
    r_suppEffect: 'Suppression effect',
    r_critDmg: 'Critical damage',
    r_critFactor: 'Critical factor',
    r_critChance: 'Critical chance',
    r_fortDur: 'Fortification duration',
    r_fortMax: 'Maximum Fortification',
    r_fortHit: 'Hit mitigation',
    r_elusiveAvoid: 'Elusive avoidance',
    r_elusiveMove: 'Elusive movement',
    r_stunDur: 'Stun duration · s',
    r_blockRec: 'Block recovery · s',
    r_monRegen: 'Monster life regeneration',
  }
};

const v14Guard = (() => {
  const VIEW_KEY = 'v1406';
  const SLUG = 'guard';
  const PAGE_SIZE = 12;
  const SYS_CRIT_KEY = 'monster_base_crit_chance_permyriad';
  const SYS_CRIT_BASE_PM = 500;

  const ROWS = [
    { id: 'armour_damage_reduction', i18n: 'r_armour', group: 'primary', mode: 'C90', min: 50, max: 150, base: 100 },
    { id: 'evasion_chance_clamped', i18n: 'r_evasion', group: 'primary', mode: 'R', min: 0, max: 0, base: null },
    { id: 'maximum_resistance', i18n: 'r_maxRes', group: 'caps', mode: 'Cap', min: -15, max: 15, base: 0 },
    { id: 'maximum_block_chance', i18n: 'r_maxBlock', group: 'caps', mode: 'Cap', min: -15, max: 15, base: 0 },
    { id: 'maximum_spell_block_chance', i18n: 'r_maxSpellBlock', group: 'caps', mode: 'Cap', min: -15, max: 15, base: 0 },
    { id: 'character_suppression_chance_capped', i18n: 'r_suppChance', group: 'primary', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'character_suppression_effect', i18n: 'r_suppEffect', group: 'primary', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'critical_damage', i18n: 'r_critDmg', group: 'crits', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'crit_damage_factor', i18n: 'r_critFactor', group: 'crits', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'critical_strike_chance', i18n: 'r_critChance', group: 'crits', mode: 'C10000', min: 50, max: 150, base: 100 },
    { id: 'fortification_duration_seconds', i18n: 'r_fortDur', group: 'fortification', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'fortification_maximum', i18n: 'r_fortMax', group: 'fortification', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'fortification_hit_damage_factor', i18n: 'r_fortHit', group: 'fortification', mode: 'Fort', min: 50, max: 150, base: 100 },
    { id: 'elusive_avoid_pct', i18n: 'r_elusiveAvoid', group: 'elusive', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'elusive_movement_pct', i18n: 'r_elusiveMove', group: 'elusive', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'player_stun_duration_seconds', i18n: 'r_stunDur', group: 'recovery', mode: 'Tick', min: 25, max: 300, base: 100 },
    { id: 'player_block_recovery_seconds', i18n: 'r_blockRec', group: 'recovery', mode: 'Tick', min: 25, max: 300, base: 100 },
    { id: 'monster_life_regen_per_second', i18n: 'r_monRegen', group: 'monsters', mode: 'P', min: 50, max: 150, base: 100 },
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
  let searchQuery = '';
  let categoryFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

  function makeDefaultFlat() {
    const f = { enabled: false };
    for (const r of EDITABLE_ROWS) {
      if (r.mode === 'Cap') {
        f['cap:' + r.id + ':shift'] = '';
        f['cap:' + r.id + ':scale'] = '';
        f['cap:' + r.id + ':limit'] = '';
      } else {
        f['v:' + r.id] = '';
      }
    }
    f['sys:' + SYS_CRIT_KEY] = '';
    return f;
  }

  let savedFlat = makeDefaultFlat();
  let draftFlat = makeDefaultFlat();
  let fieldErrors = {};
  const detailsOpen = { crits: false, fort: false, elusive: false, recovery: false, monsters: false, all: false };
  const ctrlMap = new Map(); // flatKey -> { num, rng, resetBtn, errEl }

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function gt() {
    return V14_GUARD_I18N[curLang()] || V14_GUARD_I18N.ru;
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

  function formatPctFromPermyriad(pm) {
    const pct = Math.round((Number(pm) / 100) * 100) / 100;
    return String(pct);
  }

  function configToFlat(cfg) {
    const out = makeDefaultFlat();
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    out.enabled = Boolean(c.enabled);
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    for (const r of EDITABLE_ROWS) {
      const v = vals[r.id];
      if (v === undefined || v === null) continue;
      if (r.mode === 'Cap' && typeof v === 'object') {
        const sh = Number(v.shift);
        const sc = Number(v.scale);
        const lim = v.limit === null || v.limit === undefined ? null : Number(v.limit);
        out['cap:' + r.id + ':shift'] = Number.isInteger(sh) && sh !== 0 ? String(sh) : '';
        out['cap:' + r.id + ':scale'] = Number.isInteger(sc) && sc !== 100 ? String(sc) : '';
        out['cap:' + r.id + ':limit'] = lim !== null && Number.isInteger(lim) ? String(lim) : '';
      } else if (Number.isInteger(Number(v)) && Number(v) !== 100) {
        out['v:' + r.id] = String(Number(v));
      }
    }
    const sys = c.system && typeof c.system === 'object' ? c.system : {};
    if (sys[SYS_CRIT_KEY] !== undefined && sys[SYS_CRIT_KEY] !== null) {
      const pm = Number(sys[SYS_CRIT_KEY]);
      if (Number.isInteger(pm) && pm >= 0 && pm <= 10000 && pm !== SYS_CRIT_BASE_PM) {
        out['sys:' + SYS_CRIT_KEY] = formatPctFromPermyriad(pm);
      }
    }
    return out;
  }

  function readFlatDraft() {
    return { ...draftFlat };
  }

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

  function parseOptionalCritPct(raw) {
    const s = String(raw ?? '').trim().replace(',', '.');
    if (s === '') return { ok: true, permyriad: null };
    if (!/^\d+(?:\.\d{1,2})?$/.test(s)) return { ok: false, permyriad: null };
    const n = Number(s);
    if (!Number.isFinite(n) || n < 0 || n > 100) return { ok: false, permyriad: null };
    const pm = Math.round(n * 100);
    if (pm < 0 || pm > 10000) return { ok: false, permyriad: null };
    return { ok: true, permyriad: pm === SYS_CRIT_BASE_PM ? null : pm };
  }

  function validateFlat(flat, commitErrors = false) {
    const t = gt();
    const errs = {};
    const values = {};
    const system = {};

    for (const r of EDITABLE_ROWS) {
      if (r.mode === 'Cap') {
        const kSh = 'cap:' + r.id + ':shift';
        const kSc = 'cap:' + r.id + ':scale';
        const kLim = 'cap:' + r.id + ':limit';
        const sh = parseOptionalInt(flat[kSh], -15, 15);
        const sc = parseOptionalInt(flat[kSc], 50, 150);
        const lim = parseOptionalInt(flat[kLim], 1, 90);
        if (!sh.ok) errs[kSh] = t.errInt(-15, 15);
        if (!sc.ok) errs[kSc] = t.errInt(50, 150);
        if (!lim.ok) errs[kLim] = t.errInt(1, 90);
        if (sh.ok && sc.ok && lim.ok) {
          const sv = sh.value ?? 0;
          const scv = sc.value ?? 100;
          const lv = lim.value;
          if (sv !== 0 || scv !== 100 || lv !== null) {
            values[r.id] = { shift: sv, scale: scv, limit: lv };
          }
        }
      } else {
        const k = 'v:' + r.id;
        const parsed = parseOptionalInt(flat[k], r.min, r.max);
        if (!parsed.ok) {
          errs[k] = t.errInt(r.min, r.max);
        } else if (parsed.value !== null && parsed.value !== 100) {
          values[r.id] = parsed.value;
        }
      }
    }

    const critKey = 'sys:' + SYS_CRIT_KEY;
    const critParsed = parseOptionalCritPct(flat[critKey]);
    if (!critParsed.ok) {
      errs[critKey] = t.errCritPct;
    } else if (critParsed.permyriad !== null) {
      system[SYS_CRIT_KEY] = critParsed.permyriad;
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
        system,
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

  function setControlsLocked(locked, keys) {
    const onEl = byId('v1406On');
    const preEl = byId('v1406Preset');
    if (!keys) {
      if (onEl) onEl.disabled = locked;
      if (preEl) preEl.disabled = locked;
      for (const c of ctrlMap.values()) {
        if (c.num) c.num.disabled = locked;
        if (c.rng) c.rng.disabled = locked;
        if (c.resetBtn) c.resetBtn.disabled = locked;
      }
      return;
    }
    const keySet = new Set(keys);
    if (keySet.has('enabled') && onEl) onEl.disabled = locked;
    for (const [k, c] of ctrlMap.entries()) {
      if (!keySet.has(k)) continue;
      if (c.num) c.num.disabled = locked;
      if (c.rng) c.rng.disabled = locked;
      if (c.resetBtn) c.resetBtn.disabled = locked;
    }
  }

  function syncInputsFromDraft() {
    const onEl = byId('v1406On');
    if (onEl) onEl.checked = Boolean(draftFlat.enabled);

    for (const [k, c] of ctrlMap.entries()) {
      const valStr = draftFlat[k] ?? '';
      if (c.num && c.num.value !== valStr) c.num.value = valStr;
      if (c.rng) {
        const trimmed = valStr.trim();
        if (trimmed === '') {
          c.rng.value = String(c.defaultSlider);
        } else {
          const n = Number(trimmed);
          if (Number.isFinite(n) && n >= Number(c.rng.min) && n <= Number(c.rng.max)) {
            c.rng.value = String(n);
          }
        }
      }
      if (c.resetBtn) c.resetBtn.hidden = valStr.trim() === '';
      const errText = fieldErrors[k] || '';
      if (c.errEl) {
        c.errEl.textContent = errText;
        c.errEl.hidden = !errText;
      }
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
    updateStatusAndWarnings();
    updatePreview();
    renderAllTable();
  }

  function updateStatusAndWarnings() {
    const t = gt();
    const check = validateFlat(draftFlat, false);
    const hasEdits = Object.keys(check.payload.values).length > 0 || Object.keys(check.payload.system).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    const statusBadge = byId('v1406Status');
    if (statusBadge) {
      statusBadge.textContent = !draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isAct ? ' ok' : '');
    }

    const critWarn = byId('v1406CritChainWarn');
    if (critWarn) {
      const bothCrits = Boolean(check.payload.values.critical_damage) && Boolean(check.payload.values.crit_damage_factor);
      critWarn.textContent = t.critChainWarning;
      critWarn.hidden = !bothCrits;
    }

    const errBox = byId('v1406LoadErr');
    if (errBox) errBox.hidden = !loadFailed;
  }

  function updatePreview() {
    const box = byId('v1406PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = gt();
    const v = validateFlat(draftFlat, false).payload;
    const armourPct = v.values.armour_damage_reduction ?? 100;
    const a40 = Math.min(90, Math.max(0, Math.round(40 * armourPct / 100 * 100) / 100));
    const a89 = Math.min(90, Math.max(0, Math.round(89 * armourPct / 100 * 100) / 100));

    const capSpec = v.values.maximum_resistance || { shift: 0, scale: 100, limit: null };
    const capCore = Math.min(90, 75 + capSpec.shift + Math.round(4 * capSpec.scale / 100));
    const capRes = capSpec.limit !== null && capSpec.limit !== undefined ? Math.min(capSpec.limit, capCore) : capCore;

    const fortPct = v.values.fortification_hit_damage_factor ?? 100;
    const fortRes = Math.max(0, Math.min(1, Math.round((1 - (1 - 0.8) * fortPct / 100) * 1000) / 1000));

    const tickPct = v.values.player_stun_duration_seconds ?? 100;
    const tickOut = Math.min(60, Math.round(Math.ceil(Math.round(0.033 / 0.033) * tickPct / 100) * 0.033 * 1000) / 1000);

    const critPm = v.system[SYS_CRIT_KEY] ?? SYS_CRIT_BASE_PM;
    const critPctStr = formatPctFromPermyriad(critPm);

    const setLine = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setLine('v1406PrevArmour', t.prevArmourLine(armourPct, a40, a89));
    setLine('v1406PrevCap', t.prevCapLine(t.r_maxRes, capRes));
    setLine('v1406PrevFort', t.prevFortLine(fortPct, fortRes));
    setLine('v1406PrevTick', t.prevTickLine(tickPct, tickOut));
    setLine('v1406PrevCrit', t.prevCritLine(critPctStr, t.serverWide));
  }

  function categoryLabel(group) {
    const t = gt();
    if (group === 'primary' || group === 'caps') return t.catPrimary;
    if (group === 'crits') return t.catCrits;
    if (group === 'fortification') return t.catFort;
    if (group === 'elusive') return t.catElusive;
    if (group === 'recovery') return t.catRecovery;
    if (group === 'monsters') return t.catMonsters;
    return t.catAll;
  }

  function formatRowValueForTable(r) {
    const t = gt();
    if (r.mode === 'R') return t.readOnly;
    if (r.mode === 'Cap') {
      const sh = draftFlat['cap:' + r.id + ':shift']?.trim() || '';
      const sc = draftFlat['cap:' + r.id + ':scale']?.trim() || '';
      const lim = draftFlat['cap:' + r.id + ':limit']?.trim() || '';
      if (!sh && !sc && !lim) return '75% / 100%';
      const parts = [];
      if (sh) parts.push((Number(sh) > 0 ? '+' : '') + sh);
      if (sc) parts.push(sc + '%');
      if (lim) parts.push('≤ ' + lim + '%');
      return parts.join(' · ');
    }
    const raw = draftFlat['v:' + r.id]?.trim() || '';
    return raw === '' ? '100%' : raw + '%';
  }

  function isRowChanged(r) {
    if (r.mode === 'R') return false;
    if (r.mode === 'Cap') {
      return Boolean(draftFlat['cap:' + r.id + ':shift']?.trim()
        || draftFlat['cap:' + r.id + ':scale']?.trim()
        || draftFlat['cap:' + r.id + ':limit']?.trim());
    }
    return Boolean(draftFlat['v:' + r.id]?.trim());
  }

  function resetRow(r) {
    if (r.mode === 'R') return;
    if (r.mode === 'Cap') {
      draftFlat['cap:' + r.id + ':shift'] = '';
      draftFlat['cap:' + r.id + ':scale'] = '';
      draftFlat['cap:' + r.id + ':limit'] = '';
      delete fieldErrors['cap:' + r.id + ':shift'];
      delete fieldErrors['cap:' + r.id + ':scale'];
      delete fieldErrors['cap:' + r.id + ':limit'];
    } else {
      draftFlat['v:' + r.id] = '';
      delete fieldErrors['v:' + r.id];
    }
    syncInputsFromDraft();
    syncNav();
  }

  function renderAllTable() {
    const tbody = byId('v1406Rows');
    const pagerOut = byId('v1406PageOut');
    const prevBtn = byId('v1406PrevBtn');
    const nextBtn = byId('v1406NextBtn');
    if (!tbody) return;

    const t = gt();
    const q = searchQuery.trim().toLowerCase();
    const allEntries = [
      ...ROWS.map(r => ({ kind: 'formula', row: r, group: r.group === 'caps' ? 'primary' : r.group, ru: V14_GUARD_I18N.ru[r.i18n], en: V14_GUARD_I18N.en[r.i18n], label: t[r.i18n] })),
      { kind: 'system', group: 'monsters', ru: V14_GUARD_I18N.ru.monsterCritTitle, en: V14_GUARD_I18N.en.monsterCritTitle, label: `${t.monsterCritTitle} (${t.serverWide})` },
    ];

    const filtered = allEntries.filter(e => {
      if (categoryFilter !== 'all' && e.group !== categoryFilter) return false;
      const changed = e.kind === 'system' ? Boolean(draftFlat['sys:' + SYS_CRIT_KEY]?.trim()) : isRowChanged(e.row);
      if (changedOnly && !changed) return false;
      if (!q) return true;
      return `${e.ru} ${e.en}`.toLowerCase().includes(q);
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
    if (tablePage > totalPages) tablePage = totalPages;
    if (tablePage < 1) tablePage = 1;
    const slice = filtered.slice((tablePage - 1) * PAGE_SIZE, tablePage * PAGE_SIZE);

    tbody.replaceChildren();
    if (slice.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 4;
      td.className = 'muted';
      td.textContent = t.noResults;
      tr.append(td);
      tbody.append(tr);
    } else {
      for (const e of slice) {
        const tr = document.createElement('tr');
        const tdName = document.createElement('td');
        tdName.textContent = e.label;
        const tdCat = document.createElement('td');
        tdCat.textContent = categoryLabel(e.group);
        const tdVal = document.createElement('td');
        const tdAct = document.createElement('td');
        const span = document.createElement('span');

        if (e.kind === 'system') {
          const raw = draftFlat['sys:' + SYS_CRIT_KEY]?.trim() || '';
          tdVal.textContent = raw === '' ? '5%' : raw + '%';
          const rst = document.createElement('button');
          rst.type = 'button';
          rst.className = 'btn-sm';
          rst.textContent = '↺';
          rst.hidden = raw === '';
          rst.disabled = saving;
          rst.setAttribute('aria-label', t.resetFieldAria(t.monsterCritTitle));
          rst.onclick = () => {
            draftFlat['sys:' + SYS_CRIT_KEY] = '';
            delete fieldErrors['sys:' + SYS_CRIT_KEY];
            syncInputsFromDraft();
            syncNav();
          };
          span.append(rst);
        } else {
          tdVal.textContent = formatRowValueForTable(e.row);
          if (e.row.mode !== 'R') {
            const rst = document.createElement('button');
            rst.type = 'button';
            rst.className = 'btn-sm';
            rst.textContent = '↺';
            rst.hidden = !isRowChanged(e.row);
            rst.disabled = saving;
            rst.setAttribute('aria-label', t.resetFieldAria(e.label));
            rst.onclick = () => resetRow(e.row);
            span.append(rst);
          }
        }
        tdAct.append(span);
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    if (pagerOut) pagerOut.textContent = `${tablePage} / ${totalPages}`;
    if (prevBtn) prevBtn.disabled = tablePage <= 1;
    if (nextBtn) nextBtn.disabled = tablePage >= totalPages;
  }

  function makeScalarControl(spec) {
    const flatKey = 'v:' + spec.id;
    const inputId = 'v1406_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';
    const lblId = inputId + '_lbl';

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.id = lblId;
    const rangeMeta = document.createElement('small');
    rangeMeta.className = 'muted';
    rangeMeta.textContent = `${spec.min}–${spec.max}%`;
    head.append(nameEl, rangeMeta);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const rng = document.createElement('input');
    rng.id = rangeId;
    rng.type = 'range';
    rng.min = String(spec.min);
    rng.max = String(spec.max);
    rng.step = '1';
    rng.value = '100';

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = String(spec.min);
    num.max = String(spec.max);
    num.step = '1';
    num.placeholder = '100%';

    const resetSpan = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = true;
    resetSpan.append(resetBtn);

    const errEl = document.createElement('small');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    const onEdit = valStr => {
      const trimmed = String(valStr ?? '').trim();
      draftFlat[flatKey] = trimmed === '100' ? '' : String(valStr ?? '');
      const v = validateFlat(draftFlat, false);
      fieldErrors[flatKey] = v.errors[flatKey] || '';
      if (v.errors[flatKey]) {
        errEl.textContent = v.errors[flatKey];
        errEl.hidden = false;
        num.setAttribute('aria-invalid', 'true');
        num.setAttribute('aria-describedby', errId);
      } else {
        errEl.textContent = '';
        errEl.hidden = true;
        num.removeAttribute('aria-invalid');
        num.removeAttribute('aria-describedby');
      }
      resetBtn.hidden = draftFlat[flatKey].trim() === '';
      const n = Number(trimmed);
      if (trimmed === '') rng.value = '100';
      else if (Number.isInteger(n) && n >= spec.min && n <= spec.max) rng.value = String(n);
      updateStatusAndWarnings();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    rng.oninput = () => {
      num.value = rng.value === '100' ? '' : rng.value;
      onEdit(num.value);
    };
    num.oninput = () => onEdit(num.value);
    resetBtn.onclick = () => {
      num.value = '';
      rng.value = '100';
      onEdit('');
    };

    ctrlMap.set(flatKey, { num, rng, resetBtn, errEl, errId, lblEl: nameEl, spec, defaultSlider: 100 });
    controls.append(rng, num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function makeCapBlock(spec) {
    const card = document.createElement('div');
    card.className = 'v14-card';

    const title = document.createElement('strong');
    title.id = 'v1406_cap_' + spec.i18n;
    card.append(title);

    const row = document.createElement('div');
    row.className = 'v14-row';
    row.style.marginTop = '8px';

    const parts = [
      { key: 'shift', min: -15, max: 15, def: 0, ph: '0', lblKey: 'capShiftLbl' },
      { key: 'scale', min: 50, max: 150, def: 100, ph: '100%', lblKey: 'capScaleLbl' },
      { key: 'limit', min: 1, max: 90, def: null, phKey: 'capLimitPh', lblKey: 'capLimitLbl' },
    ];

    for (const part of parts) {
      const flatKey = 'cap:' + spec.id + ':' + part.key;
      const inputId = 'v1406_' + spec.i18n + '_' + part.key;
      const errId = inputId + '_err';

      const lbl = document.createElement('label');
      lbl.setAttribute('for', inputId);
      const spanLbl = document.createElement('span');
      spanLbl.id = inputId + '_lbl';

      const tools = document.createElement('div');
      tools.className = 'v14-tools';

      const num = document.createElement('input');
      num.id = inputId;
      num.type = 'number';
      num.min = String(part.min);
      num.max = String(part.max);
      num.step = '1';
      if (part.ph) num.placeholder = part.ph;

      const resetSpan = document.createElement('span');
      const resetBtn = document.createElement('button');
      resetBtn.type = 'button';
      resetBtn.className = 'btn-sm';
      resetBtn.textContent = '↺';
      resetBtn.hidden = true;
      resetSpan.append(resetBtn);

      const errEl = document.createElement('small');
      errEl.id = errId;
      errEl.className = 'muted';
      errEl.setAttribute('role', 'alert');
      errEl.hidden = true;

      const onEdit = valStr => {
        const trimmed = String(valStr ?? '').trim();
        const isDef = part.def !== null && trimmed === String(part.def);
        draftFlat[flatKey] = isDef ? '' : String(valStr ?? '');
        const v = validateFlat(draftFlat, false);
        fieldErrors[flatKey] = v.errors[flatKey] || '';
        if (v.errors[flatKey]) {
          errEl.textContent = v.errors[flatKey];
          errEl.hidden = false;
          num.setAttribute('aria-invalid', 'true');
          num.setAttribute('aria-describedby', errId);
        } else {
          errEl.textContent = '';
          errEl.hidden = true;
          num.removeAttribute('aria-invalid');
          num.removeAttribute('aria-describedby');
        }
        resetBtn.hidden = draftFlat[flatKey].trim() === '';
        updateStatusAndWarnings();
        updatePreview();
        renderAllTable();
        syncNav();
      };

      num.oninput = () => onEdit(num.value);
      resetBtn.onclick = () => { num.value = ''; onEdit(''); };

      ctrlMap.set(flatKey, {
        num, rng: null, resetBtn, errEl, errId,
        lblEl: spanLbl, capPart: part, spec, defaultSlider: part.def ?? 90,
      });
      tools.append(num, resetSpan);
      lbl.append(spanLbl, tools, errEl);
      row.append(lbl);
    }

    card.append(row);
    return card;
  }

  function makeSystemCritControl() {
    const flatKey = 'sys:' + SYS_CRIT_KEY;
    const inputId = 'v1406MonsterCrit';
    const errId = 'v1406MonsterCritErr';

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.id = 'v1406MonsterCritLbl';
    const swBadge = document.createElement('span');
    swBadge.id = 'v1406ServerWideBadge';
    swBadge.className = 'badge';
    head.append(nameEl, swBadge);

    const tools = document.createElement('div');
    tools.className = 'v14-tools';

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = '0';
    num.max = '100';
    num.step = '0.01';
    num.placeholder = '5%';

    const resetSpan = document.createElement('span');
    const resetBtn = document.createElement('button');
    resetBtn.type = 'button';
    resetBtn.className = 'btn-sm';
    resetBtn.textContent = '↺';
    resetBtn.hidden = true;
    resetSpan.append(resetBtn);

    const hintEl = document.createElement('small');
    hintEl.id = 'v1406MonsterCritHint';
    hintEl.className = 'muted';

    const errEl = document.createElement('small');
    errEl.id = errId;
    errEl.className = 'muted';
    errEl.setAttribute('role', 'alert');
    errEl.hidden = true;

    const onEdit = valStr => {
      const trimmed = String(valStr ?? '').trim();
      const parsed = parseOptionalCritPct(trimmed);
      draftFlat[flatKey] = (parsed.ok && parsed.permyriad === null) ? '' : String(valStr ?? '');
      const v = validateFlat(draftFlat, false);
      fieldErrors[flatKey] = v.errors[flatKey] || '';
      if (v.errors[flatKey]) {
        errEl.textContent = v.errors[flatKey];
        errEl.hidden = false;
        num.setAttribute('aria-invalid', 'true');
        num.setAttribute('aria-describedby', errId);
      } else {
        errEl.textContent = '';
        errEl.hidden = true;
        num.removeAttribute('aria-invalid');
        num.removeAttribute('aria-describedby');
      }
      resetBtn.hidden = draftFlat[flatKey].trim() === '';
      updateStatusAndWarnings();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    num.oninput = () => onEdit(num.value);
    resetBtn.onclick = () => { num.value = ''; onEdit(''); };

    ctrlMap.set(flatKey, { num, rng: null, resetBtn, errEl, errId, lblEl: nameEl, isSystem: true, defaultSlider: 5 });
    tools.append(num, resetSpan);
    wrap.append(head, tools, hintEl, errEl);
    return wrap;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();

    let titleEl = byId('v1406Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1406Title';
      titleEl.setAttribute('tabindex', '-1');
    }
    titleEl.style.margin = '0';

    const hdrBar = document.createElement('div');
    hdrBar.className = 'v14-tools';
    hdrBar.style.justifyContent = 'space-between';
    hdrBar.style.marginBottom = '10px';

    const titleGroup = document.createElement('div');
    titleGroup.className = 'v14-tools';
    const baseBadge = document.createElement('span');
    baseBadge.id = 'v1406BaseBadge';
    baseBadge.className = 'badge';
    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1406Status';
    statusBadge.className = 'badge';
    titleGroup.append(titleEl, baseBadge, statusBadge);
    hdrBar.append(titleGroup);

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    topTools.style.marginBottom = '10px';

    const onLbl = document.createElement('label');
    onLbl.className = 'v14-tools';
    const onInput = document.createElement('input');
    onInput.id = 'v1406On';
    onInput.type = 'checkbox';
    onInput.className = 'bs-toggle';
    const onSpan = document.createElement('span');
    onSpan.id = 'v1406OnLbl';
    onLbl.append(onInput, onSpan);

    const presetWrap = document.createElement('label');
    presetWrap.className = 'v14-tools';
    const presetLbl = document.createElement('span');
    presetLbl.id = 'v1406PresetLbl';
    const presetSel = document.createElement('select');
    presetSel.id = 'v1406Preset';
    for (const [val, optId] of [['default', 'v1406PreDef'], ['gentle', 'v1406PreGentle']]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = optId;
      presetSel.append(opt);
    }
    presetWrap.append(presetLbl, presetSel);

    const previewBtn = document.createElement('button');
    previewBtn.id = 'v1406PreviewBtn';
    previewBtn.type = 'button';
    previewBtn.className = 'btn-sm';

    topTools.append(onLbl, presetWrap, previewBtn);

    const sharedWarn = document.createElement('p');
    sharedWarn.id = 'v1406SharedWarn';
    sharedWarn.className = 'muted';
    sharedWarn.style.margin = '0 0 10px';

    const errBox = document.createElement('div');
    errBox.id = 'v1406LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;
    errBox.style.marginBottom = '10px';
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    errRow.style.justifyContent = 'space-between';
    const errTxt = document.createElement('span');
    errTxt.id = 'v1406LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1406Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errTxt, retryBtn);
    errBox.append(errRow);

    const previewBox = document.createElement('div');
    previewBox.id = 'v1406PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = true;
    previewBox.style.marginBottom = '10px';
    const prevTitle = document.createElement('strong');
    prevTitle.id = 'v1406PreviewTitle';
    previewBox.append(prevTitle);
    for (const pid of ['v1406PrevArmour', 'v1406PrevCap', 'v1406PrevFort', 'v1406PrevTick', 'v1406PrevCrit']) {
      const line = document.createElement('div');
      line.id = pid;
      previewBox.append(line);
    }

    // Primary section 1: Armour, Evasion (R), Spell Suppression
    const mainHead = document.createElement('h3');
    mainHead.id = 'v1406Main';
    const primaryGrid = document.createElement('div');
    primaryGrid.className = 'v14-row';
    primaryGrid.style.marginBottom = '12px';
    primaryGrid.append(makeScalarControl(ROWS[0]));
    const evSpan = document.createElement('div');
    evSpan.id = 'v1406EvasionRo';
    evSpan.className = 'muted';
    evSpan.style.display = 'flex';
    evSpan.style.alignItems = 'flex-end';
    primaryGrid.append(evSpan);
    primaryGrid.append(makeScalarControl(ROWS[5]));
    primaryGrid.append(makeScalarControl(ROWS[6]));

    // Primary section 2: Resistances & Block Caps
    const secondHead = document.createElement('h3');
    secondHead.id = 'v1406Second';
    const capNote = document.createElement('p');
    capNote.id = 'v1406CapNote';
    capNote.className = 'muted';
    capNote.style.margin = '0 0 8px';
    const capsWrap = document.createElement('div');
    capsWrap.style.display = 'flex';
    capsWrap.style.flexDirection = 'column';
    capsWrap.style.gap = '8px';
    capsWrap.style.marginBottom = '12px';
    capsWrap.append(makeCapBlock(ROWS[2]), makeCapBlock(ROWS[3]), makeCapBlock(ROWS[4]));

    // Details 1: Critical strikes
    const critsDet = document.createElement('details');
    critsDet.id = 'v1406CritsDet';
    critsDet.style.marginBottom = '8px';
    const critsSum = document.createElement('summary');
    critsSum.id = 'v1406More';
    critsSum.style.cursor = 'pointer';
    const critChainWarn = document.createElement('div');
    critChainWarn.id = 'v1406CritChainWarn';
    critChainWarn.className = 'warn-banner';
    critChainWarn.setAttribute('role', 'status');
    critChainWarn.hidden = true;
    critChainWarn.style.marginTop = '8px';
    const critsGrid = document.createElement('div');
    critsGrid.className = 'v14-row';
    critsGrid.style.marginTop = '8px';
    for (const r of ROWS.filter(x => x.group === 'crits')) critsGrid.append(makeScalarControl(r));
    critsDet.append(critsSum, critChainWarn, critsGrid);

    // Details 2: Fortification
    const fortDet = document.createElement('details');
    fortDet.id = 'v1406FortDet';
    fortDet.style.marginBottom = '8px';
    const fortSum = document.createElement('summary');
    fortSum.id = 'v1406FortSum';
    fortSum.style.cursor = 'pointer';
    const fortGrid = document.createElement('div');
    fortGrid.className = 'v14-row';
    fortGrid.style.marginTop = '8px';
    for (const r of ROWS.filter(x => x.group === 'fortification')) fortGrid.append(makeScalarControl(r));
    fortDet.append(fortSum, fortGrid);

    // Details 3: Elusive
    const elusiveDet = document.createElement('details');
    elusiveDet.id = 'v1406ElusiveDet';
    elusiveDet.style.marginBottom = '8px';
    const elusiveSum = document.createElement('summary');
    elusiveSum.id = 'v1406ElusiveSum';
    elusiveSum.style.cursor = 'pointer';
    const elusiveGrid = document.createElement('div');
    elusiveGrid.className = 'v14-row';
    elusiveGrid.style.marginTop = '8px';
    for (const r of ROWS.filter(x => x.group === 'elusive')) elusiveGrid.append(makeScalarControl(r));
    elusiveDet.append(elusiveSum, elusiveGrid);

    // Details 4: Hit recovery (stun & block ticks)
    const recDet = document.createElement('details');
    recDet.id = 'v1406RecoveryDet';
    recDet.style.marginBottom = '8px';
    const recSum = document.createElement('summary');
    recSum.id = 'v1406RecoverySum';
    recSum.style.cursor = 'pointer';
    const recGrid = document.createElement('div');
    recGrid.className = 'v14-row';
    recGrid.style.marginTop = '8px';
    for (const r of ROWS.filter(x => x.group === 'recovery')) recGrid.append(makeScalarControl(r));
    recDet.append(recSum, recGrid);

    // Details 5: Monsters (base crit server-wide + monster life regen)
    const monDet = document.createElement('details');
    monDet.id = 'v1406MonstersDet';
    monDet.style.marginBottom = '8px';
    const monSum = document.createElement('summary');
    monSum.id = 'v1406MonstersSum';
    monSum.style.cursor = 'pointer';
    const monGrid = document.createElement('div');
    monGrid.className = 'v14-row';
    monGrid.style.marginTop = '8px';
    monGrid.append(makeSystemCritControl(), makeScalarControl(ROWS[17]));
    monDet.append(monSum, monGrid);

    // Details 6: All values table (12/page)
    const allDet = document.createElement('details');
    allDet.id = 'v1406AllDet';
    const allSum = document.createElement('summary');
    allSum.id = 'v1406AllSum';
    allSum.style.cursor = 'pointer';

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';
    tblTools.style.margin = '8px 0';

    const catWrap = document.createElement('label');
    catWrap.className = 'v14-tools';
    const catLbl = document.createElement('span');
    catLbl.id = 'v1406CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1406CatSel';
    for (const [val, oid] of [
      ['all', 'v1406CatAll'], ['primary', 'v1406CatPrimary'], ['crits', 'v1406CatCrits'],
      ['fortification', 'v1406CatFort'], ['elusive', 'v1406CatElusive'],
      ['recovery', 'v1406CatRecovery'], ['monsters', 'v1406CatMonsters'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      catSel.append(opt);
    }
    catWrap.append(catLbl, catSel);

    const searchWrap = document.createElement('label');
    searchWrap.className = 'v14-tools';
    const searchLbl = document.createElement('span');
    searchLbl.id = 'v1406SearchLbl';
    const searchInput = document.createElement('input');
    searchInput.id = 'v1406Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;
    searchWrap.append(searchLbl, searchInput);

    const chgWrap = document.createElement('label');
    chgWrap.className = 'v14-tools';
    const chgChk = document.createElement('input');
    chgChk.id = 'v1406ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = document.createElement('span');
    chgLbl.id = 'v1406ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    tblTools.append(catWrap, searchWrap, chgWrap);

    const region = document.createElement('div');
    region.id = 'v1406Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1406ThName', 'v1406ThCat', 'v1406ThVal', 'v1406ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1406Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    pager.style.marginTop = '8px';
    const prevBtn = document.createElement('button');
    prevBtn.id = 'v1406PrevBtn';
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.disabled = true;
    const pageOut = document.createElement('output');
    pageOut.id = 'v1406PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    pageOut.textContent = '1 / 1';
    const nextBtn = document.createElement('button');
    nextBtn.id = 'v1406NextBtn';
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.disabled = true;
    pager.append(prevBtn, pageOut, nextBtn);

    allDet.append(allSum, tblTools, region, pager);

    root.replaceChildren(
      hdrBar, topTools, sharedWarn, errBox, previewBox,
      mainHead, primaryGrid, secondHead, capNote, capsWrap,
      critsDet, fortDet, elusiveDet, recDet, monDet, allDet
    );

    // Wire events once
    onInput.onchange = () => {
      draftFlat.enabled = Boolean(onInput.checked);
      updateStatusAndWarnings();
      updatePreview();
      syncNav();
    };
    presetSel.onchange = () => applyPreset(presetSel.value);
    previewBtn.onclick = () => {
      previewOpen = !previewOpen;
      updatePreview();
    };
    retryBtn.onclick = () => load({ keepDraft: isDirty() });

    critsDet.ontoggle = () => { detailsOpen.crits = critsDet.open; };
    fortDet.ontoggle = () => { detailsOpen.fort = fortDet.open; };
    elusiveDet.ontoggle = () => { detailsOpen.elusive = elusiveDet.open; };
    recDet.ontoggle = () => { detailsOpen.recovery = recDet.open; };
    monDet.ontoggle = () => { detailsOpen.monsters = monDet.open; };
    allDet.ontoggle = () => { detailsOpen.all = allDet.open; };

    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    searchInput.oninput = () => { searchQuery = searchInput.value || ''; tablePage = 1; renderAllTable(); };
    chgChk.onchange = () => { changedOnly = Boolean(chgChk.checked); tablePage = 1; renderAllTable(); };
    prevBtn.onclick = () => { if (tablePage > 1) { tablePage--; renderAllTable(); } };
    nextBtn.onclick = () => { tablePage++; renderAllTable(); };

    applyLocalization();
    syncInputsFromDraft();
  }

  function applyPreset(presetId) {
    selectedPreset = presetId;
    // Presets replace ONLY values of this sheet and never toggle 'enabled'.
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (presetId === 'gentle') {
      draftFlat['v:armour_damage_reduction'] = '110';
    } else if (presetId !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === presetId);
      if (found && found.values && typeof found.values === 'object') {
        const applied = configToFlat({ enabled: keepEnabled, values: found.values, system: {} });
        draftFlat = applied;
      }
    }
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
  }

  function applyLocalization() {
    const t = gt();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setTxt('v1406Btn', t.btn);
    setTxt('v1406Title', t.title);
    setTxt('v1406BaseBadge', t.baseNote);
    setTxt('v1406OnLbl', t.on);
    setTxt('v1406PresetLbl', t.preset);
    setTxt('v1406PreDef', t.presetDefault);
    setTxt('v1406PreGentle', t.presetGentle);
    setTxt('v1406PreviewBtn', t.preview);
    setTxt('v1406SharedWarn', t.sharedWarning);
    setTxt('v1406LoadErrText', t.errLoad);
    setTxt('v1406Retry', t.retry);
    setTxt('v1406PreviewTitle', t.previewTitle);
    setTxt('v1406Main', t.main);
    setTxt('v1406EvasionRo', t.evasionNote);
    setTxt('v1406Second', t.second);
    setTxt('v1406CapNote', t.capDistinction);
    setTxt('v1406More', t.more);
    setTxt('v1406FortSum', t.fortGroup);
    setTxt('v1406ElusiveSum', t.elusiveGroup);
    setTxt('v1406RecoverySum', t.recoveryGroup);
    setTxt('v1406MonstersSum', t.monstersGroup);
    setTxt('v1406MonsterCritLbl', t.monsterCritTitle);
    setTxt('v1406ServerWideBadge', t.serverWide);
    setTxt('v1406MonsterCritHint', t.monsterCritHint);
    setTxt('v1406AllSum', t.allValues);
    setTxt('v1406CatLbl', t.category);
    setTxt('v1406CatAll', t.catAll);
    setTxt('v1406CatPrimary', t.catPrimary);
    setTxt('v1406CatCrits', t.catCrits);
    setTxt('v1406CatFort', t.catFort);
    setTxt('v1406CatElusive', t.catElusive);
    setTxt('v1406CatRecovery', t.catRecovery);
    setTxt('v1406CatMonsters', t.catMonsters);
    setTxt('v1406SearchLbl', t.search);
    setTxt('v1406ChangedOnlyLbl', t.changedOnly);
    setTxt('v1406ThName', t.thName);
    setTxt('v1406ThCat', t.thCategory);
    setTxt('v1406ThVal', t.thValue);
    setTxt('v1406ThAct', t.thAction);
    setTxt('v1406PrevBtn', t.prev);
    setTxt('v1406NextBtn', t.next);

    for (const r of ROWS.filter(x => x.mode === 'Cap')) {
      setTxt('v1406_cap_' + r.i18n, t[r.i18n]);
    }

    for (const [, c] of ctrlMap.entries()) {
      if (c.isSystem) {
        if (c.num) c.num.setAttribute('aria-label', t.monsterCritTitle);
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(t.monsterCritTitle));
      } else if (c.capPart) {
        const pLbl = t[c.capPart.lblKey];
        if (c.lblEl) c.lblEl.textContent = pLbl;
        if (c.num) {
          c.num.setAttribute('aria-label', `${t[c.spec.i18n]} · ${pLbl}`);
          if (c.capPart.phKey) c.num.placeholder = t[c.capPart.phKey];
        }
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(`${t[c.spec.i18n]} · ${pLbl}`));
      } else if (c.spec) {
        const lbl = t[c.spec.i18n];
        if (c.lblEl) c.lblEl.textContent = lbl;
        if (c.num) { c.num.setAttribute('aria-label', lbl); c.num.placeholder = t.inheritPh; }
        if (c.rng) c.rng.setAttribute('aria-label', lbl);
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
      }
    }

    const onEl = byId('v1406On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    const reg = byId('v1406Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

    // Re-localize active error messages without wiping unsaved values
    const v = validateFlat(draftFlat, true);
    for (const [k, c] of ctrlMap.entries()) {
      const msg = v.errors[k] || '';
      if (c.errEl) { c.errEl.textContent = msg; c.errEl.hidden = !msg; }
    }
    updateStatusAndWarnings();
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
      updateStatusAndWarnings();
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
      updateStatusAndWarnings();
      updatePreview();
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
      const firstErr = Object.values(v.errors)[0] || gt().errSave;
      emitToast(firstErr, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? gt().errConflict
          : (res?.message || gt().errSave);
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
      if (!opts.silentToast) emitToast(gt().toastSaved, 'ok');
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
    }
  }

  async function savePart(keys, opts = {}) {
    if (!Array.isArray(keys) || keys.length === 0) return save(opts);
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const partialFlat = { ...savedFlat };
    for (const k of keys) {
      if (k in draftFlat) partialFlat[k] = draftFlat[k];
    }
    const v = validateFlat(partialFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      emitToast(Object.values(v.errors)[0] || gt().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true, keys);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        emitToast(res?.status === 409 ? gt().errConflict : (res?.message || gt().errSave), 'err');
        return false;
      }
      if (res.data.meta !== undefined) lastMeta = res.data.meta;
      const acceptedFull = configToFlat(res.data.config);
      const patch = {};
      for (const k of keys) {
        if (k in acceptedFull) {
          savedFlat[k] = acceptedFull[k];
          draftFlat[k] = acceptedFull[k];
          patch[k] = acceptedFull[k];
        }
      }
      syncInputsFromDraft();
      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, patch);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      return true;
    } finally {
      saving = false;
      setControlsLocked(false, keys);
    }
  }

  function discard() {
    draftFlat = { ...savedFlat };
    fieldErrors = {};
    selectedPreset = 'default';
    const preSel = byId('v1406Preset');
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
        ru: V14_GUARD_I18N.ru.title,
        en: V14_GUARD_I18N.en.title,
      },
      aliases: 'уклонение блок подавление crit suppression evade укрепление неуловимость оглушение монстры fortification elusive stun recovery regen',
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
    savePart,
    discard,
    applyPreset,
    readDraft: readFlatDraft,
    isDirty,
    getState: () => ({
      loaded, loading, loadFailed, active, selectedPreset,
      saved: { ...savedFlat },
      draft: { ...draftFlat },
    }),
    root: () => rootEl,
  };
})();

if (typeof window !== 'undefined') window.v14Guard = v14Guard;
