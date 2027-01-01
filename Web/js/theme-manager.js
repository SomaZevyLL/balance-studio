// Shared Theme Engine & Visual FX Layer for Balance Studio (Admin :7075 + Guest Portal :7076)
// Pure DOM node creation, offline-only, zero layout-shift, cross-tab storage sync.
const THEME_I18N = {
  ru: {
    btnLabel: 'Тема',
    btnTitle: 'Оформление и визуальные эффекты',
    popTitle: 'Оформление',
    defaultName: 'Стандарт',
    defaultDesc: 'Тёмный обсидиан, золотые акценты и мягкий свет',
    obsidianName: 'Обсидиан · старое золото',
    obsidianDesc: 'Графит, янтарь и тёмная бирюза',
    atlasName: 'Звёздный Атлас',
    atlasDesc: 'Индиго, сирень и холодный свет',
    faridunName: 'Фаридун',
    faridunDesc: 'Нефрит, песок и бирюза',
    vaalName: 'Кровь ваал',
    vaalDesc: 'Сливовый фон и светлый коралл',
    slateName: 'Северный сланец',
    slateDesc: 'Стальной фон и мятные акценты',
    parchmentName: 'Пергамент',
    parchmentDesc: 'Светлая бумага и тёмная бронза',
    nyName: 'Новый год 2027',
    nyDesc: 'Хвойно-сапфировая зима, гирлянда и снегопад',
    fxLabel: 'Эффекты и анимации',
    fxHint: 'Снег, блик от курсора, переливы и фоновые свечения',
    activeMark: 'Активно',
  },
  en: {
    btnLabel: 'Theme',
    btnTitle: 'Appearance and visual effects',
    popTitle: 'Appearance',
    defaultName: 'Default',
    defaultDesc: 'Dark obsidian surfaces, warm gold and subtle light',
    obsidianName: 'Obsidian · Antique Gold',
    obsidianDesc: 'Graphite, amber and teal',
    atlasName: 'Celestial Atlas',
    atlasDesc: 'Indigo, lilac and starlight',
    faridunName: 'Faridun Mirage',
    faridunDesc: 'Jade, sand and turquoise',
    vaalName: 'Vaal Blood',
    vaalDesc: 'Plum, coral and amber',
    slateName: 'Nordic Slate',
    slateDesc: 'Steel, blue and mint',
    parchmentName: 'Parchment',
    parchmentDesc: 'Ivory, ink and dark bronze',
    nyName: 'New Year 2027',
    nyDesc: 'Sapphire-evergreen winter, garland and snowfall',
    fxLabel: 'Effects & animations',
    fxHint: 'Snowfall, cursor sheen, foil shimmer and glow',
    activeMark: 'Active',
  }
};

const bsTheme = (() => {
  const THEME_KEY = 'bs_theme';
  const FX_KEY = 'bs_theme_fx';
  const SVG_NS = 'http://www.w3.org/2000/svg';
  const CARD_SELECTOR = '.card, .lg-tile, .df-entry, .cosm-chance-card, .mtx-card, .portal-hero, .dr-card, .lp-card';

  const registry = [
    {
      id: 'default',
      nameKey: 'defaultName',
      descKey: 'defaultDesc',
      swatch: 'default',
      festive: false,
    },
    {
      id: 'newyear-2027',
      nameKey: 'nyName',
      descKey: 'nyDesc',
      swatch: 'newyear-2027',
      festive: true,
      badgeText: '2027',
    },
    { id: 'obsidian', nameKey: 'obsidianName', descKey: 'obsidianDesc', swatch: 'obsidian', festive: false },
    { id: 'atlas', nameKey: 'atlasName', descKey: 'atlasDesc', swatch: 'atlas', festive: false },
    { id: 'faridun', nameKey: 'faridunName', descKey: 'faridunDesc', swatch: 'faridun', festive: false },
    { id: 'vaal', nameKey: 'vaalName', descKey: 'vaalDesc', swatch: 'vaal', festive: false },
    { id: 'slate', nameKey: 'slateName', descKey: 'slateDesc', swatch: 'slate', festive: false },
    { id: 'parchment', nameKey: 'parchmentName', descKey: 'parchmentDesc', swatch: 'parchment', festive: false },
  ];

  let currentTheme = 'default';
  let currentFx = true;
  let popoverOpen = false;
  let initialized = false;

  // Lantern state
  let litCard = null;
  let lanternRaf = 0;
  let pendingPtr = null;
  let lanternWired = false;

  // Snowfall canvas state (3-layer depth adapted from Waypoint ChristmasSnowOverlay)
  let snowCanvas = null;
  let snowCtx = null;
  let snowRaf = 0;
  let snowFlakes = [];
  let snowLastTs = 0;
  let snowTime = 2.4;
  let snowWidth = 0;
  let snowHeight = 0;

  // Garland resize observer
  let garlandResizeObserver = null;
  let garlandHost = null;

  function storageGet(key) {
    if (typeof window !== 'undefined' && window.bsStorage && typeof window.bsStorage.get === 'function') {
      return window.bsStorage.get(key);
    }
    try { return window.localStorage.getItem(key); } catch { return null; }
  }

  function storageSet(key, val) {
    if (typeof window !== 'undefined' && window.bsStorage && typeof window.bsStorage.set === 'function') {
      return window.bsStorage.set(key, val);
    }
    try { window.localStorage.setItem(key, val); return true; } catch { return false; }
  }

  function prefersReducedMotion() {
    try {
      return Boolean(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
    } catch {
      return false;
    }
  }

  function getLang() {
    const dl = document.documentElement?.lang;
    if (dl === 'ru' || dl === 'en') return dl;
    if (typeof window !== 'undefined' && window.bsStorage && typeof window.bsStorage.getLang === 'function') {
      return window.bsStorage.getLang();
    }
    return 'ru';
  }

  function dict() {
    return THEME_I18N[getLang()] || THEME_I18N.ru;
  }

  function findTheme(id) {
    return registry.find(t => t.id === id) || registry[0];
  }

  function readStoredTheme() {
    const raw = storageGet(THEME_KEY);
    if (registry.some(t => t.id === raw)) return raw;
    return document.documentElement.dataset.surface === 'portal' ? 'obsidian' : 'slate';
  }

  function readStoredFx() {
    const raw = storageGet(FX_KEY);
    if (raw === 'on') return true;
    if (raw === 'off') return false;
    return !prefersReducedMotion();
  }

  function svgEl(tag, attrs) {
    const el = document.createElementNS(SVG_NS, tag);
    if (attrs) {
      for (const [k, v] of Object.entries(attrs)) el.setAttribute(k, String(v));
    }
    return el;
  }

  function createPaletteIconSvg() {
    const svg = svgEl('svg', { viewBox: '0 0 24 24', width: 14, height: 14, fill: 'none', stroke: 'currentColor', 'stroke-width': 1.8, 'stroke-linecap': 'round', 'stroke-linejoin': 'round', 'aria-hidden': 'true' });
    svg.append(
      svgEl('path', { d: 'M12 3a9 9 0 1 0 0 18h1.5a2.5 2.5 0 0 0 0-5H12a1.5 1.5 0 0 1 0-3h4.5A4.5 4.5 0 0 0 12 3z' }),
      svgEl('circle', { cx: 7.5, cy: 10.5, r: 1 }),
      svgEl('circle', { cx: 10.5, cy: 7.5, r: 1 }),
      svgEl('circle', { cx: 14.5, cy: 7.5, r: 1 })
    );
    return svg;
  }

  function createSnowflakeSvg(size, cls) {
    const attrs = { viewBox: '0 0 24 24', width: size, height: size, fill: 'none', stroke: 'currentColor', 'stroke-width': 1.9, 'stroke-linecap': 'round', 'stroke-linejoin': 'round', 'aria-hidden': 'true' };
    if (cls) attrs.class = cls;
    const svg = svgEl('svg', attrs);
    svg.append(
      svgEl('path', { d: 'M12 2v20M4.93 7l14.14 10M19.07 7L4.93 17' }),
      svgEl('path', { d: 'M9.5 4.5L12 7l2.5-2.5M9.5 19.5L12 17l2.5 2.5' }),
      svgEl('path', { d: 'M5.5 10.5L8 9.2 7 6.5M18.5 13.5L16 14.8l1 2.7' }),
      svgEl('path', { d: 'M18.5 10.5L16 9.2 17 6.5M5.5 13.5L8 14.8 7 17.5' })
    );
    return svg;
  }

  // ---- Cursor Lantern (delegated rAF, visible hovered card only) ----
  function clearLitCard() {
    if (!litCard) return;
    litCard.removeAttribute('data-bs-lit');
    litCard.style.removeProperty('--bs-mx');
    litCard.style.removeProperty('--bs-my');
    litCard = null;
  }

  function flushLanternFrame() {
    lanternRaf = 0;
    if (!currentFx || document.hidden || !pendingPtr) {
      clearLitCard();
      return;
    }
    const { target, x, y } = pendingPtr;
    pendingPtr = null;
    const card = target && typeof target.closest === 'function' ? target.closest(CARD_SELECTOR) : null;
    if (!card || !card.isConnected) {
      clearLitCard();
      return;
    }
    const rect = card.getBoundingClientRect();
    if (rect.width <= 0 || rect.height <= 0) {
      clearLitCard();
      return;
    }
    if (litCard && litCard !== card) clearLitCard();
    litCard = card;
    card.dataset.bsLit = '1';
    card.style.setProperty('--bs-mx', `${Math.round(x - rect.left)}px`);
    card.style.setProperty('--bs-my', `${Math.round(y - rect.top)}px`);
  }

  function onPointerMove(e) {
    if (!currentFx || document.hidden) return;
    if (e.pointerType === 'touch') return;
    pendingPtr = { target: e.target, x: e.clientX, y: e.clientY };
    if (!lanternRaf) lanternRaf = requestAnimationFrame(flushLanternFrame);
  }

  function onPointerLeaveWindow() {
    pendingPtr = null;
    if (lanternRaf) { cancelAnimationFrame(lanternRaf); lanternRaf = 0; }
    clearLitCard();
  }

  function syncLanternListeners() {
    if (currentFx && !lanternWired) {
      document.addEventListener('pointermove', onPointerMove, { passive: true });
      window.addEventListener('blur', onPointerLeaveWindow);
      document.addEventListener('pointerleave', onPointerLeaveWindow);
      lanternWired = true;
    } else if (!currentFx && lanternWired) {
      document.removeEventListener('pointermove', onPointerMove);
      window.removeEventListener('blur', onPointerLeaveWindow);
      document.removeEventListener('pointerleave', onPointerLeaveWindow);
      lanternWired = false;
      onPointerLeaveWindow();
    }
  }

  // ---- Festive Garland (draped cord + 4-color twinkling bulbs, 0px layout shift) ----
  function resolveHeaderHost() {
    return document.getElementById('studioHeader') || document.querySelector('.portal-hero');
  }

  function buildGarlandSvg(width) {
    const w = Math.max(240, Math.round(width || window.innerWidth || 1200));
    const spacing = 56;
    const count = Math.max(4, Math.min(36, Math.floor(w / spacing)));
    const step = w / count;

    const svg = svgEl('svg', {
      class: 'bs-ny-garland-svg',
      viewBox: `0 0 ${w} 18`,
      preserveAspectRatio: 'none',
      'aria-hidden': 'true',
    });

    // Subtle top wire glow + draped quadratic bezier cord swags
    let cordD = 'M 0 1.2';
    for (let i = 0; i < count; i++) {
      const x0 = i * step;
      const x1 = x0 + step;
      const mid = (x0 + x1) * 0.5;
      cordD += ` Q ${mid.toFixed(1)} 7.2 ${x1.toFixed(1)} 1.2`;
    }
    svg.append(
      svgEl('line', { class: 'bs-ny-cord-glow', x1: 0, y1: 1, x2: w, y2: 1 }),
      svgEl('path', { class: 'bs-ny-cord', d: cordD })
    );

    for (let i = 0; i < count; i++) {
      const bx = ((i + 0.5) * step).toFixed(1);
      const by = 6.2;
      const colorCls = 'bs-ny-bulb-c' + (i % 4);
      const phaseCls = 'bs-ny-bulb-p' + (i % 4);
      const g = svgEl('g', { class: `bs-ny-bulb ${phaseCls}` });
      g.append(
        svgEl('circle', { class: `bs-ny-bulb-halo ${colorCls}`, cx: bx, cy: by, r: 5.2 }),
        svgEl('ellipse', { class: colorCls, cx: bx, cy: by, rx: 2.1, ry: 2.6 }),
        svgEl('circle', { class: 'bs-ny-bulb-spec', cx: (Number(bx) - 0.55).toFixed(1), cy: (by - 0.7).toFixed(1), r: 0.65 })
      );
      svg.appendChild(g);
    }
    return svg;
  }

  function updateGarland() {
    const existing = document.getElementById('bsNyGarland');
    const isFestive = findTheme(currentTheme).festive;
    if (!isFestive) {
      if (garlandResizeObserver) { garlandResizeObserver.disconnect(); garlandResizeObserver = null; }
      garlandHost = null;
      existing?.remove();
      return;
    }
    const host = resolveHeaderHost();
    if (!host) return;
    let wrap = existing;
    if (!wrap || wrap.parentElement !== host) {
      existing?.remove();
      wrap = document.createElement('div');
      wrap.id = 'bsNyGarland';
      wrap.className = 'bs-ny-garland';
      wrap.setAttribute('aria-hidden', 'true');
      host.prepend(wrap);
    }
    const rect = host.getBoundingClientRect();
    wrap.replaceChildren(buildGarlandSvg(rect.width || window.innerWidth));
    if (garlandHost !== host) {
      if (garlandResizeObserver) garlandResizeObserver.disconnect();
      garlandHost = host;
      if (typeof ResizeObserver !== 'undefined') {
        garlandResizeObserver = new ResizeObserver(() => {
          const g = document.getElementById('bsNyGarland');
          if (!g || !garlandHost) return;
          const rw = garlandHost.getBoundingClientRect().width;
          if (rw > 0) g.replaceChildren(buildGarlandSvg(rw));
        });
        garlandResizeObserver.observe(host);
      }
    }
  }

  // ---- Delicate 2027 Snowflake Badge next to logo ----
  function updateLogoBadge() {
    const existing = document.getElementById('bsNyBadge');
    const spec = findTheme(currentTheme);
    if (!spec.festive || !spec.badgeText) {
      existing?.remove();
      return;
    }
    const adminBrand = document.querySelector('#studioHeader .brand');
    const portalBrand = document.querySelector('.portal-hero .u-row');
    const host = adminBrand || portalBrand;
    if (!host) return;
    let badge = existing;
    if (!badge || badge.parentElement !== host) {
      existing?.remove();
      badge = document.createElement('span');
      badge.id = 'bsNyBadge';
      badge.className = 'bs-ny-badge';
      badge.setAttribute('aria-hidden', 'true');
      const year = document.createElement('span');
      year.textContent = spec.badgeText;
      badge.append(createSnowflakeSvg(11, 'bs-ny-badge-ico'), year);
      host.appendChild(badge);
    }
  }

  // ---- 3-Layer Depth Snowfall Canvas (adapted from Waypoint ChristmasSnowOverlay) ----
  function createFlakeSet() {
    const list = [];
    let seed = 20270101;
    const rand = () => {
      seed = (seed * 1664525 + 1013904223) >>> 0;
      return seed / 4294967296;
    };
    // Layer 0: 14 soft far bokeh flakes
    for (let i = 0; i < 14; i++) {
      list.push({
        layer: 0,
        x: rand(),
        y: rand(),
        r: 2.2 + rand() * 2.6,
        speed: 12 + rand() * 12,
        swayAmp: 4 + rand() * 7,
        swayFreq: 0.4 + rand() * 0.45,
        phase: rand() * Math.PI * 2,
        alpha: 0.16 + rand() * 0.16,
        angle: 0,
        spin: 0,
      });
    }
    // Layer 1: 16 mid glowing flakes
    for (let i = 0; i < 16; i++) {
      list.push({
        layer: 1,
        x: rand(),
        y: rand(),
        r: 1.5 + rand() * 1.7,
        speed: 24 + rand() * 22,
        swayAmp: 9 + rand() * 12,
        swayFreq: 0.65 + rand() * 0.75,
        phase: rand() * Math.PI * 2,
        alpha: 0.28 + rand() * 0.28,
        angle: 0,
        spin: 0,
      });
    }
    // Layer 2: 6 foreground rotating 6-arm crystals
    for (let i = 0; i < 6; i++) {
      list.push({
        layer: 2,
        x: rand(),
        y: rand(),
        r: 4.5 + rand() * 3.6,
        speed: 34 + rand() * 22,
        swayAmp: 13 + rand() * 15,
        swayFreq: 0.5 + rand() * 0.55,
        phase: rand() * Math.PI * 2,
        alpha: 0.26 + rand() * 0.22,
        angle: rand() * Math.PI * 2,
        spin: (rand() * 2 - 1) * 0.65,
      });
    }
    return list;
  }

  function resizeSnowCanvas() {
    if (!snowCanvas || !snowCtx) return;
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    snowWidth = Math.max(1, window.innerWidth || 1280);
    snowHeight = Math.max(1, snowCanvas.clientHeight || 84);
    snowCanvas.width = Math.round(snowWidth * dpr);
    snowCanvas.height = Math.round(snowHeight * dpr);
    snowCtx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }

  function drawCrystalFlake(ctx, x, y, r, angle, alpha) {
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(angle);
    ctx.strokeStyle = `rgba(220, 246, 255, ${alpha.toFixed(3)})`;
    ctx.lineWidth = 1.05;
    ctx.lineCap = 'round';
    ctx.beginPath();
    for (let arm = 0; arm < 6; arm++) {
      const a = (Math.PI / 3) * arm;
      const ca = Math.cos(a);
      const sa = Math.sin(a);
      ctx.moveTo(0, 0);
      ctx.lineTo(ca * r, sa * r);
      const bx = ca * r * 0.62;
      const by = sa * r * 0.62;
      const bl = r * 0.30;
      ctx.moveTo(bx, by);
      ctx.lineTo(bx + Math.cos(a + 0.65) * bl, by + Math.sin(a + 0.65) * bl);
      ctx.moveTo(bx, by);
      ctx.lineTo(bx + Math.cos(a - 0.65) * bl, by + Math.sin(a - 0.65) * bl);
    }
    ctx.stroke();
    ctx.restore();
  }

  function drawCornerFrost(ctx, w) {
    const rad = Math.min(200, w * 0.16);
    const gl = ctx.createRadialGradient(0, 0, 0, 0, 0, rad);
    gl.addColorStop(0, 'rgba(170, 232, 255, 0.08)');
    gl.addColorStop(0.55, 'rgba(130, 206, 245, 0.03)');
    gl.addColorStop(1, 'rgba(100, 180, 235, 0)');
    ctx.fillStyle = gl;
    ctx.fillRect(0, 0, rad, rad);

    const gr = ctx.createRadialGradient(w, 0, 0, w, 0, rad);
    gr.addColorStop(0, 'rgba(170, 232, 255, 0.08)');
    gr.addColorStop(0.55, 'rgba(130, 206, 245, 0.03)');
    gr.addColorStop(1, 'rgba(100, 180, 235, 0)');
    ctx.fillStyle = gr;
    ctx.fillRect(w - rad, 0, rad, rad);
  }

  function stepSnow(ts) {
    snowRaf = 0;
    if (!snowCanvas || !snowCtx || !currentFx || !findTheme(currentTheme).festive || document.hidden) {
      return;
    }
    const dt = snowLastTs ? Math.min(0.05, Math.max(0.001, (ts - snowLastTs) / 1000)) : 0.016;
    snowLastTs = ts;
    snowTime += dt;

    const w = snowWidth;
    const h = snowHeight;
    const invW = 1 / w;
    const invH = 1 / h;
    const breeze = Math.sin(snowTime * 0.22) * 11 + Math.sin(snowTime * 0.53 + 1.1) * 4.5;

    snowCtx.clearRect(0, 0, w, h);
    drawCornerFrost(snowCtx, w);

    for (let i = 0; i < snowFlakes.length; i++) {
      const f = snowFlakes[i];
      const windMul = f.layer === 0 ? 0.35 : f.layer === 1 ? 0.7 : 1.05;
      const vx = breeze * windMul + Math.sin(snowTime * f.swayFreq + f.phase) * f.swayAmp;
      f.x += vx * dt * invW;
      f.y += f.speed * dt * invH;
      if (f.layer === 2) f.angle += f.spin * dt;
      if (f.y > 1.04) {
        f.y = -0.04;
        f.x = (f.x + 1 + Math.sin(f.phase + snowTime * 0.7) * 0.07) % 1;
      }
      if (f.x < -0.04) f.x += 1.08;
      else if (f.x > 1.04) f.x -= 1.08;

      const px = f.x * w;
      const py = f.y * h;
      const rem = h - py;
      const fade = rem >= 56 ? 1 : rem <= 0 ? 0 : (rem / 56) * (rem / 56) * (3 - 2 * (rem / 56));
      const a = f.alpha * fade;
      if (a <= 0.01) continue;

      if (f.layer === 0) {
        const g = snowCtx.createRadialGradient(px, py, 0, px, py, f.r * 1.9);
        g.addColorStop(0, `rgba(232, 248, 255, ${a.toFixed(3)})`);
        g.addColorStop(0.55, `rgba(155, 222, 255, ${(a * 0.45).toFixed(3)})`);
        g.addColorStop(1, 'rgba(120, 200, 255, 0)');
        snowCtx.fillStyle = g;
        snowCtx.beginPath();
        snowCtx.arc(px, py, f.r * 1.9, 0, Math.PI * 2);
        snowCtx.fill();
      } else if (f.layer === 1) {
        snowCtx.fillStyle = `rgba(148, 220, 255, ${(a * 0.28).toFixed(3)})`;
        snowCtx.beginPath();
        snowCtx.arc(px, py, f.r * 1.65, 0, Math.PI * 2);
        snowCtx.fill();
        snowCtx.fillStyle = `rgba(244, 251, 255, ${a.toFixed(3)})`;
        snowCtx.beginPath();
        snowCtx.arc(px, py, f.r, 0, Math.PI * 2);
        snowCtx.fill();
      } else {
        drawCrystalFlake(snowCtx, px, py, f.r, f.angle, a);
      }
    }

    snowRaf = requestAnimationFrame(stepSnow);
  }

  function stopAndRemoveSnow() {
    if (snowRaf) {
      cancelAnimationFrame(snowRaf);
      snowRaf = 0;
    }
    snowLastTs = 0;
    window.removeEventListener('resize', resizeSnowCanvas);
    if (snowCanvas) {
      snowCanvas.remove();
      snowCanvas = null;
      snowCtx = null;
    }
    const orphan = document.getElementById('bsSnowCanvas');
    if (orphan) orphan.remove();
  }

  function syncSnowCanvas() {
    const shouldRun = findTheme(currentTheme).festive && currentFx && !prefersReducedMotion();
    if (!shouldRun) {
      stopAndRemoveSnow();
      return;
    }
    if (!document.body) return;
    if (!snowCanvas) {
      snowCanvas = document.createElement('canvas');
      snowCanvas.id = 'bsSnowCanvas';
      snowCanvas.className = 'bs-snow-canvas';
      snowCanvas.setAttribute('aria-hidden', 'true');
      document.body.appendChild(snowCanvas);
      snowCtx = snowCanvas.getContext('2d');
      if (!snowFlakes.length) snowFlakes = createFlakeSet();
      resizeSnowCanvas();
      window.addEventListener('resize', resizeSnowCanvas, { passive: true });
    }
    if (!document.hidden && !snowRaf) {
      snowLastTs = 0;
      snowRaf = requestAnimationFrame(stepSnow);
    }
  }

  // ---- Header Button & Compact Popover (Pure DOM) ----
  function renderButton() {
    const btn = document.getElementById('bsThemeBtn');
    if (!btn) return;
    const t = dict();
    const spec = findTheme(currentTheme);
    btn.title = t.btnTitle;
    btn.setAttribute('aria-label', `${t.btnLabel}: ${t[spec.nameKey] || spec.id}`);
    btn.setAttribute('aria-expanded', String(popoverOpen));

    const ico = document.createElement('span');
    ico.className = 'bs-theme-btn-ico';
    ico.setAttribute('aria-hidden', 'true');
    ico.appendChild(spec.festive ? createSnowflakeSvg(14) : createPaletteIconSvg());

    const lbl = document.createElement('span');
    lbl.className = 'bs-theme-btn-lbl';
    lbl.textContent = t.btnLabel;

    const dot = document.createElement('span');
    dot.className = 'bs-theme-btn-dot';
    dot.setAttribute('aria-hidden', 'true');

    btn.replaceChildren(ico, lbl, dot);
  }

  function renderPopover() {
    const pop = document.getElementById('bsThemePopover');
    if (!pop) return;
    const t = dict();

    const hdr = document.createElement('div');
    hdr.className = 'bs-theme-pop-hdr';
    const title = document.createElement('h3');
    title.id = 'bsThemePopTitle';
    title.className = 'bs-theme-pop-title';
    title.textContent = t.popTitle;
    hdr.appendChild(title);

    const list = document.createElement('div');
    list.className = 'bs-theme-list';
    list.setAttribute('role', 'radiogroup');
    list.setAttribute('aria-labelledby', 'bsThemePopTitle');

    for (const spec of registry) {
      const isActive = spec.id === currentTheme;
      const opt = document.createElement('button');
      opt.type = 'button';
      opt.className = 'bs-theme-opt' + (isActive ? ' is-active' : '');
      opt.dataset.themeOption = spec.id;
      opt.setAttribute('role', 'radio');
      opt.tabIndex = isActive ? 0 : -1;
      opt.setAttribute('aria-checked', String(isActive));

      const sw = document.createElement('span');
      sw.className = 'bs-theme-swatches';
      sw.dataset.swatch = spec.swatch;
      sw.setAttribute('aria-hidden', 'true');
      for (let i = 1; i <= 3; i++) {
        const dot = document.createElement('span');
        dot.className = `bs-sw bs-sw-${i}`;
        sw.appendChild(dot);
      }

      const meta = document.createElement('span');
      meta.className = 'bs-theme-opt-meta';
      const name = document.createElement('span');
      name.className = 'bs-theme-opt-name';
      name.textContent = t[spec.nameKey] || spec.id;
      const desc = document.createElement('span');
      desc.className = 'bs-theme-opt-desc';
      desc.textContent = t[spec.descKey] || '';
      meta.append(name, desc);

      const chk = document.createElement('span');
      chk.className = 'bs-theme-check';
      chk.setAttribute('aria-hidden', 'true');
      chk.textContent = '✓';

      opt.append(sw, meta, chk);
      opt.addEventListener('click', () => {
        setTheme(spec.id);
        closePopover(true);
      });
      list.appendChild(opt);
    }

    list.addEventListener('keydown', e => {
      const i = registry.findIndex(s => s.id === currentTheme);
      const steps = { ArrowLeft: -1, ArrowUp: -1, ArrowRight: 1, ArrowDown: 1, Home: -i, End: registry.length - 1 - i };
      if (!(e.key in steps)) return;
      e.preventDefault();
      e.stopPropagation();
      setTheme(registry[(i + steps[e.key] + registry.length) % registry.length].id);
      pop.querySelector('[aria-checked="true"]')?.focus();
    });
    const fxRow = document.createElement('label');
    fxRow.className = 'bs-theme-fx-row';
    fxRow.setAttribute('for', 'bsThemeFxToggle');

    const fxCopy = document.createElement('span');
    fxCopy.className = 'bs-theme-fx-copy';
    const fxLbl = document.createElement('span');
    fxLbl.className = 'bs-theme-fx-lbl';
    fxLbl.textContent = t.fxLabel;
    const fxHint = document.createElement('span');
    fxHint.className = 'bs-theme-fx-hint';
    fxHint.textContent = t.fxHint;
    fxCopy.append(fxLbl, fxHint);

    const fxInput = document.createElement('input');
    fxInput.type = 'checkbox';
    fxInput.id = 'bsThemeFxToggle';
    fxInput.className = 'bs-toggle';
    fxInput.checked = currentFx;
    fxInput.addEventListener('change', () => {
      setFx(fxInput.checked);
    });

    fxRow.append(fxCopy, fxInput);
    pop.replaceChildren(hdr, list, fxRow);
  }

  function closePopover(restoreFocus = false) {
    if (!popoverOpen) return;
    popoverOpen = false;
    const pop = document.getElementById('bsThemePopover');
    const btn = document.getElementById('bsThemeBtn');
    if (pop) pop.classList.add('hidden');
    if (btn) {
      btn.setAttribute('aria-expanded', 'false');
      if (restoreFocus) btn.focus({ preventScroll: true });
    }
  }

  function openPopover() {
    const pop = document.getElementById('bsThemePopover');
    const btn = document.getElementById('bsThemeBtn');
    if (!pop || !btn) return;
    // Close change navigator if open on admin header
    const chgPop = document.getElementById('changeNavPopover');
    if (chgPop && !chgPop.classList.contains('hidden')) {
      chgPop.classList.add('hidden');
      document.getElementById('hdrModified')?.setAttribute('aria-expanded', 'false');
    }
    popoverOpen = true;
    renderPopover();
    pop.classList.remove('hidden');
    btn.setAttribute('aria-expanded', 'true');
    alignPopover();
    pop.querySelector('[aria-checked="true"]')?.focus({ preventScroll: true });
    pop.querySelector('[aria-checked="true"]')?.scrollIntoView({ block: 'nearest' });
  }

  function alignPopover() {
    if (!popoverOpen) return;
    const pop = document.getElementById('bsThemePopover');
    const btn = document.getElementById('bsThemeBtn');
    if (!pop || !btn) return;
    const rect = btn.getBoundingClientRect();
    pop.style.setProperty('--theme-left', Math.max(10, Math.min(innerWidth - pop.offsetWidth - 10, rect.right - pop.offsetWidth)) + 'px');
    pop.style.setProperty('--theme-top', Math.max(8, Math.min(rect.bottom + 8, innerHeight - 176)) + 'px');
  }

  function togglePopover() {
    if (popoverOpen) closePopover(false);
    else openPopover();
  }

  function applyDomState() {
    const root = document.documentElement;
    if (root) {
      const changed = root.dataset.theme !== currentTheme;
      if (changed) root.classList.add('bs-theme-switching');
      root.dataset.theme = currentTheme;
      if (changed) {
        // Commit foreground, background and border together, including across light/dark.
        void root.offsetWidth;
        root.classList.remove('bs-theme-switching');
      }
      root.dataset.fx = currentFx ? 'on' : 'off';
    }
    syncLanternListeners();
    updateGarland();
    updateLogoBadge();
    syncSnowCanvas();
    renderButton();
    if (popoverOpen) renderPopover();
  }

  function setTheme(themeId, persist = true) {
    const next = findTheme(themeId).id;
    currentTheme = next;
    if (persist) storageSet(THEME_KEY, next);
    applyDomState();
  }

  function setFx(enabled, persist = true) {
    currentFx = Boolean(enabled);
    if (persist) storageSet(FX_KEY, currentFx ? 'on' : 'off');
    applyDomState();
  }

  function localize() {
    renderButton();
    if (popoverOpen) renderPopover();
  }

  function register(spec) {
    if (!spec || typeof spec.id !== 'string' || !spec.id) return false;
    if (registry.some(t => t.id === spec.id)) return false;
    registry.push({
      id: spec.id,
      nameKey: spec.nameKey || spec.id,
      descKey: spec.descKey || '',
      swatch: spec.swatch || spec.id,
      festive: Boolean(spec.festive),
      badgeText: spec.badgeText || '',
    });
    if (popoverOpen) renderPopover();
    return true;
  }

  function wireEvents() {
    window.addEventListener('resize', alignPopover, { passive: true });
    document.getElementById('bsThemeWrap')?.addEventListener('focusout', () => {
      queueMicrotask(() => {
        const wrap = document.getElementById('bsThemeWrap');
        if (popoverOpen && !wrap?.contains(document.activeElement) && document.activeElement !== document.body)
          closePopover(false);
      });
    });
    const btn = document.getElementById('bsThemeBtn');
    if (btn) {
      btn.addEventListener('click', e => {
        e.stopPropagation();
        togglePopover();
      });
    }

    document.addEventListener('click', e => {
      if (!popoverOpen) return;
      const wrap = document.getElementById('bsThemeWrap');
      if (wrap && wrap.contains(e.target)) return;
      closePopover(false);
    });

    document.addEventListener('keydown', e => {
      if (e.key === 'Escape' && popoverOpen) {
        e.preventDefault();
        e.stopPropagation();
        closePopover(true);
      }
    }, true);

    document.addEventListener('visibilitychange', () => {
      if (document.hidden) {
        if (snowRaf) { cancelAnimationFrame(snowRaf); snowRaf = 0; }
        onPointerLeaveWindow();
      } else {
        if (snowCanvas && currentFx && findTheme(currentTheme).festive && !snowRaf) {
          snowLastTs = 0;
          snowRaf = requestAnimationFrame(stepSnow);
        }
      }
    });

    window.addEventListener('storage', e => {
      if (!e) return;
      if (e.key === THEME_KEY) {
        setTheme(readStoredTheme(), false);
      } else if (e.key === FX_KEY) {
        setFx(readStoredFx(), false);
      } else if (e.key === 'bs_lang') {
        localize();
      }
    });

    try {
      const mq = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)');
      if (mq && typeof mq.addEventListener === 'function') {
        mq.addEventListener('change', () => {
          const explicit = storageGet(FX_KEY);
          if (explicit !== 'on' && explicit !== 'off') setFx(!mq.matches, false);
          else syncSnowCanvas();
        });
      }
    } catch {}
  }

  function init() {
    if (initialized) return;
    initialized = true;
    currentTheme = readStoredTheme();
    currentFx = readStoredFx();
    wireEvents();
    applyDomState();
  }

  // Apply dataset attributes immediately before DOMContentLoaded to avoid any F5 flash
  currentTheme = readStoredTheme();
  currentFx = readStoredFx();
  if (typeof document !== 'undefined' && document.documentElement) {
    document.documentElement.dataset.theme = currentTheme;
    document.documentElement.dataset.fx = currentFx ? 'on' : 'off';
  }

  if (typeof document !== 'undefined') {
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
  }

  return {
    register,
    list: () => registry.map(t => ({ ...t })),
    getTheme: () => currentTheme,
    setTheme,
    getFx: () => currentFx,
    setFx,
    localize,
    openPopover,
    closePopover,
  };
})();

if (typeof window !== 'undefined') window.bsTheme = bsTheme;
