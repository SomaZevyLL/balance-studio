// Balance Studio V14-11 Skills and summons (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM API only, uses BS14.getSection / BS14.saveSection via apiRequest(), never resets studioSignal.
const V14_SKILLS_I18N = {
  ru: {
    btn: 'Навыки и призыв',
    title: 'Навыки и призыв',
    main: 'Души Ваал',
    second: 'Резервирование',
    more: 'Пределы призыва',
    on: 'Включить',
    preset: 'Набор',
    presetDefault: 'Исходный',
    presetSavings: 'Экономия',
    preview: 'Примерить',
    allValues: 'Все значения',
    search: 'Поиск',
    changedOnly: 'Только изменённые',
    category: 'Категория',
    catAll: 'Все категории',
    catVaal: 'Души Ваал',
    catReservation: 'Мана и резервирование',
    catLimits: 'Пределы призыва',
    catMechanics: 'Умения и механики',
    catAuras: 'Ауры · исходящий урон',
    prev: 'Назад',
    next: 'Далее',
    retry: 'Повторить',
    noResults: 'Ничего не найдено',
    baseNote: '100% = исходное',
    inheritPh: '100%',
    atMost: 'Не больше',
    atMostPh: 'Без потолка',
    bonusPh: '0',
    perEnemyBadge: 'На одном враге',
    outgoingOnlyNote: 'Масштабируется только исходящий урон по врагам; собственный урон игроку остаётся неизменным.',
    cooldownRateNote: 'Скорость восстановления умений задаётся темпом (множителем), отдельно от индивидуальных настроек камней и длительности.',
    statusOff: 'Выключено',
    statusOn: 'Активно',
    statusIdle: 'Включено без правок',
    combatNote: 'Души Ваал рассчитываются последовательно от новой цены к вместимости; прибавки семейств призыва действуют только на игрока.',
    capsSubhead: 'Потолки призыва · Не больше',
    bonusesSubhead: 'Прибавки семейств призыва (+0…3)',
    mechanicsSubhead: 'Перезарядка · область · снаряды · цепочки',
    aurasGroupTitle: 'Ауры · только исходящий урон',
    thName: 'Название',
    thCategory: 'Категория',
    thValue: 'Значение',
    thAction: 'Сброс',
    resultsRegion: 'Все параметры навыков и призыва',
    resetFieldAria: lbl => `Вернуть исходное значение: ${lbl}`,
    loading: 'Загрузка параметров навыков и призыва…',
    errLoad: 'Не удалось загрузить параметры навыков и призыва.',
    errSave: 'Не удалось сохранить параметры навыков и призыва.',
    errConflict: 'Настройки изменились в другой вкладке или конфликтуют с внешним слоем. Обновите раздел и повторите.',
    errInt: (min, max) => `Введите целое число от ${min} до ${max} или оставьте пустым.`,
    toastSaved: 'Настройки навыков и призыва сохранены.',
    previewTitle: 'Пример расчёта до и после',
    prevVaalLine: (cPct, req, midCap, capPct, finalCap) => `Души Ваал (база 20, 2 применения): после цены ${cPct}% → ${req} / ${midCap} · после вместимости ${capPct}% → ${req} / ${finalCap}`,
    prevManaOk: (cost, unres, resv) => `Мана и резервирование: стоимость ${cost} при свободном запасе ${unres} (резерв ${resv} из 1000)`,
    prevManaShort: (cost, unres, resv) => `Внимание: стоимость маны ${cost} превышает доступный запас ${unres} (резерв ${resv} из 1000)!`,
    prevCdLine: (pct, rate, sec) => `Перезарядка (${pct}%): темп 1.0× → ${rate}× · итог 2.0 с → ${sec} с`,
    prevMechLine: (radPct, radOut, projPct, chPlus, chOne) => `Механики: радиус (${radPct}%) 0% → ${radOut}% · снаряды ${projPct}% · цепочки (+${chPlus}) 0 → 0, 1 → ${chOne}`,
    prevAurasLine: (rfPct, doPct) => `Исходящий урон аур: RF ${rfPct}% · Клятва смерти ${doPct}% (урон себе 100%)`,
    r_vaalCost: 'Цена в душах',
    r_vaalCap: 'Вместимость душ',
    r_vaalRate: 'Душ в секунду',
    r_manaCost: 'Итоговая стоимость',
    r_reserved: 'Зарезервировано',
    r_golems: 'Големы',
    r_totems: 'Тотемы',
    r_cooldown: 'Скорость восстановления умений',
    r_radius: 'Радиус области',
    r_projSpeed: 'Скорость снаряда',
    r_chains: 'Дополнительные цепочки',
    r_rf: 'RF · только исходящий урон',
    r_deathAura: 'Клятва смерти · только исходящий урон',
    b_zombies: 'Зомби',
    b_skeletons: 'Скелеты',
    b_spectres: 'Призраки',
    b_traps: 'Ловушки',
    b_mines: 'Мины',
    b_brands: 'Клейма',
  },
  en: {
    btn: 'Skills and summons',
    title: 'Skills and summons',
    main: 'Vaal souls',
    second: 'Reservation',
    more: 'Summon limits',
    on: 'Enable',
    preset: 'Preset',
    presetDefault: 'Default',
    presetSavings: 'Savings',
    preview: 'Preview',
    allValues: 'All values',
    search: 'Search',
    changedOnly: 'Changed only',
    category: 'Category',
    catAll: 'All categories',
    catVaal: 'Vaal souls',
    catReservation: 'Mana & reservation',
    catLimits: 'Summon limits',
    catMechanics: 'Skills & mechanics',
    catAuras: 'Auras · outgoing damage',
    prev: 'Previous',
    next: 'Next',
    retry: 'Retry',
    noResults: 'No results',
    baseNote: '100% = original',
    inheritPh: '100%',
    atMost: 'At most',
    atMostPh: 'No cap',
    bonusPh: '0',
    perEnemyBadge: 'Per enemy',
    outgoingOnlyNote: 'Scales outgoing damage against enemies only; self-damage to the player remains unchanged.',
    cooldownRateNote: 'Cooldown recovery rate scales the recovery speed multiplier separately from per-gem overrides and duration.',
    statusOff: 'Disabled',
    statusOn: 'Active',
    statusIdle: 'Enabled with no edits',
    combatNote: 'Vaal souls evaluate required cost before capacity; summon family bonuses apply strictly to players.',
    capsSubhead: 'Summon ceilings · At most',
    bonusesSubhead: 'Summon family bonuses (+0…3)',
    mechanicsSubhead: 'Cooldown · area · projectiles · chains',
    aurasGroupTitle: 'Auras · outgoing damage only',
    thName: 'Name',
    thCategory: 'Category',
    thValue: 'Value',
    thAction: 'Reset',
    resultsRegion: 'All skill and summon parameters',
    resetFieldAria: lbl => `Reset to default: ${lbl}`,
    loading: 'Loading skill and summon settings…',
    errLoad: 'Could not load skill and summon settings.',
    errSave: 'Could not save skill and summon settings.',
    errConflict: 'Settings changed elsewhere or conflict with an external layer. Refresh and retry.',
    errInt: (min, max) => `Enter a whole number from ${min} to ${max}, or leave blank.`,
    toastSaved: 'Skill and summon settings saved.',
    previewTitle: 'Before and after preview',
    prevVaalLine: (cPct, req, midCap, capPct, finalCap) => `Vaal souls (base 20, 2 uses): after cost ${cPct}% → ${req} / ${midCap} · after capacity ${capPct}% → ${req} / ${finalCap}`,
    prevManaOk: (cost, unres, resv) => `Mana and reservation: cost ${cost} with ${unres} unreserved mana (${resv} reserved of 1000)`,
    prevManaShort: (cost, unres, resv) => `Warning: mana cost ${cost} exceeds available unreserved pool ${unres} (${resv} reserved of 1000)!`,
    prevCdLine: (pct, rate, sec) => `Cooldown (${pct}%): rate 1.0× → ${rate}× · effective 2.0 s → ${sec} s`,
    prevMechLine: (radPct, radOut, projPct, chPlus, chOne) => `Mechanics: radius (${radPct}%) 0% → ${radOut}% · projectile speed ${projPct}% · chains (+${chPlus}) 0 → 0, 1 → ${chOne}`,
    prevAurasLine: (rfPct, doPct) => `Outgoing aura damage: RF ${rfPct}% · Death’s Oath ${doPct}% (self-damage 100%)`,
    r_vaalCost: 'Soul cost',
    r_vaalCap: 'Soul capacity',
    r_vaalRate: 'Souls per second',
    r_manaCost: 'Final mana cost',
    r_reserved: 'Reserved total',
    r_golems: 'Golems',
    r_totems: 'Totems',
    r_cooldown: 'Cooldown recovery rate',
    r_radius: 'Area radius',
    r_projSpeed: 'Projectile speed',
    r_chains: 'Additional chains',
    r_rf: 'RF · outgoing damage only',
    r_deathAura: 'Death’s Oath · outgoing damage only',
    b_zombies: 'Zombies',
    b_skeletons: 'Skeletons',
    b_spectres: 'Spectres',
    b_traps: 'Traps',
    b_mines: 'Mines',
    b_brands: 'Brands',
  }
};

const v14Skills = (() => {
  const VIEW_KEY = 'v1411';
  const SLUG = 'skills';
  const PAGE_SIZE = 12;

  const ROWS = [
    { id: 'vaal_soul_cost_required', i18n: 'r_vaalCost', group: 'vaal', mode: 'Cost', min: 10, max: 200, base: 100 },
    { id: 'vaal_soul_capacity', i18n: 'r_vaalCap', group: 'vaal', mode: 'Capacity', min: 50, max: 150, base: 100 },
    { id: 'wave13_vaal_souls_per_sec', i18n: 'r_vaalRate', group: 'vaal', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'mana_cost_final_multiplied', i18n: 'r_manaCost', group: 'reservation', mode: 'Cost', min: 10, max: 200, base: 100 },
    { id: 'reservation_required_total', i18n: 'r_reserved', group: 'reservation', mode: 'I1', min: 50, max: 150, base: 100 },
    { id: 'golem_limit', i18n: 'r_golems', group: 'limits', mode: 'L', min: 1, max: 20, base: null },
    { id: 'totem_shared_limit', i18n: 'r_totems', group: 'limits', mode: 'L', min: 1, max: 20, base: null },
    { id: 'cooldown_recovery_rate', i18n: 'r_cooldown', group: 'mechanics', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'skill_area_radius_percent', i18n: 'r_radius', group: 'mechanics', mode: 'Radius', min: 50, max: 150, base: 100 },
    { id: 'projectile_speed_scaled', i18n: 'r_projSpeed', group: 'mechanics', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'skill_chain_count_final', i18n: 'r_chains', group: 'mechanics', mode: 'Plus', min: 0, max: 3, base: 0 },
    { id: 'righteous_fire_burn_dps', i18n: 'r_rf', group: 'auras', mode: 'P', min: 50, max: 150, base: 100 },
    { id: 'death_aura_scaled_dps', i18n: 'r_deathAura', group: 'auras', mode: 'P', min: 50, max: 150, base: 100 },
  ];

  const BONUSES = [
    { key: 'zombies', i18n: 'b_zombies', perEnemy: false },
    { key: 'skeletons', i18n: 'b_skeletons', perEnemy: false },
    { key: 'spectres', i18n: 'b_spectres', perEnemy: false },
    { key: 'traps', i18n: 'b_traps', perEnemy: false },
    { key: 'mines', i18n: 'b_mines', perEnemy: false },
    { key: 'brands', i18n: 'b_brands', perEnemy: true },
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
  let previewOpen = false;
  let searchQuery = '';
  let categoryFilter = 'all';
  let changedOnly = false;
  let tablePage = 1;
  let lastMeta = null;

  function makeDefaultFlat() {
    const f = { enabled: false };
    for (const r of ROWS) f['v:' + r.id] = '';
    for (const b of BONUSES) f['b:' + b.key] = '';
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

  function st() {
    return V14_SKILLS_I18N[curLang()] || V14_SKILLS_I18N.ru;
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

  function roundAway(x) {
    return x < 0 ? -Math.floor(-x + 0.5) : Math.floor(x + 0.5);
  }

  function configToFlat(cfg) {
    const out = makeDefaultFlat();
    const c = cfg && typeof cfg === 'object' ? cfg : {};
    out.enabled = Boolean(c.enabled);
    const vals = c.values && typeof c.values === 'object' ? c.values : {};
    for (const r of ROWS) {
      const v = vals[r.id];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (!Number.isInteger(n)) continue;
      if (r.mode === 'L') {
        if (n >= 1 && n <= 20) out['v:' + r.id] = String(n);
      } else if (r.mode === 'Plus') {
        if (n >= 1 && n <= 3) out['v:' + r.id] = String(n);
      } else if (n !== 100) {
        out['v:' + r.id] = String(n);
      }
    }
    const bonus = c.bonus && typeof c.bonus === 'object' ? c.bonus : {};
    for (const b of BONUSES) {
      const v = bonus[b.key];
      if (v === undefined || v === null) continue;
      const n = Number(v);
      if (Number.isInteger(n) && n >= 1 && n <= 3) out['b:' + b.key] = String(n);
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
    const t = st();
    const errs = {};
    const values = {};
    const bonus = {};

    for (const r of ROWS) {
      const k = 'v:' + r.id;
      const parsed = parseOptionalInt(flat[k], r.min, r.max);
      if (!parsed.ok) {
        errs[k] = t.errInt(r.min, r.max);
      } else if (parsed.value !== null) {
        if (r.mode === 'L') values[r.id] = parsed.value;
        else if (r.mode === 'Plus') { if (parsed.value > 0) values[r.id] = parsed.value; }
        else if (parsed.value !== 100) values[r.id] = parsed.value;
      }
    }

    for (const b of BONUSES) {
      const k = 'b:' + b.key;
      const parsed = parseOptionalInt(flat[k], 0, 3);
      if (!parsed.ok) errs[k] = t.errInt(0, 3);
      else if (parsed.value !== null && parsed.value > 0) bonus[b.key] = parsed.value;
    }

    if (commitErrors) fieldErrors = errs;
    return {
      ok: Object.keys(errs).length === 0,
      errors: errs,
      payload: {
        enabled: Boolean(flat.enabled),
        values,
        bonus,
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
    const onEl = byId('v1411On');
    const preEl = byId('v1411Preset');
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
    const onEl = byId('v1411On');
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
          if (Number.isFinite(n) && n >= Number(c.rng.min) && n <= Number(c.rng.max)) c.rng.value = String(n);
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
    updatePreview();
    renderAllTable();
  }

  function updateStatus() {
    const t = st();
    const p = validateFlat(draftFlat, false).payload;
    const hasEdits = Object.keys(p.values).length > 0 || Object.keys(p.bonus).length > 0;
    const isAct = Boolean(draftFlat.enabled) && hasEdits;

    const statusBadge = byId('v1411Status');
    if (statusBadge) {
      statusBadge.textContent = !draftFlat.enabled ? t.statusOff : (isAct ? t.statusOn : t.statusIdle);
      statusBadge.className = 'badge' + (isAct ? ' ok' : '');
    }

    const errBox = byId('v1411LoadErr');
    if (errBox) errBox.hidden = !loadFailed;
  }

  function updatePreview() {
    const box = byId('v1411PreviewBox');
    if (!box) return;
    box.hidden = !previewOpen;
    if (!previewOpen) return;

    const t = st();
    const v = validateFlat(draftFlat, false).payload.values;
    const r2 = x => Math.round(x * 100) / 100;

    // Vaal souls sequential example: base cost 20, stored_uses = 2
    const vCostPct = v.vaal_soul_cost_required ?? 100;
    const vCapPct = v.vaal_soul_capacity ?? 100;
    const req = vCostPct === 100 ? 20 : Math.max(1, roundAway(20 * vCostPct / 100));
    const midCap = req * 2;
    const finalCap = vCapPct === 100 ? midCap : Math.max(req, Math.max(1, roundAway(midCap * vCapPct / 100)));

    // Mana cost vs unreserved mana (1000 max mana, 700 base reservation, 80 base skill mana cost)
    const manaPct = v.mana_cost_final_multiplied ?? 100;
    const resvPct = v.reservation_required_total ?? 100;
    const effManaCost = r2(80 * manaPct / 100);
    const effReserved = resvPct === 100 ? 700 : Math.max(1, roundAway(700 * resvPct / 100));
    const unreserved = Math.max(0, 1000 - effReserved);
    const manaShort = effManaCost > unreserved;

    // Cooldown recovery rate (base 1.0x, 2.0 s cooldown)
    const cdPct = v.cooldown_recovery_rate ?? 100;
    const cdRate = r2(1.0 * cdPct / 100);
    const cdSec = cdRate > 0 ? r2(2.0 / cdRate) : 0;

    // Radius, projectiles, chains, outgoing auras
    const radPct = v.skill_area_radius_percent ?? 100;
    const radOut = Math.max(-100, roundAway(100 * radPct / 100) - 100);
    const projPct = v.projectile_speed_scaled ?? 100;
    const chPlus = v.skill_chain_count_final ?? 0;
    const rfPct = v.righteous_fire_burn_dps ?? 100;
    const doPct = v.death_aura_scaled_dps ?? 100;

    const setLine = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setLine('v1411PrevVaal', t.prevVaalLine(vCostPct, req, midCap, vCapPct, finalCap));
    const manaEl = byId('v1411PrevMana');
    if (manaEl) {
      manaEl.textContent = manaShort
        ? t.prevManaShort(effManaCost, unreserved, effReserved)
        : t.prevManaOk(effManaCost, unreserved, effReserved);
      manaEl.className = manaShort ? 'warn-banner' : '';
    }
    setLine('v1411PrevCd', t.prevCdLine(cdPct, cdRate, cdSec));
    setLine('v1411PrevMech', t.prevMechLine(radPct, radOut, projPct, chPlus, 1 + chPlus));
    setLine('v1411PrevAuras', t.prevAurasLine(rfPct, doPct));
  }

  function categoryLabel(group) {
    const t = st();
    if (group === 'vaal') return t.catVaal;
    if (group === 'reservation') return t.catReservation;
    if (group === 'limits') return t.catLimits;
    if (group === 'mechanics') return t.catMechanics;
    if (group === 'auras') return t.catAuras;
    return t.catAll;
  }

  function renderAllTable() {
    const tbody = byId('v1411Rows');
    const pagerOut = byId('v1411PageOut');
    const prevBtn = byId('v1411PrevBtn');
    const nextBtn = byId('v1411NextBtn');
    if (!tbody) return;

    const t = st();
    const q = searchQuery.trim().toLowerCase();
    const entries = [
      ...ROWS.map(r => {
        const key = 'v:' + r.id;
        const raw = draftFlat[key]?.trim() || '';
        let valText;
        if (r.mode === 'L') valText = raw === '' ? t.atMostPh : `${t.atMost} ${raw}`;
        else if (r.mode === 'Plus') valText = raw === '' ? '0' : `+${raw}`;
        else valText = raw === '' ? '100%' : raw + '%';
        return {
          group: r.group,
          ru: V14_SKILLS_I18N.ru[r.i18n],
          en: V14_SKILLS_I18N.en[r.i18n],
          label: t[r.i18n],
          valText,
          changed: raw !== '',
          reset: () => {
            draftFlat[key] = '';
            delete fieldErrors[key];
            syncInputsFromDraft();
            syncNav();
          },
        };
      }),
      ...BONUSES.map(b => {
        const key = 'b:' + b.key;
        const raw = draftFlat[key]?.trim() || '';
        const lbl = b.perEnemy ? `${t[b.i18n]} (${t.perEnemyBadge})` : t[b.i18n];
        return {
          group: 'limits',
          ru: V14_SKILLS_I18N.ru[b.i18n],
          en: V14_SKILLS_I18N.en[b.i18n],
          label: lbl,
          valText: raw === '' ? '0' : `+${raw}`,
          changed: raw !== '',
          reset: () => {
            draftFlat[key] = '';
            delete fieldErrors[key];
            syncInputsFromDraft();
            syncNav();
          },
        };
      }),
    ];

    const filtered = entries.filter(e => {
      if (categoryFilter !== 'all' && e.group !== categoryFilter) return false;
      if (changedOnly && !e.changed) return false;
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
        tdVal.textContent = e.valText;
        const tdAct = document.createElement('td');
        const span = document.createElement('span');
        const rst = document.createElement('button');
        rst.type = 'button';
        rst.className = 'btn-sm';
        rst.textContent = '↺';
        rst.hidden = !e.changed;
        rst.disabled = saving;
        rst.setAttribute('aria-label', t.resetFieldAria(e.label));
        rst.onclick = e.reset;
        span.append(rst);
        tdAct.append(span);
        tr.append(tdName, tdCat, tdVal, tdAct);
        tbody.append(tr);
      }
    }

    if (pagerOut) pagerOut.textContent = `${tablePage} / ${totalPages}`;
    if (prevBtn) prevBtn.disabled = tablePage <= 1;
    if (nextBtn) nextBtn.disabled = tablePage >= totalPages;
  }

  function makeRowControl(spec) {
    const flatKey = 'v:' + spec.id;
    const inputId = 'v1411_f_' + spec.i18n;
    const rangeId = inputId + '_rng';
    const errId = inputId + '_err';
    const isL = spec.mode === 'L';
    const isPlus = spec.mode === 'Plus';
    const defaultSlider = isPlus ? 0 : 100;

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.id = inputId + '_lbl';
    const rangeMeta = document.createElement('small');
    rangeMeta.className = 'muted';
    rangeMeta.id = inputId + '_meta';
    rangeMeta.textContent = isL ? `${spec.min}–${spec.max}` : isPlus ? '+0–3' : `${spec.min}–${spec.max}%`;
    head.append(nameEl, rangeMeta);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    let rng = null;
    if (!isL) {
      rng = document.createElement('input');
      rng.id = rangeId;
      rng.type = 'range';
      rng.min = String(spec.min);
      rng.max = String(spec.max);
      rng.step = '1';
      rng.value = String(defaultSlider);
    }

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = String(spec.min);
    num.max = String(spec.max);
    num.step = '1';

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

    const neutralStr = isL ? '' : isPlus ? '0' : '100';
    const onEdit = valStr => {
      const trimmed = String(valStr ?? '').trim();
      draftFlat[flatKey] = (neutralStr !== '' && trimmed === neutralStr) ? '' : String(valStr ?? '');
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
      if (rng) {
        const n = Number(trimmed);
        if (trimmed === '') rng.value = String(defaultSlider);
        else if (Number.isInteger(n) && n >= spec.min && n <= spec.max) rng.value = String(n);
      }
      updateStatus();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    if (rng) {
      rng.oninput = () => {
        num.value = (neutralStr !== '' && rng.value === neutralStr) ? '' : rng.value;
        onEdit(num.value);
      };
    }
    num.oninput = () => onEdit(num.value);
    resetBtn.onclick = () => {
      num.value = '';
      if (rng) rng.value = String(defaultSlider);
      onEdit('');
    };

    ctrlMap.set(flatKey, { num, rng, resetBtn, errEl, errId, lblEl: nameEl, metaEl: rangeMeta, spec, defaultSlider, kind: 'row' });
    if (rng) controls.append(rng, num, resetSpan);
    else controls.append(num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function makeBonusControl(bonusSpec) {
    const flatKey = 'b:' + bonusSpec.key;
    const inputId = 'v1411_b_' + bonusSpec.key;
    const errId = inputId + '_err';

    const wrap = document.createElement('label');
    wrap.setAttribute('for', inputId);

    const head = document.createElement('div');
    head.className = 'v14-tools';
    head.style.justifyContent = 'space-between';
    const nameEl = document.createElement('span');
    nameEl.id = inputId + '_lbl';
    const badgeEl = document.createElement('small');
    badgeEl.className = bonusSpec.perEnemy ? 'badge' : 'muted';
    badgeEl.id = inputId + '_meta';
    badgeEl.textContent = '+0…3';
    head.append(nameEl, badgeEl);

    const controls = document.createElement('div');
    controls.className = 'v14-tools';

    const num = document.createElement('input');
    num.id = inputId;
    num.type = 'number';
    num.min = '0';
    num.max = '3';
    num.step = '1';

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
      draftFlat[flatKey] = trimmed === '0' ? '' : String(valStr ?? '');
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
      updateStatus();
      updatePreview();
      renderAllTable();
      syncNav();
    };

    num.oninput = () => onEdit(num.value);
    resetBtn.onclick = () => { num.value = ''; onEdit(''); };

    ctrlMap.set(flatKey, { num, rng: null, resetBtn, errEl, errId, lblEl: nameEl, metaEl: badgeEl, bonusSpec, kind: 'bonus' });
    controls.append(num, resetSpan);
    wrap.append(head, controls, errEl);
    return wrap;
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    ctrlMap.clear();

    let titleEl = byId('v1411Title');
    if (!titleEl) {
      titleEl = document.createElement('h2');
      titleEl.id = 'v1411Title';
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
    baseBadge.id = 'v1411BaseBadge';
    baseBadge.className = 'badge';
    const statusBadge = document.createElement('span');
    statusBadge.id = 'v1411Status';
    statusBadge.className = 'badge';
    titleGroup.append(titleEl, baseBadge, statusBadge);
    hdrBar.append(titleGroup);

    const topTools = document.createElement('div');
    topTools.className = 'v14-tools';
    topTools.style.marginBottom = '10px';

    const onLbl = document.createElement('label');
    onLbl.className = 'v14-tools';
    const onInput = document.createElement('input');
    onInput.id = 'v1411On';
    onInput.type = 'checkbox';
    onInput.className = 'bs-toggle';
    const onSpan = document.createElement('span');
    onSpan.id = 'v1411OnLbl';
    onLbl.append(onInput, onSpan);

    const presetWrap = document.createElement('label');
    presetWrap.className = 'v14-tools';
    const presetLbl = document.createElement('span');
    presetLbl.id = 'v1411PresetLbl';
    const presetSel = document.createElement('select');
    presetSel.id = 'v1411Preset';
    for (const [val, oid] of [['default', 'v1411PreDef'], ['savings', 'v1411PreSav']]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = oid;
      presetSel.append(opt);
    }
    presetWrap.append(presetLbl, presetSel);

    const previewBtn = document.createElement('button');
    previewBtn.id = 'v1411PreviewBtn';
    previewBtn.type = 'button';
    previewBtn.className = 'btn-sm';
    topTools.append(onLbl, presetWrap, previewBtn);

    const combatNote = document.createElement('p');
    combatNote.id = 'v1411CombatNote';
    combatNote.className = 'muted';
    combatNote.style.margin = '0 0 10px';

    const errBox = document.createElement('div');
    errBox.id = 'v1411LoadErr';
    errBox.className = 'warn-banner';
    errBox.setAttribute('role', 'alert');
    errBox.hidden = true;
    errBox.style.marginBottom = '10px';
    const errRow = document.createElement('div');
    errRow.className = 'v14-tools';
    errRow.style.justifyContent = 'space-between';
    const errTxt = document.createElement('span');
    errTxt.id = 'v1411LoadErrText';
    const retryBtn = document.createElement('button');
    retryBtn.id = 'v1411Retry';
    retryBtn.type = 'button';
    retryBtn.className = 'btn-sm';
    errRow.append(errTxt, retryBtn);
    errBox.append(errRow);

    const previewBox = document.createElement('div');
    previewBox.id = 'v1411PreviewBox';
    previewBox.className = 'v14-card';
    previewBox.hidden = true;
    previewBox.style.marginBottom = '10px';
    const prevTitle = document.createElement('strong');
    prevTitle.id = 'v1411PreviewTitle';
    previewBox.append(prevTitle);
    for (const pid of ['v1411PrevVaal', 'v1411PrevMana', 'v1411PrevCd', 'v1411PrevMech', 'v1411PrevAuras']) {
      const line = document.createElement('div');
      line.id = pid;
      previewBox.append(line);
    }

    // Vaal souls (#v1411Main)
    const mainHead = document.createElement('h3');
    mainHead.id = 'v1411Main';
    const vaalGrid = document.createElement('div');
    vaalGrid.className = 'v14-row';
    vaalGrid.style.marginBottom = '12px';
    vaalGrid.append(makeRowControl(ROWS[0]), makeRowControl(ROWS[1]), makeRowControl(ROWS[2]));

    // Reservation & mana (#v1411Second)
    const secondHead = document.createElement('h3');
    secondHead.id = 'v1411Second';
    const resvGrid = document.createElement('div');
    resvGrid.className = 'v14-row';
    resvGrid.style.marginBottom = '12px';
    resvGrid.append(makeRowControl(ROWS[3]), makeRowControl(ROWS[4]));

    // Details 1: Summon limits, bonuses, cooldown, area, projectiles, chains (#v1411More)
    const limDet = document.createElement('details');
    limDet.id = 'v1411LimitsDet';
    limDet.style.marginBottom = '8px';
    const limSum = document.createElement('summary');
    limSum.id = 'v1411More';
    limSum.style.cursor = 'pointer';

    const capsSub = document.createElement('h4');
    capsSub.id = 'v1411CapsSub';
    capsSub.style.margin = '10px 0 6px';
    const capsGrid = document.createElement('div');
    capsGrid.className = 'v14-row';
    capsGrid.append(makeRowControl(ROWS[5]), makeRowControl(ROWS[6]));

    const bonusSub = document.createElement('h4');
    bonusSub.id = 'v1411BonusesSub';
    bonusSub.style.margin = '12px 0 6px';
    const bonusGrid = document.createElement('div');
    bonusGrid.className = 'v14-row';
    for (const b of BONUSES) bonusGrid.append(makeBonusControl(b));

    const mechSub = document.createElement('h4');
    mechSub.id = 'v1411MechSub';
    mechSub.style.margin = '12px 0 6px';
    const cdNote = document.createElement('p');
    cdNote.id = 'v1411CdNote';
    cdNote.className = 'muted';
    cdNote.style.margin = '0 0 8px';
    const mechGrid = document.createElement('div');
    mechGrid.className = 'v14-row';
    mechGrid.append(makeRowControl(ROWS[7]), makeRowControl(ROWS[8]), makeRowControl(ROWS[9]), makeRowControl(ROWS[10]));

    limDet.append(limSum, capsSub, capsGrid, bonusSub, bonusGrid, mechSub, cdNote, mechGrid);

    // Details 2: Auras — outgoing damage only
    const auraDet = document.createElement('details');
    auraDet.id = 'v1411AurasDet';
    auraDet.style.marginBottom = '8px';
    const auraSum = document.createElement('summary');
    auraSum.id = 'v1411AurasSum';
    auraSum.style.cursor = 'pointer';
    const auraNote = document.createElement('p');
    auraNote.id = 'v1411OutgoingNote';
    auraNote.className = 'muted';
    auraNote.style.margin = '8px 0';
    const auraGrid = document.createElement('div');
    auraGrid.className = 'v14-row';
    auraGrid.append(makeRowControl(ROWS[11]), makeRowControl(ROWS[12]));
    auraDet.append(auraSum, auraNote, auraGrid);

    // Details 3: All values table
    const allDet = document.createElement('details');
    allDet.id = 'v1411AllDet';
    const allSum = document.createElement('summary');
    allSum.id = 'v1411AllSum';
    allSum.style.cursor = 'pointer';

    const tblTools = document.createElement('div');
    tblTools.className = 'v14-tools';
    tblTools.style.margin = '8px 0';

    const catWrap = document.createElement('label');
    catWrap.className = 'v14-tools';
    const catLbl = document.createElement('span');
    catLbl.id = 'v1411CatLbl';
    const catSel = document.createElement('select');
    catSel.id = 'v1411CatSel';
    for (const [val, oid] of [
      ['all', 'v1411CatAll'],
      ['vaal', 'v1411CatVaal'],
      ['reservation', 'v1411CatResv'],
      ['limits', 'v1411CatLimits'],
      ['mechanics', 'v1411CatMech'],
      ['auras', 'v1411CatAuras'],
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
    searchLbl.id = 'v1411SearchLbl';
    const searchInput = document.createElement('input');
    searchInput.id = 'v1411Query';
    searchInput.type = 'search';
    searchInput.maxLength = 80;
    searchWrap.append(searchLbl, searchInput);

    const chgWrap = document.createElement('label');
    chgWrap.className = 'v14-tools';
    const chgChk = document.createElement('input');
    chgChk.id = 'v1411ChangedOnly';
    chgChk.type = 'checkbox';
    const chgLbl = document.createElement('span');
    chgLbl.id = 'v1411ChangedOnlyLbl';
    chgWrap.append(chgChk, chgLbl);

    tblTools.append(catWrap, searchWrap, chgWrap);

    const region = document.createElement('div');
    region.id = 'v1411Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = document.createElement('table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1411ThName', 'v1411ThCat', 'v1411ThVal', 'v1411ThAct']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);
    const tbody = document.createElement('tbody');
    tbody.id = 'v1411Rows';
    table.append(thead, tbody);
    region.append(table);

    const pager = document.createElement('div');
    pager.className = 'v14-tools';
    pager.style.marginTop = '8px';
    const prevBtn = document.createElement('button');
    prevBtn.id = 'v1411PrevBtn';
    prevBtn.type = 'button';
    prevBtn.className = 'btn-sm';
    prevBtn.disabled = true;
    const pageOut = document.createElement('output');
    pageOut.id = 'v1411PageOut';
    pageOut.setAttribute('aria-live', 'polite');
    pageOut.textContent = '1 / 1';
    const nextBtn = document.createElement('button');
    nextBtn.id = 'v1411NextBtn';
    nextBtn.type = 'button';
    nextBtn.className = 'btn-sm';
    nextBtn.disabled = true;
    pager.append(prevBtn, pageOut, nextBtn);

    allDet.append(allSum, tblTools, region, pager);

    root.replaceChildren(
      hdrBar, topTools, combatNote, errBox, previewBox,
      mainHead, vaalGrid,
      secondHead, resvGrid,
      limDet, auraDet, allDet
    );

    onInput.onchange = () => {
      draftFlat.enabled = Boolean(onInput.checked);
      updateStatus();
      updatePreview();
      syncNav();
    };
    presetSel.onchange = () => applyPreset(presetSel.value);
    previewBtn.onclick = () => { previewOpen = !previewOpen; updatePreview(); };
    retryBtn.onclick = () => load({ keepDraft: isDirty() });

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
    const keepEnabled = Boolean(draftFlat.enabled);
    draftFlat = makeDefaultFlat();
    draftFlat.enabled = keepEnabled;
    if (presetId === 'savings') {
      draftFlat['v:mana_cost_final_multiplied'] = '90';
    } else if (presetId !== 'default') {
      const found = (lastMeta?.presets || []).find(p => p.id === presetId);
      if (found && found.values && typeof found.values === 'object') {
        draftFlat = configToFlat({ enabled: keepEnabled, values: found.values, bonus: {} });
      }
    }
    fieldErrors = {};
    syncInputsFromDraft();
    syncNav();
  }

  function applyLocalization() {
    const t = st();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };
    setTxt('v1411Btn', t.btn);
    setTxt('v1411Title', t.title);
    setTxt('v1411BaseBadge', t.baseNote);
    setTxt('v1411OnLbl', t.on);
    setTxt('v1411PresetLbl', t.preset);
    setTxt('v1411PreDef', t.presetDefault);
    setTxt('v1411PreSav', t.presetSavings);
    setTxt('v1411PreviewBtn', t.preview);
    setTxt('v1411CombatNote', t.combatNote);
    setTxt('v1411LoadErrText', t.errLoad);
    setTxt('v1411Retry', t.retry);
    setTxt('v1411PreviewTitle', t.previewTitle);
    setTxt('v1411Main', t.main);
    setTxt('v1411Second', t.second);
    setTxt('v1411More', t.more);
    setTxt('v1411CapsSub', t.capsSubhead);
    setTxt('v1411BonusesSub', t.bonusesSubhead);
    setTxt('v1411MechSub', t.mechanicsSubhead);
    setTxt('v1411CdNote', t.cooldownRateNote);
    setTxt('v1411AurasSum', t.aurasGroupTitle);
    setTxt('v1411OutgoingNote', t.outgoingOnlyNote);
    setTxt('v1411AllSum', t.allValues);
    setTxt('v1411CatLbl', t.category);
    setTxt('v1411CatAll', t.catAll);
    setTxt('v1411CatVaal', t.catVaal);
    setTxt('v1411CatResv', t.catReservation);
    setTxt('v1411CatLimits', t.catLimits);
    setTxt('v1411CatMech', t.catMechanics);
    setTxt('v1411CatAuras', t.catAuras);
    setTxt('v1411SearchLbl', t.search);
    setTxt('v1411ChangedOnlyLbl', t.changedOnly);
    setTxt('v1411ThName', t.thName);
    setTxt('v1411ThCat', t.thCategory);
    setTxt('v1411ThVal', t.thValue);
    setTxt('v1411ThAct', t.thAction);
    setTxt('v1411PrevBtn', t.prev);
    setTxt('v1411NextBtn', t.next);

    for (const [, c] of ctrlMap.entries()) {
      if (c.kind === 'bonus') {
        const lbl = t[c.bonusSpec.i18n];
        if (c.lblEl) c.lblEl.textContent = lbl;
        if (c.metaEl) c.metaEl.textContent = c.bonusSpec.perEnemy ? `${t.perEnemyBadge} · +0…3` : '+0…3';
        if (c.num) { c.num.setAttribute('aria-label', c.bonusSpec.perEnemy ? `${lbl} · ${t.perEnemyBadge}` : lbl); c.num.placeholder = t.bonusPh; }
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
      } else {
        const lbl = t[c.spec.i18n];
        const isL = c.spec.mode === 'L';
        const isPlus = c.spec.mode === 'Plus';
        if (c.lblEl) c.lblEl.textContent = isL ? `${lbl} · ${t.atMost}` : lbl;
        if (c.metaEl) c.metaEl.textContent = isL ? `${t.atMost} ${c.spec.min}–${c.spec.max}` : isPlus ? '+0–3' : `${c.spec.min}–${c.spec.max}%`;
        if (c.num) {
          c.num.setAttribute('aria-label', isL ? `${lbl} (${t.atMost})` : lbl);
          c.num.placeholder = isL ? t.atMostPh : isPlus ? t.bonusPh : t.inheritPh;
        }
        if (c.rng) c.rng.setAttribute('aria-label', lbl);
        if (c.resetBtn) c.resetBtn.setAttribute('aria-label', t.resetFieldAria(lbl));
      }
    }

    const onEl = byId('v1411On');
    if (onEl) onEl.setAttribute('aria-label', t.on);
    const reg = byId('v1411Region');
    if (reg) reg.setAttribute('aria-label', t.resultsRegion);

    const v = validateFlat(draftFlat, true);
    for (const [k, c] of ctrlMap.entries()) {
      const msg = v.errors[k] || '';
      if (c.errEl) { c.errEl.textContent = msg; c.errEl.hidden = !msg; }
    }
    updateStatus();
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
      emitToast(Object.values(v.errors)[0] || st().errSave, 'warn');
      return false;
    }

    saving = true;
    setControlsLocked(true);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        const msg = (res && (res.status === 409 || res.code === 'conflict'))
          ? st().errConflict
          : (res?.message || st().errSave);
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
      if (!opts.silentToast) emitToast(st().toastSaved, 'ok');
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
      emitToast(Object.values(v.errors)[0] || st().errSave, 'warn');
      return false;
    }
    saving = true;
    setControlsLocked(true, keys);
    try {
      const res = await BS14.saveSection(SLUG, v.payload, { skipRevision: !!opts.skipRevision });
      if (!res || !res.ok || !res.data || res.data.ok !== true) {
        emitToast(res?.status === 409 ? st().errConflict : (res?.message || st().errSave), 'err');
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
    const preSel = byId('v1411Preset');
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
      tab: 'gems',
      key: SLUG,
      readOnly: false,
      title: {
        ru: V14_SKILLS_I18N.ru.title,
        en: V14_SKILLS_I18N.en.title,
      },
      aliases: 'ваал ловушки мины клейма тотемы зомби големы mana brand mines trap minion totem перезарядка область цепочки снаряды cooldown area chains projectile rf death',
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

if (typeof window !== 'undefined') window.v14Skills = v14Skills;
