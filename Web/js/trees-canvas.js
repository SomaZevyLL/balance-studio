'use strict';

const TREE_I18N = {
  ru: {
    breach: 'Брич', breachBranches: 'Ветки Брича', branchNames: ['Снаряжение', 'Валюта', 'Уники', 'Разное'],
    breachSettings: 'Настройки Брича', points: 'Очки', nodeCount: 'узлов', power: 'Сила узлов', rewards: 'Награды',
    enabled: 'Включено', enabler: 'Переключатель', lockout: 'Блокировка', protected: 'Защита от множителя',
    rewardFields: ['Мин. аффиксов', 'Макс. тир', 'Доп. Divine', 'Редкий → уник, %', 'Foulborn, %'],
    breachNote: 'Сервер применяет изменения сразу. Подсказки клиента остаются исходными. Тюнинг действует на награды, выпавшие на землю при открытом дереве. У Grasping Coffer остаётся 20% Foulborn.',
    powerNote: 'Множитель пропускает переключатели, блокировки и узлы с ручной правкой.',
    limits: 'Пределы ядра', chances: 'мутация / валюта', sockets: 'гнёзда',
    rewardNote: '0 отключает лимит. Аффиксы ограничены базой предмета. Foulborn −1 оставляет исходный шанс, 0 отключает мутации.',
    semantic: 'Цвета категорий', socket: 'Гнездо', gate: 'Врата',
    overlay: 'Персонаж', off: 'Нет', overlap: 'Только затронутые у этого персонажа', build: 'Билд',
    export: 'Экспорт JSON', small: 'Малый', notable: 'Значимый', keystone: 'Ключевой', emblem: 'Мастерство',
    keys: '/ — поиск · F — вписать · [ ] — результаты · Esc — снять выбор',
    character: 'Персонаж и Восхождения', atlas: 'Атлас', branch: 'К ветке…', atlasGroups: 'Группы Атласа',
    ascendancies: 'Восхождения', descendancies: 'Вторые Восхождения', fit: 'Вписать', zoomIn: 'Приблизить', zoomOut: 'Отдалить',
    search: 'Название, ID или характеристика', prev: 'Назад', next: 'Далее', only: 'Только изменённые',
    changes: 'Изменения', empty: 'В этом дереве пока нет изменений.', modified: 'Изменено', zero: 'Обнулено',
    inspect: 'Сведения об узле', select: 'Выберите узел на дереве или найдите его через поиск.',
    controls: 'Колесо мыши меняет масштаб. Перетащите полотно, чтобы переместиться.',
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
    breachNote: 'Changes apply immediately on the server. Client tooltips stay vanilla. Tuning affects ground rewards while the tree is open. Grasping Coffer keeps its 20% Foulborn chance.',
    powerNote: 'Scaling skips enablers, lockouts and manually edited nodes.',
    limits: 'Server limits', chances: 'mutation / currency', sockets: 'sockets',
    rewardNote: '0 disables the limit. Affixes depend on the base. Foulborn −1 keeps the original chance, 0 disables mutations.',
    semantic: 'Semantic Colors', socket: 'Jewel Socket', gate: 'Gateway',
    overlay: 'Character Overlay', off: 'None', overlap: 'Only modified nodes in this build', build: 'Build',
    export: 'Export JSON', small: 'Small', notable: 'Notable', keystone: 'Keystone', emblem: 'Mastery',
    keys: '/ Search · F Fit · [ ] Results · Esc Clear selection',
    character: 'Character & Ascendancies', atlas: 'Atlas', branch: 'Jump to branch…', atlasGroups: 'Atlas groups',
    ascendancies: 'Ascendancies', descendancies: 'Descendancies', fit: 'Fit', zoomIn: 'Zoom in', zoomOut: 'Zoom out',
    search: 'Name, ID or stat', prev: 'Previous', next: 'Next', only: 'Modified only',
    changes: 'Changes', empty: 'No changes in this tree yet.', modified: 'Modified', zero: 'Zeroed',
    inspect: 'Node inspector', select: 'Select a node on the tree or find it using search.',
    controls: 'Scroll to zoom. Drag the canvas to pan.',
    before: 'Before', after: 'After', none: 'No stats', loading: 'Loading tree…',
    failed: 'Could not load the tree.', retry: 'Retry', effect: 'Effect',
    note: 'The game client shows original descriptions. The server applies changes immediately, or on new maps for the Atlas.',
    mastery: 'Changes to a mastery effect apply to every group where it is selected.'
  }
};

const mountTrees = (() => {
  const graphs = new Map();
  const cell = 240;
  const radii = { normal: 15, notable: 27, keystone: 43, mastery: 29, jewel: 25,
    classStart: 34, ascendancyStart: 33 };
  const minimum = { normal: 1, notable: 2.2, keystone: 4.6, mastery: 2, jewel: 2, classStart: 3, ascendancyStart: 3 };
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
    [/minion|totem|golem|spectre|zombie/i, 'minion'],
    [/energy shield|mana|reserv/i, 'mana'],
    [/\blife\b|regen|leech|recovery/i, 'life'],
    [/armour|evasion|block|suppress|resist|fortif|defen/i, 'defence'],
    [/\bfire\b|burning|ignite/i, 'fire'], [/cold|chill|freeze/i, 'cold'],
    [/lightning|shock/i, 'lightning'], [/chaos|poison|wither/i, 'chaos'],
    [/crit|physical|impale|bleed/i, 'physical']
  ];
  const mechanics = [
    [/anarchy|rogue exile/i, 'physical', 'Rogue Exiles', 'Изгнанники'],
    [/bestiary|einhar/i, 'life', 'Bestiary', 'Бестиарий'],
    [/beyond/i, 'fire', 'Beyond', 'Иномирье'],
    [/ultimatum/i, 'ritual', 'Ultimatum', 'Ультиматум'],
    [/labyrinth/i, 'maps', 'Labyrinth', 'Лабиринт'],
    [/synthesis/i, 'mana', 'Synthesis', 'Синтез'],
    [/torment/i, 'harvest', 'Torment', 'Мучения'],
    [/vaal/i, 'blood', 'Vaal', 'Ваал'],
    [/kalguur|settlers/i, 'maps', 'Kalguur', 'Калгуур'],
    [/memory/i, 'mastery', 'Memories', 'Воспоминания'],
    [/mercenar/i, 'steel', 'Mercenaries', 'Наёмники'],
    [/divination/i, 'essence', 'Divination Cards', 'Гадальные карты'],
    [/elder.?shaper/i, 'boss', 'Elder & Shaper', 'Древний и Создатель'],
    [/conqueror/i, 'boss', 'Conquerors', 'Завоеватели'],
    [/item quantity/i, 'maps', 'Item Quantity', 'Количество предметов'],
    [/monsterdamage/i, 'physical', 'Monster Damage', 'Урон монстров'],
    [/monsterlife/i, 'life', 'Monster Life', 'Жизнь монстров'],
    [/harvest|lifeforce|sacred grove/i, 'harvest', 'Harvest', 'Жатва'],
    [/breach/i, 'breach', 'Breach', 'Разлом'], [/abyss/i, 'abyss', 'Abyss', 'Бездна'],
    [/essence/i, 'essence', 'Essence', 'Сущности'], [/legion/i, 'legion', 'Legion', 'Легион'],
    [/blight/i, 'blight', 'Blight', 'Скверна'], [/ritual/i, 'ritual', 'Ritual', 'Ритуал'],
    [/delirium/i, 'delirium', 'Delirium', 'Делириум'], [/expedition/i, 'expedition', 'Expedition', 'Экспедиция'],
    [/delve|sulphite/i, 'delve', 'Delve', 'Спуск'], [/heist|blueprint/i, 'heist', 'Heist', 'Кража'],
    [/betrayal|syndicate/i, 'betrayal', 'Betrayal', 'Предательство'],
    [/incursion|alva/i, 'incursion', 'Incursion', 'Вторжение'],
    [/tangle|eater of worlds/i, 'eater', 'Eater of Worlds', 'Пожиратель миров'],
    [/cleansing.?fire|searing exarch/i, 'exarch', 'Searing Exarch', 'Пламенный экзарх'],
    [/maven/i, 'boss', 'Maven', 'Мейвен'], [/pinnacle|^boss$/i, 'boss', 'Bosses', 'Боссы'],
    [/kirac/i, 'maps', 'Kirac', 'Кирак'], [/scarab/i, 'maps', 'Scarabs', 'Скарабеи'],
    [/shrine|domination/i, 'steel', 'Shrines', 'Святилища'], [/strongbox/i, 'steel', 'Strongboxes', 'Ларцы'],
    [/map tier|map drop|maps found/i, 'maps', 'Maps', 'Карты']
  ];
  const classify = (rules, text) => rules.find(([pattern]) => pattern.test(text));
  const statIds = n => n.vanillaStats.map(s => s.statId.replaceAll('_', ' ')).join(' ');

  function characterTone(n) {
    if (n.kind === 'normal' && n.vanillaStats.length === 1 && n.vanillaStats[0].value === 10)
      return attributes[n.name];
    if (n.kind !== 'notable' && n.kind !== 'mastery') return;
    return (classify(categories, n.name) || classify(categories, statIds(n)))?.[1];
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


  // Translate whole branches together with their orbit centers. The two largest occupy the upper row.
  function layoutBreach(data, nodes, groups, branches) {
    const gap = 360;
    const parts = data.breachBranches.map(({ index }) => {
      const members = nodes.filter(n => n.breachBranch === index);
      return { members, box: bounds(members), tone: ['steel', 'blight', 'breach', 'harvest'][index] };
    });
    let top = 0, width = 0;
    for (const row of [[0, 2], [1, 3]]) {
      const height = Math.max(...row.map(i => parts[i].box.h));
      const span = row.reduce((sum, i) => sum + parts[i].box.w, gap);
      width = Math.max(width, span);
      let left = -span / 2;
      for (const key of row) {
        const { members, box, tone } = parts[key];
        const x = left + box.w/2, y = top + height/2;
        const dx = x - box.x, dy = y - box.y;
        for (const g of new Set(members.map(n => groups.get(n.groupId)))) { g.x += dx; g.y += dy; }
        for (const n of members) { n.x += dx; n.y += dy; n.tone = tone; }
        branches[key] = { type: 'breachBranches', key, tone, box: { ...box, x, y },
          slot: { w: box.w, frameHeight: box.h } };
        left += box.w + gap;
      }
      top += height + gap;
    }
    return { x: 0, y: (top - gap)/2, w: width, h: top };
  }

  function prepare(data) {
    const grid = new Map(), byId = new Map(), effects = new Map(), byHash = new Map();
    const groups = new Map(data.groups.map(g => [g.groupId, g]));
    // Mastery centers also carry isJustIcon, but own selectable effects.
    const nodes = [];
    const decorations = [];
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
    const box = breach ? layoutBreach(data, nodes, groups, branches) : atlas ? bounds(nodes) : layoutIslands(data, nodes, groups, branches);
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
    const paths = new Path2D(), edges = [], gates = [];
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
      edges.push({ a, b, path });
    }
    for (const [from, to] of data.gates) {
      const a = byId.get(from), b = byId.get(to);
      if (a && b) gates.push({ a, b });
    }
    for (const n of decorations) byId.set(n.graphId, n);
    nodes.sort((a, b) => radii[a.kind] - radii[b.kind]);
    return { nodes, decorations, grid, paths, edges, gates, byId, byHash, branches, clusters, labels: data.labels, box };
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

  function viewport(canvas, signal, onSelect, tooltip, lang, semantic) {
    const ctx = canvas.getContext('2d');
    const css = getComputedStyle(document.documentElement);
    const color = key => css.getPropertyValue('--' + key).trim();
    const gold = color('accent-hi'), blue = color('info'), red = color('danger-hi');
    const ink = color('surface-0'), line = color('border-hi'), pale = color('muted'), white = color('text');
    const modified = color('tree-modified'), bright = color('poe-rare'), surface = color('surface-2');
    const palette = new Map();
    function tint(key) {
      if (!palette.has(key)) palette.set(key, color('tree-' + key));
      return palette.get(key);
    }
    let allocated = new Set(), activePath = new Path2D(), mutedPath = new Path2D();
    let width, height, ratio, graph, camera, flight, frame, drag, hovered, selected;
    let changed = new Map(), matches = null;
    const fit = box => {
      // Leave the entire bottom row clear even when the legend wraps.
      const dock = Math.max(...[...canvas.parentElement.querySelectorAll('.tree-key,.tree-zoom')].map(el => el.offsetHeight)) + 16;
      const top = graph?.branches[0]?.type === 'breachBranches' ? 22 : 56;
      const z = Math.min(.65, Math.max(1, width - 32) / box.w, Math.max(1, height - top - dock) / box.h);
      return { x: box.x, y: box.y + (dock - top) / (2*z), z };
    };
    function radius(n) {
      if (n.isAtlasWormhole) return Math.max(3.5, 29 * camera.z);
      const min = n.ascendancyKey != null || n.descendancyKey != null
        ? Math.min(minimum[n.kind], 100 * camera.z) : minimum[n.kind];
      return Math.max(min, radii[n.kind] * camera.z);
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
      let stroke = n.isAtlasWormhole ? tint('portal') : k === 'jewel' ? tint('socket') :
        k === 'mastery' ? tint('mastery') : k === 'normal' ? core || pale : k === 'keystone' ? bright : gold;
      if (attrs) {
        stroke = ctx.createLinearGradient(x-r, y, x+r, y);
        attrs.forEach((attr, i) => stroke.addColorStop(i / Math.max(1, attrs.length-1), tint(attr)));
      }
      ctx.globalAlpha = matches && !match && n !== selected && n !== hovered ? .18 : n.isExpansion && k !== 'jewel' ? .55 : 1;
      if (k === 'keystone') glow(x, y, r*2.2, gold, .85);
      else if (k === 'mastery' || n.isAtlasWormhole) glow(x, y, r*1.7, stroke, .38);
      const weight = Math.max(1, Math.min(3, r / 6));
      ctx.lineWidth = weight;
      ctx.strokeStyle = stroke;
      ctx.fillStyle = n.isAtlasWormhole ? surface : k === 'normal' ? core || (r < 2 ? pale : ink) : ink;
      ctx.beginPath();
      if (n.isAtlasWormhole) {
        ctx.moveTo(x, y-r);
        ctx.lineTo(x+r, y);
        ctx.lineTo(x, y+r);
        ctx.lineTo(x-r, y);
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
      if (k === 'keystone' || k === 'notable' && r >= 3) {
        ctx.shadowColor = stroke;
        ctx.shadowBlur = k === 'keystone' ? 14 : 5;
      }
      ctx.stroke();
      ctx.shadowBlur = 0;
      if (n.isAtlasWormhole) ring(x, y, r*.46, stroke, weight);
      else if (k === 'keystone' || start) {
        ring(x, y, r*.66, stroke, weight);
        ctx.beginPath();
        ctx.arc(x, y, r*.42, 0, circle);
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
      } else if (k === 'notable' || k === 'mastery') {
        if (core) {
          ctx.fillStyle = core;
          ctx.beginPath();
          ctx.arc(x, y, r*.66, 0, circle);
          ctx.fill();
        } else if (k === 'notable' && r > 4) ring(x, y, r*.57, stroke, weight);
        if (k === 'mastery') {
          ring(x, y, r*1.2, stroke, .7);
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
        ctx.shadowColor = blue;
        ctx.shadowBlur = 8;
        ring(x, y, r + 1.5, blue, 2.5);
        ctx.shadowBlur = 0;
      }
      if (changed.has(n) && (!matches || match || n === selected || n === hovered)) {
        const zero = changed.get(n);
        ctx.shadowColor = zero ? red : modified;
        ctx.shadowBlur = 7;
        if (zero) ctx.setLineDash([4, 3]);
        ring(x, y, r + 5, zero ? red : modified, 2.5);
        ctx.setLineDash([]);
        ctx.shadowBlur = 0;
        if (zero) {
          ctx.beginPath();
          ctx.moveTo(x-r-2, y+r+2);
          ctx.lineTo(x+r+2, y-r-2);
          ctx.stroke();
        }
      }
      if (match) ring(x, y, r + (changed.has(n) ? 8 : 4), white, 1.6);
      if (n === selected || n === hovered) {
        ctx.globalAlpha = 1;
        ring(x, y, r + (match ? 11 : 9), white, n === selected ? 2.5 : 1);
      }
    }
    function islands() {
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
      ctx.lineWidth = Math.max(5, 1/camera.z);
      ctx.stroke(graph.paths);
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
      for (const n of graph.nodes) if (n !== selected && n !== hovered) node(n);
      if (selected) node(selected);
      if (hovered && hovered !== selected) node(hovered);
      ctx.globalAlpha = 1;
    }
    function resize() {
      width = canvas.clientWidth;
      height = canvas.clientHeight;
      ratio = window.devicePixelRatio || 1;
      canvas.width = Math.round(width * ratio);
      canvas.height = Math.round(height * ratio);
      if (graph && (!camera || graph.branches[0]?.type === 'breachBranches' && !selected && !flight)) camera = fit(graph.box);
      invalidate();
    }
    const observer = new ResizeObserver(resize);
    observer.observe(canvas);
    window.addEventListener('resize', resize, { signal });
    resize();
    signal.addEventListener('abort', () => {
      observer.disconnect();
      cancelAnimationFrame(frame);
    }, { once: true });

    function hit(px, py) {
      const x = camera.x + (px-width/2)/camera.z, y = camera.y + (py-height/2)/camera.z;
      let nearest = null, best = Infinity;
      const reach = Math.max(56, 7/camera.z);
      for (let i = Math.floor((x-reach)/cell); i <= Math.floor((x+reach)/cell); i++)
        for (let j = Math.floor((y-reach)/cell); j <= Math.floor((y+reach)/cell); j++)
          for (const n of graph.grid.get(cellKey(i, j)) || []) {
            const distance = Math.hypot(x-n.x, y-n.y) * camera.z;
            if (distance < best && distance <= Math.max(6, radius(n)+2)) {
              best = distance;
              nearest = n;
            }
          }
      return nearest;
    }
    function hover(n, e) {
      if (hovered !== n) {
        hovered = n;
        invalidate();
      }
      tooltip(n, e);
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
      flight = null;
      hover(null);
      const z = Math.max(fit(graph.box).z*.75, Math.min(1.6, camera.z * factor));
      camera.x += (x-width/2) * (1/camera.z - 1/z);
      camera.y += (y-height/2) * (1/camera.z - 1/z);
      camera.z = z;
      invalidate();
    }
    canvas.onwheel = e => {
      e.preventDefault();
      zoom(Math.exp(-e.deltaY * .0016), e.offsetX, e.offsetY);
    };
    canvas.onpointerdown = e => {
      if (!graph || e.button !== 0) return;
      flight = null;
      canvas.setPointerCapture(e.pointerId);
      drag = { x: e.clientX, y: e.clientY, start: { ...camera } };
      hover(null);
    };
    canvas.onpointermove = e => {
      if (!graph) return;
      if (!drag) return hover(hit(e.offsetX, e.offsetY), e);
      const dx = e.clientX - drag.x, dy = e.clientY - drag.y;
      if (Math.hypot(dx, dy) > 3) drag.moved = true;
      camera.x = drag.start.x - dx / camera.z;
      camera.y = drag.start.y - dy / camera.z;
      invalidate();
    };
    canvas.onpointerleave = () => hover(null);
    canvas.onpointercancel = () => { drag = null; };
    canvas.onpointerup = e => {
      if (drag && !drag.moved) onSelect(hit(e.offsetX, e.offsetY));
      drag = null;
    };
    return {
      show(g) {
        graph = g;
        drag = selected = hovered = flight = null;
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
        invalidate();
      },
      select(n, move) {
        selected = n;
        if (move && n) fly({ x: n.x, y: n.y, z: Math.max(.45, camera.z) });
        invalidate();
      },
      focus(box) { if (graph) fly(fit(box || graph.box)); },
      zoom
    };
  }

  return function mount(host, { lang, tree, target, request, signal, storage, admin }) {
    const t = TREE_I18N[lang];
    const semanticKey = admin ? 'bs_admin_trees_semantic' : 'bs_portal_trees_semantic';
    let semantic = window.bsStorage.get(semanticKey) !== '0';
    tree = bsStorage.resolveSubtab(storage, 'trees', tree, ['character', 'atlas', 'breach']);
    let graph, config, vanilla, formatted, overlay, selected, selectedHash, sequence = 0, results = [], cursor = -1;
    const changed = new Map(), index = new Map();
    host.innerHTML = `<div class="tree-view">
      <div class="tree-tools">
        <div class="tree-switch">
          <button class="btn" data-tree="character">${t.character}</button>
          <button class="btn" data-tree="atlas">${t.atlas}</button>
          <button class="btn" data-tree="breach" data-sub="breach">${t.breach}</button>
        </div>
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
      <details class="tree-breach" hidden></details>
      <div class="tree-body">
        <div class="tree-map">
          <canvas aria-label="${t[tree]}"></canvas>
          <div class="tree-message" role="status"></div>
          <div class="tree-tip" hidden></div>
          <div class="tree-build">
            <select aria-label="${t.overlay}"><option value="">${t.overlay} · ${t.off}</option></select>
            <button class="btn btn-sm" aria-pressed="false" title="${t.overlap}" hidden></button>
          </div>
          <div class="tree-zoom">
            <button class="btn" title="${t.zoomOut}">−</button>
            <button class="btn">${t.fit}</button>
            <button class="btn" title="${t.zoomIn}">+</button>
          </div>
          <div class="tree-key"><span>${t.small}</span><span>${t.notable}</span><span>${t.keystone}</span>
            <span class="key-mastery">${t.emblem}</span><span class="key-jewel">${t.socket}</span><span class="key-gate">${t.gate}</span>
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
    const view = viewport(canvas, signal, select, tooltip, lang, semantic);
    const colors = find('.tree-semantic');
    colors.onclick = () => {
      semantic = !semantic;
      colors.setAttribute('aria-pressed', String(semantic));
      window.bsStorage.set(semanticKey, semantic ? '1' : '0');
      view.colors(semantic);
    };
    const kind = n => graph.labels[n.kind][lang];
    const bucket = item => item.hash != null ? 'masteryEffects' : tree + 'Nodes';
    const id = item => item.hash ?? item.graphId;
    const edit = item => (tree === 'breach' ? config.breach.nodeOverrides : config[bucket(item)])[id(item)];
    const original = item => vanilla[bucket(item)][id(item)] || item.vanillaStats;
    const stats = item => formatted[bucket(item)][id(item)] ?? original(item);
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
      badge.hidden = !overlay;
      badge.textContent = t.modified + ' ' + overlap.size + ' / ' + ids.size;
      badge.setAttribute('aria-pressed', String(overlapOnly));
    }
    badge.onclick = () => {
      if (!graph) return;
      overlapOnly = !overlapOnly;
      update();
      if (overlapOnly && results.length) step(1);
    };
    async function characters() {
      const res = await request('/api/trees/characters', { signal, cache: 'no-store' });
      if (!res.ok || signal.aborted) return;
      for (const r of res.data.characters) {
        const query = new URLSearchParams({ account: r.account, name: r.name, lang });
        roster.append(new Option(r.name + ' · ' + r.level + ' ' + (r.ascendancyName || r.className) + ' · ' + r.league, String(query)));
      }
    }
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
    const status = n => changed.has(n) ? changed.get(n) ? t.zero : t.modified : '';
    const state = n => `${kind(n)} · #${n.graphId}${n.branch ? ' · ' + escape(n.branch) : ''}`;
    let onlyChanged = false;
    function tooltip(n, e) {
      tip.hidden = !n;
      if (!n) return;
      const summary = (n.effects.length ? n.effects : [n]).flatMap(item =>
        lines(stats(item)));
      tip.textContent = [title(n), [kind(n), '#' + n.graphId, status(n)].filter(Boolean).join(' · '),
        ...summary.slice(0, 3)].join('\n');
      tip.style.left = Math.max(0, e.offsetX + tip.offsetWidth + 18 > canvas.clientWidth ? e.offsetX - tip.offsetWidth - 12 : e.offsetX + 14) + 'px';
      tip.style.top = Math.max(0, Math.min(e.offsetY + 14, canvas.clientHeight - tip.offsetHeight - 4)) + 'px';
    }
    function compare(host, before, after) {
      const show = (values, other) => lines(values).map(text => {
        const same = values.filter(s => statText(s) === text).every(s =>
          other.some(v => s.statId === v.statId && s.value === v.value && statText(v) === text));
        return `<div class="${same ? '' : 'tree-delta'}">${escape(text)}</div>`;
      }).join('') || t.none;
      host.innerHTML = `<div><b>${t.before}</b>${show(before, after)}</div><span>→</span><div><b>${t.after}</b>${show(after, before)}</div>`;
    }
    function inspectItem(host, item) {
      const diff = document.createElement('div');
      diff.className = 'tree-diff';
      host.append(diff);
      const before = original(item);
      const preview = values => compare(diff, before, values);
      preview(stats(item));
      if (tree === 'breach') {
        const protectedStats = [...before, ...stats(item)].filter(s => s.isBooleanEnabler || s.isLockoutStat);
        for (const s of new Map(protectedStats.map(s => [s.statId, s])).values()) {
          const note = document.createElement('p');
          note.className = 'tree-meta';
          note.textContent = t.protected + ' · ' + (s.isBooleanEnabler ? t.enabler : t.lockout) + ' · ' + s.text;
          host.append(note);
        }
      }
      admin?.editor(host, { tree, item, before: tree === 'breach' && !edit(item) ? stats(item) : before,
        edit: edit(item), preview, refresh, signal, enablers: breachData.enablers });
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
        <p>${tree === 'breach' ? t.breachNote : t.note}</p>`;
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
      if (tree === 'breach' && panel.hidden) renderBreach();
      download.hidden = !admin && !breachData.activeEdits &&
        ![config.characterNodes, config.masteryEffects, config.atlasNodes].some(v => Object.keys(v).length);
      changed.clear();
      index.clear();
      const entries = [];
      for (const n of graph.nodes) {
        const items = [n, ...n.effects];
        const mods = items.map(edit).filter(Boolean);
        if (tree === 'breach' && !mods.length && stats(n).some((s, i) => s.value !== n.vanillaStats[i].value))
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
      if (!graph) return load(current);
      if (current === 'breach') renderBreach();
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
      tree = key;
      graph = selected = selectedHash = null;
      download.hidden = badge.hidden = true;
      view.show(null);
      list.replaceChildren();
      inspector.replaceChildren();
      tip.hidden = true;
      message.textContent = t.loading;
      message.hidden = false;
      canvas.setAttribute('aria-label', t[key]);
      panel.hidden = true;
      panel.open = false;
      find('.tree-build').hidden = find('.key-build').hidden = key === 'breach';
      if (key === 'breach') overlapOnly = false;
      find('.key-mastery').hidden = find('.key-jewel').hidden = key !== 'character';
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
    return load(tree, target);
  };
})();
