const BOSS_LOOT_I18N = {
  ru: {
    tab: 'Боссы',
    searchPh: 'Найти босса или предмет',
    catFilterAria: 'Категории боссов',
    quickFilterAria: 'Быстрые фильтры',
    catAll: 'Все',
    catPinnacle: 'Вершинные',
    catGuardians: 'Хранители и T17',
    catLeagues: 'Лиги',
    catOther: 'Прочие',
    grpPinnacle: 'Вершинные боссы',
    grpGuardians: 'Хранители, Завоеватели и T17',
    grpLeagues: 'Боссы лиг',
    grpOther: 'Labyrinth и особые карты',
    quickUber: 'С Uber',
    quickModified: 'Изменённые',
    badgeEdited: 'Изм.',
    modeAria: 'Режим босса',
    uberNa: 'Uber · нет',
    normalNa: 'Normal · нет',
    uberNaTip: 'У этого босса нет отдельной Uber-таблицы',
    normalNaTip: 'У этого босса есть только Uber-таблица',
    bossDrop: 'Дроп босса',
    noTables: 'Нет доступных таблиц',
    noMatches: 'Ничего не найдено',
    reset: 'Сбросить',
    resetBoss: 'Сбросить босса',
    save: 'Сохранить',
    pityHeading: 'Защита от невезения',
    target: 'Цель',
    mode: 'Режим',
    guarantee: 'Гарантия на N-м убийстве',
    ramp: 'Плавный рост до 100%',
    kills: 'Убийств',
    counters: 'Счётчики игроков',
    hint: 'Вес задаёт долю в пуле. Шанс задаётся от 0 до 1. Защита действует отдельно от веса.',
    colItem: 'Предмет',
    colBase: 'База',
    colBefore: 'Было',
    colNew: 'Новое значение',
    colAfter: 'Стало',
    typeWeight: 'Вес',
    typeChance: 'Шанс',
    itemsWord: 'поз.',
    weightSum: 'Σ веса',
    indepRolls: 'независимые броски',
    seqRolls: 'последоват. шанс',
    grpKingUnique: 'Особый бросок Короля',
    grpKingExtra: 'Доп. награды Короля',
    grpOptFragment: 'Фрагменты · один бросок',
    grpAreaQty: 'Количество в области ×1',
    grpVaalAspect: 'Аспект ваал',
    grpEncounter: 'Награды встречи',
    grpFragments: 'Фрагменты',
    grpRewardSel: 'Выбор награды',
    grpCurrency: 'Гарантированная валюта',
    grpUberRewards: 'Награды Uber',
    grpExtraRewards: 'Дополнительные награды',
    confirmResetBoss: 'Сбросить таблицу и защиту выбранного режима? Счётчики сохранятся.',
    toastReset: 'Таблица сброшена',
    toastSaved: 'Таблица сохранена',
    colAccount: 'Аккаунт',
    colLeague: 'Лига',
    colDryKills: 'Без дропа',
    noCounters: 'Нет счётчиков для этого режима',
    resetAllCounters: 'Сбросить у всех боссов',
    confirmResetAllCounters: 'Сбросить счётчики всех игроков для всех боссов?',
    confirmResetCounter: 'Сбросить этот счётчик?',
    toastCheckValues: 'Проверьте значения в таблицах боссов',
    ctx: {
      shaper: 'Атлас · Владения Создателя',
      elder: 'Атлас · Обычный бой',
      elderUber: 'Атлас · Убер Древний (с Создателем)',
      maven: 'Атлас · Бой с Мейвен',
      sirus: 'Атлас · Око Бури',
      eldritch: 'Атлас · Элдрич-босс',
      exarchSub: 'Атлас · Суб-босс Экзарха',
      eaterSub: 'Атлас · Суб-босс Пожирателя',
      memoryNormal: 'Память Атласа · Обычный бой',
      memoryUber: 'Память Атласа · Убер-версия',
      memoryGuardian: 'Память Атласа · Хранитель',
      atziriNormal: 'Вершина жертвоприношения (обычн.)',
      atziriUber: 'Очаровательная бездна (Убер-карта)',
      venariusMap: 'Synthesis · Кора (карта)',
      venariusSolo: 'Synthesis · Приглашение / отдельный бой',
      shaperGuard: 'Хранитель Создателя',
      elderGuard: 'Хранитель Древнего',
      conqBase: 'Завоеватель · Цитадель (основной)',
      conqApp: 'Завоеватель · Призрак на карте',
      conqUber: 'Завоеватель · Убер-призрак',
      synthGuardMap: 'Synthesis · Хранитель (карта)',
      synthGuardSolo: 'Synthesis · Приглашение / отдельный бой',
      t17Ziggurat: 'Карта T17 · Зиккурат',
      t17Sanctuary: 'Карта T17 · Святилище',
      t17Citadel: 'Карта T17 · Цитадель',
      t17Abomination: 'Карта T17 · Мерзость',
      t17Fortress: 'Карта T17 · Крепость',
      t17Standalone: 'Карта T17 · Отдельный бой',
      breachStone: 'Лига · Breach (камень Разлома)',
      breachSolo: 'Лига · Breach (приглашение / отд.)',
      breachTower: 'Лига · Breach (Башня Чаюлы)',
      breachWild: 'Лига · Breach (полевая встреча)',
      abyssLich: 'Лига · Abyss (Лич Глубин)',
      abyssPinnacle: 'Лига · Abyss (вершинный босс)',
      delveVaal: 'Лига · Delve (Город ваал)',
      delvePrimeval: 'Лига · Delve (Первобытные руины)',
      delveAbyss: 'Лига · Delve (Город Бездны)',
      bestiaryRealm: 'Лига · Bestiary (логово зверя)',
      bestiaryMenagerie: 'Лига · Bestiary (зверинец)',
      bestiaryMine: 'Лига · Bestiary (вариант шахты)',
      betrayalP1: 'Лига · Betrayal (фаза 1)',
      betrayalFinal: 'Лига · Betrayal (финал)',
      deliriumSim: 'Лига · Delirium (Симулякр)',
      deliriumWild: 'Лига · Delirium (встреча на карте)',
      expedition: 'Лига · Expedition (Журнал)',
      harvestBoss: 'Лига · Harvest (Сердце Рощи)',
      harvestT4: 'Лига · Harvest (страж тира 4)',
      heist: 'Лига · Heist (уникальный контракт)',
      incursion: 'Лига · Incursion (Храм Ацоатль)',
      sanctum: 'Лига · Sanctum (финал)',
      ultimatumEnc: 'Лига · Ultimatum (встреча)',
      ultimatumSolo: 'Лига · Ultimatum (отдельный бой)',
      ritualKing: 'Лига · Ritual / Viridian Wildwood',
      labDual: 'Labyrinth · Парные клинки',
      labMaul: 'Labyrinth · Двуручный молот',
      labShield: 'Labyrinth · Меч и щит',
      uniqueTwilight: 'Уникальная карта · Храм Сумерек',
      uniqueArun: 'Уникальная карта · Столпы Аруна',
      mapVaal: 'Особый босс карты · Ваал',
      mapWarband: 'Особый босс карты · Отряд холода',
      fallback: 'Особый босс · таблица дропа'
    }
  },
  en: {
    tab: 'Bosses',
    searchPh: 'Search boss or item',
    catFilterAria: 'Boss categories',
    quickFilterAria: 'Quick filters',
    catAll: 'All',
    catPinnacle: 'Pinnacle',
    catGuardians: 'Guardians & T17',
    catLeagues: 'Leagues',
    catOther: 'Other',
    grpPinnacle: 'Pinnacle Bosses',
    grpGuardians: 'Guardians, Conquerors & T17',
    grpLeagues: 'League Bosses',
    grpOther: 'Labyrinth & Special Maps',
    quickUber: 'Has Uber',
    quickModified: 'Edited',
    badgeEdited: 'Edited',
    modeAria: 'Boss difficulty',
    uberNa: 'Uber · N/A',
    normalNa: 'Normal · N/A',
    uberNaTip: 'This boss has no separate Uber table',
    normalNaTip: 'This boss only has an Uber table',
    bossDrop: 'Boss drop',
    noTables: 'No tables available',
    noMatches: 'No matches',
    reset: 'Reset',
    resetBoss: 'Reset boss',
    save: 'Save',
    pityHeading: 'Bad luck protection',
    target: 'Target',
    mode: 'Mode',
    guarantee: 'Guarantee on kill N',
    ramp: 'Ramp to 100%',
    kills: 'Kills',
    counters: 'Player counters',
    hint: 'Weights set pool shares. Enter chances from 0 to 1. Protection applies separately from weights.',
    colItem: 'Item',
    colBase: 'Base',
    colBefore: 'Before',
    colNew: 'New value',
    colAfter: 'After',
    typeWeight: 'Weight',
    typeChance: 'Chance',
    itemsWord: 'items',
    weightSum: 'Σ weight',
    indepRolls: 'independent rolls',
    seqRolls: 'sequential roll',
    grpKingUnique: 'Special King roll',
    grpKingExtra: 'King extra rewards',
    grpOptFragment: 'Fragments · one roll',
    grpAreaQty: 'Area quantity ×1',
    grpVaalAspect: 'Vaal aspect',
    grpEncounter: 'Encounter rewards',
    grpFragments: 'Fragments',
    grpRewardSel: 'Reward selection',
    grpCurrency: 'Guaranteed currency',
    grpUberRewards: 'Uber rewards',
    grpExtraRewards: 'Additional rewards',
    confirmResetBoss: 'Reset this mode and its protection? Counters will be kept.',
    toastReset: 'Table reset',
    toastSaved: 'Table saved',
    colAccount: 'Account',
    colLeague: 'League',
    colDryKills: 'Dry kills',
    noCounters: 'No counters for this mode',
    resetAllCounters: 'Reset for all bosses',
    confirmResetAllCounters: 'Clear all player counters for every boss?',
    confirmResetCounter: 'Clear this counter?',
    toastCheckValues: 'Check boss table values',
    ctx: {
      shaper: "Atlas · Shaper's Realm",
      elder: 'Atlas · Normal fight',
      elderUber: 'Atlas · Uber Elder (with Shaper)',
      maven: "Atlas · The Maven's Crucible",
      sirus: 'Atlas · Eye of the Storm',
      eldritch: 'Atlas · Eldritch pinnacle',
      exarchSub: 'Atlas · Exarch sub-boss',
      eaterSub: 'Atlas · Eater sub-boss',
      memoryNormal: 'Atlas Memory · Normal',
      memoryUber: 'Atlas Memory · Uber variant',
      memoryGuardian: 'Atlas Memory · Guardian',
      atziriNormal: 'Apex of Sacrifice (normal)',
      atziriUber: 'Alluring Abyss (Uber map)',
      venariusMap: 'Synthesis · Cortex (map)',
      venariusSolo: 'Synthesis · Invitation / standalone',
      shaperGuard: 'Shaper Guardian',
      elderGuard: 'Elder Guardian',
      conqBase: 'Conqueror · Citadel (base)',
      conqApp: 'Conqueror · Map apparition',
      conqUber: 'Conqueror · Uber apparition',
      synthGuardMap: 'Synthesis · Guardian (map)',
      synthGuardSolo: 'Synthesis · Invitation / standalone',
      t17Ziggurat: 'T17 Map · Ziggurat',
      t17Sanctuary: 'T17 Map · Sanctuary',
      t17Citadel: 'T17 Map · Citadel',
      t17Abomination: 'T17 Map · Abomination',
      t17Fortress: 'T17 Map · Fortress',
      t17Standalone: 'T17 Map · Standalone fight',
      breachStone: 'League · Breach (Breachstone)',
      breachSolo: 'League · Breach (invitation / standalone)',
      breachTower: 'League · Breach (Tower of Chayula)',
      breachWild: 'League · Breach (wild encounter)',
      abyssLich: 'League · Abyss (Lich of the Depths)',
      abyssPinnacle: 'League · Abyss (pinnacle boss)',
      delveVaal: 'League · Delve (Vaal Outpost)',
      delvePrimeval: 'League · Delve (Primeval Ruins)',
      delveAbyss: 'League · Delve (Abyssal City)',
      bestiaryRealm: 'League · Bestiary (spirit realm)',
      bestiaryMenagerie: 'League · Bestiary (Menagerie)',
      bestiaryMine: 'League · Bestiary (mine variant)',
      betrayalP1: 'League · Betrayal (phase 1)',
      betrayalFinal: 'League · Betrayal (final)',
      deliriumSim: 'League · Delirium (Simulacrum)',
      deliriumWild: 'League · Delirium (map encounter)',
      expedition: 'League · Expedition (Logbook)',
      harvestBoss: 'League · Harvest (Sacred Grove)',
      harvestT4: 'League · Harvest (Tier 4 seed)',
      heist: 'League · Heist (Unique Contract)',
      incursion: 'League · Incursion (Temple of Atzoatl)',
      sanctum: 'League · Sanctum (final boss)',
      ultimatumEnc: 'League · Ultimatum (encounter)',
      ultimatumSolo: 'League · Ultimatum (standalone fight)',
      ritualKing: 'League · Ritual / Wildwood',
      labDual: 'Labyrinth · Dual Swords',
      labMaul: 'Labyrinth · Two-Handed Mace',
      labShield: 'Labyrinth · Sword & Shield',
      uniqueTwilight: 'Unique Map · Twilight Temple',
      uniqueArun: 'Unique Map · Pillars of Arun',
      mapVaal: 'Special Map Boss · Vaal',
      mapWarband: 'Special Map Boss · Cold Warband',
      fallback: 'Special boss · drop table'
    }
  }
};

const bossEditor = (() => {
  const t = () => BOSS_LOOT_I18N[lang] || BOSS_LOOT_I18N.ru;
  const route = '/api/loot/bosses/';
  const drafts = new Map();
  const GROUP_ORDER = ['pinnacle', 'guardians', 'leagues', 'other'];
  const EXACT_META = {
    TheShaperBoss: ['pinnacle', 'shaper'],
    TheElder: ['pinnacle', 'elder'],
    TheElderUber: ['pinnacle', 'elderUber'],
    MavenBrainBoss: ['pinnacle', 'maven'],
    AtlasExile5: ['pinnacle', 'sirus'],
    ConsumeBoss: ['pinnacle', 'eldritch'],
    CleansingBoss: ['pinnacle', 'eldritch'],
    BlackStarBoss: ['pinnacle', 'exarchSub'],
    DoomBoss_: ['pinnacle', 'eaterSub'],
    BenevolenceBoss: ['pinnacle', 'memoryNormal'],
    BenevolenceBossUBER: ['pinnacle', 'memoryUber'],
    AngerBoss: ['pinnacle', 'memoryNormal'],
    AngerBossUBER: ['pinnacle', 'memoryUber'],
    IgnoranceBoss: ['pinnacle', 'memoryNormal'],
    IgnoranceBossUBER: ['pinnacle', 'memoryUber'],
    Atziri: ['pinnacle', 'atziriNormal'],
    Atziri2: ['pinnacle', 'atziriUber'],
    SynthesisVenariusBoss: ['pinnacle', 'venariusMap'],
    SynthesisVenariusBossStandalone: ['pinnacle', 'venariusSolo'],
    ChimeraBoss: ['guardians', 'shaperGuard'],
    HydraBoss: ['guardians', 'shaperGuard'],
    MinotaurBoss: ['guardians', 'shaperGuard'],
    PhoenixBoss: ['guardians', 'shaperGuard'],
    FragmentOfAnger: ['guardians', 'memoryGuardian'],
    FragmentOfBenevolence: ['guardians', 'memoryGuardian'],
    FragmentOfIgnorance__: ['guardians', 'memoryGuardian'],
    BetrayalCatarinaMapBoss: ['guardians', 't17Ziggurat'],
    Lycia2BossMap: ['guardians', 't17Sanctuary'],
    ApparitionExpeditionMap: ['guardians', 't17Citadel'],
    UnholyTrioMapUber: ['guardians', 't17Abomination'],
    UnbreakableMk1Map: ['guardians', 't17Fortress'],
    UnbreakableMk1MapStandalone: ['guardians', 't17Standalone'],
    HandMage: ['leagues', 'breachTower'],
    FallenKnight: ['leagues', 'breachTower'],
    WildBreachBoss: ['leagues', 'breachWild'],
    AbyssLichBoss1: ['leagues', 'abyssLich'],
    AbyssLichBoss2: ['leagues', 'abyssLich'],
    AbyssPinnacleBoss: ['leagues', 'abyssPinnacle'],
    VaalCityBoss: ['leagues', 'delveVaal'],
    ProtoVaalCityBoss: ['leagues', 'delvePrimeval'],
    AbyssLichBoss3: ['leagues', 'delveAbyss'],
    BetrayalCatarina1: ['leagues', 'betrayalP1'],
    BetrayalCatarina2: ['leagues', 'betrayalFinal'],
    AfflictionDemonBossFinal: ['leagues', 'deliriumSim'],
    AfflictionDemonBossPhysical: ['leagues', 'deliriumSim'],
    AfflictionDemonBossFinalWild: ['leagues', 'deliriumWild'],
    AfflictionDemonBossPhysicalWild: ['leagues', 'deliriumWild'],
    Olroth: ['leagues', 'expedition'],
    MedvedBoss: ['leagues', 'expedition'],
    ReaperBoss_: ['leagues', 'expedition'],
    ApparitionExpedition: ['leagues', 'expedition'],
    OshabiBoss: ['leagues', 'harvestBoss'],
    HarvestBearBoss: ['leagues', 'harvestT4'],
    HarvestBirdBoss: ['leagues', 'harvestT4'],
    HarvestCatBoss: ['leagues', 'harvestT4'],
    AdmiralDarnaw: ['leagues', 'heist'],
    Freidrich: ['leagues', 'heist'],
    Jamanra_: ['leagues', 'heist'],
    Danai: ['leagues', 'heist'],
    UnbreakableMk1: ['leagues', 'heist'],
    VicVox: ['leagues', 'heist'],
    VinnyVox: ['leagues', 'heist'],
    VaalSaucerBoss: ['leagues', 'incursion'],
    Lycia2Boss: ['leagues', 'sanctum'],
    TrialMasterBoss: ['leagues', 'ultimatumEnc'],
    TrialMasterBossStandalone: ['leagues', 'ultimatumSolo'],
    VoodooKingBoss: ['leagues', 'ritualKing'],
    LabyrinthBossDualWield: ['other', 'labDual'],
    LabyrinthBossMaul: ['other', 'labMaul'],
    LabyrinthBossOneHandAndShield: ['other', 'labShield'],
    SolarisUniqueMap: ['other', 'uniqueTwilight'],
    LunarisUniqueMap: ['other', 'uniqueTwilight'],
    StatueChurchMapBossVastiri: ['other', 'uniqueArun'],
    DemonBoss3Map: ['other', 'mapVaal']
  };

  let bosses = [], selected, uber = false, serial = 0;
  let catFilter = 'all', onlyUber = false, onlyModified = false;

  const mode = () => uber ? selected.uber : selected.normal;
  const key = () => selected.bossKey + (uber ? '|uber' : '|normal');
  const short = b => b.bossKey.split('/').pop();
  const active = () => studioNav.currentView() === 'loot' && lootActiveSub === 'bosses';
  const post = (path, body) => apiRequest(route + path, {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body)
  });
  const pct = n => n.toLocaleString(lang, { maximumFractionDigits: 4 }) + '%';
  const fmtNum = n => Number.isFinite(n) ? n.toLocaleString(lang, { maximumFractionDigits: 2 }) : '0';

  function classify(b) {
    const id = short(b);
    const full = b.bossKey || '';
    if (EXACT_META[id]) return { cat: EXACT_META[id][0], ctxKey: EXACT_META[id][1] };
    if (/^ElderGuardian\d/i.test(id)) return { cat: 'guardians', ctxKey: 'elderGuard' };
    if (/^AtlasExile[1-4]ApparitionUber$/i.test(id)) return { cat: 'guardians', ctxKey: 'conqUber' };
    if (/^AtlasExile[1-4]Apparition$/i.test(id)) return { cat: 'guardians', ctxKey: 'conqApp' };
    if (/^AtlasExile[1-4]_?$/i.test(id)) return { cat: 'guardians', ctxKey: 'conqBase' };
    if (/^SynthesisSoulstealerGuardian.*Standalone$/i.test(id)) return { cat: 'guardians', ctxKey: 'synthGuardSolo' };
    if (/^SynthesisSoulstealerGuardian/i.test(id)) return { cat: 'guardians', ctxKey: 'synthGuardMap' };
    if (/^BreachBoss.*Standalone$/i.test(id)) return { cat: 'leagues', ctxKey: 'breachSolo' };
    if (/^BreachBoss/i.test(id)) return { cat: 'leagues', ctxKey: 'breachStone' };
    if (/BestiarySpiritBossMenagerie$/i.test(id)) return { cat: 'leagues', ctxKey: 'bestiaryMenagerie' };
    if (/BestiarySpiritBossMine$/i.test(id)) return { cat: 'leagues', ctxKey: 'bestiaryMine' };
    if (/BestiarySpiritBoss$/i.test(id)) return { cat: 'leagues', ctxKey: 'bestiaryRealm' };
    if (/^WbColdLeader\d/i.test(id)) return { cat: 'other', ctxKey: 'mapWarband' };
    if (full.includes('/LeagueHeist/')) return { cat: 'leagues', ctxKey: 'heist' };
    if (full.includes('/LeagueDelve/')) return { cat: 'leagues', ctxKey: 'delveVaal' };
    if (full.includes('/LeagueSynthesis/')) return { cat: 'guardians', ctxKey: 'synthGuardMap' };
    return { cat: 'other', ctxKey: 'fallback' };
  }

  function bossContext(b, locale) {
    const dict = BOSS_LOOT_I18N[locale] || t();
    return dict.ctx[b._ctxKey] || dict.ctx.fallback;
  }

  function badgeDetails(sources) {
    const names = [...new Set(sources.map(s => s.bossName))];
    const text = t().bossDrop + ' · ' + names[0] + (names.length > 1 ? ' +' + (names.length - 1) : '');
    const title = sources.map(s => s.bossName + (s.isUber ? ' · Uber' : ' · Normal')).join('\n');
    return { title, text };
  }

  function badgeNode(sources) {
    if (!sources?.length) return null;
    const { title, text } = badgeDetails(sources);
    const element = window.bsUI.node('span', 'boss-source', text);
    element.title = title;
    return element;
  }

  function badge(sources) {
    if (!sources?.length) return '';
    const { title, text } = badgeDetails(sources);
    return ' <span class="boss-source" title="' + esc(title) + '">' + esc(text) + '</span>';
  }

  function localize() {
    const d = t();
    $('lSubBosses').textContent = d.tab;
    const search = $('bossSearch');
    search.placeholder = d.searchPh;
    search.setAttribute('aria-label', d.searchPh);
    search.oninput = list;
    renderFilters();
    if (selected) render();
  }

  let focusKey;
  async function focus(value) {
    focusKey = value;
    $('bossSearch').value = '';
    catFilter = 'all';
    onlyUber = false;
    onlyModified = false;
    await load();
  }

  async function load() {
    if (!active()) return;
    const version = ++serial;
    const res = await apiRequest(route + 'catalog', { signal: bsView('loot') }, () => version === serial);
    if (!res.ok || !active() || version !== serial) return;
    bosses = res.data.bosses
      .filter(b => b.normal || b.uber)
      .map(b => {
        const meta = classify(b);
        return { ...b, _cat: meta.cat, _ctxKey: meta.ctxKey };
      })
      .sort((a, b) =>
        GROUP_ORDER.indexOf(a._cat) - GROUP_ORDER.indexOf(b._cat) ||
        a.displayName.localeCompare(b.displayName) ||
        short(a).localeCompare(short(b)));
    if (focusKey) {
      selected = bosses.find(b => b.bossKey === focusKey.split('|')[0]);
      uber = focusKey.endsWith('|uber');
      focusKey = null;
    }
    selected = bosses.find(b => b.bossKey === selected?.bossKey) || bosses.find(b => short(b) === 'TheShaperBoss') || bosses[0];
    if (selected) { if (!mode()) uber = !uber; render(); }
    else {
      renderFilters();
      $('bossEditor').textContent = t().noTables;
    }
  }

  function matches(b, q) {
    if (catFilter !== 'all' && b._cat !== catFilter) return false;
    if (onlyUber && !b.uber) return false;
    if (onlyModified && !b.modified) return false;
    if (!q) return true;
    const hay = (b.displayName + ' ' + short(b) + ' ' + b.bossKey + ' ' +
      bossContext(b, 'ru') + ' ' + bossContext(b, 'en')).toLowerCase();
    if (hay.includes(q)) return true;
    return [b.normal, b.uber].some(m => m?.pools.some(p => p.rows.some(r =>
      (r.name + ' ' + r.itemId).toLowerCase().includes(q))));
  }

  function renderFilters(visibleCount) {
    const d = t();
    const catBox = $('bossCatChips');
    const quickBox = $('bossQuickChips');
    if (!catBox || !quickBox) return;
    catBox.setAttribute('aria-label', d.catFilterAria);
    quickBox.setAttribute('aria-label', d.quickFilterAria);
    const counts = { all: bosses.length, pinnacle: 0, guardians: 0, leagues: 0, other: 0 };
    let uberCnt = 0, modCnt = 0;
    for (const b of bosses) {
      if (counts[b._cat] != null) counts[b._cat]++;
      if (b.uber) uberCnt++;
      if (b.modified) modCnt++;
    }
    const cats = [
      ['all', d.catAll],
      ['pinnacle', d.catPinnacle],
      ['guardians', d.catGuardians],
      ['leagues', d.catLeagues],
      ['other', d.catOther]
    ].filter(([id]) => id === 'all' || counts[id] > 0);
    catBox.innerHTML = cats.map(([id, label]) =>
      `<button type="button" class="boss-chip ${catFilter === id ? 'is-active' : ''}" data-boss-cat="${id}" aria-pressed="${catFilter === id}">${esc(label)}</button>`
    ).join('');
    const shown = visibleCount ?? bosses.length;
    quickBox.innerHTML =
      `<button type="button" class="boss-chip is-uber-chip ${onlyUber ? 'is-active' : ''}" data-boss-quick="uber" aria-pressed="${onlyUber}">${esc(d.quickUber)} <span class="boss-chip-cnt">${uberCnt}</span></button>` +
      `<button type="button" class="boss-chip is-mod-chip ${onlyModified ? 'is-active' : ''}" data-boss-quick="modified" aria-pressed="${onlyModified}">${esc(d.quickModified)}${modCnt ? ` <span class="boss-chip-cnt">${modCnt}</span>` : ''}</button>` +
      `<span class="boss-filter-count">${shown}/${bosses.length}</span>`;
    catBox.onclick = e => {
      const btn = e.target.closest('[data-boss-cat]');
      if (!btn) return;
      catFilter = btn.dataset.bossCat;
      list();
    };
    quickBox.onclick = e => {
      const btn = e.target.closest('[data-boss-quick]');
      if (!btn) return;
      if (btn.dataset.bossQuick === 'uber') onlyUber = !onlyUber;
      else if (btn.dataset.bossQuick === 'modified') onlyModified = !onlyModified;
      list();
    };
  }

  function groupHeading(cat) {
    const d = t();
    if (cat === 'pinnacle') return d.grpPinnacle;
    if (cat === 'guardians') return d.grpGuardians;
    if (cat === 'leagues') return d.grpLeagues;
    return d.grpOther;
  }

  function rowHtml(b, idx) {
    const d = t();
    const sub = bossContext(b);
    return `<button type="button" class="boss-row" data-boss="${idx}" aria-pressed="${b === selected}" title="${esc(b.bossKey)}">
      <span class="boss-row-top">
        <span class="boss-row-name">${esc(b.displayName)}</span>
        <span class="boss-row-badges">
          ${b.uber ? '<span class="boss-badge boss-badge-uber">Uber</span>' : ''}
          ${b.modified ? '<span class="boss-badge boss-badge-mod mod-tag">' + esc(d.badgeEdited) + '</span>' : ''}
        </span>
      </span>
      <span class="boss-row-sub">${esc(sub)}</span>
    </button>`;
  }

  function list() {
    const d = t();
    const q = $('bossSearch').value.trim().toLowerCase();
    const root = $('bossList');
    const matched = [];
    bosses.forEach((b, i) => { if (matches(b, q)) matched.push({ b, i }); });
    renderFilters(matched.length);
    if (!matched.length) {
      root.innerHTML = `<div class="boss-empty">${esc(d.noMatches)}</div>`;
      return;
    }
    const grouped = catFilter === 'all' && !q && !onlyModified;
    if (grouped) {
      const byCat = new Map(GROUP_ORDER.map(c => [c, []]));
      for (const item of matched) {
        (byCat.get(item.b._cat) || byCat.get('other')).push(item);
      }
      root.innerHTML = GROUP_ORDER.map(cat => {
        const items = byCat.get(cat);
        if (!items?.length) return '';
        return `<div class="boss-group-head"><span class="boss-group-title">${esc(groupHeading(cat))}</span><span class="boss-group-cnt">${items.length}</span></div>` +
          items.map(({ b, i }) => rowHtml(b, i)).join('');
      }).join('');
    } else {
      root.innerHTML = matched.map(({ b, i }) => rowHtml(b, i)).join('');
    }
    root.onclick = e => {
      const button = e.target.closest('[data-boss]');
      if (!button) return;
      selected = bosses[button.dataset.boss];
      if (!mode()) uber = !uber;
      render();
    };
  }

  function groupLabel(group) {
    const d = t();
    if (group === 'king_unique') return d.grpKingUnique;
    if (group === 'king_extra') return d.grpKingExtra;
    if (group === 'optional_fragment') return d.grpOptFragment;
    if (group === 'area_quantity') return d.grpAreaQty;
    if (group === 'vaal_aspect') return d.grpVaalAspect;
    if (group === 'encounter') return d.grpEncounter;
    if (group === 'guaranteed_currency') return d.grpCurrency;
    if (group.endsWith('_fragment')) return d.grpFragments;
    if (group.endsWith('_unique')) return d.grpRewardSel;
    return group === 'uber_independent' ? d.grpUberRewards : d.grpExtraRewards;
  }

  function modeSwitcherHtml() {
    const d = t();
    const hasNorm = Boolean(selected.normal);
    const hasUber = Boolean(selected.uber);
    const normPart = hasNorm
      ? `<button type="button" class="boss-mode-btn is-normal ${!uber ? 'is-active' : ''}" data-mode="0" aria-pressed="${!uber}">Normal</button>`
      : `<span class="boss-mode-na" title="${esc(d.normalNaTip)}">${esc(d.normalNa)}</span>`;
    const uberPart = hasUber
      ? `<button type="button" class="boss-mode-btn is-uber ${uber ? 'is-active' : ''}" data-mode="1" aria-pressed="${uber}">Uber</button>`
      : `<span class="boss-mode-na" title="${esc(d.uberNaTip)}">${esc(d.uberNa)}</span>`;
    return `<div class="boss-mode-seg" role="group" aria-label="${esc(d.modeAria)}">${normPart}${uberPart}</div>`;
  }

  function render() {
    list();
    const d = t();
    const current = $('bossList').querySelector('[aria-pressed=true]');
    if (current) $('bossList').scrollTop = current.offsetTop - $('bossList').offsetTop - 60;
    const root = $('bossEditor'), data = mode(), rule = drafts.get(key()) || data.rule;
    root.classList.toggle('is-uber-mode', Boolean(uber));
    const rows = data.pools.flatMap(p => p.rows);
    root.innerHTML = `<div class="boss-head">
      <div class="boss-head-title">
        <strong title="${esc(selected.bossKey)}">${esc(selected.displayName)}</strong>
        <span class="boss-head-sub">${esc(bossContext(selected))}</span>
      </div>
      <div class="boss-head-actions">
        ${modeSwitcherHtml()}
        <button type="button" class="btn danger sm" data-reset>${esc(d.resetBoss)}</button>
        <button type="button" class="btn primary sm" data-save>${esc(d.save)}</button>
      </div>
    </div>
    <div class="boss-body">
      <div class="boss-pity">
        <label><input type="checkbox" class="bs-toggle" data-enable> ${esc(d.pityHeading)}</label>
        <label>${esc(d.target)}<select data-target>${data.pityTargets.map(id =>
          `<option value="${esc(id)}">${esc(rows.find(r => r.itemId === id).name)}</option>`).join('')}</select></label>
        <label>${esc(d.mode)}<select data-pity-mode><option value="guarantee">${esc(d.guarantee)}</option>
          <option value="ramp">${esc(d.ramp)}</option></select></label>
        <label>${esc(d.kills)}<input type="number" data-limit min="1" max="500" required></label>
      </div>
      <details><summary>${esc(d.counters)}</summary><div data-counts></div></details>
      <p>${esc(d.hint)}</p>
      <table class="boss-loot-table"><thead><tr><th>${esc(d.colItem)}</th><th>${esc(d.colBase)}</th><th>${esc(d.colBefore)}</th>
        <th>${esc(d.colNew)}</th><th>${esc(d.colAfter)}</th><th></th></tr></thead>
      ${data.pools.map((p, poolIdx) => {
        const isWeighted = p.type === 'weighted';
        const kindCls = isWeighted ? 'is-weighted' : 'is-chance';
        return `<tbody class="boss-pool ${kindCls}" data-pool-idx="${poolIdx}">
          <tr class="boss-pool-head"><th colspan="6"><div class="boss-pool-bar">
            <span class="boss-pool-title">${esc(groupLabel(p.group))}</span>
            <span class="boss-pool-meta">
              <span class="boss-pool-summary" data-pool-summary="${poolIdx}"></span>
              <span class="boss-pool-type ${kindCls}">${esc(isWeighted ? d.typeWeight : d.typeChance)}</span>
            </span>
          </div></th></tr>
          ${p.rows.map(r => `<tr class="boss-item-row"><td title="${esc(r.itemId)}">${esc(r.name)}</td><td>${r.weight}</td><td>${pct(r.beforePct)}</td>
          <td><input type="number" required min="0" max="${isWeighted ? 1e9 : 1}" step="any" class="input-sm" aria-label="${esc(r.name)}"
            value="${rule.itemWeightOverrides[r.rowKey] ?? r.weight}"></td><td data-after></td>
          <td><button type="button" class="btn sm" data-zero>×0</button> <button type="button" class="btn sm" data-stock="${r.weight}">${esc(d.reset)}</button></td></tr>`).join('')}
        </tbody>`;
      }).join('')}
      </table>
    </div>`;
    const get = selector => root.querySelector(selector);
    const enabled = get('[data-enable]'), target = get('[data-target]'), limit = get('[data-limit]'), type = get('[data-pity-mode]');
    enabled.checked = rule.pityEnabled;
    target.value = rule.pityTargetItem || data.pityTargets[0];
    limit.value = rule.pityDryKillsThreshold;
    type.value = rule.pityMode;
    const inputs = [...root.querySelectorAll('tbody input')];
    function update(dirty) {
      const dd = t();
      for (const control of [target, type, limit]) control.disabled = !enabled.checked;
      let index = 0;
      const weights = {};
      data.pools.forEach((pool, poolIdx) => {
        const values = pool.rows.map((r, i) => Number(inputs[index + i].value));
        const total = pool.type === 'weighted' ? values.reduce((a, b) => a + b, 0) : 1;
        const summaryEl = get(`[data-pool-summary="${poolIdx}"]`);
        if (summaryEl) {
          summaryEl.textContent = pool.type === 'weighted'
            ? `${pool.rows.length} ${dd.itemsWord} · ${dd.weightSum} ${fmtNum(total)}`
            : `${pool.rows.length} ${dd.itemsWord} · ${pool.group === 'optional_fragment' ? dd.seqRolls : dd.indepRolls}`;
        }
        let left = 1;
        pool.rows.forEach((row, i) => {
          const field = inputs[index++], line = field.closest('tr');
          const chance = total ? Math.min(left, values[i] / total) : 0;
          if (pool.group === 'optional_fragment') left -= chance;
          line.querySelector('[data-after]').textContent = pct(100 * chance);
          line.classList.toggle('changed', row.weight !== values[i]);
          if (row.weight !== values[i]) weights[row.rowKey] = values[i];
        });
      });
      if (dirty) {
        const draft = { itemWeightOverrides: weights, pityEnabled: enabled.checked,
          pityTargetItem: target.value, pityDryKillsThreshold: Number(limit.value), pityMode: type.value };
        if (get(':invalid')) draft.invalid = true;
        if (!draft.invalid && !draft.pityEnabled && !data.rule.pityEnabled && rows.every(r => (weights[r.rowKey] ?? r.weight) === r.value))
          drafts.delete(key());
        else drafts.set(key(), draft);
        globalThis.bsAdmin?.trackRow('loot', drafts, key(), selected.displayName + (uber ? ' · Uber' : ''), [
            ...rows.map((row, i) => [row.name, row.value, inputs[i].value]),
            ...['pityEnabled', 'pityMode', 'pityTargetItem', 'pityDryKillsThreshold'].map(field =>
                [field, field === 'pityTargetItem' ? data.rule[field] || data.pityTargets[0] : data.rule[field], draft[field]])
        ]);
        studioNav.refresh('loot');
      }
      get('[data-save]').disabled = !drafts.has(key()) || !!get(':invalid');
    }
    root.oninput = () => update(true);
    update(false);
    root.onclick = async e => {
      const btn = e.target.closest('button');
      if (!btn) return;
      if (btn.hasAttribute('data-mode')) { uber = btn.dataset.mode === '1'; render(); return; }
      if (btn.matches('[data-stock],[data-zero]')) {
        btn.closest('tr').querySelector('input').value = btn.dataset.stock ?? 0;
        update(true);
        return;
      }
      if (!btn.matches('[data-save],[data-reset]')) return;
      const dd = t();
      const id = key(), draft = drafts.get(id), resetBoss = btn.hasAttribute('data-reset');
      const body = { bossKey: selected.bossKey, isUber: uber, rule: draft };
      if (resetBoss && !await bsConfirm(dd.confirmResetBoss)) return;
      btn.disabled = true;
      try {
        const res = await postLootPart(route + (resetBoss ? 'reset' : 'save'), body);
        if (!res.ok) return;
      } finally { btn.disabled = false; }
      if (drafts.get(id) === draft) drafts.delete(id);
      studioNav.refresh('loot');
      bsToast(resetBoss ? dd.toastReset : dd.toastSaved);
      await load();
    };
    const details = get('details');
    details.ontoggle = () => { if (details.open) counters(get('[data-counts]')); };
  }

  async function counters(node) {
    if (!active()) return;
    const res = await apiRequest(route + 'pity', { signal: bsView('loot') });
    if (!res.ok || !node.isConnected) return;
    const d = t();
    const rows = res.data.counters.filter(c => c.key.bossKey === selected.bossKey && c.key.isUber === uber);
    node.innerHTML = (rows.length ? `<table><thead><tr><th>${esc(d.colAccount)}</th><th>${esc(d.colLeague)}</th>
      <th>${esc(d.target)}</th><th>${esc(d.colDryKills)}</th><th></th></tr></thead><tbody>
      ${rows.map(({ key: k, dryKills }, i) => `<tr><td>${esc(k.account)}</td><td>${esc(k.league)}</td><td>${esc(k.targetItem.split('/').pop())}</td>
        <td>${dryKills}</td><td><button type="button" class="btn sm" data-counter="${i}">${esc(d.reset)}</button></td></tr>`).join('')}</tbody></table>`
      : esc(d.noCounters)) +
      ` <button type="button" class="btn sm danger" data-counter="all">${esc(d.resetAllCounters)}</button>`;
    node.onclick = async e => {
      const id = e.target.dataset.counter;
      if (!id) return;
      const all = id === 'all';
      const dd = t();
      if (!await bsConfirm(all ? dd.confirmResetAllCounters : dd.confirmResetCounter)) return;
      if ((await post('pity/reset', all ? { all } : { key: rows[id].key })).ok && node.isConnected) await counters(node);
    };
  }
  function prepareBatch() {
    const snapshot = [...drafts];
    if (snapshot.some(([, d]) => d.invalid)) {
      bsToast(t().toastCheckValues, 'warn');
      return null;
    }
    const bosses = snapshot.map(([id, rule]) => {
      const [bossKey, difficulty] = id.split('|');
      return { bossKey, isUber: difficulty === 'uber', rule };
    });
    return {
      bosses,
      commit() {
        for (const [id, draft] of snapshot) if (drafts.get(id) === draft) drafts.delete(id);
        if (snapshot.length) return load();
      }
    };
  }
  function discard() {
    drafts.clear();
    if (selected && active()) render();
  }
  return { load, localize, badge, badgeNode, focus, prepareBatch, discard, get dirty() { return drafts.size; } };
})();
