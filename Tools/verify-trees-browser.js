'use strict';
const assert = require('node:assert/strict');

// Run inside StudioChecks' isolated HTTP fixture, with the normal QoL CDP error guards.
module.exports = async function verifyTrees({ send, js, click, mouseClick, setVal, wait, until, hits, treeCalls, basePort }) {
  async function capture(name) {
    if (!process.env.BS_TREE_SCREENSHOTS) return;
    await wait(380);
    const { data } = await send('Page.captureScreenshot', { format: 'png' });
    require('node:fs').writeFileSync(require('node:path').join(process.env.BS_TREE_SCREENSHOTS, name + '.png'), Buffer.from(data, 'base64'));
  }
  const graph = await (await fetch('http://127.0.0.2:' + basePort + '/api/trees/graph?tree=character')).json();
  const visible = graph.nodes.filter(n => !n.isJustIcon && !n.isProxy);
  const node = visible.find(n => n.kind === 'normal' && !n.isExpansion && n.vanillaStats.length === 1 && n.vanillaStats[0].value > 0);
  const other = visible.find(n => n.graphId === 58921) || visible.find(n => n.kind === 'notable' && n.ascendancyKey == null && n.descendancyKey == null && n.vanillaStats.length >= 3) || visible.find(n => n.kind === 'notable' && n.vanillaStats.length);
  const ascNotable = visible.find(n => n.graphId === 8419) || visible.find(n => n.kind === 'notable' && n.ascendancyKey != null && n.vanillaStats.length);
  const mastery = graph.nodes.find(n => n.kind === 'mastery' && graph.masteryEffects.some(e => e.groupIds.includes(n.masteryGroup)));
  assert(mastery, JSON.stringify(graph.nodes.find(n => n.kind === 'mastery')));
  const atlas = await (await fetch('http://127.0.0.2:' + basePort + '/api/trees/graph?tree=atlas')).json();
  const breach = await (await fetch('http://127.0.0.2:' + basePort + '/api/trees/graph?tree=breach')).json();
  assert.equal(breach.nodes.length, 98);
  assert.equal(breach.breachScaffoldNodes.length, 36);
  assert.equal(breach.breachScaffoldEdges.length, 40);
  const breachNode = breach.nodes.find(n => n.vanillaStats.length === 1 && n.vanillaStats[0].value > 1);
  const breachWomb = breach.breachScaffoldNodes.find(n => n.kind === 'breachWomb');
  const atlasNode = atlas.nodes.find(n => !n.isProxy && !n.isJustIcon && n.kind === 'normal' && n.vanillaStats.length);
  const ready = tree => until(`document.querySelector('[data-tree="${tree}"].active') && document.querySelector('.tree-message')?.hidden && document.querySelector('.tree-inspect h3')`, tree + ' graph');
  async function select(n) {
    await setVal('.tree-find input', String(n.graphId));
    await click('.tree-find button:last-child');
    await until(`document.querySelector('.tree-meta')?.textContent.includes('#${n.graphId}')`);
  }
  async function save(selector, path) {
    const start = treeCalls.length;
    await click(selector);
    for (let i = 0; i < 120; ++i) {
      const calls = treeCalls.slice(start);
      const postIdx = calls.findIndex(c => c.path === '/api/trees/' + path);
      const post = postIdx >= 0 ? calls[postIdx] : null;
      if (post && calls.slice(postIdx + 1).some(c => c.path === '/api/trees/config')) {
        await wait(100);
        return post.config;
      }
      await wait(60);
    }
    throw Error('Tree write or config refresh missing: ' + path + ' ' + JSON.stringify(treeCalls.slice(start)));
  }
  const preload = await send('Page.addScriptToEvaluateOnNewDocument', { source: `
    window.wrongFrames = 0;
    let frame = 0;
    window.treePaint = { gates: 0, active: 0 };
    const proto = CanvasRenderingContext2D.prototype;
    const activePaths = new WeakSet();
    for (const method of ['clearRect', 'roundRect', 'fillRect', 'fillText', 'stroke']) {
      const original = proto[method];
      proto[method] = function(...args) {
        if (this.canvas.closest('.tree-map')) {
          const [x,y,w,h] = args;
          if (method === 'clearRect') Object.assign(treePaint, { width:w, height:h, boxes: [], names: [], paths: [], tones: [], labels: [], nodePoints: [] });
          if (method === 'roundRect') treePaint.boxes.push({ x:x-.5, y:y-.5, right:x+w+.5, bottom:y+h+.5 });
          if (method === 'fillRect' && treePaint.boxes.length > treePaint.names.length) {
            const box = treePaint.boxes.at(-1);
            box.y = Math.min(box.y, y);
            box.x = Math.min(box.x, x);
            box.right = Math.max(box.right, x+w);
            box.bottom = Math.max(box.bottom, y+h);
          }
          if (method === 'fillText' && treePaint.boxes.length > treePaint.names.length) {
            const box = treePaint.boxes.at(-1), metrics = this.measureText(x);
            const half = Math.min(h, metrics.width)/2;
            box.x = Math.min(box.x, y-half);
            box.right = Math.max(box.right, y+half);
            box.y = Math.min(box.y, w-metrics.actualBoundingBoxAscent);
            box.bottom = Math.max(box.bottom, w+metrics.actualBoundingBoxDescent);
            treePaint.names.push(x);
            treePaint.tones.push(this.fillStyle);
          } else if (method === 'fillText') treePaint.labels.push(x);
          if (method === 'stroke' && activePaths.has(x)) treePaint.paths.push(this.globalAlpha);
        }
        return original.apply(this, args);
      };
    }
    const arcProto = proto.arc;
    proto.arc = function(x, y, r, ...rest) {
      if (this.canvas.closest('.tree-map') && r >= 1.5 && r <= 24) {
        const t = this.getTransform();
        if (Math.abs(t.a - (window.devicePixelRatio || 1)) < 0.05) {
          treePaint.nodePoints ||= [];
          treePaint.nodePoints.push({ x, y, r });
        }
      }
      return arcProto.call(this, x, y, r, ...rest);
    };
    const curve = CanvasRenderingContext2D.prototype.quadraticCurveTo;
    CanvasRenderingContext2D.prototype.quadraticCurveTo = function(...args) {
      if (this.canvas.closest('.tree-map') && this.getLineDash().length) treePaint.gates++;
      return curve.apply(this, args);
    };
    const append = Path2D.prototype.addPath;
    Path2D.prototype.addPath = function(...args) {
      if (document.querySelector('.tree-build button:not([hidden])')) { treePaint.active++; activePaths.add(this); }
      return append.apply(this, args);
    };
    const observer = new MutationObserver(() => {
      if (frame) return;
      frame = requestAnimationFrame(() => {
        frame = 0;
        if (!document.documentElement?.classList.contains('bs-booting') &&
            (document.querySelector('#groupGems')?.offsetHeight || document.querySelector('[data-ptab="patchnotes"].active')?.offsetHeight))
          wrongFrames++;
        if ((location.hash === '#trees/breach' || location.hash === '#balance/trees/breach' || location.search.includes('sub=breach')) &&
            !document.documentElement?.classList.contains('bs-booting') &&
            (document.querySelector('[data-tree].active:not([data-tree=breach])')?.offsetHeight ||
             document.querySelector('#routeBalance3Trees.active, #routeBalance3Atlas.active')?.offsetHeight)) wrongFrames++;
        if (document.querySelector('.tree-inspect h3')) observer.disconnect();
      });
    });
    observer.observe(document, { subtree:true, childList:true, attributes:true });` });
  const expected = [...graph.ascendancies, ...graph.descendancies].map(b => b.name).sort();
  async function checkIslands(labels = expected) {
    await until(`(c => treePaint.boxes?.length === ${labels.length} && treePaint.width === c?.clientWidth && treePaint.height === c?.clientHeight)(document.querySelector('.tree-map canvas'))`, 'island frames at current size');
    const { boxes, names } = await js('treePaint');
    assert.deepEqual(names.slice().sort(), labels);
    for (const [i, a] of boxes.entries()) for (const [j, b] of boxes.entries()) {
      if (j <= i) continue;
      assert(a.right < b.x || b.right < a.x || a.bottom < b.y || b.bottom < a.y,
        names[i] + ' overlaps ' + names[j] + JSON.stringify({ a, b }));
    }
  }
  async function checkFilteredBuild() {
    await setVal('.tree-find input', '');
    await until('treePaint.paths.includes(1)', 'visible build edges');
    await click('.tree-only');
    await until('treePaint.paths.length && treePaint.paths.every(a => a < .2)', 'muted build edges');
    await click('.tree-only');
    await until('treePaint.paths.includes(1)', 'restored build edges');
  }
  for (const lang of ['ru', 'en']) for (const width of [1366, 1920]) {
    const height = width === 1366 ? 768 : 1080;
    const altUrl = width === 1920;
    await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
    for (const guest of [false, true]) {
      const scope = guest ? 'portal' : 'admin';
      const url = 'http://localhost:' + (7075 + Number(guest)) + '/';
      const setup = await send('Page.addScriptToEvaluateOnNewDocument', { source: `
        localStorage.setItem('bs_lang', '${lang}');
        localStorage.setItem('bs_${scope}_tab', '${guest ? 'patchnotes' : 'gems'}');
        localStorage.setItem('bs_${scope}_subtabs', '{"trees":"character"}');` });
      const graphCount = () => hits('/api/trees/graph'), count = graphCount();
      await send('Page.navigate', { url: url + (altUrl ? '#trees/atlas' : '?tab=trees&sub=atlas') });
      await wait(150);
      await ready('atlas');
      await send('Page.removeScriptToEvaluateOnNewDocument', setup);
      assert.equal(graphCount(), count + 1);
      assert(await js("document.querySelector('.tree-tools select').options.length > 1"));
      await until(`new Set(treePaint.labels).size >= 37 &&
        Array.from(document.querySelectorAll('.tree-tools optgroup option'))
          .every(o => treePaint.labels.includes(o.textContent.split(' · ')[0]))`, 'Atlas overview labels in ' + lang);
      const inspectLayout = !guest && width === 1366 && lang === 'ru';
      if (inspectLayout) {
        await capture('atlas');
        const harvest = await js("Array.from(document.querySelectorAll('.tree-tools option')).find(o => o.textContent.startsWith('Harvest')).value");
        await setVal('.tree-tools select', harvest, 'change');
        await until("treePaint.labels.includes('Harvest')", 'Harvest cluster label');
        await capture('harvest');
      }
      assert.equal(await js('treePaint.gates'), 0);
      await select(atlas.nodes.find(n => n.graphId === atlas.gates[0][0]));
      await until('treePaint.gates > 0', 'dashed wormhole path on selection');
      await select(atlas.nodes.find(n => n.name === 'Heart of the Grove'));
      assert(await js("document.querySelector('.tree-diff').innerText.includes('60%') && !document.querySelector('.tree-diff').innerText.includes('_')"));
      if (!guest) {
        await setVal('.tree-stats input', '78');
        await until("document.querySelector('.tree-diff').innerText.includes('78%')", 'dynamic Harvest chance');
      }
      await setVal('.tree-tools select', '0', 'change');
      await select(atlasNode);
      if (!guest) {
        await setVal('.tree-stats input', '27');
        const saved = await save('.tree-actions .primary', 'node/save');
        assert.equal(saved.atlasNodes[atlasNode.graphId].stats[0].value, 27);
        await save('.tree-actions button:last-child', 'node/reset');
      }
      assert.equal(await js('wrongFrames'), 0);
      await click(guest ? '[data-ptab="trees"]' : '#routeBalance3Atlas');
      await ready('atlas');
      await click(guest ? '[data-tree="character"]' : '#routeBalance3Trees');
      await ready('character');
      await click(guest ? '[data-tree="atlas"]' : '#routeBalance3Atlas');
      await ready('atlas');
      await checkLegendLayouts(js, scope, lang, width, 'atlas');
      await click(guest ? '[data-tree="character"]' : '#routeBalance3Trees');
      await ready('character');
      assert(await js("document.querySelectorAll('.tree-tools optgroup').length >= 2"));
      await checkIslands();
      if (inspectLayout) await capture('character');
      assert.deepEqual(await js(`[...new Set(treePaint.tones)].map(t => treePaint.tones.filter(v => v === t).length).sort((a,b) => a-b)`), [3, 13, 21]);
      await click('.tree-zoom button:first-child');
      await js('new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve(true))))');
      await checkIslands();
      if (inspectLayout) {
        await click('.tree-zoom button:last-child');
        await click('.tree-zoom button:last-child');
        await wait(240);
        await capture('character-zoom');
        await click('.tree-zoom button:nth-child(2)');
        await wait(380);
      }
      const legend = await js(`(() => {
        const key = document.querySelector('.tree-key').getBoundingClientRect();
        const zoom = document.querySelector('.tree-zoom').getBoundingClientRect();
        const rows = [...document.querySelectorAll('.tree-key span:not([hidden])')].map(s => s.offsetTop);
        return { rows, gap: key.left - zoom.right, enabled: document.querySelector('.tree-semantic').getAttribute('aria-pressed') };
      })()`);
      assert.equal(legend.enabled, 'true');
      assert(new Set(legend.rows).size === 1 && legend.gap > 0, JSON.stringify(legend));
      await checkLegendLayouts(js, scope, lang, width, 'character');
      if (inspectLayout) {
        await setVal('.tree-tools select', '0', 'change');
        await capture('island');
        await checkIslands();
      }
      await select(node);
      await wait(380);
      const blank = await js("(() => { const r = document.querySelector('.tree-map canvas').getBoundingClientRect(); return { x:r.x+8, y:r.y+8 }; })()");
      for (const type of ['mousePressed','mouseReleased'])
        await send('Input.dispatchMouseEvent', { type, ...blank, button:'left', clickCount:1 });
      await mouseClick('.tree-map canvas');
      await until(`document.querySelector('.tree-meta')?.textContent.includes('#${node.graphId}') && document.querySelector('.tree-diff')`, 'canvas hit test');
      const layout = await js(`(() => {
        const c = document.querySelector('.tree-map canvas'), side = document.querySelector('.tree-side');
        return [c.width, c.height, side.getBoundingClientRect().bottom, document.documentElement.scrollWidth,
          getComputedStyle(side).overflowY, document.querySelector('.tree-view').innerText];
      })()`);
      assert(layout[0] > 0 && layout[1] > 0 && layout[2] <= height + 1 && layout[3] <= width && layout[4] === 'auto', JSON.stringify(layout));
      if (lang === 'en') assert(!/[а-яё]/i.test(layout[5]), layout[5]);
      if (guest) {
        assert(!await js(`!!document.querySelector('.tree-editor,.tree-reset')`));
        assert(await js(`document.querySelector('.tree-list button') && document.querySelector('.tree-diff').innerText.includes('42')`));
        // Hover selected modified small node on guest portal 7076 -> tooltip highlights modified stat green
        const gCenter = await js(`(() => { const r = document.querySelector('.tree-map canvas').getBoundingClientRect(); return { x: r.left + r.width/2, y: r.top + r.height/2 }; })()`);
        await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: gCenter.x, y: gCenter.y, button: 'none' });
        await until("document.querySelector('.tree-tip') && !document.querySelector('.tree-tip').hidden && document.querySelector('.tree-tip .tree-tip-delta')", 'guest portal green tooltip delta');
      } else {
        const primary = '.tree-actions .primary', reset = '.tree-actions button:last-child';
        const hoverSelectedTip = async label => {
          await wait(380);
          const center = await js(`(() => { const r = document.querySelector('.tree-map canvas').getBoundingClientRect(); return { x: r.left + r.width/2, y: r.top + r.height/2 }; })()`);
          await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: center.x + 1, y: center.y + 1, button: 'none' });
          await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: center.x, y: center.y, button: 'none' });
          await until("document.querySelector('.tree-tip') && !document.querySelector('.tree-tip').hidden", label);
          return js(`(() => ({
            text: document.querySelector('.tree-tip').innerText,
            deltas: [...document.querySelectorAll('.tree-tip .tree-tip-delta')].map(e => e.textContent),
            removed: [...document.querySelectorAll('.tree-tip .tree-tip-removed')].map(e => e.textContent),
            status: document.querySelector('.tree-tip .tree-tip-status')?.textContent || '',
            badge: document.querySelector('.tree-inspect .badge')?.textContent || ''
          }))()`);
        };
        // Regular notable (e.g. #58921 Disciple of the Slaughter with 3 vanilla stats): add 4th stat, save, verify badge + ring + green 4th line in tooltip + red strikethrough on zero
        await select(other);
        await setVal('.tree-add input[type=number]', '42');
        await setVal('.tree-add input[type=search]', 'base_maximum_life');
        await until(`document.querySelector('.tree-options button')?.textContent.includes('base_maximum_life')`);
        await click('.tree-options button');
        assert(await js("!document.querySelector('.tree-draft-note')?.hidden"), 'unsaved draft note visible before save');
        let cfg = await save(primary, 'node/save');
        assert.equal(cfg.characterNodes[other.graphId].stats.at(-1).value, 42);
        const notableTip = await hoverSelectedTip('notable hover tooltip');
        assert(notableTip.badge.length > 0 && notableTip.status.length > 0, 'Notable must display Modified badge & tooltip status: ' + JSON.stringify(notableTip));
        assert(notableTip.deltas.some(d => d.includes('42')), 'Notable tooltip must show 4th added stat in green (.tree-tip-delta): ' + JSON.stringify(notableTip));
        if (inspectLayout) await capture('notable-tooltip');
        await click('.tree-editor input[type=checkbox]');
        cfg = await save(primary, 'node/save');
        assert(cfg.characterNodes[other.graphId].zeroed);
        const zeroTip = await hoverSelectedTip('zeroed notable hover tooltip');
        assert(zeroTip.removed.length >= 1, 'Zeroed notable tooltip must highlight removed stats (.tree-tip-removed): ' + JSON.stringify(zeroTip));
        cfg = await save(reset, 'node/reset');
        assert(!cfg.characterNodes[other.graphId]);

        // Ascendancy notable (e.g. #8419 Determined Survivor): add stat, save, verify green tooltip delta, reset
        if (ascNotable) {
          await select(ascNotable);
          await setVal('.tree-add input[type=number]', '40');
          await setVal('.tree-add input[type=search]', 'base_maximum_life');
          await until(`document.querySelector('.tree-options button')?.textContent.includes('base_maximum_life')`);
          await click('.tree-options button');
          cfg = await save(primary, 'node/save');
          assert.equal(cfg.characterNodes[ascNotable.graphId].stats.at(-1).value, 40);
          const ascTip = await hoverSelectedTip('ascendancy notable hover tooltip');
          assert(ascTip.deltas.some(d => d.includes('40')), 'Ascendancy tooltip must show added stat in green (.tree-tip-delta): ' + JSON.stringify(ascTip));
          cfg = await save(reset, 'node/reset');
          assert(!cfg.characterNodes[ascNotable.graphId]);
        }

        await select(node);
        await setVal('.tree-add input[type=number]', '42');
        await setVal('.tree-add input[type=search]', 'base_maximum_life');
        await until(`document.querySelector('.tree-options button')?.textContent.includes('base_maximum_life')`);
        await click('.tree-options button');
        cfg = await save(primary, 'node/save');
        assert.equal(cfg.characterNodes[node.graphId].stats.at(-1).value, 42);
        await until(`document.querySelector('#tabBtnTrees .tab-mod-badge')?.innerText === '1'`);
        const smallTip = await hoverSelectedTip('small node hover tooltip');
        assert(smallTip.deltas.some(d => d.includes('42')), 'Small node tooltip must show added stat in green (.tree-tip-delta): ' + JSON.stringify(smallTip));
        await click('.tree-editor input[type=checkbox]');
        cfg = await save(primary, 'node/save');
        assert(cfg.characterNodes[node.graphId].zeroed && !cfg.characterNodes[node.graphId].stats.length);
        cfg = await save(reset, 'node/reset');
        assert(!cfg.characterNodes[node.graphId]);
        await select(mastery);
        await click('details[data-effect] summary');
        const hash = await js("document.querySelector('[data-effect][open]').dataset.effect");
        await click('details[open] input[type=checkbox]');
        cfg = await save('details[open] ' + primary, 'mastery/save');
        assert(cfg.masteryEffects[hash].zeroed);
        await click('.tree-only');
        await click('.tree-list button');
        assert.equal(await js("document.querySelector('[data-effect][open]').dataset.effect"), hash);
        await click('.tree-only');
        cfg = await save('details[open] ' + reset, 'mastery/reset');
        assert(!cfg.masteryEffects[hash]);
        await select(node);
        await setVal('.tree-stats input', '42');
        await save(primary, 'node/save');
        await until("document.querySelector('#tabBtnTrees .tab-mod-badge')?.innerText === '1'");
        await click('#hdrModified');
        await until("document.querySelector('[data-chg-tab=balance]')");
        await click('[data-chg-tab=balance]');
        await ready('character');
        await until("document.querySelector('.tree-diff')?.innerText.includes('42')");
      }
      await until("document.querySelector('.tree-build option[value*=PlayedHero]')");
      const hero = await js("document.querySelector('.tree-build option[value*=PlayedHero]').value");
      await setVal('.tree-build select', hero, 'change');
      await until("document.querySelector('.tree-build button:not([hidden])')?.textContent.includes('1 / 3')", 'build overlap');
      assert(await js('treePaint.active > 0'), 'active build path');
      await click('.tree-build button');
      assert.equal(await js("document.querySelector('.tree-find output').textContent"), '1/1');
      await click('.tree-build button');
      await setVal('.tree-find input', '');
      await click('.tree-only');
      assert.equal(await js("document.querySelector('.tree-find output').textContent"), '1');
      await click('.tree-only');
      await js(`(async () => {
        const original = HTMLAnchorElement.prototype.click, create = URL.createObjectURL;
        let blob;
        try {
          URL.createObjectURL = b => { blob = b; return create(b); };
          HTMLAnchorElement.prototype.click = function() { window.patchFile = this.download; };
          document.querySelector('.tree-export').click();
          window.patchText = await blob.text();
        } finally { HTMLAnchorElement.prototype.click = original; URL.createObjectURL = create; }
      })()`);
      assert.equal(await js('patchFile'), 'balance-studio-trees.json');
      assert.equal(await js(`JSON.parse(patchText).characterNodes[${node.graphId}].stats[0].value`), 42);
      if (!guest) {
        await click('.tree-copy');
        await select(other);
        await click('.tree-paste');
        await click('[data-scale="2"]');
        assert.equal(await js("document.querySelector('.tree-stats input').valueAsNumber"), 84);
        await until("document.querySelector('.tree-diff')?.innerText.includes('84')", 'formatted preview');
        await select(node);
        await click('.tree-bulk');
        await setVal('.tree-dialog [name=query]', '#' + node.graphId);
        await setVal('.tree-dialog [name=value]', '2');
        assert(await js("document.querySelector('.tree-apply').disabled"));
        await click('.tree-preview');
        await until("document.querySelector('.tree-apply:enabled') && document.querySelector('.tree-report').textContent.includes('84')", 'bulk preview');
        if (lang === 'en') assert(!/[а-яё]/i.test(await js("document.querySelector('.tree-dialog').innerText")));
        if (inspectLayout) await capture('bulk');
        await setVal('.tree-dialog [name=value]', '2');
        assert(await js("document.querySelector('.tree-apply').disabled"));
        await click('.tree-preview');
        await until("document.querySelector('.tree-apply:enabled')");
        const scaled = await save('.tree-apply', 'bulk');
        assert.equal(scaled.characterNodes[node.graphId].stats[0].value, 84);
        await js(`(() => {
          const transfer = new DataTransfer();
          transfer.items.add(new File([patchText], patchFile, { type: 'application/json' }));
          const picker = document.querySelector('.tree-files input');
          picker.files = transfer.files;
          picker.dispatchEvent(new Event('change'));
        })()`);
        await until("document.querySelector('.tree-dialog [name=mode]')");
        await setVal('.tree-dialog [name=mode]', altUrl ? 'replace' : 'merge', 'change');
        await click('.tree-preview');
        await until("document.querySelector('.tree-apply:enabled')");
        const restored = await save('.tree-apply', 'import');
        assert.equal(restored.characterNodes[node.graphId].stats[0].value, 42);
      } else assert(!await js("document.querySelector('.tree-import,.tree-bulk')"));
      await js("document.activeElement.blur(); document.body.dispatchEvent(new KeyboardEvent('keydown', { code: 'Escape', bubbles: true }))");
      assert(!await js("document.querySelector('.tree-inspect .tree-meta')"));
      await js("document.body.dispatchEvent(new KeyboardEvent('keydown', { code: 'Slash', bubbles: true }))");
      assert(await js("document.activeElement.matches('.tree-find input')"));
      assert.equal(graphCount(), count + 2, 'Cached trees across switches and writes');
      await click(guest ? '#pLangBtn' : '#langBtn');
      await ready('character');
      assert.equal(graphCount(), count + 2);
      await click('.tree-semantic');
      assert.equal(await js(`bsStorage.get('bs_${scope}_trees_semantic')`), '0');
      await js(`history.replaceState(null, '', '/'); bsStorage.setLang('${lang}');`);
      await send('Page.reload', { ignoreCache: true });
      await wait(220);
      await ready('character');
      assert.equal(await js('wrongFrames'), 0);
      assert.equal(await js("document.querySelector('.tree-semantic').getAttribute('aria-pressed')"), 'false');
      await checkIslands();
      assert.equal(await js('new Set(treePaint.tones).size'), 2);
      await click('.tree-semantic');
      assert.equal(await js(`bsStorage.get('bs_${scope}_trees_semantic')`), '1');
      assert.equal(await js("bsStorage.getSubtab('bs_" + scope + "_subtabs','trees')"), 'character');
      await click(guest ? '[data-sub="breach"][data-tree]' : '#routeBalance3Breach');
      await ready('breach');
      await checkLegendLayouts(js, scope, lang, width, 'breach');
      assert.equal(await js("bsStorage.getSubtab('bs_" + scope + "_subtabs','trees')"), 'breach');
      const labels = await js('TREE_I18N.' + lang + '.branchNames.slice().sort()');
      await checkIslands(labels);
      await js(`bsStorage.setSubtab('bs_${scope}_subtabs', 'trees', 'atlas')`);
      await js(`history.replaceState(null, '', '${altUrl ? '?tab=trees&sub=breach' : '#trees/breach'}')`);
      await send('Page.reload', { ignoreCache: true });
      await wait(230);
      await ready('breach');
      await checkIslands(labels);
      assert.equal(await js('wrongFrames'), 0);
      assert.equal(await js('new Set(treePaint.tones).size'), 4);
      assert.equal(await js("document.querySelector('.tree-tools select').options.length"), 5);
      // Verify 0 clipped branch pills and 0 clipped nodes inside the canvas viewport at fit.
      const breachFit = await js(`(() => {
        const c = document.querySelector('.tree-map canvas');
        const cw = c.clientWidth, ch = c.clientHeight;
        const dock = Math.max(...[...c.parentElement.querySelectorAll('.tree-key,.tree-zoom')].map(el => el.offsetHeight)) + 12;
        const clippedBoxes = treePaint.boxes.filter(b => b.x < -1 || b.y < -1 || b.right > cw + 1 || b.bottom > ch - dock + 4);
        const clippedNodes = treePaint.nodePoints.filter(p => p.x - p.r < -1 || p.y - p.r < -1 || p.x + p.r > cw + 1 || p.y + p.r > ch - dock + 4);
        return { cw, ch, dock, boxCount: treePaint.boxes.length, nodeCount: treePaint.nodePoints.length, clippedBoxes, clippedNodes };
      })()`);
      assert(breachFit.boxCount === 4 && breachFit.clippedBoxes.length === 0 && breachFit.clippedNodes.length === 0,
        'Breach fit clipping detected: ' + JSON.stringify(breachFit));
      if (process.env.BS_TREE_SCREENSHOTS && !guest)
        await capture(`breach-${lang}-${width}`);
      // Regression check: real hover + real mouse click on a Breach node on <canvas> opens inspector (no search box).
      const targetPt = await js(`(() => {
        const c = document.querySelector('.tree-map canvas');
        const r = c.getBoundingClientRect();
        // Pick a clear node away from the bottom dock/controls (upper Equipment/Uniques canopy).
        const pts = treePaint.nodePoints.filter(p => p.y > 40 && p.y < c.clientHeight - 110 && p.x > 40 && p.x < c.clientWidth - 40);
        // Sort largest radius first? No, pick an editable node (not womb/start) by avoiding the 4 biggest purple wombs.
        const sorted = pts.slice().sort((a, b) => a.r - b.r);
        const pick = sorted[Math.floor(sorted.length / 2)];
        return pick ? { x: r.left + pick.x, y: r.top + pick.y } : null;
      })()`);
      assert(targetPt, 'Could not locate drawn Breach node point on canvas');
      await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: targetPt.x, y: targetPt.y, button: 'none' });
      await wait(80);
      await until("document.querySelector('.tree-tip') && !document.querySelector('.tree-tip').hidden", 'Breach hover tooltip');
      await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: targetPt.x, y: targetPt.y, button: 'left', clickCount: 1 });
      await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: targetPt.x, y: targetPt.y, button: 'left', clickCount: 1 });
      await until("document.querySelector('.tree-inspect .tree-meta') && document.querySelector('.tree-inspect h3')", 'Breach canvas click opens Node inspector');
      if (process.env.BS_TREE_SCREENSHOTS && !guest && lang === 'ru' && width === 1366)
        await capture('breach-selected-ru-1366');
      await select(breachNode);
      await until("document.querySelector('.tree-diff')");
      assert.equal(await js("!!document.querySelector('.tree-editor')"), !guest);
      if (!guest) {
        const beforeVal = breachNode.vanillaStats[0].value;
        await setVal('.tree-stats input', String(beforeVal + 5));
        const edited = await save('.tree-actions .primary', 'node/save');
        assert.equal(edited.breach.nodeOverrides[breachNode.graphId].stats[0].value, beforeVal + 5);
        await save('.tree-actions button:last-child', 'node/reset');

        // Verify Breach server-clamp hint and over-cap warning on lucky socket rolls node (#14532).
        const clampedNode = breach.nodes.find(n => n.graphId === 14532);
        if (clampedNode) {
          await select(clampedNode);
          await until("document.querySelector('.tree-stats .tree-clamp-hint') !== null", 'Breach clamp hint renders');
          await setVal('.tree-stats input', '150');
          await until("document.querySelector('.tree-stats .tree-clamp-hint.is-warn') !== null", 'Breach clamp warning activates > 80');
          if (lang === 'en') assert(!/[а-яё]/i.test(await js("document.querySelector('.tree-stats .tree-clamp-hint').innerText")), 'Breach clamp warning EN 0 Cyrillic');
          await setVal('.tree-stats input', String(clampedNode.vanillaStats[0].value));
          await until("document.querySelector('.tree-stats .tree-clamp-hint.is-warn') === null", 'Breach clamp warning clears at vanilla');
        }
      }
      // Verify clicking the womb socket opens its read-only inspector card cleanly.
      assert(breachWomb, 'Missing breachWomb scaffold node');
      await click('.tree-breach summary');
      assert.equal(await js("document.querySelectorAll('.tree-breach input').length"), guest ? 0 : 10);
      if (lang === 'en') assert(!/[а-яё]/i.test(await js("document.querySelector('.tree-view').innerText")));
      if (!guest) {
        await setVal('.tree-breach [name=cap0]', '39');
        const adjusted = await save('.breach-save button', 'breach/save');
        assert.equal(adjusted.breach.branchPointCaps[0], 39);
        await until("document.querySelector('.tree-breach summary').innerText.includes('39')");
        await setVal('.tree-breach [name=cap0]', '16');
        await save('.breach-save button', 'breach/save');
      }
      console.log('[Chrome Breach]', scope, lang, width, 'Genesis Tree, 4 pills, 0 clipped, canvas click OK, 0 wrong frames');
      if (guest) {
        await click('[data-ptab="patchnotes"]');
        await until(`document.querySelector('#pn-trees')?.innerText.includes('#${node.graphId}')`, 'tree patch notes');
      }
      console.log('[Chrome trees]', scope, lang, width, expected.length, 'islands, 0 overlaps, 0 wrong frames, OK');
    }
    await send('Page.navigate', { url: 'http://localhost:7075/?tab=trees&sub=character' });
    await until("location.port === '7075' && document.querySelector('.tree-reset')");
    await ready('character');
    await until("document.querySelector('.tree-build option[value*=PlayedHero]')");
    await setVal('.tree-build select', await js("document.querySelector('.tree-build option[value*=PlayedHero]').value"), 'change');
    await until("document.querySelector('.tree-build button:not([hidden])')?.textContent.includes('1 / 3')");
    await click('.tree-reset');
    await until(`document.querySelector('#bsConfirmDialog')?.open`);
    const config = await save('#bsConfirmOk', 'reset');
    assert.equal(Object.keys(config.characterNodes).length, 0);
    await until("document.querySelector('.tree-build button:not([hidden])')?.textContent.includes('0 / 3')");
    await checkFilteredBuild();
    await send('Page.navigate', { url: 'http://localhost:7076/?tab=trees&sub=character' });
    await until("location.port === '7076' && document.querySelector('.tree-build option[value*=PlayedHero]')");
    await ready('character');
    await setVal('.tree-build select', await js("document.querySelector('.tree-build option[value*=PlayedHero]').value"), 'change');
    await until("document.querySelector('.tree-build button:not([hidden])')?.textContent.includes('0 / 3')");
    await checkFilteredBuild();
  }
  await send('Page.removeScriptToEvaluateOnNewDocument', preload);
  await send('Page.navigate', { url: 'http://localhost:7075/?tab=trees&sub=character' });
  await until("location.port === '7075' && document.querySelector('.tree-reset')");
  await ready('character');
};

async function checkLegendLayouts(js, scope, lang, width, tree) {
  const guest = scope === 'portal';
  const expectedLabels = { character: 8, atlas: 7, breach: 6 }[tree];
  const modes = guest ? ['eclipse', 'atlas', 'chronicle'] : ['full', 'compact'];
  const results = await js(`(async () => {
    const root = document.documentElement;
    const mode = () => root.dataset.${guest ? 'layout' : 'rail'};
    const original = mode(), theme = bsTheme.getTheme();
    const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
    function select(next) {
      if (mode() === next) return;
      if (${guest}) {
        const picker = document.querySelector('#pLayout');
        picker.value = next;
        picker.dispatchEvent(new Event('change', { bubbles: true }));
      } else document.querySelector('#adNavToggle').click();
    }
    const samples = [];
    try {
      await document.fonts.ready;
      for (const layout of ${JSON.stringify(modes)}) {
        select(layout);
        for (const { id } of bsTheme.list()) {
          bsTheme.setTheme(id, false);
          await frame();
          const key = document.querySelector('.tree-key');
          const rect = key.getBoundingClientRect();
          const zoom = document.querySelector('.tree-zoom').getBoundingClientRect();
          const map = key.parentElement.getBoundingClientRect();
          const labels = [...key.querySelectorAll('span:not([hidden])')];
          samples.push({ mode: mode(), theme: root.dataset.theme, tree: document.querySelector('[data-tree].active')?.dataset.tree,
            width: map.width, gap: rect.left - zoom.right,
            rows: labels.map(label => label.offsetTop),
            fits: zoom.left >= map.left && rect.right <= map.right && zoom.width > 0 &&
              labels.every(label => label.offsetWidth > 0 && label.getBoundingClientRect().right <= rect.right),
            text: key.innerText });
        }
      }
      return samples;
    } finally {
      select(original);
      bsTheme.setTheme(theme, false);
      await frame();
    }
  })()`);
  for (const mode of modes)
    assert.equal(new Set(results.filter(r => r.mode === mode).map(r => r.theme)).size, 8, mode);
  for (const r of results) {
    assert(r.tree === tree && r.fits && r.gap > 0 && r.rows.length === expectedLabels && new Set(r.rows).size === 1, JSON.stringify(r));
    if (lang === 'en') assert(!/[а-яё]/i.test(r.text), r.text);
  }
  console.log('[Chrome legend]', scope, lang, width, tree, results.length, 'layouts, min gap', Math.min(...results.map(r => r.gap)));
}
