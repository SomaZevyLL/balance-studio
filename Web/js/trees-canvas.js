'use strict';

const TREE_I18N = {
  ru: {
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
    for (const e of data.masteryEffects) for (const id of e.groupIds) {
      if (!effects.has(id)) effects.set(id, []);
      effects.get(id).push(e);
    }
    for (const n of nodes) {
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
    const branches = [];
    for (const [type, field] of [['ascendancies', 'ascendancyKey'], ['descendancies', 'descendancyKey'], ['atlasGroups', 'atlasGroup']]) {
      for (const item of data[type]) {
        const members = nodes.filter(n => n[field] === item.key);
        if (!members.length) continue;
        const name = item.name || item.id;
        const clusters = type === 'atlasGroups' ? [...new Set(members.map(n => n.groupId))] : [];
        if (clusters.length > 1) {
          clusters.forEach((groupId, i) => branches.push({
            type, key: item.key, groupId, name: name + ' · ' + (i + 1), box: bounds(members.filter(n => n.groupId === groupId))
          }));
        } else branches.push({ type, key: item.key, name, box: bounds(members) });
        for (const n of members) n.branch = name;
      }
    }
    nodes.sort((a, b) => radii[a.kind] - radii[b.kind]);
    return { nodes, decorations, grid, paths, edges, gates, byId, byHash, branches, labels: data.labels, box: bounds(nodes) };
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

  function viewport(canvas, signal, onSelect, tooltip) {
    const ctx = canvas.getContext('2d');
    const css = getComputedStyle(document.documentElement);
    const color = key => css.getPropertyValue('--' + key).trim();
    const gold = color('accent-hi'), blue = color('info'), red = color('danger-hi');
    const ink = color('surface-0'), line = color('border-hi'), pale = color('muted'), white = color('text');
    const green = color('ok-hi'), modified = color('tree-modified'), bright = color('poe-rare');
    const surface = color('surface-2');
    let allocated = new Set(), activePath = new Path2D();
    let width, height, ratio, graph, camera, flight, frame, drag, hovered, selected;
    let changed = new Map(), matches = null;
    const fit = box => {
      // Leave the entire bottom row clear even when the legend wraps.
      const dock = Math.max(...[...canvas.parentElement.querySelectorAll('.tree-key,.tree-zoom')].map(el => el.offsetHeight)) + 16;
      const top = box === graph?.box ? 16 : 52;
      const z = Math.min(.65, Math.max(1, width - 32) / box.w, Math.max(1, height - top - dock) / box.h);
      return { x: box.x, y: box.y + (dock - top) / (2*z), z };
    };
    const radius = n => n.isAtlasWormhole ? Math.max(3, 26 * camera.z) : Math.max(minimum[n.kind], radii[n.kind] * camera.z);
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
    function node(n) {
      const x = (n.x - camera.x) * camera.z + width / 2;
      const y = (n.y - camera.y) * camera.z + height / 2;
      const r = radius(n);
      if (x < -r-16 || x > width+r+16 || y < -r-16 || y > height+r+16) return;
      const k = n.kind, start = k.endsWith('Start'), match = matches?.has(n);
      const active = allocated.has(n.graphId);
      const stroke = n.isAtlasWormhole ? green : k === 'mastery' || k === 'jewel' ? blue :
        k === 'normal' ? pale : k === 'keystone' ? bright : gold;
      ctx.globalAlpha = matches && !match && n !== selected && n !== hovered ? .22 : n.isExpansion ? .55 : 1;
      if (match) ring(x, y, r + 3, white, 1.6);
      if (k === 'keystone') {
        const halo = ctx.createRadialGradient(x, y, r*.45, x, y, r*2.2);
        halo.addColorStop(0, gold);
        halo.addColorStop(1, 'transparent');
        ctx.fillStyle = halo;
        ctx.fillRect(x-r*2.2, y-r*2.2, r*4.4, r*4.4);
      }
      const weight = Math.max(1, Math.min(3, r / 6));
      ctx.lineWidth = weight;
      ctx.strokeStyle = stroke;
      ctx.fillStyle = n.isAtlasWormhole ? surface : k === 'normal' && r < 2 ? pale : ink;
      ctx.beginPath();
      if (k === 'jewel') ctx.rect(x-r*.8, y-r*.8, r*1.6, r*1.6);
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
      if (k === 'keystone' || start) {
        ring(x, y, r*.66, stroke, weight);
        ctx.beginPath();
        ctx.arc(x, y, r*.42, 0, circle);
        ctx.fillStyle = k === 'keystone' ? bright : gold;
        ctx.fill();
        if (start && camera.z > .18) {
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
      } else if (k === 'notable' || n.isAtlasWormhole) ring(x, y, r*.59, stroke, weight);
      else if (k === 'mastery') {
        ctx.fillStyle = stroke;
        ctx.beginPath();
        for (let i = 0; i < 8; i++) {
          const a = i * circle / 8, d = r * (i % 2 ? .24 : .81);
          ctx.lineTo(x + Math.cos(a)*d, y + Math.sin(a)*d);
        }
        ctx.fill();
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
      if (n === selected || n === hovered) {
        ctx.globalAlpha = 1;
        ring(x, y, r + 9, white, n === selected ? 2.5 : 1);
      }
    }
    function islands() {
      ctx.textAlign = 'center';
      ctx.font = '600 12px system-ui';
      for (const { type, name, box } of graph.branches) {
        if (type === 'atlasGroups') continue;
        const x = width/2 + (box.x-camera.x)*camera.z, y = height/2 + (box.y-camera.y)*camera.z;
        const w = box.w*camera.z, h = box.h*camera.z;
        ctx.beginPath();
        ctx.roundRect(x-w/2, y-h/2, w, h, Math.min(24, w/4, h/4));
        ctx.fillStyle = surface;
        ctx.globalAlpha = .55;
        ctx.fill();
        ctx.strokeStyle = type === 'ascendancies' ? gold : blue;
        ctx.lineWidth = 1;
        ctx.stroke();
        ctx.globalAlpha = 1;
        if (w < ctx.measureText(name).width + 12 || h < 50) continue;
        ctx.fillStyle = ink;
        const labelWidth = ctx.measureText(name).width + 12;
        ctx.fillRect(x-labelWidth/2, y-h/2-9, labelWidth, 18);
        ctx.fillStyle = ctx.strokeStyle;
        ctx.fillText(name, x, y-h/2+4);
      }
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
      islands();
      ctx.save();
      ctx.translate(width/2, height/2);
      ctx.scale(camera.z, camera.z);
      ctx.translate(-camera.x, -camera.y);
      ctx.strokeStyle = line;
      ctx.lineWidth = Math.max(5, 1/camera.z);
      ctx.stroke(graph.paths);
      ctx.strokeStyle = gold;
      ctx.lineWidth = Math.max(8, 2/camera.z);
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
      if (graph && !camera) camera = fit(graph.box);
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
      overlay(ids) {
        allocated = ids;
        activePath = new Path2D();
        for (const { a, b, path } of graph.edges)
          if (ids.has(a.graphId) && ids.has(b.graphId)) activePath.addPath(path);
        invalidate();
      },
      update(edits, hits) { changed = edits; matches = hits; invalidate(); },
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
    tree = bsStorage.resolveSubtab(storage, 'trees', tree, ['character', 'atlas']);
    let graph, config, vanilla, formatted, overlay, selected, selectedHash, sequence = 0, results = [], cursor = -1;
    const changed = new Map(), index = new Map();
    host.innerHTML = `<div class="tree-view">
      <div class="tree-tools">
        <div class="tree-switch">
          <button class="btn" data-tree="character">${t.character}</button>
          <button class="btn" data-tree="atlas">${t.atlas}</button>
        </div>
        <div class="tree-find">
          <input type="search" placeholder="${t.search}" aria-label="${t.search}">
          <output></output>
          <button class="btn ghost" title="${t.prev}">‹</button>
          <button class="btn ghost" title="${t.next}">›</button>
        </div>
        <select aria-label="${t.branch}"></select>
        <button class="btn tree-only" aria-pressed="false">${t.only}</button>
      </div>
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
            <span>${t.emblem}</span><span>${t.modified}</span><span>${t.zero}</span><span>${t.build}</span></div>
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
    const view = viewport(canvas, signal, select, tooltip);
    const kind = n => graph.labels[n.kind][lang];
    const bucket = item => item.hash != null ? 'masteryEffects' : tree + 'Nodes';
    const id = item => item.hash ?? item.graphId;
    const edit = item => config[bucket(item)][id(item)];
    const original = item => vanilla[bucket(item)][id(item)] || item.vanillaStats;
    const stats = item => formatted[bucket(item)][id(item)] ?? original(item);
    const roster = find('.tree-build select'), badge = find('.tree-build button'), download = find('.tree-export');
    const overlap = new Set();
    let overlapOnly = false, buildRequest = 0;
    download.onclick = () => {
      const link = document.createElement('a');
      link.href = URL.createObjectURL(new Blob([JSON.stringify(config, null, 2)], { type: 'application/json' }));
      link.download = 'balance-studio-trees.json';
      link.click();
      setTimeout(() => URL.revokeObjectURL(link.href), 1000);
    };
    function highlight() {
      const ids = new Set(overlay?.[tree + 'Nodes']);
      overlap.clear();
      for (const nodeId of ids) {
        const n = graph.byId.get(nodeId);
        const hash = tree === 'character' ? overlay.masteryByNode[nodeId] : null;
        if (n && (edit(n) || hash != null && config.masteryEffects[hash])) overlap.add(n);
      }
      badge.hidden = !overlay;
      badge.textContent = t.modified + ' ' + overlap.size + ' / ' + ids.size;
      badge.setAttribute('aria-pressed', String(overlapOnly));
      view.overlay(ids);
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
      admin?.editor(host, { tree, item, before, edit: edit(item), preview, refresh, signal });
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
        <p>${t.note}</p>`;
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
      view.update(changed, q || onlyChanged || overlapOnly ? new Set(results) : null);
    }
    function step(delta) {
      if (!results.length) return;
      cursor = ((cursor < 0 && delta < 0 ? 0 : cursor) + delta + results.length) % results.length;
      find('output').textContent = `${cursor+1}/${results.length}`;
      const n = results[cursor];
      select(n, true, overlapOnly && tree === 'character' ? overlay.masteryByNode[n.graphId] : undefined);
    }
    function update() {
      highlight();
      download.hidden = !admin && !Object.values(config).some(v => Object.keys(v).length);
      changed.clear();
      index.clear();
      const entries = [];
      for (const n of graph.nodes) {
        const items = [n, ...n.effects];
        const mods = items.map(edit).filter(Boolean);
        if (mods.length) changed.set(n, mods.some(m => m.zeroed));
        if (edit(n)) entries.push([n, title(n) + ' · #' + n.graphId]);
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
      ({ config, vanilla, formatted } = res.data);
      if (!graph) return load(current);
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
        ({ config, vanilla, formatted } = res.data);
        graph = g;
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
      if (jump) {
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
