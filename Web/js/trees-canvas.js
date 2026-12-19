'use strict';

const TREE_I18N = {
  ru: {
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
  const radii = { normal: 19, notable: 32, keystone: 46, mastery: 40, jewel: 32,
    classStart: 52, ascendancyStart: 48, ascendancy: 28, descendancy: 28 };
  const circle = 2 * Math.PI;
  const title = n => n.name || n.id || '#' + n.graphId;
  const statText = s => s.text || `${s.statId}  ${s.value}`;
  // Edits contain raw integers. Only substitute a single, unscaled magnitude.
  function describe(stat, before) {
    if (stat.text) return stat.text;
    const source = before.find(s => s.statId === stat.statId);
    if (source?.text) {
      if (source.value === stat.value) return source.text;
      const numbers = source.text.match(/-?\d+(?:\.\d+)?/g);
      if (numbers?.length === 1 && numbers[0] === String(source.value) && source.value > 0 && stat.value > 0)
        return source.text.replace(numbers[0], String(stat.value));
    }
    return statText(stat);
  }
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
    const paths = new Path2D();
    for (const [from, to] of data.edges) {
      const a = byId.get(from), b = byId.get(to);
      if (!a || !b) continue;
      paths.moveTo(a.x, a.y);
      if (a.groupId === b.groupId && a.orbit === b.orbit && a.orbit > 0) {
        const g = groups.get(a.groupId);
        const start = Math.atan2(a.y - g.y, a.x - g.x);
        const end = Math.atan2(b.y - g.y, b.x - g.x);
        paths.arc(g.x, g.y, data.orbitRadii[a.orbit], start, end, Math.sin(end - start) < 0);
      } else paths.lineTo(b.x, b.y);
    }
    // Atlas categories live on decorative group centers, not on the linked passives.
    const atlasCenters = new Map(data.nodes.filter(n => n.atlasGroup != null).map(n => [n.groupId, n.atlasGroup]));
    for (const n of nodes) n.atlasGroup ??= atlasCenters.get(n.groupId);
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
            type, name: name + ' · ' + (i + 1), box: bounds(members.filter(n => n.groupId === groupId))
          }));
        } else branches.push({ type, name, box: bounds(members) });
        for (const n of members) n.branch = name;
      }
    }
    return { nodes, decorations, grid, paths, byId, byHash, branches, labels: data.labels, box: bounds(nodes) };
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
    const green = color('ok-hi');
    let width, height, ratio, graph, camera, flight, frame, drag, hovered, selected;
    let changed = new Map(), matches = null;
    const fit = box => ({ x: box.x, y: box.y, z: Math.min(.65, (width - 32) / box.w, (height - 32) / box.h) });
    const radius = n => Math.max(n.kind === 'normal' ? 1.4 : 2.6, radii[n.kind] * camera.z);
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
      const stroke = k === 'descendancy' || n.isAtlasWormhole ? green :
        k === 'mastery' || k === 'ascendancy' || k === 'jewel' ? blue : k === 'normal' ? pale : gold;
      ctx.globalAlpha = matches && !match && n !== selected && n !== hovered ? .32 : n.isExpansion ? .7 : 1;
      if (match) {
        ctx.shadowColor = gold;
        ctx.shadowBlur = 10;
        ring(x, y, r + 3, gold, 3);
        ctx.shadowBlur = 0;
      }
      ctx.beginPath();
      if (k === 'jewel') ctx.rect(x-r*.8, y-r*.8, r*1.6, r*1.6);
      else if (k === 'keystone') {
        ctx.moveTo(x, y-r); ctx.lineTo(x+r, y); ctx.lineTo(x, y+r); ctx.lineTo(x-r, y); ctx.closePath();
      } else ctx.arc(x, y, r, 0, circle);
      ctx.fillStyle = start || r < 2 ? stroke : ink;
      ctx.strokeStyle = stroke;
      ctx.lineWidth = Math.max(1, Math.min(3, r / 5));
      ctx.fill();
      ctx.stroke();
      if (k === 'notable' || start || n.isAtlasWormhole) ring(x, y, r*.63, start ? ink : stroke, 1);
      if (k === 'mastery') {
        ctx.fillStyle = stroke;
        ctx.beginPath();
        for (let i = 0; i < 8; i++) {
          const a = i * circle / 8, d = r * (i % 2 ? .24 : .8);
          ctx.lineTo(x + Math.cos(a)*d, y + Math.sin(a)*d);
        }
        ctx.fill();
      }
      if (changed.has(n)) {
        ctx.globalAlpha = 1;
        if (changed.get(n)) ctx.setLineDash([4, 3]);
        ring(x, y, r + 5, changed.get(n) ? red : gold, 2.5);
        ctx.setLineDash([]);
      }
      if (n === selected || n === hovered) ring(x, y, r + 9, white, n === selected ? 2.5 : 1);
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
      ctx.save();
      ctx.translate(width/2, height/2);
      ctx.scale(camera.z, camera.z);
      ctx.translate(-camera.x, -camera.y);
      ctx.strokeStyle = line;
      ctx.lineWidth = Math.max(5, 1/camera.z);
      ctx.stroke(graph.paths);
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
    let graph, config, vanilla, selected, selectedHash, sequence = 0, results = [], cursor = -1;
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
          <div class="tree-zoom">
            <button class="btn" title="${t.zoomOut}">−</button>
            <button class="btn">${t.fit}</button>
            <button class="btn" title="${t.zoomIn}">+</button>
          </div>
          <div class="tree-key"><span>${t.modified}</span><span>${t.zero}</span></div>
        </div>
        <aside class="tree-side">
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
    const stats = item => edit(item)?.stats ?? original(item);
    const status = n => changed.has(n) ? changed.get(n) ? t.zero : t.modified : '';
    const state = n => `${kind(n)} · #${n.graphId}${n.branch ? ' · ' + escape(n.branch) : ''}`;
    let onlyChanged = false;
    function tooltip(n, e) {
      tip.hidden = !n;
      if (!n) return;
      const summary = (n.effects.length ? n.effects : [n]).flatMap(item =>
        stats(item).map(stat => describe(stat, original(item))));
      tip.textContent = [title(n), [kind(n), '#' + n.graphId, status(n)].filter(Boolean).join(' · '),
        ...summary.slice(0, 3)].join('\n');
      tip.style.left = Math.max(0, e.offsetX + tip.offsetWidth + 18 > canvas.clientWidth ? e.offsetX - tip.offsetWidth - 12 : e.offsetX + 14) + 'px';
      tip.style.top = Math.max(0, Math.min(e.offsetY + 14, canvas.clientHeight - tip.offsetHeight - 4)) + 'px';
    }
    function compare(host, before, after) {
      const show = (values, other) => values.map(s => {
        const same = other.some(v => s.statId === v.statId && s.value === v.value);
        return `<div class="${same ? '' : 'tree-delta'}">${escape(describe(s, before))}</div>`;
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
        inspector.innerHTML = `<h3>${t.inspect}</h3><p>${t.select}</p><p>${t.controls}</p>`;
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
        details.innerHTML = `<summary>${t.effect} #${effect.hash} ${edit(effect) ? edit(effect).zeroed ? t.zero : t.modified : ''}
          <small>${escape(effect.vanillaStats.map(statText).join(' · ') || effect.id)}</small></summary>`;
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
      results = q || onlyChanged ? graph.nodes.filter(n => (!onlyChanged || changed.has(n)) && index.get(n).includes(q)) : [];
      const exact = graph.byId.get(Number(q));
      if (exact && results.includes(exact)) results.unshift(...results.splice(results.indexOf(exact), 1));
      cursor = -1;
      find('output').textContent = q || onlyChanged ? results.length : '';
      prev.disabled = next.disabled = !results.length;
      view.update(changed, q || onlyChanged ? new Set(results) : null);
    }
    function step(delta) {
      if (!results.length) return;
      cursor = ((cursor < 0 && delta < 0 ? 0 : cursor) + delta + results.length) % results.length;
      find('output').textContent = `${cursor+1}/${results.length}`;
      select(results[cursor], true);
    }
    function update() {
      changed.clear();
      index.clear();
      const entries = [];
      for (const n of graph.nodes) {
        const items = [n, ...n.effects];
        const mods = items.map(edit).filter(Boolean);
        if (mods.length) changed.set(n, mods.some(m => m.zeroed));
        if (edit(n)) entries.push([n, title(n) + ' · #' + n.graphId]);
        const text = items.flatMap(it => [it.id, id(it), ...[...it.vanillaStats, ...stats(it)].map(s => s.statId + ' ' + describe(s, it.vanillaStats) + ' ' + s.value)]);
        index.set(n, [title(n), kind(n), n.branch, ...text].join(' ').toLowerCase());
      }
      // Keep pre-existing overrides on hidden service nodes reachable for reset.
      for (const n of graph.decorations) if (edit(n)) {
        entries.push([n, title(n) + ' · #' + n.graphId]);
        changed.set(n, edit(n).zeroed);
      }
      if (tree === 'character') for (const key of Object.keys(config.masteryEffects)) {
        const n = graph.byHash.get(+key);
        if (n) entries.push([n, `${kind(n)} #${key} · ${title(n)}`, +key]);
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
      list.hidden = !!admin && !onlyChanged;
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
      ({ config, vanilla } = res.data);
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
        ({ config, vanilla } = res.data);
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
      list.hidden = !onlyChanged && !!admin;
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
    return load(tree, target);
  };
})();
