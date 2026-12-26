'use strict';

// Static contracts shared by index.html and the classic scripts. No browser, server, or dependencies.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const web = path.join(__dirname, '..', 'Web');
const read = file => fs.readFileSync(path.join(web, file), 'utf8');
const html = read('index.html').replace(/<!--[\s\S]*?-->/g, '');
const values = (text, pattern) => [...text.matchAll(pattern)].map(m => m[1]);
const ids = new Set(values(html, /\bid="([^"]+)"/g));
const files = values(html, /<script\s+src="\/(js\/[^"]+)"/g);
const failures = [];
const check = (ok, reason) => { if (!ok) failures.push(reason); };
const exact = (actual, expected, label) => {
  for (const x of expected) check(actual.includes(x), label + ' missing ' + x);
  for (const x of actual) check(expected.includes(x), label + ' unknown ' + x);
  check(actual.length === expected.length && new Set(actual).size === actual.length, label + ' count or duplicate mismatch');
};
const manifest = JSON.parse(read('../mod.json'));
const settings = JSON.parse(read('../settings.json')).settings;
const overview = read('../README.md');
exact(Object.keys(settings), ['webEditorEnabled','port'], 'Waypoint');
check(manifest.compatibleClientVersions.includes('0.10.0-beta') && settings.webEditorEnabled.description.includes('portal'), 'Waypoint metadata');
check(manifest.author === 'SomaZevyLL' && settings.webEditorEnabled.default === true && settings.port.default === 7075, 'Release author and local editor defaults');
for (const id of ['aDropsEnabled', 'iSysEnabled', 'scEnabled', 'cfCadiroEnabled', 'cfFatedEnabled', 'gValdoEnabled', 'gValdoUseLoot']) {
  const input = html.match(new RegExp('<input[^>]*id="' + id + '"[^>]*>'))?.[0];
  check(input && !/\bchecked\b/i.test(input), id + ' must start unchecked');
}
for (const term of ['SomaZevyLL', 'https://github.com/SomaZevyLL/balance-studio', '2026_11_18_192952_idol_uniques.sql', '## ', '7075', '7076', '38', 'Ctrl+K', '/bs_stats', '/wildwood', '/bs_fast', '/bs_affliction', '/synth_reroll', '/pet', 'world.db', 'Discord'])
  check(overview.includes(term), 'Overview missing ' + term);
check(ids.has('aDropsEnabled') && read('js/tab-gems.js').includes("dropsEnabled: $('aDropsEnabled').checked"), 'Awakened switch');
const pages = ['gems','uniques','idols','loot','gamba','cosmetics','crafting','leagues','difficulty','campaign','challenges','access','core','console','trees'];
const views = { idols: ['idols','affliction','cadiro','laborb'], gems: ['gems','awakened'], loot: ['loot','exciting','lootgenerator'], campaign: ['campaign','skipcampaign','fastcampaign'] };
views.loot.push('filter');
exact(values(html, /data-consub="([^"]+)"/g), ['console','moderation','builder'], 'Admin sub-tabs');
check(html.includes('id="craftSubLabOrb" data-view="laborb"') && !html.includes('data-csub="laborb"'), 'Restored orb');
exact(values(html, /<button\b[^>]*\bdata-tab="([^"]+)"/g), pages, 'header');
exact(values(html, /<section\b[^>]*\bdata-page="([^"]+)"/g), pages, 'pages');
const jsFiles = fs.readdirSync(path.join(web, 'js')).filter(name => name.endsWith('.js') && !['portal.js','labyrinth.js','drop-feed-portal.js','death-recap-portal.js'].includes(name));
exact(files, jsFiles.map(name => 'js/' + name), 'script imports');
const scripts = new Map(files.map(file => [file, read(file)]));
const source = [...scripts.values()].join('\n');
new vm.Script(source, { filename: 'balance-studio.classic.js' }); // Detect duplicate top-level declarations across tabs.
const dynamic = new Set(values(source, /(?:\bid=|\.id\s*=\s*)['"]([\w-]+)['"]/g));
const refs = new Set(values(source, /(?:\$\(|getElementById\()['"]([\w-]+)['"]\)/g));
for (const id of refs) check(ids.has(id) || dynamic.has(id), 'Missing JS target #' + id);
for (const id of values(html, /\b(?:for|aria-controls|aria-labelledby|aria-describedby|form)="([^"]+)"/g)) {
  for (const ref of id.split(/\s+/)) check(ids.has(ref) || dynamic.has(ref), 'Missing HTML target #' + ref);
}
const dictionaries = {};
let translations = 0;
function compareTranslations(name, ru, en) {
  check(ru != null && en != null && typeof ru === typeof en, name + ' type mismatch');
  if (ru == null || en == null) return;
  if (typeof ru === 'object') {
    exact(Object.keys(en), Object.keys(ru), name);
    for (const k of Object.keys(ru)) compareTranslations(name + '.' + k, ru[k], en[k]);
    return;
  }
  if (typeof en === 'string') {
    check(!/[а-яё]/i.test(en), name + ' Russian text in EN');
    check(Boolean(ru.trim()) === Boolean(en.trim()), name + ' empty translation');
  }
  ++translations;
}
for (const [file, body] of scripts) {
  for (const m of body.matchAll(/^const (\w*I18N|CH_T|CON_T|fastCampaignLabels)\s*=\s*(\{[\s\S]*?^\});/gm)) {
    const dict = vm.runInNewContext('(' + m[2] + ')', {}, { filename: file, timeout: 500 });
    dictionaries[m[1]] = dict;
    check(dict.ru && dict.en, m[1] + ' needs ru and en');
    if (dict.ru && dict.en) compareTranslations(m[1], dict.ru, dict.en);
  }
}
// Exercise the same catalog and ranking functions as the browser, without loading game data.
const searchContext = {
  ...dictionaries, leaguesData: null, lang: 'ru', $: () => null,
  MutationObserver: class { observe() {} takeRecords() { return []; } },
  document: {
    querySelector: () => null,
    querySelectorAll: selector => selector === '#studioHeader .tab'
      ? [...html.matchAll(/data-tab="(\w+)" id="(\w+)"/g)].map(([,tab,id]) => ({ id, dataset: { tab } })) : []
  }
};
const jump = vm.runInNewContext(scripts.get('js/quick-search.js') + '\nquickSearch', searchContext);
// Every dictionary referenced by quick-search.js must be globally reachable in a real browser (top-level or window.X).
{
  const qsDicts = scripts.get('js/quick-search.js').match(/for \(const dict of \[([\s\S]*?)\]\)/)?.[1]?.split(',').map(s => s.trim()).filter(Boolean) || [];
  check(qsDicts.length >= 20, 'quick-search.js translateLabels dictionary list');
  const globalCtx = vm.createContext({ window: {}, console });
  for (const [file, body] of scripts) {
    // Verify top-level declarations without executing DOM wiring by tracking declarations outside IIFEs or window.<name> exports.
    for (const name of qsDicts) {
      if (body.includes('window.' + name + ' = ' + name)) globalCtx.window[name] = true;
    }
  }
  const topLevelDecls = new Set();
  for (const [, body] of scripts) {
    let depth = 0;
    for (const line of body.split(/\r?\n/)) {
      const m = line.match(/^(?:const|let|var)\s+(\w+)\b/);
      if (m && depth === 0) topLevelDecls.add(m[1]);
      const stripped = line.replace(/\/\/.*$/, '').replace(/'(?:\\.|[^'\\])*'|"(?:\\.|[^"\\])*"/g, '');
      for (const ch of stripped) { if (ch === '{') depth++; else if (ch === '}') depth--; }
    }
  }
  for (const name of qsDicts) {
    check(topLevelDecls.has(name) || globalCtx.window[name], 'quick-search.js dictionary not globally exposed: ' + name);
  }
}
const groupSource = read('../Server/LeagueStatCatalog.cs');
const seenTargets = new Set();
for (const [route,selector,ru,en,dr,de] of jump.catalog) {
  compareTranslations('Search ' + selector, [ru,dr], [en,de]);
  check(!seenTargets.has(selector), 'Duplicate destination ' + selector);
  seenTargets.add(selector);
  const [tab,view,sub,tree] = route.split('/');
  const page = route === '!' ? html.split('<main')[0] : html.split('data-page="' + tab + '"')[1]?.split('data-page=')[0];
  check(page && (!view || page.includes('data-view="' + view + '"')) &&
    (!sub || page.includes('id="' + sub + '"')) && (!tree || source.includes('data-tree="' + tree + '"')), 'Search route ' + route);
  const group = selector.match(/^\[data-lg-group=(\w+)\]$/);
  if (group) {
    const category = {lgSubBtnMapsCore:'maps_core', lgSubBtnLeagues:'leagues', lgSubBtnEndgame:'endgame'}[sub];
    check(groupSource.includes('new("' + group[1] + '", "' + category + '"') &&
      scripts.get('js/tab-leagues.js').includes('data-lg-group='), 'League destination ' + selector);
  } else if (selector.startsWith('#')) {
    const id = selector.slice(1);
    check(page?.includes('id="' + id + '"') || dynamic.has(id) || source.includes("dcSliderField('" + id + "'"), 'Search destination ' + selector);
  } else {
    const file = { trees: 'trees-canvas', core: 'tab-core', console: 'tab-builder' }[tab];
    const token = selector.slice(1).replace(']', '').replace(/=(\w+)/, '="$1"');
    check((scripts.get('js/' + file + '.js') + scripts.get('js/tab-trees.js')).includes(token), 'Dynamic search destination ' + selector);
  }
}
for (const language of ['ru','en']) {
  searchContext.lang = language;
  const items = jump.build();
  check(jump.results(items, 'ufv,f')[0]?.item.tab === 'gamba', 'Gamba layout');
  check(items.filter(x => x.kind === 'tab').length === 15, 'Search tab count');
  for (const [q,target] of Object.entries({
    'сфера лабиринта':'#labOrbEnabled', 'item builder':'[data-search]', 'конструктор предметов':'[data-search]',
    pity:'#bossEditor', gbnb:'#bossEditor', 'зшен':'#bossEditor', 'босс гарант':'#bossEditor',
    'автокамни':'#qolAutoLevelGems', fdnjrfvyb:'#qolAutoLevelGems', 'камни авто':'#qolAutoLevelGems',
    xfn:'#chatHubCard', 'валюта стак':'#lootFullStackCard', 'жатва':'#cHarvestEnabled', 'рфкмуые':'#cHarvestEnabled',
    'crfhf,t':'#tierCardScarab', 'cvernb':'#drEnabled', cvthnb:'#drEnabled', 'lthmdz':'[data-tree=character]',
    lthtdmz:'[data-tree=character]', lhjg:'#lootGlobalCard', ken:'#lootGlobalCard', rfvyb:'#gemSearch'
  })) {
    const first = jump.results(items,q)[0]?.item.selector;
    check(first === target, 'Search ' + language + ' ' + q + ' returned ' + first + ', expected ' + target);
  }
}
// Catalog keys are English in the data file. Check the Russian translation for every live type and source.
const cosmetics = JSON.parse(fs.readFileSync(path.join(web, '..', 'Data', 'cosmetics.json'), 'utf8').replace(/^\uFEFF/, ''));
const catalogRu = vm.runInNewContext('(' + scripts.get('js/cosmetics-ru.js')
  .match(/^const COSM_CATALOG_RU = (\{[\s\S]*?^\});/m)[1] + ')', {}, { timeout: 500 });
for (const { id, kind, label } of cosmetics.sources) {
  compareTranslations('cosmetics.' + id, catalogRu.sourceNames[id], label);
  check(Boolean(dictionaries.COSM_I18N.en.srcKindMap[kind]), 'Missing cosmetic source kind ' + kind);
}
for (const kind of new Set(['Hideout', ...cosmetics.cosmetics.map(x => x.kind)]))
  compareTranslations('cosmetics.kind.' + kind, catalogRu.itemKindMap[kind], kind);
for (const text of ['Always owned', 'Random / Box']) compareTranslations('cosmetics.' + text, catalogRu.srcLabelMap[text], text);
const generator = scripts.get('js/tab-loot-generator.js');
for (const m of generator.matchAll(/^  const (labels|sources|bosses) = (\{[\s\S]*?^  \});/gm)) {
  const dict = vm.runInNewContext('(' + m[2] + ')', {}, { timeout: 500 });
  dictionaries[m[1]] = dict;
  for (const [key, pair] of Object.entries(dict)) {
    check(Array.isArray(pair) && pair.length === 2 && pair.every(x => typeof x === 'string' && x.trim()), 'Missing pair for ' + key);
    compareTranslations('simulation.' + key, pair[0], pair[1]);
  }
}
for (const name of ['I18N','CORE_I18N','ACCESS_I18N','CH_T','CON_T','MOD_I18N','COSM_I18N','CRAFT_I18N','DC_I18N','LEAGUES_I18N',
                    'SKIP_CAMPAIGN_I18N','fastCampaignLabels','AFF_I18N','CADIRO_I18N','DROP_FEED_I18N','DEATH_RECAP_I18N','labels','sources','bosses'])
  check(Boolean(dictionaries[name]), 'Missing locale dictionary ' + name);
for (const key of values(html, /data-sim-text="([^"]+)"/g))
  check(Boolean(dictionaries.labels?.[key]), 'Missing simulation label ' + key);
check(Object.keys(dictionaries.sources || {}).length === 15, 'Missing loot simulation source');
for (const [group, names] of Object.entries(views)) {
  const section = html.split('data-page="' + group + '"')[1].split('</section>')[0];
  exact(values(section, /data-open="([^"]+)"/g), names, group + ' navigation');
  exact(values(section, /data-view="([^"]+)"/g), names, group + ' panels');
  for (const [, key, label, id] of section.matchAll(/data-open="([^"]+)" data-label="([^"]+)" aria-controls="([^"]+)"/g)) {
    check(['ru', 'en'].every(lang => dictionaries.I18N?.[lang]?.[label]), 'Untranslated view ' + key);
    check(section.includes('id="' + id + '"') && section.split('id="' + id + '"')[1].split('>')[0].includes('data-view="' + key + '"'),
      'Wrong target for ' + key);
  }
}
const portal = read('js/portal.js');
const relics = scripts.get('js/tab-affliction.js');
check(generator.includes('request.afflictionDraft = readAffliction()') && generator.includes('result.afflictionExternal') &&
  generator.includes('s.charms') && generator.includes('s.twwt'), 'Affliction simulation');
const affFields = [...html.split('id="panelAffliction"')[1].split('</section>')[0].matchAll(/<input[^>]*name="(\w+)"/g)]
  .map(([, name]) => ({ name, type: /Rate|Chance|Level|Weight/.test(name) ? 'number' : 'checkbox',
    checked: false, valueAsNumber: name === 'charmDropRate' ? 0.2 : 0 }));
const status = {}, warning = {classList: { toggle(key, hidden) { warning.hidden = hidden; } }};
const affContext = vm.createContext({ lang: 'ru', latestRequest: () => ({}),
  $: id => id === 'affStatus' ? status : id === 'affConflict' ? warning :
    { querySelectorAll: selector => selector.includes('input') ? affFields : [] } });
vm.runInContext(relics, affContext);
for (const locale of ['ru', 'en']) {
  affContext.lang = locale;
  vm.runInContext('afflictionState = {config:{enabled:true},originalActive:true}; applyLangAffliction()', affContext);
  check(!warning.hidden && status.textContent === 'afflictionrelics', 'External conflict ' + locale);
  vm.runInContext('afflictionState.originalActive = false; applyLangAffliction()', affContext);
  check(warning.hidden && status.textContent === dictionaries.AFF_I18N[locale].on, 'Resume ' + locale);
}
const form = affContext.readAffliction();
check(Object.keys(form).length === 27 && form.huntress === false && form.forestChancePct === 0 && form.charmDropRate === .002 && form.twwtDropChance === 0 &&
  form.enableTWWT === false && form.charmTwoModifiers === false && form.enablePrimalist === false && form.enableWarden === false &&
  form.enableWarlock === false && form.allowFreeClassSwitch === false && form.fixOathOfTheMajiBootsSpeed === false &&
  form.roomWeightPrimalist === 0 && form.roomWeightWarden === 0 && form.roomWeightWarlock === 0, 'Affliction units and false/zero');
for (const key of values(html, /data-aff="([^"]+)"/g)) check(dictionaries.AFF_I18N.ru[key], 'Missing Affliction label ' + key);
for (const key of values(html, /data-cf-i18n="([^"]+)"/g)) check(dictionaries.CADIRO_I18N.ru[key], 'Missing Cadiro label ' + key);
const simulation = vm.runInNewContext(generator.replace('return { wire, localize, update,', 'return { payload, wire, localize, update,') +
  '\nlootGenerator', {
    latestRequest: () => ({}), lootLoaded: false, excitingLoaded: false,
    studioNav: { dirty: name => ['awakened', 'affliction'].includes(name) }, readAffliction: () => form, readAwakened: () => ({ dropsEnabled:false }),
    $: id => ({ value: id === 'simSource' ? 'chest' : '', valueAsNumber: 1, checked: includeDraft })
  });
let includeDraft = true;
check(simulation.payload().afflictionDraft === form, 'Forward Affliction draft to simulation');
check(simulation.payload().awakenedDraft.dropsEnabled === false, 'Disabled Awakened draft');
includeDraft = false;
check(!('awakenedDraft' in simulation.payload()), 'Saved Awakened setting');
check(!('afflictionDraft' in simulation.payload()), 'Use persisted Affliction settings without drafts');
const guestHtml = read('portal.html');
const guestIds = values(guestHtml, /\bid="([^"]+)"/g);
check(new Set(guestIds).size === guestIds.length, 'Duplicate portal id');
for (const id of ['pFind','jumpQuery','jumpTitle','jumpClose','studioJump','jumpList'])
  check(guestIds.includes(id) && portal.includes("$('" + id + "')"), 'Portal navigation ' + id);
check(portal.includes("event.code !== 'KeyK'") && portal.includes('portalTabs(lang') && portal.includes('/bs_stats'), 'Guest shortcut');
const core = scripts.get('js/tab-core.js');
check(guestHtml.includes('/js/tab-core.js') && guestHtml.includes('/js/cosmetics-ru.js'), 'Shared portal scripts');
check(portal.includes("['core', d.tabCore") && portal.includes('corePanel(') && scripts.get('js/app.js').includes("corePanel($('panelCore')"), 'Both compatibility mounts');
for (const route of ['overview', 'check-build']) check(core.includes('/api/core-status/' + route), 'Missing ' + route);
for (const verdict of ['works', 'partial', 'missing', 'broken', 'unknown', 'unverified_unique'])
  check(dictionaries.CORE_I18N.ru[verdict], 'Missing verdict ' + verdict);
check(portal.includes('data-player-view') && portal.includes("let activeTab = 'patchnotes'") &&
  !guestIds.includes('pBtnCopyPatch'), 'Guest default and player views');
const pt = vm.runInNewContext('(' + portal.match(/const PT = (\{[\s\S]*?^  \});/m)[1] + ')');
const tracker = portal.slice(portal.indexOf('function collectionProgress'), portal.indexOf('function fetchPortalChallenges'));
check(tracker.includes("get('accounts')") && tracker.includes("get('tracker?view=collection") &&
  tracker.includes("request('/api/portal/cosmetics/'") && tracker.includes('slice((page - 1) * size, page * size)') &&
  !/\b(?:POST|PUT|PATCH|DELETE)\b|\/api\/cosmetics|account\/action|grant|revoke|reset|unlockAll|<form|checkbox/i.test(tracker),
  'Read-only paged MTX tracker');
exact(values(tracker, /<button class="btn" data-(\w+)/g), ['refresh','prev','next'], 'Guest MTX controls');
const progress = vm.runInNewContext('(' + tracker.slice(0, tracker.indexOf('function mountCollection')) + ')');
const counts = progress([{ category:1, saved:true }, { category:2, saved:false }, { category:3, saved:true },
  { category:3, free:true, saved:true }]);
check(counts.map(x => x.saved + '/' + x.total).join() === '2/3,1/1,0/1,1/1', 'Disjoint saved MTX counts');
const tabs = portal.match(/function portalTabs[\s\S]*?^  }/m)[0];
for (const language of ['ru','en']) {
  const menu = vm.runInNewContext(tabs + '\nportalTabs(language)', {
    language, labyrinthMap:()=>{}, data:{}, PT:pt, patchI18N:dictionaries.patchI18N
  });
  check(menu.map(x => x[0]).join() === 'patchnotes,core,challenges,cosmetics,filter,labyrinth,trees,dropfeed,deaths', 'Nine guest tabs');
  check(menu[7][1] === (language === 'ru' ? 'Лента дропа' : 'Drop Feed') &&
    read('portal.html').includes('/js/drop-feed-portal.js') &&
    portal.includes("!url.startsWith('/api/portal/drop-feed')") &&
    ids.has('chSubBtnDropFeed') && html.includes('data-sub="dropfeed"'), 'Drop Feed admin subtab and 8th guest tab ' + language);
  check(menu[8][1] === (language === 'ru' ? 'Разбор смертей' : 'Death Recap') &&
    read('portal.html').includes('/js/death-recap-portal.js') &&
    portal.includes("!url.startsWith('/api/portal/deaths')") &&
    ids.has('chSubBtnDeathRecap') && html.includes('data-sub="deathrecap"'), 'Death Recap admin subtab and 9th guest tab ' + language);
  check(menu[2][1] === (language === 'ru' ? 'Ладдер и достижения' : 'Ladder & Achievements') &&
    dictionaries.I18N[language].tabChallenges === (language === 'ru' ? 'Ладдер и достижения' : 'Ladder & Achievements') &&
    !html.includes('tabBtnPatchnotes') && !html.includes('panelPatchnotes') &&
    read('js/tab-challenges.js').includes("let chSubTab = 'ladder'"), 'Ladder first and 15 admin tabs ' + language);
  check(menu[5][1] === (language === 'ru' ? 'Карта лабиринта' : 'Labyrinth Map') &&
    dictionaries.I18N[language].tabBuilder === (language === 'ru' ? 'Конструктор предметов' : 'Item Builder') &&
    !source.includes('/api/labyrinth') && !portal.includes('/api/builder') && !read('portal.html').includes('tab-builder') &&
    read('portal.html').includes('/js/labyrinth.js') && scripts.get('js/quick-search.js').includes("querySelectorAll('#studioHeader .tab')"),
    'Separated tools and Ctrl+K ' + language);
  check(menu[4][1] === (language === 'ru' ? 'Фильтр лута' : 'Loot Filter') &&
    html.includes('/js/filter.js') && source.includes("filterStudio($('panelLootFilter')") && read('portal.html').includes('/js/filter.js') &&
    scripts.get('js/quick-search.js').includes("querySelectorAll('#studioHeader .tab')") && portal.includes("activeTab === 'filter'"), 'Filter Ctrl+K ' + language);
  check(menu[3][1] === (language === 'ru' ? 'Косметика и питомцы' : 'Cosmetics & Pets') &&
    portal.includes('const targets = portalTabs(lang).map') && portal.includes("id === 'cosmetics' ? ' MTX'") &&
    portal.includes("activeTab === 'cosmetics') return mountCollection(request, signal)"), 'Guest MTX shortcut ' + language);
  check(pt[language].cOpen.includes(language === 'ru' ? 'Вся косметика доступна всем игрокам по умолчанию' :
    'All cosmetics are available to everyone by default') && tracker.includes('!dropsEnabled ? d.cAvailable'),
    'Honest MTX availability ' + language);
}

compareTranslations('portal', pt.ru, pt.en);
const dfpBody = read('js/drop-feed-portal.js');
const dfpMatch = dfpBody.match(/const DFP_I18N = (\{[\s\S]*?^  \});/m);
check(Boolean(dfpMatch), 'drop-feed-portal.js missing DFP_I18N');
if (dfpMatch) {
  const dfpDict = vm.runInNewContext('(' + dfpMatch[1] + ')');
  compareTranslations('dropFeedPortal', dfpDict.ru, dfpDict.en);
}
const drpBody = read('js/death-recap-portal.js');
const drpMatch = drpBody.match(/const DRP_I18N = (\{[\s\S]*?^  \});/m);
check(Boolean(drpMatch), 'death-recap-portal.js missing DRP_I18N');
if (drpMatch) {
  const drpDict = vm.runInNewContext('(' + drpMatch[1] + ')');
  compareTranslations('deathRecapPortal', drpDict.ru, drpDict.en);
}
for (const k of values(portal, /\bd\.(\w+)/g)) check(k in pt.en, 'Missing portal key ' + k);
// Exercise the actual handler with physical keys on both layouts, including modifier guards.
const shortcut = scripts.get('js/navigation.js').match(/document\.addEventListener\('keydown', e => \{[\s\S]*?^    \}\);/m);
check(shortcut && /\.code\s*===\s*['"]KeyK['"]/.test(shortcut[0]), 'Ctrl+K must use physical KeyK');
if (shortcut) {
  let listener, opens = 0, prevented = 0;
  vm.runInNewContext(shortcut[0], {
    document: { addEventListener: (name, fn) => { if (name === 'keydown') listener = fn; } },
    open: () => ++opens
  }, { timeout: 500 });
  for (const [override, expected] of [[{ key: 'k' }, 1], [{ key: 'л' }, 1], [{ key: 'k', code: 'KeyL' }, 0],
       [{ ctrlKey: false }, 0], [{ altKey: true }, 0], [{ shiftKey: true }, 0], [{ ctrlKey: false, metaKey: true }, 1]]) {
    opens = prevented = 0;
    listener({ ctrlKey: true, code: 'KeyK', key: 'л', preventDefault: () => ++prevented, ...override });
    check(opens === expected && prevented === expected, 'Ctrl+K failed on ' + JSON.stringify(override));
  }
}
check((source.match(/\bfetch\s*\(/g) || []).length === 1, 'All studio requests must use apiRequest');
check(!/<(?:script|link)\b[^>]+(?:src|href)=["']https?:/i.test(html), 'Unexpected external dependency');
{
  check(scripts.get('js/quick-search.js').includes('/bs_stats'), 'Global stats shortcut');
  check(ids.has('chSubBtnStats') && html.includes('data-sub="stats"'), 'Statistics subtab');
  check(read('portal.html').includes('/js/character-stats.js') &&
    read('js/portal.js').includes('characterStatsHtml(ladderInspectData.stats'), 'Guest statistics');
  const render = vm.runInNewContext(scripts.get('js/character-stats.js') + '\ncharacterStatsHtml');
  const record = { name: '<Hero>', seconds: 0, sessions: 0, kills: 0, deaths: 0, online: false,
    recentSessions: [], maps: { Beach: 3 }, deathAreas: {}, deathKinds: {}, killTypes: {},
    currency: { 'Chaos Orb': 77 }, uniques: {}, crafts: {} };
  for (const lang of ['ru', 'en']) {
    const show = mtxEnabled => render({ record, completed: [], mtxEnabled, owned: 0, total: 12 }, lang,
      s => s.replaceAll('<', '&lt;'));
    const off = show(false);
    const disabled = render({ record, challengesEnabled: false, completed: [{ titleEn: 'Hidden' }] }, lang, String);
    check(!disabled.includes('Hidden') && disabled.includes(lang === 'ru' ? 'Достижения отключены' : 'Challenges disabled'), 'Disabled challenges ' + lang);
    check(off.includes(lang === 'ru' ? 'Дроп MTX выключен' : 'MTX drops disabled') &&
      off.includes('Beach × 3') && off.includes('77') && !off.includes('<Hero>') &&
      !/<progress|undefined|NaN|<form|<input/.test(off), 'Read-only stats ' + lang);
    check(show(true).includes('value="0" max="12"'), 'MTX zero ' + lang);
    const edgeHtml = render({
      record: { name: 'Hero', seconds: 1769, sessions: 1, kills: 10, deaths: 1, online: true,
        recentSessions: [1769], maps: {}, deathAreas: { '0': 1, '': 2 }, deathKinds: { '0': 1 },
        killTypes: { normal: 10 }, currency: { 'Mirror of Kalandra': 2, 'Chromatic Orb': 5 },
        uniques: { T0: 1 }, rarest: 'Mageblood', crafts: {} },
      completed: [], mtxEnabled: false, owned: 0, total: 0
    }, lang, s => s);
    check(!edgeHtml.includes('0 × 1') && edgeHtml.includes('Mirror of Kalandra') && edgeHtml.includes('29') &&
      (lang === 'ru' ? edgeHtml.includes('Зеркало Каландры') && edgeHtml.includes('Неизвестная зона') : edgeHtml.includes('Unknown area')),
      'Sanitized death areas and unified currency ' + lang);
  }
}
{
  const body = scripts.get('js/patchnotes.js');
  const patch = vm.runInNewContext(body + '\npatchNotes');
  const group = { id:'gems', title:'Gems', symbol:'◆', entries:[
    { label:'<test>', before:'0', after:'15', kind:'buff', art:'missing' }
  ] };
  const rendered = patch.cards({}, [group], dictionaries.patchI18N.ru);
  check(rendered.includes('◆') && rendered.includes('&lt;test&gt;') && rendered.includes('pn-rar-gem')
    && rendered.split('Бафф').length === 2 && !rendered.includes('<details') && !rendered.includes('<summary')
    && rendered.includes('<del>0</del>') && rendered.includes('<strong>15</strong>'), 'Patch journal entry, rarity and single buff tag');
  check(patch.cards({ icons:{ missing:'data:image/png;base64,AAAA' } }, [group], dictionaries.patchI18N.en).includes('<img src="data:image/png;base64,AAAA" width="32" height="32"'), 'Embedded 32x32 icon');
  const pair = { id:'uniques', title:'Uniques', symbol:'♜', entries:['buff','nerf'].map(kind => ({
    ...group.entries[0], entity:'Goldrim', delta:'+900%', kind
  })) };
  const card = patch.cards({ icons:{ missing:'data:image/png;base64,AAAA' } }, [pair], dictionaries.patchI18N.ru);
  check(card.split('<img').length === 2 && card.split('Goldrim').length === 2 && card.includes('pn-rar-unique')
    && card.includes('+900%') && !card.includes('Бафф') && !card.includes('Нерф') && !card.includes('data-pn-more'), 'One icon/heading per mixed unique entry without duplicate badges or extra collapse');
  const longGroup = { id:'loot', title:'Loot', symbol:'⚖', entries: Array.from({ length: 7 }, (_, i) => ({
    entity: 'Global', label: 'Rule ' + i, before: '×1', after: '×' + (i + 2), kind: 'buff', art: null
  })) };
  const longHtml = patch.cards({}, [longGroup], dictionaries.patchI18N.en);
  check(!longHtml.includes('pn-change-extra') && longHtml.split('class="pn-change ').length === 6 && longHtml.includes('data-pn-more="2"'), 'Collapse only entries with 6+ rows');
  check(!/#[0-9a-fA-F]{3,8}\b/.test(read('patchnotes.css')), 'patchnotes.css must use only :root CSS tokens');
  check(!read('patchnotes.css').includes('http') && !body.includes('http'), 'patchnotes assets must not contain http substring');
  check(patch.url(true,'en') === '/api/portal/patchnotes?lang=en' && patch.url(false,'ru') === '/api/patchnotes?lang=ru'
    && body.includes("['md', 'html']") && body.includes('format=') && guestHtml.includes('/js/patchnotes.js')
    && portal.includes('patchNotes.mount('), 'Guest and admin patch downloads');

  // Wave 2 regression guards: PatchNotes tree subgroups, node icons, left-aligned diff & Gem Editor autocomplete/core params
  const treeGroup = {
    id: 'trees', title: 'Passive trees', symbol: '✦',
    entries: [
      { entity: 'War of Attrition', label: 'Critical strike multiplier', before: '—', after: '+12%', kind: 'buff', changeType: 'added', subgroupId: 'asc:Gladiator', subgroupTitle: 'Ascendancy · Gladiator', nodeKind: 'ascendancy', badge: 'Gladiator · Notable', subMeta: '#758' },
      { entity: 'Chaos Inoculation', label: 'Maximum energy shield', before: '+10%', after: '+25%', kind: 'buff', changeType: 'changed', delta: '+15%', subgroupId: 'tree:character', subgroupTitle: 'Passive Skill Tree', nodeKind: 'keystone', badge: 'Keystone', subMeta: '#11455' }
    ]
  };
  const treeHtml = patch.cards({}, [treeGroup], dictionaries.patchI18N.en);
  check(treeHtml.includes('pn-subgroup-head') && treeHtml.includes('Ascendancy · Gladiator')
    && treeHtml.includes('pn-rar-ascendancy') && treeHtml.includes('pn-rar-keystone')
    && treeHtml.includes('pn-entity-badge') && treeHtml.includes('pn-ct-added') && treeHtml.includes('pn-op-add'),
    'PatchNotes renders tree subgroups, Ascendancy/Keystone icons, badges, and added/changed line diffs');
  const gemsJs = scripts.get('js/tab-gems.js');
  check(ids.has('gemStatSuggest') && ids.has('fCostMult') && ids.has('fCooldownMs') && ids.has('fQualEffectPct') && ids.has('gemQualityList')
    && gemsJs.includes('/api/gems/stats/search') && gemsJs.includes('pickGemStatSuggest') && gemsJs.includes('renderGemQuality'),
    'Gem editor includes stat autocomplete dropdown, core parameter inputs, and gem quality block');
}
// Design system regression guards
check(fs.existsSync(path.join(web, 'DESIGN_SYSTEM.md')), 'Missing DESIGN_SYSTEM.md');
check(html.includes('/js/ui-polish.js') && guestHtml.includes('/js/ui-polish.js'), 'Both portals must include /js/ui-polish.js');
for (const name of fs.readdirSync(path.join(web, 'js')).filter(n => n.endsWith('.js'))) {
  const jsBody = read('js/' + name);
  check(!/\b(?:window\.)?(?:alert|confirm)\s*\(/.test(jsBody), 'Forbidden native alert/confirm in js/' + name);
  check(!/style=["'][^"']*#[0-9a-fA-F]{3,8}/.test(jsBody), 'Forbidden hardcoded hex color in inline style in js/' + name);
}
for (const htmlName of ['index.html', 'portal.html']) {
  check(!/style=["'][^"']*#[0-9a-fA-F]{3,8}/.test(read(htmlName)), 'Forbidden hardcoded hex color in inline style in ' + htmlName);
}
for (const cssName of fs.readdirSync(web).filter(n => n.endsWith('.css'))) {
  const cssBody = read(cssName);
  check(!/Georgia|Times New Roman|(?<![-\w])serif\b/i.test(cssBody), 'Forbidden serif font in ' + cssName);
}
const stylesCss = read('styles.css');
for (const name of fs.readdirSync(web).filter(f => f.endsWith('.css'))) {
  const rules = read(name).replace(/:root\s*\{[^}]*\}/g, '');
  check(!/#[0-9a-f]{3,8}\b/i.test(rules), 'Color outside :root in ' + name);
}
for (const token of ['--surface-0:', '--surface-1:', '--surface-2:', '--r-lg:', '--r-md:', '--r-sm:', '--highlight-top:', '--shadow-card:', '--poe-unique:', 'tabular-nums', 'text-wrap: balance']) {
  check(stylesCss.includes(token), 'styles.css missing design system token/rule: ' + token);
}
check(core.includes('cleanDocText') && core.includes('Â§') && !core.includes("n.section + ' · ' + n.source + '#' + n.line"), 'tab-core.js must sanitize mojibake and hide raw doc paths');
const coreCssSlice = stylesCss.slice(stylesCss.indexOf('/* Compatibility panel shared'), stylesCss.indexOf('#panelAffliction'));
check(!/#[0-9a-fA-F]{3,8}\b/.test(coreCssSlice), 'Compatibility CSS must use only :root tokens');
const charStatsJs = scripts.get('js/character-stats.js');
check(charStatsJs.includes('ld-hdr-summary') && charStatsJs.includes('ld-char-modal-body') && !charStatsJs.includes('ld-build-summary'), 'Character modal must use compact header summary and stable body height');
check(tracker.includes('mtx-hero') && tracker.includes('mtx-grid') && tracker.includes('mtx-card'), 'Guest MTX tracker must use hero + card grid');
// Package 2 regression guards (compact preset popover, Gamba table & icons, Leagues inline rows & badge sync, token-only CSS)
const appJs = scripts.get('js/app.js');
check(appJs.includes('preset-pop-wrap') && appJs.includes('preset-trigger') && appJs.includes('preset-popover') && appJs.includes('data-preset-toggle'), 'app.js must implement compact preset popover');
check(html.includes('id="presetBarFastCampaign"'), 'index.html must retain #presetBarFastCampaign in DOM');
const gambaJs = scripts.get('js/tab-gamba.js');
check(gambaJs.includes('gamba-table') && gambaJs.includes('width="32" height="32"') && gambaJs.includes('gamba-ico-frame') && gambaJs.includes('is-unique') && gambaJs.includes('is-card'), 'tab-gamba.js must render dense table with 32x32 framed icons');
check(!/btn\s+sm\s+primary|btn\s+primary/.test(gambaJs.slice(gambaJs.indexOf('function renderGambaCatalogRows'), gambaJs.indexOf('async function saveGambaItemWeight'))), 'tab-gamba.js catalog rows must not use .btn.primary');
const leaguesJs = scripts.get('js/tab-leagues.js');
check(leaguesJs.includes('lg-row-ctrl') && leaguesJs.includes('lg-group-ico') && leaguesJs.includes('renderStudioChangeBadges'), 'tab-leagues.js must render inline rows, group icons, and sync tab badge');
const pkg2Idx = stylesCss.indexOf('/* === PACKAGE 2: COMPACT CHROME, GAMBA & LEAGUES === */');
check(pkg2Idx > 0 && !/#[0-9a-fA-F]{3,8}\b/.test(stylesCss.slice(pkg2Idx)), 'Package 2 CSS must use only :root tokens (no hardcoded hex)');
// Package 3 regression guards (builder quickstart/icons/map grouping, uniques auto-select & icon, cosmetics rarity grid, league profiles modal, navigator 20x20 icons, no false highlights)
const builderCss = read('builder.css');
check(!/#[0-9a-fA-F]{3,8}\b/.test(builderCss), 'builder.css must use only :root tokens (no hardcoded hex)');
check(!/startViewTransition|withViewTransition/.test(source + portal), 'Tab clicks must run without document snapshots');
const builderJs = scripts.get('js/tab-builder.js');
check(builderJs.includes('ib-quickstart') && builderJs.includes('data-quick-base') && builderJs.includes('ib-tier-chip') && builderJs.includes('data-base-variant') && builderJs.includes('/api/portal/icon'), 'tab-builder.js must render quickstart, icons, and grouped map tiers');
const uniquesJs = scripts.get('js/tab-uniques.js');
check(uniquesJs.includes('uEdIcon') && uniquesJs.includes('width="36" height="36"') && uniquesJs.includes('selectUnique(first.key)'), 'tab-uniques.js must auto-select first unique and render 36x36 icon');
const cosmJs = scripts.get('js/tab-cosmetics.js');
check(cosmJs.includes('cosm-chance-card') && cosmJs.includes('is-rar-'), 'tab-cosmetics.js must render rarity-colored chances cards');
check(appJs.includes('lp-modal') && appJs.includes('lp-card') && appJs.includes('lp-empty') && appJs.includes('lpNewName') && appJs.includes('bs-chg-ico'), 'app.js must render League Profiles cards and 20x20 Change Navigator icons');
// Package 4 regression guards (Loot tab complete redesign: compact live summary, 2-col cards, 28x28 icons, 32x32 catalog table, Exciting & Generator polish)
const lootSection = html.split('id="groupLoot"')[1].split('id="panelGamba"')[0];
check(!/<details\b/i.test(lootSection) && !lootSection.includes('id="lootSummaryStrip"'), '#groupLoot must not render <details> accordions or #lootSummaryStrip');
check(lootSection.indexOf('id="lSubCategories"') > 0 && lootSection.indexOf('id="lSubCategories"') < lootSection.indexOf('id="lSubMonsters"'), '#lSubCategories must come before #lSubMonsters');
check(lootSection.includes('class="subtab active" data-lsub="categories" id="lSubCategories"'), '#lSubCategories must be active by default');
check(lootSection.includes('id="lootTiersCard"') && (lootSection.match(/class="loot-tier-cell"/g) || []).length === 4, '#lootTiersCard must contain 4 .loot-tier-cell blocks');
check(lootSection.includes('class="loot-cat-seg" id="lootItemCatFilters"'), '#lootItemCatFilters must use .loot-cat-seg');
check(lootSection.includes('class="bs-toggle" id="lootOnlyDroppable"') && lootSection.includes('class="bs-toggle" id="lootOnlyModified"') && lootSection.includes('class="bs-toggle" id="lootShowIds"'), 'Loot items subbar toggles must use .bs-toggle');
check(lootSection.includes('data-lsub="bosses"') && lootSection.includes('id="lootSubBosses"') && scripts.has('js/loot-bosses.js'), 'Missing boss loot editor');
const lootJs = scripts.get('js/tab-loot.js');
check(lootJs.includes("let lootActiveSub = 'categories'") && lootJs.includes('Общие множители') && lootJs.includes('Global Multipliers'), 'tab-loot.js must default to categories (Global Multipliers)');
check(lootJs.includes('loot-slider') && !lootJs.includes('QUICK_MULTS') && !lootJs.includes('lm-chips'), 'tab-loot.js must use loot-slider instead of 7-button QUICK_MULTS micro-chips');
check(lootJs.includes('loot-live-col') && lootJs.includes('loot-group-ico') && lootJs.includes('loot-catalog-table') && lootJs.includes('width="${size}" height="${size}"') && lootJs.includes('loot-ico-frame'), 'tab-loot.js must render compact live summary, group icons, and dense catalog table');
check(!/btn\s+sm\s+primary|btn\s+primary/.test(lootJs.slice(lootJs.indexOf('function renderLootCatalogList'), lootJs.indexOf('async function saveLootItemWeight'))), 'tab-loot.js catalog rows must not use .btn.primary');
const excJs = scripts.get('js/tab-exciting.js');
check(excJs.includes('loot-group-ico') && excJs.includes('exc-param-row') && excJs.includes('loot-live-col'), 'tab-exciting.js must render 28x28 icons, inline param rows, and compact live preview');
check(generator.includes('width="24" height="24"') && generator.includes('sim-ico-frame') && generator.includes('sim-item-cell'), 'tab-loot-generator.js must render 24x24 item icons and rarity-colored cells');
check(stylesCss.includes('/* === PACKAGE 4: LOOT TAB REDESIGN (TOKEN-ONLY) === */'), 'styles.css must include Package 4 Loot tab redesign styles');
{
  const makeMockEl = (name, type, val, checked) => {
    const classes = new Set();
    const wrap = { classList: { toggle(c, on) { if (on) classes.add(c); else classes.delete(c); } } };
    return { name, type, valueAsNumber: val, checked, closest: () => wrap, _classes: classes };
  };
  const affDefaultEls = [
    makeMockEl('enabled', 'checkbox', 0, false),
    makeMockEl('enableTWWT', 'checkbox', 0, true),
    makeMockEl('twwtDropWeight', 'number', 0.0605, false),
    makeMockEl('twwtDropChance', 'number', 2, false),
    makeMockEl('twwtMinAreaLevel', 'number', 80, false),
    makeMockEl('enableCharms', 'checkbox', 0, true),
    makeMockEl('charmDropRate', 'number', 0.1, false),
    makeMockEl('charmMinAreaLevel', 'number', 68, false),
    makeMockEl('charmTwoModifiers', 'checkbox', 0, true),
    makeMockEl('excludeInertModifiers', 'checkbox', 0, true)
  ];
  const affTestCtx = vm.createContext({
    lang: 'ru', latestRequest: () => ({}),
    $: id => id === 'affStatus' ? {} : id === 'affConflict' ? { classList: { toggle() {} } } : { querySelectorAll: s => s.includes('input') ? affDefaultEls : [] }
  });
  vm.runInContext(relics + '\nafflictionState = { config: { enabled: false }, originalActive: false }; applyLangAffliction();', affTestCtx);
  check(affDefaultEls.every(e => !e._classes.has('is-modified')), 'Affliction defaults must not have is-modified highlight');
  affDefaultEls[3].valueAsNumber = 1;
  vm.runInContext('updateAfflictionHighlights();', affTestCtx);
  check(affDefaultEls[3]._classes.has('is-modified') && !affDefaultEls[4]._classes.has('is-modified'), 'Affliction highlight must track only edited field');

  const fcClasses = { en: new Set(), xp: new Set(), spd: new Set() };
  const fcVals = { enabled: false, xp: 5, spd: 50 };
  const fcCtx = vm.createContext({
    lang: 'ru', latestRequest: () => ({}), apiErrorMessage: () => '', validNumbers: () => true,
    $: id => {
      if (id === 'fcEnabled') return { checked: fcVals.enabled, closest: () => ({ classList: { toggle: (c, on) => on ? fcClasses.en.add(c) : fcClasses.en.delete(c) } }) };
      if (id === 'fcXp') return { valueAsNumber: fcVals.xp, min: '1', max: '100', step: '1', validity: {}, closest: () => ({ classList: { toggle: (c, on) => on ? fcClasses.xp.add(c) : fcClasses.xp.delete(c) } }) };
      if (id === 'fcSpeed') return { valueAsNumber: fcVals.spd, min: '0', max: '300', step: '1', validity: {}, closest: () => ({ classList: { toggle: (c, on) => on ? fcClasses.spd.add(c) : fcClasses.spd.delete(c) } }) };
      return { classList: { toggle() {} }, textContent: '' };
    }
  });
  vm.runInContext(scripts.get('js/tab-fastcampaign.js') + '\nfastCampaignState = { config: { enabled: false, experience: 5, speed: 50 }, originalActive: false }; renderFastCampaign();', fcCtx);
  check(!fcClasses.en.has('is-modified') && !fcClasses.xp.has('is-modified') && !fcClasses.spd.has('is-modified'), 'Fast Campaign defaults must not have is-modified highlight');
  fcVals.spd = 75;
  vm.runInContext('renderFastCampaign();', fcCtx);
  check(fcClasses.spd.has('is-modified') && !fcClasses.xp.has('is-modified'), 'Fast Campaign highlight must track only edited field');
}
// UI persistence regression guards (language, separated 7075/7076 tab & subtab state, URL priority, safe storage)
{
  const polishJs = scripts.get('js/ui-polish.js');
  check(polishJs.includes('window.bsStorage = safeStorage') && polishJs.includes('document.documentElement.lang = safeStorage.getLang()'), 'ui-polish.js must expose bsStorage and initialize document lang early');
  check(appJs.includes("ADMIN_TAB_KEY = 'bs_admin_tab'") && appJs.includes("ADMIN_SUBTABS_KEY = 'bs_admin_subtabs'") && appJs.includes('bsStorage.setLang(lang)'), 'app.js must persist admin tabs/subtabs and unified bs_lang');
  check(portal.includes("PORTAL_TAB_KEY = 'bs_portal_tab'") && portal.includes("PORTAL_SUBTABS_KEY = 'bs_portal_subtabs'") && portal.includes('bsStorage.setLang(lang)'), 'portal.js must persist portal tabs/subtabs and unified bs_lang');
  check(core.includes("document.getElementById('studioHeader') ? 'bs_admin_subtabs' : 'bs_portal_subtabs'") && core.includes('mount.setView'), 'tab-core.js must separate admin and portal subtab keys');
  check(scripts.get('js/tab-crafting.js').includes('window.switchCraftingSub = switchCraftingSub') && scripts.get('js/tab-cosmetics.js').includes('window.switchCosmSubtab = switchCosmSubtab'), 'IIFE tabs must expose subtab switchers');
  check(scripts.get('js/tab-difficulty.js').includes("switchDifficultySubtab('base', false)") && scripts.get('js/tab-difficulty.js').includes("switchDifficultySubtab('campaign', false)"), 'wireDifficultyEvents must not overwrite saved subtabs');
  check(scripts.get('js/filter.js').includes("'filterGroup'") && scripts.get('js/filter.js').includes("'filterTool'"), 'filter.js must persist active group/tool');
  check(scripts.get('js/tab-access.js').includes('activateAdminRouteAfterAuth'), 'doLogin must restore saved admin route after auth');

  for (const name of fs.readdirSync(path.join(web, 'js')).filter(n => n.endsWith('.js'))) {
    const jsBody = read('js/' + name);
    for (const m of jsBody.matchAll(/\blocalStorage\.(?:getItem|setItem|removeItem)\b/g)) {
      const before = jsBody.slice(Math.max(0, m.index - 80), m.index);
      check(/\btry\s*\{/.test(before), 'Unguarded localStorage call in js/' + name);
    }
  }

  // Exercise bsStorage in a working storage context and a throwing (private/blocked) storage context.
  const storeData = new Map([['bs_portal_lang', 'en']]);
  const makeStorageCtx = (storageImpl, search = '', hash = '') => {
    const doc = { documentElement: { lang: 'ru' }, readyState: 'loading', addEventListener() {}, getElementById: () => null };
    const ctx = vm.createContext({
      window: { localStorage: storageImpl, location: { search, hash }, matchMedia: () => ({ matches: false }) },
      document: doc,
      URLSearchParams,
      AbortController,
      HTMLInputElement: function HTMLInputElement() {},
      setTimeout, clearTimeout, Event: function Event() {}
    });
    vm.runInContext(polishJs, ctx);
    return { ctx, doc };
  };
  const okStore = {
    getItem: k => storeData.has(k) ? storeData.get(k) : null,
    setItem: (k, v) => storeData.set(k, String(v)),
    removeItem: k => storeData.delete(k)
  };
  const { ctx: okCtx, doc: okDoc } = makeStorageCtx(okStore, '?tab=Loot&sub=items', '#gamba/voidborn');
  check(okDoc.documentElement.lang === 'en', 'Early lang restore from legacy bs_portal_lang');
  okCtx.window.bsStorage.setLang('ru');
  check(storeData.get('bs_lang') === 'ru' && !storeData.has('bs_portal_lang'), 'setLang writes unified bs_lang and removes legacy bs_portal_lang');
  okCtx.window.bsStorage.setLang('invalid');
  check(storeData.get('bs_lang') === 'ru', 'setLang rejects invalid values');
  okCtx.window.bsStorage.setSubtab('bs_admin_subtabs', 'gamba', 'voidborn');
  okCtx.window.bsStorage.setSubtab('bs_portal_subtabs', 'core', 'mods');
  check(okCtx.window.bsStorage.getSubtab('bs_admin_subtabs', 'gamba') === 'voidborn' &&
    okCtx.window.bsStorage.getSubtab('bs_portal_subtabs', 'core') === 'mods', 'Admin and portal subtabs stay isolated');
  const trees = scripts.get('js/trees-canvas.js');
  check(read('portal.html').includes('/js/trees-canvas.js') && !read('portal.html').includes('tab-trees.js') &&
    !/stats\/search|POST/.test(trees) && trees.includes("setSubtab(storage, 'trees'"), 'Public trees are read only');
  for (const [key, tree] of [['bs_admin_subtabs', 'atlas'], ['bs_portal_subtabs', 'character']])
    okCtx.window.bsStorage.setSubtab(key, 'trees', tree);
  check(okCtx.window.bsStorage.getSubtab('bs_admin_subtabs', 'trees') === 'atlas' &&
    okCtx.window.bsStorage.getSubtab('bs_portal_subtabs', 'trees') === 'character', 'Separate tree routes');
  check(trees.includes('data-sub="breach"') && trees.includes('data-tree="breach"') &&
    scripts.get('js/tab-trees.js').includes("'breach/save'") && scripts.get('js/quick-search.js').includes('trees///breach'),
    'Breach shares tree navigation and editor');
  for (const tree of ['atlas', 'breach']) for (const [query, hash] of [['?tab=trees&sub=' + tree, ''], ['', '#trees/' + tree]]) {
    const route = makeStorageCtx(okStore, query, hash).ctx.window.bsStorage.parseUrlRoute();
    check(route.tab === 'trees' && (route.sub || route.hashRest[0]) === tree, 'Trees URL ' + query + hash);
  }
  const qRoute = okCtx.window.bsStorage.parseUrlRoute();
  check(qRoute.hasUrlTab && qRoute.tab === 'loot' && qRoute.sub === 'items', 'Query route takes priority over hash');
  const hRoute = makeStorageCtx(okStore, '', '#loot/exciting/special').ctx.window.bsStorage.parseUrlRoute();
  check(hRoute.hasUrlTab && hRoute.tab === 'loot' && hRoute.hashRest.join('/') === 'exciting/special', 'Hash path route parses tab/view/sub');
  const hpRoute = makeStorageCtx(okStore, '', '#tab=core&sub=mods').ctx.window.bsStorage.parseUrlRoute();
  check(hpRoute.hasUrlTab && hpRoute.tab === 'core' && hpRoute.sub === 'mods', 'Hash key=value route parses tab/sub');
  storeData.set('bs_admin_subtabs', '{broken json');
  check(okCtx.window.bsStorage.getSubtab('bs_admin_subtabs', 'gamba') === null, 'Corrupted subtab JSON falls back cleanly');

  const blockedStore = {
    getItem() { throw new Error('SecurityError'); },
    setItem() { throw new Error('QuotaExceededError'); },
    removeItem() { throw new Error('SecurityError'); }
  };
  const { ctx: blkCtx, doc: blkDoc } = makeStorageCtx(blockedStore);
  check(blkDoc.documentElement.lang === 'ru' && blkCtx.window.bsStorage.getLang() === 'ru', 'Blocked storage defaults to ru without throwing');
  check(blkCtx.window.bsStorage.set('bs_admin_tab', 'gamba') === false, 'Blocked set returns false without throwing');
  blkCtx.window.bsStorage.setSubtab('bs_admin_subtabs', 'gamba', 'ancient');
  check(blkCtx.window.bsStorage.getSubtab('bs_admin_subtabs', 'gamba') === null, 'Blocked subtab read returns null without throwing');

  // Regression guards: F5 zero-flash boot, sticky grouped subbars, Loot Filter beam/icon/height polish
  const rawAdminHtml = read('index.html');
  const rawGuestHtml = read('portal.html');
  check(rawAdminHtml.includes("d.classList.add('bs-booting')") && rawAdminHtml.includes('__bsBootTimer') && rawAdminHtml.includes('try{'), 'index.html must include guarded bs-booting head script');
  check(rawGuestHtml.includes("d.classList.add('bs-booting')") && rawGuestHtml.includes('__bsBootTimer') && rawGuestHtml.includes('try{'), 'portal.html must include guarded bs-booting head script');
  check(rawAdminHtml.includes('<section id="groupGems" data-page="gems" class="bs-page hidden">') && rawAdminHtml.includes('<button class="tab" data-tab="gems" id="tabBtnGems"></button>'), '#groupGems must start hidden and #tabBtnGems without initial active');
  check(stylesCss.includes('html.bs-booting body') && stylesCss.includes('main > section[data-page] > .view-switch') && stylesCss.includes('--bs-hdr-h'), 'styles.css must define boot guard and sticky view-switch using --bs-hdr-h');
  const filterJs = scripts.get('js/filter.js');
  const filterCss = read('filter.css');
  for (const word of ['Крупная', 'Средняя', 'Малая', 'Large', 'Medium', 'Small', 'lf-icon-grid', '--lf-grid-h', 'lf-empty-plate']) {
    check(filterJs.includes(word), 'filter.js missing ' + word);
  }
  check(filterCss.includes('.lf-icon-grid') && filterCss.includes('.lf-drop[data-beam]::before') && filterCss.includes('overflow: hidden'), 'filter.css missing beam containment and icon grid');
  check(polishJs.includes('window.bsFinishBoot') && polishJs.includes('window.syncStudioHeaderHeight'), 'ui-polish.js must expose bsFinishBoot and syncStudioHeaderHeight');
  check(ids.has('conSubBtnConsole') && ids.has('conSubBtnModeration') && ids.has('conPaneModeration')
    && scripts.has('js/moderation.js') && scripts.get('js/app.js').includes('switchConsoleSub'),
    'Moderation UI subtab inside #panelConsole');
  check(!rawGuestHtml.includes('moderation') && !portal.includes('/api/moderation') && !portal.includes('moderation.js'),
    'Guest portal 7076 must contain zero moderation UI or endpoints');
  const modCssIdx = stylesCss.indexOf('/* === MODERATION PANEL (TOKEN-ONLY, SCOPED TO #panelConsole) === */');
  check(modCssIdx > 0 && !/#[0-9a-fA-F]{3,8}\b/.test(stylesCss.slice(modCssIdx)), 'Moderation CSS must use only :root tokens');

  // Release frontend polish & UX regression guards
  const navJs = scripts.get('js/navigation.js');
  const labOrbJs = scripts.get('js/lab-enchant-orb.js');
  const dfJs = scripts.get('js/drop-feed.js');
  const drJs = scripts.get('js/death-recap.js');
  const idolsJs = scripts.get('js/tab-idols.js');
  const craftJs = scripts.get('js/tab-crafting.js');

  // 1) Partial loot section save/reset preserves unrelated drafts
  check(navJs.includes('function patchBaseline') && navJs.includes('patchBaseline,'), 'navigation.js must expose studioNav.patchBaseline');
  check(lootJs.includes("studioNav.patchBaseline('loot'") && lootJs.includes('commitLootSectionBaseline'), 'tab-loot.js must patch section baselines without overwriting unrelated loot drafts');
  {
    let mockLootState = { global: { quantity: 1 }, smartIdentify: { enabled: false }, fullStackDrops: { chance: 0 } };
    const navCtx = vm.createContext({
      lang: 'ru',
      lootItemDrafts: new Map(), lootUniqueDrafts: new Map(), bossEditor: { dirty: 0 },
      gambaRowDrafts: {}, idolModDrafts: new Map(),
      collectLootConfig: () => mockLootState,
      document: { querySelectorAll: () => [], querySelector: () => ({ dataset: { tab: 'loot' } }) },
      $: id => id === 'bsUnsavedBar' ? { classList: { toggle() {} }, setAttribute() {}, removeAttribute() {}, contains: () => false } : { textContent: '', classList: { toggle() {}, contains: () => false }, setAttribute() {} },
      window: { scrollTo() {} },
      requestAnimationFrame: () => 0, cancelAnimationFrame() {},
      performance: {}
    });
    vm.runInContext(navJs, navCtx);
    vm.runInContext("studioNav.baseline('loot')", navCtx);
    mockLootState = { global: { quantity: 2 }, smartIdentify: { enabled: true }, fullStackDrops: { chance: 0 } };
    check(vm.runInContext("studioNav.dirtyCount('loot')", navCtx) === 2, 'Two edited loot sections must produce dirtyCount 2');
    vm.runInContext("studioNav.patchBaseline('loot', { smartIdentify: { enabled: true } })", navCtx);
    check(vm.runInContext("studioNav.dirtyCount('loot')", navCtx) === 1, 'Saving Smart Identify must preserve remaining Global Multiplier draft count = 1');
    vm.runInContext("studioNav.patchBaseline('loot', { fullStackDrops: { chance: 0 } })", navCtx);
    check(vm.runInContext("studioNav.dirtyCount('loot')", navCtx) === 1, 'Saving unchanged Full Stack Drops must not reset Global Multiplier draft count');
  }

  // 2) Labyrinth Enchant Orb pool loader uses latestRequest.begin + schedule + retry state
  check(!labOrbJs.includes('labOrbPoolRequests.run(') && labOrbJs.includes('labOrbPoolRequests.begin()') &&
    labOrbJs.includes('labOrbPoolRequests.schedule(') && labOrbJs.includes('data-lab-orb-retry') &&
    labOrbJs.includes('data-lab-orb-state="error"') && labOrbJs.includes('data-lab-orb-state="empty"'),
    'lab-enchant-orb.js must use latestRequest.begin/schedule and distinguish error retry vs empty states');

  // 3) Filter Studio separates visibility state and next action
  check(filterJs.includes("visActionBtn.dataset.visAction=show?'hide':'show'") &&
    filterJs.includes("show?t('Скрыть','Hide'):t('Показать','Show')") &&
    filterJs.includes('b.dataset.inspectorVis=String(curShow)'),
    'filter.js must separate current visibility state in inspector from next action label in row');

  // 4) URL hash synchronization & split search targets
  check(polishJs.includes('writeUrlHash(') && polishJs.includes('onSubtabChange('), 'ui-polish.js must expose writeUrlHash and onSubtabChange');
  check(appJs.includes('syncAdminUrl(') && appJs.includes("addEventListener('popstate'") &&
    portal.includes('syncPortalUrl(') && portal.includes("addEventListener('popstate'"),
    'Admin and guest portals must synchronize URL hashes and handle popstate without duplicate history pushes');
  check(portal.includes("else if (url.tab === 'challenges')") && portal.includes("else target = 'challenges';"),
    'Direct #challenges route on guest portal must open challenges view');
  for (const [langCode, queries] of [
    ['ru', [['фаустус', '#faustusEnabled'], ['ревизии', '#aRevisionsCard'], ['ревизия', '#aRevisionsCard'], ['атлас', '[data-tree=atlas]'], ['смерти', '#drEnabled']]],
    ['en', [['faustus', '#faustusEnabled'], ['revisions', '#aRevisionsCard'], ['atlas', '[data-tree=atlas]'], ['deaths', '#drEnabled']]]
  ]) {
    searchContext.lang = langCode;
    const built = jump.build();
    for (const [q, expectedSel] of queries) {
      const topHit = jump.results(built, q)[0]?.item.selector;
      check(topHit === expectedSel, `Search (${langCode}) "${q}" top hit must be ${expectedSel}, got ${topHit}`);
    }
  }

  // 5) Guest portal initial failure recovery
  check(portal.includes('id="btnPortalRetry"') && portal.includes('data-portal-retry="1"') &&
    !portal.includes("if (!data) return;\n    $('jumpQuery')"),
    'portal.js must render retry button on summary failure and keep quick navigation accessible');

  // 6) Hidden unsaved bar inertness & modal dialog focus management
  check(rawAdminHtml.includes('<dialog id="presetModal"') &&
    /<div id="bsUnsavedBar"[^>]*\binert\b/.test(rawAdminHtml) &&
    stylesCss.includes('visibility: hidden;') && navJs.includes('bar.inert = isHidden') &&
    appJs.includes('dlg.showModal()') && appJs.includes('presetModalInitiator'),
    'Hidden #bsUnsavedBar must be inert/visibility:hidden and #presetModal must be a focus-restoring <dialog>');

  // 7) Duplicate controls removed, #hdrAwk moved to #panelAwakened, Harvest 0.05 step, tier over-range, anchors & contrast
  const headerHtml = rawAdminHtml.split('</header>')[0];
  const awkHtml = rawAdminHtml.split('id="panelAwakened"')[1]?.split('</section>')[0] || '';
  check(!headerHtml.includes('id="hdrAwk"') && awkHtml.includes('id="hdrAwk"'), '#hdrAwk must live in #panelAwakened instead of global #studioHeader');
  for (const removedId of ['btnSaveIdolScale', 'btnDfSaveInline', 'btnDfResetInline', 'btnDrSaveInline', 'btnDrResetInline']) {
    check(!ids.has(removedId) && !dfJs.includes(removedId) && !drJs.includes(removedId) && !idolsJs.includes(removedId),
      'Duplicate button #' + removedId + ' must be removed');
  }
  check(builderJs.includes('if (imp) imp.hidden = !item;'), 'tab-builder.js must hide secondary [data-import] while empty quickstart is shown');
  check(ids.has('lootQuickAnchors') && ids.has('accessQuickAnchors') && appJs.includes('btnLpJumpHistory'),
    'Quick anchor navigation for Stacks/Merging/Identify and Chat/History must exist');
  check(rawAdminHtml.includes('id="cHarvestCostMultRange" min="0.1" max="10" step="0.05"') && craftJs.includes('Math.round(clamped * 20) / 20'),
    'Harvest cost slider and input must share 0.05 step precision');
  check(rawAdminHtml.includes('data-tier-over="lTierCurrMult"') && lootJs.includes('overRangeBadge'),
    'Loot tier multipliers must display explicit above-scale indicator when exceeding slider max');
  check(!stylesCss.includes('margin: -16px -16px 14px') && stylesCss.includes('#lootGlobalCard #hlpLCatGlobal') &&
    rawAdminHtml.includes('id="lblAPortholeBlockTitle" style="margin:0 0 8px;font-size:13.5px;color:var(--danger-hi)"'),
    'Editor header must avoid negative margin overflow, global hint must reserve 2 lines, and Porthole block title must use --danger-hi');

  // WCAG AA >= 4.5:1 contrast verification for :root tokens on --surface-1 and --surface-2
  {
    const tokenHex = name => stylesCss.match(new RegExp(name + ':\\s*(#[0-9a-fA-F]{6})'))?.[1] || '';
    const relLum = hex => {
      const [r, g, b] = [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16) / 255)
        .map(c => c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4);
      return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    };
    const contrast = (fg, bg) => {
      const l1 = relLum(fg), l2 = relLum(bg);
      return (Math.max(l1, l2) + 0.05) / (Math.min(l1, l2) + 0.05);
    };
    const s1 = tokenHex('--surface-1'), s2 = tokenHex('--surface-2'), dim = tokenHex('--text-dim'), dHi = tokenHex('--danger-hi');
    check(s1 && s2 && dim && dHi && contrast(dim, s1) >= 4.5 && contrast(dim, s2) >= 4.5 && contrast(dHi, s2) >= 4.5,
      `:root contrast tokens must meet >= 4.5:1 (dim/s1=${s1 && dim ? contrast(dim, s1).toFixed(2) : 0}, dim/s2=${s2 && dim ? contrast(dim, s2).toFixed(2) : 0}, danger-hi/s2=${s2 && dHi ? contrast(dHi, s2).toFixed(2) : 0})`);
  }

  // Copywriting cleanliness: zero internal DB/compression/allocation jargon in user-facing dictionaries
  const allDictJson = JSON.stringify(dictionaries) + JSON.stringify(pt);
  for (const banned of ['client.db', 'zero-alloc', 'base64 + zlib', 'строго read-only', 'strict read-only', 'CurrencyLabyrinthEnchant']) {
    check(!allDictJson.includes(banned), 'User-facing UI text must not contain technical jargon: ' + banned);
  }

  // Difficulty Overhaul regression guards (4 unified subtabs, no duplicate Private League subtab, live summary, boss search, token-only CSS)
  const diffSection = html.split('id="panelDifficulty"')[1]?.split('</section>')[0] || '';
  exact(values(diffSection, /data-sub="([^"]+)"/g), ['base', 'levels', 'bosses', 'leagues'], 'Difficulty subtabs');
  check(!ids.has('dcSubBtnPrivate') && !ids.has('dcPanePrivate') && !ids.has('dcSubBtnMonsters') && !ids.has('dcPaneMonsters'),
    'Legacy duplicate Private League / Monsters difficulty subtabs must be removed');
  const diffJs = scripts.get('js/tab-difficulty.js');
  check(diffJs.includes('dcLiveStrip') && diffJs.includes('/api/difficulty/bosses/search') && diffJs.includes('areaLevelRules') && diffJs.includes('bossOverrides') && diffJs.includes('leagueMechanics'),
    'tab-difficulty.js must include Live Summary, boss catalog search, area-level rules, boss overrides, and league mechanics');
  const diffCssIdx = stylesCss.indexOf('/* === DIFFICULTY OVERHAUL (TOKEN-ONLY, SCOPED TO #panelDifficulty) === */');
  check(diffCssIdx > 0 && !/#[0-9a-fA-F]{3,8}\b/.test(stylesCss.slice(diffCssIdx)), 'Difficulty Overhaul CSS must use only :root tokens');

  // Atlas client-tooltip notice + Cosmetics Drops redesign regression guards
  check(ids.has('bsClientTooltipNotice') && ids.has('bsClientTooltipNoticeText') && ids.has('btnToggleClientTooltipNotice')
    && appJs.includes('CLIENT_TOOLTIP_NOTICE_TABS') && appJs.includes('syncClientTooltipNotice')
    && dictionaries.I18N.ru.clientTooltipNotice.includes(':7076') && dictionaries.I18N.en.clientTooltipNotice.includes(':7076'),
    'Compact RU/EN client-tooltip notice must be wired for server-side tabs');
  check(ids.has('cHideoutsRulesCard') && ids.has('cChancesCard') && ids.has('hlpCChancesDiff')
    && cosmJs.includes('formatOneInPct') && cosmJs.includes('cosm-live-pct') && ids.has('pctCFpbBoss')
    && catalogRu.srcLabelMap['In-game discovery'] === 'Находка в игре',
    'Cosmetics Drops redesign must include dedicated Hideouts card, live % pills, aligned chances columns, and localized In-game discovery');

  // Loot Global 2x2 column alignment + Bosses UI redesign regression guards
  const bossesJs = scripts.get('js/loot-bosses.js');
  check(ids.has('lootFlaskSubNote') && ids.has('hlpLootFlaskSubNote') && lootJs.includes('flaskSubNoteBody')
    && stylesCss.includes('#groupLoot .loot-cat-top-grid > .loot-cat-col > .loot-card:last-child'),
    'Loot Global Multipliers must include Flask Sub-Pools note and equal-height stretched columns');
  check(ids.has('bossFilters') && ids.has('bossCatChips') && ids.has('bossQuickChips')
    && Boolean(dictionaries.BOSS_LOOT_I18N)
    && bossesJs.includes('boss-mode-seg') && bossesJs.includes('boss-pool-head') && bossesJs.includes('boss-pool-summary')
    && stylesCss.includes('#bossEditor .boss-mode-seg') && stylesCss.includes('#bossEditor tr.boss-pool-head th'),
    'Bosses UI must include category/quick filter chips, localized BOSS_LOOT_I18N, segmented Normal/Uber switcher, and expressive pool headers');

  // v1.3.7 hotfix regression guards: granular Chest IIQ subcategories + Quick Start guide modal
  check(lootJs.includes('lSmugglersCacheQty') && lootJs.includes('lHeistChestQty') && lootJs.includes('lLeagueChestQty')
    && lootJs.includes('smugglersCacheMultiplier') && lootJs.includes('heistChestMultiplier') && lootJs.includes('leagueChestMultiplier'),
    'tab-loot.js must expose Smuggler\'s Cache, Heist, and League chest IIQ controls');
  const guideJs = scripts.get('js/guide.js');
  check(Boolean(guideJs) && Boolean(dictionaries.GUIDE_I18N)
    && ids.has('btnQuickGuide') && ids.has('guideModal') && ids.has('bsFirstVisitBanner')
    && guideJs.includes("GUIDE_SEEN_KEY = 'bs_guide_seen'") && guideJs.includes('bsStorage.get(GUIDE_SEEN_KEY)')
    && guideJs.includes('openGuideModal') && guideJs.includes('closeGuideModal'),
    'Quick Start guide modal must be wired with GUIDE_I18N, bsStorage persistence, and header/banner controls');
}
if (failures.length) {
  failures.forEach(msg => console.log('[FAIL] ' + msg));
  process.exitCode = 1;
} else {
  console.log('[OK] 15 admin tabs, 9 guest tabs, ' + Object.values(views).flat().length + ' grouped views, ' + refs.size + ' direct JS targets, ' +
    translations + ' RU/EN keys (' + Object.keys(dictionaries).length + ' dictionaries), classic-script scope, HTTP helper, Ctrl+K.');
}
