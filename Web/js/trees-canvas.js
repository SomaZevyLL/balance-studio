'use strict';

const TREE_I18N = {
  ru: {
    breach: 'Разлом', breachBranches: 'Ветки Разлома', branchNames: ['Снаряжение', 'Валюта', 'Уники', 'Разное'],
    breachSettings: 'Настройки Разлома', points: 'Очки', nodeCount: 'узлов', power: 'Сила узлов', rewards: 'Награды',
    enabled: 'Включено', enabler: 'Переключатель', lockout: 'Блокировка', protected: 'Защита от множителя',
    rewardFields: ['Мин. аффиксов', 'Макс. тир', 'Доп. Divine', 'Редкий → уник, %', 'Foulborn, %'],
    breachNote: 'Сервер применяет изменения сразу; клиент игры всегда показывает ванильные тексты узлов (актуальные значения видны в патчноуте и гостевом портале). Раздел «Награды» действует при выпадении предметов у дерева в Монастыре.',
    powerNote: 'Множитель «Сила узлов (×N)» применяется только к неизменённым узлам — ручные правки узлов имеют приоритет (переключатели и блокировки не масштабируются).',
    ignoredCoreBadge: 'Ядро LocalExile пока игнорирует этот стат',
    displayOnlyBadge: 'Только текст (не влияет на механику)',
    displayManaHint: 'display_mana_cost_reduction_% не снижает стоимость маны — используйте base_mana_cost_-%.',
    displayGrantedSkillHint: 'local_display_* — только описание: правка не меняет уровень даруемого умения (GrantedEffectsPerLevel).',
    displayGenericHint: 'Стат display_* / local_display_* служит только текстом и не читается ядром LocalExile.',
    capSocketsBranch: (sum, over) => over > 0 ? `Потолок ядра: Lucky Sockets ≤ 80 · сумма ветки ${sum} (обрезается ${over})` : `Потолок ядра: Lucky Sockets ≤ 80 на ветку (сумма: ${sum})`,
    capIlvl: 'Потолок ядра: ilvl ≤ 86',
    capDivine: 'Потолок ядра: Extra Divine ≤ 10',
    capLucky: 'Потолок ядра: Lucky Rolls ≤ 5',
    capMutCur: 'Потолок ядра: мутация валюты ≤ 65%',
    capMutUniq: 'Потолок ядра: Foulborn-мутация ≤ 95%',
    limits: 'Пределы ядра', chances: 'мутация / валюта', sockets: 'гнёзда',
    rewardNote: '0 отключает лимит. Аффиксы ограничены базой предмета. Foulborn −1 оставляет исходный шанс, 0 отключает мутации. Количество и веса выпадения самих Wombgifts настраиваются в «Лиговые механики» → Разлом.',
    semantic: 'Цвета категорий', socket: 'Гнездо', gate: 'Врата', womb: 'Корень',
    breachStartNote: 'Корневой узел ветки Дерева Генезиса. Соединяется с фиолетовым сокетом (Womb) и задаёт основание ветки.',
    breachWombNote: 'Фиолетовый сокет ветки (Womb) Дерева Генезиса. В игре сюда помещается Wombgift. Изменяются очки ветки и 98 пассивных узлов.',
    breachOptionNote: 'Бесплатный вариант выбора (MultipleChoiceOption) вокруг ключевого узла ветки. Показан для цельной карты дерева; редактируются 98 платных узлов.',
    overlay: 'Персонаж', off: 'Нет', overlap: 'Только затронутые у этого персонажа', build: 'Билд',
    export: 'Экспорт JSON', small: 'Малый', notable: 'Значимый', keystone: 'Ключевой', emblem: 'Мастерство',
    keys: '/ — поиск · F — вписать · [ ] — результаты · Esc — снять выбор',
    character: 'Персонаж и Восхождения', atlas: 'Атлас', branch: 'К ветке…', atlasGroups: 'Группы Атласа',
    ascendancies: 'Восхождения', descendancies: 'Вторые Восхождения', fit: 'Вписать', zoomIn: 'Приблизить', zoomOut: 'Отдалить',
    search: 'Название, ID или характеристика', prev: 'Назад', next: 'Далее', only: 'Только изменённые',
    changes: 'Изменения', empty: 'В этом дереве пока нет изменений.', modified: 'Изменено', zero: 'Обнулено',
    inspect: 'Сведения об узле', select: 'Выберите узел на дереве или найдите его через поиск.',
    controls: 'Колесо мыши меняет масштаб. Перетащите полотно, чтобы переместиться.',
    panMap: 'Перемещать карту', scrollPage: 'Прокручивать страницу',
    wheelHint: 'Клик по графу или Ctrl+колесо — масштаб',
    before: 'Было', after: 'Стало', none: 'Нет характеристик', loading: 'Загрузка дерева…',
    failed: 'Не удалось загрузить дерево.', retry: 'Повторить', effect: 'Эффект',
    note: 'Клиент игры показывает исходные описания. Сервер применяет изменения сразу, для Атласа — на новых картах.',
    mastery: 'Изменения эффекта мастерства действуют во всех группах, где он выбран.'
  },
  en: {
    breach: 'Breach', breachBranches: 'Breach branches', branchNames: ['Equipment', 'Currency', 'Uniques', 'Misc'],
    breachSettings: 'Breach settings', points: 'Points', nodeCount: 'nodes', power: 'Node power', rewards: 'Rewards',
    enabled: 'Enabled', enabler: 'Enabler', lockout: 'Lockout', protected: 'Protected from scaling',
    rewardFields: ['Min affixes', 'Max tier', 'Extra Divine rolls', 'Rare → unique, %', 'Foulborn, %'],
    breachNote: 'Changes apply immediately on the server; the game client always shows vanilla node tooltips (live values appear in Patch Notes and the Guest Portal). Rewards tuning applies when items drop at the tree in the Monastery.',
    powerNote: 'Node power (×N) applies only to unmodified nodes — manual node overrides take priority (boolean enablers and lockouts are never scaled).',
    ignoredCoreBadge: 'LocalExile core currently ignores this stat',
    displayOnlyBadge: 'Display-only (does not affect mechanics)',
    displayManaHint: 'display_mana_cost_reduction_% does not reduce mana cost — use base_mana_cost_-% instead.',
    displayGrantedSkillHint: 'local_display_* is display-only: editing it does not change the granted skill level (GrantedEffectsPerLevel).',
    displayGenericHint: 'This display_* / local_display_* stat is tooltip-only and not read by LocalExile core.',
    capSocketsBranch: (sum, over) => over > 0 ? `Core cap: Lucky Sockets ≤ 80 · branch sum ${sum} (${over} clamped)` : `Core cap: Lucky Sockets ≤ 80 per branch (sum: ${sum})`,
    capIlvl: 'Core cap: ilvl ≤ 86',
    capDivine: 'Core cap: Extra Divine ≤ 10',
    capLucky: 'Core cap: Lucky Rolls ≤ 5',
    capMutCur: 'Core cap: mutated currency ≤ 65%',
    capMutUniq: 'Core cap: Foulborn mutation ≤ 95%',
    limits: 'Server limits', chances: 'mutation / currency', sockets: 'sockets',
    rewardNote: '0 disables the limit. Affixes depend on the base. Foulborn −1 keeps the original chance, 0 disables mutations. Wombgift drop quantity and type weights are configured in League Mechanics → Breach.',
    semantic: 'Semantic Colors', socket: 'Jewel Socket', gate: 'Gateway', womb: 'Root',
    breachStartNote: 'Root anchor for this Genesis Tree branch. Connects directly into its purple Womb socket.',
    breachWombNote: 'Purple Genesis Tree Womb socket. Holds the matching Wombgift in-game. Tune branch points and the 98 passive nodes.',
    breachOptionNote: 'Free multiple-choice option petal around a branch choice notable. Shown for full tree fidelity; edit the 98 point-costing nodes.',
    overlay: 'Character Overlay', off: 'None', overlap: 'Only modified nodes in this build', build: 'Build',
    export: 'Export JSON', small: 'Small', notable: 'Notable', keystone: 'Keystone', emblem: 'Mastery',
    keys: '/ Search · F Fit · [ ] Results · Esc Clear selection',
    character: 'Character & Ascendancies', atlas: 'Atlas', branch: 'Jump to branch…', atlasGroups: 'Atlas groups',
    ascendancies: 'Ascendancies', descendancies: 'Descendancies', fit: 'Fit', zoomIn: 'Zoom in', zoomOut: 'Zoom out',
    search: 'Name, ID or stat', prev: 'Previous', next: 'Next', only: 'Modified only',
    changes: 'Changes', empty: 'No changes in this tree yet.', modified: 'Modified', zero: 'Zeroed',
    inspect: 'Node inspector', select: 'Select a node on the tree or find it using search.',
    controls: 'Scroll to zoom. Drag the canvas to pan.',
    panMap: 'Pan map', scrollPage: 'Scroll page',
    wheelHint: 'Click graph or Ctrl+scroll to zoom',
    before: 'Before', after: 'After', none: 'No stats', loading: 'Loading tree…',
    failed: 'Could not load the tree.', retry: 'Retry', effect: 'Effect',
    note: 'The game client shows original descriptions. The server applies changes immediately, or on new maps for the Atlas.',
    mastery: 'Changes to a mastery effect apply to every group where it is selected.'
  }
};

const BREACH_IGNORED_CORE_STATS = new Set([
  'brequel_currency_fruit_can_create_graft_currency',
  'brequel_currency_fruit_graft_currency_chance_+%',
  'brequel_equipment_fruit_weapon_chance_+%',
  'brequel_equipment_fruit_1h_weapon_chance_+%',
  'brequel_equipment_fruit_2h_weapon_chance_+%',
  'brequel_equipment_fruit_ranged_weapon_chance_+%',
  'brequel_equipment_fruit_quiver_chance_+%'
]);

const CORE_USED_DISPLAY_TREE_STATS = new Set([
  'display_additive_damage_modifiers_in_large_radius_of_non_unique_jewels_instead_apply_to_fire_damage',
  'display_can_take_character_start_point',
  'display_notable_atlas_passives_grant_nothing',
  'display_passives_in_large_radius_of_non_unique_jewels_grant_additional_strength',
  'display_small_atlas_passives_grant_nothing',
  'local_display_enemies_killed_nearby_count_as_being_killed_by_you',
  'local_display_gain_power_charge_on_spending_mana',
  'local_display_inflict_barnacles_on_nearby_enemies_every_second',
  'local_display_nearby_enemies_are_blinded',
  'local_display_nearby_enemies_are_chilled',
  'local_display_nearby_enemies_have_fire_exposure',
  'local_display_nearby_enemies_have_malediction',
  'local_display_nearby_enemy_life_reserved_by_stat_%',
  'local_display_nearby_enemy_no_chaos_damage_resistance',
  'local_display_trigger_brine_rot_aura_on_gain_skill',
  'local_display_trigger_level_X_assassins_mark_when_you_critically_hit_rare_or_unique_enemy_with_attacks',
  'local_display_trigger_level_x_summon_spectral_tiger_on_crit'
]);

function isTreeDisplayOnlyStat(statId) {
  return typeof statId === 'string'
    && (statId.startsWith('display_') || statId.startsWith('local_display_'))
    && !CORE_USED_DISPLAY_TREE_STATS.has(statId);
}

const mountTrees = (() => {
  const graphs = new Map();
  const cell = 240;
  const radii = { normal: 15, notable: 27, keystone: 43, mastery: 29, jewel: 25,
    classStart: 34, ascendancyStart: 33, breachStart: 38, breachWomb: 58, breachOption: 16 };
  const minimum = { normal: 1, notable: 2.2, keystone: 4.6, mastery: 2, jewel: 2,
    classStart: 3, ascendancyStart: 3, breachStart: 5.5, breachWomb: 9, breachOption: 3 };
  const breachMinimum = { normal: 3.4, notable: 5.2, breachStart: 6, breachWomb: 10, breachOption: 3.2 };
  const breachAnchors = [
    { x: -1240, y: -2370 }, // 0 Equipment (top-left canopy)
    { x: 980, y: 155 },     // 1 Currency (bottom-right)
    { x: 1280, y: -2150 },  // 2 Uniques (top-right canopy)
    { x: -1330, y: 735 }    // 3 Misc (bottom-left root)
  ];
  const breachTones = ['steel', 'blight', 'breach', 'harvest'];
  const circle = 2 * Math.PI;
  const title = n => n.name || n.id || '#' + n.graphId;
  const statText = s => s.text || s.statId.replaceAll('_', ' ') + ' ' + (s.value ?? '…');
  const lines = stats => [...new Set(stats.map(statText))];
  const cellKey = (x, y) => x + ',' + y;
  const escape = value => String(value).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');

  function bounds(nodes) {
    const xs = nodes.map(n => n.x), ys = nodes.map(n => n.y);
    const x = Math.min(...xs), y = Math.min(...ys);
    const w = Math.max(...xs) - x, h = Math.max(...ys) - y;
    return { x: x + w / 2, y: y + h / 2, w: w + 240, h: h + 240 };
  }

  // Reserve a title strip above each group, including at overview scale.
  function layoutIslands(data, nodes, groups, islands) {
    const main = bounds(nodes.filter(n => n.ascendancyKey == null && n.descendancyKey == null));
    const gap = 360, header = 640;
    for (const [type, field] of [['ascendancies', 'ascendancyKey'], ['descendancies', 'descendancyKey']]) {
      for (const item of data[type]) {
        const members = data.nodes.filter(n => n[field] === item.key);
        const box = bounds(members);
        const tone = type === 'ascendancies' ? 'asc' :
          ['Warden', 'Warlock', 'Primalist'].includes(item.id) ? 'wild' : 'blood';
        const name = item.name?.trim() || item.id;
        const island = { type, key: item.key, name, box, tone, members };
        islands.push(island);
        for (const n of members) n.branch = name;
      }
    }
    const asc = islands.filter(i => i.tone === 'asc');
    const vertical = i => Math.abs(i.box.x - main.x) > Math.abs(i.box.y - main.y);
    const sides = asc.filter(vertical);
    const ends = asc.filter(i => !vertical(i));
    const wild = islands.filter(i => i.tone === 'wild');
    const blood = islands.filter(i => i.tone === 'blood');
    const frameHeight = Math.max(...islands.map(i => i.box.h)) + 80;
    const pitchY = frameHeight + header + gap;
    const pitchX = Math.max(3480, ...asc.map(i => i.box.w + gap));
    const left = main.x - main.w/2 - pitchX/2;
    const right = main.x + main.w/2 + pitchX/2;
    const top = main.y - main.h/2 - pitchY/2;
    const bottom = main.y + main.h/2 + pitchY/2;
    function place(island, x, y, pitch) {
      const { box, members } = island;
      const dx = x - box.x, dy = y + header/2 - box.y;
      for (const n of members) { n.x += dx; n.y += dy; }
      for (const id of new Set(members.map(n => n.groupId))) {
        const g = groups.get(id);
        g.x += dx;
        g.y += dy;
      }
      box.x = x;
      box.y = y + header/2;
      island.slot = { x, y, w: pitch - gap, h: pitchY - gap, frameHeight };
    }
    for (const sign of [-1, 1]) {
      const row = ends.filter(i => (i.box.y - main.y)*sign > 0).sort((a,b) => a.box.x - b.box.x);
      row.forEach((i, j) => place(i, main.x + (j - (row.length-1)/2)*pitchX, sign < 0 ? top : bottom, pitchX));
      const col = sides.filter(i => (i.box.x - main.x)*sign > 0).sort((a,b) => a.box.y - b.box.y);
      col.forEach((i, j) => place(i, sign < 0 ? left : right, main.y + (j - (col.length-1)/2)*pitchY, pitchX));
    }
    const pitch = Math.max(4860, ...blood.map(i => i.box.w + gap));
    const center = left - pitchX/2 - pitch - gap;
    const rows = Math.ceil(blood.length/2);
    const start = main.y - (wild.length + rows - 1)*pitchY/2;
    wild.forEach((i, j) => place(i, center, start + j*pitchY, 2*pitch));
    blood.forEach((i, j) => place(i, center + (j%2 - .5)*pitch, start + (wild.length + Math.floor(j/2))*pitchY + gap, pitch));
    const slots = islands.map(i => i.slot);
    return bounds(slots.flatMap(b => [{ x: b.x-b.w/2, y: b.y-b.h/2 }, { x: b.x+b.w/2, y: b.y+b.h/2 }]));
  }

  const attributes = { Strength: 'str', Dexterity: 'dex', Intelligence: 'int' };
  const starts = { Marauder: ['str'], Ranger: ['dex'], Witch: ['int'], Duelist: ['str', 'dex'],
    Templar: ['str', 'int'], Shadow: ['dex', 'int'], Scion: ['str', 'dex', 'int'] };
  const categories = [
    [/\b(minion|spectre|zombie|golem|skeleton|raging spirit|summon|offering)\b/i, 'minion'],
    [/\b(totem|totems|brand|brands|ballista)\b/i, 'totem'],
    [/\b(trap|traps|mine|mines|detonat|saboteur)\b/i, 'trap'],
    [/\b(flask|flasks|tincture|tinctures)\b/i, 'flask'],
    [/(frenzy charge|power charge|endurance charge|charges? gained|maximum.*charge|charge duration)/i, 'charge'],
    [/(energy shield|\bward\b|es recharge|recharge rate)/i, 'es'],
    [/(\bmana\b|reserv|arcane surge|mana cost)/i, 'mana'],
    [/(\blife\b|life regeneration|regeneration rate|life leech|recovery rate|recoup)/i, 'life'],
    [/(bleed|bleeding|impale|corrupting blood|rupture)/i, 'bleed'],
    [/(chaos|poison|wither|blight|bane|contagion|despair)/i, 'chaos'],
    [/(\bfire\b|burn|burning|ignite|scorch|molten|\bash\b|pyre)/i, 'fire'],
    [/(\bcold\b|chill|freeze|brittle|frost|\bice\b|shatter)/i, 'cold'],
    [/(lightning|shock|\bsap\b|electrocut|storm|tempest)/i, 'lightning'],
    [/(critical|\bcrit\b)/i, 'crit'],
    [/(armour|physical damage reduction|block|fortif|shield defen|guard skill|stun threshold|stun avoidance)/i, 'armour'],
    [/(evasion|suppression|suppress|movement velocity|movement speed|phasing|elusive|blind|dodge|attack speed)/i, 'evasion'],
    [/(all elements|resist)/i, 'resist'],
    [/(\belemental\b|penetration|prismatic|exposure)/i, 'elemental'],
    [/(cast speed|\bspell\b|spells|arcane|channeling|curse|\bhex\b|\bmark\b|marked|\baura\b|non-curse|area of effect)/i, 'spell'],
    [/(physical|melee|axe|sword|mace|claw|dagger|staff|stave|two handed|one handed|slam|strike|retaliation|warcry|rage|knockback)/i, 'physical'],
    [/(bow|arrow|quiver|projectile|accuracy|attack|dual wield|wand|weapon|damage over time|ailment|duration|banner|stance|link|leech)/i, 'attack'],
    [/(wisp|wildwood)/i, 'wild'],
    [/(bloodline)/i, 'blood'],
    [/(strength|all attributes)/i, 'str'],
    [/(dexterity)/i, 'dex'],
    [/(intelligence)/i, 'int']
  ];
  const mechanics = [
    [/anarchy|rogue exile/i, 'physical', 'Rogue Exiles', 'Rogue Exiles'],
    [/bestiary|einhar/i, 'life', 'Bestiary', 'Bestiary'],
    [/beyond/i, 'fire', 'Beyond', 'Beyond'],
    [/ultimatum/i, 'ritual', 'Ultimatum', 'Ultimatum'],
    [/labyrinth/i, 'maps', 'Labyrinth', 'Labyrinth'],
    [/synthesis/i, 'mana', 'Synthesis', 'Synthesis'],
    [/torment/i, 'harvest', 'Torment', 'Torment'],
    [/vaal/i, 'blood', 'Vaal', 'Ваал'],
    [/kalguur|settlers/i, 'maps', 'Kalguur', 'Settlers'],
    [/memory/i, 'mastery', 'Memories', 'Воспоминания'],
    [/mercenar/i, 'steel', 'Mercenaries', 'Mercenaries'],
    [/divination/i, 'essence', 'Divination Cards', 'Гадальные карты'],
    [/elder.?shaper/i, 'boss', 'Elder & Shaper', 'Древний и Создатель'],
    [/conqueror/i, 'boss', 'Conquerors', 'Завоеватели'],
    [/item quantity/i, 'maps', 'Item Quantity', 'Количество предметов'],
    [/monsterdamage/i, 'physical', 'Monster Damage', 'Урон монстров'],
    [/monsterlife/i, 'life', 'Monster Life', 'Жизнь монстров'],
    [/harvest|lifeforce|sacred grove/i, 'harvest', 'Harvest', 'Harvest'],
    [/breach/i, 'breach', 'Breach', 'Breach'], [/abyss/i, 'abyss', 'Abyss', 'Abyss'],
    [/essence/i, 'essence', 'Essence', 'Essence'], [/legion/i, 'legion', 'Legion', 'Legion'],
    [/blight/i, 'blight', 'Blight', 'Blight'], [/ritual/i, 'ritual', 'Ritual', 'Ritual'],
    [/delirium/i, 'delirium', 'Delirium', 'Delirium'], [/expedition/i, 'expedition', 'Expedition', 'Expedition'],
    [/delve|sulphite/i, 'delve', 'Delve', 'Delve'], [/heist|blueprint/i, 'heist', 'Heist', 'Heist'],
    [/betrayal|syndicate/i, 'betrayal', 'Betrayal', 'Betrayal'],
    [/incursion|alva/i, 'incursion', 'Incursion', 'Incursion'],
    [/tangle|eater of worlds/i, 'eater', 'Eater of Worlds', 'Пожиратель миров'],
    [/cleansing.?fire|searing exarch/i, 'exarch', 'Searing Exarch', 'Пламенный экзарх'],
    [/maven/i, 'boss', 'Maven', 'Мейвен'], [/pinnacle|^boss$/i, 'boss', 'Bosses', 'Боссы'],
    [/kirac/i, 'maps', 'Kirac', 'Кирак'], [/scarab/i, 'maps', 'Scarabs', 'Скарабеи'],
    [/shrine|domination/i, 'steel', 'Shrines', 'Shrines'], [/strongbox/i, 'steel', 'Strongboxes', 'Strongboxes'],
    [/map tier|map drop|maps found/i, 'maps', 'Maps', 'Карты']
  ];
  const classify = (rules, text) => rules.find(([pattern]) => pattern.test(text));
  const statIds = n => n.vanillaStats.map(s => s.statId.replaceAll('_', ' ')).join(' ');

  function characterTone(n) {
    if (n.kind === 'jewel') return n.isExpansion ? 'cluster' : 'socket';
    if (n.kind === 'normal' && n.vanillaStats.length === 1 && n.vanillaStats[0].value === 10)
      return attributes[n.name] || classify(categories, statIds(n))?.[1];
    return (classify(categories, statIds(n)) || classify(categories, n.name))?.[1];
  }

  function atlasClusters(data, nodes, groups, branches) {
    const clusters = [];
    const types = new Map(data.atlasGroups.map(g => [g.key, g.id || g.name]));
    const byGroup = new Map();
    for (const n of nodes) {
      if (!byGroup.has(n.groupId)) byGroup.set(n.groupId, []);
      byGroup.get(n.groupId).push(n);
    }
    const byRule = new Map();
    for (const [groupId, members] of byGroup) {
      // Single travel nodes and the start are not mechanic clusters.
      if (members.length < 2 || members.some(n => n.kind === 'classStart')) continue;
      const type = types.get(members.find(n => n.atlasGroup != null)?.atlasGroup);
      const votes = new Map();
      for (const n of members) {
        const hint = classify(mechanics, (n.id || '').replaceAll('_', ' ')) ||
          classify(mechanics, n.name) || classify(mechanics, statIds(n));
        if (hint) votes.set(hint, (votes.get(hint) || 0) + (n.kind === 'keystone' ? 3 : 1));
      }
      const rule = (type && classify(mechanics, type)) || [...votes].sort((a,b) => b[1] - a[1])[0]?.[0];
      if (!rule) continue;
      for (const n of members) n.tone = rule[1];
      const { x, y } = groups.get(groupId);
      const radius = Math.max(...members.map(n => Math.hypot(n.x-x, n.y-y))) + 90;
      const cluster = { x, y, radius, rule, members, groupId };
      clusters.push(cluster);
      if (!byRule.has(rule)) byRule.set(rule, []);
      byRule.get(rule).push(cluster);
    }
    for (const entries of byRule.values()) {
      entries.sort((a,b) => b.members.length - a.members.length);
      entries.forEach((c, i) => {
        c.rank = i;
        branches.push({ type: 'atlasGroups', cluster: c, groupId: c.groupId,
          suffix: entries.length > 1 ? ' · ' + (i+1) : '', box: bounds(c.members) });
      });
    }
    return clusters.sort((a,b) => a.rank - b.rank || b.members.length - a.members.length);
  }


  // Use authentic Genesis Tree coordinates from client.db (0 crossings, 4 root->womb trunks).
  function layoutBreach(data, nodes, scaffold, branches) {
    const all = [...nodes, ...scaffold];
    for (const { index } of data.breachBranches) {
      const members = all.filter(n => n.breachBranch === index);
      const tone = breachTones[index];
      for (const n of members) n.tone = tone;
      const anchor = breachAnchors[index] || bounds(members);
      branches[index] = {
        type: 'breachBranches',
        key: index,
        tone,
        anchor,
        box: bounds(members),
        womb: scaffold.find(n => n.breachBranch === index && n.kind === 'breachWomb') || null,
        start: scaffold.find(n => n.breachBranch === index && n.kind === 'breachStart') || null
      };
    }
    const padPts = breachAnchors.flatMap(p => [
      { x: p.x - 280, y: p.y - 130 },
      { x: p.x + 280, y: p.y + 130 }
    ]);
    const raw = bounds([...all, ...padPts]);
    return { x: raw.x, y: raw.y, w: raw.w - 40, h: raw.h - 40 };
  }

  function prepare(data) {
    const grid = new Map(), scaffoldGrid = new Map(), byId = new Map(), scaffoldById = new Map(), effects = new Map(), byHash = new Map();
    const groups = new Map(data.groups.map(g => [g.groupId, g]));
    // Mastery centers also carry isJustIcon, but own selectable effects.
    const nodes = [];
    const decorations = [];
    const scaffold = (data.breachScaffoldNodes || []).map(n => ({ ...n, scaffold: true, effects: [] }));
    for (const n of data.nodes) {
      const hidden = n.isProxy || (n.isJustIcon && !(n.kind === 'mastery' && n.masteryGroup != null));
      if (hidden) {
        n.effects = [];
        decorations.push(n);
      } else nodes.push(n);
    }
    const branches = [];
    const atlas = data.tree === 'atlas';
    const breach = data.tree === 'breach';
    const box = breach ? layoutBreach(data, nodes, scaffold, branches) : atlas ? bounds(nodes) : layoutIslands(data, nodes, groups, branches);
    const clusters = atlas ? atlasClusters(data, nodes, groups, branches) : [];
    for (const e of data.masteryEffects) for (const id of e.groupIds) {
      if (!effects.has(id)) effects.set(id, []);
      effects.get(id).push(e);
    }
    for (const n of nodes) {
      if (!atlas && !breach) n.tone = characterTone(n);
      byId.set(n.graphId, n);
      n.effects = n.kind === 'mastery' ? effects.get(n.masteryGroup) || [] : [];
      for (const e of n.effects) if (!byHash.has(e.hash)) byHash.set(e.hash, n);
      const key = cellKey(Math.floor(n.x / cell), Math.floor(n.y / cell));
      if (!grid.has(key)) grid.set(key, []);
      grid.get(key).push(n);
    }
    for (const n of scaffold) {
      scaffoldById.set(n.graphId, n);
      const key = cellKey(Math.floor(n.x / cell), Math.floor(n.y / cell));
      if (!scaffoldGrid.has(key)) scaffoldGrid.set(key, []);
      scaffoldGrid.get(key).push(n);
    }
    const paths = new Path2D(), edges = [], gates = [];
    const branchPaths = breach ? breachTones.map(() => new Path2D()) : null;
    const trunkPaths = breach ? new Path2D() : null;
    const petalPaths = breach ? new Path2D() : null;
    const tonePaths = !atlas && !breach ? new Map() : null;
    const addToneEdge = (tone, path) => {
      if (!tonePaths.has(tone)) tonePaths.set(tone, new Path2D());
      tonePaths.get(tone).addPath(path);
    };
    const allEdges = [];
    for (const [from, to] of data.edges) {
      const a = byId.get(from), b = byId.get(to);
      if (!a || !b) continue;
      const path = new Path2D();
      path.moveTo(a.x, a.y);
      if (a.groupId === b.groupId && a.orbit === b.orbit && a.orbit > 0) {
        const g = groups.get(a.groupId);
        const start = Math.atan2(a.y - g.y, a.x - g.x);
        const end = Math.atan2(b.y - g.y, b.x - g.x);
        const delta = Math.atan2(Math.sin(end - start), Math.cos(end - start));
        path.arc(g.x, g.y, data.orbitRadii[a.orbit], start, start + delta, delta < 0);
      } else path.lineTo(b.x, b.y);
      paths.addPath(path);
      if (breach && a.breachBranch != null) branchPaths[a.breachBranch].addPath(path);
      if (tonePaths && a.tone && a.tone === b.tone && a.kind !== 'classStart' && b.kind !== 'classStart')
        addToneEdge(a.tone, path);
      const edge = { a, b, path };
      edges.push(edge);
      allEdges.push(edge);
    }
    if (breach) {
      for (const [from, to] of data.breachScaffoldEdges || []) {
        const a = byId.get(from) || scaffoldById.get(from);
        const b = byId.get(to) || scaffoldById.get(to);
        if (!a || !b) continue;
        const path = new Path2D();
        path.moveTo(a.x, a.y);
        path.lineTo(b.x, b.y);
        const isTrunk = (a.kind === 'breachStart' && b.kind === 'breachWomb') || (b.kind === 'breachStart' && a.kind === 'breachWomb');
        const isPetal = a.kind === 'breachOption' || b.kind === 'breachOption';
        if (isTrunk) trunkPaths.addPath(path);
        else if (isPetal) petalPaths.addPath(path);
        else paths.addPath(path);
        const br = a.kind === 'breachWomb' ? a.breachBranch : b.kind === 'breachWomb' ? b.breachBranch : (a.breachBranch ?? b.breachBranch);
        if (!isPetal && br != null) branchPaths[br].addPath(path);
        allEdges.push({ a, b, path });
      }
    }
    for (const [from, to] of data.gates) {
      const a = byId.get(from), b = byId.get(to);
      if (a && b) gates.push({ a, b });
    }
    for (const n of decorations) byId.set(n.graphId, n);
    nodes.sort((a, b) => radii[a.kind] - radii[b.kind]);
    scaffold.sort((a, b) => radii[a.kind] - radii[b.kind]);
    return {
      nodes, scaffold, decorations, grid, scaffoldGrid, paths, branchPaths, trunkPaths, petalPaths, tonePaths,
      edges, allEdges, gates, byId, scaffoldById, byHash, branches, clusters, labels: data.labels, box, breach
    };
  }

  async function loadGraph(tree, request, signal) {
    let entry = graphs.get(tree);
    if (!entry || entry.pending?.aborted) {
      entry = { pending: signal };
      graphs.set(tree, entry);
      entry.promise = request('/api/trees/graph?tree=' + tree, { signal }).then(res => {
        if (!res.ok || !res.data?.ok) throw Error();
        const graph = prepare(res.data);
        entry.pending = null;
        return graph;
      }).catch(error => {
        if (graphs.get(tree) === entry) graphs.delete(tree);
        throw error;
      });
    }
    return entry.promise;
  }

  function viewport(canvas, signal, onSelect, tooltip, lang, semantic, embedded = false, wheelHint = null) {
    const ctx = canvas.getContext('2d');
    const css = getComputedStyle(document.documentElement);
    const color = key => css.getPropertyValue('--' + key).trim();
    let gold, blue, red, ink, line, pale, white, modified, bright, surface, breachPurple;
    const palette = new Map();
    function readColors() {
      gold = color('accent-hi');
      blue = color('info');
      red = color('danger-hi');
      ink = color('surface-0');
      line = color('border-hi');
      pale = color('muted');
      white = color('text');
      modified = color('tree-modified');
      bright = color('poe-rare');
      surface = color('surface-2');
      breachPurple = color('tree-breach');
      palette.clear();
    }
    readColors();
    function tint(key) {
      if (!palette.has(key)) palette.set(key, color('tree-' + key));
      return palette.get(key);
    }
    let allocated = new Set(), activePath = new Path2D(), mutedPath = new Path2D();
    let width, height, ratio, graph, camera, flight, frame, drag, hovered, hoveredPt, selected, fitted = true;
    let changed = new Map(), matches = null;
    let wheelActive = !embedded;
    function setWheelActive(active) {
      if (!embedded) return;
      wheelActive = !!active;
      canvas.classList.toggle('is-wheel-active', wheelActive);
      if (wheelHint) wheelHint.classList.toggle('is-active', wheelActive);
    }
    if (embedded) {
      canvas.addEventListener('focus', () => setWheelActive(true), { signal });
      canvas.addEventListener('blur', () => setWheelActive(false), { signal });
      document.addEventListener('pointerdown', e => {
        if (!canvas.parentElement?.contains(e.target)) setWheelActive(false);
      }, { signal });
    }
    const dockHeight = () => Math.max(...[...canvas.parentElement.querySelectorAll('.tree-key,.tree-zoom')].map(el => el.offsetHeight)) + 16;
    const fit = box => {
      // Reserve the bottom row for the zoom controls and legend.
      const dock = dockHeight();
      const top = graph?.breach ? (embedded ? 34 : 24) : 56;
      const z = Math.min(.65, Math.max(1, width - 36) / box.w, Math.max(1, height - top - dock) / box.h);
      return { x: box.x, y: box.y + (dock - top) / (2*z), z };
    };
    function radius(n) {
      if (n.isAtlasWormhole) return Math.max(3.5, 29 * camera.z);
      if (graph?.breach && breachMinimum[n.kind]) return Math.max(breachMinimum[n.kind], radii[n.kind] * camera.z);
      const min = n.ascendancyKey != null || n.descendancyKey != null
        ? Math.min(minimum[n.kind], 100 * camera.z) : minimum[n.kind];
      const base = n.kind === 'normal' && semantic && !graph?.clusters.length && !graph?.breach ? Math.max(1.8, min) : min;
      return Math.max(base, radii[n.kind] * camera.z);
    }
    function invalidate() {
      if (!frame && graph && !signal.aborted) frame = requestAnimationFrame(draw);
    }
    function ring(x, y, r, stroke, weight = 1.5) {
      ctx.beginPath();
      ctx.arc(x, y, r, 0, circle);
      ctx.strokeStyle = stroke;
      ctx.lineWidth = weight;
      ctx.stroke();
    }
    function glow(x, y, r, tone, opacity) {
      const halo = ctx.createRadialGradient(x, y, 0, x, y, r);
      halo.addColorStop(0, tone);
      halo.addColorStop(1, 'transparent');
      const alpha = ctx.globalAlpha;
      ctx.globalAlpha *= opacity;
      ctx.fillStyle = halo;
      ctx.fillRect(x-r, y-r, 2*r, 2*r);
      ctx.globalAlpha = alpha;
    }
    function node(n) {
      const x = (n.x - camera.x) * camera.z + width / 2;
      const y = (n.y - camera.y) * camera.z + height / 2;
      const r = radius(n);
      if (x < -r-16 || x > width+r+16 || y < -r-16 || y > height+r+16) return;
      const k = n.kind, start = k.endsWith('Start'), match = matches?.has(n);
      const active = allocated.has(n.graphId);
      const core = semantic && n.tone && tint(n.tone);
      const attrs = semantic && k === 'classStart' && starts[n.name];
      const isNegativeOption = k === 'breachOption' && n.vanillaStats.some(s => s.value < 0);
      let stroke = n.isAtlasWormhole ? tint('portal')
        : k === 'breachWomb' || k === 'breachStart' ? breachPurple
        : k === 'breachOption' ? (isNegativeOption ? red : core || gold)
        : k === 'jewel' ? (core || tint('socket'))
        : k === 'mastery' ? (core || tint('mastery'))
        : k === 'normal' ? (core || pale)
        : k === 'keystone' ? bright
        : (core || gold);
      if (attrs) {
        stroke = ctx.createLinearGradient(x-r, y, x+r, y);
        attrs.forEach((attr, i) => stroke.addColorStop(i / Math.max(1, attrs.length-1), tint(attr)));
      }
      const dimmed = matches && !match && n !== selected && n !== hovered;
      ctx.globalAlpha = dimmed ? .18 : k === 'breachOption' ? .9 : n.isExpansion && k !== 'jewel' ? .62 : 1;
      if (k === 'breachWomb') glow(x, y, r * 2.6, breachPurple, .78);
      else if (k === 'breachStart') glow(x, y, r * 2.1, breachPurple, .6);
      else if (k === 'keystone') glow(x, y, r * 2.2, core || gold, .78);
      else if (k === 'mastery' || n.isAtlasWormhole) glow(x, y, r * 1.7, stroke, .42);
      else if (k === 'notable' && core && r >= 4) glow(x, y, r * 1.65, core, .26);
      const weight = k === 'breachWomb' ? Math.max(1.8, Math.min(3.2, r / 4.5)) : Math.max(1, Math.min(3, r / 6));
      ctx.lineWidth = weight;
      ctx.strokeStyle = stroke;
      ctx.fillStyle = n.isAtlasWormhole ? surface
        : k === 'breachWomb' ? ink
        : k === 'breachStart' ? ink
        : k === 'breachOption' ? ink
        : k === 'normal' ? (core || (r < 2 ? pale : ink))
        : ink;
      ctx.beginPath();
      if (n.isAtlasWormhole || k === 'breachOption') {
        ctx.moveTo(x, y-r);
        ctx.lineTo(x+r, y);
        ctx.lineTo(x, y+r);
        ctx.lineTo(x-r, y);
        ctx.closePath();
      } else if (k === 'breachWomb') {
        for (let i = 0; i < 8; ++i) {
          const angle = circle * i / 8 - Math.PI / 8;
          ctx.lineTo(x + Math.cos(angle) * r, y + Math.sin(angle) * r);
        }
        ctx.closePath();
      } else if (k === 'jewel') ctx.rect(x-r*.8, y-r*.8, r*1.6, r*1.6);
      else if (k === 'keystone') {
        for (let i = 0; i < 8; ++i) {
          const angle = circle * i / 8, d = r * (i % 2 ? .84 : 1);
          ctx.lineTo(x + Math.cos(angle)*d, y + Math.sin(angle)*d);
        }
        ctx.closePath();
      } else ctx.arc(x, y, r, 0, circle);
      ctx.fill();
      if (k === 'keystone' || k === 'breachWomb' || k === 'breachStart' || k === 'notable' && r >= 3) {
        ctx.shadowColor = k === 'breachWomb' || k === 'breachStart' ? breachPurple : stroke;
        ctx.shadowBlur = k === 'keystone' || k === 'breachWomb' ? 14 : k === 'breachStart' ? 9 : 5;
      }
      if (k === 'normal' && core && r >= 2.6) {
        ctx.strokeStyle = ink;
        ctx.lineWidth = 1;
      }
      ctx.stroke();
      ctx.shadowBlur = 0;
      if (n.isAtlasWormhole) ring(x, y, r*.46, stroke, weight);
      else if (k === 'breachWomb') {
        ring(x, y, r*.7, core || breachPurple, Math.max(1.2, weight * .85));
        ctx.beginPath();
        const dr = r * .42;
        ctx.moveTo(x, y - dr);
        ctx.lineTo(x + dr, y);
        ctx.lineTo(x, y + dr);
        ctx.lineTo(x - dr, y);
        ctx.closePath();
        ctx.fillStyle = core || breachPurple;
        ctx.fill();
      } else if (k === 'breachStart') {
        ring(x, y, r*.62, core || breachPurple, Math.max(1, weight * .7));
        ctx.beginPath();
        ctx.arc(x, y, r*.36, 0, circle);
        ctx.fillStyle = breachPurple;
        ctx.fill();
      } else if (k === 'breachOption') {
        ctx.beginPath();
        ctx.arc(x, y, r*.42, 0, circle);
        ctx.fillStyle = isNegativeOption ? red : core || gold;
        ctx.fill();
      } else if (k === 'keystone' || start) {
        ring(x, y, r*.66, stroke, weight);
        ctx.beginPath();
        ctx.arc(x, y, r*.44, 0, circle);
        ctx.fillStyle = core || stroke;
        ctx.fill();
        if (k === 'classStart' && camera.z > .18) {
          ctx.textAlign = 'center';
          ctx.font = 'bold 12px system-ui';
          ctx.strokeStyle = ink;
          ctx.lineWidth = 4;
          const name = n.branch || title(n);
          ctx.strokeText(name, x, y + r + 15);
          ctx.fillText(name, x, y + r + 15);
        }
      } else if (k === 'jewel') {
        ctx.strokeRect(x-r*.48, y-r*.48, r*.96, r*.96);
        if (core && r >= 4) {
          ctx.fillStyle = core;
          ctx.globalAlpha *= .35;
          ctx.fillRect(x-r*.48, y-r*.48, r*.96, r*.96);
          ctx.globalAlpha = dimmed ? .18 : 1;
        }
      } else if (k === 'notable' || k === 'mastery') {
        if (core) {
          ctx.fillStyle = core;
          ctx.beginPath();
          ctx.arc(x, y, r * (k === 'notable' ? .68 : .62), 0, circle);
          ctx.fill();
          if (k === 'notable' && r > 4.5) ring(x, y, r * .68, ink, 1);
        } else if (k === 'notable' && r > 4) ring(x, y, r*.57, stroke, weight);
        if (k === 'mastery') {
          ring(x, y, r*1.2, stroke, .75);
          ctx.fillStyle = stroke;
          ctx.beginPath();
          for (let i = 0; i < 8; i++) {
            const a = i * circle / 8, d = r * (i % 2 ? .29 : .88);
            ctx.lineTo(x + Math.cos(a)*d, y + Math.sin(a)*d);
          }
          ctx.fill();
        }
      }
      if (active) {
        ring(x, y, r + 2, ink, 4);
        ctx.shadowColor = blue;
        ctx.shadowBlur = 8;
        ring(x, y, r + 2, blue, 2.4);
        ctx.shadowBlur = 0;
      }
      if (changed.has(n) && (!matches || match || n === selected || n === hovered)) {
        const zero = changed.get(n);
        const edge = zero ? red : modified;
        ring(x, y, r + 5.5, ink, 4.4);
        ctx.shadowColor = edge;
        ctx.shadowBlur = 7;
        if (zero) ctx.setLineDash([4, 3]);
        ring(x, y, r + 5.5, edge, 2.6);
        ctx.setLineDash([]);
        ctx.shadowBlur = 0;
        if (zero) {
          ctx.beginPath();
          ctx.moveTo(x-r-2, y+r+2);
          ctx.lineTo(x+r+2, y-r-2);
          ctx.stroke();
        }
      }
      if (match) ring(x, y, r + (changed.has(n) ? 8.5 : 4.5), white, 1.6);
      if (n === selected || n === hovered) {
        ctx.globalAlpha = 1;
        if (n === selected) ring(x, y, r + (match ? 11.5 : 9), ink, 4.2);
        ring(x, y, r + (match ? 11.5 : 9), white, n === selected ? 2.6 : 1.2);
      }
    }
    function breachLabels() {
      const z = camera.z, dock = dockHeight();
      for (const { womb, tone, box } of graph.branches) {
        const accent = semantic ? tint(tone) : breachPurple;
        if (womb) {
          const wx = width/2 + (womb.x - camera.x) * z, wy = height/2 + (womb.y - camera.y) * z;
          glow(wx, wy, Math.max(44, 240 * z), breachPurple, .22);
        }
        const bx = width/2 + (box.x - camera.x) * z, by = height/2 + (box.y - camera.y) * z;
        glow(bx, by, Math.max(90, Math.max(box.w, box.h) * .48 * z), accent, .085);
      }
      ctx.save();
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      const font = Math.min(14, Math.max(11, 86 * z));
      ctx.font = '600 ' + font + 'px system-ui';
      const pillH = Math.round(font + 11);
      for (const { name, anchor, tone, womb } of graph.branches) {
        const accent = semantic ? tint(tone) : gold;
        const w = Math.ceil(ctx.measureText(name).width + 20);
        let cx = width/2 + (anchor.x - camera.x) * z;
        let cy = height/2 + (anchor.y - camera.y) * z;
        cx = Math.max(w/2 + 8, Math.min(width - w/2 - 8, cx));
        cy = Math.max(pillH/2 + 8, Math.min(height - dock - pillH/2 - 4, cy));
        if (womb) {
          const wx = width/2 + (womb.x - camera.x) * z, wy = height/2 + (womb.y - camera.y) * z;
          ctx.strokeStyle = accent;
          ctx.globalAlpha = .24;
          ctx.lineWidth = 1;
          ctx.setLineDash([4, 4]);
          ctx.beginPath();
          ctx.moveTo(cx, cy);
          ctx.lineTo(wx, wy);
          ctx.stroke();
          ctx.setLineDash([]);
        }
        ctx.beginPath();
        ctx.roundRect(cx - w/2, cy - pillH/2, w, pillH, pillH/2);
        ctx.globalAlpha = .92;
        ctx.fillStyle = ink;
        ctx.fill();
        ctx.globalAlpha = .68;
        ctx.strokeStyle = accent;
        ctx.lineWidth = 1.25;
        ctx.stroke();
        ctx.globalAlpha = 1;
        ctx.fillStyle = accent;
        ctx.fillText(name, cx, cy, Math.max(1, w - 8));
      }
      ctx.restore();
    }
    function islands() {
      if (graph.breach) return breachLabels();
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      const z = camera.z, font = Math.min(14, 740*z, Math.max(10, 150*z));
      ctx.font = '600 ' + font + 'px system-ui';
      for (const { name, box, slot, tone } of graph.branches) {
        if (!slot) continue;
        const x = width/2 + (box.x-camera.x)*z, y = height/2 + (box.y-camera.y)*z;
        const label = Math.min(ctx.measureText(name).width + 10, slot.w*z);
        // At overview scale use equal frames. At close range wrap the nodes tightly.
        const cap = tone === 'asc' ? 84 : 128;
        const w = Math.max(box.w*z, label, Math.min(cap, slot.w*z));
        const h = Math.max(box.h*z, Math.min(36, slot.frameHeight*z));
        const band = Math.min(font + 5, 740*z);
        const top = y - h/2 - band/2;
        const accent = semantic ? tint(tone) : tone === 'asc' ? gold : blue;
        ctx.beginPath();
        ctx.roundRect(x-w/2, top, w, h+band/2, Math.min(20, w/5, h/5));
        ctx.fillStyle = accent;
        ctx.globalAlpha = .055;
        ctx.fill();
        ctx.strokeStyle = accent;
        ctx.globalAlpha = .56;
        ctx.lineWidth = 1;
        ctx.stroke();
        ctx.globalAlpha = 1;
        ctx.fillStyle = ink;
        ctx.fillRect(x-label/2, top-band/2, label, band);
        ctx.fillStyle = accent;
        ctx.fillText(name, x, top, Math.max(1, label-6));
      }
      ctx.textBaseline = 'alphabetic';
    }
    // Bucket obstacles by screen row so each candidate checks only nearby nodes and labels.
    function atlasLabels() {
      const z = camera.z, labels = [], rows = new Map();
      const sx = n => width/2 + (n.x-camera.x)*z;
      const sy = n => height/2 + (n.y-camera.y)*z;
      const reserve = (x, y, w, h) => {
        const box = { x, y, w, h };
        for (let i = Math.floor((y-h-8)/20); i <= Math.floor((y+h+8)/20); i++) {
          if (!rows.has(i)) rows.set(i, []);
          rows.get(i).push(box);
        }
      };
      for (const n of graph.nodes) {
        const r = radius(n) + (changed.has(n) || n === selected ? 7 : 2);
        if (sx(n) < -r || sx(n) > width+r || sy(n) < -r || sy(n) > height+r) continue;
        reserve(sx(n), sy(n), r, r);
      }
      for (const control of canvas.parentElement.querySelectorAll('.tree-key,.tree-zoom,.tree-build')) {
        const w = control.offsetWidth/2, h = control.offsetHeight/2;
        if (w && h) reserve(control.offsetLeft+w, control.offsetTop+h, w+4, h+4);
      }
      ctx.font = '600 ' + Math.min(14, Math.max(11, 65*z)) + 'px system-ui';
      const seen = new Map(), pending = new Map();
      for (const c of graph.clusters) {
        const x = sx(c), y = sy(c), r = c.radius*z;
        if (x < -r || x > width+r || y < -r || y > height+r) continue;
        const accent = semantic ? tint(c.rule[1]) : pale;
        if (semantic) glow(x, y, r, accent, matches ? .045 : .15);
        if (matches && !c.members.some(n => matches.has(n))) continue;
        const half = ctx.measureText(c.name).width/2 + 4;
        // Coalesce repeated names in dense overview regions. Zooming separates them.
        const peers = seen.get(c.rule) || [];
        if (peers.some(p => Math.hypot(p.x-x,p.y-y) < Math.max(68, half*2))) continue;
        const place = (cx, cy) => {
          if (cx < half || cx > width-half || cy < 10 || cy > height-10) return false;
          if (rows.get(Math.floor(cy/20))?.some(b => Math.abs(cx-b.x) < half+b.w && Math.abs(cy-b.y) < 8+b.h)) return false;
          reserve(cx, cy, half+2, 11);
          peers.push({x,y});
          seen.set(c.rule, peers);
          labels.push({ x, y, cx, cy, half, name: c.name, accent });
          return true;
        };
        if (place(x,y)) continue;
        // Try the gaps inside the wheel first, then positions just outside the rim.
        for (let d = 12; d <= Math.max(r+30, peers.length ? 42 : 78); d += 6) {
          if (place(x,y-d) || place(x,y+d) || place(x-half-d,y) || place(x+half+d,y) ||
              place(x-half*.7,y-d) || place(x+half*.7,y-d) ||
              place(x-half*.7,y+d) || place(x+half*.7,y+d)) break;
        }
        if (!seen.has(c.rule)) {
          // Prefer an outer occurrence for a callout if the inner spokes are crowded.
          const prev = pending.get(c.rule);
          if (!prev || Math.abs(x-width/2) > Math.abs(prev.x-width/2))
            pending.set(c.rule, { x, y, half, place });
        }
      }
      for (const [rule, { x, y, half, place }] of pending) {
        if (seen.has(rule)) continue;
        const dir = x < width/2 ? -1 : 1;
        // Route the nearest available caption out into the margins of the overview.
        for (let dx = 0; dx < Math.min(420, width/2); dx += 12) {
          const cx = x + dir*(dx+half);
          if (place(cx,y)) break;
          for (let dy = 20; dy <= Math.min(120, dx+40); dy += 20) {
            if (place(cx,y-dy) || place(cx,y+dy)) break;
          }
          if (seen.has(rule)) break;
        }
      }
      return labels;
    }
    function drawAtlasLabels(labels) {
      ctx.save();
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      ctx.lineWidth = 1;
      ctx.globalAlpha = .46;
      for (const { x, y, cx, cy, half, accent } of labels) {
        if (cx === x && cy === y) continue;
        ctx.strokeStyle = accent;
        ctx.beginPath();
        ctx.moveTo(x, y);
        ctx.lineTo(Math.max(cx-half, Math.min(cx+half, x)), cy);
        ctx.stroke();
      }
      ctx.globalAlpha = 1;
      for (const { cx, cy, half, name, accent } of labels) {
        ctx.fillStyle = ink;
        ctx.fillRect(cx-half, cy-8, 2*half, 16);
        ctx.fillStyle = accent;
        ctx.fillText(name, cx, cy);
      }
      ctx.restore();
    }
    function draw(time) {
      frame = 0;
      if (!graph || !width || !height) return;
      if (flight) {
        const t = Math.max(0, Math.min(1, (time - flight.time) / 320));
        for (const key of ['x','y','z']) camera[key] = flight.to[key] + (flight.from[key] - flight.to[key]) * (1-t)**3;
        if (t < 1) invalidate();
        else flight = null;
      }
      ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
      ctx.clearRect(0, 0, width, height);
      const labels = graph.clusters.length ? atlasLabels() : null;
      if (!labels) islands();
      ctx.save();
      ctx.translate(width/2, height/2);
      ctx.scale(camera.z, camera.z);
      ctx.translate(-camera.x, -camera.y);
      ctx.strokeStyle = line;
      ctx.lineWidth = graph.breach ? Math.max(10, 2/camera.z) : Math.max(5, 1/camera.z);
      if (graph.breach) {
        ctx.strokeStyle = breachPurple;
        ctx.globalAlpha = .28;
        ctx.lineWidth = Math.max(26, 6/camera.z);
        ctx.stroke(graph.trunkPaths);
        ctx.strokeStyle = line;
        ctx.globalAlpha = .68;
        ctx.lineWidth = Math.max(7, 1.4/camera.z);
        ctx.stroke(graph.petalPaths);
        ctx.lineWidth = Math.max(11, 2.2/camera.z);
        ctx.stroke(graph.paths);
        if (semantic) {
          ctx.globalAlpha = .7;
          ctx.lineWidth = Math.max(9, 1.8/camera.z);
          graph.branchPaths.forEach((p, i) => {
            ctx.strokeStyle = tint(breachTones[i]);
            ctx.stroke(p);
          });
        }
        ctx.strokeStyle = breachPurple;
        ctx.globalAlpha = .95;
        ctx.lineWidth = Math.max(13, 2.8/camera.z);
        ctx.stroke(graph.trunkPaths);
        ctx.globalAlpha = 1;
      } else {
        ctx.stroke(graph.paths);
        if (semantic && graph.tonePaths) {
          ctx.globalAlpha = .42;
          ctx.lineWidth = Math.max(7, 1.4/camera.z);
          for (const [tone, p] of graph.tonePaths) {
            ctx.strokeStyle = tint(tone);
            ctx.stroke(p);
          }
          ctx.globalAlpha = 1;
        }
      }
      if (selected || hovered) {
        const focusNode = hovered || selected;
        ctx.strokeStyle = white;
        ctx.globalAlpha = .72;
        ctx.lineWidth = Math.max(10, 2/camera.z);
        for (const e of graph.allEdges)
          if (e.a === focusNode || e.b === focusNode) ctx.stroke(e.path);
        ctx.globalAlpha = 1;
      }
      ctx.strokeStyle = gold;
      ctx.lineWidth = Math.max(8, 2/camera.z);
      ctx.globalAlpha = .1;
      ctx.stroke(mutedPath);
      ctx.globalAlpha = 1;
      ctx.stroke(activePath);
      for (const { a, b } of graph.gates) {
        if (![a,b].includes(selected) && ![a,b].includes(hovered)) continue;
        ctx.strokeStyle = blue;
        ctx.globalAlpha = .68;
        ctx.setLineDash([7/camera.z, 6/camera.z]);
        ctx.beginPath();
        ctx.moveTo(a.x, a.y);
        ctx.quadraticCurveTo((a.x+b.x)/2 + (a.y-b.y)*.16, (a.y+b.y)/2 + (b.x-a.x)*.16, b.x, b.y);
        ctx.stroke();
      }
      ctx.restore();
      if (labels) drawAtlasLabels(labels);
      for (const n of graph.scaffold) if (n !== selected && n !== hovered) node(n);
      for (const n of graph.nodes) if (n !== selected && n !== hovered) node(n);
      if (selected) node(selected);
      if (hovered && hovered !== selected) node(hovered);
      ctx.globalAlpha = 1;
    }
    function resize() {
      const w = canvas.clientWidth, h = canvas.clientHeight, scale = window.devicePixelRatio || 1;
      if (signal.aborted || width === w && height === h && ratio === scale) return;
      width = w;
      height = h;
      ratio = scale;
      canvas.width = Math.round(width * ratio);
      canvas.height = Math.round(height * ratio);
      if (graph && (!camera || graph.breach && fitted && !selected && !flight)) camera = fit(graph.box);
      // A size change clears the backing store. Repaint the fitted graph before this frame is presented.
      if (frame) cancelAnimationFrame(frame);
      draw(performance.now());
    }
    const themeChanges = new MutationObserver(() => { readColors(); invalidate(); });
    themeChanges.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    const observer = new ResizeObserver(resize);
    observer.observe(canvas);
    window.addEventListener('resize', resize, { signal });
    resize();
    signal.addEventListener('abort', () => {
      observer.disconnect();
      themeChanges.disconnect();
      cancelAnimationFrame(frame);
    }, { once: true });

    function canvasPoint(e) {
      const r = canvas.getBoundingClientRect();
      return { x: e.clientX - r.left, y: e.clientY - r.top };
    }
    function hit(px, py) {
      if (!graph || !camera || !width || !height) return null;
      const x = camera.x + (px-width/2)/camera.z, y = camera.y + (py-height/2)/camera.z;
      let nearest = null, best = Infinity;
      const reach = Math.max(80, 16/camera.z);
      const minCellX = Math.floor((x-reach)/cell), maxCellX = Math.floor((x+reach)/cell);
      const minCellY = Math.floor((y-reach)/cell), maxCellY = Math.floor((y+reach)/cell);
      const probe = (grid, tieBias = 0) => {
        for (let i = minCellX; i <= maxCellX; i++)
          for (let j = minCellY; j <= maxCellY; j++)
            for (const n of grid.get(cellKey(i, j)) || []) {
              const distance = Math.hypot(x-n.x, y-n.y) * camera.z;
              const limit = Math.max(11, radius(n)+5);
              if (distance <= limit && distance + tieBias < best) {
                best = distance + tieBias;
                nearest = n;
              }
            }
      };
      probe(graph.grid, 0);
      if (graph.scaffoldGrid.size) probe(graph.scaffoldGrid, 0.5);
      return nearest;
    }
    function hover(n, pt) {
      if (hovered !== n) {
        hovered = n;
        invalidate();
      }
      hoveredPt = n && pt ? pt : null;
      tooltip(n, pt);
    }
    function fly(to) {
      hover(null);
      if (matchMedia('(prefers-reduced-motion: reduce)').matches) {
        flight = null;
        camera = to;
      } else flight = { from: { ...camera }, to, time: performance.now() };
      invalidate();
    }
    function zoom(factor, x = width/2, y = height/2) {
      if (!graph) return;
      fitted = false;
      flight = null;
      hover(null);
      const z = Math.max(fit(graph.box).z*.75, Math.min(1.6, camera.z * factor));
      camera.x += (x-width/2) * (1/camera.z - 1/z);
      camera.y += (y-height/2) * (1/camera.z - 1/z);
      camera.z = z;
      invalidate();
    }
    const narrowGuest = !embedded && canvas.closest('.portal-shell') && matchMedia('(max-width: 900px)');
    if (narrowGuest) {
      const labels = TREE_I18N[lang];
      const mode = document.createElement('button');
      mode.type = 'button';
      mode.className = 'btn tree-gesture';
      function pan(active) {
        canvas.classList.toggle('tree-panning', active);
        mode.textContent = active ? labels.scrollPage : labels.panMap;
      }
      mode.addEventListener('click', () => pan(!canvas.classList.contains('tree-panning')), { signal });
      narrowGuest.addEventListener('change', () => pan(false), { signal });
      pan(false);
      canvas.closest('.tree-view').querySelector('.tree-tools').append(mode);
    }
    canvas.onwheel = e => {
      if (narrowGuest?.matches && !canvas.classList.contains('tree-panning') && !e.ctrlKey && !e.metaKey) return;
      if (embedded && !wheelActive && !e.ctrlKey && !e.metaKey) return;
      e.preventDefault();
      const pt = canvasPoint(e);
      zoom(Math.exp(-e.deltaY * .0016), pt.x, pt.y);
    };
    canvas.onpointerdown = e => {
      if (!graph || e.button !== 0) return;
      if (embedded) {
        setWheelActive(true);
        try { canvas.focus({ preventScroll: true }); } catch {}
      }
      flight = null;
      try { canvas.setPointerCapture(e.pointerId); } catch {}
      drag = { x: e.clientX, y: e.clientY, start: { ...camera } };
      hover(null);
    };
    canvas.onpointermove = e => {
      if (!graph) return;
      const pt = canvasPoint(e);
      if (!drag) return hover(hit(pt.x, pt.y), pt);
      const dx = e.clientX - drag.x, dy = e.clientY - drag.y;
      if (Math.hypot(dx, dy) > 4) {
        drag.moved = true;
        fitted = false;
      }
      camera.x = drag.start.x - dx / camera.z;
      camera.y = drag.start.y - dy / camera.z;
      invalidate();
    };
    canvas.onpointerleave = () => hover(null);
    canvas.onpointercancel = () => { drag = null; };
    canvas.onpointerup = e => {
      if (drag && !drag.moved) {
        const pt = canvasPoint(e);
        onSelect(hit(pt.x, pt.y));
      }
      drag = null;
    };
    return {
      show(g) {
        graph = g;
        drag = selected = hovered = flight = null;
        fitted = true;
        camera = g && fit(g.box);
        ctx.clearRect(0, 0, canvas.width, canvas.height);
        invalidate();
      },
      colors(enabled) { semantic = enabled; invalidate(); },
      update(edits, hits, ids) {
        changed = edits;
        matches = hits;
        allocated = ids;
        activePath = new Path2D();
        mutedPath = new Path2D();
        for (const { a, b, path } of graph.edges) {
          if (!ids.has(a.graphId) || !ids.has(b.graphId)) continue;
          const muted = hits && !hits.has(a) && !hits.has(b);
          (muted ? mutedPath : activePath).addPath(path);
        }
        if (hovered && hoveredPt) tooltip(hovered, hoveredPt);
        invalidate();
      },
      select(n, move) {
        selected = n;
        if (move && n) {
          fitted = false;
          fly({ x: n.x, y: n.y, z: Math.max(.45, camera.z) });
        }
        invalidate();
      },
      focus(box) {
        if (!graph) return;
        fitted = !box;
        fly(fit(box || graph.box));
      },
      screenPoint(n) {
        if (!camera || !n) return null;
        const r = canvas.getBoundingClientRect();
        return { x: r.left + width/2 + (n.x - camera.x) * camera.z, y: r.top + height/2 + (n.y - camera.y) * camera.z };
      },
      isWheelActive: () => wheelActive,
      zoom
    };
  }

  return function mount(host, { lang, tree, target, request, signal, storage, admin, embedded = false, onConfig }) {
    const t = TREE_I18N[lang];
    const semanticKey = admin ? 'bs_admin_trees_semantic' : 'bs_portal_trees_semantic';
    let semantic = window.bsStorage.get(semanticKey) !== '0';
    tree = embedded ? 'breach' : bsStorage.resolveSubtab(storage, 'trees', tree, ['character', 'atlas', 'breach']);
    let graph, config, vanilla, formatted, overlay, selected, selectedHash, sequence = 0, results = [], cursor = -1;
    const changed = new Map(), index = new Map();
    const switchHtml = embedded ? '' : `<div class="tree-switch">
          <button class="btn" data-tree="character">${t.character}</button>
          <button class="btn" data-tree="atlas">${t.atlas}</button>
          <button class="btn" data-tree="breach" data-sub="breach">${t.breach}</button>
        </div>`;
    const breachDetailsHtml = embedded ? '' : '<details class="tree-breach" hidden></details>';
    const buildHtml = embedded ? '' : `<div class="tree-build">
            <select aria-label="${t.overlay}"><option value="">${t.overlay} · ${t.off}</option></select>
            <button class="btn btn-sm" aria-pressed="false" title="${t.overlap}" hidden></button>
          </div>`;
    const wheelHintHtml = embedded ? `<div class="tree-wheel-hint">${t.wheelHint}</div>` : '';
    host.innerHTML = `<div class="tree-view${embedded ? ' is-embedded' : ''}">
      <div class="tree-tools">
        ${switchHtml}
        <div class="tree-find">
          <input type="search" placeholder="${t.search}" aria-label="${t.search}">
          <output></output>
          <button class="btn ghost" title="${t.prev}">‹</button>
          <button class="btn ghost" title="${t.next}">›</button>
        </div>
        <select aria-label="${t.branch}"></select>
        <button class="btn tree-semantic" aria-pressed="${semantic}">${t.semantic}</button>
        <button class="btn tree-only" aria-pressed="false">${t.only}</button>
      </div>
      ${breachDetailsHtml}
      <div class="tree-body">
        <div class="tree-map">
          <canvas aria-label="${t[tree]}"${embedded ? ' tabindex="0"' : ''}></canvas>
          ${wheelHintHtml}
          <div class="tree-message" role="status"></div>
          <div class="tree-tip" hidden></div>
          ${buildHtml}
          <div class="tree-zoom">
            <button class="btn" title="${t.zoomOut}">−</button>
            <button class="btn">${t.fit}</button>
            <button class="btn" title="${t.zoomIn}">+</button>
          </div>
          <div class="tree-key"><span>${t.small}</span><span>${t.notable}</span><span>${t.keystone}</span>
            <span class="key-mastery">${t.emblem}</span><span class="key-jewel">${t.socket}</span><span class="key-womb">${t.womb}</span><span class="key-gate">${t.gate}</span>
            <span class="key-modified">${t.modified}</span><span class="key-zero">${t.zero}</span><span class="key-build">${t.build}</span></div>
        </div>
        <aside class="tree-side">
          <div class="tree-files"><button class="btn btn-sm tree-export" hidden>${t.export}</button></div>
          <div class="tree-list"></div>
          <div class="tree-inspect"></div>
        </aside>
      </div></div>`;
    const find = selector => host.querySelector(selector);
    const canvas = find('canvas'), tip = find('.tree-tip'), message = find('.tree-message');
    const side = find('.tree-side'), inspector = find('.tree-inspect'), list = find('.tree-list');
    const input = find('.tree-find input'), branch = find('select'), only = find('.tree-only');
    const [prev, next] = host.querySelectorAll('.tree-find button');
    const [minus, fit, plus] = host.querySelectorAll('.tree-zoom button');
    const view = viewport(canvas, signal, select, tooltip, lang, semantic, embedded, find('.tree-wheel-hint'));
    const colors = find('.tree-semantic');
    colors.onclick = () => {
      semantic = !semantic;
      colors.setAttribute('aria-pressed', String(semantic));
      if (!embedded) window.bsStorage.set(semanticKey, semantic ? '1' : '0');
      view.colors(semantic);
    };
    const kind = n => graph.labels[n.kind][lang];
    const bucket = item => item.hash != null ? 'masteryEffects' : tree + 'Nodes';
    const id = item => item.hash ?? item.graphId;
    const edit = item => item.scaffold ? null : (tree === 'breach' ? config.breach.nodeOverrides : config[bucket(item)])[id(item)];
    const original = item => item.scaffold ? item.vanillaStats : (vanilla[bucket(item)][id(item)] || item.vanillaStats);
    const stats = item => item.scaffold ? item.vanillaStats : (formatted[bucket(item)][id(item)] ?? original(item));
    const roster = find('.tree-build select'), badge = find('.tree-build button'), download = find('.tree-export');
    const overlap = new Set();
    let ids, overlapOnly = false, buildRequest = 0;
    download.onclick = () => {
      const link = document.createElement('a');
      link.href = URL.createObjectURL(new Blob([JSON.stringify(config, null, 2)], { type: 'application/json' }));
      link.download = 'balance-studio-trees.json';
      link.click();
      setTimeout(() => URL.revokeObjectURL(link.href), 1000);
    };
    function highlight() {
      ids = new Set(overlay?.[tree + 'Nodes']);
      overlap.clear();
      for (const nodeId of ids) {
        const n = graph.byId.get(nodeId);
        const hash = tree === 'character' ? overlay.masteryByNode[nodeId] : null;
        if (n && (edit(n) || hash != null && config.masteryEffects[hash])) overlap.add(n);
      }
      if (badge) {
        badge.hidden = !overlay;
        badge.textContent = t.modified + ' ' + overlap.size + ' / ' + ids.size;
        badge.setAttribute('aria-pressed', String(overlapOnly));
      }
    }
    if (badge) badge.onclick = () => {
      if (!graph) return;
      overlapOnly = !overlapOnly;
      update();
      if (overlapOnly && results.length) step(1);
    };
    async function characters() {
      if (!roster) return;
      const res = await request('/api/trees/characters', { signal, cache: 'no-store' });
      if (!res.ok || signal.aborted) return;
      for (const r of res.data.characters) {
        const query = new URLSearchParams({ account: r.account, name: r.name, lang });
        roster.append(new Option(r.name + ' · ' + r.level + ' ' + (r.ascendancyName || r.className) + ' · ' + r.league, String(query)));
      }
    }
    if (roster) {
      roster.onchange = async () => {
        const token = ++buildRequest;
        overlapOnly = false;
        overlay = null;
        if (graph) update();
        if (!roster.value) return;
        const res = await request('/api/trees/character-overlay?' + roster.value, { signal, cache: 'no-store' });
        if (signal.aborted || token !== buildRequest) return;
        if (!res.ok) { roster.value = ''; return; }
        overlay = res.data;
        if (graph) update();
      };
      characters();
    }
    const status = n => changed.has(n) ? changed.get(n) ? t.zero : t.modified : '';
    const state = n => `${kind(n)} · #${n.graphId}${n.branch ? ' · ' + escape(n.branch) : ''}`;
    let onlyChanged = false;
    function diffTooltipEntries(item) {
      const before = original(item);
      const after = stats(item);
      const itemEdit = edit(item);
      const out = [];
      const afterIds = new Set(after.map(s => s.statId));
      for (const text of lines(after)) {
        const same = after.filter(s => statText(s) === text).every(s =>
          before.some(v => s.statId === v.statId && s.value === v.value && statText(v) === text));
        out.push({ text, cls: same ? 'tree-tip-stat' : 'tree-tip-stat tree-tip-delta' });
      }
      for (const text of lines(before)) {
        const removed = itemEdit?.zeroed || before.filter(s => statText(s) === text).some(s => !afterIds.has(s.statId));
        if (removed) out.push({ text, cls: 'tree-tip-stat tree-tip-removed' });
      }
      if (!out.length && itemEdit?.zeroed) {
        out.push({ text: t.zero, cls: 'tree-tip-stat tree-tip-removed' });
      }
      return out;
    }
    function tooltip(n, pt) {
      tip.hidden = !n || !pt;
      if (!n || !pt) return;
      const st = status(n);
      const isZero = changed.has(n) && !!changed.get(n);
      let entries;
      if (n.effects.length) {
        const editedEffects = n.effects.filter(e => edit(e));
        const modLines = editedEffects.flatMap(diffTooltipEntries);
        const baseLines = n.effects.filter(e => !edit(e)).flatMap(e =>
          lines(stats(e)).map(text => ({ text, cls: 'tree-tip-stat' })));
        entries = [...modLines, ...baseLines.slice(0, Math.max(0, 4 - modLines.length))];
      } else {
        entries = diffTooltipEntries(n);
      }
      const cap = 14;
      const visibleEntries = entries.slice(0, cap);
      const moreCount = entries.length - visibleEntries.length;
      tip.innerHTML = `<div class="tree-tip-title">${escape(title(n))}</div>` +
        `<div class="tree-tip-meta"><span>${escape(kind(n))} · #${n.graphId}</span>` +
        (st ? ` · <span class="tree-tip-status ${isZero ? 'is-zero' : 'is-mod'}">${escape(st)}</span>` : '') +
        `</div>` +
        visibleEntries.map(e => `<div class="${e.cls}">${escape(e.text)}</div>`).join('') +
        (moreCount > 0 ? `<div class="tree-tip-more">+${moreCount}</div>` : '');
      tip.style.left = Math.max(4, pt.x + tip.offsetWidth + 18 > canvas.clientWidth ? pt.x - tip.offsetWidth - 12 : pt.x + 14) + 'px';
      tip.style.top = Math.max(4, Math.min(pt.y + 14, canvas.clientHeight - tip.offsetHeight - 4)) + 'px';
    }
    function compare(host, before, after) {
      const show = (values, other) => lines(values).map(text => {
        const same = values.filter(s => statText(s) === text).every(s =>
          other.some(v => s.statId === v.statId && s.value === v.value && statText(v) === text));
        return `<div class="${same ? '' : 'tree-delta'}">${escape(text)}</div>`;
      }).join('') || t.none;
      host.innerHTML = `<div><b>${t.before}</b>${show(before, after)}</div><span>→</span><div><b>${t.after}</b>${show(after, before)}</div>`;
    }
    function branchStatSum(branchIndex, statId, excludeNodeId = null) {
      if (!graph || branchIndex == null) return 0;
      let sum = 0;
      for (const n of graph.nodes) {
        if (n.breachBranch !== branchIndex || n.graphId === excludeNodeId) continue;
        for (const s of stats(n)) {
          if (s.statId === statId && Number.isFinite(s.value)) sum += s.value;
        }
      }
      return sum;
    }
    function inspectItem(host, item) {
      const diff = document.createElement('div');
      diff.className = 'tree-diff';
      host.append(diff);
      const before = original(item);
      const currentStats = stats(item);
      const preview = values => compare(diff, before, values);
      preview(currentStats);
      if (tree === 'breach') {
        const allStats = [...before, ...currentStats];
        const uniqueIds = [...new Set(allStats.map(s => s.statId))];
        const ignoredIds = uniqueIds.filter(sid => BREACH_IGNORED_CORE_STATS.has(sid));
        if (ignoredIds.length) {
          const warn = document.createElement('div');
          warn.className = 'tree-core-warn';
          warn.textContent = t.ignoredCoreBadge + ' · ' + ignoredIds.join(', ');
          host.append(warn);
        }
        const capBadges = [];
        for (const sid of uniqueIds) {
          if (sid === 'brequel_equipment_fruit_weapon_and_armour_X_lucky_socket_number_and_links_rolls'
              || sid === 'brequel_unique_fruit_weapon_and_armour_X_lucky_socket_number_and_links_rolls') {
            const sum = branchStatSum(item.breachBranch, sid);
            const over = Math.max(0, sum - 80);
            capBadges.push({ text: t.capSocketsBranch(sum, over), warn: over > 0 });
          } else if (sid === 'brequel_equipment_fruit_additional_item_level_%') {
            capBadges.push({ text: t.capIlvl, warn: false });
          } else if (sid === 'brequel_equipment_fruit_X_divine_rolls') {
            const sum = branchStatSum(item.breachBranch, sid);
            capBadges.push({ text: t.capDivine, warn: sum > 10 });
          } else if (sid === 'brequel_unique_fruit_X_lucky_rolls' || sid === 'brequel_currency_fruit_X_lucky_rolls') {
            const sum = branchStatSum(item.breachBranch, sid);
            capBadges.push({ text: t.capLucky, warn: sum > 5 });
          } else if (sid === 'brequel_currency_fruit_mutated_currency_chance_+%') {
            const sum = branchStatSum(item.breachBranch, sid);
            capBadges.push({ text: t.capMutCur, warn: sum > 713 });
          } else if (sid === 'brequel_unique_fruit_mutation_chance_+%') {
            const sum = branchStatSum(item.breachBranch, sid);
            capBadges.push({ text: t.capMutUniq, warn: sum > 375 });
          }
        }
        if (capBadges.length) {
          const strip = document.createElement('div');
          strip.className = 'tree-cap-badges';
          for (const b of capBadges) {
            const chip = document.createElement('span');
            chip.className = 'tree-cap-badge' + (b.warn ? ' is-warn' : '');
            chip.textContent = b.text;
            strip.append(chip);
          }
          host.append(strip);
        }
        const protectedStats = allStats.filter(s => s.isBooleanEnabler || s.isLockoutStat);
        for (const s of new Map(protectedStats.map(s => [s.statId, s])).values()) {
          const note = document.createElement('p');
          note.className = 'tree-meta';
          note.textContent = t.protected + ' · ' + (s.isBooleanEnabler ? t.enabler : t.lockout) + ' · ' + s.text;
          host.append(note);
        }
      } else {
        const allStats = [...before, ...currentStats];
        const uniqueIds = [...new Set(allStats.map(s => s.statId))];
        const displayOnlyIds = uniqueIds.filter(isTreeDisplayOnlyStat);
        if (displayOnlyIds.length) {
          const parts = [];
          if (displayOnlyIds.includes('display_mana_cost_reduction_%')) parts.push(t.displayManaHint);
          if (displayOnlyIds.some(sid => sid.startsWith('local_display_'))) parts.push(t.displayGrantedSkillHint);
          if (!parts.length) parts.push(t.displayGenericHint);
          const warn = document.createElement('div');
          warn.className = 'tree-core-warn';
          warn.textContent = `${t.displayOnlyBadge}: ${parts.join(' ')} (${displayOnlyIds.join(', ')})`;
          host.append(warn);
        }
      }
      admin?.editor(host, {
        tree, item, before: tree === 'breach' && !edit(item) ? currentStats : before,
        edit: edit(item), preview, refresh, signal, enablers: breachData.enablers,
        branchStatOthers: tree === 'breach' ? (sid => branchStatSum(item.breachBranch, sid, item.graphId)) : null
      });
    }
    function inspect() {
      const n = selected;
      inspector.replaceChildren();
      if (!n) {
        inspector.innerHTML = `<h3>${t.inspect}</h3><p>${t.select}</p><p>${t.controls}</p><p>${t.keys}</p>`;
        return;
      }
      inspector.innerHTML = `<div class="tree-meta">${state(n)}</div><h3>${escape(title(n))}</h3>
        ${status(n) ? `<span class="badge">${status(n)}</span>` : ''}
        <p>${n.scaffold ? t[n.kind + 'Note'] || t.breachNote : tree === 'breach' ? t.breachNote : t.note}</p>`;
      if (n.scaffold) {
        if (n.vanillaStats.length) {
          const box = document.createElement('div');
          box.className = 'tree-diff';
          compare(box, n.vanillaStats, n.vanillaStats);
          inspector.append(box);
        }
        return;
      }
      if (!n.effects.length || edit(n)) inspectItem(inspector, n);
      if (!n.effects.length) return;
      inspector.insertAdjacentHTML('beforeend', `<p class="tree-meta">${t.mastery}</p>`);
      for (const effect of n.effects) {
        const details = document.createElement('details');
        details.dataset.effect = effect.hash;
        details.open = selectedHash === effect.hash;
        if (overlay?.masteryByNode[n.graphId] === effect.hash) details.classList.add('tree-taken');
        details.innerHTML = `<summary>${t.effect} #${effect.hash} ${edit(effect) ? edit(effect).zeroed ? t.zero : t.modified : ''}
          <small>${escape(lines(effect.vanillaStats).join(' · ') || effect.id)}</small></summary>`;
        inspector.append(details);
        inspectItem(details, effect);
      }
      const open = inspector.querySelector('details[open]');
      if (open) side.scrollTop += open.getBoundingClientRect().top - side.getBoundingClientRect().top - 10;
    }
    function select(n, move = false, hash) {
      selected = n;
      selectedHash = hash;
      view.select(n, move);
      side.scrollTop = 0;
      inspect();
    }
    function search() {
      if (!graph) return;
      const q = input.value.trim().toLowerCase().replace(/^#/, '');
      results = q || onlyChanged || overlapOnly ? graph.nodes.filter(n => (!onlyChanged || changed.has(n)) && (!overlapOnly || overlap.has(n)) && index.get(n).includes(q)) : [];
      const exact = graph.byId.get(Number(q));
      if (exact && results.includes(exact)) results.unshift(...results.splice(results.indexOf(exact), 1));
      cursor = -1;
      find('output').textContent = q || onlyChanged || overlapOnly ? results.length : '';
      prev.disabled = next.disabled = !results.length;
      view.update(changed, q || onlyChanged || overlapOnly ? new Set(results) : null, ids);
    }
    function step(delta) {
      if (!results.length) return;
      cursor = ((cursor < 0 && delta < 0 ? 0 : cursor) + delta + results.length) % results.length;
      find('output').textContent = `${cursor+1}/${results.length}`;
      const n = results[cursor];
      select(n, true, overlapOnly && tree === 'character' ? overlay.masteryByNode[n.graphId] : undefined);
    }
    const panel = find('.tree-breach');
    let breachData;
    function renderBreach() {
      if (!panel) return;
      const { branchPointCaps: caps, globalNodePowerMultiplier: power, rewardTuning: rewards } = config.breach;
      const { breachBranches, serverClamps: limits } = breachData;
      const fields = ['rareMinAffixes', 'rareMaxAffixTier', 'extraDivineRerolls', 'rareToUniqueUpgradeChancePct', 'foulbornChanceOverridePct'];
      const chips = breachBranches.map(b => t.branchNames[b.index] + ' ' + b.vanillaCap +
        (caps[b.index] == null ? '' : ' → ' + caps[b.index]));
      chips.push(t.power + ' ×' + power);
      if (rewards.enabled) {
        chips.push(t.rewards + ' · ' + t.enabled);
        fields.forEach((key, i) => {
          if (rewards[key] !== (i === 4 ? -1 : 0)) chips.push(t.rewardFields[i] + ' ' + rewards[key]);
        });
      }
      panel.hidden = false;
      panel.innerHTML = `<summary><strong>${admin ? t.breachSettings : t.breach}</strong>
        ${chips.map(c => `<span>${escape(c)}</span>`).join('')}</summary>
        <div class="breach-content"><p>${t.breachNote}</p><p>${t.powerNote}</p>
          <details><summary>${t.limits}</summary><p>Lucky ${limits.luckyRolls}
        · Divine ${limits.divineRolls} · ${t.chances} ${limits.mutationChance*100}% / ${limits.mutatedCurrency*100}%
        · ${t.sockets} ${limits.luckySockets} · ilvl ${limits.itemLevel}</p></details></div>`;
      admin?.settings(panel.lastElementChild, config.breach, breachBranches, fields, refresh);
    }

    function update() {
      highlight();
      if (tree === 'breach' && panel && panel.hidden) renderBreach();
      download.hidden = !admin && !breachData.activeEdits &&
        ![config.characterNodes, config.masteryEffects, config.atlasNodes].some(v => Object.keys(v).length);
      changed.clear();
      index.clear();
      const entries = [];
      for (const n of graph.nodes) {
        const items = [n, ...n.effects];
        const mods = items.map(edit).filter(Boolean);
        if (tree === 'breach' && !mods.length && stats(n).some((s, i) => s.value !== n.vanillaStats[i]?.value))
          changed.set(n, false);
        if (mods.length) changed.set(n, mods.some(m => m.zeroed));
        if (edit(n) || tree === 'breach' && changed.has(n)) entries.push([n, title(n) + ' · #' + n.graphId]);
        const text = items.flatMap(it => [it.id, id(it), ...[...it.vanillaStats, ...stats(it)].map(s => s.statId + ' ' + statText(s) + ' ' + s.value)]);
        index.set(n, [title(n), kind(n), n.branch, ...text].join(' ').toLowerCase());
      }
      // Keep pre-existing overrides on hidden service nodes reachable for reset.
      for (const n of graph.decorations) if (edit(n)) {
        entries.push([n, title(n) + ' · #' + n.graphId]);
        changed.set(n, edit(n).zeroed);
      }
      if (tree === 'character') for (const key of Object.keys(config.masteryEffects)) {
        const n = [...overlap].find(n => overlay.masteryByNode[n.graphId] === +key) || graph.byHash.get(+key);
        if (overlapOnly && (!n || overlay.masteryByNode[n.graphId] !== +key)) continue;
        if (n) entries.push([n, `${kind(n)} #${key} · ${title(n)}`, +key]);
      }
      if (overlapOnly) {
        for (let i = entries.length - 1; i >= 0; i--) if (!overlap.has(entries[i][0])) entries.splice(i, 1);
      }
      list.innerHTML = `<strong>${t.changes} · ${entries.length}</strong><div></div>`;
      const links = list.lastElementChild;
      if (!entries.length) links.textContent = t.empty;
      for (const [n, label, hash] of entries) {
        const btn = document.createElement('button');
        btn.textContent = label;
        btn.onclick = () => select(n, true, hash);
        links.append(btn);
      }
      list.hidden = !!admin && !onlyChanged && !overlapOnly;
      search();
      inspect();
    }
    async function refresh(hash) {
      if (signal.aborted) return;
      const token = ++sequence;
      const current = tree;
      const res = await request('/api/trees/config', { signal, cache: 'no-store' });
      if (signal.aborted || token !== sequence) return;
      if (!res.ok || !res.data?.ok) return failure();
      ({ config, vanilla, formatted, breach: breachData } = res.data);
      onConfig?.(config, breachData);
      if (!graph) return load(current);
      if (current === 'breach' && panel) renderBreach();
      const scroll = side.scrollTop;
      selectedHash = hash;
      update();
      side.scrollTop = scroll;
    }
    function failure() {
      message.hidden = false;
      message.innerHTML = `${t.failed} <button class="btn">${t.retry}</button>`;
      message.querySelector('button').onclick = () => load(tree);
    }
    async function load(key, jump) {
      const token = ++sequence;
      tree = embedded ? 'breach' : key;
      key = tree;
      graph = selected = selectedHash = null;
      download.hidden = true;
      if (badge) badge.hidden = true;
      view.show(null);
      list.replaceChildren();
      inspector.replaceChildren();
      tip.hidden = true;
      message.textContent = t.loading;
      message.hidden = false;
      canvas.setAttribute('aria-label', t[key]);
      if (panel) {
        panel.hidden = true;
        panel.open = false;
      }
      const buildBox = find('.tree-build');
      if (buildBox) buildBox.hidden = key === 'breach';
      find('.key-build').hidden = key === 'breach';
      if (key === 'breach') overlapOnly = false;
      find('.key-mastery').hidden = find('.key-jewel').hidden = key !== 'character';
      find('.key-womb').hidden = key !== 'breach';
      find('.key-gate').hidden = key !== 'atlas';
      for (const btn of host.querySelectorAll('[data-tree]')) {
        btn.classList.toggle('active', key === btn.dataset.tree);
        btn.setAttribute('aria-pressed', String(key === btn.dataset.tree));
      }
      input.value = find('output').textContent = '';
      branch.replaceChildren(new Option(t.branch, ''));
      const controls = [prev, next, branch, input, only, reset].filter(Boolean);
      controls.forEach(el => el.disabled = true);
      try {
        const [g, res] = await Promise.all([loadGraph(key, request, signal),
          request('/api/trees/config', { signal, cache: 'no-store' })]);
        if (signal.aborted || token !== sequence) return;
        if (!res.ok || !res.data?.ok) return failure();
        ({ config, vanilla, formatted, breach: breachData } = res.data);
        onConfig?.(config, breachData);
        graph = g;
        if (key === 'atlas') {
          for (const b of graph.branches) {
            const c = b.cluster;
            c.name = c.rule[lang === 'ru' ? 3 : 2];
            b.name = c.name + b.suffix;
            for (const n of c.members) n.branch = c.name;
          }
          graph.branches.sort((a,b) => a.name.localeCompare(b.name, lang, { numeric: true }));
        }
        if (key === 'breach') {
          for (const b of graph.branches) b.name = t.branchNames[b.key];
          for (const n of graph.nodes) n.branch = t.branchNames[n.breachBranch];
          for (const n of graph.scaffold) n.branch = t.branchNames[n.breachBranch];
        }
      } catch {
        if (!signal.aborted && token === sequence) failure();
        return;
      }
      controls.forEach(el => el.disabled = false);
      message.hidden = true;
      let group;
      graph.branches.forEach(({ type, name }, i) => {
        if (group?.label !== t[type]) {
          group = document.createElement('optgroup');
          group.label = t[type];
          branch.append(group);
        }
        group.append(new Option(name, i));
      });
      view.show(graph);
      update();
      if (jump?.targetKey) {
        const hash = jump.view === 'mastery' ? +jump.targetKey : undefined;
        select(hash == null ? graph.byId.get(+jump.targetKey) : graph.byHash.get(hash), true, hash);
      }
    }
    admin?.tools(find('.tree-files'), () => ({ tree, graph, config, query: input.value }), refresh, signal);
    const reset = admin?.reset(find('.tree-tools'), () => tree, refresh);
    for (const btn of host.querySelectorAll('[data-tree]')) btn.onclick = () => {
      bsStorage.setSubtab(storage, 'trees', btn.dataset.tree);
      if (tree !== btn.dataset.tree) load(btn.dataset.tree);
    };
    branch.onchange = () => {
      if (branch.value) view.focus(graph.branches[+branch.value].box);
      branch.value = '';
    };
    only.onclick = () => {
      onlyChanged = !onlyChanged;
      only.setAttribute('aria-pressed', String(onlyChanged));
      list.hidden = !!admin && !onlyChanged && !overlapOnly;
      side.scrollTop = 0;
      search();
    };
    input.oninput = search;
    input.onkeydown = e => { if (e.key === 'Enter') step(e.shiftKey ? -1 : 1); };
    prev.onclick = () => step(-1);
    next.onclick = () => step(1);
    minus.onclick = () => view.zoom(1/1.5);
    plus.onclick = () => view.zoom(1.5);
    fit.onclick = () => view.focus();
    document.addEventListener('keydown', e => {
      if (!graph || signal.aborted || !host.offsetWidth || e.altKey || e.ctrlKey || e.metaKey ||
          e.target.closest('input,textarea,select,[contenteditable]') || document.querySelector('dialog[open]')) return;
      if (embedded && !host.contains(document.activeElement) && !view.isWheelActive()) return;
      switch (e.code) {
        case 'Slash': input.focus(); input.select(); break;
        case 'KeyF': view.focus(); break;
        case 'Escape': select(null); break;
        case 'BracketLeft': step(-1); break;
        case 'BracketRight': step(1); break;
        default: return;
      }
      e.preventDefault();
    }, { signal });
    const pending = load(tree, target);
    pending.refresh = () => refresh(selectedHash);
    pending.getState = () => ({ tree, graph, config, selected, selectedHash });
    return pending;
  };
})();
