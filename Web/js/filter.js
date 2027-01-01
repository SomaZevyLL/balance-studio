'use strict';
(function(){
const SVG_NS = 'http://www.w3.org/2000/svg';
const POE_COLORS = {
  Red: 'rgb(230, 59, 46)',
  Green: 'rgb(74, 230, 74)',
  Blue: 'rgb(90, 141, 238)',
  Brown: 'rgb(175, 96, 37)',
  White: 'rgb(245, 245, 247)',
  Yellow: 'rgb(255, 224, 102)',
  Cyan: 'rgb(44, 230, 216)',
  Grey: 'rgb(158, 158, 168)',
  Orange: 'rgb(255, 160, 64)',
  Pink: 'rgb(255, 120, 190)',
  Purple: 'rgb(176, 84, 240)'
};
const SHAPE_PATHS = {
  Circle: ['circle', { cx: 12, cy: 12, r: 9 }],
  Diamond: ['polygon', { points: '12,2 22,12 12,22 2,12' }],
  Hexagon: ['polygon', { points: '12,2 21,7 21,17 12,22 3,17 3,7' }],
  Square: ['rect', { x: 3.5, y: 3.5, width: 17, height: 17, rx: 1.5 }],
  Star: ['polygon', { points: '12,2 15,8.6 22,9.3 16.8,14 18.2,21 12,17.5 5.8,21 7.2,14 2,9.3 9,8.6' }],
  Triangle: ['polygon', { points: '12,3 22,20 2,20' }],
  Cross: ['path', { d: 'M9,2 H15 V9 H22 V15 H15 V22 H9 V15 H2 V9 H9 Z' }],
  Moon: ['path', { d: 'M15.8,2.6 A10,10 0 1,0 21.4,15.8 A8,8 0 1,1 15.8,2.6 Z' }],
  Raindrop: ['path', { d: 'M12,2 C12,2 4.5,10.5 4.5,15.2 A7.5,7.5 0 1,0 19.5,15.2 C19.5,10.5 12,2 12,2 Z' }],
  Kite: ['polygon', { points: '12,2 20,9.5 12,22 4,9.5' }],
  Pentagon: ['polygon', { points: '12,2 21.5,9 18,20.5 6,20.5 2.5,9' }],
  UpsideDownHouse: ['polygon', { points: '3,4 21,4 21,14 12,22 3,14' }]
};

function createMinimapSvg(shape, colorName, sizeIdx) {
  const px = [16, 13, 10][Math.max(0, Math.min(2, Number(sizeIdx) || 0))];
  const svg = document.createElementNS(SVG_NS, 'svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('width', String(px));
  svg.setAttribute('height', String(px));
  svg.setAttribute('aria-hidden', 'true');
  svg.setAttribute('class', 'lf-mm-ico');
  svg.dataset.shape = shape || 'Diamond';
  const def = SHAPE_PATHS[shape] || SHAPE_PATHS.Diamond;
  const node = document.createElementNS(SVG_NS, def[0]);
  for (const [k, v] of Object.entries(def[1])) node.setAttribute(k, String(v));
  node.setAttribute('fill', POE_COLORS[colorName] || POE_COLORS.White);
  node.setAttribute('stroke', 'rgba(0,0,0,0.75)');
  node.setAttribute('stroke-width', '1.6');
  svg.append(node);
  return svg;
}

function playFilterSound(soundId, volume) {
  const id = Number(soundId) || 0;
  if (id <= 0) return;
  const gainScale = Math.max(0, Math.min(300, Number(volume ?? 150))) / 300;
  if (gainScale <= 0) return;
  try {
    const AudioCtx = window.AudioContext || window.webkitAudioContext;
    if (!AudioCtx) return;
    const ctx = new AudioCtx();
    const now = ctx.currentTime;
    const master = ctx.createGain();
    master.gain.setValueAtTime(Math.max(0.01, gainScale * 0.22), now);
    master.connect(ctx.destination);
    const tone = (freq, type, start, dur, peak = 1, slideTo = 0) => {
      const osc = ctx.createOscillator();
      const g = ctx.createGain();
      osc.type = type;
      osc.frequency.setValueAtTime(freq, now + start);
      if (slideTo > 0) osc.frequency.exponentialRampToValueAtTime(slideTo, now + start + dur);
      g.gain.setValueAtTime(0.0001, now + start);
      g.gain.linearRampToValueAtTime(peak, now + start + 0.012);
      g.gain.exponentialRampToValueAtTime(0.0001, now + start + dur);
      osc.connect(g).connect(master);
      osc.start(now + start);
      osc.stop(now + start + dur + 0.02);
      return osc;
    };
    let last;
    if (id === 6) {
      // Shimmering T0 "shing" chord
      tone(1046.5, 'triangle', 0, 0.55, 0.55);
      tone(1318.5, 'sine', 0.015, 0.62, 0.5);
      tone(1568.0, 'sine', 0.03, 0.70, 0.45);
      last = tone(2093.0, 'sine', 0.045, 0.80, 0.35);
    } else if (id === 1) {
      // Bright bell for T1 / chase endgame maps
      tone(880, 'triangle', 0, 0.48, 0.75);
      last = tone(1318.5, 'sine', 0.02, 0.58, 0.45);
    } else if (id === 2) {
      // Warm ding for T2 / Chaos
      tone(784, 'sine', 0, 0.32, 0.7);
      last = tone(987.8, 'sine', 0.03, 0.38, 0.4);
    } else if (id === 3) {
      // Crystal chime for T3
      tone(659.3, 'sine', 0, 0.28, 0.6);
      last = tone(987.8, 'triangle', 0.04, 0.32, 0.35);
    } else if (id === 4) {
      // Deep warm gong for T4 / mid maps
      tone(261.6, 'triangle', 0, 0.50, 0.7, 240);
      last = tone(392.0, 'sine', 0, 0.45, 0.4);
    } else if (id === 5) {
      // Strong low map drum/gong for red T16 maps
      tone(146.8, 'triangle', 0, 0.46, 0.9, 118);
      tone(220.0, 'sine', 0, 0.42, 0.55);
      last = tone(370.0, 'sine', 0.01, 0.32, 0.25);
    } else {
      last = tone(320 + 60 * id, 'sine', 0, 0.25, 0.6);
    }
    if (last) last.onended = () => { try { ctx.close(); } catch {} };
  } catch {}
}

window.filterStudio = async (host, lang, request, signal) => {
  let draft;
  const isAdmin = !!document.getElementById('studioHeader');
  const t = (ru, en) => lang === 'ru' ? ru : en;
  const notify = (msg, tone = 'info') => {
    if (typeof window.bsToast === 'function') window.bsToast(msg, tone);
    else status.textContent = msg;
  };
  const root = document.createElement('div');
  root.className = 'lf';
  host.replaceChildren(root);
  const el = (tag, cls, ...kids) => {
    const node = document.createElement(tag);
    node.className = cls;
    node.append(...kids.filter(x => x != null));
    return node;
  };
  const row = (...kids) => el('div', 'lf-row', ...kids);
  const card = (...kids) => el('div', 'lf-card', ...kids);
  const note = x => el('small', '', x);
  const label = (text, input) => el('label', '', text, input);
  const button = (text, fn, cls = '') => {
    const b = el('button', cls, text);
    b.type = 'button';
    b.onclick = fn;
    return b;
  };
  const input = (type, value, fn, attrs = {}) => {
    const n = Object.assign(el('input', ''), { type }, attrs);
    if (type === 'checkbox') n.checked = value; else n.value = value;
    n.oninput = () => fn(type === 'checkbox' ? n.checked : ['number', 'range'].includes(type) ? +n.value : n.value);
    return n;
  };
  const filterUI = {
    ru: { profile: 'Профиль фильтра', group: 'Тир группы', tier: 'Тир предмета', more: 'Управление профилем', colors: 'Цвет в игре', opacity: 'Непрозрачность' },
    en: { profile: 'Filter profile', group: 'Group tier', tier: 'Item tier', more: 'Profile actions', colors: 'In-game colour', opacity: 'Opacity' }
  }[lang === 'en' ? 'en' : 'ru'];
  const select = (options, value, fn, names = options, name = '') => {
    const n = el('select', '');
    if (name) n.setAttribute('aria-label', name);
    options.forEach((v, i) => n.add(new Option(names[i], v)));
    n.value = value;
    n.onchange = () => fn(options[n.selectedIndex]);
    return n;
  };
  const indexed = (names, v, fn, label) => select(names.map((_, i) => i), v, fn, names, label);
  const status = el('output', '');
  const body = el('div', 'lf-body');
  body.setAttribute('role', 'region');
  const msg = t('Проверьте настройки, синтаксис фильтра и доступность сервера.', 'Check settings, filter syntax and server availability.');
  const call = async (op, args = {}, done) => {
    status.textContent = t('Загрузка…', 'Loading…');
    try {
      if (root.querySelector('dialog output')) root.querySelector('dialog output').textContent = '';
      const result = await request('/api/filter/' + op, op === 'catalog' ? {} : {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ config: draft, ...args })
      });
      if (signal?.aborted || !root.isConnected) return;
      if (!result.ok) throw Error(msg);
      status.textContent = '';
      done(result.data);
    } catch {
      if (signal?.aborted || !root.isConnected) return;
      status.textContent = msg;
      const feedback = root.querySelector('dialog output');
      if (feedback) feedback.textContent = msg;
    }
  };

  root.append(status);
  await call('catalog', {}, data => {
    if (!root.isConnected) return;
    function setCatalog(next) {
      data = next;
      data.stock = data.stockRefs.map(r => typeof r === 'number' ? data.rows[r] : r);
    }
    setCatalog(data);
    const tierName = i => i === 11 ? t('Выкл', 'Off') : i > 6 ? t('Запасы ', 'Supplies ') + (i - 6) : 'T' + i;
    const badge = r => r?.tierShifted ? el('span', 'lf-shift', tierName(r.baseTier) + ' → ' + tierName(r.effectiveTier)) : null;
    const rgba = a => `rgba(${a.slice(0, 3)},${a[3] / 255})`;
    const familyForGroup = g => ({
      currency: 'currency', unique: 'unique', card: 'card',
      scarab: 'scarab', fragment: 'scarab', map: 'map',
      gem: 'gem', awakened: 'gem', quality: 'gem',
      craft: 'craft', cluster: 'craft', jewel: 'craft', base: 'craft', chance: 'craft',
      gold: 'gold', league: 'league329', affliction: 'league329',
      quest: 'quest', campaign: 'leveling', vendor: 'vendor', hidden: 'hidden'
    }[g] || 'unknown');

    const luminance = color => color.slice(0, 3).reduce((sum, value, i) => {
      const c = value / 255;
      return sum + [0.2126, 0.7152, 0.0722][i] * (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
    }, 0);
    function plate(text, s, fn, hidden = false, extraCls = '', compact = false) {
      const icon = s.icon ? createMinimapSvg(s.shape, s.icon, s.size) : null;
      const b = button('', fn, 'lf-drop' + (hidden ? ' lf-hidden' : '') + (extraCls ? ' ' + extraCls : ''));
      b.title = text;
      b.append(...(icon ? [icon] : []), el('span', 'lf-text', text));
      const fontSize = compact
        ? Math.round(11 + (s.font - 18) * 8 / 27)
        : Math.round(10 + (s.font - 18) * 14 / 27);
      Object.assign(b.style, {
        color: rgba(s.text),
        background: rgba(s.background),
        borderColor: rgba(s.border),
        fontSize: fontSize + 'px'
      });
      // A preview may intentionally be red on white (or transparent). Preserve the game's
      // colours in the sample chip and export, and make its interactive label readable.
      const ink = luminance(s.text), ground = luminance(s.background);
      if (Math.max(ink, ground) + .05 < 4.5 * (Math.min(ink, ground) + .05) || s.text[3] < 255 || s.background[3] < 230) {
        const sample = el('span', 'lf-original-ink');
        sample.title = filterUI.colors + ' · ' + rgba(s.text);
        sample.style.background = rgba(s.text);
        b.prepend(sample);
        b.classList.add('lf-label-plate');
      }
      if (s.beam && !extraCls.includes('lf-empty-plate')) {
        b.style.setProperty('--beam', POE_COLORS[s.beam] || s.beam);
        b.dataset.beam = s.beam;
        if (s.temp) b.dataset.beamTemp = '1';
      }
      if (s.disableDropSound) b.dataset.dropMuted = '1';
      return b;
    }

    function download(text, name = 'LocalExile_Studio.filter') {
      const link = el('a', '');
      link.href = URL.createObjectURL(new Blob([text], { type: 'text/plain' }));
      link.download = name;
      link.click();
      setTimeout(() => URL.revokeObjectURL(link.href), 5000);
    }

    function exportFileName() {
      const clean = (profile().name.trim() || 'LocalExile_Studio').replace(/[^\w .-]/g, '_').replace(/\.filter$/i, '').slice(0, 56).trim() || 'LocalExile_Studio';
      return clean + '.filter';
    }

    async function copyText(text) {
      try {
        if (navigator.clipboard?.writeText) {
          await navigator.clipboard.writeText(text);
          notify(t('Код фильтра скопирован в буфер обмена.', 'Filter code copied to clipboard.'), 'ok');
          return;
        }
      } catch {}
      try {
        const ta = document.createElement('textarea');
        ta.value = text;
        ta.style.position = 'fixed';
        ta.style.opacity = '0';
        document.body.append(ta);
        ta.select();
        document.execCommand('copy');
        ta.remove();
        notify(t('Код фильтра скопирован в буфер обмена.', 'Filter code copied to clipboard.'), 'ok');
      } catch {
        notify(t('Не удалось скопировать код.', 'Could not copy filter code.'), 'warn');
      }
    }

    async function exportLocalPoE() {
      if (!isAdmin) return;
      const fileName = exportFileName();
      status.textContent = t('Сохранение…', 'Saving…');
      try {
        const res = await request('/api/filter/export-local', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ config: draft, fileName })
        });
        if (signal?.aborted || !root.isConnected) return;
        status.textContent = '';
        if (!res.ok) {
          notify(t('Не удалось сохранить файл в папку PoE.', 'Could not save filter to PoE folder.'), 'err');
          return;
        }
        notify(t('Сохранено: ', 'Saved: ') + (res.data?.path || fileName), 'ok');
      } catch {
        if (signal?.aborted || !root.isConnected) return;
        status.textContent = '';
        notify(t('Не удалось сохранить файл в папку PoE.', 'Could not save filter to PoE folder.'), 'err');
      }
    }

    const storage = 'bs.filter.profiles.v2';
    const subKey = isAdmin ? 'bs_admin_subtabs' : 'bs_portal_subtabs';
    const fresh = () => ({ name: t('Мой фильтр', 'My filter'), config: structuredClone(data.config) });
    let state;
    try { state = JSON.parse(window.bsStorage.get(storage)); } catch {}
    if (!state?.profiles?.[state.index]) state = { index: 0, profiles: [fresh()] };
    for (const p of state.profiles) {
      if (!p.customName && ['My filter', 'Мой фильтр'].includes(p.name)) p.name = t('Мой фильтр', 'My filter');
    }

    let cfg, rows, focus = '', group = 'currency', query = '', tool = '', mode = 'map', act = 1, alt = false, drops = [], original = '', revision = 0, editingName = false;
    let simState = null;
    let draggedItemId = '';
    const patchGroups = ['unique', 'currency', 'card', 'scarab', 'affliction', 'awakened', 'mtx'];
    const selected = new Set(patchGroups);
    const sharedTiers = new Map();
    const names = ['S', 'A', 'B', 'C', 'D', 'E+', 'E-'].map(x => x + ' Tier').concat([1, 2, 3, 4].map(n => t('Запасы ', 'Supplies ') + n), [t('Скрытые', 'Hidden')]);
    const groups = {
      currency: t('Валюта', 'Currency'),
      gold: t('Золото', 'Gold'),
      map: t('Карты, контракты, логбуки', 'Maps, contracts, logbooks'),
      scarab: t('Скарабеи и осколки', 'Scarabs & splinters'),
      fragment: t('Фрагменты', 'Fragments'),
      card: t('Гадальные карты', 'Divination cards'),
      unique: t('Уники', 'Uniques'),
      league: t('Лига 3.29 (Idols, Wombgifts, Charts)', 'League 3.29 (Idols, Wombgifts, Charts)'),
      affliction: t('Предметы Affliction', 'Affliction items'),
      gem: t('Камни', 'Gems'),
      quality: t('Камни с качеством', 'Quality gems'),
      awakened: t('Пробуждённые камни', 'Awakened gems'),
      craft: t('Особые базы и крафт', 'Special bases & crafting'),
      cluster: t('Кластерные самоцветы', 'Cluster jewels'),
      jewel: t('Самоцветы, фласки, тинктуры', 'Jewels, flasks, tinctures'),
      base: t('Редкие предметы', 'Rare equipment'),
      chance: t('Базы для шансинга', 'Chancing bases'),
      vendor: t('Рецепты · 6 гнёзд', 'Vendor recipes · 6 sockets'),
      campaign: t('Кампания и прокачка', 'Campaign & leveling'),
      balance: t('Сдвиги тиров', 'Tier shifts'),
      mtx: 'MTX',
      default: t('Остальные', 'Unmatched')
    };
    const categories = groups;
    const navSections = [
      { title: t('Валюта и золото', 'Currency & gold'), keys: ['currency', 'gold'] },
      { title: t('Карты и эндгейм (68+)', 'Maps & endgame (68+)'), keys: ['map', 'scarab', 'fragment', 'card', 'unique'] },
      { title: t('Лига 3.29', 'League 3.29'), keys: ['league', 'affliction'] },
      { title: t('Снаряжение и крафт', 'Gear & crafting'), keys: ['gem', 'quality', 'awakened', 'craft', 'jewel', 'base', 'chance', 'vendor'] },
      { title: t('Кампания (1–67)', 'Campaign (1–67)'), keys: ['campaign'] },
      { title: t('Разное и безопасность', 'Misc & safety'), keys: ['balance', 'mtx', 'default'] }
    ];
    const tools = { preview: t('Предпросмотр выпадения', 'Drop preview'), check: t('Проверить предмет', 'Check item'), rules: t('Свои правила', 'Custom rules') };
    if (isAdmin && window.lootFilterAnalysis) tools.explain = t('Сравнить .filter', 'Compare .filter');
    if (typeof bsStorage !== 'undefined') {
      const savedGroup = bsStorage.getSubtab(subKey, 'filterGroup');
      const savedTool = bsStorage.getSubtab(subKey, 'filterTool');
      if (savedGroup && Object.hasOwn(groups, savedGroup)) group = savedGroup;
      if (savedTool && Object.hasOwn(tools, savedTool)) tool = savedTool;
    }
    const levels = lang === 'ru'
      ? ['Мягкий', 'Обычный', 'Полустрогий', 'Строгий', 'Очень строгий', 'Убер-строгий', 'Убер+ строгий']
      : ['Soft', 'Regular', 'Semi-strict', 'Strict', 'Very strict', 'Uber strict', 'Uber+ strict'];
    const limitFor = g => ({
      currency: [10, 9, 6, 4, 2, 2, 2],
      scarab: [10, 9, 6, 4, 3, 2, 1],
      fragment: [10, 9, 6, 4, 3, 2, 1],
      awakened: [10, 9, 6, 4, 2, 1, 1],
      affliction: [10, 9, 6, 4, 2, 1, 1],
      league: [10, 9, 6, 4, 3, 2, 1],
      gold: [10, 9, 6, 4, 4, 4, 4],
      base: [10, 9, 4, 2, 1, 0, -1],
      vendor: [10, 9, 4, 2, -1, -1, -1],
      chance: [10, 9, 4, 2, -1, -1, -1]
    }[g] || [10, 9, 6, 4, 2, 1, 0])[cfg.strictness];
    const key = (g, i) => g + ':' + i;
    const visible = (g, i) => cfg.visibility[key(g, i)] ?? (g === 'default' ? cfg.strictness === 0 : i <= limitFor(g));
    const style = (g, i) => {
      const k = key(g, i);
      if (cfg.looks[k]) return cfg.looks[k];
      if (cfg.styles[i]) return cfg.styles[i];
      const cat = data.categoryPalettes?.[cfg.theme]?.[familyForGroup(g)];
      return cat?.[i] ?? data.palettes[cfg.theme][i];
    };
    const rank = r => r.auto === 11 ? 11 : cfg.overrides[r.id] ?? cfg.overrides['@' + r.group] ?? r.auto;
    const profile = () => state.profiles[state.index];
    const top = el('div', 'lf-top'), tree = el('div', 'lf-tree'), inspector = el('aside', 'lf-inspector');
    const find = input('search', '', v => { query = v.trim().toLowerCase(); tool = focus = ''; center(); }, { placeholder: t('Поиск правил и предметов', 'Search rules and items') });
    const dock = el('div', 'lf-dock');
    const workspace = el('div', 'lf-grid', el('nav', 'lf-nav', find, tree, dock), body, inspector);
    const mobile = matchMedia('(max-width: 970px)');
    const panes = [workspace.firstElementChild, body, inspector];
    const labels = [t('Категория', 'Category'), t('Предмет', 'Item'), t('Правило', 'Rule')];
    const steps = el('nav', 'lf-steps');
    steps.setAttribute('aria-label', t('Шаг редактора', 'Editor step'));
    const positions = [0, 0, 0];
    let step = 0;
    panes.forEach((pane, i) => {
      pane.tabIndex = -1;
      pane.setAttribute('aria-label', labels[i]);
      steps.append(button((i + 1) + ' · ' + labels[i], () => showPane(i)));
    });
    find.setAttribute('aria-label', find.placeholder);
    function showPane(index, focusPanel = true) {
      if (mobile.matches && step !== index) positions[step] = (step ? panes[step] : tree).scrollTop;
      step = index;
      workspace.dataset.step = String(step);
      Array.from(steps.children).forEach((b, i) => {
        if (step === i) b.setAttribute('aria-current', 'step');
        else b.removeAttribute('aria-current');
      });
      if (!focusPanel || !mobile.matches) return;
      (step ? panes[step] : tree).scrollTop = positions[step];
      const target = !step ? tree.querySelector('.lf-active') : step === 1 ? body.querySelector('.lf-selected .lf-drop') : null;
      (target || panes[step]).focus({ preventScroll: true });
      steps.scrollIntoView({ block: 'nearest' });
      target?.scrollIntoView({ block: 'nearest' });
    }
    workspace.addEventListener('keydown', ev => {
      if (ev.key === 'Escape' && mobile.matches && step > 0 && !ev.defaultPrevented) {
        ev.preventDefault();
        ev.stopPropagation();
        showPane(step - 1);
      }
    });
    find.addEventListener('keydown', ev => {
      if (ev.key === 'Enter' && mobile.matches) { ev.preventDefault(); showPane(1); }
    });
    showPane(0, false);
    root.replaceChildren(top, status, steps, workspace);

    const editorViewport = isAdmin ? window.bsViewport : null;
    function syncGridHeight() {
      if (!root.isConnected || !workspace.isConnected) return;
      const rect = workspace.getBoundingClientRect();
      if (rect.width <= 0 && !workspace.offsetParent) return;
      const bottom = editorViewport?.getBoundingClientRect().bottom ?? window.innerHeight;
      const pad = editorViewport ? parseFloat(getComputedStyle(editorViewport).paddingBottom) || 0 : 16;
      const h = Math.max(360, Math.floor(bottom - rect.top - pad));
      root.style.setProperty('--lf-grid-h', h + 'px');
    }
    const gridObservers = [];
    if (typeof ResizeObserver !== 'undefined') {
      const ro = new ResizeObserver(() => syncGridHeight());
      ro.observe(top);
      if (editorViewport) ro.observe(editorViewport);
      const studioHdr = document.getElementById('studioHeader');
      if (studioHdr) ro.observe(studioHdr);
      gridObservers.push(ro);
    }
    if (signal) {
      window.addEventListener('resize', syncGridHeight, { signal });
      signal.addEventListener('abort', () => gridObservers.forEach(ro => ro.disconnect()), { once: true });
    } else {
      window.addEventListener('resize', syncGridHeight);
    }
    function save() {
      if (!window.bsStorage.set(storage, JSON.stringify(state)))
        status.textContent = t('Не удалось сохранить в браузере', 'Browser storage unavailable');
    }
    function load(i, keepTool = false) {
      state.index = i; cfg = draft = profile().config; cfg.balance ??= data.config.balance; focus = original = ''; if (!keepTool) tool = ''; editingName = false; drops = []; render();
    }
    function modal(...kids) {
      const dialog = el('dialog', '', row(button(t('Закрыть', 'Close'), () => dialog.close())), ...kids);
      dialog.addEventListener('catalogchange', () => {
        const patch = dialog.querySelector('textarea');
        call(patch ? 'patch' : 'generate', patch ? { groups: [...selected] } : {}, d => {
          dialog.querySelector('pre').textContent = patch ? d.block : d.text;
        });
      });
      dialog.onclose = () => dialog.remove();
      root.append(dialog);
      dialog.showModal();
      return dialog;
    }

    function themeStrip() {
      const strip = el('div', 'lf-theme-strip');
      data.themes.forEach((name, idx) => {
        const cat = data.categoryPalettes?.[idx];
        const swatches = [
          cat?.currency?.[0] || data.palettes[idx][0],
          cat?.currency?.[1] || data.palettes[idx][1],
          cat?.unique?.[2] || data.palettes[idx][2],
          cat?.map?.[0] || data.palettes[idx][0]
        ];
        const swWrap = el('span', 'lf-theme-swatches',
          ...swatches.map(s => {
            const dot = el('span', 'lf-swatch');
            dot.style.background = rgba(s.background);
            dot.style.borderColor = rgba(s.border);
            return dot;
          }));
        const cardBtn = button('', () => { cfg.theme = idx; render(); }, 'lf-theme-card' + (cfg.theme === idx ? ' lf-active' : ''));
        cardBtn.dataset.lfTheme = String(idx);
        cardBtn.title = name;
        cardBtn.setAttribute('aria-label', name);
        cardBtn.setAttribute('aria-pressed', String(cfg.theme === idx));
        cardBtn.append(swWrap, el('span', 'lf-theme-name', name));
        strip.append(cardBtn);
      });
      return strip;
    }

    function toolbar() {
      const list = state.profiles;
      const choose = indexed(list.map(x => x.name), state.index, load, filterUI.profile);
      const renameBtn = button(window.bsSprites.glyph('edit', 16), () => {
        editingName = !editingName; toolbar();
        if (editingName) { const inp = top.querySelector('.lf-rename-input'); inp?.focus(); inp?.select(); }
      }, 'lf-rename-btn' + (editingName ? ' lf-active' : ''));
      renameBtn.dataset.lfRename = '1';
      renameBtn.title = renameBtn.ariaLabel = t('Переименовать профиль', 'Rename profile');
      let nameInput = null;
      if (editingName) {
        nameInput = input('text', profile().name, v => { profile().name = v; profile().customName = true; choose.selectedOptions[0].text = v; save(); }, { maxLength: 64, placeholder: t('Имя фильтра', 'Filter name') });
        nameInput.className = 'lf-rename-input';
        nameInput.setAttribute('aria-label', nameInput.placeholder);
        nameInput.onkeydown = e => { if (e.key === 'Enter' || e.key === 'Escape') { e.preventDefault(); editingName = false; toolbar(); top.querySelector('.lf-rename-btn')?.focus(); } };
      }
      const add = p => { list.push(p); load(list.length - 1); };
      const newBtn = button(t('Новый', 'New'), () => add(fresh())); newBtn.dataset.lfNew = '1';
      const dupBtn = button(t('Дублировать', 'Duplicate'), () => add({ ...structuredClone(profile()), name: profile().name + ' (2)' })); dupBtn.dataset.lfDup = '1';
      const delBtn = button(t('Удалить', 'Delete'), async () => {
        if (!(await bsConfirm(t('Удалить профиль?', 'Delete profile?')))) return;
        list.splice(state.index, 1); if (!list.length) list.push(fresh()); load(0);
      }); delBtn.dataset.lfDel = '1';
      const exportLocalBtn = isAdmin ? button(t('Сохранить в PoE', 'Save to PoE'), exportLocalPoE, 'lf-export-local') : null;
      if (exportLocalBtn) {
        exportLocalBtn.dataset.lfExportLocal = '1';
        exportLocalBtn.title = t('Сохранить файл в Документы\\My Games\\Path of Exile', 'Save file to Documents\\My Games\\Path of Exile');
      }
      const profileTools = window.bsUI.disclosure(filterUI.more, [row(
        newBtn, dupBtn, delBtn,
        button(t('Импорт фильтра', 'Import filter'), patch, 'lf-import'),
        button(t('Показать код', 'View code'), () => call('generate', {}, d => {
          modal(row(button(t('Копировать код', 'Copy code'), () => copyText(d.text), 'lf-copy-code')), el('pre', '', d.text));
        }), 'lf-code'),
        exportLocalBtn)], 'lf-profile-tools');
      const actions = row(choose, renameBtn, nameInput, profileTools,
        button(t('Скачать .filter', 'Download .filter'), () => call('generate', {}, d => download(d.text, exportFileName())), 'lf-primary'));
      const toggle = input('checkbox', cfg.balance, v => { cfg.balance = v; focus = ''; drops = []; render(); });
      toggle.className = 'bs-toggle lf-weights';
      const hint = [
        t('Включая прочее', 'Includes unmatched'),
        t('Без свитков мудрости', 'No wisdom scrolls'),
        t('До E−', 'Through E−'),
        t('До D', 'Through D'),
        t('До B', 'Through B'),
        t('До A и T11–T16', 'Through A & T11–T16'),
        t('S + Chaos/Divine/Mirror', 'S + Chaos/Divine/Mirror')
      ];
      actions.append(themeStrip());
      top.replaceChildren(
        actions,
        row(
          el('div', 'lf-levels', ...levels.map((x, i) => button(x, () => { cfg.strictness = i; render(); }, cfg.strictness === i ? 'lf-active' : ''))),
          note(hint[cfg.strictness]),
          label(t('Только временные лучи', 'Temporary beams only'), input('checkbox', cfg.temporary, v => { cfg.temporary = v; render(); })),
          label(t('Учитывать изменённые веса дропа', 'Reflect custom drop weights'), toggle)));
    }

    function navigate(g, view = '') {
      query = find.value = focus = ''; group = g; tool = view; body.scrollTop = 0;
      if (typeof bsStorage !== 'undefined') {
        bsStorage.setSubtab(subKey, 'filterGroup', Object.hasOwn(groups, g) ? g : 'currency');
        bsStorage.setSubtab(subKey, 'filterTool', view && Object.hasOwn(tools, view) ? view : '');
      }
      render();
      positions[1] = positions[2] = 0;
      showPane(1);
    }

    function render(refresh = false) {
      if (!refresh) save();
      toolbar();
      rows = [...(cfg.balance ? data.rows : data.stock)];
      sharedTiers.clear();
      for (const r of rows) if (r.unique) {
        const pool = sharedTiers.get(r.base);
        if (pool) { pool.count++; pool.tier = Math.min(pool.tier, rank(r)); }
        else sharedTiers.set(r.base, { count: 1, tier: rank(r) });
      }
      for (const [g, list] of Object.entries(cfg.extraBases)) for (const base of list) {
        if (g === 'unique' && sharedTiers.has(base)) continue;
        rows.push({ id: 'extra:' + g + ':' + base, group: g, name: base, base, auto: 4, unique: g === 'unique' });
      }
      const counts = new Map();
      let shiftTotal = 0;
      for (const r of rows) {
        if (r.tierShifted) shiftTotal++;
        const rr = rank(r);
        const cur = counts.get(r.group) || { shown: 0, total: 0 };
        cur.total++;
        if (rr !== 11 && visible(r.group, rr)) cur.shown++;
        counts.set(r.group, cur);
      }
      tree.replaceChildren(); dock.replaceChildren();
      for (const sec of navSections) {
        tree.append(el('h4', '', sec.title));
        for (const g of sec.keys) {
          if (!groups[g]) continue;
          const b = button('', () => navigate(g), !tool && group === g ? 'lf-active' : '');
          b.title = groups[g];
          b.append(el('span', 'lf-nav-lbl', groups[g]));
          if (g === 'balance') {
            const meta = el('span', 'lf-nav-meta lf-count' + (shiftTotal > 0 ? ' is-shift' : ''), String(shiftTotal));
            meta.title = t('Предметов со сдвинутым тиром', 'Items with shifted tier');
            b.append(meta);
          } else if (g === 'default') {
            b.append(el('span', 'lf-nav-meta', visible('default', 4) ? t('Показ', 'Show') : t('Скрыто', 'Hide')));
          } else {
            const c = counts.get(g);
            if (c) {
              const meta = el('span', 'lf-nav-meta', c.shown + '/' + c.total);
              meta.title = t('Показано / всего предметов', 'Shown / total items');
              b.append(meta);
            }
          }
          tree.append(b);
        }
      }
      for (const [id, title] of Object.entries(tools)) dock.append(button(title, () => navigate(group, id), 'lf-' + id + (tool === id ? ' lf-active' : '')));
      center();
      requestAnimationFrame(syncGridHeight);
    }

    function center() {
      revision++; body.replaceChildren();
      if (tool) {
        inspect();
        if (tool === 'explain' && isAdmin) return window.lootFilterAnalysis(body, cfg, lang, signal);
        return ({ rules, preview, check })[tool]();
      }
      const matches = x => x.toLowerCase().includes(query);
      const buckets = new Map();
      for (const r of rows) {
        if (query ? !matches([r.name, r.base, groups[r.group], names[rank(r)]].join(' ')) : group === 'balance' ? !r.tierShifted : r.group !== group) continue;
        if (!buckets.has(r.group)) buckets.set(r.group, names.map(() => []));
        buckets.get(r.group)[rank(r)].push(r);
      }
      if (!query && !buckets.size && !['balance', 'mtx'].includes(group)) buckets.set(group, names.map(() => []));
      if (query) cfg.rules.forEach((r, i) => { if (matches(r.name + ' ' + r.conditions.map(c => c.value).join(' '))) body.append(button(r.name, () => openCustom(i))); });
      const entries = [];
      for (const [g, tiers] of buckets) {
        const all = '@' + g;
        body.append(row(el('h3', '', groups[g] || g), g === 'default' ? null : indexed([t('Вся группа · авто', 'Group · auto'), ...names], (cfg.overrides[all] ?? -1) + 1, v => {
          if (v) cfg.overrides[all] = v - 1; else delete cfg.overrides[all]; render();
        }, filterUI.group + ' · ' + (groups[g] || g))));
        if (g === 'mtx') {
          body.append(note(t('Выдаётся на аккаунт без предмета на земле', 'Account unlocks without ground items')));
          tiers.flat().forEach(r => body.append(row(r.name, indexed(names, rank(r), v => { cfg.overrides[r.id] = v; render(); }, filterUI.tier + ' · ' + r.name))));
          continue;
        }
        if (g === 'unique') body.append(note(t('Для общей базы применяется лучший тир', 'Shared bases use the best tier')));
        tiers.forEach((list, i) => {
          if (!list.length && (g === 'default' ? i !== 4 : query || group === 'balance' || g !== 'currency' && i > 6)) return;
          const id = key(g, i), pick = () => {
            focus = id;
            positions[2] = inspector.scrollTop = 0;
            center();
            if (mobile.matches) showPane(2);
            else body.querySelector('.lf-selected .lf-drop')?.focus({ preventScroll: true });
          }, show = visible(g, i);
          const shifted = list.find(r => r.tierShifted);
          const isEmpty = list.length === 0;
          const lockedHidden = list.length > 0 && list.every(r => r.auto === 11);
          const visActionBtn = lockedHidden ? null : button(show?t('Скрыть','Hide'):t('Показать','Show'), ev => { ev.stopPropagation(); cfg.visibility[id] = !show; save(); center(); }, show ? 'lf-on' : 'lf-off');
          if (visActionBtn) {
            visActionBtn.dataset.visState = String(show);
            visActionBtn.dataset.visAction=show?'hide':'show';
            visActionBtn.title = show ? t('Сейчас: виден в фильтре — нажмите, чтобы скрыть', 'Currently visible — click to hide') : t('Сейчас: скрыт фильтром — нажмите, чтобы показать', 'Currently hidden — click to show');
          }
          const line = el('div', 'lf-entry' + (focus === id ? ' lf-selected' : '') + (isEmpty ? ' lf-entry-empty' : ''),
            plate(isEmpty ? t('Пустой тир', 'Empty tier') : (shifted || list[0])?.base || '—', style(g, i), pick, !show, isEmpty ? 'lf-empty-plate' : '', true),
            el('strong', '', g === 'default' ? groups.default : names[i], badge(shifted)), note(String(list.length)),
            lockedHidden ? note(t('Скрыто', 'Hidden')) : visActionBtn);
          line.dataset.tierTarget = String(i);
          line.dataset.groupTarget = g;
          if (g !== 'default') {
            line.ondragover = ev => {
              if (!draggedItemId) return;
              ev.preventDefault();
              line.classList.add('lf-drop-target');
            };
            line.ondragleave = () => line.classList.remove('lf-drop-target');
            line.ondrop = ev => {
              ev.preventDefault();
              line.classList.remove('lf-drop-target');
              const itemId = draggedItemId || ev.dataTransfer?.getData('text/plain');
              draggedItemId = '';
              if (!itemId) return;
              const target = rows.find(x => x.id === itemId);
              if (!target || target.auto === 11) return;
              cfg.overrides[target.id] = i;
              focus = key(target.group, i);
              notify(t('Перемещено в ', 'Moved to ') + names[i], 'ok');
              render();
            };
          }
          line.onclick = pick; body.append(line); entries.push({ id, line });
        });
      }
      if (entries.length) {
        if (!focus || !entries.some(e => e.id === focus)) {
          focus = entries[0].id;
          entries[0].line.classList.add('lf-selected');
        }
      } else if (!focus.startsWith('custom:')) {
        focus = '';
      }
      inspect();
      if (!body.childElementCount) body.append(note(t('Нет совпадений', 'No matches')));
    }

    function inspect() {
      inspector.replaceChildren(note(t('Выберите правило, чтобы изменить вид, звук и состав предметов', 'Select a rule to edit appearance, sound and items')));
      if (!focus) return;
      const [g, n] = focus.split(':');
      const rule = g === 'custom' ? cfg.rules[Number(n)] : null;
      const tier = rule?.tier ?? Number(n);
      const list = rows.filter(r => r.group === g && rank(r) === tier && (query || group !== 'balance' || r.tierShifted));
      const matched = r => (r.name + ' ' + r.base).toLowerCase().includes(query);
      list.sort((a, b) => Number(!!b.tierShifted) - Number(!!a.tierShifted));
      if (query) list.sort((a, b) => Number(matched(b)) - Number(matched(a)));
      const sample = rule?.conditions.find(c => c.field === 'BaseType')?.value || rule?.name || list[0]?.base || groups[g];
      const s = structuredClone(rule?.style ?? style(g, tier)), preview = el('div', 'lf-ground');
      function update() {
        if (rule) rule.style = s; else cfg.looks[focus] = s;
        save(); show();
        const p = body.querySelector('.lf-selected .lf-drop');
        if (p) { const isEmpty = p.classList.contains('lf-empty-plate'); p.replaceWith(plate(isEmpty ? t('Пустой тир', 'Empty tier') : sample, s, () => showPane(2), !visible(g, tier), isEmpty ? 'lf-empty-plate' : '', true)); }
      }
      function show() { preview.replaceChildren(plate(sample, s, () => {})); }
      show();
      const colors = ['', ...data.colors], colorNames = [t('Выкл', 'Off'), ...lang === 'ru'
        ? ['Красный', 'Зелёный', 'Синий', 'Коричневый', 'Белый', 'Жёлтый', 'Голубой', 'Серый', 'Оранжевый', 'Розовый', 'Фиолетовый'] : data.colors];
      const shapeNames = lang === 'ru'
        ? ['Круг', 'Ромб', 'Шестиугольник', 'Квадрат', 'Звезда', 'Треугольник', 'Крест', 'Луна', 'Капля', 'Змей', 'Пятиугольник', 'Домик'] : data.shapes;
      const sizeNames = lang === 'ru' ? ['Крупная', 'Средняя', 'Малая'] : ['Large', 'Medium', 'Small'];
      const picker = (k, name) => {
        const rgb = '#' + s[k].slice(0, 3).map(x => x.toString(16).padStart(2, '0')).join('');
        const color = input('color', rgb, v => {
          s[k] = [...v.slice(1).match(/../g).map(x => parseInt(x, 16)), s[k][3]];
          update();
        });
        const title = name + ' · ' + filterUI.opacity;
        const opacity = input('range', s[k][3], v => { s[k][3] = v; update(); }, { min: 0, max: 255, title });
        opacity.setAttribute('aria-label', title);
        return el('div', 'lf-channel', label(name, color), opacity);
      };
      const lockedInspectorHidden = !rule && list.length > 0 && list.every(r => r.auto === 11);
      const curShow = rule ? !!rule.show : visible(g, tier);
      const inspectorVisNode = lockedInspectorHidden ? note(t('Скрыто', 'Hidden')) : rule ? select([true, false], curShow, v => { rule.show = v; save(); center(); }, [t('Виден', 'Shown'), t('Скрыт', 'Hidden')]) : (() => {
        const b = el('span', 'lf-vis-badge ' + (curShow ? 'is-shown' : 'is-hidden'), curShow ? t('Виден', 'Shown') : t('Скрыт', 'Hidden'));
        b.dataset.inspectorVis=String(curShow);
        return b;
      })();
      const muteBadge = el('span', 'lf-mute-badge' + (s.disableDropSound ? ' is-muted' : ''), s.disableDropSound ? 'DisableDropSound' : t('Звук падения вкл.', 'Drop sound on'));
      inspector.replaceChildren(
        el('h3', '', (rule?.name || groups[g]) + ' · ' + names[tier]),
        preview,
        row(inspectorVisNode, button(t('Стиль темы', 'Theme style'), () => { if (rule) delete rule.style; else delete cfg.looks[focus]; render(); })),
        el('div', 'lf-ink', picker('text', t('Текст', 'Text')), picker('border', t('Рамка', 'Border')), picker('background', t('Фон', 'Background')),
          label(t('Шрифт', 'Font'), input('range', s.font, v => { s.font = v; update(); }, { min: 18, max: 45 }))),
        row(label(t('Луч', 'Beam'), select(colors, s.beam, v => { s.beam = v; update(); }, colorNames)),
          label(t('Временный', 'Temp'), input('checkbox', s.temp, v => { s.temp = v; update(); }))),
        el('div', 'lf-icon-grid',
          label(t('Иконка', 'Icon'), select(colors, s.icon, v => { s.icon = v; update(); }, colorNames)),
          label(t('Форма', 'Shape'), select(data.shapes, s.shape, v => { s.shape = v; update(); }, shapeNames)),
          label(t('Размер', 'Size'), select([0, 1, 2], s.size, v => { s.size = v; update(); }, sizeNames))),
        el('div', 'lf-sound-row',
          label(t('Звук', 'Sound'), indexed([colorNames[0], ...Array.from({ length: 16 }, (_, i) => i + 1)], s.sound, v => { s.sound = v; update(); })),
          label(t('Громкость', 'Volume'), input('range', s.volume, v => { s.volume = v; update(); }, { min: 0, max: 300 })),
          input('text', s.custom, v => { s.custom = v; update(); }, { placeholder: 'CustomAlertSound.wav' }),
          label(t('Тихое падение', 'Disable drop sound'), input('checkbox', !!s.disableDropSound, v => {
            s.disableDropSound = v;
            muteBadge.className = 'lf-mute-badge' + (v ? ' is-muted' : '');
            muteBadge.textContent = v ? 'DisableDropSound' : t('Звук падения вкл.', 'Drop sound on');
            update();
          })),
          muteBadge,
          button(t('▶ Пример сигнала', '▶ Sample beep'), () => {
            if (!s.sound || s.custom) return;
            playFilterSound(s.sound, s.volume);
          })));
      if (rule) return;
      const members = el('div', 'lf-members');
      let count = 60;
      function memberLabel(r) {
        const pool = r.unique && sharedTiers.get(r.base);
        const shared = pool?.count > 1 && r.tierShifted
          ? note(t('Общая база', 'Shared base') + ' · ' + tierName(pool.tier)) : null;
        return el('span', '', r.name, badge(r), note((r.unique ? r.base + ' · ' : '') + (r.weight ?? '—')), shared);
      }
      function moveItem(r, targetTier) {
        if (targetTier === -1) delete cfg.overrides[r.id];
        else cfg.overrides[r.id] = targetTier;
        focus = key(g, rank(r));
        render();
      }
      function showMembers(term = '') {
        members.replaceChildren();
        const subset = list.filter(r => (r.name + ' ' + r.base).toLowerCase().includes(term.toLowerCase()));
        if (!subset.length) {
          members.append(note(list.length === 0 ? t('В этом тире сейчас нет предметов', 'No items in this tier') : t('Нет совпадений', 'No matches')));
          return;
        }
        const pillSpecs = [
          ['S', 0], ['A', 1], ['B', 2], ['C', 3], ['D', 4], [t('Скр', 'Hide'), 11], [t('Авто', 'Auto'), -1]
        ];
        subset.slice(0, count).forEach(r => {
          const itemEl = el('div', 'lf-member-item');
          itemEl.draggable = r.auto !== 11;
          itemEl.ondragstart = ev => {
            draggedItemId = r.id;
            try { ev.dataTransfer?.setData('text/plain', r.id); } catch {}
          };
          itemEl.ondragend = () => { draggedItemId = ''; body.querySelectorAll('.lf-drop-target').forEach(n => n.classList.remove('lf-drop-target')); };
          const topRow = el('div', 'lf-member-top',
            memberLabel(r),
            r.auto === 11 ? null : select([...names.keys(), -1], tier, v => moveItem(r, v), [...names, t('Авто', 'Auto')], filterUI.tier + ' · ' + r.name),
            r.id.startsWith('extra:') ? button('×', () => { cfg.extraBases[g] = cfg.extraBases[g].filter(x => x !== r.base); delete cfg.overrides[r.id]; render(); }) : null);
          itemEl.append(topRow);
          if (r.auto !== 11) {
            const curOv = cfg.overrides[r.id];
            const pills = el('div', 'lf-member-pills',
              ...pillSpecs.map(([lbl, tv]) => {
                const active = tv === -1 ? curOv === undefined : tier === tv && curOv !== undefined;
                const pill = button(lbl, () => moveItem(r, tv), 'lf-pill' + (active ? ' is-cur' : '') + (tv === 11 ? ' is-hide' : ''));
                pill.setAttribute('aria-pressed', String(active));
                return pill;
              }));
            itemEl.append(pills);
          }
          members.append(itemEl);
        });
        if (subset.length > count) members.append(button(t('Ещё', 'More'), () => { count += 60; showMembers(term); }));
      }
      showMembers();
      const custom = input('text', '', () => {}, { placeholder: t('Тип базы', 'Base type'), maxLength: 300 });
      if (g !== 'default') inspector.append(row(custom, button('+', () => {
        const name = custom.value.trim(); if (!name) return;
        const existing = rows.filter(r => r.group === g && r.base === name);
        if (existing.length) existing.forEach(r => cfg.overrides[r.id] = tier);
        else { (cfg.extraBases[g] ??= []).push(name); cfg.overrides['extra:' + g + ':' + name] = tier; }
        render();
      })), input('search', '', v => showMembers(v), { placeholder: t('Предметы тира (можно перетаскивать)', 'Tier items (drag onto tier row)') }), members);
      inspector.insertBefore(button(t('Сбросить правило к стандарту', 'Reset rule to default'), () => {
        delete cfg.looks[focus]; delete cfg.visibility[focus];
        for (const r of rows) if (r.group === g && (rank(r) === tier || r.auto === tier)) {
          delete cfg.overrides[r.id];
          if (r.id.startsWith('extra:')) cfg.extraBases[g] = cfg.extraBases[g].filter(x => x !== r.base);
        }
        render();
      }, 'lf-reset'), inspector.querySelector('.lf-members'));
    }

    function openCustom(i) {
      navigate(group, 'rules'); focus = 'custom:' + i; inspect(); body.querySelectorAll('.lf-card')[i]?.scrollIntoView({ block: 'nearest' });
    }
    function jump(x) {
      if (x.reason === 'custom') return openCustom(cfg.rules.findIndex(r => r.name === x.name));
      const parts = x.name.split(':');
      if (parts[0] === 'exotic' || parts[0] === 'quest') focus = 'default:4';
      else if (x.reason === 'default') focus = 'default:4';
      else if (groups[parts[0]]) focus = parts[0] + ':' + (Number.isFinite(Number(parts[1])) ? Number(parts[1]) : x.tier);
      else focus = 'default:4';
      group = focus.split(':')[0]; tool = ''; render();
      showPane(1); body.querySelector('.lf-selected')?.scrollIntoView({ block: 'nearest' });
    }

    function drop(baseType, areaLevel = 83, rarity = 'Normal') {
      const r = rows.find(x => x.base === baseType && !x.unique);
      const classMap = data.classMap || {};
      const itemClass = r?.itemClass || '';
      const mapped = classMap[itemClass];
      const clsFallback = { currency: 'Stackable Currency', scarab: 'Map Fragments', fragment: 'Map Fragments', gold: 'Gold', card: 'Divination Cards', map: 'Maps', gem: 'Skill Gems', league: 'Idols' };
      const resolvedClass = mapped || clsFallback[r?.group] || (itemClass ? itemClass : '');
      return {
        baseType, class: resolvedClass, rarity, itemLevel: areaLevel, areaLevel, dropLevel: r?.level || 1,
        sockets: 0, linkedSockets: 0, quality: 0, corrupted: false, fracturedItem: false, synthesisedItem: false,
        stackSize: 1, mapTier: resolvedClass === 'Maps' ? Number(baseType.match(/\(Tier (\d+)\)/)?.[1] || 16) : 0,
        gemLevel: 0, mirrored: false, hasInfluence: false, memoryStrands: 0, foulborn: false,
        replica: false, blightedMap: false, uberBlightedMap: false, transfiguredGem: false,
        socketGroup: '', width: 1, height: 1
      };
    }

    const reasonLabel = r => ({
      custom: t('Своё правило', 'Custom rule'),
      manual: t('Ручное переопределение', 'Manual override'),
      balance: t('Сдвиг баланса', 'Balance shift'),
      strictness: t('Скрыто строгостью', 'Hidden by strictness'),
      safety: t('Защита безопасности', 'Safety guard'),
      default: t('Правило по умолчанию', 'Default fallback'),
      auto: t('Автоматическое правило', 'Automatic rule')
    }[r] || r);

    function check() {
      const area = el('textarea', ''), result = card(), options = el('datalist', '');
      options.id = 'lf-items';
      const choices = rows.filter(x => !['mtx', 'campaign', 'vendor', 'chance', 'quality'].includes(x.group));
      for (const name of new Set(choices.map(x => x.name))) options.append(new Option(name, name));
      const lookup = input('search', '', v => { area.value = v; test(); }, { placeholder: t('Поиск по базе', 'Catalog lookup') });
      lookup.setAttribute('list', options.id);
      area.placeholder = t('Вставьте текст предмета из игры (Ctrl+C)', 'Paste item text from game (Ctrl+C)');

      const presets = [
        { label: 'Mirror', d: () => ({ ...drop('Mirror of Kalandra', 83, 'Normal'), class: 'Stackable Currency' }) },
        { label: 'Divine', d: () => ({ ...drop('Divine Orb', 83, 'Normal'), class: 'Stackable Currency' }) },
        { label: 'Chaos', d: () => ({ ...drop('Chaos Orb', 83, 'Normal'), class: 'Stackable Currency' }) },
        { label: 'Wisdom', d: () => ({ ...drop('Scroll of Wisdom', 83, 'Normal'), class: 'Stackable Currency' }) },
        { label: 'Gold ×3500', d: () => ({ ...drop('Gold', 83, 'Normal'), class: 'Gold', stackSize: 3500 }) },
        { label: 'Map T16', d: () => ({ ...drop('Map (Tier 16)', 83, 'Rare'), class: 'Maps', mapTier: 16 }) },
        { label: 'Nightmare Map', d: () => ({ ...drop('Nightmare Map', 83, 'Rare'), class: 'Maps', mapTier: 16 }) },
        { label: '6-Link', d: () => ({ ...drop('Vaal Regalia', 83, 'Rare'), class: 'Body Armours', sockets: 6, linkedSockets: 6, socketGroup: 'RRGGBB' }) },
        { label: 'Rare Idol', d: () => ({ ...drop('Conqueror Idol', 83, 'Rare'), class: 'Idols' }) },
        { label: 'MemoryStrands 60', d: () => ({ ...drop('Hubris Circlet', 83, 'Rare'), class: 'Helmets', memoryStrands: 60 }) },
        { label: 'Foulborn Unique', d: () => ({ ...drop('Heavy Belt', 83, 'Unique'), class: 'Belts', foulborn: true }) },
        { label: 'Awakened Gem', d: () => ({ ...drop('Awakened Added Chaos Damage Support', 83, 'Normal'), class: 'Support Gems', gemLevel: 1 }) },
        { label: t('Ботинки акт 2', 'Act 2 Boots'), d: () => ({ ...drop('Iron Greaves', 18, 'Magic'), class: 'Boots', areaLevel: 18, itemLevel: 18 }) }
      ];

      let timer;
      if (signal) signal.onabort = () => clearTimeout(timer);

      const controlsHost = el('div', '');
      function evaluateDrop(d) {
        simState = d;
        const seq = ++revision;
        call('evaluate', { items: [d] }, ({ items: [x] }) => {
          if (seq !== revision) return;
          const rKey = x.effectiveReason || x.reason;
          const traceBox = el('div', 'lf-trace',
            el('div', 'lf-trace-hdr',
              el('strong', '', x.name),
              el('span', 'lf-reason-badge', reasonLabel(rKey)),
              button(t('Перейти к правилу', 'Jump to rule'), () => jump(x), 'lf-pill')));
          const traceList = el('div', 'lf-trace-list');
          if (Array.isArray(x.trace) && x.trace.length) {
            for (const step of x.trace) {
              traceList.append(el('div', 'lf-trace-item ' + (step.passed ? 'is-ok' : 'is-fail'),
                (step.passed ? '✓ ' : '✗ ') + step.expr));
            }
          } else {
            traceList.append(note(t('Правило по умолчанию (ни одно выше не совпало).', 'Fallback rule (no earlier rule matched).')));
          }
          traceBox.append(traceList);
          result.replaceChildren(
            row(
              el('span', 'lf-vis-badge ' + (x.show ? 'is-shown' : ''), x.show ? t('Показать', 'Show') : t('Скрыть', 'Hide')),
              x.reason === 'custom' ? x.name : (groups[x.name.split(':')[0]] || x.name) + ' · ' + names[x.tier],
              badge(x)),
            el('div', 'lf-ground', plate((d.stackSize > 1 ? d.stackSize + ' × ' : '') + d.baseType, x.style, () => jump(x))),
            traceBox);
        });
      }

      function renderSimControls() {
        if (!simState) { controlsHost.replaceChildren(); return; }
        const d = simState;
        const numCtrl = (lbl, field, min, max) => label(lbl, input('number', d[field] ?? 0, v => {
          d[field] = Math.max(min, Math.min(max, Number(v) || 0));
          evaluateDrop(d);
        }, { min, max }));
        const flagCtrl = (lbl, field) => label(lbl, input('checkbox', !!d[field], v => {
          d[field] = v;
          evaluateDrop(d);
        }));
        controlsHost.replaceChildren(
          el('div', 'lf-sim-grid',
            numCtrl('AreaLevel', 'areaLevel', 1, 83),
            numCtrl('ItemLevel', 'itemLevel', 1, 100),
            numCtrl('StackSize', 'stackSize', 1, 100000),
            numCtrl('MapTier', 'mapTier', 0, 17),
            numCtrl('Quality', 'quality', 0, 30),
            numCtrl('LinkedSockets', 'linkedSockets', 0, 6),
            numCtrl('MemoryStrands', 'memoryStrands', 0, 100)),
          el('div', 'lf-sim-flags',
            flagCtrl('Fractured', 'fracturedItem'),
            flagCtrl('Synthesised', 'synthesisedItem'),
            flagCtrl('Foulborn', 'foulborn'),
            flagCtrl('Mirrored', 'mirrored')));
      }

      function test() {
        clearTimeout(timer);
        const seq = ++revision;
        timer = setTimeout(() => {
          if (!area.isConnected || signal?.aborted) return;
          const text = area.value.trim(), lines = text.split(/\r?\n/);
          if (seq !== revision || !text) { simState = null; renderSimControls(); return result.replaceChildren(); }
          const field = re => lines.find(x => re.test(x))?.split(':').slice(1).join(':').trim() || '';
          const separator = lines.findIndex(x => x.startsWith('----'));
          const header = lines.slice(0, separator < 0 ? lines.length : separator);
          const base = header.at(-1) || text, known = choices.find(r => r.unique && r.name === header.at(-2)) || choices.find(r => r.name === base) ||
            choices.filter(r => !r.unique && base.includes(r.base)).sort((a, b) => b.base.length - a.base.length)[0];
          const rarity = field(/^(Rarity|Редкость):/);
          const d = drop(known?.base || base, 83, known?.unique ? 'Unique' : ({ Обычный: 'Normal', Волшебный: 'Magic', Редкий: 'Rare', Уникальный: 'Unique' })[rarity] || (['Unique', 'Rare', 'Magic', 'Normal'].includes(rarity) ? rarity : known?.group === 'base' && !rarity ? 'Rare' : 'Normal'));
          d.class = field(/^(Item Class|Класс предмета|Класс):/) || d.class;
          const number = re => Number(field(re).match(/\d+/)?.[0] || 0);
          d.itemLevel = number(/^(Item Level|Уровень предмета):/) || d.itemLevel;
          d.quality = number(/^(Quality|Качество):/);
          d.stackSize = number(/^(Stack Size|Размер стопки):/) || 1;
          d.mapTier = number(/^(Map Tier|Уровень карты):/) || d.mapTier;
          const sockets = field(/^(Sockets|Гнёзда|Гнезда):/).split(' ').map(x => x.replaceAll('-', '').length);
          d.sockets = sockets.reduce((a, b) => a + b, 0);
          d.linkedSockets = Math.max(0, ...sockets);
          d.corrupted = /Corrupted|Осквернен/i.test(text);
          d.fracturedItem = /Fractured Item|Расколотый предмет/i.test(text);
          d.synthesisedItem = /Synthesised Item|Синтезированный предмет/i.test(text);
          d.foulborn = /Foulborn/i.test(text);
          d.mirrored = /Mirrored|Отражён/i.test(text);
          d.memoryStrands = number(/^(Memory Strands|Нити памяти):/);
          renderSimControls();
          evaluateDrop(d);
        }, 120);
      }

      const presetBar = el('div', 'lf-presets',
        ...presets.map(p => button(p.label, () => {
          const d = p.d();
          area.value = d.baseType;
          simState = d;
          renderSimControls();
          evaluateDrop(d);
        }, 'lf-preset-btn')));

      area.oninput = test;
      body.append(el('h3', '', tools.check), presetBar, lookup, options, area, controlsHost, result);
      if (simState) { renderSimControls(); evaluateDrop(simState); }
    }

    function scenario() {
      function pick(pool) {
        const weight = r => r.weight ?? 1;
        let roll = Math.random() * pool.reduce((sum, r) => sum + weight(r), 0);
        return pool.find(r => (roll -= weight(r)) < 0) ?? pool[0];
      }
      if (mode === 'all') {
        const samples = names.map((_, i) => rows.find(r => rank(r) === i && r.group === 'currency') || rows.find(r => rank(r) === i && !['vendor', 'mtx', 'chance'].includes(r.group)));
        return samples.filter(Boolean).map(r => ({ ...drop(r.base, r.group === 'campaign' ? 35 : 83, r.unique ? 'Unique' : r.group === 'base' ? 'Rare' : 'Normal'), quality: r.quality || 0 })).concat(drop('Driftwood Club'));
      }
      const boss = mode === 'boss', campaign = mode === 'campaign', level = campaign ? [5, 15, 25, 35, 42, 48, 53, 58, 62, 67][act - 1] : 83;
      const bases = rows.filter(r => r.group === 'base' && r.level <= level && r.weight > 0 && rank(r) >= 2);
      const scarabs = rows.filter(r => r.group === 'scarab' && r.base.includes('Scarab') && r.level <= level && rank(r) >= 2 && r.weight > 0);
      const minor = ['Scroll of Wisdom', 'Portal Scroll', 'Orb of Transmutation', 'Orb of Augmentation', 'Chromatic Orb', 'Orb of Alteration', "Armourer's Scrap", "Blacksmith's Whetstone"];
      const pool = rows.filter(r => minor.includes(r.base) && r.level <= level && r.group === 'currency' && rank(r) >= 2 && r.weight !== 0);
      const out = [];
      for (let i = 0; i < (boss ? 22 : campaign ? 12 : 24); i++) {
        const roll = Math.random();
        if (roll < .32) out.push(drop(pick(bases)?.base || 'Iron Ring', level, 'Rare'));
        else if (!campaign && roll < .41) out.push(drop(pick(scarabs)?.base || 'Chaos Orb', level));
        else if (level >= 12 && roll < (campaign ? .34 : boss ? .73 : .49)) out.push(drop('Chaos Orb', level));
        else out.push(drop(pool.length ? pick(pool).base : 'Scroll of Wisdom', level));
      }
      if (!campaign && Math.random() < (boss ? .8 : .025)) {
        const tIdx = Math.random() < (boss ? .25 : .03) ? 0 : 1;
        const premium = rows.filter(r => r.group === 'currency' && rank(r) === tIdx && r.base !== 'Mirror of Kalandra' && r.weight > 0);
        const mirror = Math.random() < (boss ? .01 : .00001);
        out.push(drop(mirror ? 'Mirror of Kalandra' : pick(premium)?.base || 'Divine Orb'));
      }
      return out;
    }

    function preview() {
      const ground = el('div', 'lf-ground'), summary = note('');
      function paint(items) {
        ground.replaceChildren(); summary.textContent = items.filter(x => x.show).length + ' / ' + items.length;
        for (const x of items) if (x.show || alt) {
          const labelNode = plate((x.drop.stackSize > 1 ? x.drop.stackSize + ' × ' : '') + x.drop.baseType, x.style, () => jump(x), !x.show);
          if (x.tierShifted) labelNode.append(badge(x));
          ground.append(labelNode);
        }
      }
      function run(again) {
        const seq = ++revision;
        if (again || !drops.length) drops = mode.startsWith('T') ? [] : scenario();
        const done = ({ items }) => { if (seq === revision) { drops = items.map(x => x.drop); paint(items); } };
        if (drops.length) call('evaluate', { items: drops }, done);
        else call('simulate', { tier: Number(mode.slice(1)), mode: 'map' }, done);
      }
      const maps = Array.from({ length: 17 }, (_, i) => 'T' + (i + 1));
      body.append(row(
        select(['map', 'boss', 'all', 'campaign', ...maps], mode, v => { mode = v; drops = []; center(); },
          [t('Обычная карта T16', 'Normal T16 map'), t('Богатый дроп / Босс', 'Rich loot / Boss'), t('Витрина всех тиров', 'All tiers'), t('Кампания', 'Campaign'), ...maps.map(x => x + t(' · сервер', ' · server'))]),
        mode === 'campaign' ? select([1, 2, 3, 4, 5, 6, 7, 8, 9, 10], act, v => { act = v; run(true); }) : null,
        button(t('Симулировать', 'Roll drops'), () => run(true), 'lf-primary'),
        summary,
        label(t('Показать скрытые (Alt)', 'Show hidden (Alt)'), input('checkbox', alt, v => { alt = v; run(false); }))),
      ground);
      run(false);
    }

    function rules() {
      const freshRule = () => ({ field: 'BaseType', op: '==', value: 'Chaos Orb' });
      const list = cfg.rules;
      body.append(row(t('Первое совпадение имеет приоритет', 'First match wins'), button(t('+ Правило', '+ Rule'), () => {
        list.push({ name: t('Правило ', 'Rule ') + (list.length + 1), enabled: true, show: true, tier: 2, conditions: [freshRule()] }); render();
      })));
      list.forEach((r, i) => {
        const move = j => { focus = ''; if (j >= 0 && j < list.length) { list.splice(i, 1); list.splice(j, 0, r); render(); } };
        const block = card(row(input('checkbox', r.enabled, v => r.enabled = v), input('text', r.name, v => r.name = v),
          button(t('Вид', 'Style'), () => openCustom(i)), select([true, false], r.show, v => { r.show = v; inspect(); }, [t('Показать', 'Show'), t('Скрыть', 'Hide')]), indexed(names, r.tier, v => { r.tier = v; inspect(); }),
          button('↑', () => move(i - 1)), button('↓', () => move(i + 1)), button(t('Удалить', 'Delete'), () => { focus = ''; list.splice(i, 1); render(); })));
        r.conditions.forEach((c, j) => {
          const boolFields = ['Corrupted', 'FracturedItem', 'SynthesisedItem', 'Mirrored', 'HasInfluence', 'Foulborn', 'Replica', 'BlightedMap', 'UberBlightedMap', 'TransfiguredGem'];
          const bool = boolFields.includes(c.field);
          const str = ['Class', 'BaseType', 'SocketGroup'].includes(c.field);
          const opts = bool ? ['True', 'False'] : c.field === 'Rarity' ? ['Normal', 'Magic', 'Rare', 'Unique'] : null;
          block.append(row(
            select(data.fields, c.field, v => {
              c.field = v;
              c.op = v === 'SocketGroup' ? '>=' : '==';
              c.value = v === 'Rarity' ? 'Normal' : boolFields.includes(v) ? 'True' : v === 'Class' ? 'Maps' : v === 'BaseType' ? 'Chaos Orb' : v === 'SocketGroup' ? '3RGB' : '1';
              render();
            }, data.fields.map(k => k === 'BaseType' ? t('Тип базы', 'Base type') : k)),
            select(c.field === 'SocketGroup' ? ['==', '>=', '<=', '!='] : bool ? ['=='] : str ? ['==', '!='] : ['==', '>=', '<='], c.op, v => c.op = v),
            opts ? select(opts, c.value, v => c.value = v) : input(str ? 'text' : 'number', c.value, v => c.value = String(v)),
            r.conditions.length > 1 ? button('×', () => { r.conditions.splice(j, 1); render(); }) : null));
        });
        block.append(button(t('+ Условие', '+ Condition'), () => { r.conditions.push(freshRule()); render(); }));
        body.append(block);
      });
    }

    function patch() {
      const area = el('textarea', ''), preview = el('pre', '');
      area.placeholder = 'NeverSink · .filter'; area.value = original; area.oninput = () => original = area.value;
      const file = input('file', '', () => {}, { accept: '.filter' });
      file.onchange = async () => { if (file.files.length) area.value = original = await file.files[0].text(); };
      const run = saveFile => call('patch', { input: saveFile ? original : '', groups: [...selected] }, d => {
        preview.textContent = d.block;
        if (saveFile && d.text) download(d.text, 'LocalExile_Patched.filter');
        else if (saveFile) root.querySelector('dialog output').textContent = t('Вставьте фильтр', 'Paste a filter');
      });
      modal(card(el('output', ''), file, area, row(...patchGroups.map(k => label(categories[k], input('checkbox', selected.has(k), v => {
        if (v) selected.add(k); else selected.delete(k); run(false);
      })))), row(button(t('Скачать с правками', 'Download patched filter'), () => run(true), 'lf-primary'), t('Приоритетный блок', 'Priority block')), preview));
      run(false);
    }

    root.addEventListener('input', save);
    root.addEventListener('change', save);
    load(state.index, true);
    let busy = false;
    async function refreshCatalog() {
      if (signal?.aborted || !root.isConnected) { clearInterval(timer); return; }
      if (busy || document.hidden) return;
      busy = true;
      try {
        const version = await request('/api/filter/version');
        if (!version.ok || version.data.version === data.version || signal?.aborted) return;
        const next = await request('/api/filter/catalog');
        if (!next.ok || !root.isConnected || signal?.aborted) return;
        const item = tool === 'check' ? body.querySelector('textarea')?.value : '';
        setCatalog(next.data);
        drops = [];
        render(true);
        root.querySelector('dialog[open]')?.dispatchEvent(new Event('catalogchange'));
        if (item) {
          const area = body.querySelector('textarea');
          area.value = item;
          area.dispatchEvent(new Event('input'));
        }
      } finally { busy = false; }
    }
    const timer = setInterval(refreshCatalog, 1000);
    document.addEventListener('bs-profile-applied', refreshCatalog, { signal });
    signal?.addEventListener('abort', () => clearInterval(timer), { once: true });
    document.addEventListener('visibilitychange', refreshCatalog, { signal });
  });
};

let held = false;
function altToggle(e) {
  if (e.key !== 'Alt') return;
  const box = document.querySelector('.lf-body input[type=checkbox]');
  if (!box?.getClientRects().length) { held = false; return; }
  if (e.type === 'keydown' && !e.repeat && box && !box.checked && document.querySelector('.lf-preview.lf-active')) {
    e.preventDefault(); held = true; box.click();
  } else if (e.type === 'keyup' && held) { held = false; if (box?.checked && document.querySelector('.lf-preview.lf-active')) box.click(); }
}
document.addEventListener('keydown', altToggle);
document.addEventListener('keyup', altToggle);
})();
