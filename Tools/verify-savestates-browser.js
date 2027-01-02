'use strict';

// Run with node Tools/verify-savestates-browser.js. Test only static Web files and synthetic API responses.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { spawn } = require('node:child_process');
const { once } = require('node:events');
const { setTimeout: delay } = require('node:timers/promises');

const web = path.resolve(__dirname, '../Web');
const issues = [];
const state = { enabled: false, conflict: false };
const emptyResult = { code: null, names: null, current: null, saved: null, changed: null, risks: null, token: null, backup: null };
const current = { classId: 'Witch', ascendancy: null, level: 70, experience: 2300000, slots: 18, items: 54, currency: 35, gold: 324, tabs: 6 };
let restores = 0;
function fixture(route, request, body) {
  if (route === '/api/auth/status') return { authorized: true };
  if (!route.startsWith('/api/save-states')) return { version: 1, ready: true, config: {}, presets: [], gems: [], items: [] };
  if (request.headers['x-bs-savestates'] !== '1') issues.push('Missing guard header');
  const action = route.split('/')[3];
  if (!action) return state;
  if (request.method !== 'POST') issues.push('Expected POST for ' + action);
  if (action === 'config') {
    state.enabled = body.enabled;
    return state;
  }
  if (body.account !== 'Fixture' || body.league !== 'Test' || body.character !== 'Hero') issues.push('Bad owner');
  if (action === 'list') return { ...emptyResult, names: ['Equipment', 'Unsafe'] };
  if (action === 'capture') return emptyResult;
  if (action === 'diff') {
    const stash = body.kind === 'stash';
    const blocked = body.name === 'Unsafe';
    return { ...emptyResult, current, saved: blocked ? { ...current, items: 55, ascendancy: 'Necromancer' } : current,
      changed: blocked ? ['items', 'stash', 'metadata', 'progress', 'roster', 'counter'] : stash ? ['tabs'] : ['inventory', 'controls'],
      risks: blocked ? ['anti_dupe_character', 'anti_dupe_stash', 'anti_dupe_external'] : [],
      token: blocked ? null : 'synthetic' };
  }
  if (action === 'restore' && body.token === 'synthetic' && body.name === 'Equipment') {
    restores++;
    return { ...emptyResult, backup: 'auto-before-restore-001' };
  }
  issues.push('Unexpected operation ' + action);
  return { ok: false, code: 'invalid_request' };
}

const mime = { '.html': 'text/html; charset=utf-8', '.css': 'text/css', '.js': 'text/javascript; charset=utf-8',
  '.png': 'image/png', '.woff2': 'font/woff2', '.svg': 'image/svg+xml' };
const server = require('node:http').createServer(async (req, res) => {
  const route = new URL(req.url, 'http://127.0.0.1').pathname;
  if (route.startsWith('/api/')) {
    let raw = '';
    for await (const part of req) raw += part;
    res.writeHead(200, { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
    res.end(JSON.stringify({ ok: true, ...fixture(route, req, raw ? JSON.parse(raw) : {}) }));
    return;
  }
  if (route === '/favicon.ico') { res.writeHead(204); res.end(); return; }
  const file = path.resolve(web, route === '/' ? 'index.html' : '.' + route);
  const type = mime[path.extname(file)];
  if (!file.startsWith(web + path.sep) || !type || !fs.existsSync(file)) {
    res.writeHead(404); res.end(); return;
  }
  res.writeHead(200, { 'Content-Type': type });
  res.end(fs.readFileSync(file));
});

async function run() {
  const temp = fs.realpathSync(os.tmpdir());
  const profile = fs.mkdtempSync(path.join(temp, 'bs-state-chrome-'));
  const executable = path.join(process.env.ProgramFiles, 'Google', 'Chrome', 'Application', 'chrome.exe');
  const chrome = spawn(executable, ['--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check',
    '--disable-background-networking', '--disable-sync', '--disable-extensions', '--disable-component-update',
    '--remote-debugging-port=0', '--user-data-dir=' + profile, 'about:blank'], { windowsHide: true, stdio: 'ignore' });
  const stopped = once(chrome, 'exit');
  let send, socket;
  try {
    server.listen(0, '127.0.0.1');
    await once(server, 'listening');
    const origin = 'http://127.0.0.1:' + server.address().port;
    const portFile = path.join(profile, 'DevToolsActivePort');
    for (let n = 0; n < 150 && !fs.existsSync(portFile); n++) await delay(100);
    const port = Number(fs.readFileSync(portFile, 'utf8').split('\n')[0]);
    const pages = await (await fetch('http://127.0.0.1:' + port + '/json/list')).json();
    socket = new WebSocket(pages.find(t => t.type === 'page').webSocketDebuggerUrl);
    await once(socket, 'open');
    const calls = new Map();
    let count = 0;
    socket.onmessage = event => {
      const { id, result, error, method, params } = JSON.parse(event.data);
      if (id && calls.has(id)) {
        calls.get(id)(result, error);
        calls.delete(id);
      } else if (method === 'Runtime.exceptionThrown') issues.push(params.exceptionDetails.exception?.description || params.exceptionDetails.text);
      else if (method === 'Runtime.consoleAPICalled' && params.type === 'error') issues.push('console.error');
      else if (method === 'Network.responseReceived' && params.response.status >= 400) issues.push(params.response.url + ' ' + params.response.status);
      else if (method === 'Network.requestWillBeSent' && /^https?:/.test(params.request.url)
          && new URL(params.request.url).origin !== origin) issues.push('External request ' + params.request.url);
    };
    send = (method, params = {}) => new Promise((resolve, reject) => {
      const id = ++count;
      const timer = setTimeout(() => reject(Error('Timeout ' + method)), 15000);
      calls.set(id, (result, error) => { clearTimeout(timer); if (error) reject(Error(error.message)); else resolve(result); });
      socket.send(JSON.stringify({ id, method, params }));
    });
    const js = async expression => {
      const r = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
      if (r.exceptionDetails) throw Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text);
      return r.result.value;
    };
    const until = async code => {
      for (let n = 0; n < 120; n++) {
        if (await js(code)) return;
        await delay(50);
      }
      throw Error('Timeout ' + code + ' ' + JSON.stringify(issues.slice(0, 2)) + ' ' + await js('document.body.innerText.slice(-300)'));
    };
    for (const domain of ['Page', 'Runtime', 'Network']) await send(domain + '.enable');
    await send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
    const ready = 'document.readyState==="complete" && document.querySelector("#ss-enable:enabled") && !document.querySelector("#v1450").hidden';
    const click = id => js("document.getElementById('" + id + "').click()");
    const set = (id, value) => js("(() => {const el=document.getElementById('ss-" + id + "'); el.value=" + JSON.stringify(value) +
      ";for(const type of ['input','change']) el.dispatchEvent(new Event(type,{bubbles:true}));})()");
    const themes = ['obsidian', 'slate', 'parchment', 'default', 'atlas', 'faridun', 'vaal', 'newyear-2027'];
    let cases = 0;
    for (const [width, height] of [[1366, 768], [1920, 1080]]) {
      await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
      for (const locale of ['ru', 'en']) for (const rail of ['full', 'compact']) for (const theme of themes) {
        const label = [width, locale, rail, theme].join(' ');
        const keys = { bs_lang: locale, bs_admin_tab: 'balance', bs_admin_rail: rail, bs_theme: theme, bs_theme_fx: 'off' };
        const { identifier } = await send('Page.addScriptToEvaluateOnNewDocument', { source:
          'localStorage.clear(); Object.assign(localStorage,' + JSON.stringify(keys) + '); window.wrongFrames=0;' +
          'let framePending=false; const observer=new MutationObserver(()=>{' +
          'if(!framePending) {framePending=true;requestAnimationFrame(()=>{framePending=false;' +
          'if(document.documentElement.classList.contains("bs-booting"))return;' +
          'if(["v1426","v1427","panelGems"].some(id=>document.getElementById(id)?.getClientRects().length))wrongFrames++;' +
          'if(document.querySelector("#ss-enable:enabled"))observer.disconnect();});}});' +
          'observer.observe(document,{subtree:true,childList:true,attributes:true});' });
        const url = origin + '/?case=' + cases + '#server/backups/save-states';
        await send('Page.navigate', { url });
        await until('location.href===' + JSON.stringify(url) + ' && ' + ready);
        if (!cases) {
          assert(await js('document.querySelector(".ss-work").hidden'));
          await click('ss-enable');
          await until('!document.querySelector(".ss-work").hidden');
        }
        assert.equal(await js('[document.documentElement.lang,document.documentElement.dataset.rail,document.documentElement.dataset.theme].join(" ")'),
          locale + ' ' + rail + ' ' + theme, label);
        assert.equal(await js('wrongFrames'), 0, label);
        await set('account', 'Fixture');
        await set('character', 'Hero');
        await set('league', 'Test');
        if (rail === 'compact') await set('kind', 'stash');
        await click('ss-list');
        await until('document.getElementById("ss-saved").options.length===3');
        await set('saved', 'Unsafe');
        await click('ss-diff');
        await until('document.querySelector(".ss-output")?.innerText.includes("anti_dupe_external")');
        assert(await js('document.getElementById("ss-restore").hidden && document.querySelectorAll(".ss-changed").length===2'), label);
        const table = await js('document.querySelector("#v1450 tbody").innerText');
        for (const term of locale === 'en' ? ['Witch', 'Necromancer', 'None'] : ['Ведьма', 'Некромант', 'Нет'])
          assert(table.includes(term), label + ' ' + term);
        await set('saved', 'Equipment');
        await click('ss-diff');
        await until('document.querySelector("#ss-restore:enabled:not([hidden])")');
        await until('document.querySelector("#v1450 img")?.naturalWidth');
        assert(await js('document.querySelectorAll("#v1450 tbody tr").length===9 && document.querySelector(".ss-changes").innerText.length>8'), label);
        if (locale === 'en') assert(!/[а-яё]/i.test(await js('document.getElementById("v1450").innerText')), label);
        const overflow = await js('Array.from(document.querySelectorAll("#v1450,.ss-work,.ss-compare,.ss-input,.ss-output,body > main")).filter(el=>el.scrollWidth>el.clientWidth+1).map(el=>[el.className,el.clientWidth,el.scrollWidth])');
        assert.deepEqual(overflow, [], label);
        await js('document.querySelector("#ss-restore").scrollIntoView({block:"center",behavior:"instant"})');
        assert(await js('document.querySelector("#ss-restore").getBoundingClientRect().bottom<=innerHeight'), label);
        if (process.env.BS_STATES_SHOTS && theme === 'parchment' && rail === 'full') {
          const shot = await send('Page.captureScreenshot', { format: 'png' });
          fs.writeFileSync(path.join(temp, 'bs-states-' + width + '-' + locale + '.png'), Buffer.from(shot.data, 'base64'), { flag: 'wx' });
        }
        if (!cases) {
          await click('langBtn');
          assert(await js('document.getElementById("v1450Title").textContent.includes("Character")'));
          assert(await js('document.querySelector("#v1450 tbody").innerText.includes("Witch")'));
          await click('ss-restore');
          await click('bsConfirmCancel');
          assert.equal(restores, 0);
          await click('ss-restore');
          await click('bsConfirmOk');
          await until('document.querySelector(".ss-status").textContent.includes("auto-before-restore-001")');
          assert.equal(restores, 1);
          assert(await js('document.getElementById("ss-restore").hidden'));
          await set('name', '../no');
          await click('ss-capture');
          assert(await js('document.querySelector(".ss-status").textContent.includes("invalid_name")'));
          await set('name', 'New');
          await click('ss-capture');
          await until('document.getElementById("ss-saved").value==="New"');
          for (const id of ['v1426', 'v1427', 'v1450']) {
            await click(id + 'Btn');
            await until('document.getElementById("' + id + '").getClientRects().length');
          }
          const before = await js('performance.timeOrigin');
          await send('Page.reload');
          await until('performance.timeOrigin!==' + before + ' && ' + ready);
          assert.equal(await js('wrongFrames'), 0, label + ' reload');
          assert(await js('document.getElementById("ss-restore").hidden && !document.getElementById("ss-account").value'));
        } else {
          await set('character', 'Other');
          assert(await js('document.getElementById("ss-restore").hidden && !document.querySelector(".ss-output table")'), label);
        }
        await send('Page.removeScriptToEvaluateOnNewDocument', { identifier });
        assert.deepEqual(issues, [], label);
        cases++;
      }
    }
    state.conflict = true;
    await click('ss-refresh');
    await until('document.querySelector(".ss-status").textContent.includes("statecontrol") && document.querySelector(".ss-work").hidden');
    assert.deepEqual(issues, []);
    console.log('Save states Chrome OK: ' + cases + ' layouts, RU/EN, 8 themes, 2 rail modes, no console, HTTP or external request errors');
  } finally {
    if (send && socket.readyState === WebSocket.OPEN) await send('Browser.close').catch(() => {});
    socket?.close();
    server.close();
    if (chrome.exitCode === null) chrome.kill();
    await stopped;
    assert(path.dirname(profile) === temp && path.basename(profile).startsWith('bs-state-chrome-'));
    fs.rmSync(profile, { recursive: true, maxRetries: 12, retryDelay: 150 });
  }
}
run().catch(e => { console.error(e); process.exitCode = 1; });
