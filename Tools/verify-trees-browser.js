'use strict';

// Run inside StudioChecks' isolated HTTP fixture, with the normal QoL CDP error guards.
module.exports = async function verifyTrees({ send, js, click, mouseClick, setVal, wait, until, hits, treeCalls, basePort }) {
  const assert = require('node:assert/strict');
  const graph = await (await fetch('http://localhost:' + basePort + '/api/trees/graph?tree=character')).json();
  const visible = graph.nodes.filter(n => !n.isJustIcon && !n.isProxy);
  const node = visible.find(n => n.kind === 'normal' && n.vanillaStats.length);
  const mastery = graph.nodes.find(n => n.kind === 'mastery' && graph.masteryEffects.some(e => e.groupIds.includes(n.masteryGroup)));
  assert(mastery, JSON.stringify(graph.nodes.find(n => n.kind === 'mastery')));
  const atlas = await (await fetch('http://localhost:' + basePort + '/api/trees/graph?tree=atlas')).json();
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
      const post = calls.find(c => c.path === '/api/trees/' + path);
      if (post && calls.at(-1).path === '/api/trees/config') {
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
    const observer = new MutationObserver(() => {
      if (frame) return;
      frame = requestAnimationFrame(() => {
        frame = 0;
        if (!document.documentElement?.classList.contains('bs-booting') &&
            (document.querySelector('#groupGems')?.offsetHeight || document.querySelector('[data-ptab="patchnotes"].active')?.offsetHeight))
          wrongFrames++;
        if (document.querySelector('.tree-inspect h3')) observer.disconnect();
      });
    });
    observer.observe(document, { subtree:true, childList:true, attributes:true });` });
  for (const lang of ['ru', 'en']) for (const width of [1366, 1920]) for (const density of ['normal', 'compact']) {
    const height = width === 1366 ? 768 : 1080;
    await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
    for (const guest of [false, true]) {
      const scope = guest ? 'portal' : 'admin';
      const url = 'http://localhost:' + (7075 + Number(guest)) + '/';
      const setup = await send('Page.addScriptToEvaluateOnNewDocument', { source: `
        localStorage.setItem('bs_lang', '${lang}');
        localStorage.setItem('bs_density', '${density}');
        localStorage.setItem('bs_${scope}_tab', '${guest ? 'patchnotes' : 'gems'}');
        localStorage.setItem('bs_${scope}_subtabs', '{"trees":"character"}');` });
      const graphCount = () => hits('/api/trees/graph');
      const count = graphCount();
      await send('Page.navigate', { url: url + (density === 'compact' ? '#trees/atlas' : '?tab=trees&sub=atlas') });
      await wait(150);
      await ready('atlas');
      await send('Page.removeScriptToEvaluateOnNewDocument', setup);
      if (guest) await js(`document.body.dataset.density='${density}'`);
      assert.equal(graphCount(), count + 1);
      assert(await js("document.querySelector('.tree-tools select').options.length > 1"));
      await setVal('.tree-tools select', '0', 'change');
      await select(atlasNode);
      if (!guest) {
        await setVal('.tree-stats input', '27');
        const saved = await save('.tree-actions .primary', 'node/save');
        assert.equal(saved.atlasNodes[atlasNode.graphId].stats[0].value, 27);
        await save('.tree-actions button:last-child', 'node/reset');
      }
      assert.equal(await js('wrongFrames'), 0);
      await click(guest ? '[data-ptab="trees"]' : '#tabBtnTrees');
      await ready('atlas');
      await click('[data-tree="character"]');
      await ready('character');
      await click('[data-tree="atlas"]');
      await ready('atlas');
      await click('[data-tree="character"]');
      await ready('character');
      assert(await js("document.querySelectorAll('.tree-tools optgroup').length >= 2"));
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
      } else {
        const primary = '.tree-actions .primary', reset = '.tree-actions button:last-child';
        await setVal('.tree-add input[type=number]', '42');
        await setVal('.tree-add input[type=search]', 'base_maximum_life');
        await until(`document.querySelector('.tree-options button')?.textContent.includes('base_maximum_life')`);
        await click('.tree-options button');
        let cfg = await save(primary, 'node/save');
        assert.equal(cfg.characterNodes[node.graphId].stats.at(-1).value, 42);
        await until(`document.querySelector('#tabBtnTrees .tab-mod-badge')?.innerText === '1'`);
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
        await until("document.querySelector('[data-chg-tab=trees]')");
        await click('[data-chg-tab=trees]');
        await ready('character');
        await until("document.querySelector('.tree-diff')?.innerText.includes('42')");
      }
      assert.equal(graphCount(), count + 2, 'Cached trees across switches and writes');
      await click(guest ? '#pLangBtn' : '#langBtn');
      await ready('character');
      assert.equal(graphCount(), count + 2);
      await js(`history.replaceState(null, '', '/'); bsStorage.setLang('${lang}');`);
      await send('Page.reload', { ignoreCache: true });
      await wait(220);
      await ready('character');
      assert.equal(await js('wrongFrames'), 0);
      assert.equal(await js("bsStorage.getSubtab('bs_" + scope + "_subtabs','trees')"), 'character');
      if (guest) {
        await click('[data-ptab="patchnotes"]');
        await until(`document.querySelector('#pn-trees')?.innerText.includes('#${node.graphId}')`, 'tree patch notes');
      }
      console.log('[Chrome trees]', scope, lang, width, density, 'OK');
    }
    await send('Page.navigate', { url: 'http://localhost:7075/?tab=trees&sub=character' });
    await ready('character');
    await click('.tree-reset');
    await until(`document.querySelector('#bsConfirmDialog')?.open`);
    const config = await save('#bsConfirmOk', 'reset');
    assert.equal(Object.keys(config.characterNodes).length, 0);
  }
  await send('Page.removeScriptToEvaluateOnNewDocument', preload);
  await js("bsStorage.set('bs_density', 'normal')");
};
