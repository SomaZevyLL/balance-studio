// Balance Studio V14-06 Defences and critical strikes (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BSUI + BS14.getSection / BS14.saveSection via apiRequest().
const V14_GUARD_I18N = {
  ru: {
    btn: 'Защита и криты',
    title: 'Защита и криты',
    main: 'Броня',
    second: 'Сопротивления',
    more: 'Критические удары',
    on: 'Включить',
    preset: 'Пресеты раздела',
    presetDefault: 'Исходный (база 100%)',
    presetGentle: 'Бережный (броня 110%)',
    allValues: 'Сводная таблица всех параметров',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catPrimary: 'Броня и пределы',
    catSupp: 'Подавление чар',
    catCrits: 'Критические удары',
    catFort: 'Укрепление и неуловимость',
    catRecovery: 'Восстановление и монстры',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: 'База: стандартная игра (100%)',
    serverWide: 'Весь сервер',
    leagueScope: 'Слой лиги',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    sharedWarning: 'Общие формулы защиты и критов могут затрагивать также монстров. Пределы блока и сопротивлений применяются до последующих эффектов.',
    critChainInfo: 'Критический урон и множитель критического удара входят в одну цепочку расчёта — изменение обоих перемножает их эффект.',
    critChainWarning: 'Внимание: одновременно изменены «Критический урон» и «Множитель критического удара» одной цепочки — их эффекты перемножаются!',
    capShiftLbl: 'Сдвиг, п. п.',
    capScaleLbl: 'Масштаб бонуса, %',
    capLimitLbl: 'Потолок, %',
    capLimitPh: 'Без потолка',
    capDistinction: 'Предел и масштаб бонуса задаются раздельно; фактический шанс ограничен сверху выбранным пределом.',
    suppGroup: 'Подавление чар',
    suppDesc: 'Масштабирует итоговый шанс подавления и долю снижаемого урона чар (не выше 100%).',
    fortElusiveGroup: 'Укрепление и неуловимость',
    fortElusiveDesc: 'Длительность, максимум зарядов и снижение урона от ударов для Укрепления, а также избегание и скорость Неуловимости.',
    recoveryMonstersGroup: 'Восстановление после удара и монстры',
    recoveryMonstersDesc: 'Время оглушения, восстановление после блока, регенерация монстров и общесерверный базовый шанс крита монстров.',
    monsterCritTitle: 'Базовый крит монстров',
    monsterCritHint: 'Общесерверный базовый шанс критического удара монстров (база 5%, от 0% до 100%, шаг 0.01%).',
    evasionInspTitle: 'Инспектор шанса попадания и уклонения',
    evasionInspBadge: 'Расчёт · без правки',
    evasionInspDesc: 'Показатель уклонения в панели персонажа (ограничен 0–95%) не редактируется напрямую, так как реальный шанс попадания в бою вычисляется по меткости атакующего и уклонению защитника.',
    evasionAccLbl: 'Меткость врага',
    evasionEvaLbl: 'Ваше уклонение',
    evasionOut: (hit, evade) => `Шанс попадания врага: ${hit}% · шанс уклонения в бою: ${evade}% (панель 0–95%)`,
    liveHitLbl: 'Входящий физ. удар',
    liveArmourLbl: 'Броня цели',
    liveColHit: 'Удар по броне (предел 90%)',
    liveColCap: 'Предел сопротивлений',
    liveColCrit: 'Крит-цепочка и монстры',
    liveColFortTick: 'Укрепление и оглушение',
    liveHitVal: (basePdr, effPdr, baseDmg, effDmg) => `Снижение ${basePdr}% → ${effPdr}% · урон ${baseDmg} → ${effDmg}`,
    prevArmourLine: (pct, a40, a89) => `Броня (${pct}%): 40% → ${a40}%, 89% → ${a89}% (предел 90%)`,
    prevCapLine: (name, res) => `${name} (75% + 4%): → ${res}%`,
    prevFortLine: (pct, res) => `Укрепление (${pct}%): 0.8 → ${res}`,
    prevTickLine: (pct, tickOut) => `Оглушение (${pct}%): 0.033 с → ${tickOut} с`,
    prevCritLine: (mult, monPct) => `Цепочка ×${mult} · крит монстров ${monPct}%`,
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры защиты и критов',
    resetFieldAria: lbl => `Вернуть базовое значение: ${lbl}`,
    errLoad: 'Не удалось загрузить параметры защиты и критов.',
    errSave: 'Не удалось сохранить параметры защиты и критов.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max}.`,
    errCritPct: 'Введите число от 0 до 100 с шагом 0.01.',
    toastSaved: 'Настройки защиты и критов сохранены.',
    toastPresetApplied: name => `Пресет «${name}» применён к черновику.`,
    r_armour: 'Броня',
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
    preset: 'Section presets',
    presetDefault: 'Default (base 100%)',
    presetGentle: 'Gentle (armour 110%)',
    allValues: 'All parameters summary table',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catPrimary: 'Armour & caps',
    catSupp: 'Spell suppression',
    catCrits: 'Critical strikes',
    catFort: 'Fortification & Elusive',
    catRecovery: 'Recovery & monsters',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: 'Base: standard game (100%)',
    serverWide: 'Server-wide',
    leagueScope: 'League layer',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    sharedWarning: 'Shared defence and critical formulas may also affect monsters. Block and resistance caps apply before subsequent effects.',
    critChainInfo: 'Critical damage and critical factor belong to the same calculation chain — modifying both multiplies their effects.',
    critChainWarning: 'Warning: both Critical damage and Critical factor in the same chain are modified — their multipliers stack!',
    capShiftLbl: 'Shift, pp',
    capScaleLbl: 'Bonus scale, %',
    capLimitLbl: 'Ceiling, %',
    capLimitPh: 'No cap',
    capDistinction: 'Cap ceiling and bonus scaling are configured separately; effective chance is bounded by the resulting cap.',
    suppGroup: 'Spell suppression',
    suppDesc: 'Scales final spell suppression chance and suppressed spell damage prevention (capped at 100%).',
    fortElusiveGroup: 'Fortification and Elusive',
    fortElusiveDesc: 'Duration, maximum stacks, and hit mitigation for Fortification alongside Elusive avoidance and movement speed.',
    recoveryMonstersGroup: 'Hit recovery and monsters',
    recoveryMonstersDesc: 'Stun duration, block recovery, monster life regeneration, and server-wide monster base critical strike chance.',
    monsterCritTitle: 'Monster base crit',
    monsterCritHint: 'Server-wide monster base critical strike chance (base 5%, 0% to 100%, step 0.01%).',
    evasionInspTitle: 'Hit chance & evasion inspector',
    evasionInspBadge: 'Calculated · read only',
    evasionInspDesc: 'Character panel evasion chance (clamped 0–95%) is not directly edited because live combat hit rolls depend on attacker accuracy versus defender evasion.',
    evasionAccLbl: 'Attacker accuracy',
    evasionEvaLbl: 'Defender evasion',
    evasionOut: (hit, evade) => `Attacker hit chance: ${hit}% · combat evade chance: ${evade}% (panel 0–95%)`,
    liveHitLbl: 'Incoming phys hit',
    liveArmourLbl: 'Defender armour',
    liveColHit: 'Armour hit sample (90% cap)',
    liveColCap: 'Resistance cap',
    liveColCrit: 'Crit chain & monsters',
    liveColFortTick: 'Fortification & stun',
    liveHitVal: (basePdr, effPdr, baseDmg, effDmg) => `Mitigation ${basePdr}% → ${effPdr}% · damage ${baseDmg} → ${effDmg}`,
    prevArmourLine: (pct, a40, a89) => `Armour (${pct}%): 40% → ${a40}%, 89% → ${a89}% (90% cap)`,
    prevCapLine: (name, res) => `${name} (75% + 4%): → ${res}%`,
    prevFortLine: (pct, res) => `Fortification (${pct}%): 0.8 → ${res}`,
    prevTickLine: (pct, tickOut) => `Stun (${pct}%): 0.033 s → ${tickOut} s`,
    prevCritLine: (mult, monPct) => `Chain ×${mult} · monster crit ${monPct}%`,
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All defence and critical parameters',
    resetFieldAria: lbl => `Reset to base value: ${lbl}`,
    errLoad: 'Could not load defence and critical settings.',
    errSave: 'Could not save defence and critical settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}.`,
    errCritPct: 'Enter a number from 0 to 100 in 0.01 steps.',
    toastSaved: 'Defence and critical settings saved.',
    toastPresetApplied: name => `Preset "${name}" applied to draft.`,
    r_armour: 'Armour',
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
    { id: 'maximum_resistance', i18n: 'r_maxRes', group: 'caps', mode: 'Cap', min: -15, max: 15, base: 0 },
    { id: 'maximum_block_chance', i18n: 'r_maxBlock', group: 'caps', mode: 'Cap', min: -15, max: 15, base: 0 },
    { id: 'maximum_spell_block_chance', i18n: 'r_maxSpellBlock', group: 'caps', mode: 'Cap', min: -15, max: 15, base: 0 },
    { id: 'character_suppression_chance_capped', i18n: 'r_suppChance', group: 'supp', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'character_suppression_effect', i18n: 'r_suppEffect', group: 'supp', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'critical_damage', i18n: 'r_critDmg', group: 'crits', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'crit_damage_factor', i18n: 'r_critFactor', group: 'crits', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'critical_strike_chance', i18n: 'r_critChance', group: 'crits', mode: 'C10000', min: 50, max: 150, base: 100 },
    { id: 'fortification_duration_seconds', i18n: 'r_fortDur', group: 'fort', mode: 'T', min: 25, max: 300, base: 100 },
    { id: 'fortification_maximum', i18n: 'r_fortMax', group: 'fort', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'fortification_hit_damage_factor', i18n: 'r_fortHit', group: 'fort', mode: 'Fort', min: 50, max: 150, base: 100 },
    { id: 'elusive_avoid_pct', i18n: 'r_elusiveAvoid', group: 'fort', mode: 'C100', min: 50, max: 150, base: 100 },
    { id: 'elusive_movement_pct', i18n: 'r_elusiveMove', group: 'fort', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'player_stun_duration_seconds', i18n: 'r_stunDur', group: 'recovery', mode: 'Tick', min: 25, max: 300, base: 100 },
    { id: 'player_block_recovery_seconds', i18n: 'r_blockRec', group: 'recovery', mode: 'Tick', min: 25, max: 300, base: 100 },
    { id: 'monster_life_regen_per_second', i18n: 'r_monRegen', group: 'recovery', mode: 'P', min: 50, max: 150, base: 100 },
  ];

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
  let searchQuery = '';
  let categoryFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;
  let sampleHit = 5000;
  let sampleArmour = 25000;
  let inspAccuracy = 3000;
  let inspEvasion = 15000;

  function makeDefaultFlat() {
    const f = { enabled: false };
    for (const r of ROWS) {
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

  let ui = null;
  const paramRows = new Map();
  const capBlocks = new Map();
  const groupCards = {};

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
    return String(Math.round((Number(pm) / 100) * 100) / 100);
  }

  function configToFlat(cfg) {
    const out = makeDefaultFlat();
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    out.enabled = Boolean(c.enabled);
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    for (const r of ROWS) {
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

    for (const r of ROWS) {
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
        if (!parsed.ok) errs[k] = t.errInt(r.min, r.max);
        else if (parsed.value !== null && parsed.value !== 100) values[r.id] = parsed.value;
      }
    }

    const critKey = 'sys:' + SYS_CRIT_KEY;
    const critParsed = parseOptionalCritPct(flat[critKey]);
    if (!critParsed.ok) errs[critKey] = t.errCritPct;
    else if (critParsed.permyriad !== null) system[SYS_CRIT_KEY] = critParsed.permyriad;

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
    studioNav.register(VIEW_KEY, {
      save, discard,
      snapshots: () => bsAdmin.formulaSnapshots(VIEW_KEY, ROWS, gt(), savedFlat, draftFlat)
    });
  }

  function syncNav() {
    if (typeof studioNav !== 'undefined' && typeof studioNav.refresh === 'function') {
      studioNav.refresh(VIEW_KEY);
    }
    if (ui) {
      const check = validateFlat(draftFlat, false);
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: check.ok, saving });
    }
  }

  function isRowChanged(r) {
    if (r.mode === 'Cap') {
      return Boolean(draftFlat['cap:' + r.id + ':shift']?.trim()
        || draftFlat['cap:' + r.id + ':scale']?.trim()
        || draftFlat['cap:' + r.id + ':limit']?.trim());
    }
    return Boolean(draftFlat['v:' + r.id]?.trim());
  }

  function resetRow(r) {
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

  function setControlsLocked(locked) {
    if (ui) ui.hdr.setLocked(locked);
    syncInputsFromDraft(locked);
  }

  function syncInputsFromDraft(forceLocked) {
    const locked = forceLocked !== undefined ? forceLocked : saving;
    if (ui && ui.hdr.onInput) ui.hdr.onInput.checked = Boolean(draftFlat.enabled);

    for (const [k, rowUi] of paramRows.entries()) {
      rowUi.sync(draftFlat[k] ?? '', fieldErrors[k] || '', locked);
    }

    for (const [id, block] of capBlocks.entries()) {
      let modified = false;
      for (const part of block.parts) {
        const val = draftFlat[part.flatKey] ?? '';
        const err = fieldErrors[part.flatKey] || '';
        const isMod = val.trim() !== '';
        if (isMod) modified = true;
        const disp = isMod ? val : (part.hasBase ? String(part.def) : '');
        if (part.num.value !== disp) part.num.value = disp;
        part.num.disabled = locked;
        part.resetBtn.disabled = locked || !isMod;
        part.resetBtn.classList.toggle('is-active', isMod && !locked);
        part.errEl.textContent = err;
        part.errEl.hidden = !err;
        if (err) {
          part.num.setAttribute('aria-invalid', 'true');
          part.num.setAttribute('aria-describedby', part.errId);
        } else {
          part.num.removeAttribute('aria-invalid');
          part.num.removeAttribute('aria-describedby');
        }
      }
      block.el.classList.toggle('is-modified', modified);
    }

    updateGroupCounts();
    updateStatusAndWarnings();
    updatePreview();
    updateEvasionInspector();
    renderAllTable();
  }

  function updateGroupCounts() {
    const countFor = list => list.reduce((acc, r) => acc + (isRowChanged(r) ? 1 : 0), 0);
    groupCards.armour?.setEditCount(countFor(ROWS.filter(r => r.group === 'primary')));
    groupCards.caps?.setEditCount(countFor(ROWS.filter(r => r.group === 'caps')));
    groupCards.supp?.setEditCount(countFor(ROWS.filter(r => r.group === 'supp')));
    groupCards.crits?.setEditCount(countFor(ROWS.filter(r => r.group === 'crits')));
    groupCards.fort?.setEditCount(countFor(ROWS.filter(r => r.group === 'fort')));
    const recCount = countFor(ROWS.filter(r => r.group === 'recovery'))
      + (draftFlat['sys:' + SYS_CRIT_KEY]?.trim() ? 1 : 0);
    groupCards.recovery?.setEditCount(recCount);
  }

  function updateStatusAndWarnings() {
    const t = gt();
    const check = validateFlat(draftFlat, false);
    const hasEdits = Object.keys(check.payload.values).length > 0 || Object.keys(check.payload.system).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    if (ui) {
      ui.hdr.setStatus(!draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle), isAct ? 'ok' : '');
      ui.hdr.setDirtyState({ dirty: isDirty(), valid: check.ok, saving });
      ui.loadErr.set(t.errLoad, loadFailed, 'danger');

      const bothCrits = Boolean(check.payload.values.critical_damage) && Boolean(check.payload.values.crit_damage_factor);
      ui.critWarn.set(bothCrits ? t.critChainWarning : t.critChainInfo, true, bothCrits ? 'warn' : 'info');
      const warnEl = byId('v1406CritChainWarn');
      if (warnEl) warnEl.hidden = !bothCrits;
    }
  }

  function updateEvasionInspector() {
    const out = byId('v1406EvasionOut');
    if (!out) return;
    const acc = Math.max(0, Number(inspAccuracy) || 0);
    const eva = Math.max(0, Number(inspEvasion) || 0);
    const hitChance = acc <= 0
      ? 5
      : Math.max(5, Math.min(100, Math.floor((acc / (acc + Math.pow(eva / 5, 0.9))) * 125 + 0.5)));
    const evadeChance = Math.max(0, Math.min(95, 100 - hitChance));
    out.textContent = gt().evasionOut(hitChance, evadeChance);
  }

  function updatePreview() {
    if (!ui) return;
    const t = gt();
    const v = validateFlat(draftFlat, false).payload;
    const armourPct = v.values.armour_damage_reduction ?? 100;
    const hit = Math.max(1, Number(sampleHit) || 5000);
    const arm = Math.max(0, Number(sampleArmour) || 25000);
    const basePdr = arm <= 0 ? 0 : Math.min(90, Math.floor((arm / (arm + hit * 5)) * 100 + 0.5));
    const effPdr = Math.min(90, Math.max(0, Math.round(basePdr * armourPct / 100 * 100) / 100));
    const baseDmg = Math.round(hit * (1 - basePdr / 100));
    const effDmg = Math.round(hit * (1 - effPdr / 100));

    const a40 = Math.min(90, Math.max(0, Math.round(40 * armourPct / 100 * 100) / 100));
    const a89 = Math.min(90, Math.max(0, Math.round(89 * armourPct / 100 * 100) / 100));

    const capSpec = v.values.maximum_resistance || { shift: 0, scale: 100, limit: null };
    const capCore = Math.min(90, 75 + capSpec.shift + Math.round(4 * capSpec.scale / 100));
    const capRes = capSpec.limit !== null && capSpec.limit !== undefined ? Math.min(capSpec.limit, capCore) : capCore;

    const fortPct = v.values.fortification_hit_damage_factor ?? 100;
    const fortRes = Math.max(0, Math.min(1, Math.round((1 - (1 - 0.8) * fortPct / 100) * 1000) / 1000));

    const tickPct = v.values.player_stun_duration_seconds ?? 100;
    const tickOut = Math.min(60, Math.round(Math.ceil(Math.round(0.033 / 0.033) * tickPct / 100) * 0.033 * 1000) / 1000);

    const critDmgPct = v.values.critical_damage ?? 100;
    const critFacPct = v.values.crit_damage_factor ?? 100;
    const critChainMult = Math.round((critDmgPct / 100) * (critFacPct / 100) * 100) / 100;
    const bothCrits = critDmgPct !== 100 && critFacPct !== 100;

    const critPm = v.system[SYS_CRIT_KEY] ?? SYS_CRIT_BASE_PM;
    const critPctStr = formatPctFromPermyriad(critPm);

    ui.live.setMetric('hit', t.liveHitVal(basePdr, effPdr, baseDmg, effDmg), {
      tone: armourPct > 100 ? 'boosted' : armourPct < 100 ? 'nerfed' : '',
      sub: t.prevArmourLine(armourPct, a40, a89),
    });
    ui.live.setMetric('cap', t.prevCapLine(t.r_maxRes, capRes), {
      tone: capRes > 79 ? 'boosted' : capRes < 79 ? 'nerfed' : '',
    });
    ui.live.setMetric('crit', t.prevCritLine(critChainMult.toFixed(2), critPctStr), {
      tone: bothCrits ? 'warn' : (critChainMult !== 1 || critPm !== SYS_CRIT_BASE_PM ? 'boosted' : ''),
    });
    ui.live.setMetric('fort', t.prevFortLine(fortPct, fortRes), {
      tone: fortPct !== 100 ? 'boosted' : '',
      sub: t.prevTickLine(tickPct, tickOut),
    });
    ui.live.setFoot(bothCrits ? t.critChainWarning : '', bothCrits ? 'warn' : '');
  }

  function categoryLabel(group) {
    const t = gt();
    if (group === 'primary' || group === 'caps') return t.catPrimary;
    if (group === 'supp') return t.catSupp;
    if (group === 'crits') return t.catCrits;
    if (group === 'fort') return t.catFort;
    if (group === 'recovery') return t.catRecovery;
    return t.catAll;
  }

  function formatRowValueForTable(r) {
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

  function renderAllTable() {
    const tbody = byId('v1406Rows');
    if (!tbody || !ui) return;

    const t = gt();
    const q = searchQuery.trim().toLowerCase();
    const allEntries = [
      ...ROWS.map(r => ({
        kind: 'formula',
        row: r,
        group: r.group === 'caps' ? 'primary' : r.group,
        ru: V14_GUARD_I18N.ru[r.i18n],
        en: V14_GUARD_I18N.en[r.i18n],
        label: t[r.i18n],
      })),
      {
        kind: 'system',
        group: 'recovery',
        ru: V14_GUARD_I18N.ru.monsterCritTitle,
        en: V14_GUARD_I18N.en.monsterCritTitle,
        label: `${t.monsterCritTitle} (${t.serverWide})`,
      },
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

    const editedTotal = allEntries.filter(e =>
      e.kind === 'system' ? Boolean(draftFlat['sys:' + SYS_CRIT_KEY]?.trim()) : isRowChanged(e.row)
    ).length;
    ui.allSumUi?.setCount(allEntries.length, editedTotal);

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

        if (e.kind === 'system') {
          const raw = draftFlat['sys:' + SYS_CRIT_KEY]?.trim() || '';
          tdVal.textContent = raw === '' ? '5%' : raw + '%';
          const rst = document.createElement('button');
          rst.type = 'button';
          rst.className = 'bsu-reset-btn' + (raw !== '' ? ' is-active' : '');
          if (globalThis.bsSprites) rst.append(bsSprites.glyph('undo', 16));
          else rst.textContent = '↺';
          rst.disabled = saving || raw === '';
          rst.setAttribute('aria-label', t.resetFieldAria(t.monsterCritTitle));
          rst.onclick = () => {
            draftFlat['sys:' + SYS_CRIT_KEY] = '';
            delete fieldErrors['sys:' + SYS_CRIT_KEY];
            syncInputsFromDraft();
            syncNav();
          };
          tdAct.append(rst);
        } else {
          tdVal.textContent = formatRowValueForTable(e.row);
          const changed = isRowChanged(e.row);
          const rst = document.createElement('button');
          rst.type = 'button';
          rst.className = 'bsu-reset-btn' + (changed ? ' is-active' : '');
          if (globalThis.bsSprites) rst.append(bsSprites.glyph('undo', 16));
          else rst.textContent = '↺';
          rst.disabled = saving || !changed;
          rst.setAttribute('aria-label', t.resetFieldAria(e.label));
          rst.onclick = () => resetRow(e.row);
          tdAct.append(rst);
        }
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    ui.pager.update(tablePage, totalPages, saving);
  }

  function makeScalarRow(spec) {
    const flatKey = 'v:' + spec.id;
    const inputId = 'v1406_f_' + spec.i18n;
    const rowUi = BSUI.createParamRow({
      formulaId: spec.id,
      fieldKey: flatKey,
      inputId,
      rangeId: inputId + '_rng',
      errId: inputId + '_err',
      labelId: inputId + '_lbl',
      min: spec.min,
      max: spec.max,
      step: '1',
      baseValue: 100,
      unit: '%',
      rangeText: `${spec.min}–${spec.max}%`,
      onChange: val => {
        draftFlat[flatKey] = val;
        const v = validateFlat(draftFlat, false);
        fieldErrors[flatKey] = v.errors[flatKey] || '';
        syncInputsFromDraft();
        syncNav();
      },
    });
    paramRows.set(flatKey, rowUi);
    return rowUi.el;
  }

  function makeCapSubBlock(spec) {
    const box = BSUI.el('div', 'bsu-subblock');
    box.setAttribute('data-formula-id', spec.id);

    const head = BSUI.el('div', 'bsu-subblock-head');
    const title = BSUI.el('strong', 'bsu-subblock-title');
    title.id = 'v1406_cap_' + spec.i18n;
    const basePill = BSUI.el('span', 'bsu-base-pill');
    basePill.id = 'v1406_cap_base_' + spec.i18n;
    head.append(title, basePill);

    const grid = BSUI.el('div', 'bsu-subblock-grid');
    const parts = [
      { key: 'shift', min: -15, max: 15, def: 0, hasBase: true, lblKey: 'capShiftLbl' },
      { key: 'scale', min: 50, max: 150, def: 100, hasBase: true, lblKey: 'capScaleLbl' },
      { key: 'limit', min: 1, max: 90, def: null, hasBase: false, phKey: 'capLimitPh', lblKey: 'capLimitLbl' },
    ];

    const builtParts = [];
    for (const part of parts) {
      const flatKey = 'cap:' + spec.id + ':' + part.key;
      const inputId = 'v1406_' + spec.i18n + '_' + part.key;
      const errId = inputId + '_err';

      const field = BSUI.el('div', 'bsu-mini-field');
      const lbl = document.createElement('label');
      lbl.className = 'bsu-mini-lbl';
      lbl.id = inputId + '_lbl';
      lbl.setAttribute('for', inputId);

      const ctrl = BSUI.el('div', 'bsu-mini-ctrl');
      const num = document.createElement('input');
      num.type = 'number';
      num.id = inputId;
      num.min = String(part.min);
      num.max = String(part.max);
      num.step = '1';
      num.inputMode = 'numeric';
      if (part.hasBase) num.value = String(part.def);

      const resetBtn = BSUI.el('button', 'bsu-reset-btn', '↺');
      if (globalThis.bsSprites) resetBtn.replaceChildren(bsSprites.glyph('undo', 16));
      resetBtn.type = 'button';
      resetBtn.disabled = true;

      const errEl = BSUI.el('small', 'bsu-param-err');
      errEl.id = errId;
      errEl.setAttribute('role', 'alert');
      errEl.hidden = true;

      num.oninput = () => {
        const raw = String(num.value ?? '');
        const trimmed = raw.trim();
        const isDef = part.hasBase && trimmed !== '' && Number(trimmed) === part.def;
        draftFlat[flatKey] = trimmed === '' || isDef ? '' : raw;
        const v = validateFlat(draftFlat, false);
        fieldErrors[flatKey] = v.errors[flatKey] || '';
        syncInputsFromDraft();
        syncNav();
      };
      num.onblur = () => {
        if (part.hasBase && String(num.value ?? '').trim() === '') {
          num.value = String(part.def);
        }
      };
      resetBtn.onclick = () => {
        draftFlat[flatKey] = '';
        delete fieldErrors[flatKey];
        syncInputsFromDraft();
        syncNav();
      };

      ctrl.append(num, resetBtn);
      field.append(lbl, ctrl, errEl);
      grid.append(field);
      builtParts.push({ ...part, flatKey, inputId, errId, lblEl: lbl, num, resetBtn, errEl });
    }

    box.append(head, grid);
    capBlocks.set(spec.id, { el: box, spec, titleEl: title, basePill, parts: builtParts });
    return box;
  }

  function makeMonsterCritRow() {
    const flatKey = 'sys:' + SYS_CRIT_KEY;
    const rowUi = BSUI.createParamRow({
      fieldKey: flatKey,
      inputId: 'v1406MonsterCrit',
      errId: 'v1406MonsterCritErr',
      labelId: 'v1406MonsterCritLbl',
      hintId: 'v1406MonsterCritHint',
      min: 0,
      max: 100,
      step: '0.01',
      slider: false,
      baseValue: 5,
      unit: '%',
      rangeText: '0–100%',
      onChange: val => {
        const parsed = parseOptionalCritPct(val);
        draftFlat[flatKey] = (parsed.ok && parsed.permyriad === null) ? '' : val;
        const v = validateFlat(draftFlat, false);
        fieldErrors[flatKey] = v.errors[flatKey] || '';
        syncInputsFromDraft();
        syncNav();
      },
    });
    paramRows.set(flatKey, rowUi);
    return rowUi.el;
  }

  function buildEvasionInspector() {
    const box = BSUI.el('div', 'bsu-inspector');
    box.id = 'v1406EvasionInspector';
    box.setAttribute('data-formula-id', 'evasion_chance_clamped');

    const head = BSUI.el('div', 'bsu-inspector-head');
    const title = BSUI.el('strong', 'bsu-inspector-title');
    title.id = 'v1406EvasionInspTitle';
    const badge = BSUI.el('span', 'badge bsu-scope-badge');
    badge.id = 'v1406EvasionInspBadge';
    head.append(title, badge);

    const desc = BSUI.el('small', 'bsu-param-hint');
    desc.id = 'v1406EvasionInspDesc';

    const inputs = BSUI.el('div', 'bsu-inspector-inputs');
    const accWrap = BSUI.el('label', 'bsu-inspector-field');
    const accSpan = BSUI.el('span');
    accSpan.id = 'v1406EvasionAccLbl';
    const accIn = document.createElement('input');
    accIn.id = 'v1406EvasionAcc';
    accIn.type = 'number';
    accIn.min = '0';
    accIn.max = '1000000';
    accIn.step = '100';
    accIn.value = String(inspAccuracy);
    accIn.oninput = () => { inspAccuracy = Math.max(0, Number(accIn.value) || 0); updateEvasionInspector(); };
    accWrap.append(accSpan, accIn);

    const evaWrap = BSUI.el('label', 'bsu-inspector-field');
    const evaSpan = BSUI.el('span');
    evaSpan.id = 'v1406EvasionEvaLbl';
    const evaIn = document.createElement('input');
    evaIn.id = 'v1406EvasionEva';
    evaIn.type = 'number';
    evaIn.min = '0';
    evaIn.max = '1000000';
    evaIn.step = '500';
    evaIn.value = String(inspEvasion);
    evaIn.oninput = () => { inspEvasion = Math.max(0, Number(evaIn.value) || 0); updateEvasionInspector(); };
    evaWrap.append(evaSpan, evaIn);

    inputs.append(accWrap, evaWrap);

    const out = BSUI.el('div', 'bsu-inspector-out');
    out.id = 'v1406EvasionOut';
    out.setAttribute('aria-live', 'polite');

    box.append(head, desc, inputs, out);
    return box;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    root.classList.add('bsu-sheet-host');
    paramRows.clear();
    capBlocks.clear();

    const sheet = BSUI.el('div', 'bsu-sheet');

    const hdr = BSUI.createEditorHeader({
      prefix: 'v1406',
      titleId: 'v1406Title',
      statusId: 'v1406Status',
      descId: 'v1406SharedWarn',
      onId: 'v1406On',
      onLabelId: 'v1406OnLbl',
      presetId: 'v1406Preset',
      presetLabelId: 'v1406PresetLbl',
      presets: [
        { value: 'default', optId: 'v1406PreDef' },
        { value: 'gentle', optId: 'v1406PreGentle' },
      ],
      badges: [{ id: 'v1406ScopeBadge', className: 'bsu-scope-badge' }],
      onToggle: checked => {
        draftFlat.enabled = checked;
        updateStatusAndWarnings();
        updatePreview();
        syncNav();
      },
      onApplyPreset: val => applyPreset(val, true),
      onSave: () => save(),
      onDiscard: () => discard(),
    });

    const loadErr = BSUI.createNotice({
      id: 'v1406LoadErr',
      textId: 'v1406LoadErrText',
      retryId: 'v1406Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => load({ keepDraft: isDirty() }),
    });

    // Live Preview controls (incoming hit + armour)
    const hitCtrl = BSUI.el('label', 'bsu-live-ctrl');
    const hitLbl = BSUI.el('span');
    hitLbl.id = 'v1406LiveHitLbl';
    const hitIn = document.createElement('input');
    hitIn.id = 'v1406LiveHit';
    hitIn.type = 'number';
    hitIn.min = '100';
    hitIn.max = '1000000';
    hitIn.step = '100';
    hitIn.value = String(sampleHit);
    hitIn.oninput = () => { sampleHit = Math.max(1, Number(hitIn.value) || 5000); updatePreview(); };
    hitCtrl.append(hitLbl, hitIn);

    const armCtrl = BSUI.el('label', 'bsu-live-ctrl');
    const armLbl = BSUI.el('span');
    armLbl.id = 'v1406LiveArmLbl';
    const armIn = document.createElement('input');
    armIn.id = 'v1406LiveArm';
    armIn.type = 'number';
    armIn.min = '0';
    armIn.max = '1000000';
    armIn.step = '1000';
    armIn.value = String(sampleArmour);
    armIn.oninput = () => { sampleArmour = Math.max(0, Number(armIn.value) || 0); updatePreview(); };
    armCtrl.append(armLbl, armIn);

    const live = BSUI.createLiveSummary({
      id: 'v1406PreviewBox',
      titleId: 'v1406PreviewTitle',
      baseId: 'v1406BaseBadge',
      controls: [hitCtrl, armCtrl],
      items: [
        { key: 'hit', valueId: 'v1406LiveHitVal', subId: 'v1406PrevArmour' },
        { key: 'cap', valueId: 'v1406PrevCap' },
        { key: 'crit', valueId: 'v1406PrevCrit' },
        { key: 'fort', valueId: 'v1406PrevFort', subId: 'v1406PrevTick' },
      ],
    });

    // 2-Column Independent Masonry Group Cards (no empty vertical holes)
    const grid = BSUI.createGroupGrid('bsu-masonry');
    const colLeft = BSUI.createCardColumn();
    const colRight = BSUI.createCardColumn();

    const cArmour = BSUI.createGroupCard({ id: 'v1406CardArmour', titleId: 'v1406Main' });
    cArmour.body.append(makeScalarRow(ROWS[0]), buildEvasionInspector());

    const cCaps = BSUI.createGroupCard({ id: 'v1406CardCaps', titleId: 'v1406Second', descId: 'v1406CapNote' });
    cCaps.body.append(makeCapSubBlock(ROWS[1]), makeCapSubBlock(ROWS[2]), makeCapSubBlock(ROWS[3]));

    const cSupp = BSUI.createGroupCard({ id: 'v1406CardSupp', titleId: 'v1406SuppTitle', descId: 'v1406SuppDesc' });
    cSupp.body.append(makeScalarRow(ROWS[4]), makeScalarRow(ROWS[5]));

    const cCrits = BSUI.createGroupCard({ id: 'v1406CardCrits', titleId: 'v1406More' });
    const critWarn = BSUI.createNotice({ id: 'v1406CritChainInfo', tone: 'info' });
    const critAlertHidden = BSUI.el('span');
    critAlertHidden.id = 'v1406CritChainWarn';
    critAlertHidden.hidden = true;
    cCrits.body.append(critWarn.el, critAlertHidden, makeScalarRow(ROWS[6]), makeScalarRow(ROWS[7]), makeScalarRow(ROWS[8]));

    const cFort = BSUI.createGroupCard({ id: 'v1406CardFort', titleId: 'v1406FortTitle', descId: 'v1406FortDesc' });
    cFort.body.append(
      makeScalarRow(ROWS[9]),
      makeScalarRow(ROWS[10]),
      makeScalarRow(ROWS[11]),
      makeScalarRow(ROWS[12]),
      makeScalarRow(ROWS[13])
    );

    const cRecovery = BSUI.createGroupCard({
      id: 'v1406CardRecovery',
      titleId: 'v1406RecTitle',
      descId: 'v1406RecDesc',
      scopeBadgeId: 'v1406ServerWideBadge',
    });
    cRecovery.body.append(
      makeScalarRow(ROWS[14]),
      makeScalarRow(ROWS[15]),
      makeScalarRow(ROWS[16]),
      makeMonsterCritRow()
    );

    groupCards.armour = cArmour;
    groupCards.caps = cCaps;
    groupCards.supp = cSupp;
    groupCards.crits = cCrits;
    groupCards.fort = cFort;
    groupCards.recovery = cRecovery;

    colLeft.append(cArmour.el, cCrits.el, cFort.el);
    colRight.append(cCaps.el, cSupp.el, cRecovery.el);
    grid.append(colLeft, colRight);

    // Collapsible All Values Table Card
    const tblCard = BSUI.el('div', 'bsu-table-card bsu-summary-card');
    const allDet = document.createElement('details');
    allDet.id = 'v1406AllDet';
    allDet.className = 'bsu-table-details';
    const allSumUi = BSUI.createSummaryHeader({
      sumId: 'v1406AllSum',
      titleId: 'v1406AllSumTitle',
      countId: 'v1406AllCount',
    });
    const allSum = allSumUi.sumEl;

    const filterBar = BSUI.el('div', 'bsu-filter-bar');
    const catSel = document.createElement('select');
    catSel.id = 'v1406CatSel';
    for (const [val, oid] of [
      ['all', 'v1406CatAll'],
      ['primary', 'v1406CatPrimary'],
      ['supp', 'v1406CatSupp'],
      ['crits', 'v1406CatCrits'],
      ['fort', 'v1406CatFort'],
      ['recovery', 'v1406CatRecovery'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      catSel.append(opt);
    }

    const searchInput = document.createElement('input');
    searchInput.id = 'v1406Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;

    const chgWrap = BSUI.el('label', 'v14-tools');
    const chgChk = document.createElement('input');
    chgChk.id = 'v1406ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = BSUI.el('span');
    chgLbl.id = 'v1406ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    filterBar.append(catSel, searchInput, chgWrap);

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1406Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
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

    const pager = BSUI.createPager({
      id: 'v1406Pager',
      prevId: 'v1406PrevBtn',
      infoId: 'v1406PageOut',
      nextId: 'v1406NextBtn',
      onPrev: () => { if (tablePage > 1) { tablePage--; renderAllTable(); } },
      onNext: () => { tablePage++; renderAllTable(); },
    });

    catSel.onchange = () => { categoryFilter = catSel.value || 'all'; tablePage = 1; renderAllTable(); };
    searchInput.oninput = () => { searchQuery = searchInput.value || ''; tablePage = 1; renderAllTable(); };
    chgChk.onchange = () => { changedOnly = Boolean(chgChk.checked); tablePage = 1; renderAllTable(); };

    allDet.append(allSum, filterBar, region, pager.el);
    tblCard.append(allDet);

    sheet.append(hdr.el, loadErr.el, live.el, grid, tblCard);
    root.replaceChildren(sheet);

    ui = { hdr, loadErr, live, critWarn, pager, searchInput, catSel, allSumUi };

    applyLocalization();
    syncInputsFromDraft();
  }

  function applyPreset(presetId, notify = false) {
    selectedPreset = presetId || 'default';
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (selectedPreset === 'gentle') {
      draftFlat['v:armour_damage_reduction'] = '110';
    } else if (selectedPreset !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === selectedPreset);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values, system: {} });
      }
    }
    if (ui && ui.hdr.presetSel) ui.hdr.presetSel.value = selectedPreset;
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
    if (notify) {
      const t = gt();
      emitToast(t.toastPresetApplied(selectedPreset === 'gentle' ? t.presetGentle : t.presetDefault), 'info');
    }
  }

  function applyLocalization() {
    const t = gt();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    setTxt('v1406Btn', t.btn);
    if (ui) {
      ui.hdr.localize({
        title: t.title,
        desc: t.sharedWarning,
        enable: t.on,
        presetsTitle: t.preset,
        presetLabels: { default: t.presetDefault, gentle: t.presetGentle },
      });
      if (ui.hdr.scopeBadges[0]) ui.hdr.scopeBadges[0].textContent = t.leagueScope;
      ui.loadErr.actionBtn.textContent = t.retry;
      ui.live.localize({
        baseNote: t.baseNote,
        labels: {
          hit: t.liveColHit,
          cap: t.liveColCap,
          crit: t.liveColCrit,
          fort: t.liveColFortTick,
        },
      });
      ui.pager.localize({ prev: t.prev, next: t.next });
      ui.searchInput.placeholder = t.search;
      ui.searchInput.setAttribute('aria-label', t.search);
      ui.catSel.setAttribute('aria-label', t.category);
    }

    setTxt('v1406LiveHitLbl', t.liveHitLbl);
    setTxt('v1406LiveArmLbl', t.liveArmourLbl);
    setTxt('v1406EvasionInspTitle', t.evasionInspTitle);
    setTxt('v1406EvasionInspBadge', t.evasionInspBadge);
    setTxt('v1406EvasionInspDesc', t.evasionInspDesc);
    setTxt('v1406EvasionAccLbl', t.evasionAccLbl);
    setTxt('v1406EvasionEvaLbl', t.evasionEvaLbl);

    groupCards.armour?.setHeader(t.main, '');
    groupCards.caps?.setHeader(t.second, t.capDistinction);
    groupCards.supp?.setHeader(t.suppGroup, t.suppDesc);
    groupCards.crits?.setHeader(t.more, '');
    groupCards.fort?.setHeader(t.fortElusiveGroup, t.fortElusiveDesc);
    groupCards.recovery?.setHeader(t.recoveryMonstersGroup, t.recoveryMonstersDesc, t.serverWide);

    ui?.allSumUi?.localize(t.allValues);
    if (!ui?.allSumUi) setTxt('v1406AllSumTitle', t.allValues);
    setTxt('v1406CatAll', t.catAll);
    setTxt('v1406CatPrimary', t.catPrimary);
    setTxt('v1406CatSupp', t.catSupp);
    setTxt('v1406CatCrits', t.catCrits);
    setTxt('v1406CatFort', t.catFort);
    setTxt('v1406CatRecovery', t.catRecovery);
    setTxt('v1406ChangedOnlyLbl', t.changedOnly);
    setTxt('v1406ThName', t.thName);
    setTxt('v1406ThCat', t.thCategory);
    setTxt('v1406ThVal', t.thValue);
    setTxt('v1406ThAct', t.thAction);

    for (const r of ROWS) {
      if (r.mode === 'Cap') {
        const blk = capBlocks.get(r.id);
        if (!blk) continue;
        blk.titleEl.textContent = t[r.i18n];
        blk.basePill.textContent = `${BSUI.dict().basePrefix} 75% / 100%`;
        for (const p of blk.parts) {
          const pl = t[p.lblKey];
          p.lblEl.textContent = pl;
          p.num.setAttribute('aria-label', `${t[r.i18n]} · ${pl}`);
          if (p.phKey) p.num.placeholder = t[p.phKey];
          p.resetBtn.setAttribute('aria-label', t.resetFieldAria(`${t[r.i18n]} · ${pl}`));
        }
      } else {
        const rowUi = paramRows.get('v:' + r.id);
        if (rowUi) rowUi.localize({ label: t[r.i18n], rangeText: `${r.min}–${r.max}%` });
      }
    }

    const critRow = paramRows.get('sys:' + SYS_CRIT_KEY);
    if (critRow) {
      critRow.localize({
        label: t.monsterCritTitle,
        baseText: `${BSUI.dict().basePrefix} 5%`,
        hint: t.monsterCritHint,
      });
    }

    const reg = byId('v1406Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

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
    syncNav();
    return true;
  }

  async function save(opts = {}) {
    if (saving || typeof BS14 === 'undefined' || typeof BS14.saveSection !== 'function') return false;
    const v = validateFlat(draftFlat, true);
    if (!v.ok) {
      syncInputsFromDraft();
      emitToast(Object.values(v.errors)[0] || gt().errSave, 'warn');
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
      syncInputsFromDraft(false);

      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, accepted);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      if (!opts.silentToast) emitToast(gt().toastSaved, 'ok');
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
      syncNav();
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
    setControlsLocked(true);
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
      syncInputsFromDraft(false);
      if (typeof studioNav !== 'undefined') {
        if (typeof studioNav.patchBaseline === 'function') studioNav.patchBaseline(VIEW_KEY, patch);
        if (typeof studioNav.syncUnsavedBar === 'function') studioNav.syncUnsavedBar();
      }
      return true;
    } finally {
      saving = false;
      setControlsLocked(false);
      syncNav();
    }
  }

  function discard() {
    draftFlat = { ...savedFlat };
    fieldErrors = {};
    selectedPreset = 'default';
    if (ui && ui.hdr.presetSel) ui.hdr.presetSel.value = 'default';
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
    BSUI.consumeFocusField(root);
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
  }

  function leave(_root) {
    active = false;
    activeSignal = undefined;
    ui?.hdr?.closePresets?.();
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
