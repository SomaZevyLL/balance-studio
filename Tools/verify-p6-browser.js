'use strict';

// Run via BS_CHECK_HTTP=1 and BS_P6_BROWSER=1. StudioChecks supplies isolated loopback listeners.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const delay = ms => new Promise(resolve => setTimeout(resolve, ms));
const [admin, portal] = process.argv.slice(2).map(Number);
const routeChecks = [
  ['qol/acts', '#dcQuestGems', ['#dcQuestGemsTitle', '#dcQuestGemsStatus']],
  ['qol/qol', '#qolRing3', ['#qolRing3Label', '#qolRescueRing3Label', '#qolRing3Hint', '#qolCounterLabel', '#qolCounterHint']],
  ['qol/qol', '#btnSimSmartId', ['#lblLSiUnique', '#lblLSiScore', '#lblLSiBaseline', '#lSiClass', '#hlpLSiSim', '#btnSimSmartId']],
  ['qol/limits', '#v1421Backpack', ['#v1421BackpackLabel', '#v1421BackpackHint']],
  ['cosmetics/pets', '#cPickupDelay', ['#lblCPickupDelay', '#hlpCPickupDelay', '#lblCNoPetInstant', '#cAddPetRule', '#hlpCPetRules']],
  ['cosmetics/collection', '#cModelEnabled', ['#cModelTitle', '#cModelDefaultLabel', '#cModelHint', '#cModelUsage', '#cModelDefault']],
  ['leagues', '#v1439Noble', ['#v1439Second', '#v1439CompCard']],
  ['qol/skip', '#scRequireLeagueCompletion', ['#lblScRequireLeagueCompletion', '#lblScCompletionMinLevel']],
  ['economy/faustus', '#faustusPatientRange', ['#lblFaustusPatientSpeed', '#lblFaustusCatchUpHours', '#lblFaustusMaxRateAgeDays', '#faustusActiveMarket']],
  ['economy/rates', '#v1444Status', ['#v1444Status']],
  ['combat/flasks', '#v1410Title', ['#v1410Title']],
  ['content', '#iFragmentSummary', ['#iFragmentSummary', '#iFragmentHint']],
  ['qol/deposit', '#v1448Title', ['#v1448Title']],
  ['cosmetics/drops', '#cDropsEnabled', ['#lblCDropsTitle']],
  ['loot/exciting', '#ePrEnabled', ['#lblPrTitle', '#lblPrEnabled', '#lblPrCategories', '#hlpPrNote', '#lblPrDefence']],
  ['crafting/sockets', '#v1420DropEnabled', ['#v1420DropTitle', '#v1420DropRules']],
  ['loot/exciting', '#eEmpEnabled', ['#lblEEmpMag']],
  ['crafting/synthesis', '#cSynthEnabled', ['#lblCSynthTitle']],
  ['server/stash', '#btnAStashOrganise', ['#lblAStashOrganise', '#hlpAStashOrganise', '#btnAStashOrganise', '#btnAStashUndo', '#thAStashManage']],
  ['server/access', '#aBugAccess', ['#aBugStatus', '#lblABugAccess', '#hlpABugAccess']],
  ['server/compatibility', '#panelCore', []],
  ['players/ladder', '#chSubBtnLadder', ['#chSubBtnLadder']],
];

// Exercise real event handlers and draft serializers. Revert every change before navigating.
function checkPlayerDrafts(route, selector) {
  const el = id => document.getElementById(id);
  function toggle(id, read) {
    const prior = el(id).checked;
    el(id).click();
    let ok;
    try { ok = read() === !prior; }
    finally { el(id).click(); }
    return ok && read() === prior;
  }
  if (selector === '#btnSimSmartId')
    return toggle('lSiUnique', () => collectSmartIdentifyConfig().identifyUnique)
      && toggle('lSiScore', () => collectSmartIdentifyConfig().enableScoreCommand);
  if (selector === '#ePrEnabled') return toggle('ePrEnabled', () => collectExcitingConfig().perfectRolls.enabled);
  if (route === 'crafting/sockets') return toggle('v1420DropEnabled', () => v14Sockets.readDraft().dropEnabled);
  if (route === 'qol/acts') return toggle('dcQuestGems', () => collectCampaignForm().questGemsAllClasses);
  if (route === 'qol/qol') return toggle('qolRing3', () => collectQolConveniencePayload().unlockThirdRingSlot)
    && toggle('qolCounter', () => collectQolConveniencePayload().universalMapKillCounter);
  if (route === 'qol/limits') return toggle('v1421Backpack', () => readV14LimitsDraft().backpack);
  if (route === 'leagues') return toggle('v1439Noble', () => v14Mercenaries.getState().draft.removeNobleBloodPenalty);
  if (route === 'cosmetics/pets') {
    const enabled = el('cPetsEnabled'), wait = el('cPickupDelay'), aura = el('cNoPetInstant'), rows = el('cPetRules');
    const currency = el('cNoPetCatsGrid').querySelector('[data-nopetcat="basicCurrency"]');
    const dirty = () => studioNav.dirty('cosmetics');
    if (dirty() || enabled.checked || !wait.disabled || wait.valueAsNumber || aura.checked || rows.childElementCount) return false;
    enabled.click();
    try {
      if (wait.disabled || aura.disabled || !dirty()) return false;
      aura.click();
      if (!aura.checked || !currency.checked) return false;
      aura.click();
      currency.click();
      el('cAddPetRule').click();
      const row = rows.firstElementChild;
      if (!row || !row.firstElementChild.placeholder || !row.lastElementChild.textContent) return false;
      row.children[0].value = 'Chaos Orb';
      row.children[1].value = 0;
      wait.value = 1.5;
      enabled.click();
      if (!dirty() || !wait.disabled) return false;
      enabled.click();
      row.lastElementChild.click();
      if (rows.childElementCount || !dirty()) return false;
    } finally {
      wait.value = 0;
      if (enabled.checked) enabled.click();
    }
    return !dirty();
  }
  if (route === 'cosmetics/collection') {
    const input = el('cModelDefault'), initial = input.value;
    // Cosmetics keeps its serializer private. Read its serialized state through studioNav's baseline.
    const changed = () => studioNav.dirty('cosmetics');
    if (initial !== '' || changed() || !toggle('cModelEnabled', changed)) return false;
    try {
      for (const row of [0, 6, null]) {
        input.value = row == null ? '' : String(row);
        if (changed() !== (row !== null)) return false;
      }
    } finally { input.value = initial; }
  }
  return true;
}

async function main() {
  assert([admin, portal].every(x => Number.isInteger(x) && x > 1024 && x <= 65535) && admin !== portal);
  assert(/^balance-studio-verify-[a-f0-9]{32}$/i.test(path.basename(process.cwd())), 'Chrome requires the isolated verification folder');
  const profile = path.resolve('chrome-p6');
  const exe = path.join(process.env.ProgramFiles, 'Google', 'Chrome', 'Application', 'chrome.exe');
  const chrome = spawn(exe, ['--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check',
    '--disable-background-networking', '--disable-sync', '--disable-extensions', '--disable-component-update',
    '--remote-debugging-port=0', '--user-data-dir=' + profile, 'about:blank'], { windowsHide: true, stdio: 'ignore' });
  const stopped = new Promise(resolve => chrome.once('exit', resolve));
  let send, ws;
  const issues = [], problems = [];
  let current = 'startup';
  try {
    const portFile = path.join(profile, 'DevToolsActivePort');
    for (let i = 0; i < 150 && !fs.existsSync(portFile); i++) await delay(100);
    assert(fs.existsSync(portFile), 'Headless Chrome failed to start');
    const port = Number(fs.readFileSync(portFile, 'utf8').split('\n')[0]);
    const targets = await (await fetch('http://127.0.0.1:' + port + '/json/list')).json();
    ws = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl);
    await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
    const calls = new Map();
    let count = 0;
    ws.onmessage = event => {
      const { id, result, method, params, error } = JSON.parse(event.data);
      if (id && calls.has(id)) {
        const complete = calls.get(id);
        calls.delete(id);
        complete(result, error);
      } else if (method === 'Runtime.exceptionThrown') {
        const detail = params.exceptionDetails;
        issues.push(current + ' ' + (detail.exception?.description || detail.text).slice(0, 220));
      } else if (method === 'Network.responseReceived' && params.response.status >= 500) {
        issues.push(current + ' HTTP ' + params.response.status + ' ' + new URL(params.response.url).pathname);
      }
    };
    send = (method, params = {}) => new Promise((resolve, reject) => {
      const id = ++count;
      const timer = setTimeout(() => { calls.delete(id); reject(Error('Timeout ' + method)); }, 30000);
      calls.set(id, (result, error) => { clearTimeout(timer); if (error) reject(Error(error.message)); else resolve(result); });
      ws.send(JSON.stringify({ id, method, params }));
    });
    const js = async expression => {
      const r = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
      if (r.exceptionDetails) throw Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text);
      return r.result.value;
    };
    for (const domain of ['Page', 'Runtime', 'Network']) await send(domain + '.enable');
    await send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
    const shot = async name => {
      if (!process.env.BS_P6_SHOTS) return;
      const { data } = await send('Page.captureScreenshot', { format: 'png' });
      fs.mkdirSync(process.env.BS_P6_SHOTS, { recursive: true });
      fs.writeFileSync(path.join(process.env.BS_P6_SHOTS, name + '.png'), Buffer.from(data, 'base64'));
    };
    const until = async (code, timeout = 8000) => {
      const end = Date.now() + timeout;
      do { if (await js(code)) return true; await delay(80); } while (Date.now() < end);
      return false;
    };
    const q = JSON.stringify;
    const configs = [];
    for (const [width, height] of [[1366, 768], [1920, 1080]])
      for (const lang of ['ru', 'en'])
        for (const theme of ['default', 'newyear-2027']) configs.push({ width, height, lang, theme });
    let examined = 0;
    for (const { width, height, lang, theme } of configs) {
      const label = [width + 'x' + height, lang, theme].join('-');
      await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
      const init = await send('Page.addScriptToEvaluateOnNewDocument', { source:
        "if (location.hostname === 'localhost') { localStorage.clear(); localStorage.setItem('bs_theme', " + q(theme)
        + "); localStorage.setItem('bs_lang', " + q(lang) + "); localStorage.setItem('bs_portal_lang', " + q(lang)
        + "); localStorage.setItem('bs_theme_fx','off'); }" });
      let first = true;
      for (const [route, selector, texts] of routeChecks) {
        current = label + ' #' + route;
        if (first) {
          await send('Page.navigate', { url: 'http://localhost:' + admin + '/?p6=' + label + '#' + route });
          assert(await until("location.search === '?p6=" + label + "' && document.readyState === 'complete'", 30000), current);
          first = false;
        } else {
          await js('location.hash = ' + q('#' + route));
        }
        if (route === 'server/stash') {
          assert(await until("Array.from(document.querySelector('#aStashAccount').options).some(o => o.value==='P6StashQA')"), current + ' test account');
          await js("document.querySelector('#aStashAccount').value='P6StashQA';document.querySelector('#aStashAccount').dispatchEvent(new Event('change'))");
          assert(await until("!document.querySelector('#btnAStashOrganise').disabled && document.querySelector('#aStashTableBody [data-stash-remove]:disabled')"), current + ' stash loaded');
          const dialog = async (selector, commit, pattern) => {
            await js('document.querySelector(' + q(selector) + ').click()');
            assert(await until("document.querySelector('dialog[open] #bsConfirmMsg')?.textContent.includes('P6StashQA')"), current + ' preview ' + selector);
            const msg = await js("document.querySelector('#bsConfirmMsg').textContent");
            assert(pattern.test(msg) && (lang !== 'en' || !/[\u0400-\u04ff]/.test(msg)), current + ' prompt ' + msg);
            await js("document.querySelector('#bsConfirm" + (commit ? "Ok" : "Cancel") + "').click()");
            assert(await until("!document.querySelector('#btnAStashOrganise').disabled"), current + ' completed ' + selector);
          };
          await dialog('#btnAStashOrganise', true, /Dump/);
          assert(await js("document.querySelectorAll('#aStashTableBody .stash-folder').length === 9 && !document.querySelector('#btnAStashUndo').disabled"), current + ' nine folders');
          await dialog('#btnAStashUndo', true, /прогресс|progress/i);
          assert(await js("document.querySelectorAll('#aStashTableBody .stash-folder').length === 0 && document.querySelector('#btnAStashUndo').disabled"), current + ' undo');
          await dialog('#aStashTableBody [data-stash-remove]:enabled', false, /удалить|delete/i);
        }
        if (route === 'cosmetics/collection' || route === 'cosmetics/pets')
          assert(await until("studioNav.canBaseline('cosmetics')"), current + ' cosmetics loaded');
        if (route === 'leagues') {
          assert(await until("document.querySelector('[data-lg-tile=mercenary]')?.getClientRects().length"), current + ' mercenary tile');
          await js("document.querySelector('[data-lg-tile=mercenary]').click()");
          assert(await until("document.querySelector('[data-lg-inner=trarthus]')?.getClientRects().length"), current + ' Trarthus');
          await js("document.querySelector('[data-lg-inner=trarthus]').click()");
        }
        if (selector === '#ePrEnabled') {
          assert(await until("document.querySelector('#eSubWellRolled')?.onclick != null && excitingLoaded"), current);
          await js("document.querySelector('#eSubWellRolled').click()");
        }
        if (selector === '#eEmpEnabled') {
          assert(await until("document.querySelector('#eSubExciting')?.getClientRects().length && document.querySelector('#eSubExciting').onclick != null"), current);
          await js("document.querySelector('#eSubExciting').click()");
        }
        const ready = await until('(() => {' +
          'const el = document.querySelector(' + q(selector) + '); if (!el) return false;' +
          'for (let p=el.parentElement; p; p=p.parentElement) if (p.tagName==="DETAILS") p.open=true;' +
          'return el.getClientRects().length > 0 && ' + q(texts) + '.every(s=>document.querySelector(s)?.textContent.trim()); })()');
        await delay(140);
        const status = await js('(() => {const d=document.documentElement, e=document.querySelector(' + q(selector) + ');' +
          'return {hash:location.hash, lang:d.lang, theme:d.dataset.theme, w:innerWidth, h:innerHeight, scroll:d.scrollWidth,' +
          'exists:!!e, labels:' + q(texts) + '.map(s=>document.querySelector(s)?.textContent.trim()||""), ' +
          'x:e?.getBoundingClientRect().left, right:e?.getBoundingClientRect().right};})()');
        const ok = ready && status.lang === lang && status.theme === theme && status.w === width && status.h === height &&
          status.scroll <= width + 1 && status.x >= -1 && status.right <= width + 1 &&
          !(lang === 'en' && status.labels.some(t => /[\u0400-\u04ff]/.test(t)));
        if (!ok) problems.push(current + ' ' + JSON.stringify(status).slice(0, 460));
        if (ready && route === 'cosmetics/collection' && !(await js("document.querySelector('#cModelDefault').options.length===8 && document.querySelector('#cModelDefault').options[1].value==='0'")))
          problems.push(current + ' missing model choices');
        if (ready && route === 'qol/qol' && !(await js("document.querySelector('#qolRescueRing3').checked && !document.querySelector('#qolCounter').checked")))
          problems.push(current + ' default QoL settings');
        if (ready && !(await js('(' + checkPlayerDrafts.toString() + ')(' + q(route) + ',' + q(selector) + ')')))
          problems.push(current + ' player options draft round trip');
        if (ready && selector === '#btnSimSmartId') {
          await js("document.querySelector('#btnSimSmartId').click()");
          if (!await until("document.querySelector('#lootSiResult strong')?.textContent.includes('/500)')", 12000)
              || lang === 'en' && await js("/[\\u0400-\\u04ff]/.test(document.querySelector('#lootSiResult').textContent)"))
            problems.push(current + ' Smart ID simulation did not render 500 samples');
        }
        if (ready && route === 'content' && await js("document.querySelectorAll('#iFragmentRows li').length") !== 9)
          problems.push(current + ' missing fragment rows');
        if (ready && route === 'combat/flasks' && !(await until("document.querySelector('#v1410')?.textContent.includes(" +
          q(lang === 'ru' ? 'Заряды за убийство' : 'Charges on kill') + ")"))) problems.push(current + ' missing kill charges');
        if (ready && route === 'server/compatibility') {
          assert(await until("document.querySelector('#panelCore [data-core=mods]')?.onclick != null"), current);
          await js("document.querySelector('#panelCore [data-core=mods]').click()");
          if (!(await until("document.querySelector('#panelCore [data-mods-list]')?.innerText.includes('le-trade-plus')")))
            problems.push(current + ' missing mod registry');
          const registryText = await js("document.querySelector('#panelCore [data-mods-list]').innerText");
          if (!registryText.includes(lang === 'ru' ? 'ручная публикация недоступна' : 'Manual publishing is blocked while') ||
              (lang === 'en' && /[\u0400-\u04ff]/.test(registryText))) problems.push(current + ' registry translation');
        }
        if (ready && route === 'server/access' && await js("document.querySelector('#aBugAccess').options.length") !== 4)
          problems.push(current + ' missing /bug policies');
        if (ready && route === 'economy/faustus' && !(await js("['PatientRange','PatientSpeed','CatchUpHours','MaxRateAgeDays'].every(f=>document.getElementById('faustus'+f)?.validity.valid)")))
          problems.push(current + ' invalid market controls');
        if ((!ok || (width === 1366 && lang === 'ru' && theme === 'default')) && process.env.BS_P6_SHOTS) {
          await js('document.querySelector(' + q(selector) + ')?.scrollIntoView({block:"center"})');
          await delay(60);
          await shot(label + '-' + route.replaceAll('/', '-') + (selector === '#ePrEnabled' ? '-perfect' : selector === '#btnSimSmartId' ? '-smart' : ''));
        }
        examined++;
      }
      current = label + ' portal';
      await send('Page.navigate', { url: 'http://localhost:' + portal + '/?p6portal=' + label });
      assert(await until("location.search === '?p6portal=" + label + "' && document.readyState === 'complete'", 25000), current);
      // The document load event can precede boot visibility and the asynchronous header.
      const visible = await until("!document.documentElement.classList.contains('bs-booting') && " +
        "document.querySelector('#pReadOnlyBadge')?.innerText.includes(" + q(lang === 'ru' ? 'Только просмотр' : 'View only') +
        ") && document.querySelectorAll('#pTabs [data-ptab]').length > 0 && " +
        "performance.getEntriesByType('resource').some(x => x.name.includes('/api/portal/summary?view=header')) && " +
        "document.body.innerText.length >= 30", 15000);
      if (!visible) await shot(label + '-portal-not-ready');
      assert(visible, current + ' guest header and visible navigation');
      const guest = await js("({lang:document.documentElement.lang,theme:document.documentElement.dataset.theme," +
        "visible:document.body.innerText.length,admin:!!document.querySelector('#aBugAccess,#scRequireLeagueCompletion,#faustusPatientRange,#qolRing3,#cModelEnabled,#v1421Backpack,#dcQuestGems,#v1439Noble,#ePrEnabled,#v1420DropEnabled,#cAddPetRule,#btnSimSmartId,#btnAStashOrganise,#btnAStashUndo'),offline:!!document.querySelector('#pTabs[data-portal-offline]'),w:document.documentElement.scrollWidth})");
      if (guest.lang !== lang || guest.theme !== theme || guest.visible < 30 || guest.admin || guest.offline || guest.w > width + 1)
        problems.push(current + ' ' + JSON.stringify(guest));
      await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: init.identifier });
      console.log('[P6 Chrome] ' + label + ' checked ' + routeChecks.length + ' routes + guest');
      if (problems.length || issues.length) break;
    }
    assert.equal(problems.length + issues.length, 0, [...new Set([...problems, ...issues])].slice(0, 20).join('\n'));
    assert.equal(examined, routeChecks.length * configs.length);
    console.log('[OK] P6 Headless Chrome ' + examined + ' admin views + 8 guest views, RU/EN, default/newyear-2027, 1366x768/1920x1080.');
  } finally {
    if (ws && ws.readyState === WebSocket.OPEN) {
      ws.send(JSON.stringify({ id: 999999, method: 'Browser.close' }));
      await Promise.race([stopped, delay(3500)]);
      ws.close();
    }
    if (chrome.exitCode === null && !chrome.killed) chrome.kill();
    await stopped;
  }
}
main().catch(e => { console.error(e.stack || e); process.exitCode = 1; });
