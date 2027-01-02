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


// These tests only run on the two loopback listeners created by StudioChecks.
async function p62cAdmin({ js, until, send, width, height, lang, theme, label }) {
  const q = JSON.stringify;
  const need = async (expr, name, timeout = 10000) => {
    if (await until(expr, timeout)) return;
    const context = await js(`({
      hash: location.hash, view: studioNav.currentView(), focus: document.activeElement?.id,
      dialogs: document.querySelectorAll('dialog[open]').length, alert: document.querySelector('[role=alert]:not(.hidden)')?.textContent?.slice(0,70),
      mirage: [mirageLoaded, mirageBusy, mirageData?.wishes?.length, studioNav.dirty('mirage')],
      market: [$('faustusMarketStatus')?.dataset.marketStatus, $('v1444Market')?.dataset.marketStatus],
      loot: [lootLoaded, lootConfig?.global?.quantity, lootItemDrafts.size, lootNeedsRead]
    })`);
    throw Error(label + ' ' + name + ' ' + JSON.stringify(context));
  };
  const visible = selector => '!!document.querySelector(' + q(selector) + ')?.getClientRects().length';
  const visit = async (route, selector, condition = 'true') => {
    await js('location.hash=' + q('#' + route));
    await need(visible(selector) + ' && (' + condition + ')', '#' + route + ' ' + selector, 18000);
  };
  const click = async (selector, center = true) => {
    await need(visible(selector), selector);
    const rect = await js('((s,center)=>{const e=document.querySelector(s);' +
      'if(center)e.scrollIntoView({block:"center",behavior:"instant"});' +
      'const r=e.getBoundingClientRect(),x=r.x+r.width/2,y=r.y+r.height/2;' +
      'return {x,y,left:r.left,right:r.right,top:r.top,bottom:r.bottom,w:innerWidth,h:innerHeight,' +
      'hit:e.contains(document.elementFromPoint(x,y))&&!e.disabled}})(' + q(selector) + ',' + center + ')');
    assert(rect.hit && rect.left >= 0 && rect.right <= rect.w && rect.top >= 0 && rect.bottom <= rect.h,
      label + ' unreachable ' + selector + ' ' + JSON.stringify(rect));
    const { x, y } = rect;
    for (const type of ['mousePressed', 'mouseReleased'])
      await send('Input.dispatchMouseEvent', { type, x, y, button: 'left', clickCount: 1 });
  };
  const fire = (selector, value) => js('((el,v)=>{el.value=v;for(const type of ["input","change"])' +
    'el.dispatchEvent(new Event(type,{bubbles:true}))})(document.querySelector(' + q(selector) + '),' + q(value) + ')');
  const hit = selector => js('document.querySelector(' + q(selector) + ').click()');
  const presets = async (roundTrip = false) => {
    for (const [route, scope] of [['content/mirage','mirage'],['content/cadiro','cadiro'],['qol/skip','skipcampaign']]) {
      const selector = '[data-preset-toggle=' + scope + ']';
      await visit(route, selector);
      await click(selector);
      await need(visible('[data-psaveas=' + scope + ']'), scope + ' menu');
      await delay(120);
      await click('[data-psaveas=' + scope + ']', false);
      await need(visible('#presetModal[open] [data-preset-save-form]') +
        " && document.activeElement?.name==='presetName'", scope + ' Save as', 2400);
      if (roundTrip) {
        const name = 'P62c ' + lang + ' ' + scope;
        const selection = 'selectedPresetByScope[' + q(scope) + ']';
        const list = 'presetsByScope[' + q(scope) + ']';
        const input = '#presetModal [name=presetName]';
        await fire(input, '   ');
        assert(await js("!document.querySelector(" + q(input) + ").checkValidity()"), label + ' blank preset name');
        await fire(input, name);
        await click('#presetModal [data-preset-save-form] button[type=submit]');
        await need("!$('presetModal').open && " + list + '?.some(p=>!p.builtIn&&p.name===' + q(name) + '&&p.id===' + selection + ')',
          scope + ' save and select');
        const created = await js(selection);
        assert(created, scope + ' saved preset id');
        await click(selector);
        await delay(120);
        await click('[data-pdel=' + scope + ']', false);
        await need("$('bsConfirmDialog')?.open && $('bsConfirmDialog').innerText.includes(" + q(name) + ")", scope + ' deletion prompt');
        await click('#bsConfirmOk');
        await need("!$('bsConfirmDialog').open && !" + list + '.some(p=>p.id===' + q(created) + ')', scope + ' removed fixture');
      } else await click('#btnClosePresetModal', false);
      await need("!document.querySelector('#presetModal[open]')", scope + ' close');
    }
  };
  await presets(width === 1366 && theme === 'default');
  if (width === 1366) {
    await send('Emulation.setDeviceMetricsOverride', {width:1610, height:970, deviceScaleFactor:1, mobile:false});
    await presets();
    await send('Emulation.setDeviceMetricsOverride', {width, height, deviceScaleFactor:1, mobile:false});
  }

  // A cosmetic filter can hide .ad-rail while the toggle and grid still work.
  // Exercise the actual hit targets, including the compact and mobile menus.
  await visit('combat/guard', '#v1406');
  assert(await js("!$('studioRail').classList.contains('ad-rail')"), label + ' sidebar class collides with a cosmetic filter');
  await click('#adNavToggle', false);
  await need("document.documentElement.dataset.rail==='compact'", 'collapse sidebar');
  await click('#tabBtnBalance');
  await need(visible('#pageBalance') + " && location.hash.startsWith('#balance')", 'compact sidebar opens Balance');
  await click('#adNavToggle', false);
  await need("document.documentElement.dataset.rail==='full'", 'expand sidebar');
  await click('#tabBtnCombat');
  await need(visible('#pageCombat') + " && location.hash.startsWith('#combat')", 'expanded sidebar opens Combat');
  if (width === 1366) {
    await send('Emulation.setDeviceMetricsOverride', {width:390, height:844, deviceScaleFactor:1, mobile:false});
    await need("document.documentElement.dataset.rail==='mobile' && !$('studioRail').getClientRects().length", 'drawer initially hidden');
    await click('#adNavToggle', false);
    await click('#tabBtnContent');
    await need(visible('#pageContent') + " && !$('studioRail').getClientRects().length && !document.querySelector('main').inert",
      'mobile selection closes the drawer and releases the editor');
    await send('Emulation.setDeviceMetricsOverride', {width, height, deviceScaleFactor:1, mobile:false});
    await need(visible('#studioRail') + " && document.documentElement.dataset.rail==='full'", 'restore desktop sidebar');
  }

  await visit('content/mirage', '#mirageMinAreaLevel', 'mirageLoaded && mirageData.wishes.length===49');
  await fire('#mirageMinAreaLevel', 77);
  await fire('#mirageSigilWeightBonusPct', 50);
  await need("studioNav.dirty('mirage') && $('mrKpiWishes').textContent==='49 / 49 / 47' && $('mrWishesBody').textContent.includes('100 ')", 'Mirage level and resonance');
  await visit('leagues', '[data-lg-tile=faridun]');
  await hit('[data-lg-tile=faridun]');
  await need(visible('[data-lg-inner=mirage]'), 'Faridun subtab');
  await hit('[data-lg-inner=mirage]');
  const mirror = '[data-sync-domain=mirage][data-sync-field=minAreaLevel]';
  await need(visible(mirror) + ' && document.querySelector(' + q(mirror) + ').value==="77"', 'main to mirror');
  await fire(mirror, 81);
  await hit('.lg-mirage-mirror [data-lg-jump=mirage]');
  await need(visible('#mirageMinAreaLevel') + " && $('mirageMinAreaLevel').value==='81' && studioNav.dirty('mirage') && !$('mirageSave').disabled", 'mirror to main');
  await hit('#mirageRefresh');
  await need(visible('#bsConfirmCancel'), 'confirm dirty refresh');
  await hit('#bsConfirmCancel');
  assert.equal(await js("$('mirageMinAreaLevel').value"), '81');
  await js("window.p62Toasts=[];window.p62OldToast=toast;toast=(s,...args)=>{p62Toasts.push(String(s));p62OldToast(s,...args)};" +
    "window.p62Fetch=window.fetch;window.fetch=(u,o)=>String(u).endsWith('/api/restored/mirage/config')&&o?.method==='POST'?Promise.reject(new TypeError('offline')):p62Fetch(u,o)");
  try {
    await hit('#mirageSave');
    await need("p62Toasts.length>0&&!mirageBusy&&!$('mirageSave').disabled&&studioNav.dirty('mirage')", 'retry after outage');
    const messages = await js('p62Toasts');
    assert(messages.length === 1 && !messages[0].includes('Save failed') && /[\u0400-\u04ff]/.test(messages[0]) === (lang === 'ru'),
      label + ' Mirage failure ' + JSON.stringify(messages));
  } finally { await js('window.fetch=p62Fetch;toast=p62OldToast'); }
  await js("studioNav.discard('mirage')");
  await need("!studioNav.dirty('mirage')", 'discard Mirage');
  if (theme === 'default') await p62dEditor({ js, send, need, fire, click, label, theme });
  await visit('content/cadiro','#cfPriceMultiplier','cadiroLoaded');
  await fire('#cfPriceMultiplier', 20);
  await fire('#cfTierP_T0', 4500000);
  await need("$('cfTierEff_T0').textContent.replace(/[^0-9]/g,'')==='50000000' && $('cfCurrencyPrices').rows.length>0", 'Cadiro cap');
  if (!(await js("$('cfCadiroEnabled').checked"))) await hit('#cfCadiroEnabled');
  for (let i=0; i<6; i++) await fire('#cfTierW_T' + i, 0);
  await fire('#cfWeightCurrency', 45);
  await need("$('cfPctRegular').textContent==='0%' && $('cfPctCurrency').textContent==='100%' && /^0 \\/ [1-9]/.test($('cfKpiFatedEnabled').textContent)", 'Cadiro pool draft');
  await js("studioNav.discard('cadiro')");
  await need("!studioNav.dirty('cadiro')", 'discard Cadiro');

  await visit('crafting/recombinator', '#v1449Ilvl0', "!$('v1449Compare').disabled");
  await click('#v1449Ilvl0');
  await js("window.p62Input=$('v1449Ilvl0');p62Input.select()");
  for (const text of ['8','4']) {
    await send('Input.insertText', { text });
    assert(await js("document.activeElement===p62Input&&p62Input===$('v1449Ilvl0')"), label + ' lost input focus');
  }
  assert.equal(await js("p62Input.value"), '84');
  await js("window.p62Calls=[];window.fetch=(u,o)=>{if(String(u).startsWith('/api/v14/recombinator?'))p62Calls.push(String(u));return p62Fetch(u,o)}");
  try {
    await fire('#v1449Ilvl1',103);
    await hit('#v1449Compare');
    await delay(150);
    assert(await js("!p62Calls.length&&document.activeElement===$('v1449Ilvl1')&&$('v1449Ilvl1').validity.rangeOverflow"), label + ' invalid level accepted');
    await fire('#v1449Ilvl1',82);
    await hit('#v1449Compare');
    await need("p62Calls.length===1 && /:84:.*\\|\\d+:82:/.test(new URL(p62Calls[0],location.href).searchParams.get('pair'))", 'compare both levels');
  } finally { await js('window.fetch=p62Fetch'); }
  await visit('economy/faustus','#faustusEnabled',"studioNav.canBaseline('faustus')");
  const initial = await js("$('faustusEnabled').checked");
  await hit('#faustusEnabled');
  await need("studioNav.currentView()==='faustus' && studioNav.dirty('faustus') && $('btnUnsavedDiscard').getClientRects().length", 'Faustus unsaved changes');
  await hit('#btnUnsavedDiscard');
  await need(visible('#bsConfirmOk'), 'confirmation before Faustus discard');
  await click('#bsConfirmOk');
  await need("!studioNav.dirty('faustus') && $('faustusEnabled').checked===" + initial, 'Faustus discard');
  const market = id => "$('" + id + "')?.dataset.marketStatus && $('" + id + "').textContent.includes('Standard →')";
  await need(market('faustusMarketStatus'), 'Faustus market and bindings');
  const activeMarket = await js("$('faustusMarketStatus').dataset.marketStatus");
  await visit('economy/rates', '#v1444Market', market('v1444Market'));
  assert.equal(await js("$('v1444Market').dataset.marketStatus"), activeMarket, label + ' rates and Faustus');
  await visit('loot/lootgenerator', '#simRun', "!$('simRun').disabled");
  if (await js("$('simDraft').checked")) await hit('#simDraft');
  await fire('#simRolls', 8);
  await fire('#simSeed', 180);
  await hit('#simRun');
  await need(visible('#simSeries') + " && $('simSeries').textContent.includes(" +
    q(lang === 'ru' ? 'До выдачи на землю' : 'Before ground delivery') +
    ") && $('simSeries').textContent.includes('Perfect Rolls')", 'generator stage and exclusions');
  if (width === 1366 && theme === 'default') await p62cWrites({ js, need, visit, hit, fire, label });
}

// Only called by the isolated StudioChecks process. Exercise real keyboard
// events and a held response so duplicate saves are observable, even locally.
async function p62dEditor({ js, send, need, fire, click, label, theme }) {
  const chord = async letter => {
    for (const type of ['rawKeyDown','keyUp']) {
      await send('Input.dispatchKeyEvent', { type, modifiers: 2, key: letter.toLowerCase(),
        code: 'Key' + letter, windowsVirtualKeyCode: letter.charCodeAt(0) });
    }
  };
  const layout = `(() => {
    const b = el => el.getBoundingClientRect();
    const main = b(document.querySelector('body > main')), bar = b($('studioFooter'));
    return document.querySelectorAll('#studioRail .ad-nav-group').length === 3 &&
      document.querySelectorAll('#studioRail .tab').length === 12 &&
      main.top >= b($('studioHeader')).bottom && main.bottom <= bar.top && bar.bottom <= innerHeight &&
      (!$('bsToastStack')?.childElementCount || b($('bsToastStack')).bottom <= bar.top) &&
      $('adConnection').dataset.state === 'connected' && $('adSub').textContent.trim() &&
      $('mrWishesBody').rows.length === 49 && !!$('adClean').offsetHeight;
  })()`;
  await need(layout, 'three groups, active breadcrumb and dedicated save area');
  for (const id of ['parchment',theme]) {
    await click('#bsThemeBtn', false);
    await need("document.querySelectorAll('#bsThemePopover [data-theme-option]').length===8", 'all themes');
    await click('[data-theme-option="' + id + '"]');
    await need("document.documentElement.dataset.theme==='" + id + "' && localStorage.getItem('bs_theme')==='" + id + "'", 'saved theme');
  }
  await click('[data-mr-filter="spawn"]');
  await need("!$('mirageBlackBaryaChance').getClientRects().length", 'filter down to encounters');
  await chord('K');
  await need("$('studioJump').open && document.activeElement===$('jumpQuery')", 'Ctrl+K');
  await send('Input.insertText', {text:'Black Barya'});
  await need("$('jumpOption0')?.innerText.includes('Black Barya')", 'Mirage search match');
  for (const type of ['rawKeyDown','keyUp'])
    await send('Input.dispatchKeyEvent', {type, key:'Enter', code:'Enter', windowsVirtualKeyCode:13});
  await need("!$('studioJump').open && document.activeElement===$('mirageBlackBaryaChance') && $('mrEditor').dataset.filter==='all'",
    'keyboard search reveals a filtered field');
  const original = await js("$('mirageMinAreaLevel').valueAsNumber");
  const changed = original === 79 ? 78 : 79;
  await fire('#mirageMinAreaLevel', changed);
  await need("studioNav.dirty('mirage') && $('bsUnsavedBar').offsetHeight && !$('adClean').offsetHeight", 'dirty save row');
  await click('#btnUnsavedCompare', false);
  await need("$('adCompare').open && $('adChanges').innerText.includes('" + changed + "')", 'saved vs draft');
  await chord('S');
  await need("$('adCompare').open && studioNav.dirty('mirage') && !mirageBusy", 'modal isolation');
  await click('#adCompareClose', false);
  await js("window.p62Writes=0;window.p62Wait=new Promise(r=>window.p62Finish=r);" +
    "window.fetch=async (url,o)=>{if(o?.method==='POST'&&String(url).endsWith('/api/restored/mirage/config'))" +
    "{p62Writes++;await p62Wait}return p62Fetch(url,o)}");
  try {
    await chord('S');
    await need("p62Writes===1 && $('btnUnsavedSave').disabled", 'one pending Ctrl+S');
    await chord('S');
    await js('p62Finish()');
    await need("!mirageBusy && !studioNav.dirty('mirage') && mirageSaved.minAreaLevel===" + changed, 'Ctrl+S saved once');
    assert.equal(await js('p62Writes'), 1, label + ' duplicate Ctrl+S');
  } finally { await js('p62Finish();window.fetch=p62Fetch'); }
  await fire('#mirageMinAreaLevel', original);
  await need("!$('btnUnsavedSave').disabled && $('btnUnsavedSave').offsetWidth", 'restore enabled');
  await click('#btnUnsavedSave', false);
  await need("!mirageBusy && !studioNav.dirty('mirage') && mirageSaved.minAreaLevel===" + original, 'restore original level');
  await need(layout, 'clean row after save');
}

async function p62cWrites({js, need, visit, hit, fire, label}) {
  const q = JSON.stringify;
  // Hold the first response until the second click. Simulate a lost acknowledgement
  // for Loot after the real stand has applied the batch. The other cases fail before sending.
  const cases = [
    ['qol/skip','skipCampaignLoaded','btnScSave','skipcampaign','scEnabled'],
    ['qol/qol','qolConvenienceLoaded','btnSaveQolConv','qol','qolRing3'],
    ['crafting/synthesis','craftingLoaded','btnSaveCraft','crafting','cSynthEnabled'],
    ['loot/exciting','excitingLoaded','btnSaveExc','exciting','ePrEnabled'],
    ['loot','lootLoaded&&!!lootStamp','btnSaveLoot','loot','lGQty']
  ];
  const chaos = '#lootItemList input[data-li-val="Metadata/Items/Currency/CurrencyRerollRare"]';
  const weight = 'lootConfig.itemWeights?.["Metadata/Items/Currency/CurrencyRerollRare"]';
  for (const [route, ready, button, section, field] of cases) {
    await visit(route,'#'+button,ready);
    if (section==='loot') await hit('#lSubCategories');
    if (section==='exciting') await hit('#eSubWellRolled');
    await need('!!$('+q(field)+')',field);
    const loot = section==='loot';
    const before = await js(loot ? "$('lGQty').valueAsNumber" : '$('+q(field)+').checked');
    let priorWeight;
    if (loot) {
      await fire('#lGQty', 1.5);
      await hit('#btnSaveLoot');
      await need("!studioSaves.busy('btnSaveLoot') && lootConfig.global.quantity===1.5", 'establish Loot baseline');
      await fire('#lGQty', 3.25);
      await hit('#lSubItems');
      await hit('#lootItemCatFilters [data-licat=currency]');
      await fire('#lootItemSearch', 'CurrencyRerollRare');
      await need('!!document.querySelector(' + q(chaos) + ')', 'Chaos Orb catalog');
      priorWeight = await js('document.querySelector(' + q(chaos) + ').valueAsNumber');
      await fire(chaos, 7.75);
      await hit('#btnUnsavedCompare');
      await need("$('adCompare').open && $('adChanges').innerText.includes('Chaos Orb') && $('adChanges').innerText.includes('7.75')",
        'batch comparison includes the item weight');
      await hit('#adCompareClose');
    } else await hit('#'+field);
    const b = '$('+q(button)+')';
    await need('!'+b+'.disabled',button+' enabled');
    await js("window.p62Posted=0;window.p62Applied=0;window.p62Gate=new Promise(r=>window.p62Release=r);" +
      "window.fetch=async (u,o)=>{if(o?.method==='POST'&&String(u)==="+q('/api/'+section+'/save')+"){" +
      "p62Posted++;await p62Gate;"+(loot?"const res=await p62Fetch(u,o);p62Applied=res.status;await res.text();":"")+
      "throw new TypeError('offline')}return p62Fetch(u,o)}");
    try {
      await js(b+'.click();'+b+'.click()');
      await need("p62Posted===1&&"+b+".disabled&&studioSaves.busy("+q(button)+")", button+' pending');
      await js('p62Release()');
      await need('!studioSaves.busy('+q(button)+')&&!'+b+'.disabled',button+' finally');
      assert.equal(await js('p62Posted'),1,label+' duplicate '+button);
      if (loot) assert(await js("p62Applied===200 && !studioNav.dirty('loot') && lootConfig.global.quantity===3.25 && !lootNeedsRead && " + weight + "===7.75"),
        label+' lost receipt did not reconcile');
    } finally { await js('p62Release();window.fetch=p62Fetch'); }
    if (loot) {
      await need('document.querySelector(' + q(chaos) + ')?.valueAsNumber===7.75', 'weight after lost reply');
      await fire(chaos, priorWeight);
      await hit('#lSubCategories');
      const priorRarity = await js("$('lGRar').valueAsNumber");
      await fire('#lGQty', 101);
      await hit('#btnSaveLoot');
      await need("!studioSaves.busy('btnSaveLoot') && lootConfig.global.quantity===101", 'save Q=101');
      await js('loadLoot()');
      await need("['lGQty','lGRar','lGGold','lGMaps'].every(id=>+$(id).max===1000 && $(id).checkValidity()) && " +
        "$('lGQty').valueAsNumber===101 && +document.querySelector('[data-lrange=lGQty]').max===5", 'numeric range after reload');
      await fire('#lGRar', 2.75);
      await hit('#btnSaveLoot');
      await need("!studioSaves.busy('btnSaveLoot') && lootConfig.global.rarity===2.75", 'save rarity with Q=101');
      await js('loadLoot()');
      await need("$('lGQty').valueAsNumber===101 && $('lGRar').valueAsNumber===2.75", 'read Q and rarity');
      await fire('#lGRar', priorRarity);
      await fire('#lGQty',before);
      await hit('#btnSaveLoot');
      await need("!studioSaves.busy('btnSaveLoot')&&!studioNav.dirty('loot')&&lootConfig.global.quantity==="+before+
        ' && lootConfig.global.rarity==='+priorRarity+' && ('+weight+'??1)==='+priorWeight,'restore Loot');
    } else {
      assert.equal(await js('$('+q(field)+').checked'), !before, label + ' failed draft '+field);
      await hit('#'+field);
    }
  }
  // Produce real /api/changes entries on the stand and use the header navigator.
  const load = async area => (await (await fetch('http://localhost:' + admin + '/api/' + area + '/config')).json()).config;
  const save = async (area, config) => {
    const res = await fetch('http://localhost:' + admin + '/api/' + area + '/save', {
      method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(config)
    });
    assert(res.ok && (await res.json()).ok,label+' prepare '+area);
  };
  const pets = await load('cosmetics'), exciting = await load('exciting');
  const p = structuredClone(pets), e = structuredClone(exciting);
  p.pets.enabled = true;
  p.pets.pickupDelaySeconds = 1.25;
  p.pets.profiles[0].range = 85;
  p.pets.profiles[6].range = 25;
  e.specialMods.fractured.enabled = true;
  e.implicits.enabled = e.empowered.enabled = e.extraFractured.enabled = e.perfectRolls.enabled = true;
  try {
    await save('cosmetics',p);
    await save('exciting',e);
    await js("Promise.all([loadCosmetics(),loadExciting()]).then(refreshStudioChanges)");
    for (const [target, selector] of [
      ['PickupDelaySeconds','#cosmSubPets .bs-nav-highlight'],
      ['T0.Range','#cTiersBody [data-pet-row="0"]'],
      ['T6.Range','#cTiersBody [data-pet-row="6"]'],
      ['SpecialMods.Fractured.Enabled','#excSpecialGrid [data-spec-card=fractured]'],
      ['Implicits.Enabled','#excCardImp'],
      ['Empowered.Enabled','#excCardEmp'],
      ['ExtraFractured.Enabled','#excCardExp'],
      ['PerfectRolls.Enabled','#excCardPerfect']
    ]) {
      await js("document.querySelectorAll('.bs-nav-highlight').forEach(n=>n.classList.remove('bs-nav-highlight'))");
      await hit('#hdrModified');
      await need("!!document.querySelector('[data-chg-search]')",'change search '+target);
      await fire('[data-chg-search]',target);
      await need("document.querySelectorAll('.bs-chg-item').length===1",'one link for '+target);
      await hit('.bs-chg-item');
      await need("((e)=>!!e?.getClientRects().length&&(e.matches('.bs-nav-highlight')||!!e.querySelector('.bs-nav-highlight')))(document.querySelector("+
        q(selector)+"))", 'target '+target);
    }
  } finally {
    await save('cosmetics',pets);
    await save('exciting',exciting);
  }
}

async function p62cPortal({js, until, send, lang, label}) {
  const q = JSON.stringify;
  const url = 'http://localhost:' + admin + '/api/restored/mirage/config';
  const saved = (await (await fetch(url)).json()).config;
  const post = async config => {
    const r = await fetch(url,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(config)});
    assert(r.ok && (await r.json()).ok, label + ' temporary server config');
    const version = await (await fetch('http://localhost:' + portal + '/api/portal/patchnotes?lang=' + lang + '&format=version')).json();
    assert(version.snapshotId,label+' version probe');
    return version.snapshotId;
  };
  const pane = name => 'document.querySelector("[data-portal-changes-pane=' + name + ']:not([hidden])")';
  const waitFor = async (name, id, msg) => {
    const root = pane(name);
    assert(await until(root + '?.dataset.snapshot' + (id ? '===' + q(id) : '') +
      ' && !!' + root + '?.querySelector("[data-revision-status]")?.textContent', 12000), label+' '+name+' '+msg);
  };
  const open = async name => {
    const key = name === 'rules' ? 'rules' : '';
    await js('document.querySelector(' + q('[data-portal-v14-subtabs=patchnotes] [data-portal-v14-sub="'+key+'"]') + ').click()');
  };
  const setSearch = async selector => js('((e)=>{e.focus();e.value="Mirage";e.dispatchEvent(new Event("input",{bubbles:true}));e.setSelectionRange(2,4)})(document.querySelector('+q(selector)+'))');
  const verifySearch = async (selector, focused = false) => {
    const field = 'document.querySelector(' + q(selector) + ')';
    const expected = field + '?.value==="Mirage"' + (focused ? ' && document.activeElement===' + field +
      ' && ' + field + '.selectionStart===2 && ' + field + '.selectionEnd===4' : '');
    assert(await until(expected, 2000), label + ' lost search or focus ' + selector);
  };
  await js("document.querySelector('#pTabs [data-ptab=home]').click()");
  assert(await until("!!document.querySelector('.pl-home .pl-metrics') && document.querySelectorAll('.pl-metric').length===4"), label + ' overview');
  const state = await js(`(() => {
    const shell = document.querySelector('.pl-home'), picker = document.querySelector('#pLayout');
    const result = [picker.value];
    for (const key of ['atlas', 'chronicle', 'eclipse']) {
      picker.value = key;
      picker.dispatchEvent(new Event('change', { bubbles: true }));
      if (document.documentElement.dataset.layout !== key || localStorage.bs_portal_layout !== key ||
          shell !== document.querySelector('.pl-home') || document.documentElement.scrollWidth > innerWidth) return [];
      result.push(key);
    }
    return result;
  })()`);
  assert.deepEqual(state, ['eclipse', 'atlas', 'chronicle', 'eclipse'], label + ' persistent layouts, stable overview');
  assert.equal(await js("!!document.querySelector('.pl-hero.pl-league-only')"), !saved.enabled, label + ' dynamic league headline');
  // The centre must remain clickable while :active applies its press effect.
  const point = await js(`(() => {
    const picker = document.querySelector('#pLayout');
    picker.value = 'atlas';
    picker.dispatchEvent(new Event('change', { bubbles: true }));
    const tile = document.querySelector('.pl-point[data-point=more]');
    tile.scrollIntoView({block:'center', behavior:'instant'});
    const r = tile.getBoundingClientRect();
    return {x:r.left + r.width / 2, y:r.top + r.height / 2};
  })()`);
  for (const type of ['mousePressed','mouseReleased']) {
    await send('Input.dispatchMouseEvent', { type, ...point, button:'left', clickCount:1 });
    if (type === 'mousePressed') await delay(100);
  }
  assert(await until("!!document.querySelector('.pl-directory [data-ptab=core]')"), label + ' Atlas centre target');
  await js(`(() => {
    const picker = document.querySelector('#pLayout');
    picker.value = 'eclipse';
    picker.dispatchEvent(new Event('change', { bubbles: true }));
    const jump = document.querySelector('#pFind');
    jump.focus();
    jump.click();
  })()`);
  await send('Input.insertText', { text:lang === 'ru' ? 'Уники' : 'Uniques' });
  for (const type of ['keyDown','keyUp']) {
    await send('Input.dispatchKeyEvent', { type, key:'Enter', code:'Enter', windowsVirtualKeyCode:13, text:type === 'keyDown' ? '\r' : '' });
  }
  assert(await until("document.querySelector('#pTabs')?.dataset.active==='uniques' && !document.querySelector('#studioJump').open"), label + ' Enter accepts a single result');
  // The active tab changes before its catalogue arrives. Exercise the actual cards
  // and let Chrome finish their requests before leaving this view.
  assert(await until("!!document.querySelector('.pl-uniques .pl-unique .pl-star')", 15000), label + ' unique catalogue');
  const galleryReady = await js(`(async () => {
    const cards = [...document.querySelectorAll('.pl-uniques .pl-unique')];
    if (!cards.length || !cards.every(card => card.querySelector('h3')?.textContent.trim()
      && card.querySelector('.bs-sprite > :is(img, svg)'))) return false;
    const images = [...document.querySelectorAll('.pl-unique .bs-sprite > img')];
    if (!images.length || !images.every(img => img.loading === 'lazy' && new URL(img.src).origin === location.origin
      && new URL(img.src).pathname === '/api/portal/icon' && getComputedStyle(img).objectFit === 'contain')) return false;
    for (const img of images) img.loading = 'eager';
    await Promise.all(images.map(img => img.decode()));
    const star = cards[0].querySelector('.pl-star');
    const initial = star.getAttribute('aria-pressed');
    star.click();
    const changed = initial !== star.getAttribute('aria-pressed');
    star.click();
    return changed && star.getAttribute('aria-pressed') === initial &&
      images.every(img => img.isConnected && img.naturalWidth > 0 && img.naturalHeight > 0);
  })()`);
  assert(galleryReady, label + ' local unique sprites and favourite round trip');
  await js("document.querySelector('#pTabs [data-ptab=patchnotes]').click()");
  await waitFor('patchnotes', null, 'initial');
  const original = await js(pane('patchnotes')+'.dataset.snapshot');
  try {
    if (!await js("!!document.querySelector('[data-pn-search]')")) {
      const first = await post({...saved,enabled:true,rewardMultiplier:1.25});
      await js('window.dispatchEvent(new Event("focus"))');
      await waitFor('patchnotes',first,'first non-empty revision');
    }
    await setSearch('[data-pn-search]');
    const a = await post({...saved,enabled:true,rewardMultiplier:2.25});
    assert.notEqual(a, original);
    await js('window.dispatchEvent(new Event("focus"))');
    await waitFor('patchnotes',a,'focus');
    await verifySearch('[data-pn-search]', true);
    await open('rules');
    await waitFor('rules',a,'enter');
    await js('history.back()');
    await waitFor('patchnotes',a,'browser back');
    await verifySearch('[data-pn-search]');
    await js('history.forward()');
    await waitFor('rules',a,'browser forward');
    assert(await js("!!document.querySelector('[data-rules-market]')?.textContent.trim()"), label+' missing market status');
    await setSearch('#v1402Query');
    await delay(360);
    const b = await post({...saved,enabled:true,rewardMultiplier:3.25});
    await js('window.dispatchEvent(new Event("focus"))');
    await waitFor('rules',b,'focus');
    await verifySearch('#v1402Query', true);
    await open('patchnotes');
    await waitFor('patchnotes',b,'return');
    await verifySearch('[data-pn-search]');
    const c = await post({...saved,enabled:true,rewardMultiplier:4.25});
    await open('rules');
    await waitFor('rules',c,'cached return');
    await verifySearch('#v1402Query');
    await open('patchnotes');
    await waitFor('patchnotes',c,'remount');
    const d = await post(saved);
    await js("document.querySelector('#pTabs [data-ptab=more]').click()");
    await js("document.querySelector('.pl-directory [data-ptab=core]').click()");
    assert(await until("!document.querySelector('[data-portal-changes-pane=patchnotes]')"),label+' left patchnotes');
    assert(await until("!!document.querySelector('#pContent [data-core=check][aria-pressed=true]')"), label + ' guest compatibility form');
    await js("document.querySelector('[data-ptab=patchnotes]').click()");
    await waitFor('patchnotes',d,'tab resume');
  } finally {
    const end = (await (await fetch(url)).json()).config;
    if (JSON.stringify(end)!==JSON.stringify(saved)) await post(saved);
  }
}

function checkPrivateRecapCard() {
  const host = document.querySelector('#chContent .dr-settings-card');
  if (!host.textContent.includes('/recap')) return false;
  const amount = physical => ({ physical, total: physical, cold: 0, fire: 0, lightning: 0, chaos: 0 });
  const entry = {
    id: 'p63-fixture', character: 'Sentinel', className: 'Witch', characterLevel: 80, league: 'Standard',
    areaName: 'Strand', areaLevel: 80, totalDamageTaken: 73, timestampUtc: '2026-01-01T00:00:00Z',
    timeline: [], defences: {}, killingBlow: { name: 'Monster', sourceKind: 'monster' },
    pro: { incoming: amount(200), taken: amount(60), mitigated: amount(140), dot: amount(10), unknown: 3,
      topAttackers: [{ source: 'SentinelAlpha', hits: 3, damage: 63 }], burstSeconds: 1.25,
      ailments: { scorch: 12, brittle: 250, sap: 5, poisons: 2, poisonDps: 48, debuffs: ['Withered'] } }
  };
  const render = (item, guest) => deathRecapView.list([item], new Set([item.id]), lang, drT(), formatDeathRecapTime, guest);
  if (render(entry, true).textContent.includes('SentinelAlpha') ||
      render({ ...entry, pro: null }, false).textContent.includes('SentinelAlpha')) return false;
  const panel = render(entry, false);
  host.append(panel);
  try {
    const table = panel.querySelector('.dr-detail table');
    const totals = Array.from(table.tBodies[0].rows[5].cells, cell => cell.textContent).slice(1);
    const content = panel.innerText;
    return totals.join('/') === '200/60/140/10' && content.includes('SentinelAlpha') && content.includes('Withered')
      && content.includes(lang === 'ru' ? 'Хрупкость +2,5%' : 'Brittle +2.5%')
      && (lang !== 'en' || !/[\u0400-\u04ff]/.test(content))
      && table.getBoundingClientRect().width > 0 && panel.scrollWidth <= panel.clientWidth + 1;
  } finally {
    panel.remove();
  }
}

async function checkDropPanel({ js, until, shot, label, lang, width }, selector, name) {
  const q = JSON.stringify;
  const host = 'document.querySelector(' + q(selector) + ')';
  await js("document.querySelectorAll('.bs-toast-close').forEach(close => close.click())");
  for (const rail of ['full', 'compact']) {
    await js("if(document.documentElement.dataset.rail !== " + q(rail) + ") $('adNavToggle').click()");
    for (const theme of ['obsidian', 'slate', 'parchment', 'default', 'atlas', 'faridun', 'vaal', 'newyear-2027']) {
      await js('bsTheme.setTheme(' + q(theme) + ',false)');
      const result = await js(`(async () => {
        const e = ${host}, root = document.documentElement;
        e.scrollIntoView({block: 'center', behavior: 'instant'});
        await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
        const b = e.getBoundingClientRect();
        const overflow = [...e.querySelectorAll('label,h3,.exc-param-row,.loot-rule-hint')].find(
          n => n.clientWidth && n.scrollWidth > n.clientWidth + 2);
        return { rail: root.dataset.rail, theme: root.dataset.theme, lang: root.lang,
          left: b.left, right: b.right, width: root.scrollWidth, overflow: overflow?.textContent.slice(0,60),
          extra: e.scrollWidth - e.clientWidth, ru: /[\\u0400-\\u04ff]/.test(e.textContent) };
      })()`);
      assert(result.lang === lang && result.theme === theme && result.rail === rail && result.left >= -1 &&
        result.right <= width + 1 && result.width <= width + 1 && !result.overflow && result.extra < 3 &&
        !(lang === 'en' && result.ru), label + ' ' + name + ' ' + JSON.stringify(result));
      if (width === 1366 && rail === 'full' && theme === (lang === 'ru' ? 'slate' : 'parchment'))
        await shot((name.startsWith('p6') ? '' : 'p66-') + lang + '-' + name);
    }
  }
  await js("$('adNavToggle').click();bsTheme.setTheme('default',false)");
  // A long nested list has lazy images outside Chrome's preload distance.
  // Exercise its scroll range, then verify every requested sprite, including offscreen rows.
  const spriteCount = await js(`(async () => {
    const panel = ${host}, list = panel.querySelector('.td-list');
    const images = [...panel.querySelectorAll('.bs-sprite img')];
    for (const image of images) image.loading = 'eager';
    if (list) {
      const last = list.querySelector('.td-row:last-of-type');
      list.scrollTop = list.scrollHeight;
      await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      const bottom = last.getBoundingClientRect().bottom;
      if (bottom > list.getBoundingClientRect().bottom + 1) throw Error('Last row clipped');
      list.scrollTop = 0;
    }
    return images.length;
  })()`);
  assert(await until(`(() => {const images = [...${host}.querySelectorAll('.bs-sprite img')];
    return images.length > 0 && images.length===${spriteCount} && images.every(i => i.complete && i.naturalWidth > 0);})()`, 12000),
    label + ' ' + name + ' loaded sprites ' + await js(`[...${host}.querySelectorAll('.bs-sprite img')]
      .filter(i=>!i.complete || !i.naturalWidth).slice(0,4).map(i=>i.src).join(', ')`));
}

async function checkFeatureCard(ctx, id, key, change, enabled, neutral) {
  const {js, until, label} = ctx;
  const panel = "$('" + id + "')";
  await js(panel + '.open=true');
  const field = name => panel + ".querySelector('[data-feature-key=" + name + "]')";
  const save = panel + ".querySelector('[data-feature-save]')";
  const ready = field(key) + '?.matches(":enabled")';
  assert(await until(ready, 15000), label + ' ' + id + ' controls');
  assert(await js('!' + field(key) + '.checked && ' + save + '.disabled'), label + ' ' + id + ' neutral');
  await checkDropPanel(ctx, '#' + id, id);
  async function write(data) {
    await js(field(key) + '.click()');
    for (const [name, value] of Object.entries(data)) {
      const el = field(name);
      await js(el + '.value=' + JSON.stringify(value) + ';' + el + ".dispatchEvent(new Event('input',{bubbles:true}))");
    }
    assert(await js('!' + save + '.disabled'), label + ' ' + id + ' dirty');
    await js(save + '.click()');
    assert(await until(ready + ' && ' + save + '.disabled', 10000), label + ' ' + id + ' save ' + await js(panel + '.innerText'));
  }
  await write(enabled);
  await js(panel + ".querySelector('.ir-actions .btn:not(.primary)').click()");
  assert(await until(ready + ' && ' + field(key) + '.checked && ' + field(change) + '.valueAsNumber===' + enabled[change]),
    label + ' ' + id + ' reload');
  await write(neutral);
  assert(await js('!' + field(key) + '.checked'), label + ' ' + id + ' restored');
  await js(panel + '.open=false');
}

async function checkP67(ctx) {
  const {js, until, label} = ctx;
  await js("location.hash='#leagues'");
  assert(await until("$('panelLeagues')?.getClientRects().length && leaguesLoaded"), label + ' leagues');
  await js("switchLeaguesSub('all')");
  assert(await until("$('bsSentinel')?.getClientRects().length"), label + ' Sentinel route');
  await checkFeatureCard(ctx, 'bsSentinel', 'enabled', 'targets', {targets: 4, damagePct: 25, experience: 1.5},
    {targets: 8, damagePct: 0, experience: 1});
  await js("location.hash='#leagues/mercenary/trarthus'");
  assert(await until("$('v1439Exile')?.getClientRects().length", 12000), label + ' exile route');
  await js("v14Mercenaries.ensureLoaded(true)");
  assert(await js("!$('v1439Exile').checked && $('v1439ExileTerm').valueAsNumber===10"), label + ' exile defaults');
  await checkDropPanel(ctx, '#v1439ExileCard', 'p67-exile');
  for (const n of [17, 10]) {
    await js("$('v1439On').click();$('v1439Exile').click();$('v1439ExileTerm').value=" + n +
      ";$('v1439ExileTerm').dispatchEvent(new Event('input',{bubbles:true}))");
    assert(await js("v14Mercenaries.save().then(r=>r.ok)"), label + ' save exile term ' + n);
    await js("v14Mercenaries.ensureLoaded(true)");
    assert(await js("$('v1439ExileTerm').valueAsNumber===" + n + " && $('v1439Exile').checked===" + (n === 17)), label + ' exile reload');
  }
  await js("location.hash='#crafting/recombinator'");
  assert(await until("$('v1449Ilvl0')?.getClientRects().length", 15000), label + ' calculator route');
  await js("$('v1449Era').value='3.18';$('v1449Era').dispatchEvent(new Event('change'))");
  assert(await until("$('v1449Extra0')?.querySelector('select')"), label + ' historical catalog');
  await js("for(const i of [0,1]) { const e=$('v1449Ilvl'+i);e.value=i?86:80;e.dispatchEvent(new Event('change')); } $('v1449Compare').click()");
  assert(await until("v14Recombinator.getState().result?.level===83 && $('v1449Sentinel').getClientRects().length && !$('v1449Region').getClientRects().length"),
    label + ' 80+86 => 83 ' + await js("$('v1449ErrorText').innerText"));
  await checkDropPanel(ctx, '#v1449Sentinel', 'p67-recombination');
  await js("$('v1449Era').value='settlers';$('v1449Era').dispatchEvent(new Event('change'))");
  assert(await until("$('v1449Ilvl0')?.getClientRects().length"), label + ' Settlers catalog');
  assert(await js("!$('v1449Sentinel').getClientRects().length && $('v1449Region').getClientRects().length && !v14Recombinator.getState().result"),
    label + ' independent station view');
  console.log('[P6.7] ' + label + ' Sentinel, exile, 3.18, 8 themes × full/compact, private saves and restore');
}

async function checkP69(ctx) {
  const {js, until, label} = ctx;
  await js("location.hash='#qol/qol'");
  assert(await until("$('bsNamesmith')?.getClientRects().length"), label + ' Namesmith route');
  await checkFeatureCard(ctx, 'bsNamesmith', 'nameRareItems', 'itemChancePct', {itemChancePct: 65}, {itemChancePct: 0});
  assert(await js("['allowItemRename','nameRareMonsters'].every(k=>!$('bsNamesmith').querySelector('[data-feature-key='+k+']').checked)" +
    " && $('bsNamesmith').querySelector('[data-feature-key=monsterChancePct]').valueAsNumber===0"), label + ' independent generators');
  await js("location.hash='#cosmetics/collection'");
  assert(await until("$('bsOutfits')?.getClientRects().length && studioNav.canBaseline('cosmetics')"), label + ' Outfits route');
  await checkFeatureCard(ctx, 'bsOutfits', 'enabled', 'maxOutfitsPerAccount', {maxOutfitsPerAccount: 4}, {maxOutfitsPerAccount: 50});
  console.log('[P6.9] ' + label + ' Namesmith and private outfits, 8 themes × full/compact, save/reload/restore');
}

async function checkOwner(ctx, pin, last) {
  const {js, until, label, lang} = ctx;
  const el = key => "document.querySelector('[data-outfit=" + key + "]')";
  const count = "document.querySelectorAll('.outfit-list [data-outfit=preview]').length";
  const expect = async (expression, what) => assert(await until(expression, 12000), label + ' ' + what +
    ' ' + await js("document.querySelector('.outfit-manager .ir-message')?.textContent"));
  const click = async key => {
    await expect(el(key) + '?.matches(":enabled")', key);
    await js(el(key) + '.click()');
  };
  const confirm = async key => {
    await click(key);
    await expect("document.querySelector('dialog[open] #bsConfirmOk')", key + ' confirmation');
    await js("$('bsConfirmOk').click()");
  };
  await expect("$('bsOutfits')?.getClientRects().length && studioNav.canBaseline('cosmetics')", 'collection');
  await js("$('bsOutfits').open=true");
  if (pin) {
    await expect(el('pin'), 'link code field');
    await js(el('pin') + '.value=' + JSON.stringify(pin));
    await click('link');
  }
  await expect(el('name'), 'linked character');
  await js(el('name') + ".value='Wardrobe'");
  await click('save');
  await expect(count + '===1', 'saved');
  await click('export');
  await expect(el('code') + '?.readOnly', 'explicit export');
  const code = await js(el('code') + '.value');
  assert(code.startsWith('BSO1.'), label + ' code format');
  await click('close');
  assert(await js("!" + el('code') + '.value'), label + ' cleared export');
  await js("document.querySelector('.outfit-code').open=true;" + el('name') + ".value='Second';" + el('code') + '.value=' + JSON.stringify(code));
  await click('import');
  await expect(count + '===2', 'imported');
  await click('preview');
  await expect("document.querySelector('.outfit-details')?.textContent.includes('20')" +
    " && document.querySelector('.outfit-details .bs-sprite img')", 'portal slot and real MTX sprite');
  await confirm('wear');
  await expect("document.querySelector('.outfit-details p')?.textContent.startsWith('" +
    (lang === 'ru' ? 'Надето 0 · Уже надето 2' : 'Applied 0 · Already equipped 2') + "')", 'unchanged');
  await checkDropPanel(ctx, '#bsOutfits', 'p69-linked');
  assert(await js("!JSON.stringify([localStorage,sessionStorage]).includes('BSO1.')"), label + ' transient codes');
  for (const expected of [1, 0]) {
    await confirm('delete');
    await expect(count + '===' + expected, 'delete');
  }
  if (last) {
    await click('unlink');
    await expect(el('pin') + ' && !' + el('name'), 'revoked');
  }
  console.log('[P6.9] ' + label + ' owner session, save, exchange, preview, wear, delete, 8 themes × full/compact');
}

async function checkExcitingDrops(ctx) {
  const { js, until, label, lang } = ctx;
  await js('location.hash="#loot/exciting/exciting"');
  assert(await until("excitingLoaded && $('excDropRules').getClientRects().length && studioNav.canBaseline('exciting')", 14000),
    label + ' P6.6a route');
  const initial = await js("excDropRules.collect()");
  assert.deepEqual(initial, {
    ascendantJewels: { enabled: false, chancePct: 0, maxNodes: 1 },
    empoweredGems: { enabled: false, chancePct: 0, maxOverLevel: 1, maxQuality: 23 },
    jackpot: { enabled: false, fourPct: 0, threePct: 0, twoPct: 0 },
    symbiotic: { enabled: false, bossChancePct: 0, strongboxChancePct: 0 }
  }, label + ' P6.6a neutral settings');
  assert(await js("$('excDropConflict').hidden && $('excDropRules').querySelectorAll('input[type=number]:disabled').length===10"),
    label + ' P6.6a disabled controls');
  const conflict = await js("excDropRules.conflict(true); $('excDropConflict').innerText");
  assert(conflict.includes('excitingitems') && (lang !== 'en' || !/[\u0400-\u04ff]/.test(conflict)), label + ' conflict hint');
  await js("excDropRules.conflict(false);$('excDropRules').querySelectorAll('input[type=checkbox]').forEach(e=>e.click())");
  const setValue = (id, value) => js(`(() => {
    const field = $('exc${id}');
    field.value = ${value};
    field.dispatchEvent(new Event('input', {bubbles:true}));
  })()`);
  await setValue('EmpoweredGemsMaxOverLevel', 2);
  assert(await js("$('excEmpoweredGemsMaxOverLevel').matches(':invalid') && !validNumbers($('excDropRules').querySelectorAll('input[type=number]'),false)"),
    label + ' overlevel safety cap');
  await js("document.querySelector('[data-ereset=excEmpoweredGemsMaxOverLevel]').click()");
  const edits = { AscendantJewelsChancePct: 0.5, AscendantJewelsMaxNodes: 3, EmpoweredGemsChancePct: 100,
    EmpoweredGemsMaxQuality: 30, JackpotFourPct: 0.0109, JackpotThreePct: 1, JackpotTwoPct: 2,
    SymbioticBossChancePct: 3, SymbioticStrongboxChancePct: 4 };
  for (const [id, v] of Object.entries(edits)) await setValue(id, v);
  const draft = await js('excDropRules.collect()');
  assert(Object.values(draft).every(r => r.enabled) && draft.empoweredGems.maxOverLevel === 1 &&
    draft.jackpot.fourPct === 0.0109 && draft.symbiotic.strongboxChancePct === 4 && await js("studioNav.dirty('exciting')"),
    label + ' P6.6a draft and reset');
  await checkDropPanel(ctx, '#excDropRules', 'exciting');
  assert(await js("$('excDropRules').querySelectorAll('.bs-sprite img').length===4"), label + ' four item sprites');
  await js('saveExciting()');
  await js('loadExciting()');
  assert.deepEqual(await js('excDropRules.collect()'), draft, label + ' P6.6a saved and reloaded');
  assert(await js("!studioNav.dirty('exciting')"), label + ' no stale draft');
  await js('fillExcitingInputs({...excitingConfig,...' + JSON.stringify(initial) + '});saveExciting()');
  await js('loadExciting()');
  assert.deepEqual(await js('excDropRules.collect()'), initial, label + ' P6.6a restored');
  console.log('[P6.6a] ' + label + ' Exciting drops, 8 themes × full/compact, save/reload/reset');
}

async function checkTargetedDrops(ctx) {
  const {js, until, label} = ctx;
  const visit = async (route, id) => {
    await js('location.hash=' + JSON.stringify('#' + route));
    const host = "$('" + id + "')";
    assert(await until(host + "?.getClientRects().length && " + host + ".querySelector('[data-td-key]:enabled')", 15000),
      label + ' ' + route + ' load ' + await js(host + '?.innerText.slice(0,120)'));
  };
  const edit = (selector, value) => js(`(() => {
    const el = document.querySelector(${JSON.stringify(selector)});
    el.value = ${JSON.stringify(value)};
    el.dispatchEvent(new Event('input', {bubbles:true}));
  })()`);
  const save = async key => {
    const target = 'document.querySelector("[data-td-save=' + key + ']")';
    assert(await js('!' + target + '.disabled'), label + ' ' + key + ' dirty');
    await js(target + '.click()');
    assert(await until(target + '.disabled && !document.querySelector("[data-td-reload=' + key + ']").disabled', 15000),
      label + ' ' + key + ' save ' + await js(target + '.parentElement.innerText'));
  };
  const config = () => js("apiRequest('/api/admin/targeted-drops').then(r => r.data.config)");
  const toggle = name => js("document.querySelector('[data-td-key=" + name + "Enabled]').click()");
  const chests = '#bsDropBlight .td-list input', boss = '#bsDropBosses .td-list input';
  await visit('loot/monsters', 'bsDropBlight');
  const base = await config();
  assert(!base.blightEnabled && !base.rottingEnabled && !base.bossesEnabled && !base.shippingEnabled &&
    !Object.keys(base.blightMultipliers).length && !Object.keys(base.bossChances).length &&
    [base.rottingChancePct, base.allianceChancePct, base.taleChancePct, base.masterworkChancePct].every(v => v === 0),
    label + ' P6.6b neutral');
  assert(await js("document.querySelectorAll('#bsDropBlight .td-list input:placeholder-shown').length===52"),
    label + ' 52 inherited chest types');
  await edit('#bsDropBlight input[type=search]', 'no-such-chest-106');
  assert(await js("!$('bsDropBlight').querySelector('.td-list .ir-hint').hidden"), label + ' empty chest search');
  await edit('#bsDropBlight input[type=search]', '');
  await toggle('blight');
  await toggle('rotting');
  await edit(chests, '20.001');
  assert(await js("document.querySelector('#bsDropBlight .td-list input').matches(':invalid')"), label + ' chest cap');
  await edit(chests, '0');
  await edit('[data-td-key=rottingChancePct]', '0.42');
  await checkDropPanel(ctx, '#bsDropBlight', 'blight');
  await visit('loot/bosses', 'bsDropBosses');
  assert(await js("document.querySelectorAll('#bsDropBosses .td-row').length===53 && !!$('bsDropBosses').querySelector('.td-row:not(:has(input))')"),
    label + ' boss catalogue and unsupported pairs');
  await toggle('bosses');
  await edit(boss, '0.0605');
  await edit('#bsDropBosses input[type=search]', 'FaridunWildBoss');
  assert(await js("document.querySelectorAll('#bsDropBosses .td-row:not([hidden]) input').length===2"),
    label + ' Faridun pairs');
  await edit('#bsDropBosses input[type=search]', '');
  await checkDropPanel(ctx, '#bsDropBosses', 'bosses');
  await save('bosses');
  const first = await config();
  assert(first.bossesEnabled && Object.values(first.bossChances)[0] === 0.0605 && !first.blightEnabled,
    label + ' isolated boss edit');
  await edit(boss, '0');
  await toggle('bosses');
  await save('bosses');
  await visit('loot/monsters', 'bsDropBlight');
  assert(await js("document.querySelector('#bsDropBlight .td-list input').value==='0' && studioNav.dirty('loot')"),
    label + ' preserve zero and draft across siblings');
  await save('blight');
  const second = await config();
  assert(second.rottingChancePct === 0.42 && Object.values(second.blightMultipliers)[0] === 0,
    label + ' explicit zero replaces shared multiplier');
  await edit(chests, '');
  await edit('[data-td-key=rottingChancePct]', '0');
  await toggle('blight');
  await toggle('rotting');
  await save('blight');
  await visit('leagues/settlers/calculations', 'bsDropShipping');
  assert(await until("$('v1418QuotaDetails')?.getClientRects().length && !$('v1418Retry')", 15000),
    label + ' existing Settlers quota loaded alongside shipping after leaving Loot');
  await toggle('shipping');
  await edit('[data-td-key=allianceChancePct]', '0.315');
  await edit('[data-td-key=taleChancePct]', '0.0109');
  await edit('[data-td-key=masterworkChancePct]', '0.315');
  await checkDropPanel(ctx, '#bsDropShipping', 'shipping');
  await save('shipping');
  const third = await config();
  assert(third.shippingEnabled && third.taleChancePct === 0.0109 && third.allianceChancePct === 0.315 &&
    third.masterworkChancePct === 0.315, label + ' shipping percentages');
  await toggle('shipping');
  for (const key of ['alliance', 'tale', 'masterwork']) await edit('[data-td-key=' + key + 'ChancePct]', '0');
  await save('shipping');
  assert.deepEqual(await config(), base, label + ' targeted rollback');
  console.log('[P6.6b] ' + label + ' Blight, Legacy, Shipping, 8 themes × full/compact, drafts, section writes and restore');
}

async function checkItemRules({ js, until, shot, label, lang, width }) {
  const q = JSON.stringify;
  const views = [
    ['crafting/pools', 'bsClassAffixes'], ['qol/limits', 'bsJewelCaps'],
    ['combat/formulas', 'bsAttributeRates'], ['combat/formulas', 'bsStanding'],
    ['balance/uniques', 'bsAnywhere'], ['balance/uniques', 'bsFoulborn']
  ];
  const visible = selector => 'document.querySelector(' + q(selector) + ')?.getClientRects().length';
  async function verify(selector, key) {
    const required = {bsClassAffixes:1, bsStanding:4, bsJewelCaps:1, bsAnywhere:1, bsFoulborn:3};
    const fields = await js('(() => {const e=document.querySelector('+q(selector)+');return {selects:e.querySelectorAll("select").length,'+
      'broken:e.innerText.includes("[object ") || e.innerText.includes("undefined") || !!e.querySelector(".ir-error:not(:empty)")};})()');
    assert(!fields.broken && fields.selects >= (required[key] || 0),label+' '+key+' selectors '+JSON.stringify(fields));
    for (const rail of ['full', 'compact']) {
      await js("if(document.documentElement.dataset.rail !== " + q(rail) + ")document.querySelector('#adNavToggle').click()");
      for (const theme of ['obsidian','slate','parchment','default','atlas','vaal','faridun','newyear-2027']) {
        await js('bsTheme.setTheme(' + q(theme) + ',false)');
        const status = await js('(async () => {const e=document.querySelector(' + q(selector) + ');' +
          'e.scrollIntoView({block:"center"});await new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r)));' +
          'const d=document.documentElement, b=e.getBoundingClientRect(); return {theme:d.dataset.theme, rail:d.dataset.rail,' +
          'left:b.left,right:b.right,scroll:d.scrollWidth,overflow:e.scrollWidth-e.clientWidth,ru:e.innerText.match(/[\\u0400-\\u04ff][^\\n]{0,50}/)?.[0]};})()');
        assert(status.theme === theme && status.rail === rail && status.left >= -1 && status.right <= width+1 &&
          status.scroll <= width+1 && status.overflow < 3 && !(lang === 'en' && status.ru), label+' '+key+' '+JSON.stringify(status));
        if (width===1366 && rail==='full' && theme===(lang==='ru'?'slate':'parchment')) await shot('p65-'+lang+'-'+key);
      }
    }
    await js("document.querySelector('#adNavToggle').click();bsTheme.setTheme('default',false)");
  }
  // Both profiles are reset before leaving their existing editor. All requests go to the isolated fixture.
  await js('location.hash="#crafting/bench"');
  assert(await until(visible('#cHarvestRecipes [data-lf-mode]'),20000),label+' P6.5b Harvest load');
  const loadedSprites = selector => until('(() => {const images=[...document.querySelectorAll('+
    q(selector+' .bs-sprite img[data-kind=currency]')+')];return images.length===3 && images.every(i=>i.complete && i.naturalWidth>0);})()',12000);
  assert(await js('!document.querySelector("#cHarvestEnabled").checked && '+
    'document.querySelectorAll("#cHarvestRecipes [data-lf-family]:disabled").length===7 && '+
    'document.querySelectorAll("#cHarvestRecipes [data-lf-price]").length===12 && '+
    'document.querySelector("[data-lf-mode]").value==="expanded"'),label+' P6.5b neutral recipe controls');
  const edit = (selector,value) => js('(() => {const e=document.querySelector('+q(selector)+');e.value='+q(value)+
    ';e.dispatchEvent(new Event("input",{bubbles:true}));e.dispatchEvent(new Event("change",{bubbles:true}));})()');
  await js('document.querySelector("#cHarvestEnabled").click();document.querySelectorAll("[data-lf-family]").forEach(e=>e.click())');
  await edit('[data-lf-mode]','literal');
  await edit('[data-lf-price=removeNon]','0');
  assert(await js('(async()=>document.querySelector("[data-lf-price=removeNon]").matches(":invalid") && !(await bsSync.get("crafting").save({silentToast:true})))()'),
    label+' P6.5b zero price refused');
  await js('document.querySelectorAll(".bs-toast-close").forEach(close=>close.click())');
  await edit('#cHarvestCostMult','1.5');
  await edit('[data-lf-price=removeNon]','121');
  assert(await js('document.querySelector("[data-lf-price=removeNon]").nextElementSibling.textContent.endsWith("182") && '+
    'bsSync.get("crafting").getDraft().classicHarvest.literalElemental && bsSync.get("crafting").dirtyCount()>0'),label+' P6.5b quote and dirty state');
  await verify('#cHarvestRecipes','harvest');
  assert(await loadedSprites('#cHarvestRecipes'),label+' P6.5b Lifeforce sprites');
  assert(await js('bsSync.get("crafting").save({silentToast:true})') && await until('bsSync.get("crafting").getSaved().classicHarvest.prices.removeNon===121 && '+
    'bsSync.get("crafting").getSaved().classicHarvest.enableLucky && bsSync.get("crafting").getSaved().classicHarvest.literalElemental && !bsSync.get("crafting").dirtyCount()',15000),
    label+' P6.5b save tagged recipes');
  await js('document.querySelector("[data-lf-reset]").click()');
  assert(await js('document.querySelector("[data-lf-price=removeNon]").value==="15000" && '+
    'document.querySelectorAll("[data-lf-family]:checked").length===7'),label+' P6.5b reset prices only');
  await edit('[data-lf-mode]','expanded');
  await edit('#cHarvestCostMult','1');
  await js('document.querySelectorAll("[data-lf-family]").forEach(e=>e.click());document.querySelector("#cHarvestEnabled").click()');
  assert(await js('bsSync.get("crafting").save({silentToast:true})') && await until('!bsSync.get("crafting").getSaved().classicHarvest.enabled && !bsSync.get("crafting").dirtyCount()',15000),
    label+' P6.5b restore Harvest');
  await js('location.hash="#crafting/currency"');
  assert(await until(visible('#v1432Reroll:enabled'),20000),label+' P6.5b coin load');
  const click = selector => js('document.querySelector('+q(selector)+').click()');
  assert(await js('!document.querySelector("#v1432Reroll").checked'),label+' P6.5b neutral coins');
  const wasEnabled = await js('document.querySelector("#v1432On").checked');
  if (!wasEnabled) await click('#v1432On');
  await click('#v1432Reroll');
  await verify('#v1432SkillCoins','coins');
  assert(await loadedSprites('#v1432SkillCoins'),label+' P6.5b skill coin sprites');
  for (const checked of [true,false]) {
    if(!checked) {
      await click('#v1432Reroll');
      if(!wasEnabled) await click('#v1432On');
    }
    assert(await until('!document.querySelector("#v1432SaveBtn").disabled',5000),label+' P6.5b currency dirty');
    await click('#v1432SaveBtn');
    assert(await until('document.querySelector("#v1432SaveBtn").disabled && !document.querySelector("#v1432Reroll").disabled && '+
      'document.querySelector("#v1432Reroll").checked==='+checked,15000),label+' P6.5b coin save '+checked);
  }
  console.log('[P65] '+label+' P6.5b Harvest and Skill Coins save/restore, 8 themes × full/compact');
  for (const [route,id] of views) {
    const host = 'document.getElementById('+q(id)+')';
    await js('location.hash='+q('#'+route));
    assert(await until(visible('#'+id+' summary'),15000), label+' '+id+' route '+await js('location.hash'));
    await js(host+'.open=true');
    assert(await until(visible('#'+id+' [data-ir-enabled]'),18000), label+' '+id+' load '+await js(host+'.innerText.slice(-190)'));
    if(id==='bsFoulborn') assert(await until(visible('#bsFoulborn [data-ir-builder]'),15000), label+' Foulborn context '+await js(host+'.innerText.slice(-220)'));
    const toggle=host+'.querySelector("[data-ir-enabled]")';
    assert(await js('!'+toggle+'.checked && !'+toggle+'.disabled'),label+' '+id+' neutral');
    await js(toggle+'.click()');
    assert(await js('!!bsItemRules.draft(studioNav.currentView())'),label+' '+id+' private draft');
    assert(await js('!bsItemRules.draft(studioNav.currentView()==="crafting"?"uniques":"crafting")'),label+' '+id+' draft scope');
    if (id === 'bsClassAffixes') {
      await js(host+'.querySelector(".ir-fields > button").click()');
      await js('(() => {const e=document.querySelector("#bsClassAffixes [data-value=prefix]");e.value="1";e.dispatchEvent(new Event("input",{bubbles:true}));})()');
      await verify('#'+id,id);
      const save = host+'.querySelector("[data-ir-save]")';
      await js(save+'.click()');
      assert(await until('!bsItemRules.draft("crafting") && '+toggle+'.checked && '+save+'.disabled',12000),
        label+' class save '+await js(host+'.innerText.slice(-180)'));
      await js(host+'.querySelector(".ir-remove").click()');
      await js(toggle+'.click()');
      await js(save+'.click()');
      assert(await until('!bsItemRules.draft("crafting") && !'+toggle+'.checked && '+save+'.disabled',12000),label+' class reset');
    } else {
      await js(toggle+'.click()');
      if (['bsJewelCaps','bsStanding','bsFoulborn'].includes(id)) {
        await js(host+'.querySelector(".ir-fields > button:not([data-ir-builder])").click()');
        assert(await until(visible('#'+id+' .ir-remove')),label+' '+id+' row');
      }
      await verify('#'+id,id);
      await js('bsItemRules.draft(studioNav.currentView())?.discard()');
    }
    if(id!=='bsFoulborn')await js(host+'.open=false');
  }
  assert(await until(visible('#bsFoulborn [data-ir-builder]:enabled'),15000), label+' restored Foulborn context');
  await js('document.querySelector("#bsFoulborn [data-ir-builder]").click()');
  assert(await until(visible('#panelBuilder .ir-builder')+' && '+visible('#panelBuilder .ib-tip .ib-ico-48'),20000),
    label+' seeded context '+await js('location.hash+" "+document.querySelector("#panelBuilder").innerText.slice(-360)'));
  await verify('#panelBuilder .ir-builder','builder');
  await js('(() => {const e=document.querySelector("#panelBuilder [data-seed]");e.value="501";e.dispatchEvent(new Event("input",{bubbles:true}));})()');
  assert(await js('document.querySelector("#panelBuilder [data-save]").disabled'), label+' invalidate previous seed');
  await js('document.querySelector("#panelBuilder [data-seed]").dispatchEvent(new Event("change",{bubbles:true}))');
  assert(await until(visible('#panelBuilder [data-save]:enabled')+' && document.querySelector("#panelBuilder [data-seed]").value==="501"',15000),
    label+' new seeded preview');
  await js('document.querySelector("#bsFoulborn").open=false');
  console.log('[P65] ' + label+' 6 panels + seeded Builder, 8 themes × full/compact');
}

async function checkAnalysisViews({ js, until, shot, label, lang, width }) {
  const views = [
    ['combat/flasks', '#bsAutoFlasks', 'autoFlask'],
    ['qol/qol', '#bsAutoGround', 'magnet'],
    ['players/dropfeed', '#bsAutoUniques', 'uniqueTracker'],
    ['economy/rates', '#bsAutoPrices', 'pickupValue'],
    ['loot/categories', '#bsAutoCurrency', 'currencyBonus'],
    ['loot/favoured', '#bsAutoMaps', 'campaignMaps'],
    ['players/deaths', '#chContent .dr-settings-card'],
    ['loot/filter', '#panelLootFilter .lf-explain'],
    ['loot/lootgenerator', '#currencyShares'],
    ['economy/trade', '#v1443'],
    ['server/compatibility', '#panelCore .bs-ops']
  ];
  const q = JSON.stringify;
  for (const [route, selector, option] of views) {
    const target = 'document.querySelector(' + q(selector) + ')';
    await js('location.hash=' + q('#' + route));
    assert(await until(target + '?.getClientRects().length && ' + target + '.textContent.trim().length', 12000),
      label + ' ' + route + ' did not render ' + selector);
    if (option) {
      await js(target + '.querySelector("summary,.bs-auto-title button").click()');
      const input = target + '.querySelector(' + q('[data-setting="' + option + '"]') + ')';
      assert(await until(input + '?.getClientRects().length'), label + ' load ' + route);
      assert(await js('!' + input + '.checked && !' + input + '.disabled'), label + ' neutral switch ' + option);
      if (option === 'magnet') {
        assert(await js('["noAttrReq","directAutoGold"].every(k=>document.querySelector("[data-setting="+k+"]").disabled)'),
          label + ' blocked attributes and DirectAutoGold');
      }
      await js(input + '.click()');
      assert(await js(input + '.checked'), label + ' local draft ' + option);
      await js(input + '.click()');
    }
    if (route === 'loot/filter') {
      await js(target + '.click()');
      assert(await until("!!document.querySelector('#panelLootFilter .lf-body textarea')"), label + ' filter input');
      await js("document.querySelector('#panelLootFilter .lf-body textarea').value='Show\\n    Continue\\nMinimal';" +
        "document.querySelector('#panelLootFilter .lf-body button.lf-primary').click()");
      assert(await until("document.querySelector('#panelLootFilter .lf-body output')?.textContent.includes(' 2 ')", 18000),
        label + ' dry-run ' + await js("document.querySelector('#panelLootFilter .lf-body output')?.textContent"));
    }
    if (route === 'loot/lootgenerator') {
      await js("document.querySelector('#currencyShares details').open=true; document.querySelector('#currencyShares button').click()");
      assert(await until("document.querySelector('#currencyShares output')?.textContent.includes('W = ')", 12000),
        label + ' shares ' + await js("document.querySelector('#currencyShares output')?.textContent"));
    }
    if (route === 'server/compatibility') {
      await js(target + '.open=true');
      const state = 'document.querySelector(".bs-ops summary").dataset.profiling';
      assert(await until(state + "==='false'"), label + ' profiler must start off');
      for (const expected of ['true', 'false']) {
        await js('document.querySelector(".bs-ops [aria-pressed]").click()');
        assert(await until(state + '===' + q(expected)), label + ' profiler ' + expected);
      }
    }
    for (const theme of ['obsidian', 'slate', 'parchment', 'default']) {
      await js('bsTheme.setTheme(' + q(theme) + ',false)');
      if (route === 'players/deaths') {
        assert(await js('(' + checkPrivateRecapCard.toString() + ')()'), label + ' ' + theme + ' private Death Recap Pro');
      }
      const inspected = route === 'loot/filter' ? "document.querySelector('#panelLootFilter .lf-body')" : target;
      const status = await js('(async () => { const el=' + inspected + ';' +
        'el.scrollIntoView({block:"center"}); await new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r)));' +
        'const rect=el.getBoundingClientRect();return {left:rect.left,right:rect.right,w:document.documentElement.scrollWidth,' +
        'theme:document.documentElement.dataset.theme,ru:el.innerText.match(/[\\u0400-\\u04ff][^\\n]{0,40}/)?.[0]};})()');
      assert(status.w <= width + 1 && status.left >= -1 && status.right <= width + 1 && status.theme === theme
        && !(lang === 'en' && status.ru), label + ' ' + route + ' ' + JSON.stringify(status));
      if (theme === 'slate' && lang === 'ru' && width === 1366) await shot('analysis-' + route.replaceAll('/', '-'));
    }
    if (option) {
      await js(target + '.querySelector("summary,.bs-auto-title button").click()');
    }
  }
}

async function checkStash({ js, until, send, shot, issues }) {
  const selector = key => 'document.querySelector(\'[data-stash="' + key + '"]\')';
  const click = key => js(selector(key) + '.click()');
  const need = async (expr, step) => {
    if (!await until(expr, 15000)) {
      const state = await js("({hash:location.hash,view:document.querySelector('#v1448Card')?.innerText.slice(0,440)})");
      throw Error(step + ' ' + JSON.stringify(state) + ' ' + issues.slice(0, 3));
    }
  };
  let first = true, tested = 0;
  for (const [width, height] of [[1366, 768], [1920, 1080]]) {
    for (const locale of ['en', 'ru']) {
      const tag = width + 'x' + height + '-' + locale;
      await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
      const init = await send('Page.addScriptToEvaluateOnNewDocument', { source:
        "localStorage.setItem('bs_lang'," + JSON.stringify(locale) + ");localStorage.setItem('bs_theme_fx','off');" +
        "localStorage.setItem('bs_admin_tab','balance');localStorage.setItem('bs_admin_rail','full');" +
        "new MutationObserver(()=>{}).observe(document,{subtree:true,attributes:true,childList:true});" +
        "window.p68Flash=0;function frames(){const p=document.querySelector('#pageBalance');" +
        "if(p&&p.offsetWidth&&getComputedStyle(p).visibility==='visible')p68Flash++;requestAnimationFrame(frames)}requestAnimationFrame(frames);" });
      await send('Page.navigate', { url: 'http://localhost:' + admin + '/?p68=' + tag + '#qol/deposit' });
      await need("location.search==='?p68=" + tag + "'&&document.readyState==='complete'&&document.querySelector('#v1448Title')?.offsetWidth", tag);
      if (first) {
        await js("document.querySelector('#v1448Body .v14-tools button')?.click()");
        await need("document.querySelector('#v1448Body select')?.options.length>1", 'owners');
        await js("const e=document.querySelector('#v1448Body select');e.value='0';e.onchange();");
        await js("Array.from(document.querySelectorAll('#v1448Body button')).find(b=>b.textContent==='Request code').click()");
        await need("document.querySelector('#v1448Confirm')", 'request');
        const pin = fs.readFileSync('p68-fixture-pin', 'utf8');
        assert(/^\d{6}$/.test(pin));
        await js("document.querySelector('#v1448Body input[type=password]').value=" + JSON.stringify(pin)
          + ";document.querySelector('#v1448Confirm').click()");
        await need(selector('add-rule'), 'confirm');
        await need(selector('command-enabled') + "?.matches(':enabled')", 'load command defaults');
        assert(await js("document.querySelectorAll('.bs68-commands input').length===10&&!document.querySelector('.bs68-commands input:checked')"),
          'All server switches default off');
        for (const key of ['enabled','enableSort','enableDeposit','enableIdentify','enableMapUpgrade','enablePortal','enableShiftCurrencyTab','includeBackpackRow84'])
          await click('command-' + key);
        await click('command-freePortal');
        assert(await js("document.querySelector('.bs68-paid').hidden&&!" + selector('command-freeIdentify') + '.checked'), 'independent scroll policy');
        await click('command-freePortal');
        await click('save-commands');
        await need(selector('command-enabled') + "?.matches(':enabled:checked')&&document.querySelector('.bs68-command-state.bs68-match')", 'save commands');
        await need(selector('enabled') + "?.matches(':enabled')&&" + selector('item') + "?.options.length===2&&" +
          selector('command-includeBackpackRow84') + "?.checked", 'locked backpack stays private');
        await click('enabled');
        await click('add-rule');
        await click('rule-on');
        await js("const t=" + selector('target') + ";t.value='0';t.onchange()");
        await click('save');
        await need(selector('preview') + "?.matches(':enabled')&&document.querySelector('.bs68-root .badge')?.innerText.includes('1')", 'save rule');
        first = false;
      } else {
        await js("document.querySelectorAll('#v1448Body .v14-tools button')[1].click()");
        await need(selector('preview') + "?.matches(':enabled')", 'load binding');
      }
      await need(selector('command-enabled') + "?.checked&&" + selector('command-enableDeposit') + "?.checked", 'commands after reload');
      await need("document.querySelectorAll('.bs68-commands .bs-sprite img').length===2&&" +
        "[...document.querySelectorAll('.bs68-commands .bs-sprite img')].every(i=>i.naturalWidth>0)", 'local scroll sprites');
      assert(await js("!document.querySelector('.bs68-paid').hidden&&!" + selector('command-freeIdentify') + '.checked&&!' +
        selector('command-freePortal') + '.checked'), 'paid defaults and blocked portal visible');
      await click('preview');
      await need("document.querySelector('.bs68-result')?.innerText.includes('#0')", 'explain route');
      assert(await js("document.querySelector('.bs68-verdict .bs68-match')!=null"), tag + ' rule verdict');
      await need("document.querySelector('.bs68-panel .bs-sprite img')?.naturalWidth>0", 'real item icon');
      for (const rail of ['full', 'compact']) {
        if (rail === 'compact') await js("document.querySelector('#adNavToggle').click()");
        for (const theme of ['obsidian','slate','parchment','default','atlas','vaal','faridun','newyear-2027']) {
          const label = tag + '-' + rail + '-' + theme;
          await js("bsTheme.setTheme(" + JSON.stringify(theme) + ",false);document.querySelector('.bs68-root').scrollIntoView({block:'start'})");
          await js('new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(()=>r(true))))');
          const view = await js(`(()=>{
            const root=document.documentElement, panel=document.querySelector('#v1448Body');
            const controls=[...panel.querySelectorAll('input,button,textarea,select')];
            return {width:innerWidth, height:innerHeight, theme:root.dataset.theme, rail:root.dataset.rail, lang:root.lang,
              flash:p68Flash, hash:location.hash, ru:/[\u0400-\u04ff]/.test(panel.innerText),
              tab:document.body.innerText.includes(root.lang==='ru'?'Тайник и команды':'Stash and commands'),
              wide:[...panel.querySelectorAll('.bs68-rule,.bs68-row,.bs68-panel,.bs68-split,.bs68-choice,.bs68-command-grid')].filter(x=>x.scrollWidth>x.clientWidth+2).map(x=>x.className),
              misplaced:[...panel.querySelectorAll('.bs68-choice')].filter(x=>Math.abs(x.getBoundingClientRect().right -
                x.querySelector('input').getBoundingClientRect().right)>8).length,
              clipped:controls.filter(x=>{const r=x.getBoundingClientRect();return r.left<0||r.right>innerWidth+1||!r.width;}).map(x=>x.dataset.stash||x.tagName),
              dup:[...document.querySelectorAll('[id]')].filter(x=>document.getElementById(x.id)!==x).length};
          })()`);
          assert(view.width === width && view.height === height && view.theme === theme && view.rail === rail
            && view.lang === locale && view.hash === '#qol/deposit' && !view.dup && !view.flash && view.ru === (locale === 'ru')
            && view.tab && !view.wide.length && !view.clipped.length && !view.misplaced, label + ' ' + JSON.stringify(view));
          if (rail === 'full' && ['obsidian','parchment'].includes(theme)) {
            await shot('p68-' + label);
            await js("document.querySelector('.bs68-commands').scrollIntoView({block:'center'})");
            await js('new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(()=>r(true))))');
            await shot('p68-commands-' + label);
          }
          tested++;
        }
      }
      await js("document.querySelector('#adNavToggle').click()");
      await js("document.querySelector('#langBtn').click()");
      await need("document.querySelector('.bs68-result')?.innerText.includes(" +
        JSON.stringify(locale === 'en' ? 'Физическая вкладка' : 'Physical tab') + ")", 'live language change');
      await js("document.querySelector('#langBtn').click()");
      await js("const sel=" + selector('item') + ";sel.selectedIndex=1;sel.onchange()");
      await click('preview');
      await need("document.querySelector('.bs68-result')?.innerText.includes('Keep')", 'Keep explanation');
      await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: init.identifier });
      assert.equal(issues.length, 0, [...new Set(issues)].slice(0, 20).join('\n'));
    }
  }
  await send('Page.reload', {ignoreCache:true});
  await need("document.readyState==='complete'&&document.querySelector('#v1448Title')?.offsetWidth&&!document.querySelector('.bs68-root')", 'reload');
  await js("document.querySelectorAll('#v1448Body .v14-tools button')[1].click()");
  await need(selector('delete') + "?.matches(':enabled')", 'rebind after reload');
  await need(selector('command-enabled') + "?.checked", 'commands persisted after F5');
  await js("[...document.querySelectorAll('.bs68-commands input:checked')].forEach(x=>x.click())");
  await click('save-commands');
  await need(selector('command-enabled') + "?.matches(':enabled')&&!document.querySelector('.bs68-commands input:checked')&&" +
    selector('save-commands') + ".disabled&&!document.querySelector('.bs68-commands .bsu-state-panel--error')", 'restore switches OFF');
  await need(selector('delete') + "?.matches(':enabled')", 'rule editor ready after inventory refresh');
  await click('delete');
  await need("document.querySelector('#bsConfirmOk')?.offsetWidth", 'confirm delete');
  await js("document.querySelector('#bsConfirmOk').click()");
  await need("!document.querySelector('.bs68-rule')&&" + selector('enabled') + "?.checked===false", 'deleted');
  await js("location.hash='#qol/limits'");
  await need("document.querySelector('#v1421Title')?.offsetWidth", 'neighbour');
  assert(await js("!document.querySelector('.bs68-root')"), 'release private view');
  console.log('[OK] P6.8 Headless Chrome ' + tested + ' stash views, 8 themes, RU/EN, full/compact, 1366x768/1920x1080. No console, HTTP or external request errors.');
}

async function main() {
  let ownerPin = process.argv[4] === '--outfits' && process.env.BS_OUTFIT_PIN;
  delete process.env.BS_OUTFIT_PIN;
  assert([admin, portal].every(x => Number.isInteger(x) && x > 1024 && x <= 65535 && x !== 7075 && x !== 7076) && admin !== portal);
  assert(/^balance-studio-verify-[a-f0-9]{32}$/i.test(path.basename(process.cwd())), 'Chrome requires the isolated verification folder');
  const profile = fs.mkdtempSync(path.resolve('chrome-p6-'));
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
    const origins = new Set([admin, portal].map(port => 'http://localhost:' + port));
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
      } else if (method === 'Runtime.consoleAPICalled' && params.type === 'error') {
        issues.push(current + ' console.error');
      } else if (method === 'Network.requestWillBeSent' && /^https?:/.test(params.request.url)) {
        const origin = new URL(params.request.url).origin;
        if (!origins.has(origin)) issues.push(current + ' request outside the test servers: ' + origin);
      } else if (method === 'Network.responseReceived' && (params.response.status >= 500 ||
        ((/ P6\.[6789]/.test(current) || process.argv[4] === '--polish') && params.response.status >= 400) ||
          (current.endsWith(' P6.5') && params.response.status >= 400 && /\/api\/(admin\/item-rules|builder|crafting|v14\/currency)\b/.test(params.response.url)))) {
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
    if (process.argv[4] === '--polish') {
      const panels = [
        ['qol/qol', ['qolSuppressShroudWalker', 'qolSuppressTrickster', 'qolFullMapReveal', 'qolCharacterSizeEnabled',
          'qolGroundItemViewMultiplier', 'qolGoldPickupMultiplier', 'qolAutoOpenMapDoors']],
        ['cosmetics/pets', ['cMapFilterEnabled']],
        ['economy/rates', ['v1444PriceByCharacterLevel']],
        ['leagues/mercenary/trarthus', ['v1439LevelGate']],
        ['loot/categories', ['bsRarityEnabled', 'bsCurrencyEffect']],
        ['loot/exciting/wellrolled', ['bsUniqueModifierBiasPct', 'bsBaseDefenceBiasPct']],
        ['leagues/settlers/calculations', ['bsShippingEnabled', 'bsShippingCurrency']],
        ['balance/uniques', ['bsVoices1']],
        ['combat/skills', ['bsCooldownsEnabled', 'bsCastOnCriticalStrike', 'bsCwcMultiplier', 'bsRetaliationMultiplier',
          'bsChainIgnites', 'bsShotgunning', 'bsFireballReturnExplosion', 'bsSentinelOfRadiance', 'bsTrickster']],
        ['cosmetics/collection', ['bsUnlockCurrencyOrbEffects']],
      ];
      const ready = ids => '(' + q(ids) + ').every(id => document.getElementById(id)?.getClientRects().length)';
      const inspect = async (ids, lang, width) => {
        assert(await until(ready(ids), 18000), current + ' missing ' +
          await js(q(ids) + '.filter(id=>!document.getElementById(id)?.getClientRects().length)'));
        const errors = await js('(' + ((ids, lang, width) => {
          const errors = [];
          for (const id of ids) {
            const el = document.getElementById(id);
            const field = el.closest('label') || el.parentElement;
            const text = field.innerText.trim();
            if (document.querySelectorAll('#' + id).length !== 1 || (lang === 'en' && /[\u0400-\u04ff]/.test(text)))
              errors.push(id + ' duplicate or untranslated ' + text);
            el.scrollIntoView({ block: 'center', behavior: 'instant' });
            const rect = el.getBoundingClientRect();
            if (rect.left < -1 || rect.right > width + 1 || rect.bottom <= 0 || rect.top >= innerHeight)
              errors.push(id + ' outside viewport ' + JSON.stringify(rect));
            const group = el.closest('.ad-option-group');
            if (group && group.scrollWidth > group.clientWidth + 2) errors.push(id + ' group overflow');
            if (group && lang === 'en' && /[\u0400-\u04ff]/.test(group.innerText)) errors.push(id + ' untranslated group');
          }
          if (document.documentElement.scrollWidth > width + 1) errors.push('document overflow');
          return errors;
        }).toString() + ')(' + [q(ids), q(lang), width].join(',') + ')');
        assert(!errors.length, current + ' ' + errors.join(', '));
      };
      let checked = 0, guests = 0;
      const themes = ['obsidian', 'slate', 'parchment', 'default', 'atlas', 'faridun', 'vaal', 'newyear-2027'];
      for (const [width, height] of [[1366, 768], [1920, 1080]]) for (const lang of ['ru', 'en'])
        for (const theme of themes) {
          const label = [width, height, lang, theme].join('-');
          current = label + ' P6.13';
          await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
          const init = await send('Page.addScriptToEvaluateOnNewDocument', { source:
            "localStorage.setItem('bs_theme'," + q(theme) + ");localStorage.setItem('bs_lang'," + q(lang) +
            ");localStorage.setItem('bs_theme_fx','off');localStorage.setItem('bs_admin_tab','loot');" +
            "window.wrongFirstFrame=false;const bootObserver=new MutationObserver(()=>{" +
            "if(!document.querySelector('#panelLoot')||document.documentElement.classList.contains('bs-booting')) return;" +
            "bootObserver.disconnect(); requestAnimationFrame(()=>{window.wrongFirstFrame=!!document.querySelector('#panelLoot')?.getClientRects().length})" +
            "});if(location.port===" + q(String(admin)) + ")bootObserver.observe(document,{childList:true,subtree:true,attributes:true})" });
          const start = async (port, key, hash) => {
            await send('Page.navigate', { url: 'http://localhost:' + port + '/?' + key + '=' + label + hash });
            assert(await until("location.search===" + q('?' + key + '=' + label) + " && document.readyState==='complete' && " +
              "!document.documentElement.classList.contains('bs-booting') && document.documentElement.lang===" + q(lang) +
              " && document.documentElement.dataset.theme===" + q(theme), 30000), current + ' ' + key);
          };
          await start(admin, 'admin613', '#qol/qol');
          for (const [route, ids] of panels) {
            current = label + ' #' + route;
            if (route !== panels[0][0]) await js('location.hash=' + q('#' + route));
            await inspect(ids, lang, width);
            checked++;
            if (route === 'loot/exciting/wellrolled' && width === 1366 && theme === 'default') {
              const input = "document.getElementById('bsUniqueModifierBiasPct')";
              const save = "document.querySelector('[data-polish-save=bsRollBias]')";
              assert(await until(input + " && !" + input + ".matches(':disabled')"), current + ' loaded');
              for (const value of [47, 0]) {
                await js('(()=>{const el=' + input + ';el.value=' + value +
                  ";for(const e of ['input','change'])el.dispatchEvent(new Event(e,{bubbles:true}))})()");
                assert(await until(save + " && !" + save + ".disabled"), current + ' edited');
                await js(save + '.click()');
                assert(await until("fetch('/api/polish',{cache:'no-store'}).then(r=>r.json()).then(data=>" +
                  "data.ok && data.config.uniqueModifierBiasPct===" + value + " && !" + input +
                  ".matches(':disabled') && " + save + ".disabled)"), current + ' saved ' + value);
              }
            }
            if (route === panels[0][0]) {
              assert(!await js("window.wrongFirstFrame"), current + ' incorrect first panel');
              if (theme === 'default') {
                await js("document.getElementById('langBtn').click()");
                await inspect(ids, lang === 'ru' ? 'en' : 'ru', width);
                await js("document.getElementById('langBtn').click()");
                const before = await js('performance.timeOrigin');
                await send('Page.reload');
                assert(await until("performance.timeOrigin!==" + before + " && document.readyState==='complete' && " +
                  ready(ids), 18000) && !await js('window.wrongFirstFrame'), current + ' reload');
              }
            }
          }
          current = label + ' guest';
          await start(portal, 'guest613', '');
          assert(await until("document.querySelector('#pReadOnlyBadge')?.innerText.includes(" +
            q(lang === 'ru' ? 'Только просмотр' : 'View only') + ") && document.querySelector('#pTabs [data-ptab]') !== null"),
            current + ' read-only header');
          assert(await js("!document.querySelector(" + q('#' + panels.flatMap(p => p[1]).join(',#')) +
            ") && document.documentElement.scrollWidth <= innerWidth + 1"), current + ' private controls or overflow');
          guests++;
          await send('Page.removeScriptToEvaluateOnNewDocument', init);
          assert.equal(issues.length, 0, [...new Set(issues)].slice(0, 10).join('\n'));
        }
      console.log('[OK] P6.13 Chrome ' + checked + ' admin views + ' + guests +
        ' portal views, RU/EN, ' + themes.length + ' themes, 2 viewports, no errors.');
      return;
    }
    if (process.argv[4] === '--stash') {
      current = 'owner P6.8';
      await checkStash({ js, until, send, shot, issues });
      assert.equal(issues.length, 0, [...new Set(issues)].slice(0, 20).join('\n'));
      return;
    }
    const configs = [];
    if (process.argv[4] === '--outfits') {
      assert(ownerPin, 'Missing isolated owner session');
      for (const [width, height] of [[1366, 768], [1920, 1080]]) {
        for (const lang of ['ru', 'en']) {
          const label = width + 'x' + height + '-' + lang;
          current = label + ' P6.9 owner';
          await send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile: false });
          const init = await send('Page.addScriptToEvaluateOnNewDocument', { source:
            "localStorage.clear();localStorage.setItem('bs_lang'," + q(lang) + ");localStorage.setItem('bs_theme_fx','off')" });
          await send('Page.navigate', {url: 'http://localhost:' + admin + '/?p69=' + label + '#cosmetics/collection'});
          assert(await until("location.search === '?p69=" + label + "' && document.readyState === 'complete'", 30000), current);
          await checkOwner({js, until, shot, label, lang, width}, ownerPin, width === 1920 && lang === 'en');
          ownerPin = null;
          await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: init.identifier });
          assert.equal(issues.length, 0, [...new Set(issues)].slice(0, 20).join('\n'));
        }
      }
      return;
    }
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
          const summary = await js("document.querySelector('#panelCore [data-mods-summary]').innerText");
          if (!(lang === 'ru' ? /сопоставлено \d+ из \d+/.test(summary) && summary.includes('Последнее успешное чтение')
            : /matched \d+ of \d+/.test(summary) && summary.includes('Last successful read') && !/[\u0400-\u04ff]/.test(summary)))
            problems.push(current + ' incomplete ID coverage ' + summary);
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
      if (theme === 'default') {
        current = label + ' P6.7';
        await checkP67({ js, until, shot, label, lang, width });
        current = label + ' P6.9';
        await checkP69({ js, until, shot, label, lang, width });
        current = label + ' analysis';
        await checkAnalysisViews({ js, until, shot, label, lang, width });
        current = label + ' P6.6a';
        await checkExcitingDrops({ js, until, shot, label, lang, width });
        current = label + ' P6.6b';
        await checkTargetedDrops({ js, until, shot, label, lang, width });
        current = label + ' P6.5';
        await checkItemRules({ js, until, shot, label, lang, width });
      }
      current = label + ' editor clicks';
      await p62cAdmin({ js, until, send, width, height, lang, theme, label });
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
        "visible:document.body.innerText.length,admin:!!document.querySelector('#aBugAccess,#scRequireLeagueCompletion,#faustusPatientRange,#qolRing3,#cModelEnabled,#v1421Backpack,#dcQuestGems,#v1439Noble,#ePrEnabled,#excDropRules,#v1420DropEnabled,#cAddPetRule,#btnSimSmartId,#btnAStashOrganise,#btnAStashUndo'),offline:!!document.querySelector('#pTabs[data-portal-offline]'),w:document.documentElement.scrollWidth})");
      if (guest.lang !== lang || guest.theme !== theme || guest.visible < 30 || guest.admin || guest.offline || guest.w > width + 1)
        problems.push(current + ' ' + JSON.stringify(guest));
      await p62cPortal({ js, until, send, lang, label });
      await send('Page.removeScriptToEvaluateOnNewDocument', { identifier: init.identifier });
      console.log('[P6 Chrome] ' + label + ' checked ' + routeChecks.length + ' routes + guest');
      if (problems.length || issues.length) break;
    }
    assert.equal(problems.length + issues.length, 0, [...new Set([...problems, ...issues])].slice(0, 20).join('\n'));
    assert.equal(examined, routeChecks.length * configs.length);
    console.log('[OK] P6.2c preset round trips including menus at 1610x970, Mirage draft and outage, Cadiro, Recombinator focus, Faustus, duplicate clicks, receipt, Q=101, change links, portal revision and search.');
    console.log('[OK] P6.2d sidebar, themes, keyboard search, draft comparison, Ctrl+S, Loot batch diff, portal layouts, local sprites, favourites, history and offline requests.');
    console.log('[OK] P6.3 analysis panels, Live Ops start/stop, RU/EN, obsidian/slate/parchment/default, 1366x768/1920x1080.');
    console.log('[OK] P6.4 six automation panels, neutral switches and blocked operations, RU/EN, obsidian/slate/parchment/default, 1366x768/1920x1080.');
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
