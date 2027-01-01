'use strict';

async function main() {
  const fs = require('node:fs');
  const path = require('node:path');
  const os = require('node:os');
  const assert = require('node:assert/strict');
  const wait = ms => new Promise(r => setTimeout(r, ms));
  const portAdmin = Number(process.argv[2] || 7075);
  const portPortal = Number(process.argv[3] || (portAdmin + 1));
  const hostname = '127.0.0.2';
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'bs-df-chrome-'));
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
      if (method === 'Runtime.exceptionThrown')
        errors.push('EXC: ' + (params.exceptionDetails.exception?.description || params.exceptionDetails.text));
      if (method === 'Runtime.consoleAPICalled' && params.type === 'error')
        errors.push('CONSOLE: ' + (params.args[0]?.value || 'console.error'));
      if (method === 'Network.responseReceived' && params.response.status >= 400
          && !params.response.url.includes('/api/portal/icon'))
        errors.push('HTTP ' + params.response.status + ' ' + params.response.url);
      if (method === 'Network.requestWillBeSent' && /^https?:/.test(params.request.url)
          && new URL(params.request.url).hostname !== hostname)
        errors.push('EXT: ' + params.request.url);
    };
    send = (method, params = {}) => new Promise((resolve, reject) => {
      pending.set(++seq, { resolve, reject });
      ws.send(JSON.stringify({ method, params, id: seq }));
    });
    const evaluate = async expression => {
      const response = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
      if (response.exceptionDetails)
        throw Error(response.exceptionDetails.exception?.description || response.exceptionDetails.text);
      return response.result.value;
    };

    for (const domain of ['Runtime', 'Page', 'Network']) await send(domain + '.enable');

    for (const lang of ['ru', 'en']) {
      const preload = await send('Page.addScriptToEvaluateOnNewDocument', {
        source: "if (window === top && location.hostname === '" + hostname + "') { localStorage.setItem('bs_lang', '" + lang + "'); localStorage.removeItem('bs_df_admin_mode'); localStorage.removeItem('bs_df_portal_mode'); localStorage.removeItem('bs_df_admin_league'); localStorage.removeItem('bs_df_portal_league'); }"
      });

      for (const [width, height] of [[1366, 768], [1920, 1080]]) {
        await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });

        for (const guest of [false, true]) {
          const url = 'http://' + hostname + ':' + (guest ? portPortal + '/#dropfeed' : portAdmin + '/#players/dropfeed');
          await send('Page.navigate', { url });
          for (let i = 0; i < 150; i++) {
            const ready = await evaluate("document.querySelectorAll('.df-entry').length >= 9");
            if (ready) break;
            await wait(100);
          }
          await evaluate("document.querySelector('.df-stats-toggle[aria-expanded=false]')?.click()");
          await wait(350);

          const res = await evaluate("(" + inspectDropFeed.toString() + ")(" + JSON.stringify(lang) + ", " + JSON.stringify(guest) + ")");
          console.log('P2B Chrome', url, width + 'x' + height, lang, JSON.stringify(res));
          if (process.env.BS_DF_SHOT_DIR && width === 1366 && lang === 'ru') {
            fs.mkdirSync(process.env.BS_DF_SHOT_DIR, { recursive: true });
            const shot = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: true });
            fs.writeFileSync(path.join(process.env.BS_DF_SHOT_DIR, (guest ? 'portal-7076' : 'admin-7075') + '-ru-1366.png'), Buffer.from(shot.data, 'base64'));
          }

          assert.equal(res.entryCount, 11, 'Expected 11 seeded entries on ' + url);
          assert.ok(res.mirrorDistinctFromDivine, 'Mirror must look visually distinct from Divine Orb');
          assert.ok(res.rareNameSafe, 'A renamed Rare cannot change tone, jackpot stats or the real Mirror count');
          for (const tone of ['mirror', 't0', 'uber', 'boss', 'foil', 'sixlink', 'card', 'idol', 'mtx', 'currency']) {
            assert.ok(res.tones.includes(tone), 'Missing visual tone ' + tone + ' on ' + url);
          }
          assert.equal(res.brokenImgs, 0, 'Broken <img> count must be 0');
          assert.ok(res.iconCount >= 11, 'All entries must have framed icon or SVG fallback');
          assert.ok(res.sixLinkSockets === 6 && res.sixLinkLinks === 5, '6-Link entry must show 6 sockets and 5 links');
          assert.ok(res.statsVisible && res.statChips >= 6 && res.rarestCount >= 4 && res.topPlayers >= 1, 'Stats panel complete');
          assert.ok(res.chipFilterWorked && res.sourceFilterWorked && res.searchFilterWorked && res.resetFilterWorked, 'Filters work');
          assert.ok(res.compactExpandWorked && res.detailedModeWorked, 'Compact expand & Detailed mode work');
          assert.ok(res.unidFoilMasked && !res.unidFoilLeakedName && !res.unidFoilLeakedArt && res.unidFoilHiddenNote,
            'Unidentified Foil unique strictly masked (no Headhunter name/art/stats leak)');
          if (!guest) {
            assert.ok(res.adminCards === 4 && res.adminAllowlists === 4 && res.adminChatExcl >= 8,
              'Admin 7075 has 4 BSUI cards, 4 allowlists (Unique/Currency/Card/Scarab), and chat exclusion pills');
          }
          if (lang === 'en') {
            assert.equal(res.cyrillic, false, 'EN must have 0 Cyrillic characters on ' + url + ': ' + res.cyrillicSample);
          }
          assert.deepEqual(res.overflow, [], 'Zero horizontal overflow at ' + width + 'x' + height);

          // Verify F5 reload stays on Drop Feed cleanly at 1366x768.
          if (width === 1366) {
            const prevOrigin = await evaluate('performance.timeOrigin');
            await send('Page.reload', { ignoreCache: true });
            for (let i = 0; i < 150; i++) {
              if (await evaluate("performance.timeOrigin !== " + prevOrigin + " && document.querySelectorAll('.df-entry').length >= 9")) break;
              await wait(100);
            }
            const afterCount = await evaluate("document.querySelectorAll('.df-entry').length");
            assert.equal(afterCount, 11, 'F5 reload restores Drop Feed on ' + url);
          }
        }
      }

      await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: preload.identifier });
    }

    assert.deepEqual(errors, [], 'Browser console/HTTP/external errors: ' + JSON.stringify(errors));
    console.log('[OK] P2B Chrome 8/8 matrix (1366x768 & 1920x1080, RU & EN, 7075 & 7076), 0 errors, 0 overflow.');
  } finally {
    if (send) await send('Browser.close').catch(() => {});
    if (chrome.exitCode == null) chrome.kill();
    if (chrome.exitCode == null) await Promise.race([new Promise(resolve => chrome.once('exit', resolve)), wait(1500)]);
    if (path.dirname(profile) === path.resolve(os.tmpdir()) && path.basename(profile).startsWith('bs-df-chrome-'))
      fs.rmSync(profile, { recursive: true, maxRetries: 8, retryDelay: 250 });
  }
}

async function inspectDropFeed(lang, guest) {
  const entries = [...document.querySelectorAll('.df-entry')];
  const tones = [...new Set(entries.map(e => e.dataset.dfTone))];

  const findByText = txt => entries.find(e => e.dataset.dfCat === 'currency' && e.querySelector('.df-item-name')?.textContent === txt);
  const mirrorEl = findByText('Mirror of Kalandra');
  const divineEl = findByText('Divine Orb');
  const mStyle = mirrorEl ? getComputedStyle(mirrorEl) : null;
  const dStyle = divineEl ? getComputedStyle(divineEl) : null;
  const mNameStyle = mirrorEl ? getComputedStyle(mirrorEl.querySelector('.df-item-name')) : null;
  const dNameStyle = divineEl ? getComputedStyle(divineEl.querySelector('.df-item-name')) : null;
  const mirrorDistinctFromDivine = Boolean(
    mStyle && dStyle
    && (mStyle.borderLeftColor !== dStyle.borderLeftColor
        || mStyle.boxShadow !== dStyle.boxShadow
        || mNameStyle.color !== dNameStyle.color)
  );

  // Icons check (no broken <img>)
  const imgs = [...document.querySelectorAll('.df-row-ico img')];
  const brokenImgs = imgs.filter(img => img.complete && img.naturalWidth === 0).length;
  const iconCount = document.querySelectorAll('.df-row-ico').length;

  // 6-Link socket diagram check
  const sixLinkEl = entries.find(e => e.dataset.dfCat === 'six_link');
  const mirrorPill = [...document.querySelectorAll('.df-hi-pill')].find(e => e.querySelector('.df-hi-name')?.textContent === 'Mirror of Kalandra');
  const rareNameSafe = sixLinkEl?.dataset.dfTone === 'sixlink'
    && sixLinkEl.querySelector('.df-item-name')?.textContent === 'Mirror of Kalandra'
    && mirrorPill && !mirrorPill.querySelector('.df-hi-cnt')
    && !document.body.textContent.includes('NeverPublish')
    && !dropFeedView.isTopJackpot({ rarity: 'Rare', itemName: 'Mageblood', category: 'six_link' });
  const sixLinkSockets = sixLinkEl ? sixLinkEl.querySelectorAll('.df-sock').length : 0;
  const sixLinkLinks = sixLinkEl ? sixLinkEl.querySelectorAll('.df-sock-link').length : 0;

  // Stats check
  const statsVisible = Boolean(document.querySelector('.df-stats-card') && !document.querySelector('.df-stats-body').hidden);
  const statChips = document.querySelectorAll('.df-stat-chip').length;
  const rarestCount = document.querySelectorAll('.df-hi-pill').length;
  const topPlayers = document.querySelectorAll('.df-hi-player').length;

  // Unidentified Foil Unique masking check (Leather Belt — must NEVER leak "Headhunter" or Headhunter art!)
  const foilEntry = entries.find(e => e.dataset.dfTone === 'foil');
  const foilName = foilEntry?.querySelector('.df-item-name')?.textContent || '';
  const foilImgSrc = foilEntry?.querySelector('.df-row-ico img')?.getAttribute('src') || '';
  const unidFoilMasked = foilName === 'Leather Belt';
  const feedScopeForLeak = guest ? document.body : document.querySelector('.df-feed-card');
  const unidFoilLeakedName = Boolean(feedScopeForLeak && feedScopeForLeak.innerText.includes('Headhunter'));
  const unidFoilLeakedArt = /Headhunter/i.test(foilImgSrc);

  // Compact row click expand check
  const prevDetails = document.querySelectorAll('.df-detail').length;
  foilEntry?.querySelector('.df-row')?.click();
  const expandedDetail = document.querySelector('[data-df-id="' + foilEntry?.dataset.dfId + '"] .df-detail');
  const compactExpandWorked = prevDetails === 0 && Boolean(expandedDetail);
  const expectedUnidText = lang === 'ru' ? 'Неопознан — свойства скрыты' : 'Unidentified — properties hidden';
  const unidFoilHiddenNote = Boolean(expandedDetail && expandedDetail.textContent.includes(expectedUnidText));

  // Mode toggle: Detailed -> Compact
  const modeBtns = [...document.querySelectorAll('.df-mode-btn')];
  modeBtns[1]?.click();
  const detailedCount = document.querySelectorAll('.df-detail').length;
  const detailedModeWorked = detailedCount === entries.length;
  modeBtns[0]?.click();

  // Filters: Category stat chip, Source select, Search, Reset
  const firstChip = document.querySelector('.df-stat-chip');
  firstChip?.click();
  const afterChip = document.querySelectorAll('.df-entry').length;
  const chipFilterWorked = afterChip > 0 && afterChip < entries.length;
  document.querySelector('.df-stat-chip.is-active')?.click();

  const srcSel = document.querySelector('.df-flt-src');
  if (srcSel) { srcSel.value = 'uber_boss'; srcSel.dispatchEvent(new Event('change')); }
  const afterSrc = document.querySelectorAll('.df-entry').length;
  const sourceFilterWorked = afterSrc >= 1 && afterSrc < entries.length;

  const resetBtn = document.querySelector('.df-reset-flt');
  resetBtn?.click();
  const afterReset = document.querySelectorAll('.df-entry').length;
  const resetFilterWorked = afterReset === entries.length;

  const srch = document.querySelector('.df-search');
  if (srch) { srch.value = 'Mirror of Kalandra'; srch.dispatchEvent(new Event('input')); }
  await new Promise(resolve => setTimeout(resolve, 180));
  const searchFilterWorked = [...document.querySelectorAll('.df-entry')].map(e => e.dataset.dfTone).sort().join() === 'mirror,sixlink';
  if (srch) {
    srch.value = '';
    srch.dispatchEvent(new Event('input'));
    await new Promise(resolve => setTimeout(resolve, 180));
  }

  // Admin BSUI settings cards
  const adminCards = document.querySelectorAll('#dropFeedPanel .bsu-group-card').length;
  const adminAllowlists = document.querySelectorAll('#dropFeedPanel .df-allow-block').length;
  const adminChatExcl = document.querySelectorAll('#dropFeedPanel .df-excl-pill').length;

  // EN Cyrillic check across the Drop Feed container
  const scopeEl = guest ? document.querySelector('.portal-dropfeed') : document.querySelector('#chContent');
  const txt = scopeEl ? scopeEl.innerText : '';
  const cyrMatch = txt.match(/[А-Яа-яЁё]+/);
  const cyrillic = Boolean(cyrMatch);
  const cyrillicSample = cyrMatch ? cyrMatch[0] : '';

  // Overflow check (both horizontal and vertical clipping inside .df-entry!)
  const overflow = [
    document.documentElement,
    ...(scopeEl ? [scopeEl, ...scopeEl.querySelectorAll('.df-settings-card, .df-feed-card, .df-portal-card, .df-stats-card, .df-entry, .df-detail, .df-allow-block')] : [])
  ].filter(el => el.scrollWidth > el.clientWidth + 1).map(el => el.className || el.tagName);
  const clippedEntries = entries.filter(el => el.scrollHeight > el.clientHeight + 2).length;
  if (clippedEntries > 0) overflow.push('clipped-df-entry:' + clippedEntries);

  return {
    entryCount: entries.length,
    tones,
    mirrorDistinctFromDivine,
    rareNameSafe,
    brokenImgs,
    iconCount,
    sixLinkSockets,
    sixLinkLinks,
    statsVisible,
    statChips,
    rarestCount,
    topPlayers,
    unidFoilMasked,
    unidFoilLeakedName,
    unidFoilLeakedArt,
    unidFoilHiddenNote,
    compactExpandWorked,
    detailedModeWorked,
    chipFilterWorked,
    sourceFilterWorked,
    searchFilterWorked,
    resetFilterWorked,
    adminCards,
    adminAllowlists,
    adminChatExcl,
    cyrillic,
    cyrillicSample,
    overflow,
  };
}

main().then(() => process.exit(0)).catch(e => { console.error(e); process.exit(1); });
