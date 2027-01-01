const patchI18N = {
  ru: {
    title: 'Патчноут',
    kinds: 'Все',
    kindBuff: 'Баффы',
    kindNerf: 'Нерфы',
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
    sumChanges: 'правок',
    sumBuffs: 'баффов',
    sumNerfs: 'нерфов',
    sumNew: 'нового',
    sumSections: 'разделов',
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
    sumChanges: 'changes',
    sumBuffs: 'buffs',
    sumNerfs: 'nerfs',
    sumNew: 'new',
    sumSections: 'sections',
    showMoreTpl: 'Show {n} more',
    showLess: 'Show less',
  }
};

const patchNotes = (() => {
  const escape = value => String(value ?? '').replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
  const url = (guest, language) => (guest ? '/api/portal' : '/api') + '/patchnotes?lang=' + language;
  const kinds = ['buff', 'nerf', 'new', 'neutral'];
  const COLLAPSE_LIMIT = 5;
  const ART_PATH_RE = /^Art\/(?:2DItems|2DArt)\/[A-Za-z0-9_-]+(?:\/[A-Za-z0-9_-]+)*$/;

  const svg = body => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;

  const PN_SVG = {
    // General & Loot subtypes
    sliders: svg('<line x1="4" y1="7" x2="20" y2="7"/><circle cx="9" cy="7" r="2"/><line x1="4" y1="12" x2="20" y2="12"/><circle cx="15" cy="12" r="2"/><line x1="4" y1="17" x2="20" y2="17"/><circle cx="11" cy="17" r="2"/>'),
    currency: svg('<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="3.5"/><path d="M12 4v2.5M12 17.5V20M4 12h2.5M17.5 12H20"/>'),
    cards: svg('<rect x="6" y="4" width="12" height="16" rx="2"/><path d="M9.5 9h5M9.5 12.5h5M9.5 16h3"/>'),
    maps: svg('<polygon points="3 6 9 3 15 6 21 3 21 18 15 21 9 18 3 21"/><line x1="9" y1="3" x2="9" y2="18"/><line x1="15" y1="6" x2="15" y2="21"/>'),
    scarab: svg('<ellipse cx="12" cy="13" rx="5.5" ry="6.5"/><path d="M9.5 7.5L8 4.5M14.5 7.5L16 4.5M6.5 11H4M17.5 11H20M6.5 15H4.5M17.5 15h2M12 6.5v13"/>'),
    chest: svg('<rect x="3" y="8" width="18" height="12" rx="2"/><path d="M3 12h18M7 8V6a2 2 0 0 1 2-2h6a2 2 0 0 1 2 2v2"/><circle cx="12" cy="14" r="1.5"/>'),
    monsters: svg('<circle cx="12" cy="11" r="6"/><path d="M9 17v3h6v-3"/><circle cx="9.5" cy="10.5" r="1"/><circle cx="14.5" cy="10.5" r="1"/><path d="M10.5 14h3"/>'),
    tiers: svg('<path d="M4 18h4v-4H4zM10 18h4v-8h-4zM16 18h4V6h-4z"/>'),
    gem: svg('<polygon points="6 4 18 4 21 9 12 20 3 9"/><path d="M3 9h18M9 4l3 16 3-16"/>'),
    awakened: svg('<polygon points="12 3 15.5 8.5 21 10 16.5 14.5 17.5 21 12 18 6.5 21 7.5 14.5 3 10 8.5 8.5"/>'),
    unique: svg('<path d="M12 3l6 4.5v5c0 4.5-2.6 7.5-6 8.5-3.4-1-6-4-6-8.5v-5z"/><path d="M9 11l3 3 3-3"/>'),
    flask: svg('<path d="M9 3h6M10 3v5l-5 9a2 2 0 0 0 1.7 3h10.6A2 2 0 0 0 19 17l-5-9V3"/><path d="M7.5 14h9"/>'),
    dice: svg('<rect x="4" y="4" width="16" height="16" rx="3"/><circle cx="9" cy="9" r="1"/><circle cx="15" cy="9" r="1"/><circle cx="12" cy="12" r="1"/><circle cx="9" cy="15" r="1"/><circle cx="15" cy="15" r="1"/>'),
    anvil: svg('<path d="M4 9h16l-2 4h-4l1 5H9l1-5H6z"/><path d="M7 18h10"/>'),
    corrupt: svg('<path d="M12 3v18M5 8l7-5 7 5M5 16l7 5 7-5"/><circle cx="12" cy="12" r="2.5"/>'),
    synthesis: svg('<polygon points="12 3 20 7.5 20 16.5 12 21 4 16.5 4 7.5"/><circle cx="12" cy="12" r="3"/>'),
    sparkle: svg('<path d="M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z"/><path d="M18.5 3.5v3M17 5h3"/>'),
    idol: svg('<rect x="7" y="3" width="10" height="18" rx="2"/><path d="M10 7h4M10 11h4M10 15h4"/>'),
    wisp: svg('<path d="M12 3c3 3.5 5 6 5 9.5a5 5 0 1 1-10 0C7 9 9 6.5 12 3z"/><circle cx="12" cy="13" r="1.5"/>'),

    // Passive Tree & Ascendancy Node Kinds
    ascendancy: svg('<path d="M4 17l2-9 6 4 6-4 2 9z"/><path d="M6 20h12"/><circle cx="12" cy="6" r="1.6"/>'),
    keystone: svg('<polygon points="12 2 21 12 12 22 3 12"/><polygon points="12 7 16.5 12 12 17 7.5 12"/>'),
    notable: svg('<polygon points="8 3 16 3 21 8 21 16 16 21 8 21 3 16 3 8"/><circle cx="12" cy="12" r="3.2"/>'),
    mastery: svg('<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="4"/><path d="M12 4v4M12 16v4M4 12h4M16 12h4"/>'),
    small_node: svg('<circle cx="12" cy="12" r="4.5"/><path d="M12 3v4.5M12 16.5V21M3 12h4.5M16.5 12H21"/>'),
    atlas_tree: svg('<circle cx="12" cy="12" r="8.5"/><polygon points="12 5 14.2 9.8 19 12 14.2 14.2 12 19 9.8 14.2 5 12 9.8 9.8"/>'),
    breach_tree: svg('<path d="M12 3v4M12 17v4M4.5 7.5l3.5 2M16 14.5l3.5 2M19.5 7.5l-3.5 2M8 14.5l-3.5 2"/><circle cx="12" cy="12" r="4"/>'),
    sec_trees: svg('<circle cx="12" cy="5" r="2.5"/><circle cx="6" cy="17" r="2.5"/><circle cx="18" cy="17" r="2.5"/><path d="M12 7.5V12M12 12L7.5 15M12 12l4.5 3"/>'),

    // League mechanics
    breach: svg('<path d="M12 3v4M12 17v4M4.5 7.5l3.5 2M16 14.5l3.5 2M19.5 7.5l-3.5 2M8 14.5l-3.5 2"/><circle cx="12" cy="12" r="4"/>'),
    harvest: svg('<path d="M12 20V10"/><path d="M12 14c-4 0-6-3-6-6 3 0 6 2 6 6z"/><path d="M12 11c4 0 6-3 6-6-3 0-6 2-6 6z"/>'),
    delirium: svg('<path d="M4 12c2.5-4 5.5-6 8-6s5.5 2 8 6c-2.5 4-5.5 6-8 6s-5.5-2-8-6z"/><circle cx="12" cy="12" r="2.5"/>'),
    ritual: svg('<circle cx="12" cy="12" r="8"/><polygon points="12 6 17.2 15 6.8 15"/><circle cx="12" cy="12" r="1.5"/>'),
    expedition: svg('<circle cx="12" cy="13" r="6"/><path d="M12 7V4M12 4l2.5-1.5M7 10l-2-2M17 10l2-2"/>'),
    delve: svg('<path d="M4 19l4-10 4 5 4-8 4 13z"/><circle cx="12" cy="6" r="1.5"/>'),
    heist: svg('<path d="M12 15v2"/><rect x="5" y="10" width="14" height="10" rx="2"/><path d="M8 10V7a4 4 0 0 1 8 0v3"/>'),
    legion: svg('<path d="M12 3l2.5 5H19l-3.5 3.5L17 17l-5-3-5 3 1.5-5.5L5 8h4.5z"/>'),
    blight: svg('<path d="M12 4v16M7 9c0-2.5 2.2-4.5 5-4.5s5 2 5 4.5M6 15h12M8 19h8"/>'),
    abyss: svg('<path d="M3 10l5 3-3 5 7-2 5 4 2-6 2-3-5-1-3-6-4 5z"/>'),
    essence: svg('<polygon points="12 2 18 9 15 21 9 21 6 9"/><path d="M12 2v19M6 9h12"/>'),
    beyond: svg('<circle cx="12" cy="12" r="8"/><path d="M8.5 8.5c2-1.5 5-1.5 7 0M8.5 15.5c2 1.5 5 1.5 7 0M12 4v16"/>'),
    betrayal: svg('<path d="M12 3l7 4v5c0 4.5-3 7.5-7 9-4-1.5-7-4.5-7-9V7z"/><path d="M9.5 11.5h5M12 9v5"/>'),
    incursion: svg('<polygon points="12 3 20 19 4 19"/><polygon points="12 9 16 17 8 17"/>'),
    bestiary: svg('<path d="M6 15c0-3 2.5-5 6-5s6 2 6 5-2.5 5-6 5-6-2-6-5z"/><circle cx="7" cy="8" r="1.5"/><circle cx="11" cy="6.5" r="1.5"/><circle cx="15" cy="7.5" r="1.5"/><circle cx="18" cy="10" r="1.5"/>'),
    ultimatum: svg('<circle cx="12" cy="12" r="8"/><path d="M9 9l6 6M15 9l-6 6"/>'),
    harbinger: svg('<circle cx="12" cy="7" r="3"/><path d="M6 20c0-3.3 2.7-6 6-6s6 2.7 6 6"/><path d="M4 12h3M17 12h3"/>'),
    shrine: svg('<path d="M7 20h10M9 20v-7l3-9 3 9v7"/><path d="M9 13h6"/>'),
    swords: svg('<path d="M14.5 4.5l5 5L8 21H3v-5z"/><path d="M5.5 4.5l5 5M14 14l5 5"/>'),
    settlers: svg('<path d="M3 18h18M5 18v-6l4-3 4 3v6M13 18v-8l3-2 3 2v8"/>'),
    deepwater: svg('<path d="M3 10c2-2 4-2 6 0s4 2 6 0 4-2 6 0"/><path d="M3 15c2-2 4-2 6 0s4 2 6 0 4-2 6 0"/><circle cx="12" cy="5.5" r="1.5"/>'),

    // Progression, MTX, Challenges, Commands
    waypoint: svg('<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="2.5"/><path d="M12 4v3M12 17v3M4 12h3M17 12h3"/>'),
    bolt: svg('<polygon points="13 3 5 14 11 14 10 21 19 10 13 10"/>'),
    paw: svg('<circle cx="7" cy="9" r="1.5"/><circle cx="12" cy="7" r="1.5"/><circle cx="17" cy="9" r="1.5"/><path d="M8 15.5c0-2 1.8-3.5 4-3.5s4 1.5 4 3.5c0 1.5-1.5 2.5-4 2.5s-4-1-4-2.5z"/>'),
    mtx: svg('<polygon points="12 3 14.5 8.5 20.5 9.2 16 13.4 17.2 19.3 12 16.4 6.8 19.3 8 13.4 3.5 9.2 9.5 8.5"/>'),
    trophy: svg('<path d="M8 4h8v6a4 4 0 0 1-8 0z"/><path d="M8 6H5v2a3 3 0 0 0 3 3M16 6h3v2a3 3 0 0 1-3 3M12 14v4M8 20h8"/>'),
    terminal: svg('<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M7 9l3 3-3 3M12 15h5"/>'),

    // Distinct editorial section header icons
    sec_gems: svg('<path d="M12 3l7 9-7 9-7-9z"/><path d="M12 3v18"/>'),
    sec_uniques: svg('<path d="M4 17h16l-1.5-8-4 3-2.5-5-2.5 5-4-3z"/><line x1="5" y1="20" x2="19" y2="20"/>'),
    sec_loot: svg('<line x1="12" y1="4" x2="12" y2="20"/><line x1="7" y1="20" x2="17" y2="20"/><line x1="5" y1="8" x2="19" y2="8"/><path d="M5 8l-2 5h4zM19 8l-2 5h4z"/>'),
    sec_leagues: svg('<circle cx="12" cy="12" r="9"/><polygon points="12 6 14 10 18 12 14 14 12 18 10 14 6 12 10 10"/>'),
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
      search.set(e, `${g.title} ${e.subgroupTitle || ''} ${e.badge || ''} ${e.entity || ''} ${e.subMeta || ''} ${e.label || ''} ${e.before || ''} ${e.after || ''}`.toLowerCase());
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

  function changes(rows, t, extra = false) {
    return rows.map(e => {
      const tone = kinds.includes(e.kind) ? e.kind : 'neutral';
      const deltaText = formatDeltaDisplay(e.before, e.after, e.delta);
      const tagText = deltaText || t[tone];
      const extraCls = extra ? ' pn-change-extra' : '';
      const ct = e.changeType || (e.before === '—' ? 'added' : 'changed');

      if (ct === 'added') {
        return `<div class="pn-change pn-${tone} pn-ct-added${extraCls}">
          <span class="pn-op pn-op-add" aria-hidden="true">+</span>
          <span class="pn-row-lbl">${escape(e.label)}</span>
          <span class="pn-diff"><strong>${escape(e.after)}</strong> <span class="pn-tag pn-tag-${tone}">${escape(tagText)}</span></span>
        </div>`;
      }
      if (ct === 'removed') {
        return `<div class="pn-change pn-${tone} pn-ct-removed${extraCls}">
          <span class="pn-op pn-op-rem" aria-hidden="true">−</span>
          <span class="pn-row-lbl">${escape(e.label)}</span>
          <span class="pn-diff"><del class="pn-del-rem">${escape(e.before)}</del> <span class="pn-arr" aria-hidden="true">→</span> <strong>${escape(e.after)}</strong> <span class="pn-tag pn-tag-${tone}">${escape(tagText)}</span></span>
        </div>`;
      }
      return `<div class="pn-change pn-${tone}${extraCls}">
        <span class="pn-row-lbl">${escape(e.label)}</span>
        <span class="pn-diff">${e.before === '—' ? '' : '<del>' + escape(e.before) + '</del> <span class="pn-arr" aria-hidden="true">→</span> '}<strong>${escape(e.after)}</strong> <span class="pn-tag pn-tag-${tone}">${escape(tagText)}</span></span>
      </div>`;
    }).join('');
  }

  function entriesHtml(doc, g, entities, t, liveIcons, lastSubRef = null) {
    const out = [];
    for (const [name, rows, meta] of entities) {
      const subId = meta?.subId || '';
      const subTitle = meta?.subTitle || '';
      if (subId && (!lastSubRef || lastSubRef.current !== subId)) {
        if (lastSubRef) lastSubRef.current = subId;
        const subMeta = (g.subgroups || []).find(s => s.id === subId);
        const domId = subMeta?.domId || slugId(g.id, subId);
        const subCnt = subMeta?.count ?? rows.length;
        const subIco = subId.startsWith('asc:') ? PN_SVG.ascendancy
          : subId === 'tree:atlas' ? PN_SVG.atlas_tree
          : subId === 'tree:breach' ? PN_SVG.breach_tree
          : PN_SVG.sec_trees;
        out.push(`<div class="pn-subgroup-head" id="${escape(domId)}" data-pn-sub="${escape(domId)}">
          <span class="pn-subgroup-ico" aria-hidden="true">${subIco}</span>
          <span class="pn-subgroup-title">${escape(subTitle || subId)}</span>
          <span class="pn-subgroup-cnt">${subCnt}</span>
        </div>`);
      }

      const rawArt = rows.map(e => e.art).find(Boolean) || resolveKnownArt(g.id, name);
      const data = rawArt && doc.icons?.[rawArt];
      const svgKey = resolveEntrySvgKey(g.id, name, rows);
      const fallbackSvg = PN_SVG[svgKey] || PN_SVG.sliders;
      let icon;
      if (typeof data === 'string' && /^data:image\/png;base64,[a-z0-9+/=]+$/i.test(data)) {
        icon = `<img src="${data}" width="32" height="32" alt="">`;
      } else if (liveIcons && rawArt && ART_PATH_RE.test(rawArt)) {
        icon = `<img src="${window.bsSprites.url(rawArt)}" width="32" height="32" loading="lazy" decoding="async" alt="" data-pn-fb="${escape(svgKey)}">`;
      } else {
        icon = fallbackSvg;
      }
      const tones = rows.map(e => kinds.includes(e.kind) ? e.kind : 'neutral');
      const entryTone = resolveEntryTone(tones);
      const rarCls = rarityClass(g.id, name, rows);
      const extraCount = rows.length > COLLAPSE_LIMIT ? rows.length - COLLAPSE_LIMIT : 0;
      const badgeText = meta?.badge || rows.map(r => r.badge).find(Boolean) || '';
      const subMetaText = meta?.subMeta || rows.map(r => r.subMeta).find(Boolean) || '';

      const rowsHtml = changes(rows.slice(0, COLLAPSE_LIMIT), t);
      const moreBtn = extraCount > 0
        ? `<button type="button" class="pn-more-btn" data-pn-more="${extraCount}" aria-expanded="false">${escape(t.showMoreTpl.replace('{n}', String(extraCount)))}</button>`
        : '';

      out.push(`<article class="pn-entry ${rarCls} pn-tone-${entryTone}">
        <span class="pn-icon">${icon}</span>
        <div class="pn-entry-body">
          <div class="pn-entity-head">
            <h3 class="pn-entity-name">${escape(name)}</h3>
            ${badgeText ? `<span class="pn-entity-badge">${escape(badgeText)}</span>` : ''}
            ${subMetaText ? `<span class="pn-entity-meta">${escape(subMetaText)}</span>` : ''}
          </div>
          <div class="pn-changes">${rowsHtml}</div>
          ${moreBtn}
        </div>
      </article>`);
    }
    return out.join('');
  }

  function sectionHtml(g, body) {
    const secSvgKey = SECTION_ICON[g.id];
    const secIconHtml = PN_SVG[secSvgKey] || escape(g.symbol);
    return `<section class="pn-section" id="pn-${escape(g.id)}" data-pn-sec="${escape(g.id)}" data-pn-sym="${escape(g.symbol)}">
      <div class="pn-sec-head">
        <span class="pn-sec-sym" aria-hidden="true">${secIconHtml}</span>
        <h2 class="pn-sec-title">${escape(g.title)}</h2>
        <span class="pn-sec-cnt">${g.count}</span>
      </div>
      <div class="pn-list">${body}</div>
    </section>`;
  }

  function cards(doc, groups, t, liveIcons = false) {
    return groups.map(groupSection).map(g =>
      sectionHtml(g, entriesHtml(doc, g, g.entities, t, liveIcons, { current: '' }))).join('');
  }

  function summaryLine(doc, t) {
    const rows = (doc.sections || []).flatMap(g => g.entries || []);
    const buffCnt = rows.filter(e => e.kind === 'buff').length;
    const nerfCnt = rows.filter(e => e.kind === 'nerf').length;
    const newCnt = rows.filter(e => e.kind === 'new').length;
    const secCnt = (doc.sections || []).length;
    return `<div class="pn-summary">
      <span class="pn-sum-item"><span class="pn-dot pn-dot-total" aria-hidden="true"></span><span><strong>${rows.length.toLocaleString()}</strong> ${escape(t.sumChanges)}</span></span>
      <span class="pn-sum-sep" aria-hidden="true">·</span>
      <span class="pn-sum-item pn-sum-buff"><span class="pn-dot pn-dot-buff" aria-hidden="true"></span><span><strong>+${buffCnt.toLocaleString()}</strong> ${escape(t.sumBuffs)}</span></span>
      <span class="pn-sum-sep" aria-hidden="true">·</span>
      <span class="pn-sum-item pn-sum-nerf"><span class="pn-dot pn-dot-nerf" aria-hidden="true"></span><span><strong>−${nerfCnt.toLocaleString()}</strong> ${escape(t.sumNerfs)}</span></span>
      <span class="pn-sum-sep" aria-hidden="true">·</span>
      <span class="pn-sum-item pn-sum-new"><span class="pn-dot pn-dot-new" aria-hidden="true"></span><span><strong>+${newCnt.toLocaleString()}</strong> ${escape(t.sumNew)}</span></span>
      <span class="pn-sum-sep" aria-hidden="true">·</span>
      <span class="pn-sum-item pn-sum-sec"><span class="pn-dot pn-dot-sec" aria-hidden="true"></span><span><strong>${secCnt.toLocaleString()}</strong> ${escape(t.sumSections)}</span></span>
    </div>`;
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

      const downloadLinks = snapshot
        ? `<a class="pn-exp-item" download="patchnotes.md" href="data:text/markdown;charset=utf-8,${encodeURIComponent(doc.markdown || '')}" data-dl="md">${escape(t.download)} .md</a>`
        : ['md', 'html'].map(ext =>
            `<a class="pn-exp-item" download="patchnotes.${ext}" href="${endpoint}&amp;format=${ext}" data-dl="${ext}">${escape(t.download)} .${ext}</a>`
          ).join('');

      const refreshBtnHtml = snapshot
        ? ''
        : `<button type="button" class="btn pn-refresh-btn" data-refresh title="${escape(t.refresh)}" aria-label="${escape(t.refresh)}"><span aria-hidden="true">↻</span> <span>${escape(t.refresh)}</span></button>`;

      const empty = guest && !doc.sections.some(section => section.entries?.length);
      const exportHtml = empty ? '' : `
        <div class="pn-export-wrap">
          <button type="button" class="btn primary pn-export-btn" data-export-toggle aria-expanded="false">${escape(t.exportBtn)}</button>
          <div class="pn-export-menu hidden">
            <button type="button" class="pn-exp-item" data-copy="markdown">${escape(t.discord)}</button>
            <button type="button" class="pn-exp-item" data-copy="text">${escape(t.copy)}</button>
            ${downloadLinks}
          </div>
        </div>`;

      const searchIcon = '<svg class="pn-search-ico" viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><circle cx="8.5" cy="8.5" r="5.5"/><path d="M13 13l4 4" stroke-linecap="round"/></svg>';

      const workspaceHtml = empty || doc.sections.length === 0
        ? `<div class="pn-empty-box"><h3>${escape(t.emptyTitle)}</h3><p>${escape(doc.empty || t.emptySub)}</p></div>`
        : `<div class="pn-toolbar">
            <div class="pn-search-wrap">
              ${searchIcon}
              <input type="search" class="pn-search" data-pn-search placeholder="${escape(t.searchPh)}" aria-label="${escape(t.searchPh)}">
            </div>
            <div class="pn-kind-seg" data-pn-kinds role="group" aria-label="${escape(t.kinds)}"></div>
          </div>
          <div class="pn-filter-status hidden" data-pn-status>
            <output data-pn-match></output>
            <button type="button" class="btn-sm ghost" data-pn-clear>${escape(t.resetFilters)}</button>
          </div>
          <div class="pn-journal">
            <div class="pn-feed" data-pn-content></div>
            <aside class="pn-toc" data-pn-toc-wrap aria-label="${escape(t.tocTitle)}">
              <div class="pn-toc-title">${escape(t.tocTitle)}</div>
              <nav class="pn-toc-list" data-pn-nav></nav>
            </aside>
          </div>`;

      page.innerHTML = `
        <div class="pn-hero">
          <div class="pn-hero-main">
            <h1 class="pn-hero-title">${escape(doc.title)}</h1>
            ${empty ? '' : summaryLine(doc, t)}
          </div>
          <div class="pn-hero-actions">${exportHtml}${refreshBtnHtml}</div>
        </div>
        ${workspaceHtml}`;

      if (!snapshot && guest) request.onDocument?.(root, doc);
      const expWrap = page.querySelector('.pn-export-wrap');
      const expBtn = page.querySelector('[data-export-toggle]');
      const expMenu = page.querySelector('.pn-export-menu');
      const closeMenu = () => {
        expMenu?.classList.add('hidden');
        expBtn?.setAttribute('aria-expanded', 'false');
      };
      if (expBtn && expMenu) {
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
          if (wrap) wrap.replaceChildren(window.bsSprites.glyph(img.dataset.pnFb));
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
            list.insertAdjacentHTML('beforeend', entriesHtml(doc, group, batch, t, !snapshot, lastSubRef));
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
        kindsHost.innerHTML = kindDefs.map(([k, lbl, cnt]) =>
          `<button type="button" class="pn-kind-btn ${activeKind === k ? 'active' : ''}" data-kind-pick="${k}" aria-pressed="${activeKind === k}">
            <span>${escape(lbl)}</span><span class="cnt">${cnt}</span>
          </button>`
        ).join('');
        kindsHost.querySelectorAll('[data-kind-pick]').forEach(btn => {
          btn.onclick = () => { activeKind = btn.dataset.kindPick; renderFilter(); };
        });

        const filteredGroups = activeKind ? filterGroups(searchMatched,
          e => (kinds.includes(e.kind) ? e.kind : 'neutral') === activeKind) : searchMatched;
        const shownCount = filteredGroups.reduce((n, g) => n + g.count, 0);
        const hasFilter = Boolean(q || activeKind);
        statusHost.classList.toggle('hidden', !hasFilter);
        matchEl.textContent = `${t.matched}: ${shownCount}`;

        tocWrap.classList.toggle('hidden', filteredGroups.length === 0);
        navHost.innerHTML = filteredGroups.map(g => {
          const subsHtml = (g.subgroups && g.subgroups.length > 0)
            ? `<div class="pn-toc-subs">${g.subgroups.map(sub =>
                `<button type="button" class="pn-toc-sublink" data-pn-toc-sec="${escape(g.id)}" data-pn-toc-sub="${escape(sub.domId)}">
                  <span class="pn-toc-name">${escape(sub.title)}</span>
                  <span class="pn-toc-cnt">${sub.count}</span>
                </button>`).join('')}</div>`
            : '';
          return `<div class="pn-toc-group">
            <button type="button" class="pn-toc-link" data-pn-toc="${escape(g.id)}">
              <span class="pn-toc-name">${escape(g.title)}</span>
              <span class="pn-toc-cnt">${g.count}</span>
            </button>
            ${subsHtml}
          </div>`;
        }).join('');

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

        contentEl.innerHTML = filteredGroups.length
          ? filteredGroups.map(g => sectionHtml(g, '')).join('')
          : `<div class="pn-empty-box">
              <h3>${escape(t.noneTitle)}</h3>
              <p>${escape(t.none)}</p>
              <button type="button" class="btn u-mt-12" data-pn-empty-reset>${escape(t.resetFilters)}</button>
            </div>`;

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
            entry.querySelector('.pn-changes').insertAdjacentHTML('beforeend', changes(rows.slice(COLLAPSE_LIMIT), t, true));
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
