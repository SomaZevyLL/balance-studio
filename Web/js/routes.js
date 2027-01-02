// Public URLs are independent of the editor/sync keys used by revisions and BS14.
const studioRoutes = (() => {
  const titles = {
    balance: ['Баланс', 'Balance'],
    combat: ['Бой', 'Combat'],
    difficulty: ['Сложность', 'Difficulty'],
    loot: ['Лут', 'Loot'],
    crafting: ['Крафт', 'Crafting'],
    economy: ['Экономика', 'Economy'],
    leagues: ['Лиги', 'Leagues'],
    content: ['Контент', 'Content'],
    campaign: ['QoL', 'QoL'],
    cosmetics: ['Косметика', 'Cosmetics'],
    players: ['Игроки', 'Players'],
    server: ['Сервер', 'Server'],
  };
  const labels = {
    'gems#group': ['Гемы', 'Gems'],
    'uniques#group': ['Уники', 'Uniques'],
    'trees#group': ['Деревья', 'Trees'],
    'gems': ['Редактор', 'Editor'],
    'gems/awakened': ['Пробуждённые', 'Awakened'],
    'uniques': ['Редактор', 'Editor'],
    'uniques/variants': ['Варианты', 'Variants'],
    'trees': ['Персонаж', 'Character'],
    'trees/atlas': ['Атлас', 'Atlas'],
    'trees/breach': ['Разлом', 'Breach'],
    'idols/seeds': ['Вневременные самоцветы', 'Timeless jewels'],
    'difficulty/guard': ['Защита и криты', 'Defences and crits'],
    'difficulty/ailments': ['Состояния', 'Ailments'],
    'difficulty/recovery': ['Восстановление', 'Recovery'],
    'difficulty/charges': ['Заряды', 'Charges'],
    'difficulty/flasks': ['Флаконы', 'Flasks'],
    'gems/skills': ['Навыки и призыв', 'Skills and summons'],
    'difficulty/party': ['Группа', 'Party'],
    'difficulty/formulas': ['Формулы', 'Formulas'],
    'loot': ['Веса и дроп', 'Weights and drops'],
    'loot/exciting': ['Необычные и умный лут', 'Exciting and smart loot'],
    'loot/lootgenerator': ['Генератор', 'Generator'],
    'loot/filter': ['Фильтр', 'Filter'],
    'loot/favoured': ['Области', 'Areas'],
    'loot/cards': ['Карточки', 'Cards'],
    'crafting#group': ['Правила', 'Rules'],
    'crafting/pools#group': ['Пулы и верстак', 'Pools and bench'],
    'crafting/simulator#group': ['Симулятор', 'Simulator'],
    'crafting': ['Ваал', 'Vaal'],
    'crafting/synthesis': ['Синтез', 'Synthesis'],
    'crafting/sockets': ['Гнёзда', 'Sockets'],
    'crafting/currency': ['Валюта', 'Currency'],
    'crafting/maporbs': ['Сферы карт', 'Map orbs'],
    'crafting/pools': ['Источники', 'Sources'],
    'crafting/bench': ['Верстак и Жатва', 'Bench and Harvest'],
    'crafting/simulator': ['Обычный', 'Standard'],
    'crafting/recombinator': ['Recombinator', 'Recombinator'],
    'gamba': ['Сфера удачи', 'Chance'],
    'gamba/ancient': ['Древняя', 'Ancient'],
    'gamba/voidborn': ['Ключ', 'Key'],
    'gamba/stacked': ['Набор', 'Deck'],
    'gamba/valdo': ['Вальдо', 'Valdo'],
    'gamba/faustus': ['Фаустус', 'Faustus'],
    'gamba/recipes': ['Рецепты SSF', 'SSF recipes'],
    'gamba/flows': ['Находки', 'Finds'],
    'gamba/trade': ['Объявления', 'Listings'],
    'gamba/rates': ['Курсы', 'Rates'],
    'idols': ['Идолы', 'Idols'],
    'idols/affliction': ['Affliction и чармы', 'Affliction and charms'],
    'idols/cadiro': ['Cadiro и Fated', 'Cadiro and Fated'],
    'idols/mirage': ['Мираж (Faridun)', 'Mirage (Faridun)'],
    'idols/laborb': ['Сфера Лабиринта', 'Labyrinth Orb'],
    'idols/tattoos': ['Татуировки', 'Tattoos'],
    'idols/paragon': ['Парагон', 'Paragon'],
    'campaign/campaign': ['Акты', 'Acts'],
    'campaign/fastcampaign': ['Ускорение', 'Fast Acts'],
    'campaign/campaign/skip': ['Пропуск', 'Skip'],
    'campaign/progression': ['Прогрессия', 'Progression'],
    'campaign/limits': ['Лимиты и золото', 'Limits and gold'],
    'campaign/qol': ['QoL', 'QoL'],
    'campaign/deposit': ['Тайник и команды', 'Stash and commands'],
    'access#group': ['Доступ', 'Access'],
    'access/stash#group': ['Тайники', 'Stashes'],
    'access/backups#group': ['Резервные копии', 'Backups'],
    'access/history#group': ['История', 'History'],
    'core#group': ['Совместимость', 'Compatibility'],
    'console#group': ['Инструменты', 'Tools'],
    'access': ['Админы и команды', 'Admins and commands'],
    'access/web': ['Портал', 'Portal'],
    'access/connect': ['Подключение', 'Connection'],
    'access/stash': ['Вкладки', 'Tabs'],
    'access/inspect': ['Инспектор', 'Inspector'],
    'access/backups': ['Состояние', 'Status'],
    'access/schedule': ['Расписание', 'Schedule'],
    'access/save-states': ['Снимки', 'Save states'],
  };
  const prefixes = {
    'idols/seeds': 'balance/trees/seeds',
    'gems/skills': 'combat/skills',
    'access/inspect': 'server/stash/inspect',
    'access/stash': 'server/stash',
    'access/backups': 'server/backups',
    'access/schedule': 'server/backups/schedule',
    'access/save-states': 'server/backups/save-states',
    'access/history': 'server/history',
    'idols/paragon': 'content/paragon',
    'campaign/campaign/skip': 'qol/skip',
    'campaign/fastcampaign': 'qol/fastcampaign',
    'campaign/campaign': 'qol/acts',
    campaign: 'qol',
    gems: 'balance/gems', uniques: 'balance/uniques', trees: 'balance/trees',
    idols: 'content', gamba: 'economy', challenges: 'players',
    access: 'server/access', core: 'server/compatibility', console: 'server/tools',
  };
  for (const path of Object.keys(labels)) {
    if (path.startsWith('difficulty/')) prefixes[path] = path.replace('difficulty/', 'combat/');
  }
  const redirects = {
    'campaign/campaign/paragon': 'idols/paragon',
    'campaign/paragon': 'idols/paragon',
    'qol/paragon': 'idols/paragon',
    'content/paragon': 'idols/paragon',
    'campaign/skip': 'campaign/campaign/skip',
    'campaign/campaign/fastcampaign': 'campaign/fastcampaign',
  };
  const defaults = { balance: 'gems', combat: 'difficulty/guard', campaign: 'campaign/campaign', qol: 'campaign/campaign', server: 'access' };
  const inverse = Object.fromEntries(Object.entries(prefixes).map(([key, path]) => [path, key]));
  function translate(path, map) {
    let prefix = path;
    while (prefix) {
      if (Object.hasOwn(map, prefix)) return map[prefix] + path.slice(prefix.length);
      const pos = prefix.lastIndexOf('/');
      if (pos < 0) break;
      prefix = prefix.slice(0, pos);
    }
    return path;
  }
  const canonical = path => translate(translate(path, redirects), prefixes);
  const internal = path => {
    const redirected = translate(path, redirects);
    if (redirected !== path) return redirected;
    return Object.hasOwn(defaults, path) ? defaults[path] : translate(path, inverse);
  };
  const page = path => {
    const first = canonical(path).split('/')[0];
    return first === 'qol' ? 'campaign' : first;
  };
  const branch = path => {
    const [tab, sub] = path.split('/');
    if (path === 'idols/seeds') return 'trees';
    if (tab === 'crafting') {
      if (sub === 'bench' || sub === 'pools') return 'crafting/pools';
      if (sub === 'simulator' || sub === 'recombinator') return 'crafting/simulator';
    }
    if (tab === 'access') {
      if (sub === 'stash' || sub === 'inspect') return 'access/stash';
      if (sub === 'backups' || sub === 'schedule' || sub === 'save-states') return 'access/backups';
      if (sub === 'history') return path;
    }
    return tab;
  };
  const pathFor = view => {
    const entry = typeof BS14 !== 'undefined' && BS14.byId(view);
    if (entry) return entry.tab + '/' + entry.key;
    return ({ faustus: 'gamba/faustus', awakened: 'gems/awakened', exciting: 'loot/exciting', filter: 'loot/filter',
      lootgenerator: 'loot/lootgenerator', affliction: 'idols/affliction', cadiro: 'idols/cadiro',
      mirage: 'idols/mirage', laborb: 'idols/laborb', paragon: 'idols/paragon', qol: 'campaign/qol', campaign: 'campaign/campaign' })[view] || view;
  };
  function label(button) {
    const path = button.dataset.route;
    const grouped = button.parentElement.dataset.level === '2'
      || (!button.parentElement.dataset.branch && !!button.closest('section[data-page]')?.querySelector('nav[data-branch]'));
    return labels[path + (grouped ? '#group' : '')];
  }
  return { titles, labels, canonical, internal, page, branch, pathFor, label };
})();
