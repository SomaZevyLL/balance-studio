const CORE_I18N = {
  ru: {
    title: 'Совместимость LocalExile и проверка билда', check: 'Проверка билда', content: 'Готовность контента',
    quick: 'Быстрый поиск по английскому названию', prompt: 'Компоненты билда — класс, восхождение, скиллы, саппорты, уники и механики',
    hint: 'Английские названия через запятую или с новой строки. До 64 компонентов по 120 символов.',
    run: 'Проверить билд', search: 'Найти', updated: 'Документы обновлены', loading: 'Загрузка…', retry: 'Обновить',
    clear: 'Очистить',
    pobTitle: 'Проверка по коду Path of Building',
    pobHint: 'Вставьте код экспорта PoB или XML. Проверка выполняется на вашем сервере.',
    pobPh: 'Вставьте код экспорта PoB или <PathOfBuilding> XML...',
    pobRun: 'Проверить билд',
    pobEmpty: 'Вставьте код экспорта PoB или XML-текст билда.',
    pobLinkHint: 'Обнаружена ссылка pobb.in — портал не обращается к внешним сайтам. Скопируйте сам код экспорта из Path of Building (Export → Share → Copy Code) и вставьте его сюда.',
    pobUrlHint: 'Портал не загружает внешние ссылки. Скопируйте сам код экспорта из Path of Building и вставьте его сюда.',
    pobTooLarge: 'Код PoB или XML превышает допустимый размер (лимит 256 КБ кода / 4 МБ XML).',
    pobInvalid: 'Не удалось распознать код PoB: проверьте, что вставлен полный base64-код или корректный XML.',
    pobNoTerms: 'В коде PoB не найдено ни одного класса, камня или уника для проверки.',
    pobParsed: (n, cls) => `Извлечено компонентов: ${n}${cls ? ' (' + cls + ')' : ''}.`,
    ladderLoaded: (name, lvl, cls, n) => `Билд из ладдера: ${name} (ур. ${lvl}, ${cls}) · компонентов: ${n}`,
    ladderNotFound: 'Не удалось загрузить билд персонажа из ладдера.',
    sumTitle: 'Итоги проверки:',
    sumBsMods: n => `Правок Balance Studio: ${n}`,
    bsModPrefix: 'Balance Studio: ',
    empty: 'Документы LocalExile не найдены.', error: 'Не удалось получить данные.', none: 'Нет совпадений',
    note: 'Оценка по документации ядра и активным правкам Balance Studio. Проверяйте контекст цитат для отдельных эффектов.',
    unique: 'Особая механика не подтверждена. У 85–90% уникальных предметов могут работать только базовые характеристики.',
    works: 'Работает', partial: 'Частично', missing: 'Не работает', broken: 'Не работает', unknown: 'Нет данных',
    unverified_unique: 'Уник не подтверждён', all: 'Все статусы', categories: 'Все категории', act: 'Акт', details: 'Заметки и известные проблемы',
    quotes: 'Цитаты', showing: n => `Показано: ${n}`, termsLabel: 'Список компонентов',
    mods: 'Моды',
    modsChecked: (n, total) => 'Реестр ID · сопоставлено ' + n + ' из ' + total,
    modsClean: 'По известным ID пересечений не найдено.',
    modsUnknown: 'Загруженные ID вне реестра',
    modsLastRead: 'Последнее успешное чтение',
    modsReadFail: 'Список прочитать не удалось. Данные могут быть неполными или устаревшими.',
    modsNone: 'Список загруженных сторонних модов пуст.',
    modsDetectedTitle: 'Загруженные моды из базы совместимости',
    modsRegistryTitle: 'Справочник модов сообщества',
    modsSearch: 'Фильтр по ID мода…',
    modsAllSev: 'Все уровни',
    modsLoaded: 'Загружен',
    modsNotLoaded: 'Не загружен',
    modsActiveSub: 'Активно:',
    modsPeer: 'Вместе с:',
    modsSev: { conflict: 'Конфликт', partial: 'Частичное пересечение', info: 'Инфо' },
    modsCats: { leagues: 'Лиги', loot: 'Лут', items: 'Предметы', cosmetics: 'Косметика', economy: 'Экономика', qol: 'QoL', campaign: 'Кампания', crafting: 'Крафт', other: 'Прочее' },
    modsSubs: {
      skipCampaign: 'Пропуск кампании',
      difficulty: 'Сложность',
      ladder: 'Рейтинг',
      gemBalance: 'Баланс камней',
      chatHub: 'Маршрут чата',
      currencyExchange: 'Биржа Фаустуса',
      smartIdentify: 'Умное опознание',
      breachTree: 'Дерево Разлома',
      deathRecap: 'Отчёт о смерти',
      autoFlask: 'Автофлаконы', equipmentLevel: 'Уровень экипировки', uniqueTracker: 'Коллекция уникальных предметов',
      pickupValue: 'Цена при подборе', bonusCurrency: 'Дополнительная валюта', campaignMaps: 'Карты кампании', groundTools: 'Предметы на земле',
      autoLevelGems: 'Прокачка камней',
      autoOpenCampaignDoors: 'Открытие дверей',
      affixTierWindow: 'Окно тиров',
      fullStackDrops: 'Полные стопки',
      antiClutterMerge: 'Объединение стопок',
      v14Progression: 'Развитие',
      v14Skills: 'Стоимость умений',
      v14Sockets: 'Настройки гнёзд',
      backpack: 'Рюкзак',
      nobleBlood: 'Штраф Noble Blood',
      ring3: 'Третье кольцо',
      questGems: 'Квестовые камни',
      killCounter: 'Счётчик убийств',
      characterModel: 'Модель персонажа',
      perfectRolls: 'Максимальные значения',
      dropSockets: 'Гнёзда при выпадении',
      lootWeights: 'Веса лута', exciting: 'Exciting', wellRolled: 'Well-Rolled', cosmetics: 'Cosmetics', pets: 'Питомцы', idols: 'Идолы', affliction: 'Affliction', fastCampaign: 'Быстрая кампания', vaalGems: 'Vaal-камни', craftingBenchUnlock: 'Рецепты верстака', classicHarvest: 'Классический Harvest', atlasTree: 'Дерево Атласа', passiveTrees: 'Деревья пассивок', naturalMapTierDrops: 'Дроп карт +1/+2' },
    verdictGroups: { broken: 'Не работает / Сломано', partial: 'Частично', unverified_unique: 'Уники без подтверждения', unknown: 'Нет данных', works: 'Работает' },
    groups: { campaign: 'Кампания', labyrinth: 'Лабиринты', atlas: 'Атлас', bosses: 'Пиннакл-боссы', leagues: 'Лиги', combat: 'Боёвка и классы', items: 'Крафт и предметы' },
    loot: 'Дроп',
    names: {
      passiveTree: 'Дерево пассивных навыков', masteries: 'Мастерства', ascendancy: 'Выбор восхождения',
      projectileHeight: 'Высота появления снарядов', clusters: 'Кластерные самоцветы', timeless: 'Вневременные самоцветы',
      radius: 'Уникальные самоцветы с радиусом', uniqueMechanics: 'Особые свойства большинства уников',
      atlasPassives: 'Пассивные навыки Атласа', portalLabels: 'Подписи порталов', labEnchants: 'Зачарования обуви',
      labEssences: 'Эссенции Жестокого лабиринта', 'Monster kills': 'Убийства монстров', 'Heist missions': 'Контракты Heist',
      'Over-level penalty': 'Штраф за превышение уровня', 'Chests in Ruthless': 'Сундуки в Беспощадном режиме',
      gems: 'Камни', 'skills-and-combat': 'Умения и бой', progression: 'Развитие персонажа', monsters: 'Монстры', 'items-and-crafting': 'Предметы и крафт', 'unique-jewels': 'Уникальные самоцветы', 'loot-parity-checklist': 'Дроп', Labyrinth: 'Labyrinth', Atlas: 'Атлас' }
  },
  en: {
    title: 'LocalExile compatibility and build check', check: 'Build check', content: 'Content readiness',
    quick: 'Quick search by English name', prompt: 'Build components — class, ascendancy, skills, supports, uniques and mechanics',
    hint: 'Separate English names with commas or new lines. Up to 64 components, 120 characters each.',
    run: 'Check build', search: 'Search', updated: 'Documents updated', loading: 'Loading…', retry: 'Refresh',
    clear: 'Clear',
    pobTitle: 'Path of Building Code Check',
    pobHint: 'Paste a PoB export code or XML. Your server checks the build.',
    pobPh: 'Paste PoB export code or <PathOfBuilding> XML...',
    pobRun: 'Check build',
    pobEmpty: 'Paste a PoB export code or build XML first.',
    pobLinkHint: 'Detected a pobb.in link — this portal makes no external internet requests. Copy the raw export code from Path of Building (Export → Share → Copy Code) and paste it here.',
    pobUrlHint: 'This portal does not fetch external URLs. Copy the raw export code from Path of Building and paste it here.',
    pobTooLarge: 'PoB code or XML exceeds the allowed size limit (256 KB code / 4 MB XML).',
    pobInvalid: 'Could not decode PoB code: verify the full base64 string or valid XML was pasted.',
    pobNoTerms: 'No class, skill gems, or uniques were found in the PoB build.',
    pobParsed: (n, cls) => `Extracted ${n} component(s)${cls ? ' (' + cls + ')' : ''}.`,
    ladderLoaded: (name, lvl, cls, n) => `Ladder build: ${name} (Lv ${lvl}, ${cls}) · ${n} component(s)`,
    ladderNotFound: 'Could not load character build from the ladder.',
    sumTitle: 'Build check summary:',
    sumBsMods: n => `Balance Studio overrides: ${n}`,
    bsModPrefix: 'Balance Studio: ',
    empty: 'LocalExile documents not found.', error: 'Could not load data.', none: 'No matches',
    note: 'Estimates based on core documentation and active Balance Studio overrides. Check excerpts for details on specific effects and drops.',
    unique: 'Special mechanics are unverified. About 85–90% of uniques may only apply base stats.',
    works: 'Works', partial: 'Partial', missing: 'Not working', broken: 'Broken', unknown: 'Unknown',
    unverified_unique: 'Unverified unique', all: 'All statuses', categories: 'All categories', act: 'Act', details: 'Notes and known issues',
    quotes: 'Excerpts', showing: n => `Showing: ${n}`, termsLabel: 'Component list',
    mods: 'Mods',
    modsChecked: (n, total) => 'ID registry · matched ' + n + ' of ' + total,
    modsClean: 'No overlaps found for the known IDs.',
    modsUnknown: 'Loaded IDs outside the registry',
    modsLastRead: 'Last successful read',
    modsReadFail: 'Could not read the list. Results may be incomplete or out of date.',
    modsNone: 'No third-party mods are loaded.',
    modsDetectedTitle: 'Loaded mods in compatibility database',
    modsRegistryTitle: 'Community mod reference',
    modsSearch: 'Filter by mod ID…',
    modsAllSev: 'All severities',
    modsLoaded: 'Loaded',
    modsNotLoaded: 'Not loaded',
    modsActiveSub: 'Active:',
    modsPeer: 'Paired with:',
    modsSev: { conflict: 'Conflict', partial: 'Partial overlap', info: 'Info' },
    modsCats: { leagues: 'Leagues', loot: 'Loot', items: 'Items', cosmetics: 'Cosmetics', economy: 'Economy', qol: 'QoL', campaign: 'Campaign', crafting: 'Crafting', other: 'Other' },
    modsSubs: {
      skipCampaign: 'Skip Campaign',
      difficulty: 'Difficulty',
      ladder: 'Ladder',
      gemBalance: 'Gem balance',
      chatHub: 'Chat Hub',
      currencyExchange: 'Faustus exchange',
      smartIdentify: 'Smart Identify',
      breachTree: 'Breach tree',
      deathRecap: 'Death recap',
      autoFlask: 'AutoFlask', equipmentLevel: 'Equipment level', uniqueTracker: 'Unique collection',
      pickupValue: 'Pickup value', bonusCurrency: 'Bonus currency', campaignMaps: 'Campaign maps', groundTools: 'Ground items',
      autoLevelGems: 'Gem levelling',
      autoOpenCampaignDoors: 'Automatic doors',
      affixTierWindow: 'Affix tier window',
      fullStackDrops: 'Full stacks',
      antiClutterMerge: 'Stack merging',
      v14Progression: 'Progression',
      v14Skills: 'Skill costs',
      v14Sockets: 'Socket settings',
      backpack: 'Backpack',
      nobleBlood: 'Noble Blood penalty',
      ring3: 'Third ring',
      questGems: 'Quest gems',
      killCounter: 'Kill counter',
      characterModel: 'Character model',
      perfectRolls: 'Perfect rolls',
      dropSockets: 'Drop sockets',
      lootWeights: 'Loot weights', exciting: 'Exciting', wellRolled: 'Well-Rolled', cosmetics: 'Cosmetics', pets: 'Pets', idols: 'Idols', affliction: 'Affliction', fastCampaign: 'Fast Campaign', vaalGems: 'Vaal gems', craftingBenchUnlock: 'Bench recipes', classicHarvest: 'Classic Harvest', atlasTree: 'Atlas Tree', passiveTrees: 'Passive Trees', naturalMapTierDrops: 'Map tier drops +1/+2' },
    verdictGroups: { broken: 'Not working / Broken', partial: 'Partial', unverified_unique: 'Unverified uniques', unknown: 'Unknown', works: 'Works' },
    groups: { campaign: 'Campaign', labyrinth: 'Labyrinths', atlas: 'Atlas', bosses: 'Pinnacle bosses', leagues: 'Leagues', combat: 'Combat and classes', items: 'Crafting and items' },
    loot: 'Loot',
    names: {
      passiveTree: 'Passive skill tree', masteries: 'Passive masteries', ascendancy: 'Ascendancy selection',
      projectileHeight: 'Projectile spawn height', clusters: 'Cluster jewels', timeless: 'Timeless jewels',
      radius: 'Radius unique jewels', uniqueMechanics: 'Special modifiers on most uniques',
      atlasPassives: 'Atlas passives', portalLabels: 'Map device portal labels', labEnchants: 'Boot enchantments',
      labEssences: 'Cruel Labyrinth essences', 'Monster kills': 'Monster kills', 'Heist missions': 'Heist missions',
      'Over-level penalty': 'Over-level penalty', 'Chests in Ruthless': 'Chests in Ruthless',
      gems: 'Gems', 'skills-and-combat': 'Skills and combat', progression: 'Progression', monsters: 'Monsters', 'items-and-crafting': 'Items and crafting', 'unique-jewels': 'Unique jewels', 'loot-parity-checklist': 'Loot', Labyrinth: 'Labyrinth', Atlas: 'Atlas' }
  }
};

const corePanel = (() => {
  const POB_MAX_INPUT = 262144;
  const POB_MAX_XML_BYTES = 4 * 1024 * 1024;
  const CORE_VIEWS = ['check', 'content', 'mods'];
  const coreStorageKey = () => document.getElementById('studioHeader') ? 'bs_admin_subtabs' : 'bs_portal_subtabs';
  let coreInitialized = false;
  let revision, view = 'check', quick = '', build = '', pobCode = '', category = '', status = '', modsSev = '', modsQuery = '', results = [], generation = 0;
  let pendingCharacter = null, buildMeta = null, portalSummary = null, lastEdited = 'terms';
  const termIcons = new Map();

  const coreSvg = body => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;
  const CORE_SVG = {
    search: coreSvg('<circle cx="11" cy="11" r="7"/><path d="M20 20l-3.5-3.5"/>'),
    unique: coreSvg('<path d="M12 3l6 4.5v5c0 4.5-2.6 7.5-6 8.5-3.4-1-6-4-6-8.5v-5z"/><path d="M9 11l3 3 3-3"/>'),
    gem: coreSvg('<polygon points="6 4 18 4 21 9 12 20 3 9"/><path d="M3 9h18M9 4l3 16 3-16"/>'),
    class: coreSvg('<circle cx="12" cy="8" r="4"/><path d="M5 20c0-3.5 3.1-6 7-6s7 2.5 7 6"/>'),
    mechanic: coreSvg('<circle cx="12" cy="12" r="8"/><path d="M12 8v8M8 12h8"/>'),
    campaign: coreSvg('<circle cx="12" cy="12" r="8"/><circle cx="12" cy="12" r="2.5"/><path d="M12 4v3M12 17v3M4 12h3M17 12h3"/>'),
    labyrinth: coreSvg('<rect x="4" y="4" width="16" height="16" rx="2"/><path d="M9 4v6h6M4 14h8v6M15 10v5h5"/>'),
    atlas: coreSvg('<polygon points="3 6 9 3 15 6 21 3 21 18 15 21 9 18 3 21"/><line x1="9" y1="3" x2="9" y2="18"/><line x1="15" y1="6" x2="15" y2="21"/>'),
    bosses: coreSvg('<path d="M12 3l3 5 5 1-3.5 4 1 5.5-5.5-2.5-5.5 2.5 1-5.5L4 9l5-1z"/>'),
    leagues: coreSvg('<circle cx="12" cy="12" r="9"/><polygon points="12 6 14 10 18 12 14 14 12 18 10 14 6 12 10 10"/>'),
    combat: coreSvg('<path d="M14.5 4.5l5 5L8 21H3v-5z"/><path d="M5.5 4.5l5 5M14 14l5 5"/>'),
    items: coreSvg('<path d="M4 9h16l-2 4h-4l1 5H9l1-5H6z"/><path d="M7 18h10"/>'),
  };

  function cleanDocText(text) {
    return String(text || '')
      .replace(/Â§/g, '§')
      .replace(/â€“/g, '–')
      .replace(/â€”/g, '—')
      .replace(/â€¦/g, '…')
      .replace(/â€™/g, '’')
      .replace(/â€œ/g, '“')
      .replace(/â€\u009d/g, '”')
      .replace(/â†’/g, '→')
      .replace(/Â·/g, '·')
      .replace(/Â\u00a0/g, ' ');
  }

  function formatDocBadge(note, d) {
    const src = String(note.source || '');
    const slug = src.replace(/^(?:status|roadmap|docs\/game)\//, '').replace(/\.md$/i, '');
    const docLabel = d.names[slug] || slug.replace(/-/g, ' ').replace(/\b\w/g, c => c.toUpperCase());
    const sec = cleanDocText(note.section || '').trim();
    const parts = [docLabel];
    if (sec && sec.toLowerCase() !== slug.toLowerCase()) parts.push(sec);
    if (note.line) parts.push('§' + note.line);
    return parts.join(' · ');
  }

  function setTermIcon(name, kind, art) {
    const k = String(name || '').trim().toLowerCase();
    if (!k) return;
    const prev = termIcons.get(k) || {};
    termIcons.set(k, {
      kind: kind || prev.kind || 'mechanic',
      art: art || prev.art || '',
    });
  }

  function collectSummaryIcons(summary) {
    if (!summary) return;
    for (const g of (summary.gems || [])) setTermIcon(g.name, 'gem', g.iconArt);
    for (const g of (summary.awakened?.gems || [])) setTermIcon(g.name, 'gem', g.iconArt);
    for (const u of (summary.uniques || [])) setTermIcon(u.name, 'unique', u.iconArt);
    for (const u of (summary.idols?.uniqueIdols || [])) setTermIcon(u.name, 'unique', u.iconArt);
    for (const u of (summary.loot?.uniqueWeights || [])) setTermIcon(u.name, 'unique', u.iconArt);
  }

  function createTermIconEl(term, verdict) {
    const info = termIcons.get(String(term || '').trim().toLowerCase());
    const kind = info?.kind || (verdict === 'unverified_unique' ? 'unique' : 'mechanic');
    const wrap = document.createElement('span');
    wrap.className = `core-icon core-ico-${kind}`;
    wrap.setAttribute('aria-hidden', 'true');
    if (info?.art) {
      const img = document.createElement('img');
      img.className = 'core-icon-img';
      img.width = 32;
      img.height = 32;
      img.loading = 'lazy';
      img.decoding = 'async';
      img.alt = '';
      img.src = window.bsSprites.url(info.art);
      img.onerror = () => { wrap.innerHTML = CORE_SVG[kind] || CORE_SVG.mechanic; };
      wrap.append(img);
    } else {
      wrap.innerHTML = CORE_SVG[kind] || CORE_SVG.mechanic;
    }
    return wrap;
  }

  function dedupeTerms(rawList, limit = 64) {
    const out = [];
    const seen = new Set();
    for (const raw of rawList) {
      const s = String(raw || '').replace(/[\r\n,]+/g, ' ').replace(/\s+/g, ' ').trim();
      if (!s || s.length > 120) continue;
      const key = s.toLowerCase();
      if (seen.has(key)) continue;
      seen.add(key);
      out.push(s);
      if (out.length >= limit) break;
    }
    return out;
  }

  async function decompressWithCap(bytes, format) {
    const ds = new DecompressionStream(format);
    const writer = ds.writable.getWriter();
    const reader = ds.readable.getReader();
    const writePromise = (async () => {
      try { await writer.write(bytes); await writer.close(); } catch {}
    })();
    const chunks = [];
    let total = 0;
    try {
      while (true) {
        const { done, value } = await reader.read();
        if (done) break;
        total += value.byteLength;
        if (total > POB_MAX_XML_BYTES) {
          try { await reader.cancel(); } catch {}
          const err = new Error('xml_too_large');
          err.code = 'xml_too_large';
          throw err;
        }
        chunks.push(value);
      }
    } finally {
      await writePromise;
    }
    const merged = new Uint8Array(total);
    let offset = 0;
    for (const chunk of chunks) {
      merged.set(chunk, offset);
      offset += chunk.byteLength;
    }
    return new TextDecoder('utf-8', { fatal: false }).decode(merged);
  }

  function parsePobItemBlock(text) {
    const lines = String(text || '').split(/\r?\n/).map(l => l.trim()).filter(Boolean);
    if (!lines.length) return { rarity: '', name: '', baseLine: '', hasCluster: false, hasTimeless: false };
    let rarityIdx = -1;
    let rarity = '';
    for (let i = 0; i < Math.min(lines.length, 4); i++) {
      const m = /^Rarity:\s*(.+)$/i.exec(lines[i]);
      if (m) {
        rarityIdx = i;
        rarity = m[1].trim().toUpperCase();
        break;
      }
    }
    const body = lines.slice(rarityIdx >= 0 ? rarityIdx + 1 : 0).filter(l =>
      !/^(Unique ID:|Item Level:|Quality:|LevelReq:|Sockets:|Variant:|Selected Variant:|Has Alt Variant|Prefix:|Suffix:|League:|Implicits:|Corrupted|Synthesised|Mirrored|Split|Fractured Item|\{)/i.test(l));
    const joined = lines.join('\n');
    const hasCluster = /Cluster Jewel/i.test(joined);
    const hasTimeless = /Timeless Jewel|Glorious Vanity|Lethal Pride|Militant Faith|Brutal Restraint|Elegant Hubris/i.test(joined);
    return { rarity, name: body[0] || '', baseLine: body[1] || body[0] || '', hasCluster, hasTimeless };
  }

  function extractTermsFromPobXml(xmlText) {
    if (!xmlText || xmlText.length > POB_MAX_XML_BYTES) return { error: 'too_large' };
    const doc = new DOMParser().parseFromString(xmlText, 'text/xml');
    if (doc.querySelector('parsererror') || doc.documentElement?.nodeName !== 'PathOfBuilding') {
      return { error: 'invalid' };
    }
    const buildEl = doc.querySelector('PathOfBuilding > Build');
    const className = (buildEl?.getAttribute('className') || '').trim();
    const ascNameRaw = (buildEl?.getAttribute('ascendClassName') || '').trim();
    const ascName = ascNameRaw && ascNameRaw.toLowerCase() !== 'none' ? ascNameRaw : '';
    const mainGroupIdx = Number(buildEl?.getAttribute('mainSocketGroup') || '1') || 1;

    const terms = [];
    if (ascName) { terms.push(ascName); setTermIcon(ascName, 'class', ''); }
    else if (className) { terms.push(className); setTermIcon(className, 'class', ''); }

    const itemsRoot = doc.querySelector('PathOfBuilding > Items');
    const activeItemSetId = itemsRoot?.getAttribute('activeItemSet') || '1';
    const activeItemSet = itemsRoot?.querySelector(`ItemSet[id="${CSS?.escape ? CSS.escape(activeItemSetId) : activeItemSetId}"]`)
      || itemsRoot?.querySelector('ItemSet');
    const activeIds = new Set();
    if (activeItemSet) {
      activeItemSet.querySelectorAll('Slot[itemId]').forEach(s => {
        const id = s.getAttribute('itemId');
        if (id) activeIds.add(id);
      });
    }
    let anyCluster = false, anyTimeless = false;
    const itemEls = [...(itemsRoot?.querySelectorAll('Item') || [])];
    const orderedItems = activeIds.size > 0
      ? itemEls.filter(el => activeIds.has(el.getAttribute('id') || ''))
      : itemEls;
    const uniques = [];
    for (const el of orderedItems) {
      const info = parsePobItemBlock(el.textContent || '');
      if (info.hasCluster) anyCluster = true;
      if (info.hasTimeless) anyTimeless = true;
      if ((info.rarity === 'UNIQUE' || info.rarity === 'RELIC') && info.name) {
        uniques.push(info.name);
      }
    }
    for (const u of uniques) { terms.push(u); setTermIcon(u, 'unique', ''); }

    const skillsRoot = doc.querySelector('PathOfBuilding > Skills');
    const activeSkillSetId = skillsRoot?.getAttribute('activeSkillSet') || '1';
    const activeSkillSet = skillsRoot?.querySelector(`SkillSet[id="${CSS?.escape ? CSS.escape(activeSkillSetId) : activeSkillSetId}"]`)
      || skillsRoot?.querySelector('SkillSet')
      || skillsRoot;
    const skillGroups = [...(activeSkillSet?.querySelectorAll('Skill') || [])];
    const orderedGroups = [];
    if (mainGroupIdx >= 1 && mainGroupIdx <= skillGroups.length) {
      orderedGroups.push(skillGroups[mainGroupIdx - 1]);
    }
    for (let i = 0; i < skillGroups.length; i++) {
      if (i !== mainGroupIdx - 1) orderedGroups.push(skillGroups[i]);
    }
    for (const sg of orderedGroups) {
      if (sg.getAttribute('enabled') === 'false') continue;
      for (const gemEl of sg.querySelectorAll('Gem')) {
        if (gemEl.getAttribute('enabled') === 'false') continue;
        const gName = (gemEl.getAttribute('nameSpec') || '').trim();
        if (gName) { terms.push(gName); setTermIcon(gName, 'gem', ''); }
      }
    }

    if (anyCluster) terms.push('Cluster jewels');
    if (anyTimeless) terms.push('Timeless jewels');

    const deduped = dedupeTerms(terms, 64);
    if (!deduped.length) return { error: 'no_terms' };
    return {
      terms: deduped,
      meta: {
        className,
        ascendancy: ascName || className,
        uniquesCount: uniques.length,
        totalExtracted: deduped.length,
      },
    };
  }

  async function decodePobInput(rawInput) {
    const trimmed = String(rawInput || '').trim();
    if (!trimmed) return { error: 'empty' };
    if (/https?:\/\/(?:www\.)?pobb\.in\/|^(?:www\.)?pobb\.in\//i.test(trimmed)) return { error: 'pobbin' };
    if (/^https?:\/\//i.test(trimmed)) return { error: 'url' };
    if (trimmed.length > POB_MAX_INPUT) return { error: 'too_large' };
    if (trimmed.startsWith('<')) return extractTermsFromPobXml(trimmed);

    const compact = trimmed.replace(/\s+/g, '');
    let b64 = compact.replace(/-/g, '+').replace(/_/g, '/');
    while (b64.length % 4 !== 0) b64 += '=';
    if (!/^[A-Za-z0-9+/]+={0,2}$/.test(b64)) return { error: 'invalid' };

    let bytes;
    try {
      const bin = atob(b64);
      bytes = new Uint8Array(bin.length);
      for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
    } catch {
      return { error: 'invalid' };
    }

    let xmlText = '';
    try {
      xmlText = await decompressWithCap(bytes, 'deflate');
    } catch (e) {
      if (e?.code === 'xml_too_large') return { error: 'too_large' };
      try {
        xmlText = await decompressWithCap(bytes, 'deflate-raw');
      } catch (e2) {
        return { error: e2?.code === 'xml_too_large' ? 'too_large' : 'invalid' };
      }
    }
    return extractTermsFromPobXml(xmlText);
  }

  function extractTermsFromLadderBuild(b) {
    if (!b) return [];
    const list = [];
    if (b.ascendancyName) { list.push(b.ascendancyName); setTermIcon(b.ascendancyName, 'class', ''); }
    else if (b.className) { list.push(b.className); setTermIcon(b.className, 'class', ''); }
    if (b.mainSkill) { list.push(b.mainSkill); setTermIcon(b.mainSkill, 'gem', ''); }

    let hasCluster = (b.passives?.clusterCount || 0) > 0;
    for (const it of (b.equipment || [])) {
      if (String(it.rarity || '').toLowerCase() === 'unique' && it.name) {
        list.push(it.name);
        setTermIcon(it.name, 'unique', it.iconArt);
      }
      if (/Cluster Jewel/i.test(it.baseName || '')) hasCluster = true;
    }
    for (const grp of (b.skillGroups || [])) {
      for (const g of (grp.gems || [])) {
        if (g.name) {
          list.push(g.name);
          setTermIcon(g.name, 'gem', g.iconArt);
        }
      }
    }
    for (const ks of (b.passives?.keystones || [])) {
      if (ks.name) { list.push(ks.name); setTermIcon(ks.name, 'mechanic', ''); }
    }
    if (hasCluster) list.push('Cluster jewels');
    if ((b.passives?.masteryCount || 0) > 0) list.push('Passive masteries');
    if ((b.passives?.atlasAllocatedCount || 0) > 0) list.push('Atlas passives');
    return dedupeTerms(list, 64);
  }

  function describeBalanceOverrides(term, summary, language) {
    if (!summary) return [];
    const k = String(term || '').trim().toLowerCase();
    if (!k) return [];
    const ru = language === 'ru';
    const notes = [];

    const gem = (summary.gems || []).find(g => (g.name || '').toLowerCase() === k);
    if (gem?.override) {
      const o = gem.override;
      const parts = [];
      if (o.damagePct) parts.push((ru ? 'Урон ' : 'Dmg ') + (o.damagePct > 0 ? '+' : '') + o.damagePct + '%');
      if (o.speedPct) parts.push((ru ? 'Скор. ' : 'Spd ') + (o.speedPct > 0 ? '+' : '') + o.speedPct + '%');
      if (o.aoePct) parts.push('AoE ' + (o.aoePct > 0 ? '+' : '') + o.aoePct + '%');
      if (o.bonusLevel) parts.push((ru ? 'Ур. ' : 'Lvl ') + (o.bonusLevel > 0 ? '+' : '') + o.bonusLevel);
      if (o.bonusQuality) parts.push((ru ? 'Кач. ' : 'Qual ') + (o.bonusQuality > 0 ? '+' : '') + o.bonusQuality + '%');
      if (o.effectStrengthPct) parts.push((ru ? 'Эфф. ' : 'Effect ') + (o.effectStrengthPct > 0 ? '+' : '') + o.effectStrengthPct + '%');
      const statCnt = o.statOverrides ? Object.keys(o.statOverrides).length : 0;
      if (statCnt) parts.push(ru ? `статов: ${statCnt}` : `stats: ${statCnt}`);
      notes.push(parts.length ? parts.join(', ') : (ru ? 'камень изменён' : 'gem modified'));
    }

    const awk = (summary.awakened?.gems || []).find(g => (g.name || '').toLowerCase() === k);
    if (awk) {
      notes.push(!awk.enabled ? (ru ? 'Awakened: выключен в дропе' : 'Awakened: drop disabled') : `Awakened weight ×${awk.weight}`);
    }

    const uniq = (summary.uniques || []).find(u => (u.name || '').toLowerCase() === k)
      || (summary.idols?.uniqueIdols || []).find(u => (u.name || '').toLowerCase() === k);
    if (uniq) {
      const cnt = uniq.modCount ?? ((uniq.implicits?.length || 0) + (uniq.explicits?.length || 0));
      const lvlStr = uniq.requiredLevel != null ? (ru ? `ур. ${uniq.requiredLevel}` : `req lvl ${uniq.requiredLevel}`) : '';
      const modStr = cnt ? (ru ? `модов изм.: ${cnt}` : `mods changed: ${cnt}`) : '';
      notes.push([lvlStr, modStr].filter(Boolean).join(', ') || (ru ? 'уник изменён' : 'unique modified'));
    }

    const uw = (summary.loot?.uniqueWeights || []).find(u => (u.name || '').toLowerCase() === k);
    if (uw?.weights?.globalFactor != null) {
      notes.push((ru ? 'Вес дропа ' : 'Drop weight ') + (uw.weights.globalFactor === 0
        ? (ru ? 'Выкл (→ редкий)' : 'Off (→ rare)') : '×' + uw.weights.globalFactor));
    }

    if (k.includes('atlas') && summary.idols?.enabled) {
      notes.push(ru ? `Идолы Атласа (дроп ×${summary.idols.dropRate})` : `Atlas Idols (drop ×${summary.idols.dropRate})`);
    }
    if (k.includes('affliction') && summary.affliction?.config?.enabled) {
      notes.push(ru ? 'Affliction (TWWT/Charms) активен' : 'Affliction (TWWT/Charms) active');
    }
    return notes;
  }

  function mount(host, language, request, signal) {
    if (!coreInitialized) {
      coreInitialized = true;
      const savedView = typeof bsStorage !== 'undefined' ? bsStorage.getSubtab(coreStorageKey(), 'core') : null;
      if (savedView && CORE_VIEWS.includes(savedView)) view = savedView;
    }
    const d = CORE_I18N[language] || CORE_I18N.ru;
    const token = ++generation;
    let cards = [], serial = 0, overview, summary, modsReq, modsReport;
    host.innerHTML = `<div class="core-panel">
      <div class="core-hero">
        <div class="core-hero-main">
          <h3 class="core-hero-title">${d.title}</h3>
          <div class="core-hero-sub">
            <small data-stamp>${d.loading}</small>
            <span class="core-sep" aria-hidden="true">·</span>
            <span>${d.note}</span>
          </div>
        </div>
        <div class="core-hero-actions">
          <div class="core-seg" role="group" aria-label="${d.title}">
            <button type="button" class="core-seg-btn" data-core="check">${d.check}</button>
            <button type="button" class="core-seg-btn" data-core="content">${d.content}</button>
            <button type="button" class="core-seg-btn" data-core="mods">${d.mods}</button>
          </div>
          <button type="button" class="btn-sm" data-refresh>${d.retry}</button>
        </div>
      </div>
      <div data-build>
        <div class="core-workbench">
          <div class="core-wb-grid">
            <div class="core-wb-col">
              <div class="core-wb-head">
                <strong>${d.pobTitle}</strong>
                <small>${d.pobHint}</small>
              </div>
              <textarea data-pob-input rows="4" maxlength="${POB_MAX_INPUT}" placeholder="${d.pobPh}" aria-label="${d.pobTitle}"></textarea>
            </div>
            <div class="core-wb-col">
              <form class="core-quick-form">
                <div class="core-search-wrap">
                  ${CORE_SVG.search}
                  <input type="search" maxlength="120" required placeholder="${d.quick}" aria-label="${d.quick}">
                </div>
                <button type="submit" class="btn">${d.search}</button>
              </form>
              <label class="core-field-lbl">
                <span>${d.prompt}</span>
                <textarea data-terms rows="3" maxlength="8192" placeholder="Vaal Cleave, The Whispering Ice"></textarea>
              </label>
            </div>
          </div>
          <div class="core-wb-footer">
            <div class="core-wb-meta">
              <div class="core-pob-status" data-pob-status aria-live="polite"></div>
              <small class="core-wb-hint">${d.hint}</small>
            </div>
            <div class="core-wb-actions">
              <button type="button" class="btn-sm ghost" data-pob-clear>${d.clear}</button>
              <button type="button" class="btn primary" data-run data-pob-run>${d.run}</button>
            </div>
          </div>
        </div>
        <div class="core-summary hidden" data-summary aria-live="polite"></div>
        <div class="core-reports" aria-live="polite" data-reports></div>
      </div>
      <div data-ready>
        <div class="core-ready-bar">
          <select data-ready-cat aria-label="${d.categories}"><option value="">${d.categories}</option></select>
          <select data-ready-status aria-label="${d.all}"><option value="">${d.all}</option></select>
          <span class="core-ready-count" data-ready-count></span>
        </div>
        <div class="core-registry" data-cards></div>
      </div>
      <div data-mods>
        <div class="core-summary hidden" data-mods-summary aria-live="polite"></div>
        <div class="core-ready-bar">
          <div class="core-search-wrap">
            ${CORE_SVG.search}
            <input type="search" data-mods-search maxlength="120" placeholder="${d.modsSearch}" aria-label="${d.modsSearch}">
          </div>
          <select data-mods-sev aria-label="${d.modsAllSev}"><option value="">${d.modsAllSev}</option></select>
          <span class="core-ready-count" data-mods-count></span>
        </div>
        <div class="core-registry" data-mods-list></div>
      </div></div>`;
    const root = host.firstElementChild;
    const find = selector => root.querySelector(selector);
    const groups = find('[data-ready-cat]'), states = find('[data-ready-status]');
    const readyCount = find('[data-ready-count]');
    const reports = find('[data-reports]'), grid = find('[data-cards]'), summaryEl = find('[data-summary]');
    const modsSummaryEl = find('[data-mods-summary]'), modsListEl = find('[data-mods-list]');
    const modsSearchEl = find('[data-mods-search]'), modsSevEl = find('[data-mods-sev]'), modsCountEl = find('[data-mods-count]');
    const input = find('input'), area = find('[data-terms]'), pobArea = find('[data-pob-input]'), pobStatus = find('[data-pob-status]');
    const current = () => token === generation && root.isConnected && !signal?.aborted;
    if (host.id === 'panelCore') window.bsLiveOps?.(root, language, request, signal);
    function add(parent, tag, text, cls) {
      const node = document.createElement(tag);
      if (cls) node.className = cls;
      if (text !== undefined && text !== null) node.textContent = text;
      parent.append(node);
      return node;
    }
    function appendDocLinks(details, notes) {
      for (const n of notes) {
        const row = add(details, 'div', null, 'core-quote-row');
        const st = add(row, 'span', d[n.status] || n.status, 'core-status-pill');
        st.dataset.state = n.status;
        add(row, 'span', cleanDocText(n.excerpt), 'core-quote-text');
        const source = add(row, 'details', null, 'core-src');
        add(source, 'summary', formatDocBadge(n, d), 'core-src-badge');
        add(source, 'code', 'Agents/' + n.source + (n.line ? '#L' + n.line : ''), 'core-src-path');
      }
    }
    function buildEntry(parent, r, bsOverrides, openByDefault) {
      const state = r.verdict;
      const box = add(parent, 'article', null, 'core-entry');
      box.dataset.state = state;
      box.append(createTermIconEl(r.term, state));
      const body = add(box, 'div', null, 'core-entry-body');
      const top = add(body, 'div', null, 'core-entry-top');
      add(top, 'h4', r.term, 'core-entry-title');
      const pill = add(top, 'span', d[state] || state, 'core-status-pill');
      pill.dataset.state = state;
      if (bsOverrides.length) {
        add(top, 'span', d.bsModPrefix + bsOverrides.join(' · '), 'core-bs-badge');
      }
      const notes = r.warnings || [];
      let leadText = '';
      if (state === 'unverified_unique') leadText = d.unique;
      else if (state === 'unknown') leadText = d.none;
      else if (notes.length) leadText = cleanDocText(notes[0].excerpt);
      if (leadText) add(body, 'p', leadText, 'core-entry-lead');
      if (notes.length) {
        const details = add(body, 'details', null, 'core-quotes');
        details.open = openByDefault;
        add(details, 'summary', `${d.quotes} (${notes.length})`);
        appendDocLinks(details, notes);
      }
    }
    function renderSummaryBanner() {
      summaryEl.replaceChildren();
      if (!results.length) {
        summaryEl.classList.add('hidden');
        return;
      }
      summaryEl.classList.remove('hidden');
      const counts = { works: 0, partial: 0, broken: 0, unverified_unique: 0, unknown: 0 };
      let bsCount = 0;
      for (const r of results) {
        const k = r.verdict === 'missing' ? 'broken' : r.verdict;
        if (counts[k] !== undefined) counts[k]++;
        if (describeBalanceOverrides(r.term, portalSummary, language).length) bsCount++;
      }
      if (buildMeta?.source === 'ladder') {
        add(summaryEl, 'strong', d.ladderLoaded(buildMeta.name, buildMeta.level, buildMeta.ascendancy, results.length), 'core-sum-title core-sum-accent');
      } else if (buildMeta?.source === 'pob') {
        add(summaryEl, 'strong', d.pobParsed(results.length, buildMeta.ascendancy), 'core-sum-title core-sum-accent');
      } else {
        add(summaryEl, 'strong', d.sumTitle, 'core-sum-title');
      }
      for (const k of ['broken', 'partial', 'unverified_unique', 'unknown', 'works']) {
        if (!counts[k]) continue;
        const b = add(summaryEl, 'span', `${d[k]}: ${counts[k]}`, 'core-sum-pill');
        b.dataset.state = k;
      }
      if (bsCount > 0) {
        add(summaryEl, 'span', d.sumBsMods(bsCount), 'core-sum-pill core-sum-bs');
      }
    }
    function renderResults() {
      renderSummaryBanner();
      reports.replaceChildren();
      if (!results.length) return;
      const groupsMap = new Map([
        ['broken', []],
        ['partial', []],
        ['unverified_unique', []],
        ['unknown', []],
        ['works', []],
      ]);
      for (const r of results) {
        const key = r.verdict === 'missing' ? 'broken' : (groupsMap.has(r.verdict) ? r.verdict : 'unknown');
        groupsMap.get(key).push(r);
      }
      const compactAutoOpen = results.length <= 3;
      for (const [grpKey, list] of groupsMap) {
        if (!list.length) continue;
        const sec = add(reports, 'section', null, 'core-vgroup');
        sec.dataset.vgroup = grpKey;
        const head = add(sec, 'div', null, 'core-vgroup-head');
        const dot = add(head, 'span', null, 'core-vdot');
        dot.dataset.state = grpKey;
        add(head, 'h4', d.verdictGroups[grpKey] || d[grpKey], 'core-vgroup-title');
        add(head, 'span', String(list.length), 'core-vgroup-cnt');
        const jlist = add(sec, 'div', null, 'core-jlist');
        const openDefault = compactAutoOpen && grpKey !== 'works';
        for (const r of list) {
          const bsNotes = describeBalanceOverrides(r.term, portalSummary, language);
          buildEntry(jlist, r, bsNotes, openDefault);
        }
      }
    }
    function filter() {
      grid.replaceChildren();
      const filtered = cards.filter(c => (!category || c.category === category) && (!status || c.status === status));
      if (readyCount) readyCount.textContent = d.showing(filtered.length);
      if (!filtered.length) {
        add(grid, 'div', d.none, 'core-empty-msg');
        return;
      }
      const byCat = new Map();
      for (const catKey of Object.keys(d.groups)) byCat.set(catKey, []);
      for (const c of filtered) {
        if (!byCat.has(c.category)) byCat.set(c.category, []);
        byCat.get(c.category).push(c);
      }
      for (const [catKey, list] of byCat) {
        if (!list.length) continue;
        const sec = add(grid, 'section', null, 'core-reg-group');
        const head = add(sec, 'div', null, 'core-reg-head');
        const icoWrap = add(head, 'span', null, 'core-reg-cat-ico');
        icoWrap.setAttribute('aria-hidden', 'true');
        icoWrap.innerHTML = CORE_SVG[catKey] || CORE_SVG.mechanic;
        add(head, 'h4', d.groups[catKey] || catKey, 'core-reg-cat-title');
        add(head, 'span', String(list.length), 'core-vgroup-cnt');
        const rlist = add(sec, 'div', null, 'core-reg-list');
        for (const c of list) {
          const key = c.name.replace(/^loot:/, '');
          const name = c.category === 'campaign' ? d.act + ' ' + key :
            (key !== c.name ? d.loot + ' · ' : '') + (d.names[key] || key);
          const row = add(rlist, 'article', null, 'core-reg-row');
          row.dataset.state = c.status;
          const main = add(row, 'div', null, 'core-reg-main');
          const rowIco = add(main, 'span', null, 'core-reg-row-ico');
          rowIco.setAttribute('aria-hidden', 'true');
          rowIco.innerHTML = CORE_SVG[c.category] || CORE_SVG.mechanic;
          add(main, 'span', name, 'core-reg-name');
          const pill = add(main, 'span', d[c.status] || c.status, 'core-status-pill');
          pill.dataset.state = c.status;
          if (c.notes && c.notes.length) {
            const details = add(row, 'details', null, 'core-reg-details');
            add(details, 'summary', d.details + ' (' + (c.total > c.notes.length ? c.notes.length + '/' : '') + c.total + ')');
            details.ontoggle = () => {
              if (!details.open || !current()) return;
              details.ontoggle = null;
              appendDocLinks(details, c.notes);
            };
          }
        }
      }
    }
    function ensureSummary() {
      if (!summary) {
        summary = request('/api/portal/summary?view=compatibility', { cache:'no-store', signal }).then(res => {
          if (!current()) return;
          portalSummary = res.ok ? res.data : null;
          if (portalSummary) collectSummaryIcons(portalSummary);
        }).finally(() => { summary = null; });
      }
      return summary;
    }
    async function check(text, opts = {}) {
      const id = ++serial;
      if (!opts.keepMeta) buildMeta = null;
      const terms = text.split(/[,\r\n]/).map(x => x.trim()).filter(Boolean);
      results = [];
      if (!terms.length || terms.length > 64 || terms.some(x => x.length > 120)) {
        renderSummaryBanner();
        reports.textContent = d.hint;
        return;
      }
      renderSummaryBanner();
      reports.textContent = d.loading;
      const [, res] = await Promise.all([
        ensureSummary(),
        request('/api/core-status/check-build', { method: 'POST', body: text }),
      ]);
      if (!current() || id !== serial) return;
      if (!res.ok) { reports.textContent = d.error; return; }
      revision = res.data.updatedUtc;
      results = res.data.results;
      renderResults();
    }
    async function runPobCheck() {
      pobStatus.className = 'core-pob-status';
      pobStatus.textContent = '';
      const parsed = await decodePobInput(pobArea.value);
      if (!current()) return;
      if (parsed.error) {
        if (parsed.error === 'pobbin') {
          pobStatus.className = 'core-pob-status warn';
          pobStatus.textContent = d.pobLinkHint;
        } else if (parsed.error === 'url') {
          pobStatus.className = 'core-pob-status warn';
          pobStatus.textContent = d.pobUrlHint;
        } else if (parsed.error === 'empty') {
          pobStatus.className = 'core-pob-status warn';
          pobStatus.textContent = d.pobEmpty;
        } else if (parsed.error === 'too_large') {
          pobStatus.className = 'core-pob-status err';
          pobStatus.textContent = d.pobTooLarge;
        } else if (parsed.error === 'no_terms') {
          pobStatus.className = 'core-pob-status warn';
          pobStatus.textContent = d.pobNoTerms;
        } else {
          pobStatus.className = 'core-pob-status err';
          pobStatus.textContent = d.pobInvalid;
        }
        return;
      }
      pobStatus.className = 'core-pob-status ok';
      pobStatus.textContent = d.pobParsed(parsed.terms.length, parsed.meta.ascendancy);
      build = parsed.terms.join(', ');
      area.value = build;
      buildMeta = { source: 'pob', ...parsed.meta };
      await check(build, { keepMeta: true });
    }
    async function runLadderCharacterCheck(charName, snapId = 'live') {
      const id = ++serial;
      pobStatus.className = 'core-pob-status';
      pobStatus.textContent = '';
      reports.textContent = d.loading;
      const params = new URLSearchParams({ name: charName, snapshot: snapId || 'live' });
      const res = await request('/api/portal/ladder/character?' + params.toString(), { cache: 'no-store' });
      if (!current() || id !== serial) return;
      if (!res?.ok || !res.data?.found || !res.data?.build) {
        reports.textContent = d.ladderNotFound;
        return;
      }
      const b = res.data.build;
      if (res.data.mainSkillIcon && b.mainSkill) setTermIcon(b.mainSkill, 'gem', res.data.mainSkillIcon);
      const terms = extractTermsFromLadderBuild(b);
      build = terms.join(', ');
      area.value = build;
      lastEdited = 'terms';
      buildMeta = {
        source: 'ladder',
        name: b.name,
        level: b.level,
        ascendancy: b.ascendancyName || b.className || '',
      };
      await check(build, { keepMeta: true });
    }
    const stamp = find('[data-stamp]');
    async function loadRegistry() {
      if (!overview) overview = request('/api/core-status/overview', { cache:'no-store', signal });
      const res = await overview;
      if (!current() || view !== 'content') return;
      stamp.textContent = !res.ok ? d.error : !res.data.files ? d.empty :
        d.updated + ' · ' + new Date(res.data.updatedUtc).toLocaleString(language);
      if (!res.ok) { overview = null; return; }
      if (revision !== res.data.updatedUtc && results.length) {
        results = [];
        renderResults();
      }
      cards = res.data.cards || [];
      filter();
    }
    function renderModRows(parent, titleText, items, showLoadedBadge) {
      if (!items.length) return;
      const sec = add(parent, 'section', null, 'core-reg-group');
      const head = add(sec, 'div', null, 'core-reg-head');
      const icoWrap = add(head, 'span', null, 'core-reg-cat-ico');
      icoWrap.setAttribute('aria-hidden', 'true');
      icoWrap.innerHTML = CORE_SVG.mechanic;
      add(head, 'h4', titleText, 'core-reg-cat-title');
      add(head, 'span', String(items.length), 'core-vgroup-cnt');
      const list = add(sec, 'div', null, 'core-reg-list');
      for (const item of items) {
        const stateKey = item.severity === 'conflict' ? 'broken' : item.severity === 'partial' ? 'partial' : 'unknown';
        const row = add(list, 'article', null, 'core-reg-row core-mod-row');
        row.dataset.state = stateKey;
        const main = add(row, 'div', null, 'core-reg-main');
        add(main, 'code', item.modId, 'core-mod-id');
        add(main, 'span', d.modsCats[item.category] || item.category, 'core-mod-cat');
        if (showLoadedBadge) {
          add(main, 'span', item.loaded ? d.modsLoaded : d.modsNotLoaded, item.loaded ? 'core-mod-loaded' : 'core-mod-ref');
        }
        const pill = add(main, 'span', d.modsSev[item.severity] || item.severity, 'core-status-pill');
        pill.dataset.state = stateKey;
        const msg = language === 'ru' ? item.messageRu : item.messageEn;
        add(row, 'p', msg, 'core-mod-msg');
        const tags = [];
        if (item.subsystemActive && Array.isArray(item.subsystems) && item.subsystems.length) {
          tags.push(d.modsActiveSub + ' ' + item.subsystems.map(s => d.modsSubs[s] || s).join(', '));
        }
        if (item.peerConflict && Array.isArray(item.peerMods) && item.peerMods.length) {
          tags.push(d.modsPeer + ' ' + item.peerMods.join(', '));
        }
        if (tags.length) add(row, 'div', tags.join(' · '), 'core-mod-meta');
      }
    }
    function renderMods() {
      modsSummaryEl.replaceChildren();
      modsListEl.replaceChildren();
      if (!modsReport) {
        modsSummaryEl.classList.add('hidden');
        modsCountEl.textContent = '';
        return;
      }
      modsSummaryEl.classList.remove('hidden');
      const detected = modsReport.detected || [];
      const registry = modsReport.registry || [];
      const loaded = modsReport.loadedMods || [];
      const unknown = modsReport.unknownModIds || loaded.filter(id => !detected.some(m => m.modId.toLowerCase() === id.toLowerCase()));
      const matched = Math.max(0, loaded.length - unknown.length);
      add(modsSummaryEl, 'span', d.modsChecked(matched, loaded.length), 'core-sum-pill');
      const date = modsReport.lastSuccessUtc ? new Date(modsReport.lastSuccessUtc) : null;
      const last = date && Number.isFinite(date.getTime()) ? date.toLocaleString(language === 'ru' ? 'ru-RU' : 'en-GB') : '—';
      add(modsSummaryEl, 'span', d.modsLastRead + ' · ' + last, 'core-sum-pill');
      if (modsReport.readFailed) add(modsSummaryEl, 'span', d.modsReadFail, 'core-sum-pill').dataset.state = 'broken';
      else if (!loaded.length) add(modsSummaryEl, 'span', d.modsNone, 'core-sum-pill');
      if (unknown.length) {
        const names = add(modsSummaryEl, 'span', d.modsUnknown + ' · ' + unknown.join(', '), 'core-sum-pill');
        names.dataset.state = 'partial';
      }
      if (matched && !unknown.length && !modsReport.readFailed && date && modsReport.conflictCount === 0 && modsReport.partialCount === 0) {
        add(modsSummaryEl, 'span', d.modsClean, 'core-sum-pill core-mod-clean');
      } else {
        for (const [sev, cnt, stateKey] of [
          ['conflict', modsReport.conflictCount, 'broken'],
          ['partial', modsReport.partialCount, 'partial'],
          ['info', modsReport.infoCount, 'unknown'],
        ]) {
          if (!cnt) continue;
          const b = add(modsSummaryEl, 'span', `${d.modsSev[sev]}: ${cnt}`, 'core-sum-pill');
          b.dataset.state = stateKey;
        }
      }
      const q = modsQuery.trim().toLowerCase();
      const match = item => (!modsSev || item.severity === modsSev)
        && (!q || String(item.modId || '').toLowerCase().includes(q)
          || String(language === 'ru' ? item.messageRu : item.messageEn).toLowerCase().includes(q));
      const detFiltered = detected.filter(match);
      const regFiltered = registry.filter(match);
      modsCountEl.textContent = d.showing(regFiltered.length);
      if (detFiltered.length) renderModRows(modsListEl, d.modsDetectedTitle, detFiltered, false);
      if (regFiltered.length) renderModRows(modsListEl, d.modsRegistryTitle, regFiltered, true);
      else if (!detFiltered.length) add(modsListEl, 'div', d.none, 'core-empty-msg');
    }
    async function loadMods() {
      if (!modsReq) {
        modsListEl.textContent = d.loading;
        modsReq = request('/api/core-status/mods', { cache: 'no-store', signal });
      }
      const pending = modsReq;
      const res = await pending;
      if (pending !== modsReq) return;
      modsReq = null;
      if (!current() || view !== 'mods') return;
      if (!res.ok) {
        if (modsReport) {
          modsReport = { ...modsReport, readFailed: true };
          renderMods();
        } else {
          modsSummaryEl.classList.add('hidden');
          modsListEl.textContent = d.error;
        }
        return;
      }
      modsReport = res.data;
      renderMods();
    }
    function select(next, persist = true) {
      view = CORE_VIEWS.includes(next) ? next : 'check';
      if (persist && typeof bsStorage !== 'undefined') bsStorage.setSubtab(coreStorageKey(), 'core', view);
      for (const btn of root.querySelectorAll('[data-core]')) {
        btn.classList.toggle('active', view === btn.dataset.core);
        btn.setAttribute('aria-pressed', String(view === btn.dataset.core));
        btn.onclick = () => select(btn.dataset.core, true);
      }
      find('[data-build]').hidden = view !== 'check';
      find('[data-ready]').hidden = view !== 'content';
      find('[data-mods]').hidden = view !== 'mods';
      stamp.hidden = stamp.nextElementSibling.hidden = view !== 'content';
      if (view === 'content' && !grid.childElementCount) loadRegistry();
      if (view === 'mods') loadMods();
    }
    for (const [key, label] of Object.entries(d.groups)) groups.add(new Option(label, key));
    for (const key of ['works', 'partial', 'missing']) states.add(new Option(d[key], key));
    for (const key of ['conflict', 'partial', 'info']) modsSevEl.add(new Option(d.modsSev[key], key));
    groups.value = category;
    states.value = status;
    modsSevEl.value = modsSev;
    modsSearchEl.value = modsQuery;
    groups.onchange = () => { category = groups.value; filter(); };
    states.onchange = () => { status = states.value; filter(); };
    modsSevEl.onchange = () => { modsSev = modsSevEl.value; renderMods(); };
    modsSearchEl.oninput = () => { modsQuery = modsSearchEl.value; renderMods(); };
    input.value = quick;
    area.value = build;
    pobArea.value = pobCode;
    input.oninput = () => { quick = input.value; };
    area.oninput = () => { build = area.value; lastEdited = 'terms'; };
    pobArea.oninput = () => { pobCode = pobArea.value; lastEdited = 'pob'; };
    find('form').onsubmit = e => { e.preventDefault(); check(input.value); };
    find('[data-run]').onclick = () => {
      if (pobArea.value.trim() && (lastEdited === 'pob' || !area.value.trim())) {
        runPobCheck();
      } else if (area.value.trim()) {
        pobStatus.className = 'core-pob-status';
        pobStatus.textContent = '';
        check(area.value);
      } else {
        pobStatus.className = 'core-pob-status warn';
        pobStatus.textContent = d.pobEmpty;
      }
    };
    find('[data-pob-clear]').onclick = () => {
      pobCode = '';
      build = '';
      pobArea.value = '';
      area.value = '';
      lastEdited = 'terms';
      buildMeta = null;
      results = [];
      pobStatus.className = 'core-pob-status';
      pobStatus.textContent = '';
      renderResults();
    };
    find('[data-refresh]').onclick = () => {
      results = [];
      buildMeta = portalSummary = modsReport = modsReq = null;
      if (request.refresh) request.refresh();
      else mount(host, language, request, signal);
    };
    renderResults();
    select(view, false);
    if (pendingCharacter) {
      const target = pendingCharacter;
      pendingCharacter = null;
      select('check', true);
      runLadderCharacterCheck(target.name, target.snapshot);
    }
  }
  mount.setView = (next, persist = false) => {
    if (!CORE_VIEWS.includes(next)) return;
    view = next;
    coreInitialized = true;
    if (persist && typeof bsStorage !== 'undefined') bsStorage.setSubtab(coreStorageKey(), 'core', next);
  };
  mount.queueCharacterCheck = (name, snapshot = 'live') => {
    pendingCharacter = name ? { name, snapshot: snapshot || 'live' } : null;
    view = 'check';
    coreInitialized = true;
    if (typeof bsStorage !== 'undefined') bsStorage.setSubtab(coreStorageKey(), 'core', 'check');
    buildMeta = null;
    results = [];
  };
  mount.decodePobCode = decodePobInput;
  mount.extractLadderTerms = extractTermsFromLadderBuild;
  return mount;
})();
