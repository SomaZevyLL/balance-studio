async function main() {
  const fs = require('node:fs');
  const path = require('node:path');
  const assert = require('node:assert/strict');
  const wait = ms => new Promise(r => setTimeout(r, ms));
  const live = process.argv.includes('--live');
  const profile = live ? fs.mkdtempSync(path.join(require('node:os').tmpdir(), 'bs-recap-chrome-')) : path.resolve('chrome-recap');
  const hostname = live ? 'localhost' : '127.0.0.2';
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

  try {
    const portFile = path.join(profile, 'DevToolsActivePort');
    for (let i = 0; i < 120 && !fs.existsSync(portFile); i++) await wait(100);
    if (!fs.existsSync(portFile)) throw Error('Chrome DevToolsActivePort did not appear');
    const cdpPort = fs.readFileSync(portFile, 'utf8').split('\n')[0].trim();
    const targets = await (await fetch('http://127.0.0.1:' + cdpPort + '/json/list')).json();
    const ws = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl);
    await new Promise(resolve => { ws.onopen = resolve; });

    const pending = new Map();
    let seq = 0;
    ws.onmessage = event => {
      const { id, method, params, result, error } = JSON.parse(event.data);
      if (id) {
        const call = pending.get(id);
        pending.delete(id);
        return error ? call.reject(Error(error.message)) : call.resolve(result);
      }
      if (method === 'Runtime.exceptionThrown') errors.push(params.exceptionDetails.exception?.description || params.exceptionDetails.text);
      if (method === 'Runtime.consoleAPICalled' && params.type === 'error') errors.push(params.args[0]?.value || 'console.error');
      if (method === 'Network.responseReceived' && params.response.status >= 400) errors.push(params.response.status + ' ' + params.response.url);
      if (method === 'Network.requestWillBeSent' && /^https?:/.test(params.request.url)
          && new URL(params.request.url).hostname !== hostname) errors.push(params.request.url);
    };
    send = (method, params = {}) => new Promise((resolve, reject) => {
      pending.set(++seq, { resolve, reject });
      ws.send(JSON.stringify({ method, params, id: seq }));
    });
    const evaluate = async expression => {
      const response = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
      if (response.exceptionDetails) throw Error(response.exceptionDetails.exception?.description || response.exceptionDetails.text);
      return response.result.value;
    };
    for (const domain of ['Runtime', 'Page', 'Network']) await send(domain + '.enable');
    for (const lang of ['ru', 'en']) {
      const preload = await send('Page.addScriptToEvaluateOnNewDocument', {
        source: "if (window === top && location.hostname === '" + hostname + "') localStorage.setItem('bs_lang', '" + lang + "');"
      });
      for (const [width, height] of [[1366, 768], [1920, 1080]]) {
        await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
        for (const guest of [false, true]) {
          const url = 'http://' + hostname + ':' + (guest ? '7076/#deaths' : '7075/#players/deaths');
          await send('Page.navigate', { url });
          for (let i = 0; i < 150; i++) {
            if (await evaluate("!!document.querySelector('.dr-card .dr-killer')")) break;
            await wait(100);
          }
          await wait(300);
          const guard = await evaluate("(" + inspectGuard.toString() + ")(" + JSON.stringify(lang) + ")");
          console.log('P2A.1 Chrome', url, width, height, lang, JSON.stringify(guard));
          if (process.argv.includes('--preview') && width === 1366 && guest && lang === 'ru') {
            const clip = await evaluate("(() => { const e = document.querySelector('.dr-fatal').closest('.dr-detail'); const b = e.getBoundingClientRect(); return {x:b.left+scrollX, y:b.top+scrollY, width:b.width, height:Math.min(940,b.height), scale:0.84}; })()");
            const shot = await send('Page.captureScreenshot', { format: 'jpeg', quality: 88, captureBeyondViewport: true, clip });
            console.log('RECAP_PREVIEW ' + shot.data);
          }
          assert.equal(guard.count, 10);
          assert.equal(guard.early, 54);
          assert.equal(guard.all, 64);
          assert.equal(guard.empty, 0);
          assert.equal(guard.fatal, '83');
          assert.ok(guard.visible && guard.rarity && guard.shrine && guard.stone && guard.skill && guard.time && guard.collapsed);
          assert.ok(guard.dotCount > 0 && guard.blocks > 0 && guard.noScroll && guard.total);
          if (live) assert.ok(guard.dotCount === 21 && guard.blocks === 14 && guard.total === 6280 && guard.window === 4873);
          if (!live) {
            const cage = await evaluate("(" + inspectCage.toString() + ")(" + JSON.stringify(lang) + ")");
            console.log('P2A.2 Cage', JSON.stringify(cage));
            assert.ok(cage.summary && cage.expanded && cage.folded && cage.mod && cage.estimate && cage.localized && cage.caps);
          }
          const result = await evaluate("(" + inspect.toString() + ")()");
          console.log('P2A Chrome', url, width, height, lang, JSON.stringify(result));
          assert.deepEqual(errors, []);
          assert.equal(result.groups, 6);
          assert.equal(result.colors, 6);
          assert.equal(result.debuffs, 'Searing Rune|Cauterised Flesh');
          assert.ok(result.overcap && result.under && result.zero && result.pre && result.levels === !guest);
          assert.ok(result.skills.includes(lang === 'ru' ? 'Рывок Экзарха' : 'Exarch Dash Slash'));
          assert.ok(result.skills.includes(lang === 'ru' ? 'Рассекающий удар Экзарха' : 'Exarch Cleave Slash'));
          if (lang === 'en') assert.equal(result.cyrillic, false);
          assert.deepEqual(result.overflow, []);
          if (!live) {
          const pageIds = () => evaluate("Array.from(document.querySelectorAll('.dr-card-head'),e=>e.dataset.drToggle||e.dataset.drpToggle)");
          const first = await pageIds();
          assert.equal(first.length, 12);
          const navigate = async (button, size) => {
            await evaluate("document.querySelector('.dr-pager button:" + button + "-child').click();" +
              "document.dispatchEvent(new Event('visibilitychange'))");
            for (let n = 0; n < 80 && (await pageIds()).length !== size; n++) await wait(75);
            assert.equal((await pageIds()).length, size);
          };
          await navigate('last', guest ? 4 : 5);
          const second = await pageIds();
          assert(second.every(id => id && !first.includes(id)));
          assert(await evaluate("document.querySelector('.dr-pager button:last-child').disabled"));
          await navigate('first', 12);
          assert.deepEqual(await pageIds(), first);
          assert(await evaluate("document.querySelector('.dr-pager button:first-child').disabled"));
        }
        if (!live && width === 1366) {
            const previous = await evaluate('performance.timeOrigin');
            await send('Page.reload', { ignoreCache: true });
            for (let i = 0; i < 150; i++) {
              if (await evaluate("performance.timeOrigin !== " + previous + " && !!document.querySelector('.dr-card .dr-killer')")) break;
              await wait(100);
            }
            assert.notEqual(await evaluate('performance.timeOrigin'), previous);
            const afterReload = await evaluate("(" + inspectCage.toString() + ")(" + JSON.stringify(lang) + ")");
            assert.ok(afterReload.summary && afterReload.mod && afterReload.localized && afterReload.estimate);
          }
        }
      }
      await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: preload.identifier });
    }
    assert.deepEqual(errors, []);
    console.log('[OK] P2A Chrome 8/8, console errors 0, HTTP errors 0, overflow 0');

  } finally {
    if (send) await send('Browser.close').catch(() => {});
    if (chrome.exitCode == null) chrome.kill();
    if (chrome.exitCode == null) await Promise.race([new Promise(resolve => chrome.once('exit', resolve)), wait(1500)]);
    if (live && path.dirname(profile) === path.resolve(require('node:os').tmpdir()) && path.basename(profile).startsWith('bs-recap-chrome-'))
      fs.rmSync(profile, { recursive: true, maxRetries: 8, retryDelay: 250 });
  }
}

function inspectGuard(lang) {
  const card = [...document.querySelectorAll('.dr-card')].find(c => c.querySelector('.dr-killer')?.textContent.includes('Temple Guard'));
  if (!card) return { path: location.hash, reason: 'missing guard' };
  const head = card.querySelector('.dr-card-head');
  if (!card.classList.contains('is-open')) {
    head.scrollIntoView({ block: 'center', behavior: 'instant' });
    head.querySelector('button').click();
  }
  // The private Pro breakdown also contains a table. Only the timeline is paged.
  const timeline = card.querySelector('.dr-timeline');
  const rows = () => [...timeline.querySelectorAll('.dr-tl-table tbody tr')];
  const count = rows().length;
  const fatal = timeline.querySelector('.dr-fatal');
  const bounds = fatal.getBoundingClientRect();
  const wrap = timeline.querySelector('.dr-tl-wrap');
  const visible = bounds.top >= 0 && bounds.bottom <= innerHeight + 1 && fatal === rows().at(-1);
  const noScroll = wrap.scrollTop === 0 && wrap.scrollHeight <= wrap.clientHeight + 1;
  const killer = head.querySelector('.dr-killer');
  const stone = card.querySelector('.dr-group-defence [title*="sand_armour"]');
  const stoneNotInGolem = !card.querySelector('.dr-group-golem [title*="sand_armour"]');
  const button = card.querySelector('.dr-earlier');
  const early = Number(button?.textContent.match(/\d+/)?.[0]);
  const number = el => Number(el?.textContent.replace(/\D/g, ''));
  const total = number(card.querySelector('.dr-detail-block:has(.dr-bar) .dr-block-title'));
  const windowAmount = number(head.querySelector('.dr-mono'));
  button?.click();
  const all = rows();
  const dots = all.filter(r => r.querySelector('.dr-dot-amount'));
  const blocks = all.filter(r => r.querySelector('.dr-kind-block'));
  const time = all.every(r => (lang === 'ru' ? /^-?\d+\.\d{2} с$/ : /^-?\d+\.\d{2}s$/).test(r.cells[0].textContent));
  button?.click();
  return {
    count, early, all: all.length, visible, bottom: bounds.bottom, noScroll, collapsed: rows().length === 10,
    fatal: fatal.querySelector('.dr-loss')?.textContent, time, total, window: windowAmount,
    empty: all.filter(r => !r.querySelector('.dr-dot-amount') && [...r.cells].some(c => c.textContent.trim() === '—')).length,
    blocks: blocks.filter(r => r.cells[4].textContent === '0' && r.cells[5].textContent === '0').length,
    dotCount: dots.filter(r => r.cells.length === 7 && r.cells[3].textContent === '—' && /^\d+$/.test(r.cells[4].textContent) && r.cells[5].textContent === '—' && r.querySelector('.dr-pre')).length,
    rarity: !!killer.querySelector('.dr-rar-normal') && !head.querySelector('.dr-card-top .dr-rar-normal'),
    skill: killer.textContent.toLowerCase().includes(lang === 'ru' ? 'обычная атака' : 'default attack'),
    stone: !!stone && stoneNotInGolem && stone.textContent.includes('Stone'),
    shrine: !!card.querySelector('.dr-group-aura [title="shrine_smoke"]')
  };
}

function inspectCage(lang) {
  const card = [...document.querySelectorAll('.dr-card')].find(c => c.querySelector('.dr-card-meta')?.textContent.includes('Cage ('));
  if (!card) return {};
  if (!card.classList.contains('is-open')) card.querySelector('button').click();
  card.querySelectorAll('details.dr-fold:not([open]) > summary').forEach(summary => summary.click());
  const rows = () => [...card.querySelectorAll('.dr-timeline .dr-tl-table tbody tr')];
  const toggle = () => card.querySelector('.dr-run-toggle')?.click();
  const first = rows()[0];
  const summary = rows().length === 2 && first.cells[0].textContent.includes('…') && first.cells[1].textContent.includes('×247')
    && first.cells[3].textContent === '—' && first.cells[4].textContent === '923' && first.cells[5].textContent === '—';
  toggle();
  const expanded = rows().length === 19 && rows()[1].cells[4].textContent === '57' && rows().at(-2).cells[4].textContent === '18';
  toggle();
  const estimate = card.querySelector('.dr-fatal .dr-loss')?.textContent.replace(/[^≈0-9]/g, '') === '≈3537';
  return { summary, expanded, folded: rows().length === 2, estimate,
    localized: card.innerText.includes(lang === 'ru' ? 'Неотслеженный летальный урон' : 'Untracked lethal damage')
      && (lang === 'ru' || !/[А-Яа-яЁё]/.test(card.innerText)),
    mod: card.querySelectorAll('.dr-map .dr-pill').length === 15
      && card.querySelector('.dr-map')?.innerText.includes('-14%')
      && !/Projecitles|Hidden Monster/i.test(card.querySelector('.dr-map')?.innerText || ''),
    caps: card.innerText.includes(lang === 'ru' ? 'Максимум ниже 75%' : 'Maximum below 75%') };
}

function inspect() {
  const cards = [...document.querySelectorAll('.dr-card')];
  const show = card => {
    if (!card.classList.contains('is-open')) card.querySelector('button')?.click();
    return card;
  };
  const card = cards.slice(0, 50).find(c => show(c).textContent.includes('Searing Rune'));
  if (!card) return { path: location.hash, cards: cards.length };
  if (!card.classList.contains('is-open')) card.querySelector('button').click();
  card.querySelectorAll('details.dr-fold:not([open]) > summary').forEach(summary => summary.click());
  card.scrollIntoView();
  const all = selector => [...card.querySelectorAll(selector)];
  const labels = selector => all(selector).map(el => el.textContent).join('|');
  const over = labels('.dr-stat');
  const overflow = [document.documentElement, card, ...document.querySelectorAll('.dr-detail, .dr-group, .dr-tl-wrap, .dr-stat, .dr-tl-table td, .dr-tl-table th, .dr-pills')]
    .filter(el => el.scrollWidth > el.clientWidth + 1).map(el => el.className || el.tagName);
  return {
    groups: all('.dr-group').length,
    colors: new Set(all('.dr-group').map(el => getComputedStyle(el).color)).size,
    debuffs: labels('.dr-group-debuff .dr-pill'),
    overcap: over.includes('70% / 70%+93%') && over.includes('75% / 75%+150%'),
    under: !!document.querySelector('.dr-stat.is-low'),
    zero: [...document.querySelectorAll('.dr-tl-table tr')].some(row => row.querySelector('.dr-kind-block') &&
      row.cells[4].textContent === '0' && row.querySelector('.dr-loss')?.textContent === '0'),
    pre: !!card.querySelector('.dr-pre'),
    levels: document.querySelector('#drPortalDetail')?.options.length === 3,
    skills: labels('.dr-event-source small'),
    cyrillic: /[А-Яа-яЁё]/.test(card.innerText),
    overflow,
    wide: overflow.length ? [...document.querySelectorAll('body *')].filter(el => el.getBoundingClientRect().right > document.documentElement.clientWidth + 1)
      .slice(0, 12).map(el => [el.tagName, el.id, String(el.className), Math.round(el.getBoundingClientRect().right)]) : undefined
  };
}

main().then(() => process.exit(0)).catch(e => { console.error(e); process.exit(1); });
