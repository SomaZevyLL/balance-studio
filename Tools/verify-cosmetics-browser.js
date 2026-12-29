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
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'bs-p32-chrome-'));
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
  let checksPassed = 0;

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
        source: [
          "if (window === top && location.hostname === '" + hostname + "') {",
          "  localStorage.setItem('bs_lang', '" + lang + "');",
          "  localStorage.removeItem('bs_admin_subtabs');",
          "  localStorage.removeItem('bs_portal_subtabs');",
          "  window.__p32FlashTabs = [];",
          "  const mo = new MutationObserver(() => {",
          "    if (!document.body) return;",
          "    if (!document.documentElement.classList.contains('bs-booting')) {",
          "      const vis = [...document.querySelectorAll('.tab-panel:not(.hidden)')].map(e => e.id);",
          "      if (vis.length) window.__p32FlashTabs.push(vis.join(','));",
          "    }",
          "  });",
          "  mo.observe(document, { subtree: true, childList: true, attributes: true });",
          "}"
        ].join('\n')
      });

      for (const [width, height] of [[1366, 768], [1920, 1080]]) {
        await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });

        // 1. Admin :7075 (#cosmetics — all 3 subtabs)
        const adminUrl = 'http://' + hostname + ':' + portAdmin + '/#cosmetics';
        await send('Page.navigate', { url: adminUrl });
        for (let i = 0; i < 160; i++) {
          const ready = await evaluate("document.querySelectorAll('#cTierRulesBody tr').length === 7 && document.querySelectorAll('#cCatBody tr').length >= 1");
          if (ready) break;
          await wait(100);
        }
        await wait(250);

        const adminRes = await evaluate('(' + inspectAdminCosmetics.toString() + ')(' + JSON.stringify(lang) + ')');
        assert.equal(adminRes.tierRowCount, 7, 'Admin must render 7 T0..T6 tier rows');
        assert.ok(adminRes.livePctRecalcChanged, 'Live % must recalculate immediately when changing T0 tier weight: ' + JSON.stringify(adminRes));
        assert.equal(adminRes.pricelessRowCount, 9, 'Priceless card must render 9 ShopTag group rows');
        assert.ok(adminRes.unknownUncertainBadge, 'Unknown priceless group must display uncertainty badge');
        assert.equal(adminRes.mbDefaultChecked, false, 'AllowMysteryBoxes must default to unchecked');
        assert.ok(adminRes.mbCatalogHas98, 'Mystery Box catalog badge must report 98 boxes: ' + adminRes.mbBadgeText);
        assert.ok(adminRes.mbSearchFindsBladeSoul, 'Mystery Box search must find Blade Soul Box');
        assert.ok(adminRes.hoFilterShowsUniform600Hint, 'Hideouts filter must reveal uniform-600 banner');
        assert.ok(adminRes.pricelessFilterWorked, 'Priceless catalog filter must return rows');
        assert.ok(adminRes.boxesFilterWorked, 'Boxes catalog filter must return rows');
        assert.ok(adminRes.manualOverrideUpdatedBadgeAndCounts, 'Manual per-item override must update badge, origin, and live counts immediately');

        // P3.2 Pets & Auto-Deposit assertions
        assert.ok(adminRes.petsNoPetDistinctFromT0 && adminRes.petsTierRows === 7, 'Pets subtab must separate NoPet card from 7 T0..T6 profiles');
        assert.ok(adminRes.noCollectionBonusUi && adminRes.noDevStageText, 'Collection bonus column/toggle and (P3.2) dev text must be completely absent');
        assert.ok(adminRes.petTierCountsNonEmptyT0T1, 'Starter independent pet scale must populate both T0 and T1: ' + JSON.stringify(adminRes.starterPetCounts));
        assert.ok(adminRes.petMinPriceLiveRecalcWorked, 'Editing pet MinPrice must live-recalculate T0..T6 pet counters without altering general cosmetics: ' + JSON.stringify(adminRes.petRecalcDetail));
        assert.ok(adminRes.autoDepositControlsWorked, 'Per-tier auto-deposit controls, master toggle, and NoPet notice must work cleanly: ' + JSON.stringify(adminRes.adDetail));
        assert.ok(adminRes.collectionSubtabLoaded && adminRes.collectionHasT0ToT6 && adminRes.collectionHasBoxesFilter, 'Collection subtab must expose T0..T6 & Boxes filters');
        if (lang === 'en') {
          assert.equal(adminRes.cyrillic, false, 'Admin EN must have 0 Cyrillic in #panelCosmetics: ' + adminRes.cyrillicSample);
        }
        assert.deepEqual(adminRes.overflow, [], 'Admin #cosmetics zero horizontal overflow at ' + width + 'x' + height + ' ' + lang);
        checksPassed++;

        // F5 reload + live language switch check on 1366x768
        if (width === 1366) {
          const prevOrigin = await evaluate('performance.timeOrigin');
          await send('Page.reload', { ignoreCache: true });
          for (let i = 0; i < 150; i++) {
            if (await evaluate('performance.timeOrigin !== ' + prevOrigin + " && document.querySelectorAll('#cTierRulesBody tr').length === 7")) break;
            await wait(100);
          }
          const f5Admin = await evaluate("({ active: !document.getElementById('panelCosmetics').classList.contains('hidden'), wrongFlash: (window.__p32FlashTabs || []).some(s => s && !s.includes('panelCosmetics')) })");
          assert.equal(f5Admin.active, true, 'Admin F5 must stay on #cosmetics');
          assert.equal(f5Admin.wrongFlash, false, 'Admin F5 must not flash another panel');

          if (lang === 'ru') {
            const langSwitched = await evaluate("(() => { const btn = document.getElementById('langBtn'); if (!btn) return { ok: false, sample: 'missing #langBtn' }; btn.click(); const txt = document.getElementById('panelCosmetics')?.innerText || ''; const m = txt.match(/[А-Яа-яЁё]+/); btn.click(); return { ok: !m, sample: m ? m[0] : '' }; })()");
            assert.equal(langSwitched.ok, true, 'Admin live RU->EN language switch must leave 0 Cyrillic: ' + langSwitched.sample);
          }
        }

        // 2. Guest Portal :7076 (#cosmetics)
        const portalUrl = 'http://' + hostname + ':' + portPortal + '/#cosmetics';
        await send('Page.navigate', { url: portalUrl });
        for (let i = 0; i < 160; i++) {
          const ready = await evaluate("document.querySelectorAll('.mtx-card').length >= 10 && document.querySelectorAll('.mtx-tier-btn').length === 8");
          if (ready) break;
          await wait(100);
        }
        await wait(250);

        const portalRes = await evaluate('(' + inspectPortalCosmetics.toString() + ')(' + JSON.stringify(lang) + ')');
        assert.equal(portalRes.tierBtnCount, 8, 'Portal must render 8 tier filter buttons (all + T0..T6)');
        assert.ok(portalRes.explicitAllNoZeroCollision, 'Portal tier filter must use explicit "all" and "T0..T6", never "0"');
        assert.ok(portalRes.cardsHaveTierBadges && portalRes.cardsHaveOriginPills, 'Portal cards must render unified T0..T6 badges and origin pills');
        assert.ok(portalRes.t0FilterWorked, 'Portal T0 filter must restrict visible cards to T0 only');
        assert.ok(portalRes.boxesCategoryCount === 98 && portalRes.boxesCategoryWorked, 'Portal Boxes category must show all 98 Mystery Boxes: ' + portalRes.boxesCategoryCount);
        assert.ok(portalRes.petsLegendHas7TiersAndNoPet, 'Portal Pets legend must show 7 T0..T6 profiles plus distinct NoPet badge');
        assert.ok(portalRes.portalNoCollectionBonus && portalRes.portalHasAutoDepositBanner, 'Portal Pets legend must omit collection bonus and show Auto-Deposit summary & /pet deposit hint: ' + JSON.stringify(portalRes.portalAdInfo));
        if (lang === 'en') {
          assert.equal(portalRes.cyrillic, false, 'Portal EN must have 0 Cyrillic on Cosmetics tab: ' + portalRes.cyrillicSample);
        }
        assert.deepEqual(portalRes.overflow, [], 'Portal #cosmetics zero horizontal overflow at ' + width + 'x' + height + ' ' + lang);
        checksPassed++;

        if (width === 1366) {
          const prevOrigin = await evaluate('performance.timeOrigin');
          await send('Page.reload', { ignoreCache: true });
          for (let i = 0; i < 150; i++) {
            if (await evaluate('performance.timeOrigin !== ' + prevOrigin + " && document.querySelectorAll('.mtx-card').length >= 10")) break;
            await wait(100);
          }
          const f5Portal = await evaluate("document.querySelectorAll('.mtx-tier-btn').length === 8");
          assert.equal(f5Portal, true, 'Portal F5 must restore #cosmetics cleanly');
        }
      }

      await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: preload.identifier });
    }

    assert.equal(checksPassed, 8, 'Expected exact 8/8 matrix runs (7075 & 7076 x RU/EN x 1366/1920)');
    assert.deepEqual(errors, [], 'Browser console/HTTP/external errors: ' + JSON.stringify(errors));
    console.log('[OK] P3.2 Cosmetics & Auto-Deposit Chrome ' + checksPassed + '/8 matrix (1366x768 & 1920x1080, RU & EN, 7075 & 7076 + F5 + live lang switch), 0 errors, 0 overflow.');
  } finally {
    if (send) await send('Browser.close').catch(() => {});
    if (chrome.exitCode == null) chrome.kill();
    if (chrome.exitCode == null) await Promise.race([new Promise(resolve => chrome.once('exit', resolve)), wait(1500)]);
    if (path.dirname(profile) === path.resolve(os.tmpdir()) && path.basename(profile).startsWith('bs-p32-chrome-'))
      fs.rmSync(profile, { recursive: true, maxRetries: 8, retryDelay: 250 });
  }
}

async function inspectAdminCosmetics(lang) {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const panel = document.getElementById('panelCosmetics');
  const tierRows = document.querySelectorAll('#cTierRulesBody tr');

  // 1. Live % recalculation on weight edit
  const w0 = document.querySelector('#cTierRulesBody [data-tsys-w="0"]');
  const pct0El = document.querySelector('#cTierRulesBody [data-tsys-pct="0"]');
  const origW0 = w0 ? w0.value : '1';
  const beforePct0 = pct0El ? pct0El.textContent.trim() : '';
  if (w0) {
    w0.value = '1000';
    w0.dispatchEvent(new Event('input', { bubbles: true }));
  }
  const afterPct0 = pct0El ? pct0El.textContent.trim() : '';
  if (w0) {
    w0.value = origW0;
    w0.dispatchEvent(new Event('input', { bubbles: true }));
  }
  const livePctRecalcChanged = Boolean(beforePct0 && afterPct0 && beforePct0 !== afterPct0);

  // 2. Priceless card
  const pricelessRowCount = document.querySelectorAll('#cPricelessBody .cosm-priceless-row').length;
  const unknownUncertainBadge = Boolean(document.querySelector('#cPricelessBody .cosm-origin-pill.is-uncertain'));

  // 3. Mystery Boxes card
  const mbDefaultChecked = Boolean(document.getElementById('cAllowBoxes')?.checked);
  const mbBadgeText = document.getElementById('cMbCatalogBadge')?.textContent || '';
  const mbCatalogHas98 = mbBadgeText.includes('98');
  const mbSearch = document.getElementById('cMbListSearch');
  let mbSearchFindsBladeSoul = false;
  if (mbSearch) {
    mbSearch.value = 'Blade Soul';
    mbSearch.dispatchEvent(new Event('input', { bubbles: true }));
    mbSearchFindsBladeSoul = (document.getElementById('cMbListBody')?.textContent || '').includes('Blade Soul Box');
    mbSearch.value = '';
    mbSearch.dispatchEvent(new Event('input', { bubbles: true }));
  }

  // 4. Catalog Browser filters (HO, Priceless, Boxes) + manual override
  const scopeSel = document.getElementById('cCatScope');
  async function waitBrowser() {
    for (let i = 0; i < 40; i++) {
      await sleep(50);
      if (document.querySelectorAll('#cCatBody tr').length >= 1) break;
    }
    await sleep(120);
  }

  scopeSel.value = 'hideouts';
  scopeSel.dispatchEvent(new Event('change', { bubbles: true }));
  await waitBrowser();
  const hoHintEl = document.getElementById('cCatHoHint');
  const hoFilterShowsUniform600Hint = Boolean(hoHintEl && !hoHintEl.classList.contains('hidden') && (document.getElementById('cCatBody')?.textContent || '').includes('600'));

  const firstHoSel = document.querySelector('#cCatBody tr select');
  const t0CntEl = document.querySelector('#cTierRulesBody [data-tsys-cnt="0"]');
  const t0Before = Number(t0CntEl?.textContent || 0);
  let manualOverrideUpdatedBadgeAndCounts = false;
  if (firstHoSel) {
    firstHoSel.value = 'T0';
    firstHoSel.dispatchEvent(new Event('change', { bubbles: true }));
    await sleep(80);
    const updatedRow = document.querySelector('#cCatBody tr');
    const badgeAfter = updatedRow?.querySelector('.cosm-tier-badge');
    const originAfter = updatedRow?.querySelector('.cosm-origin-pill');
    const t0After = Number(t0CntEl?.textContent || 0);
    manualOverrideUpdatedBadgeAndCounts = Boolean(
      badgeAfter && badgeAfter.classList.contains('is-t0')
      && originAfter && originAfter.classList.contains('is-manual')
      && t0After === t0Before + 1
    );
    const revertSel = updatedRow?.querySelector('select');
    if (revertSel) {
      revertSel.value = '';
      revertSel.dispatchEvent(new Event('change', { bubbles: true }));
      await sleep(80);
    }
  }

  scopeSel.value = 'priceless';
  scopeSel.dispatchEvent(new Event('change', { bubbles: true }));
  await waitBrowser();
  const pricelessFilterWorked = document.querySelectorAll('#cCatBody tr').length >= 1;

  scopeSel.value = 'boxes';
  scopeSel.dispatchEvent(new Event('change', { bubbles: true }));
  await waitBrowser();
  const boxesFilterWorked = document.querySelectorAll('#cCatBody tr').length >= 1;

  scopeSel.value = 'all';
  scopeSel.dispatchEvent(new Event('change', { bubbles: true }));
  await waitBrowser();

  const checkOverflow = root => [
    document.documentElement,
    root,
    ...root.querySelectorAll('.bsu-group-card, .cosm-tier-pair, .cosm-table-wrap, .cosm-browser-toolbar, .cosm-bulk-bar')
  ].filter(el => el && el.scrollWidth > el.clientWidth + 1).map(el => el.id || el.className || el.tagName);

  const overflow = checkOverflow(panel);
  let cyrMatch = lang === 'en' ? (panel?.innerText || '').match(/[А-Яа-яЁё]+/) : null;

  // 5. Switch to Pets subtab & verify P3.2 independent thresholds, zero collection bonus, and per-tier auto-deposit
  document.getElementById('cSubBtnPets')?.click();
  await sleep(100);
  const petsNoPetCard = document.getElementById('cNoPetCard');
  const petsTierRows = document.querySelectorAll('#cTiersBody tr').length;
  const firstPetRowText = document.querySelector('#cTiersBody tr .cosm-tier-badge')?.textContent || '';
  const petsNoPetDistinctFromT0 = Boolean(
    petsNoPetCard && !petsNoPetCard.classList.contains('hidden')
    && document.getElementById('badgeCNoPet')?.textContent
    && firstPetRowText.includes('T0')
  );

  const noCollectionBonusUi = !document.getElementById('cCollectionBonusOn')
    && !document.getElementById('thCMinPets')
    && !document.getElementById('hlpCOwnVsCollection')
    && !document.querySelector('#cTiersBody [data-tfield="minOwnedPets"]');
  const panelAllText = panel?.innerText || '';
  const noDevStageText = !/\bP3\.[12]\b/.test(panelAllText);

  const readPetCounts = () => [...document.querySelectorAll('#cPetTierDist .cosm-tier-chip strong')].map(el => Number(el.textContent || 0));
  const starterPetCounts = readPetCounts();
  const petTierCountsNonEmptyT0T1 = starterPetCounts.length === 7
    && starterPetCounts[0] > 0 && starterPetCounts[1] > 0
    && starterPetCounts.reduce((a, b) => a + b, 0) === 480;

  // Enable Pets + Auto-Deposit temporarily to exercise live inputs and per-tier auto-deposit controls, then revert
  const petsMaster = document.getElementById('cPetsEnabled');
  const adMaster = document.getElementById('cAutoDepEnabled');
  const origPetsOn = Boolean(petsMaster?.checked);
  const origAdOn = Boolean(adMaster?.checked);
  if (petsMaster && !origPetsOn) {
    petsMaster.checked = true;
    petsMaster.dispatchEvent(new Event('change', { bubbles: true }));
  }

  // Test editable pet MinPrice live recalculation (550 -> 1000 shifts T0 from 6 -> 2, T1 from 226 -> 230)
  const petMin0 = document.querySelector('#cTiersBody [data-pet-min-price="0"]');
  const origPetMin0 = petMin0 ? petMin0.value : '550';
  let petMinPriceLiveRecalcWorked = false;
  let petRecalcDetail = {};
  if (petMin0 && !petMin0.disabled) {
    petMin0.value = '1000';
    petMin0.dispatchEvent(new Event('input', { bubbles: true }));
    const shiftedCounts = readPetCounts();
    petMinPriceLiveRecalcWorked = shiftedCounts[0] === 2 && shiftedCounts[1] === 230;
    petRecalcDetail = { before: starterPetCounts, after: shiftedCounts };
    petMin0.value = origPetMin0;
    petMin0.dispatchEvent(new Event('input', { bubbles: true }));
  }

  // Test Auto-Deposit global toggle + per-tier toggles (T0 default on, T1 default off -> enable T1 -> unlocks checkboxes)
  const t0AdEn = document.querySelector('#cTiersBody [data-tier="0"][data-ad-en="1"]');
  const t1AdEn = document.querySelector('#cTiersBody [data-tier="1"][data-ad-en="1"]');
  const t1AdCur = document.querySelector('#cTiersBody [data-tier="1"][data-ad-cat="currency"]');
  const noPetAdNoteText = document.getElementById('hlpCNoPetAutoDep')?.textContent?.trim() || '';
  const adDefaultOff = !origAdOn;
  let adT1UnlockedOnToggle = false;
  if (adMaster && t0AdEn && t1AdEn && t1AdCur) {
    adMaster.checked = true;
    adMaster.dispatchEvent(new Event('change', { bubbles: true }));
    const t1LockedBefore = t1AdCur.disabled;
    t1AdEn.checked = true;
    t1AdEn.dispatchEvent(new Event('change', { bubbles: true }));
    const t1UnlockedAfter = !t1AdCur.disabled;
    adT1UnlockedOnToggle = t1LockedBefore && t1UnlockedAfter;
    t1AdEn.checked = false;
    t1AdEn.dispatchEvent(new Event('change', { bubbles: true }));
    adMaster.checked = origAdOn;
    adMaster.dispatchEvent(new Event('change', { bubbles: true }));
  }
  if (petsMaster && !origPetsOn) {
    petsMaster.checked = false;
    petsMaster.dispatchEvent(new Event('change', { bubbles: true }));
  }
  const autoDepositControlsWorked = adDefaultOff && Boolean(t0AdEn?.checked) && !Boolean(t1AdEn?.checked)
    && adT1UnlockedOnToggle && noPetAdNoteText.length > 0;
  const adDetail = { adDefaultOff, t0Checked: Boolean(t0AdEn?.checked), t1Checked: Boolean(t1AdEn?.checked), adT1UnlockedOnToggle, hasNoPetNote: noPetAdNoteText.length > 0 };

  overflow.push(...checkOverflow(panel));
  if (lang === 'en' && !cyrMatch) cyrMatch = (panel?.innerText || '').match(/[А-Яа-яЁё]+/);

  // 6. Switch to Collection subtab
  document.getElementById('cSubBtnCollection')?.click();
  await sleep(250);
  const colTierOpts = [...(document.getElementById('cColPetTier')?.options || [])].map(o => o.value);
  const colFilterOpts = [...(document.getElementById('cColFilter')?.options || [])].map(o => o.value);
  const collectionSubtabLoaded = !document.getElementById('cosmSubCollection')?.classList.contains('hidden');
  const collectionHasT0ToT6 = ['T0', 'T1', 'T2', 'T3', 'T4', 'T5', 'T6'].every(t => colTierOpts.includes(t));
  const collectionHasBoxesFilter = colFilterOpts.includes('boxes');
  overflow.push(...checkOverflow(panel));
  if (lang === 'en' && !cyrMatch) cyrMatch = (panel?.innerText || '').match(/[А-Яа-яЁё]+/);

  // Return to Drops subtab so F5 reload starts cleanly on Drops
  document.getElementById('cSubBtnDrops')?.click();
  await sleep(50);

  return {
    tierRowCount: tierRows.length,
    beforePct0,
    afterPct0,
    livePctRecalcChanged,
    pricelessRowCount,
    unknownUncertainBadge,
    mbDefaultChecked,
    mbBadgeText,
    mbCatalogHas98,
    mbSearchFindsBladeSoul,
    hoFilterShowsUniform600Hint,
    pricelessFilterWorked,
    boxesFilterWorked,
    manualOverrideUpdatedBadgeAndCounts,
    petsNoPetDistinctFromT0,
    petsTierRows,
    noCollectionBonusUi,
    noDevStageText,
    starterPetCounts,
    petTierCountsNonEmptyT0T1,
    petMinPriceLiveRecalcWorked,
    petRecalcDetail,
    autoDepositControlsWorked,
    adDetail,
    collectionSubtabLoaded,
    collectionHasT0ToT6,
    collectionHasBoxesFilter,
    cyrillic: Boolean(cyrMatch),
    cyrillicSample: cyrMatch ? cyrMatch[0] : '',
    overflow: [...new Set(overflow)],
  };
}

async function inspectPortalCosmetics(lang) {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const host = document.getElementById('pContent');
  const tierBtns = [...document.querySelectorAll('.mtx-tier-btn')];
  const tierVals = tierBtns.map(b => b.dataset.mtxTier);
  const explicitAllNoZeroCollision = tierVals[0] === 'all' && !tierVals.includes('0')
    && ['T0', 'T1', 'T2', 'T3', 'T4', 'T5', 'T6'].every(t => tierVals.includes(t));

  const cards = [...document.querySelectorAll('.mtx-card')];
  const cardsHaveTierBadges = cards.length >= 10 && cards.every(c => Boolean(c.querySelector('.cosm-tier-badge')));
  const cardsHaveOriginPills = cards.some(c => Boolean(c.querySelector('.cosm-origin-pill')));

  // Filter by T0
  const btnT0 = document.querySelector('.mtx-tier-btn[data-mtx-tier="T0"]');
  btnT0?.click();
  await sleep(100);
  const t0Cards = [...document.querySelectorAll('.mtx-card')];
  const t0FilterWorked = t0Cards.length >= 1 && t0Cards.every(c => Boolean(c.querySelector('.cosm-tier-badge.is-t0')));

  // Reset tier filter back to all
  document.querySelector('.mtx-tier-btn[data-mtx-tier="all"]')?.click();
  await sleep(80);

  // Switch to Boxes category
  const boxBtn = document.querySelector('.mtx-seg-btn[data-mtx-cat="boxes"]');
  const boxesCategoryCount = Number((boxBtn?.querySelector('.cnt')?.textContent || '0').replace(/\D/g, ''));
  boxBtn?.click();
  await sleep(100);
  const boxesCategoryWorked = document.querySelectorAll('.mtx-card').length >= 10;

  // Switch to Pets category -> verify 7 T0..T6 legend entries, NoPet entry, independent prices, Auto-Deposit banner & /pet deposit hint, and 0 collection bonus mentions
  document.querySelector('.mtx-seg-btn[data-mtx-cat="pets"]')?.click();
  await sleep(100);
  const legendEl = document.querySelector('.mtx-pet-legend');
  const legendItems = [...document.querySelectorAll('.mtx-pet-legend-item')];
  const legendVisible = Boolean(legendEl && !legendEl.classList.contains('hidden'));
  const hasAll7PetBadges = [0, 1, 2, 3, 4, 5, 6].every(i => Boolean(document.querySelector(`.mtx-pet-legend .cosm-tier-badge.is-t${i}`)));
  const hasNoPetLegend = Boolean(document.querySelector('.mtx-pet-legend .cosm-tier-badge.is-nopet'));
  const petsLegendHas7TiersAndNoPet = legendVisible && legendItems.length >= 8 && hasAll7PetBadges && hasNoPetLegend;

  const legendText = legendEl?.innerText || '';
  const adBannerEl = document.querySelector('.mtx-ad-banner');
  const portalNoCollectionBonus = !/или \d+ петов|or \d+ pets/i.test(legendText);
  const portalHasAutoDepositBanner = Boolean(adBannerEl
    && legendText.includes('/pet deposit')
    && legendText.includes('550')
    && document.querySelector('.mtx-pet-legend-ad')
    && document.querySelector('.mtx-pet-legend-ad-off'));
  const portalAdInfo = { hasBanner: Boolean(adBannerEl), hasCmd: legendText.includes('/pet deposit'), has550: legendText.includes('550') };

  const cyrMatch = lang === 'en' ? (host?.innerText || '').match(/[А-Яа-яЁё]+/) : null;
  const overflow = [
    document.documentElement,
    ...(host ? [host, ...host.querySelectorAll('.mtx-toolbar, .mtx-tier-bar, .mtx-pet-legend, .mtx-ad-banner, .mtx-grid')] : [])
  ].filter(el => el && el.scrollWidth > el.clientWidth + 1).map(el => el.className || el.tagName);

  // Reset back to All category
  document.querySelector('.mtx-seg-btn[data-mtx-cat="all"]')?.click();
  await sleep(50);

  return {
    tierBtnCount: tierBtns.length,
    explicitAllNoZeroCollision,
    cardsHaveTierBadges,
    cardsHaveOriginPills,
    t0FilterWorked,
    boxesCategoryCount,
    boxesCategoryWorked,
    petsLegendHas7TiersAndNoPet,
    portalNoCollectionBonus,
    portalHasAutoDepositBanner,
    portalAdInfo,
    cyrillic: Boolean(cyrMatch),
    cyrillicSample: cyrMatch ? cyrMatch[0] : '',
    overflow: [...new Set(overflow)],
  };
}

main().then(() => process.exit(0)).catch(e => { console.error(e); process.exit(1); });
