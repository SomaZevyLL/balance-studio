// Balance Studio V14-05 Formula Catalog (7075 Admin only; never loaded on 7076).
// Classic script, pure DOM nodes only, uses BSUI + BS14.getSection via apiRequest().
const V14_FORMULAS_I18N = {
  ru: {
    btn: 'Каталог формул',
    title: 'Каталог формул',
    desc: 'Реестр формул сервера: 136 параметров редактируются в своих разделах, 33 доступны как расчётные калькуляторы, остальные 418 — в диагностике ядра.',
    main: 'Категория',
    second: 'Режим',
    more: 'Источники и обозначения',
    rule: 'Состояние',
    search: 'Поиск',
    searchPlaceholder: 'Название, категория, номер или технический ключ…',
    refresh: 'Обновить',
    retry: 'Повторить',
    previous: 'Назад',
    next: 'Далее',
    tabEditable: 'Настраиваемые',
    tabCalc: 'Калькуляторы и расчёты',
    tabDiagnostic: 'Диагностика ядра',
    groupAll: 'Все категории',
    groupCombat: 'Бой и защита',
    groupLeague: 'Лиговые механики',
    groupOther: 'Прочие расчёты',
    chipCombat: 'Бой',
    chipAll: 'Все',
    chipLeague: 'Лиги',
    chipOther: 'Прочее',
    sourceCode: 'База игры',
    sourceTable: 'Таблица',
    sourceStudio: 'Студия',
    sourceExternal: 'Внешний мод',
    tierPilot: 'Пилот',
    tierReserve: 'Резерв',
    tierHidden: 'Ядро',
    legendCode: 'База игры — используется стандартный расчёт без переопределений.',
    legendTable: 'Таблица — активно правило из серверной таблицы данных.',
    legendStudio: 'Студия — активно правило из редактора Balance Studio.',
    legendExternal: 'Внешний мод — расчёт изменён сторонним слоем.',
    legendAdminNote: 'Диагностика ядра и исходные выражения видны только администратору на порту 7075.',
    diagNotice: 'Режим администратора: внутренние формулы ядра, а также отложенные кандидаты (Пилот и Резерв) доступны только для просмотра и диагностики. Нажмите на строку, чтобы раскрыть исходное выражение и описание.',
    calcBannerTitle: 'Охлаждение и шок от удара по монстру (#88)',
    calcBannerDesc: 'Живой локальный калькулятор эффекта состояния по урону и порогу монстра с учётом отсечения ниже 5%.',
    calcDmgLbl: 'Урон удара',
    calcThrLbl: 'Порог состояний',
    calcModLbl: 'Модификатор эффекта, %',
    calcMinLbl: 'Гарант. минимум, %',
    calcOutOk: (chill, shock, raw) => `Охлаждение: ${chill}% (предел 30%) · Шок: ${shock}% (предел 50%) · расчётное значение ${raw}%`,
    calcOutCutoff: raw => `Эффект не накладывается (0%): расчёт ${raw}% ниже порога отсечения 5%.`,
    calcLinkChill: 'Предел охлаждения (#8)',
    calcLinkShock: 'Предел шока (#15)',
    calcBtnOpen: 'Рассчитать',
    calcBtnHide: 'Свернуть',
    calcResultLbl: 'Результат:',
    thIndex: '№',
    thLabel: 'Формула',
    thGroup: 'Категория',
    thSource: 'Источник',
    thAction: 'Действие',
    stateActive: 'Активно',
    stateOriginal: 'Исходное',
    conflictBadge: 'Конфликт',
    openField: 'Открыть поле',
    openCalc: 'Калькулятор',
    detailsToggle: 'Подробнее',
    noResults: 'Ничего не найдено',
    loading: 'Загрузка каталога…',
    errLoad: 'Не удалось загрузить каталог формул.',
    detailExprLbl: 'Исходное выражение:',
    detailActiveLbl: 'Активное переопределение:',
    detailTakesLbl: 'Аргументы:',
    detailUnitLbl: 'Единица:',
    detailOriginLbl: 'Источник в коде:',
    detailNoteLbl: 'Описание:',
    detailIdLbl: 'Технический ключ:',
    detailNone: '—',
    tableRegion: 'Каталог формул',
    versionLabel: v => `v${v}`,
    // Inline calculator field labels
    cAcc: 'Меткость',
    cEva: 'Уклонение',
    cArmour: 'Броня',
    cPhysHit: 'Физ. удар',
    cBaseVal: 'База',
    cIncPct: 'Увеличение, %',
    cMorePct: 'Больше (more), %',
    cCur: 'Текущее, %',
    cCap: 'Предел, %',
    cPlLvl: 'Уровень игрока',
    cMonLvl: 'Уровень монстра',
    cAllyLvl: 'Уровень напарника',
    cPartySize: 'Участников',
    cCritBase: 'Шанс крита, %',
    cLucky: 'Удача (+1 / 0 / -1)',
    cMaxLife: 'Макс. здоровье',
    cOutHitChance: (h, ev) => `Шанс попадания: ${h}% · шанс уклонения: ${ev}%`,
    cOutArmour: (pdr, taken) => `Снижение физ. урона: ${pdr}% · итоговый урон: ${taken}`,
    cOutClamped: (eff, cap) => `Итоговое значение: ${eff}% (ограничено пределом ${cap}%)`,
    cOutScaled: val => `Итоговое значение: ${val}`,
    cOutCrit: (eff, base) => `Фактический шанс крита: ${eff}% (база ${base}%)`,
    cOutXpPen: (safe, diff, mult) => `Безопасный коридор ±${safe} ур. · превышение ${diff} · множитель опыта ${mult}%`,
    cOutPartyXp: (a, b) => `Доля игрока: ${a}% · доля напарника: ${b}%`,
    cOutStun: ch => `Шанс оглушения: ${ch}% (ниже 20% не срабатывает)`,
    cOutLowLife: thr => `Порог малого здоровья (50%): ${thr} HP`,
  },
  en: {
    btn: 'Formula catalog',
    title: 'Formula catalog',
    desc: 'Server formula registry: 136 parameters are editable in their tabs, 33 work as live calculators/references, and 418 live in core diagnostics.',
    main: 'Category',
    second: 'Mode',
    more: 'Sources and legend',
    rule: 'Status',
    search: 'Search',
    searchPlaceholder: 'Name, category, number or technical key…',
    refresh: 'Refresh',
    retry: 'Retry',
    previous: 'Previous',
    next: 'Next',
    tabEditable: 'Editable',
    tabCalc: 'Calculators & formulas',
    tabDiagnostic: 'Core diagnostics',
    groupAll: 'All categories',
    groupCombat: 'Combat & defences',
    groupLeague: 'League mechanics',
    groupOther: 'Other calculations',
    chipCombat: 'Combat',
    chipAll: 'All',
    chipLeague: 'Leagues',
    chipOther: 'Other',
    sourceCode: 'Game base',
    sourceTable: 'Table',
    sourceStudio: 'Studio',
    sourceExternal: 'External mod',
    tierPilot: 'Pilot',
    tierReserve: 'Reserve',
    tierHidden: 'Core',
    legendCode: 'Game base — standard game calculation with no active override.',
    legendTable: 'Table — active rule from the server data table.',
    legendStudio: 'Studio — active rule managed by Balance Studio.',
    legendExternal: 'External mod — overridden by another layer.',
    legendAdminNote: 'Core diagnostics and raw expressions are visible strictly to admins on port 7075.',
    diagNotice: 'Administrator mode: internal engine formulas plus deferred candidates (Pilot and Reserve) are read-only diagnostics. Click any row to inspect its expression, arguments, and notes.',
    calcBannerTitle: 'Chill and shock effect on monster hit (#88)',
    calcBannerDesc: 'Live local calculator for monster chill/shock magnitude from hit damage and ailment threshold with the 5% minimum cutoff.',
    calcDmgLbl: 'Hit damage',
    calcThrLbl: 'Ailment threshold',
    calcModLbl: 'Effect modifier, %',
    calcMinLbl: 'Minimum base, %',
    calcOutOk: (chill, shock, raw) => `Chill: ${chill}% (cap 30%) · Shock: ${shock}% (cap 50%) · raw value ${raw}%`,
    calcOutCutoff: raw => `No ailment applied (0%): calculated ${raw}% is below the 5% cutoff.`,
    calcLinkChill: 'Chill cap (#8)',
    calcLinkShock: 'Shock cap (#15)',
    calcBtnOpen: 'Calculate',
    calcBtnHide: 'Collapse',
    calcResultLbl: 'Result:',
    thIndex: '#',
    thLabel: 'Formula',
    thGroup: 'Category',
    thSource: 'Source',
    thAction: 'Action',
    stateActive: 'Active',
    stateOriginal: 'Original',
    conflictBadge: 'Conflict',
    openField: 'Open field',
    openCalc: 'Calculator',
    detailsToggle: 'Details',
    noResults: 'No results',
    loading: 'Loading catalog…',
    errLoad: 'Could not load formula catalog.',
    detailExprLbl: 'Base expression:',
    detailActiveLbl: 'Active override:',
    detailTakesLbl: 'Arguments:',
    detailUnitLbl: 'Unit:',
    detailOriginLbl: 'Code origin:',
    detailNoteLbl: 'Description:',
    detailIdLbl: 'Technical key:',
    detailNone: '—',
    tableRegion: 'Formula catalog',
    versionLabel: v => `v${v}`,
    cAcc: 'Accuracy',
    cEva: 'Evasion',
    cArmour: 'Armour',
    cPhysHit: 'Physical hit',
    cBaseVal: 'Base',
    cIncPct: 'Increased, %',
    cMorePct: 'More, %',
    cCur: 'Current, %',
    cCap: 'Cap, %',
    cPlLvl: 'Player level',
    cMonLvl: 'Monster level',
    cAllyLvl: 'Ally level',
    cPartySize: 'Party size',
    cCritBase: 'Crit chance, %',
    cLucky: 'Luck (+1 / 0 / -1)',
    cMaxLife: 'Max life',
    cOutHitChance: (h, ev) => `Hit chance: ${h}% · evade chance: ${ev}%`,
    cOutArmour: (pdr, taken) => `Physical reduction: ${pdr}% · damage taken: ${taken}`,
    cOutClamped: (eff, cap) => `Effective value: ${eff}% (capped at ${cap}%)`,
    cOutScaled: val => `Effective value: ${val}`,
    cOutCrit: (eff, base) => `Effective crit chance: ${eff}% (base ${base}%)`,
    cOutXpPen: (safe, diff, mult) => `Safe zone ±${safe} lvls · excess ${diff} · XP multiplier ${mult}%`,
    cOutPartyXp: (a, b) => `Player share: ${a}% · ally share: ${b}%`,
    cOutStun: ch => `Stun chance: ${ch}% (below 20% never stuns)`,
    cOutLowLife: thr => `Low life threshold (50%): ${thr} HP`,
  }
};

const v14Formulas = (() => {
  const SLUG = 'formulas';
  const PAGE_SIZE = 12;
  const loadReq = typeof latestRequest === 'function'
    ? latestRequest()
    : { begin: () => () => true, cancel() {} };

  let mounted = false;
  let active = false;
  let loading = false;
  let loadFailed = false;
  let searchTimer = null;
  let rootEl = null;

  let hdr = null;
  let diagNotice = null;
  let loadErrNotice = null;
  let pagerUi = null;
  let domainChipsWrap = null;
  let catWrapEl = null;
  let userPickedGroup = false;
  const modeTabBtns = new Map();
  const domainChipBtns = new Map();

  // Remember filter/search/role/page across leave() & enter().
  // Default to combat formulas on Combat -> Formulas when editable & empty search.
  const state = {
    role: 'editable',
    q: '',
    group: 'combat',
    page: 1,
    total: 0,
    totalCatalog: 0,
    version: 0,
    counts: { all: 0, editable: 0, calc: 0, diagnostic: 0 },
    rows: [],
    expandedId: null,
  };

  // State for the featured #88 Chill & Shock calculator
  const calc88 = {
    damage: 1000,
    threshold: 10000,
    modPct: 100,
    minimum: 0,
  };

  function curLang() {
    if (typeof lang === 'string' && (lang === 'ru' || lang === 'en')) return lang;
    if (typeof bsStorage !== 'undefined' && typeof bsStorage.getLang === 'function') return bsStorage.getLang();
    return 'ru';
  }

  function ft() {
    return V14_FORMULAS_I18N[curLang()] || V14_FORMULAS_I18N.ru;
  }

  function byId(id) {
    if (typeof $ === 'function') return $(id);
    return typeof document !== 'undefined' ? document.getElementById(id) : null;
  }

  function groupLabel(group) {
    const t = ft();
    if (group === 'combat') return t.groupCombat;
    if (group === 'league') return t.groupLeague;
    if (group === 'other') return t.groupOther;
    return t.groupAll;
  }

  function sourceLabel(source) {
    const t = ft();
    if (source === 'table') return t.sourceTable;
    if (source === 'studio') return t.sourceStudio;
    if (source === 'external') return t.sourceExternal;
    return t.sourceCode;
  }

  function tierLabel(tier) {
    const t = ft();
    if (tier === 'pilot') return t.tierPilot;
    if (tier === 'reserve') return t.tierReserve;
    return t.tierHidden;
  }

  function computeChillShock88(damage, threshold, modPct, minBase) {
    const dmg = Math.max(0, Number(damage) || 0);
    const thr = Math.max(0, Number(threshold) || 0);
    const mod = Math.max(0, (Number(modPct) || 0) / 100);
    const minVal = Math.max(0, Number(minBase) || 0);
    if (dmg <= 0 || thr <= 0) return { raw: 0, chill: 0, shock: 0, belowCutoff: true };
    const base = Math.max(50 * Math.pow(dmg / thr, 0.4), minVal);
    const raw = Math.floor(base * mod);
    const chill = Math.min(30, raw);
    const shock = Math.min(50, raw);
    const belowCutoff = raw < 5;
    return {
      raw,
      chill: belowCutoff ? 0 : chill,
      shock: belowCutoff ? 0 : shock,
      belowCutoff,
    };
  }

  function normalizeInternalRoute(route) {
    if (!route || typeof route !== 'string') return '';
    const clean = route.trim().replace(/^#/, '');
    const map = {
      'combat/guard': 'difficulty/guard',
      'combat/ailments': 'difficulty/ailments',
      'combat/recovery': 'difficulty/recovery',
      'combat/charges': 'difficulty/charges',
      'combat/flasks': 'difficulty/flasks',
      'combat/skills': 'gems/skills',
      'combat/party': 'difficulty/party',
      'combat/formulas': 'difficulty/formulas',
      'economy/faustus': 'gamba/faustus',
    };
    return map[clean] || clean;
  }

  function openAllowedSheet(route, fieldAnchor) {
    const internal = normalizeInternalRoute(route);
    if (!internal) return;
    if (fieldAnchor && typeof BSUI !== 'undefined' && typeof BSUI.queueFocusField === 'function') {
      BSUI.queueFocusField(fieldAnchor);
    }

    const parts = internal.split('/').filter(Boolean);
    if (parts.length === 0) return;
    const tab = parts[0];
    const sub = parts[1] || '';
    const sub2 = parts[2] || '';

    const scheduleFocus = () => {
      if (!fieldAnchor || typeof BSUI === 'undefined') return;
      setTimeout(() => {
        if (!BSUI.consumeFocusField(document)) {
          BSUI.focusField(fieldAnchor, document);
        }
      }, 180);
    };

    if (tab === 'gamba' && sub === 'faustus') {
      if (typeof BS14 !== 'undefined' && typeof BS14.leave === 'function') {
        BS14.leave({ history: false, clearSaved: true });
      }
      if (typeof switchTab === 'function') switchTab('gamba');
      if (typeof switchGambaSubTab === 'function') switchGambaSubTab('faustus');
      scheduleFocus();
      return;
    }

    if (sub && typeof BS14 !== 'undefined' && typeof BS14.has === 'function' && BS14.has(tab, sub)) {
      if (typeof switchTab === 'function') {
        switchTab(tab, undefined, { v14: sub, focusV14: !fieldAnchor, force: true });
      } else if (typeof BS14.select === 'function') {
        BS14.select(tab, sub, { history: true, focus: !fieldAnchor });
      }
      scheduleFocus();
      return;
    }

    if (tab === 'leagues' && sub && typeof openLeagueCard === 'function') {
      if (typeof BS14 !== 'undefined' && typeof BS14.leave === 'function') {
        BS14.leave({ history: false, clearSaved: true });
      }
      if (typeof switchTab === 'function') switchTab('leagues');
      openLeagueCard(sub, sub2 || undefined);
      scheduleFocus();
      return;
    }

    if (typeof BS14 !== 'undefined' && typeof BS14.leave === 'function') {
      BS14.leave({ history: false, clearSaved: true });
    }
    if (typeof switchTab === 'function') switchTab(tab);
    scheduleFocus();
  }

  function updateCalc88Output() {
    const out = byId('v1405Calc88Out');
    if (!out) return;
    const t = ft();
    const res = computeChillShock88(calc88.damage, calc88.threshold, calc88.modPct, calc88.minimum);
    out.textContent = res.belowCutoff
      ? t.calcOutCutoff(res.raw)
      : t.calcOutOk(res.chill, res.shock, res.raw);
  }

  function buildInlineCalculator(row) {
    const t = ft();
    const id = String(row.id || '');
    const wrap = BSUI.el('div', 'bsu-inspector');

    const makeNumField = (labelText, defVal, min, max, step, onVal) => {
      const f = BSUI.el('label', 'bsu-inspector-field');
      const sp = BSUI.el('span', '', labelText);
      const inp = document.createElement('input');
      inp.type = 'number';
      inp.value = String(defVal);
      if (min !== undefined) inp.min = String(min);
      if (max !== undefined) inp.max = String(max);
      inp.step = String(step || '1');
      inp.oninput = () => onVal(Number(inp.value) || 0);
      f.append(sp, inp);
      return f;
    };

    const inputs = BSUI.el('div', 'bsu-inspector-inputs');
    const out = BSUI.el('div', 'bsu-inspector-out');

    if (id === 'chill_shock_effect') {
      let dmg = calc88.damage;
      let thr = calc88.threshold;
      let mod = calc88.modPct;
      let minV = calc88.minimum;
      const calc = () => {
        const r = computeChillShock88(dmg, thr, mod, minV);
        out.textContent = r.belowCutoff ? t.calcOutCutoff(r.raw) : t.calcOutOk(r.chill, r.shock, r.raw);
      };
      inputs.append(
        makeNumField(t.calcDmgLbl, dmg, 0, 100000000, 100, v => { dmg = v; calc(); }),
        makeNumField(t.calcThrLbl, thr, 1, 100000000, 500, v => { thr = v; calc(); }),
        makeNumField(t.calcModLbl, mod, 0, 1000, 10, v => { mod = v; calc(); }),
        makeNumField(t.calcMinLbl, minV, 0, 50, 1, v => { minV = v; calc(); })
      );
      calc();
      const links = BSUI.el('div', 'bsu-formula-links');
      const bChill = BSUI.el('button', 'btn-sm', t.calcLinkChill);
      bChill.type = 'button';
      bChill.onclick = () => openAllowedSheet('#combat/ailments', 'v1407_f_r_chillCap');
      const bShock = BSUI.el('button', 'btn-sm', t.calcLinkShock);
      bShock.type = 'button';
      bShock.onclick = () => openAllowedSheet('#combat/ailments', 'v1407_f_r_shockCap');
      links.append(bChill, bShock);
      wrap.append(inputs, out, links);
      return wrap;
    }

    if (id === 'hit_chance' || id === 'evasion_chance_clamped') {
      let acc = 3000;
      let eva = 15000;
      const calc = () => {
        const denom = acc + Math.pow(Math.max(0, eva) * 0.2, 0.9);
        const rawHit = denom > 0 ? Math.round((1.25 * acc / denom) * 100) : 100;
        const hit = Math.max(5, Math.min(100, rawHit));
        const evade = Math.max(0, Math.min(95, 100 - hit));
        out.textContent = t.cOutHitChance(hit, evade);
      };
      inputs.append(
        makeNumField(t.cAcc, acc, 1, 500000, 100, v => { acc = v; calc(); }),
        makeNumField(t.cEva, eva, 0, 500000, 500, v => { eva = v; calc(); })
      );
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    if (id === 'monster_armour_pdr_pct') {
      let armour = 20000;
      let hit = 4000;
      const calc = () => {
        const pdr = hit > 0 ? Math.min(90, Math.round((armour / (armour + 5 * hit)) * 1000) / 10) : 90;
        const taken = Math.round(hit * (1 - pdr / 100));
        out.textContent = t.cOutArmour(pdr, taken);
      };
      inputs.append(
        makeNumField(t.cArmour, armour, 0, 1000000, 500, v => { armour = v; calc(); }),
        makeNumField(t.cPhysHit, hit, 1, 1000000, 100, v => { hit = v; calc(); })
      );
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    if (id === 'effective_resistance' || id === 'effective_block_chance' || id === 'effective_suppression_chance' || id === 'character_spell_dodge_chance') {
      let cur = id === 'effective_resistance' ? 105 : 70;
      let cap = id === 'effective_suppression_chance' ? 100 : 75;
      const calc = () => {
        const eff = Math.min(cap, Math.max(id === 'effective_resistance' ? -200 : 0, cur));
        out.textContent = t.cOutClamped(eff, cap);
      };
      inputs.append(
        makeNumField(t.cCur, cur, -200, 300, 1, v => { cur = v; calc(); }),
        makeNumField(t.cCap, cap, 0, 100, 1, v => { cap = v; calc(); })
      );
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    if (id === 'crit_effective_chance') {
      let base = 40;
      let luck = 1;
      const calc = () => {
        const p = Math.max(0, Math.min(1, base / 100));
        const eff = luck > 0 ? (1 - (1 - p) * (1 - p)) : (luck < 0 ? p * p : p);
        out.textContent = t.cOutCrit(Math.round(eff * 1000) / 10, base);
      };
      inputs.append(
        makeNumField(t.cCritBase, base, 0, 100, 1, v => { base = v; calc(); }),
        makeNumField(t.cLucky, luck, -1, 1, 1, v => { luck = v; calc(); })
      );
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    if (id === 'experience_level_penalty') {
      let pLvl = 85;
      let mLvl = 75;
      const calc = () => {
        const safe = Math.floor(3 + pLvl / 16);
        const effDiff = Math.max(0, Math.abs(pLvl - mLvl) - safe);
        const base = (pLvl + 5) / (pLvl + 5 + Math.pow(effDiff, 2.5));
        const mult = Math.max(1, Math.min(100, Math.round(Math.pow(base, 1.5) * 1000) / 10));
        out.textContent = t.cOutXpPen(safe, effDiff, mult);
      };
      inputs.append(
        makeNumField(t.cPlLvl, pLvl, 1, 100, 1, v => { pLvl = v; calc(); }),
        makeNumField(t.cMonLvl, mLvl, 1, 100, 1, v => { mLvl = v; calc(); })
      );
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    if (id === 'progression_party_xp_share') {
      let sz = 2;
      let lA = 80;
      let lB = 70;
      const calc = () => {
        const n = Math.max(1, Math.min(6, Math.round(sz)));
        if (n <= 1) { out.textContent = t.cOutPartyXp(100, 100); return; }
        const wA = Math.pow(Math.max(1, lA) + 10, 2.71);
        const wB = Math.pow(Math.max(1, lB) + 10, 2.71);
        const tot = wA + (n - 1) * wB;
        const sA = Math.round(Math.min(1, n * wA / tot) * 1000) / 10;
        const sB = Math.round(Math.min(1, n * wB / tot) * 1000) / 10;
        out.textContent = t.cOutPartyXp(sA, sB);
      };
      inputs.append(
        makeNumField(t.cPartySize, sz, 1, 6, 1, v => { sz = v; calc(); }),
        makeNumField(t.cPlLvl, lA, 1, 100, 1, v => { lA = v; calc(); }),
        makeNumField(t.cAllyLvl, lB, 1, 100, 1, v => { lB = v; calc(); })
      );
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    if (id === 'stun_chance') {
      let dmg = 2000;
      let thr = 10000;
      const calc = () => {
        const raw = thr > 0 ? Math.min(100, Math.round((200 * dmg / thr) * 10) / 10) : 0;
        out.textContent = t.cOutStun(raw < 20 ? 0 : raw);
      };
      inputs.append(
        makeNumField(t.calcDmgLbl, dmg, 0, 1000000, 100, v => { dmg = v; calc(); }),
        makeNumField(t.calcThrLbl, thr, 1, 1000000, 500, v => { thr = v; calc(); })
      );
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    if (id === 'low_life_threshold_pct') {
      let ml = 4000;
      const calc = () => { out.textContent = t.cOutLowLife(Math.floor(ml * 0.5)); };
      inputs.append(makeNumField(t.cMaxLife, ml, 1, 100000, 100, v => { ml = v; calc(); }));
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    if (id === 'maximum_life' || id === 'maximum_mana' || id === 'maximum_ward' || id === 'accuracy_rating_final' || id === 'attack_speed_combined_pct') {
      let base = id === 'attack_speed_combined_pct' ? 100 : 1000;
      let inc = 120;
      let more = 20;
      const calc = () => {
        const val = Math.round(base * Math.max(0, 1 + inc / 100) * Math.max(0, 1 + more / 100));
        out.textContent = t.cOutScaled(val);
      };
      inputs.append(
        makeNumField(t.cBaseVal, base, 0, 100000, 50, v => { base = v; calc(); }),
        makeNumField(t.cIncPct, inc, -100, 2000, 10, v => { inc = v; calc(); }),
        makeNumField(t.cMorePct, more, -100, 1000, 5, v => { more = v; calc(); })
      );
      calc();
      wrap.append(inputs, out);
      return wrap;
    }

    return null;
  }

  function buildDetailRow(row, colSpan) {
    const t = ft();
    const tr = document.createElement('tr');
    tr.className = 'bsu-formula-detail-tr';
    tr.setAttribute('data-v1405-detail', String(row.id || row.index));

    const td = document.createElement('td');
    td.colSpan = colSpan;

    const box = BSUI.el('div', 'bsu-formula-detail-box');

    // Interactive local calculator when viewing calc formulas
    if (row.role === 'calc') {
      const calcNode = buildInlineCalculator(row);
      if (calcNode) box.append(calcNode);
    }

    if (row.note) {
      const noteLine = BSUI.el('div', 'muted');
      const lbl = BSUI.el('strong', '', t.detailNoteLbl + ' ');
      const txt = BSUI.el('span', '', row.note);
      noteLine.append(lbl, txt);
      box.append(noteLine);
    }

    const exprText = String(row.expression || '').trim();
    if (exprText) {
      const exprLbl = BSUI.el('small', 'muted', t.detailExprLbl);
      const code = BSUI.el('code', 'bsu-formula-code', exprText);
      box.append(exprLbl, code);
    }

    const activeText = String(row.text || '').trim();
    if (row.active && activeText) {
      const actLbl = BSUI.el('small', 'muted', t.detailActiveLbl);
      const code = BSUI.el('code', 'bsu-formula-code', activeText);
      box.append(actLbl, code);
    }

    const metaGrid = BSUI.el('div', 'bsu-formula-meta-grid');
    const addMeta = (k, v) => {
      if (!v) return;
      const item = BSUI.el('span');
      const strong = BSUI.el('strong', '', k + ' ');
      const val = BSUI.el('span', 'mono', v);
      item.append(strong, val);
      metaGrid.append(item);
    };
    addMeta(t.detailIdLbl, row.id || '');
    addMeta(t.detailTakesLbl, row.takes || '');
    addMeta(t.detailUnitLbl, row.unit || '');
    addMeta(t.detailOriginLbl, row.origin || '');
    if (metaGrid.childNodes.length > 0) box.append(metaGrid);

    if (row.canonicalRoute && !row.editable) {
      const links = BSUI.el('div', 'bsu-formula-links');
      const btn = BSUI.el('button', 'btn-sm', t.openField + ': ' + row.canonicalRoute);
      btn.type = 'button';
      btn.onclick = () => openAllowedSheet(row.canonicalRoute, row.fieldAnchor || row.id);
      links.append(btn);
      box.append(links);
    }

    td.append(box);
    tr.append(td);
    return tr;
  }

  function setRole(role) {
    const next = (role === 'editable' || role === 'calc' || role === 'diagnostic') ? role : 'editable';
    if (state.role === next && state.page === 1) return;
    state.role = next;
    if (!userPickedGroup) {
      state.group = (next === 'editable' && !state.q) ? 'combat' : 'all';
    }
    state.page = 1;
    state.expandedId = null;
    syncFilterControls();
    fetchPage();
  }

  function setGroup(group, fromUser = true) {
    const next = (group === 'combat' || group === 'league' || group === 'other' || group === 'all') ? group : 'all';
    if (fromUser) userPickedGroup = true;
    if (state.group === next && state.page === 1) {
      syncFilterControls();
      return;
    }
    state.group = next;
    state.page = 1;
    state.expandedId = null;
    syncFilterControls();
    fetchPage();
  }

  function syncFilterControls() {
    for (const [role, entry] of modeTabBtns.entries()) {
      const isAct = state.role === role;
      entry.btn.classList.toggle('active', isAct);
      entry.btn.setAttribute('aria-selected', isAct ? 'true' : 'false');
    }
    if (domainChipsWrap) domainChipsWrap.hidden = state.role !== 'editable';
    if (catWrapEl) catWrapEl.hidden = state.role === 'editable';
    for (const [grp, btn] of domainChipBtns.entries()) {
      const isAct = state.group === grp;
      btn.classList.toggle('active', isAct);
      btn.setAttribute('aria-pressed', isAct ? 'true' : 'false');
    }
    const gSel = byId('v1405Group');
    if (gSel && gSel.value !== state.group) gSel.value = state.group;
    const qIn = byId('v1405Query');
    if (qIn && qIn.value !== state.q) qIn.value = state.q;

    const calcCard = byId('v1405Calc88Card');
    if (calcCard) calcCard.hidden = state.role !== 'calc';
    if (diagNotice) diagNotice.set(ft().diagNotice, state.role === 'diagnostic', 'info');
  }

  function buildDom(root) {
    if (mounted) return;
    mounted = true;
    rootEl = root;
    modeTabBtns.clear();
    domainChipBtns.clear();
    root.classList.add('bsu-sheet');

    const refreshBtn = BSUI.el('button', 'btn bsu-discard-btn');
    refreshBtn.id = 'v1405Refresh';
    refreshBtn.type = 'button';
    refreshBtn.onclick = () => fetchPage();

    // Header: NO misleading "Read only" badge; shows title + version badge + refresh.
    hdr = BSUI.createEditorHeader({
      prefix: 'v1405',
      titleId: 'v1405Title',
      statusId: 'v1405Version',
      descId: 'v1405Desc',
      showEnable: false,
      showSaveActions: false,
      extraActions: [refreshBtn],
    });
    hdr.statusBadge.classList.add('mono');
    hdr.statusBadge.textContent = 'v0';

    // Mode tabs bar (Editable 136 / Calculators 33 / Diagnostics 418)
    const modeBar = BSUI.el('div', 'bsu-mode-tabs');
    modeBar.id = 'v1405ModeTabs';
    modeBar.setAttribute('role', 'tablist');

    for (const [roleKey, btnId, lblId, cntId] of [
      ['editable', 'v1405TabEditable', 'v1405TabEditableLbl', 'v1405CntEditable'],
      ['calc', 'v1405TabCalc', 'v1405TabCalcLbl', 'v1405CntCalc'],
      ['diagnostic', 'v1405TabDiag', 'v1405TabDiagLbl', 'v1405CntDiag'],
    ]) {
      const btn = BSUI.el('button', 'bsu-mode-tab' + (state.role === roleKey ? ' active' : ''));
      btn.type = 'button';
      btn.id = btnId;
      btn.dataset.role = roleKey;
      btn.setAttribute('role', 'tab');
      btn.setAttribute('aria-selected', state.role === roleKey ? 'true' : 'false');
      const lbl = BSUI.el('span');
      lbl.id = lblId;
      const cnt = BSUI.el('span', 'bsu-mode-cnt', '0');
      cnt.id = cntId;
      btn.append(lbl, cnt);
      btn.onclick = () => setRole(roleKey);
      modeTabBtns.set(roleKey, { btn, lbl, cnt });
      modeBar.append(btn);
    }

    // Featured Calculator #88 (visible on Calculators tab)
    const calc88Card = BSUI.createGroupCard({
      id: 'v1405Calc88Card',
      titleId: 'v1405Calc88Title',
      descId: 'v1405Calc88Desc',
      fullWidth: true,
    });
    calc88Card.el.hidden = state.role !== 'calc';

    const calc88Box = BSUI.el('div', 'bsu-inspector');
    const calc88Inputs = BSUI.el('div', 'bsu-inspector-inputs');

    const makeC88Input = (id, lblId, val, min, max, step, onChange) => {
      const w = BSUI.el('label', 'bsu-inspector-field');
      const sp = BSUI.el('span');
      sp.id = lblId;
      const inp = document.createElement('input');
      inp.id = id;
      inp.type = 'number';
      inp.value = String(val);
      inp.min = String(min);
      inp.max = String(max);
      inp.step = String(step);
      inp.oninput = () => { onChange(Number(inp.value) || 0); updateCalc88Output(); };
      w.append(sp, inp);
      return w;
    };

    calc88Inputs.append(
      makeC88Input('v1405Calc88Dmg', 'v1405Calc88DmgLbl', calc88.damage, 0, 100000000, 100, v => { calc88.damage = v; }),
      makeC88Input('v1405Calc88Thr', 'v1405Calc88ThrLbl', calc88.threshold, 1, 100000000, 500, v => { calc88.threshold = v; }),
      makeC88Input('v1405Calc88Mod', 'v1405Calc88ModLbl', calc88.modPct, 0, 1000, 10, v => { calc88.modPct = v; }),
      makeC88Input('v1405Calc88Min', 'v1405Calc88MinLbl', calc88.minimum, 0, 50, 1, v => { calc88.minimum = v; })
    );

    const calc88Out = BSUI.el('div', 'bsu-inspector-out');
    calc88Out.id = 'v1405Calc88Out';

    const calc88Links = BSUI.el('div', 'bsu-formula-links');
    const chillLinkBtn = BSUI.el('button', 'btn-sm');
    chillLinkBtn.id = 'v1405Calc88LinkChill';
    chillLinkBtn.type = 'button';
    chillLinkBtn.onclick = () => openAllowedSheet('#combat/ailments', 'v1407_f_r_chillCap');

    const shockLinkBtn = BSUI.el('button', 'btn-sm');
    shockLinkBtn.id = 'v1405Calc88LinkShock';
    shockLinkBtn.type = 'button';
    shockLinkBtn.onclick = () => openAllowedSheet('#combat/ailments', 'v1407_f_r_shockCap');
    calc88Links.append(chillLinkBtn, shockLinkBtn);

    calc88Box.append(calc88Inputs, calc88Out, calc88Links);
    calc88Card.body.append(calc88Box);

    // Diagnostics info notice (visible on Diagnostic tab)
    diagNotice = BSUI.createNotice({ id: 'v1405DiagNotice', tone: 'info', hidden: state.role !== 'diagnostic' });

    // Load error notice
    loadErrNotice = BSUI.createNotice({
      id: 'v1405LoadErr',
      textId: 'v1405LoadErrText',
      retryId: 'v1405Retry',
      role: 'alert',
      tone: 'danger',
      hidden: true,
      onAction: () => fetchPage(),
    });

    // Main catalog card: Filter bar + Summary range + Table + Auto-hiding Pager
    const tableCard = BSUI.el('div', 'bsu-table-card');

    const filterBar = BSUI.el('div', 'bsu-filter-bar');

    domainChipsWrap = BSUI.el('div', 'bsu-domain-chips');
    domainChipsWrap.id = 'v1405DomainChips';
    domainChipsWrap.setAttribute('role', 'group');
    for (const [grpVal, chipId] of [
      ['combat', 'v1405ChipCombat'],
      ['all', 'v1405ChipAll'],
      ['league', 'v1405ChipLeague'],
      ['other', 'v1405ChipOther'],
    ]) {
      const chip = BSUI.el('button', 'bsu-domain-chip' + (state.group === grpVal ? ' active' : ''));
      chip.type = 'button';
      chip.id = chipId;
      chip.dataset.group = grpVal;
      chip.setAttribute('aria-pressed', state.group === grpVal ? 'true' : 'false');
      chip.onclick = () => setGroup(grpVal, true);
      domainChipBtns.set(grpVal, chip);
      domainChipsWrap.append(chip);
    }

    const queryInput = document.createElement('input');
    queryInput.id = 'v1405Query';
    queryInput.type = 'search';
    queryInput.maxLength = 80;
    queryInput.setAttribute('autocomplete', 'off');
    queryInput.value = state.q;

    const catWrap = BSUI.el('label', 'v14-tools');
    catWrapEl = catWrap;
    catWrap.hidden = state.role === 'editable';
    const catLbl = BSUI.el('span');
    catLbl.id = 'v1405Main';
    const groupSelect = document.createElement('select');
    groupSelect.id = 'v1405Group';
    for (const [val, optId] of [
      ['all', 'v1405OptAll'],
      ['combat', 'v1405OptCombat'],
      ['league', 'v1405OptLeague'],
      ['other', 'v1405OptOther'],
    ]) {
      const opt = document.createElement('option');
      opt.value = val;
      opt.id = optId;
      groupSelect.append(opt);
    }
    groupSelect.value = state.group;
    catWrap.append(catLbl, groupSelect);

    const summaryText = BSUI.el('span', 'muted');
    summaryText.id = 'v1405Summary';
    summaryText.setAttribute('role', 'status');
    summaryText.setAttribute('aria-live', 'polite');

    filterBar.append(domainChipsWrap, queryInput, catWrap, summaryText);

    const region = BSUI.el('div', 'bsu-table-region');
    region.id = 'v1405Region';
    region.setAttribute('role', 'region');
    region.setAttribute('tabindex', '0');

    const table = BSUI.el('table', 'bsu-table');
    const thead = document.createElement('thead');
    const headRow = document.createElement('tr');
    for (const thId of ['v1405ThIndex', 'v1405ThLabel', 'v1405ThGroup', 'v1405ThSource', 'v1405Rule', 'v1405ThAction']) {
      const th = document.createElement('th');
      th.id = thId;
      th.setAttribute('scope', 'col');
      headRow.append(th);
    }
    thead.append(headRow);

    const tbody = document.createElement('tbody');
    tbody.id = 'v1405Rows';
    table.append(thead, tbody);
    region.append(table);

    pagerUi = BSUI.createPager({
      id: 'v1405Pager',
      prevId: 'v1405Prev',
      infoId: 'v1405PageInfo',
      nextId: 'v1405Next',
      onPrev: () => { if (state.page > 1) { state.page--; state.expandedId = null; fetchPage(); } },
      onNext: () => {
        const totalPages = Math.max(1, Math.ceil(state.total / PAGE_SIZE));
        if (state.page < totalPages) { state.page++; state.expandedId = null; fetchPage(); }
      },
    });

    // Collapsible source legend (closed by default)
    const legend = document.createElement('details');
    legend.id = 'v1405Legend';
    legend.className = 'bsu-table-details';
    const legendSummary = document.createElement('summary');
    legendSummary.id = 'v1405More';
    const legendList = document.createElement('ul');
    legendList.id = 'v1405LegendList';
    for (const itemId of ['v1405LegCode', 'v1405LegTable', 'v1405LegStudio', 'v1405LegExternal', 'v1405LegNote']) {
      const li = document.createElement('li');
      li.id = itemId;
      legendList.append(li);
    }
    legend.append(legendSummary, legendList);

    tableCard.append(filterBar, region, pagerUi.el, legend);

    root.replaceChildren(hdr.el, modeBar, calc88Card.el, diagNotice.el, loadErrNotice.el, tableCard);

    const applySearchQuery = raw => {
      state.q = String(raw || '').trim().slice(0, 80);
      if (state.q && !userPickedGroup && state.group === 'combat') {
        state.group = 'all';
        syncFilterControls();
      } else if (!state.q && !userPickedGroup && state.role === 'editable' && state.group !== 'combat') {
        state.group = 'combat';
        syncFilterControls();
      }
      state.page = 1;
      state.expandedId = null;
    };
    queryInput.oninput = () => {
      applySearchQuery(queryInput.value);
      if (searchTimer) clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        searchTimer = null;
        fetchPage();
      }, 160);
    };
    queryInput.onkeydown = e => {
      if (e.key === 'Enter') {
        e.preventDefault();
        if (searchTimer) { clearTimeout(searchTimer); searchTimer = null; }
        applySearchQuery(queryInput.value);
        fetchPage();
      }
    };
    groupSelect.onchange = () => {
      setGroup(String(groupSelect.value || 'all'), true);
    };

    applyLocalization();
  }

  function applyLocalization() {
    const t = ft();
    const setTxt = (id, text) => { const el = byId(id); if (el) el.textContent = text; };

    setTxt('v1405Btn', t.btn);
    if (hdr) {
      hdr.localize({ title: t.title, desc: t.desc });
    }
    setTxt('v1405Refresh', t.refresh);

    modeTabBtns.get('editable').lbl.textContent = t.tabEditable;
    modeTabBtns.get('calc').lbl.textContent = t.tabCalc;
    modeTabBtns.get('diagnostic').lbl.textContent = t.tabDiagnostic;

    setTxt('v1405Calc88Title', t.calcBannerTitle);
    setTxt('v1405Calc88Desc', t.calcBannerDesc);
    setTxt('v1405Calc88DmgLbl', t.calcDmgLbl);
    setTxt('v1405Calc88ThrLbl', t.calcThrLbl);
    setTxt('v1405Calc88ModLbl', t.calcModLbl);
    setTxt('v1405Calc88MinLbl', t.calcMinLbl);
    setTxt('v1405Calc88LinkChill', t.calcLinkChill);
    setTxt('v1405Calc88LinkShock', t.calcLinkShock);
    updateCalc88Output();

    setTxt('v1405Main', t.main);
    setTxt('v1405More', t.more);
    setTxt('v1405Rule', t.rule);
    setTxt('v1405OptAll', t.groupAll);
    setTxt('v1405OptCombat', t.groupCombat);
    setTxt('v1405OptLeague', t.groupLeague);
    setTxt('v1405OptOther', t.groupOther);
    setTxt('v1405ChipCombat', t.chipCombat);
    setTxt('v1405ChipAll', t.chipAll);
    setTxt('v1405ChipLeague', t.chipLeague);
    setTxt('v1405ChipOther', t.chipOther);
    if (domainChipsWrap) domainChipsWrap.setAttribute('aria-label', t.main);
    setTxt('v1405LegCode', t.legendCode);
    setTxt('v1405LegTable', t.legendTable);
    setTxt('v1405LegStudio', t.legendStudio);
    setTxt('v1405LegExternal', t.legendExternal);
    setTxt('v1405LegNote', t.legendAdminNote);
    setTxt('v1405ThIndex', t.thIndex);
    setTxt('v1405ThLabel', t.thLabel);
    setTxt('v1405ThGroup', t.thGroup);
    setTxt('v1405ThSource', t.thSource);
    setTxt('v1405ThAction', t.thAction);
    setTxt('v1405LoadErrText', t.errLoad);
    if (loadErrNotice?.actionBtn) loadErrNotice.actionBtn.textContent = t.retry;
    if (pagerUi) pagerUi.localize({ prev: t.previous, next: t.next });

    const qEl = byId('v1405Query');
    if (qEl) {
      qEl.setAttribute('placeholder', t.searchPlaceholder);
      qEl.setAttribute('aria-label', t.search);
    }
    const region = byId('v1405Region');
    if (region) region.setAttribute('aria-label', t.tableRegion);

    syncFilterControls();
    renderRows();
  }

  function renderRows() {
    const t = ft();
    const tbody = byId('v1405Rows');
    const sumEl = byId('v1405Summary');

    if (loadErrNotice) loadErrNotice.set(t.errLoad, loadFailed, 'danger');
    if (hdr) hdr.setStatus(t.versionLabel(state.version || 0), '');

    modeTabBtns.get('editable').cnt.textContent = String(state.counts.editable || 0);
    modeTabBtns.get('calc').cnt.textContent = String(state.counts.calc || 0);
    modeTabBtns.get('diagnostic').cnt.textContent = String(state.counts.diagnostic || 0);
    const descEl = byId('v1405Desc');
    if (descEl && (state.counts.editable || state.counts.calc || state.counts.diagnostic)) {
      const eCnt = Number(state.counts.editable || 0);
      const cCnt = Number(state.counts.calc || 0);
      const dCnt = Number(state.counts.diagnostic || 0);
      descEl.textContent = curLang() === 'en'
        ? `${eCnt} editable parameters, ${cCnt} formulas in calculators, ${dCnt} in core diagnostics (for current category filter).`
        : `${eCnt} настраиваемых параметров, ${cCnt} в калькуляторах и расчётах, ${dCnt} в диагностике ядра (с учётом выбранной категории).`;
    }

    const totalPages = Math.max(1, Math.ceil((state.total || 0) / PAGE_SIZE));
    const curPage = Math.min(Math.max(1, state.page), totalPages);
    state.page = curPage;

    if (sumEl) {
      sumEl.textContent = loading
        ? t.loading
        : BSUI.formatRange(curPage, PAGE_SIZE, state.rows.length, state.total);
    }
    if (pagerUi) pagerUi.update(curPage, totalPages, loading);

    if (!tbody) return;
    tbody.replaceChildren();

    if (loading && state.rows.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 6;
      td.className = 'muted';
      td.textContent = t.loading;
      tr.append(td);
      tbody.append(tr);
      return;
    }

    if (!Array.isArray(state.rows) || state.rows.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.colSpan = 6;
      td.className = 'muted';
      td.textContent = t.noResults;
      tr.append(td);
      tbody.append(tr);
      return;
    }

    for (const row of state.rows) {
      const rowKey = String(row.id || row.index);
      const isExpanded = state.expandedId === rowKey;
      const tr = document.createElement('tr');
      tr.className = 'bsu-formula-row is-clickable';
      tr.setAttribute('data-formula-id', rowKey);

      const toggleExpand = () => {
        state.expandedId = isExpanded ? null : rowKey;
        renderRows();
      };
      tr.onclick = e => {
        if (e && e.target && (e.target.tagName === 'BUTTON' || e.target.tagName === 'INPUT')) return;
        toggleExpand();
      };

      const tdIdx = document.createElement('td');
      tdIdx.className = 'mono';
      tdIdx.textContent = String(row.index ?? '');

      const tdLabel = document.createElement('td');
      const titleDiv = BSUI.el('div', '', String(row.label ?? ''));
      tdLabel.append(titleDiv);
      if (state.role === 'diagnostic' && row.id) {
        const techMeta = BSUI.el('div', 'muted mono');
        techMeta.textContent = row.id;
        tdLabel.append(techMeta);
      }

      const tdGroup = document.createElement('td');
      const grpText = row.domain || groupLabel(row.group);
      tdGroup.textContent = grpText;
      if (state.role === 'diagnostic' && row.tier && row.tier !== 'hidden') {
        const tierBadge = BSUI.el('span', 'badge', tierLabel(row.tier));
        tierBadge.style.marginLeft = '6px';
        tdGroup.append(tierBadge);
      }

      const tdSource = document.createElement('td');
      const srcBadge = BSUI.el('span', 'badge' + (row.source === 'studio' ? ' ok' : ''), sourceLabel(row.source));
      tdSource.append(srcBadge);
      if (row.conflict) {
        const confBadge = BSUI.el('span', 'badge warn', t.conflictBadge);
        confBadge.style.marginLeft = '4px';
        tdSource.append(confBadge);
      }

      // Clean single status cell — zero "ИсходноеИсходноеv1" duplication!
      const tdRule = document.createElement('td');
      const rawText = typeof row.text === 'string' ? row.text.trim() : '';
      if (row.active && rawText) {
        const stBadge = BSUI.el('span', 'badge ok', t.stateActive);
        const code = BSUI.el('code', 'mono', rawText);
        code.style.marginLeft = '6px';
        tdRule.append(stBadge, code);
      } else {
        const stBadge = BSUI.el('span', 'badge', t.stateOriginal);
        tdRule.append(stBadge);
      }

      const tdAct = document.createElement('td');
      if (row.editable && (row.canonicalRoute || row.sheetRoute)) {
        const btn = BSUI.el('button', 'btn-sm');
        btn.type = 'button';
        btn.setAttribute('data-v1405-sheet', String(row.sheetRoute || row.canonicalRoute));
        if (row.fieldAnchor) btn.setAttribute('data-v1405-anchor', String(row.fieldAnchor));
        const normalizedLabel = row.sheetLabel === 'Девять состояний и проклятия' ? 'Состояния'
          : row.sheetLabel === 'Nine ailments and curses' ? 'Ailments'
          : row.sheetLabel;
        btn.textContent = normalizedLabel ? `${t.openField}: ${normalizedLabel}` : t.openField;
        btn.onclick = () => openAllowedSheet(row.sheetRoute || row.canonicalRoute, row.fieldAnchor || row.id);
        tdAct.append(btn);
      } else {
        const detBtn = BSUI.el('button', 'btn-sm', isExpanded ? t.calcBtnHide : (row.role === 'calc' ? t.calcBtnOpen : t.detailsToggle));
        detBtn.type = 'button';
        detBtn.setAttribute('aria-expanded', isExpanded ? 'true' : 'false');
        detBtn.onclick = toggleExpand;
        tdAct.append(detBtn);
      }

      tr.append(tdIdx, tdLabel, tdGroup, tdSource, tdRule, tdAct);
      tbody.append(tr);

      if (isExpanded) {
        tbody.append(buildDetailRow(row, 6));
      }
    }
  }

  async function fetchPage(explicitSignal) {
    if (typeof BS14 === 'undefined' || typeof BS14.getSection !== 'function') return false;
    const isCurrent = loadReq.begin();
    const signal = explicitSignal
      || (typeof studioSignal !== 'undefined' && studioSignal && !studioSignal.aborted
        ? studioSignal
        : (typeof bsView === 'function' ? bsView('v1405', false) : undefined));

    loading = true;
    loadFailed = false;
    renderRows();

    const res = await BS14.getSection(SLUG, {
      query: {
        q: state.q,
        page: String(state.page),
        group: state.group,
        role: state.role,
        editable: state.role === 'editable' ? '1' : '0',
        lang: curLang(),
      },
      signal,
      isCurrent,
    });

    if (!isCurrent()) return false;
    loading = false;

    if (!res || !res.ok || !res.data || res.data.ok !== true) {
      loadFailed = true;
      renderRows();
      return false;
    }

    const d = res.data;
    state.page = Number.isInteger(Number(d.page)) && Number(d.page) >= 1 ? Number(d.page) : 1;
    state.total = Number.isInteger(Number(d.total)) && Number(d.total) >= 0 ? Number(d.total) : 0;
    state.totalCatalog = Number.isInteger(Number(d.totalCatalog)) && Number(d.totalCatalog) >= 0
      ? Number(d.totalCatalog)
      : Math.max(state.totalCatalog, state.total);
    state.version = Number.isInteger(Number(d.version)) && Number(d.version) >= 0 ? Number(d.version) : 0;
    if (d.counts && typeof d.counts === 'object') {
      state.counts = {
        all: Number(d.counts.all) || 0,
        editable: Number(d.counts.editable) || 0,
        calc: Number(d.counts.calc) || 0,
        diagnostic: Number(d.counts.diagnostic) || 0,
      };
    } else if (state.role === 'editable') {
      state.counts.editable = state.total;
    }
    state.rows = Array.isArray(d.rows) ? d.rows : [];
    loadFailed = false;
    renderRows();
    return true;
  }

  function mount(root) {
    buildDom(root);
  }

  function enter(root, signal) {
    active = true;
    buildDom(root);
    syncFilterControls();
    applyLocalization();
    fetchPage(signal);
  }

  function localize(_root, _curLang) {
    if (!mounted) return;
    applyLocalization();
    if (active) fetchPage();
  }

  function leave(_root) {
    active = false;
    if (searchTimer) {
      clearTimeout(searchTimer);
      searchTimer = null;
    }
    loadReq.cancel();
  }

  if (typeof BS14 !== 'undefined' && typeof BS14.register === 'function') {
    BS14.register({
      id: 'v1405',
      tab: 'difficulty',
      key: 'formulas',
      readOnly: true,
      title: {
        ru: V14_FORMULAS_I18N.ru.title,
        en: V14_FORMULAS_I18N.en.title,
      },
      aliases: 'формулы расчёты песочница калькулятор диагностика formula math sandbox',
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
    setRole,
    setGroup,
    computeChillShock88,
    refresh: () => fetchPage(),
    getState: () => ({ ...state, counts: { ...state.counts }, rows: [...state.rows], loading, loadFailed, active }),
    openAllowedSheet,
    root: () => rootEl,
  };
})();
