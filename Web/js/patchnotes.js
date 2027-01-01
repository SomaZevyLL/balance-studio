const patchI18N = {
  ru: {
    title: 'Патчноут',
    kinds: 'Все',
    kindBuff: 'Усиления',
    kindNerf: 'Ослабления',
    kindNew: 'Новое',
    kindNeutral: 'Нейтрально',
    buff: 'Бафф',
    nerf: 'Нерф',
    new: 'Новое',
    neutral: 'Нейтрально',
    tocTitle: 'На странице',
    copy: 'Копировать текст',
    discord: 'Копировать для Discord',
    exportBtn: 'Экспорт ▾',
    refresh: 'Обновить',
    loading: 'Загрузка патчноута…',
    error: 'Не удалось загрузить патчноут',
    copied: 'Скопировано в буфер обмена',
    failed: 'Не удалось скопировать',
    noneTitle: 'Изменения не найдены',
    none: 'По текущему запросу и фильтру совпадений нет.',
    resetFilters: 'Сбросить фильтры',
    download: 'Скачать',
    matched: 'Найдено',
    searchPh: 'Поиск по предмету, камню, узлу или классу…',
    emptyTitle: 'Сервер использует базовые правила',
    emptySub: 'Отличий от стандартных параметров сервера сейчас нет. Все предметы, камни, дроп и лиговые механики работают по базовым правилам.',
    sumChanges: 'правка|правки|правок',
    sumBuffs: 'усиление|усиления|усилений',
    sumNerfs: 'ослабление|ослабления|ослаблений',
    sumNew: 'новинка|новинки|новинок',
    sumSections: 'раздел|раздела|разделов',
    showMoreTpl: 'Показать ещё {n}',
    showLess: 'Свернуть',
  },
  en: {
    title: 'Patch Notes',
    kinds: 'All',
    kindBuff: 'Buffs',
    kindNerf: 'Nerfs',
    kindNew: 'New',
    kindNeutral: 'Neutral',
    buff: 'Buff',
    nerf: 'Nerf',
    new: 'New',
    neutral: 'Neutral',
    tocTitle: 'On this page',
    copy: 'Copy plain text',
    discord: 'Copy for Discord',
    exportBtn: 'Export ▾',
    refresh: 'Refresh',
    loading: 'Loading patch notes…',
    error: 'Could not load patch notes',
    copied: 'Copied to clipboard',
    failed: 'Copy failed',
    noneTitle: 'No matching changes',
    none: 'No changes match the active search query and filter.',
    resetFilters: 'Clear filters',
    download: 'Download',
    matched: 'Matched',
    searchPh: 'Search item, gem, passive node or class…',
    emptyTitle: 'The server uses default rules',
    emptySub: 'There are currently no active overrides compared with default server settings. Items, gems, drops and mechanics run at vanilla baseline.',
    sumChanges: 'change|changes',
    sumBuffs: 'buff|buffs',
    sumNerfs: 'nerf|nerfs',
    sumNew: 'new',
    sumSections: 'section|sections',
    showMoreTpl: 'Show {n} more',
    showLess: 'Show less',
  }
};

const patchNotes = (() => {
  const url = (guest, language) => (guest ? '/api/portal' : '/api') + '/patchnotes?lang=' + language;
  const kinds = ['buff', 'nerf', 'new', 'neutral'];
  const COLLAPSE_LIMIT = 5;
  const ART_PATH_RE = /^Art\/(?:2DItems|2DArt)\/[A-Za-z0-9_-]+(?:\/[A-Za-z0-9_-]+)*$/;

  // Optimized local fallback shapes, shared by the live and standalone journals.
  const PN_SVG = {
    sliders: ["M4 7h16",["circle",{"cx":"9","cy":"7","r":"2"}],"M4 12h16",["circle",{"cx":"15","cy":"12","r":"2"}],"M4 17h16",["circle",{"cx":"11","cy":"17","r":"2"}]],
    currency: [["circle",{"cx":"12","cy":"12","r":"8"}],["circle",{"cx":"12","cy":"12","r":"3.5"}],"M12 4v2.5m0 11V20m-8-8h2.5m11 0H20"],
    cards: [["rect",{"width":"12","height":"16","x":"6","y":"4","rx":"2"}],"M9.5 9h5m-5 3.5h5m-5 3.5h3"],
    maps: ["m3 6 6-3 6 3 6-3v15l-6 3-6-3-6 3zm6-3v15m6-12v15"],
    scarab: [["ellipse",{"cx":"12","cy":"13","rx":"5.5","ry":"6.5"}],"M9.5 7.5 8 4.5m6.5 3 1.5-3M6.5 11H4m13.5 0H20M6.5 15h-2m13 0h2M12 6.5v13"],
    chest: [["rect",{"width":"18","height":"12","x":"3","y":"8","rx":"2"}],"M3 12h18M7 8V6a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v2",["circle",{"cx":"12","cy":"14","r":"1.5"}]],
    monsters: [["circle",{"cx":"12","cy":"11","r":"6"}],"M9 17v3h6v-3",["circle",{"cx":"9.5","cy":"10.5","r":"1"}],["circle",{"cx":"14.5","cy":"10.5","r":"1"}],"M10.5 14h3"],
    tiers: ["M4 18h4v-4H4zm6 0h4v-8h-4zm6 0h4V6h-4z"],
    gem: ["M6 4h12l3 5-9 11L3 9z","M3 9h18M9 4l3 16 3-16"],
    awakened: ["m12 3 3.5 5.5L21 10l-4.5 4.5 1 6.5-5.5-3-5.5 3 1-6.5L3 10l5.5-1.5z"],
    unique: ["m12 3 6 4.5v5c0 4.5-2.6 7.5-6 8.5-3.4-1-6-4-6-8.5v-5z","m9 11 3 3 3-3"],
    flask: ["M9 3h6m-5 0v5l-5 9a2 2 0 0 0 1.7 3h10.6a2 2 0 0 0 1.7-3l-5-9V3M7.5 14h9"],
    dice: [["rect",{"width":"16","height":"16","x":"4","y":"4","rx":"3"}],["circle",{"cx":"9","cy":"9","r":"1"}],["circle",{"cx":"15","cy":"9","r":"1"}],["circle",{"cx":"12","cy":"12","r":"1"}],["circle",{"cx":"9","cy":"15","r":"1"}],["circle",{"cx":"15","cy":"15","r":"1"}]],
    anvil: ["M4 9h16l-2 4h-4l1 5H9l1-5H6zm3 9h10"],
    corrupt: ["M12 3v18M5 8l7-5 7 5M5 16l7 5 7-5",["circle",{"cx":"12","cy":"12","r":"2.5"}]],
    synthesis: ["m12 3 8 4.5v9L12 21l-8-4.5v-9z",["circle",{"cx":"12","cy":"12","r":"3"}]],
    sparkle: ["m12 3 1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8zm6.5.5v3M17 5h3"],
    idol: [["rect",{"width":"10","height":"18","x":"7","y":"3","rx":"2"}],"M10 7h4m-4 4h4m-4 4h4"],
    wisp: ["M12 3c3 3.5 5 6 5 9.5a5 5 0 1 1-10 0C7 9 9 6.5 12 3",["circle",{"cx":"12","cy":"13","r":"1.5"}]],
    ascendancy: ["m4 17 2-9 6 4 6-4 2 9zm2 3h12",["circle",{"cx":"12","cy":"6","r":"1.6"}]],
    keystone: ["m12 2 9 10-9 10-9-10z","m12 7 4.5 5-4.5 5-4.5-5z"],
    notable: ["M8 3h8l5 5v8l-5 5H8l-5-5V8z",["circle",{"cx":"12","cy":"12","r":"3.2"}]],
    mastery: [["circle",{"cx":"12","cy":"12","r":"8"}],["circle",{"cx":"12","cy":"12","r":"4"}],"M12 4v4m0 8v4m-8-8h4m8 0h4"],
    small_node: [["circle",{"cx":"12","cy":"12","r":"4.5"}],"M12 3v4.5m0 9V21m-9-9h4.5m9 0H21"],
    atlas_tree: [["circle",{"cx":"12","cy":"12","r":"8.5"}],"m12 5 2.2 4.8L19 12l-4.8 2.2L12 19l-2.2-4.8L5 12l4.8-2.2z"],
    breach_tree: ["M12 3v4m0 10v4M4.5 7.5l3.5 2m8 5 3.5 2m0-9-3.5 2m-8 5-3.5 2",["circle",{"cx":"12","cy":"12","r":"4"}]],
    sec_trees: [["circle",{"cx":"12","cy":"5","r":"2.5"}],["circle",{"cx":"6","cy":"17","r":"2.5"}],["circle",{"cx":"18","cy":"17","r":"2.5"}],"M12 7.5V12m0 0-4.5 3m4.5-3 4.5 3"],
    breach: ["M12 3v4m0 10v4M4.5 7.5l3.5 2m8 5 3.5 2m0-9-3.5 2m-8 5-3.5 2",["circle",{"cx":"12","cy":"12","r":"4"}]],
    harvest: ["M12 20V10m0 4c-4 0-6-3-6-6 3 0 6 2 6 6m0-3c4 0 6-3 6-6-3 0-6 2-6 6"],
    delirium: ["M4 12c2.5-4 5.5-6 8-6s5.5 2 8 6c-2.5 4-5.5 6-8 6s-5.5-2-8-6",["circle",{"cx":"12","cy":"12","r":"2.5"}]],
    ritual: [["circle",{"cx":"12","cy":"12","r":"8"}],"m12 6 5.2 9H6.8z",["circle",{"cx":"12","cy":"12","r":"1.5"}]],
    expedition: [["circle",{"cx":"12","cy":"13","r":"6"}],"M12 7V4m0 0 2.5-1.5M7 10 5 8m12 2 2-2"],
    delve: ["M4 19 8 9l4 5 4-8 4 13z",["circle",{"cx":"12","cy":"6","r":"1.5"}]],
    heist: ["M12 15v2",["rect",{"width":"14","height":"10","x":"5","y":"10","rx":"2"}],"M8 10V7a4 4 0 0 1 8 0v3"],
    legion: ["m12 3 2.5 5H19l-3.5 3.5L17 17l-5-3-5 3 1.5-5.5L5 8h4.5z"],
    blight: ["M12 4v16M7 9c0-2.5 2.2-4.5 5-4.5s5 2 5 4.5M6 15h12M8 19h8"],
    abyss: ["m3 10 5 3-3 5 7-2 5 4 2-6 2-3-5-1-3-6-4 5z"],
    essence: ["m12 2 6 7-3 12H9L6 9zm0 0v19M6 9h12"],
    beyond: [["circle",{"cx":"12","cy":"12","r":"8"}],"M8.5 8.5a6 6 0 0 1 7 0m-7 7a6 6 0 0 0 7 0M12 4v16"],
    betrayal: ["m12 3 7 4v5c0 4.5-3 7.5-7 9-4-1.5-7-4.5-7-9V7zm-2.5 8.5h5M12 9v5"],
    incursion: ["m12 3 8 16H4z","m12 9 4 8H8z"],
    bestiary: ["M6 15c0-3 2.5-5 6-5s6 2 6 5-2.5 5-6 5-6-2-6-5",["circle",{"cx":"7","cy":"8","r":"1.5"}],["circle",{"cx":"11","cy":"6.5","r":"1.5"}],["circle",{"cx":"15","cy":"7.5","r":"1.5"}],["circle",{"cx":"18","cy":"10","r":"1.5"}]],
    ultimatum: [["circle",{"cx":"12","cy":"12","r":"8"}],"m9 9 6 6m0-6-6 6"],
    harbinger: [["circle",{"cx":"12","cy":"7","r":"3"}],"M6 20c0-3.3 2.7-6 6-6s6 2.7 6 6M4 12h3m10 0h3"],
    shrine: ["M7 20h10m-8 0v-7l3-9 3 9v7m-6-7h6"],
    swords: ["m14.5 4.5 5 5L8 21H3v-5zm-9 0 5 5M14 14l5 5"],
    settlers: ["M3 18h18M5 18v-6l4-3 4 3v6m0 0v-8l3-2 3 2v8"],
    deepwater: ["M3 10q3-3 6 0c3 3 4 2 6 0s4-2 6 0M3 15q3-3 6 0c3 3 4 2 6 0s4-2 6 0",["circle",{"cx":"12","cy":"5.5","r":"1.5"}]],
    waypoint: [["circle",{"cx":"12","cy":"12","r":"8"}],["circle",{"cx":"12","cy":"12","r":"2.5"}],"M12 4v3m0 10v3m-8-8h3m10 0h3"],
    bolt: ["M13 3 5 14h6l-1 7 9-11h-6z"],
    paw: [["circle",{"cx":"7","cy":"9","r":"1.5"}],["circle",{"cx":"12","cy":"7","r":"1.5"}],["circle",{"cx":"17","cy":"9","r":"1.5"}],"M8 15.5c0-2 1.8-3.5 4-3.5s4 1.5 4 3.5c0 1.5-1.5 2.5-4 2.5s-4-1-4-2.5"],
    mtx: ["m12 3 2.5 5.5 6 .7-4.5 4.2 1.2 5.9-5.2-2.9-5.2 2.9L8 13.4 3.5 9.2l6-.7z"],
    trophy: ["M8 4h8v6a4 4 0 0 1-8 0z","M8 6H5v2a3 3 0 0 0 3 3m8-5h3v2a3 3 0 0 1-3 3m-4 3v4m-4 2h8"],
    terminal: [["rect",{"width":"18","height":"16","x":"3","y":"4","rx":"2"}],"m7 9 3 3-3 3m5 0h5"],
    sec_gems: ["m12 3 7 9-7 9-7-9zm0 0v18"],
    sec_uniques: ["M4 17h16l-1.5-8-4 3L12 7l-2.5 5-4-3zm1 3h14"],
    sec_loot: ["M12 4v16m-5 0h10M5 8h14M5 8l-2 5h4zm14 0-2 5h4z"],
    sec_leagues: [["circle",{"cx":"12","cy":"12","r":"9"}],"m12 6 2 4 4 2-4 2-2 4-2-4-4-2 4-2z"],
  };

  const SECTION_ICON = {
    gems: 'sec_gems',
    awakened: 'awakened',
    uniques: 'sec_uniques',
    idols: 'idol',
    affliction: 'wisp',
    cadiro: 'currency',
    mirage: 'sparkle',
    loot: 'sec_loot',
    exciting: 'sparkle',
    gamba: 'dice',
    trees: 'sec_trees',
    crafting: 'anvil',
    leagues: 'sec_leagues',
    difficulty: 'monsters',
    campaign: 'waypoint',
    fastcampaign: 'bolt',
    cosmetics: 'mtx',
    challenges: 'trophy',
    players: 'terminal',
  };

  const KNOWN_CURRENCY_ART = [
    [/mirror of kalandra|зеркал[оа]\s+каландр/i, 'Art/2DItems/Currency/CurrencyDuplicate'],
    [/mirror shard|осколок\s+зеркал/i, 'Art/2DItems/Currency/MirrorShard'],
    [/divine orb|божественн[аяой]+\s+сфер/i, 'Art/2DItems/Currency/CurrencyModValues'],
    [/exalted orb|сфер[аы]\s+возвышен/i, 'Art/2DItems/Currency/CurrencyAddModToRare'],
    [/chaos orb|сфер[аы]\s+хаос/i, 'Art/2DItems/Currency/CurrencyRerollRare'],
    [/orb of chance|сфер[аы]\s+удач/i, 'Art/2DItems/Currency/CurrencyUpgradeRandomly'],
    [/ancient orb|древн[яей]+\s+сфер/i, 'Art/2DItems/Currency/AncientOrb'],
    [/stacked deck|колод[аы]\s+карт/i, 'Art/2DItems/Divination/Deck'],
    [/voidborn|реликвар/i, 'Art/2DItems/Maps/CosmicCoreSupporterVaultKey'],
    [/vaal orb|сфер[аы]\s+ваал/i, 'Art/2DItems/Currency/CurrencyVaal'],
    [/sacred orb|священн[аяой]+\s+сфер/i, 'Art/2DItems/Currency/SacredOrb'],
    [/fracturing orb|сфер[аы]\s+раскол/i, 'Art/2DItems/Currency/FracturingOrbCombined'],
    [/orb of annulment|сфер[аы]\s+отмен/i, 'Art/2DItems/Currency/AnnullOrb'],
    [/regal orb|сфер[аы]\s+цар/i, 'Art/2DItems/Currency/CurrencyUpgradeMagicToRare'],
    [/orb of alchemy|сфер[аы]\s+алхими/i, 'Art/2DItems/Currency/CurrencyUpgradeToRare'],
    [/chromatic orb|цветн[аяой]+\s+сфер/i, 'Art/2DItems/Currency/CurrencyRerollSocketColours'],
    [/orb of alteration|сфер[аы]\s+перемен/i, 'Art/2DItems/Currency/CurrencyRerollMagic'],
    [/orb of fusing|сфер[аы]\s+соединен/i, 'Art/2DItems/Currency/CurrencyRerollSocketLinks'],
    [/jeweller'?s orb|сфер[аы]\s+златокузнец/i, 'Art/2DItems/Currency/CurrencyRerollSocketNumbers'],
    [/gemcutter'?s prism|призм[аы]\s+камнерез/i, 'Art/2DItems/Currency/CurrencyGemQuality'],
    [/harbinger'?s orb|сфер[аы]\s+предвестник/i, 'Art/2DItems/Currency/HarbingerOrb'],
    [/awakener'?s orb|сфер[аы]\s+пробудител/i, 'Art/2DItems/Currency/TransferOrb'],
    [/orb of dominance|сфер[аы]\s+господств/i, 'Art/2DItems/Currency/MavenOrb'],
    [/\bgold\b|золот[оа]/i, 'Art/2DItems/Currency/Ruthless/CoinPileTier2'],
  ];

  function resolveKnownArt(sectionId, entityName) {
    const n = String(entityName || '');
    for (const [re, path] of KNOWN_CURRENCY_ART) {
      if (re.test(n)) return path;
    }
    if (sectionId === 'gamba' && /chance|шанс/i.test(n)) return 'Art/2DItems/Currency/CurrencyUpgradeRandomly';
    return '';
  }

  function resolveEntrySvgKey(sectionId, entityName, rows) {
    const nodeKind = rows.map(r => r.nodeKind).find(Boolean) || '';
    if (nodeKind === 'ascendancy') return 'ascendancy';
    if (nodeKind === 'keystone') return 'keystone';
    if (nodeKind === 'notable') return 'notable';
    if (nodeKind === 'mastery') return 'mastery';
    if (nodeKind === 'small') return 'small_node';
    if (nodeKind === 'atlas') return 'atlas_tree';
    if (nodeKind === 'breach') return 'breach_tree';

    const text = `${entityName || ''} ${rows.map(r => r.label || '').join(' ')}`.toLowerCase();
    if (sectionId === 'gems') return 'gem';
    if (sectionId === 'awakened') return 'awakened';
    if (sectionId === 'uniques') return 'unique';
    if (sectionId === 'idols') return 'idol';
    if (sectionId === 'affliction') return 'wisp';
    if (sectionId === 'cadiro') return 'currency';
    if (sectionId === 'mirage') return 'sparkle';
    if (sectionId === 'trees') return 'sec_trees';
    if (sectionId === 'gamba') {
      if (/stacked|колод|deck|карт/.test(text)) return 'cards';
      if (/voidborn|реликвар/.test(text)) return 'chest';
      return 'dice';
    }
    if (sectionId === 'crafting') {
      if (/vaal|оскверн|corrupt/.test(text)) return 'corrupt';
      if (/synth|синтез/.test(text)) return 'synthesis';
      return 'anvil';
    }
    if (sectionId === 'exciting') {
      if (/fractur|раскол/.test(text)) return 'corrupt';
      if (/synth|имплисит|implicit/.test(text)) return 'synthesis';
      if (/monster|монстр|scaling|масштаб/.test(text)) return 'monsters';
      return 'sparkle';
    }
    if (sectionId === 'loot') {
      if (/card|карт/.test(text)) return 'cards';
      if (/scarab|скараб/.test(text)) return 'scarab';
      if (/chest|сундук|ларец|strongbox|vaal vessel|сосуд/.test(text)) return 'chest';
      if (/tier|ранг/.test(text)) return 'tiers';
      if (/monster|монстр|босс|boss|exile|изгнан|affix|свойств/.test(text)) return 'monsters';
      if (/currency|валют|gold|золот|вес/.test(text)) return 'currency';
      if (/map|карта/.test(text)) return 'maps';
      if (/flask|флакон/.test(text)) return 'flask';
      return 'sliders';
    }
    if (sectionId === 'leagues') {
      if (/breach|hive|wombgift|разлом|уль|утроб/.test(text)) return 'breach';
      if (/harvest|жатва|рощ/.test(text)) return 'harvest';
      if (/delirium|делириум|симулякр/.test(text)) return 'delirium';
      if (/ritual|ритуал/.test(text)) return 'ritual';
      if (/expedition|экспедиц/.test(text)) return 'expedition';
      if (/delve|спуск|нико|niko/.test(text)) return 'delve';
      if (/heist|кража/.test(text)) return 'heist';
      if (/legion|легион/.test(text)) return 'legion';
      if (/blight|скверна/.test(text)) return 'blight';
      if (/abyss|бездна/.test(text)) return 'abyss';
      if (/essence|сущност/.test(text)) return 'essence';
      if (/beyond|потусторон/.test(text)) return 'beyond';
      if (/betrayal|предательств|джун|jun/.test(text)) return 'betrayal';
      if (/incursion|вмешательств|альва|alva/.test(text)) return 'incursion';
      if (/bestiary|бестиар|эйнар|einhar/.test(text)) return 'bestiary';
      if (/ultimatum|ультиматум/.test(text)) return 'ultimatum';
      if (/harbinger|предвестник/.test(text)) return 'harbinger';
      if (/shrine|алтар/.test(text)) return 'shrine';
      if (/strongbox|ларец|ларцы/.test(text)) return 'chest';
      if (/anarchy|exile|изгнан|mercenar|наёмник|torment|дух/.test(text)) return 'swords';
      if (/settler|поселен|калгуур/.test(text)) return 'settlers';
      if (/deepwater|глубоковод/.test(text)) return 'deepwater';
      if (/vaal|ваал/.test(text)) return 'corrupt';
      if (/wisp|огоньк|allflame|всеплам/.test(text)) return 'wisp';
      if (/atlas|атлас|map|карт/.test(text)) return 'maps';
      return 'sliders';
    }
    if (sectionId === 'difficulty') return 'monsters';
    if (sectionId === 'campaign') return /paragon|парагон/.test(text) ? 'tiers' : 'waypoint';
    if (sectionId === 'fastcampaign') return 'bolt';
    if (sectionId === 'cosmetics') return /pet|питом/.test(text) ? 'paw' : 'mtx';
    if (sectionId === 'challenges') return 'trophy';
    if (sectionId === 'players') return /ladder|рейтинг/.test(text) ? 'trophy' : 'terminal';
    return 'sliders';
  }

  function formatDeltaDisplay(before, after, delta) {
    const d = String(delta || '').trim();
    if (!d) return '';
    if (/^[+-]\d[\d\s]*(\.\d+)?%$/.test(d)) {
      const numeric = Math.abs(Number(d.replace(/[^\d.]/g, '')));
      if (numeric >= 10000 && String(before).replace(/\s+/g, '') === '×1') return '';
    }
    return d;
  }

  function rarityClass(sectionId, entityName, rows) {
    const nodeKind = rows.map(r => r.nodeKind).find(Boolean) || '';
    if (nodeKind === 'ascendancy') return 'pn-rar-ascendancy';
    if (nodeKind === 'keystone') return 'pn-rar-keystone';
    if (nodeKind === 'notable' || nodeKind === 'mastery') return 'pn-rar-notable';
    if (nodeKind === 'atlas' || nodeKind === 'breach') return 'pn-rar-tree-special';
    if (nodeKind === 'small') return 'pn-rar-small';

    const art = rows.map(e => String(e.art || '')).find(Boolean) || '';
    if (sectionId === 'uniques' || /unique|relic/i.test(art)) return 'pn-rar-unique';
    if (sectionId === 'gems' || sectionId === 'awakened' || /gems?\//i.test(art)) return 'pn-rar-gem';
    if (sectionId === 'gamba'
      || /currency|divination|scarab|fossil|essence|splinter|oil|catalyst/i.test(art)
      || /\b(?:orb|mirror|scroll|shard|splinter|catalyst|fossil|essence|scarab|deck|gold)\b|(?:сфер[аы]|зеркал|свит(?:ок|ки)|оскол|фоссил|эссенц|скараб|колод|золот)/i.test(String(entityName || ''))) {
      return 'pn-rar-currency';
    }
    if (sectionId === 'leagues' || sectionId === 'affliction' || sectionId === 'cadiro' || sectionId === 'mirage' || sectionId === 'exciting') {
      return 'pn-rar-mechanic pn-rar-league';
    }
    return 'pn-rar-mechanic';
  }

  function resolveEntryTone(tones) {
    if (tones.every(k => k === tones[0])) return tones[0];
    const hasBuff = tones.includes('buff');
    const hasNerf = tones.includes('nerf');
    if (hasBuff && !hasNerf) return 'buff';
    if (hasNerf && !hasBuff) return 'nerf';
    return 'neutral';
  }

  const PAGE_SIZE = 50;
  const indexed = new WeakMap();

  function slugId(secId, subId) {
    return 'pn-sub-' + String(secId + '-' + subId).toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
  }

  function groupSection(g) {
    const entities = new Map();
    const subgroups = new Map();
    for (const e of g.entries) {
      const subId = e.subgroupId || '';
      const subTitle = e.subgroupTitle || '';
      const entityName = e.entity || g.title;
      const meta = e.subMeta || '';
      const key = `${subId}\u0000${entityName}\u0000${meta}`;
      if (!entities.has(key)) {
        entities.set(key, { name: entityName, subId, subTitle, badge: e.badge || '', subMeta: meta, rows: [] });
      }
      entities.get(key).rows.push(e);
      if (subId) {
        if (!subgroups.has(subId)) subgroups.set(subId, { id: subId, domId: slugId(g.id, subId), title: subTitle || subId, count: 0 });
        subgroups.get(subId).count++;
      }
    }
    const entityList = [...entities.values()].map(item => [item.name, item.rows, item]);
    return { ...g, entities: entityList, subgroups: [...subgroups.values()], count: g.entries.length };
  }

  function indexDocument(doc) {
    if (indexed.has(doc)) return indexed.get(doc);
    const groups = doc.sections.map(groupSection);
    const search = new Map();
    for (const g of groups) for (const e of g.entries) {
      search.set(e, `${g.id} ${g.title} ${e.subgroupTitle || ''} ${e.badge || ''} ${e.entity || ''} ${e.subMeta || ''} ${e.label || ''} ${e.before || ''} ${e.after || ''}`.toLowerCase());
    }
    const index = { groups, search };
    indexed.set(doc, index);
    return index;
  }

  function filterGroups(groups, match) {
    return groups.map(g => {
      let count = 0;
      const entities = [];
      const subgroups = new Map();
      for (const [name, rows, meta] of g.entities) {
        const subset = rows.filter(match);
        if (subset.length) {
          entities.push([name, subset, meta]);
          count += subset.length;
          if (meta?.subId) {
            if (!subgroups.has(meta.subId))
              subgroups.set(meta.subId, { id: meta.subId, domId: slugId(g.id, meta.subId), title: meta.subTitle || meta.subId, count: 0 });
            subgroups.get(meta.subId).count += subset.length;
          }
        }
      }
      return { ...g, entities, subgroups: [...subgroups.values()], count };
    }).filter(g => g.count);
  }

  function ornament(key, el) {
    const paths = Object.hasOwn(PN_SVG, key) ? PN_SVG[key] : PN_SVG.sliders;
    return el('svg', { viewBox: '0 0 24 24', fill: 'none', stroke: 'currentColor',
      'stroke-width': 1.75, 'stroke-linecap': 'round', 'stroke-linejoin': 'round', 'aria-hidden': 'true' },
      paths.map(shape => typeof shape === 'string' ? el('path', { d: shape }) : el(shape[0], shape[1])));
  }

  function changes(rows, t, extra = false, el = bsDom.el) {
    return rows.map(e => {
      const tone = kinds.includes(e.kind) ? e.kind : 'neutral';
      const tag = formatDeltaDisplay(e.before, e.after, e.delta) || t[tone];
      const type = e.changeType || (e.before === '—' ? 'added' : 'changed');
      const added = type === 'added';
      const removed = type === 'removed';
      const op = added ? 'add' : 'rem';
      const opClass = added || removed ? ' pn-ct-' + type : '';
      return el('div', 'pn-change pn-' + tone + opClass + (extra ? ' pn-change-extra' : ''),
        (added || removed) && el('span', { class: 'pn-op pn-op-' + op, 'aria-hidden': 'true' }, added ? '+' : '−'),
        el('span', 'pn-row-lbl', e.label),
        el('span', 'pn-diff',
          !added && e.before !== '—' && [
            el('del', removed ? 'pn-del-rem' : null, e.before), ' ',
            el('span', { class: 'pn-arr', 'aria-hidden': 'true' }, '→'), ' '
          ],
          el('strong', null, e.after), ' ', el('span', 'pn-tag pn-tag-' + tone, tag)));
    });
  }

  function entries(doc, group, entities, t, liveIcons, lastSub, el = bsDom.el) {
    const result = [];
    for (const [name, rows, meta] of entities) {
      const id = meta?.subId;
      if (id && lastSub.current !== id) {
        lastSub.current = id;
        const sub = group.subgroups?.find(s => s.id === id);
        const domId = sub?.domId || slugId(group.id, id);
        const key = id.startsWith('asc:') ? 'ascendancy'
          : id === 'tree:atlas' ? 'atlas_tree' : id === 'tree:breach' ? 'breach_tree' : 'sec_trees';
        result.push(el('div', { class: 'pn-subgroup-head', id: domId, 'data-pn-sub': domId },
          el('span', { class: 'pn-subgroup-ico', 'aria-hidden': 'true' }, ornament(key, el)),
          el('span', 'pn-subgroup-title', meta.subTitle || id), el('span', 'pn-subgroup-cnt', sub?.count ?? rows.length)));
      }

      const art = rows.map(e => e.art).find(Boolean) || resolveKnownArt(group.id, name);
      const data = art && doc.icons?.[art];
      const key = resolveEntrySvgKey(group.id, name, rows);
      const embedded = typeof data === 'string' && /^data:image\/png;base64,[a-z0-9+/=]+$/i.test(data);
      const src = embedded ? data : liveIcons && art && ART_PATH_RE.test(art) ? window.bsSprites.url(art) : '';
      const icon = src ? el('img', { src, width: 32, height: 32, loading: 'lazy', decoding: 'async', alt: '', 'data-pn-fb': key })
        : ornament(key, el);
      const tone = resolveEntryTone(rows.map(e => kinds.includes(e.kind) ? e.kind : 'neutral'));
      const rarity = rarityClass(group.id, name, rows);
      const extra = Math.max(0, rows.length - COLLAPSE_LIMIT);
      const badge = meta?.badge || rows.map(r => r.badge).find(Boolean);
      const info = meta?.subMeta || rows.map(r => r.subMeta).find(Boolean);
      result.push(el('article', 'pn-entry ' + rarity + ' pn-tone-' + tone,
        el('span', 'pn-icon', icon), el('div', 'pn-entry-body',
          el('div', 'pn-entity-head', el('h3', 'pn-entity-name', name),
            badge && el('span', 'pn-entity-badge', badge), info && el('span', 'pn-entity-meta', info)),
          el('div', 'pn-changes', changes(rows.slice(0, COLLAPSE_LIMIT), t, false, el)),
          extra > 0 && el('button', { type: 'button', class: 'pn-more-btn', 'data-pn-more': extra, 'aria-expanded': 'false' },
            t.showMoreTpl.replace('{n}', String(extra))))));
    }
    return result;
  }

  function section(group, body, el = bsDom.el) {
    const key = SECTION_ICON[group.id];
    const attrs = { class: 'pn-section', id: 'pn-' + group.id, 'data-pn-sec': group.id, 'data-pn-sym': group.symbol };
    return el('section', attrs,
      el('div', 'pn-sec-head', el('span', { class: 'pn-sec-sym', 'aria-hidden': 'true' }, key ? ornament(key, el) : group.symbol),
        el('h2', 'pn-sec-title', group.title), el('span', 'pn-sec-cnt', group.count)),
      el('div', 'pn-list', body));
  }

  function cards(doc, groups, t, liveIcons = false) {
    const { html } = bsDom;
    return groups.map(groupSection).map(g =>
      section(g, entries(doc, g, g.entities, t, liveIcons, { current: '' }, html), html)).join('');
  }

  function summaryLine(doc, t) {
    const { el } = bsDom;
    const rows = doc.sections.flatMap(g => g.entries || []);
    const count = kind => rows.filter(e => e.kind === kind).length;
    const locale = t === patchI18N.ru ? 'ru' : 'en';
    const plurals = new Intl.PluralRules(locale);
    const field = (kind, n, forms) => {
      const words = forms.split('|');
      const rule = plurals.select(n);
      const caption = rule === 'one' ? words[0] : rule === 'few' ? words[1] : words.at(-1);
      return [kind, n.toLocaleString(locale), caption];
    };
    const fields = [
      field('total', rows.length, t.sumChanges), field('buff', count('buff'), t.sumBuffs),
      field('nerf', count('nerf'), t.sumNerfs), field('new', count('new'), t.sumNew),
      field('sec', doc.sections.length, t.sumSections)
    ];
    return el('div', 'pn-summary', fields.map(([kind, value, caption], i) => [
      i > 0 && el('span', { class: 'pn-sum-sep', 'aria-hidden': 'true' }, '·'),
      el('span', 'pn-sum-item pn-sum-' + kind,
        el('span', { class: 'pn-dot pn-dot-' + kind, 'aria-hidden': 'true' }),
        el('span', null, el('strong', null, value), ' ', caption))
    ]));
  }


  async function copy(text, t, notify) {
    try {
      if (navigator.clipboard?.writeText) await navigator.clipboard.writeText(text);
      else {
        const area = document.createElement('textarea');
        area.value = text;
        document.body.append(area);
        try {
          area.select();
          if (!document.execCommand('copy')) throw Error();
        } finally { area.remove(); }
      }
      if (typeof notify === 'function') notify(t.copied, 'ok');
      else if (typeof bsToast === 'function') bsToast(t.copied, 'ok');
    } catch {
      if (typeof notify === 'function') notify(t.failed, 'err');
      else if (typeof bsToast === 'function') bsToast(t.failed, 'err');
    }
  }

  async function mount(root, language, guest, notify, request = apiRequest, snapshot = null, signal, shortcuts = []) {
    const t = patchI18N[language] || patchI18N.ru;
    const endpoint = url(guest, language);
    const toast = (msg, tone) => {
      if (typeof notify === 'function') notify(msg, tone);
      else if (typeof bsToast === 'function') bsToast(msg, tone);
    };

    const page = document.createElement('div');
    page.className = 'pn';
    page.textContent = t.loading;
    root.replaceChildren(page);

    try {
      const response = snapshot ? { ok: true, data: snapshot } : await request(endpoint, { cache: 'no-store' });
      if (signal?.aborted || !page.isConnected) return;
      if (!response.ok) throw Error();
      const doc = response.data;
      if (!page.isConnected || !Array.isArray(doc.sections)) throw Error();

      const { el } = bsDom;
      const btn = (cls, attrs, ...kids) => el('button', { type: 'button', class: cls, ...attrs }, ...kids);
      const downloads = (snapshot ? ['md'] : ['md', 'html']).map(ext =>
        el('a', {
          class: 'pn-exp-item', download: 'patchnotes.' + ext, 'data-dl': ext,
          href: snapshot ? 'data:text/markdown;charset=utf-8,' + encodeURIComponent(doc.markdown || '')
            : endpoint + '&format=' + ext
        }, t.download + ' .' + ext));
      const empty = guest && !doc.sections.some(section => section.entries?.length);
      const exports = !empty && el('div', 'pn-export-wrap',
        btn('btn primary pn-export-btn', { 'data-export-toggle': '', 'aria-expanded': 'false' }, t.exportBtn),
        el('div', 'pn-export-menu hidden', btn('pn-exp-item', { 'data-copy': 'markdown' }, t.discord),
          btn('pn-exp-item', { 'data-copy': 'text' }, t.copy), downloads));
      const refresh = !snapshot && btn('btn pn-refresh-btn', { 'data-refresh': '', title: t.refresh, 'aria-label': t.refresh },
        el('span', { 'aria-hidden': 'true' }, '↻'), ' ', el('span', null, t.refresh));
      const searchIcon = el('svg', { class: 'pn-search-ico', viewBox: '0 0 20 20', fill: 'none',
        stroke: 'currentColor', 'stroke-width': 1.8, 'aria-hidden': 'true' },
        el('circle', { cx: 8.5, cy: 8.5, r: 5.5 }), el('path', { d: 'M13 13l4 4', 'stroke-linecap': 'round' }));
      const workspace = empty || doc.sections.length === 0
        ? [el('div', 'pn-empty-box', el('h3', null, t.emptyTitle), el('p', null, doc.empty || t.emptySub))]
        : [
          el('div', 'pn-toolbar',
            el('div', 'pn-search-wrap', searchIcon,
              el('input', { type: 'search', class: 'pn-search', 'data-pn-search': '', placeholder: t.searchPh, 'aria-label': t.searchPh })),
            el('div', { class: 'pn-kind-seg', 'data-pn-kinds': '', role: 'group', 'aria-label': t.kinds })),
          el('div', { class: 'pn-filter-status hidden', 'data-pn-status': '' },
            el('output', { 'data-pn-match': '' }), btn('btn-sm ghost', { 'data-pn-clear': '' }, t.resetFilters)),
          el('div', 'pn-journal', el('div', { class: 'pn-feed', 'data-pn-content': '' }),
            el('aside', { class: 'pn-toc', 'data-pn-toc-wrap': '', 'aria-label': t.tocTitle },
              el('div', 'pn-toc-title', t.tocTitle), el('nav', { class: 'pn-toc-list', 'data-pn-nav': '' })))
        ];
      page.replaceChildren(el('div', 'pn-hero',
        el('div', 'pn-hero-main', el(guest ? 'h2' : 'h1', 'pn-hero-title', doc.title), !empty && summaryLine(doc, t)),
        el('div', 'pn-hero-actions', exports, refresh)), ...workspace);


      if (!snapshot && guest) request.onDocument?.(root, doc);
      const expWrap = page.querySelector('.pn-export-wrap');
      const expBtn = page.querySelector('[data-export-toggle]');
      const expMenu = page.querySelector('.pn-export-menu');
      const closeMenu = () => {
        expMenu?.classList.add('hidden');
        expBtn?.setAttribute('aria-expanded', 'false');
      };
      if (expBtn && expMenu) {
        expWrap.onkeydown = e => {
          if (e.key === 'Escape') { closeMenu(); expBtn.focus(); }
        };
        expBtn.onclick = e => {
          e.stopPropagation();
          const open = expMenu.classList.contains('hidden');
          expMenu.classList.toggle('hidden', !open);
          expBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
        };
        const onDocClick = e => {
          if (!page.isConnected) {
            document.removeEventListener('click', onDocClick);
            return;
          }
          if (expWrap && !expWrap.contains(e.target)) closeMenu();
        };
        document.addEventListener('click', onDocClick, { signal });
      }
      page.querySelectorAll('[data-copy]').forEach(btn => {
        btn.onclick = async () => {
          closeMenu();
          try {
            const source = snapshot || (await request(endpoint + '&format=copy', { cache: 'no-store' })).data;
            if (!source?.[btn.dataset.copy]) throw Error();
            await copy(source[btn.dataset.copy], t, toast);
          } catch { toast(t.error); }
        };
      });
      page.querySelectorAll('[data-dl]').forEach(link => {
        link.onclick = () => {
          closeMenu();
          toast(`${t.download} .${link.dataset.dl}`, 'info');
        };
      });
      if (!snapshot && page.querySelector('[data-refresh]')) {
        page.querySelector('[data-refresh]').onclick = request.refresh || (() => mount(root, language, guest, notify, request, null, signal, shortcuts));
      }

      if (empty) {
        const actions = document.createElement('div');
        actions.className = 'bs-page-actions';
        for (const { label, open } of shortcuts) {
          const button = document.createElement('button');
          button.className = 'btn';
          button.textContent = label;
          button.onclick = open;
          actions.append(button);
        }
        page.querySelector('.pn-empty-box').append(actions);
        return;
      }
      if (doc.sections.length === 0) return;

      let activeKind = '';
      let queryText = guest && !snapshot ? (request.initialSearch || '') : '';
      const index = indexDocument(doc);
      let sectionObserver, searchTimer, previousQuery, searchMatched, kindDefs;
      const expand = new WeakMap();
      const sectionEntries = new WeakMap();
      signal?.addEventListener('abort', () => {
        clearTimeout(searchTimer);
        sectionObserver?.disconnect();
      }, { once: true });

      const searchEl = page.querySelector('[data-pn-search]');
      searchEl.value = queryText;
      const kindsHost = page.querySelector('[data-pn-kinds]');
      const statusHost = page.querySelector('[data-pn-status]');
      const matchEl = page.querySelector('[data-pn-match]');
      const clearBtn = page.querySelector('[data-pn-clear]');
      const tocWrap = page.querySelector('[data-pn-toc-wrap]');
      const navHost = page.querySelector('[data-pn-nav]');
      if (tocWrap && navHost && window.bsUI) {
        const contents = window.bsUI.disclosure(t.tocTitle, [navHost], 'pn-sections');
        contents.open = window.matchMedia('(min-width: 1025px)').matches;
        tocWrap.replaceChildren(contents);
      }
      const contentEl = page.querySelector('[data-pn-content]');

      contentEl.addEventListener('error', e => {
        const img = e.target;
        if (img?.tagName === 'IMG' && img.dataset.pnFb) {
          const wrap = img.closest('.pn-icon');
          if (wrap) wrap.replaceChildren(ornament(img.dataset.pnFb, el));
        }
      }, true);

      function populateSection(section, group, initial) {
        const list = section.querySelector('.pn-list');
        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'btn';
        button.dataset.pnNext = '';
        section.append(button);
        let renderedEntities = 0;
        const lastSubRef = { current: '' };
        function append(limit = PAGE_SIZE) {
          if (!page.isConnected || signal?.aborted) return;
          const batch = group.entities.slice(renderedEntities, renderedEntities + limit);
          if (batch.length) {
            list.append(...entries(doc, group, batch, t, !snapshot, lastSubRef));
            renderedEntities += batch.length;
          }
          const remaining = group.entities.length - renderedEntities;
          if (remaining > 0) button.textContent = t.showMoreTpl.replace('{n}', Math.min(remaining, PAGE_SIZE));
          else button.remove();
        }
        button.onclick = () => append();
        expand.set(section, () => {
          if (renderedEntities < group.entities.length) append(group.entities.length);
        });
        append(initial);
      }

      function setActiveToc(secId) {
        navHost.querySelectorAll('[data-pn-toc]').forEach(btn => {
          const isMatch = btn.dataset.pnToc === secId;
          btn.classList.toggle('is-active', isMatch);
          if (isMatch) btn.setAttribute('aria-current', 'true');
          else btn.removeAttribute('aria-current');
        });
      }

      function observeSections() {
        if (sectionObserver) {
          sectionObserver.disconnect();
          sectionObserver = null;
        }
        const secs = [...contentEl.querySelectorAll('.pn-section')];
        if (!secs.length) return;
        setActiveToc(secs[0].dataset.pnSec);
        if (typeof IntersectionObserver !== 'function') return;

        const visibleSet = new Set();
        sectionObserver = new IntersectionObserver(entries => {
          if (!page.isConnected) {
            sectionObserver?.disconnect();
            return;
          }
          for (const entry of entries) {
            if (entry.isIntersecting) visibleSet.add(entry.target);
            else visibleSet.delete(entry.target);
          }
          const topVisible = secs.find(s => visibleSet.has(s));
          if (topVisible) setActiveToc(topVisible.dataset.pnSec);
        }, { rootMargin: '-72px 0px -55% 0px', threshold: [0, 0.1] });

        for (const sec of secs) sectionObserver.observe(sec);
      }

      function renderFilter() {
        const q = queryText.trim().toLowerCase();
        if (q !== previousQuery) {
          previousQuery = q;
          searchMatched = q ? filterGroups(index.groups, e => index.search.get(e).includes(q)) : index.groups;
          const counts = { buff: 0, nerf: 0, new: 0, neutral: 0 };
          let total = 0;
          for (const g of searchMatched) for (const [, rows] of g.entities) for (const e of rows) {
            counts[kinds.includes(e.kind) ? e.kind : 'neutral']++;
            total++;
          }
          kindDefs = [
            ['', t.kinds, total], ['buff', t.kindBuff, counts.buff], ['nerf', t.kindNerf, counts.nerf],
            ['new', t.kindNew, counts.new], ['neutral', t.kindNeutral, counts.neutral],
          ];
        }
        const restoreFilter = kindsHost.contains(document.activeElement);
        kindsHost.replaceChildren(...kindDefs.map(([key, title, count]) => {
          const active = key === activeKind;
          const control = btn('pn-kind-btn' + (active ? ' active' : ''),
            { 'data-kind-pick': key, 'aria-pressed': String(active) },
            el('span', null, title), el('span', 'cnt', count));
          control.onclick = () => { activeKind = key; renderFilter(); };
          return control;
        }));
        if (restoreFilter) kindsHost.querySelector('[aria-pressed="true"]')?.focus({ preventScroll: true });


        const filteredGroups = activeKind ? filterGroups(searchMatched,
          e => (kinds.includes(e.kind) ? e.kind : 'neutral') === activeKind) : searchMatched;
        const shownCount = filteredGroups.reduce((n, g) => n + g.count, 0);
        const hasFilter = Boolean(q || activeKind);
        statusHost.classList.toggle('hidden', !hasFilter);
        matchEl.textContent = `${t.matched}: ${shownCount}`;

        tocWrap.classList.toggle('hidden', filteredGroups.length === 0);
        const tocLabel = g => [el('span', 'pn-toc-name', g.title), el('span', 'pn-toc-cnt', g.count)];
        navHost.replaceChildren(...filteredGroups.map(g => el('div', 'pn-toc-group',
          btn('pn-toc-link', { 'data-pn-toc': g.id }, tocLabel(g)),
          g.subgroups?.length > 0 && el('div', 'pn-toc-subs', g.subgroups.map(sub =>
            btn('pn-toc-sublink', { 'data-pn-toc-sec': g.id, 'data-pn-toc-sub': sub.domId }, tocLabel(sub)))))));


        navHost.querySelectorAll('[data-pn-toc]').forEach(btn => {
          btn.onclick = () => {
            const id = btn.dataset.pnToc;
            setActiveToc(id);
            const target = page.querySelector('#pn-' + CSS.escape(id));
            expand.get(target)?.();
            target?.scrollIntoView({ behavior: 'smooth', block: 'start' });
          };
        });
        navHost.querySelectorAll('[data-pn-toc-sub]').forEach(btn => {
          btn.onclick = () => {
            const secId = btn.dataset.pnTocSec;
            const subDomId = btn.dataset.pnTocSub;
            setActiveToc(secId);
            const secEl = page.querySelector('#pn-' + CSS.escape(secId));
            expand.get(secEl)?.();
            const target = page.querySelector('#' + CSS.escape(subDomId));
            (target || secEl)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
          };
        });

        contentEl.replaceChildren(...(filteredGroups.length
          ? filteredGroups.map(g => section(g))
          : [el('div', 'pn-empty-box', el('h3', null, t.noneTitle), el('p', null, t.none),
            btn('btn u-mt-12', { 'data-pn-empty-reset': '' }, t.resetFilters))]));

        let budget = PAGE_SIZE;
        contentEl.querySelectorAll('.pn-section').forEach((section, i) => {
          const g = filteredGroups[i];
          const size = Math.min(g.entities.length, budget);
          populateSection(section, g, size);
          budget -= size;
          sectionEntries.set(section.querySelector('.pn-list'), g.entities);
        });
        observeSections();
      }

      const resetAll = () => {
        clearTimeout(searchTimer);
        activeKind = '';
        queryText = '';
        searchEl.value = '';
        renderFilter();
      };

      contentEl.addEventListener('click', e => {
        const moreBtn = e.target.closest('[data-pn-more]');
        if (moreBtn) {
          const entry = moreBtn.closest('.pn-entry');
          if (!entry) return;
          const expanded = moreBtn.getAttribute('aria-expanded') === 'true';
          const next = !expanded;
          if (next && !entry.querySelector('.pn-change-extra')) {
            const list = entry.parentElement;
            const articles = [...list.querySelectorAll(':scope > .pn-entry')];
            const idx = articles.indexOf(entry);
            const [, rows] = sectionEntries.get(list)[idx];
            entry.querySelector('.pn-changes').append(...changes(rows.slice(COLLAPSE_LIMIT), t, true));
          }
          entry.querySelectorAll('.pn-change-extra').forEach(row => row.classList.toggle('hidden', !next));
          moreBtn.setAttribute('aria-expanded', String(next));
          moreBtn.textContent = next
            ? t.showLess
            : t.showMoreTpl.replace('{n}', moreBtn.dataset.pnMore || '0');
          return;
        }
        if (e.target.closest('[data-pn-empty-reset]')) resetAll();
      });

      searchEl.oninput = () => {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(() => {
          if (signal?.aborted || !page.isConnected) return;
          queryText = searchEl.value;
          renderFilter();
        }, 120);
      };
      clearBtn.onclick = resetAll;
      renderFilter();
    } catch {
      if (signal?.aborted || !page.isConnected) return;
      page.textContent = t.error + ' ';
      if (snapshot) return;
      const retry = document.createElement('button');
      retry.className = 'btn';
      retry.textContent = t.refresh;
      retry.onclick = () => mount(root, language, guest, notify, request, null, signal, shortcuts);
      page.append(retry);
    }
  }

  function offline(root, language, doc) {
    const status = document.createElement('output');
    status.className = 'pn-toast';
    document.body.append(status);
    mount(root, language, false, msg => {
      status.textContent = msg;
      setTimeout(() => status.textContent = '', 2400);
    }, null, doc);
  }

  return { offline, mount, cards, copy, url };
})();
