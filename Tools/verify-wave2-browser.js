async function main() {
  const fs = require('node:fs');
  const path = require('node:path');
  const assert = require('node:assert/strict');
  const wait = ms => new Promise(r => setTimeout(r, ms));

  const adminPort = Number(process.argv[2]);
  const portalPort = Number(process.argv[3]);
  const shotsDir = (process.env.BS_WAVE2_SHOTS_DIR || '').trim();
  if (!adminPort || !portalPort) throw new Error('Usage: node verify-wave2-browser.js <adminPort> <portalPort>');
  if (shotsDir) fs.mkdirSync(shotsDir, { recursive: true });

  const profile = path.resolve('chrome-wave2-' + process.pid);
  const chromePath = path.join(process.env.ProgramFiles, 'Google', 'Chrome', 'Application', 'chrome.exe');
  const chrome = require('node:child_process').spawn(
    chromePath,
    [
      '--headless=new', '--no-first-run', '--no-default-browser-check',
      '--disable-background-networking', '--disable-sync', '--disable-extensions',
      '--disable-gpu', '--remote-debugging-port=0', '--user-data-dir=' + profile, 'about:blank'
    ],
    { windowsHide: true, stdio: 'ignore' }
  );

  let send;
  const errors = [];
  const externalRequests = [];
  try {
    const portFile = path.join(profile, 'DevToolsActivePort');
    for (let i = 0; i < 120 && !fs.existsSync(portFile); i++) await wait(100);
    if (!fs.existsSync(portFile)) throw new Error('Chrome DevToolsActivePort did not appear');
    const cdpPort = fs.readFileSync(portFile, 'utf8').split('\n')[0].trim();
    const targets = await (await fetch('http://127.0.0.1:' + cdpPort + '/json/list')).json();
    const ws = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl);
    await new Promise(resolve => { ws.onopen = resolve; });

    const pending = new Map();
    let seq = 0;
    ws.onmessage = ev => {
      const msg = JSON.parse(ev.data);
      if (msg.id && pending.has(msg.id)) {
        const { resolve, reject } = pending.get(msg.id);
        pending.delete(msg.id);
        if (msg.error) reject(new Error(msg.error.message || JSON.stringify(msg.error)));
        else resolve(msg.result);
      } else if (msg.method === 'Runtime.exceptionThrown') {
        const d = msg.params.exceptionDetails;
        errors.push('JS exception: ' + (d.exception?.description || d.text || 'unknown'));
      } else if (msg.method === 'Log.entryAdded' && msg.params.entry?.level === 'error') {
        errors.push('Console error: ' + msg.params.entry.text);
      } else if (msg.method === 'Network.responseReceived') {
        const resp = msg.params.response;
        const url = resp.url || '';
        if (/^https?:\/\//i.test(url) && !/^http:\/\/(127\.0\.0\.1|localhost)(:|\/)/i.test(url)) {
          externalRequests.push(url);
        }
        if (resp.status >= 400 && !url.includes('/favicon.ico')) {
          errors.push(`HTTP ${resp.status} ${url}`);
        }
      }
    };

    send = (method, params = {}) => new Promise((resolve, reject) => {
      const id = ++seq;
      pending.set(id, { resolve, reject });
      ws.send(JSON.stringify({ id, method, params }));
    });

    await send('Page.enable');
    await send('Runtime.enable');
    await send('Network.enable');
    await send('Log.enable');

    const evalJs = async expr => {
      const r = await send('Runtime.evaluate', { expression: expr, awaitPromise: true, returnByValue: true });
      if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text);
      return r.result.value;
    };

    const waitFor = async (expr, label, timeoutMs = 15000) => {
      const deadline = Date.now() + timeoutMs;
      while (Date.now() < deadline) {
        const val = await evalJs(expr);
        if (val) return val;
        await wait(80);
      }
      throw new Error('Timeout waiting for: ' + label);
    };

    const setViewport = async (width, height) => {
      await send('Emulation.setDeviceMetricsOverride', {
        width, height, deviceScaleFactor: 1, mobile: false
      });
    };

    const saveShot = async (name) => {
      if (!shotsDir) return;
      const res = await send('Page.captureScreenshot', { format: 'png' });
      fs.writeFileSync(path.join(shotsDir, name), Buffer.from(res.data, 'base64'));
    };

    const matrix = [
      { lang: 'ru', width: 1366, height: 768 },
      { lang: 'en', width: 1366, height: 768 },
      { lang: 'ru', width: 1920, height: 1080 },
      { lang: 'en', width: 1920, height: 1080 },
    ];

    // 1. Gem Editor verification (Admin 7075 mode): CWDT parameters, quality, readable stats, Numb autocomplete
    let navSeq = 0;
    for (const { lang, width, height } of matrix) {
      await setViewport(width, height);
      await send('Page.navigate', { url: `http://127.0.0.1:${adminPort}/?r=${++navSeq}#gems` });
      await waitFor(`document.readyState === 'complete' && typeof selectGem === 'function' && document.getElementById('langBtn')`, 'admin boot');
      await evalJs(`(() => {
        if (document.documentElement.lang !== ${JSON.stringify(lang)}) {
          document.getElementById('langBtn').click();
        }
        if (typeof switchTab === 'function') switchTab('gems');
      })()`);
      await waitFor(`document.documentElement.lang === ${JSON.stringify(lang)} && document.querySelectorAll('#gemList .gem-item').length > 50`, 'gem list loaded');

      // Filter and select Cast when Damage Taken Support
      await evalJs(`(() => {
        const s = document.getElementById('gemSearch');
        s.value = 'Cast when Damage Taken';
        s.dispatchEvent(new Event('input', { bubbles: true }));
      })()`);
      await waitFor(`Boolean(document.querySelector('.gem-item[data-id="SupportCastWhenDamageTaken"]'))`, 'CWDT row in list');
      await evalJs(`document.querySelector('.gem-item[data-id="SupportCastWhenDamageTaken"]').click()`);
      await waitFor(`!document.getElementById('gemEditor').classList.contains('hidden') && document.getElementById('edName').textContent.includes('Cast when Damage Taken')`, 'CWDT editor opened');
      await wait(250);

      // Type 'Numb' in customStatKey and verify autocomplete dropdown
      await evalJs(`(() => {
        const inp = document.getElementById('customStatKey');
        inp.focus();
        inp.value = 'Numb';
        inp.dispatchEvent(new Event('input', { bubbles: true }));
      })()`);
      await waitFor(`(() => {
        const box = document.getElementById('gemStatSuggest');
        return box && !box.classList.contains('hidden') && box.querySelectorAll('.gem-ac-item').length >= 3;
      })()`, 'Numb autocomplete suggestions');

      const gemCheck = await evalJs(`(() => {
        const ed = document.getElementById('gemEditor');
        const box = document.getElementById('gemStatSuggest');
        const items = [...box.querySelectorAll('.gem-ac-item')];
        const hasProj = items.some(el => (el.textContent || '').includes('number_of_additional_projectiles'));
        const paramsText = document.getElementById('gemBaseSpecs')?.innerText || '';
        const qualLabel = document.querySelector('#gemQualityList .gem-qual-lbl')?.innerText || '';
        const previewText = document.getElementById('previewGrid')?.innerText || '';
        const statsCount = document.querySelectorAll('#exactStatsBody tr').length;
        const fullText = ed.innerText || '';
        const cyrMatches = fullText.match(/[\\u0400-\\u04FF]+/g) || [];
        return {
          suggestCount: items.length,
          hasProj,
          hasCostMult: paramsText.includes('250%'),
          hasCooldown: paramsText.includes('250'),
          hasQuality: qualLabel.length > 5 && !qualLabel.includes('cast_when_damage_taken_trigger_threshold_+%'),
          previewHasReadable: previewText.length > 10,
          statsCount,
          cyrillicCount: cyrMatches.length,
          cyrillicSample: cyrMatches.slice(0, 6),
        };
      })()`);

      assert(gemCheck.suggestCount >= 3, `Expected >=3 autocomplete suggestions for Numb, got ${gemCheck.suggestCount}`);
      assert(gemCheck.hasProj, 'Autocomplete for Numb must include number_of_additional_projectiles');
      assert(gemCheck.hasCostMult && gemCheck.hasCooldown, `CWDT params strip must show cost multiplier & cooldown (${JSON.stringify(gemCheck)})`);
      assert(gemCheck.hasQuality, `CWDT quality block must show readable quality effect (${JSON.stringify(gemCheck)})`);
      assert(gemCheck.statsCount >= 4, `Expected >=4 exact stats rows for CWDT, got ${gemCheck.statsCount}`);
      if (lang === 'en') {
        assert.equal(gemCheck.cyrillicCount, 0, `EN Gem Editor must have 0 Cyrillic, found: ${gemCheck.cyrillicSample.join(', ')}`);
      }

      // Capture top of CWDT editor cleanly at scroll 0 (so sticky header stays aligned),
      // then scroll to Exact Stats with Numb autocomplete open and capture second shot
      await evalJs(`window.scrollTo(0, 0)`);
      await wait(120);
      await saveShot(`gems-cwdt-top-${lang}-${width}.png`);
      await evalJs(`(() => {
        const inp = document.getElementById('customStatKey');
        if (inp) {
          inp.scrollIntoView({ block: 'center' });
          inp.focus();
          inp.value = 'Numb';
          inp.dispatchEvent(new Event('input', { bubbles: true }));
        }
      })()`);
      await wait(240);
      await saveShot(`gems-cwdt-autocomplete-${lang}-${width}.png`);
    }

    // 2. Patch Notes verification (Guest Portal 7076 read-only mode)
    for (const { lang, width, height } of matrix) {
      await setViewport(width, height);
      await send('Page.navigate', { url: `http://127.0.0.1:${portalPort}/?r=${++navSeq}#patchnotes` });
      await waitFor(`document.readyState === 'complete' && document.getElementById('pLangBtn') && document.querySelector('#pn-trees')`, 'portal patchnotes loaded');
      await evalJs(`(() => {
        if (document.documentElement.lang !== ${JSON.stringify(lang)}) {
          document.getElementById('pLangBtn').click();
        }
      })()`);
      await waitFor(`(() => {
        if (document.documentElement.lang !== ${JSON.stringify(lang)}) return false;
        const t = document.querySelector('#pn-trees .pn-sec-title')?.textContent || '';
        return ${JSON.stringify(lang)} === 'ru' ? t.includes('Деревья') : t.includes('Passive trees');
      })()`, 'portal patchnotes trees rendered in target lang');
      await wait(300);

      const pnCheck = await evalJs(`(() => {
        const root = document.querySelector('.pn');
        const trees = document.getElementById('pn-trees');
        const subgroups = [...trees.querySelectorAll('.pn-subgroup-head')].map(el => el.textContent.trim());
        const entries = [...trees.querySelectorAll('.pn-entry')];
        const badges = entries.map(el => el.querySelector('.pn-entity-badge')?.textContent?.trim() || '');
        const buffRows = trees.querySelectorAll('.pn-change.pn-buff').length;
        const toc = document.querySelector('.pn-toc');
        const tocSubs = toc ? [...toc.querySelectorAll('.pn-toc-sublink')].map(el => el.textContent.trim()) : [];
        const tocRect = toc ? toc.getBoundingClientRect() : null;

        // Check left alignment of diff block inside .pn-change
        const sampleChange = trees.querySelector('.pn-change');
        const sampleDiff = sampleChange?.querySelector('.pn-diff');
        let diffLeftGap = 0;
        if (sampleChange && sampleDiff) {
          diffLeftGap = Math.round(sampleDiff.getBoundingClientRect().left - sampleChange.getBoundingClientRect().left);
        }

        const rootText = root ? root.innerText : '';
        const cyrMatches = rootText.match(/[\\u0400-\\u04FF]+/g) || [];
        const hasRawSnake = /cast_on_damage_taken_damage_\\+%_final|maximum_energy_shield_\\+%|base_critical_strike_multiplier_\\+/.test(rootText);

        return {
          subgroupCount: subgroups.length,
          subgroups,
          entryCount: entries.length,
          hasAscBadge: badges.some(b => /Gladiator|Slayer|Champion|Juggernaut|Elementalist|Necromancer|Trickster|Assassin|Pathfinder|Deadeye|Guardian|Hierophant|Inquisitor|Chieftain|Berserker|Occultist|Saboteur|Raider|Warden/i.test(b)),
          buffRows,
          tocWidth: tocRect ? Math.round(tocRect.width) : 0,
          tocSubCount: tocSubs.length,
          diffLeftGap,
          hasRawSnake,
          cyrillicCount: cyrMatches.length,
          cyrillicSample: cyrMatches.slice(0, 6),
        };
      })()`);

      assert(pnCheck.subgroupCount >= 2, `Expected >=2 passive tree subgroups, got ${JSON.stringify(pnCheck.subgroups)}`);
      assert(pnCheck.hasAscBadge, `Expected Ascendancy badge in trees section, got ${JSON.stringify(pnCheck)}`);
      assert(pnCheck.buffRows >= 2, `Expected >=2 buff rows in trees section, got ${pnCheck.buffRows}`);
      assert(pnCheck.tocSubCount >= 2, `Expected >=2 TOC subgroup links, got ${pnCheck.tocSubCount}`);
      assert(pnCheck.diffLeftGap >= 0 && pnCheck.diffLeftGap <= 120, `Expected left-aligned diff block, gap=${pnCheck.diffLeftGap}`);
      assert(!pnCheck.hasRawSnake, 'Patch Notes must not expose raw snake_case keys for curated stats');
      if (lang === 'en') {
        assert.equal(pnCheck.cyrillicCount, 0, `EN Portal Patch Notes must have 0 Cyrillic, found: ${pnCheck.cyrillicSample.join(', ')}`);
      }

      // Scroll to Passive Trees section and capture screenshot
      await evalJs(`document.getElementById('pn-trees').scrollIntoView({ block: 'start' })`);
      await wait(150);
      await saveShot(`patchnotes-trees-${lang}-${width}.png`);

      // Test Buff filter toggle & restore
      await evalJs(`(() => {
        const btn = document.querySelector('.pn-kind-btn[data-kind-pick="buff"]');
        if (btn) btn.click();
      })()`);
      await wait(120);
      const filteredVisible = await evalJs(`document.querySelectorAll('#pn-trees .pn-change').length`);
      assert(filteredVisible >= 2, `Buff filter must keep buff rows visible, got ${filteredVisible}`);
      await evalJs(`(() => {
        const btn = document.querySelector('.pn-kind-btn[data-kind-pick=""]');
        if (btn) btn.click();
      })()`);
      await wait(100);
    }

    assert.equal(externalRequests.length, 0, 'Zero external requests allowed: ' + externalRequests.join(', '));
    assert.equal(errors.length, 0, 'Zero console/HTTP errors allowed: ' + errors.join(' | '));
    console.log(`[Chrome Wave2] ALL PASSED (1366x768 & 1920x1080, RU & EN): 0 console errors, 0 HTTP errors, 0 external requests, 0 EN Cyrillic${shotsDir ? ', shots -> ' + shotsDir : ''}`);
  } finally {
    try { chrome.kill(); } catch {}
    await wait(300);
    try { fs.rmSync(profile, { recursive: true, force: true }); } catch {}
  }
}

main().catch(err => {
  console.error('[Chrome Wave2 FAIL]', err && err.stack || err);
  process.exit(1);
});
